# Campus Events Management System (CEMS)

CEMS is an ASP.NET Core MVC/Razor application using ASP.NET Core Identity, EF Core, and SQL Server.

## Repository layout

- `CampusEvents.sln`: application and test solution.
- `CampusEvents.csproj`: the application project (`net10.0`).
- `Tests/CampusEvents.Tests/`: MSTest integration tests.
- `RTM.MD`: capstone requirement matrix and evidence summary.
- `Controllers/`, `Models/`, `Data/`, `Services/`, and `ViewModels/`: application code.
- `Migrations/`: EF Core SQL Server migrations.
- `Views/` and `wwwroot/`: Razor pages and project-owned CSS.
- `docs/Project1-Traceability.md`: requirement status and acceptance evidence.

## Prerequisites and Development configuration

Verified in the current development environment:

- .NET SDK `10.0.103`; target framework `net10.0`.
- EF Core runtime and design packages `10.0.16`.
- `dotnet ef` CLI `10.0.12` (same major/minor line as the project).
- The Development connection string targets `localhost\SQLEXPRESS01`. The installed SQL Server edition and engine version have not been verified.

`CampusEvents.csproj` already has a `UserSecretsId`. From this directory, set the connection string and Development seed accounts in user secrets; replace the example connection string with an isolated Development database you control:

```cmd
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\SQLEXPRESS01;Database=CampusEventsDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true" --project .
dotnet user-secrets set "SeedAccounts:Organizer:Email" "organizer@example.test" --project .
dotnet user-secrets set "SeedAccounts:Organizer:Password" "replace-with-a-local-development-password" --project .
dotnet user-secrets set "SeedAccounts:Administrator:Email" "administrator@example.test" --project .
dotnet user-secrets set "SeedAccounts:Administrator:Password" "replace-with-a-local-development-password" --project .
```

User secrets are for local Development only. Supply production connection strings and credentials through the approved host's protected configuration, never committed files. The application reads `ConnectionStrings:DefaultConnection`; the environment-variable key is `ConnectionStrings__DefaultConnection`.

## Database and application

Before applying migrations, verify the server and database identity and use an isolated Development database. Do not drop/recreate a database or use `EnsureCreated` as a migration substitute.

```cmd
dotnet ef migrations list
dotnet ef database update
dotnet run
```

Stop the app with Ctrl+C. Event schedules currently use the application host's local wall-clock time; the instructor/institution-approved time zone and daylight-saving policy are still required before deployment.

## Build and tests

Restore and build the full solution:

```powershell
dotnet restore .\CampusEvents.sln
dotnet build .\CampusEvents.sln
```

The integration tests require an isolated SQL Server database. Set `CEMS_TEST_CONNECTION` for the current PowerShell session, then run:

```powershell
$env:CEMS_TEST_CONNECTION = "Server=localhost\SQLEXPRESS01;Database=CampusEvents_Tests;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
dotnet test .\CampusEvents.sln --configuration Release
```

The test project refuses any database other than `CampusEvents_Tests` and applies the project migrations. It cleans up the temporary users, events, categories, and registrations created by each test; shared Identity role rows may remain in this isolated test database. Never point it at `CampusEventsDb` or a production database. The suite currently has 17 tests: nine SQL Server registration-service tests (including final-seat, capacity-reduction, and registration-versus-event-cancellation races); seven HTTP tests for roles, event ownership, own-versus-foreign cancellation, unchanged data after refusal, generic exception responses, and persistence after an application-host restart; and one isolated catalog probe. The probe creates 500 published Events and 2,000 current Registrations, then checks search, category filtering, and 10/25-item paging. All fixtures are isolated to the test database and cleaned up. The HTTP authentication headers and unexpected-error route exist only in the test host. The local performance results are exploratory and do not replace measurements under the instructor-approved conditions. SQL Server concurrency checks must not be substituted with EF InMemory or SQLite tests.

## Continuous integration

`.github/workflows/ci.yml` runs the Release solution tests on pushes, pull requests, and manual dispatch. It starts a disposable SQL Server 2022 container with a random password, runs tests against `CampusEvents_Tests`, and removes the container even if a test fails. It does not use the Development or production database and requires no configured database secret.

## Roles, error handling, and quality checks

Protected POST actions use anti-forgery validation. The non-Development exception handler returns a neutral shared error page; authorization, not navigation visibility, controls protected operations. Administrator accounts can grant Organizer membership, including to their own account; this project does not provide independent separation-of-duties governance, so production privilege provisioning and audit controls need instructor approval.

Use the traceability record for outstanding HTTP, browser, accessibility, compatibility, performance, persistence, and concurrency verification. GitHub Actions CI run 8 passed for the local probe and HTTP test changes in commit `c749d7a` ([run](https://github.com/cmar1805/CampusEvents/actions/runs/48663907182)). A limited UI smoke check used the VS Code embedded browser (Chrome 150.0.7871.250; Electron 43.8.13): the deployed Events page with one published event, and local Events/Register/Login pages, showed no horizontal overflow at requested widths 320, 390, 768, and 1280. Keyboard Tab reached the catalog controls and account form fields/buttons. Full keyboard and screen-reader testing and a second browser remain outstanding.

## Release and deployment

### Railway manual deployment

`Dockerfile` builds the `net10.0` app in a Linux container and listens on Railway's `PORT`. The app processes Railway's forwarded HTTPS headers when `RAILWAY_PUBLIC_DOMAIN` is present. Railway builds from the local directory; Docker and GitHub Actions are not required on the workstation.

The Railway Free plan currently includes $5 of monthly usage credit, has a 0.5 GB per-service memory limit, and may sleep an idle service. Check current usage and limits before relying on the URL for a live demo.

1. Install the Railway CLI, sign in with `railway login`, and link the project, environment, and service from this repository directory.
2. In Railway Variables, set `ConnectionStrings__DefaultConnection` to the current Somee SQL Server connection string. Never put it in a repository file or shell command.
3. Deploy the local source with `railway up`; Railway detects the root `Dockerfile`. Generate a Railway-provided domain and verify HTTPS.

Live demo: <https://incredible-embrace-production.up.railway.app>

### GitHub Actions continuous deployment

`.github/workflows/cd.yml` deploys manually to the Railway production service and requires an explicit confirmation input; pushes do not deploy automatically. Add a Railway project token as the repository Actions secret `RAILWAY_TOKEN` (Settings → Secrets and variables → Actions). Never put the token in the workflow, source files, or chat. Run the CI workflow successfully before manually dispatching CD with the confirmation enabled, then verify the live URL above.

Verified release evidence: CI run 2 passed on commit `dcdfe5b` ([run 48227187588](https://github.com/cmar1805/CampusEvents/actions/runs/48227187588)); CI run 5 passed on commit `89a7174` ([run 48654376531](https://github.com/cmar1805/CampusEvents/actions/runs/48654376531)), and CI run 6 passed on the documentation commit `f2af327` ([run 48655307415](https://github.com/cmar1805/CampusEvents/actions/runs/48655307415)). CD run 4 passed by manual dispatch ([run 48234877200](https://github.com/cmar1805/CampusEvents/actions/runs/48234877200)); CD run 5 deployed commit `659ae4a` ([run 48648454153](https://github.com/cmar1805/CampusEvents/actions/runs/48648454153)). After deployment, the public home and Events routes returned HTTP 200, and the homepage showed the updated hero headline. A clean clone of `89a7174` restored and built in Release with zero warnings/errors; all 8 SQL Server integration tests passed when `CEMS_TEST_CONNECTION` was set to the isolated `CampusEvents_Tests` database.

Local validation of the test changes published in commit `c749d7a`: Release build succeeded with zero warnings/errors, and all 17 tests passed against the isolated `CampusEvents_Tests` database. CI run 8 also passed for that commit ([run](https://github.com/cmar1805/CampusEvents/actions/runs/48663907182)). The probe used 500 published Events and 2,000 current Registrations; in one local run, Browse median/p95 was 6.7/13.3 ms and Details median/p95 was 3.3/9.9 ms across 10 sequential requests per route after warm-up. These exploratory local measurements are below the SRS's approximate two-second target, but they are not an acceptance result because the instructor-approved measurement environment and conditions have not been confirmed.

Production seeding is disabled by default. To initialize demo categories, events, and the Administrator and Organizer accounts, explicitly set `SeedData__Enabled=true` and all four `SeedAccounts__Administrator__Email`, `SeedAccounts__Administrator__Password`, `SeedAccounts__Organizer__Email`, and `SeedAccounts__Organizer__Password` variables in Railway, then deploy once. The app fails startup if seeding is enabled without all four account settings. After confirming the seed completed, remove the seed-account variables and set `SeedData__Enabled=false`, then redeploy. Use unique strong passwords and do not share them. This seeding does not run database migrations.

The database remains on Somee; production migrations were already applied there, and deployments must not apply them automatically. The Railway HTTPS site has served the public home and Events pages, and all eight UC flows were manually verified on 2026-12-08. A one-time production seed was run using protected Railway Variables; seeding is now disabled, the temporary seed-account variables were removed, and the service was redeployed. One Participant registration remains on `Library Research Night`; `Career Networking Lunch` and the `UC005` test event are cancelled. Temporary pagination drafts and the temporary Category were removed. The current public catalog therefore has one published upcoming event.

To publish a framework-dependent Release artifact locally, use:

```cmd
dotnet publish .\CampusEvents.csproj -c Release -o .\artifacts\CampusEvents-Release
```

Generated artifacts must not be committed. The Somee website attempt returned HTTP 500.30 and is not accepted as a deployment. Railway is the active deployment; keep production credentials in Railway's protected Variables and do not apply production migrations automatically.