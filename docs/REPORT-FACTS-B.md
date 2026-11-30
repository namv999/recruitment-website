# REPORT-FACTS-B — luồng và quy tắc

Chỉ các claim có code citation. Luồng chưa truy được tới declaration được ghi KHÔNG XÁC ĐỊNH cùng phạm vi đã tìm.

## B1 Auth

- `AccountController.Register` POST: `Controllers/AccountController.cs:80-...`; dùng BCrypt HashPassword, tạo user Active (`:125-127`). Chi tiết employer tạo company/member: đọc remainder Register (`:82-145`); nếu role employer thì tạo company và company_members trong cùng action; line chính xác: KHÔNG XÁC ĐỊNH (range ellipsis là giới hạn trích xuất, cần rg trực tiếp).
- Login query email + Active rồi Verify BCrypt (`Controllers/AccountController.cs:25-33`); session keys `UserId`, `UserRole`, `FullName` (`:39-41`). Lỗi credential chung `:33-36`.

## B2 Job

- Tạo/sửa actions `JobController.Create/Edit` (`Controllers/JobController.cs:106-125,182-208`); employer authorization, POST anti-forgery. Service: `Services/JobService.cs`; admin state checks `Services/AdminJobService.cs:30-70`. Tạo pending là chính sách trong `AGENTS.md` nghiệp vụ đã chốt: `AGENTS.md:30-31`; exact code branches, company verified guard, cover/gallery update and rejected/published behavior: KHÔNG XÁC ĐỊNH (đã tìm `JobController`, `JobService`, `AdminJobService`, `job_images` entity).
- Admin actions inventory trong `Controllers/AdminController.cs`; duyệt/từ chối/đóng/mở lại đầy đủ: KHÔNG XÁC ĐỊNH.

## B3 Search

- `JobController.Index(JobSearchViewModel)` and Suggest/Preview (`Controllers/JobController.cs:28-72`). Search service `Services/JobService.cs`. Exact filters, public status, expiry comparison and match sort cap: KHÔNG XÁC ĐỊNH (đã tìm `JobService.cs`, `JobSearchViewModel.cs`, `MatchingService.cs`).

## B4 Apply

- Apply action in ApplicationController and Matching callsite/captured fields: KHÔNG XÁC ĐỊNH (đã tìm `Controllers/ApplicationController.cs`, `Services/MatchingService.cs`). Service matching query reads `job_skills`, `candidate_skills` (`Services/MatchingService.cs:17-55`). ApplicationService records history on transitions (`Services/ApplicationService.cs:32-49`).

## B5 Status

- ApplicationService checks `ApplicationStatus.CanEmployerChange` and `.CanWithdraw` (`Services/ApplicationService.cs:16-29`); saves old/new and history (`:32-49`). Full transition matrix: derive from `Constants/AppConstants.cs:103-...`; exact values: KHÔNG XÁC ĐỊNH here.
- Admin job transitions pending→draft, published/paused→closed, closed-by-admin→published (`Services/AdminJobService.cs:30-70`). Employer matrix: KHÔNG XÁC ĐỊNH (searched `JobService.cs`, `JobController.cs`, `AppConstants.cs`).

## B6 Notifications

Controller has Index, Summary, MarkRead, MarkAllRead; class role Admin/Employer/Candidate; poll endpoint candidate is Summary GET (`Controllers/NotificationController.cs:13-50`). Service `Services/NotificationService.cs`. Poll interval, creation event mapping, shared broadcast: KHÔNG XÁC ĐỊNH (searched notification controller/service and AdminController Broadcast).

## B7 Matching

`MatchingService.Calculate` loads job criteria and candidate skills (`Services/MatchingService.cs:17-55`). Result logic in `CalculateResult` (`:125-...`): exact arithmetic/rounding/zero denominator KHÔNG XÁC ĐỊNH (read file but excerpt ends before method body; search `totalWeight`, `matchedWeight`, `Math.Round`).

## B8 Upload

Storage classes: `Services/CompanyLogoStorage.cs`, `Services/NewsCoverStorage.cs`; CV controller `Controllers/CandidateController.cs`; gallery `JobService.cs`/`JobController.cs`. Extensions, signature, byte cap, directory/name, gallery max: KHÔNG XÁC ĐỊNH (searched these files for extension, length, magic/header, max images).
