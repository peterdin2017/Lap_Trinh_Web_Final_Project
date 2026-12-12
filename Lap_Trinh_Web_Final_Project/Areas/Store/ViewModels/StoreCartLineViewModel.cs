namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels
{
    public class StoreCartLineViewModel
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

        public string ImageUrl
        {
            get; set;
        }

        public decimal UnitPrice
        {
            get; set;
        }
        public decimal OriginalUnitPrice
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

        public int Quantity
        {
            get; set;
        }

        public int AvailableStock
        {
            get; set;
        }

        public bool IsUnavailable
        {
            get; set;
        }

        public string UnavailableMessage
        {
            get; set;
        }

        public decimal LineTotal
        {
            get
            {
                return UnitPrice * Quantity;
            }
        }
    }
}
