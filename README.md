# 校园体育场馆预约系统（卡2 · 路线B）

> 《Web技术及应用》课程设计 · 2026-2027 学年第一学期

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
| 指导教师 | 【待填：指导教师】 |
| 当前阶段 | **D1：需求、分工与规则边界** |

## 当前状态

- [x] 需求说明初稿（`docs/requirements/requirements.md`）
- [x] 小组分工表（`docs/team/division.md`）
- [x] D1 进度看板（`docs/team/kanban.md`）
- [x] D1 站会纪要（`docs/standup.md`）
- [x] AI 使用规范（`docs/ai-guideline.md`）
- [x] 个人微课选题登记（`docs/microcourse/202421054032/`）
- [x] 个人工作日志/AI 记录（D1）
- [x] ER 图（高鑫杰；已合入 dev，待双人复核）
- [x] R1—R5 规则边界案例表（高鑫杰；初稿已合入 dev，待双人复核）
- [ ] 页面清单/线框图（叶娴雅）
- [ ] JSON 映射/数据字典/迁移计划（周子然）
- [ ] 仓库成员加入（main 已保护；当前 2/4 人，2 个邀请待接受）

> D1 是文档与仓库准备阶段，尚无可运行系统；D2 开始搭建四层项目与数据库，README 的运行步骤在 D2—D7 逐步补齐。

## 文档索引

| 文档 | 路径 | 说明 |
|------|------|------|
| 需求说明 | `docs/requirements/requirements.md` | 范围、角色、流程、FR、R1—R5 口径、验收 |
| 分工表 | `docs/team/division.md` | 角色、文件所有权、阶段负责人、RACI |
| 进度看板 | `docs/team/kanban.md` | D1 任务、状态、验收 |
| Git 协作 | `docs/team/git-workflow.md` | 分支、提交、密钥、D1 仓库准备 |
| 站会纪要 | `docs/standup.md` | 每日四问 + 决议/行动项 |
| AI 规范 | `docs/ai-guideline.md` | 三类边界、留痕、风险 |
| 个人 AI 记录 | `docs/ai-log/202421054032.md` | 卢柳妍 |
| 个人工作日志 | `docs/personal/202421054032/worklog.md` | 卢柳妍 |
| 微课登记 | `docs/microcourse/202421054032/registration.md` | D7 防止越权访问 |
| 微课元数据 | `docs/microcourse/202421054032/metadata.yaml` | 索引站元数据 |
| 小组工作计划（卡2-B） | `docs/team/卡2-B_小组分工与每日工作计划_实名版.docx` | 实名版分工与 D1—D8 计划 |

**仓库基础文件**：`README.md`（本文件）、`.gitignore`、`appsettings.template.json`（配置模板，不含密码）。

## 分支与协作

- `main` 受保护；`dev` 集成；功能分支：`feature/identity-admin`（卢柳妍）、`feature/domain-app`（高鑫杰）、`feature/infra-db`（周子然）、`feature/web-ui`（叶娴雅）。
- 每天至少 1 次有效提交；合并前至少 1 人看 diff。
- 密码/连接串不提交仓库；本地用 user secrets（见 `docs/team/git-workflow.md`）。
- 每日站会 10 分钟；纪要写入 `docs/standup.md`。
- AI 使用记录每人一份，随开发同步更新；不把同学学号/联系方式输入外部 AI。

## 运行说明

> D1 尚未创建解决方案与数据库，本节为占位；D2—D7 由周子然/卢柳妍补全。

```text
【D2 待补】环境要求、SQL Server 连接、dotnet restore/build、database update、dotnet run、测试账号
```

## 待补齐

- 指导教师、其他成员学号；
- D1 站会实际卡点、组内确认；
- ER 图、边界案例表、页面清单/线框图（组员提交后放 `docs/design/`）；
- D2 四层项目、数据库迁移与种子；
- 测试账号密码的配置步骤（只写方法，不写明文）。

---

**最后更新**：D1 / 2026-12-29
