using System;

namespace Lap_Trinh_Web_Final_Project.Models
{
    public partial class Product
    {
        public bool IsDiscountActive
        {
            get
            {
                DateTime now = DateTime.Now;
                if (DiscountPercent <= 0 || DiscountPercent > 90)
                    return false;
                if (DiscountStartDate.HasValue && DiscountStartDate.Value > now)
                    return false;
                if (DiscountEndDate.HasValue && DiscountEndDate.Value < now)
                    return false;
                return true;
            }
        }

        public decimal FinalPrice
        {
            get
            {
                if (IsDiscountActive)
                    return Math.Round(Price * (100 - DiscountPercent) / 100m, 0, MidpointRounding.AwayFromZero);
                return Price;
            }
        }

        public decimal GetFinalPrice(decimal basePrice)
        {
            if (IsDiscountActive)
                return Math.Round(basePrice * (100 - DiscountPercent) / 100m, 0, MidpointRounding.AwayFromZero);
            return basePrice;
        }
    }

    public partial class ProductVariant
    {
        public bool IsDiscountActive
        {
            get
            {
                if (Product == null)
                    return false;
                return Product.IsDiscountActive;
            }
        }

        public decimal FinalPrice
        {
            get
            {
                if (Product == null)
                    return Price;
                return Product.GetFinalPrice(Price);
            }
        }
    }
}
