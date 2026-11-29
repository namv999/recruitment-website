# Public Web API (Batch 4A)

Các endpoint dưới đây chỉ đọc dữ liệu và dùng route Web API sẵn có `api/{controller}/{id}`. Job chỉ xuất hiện khi `status` là `JobStatus.Published` và `expires_at` chưa qua thời điểm hiện tại, cùng điều kiện với `Job/Index`. Danh sách được phân trang trong SQL. `page` nhỏ hơn 1 được đưa về 1; `pageSize` mặc định 10, giá trị nhỏ hơn 1 dùng 10, giá trị lớn hơn 50 bị giới hạn ở 50.

## Endpoint

| Method | URL | Mô tả |
|---|---|---|
| GET | `/api/JobsApi` | Danh sách tin công khai. |
| GET | `/api/JobsApi/{id}` | Chi tiết tin công khai; tin không tồn tại, chưa công khai hoặc hết hạn trả HTTP 404. |
| GET | `/api/CompaniesApi` | Danh sách công ty và số tin đang tuyển. |
| GET | `/api/CompaniesApi/{id}` | Chi tiết công ty và tối đa 20 tin đang tuyển mới nhất. |

### Tham số danh sách tin tuyển dụng

Tất cả tham số đều là query string tùy chọn:

| Tên | Kiểu | Ý nghĩa |
|---|---|---|
| `keyword` | string | Tìm trong tiêu đề tin. |
| `categoryId` | integer | Lọc theo ngành nghề. |
| `city` | string | Lọc thành phố chính xác. |
| `level` | string | Lọc cấp bậc (`intern`, `fresher`, `junior`, `middle`, `senior`, `lead`, `manager`). |
| `employmentType` | string | Lọc loại hình, ví dụ `full_time`, `part_time`, `internship`, `contract`, `freelance`. |
| `workMode` | string | Lọc nơi làm việc: `onsite`, `remote`, `hybrid`. |
| `salaryMin` | integer | Lương tối thiểu người dùng muốn xem; tin không ghi lương sẽ không khớp. |
| `page` | integer | Trang, mặc định `1`. |
| `pageSize` | integer | Số item mỗi trang, mặc định `10`, tối đa `50`. |

### Tham số danh sách công ty

| Tên | Kiểu | Ý nghĩa |
|---|---|---|
| `keyword` | string | Tìm trong tên công ty. |
| `page` | integer | Trang, mặc định `1`. |
| `pageSize` | integer | Số item mỗi trang, mặc định `10`, tối đa `50`. |

## Ví dụ URL

```text
/api/JobsApi
/api/JobsApi?keyword=ASP&pageSize=1
/api/JobsApi/1
/api/JobsApi/99999
/api/CompaniesApi
/api/CompaniesApi?keyword=FPT&page=1&pageSize=10
/api/CompaniesApi/1
```

## Ví dụ JSON

Script SQL hiện có chỉ tạo tài khoản demo, không seed tin tuyển dụng hoặc công ty. Ví dụ dưới đây dùng tên tin/công ty minh họa trong `docs/design/COMPONENTS.md`; ID và các giá trị còn lại chỉ để minh họa, cần đối chiếu với database local trước khi đưa vào báo cáo.

### `GET /api/JobsApi?keyword=ASP&pageSize=1`

```json
{
  "page": 1,
  "pageSize": 1,
  "total": 1,
  "items": [
    {
      "id": 1,
      "title": "Senior ASP.NET Core & MVC Developer",
      "categoryName": "Công nghệ thông tin",
      "city": "Hồ Chí Minh",
      "level": "senior",
      "employmentType": "full_time",
      "workMode": "onsite",
      "salaryMin": 30000000,
      "salaryMax": 50000000,
      "salaryNegotiable": false,
      "currency": "VND",
      "publishedAt": "2026-11-01T09:00:00",
      "company": {
        "id": 1,
        "name": "Công ty Cổ phần Công nghệ FPT",
        "logoUrl": null,
        "website": "https://fpt.com"
      }
    }
  ]
}
```

### `GET /api/JobsApi/1`

`JobDetailDto` hiện không có `coverImageUrl`; trường này được bỏ qua vì API trả về URL tuyệt đối cần ngữ cảnh request, còn API hiện tại chỉ cung cấp dữ liệu lưu trong DB.

```json
{
  "id": 1,
  "title": "Senior ASP.NET Core & MVC Developer",
  "categoryName": "Công nghệ thông tin",
  "city": "Hồ Chí Minh",
  "level": "senior",
  "employmentType": "full_time",
  "workMode": "onsite",
  "salaryMin": 30000000,
  "salaryMax": 50000000,
  "salaryNegotiable": false,
  "currency": "VND",
  "publishedAt": "2026-11-01T09:00:00",
  "company": {
    "id": 1,
    "name": "Công ty Cổ phần Công nghệ FPT",
    "logoUrl": null,
    "website": "https://fpt.com"
  },
  "description": "Xây dựng và phát triển ứng dụng tuyển dụng.",
  "requirements": "Có kinh nghiệm với ASP.NET MVC.",
  "benefits": "Lương thưởng và chế độ theo quy định.",
  "address": "Quận 7, TP. Hồ Chí Minh",
  "minExperienceYears": 3.0,
  "minEducation": "Đại học",
  "headcount": 2,
  "expiresAt": "2026-12-31T23:59:59",
  "skills": [
    {
      "name": "ASP.NET MVC",
      "importance": "required",
      "weight": 8,
      "minProficiency": 4,
      "minYears": 2.0
    }
  ]
}
```

### `GET /api/CompaniesApi`

```json
{
  "page": 1,
  "pageSize": 10,
  "total": 1,
  "items": [
    {
      "id": 1,
      "name": "Công ty Cổ phần Công nghệ FPT",
      "logoUrl": null,
      "website": "https://fpt.com",
      "industry": "Công nghệ thông tin",
      "city": "Hồ Chí Minh",
      "companySize": "1000+",
      "openJobCount": 3
    }
  ]
}
```

### `GET /api/CompaniesApi/1`

```json
{
  "id": 1,
  "name": "Công ty Cổ phần Công nghệ FPT",
  "logoUrl": null,
  "website": "https://fpt.com",
  "industry": "Công nghệ thông tin",
  "city": "Hồ Chí Minh",
  "companySize": "1000+",
  "openJobCount": 3,
  "address": "Quận 7, TP. Hồ Chí Minh",
  "description": "Công ty công nghệ hoạt động tại Việt Nam.",
  "jobs": [
    {
      "id": 1,
      "title": "Senior ASP.NET Core & MVC Developer",
      "categoryName": "Công nghệ thông tin",
      "city": "Hồ Chí Minh",
      "level": "senior",
      "employmentType": "full_time",
      "workMode": "onsite",
      "salaryMin": 30000000,
      "salaryMax": 50000000,
      "salaryNegotiable": false,
      "currency": "VND",
      "publishedAt": "2026-11-01T09:00:00",
      "company": {
        "id": 1,
        "name": "Công ty Cổ phần Công nghệ FPT",
        "logoUrl": null,
        "website": "https://fpt.com"
      }
    }
  ]
}
```

Các DTO chỉ chứa thông tin công khai. JSON không bao gồm email, số điện thoại cá nhân, user ID, thông tin ứng tuyển, recruiter note, đường dẫn CV, `reject_reason` hoặc trạng thái nội bộ của tin/đơn.
