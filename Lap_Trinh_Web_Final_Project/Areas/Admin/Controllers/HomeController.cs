using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class HomeController : Controller
    {
        private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

        public ActionResult Index()
        {
            ViewBag.AdminEmail = Session["AdminEmail"];
            ViewBag.PageTitle = "Tổng quan hệ thống";
            ViewBag.PageSubtitle = "Quản lý Website Bán hàng Online";
            ViewBag.ActiveMenu = "dashboard";

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                DateTime now = DateTime.Now;
                DateTime today = now.Date;
                DateTime monthStart = new DateTime(now.Year, now.Month, 1);
                DateTime nextMonth = monthStart.AddMonths(1);
                DateTime previousMonth = monthStart.AddMonths(-1);
                DateTime weekStart = today.AddDays(-6);
                DateTime tomorrow = today.AddDays(1);

                int customers = db.Users.Count(x => x.Account.Role == "user");
                int newCustomersThisWeek = db.Users.Count(x =>
                    x.Account.Role == "user" && x.CreatedAt >= weekStart && x.CreatedAt < tomorrow);
                int activeProducts = db.Products.Count(x => x.Status == "active");
                int lowStockProducts = db.Products.Count(x => x.Status == "active" && x.StockQuantity < 5);
                int inactiveProducts = db.Products.Count(x => x.Status != "active");
                int monthlyOrders = db.Orders.Count(x => x.CreatedAt >= monthStart && x.CreatedAt < nextMonth);
                int pendingOrders = db.Orders.Count(x => x.OrderStatus == "Pending");

                decimal monthlyRevenue = db.Orders
                    .Where(x => x.CreatedAt >= monthStart && x.CreatedAt < nextMonth && x.OrderStatus == "Completed")
                    .Select(x => (decimal?)x.TotalAmount).Sum() ?? 0m;
                decimal previousRevenue = db.Orders
                    .Where(x => x.CreatedAt >= previousMonth && x.CreatedAt < monthStart && x.OrderStatus == "Completed")
                    .Select(x => (decimal?)x.TotalAmount).Sum() ?? 0m;
                string revenueNote = previousRevenue > 0
                    ? ((monthlyRevenue - previousRevenue) / previousRevenue).ToString("+0.0%;-0.0%;0.0%", ViCulture) + " so với tháng trước"
                    : "Đơn hoàn thành trong tháng";

                int openSupportRequests = db.ChatConversations.Count(x => x.UnreadAdminCount > 0);
                int totalOrders = db.Orders.Count();

                var statusGroups = db.Orders.AsNoTracking()
                    .GroupBy(x => x.OrderStatus)
                    .Select(group => new { Status = group.Key, Count = group.Count() })
                    .ToList()
                    .ToDictionary(x => x.Status ?? string.Empty, x => x.Count, StringComparer.OrdinalIgnoreCase);

                int ReadStatusCount(string status)
                {
                    int count;
                    return statusGroups.TryGetValue(status, out count) ? count : 0;
                }

                var model = new AdminDashboardViewModel
                {
                    Kpis = new List<DashboardKpiViewModel>
                    {
                        new DashboardKpiViewModel { Label = "Khách hàng", Value = customers.ToString("N0", ViCulture), Note = "+" + newCustomersThisWeek.ToString("N0", ViCulture) + " trong 7 ngày", Icon = "bi-people", ColorClass = "c-blue" },
                        new DashboardKpiViewModel { Label = "Sản phẩm", Value = activeProducts.ToString("N0", ViCulture), Note = "Đang kinh doanh", Icon = "bi-phone", ColorClass = "c-purple" },
                        new DashboardKpiViewModel { Label = "Sắp hết hàng", Value = lowStockProducts.ToString("N0", ViCulture), Note = "Tồn kho dưới 5", Icon = "bi-box-seam", ColorClass = "c-orange" },
                        new DashboardKpiViewModel { Label = "Ngừng kinh doanh", Value = inactiveProducts.ToString("N0", ViCulture), Note = "Đã ẩn khỏi cửa hàng", Icon = "bi-slash-circle", ColorClass = "c-red" },
                        new DashboardKpiViewModel { Label = "Đơn hàng", Value = monthlyOrders.ToString("N0", ViCulture), Note = "Trong tháng này", Icon = "bi-receipt", ColorClass = "c-indigo" },
                        new DashboardKpiViewModel { Label = "Đơn chờ xác nhận", Value = pendingOrders.ToString("N0", ViCulture), Note = "Cần xử lý", Icon = "bi-hourglass-split", ColorClass = "c-amber" },
                        new DashboardKpiViewModel { Label = "Doanh thu tháng", Value = FormatRevenue(monthlyRevenue), Note = revenueNote, Icon = "bi-cash-coin", ColorClass = "c-green" },
                        new DashboardKpiViewModel { Label = "Yêu cầu hỗ trợ", Value = openSupportRequests.ToString("N0", ViCulture), Note = "Hội thoại chưa đọc", Icon = "bi-headset", ColorClass = "c-teal" }
                    },
                    OrderStatuses = new List<DashboardStatusViewModel>
                    {
                        new DashboardStatusViewModel { Label = "Hoàn thành", Count = ReadStatusCount("Completed"), Color = "#12B76A" },
                        new DashboardStatusViewModel { Label = "Đang giao", Count = ReadStatusCount("Shipping"), Color = "#1A94FF" },
                        new DashboardStatusViewModel { Label = "Chờ xử lý", Count = ReadStatusCount("Pending") + ReadStatusCount("Confirmed"), Color = "#F79009" },
                        new DashboardStatusViewModel { Label = "Đã hủy", Count = ReadStatusCount("Cancelled"), Color = "#F04438" }
                    }
                };

                var trendStart = today.AddDays(-29);
                var recentOrderRows = ReadChartOrders(db, trendStart, tomorrow);
                model.Trend7Days = BuildTrend(recentOrderRows, today, 7);
                model.Trend30Days = BuildTrend(recentOrderRows, today, 30);

                var pending = db.Orders.AsNoTracking()
                    .Where(x => x.OrderStatus == "Pending")
                    .Include(x => x.Account.Users)
                    .Include(x => x.OrderDetails)
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.OrderId)
                    .Take(5)
                    .ToList();

                model.PendingOrders = pending.Select(order =>
                {
                    var customer = order.Account.Users.FirstOrDefault();
                    return new DashboardOrderViewModel
                    {
                        OrderId = order.OrderId,
                        OrderCode = order.OrderCode,
                        CreatedAt = order.CreatedAt,
                        ItemCount = order.OrderDetails.Sum(line => line.Quantity),
                        CustomerName = customer == null ? order.ShippingName : customer.FullName,
                        CustomerPhone = string.IsNullOrWhiteSpace(order.ShippingPhone)
                            ? (customer == null ? string.Empty : customer.Phone)
                            : order.ShippingPhone,
                        TotalAmount = order.TotalAmount,
                        StatusText = "Chờ xác nhận",
                        StatusClass = "c-orange"
                    };
                }).ToList();

                ViewBag.TotalOrders = totalOrders;
                return View(model);
            }
        }

        [HttpGet]
        public ActionResult GetRevenueChartData(int days = 7)
        {
            if (days != 7 && days != 30) days = 7;

            DateTime today = DateTime.Today;
            DateTime start = today.AddDays(-(days - 1));
            DateTime tomorrow = today.AddDays(1);

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var rows = ReadChartOrders(db, start, tomorrow);
                var chart = BuildTrend(rows, today, days);
                return Json(new
                {
                    success = true,
                    labels = chart.Labels,
                    dates = chart.Dates,
                    orderCount = chart.Orders,
                    revenueMillions = chart.RevenueMillions,
                    revenueVnd = chart.RevenueVnd,
                    totalOrderCount = chart.TotalOrderCount,
                    totalRevenueVnd = chart.TotalRevenueVnd
                }, JsonRequestBehavior.AllowGet);
            }
        }

        private static IList<DashboardOrderProjection> ReadChartOrders(
            Lap_Trinh_Web_Final_Project_Entities db,
            DateTime start,
            DateTime endExclusive)
        {
            return db.Orders.AsNoTracking()
                .Where(x => x.CreatedAt >= start && x.CreatedAt < endExclusive)
                .Select(x => new DashboardOrderProjection
                {
                    CreatedAt = x.CreatedAt,
                    OrderStatus = x.OrderStatus,
                    PaymentStatus = x.PaymentStatus,
                    TotalAmount = x.TotalAmount
                }).ToList();
        }

        private static string FormatRevenue(decimal amount)
        {
            if (amount >= 1000000000m)
                return (amount / 1000000000m).ToString("0.##", ViCulture) + " tỷ";
            if (amount >= 1000000m)
                return (amount / 1000000m).ToString("0.##", ViCulture) + " triệu";
            return amount.ToString("N0", ViCulture) + " ₫";
        }

        private static DashboardTrendViewModel BuildTrend(
            IList<DashboardOrderProjection> rows,
            DateTime today,
            int days)
        {
            var result = new DashboardTrendViewModel
            {
                Labels = new List<string>(),
                Dates = new List<string>(),
                Orders = new List<int>(),
                RevenueMillions = new List<decimal>(),
                RevenueVnd = new List<decimal>()
            };

            for (int offset = days - 1; offset >= 0; offset--)
            {
                DateTime day = today.AddDays(-offset);
                var dayRows = rows.Where(x => x.CreatedAt.Date == day).ToList();
                var validOrders = dayRows.Where(x =>
                    !string.Equals(x.OrderStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();
                decimal revenueVnd = dayRows.Where(x =>
                    string.Equals(x.OrderStatus, "Completed", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(x.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
                    .Sum(x => x.TotalAmount);
                result.Labels.Add(day.ToString("dd/MM", ViCulture));
                result.Dates.Add(day.ToString("dd/MM/yyyy", ViCulture));
                result.Orders.Add(validOrders.Count);
                result.RevenueVnd.Add(revenueVnd);
                result.RevenueMillions.Add(Math.Round(revenueVnd / 1000000m, 2));
            }
            result.TotalOrderCount = result.Orders.Sum();
            result.TotalRevenueVnd = result.RevenueVnd.Sum();
            return result;
        }

        private class DashboardOrderProjection
        {
            public DateTime CreatedAt
            {
                get; set;
            }
            public string OrderStatus
            {
                get; set;
            }
            public string PaymentStatus
            {
                get; set;
            }
            public decimal TotalAmount
            {
                get; set;
            }
        }
    }
}
