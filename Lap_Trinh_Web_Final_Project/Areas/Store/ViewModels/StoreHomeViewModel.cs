using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels
{
    public class ProductCardViewModel
    {
        public long ProductId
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
        public List<ProductCardViewModel> Products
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
    }
}