using System.Collections.Generic;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class AnalyticsIndexViewModel
    {
        public DiscountModelMetadata ModelMetadata
        {
            get; set;
        }
        public List<DiscountRecommendation> Recommendations
        {
            get; set;
        }
    }
}
