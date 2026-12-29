# 数据库设计（D2）

> 项目：卡2 体育场馆预约 · 路线B
> 技术：EF Core 8 + SQL Server（LocalDB/SQL Server Express 均可）
> 代码落点：`src/SM.Infrastructure/Persistence`

## 1. 表清单

| 表 | 说明 | 关键字段 | 并发/约束 |
|----|------|----------|-----------|
| `Venues` | 场地 | Id、Name、Type、Location、IsActive、CreatedAt | 名称/类型/位置必填 |
| `VenueSlots` | 1 小时时段 | Id、VenueId、StartTime、EndTime、Capacity、OccupiedCount、RowVersion | 唯一索引 `(VenueId, StartTime)`；容量 > 0；RowVersion |
| `Reservations` | 预约 | Id、VenueSlotId、RequesterId、Status、Participants(JSON)、RowVersion、CreatedAt、UpdatedAt、CancelledAt、CancelReason | 发起人/时段外键；Status 枚举；RowVersion |
| `SwapRequests` | 调换申请 | Id、SourceReservationId、TargetReservationId、RequesterId、Status、RequesterConfirmedAt、TargetConfirmedAt、Reason、RowVersion | 源/目标预约外键；RowVersion |
| `BookingRestrictions` | 预约资格 | UserId(PK)、ViolationCount、BannedUntil、LastViolationAt、RowVersion | 一用户一条；RowVersion |
| `ViolationRecords` | 违约历史 | Id、UserId、ReservationId、OccurredAt、Reason | 追加式记录 |
| `AuditLogs` | 审计日志 | Id、ActorId、Action、EntityType、EntityId、Reason、Result、CreatedAt | 管理员操作/审批留痕 |
| `AspNetUsers` 等 | Identity | 账号、角色、密码哈希等 | ASP.NET Core Identity 自动生成 |

**没有 `Participant` / `Participants` 表**。拼场名单只存于 `Reservations.Participants` 的 JSON 列，D2 已用 `sys.tables` 验证表清单。

## 2. Participants JSON 结构

```json
[
  {
    "userId": "8f3c...",
    "displayName": "测试用户1",
    "joinedAt": "2026-12-29T09:00:00",
    "isInitiator": true
  },
  {
    "userId": "1b2d...",
    "displayName": "测试用户2",
    "joinedAt": "2026-12-29T09:05:00",
    "isInitiator": false
  }
]
```

- 发起人必须在名单中且 `isInitiator=true`；
- 同一预约内 `userId` 不重复；
- JSON 列不能建外键/唯一约束，因此校验放在 Domain/Application；
- “我参与的”通过 JSON 内 `userId` 查询翻译，不建表。

## 3. 事务与并发

- `VenueSlot.RowVersion`、`Reservation.RowVersion`、`SwapRequest.RowVersion`、`BookingRestriction.RowVersion` 均由 SQL Server `rowversion` 生成；
- Application 服务在创建、加/移除参与者、取消、审批、强制取消、调换时使用事务；
- `UnitOfWork.SaveChangesAsync` 捕获 `DbUpdateConcurrencyException`，转换为 `ConcurrencyConflictException`，返回中文提示“名额或名单刚被其他操作修改，请刷新后重试”；
- 取消/拒绝/强制取消释放名额；调换确认时先校验两个时段的新占用人数再交换。

## 4. 迁移与种子

- 迁移文件：`src/SM.Infrastructure/Persistence/Migrations/InitialCreate.cs`（及 Designer/Snapshot）；
- 命令：`dotnet ef database update --project src/SM.Infrastructure/SM.Infrastructure.csproj --startup-project src/SM.Infrastructure/SM.Infrastructure.csproj`；
- 应用启动时也会自动执行迁移；
- 种子：3 个场地（容量 3 / 1 / 4）、未来 7 天每天 08:00—22:00 的 14 个 1 小时时段；
- 测试账号：admin@campus.local、user1—user4@campus.local；密码来自 user secrets/环境变量，不入库。

## 5. 数据库设计检查

| 检查 | 结果 |
|------|------|
| 空库可建 | 是（`database update` 已在本机执行） |
| 无 Participant 表 | 已检查 `sys.tables`，无该表 |
| JSON 列存在 | `Reservations.Participants` |
| 并发令牌 | VenueSlot/Reservation/SwapRequest/BookingRestriction 均有 RowVersion |
| 种子可重复 | `DbInitializer` 按名称/时间判重；`IdentitySeeder` 按用户名判重 |
