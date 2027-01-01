# G1 微课录制材料包

> 卢柳妍 · 202421054032 · G1 Git 分支策略与冲突解决  
> 目标：6:40 视频（课程要求 6—8 分钟；AI 对照 ≥1.5 分钟）。
>
> 当前 `slides.pptx` / `slides.pdf` 为**薄荷绿 + 浅蓝**版：参考了桌面《职业规划(1).pdf》的纸张质感、衬线大标题、留白和圆角卡片布局，没有复用其中的图片或文字。旧深色版备份为 `slides-dark-original.pptx` / `.pdf`。

## 文件

| 文件 | 用途 |
|------|------|
| [script.md](script.md) | 6:40 时间轴、画面与口播锚点；**不要逐字念** |
| [full-script.md](full-script.md) | 6:40 逐字参考稿/时长校准：口播约 1,150 字 + 终端/AI 画面约 2 分钟 |
| [slides.pptx](slides.pptx) | 8 页演示文稿，可直接放映；第 6 页要放真实 AI 原始输出截图/录屏 |
| [slides.pdf](slides.pdf) | 同一套幻灯片的 PDF 版，便于预览/打印 |
| [recording-checklist.md](recording-checklist.md) | 录制前检查清单 |
| [ai-prompt.txt](ai-prompt.txt) | 正式 AI 对照的 Prompt 和采集要求 |
| [demo/setup-git-lab.ps1](demo/setup-git-lab.ps1) | 创建本地 Alice/Bob 临时仓库 |
| [demo/commands.md](demo/commands.md) | 录制时按顺序敲的命令 |
| [demo/README.md](demo/README.md) | 演示仓库说明 |
| [quick-reference-card.png](quick-reference-card.png) / [.pdf](quick-reference-card.pdf) | 一页 A4 速查卡，含 AI 错误红框 |

## 先做这三件事

1. 用 [ai-prompt.txt](ai-prompt.txt) 在全新 AI 对话里真实提问，保存 **Prompt + 原始回答** 截图/录屏。不要修改 AI 输出；找不到 AI 错误就如实记录，不要伪造。
2. 运行 `demo/setup-git-lab.ps1`，彩排 `force` 和 `safe` 两个场景。
3. 排练两遍：目标 6:40，AI 段 1:40；超过 6:50 就删重复解释。

## 6:40 结构

| 时间 | 内容 |
|------|------|
| 0:00—0:50 | 问题引入：push 被拒，AI 让你加 `-f`；小组仓库的真实背景 |
| 0:50—4:00 | 原理：Alice/Bob 场景、force push 覆盖、fetch+merge 解决冲突、共享分支边界 |
| 4:00—5:40 | AI 对照：真实 Prompt + 原始回答，指出 AI 错在哪（≥1.5 分钟） |
| 5:40—6:40 | 结论：速查卡 + 三句口诀 + 适用边界 |

## 录完以后

- 把视频链接补到 `metadata.yaml` 的 `video_url`。
- D5 24:00 前提交四件套：视频、速查卡、摘要/关键词、AI 对照实验报告。
- 不要用 AI 配音冒充本人；AI 原始输出不能美化。
- D6 全天禁做微课。
