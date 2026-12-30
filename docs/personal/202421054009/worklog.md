# 个人工作日志 · 周子然

信管2401 · 周子然 · 202421054009

## D1 · 2026 年 12 月 29 日

第八组 · 体育场馆预约系统（卡 2-B） · 数据与基础设施

### 完成任务

今天先用 SSMS 验证 SQL Server 能否解析参与者名单，再通过独立的 EF Core 8 控制台程序验证连接和筛选。两次检查分别验证了数据库本身和 C# 程序访问数据库的能力。

整理了场地、时段、预约和调换等对象的数据字典，给出索引、参与者 JSON 存储、首轮迁移和种子数据方案。设计稿列出 23 条待测案例，其中一项检查取消预约后能否保留历史名单，同时只释放一次名额。

### 遇到的问题、定位过程和解决方法

| 问题 | 定位过程 | 处理结果 |
|---|---|---|
| SSMS 连接时证书验证失败 | 数据库服务正在运行，错误信息指向证书信任链 | 在本机开发实例上保留加密并信任服务器证书，随后成功查询 SQL Server 版本及兼容级别 |
| NuGet 还原报 NU1301 | 环境变量指向本机 6524 端口，该端口的 TCP 连接失败，系统代理使用 7899 | 临时调整当前窗口的代理。一次还原被取消后，改用串行还原，26.6 秒后命令成功 |

### 验证记录

#### SQL Server 连接与 JSON 查询

首次连接本机 SQL Server 时，SSMS 提示证书链由不受信任的颁发机构签发。

![图 1　SSMS 登录时的证书链错误](images/d1/ssms-certificate.png)

在本机开发实例上勾选“信任服务器证书”后，连接成功。查询结果显示 SQL Server 版本为 2022，所列数据库的兼容级别均为 160。用 `OPENJSON` 解析参与者数组，得到测试用户 A（`U001`）和测试用户 B（`U002`）。

![图 2　SSMS 中的数据库版本、兼容级别和参与者查询结果](images/d1/ssms-openjson.png)

#### NuGet 依赖还原与 EF Core 查询

第一次执行 `dotnet restore` 时，NuGet 无法加载服务索引。报错中的 `127.0.0.1:6524` 与当前窗口的代理设置一致，端口连接测试失败。

![图 3　NuGet 还原失败，错误代码 NU1301](images/d1/nuget-nu1301.png)

我在当前 PowerShell 窗口把代理端口临时改为 `7899`。一次下载被取消后，改用 `dotnet restore --disable-parallel` 串行还原，26.6 秒后成功。随后执行 `dotnet run --no-restore`，独立检查程序输出 `PASS`。

![图 4　依赖还原成功，EF Core 8 通过 SQL Server 查询参与者](images/d1/efcore-openjson.png)

EF Core 8.0.34 连接 SQL Server 16.0.1000.6 后，查询只返回 `U001` 和 `U002`，与 SSMS 的结果一致。相似编号 `U0010` 未被选中。此次没有在小组项目中执行建库、实体写入或并发测试。

### 当日文件

- [数据库设计与验证记录](../../design/d1-infra-review.md)
- [AI 使用记录](../../ai-log/202421054009.md)
- [D7 微课选题](../../microcourse/202421054009/registration.md)

### 尚待核对

个人设计中的 28 个时段是单日测试样本。小组项目的默认种子规模及现有迁移需另行核对。跨场地同时占位和禁约期内新增违约的处理仍需统一。

## D2 · 2026 年 12 月 30 日

第八组 · 体育场馆预约系统（卡 2-B） · 数据与基础设施

### 当日任务与完成情况

昨天用独立程序验证了 SQL Server 能解析 JSON。今天按小组看板 D2-Z1 和 D2-Z2 的分工，重点检查项目自己的仓储能否按参与者找到预约，以及网页提交的名单、占位数能否与数据库记录对应。

| 检查项 | 结果 |
|---|---|
| D2-Z1 迁移、映射和种子 | 空库迁移成功。两次初始化均有 294 段，七天内缺失的首尾两段可以补齐 |
| D2-Z2 查询翻译和并发 | 捕获到按 userId 查询的 OPENJSON 语句。四处并发列已核对，旧版本占位写入被拒绝。独立请求抢位待联调 |
| 网页联调 | 预约 #1 的三人名单、发起人及占位数与数据库一致 |
| 原解决方案测试 | 15 项中 14 项通过，1 项在首次添加参与者时失败 |

### 同步项目代码

克隆个人分支后，先用 `git branch` 核对当前分支为 `feature/infra-db`，再用 `git merge --ff-only origin/dev` 将本地版本从 `f48eadc` 快进到 `c71a7e4`。`git status` 显示工作区干净。本次验证以 `c71a7e4` 为准，使用小组已有的迁移文件。

### 环境与构建

本机使用 Windows PowerShell 5.1、Git 2.56.1.windows.2 和 Visual Studio Community 2026（18.11.0）。本次构建使用 .NET SDK 10.0.402，项目目标为 `net8.0`，测试运行时为 .NET 8.0.34。数据库为 SQL Server 2022 Express（16.0.1000.6），通过 SSMS 22 连接 `.\SQLEXPRESS`。昨天的独立程序使用 EF Core 8.0.34，今天小组项目实际加载的是 8.0.11。

| 环节 | 遇到的问题 | 排查和处理结果 |
|---|---|---|
| 克隆仓库 | Git 通过本机代理访问 GitHub 时连接失败 | 本次克隆用 `git -c http.proxy= clone` 临时停用 Git 代理，成功拉取个人分支 |
| 14:36 还原依赖 | Web、基础设施和两个测试项目报 NU1301，日志中显示 `127.0.0.1:6524` 拒绝连接 | 14:42 分别测试直连和本机 7899 端口，两条路径都可访问 NuGet。本次临时使用 7899 串行还原，6 个项目全部成功。构建用时 5.61 秒，0 警告、0 错误 |
| 查看报错 | 部分中文输出出现乱码，难以直接读出错误内容 | 重试时改用英文命令行输出。测试中仍有中文乱码，结合失败用例、堆栈行号和代码中的返回信息定位 |

还原与构建分两步进行。还原阶段使用临时 NuGet 配置，从官方源串行下载依赖。构建时指定 `--no-restore`，便于区分依赖下载失败和编译错误。以下为对应的项目命令，省略本机临时配置路径。

```powershell
dotnet restore VenueBooking.slnx --disable-parallel
dotnet build VenueBooking.slnx --no-restore
```

![图 5　首次还原报 NU1301，日志显示 6524 端口](images/d2/nu1301.png)

![图 6　重新还原后解决方案构建成功](images/d2/build.png)

### 测试中的一处失败

14:51 执行 `dotnet test VenueBooking.slnx --no-build --no-restore`。领域层通过 11/11，应用层通过 3/4，合计通过 14/15。

![图 7　领域层 11 项通过，应用层添加参与者用例失败](images/d2/tests.png)

失败用例是 `AddParticipant_Rejects_Duplicate_And_Remove_Self`。检查 [ReservationServiceTests.cs](../../../tests/SM.Application.Tests/ReservationServiceTests.cs) 第 82 至 84 行，第一次添加参与者后，第 83 行就断言失败，后续的重复添加和移除自己还没有执行。

测试数据里 `u2` 是用户编号，用户名是 `user2`。添加参与者时，[ReservationService](../../../src/SM.Application/Services/ReservationService.cs) 按用户名或邮箱查找，传入编号时返回“未找到该注册用户。”后续应以用户名和邮箱分别指向同一用户，再验证重复添加。我没有改动应用层同学的测试文件，待相关修改合入后复跑。

### SQL Server 迁移与仓储查询

在本机确认 SQL Server 服务运行后，编译并运行引用 `SM.Infrastructure` 的[数据库检查程序](../../../tools/D2SqlCheck/Program.cs)。程序连接独立验收库，通过 `InitializeDatabaseAsync` 调用 `MigrateAsync`，再写入场地、时段、账号和角色。随后在 SSMS 中查询 `__EFMigrationsHistory`、业务表和系统目录，核对迁移记录、种子数量及字段类型。首次应用 `20261229132246_InitialCreate` 后，在同一天再次初始化，场地、时段和账号数均未增加。

昨天设计稿中的 28 个时段是单日样本。今天查到项目按 3 个场地、7 天、每天 14 个整点时段初始化，每场 98 段，共 294 段。体育馆1号场、体育馆2号场、羽毛球馆的容量分别为 3、1、4。另有 5 个账号、2 个角色。

![图 8　SSMS 查询首次迁移、场地时段、账号和表结构](images/d2/schema.png)

`Reservations.Participants` 为 `nvarchar(max)`，没有独立参与者表。`Reservations`、`VenueSlots`、`SwapRequests` 和 `BookingRestrictions` 均有 8 字节的 `RowVersion` 列。

只查发起人可能直接匹配 `RequesterId`，无法判断名单查询是否生效。检查程序在事务内创建由 user1 发起、user2 参加的预约，保存后调用 `ChangeTracker.Clear()` 清空跟踪缓存，再用 `ListByUserAsync` 分别查询三人的预约。user1、user2 各查到 1 条，未加入的 user3 查到 0 条。执行的 SQL 中包含 `OPENJSON` 和 `userId`。事务回滚后，预约数和该时段占位数都为 0。详见[数据库复验记录](../../design/d2-sqlserver-check.md)。

### 网页预约与数据库核对

将 Web 项目的 `Database__UseInMemory` 设为 `false`，连接独立开发库 `Venue2B_Web_D2`。首次启动时 `Seed__Enabled=false`，场地列表可正常查询，但测试账号尚未初始化。将该配置改为 `true`，在本机设置测试密码并重启 Web 服务，继续验证登录和预约。

我选择了体育馆1号场 12 月 31 日 08:00 至 09:00 的时段。未登录时页面先跳到登录页，使用 user1 登录后回到原时段的预约表单。当时容量为 3，已占 0。

![图 9　提交前的时段列表](images/d2/slots.png)

15:26，添加 user2、user3 并提交。网页显示预约 #1 待审核，名单包含发起人在内共 3 人。

![图 10　我的预约中显示三人名单](images/d2/submitted.png)

我用[只读查询](../../../tools/D2SqlCheck/booking.sql)核对了预约 #1 和时段 #15。该时段已占 3 人，剩余 0 人。名单为有效 JSON，有 3 个不同的用户编号，只有 user1 的发起人标记为真。三人的账号、显示名和身份均能对应。

![图 11　SSMS 核对预约状态、占位数和 JSON 中的三名用户](images/d2/booking.png)

### 个人微课 D7 · 防止越权访问

用普通窗口登录 user1，再用无痕窗口登录 user2，分别查看预约 #1。两人都能看到名单，只有 user1 的页面显示移除按钮。

![图 12　发起人 user1 可移除其他参与者](images/d2/owner.png)

![图 13　参与者 user2 可查看名单，页面没有移除按钮](images/d2/participant.png)

为确认服务端也检查操作人身份，15:35 在临时项目副本中运行了两项独立测试。

| 操作 | 调用结果 | 回读名单人数 | 已占人数 |
|---|---|---|---|
| 参与者 user2 移除 user3 | 拒绝 | 3 → 3 | 3 → 3 |
| 发起人 user1 移除 user3 | 成功 | 3 → 2 | 3 → 2 |

[两项应用服务测试](../../microcourse/202421054009/d2/README.md)均通过。测试先调用 `GetAsync` 验证查看权限，再调用 `RemoveParticipantAsync` 移除 user3，最后重新读取名单和时段记录。各用例从相同的三人预约开始，使用独立的 EF Core InMemory 数据库。网页库中的预约未执行移除操作。

### 晚间补测

Git 直连时连接被重置。通过本机代理执行 `git fetch origin`，将个人分支快进到 `a5fb537`，再合入 `origin/dev` 的 `fd6379f`，没有冲突。

排期只生成七天，原来的查询却把场地全部历史时段的开始时间都读了出来。修改 `DbInitializer` 后，查询和生成从同一个日期起算，只处理七天内的记录。第一次构建提示找不到 `ToHashSetAsync`（CS1061），保留原来的 `ToListAsync` 和 `ToHashSet` 后，解决方案构建通过，0 警告、0 错误。

21:34 在本机 SQL Server Express 复跑 [D2SqlCheck](../../design/d2-sqlserver-check.md)。临时删去第一天的首段和最后一天的末段，再加两条范围外记录。初始化补回两段，范围外的记录仍在。另用同一时段的两份快照依次占最后一个名额，旧版本保存失败，回滚后占位为 0。代码提交为 `ebe747c`。

| 测试范围 | 结果 | 说明 |
|---|---|---|
| 当前分支解决方案 | 14/15 | 领域层 11/11，应用层 3/4，仍在首次添加参与者时提示找不到用户 |
| 临时副本对照 | 15/15 | 仅替换为队友分支 `15df064` 的 `ReservationServiceTests.cs`，首次用用户名添加，再用邮箱重复添加。首次添加、重复添加和移除自己三处断言均通过 |
| 临时副本联测 | 43/43 | 使用 [PR #3](https://github.com/2027484825-glitch/venue-booking-2b/pull/3) 的 `15df064` 源码与测试，保留本次修改的 `DbInitializer`。首次增量构建未识别新增的 `EnsureCapacity`，用 `--no-incremental` 全量重建后，领域层 17/17、应用层 26/26 |
| D7 越权用例 | 2/2 | 在仓库内单独运行，参与者被拒绝、发起人可移除 |

### 后续工作

- 等应用层测试修正合入 `dev`，再复跑解决方案。对照用的测试文件没有带入个人分支。
- 联调两个独立请求抢同一名额时的返回提示和最终占位数，D5 再做 50 并发压测。
- 在个人微课中另做独立的 AI 对照实验，保留提问原文、原始回答和实测结果。

[当日 AI 使用记录](../../ai-log/202421054009.md)
