param([switch]$Original)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:Logging__LogLevel__Default = 'Warning'
$dotnet = Join-Path $env:LOCALAPPDATA 'B1Lab\dotnet8\dotnet.exe'
if (!(Test-Path -LiteralPath $dotnet)) { $dotnet = (Get-Command dotnet).Source }
if (!((& $dotnet --list-runtimes) -match '^Microsoft.AspNetCore.App 8\.')) { throw 'Please install the .NET 8 SDK x64.' }
$dir = Join-Path $PSScriptRoot 'demo'
if ($Original) {
    $dir = Join-Path $PSScriptRoot 'original\obj\replay'
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    foreach ($file in 'B1.csproj','Program.cs') {
        Copy-Item -LiteralPath "$PSScriptRoot\original\$file.txt" -Destination "$dir\$file"
    }
    Copy-Item -LiteralPath "$PSScriptRoot\demo\index.html" -Destination "$dir\index.html"
}
& $dotnet build "$dir\B1.csproj" --nologo -p:NuGetAudit=false
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$url = 'http://127.0.0.1:5281'
if ([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port -contains 5281) {
    throw 'Port 5281 is busy. Stop the other lab window with ENTER first.'
}
$proc = Start-Process -FilePath $dotnet -ArgumentList 'B1.dll' -WorkingDirectory "$dir\bin\Debug\net8.0" -WindowStyle Hidden -PassThru
try {
    $ready = $false
    for ($i = 0; $i -lt 60; $i++) {
        if ($proc.HasExited) { throw 'Server stopped. Check whether port 5281 is in use.' }
        try { $ready = (Invoke-WebRequest -UseBasicParsing "$url/session" -TimeoutSec 1).Content -eq 'Guest' } catch { }
        if ($ready) { break }
        Start-Sleep -Milliseconds 150
    }
    if (!$ready -or $proc.HasExited) { throw 'Server did not start.' }
    & "$PSScriptRoot\check.ps1" -Original:$Original
    if ($Original) { Write-Output "Original login: $url/my-bookings" } else { Write-Output "Demo: $url/" }
    Read-Host 'Press ENTER to stop the local server'
} finally {
    if (!$proc.HasExited) { $proc.Kill() }
}
