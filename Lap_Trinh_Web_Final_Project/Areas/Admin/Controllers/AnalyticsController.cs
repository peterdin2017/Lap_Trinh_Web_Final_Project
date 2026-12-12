using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class AnalyticsController : Controller
    {
        private readonly ProductRecommendationService recommendationService;

        public AnalyticsController()
        {
            recommendationService = new ProductRecommendationService();
        }

        [HttpGet]
        public async Task<ActionResult> Index(int days = 30)
        {
            days = NormalizePeriod(days);
            ProductClickAnalyticsViewModel clickData =
                await recommendationService.GetAnalyticsAsync(30);
            AnalyticsIndexViewModel model = BuildAnalyticsModel(days, clickData);

            ViewBag.PageTitle = "Phân tích & Báo cáo";
            ViewBag.PageSubtitle = "Doanh thu, đơn hàng, sản phẩm và hành vi khách hàng";
            ViewBag.ActiveMenu = "analytics";
            return View(model);
        }

        [HttpGet]
        public async Task<ActionResult> ExportReport(int days = 30)
        {
            days = NormalizePeriod(days);
            ProductClickAnalyticsViewModel clickData =
                await recommendationService.GetAnalyticsAsync(100);
            AnalyticsIndexViewModel model = BuildAnalyticsModel(days, clickData);
            StringBuilder csv = new StringBuilder();

            csv.AppendLine("BÁO CÁO KINH DOANH");
            csv.AppendLine("Từ ngày," + model.PeriodStart.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            csv.AppendLine("Đến ngày," + model.PeriodEnd.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            csv.AppendLine("Doanh thu đơn hoàn thành," + model.Revenue.ToString(CultureInfo.InvariantCulture));
            csv.AppendLine("Số đơn," + model.TotalOrders.ToString(CultureInfo.InvariantCulture));
            csv.AppendLine("Đơn hoàn thành," + model.CompletedOrders.ToString(CultureInfo.InvariantCulture));
            csv.AppendLine("Đơn hủy," + model.CancelledOrders.ToString(CultureInfo.InvariantCulture));
            csv.AppendLine("Giá trị trung bình đơn hoàn thành," + model.AverageOrderValue.ToString(CultureInfo.InvariantCulture));
            csv.AppendLine("Sản phẩm đã bán," + model.UnitsSold.ToString(CultureInfo.InvariantCulture));
            csv.AppendLine("Tỷ lệ hủy (%)," + model.CancellationRatePercent.ToString("0.##", CultureInfo.InvariantCulture));
            if (model.HasPreviousRevenue)
            {
                csv.AppendLine("Tăng trưởng doanh thu cùng kỳ (%)," + model.RevenueChangePercent.ToString("0.##", CultureInfo.InvariantCulture));
            }
            else
            {
                csv.AppendLine("Tăng trưởng doanh thu cùng kỳ (%),Chưa có dữ liệu kỳ trước");
            }
            csv.AppendLine();

            csv.AppendLine("DOANH THU THEO NGÀY");
            csv.AppendLine("Ngày,Doanh thu,Đơn hoàn thành");
            for (int i = 0; i < model.DailySales.Count; i++)
            {
                DailySalesRowViewModel row = model.DailySales[i];
                csv.Append(row.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.Revenue.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.OrderCount.ToString(CultureInfo.InvariantCulture)).AppendLine();
            }
            csv.AppendLine();

            csv.AppendLine("SẢN PHẨM BÁN CHẠY");
            csv.AppendLine("Mã sản phẩm,Tên sản phẩm,Số lượng,Doanh thu");
            for (int i = 0; i < model.TopSellingProducts.Count; i++)
            {
                ProductSalesRowViewModel row = model.TopSellingProducts[i];
                csv.Append(row.ProductId).Append(',')
                    .Append(CsvValue(row.ProductName)).Append(',')
                    .Append(row.QuantitySold.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.Revenue.ToString(CultureInfo.InvariantCulture)).AppendLine();
            }
            csv.AppendLine();

            csv.AppendLine("DOANH THU THEO DANH MỤC");
            csv.AppendLine("Danh mục,Số lượng bán,Doanh thu");
            for (int i = 0; i < model.CategorySales.Count; i++)
            {
                CategorySalesRowViewModel row = model.CategorySales[i];
                csv.Append(CsvValue(row.CategoryName)).Append(',')
                    .Append(row.QuantitySold.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.Revenue.ToString(CultureInfo.InvariantCulture)).AppendLine();
            }
            csv.AppendLine();

            csv.AppendLine("TỒN KHO CẦN KIỂM TRA");
            csv.AppendLine("Mã sản phẩm,Tên sản phẩm,Tồn kho");
            for (int i = 0; i < model.LowStockProducts.Count; i++)
            {
                LowStockRowViewModel row = model.LowStockProducts[i];
                csv.Append(row.ProductId).Append(',')
                    .Append(CsvValue(row.ProductName)).Append(',')
                    .Append(row.StockQuantity.ToString(CultureInfo.InvariantCulture)).AppendLine();
            }
            csv.AppendLine();

            csv.AppendLine("SẢN PHẨM ĐƯỢC QUAN TÂM (MONGODB)");
            csv.AppendLine("Mã sản phẩm,Tên sản phẩm,Lượt xem,Đơn giá,Tồn kho");
            for (int i = 0; i < model.TopProducts.Count; i++)
            {
                ProductClickTopRowViewModel row = model.TopProducts[i];
                csv.Append(row.ProductId).Append(',')
                    .Append(CsvValue(row.ProductName)).Append(',')
                    .Append(row.ClickCount.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.Price.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(row.StockQuantity.ToString(CultureInfo.InvariantCulture)).AppendLine();
            }

            byte[] bom = Encoding.UTF8.GetPreamble();
            byte[] body = Encoding.UTF8.GetBytes(csv.ToString());
            byte[] fileBytes = new byte[bom.Length + body.Length];
            Buffer.BlockCopy(bom, 0, fileBytes, 0, bom.Length);
            Buffer.BlockCopy(body, 0, fileBytes, bom.Length, body.Length);
            return File(fileBytes, "text/csv", "bao-cao-kinh-doanh.csv");
        }

        private static int NormalizePeriod(int days)
        {
            if (days != 7 && days != 30 && days != 90)
            {
                days = 30;
            }
            return days;
        }

        private static AnalyticsIndexViewModel BuildAnalyticsModel(
            int days,
            ProductClickAnalyticsViewModel clickData)
        {
            DateTime today = DateTime.Today;
            DateTime endExclusive = today.AddDays(1);
            DateTime start = today.AddDays(1 - days);
            DateTime previousStart = start.AddDays(-days);

            AnalyticsIndexViewModel model = new AnalyticsIndexViewModel();
            model.PeriodDays = days;
            model.PeriodStart = start;
            model.PeriodEnd = today;
            model.ClicksToday = clickData.ClicksToday;
            model.ClicksLastSevenDays = clickData.ClicksLastSevenDays;
            model.TrackedVisitors = clickData.TrackedVisitors;
            model.MongoAvailable = clickData.MongoAvailable;
            model.UpdatedAt = clickData.UpdatedAt;
            model.TopProducts = clickData.TopProducts;

            for (int i = 0; i < days; i++)
            {
                DailySalesRowViewModel daily = new DailySalesRowViewModel();
                daily.Date = start.AddDays(i);
                model.DailySales.Add(daily);
            }

            using (Lap_Trinh_Web_Final_Project_Entities db =
                   new Lap_Trinh_Web_Final_Project_Entities())
            {
                var orders = db.Orders.AsNoTracking()
                    .Where(x => x.CreatedAt >= start && x.CreatedAt < endExclusive)
                    .Select(x => new
                    {
                        x.CreatedAt,
                        x.OrderStatus,
                        x.TotalAmount
                    })
                    .ToList();

                decimal revenue = 0m;
                int completedCount = 0;
                int cancelledCount = 0;

                for (int i = 0; i < orders.Count; i++)
                {
                    if (orders[i].OrderStatus == "Completed")
                    {
                        revenue += orders[i].TotalAmount;
                        completedCount++;
                        int dayIndex = (orders[i].CreatedAt.Date - start.Date).Days;
                        if (dayIndex >= 0 && dayIndex < model.DailySales.Count)
                        {
                            model.DailySales[dayIndex].Revenue += orders[i].TotalAmount;
                            model.DailySales[dayIndex].OrderCount++;
                        }
                    }
                    else if (orders[i].OrderStatus == "Cancelled")
                    {
                        cancelledCount++;
                    }
                }

                decimal previousRevenue = db.Orders.AsNoTracking()
                    .Where(x => x.CreatedAt >= previousStart &&
                                x.CreatedAt < start &&
                                x.OrderStatus == "Completed")
                    .Select(x => (decimal?)x.TotalAmount)
                    .Sum() ?? 0m;

                model.Revenue = revenue;
                model.PreviousRevenue = previousRevenue;
                model.HasPreviousRevenue = previousRevenue > 0m;
                model.TotalOrders = orders.Count;
                model.CompletedOrders = completedCount;
                model.CancelledOrders = cancelledCount;
                model.AverageOrderValue = completedCount > 0
                    ? decimal.Round(revenue / completedCount, 0, MidpointRounding.AwayFromZero)
                    : 0m;
                model.CancellationRatePercent = orders.Count > 0
                    ? decimal.Round(cancelledCount * 100m / orders.Count, 1)
                    : 0m;
                if (previousRevenue > 0m)
                {
                    model.RevenueChangePercent = decimal.Round(
                        (revenue - previousRevenue) * 100m / previousRevenue,
                        1);
                }

                var details = db.OrderDetails.AsNoTracking()
                    .Where(x => x.Order.CreatedAt >= start &&
                                x.Order.CreatedAt < endExclusive &&
                                x.Order.OrderStatus == "Completed")
                    .Select(x => new
                    {
                        x.ProductId,
                        x.ProductNameSnapshot,
                        CategoryName = x.Product.Category.CategoryName,
                        x.Quantity,
                        x.LineTotal
                    })
                    .ToList();

                Dictionary<long, ProductSalesRowViewModel> productTotals =
                    new Dictionary<long, ProductSalesRowViewModel>();
                Dictionary<string, CategorySalesRowViewModel> categoryTotals =
                    new Dictionary<string, CategorySalesRowViewModel>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < details.Count; i++)
                {
                    model.UnitsSold += details[i].Quantity;
                    ProductSalesRowViewModel productRow;
                    if (!productTotals.TryGetValue(details[i].ProductId, out productRow))
                    {
                        productRow = new ProductSalesRowViewModel();
                        productRow.ProductId = details[i].ProductId;
                        productRow.ProductName = details[i].ProductNameSnapshot;
                        productTotals.Add(productRow.ProductId, productRow);
                    }
                    productRow.QuantitySold += details[i].Quantity;
                    productRow.Revenue += details[i].LineTotal;

                    string categoryName = details[i].CategoryName ?? "Chưa phân loại";
                    CategorySalesRowViewModel categoryRow;
                    if (!categoryTotals.TryGetValue(categoryName, out categoryRow))
                    {
                        categoryRow = new CategorySalesRowViewModel();
                        categoryRow.CategoryName = categoryName;
                        categoryTotals.Add(categoryName, categoryRow);
                    }
                    categoryRow.QuantitySold += details[i].Quantity;
                    categoryRow.Revenue += details[i].LineTotal;
                }

                model.TopSellingProducts = productTotals.Values
                    .OrderByDescending(x => x.QuantitySold)
                    .ThenByDescending(x => x.Revenue)
                    .Take(10)
                    .ToList();
                model.CategorySales = categoryTotals.Values
                    .OrderByDescending(x => x.Revenue)
                    .ToList();

                var products = db.Products.AsNoTracking()
                    .Where(x => x.Status == "active")
                    .Select(x => new
                    {
                        x.ProductId,
                        x.ProductName,
                        x.ImageUrl,
                        x.StockQuantity,
                        VariantStock = x.ProductVariants
                            .Select(v => (int?)v.StockQuantity)
                            .Sum()
                    })
                    .ToList();

                List<LowStockRowViewModel> lowStock = new List<LowStockRowViewModel>();
                for (int i = 0; i < products.Count; i++)
                {
                    int stock = products[i].VariantStock.HasValue
                        ? products[i].VariantStock.Value
                        : products[i].StockQuantity;
                    if (stock <= 5)
                    {
                        LowStockRowViewModel stockRow = new LowStockRowViewModel();
                        stockRow.ProductId = products[i].ProductId;
                        stockRow.ProductName = products[i].ProductName;
                        stockRow.ImageUrl = products[i].ImageUrl;
                        stockRow.StockQuantity = stock;
                        lowStock.Add(stockRow);
                    }
                }
                model.LowStockProducts = lowStock
                    .OrderBy(x => x.StockQuantity)
                    .ThenBy(x => x.ProductName)
                    .Take(12)
                    .ToList();
            }

            return model;
        }

        private static string CsvValue(string value)
        {
            string safe = (value ?? string.Empty).Replace("\"", "\"\"");
            return "\"" + safe + "\"";
        }
    }
}
