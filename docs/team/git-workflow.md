# 小组 Git 协作与每日提交流程

> 项目：卡2 体育场馆预约 · 路线B
> 适用范围：D1—D8；4 人组
> 依据：《一个小组维护一个 Git 项目（一个 Repository）》《课程设计 Git 每日提交规范》《卡2-B 小组分工与每日工作计划》

## 1. 总原则

1. **一个小组一个仓库**：所有成员 clone 同一仓库，不搞“一人一仓库”。
2. 每人使用自己的 Git 账号，不共用账号；提交前配置个人 `user.name` / `user.email`。
3. 每天至少 1 次有效提交；提交内容与当日角色任务强相关；只改 README/空行/注释的提交无效。
4. `main` 受保护，禁止直接 push、禁止 force push；日常集成在 `dev`，功能在 `feature/*` 分支。
5. 连接串、密码、测试账号密码不提交仓库；本地用 user secrets 或环境变量。
6. 合并前至少一名组员看 diff；D5 由卢柳妍打 `v0.9`，D7 打 `v1.0`。

---

## 2. 分支策略

```
main（受保护，只接受合并）
 └── dev（集成）
      ├── feature/identity-admin   （卢柳妍）
      ├── feature/domain-app       （高鑫杰）
      ├── feature/infra-db         （周子然）
      └── feature/web-ui           （叶娴雅）
```

**规则**

- `main`：只做版本发布；不能直接 push；不能 force push；合并前至少 1 人评审。
- `dev`：每天合并功能分支；用于联调和每日验收。
- `feature/*`：每人从 `dev` 拉出，完成一个模块/任务后合并回 `dev`；不要长期不合并。
- 合并前先 `git pull`（或 fetch/rebase）更新 `dev`，解决冲突后再提交。
- 迁移文件由周子然独占；别人不直接改 `Migrations/`。
- D5 后不新增功能；D6 只修复；D7 只部署/文档；D8 汇报。

---

## 3. 仓库初始结构（D1）

```
<repo>/
├── README.md
├── .gitignore
├── appsettings.template.json
├── src/
│   ├── SM.Domain/
│   ├── SM.Application/
│   ├── SM.Infrastructure/
│   └── SM.Web/
├── tests/
│   ├── SM.Domain.Tests/
│   └── SM.Application.Tests/
└── docs/
    ├── requirements/
    ├── team/
    ├── design/
    ├── test/
    ├── ai-log/
    ├── personal/
    ├── microcourse/
    ├── standup.md
    ├── ai-guideline.md
    └── review/
```

> D1 只需要先建仓库、分支、docs 目录和 README/.gitignore；`src/`、`tests/` 在 D2 由周子然/高鑫杰创建四层项目时补齐。

---

## 4. D1 仓库准备步骤（卢柳妍）

### 4.1 建仓库与成员

1. 在 GitLab（或教师指定平台）创建**一个**空仓库，例如 `sm-campus-booking`；不要按人建多个仓库。
2. 将 3 名组员加入为 Developer，组长为 Maintainer；确认每人都能 clone 并推送自己的分支。
3. 仓库地址填入 `docs/team/division.md`、需求说明和 README：`https://github.com/2027484825-glitch/venue-booking-2b`。
4. 仓库可见性按教师要求设置：如课程未要求公开，建议设为私有/仅组内可见；如教师要求公开提交，则保持公开，但只放课程相关内容，避免其他组直接复制。

### 4.2 保护 main

在 GitLab/GitHub 的仓库设置中：

- 保护 `main` 分支；
- 禁止直接 push（只允许 Merge Request/Pull Request）；
- 禁止 force push；
- 至少 1 名组员批准后合并；
- 不要求管理员强制推送到 main。

> 具体菜单名称因平台版本不同略有差异；以平台实际界面为准。设置完成后截图存入个人工作日志。

### 4.3 创建分支

```bash
git clone <repo-url>
cd <repo>
git checkout -b dev
git push -u origin dev
```

各成员从 `dev` 创建自己的功能分支：

```bash
git checkout dev
git pull origin dev
git checkout -b feature/identity-admin   # 卢柳妍
# 高鑫杰：feature/domain-app
# 周子然：feature/infra-db
# 叶娴雅：feature/web-ui
git push -u origin feature/identity-admin
```

### 4.4 个人 Git 配置

```bash
git config --global user.name "卢柳妍"
git config --global user.email "<你的 Git 注册邮箱>"
```

不要使用组员或他人的账号提交。个人报告中的 commit 列表必须能对应到自己的名字。

### 4.5 首次提交

```bash
git add README.md .gitignore appsettings.template.json docs/
git commit -m "docs: 初始化仓库文档结构与协作规范"
git push origin feature/identity-admin
```

然后在平台上向 `dev` 发 Merge Request/Pull Request，至少 1 人看 diff 后合并。

### 4.6 仓库可用检查表

- [ ] 4 名成员都已加入仓库
- [ ] `main` 已保护，禁止直接 push/force push
- [ ] `dev` 已创建
- [ ] 4 个功能分支已创建（或按模块创建）
- [ ] 每人能 clone/pull/push 自己的分支
- [ ] README、docs 目录、`.gitignore` 已提交
- [ ] 仓库地址已写入分工表/需求说明/README
- [ ] 仓库中搜索不到密码/连接串
- [ ] 仓库地址、分支保护截图已保存

---

## 5. 每日工作流

```bash
# 1. 更新 dev
git checkout dev
git pull origin dev

# 2. 切回自己的功能分支并合并/变基 dev
git checkout feature/identity-admin
git merge dev            # 或 git rebase dev；团队统一一种做法

# 3. 修改、构建、测试
dotnet build
dotnet test

# 4. 只添加自己的改动
git status
git add <files>
git commit -m "feat(identity): 添加 Admin 区域骨架"

# 5. 推送自己的分支
git push origin feature/identity-admin

# 6. 在平台向 dev 发 MR/PR，至少 1 人看 diff 后合并
```

**禁止**

- 直接 push `main`；
- `git push --force`（包括 `-f`）；
- 共用账号提交；
- 把别人机器上的 `bin/`、`obj/`、数据库文件、用户 secrets 提交；
- 用“update”“modify”“aaa”之类无意义 message；
- 在 D7 晚上一次性补写多天的 AI 记录/工作日志。

---

## 6. Commit Message 规范

格式：`<type>: <subject>` 或 `<type>(<scope>): <subject>`

| type | 含义 | 示例 |
|------|------|------|
| feat | 新功能 | `feat(identity): 添加 Admin 区域骨架` |
| fix | Bug 修复 | `fix(reservation): 修复取消后名额未释放` |
| docs | 文档 | `docs(requirements): 完成卡2需求说明` |
| style | 样式（不影响逻辑） | `style(web): 统一 Bootstrap 布局` |
| refactor | 重构 | `refactor(domain): 提取容量校验方法` |
| test | 测试 | `test(domain): 覆盖R3两小时边界` |
| chore | 构建/工具 | `chore(repo): 初始化.gitignore` |

**D1 推荐提交**

```bash
git commit -m "docs(requirements): 完成卡2体育场馆预约需求说明"
git commit -m "docs(team): 完成小组分工与D1-D8计划"
git commit -m "docs(team): 建立D1进度看板"
git commit -m "docs(standup): 记录D1站会与AI复盘"
git commit -m "docs(ai): 建立AI使用规范与个人记录"
git commit -m "docs(microcourse): 登记卢柳妍微课选题G1"
```

**D2 推荐提交**

```bash
git commit -m "docs(design): 完成Identity角色与测试账号方案"
git commit -m "docs(design): 完成Admin骨架与权限路由约定"
git commit -m "docs(test): 完成D2测试计划与用例清单"
git commit -m "docs(design): 记录分层引用检查"
git commit -m "docs(team): 更新D2看板与站会纪要"
git commit -m "feat(identity): 添加Admin区域骨架"
```

> 提交信息按实际改动写；不要把多条不相关改动塞进一个巨大提交，也不要只提交 README。

---

## 7. `.gitignore` 建议

```gitignore
# Build
bin/
obj/
[Oo]ut/
[Tt]est[Rr]esults/

# IDE
.vs/
.vscode/
*.user
*.suo
*.sln.iml
.idea/

# Local secrets / config
appsettings.Development.json
appsettings.Local.json
*.env
.env.*
secrets.json
*.pfx

# Local database / logs
*.db
*.db-shm
*.db-wal
*.mdf
*.ldf
logs/
*.log

# OS
.DS_Store
Thumbs.db
```

> 说明：`appsettings.Development.json` 是否忽略按团队约定执行。本项目要求密码/连接串不进仓库，因此建议忽略本地 Development 配置，用 `appsettings.template.json` + user secrets 代替。若教师要求提交 Development 配置，必须确保其中没有任何真实密码/连接串。

---

## 8. 配置与密钥

### 8.1 模板文件（可提交，不含真实密码）

`appsettings.template.json`：

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SmCampusBooking;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  },
  "Seed": {
    "Enabled": false,
    "AdminPassword": "<use user-secrets or environment variable>",
    "UserPassword": "<use user-secrets or environment variable>"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### 8.2 本地 user secrets

```bash
# 只对 SM.Web 项目初始化一次
dotnet user-secrets init --project src/SM.Web/SM.Web.csproj

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\MSSQLLocalDB;Database=SmCampusBooking;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True" --project src/SM.Web/SM.Web.csproj
dotnet user-secrets set "Seed:Enabled" "true" --project src/SM.Web/SM.Web.csproj
dotnet user-secrets set "Seed:AdminPassword" "<自己设置的强密码>" --project src/SM.Web/SM.Web.csproj
dotnet user-secrets set "Seed:UserPassword" "<自己设置的强密码>" --project src/SM.Web/SM.Web.csproj
```

> 密码只存在本机 user secrets，不在群聊、截图、README、AI 对话里明文传播。README 只写“如何设置”，不写实际密码。

### 8.3 部署/局域网

- 本机开发：LocalDB 或本机 SQL Server；
- 局域网演示：SQL Server 实例、连接串通过环境变量/user secrets 注入；
- 不要把带密码的连接串提交到仓库；
- README 写清端口、防火墙、启动命令和测试账号用户名（不写密码）。

---

## 9. 个人贡献证据（报告用）

```bash
# 我的提交列表
git log --author="卢柳妍" --date=short --pretty=format:"%h %ad %s" --all

# 每个成员的提交数
git shortlog -sn --all

# 看某次提交改了什么
git show <commit-hash> --stat
```

个人报告必须贴：

- Git 提交截图；
- 自己提交的 Commit 列表；
- 能对应自己模块与时间的 commit（避免只有一次大提交）。

**检查点**

- Git 用户名是否每人不同；
- 是否有人 0 提交；
- Commit 内容是否与角色匹配；
- 修改文件是否集中在自己的模块；
- 是否能在 Git 历史中找到自己的名字。

---

## 10. D1/D2 提交对照

| 日期 | 卢柳妍提交 | 主要文件 | 验收 |
|------|------------|----------|------|
| D1 | 需求说明、分工表、看板、站会、AI 规范、微课登记、个人日志 | `docs/requirements/`、`docs/team/`、`docs/standup.md`、`docs/ai-guideline.md`、`docs/ai-log/`、`docs/personal/`、`docs/microcourse/` | 仓库可用；文档齐全；至少 1 次有效提交 |
| D2 | Identity 方案、Admin 骨架、测试计划、权限/路由约定、分层检查、看板/站会更新、个人日志 | `docs/design/`、`docs/test/`、`Areas/Admin/`、`Program.cs` | 四层项目可构建；Admin 骨架编译；测试计划评审；每日提交 |

---

## 11. 常见错误

| 错误 | 后果 | 避免方法 |
|------|------|----------|
| 每人一个仓库 | 团队协作分 0；无法合并 | 一个小组一个仓库 |
| 只在本地写、不 push | 个人贡献度为 0 | 每天 push 到自己的功能分支 |
| 共用账号 | 按作弊处理 | 每人独立账号、独立邮箱 |
| 只改 README | 当日提交无效 | 提交业务代码/设计/测试/真实文档 |
| 直接把密码/连接串提交 | 安全风险、扣分 | user secrets/环境变量；`.gitignore` |
| 直接 push main / force push | 破坏历史 | main 保护；MR/PR 合并 |
| D7 一次性补 AI 记录 | 按无效处理 | 每天同步更新 |
| 迁移冲突 | 数据库不一致 | 周子然独占迁移；别人提需求 |

---

**维护人**：卢柳妍
**版本**：D1
