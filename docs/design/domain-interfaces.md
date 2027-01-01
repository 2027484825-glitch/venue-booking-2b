# 体育场馆预约系统 · 领域接口清单

D2 · 2026-12-30 · 领域与架构 · 基于 dev 的 `5bef9d9`，对照 `ed1f20c` 和 `b9fa3af`

[ER 图](er.md)第四节记录了初步设计。本清单用当前源码中的接口名，供前台、后台和数据层联调。方法签名省略末尾可选的 `CancellationToken cancellationToken = default`。应用服务签名未改动。参见 [D2 自动测试和网站验证](../personal/202421054029/d2-verification.md)。

## 1. 从业务操作找到代码

| 规则 | 应用入口 | 领域行为与数据变化 | [边界案例](rules-boundary.md) |
|---|---|---|---|
| R1 预约 | IReservationService.CreateAsync | VenueSlot.EnsureBookable 检查时段，Reservation.Create 加入发起人。校验完整名单后统一 Reserve 人数，拒绝时 Release。审批通过不再扣一次。 | R1-03、05、12 |
| R2 改名单 | AddParticipantAsync、RemoveParticipantAsync | 按当前登录者校验发起人。加人先检查时段总余量，再用 AddParticipant 修改 JSON 名单，移除走 RemoveParticipant，同一事务增减名额。 | R2-05、10、13、14 |
| R3 取消 | CancelAsync、ForceCancelAsync | 开场前按剩余时间判断。恰好两小时免费，少一秒记发起人一次。强制取消保留原因及审计。 | R3-01、03、04、07 |
| R4 资格 | GetRestrictionAsync、CreateAsync、AddParticipantAsync | BookingRestriction.RecordViolation 累计。IsBanned 判断截止时间，ResetIfExpired 清本期次数。历史违约单独保存。 | R4-04、05、09、10 |
| R5 调换 | ISwapService.CreateAsync、ConfirmAsync、RejectAsync、WithdrawAsync | SwapRequest.Create 建申请。确认时重新读取双方状态、人数、时段及容量，按目标时段排除换出单，再检查其他订单。ConfirmByTarget 和两单 ChangeSlot 一起提交。 | R5-02、07、10、16、17 |

**调换校验示例。** 甲场原占 3 人，换出 2 人、换入 1 人，结果为 2。乙场原占 2 人，换出 1 人、换入 2 人，结果为 3。若乙场容量为 2，调换失败，两边保持 3、2，不先改甲场。

## 2. 页面和后台调用的应用服务

Web 从登录信息取得操作者 ID 和管理权限。表单只提交业务参数，不信任客户端传来的权限标记。先检查 [ServiceResult](../../src/SM.Application/Common/ServiceResult.cs) 的 IsSuccess，失败时读 Error，成功时读取 Message 及泛型结果 Data。

初稿中的 IVenueQuery 对应 IVenueService 和预约服务的时段查询。审批、禁约查询均归入 IReservationService。调换的 ProposeAsync、DeclineAsync 对应现有 CreateAsync、RejectAsync。对接时以以下声明为准。

### [IReservationService](../../src/SM.Application/Interfaces/IReservationService.cs)

```csharp
Task<ServiceResult<IReadOnlyList<VenueSlotDto>>> GetSlotsAsync(int venueId, DateTime date);
Task<ServiceResult<VenueSlotDto>> GetSlotAsync(int venueSlotId);
Task<ServiceResult<ReservationDto>> CreateAsync(int venueSlotId, string currentUserId, string currentDisplayName, IReadOnlyCollection<string> participantInputs);
Task<ServiceResult<IReadOnlyList<ReservationDto>>> ListMineAsync(string userId);
Task<ServiceResult<ReservationDto>> GetAsync(int id, string currentUserId, bool isAdmin);
Task<ServiceResult<ReservationDto>> CancelAsync(int id, string currentUserId);
Task<ServiceResult<ReservationDto>> AddParticipantAsync(int id, string actorId, string userInput);
Task<ServiceResult<ReservationDto>> RemoveParticipantAsync(int id, string actorId, string participantUserId);
Task<ServiceResult<IReadOnlyList<ReservationDto>>> AdminListAsync(ReservationStatus? status, int? venueId, string? userId);
Task<ServiceResult<ReservationDto>> ApproveAsync(int id, string adminId);
Task<ServiceResult<ReservationDto>> RejectAsync(int id, string adminId, string? reason);
Task<ServiceResult<ReservationDto>> ForceCancelAsync(int id, string adminId, string reason);
Task<ServiceResult<ReservationDto>> CompleteAsync(int id, string adminId);
Task<ServiceResult<BookingRestrictionDto>> GetRestrictionAsync(string userId);
Task<ServiceResult<AdminDashboardDto>> GetDashboardAsync();
```

### [ISwapService](../../src/SM.Application/Interfaces/ISwapService.cs)

```csharp
Task<ServiceResult<SwapRequestDto>> CreateAsync(int sourceReservationId, int targetReservationId, string requesterId);
Task<ServiceResult<IReadOnlyList<SwapRequestDto>>> ListMineAsync(string userId);
Task<ServiceResult<SwapRequestDto>> ConfirmAsync(int id, string actorId);
Task<ServiceResult<SwapRequestDto>> RejectAsync(int id, string actorId, string? reason);
Task<ServiceResult<SwapRequestDto>> WithdrawAsync(int id, string actorId, string? reason);
```

### [IVenueService](../../src/SM.Application/Interfaces/IVenueService.cs)

```csharp
Task<ServiceResult<IReadOnlyList<VenueDto>>> ListAsync(bool includeInactive);
Task<ServiceResult<VenueDto>> GetAsync(int id);
Task<ServiceResult<VenueDto>> CreateAsync(string name, string type, string location);
Task<ServiceResult<VenueDto>> UpdateAsync(int id, string name, string type, string location);
Task<ServiceResult> ToggleActiveAsync(int id);
```

## 3. 领域层依赖的时钟、账号和仓储

SM.Domain 只声明抽象。SM.Application 组织用例，SM.Infrastructure 实现读写，Web 负责装配。名单用 Reservation.Participants 保存，按用户编号判断参与关系，不增加独立成员仓储。时间区间左闭右开，时钟可替换以验证临界时间。

### [IClock](../../src/SM.Domain/Abstractions/IClock.cs)

```csharp
DateTime Now { get; }
```

### [IUserDirectory](../../src/SM.Domain/Abstractions/IUserDirectory.cs)

```csharp
Task<UserInfo?> FindByIdAsync(string userId);
Task<UserInfo?> FindByUserNameOrEmailAsync(string input);
Task<IReadOnlyList<UserInfo>> SearchAsync(string query);
```

### [IAuditLogRepository](../../src/SM.Domain/Repositories/IAuditLogRepository.cs)

```csharp
Task<List<AuditLog>> ListRecentAsync(int take);
Task AddAsync(AuditLog log);
```

### [IBookingRestrictionRepository](../../src/SM.Domain/Repositories/IBookingRestrictionRepository.cs)

```csharp
Task<BookingRestriction?> GetByUserIdAsync(string userId);
Task AddAsync(BookingRestriction restriction);
```

### [IReservationRepository](../../src/SM.Domain/Repositories/IReservationRepository.cs)

```csharp
Task<Reservation?> GetByIdAsync(int id);
Task<List<Reservation>> ListByUserAsync(string userId);
Task<List<Reservation>> ListAllAsync(ReservationStatus? status = null, int? venueId = null, string? userId = null);
Task<List<Reservation>> ListActiveBySlotAsync(int venueSlotId);
Task<bool> HasActiveSeatAsync(int venueSlotId, string userId, int? excludeReservationId = null);
Task<int> CountByStatusAsync(ReservationStatus status);
Task AddAsync(Reservation reservation);
```

### [ISwapRequestRepository](../../src/SM.Domain/Repositories/ISwapRequestRepository.cs)

```csharp
Task<SwapRequest?> GetByIdAsync(int id);
Task<List<SwapRequest>> ListByUserAsync(string userId);
Task<List<SwapRequest>> ListPendingByReservationAsync(int reservationId);
Task<bool> HasPendingAsync(int sourceReservationId, int targetReservationId);
Task AddAsync(SwapRequest request);
```

### [IUnitOfWork](../../src/SM.Domain/Repositories/IUnitOfWork.cs)

```csharp
Task<int> SaveChangesAsync();
Task<ITransaction> BeginTransactionAsync();
```

### [ITransaction](../../src/SM.Domain/Repositories/IUnitOfWork.cs)

```csharp
Task CommitAsync();
Task RollbackAsync();
```

### [IVenueRepository](../../src/SM.Domain/Repositories/IVenueRepository.cs)

```csharp
Task<Venue?> GetByIdAsync(int id);
Task<List<Venue>> ListAsync(bool includeInactive);
Task AddAsync(Venue venue);
```

### [IVenueSlotRepository](../../src/SM.Domain/Repositories/IVenueSlotRepository.cs)

```csharp
Task<VenueSlot?> GetByIdAsync(int id);
Task<List<VenueSlot>> ListByIdsAsync(IEnumerable<int> ids);
Task<List<VenueSlot>> ListByVenueAndDateAsync(int venueId, DateTime date);
Task<bool> ExistsAsync(int venueId, DateTime startTime);
Task AddRangeAsync(IEnumerable<VenueSlot> slots);
```

### [IViolationRecordRepository](../../src/SM.Domain/Repositories/IViolationRecordRepository.cs)

```csharp
Task<List<ViolationRecord>> ListByUserAsync(string userId);
Task AddAsync(ViolationRecord record);
```

## 4. 联调时的核对点

- 预约：同一 VenueSlot 的发起人与参与者均走 HasActiveSeatAsync。该方法按时段判重，不能据此推断所有跨场地时间重叠都会拦截。
- 名单：测试账号添加后重读详情和“我参与的”，检查 [Participants 映射](../../src/SM.Infrastructure/Persistence/ApplicationDbContext.cs)、显示名快照、人数及剩余容量。
- 事务：通过 BeginTransactionAsync 开始，保存成功后 CommitAsync。若中途失败，核对回滚后名单、时段人数、申请状态和审计。两个请求同时争最后一席时，最终只能增加一人。
- 权限：登录用户编号由服务端传入。参与者直接调用移除接口也应失败，管理员接口另行验证角色。

### D2 联调示例

- 前台创建和加人时填写用户名或邮箱。两个输入解析为同一用户编号时，只能占一席。移除时传参与者的用户编号。失败时显示 `ServiceResult.Error`，保留可修改的输入，重新读取时段余量。已取消的单据不再显示取消入口。
- 数据层核对 `HasActiveSeatAsync` 时，甲单从 A 换到 B，应在 B 排除即将换出的乙单，仍需检查 B 的第三张单。反向检查同理。用独立上下文重读两边的占用、名单和申请状态，验证事务结果。

### D3 服务联调结果

- 开场起，服务拒绝增删名单。页面继续隐藏相应入口，直接提交也不能绕过校验。移除参与者不记违约，参与者不能取消整单。
- 发起人取消按服务端时间计算。距开场恰好两小时免费，少一秒记一次。成功后刷新列表和时段余量，重复提交不会多退名额。
- 管理员只能在时段结束后（含结束时刻）将已通过预约标为完成。完成后释放整单占位，历史名单保留。D4 管理端按此条件显示操作。
- 接口和数据库结构不变。见[可重跑的测试和网站记录](../test/domain-d3/README.md)。
