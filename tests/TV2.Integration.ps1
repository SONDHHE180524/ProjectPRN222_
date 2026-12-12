# Run from the repository root after dotnet build -c Release.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..").Path
$web = "$root\src\CloneEbay.Admin.Web"
$db = 'TV2_Test_' + [guid]::NewGuid().ToString('N')
$server = '.\SQLEXPRESS'
$uri = 'http://127.0.0.1:51287'
$log = Join-Path $env:TEMP "$db.log"
$seed = Get-Content "$root\database\CloneEbayDB_Full_Setup_And_Seed.sql" -Raw -Encoding UTF8
$start = $seed.IndexOf('CREATE TABLE [User]')
if ($start -lt 0) { throw 'Missing schema' }
$schema = $seed.Substring($start)
if ($schema -match '(?im)^\s*(USE |DROP DATABASE|ALTER DATABASE|CREATE DATABASE|:)') { throw 'Unexpected database directive' }

function Read-TestValue([string]$query) {
    $value = sqlcmd -S $server -E -d $db -h -1 -W -b -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE) { throw "SQL error: $value" }
    return "$value".Trim()
}
function Assert-Equal($actual, $expected, $label) {
    if ("$actual" -ne "$expected") { throw "$label expected $expected, got $actual" }
    Write-Host "PASS $label"
}
function Invoke-TestPage($path, $body = $null) {
    $params = @{ Uri = "$uri$path"; WebSession = $script:session; UseBasicParsing = $true; TimeoutSec = 20 }
    if ($null -ne $body) {
        $body.__RequestVerificationToken = $script:token
        $params.Method = 'Post'
        $params.Body = $body
    }
    $response = Invoke-WebRequest @params
    $script:token = [regex]::Match($response.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
    $script:location = $response.BaseResponse.ResponseUri.AbsolutePath
    if ($script:location -eq '/Error') { throw "Error on $path" }
    return $response.Content
}
function Connect-TestAdmin($account) {
    $script:session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $null = Invoke-TestPage '/Account/Login'
    $html = Invoke-TestPage '/Account/Login' @{ Email = "$account@ebayclone.vn"; Password = '123456' }
    if ($script:location -eq '/Account/Verify2Fa') {
        $code = [regex]::Match($html, '<code>(\d{6})</code>').Groups[1].Value
        $null = Invoke-TestPage '/Account/Verify2Fa' @{ Code = $code }
    }
    Assert-Equal $script:location '/' "Sign in $account"
}

$oldEnv = $env:ASPNETCORE_ENVIRONMENT
$oldConnection = $env:ConnectionStrings__CloneEbayConnection
$created = $false
$process = $null
try {
    sqlcmd -S $server -E -d master -b -Q "CREATE DATABASE [$db]"
    if ($LASTEXITCODE) { throw 'Cannot create test database' }
    $created = $true
    $OutputEncoding = [Text.UTF8Encoding]::new($false)
    $schema | sqlcmd -S $server -E -d $db -b -f 65001 | Out-Null
    if ($LASTEXITCODE) { throw 'Seed failed' }
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ConnectionStrings__CloneEbayConnection = "Server=$server;Database=$db;Trusted_Connection=True;TrustServerCertificate=True;"
    $process = Start-Process dotnet -WorkingDirectory $web -ArgumentList "bin/Release/net8.0/CloneEbay.Admin.Web.dll --urls $uri" -PassThru -WindowStyle Hidden -RedirectStandardOutput $log -RedirectStandardError "$log.err"
    for ($i=0; $i -lt 30; $i++) {
        Start-Sleep 1
        if ($process.HasExited) { throw 'Server exited' }
        if (Select-String -Path $log -SimpleMatch "Now listening on: $uri" -Quiet) { break }
    }
    if (!(Select-String -Path $log -SimpleMatch "Now listening on: $uri" -Quiet)) { throw 'Startup timeout' }
    Connect-TestAdmin 'superadmin'
    Assert-Equal (Read-TestValue 'SELECT COUNT(*) FROM DataProtectionKeys') 1 'Isolated database'
    $html = Invoke-TestPage '/Users?Role=Buyer&Status=Pending&Search=buyer_pending'
    Assert-Equal ($html.Contains('buyer_pending')) True 'Buyer filter'
    $html = Invoke-TestPage '/Users/Details/5'
    Assert-Equal ($html.Contains('98%')) True 'Seller details'
    $null = Invoke-TestPage '/Users/Details/14'
    $null = Invoke-TestPage '/Users/Details/14' @{operation='Approve'}
    Assert-Equal (Read-TestValue 'SELECT approvalStatus FROM UserModeration WHERE userId=14') Approved 'Approve'
    $null = Invoke-TestPage '/Users/Details/14' @{operation='Lock';reason=' '}
    Assert-Equal (Read-TestValue 'SELECT isLocked FROM UserModeration WHERE userId=14') 0 'Empty reason rejected'
    $null = Invoke-TestPage '/Users/Details/14' @{operation='Lock';reason='test'}
    Assert-Equal (Read-TestValue 'SELECT isLocked FROM UserModeration WHERE userId=14') 1 'Lock'
    $null = Invoke-TestPage '/Users/Details/14' @{operation='Unlock'}
    Assert-Equal (Read-TestValue 'SELECT isLocked FROM UserModeration WHERE userId=14') 0 'Unlock'
    try { $null = Invoke-TestPage '/Users/Details/2' @{operation='Lock';reason='test'} }
    catch { if ($_.Exception.Response.StatusCode.value__ -ne 404) { throw } }
    $null = Invoke-TestPage '/Users'
    Assert-Equal (Read-TestValue 'SELECT COUNT(*) FROM UserModeration WHERE userId=2 AND isLocked=1') 0 'Protect admin'
    $html = Invoke-TestPage '/Products?Status=Hidden'
    Assert-Equal ($html.Contains('/Products/Details/14')) True 'Hidden filter'
    $html = Invoke-TestPage '/Products?Search=MacBook&CategoryId=1&IsAuction=false'
    Assert-Equal ($html.Contains('/Products/Details/1?')) True 'Search, category and sale format'
    Assert-Equal ($html.Contains('Logitech MX Master')) False 'Exclude unmatched products'
    $html = Invoke-TestPage '/Products?PageNumber=2'
    Assert-Equal ($html.Contains('/Products/Details/')) True 'Products page 2'
    $null = Invoke-TestPage '/Products/Details/1'
    $null = Invoke-TestPage '/Products/Details/1' @{operation='Removed';reason=' '}
    Assert-Equal (Read-TestValue "SELECT COUNT(*) FROM ProductModeration WHERE productId=1 AND moderationStatus='Removed'") 0 'Reject removal without reason'
    foreach ($status in 'Hidden','Removed','Active') {
        $null = Invoke-TestPage '/Products/Details/1' @{operation=$status;reason='test'}
        Assert-Equal (Read-TestValue 'SELECT moderationStatus FROM ProductModeration WHERE productId=1') $status "Product $status"
    }
    $null = Invoke-TestPage '/Categories'
    $null = Invoke-TestPage '/Categories?handler=Add' @{name='TV2Demo'}
    $null = Invoke-TestPage '/Categories?handler=Add' @{name=' tv2demo '}
    Assert-Equal (Read-TestValue "SELECT COUNT(*) FROM Category WHERE name='TV2Demo'") 1 'Add and block duplicate'
    $id = Read-TestValue "SELECT id FROM Category WHERE name='TV2Demo'"
    $null = Invoke-TestPage '/Categories?handler=Rename' @{id=$id;name='TV2Edited'}
    Assert-Equal (Read-TestValue "SELECT name FROM Category WHERE id=$id") TV2Edited 'Rename'
    $null = Invoke-TestPage '/Categories?handler=Delete' @{id=$id}
    Assert-Equal (Read-TestValue "SELECT COUNT(*) FROM Category WHERE id=$id") 0 'Delete empty category'
    $null = Invoke-TestPage '/Categories?handler=Delete' @{id=1}
    Assert-Equal (Read-TestValue 'SELECT COUNT(*) FROM Category WHERE id=1') 1 'Protect used category'
    Assert-Equal (Read-TestValue "SELECT COUNT(*) FROM SensitiveAuditLog WHERE actionType IN ('APPROVE_USER','LOCK_USER','UNLOCK_USER','MODERATE_PRODUCT','ADD_CATEGORY','RENAME_CATEGORY','DELETE_CATEGORY') AND ipAddress='127.0.0.1' AND createdAt >= DATEADD(MINUTE,-1,GETDATE())") 9 'Audit'
    $null = Read-TestValue "ALTER TABLE SensitiveAuditLog WITH NOCHECK ADD CONSTRAINT TV2_BlockAudit CHECK (actionType <> 'LOCK_USER')"
    try { $null = Invoke-TestPage '/Users/Details/14' @{operation='Lock';reason='rollback'} }
    catch { if ($_.Exception.Response.StatusCode.value__ -ne 500) { throw } }
    Assert-Equal (Read-TestValue 'SELECT isLocked FROM UserModeration WHERE userId=14') 0 'Rollback on audit failure'
    Connect-TestAdmin 'monitor'
    $null = Invoke-TestPage '/Users'
    Assert-Equal $script:location '/Account/AccessDenied' 'Monitor cannot manage users'
    $null = Invoke-TestPage '/Products'
    Assert-Equal $script:location '/Products' 'Monitor can view products'
    Connect-TestAdmin 'support1'
    $null = Invoke-TestPage '/Users'
    Assert-Equal $script:location '/Users' 'Support can view users'
    $null = Invoke-TestPage '/Categories'
    Assert-Equal $script:location '/Account/AccessDenied' 'Support cannot manage categories'
    $null = Invoke-TestPage '/Products/Details/1' @{operation='Removed';reason='forbidden'}
    Assert-Equal $script:location '/Account/AccessDenied' 'Block unauthorized product POST'
} catch {
    Get-Content $log,"$log.err" -ErrorAction SilentlyContinue | Select-String 'fail:|Exception:' | Select-Object -First 5
    throw
} finally {
    $env:ASPNETCORE_ENVIRONMENT = $oldEnv
    $env:ConnectionStrings__CloneEbayConnection = $oldConnection
    if ($process -and !$process.HasExited) { $process.Kill(); $process.WaitForExit() }
    if ($created -and $db -match '^TV2_Test_[a-f0-9]{32}$') {
        sqlcmd -S $server -E -d master -b -Q "DROP DATABASE [$db]"
        if ($LASTEXITCODE) { Write-Warning "Cleanup failed for $db" }
    }
}
