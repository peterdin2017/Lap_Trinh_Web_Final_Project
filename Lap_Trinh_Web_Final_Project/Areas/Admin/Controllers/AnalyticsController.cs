using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class AnalyticsController : Controller
    {
        private readonly DiscountLinearMLService discountService;

        public AnalyticsController()
        {
            discountService = new DiscountLinearMLService();
        }

        [HttpGet]
        public async Task<ActionResult> Index()
        {
            ViewBag.PageTitle = "Phân tích & Báo cáo";
            ViewBag.PageSubtitle = "";
            ViewBag.ActiveMenu = "analytics";

            AnalyticsIndexViewModel model = new AnalyticsIndexViewModel();

            List<DiscountRecommendation> allRecommendations =
                await discountService.GetRecommendedDiscountProductsAsync(50);

            List<DiscountRecommendation> realRecommendations =
                new List<DiscountRecommendation>();

            if (allRecommendations != null)
            {
                for (int i = 0; i < allRecommendations.Count; i++)
                {
                    DiscountRecommendation item = allRecommendations[i];

                    if (item == null)
                    {
                        continue;
                    }

                    bool isDemoProduct = false;

                    if (!string.IsNullOrWhiteSpace(item.ProductName))
                    {
                        if (item.ProductName.StartsWith(
                            "[ML DEMO]",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            isDemoProduct = true;
                        }
                    }

                    if (isDemoProduct == false)
                    {
                        realRecommendations.Add(item);
                    }

                    if (realRecommendations.Count >= 10)
                    {
                        break;
                    }
                }
            }

            model.Recommendations = realRecommendations;

            // Đọc metadata sau khi lấy gợi ý, vì lần đầu có thể service tự huấn luyện.
            model.ModelMetadata = discountService.ReadMetadata();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RetrainModel()
        {
            try
            {
                DiscountModelMetadata metadata =
                    await discountService.TrainAndSaveModelAsync();

                return Json(new
                {
                    success = true,
                    message = "Đã làm mới dữ liệu gợi ý.",
                    rSquared = metadata.RSquared,
                    trainedAt = metadata.TrainedAt.ToString("dd/MM/yyyy HH:mm"),
                    trainingRows = metadata.TrainingRows
                });
            }
            catch (Exception)
            {
                Response.StatusCode = 500;

                return Json(new
                {
                    success = false,
                    message = "Không thể làm mới dữ liệu. Hãy kiểm tra cơ sở dữ liệu và thư mục App_Data."
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApplyDiscount(
            long productId,
            int discountPercent,
            int durationDays)
        {
            if (productId <= 0)
            {
                return JsonError("Sản phẩm không hợp lệ.");
            }

            if (discountPercent < 1 || discountPercent > 90)
            {
                return JsonError("Mức giảm phải từ 1% đến 90%.");
            }

            if (durationDays != 7 && durationDays != 14 && durationDays != 30)
            {
                return JsonError("Thời hạn giảm giá không hợp lệ.");
            }

            using (Lap_Trinh_Web_Final_Project_Entities db =
                   new Lap_Trinh_Web_Final_Project_Entities())
            {
                Product product = db.Products.FirstOrDefault(
                    x => x.ProductId == productId && x.Status == "active");

                if (product == null)
                {
                    return JsonError("Không tìm thấy sản phẩm đang kinh doanh.");
                }

                if (!string.IsNullOrWhiteSpace(product.ProductName))
                {
                    if (product.ProductName.StartsWith(
                        "[ML DEMO]",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return JsonError("Không áp dụng giảm giá cho sản phẩm mẫu.");
                    }
                }

                DateTime now = DateTime.Now;

                product.DiscountPercent = discountPercent;
                product.DiscountStartDate = now;
                product.DiscountEndDate = now.AddDays(durationDays);
                product.UpdatedAt = now;

                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    message = "Đã áp dụng giảm giá trong " + durationDays + " ngày."
                });
            }
        }

        private JsonResult JsonError(string message)
        {
            Response.StatusCode = 400;

            return Json(new
            {
                success = false,
                message = message
            });
        }
    }
}