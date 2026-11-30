using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class ProductEditViewModel
    {
        public long ProductId
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
        [StringLength(200, ErrorMessage = "Tên sản phẩm tối đa 200 ký tự")]
        public string ProductName
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        public long CategoryId
        {
            get; set;
        }

        [StringLength(100, ErrorMessage = "Thương hiệu tối đa 100 ký tự")]
        public string Brand
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng chọn trạng thái")]
        [RegularExpression(
            "^(draft|active|hidden)$",
            ErrorMessage = "Trạng thái không hợp lệ")]
        public string Status
        {
            get; set;
        }

        [Range(0, int.MaxValue, ErrorMessage = "Khối lượng phải từ 0 gram trở lên")]
        public int? WeightGram
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập giá bán")]
        [Range(
            typeof(decimal),
            "0",
            "999999999999",
            ErrorMessage = "Giá bán phải từ 0 trở lên")]
        public decimal? Price
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập tồn kho")]
        [Range(0, int.MaxValue, ErrorMessage = "Tồn kho phải từ 0 trở lên")]
        public int? StockQuantity
        {
            get; set;
        }

        public string Description
        {
            get; set;
        }

        public string CurrentImageUrl
        {
            get; set;
        }

        public HttpPostedFileBase MainImage
        {
            get; set;
        }

        public IEnumerable<SelectListItem> Categories
        {
            get; set;
        }
            = new List<SelectListItem>();

        public List<string> Brands
        {
            get; set;
        }
            = new List<string>();

        public List<ProductVariantEditInput> Variants
        {
            get; set;
        }
            = new List<ProductVariantEditInput>();
    }
}