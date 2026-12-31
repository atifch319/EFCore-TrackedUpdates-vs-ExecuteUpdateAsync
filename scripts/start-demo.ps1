$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (-not $env:APPOINTMENT_SQL_CONNECTION) {
    $env:APPOINTMENT_SQL_CONNECTION = "Server=localhost,14336;Database=EFCoreBulkUpdateDemo;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True;Encrypt=True;Application Name=EFCoreBulkUpdateDemo"
}

docker compose up -d
Write-Host "Waiting for SQL Server 2025..."
$ready = $false
for ($i = 0; $i -lt 40; $i++) {
    try {
        docker exec efcore-bulk-update-sql2025 /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Your_strong_Password123" -C -Q "SELECT 1" | Out-Null
        $ready = $true
        break
    } catch {
        Start-Sleep -Seconds 3
    }
}

if (-not $ready) {
    throw "SQL Server 2025 container did not become ready."
}

dotnet run --project .\benchmarks\AppointmentUpdate.IntegrationRunner -c Release -- seed-only 10000 1000
$env:ASPNETCORE_ENVIRONMENT = "Demo"
dotnet run --project .\src\AppointmentUpdate.Api -c Release
