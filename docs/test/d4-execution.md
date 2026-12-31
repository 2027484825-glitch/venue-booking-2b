# D4 非录制任务验收记录

> 日期：2026-12-31<br>
> 执行人：叶娴雅<br>
> 范围：R4 禁约提示、R5 调换应用层回归、构建与分层检查。个人微课录制不包含在本记录中。

## 1. 本次补齐内容

### 1.1 禁约状态提示

- `ReservationsController.Create` 在进入预约表单前读取当前用户的禁约状态。
- 禁约期内直接回到“我的预约”，显示禁约截止时间，不进入预约表单。
- “我的预约”页将“预约场地”入口替换为“禁约中”状态；服务层的禁约校验仍然保留，前端不作为唯一安全边界。

### 1.2 R5 调换回归测试

新增 `tests/SM.Application.Tests/SwapServiceTests.cs`，覆盖：

1. 目标发起人确认后，两条预约交换时段并进入“已生效”。
2. 非目标预约发起人不能确认调换，申请保持“待对方确认”。
3. 目标时段容量不足时拒绝调换，两条预约时段不发生部分交换。

## 2. 执行命令与结果

### 构建

```powershell
dotnet build VenueBooking.slnx --no-restore --verbosity minimal
```

结果：成功，0 warning / 0 error。

### 应用层测试

```powershell
$env:DOTNET_ROLL_FORWARD = "Major"
dotnet test tests/SM.Application.Tests/SM.Application.Tests.csproj --no-build --verbosity minimal
```

结果：`7/7` 通过。测试主机使用本机已安装的较新 .NET 运行时向上滚动运行；项目目标框架仍为 `net8.0`。

### 领域层测试

```powershell
$env:DOTNET_ROLL_FORWARD = "Major"
dotnet test tests/SM.Domain.Tests/SM.Domain.Tests.csproj --no-restore --verbosity minimal
```

结果：`11/11` 通过。

### 分层引用检查

```powershell
powershell -ExecutionPolicy Bypass -File tools/check-layers.ps1 -SolutionRoot .
```

结果：`PASS 15 / WARN 0 / FAIL 0`。

## 3. 尚未由本记录证明的内容

- SQL Server 实机迁移、真实数据库并发和局域网部署仍需在对应环境复核。
- 浏览器多账号完整调换流程尚未在本次命令行验证中执行；D3 的前台预约、取消和并发证据仍以 `docs/test/web-ui/d3/README.md` 为准。
- B1 微课必须由本人录制 6—8 分钟，并在录制后填写实际时长和视频地址；本次不代填、不虚构。
