# D2 代码基线交接清单

> 基线分支：`feature/identity-admin`（卢柳妍分支）
> 目标：D2 卢柳妍负责的 Identity/Admin/权限/层检查/文档已完成；高鑫杰、周子然、叶娴雅需复核各自模块、补测试并在自己的分支留下有效 D2 代码 commit。

## 1. 为什么需要复核

D2 代码基线由卢柳妍分支集成（AI 辅助生成）。按课程要求，4 名组员都要有实质代码产出和个人 AI 记录；**不能只有卢柳妍一个人的 commit**。各主责人必须在自己的分支复核并追加 commit。

## 2. 各模块负责人要做什么

| 成员 | 复核范围 | 必须补的 commit（示例） | 验收 |
|------|----------|------------------------|------|
| 高鑫杰 | `SM.Domain`、`SM.Application`、`tests/SM.Domain.Tests`、`tests/SM.Application.Tests` | `feat(domain): 复核并补R1-R5边界测试`；`test(application): 补拼场/取消用例` | Domain/Application 规则与 `docs/design/rules-boundary.md` 一致；架构测试通过 |
| 周子然 | `SM.Infrastructure`（DbContext、Identity 存储、JSON 映射、迁移、种子、仓储、UnitOfWork） | `feat(infra): 验证Participants JSON查询并补迁移说明` | SQL Server 上能迁移/种子；无 Participant 表；JSON 查询翻译验证 |
| 叶娴雅 | `SM.Web` 公共 Controllers/Views、Shared 布局、静态资源 | `feat(web): 完善场地筛选与预约表单交互`；`docs: 提交pages.md` | 页面可走通；空/错误态；`docs/design/pages.md` |
| 卢柳妍 | `Program.cs`、Identity、`Areas/Admin`、部署/测试文档 | `feat(admin): 补充后台筛选/审计证据`；`docs(test): D3测试执行记录` | Identity/Admin/MVP 验收；测试证据 |

## 3. 提交方式

1. 从 `dev` 拉自己的分支（`feature/domain-app`、`feature/infra-db`、`feature/web-ui`、`feature/identity-admin`）；
2. 先 `git pull origin dev`，再复核/修改；
3. 只提交自己负责的模块，提交信息用 `feat:` / `fix:` / `test:` / `docs:`；
4. 向 `dev` 发 PR，至少 1 人看 diff；
5. 更新自己的 `docs/ai-log/<学号>.md`。

> 不要直接把 `main` 当开发分支。`main` 已保护，只走发布 PR。

## 4. 已实现的基线清单

- 四层解决方案与测试项目；
- R1—R5 规则、JSON Participants、RowVersion、事务、Identity、Admin、前台预约/调换页面；
- EF Core 8 SQL Server 迁移、种子、测试账号；
- Domain/Application 测试与分层检查脚本。

## 5. 已知环境限制（需要主责人复验）

- 本机沙箱无法从 Web 进程连接 LocalDB；SQL Server 迁移/表结构已验证，但页面冒烟改用 InMemory。周子然需在自己的 SQL Server 环境复验并保留截图/命令；
- 卢柳妍环境的 testhost 因权限无法启动。高鑫杰已在个人分支执行 `dotnet test`，43 项通过，见[结果与范围](../personal/202421054029/d2-verification.md)。
- 50 并发证据、D6 交叉验收、D7 部署/局域网访问尚未执行。

## 6. feature/web-ui 分支现状

叶娴雅已推送 `feature/web-ui`，包含：

- `docs/design/pages.md`（已 cherry-pick 到 dev，D1 页面清单）
- 个人 AI 记录、工作日志、B1 微课选题和 D2 实验设计（已 cherry-pick 到 dev）
- 一套独立的 `/courts` 前台预览：`CourtsController`、独立布局、`ICourtCatalog` 预览数据、截图和回归脚本

**该分支目前不能直接合并**：它基于旧版 `dev`，使用独立演示数据和 `court-` 版布局，尚未接到本仓库的 Application 服务；直接合并会替换共享布局并影响 Identity/Admin。需要叶娴雅在最新 dev 上 rebase/合并，保留现有 Identity/Admin 布局，把 `ICourtCatalog` 适配为调用 Application 服务，再发 PR 评审。
