# 体育场馆预约系统 · 领域设计与 ER 图

第 8 组 · 卡 2-B ｜ D1 · 2026-12-29 ｜ 已复核（参与者存储设计）

[需求说明](../requirements/requirements.md) · [边界案例](rules-boundary.md)

一条预约代表一组人，一个时段可容纳多条预约。容量为 4 的时段中，甲带一人、乙单独预约，共有两张单，占用三席。甲移除同伴后只占一席，再取消整单时也只释放一席。

## 一、实体、值对象与聚合

| 对象 | 建模方式 | 负责的行为 | 必须保持的条件 |
|---|---|---|---|
| Venue 场地 | 实体、聚合根 | 修改场地信息、上架、下架 | 下架后不接受新预约，历史预约可查 |
| VenueSlot 场地时段 | 实体、聚合根 | 预占、释放、核算调换前后人数 | 一个场地一个起点对应一个时段，容量为正，已占人数在 0 与容量之间 |
| Reservation 预约 | 实体、聚合根 | 发起预约、改名单、审核、取消、完成、更换时段 | 发起人恰好一名，账号不重复，终态不可再次扣减或释放 |
| Participant 拼场成员 | 预约内部的值对象 | 记录用户编号、显示名快照、加入时间及是否发起人 | 没有独立生命周期，使用 UserId 判重，仅存于 Participants JSON |
| SwapRequest 调换申请 | 实体、聚合根 | 发起、确认、拒绝、撤回、标记失效 | 两条不同的已通过预约，来自不同场地和发起人，确认时仍须有效 |
| TimeRange 时间区间 | 值对象 | 计算相交、判断是否开场 | 包含开始，不含结束，按完整日期时间比较 |
| BookingRestriction 预约资格 | 按用户维护的聚合根，建议 | 记录本期次数、判断能否预约、到期重置 | 禁约不随场地而变化，解禁时保留历史 |
| ViolationRecord 违约事件 | 资格聚合内的历史实体，建议 | 记录来源预约、发起人及发生时刻 | 一条预约至多产生一次取消违约 |
| AuditLog 审计日志 | 追加式记录 | 追溯状态变化与管理员操作 | 同一事务记录主体、动作、时间与原因 |

聚合根是本组对象统一的修改入口。例如，前台只能请求预约对象“移除某成员”，不能直接替换整个名单。每单只记录本单人数，所以总容量由时段对象把关。应用层在同一个事务中更新名单与时段。

## 二、逻辑 ER 图

```mermaid
erDiagram
    Venue ||--o{ VenueSlot : provides
    VenueSlot ||--o{ Reservation : receives
    AspNetUsers ||--o{ Reservation : requests
    Reservation ||--o{ SwapRequest : source
    Reservation ||--o{ SwapRequest : target
    AspNetUsers ||--o{ SwapRequest : proposes
    AspNetUsers ||--o| BookingRestriction : has
    BookingRestriction ||--o{ ViolationRecord : tracks
    Reservation ||--o| ViolationRecord : triggers
    AspNetUsers ||--o{ AuditLog : acts
    Venue {
        int Id PK
        string Name
        string Type
        string Location
        bool IsActive
        datetime CreatedAt
    }
    VenueSlot {
        int Id PK
        int VenueId FK
        datetime StartTime
        datetime EndTime
        int Capacity
        int OccupiedCount
        binary RowVersion
    }
    Reservation {
        int Id PK
        int VenueSlotId FK
        string RequesterId FK
        string Status
        json Participants
        datetime CreatedAt
        datetime UpdatedAt
        binary RowVersion
    }
    SwapRequest {
        int Id PK
        int SourceReservationId FK
        int TargetReservationId FK
        string RequesterId FK
        int SourceSlotSnapshot
        int TargetSlotSnapshot
        string Status
        datetime RequesterConfirmedAt
        datetime TargetConfirmedAt
        datetime CreatedAt
        binary RowVersion
    }
    AspNetUsers {
        string Id PK
        string UserName
        string DisplayName
        string Email
    }
    BookingRestriction {
        string UserId PK, FK
        int ViolationCount
        datetime BannedUntil
        binary RowVersion
    }
    ViolationRecord {
        int Id PK
        string UserId FK
        int ReservationId FK, UK
        datetime OccurredAt
        string Reason
    }
    AuditLog {
        int Id PK
        string ActorId FK
        string Action
        string EntityType
        string EntityId
        string Reason
        datetime CreatedAt
    }
```

图中类型为逻辑类型，业务编号暂用整数。用户主键为 Identity 的 string 格式 GUID。ApplicationUser 映射到 AspNetUsers，领域层和应用层只接收编号或快照。Participant 是预约内的值对象，TimeRange 由两个时间字段组成，均不单独建表。未确认和未禁约时，相应的确认时间和禁约截止时间允许为空。

### 关联与约束

| 一端 | 另一端 | 关联字段与含义 |
|---|---|---|
| Venue | 0 至多条 VenueSlot | VenueId 指向场地。建议对 VenueId、StartTime 建组合唯一索引 |
| VenueSlot | 0 至多条 Reservation | VenueSlotId 指向时段。允许多笔预约，按实际人数限额 |
| AspNetUsers | 0 至多条 Reservation | RequesterId 指向发起人。通过身份系统提供的 Id 识别用户 |
| Reservation | 0 至多条 SwapRequest | SourceReservationId 和 TargetReservationId 分别指向两张订单，一条申请必须同时具备两端 |
| AspNetUsers | 0 或 1 条 BookingRestriction | UserId 同时为主键和外键。首次累计时创建资格记录 |
| BookingRestriction | 0 至多条 ViolationRecord | UserId 指向资格账户。事件保留历史并按用户查询 |
| Reservation | 0 或 1 条 ViolationRecord | ReservationId 必须唯一，记录一次违约来源 |
| AspNetUsers | 0 至多条 SwapRequest | RequesterId 为发起单的发起人，目标单的发起人负责确认 |
| AspNetUsers | 0 至多条 AuditLog | ActorId 标识操作者，EntityType 和 EntityId 联合定位业务对象 |

图中资格和违约对象是 R4 的建议实现，最终表名、字段类型与索引交由数据负责人确认。调换表建议另外保存申请时的两个时段编号快照，校验过期申请。时段快照只用于比较，不参与级联删除。

### 路线 B 的持久化约定

**2026-12-30 源码复核（Codex 辅助，`dev@c71a7e4`）**　[Participant](../../src/SM.Domain/ValueObjects/Participant.cs) 是预约内的值对象。[EF 映射](../../src/SM.Infrastructure/Persistence/ApplicationDbContext.cs) 用 `OwnsMany` 和 `ToJson("Participants")` 保存集合。[首次迁移](../../src/SM.Infrastructure/Persistence/Migrations/20261229132246_InitialCreate.cs) 在 `Reservations` 表中创建 `Participants` 列（`nvarchar(max)`），未建独立参与者表。JSON 使用下列小驼峰键名，实际读写由 D2 联调验证。

```json
[
  {"userId":"aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa","displayName":"甲","joinedAt":"2026-12-29T09:00:00+08:00","isInitiator":true},
  {"userId":"cccccccc-cccc-4ccc-8ccc-cccccccccccc","displayName":"丙","joinedAt":"2026-12-29T09:05:00+08:00","isInitiator":false}
]
```

发起人的 userId 必须与 RequesterId 相同，且数组中有且仅有一个发起人。若表单没有填写同伴，服务端仍写入本人。按 userId 精确匹配“我参与的”，不能按昵称或字符串片段查询。名单中的账号存在性与去重在写入前检查。数据库层可对列增加 JSON 有效性检查。

### 名额和并发

- 对未结束的时段，OccupiedCount 等于所有待审核和已通过订单的名单人数之和。已取消和已拒绝的订单可以保留原名单作审计，但不计入人数。
- 使用 VenueSlot 与 Reservation 的 RowVersion 同时防止超卖和 JSON 覆盖。调换申请及用户资格记录也建议配置版本校验。创建首条资格记录时还要处理同一用户并发插入。
- 名单和名额共用事务。若一边保存失败，另一边不得单独成功。并发冲突后重新加载，再给出明确提示。
- 每次状态变更写入审计日志。强制取消时必须保留管理员编号、时间和原因。
- D2 验证项为无独立参与者表、JSON 读写后字段一致、按 userId 能找到参与的预约、拒绝或取消后余量恢复。参见 [R1—R5 案例](rules-boundary.md)。

## 三、预约与调换状态机

### 预约状态机

```mermaid
stateDiagram-v2
  state "待审核" as Pending
  state "已通过" as Approved
  state "已拒绝" as Rejected
  state "已取消" as Cancelled
  state "已完成" as Completed
  [*] --> Pending : 提交并预占
  Pending --> Approved : 管理员通过
  Pending --> Rejected : 拒绝并释放
  Pending --> Cancelled : 发起人取消
  Approved --> Cancelled : 取消并释放
  Approved --> Completed : 时段结束
  Rejected --> [*]
  Cancelled --> [*]
  Completed --> [*]
```

| 操作 | 允许条件 | 保存结果 | 对应案例 |
|---|---|---|---|
| 提交 | 场地启用、尚未开始、名单和资格有效、余量充足 | 建立待审核单并预占全员名额 | R1-01、R1-11 |
| 审批 | 管理员操作待审核单 | 通过时不重复占用，拒绝时释放 | R1-10、R1-12 |
| 改名单 | 建议仅允许开场前的待审核或已通过单，由发起人操作 | 加人占一席，减人释放一席，状态不变 | R2-03 至 R2-07 |
| 用户撤销或取消 | 仅发起人，未开场。待审核与已通过均按 R3 处理 | 释放当前全员名额，临近开场仅发起人记一次 | R3-01 至 R3-05、R3-10 |
| 强制取消 | 管理员操作已通过单，填写原因 | 释放名额、留审计、不计违约 | R3-07 |
| 完成 | 已通过且已到结束时间 | 释放占用，历史名单只读，已结束时段不再出售 | 状态复测 |

待审核单逾期处理待确认，暂不新增自动迁移。已拒绝、已取消和已完成均为终态。

### 调换状态机

```mermaid
stateDiagram-v2
  state "待对方确认" as Waiting
  state "已生效" as Applied
  state "已拒绝" as Declined
  state "已撤回" as Withdrawn
  state "已取消（失效）" as Invalid
  [*] --> Waiting : A 提交并确认
  Waiting --> Applied : B 同意且事务提交
  Waiting --> Declined : B 拒绝
  Waiting --> Withdrawn : A 撤回
  Waiting --> Invalid : 原单取消、被拒或时段已变
  Waiting --> Waiting : 名额不足或保存失败
  Applied --> [*]
  Declined --> [*]
  Withdrawn --> [*]
  Invalid --> [*]
```

- 等待时两单保持已通过，场地不提前交换。提交即代表发起方确认。
- B 确认时重新读两单、原时段和当前名单。若原单已经失效，拒绝交换。临时容量不足或写入失败时，回滚本次交换，不落第二次确认。
- 两条预约各自保留发起人和名单，仅交换时段编号。两边人数、时段编号、B 的确认时间和申请状态一起提交。重复点击不能把两单再换回来。
- 取消原预约与撤回调换申请是两种操作。只有取消原预约才会释放该单名额并判断是否违约。

### 资格变化

以用户为单位累计。前两次只记事件，第 3 次从实际违约时刻起禁约 7 天。到期后首次查询即显示可约，首次写入时按新周期计数。历史事件不删除。两笔不同订单同时取消时，由数据层按同一用户协调写入，避免漏计或重复触发。禁约期间已有订单再次产生违约是否延长禁约需讨论，建议保留事件且不自动延长。

## 四、分层与接口清单

### 依赖方向

```mermaid
flowchart TD
 W["SM.Web · 页面和控制器"] --> A["SM.Application · 用例和 DTO"]
 A --> D["SM.Domain · 规则与仓储接口"]
 I["SM.Infrastructure · EF Core 与 SQL Server"] --> D
```

领域项目不引用外部包。应用项目仅依赖领域项目，不能引用 EF Core。基础设施实现仓储与事务接口，负责处理数据库版本冲突。Web 启动入口负责装配，普通控制器只调用应用服务。注册和角色由 Identity 提供。操作者、管理员权限和当前时刻从服务端获取，不能使用表单上传的身份或时间。

### 领域方法

| 对象 | 方法与输入 | 返回或约束 | 规则 |
|---|---|---|---|
| Venue | EnsureBookable() | 下架则拒绝 | R1 |
| TimeRange | Overlaps(other) | 返回两区间是否有公共时间，首尾相接为否 | R1 |
| VenueSlot | Reserve(count)、Release(count) | 数量必须为正，不得超额或减到负数 | R1 |
| Reservation | Create(venueSlotId, organizer, guests, now) | 生成含发起人的待审核单，校验重复账号 | R1、R2 |
| Reservation | AddParticipant(actorId, member)、RemoveParticipant(actorId, userId) | 核验身份和名单，返回人数变化 | R2 |
| Reservation | Approve()、Reject(reason)、Complete(now, endTime) | 只允许状态机中的转移，拒绝时报告释放人数 | 审批 |
| Reservation | Cancel(actorId, now, startTime)、ForceCancel(adminId, now, reason) | 返回释放人数、是否违约、责任人 | R3 |
| BookingRestriction | EnsureEligible(now)、RecordViolation(reservationId, now) | 校验禁约，按来源去重并计算截止时刻 | R4 |
| SwapRequest | Propose(from, to, actorId, now)、Decline(actorId)、Withdraw(actorId) | 记录快照及确认人，终态不可重复操作 | R5 |
| SwapRequest | Confirm(actorId, now)、Invalidate(reason) | 仅对方发起人可确认，失效不可复用 | R5 |
| SwapPolicy | Evaluate(from, to, slotX, slotY, now) | 重新校验状态、时间、场地、容量，给出两个新人数 | R5 |
| Reservation | ChangeSlot(newSlotId) | 仅供校验通过的调换用例调用，名单不变 | R5 |

### 仓储与事务接口

| 接口 | 主要方法 | 数据负责人需要保证的结果 |
|---|---|---|
| IVenueRepository | FindAsync(id)、ListEnabledAsync(type, date) | 查询场地状态，列表可按类型和日期筛选 |
| IVenueSlotRepository | GetAsync(id)、ListByVenueAsync(venueId, date) | 返回起止时刻、容量、已占数、版本 |
| IReservationRepository | GetAsync(id)、AddAsync(order)、ListMineAsync(userId, role) | 支持发起和参与两种检索，名单完整回读，去重 |
| IReservationRepository | HasOverlapAsync(userIds, range, excludedIds) | 查待审核和已通过预约，调换时排除正在交换的两单 |
| IUserDirectory | ResolveAsync(userIds) | 返回存在的账号及显示名，不向领域层暴露 Identity 类型 |
| IRestrictionRepository | GetOrCreateAsync(userId)、HasViolationAsync(reservationId) | 同一用户更新受并发保护，来源预约唯一 |
| ISwapRequestRepository | GetAsync(id)、AddAsync(request)、ListPendingAsync(reservationId) | 支持按原单找出未完成申请，更新时校验版本 |
| IUnitOfWork | ExecuteAsync(operation) | 事务中读、校验、写入并提交，失败整体回滚，转换并发错误 |

暂按同一工作单元跟踪已加载对象，新增对象显式 Add，修改由统一提交保存。IUserDirectory 和 IUnitOfWork 作为抽象放领域项目的接口目录。时钟可使用 .NET 8 的 TimeProvider，测试时固定时间。

### 应用层提供给页面和后台的服务

| 服务方法 | 页面传入 | 成功返回 | 失败示例 |
|---|---|---|---|
| IVenueQuery.ListAsync / DetailAsync | 类型、日期或场地编号 | VenueDto，含可约时段和余量 | 场地已下架 |
| IReservationService.CreateAsync | CreateReservationDto，含 VenueSlotId、GuestUserIds | ReservationDto，含编号、状态、人数 | 该时段已满 |
| IReservationService.ListMineAsync | 发起或参与、状态、页码 | 当前用户的预约列表 | 请先登录 |
| IReservationService.AddAsync / RemoveAsync | 预约编号、目标账号编号 | 更新后的名单和剩余名额 | 仅发起人可修改名单 |
| IReservationService.CancelAsync | 预约编号 | CancellationDto，含释放数、违约标记和禁约截止时间 | 已开场，无法自行取消 |
| IRestrictionQuery.GetMineAsync | 无 | EligibilityDto，含是否可约、次数和截止时间 | 请先登录 |
| IAdminReservationService.ReviewAsync / ForceCancelAsync | 预约编号、审批决定或原因 | 处理后状态，强制取消保留审计 | 无管理权限 |
| ISwapService.ProposeAsync | 发起单编号、目标单编号 | SwapDto，含申请编号和待确认状态 | 请选择另一场地的有效预约 |
| ISwapService.ConfirmAsync / DeclineAsync / WithdrawAsync | 申请编号 | 最终状态及本人时段 | 原时段已变化，请重新申请 |

统一结果建议包含是否成功、业务错误码、中文提示和数据。列表只返回本人可见字段，调换候选单不公开其他用户的完整名单。服务端二次核验操作对象的归属。数据库异常不得直接返回页面。

### 一次操作中哪些修改必须一起保存

1. **创建和加人**　查资格与账号，校验时间、名单及容量。按实际新增人数预占，同时保存名单。若按个人防重叠，跨场地并发还需要按账号协调写入，单独锁时段不足以覆盖。
2. **取消**　确认操作者和原状态，按服务器时刻计算剩余时间。一次写入取消状态和释放名额，并在需要时写违约事件和账号资格。重复请求不产生新事件。
3. **调换**　按固定编号顺序读取两单和两时段，核对申请快照与两人身份。X 新人数等于 X 原人数减 A 单人数再加 B 单人数，Y 反向计算。两边都满足容量才交换。任一步失败不写入部分结果。

用户身份取自登录票据的 NameIdentifier。调换确认需要同时复核申请双方的预约和当前时段。数据层通过 IAuditLogRepository.AppendAsync(entry) 在状态变更的事务内写入审计。D2 由数据负责人确认索引及字段映射，前后台共同核对操作入口与提示。
