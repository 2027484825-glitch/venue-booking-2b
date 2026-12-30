# 同一场拼场，谁能移除参与者？

D7 防止越权访问 · 2026 年 12 月 30 日 · 项目验证记录

## 同一笔预约的两种视图

预约 #1 由 user1 发起，user2、user3 参加。用普通窗口和无痕窗口分别登录 user1 和 user2，查看同一笔待审核预约。两个账号看到的名单相同。只有发起人的页面提供移除其他成员的操作。

[发起人页面](../../../personal/202421054009/images/d2/owner.png) · [参与者页面](../../../personal/202421054009/images/d2/participant.png)

## 应用服务如何判断

页面能说明用户看到了哪些按钮。为了判断服务是否也会拒绝无权操作的参与者，两个用例分别创建相同的三人预约，先调用 `GetAsync` 查看，再调用 `RemoveParticipantAsync` 移除 user3。只改变操作人，两个操作人均为普通用户。

[ReservationService](../../../../src/SM.Application/Services/ReservationService.cs) 允许参与者查看本单。移除时另行检查 `reservation.IsRequester(actorId)`。测试在调用后清空 EF 跟踪缓存，重新读取名单、占位数、发起人和状态。

| 操作人 | 查看 | 移除 user3 | 回读名单 | 已占人数 |
|---|---|---|---|---|
| user2，参与者 | 允许 | 拒绝，提示“仅预约发起人可以移除参与者。” | user1、user2、user3 | 3 → 3 |
| user1，发起人 | 允许 | 成功 | user1、user2 | 3 → 2 |

两次回读的发起人和预约状态都没有改变。拒绝操作后还要看名单和占位数，才能排除方法返回失败却已经扣减名额的情况。

## 测试记录与复现

2026-12-30 15:35，在 `c71a7e4` 的临时副本中，使用原 `SM.Application.Tests.csproj` 运行 [D7OwnershipTests.cs](D7OwnershipTests.cs)。两个用例各用一个 EF Core InMemory 数据库。以下为当次输出节选。

```text
Passed SM.Application.Tests.D7OwnershipTests.Participant_can_view_but_cannot_remove_user3 [668 ms]
Actor=user2; target=user3; view=allowed; before: members=3, occupied=3
After: allowed=False; members=user1,user2,user3; occupied=3
Passed SM.Application.Tests.D7OwnershipTests.Owner_can_remove_user3_and_release_one_seat [17 ms]
Actor=user1; target=user3; view=allowed; before: members=3, occupied=3
After: allowed=True; members=user1,user2; occupied=2
Total tests: 2
     Passed: 2
```

为便于在仓库中单独复现，同目录提供 [独立测试项目](D7Ownership.Tests.csproj)，引用小组的领域层、应用层和基础设施层。它不改变原解决方案的测试集合。在仓库根目录执行以下命令。

```powershell
dotnet test docs/microcourse/202421054009/d2/D7Ownership.Tests.csproj --logger "console;verbosity=detailed"
```

用例直接传入操作人编号，没有经过 HTTP 请求、Cookie 或 SQL Server，也没有改动网页中的预约 #1。本记录用于说明项目已有的权限判断。微课的独立 AI 对照实验另行记录。
