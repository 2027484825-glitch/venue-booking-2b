# 录制时用的 Git 命令

## 先准备演示仓库（录制前运行）

```powershell
powershell -ExecutionPolicy Bypass -File .\setup-git-lab.ps1
```

默认会在 `%TEMP%\G1-git-lab` 下创建两个互不影响的小仓库：`force` 和 `safe`。  
**不要把下面的命令用在小组成员的真实仓库上。**

## 场景一：force push 覆盖 Alice 的提交

打开 `force\bob` 目录：

```powershell
cd $env:TEMP\G1-git-lab\force\bob
git push origin main
```

应先看到：

```text
! [rejected]        main -> main (fetch first)
```

先给观众看远端当前历史：

```powershell
git --git-dir=..\remote.git log --oneline main
```

然后才是“危险动作”演示：

```powershell
git push --force origin main
git --git-dir=..\remote.git log --oneline main
```

此时 Alice 的 `A: Alice change` 消失，只剩 Bob 的 `B: Bob change` 和 base。  
讲述重点：force push 不是让 push 成功，而是把远端历史改成你的版本。

## 场景二：fetch + merge 解决冲突

打开另一个终端，进入 `safe\bob`：

```powershell
cd $env:TEMP\G1-git-lab\safe\bob
git push origin main
git fetch origin
git merge origin/main
```

应出现 `CONFLICT (content): Merge conflict in file.txt`。打开 `file.txt`，能看到：

```text
<<<<<<< HEAD
base + Bob
=======
base + Alice
>>>>>>> origin/main
```

把它改成：

```text
base + Alice + Bob
```

删掉三个冲突标记，然后：

```powershell
git add file.txt
git commit -m "B: merge conflict resolved"
git push origin main
git --git-dir=..\remote.git log --oneline main
```

最终应同时有 `A: Alice change`、`B: Bob change` 和 `B: merge conflict resolved`。  
讲述重点：冲突要解决内容、再测试、再提交；不能只删标记，也不能用 force push 绕过。

## 拍完后

关闭终端即可；这些临时仓库不在小组仓库里，不会影响 `dev`/`main`。
