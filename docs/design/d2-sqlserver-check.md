# D2 数据库迁移、种子与拼场查询复验

## 从空库运行

适用于 Windows 本机 SQL Server Express（实例名 SQLEXPRESS），使用 Windows 身份验证。当前账户需要建库权限和 .NET 8 运行时。仓库根目录下执行以下命令。

```powershell
dotnet run --project tools/D2SqlCheck/D2SqlCheck.csproj
```

每次运行新建一个带时间和随机后缀的 Venue2B_D2_ 验收库，保留数据库供 SSMS 复查。程序生成临时账号密码，既不打印也不写入配置文件。该库仅用于本机复验。网页演示另用开发库，按项目 README 配置。

程序引用 SM.Infrastructure，使用与 Web 启动相同的 InitializeDatabaseAsync。SQL Server 分支先执行 MigrateAsync，再调用 DbInitializer 和 IdentitySeeder。首次迁移为 20261229132246_InitialCreate。单独执行 database update 只应用迁移，场地、时段和账号由上述初始化代码写入。

## 核对项目

| 检查 | 预期 |
| --- | --- |
| 迁移与表结构 | 已应用首次迁移，无待执行迁移。Reservations.Participants 为 nvarchar(max)，无 Participant 或 Participants 表 |
| 并发列 | VenueSlots、Reservations、SwapRequests、BookingRestrictions 均有 rowversion 列 |
| 同日初始化两次 | 两次均为 3 个场地，容量依次为 3、1、4。每场自当天起 7 天，每天 08:00 至 22:00 共 14 段，每段 1 小时。每场 98 段，合计 294 段 |
| 账号 | 1 名 Admin、4 名 User，角色关联符合种子配置 |
| 查询与回读 | user1 发起、user2 参加、user3 未参加。三人查询分别命中 1、1、0 条，user2 有效占位，user3 未占位 |
| 清理 | 回滚测试事务后，预约数为 0，测试时段占用为 0 |

## 为什么要用第二个用户查

ListByUserAsync 对发起人和参与者使用“或”条件。只用发起人查，即使 JSON 筛选失效也可能得到正确结果。测试保存预约后清空 EF 跟踪缓存，再使用名单里的非发起人查询，并检查实际执行的 SQL 是否包含 OPENJSON 和 userId。最后用无关用户做反例。若 SQL 断言失败，应分别核对命中记录和实际翻译方式。

## 复查与留证

在 SSMS 连接本机实例，刷新“数据库”，选中终端第一行的库名，执行 [inspect.sql](../../tools/D2SqlCheck/inspect.sql)。SQL Server 可能把 rowversion 显示为 timestamp。保存终端与查询结果，记录运行时间和对应版本。

本项覆盖数据库初始化和仓储查询。页面登录、接口授权和并发抢位需分别验证。

## 2026 年 12 月 30 日复验结果

本次使用 `feature/infra-db` 上的 `c71a7e4`，SQL Server 2022 Express 16.0.1000.6，项目加载的 EF Core 为 8.0.11。检查程序在仓库外编译，引用该版本的 `SM.Infrastructure`。仓库内的项目按相对路径引用同一个模块。

### 空库迁移与重复初始化

14:51 开始检查，验收库为 `Venue2B_D2_20261230_145111_81b8bd`。两次初始化后均只有一条迁移记录。每个场地各有 98 个时段，第二次启动未重复写入。SSMS 中 `Participants` 的类型为 `nvarchar`，`max_length` 为 -1，即 `nvarchar(max)`。四个 `RowVersion` 列均显示为 8 字节的 `timestamp`。

```text
Applied migrations: 20261229132246_InitialCreate
PASS: InitialCreate, Participants column only, 4 rowversion columns
PASS 1/2: 3 venues, 294 slots, 5 accounts, 2 roles
PASS 2/2: 3 venues, 294 slots, 5 accounts, 2 roles
```

### 仓储查询与回滚

以下为程序输出节选。本次事务只写入 user1、user2 两人，user3 用于检查误命中。

```text
Participant query returned 1 row(s)
SQL: FROM OPENJSON([r].[Participants], '$') WITH (
PASS: ListByUserAsync / OPENJSON / userId
PASS: requester=1, participant=1, unrelated=0, active seat checks
PASS: rollback / 0 reservations / 0 occupied seats
PASS: D2 SQL Server checks completed
```

[SSMS 中的迁移、种子和回滚结果](../personal/202421054009/images/d2/schema.png)

### 网页预约与数据库核对

网页连接另一个开发库 `Venue2B_Web_D2`。在网页提交预约后，使用 [booking.sql](../../tools/D2SqlCheck/booking.sql) 按预约号、时段号、场地和起止时间定位记录，展开名单并用 `userId` 关联 `AspNetUsers`。该脚本只读，文件中的条件对应当天样本。复查其他样本时，需一并调整库名、库名校验、编号、场地和时间。

| 项目 | 核对结果 |
|---|---|
| 预约 #1，时段 #15 | 体育馆1号场，2026-12-31 08:00 至 09:00，待审核 |
| 时段容量、已占、剩余 | 3、3、0 |
| 本单名单 | 有效 JSON 数组，3 个不同用户，1 名发起人 |
| 身份对应 | user1 与 RequesterId 一致，user2、user3 均为参与者，三人的显示名与注册信息相符 |

[网页提交结果](../personal/202421054009/images/d2/submitted.png) · [SSMS 逐人核对结果](../personal/202421054009/images/d2/booking.png)

本单有 3 人，恰好占满该时段。`OccupiedCount` 统计整个时段的占位数，多笔预约共享时段时，需要汇总有效预约再核对。本次未测试并发抢位。
