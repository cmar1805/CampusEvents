# CEMS Requirement Traceability Matrix

This matrix maps the numbered requirements in the authoritative **Campus
Events Management System SRS v1.3.0** (Lesson 00, revision 2026-09-26) to
implementation and observed evidence. A mapped requirement is not automatically
a passing requirement; incomplete verification is recorded explicitly.
Detailed evidence and environment notes are in
[`docs/Project1-Traceability.md`](./docs/Project1-Traceability.md).
The inventory below covers all 8 use cases, 44 functional requirements, 22
business rules, 19 non-functional requirements, and 13 acceptance criteria
listed in that SRS. It supplements Section 13 of the SRS, whose table contains
only the planned `FR-SRH-009` entry.

## Status key

- **VERIFIED FOR LESSON SLICE:** the bounded manual scenario passed; this does not imply full acceptance of related edge cases or NFRs.
- **PARTIAL:** implementation or some evidence exists, but required scenarios, automation, or measurements remain outstanding.
- **PARTIAL — TESTS:** some automated coverage exists; listed cases remain outstanding.
- **NOT VERIFIED:** implementation exists, but acceptance evidence is missing.
- **BLOCKED:** requires an institutional or deployment decision.

## Use cases

| Requirement | Expected behavior | Implementation | Verification evidence | Status / remaining work |
| --- | --- | --- | --- | --- |
| UC-001 | Visitor searches by name, filters by category, changes 10/25/50 page size, and opens Event Details. | `EventsController.Index` / `Details`; Events views. | Manual deployed-browser check, 2026-12-08. | **PARTIAL — DEPLOYED:** record browser/version and viewport, and include the deployed run in the demo video. |
| UC-002 | Visitor registers, logs in, reaches Participant Area, and logs out. | `AccountController`; `ParticipantController`; shared layout. | Manual deployed-browser check, 2026-12-08. | **PARTIAL — DEPLOYED:** include the deployed run in the demo video. |
| UC-003 | Participant registers for an eligible Event and sees remaining capacity decrease. | `RegistrationsController.Register`; `RegistrationService`; Event Details. | Manual deployed check, 2026-12-08: capacity 60 → 59. Automated SQL Server tests cover successful registration. | **PARTIAL — DEPLOYED:** add HTTP/controller coverage and include the deployed run in the demo. |
| UC-004 | Participant views My Registrations, cancels, and sees released capacity. | `RegistrationsController.Mine` / `Cancel`. | Manual deployed check, 2026-12-08: capacity returned from 59 → 60. Local HTTP test: own cancellation succeeds; another Participant's cancellation is rejected and leaves both registrations unchanged. | **VERIFIED FOR LESSON SLICE:** broader cancellation/race and recovery cases remain in the NFR evidence. |
| UC-005 | Organizer creates a Draft, publishes, edits, cancels, and deletes an eligible Draft. | `EventsController` lifecycle actions and Manage views. | Manual deployed-browser check, 2026-12-08. | **PARTIAL — DEPLOYED:** add automated lifecycle coverage and include the deployed run in the demo. |
| UC-006 | Organizer views Participants, current count, and remaining capacity. | `EventsController.Registrations`; roster view. | Manual deployed-browser check, 2026-12-08: one Participant and 59 remaining. Local HTTP tests allow the owner, reject a foreign Organizer, reject Administrator-only access, and allow the explicit Administrator-plus-Organizer exception. | **VERIFIED FOR LESSON SLICE:** additional roster data and broader role workflows remain outside this bounded check. |
| UC-007 | Administrator grants/removes Organizer access and creates/edits/deletes a Category. | `AdminUsersController`; `AdminCategoriesController` and views. | Manual deployed-browser check, 2026-12-08. | **PARTIAL — DEPLOYED:** add automated role/category coverage and include the deployed run in the demo. |
| UC-008 | Administrator views all Events, pages results, and cancels an eligible Published Event. | `AdminController.Events` / `CancelEvent`; Admin views. | Manual deployed-browser check, 2026-12-08: Next/Previous across two pages and cancellation succeeded. | **PARTIAL — DEPLOYED:** add automated paging/authorization coverage and include the deployed run in the demo. |

## Functional requirements

| Requirement IDs | Expected behavior | Implementation | Verification evidence | Status / remaining work |
| --- | --- | --- | --- | --- |
| FR-ACC-001–FR-ACC-007 | Account registration, authentication, logout, and access to protected capabilities. | ASP.NET Core Identity; `AccountController`; participant and organizer authorization. | UC-002 passed manually on the deployed service. Local HTTP tests exercise Administrator/Organizer restrictions and ownership boundaries. | **PARTIAL:** automate account form/session workflows and complete the role/action matrix. |
| FR-SRH-001–FR-SRH-009 | Public event browsing, details, search, category filtering, ordering, and pagination. | `EventsController.Index` / `Details`, `EventSearchViewModel`, and Events views. | UC-001 passed manually on the deployed service. The local probe returns 10 of 500 events, 25 of 500 on page 2, and one matching search result. | **PARTIAL:** verify page boundaries, empty results, retained filters, generated SQL, and approved-environment performance. |
| FR-EVT-001–FR-EVT-011 | Organizer-owned event creation, validation, editing, publication, cancellation, and eligible deletion. | `EventsController`, Event models, and event write/lifecycle logic. | UC-005 passed manually on the deployed service. | **PARTIAL:** automate lifecycle, ownership, validation, and transition-rule checks. |
| FR-REG-001–FR-REG-010 | Eligible event registration, capacity and duplicate handling, own-registration review/cancellation, and organizer roster. | `RegistrationsController`, `RegistrationService`, registration models, and roster view. | UC-003, UC-004, and UC-006 passed manually; nine SQL Server service tests and HTTP cancellation/roster authorization tests passed locally. | **PARTIAL:** cover remaining controller workflows and verify other lifecycle race cases. |
| FR-ADM-001–FR-ADM-007 | Administrative event oversight, organizer access, and category management. | `AdminController`, `AdminUsersController`, `AdminCategoriesController`, and Admin views. | UC-007 and UC-008 passed manually on the deployed service. | **PARTIAL:** automate role, category, paging, and cancellation authorization checks. |

## Business rules

| Requirement IDs | Expected rule | Implementation | Verification evidence | Status / remaining work |
| --- | --- | --- | --- | --- |
| BR-AUT-001–BR-AUT-004 | Authentication, event ownership, administrator-only capabilities, and server-side authorization. | Identity, role/ownership checks, and protected controller actions. | Seven local HTTP tests cover required roles, owner/foreign-owner event access, roster role boundaries, own/foreign cancellation, and unchanged persisted state after a rejected cancellation. | **PARTIAL:** expand coverage to remaining administrative actions and run the suite in remote CI. |
| BR-CAT-001–BR-CAT-002 | Category uniqueness and category-use/deletion constraints. | Category validation and relational constraints in category administration. | Category create/edit/delete scenarios passed in UC-007. | **PARTIAL:** automate duplicate-name and in-use category cases. |
| BR-EVT-001–BR-EVT-010 | Event time, capacity, category, visibility, publication/cancellation, deletion, and lifecycle constraints. | Event validation and lifecycle actions in `EventsController` and related services. | UC-001, UC-005, and UC-008 manual scenarios passed; broad rule-boundary tests NOT EXECUTED. | **PARTIAL:** automate each applicable invalid transition, ownership, and registration-dependent edit/delete case. |
| BR-REG-001–BR-REG-006 | Registration eligibility, uniqueness, capacity, event status, cancellation, and current-registration rules. | `RegistrationService`, SQL Server transaction/locking, database constraints, and registration actions. | Nine local SQL Server tests cover success, duplicate, full, unavailable, missing event, final-seat contention, registration-versus-capacity-reduction, and registration-versus-event-cancellation. HTTP tests also verify own-versus-foreign cancellation. | **PARTIAL:** verify remaining controller and lifecycle edge cases in CI. |

## Non-functional requirements

| Requirement IDs | Expected quality attributes | Implementation | Verification evidence | Status / remaining work |
| --- | --- | --- | --- | --- |
| NFR-SEC-001–NFR-SEC-005 | Authentication, authorization, password handling, anti-forgery, and safe security configuration. | Identity APIs, role/ownership checks, anti-forgery validation, opt-in production seeding, and patched EF Core/Identity dependencies. | Local HTTP tests verify role/ownership denial, no mutation after a rejected action, and a generic 500 response without injected exception details; NuGet advisory GHSA-47j5-f64q-w7xc was addressed by upgrading to 10.0.16; current direct/transitive vulnerability query reports none. | **PARTIAL:** run remote CI, complete the tracked-secret audit, and verify production logging/controls. |
| NFR-PER-001–NFR-PER-002 | Responsive query performance for public and administrative event searches. | Filtered, ordered, database-side event queries with bounded pagination. | Local probe against 500 published Events and 2,000 Registrations measured Browse median/p95 6.7/13.3 ms and Details 3.3/9.9 ms over 10 sequential requests per route after warm-up. It verified category/search results and 10/25-item paging. Controller code applies `CountAsync`, `Skip`, and `Take` before `ToListAsync`. | **PARTIAL:** these exploratory local results are below the SRS's approximate two-second target, but do not establish acceptance under instructor-approved conditions; capture generated SQL and repeat in the approved environment. |
| NFR-REL-001–NFR-REL-003 | Reliable persistence, data correctness, and concurrent registration/lifecycle behavior. | SQL Server constraints, registration transaction/locks, and event write locking. | Nine local SQL Server tests passed, including three contention cases; a new EF context confirmed persisted state, and an HTTP test confirmed a Published Event remains available after restarting the application host. | **PARTIAL:** verify operational backup/recovery and remaining lifecycle races. |
| NFR-USA-001–NFR-USA-004 | Understandable, consistent, and usable interface behavior. | Role-aware navigation, labelled inputs, status feedback, and responsive project CSS. | Manual UC scenarios passed; Events, Register, and Login pages were inspected locally for accessible names/labels. Full usability and validation-feedback checks remain outstanding. | **PARTIAL:** verify all core flows and feedback states. |
| NFR-ACC-001–NFR-ACC-003 | Accessible semantics and operable interface. | Semantic headings, labels, and form controls. | Events, Register, and Login accessible names/labels were inspected locally; initial keyboard focus was checked on Events. Screen-reader and full-workflow keyboard checks NOT EXECUTED. | **PARTIAL:** test keyboard and screen-reader flows across core workflows. |
| NFR-COM-001–NFR-COM-002 | Compatibility across required browsers and viewport sizes. | ASP.NET Core MVC/Razor and responsive project-owned CSS. | Homepage tested at viewport widths 320, 390, 768, and 1280 with no horizontal overflow in the available browser. A second desktop browser and other core pages remain untested. | **PARTIAL:** verify a second current desktop browser and core pages at laptop/mobile widths. |

## Acceptance criteria

| Requirement | Expected outcome | Evidence | Status / remaining work |
| --- | --- | --- | --- |
| AC-001 | Public discovery, search, filtering, chronological ordering, pagination, boundaries, and no-results behavior meet FR-SRH. | UC-001 manual deployed run passed search, category, page-size, and Details scenarios. Local probe returned the expected category/search results and 10/25 records per page for 500 Events. | **PARTIAL:** verify boundaries, filter retention, no-results behavior, generated SQL, and performance under approved conditions. |
| AC-002 | Account creation, login/logout, and denial of unauthenticated protected actions. | UC-002 manual deployed run passed account and session flow. Anonymous GETs to six protected routes redirected to Login; local authenticated HTTP tests cover Administrator/Organizer restrictions and ownership. | **PARTIAL:** extend tests to remaining role/action combinations and run remote CI. |
| AC-003 | Organizers manage owned events subject to validation and business rules. | UC-005 manual deployed lifecycle passed. Local HTTP test allows the owning Organizer to load Edit and returns Not Found for a foreign Organizer and Administrator-plus-Organizer. | **PARTIAL:** automate lifecycle POST, validation, and invalid-transition cases. |
| AC-004 | Participants register, review, and cancel their own registrations. | UC-003/UC-004 manual deployed flows passed; HTTP tests verify successful own cancellation, rejection of another Participant's cancellation, and unchanged data after refusal. | **PARTIAL:** cover remaining registration UI/controller scenarios and race cases. |
| AC-005 | Server enforces capacity, duplicate, status, ownership, and category rules while preserving valid data. | Nine local SQL Server tests cover registration outcomes and three concurrency cases; HTTP tests cover role and ownership enforcement and unchanged state after a rejected operation. | **PARTIAL:** cover remaining category, lifecycle, and refusal cases, then run in CI. |
| AC-006 | Organizers view current registrations only within permitted ownership rules. | UC-006 manual deployed roster scenario passed; HTTP tests allow the owner, reject a foreign Organizer and Administrator-only access, and cover the explicit dual-role exception. | **VERIFIED FOR LESSON SLICE:** run the updated suite in CI. |
| AC-007 | Administrators manage organizer access, categories, and application-wide event cancellation. | UC-007/UC-008 manual deployed scenarios passed. | **PARTIAL:** automate admin authorization and CRUD/cancellation cases. |
| AC-008 | Relational data persists through refresh and supported restart/redeployment procedures. | Registration persisted in SQL across a production redeployment; a local HTTP test confirmed the Published Event remains available after a fresh application host starts against the same SQL Server database. | **PARTIAL:** verify operational backup/recovery and broader data integrity. |
| AC-009 | Important errors produce controlled user-visible feedback. | Local test-only route injected an unexpected exception; middleware returned HTTP 500 with generic feedback and no injected exception detail. | **PARTIAL:** verify logging behavior and production operational handling. |
| AC-010 | Automated tests cover critical business behavior, including registration/capacity and authorization-sensitive behavior. | All 17 tests passed locally: nine SQL Server service tests, seven HTTP authorization/error/persistence tests, and one 500-Event/2,000-registration probe. Remote CI for these unpublished changes is pending. | **PARTIAL:** publish the changes and verify CI. |
| AC-011 | Security, usability, accessibility, reliability, and compatibility requirements are met. | Selected static review, manual workflows, SQL Server tests, homepage keyboard focus, and viewport checks passed; required quality checks remain incomplete. | **PARTIAL:** complete the NFR verification listed above. |
| AC-012 | Deployment to an instructor-approved environment supports required end-to-end workflows. | Instructor approval of Railway was confirmed on 2026-12-10. Manual UC flows passed; CI run 4 and CD run 5 succeeded on commit `659ae4a`. After deployment, `/` and `/Events` returned HTTP 200 and the new homepage headline was present. | **VERIFIED FOR LESSON SLICE:** backup/recovery, migration authorization, and ongoing operational procedures remain separate follow-up work. |
| AC-013 | Repository documentation explains prerequisites, configuration, migrations, and running the application/tests. | README includes setup, configuration, database, build/test, and deployment instructions. A clean clone of `89a7174` restored, built in Release with zero warnings/errors, and passed all 8 SQL Server tests against the isolated `CampusEvents_Tests` database. CI run 6 passed on the documentation commit ([run](https://github.com/cmar1805/CampusEvents/actions/runs/48655307415)). | **VERIFIED:** documented setup, build, and test flow passed from a clean clone. |

The eight UCs were manually exercised on the deployed service. Their bounded
success does not replace the additional FR/BR/NFR/AC checks above. Submission
video requirements are tracked separately and are not part of the SRS inventory.
