# Ejecutar desde la carpeta backend/
Write-Host "1. Restaurando paquetes NuGet (.NET 10)..." -ForegroundColor Cyan
dotnet restore AuthSession.slnx

Write-Host "2. Aplicando migraciones de EF Core a SQL Server..." -ForegroundColor Cyan
dotnet ef database update --project src/AuthSession.Api/AuthSession.Api.csproj

Write-Host "3. Ejecutando pruebas unitarias xUnit..." -ForegroundColor Cyan
dotnet test AuthSession.slnx --verbosity normal
