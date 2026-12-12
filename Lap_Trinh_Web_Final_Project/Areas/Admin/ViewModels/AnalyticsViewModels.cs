using System;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class AnalyticsIndexViewModel
    {
        public int PeriodDays
        {
            get; set;
        }
        public DateTime PeriodStart
        {
            get; set;
        }
        public DateTime PeriodEnd
        {
            get; set;
        }
        public decimal Revenue
        {
            get; set;
        }
        public decimal PreviousRevenue
        {
            get; set;
        }
        public bool HasPreviousRevenue
        {
            get; set;
        }
        public decimal RevenueChangePercent
        {
            get; set;
        }
        public int TotalOrders
        {
            get; set;
        }
        public int CompletedOrders
        {
            get; set;
        }
        public int CancelledOrders
        {
            get; set;
        }
        public decimal AverageOrderValue
        {
            get; set;
        }
        public int UnitsSold
        {
            get; set;
        }
        public decimal CancellationRatePercent
        {
            get; set;
        }
        public List<DailySalesRowViewModel> DailySales { get; set; } = new List<DailySalesRowViewModel>();
        public List<ProductSalesRowViewModel> TopSellingProducts { get; set; } = new List<ProductSalesRowViewModel>();
        public List<CategorySalesRowViewModel> CategorySales { get; set; } = new List<CategorySalesRowViewModel>();
        public List<LowStockRowViewModel> LowStockProducts { get; set; } = new List<LowStockRowViewModel>();
        public int ClicksToday
        {
            get; set;
        }
        public int ClicksLastSevenDays
        {
            get; set;
        }
        public int TrackedVisitors
        {
            get; set;
        }
        public bool MongoAvailable
        {
            get; set;
        }
        public DateTime UpdatedAt
        {
            get; set;
        }
        public List<ProductClickTopRowViewModel> TopProducts
        {
            get; set;
        }
            = new List<ProductClickTopRowViewModel>();
    }

    public class DailySalesRowViewModel
    {
        public DateTime Date
        {
            get; set;
        }
        public decimal Revenue
        {
            get; set;
        }
        public int OrderCount
        {
            get; set;
        }
    }

    public class ProductSalesRowViewModel
    {
        public long ProductId
        {
            get; set;
        }
        public string ProductName
        {
            get; set;
        }
        public int QuantitySold
        {
            get; set;
        }
        public decimal Revenue
        {
            get; set;
        }
    }

    public class CategorySalesRowViewModel
    {
        public string CategoryName
        {
            get; set;
        }
        public int QuantitySold
        {
            get; set;
        }
        public decimal Revenue
        {
            get; set;
        }
    }

    public class LowStockRowViewModel
    {
        public long ProductId
        {
            get; set;
        }
        public string ProductName
        {
            get; set;
        }
        public string ImageUrl
        {
            get; set;
        }
        public int StockQuantity
        {
            get; set;
        }
    }

    public class ProductClickAnalyticsViewModel : AnalyticsIndexViewModel
    {
    }

    public class ProductClickTopRowViewModel
    {
        public long ProductId
        {
            get; set;
        }
        public string ProductName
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
        public int StockQuantity
        {
            get; set;
        }
        public int ClickCount
        {
            get; set;
        }
    }
}
