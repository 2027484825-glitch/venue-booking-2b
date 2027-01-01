# Admin 骨架与后台入口（D2）

> 项目：卡2 体育场馆预约 · 路线B
> 编写：卢柳妍
> 版本：D2
> 目标：D2 上午建立 `/Admin` 区域的可编译骨架；D3 接入 Identity 后验证权限；D4 完成场地管理、全部预约、审批/拒绝、强制取消。
> 实现状态（D2 收尾）：`Areas/Admin` 已实现 Dashboard、场地管理、全部预约、审批/拒绝、强制取消/完成和审计；原 D3/D4 计划提前完成。D3 已验证管理员 `/Admin/Venues`、`/Admin/Reservations` 可访问（200）；D4 已验证场地 CRUD、审批/拒绝/强制取消、404/CSRF 和 PRG 回到 Admin area。本文件保留 D2 骨架设计及后续扩展约定。

## 1. 设计要点

1. 使用 ASP.NET Core MVC **Area**：`Areas/Admin`，URL 前缀 `/Admin`。
2. 管理员后台统一继承 `AdminControllerBase`，挂 `[Area("Admin")]` + `[Authorize(Policy = Policies.RequireAdmin)]`。
3. 复用叶娴雅维护的 `Views/Shared/_Layout.cshtml`，不复制布局；`Areas/Admin/Views/_ViewStart.cshtml` 指向共享布局。
4. D2 只搭骨架：Dashboard、场地管理、预约管理的 Index 页面；D3/D4 逐步接入服务与操作。
5. 所有写操作用 POST + 防伪令牌；审批/拒绝/强制取消使用 PRG（Post-Redirect-Get）。
6. 导航只对管理员显示“管理后台”，但服务端必须再次校验。

## 2. 目录结构

```text
src/SM.Web/
├── Areas/
│   └── Admin/
│       ├── Controllers/
│       │   ├── AdminControllerBase.cs
│       │   ├── DashboardController.cs
│       │   ├── VenuesController.cs
│       │   └── ReservationsController.cs
│       └── Views/
│           ├── _ViewImports.cshtml
│           ├── _ViewStart.cshtml
│           ├── Dashboard/
│           │   └── Index.cshtml
│           ├── Venues/
│           │   └── Index.cshtml
│           └── Reservations/
│               └── Index.cshtml
└── Views/Shared/_Layout.cshtml        ← 叶娴雅主责，添加 Admin 入口片段
```

## 3. 代码骨架

### 3.1 后台基类

```csharp
// SM.Web/Areas/Admin/Controllers/AdminControllerBase.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SM.Application.Common.Security;

namespace SM.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Policies.RequireAdmin)]
public abstract class AdminControllerBase : Controller
{
}
```

- `Policies.RequireAdmin` 在 `Program.cs` 注册为 `RequireRole(RoleNames.Admin)`（见 `identity-plan.md`）。
- 不在每个 Action 上重复写 `[Authorize]`；基类统一。

### 3.2 Dashboard

```csharp
// SM.Web/Areas/Admin/Controllers/DashboardController.cs
using Microsoft.AspNetCore.Mvc;

namespace SM.Web.Areas.Admin.Controllers;

public class DashboardController : AdminControllerBase
{
    public IActionResult Index()
    {
        return View();
    }
}
```

### 3.3 场地管理骨架

```csharp
// SM.Web/Areas/Admin/Controllers/VenuesController.cs
using Microsoft.AspNetCore.Mvc;

namespace SM.Web.Areas.Admin.Controllers;

public class VenuesController : AdminControllerBase
{
    // D2 骨架：D3/D4 接入 IVenueService 后补 Create/Edit/Toggle
    public IActionResult Index()
    {
        return View();
    }
}
```

**D3/D4 计划动作**

| 动作 | HTTP | 说明 |
|------|------|------|
| Index | GET | 场地列表（含下架） |
| Create | GET/POST | 新增场地；POST 防伪 |
| Edit | GET/POST | 编辑场地；POST 防伪 |
| Toggle | POST | 上架/下架；POST 防伪；返回列表 |

### 3.4 预约管理骨架

```csharp
// SM.Web/Areas/Admin/Controllers/ReservationsController.cs
using Microsoft.AspNetCore.Mvc;

namespace SM.Web.Areas.Admin.Controllers;

public class ReservationsController : AdminControllerBase
{
    // D2 骨架：D4 接入 IReservationService 后补审批/拒绝/强制取消
    public IActionResult Index()
    {
        return View();
    }
}
```

**D3/D4 计划动作**

| 动作 | HTTP | 说明 |
|------|------|------|
| Index | GET | 全部预约，按状态/场地/用户筛选 |
| Details | GET | 预约详情、参与者、状态、操作记录 |
| Approve | POST | 通过；防伪；状态机校验；PRG |
| Reject | POST | 拒绝；释放名额；防伪；PRG |
| ForceCancel | POST | 管理员强制取消；原因必填；写审计；不记违约；PRG |

> 以上动作在 D2 不实现，避免“空按钮假功能”。D2 只保证骨架/路由/权限可编译，D4 再接业务。

### 3.5 `_ViewImports.cshtml`

```cshtml
@using SM.Web
@using SM.Web.Areas.Admin
@using SM.Domain.Constants
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```

### 3.6 `_ViewStart.cshtml`

```cshtml
@{
    Layout = "~/Views/Shared/_Layout.cshtml";
}
```

- 复用叶娴雅的共享布局；不新建 `_AdminLayout.cshtml`。
- 若共享布局的文件名/路径被叶娴雅调整，以实际路径为准，两边同步。

### 3.7 Dashboard 视图

```cshtml
@{
    ViewData["Title"] = "管理后台";
}

<div class="d-flex justify-content-between align-items-center mb-3">
    <h1 class="h3 mb-0">管理后台</h1>
</div>

<div class="alert alert-secondary" role="alert">
    D2 骨架：待审核预约、今日预约、场地/预约入口将在 D4 接入真实数据。
</div>

<div class="row g-3">
    <div class="col-md-4">
        <div class="card h-100">
            <div class="card-body">
                <h2 class="h5">场地管理</h2>
                <p class="text-muted mb-3">新增、编辑、上下架场地。</p>
                <a class="btn btn-outline-primary" asp-area="Admin" asp-controller="Venues" asp-action="Index">进入</a>
            </div>
        </div>
    </div>
    <div class="col-md-4">
        <div class="card h-100">
            <div class="card-body">
                <h2 class="h5">预约审批</h2>
                <p class="text-muted mb-3">查看全部预约，审批/拒绝/强制取消。</p>
                <a class="btn btn-outline-primary" asp-area="Admin" asp-controller="Reservations" asp-action="Index">进入</a>
            </div>
        </div>
    </div>
    <div class="col-md-4">
        <div class="card h-100">
            <div class="card-body">
                <h2 class="h5">规则与测试</h2>
                <p class="text-muted mb-3">R1—R5 边界与测试证据在 docs 中维护。</p>
                <a class="btn btn-outline-secondary" asp-area="" asp-controller="Home" asp-action="Index">返回前台</a>
            </div>
        </div>
    </div>
</div>
```

### 3.8 场地/预约占位视图

```cshtml
@{
    ViewData["Title"] = "场地管理";
}

<h1 class="h3 mb-3">场地管理</h1>
<div class="alert alert-secondary" role="alert">
    D2 骨架：D3/D4 接入场地列表与新增/编辑/上下架。
</div>
```

```cshtml
@{
    ViewData["Title"] = "预约管理";
}

<h1 class="h3 mb-3">预约管理</h1>
<div class="alert alert-secondary" role="alert">
    D2 骨架：D4 接入全部预约、审批/拒绝、强制取消。
</div>
```

## 4. 共享布局的 Admin 入口（由叶娴雅合并）

`Views/Shared/_Layout.cshtml` 的导航中增加（仅管理员可见）：

```cshtml
@using SM.Domain.Constants

@if (User.IsInRole(RoleNames.Admin))
{
    <li class="nav-item">
        <a class="nav-link" asp-area="Admin" asp-controller="Dashboard" asp-action="Index">管理后台</a>
    </li>
}
```

- `Views/_ViewImports.cshtml` 若没有 `@using SM.Domain.Constants`，在 `_Layout.cshtml` 顶部加；或统一放进 `Views/_ViewImports.cshtml`。
- 普通用户看不到入口；但直接访问 `/Admin` 仍由 `AdminControllerBase` 的策略拒绝。
- 不在布局里写业务判断（如“禁约用户隐藏预约按钮”只是体验，服务端必须拦截）。

## 5. 路由

`Program.cs` 注册区域路由（放在默认路由之前）：

```csharp
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
```

约定：

| URL | 控制器/动作 |
|-----|-------------|
| `/Admin` | Admin / Dashboard / Index |
| `/Admin/Dashboard` | Admin / Dashboard / Index |
| `/Admin/Venues` | Admin / Venues / Index |
| `/Admin/Reservations` | Admin / Reservations / Index |
| `/Admin/Reservations/Details/5` | Admin / Reservations / Details / 5 |

> 生成链接用 `asp-area="Admin"`；不要手写硬编码 `/Admin/...` 字符串。

## 6. D2 验收标准

- [ ] `Areas/Admin` 目录与 3 个控制器存在，继承 `AdminControllerBase`
- [ ] 项目可 `dotnet build`
- [ ] `/Admin` 区域路由注册，管理员登录后可打开 Dashboard（D3 接入 Identity 后验证）
- [ ] 普通用户访问 `/Admin` 被拒绝（D3 验证）
- [ ] 页面复用 Shared 布局，没有复制一份布局
- [ ] 导航入口由叶娴雅合并，普通用户不可见
- [ ] 写操作（后续）使用 POST + 防伪令牌；D2 不写假审批逻辑
- [ ] 代码中不出现硬编码密码、连接串

## 7. 与其他成员接口

| 接口 | 提供方 | 使用方 | 约定 |
|------|--------|--------|------|
| `IVenueService`（查询/新增/编辑/上下架） | 高鑫杰（Application） | 卢柳妍（Admin） | 不直接让 Controller 用 DbContext |
| `IReservationService`（全部/审批/拒绝/强制取消） | 高鑫杰（Application） | 卢柳妍（Admin） | 强制取消单独方法，带原因与审计 |
| 当前用户 Id | `ClaimTypes.NameIdentifier` | 卢柳妍（Controller/Service 入参） | string |
| Shared 布局/导航 | 叶娴雅 | 卢柳妍 | 添加 Admin 入口；不复制布局 |
| DbContext/Identity 表 | 周子然 | 卢柳妍（Program/Seeder） | `ApplicationDbContext : IdentityDbContext<ApplicationUser>` |
| 测试账号 | 卢柳妍（方案）/周子然（种子） | 全员 | 用户名见 `identity-plan.md`，密码不进仓库 |

## 8. 后续 D4 功能清单

- 场地管理：列表（含下架）、新增、编辑、上下架；表单校验；下架确认。
- 全部预约：筛选（状态/场地/日期/用户）、分页、详情。
- 审批：通过/拒绝；拒绝释放名额；状态机校验；中文确认。
- 强制取消：原因必填；不记违约；写审计日志；释放名额；PRG。
- 越权测试：普通用户直接访问 `/Admin`、改 URL 操作他人预约。
