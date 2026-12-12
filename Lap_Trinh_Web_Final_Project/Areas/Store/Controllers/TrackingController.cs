using Lap_Trinh_Web_Final_Project.Services;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class TrackingController : Controller
    {
        private readonly ProductRecommendationService recommendationService;

        public TrackingController()
        {
            recommendationService = new ProductRecommendationService();
        }

        [HttpPost]
        public async Task<ActionResult> ProductClick()
        {
            ProductTrackingRequest request = null;
            string rawBody = string.Empty;

            using (StreamReader reader = new StreamReader(Request.InputStream, Encoding.UTF8))
            {
                rawBody = await reader.ReadToEndAsync();
            }

            try
            {
                request = JsonConvert.DeserializeObject<ProductTrackingRequest>(rawBody);
            }
            catch (JsonException)
            {
                return new HttpStatusCodeResult(400);
            }

            if (request == null || request.ProductId <= 0)
            {
                return new HttpStatusCodeResult(400);
            }

            string visitorId = recommendationService.GetOrCreateVisitorId(HttpContext);
            long? userId = GetCurrentUserId();
            long? categoryId = recommendationService.GetProductCategoryId(request.ProductId);

            if (!categoryId.HasValue)
            {
                return new HttpStatusCodeResult(404);
            }

            string sourcePage = NormalizeSourcePage(request.SourcePage);

            await recommendationService.LogProductClickAsync(
                userId,
                visitorId,
                request.ProductId,
                categoryId,
                sourcePage);

            return new HttpStatusCodeResult(204);
        }

        private long? GetCurrentUserId()
        {
            long userId;
            string value = Convert.ToString(Session["UserId"]);

            if (long.TryParse(value, out userId) && userId > 0)
            {
                return userId;
            }

            long accountId;
            value = Convert.ToString(Session["AccountId"]);

            if (long.TryParse(value, out accountId) && accountId > 0)
            {
                return NotificationService.GetUserIdByAccountId(accountId);
            }

            return null;
        }

        private string NormalizeSourcePage(string sourcePage)
        {
            if (string.IsNullOrWhiteSpace(sourcePage))
            {
                return "Unknown";
            }

            sourcePage = sourcePage.Trim();

            if (sourcePage.Length > 40)
            {
                sourcePage = sourcePage.Substring(0, 40);
            }

            return sourcePage;
        }
    }
}