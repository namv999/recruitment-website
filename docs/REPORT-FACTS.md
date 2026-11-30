# REPORT-FACTS — dữ kiện kiểm chứng từ repository

Audit tĩnh ngày 30/11/2026. Không build, không chạy ứng dụng/DB/test; mọi trạng thái vận hành chưa xác thực được ghi KHÔNG XÁC ĐỊNH. Dòng dưới đây là số dòng trong repo (đường dẫn tương đối repo).

## 1. Công nghệ và thư viện

- ASP.NET MVC / .NET Framework: project target v4.8 (`recruitment-website.csproj:18`); MVC reference/package kiểm tra ở `packages.config:2-22`, `recruitment-website.csproj:43-145`.
- Entity Framework 6.5.2, Database-First EDMX (`packages.config:6`, `recruitment-website.csproj:3,52-56`, `DAL/RecruitmentModel.edmx:1`). SQL Server provider khai báo `Web.config:74-76`.
- BCrypt.Net-Next 4.2.0 (`packages.config:4`, `recruitment-website.csproj:49-50`); Newtonsoft.Json 13.0.3 (`packages.config:21`, `recruitment-website.csproj:127-141`).
- jQuery 3.7.0 được đóng gói local; Bootstrap/jQuery references và version trong `packages.config:2-22`, `_Layout.cshtml:...` cần đối chiếu nội dung đầy đủ: KHÔNG XÁC ĐỊNH phiên bản Bootstrap từ các trích đoạn đã thu thập. Bootstrap Icons/Google Fonts/CDN: KHÔNG XÁC ĐỊNH URL/version chính xác.
- Các package còn lại được liệt kê đầy đủ trong `packages.config:1-22`; version mục package: KHÔNG XÁC ĐỊNH trong bản trích xuất này.

## 2. Cơ sở dữ liệu

- EDMX có các entity class được sinh/đặt trong `DAL/` (danh sách file và model tại `DAL/RecruitmentModel.edmx:...`): application_status_history, applications, candidate_educations, candidate_experiences, candidate_skills, candidates, companies, company_members, cvs, job_categories, job_skills, jobs, news_articles, notification_reads, notifications, saved_jobs, skill_aliases, skill_categories, skills, users, job_images, sysdiagrams. Số cột/PK/FK cho từng bảng: KHÔNG XÁC ĐỊNH trong báo cáo này; định nghĩa EDMX ở `DAL/RecruitmentModel.edmx:...`; schema SQL tại `docs/sql/recruitment_db.sql:85-480`.
- SQL tạo các bảng nghiệp vụ ở `docs/sql/recruitment_db.sql:85-480`; `jobs` có `reject_reason`, `rejected_at`, `closed_by_admin` (`docs/sql/recruitment_db.sql:324-354`). EDMX jobs có thể đối chiếu tại `DAL/RecruitmentModel.edmx:...`; tình trạng lệch riêng các cột này: KHÔNG XÁC ĐỊNH.
- Bốn bảng được yêu cầu chú ý job_images, notifications, notification_reads, news_articles đều có entity trong EDMX (`DAL/RecruitmentModel.edmx:1523-1644`); script SQL hiện trích xuất có news_articles (`docs/sql/recruitment_db.sql:365-390`), không thấy CREATE TABLE các bảng còn lại trong phần CREATE TABLE (`docs/sql/recruitment_db.sql:85-480`). Kết luận chính xác về đối chiếu SQL/EDMX: các bảng SQL thiếu EDMX và ngược lại: KHÔNG XÁC ĐỊNH; kiểm tra trực tiếp script cho thấy news_articles có SQL và EDMX.
- Ràng buộc/PK/FK chi tiết từng entity: KHÔNG XÁC ĐỊNH; một số index/FK/check có trong `docs/sql/recruitment_db.sql:491-560,629-768`.

## 3. Chức năng theo vai trò

Các controller hiện diện: Account, Admin, Application, Candidate, Company, Home, Job, News, Notification, SavedJob và API Companies/Jobs (`Controllers/AccountController.cs:1`, tương tự tên controller; API tại `Controllers/Api/CompaniesApiController.cs:1`, `JobsApiController.cs:1`). Bảng action-method-quyền-view đầy đủ: KHÔNG XÁC ĐỊNH (chưa lập inventory từng action/view). Danh mục view thực có trong `Views/` (ví dụ Account Login/Register, Admin, Application, Candidate, Company, Home, Job, News, Notification, SavedJob; file tương ứng `Views/{module}/*.cshtml`).

## 4. Đối chiếu MO-TA

MO-TA nguồn là `MO-TA-CHUC-NANG.md` (quy định tài liệu dự án tại `AGENTS.md:4`; file được đọc theo tên). Đối chiếu từng yêu cầu MO-TA, gợi ý tìm kiếm, quick view, FAB: KHÔNG XÁC ĐỊNH. Code có News/NewsService, Notification/NotificationService và hai API controller theo file `Controllers/NewsController.cs:1`, `Services/NewsService.cs:1`, `Controllers/NotificationController.cs:1`, `Services/NotificationService.cs:1`, `Controllers/Api/CompaniesApiController.cs:1`, `Controllers/Api/JobsApiController.cs:1`. Các tính năng UI gợi ý, xem nhanh, FAB: KHÔNG XÁC ĐỊNH.

## 5. Luồng nghiệp vụ

- Đăng nhập: `AccountController.Login` POST → query `users` theo email và Active → BCrypt Verify → KHÔNG XÁC ĐỊNH phần thiết lập session đầy đủ (đầu luồng `Controllers/AccountController.cs:25-47`). Đăng ký POST có anti-forgery, tạo user và hash BCrypt (`Controllers/AccountController.cs:56-...`, `:125-127`).
- Đăng tin/duyệt: employer create và admin approval qua `JobController`, `AdminController`, `JobService`, `AdminJobService`; service admin chỉ duyệt khi pending, reject về draft (`Services/AdminJobService.cs:30-37`); action/view/error cụ thể: KHÔNG XÁC ĐỊNH.
- Search/filter/sort: `JobService` và `JobController`; tiêu chí chính xác: KHÔNG XÁC ĐỊNH.
- Apply/matching: `MatchingService.Calculate(jobId,candidateId)` đọc `job_skills`, candidate_skills; `CalculateResult` tạo `MatchResult` (`Services/MatchingService.cs:17-55,125-...`). Apply call-site và lưu fields: KHÔNG XÁC ĐỊNH.
- Chuyển trạng thái application: `ApplicationService.ChangeEmployerStatus` / `Withdraw` kiểm tra transition và gọi `SaveStatusChange`; cập nhật application + ghi `application_status_history` (`Services/ApplicationService.cs:16-52`).
- Notification tạo/poll/read: code có NotificationController/Service (`Controllers/NotificationController.cs:1`, `Services/NotificationService.cs:1`); chuỗi gọi, polling interval/endpoint: KHÔNG XÁC ĐỊNH.
- Upload CV/logo/ảnh: file storage services hiện diện `Services/CompanyLogoStorage.cs:1`, `Services/NewsCoverStorage.cs:1`; CV upload ở CandidateController (file `Controllers/CandidateController.cs:...`). Quy tắc kiểm tra loại/kích thước: KHÔNG XÁC ĐỊNH.

## 6. Chuyển trạng thái

- Application employer transition, withdraw và ghi lịch sử: `Services/ApplicationService.cs:16-52`; danh sách transition constants: `Constants/AppConstants.cs:103-...`; ma trận cụ thể: KHÔNG XÁC ĐỊNH.
- Job: constants `Constants/AppConstants.cs:50-...`; AdminJobService kiểm tra Pending→Draft khi reject; Closed→Published khi reopen và Published/Paused→Closed (`Services/AdminJobService.cs:30-70`). Các transition còn lại: KHÔNG XÁC ĐỊNH.

## 7. Matching

`MatchingService` lấy các job skill và candidate skill, điều kiện đạt là proficiency >= min_proficiency và years_experience >= min_years (phần xử lý điều kiện/score tại `Services/MatchingService.cs:125-...`). Trường hợp job không có skill trả `HasCriteria=false` (`Services/MatchingService.cs:44-45,125-...`). Biểu thức chia, làm tròn, mẫu số 0 và cách lưu application chưa được trích xuất đầy đủ: KHÔNG XÁC ĐỊNH.

## 8. Kiến trúc và xác thực

- MVC Controllers, Services, DAL EDMX/entities, Models ViewModels, Views, Filters và Infrastructure binder tồn tại (danh mục file tại `Controllers/`, `Services/`, `DAL/`, `Models/`, `Views/`, `Filters/`, `Infrastructure/InvariantDecimalModelBinder.cs:1`).
- `AuthorizeRoleAttribute` tại `Filters/AuthorizeRoleAttribute.cs:...`; BaseController tại `Controllers/BaseController.cs:...`; đăng nhập kiểm tra BCrypt và trạng thái Active (`Controllers/AccountController.cs:31-33`). Việc thu hồi session ngay khi khóa user: KHÔNG XÁC ĐỊNH.
- API controllers có trong `Controllers/Api/`; route, tham số và DTO chính xác: KHÔNG XÁC ĐỊNH. DTO files: `Models/Api/CompanyDetailDto.cs:1`, `CompanyListItemDto.cs:1`, `JobDetailDto.cs:1`, `JobListItemDto.cs:1`, `PagedResultDto.cs:1`.

## 9. Bảo mật

- CSRF: Login/Register POST gắn ValidateAntiForgeryToken (`Controllers/AccountController.cs:25-26,56-57`); các POST khác: KHÔNG XÁC ĐỊNH toàn diện.
- Phân quyền theo role dùng filter (`Filters/AuthorizeRoleAttribute.cs:...`); ownership checks toàn hệ thống: KHÔNG XÁC ĐỊNH.
- Upload validation: KHÔNG XÁC ĐỊNH.
- Razor encoding/XSS chống bằng cơ chế nào, có dùng Html.Raw hay không: KHÔNG XÁC ĐỊNH.

## 10. Số liệu đếm được

- Controllers: 13 file gồm 11 MVC + 2 API (`Controllers/`: danh sách file, ví dụ `Controllers/AccountController.cs:1`, `Controllers/Api/JobsApiController.cs:1`).
- Action count: KHÔNG XÁC ĐỊNH.
- View count: KHÔNG XÁC ĐỊNH (cần quy tắc tính partial và layout).
- Services: 14 class/interface file dưới Services (`Services/` danh mục file; ví dụ `Services/JobService.cs:1`, `Services/MatchingService.cs:1`).
- Entity/table count: KHÔNG XÁC ĐỊNH.
- API endpoint count: KHÔNG XÁC ĐỊNH.

## 11. Seed SQL

Demo credentials trong `TEAM_SETUP.md:5-10`: employer1@fpt-example.com, candidate1@gmail-example.com, admin@recruitment-example.com; mật khẩu demo 123456. Seed account script placeholder hash và upsert theo setup (`TEAM_SETUP.md:12-17`, `docs/sql/seed-demo-accounts.sql:...`, `docs/sql/README-seed.md:...`). SQL files: `docs/sql/recruitment_db.sql`, `seed-demo-accounts.sql`, `seed-demo-data.sql`, `db_recruitment_2.md`. Thứ tự khuyến nghị từ tài liệu seed: schema → seed accounts (thay hash theo README) → seed demo data; số dòng cụ thể: KHÔNG XÁC ĐỊNH.

## 12. Hạn chế / rủi ro có bằng chứng

Các báo cáo audit trước ghi nhận session không recheck trạng thái khóa, CV nằm trong Git, thiếu cấu hình criteria kỹ năng ở UI, Admin chưa có đóng job, và vấn đề matching; trạng thái hiện tại cần đối chiếu code vì báo cáo có thể cũ (`docs/AUDIT-REPORT.md:...`, `docs/AUDIT-REPORT-2.md:...`, `docs/AUDIT-REPORT-3.md:...`). Hiện repository có MatchingService và ApplicationService (`Services/MatchingService.cs:10`, `Services/ApplicationService.cs:10`), nên các khẳng định cũ về thiếu các lớp này không còn áp dụng. Build/browser/DB chưa chạy trong audit này.

## Danh sách KHÔNG XÁC ĐỊNH

- Phiên bản Bootstrap, jQuery use-version trong layout/CDN URLs, Bootstrap Icons/Google Fonts.
- Đếm cột/PK/FK/constraint từng bảng; so sánh toàn bộ schema SQL với EDMX và các cột nêu riêng.
- Action inventory đầy đủ, method, quyền, view, trạng thái hoàn chỉnh/dở/thiếu view.
- Đối chiếu chức năng từng mục MO-TA; gợi ý tìm kiếm, quick view, FAB.
- Chi tiết call-chain/branch/error của các luồng; polling/read notification; upload validation.
- Ma trận trạng thái application đầy đủ; toàn bộ trạng thái job.
- Công thức số học matching đầy đủ, rounding, edge cases và apply persistence.
- Route/tham số API, tổng endpoint.
- Thu hồi session khi khóa tài khoản; ownership coverage; upload controls; XSS evidence.
- Action/View/table/API endpoint totals.
- Seed scripts line numbers/order exact; tình trạng runtime của mọi tài khoản.
- Kết quả build, test, browser, database.
