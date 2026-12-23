# Tenant Issue Tracker

[![CI](https://github.com/shakes115/tenant-issue-tracker/actions/workflows/ci.yml/badge.svg)](https://github.com/shakes115/tenant-issue-tracker/actions/workflows/ci.yml)

A multi-tenant issue and bug tracker built with **ASP.NET Core (.NET 10)**, **Entity Framework Core**, **SQL Server 2022**, and **Angular 22**. Every request is authenticated with a signed JWT scoped to a single tenant and role, database queries enforce strict tenant isolation automatically at the ORM layer, and security-sensitive mutations are recorded in an append-only audit trail.

## Security Controls Implemented

- **Fail-closed tenant isolation (`HasQueryFilter`)**: `TrackerDbContext` applies `_tenantContext.TenantId != null && entity.TenantId == _tenantContext.TenantId` to `Users`, `Issues`, and `AuditLogs`. If no authenticated tenant context is present, queries return `0` rows instead of failing open.
- **Signed JWT authentication (`JwtTenantContext`)**: `POST /api/auth/login` verifies passwords with ASP.NET Core's `PasswordHasher<User>` and mints short-lived (60-minute) HMAC-SHA256 JWTs containing `ClaimTypes.NameIdentifier`, `tenant_id`, `ClaimTypes.Email`, and `ClaimTypes.Role`. `TenantId` is read strictly from the verified JWT claim—never from client headers or request bodies.
- **Server-side RBAC**: Protected controllers enforce `[Authorize]` and explicit role attributes:
  - `Reporter`: read own-tenant issues (`GET /api/issues`, `GET /api/issues/{id}`) and create issues (`POST /api/issues`).
  - `Maintainer`: Reporter permissions plus updating issue statuses (`PATCH /api/issues/{id}/status`).
  - `Admin`: Maintainer permissions plus listing own-tenant users (`GET /api/users`), changing user roles (`PATCH /api/users/{id}/role`), and reading own-tenant audit logs (`GET /api/audit-logs`, capped at 100 rows per page).
- **Append-only `AuditLogs` guard & atomic logging**: `TrackerDbContext` overrides `SaveChanges` and `SaveChangesAsync` to throw `InvalidOperationException` if any `AuditLog` entity is `Modified` or `Deleted`. `AuditLogger` stages `IssueStatusChanged` and `UserRoleChanged` rows in the same `SaveChangesAsync` transaction as the mutation (so business changes and audit entries commit or roll back together), and `AuthController` records `LoginFailed` attempts without storing passwords or tokens.
- **DTO input hardening**: Controllers bind exclusively to record contracts in `Tracker.Api.Contracts` (`CreateIssueRequest`, `UpdateIssueStatusRequest`, `UpdateUserRoleRequest`) with Data Annotations length bounds (`3–120` title, `5–2000` description) and regex allow-lists (`Open|InProgress|Closed`, `Admin|Maintainer|Reporter`), blocking mass assignment and rejecting invalid payloads with `400 Bad Request`.
- **Rate limiting (`429 Too Many Requests`)**: Built-in ASP.NET Core fixed-window limiters protect login (`auth`: 5 requests/minute per IP) and API endpoints (`api`: 60 requests/minute per `tenant_id`).

## Architecture Notes

- **Why `.IgnoreQueryFilters()` appears only in `POST /api/auth/login` (and dev seeding)**: At login time, the caller does not have a JWT yet, so `JwtTenantContext.TenantId` is `null` and filtered queries return zero rows. `AuthController.Login` immediately constrains the lookup with `u.TenantId == request.TenantId && u.Email == normalizedEmail`, requires a valid password hash match before returning anything, and responds with a generic `401 Unauthorized` on any mismatch. Using `.IgnoreQueryFilters()` inside authenticated endpoints is avoided because a single missed `Where(x => x.TenantId == ...)` would leak or mutate another tenant's data.
- **Why cross-tenant IDs return `404 Not Found` instead of `403 Forbidden`**: Returning `403` when Tenant A requests an issue or user ID owned by Tenant B leaks the fact that the ID exists in another company's workspace. Because `HasQueryFilter` scopes lookups to the caller's tenant, cross-tenant IDs resolve as missing and return `404 Not Found`.

## Local Quickstart

**Prerequisites**: Docker, [.NET 10 SDK](https://dotnet.microsoft.com/download) + `dotnet-ef` (`dotnet tool install --global dotnet-ef`), and Node.js 22 LTS.

### 1. Start SQL Server in Docker

```bash
cp .env.example .env
# Edit .env if you want to customize MSSQL_SA_PASSWORD
docker compose up -d
```

### 2. Configure API User Secrets and apply migrations

```bash
cd backend/Tracker.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=TenantIssueTracker;User Id=sa;Password=YOUR_ENV_PASSWORD;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:Issuer" "TenantIssueTracker"
dotnet user-secrets set "Jwt:Audience" "TenantIssueTracker.Web"
dotnet user-secrets set "Jwt:SigningKey" "REPLACE_WITH_A_RANDOM_48_CHAR_SECRET_KEY_HERE"

dotnet ef database update
dotnet run
```

The API listens on `http://localhost:5177` with interactive Swagger UI (including HTTP Bearer **Authorize**) at `http://localhost:5177/swagger`.

### 3. Run the Angular dashboard

In a second terminal:

```bash
cd frontend/tracker-web
npm ci
npx ng serve --proxy-config proxy.conf.json
```

Open `http://localhost:4200` and use the **Demo Accounts** quick-fill box (or sign in manually with password `DemoPass123!`):

| Account | Tenant ID | Email | Role |
| --- | --- | --- | --- |
| Tenant A (Acme Corp) | `11111111-1111-1111-1111-111111111111` | `admin@acme.test` | `Admin` |
| Tenant A (Acme Corp) | `11111111-1111-1111-1111-111111111111` | `maintainer@acme.test` | `Maintainer` |
| Tenant A (Acme Corp) | `11111111-1111-1111-1111-111111111111` | `reporter@acme.test` | `Reporter` |
| Tenant B (Globex Inc) | `22222222-2222-2222-2222-222222222222` | `admin@globex.test` | `Admin` |

### 4. Run automated tests

```bash
# Backend xUnit unit + WebApplicationFactory security integration tests
cd backend
dotnet test

# Frontend Angular production build + Vitest specs
cd ../frontend/tracker-web
npm run build
npx ng test --watch=false
```

## Screenshots

### Login & Demo Account Switcher (`/login`)
![Login screen with Demo Accounts quick-fill box](docs/screenshots/login.png)

### Tenant A Issue Queue (`/issues`)
![Tenant A issue queue with status filters, New Issue form, and role-aware status dropdowns](docs/screenshots/issues.png)

### Admin Append-Only Audit Logs (`/audit-logs`)
![Admin audit log table showing IssueStatusChanged, UserRoleChanged, and LoginFailed events](docs/screenshots/audit-logs.png)
