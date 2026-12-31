# D7 防止越权访问 · 能看名单就能改名单吗？

周子然，2026 年 12 月 31 日。实验对象为有效预约中的普通用户。发起人 user1 与参与者 user2、user3 占满一个三人时段，user4 有注册账号但未参加这笔预约。

## 提问和原始回答

本轮工具为 Codex。以下保留 D3 的提问和回答原文。提出问题时已有 D2 的两个测试，随后在 D3 扩展为四组对照。

> 拼场里，能看到名单的人都能移除队友吗？怎样验证权限和占位数？

> 能看到名单的人不一定能移除队友。按本项目规则，在一笔有效预约中，普通参与者能查看名单，只有发起人可以移除其他参与者，发起人也不能移除自己。名单外的普通用户既不能查看，也不能移除。
>
> 验证时用同一份三人预约，分别让发起人、参与者和名单外用户尝试移除第三人，再让发起人尝试移除自己。每次从原始状态开始。只有第一种操作应成功，名单人数和时段占位都从 3 降到 2。其余操作应被拒绝，两项都保持 3。清空跟踪缓存后再查库，还要核对留下的是哪两个人。这里假设该时段只有这一笔预约。

## 反例与修正

[D2 的 AI 辅助测试](../d2/D7OwnershipTests.cs)只比较发起人和普通参与者。这两个人确实都能查看预约，因此辅助方法 `CheckRemoval` 对查看结果统一写了 `Assert.True(view.IsSuccess, view.Error)`。第三种身份可以检验这个断言的适用范围。

在临时副本中，给测试目录增加已注册的 user4，把 `Enumerable.Range(1, 3)` 改为 `Enumerable.Range(1, 4)`，保留原辅助方法，增加以下入口。

```csharp
[Fact]
public Task Outsider_try_original_check() => CheckRemoval("user4", false);
```

[旧断言的实测输出](probe.txt)显示原两项通过，新增项在查看步骤失败，提示“无权查看该预约。”服务已经正确拒绝，但旧断言要求所有人查看成功，导致后面的移除权限根本没有被检查。该反例揭示了旧测试的覆盖缺口。D3 回答对四种身份与操作的预测均与实测一致。

[修订用例](AccessTests.cs)用 `canView` 和 `canRemove` 分别表达两项预期。拒绝查看时还要求返回数据为空，然后单独验证移除调用。每轮从三人名单开始，操作后清空 EF 跟踪，再核对具体成员、占位、发起人和订单状态。

## 四组结果

| 操作 | 查看本单 | 移除结果 | 回读名单 | 时段占位 |
|---|---|---|---|---|
| user1 移除 user3 | 允许 | 成功 | user1、user2 | 3 → 2 |
| user2 移除 user3 | 允许 | 拒绝，仅发起人可移除 | user1、user2、user3 | 3 → 3 |
| user4 移除 user3 | 拒绝 | 拒绝，仅发起人可移除 | user1、user2、user3 | 3 → 3 |
| user1 移除自己 | 允许 | 拒绝，发起人不能移除自己 | user1、user2、user3 | 3 → 3 |

[四组全部通过](results.txt)。对比前两行，同一份名单、同一个被移除人，换操作人就改变了结果。对比第一行和第四行，同一个发起人也受移除对象限制。

## 结论与复现

[控制器](../../../../src/SM.Web/Controllers/ReservationsController.cs)从当前登录身份取得操作人编号。[应用服务](../../../../src/SM.Application/Services/ReservationService.cs)分别检查查看和移除权限，[预约实体](../../../../src/SM.Domain/Entities/Reservation.cs)再检查移除对象。页面按钮差异见 [D2 截图](../d2/README.md)。

```powershell
dotnet test docs/microcourse/202421054009/d3/D7Access.Tests.csproj --logger "console;verbosity=detailed"
```

四项用例分别使用独立的 EF Core InMemory 数据库，直接调用应用服务，没有经过浏览器身份验证。SQL Server 对参与者移除失败、发起人移除成功及重新添加的复核另见[数据库报告](../../../test/d3-infra.md)。当同一时段存在多笔预约时，应按所有有效预约汇总占位。
