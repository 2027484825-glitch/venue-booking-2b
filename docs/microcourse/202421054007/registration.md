# B1 中间件管道顺序

叶娴雅（202421054007），第八组，卡 2-B 体育场馆预约，前端与交互。专题由班级分配，属于 B 域 ASP.NET Core 核心，非自拟题。使用工具：Codex。

## 从“我的预约”讲起

学生已经登录，为什么点开“我的预约”仍可能跳回登录页？以同一个浏览器携带同一份 Cookie 为例，分别观察认证中间件识别身份、授权中间件判断访问权限、端点生成预约列表这三个步骤。讲解重点是：执行到授权检查时，请求里是否已经有正确的用户身份？

## 阶段交付

- D1：[索引元数据](metadata.yaml)。专题按班级分配为 B1，分工表中的 E4 是建议题。
- D2：[实验素材与对照设计](experiment-plan.md)。
- D3：[运行入口](README.md)、[原始代码](original/Program.cs.txt)、[实验报告](实验报告.md)、[速查卡](output/pdf/B1-速查卡.pdf)。两版分别复测 24 项。
- D4 至 D5：已完成[微课视频](https://raw.githubusercontent.com/2027484825-glitch/venue-booking-2b/ed03cadf1137be5c6e516b2352ea738a8c8da66a/docs/microcourse/202421054007/output/video/B1-202421054007.mp4)，时长 7 分 57 秒。附[课件](output/ppt/B1-中间件管道顺序.pptx)和[录制提纲](课堂讲解提纲.md)。班级索引以学委登记为准。
