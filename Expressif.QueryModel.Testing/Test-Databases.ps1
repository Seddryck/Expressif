[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$env:MSSQL_SA_PASSWORD = [guid]::NewGuid().ToString('N') + '!aA4'
$env:POSTGRES_PASSWORD = [guid]::NewGuid().ToString('N')
$env:MYSQL_ROOT_PASSWORD = [guid]::NewGuid().ToString('N')
$env:MYSQL_PASSWORD = [guid]::NewGuid().ToString('N')
$env:ORACLE_PWD = 'Qa9' + [guid]::NewGuid().ToString('N').Substring(0, 24)
$containers = @{}
try {
    $containers.oracle = docker run --rm --detach -e ORACLE_PWD -p 127.0.0.1::1521 --health-interval=10s --health-retries=60 `
        container-registry.oracle.com/database/free:23.26.1.0-lite-amd64@sha256:ef1a38683b3783b80e033be6b8f2cb31299dcba5430514ec96e2e8f4f0307d15
    $containers.mysql = docker run --rm --detach -e MYSQL_ROOT_PASSWORD -e MYSQL_USER=querymodel -e MYSQL_PASSWORD `
        -e MYSQL_DATABASE=sales -p 127.0.0.1::3306 --health-cmd='mysqladmin ping --host=127.0.0.1 --silent' --health-interval=5s --health-retries=60 mysql:8.4
    $containers.sql = docker run --rm --detach -e ACCEPT_EULA=Y -e MSSQL_PID=Developer -e MSSQL_SA_PASSWORD -p 127.0.0.1::1433 mcr.microsoft.com/mssql/server:2022-latest
    $containers.postgres = docker run --rm --detach -e POSTGRES_PASSWORD -p 127.0.0.1::5432 postgres:14

    $sqlPort = (docker port $containers.sql 1433).Split(':')[-1]
    $pgPort = (docker port $containers.postgres 5432).Split(':')[-1]
    $mysqlPort = (docker port $containers.mysql 3306).Split(':')[-1]
    $oraclePort = (docker port $containers.oracle 1521).Split(':')[-1]
    $env:QUERYMODEL_SQLSERVER = "Server=127.0.0.1,$sqlPort;User ID=sa;Password=$env:MSSQL_SA_PASSWORD;TrustServerCertificate=True;Pooling=False"
    $env:QUERYMODEL_POSTGRES = "Host=127.0.0.1;Port=$pgPort;Username=postgres;Password=$env:POSTGRES_PASSWORD;Pooling=False"
    $env:QUERYMODEL_MYSQL = "Server=127.0.0.1;Port=$mysqlPort;Database=sales;User ID=querymodel;Password=$env:MYSQL_PASSWORD;Pooling=False"
    $env:QUERYMODEL_ORACLE = "Data Source=127.0.0.1:$oraclePort/FREEPDB1;User Id=PDBADMIN;Password=$env:ORACLE_PWD;Pooling=false"

    $deadline = [DateTime]::UtcNow.AddMinutes(10)
    while ((docker inspect --format '{{.State.Health.Status}}' $containers.oracle) -ne 'healthy' -or
           (docker inspect --format '{{.State.Health.Status}}' $containers.mysql) -ne 'healthy' -or
           !(docker logs $containers.sql 2>&1 | Select-String 'SQL Server is now ready for client connections') -or
           !(docker logs $containers.postgres 2>&1 | Select-String 'PostgreSQL init process complete')) {
        if ([DateTime]::UtcNow -gt $deadline) { throw 'Timed out waiting for the database engines.' }
        Start-Sleep -Seconds 3
    }

    dotnet test "$PSScriptRoot/Expressif.QueryModel.Testing.csproj" -c Release --nologo 2>&1 |
        ForEach-Object {
            $line = $_.ToString()
            foreach ($value in @($env:MSSQL_SA_PASSWORD, $env:POSTGRES_PASSWORD, $env:MYSQL_PASSWORD, $env:ORACLE_PWD, $env:QUERYMODEL_DATABRICKS)) {
                if ($value) { $line = $line.Replace($value, '[redacted]') }
            }
            $line
        }
}
finally {
    if ($containers.Count) { docker stop -t 3 @($containers.Values) | Out-Null }
}
