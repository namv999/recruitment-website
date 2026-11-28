using recruitment_website.Models.News;

namespace recruitment_website.Services
{
    public interface INewsService
    {
        NewsIndexViewModel GetPublicNews(int page);
        NewsDetailViewModel GetPublicNewsDetail(long id);
        AdminNewsIndexViewModel GetAdminNews(string status, string keyword, int page);
        NewsFormViewModel GetForEdit(long id);
        long Create(NewsFormViewModel model, long userId, string coverImageUrl);
        bool Update(NewsFormViewModel model, string coverImageUrl);
        NewsActionResult ChangeStatus(long id, string newStatus);
    }

    public enum NewsActionResult
    {
        Success,
        NotFound,
        InvalidStatus
    }
}
