#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
export APPOINTMENT_SQL_CONNECTION="${APPOINTMENT_SQL_CONNECTION:-Server=localhost,14336;Database=EFCoreBulkUpdateDemo;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True;Encrypt=True;Application Name=EFCoreBulkUpdateDemo}"
docker compose up -d
dotnet run --project ./benchmarks/AppointmentUpdate.IntegrationRunner -c Release -- seed-only 10000 1000
export ASPNETCORE_ENVIRONMENT=Demo
dotnet run --project ./src/AppointmentUpdate.Api -c Release
