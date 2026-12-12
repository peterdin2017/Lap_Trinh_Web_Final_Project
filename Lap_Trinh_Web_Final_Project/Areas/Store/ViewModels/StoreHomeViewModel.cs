using System;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels
{
    public class ProductCardViewModel
    {
        public long ProductId
        {
            get; set;
        }
        public long CategoryId
        {
            get; set;
        }
        public string ProductName
        {
            get; set;
        }
        public string Brand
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
        public bool IsDiscountActive
        {
            get
            {
                DateTime now = DateTime.Now;
                return DiscountPercent > 0 &&
                       (!DiscountStartDate.HasValue || DiscountStartDate.Value <= now) &&
                       (!DiscountEndDate.HasValue || DiscountEndDate.Value >= now);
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
        public decimal RatingAvg
        {
            get; set;
        }
        public int RatingCount
        {
            get; set;
        }
        public int SoldCount
        {
            get; set;
        }
        public int VariantCount
        {
            get; set;
        }
        public string CategoryName
        {
            get; set;
        }
        public string ImageUrl
        {
            get; set;
        }
        public bool HetHang
        {
            get; set;
        }
        public bool HasVariants
        {
            get; set;
        }
    }

    public class CategoryItemViewModel
    {
        public long CategoryId
        {
            get; set;
        }
        public string CategoryName
        {
            get; set;
        }
    }

    public class StoreHomeViewModel
    {
        public List<CategoryItemViewModel> Categories
        {
            get; set;
        }
        public List<ProductCardViewModel> RecommendedProducts { get; set; } = new List<ProductCardViewModel>();
        public List<ProductCardViewModel> Products
        {
            get; set;
        }
        public List<ProductCardViewModel> BestSellingProducts
        {
            get; set;
        }
        public long? SelectedCategoryId
        {
            get; set;
        }
        public string SelectedCategoryName
        {
            get; set;
        }
        public string Keyword
        {
            get; set;
        }

        public StoreHomeViewModel()
        {
            Categories = new List<CategoryItemViewModel>();
            RecommendedProducts = new List<ProductCardViewModel>();
            Products = new List<ProductCardViewModel>();
            BestSellingProducts = new List<ProductCardViewModel>();
        }
    }
}
