# Sorghum website and content dashboard

A full-stack starting implementation for Sorghum's public company website and staff dashboard:

- `web/` — Next.js App Router, TypeScript, Tailwind CSS.
- `api/Api` — ASP.NET Core Web API, .NET 10, Identity, cookie-carried JWT.
- `api/Domain`, `api/Application`, `api/Infrastructure` — domain entities, validation, EF Core/SQL Server.
- `api/Infrastructure/Migrations` — code-first SQL Server schema.
- `tests/Api.Tests` — API integration tests.
- `database/seed.sql` — optional sample-content seed; Identity accounts are created by the API.

## Run locally with Docker Compose

Requirements: Docker Desktop (Windows) or Docker Engine + Compose (Linux), with Linux containers enabled.

1. Copy `.env.example` to `.env`. On PowerShell:

   ```powershell
   Copy-Item .env.example .env
   notepad .env
   ```

2. Set strong, unique values for `SQL_SERVER_PASSWORD`, `JWT_SECRET`, and `ADMIN_SEED_PASSWORD`. For a JWT signing secret, generate at least 48 random bytes:

   ```powershell
   $bytes = New-Object byte[] 64
   $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
   $rng.GetBytes($bytes)
   [Convert]::ToBase64String($bytes)
   ```

   Put the result in `JWT_SECRET`. Set a strong temporary admin password in `ADMIN_SEED_PASSWORD`. Never commit `.env` or use development values in production.

3. Start the stack from the repository root:

   ```powershell
   docker compose up --build
   ```

   SQL Server starts first. On API startup, EF Core applies pending migrations, creates the `SuperAdmin`, `ContentEditor`, and `Sales` roles, seeds sample content, and creates the first Super Admin from `ADMIN_SEED_EMAIL` and `ADMIN_SEED_PASSWORD`. The first login must change that password.

4. Open <http://localhost:3000>. The public website uses database content. Open <http://localhost:3000/admin/login> for staff.

5. To stop the services, run `docker compose down`. Persistent SQL data and uploaded images are in named volumes. To remove database data, explicitly remove the `sorghum-sql-data` volume after backing up anything important.

### Change the business WhatsApp number

Sign in as a Super Admin or Content Editor, open **Company profile**, enter the business number with its country code (digits are recommended), and save. Public contact links and the enquiry handoff use this value. The number is public by design; no admin credentials are sent to the browser. The Compose `COMPANY_WHATSAPP_NUMBER` value is only an initial seed value.

### Optional SQL sample seed

The API seeds sample content automatically when the company table is empty. To seed manually, apply the migration, then execute `database/seed.sql` against the `Sorghum` database. The SQL script is idempotent and only inserts sample content when the `Companies` table is empty. It intentionally does not insert a password hash or admin account; the API creates that account securely through ASP.NET Core Identity.

## Run tests

With the .NET 10 SDK:

```powershell
dotnet test Sorghum.sln
```

The tests use EF Core's in-memory provider and do not require Docker or SQL Server. They cover enquiry validation/persistence and the Sales-role status-change/audit workflow.

## Run services without Compose

Install the .NET 10 SDK, Node.js 24+, npm, and SQL Server. Create the database, then from PowerShell set the API environment:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost,1433;Database=Sorghum;User Id=sa;Password=<your-local-password>;TrustServerCertificate=True;Encrypt=False"
$env:Jwt__Issuer = "Sorghum"
$env:Jwt__Audience = "Sorghum.Web"
$env:Jwt__Secret = "<random value of at least 32 bytes>"
$env:AdminSeed__Email = "admin@sorghum.local"
$env:AdminSeed__Password = "<strong temporary password>"
$env:WebOrigin = "http://localhost:3000"
dotnet run --project api\Api\Sorghum.Api.csproj
```

The API applies EF migrations during startup. In a separate terminal:

```powershell
Set-Location web
Copy-Item .env.example .env.local
npm ci
npm run dev
```

Set `API_URL` and `NEXT_PUBLIC_API_URL` to the API's actual local URL in `web/.env.local` (the default API launch profile uses port `5283`). The browser-facing URL must be reachable from the browser; `API_URL` is used by Next.js server rendering.

To create a migration after changing entities:

```powershell
dotnet ef migrations add <MigrationName> --project api\Infrastructure\Sorghum.Infrastructure.csproj --startup-project api\Api\Sorghum.Api.csproj --output-dir Migrations
```

## Admin roles and password recovery

- **Super Admin** — company and all website content, products, enquiries, audit log, and staff accounts.
- **Content Editor** — company profile and website content, products, and categories; no user management or enquiry access.
- **Sales** — dashboard and enquiry viewing, notes, status updates, and CSV export.

The initial password must be changed on first login. Forgot-password email requires SMTP variables (`SMTP_HOST`, `SMTP_PORT`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `SMTP_FROM`). Without SMTP configuration, the screen reports that password reset is unavailable; a Super Admin can still manage staff accounts.

## Configuration and deployment

Configuration is supplied through environment variables; do not place secrets in `appsettings.json`. `.env.example`, `api/.env.example`, and `web/.env.example` show the supported settings. Swagger/OpenAPI JSON is available only in the Development environment. Uploads are optimized as WebP and stored in the `sorghum-uploads` volume behind `IImageStorage`.

### Windows Server

1. Install Docker Desktop with the Linux container backend (or run the Linux containers on a Linux VM) and enable automatic security updates.
2. Deploy the repository to a protected directory, create a production `.env`, generate unique SQL and JWT secrets, set a real Super Admin email/password, a production `WEB_ORIGIN` and site/API URLs, and configure SMTP for password resets.
3. Set `ASPNETCORE_ENVIRONMENT=Production`. Build and start with `docker compose up --build -d`.
4. Put IIS with a maintained reverse-proxy module or another supported reverse proxy in front of the web and API services. Configure a valid TLS certificate, redirect HTTP to HTTPS, and forward `X-Forwarded-Proto`. Set `TRUSTED_PROXY_IP` to the proxy address seen by the API so forwarded headers are trusted. Only expose HTTPS publicly; restrict SQL Server and the API's internal port with firewall rules. Do not expose SQL Server to the public internet.
5. Back up SQL Server data and the upload volume independently; test restore procedures before production use.

### Linux VPS

1. Install Docker Engine and the Compose plugin. Create a non-root deployment user and firewall only the required web/TLS ports.
2. Clone/deploy the repository, create a restricted `.env` with production secrets, allowed website origin, SMTP configuration and public canonical URLs. Set `ASPNETCORE_ENVIRONMENT=Production`.
3. Terminate TLS at Caddy, nginx, Traefik or another maintained reverse proxy. Forward the original HTTPS scheme to the API and set `TRUSTED_PROXY_IP` to the proxy address seen by the API. Keep ports `1433` and `8080` private to the host/container network.
4. Start with `docker compose up --build -d`, verify `/` and `/api/public/company` through the HTTPS domain, then change the temporary Super Admin password.
5. Enable encrypted off-host backups for the SQL and upload volumes, rotate secrets through the deployment environment, and monitor container logs and disk space.

Set `WEB_ORIGIN` to the exact public website origin. Set `NEXT_PUBLIC_SITE_URL` and `NEXT_PUBLIC_API_URL` to browser-reachable HTTPS URLs before building the web image. `API_URL` remains the internal API service URL used for server-side requests.

## Important content note

The database starts with unpublished example products and placeholder business details. Replace them with approved company information and regulator-approved product label text before publishing. The website does not make pesticide-use recommendations.
