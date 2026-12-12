using System;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels.Reviews
{
    public class ReviewSectionViewModel
    {
        public long ProductId
        {
            get; set;
        }
        public decimal AverageRating
        {
            get; set;
        }
        public int TotalReviews
        {
            get; set;
        }
        public int ImageReviewCount
        {
            get; set;
        }
        public int[] StarCounts
        {
            get; set;
        }
        public bool CanReview
        {
            get; set;
        }
        public long? EligibleOrderId
        {
            get; set;
        }
        public IList<ProductReviewItemViewModel> Reviews
        {
            get; set;
        }

        public ReviewSectionViewModel()
        {
            StarCounts = new int[6];
            Reviews = new List<ProductReviewItemViewModel>();
        }
    }

    public class ProductReviewItemViewModel
    {
        public long ReviewId
        {
            get; set;
        }
        public string CustomerName
        {
            get; set;
        }
        public int Rating
        {
            get; set;
        }
        public string VariantName
        {
            get; set;
        }
        public string Comment
        {
            get; set;
        }
        public string ImageUrls
        {
            get; set;
        }
        public string AdminReply
        {
            get; set;
        }
        public DateTime CreatedAt
        {
            get; set;
        }
        public DateTime? RepliedAt
        {
            get; set;
        }
    }

    public class ProductReviewRow
    {
        public long ReviewId
        {
            get; set;
        }
        public long ProductId
        {
            get; set;
        }
        public long UserId
        {
            get; set;
        }
        public long OrderId
        {
            get; set;
        }
        public int Rating
        {
            get; set;
        }
        public string VariantName
        {
            get; set;
        }
        public string Comment
        {
            get; set;
        }
        public string AdminReply
        {
            get; set;
        }
        public DateTime? RepliedAt
        {
            get; set;
        }
        public DateTime CreatedAt
        {
            get; set;
        }
        public string CustomerName
        {
            get; set;
        }
        public string ImageUrls
        {
            get; set;
        }
    }

    public class ReviewStarCountRow
    {
        public int Rating
        {
            get; set;
        }
        public int Total
        {
            get; set;
        }
    }

    public class ReviewRollupRow
    {
        public decimal? AverageRating
        {
            get; set;
        }
        public int TotalReviews
        {
            get; set;
        }
        public int ImageReviewCount
        {
            get; set;
        }
    }
}
