using System;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels
{
    public class ProductDetailViewModel
    {
        public long ProductId
        {
            get; set;
        }
        public string ProductName
        {
            get; set;
        }
        public string Description
        {
            get; set;
        }
        public string Brand
        {
            get; set;
        }

        public long CategoryId
        {
            get; set;
        }
        public long? ParentCategoryId
        {
            get; set;
        }
        public string CategoryName
        {
            get; set;
        }
        public string ParentCategoryName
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
        public int StockQuantity
        {
            get; set;
        }
        public int? WeightGram
        {
            get; set;
        }
        public string ImageUrl
        {
            get; set;
        }

        public List<ProductDetailImageViewModel> GalleryImages
        {
            get; set;
        }
            = new List<ProductDetailImageViewModel>();

        public List<ProductVariantDetailViewModel> Variants
        {
            get; set;
        }
            = new List<ProductVariantDetailViewModel>();

        public List<ProductCardViewModel> AlsoViewedProducts { get; set; } = new List<ProductCardViewModel>();

        public List<ProductCardViewModel> RelatedProducts
        {
            get; set;
        }
            = new List<ProductCardViewModel>();
    }

    public class ProductDetailImageViewModel
    {
        public string ImageUrl
        {
            get; set;
        }
        public long? VariantId
        {
            get; set;
        }
        public string AltText
        {
            get; set;
        }
    }

    public class ProductVariantDetailViewModel
    {
        public long VariantId
        {
            get; set;
        }
        public string VariantName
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
        public int StockQuantity
        {
            get; set;
        }
        public string ImageUrl
        {
            get; set;
        }
    }
}