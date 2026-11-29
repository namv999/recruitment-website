using System.Collections.Generic;
using recruitment_website.Models.Job;
using recruitment_website.Models.News;

namespace recruitment_website.Models.Home
{
    public class HomeIndexViewModel : HomePageViewModel
    {
        public HomeIndexViewModel()
        {
            LatestJobs = new List<JobCardViewModel>();
            TopCategories = new List<HomeCategoryItemViewModel>();
            FeaturedCompanies = new List<FeaturedCompanyItemViewModel>();
            LatestNews = new List<NewsListItemViewModel>();
        }

        public List<JobCardViewModel> LatestJobs { get; set; }
        public List<HomeCategoryItemViewModel> TopCategories { get; set; }
        public List<FeaturedCompanyItemViewModel> FeaturedCompanies { get; set; }
        public List<NewsListItemViewModel> LatestNews { get; set; }
    }

    public class HomeCategoryItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int JobCount { get; set; }
    }

    public class FeaturedCompanyItemViewModel
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public string LogoUrl { get; set; }
        public int JobCount { get; set; }
        public string Description { get; set; }
    }
}
