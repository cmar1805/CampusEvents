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
| UC-004 | Participant views My Registrations, cancels, and sees released capacity. | `RegistrationsController.Mine` / `Cancel`. | Manual deployed check, 2026-12-08: capacity returned from 59 → 60. | **PARTIAL — DEPLOYED:** add automated cancellation coverage and include the deployed run in the demo. |
| UC-005 | Organizer creates a Draft, publishes, edits, cancels, and deletes an eligible Draft. | `EventsController` lifecycle actions and Manage views. | Manual deployed-browser check, 2026-12-08. | **PARTIAL — DEPLOYED:** add automated lifecycle coverage and include the deployed run in the demo. |
| UC-006 | Organizer views Participants, current count, and remaining capacity. | `EventsController.Registrations`; roster view. | Manual deployed-browser check, 2026-12-08: one Participant and 59 remaining. | **PARTIAL — DEPLOYED:** add authorization tests and include the deployed run in the demo. |
| UC-007 | Administrator grants/removes Organizer access and creates/edits/deletes a Category. | `AdminUsersController`; `AdminCategoriesController` and views. | Manual deployed-browser check, 2026-12-08. | **PARTIAL — DEPLOYED:** add automated role/category coverage and include the deployed run in the demo. |
| UC-008 | Administrator views all Events, pages results, and cancels an eligible Published Event. | `AdminController.Events` / `CancelEvent`; Admin views. | Manual deployed-browser check, 2026-12-08: Next/Previous across two pages and cancellation succeeded. | **PARTIAL — DEPLOYED:** add automated paging/authorization coverage and include the deployed run in the demo. |

## Functional requirements

| Requirement IDs | Expected behavior | Implementation | Verification evidence | Status / remaining work |
| --- | --- | --- | --- | --- |
| FR-ACC-001–FR-ACC-007 | Account registration, authentication, logout, and access to protected capabilities. | ASP.NET Core Identity; `AccountController`; participant and organizer authorization. | UC-002 passed manually on the deployed service; automated authorization checks remain outstanding. | **PARTIAL:** add unauthenticated and role-specific HTTP tests. |
| FR-SRH-001–FR-SRH-009 | Public event browsing, details, search, category filtering, ordering, and pagination. | `EventsController.Index` / `Details`, `EventSearchViewModel`, and Events views. | UC-001 passed manually on the deployed service, including search, category, page sizes, and details. | **PARTIAL:** verify page boundaries, empty results, retained filters, and performance requirements. |
| FR-EVT-001–FR-EVT-011 | Organizer-owned event creation, validation, editing, publication, cancellation, and eligible deletion. | `EventsController`, Event models, and event write/lifecycle logic. | UC-005 passed manually on the deployed service. | **PARTIAL:** automate lifecycle, ownership, validation, and transition-rule checks. |
| FR-REG-001–FR-REG-010 | Eligible event registration, capacity and duplicate handling, own-registration review/cancellation, and organizer roster. | `RegistrationsController`, `RegistrationService`, registration models, and roster view. | UC-003, UC-004, and UC-006 passed manually; eight SQL Server integration tests passed locally, including capacity races. | **PARTIAL:** add cancellation, roster authorization, and HTTP-level coverage; verify remaining race cases. |
| FR-ADM-001–FR-ADM-007 | Administrative event oversight, organizer access, and category management. | `AdminController`, `AdminUsersController`, `AdminCategoriesController`, and Admin views. | UC-007 and UC-008 passed manually on the deployed service. | **PARTIAL:** automate role, category, paging, and cancellation authorization checks. |

## Business rules

| Requirement IDs | Expected rule | Implementation | Verification evidence | Status / remaining work |
| --- | --- | --- | --- | --- |
| BR-AUT-001–BR-AUT-004 | Authentication, event ownership, administrator-only capabilities, and server-side authorization. | Identity, role/ownership checks, and protected controller actions. | Static review and manual role workflows; automated positive/negative authorization tests NOT EXECUTED. | **PARTIAL:** verify cross-owner and role boundary cases over HTTP, including unchanged data after refusal. |
| BR-CAT-001–BR-CAT-002 | Category uniqueness and category-use/deletion constraints. | Category validation and relational constraints in category administration. | Category create/edit/delete scenarios passed in UC-007. | **PARTIAL:** automate duplicate-name and in-use category cases. |
| BR-EVT-001–BR-EVT-010 | Event time, capacity, category, visibility, publication/cancellation, deletion, and lifecycle constraints. | Event validation and lifecycle actions in `EventsController` and related services. | UC-001, UC-005, and UC-008 manual scenarios passed; broad rule-boundary tests NOT EXECUTED. | **PARTIAL:** automate each applicable invalid transition, ownership, and registration-dependent edit/delete case. |
| BR-REG-001–BR-REG-006 | Registration eligibility, uniqueness, capacity, event status, cancellation, and current-registration rules. | `RegistrationService`, SQL Server transaction/locking, database constraints, and registration actions. | Eight local SQL Server tests cover success, duplicate, full, unavailable, missing event, final-seat contention, and capacity-reduction contention. | **PARTIAL:** add cancellation and event-edit race coverage and controller-level checks. |

## Non-functional requirements

| Requirement IDs | Expected quality attributes | Implementation | Verification evidence | Status / remaining work |
| --- | --- | --- | --- | --- |
| NFR-SEC-001–NFR-SEC-005 | Authentication, authorization, password handling, anti-forgery, and safe security configuration. | Identity APIs, role/ownership checks, anti-forgery validation, opt-in production seeding, and patched EF Core/Identity dependencies. | Static review and deployed seed-disabled configuration observed; NuGet advisory GHSA-47j5-f64q-w7xc was addressed by upgrading to 10.0.16; current direct/transitive vulnerability query reports none. | **PARTIAL:** automate authenticated authorization and failure-path checks and complete the tracked-secret audit. |
| NFR-PER-001–NFR-PER-002 | Responsive query performance for public and administrative event searches. | Filtered, ordered, database-side event queries with bounded pagination. | Manual paging was observed; required representative dataset, SQL inspection, and latency measurements NOT EXECUTED. | **NOT VERIFIED:** measure against the SRS dataset and thresholds. |
| NFR-REL-001–NFR-REL-003 | Reliable persistence, data correctness, and concurrent registration/lifecycle behavior. | SQL Server constraints, registration transaction/locks, and event write locking. | Eight local SQL Server tests passed; the capacity-race test verified persisted state through a new EF context. Full application/restart recovery and other lifecycle races NOT EXECUTED. | **PARTIAL:** exercise the remaining races and application restart/recovery behavior. |
| NFR-USA-001–NFR-USA-004 | Understandable, consistent, and usable interface behavior. | Role-aware navigation, labelled inputs, status feedback, and responsive project CSS. | Manual UC scenarios passed; homepage reviewed at desktop/mobile widths; full usability and validation-feedback checks remain outstanding. | **PARTIAL:** verify all core flows and feedback states. |
| NFR-ACC-001–NFR-ACC-003 | Accessible semantics and operable interface. | Semantic headings, labels, and form controls. | Homepage heading structure and initial keyboard focus checked; screen-reader and full-workflow keyboard checks NOT EXECUTED. | **PARTIAL:** test keyboard and screen-reader flows across core workflows. |
| NFR-COM-001–NFR-COM-002 | Compatibility across required browsers and viewport sizes. | ASP.NET Core MVC/Razor and responsive project-owned CSS. | Homepage tested at viewport widths 320, 390, 768, and 1280 with no horizontal overflow in the available browser. A second desktop browser and other core pages remain untested. | **PARTIAL:** verify a second current desktop browser and core pages at laptop/mobile widths. |

## Acceptance criteria

| Requirement | Expected outcome | Evidence | Status / remaining work |
| --- | --- | --- | --- |
| AC-001 | Public discovery, search, filtering, chronological ordering, pagination, boundaries, and no-results behavior meet FR-SRH. | UC-001 manual deployed run passed search, category, page-size, and Details scenarios; boundary/no-results and performance checks remain outstanding. | **PARTIAL:** verify boundaries, filter retention, no-results behavior, and measured performance. |
| AC-002 | Account creation, login/logout, and denial of unauthenticated protected actions. | UC-002 manual deployed run passed account and session flow. Anonymous GETs to six protected routes redirected to Login. Authenticated role-boundary tests NOT EXECUTED. | **PARTIAL:** add authenticated HTTP authorization tests. |
| AC-003 | Organizers manage owned events subject to validation and business rules. | UC-005 manual deployed lifecycle passed. | **PARTIAL:** automate lifecycle, ownership, and invalid-transition cases. |
| AC-004 | Participants register, review, and cancel their own registrations. | UC-003/UC-004 manual deployed flows passed; registration service tests cover several outcomes. | **PARTIAL:** add cancellation and ownership HTTP tests. |
| AC-005 | Server enforces capacity, duplicate, status, ownership, and category rules while preserving valid data. | Eight local SQL Server integration tests cover registration outcomes and two concurrency cases; not all listed rules are tested. | **PARTIAL:** extend rule/authorization tests and verify data unchanged after every refusal. |
| AC-006 | Organizers view current registrations only within permitted ownership rules. | UC-006 manual deployed roster scenario passed; automated owner/foreign-owner authorization tests NOT EXECUTED. | **PARTIAL:** add positive and negative roster authorization tests. |
| AC-007 | Administrators manage organizer access, categories, and application-wide event cancellation. | UC-007/UC-008 manual deployed scenarios passed. | **PARTIAL:** automate admin authorization and CRUD/cancellation cases. |
| AC-008 | Relational data persists through refresh and supported restart/redeployment procedures. | Registration persisted in SQL and remained after a production redeployment; new EF context confirmed the capacity-race test state. | **PARTIAL:** verify normal application restart/recovery and broader data integrity. |
| AC-009 | Important errors produce controlled user-visible feedback. | Local Production `/Home/Error` smoke returned a generic 500 page without detected technical details; middleware exception injection NOT EXECUTED. | **PARTIAL:** inject an unexpected exception and inspect both response and logs. |
| AC-010 | Automated tests cover critical business behavior, including registration/capacity and authorization-sensitive behavior. | Eight SQL Server tests passed locally and in CI run 5 on commit `89a7174` ([run](https://github.com/cmar1805/CampusEvents/actions/runs/48654376531)). Authorization automation is still absent. | **PARTIAL:** add an authorization-sensitive test and run CI for that change. |
| AC-011 | Security, usability, accessibility, reliability, and compatibility requirements are met. | Selected static review, manual workflows, SQL Server tests, homepage keyboard focus, and viewport checks passed; required quality checks remain incomplete. | **PARTIAL:** complete the NFR verification listed above. |
| AC-012 | Deployment to an instructor-approved environment supports required end-to-end workflows. | Instructor approval of Railway was confirmed on 2026-12-10. Manual UC flows passed; CI run 4 and CD run 5 succeeded on commit `659ae4a`. After deployment, `/` and `/Events` returned HTTP 200 and the new homepage headline was present. | **VERIFIED FOR LESSON SLICE:** backup/recovery, migration authorization, and ongoing operational procedures remain separate follow-up work. |
| AC-013 | Repository documentation explains prerequisites, configuration, migrations, and running the application/tests. | README includes setup, configuration, database, build/test, and deployment instructions. A clean clone of `89a7174` restored, built in Release with zero warnings/errors, and passed all 8 SQL Server tests against the isolated `CampusEvents_Tests` database. CI run 6 passed on the documentation commit ([run](https://github.com/cmar1805/CampusEvents/actions/runs/48655307415)). | **VERIFIED:** documented setup, build, and test flow passed from a clean clone. |

The eight UCs were manually exercised on the deployed service. Their bounded
success does not replace the additional FR/BR/NFR/AC checks above. Submission
video requirements are tracked separately and are not part of the SRS inventory.
