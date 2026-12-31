# D3 预约到取消验收记录

高鑫杰 · 2026-12-31 · 基线 `dev@b9545fa` · 修复与测试 `74ebd19`

基线 43 项通过。先增加用例，在预约相关的 40 项中复现 6 项失败。修复后全量 60 项通过，再补名单、重复提交和跨单累计等 5 项。最终 **65 项全部通过**（Domain 19、Application 46），失败 0、跳过 0。Debug 构建 0 警告、0 错误，分层检查 15/15。[TRX 提取的测试名和结果](tests.txt)保留各轮范围，过滤运行与全量总数分列。

## 缺陷复现和修复

| 场景 | 修复前 | 修复后与复验依据 |
|---|---|---|
| 两人占三席，开场瞬间或开场 60 秒后，发起人直接请求加人或移除（4 项） | 页面已隐藏入口，服务仍接受修改 | 领域层统一检查开场时间。拒绝后清空跟踪并重读，原名单与占用均为 2。见 `Roster_FrozenFromStart` |
| 两人单已通过，结束前 1 秒或恰好结束，管理员标记完成（2 项） | 前者能提前结束，后者完成后仍占两席 | 早一秒拒绝，到点完成并在原事务中释放两席。保留历史名单，重复完成不再释放，只有一次完成审计。见 `Complete_AtEndOnly` |

名单对外只读，写入走聚合方法。未改变接口签名、迁移或 JSON 存储结构。领域边界见[规则表](../../design/rules-boundary.md)，新增用例见[服务层](../../../tests/SM.Application.Tests/BookingFlowTests.cs)和[领域层](../../../tests/SM.Domain.Tests/RosterTests.cs)。

## 对照[测试清单](../test-cases.md)

| 用例 | 可核对的结果 | 测试名关键词 |
|---|---|---|
| R1-01～04、09～10 | 容量 1、3 均含发起人。满额拒绝，审批不重复占位，拒绝或取消后可重订 | Capacity、CancelGroup |
| R1-05～07 | 相接时段可独立预约，含跨午夜情形。同一时段重复下单失败 | AdjacentSlots |
| R2-01～09、12 | 名单随增删更新，用户名和邮箱按同一人去重。越权、移除自己、满额、未知或禁约用户均拒绝。移除后不可见，可重新加入 | Roster、AliasAndUsername、AddingToFull、BannedGuest、AddParticipant |
| R3-01～04、09 | 剩 7200 秒免费，7199 秒、119 分钟、1 秒均只记发起人一次。待审核和已通过单均覆盖。开场起拒绝，重复取消不重复释放或计罚 | CancelGroup、Cancellation_UsesExactStartBoundary |
| R3-05～08 | 参与者无权取消。场前移除仅释放一席，管理员强取消须填理由、留审计且不计罚。已拒绝和已完成单不可再取消 | Roster_Visibility、ForceCancel、Capacity、Complete |
| 跨单累计 | 同一人分别提前 119、120、119 分钟取消，累计为 1、1、2，同行者一直为 0 | CancellationCounter |

## 网站联调

用三套独立 Cookie 通过实际 MVC 表单登录和提交，校验防伪令牌、返回页面内容与刷新后的余量。[逐步 HTTP 输出](http.txt)记录重定向后的最终响应。三个名额的场次实测如下。

| 动作 | 剩余 | 观察 |
|---|---:|---|
| 名单重复，创建失败 | 3 | 无额外占位 |
| 甲带乙成功下单 | 1 | 丙访问详情返回 403，乙自行取消被拒 |
| 甲加入丙 | 0 | 丙可在“我的预约”看到订单 |
| 甲移除丙 | 1 | 丙列表同步移除 |
| 甲取消整单，再次提交取消 | 3 → 3 | 第二次失败，余量不变 |
| 丙重新预约同一时段 | 2 | 新单待审核 |

## 从仓库根目录复跑

需安装支持 slnx 的 SDK、.NET 8 运行时和 Python 3。首次构建前执行 `dotnet restore .\VenueBooking.slnx`。

```powershell
dotnet build .\VenueBooking.slnx --no-restore -m:1
dotnet test .\VenueBooking.slnx --no-restore -m:1 --logger "trx;LogFilePrefix=all" --results-directory ..\D3_验证记录
.\tools\check-layers.ps1 -SolutionRoot . -ReportPath ..\D3_验证记录\layers.md
python -B tools/d3-booking-smoke.py
```

[网站脚本](../../../tools/d3-booking-smoke.py)启动独立的本机 InMemory 实例，使用随机测试密码，退出时关闭实例。测试结果只证明上述业务和页面行为。本机 SQL Server 未连通，R2-01、09 的实库读写、R2-10 的表检查及 R2-11 的并发加人由数据层复验，重点核对失败时名单与余量一并回滚。现有 SQL 映射和查询翻译测试不连接数据库。[D2 实库复验](../d2-dev-93e9101-verification.txt)仅作历史参考。R1-08 的 50 并发按 D5 计划执行。

## PR #7 与 #8 组合复测

[周子然的 SQL Server 输出](https://github.com/2027484825-glitch/venue-booking-2b/blob/59ca51577998a7a49fce2cc83ee0783acfcb5702/docs/test/d3-infra-sql.txt)对应 #7 数据分支。真实库中没有独立参与者表，名单与占位同步 3 → 2 → 3。提前 120 分钟免费、119 分钟一次违约。争最后一席和并发追加第三人均为一次成功、一次冲突。此证据来自数据分支，未覆盖 #8 的新代码。

本机以 `ed940d4` 为底，在独立目录叠加 `59ca515` 对解决方案的唯一源码变更 `ReservationRepository.cs`。运行上面的构建、全量测试和 HTTP 脚本，构建仍为 0 警告、0 错误。两轮 TRX 的 65 项用例名和结果完全一致，HTTP 输出逐行一致。组合测试使用 InMemory，未向个人分支引入 #7 代码。
