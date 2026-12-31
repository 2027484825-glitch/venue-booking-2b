# B1 中间件管道顺序：同一名学生为什么看到两种结果？

体育馆预约场景 · ASP.NET Core 8 · 单一 Cookie 方案 · 本机教学实验

**摘要：** 先认证再授权。只测公开接口，两个 200 可能掩盖顺序错误。

**关键词：** 中间件管道、身份认证、授权、Cookie、短路

**[观看或下载微课视频（7 分 57 秒）](https://raw.githubusercontent.com/2027484825-glitch/venue-booking-2b/ed03cadf1137be5c6e516b2352ea738a8c8da66a/docs/microcourse/202421054007/output/video/B1-202421054007.mp4)** · [仓库内视频](output/video/B1-202421054007.mp4)

[9 页微课课件](output/ppt/B1-中间件管道顺序.pptx) · [七分钟讲解提纲](课堂讲解提纲.md) · [A4 单页速查卡](output/pdf/B1-速查卡.pdf) · [AI 对照实验报告](实验报告.md) · [班级索引资料](metadata.yaml)

## 第一次看，按三个问题走

1. [请求之旅](evidence/journey.png)：浏览器和预约程序之间有哪些关卡？依次点五站，看看中间三关各自做了什么。页面的“听讲解”使用本机中文语音，供自学使用。
2. [顺序实验](evidence/series.png)：先点“逐步推演”，再模拟学生登录，点两次“下一步”。B 在哪一关停下了？点“连续验证 A → B → A”，看最后一次 A 是否还能读到预约。
3. [AI 对照](evidence/ai-case.png)：被要求登录后，能否完成登录并自动回到球场？切换“登录入口”和“登录回跳”，比较初版与修复版的代码和实测记录。

第一章是已登录学生的示例，不会给浏览器登录。第二章向本机服务发送真实请求；逐步推演按源码和响应分步展示，连续验证才会依次发出三次业务请求。第三章展示已保存的实验记录，不会切换正在运行的服务版本。

## 录制时并排演示登录缺陷

双击 [Replay.cmd](Replay.cmd)，待控制台显示监听地址后打开[初版缺陷复现页](http://127.0.0.1:5291/)。另用 Run.cmd 启动 5281 的修复版。需要 .NET 8 SDK。复现窗口按 Ctrl+C 停止。

复现页是为录屏新增的测试工具。构建时从 original/Program.cs.txt 生成临时副本，只改端口和 Cookie 名，登录代码保持原样。首页复用课件封面，缺少课件时使用纯色背景。原始输出仍见 [Program.cs 第 42、48 行](original/Program.cs.txt)。

1. “查看原始登录页”显示初版 GET /login 的真实响应，只有“请先登录”。
2. 返回复现页，点击“直接提交登录”。测试工具用 fetch 读取带 ReturnUrl 的首个响应，现场核对 204 和 Location。判断依据是状态码，不能仅凭测试工具停留在原页判断是否跳转。
3. “手动查预约”返回 200，证明身份已建立。“重置”可清除本次模拟登录。
4. 点“对比修复版”，在 5281 页提交表单，观察浏览器回到预约页。要核对中间的 302，请看[修复版日志](evidence/d3-fixed.log)。

## 三分钟复测

1. 双击 `Run.cmd`。看到 `PASS: 24` 后，保留窗口，打开 [本机实验台](http://127.0.0.1:5281/)。控制台测试和浏览器是两个会话，浏览器第一次打开通常是访客。
2. 进入“02 顺序实验”，模拟学生登录。先选“公开接口”，比较 B 的授权前身份与端点身份。再选“我的预约”，看 B 为什么走不到认证。最后选“管理后台”，比较 403 与 401。
3. 切回“我的预约”，退出登录，点页脚的“标准顺序”，在新标签页点“模拟学生登录”，检查是否回到羽毛球场预约。回到启动窗口按 Enter 停止服务。再双击 `Original.cmd`，直接访问 [原版受保护地址](http://127.0.0.1:5281/my-bookings)，看“请先登录”之后能否继续。

`Original.cmd` 和 `Run.cmd` 都在 5281，一次只开一个。原版的 PASS 是“成功复现原版现象”，不是缺陷不存在。原始 C# 与项目文件按字节存放在 `original/`，复测时复制到 `original/obj/replay`，展示用的 `index.html` 由两版共用。测试直接访问 HTTP 端点，不依赖页面。默认使用本机 `%LOCALAPPDATA%\B1Lab\dotnet8`，其他电脑需要安装 .NET 8 SDK。也可以用 VS2022 打开 `demo/B1.csproj`，或在本目录执行 `dotnet run --project demo`（需已配置 .NET 8）。

## 怎么读证据

- [原始 Program.cs](original/Program.cs.txt) 与 [修复版](demo/Program.cs)：翻到第 25 至 38 行看两条管道，之后看 `GET /login` 与 `POST /login`。
- [原版记录](evidence/original.log) 和 [修复记录](evidence/fixed.log)：搜索 `Login form`、`POST /login?`。`before` 是授权前身份，`endpoint=bookings` 意味着确实执行了预约处理方法。`XHR` 指本实验显式设置了特定请求头。
- [扩展测试原版](evidence/order-original.log)与[扩展测试修复版](evidence/order-fixed.log)在首轮 15 项之外，新增访客和学生各两条 `/session` 请求。`endpoint=-` 仅表示没有预约端点标记；公开接口是否执行看 `Session endpoint identity`。
- [测试脚本](check.ps1) 禁用自动跳转，同一轮请求共用一个 Cookie 容器。它只检查 Cookie 是否存在，不输出内容。截图：[访客](evidence/guest.png) · [学生预约](evidence/series.png) · [管理后台](evidence/new-admin.png) · [公开接口](evidence/public.png) · [窄屏](evidence/mobile.png)。

## 资料来源与提交位置

代码、测试和修复由 Codex 辅助完成。[对话记录](original/对话记录.md)收录提问和实验过程节选。原始输出、两版运行日志和浏览器截图分别存放在 `original`、`evidence` 中。

D3（12 月 30 日）两版各执行 24 项检查：[原版日志](evidence/d3-original.log) · [修复版日志](evidence/d3-fixed.log)。复测脚本增加带请求头的 A → B → A、反向管理后台以及退出后访问。日志首行的本机编译路径已在归档时剔除，响应与断言保持原样。用 Node.js、Playwright 和 Edge 在修复版运行时执行 `node browser.cjs`，可重拍页面并检查 320 至 1366 像素的五档宽度。

仓库目录：`docs/microcourse/202421054007/`。视频、课件和速查卡分别存放在 output 目录的 video、ppt 和 pdf 子目录。

此处只有模拟身份。查询参数切换顺序、身份探针、无需密码的登录只供本机教学，不能直接放入小组正式网站。
