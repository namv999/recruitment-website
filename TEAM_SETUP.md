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
