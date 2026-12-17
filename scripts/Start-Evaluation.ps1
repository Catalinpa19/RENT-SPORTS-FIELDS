#requires -Version 7.2
param([switch]$TestCaptcha, [switch]$Stripe, [switch]$ExistingApache)
$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot/.."
$oldEnv = @{}
foreach ($key in 'VITE_DEMO','VITE_API_URL','VITE_TURNSTILE_SITE_KEY','PGPASSWORD','ConnectionStrings__DefaultConnection','Jwt__Key','Jwt__Issuer','Jwt__Audience','Captcha__SecretKey','Captcha__Hostname','FrontendOrigin','Stripe__SandboxCli','Stripe__WebhookSecret','ASPNETCORE_URLS','AllowedOrigins__0') {
    $oldEnv[$key] = [Environment]::GetEnvironmentVariable($key)
}
$pg = 'C:/Program Files/PostgreSQL/18/bin'
$dir = (New-Item -ItemType Directory -Force "$env:LOCALAPPDATA/SportBook").FullName
$started = $false
$apiProcess = $null
$stripeListener = $null
try {
    if ($TestCaptcha) {
        Write-Warning 'Cloudflare test keys only. Use fictional data.'
        $env:VITE_TURNSTILE_SITE_KEY = '1x00000000000000000000AA'
    } else {
        if (!(Test-Path "$dir/turnstile.xml")) { throw 'Run ./scripts/Set-LocalTurnstile.ps1 or specify -TestCaptcha.' }
        $widget = Import-Clixml "$dir/turnstile.xml"
        $env:VITE_TURNSTILE_SITE_KEY = $widget.SiteKey
    }
    $env:VITE_DEMO = 'false'
    $env:VITE_API_URL = ''
    dotnet publish --no-restore -c Release -o artifacts/evaluation -p:IncludeFrontend=true
    if ($LASTEXITCODE) { throw 'Publish failed. Run dotnet restore and npm ci --prefix frontend first.' }
    if (!(Test-Path "$dir/database.xml")) {
        ConvertTo-SecureString ([guid]::NewGuid().ToString()) -AsPlainText -Force | Export-Clixml "$dir/database.xml"
    }
    $env:PGPASSWORD = [Net.NetworkCredential]::new('', (Import-Clixml "$dir/database.xml")).Password
    if (!(Test-Path "$dir/db/PG_VERSION")) {
        $pw = "$dir/$([guid]::NewGuid()).tmp"
        try {
            Set-Content $pw $env:PGPASSWORD
            & "$pg/initdb.exe" -U sportbook -D "$dir/db" --auth=scram-sha-256 --pwfile="$pw" -E UTF8 --locale=C
            if ($LASTEXITCODE) { throw 'Database initialization failed.' }
        } finally { Remove-Item -LiteralPath $pw -ErrorAction SilentlyContinue }
    }
    & "$pg/pg_ctl.exe" -D "$dir/db" -o '-p 55475 -h 127.0.0.1' -l "$dir/postgres.log" -w start
    if ($LASTEXITCODE) { throw 'Cannot start the evaluation database.' }
    $started = $true
    $env:ConnectionStrings__DefaultConnection = "Host=127.0.0.1;Port=55475;Database=postgres;Username=sportbook;Password=$env:PGPASSWORD"
    $env:Jwt__Key = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
    $env:Jwt__Issuer = 'SportBook'
    $env:Jwt__Audience = 'SportBook'
    if (Test-Path "$env:TEMP/sportbook-tools/dotnet-ef.exe") {
        & "$env:TEMP/sportbook-tools/dotnet-ef.exe" database update -c AppDbContext --configuration Release --no-build
    } else {
        dotnet ef database update --configuration Release --no-build
    }
    if ($LASTEXITCODE) { throw 'Migration failed.' }
    try {
        foreach ($role in 'admin','owner') {
            $file = "$dir/$role.xml"
            if (!(Test-Path $file)) {
                $random = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(12))
                ConvertTo-SecureString $random -AsPlainText -Force | Export-Clixml $file
            }
            $password = [Net.NetworkCredential]::new('', (Import-Clixml $file)).Password
            [Environment]::SetEnvironmentVariable("Evaluation__${role}Password", $password)
        }
        dotnet artifacts/evaluation/SportBook.Api.dll --seed-evaluation
        if ($LASTEXITCODE) { throw 'Cannot prepare local evaluation accounts.' }
    } finally {
        foreach ($role in 'admin','owner') {
            [Environment]::SetEnvironmentVariable("Evaluation__${role}Password", $null)
        }
    }
    if ($Stripe) { . "$PSScriptRoot/Start-StripeSandbox.ps1" }
    $env:FrontendOrigin = 'https://localhost:8443'
    $env:AllowedOrigins__0 = $env:FrontendOrigin
    $env:ASPNETCORE_URLS = 'http://127.0.0.1:5284'
    if ($TestCaptcha) {
        $env:Captcha__SecretKey = '1x0000000000000000000000000000000AA'
        $env:Captcha__Hostname = ''
    } else {
        $env:Captcha__SecretKey = [Net.NetworkCredential]::new('', $widget.Secret).Password
        $env:Captcha__Hostname = 'localhost'
    }
    $apiProcess = Start-Process dotnet -WorkingDirectory (Resolve-Path artifacts/evaluation) -ArgumentList 'SportBook.Api.dll' -WindowStyle Hidden -PassThru -RedirectStandardOutput "$dir/api.log" -RedirectStandardError "$dir/api-error.log"
    foreach ($key in $oldEnv.Keys) { [Environment]::SetEnvironmentVariable($key,$oldEnv[$key]) }
    for ($i=0; $i -lt 45; $i++) {
        if ($apiProcess.HasExited) { throw "API stopped. See $dir/api-error.log" }
        if (Select-String -Quiet -Path "$dir/api.log" -Pattern 'Now listening') { break }
        Start-Sleep 1
    }
    if ($ExistingApache) {
        Write-Host 'API ready for the existing Apache server.'
        $apiProcess.WaitForExit()
    } else {
        & "$PSScriptRoot/Start-LocalApache.ps1"
    }
} finally {
    foreach ($key in $oldEnv.Keys) { [Environment]::SetEnvironmentVariable($key,$oldEnv[$key]) }
    if ($apiProcess -and !$apiProcess.HasExited) { $apiProcess.Kill(); $apiProcess.WaitForExit() }
    if ($stripeListener -and !$stripeListener.HasExited) { $stripeListener.Kill() }
    if ($started) { & "$pg/pg_ctl.exe" -D "$dir/db" -w stop }
    Pop-Location
}
