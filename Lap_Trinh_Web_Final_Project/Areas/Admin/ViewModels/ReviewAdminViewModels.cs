using System;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class ReviewAdminListViewModel
    {
        public string StatusFilter
        {
            get; set;
        }
        public IList<ReviewAdminRowViewModel> Reviews
        {
            get; set;
        }
        public ReviewAdminListViewModel()
        {
            Reviews = new List<ReviewAdminRowViewModel>();
        }
    }

    public class ReviewAdminRowViewModel
    {
        public long ReviewId
        {
            get; set;
        }
        public long ProductId
        {
            get; set;
        }
        public long OrderId
        {
            get; set;
        }
        public string OrderCode
        {
            get; set;
        }
        public string ProductName
        {
            get; set;
        }
        public string CustomerName
        {
            get; set;
        }
        public string VariantName
        {
            get; set;
        }
        public int Rating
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
        public string Status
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
    }
}
