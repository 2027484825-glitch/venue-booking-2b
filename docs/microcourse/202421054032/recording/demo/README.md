# 微课演示仓库说明

## 用途

录制 G1《Git 分支策略与冲突解决》时，用本地两个 Alice/Bob 小仓库演示：

1. Bob 的 push 被拒绝（non-fast-forward）；
2. Bob 用 `push --force` 覆盖 Alice 的提交；
3. safe 场景用 `fetch + merge` 解决冲突，双方提交都保留。

全程只操作本地临时仓库；**不要对小组仓库 `main`/`dev` 做 force push**。

## 运行

```powershell
powershell -ExecutionPolicy Bypass -File .\setup-git-lab.ps1
```

脚本会在 `%TEMP%\G1-git-lab` 创建 `force`、`safe` 两个目录。  
然后按 [commands.md](commands.md) 录制。

> 如果 PowerShell 提示 `warning: You appear to have cloned an empty repository`，这是 Alice 第一次 clone 空远端时的正常提示，可以忽略；不要把它录进最终视频。

## 录制前检查

- 先运行 setup 脚本，确认 `force\bob` 的 push 会报 `[rejected] ... (fetch first)`。
- 确认 `safe\bob` 的 merge 会出现 `file.txt` 冲突。
- 录完后如想重置，再运行一次 setup 脚本即可。

## 与正式 AI 实验的关系

这里的 `push -f` 是**真实 Git 行为的反例**；它不是 AI 的原始输出。  
正式 AI 对照必须在 D2—D3 另外向 AI 提问，原样保存回答，不能拿本预跑冒充 AI 输出。
