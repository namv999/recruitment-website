📁 recruitment-website (chỉ liệt kê mã nguồn và cấu hình liên quan)
├─📄 CONVENTIONS.md
├─📄 AGENTS.md
├─📄 TEAM_SETUP.md
├─📄 ConnectionStrings.config.example
├─📄 Global.asax
├─📄 Global.asax.cs
├─📄 Web.config
├─📄 Web.Debug.config
├─📄 Web.Release.config
├─📄 recruitment-website.csproj
├─📄 recruitment-website.sln
├─📄 packages.config
├─📁 App_Start
│  ├─📄 BundleConfig.cs
│  ├─📄 FilterConfig.cs
│  ├─📄 RouteConfig.cs
│  └─📄 WebApiConfig.cs
├─📁 Constants
│  └─📄 AppConstants.cs
├─📁 Content
│  ├─📄 ... (các file Bootstrap dựng sẵn)
│  ├─📄 Site.css
│  └─📁 css
│     ├─📁 admin
│     │  └─📄 admin.css
│     ├─📁 application
│     │  └─📄 application.css
│     ├─📁 auth
│     │  └─📄 auth.css
│     ├─📁 candidate
│     │  └─📄 candidate.css
│     ├─📁 company
│     │  └─📄 company.css
│     ├─📁 home
│     │  └─📄 home.css
│     ├─📁 job
│     │  └─📄 job.css
│     ├─📁 news
│     │  └─📄 news.css
│     ├─📁 Shared
│     │  └─📄 skill-selector.css
│     └─📄 site.css
├─📁 Controllers
│  ├─📄 AccountController.cs
│  ├─📄 AdminController.cs
│  ├─📄 ApplicationController.cs
│  ├─📁 Api
│  │  ├─📄 CompaniesApiController.cs
│  │  └─📄 JobsApiController.cs
│  ├─📄 BaseController.cs
│  ├─📄 CandidateController.cs
│  ├─📄 CompanyController.cs
│  ├─📄 HomeController.cs
│  ├─📄 JobController.cs
│  ├─📄 NewsController.cs
│  ├─📄 NotificationController.cs
│  └─📄 SavedJobController.cs
├─📁 DAL
│  ├─📄 RecruitmentModel.edmx
│  ├─📄 news_articles.cs
│  ├─📄 notification_reads.cs
│  └─📄 notifications.cs
├─📁 docs
│  ├─📄 API.md
│  ├─📄 AUDIT-REPORT.md
│  ├─📄 AUDIT-REPORT-2.md
│  ├─📄 AUDIT-REPORT-3.md
│  ├─📄 PROJECT-STRUCTURE.md
│  └─📁 sql
│     ├─📄 README-seed.md
│     ├─📄 db_recruitment_2.md
│     ├─📄 recruitment_db.sql
│     ├─📄 seed-demo-accounts.sql
│     └─📄 seed-demo-data.sql
├─📁 Filters
│  └─📄 AuthorizeRoleAttribute.cs
├─📁 Infrastructure
│  └─📄 InvariantDecimalModelBinder.cs
├─📁 Models
│  ├─📄 LoginViewModel.cs
│  ├─📄 RegisterViewModel.cs
│  ├─📁 Admin
│  │  └─📄 AdminViewModels.cs
│  ├─📁 Application
│  │  ├─📄 ApplicationApplyViewModel.cs
│  │  ├─📄 ApplicationEmployerViewModels.cs
│  │  ├─📄 MatchResult.cs
│  │  └─📄 ApplicationListViewModels.cs
│  ├─📁 Api
│  │  ├─📄 CompanyDetailDto.cs
│  │  ├─📄 CompanyListItemDto.cs
│  │  ├─📄 JobDetailDto.cs
│  │  ├─📄 JobListItemDto.cs
│  │  └─📄 PagedResultDto.cs
│  ├─📁 Candidate
│  │  ├─📄 CandidateEditViewModel.cs
│  │  ├─📄 CandidateProfileViewModel.cs
│  │  ├─📄 CandidateSkillViewModels.cs
│  │  ├─📄 CvListViewModel.cs
│  │  ├─📄 EducationFormViewModel.cs
│  │  └─📄 ExperienceFormViewModel.cs
│  ├─📁 Company
│  │  ├─📄 CompanyContactViewModel.cs
│  │  ├─📄 CompanyDetailViewModel.cs
│  │  ├─📄 CompanyEditViewModel.cs
│  │  ├─📄 CompanyIndexViewModel.cs
│  │  ├─📄 CompanyJobItemViewModel.cs
│  │  ├─📄 CompanyListItemViewModel.cs
│  │  ├─📄 CompanyLogoViewModel.cs
│  │  └─📄 CompanyProfileViewModel.cs
│  ├─📁 Home
│  │  ├─📄 HomeIndexViewModel.cs
│  │  └─📄 HomePageViewModel.cs
│  ├─📁 Job
│  │  ├─📄 JobCardViewModel.cs
│  │  ├─📄 JobCreateViewModel.cs
│  │  ├─📄 JobDetailViewModel.cs
│  │  ├─📄 JobDiscoveryViewModels.cs
│  │  ├─📄 JobDisplayHelper.cs
│  │  ├─📄 JobEditViewModel.cs
│  │  ├─📄 JobFormViewModel.cs
│  │  ├─📄 JobManageItemViewModel.cs
│  │  ├─📄 JobSearchViewModel.cs
│  │  ├─📄 JobSkillCriteriaViewModel.cs
│  │  └─📄 JobSelectLists.cs
│  ├─📁 News
│  │  ├─📄 AdminNewsIndexViewModel.cs
│  │  ├─📄 NewsDetailViewModel.cs
│  │  ├─📄 NewsFormViewModel.cs
│  │  ├─📄 NewsIndexViewModel.cs
│  │  └─📄 NewsListItemViewModel.cs
│  ├─📁 Notification
│  │  └─📄 NotificationViewModels.cs
│  ├─📁 SavedJob
│  │  └─📄 SavedJobItemViewModel.cs
│  └─📁 Shared
│     ├─📄 PaginationViewModel.cs
│     └─📄 SkillSelectorViewModel.cs
├─📁 Properties
│  └─📄 AssemblyInfo.cs
├─📁 Services
│  ├─📄 AdminJobService.cs
│  ├─📄 ApplicationService.cs
│  ├─📄 CompanyLogoStorage.cs
│  ├─📄 HomeService.cs
│  ├─📄 IApplicationService.cs
│  ├─📄 IHomeService.cs
│  ├─📄 IJobService.cs
│  ├─📄 IMatchingService.cs
│  ├─📄 INewsService.cs
│  ├─📄 INotificationService.cs
│  ├─📄 JobService.cs
│  ├─📄 MatchingService.cs
│  ├─📄 NewsCoverStorage.cs
│  ├─📄 NewsService.cs
│  ├─📄 NotificationService.cs
│  ├─📄 PublicApiService.cs
│  ├─📄 SlugHelper.cs
│  └─📄 StatusChangeResult.cs
├─📁 Scripts
│  ├─📄 ... (Bootstrap, jQuery, validation, Modernizr và file dựng sẵn)
│  ├─📄 site.js
│  ├─📁 admin
│  │  └─📄 admin.js
│  ├─📁 application
│  │  └─📄 application.js
│  ├─📁 auth
│  │  └─📄 auth.js
│  ├─📁 candidate
│  │  ├─📄 candidate.js
│  │  ├─📄 cv-upload.js
│  │  └─📄 saved-job.js
│  ├─📁 company
│  │  └─📄 company.js
│  ├─📁 job
│  │  ├─📄 job-gallery.js
│  │  ├─📄 job-preview.js
│  │  ├─📄 job-search-suggest.js
│  │  └─📄 job.js
│  ├─📁 notification
│  │  └─📄 notification.js
│  └─📁 Shared
│     └─📄 skill-selector.js
└─📁 Views
   ├─📄 _ViewStart.cshtml
   ├─📄 Web.config
   ├─📁 Account
   │  ├─📄 Login.cshtml
   │  └─📄 Register.cshtml
   ├─📁 Admin
   │  ├─📄 _AdminNav.cshtml
   │  ├─📄 Categories.cshtml
   │  ├─📄 Companies.cshtml
   │  ├─📄 Index.cshtml
   │  ├─📄 Jobs.cshtml
   │  ├─📄 News.cshtml
   │  ├─📄 NewsForm.cshtml
   │  ├─📄 Notifications.cshtml
   │  ├─📄 PendingJobs.cshtml
   │  ├─📄 Skills.cshtml
   │  └─📄 Users.cshtml
   ├─📁 Application
   │  ├─📄 Apply.cshtml
   │  ├─📄 ByJob.cshtml
   │  ├─📄 Details.cshtml
   │  ├─📄 Index.cshtml
   │  └─📄 Review.cshtml
   ├─📁 Candidate
   │  ├─📄 Cvs.cshtml
   │  ├─📄 Edit.cshtml
   │  ├─📄 Profile.cshtml
   │  └─📄 Skills.cshtml
   ├─📁 Company
   │  ├─📄 Details.cshtml
   │  ├─📄 Edit.cshtml
   │  ├─📄 Index.cshtml
   │  └─📄 Profile.cshtml
   ├─📁 Home
   │  ├─📄 About.cshtml
   │  ├─📄 AccessDenied.cshtml
   │  ├─📄 Contact.cshtml
   │  └─📄 Index.cshtml
   ├─📁 Job
   │  ├─📄 _JobForm.cshtml
   │  ├─📄 Create.cshtml
   │  ├─📄 Details.cshtml
   │  ├─📄 Edit.cshtml
   │  ├─📄 Index.cshtml
   │  └─📄 MyJobs.cshtml
   ├─📁 News
   │  ├─📄 _NewsCover.cshtml
   │  ├─📄 Details.cshtml
   │  └─📄 Index.cshtml
   ├─📁 Notification
   │  └─📄 Index.cshtml
   ├─📁 SavedJob
   │  └─📄 Index.cshtml
   └─📁 Shared
      ├─📄 _ApplicationStatusBadge.cshtml
      ├─📄 _CompanyLogo.cshtml
      ├─📄 _JobCard.cshtml
      ├─📄 _JobCover.cshtml
      ├─📄 _Layout.cshtml
      ├─📄 _MatchBadge.cshtml
      ├─📄 _Pagination.cshtml
      ├─📄 _SkillSelector.cshtml
      └─📄 Error.cshtml

> Dấu `...` thay cho các file Bootstrap, jQuery, validation, Modernizr và file minified/map dựng sẵn. CSS/JavaScript riêng của project được liệt kê đầy đủ. Ảnh/favicon, CV upload trong `App_Data`, `packages/`, `bin/`, `obj/` không được liệt kê.
>
> Cấu trúc phản ánh các file mã nguồn và cấu hình hiện có trong project. Các thư mục runtime như `App_Data`, `uploads`, `packages/`, `bin/`, `obj/` và file thư viện dựng sẵn không được liệt kê đầy đủ.
