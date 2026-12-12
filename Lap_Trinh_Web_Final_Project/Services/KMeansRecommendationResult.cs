using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public class KMeansRecommendationResult
    {
        public List<ProductCardViewModel> Products
        {
            get; set;
        }

        public long? CategoryId
        {
            get; set;
        }

        public string CategoryName
        {
            get; set;
        }

        public string Title
        {
            get; set;
        }

        public string Subtitle
        {
            get; set;
        }

        public bool HasCategoryPreference
        {
            get; set;
        }

        public KMeansRecommendationResult()
        {
            Products = new List<ProductCardViewModel>();
            CategoryName = string.Empty;
            Title = "Gợi ý dành cho bạn";
            Subtitle = string.Empty;
            HasCategoryPreference = false;
        }
    }
}