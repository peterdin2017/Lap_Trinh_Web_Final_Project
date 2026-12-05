using System;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class ProductDiscountPageViewModel
    {
        public List<ProductDiscountRowViewModel> Suggestions { get; set; } = new List<ProductDiscountRowViewModel>();
        public List<ProductDiscountRowViewModel> DiscountedProducts { get; set; } = new List<ProductDiscountRowViewModel>();
        public List<ProductDiscountRowViewModel> SelectableProducts { get; set; } = new List<ProductDiscountRowViewModel>();
    }

    public class ProductDiscountRowViewModel
    {
        public long ProductId
        {
            get; set;
        }
        public string ProductName
        {
            get; set;
        }
        public string ImageUrl
        {
            get; set;
        }
        public decimal Price
        {
            get; set;
        }
        public int DiscountPercent
        {
            get; set;
        }
        public DateTime? DiscountStartDate
        {
            get; set;
        }
        public DateTime? DiscountEndDate
        {
            get; set;
        }
        public int StockQuantity
        {
            get; set;
        }
        public int SoldCount
        {
            get; set;
        }
        public string SuggestionReason
        {
            get; set;
        }
        public bool IsDiscountActive
        {
            get
            {
                DateTime now = DateTime.Now;
                if (DiscountPercent <= 0)
                    return false;
                if (DiscountStartDate.HasValue && DiscountStartDate.Value > now)
                    return false;
                if (DiscountEndDate.HasValue && DiscountEndDate.Value < now)
                    return false;
                return true;
            }
        }

        public decimal FinalPrice
        {
            get
            {
                if (IsDiscountActive)
                    return Math.Round(Price * (100 - DiscountPercent) / 100m, 0, MidpointRounding.AwayFromZero);
                return Price;
            }
        }
    }

    public class ProductDiscountRequest
    {
        public long ProductId
        {
            get; set;
        }
        public string ProductIds
        {
            get; set;
        }
        public int DiscountPercent
        {
            get; set;
        }
        public DateTime? DiscountStartDate
        {
            get; set;
        }
        public DateTime? DiscountEndDate
        {
            get; set;
        }
    }
}
