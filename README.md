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
- EF Core runtime and design packages `10.0.15`.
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

The test project refuses any database other than `CampusEvents_Tests`, applies the project migrations, and removes only the rows created by each test. Never point it at `CampusEventsDb` or a production database. Current SQL Server integration coverage includes successful, duplicate, full, unavailable, and missing-Event registration outcomes, plus two Participants competing for the final place. A separate race between final-seat registration and Organizer capacity reduction remains to be tested. SQL Server concurrency checks must not be substituted with EF InMemory or SQLite tests.

## Continuous integration

`.github/workflows/ci.yml` runs the Release solution tests on pushes, pull requests, and manual dispatch. It starts a disposable SQL Server 2022 container with a random password, runs tests against `CampusEvents_Tests`, and removes the container even if a test fails. It does not use the Development or production database and requires no configured database secret.

## Roles, error handling, and quality checks

Protected POST actions use anti-forgery validation. The non-Development exception handler returns a neutral shared error page; authorization, not navigation visibility, controls protected operations. Administrator accounts can grant Organizer membership, including to their own account; this project does not provide independent separation-of-duties governance, so production privilege provisioning and audit controls need instructor approval.

Use the traceability record for outstanding HTTP, browser, accessibility, compatibility, performance, persistence, and concurrency verification. Record browser names/versions and viewport sizes when those checks are completed.

## Release and deployment

Publish the portable Release artifact from this directory:

```cmd
dotnet publish .\CampusEvents.csproj -c Release -o .\artifacts\CampusEvents-Release
```

The artifact is generated output and must not be committed. No instructor-approved host, production SQL Server, protected configuration procedure, migration authorization, backup policy, or operational log access procedure has been supplied yet. Do not apply production migrations or claim deployment acceptance until those are approved and recorded in `docs/Project1-Traceability.md`.