using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Services;
using System;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class HomeController : Controller
    {
        private readonly StoreProductService productService;
        private readonly KMeansRecommendationService recommendationService;

        public HomeController()
        {
            productService = new StoreProductService();
            recommendationService = new KMeansRecommendationService();
        }

        public async Task<ActionResult> Index()
        {
            string visitorId =
                recommendationService.GetOrCreateVisitorId(HttpContext);

            long? userId = GetCurrentUserId();

            StoreHomeViewModel model = new StoreHomeViewModel();
            model.Categories = productService.LayDanhMucGoc();
            model.BestSellingProducts = productService.LaySanPhamBanChay(8);

            KMeansRecommendationResult recommendation =
                await recommendationService
                    .GetRecommendedProductsByClusterAsync(
                        userId,
                        visitorId,
                        8);

            model.RecommendedProducts = recommendation.Products;

            if (!string.IsNullOrWhiteSpace(recommendation.CategoryName))
            {
                ViewBag.RecommendedTitle =
                    "Gợi ý " + recommendation.CategoryName +
                    " dành riêng cho bạn";

                ViewBag.RecommendedSubtitle =
                    "Dựa trên sản phẩm bạn vừa xem";
            }
            else
            {
                ViewBag.RecommendedTitle =
                    "Sản phẩm nổi bật dành cho bạn";

                ViewBag.RecommendedSubtitle =
                    "Các sản phẩm đang được quan tâm";
            }

            return View(model);
        }

        public async Task<ActionResult> Details(long id)
        {
            if (id <= 0)
            {
                return HttpNotFound();
            }

            ProductDetailViewModel product =
                productService.LayChiTietSanPham(id);

            if (product == null)
            {
                return HttpNotFound();
            }

            product.AlsoViewedProducts =
                await recommendationService
                    .GetSimilarProductsInSameClusterAsync(id, 4);

            return View(product);
        }

        private long? GetCurrentUserId()
        {
            long userId;

            if (long.TryParse(
                Convert.ToString(Session["UserId"]),
                out userId) &&
                userId > 0)
            {
                return userId;
            }

            long accountId;

            if (long.TryParse(
                Convert.ToString(Session["AccountId"]),
                out accountId) &&
                accountId > 0)
            {
                long resolvedUserId =
                    NotificationService.GetUserIdByAccountId(accountId);

                if (resolvedUserId > 0)
                {
                    return resolvedUserId;
                }
            }

            return null;
        }
    }
}
