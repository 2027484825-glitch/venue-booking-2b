# D2 领域与架构验证记录

2026-12-30 · 高鑫杰 · 基线 dev `5bef9d9` · 代码 `ed1f20c`、`b9fa3af`

构建结果为 0 警告、0 错误。xUnit 通过 43/43（Domain 17、Application 26），分层脚本通过 15/15。[规则表](../../design/rules-boundary.md)中的 66 个案例是设计清单，参数化测试按实际运行行数计，二者不一一对应。

## 改动前后

| 范围 | 复现与原因 | 修改和验证 |
|---|---|---|
| 基线用例 | 原有 15 项中 14 项通过。一项加人测试把内部 ID 当成用户名输入，先触发了查无账号。 | 测试改为先用用户名、再用同一人的邮箱。保留用户目录的真实查找约定，验证重复被拒。 |
| R1、R2 创建 | 时段只剩一席，发起人又带一人，申请失败后同一上下文中的占用从 2 变为 3。中途查不到账号也会留下占位。 | 校验完整名单后，按总人数一次占位。失败后原余量不变，后续一人申请仍可成功。另测零、负数、极大整数、跨午夜时间边界。 |
| R2 加人 | 其他订单占满剩余位置时，加人返回失败，但已跟踪的名单从 1 人变成 2 人。 | 先检查整个时段的余量，再更新名单。重复账号和不同输入指向同一账号的情况也要拒绝。 |
| R3 取消 | 2 小时边界比较符和重复释放容易出错。 | 距开场 7201、7200 秒免费，7199、7140 秒记违约，0 秒拒绝。重复操作不再释放。 |
| R4 资格 | 禁约人员作为同行人加入时也要校验，失败不应占位。 | 验证第 3 次违约、7 天到期、期满重新计数，以及创建和追加时的资格。Q1、Q4 暂按组内结论。 |
| R5 调换 | 两单有共同参与者时，应排除目标时段即将换出的那张单。原先排除了另一场的单。 | 两个方向分别排除换出单，第三张单占位仍拦截。验证确认、拒绝、撤回、取消、越权、开场与容量不足。 |

修复前的预约服务测试中 14 项有 5 项失败，修复后同组 14 项全部通过。失败现象出现在同一上下文的对象上，未据此推断真实数据库已写入错误数据。

## 运行方法

在仓库根目录、依赖已还原的环境下执行。测试使用 .NET SDK 9.0.320、目标框架 net8.0。

```powershell
dotnet build VenueBooking.slnx --no-restore -p:UseSharedCompilation=false -m:1
dotnet test VenueBooking.slnx --no-build -m:1 --logger "trx;LogFilePrefix=d2" --results-directory ../D2_验证记录
& ./tools/check-layers.ps1 -SolutionRoot . -ReportPath '../D2_验证记录/layers.md'
```

## 网站流程与数据库边界

本机 InMemory 测试环境使用临时测试账号，通过 HTTP 提交真实表单，跟随重定向后检查页面内容。

| 操作 | 实际观察 |
|---|---|
| 登录、打开场馆列表和次日详情 | 登录后进入首页，详情可进入预约表单 |
| 两次填写同一同行账号 | 留在创建页，出现重复提示 |
| 改为一名同行人并重试 | 进入“我的预约”，显示发起人和同行人 |
| 取消该单并重读页面 | 显示已取消，不再提供取消按钮 |

SQL Server 提供程序离线生成的建表语句含 `Participants nvarchar(max)`，没有独立参与者表。按成员编号查询生成含 `OPENJSON` 和 `userId` 的 SQL。本机 SQL Server / LocalDB 连接未成功，尚需与周子然在真实库验证 JSON 回读、最后一席并发和调换失败回滚。与叶娴雅联调时再检查正式页面的余量、错误提示及表单保留。

## 分层脚本结果

| 编号 | 检查项 | 状态 | 说明 |
|------|--------|------|------|
| L1 | SM.Domain 的 ProjectReference | PASS | 无 |
| L2 | SM.Domain 的 PackageReference/FrameworkReference | PASS | 无 |
| L3 | SM.Domain 源码中的 EF/ASP.NET Core using | PASS | 未发现 |
| L4 | SM.Application 的 ProjectReference | PASS | 仅 SM.Domain |
| L5 | SM.Application 的 EF Core 包引用 | PASS | 无 |
| L6 | SM.Application 源码中的 EF Core using | PASS | 未发现 |
| L7 | SM.Application 是否直接引用 ASP.NET Core | PASS | 未发现 |
| L8 | SM.Infrastructure 的 ProjectReference | PASS | 实际: SM.Domain |
| L9 | SM.Infrastructure 的 EF Core 包引用 | PASS | Microsoft.EntityFrameworkCore.Design, Microsoft.EntityFrameworkCore.InMemory, Microsoft.EntityFrameworkCore.SqlServer |
| L10 | SM.Infrastructure 的 Identity EF 包引用 | PASS | 有 |
| L11 | SM.Infrastructure 的 ASP.NET Core FrameworkReference | PASS | 有 Microsoft.AspNetCore.App |
| L12 | SM.Web 的 ProjectReference | PASS | 实际: SM.Application, SM.Infrastructure |
| L13 | SM.Web 的 EF Core 包引用 | PASS | 无 |
| L14 | SM.Web 源码中的 EF Core using | PASS | 未发现 |
| L15 | SM.Web 是否直接引用 SM.Domain | PASS | 无直接引用 |

> 说明：本报告只检查项目引用/源码 using；Participant 表、迁移、运行时权限仍需单独验证。

## xUnit 运行明细

以下按两个 TRX 文件中的测试名排序。仅摘录用例、结果和耗时，省略机器名和本地路径。

### SM.Application.Tests（26 项）

| 测试 | 结果 | 耗时 |
|---|---|---|
| `ArchitectureTests.Application_OnlyReferencesDomain_AndNotEntityFramework` | Passed | 00:00:00.0081644 |
| `ArchitectureTests.Domain_HasNoExternalPackagesOrProjects` | Passed | 00:00:00.0020206 |
| `ArchitectureTests.SqlServer_MapsRosterToJson_AndTranslatesMembershipWithoutOpeningDatabase` | Passed | 00:00:00.6654938 |
| `ReservationServiceTests.AddParticipant_Rejects_Duplicate_And_Remove_Self` | Passed | 00:00:00.0031150 |
| `ReservationServiceTests.AddingToFullSharedSlot_DoesNotChangeRoster` | Passed | 00:00:00.0132880 |
| `ReservationServiceTests.AliasAndUsername_AreOneSeat_EvenAcrossOrders` | Passed | 00:00:00.0066067 |
| `ReservationServiceTests.BannedGuest_BlockedAtCreationAndAddition_UntilExactExpiry` | Passed | 00:00:00.0020568 |
| `ReservationServiceTests.Cancel_Free_Before_Two_Hours_And_Violation_Inside_Two_Hours` | Passed | 00:00:00.0021664 |
| `ReservationServiceTests.Cancellation_UsesExactStartBoundary_AndReleasesOnlyOnce(seconds: 0, allowed: False, violations: 0)` | Passed | 00:00:00.0009289 |
| `ReservationServiceTests.Cancellation_UsesExactStartBoundary_AndReleasesOnlyOnce(seconds: 7140, allowed: True, violations: 1)` | Passed | 00:00:00.0011714 |
| `ReservationServiceTests.Cancellation_UsesExactStartBoundary_AndReleasesOnlyOnce(seconds: 7199, allowed: True, violations: 1)` | Passed | 00:00:00.0237057 |
| `ReservationServiceTests.Cancellation_UsesExactStartBoundary_AndReleasesOnlyOnce(seconds: 7200, allowed: True, violations: 0)` | Passed | 00:00:00.0011646 |
| `ReservationServiceTests.Cancellation_UsesExactStartBoundary_AndReleasesOnlyOnce(seconds: 7201, allowed: True, violations: 0)` | Passed | 00:00:00.0020695 |
| `ReservationServiceTests.Create_Reservation_Respects_Capacity` | Passed | 00:00:00.0012278 |
| `ReservationServiceTests.FailedGroupBooking_LeavesLastSeatAvailable(input: "guest", error: "已满")` | Passed | 00:00:00.0013698 |
| `ReservationServiceTests.FailedGroupBooking_LeavesLastSeatAvailable(input: "missing", error: "未找到")` | Passed | 00:00:00.0060276 |
| `ReservationServiceTests.Swap_IgnoresOnlySeatsLeavingTheDestination(guestLeavesOnOtherOrder: False)` | Passed | 00:00:00.7940311 |
| `ReservationServiceTests.Swap_IgnoresOnlySeatsLeavingTheDestination(guestLeavesOnOtherOrder: True)` | Passed | 00:00:00.0172011 |
| `ReservationServiceTests.Swap_OnlyValidConfirmationMovesBothOrders(action: "cancel", expected: Cancelled)` | Passed | 00:00:00.0047397 |
| `ReservationServiceTests.Swap_OnlyValidConfirmationMovesBothOrders(action: "confirm", expected: Effective)` | Passed | 00:00:00.0028835 |
| `ReservationServiceTests.Swap_OnlyValidConfirmationMovesBothOrders(action: "full", expected: PendingTarget)` | Passed | 00:00:00.0029209 |
| `ReservationServiceTests.Swap_OnlyValidConfirmationMovesBothOrders(action: "reject", expected: Rejected)` | Passed | 00:00:00.0025501 |
| `ReservationServiceTests.Swap_OnlyValidConfirmationMovesBothOrders(action: "started", expected: PendingTarget)` | Passed | 00:00:00.0023210 |
| `ReservationServiceTests.Swap_OnlyValidConfirmationMovesBothOrders(action: "unauthorized", expected: PendingTarget)` | Passed | 00:00:00.0352608 |
| `ReservationServiceTests.Swap_OnlyValidConfirmationMovesBothOrders(action: "withdraw", expected: Withdrawn)` | Passed | 00:00:00.0036006 |
| `ReservationServiceTests.Third_Violation_Triggers_Ban` | Passed | 00:00:00.0066507 |

### SM.Domain.Tests（17 项）

| 测试 | 结果 | 耗时 |
|---|---|---|
| `DomainTests.BookingRestriction_Third_Violation_Bans_Seven_Days_And_Resets` | Passed | 00:00:00.0003330 |
| `DomainTests.Reservation_AddParticipant_Rejects_Duplicate_And_Capacity` | Passed | 00:00:00.0002063 |
| `DomainTests.Reservation_Create_Adds_Initiator_And_Pending_Status` | Passed | 00:00:00.0001372 |
| `DomainTests.Reservation_RemoveParticipant_Only_Initiator_And_Not_Self` | Passed | 00:00:00.0027656 |
| `DomainTests.Reservation_Status_Transitions_Are_Guarded` | Passed | 00:00:00.0702551 |
| `DomainTests.SwapRequest_Reject_And_Withdraw_Guards` | Passed | 00:00:00.0019941 |
| `DomainTests.SwapRequest_Requires_Approved_Reservations_And_Different_Venues` | Passed | 00:00:00.0004692 |
| `DomainTests.TimeRange_Adjacent_Intervals_Do_Not_Overlap` | Passed | 00:00:00.0000636 |
| `DomainTests.VenueSlot_Must_Be_Exactly_One_Hour` | Passed | 00:00:00.0001815 |
| `DomainTests.VenueSlot_Reserve_Stops_At_Capacity` | Passed | 00:00:00.0063683 |
| `DomainTests.Venue_Can_Be_Deactivated_And_Reactivated` | Passed | 00:00:00.0004745 |
| `SlotBoundaryTests.InvalidQuantity_PreservesOccupiedCount(quantity: -1)` | Passed | 00:00:00.0702660 |
| `SlotBoundaryTests.InvalidQuantity_PreservesOccupiedCount(quantity: 0)` | Passed | 00:00:00.0000335 |
| `SlotBoundaryTests.InvalidQuantity_PreservesOccupiedCount(quantity: 2)` | Passed | 00:00:00.0003047 |
| `SlotBoundaryTests.InvalidQuantity_PreservesOccupiedCount(quantity: 2147483647)` | Passed | 00:00:00.0000285 |
| `SlotBoundaryTests.Midnight_IsInTheNextSlotOnly` | Passed | 00:00:00.0004389 |
| `SlotBoundaryTests.ThirdViolation_StartsExactlySevenDays_ThenNewCycle` | Passed | 00:00:00.0021132 |
