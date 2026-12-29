param(
    [string]$SolutionRoot = (Get-Location).Path,
    [string]$ReportPath = ""
)

$ErrorActionPreference = "Stop"

$root = (Resolve-Path -LiteralPath $SolutionRoot).Path
$results = New-Object System.Collections.Generic.List[object]

function Add-Result {
    param(
        [string]$Id,
        [string]$Item,
        [string]$Status,
        [string]$Detail
    )
    [void]$results.Add([pscustomobject]@{
            Id     = $Id
            Item   = $Item
            Status = $Status
            Detail = $Detail
        })
}

function Find-Project {
    param([string]$Name)
    $found = @(Get-ChildItem -LiteralPath $root -Recurse -Filter "$Name.csproj" -File -ErrorAction SilentlyContinue)
    if ($found.Count -eq 0) { return $null }
    return $found[0]
}

function Read-ProjectXml {
    param([string]$Path)
    return [xml](Get-Content -LiteralPath $Path -Raw -Encoding UTF8)
}

function Get-Includes {
    param(
        [xml]$Xml,
        [string]$ElementName
    )
    $nodes = @($Xml.SelectNodes("//*[local-name()='$ElementName']"))
    $values = @()
    foreach ($node in $nodes) {
        if ($null -ne $node.Include -and $node.Include.Trim().Length -gt 0) {
            $values += $node.Include.Trim()
        }
    }
    return $values
}

function Get-ProjectRefNames {
    param([string]$Path)
    $xml = Read-ProjectXml -Path $Path
    $includes = Get-Includes -Xml $xml -ElementName "ProjectReference"
    return @($includes | ForEach-Object { [System.IO.Path]::GetFileNameWithoutExtension($_) })
}

function Get-PackageRefs {
    param([string]$Path)
    $xml = Read-ProjectXml -Path $Path
    return @(Get-Includes -Xml $xml -ElementName "PackageReference")
}

function Get-FrameworkRefs {
    param([string]$Path)
    $xml = Read-ProjectXml -Path $Path
    return @(Get-Includes -Xml $xml -ElementName "FrameworkReference")
}

function Find-Using {
    param(
        [string]$ProjectDir,
        [string]$Pattern
    )
    $files = @(Get-ChildItem -LiteralPath $ProjectDir -Recurse -Filter *.cs -File -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
    if ($files.Count -eq 0) { return @() }
    $matches = @($files | Select-String -Pattern $Pattern -ErrorAction SilentlyContinue)
    return $matches
}

function Format-Matches {
    param([object[]]$Matches)
    if ($null -eq $Matches -or $Matches.Count -eq 0) { return "未发现" }
    $lines = @($Matches | Select-Object -First 3 | ForEach-Object {
            $relative = $_.Path
            if ($relative.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) {
                $relative = $relative.Substring($root.Length).TrimStart('\', '/')
            }
            "$relative`:$($_.LineNumber)"
        })
    $text = ($lines -join "; ")
    if ($Matches.Count -gt 3) { $text += "（共 $($Matches.Count) 处）" }
    return $text
}

# --- 定位项目 ---
$domain = Find-Project "SM.Domain"
$application = Find-Project "SM.Application"
$infrastructure = Find-Project "SM.Infrastructure"
$web = Find-Project "SM.Web"

foreach ($pair in @(
        @("SM.Domain", $domain),
        @("SM.Application", $application),
        @("SM.Infrastructure", $infrastructure),
        @("SM.Web", $web)
    )) {
    if ($null -eq $pair[1]) {
        Add-Result -Id "FIND" -Item "定位 $($pair[0]).csproj" -Status "FAIL" -Detail "未在 $root 下找到该工程"
    }
}

# --- Domain ---
if ($null -ne $domain) {
    $refs = @(Get-ProjectRefNames -Path $domain.FullName)
    Add-Result -Id "L1" -Item "SM.Domain 的 ProjectReference" `
        -Status $(if ($refs.Count -eq 0) { "PASS" } else { "FAIL" }) `
        -Detail $(if ($refs.Count -eq 0) { "无" } else { "发现: $($refs -join ', ')" })

    $packages = @(Get-PackageRefs -Path $domain.FullName)
    $frameworks = @(Get-FrameworkRefs -Path $domain.FullName)
    $all = @($packages + $frameworks)
    Add-Result -Id "L2" -Item "SM.Domain 的 PackageReference/FrameworkReference" `
        -Status $(if ($all.Count -eq 0) { "PASS" } else { "FAIL" }) `
        -Detail $(if ($all.Count -eq 0) { "无" } else { "发现: $($all -join ', ')" })

    $usingMatches = Find-Using -ProjectDir $domain.DirectoryName -Pattern 'Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore'
    Add-Result -Id "L3" -Item "SM.Domain 源码中的 EF/ASP.NET Core using" `
        -Status $(if ($usingMatches.Count -eq 0) { "PASS" } else { "FAIL" }) `
        -Detail (Format-Matches -Matches $usingMatches)
}

# --- Application ---
if ($null -ne $application) {
    $refs = @(Get-ProjectRefNames -Path $application.FullName)
    $onlyDomain = ($refs.Count -eq 1 -and $refs[0] -eq "SM.Domain")
    Add-Result -Id "L4" -Item "SM.Application 的 ProjectReference" `
        -Status $(if ($onlyDomain) { "PASS" } else { "FAIL" }) `
        -Detail $(if ($onlyDomain) { "仅 SM.Domain" } else { "实际: $(if ($refs.Count -eq 0) { '无' } else { $refs -join ', ' })" })

    $packages = @(Get-PackageRefs -Path $application.FullName)
    $efPackages = @($packages | Where-Object { $_ -match '^Microsoft\.EntityFrameworkCore' })
    Add-Result -Id "L5" -Item "SM.Application 的 EF Core 包引用" `
        -Status $(if ($efPackages.Count -eq 0) { "PASS" } else { "FAIL" }) `
        -Detail $(if ($efPackages.Count -eq 0) { "无" } else { "发现: $($efPackages -join ', ')" })

    $usingMatches = Find-Using -ProjectDir $application.DirectoryName -Pattern 'Microsoft\.EntityFrameworkCore'
    Add-Result -Id "L6" -Item "SM.Application 源码中的 EF Core using" `
        -Status $(if ($usingMatches.Count -eq 0) { "PASS" } else { "FAIL" }) `
        -Detail (Format-Matches -Matches $usingMatches)

    $aspMatches = Find-Using -ProjectDir $application.DirectoryName -Pattern 'Microsoft\.AspNetCore'
    Add-Result -Id "L7" -Item "SM.Application 是否直接引用 ASP.NET Core" `
        -Status $(if ($aspMatches.Count -eq 0) { "PASS" } else { "WARN" }) `
        -Detail (Format-Matches -Matches $aspMatches)
}

# --- Infrastructure ---
if ($null -ne $infrastructure) {
    $refs = @(Get-ProjectRefNames -Path $infrastructure.FullName)
    $hasDomain = $refs -contains "SM.Domain"
    $bad = @($refs | Where-Object { $_ -in @("SM.Application", "SM.Web") })
    Add-Result -Id "L8" -Item "SM.Infrastructure 的 ProjectReference" `
        -Status $(if ($hasDomain -and $bad.Count -eq 0) { "PASS" } else { "FAIL" }) `
        -Detail "实际: $(if ($refs.Count -eq 0) { '无' } else { $refs -join ', ' })"

    $packages = @(Get-PackageRefs -Path $infrastructure.FullName)
    $efPackages = @($packages | Where-Object { $_ -match '^Microsoft\.EntityFrameworkCore' })
    Add-Result -Id "L9" -Item "SM.Infrastructure 的 EF Core 包引用" `
        -Status $(if ($efPackages.Count -gt 0) { "PASS" } else { "FAIL" }) `
        -Detail $(if ($efPackages.Count -gt 0) { $efPackages -join ', ' } else { "未发现 EF Core 包" })

    $identityPackage = @($packages | Where-Object { $_ -eq "Microsoft.AspNetCore.Identity.EntityFrameworkCore" })
    Add-Result -Id "L10" -Item "SM.Infrastructure 的 Identity EF 包引用" `
        -Status $(if ($identityPackage.Count -gt 0) { "PASS" } else { "FAIL" }) `
        -Detail $(if ($identityPackage.Count -gt 0) { "有" } else { "未发现 Microsoft.AspNetCore.Identity.EntityFrameworkCore" })

    $frameworks = @(Get-FrameworkRefs -Path $infrastructure.FullName)
    $hasAspNet = $frameworks -contains "Microsoft.AspNetCore.App"
    Add-Result -Id "L11" -Item "SM.Infrastructure 的 ASP.NET Core FrameworkReference" `
        -Status $(if ($hasAspNet) { "PASS" } else { "WARN" }) `
        -Detail $(if ($hasAspNet) { "有 Microsoft.AspNetCore.App" } else { "未发现；若使用 Identity 扩展/Cookie 配置，需要添加" })
}

# --- Web ---
if ($null -ne $web) {
    $refs = @(Get-ProjectRefNames -Path $web.FullName)
    $hasApp = $refs -contains "SM.Application"
    $hasInfra = $refs -contains "SM.Infrastructure"
    Add-Result -Id "L12" -Item "SM.Web 的 ProjectReference" `
        -Status $(if ($hasApp -and $hasInfra) { "PASS" } else { "FAIL" }) `
        -Detail "实际: $(if ($refs.Count -eq 0) { '无' } else { $refs -join ', ' })"

    $packages = @(Get-PackageRefs -Path $web.FullName)
    $efPackages = @($packages | Where-Object { $_ -match '^Microsoft\.EntityFrameworkCore' })
    Add-Result -Id "L13" -Item "SM.Web 的 EF Core 包引用" `
        -Status $(if ($efPackages.Count -eq 0) { "PASS" } else { "FAIL" }) `
        -Detail $(if ($efPackages.Count -eq 0) { "无" } else { "发现: $($efPackages -join ', ')" })

    $usingMatches = Find-Using -ProjectDir $web.DirectoryName -Pattern 'Microsoft\.EntityFrameworkCore'
    Add-Result -Id "L14" -Item "SM.Web 源码中的 EF Core using" `
        -Status $(if ($usingMatches.Count -eq 0) { "PASS" } else { "FAIL" }) `
        -Detail (Format-Matches -Matches $usingMatches)

    $hasDomain = $refs -contains "SM.Domain"
    Add-Result -Id "L15" -Item "SM.Web 是否直接引用 SM.Domain" `
        -Status $(if ($hasDomain) { "WARN" } else { "PASS" }) `
        -Detail $(if ($hasDomain) { "有直接引用；建议通过 SM.Application 传递，非必须" } else { "无直接引用" })
}

# --- 输出 ---
Write-Host ""
Write-Host "分层引用检查 — $root" -ForegroundColor Cyan
Write-Host ("-" * 80)
foreach ($r in $results) {
    $color = switch ($r.Status) {
        "PASS" { "Green" }
        "WARN" { "Yellow" }
        "FAIL" { "Red" }
        default { "White" }
    }
    Write-Host ("[{0}] {1} — {2}" -f $r.Status, $r.Id, $r.Item) -ForegroundColor $color
    Write-Host ("       {0}" -f $r.Detail)
}

$pass = @($results | Where-Object { $_.Status -eq "PASS" }).Count
$warn = @($results | Where-Object { $_.Status -eq "WARN" }).Count
$fail = @($results | Where-Object { $_.Status -eq "FAIL" }).Count
Write-Host ("-" * 80)
Write-Host ("汇总：PASS {0} / WARN {1} / FAIL {2}" -f $pass, $warn, $fail)

if ($ReportPath -and $ReportPath.Trim().Length -gt 0) {
    $lines = New-Object System.Collections.Generic.List[string]
    [void]$lines.Add("# 分层引用检查自动报告")
    [void]$lines.Add("")
    [void]$lines.Add("- 仓库根目录：$root")
    [void]$lines.Add("- 生成时间：$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')")
    [void]$lines.Add("- 汇总：PASS $pass / WARN $warn / FAIL $fail")
    [void]$lines.Add("")
    [void]$lines.Add("| 编号 | 检查项 | 状态 | 说明 |")
    [void]$lines.Add("|------|--------|------|------|")
    foreach ($r in $results) {
        $detail = $r.Detail.Replace("|", "\|")
        $item = $r.Item.Replace("|", "\|")
        [void]$lines.Add("| $($r.Id) | $item | $($r.Status) | $detail |")
    }
    [void]$lines.Add("")
    [void]$lines.Add("> 说明：本报告只检查项目引用/源码 using；Participant 表、迁移、运行时权限仍需单独验证。")
    $fullReport = [System.IO.Path]::GetFullPath($ReportPath, $root)
    Set-Content -LiteralPath $fullReport -Value ($lines -join "`n") -Encoding UTF8
    Write-Host ("报告已写入：{0}" -f $fullReport)
}

if ($fail -gt 0) { exit 1 } else { exit 0 }
