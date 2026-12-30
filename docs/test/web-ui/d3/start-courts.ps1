param(
    [ValidateRange(1024,65535)][int]$Port = 5401,
    [ValidatePattern('^WebD3_[a-zA-Z0-9_]+$')][string]$Database = 'WebD3_Courts',
    [string]$Dotnet = 'dotnet'
)
$ErrorActionPreference = 'Stop'
$web = (Resolve-Path "$PSScriptRoot/../../../../src/SM.Web").Path
$url = "http://127.0.0.1:$Port"
$null = Get-Command sqlcmd
if (Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction SilentlyContinue) {
    throw "Port $Port is in use. Choose another -Port or open the running site."
}
& $Dotnet build "$web/SM.Web.csproj" --nologo -v:q -o "$web/bin/courts-$Port"
if ($LASTEXITCODE -ne 0) { throw 'Web build failed.' }

# Use a dedicated local database. Do not inherit a shared connection or seed password.
$start = New-Object System.Diagnostics.ProcessStartInfo
$start.FileName = (Get-Command $Dotnet -CommandType Application | Select-Object -First 1).Source
$start.WorkingDirectory = $web
$start.Arguments = "bin/courts-$Port/SM.Web.dll --urls $url"
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$vars = $start.EnvironmentVariables
$vars['ConnectionStrings__DefaultConnection'] = "Server=(localdb)\MSSQLLocalDB;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True"
$vars['Database__UseInMemory'] = 'false'
$vars['Seed__Enabled'] = 'true'
$vars['Seed__AdminPassword'] = 'Aa1!' + [Guid]::NewGuid().ToString('N')
$vars['Seed__UserPassword'] = 'Aa1!' + [Guid]::NewGuid().ToString('N')
$server = [Diagnostics.Process]::Start($start)
try {
    $ready = $false
    for ($i = 0; $i -lt 60; $i++) {
        if ($server.HasExited) { throw 'Web server exited. Check LocalDB and .NET 8.' }
        try {
            $null = Invoke-WebRequest "$url/Venues" -UseBasicParsing -TimeoutSec 3
            $ready = $true
            break
        } catch { Start-Sleep -Milliseconds 500 }
    }
    if (!$ready) { throw 'Web server did not become ready.' }
    sqlcmd -S '(localdb)\MSSQLLocalDB' -d $Database -E -C -b -f 65001 -i "$PSScriptRoot/courts.sql"
    if ($LASTEXITCODE -ne 0) { throw 'Demo schedule setup failed.' }
    Write-Output "$url/Venues   PID=$($server.Id)   Database=$Database"
} catch {
    if (!$server.HasExited) { $server.Kill() }
    throw
}
