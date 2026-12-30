# 测试执行记录（D2）

> 环境：Windows 11 + .NET SDK 8.0 + SQL Server LocalDB / EF Core 8
> 执行人：卢柳妍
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
| admin 登录后 `GET /Admin`、`/Admin/Dashboard`、`/Admin/Venues`、`/Admin/Reservations` | 200 |
| user1 登录后 `GET /Admin` | 200 显示“无权访问”（服务端拒绝） |
| user1 `GET /Reservations/My` | 200 |
| user1 从场地详情选时段提交预约（带 1 名参与者） | 成功，生成预约编号；参与者 JSON 写入 |
| admin 审批通过 | 状态变“已通过” |
| user1 取消 | 状态变“已取消” |

## 5. 自动化测试

- 测试代码：`tests/SM.Domain.Tests`（11 个 Domain 用例）、`tests/SM.Application.Tests`（4 个 Application 用例）。
- 构建：两个测试项目均编译通过。
- 执行：本机 `dotnet test` 的 testhost 在受限环境下因 `OpenProcess` 被拒绝而无法启动；**这不等于测试通过**。在正常终端环境（VS/普通 PowerShell）执行 `dotnet test` 后再把结果补到本表。
- 另外用等价的控制台冒烟验证了 R1 容量、R1 首尾相接、R4 三次违约/7 天边界、R5 调换生效、服务层容量与拼场；结果为 `ALL PASS`。该控制台冒烟不是 xUnit 结果，最终提交仍需以 `dotnet test` 为准。

## 6. 待补

- 在组员本机 SQL Server 上执行 R1—R5 完整用例并截图；
- 50 并发压测证据（D5）；
- D6 交叉验收缺陷报告；
- D7 空库迁移/局域网访问/README 10 分钟验证。
