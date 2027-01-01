# 校园体育场馆预约系统（卡2 · 路线B）

> 《Web技术及应用》课程设计 · 2026-2027 学年第一学期 · 第八组

## 项目信息

| 项目 | 内容 |
|------|------|
| 选题 | 卡2 体育场馆预约 |
| 路线 | 路线B：拼场参与者用 JSON 字段存储，不建独立 Participant 表 |
| 技术栈 | .NET 8 + ASP.NET Core MVC + EF Core 8 + SQL Server + ASP.NET Core Identity |
| 架构 | `SM.Domain` / `SM.Application` / `SM.Infrastructure` / `SM.Web` 四层 |
| 组号 | 第八组 |
| 组长 | 卢柳妍（202421054032） |
| 组员 | 高鑫杰、周子然、叶娴雅 |
| 仓库地址 | https://github.com/2027484825-glitch/venue-booking-2b |
| 当前阶段 | **D4：卢柳妍负责的 Admin CRUD/审批/强制取消与 12 项 MVP 验收已完成到 D4 可验收范围；D4 微课视频待本人录制；M11/M12 按 D5—D7** |

> 代码模块归属见 `docs/team/division.md`。当前提交是卢柳妍分支的集成基线；高鑫杰（Domain/Application）、周子然（Infrastructure）、叶娴雅（Web 前台）需按分工复核/扩展自己的模块，并各自留下有效 commit。

## 快速运行

### 1. 环境

- .NET 8 SDK
- SQL Server（LocalDB 或 SQL Server Express 均可）
- `dotnet-ef` 8.x（只在手动执行迁移时需要）

### 2. 配置连接串与种子密码（不要提交到仓库）

方式 A：user secrets

```bash
dotnet user-secrets init --project src/SM.Web/SM.Web.csproj
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\MSSQLLocalDB;Database=SmCampusBooking;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True" --project src/SM.Web/SM.Web.csproj
dotnet user-secrets set "Seed:Enabled" "true" --project src/SM.Web/SM.Web.csproj
dotnet user-secrets set "Seed:AdminPassword" "<自己设置的强密码>" --project src/SM.Web/SM.Web.csproj
dotnet user-secrets set "Seed:UserPassword" "<自己设置的强密码>" --project src/SM.Web/SM.Web.csproj
```

方式 B：复制根目录 `appsettings.template.json` 为 `src/SM.Web/appsettings.Development.json`，填好连接串与两个密码。该文件已被 `.gitignore` 忽略，不要提交。

SQL Server Express 的连接串示例：

```text
Server=.\SQLEXPRESS;Database=SmCampusBooking;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```

### 3. 构建、迁移、运行

```bash
dotnet restore VenueBooking.slnx
dotnet build VenueBooking.slnx
dotnet run --project src/SM.Web/SM.Web.csproj
```

应用启动时会自动执行迁移、初始化场地/时段和测试账号。也可以手动迁移：

```bash
dotnet ef database update --project src/SM.Infrastructure/SM.Infrastructure.csproj --startup-project src/SM.Infrastructure/SM.Infrastructure.csproj
```

### 4. 测试账号

| 用户名 | 角色 | 用途 |
|--------|------|------|
| admin@campus.local | Admin | 管理后台 |
| user1@campus.local | User | 预约/拼场主测 |
| user2@campus.local | User | 拼场参与者/调换对方 |
| user3@campus.local | User | R4 违约/禁约 |
| user4@campus.local | User | 越权/容量第 4 人 |

密码由 `Seed:AdminPassword`、`Seed:UserPassword` 配置，不在仓库中出现。

### 5. 快速预览模式（可选，仅用于本机演示）

如果本机 SQL Server 暂时不可用，可以用 InMemory 快速看界面/流程：

```powershell
$env:Database__UseInMemory = "true"
dotnet run --project src/SM.Web/SM.Web.csproj
```

正式提交/演示要求仍使用 SQL Server；InMemory 数据不会持久化。

## 已实现内容

- **Identity**：注册、登录、退出、角色（Admin/User）、Cookie 配置、测试账号种子、登录锁定。
- **Admin 后台**：Dashboard、场地新增/编辑/上下架、全部预约筛选、通过/拒绝/强制取消/完成、审计日志。
- **R1—R5**：
  - R1 容量与 1 小时切片、RowVersion 并发、首尾相接/跨天用例；
  - R2 拼场参与者 JSON、发起人增删、重复/越权/移除自己校验；
  - R3 2 小时取消边界、违约记录、管理员强制取消留痕；
  - R4 3 次违约 7 天禁约、禁约期拦截、期满清零；
  - R5 跨场地调换、双方确认、拒绝/撤回、事务内容量复核。
- **前台**：场地列表/详情、时段余量、预约提交、我的预约、取消、添加/移除参与者、发起/确认/拒绝/撤回调换。
- **数据库**：EF Core 8 SQL Server 迁移、种子场地/时段、Participants JSON 列（无 Participant 表）。
- **测试**：领域层 R1—R5 测试；应用层容量、取消违约、禁约、拼场测试（EF InMemory 快速验证）。

## 目录结构

```text
VenueBooking.slnx
src/
├── SM.Domain/          实体、值对象、领域规则、仓储接口
├── SM.Application/     应用服务、DTO、接口（不引 EF Core）
├── SM.Infrastructure/  DbContext、Identity、JSON 映射、迁移、种子、仓储实现
└── SM.Web/             MVC 控制器、Identity/Admin/前台视图
tests/
├── SM.Domain.Tests/
└── SM.Application.Tests/
docs/
├── requirements/       需求说明
├── design/             ER、规则边界、Identity/Admin/权限/数据库设计
├── test/               测试计划与用例
├── team/               分工、看板、Git 流程
├── ai-log/             每人 AI 使用记录
├── personal/           个人工作日志
├── microcourse/        个人微课登记
└── standup.md          每日站会纪要
```

## 文档索引

| 文档 | 路径 |
|------|------|
| 需求说明 | `docs/requirements/requirements.md` |
| 分工表 | `docs/team/division.md` |
| 进度看板 | `docs/team/kanban.md` |
| Git 协作 | `docs/team/git-workflow.md` |
| 站会纪要 | `docs/standup.md` |
| AI 规范 | `docs/ai-guideline.md` |
| ER 图 | `docs/design/er.md` |
| R1—R5 边界案例 | `docs/design/rules-boundary.md` |
| Identity 方案 | `docs/design/identity-plan.md` |
| Admin 骨架/后台说明 | `docs/design/admin-skeleton.md` |
| 权限与路由 | `docs/design/permission-routes.md` |
| 测试计划 | `docs/test/test-plan.md` |
| 测试用例 | `docs/test/test-cases.md` |
| 个人工作日志 | `docs/personal/202421054032/worklog.md` |
| 个人 AI 记录 | `docs/ai-log/202421054032.md` |
| D2 代码交接清单 | `docs/team/handoff.md` |

## 分支与协作

- `main` 受保护；`dev` 为集成分支；功能分支 `feature/identity-admin`、`feature/domain-app`、`feature/infra-db`、`feature/web-ui`。
- 每次合并前至少 1 人看 diff；main 走 PR 并需要 1 个审批。
- 密码/连接串不提交仓库。
- 每日站会与 AI 记录随开发同步更新。

## 已知限制

- 域/应用/基础设施/前台界面是卢柳妍分支的集成基线，各模块主责人仍需复核、补充测试与自己的 commit。
- R5 调换目前只支持跨场地；同场地不同时段调换未开放。
- 微课视频、个人报告和小组报告的个人/小组表述需要本人完成，AI 只能提供素材与草稿。
- SQL Server 在本机环境的连接问题属于运行环境问题；迁移脚本与数据库模型已生成并验证。
