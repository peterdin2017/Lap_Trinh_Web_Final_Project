using System;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class AdminDashboardViewModel
    {
        public IList<DashboardKpiViewModel> Kpis
        {
            get; set;
        }
        public IList<DashboardOrderViewModel> PendingOrders
        {
            get; set;
        }
        public DashboardTrendViewModel Trend7Days
        {
            get; set;
        }
        public DashboardTrendViewModel Trend30Days
        {
            get; set;
        }
        public IList<DashboardStatusViewModel> OrderStatuses
        {
            get; set;
        }

        public AdminDashboardViewModel()
        {
            Kpis = new List<DashboardKpiViewModel>();
            PendingOrders = new List<DashboardOrderViewModel>();
            OrderStatuses = new List<DashboardStatusViewModel>();
        }
    }

    public class DashboardKpiViewModel
    {
        public string Label
        {
            get; set;
        }
        public string Value
        {
            get; set;
        }
        public string Note
        {
            get; set;
        }
        public string Icon
        {
            get; set;
        }
        public string ColorClass
        {
            get; set;
        }
    }

    public class DashboardOrderViewModel
    {
        public long OrderId
        {
            get; set;
        }
        public string OrderCode
        {
            get; set;
        }
        public DateTime CreatedAt
        {
            get; set;
        }
        public int ItemCount
        {
            get; set;
        }
        public string CustomerName
        {
            get; set;
        }
        public string CustomerPhone
        {
            get; set;
        }
        public decimal TotalAmount
        {
            get; set;
        }
        public string StatusText
        {
            get; set;
        }
        public string StatusClass
        {
            get; set;
        }
    }

    public class DashboardTrendViewModel
    {
        public IList<string> Labels
        {
            get; set;
        }
        public IList<string> Dates
        {
            get; set;
        }
        public IList<int> Orders
        {
            get; set;
        }
        public IList<decimal> RevenueMillions
        {
            get; set;
        }
        public IList<decimal> RevenueVnd
        {
            get; set;
        }
        public int TotalOrderCount
        {
            get; set;
        }
        public decimal TotalRevenueVnd
        {
            get; set;
        }
    }

    public class DashboardStatusViewModel
    {
        public string Label
        {
            get; set;
        }
        public string Color
        {
            get; set;
        }
        public int Count
        {
            get; set;
        }
    }
}
