# Web-only fast gate: for changes that touch only ADempiere.Server (the Blazor web client / JSON web service).
# It runs: build solution, core checks, start the server host on a scratch port, check the Blazor page, the JSON
# login stage 0 and the menu endpoint. It does NOT run the WinForms --selftest / --ui-smoke / Setup checks -
# those are still in tools\gate.cmd (the full six-step gate).
$ErrorActionPreference = 'Stop'
$root = if ($PSScriptRoot) { Split-Path $PSScriptRoot -Parent } else { (Get-Location).Path }
Set-Location $root

Write-Host '[1/3] building the solution (warnaserror)'
dotnet build ADempiere.sln -c Release --no-incremental -warnaserror
if ($LASTEXITCODE -ne 0) { Write-Host 'WEB GATE FAILED'; exit 1 }

Write-Host '[2/3] core checks'
dotnet run --project tests\ADempiere.Core.Checks -c Release
if ($LASTEXITCODE -ne 0) { Write-Host 'WEB GATE FAILED'; exit 1 }

Write-Host '[3/3] server host + Blazor web client (page, JSON login, menu)'
$exedir = 'src\ADempiere.Server\bin\Release\net8.0'
$exe = Join-Path $exedir 'Adempiere.Server.exe'
if (-not (Test-Path (Join-Path $exedir 'Adempiere.properties'))) {
    Copy-Item 'Adempiere.properties' (Join-Path $exedir 'Adempiere.properties')
}
$log = Join-Path $env:TEMP 'adempiere-web-gate.log'
if (Test-Path $log) { Remove-Item $log -Force }
$grpcPort = 47198
$webPort = 47199
$base = "http://127.0.0.1:$webPort"
$p = Start-Process -FilePath $exe -ArgumentList @('--port', "$grpcPort", '--web-port', "$webPort", '--seconds', '90') -PassThru -WindowStyle Hidden -RedirectStandardOutput $log
try {
    $page = $null
    for ($i = 0; $i -lt 40; $i++) {
        Start-Sleep -Seconds 2
        try {
            $r = Invoke-WebRequest "$base/ui" -UseBasicParsing -TimeoutSec 5
            if ($r.StatusCode -eq 200 -and $r.Content -match 'ADempiere \.NET Web Client') { $page = $r; break }
        }
        catch { }
    }
    if ($null -eq $page) { throw 'the Blazor page /ui did not answer' }
    Write-Host "  /ui -> $($page.StatusCode) ($($page.Content.Length) bytes)"

    $l = Invoke-WebRequest "$base/api/v1/login" -Method Post -ContentType 'application/json' -Body '{"stage":0}' -UseBasicParsing -TimeoutSec 30
    $lj = $l.Content | ConvertFrom-Json
    if ($l.StatusCode -ne 200 -or -not $lj.langs -or $lj.langs.Count -lt 2) { throw 'login stage 0 (languages) failed' }
    Write-Host "  /api/v1/login stage 0 -> $($l.StatusCode), $($lj.langs.Count) languages"

    $loginBody = @{ stage = 2; user = 'GardenAdmin'; pass = 'GardenAdmin'; lang = 'en_US'; RoleID = 102; ClientID = 11; OrgID = 50001; WarehouseID = 50002 } | ConvertTo-Json
    $s2 = Invoke-WebRequest "$base/api/v1/login" -Method Post -ContentType 'application/json' -Body $loginBody -UseBasicParsing -TimeoutSec 60
    $j2 = $s2.Content | ConvertFrom-Json
    if ($s2.StatusCode -ne 200 -or -not $j2.token) { throw 'login stage 2 failed' }
    $m = Invoke-WebRequest "$base/api/v1/menu?token=$($j2.token)" -UseBasicParsing -TimeoutSec 60
    $jm = $m.Content | ConvertFrom-Json
    if ($m.StatusCode -ne 200 -or -not $jm.items -or $jm.items.Count -lt 2) { throw 'menu failed' }
    Write-Host "  /api/v1/login stage 2 -> token ok, /api/v1/menu -> $($jm.items.Count) top-level items"

    if (-not (Select-String -Path $log -Pattern 'server: grpc listening' -Quiet)) { throw 'server log has no grpc listening line' }
    Write-Host 'WEB GATE GREEN'
    exit 0
}
catch {
    Write-Host "  ERROR: $($_.Exception.Message)"
    Write-Host 'WEB GATE FAILED'
    exit 1
}
finally {
    if ($p -and -not $p.HasExited) { try { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue } catch { } }
    if ($log -and (Test-Path $log)) { Write-Host "  server log: $log" }
}

