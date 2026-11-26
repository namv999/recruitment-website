# UI-GUIDE-company.md

Phạm vi: thiết kế 3 View của module Company. Backend (Controller, ViewModel) đã xong, Agent KHÔNG sửa.

## 1. File được tạo / sửa
- Views/Company/Index.cshtml
- Views/Company/Details.cshtml
- Views/Company/Profile.cshtml
- Content/css/company/company.css (file đã tồn tại, chỉ thêm nội dung)
- Scripts/company/company.js (tuỳ chọn, chỉ cho tương tác phía trình duyệt như xem trước ảnh logo)

KHÔNG sửa: _Layout.cshtml, site.css, site.js, bất kỳ file .cs nào, Web.config, RouteConfig.cs.
Sau khi tạo View, báo Nam để Include vào .csproj.

## 2. Quy tắc bắt buộc
- Không AJAX ($.ajax, fetch, XMLHttpRequest). Chỉ form GET/POST thường.
- Không logic nghiệp vụ trong Razor, không truy vấn DbContext trong View.
- Class CSS của module bắt buộc prefix `company-`. Không viết đè .btn, .card, .form-control...
- Khai báo CSS/JS qua section của _Layout: `@section styles { ... }` và `@section scripts { ... }`.
- Tái sử dụng trước khi tự viết: kiểm tra Views/Shared/ (_Pagination.cshtml, PaginationViewModel) xem dùng được cho phân trang không. Nếu shape không khớp thì dùng markup riêng và báo lại, không sửa partial dùng chung.
- Không hardcode chuỗi trạng thái hay nhãn. Dùng `recruitment_website.Constants`: JobLevel.Label(), EmploymentType.Label(), CompanySizeRange.All.
- TempData["Success"/"Error"/"Warning"/"Info"] đã được _Layout hiển thị. View không tự render lại.
- Ảnh logo: luôn `@Url.Content(Model.LogoUrl)` (giá trị dạng ~/Content/uploads/logos/xxx.png).

## 3. Route
| URL | Action | Truy cập | View | Model |
|---|---|---|---|---|
| /Company?keyword=&page= | Index (GET) | Mọi người | Index.cshtml | CompanyIndexViewModel |
| /Company/Details/{id} | Details (GET) | Mọi người | Details.cshtml | CompanyDetailViewModel |
| /Company/Profile | Profile (GET) | Chỉ employer | Profile.cshtml | CompanyProfileViewModel |
| /Company/Profile | Profile (POST) | Chỉ employer | Profile.cshtml (khi lỗi) | CompanyProfileViewModel |

Dùng Url.Action("Details", "Company", new { id = ... }). Không hardcode đường dẫn.
Link sang tin tuyển dụng: Url.Action("Details", "Job", new { id = ... }).

## 4. Hợp đồng dữ liệu (namespace recruitment_website.Models.Company)

CompanyIndexViewModel: Keyword (string), Items (List<CompanyListItemViewModel>), Page (int), TotalPages (int)
CompanyListItemViewModel: Id (long), Name, LogoUrl (có thể null), Industry (có thể null), City (có thể null), IsVerified (bool), OpenJobCount (int)

CompanyDetailViewModel: Id, Name, LogoUrl, Website, Industry, CompanySize, City, Address, Description (đều có thể null trừ Id, Name), IsVerified (bool), Jobs (List<CompanyJobItemViewModel>, không null, có thể rỗng)
CompanyJobItemViewModel: Id (long), Title, City (có thể null), Level (giá trị DB), EmploymentType (giá trị DB)

CompanyProfileViewModel:
- Sửa được: Name (bắt buộc, tối đa 255), Website (tối đa 255, bắt đầu http:// hoặc https://), Industry (150), CompanySize (một trong CompanySizeRange.All, hoặc rỗng), City (100), Address (500), Description (không giới hạn)
- Chỉ hiển thị: TaxCode, IsVerified, LogoUrl, CanEdit (bool), MemberRoleLabel (string)

## 5. Form Profile (POST /Company/Profile)
- Thẻ form: method POST, enctype="multipart/form-data", có @Html.AntiForgeryToken().
- Tên field (thuộc tính name) phải đúng chính tả, phân biệt hoa thường:
  Name, Website, Industry, CompanySize, City, Address, Description
  và logoFile (input type=file, name="logoFile", đứng riêng, không thuộc model).
- Dùng Html.TextBoxFor / DropDownListFor / TextAreaFor cho các field của model để giữ giá trị khi lỗi.
- CompanySize: dropdown từ CompanySizeRange.All, có option rỗng "Chọn quy mô".
- Logo: accept .png,.jpg,.jpeg,.webp. Gợi ý "tối đa 2MB". Server mới là nơi chặn thật, JS chỉ gợi ý.
- TaxCode: hiển thị dạng chỉ đọc, KHÔNG có input name="TaxCode" trong form.
- Hiển thị lỗi: Html.ValidationSummary(true) cho lỗi chung (lỗi logo hiện ở đây, key rỗng) và Html.ValidationMessageFor cho từng field.
- Nút Lưu chỉ hiển thị khi Model.CanEdit == true.

## 6. Trạng thái giao diện phải xử lý
Index: danh sách rỗng, có/không có keyword, không có logo (placeholder chữ cái đầu), IsVerified, OpenJobCount = 0, phân trang 1 trang và nhiều trang (giữ keyword trong link trang).
Details: không logo, mô tả rỗng, Jobs rỗng, Website rỗng. Chỉ render link Website khi bắt đầu bằng http, kèm target="_blank" rel="noopener noreferrer". Description hiển thị xuống dòng theo nội dung gốc (white-space: pre-line), không dùng Html.Raw.
Profile: CanEdit = false thì toàn bộ form chỉ đọc kèm thông báo "chỉ có quyền xem". Đã xác minh thì hiện badge. Lỗi validate thì form giữ nguyên giá trị đã nhập.

## 7. Kiểm thử bằng mắt
Tài khoản: employer1@fpt-example.com / 123456 (owner), khách (chưa đăng nhập), candidate1@gmail-example.com / 123456 (phải bị chặn khỏi /Company/Profile, không cần design).
Kiểm tra màn hình 375px, 768px, 1200px.