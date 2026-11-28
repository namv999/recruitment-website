# Rà soát bổ sung — AUDIT ONLY

**Ngày:** 28/11/2026  
**Nhánh:** `feature/docs-audit-report`  
**Phạm vi:** chỉ đọc mã/tài liệu; không sửa mã nguồn, không chạy build hay runtime test. Đã đối chiếu `CONVENTIONS.md`, `TEAM_SETUP_2.md`, `MO-TA-CHUC-NANG.md`, `CONTEXT-DOCUMENT-2.md`, `docs/AUDIT-REPORT.md` và các quy tắc `AGENTS.md` được cung cấp trong hội thoại.  
**Lưu ý:** file/dòng bên dưới dùng đường dẫn tương đối từ repo. “Chưa kiểm tra” nghĩa là không kết luận được bằng rà soát tĩnh.

## 1. Toàn bộ action POST

Rà soát 32 action POST trong MVC controllers. CSRF có nghĩa là có `[ValidateAntiForgeryToken]`. “Role” tính cả attribute ở cấp controller. Ownership “Có” là action lấy chủ thể từ session/DB và giới hạn truy vấn theo chủ thể đó; Admin thao tác phạm vi toàn hệ thống nên không áp dụng ownership theo công ty/candidate.

| Action | CSRF | `[AuthorizeRole]` | Ownership / phạm vi server | Tham chiếu |
|---|---|---|---|---|
| `Account.Login` | Có | **Không** — `[AllowAnonymous]` có chủ ý | N/A, đăng nhập công khai | `Controllers/AccountController.cs:24-26` |
| `Account.Register` | Có | **Không** — `[AllowAnonymous]` có chủ ý | Tạo user mới; role chỉ nhận candidate/employer | `Controllers/AccountController.cs:70-73,76-80` |
| `Candidate.Edit` | Có | Có — cấp controller | Candidate được lấy theo UserId trong session | `Controllers/CandidateController.cs:17,98-100,613-620` |
| `Candidate.AddExperience` | Có | Có — cấp controller | Gán `candidate_id` từ candidate hiện tại | `Controllers/CandidateController.cs:17,144-146,148-168` |
| `Candidate.DeleteExperience` | Có | Có — cấp controller | Truy vấn theo `id` và `candidate_id` hiện tại | `Controllers/CandidateController.cs:17,172-174,180` |
| `Candidate.AddEducation` | Có | Có — cấp controller | Gán `candidate_id` từ candidate hiện tại | `Controllers/CandidateController.cs:17,194-196,198-214` |
| `Candidate.DeleteEducation` | Có | Có — cấp controller | Truy vấn theo `id` và `candidate_id` hiện tại | `Controllers/CandidateController.cs:17,223-225,230` |
| `Candidate.UploadCv` | Có | Có — cấp controller | Candidate từ session; file record gán `candidate_id` này | `Controllers/CandidateController.cs:17,283-285,287-288,316-323` |
| `Candidate.SetDefaultCv` | Có | Có — cấp controller | CV truy vấn theo `id` và `candidate_id` hiện tại | `Controllers/CandidateController.cs:17,339-341,343-346` |
| `Candidate.DeleteCv` | Có | Có — cấp controller | CV truy vấn theo `id` và `candidate_id` hiện tại | `Controllers/CandidateController.cs:17,359-361,363-366` |
| `Candidate.SaveSkills` | Có | Có — cấp controller | Kỹ năng cập nhật cho candidate hiện tại | `Controllers/CandidateController.cs:17,448-450,452-485` |
| `Candidate.UpdateSkillLevels` | Có | Có — cấp controller | Kỹ năng tải và lưu theo candidate hiện tại | `Controllers/CandidateController.cs:17,500-502,504,513-520` |
| `Admin.ToggleUserStatus` | Có | Có — cấp controller Admin | Admin toàn hệ thống; chặn khóa Admin và tài khoản đang đăng nhập | `Controllers/AdminController.cs:13-14,69-70,73-79` |
| `Admin.ToggleCompanyVerification` | Có | Có — cấp controller Admin | Admin toàn hệ thống; công ty được nạp theo ID tồn tại | `Controllers/AdminController.cs:13-14,109-110,112-124` |
| `Admin.SaveSkill` | Có | Có — cấp controller Admin | Admin toàn hệ thống; validate category/ID | `Controllers/AdminController.cs:13-14,149-150,151-159` |
| `Admin.DeleteSkill` | Có | Có — cấp controller Admin | Admin toàn hệ thống; chỉ xóa khi không có liên kết | `Controllers/AdminController.cs:13-14,174-175,177-185` |
| `Admin.SaveSkillCategory` | Có | Có — cấp controller Admin | Admin toàn hệ thống; ID tìm trong bảng category | `Controllers/AdminController.cs:13-14,204-205,209-212` |
| `Admin.DeleteSkillCategory` | Có | Có — cấp controller Admin | Admin toàn hệ thống; chặn khi còn skill tham chiếu | `Controllers/AdminController.cs:13-14,220-221,223-225` |
| `Admin.SaveJobCategory` | Có | Có — cấp controller Admin | Admin toàn hệ thống; ID tìm trong bảng category | `Controllers/AdminController.cs:13-14,232-233,237-240` |
| `Admin.DeleteJobCategory` | Có | Có — cấp controller Admin | Admin toàn hệ thống; chặn khi còn job tham chiếu | `Controllers/AdminController.cs:13-14,249-250,252-254` |
| `Admin.ApproveJob` | Có | Có — cấp controller Admin | Admin toàn hệ thống; chỉ duyệt Pending, công ty phải verified | `Controllers/AdminController.cs:13-14,276-277,279-290` |
| `Application.Apply` | Có | Có — method | Candidate từ session; CV phải thuộc candidate; tin phải nhận hồ sơ | `Controllers/ApplicationController.cs:47-50,52-69` |
| `Application.Withdraw` | Có | Có — method | Application truy vấn theo ID và candidate hiện tại | `Controllers/ApplicationController.cs:198-201,203-208` |
| `Application.ChangeStatus` | Có | Có — method | Employer company ID + application thuộc job của company đó | `Controllers/ApplicationController.cs:421-424,426-437,606-615` |
| `Application.SaveNote` | Có | Có — method | Employer company ID + application thuộc job của company đó | `Controllers/ApplicationController.cs:449-452,454-463,606-615` |
| `Company.Edit` | Có | Có — method | Company membership hiện tại và member role phải có quyền sửa | `Controllers/CompanyController.cs:177-180,182-188` |
| `Job.Create` | Có | Có — method | Company suy ra từ user hiện tại; không nhận company ID từ form | `Controllers/JobController.cs:63-70`; `Services/JobService.cs:315-323` |
| `Job.Edit` | Có | Có — method | Service chỉ lấy tin thuộc công ty mà user là member có quyền quản lý | `Controllers/JobController.cs:117-128`; `Services/JobService.cs:391-399,498-502` |
| `Job.Pause` | Có | Có — method | Service đổi trạng thái qua truy vấn `ManageableJobs(userId)` | `Controllers/JobController.cs:174-180`; `Services/JobService.cs:465-467,485-496,500-503` |
| `Job.Resume` | Có | Có — method | Service đổi trạng thái qua truy vấn `ManageableJobs(userId)` | `Controllers/JobController.cs:183-189`; `Services/JobService.cs:470-472,485-503` |
| `Job.Close` | Có | Có — method | Service đổi trạng thái qua truy vấn `ManageableJobs(userId)` | `Controllers/JobController.cs:192-198`; `Services/JobService.cs:475-480,485-503` |
| `SavedJob.Toggle` | Có | Có — cấp controller Candidate | Bản ghi saved lọc theo candidate hiện tại; khi lưu mới xác nhận tin published | `Controllers/SavedJobController.cs:13-14,63-66,68-87` |

**Action thiếu `[AuthorizeRole]`:** `Account.Login` và `Account.Register` là hai POST duy nhất không có; cả hai được đánh dấu `[AllowAnonymous]`. Nếu yêu cầu được hiểu tuyệt đối không có ngoại lệ thì đây là hai action thiếu attribute theo literal rule; gắn role cho login/register sẽ làm mất khả năng đăng nhập/đăng ký công khai. Các POST còn lại đều có `[AuthorizeRole]` trực tiếp hoặc ở class.

**Ngoài POST:** `Account.Logout` là GET nhưng xóa session (`Controllers/AccountController.cs:48-52`); thao tác thay đổi trạng thái qua GET có thể bị kích hoạt ngoài ý muốn. Runtime/CSRF test: **chưa kiểm tra**.

## 2. Upload, lưu và tải CV

| Kiểm tra | Kết quả tĩnh | File:dòng |
|---|---|---|
| Đuôi file | Chỉ `.pdf`, `.doc`, `.docx`; lấy extension, lowercase rồi so whitelist | `Controllers/CandidateController.cs:22,291-300` |
| MIME upload | **Không kiểm tra MIME/content type của request.** Có kiểm tra magic bytes sơ bộ | `Controllers/CandidateController.cs:298-303,659-670` |
| Nội dung | PDF so 4 byte `%PDF`; DOC so OLE signature; DOCX chỉ kiểm tra hai byte `PK`, không parse ZIP/DOCX đầy đủ | `Controllers/CandidateController.cs:659-670` |
| Kích thước | Giới hạn trong action là 3 MiB qua `ContentLength` | `Controllers/CandidateController.cs:23,300-301` |
| Giới hạn IIS/.NET thực tế | `Web.config` chỉ đặt `targetFramework=4.8`; code comment dựa vào mặc định request 4 MB. Giới hạn inherited ở IIS/reverse proxy và behavior runtime: **chưa kiểm tra** | `Controllers/CandidateController.cs:23`; `Web.config:19` |
| Tên lưu | GUID dạng `N` + extension đã whitelist; không dùng tên client gửi | `Controllers/CandidateController.cs:309` |
| Thư mục | `~/App_Data/cvs/{candidateId}`; candidate ID lấy từ candidate hiện tại; đường dẫn vật lý tạo bằng `Server.MapPath` | `Controllers/CandidateController.cs:287-288,308-313` |
| Path traversal | Tên client không nối vào đường dẫn; ID lấy từ DB/session và extension whitelist. Qua luồng upload không có input tên file chèn `../`. Khi tải, path lấy từ `cvs.file_url` trong DB; path traversal nếu DB bị tamper: **chưa kiểm tra** | `Controllers/CandidateController.cs:291-310,404,424` |
| Ghi đè | GUID làm va chạm rất khó; không có check `File.Exists`/exclusive create trước `SaveAs`, nên bảo đảm không ghi đè tuyệt đối: **chưa kiểm tra**. Nếu SaveChanges DB lỗi thì file vừa tạo được xóa | `Controllers/CandidateController.cs:309-313,324-331` |
| Truy cập trực tiếp URL | Lưu dưới `App_Data`; comment code ghi IIS chặn direct access. Không thử HTTP trên IIS nên effective handler/runtime: **chưa kiểm tra** | `Controllers/CandidateController.cs:307-308` |
| Candidate tải/xem CV của mình | Hai action lọc theo `id` và `candidate_id` hiện tại trước `File(...)` | `Controllers/CandidateController.cs:396-412,416-434` |
| Employer tải CV từ application | Kiểm tra company của employer, nạp application theo company và chỉ sau đó mới tải CV | `Controllers/ApplicationController.cs:401-417,606-615` |

## 3. AccountController

- **Hash:** đăng ký gọi `BCrypt.Net.BCrypt.HashPassword(model.Password)`; login gọi `BCrypt.Net.BCrypt.Verify`. Overload bcrypt tự sinh salt ngẫu nhiên và lưu salt/parameters cùng hash mã hóa; không có cột salt rời trong entity. `Controllers/AccountController.cs:32,115`.
- **returnUrl:** action Login không nhận `returnUrl` và luôn redirect `Home/Index`; không redirect tới URL client cung cấp nên tại action này không cần `Url.IsLocalUrl`. `Controllers/AccountController.cs:26,45`.
- **Lộ email khi đăng nhập:** user không tồn tại, inactive hoặc password sai đều nhận cùng lỗi “Email hoặc mật khẩu không đúng.”; không phân biệt email có tồn tại. `Controllers/AccountController.cs:30-35`.
- **Khác:** Register báo “Email đã được sử dụng” khi email trùng; đây là enumeration qua đăng ký, không phải lỗi đăng nhập. `Controllers/AccountController.cs:83-86`.

## 4. Razor, Html.Raw và nội dung do người dùng nhập

- Đã tìm toàn bộ `Views/**/*.cshtml` với `Html.Raw`, `HtmlString`, `MvcHtmlString`, `WriteLiteral`, `Response.Write`: không có `Html.Raw` hoặc raw user content. Ba `MvcHtmlString.Create` trong `_Pagination.cshtml` chỉ tạo thuộc tính ARIA tĩnh (`tabindex`, `aria-disabled`, `aria-current`), không chứa input người dùng: `Views/Shared/_Pagination.cshtml:9,25,40`.
- Nội dung chính hiển thị bằng biểu thức Razor `@...`, mặc định HTML-encode:
  - Job `Description`, `Requirements`, `Benefits`: `Views/Job/Details.cshtml:120,127,135`.
  - Company description: `Views/Company/Details.cshtml:121`, `Views/Company/Profile.cshtml:223`; company description trên job: `Views/Job/Details.cshtml:241`.
  - Cover letter: `Views/Application/Details.cshtml:64`, `Views/Application/Review.cshtml:75`.
  - Recruiter note trong textarea employer review: `Views/Application/Review.cshtml:212`.
  - Candidate summary: `Views/Candidate/Profile.cshtml:85`, `Views/Application/Review.cshtml:65`; experience description: `Views/Candidate/Profile.cshtml:155`, `Views/Application/Review.cshtml:122`; headline: `Views/Candidate/Profile.cshtml:17`, `Views/Application/Review.cshtml:30`.
- Rà soát source không thấy lối render HTML thô cho các trường nêu trên. Browser/runtime XSS test: **chưa kiểm tra**.

## 5. Danh sách, tìm kiếm, N+1, Include, tracking và phân trang

| Luồng | Rà soát tĩnh | Kết luận |
|---|---|---|
| Job search | `IQueryable`, `AsNoTracking`, filter/Count, rồi `Skip/Take` trước `ToList`; projection lấy company fields trong query. Skill cards nạp bằng một query cho cả page | Phân trang ở DB; không có truy vấn per-job trong vòng lặp thấy được. `Services/JobService.cs:35-38,85-111,113-143` |
| Job details | Entity chính có Include company/category; skill query riêng và nhánh candidate chạy số query cố định cho một tin | Không phải N+1 theo từng dòng danh sách; số SQL thực tế: **chưa kiểm tra**. `Services/JobService.cs:149-155,178-200` |
| Employer MyJobs | `AsNoTracking`, projection có `applications.Count()`; `ToList` không có `Skip/Take` | Không có truy vấn per-job riêng thấy được trong C# projection; danh sách chưa phân trang. `Services/JobService.cs:431-462` |
| Candidate Application.Index | Scalar projection qua jobs/company/CV rồi `ToList`; không có `Skip/Take`, không gọi `AsNoTracking` | Không thấy N+1 trong projection scalar; EF không materialize entity để track trong projection này. Danh sách đơn chưa phân trang. `Controllers/ApplicationController.cs:111-153` |
| Employer Application.ByJob | Grouped counts một query; sau đó một query danh sách có projection scalar qua candidate; không có `Skip/Take` | Không thấy N+1 trong vòng lặp; toàn bộ applicants được nạp cùng lúc, chưa phân trang. `Controllers/ApplicationController.cs:229-271` |
| Employer Application.Review | Nạp application qua helper có Include graph; sau đó query riêng skills, experiences, educations, history cho một application | Số query hữu hạn cho một application, không phải N+1 theo danh sách; SQL/runtime count: **chưa kiểm tra**. `Controllers/ApplicationController.cs:303-317,325-362,606-615` |
| Admin Users | `AsNoTracking`; count trước; `Skip/Take` trước `ToList` | Phân trang tại DB. `Controllers/AdminController.cs:35-64` |
| Admin Companies | `AsNoTracking`, projection có `jobs.Count()` | Không thấy N+1 theo vòng lặp; không phân trang. `Controllers/AdminController.cs:92-106` |
| Admin Skills | `AsNoTracking`, projection có usage counts | Không thấy N+1 theo vòng lặp; không phân trang. `Controllers/AdminController.cs:129-146` |
| Admin Categories | `AsNoTracking`, projection có skill/job counts | Không thấy N+1 theo vòng lặp; không phân trang. `Controllers/AdminController.cs:193-202` |
| Admin PendingJobs | `AsNoTracking`, projection có `applications.Count()` | Không thấy N+1 theo vòng lặp; không phân trang. `Controllers/AdminController.cs:261-273` |

`Include` không cần thiết cho projection scalar trong các list trên; `Application.Details` và review dùng Include cho navigation được đọc (`Controllers/ApplicationController.cs:163-170,606-615`). Không xem SQL profiler/log, không đo dữ liệu lớn; execution plan và hiệu năng SQL thực tế: **chưa kiểm tra**. Các danh sách MyJobs, candidate applications, applicants theo job và Admin ngoài Users hiện chưa phân trang.

## 6. Đối chiếu từng chức năng trong MO-TA

“Hoàn chỉnh” nghĩa là có UI/backend cơ bản theo mô tả, không khẳng định runtime đã chạy. “Thiếu hẳn” với matching là chức năng tùy chọn trong MO-TA.

| Phía | Chức năng | Trạng thái | File liên quan |
|---|---|---|---|
| Client chung | Đăng ký tài khoản | Hoàn chỉnh | `Controllers/AccountController.cs:64-169`; `Models/RegisterViewModel.cs`; `Views/Account/Register.cshtml` |
| Client chung | Đăng nhập / đăng xuất | Hoàn chỉnh | `Controllers/AccountController.cs:18-52`; `Models/LoginViewModel.cs`; `Views/Account/Login.cshtml` |
| Client chung | Trang chủ, ô tìm nhanh | Hoàn chỉnh có lỗi nối địa điểm | `Controllers/HomeController.cs:11-14`; `Views/Home/Index.cshtml:20-62`; `Models/Job/JobSearchViewModel.cs:27-48` |
| Candidate | Quản lý hồ sơ, học vấn, kinh nghiệm, kỹ năng | Hoàn chỉnh | `Controllers/CandidateController.cs:29-240,440-520`; `Views/Candidate/Profile.cshtml`; `Views/Candidate/Edit.cshtml`; `Views/Candidate/Skills.cshtml` |
| Candidate | Upload nhiều CV, đặt mặc định | Hoàn chỉnh | `Controllers/CandidateController.cs:243-390`; `Views/Candidate/Cvs.cshtml`; `Scripts/candidate/cv-upload.js` |
| Candidate | Tìm kiếm theo tên việc | Hoàn chỉnh | `Services/JobService.cs:29-45`; `Models/Job/JobSearchViewModel.cs`; `Views/Job/Index.cshtml` |
| Candidate | Lọc ngành, thành phố, cấp bậc, loại hình, lương | Hoàn chỉnh cơ bản; thiếu work mode filter | `Services/JobService.cs:47-82`; `Models/Job/JobSearchViewModel.cs:30-48`; `Views/Job/Index.cshtml:39-75` |
| Candidate | Xem chi tiết job và company | Hoàn chỉnh | `Controllers/JobController.cs:38-44`; `Services/JobService.cs:149-258`; `Views/Job/Details.cshtml` |
| Candidate | Ứng tuyển bằng một CV và cover letter | Hoàn chỉnh | `Controllers/ApplicationController.cs:32-109`; `Models/Application/ApplicationApplyViewModel.cs`; `Views/Application/Apply.cshtml`; `Views/Job/Details.cshtml:66-91` |
| Candidate | Lưu tin yêu thích | Hoàn chỉnh qua Details/SavedJob; card danh sách không có nút | `Controllers/SavedJobController.cs:18-104`; `Views/Job/Details.cshtml:94-102`; `Views/SavedJob/Index.cshtml`; `Views/Shared/_JobCard.cshtml` |
| Candidate | Theo dõi đơn và trạng thái | Hoàn chỉnh | `Controllers/ApplicationController.cs:111-222`; `Views/Application/Index.cshtml`; `Views/Application/Details.cshtml` |
| Candidate (tùy chọn) | Gợi ý % matching | Thiếu hẳn | Chưa có `Services/MatchingService.cs`; cột có trong `DAL/applications.cs:29-31` |
| Employer | Quản lý hồ sơ công ty | Hoàn chỉnh | `Controllers/CompanyController.cs:128-240`; `Models/Company/`; `Views/Company/Profile.cshtml`, `Edit.cshtml` |
| Employer | Đăng tin tuyển dụng | Hoàn chỉnh cơ bản; tiêu chí chi tiết từng skill chưa nhập được | `Controllers/JobController.cs:49-98`; `Services/JobService.cs:315-347`; `Views/Job/Create.cshtml`, `_JobForm.cshtml` |
| Employer | Xem/sửa/tạm dừng/đóng tin | Hoàn chỉnh | `Controllers/JobController.cs:100-198`; `Services/JobService.cs:353-430,465-503`; `Views/Job/MyJobs.cshtml`, `Edit.cshtml` |
| Employer | Danh sách ứng viên theo job | Hoàn chỉnh | `Controllers/ApplicationController.cs:227-299`; `Views/Application/ByJob.cshtml` |
| Employer | Xem hồ sơ / tải CV ứng viên | Hoàn chỉnh | `Controllers/ApplicationController.cs:302-418`; `Views/Application/Review.cshtml` |
| Employer | Cập nhật trạng thái đơn theo luồng | Hoàn chỉnh | `Controllers/ApplicationController.cs:421-444`; `Constants/AppConstants.cs:63-120`; `Views/Application/Review.cshtml` |
| Employer | Ghi chú nội bộ | Hoàn chỉnh | `Controllers/ApplicationController.cs:449-476`; `Views/Application/Review.cshtml:208-216` |
| Employer (tùy chọn) | Xem % matching | Thiếu hẳn | Chưa có matching service/field hiển thị; schema có cột `DAL/applications.cs:29-31` |
| Admin | Đăng nhập admin | Hoàn chỉnh qua Account chung; role admin không đăng ký công khai | `Controllers/AccountController.cs:24-40,76-80`; `Filters/AuthorizeRoleAttribute.cs`; `Views/Account/Login.cshtml` |
| Admin | Quản lý tài khoản, khóa/mở khóa | Hoàn chỉnh | `Controllers/AdminController.cs:36-90`; `Views/Admin/Users.cshtml` |
| Admin | Quản lý danh mục kỹ năng | Hoàn chỉnh cơ bản; CRUD alias chưa có UI | `Controllers/AdminController.cs:129-190`; `Views/Admin/Skills.cshtml`; `DAL/skill_aliases.cs` |
| Admin | Quản lý nhóm kỹ năng và ngành nghề | Hoàn chỉnh | `Controllers/AdminController.cs:193-259`; `Views/Admin/Categories.cshtml` |
| Admin | Xác minh công ty | Hoàn chỉnh | `Controllers/AdminController.cs:92-127`; `Views/Admin/Companies.cshtml` |

Từ chối pending kèm lý do, Admin đóng từng tin published, CRUD alias trong Admin là backlog ở `CONTEXT-DOCUMENT-2.md`, không phải chức năng riêng trong bảng cốt lõi MO-TA.

## 7. Khoảng trống website tuyển dụng trong phạm vi yêu cầu

Độ khó/schema/module là ước lượng từ repo hiện tại. Không bao gồm tính năng ngoài phạm vi đã nêu trong yêu cầu.

| Khu vực / khoảng trống | Độ khó | Cần schema/EDMX? | Module | Căn cứ |
|---|---|---|---|---|
| Trang chủ: dropdown địa điểm gửi `location`, trong khi model/search nhận `City`; lựa chọn địa điểm không lọc kết quả. Số liệu 1,500+, 500+, 98% đang hard-code | Dễ | Không | D (layout) + B (search binding) | `Views/Home/Index.cshtml:43,82,95,109`; `Models/Job/JobSearchViewModel.cs:35`; `Services/JobService.cs:53-56` |
| Công ty: directory chỉ tìm tên; có thể thêm lọc thành phố/ngành nghề | Vừa | Không, city/industry đã có | A | `Controllers/CompanyController.cs:20-65`; `Views/Company/Index.cshtml:31-54`; `Models/Company/CompanyIndexViewModel.cs` |
| Job posting: employer cấu hình importance, weight, min proficiency, min years từng skill; cột đã có trong `job_skills` | Vừa | Không theo EDMX hiện tại | B | `Models/Job/JobFormViewModel.cs:102`; `Services/JobService.cs:332-341,405-421`; `Views/Job/_JobForm.cshtml` |
| Job posting: nhãn “Hết hạn” suy ra từ ExpiresAt trên MyJobs; không ghi status từ GET | Dễ | Không | B | `Models/Job/JobManageItemViewModel.cs:17-19`; `Views/Job/MyJobs.cshtml:57-60` |
| Tìm kiếm: lọc WorkMode/remote và sắp xếp theo lương/ngày; `work_mode` đã tồn tại nhưng chưa có filter/sort UI | Vừa | Không | B | `Models/Job/JobSearchViewModel.cs:27-48`; `Services/JobService.cs:40-82,91-110`; `Views/Job/Index.cshtml:39-75` |
| Lưu tin: thêm nút lưu trực tiếp trên mỗi job card | Dễ | Không | C | `Views/Shared/_JobCard.cshtml`; form hiện có trên `Views/Job/Details.cshtml:94-102` |
| Ứng tuyển/matching: tính một lần theo công thức đã chốt, lưu score và required counts; các cột đã tồn tại | Khó | Không theo EDMX hiện tại | C (service/application) + B (job skill criteria) | `Controllers/ApplicationController.cs:76-94`; `DAL/applications.cs:29-31`; `DAL/job_skills.cs`, `DAL/candidate_skills.cs` |
| Quản lý đơn: phân trang candidate applications và employer applicants; hiện hai list lấy toàn bộ bằng `ToList()` | Vừa | Không | C | `Controllers/ApplicationController.cs:122-135,245-271` |
| Admin: từ chối pending kèm lý do và hiển thị cho employer | Vừa | **Có** — thêm cột reason, script ALTER + Update Model from Database | D (Admin) + A (hạ tầng) + B (employer view) | `Controllers/AdminController.cs:262-297`; `Views/Admin/PendingJobs.cshtml`; `CONTEXT-DOCUMENT-2.md` mục 4 |
| Admin: đóng/gỡ từng tin published riêng với verification công ty | Vừa | Không nếu dùng status `closed` có sẵn | D | `Controllers/AdminController.cs:109-127,262-297`; `Constants/AppConstants.cs:30-40` |
| Admin: giao diện CRUD `skill_aliases` nếu rubric yêu cầu | Vừa | Không, bảng/entity đã có | D | `DAL/skill_aliases.cs`; chưa có action/view alias trong `Controllers/AdminController.cs`, `Views/Admin/` |

## 8. Web API — GET tối thiểu nếu rubric yêu cầu

Repo có Web API 2 config và route mặc định `api/{controller}/{id}` nhưng không có API controller (`App_Start/WebApiConfig.cs:10-23`; không có controller trong `Controllers/Api/`). Có thể dùng convention route hiện hữu, không cần thêm route.

1. `GET /api/JobsApi` — danh sách public; lọc keyword/category/city/level/employment/salary/page; chỉ `published`, chưa hết hạn; phân trang DB.
2. `GET /api/JobsApi/{id}` — chi tiết job public chưa hết hạn, public skills và company summary.
3. Nếu cần endpoint công ty: `GET /api/CompaniesApi` và `GET /api/CompaniesApi/{id}` — directory/details public.

Tạo DTO riêng; không trả EF entity. Không expose account/email candidate, CV URL, application, cover letter, recruiter note hoặc status nội bộ. Chỉ GET nếu yêu cầu đồ án chỉ cần minh chứng Web API. Theo convention đã có, controller names là `JobsApiController`/`CompaniesApiController`; không thêm route riêng. Đây là đề xuất, chưa triển khai.

## 9. Kiểm tra thủ công đề xuất — chưa chạy

### Candidate

1. Upload PDF/DOC/DOCX đúng chữ ký, file sai chữ ký, MIME giả và file trên 3 MiB — file hợp lệ được nhận; file còn lại bị từ chối; xác nhận server request-size limit tương thích.
2. Candidate A gọi DownloadCv/PreviewCv với ID CV của B — bị từ chối/404; A tải CV của mình — tải được.
3. Gửi `<script>` trong summary, experience description, cover letter — khi xem profile/application, hiển thị như text và không chạy script.
4. Ứng tuyển hai lần cùng job — lần đầu tạo một đơn + history; lần sau không tạo bản ghi trùng.

### Employer

1. Employer A đổi ID application/job/CV sang dữ liệu employer B — không đọc/tải/sửa được dữ liệu B.
2. Gửi recruiter note có HTML/script — trong review và khi sửa lại note, hiển thị như text.
3. Nhiều applicants cho một job — sau khi bổ sung phân trang, mỗi trang trả đúng page size; hiện danh sách chưa phân trang.
4. Mở MyJobs với tin quá hạn — nhãn mong đợi “Hết hạn” suy ra từ ngày, status DB giữ nguyên.

### Admin

1. Gọi từng POST quản trị không có token hoặc role không phải admin — bị từ chối.
2. Duyệt tin công ty chưa verified — bị từ chối; tin pending của công ty verified — thành published.
3. Khóa user đang có session ở trình duyệt khác — session cũ phải bị từ chối sau khi có kiểm tra status; code hiện chưa kiểm tra DB status.
4. Users trả tối đa 20 bản ghi/trang; Companies/Skills/Pending Jobs hiện chưa phân trang.

## 10. Chưa kiểm tra được

- Truy cập URL trực tiếp tới file trong `App_Data` qua IIS; mới kiểm tra vị trí lưu và comment trong code.
- Effective upload request-size limit ở IIS/reverse proxy môi trường chạy.
- XSS runtime trên browser; phần Razor được kết luận từ source encoding.
- SQL EF6 thực tế, số round trip, execution plan và hiệu năng với dữ liệu lớn.
- Tái tạo va chạm GUID/ghi đè file runtime; code không có exclusive-create guard.
- Tình trạng ẩn danh của 11 CV Git-tracked đã được nêu tại `docs/AUDIT-REPORT.md`.

