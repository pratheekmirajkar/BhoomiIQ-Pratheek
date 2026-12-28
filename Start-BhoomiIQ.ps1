# Local-only development launcher. Does not create a Git remote, push or deploy.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if (-not (Test-Path (Join-Path $root 'backend/BhoomiIQ.Api/BhoomiIQ.Api.csproj'))) {
    $root = Join-Path $root 'BhoomiIQ'
}
if (-not (Test-Path (Join-Path $root 'backend/BhoomiIQ.Api/BhoomiIQ.Api.csproj'))) {
    throw 'Place this script next to the project README.md (or in its parent folder).'
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install the .NET 10 SDK and reopen VS Code.' }
if (-not ((dotnet --list-sdks) -match '^10\.')) { throw 'The .NET 10 SDK is required.' }
if (-not (Get-Command node -ErrorAction SilentlyContinue) -or -not (Get-Command npm.cmd -ErrorAction SilentlyContinue)) {
    throw 'Install Node.js 24 LTS and reopen VS Code.'
}
$nodeVersion = [version]((node --version).TrimStart('v'))
if ($nodeVersion -lt [version]'22.12.0') { throw 'Install Node.js 24 LTS and reopen VS Code.' }
function New-Secret {
    $bytes = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    return ([System.BitConverter]::ToString($bytes)).Replace('-', '').ToLowerInvariant()
}
$secretFile = Join-Path $root 'local-secrets.json'
if (-not (Test-Path $secretFile)) {
    @{ databasePassword = (New-Secret); jwtKey = (New-Secret); adminEmail = 'admin@bhoomiiq.local'; adminPassword = ('Local!A1' + (New-Secret)) } |
        ConvertTo-Json | Set-Content -LiteralPath $secretFile -Encoding UTF8
}
$secrets = Get-Content -LiteralPath $secretFile -Raw | ConvertFrom-Json
$env:BHOOMIIQ_DB_PASSWORD = $secrets.databasePassword
$env:ConnectionStrings__Default = "Host=127.0.0.1;Port=5437;Database=bhoomiiq;Username=postgres;Password=$($secrets.databasePassword)"
$env:Jwt__Key = $secrets.jwtKey
$env:Admin__Email = $secrets.adminEmail
$env:Admin__Password = $secrets.adminPassword
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5080'
$env:Frontend__Origin = 'http://localhost:5173'
$env:Seed__PublicEvidence = 'false'
# Optional email delivery: inherit explicitly configured values from the launching terminal.
# Without both values, live transactional email remains disabled; never commit API keys.
function Test-Port([int]$Port) {
    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $task = $client.ConnectAsync('127.0.0.1', $Port)
        return ($task.Wait(400) -and $client.Connected)
    } catch { return $false } finally { $client.Dispose() }
}
function Test-Http([string]$Url) {
    try { return ((Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200) } catch { return $false }
}
function Wait-For([scriptblock]$Check, [string]$Name, [System.Diagnostics.Process]$Process, [int]$Seconds=120) {
    $until = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $until) {
        if (& $Check) { Write-Host "$Name ready." -ForegroundColor Green; return }
        if ($Process.HasExited) { throw "$Name stopped. Check its terminal for errors." }
        Start-Sleep -Seconds 1
    }
    throw "$Name did not become ready. Check its terminal for errors."
}
function Start-Window([string]$Dir, [string]$Command, [string]$Title) {
    # EncodedCommand avoids quoting issues in paths containing spaces.
    $code = '$Host.UI.RawUI.WindowTitle = ' + "'" + $Title + "'" + '; ' + $Command
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($code))
    Start-Process -FilePath 'powershell.exe' -WorkingDirectory $Dir -ArgumentList @('-NoProfile','-NoExit','-EncodedCommand',$encoded) -PassThru
}
if ((Test-Port 5437) -or (Test-Port 5080) -or (Test-Port 5173)) {
    throw 'One of the required ports (5437, 5080, 5173) is occupied. Close old development terminals or stop the conflicting service before starting.'
}
$database = Join-Path $root 'database'
$frontend = Join-Path $root 'frontend'
Write-Host 'Installing database/frontend dependencies and restoring backend...'
Push-Location $database
try { & npm.cmd ci; if ($LASTEXITCODE -ne 0) { throw 'Database package install failed.' } } finally { Pop-Location }
Push-Location $frontend
try { & npm.cmd ci; if ($LASTEXITCODE -ne 0) { throw 'Frontend package install failed.' } } finally { Pop-Location }
Push-Location $root
try {
    & dotnet build 'backend/BhoomiIQ.Api/BhoomiIQ.Api.csproj' -c Debug
    if ($LASTEXITCODE -ne 0) { throw 'Backend build failed.' }
} finally { Pop-Location }
$pg = Start-Window $database 'npm.cmd start' 'BhoomiIQ - PostgreSQL'
Wait-For { Test-Port 5437 } 'PostgreSQL port' $pg
function Test-Database {
    Push-Location $database
    try {
        & node -e "const {Client}=require('pg');const c=new Client({host:'127.0.0.1',port:5437,user:'postgres',password:process.env.BHOOMIIQ_DB_PASSWORD,database:'bhoomiiq',connectionTimeoutMillis:2000});c.connect().then(()=>c.end()).catch(()=>{process.exitCode=1})" 2>$null
        return ($LASTEXITCODE -eq 0)
    } finally { Pop-Location }
}
Wait-For { Test-Database } 'BhoomiIQ database' $pg
$api = Start-Window $root 'dotnet run --project backend/BhoomiIQ.Api --no-build --no-launch-profile' 'BhoomiIQ - API'
Wait-For { Test-Http 'http://localhost:5080/health' } 'Backend' $api 180
$web = Start-Window $frontend 'npm.cmd run dev' 'BhoomiIQ - React'
Wait-For { Test-Http 'http://localhost:5173' } 'Frontend' $web
Write-Host 'Application: http://localhost:5173' -ForegroundColor Green
Write-Host 'Local admin (for testing saved reports, comparisons and manual data entry):'
Write-Host "Email: $($secrets.adminEmail)"
Write-Host "Password: $($secrets.adminPassword)"
Write-Host 'These credentials are local only. Never commit or share local-secrets.json.'
Write-Host 'Keep the three application terminals open. Stop them with Ctrl+C when finished.'
Start-Process 'http://localhost:5173'
