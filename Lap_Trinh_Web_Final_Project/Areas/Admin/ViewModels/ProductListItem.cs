namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    // Một dòng trong bảng danh sách sản phẩm
    public class ProductListItem
    {
        public long ProductId
        {
            get; set;
        }

        public string ProductName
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

        public decimal Price
        {
            get; set;
        }

        public int StockQuantity
        {
            get; set;
        }

        public string Status
        {
            get; set;
        }

        public string ImageUrl
        {
            get; set;
        }

        // Số biến thể, được tính từ entity ProductVariants
        public int VariantCount
        {
            get; set;
        }
    }
}