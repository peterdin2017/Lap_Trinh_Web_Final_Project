namespace Lap_Trinh_Web_Final_Project.Services
{
    public class StoreCartProductInfo
    {
        public decimal RatingAvg
        {
            get; set;
        }
        public int RatingCount
        {
            get; set;
        }

        public long ProductId
        {
            get; set;
        }

        public long? VariantId
        {
            get; set;
        }

        public string ProductName
        {
            get; set;
        }

        public string VariantName
        {
            get; set;
        }

        public string Brand
        {
            get; set;
        }

        public string ImageUrl
        {
            get; set;
        }

        public decimal Price
        {
            get; set;
        }
        public decimal OriginalPrice
        {
            get; set;
        }
        public int DiscountPercent
        {
            get; set;
        }
        public bool IsDiscountActive
        {
            get; set;
        }

        public int StockQuantity
        {
            get; set;
        }

        public bool HasVariants
        {
            get; set;
        }

        public bool IsActive
        {
            get; set;
        }
    }
}
