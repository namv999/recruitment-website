# Tài khoản demo

`seed-demo-accounts.sql` tạo hoặc cập nhật ba tài khoản demo, đặt trạng thái `active`, và dùng chung mật khẩu demo `123456`. Đây là tài khoản dùng cho môi trường demo; không dùng thông tin này cho dữ liệu thật.

Script dùng placeholder BCrypt có chủ ý. Trước khi chạy, tạo hash bằng thư viện BCrypt.Net-Next có sẵn trong dự án rồi thay **mọi** `{HASH_123456}` trong file SQL bằng kết quả hash. Không thay bằng mật khẩu rõ.

Trong Visual Studio, mở project rồi chạy đoạn C# sau trong Immediate Window (hoặc một console tạm tham chiếu `BCrypt-Net-Next.dll`):

```csharp
BCrypt.Net.BCrypt.HashPassword("123456")
```

Sao chép chuỗi `$2a$...`/`$2b$...` được in ra vào file SQL, rồi chạy script trên database demo. Script có thể chạy lại; các email được cập nhật thay vì chèn trùng.
