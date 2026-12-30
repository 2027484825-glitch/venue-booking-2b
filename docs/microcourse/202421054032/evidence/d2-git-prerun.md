# G1 D2 预跑记录：push 被拒与 force push

日期：2026-12-30  
环境：Windows + Git（本地临时 bare 仓库，`C:\Users\Lenovo\Documents\deepseek-harness\default-workspace\tmp-git-lab`）  
说明：这是 Git 行为预跑，不是 AI 的原始输出；正式 AI 对照在 D2—D3 执行。全程没有对小组仓库 `main`/`dev` 执行 force push。

## 场景 1：force push 覆盖共享分支

```text
remote.git（bare） ← alice、bob 两个 clone
alice 先 push "A: Alice change"
bob 在旧基线上 commit "B: Bob change"
```

Bob 第一次 push：

```text
! [rejected]        main -> main (fetch first)
error: failed to push some refs
hint: Updates were rejected because the remote contains work that you do not have locally.
```

Bob 执行 `git push --force origin main` 后，远端日志：

```text
a5c791e B: Bob change
7335795 A: base
```

force push 前远端日志：

```text
6d08cd3 A: Alice change
7335795 A: base
```

结论：`6d08cd3 A: Alice change` 被覆盖，远端只剩 Bob 的提交和 base。

## 场景 2：安全同步（fetch + merge）

重新用第二个临时 bare 仓库重复到 Bob 首次 push 被拒，然后：

```text
bob> git fetch origin
bob> git merge origin/main
CONFLICT (content): Merge conflict in file.txt
bob> 手工保留双方内容，提交 "B: merge conflict resolved"
bob> git push origin main
```

最终远端日志：

```text
0525a08 B: merge conflict resolved
42a3729 B: Bob change
d23cec9 A: Alice change
5252069 A: base
```

结论：冲突解决后，Alice 和 Bob 的提交都保留；共享分支应使用 fetch/merge/rebase + PR，不应该用 force push 覆盖。

## 预跑边界

- 预跑仓库是临时本地仓库，结束后删除；没有改动小组仓库历史。
- 预跑没有调用外部 AI、没有记录“AI 原始输出”。
- 正式 AI 对照的 Prompt、原始回答、截图/录屏将在 D2—D3 原样保存。
