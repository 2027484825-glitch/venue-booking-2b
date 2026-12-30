# 分层引用检查记录（D2）

> 项目：卡2 体育场馆预约 · 路线B
> 编写：卢柳妍
> 版本：D2
> 实际执行结果见 [layer-check-report.md](layer-check-report.md)（PASS 15 / WARN 0 / FAIL 0）。
> 目的：验证四层项目与依赖方向，提前发现“Domain 引 EF”“Application 引 EF”“Web 直连 DbContext”等架构问题。

## 1. 期望的依赖方向

```
SM.Web  →  SM.Application  →  SM.Domain
   │                              ↑
   └──────→  SM.Infrastructure ───┘
```

- `SM.Domain`：纯领域模型，不引用任何外部包/项目；不引 EF Core、Identity、MVC。
- `SM.Application`：只引用 `SM.Domain`；不引 EF Core；不直接依赖 ASP.NET Core MVC。
- `SM.Infrastructure`：引用 `SM.Domain`；实现仓储/DbContext/Identity；不引用 `SM.Application`、`SM.Web`。
- `SM.Web`：引用 `SM.Application` 与 `SM.Infrastructure`（组合根/DI）；不直接引用 EF Core；不直连 DbContext 写业务规则。
- 测试项目另行引用被测项目；不在本表范围。

> 说明：`SM.Web` 为接入 `DbContext`/Identity 扩展方法需要引用 `SM.Infrastructure`，这是组合根的职责；关键是 Web 的 Controller 不直接使用 `DbContext`，而是通过 Application 服务。

## 2. 检查项

| 编号 | 检查项 | 期望 | 级别 |
|------|--------|------|------|
| L1 | `SM.Domain` 的 ProjectReference | 无 | 必须通过 |
| L2 | `SM.Domain` 的 PackageReference/FrameworkReference | 无 | 必须通过 |
| L3 | `SM.Domain` 源码中的 `Microsoft.EntityFrameworkCore` / `Microsoft.AspNetCore.Identity` / `Microsoft.AspNetCore.Mvc` using | 无 | 必须通过 |
| L4 | `SM.Application` 的 ProjectReference | 只有 `SM.Domain` | 必须通过 |
| L5 | `SM.Application` 的 EF Core 包引用 | 无 | 必须通过 |
| L6 | `SM.Application` 源码中的 EF Core using | 无 | 必须通过 |
| L7 | `SM.Application` 是否直接引用 ASP.NET Core MVC/Identity | 建议无（警告） | 警告 |
| L8 | `SM.Infrastructure` 的 ProjectReference | 含 `SM.Domain`；不含 `SM.Application`/`SM.Web` | 必须通过 |
| L9 | `SM.Infrastructure` 的 EF Core 包引用 | 有（DbContext/迁移所需） | 必须通过 |
| L10 | `SM.Infrastructure` 的 Identity EF 包引用 | 有（Identity 存储所需） | 必须通过 |
| L11 | `SM.Infrastructure` 是否配置了 FrameworkReference（ASP.NET Core） | 如使用 Identity 扩展/Cookie 配置则需要 | 提醒 |
| L12 | `SM.Web` 的 ProjectReference | 含 `SM.Application`、`SM.Infrastructure` | 必须通过 |
| L13 | `SM.Web` 的 EF Core 包引用 | 无（避免 Web 直连 EF） | 必须通过 |
| L14 | `SM.Web` 源码中的 EF Core using | 无（Controller/Program 不直连 DbContext） | 必须通过 |
| L15 | `SM.Web` 是否直接引用 `SM.Domain` | 非必须；建议通过 Application 传递 | 警告 |
| L16 | `Participant` 是否有独立表/实体（数据库侧） | 无；只存在 Reservation.Participants JSON | 需在迁移/数据库另查 |

## 3. 手工检查命令

```bash
# 查看项目引用（在仓库根目录执行；把路径换成实际路径）
dotnet list src/SM.Domain/SM.Domain.csproj reference
dotnet list src/SM.Application/SM.Application.csproj reference
dotnet list src/SM.Infrastructure/SM.Infrastructure.csproj reference
dotnet list src/SM.Web/SM.Web.csproj reference

# 查看直接包引用
dotnet list src/SM.Domain/SM.Domain.csproj package
dotnet list src/SM.Application/SM.Application.csproj package
dotnet list src/SM.Infrastructure/SM.Infrastructure.csproj package
dotnet list src/SM.Web/SM.Web.csproj package

# 搜索禁止的 using（PowerShell）
Select-String -Path src/SM.Domain/**/*.cs -Pattern 'Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore\.Identity|Microsoft\.AspNetCore\.Mvc'
Select-String -Path src/SM.Application/**/*.cs -Pattern 'Microsoft\.EntityFrameworkCore'
```

> Windows PowerShell 5.1 不支持 `**`；可用 `Get-ChildItem -Recurse -Filter *.cs` 配合 `Select-String`。仓库根目录/项目路径以实际为准。

## 4. 自动检查脚本

脚本位置：`tools/check-layers.ps1`（本包 D2/tools 下；复制到仓库 tools/）。

```powershell
pwsh -File tools/check-layers.ps1 -SolutionRoot .
```

或使用 Windows PowerShell：

```powershell
powershell -ExecutionPolicy Bypass -File tools/check-layers.ps1 -SolutionRoot .
```

脚本会：

1. 找到 `SM.Domain`、`SM.Application`、`SM.Infrastructure`、`SM.Web` 四个 `.csproj`；
2. 检查 ProjectReference / PackageReference / FrameworkReference；
3. 搜索 Domain/Application/Web 源码中的禁止 using；
4. 输出每项 PASS/FAIL/WARN 和退出码（0 全过，1 有失败）。

**脚本只代表项目引用/源码层面的自动检查**；Participant 表、迁移、实际运行权限仍需数据库和页面验证。

## 5. 检查结果记录

> D2 代码基线完成后已运行脚本，以下为实际结果；完整命令输出见 [layer-check-report.md](layer-check-report.md)。

| 编号 | 检查项 | 期望 | 实际 | 结论 | 证据 |
|------|--------|------|------|------|------|
| L1 | Domain 项目引用 | 无 | 无 | PASS | `SM.Domain.csproj` |
| L2 | Domain 包/框架引用 | 无 | 无 | PASS | `SM.Domain.csproj` |
| L3 | Domain 禁止 using | 无 | 未发现 | PASS | 源码搜索 |
| L4 | Application 项目引用 | 只有 Domain | 仅 `SM.Domain` | PASS | `SM.Application.csproj` |
| L5 | Application EF 包 | 无 | 无 | PASS | `SM.Application.csproj` |
| L6 | Application EF using | 无 | 未发现 | PASS | 源码搜索 |
| L7 | Application MVC/Identity | 建议无 | 未发现 | PASS | 源码搜索 |
| L8 | Infrastructure 项目引用 | Domain；不含 Application/Web | `SM.Domain` | PASS | `SM.Infrastructure.csproj` |
| L9 | Infrastructure EF 包 | 有 | SqlServer / Design / InMemory | PASS | `SM.Infrastructure.csproj` |
| L10 | Infrastructure Identity EF 包 | 有 | 有 | PASS | `SM.Infrastructure.csproj` |
| L11 | Infrastructure FrameworkReference | 视实现 | 有 `Microsoft.AspNetCore.App` | PASS | `SM.Infrastructure.csproj` |
| L12 | Web 项目引用 | Application + Infrastructure | `SM.Application`、`SM.Infrastructure` | PASS | `SM.Web.csproj` |
| L13 | Web EF 包 | 无 | 无 | PASS | `SM.Web.csproj` |
| L14 | Web EF using | 无 | 未发现 | PASS | 源码搜索 |
| L15 | Web 直接引用 Domain | 建议无 | 无直接引用 | PASS | `SM.Web.csproj` |
| L16 | Participant 表 | 无 | 无（`sys.tables` 已查） | PASS | SQL Server 表清单 |

## 6. 如果检查失败

| 失败 | 处理 |
|------|------|
| Domain 引了 EF Core | 把 EF 配置/迁移/Json 映射全部移到 Infrastructure；Domain 只保留纯实体/值对象/接口 |
| Application 引了 EF Core | Application 只依赖 Domain 的仓储接口；查询实现放 Infrastructure |
| Infrastructure 引 Application/Web | 反转依赖：Infrastructure 实现 Domain 接口；Application 编排；必要时用接口/依赖注入 |
| Web 直接引 EF Core | 删除 Web 的 EF 包/using；通过 Application 服务或 Infrastructure 扩展方法访问数据 |
| Web 直接写 DbContext 查询 | 把查询下沉到 Application/Infrastructure；Controller 只调服务 |
| Application 引 MVC/Identity | 把 Web/Identity 相关代码移到 Web/Infrastructure；Application 用 string userId 和 DTO |

> 修复后重新运行脚本，把新结果更新到上表；不要只改文档不改代码。

## 7. 结论

- 检查人：卢柳妍
- 检查日期：2026-12-29（D2 代码基线；D2 收尾复核 2026-12-30）
- 项目骨架 commit：`a61b695`（Domain）、`01cc370`（Application/Infrastructure/Web）、`63657b6`（D2 文档）；合并 `cb0efae`
- 结论：**全部通过**（PASS 15 / WARN 0 / FAIL 0）
- 问题清单/修复记录：
  - 初版 Infrastructure 反向引用 Application 的 `IClock`/`IUserDirectory`；已将 `IClock`、`IUserDirectory`、`UserInfo` 移到 Domain，Infrastructure 只引用 Domain。
  - InMemory 预览时事务警告；已在 InMemory 选项显式配置，正式 SQL Server 事务不变。
  - Web 启动时的事件日志权限问题；改为控制台日志，不影响业务代码。
- 说明：本表是自动检查；权限、并发、迁移和页面行为需按测试计划和执行记录另外验证。

**签名**：卢柳妍
