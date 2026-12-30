# D3 前台验收 · 2026-12-30

范围：第八组卡 2-B，正式 `SM.Web` + Identity + Application + EF Core 8 + SQL Server LocalDB。使用独立本机数据库和测试账号。前台实现 `f5128b6`，同步组长 403 修复后为 `d71b643`。日期采用服务端本地时间，JSON 中 `Z` 为 UTC。

## 预约、拼场、取消

|检查|触发与预期|实测|
|---|---|---|
|M3 列表|选次日，输入不存在的场地，再清空；筛选 4 人同行|3 个场地恢复，只有羽毛球馆够 4 人。[列表](venues.png) / [选时](slots-mobile.png)|
|M4 登录与名单|无 JS 打开 4 人链接，登录后应有 3 行。绕过脚本提交本人、重复账号|保留原场次和 3 行；两个 POST 均被服务端拒绝。普通用户访问后台最终为 403。|
|R2 重复与无效|首尾空格和大小写不同的同一队友；改填不存在的账号|前者行内拦截，后者返回错误并保留其他行。[错误](error-mobile.png) / [修正后](form.png)|
|R1 余量变化|先提交 3 人；另一账号从原 4 人链接进入|剩 1 人，拒绝按单人进入。[重选](stale.png)|
|R2 名单变更|发起人加第 4 人，再移除|详情 3 → 4 → 3，满额时选时页已满。参与人能查到该单。|
|M6 / R3 取消|队友不显示取消按钮，携本人有效令牌直接 POST；发起人再免费取消，接着重复取消|队友收到“仅预约发起人可以取消整单”，发起人成功一次，重复被拒，余量回到 4。[确认框](cancel.png) / [手机](mine-mobile.png)|
|R3 时间|运行既有 `Cancel_Free_Before_Two_Hours_And_Violation_Inside_Two_Hours`|应用层可控时钟：2:00 免费、1:59 记 1 次。此项为 InMemory 测试，不是修改服务器时间做的浏览器测试。|

[浏览器实测输出](run.txt)由 [flow.cjs](flow.cjs) 生成。场地列表检查 320、390、768、1024、1366 像素；名单错误和取消确认另测 320、390 像素。当前分层脚本 PASS 15；领域测试 11/11。UI 测试不能代替全部业务单测。

## R1 最后一席：检查响应，也检查落库

`f5128b6` 独立库，先跑双会话，再取两个空闲的单人时段。50 个不同账号分别获取表单和防伪令牌，等待全部就绪后并发 POST，不跟随重定向。注册、登录和读取表单不计入发单时间。

|时段编号|操作|结果|
|---|---|---|
|211|拼场与取消|原单状态 4，JSON 仍有 3 人，实际占位 0；全库违约 0。|
|113|两个不同用户同时提交|1 张有效单，容量 1，占位 1。|
|114|[首轮 50 请求](race-before.json)|1 个成功跳转，49 个未分类。SQL 仅 1 单，不能据此断言另外 49 个都是友好拒绝。|
|115|[解码后另选空场复测](race.json)|1 次跳转、4 次并发冲突提示、45 次已满提示，未分类 0；数据库 1 单，名单 1 人，占位 1。|

[SQL 实测结果](sql-result.txt)。Razor 输出的中文含十六进制字符引用，直接匹配中文会漏判。同一批响应未解码时匹配 0 条，解码后识别 49 条。只有出现预期中文提示且状态为 200，才计作业务拒绝。实际冲突与已满的比例随调度变化。验收不要求固定 4:45，要求成功 1、明确拒绝 49、无其他错误、数据库有效预约及占位均为 1。不能用此单场结果推断所有并发路径都安全。

## 复测方法

1. 按仓库 README 使用新的 LocalDB 测试库、本机随机种子密码和 .NET 8。不要对共享环境执行。两个终端使用相同 `ASPNETCORE_URLS=http://127.0.0.1:5393` 和种子密码环境变量。用 `dotnet run --no-launch-profile --project src/SM.Web` 启动。测试机需有 Node.js、Playwright 和 Edge。
2. 从仓库根目录运行 `node docs/test/web-ui/d3/flow.cjs`。此脚本会创建真实测试订单并重拍截图。再次执行前换新库。合入 403 修复后使用新库重跑，结果见 `run.txt`。
3. 确认是一次性本地库，选择未来、空闲、容量为 1 的时段，从预约链接取 `slotId`。在 PowerShell 设置 `$env:D3_ISOLATED='yes'` 和 `$env:SLOT_ID='实际编号'`，再执行 `node docs/test/web-ui/d3/last-seat.cjs`。该脚本会注册 50 个本地测试账号，覆盖 `race.json`。单独核对数据库：

```sql
SELECT r.Id, r.Status, r.VenueSlotId, s.OccupiedCount, s.Capacity,
       (SELECT COUNT(*) FROM OPENJSON(r.Participants)) AS People
FROM Reservations r JOIN VenueSlots s ON r.VenueSlotId=s.Id;
SELECT COUNT(*) AS Violations FROM ViolationRecords;
```

## 给领域组的复测意见

`SM.Application.Tests` 基线 3/4。`ReservationServiceTests.cs:82,84` 用内部 ID `u2` 调用按用户名或邮箱查找的接口，第 83 行就失败，重复和移除断言没有运行。在独立副本只把这两次输入改成 `user2` 后 4/4。内部 ID 仍为 `u2`。建议领域负责人在自己的分支修正并重跑。本分支未改动其单测，也不把副本结果计作仓库全绿。
