# CEMS Requirement Traceability Matrix

This working matrix is based on the provided Capstone instructions and the
requirement identifiers already recorded in
[`docs/Project1-Traceability.md`](./docs/Project1-Traceability.md). The formal
SRS was not present in the workspace; reconcile these rows against its exact
wording and identifiers before treating this matrix as final.

## Status key

- **PARTIAL — LOCAL:** observed locally, but the required deployed evidence is outstanding.
- **PARTIAL — TESTS:** some automated coverage exists; listed cases remain outstanding.
- **NOT VERIFIED:** implementation exists, but acceptance evidence is missing.
- **BLOCKED:** requires an institutional or deployment decision.

## Use cases

| Requirement | Expected behavior | Implementation | Verification evidence | Status / remaining work |
| --- | --- | --- | --- | --- |
| UC-001 | Visitor searches by name, filters by category, changes 10/25/50 page size, and opens Event Details. | `EventsController.Index` / `Details`; Events views. | Manual local browser check, 2026-12-07. | **PARTIAL — LOCAL:** rerun on the deployed URL and record browser/version and viewport. |
| UC-002 | Visitor registers, logs in, reaches Participant Area, and logs out. | `AccountController`; `ParticipantController`; shared layout. | Manual local browser check, 2026-12-07. | **PARTIAL — LOCAL:** rerun on the deployed URL. |
| UC-003 | Participant registers for an eligible Event and sees remaining capacity decrease. | `RegistrationsController.Register`; `RegistrationService`; Event Details. | Manual local check: capacity 2 → 1. Automated SQL Server tests cover successful registration. | **PARTIAL — LOCAL:** add deployed evidence and HTTP/controller coverage. |
| UC-004 | Participant views My Registrations, cancels, and sees released capacity. | `RegistrationsController.Mine` / `Cancel`. | Manual local check: capacity returned from 1 → 2. | **PARTIAL — LOCAL:** add deployed evidence and automated cancellation coverage. |
| UC-005 | Organizer creates a Draft, publishes, edits, cancels, and deletes an eligible Draft. | `EventsController` lifecycle actions and Manage views. | Manual local browser check, 2026-12-07. | **PARTIAL — LOCAL:** add deployed evidence and automated lifecycle coverage. |
| UC-006 | Organizer views Participants, current count, and remaining capacity. | `EventsController.Registrations`; roster view. | Manual local check: one Participant, count 1, remaining capacity 1. | **PARTIAL — LOCAL:** add deployed evidence and authorization tests. |
| UC-007 | Administrator grants/removes Organizer access and creates/edits/deletes a Category. | `AdminUsersController`; `AdminCategoriesController` and views. | Manual local browser check, 2026-12-07. | **PARTIAL — LOCAL:** add deployed evidence and automated role/category coverage. |
| UC-008 | Administrator views all Events, pages results, and cancels an eligible Published Event. | `AdminController.Events` / `CancelEvent`; Admin views. | Manual local check: two pages at page size 10 and cancellation succeeded. | **PARTIAL — LOCAL:** add deployed evidence and automated paging/authorization coverage. |

## Cross-cutting acceptance requirements

| Requirement | Implementation / test | Verification evidence | Status / remaining work |
| --- | --- | --- | --- |
| AC-010 — automated regression tests | `Tests/CampusEvents.Tests/RegistrationServiceTests.cs`; MSTest against SQL Server; CI workflow in `.github/workflows/ci.yml`. | Seven tests passed locally against `CampusEvents_Tests`, 2026-12-07; GitHub Actions run NOT EXECUTED. | **PARTIAL — TESTS:** add controller authorization, Participant cancellation, Organizer lifecycle, Admin operations, and registration-versus-capacity-reduction race coverage; run CI after pushing/enabling Actions. |
| NFR-REL / AC-005 / AC-008 — registration consistency | SQL Server `UPDLOCK, HOLDLOCK`, unique registration index, transaction in `RegistrationService`. | Final-seat race passed: exactly one registration succeeded and one was refused as Full. | **PARTIAL — TESTS:** test a final-seat registration racing an Organizer capacity reduction, plus persistence/restart behavior. |
| BR-AUT / NFR-SEC — authorization and data protection | Role checks, owner-scoped Event queries, Identity password APIs, anti-forgery validation. | Static review and successful local role workflows. | **NOT VERIFIED:** automate positive/negative authorization HTTP checks, audit tracked secrets, and test unchanged persisted state after refusals. |
| AC-009 — safe unexpected-error response | Non-Development exception handling and neutral shared error page. | Earlier local `/Home/Error` smoke returned a generic 500 page. | **NOT VERIFIED:** inject an unexpected exception through middleware and verify response and logs disclose no sensitive details. |
| NFR-PER — performance | Filtered, ordered, paginated catalog and Admin Event queries. | Local SQL showed filtering and bounded paging. | **NOT VERIFIED:** measure latency with the specified representative dataset and record results. |
| NFR-USA / NFR-ACC / NFR-COM — usability, accessibility, compatibility | Semantic headings, labels, responsive styling, role-aware navigation. | Source review only. | **NOT VERIFIED:** keyboard/screen-reader checks, two current desktop browsers, and laptop/mobile viewports. |
| AC-012 — release and deployment | Release publish command is documented in `README.md`. | Local publish was recorded previously; no approved live host or URL is recorded. | **BLOCKED:** obtain host, database, secret, migration, backup, operations, and campus time-zone/DST approvals; deploy and smoke-test. |
| AC-013 — reproducible documentation | `README.md`, this matrix, and detailed traceability record. | Local restore/build/test commands documented. | **PARTIAL:** verify from a clean clone and include the approved working deployment URL. |
| Submission videos and links | Demo video (5–7 min) and code walkthrough (10–15 min). | Not recorded. | **NOT VERIFIED:** record on the deployed URL, show face during walkthrough, add and review captions, and test public/unlisted links in a private browser. |
