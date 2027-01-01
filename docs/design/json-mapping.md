# Participants JSON 映射与查询（D2）

> 对应路线B：拼场参与者用 JSON 字段存储，不建独立 Participant 表。

## 1. EF Core 配置

`ApplicationDbContext.OnModelCreating`：

```csharp
builder.Entity<Reservation>(b =>
{
    b.OwnsMany(r => r.Participants, p =>
    {
        p.ToJson("Participants");
        p.Property(x => x.UserId).HasJsonPropertyName("userId").HasMaxLength(450);
        p.Property(x => x.DisplayName).HasJsonPropertyName("displayName").HasMaxLength(64);
        p.Property(x => x.JoinedAt).HasJsonPropertyName("joinedAt");
        p.Property(x => x.IsInitiator).HasJsonPropertyName("isInitiator");
    });
});
```

- 参与者是 `Reservation` 内部的 owned collection；
- 数据库列为 `Reservations.Participants`，类型为 NVARCHAR(MAX) JSON；
- 不生成 `Participants` 表；
- `Participant` 是 Domain 值对象，Domain 不引用 EF Core。

## 2. 查询

“我参与的”：

```csharp
db.Reservations.Where(r =>
    r.RequesterId == userId || r.Participants.Any(p => p.UserId == userId));
```

- EF Core 8 将 JSON 中 `userId` 翻译为 SQL Server JSON 函数；
- 如翻译或性能有问题，由周子然在 D2/D3 用 SQL Server JSON 函数优化，但**不能新建 Participant 表**；
- 同一用户在同一 VenueSlot 只能有一条有效占位（Q2），由 `HasActiveSeatAsync` 校验。

## 3. 校验责任

| 规则 | 落点 |
|------|------|
| 参与者必须是注册用户 | `IUserDirectory` + `ReservationService` |
| 同一用户不能重复 | `Reservation.AddParticipant` |
| 发起人不能移除自己 | `Reservation.RemoveParticipant` |
| 仅发起人可改名单 | `ReservationService` + Domain |
| 总人数不超容量 | `VenueSlot.Reserve` + `Reservation.AddParticipant` |
| 并发修改名单 | `Reservation.RowVersion` + `UnitOfWork` 捕获并发异常 |

## 4. 验证

- 迁移后 `sys.tables` 中无 Participant 表；
- InMemory 冒烟测试已创建/查询 `Participants` JSON 集合；
- D3 在 SQL Server 复查 `sys.tables`，未发现 `Participant` 或 `Participants` 表。增删名单后人数和已占人数同步从 3 降至 2，再恢复到 3。按时段展开有效预约的 JSON 名单，未发现重复用户、超容量或占位不符。见 [D3 复验](../test/d3-infra.md)。
