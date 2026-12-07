# Project 1 — CEMS traceability and acceptance evidence

## Requirement status legend

- PLANNED: requirement-related implementation is scheduled.
- DEFERRED: requirement-related work has an explicit approved deferral.
- PARTIAL: only part of the required scope is implemented or supported by observed results.
- IMPLEMENTED—UNVERIFIED: implementation exists; the relevant observed check is outstanding.
- VERIFIED FOR LESSON SLICE: a bounded behavior has been observed successfully.
- FAILED: an executed check did not meet its expected result.
- BLOCKED—POLICY UNDECIDED: work requires an instructor/institution decision not yet supplied.

Use NOT EXECUTED only in the verification/evidence field for an activity that has not run.

## Requirement and acceptance records

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| UC-001–UC-008; AC-001–AC-007 | MVC controllers, Identity, EF Core models, services, and Razor views | Manual local browser run on 2026-12-07 using temporary test data: all eight UCs passed; deployed URL NOT EXECUTED | PARTIAL | Local acceptance is not evidence for the required deployed demo. Browser version and viewport were not recorded. |
| BR-AUT-001–BR-AUT-004; NFR-SEC-001 | Controller authorization, role checks, owner-scoped Event query, dual-role Organizer roster exception | Static review of protected controllers; authenticated positive/negative HTTP tests NOT EXECUTED | IMPLEMENTED—UNVERIFIED | `/Events/Registrations/{id}` requires Organizer; Administrator-only access is not granted. Administrator plus Organizer may use the explicit foreign-owner read exception. |
| NFR-SEC-002–NFR-SEC-004 | ASP.NET Core Identity password APIs, POST anti-forgery attributes, Development seed configuration | Static review: all discovered POST actions include anti-forgery validation; tracked-file/production secret audit NOT EXECUTED | IMPLEMENTED—UNVERIFIED | Seed account values are read from configuration and are not hardcoded in source. Production secret provider remains unconfigured. |
| NFR-SEC-005; AC-009 | Non-Development exception middleware, `HomeController.Error`, shared `Views/Shared/Error.cshtml` | Local Production HTTP smoke: `/Home/Error` returned 500; generic message and Events link present; exception/connection details absent | VERIFIED FOR LESSON SLICE | Production app started with a command-line-only placeholder connection string; the route did not access SQL. This does not substitute for injecting and verifying an unexpected exception through the middleware. |
| NFR-PER-001 | Public Events catalog and Details queries | Representative dataset and repeated latency measurements NOT EXECUTED | PLANNED | Required dataset: up to 500 Events and 2,000 current Registrations under the approved single-user conditions. |
| NFR-PER-002; AC-001 | Public filtered query and Admin all-status/all-owner query with count, stable order, and bounded 10/25/50 paging | Source review and build; generated SQL/observed page retrieval NOT EXECUTED | IMPLEMENTED—UNVERIFIED | Public filters are composed before Count/Skip/Take; Admin scope intentionally includes every status and owner. |
| FR-ADM-003 | `AdminController.Events`, `AdminEventsViewModel`, Admin Events view | Build succeeds; page boundaries, invalid page size, and cancellation redirect scenarios NOT EXECUTED | IMPLEMENTED—UNVERIFIED | Valid sizes are 10, 25, and 50; invalid query page size returns HTTP 400. |
| NFR-USA-001–NFR-USA-004; NFR-ACC-001–NFR-ACC-003 | Role-aware navigation, labelled search/page-size fields, semantic headings, POST confirmation actions, status feedback | Keyboard, screen-reader, and browser observations NOT EXECUTED | PLANNED | Verify in at least two current desktop browsers and laptop/mobile widths. |
| NFR-COM-001–NFR-COM-002 | Responsive project-owned CSS and MVC/Razor interface | Browser/version and viewport checks NOT EXECUTED | PLANNED | Verify at least two course-current major desktop browsers and laptop/mobile widths. |
| NFR-REL-001–NFR-REL-003; AC-005; AC-008 | SQL Server constraints, registration transaction, shared `EventWriteLock`, lifecycle writes, Participant cancellation | Seven SQL Server integration tests passed on 2026-12-07, including two Participants competing for the final place; capacity-reduction race, rollback, and restart checks NOT EXECUTED | PARTIAL | `UPDLOCK, HOLDLOCK` is SQL Server-specific; EF InMemory and SQLite do not establish this behavior. |
| AC-010 | `Tests/CampusEvents.Tests/RegistrationServiceTests.cs`; `.github/workflows/ci.yml` | `dotnet test .\CampusEvents.sln --no-restore --configuration Release`: 7 passed against isolated `CampusEvents_Tests`; CI workflow configured but not run remotely | PARTIAL | Registration-service outcomes and final-seat concurrency are covered. Controller authorization, Event lifecycle, category and role operations still need automated coverage. |
| AC-011 | Security, usability, accessibility, reliability, and compatibility controls | Static source review and build only; required interactive/runtime checks NOT EXECUTED | PARTIAL | Do not claim acceptance from compilation alone. |
| AC-012 | `artifacts/CampusEvents-Release/` Release artifact; instructor-approved deployment | `dotnet publish .\\CampusEvents.csproj -c Release -o .\\artifacts\\CampusEvents-Release` succeeded; deployment NOT EXECUTED | PARTIAL | Host, URL, database identity, migration gate, protected configuration, and live smoke evidence remain outstanding. |
| AC-013 | Root `README.md` and this traceability record | Solution build and SQL Server test commands documented; deployment command reproducibility NOT EXECUTED end-to-end | PARTIAL | Local SQL Server edition/version and approved deployment procedure remain to be confirmed. |
| Application time-zone and daylight-saving policy | `TimeProvider.GetLocalNow()` wall-clock use across catalog and write decisions | Instructor/institution decision NOT SUPPLIED | BLOCKED—POLICY UNDECIDED | Do not infer the campus zone from the development host. Define zone ID, DST ambiguity/nonexistence behavior, browser input interpretation, and verify zone availability on the deployment OS before release. |
| Privileged Organizer assignment / separation of duties | `AdminUsersController.GrantOrganizer` and `RemoveOrganizer` | Static review; governance and operational controls NOT EXECUTED | PARTIAL | An Administrator can grant Organizer to their own account, then refresh role claims by signing in again. This is authorized by the current role model, not an authorization bypass. Independent approval, provisioning, deployment, and database controls are not implemented. |

## Evidence context

Date: 2026-11-16 | Environment: Windows; .NET SDK 10.0.103; EF Core packages 10.0.15; `dotnet ef` 10.0.12; SQL Server connection configured to `localhost\\SQLEXPRESS01` (engine edition/version not verified) | Procedure: `dotnet build --no-restore`; `dotnet test`; `dotnet list package --vulnerable --include-transitive`; `dotnet ef migrations list`; `dotnet publish .\\CampusEvents.csproj -c Release -o .\\artifacts\\CampusEvents-Release`; local Production request to `/Home/Error`; Codacy Trivy analysis | Observed outcome: build and Release publication succeeded with zero warnings; test command built but discovered no test cases; no vulnerable packages reported; four migrations listed from the configured database; error route returned HTTP 500 with generic content and no detected technical details | Commit / repository reference: unavailable; workspace directory is not a Git repository.

Date: 2026-12-07 | Environment: Windows; .NET SDK 10.0.103; SQL Server `localhost\\SQLEXPRESS01`; isolated test database `CampusEvents_Tests` | Procedure: `dotnet build .\\CampusEvents.sln --configuration Release`; `dotnet test .\\CampusEvents.sln --no-restore --configuration Release`; local browser run for UC-001–UC-008; Codacy analysis and Trivy dependency scan | Observed outcome: solution build succeeded; 7 MSTest SQL Server integration tests passed, including a final-seat race; all eight UC flows passed manually on localhost using temporary users/events; the temporary records were cleaned and `CampusEvents_Tests` contains no test rows. The pre-existing `CampusEventsDb` was not used for automated tests | Commit / repository reference: not recorded.

## Pending acceptance evidence

- Run authenticated HTTP tests for Visitor, Participant, Organizer, Administrator-only, and dual-role cases, including unchanged persisted data after refusals.
- Race a final-seat registration against an Organizer capacity reduction; also test Event lifecycle/edit and Participant cancellation/edit races.
- Verify the shared error action returns HTTP 500 in a non-Development run and exposes no exception, SQL, connection, or path details.
- Measure browse and Details latency against the approved representative dataset; inspect generated SQL to confirm database-side filtering and bounded retrieval.
- Complete browser, viewport, keyboard, accessibility, validation-feedback, persistence, and restart checks; record actual browser versions and results.
- Run the CI workflow after it is pushed/enabled in GitHub Actions and record its result; this workspace change has not triggered a remote run.
- Obtain the approved campus time-zone/DST policy and deployment host, then verify database identity, backup/recovery, migration authorization, protected configuration, startup/log access, and deployed smoke workflows.
- Publish with `dotnet publish .\\CampusEvents.csproj -c Release -o .\\artifacts\\CampusEvents-Release` after the dependency and test gaps are resolved; keep `artifacts/` out of source control.