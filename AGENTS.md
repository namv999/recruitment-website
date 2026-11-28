# AGENTS.md — Quy tắc cho AI agent

Dự án: Website Quản lý Tin Tuyển dụng Nhân sự (đồ án nhóm 4 người).
Stack: ASP.NET MVC 5, .NET Framework 4.8, EF6 Database-First (EDMX trong DAL/), SQL Server, Session auth tự viết theo bảng users (admin/employer/candidate), mật khẩu BCrypt. KHÔNG dùng ASP.NET Core / Identity / Code-First.

Đọc trước khi làm: CONVENTIONS.md, TEAM_SETUP*.md, MO-TA*.md, docs/AUDIT-REPORT*.md.

Ràng buộc cứng
1. Chỉ làm đúng phạm vi prompt. Lỗi ngoài phạm vi ghi vào báo cáo cuối, không tự sửa.
2. Không sửa trực tiếp: DAL/*.edmx, *.Designer.cs, Web.config, Global.asax, App_Start/*.cs, trừ khi prompt cho phép rõ từng file. Cần đổi schema thì viết script T-SQL vào docs/sql/ và ghi hướng dẫn "chạy script + Update Model from Database".
3. Không thêm route riêng. Dùng {controller}/{action}/{id}.
4. Role/status dùng Constants/AppConstants.cs, không gõ literal.
5. ViewModel ở Models/{Module}/. Logic nhiều bước đặt trong Services/. Controller chỉ nhận request, validate, gọi service, trả View/Redirect.
6. Mọi POST có [ValidateAntiForgeryToken] + [AuthorizeRole] (trừ Login/Register). Kiểm tra ownership ở server. Không tin ID từ client.
7. Lưu tin / ứng tuyển dùng form POST + redirect + TempData, không AJAX.
8. CSS/JS đúng Content/css/{module}/, Scripts/{module}/; class có prefix module; không đè Bootstrap/site.css. Khi sửa file JS, tăng số version ?v= ở nơi nạp.
9. File mới phải khai báo Compile/Content Include trong recruitment-website.csproj, không để trùng.
10. Không xóa cứng dữ liệu nghiệp vụ (user, job, application, company): dùng cột status. Ngoại lệ: Admin xóa skill/category/skill group CHƯA được tham chiếu.
11. Không commit connection string, mật khẩu thật, CV thật. Không tự commit nếu chưa được yêu cầu.
12. Không thêm NuGet package nếu chưa nêu lý do.

Razor (lỗi hay gặp)
- Đã ở trong khối code (@{ }, if { }, foreach { }) thì KHÔNG gõ @ trước if/foreach/Html. Sau khi sửa View phải đọc lại, đếm dấu { } cho cân.
- Không dùng Html.Raw cho nội dung người dùng nhập.
- Biên dịch View được kiểm tra khi build (MvcBuildViews=true). Nếu không build được, ghi rõ "CHƯA BIÊN DỊCH RAZOR" và liệt kê View người dùng phải mở trên trình duyệt.

Nghiệp vụ đã chốt
- Tin employer tạo vào pending, Admin duyệt mới published.
- Tin quá expires_at: không hiển thị công khai, không cho ứng tuyển. KHÔNG ghi status='expired' trong request GET; employer thấy nhãn "Hết hạn" suy ra từ ngày.
- Matching: score = 100 * tổng weight kỹ năng của tin mà ứng viên đáp ứng (proficiency >= min_proficiency và years >= min_years) / tổng weight của tin. required_matched/required_total chỉ đếm importance='required'. Tin không có kỹ năng → NULL. Tính 1 lần khi ứng tuyển, lưu vào applications. Đặt trong Services/MatchingService.cs.
- Đổi trạng thái đơn theo luồng hợp lệ, mỗi lần đổi ghi application_status_history bằng C#.
- Không hiển thị email đăng nhập (users.email) ở trang công khai.
- Không làm: chat, email/thông báo, social login, thanh toán, mobile app.

Quy trình
- Không build được bằng dotnet msbuild (thiếu WebApplication targets). KHÔNG cố build. Tự rà: view có action, action có view, link không chết, using đủ, csproj đủ.
- Báo cáo cuối ngắn, ngay trong phản hồi: (1) file tạo/sửa + lý do 1 dòng, (2) việc cần chủ hạ tầng làm, (3) test thủ công theo role kèm kết quả mong đợi, (4) rủi ro/việc ngoài phạm vi, (5) mục chưa làm và vì sao.