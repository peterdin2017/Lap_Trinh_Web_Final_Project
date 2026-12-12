using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels
{
    public class ProductsIndexViewModel
    {
        public List<CategoryItemViewModel> Categories
        {
            get; set;
        }
        public List<string> Brands
        {
            get; set;
        }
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
        public string Brand
        {
            get; set;
        }
        public string Keyword
        {
            get; set;
        }
        public decimal? MinPrice
        {
            get; set;
        }
        public decimal? MaxPrice
        {
            get; set;
        }
        public bool OnlyDiscount
        {
            get; set;
        }
        public string Sort
        {
            get; set;
        }
        public int Page
        {
            get; set;
        }
        public int PageSize
        {
            get; set;
        }
        public int TotalCount
        {
            get; set;
        }
        public int TotalPages
        {
            get; set;
        }

        public ProductsIndexViewModel()
        {
            Categories = new List<CategoryItemViewModel>();
            Brands = new List<string>();
            Products = new List<ProductCardViewModel>();
            CategoryName = string.Empty;
            Brand = string.Empty;
            Keyword = string.Empty;
            Sort = "featured";
            Page = 1;
            PageSize = 12;
        }
    }
}
