$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$envFile = Join-Path $root '.env'
if (-not (Test-Path -LiteralPath $envFile)) { throw 'Copy .env.example to .env before creating the read-only login.' }

function Read-DotEnvValue([string] $name) {
    $line = Get-Content -LiteralPath $envFile | Where-Object { $_ -match "^$name=" } | Select-Object -Last 1
    if (-not $line) { throw "Missing $name in .env." }
    return $line.Substring($name.Length + 1)
}

$saPassword = Read-DotEnvValue 'MSSQL_SA_PASSWORD'
$readerPassword = Read-DotEnvValue 'MSSQL_READONLY_PASSWORD'
$sqlFile = '/tools/database/create-read-only-login.sql'
$dockerArgs = @('compose', 'exec', '-T', 'db', '/opt/mssql-tools18/bin/sqlcmd', '-S', 'localhost', '-U', 'sa', '-P', $saPassword, '-C', '-v', "ReaderPassword=$readerPassword", '-b', '-i', $sqlFile)
Push-Location $root
try {
    & docker @dockerArgs
    if ($LASTEXITCODE -ne 0) { throw 'SQL Server did not create the read-only investigation login.' }
    'Read-only SQL login created or refreshed.'
}
finally { Pop-Location }
