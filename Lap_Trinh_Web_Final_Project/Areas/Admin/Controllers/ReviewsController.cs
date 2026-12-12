using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class ReviewsController : Controller
    {
        private readonly Lap_Trinh_Web_Final_Project_Entities db =
            new Lap_Trinh_Web_Final_Project_Entities();

        [HttpGet]
        public ActionResult Index(string status = "all")
        {
            if (status == null)
            {
                status = "all";
            }
            else
            {
                status = status.Trim();
            }

            string normalizedStatus = status.ToLowerInvariant();
            if (normalizedStatus != "approved" && normalizedStatus != "hidden")
            {
                normalizedStatus = "all";
            }

            string sql = @"
                SELECT r.ReviewId, r.ProductId, r.OrderId, o.OrderCode, p.ProductName,
                       ISNULL(NULLIF(LTRIM(RTRIM(u.FullName)), ''), N'Khách hàng') AS CustomerName,
                       r.VariantName, r.Rating, r.Comment, r.ImageUrls, r.Status, r.AdminReply,
                       r.RepliedAt, r.CreatedAt
                FROM dbo.ProductReviews AS r
                INNER JOIN dbo.Products AS p ON p.ProductId = r.ProductId
                INNER JOIN dbo.Users AS u ON u.UserId = r.UserId
                INNER JOIN dbo.Orders AS o ON o.OrderId = r.OrderId";

            List<ReviewAdminRowViewModel> reviewRows;
            if (normalizedStatus == "all")
            {
                sql += " ORDER BY r.CreatedAt DESC, r.ReviewId DESC";
                reviewRows = db.Database.SqlQuery<ReviewAdminRowViewModel>(sql).ToList();
            }
            else
            {
                sql += " WHERE r.Status = @status ORDER BY r.CreatedAt DESC, r.ReviewId DESC";
                reviewRows = db.Database.SqlQuery<ReviewAdminRowViewModel>(
                    sql,
                    new SqlParameter("@status", normalizedStatus)).ToList();
            }

            ReviewAdminListViewModel model = new ReviewAdminListViewModel();
            model.StatusFilter = normalizedStatus;
            model.Reviews = reviewRows;

            return View("~/Areas/Admin/Views/Reviews/Index.cshtml", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reply(long reviewId, string adminReply)
        {
            if (adminReply == null)
            {
                adminReply = string.Empty;
            }
            else
            {
                adminReply = adminReply.Trim();
            }

            if (reviewId <= 0 || adminReply.Length == 0 || adminReply.Length > 500)
            {
                Response.StatusCode = 400;
                Response.TrySkipIisCustomErrors = true;
                return Json(new
                {
                    success = false,
                    message = "Phản hồi cần có từ 1 đến 500 ký tự."
                });
            }

            int updatedRows = db.Database.ExecuteSqlCommand(@"
                UPDATE dbo.ProductReviews
                SET AdminReply = @adminReply,
                    RepliedAt = @repliedAt
                WHERE ReviewId = @reviewId",
                new SqlParameter("@adminReply", adminReply),
                new SqlParameter("@repliedAt", DateTime.Now),
                new SqlParameter("@reviewId", reviewId));

            if (updatedRows == 0)
            {
                Response.StatusCode = 404;
                Response.TrySkipIisCustomErrors = true;
                return Json(new
                {
                    success = false,
                    message = "Không tìm thấy đánh giá."
                });
            }

            return Json(new
            {
                success = true,
                message = "Đã lưu phản hồi đánh giá!"
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleVisibility(long reviewId)
        {
            if (reviewId <= 0)
            {
                Response.StatusCode = 400;
                Response.TrySkipIisCustomErrors = true;
                return Json(new { success = false, message = "Mã đánh giá không hợp lệ." });
            }

            ReviewStatusRow review = db.Database.SqlQuery<ReviewStatusRow>(@"
                SELECT ReviewId, ProductId, Status
                FROM dbo.ProductReviews
                WHERE ReviewId = @reviewId",
                new SqlParameter("@reviewId", reviewId)).SingleOrDefault();

            if (review == null)
            {
                Response.StatusCode = 404;
                Response.TrySkipIisCustomErrors = true;
                return Json(new { success = false, message = "Không tìm thấy đánh giá." });
            }

            string nextStatus;
            if (string.Equals(review.Status, "approved", StringComparison.OrdinalIgnoreCase))
            {
                nextStatus = "hidden";
            }
            else
            {
                nextStatus = "approved";
            }

            db.Database.ExecuteSqlCommand(@"
                UPDATE dbo.ProductReviews
                SET Status = @status
                WHERE ReviewId = @reviewId",
                new SqlParameter("@status", nextStatus),
                new SqlParameter("@reviewId", reviewId));

            UpdateProductRating(review.ProductId);

            string message;
            if (nextStatus == "approved")
            {
                message = "Đã hiển thị đánh giá.";
            }
            else
            {
                message = "Đã ẩn đánh giá.";
            }

            return Json(new
            {
                success = true,
                message = message,
                status = nextStatus
            });
        }

        private void UpdateProductRating(long productId)
        {
            db.Database.ExecuteSqlCommand(@"
                UPDATE productRow
                SET RatingAvg = ISNULL(reviewSummary.AverageRating, 0),
                    RatingCount = ISNULL(reviewSummary.ReviewCount, 0)
                FROM dbo.Products AS productRow
                OUTER APPLY
                (
                    SELECT AVG(CAST(Rating AS DECIMAL(5, 2))) AS AverageRating,
                           COUNT(1) AS ReviewCount
                    FROM dbo.ProductReviews
                    WHERE ProductId = productRow.ProductId
                      AND Status = 'approved'
                ) AS reviewSummary
                WHERE productRow.ProductId = @productId",
                new SqlParameter("@productId", productId));
        }

        private class ReviewStatusRow
        {
            public long ReviewId
            {
                get; set;
            }
            public long ProductId
            {
                get; set;
            }
            public string Status
            {
                get; set;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
