$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
if (-not $env:APPOINTMENT_SQL_CONNECTION) {
    $env:APPOINTMENT_SQL_CONNECTION = "Server=localhost,14336;Database=EFCoreBulkUpdateDemo;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True;Encrypt=True;Application Name=EFCoreBulkUpdateDemo"
}

dotnet build -c Release
dotnet run --project .\benchmarks\AppointmentUpdate.IntegrationRunner -c Release -- full
dotnet run --project .\benchmarks\AppointmentUpdate.Benchmarks -c Release
