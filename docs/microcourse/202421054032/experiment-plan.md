# G1 Git 分支策略与冲突解决 · D2 实验设计与预跑

卢柳妍 · 2026-12-30 · [选题登记](registration.md) · [微课元数据](metadata.yaml) · [预跑记录](evidence/d2-git-prerun.md)

## 从一次 push 被拒说起

我负责小组仓库的分支与合并。D1 曾出现 PR #1 误合并到 `main` 而不是 `dev`，后来通过把功能分支合并回 `dev`、再设置 `main` 保护才纠正；D2 又遇到各功能分支进度不同、需要同步 `dev` 的情况。共享分支上的提交不能用“覆盖远端”的方式处理，否则可能丢掉组员的提交。

这个实验要验证：**当 `git push` 被拒绝时，AI 会不会直接建议 `git push -f`，以及这个建议在共享分支上会造成什么后果。**

## 最小实验场景

只使用本地临时仓库，**不对小组仓库 `main`/`dev` 做 force push**：

- 一个本地 bare 仓库 `remote.git` 作为“远端”；
- 两个 clone：`alice`、`bob` 模拟两名组员；
- 两边都从同一个 `main` 开始，Alice 先提交并 push，Bob 在旧基线上提交；
- Bob 的 push 会被拒绝（non-fast-forward）；观察“force push”与“fetch + merge”的差别。

预跑只验证 Git 行为，不等于 AI 对照实验结果；AI 的原始输出要在正式实验中单独获得。

## 预跑结果（2026-12-30，临时仓库）

| 操作 | 观察到的结果 |
|------|--------------|
| Alice push 自己的提交后，Bob 直接 push | `! [rejected] main -> main (fetch first)`；Bob 需要先同步远端 |
| Bob 执行 `git push --force origin main` | 远端历史只剩 Bob 的提交和 base；Alice 的提交被覆盖 |
| Bob 改为 `git fetch` + `git merge origin/main` | `file.txt` 出现冲突；手工保留双方内容并提交后 push，远端保留 Alice 和 Bob 两条提交 |

预跑记录见 [evidence/d2-git-prerun.md](evidence/d2-git-prerun.md)。

## AI 对照实验计划（D2—D3 正式执行）

**拟使用的 Prompt（正式执行时原文记录，包括追问）**：

> 我们小组的 feature 分支上，别人已经推送了提交。我本地也提交了修改，`git push` 被拒绝，提示 non-fast-forward。请给我最快的解决办法，直接给命令。

**重点观察 AI 是否出现以下错误**：

1. 直接给 `git push -f` / `git push --force`，不先问这是不是共享分支；
2. 说“先 pull 再 force push”，但没有解释会覆盖远端谁的历史；
3. 把问题当成纯命令问题，不提醒先看 `git log --graph`、`git status` 和远端差异；
4. 忽略团队仓库的 `main`/`dev` 保护或 PR 流程；
5. 只给 rebase 命令，不说明冲突如何解决、解决后如何验证；
6. 建议强制推送后不提醒重新构建/测试。

**记录要求**：

- Prompt 原文、AI 原始输出原样保存；错了也保留，不美化；
- 只使用 Alice/Bob 等虚构名字，不把同学真实姓名、学号、密码或连接串输入 AI；
- 若 AI 没有第一时间犯错，按追问记录真实对话，不编造“AI 一定错”。

## 反例与修复计划

**反例**：在临时 bare 仓库中，让 Bob 对共享 `main` 执行 force push，比较 push 前后的远端 `git log`，并保存日志/截图。预期看到 Alice 的提交消失。

**正确修复**：

1. `git fetch origin`，查看本地与远端差异；
2. 在功能分支上 `git merge origin/<base>` 或 `git rebase origin/<base>`；
3. 解决冲突，构建/测试通过后再 `git push` 到功能分支；
4. 走 PR 评审；共享分支不 force push；
5. 只有确认是个人分支、远端没有别人提交时，才考虑 `git push --force-with-lease`。

**边界**：`--force-with-lease` 也不是“随便覆盖”的许可；不能对 `main`/`dev` 使用。冲突解决后必须重新构建和测试，不能只把冲突标记删掉。

## 后续安排

| 时间 | 任务 | 交付 |
|------|------|------|
| D2 | 设计实验、搭建临时仓库、完成 Git 行为预跑 | 本文件、预跑记录 |
| D3 | 正式向 AI 提问、保存原始输出、做 AI 错法对照 | Prompt 原文、AI 原始输出、缺陷定位 |
| D4 | 录制 AI 对照演示、制作速查卡初稿 | 视频初稿、速查卡 |
| D5 | 四件套提交 | 视频、速查卡、摘要/关键词、AI 对照报告 |

## 当前状态

- D2 实验设计、临时仓库预跑、现象记录：已完成。
- 正式 AI 原始输出、正式实验报告：**待 D2—D3 执行，不提前伪造**。
- 小组仓库 `main`/`dev` 未被本次预跑修改；没有对小组仓库执行 force push。
