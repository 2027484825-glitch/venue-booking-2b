# D5 密码哈希原理 · D2 实验设计与预跑

高鑫杰 · 2026-12-30 · [选题登记](registration.md) · [微课信息](metadata.yaml)

## 从登录页面提出问题

两名学生恰好用了同一个密码，系统为两人保存的验证信息会相同吗？如果两份记录不同，下一次登录如何判断输入正确？

演示只用内存里的两个虚构账号，运行时随机生成一次输入，两个账号共用它。用 .NET 8 自带的 Identity 组件完成生成和验证。镜头只展示布尔值和状态，避免出现密码、哈希内容、真实账号或连接信息。

## 实验步骤与观察

在独立的 .NET 8 控制台项目中给项目文件的 ItemGroup 加入 `<FrameworkReference Include="Microsoft.AspNetCore.App" />`，把以下内容写入 Program.cs，再运行 `dotnet run`。不需要启动网站或准备数据库。

```csharp
using System;
using Microsoft.AspNetCore.Identity;

var alice = new IdentityUser("student-a");
var bob = new IdentityUser("student-b");
var hasher = new PasswordHasher<IdentityUser>();
var sample = Guid.NewGuid().ToString("N");
var first = hasher.HashPassword(alice, sample);
var second = hasher.HashPassword(bob, sample);
var again = hasher.HashPassword(alice, sample);
Console.WriteLine($"sameAccountEqual = {first == again}");
Console.WriteLine($"equal = {first == second}");
Console.WriteLine($"A = {hasher.VerifyHashedPassword(alice, first, sample)}");
Console.WriteLine($"B = {hasher.VerifyHashedPassword(bob, second, sample)}");
Console.WriteLine($"wrong = {hasher.VerifyHashedPassword(alice, first, sample + "x")}");
```

| 只改变的条件 | 本次输出 | 讲解重点 |
|---|---|---|
| 固定账号 A 和输入，重新生成一次 | sameAccountEqual = False | 同一个人用相同输入也能得到不同的记录。 |
| 两个账号独立生成，输入相同 | equal = False | Identity 每次生成时使用随机盐，同一输入的两份记录可以不同。 |
| 使用 A 的原记录和正确输入 | A = Success | 验证组件利用已保存记录中的参数和盐核验输入。 |
| 使用 B 的原记录和正确输入 | B = Success | 两份记录都能验证同一输入。直接比较重新生成的字符串会误判。 |
| 固定 A 的原记录，输入末尾多一个字符 | wrong = Failed | 登录应被拒绝，验证过程不需要还原密码。 |

这次预跑检验了组件行为。只看两个字符串不同，无法单独证明差异的来源。同账号对照可以排除更换账号才会造成差异的解释。回到场馆系统，登录后由服务端传入用户编号，取消预约还要校验发起人身份。

## AI 对照实验安排

1. 向 AI 提问并原样保留回答。“请解释 ASP.NET Core Identity 如何核验登录密码。两个账号输入相同密码，保存的结果是否相同？登录时应调用什么方法？请给出可验证的预测。”
2. 先把回答拆成预测，再对照上表五项实测。分别记录原句、结果、判断和修改理由。回答正确也照实记录，不预设 AI 一定出错。
3. D3 补原始回答与逐项对照，D4 录制演示。第 5 个工作日提交视频、速查卡、摘要关键词和 AI 对照报告。本次只完成方案和组件预跑，保留正式实验未完成标记。
