using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class ProductDiscountsController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<ProductDiscountRowViewModel> suggestions = db.Products
                    .Where(p => p.Status == "active" &&
                                p.DiscountPercent == 0 &&
                                (p.SoldCount == 0 ||
                                 (p.StockQuantity >= 15 && p.SoldCount <= 5)))
                    .OrderByDescending(p => p.SoldCount == 0)
                    .ThenByDescending(p => p.StockQuantity)
                    .Take(8)
                    .Select(p => new ProductDiscountRowViewModel
                    {
                        ProductId = p.ProductId,
                        ProductName = p.ProductName,
                        ImageUrl = p.ImageUrl,
                        Price = p.Price,
                        StockQuantity = p.StockQuantity,
                        SoldCount = p.SoldCount
                    })
                    .ToList();
                for (int i = 0; i < suggestions.Count; i++)
                {
                    if (suggestions[i].SoldCount == 0)
                        suggestions[i].SuggestionReason = "Cần kích cầu";
                    else
                        suggestions[i].SuggestionReason = "Tồn kho cao · Bán chậm";
                }

                List<ProductDiscountRowViewModel> discounted = db.Products
                    .Where(p => p.DiscountPercent > 0)
                    .OrderBy(p => p.ProductName)
                    .Select(p => new ProductDiscountRowViewModel
                    {
                        ProductId = p.ProductId,
                        ProductName = p.ProductName,
                        ImageUrl = p.ImageUrl,
                        Price = p.Price,
                        DiscountPercent = p.DiscountPercent,
                        DiscountStartDate = p.DiscountStartDate,
                        DiscountEndDate = p.DiscountEndDate,
                        StockQuantity = p.StockQuantity,
                        SoldCount = p.SoldCount
                    })
                    .ToList();

                List<ProductDiscountRowViewModel> selectable = db.Products
                    .Where(p => p.Status == "active")
                    .OrderBy(p => p.ProductName)
                    .Select(p => new ProductDiscountRowViewModel
                    {
                        ProductId = p.ProductId,
                        ProductName = p.ProductName,
                        DiscountPercent = p.DiscountPercent
                    })
                    .ToList();

                ViewBag.PageTitle = "Giảm giá sản phẩm";
                ViewBag.PageSubtitle = "Thiết lập ưu đãi và kích cầu hàng tồn kho";
                ViewBag.ActiveMenu = "product-discounts";
                return View(new ProductDiscountPageViewModel
                {
                    Suggestions = suggestions,
                    DiscountedProducts = discounted,
                    SelectableProducts = selectable
                });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ApplyQuick(ProductDiscountRequest model)
        {
            if (model == null || model.ProductId <= 0)
                return JsonError("Sản phẩm không hợp lệ.");

            string error = ValidateDiscount(model.DiscountPercent, model.DiscountStartDate, model.DiscountEndDate);
            if (error != null)
                return JsonError(error);

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Product product = db.Products.FirstOrDefault(p =>
                    p.ProductId == model.ProductId && p.Status == "active");
                if (product == null)
                    return JsonError("Không tìm thấy sản phẩm đang kinh doanh.");
                Apply(product, model);
                db.SaveChanges();
            }

            return Json(new { success = true, message = "Đã áp dụng giảm giá cho sản phẩm." });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ApplyBulk(ProductDiscountRequest model)
        {
            if (model == null)
                return JsonError("Dữ liệu giảm giá không hợp lệ.");
            string error = ValidateDiscount(model.DiscountPercent, model.DiscountStartDate, model.DiscountEndDate);
            if (error != null)
                return JsonError(error);

            List<long> ids = ParseIds(model.ProductIds);
            if (ids.Count == 0)
                return JsonError("Hãy chọn ít nhất một sản phẩm.");

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Product> products = db.Products
                    .Where(p => ids.Contains(p.ProductId) && p.Status == "active")
                    .ToList();
                if (products.Count == 0)
                    return JsonError("Không có sản phẩm hợp lệ để cập nhật.");
                for (int i = 0; i < products.Count; i++)
                    Apply(products[i], model);
                db.SaveChanges();
                return Json(new { success = true, message = "Đã áp dụng giảm giá cho " + products.Count + " sản phẩm." });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Remove(long id)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Product product = db.Products.FirstOrDefault(p => p.ProductId == id);
                if (product == null)
                    return JsonError("Không tìm thấy sản phẩm.");
                product.DiscountPercent = 0;
                product.DiscountStartDate = null;
                product.DiscountEndDate = null;
                product.UpdatedAt = DateTime.Now;
                db.SaveChanges();
            }
            return Json(new { success = true, message = "Đã gỡ giảm giá." });
        }

        private static void Apply(Product product, ProductDiscountRequest model)
        {
            product.DiscountPercent = model.DiscountPercent;
            product.DiscountStartDate = model.DiscountStartDate;
            product.DiscountEndDate = model.DiscountEndDate;
            product.UpdatedAt = DateTime.Now;
        }

        private static string ValidateDiscount(int percent, DateTime? start, DateTime? end)
        {
            if (percent < 1 || percent > 90)
                return "Mức giảm phải từ 1% đến 90%.";
            if (start.HasValue && end.HasValue && end.Value < start.Value)
                return "Ngày kết thúc phải sau ngày bắt đầu.";
            return null;
        }

        private static List<long> ParseIds(string value)
        {
            List<long> result = new List<long>();
            if (string.IsNullOrWhiteSpace(value))
                return result;
            string[] rows = value.Split(',');
            for (int i = 0; i < rows.Length; i++)
            {
                long id;
                if (long.TryParse(rows[i], out id) && id > 0 && !result.Contains(id))
                    result.Add(id);
            }
            return result;
        }

        private JsonResult JsonError(string message)
        {
            Response.StatusCode = 400;
            return Json(new { success = false, message = message });
        }
    }
}
