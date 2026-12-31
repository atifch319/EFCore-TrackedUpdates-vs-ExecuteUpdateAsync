$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
if (-not $env:APPOINTMENT_SQL_CONNECTION) {
    $env:APPOINTMENT_SQL_CONNECTION = "Server=localhost,14336;Database=EFCoreBulkUpdateDemo;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True;Encrypt=True;Application Name=EFCoreBulkUpdateDemo"
}

New-Item -ItemType Directory -Force -Path .\artifacts\test-results | Out-Null
dotnet test -c Release --results-directory .\artifacts\test-results
