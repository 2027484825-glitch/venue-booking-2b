# 个人工作日志 — 卢柳妍 / 202421054032

> 项目：卡2 体育场馆预约 · 路线B（拼场参与者 JSON 存储）
> 角色：组长 / 产品 / 测试部署 / Identity 与后台
> 用途：个人课程设计报告的正文素材。按天记录，写事实和过程，不抒情。
> 说明：提交前按实际补充日期、截图、commit；【待填】处不要留空提交。

---

## D1 / 2026-12-29

### 完成任务

1. 项目启动：与组员确认卡2 体育场馆预约、路线B（Participants 用 JSON 字段，不建独立 Participant 表），对照卡2-B 计划确认四人分工。
2. 仓库准备：仓库已创建，dev 分支已存在；main 保护已完成，成员 4/4 已全部接受邀请。
3. 主持 D1 站会，按“昨天/今天/卡点/AI”四问记录；整理 D1 纪要。
4. 宣讲 AI 使用规范：三类边界、三类留痕、禁止项、本项目高风险点。
5. 编写并提交需求说明、小组分工表、进度看板。
6. 主持 R1—R5 边界讨论，记录 R4 期满清零等待确认事项，与高鑫杰的边界案例表对齐。
7. 登记个人微课选题：G1 Git 分支策略与冲突解决（领域 G）。
8. 建立个人 AI 使用记录与工作日志。
9. 仓库补救：将 D1 文档合并到 dev、合并高鑫杰的 ER/边界案例分支、设置 main 保护；成员 4/4 已全部接受邀请。

### 提交/文件

| 文件 | 说明 |
|------|------|
| `docs/requirements/requirements.md` | 需求说明 v0.1-D1 |
| `docs/team/division.md` | 小组分工表 |
| `docs/team/kanban.md` | D1 进度看板 |
| `docs/standup.md` | D1 站会纪要 |
| `docs/ai-guideline.md` | AI 使用规范宣讲稿 |
| `docs/ai-log/202421054032.md` | D1 AI 使用记录 |
| `docs/personal/202421054032/worklog.md` | 本日志 |
| `docs/microcourse/202421054032/metadata.yaml`、`registration.md` | 微课选题登记 |

### 遇到的问题

1. 指导教师、其他成员学号尚未收齐；main 保护已完成，成员 4/4 已全部接受邀请。
2. R4“累计 3 次违约、7 天内禁约”的口径中，任务书没有明确“期满后违约计数是否清零”；如果实现错，会影响后续测试和演示。
3. 路线B 的 Participants JSON 不能建外键/唯一约束，重复参与者和越权改名单必须在服务端校验；EF Core 对 JSON 内 `userId` 的查询翻译需要验证。
4. D1 需要同时产出需求、分工、看板、站会、宣讲、微课登记，时间比较紧，容易出现文档格式不统一。

### 定位过程

1. 先对照指导书、小组任务书、个人任务书和卡2-B 计划，把 D1 交付物逐项列出，区分“卢柳妍主责”和“组员主责”。
2. 翻看小组任务书的 7 项通用骨架、12 项 MVP 和卡2 的 R1—R5，把需求说明中的功能项逐条映射到 M1—M12。
3. 对 R4 查找小组任务书和卡2-B 计划：计划中写“期满清零”为建议默认，教师未明确时按此实现；因此标为【待教师确认】，不直接写死。
4. 对 JSON 查询风险，先记入 D1 风险清单，安排周子然在 D2 验证 EF Core 翻译，必要时使用 SQL Server JSON 函数；不采用“新建 Participant 表”的捷径。
5. 对文档结构，先列目录再填内容，保证需求、分工、看板、站会用词一致（R1—R5、M1—M12、D1—D8）。

### 解决方法

1. 已确认的组号（第八组）、仓库地址先填入；指导教师/其他成员学号用【待填】占位，D1 站会收齐后统一补齐。
2. R4 期满清零、Q2—Q5 写入需求说明“待确认事项”和站会行动项，由指导教师/高鑫杰在 D1 确认；确认前实现保留可配置/易修改的位置。
3. Participants JSON 的校验责任写进需求说明：Domain/Application 层校验重复、越权、移除自己、容量；周子然在 D2 验证查询翻译；数据库不建 Participant 表。
4. 文档统一用 Markdown、统一命名、统一版本号；D1 只交初稿，D2 再按站会结论更新。

### 证据（截图 / 命令 / commit）

- Git 提交：`03c8745`（D1 合并到 dev）、`2cf21b9`（合并 ER/边界表分支）；PR #1 合并到 main（`a45ac0a`）
- 仓库地址：https://github.com/2027484825-glitch/venue-booking-2b；main 保护已设置（PR + 1 approval + include admins + 禁止 force push/删除）
- D1 站会记录：2026-12-29 线上，纪要见 `docs/standup.md`（签到/截图待补）
- 微课索引表登记：个人微课 G1《Git 分支策略与冲突解决》已登记（班级索引表链接/截图待补）

### 反思

AI 可以快速给出文档框架和清单，但业务口径（尤其是 R4 期满清零、R5 双方确认时点、R3 两小时边界）不能由 AI 拍板。D1 我把这些点单独列为待确认，避免把“看起来完整”的文档直接当成定稿。另一个教训是：分工表不能只写“谁做什么”，还要写清文件所有权和“改别人文件先站会说明”，否则后面合并容易冲突。

---

## D2 / 2026-12-30（代码基线在 D1 晚间提前准备）

### 完成任务

1. 搭建 `VenueBooking.slnx` 四层解决方案：`SM.Domain`、`SM.Application`、`SM.Infrastructure`、`SM.Web` 与两个测试项目。
2. 实现领域模型：Venue、VenueSlot、Reservation、Participant（JSON 值对象）、SwapRequest、BookingRestriction、ViolationRecord、AuditLog；实现 R1—R5 核心规则。
3. 实现 Application 服务：VenueService、ReservationService、SwapService；吞吐创建、取消、审批、拒绝、强制取消、添加/移除参与者、调换。
4. 实现 Infrastructure：ApplicationDbContext、Identity、Participants JSON 映射、RowVersion、仓储、UnitOfWork、初始迁移、场地/时段种子、测试账号种子。
5. 实现 Web：AccountController（注册/登录/退出/拒绝访问）、Admin 区域（Dashboard、场地、预约审批/强制取消/完成）、前台场地/预约/调换页面。
6. 编写测试：Domain 11 个、Application 4 个；构建通过，InMemory 冒烟验证核心规则通过。
7. 执行 `tools/check-layers.ps1`：PASS 15 / WARN 0 / FAIL 0；结果见 `docs/design/layer-check-report.md`。
8. 编写 D2 文档：Identity 方案、Admin 骨架、权限路由、数据库、JSON 映射、测试计划、测试用例、D2 站会/看板/工作日志/AI 记录。
9. 完成 G1 微课 D2 实验设计与本地临时仓库预跑：验证 push 被拒、force push 覆盖共享分支、fetch/merge 安全同步；正式 AI 原始输出待 D2—D3 执行，见 `docs/microcourse/202421054032/experiment-plan.md`。

### 提交/文件

| 文件 | 说明 |
|------|------|
| `VenueBooking.slnx`、`src/**`、`tests/**` | 四层代码与测试 |
| `src/SM.Infrastructure/Persistence/Migrations/` | 初始迁移 |
| `docs/design/identity-plan.md`、`admin-skeleton.md`、`permission-routes.md` | Identity/Admin/权限 |
| `docs/design/database.md`、`json-mapping.md` | 数据库/JSON |
| `docs/test/test-plan.md`、`test-cases.md` | 测试 |
| `docs/design/layer-check.md`、`layer-check-report.md` | 分层检查 |
| `docs/microcourse/202421054032/experiment-plan.md`、`evidence/d2-git-prerun.md` | G1 微课 D2 实验设计与预跑 |
| `README.md` | 运行说明（配置/迁移/账号） |

### 遇到的问题

1. Infrastructure 初版引用了 Application 的 `IClock`/`IUserDirectory`，违反 `SM.Web → SM.Application → SM.Domain ← SM.Infrastructure` 的依赖方向。
2. InMemory 测试/预览时 EF Core 提示“不支持事务”，创建预约时抛异常。
3. 本机 SQL Server LocalDB 从 Web 进程连接失败（`Cannot create an automatic instance`），但 `dotnet ef database update` 和 `sqlcmd` 可连接；需要区分环境问题与代码问题。
4. 本机 `dotnet test` 的 testhost 因沙箱权限无法启动，改用 Agent 控制台冒烟验证核心规则。
5. Web 进程写入 Windows 事件日志被拒绝，导致异常处理时连接被关闭。

### 定位过程

1. 先跑 `dotnet build`，根据错误定位到 Infrastructure 的 using 和 ProjectReference；对照分层图，确认 Infrastructure 只能引用 Domain，因此把 `IClock`、`IUserDirectory`、`UserInfo` 移到 Domain 的 Abstractions。
2. 在 InMemory 冒烟中看到 `TransactionIgnoredWarning`，确认是 EF InMemory 不支持事务，配置 `InMemoryEventId.TransactionIgnoredWarning` 忽略；正式 SQL Server 仍使用事务。
3. 用 `sqlcmd` 和 `dotnet ef` 验证 LocalDB 数据库与迁移正常；Web 进程连接失败发生在启动时，进一步用独立控制台探针确认是运行环境的连接限制，不是连接串拼写错误。
4. `dotnet test` 报 testhost `OpenProcess` 拒绝访问，判断为沙箱限制；用控制台项目直接调用领域/服务逻辑，核心规则通过。
5. 事件日志错误通过 `builder.Logging.ClearProviders(); builder.Logging.AddConsole();` 改为仅控制台输出。

### 解决方法

1. 把领域/应用不依赖的基础抽象移到 Domain，Infrastructure 只引用 Domain；重新执行 `check-layers.ps1` 全部通过。
2. InMemory 仅作为本机预览/测试选项，正式连接仍为 SQL Server；迁移与种子不变。
3. 记录 SQL Server 连接的环境问题，代码保持 SQL Server 配置；已生成并应用迁移，`sys.tables` 验证无 Participant 表。
4. 保留 xUnit 测试，测试文件可编译；本机用控制台冒烟验证 R1/R2/R3/R4/R5 的核心逻辑。
5. 失败时给中文提示；事务回滚；并发异常转换为 `ConcurrencyConflictException`。

### 证据

- 构建：`dotnet build VenueBooking.slnx` 通过（0 warning / 0 error）。
- 迁移：`dotnet ef database update` 成功，表清单无 `Participant`；见 `docs/design/database.md`。
- 分层：`docs/design/layer-check-report.md`，PASS 15/0/0。
- 测试：`tests/SM.Domain.Tests`、`tests/SM.Application.Tests` 编译通过；控制台冒烟 `ALL PASS`。
- 微课预跑：临时 bare 仓库中复现 `fetch first` 拒绝、`push --force` 覆盖 Alice 提交、`fetch + merge` 解决冲突后双方提交保留；见 `docs/microcourse/202421054032/evidence/d2-git-prerun.md`。
- Git 提交：`a61b695`（Domain/R1—R5/领域测试）、`01cc370`（Application/Infrastructure/Web/Admin）、`63657b6`（D2 文档）、`0f71397`（工作日志）、`cb0efae`（合并 D2 基线到 dev）。

### D2 收尾（2026-12-30）

- 完成 D2 卢柳妍负责部分：Identity（注册/登录/退出/角色/账号种子）、Admin（Dashboard/场地/预约审批/强制取消/审计）、`Program.cs` 认证授权、权限策略和路由。
- 完成 D2 文档补实：Identity 方案、Admin 骨架、权限路由、数据库/JSON 映射、测试计划/用例、分层检查表（已填实际结果）、D2 站会/看板/工作日志。
- 复核结果：`dotnet build VenueBooking.slnx` 0 warning/0 error；`check-layers.ps1` PASS 15/0/0；初始迁移已应用；SQL Server `sys.tables` 无 Participant 表；InMemory 页面冒烟验证登录、角色拦截、管理员访问、预约创建/审批/取消。
- D2 收尾修正：`/Account/AccessDenied` 改为返回 403（避免越权拦截用 200 页面伪装成功）；复测未登录/普通用户/管理员三条路径。
- D2 卢柳妍部分结论：**已完成**。
- 仍待组员完成：高鑫杰/周子然/叶娴雅的 D2 代码 commit、D2 个人 AI 记录、周子然的 SQL Server 项目内验证、`dotnet test` 实际执行、`feature/web-ui` 集成。

### 反思

D2 最大的教训是“能编译”不等于“分层正确”。第一次构建失败正是因为 Infrastructure 反向引用了 Application 的接口；把抽象移到 Domain 后，依赖方向才真正成立。另一个教训是测试环境本身也会影响判断：SQL Server 连接和 testhost 失败都不是业务代码错误，必须用独立探针区分，不能把环境问题当成代码问题，也不能用 InMemory 的结果冒充 SQL Server 证据。

---

## D3 / 2026-12-31（提前准备；测试于 2026-12-30）

### 完成任务

1. 验收 M1 注册/登录/退出：注册新用户 `d3user`、自动登录、正常登录、POST 退出。
2. 验收角色授权：注册表单额外带 `Role=Admin` 不生效；新用户 `/Admin` 返回 403；未登录 `/Admin` 302 到登录；管理员 `/Admin` 200。
3. 验收 Admin 页面：管理员 `/Admin/Venues`、`/Admin/Reservations` 均 200（场地管理/审批列表入口可用，完整 CRUD 按 D4 验收）。
4. 准备 D3 站会、D3 看板、D3 测试执行记录和 D3 AI 记录；D3 代码沿用 D2 已实现的 Identity/Admin 基线，没有改业务代码。

### 验收证据

- 注册（含额外 `Role=Admin`）→ 200 首页并自动登录；随后 `/Admin` → 302 AccessDenied → 403。
- 新用户登录 → `/Reservations/My` 200。
- 退出 → 200 首页；再访问 `/Reservations/My` → 登录页。
- 管理员登录 → `/Admin/Venues`、`/Admin/Reservations` 均 200。
- 详细记录：`docs/test/execution.md` D3 节；用例：`docs/test/test-cases.md` TC-AUTH-01/04/05/07 等。

### 提交 / 文件

- 分支：`feature/identity-admin-d3`（从 D2 最新 dev 创建，已合入 dev）。
- D3 新增/更新：`docs/standup.md` D3 节、`docs/team/kanban.md` D3 看板、`docs/personal/202421054032/worklog.md`、`docs/ai-log/202421054032.md`、`docs/test/execution.md`、`docs/test/test-cases.md`。

### 仍待

- D3 领域/数据 PR #8、#7 已于 D4 合并，65/65；D3 站会结束时间/实际出席、叶娴雅 D3 四问仍待补。
- D4 的 Admin 场地 CRUD、审批/强制取消已在 D4 完成，见下节。

### 反思

D3 的代码在 D2 已经提前实现，所以 D3 的重点不是再写一遍，而是用真实请求验证“注册后是什么角色、退出后还能不能访问、普通用户能不能进后台”。特别是“注册表单多传一个 Role=Admin 会不会提权”，必须实际试；代码里注册只加 `User` 角色，测试结果也验证了这一点。

---

## D4 / 2027-01-01（功能冻结）

### 完成任务

1. 合并并核对 D3：高鑫杰 PR #8、周子然 PR #7 合入 `dev` `9702921`，领域/应用测试 65/65；D3 代码和测试收尾。
2. 完成 Admin 场地 CRUD：新增、编辑、上下架，管理员页面 200；成功 POST 回到 `/Admin/Venues`；下架场地在公开列表不可见。
3. 完成 Admin 预约管理：列表/状态筛选、详情、通过、拒绝、强制取消；成功 POST 回到 `/Admin/Reservations/Details/{id}`；审计显示强制取消理由。
4. 权限与安全：普通用户访问 `/Admin` 403；无效 ID 404；无防伪令牌 400；user2 连续 5 次错误密码后锁定，正确密码仍被锁定。
5. 修复 Admin POST 重定向丢失 Admin area 的问题：该问题会让成功后跳到公开 `/Venues` 路径；修复后 Admin 操作统一回到 `/Admin/...`。
6. 12 项 MVP 逐项验收：M1—M10 通过，M11/M12 按分工计划在 D5—D7；未把计划项写成通过。
7. 整理 G1 录制材料：6:40 脚本、PPT、速查卡初稿、AI Prompt、本地 Git 演示和检查清单；真实 AI 原始输出和 6—7 分钟本人录制视频仍待完成。

### 证据

- [D4 Admin 验收记录](../../test/d4-admin-verification.txt)
- [D4 MVP 验收表](../../test/mvp-acceptance.md)
- [D3 合并后 65/65 记录](../../test/domain-d3/README.md)
- [G1 录制材料](../../microcourse/202421054032/recording/README.md)
- 构建：0 错误（6 条 NU1900 为 NuGet 网络审计警告）。

### 仍待

- D4 微课视频和真实 AI 原始输出必须由本人完成，不能由 AI 代录/代造。
- D4 其他成员四问、日志、AI 记录按各人分支补。
- D3 站会结束时间/实际出席、叶娴雅 D3 四问仍待确认。
- M11/M12、50 并发、D6 交叉验收、D7 发布按后续计划。

### 反思

D4 的 Admin 功能代码在 D2 已经存在，但“代码有动作”不等于“页面操作闭环正确”。实际用 Cookie + 防伪令牌走 POST 后发现，成功后的 `RedirectToAction` 丢失了 Admin area，会跳到公开场地页；只改一行重定向，却必须通过真实请求才能发现。微课视频同理：材料可以整理，但本人声音、真实 AI 原始输出不能由 AI 代造，这条边界要守住。

---
