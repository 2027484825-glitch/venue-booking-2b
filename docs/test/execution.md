# 测试执行记录（D2）

> 环境：Windows 11 + .NET SDK 8.0（合并后复验使用 10.0.402）+ SQL Server LocalDB / EF Core 8
> 执行人：卢柳妍（基线）、高鑫杰（补测）、周子然（合并后复验）
> 说明：本文件记录真实执行结果；环境限制单独注明，不用 InMemory 结果冒充 SQL Server 证据。

## 1. 构建

```bash
dotnet build VenueBooking.slnx
```

结果：成功，0 warning / 0 error。

## 2. 分层引用检查

```powershell
powershell -ExecutionPolicy Bypass -File tools/check-layers.ps1 -SolutionRoot .
```

结果：`PASS 15 / WARN 0 / FAIL 0`，详见 `docs/design/layer-check-report.md`。

## 3. 数据库迁移

```bash
dotnet ef database update --project src/SM.Infrastructure/SM.Infrastructure.csproj --startup-project src/SM.Infrastructure/SM.Infrastructure.csproj
```

结果：`Applying migration 'InitialCreate'` 成功。表清单检查：

```sql
SELECT name FROM sys.tables ORDER BY name;
```

确认没有 `Participant` / `Participants` 表；存在 `Reservations`、`VenueSlots`、`Venues`、`SwapRequests`、`BookingRestrictions`、`ViolationRecords`、`AuditLogs` 与 Identity 表。

## 4. Identity / 权限 / Admin 页面冒烟（InMemory 预览）

> 本机 Web 进程连接 LocalDB 时出现环境限制（`Cannot create an automatic instance`），因此页面冒烟使用 `Database__UseInMemory=true`；SQL Server 的迁移与表结构由上一节单独验证。InMemory 只用于页面/流程冒烟，不作为数据库证据。

已实际执行：

| 请求 | 结果 |
|------|------|
| `GET /` | 200 |
| `GET /Venues` | 200 |
| `GET /Account/Login` | 200 |
| `GET /Account/Register` | 200 |
| 未登录 `GET /Admin` | 302 → `/Account/Login?ReturnUrl=%2FAdmin` |
| admin 登录后 `GET /Admin`、`/Admin/Dashboard`、`/Admin/Venues`、`/Admin/Reservations` | 200 |
| user1 登录后 `GET /Admin` | 302 → `/Account/AccessDenied` → **403**（服务端拒绝，不显示后台数据） |
| user1 `GET /Reservations/My` | 200 |
| user1 从场地详情选时段提交预约（带 1 名参与者） | 成功，生成预约编号；参与者 JSON 写入 |
| admin 审批通过 | 状态变“已通过” |
| user1 取消 | 状态变“已取消” |

## 5. 自动化测试

- 卢柳妍基线测试代码：`tests/SM.Domain.Tests`（11 个 Domain 用例）、`tests/SM.Application.Tests`（4 个 Application 用例）。
- 构建：两个测试项目均编译通过。
- 基线执行：卢柳妍本机 `dotnet test` 的 testhost 在受限环境下因 `OpenProcess` 被拒绝而无法启动；2026-12-30 复跑仍失败，x64 尝试也未能完成，**这不等于测试通过**。最终由周子然在正常环境对合并后的 `dev` 复跑，见下。
- 另外用等价的控制台冒烟验证了 R1 容量、R1 首尾相接、R4 三次违约/7 天边界、R5 调换生效、服务层容量与拼场；结果为 `ALL PASS`。该控制台冒烟不是 xUnit 结果，最终提交仍需以 `dotnet test` 为准。

### 高鑫杰 · 12 月 30 日个人分支补测

基于 dev `5bef9d9`，提交 `ed1f20c`、`b9fa3af`。构建 0 警告、0 错误。原有 15 项中 1 项输入与账号查找方式不符，修正后新增 28 项测试结果。以下为实际 xUnit 结果。

| 项目 | 通过 | 失败 | 跳过 |
|---|---:|---:|---:|
| SM.Domain.Tests | 17 | 0 | 0 |
| SM.Application.Tests | 26 | 0 | 0 |

[运行步骤、逐项结果和脚本报告](../personal/202421054029/d2-verification.md)包含 15 项分层检查及 InMemory 网站预约、取消流程。SQL Server 仅验证生成脚本和查询翻译，未执行真实库并发与回滚。

### 周子然 · D2 合并后最终复验（2026-12-30 23:16）

基于 `dev` `93e9101`（PR #2、#3、#4 已合并），.NET SDK 10.0.402，Windows 本机：

- `dotnet test .\VenueBooking.slnx`：**43/43 通过**（Domain 17、Application 26），Failed 0、Skipped 0，退出码 0。
- `dotnet test ... --filter FullyQualifiedName~AddParticipant_Rejects_Duplicate_And_Remove_Self`：1/1 通过。
- `tools/D2SqlCheck`：两次初始化均 294 个时段；`InitialCreate`、仅 Participants JSON 列、4 个 rowversion 列；七天窗口/缺段恢复/窗口外保留/回滚、旧版本写入被拒绝、`OPENJSON` 查询、发起人/参与者/无关用户 1/1/0、回滚占位 0，全部 PASS。
- `dotnet build .\VenueBooking.slnx --no-restore`：0 警告 / 0 错误。

完整输出：[d2-dev-93e9101-verification.txt](d2-dev-93e9101-verification.txt)。

### 高鑫杰 · 合并后独立复验（2026-12-30 23:32）

复验时本地 HEAD 与远端 `dev` 都是 `6d63b17`，包含 PR #2、#3、#4。从 `93e9101` 到该版本仅文档有变化。Windows 本机使用 .NET SDK 9.0.320 和本地 NuGet 缓存。默认并行运行未完成，改用 `dotnet test .\VenueBooking.slnx -m:1` 限制 MSBuild 并行度，未过滤用例。

| 项目 | 通过 / 总数 | 失败 | 跳过 | 用时 |
|---|---:|---:|---:|---:|
| SM.Application.Tests | 26 / 26 | 0 | 0 | 778 ms |
| SM.Domain.Tests | 17 / 17 | 0 | 0 | 21 ms |

合计 **43/43**，退出码 0。[完整命令与输出](d2-dev-6d63b17-verification.txt)及[输出页截图](d2-dev-6d63b17-verification.jpeg)已将本地项目路径替换为 `<repo>`。本次运行范围为解决方案测试，SQL Server 专项复验另见周子然的记录。

## 6. D2 卢柳妍负责部分验收结论

- Identity（注册/登录/退出/角色/账号种子）、Admin（Dashboard/场地/预约审批/强制取消/审计）、`Program.cs` 认证授权、权限策略/路由：**已完成**。
- D2 文档：Identity 方案、Admin 骨架、权限路由、数据库/JSON、测试计划/用例、分层检查表：**已完成**。
- 代码提交：`a61b695`、`01cc370`；D2 文档：`63657b6`；合并 dev：`cb0efae`；本次 D2 收尾提交见 Git 历史。
- D2 收尾修正：`/Account/AccessDenied` 现在返回 403，不再用 200 页面伪装成功；已重新验证未登录/普通用户/管理员三条路径。
- 组员复核和集成已完成：PR #3/#4/#2 已合并；D2 合并后由周子然在 `93e9101` 复验 43/43、SQL 复验和构建，见第 5 节。

## 7. D3 身份与权限验收（卢柳妍）

> 测试日期：2026-12-30（D3 提前准备；D3 计划日 2026-12-31）
> 环境：Development + `Database__UseInMemory=true` + 种子账号；使用 curl/cookie 会话真实提交表单。

| D3 验收场景 | 实际结果 |
|-------------|----------|
| 注册新用户 `d3user`（表单额外带 `Role=Admin`） | 200 回到首页并自动登录；随后用该用户访问 `/Admin` 为 403，角色未被提升 |
| 新用户 `GET /Reservations/My` | 200 |
| 新用户 `GET /Admin` | 302 → `/Account/AccessDenied` → **403** |
| 未登录 `GET /Admin` | 302 → `/Account/Login?ReturnUrl=%2FAdmin` |
| 新用户退出（POST `/Account/Logout`） | 200 回首页；再访问 `/Reservations/My` 跳到登录页 |
| 管理员登录后 `/Admin/Venues`、`/Admin/Reservations` | 均为 200（D3 场地管理/审批列表入口可用） |

**D3 结论（卢柳妍部分）**：M1 注册/登录/退出通过；角色授权、未登录/普通用户/管理员三条权限路径通过；Admin 场地管理和审批列表页面可访问。完整场地 CRUD 与审批/强制取消按 D4 MVP 验收；R1—R3 和预约→取消闭环的后续结果见第 8 节。

## 8. D3 预约业务验收 · 高鑫杰 · 2026-12-31

在 `dev@b9545fa` 上基线 43/43 通过。新增回归先复现 6 项失败，修复后扩展到 65/65（领域 19、应用 46），失败和跳过均为 0。构建 0 警告、0 错误，分层检查 15/15。

- R1 容量、相邻和跨日时段、拒绝与重订通过。R2 名单去重、增删权限与开场冻结通过。R3 恰好两小时免费，少一秒仅发起人计罚，重复取消无额外影响。
- 实际 MVC 表单和 InMemory 服务联调通过。三账号分别充当发起人、同行者和第三人，覆盖详情 403、越权取消、增删名单、取消和重订。
- [复现步骤与用例对应](domain-d3/README.md) · [逐项测试结果](domain-d3/tests.txt) · [HTTP 输出](domain-d3/http.txt)

[周子然 PR #7 的 SQL 原始结果](https://github.com/2027484825-glitch/venue-booking-2b/blob/59ca51577998a7a49fce2cc83ee0783acfcb5702/docs/test/d3-infra-sql.txt)显示 JSON 名单、取消与违约入库、事务回滚和两组双事务预演通过。高鑫杰在独立目录组合 #7 仓储和 #8 代码，解决方案 65/65，HTTP 结果一致。本次组合验证使用 InMemory，合并后建议在真实库复跑。

> D3 合并补记：PR #8 与 #7 已合并到 `dev` `9702921`，领域/应用测试 65/65。D3 代码与测试完成；D3 站会结束时间/实际出席、叶娴雅 D3 四问仍待确认。

## 9. D4 Admin / Identity 验收（卢柳妍）

D4 修复 Admin POST 重定向丢失 Admin area 的问题：Admin Venues 的 Create/Edit/Toggle 和 Admin Reservations 的 Approve/Reject/ForceCancel/Complete 显式带上 `area = "Admin"`。D4 未改 R1—R5 业务规则、数据库结构或测试账号。

在 D3 合并后的 `dev` 上，使用 Development + InMemory + 真实 Cookie/防伪令牌会话：Admin 场地新增、编辑、上下架均返回 `/Admin/Venues`；审批、拒绝、强制取消均返回 `/Admin/Reservations/Details/{id}`；场地/预约不存在返回 404；无防伪令牌返回 400；普通用户访问 `/Admin` 返回 403；user2 连续 5 次错误密码后被锁定。管理员列表按 `status=Rejected` 筛选可命中被拒绝的预约。

完整结果见 [D4 Admin 验收记录](d4-admin-verification.txt)；12 项 MVP 验收见 [D4 MVP 验收表](mvp-acceptance.md)。

## 10. 待补

- D3 站会结束时间和实际出席、叶娴雅 D3 四问；
- D4 微课视频（卢柳妍本人录制；真实 AI 原始输出和视频不能由 AI 代造）；
- M11 局域网可访问、M12 README 10 分钟验证（D5—D7）；
- 50 并发压测证据（D5）；
- D6 交叉验收缺陷报告；
- D7 v1.0 发布与最终部署复核（含空库迁移/README 回归）。
