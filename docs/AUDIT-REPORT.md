# Báo cáo rà soát repository

**Ngày rà soát:** 28/11/2026  
**Nhánh:** `feature/docs-audit-report` (tạo từ `develop`, commit nền `6825b57`)  
**Phạm vi:** đối chiếu mã hiện có với `CONVENTIONS.md`, `CONTEXT-DOCUMENT-2.md`, `TEAM_SETUP_2.md`, `MO-TA-CHUC-NANG.md`, cùng quy tắc `AGENTS.md` được cung cấp trong hội thoại. Chưa có `AUDIT-REPORT` trước lần rà soát này. Không thay đổi mã ứng dụng.

## Tóm tắt

- Các luồng Company, đăng tin/tìm việc, hồ sơ ứng viên, ứng tuyển, lưu tin và quản trị cơ bản hiện đã có trong repo. `CONTEXT-DOCUMENT-2.md` đã cũ ở phần Company: `CompanyController` cùng các view công khai và chỉnh sửa hồ sơ đã tồn tại.
- Các luồng POST chính đang dùng AntiForgeryToken và role filter; truy vấn hồ sơ candidate theo user đăng nhập, truy vấn application/job của employer theo company membership.
- Các khoảng trống ưu tiên cao: chưa có MatchingService; employer chưa cấu hình tiêu chí cho từng kỹ năng của tin; phiên session không được kiểm tra lại trạng thái tài khoản; thao tác trạng thái application còn nằm trong controller.
- Không tìm thấy API controller. `MO-TA-CHUC-NANG.md` không yêu cầu API nên cần chốt đây có phải yêu cầu bàn giao riêng hay không.
- `recruitment-website.csproj` hiện chỉ có một Compile Include cho mỗi `LoginViewModel.cs` và `RegisterViewModel.cs`; ghi chú duplicate trong tài liệu tiến độ không còn khớp với repo hiện tại.

## Phát hiện

### Cao — session vẫn được chấp nhận sau khi tài khoản bị khóa

`BaseController` chỉ xem session có `UserId` là đã đăng nhập, còn `AuthorizeRoleAttribute` chỉ kiểm tra `UserRole` trong session. Hai nơi không đọc lại `users.status`. Vì vậy, user đã đăng nhập có thể tiếp tục gửi request sau khi Admin chuyển trạng thái tài khoản sang inactive, cho đến khi session hết hạn/đăng xuất. Đây cũng là rủi ro đã được nêu trong `CONTEXT-DOCUMENT-2.md`.

**Vị trí:** `Controllers/BaseController.cs:16-47`, `Filters/AuthorizeRoleAttribute.cs:15-20`, thao tác khóa tài khoản tại `Controllers/AdminController.cs:70-90`.

### Cao — file CV cá nhân đang được Git theo dõi

Có 11 file PDF/DOCX dưới `App_Data/cvs/` nằm trong danh sách Git tracked. Chưa xác minh được đây là dữ liệu mẫu đã khử định danh. Cần chủ repo xác nhận trước khi chia sẻ/push; nếu chứa CV thật thì xử lý theo quy trình bảo vệ dữ liệu của nhóm. Không mở hoặc sao chép nội dung CV trong lần rà soát này.

**Vị trí:** `App_Data/cvs/`.

### Cao — chưa tính và lưu điểm matching khi ứng tuyển

Schema `applications` đã có `match_score`, `required_matched`, `required_total`, nhưng không tìm thấy `MatchingService` hoặc chỗ gán các cột này. Action Apply tạo application và lịch sử trạng thái ban đầu nhưng không tính điểm. Chức năng matching trong mô tả là phần thêm không bắt buộc; quy tắc matching đã chốt ở yêu cầu dự án thì chưa được triển khai.

**Vị trí:** `Controllers/ApplicationController.cs:76-94`, `DAL/applications.cs:29-31`; chưa có file `Services/MatchingService.cs`.

### Cao — tiêu chí kỹ năng của tin chưa cấu hình được theo từng kỹ năng

`JobFormViewModel` chỉ nhận `SelectedSkillIds`. Khi thêm kỹ năng, `JobService` gán mặc định `required`, weight 5, proficiency 1, years 0; khi sửa chỉ đồng bộ ID và giữ nguyên tiêu chí hiện có. Employer không thể nhập/điều chỉnh `importance`, `weight`, `min_proficiency`, `min_years` qua giao diện.

**Vị trí:** `Models/Job/JobFormViewModel.cs:102`, `Services/JobService.cs:332-341,405-421`, `Views/Job/_JobForm.cshtml`.

### Trung bình — logic chuyển trạng thái application chưa tách khỏi Controller

Luồng đổi trạng thái có kiểm tra transition hợp lệ và ghi `application_status_history`, nhưng phần điều phối đổi trạng thái và ghi lịch sử nằm trong helper của `ApplicationController`. Điều này chưa theo quy tắc dự án đặt logic nhiều bước trong `Services/`.

**Vị trí:** `Controllers/ApplicationController.cs:424-444,483-501`. Việc ghi lịch sử hiện đã có.

### Trung bình — employer chưa thấy nhãn “Hết hạn” suy ra từ ngày

Tin hết hạn đã bị loại khỏi truy vấn công khai và bị chặn ở luồng Apply. Không ghi `status='expired'` trong GET là đúng quy tắc đã chốt. Tuy nhiên, màn hình quản lý tin hiển thị `StatusLabel` từ `jobs.status` và ngày hết hạn riêng; ViewModel chưa suy ra nhãn “Hết hạn” từ `ExpiresAt`, nên tin có status published nhưng quá hạn vẫn có thể mang nhãn trạng thái cũ.

**Vị trí:** `Models/Job/JobManageItemViewModel.cs:19`, `Views/Job/MyJobs.cshtml:57-60`, lọc/chặn hết hạn tại `Services/JobService.cs:38,165,609` và `Controllers/ApplicationController.cs:515-516`.

### Trung bình — Admin chưa có từ chối tin kèm lý do hoặc xử lý riêng tin đã đăng

Admin hiện có danh sách pending và duyệt tin. Chưa có action/view để từ chối pending kèm lý do; cũng chưa có luồng Admin đóng/gỡ một tin đã published riêng với thao tác xác minh công ty. Schema hiện chưa có trường lưu lý do từ chối; nếu bổ sung cần chủ file hạ tầng tạo script SQL ALTER và cập nhật EDMX.

**Vị trí:** `Controllers/AdminController.cs:262-297`, `Views/Admin/PendingJobs.cshtml`.

### Thấp — một số role/status vẫn viết literal ngoài Constants

`AccountController` so sánh role `candidate` và trạng thái `active` bằng chuỗi trực tiếp; partial badge cũng switch bằng literal application status. Việc này trái quy ước dùng `Constants/AppConstants.cs`.

**Vị trí:** `Controllers/AccountController.cs:30,57,117`, `Views/Shared/_ApplicationStatusBadge.cshtml:9-28`.

### Thấp — tài liệu setup còn tham chiếu tên tài liệu cũ

`TEAM_SETUP_2.md` hướng dẫn chạy `db_recruitment_1.md` và tham chiếu `MO-TA.md`; các tên này không khớp với tài liệu được cung cấp hiện tại (`db_recruitment_1_script.sql`, `MO-TA-CHUC-NANG.md`). Cần chỉnh tài liệu setup khi chủ tài liệu cập nhật hướng dẫn.

## Hạng mục đã đối chiếu

- **Company:** đã có danh sách/chi tiết công khai, trang profile và sửa thông tin; thao tác sửa kiểm tra company membership/role. Liên kết Company trong layout có đích xử lý.
- **Apply:** đã có nút trên Job Details, form POST AntiForgeryToken, kiểm tra CV thuộc candidate, chặn application trùng và chặn tin đóng/hết hạn.
- **Saved jobs:** Job Details và danh sách tin đã lưu dùng form POST + AntiForgeryToken + redirect/TempData. `Scripts/candidate/saved-job.js` còn logic AJAX cũ nhưng selector `.saved-toggle-btn` không được hai view này sử dụng; script không bắt các form hiện tại. `_JobCard.cshtml` chưa có nút lưu tin.
- **Application history:** tạo đơn và chuyển trạng thái đều ghi `application_status_history`.
- **Hết hạn:** lọc tin khỏi truy vấn công khai và chặn Apply theo `expires_at`; không cập nhật status trong GET là đúng quy tắc. Nhãn hết hạn ở màn hình employer còn thiếu.
- **Admin taxonomy:** xóa thật skill/category/skill group chưa được tham chiếu là ngoại lệ được phép theo quy tắc hiện hành.
- **Project file:** không thấy Compile Include trùng cho Login/Register ViewModel. Không sửa file `.csproj`.
- **Route/API:** giữ route MVC mặc định; không thấy API controller. Phạm vi API chưa rõ trong mô tả chức năng hiện có.

## Build

**CHƯA BUILD.** Đã thử `dotnet msbuild recruitment-website.sln /t:Build /p:Configuration=Debug`; MSBuild dừng trước bước compile vì thiếu `Microsoft.WebApplication.targets` tại `C:\Program Files\dotnet\sdk\9.0.320\Microsoft\VisualStudio\v17.0\WebApplications\`. Cần mở solution bằng Visual Studio có workload ASP.NET and web development/WebApplication targets rồi build lại. Đây là giới hạn môi trường build, chưa kết luận mã nguồn compile thành công hay thất bại.

## Checklist kiểm tra thủ công

### Candidate

1. Đăng nhập candidate, mở Job Details của tin published còn hạn, chọn ứng tuyển và gửi CV thuộc chính hồ sơ đó — đơn được tạo, trạng thái đầu tiên là applied, có lịch sử.
2. Thử ứng tuyển lại cùng tin — bị chặn và không tạo đơn thứ hai.
3. Mở tin đã lưu rồi bỏ lưu — danh sách saved jobs thay đổi sau redirect và có flash message.
4. Mở hồ sơ/CV của candidate khác bằng cách sửa ID — server không trả dữ liệu của người khác.
5. Khóa tài khoản candidate đang có session bằng Admin rồi thử tiếp tục request — hiện tại có khả năng request vẫn được chấp nhận; xác nhận lại sau khi khắc phục session invalidation.

### Employer

1. Tạo tin mới — trạng thái pending; tin chưa xuất hiện công khai trước khi Admin duyệt.
2. Sửa/tạm dừng/mở lại/đóng tin thuộc công ty mình — dữ liệu đổi đúng luồng; thử ID tin công ty khác — bị từ chối.
3. Mở đơn ứng tuyển của tin mình, chuyển trạng thái hợp lệ — application và status history cùng cập nhật; chuyển sai bước — bị từ chối.
4. Thử thay đổi công ty hoặc application ID trên request — không xem/tải dữ liệu của công ty khác.
5. Kiểm tra sửa tiêu chí importance/weight/proficiency/years của kỹ năng tin — giao diện hiện tại chưa cung cấp các trường này.

### Admin

1. Duyệt tin pending của công ty đã xác minh — tin thành published và xuất hiện công khai.
2. Duyệt tin của công ty chưa xác minh — thao tác bị từ chối.
3. Khóa tài khoản đang đăng nhập — thao tác bị chặn; kiểm tra một session đã đăng nhập của user khác sau khi bị khóa — hiện tại session cũ chưa bị thu hồi.
4. Thử từ chối tin pending kèm lý do hoặc đóng tin published từ màn hình Admin — hiện chưa có luồng này.
5. Xóa skill/category/skill group chưa được tham chiếu — thao tác được phép; loại đang được tham chiếu phải bị chặn.

## Việc cần xác nhận/phối hợp

- Nếu triển khai lý do từ chối, chủ file hạ tầng chạy script SQL ALTER riêng và Update Model from Database; không sửa EDMX trực tiếp ngoài người phụ trách.
- Xác nhận CV đã tracked có phải dữ liệu giả/đã khử định danh không.
- Chốt API controller có thuộc yêu cầu đồ án hay không; mô tả chức năng hiện tại chưa liệt kê.
- Cập nhật `TEAM_SETUP_2.md` về tên script DB và tên tài liệu mô tả chức năng.

