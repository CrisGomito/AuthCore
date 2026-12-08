# Semana 6 - Tarea 1: Login Seguro en Angular 22 y .NET 10

Sistema de autenticación end-to-end que almacena **únicamente el nombre del usuario en `localStorage`** (`auth_username`) y valida la sesión en el backend ASP.NET Core (.NET 10) mediante **cookie `HttpOnly`**, flags `Secure` / `SameSite`, protección **CSRF/XSRF** y **regeneración de sesión tras login**.

## Estructura del repositorio

```text
.
├── .gitignore                          # Reglas globales (.NET + Angular + secretos)
├── .env.example                        # Plantilla de variables de entorno
├── README.md                           # Esta guía
├── postman/
│   └── AuthSession.postman_collection.json
├── backend/                            # ASP.NET Core Web API (.NET 10 + EF Core 10 + SQL Server)
│   ├── AuthSession.slnx                # Solución moderna para Visual Studio Community 2026
│   ├── Scripts/
│   │   ├── 01_CreateSchemaSqlServer.sql
│   │   └── 02_RunMigrations.ps1
│   ├── src/AuthSession.Api/
│   └── tests/AuthSession.Tests/        # Pruebas unitarias xUnit
└── frontend/                           # Angular CLI 22.1.5 + Tailwind CSS 4.3.x
    ├── proxy.conf.json
    └── src/app/
```

---

## Requisitos previos

- **Visual Studio Community 2026** con carga de trabajo *ASP.NET y desarrollo web* (.NET 10 SDK)
- **SQL Server Express** (`.\SQLEXPRESS`) o **SQL Server LocalDB**
- **Node.js 24.22.3**, **npm 12.2.3**, **Angular CLI 22.1.5**

---

## 1. Configuración y Migración del Backend (.NET 10)

### Paso A: Configurar la cadena de conexión sin subir secretos a Git
Abre `backend/AuthSession.slnx` en **Visual Studio Community 2026**.

Opción recomendada (**User Secrets**, no se sube a GitHub):
```powershell
cd backend/src/AuthSession.Api
dotnet user-secrets set "ConnectionStrings:cn" "Server=.\SQLEXPRESS;Database=AuthSessionDb;User Id=TU_USUARIO;Password=TU_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

También puedes copiar `appsettings.Development.json.example` a `appsettings.Development.json` (ignorado por `.gitignore`) y colocar ahí tus credenciales de SQL Server Express.

### Paso B: Ejecutar la migración en Visual Studio Community 2026
1. Abre **Herramientas -> Administrador de paquetes NuGet -> Consola del Administrador de paquetes (PMC)**.
2. Selecciona `AuthSession.Api` como *Proyecto predeterminado*.
3. Ejecuta:
   ```powershell
   Update-Database
   ```
   *(Si modificas los modelos con Data Annotations y deseas crear una nueva migración, ejecuta `Add-Migration NombreMigracion` y luego `Update-Database`.)*

Alternativa por CLI (`dotnet ef`):
```powershell
cd backend
dotnet tool install --global dotnet-ef
dotnet ef database update --project src/AuthSession.Api/AuthSession.Api.csproj
```

Alternativa manual en SSMS: ejecuta `backend/Scripts/01_CreateSchemaSqlServer.sql`.

### Paso C: Ejecutar la API y las pruebas unitarias (.NET 10)
```powershell
cd backend
dotnet test AuthSession.slnx
dotnet run --project src/AuthSession.Api/AuthSession.Api.csproj --launch-profile https
```
La API quedará activa en `https://localhost:7150`.

---

## 2. Configuración y Ejecución del Frontend (Angular 22.1.5)

```powershell
cd frontend
npm install
npm start
```
La aplicación Angular abrirá en `http://localhost:4200` usando `proxy.conf.json` para enviar `/api/*` a `https://localhost:7150` con `withCredentials: true`.

### Ejecutar pruebas unitarias de Angular (Vitest)
```powershell
cd frontend
npm test
```

---

## 3. Pruebas de API (.http y Postman)

- **Visual Studio 2026 / VS Code**: abre `backend/src/AuthSession.Api/AuthSession.Api.http` y ejecuta cada petición en orden (1. `csrf-token` -> 2. `register` -> 3. `login` -> 4. `me` -> 5. `dashboard` -> 6. `admin` -> 8. `logout`).
- **Postman**: importa `postman/AuthSession.postman_collection.json`.

---

## 4. Resumen de Criterios de Seguridad Implementados

| Criterio | Implementación |
| :--- | :--- |
| Nombre en `localStorage` | `AuthService` persiste únicamente `auth_username` en `localStorage`; jamás almacena tokens. |
| Sesión validada en backend | `SessionAuthenticationMiddleware` + `GET /api/auth/me` validan la cookie contra `UserSessions` en SQL Server. |
| Cookie `HttpOnly`, `Secure`, `SameSite` | Cookie `AuthSession.Sid` emitida por `AuthController` con `HttpOnly = true`, `Secure = true` y `SameSite` configurable. |
| Protección CSRF / XSRF | `GET /api/auth/csrf-token` emite `XSRF-TOKEN`; Angular envía `X-XSRF-TOKEN`; `CsrfValidationMiddleware` valida con comparación en tiempo constante y `IAntiforgery`. |
| Regeneración de sesión | `AuthService.LoginAsync` revoca cualquier sesión previa y emite un nuevo token CSPRNG de 256 bits guardado como hash SHA-256. |
| Códigos HTTP | `200`, `201`, `400` (validación DTO), `401` (credenciales o expiración), `403` (CSRF o rol), `429` (bloqueo tras reintentos). |
