using System;
using System.Data.Entity;
using System.Linq;
using recruitment_website.Constants;
using recruitment_website.DAL;
using recruitment_website.Models.News;
using recruitment_website.Models.Shared;

namespace recruitment_website.Services
{
    public class NewsService : INewsService
    {
        private const int PublicPageSize = 9;
        private const int AdminPageSize = 20;
        private readonly recruitment_dbEntities _db;

        public NewsService(recruitment_dbEntities db)
        {
            _db = db;
        }

        public NewsIndexViewModel GetPublicNews(int page)
        {
            DateTime now = DateTime.Now;
            var query = PublicQuery(now);
            int total = query.Count();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PublicPageSize));
            page = Math.Min(Math.Max(1, page), totalPages);

            return new NewsIndexViewModel
            {
                Page = page,
                TotalItems = total,
                TotalPages = totalPages,
                Items = query.OrderByDescending(article => article.published_at)
                    .ThenByDescending(article => article.id)
                    .Skip((page - 1) * PublicPageSize).Take(PublicPageSize)
                    .Select(article => new NewsListItemViewModel
                    {
                        Id = article.id,
                        Title = article.title,
                        Summary = article.summary,
                        CoverImageUrl = article.cover_image_url,
                        PublishedAt = article.published_at
                    }).ToList(),
                Pagination = new PaginationViewModel
                {
                    Page = page,
                    TotalPages = totalPages,
                    Action = "Index",
                    Controller = "News"
                }
            };
        }

        public NewsDetailViewModel GetPublicNewsDetail(long id)
        {
            DateTime now = DateTime.Now;
            var article = PublicQuery(now).Where(item => item.id == id)
                .Select(item => new NewsDetailViewModel
                {
                    Id = item.id,
                    Title = item.title,
                    Summary = item.summary,
                    Content = item.content,
                    CoverImageUrl = item.cover_image_url,
                    PublishedAt = item.published_at.Value
                }).FirstOrDefault();

            if (article == null) return null;

            article.RelatedNews = PublicQuery(now).Where(item => item.id != id)
                .OrderByDescending(item => item.published_at).ThenByDescending(item => item.id)
                .Take(3)
                .Select(item => new NewsListItemViewModel
                {
                    Id = item.id,
                    Title = item.title,
                    Summary = item.summary,
                    CoverImageUrl = item.cover_image_url,
                    PublishedAt = item.published_at
                }).ToList();
            return article;
        }

        public AdminNewsIndexViewModel GetAdminNews(string status, string keyword, int page)
        {
            if (!NewsStatus.All.Contains(status)) status = null;
            IQueryable<news_articles> query = _db.news_articles.AsNoTracking();
            if (status != null) query = query.Where(item => item.status == status);
            keyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            if (keyword != null)
            {
                if (keyword.Length > 100) keyword = keyword.Substring(0, 100);
                query = query.Where(item => item.title.Contains(keyword));
            }

            int total = query.Count();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)AdminPageSize));
            page = Math.Min(Math.Max(1, page), totalPages);
            return new AdminNewsIndexViewModel
            {
                Status = status,
                Keyword = keyword,
                Page = page,
                TotalPages = totalPages,
                TotalItems = total,
                Items = query.OrderByDescending(item => item.updated_at).ThenByDescending(item => item.id)
                    .Skip((page - 1) * AdminPageSize).Take(AdminPageSize)
                    .Select(item => new AdminNewsListItemViewModel
                    {
                        Id = item.id,
                        Title = item.title,
                        Summary = item.summary,
                        CoverImageUrl = item.cover_image_url,
                        Status = item.status,
                        PublishedAt = item.published_at,
                        CreatedAt = item.created_at
                    }).ToList()
            };
        }

        public NewsFormViewModel GetForEdit(long id)
        {
            return _db.news_articles.AsNoTracking().Where(item => item.id == id)
                .Select(item => new NewsFormViewModel
                {
                    Id = item.id,
                    Title = item.title,
                    Summary = item.summary,
                    Content = item.content,
                    CoverImageUrl = item.cover_image_url
                }).FirstOrDefault();
        }

        public long Create(NewsFormViewModel model, long userId, string coverImageUrl)
        {
            DateTime now = DateTime.Now;
            var article = new news_articles
            {
                title = model.Title.Trim(),
                summary = CleanSummary(model.Summary),
                content = model.Content,
                cover_image_url = coverImageUrl,
                status = NewsStatus.Draft,
                created_by = userId,
                published_at = null,
                created_at = now,
                updated_at = now
            };
            _db.news_articles.Add(article);
            _db.SaveChanges();
            return article.id;
        }

        public bool Update(NewsFormViewModel model, string coverImageUrl)
        {
            if (model == null || !model.Id.HasValue) return false;
            var article = _db.news_articles.FirstOrDefault(item => item.id == model.Id.Value);
            if (article == null) return false;

            article.title = model.Title.Trim();
            article.summary = CleanSummary(model.Summary);
            article.content = model.Content;
            if (!string.IsNullOrWhiteSpace(coverImageUrl)) article.cover_image_url = coverImageUrl;
            article.updated_at = DateTime.Now;
            _db.SaveChanges();
            return true;
        }

        public NewsActionResult ChangeStatus(long id, string newStatus)
        {
            if (!NewsStatus.All.Contains(newStatus)) return NewsActionResult.InvalidStatus;
            var article = _db.news_articles.Find(id);
            if (article == null) return NewsActionResult.NotFound;

            DateTime now = DateTime.Now;
            if (newStatus == NewsStatus.Published && !article.published_at.HasValue)
                article.published_at = now;
            article.status = newStatus;
            article.updated_at = now;
            _db.SaveChanges();
            return NewsActionResult.Success;
        }

        private IQueryable<news_articles> PublicQuery(DateTime now)
        {
            return _db.news_articles.AsNoTracking()
                .Where(article => article.status == NewsStatus.Published
                    && article.published_at.HasValue && article.published_at.Value <= now);
        }

        private static string CleanSummary(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
