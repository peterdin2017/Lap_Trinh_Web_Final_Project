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