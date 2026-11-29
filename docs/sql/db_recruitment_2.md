# CƠ SỞ DỮ LIỆU – Website Quản lý Tin Tuyển dụng Nhân sự

**Engine:** SQL Server (SSMS) — chuyển đổi từ bản thiết kế ý tưởng ban đầu (MySQL)
**Collation đề xuất:** `Vietnamese_CI_AS` (hỗ trợ tiếng Việt có dấu khi sort/so sánh)

> Ghi chú quan trọng: tài liệu này mô tả cấu trúc DB ở mức thiết kế (dùng để nhóm thống nhất trước khi code). Khi triển khai thực tế bằng EF Core Code-First, các bảng này sẽ được thể hiện lại dưới dạng **C# entity classes**, và EF sẽ tự sinh migration/DB tương ứng — không nhất thiết phải chạy tay script T-SQL bên dưới. Script T-SQL ở đây dùng để nhóm hiểu rõ cấu trúc, và có thể chạy trực tiếp trong SSMS nếu muốn dựng DB trước rồi làm Database-First. Các quyết định thiết kế đã chốt với nhóm được tổng hợp ở mục 7.

> **Thay đổi so với v1:** cột `companies.tax_code` trước đây khai `UNIQUE` inline trong `CREATE TABLE`. SQL Server coi mỗi dòng `NULL` là 1 giá trị riêng biệt khi check UNIQUE constraint thường, nên chỉ cho phép **1** công ty có `tax_code = NULL` — sai với thực tế (nhiều công ty chưa có/chưa nhập mã số thuế). Đã sửa: bỏ `UNIQUE` khỏi khai báo cột, thay bằng **filtered unique index** chỉ áp lên các dòng `tax_code IS NOT NULL` (mục 4, bảng `companies`).

---

## 1. ERD (Entity Relationship Diagram)

```mermaid
erDiagram
    USERS ||--o{ COMPANY_MEMBERS : "là thành viên"
    USERS ||--o| CANDIDATES : "có hồ sơ"
    USERS ||--o{ JOBS : "đăng tin (posted_by)"
    USERS ||--o{ APPLICATION_STATUS_HISTORY : "thực hiện thay đổi"

    COMPANIES ||--o{ COMPANY_MEMBERS : "có nhân viên"
    COMPANIES ||--o{ JOBS : "đăng"

    SKILL_CATEGORIES ||--o{ SKILLS : "phân loại"
    SKILLS ||--o{ SKILL_ALIASES : "có tên gọi khác"
    SKILLS ||--o{ CANDIDATE_SKILLS : "được ứng viên khai"
    SKILLS ||--o{ JOB_SKILLS : "được yêu cầu"

    CANDIDATES ||--o{ CANDIDATE_SKILLS : "có"
    CANDIDATES ||--o{ CANDIDATE_EXPERIENCES : "có"
    CANDIDATES ||--o{ CANDIDATE_EDUCATIONS : "có"
    CANDIDATES ||--o{ CVS : "tải lên"
    CANDIDATES ||--o{ APPLICATIONS : "nộp"
    CANDIDATES ||--o{ SAVED_JOBS : "lưu"

    JOB_CATEGORIES ||--o{ JOBS : "phân loại"
    JOBS ||--o{ JOB_SKILLS : "yêu cầu"
    JOBS ||--o{ APPLICATIONS : "nhận"
    JOBS ||--o{ SAVED_JOBS : "được lưu"

    CVS ||--o{ APPLICATIONS : "đính kèm"
    APPLICATIONS ||--o{ APPLICATION_STATUS_HISTORY : "ghi log"
```

---

## 2. Lược đồ quan hệ (Relational Schema)

Ký hiệu: `PK` = khóa chính, `FK` = khóa ngoại, `UQ` = unique.

```
users(id PK, email UQ, password_hash, role, status, last_login_at, created_at, updated_at)

companies(id PK, name, tax_code UQ (filtered, NULL cho phép nhiều dòng), logo_url, website, industry, company_size,
          address, city, description, is_verified, created_at, updated_at)

company_members(company_id PK/FK→companies, user_id PK/FK→users,
                 full_name, phone, position, member_role)

skill_categories(id PK, name UQ)

skills(id PK, category_id FK→skill_categories, name UQ, slug UQ)

skill_aliases(id PK, skill_id FK→skills, alias UQ)

candidates(id PK, user_id FK→users UQ, full_name, phone, date_of_birth, gender,
           city, headline, summary, total_experience_years, highest_education,
           expected_salary, open_to_work, created_at, updated_at)

candidate_skills(candidate_id PK/FK→candidates, skill_id PK/FK→skills,
                  proficiency, years_experience)

candidate_experiences(id PK, candidate_id FK→candidates, company_name, job_title,
                       start_date, end_date, description)

candidate_educations(id PK, candidate_id FK→candidates, school_name, major,
                      degree, start_year, end_year)

cvs(id PK, candidate_id FK→candidates, title, file_url, parsed_text,
    is_default, uploaded_at)

job_categories(id PK, name UQ, slug UQ)

jobs(id PK, company_id FK→companies, posted_by FK→users, category_id FK→job_categories,
     title, slug UQ, description, requirements, benefits, employment_type, level,
     work_mode, city, address, salary_min, salary_max, salary_negotiable, currency,
     min_experience_years, min_education, headcount, status, published_at,
     expires_at, view_count, created_at, updated_at)

job_skills(job_id PK/FK→jobs, skill_id PK/FK→skills, importance, weight,
           min_proficiency, min_years)

applications(id PK, job_id FK→jobs, candidate_id FK→candidates, cv_id FK→cvs,
             cover_letter, status, match_score, required_matched, required_total,
             recruiter_note, applied_at, updated_at)
             UQ(job_id, candidate_id)

application_status_history(id PK, application_id FK→applications, from_status,
                            to_status, changed_by FK→users, note, changed_at)

saved_jobs(candidate_id PK/FK→candidates, job_id PK/FK→jobs, saved_at)
```

---

## 3. Bảng chuyển đổi kiểu dữ liệu (MySQL → SQL Server)

| MySQL | SQL Server | Ghi chú |
|---|---|---|
| `BIGINT UNSIGNED AUTO_INCREMENT` | `BIGINT IDENTITY(1,1)` | SQL Server không có UNSIGNED |
| `INT UNSIGNED` | `INT` | |
| `TINYINT UNSIGNED` | `TINYINT` | SQL Server TINYINT vốn 0–255, tương đương |
| `ENUM(...)` | `NVARCHAR(n) + CHECK (col IN (...))` | Không dùng lookup table riêng để giữ đơn giản cho đồ án |
| `TINYINT(1)` (boolean) | `BIT` | |
| `TEXT` / `MEDIUMTEXT` | `NVARCHAR(MAX)` | |
| `VARCHAR(n)` (có tiếng Việt) | `NVARCHAR(n)` | Bắt buộc dùng NVARCHAR để lưu tiếng Việt có dấu đúng |
| `DATETIME` | `DATETIME2` | Độ chính xác cao hơn |
| `YEAR` | `SMALLINT` | SQL Server không có kiểu YEAR |
| `... ON UPDATE CURRENT_TIMESTAMP` | Không có sẵn | Xử lý ở tầng C# (EF `SaveChanges` override) — xem mục 6 |
| `GROUP_CONCAT(...)` | `STRING_AGG(...)` | |
| `FULLTEXT KEY` | SQL Server Full-Text Search (cấu hình catalog riêng) | Đề xuất **bỏ qua ở MVP**, dùng `LIKE '%...%'`, thêm sau nếu còn thời gian |
| `DELIMITER $$ ... TRIGGER` | `CREATE TRIGGER ... AFTER UPDATE AS BEGIN ... END` | Không cần DELIMITER |
| `col VARCHAR(n) UNIQUE` (cho phép nhiều NULL) | `UNIQUE constraint` thường + `CREATE UNIQUE INDEX ... WHERE col IS NOT NULL` | MySQL cho phép nhiều NULL trong cột UNIQUE, SQL Server UNIQUE constraint thường thì KHÔNG (chỉ 1 NULL) — phải dùng filtered unique index nếu cột cho phép NULL và cần nhiều dòng NULL |

---

## 4. Script tạo bảng (T-SQL – SQL Server)

```sql
CREATE DATABASE recruitment_db;
GO
USE recruitment_db;
GO

-- 1. TÀI KHOẢN & NGƯỜI DÙNG
CREATE TABLE users (
    id            BIGINT IDENTITY(1,1) PRIMARY KEY,
    email         NVARCHAR(255) NOT NULL UNIQUE,
    password_hash NVARCHAR(255) NOT NULL,
    role          NVARCHAR(20) NOT NULL CHECK (role IN ('admin','employer','candidate')),
    status        NVARCHAR(20) NOT NULL DEFAULT 'active' CHECK (status IN ('active','inactive','banned')),
    last_login_at DATETIME2 NULL,
    created_at    DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    updated_at    DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
GO

-- 2. NHÀ TUYỂN DỤNG
CREATE TABLE companies (
    id           BIGINT IDENTITY(1,1) PRIMARY KEY,
    name         NVARCHAR(255) NOT NULL,
    tax_code     NVARCHAR(20) NULL,
    logo_url     NVARCHAR(500) NULL,
    website      NVARCHAR(255) NULL,
    industry     NVARCHAR(150) NULL,
    company_size NVARCHAR(20) NULL CHECK (company_size IN ('1-10','11-50','51-200','201-500','501-1000','1000+')),
    address      NVARCHAR(500) NULL,
    city         NVARCHAR(100) NULL,
    description  NVARCHAR(MAX) NULL,
    is_verified  BIT NOT NULL DEFAULT 0,
    created_at   DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    updated_at   DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
CREATE INDEX idx_companies_city ON companies(city);

-- tax_code: UNIQUE nhưng cho phép nhiều công ty chưa nhập (NULL).
-- UNIQUE constraint thường của SQL Server chỉ cho phép 1 dòng NULL -> phải dùng filtered unique index.
CREATE UNIQUE INDEX UX_companies_tax_code
ON companies(tax_code)
WHERE tax_code IS NOT NULL;
GO

CREATE TABLE company_members (
    company_id  BIGINT NOT NULL,
    user_id     BIGINT NOT NULL,
    full_name   NVARCHAR(150) NOT NULL,
    phone       NVARCHAR(20) NULL,
    position    NVARCHAR(100) NULL,
    member_role NVARCHAR(20) NOT NULL DEFAULT 'recruiter' CHECK (member_role IN ('owner','recruiter','viewer')),
    PRIMARY KEY (company_id, user_id),
    FOREIGN KEY (company_id) REFERENCES companies(id) ON DELETE CASCADE,
    FOREIGN KEY (user_id)    REFERENCES users(id)      ON DELETE NO ACTION
);
GO

-- 3. SKILL
CREATE TABLE skill_categories (
    id   INT IDENTITY(1,1) PRIMARY KEY,
    name NVARCHAR(100) NOT NULL UNIQUE
);
GO

CREATE TABLE skills (
    id          INT IDENTITY(1,1) PRIMARY KEY,
    category_id INT NULL,
    name        NVARCHAR(100) NOT NULL UNIQUE,
    slug        NVARCHAR(120) NOT NULL UNIQUE,
    FOREIGN KEY (category_id) REFERENCES skill_categories(id) ON DELETE SET NULL
);
GO

CREATE TABLE skill_aliases (
    id       INT IDENTITY(1,1) PRIMARY KEY,
    skill_id INT NOT NULL,
    alias    NVARCHAR(100) NOT NULL UNIQUE,
    FOREIGN KEY (skill_id) REFERENCES skills(id) ON DELETE CASCADE
);
GO

-- 4. ỨNG VIÊN
CREATE TABLE candidates (
    id                      BIGINT IDENTITY(1,1) PRIMARY KEY,
    user_id                 BIGINT NOT NULL UNIQUE,
    full_name               NVARCHAR(150) NOT NULL,
    phone                   NVARCHAR(20) NULL,
    date_of_birth           DATE NULL,
    gender                  NVARCHAR(10) NULL CHECK (gender IN ('male','female','other')),
    city                    NVARCHAR(100) NULL,
    headline                NVARCHAR(200) NULL,
    summary                 NVARCHAR(MAX) NULL,
    total_experience_years  DECIMAL(4,1) NOT NULL DEFAULT 0,
    highest_education       NVARCHAR(20) NULL CHECK (highest_education IN ('high_school','college','bachelor','master','phd')),
    expected_salary         INT NULL,
    open_to_work            BIT NOT NULL DEFAULT 1,
    created_at              DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    updated_at              DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);
CREATE INDEX idx_candidates_city ON candidates(city);
GO

CREATE TABLE candidate_skills (
    candidate_id     BIGINT NOT NULL,
    skill_id         INT NOT NULL,
    proficiency      TINYINT NOT NULL DEFAULT 1 CHECK (proficiency BETWEEN 1 AND 5),
    years_experience DECIMAL(3,1) NOT NULL DEFAULT 0,
    PRIMARY KEY (candidate_id, skill_id),
    FOREIGN KEY (candidate_id) REFERENCES candidates(id) ON DELETE CASCADE,
    FOREIGN KEY (skill_id)     REFERENCES skills(id)     ON DELETE CASCADE
);
CREATE INDEX idx_cs_skill ON candidate_skills(skill_id, proficiency, years_experience);
GO

CREATE TABLE candidate_experiences (
    id           BIGINT IDENTITY(1,1) PRIMARY KEY,
    candidate_id BIGINT NOT NULL,
    company_name NVARCHAR(255) NOT NULL,
    job_title    NVARCHAR(150) NOT NULL,
    start_date   DATE NOT NULL,
    end_date     DATE NULL,
    description  NVARCHAR(MAX) NULL,
    FOREIGN KEY (candidate_id) REFERENCES candidates(id) ON DELETE CASCADE
);
GO

CREATE TABLE candidate_educations (
    id           BIGINT IDENTITY(1,1) PRIMARY KEY,
    candidate_id BIGINT NOT NULL,
    school_name  NVARCHAR(255) NOT NULL,
    major        NVARCHAR(150) NULL,
    degree       NVARCHAR(20) NULL CHECK (degree IN ('high_school','college','bachelor','master','phd')),
    start_year   SMALLINT NULL,
    end_year     SMALLINT NULL,
    FOREIGN KEY (candidate_id) REFERENCES candidates(id) ON DELETE CASCADE
);
GO

CREATE TABLE cvs (
    id           BIGINT IDENTITY(1,1) PRIMARY KEY,
    candidate_id BIGINT NOT NULL,
    title        NVARCHAR(150) NOT NULL,
    file_url     NVARCHAR(500) NOT NULL,
    parsed_text  NVARCHAR(MAX) NULL,
    is_default   BIT NOT NULL DEFAULT 0,
    uploaded_at  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FOREIGN KEY (candidate_id) REFERENCES candidates(id) ON DELETE CASCADE
);
-- Full-text search trên parsed_text: bỏ qua ở MVP, dùng LIKE. Xem mục "Câu hỏi cần xác nhận".
GO

-- 5. TIN TUYỂN DỤNG
CREATE TABLE job_categories (
    id   INT IDENTITY(1,1) PRIMARY KEY,
    name NVARCHAR(150) NOT NULL UNIQUE,
    slug NVARCHAR(170) NOT NULL UNIQUE
);
GO

CREATE TABLE jobs (
    id                   BIGINT IDENTITY(1,1) PRIMARY KEY,
    company_id           BIGINT NOT NULL,
    posted_by            BIGINT NOT NULL,
    category_id          INT NULL,
    title                NVARCHAR(255) NOT NULL,
    slug                 NVARCHAR(280) NOT NULL UNIQUE,
    description          NVARCHAR(MAX) NOT NULL,
    requirements         NVARCHAR(MAX) NULL,
    benefits             NVARCHAR(MAX) NULL,
    employment_type      NVARCHAR(20) NOT NULL DEFAULT 'full_time' CHECK (employment_type IN ('full_time','part_time','internship','contract','freelance')),
    level                NVARCHAR(20) NOT NULL DEFAULT 'fresher' CHECK (level IN ('intern','fresher','junior','middle','senior','lead','manager')),
    work_mode            NVARCHAR(10) NOT NULL DEFAULT 'onsite' CHECK (work_mode IN ('onsite','remote','hybrid')),
    city                 NVARCHAR(100) NULL,
    address              NVARCHAR(500) NULL,
    salary_min           INT NULL,
    salary_max           INT NULL,
    salary_negotiable    BIT NOT NULL DEFAULT 0,
    currency             NCHAR(3) NOT NULL DEFAULT 'VND',
    min_experience_years DECIMAL(3,1) NOT NULL DEFAULT 0,
    min_education        NVARCHAR(20) NULL CHECK (min_education IN ('high_school','college','bachelor','master','phd')),
    headcount            SMALLINT NOT NULL DEFAULT 1,
    status               NVARCHAR(20) NOT NULL DEFAULT 'draft' CHECK (status IN ('draft','pending','published','paused','closed','expired')),
    published_at         DATETIME2 NULL,
    expires_at           DATETIME2 NULL,
    view_count           INT NOT NULL DEFAULT 0,
    created_at           DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    updated_at           DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FOREIGN KEY (company_id)  REFERENCES companies(id) ON DELETE CASCADE,
    FOREIGN KEY (posted_by)   REFERENCES users(id)      ON DELETE NO ACTION,
    FOREIGN KEY (category_id) REFERENCES job_categories(id) ON DELETE SET NULL,
    CHECK (salary_max IS NULL OR salary_min IS NULL OR salary_max >= salary_min)
);
CREATE INDEX idx_jobs_status_exp ON jobs(status, expires_at);
CREATE INDEX idx_jobs_search ON jobs(city, level, employment_type);
GO

CREATE TABLE job_skills (
    job_id          BIGINT NOT NULL,
    skill_id        INT NOT NULL,
    importance      NVARCHAR(20) NOT NULL DEFAULT 'required' CHECK (importance IN ('required','preferred','nice_to_have')),
    weight          TINYINT NOT NULL DEFAULT 5 CHECK (weight BETWEEN 1 AND 10),
    min_proficiency TINYINT NOT NULL DEFAULT 1 CHECK (min_proficiency BETWEEN 1 AND 5),
    min_years       DECIMAL(3,1) NOT NULL DEFAULT 0,
    PRIMARY KEY (job_id, skill_id),
    FOREIGN KEY (job_id)   REFERENCES jobs(id)   ON DELETE CASCADE,
    FOREIGN KEY (skill_id) REFERENCES skills(id) ON DELETE CASCADE
);
CREATE INDEX idx_js_skill ON job_skills(skill_id);
GO

-- 6. ỨNG TUYỂN & QUY TRÌNH DUYỆT
CREATE TABLE applications (
    id                BIGINT IDENTITY(1,1) PRIMARY KEY,
    job_id            BIGINT NOT NULL,
    candidate_id      BIGINT NOT NULL,
    cv_id             BIGINT NOT NULL,
    cover_letter      NVARCHAR(MAX) NULL,
    status            NVARCHAR(20) NOT NULL DEFAULT 'applied' CHECK (status IN ('applied','screening','shortlisted','interview','offer','hired','rejected','withdrawn')),
    match_score       DECIMAL(5,2) NULL,
    required_matched  TINYINT NULL,
    required_total    TINYINT NULL,
    recruiter_note    NVARCHAR(MAX) NULL,
    applied_at        DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    updated_at        DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT uq_job_candidate UNIQUE (job_id, candidate_id),
    FOREIGN KEY (job_id)       REFERENCES jobs(id)       ON DELETE CASCADE,
    FOREIGN KEY (candidate_id) REFERENCES candidates(id) ON DELETE NO ACTION,
    FOREIGN KEY (cv_id)        REFERENCES cvs(id)        ON DELETE NO ACTION
);
CREATE INDEX idx_app_job_score ON applications(job_id, status, match_score DESC);
GO

CREATE TABLE application_status_history (
    id             BIGINT IDENTITY(1,1) PRIMARY KEY,
    application_id BIGINT NOT NULL,
    from_status    NVARCHAR(20) NULL,
    to_status      NVARCHAR(20) NOT NULL,
    changed_by     BIGINT NULL,
    note           NVARCHAR(500) NULL,
    changed_at     DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FOREIGN KEY (application_id) REFERENCES applications(id) ON DELETE CASCADE,
    FOREIGN KEY (changed_by)     REFERENCES users(id) ON DELETE SET NULL
);
GO

CREATE TABLE saved_jobs (
    candidate_id BIGINT NOT NULL,
    job_id       BIGINT NOT NULL,
    saved_at     DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    PRIMARY KEY (candidate_id, job_id),
    FOREIGN KEY (candidate_id) REFERENCES candidates(id) ON DELETE CASCADE,
    FOREIGN KEY (job_id)       REFERENCES jobs(id)       ON DELETE CASCADE
);
GO
```

> Lưu ý FK `ON DELETE`: SQL Server không cho phép nhiều đường CASCADE trỏ về cùng 1 bảng gốc (sẽ báo lỗi *"may cause cycles or multiple cascade paths"*). Vì `candidates` và `cvs` đều gián tiếp dẫn về `users`/`candidates` qua nhiều đường, nên các FK `candidate_id`, `cv_id`, `posted_by`, `user_id` (ở company_members) trong `applications`/`jobs`/`company_members` được đặt `ON DELETE NO ACTION` thay vì `CASCADE` — khi xoá sẽ cần xử lý logic ở tầng ứng dụng (C#) thay vì để DB tự xoá dây chuyền.

> **Nếu DB đã được tạo từ script v1 (đã có UNIQUE constraint cũ trên `tax_code`):** không chạy lại toàn bộ script trên. Thay vào đó chạy riêng đoạn migrate sau trên DB đang có:
> ```sql
> SELECT name FROM sys.key_constraints
> WHERE parent_object_id = OBJECT_ID('dbo.companies') AND type = 'UQ';
> -- lấy tên constraint trả về, thay vào dòng dưới
> ALTER TABLE dbo.companies DROP CONSTRAINT <tên_lấy_được>;
>
> CREATE UNIQUE INDEX UX_companies_tax_code
> ON dbo.companies(tax_code)
> WHERE tax_code IS NOT NULL;
> ```
> Không cần "Update Model from Database" trong EDMX sau bước này — index không được EF Designer map vào entity property (chỉ nullability/kiểu dữ liệu/PK/FK mới map), và cột `tax_code` không đổi kiểu hay nullability.

---

## 5. View tính độ phù hợp (T-SQL)

```sql
CREATE OR ALTER VIEW v_application_match AS
SELECT
    a.id AS application_id,
    a.job_id,
    a.candidate_id,
    SUM(CASE WHEN js.importance = 'required' THEN 1 ELSE 0 END) AS required_total,
    SUM(CASE WHEN js.importance = 'required' AND cs.skill_id IS NOT NULL THEN 1 ELSE 0 END) AS required_matched,
    ROUND(100.0 * SUM(CASE WHEN cs.skill_id IS NOT NULL THEN js.weight ELSE 0 END)
          / NULLIF(SUM(js.weight), 0), 2) AS match_score,
    STRING_AGG(CASE WHEN js.importance = 'required' AND cs.skill_id IS NULL THEN s.name END, ', ') AS missing_required_skills
FROM applications a
JOIN job_skills js ON js.job_id = a.job_id
JOIN skills s       ON s.id = js.skill_id
LEFT JOIN candidate_skills cs
       ON cs.candidate_id = a.candidate_id
      AND cs.skill_id = js.skill_id
      AND cs.proficiency >= js.min_proficiency
      AND cs.years_experience >= js.min_years
GROUP BY a.id, a.job_id, a.candidate_id;
GO
```

## 6. Ghi lịch sử trạng thái — xử lý ở tầng C# (không dùng Trigger)

**Quyết định:** không tạo trigger DB. Bảng `application_status_history` vẫn giữ nguyên như thiết kế ở mục 4, nhưng việc ghi log được thực hiện thủ công trong code, tại nơi cập nhật `status` của `applications` (Service/Controller). Ý tưởng logic (sẽ hiện thực bằng C#/EF khi code):

```
Khi cập nhật applications.status:
    1. Đọc status cũ (from_status) trước khi save
    2. EF: cập nhật applications.status = status mới, SaveChanges()
    3. Nếu status cũ != status mới: insert 1 dòng vào application_status_history
       (application_id, from_status, to_status, changed_by = user hiện tại)
```

Cách này giúp cả nhóm code, debug bằng C# thay vì phải hiểu cú pháp trigger T-SQL — đúng hướng "logic nghiệp vụ nằm ở tầng ứng dụng" của MVC.

Về cột `updated_at` tự cập nhật (thay cho `ON UPDATE CURRENT_TIMESTAMP` của MySQL): SQL Server không có cơ chế này sẵn. Xử lý bằng cách override `SaveChanges()` trong `DbContext` (EF) để tự set `updated_at = DateTime.Now` cho mọi entity bị `Modified` trước khi lưu.

---

## 7. Quyết định đã chốt

| # | Vấn đề | Quyết định |
|---|---|---|
| 1 | ENUM | Dùng `NVARCHAR + CHECK constraint`, không tạo lookup table riêng |
| 2 | Full-text search (CV, job) | Không làm ở MVP, dùng `LIKE '%...%'`; để dành cho đợt bonus |
| 3 | Ghi lịch sử trạng thái | Không dùng Trigger DB — xử lý bằng C#/EF (xem mục 6) |
| 4 | Xoá tài khoản/xoá cứng dữ liệu | Không có trong MVP — "xoá" được mô phỏng bằng đổi `status` (vd. `users.status = 'inactive'`, `jobs.status = 'closed'`) thay vì `DELETE` thật. Vì vậy các FK `ON DELETE NO ACTION` ở mục 4 sẽ hiếm khi bị vướng trong phạm vi đồ án |
| 5 | Dữ liệu mẫu | Có — script ở mục 8 bên dưới |
| 6 | UNIQUE cho `companies.tax_code` | Dùng filtered unique index (`WHERE tax_code IS NOT NULL`) thay vì UNIQUE constraint thường, để cho phép nhiều công ty chưa nhập mã số thuế cùng lúc |

## 8. Dữ liệu mẫu (Seed Data)

Script này tạo sẵn danh mục kỹ năng, danh mục ngành nghề, 2 công ty, 2 tài khoản (1 employer, 1 candidate) và 1 tin tuyển dụng mẫu — đủ để cả nhóm chạy thử CRUD/Apply flow ngay sau khi dựng xong DB, không phải nhập tay từng bảng.

```sql
-- Skill categories & skills
INSERT INTO skill_categories (name) VALUES (N'Backend'), (N'Frontend'), (N'Database'), (N'DevOps'), (N'Soft skill');

INSERT INTO skills (category_id, name, slug) VALUES
(1, N'C#', 'csharp'),
(1, N'ASP.NET MVC', 'aspnet-mvc'),
(1, N'Java', 'java'),
(2, N'ReactJS', 'reactjs'),
(2, N'JavaScript', 'javascript'),
(3, N'SQL Server', 'sql-server'),
(3, N'MySQL', 'mysql'),
(4, N'Docker', 'docker'),
(5, N'Giao tiếp', 'giao-tiep');

-- Job categories
INSERT INTO job_categories (name, slug) VALUES
(N'Lập trình viên', 'lap-trinh-vien'),
(N'Kiểm thử phần mềm', 'kiem-thu-phan-mem'),
(N'Quản trị hệ thống', 'quan-tri-he-thong');

-- Users (password_hash chỉ là placeholder, khi code thật phải hash bằng Identity)
INSERT INTO users (email, password_hash, role, status) VALUES
(N'employer1@fpt-example.com', N'PLACEHOLDER_HASH', 'employer', 'active'),
(N'candidate1@gmail-example.com', N'PLACEHOLDER_HASH', 'candidate', 'active');

-- Company
INSERT INTO companies (name, tax_code, industry, company_size, city, description, is_verified) VALUES
(N'Công ty TNHH Công nghệ ABC', N'0312345678', N'Công nghệ thông tin', '51-200', N'TP.HCM', N'Công ty phát triển phần mềm mẫu để test đồ án.', 1);

INSERT INTO company_members (company_id, user_id, full_name, phone, position, member_role) VALUES
(1, 1, N'Nguyễn Văn Tuyển', N'0901234567', N'HR Manager', 'owner');

-- Candidate
INSERT INTO candidates (user_id, full_name, phone, gender, city, headline, total_experience_years, highest_education, expected_salary, open_to_work) VALUES
(2, N'Trần Hào Nam', N'0912345678', 'male', N'TP.HCM', N'Sinh viên IT - Software Engineering', 0.5, 'college', 8000000, 1);

INSERT INTO candidate_skills (candidate_id, skill_id, proficiency, years_experience) VALUES
(1, 1, 3, 1.0),   -- C#
(1, 2, 2, 0.5),   -- ASP.NET MVC
(1, 6, 2, 0.5);   -- SQL Server

-- Job mẫu
INSERT INTO jobs (company_id, posted_by, category_id, title, slug, description, requirements, employment_type, level, work_mode, city, salary_min, salary_max, min_experience_years, min_education, headcount, status, published_at) VALUES
(1, 1, 1, N'Lập trình viên ASP.NET MVC (Fresher/Junior)', 'lap-trinh-vien-aspnet-mvc-fresher',
 N'Tham gia phát triển hệ thống quản lý tuyển dụng nội bộ, làm việc với ASP.NET MVC và SQL Server.',
 N'Biết C#, hiểu cơ bản về MVC và Entity Framework.',
 'full_time', 'fresher', 'onsite', N'TP.HCM', 8000000, 12000000, 0, 'college', 2, 'published', SYSDATETIME());

INSERT INTO job_skills (job_id, skill_id, importance, weight, min_proficiency, min_years) VALUES
(1, 1, 'required', 8, 2, 0.5),   -- C#
(1, 2, 'required', 7, 1, 0),     -- ASP.NET MVC
(1, 6, 'preferred', 5, 1, 0);    -- SQL Server
```

---

## LƯU Ý:

Nếu đã khởi tạo Database SSMS và kết nối Model thì chạy lệnh theo thứ tự dưới đây để ALTER Database

SELECT name FROM sys.key_constraints
WHERE parent_object_id = OBJECT_ID('dbo.companies') AND type = 'UQ';

- Lấy tên constraint trả về, rồi:

ALTER TABLE dbo.companies DROP CONSTRAINT <tên_lấy_được>;

CREATE UNIQUE INDEX UX_companies_tax_code
ON dbo.companies(tax_code)
WHERE tax_code IS NOT NULL;

Không cần động đến .edxm sau khi ALTER, vì SSMS sẽ tự động đồng bộ với Model
