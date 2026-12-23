# AGENTS.md

Repository conventions and instructions for **tenant-issue-tracker** — a multi-tenant issue and bug tracker with strict tenant isolation, RBAC, and append-only audit logging.

## Workspace Layout & Commands

- `compose.yaml` — Local SQL Server 2022 container (reads `MSSQL_SA_PASSWORD` from gitignored `.env`; see `.env.example`).
  - Start DB: `docker compose up -d`
- `backend/` — .NET 10 solution (`TenantIssueTracker.slnx`), ASP.NET Core Web API (`Tracker.Api`), and xUnit tests (`Tracker.Tests`).
  - Build & test: `dotnet test` (from `backend/`)
- `frontend/tracker-web/` — Angular 22 standalone SPA with routing, SCSS, and Vitest.
  - Build & test: `npm run build` and `npm test` (from `frontend/tracker-web/`)

## C# / ASP.NET Core Conventions

- Target `.NET 10` with `<Nullable>enable</Nullable>` and file-scoped namespaces.
- Use controller-based Web API endpoints (`Tracker.Api/Controllers`); keep controllers thin and put business rules in application/domain services.
- Always pass `CancellationToken` through async controller actions, services, and database queries.
- Never expose EF Core entities directly in API responses or bind them from requests — use explicit request/response DTOs and return RFC 7807 `ProblemDetails` on errors.
- **Multi-tenancy**: Resolve `TenantId` from the authenticated user context, never trust an unverified client-supplied tenant ID, and enforce tenant isolation on every read and write (including global query filters plus explicit checks on mutations).
- **RBAC**: Enforce role/permission policies explicitly on endpoints; default to deny for protected routes.
- **Audit logging**: Record create/update/delete/status/role changes to an append-only audit log (include tenant ID, actor ID, action, entity type/ID, UTC timestamp, and relevant metadata).
- **Tests**: Write xUnit tests in `Tracker.Tests` for tenant isolation (cross-tenant access must be blocked), RBAC enforcement, and audit log emission.

## SQL Server / EF Core Conventions

- Run SQL Server locally via `docker compose up -d`; never commit `.env`, passwords, or connection strings with real credentials.
- Use EF Core code-first migrations and explicit `IEntityTypeConfiguration<T>` classes (avoid relying on implicit conventions for keys, lengths, precision, or delete behavior).
- Store all timestamps in UTC (`DateTimeOffset` / `datetimeoffset`).
- Index tenant-scoped tables with `TenantId` as the leading key column where appropriate, and keep foreign keys consistent within a tenant boundary.
- Treat the audit log table as strictly append-only (no `UPDATE` or `DELETE` paths in application code).
- Always use parameterized queries (EF Core LINQ or parameterized `FormattableString`); never concatenate user input into SQL.

## Angular / TypeScript Conventions

- Use Angular 22 standalone components, strict TypeScript, `inject()` for dependency injection, and signals (`signal`, `computed`, `input`, `output`) for reactive UI state.
- Follow the Angular 2025 concise file naming style already scaffolded (`*.ts`, `*.html`, `*.scss`, `*.spec.ts`) and keep styles scoped in component `.scss` files.
- Put API calls, auth state, and tenant/auth headers in dedicated services and HTTP interceptors — keep components focused on presentation and user interaction.
- Use lazy-loaded routes in `src/app/app.routes.ts` and route guards for authentication and role checks.
- Keep `npm run build` and Vitest tests (`npm test`) passing after frontend changes.
