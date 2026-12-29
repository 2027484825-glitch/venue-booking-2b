# 分层引用检查报告（自动）

> 执行：`powershell -ExecutionPolicy Bypass -File tools/check-layers.ps1 -SolutionRoot .`
> 被测：`VenueBooking.slnx`（SM.Domain / SM.Application / SM.Infrastructure / SM.Web）
> 结果：**PASS 15 / WARN 0 / FAIL 0**

| 编号 | 检查项 | 结果 | 说明 |
|------|--------|------|------|
| L1 | Domain ProjectReference | PASS | 无 |
| L2 | Domain PackageReference/FrameworkReference | PASS | 无 |
| L3 | Domain 源码中的 EF/ASP.NET Core using | PASS | 未发现 |
| L4 | Application ProjectReference | PASS | 仅 SM.Domain |
| L5 | Application EF Core 包引用 | PASS | 无 |
| L6 | Application 源码中的 EF Core using | PASS | 未发现 |
| L7 | Application 是否直接引用 ASP.NET Core | PASS | 未发现 |
| L8 | Infrastructure ProjectReference | PASS | SM.Domain |
| L9 | Infrastructure EF Core 包引用 | PASS | SqlServer / Design / InMemory |
| L10 | Infrastructure Identity EF 包引用 | PASS | 有 |
| L11 | Infrastructure ASP.NET Core FrameworkReference | PASS | 有 |
| L12 | Web ProjectReference | PASS | Application + Infrastructure |
| L13 | Web EF Core 包引用 | PASS | 无 |
| L14 | Web 源码中的 EF Core using | PASS | 未发现 |
| L15 | Web 是否直接引用 Domain | PASS | 无直接引用 |

> 说明：Web 通过 Infrastructure 的 `InitializeDatabaseAsync` 扩展完成迁移/种子，Web 源码不直接引用 EF Core。`Database:UseInMemory=true` 仅用于本机快速预览，正式运行使用 SQL Server。
