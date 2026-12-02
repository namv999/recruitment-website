# Seed dữ liệu demo

`seed-demo-data.sql` tạo dữ liệu minh họa cho `recruitment_db`. Chạy trong SSMS sau khi chọn đúng database demo. Nội dung chỉ phục vụ kiểm thử; không dùng tại môi trường thật.

## Thứ tự chuẩn bị và chạy

1. Tạo database `recruitment_db` và chạy `recruitment_db.sql` trong SSMS. Đây là schema đã generate, có các cột Batch 4 trên `jobs` và bảng `news_articles`.
2. Chạy `seed-demo-accounts.sql` sau khi thay placeholder `{HASH_123456}` theo hướng dẫn trong file này. Đây là bước cung cấp các tài khoản demo gốc.
3. Nếu dùng một database được tạo từ schema cũ thay vì `recruitment_db.sql`, chạy các script `ALTER`/`CREATE` Batch 4 để bổ sung `jobs.reject_reason`, `jobs.rejected_at`, `jobs.closed_by_admin` và bảng `news_articles`. Không chạy lại các DDL này trên database đã có sẵn chúng.
4. Chọn `recruitment_db`, mở và chạy `seed-demo-data.sql`.

### Chuẩn bị hash cho tài khoản demo gốc

`seed-demo-accounts.sql` cố ý dùng placeholder `{HASH_123456}`. Trong môi trường demo, mở project trong Visual Studio rồi chạy dòng sau trong Immediate Window (hoặc console tạm có tham chiếu `BCrypt-Net-Next.dll`):

```csharp
BCrypt.Net.BCrypt.HashPassword("123456")
```

Thay mọi `{HASH_123456}` trong `seed-demo-accounts.sql` bằng kết quả BCrypt rồi chạy file đó. Không lưu mật khẩu rõ hoặc hash tài khoản thật trong repo. Script `seed-demo-data.sql` chỉ sao chép hash hiện có từ `employer1@fpt-example.com`.

Script dữ liệu lấy nguyên `password_hash` từ tài khoản `employer1@fpt-example.com` đã được tạo ở bước 2; nếu tài khoản đó không tồn tại, script dừng trước khi ghi dữ liệu. Tám employer và mười ứng viên `@demo-example.com` dùng chung hash đó, đăng nhập bằng mật khẩu demo `123456`. Tài khoản gốc `employer1@fpt-example.com` chỉ là nguồn hash; dùng `nhatuyendung1@demo-example.com` đến `nhatuyendung8@demo-example.com` cho kịch bản employer.

Seed tạo 8 công ty (6 xác minh), 20 tin (18 `published`, gồm hai tin sắp hết hạn và một tin có `expires_at` đã qua; thêm một `pending` và một `draft` bị từ chối), 10 ứng viên có các tổ hợp kỹ năng khác nhau, 12 đơn với lịch sử trạng thái và 14 bài tin tức (12 `published`, một `draft`, một `archived`). Mỗi bài tin seed có ảnh bìa trong `Content/images/news/`; các ảnh này phải được phát hành cùng ứng dụng để URL trong database hoạt động. Giá trị status, level, employment type, work mode, importance và company size dùng các giá trị có trong `Constants/AppConstants.cs` và EDMX. Các ngày hết hạn được tính tương đối từ lúc chạy script.

`applications.cv_id` là bắt buộc theo EDMX. Vì vậy script tạo một bản ghi CV giữ chỗ cho mỗi ứng viên có đơn; `file_url` trỏ tới `~/App_Data/cvs/demo-seed-placeholder/NOT_PRESENT/`, thư mục không được tạo bởi script. **Tải CV của các đơn seed sẽ báo không tìm thấy tệp.** Không chép CV thật vào đường dẫn này. Số điện thoại company member là số giữ chỗ `0000000001`–`0000000008`, không thể gọi.

Script có transaction, `XACT_ABORT`, kiểm tra theo email/tax code/slug/title và khóa ứng viên-tin, nên chạy lại không tạo bản sao. Các công ty dùng mã thuế số giả lập `9900000001`–`9900000008`; không đại diện cho doanh nghiệp thật. Script cập nhật ảnh bìa cho sáu bài cũ và tạo thêm tám bài dùng các ảnh còn lại.

## Xóa dữ liệu demo

Chỉ thực hiện trên database demo sau khi kiểm tra các bản ghi. Nhận diện tài khoản seed qua `users.email LIKE '%@demo-example.com'`; công ty dùng mã thuế `9900000001`–`9900000008`; danh mục/kỹ năng/tin dùng slug bắt đầu `demo-`. Xóa theo thứ tự FK dưới đây. Đoạn lệnh bỏ qua danh mục và kỹ năng nếu có dữ liệu khác đang tham chiếu chúng.

```sql
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @DemoUsers TABLE(id BIGINT PRIMARY KEY);
INSERT @DemoUsers SELECT id FROM dbo.users WHERE email LIKE N'%@demo-example.com';
DECLARE @DemoCandidates TABLE(id BIGINT PRIMARY KEY);
INSERT @DemoCandidates SELECT id FROM dbo.candidates WHERE user_id IN (SELECT id FROM @DemoUsers);
DECLARE @DemoJobs TABLE(id BIGINT PRIMARY KEY);
INSERT @DemoJobs SELECT id FROM dbo.jobs WHERE slug LIKE N'demo-%';
DECLARE @DemoApplications TABLE(id BIGINT PRIMARY KEY);
INSERT @DemoApplications SELECT id FROM dbo.applications
WHERE candidate_id IN (SELECT id FROM @DemoCandidates) OR job_id IN (SELECT id FROM @DemoJobs);

DELETE FROM dbo.application_status_history WHERE application_id IN (SELECT id FROM @DemoApplications);
DELETE FROM dbo.applications WHERE id IN (SELECT id FROM @DemoApplications);
DELETE FROM dbo.saved_jobs WHERE candidate_id IN (SELECT id FROM @DemoCandidates)
  OR job_id IN (SELECT id FROM @DemoJobs);
DELETE FROM dbo.cvs WHERE candidate_id IN (SELECT id FROM @DemoCandidates)
  AND file_url LIKE N'~/App_Data/cvs/demo-seed-placeholder/NOT_PRESENT/%';
DELETE FROM dbo.candidate_skills WHERE candidate_id IN (SELECT id FROM @DemoCandidates);
DELETE FROM dbo.candidates WHERE id IN (SELECT id FROM @DemoCandidates);

DELETE FROM dbo.job_skills WHERE job_id IN (SELECT id FROM @DemoJobs);
DELETE FROM dbo.jobs WHERE id IN (SELECT id FROM @DemoJobs);
DELETE FROM dbo.news_articles WHERE title IN
 (N'Kỹ năng nền tảng trong hành trình nghề nghiệp IT',N'Kỹ năng mềm giúp phối hợp hiệu quả',
  N'Làm việc nhóm trong các dự án phần mềm',N'Chuẩn bị cho buổi phỏng vấn đầu tiên',
  N'Chuẩn bị hồ sơ ứng tuyển công nghệ',N'Cách viết CV công nghệ rõ ràng và thuyết phục',
  N'Tìm hiểu mô hình làm việc linh hoạt',N'Bắt đầu làm việc từ xa hiệu quả',
  N'Khám phá cơ hội nghề nghiệp trong ngành logistics',N'Cơ hội nghề nghiệp trong lĩnh vực nhân sự y tế',
  N'Phát triển nghề nghiệp trong kế toán tài chính',N'Cách trao đổi về mức lương khi phỏng vấn',
  N'Ghi chú bản nháp về định hướng nghề nghiệp',N'Lưu trữ: góc nhìn về học tập liên tục');
DELETE FROM dbo.company_members WHERE user_id IN (SELECT id FROM @DemoUsers)
  OR company_id IN (SELECT id FROM dbo.companies WHERE tax_code BETWEEN N'9900000001' AND N'9900000008');
DELETE FROM dbo.companies WHERE tax_code BETWEEN N'9900000001' AND N'9900000008';
DELETE FROM dbo.skills WHERE slug LIKE N'demo-%'
  AND NOT EXISTS(SELECT 1 FROM dbo.job_skills js WHERE js.skill_id=skills.id)
  AND NOT EXISTS(SELECT 1 FROM dbo.candidate_skills cs WHERE cs.skill_id=skills.id);
DELETE FROM dbo.job_categories WHERE slug LIKE N'demo-%'
  AND NOT EXISTS(SELECT 1 FROM dbo.jobs j WHERE j.category_id=job_categories.id);
DELETE FROM dbo.users WHERE id IN (SELECT id FROM @DemoUsers)
  AND NOT EXISTS(SELECT 1 FROM dbo.application_status_history h WHERE h.changed_by=users.id)
  AND NOT EXISTS(SELECT 1 FROM dbo.news_articles n WHERE n.created_by=users.id);

COMMIT TRANSACTION;
```

Lệnh trên xóa tài khoản có email demo và dữ liệu gắn với chúng; nó không xóa ba tài khoản gốc `@fpt-example.com`, `@gmail-example.com`, `@recruitment-example.com`. Các bài tin seed do tài khoản admin gốc tạo nên được nhận diện bằng 14 tiêu đề cụ thể. Script seed có thể chạy lại để cập nhật ảnh bìa cho các bài hiện có.

## Lưu ý về schema

`recruitment_db.sql` có CHECK constraint cho status, level, employment type, work mode, importance, company size, education, proficiency và weight. Các giá trị trong seed khớp các constraint đó. Script cũng dừng nếu thiếu bảng `news_articles` hoặc ba cột Batch 4 trên `jobs`.
