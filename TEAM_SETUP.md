# Thiết lập môi trường nhóm

## Tài khoản kiểm thử demo

Các tài khoản dưới đây chỉ dành cho database demo. Mật khẩu demo chung là `123456`.

| Vai trò | Email | Mật khẩu demo |
|---|---|---|
| Employer | `employer1@fpt-example.com` | `123456` |
| Candidate | `candidate1@gmail-example.com` | `123456` |
| Admin | `admin@recruitment-example.com` | `123456` |

## Tạo tài khoản trong database

1. Tạo BCrypt hash theo [README seed](docs/sql/README-seed.md).
2. Thay placeholder `{HASH_123456}` trong `docs/sql/seed-demo-accounts.sql` bằng hash vừa tạo.
3. Chạy script trên database demo. Script upsert tài khoản theo email, nên có thể chạy lại.
4. Đăng nhập bằng một trong ba tài khoản ở trên.

Không dùng các tài khoản/mật khẩu demo ở môi trường thật.

## Cấu hình gửi email OTP khôi phục mật khẩu

1. Sao chép `Smtp.config.example` thành `Smtp.config` ở thư mục gốc dự án.
2. Với Gmail, bật xác minh 2 bước trong Google Account rồi tạo App Password trong mục Security > App passwords. Điền địa chỉ Gmail và App Password 16 ký tự vào `Smtp.config`; không dùng mật khẩu Gmail thông thường.
3. `Smtp.config` được Git bỏ qua. Khi thiếu file hoặc `Smtp:Enabled` là `false`, email không được gửi thật và mã OTP được ghi vào cửa sổ Output của Visual Studio để phát triển.
4. OTP có hiệu lực 10 phút, được gửi lại sau cooldown 60 giây; tối đa 5 yêu cầu mỗi giờ cho một tài khoản.
