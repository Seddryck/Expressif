[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$env:MSSQL_SA_PASSWORD = [guid]::NewGuid().ToString('N') + '!aA4'
$env:POSTGRES_PASSWORD = [guid]::NewGuid().ToString('N')
$sql = $null
$postgres = $null
try {
    $sql = docker run --rm --detach -e ACCEPT_EULA=Y -e MSSQL_PID=Developer -e MSSQL_SA_PASSWORD -p 127.0.0.1::1433 mcr.microsoft.com/mssql/server:2022-latest
    $postgres = docker run --rm --detach -e POSTGRES_PASSWORD -p 127.0.0.1::5432 postgres:14
    $sqlPort = (docker port $sql 1433).Split(':')[-1]
    $pgPort = (docker port $postgres 5432).Split(':')[-1]
    $env:QUERYMODEL_SQLSERVER = "Server=127.0.0.1,$sqlPort;User ID=sa;Password=$env:MSSQL_SA_PASSWORD;TrustServerCertificate=True;Pooling=False"
    $env:QUERYMODEL_POSTGRES = "Host=127.0.0.1;Port=$pgPort;Username=postgres;Password=$env:POSTGRES_PASSWORD;Pooling=False"

    $deadline = [DateTime]::UtcNow.AddMinutes(2)
    while (!(docker logs $sql 2>&1 | Select-String 'SQL Server is now ready for client connections') -or
           !(docker logs $postgres 2>&1 | Select-String 'PostgreSQL init process complete')) {
        if ([DateTime]::UtcNow -gt $deadline) { throw 'Timed out waiting for the database engines.' }
        Start-Sleep -Seconds 2
    }

    dotnet test "$PSScriptRoot/Expressif.QueryModel.Testing.csproj" -c Release --nologo 2>&1 |
        ForEach-Object { $_.ToString().Replace($env:MSSQL_SA_PASSWORD, '[redacted]').Replace($env:POSTGRES_PASSWORD, '[redacted]') }
}
finally {
    if ($postgres) { docker stop -t 3 $postgres | Out-Null }
    if ($sql) { docker stop -t 3 $sql | Out-Null }
}
