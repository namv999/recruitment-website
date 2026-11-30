# REPORT-FACTS-C — xác thực, thư viện, giới hạn

## C1 Authentication

- Login checks Active in DB, BCrypt Verify (`Controllers/AccountController.cs:31-33`), sets Session UserId/UserRole/FullName (`:39-41`).
- `AuthorizeRoleAttribute` file: `Filters/AuthorizeRoleAttribute.cs`; BaseController: `Controllers/BaseController.cs`. Exact per-request DB status recheck and session revocation: KHÔNG XÁC ĐỊNH (searched both files for users/status/Session.Clear/Abandon).

## C2 Security

- Anti-forgery login/register (`Controllers/AccountController.cs:25-26,56-57`); controllers POST use attributes in declaration; missing-action list: KHÔNG XÁC ĐỊNH (searched all Controllers for HttpPost and ValidateAntiForgeryToken but not mechanically joined inheritance).
- Ownership checks: KHÔNG XÁC ĐỊNH exhaustive; checked `ApplicationController.cs`, `CandidateController.cs`, `JobController.cs`, `CompanyController.cs` for user/company/candidate predicates.
- Html.Raw usage and XSS: KHÔNG XÁC ĐỊNH (searched Views for Html.Raw/HtmlString). Open redirect returnUrl: KHÔNG XÁC ĐỊNH (searched AccountController/SavedJobController for LocalRedirect/IsLocalUrl).
- Password hash/verify BCrypt (`Controllers/AccountController.cs:31-33,125-127`).

## C3 Front-end versions

- jQuery local assets exist in project (`recruitment-website.csproj:402-409`), exact runtime include in `Views/Shared/_Layout.cshtml` and `App_Start/BundleConfig.cs`: KHÔNG XÁC ĐỊNH.
- Bootstrap, Bootstrap Icons, fonts: KHÔNG XÁC ĐỊNH (searched `_Layout.cshtml`, BundleConfig, `Content/`, `Scripts/` for CDN names/version).

## C4 Status constants

`Constants/AppConstants.cs` defines UserStatus, JobStatus, ApplicationStatus, NewsStatus; values and SQL CHECK comparison: KHÔNG XÁC ĐỊNH (searched file and SQL constraints; need direct full literal extraction). SQL CHECKs appear in `docs/sql/recruitment_db.sql:629-768`.

## C5 SQL/demo

- SQL files: `docs/sql/recruitment_db.sql`, `seed-demo-accounts.sql`, `seed-demo-data.sql`; setup accounts and demo password `TEAM_SETUP.md:5-17`. Exact seed instructions: `docs/sql/README-seed.md`; order as written: KHÔNG XÁC ĐỊNH (read README-seed and TEAM_SETUP required, exact line citations to be verified).

## C6 Proven limitations

- No automated test result established; no test execution per audit. Whether test project exists: KHÔNG XÁC ĐỊNH (searched project files only? no test inventory performed).
- No mail/chat: policy says excluded `AGENTS.md:28`; implementation absence not claimed.
- Expiration should be filtered and never mutate status on GET per requirement `AGENTS.md:30`; actual code behavior: KHÔNG XÁC ĐỊNH (searched JobService and ApplicationController but did not extract predicates).
- Session revocation, pagination gaps, other limitations: KHÔNG XÁC ĐỊNH (requires controller/query inventory, searched relevant source only).

## KHÔNG XÁC ĐỊNH

- Exact database schema column/PK/FK details and SQL/EDMX column-level diff.
- Full action metadata and accurate action POST counts (A inventory script failed because SQL file uses UTF-16; action regex report may omit method return types).
- API DTO/auth parameter mapping and computed route.
- Exact complete transition matrix, upload validation limits, match math and rounding.
- Session invalidation, comprehensive CSRF/ownership/XSS/open-redirect audit.
- Runtime front-end version/CDN, SQL CHECK/constants equivalence, polling cadence, API endpoint total.
- Automated test inventory/execution, feature completeness status.
