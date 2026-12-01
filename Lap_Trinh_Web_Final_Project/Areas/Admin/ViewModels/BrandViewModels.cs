using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class BrandListItem
    {
        public string BrandName { get; set; }
        public string SampleImageUrl { get; set; }
        public int ProductCount { get; set; }
        public int ActiveProductCount { get; set; }
        public int TotalStock { get; set; }
        public int OutOfStockCount { get; set; }
        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }
        public bool HasOrdersOrCarts { get; set; }

        public bool IsProtected
        {
            get { return ActiveProductCount > 0 || HasOrdersOrCarts; }
        }
    }

    public class BrandProductSelectItem
    {
        public long ProductId { get; set; }
        public string ProductName { get; set; }
        public string CurrentBrand { get; set; }
        public string CategoryName { get; set; }
        public string Status { get; set; }
    }

    public class BrandsIndexViewModel
    {
        public int TotalBrands { get; set; }
        public int BrandedProductCount { get; set; }
        public int UnbrandedProductCount { get; set; }

        public List<BrandListItem> Brands { get; set; } = new List<BrandListItem>();
        public List<BrandProductSelectItem> AllProducts { get; set; } = new List<BrandProductSelectItem>();
    }
}
