param(
    [string]$Root = (Join-Path $env:TEMP 'G1-git-lab')
)

$ErrorActionPreference = 'Stop'

# Never touch the real group repository. This script only builds throwaway local repos.
if (Test-Path -LiteralPath $Root) {
    Remove-Item -LiteralPath $Root -Recurse -Force
}
New-Item -ItemType Directory -Path $Root -Force | Out-Null

function Initialize-Lab {
    param([string]$Name)

    $lab = Join-Path $Root $Name
    New-Item -ItemType Directory -Path $lab -Force | Out-Null
    $remote = Join-Path $lab 'remote.git'
    $alice = Join-Path $lab 'alice'
    $bob = Join-Path $lab 'bob'

    git init --bare $remote | Out-Null
    git --git-dir=$remote symbolic-ref HEAD refs/heads/main

    git clone --quiet $remote $alice | Out-Null
    git -C $alice config user.name 'Alice'
    git -C $alice config user.email 'alice@example.invalid'
    Set-Content -LiteralPath (Join-Path $alice 'file.txt') -Value 'base' -Encoding ASCII
    git -C $alice add file.txt
    git -C $alice commit -m 'A: base' | Out-Null
    git -C $alice push --quiet -u origin main | Out-Null

    # Bob clones before Alice's next push, so his later push is non-fast-forward.
    git clone --quiet $remote $bob | Out-Null
    git -C $bob config user.name 'Bob'
    git -C $bob config user.email 'bob@example.invalid'

    Set-Content -LiteralPath (Join-Path $alice 'file.txt') -Value 'base + Alice' -Encoding ASCII
    git -C $alice add file.txt
    git -C $alice commit -m 'A: Alice change' | Out-Null
    git -C $alice push --quiet origin main | Out-Null

    Set-Content -LiteralPath (Join-Path $bob 'file.txt') -Value 'base + Bob' -Encoding ASCII
    git -C $bob add file.txt
    git -C $bob commit -m 'B: Bob change' | Out-Null

    Write-Host "Prepared: $lab"
}

Initialize-Lab -Name 'force'
Initialize-Lab -Name 'safe'

Write-Host ''
Write-Host 'Now use commands.md:'
Write-Host "  force: $Root\force\bob"
Write-Host "  safe:  $Root\safe\bob"
Write-Host 'Do NOT run these commands in the real group repository.'
