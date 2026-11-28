# Báo cáo rà soát 3 — job criteria, logo và khả thi

**Ngày:** 28/11/2026 · **Nhánh:** `feature/docs-audit-3` · **Nền:** `develop` tại `91c6bc9`  
**Phạm vi:** đọc mã và ảnh đính kèm; chỉ tạo báo cáo này, không sửa mã. Đã chạy `git pull origin develop` (đã cập nhật) và tạo nhánh theo yêu cầu. Không build theo chỉ dẫn trong yêu cầu dán. Không lặp lại audit CSRF, bcrypt, `Html.Raw` hoặc CV upload của hai báo cáo trước.

## 1. Tóm tắt

- A1: ảnh xác nhận chọn 3 kỹ năng nhưng bảng tiêu chí trống. Khả năng cao trình duyệt đang chạy JS cache cũ; cần xác nhận runtime. Thiếu cấu hình culture rõ ràng làm bind `MinYears` phụ thuộc môi trường.
- A2: upload logo lưu được dưới thư mục public và kiểm chữ ký/đuôi/kích thước; các trang Company đã resolve `~/`, còn Job card/Details không resolve đường dẫn này, khớp ảnh logo lỗi.
- Batch 1, 2A, 2B có merge commit trong `develop`; không tìm thấy merge/commit nhận diện được là Batch 2C. Không phát hiện conflict marker trong mã được rà.
- Matching và lọc/sắp xếp theo điểm ở hồ sơ ứng tuyển employer đã có; chưa có matching theo lô cho Job/Index.
- Số phát hiện được phân mức: **Chặn 2, Cao 1, Vừa 2, Thấp 2**. Các mục phụ thuộc DB/runtime được ghi riêng là chưa xác minh.
- Không tạo nhánh mới từ bản `origin/develop` cũ; `develop` local có 6 commit batch đã merge và pull báo đã cập nhật. Báo cáo này đặt trên nhánh mới từ `develop` local.

## 2. Phần A — truy nguyên lỗi đã biết

### A1. Bảng tiêu chí kỹ năng trống

- **ĐÃ XÁC MINH bằng ảnh + đọc code:** ảnh đăng tin có 3 chip kỹ năng nhưng tbody không có hàng; code render hàng có sẵn tại `Views/Job/_JobForm.cshtml:152-172`, JS đồng bộ checkbox/criteria tại `Scripts/job/job.js:106-198`.
- **SUY ĐOÁN nguyên nhân gốc ưu tiên:** batch thêm logic vào `job.js` nhưng Create/Edit vẫn trỏ `job.js?v=2`; trước merge, cùng key này phục vụ phiên bản không có logic criteria (`git diff f871b7a^ f871b7a`). Browser cache phiên bản cũ có thể tạo đúng triệu chứng. Xác nhận bằng DevTools Network/Console và hard refresh.
- **[Mức: Chặn] [Nhóm: Binding] `Services/JobService.cs:355-360` —** khi JS không chạy, checkbox `SelectedSkillIds` vẫn gửi nhưng `SkillCriteria` rỗng; service từ chối do hai danh sách lệch nhau nên không lưu tin có skill. Hệ quả đã xác minh; cache là nguyên nhân suy đoán — module B.

```html
<script src="~/Scripts/job/job.js?v=3"></script>
```

Đổi version URL ở cả Create và Edit để trình duyệt tải logic mới; sau đó xác minh trực tiếp trên browser.
- **ĐÃ XÁC MINH:** index criteria liên tục được đánh lại sau thêm/bỏ (`Scripts/job/job.js:115-120,179-197`); server so khớp ID, chống trùng/ID không tồn tại và validate miền giá trị (`Services/JobService.cs:332-367`, `Models/Job/JobFormViewModel.cs:136-168`). Edit cập nhật theo khóa skill, bỏ dòng bị bỏ, thêm dòng mới (`Services/JobService.cs:519-539`). Khi lỗi POST, controller nạp lại options và trả cùng model (`Controllers/JobController.cs:83-86,148-151`); chưa thấy đường gây NullReference trong luồng này.
- **[Mức: Vừa] [Nhóm: Binding] `Web.config:20-23`, `Global.asax.cs:12-20` —** không đặt culture; bind decimal `MinYears` phụ thuộc cấu hình máy chạy. `0.5` có thể parse sai dưới culture dùng dấu phẩy — đây là rủi ro, chưa xác minh runtime. Kiểm tra round-trip 0.5/1.5 trên IIS rồi chuẩn hóa binder/culture — module B.
- **ĐÃ XÁC MINH:** UI gửi `required`, `preferred`, `nice_to_have` từ `SkillImportance` (`Views/Job/_JobForm.cshtml:134-138`; `Constants/AppConstants.cs:307-315`); validation cho weight 1–10, proficiency 1–5, years không âm bước 0.5. CHECK constraint DB không có trong EDMX, chưa xác minh trực tiếp.
- **[Mức: Thấp] [Nhóm: UX] `Views/Job/Create.cshtml:25-30`, `Views/Job/Edit.cshtml:32-38` —** ảnh cho thấy dải validation đỏ trống; `ValidationSummary(true, ...)` render vô điều kiện. Chỉ render summary khi có lỗi — module B.

### A2. Logo công ty

- **ĐÃ XÁC MINH:** form Company/Edit nhận file multipart; validate đuôi jpg/jpeg/png/webp, chữ ký ảnh và giới hạn 2 MiB (`Views/Company/Edit.cshtml:38-45`; `Services/CompanyLogoStorage.cs:9-24`). Lưu bằng GUID dưới `~/Content/uploads/logos`, DB giữ virtual URL (`Services/CompanyLogoStorage.cs:27-35`; `Controllers/CompanyController.cs:199-222`). Không kiểm MIME header riêng nhưng đã kiểm chữ ký nội dung.
- **Cao · Ảnh · A/B:** Company Index/Details/Profile dùng `Url.Content(Model.LogoUrl)` (`Views/Company/Index.cshtml:119-122`; `Views/Company/Details.cshtml:25-28`; `Views/Company/Profile.cshtml:70-73`), còn `_JobCard` và Job Details ghi trực tiếp URL (`Views/Shared/_JobCard.cshtml:5-8`; `Views/Job/Details.cshtml:29-32,202-205`). Giá trị lưu bắt đầu `~/`; trình duyệt không hiểu ký hiệu MVC này. Đây là nguyên nhân gốc đã xác minh cho logo hỏng ở các màn Job; các ảnh đính kèm cũng cho thấy biểu tượng ảnh vỡ.
- **ĐÃ XÁC MINH:** URL nằm dưới `Content`, nên dự kiến được IIS phục vụ static trực tiếp; không thấy action phục vụ ảnh riêng. Không thể kiểm tra URL/file trên IIS hiện tại. Khi logo NULL, các view có chữ cái đầu thay thế; khi URL khác rỗng nhưng file mất/hỏng, không có `onerror`/fallback cho ảnh lỗi. Cách resolve URL hiện chưa dùng chung giữa các view.

## 3. Phần B — khảo sát khả thi

| Mục | Hiện trạng và phương án tối thiểu | Schema/EDMX | Độ khó | Module |
|---|---|---|---|---|
| B1 Hình ảnh tin | `jobs` không có cột ảnh (`DAL/jobs.cs:10-45`); đề xuất phương án 1: dùng logo công ty làm ảnh đại diện trên card/detail, thống nhất URL qua partial/helper. Phương án 2 thêm `cover_image_url` và upload làm tăng quản lý file. | Không cho PA1; có cho PA2 | Dễ / Vừa | B, phối hợp A |
| B2 Liên hệ employer | Company Edit có website/address nhưng không có phone/position (`Models/Company/CompanyEditViewModel.cs:16-42`); Job Details hiện address/website, Company Details website/address, chưa hiện phone/email (`Views/Job/Details.cshtml:170-180,221-242`; `Views/Company/Details.cshtml:215-282`). Tối thiểu hiển thị website/address công khai; thêm số điện thoại đại diện chỉ khi company member chủ động điền và đồng ý công khai; không lộ email đăng nhập mặc định. | Không nếu chỉ website/address; có thể dùng cột member sẵn có sau khi bổ sung form | Vừa | A |
| B3 Tin tức | Chưa có module/controller/view news. Đề xuất CRUD Admin draft/published/archived và trang công khai Index phân trang + Details; nội dung plain text Razor encode, CSS `white-space: pre-line`; tái dùng storage ảnh sau khi chuẩn hóa URL logo. T-SQL tối thiểu bên dưới. | Có, cần script + Update Model from Database | Vừa | D + A (DB) |
| B4 Match Job/Index | `MatchingService` chỉ có `Calculate(jobId,candidateId)`, chưa có tính theo lô (`Services/MatchingService.cs:19-20`). Với candidate đăng nhập: lọc job trước, lấy tối đa 200 tin theo newest ở DB, query job_skills cho tập id và candidate_skills một lần, tính điểm trong bộ nhớ, sort score giảm dần NULL cuối rồi phân trang trên danh sách id/điểm. Khách/employer không thấy lọc cá nhân hóa; chưa có skill thì điểm 0 cho tin có tiêu chí, NULL cho tin không tiêu chí. Employer ByJob đã lọc status, sort score NULL cuối và paginate DB (`Controllers/ApplicationController.cs:272-298`). | Không | Khó | B + C |
| B5 Kiểm kê UI | Bootstrap 5.2.3, font Inter, CSS variables trong `Content/css/site.css:11-85`; dữ kiện chi tiết tại mục 8. | Không | — | D |

### B3 — T-SQL phác thảo (chưa chạy, không tạo file SQL)

```sql
CREATE TABLE dbo.news_articles (
    id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    title NVARCHAR(255) NOT NULL,
    slug NVARCHAR(255) NOT NULL,
    summary NVARCHAR(500) NULL,
    content NVARCHAR(MAX) NOT NULL,
    cover_image_url NVARCHAR(500) NULL,
    status VARCHAR(20) NOT NULL CONSTRAINT DF_news_articles_status DEFAULT ('draft'),
    created_by BIGINT NOT NULL,
    published_at DATETIME2 NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_news_articles_created DEFAULT (SYSDATETIME()),
    updated_at DATETIME2 NOT NULL CONSTRAINT DF_news_articles_updated DEFAULT (SYSDATETIME()),
    CONSTRAINT UQ_news_articles_slug UNIQUE (slug),
    CONSTRAINT CK_news_articles_status CHECK (status IN ('draft', 'published', 'archived')),
    CONSTRAINT FK_news_articles_users FOREIGN KEY (created_by) REFERENCES dbo.users(id)
);
CREATE INDEX IX_news_articles_public ON dbo.news_articles(status, published_at DESC, id DESC);
```

### B5 — ranh giới UI-GUIDE

Chỉ ghi nhận cấu trúc từ Razor/CSS; không kết luận thẩm mỹ. `_Layout` có navbar responsive, footer, section `styles`/`scripts`, và flash TempData Success/Error/Warning/Info (`Views/Shared/_Layout.cshtml:20-21,25-50,280-345,347-435`). `Home/Index` có hero + search + hot keywords + ba số liệu + khối giới thiệu hai nhóm người dùng + các section nội dung bên dưới (`Views/Home/Index.cshtml:6-205`); số liệu dùng `HomeService.Count` từ DB, không hard-code (`Services/HomeService.cs:19-28`).

| Trang | Bố cục/thành phần từ code | Empty/error và ảnh |
|---|---|---|
| Job/Index | Sidebar GET filters + danh sách `_JobCard` + pagination (`Views/Job/Index.cshtml:20-125`) | Có empty state; logo tin phụ thuộc logo công ty; salary có thể NULL và được formatter xử lý |
| Job/Details | Header, mô tả/yêu cầu/quyền lợi, kỹ năng, tổng quan, công ty (`Views/Job/Details.cshtml:20-249`) | Có cảnh báo tin không còn mở; ảnh logo lỗi nếu URL `~/` |
| Company/Index, Details, Profile | Directory cards; profile/chi tiết chia cột metadata, jobs, website/address (`Views/Company/Index.cshtml:20-170`; `Views/Company/Details.cshtml:20-282`; `Views/Company/Profile.cshtml`) | Directory có empty state; logo dùng URL resolver nhưng không có fallback nếu file lỗi |
| Job/Create/Edit | Form nhiều card + skill selector + bảng criteria + validation summary (`Views/Job/_JobForm.cshtml:129-177`) | Ảnh đính kèm ghi nhận bảng criteria rỗng và dải đỏ rỗng ở Create |
| Application/Index, ByJob, Review | Danh sách ứng viên/đơn, filters, bảng/summary; dùng `application.css` | Candidate Index có empty state (`Views/Application/Index.cshtml:96-101`); điểm NULL có nhãn riêng; các trang review dùng dữ liệu applicant |
| Admin/Index, Users, Companies, Skills, Categories, PendingJobs | Dashboard thẻ thống kê; các trang quản trị bảng/form | Admin Index có một số inline dimensions (`Views/Admin/Index.cshtml:190-223`); không thấy action `Admin/Jobs`, thực tế là `PendingJobs` |

Theme có biến màu, spacing, radius, shadow và font trong `Content/css/site.css:11-85`; module CSS riêng có ở job/company/application/admin. Inline style được ghi nhận tại `_Layout.cshtml:354`, `Admin/Index.cshtml:190-223` và `Application/ByJob.cshtml:49`; chưa rà diff CSS toàn dự án để khẳng định không có selector xung đột. Chưa thấy ảnh cover tin/avatar người dùng trong các view đã kiểm tra; company logo là ảnh động duy nhất được dùng ở Job/Company.

## 4. Phần C — toàn vẹn sau merge và dữ liệu

- **C1 ĐÃ XÁC MINH:** `git log --graph` ghi nhận merge hardening `1004180`, job criteria `a3ff3e6`, matching `91c6bc9`; feature commit tương ứng `b8151bb`, `f871b7a`, `c88fc4e`. Không thấy merge/commit nào được nhận diện là Batch 2C trong lịch sử hiện có; vì vậy Batch 2C: **chưa kiểm tra/không xác định nội dung**. `git diff --check` không báo whitespace; tìm marker conflict trong mã không có kết quả.
- **[Mức: Vừa] [Nhóm: Link] `Controllers/AdminController.cs:262-274` —** `Admin/Jobs` không có action/view; admin quản lý tin qua `PendingJobs`, không phân trang. Job/Index và Application/ByJob giữ filter/sort trong pagination (`Models/Job/JobSearchViewModel.cs:79-...`; `Controllers/ApplicationController.cs:635-652`; `Views/Application/ByJob.cshtml:31-51`). Các link chính Home/Job/Company khớp action theo source; URL runtime chưa kiểm thử — module D.
- **[Mức: Thấp] [Nhóm: Logic] `Services/JobService.cs:33-38`, `Controllers/ApplicationController.cs:548-556` —** các trang public loại pending/closed và Apply kiểm published + expires; SavedJob vẫn liệt kê tin không mở nhưng đánh nhãn/ẩn Apply (`Views/SavedJob/Index.cshtml:47-61`). Home/Search dùng `>= now`, Apply/Company/SavedJob dùng `> now`, khác nhau đúng thời điểm expires — thống nhất biên ngày — module B/C.
- **C4 ĐÃ XÁC MINH:** hai query EF `AsNoTracking` và tính trong memory; dùng decimal, làm tròn 2 chữ số, không có kỹ năng tin trả toàn NULL (`Services/MatchingService.cs:19-47,50-86`). Seed nếu cả 3 skill đều đạt ngưỡng: `(8+7+5)/20 × 100 = 100.00`, required `2/2`; hụt SQL thì `15/20 × 100 = 75.00`, required vẫn `2/2`; không skill candidate thì 0 và `0/2`; tin không tiêu chí thì NULL/NULL/NULL. ASP.NET/SQL ngưỡng chính xác của seed không được đọc từ DB nên điểm 100 là có điều kiện. EF fields map decimal score, byte counts theo EDMX; `applications.match_score` nullable.
- **C5:** `AccountController` xác minh password bằng BCrypt và tạo hash khi đăng ký (`Controllers/AccountController.cs:33,116`). Repository không có file `.sql` seed/provision admin; tìm `PLACEHOLDER_HASH` không có kết quả. **Chưa kiểm tra** hash tài khoản trong database và chưa thể kết luận admin login được. Bước demo Admin không tái lập được chỉ từ repo nếu môi trường chưa cung cấp admin hợp lệ. Chủ dữ liệu cần tạo hash bằng BCrypt từ C# và provision account qua script nội bộ an toàn; không đưa password/hash dùng thật vào repo.
- **C6:** `AppConstants` có role admin/employer/candidate; user status active/inactive; job status draft/pending/published/paused/closed/expired; application flow statuses; employment, level, work_mode, importance (`Constants/AppConstants.cs:15-40,62-82,157-218,307-315`). Không có constant `banned`. EDMX không chứa CHECK constraints và repository không có script schema; khớp chính xác với DB (đặc biệt có giá trị `banned` hay không): **chưa kiểm tra**.
- **C7:** Company/Job views kiểm tra logo null nhưng không xử lý ảnh URL hỏng. `JobDetailViewModel.SalaryText` được tạo qua formatter; job không lương không cần dereference nullable (`Services/JobService.cs:265-300`). Applicant list render điểm nullable qua `MatchResult`/badge; company/category ở listing chi tiết phụ thuộc FK/projection. Không chạy với dữ liệu DB có FK orphan/URL hỏng, nên rủi ro runtime cho các bản ghi hỏng: **chưa kiểm tra**.
- **[Mức: Chặn] [Nhóm: Logic] `Controllers/AdminController.cs:262-297`, `Controllers/JobController.cs:200-203` —** demo yêu cầu Admin đóng tin nhưng chỉ employer có `Job.Close`; Admin không có action đóng. Bước demo này không chạy được — bổ sung action/view Admin hoặc đổi kịch bản — module D.

## 5. Phần D — ba kịch bản demo (đọc code, chưa chạy thủ công)

### Candidate

| Bước | Kết quả theo code |
|---|---|
| Đăng ký candidate | **Chạy thông theo code**: Account Register tạo account/role và candidate profile (`Controllers/AccountController.cs:65-...`). Chưa xác thực DB runtime. |
| Hoàn thiện hồ sơ, kỹ năng, CV | **Chạy thông theo luồng hiện có**; chi tiết kiểm tra upload đã nằm ở `AUDIT-REPORT-2.md`, không lặp lại. |
| Tìm/lọc việc làm | **Chạy thông theo code**: query filters và page DB ở `Services/JobService.cs:33-120`; logo ở card có lỗi URL như A2. |
| Ứng tuyển, xem đơn, rút đơn | **Chạy thông theo code**: Apply lưu điểm/history, Index phân trang, Withdraw có action (`Controllers/ApplicationController.cs:63-...`, `131-...`, `235-...`). Chưa chạy DB/browser. |

### Employer

| Bước | Kết quả theo code |
|---|---|
| Đăng ký/tạo công ty | **Chạy thông theo code**: luồng Account tạo company/member; chưa xác minh DB seed. |
| Sửa hồ sơ/logo | **Một phần lỗi**: upload lưu URL; Job surfaces không resolve `~/` (A2). Company pages resolve URL. |
| Đăng tin + tiêu chí, chờ duyệt | **Chặn khi criteria JS không nạp**: checkbox và criteria lệch nên POST bị từ chối; hard refresh/version check cần xác nhận. Khi criteria được gửi, service lưu pending. |
| Xem ứng viên theo điểm, đổi status, note | **Chạy thông theo code**: ByJob filters/sort/page; change status ghi history; SaveNote có action (`Controllers/ApplicationController.cs:260-...`, `491-...`, `516-...`). Chưa xác minh dữ liệu seed. |

### Admin

| Bước | Kết quả theo code |
|---|---|
| Đăng nhập | **Không xác định được**: không có admin seed/provision script trong repo; password hash thực tế thuộc DB ngoài workspace. |
| Xác minh công ty, duyệt tin | **Chạy thông theo code** (`Controllers/AdminController.cs:92-127,262-297`); chưa chạy với DB. |
| Khóa user | **Chạy thông theo code**; hardening kiểm tra trạng thái session đã merge. |
| Đóng tin từ Admin | **Có lỗi / Chặn**: Admin không có action đóng tin; hiện action `Close` thuộc employer. |
| Quản lý skill/category | **Chạy thông theo code**: các action save/delete có views hiện có; chưa kiểm tra FK thực tế DB. |

## 6. Thứ tự làm và chia nhánh để tránh đụng file

1. **B (Job):** xác nhận/bump version `job.js`; sửa resolver logo trong `_JobCard`/Job Details; chạy lại tạo/sửa job criteria trên máy có culture thực tế; thống nhất biên expires.
2. **A (Auth + Company):** bổ sung opt-in phone/position cho company member và thống nhất URL logo/helper; không công khai email tài khoản mặc định.
3. **C (Candidate + Application):** thêm method matching batch với cap 200; sort/filter candidate Job/Index và phân trang kết quả theo điểm; giữ nguyên công thức đơn ứng tuyển.
4. **D (Layout + API + Admin):** nếu rubric cần, thêm Admin close tin và UX tương ứng; thiết kế module news sau khi schema được duyệt. Tách mỗi nhánh theo module; thay đổi `Views/Shared`/layout cần một owner điều phối.

## 7. Việc cần chủ hạ tầng

- **News:** xem xét T-SQL phác thảo tại mục B3, chạy script trong môi trường DB được duyệt, sau đó **Update Model from Database**; không có script nào được tạo/chạy trong audit này.
- **Culture:** chủ hạ tầng xác nhận culture thực tế trên IIS/IIS Express và quyết định cấu hình/binder cho decimal HTML number; `Web.config` không được sửa trong audit.
- **DB trạng thái/admin:** cung cấp schema CHECK hiện hành và cách seed admin an toàn; xác nhận có giá trị status `banned` hay chỉ `inactive`. Không thể thay bằng `Update Model` vì CHECK không được EDMX biểu diễn.
- Logo lưu static trong `Content/uploads/logos`; xác nhận thư mục được publish/ghi quyền bởi IIS và URL tương đối hoạt động sau deploy. Không có schema change cho logo.

## 8. Kết luận phát hiện và mục chưa kiểm tra

**Lỗi Chặn đã xác minh:** (1) Job Create/Edit phụ thuộc JS để tạo criteria rows; khi JS không chạy, service từ chối mismatch và ảnh ghi nhận bảng rỗng; nguyên nhân cache cũ là suy đoán cần xác nhận. (2) Kịch bản yêu cầu Admin đóng tin không thực hiện được vì không có action Admin.

**Chưa kiểm tra:** Batch 2C không có commit nhận diện được; CHECK constraint và seed/admin hash của DB; culture thực tế; lỗi logo trên IIS; JS cache/network/console; dữ liệu orphan; tất cả link ở runtime. Không build theo yêu cầu dán; không chạy test thủ công.

**Ngoài phạm vi được yêu cầu:** chat đã bị loại khỏi khảo sát theo prompt. Không rà/sửa các hạng mục khác ngoài A–D của yêu cầu.
