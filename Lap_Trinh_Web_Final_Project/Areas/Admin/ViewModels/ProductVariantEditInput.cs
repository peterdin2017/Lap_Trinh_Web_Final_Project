using System.Web;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class ProductVariantEditInput
    {
        public long? VariantId
        {
            get; set;
        }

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

        public string CurrentImageUrl
        {
            get; set;
        }

        public HttpPostedFileBase Image
        {
            get; set;
        }

        public bool IsDeleted
        {
            get; set;
        }

        // Chỉ đọc: biến thể đã nằm trong đơn hàng / giỏ hàng thì không được xóa
        public bool IsInUse
        {
            get; set;
        }
    }
}
