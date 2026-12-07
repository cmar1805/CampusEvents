# Campus Events Management System (CEMS)

CEMS is an ASP.NET Core MVC/Razor application using ASP.NET Core Identity, EF Core, and SQL Server.

## Repository layout

- `CampusEvents.csproj`: the application project (`net10.0`).
- `Controllers/`, `Models/`, `Data/`, `Services/`, and `ViewModels/`: application code.
- `Migrations/`: EF Core SQL Server migrations.
- `Views/` and `wwwroot/`: Razor pages and project-owned CSS.
- `docs/Project1-Traceability.md`: requirement status and acceptance evidence.

There is currently no solution file or automated test project in this repository.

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

```cmd
dotnet build .\CampusEvents.csproj
dotnet test
```

`dotnet test` currently builds the application but discovers no test cases because no test project is present. Do not treat that command's successful build as regression-test evidence. The two pending final-seat checks are: race two Participants for the one remaining place and confirm exactly one succeeds; race a final-seat registration against an Organizer capacity reduction and confirm the committed registration count never exceeds the committed capacity. These SQL Server concurrency checks must not be substituted with EF in-memory or SQLite tests.

## Roles, error handling, and quality checks

Protected POST actions use anti-forgery validation. The non-Development exception handler returns a neutral shared error page; authorization, not navigation visibility, controls protected operations. Administrator accounts can grant Organizer membership, including to their own account; this project does not provide independent separation-of-duties governance, so production privilege provisioning and audit controls need instructor approval.

Use the traceability record for outstanding HTTP, browser, accessibility, compatibility, performance, persistence, and concurrency verification. Record browser names/versions and viewport sizes when those checks are completed.

## Release and deployment

Publish the portable Release artifact from this directory:

```cmd
dotnet publish .\CampusEvents.csproj -c Release -o .\artifacts\CampusEvents-Release
```

The artifact is generated output and must not be committed. No instructor-approved host, production SQL Server, protected configuration procedure, migration authorization, backup policy, or operational log access procedure has been supplied yet. Do not apply production migrations or claim deployment acceptance until those are approved and recorded in `docs/Project1-Traceability.md`.