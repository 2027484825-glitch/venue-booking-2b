# 权限命名与路由约定（D2）

> 项目：卡2 体育场馆预约 · 路线B
> 编写：卢柳妍
> 版本：D2
> 用途：统一角色、策略、控制器、URL、HTTP 方法和错误处理；D2 已按此实现，D3 继续联调/越权测试。

## 1. 命名约定

### 1.1 角色与策略

| 类型 | 名称 | 值 | 位置 |
|------|------|----|------|
| 角色 | 管理员 | `Admin` | `SM.Domain/Constants/RoleNames.cs` |
| 角色 | 普通用户 | `User` | 同上 |
| 策略 | 管理员策略 | `RequireAdmin` | `SM.Application/Common/Security/Policies.cs` |

```csharp
// 注册
options.AddPolicy(Policies.RequireAdmin, policy =>
    policy.RequireRole(RoleNames.Admin));
```

- 角色名用英文常量，不用中文、不用魔法字符串。
- 注册页面不提供角色选择；注册只加 `User`。
- 管理员角色只通过种子/管理员操作产生。
- 不在 View 中拼接角色字符串；需要判断时用 `User.IsInRole(RoleNames.Admin)`。

### 1.2 用户 Id

- 所有 `RequesterId`、`Participant.UserId` 使用 Identity 的 string 主键（GUID）。
- 当前用户 Id 从 `User.FindFirstValue(ClaimTypes.NameIdentifier)` 获取。
- 表单/URL 中的 `userId`、`requesterId` 只作为查询条件或目标对象，不能作为“当前登录用户”的依据。

### 1.3 控制器与 ViewModel

| 类型 | 约定 | 示例 |
|------|------|------|
| 前台控制器 | 复数资源名 + `Controller` | `VenuesController`、`ReservationsController`、`SwapsController` |
| 账户控制器 | `AccountController` | 登录/注册/退出/拒绝访问 |
| 后台控制器 | `Areas/Admin/Controllers`，继承 `AdminControllerBase` | `Admin/Controllers/ReservationsController` |
| ViewModel | `XxxViewModel`，放 `SM.Web/ViewModels` 或 `Areas/Admin/ViewModels` | `LoginViewModel`、`ReservationCreateViewModel` |
| 应用服务 | `IXxxService` / `XxxService`，放 `SM.Application` | `IVenueService`、`IReservationService` |
| DTO | `XxxDto` | `VenueListItemDto`、`ReservationDto` |
| 领域实体 | 单数 PascalCase | `Venue`、`VenueSlot`、`Reservation`、`SwapRequest` |

- Controller 不直接写核心业务规则；规则在 Domain/Application。
- Controller 不直接用 DbContext；通过 Application 服务接口。
- 视图不写业务判断和数据库查询；只做展示与体验性隐藏。

## 2. 路由表

### 2.1 公共/账户

| URL | HTTP | 控制器/动作 | 说明 |
|-----|------|-------------|------|
| `/` | GET | Home/Index | 首页/导航 |
| `/Account/Login` | GET/POST | Account/Login | 登录；GET 显示，POST 提交 |
| `/Account/Register` | GET/POST | Account/Register | 注册 |
| `/Account/Logout` | POST | Account/Logout | 退出；仅 POST |
| `/Account/AccessDenied` | GET | Account/AccessDenied | 拒绝访问提示 |
| `/Venues` | GET | Venues/Index | 启用场地列表；支持 type/location/sort |
| `/Venues/Details/{id:int}` | GET | Venues/Details | 场地详情与时段余量 |
| `/Venues/Slots` | GET | Venues/Slots | 按日期查时段（可选，按页面实现） |

### 2.2 普通用户

| URL | HTTP | 控制器/动作 | 说明 |
|-----|------|-------------|------|
| `/Reservations/Create` | GET/POST | Reservations/Create | 创建预约；POST 防伪 |
| `/Reservations/My` | GET | Reservations/My | 我发起/我参与的预约 |
| `/Reservations/Details/{id:int}` | GET | Reservations/Details | 详情；服务端校验归属/参与 |
| `/Reservations/Cancel/{id:int}` | POST | Reservations/Cancel | 取消自己的预约；R3；防伪 |
| `/Reservations/{id:int}/Participants` | POST | Reservations/AddParticipant | 发起人添加参与者 |
| `/Reservations/{id:int}/Participants/{userId}/Remove` | POST | Reservations/RemoveParticipant | 发起人移除参与者 |
| `/Reservations/{id:int}/Participants` | GET | Reservations/Participants | 名单管理页（可选） |
| `/Swaps/Create` | GET/POST | Swaps/Create | 发起调换；防伪 |
| `/Swaps/My` | GET | Swaps/My | 我发起/待我确认 |
| `/Swaps/Confirm/{id:int}` | POST | Swaps/Confirm | 对方确认；防伪 |
| `/Swaps/Reject/{id:int}` | POST | Swaps/Reject | 对方拒绝；防伪 |
| `/Swaps/Withdraw/{id:int}` | POST | Swaps/Withdraw | 发起方撤回；防伪 |

> 具体 `Create` 用 GET（选时段）还是 GET/POST 一体，可按叶娴雅页面实现调整；URL 语义和权限不变。

### 2.3 管理后台

| URL | HTTP | 控制器/动作 | 说明 |
|-----|------|-------------|------|
| `/Admin` | GET | Admin/Dashboard/Index | 后台首页 |
| `/Admin/Dashboard` | GET | Admin/Dashboard/Index | 同上 |
| `/Admin/Venues` | GET | Admin/Venues/Index | 场地列表（含下架） |
| `/Admin/Venues/Create` | GET/POST | Admin/Venues/Create | 新增场地 |
| `/Admin/Venues/Edit/{id:int}` | GET/POST | Admin/Venues/Edit | 编辑场地 |
| `/Admin/Venues/Toggle/{id:int}` | POST | Admin/Venues/Toggle | 上架/下架 |
| `/Admin/Reservations` | GET | Admin/Reservations/Index | 全部预约/筛选 |
| `/Admin/Reservations/Details/{id:int}` | GET | Admin/Reservations/Details | 预约详情 |
| `/Admin/Reservations/Approve/{id:int}` | POST | Admin/Reservations/Approve | 通过 |
| `/Admin/Reservations/Reject/{id:int}` | POST | Admin/Reservations/Reject | 拒绝；释放名额 |
| `/Admin/Reservations/ForceCancel/{id:int}` | POST | Admin/Reservations/ForceCancel | 强制取消；原因；审计；不记违约 |

- 后台控制器统一继承 `AdminControllerBase`，由策略保护。
- 后台 Action 不再接受 `requesterId` 等身份参数；管理员身份由票据决定。
- 强制取消必须有原因（表单字段），写审计；不能复用普通取消逻辑导致误记违约。

## 3. HTTP 方法与状态

### 3.1 方法

- 查询用 GET；创建/修改/删除/审批/取消/确认/拒绝用 POST。
- 不用 GET 执行状态变更（避免被浏览器预取/第三方链接触发）。
- POST 成功后用 PRG：`RedirectToAction`，不直接 `return View()`，避免刷新重复提交。
- POST 使用 `[ValidateAntiForgeryToken]`；表单用 Tag Helper 自动带令牌。
- 局部刷新/AJAX 时也要带防伪令牌，并处理失败分支（不能静默无反应）。

### 3.2 路由约束

- 整数 id 用 `{id:int}` 约束，非法 id 在路由层拒绝；不要在 Action 里才炸。
- 后台区域路由 `{area:exists}/{controller=Dashboard}/{action=Index}/{id?}` 放在默认路由前。
- 不把敏感数据放在 URL 查询串；筛选条件可放，但要有服务端范围限制。
- 分页参数用 `page`（从 1 开始）；无效值回退第 1 页；不要相信超大 page size。

### 3.3 响应与错误

| 场景 | 预期 | 说明 |
|------|------|------|
| 未登录访问受限页 | 跳转 `/Account/Login?returnUrl=...` | 登录后仅允许本地 returnUrl |
| 已登录无角色访问 `/Admin` | AccessDenied/403 | 不显示后台数据 |
| 已登录但操作非本人数据 | 403/拒绝访问 | 不修改数据；提示“无权操作该预约” |
| 资源不存在 | 404 | 不伪造成功；不返回 500 |
| 并发冲突 | 409/页面提示 | 中文“名额刚被占用，请刷新后重试”；不抛 500 |
| 校验失败 | 返回表单 + 中文错误 | 保留用户输入；不吞异常 |
| 未处理异常 | 500 错误页/日志 | 不向用户暴露堆栈/连接串 |
| 防伪失败 | 400 | 表单缺令牌/令牌过期 |

> 403 与 404 的选择按团队安全口径统一：本项目对“已登录但不是你的数据”用 403/拒绝访问，对“不存在”用 404。越权测试要检查“数据未变化”，不能只看页面提示。

### 3.4 导航可见性

- Shared 布局中，管理员入口用 `User.IsInRole(RoleNames.Admin)` 控制显示；
- 普通用户隐藏入口只是体验；`/Admin` 的服务端策略必须独立成立；
- 视图中不使用 `if (User.Identity.IsAuthenticated)` 代替业务权限判断；
- “我的预约”只显示自己的；管理员的全部预约在 `/Admin`。

## 4. 服务端校验位置

| 校验 | 位置 | 说明 |
|------|------|------|
| 是否登录 | Controller `[Authorize]` | 过滤器/特性 |
| 是否管理员 | `AdminControllerBase` 策略 | 角色/策略 |
| 数据归属 | Application 服务/领域方法 | `RequesterId == currentUserId`；不能只靠 Controller 的 id 判断 |
| 角色/状态/容量/禁约 | Domain/Application | R1—R5 规则 |
| 表单字段格式 | ViewModel DataAnnotations + ModelState | 客户端提示 + 服务端复验 |
| 防伪 | POST 特性/全局过滤器 | 不能关闭 |
| 并发 | RowVersion + DbUpdateConcurrencyException | 捕获并转中文提示 |

**调用链示例（取消预约）**

```text
POST /Reservations/Cancel/5
  → ReservationsController.Cancel(5)
      → 从 Claim 取 currentUserId
      → IReservationService.CancelAsync(5, currentUserId)
          → 读取 Reservation（含 Participants）
          → 校验 RequesterId == currentUserId
          → 校验状态、R3 时间窗、禁约/违约计数
          → 事务内改状态、释放名额、写违约/审计
      → 成功：TempData 提示 + RedirectToAction(My)
      → 失败：TempData 错误 + RedirectToAction(My)
```

- Controller 不把 `RequesterId`/`currentUserId` 从表单接收；从票据取。
- 管理员强制取消走 `ForceCancelAsync(id, adminUserId, reason)`，单独校验管理员策略并在服务层写审计。

## 5. D2—D3 落地检查

- [x] `RoleNames`、`Policies` 两个常量类建立
- [x] `AdminControllerBase` 使用 `Policies.RequireAdmin`
- [x] 区域路由注册
- [x] Shared 布局的 Admin 入口片段（`User.IsInRole(Admin)` 时显示）
- [x] 测试计划/用例按本表 URL 与状态编写
- [x] D3 的 AccountController 路由与本表一致
- [x] D4 的 Admin 控制器路由与本表一致（代码已实现，完整验收按 D4）
- [x] 防伪令牌、PRG、403/404 处理纳入测试（D3 已验 403/未登录 302/退出；D4 已验 Admin 404、防伪 400、PRG 回到 `/Admin/...`）

## 5.1 D3 权限验收记录（卢柳妍）

| 场景 | 结果 |
|------|------|
| 未登录访问 `/Admin` | 302 → `/Account/Login?ReturnUrl=%2FAdmin` |
| 普通用户访问 `/Admin` | 302 → `/Account/AccessDenied` → 403 |
| 管理员访问 `/Admin` | 200；`/Admin/Venues`、`/Admin/Reservations` 200 |
| 注册时额外传 `Role=Admin` | 不生效；新用户访问 `/Admin` 仍 403 |
| 退出后访问 `/Reservations/My` | 跳转登录页 |

## 6. 待确认

| 事项 | 默认 | 确认人 |
|------|------|--------|
| 取消预约用 `/Reservations/Cancel/{id}` 还是 `/Reservations/{id}/Cancel` | 采用表中 `/Cancel/{id}` | 卢柳妍/叶娴雅 |
| 调换是否只在发起人之间确认 | 按 R5：目标预约发起人确认 | 高鑫杰 |
| 普通用户能否查看他人预约详情 | 不能 | 全员 |
| 管理员能否修改普通用户密码/角色 | 本期不做 | 卢柳妍 |
| 403 与 404 的具体页面 | 403=AccessDenied；404=NotFound | 叶娴雅 |
