using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class ProductCreateViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
        [StringLength(200, ErrorMessage = "Tên sản phẩm tối đa 200 ký tự")]
        public string ProductName
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        public long? CategoryId
        {
            get; set;
        }

        [StringLength(100, ErrorMessage = "Thương hiệu tối đa 100 ký tự")]
        public string Brand
        {
            get; set;
        }

        // draft | active | hidden
        public string Status { get; set; } = "draft";

        [Range(0, int.MaxValue, ErrorMessage = "Khối lượng phải từ 0 gram trở lên")]
        public int? WeightGram
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập giá bán")]
        [Range(0, 999999999999, ErrorMessage = "Giá bán phải từ 0 đến 999.999.999.999 ₫")]
        public decimal? Price
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập tồn kho (nhập 0 nếu hết hàng)")]
        [Range(0, int.MaxValue, ErrorMessage = "Tồn kho phải từ 0 trở lên")]
        public int? StockQuantity { get; set; } = 0;

        public string Description
        {
            get; set;
        }

        // Ảnh đại diện chính -> Products.ImageUrl
        public HttpPostedFileBase MainImage
        {
            get; set;
        }

        // Ảnh phụ -> ProductImages
        public IEnumerable<HttpPostedFileBase> ExtraImages
        {
            get; set;
        }

        // Biến thể -> ProductVariants
        public List<VariantInput> Variants
        {
            get; set;
        }
            = new List<VariantInput>();

        // Dữ liệu hỗ trợ vẽ form
        public IEnumerable<SelectListItem> Categories
        {
            get; set;
        }

        public List<string> Brands
        {
            get; set;
        }
    }

    public class VariantInput
    {
        public string VariantName
        {
            get; set;
        }

        public decimal? Price
        {
            get; set;
        }

        public int? StockQuantity
        {
            get; set;
        }

        public HttpPostedFileBase Image
        {
            get; set;
        }

        public bool TrongRong()
        {
            return string.IsNullOrWhiteSpace(VariantName)
                && Price == null
                && (StockQuantity == null || StockQuantity == 0)
                && (Image == null || Image.ContentLength == 0);
        }
    }

    public class InventoryVariantRow
    {
        public long VariantId { get; set; }
        public string VariantName { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public string ImageUrl { get; set; }
    }

    public class InventoryProductRow
    {
        public long ProductId { get; set; }
        public long CategoryId { get; set; }
        public long? ParentCategoryId { get; set; }
        public string CategoryPath { get; set; }
        public string ProductName { get; set; }
        public string Brand { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public string Status { get; set; }
        public string ImageUrl { get; set; }
        public List<InventoryVariantRow> Variants { get; set; } = new List<InventoryVariantRow>();

        public bool HasVariants
        {
            get { return Variants != null && Variants.Count > 0; }
        }
    }

    public class ProductInventoryViewModel
    {
        public int LowStockThreshold { get; set; } = 5;
        public string InitialStockFilter { get; set; }
        public int TotalProducts { get; set; }
        public int InStockCount { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }

        public List<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
        public List<InventoryProductRow> Items { get; set; } = new List<InventoryProductRow>();
    }

    public class BrandSummaryItem
    {
        public string BrandName { get; set; }
        public int ProductCount { get; set; }
        public int ActiveProductCount { get; set; }
        public int TotalStock { get; set; }
    }

    public class ProductBrandIndexViewModel
    {
        public int TotalBrands { get; set; }
        public int BrandedProductCount { get; set; }
        public int UnbrandedProductCount { get; set; }
        public List<BrandSummaryItem> Items { get; set; } = new List<BrandSummaryItem>();
    }
}
