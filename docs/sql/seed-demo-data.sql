/*
  Demo-only data for recruitment_db. Run after the base schema, seed-demo-accounts.sql,
  and Batch 4 schema scripts. No real passwords or CV files are stored here.
  All identifiers are resolved by stable demo keys; reruns update/retain the same rows.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.jobs', N'U') IS NULL OR OBJECT_ID(N'dbo.news_articles', N'U') IS NULL
BEGIN
    ;THROW 50100, 'Run the base schema and Batch 4 schema scripts before this demo seed.', 1;
END;
IF COL_LENGTH(N'dbo.jobs', N'reject_reason') IS NULL
   OR COL_LENGTH(N'dbo.jobs', N'rejected_at') IS NULL
   OR COL_LENGTH(N'dbo.jobs', N'closed_by_admin') IS NULL
BEGIN
    ;THROW 50101, 'Batch 4 job columns are missing; run the applicable ALTER script first.', 1;
END;

DECLARE @Now DATETIME2(7) = SYSDATETIME();
DECLARE @PasswordHash NVARCHAR(255);
SELECT TOP (1) @PasswordHash = password_hash
FROM dbo.users
WHERE email = N'employer1@fpt-example.com' AND role = N'employer';
IF @PasswordHash IS NULL OR LEN(@PasswordHash) = 0
BEGIN
    ;THROW 50102, 'Run seed-demo-accounts.sql first and ensure employer1@fpt-example.com exists.', 1;
END;

BEGIN TRANSACTION;

DECLARE @People TABLE
(
    email NVARCHAR(255) NOT NULL PRIMARY KEY,
    role NVARCHAR(20) NOT NULL,
    full_name NVARCHAR(150) NOT NULL,
    city NVARCHAR(100) NULL
);
INSERT @People VALUES
(N'nhatuyendung1@demo-example.com',N'employer',N'Đại diện Công ty Sao Việt',N'TP.HCM'),
(N'nhatuyendung2@demo-example.com',N'employer',N'Đại diện Công ty Mây Tre',N'Hà Nội'),
(N'nhatuyendung3@demo-example.com',N'employer',N'Đại diện Công ty Biển Xanh',N'Đà Nẵng'),
(N'nhatuyendung4@demo-example.com',N'employer',N'Đại diện Công ty Mekong Số',N'Cần Thơ'),
(N'nhatuyendung5@demo-example.com',N'employer',N'Đại diện Công ty Kết Nối Việt',N'TP.HCM'),
(N'nhatuyendung6@demo-example.com',N'employer',N'Đại diện Công ty An Tâm Công Nghệ',N'Hà Nội'),
(N'nhatuyendung7@demo-example.com',N'employer',N'Đại diện Công ty Hạt Giống Số',N'Đà Nẵng'),
(N'nhatuyendung8@demo-example.com',N'employer',N'Đại diện Công ty Cánh Diều',N'Cần Thơ'),
(N'ungvien1@demo-example.com',N'candidate',N'Nguyễn Minh An',N'TP.HCM'),
(N'ungvien2@demo-example.com',N'candidate',N'Trần Thu Hà',N'Hà Nội'),
(N'ungvien3@demo-example.com',N'candidate',N'Lê Quốc Bảo',N'Đà Nẵng'),
(N'ungvien4@demo-example.com',N'candidate',N'Phạm Ngọc Mai',N'Cần Thơ'),
(N'ungvien5@demo-example.com',N'candidate',N'Võ Gia Huy',N'TP.HCM'),
(N'ungvien6@demo-example.com',N'candidate',N'Đặng Khánh Linh',N'Hà Nội'),
(N'ungvien7@demo-example.com',N'candidate',N'Bùi Đức Long',N'Đà Nẵng'),
(N'ungvien8@demo-example.com',N'candidate',N'Hoàng Yến Nhi',N'Cần Thơ'),
(N'ungvien9@demo-example.com',N'candidate',N'Đỗ Thành Nam',N'TP.HCM'),
(N'ungvien10@demo-example.com',N'candidate',N'Phan Bảo Trâm',N'Hà Nội');

UPDATE u SET u.password_hash=@PasswordHash,u.role=p.role,u.status=N'active',u.updated_at=@Now
FROM dbo.users u JOIN @People p ON p.email=u.email
WHERE u.email LIKE N'%@demo-example.com';
INSERT dbo.users(email,password_hash,role,status,created_at,updated_at)
SELECT p.email,@PasswordHash,p.role,N'active',@Now,@Now
FROM @People p WHERE NOT EXISTS(SELECT 1 FROM dbo.users u WHERE u.email=p.email);

DECLARE @Companies TABLE
(
    company_no INT NOT NULL PRIMARY KEY, tax_code NVARCHAR(20) NOT NULL,
    name NVARCHAR(255) NOT NULL, industry NVARCHAR(150) NOT NULL,
    company_size NVARCHAR(20) NOT NULL, city NVARCHAR(100) NOT NULL,
    address NVARCHAR(500) NOT NULL, verified BIT NOT NULL, employer_email NVARCHAR(255) NOT NULL
);
INSERT @Companies VALUES
(1,N'9900000001',N'Công ty TNHH Sao Việt',N'Công nghệ thông tin',N'51-200',N'TP.HCM',N'Quận 1, TP.HCM',1,N'nhatuyendung1@demo-example.com'),
(2,N'9900000002',N'Công ty Cổ phần Mây Tre',N'Phần mềm',N'201-500',N'Hà Nội',N'Cầu Giấy, Hà Nội',1,N'nhatuyendung2@demo-example.com'),
(3,N'9900000003',N'Công ty TNHH Biển Xanh',N'Thương mại điện tử',N'51-200',N'Đà Nẵng',N'Hải Châu, Đà Nẵng',1,N'nhatuyendung3@demo-example.com'),
(4,N'9900000004',N'Công ty Cổ phần Mekong Số',N'Dữ liệu và phân tích',N'11-50',N'Cần Thơ',N'Ninh Kiều, Cần Thơ',1,N'nhatuyendung4@demo-example.com'),
(5,N'9900000005',N'Công ty TNHH Kết Nối Việt',N'Viễn thông',N'501-1000',N'TP.HCM',N'Thủ Đức, TP.HCM',1,N'nhatuyendung5@demo-example.com'),
(6,N'9900000006',N'Công ty Cổ phần An Tâm Công Nghệ',N'An toàn thông tin',N'51-200',N'Hà Nội',N'Ba Đình, Hà Nội',1,N'nhatuyendung6@demo-example.com'),
(7,N'9900000007',N'Công ty TNHH Hạt Giống Số',N'Công nghệ giáo dục',N'11-50',N'Đà Nẵng',N'Sơn Trà, Đà Nẵng',0,N'nhatuyendung7@demo-example.com'),
(8,N'9900000008',N'Công ty Cổ phần Cánh Diều',N'Tư vấn công nghệ',N'1-10',N'Cần Thơ',N'Ninh Kiều, Cần Thơ',0,N'nhatuyendung8@demo-example.com');

UPDATE c SET c.name=s.name,c.industry=s.industry,c.company_size=s.company_size,c.city=s.city,
    c.address=s.address,c.is_verified=s.verified,c.updated_at=@Now
FROM dbo.companies c JOIN @Companies s ON s.tax_code=c.tax_code;
INSERT dbo.companies(name,tax_code,industry,company_size,city,address,description,is_verified,created_at,updated_at)
SELECT s.name,s.tax_code,s.industry,s.company_size,s.city,s.address,
       N'Doanh nghiệp demo hoạt động trong lĩnh vực công nghệ; thông tin được tạo để minh họa.',s.verified,@Now,@Now
FROM @Companies s WHERE NOT EXISTS(SELECT 1 FROM dbo.companies c WHERE c.tax_code=s.tax_code);

INSERT dbo.company_members(company_id,user_id,full_name,phone,position,member_role)
SELECT c.id,u.id,p.full_name,NULL,N'Đại diện tuyển dụng',N'owner'
FROM @Companies s JOIN dbo.companies c ON c.tax_code=s.tax_code
JOIN dbo.users u ON u.email=s.employer_email JOIN @People p ON p.email=u.email
WHERE NOT EXISTS(SELECT 1 FROM dbo.company_members m WHERE m.company_id=c.id AND m.user_id=u.id);

/* Clearly synthetic, non-routable contact numbers for demo company members. */
UPDATE m SET m.phone=CONCAT(N'000000000',CONVERT(NVARCHAR(2),s.company_no)),
             m.position=N'Trưởng bộ phận tuyển dụng'
FROM dbo.company_members m
JOIN @Companies s ON 1=1
JOIN dbo.companies c ON c.tax_code=s.tax_code AND c.id=m.company_id
JOIN dbo.users u ON u.id=m.user_id AND u.email=s.employer_email;

DECLARE @Categories TABLE(slug NVARCHAR(170) PRIMARY KEY,name NVARCHAR(150),category_id INT NULL);
INSERT @Categories(slug,name) VALUES
(N'demo-phan-mem',N'Phát triển phần mềm'),(N'demo-du-lieu',N'Dữ liệu'),
(N'demo-an-toan-thong-tin',N'An toàn thông tin'),(N'demo-thiet-ke-san-pham',N'Thiết kế sản phẩm'),
(N'demo-ha-tang-cloud',N'Hạ tầng và Cloud');
INSERT dbo.job_categories(name,slug)
SELECT c.name,c.slug FROM @Categories c
WHERE NOT EXISTS(SELECT 1 FROM dbo.job_categories x WHERE x.slug=c.slug OR x.name=c.name);
UPDATE c SET category_id=(SELECT TOP (1) x.id FROM dbo.job_categories x
                          WHERE x.slug=c.slug OR x.name=c.name
                          ORDER BY CASE WHEN x.slug=c.slug THEN 0 ELSE 1 END,x.id)
FROM @Categories c;
IF EXISTS(SELECT 1 FROM @Categories WHERE category_id IS NULL)
BEGIN
    ;THROW 50103, 'Could not resolve all demo job categories.', 1;
END;

DECLARE @Skills TABLE(skill_no INT PRIMARY KEY,name NVARCHAR(100),slug NVARCHAR(120),skill_id INT NULL);
INSERT @Skills(skill_no,name,slug) VALUES
(1,N'C#',N'demo-csharp'),(2,N'ASP.NET MVC',N'demo-aspnet-mvc'),(3,N'SQL Server',N'demo-sql-server'),
(4,N'Java',N'demo-java'),(5,N'Spring Boot',N'demo-spring-boot'),(6,N'JavaScript',N'demo-javascript'),
(7,N'React',N'demo-react'),(8,N'Python',N'demo-python'),(9,N'Phân tích dữ liệu',N'demo-data-analysis'),
(10,N'Kiểm thử phần mềm',N'demo-software-testing'),(11,N'UX Research',N'demo-ux-research'),
(12,N'Figma',N'demo-figma'),(13,N'Linux',N'demo-linux'),(14,N'Docker',N'demo-docker'),
(15,N'Cloud căn bản',N'demo-cloud-basics');
INSERT dbo.skills(name,slug)
SELECT s.name,s.slug FROM @Skills s
WHERE NOT EXISTS(SELECT 1 FROM dbo.skills x WHERE x.slug=s.slug OR x.name=s.name);
UPDATE s SET skill_id=(SELECT TOP (1) x.id FROM dbo.skills x
                       WHERE x.slug=s.slug OR x.name=s.name
                       ORDER BY CASE WHEN x.slug=s.slug THEN 0 ELSE 1 END,x.id)
FROM @Skills s;
IF EXISTS(SELECT 1 FROM @Skills WHERE skill_id IS NULL)
BEGIN
    ;THROW 50104, 'Could not resolve all demo skills.', 1;
END;

DECLARE @Jobs TABLE
(
    job_no INT PRIMARY KEY, slug NVARCHAR(280), title NVARCHAR(255), company_no INT,
    category_slug NVARCHAR(170), city NVARCHAR(100), level NVARCHAR(20), employment_type NVARCHAR(20),
    work_mode NVARCHAR(10), salary_min INT NULL, salary_max INT NULL, negotiable BIT,
    job_status NVARCHAR(20), expiry_days INT, employer_email NVARCHAR(255)
);
INSERT @Jobs VALUES
(1,N'demo-ky-su-phan-mem-csharp',N'Kỹ sư phần mềm C#',1,N'demo-phan-mem',N'TP.HCM',N'middle',N'full_time',N'hybrid',30000000,45000000,0,N'published',3,N'nhatuyendung1@demo-example.com'),
(2,N'demo-lap-trinh-vien-backend-java',N'Lập trình viên Backend Java',2,N'demo-phan-mem',N'Hà Nội',N'senior',N'full_time',N'onsite',40000000,60000000,0,N'published',5,N'nhatuyendung2@demo-example.com'),
(3,N'demo-ky-su-phan-tich-du-lieu',N'Kỹ sư phân tích dữ liệu',4,N'demo-du-lieu',N'Cần Thơ',N'junior',N'full_time',N'onsite',18000000,28000000,0,N'published',35,N'nhatuyendung4@demo-example.com'),
(4,N'demo-chuyen-vien-an-toan-thong-tin',N'Chuyên viên an toàn thông tin',6,N'demo-an-toan-thong-tin',N'Hà Nội',N'middle',N'full_time',N'onsite',28000000,42000000,0,N'published',30,N'nhatuyendung6@demo-example.com'),
(5,N'demo-thiet-ke-ux-ui',N'Nhà thiết kế UX/UI',3,N'demo-thiet-ke-san-pham',N'Đà Nẵng',N'middle',N'full_time',N'hybrid',20000000,32000000,0,N'published',28,N'nhatuyendung3@demo-example.com'),
(6,N'demo-ky-su-cloud',N'Kỹ sư Cloud',5,N'demo-ha-tang-cloud',N'TP.HCM',N'senior',N'full_time',N'onsite',45000000,65000000,0,N'published',25,N'nhatuyendung5@demo-example.com'),
(7,N'demo-frontend-react',N'Lập trình viên Frontend React',1,N'demo-phan-mem',N'TP.HCM',N'junior',N'full_time',N'hybrid',20000000,32000000,0,N'published',20,N'nhatuyendung1@demo-example.com'),
(8,N'demo-qa-automation',N'Kỹ sư kiểm thử tự động',2,N'demo-phan-mem',N'Hà Nội',N'middle',N'full_time',N'onsite',25000000,38000000,0,N'published',45,N'nhatuyendung2@demo-example.com'),
(9,N'demo-chuyen-vien-python-data',N'Chuyên viên dữ liệu Python',4,N'demo-du-lieu',N'Cần Thơ',N'middle',N'full_time',N'onsite',NULL,NULL,1,N'published',40,N'nhatuyendung4@demo-example.com'),
(10,N'demo-ky-su-devops-remote',N'Kỹ sư DevOps làm việc từ xa',5,N'demo-ha-tang-cloud',N'TP.HCM',N'senior',N'contract',N'remote',40000000,60000000,0,N'published',15,N'nhatuyendung5@demo-example.com'),
(11,N'demo-product-designer-hybrid',N'Product Designer',7,N'demo-thiet-ke-san-pham',N'Đà Nẵng',N'junior',N'full_time',N'hybrid',18000000,28000000,0,N'published',35,N'nhatuyendung7@demo-example.com'),
(12,N'demo-ky-su-bao-mat-remote',N'Kỹ sư bảo mật ứng dụng',6,N'demo-an-toan-thong-tin',N'Hà Nội',N'senior',N'full_time',N'remote',NULL,NULL,1,N'published',30,N'nhatuyendung6@demo-example.com'),
(13,N'demo-backend-dotnet-can-tho',N'Lập trình viên Backend .NET',8,N'demo-phan-mem',N'Cần Thơ',N'junior',N'full_time',N'onsite',16000000,26000000,0,N'published',25,N'nhatuyendung8@demo-example.com'),
(14,N'demo-data-engineer-da-nang',N'Kỹ sư dữ liệu',3,N'demo-du-lieu',N'Đà Nẵng',N'middle',N'full_time',N'onsite',30000000,45000000,0,N'published',22,N'nhatuyendung3@demo-example.com'),
(15,N'demo-cloud-intern',N'Thực tập sinh Cloud',7,N'demo-ha-tang-cloud',N'Đà Nẵng',N'intern',N'internship',N'onsite',5000000,8000000,0,N'published',25,N'nhatuyendung7@demo-example.com'),
(16,N'demo-ux-researcher-ha-noi',N'Chuyên viên UX Research',2,N'demo-thiet-ke-san-pham',N'Hà Nội',N'middle',N'full_time',N'onsite',25000000,38000000,0,N'published',25,N'nhatuyendung2@demo-example.com'),
(17,N'demo-ky-su-qa-remote',N'Kỹ sư QA từ xa',8,N'demo-phan-mem',N'Cần Thơ',N'middle',N'full_time',N'remote',22000000,35000000,0,N'published',20,N'nhatuyendung8@demo-example.com'),
(18,N'demo-data-analyst-expired',N'Chuyên viên phân tích dữ liệu (đã hết hạn)',4,N'demo-du-lieu',N'Cần Thơ',N'junior',N'full_time',N'onsite',15000000,24000000,0,N'published',-2,N'nhatuyendung4@demo-example.com'),
(19,N'demo-ky-su-phan-mem-pending',N'Kỹ sư phần mềm đang chờ duyệt',1,N'demo-phan-mem',N'TP.HCM',N'junior',N'full_time',N'onsite',18000000,28000000,0,N'pending',30,N'nhatuyendung1@demo-example.com'),
(20,N'demo-chuyen-vien-du-lieu-rejected',N'Chuyên viên dữ liệu bản nháp bị từ chối',4,N'demo-du-lieu',N'Cần Thơ',N'middle',N'full_time',N'onsite',25000000,38000000,0,N'draft',30,N'nhatuyendung4@demo-example.com');

UPDATE j SET j.company_id=c.id,j.posted_by=u.id,j.category_id=cat.id,j.title=s.title,
    j.description=N'Tham gia nhóm sản phẩm để xây dựng, vận hành và cải tiến các giải pháp phần mềm phục vụ khách hàng.',
    j.requirements=N'Cần nền tảng phù hợp với vị trí, khả năng làm việc nhóm và tinh thần học hỏi. Kinh nghiệm cụ thể sẽ trao đổi khi phỏng vấn.',
    j.benefits=N'Môi trường hợp tác, có cơ hội học hỏi và chế độ sẽ trao đổi theo năng lực.',
    j.employment_type=s.employment_type,j.level=s.level,j.work_mode=s.work_mode,j.city=s.city,
    j.address=CONCAT(N'Văn phòng demo, ',s.city),j.salary_min=s.salary_min,j.salary_max=s.salary_max,
    j.salary_negotiable=s.negotiable,j.currency=N'VND',j.min_experience_years=CASE s.level WHEN N'intern' THEN 0.0 WHEN N'junior' THEN 1.0 ELSE 2.0 END,
    j.min_education=N'bachelor',j.headcount=2,j.status=s.job_status,
    j.published_at=CASE WHEN s.job_status=N'published' THEN COALESCE(j.published_at,DATEADD(day,-10,@Now)) ELSE NULL END,
    j.expires_at=DATEADD(day,s.expiry_days,@Now),j.reject_reason=CASE WHEN s.job_status=N'draft' THEN N'Hồ sơ cần bổ sung mô tả phạm vi công việc và tiêu chí tuyển dụng rõ ràng hơn.' ELSE NULL END,
    j.rejected_at=CASE WHEN s.job_status=N'draft' THEN COALESCE(j.rejected_at,DATEADD(day,-1,@Now)) ELSE NULL END,
    j.closed_by_admin=0,j.updated_at=@Now
FROM dbo.jobs j JOIN @Jobs s ON s.slug=j.slug
JOIN @Companies cs ON cs.company_no=s.company_no JOIN dbo.companies c ON c.tax_code=cs.tax_code
JOIN dbo.users u ON u.email=s.employer_email JOIN @Categories cc ON cc.slug=s.category_slug
JOIN dbo.job_categories cat ON cat.id=cc.category_id;

INSERT dbo.jobs(company_id,posted_by,category_id,title,slug,description,requirements,benefits,
    employment_type,level,work_mode,city,address,salary_min,salary_max,salary_negotiable,currency,
    min_experience_years,min_education,headcount,status,published_at,expires_at,view_count,created_at,updated_at,
    reject_reason,rejected_at,closed_by_admin)
SELECT c.id,u.id,cat.id,s.title,s.slug,
    N'Tham gia nhóm sản phẩm để xây dựng, vận hành và cải tiến các giải pháp phần mềm phục vụ khách hàng.',
    N'Cần nền tảng phù hợp với vị trí, khả năng làm việc nhóm và tinh thần học hỏi. Kinh nghiệm cụ thể sẽ trao đổi khi phỏng vấn.',
    N'Môi trường hợp tác, có cơ hội học hỏi và chế độ sẽ trao đổi theo năng lực.',
    s.employment_type,s.level,s.work_mode,s.city,CONCAT(N'Văn phòng demo, ',s.city),s.salary_min,s.salary_max,s.negotiable,N'VND',
    CASE s.level WHEN N'intern' THEN 0.0 WHEN N'junior' THEN 1.0 ELSE 2.0 END,N'bachelor',2,s.job_status,
    CASE WHEN s.job_status=N'published' THEN DATEADD(day,-10,@Now) ELSE NULL END,
    DATEADD(day,s.expiry_days,@Now),0,@Now,@Now,
    CASE WHEN s.job_status=N'draft' THEN N'Hồ sơ cần bổ sung mô tả phạm vi công việc và tiêu chí tuyển dụng rõ ràng hơn.' ELSE NULL END,
    CASE WHEN s.job_status=N'draft' THEN DATEADD(day,-1,@Now) ELSE NULL END,0
FROM @Jobs s JOIN @Companies cs ON cs.company_no=s.company_no JOIN dbo.companies c ON c.tax_code=cs.tax_code
JOIN dbo.users u ON u.email=s.employer_email JOIN @Categories cc ON cc.slug=s.category_slug
JOIN dbo.job_categories cat ON cat.id=cc.category_id
WHERE NOT EXISTS(SELECT 1 FROM dbo.jobs j WHERE j.slug=s.slug OR j.title=s.title);

/* Curated skill sets keep demo jobs and match scores meaningful. */
DECLARE @JobSkillPick TABLE(job_no INT PRIMARY KEY,s1 INT NOT NULL,s2 INT NOT NULL,s3 INT NOT NULL);
INSERT @JobSkillPick VALUES
(1,1,2,3),(2,4,5,3),(3,9,8,3),(4,13,8,14),(5,12,11,6),(6,15,13,14),(7,7,6,12),
(8,10,6,8),(9,8,9,3),(10,14,13,15),(11,12,11,7),(12,13,8,6),(13,1,2,3),(14,8,3,14),
(15,15,13,14),(16,11,12,9),(17,10,8,6),(18,9,8,3),(19,1,2,3),(20,9,8,3);

/* Each job gets three different skills and varied weights and thresholds. */
;WITH JobNumbers AS (SELECT job_no FROM @Jobs), Slots AS (SELECT v.slot FROM (VALUES(1),(2),(3)) v(slot))
INSERT dbo.job_skills(job_id,skill_id,importance,weight,min_proficiency,min_years)
SELECT j.id,sk.id,
       CASE s.slot WHEN 1 THEN N'required' WHEN 2 THEN N'preferred' ELSE N'nice_to_have' END,
       CONVERT(TINYINT,CASE s.slot WHEN 1 THEN 8+(n.job_no%3) WHEN 2 THEN 5+(n.job_no%3) ELSE 2+(n.job_no%3) END),
       CONVERT(TINYINT,2+((n.job_no+s.slot)%4)),CONVERT(DECIMAL(3,1),((n.job_no+s.slot)%5)*0.5)
FROM JobNumbers n JOIN Slots s ON 1=1 JOIN @Jobs sj ON sj.job_no=n.job_no
JOIN @JobSkillPick pk ON pk.job_no=n.job_no
JOIN dbo.jobs j ON j.slug=sj.slug
CROSS APPLY(SELECT CASE s.slot WHEN 1 THEN pk.s1 WHEN 2 THEN pk.s2 ELSE pk.s3 END AS skill_no) AS SkillChoice
JOIN @Skills ss ON ss.skill_no=SkillChoice.skill_no JOIN dbo.skills sk ON sk.id=ss.skill_id
WHERE NOT EXISTS(SELECT 1 FROM dbo.job_skills x WHERE x.job_id=j.id AND x.skill_id=sk.id);

/* Ten candidate profiles, each with four varied skills. */
INSERT dbo.candidates(user_id,full_name,city,headline,summary,total_experience_years,highest_education,open_to_work,created_at,updated_at)
SELECT u.id,p.full_name,p.city,N'Ứng viên công nghệ thông tin',N'Hồ sơ demo phục vụ kiểm thử quy trình tuyển dụng.',
       CONVERT(DECIMAL(4,1),(n.idx%8)*0.5),N'bachelor',1,@Now,@Now
FROM (SELECT ROW_NUMBER() OVER(ORDER BY email) idx,email,full_name,city FROM @People WHERE role=N'candidate') p
JOIN dbo.users u ON u.email=p.email CROSS APPLY(SELECT p.idx AS idx) n
WHERE NOT EXISTS(SELECT 1 FROM dbo.candidates c WHERE c.user_id=u.id);

;WITH CandidateRows AS
(
 SELECT ROW_NUMBER() OVER(ORDER BY p.email) idx,u.id user_id,c.id candidate_id
 FROM @People p JOIN dbo.users u ON u.email=p.email JOIN dbo.candidates c ON c.user_id=u.id WHERE p.role=N'candidate'
), SkillOffsets AS (SELECT v.n FROM (VALUES(0),(3),(7),(11)) AS v(n))
INSERT dbo.candidate_skills(candidate_id,skill_id,proficiency,years_experience)
SELECT c.candidate_id,sk.id,CONVERT(TINYINT,1+((c.idx+o.n)%5)),CONVERT(DECIMAL(3,1),((c.idx+o.n)%8)*0.5)
FROM CandidateRows c JOIN SkillOffsets o ON 1=1
CROSS APPLY(SELECT ((c.idx-1+o.n)%15)+1 AS skill_no) AS SkillChoice
JOIN @Skills ss ON ss.skill_no=SkillChoice.skill_no JOIN dbo.skills sk ON sk.id=ss.skill_id
WHERE NOT EXISTS(SELECT 1 FROM dbo.candidate_skills x WHERE x.candidate_id=c.candidate_id AND x.skill_id=sk.id);

/* cv_id is NOT NULL in the schema. Placeholder records point at a folder that this script never creates. */
INSERT dbo.cvs(candidate_id,title,file_url,parsed_text,is_default,uploaded_at)
SELECT c.id,N'CV demo không có tệp',CONCAT(N'~/App_Data/cvs/demo-seed-placeholder/NOT_PRESENT/',REPLACE(p.email,N'@',N'-'),N'.pdf'),
       N'Hồ sơ giữ chỗ cho dữ liệu demo; không chứa nội dung CV thật.',1,@Now
FROM @People p JOIN dbo.users u ON u.email=p.email JOIN dbo.candidates c ON c.user_id=u.id
WHERE p.role=N'candidate'
AND NOT EXISTS(SELECT 1 FROM dbo.cvs v WHERE v.candidate_id=c.id AND v.file_url LIKE N'~/App_Data/cvs/demo-seed-placeholder/NOT_PRESENT/%');

DECLARE @Apps TABLE(app_no INT PRIMARY KEY,candidate_no INT,job_no INT,status NVARCHAR(20));
INSERT @Apps VALUES
(1,1,1,N'applied'),(2,2,2,N'screening'),(3,3,3,N'interview'),(4,4,4,N'hired'),
(5,5,5,N'rejected'),(6,6,6,N'applied'),(7,7,7,N'screening'),(8,8,8,N'rejected'),
(9,9,9,N'interview'),(10,10,10,N'hired'),(11,1,11,N'applied'),(12,2,12,N'screening');

;WITH CandidateRows AS
(
 SELECT ROW_NUMBER() OVER(ORDER BY p.email) candidate_no,c.id candidate_id
 FROM @People p JOIN dbo.users u ON u.email=p.email JOIN dbo.candidates c ON c.user_id=u.id WHERE p.role=N'candidate'
), Scores AS
(
 SELECT a.app_no,a.status,j.id job_id,c.candidate_id,cv.id cv_id,
        CASE WHEN SUM(CONVERT(INT,js.weight)) IS NULL THEN NULL
             ELSE CONVERT(DECIMAL(5,2),ROUND(100.0*SUM(CASE WHEN cs.proficiency>=js.min_proficiency AND cs.years_experience>=js.min_years THEN js.weight ELSE 0 END)/NULLIF(SUM(js.weight),0),2)) END match_score,
        CONVERT(TINYINT,SUM(CASE WHEN js.importance=N'required' AND cs.proficiency>=js.min_proficiency AND cs.years_experience>=js.min_years THEN 1 ELSE 0 END)) required_matched,
        CONVERT(TINYINT,SUM(CASE WHEN js.importance=N'required' THEN 1 ELSE 0 END)) required_total
 FROM @Apps a JOIN @Jobs sj ON sj.job_no=a.job_no JOIN dbo.jobs j ON j.slug=sj.slug
 JOIN CandidateRows c ON c.candidate_no=a.candidate_no
 JOIN dbo.cvs cv ON cv.candidate_id=c.candidate_id AND cv.file_url LIKE N'~/App_Data/cvs/demo-seed-placeholder/NOT_PRESENT/%'
 LEFT JOIN dbo.job_skills js ON js.job_id=j.id
 LEFT JOIN dbo.candidate_skills cs ON cs.candidate_id=c.candidate_id AND cs.skill_id=js.skill_id
 GROUP BY a.app_no,a.status,j.id,c.candidate_id,cv.id
)
INSERT dbo.applications(job_id,candidate_id,cv_id,cover_letter,status,match_score,required_matched,required_total,recruiter_note,applied_at,updated_at)
SELECT s.job_id,s.candidate_id,s.cv_id,N'Tôi quan tâm đến vị trí này và mong được trao đổi thêm.',s.status,
       s.match_score,s.required_matched,s.required_total,NULL,DATEADD(day,-(s.app_no+2),@Now),
       DATEADD(day,-CASE WHEN s.status=N'applied' THEN (s.app_no+2) ELSE 1 END,@Now)
FROM Scores s
WHERE NOT EXISTS(SELECT 1 FROM dbo.applications a WHERE a.candidate_id=s.candidate_id AND a.job_id=s.job_id);

/* Status history follows the application's current status and allowed progression. */
DECLARE @History TABLE(app_no INT,step_no INT,from_status NVARCHAR(20) NULL,to_status NVARCHAR(20),actor_role NVARCHAR(20),note NVARCHAR(500));
INSERT @History VALUES
(1,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),
(2,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),(2,2,N'applied',N'screening',N'employer',N'Nhà tuyển dụng bắt đầu xem xét.'),
(3,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),(3,2,N'applied',N'screening',N'employer',N'Hồ sơ qua bước sàng lọc.'),(3,3,N'screening',N'shortlisted',N'employer',N'Hồ sơ vào danh sách rút gọn.'),(3,4,N'shortlisted',N'interview',N'employer',N'Ứng viên được mời phỏng vấn.'),
(4,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),(4,2,N'applied',N'screening',N'employer',N'Nhà tuyển dụng bắt đầu xem xét.'),(4,3,N'screening',N'shortlisted',N'employer',N'Hồ sơ vào danh sách rút gọn.'),(4,4,N'shortlisted',N'interview',N'employer',N'Ứng viên được mời phỏng vấn.'),(4,5,N'interview',N'offer',N'employer',N'Đã gửi đề nghị tuyển dụng.'),(4,6,N'offer',N'hired',N'employer',N'Ứng viên xác nhận nhận việc.'),
(5,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),(5,2,N'applied',N'rejected',N'employer',N'Kết quả xem xét hồ sơ.'),
(6,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),
(7,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),(7,2,N'applied',N'screening',N'employer',N'Nhà tuyển dụng bắt đầu xem xét.'),
(8,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),(8,2,N'applied',N'rejected',N'employer',N'Nhà tuyển dụng đã cập nhật kết quả.'),
(9,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),(9,2,N'applied',N'screening',N'employer',N'Nhà tuyển dụng bắt đầu xem xét.'),(9,3,N'screening',N'shortlisted',N'employer',N'Hồ sơ vào danh sách rút gọn.'),(9,4,N'shortlisted',N'interview',N'employer',N'Ứng viên được mời phỏng vấn.'),
(10,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),(10,2,N'applied',N'screening',N'employer',N'Nhà tuyển dụng bắt đầu xem xét.'),(10,3,N'screening',N'shortlisted',N'employer',N'Hồ sơ vào danh sách rút gọn.'),(10,4,N'shortlisted',N'interview',N'employer',N'Ứng viên được mời phỏng vấn.'),(10,5,N'interview',N'offer',N'employer',N'Đã gửi đề nghị tuyển dụng.'),(10,6,N'offer',N'hired',N'employer',N'Ứng viên xác nhận nhận việc.'),
(11,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),
(12,1,NULL,N'applied',N'candidate',N'Ứng viên đã gửi hồ sơ.'),(12,2,N'applied',N'screening',N'employer',N'Nhà tuyển dụng bắt đầu xem xét.');

;WITH CandidateRows AS
(
 SELECT ROW_NUMBER() OVER(ORDER BY p.email) candidate_no,u.id user_id,c.id candidate_id
 FROM @People p JOIN dbo.users u ON u.email=p.email JOIN dbo.candidates c ON c.user_id=u.id WHERE p.role=N'candidate'
), AppRows AS
(
 SELECT seed.app_no,a.id application_id,j.posted_by employer_id,cr.user_id candidate_user_id,a.applied_at
 FROM @Apps seed JOIN @Jobs sj ON sj.job_no=seed.job_no
 JOIN dbo.jobs j ON j.slug=sj.slug JOIN CandidateRows cr ON cr.candidate_no=seed.candidate_no
 JOIN dbo.applications a ON a.job_id=j.id AND a.candidate_id=cr.candidate_id
)
INSERT dbo.application_status_history(application_id,from_status,to_status,changed_by,note,changed_at)
SELECT ar.application_id,h.from_status,h.to_status,
       CASE h.actor_role WHEN N'candidate' THEN ar.candidate_user_id ELSE ar.employer_id END,h.note,
       DATEADD(day, h.step_no-1, ar.applied_at)
FROM AppRows ar JOIN @History h ON h.app_no=ar.app_no
WHERE NOT EXISTS(SELECT 1 FROM dbo.application_status_history x
                 WHERE x.application_id=ar.application_id AND x.to_status=h.to_status
                   AND ISNULL(x.from_status,N'')=ISNULL(h.from_status,N''));

DECLARE @News TABLE(title NVARCHAR(255) PRIMARY KEY,summary NVARCHAR(500),content NVARCHAR(MAX),cover_image_url NVARCHAR(500),status NVARCHAR(20),published_offset INT);
INSERT @News VALUES
(N'Kỹ năng nền tảng trong hành trình nghề nghiệp IT',N'Gợi ý xây dựng nền tảng chuyên môn và thói quen học tập bền vững.',N'Thị trường công nghệ thay đổi liên tục, vì vậy người làm nghề nên củng cố kiến thức nền tảng và thực hành thường xuyên. Việc hiểu vấn đề, trao đổi rõ ràng và phối hợp với đồng đội hỗ trợ quá trình phát triển nghề nghiệp.',N'~/Content/images/news/ky-nang-nen-tang-nghe-nghiep-it.png',N'published',-20),
(N'Kỹ năng mềm giúp phối hợp hiệu quả',N'Giao tiếp, chủ động và lắng nghe giúp công việc nhóm trôi chảy hơn.',N'Kỹ năng chuyên môn giúp hoàn thành phần việc, còn giao tiếp, lắng nghe và chủ động cập nhật tiến độ giúp cả nhóm phối hợp tốt. Có thể bắt đầu bằng việc thống nhất mục tiêu, nêu rõ trở ngại và phản hồi cụ thể, tôn trọng.',N'~/Content/images/news/ky-nang-mem.png',N'published',-18),
(N'Làm việc nhóm trong các dự án phần mềm',N'Giao tiếp và phối hợp giúp nhóm xử lý công việc minh bạch hơn.',N'Một dự án phần mềm thường có nhiều vai trò cùng tham gia. Thống nhất mục tiêu, ghi nhận quyết định và chia sẻ tiến độ giúp thành viên hiểu phần việc của nhau. Những thói quen này có ích ở cả nhóm làm việc tại văn phòng và nhóm phân tán.',N'~/Content/images/news/lam-viec-nhom-du-an-phan-mem.png',N'published',-16),
(N'Chuẩn bị cho buổi phỏng vấn đầu tiên',N'Những bước chuẩn bị giúp ứng viên tự tin và trả lời đúng trọng tâm.',N'Trước buổi phỏng vấn, ứng viên nên đọc kỹ mô tả công việc, chuẩn bị ví dụ về dự án đã làm và tìm hiểu thông tin công khai về doanh nghiệp. Khi trả lời, hãy nêu rõ tình huống, phần việc của mình và kết quả; đồng thời chuẩn bị câu hỏi về vai trò và cách làm việc của nhóm.',N'~/Content/images/news/phong-van-dau-tien.png',N'published',-14),
(N'Chuẩn bị hồ sơ ứng tuyển công nghệ',N'Cách trình bày kinh nghiệm và dự án cá nhân rõ ràng.',N'Hồ sơ ứng tuyển nên tập trung vào kỹ năng liên quan đến vị trí, vai trò của ứng viên trong từng dự án và kết quả có thể giải thích. Nội dung trung thực, dễ đọc giúp nhà tuyển dụng hiểu năng lực và đặt câu hỏi phù hợp trong buổi trao đổi.',N'~/Content/images/news/chuan-bi-ho-so-ung-tuyen-cong-nghe.png',N'published',-12),
(N'Cách viết CV công nghệ rõ ràng và thuyết phục',N'Tổ chức kỹ năng, kinh nghiệm và dự án để người đọc dễ nắm bắt.',N'Một CV dễ đọc thường đặt thông tin liên hệ, kỹ năng liên quan và kinh nghiệm theo thứ tự rõ ràng. Với mỗi dự án, hãy mô tả mục tiêu, công nghệ sử dụng, đóng góp cá nhân và kết quả. Chỉ nên đưa thông tin có thể giải thích khi được hỏi.',N'~/Content/images/news/cach-viet-cv.png',N'published',-10),
(N'Tìm hiểu mô hình làm việc linh hoạt',N'Một số điều cần trao đổi khi ứng tuyển vị trí remote hoặc hybrid.',N'Các nhóm có thể tổ chức làm việc từ xa hoặc kết hợp tại văn phòng theo nhu cầu. Ứng viên nên hỏi rõ thời gian phối hợp, cách trao đổi, thiết bị cần thiết và kỳ vọng của nhóm để đánh giá sự phù hợp với hoàn cảnh cá nhân.',N'~/Content/images/news/mo-hinh-lam-viec-linh-hoat.png',N'published',-8),
(N'Bắt đầu làm việc từ xa hiệu quả',N'Thói quen và điều kiện cần thống nhất khi làm việc từ xa.',N'Làm việc từ xa thuận lợi hơn khi nhóm thống nhất khung giờ phối hợp, kênh trao đổi và cách ghi nhận tiến độ. Người lao động cũng nên bố trí nơi làm việc phù hợp, chủ động báo khi gặp trở ngại và lưu lại các quyết định quan trọng để mọi người cùng nắm.',N'~/Content/images/news/lam-viec-tu-xa.png',N'published',-6),
(N'Khám phá cơ hội nghề nghiệp trong ngành logistics',N'Các nhóm công việc kết nối vận hành, kho vận và chuỗi cung ứng.',N'Ngành logistics có nhiều vị trí liên quan đến điều phối vận tải, quản lý kho, chứng từ và phân tích chuỗi cung ứng. Ứng viên nên tìm hiểu yêu cầu cụ thể của từng vai trò, khả năng sử dụng công cụ dữ liệu và mức độ phối hợp với đối tác, khách hàng.',N'~/Content/images/news/nghe-logistics.png',N'published',-4),
(N'Cơ hội nghề nghiệp trong lĩnh vực nhân sự y tế',N'Tìm hiểu các vai trò hỗ trợ tuyển dụng và vận hành nhân sự tại cơ sở y tế.',N'Các cơ sở y tế cần đội ngũ nhân sự cho tuyển dụng, đào tạo, chấm công và hỗ trợ quy trình lao động. Người quan tâm nên tìm hiểu đặc thù ca trực, yêu cầu bảo mật thông tin và cách phối hợp với các bộ phận chuyên môn trước khi ứng tuyển.',N'~/Content/images/news/nhan-su-y-te.png',N'published',-3),
(N'Phát triển nghề nghiệp trong kế toán tài chính',N'Kinh nghiệm, độ chính xác và kỹ năng công cụ là nền tảng của lĩnh vực.',N'Người làm kế toán tài chính thường cần nắm vững nghiệp vụ, kiểm tra chứng từ cẩn thận và sử dụng thành thạo công cụ làm việc. Khi tìm vị trí mới, hãy xem kỹ phạm vi công việc, phần mềm đang dùng, kỳ báo cáo và cơ hội học hỏi trong đội ngũ.',N'~/Content/images/news/ke-toan-tai-chinh.png',N'published',-2),
(N'Cách trao đổi về mức lương khi phỏng vấn',N'Chuẩn bị thông tin và trao đổi kỳ vọng một cách rõ ràng, chuyên nghiệp.',N'Trước khi trao đổi lương, ứng viên nên tìm hiểu phạm vi trách nhiệm, chuẩn bị mức kỳ vọng phù hợp với kinh nghiệm và cân nhắc tổng đãi ngộ. Hãy trình bày căn cứ của mình rõ ràng, đồng thời hỏi thêm về chế độ, phạm vi công việc và tiêu chí đánh giá.',N'~/Content/images/news/dam-phan-muc-luong.png',N'published',-1),
(N'Ghi chú bản nháp về định hướng nghề nghiệp',N'Bài viết nháp dùng cho quy trình biên tập.',N'Bản nháp này chưa được biên tập để phát hành. Nội dung nêu các câu hỏi chung về định hướng nghề nghiệp công nghệ và cần được hoàn thiện trước khi công khai.',N'~/Content/images/news/hoc-tiep-hay-di-lam.png',N'draft',NULL),
(N'Lưu trữ: góc nhìn về học tập liên tục',N'Bài viết đã lưu trữ, không xuất hiện ở danh sách công khai.',N'Học tập liên tục có thể bao gồm đọc tài liệu, thực hành, trao đổi với đồng nghiệp và nhìn lại những điều đã làm. Mỗi người có thể chọn cách học phù hợp với mục tiêu và nhịp độ của mình.',N'~/Content/images/news/hoc-tap-lien-tuc.png',N'archived',-45);
UPDATE n SET n.summary=s.summary,n.content=s.content,n.cover_image_url=s.cover_image_url,n.status=s.status,
    n.published_at=CASE WHEN s.status=N'published' THEN COALESCE(n.published_at,DATEADD(day,s.published_offset,@Now)) ELSE NULL END,n.updated_at=@Now
FROM dbo.news_articles n JOIN @News s ON s.title=n.title;
INSERT dbo.news_articles(title,summary,content,cover_image_url,status,created_by,published_at,created_at,updated_at)
SELECT s.title,s.summary,s.content,s.cover_image_url,s.status,u.id,
       CASE WHEN s.status IN(N'published',N'archived') THEN DATEADD(day,s.published_offset,@Now) ELSE NULL END,
       @Now,@Now
FROM @News s CROSS JOIN dbo.users u
WHERE u.email=N'admin@recruitment-example.com'
AND NOT EXISTS(SELECT 1 FROM dbo.news_articles n WHERE n.title=s.title);

COMMIT TRANSACTION;

/* Post-run counts: expected 8 companies, 20 jobs, 10 candidates, 12 applications, 14 articles. */
SELECT N'Companies' AS seeded_type,COUNT_BIG(*) AS row_count FROM dbo.companies WHERE tax_code LIKE N'990000000%'
UNION ALL SELECT N'Jobs',COUNT_BIG(*) FROM dbo.jobs WHERE slug LIKE N'demo-%'
UNION ALL SELECT N'Candidates',COUNT_BIG(*) FROM dbo.candidates c JOIN dbo.users u ON u.id=c.user_id WHERE u.email LIKE N'ungvien%@demo-example.com'
UNION ALL SELECT N'Applications',COUNT_BIG(*) FROM dbo.applications a JOIN dbo.candidates c ON c.id=a.candidate_id JOIN dbo.users u ON u.id=c.user_id WHERE u.email LIKE N'ungvien%@demo-example.com'
UNION ALL SELECT N'News',COUNT_BIG(*) FROM dbo.news_articles WHERE title IN(SELECT title FROM @News);
