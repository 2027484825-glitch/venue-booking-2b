param([switch]$Original)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$handler = New-Object System.Net.Http.HttpClientHandler
$handler.AllowAutoRedirect = $false
$handler.UseProxy = $false
$client = New-Object System.Net.Http.HttpClient($handler)
$client.BaseAddress = [Uri]'http://127.0.0.1:5281'
$client.Timeout = [TimeSpan]::FromSeconds(6)
$script:count = 0
function Check($method, $path, $status, $target, $user, $endpoint = '-', $ajax = $false) {
    $msg = [Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($method), $path)
    if ($ajax) { $msg.Headers.Add('X-Requested-With', 'XMLHttpRequest') }
    $r = $client.SendAsync($msg).GetAwaiter().GetResult()
    $body = $r.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $loc = if ($r.Headers.Location) { ([uri]::new($client.BaseAddress, $r.Headers.Location)).PathAndQuery } else { '-' }
    $who = ($r.Headers.GetValues('X-B1-Before-Authorization') -join '')
    $hit = if ($r.Headers.Contains('X-B1-Endpoint')) { $r.Headers.GetValues('X-B1-Endpoint') -join '' } else { '-' }
    $code = [int]$r.StatusCode
    $kind = if ($ajax) { 'XHR' } else { $method }
    Write-Output "$kind $path | $code | Location=$loc | before=$who | endpoint=$hit"
    if ($code -ne $status -or $loc -cne $target -or $who -ne $user -or $hit -ne $endpoint) { throw "Unexpected result for $path" }
    if ($path -like '/session*') {
        if ($body -cne $expectedIdentity) { throw "Unexpected identity at endpoint for $path" }
        Write-Output "  Session endpoint identity: $body"
    }
    if ($path -like '/login?ReturnUrl=*' -and $method -eq 'GET') {
        $form = $body -match '<form\b[^>]*method=.post'
        Write-Output "  Login form present: $form"
        if ($form -eq [bool]$Original) { throw 'Unexpected form result' }
    }
    if ($method -eq 'POST' -and $path -like '/login*') {
        if (!$handler.CookieContainer.GetCookies($client.BaseAddress)['B1.Demo']) { throw 'Missing cookie' }
        Write-Output '  B1.Demo cookie issued (value omitted)'
    }
    $script:count++
    $r.Dispose()
    $msg.Dispose()
}
try {
    Write-Output "$(Get-Date -Format o) | original=$([bool]$Original) | redirects disabled"
    $login = '/login?ReturnUrl=%2Fmy-bookings'
    $reverse = '?order=reversed'
    $student = '/my-bookings'
    $loginR = $login + '%3Forder%3Dreversed'
    $expectedIdentity = 'Guest'
    Check GET /session 200 '-' Guest '-' $true
    Check GET ('/session'+$reverse) 200 '-' Guest '-' $true
    Check GET $student 302 $login Guest
    Check GET ($student+$reverse) 302 $loginR Guest
    Check GET $login 200 '-' Guest
    $after = if ($Original) {204} else {302}
    Check POST $login $after $student Guest
    $expectedIdentity = 'Student'
    Check GET /session 200 '-' Student '-' $true
    Check GET ('/session'+$reverse) 200 '-' Guest '-' $true
    Check GET $student 200 '-' Student bookings
    Check GET $student 200 '-' Student bookings $true
    Check GET ($student+$reverse) 401 $loginR Guest '-' $true
    Check GET $student 200 '-' Student bookings $true
    Check GET ($student+$reverse) 302 $loginR Guest
    Check GET $student 200 '-' Student bookings
    Check GET /admin 302 '/denied?ReturnUrl=%2Fadmin' Student
    Check GET '/admin?order=reversed' 302 '/login?ReturnUrl=%2Fadmin%3Forder%3Dreversed' Guest
    Check GET ($student+$reverse) 401 $loginR Guest '-' $true
    Check GET /admin 403 '/denied?ReturnUrl=%2Fadmin' Student '-' $true
    Check GET '/admin?order=reversed' 401 '/login?ReturnUrl=%2Fadmin%3Forder%3Dreversed' Guest '-' $true
    Check POST /logout 204 '-' Student
    Check GET $student 302 $login Guest
    Check GET $student 401 $login Guest '-' $true
    Check POST /login 204 '-' Guest
    Check GET $student 200 '-' Student bookings
    Write-Output "PASS: $script:count observations matched the specified version."
} finally { $client.Dispose() }
