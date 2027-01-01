# Identity 角色与测试账号方案（D2）

> 项目：卡2 体育场馆预约 · 路线B
> 编写：卢柳妍
> 版本：D2 设计稿
> 状态：D2 已实现并合入 dev（`AccountController`、`IdentitySeeder`、`Program.cs`、`ApplicationUser`）；D3 已完成 M1 注册/登录/退出、角色注入、普通用户 403、管理员 200 的验收；D4 已补连续 5 次错误密码锁定、Admin 404/CSRF/PRG 验收。详见 `docs/test/execution.md` D3/D4 节。

## 1. 目标

1. 用 ASP.NET Core Identity 完成注册、登录、退出，密码哈希由 Identity 负责。
2. 定义两种角色：普通用户 `User`、管理员 `Admin`；注册只能得到 `User`，管理员只能由种子/管理员操作产生。
3. 明确服务端授权方式：后台用角色/策略，预约/取消/名单/调换用资源归属校验。
4. 明确测试账号：管理员 1 个、普通用户 4 个，覆盖 R1 容量、R2 拼场、R4 违约/禁约、越权测试。
5. 明确代码落点与四层边界：Domain 不引 EF，Application 不引 EF；Identity 实现放在 Infrastructure，Web 只做组合与控制器。
6. 密码/连接串不提交仓库。

## 2. 设计约束

| 约束 | 说明 |
|------|------|
| 技术栈 | .NET 8 + ASP.NET Core MVC + EF Core 8 + SQL Server + ASP.NET Core Identity |
| 架构 | `SM.Web → SM.Application → SM.Domain ← SM.Infrastructure`；Web 作为组合根引用 Infrastructure |
| Domain 纯净 | `SM.Domain` 不引用 EF Core、ASP.NET Core Identity、MVC |
| Application 纯净 | `SM.Application` 不引用 EF Core；只依赖 Domain 抽象 |
| Identity 落点 | `ApplicationUser`、`ApplicationDbContext`、Identity 配置、Seeder 均在 `SM.Infrastructure` |
| 用户 Id | 使用 Identity 默认的 string 主键（GUID）；预约 `RequesterId`、Participants JSON 的 `userId` 都是 string |
| 密钥 | 连接串、种子密码使用 user secrets/环境变量；仓库只放模板 |
| 测试 | D2 先验方案/骨架；D3—D4 用测试账号验证注册登录、角色、越权 |

## 3. 角色与权限矩阵

| 功能 | 游客 | 普通用户 User | 管理员 Admin | 服务端校验 |
|------|------|----------------|--------------|------------|
| 查看启用场地/时段余量 | ✓ | ✓ | ✓ | 只查 `IsActive=true` |
| 注册 | ✓ | — | — | 默认只加 `User` 角色，忽略表单中的角色字段 |
| 登录/退出 | ✓ | ✓ | ✓ | Identity；退出 POST + 防伪 |
| 提交预约 | — | ✓（自己为发起人） | ✓（如管理员也预约） | 当前用户 Id 从 Claim 取；禁约/容量/状态校验 |
| 查看我的预约 | — | ✓（自己发起或参与） | ✓（自己的） | 查询条件绑定当前用户；不信任 URL 中的 userId |
| 取消自己的预约 | — | ✓（仅发起人） | ✓（自己的） | `RequesterId == currentUserId`；R3 判断 |
| 添加/移除参与者 | — | ✓（仅自己发起的预约） | ✓（自己的） | 发起人校验；重复/移除自己/容量校验 |
| 发起调换 | — | ✓（仅自己发起的预约） | ✓（自己的） | 发起人校验；两条预约有效 |
| 确认/拒绝调换 | — | ✓（仅目标预约发起人） | ✓（自己的） | 目标发起人校验；状态/容量复核 |
| 场地新增/编辑/上下架 | — | — | ✓ | `RequireAdmin` 策略 |
| 查看全部预约 | — | — | ✓ | `RequireAdmin` 策略 |
| 审批/拒绝 | — | — | ✓ | `RequireAdmin` 策略 + 状态机 |
| 强制取消 | — | — | ✓ | `RequireAdmin` 策略 + 审计 + 不记违约 |
| 访问 `/Admin` | — | — | ✓ | 服务端策略；非管理员拒绝访问 |

> 说明：管理员也是平台用户，可以走普通用户流程；但管理员能力必须显式走 Admin 分支/服务，不能靠“角色是 Admin 就跳过所有校验”。

## 4. 命名与代码落点

### 4.1 名称约定

| 项 | 约定值 | 位置 |
|----|--------|------|
| 角色名 | `Admin`、`User` | `SM.Domain/Constants/RoleNames.cs` |
| 授权策略 | `RequireAdmin` | `SM.Application/Common/Security/Policies.cs` |
| 认证方案 | Identity 默认 `Identity.Application` | Program/Infrastructure |
| 用户实体 | `ApplicationUser : IdentityUser` | `SM.Infrastructure/Identity/ApplicationUser.cs` |
| DbContext | `ApplicationDbContext : IdentityDbContext<ApplicationUser>` | `SM.Infrastructure`（周子然主责） |
| 种子 | `IdentitySeeder` | `SM.Infrastructure/Identity/IdentitySeeder.cs` |
| 后台基类 | `AdminControllerBase` | `SM.Web/Areas/Admin/Controllers/` |

> `ApplicationDbContext` 的命名以周子然实际创建为准；如他已有 `AppDbContext` 等名称，统一替换，不再新增第二个 DbContext。

### 4.2 `RoleNames` 与 `Policies`

```csharp
// SM.Domain/Constants/RoleNames.cs
namespace SM.Domain.Constants;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string User = "User";
}
```

```csharp
// SM.Application/Common/Security/Policies.cs
namespace SM.Application.Common.Security;

public static class Policies
{
    public const string RequireAdmin = nameof(RequireAdmin);
}
```

- `RoleNames` 放在 Domain，是因为 Infrastructure 的 Seeder 和 Web 的授权都要用，而 Infrastructure 不引用 Application。
- `Policies` 放在 Application，Web 引用 Application；Domain 不需要知道策略名。
- 不在 View/Controller 中散落魔法字符串 `"Admin"`/`"RequireAdmin"`。

### 4.3 `ApplicationUser`

```csharp
// SM.Infrastructure/Identity/ApplicationUser.cs
using Microsoft.AspNetCore.Identity;

namespace SM.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    // 拼场名单里显示的姓名；不用 Email 代替显示名
    public string DisplayName { get; set; } = string.Empty;
}
```

- Identity 只负责账号、认证、角色、密码哈希。
- **R4 的违约计数、禁约截止时间不要直接加到 `ApplicationUser` 再由 Application 读取**：Application 不引用 Infrastructure，也不能引用 `ApplicationUser`。违约/禁约应按 D1 ER 定稿放到 `SM.Domain` 的实体（如 `ViolationRecord` / `UserPenalty`，`UserId` 为 string）或由 Domain 仓储接口表达，规则写在 Domain/Application。
- `DisplayName` 用于 Participant JSON 的 `displayName`，不是身份主键；身份主键用 `Id`。
- 如 D1 ER 确认 `ApplicationUser` 只放 Identity 字段，以上最小字段即可。

### 4.4 DbContext 继承

周子然的 DbContext 需要改为：

```csharp
// SM.Infrastructure/Persistence/ApplicationDbContext.cs（示例）
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SM.Infrastructure.Identity;

namespace SM.Infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // DbSet<Venue>、DbSet<VenueSlot>、DbSet<Reservation>、DbSet<SwapRequest> 等
}
```

- 迁移由周子然创建，会生成 `AspNetUsers`、`AspNetRoles`、`AspNetUserRoles` 等 Identity 表。
- 不新建 `Participant` 表；Participants 仍在 Reservation 的 JSON 列。
- Domain 实体不继承 Identity 类型；`Reservation.RequesterId` 是 string，不是 `ApplicationUser` 导航属性（避免 Domain 依赖 Infrastructure）。

### 4.5 Identity 配置落点

建议在 Infrastructure 提供扩展方法，Web 只调用一次，避免 Web 直接引 EF/Identity EF 包：

```csharp
// SM.Infrastructure/Identity/IdentityServiceCollectionExtensions.cs（D3 实现参考）
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SM.Infrastructure.Persistence;

namespace SM.Infrastructure.Identity;

public static class IdentityServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services)
    {
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.SignIn.RequireConfirmedAccount = false;
            options.User.RequireUniqueEmail = true;

            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredUniqueChars = 4;

            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            options.Lockout.AllowedForNewUsers = true;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
            options.SlidingExpiration = true;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            // 本地 HTTP 演示用 SameAsRequest；生产 HTTPS 必须改为 Always
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        });

        return services;
    }
}
```

> 若团队选择直接在 `Program.cs` 调 `AddIdentity`，也可以，但不要让 `SM.Web` 直接引用 EF Core；D2 分层检查会检查这一点。推荐用上面的 Infrastructure 扩展方法。

## 5. Program.cs 要点

```csharp
using Microsoft.AspNetCore.Identity;
using SM.Application.Common.Security;
using SM.Domain.Constants;
using SM.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// 由周子然的 Infrastructure 扩展方法接入 DbContext；此处只示意
// builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddIdentityInfrastructure();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.RequireAdmin, policy =>
        policy.RequireRole(RoleNames.Admin));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();   // 必须在 UseAuthorization 之前
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
```

**注意**

1. `UseAuthentication()` 必须在 `UseAuthorization()` 之前；顺序错了会出现“明明登录了却拿不到用户”。
2. `AddIdentity`（不是 `AddDefaultIdentity`）避免额外注册默认 Razor Pages UI，本项目用 MVC 的 `AccountController`。
3. `AddAuthorization` 注册自定义策略；Admin 区域用 `Policies.RequireAdmin`。
4. 区域路由 `{area:exists}/...` 放在默认路由之前。
5. `Seed` 的调用与配置放在 Program 的组合根；具体见下节。

## 6. 种子与测试账号

### 6.1 账号清单

| 用户名 | 角色 | 显示名 | 用途 | 密码来源 |
|--------|------|--------|------|----------|
| `admin@campus.local` | Admin | 管理员 | 后台、审批、强制取消、场地管理 | `Seed:AdminPassword` |
| `user1@campus.local` | User | 测试用户1 | 预约发起人；R1/R2/R3/R4 主测 | `Seed:UserPassword` |
| `user2@campus.local` | User | 测试用户2 | 拼场参与者；R2/R3/R5 对方确认 | `Seed:UserPassword` |
| `user3@campus.local` | User | 测试用户3 | R4 违约/禁约；容量测试第 3 人 | `Seed:UserPassword` |
| `user4@campus.local` | User | 测试用户4 | 越权/非参与者；容量第 4 人 | `Seed:UserPassword` |

- 用户名/邮箱仅为演示，可按团队约定改；**密码不写进 README/代码/仓库**。
- 所有普通用户共用一个 `Seed:UserPassword` 便于演示；生产环境不允许共用密码。
- 测试账号只在种子开启时创建；不在 `OnModelCreating` 里写种子。

### 6.2 种子行为

1. 检查并创建角色 `Admin`、`User`。
2. 检查管理员与 4 个测试用户是否存在；不存在才创建。
3. 给账号补角色（幂等）；不重复创建。
4. 创建失败时输出 Identity 的 `IdentityResult.Errors`，不要吞掉。
5. 种子只在 `Seed:Enabled=true` 时运行；本地开发在 user secrets 中设置；部署环境显式配置。
6. 种子密码为空/弱密码时直接报错，不生成默认弱密码。

**参考实现（D3 可落地）**

```csharp
// SM.Infrastructure/Identity/IdentitySeeder.cs
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SM.Domain.Constants;

namespace SM.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("Seed:Enabled"))
        {
            return;
        }

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { RoleNames.Admin, RoleNames.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"创建角色 {role} 失败：{string.Join("；", roleResult.Errors.Select(e => e.Description))}");
                }
            }
        }

        var adminPassword = configuration["Seed:AdminPassword"];
        var userPassword = configuration["Seed:UserPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword) || string.IsNullOrWhiteSpace(userPassword))
        {
            throw new InvalidOperationException(
                "请通过 user secrets 或环境变量配置 Seed:AdminPassword 与 Seed:UserPassword。");
        }

        await EnsureUserAsync(userManager, "admin@campus.local", "管理员", RoleNames.Admin, adminPassword);
        await EnsureUserAsync(userManager, "user1@campus.local", "测试用户1", RoleNames.User, userPassword);
        await EnsureUserAsync(userManager, "user2@campus.local", "测试用户2", RoleNames.User, userPassword);
        await EnsureUserAsync(userManager, "user3@campus.local", "测试用户3", RoleNames.User, userPassword);
        await EnsureUserAsync(userManager, "user4@campus.local", "测试用户4", RoleNames.User, userPassword);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string userName,
        string displayName,
        string role,
        string password)
    {
        var user = await userManager.FindByNameAsync(userName);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = userName,
                Email = userName,
                DisplayName = displayName
            };
            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"创建用户 {userName} 失败：{string.Join("；", createResult.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"给用户 {userName} 添加角色 {role} 失败：{string.Join("；", roleResult.Errors.Select(e => e.Description))}");
            }
        }
    }
}
```

**Program.cs 调用**

```csharp
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await IdentitySeeder.SeedAsync(services, app.Configuration);
}
```

> 上线/演示前先执行 `database update`，再启动应用触发种子；不要手工在数据库里建明文密码。

### 6.3 本地配置

```bash
dotnet user-secrets init --project src/SM.Web/SM.Web.csproj
dotnet user-secrets set "Seed:Enabled" "true" --project src/SM.Web/SM.Web.csproj
dotnet user-secrets set "Seed:AdminPassword" "<自己设置的强密码>" --project src/SM.Web/SM.Web.csproj
dotnet user-secrets set "Seed:UserPassword" "<自己设置的强密码>" --project src/SM.Web/SM.Web.csproj
```

- README 只写“如何设置”和测试账号用户名，不写密码。
- 不使用统一的 `Password123!` 之类弱口令；演示前临时设置，演示后清理。

## 7. 账号流程

### 7.1 注册

1. GET `/Account/Register` 显示表单：用户名、邮箱、显示名、密码、确认密码。
2. POST 校验 ModelState；Identity 校验用户名/邮箱唯一、密码策略。
3. 创建用户，`DisplayName` 赋值；**只**调用 `AddToRoleAsync(user, RoleNames.User)`，不接受表单中的角色。
4. 注册成功后登录（`SignInManager.SignInAsync`）或跳登录页；按团队体验统一。
5. 失败时返回表单，显示中文错误；不暴露内部异常。

### 7.2 登录

1. GET `/Account/Login`，支持 `returnUrl`。
2. POST 校验；`PasswordSignInAsync(userName, password, rememberMe, lockoutOnFailure: true)`。
3. 成功：`returnUrl` 必须是本地路径（`Url.IsLocalUrl`），否则跳首页/我的预约；不要开放重定向。
4. 失败：统一提示“用户名或密码错误”；账号锁定提示“尝试次数过多，请稍后再试”。
5. 登录后按角色跳转：管理员可到 `/Admin`，普通用户到官网/我的预约；不把“管理员”写死在登录逻辑里。

### 7.3 退出

1. 只接受 POST，带 `[ValidateAntiForgeryToken]`。
2. `SignInManager.SignOutAsync()`；跳首页/登录页。
3. 不用 GET 退出，避免被第三方链接触发。

### 7.4 访问拒绝

- 未登录访问受限页 → 跳 `/Account/Login?returnUrl=...`。
- 已登录但角色/归属不满足 → 跳 `/Account/AccessDenied` 或返回 403；不泄露后台数据。
- 受保护资源不存在 → 404，不要用 403 暴露“存在但你没权限”的细节（按团队安全口径统一）。

## 8. 授权与数据归属

### 8.1 后台

```csharp
[Area("Admin")]
[Authorize(Policy = Policies.RequireAdmin)]
public abstract class AdminControllerBase : Controller
{
}
```

- `DashboardController`、`VenuesController`、`ReservationsController` 继承 `AdminControllerBase`。
- 普通用户访问 `/Admin` 被策略拒绝；前端隐藏导航只是体验。

### 8.2 前台

- 预约创建、我的预约、取消、名单、调换：Controller/Action 挂 `[Authorize]`。
- 服务层接收 `currentUserId`（从 `User.FindFirstValue(ClaimTypes.NameIdentifier)` 取），**不接收前端传入的 requesterId/userId 作为身份依据**。
- 普通用户取消/改名单/确认调换前，校验：
  - 预约发起人：`reservation.RequesterId == currentUserId`；
  - 调换确认：`swap.TargetReservation.RequesterId == currentUserId`；
  - 参与者查看：`reservation.Participants.Any(p => p.UserId == currentUserId)`。
- 管理员强制取消走单独的服务方法，写明原因并写审计；不得因为“当前用户是 Admin”就跳过 R3 判断或把强制取消记成普通取消。
- 越权测试：用户 A 登录后改 URL 中的 `id` 访问用户 B 的预约；用户 B 不能取消/改名单；普通用户不能访问 `/Admin`。

### 8.3 视图中的“隐藏按钮”

- 可以在 View 中用 `User.IsInRole(RoleNames.Admin)` 决定是否显示“管理后台”入口；
- 但不能把 `if (User.IsInRole(...))` 当成唯一权限控制；Controller/Application 必须再校验。
- 视图中不写业务判断（如“禁约中不显示预约按钮”只能作为体验，服务端还要拦截）。

## 9. 测试账号验证清单（D3—D4）

| 编号 | 验证 | 预期 |
|------|------|------|
| AUTH-01 | admin 登录访问 `/Admin` | 200/Dashboard |
| AUTH-02 | user1 登录访问 `/Admin` | AccessDenied/403，不显示后台数据 |
| AUTH-03 | 匿名访问 `/Admin` | 跳登录，登录后按角色处理 |
| AUTH-04 | 注册新用户 | 只拥有 User 角色 |
| AUTH-05 | 注册时伪造 `Role=Admin` | 仍为 User |
| AUTH-06 | 5 次错误密码 | 锁定提示；正确密码在锁定期也被拒 |
| AUTH-07 | 退出（POST） | cookie 清除；受保护页跳登录 |
| AUTH-08 | 登录 returnUrl 为外站 | 忽略外站，回本站 |
| AUTH-09 | 查库 AspNetUsers | 密码为哈希，无明文 |
| AUTH-10 | 重复执行种子 | 不重复创建用户/角色 |
| AUTH-11 | user2 访问 user1 预约详情/取消 | 拒绝；数据不变 |
| AUTH-12 | user2 被添加为参与者后可查看 | 可见；但不能改名单 |

## 10. 风险与待确认

| 风险/事项 | 说明 | 应对 |
|-----------|------|------|
| `AddDefaultIdentity` 额外 UI | 与自定义 AccountController 重复路由 | 用 `AddIdentity`；D3 验证 |
| `ApplicationUser` 放错层 | Domain/Application 依赖 Infrastructure | 只放 Infrastructure；Application 用 string userId |
| R4 数据落点 | 直接加字段到 ApplicationUser 会让规则绕过 Domain | D1 ER 定稿；用 Domain 实体/仓储 |
| 密码进仓库 | 安全扣分 | user secrets；模板占位；`.gitignore` |
| Cookie SecurePolicy | 本地 HTTP 生产 HTTPS 配置不同 | 本地 SameAsRequest；生产 Always；README 说明 |
| 种子重复/缺密码 | 启动失败或重复用户 | 幂等 Seeder；明确报错；不设默认弱密码 |
| 管理员角色被注册 | 越权 | 注册只加 User；角色只由种子/管理员分配 |
| 用户 Id 类型 | 与参与者 JSON 不一致 | 统一 string；`RequesterId`/`Participant.UserId` 都是 string |

**待确认**

- 组号/仓库地址/其他成员学号（卢柳妍补齐）；
- 测试账号用户名是否按 `@campus.local` 域，可否改为学号；
- R4 禁约期满是否清零（D1 结论）；
- 生产/演示是否关闭公开注册。

## 11. D2 完成标准

- [ ] 角色名/策略名/用户 Id 类型在组内确认
- [ ] 周子然的 DbContext 继承 `IdentityDbContext<ApplicationUser>`（D2 可先设计，D3 落地）
- [ ] 测试账号清单与用途确认
- [ ] 密码配置方式写进 README（只写方法）
- [ ] Admin 骨架能编译；权限策略名一致
- [ ] 越权测试用例写入测试计划
- [ ] D3 实现注册/登录/退出与种子
