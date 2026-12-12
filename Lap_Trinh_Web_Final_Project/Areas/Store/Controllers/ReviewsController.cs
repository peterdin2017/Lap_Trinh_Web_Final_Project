using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels.Reviews;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class ReviewsController : Controller
    {
        private readonly Lap_Trinh_Web_Final_Project_Entities db = new Lap_Trinh_Web_Final_Project_Entities();

        [ChildActionOnly]
        public ActionResult Section(long productId, long? preferredOrderId)
        {
            if (productId <= 0) return new HttpStatusCodeResult(400);

            Product product = db.Products.AsNoTracking().SingleOrDefault(x => x.ProductId == productId);
            if (product == null) return new HttpStatusCodeResult(404);

            ReviewSectionViewModel vm = new ReviewSectionViewModel();
            vm.ProductId = productId;
            ReviewRollupRow initialSummary = db.Database.SqlQuery<ReviewRollupRow>(@"
                SELECT AVG(CAST(Rating AS DECIMAL(5,2))) AS AverageRating,
                       COUNT(1) AS TotalReviews,
                       ISNULL(SUM(CASE WHEN NULLIF(LTRIM(RTRIM(ImageUrls)), '') IS NOT NULL THEN 1 ELSE 0 END), 0) AS ImageReviewCount
                FROM dbo.ProductReviews WHERE ProductId = @productId AND Status = 'approved'",
                new SqlParameter("@productId", productId)).Single();
            if (initialSummary.AverageRating.HasValue)
                vm.AverageRating = Math.Round(initialSummary.AverageRating.Value, 1);
            else
                vm.AverageRating = 0;
            vm.TotalReviews = initialSummary.TotalReviews;
            vm.ImageReviewCount = initialSummary.ImageReviewCount;

            List<ProductReviewRow> rows = db.Database.SqlQuery<ProductReviewRow>(@"
                SELECT r.ReviewId, r.ProductId, r.UserId, r.OrderId, r.Rating,
                       r.VariantName, r.Comment, r.ImageUrls, r.AdminReply, r.RepliedAt, r.CreatedAt,
                       ISNULL(NULLIF(LTRIM(RTRIM(u.FullName)), ''), N'Khách hàng') AS CustomerName
                FROM dbo.ProductReviews AS r
                INNER JOIN dbo.Users AS u ON u.UserId = r.UserId
                WHERE r.ProductId = @productId AND r.Status = 'approved'
                ORDER BY r.CreatedAt DESC, r.ReviewId DESC",
                new SqlParameter("@productId", productId)).ToList();

            for (int i = 0; i < rows.Count; i++)
            {
                ProductReviewRow row = rows[i];
                vm.Reviews.Add(new ProductReviewItemViewModel
                {
                    ReviewId = row.ReviewId,
                    CustomerName = row.CustomerName,
                    Rating = row.Rating,
                    VariantName = row.VariantName,
                    Comment = row.Comment,
                    ImageUrls = row.ImageUrls,
                    AdminReply = row.AdminReply,
                    CreatedAt = row.CreatedAt,
                    RepliedAt = row.RepliedAt
                });
            }

            List<ReviewStarCountRow> starRows = db.Database.SqlQuery<ReviewStarCountRow>(@"
                SELECT Rating, COUNT(1) AS Total
                FROM dbo.ProductReviews
                WHERE ProductId = @productId AND Status = 'approved'
                GROUP BY Rating",
                new SqlParameter("@productId", productId)).ToList();
            for (int i = 0; i < starRows.Count; i++)
            {
                if (starRows[i].Rating >= 1 && starRows[i].Rating <= 5)
                    vm.StarCounts[starRows[i].Rating] = starRows[i].Total;
            }

            long accountId;
            if (TryGetAccountId(out accountId))
            {
                User user = db.Users.AsNoTracking().SingleOrDefault(x => x.AccountId == accountId);
                if (user != null)
                {
                    List<long> completedOrders = db.Database.SqlQuery<long>(@"
                        SELECT o.OrderId
                        FROM dbo.Orders o
                        INNER JOIN dbo.OrderDetails d ON d.OrderId = o.OrderId
                        LEFT JOIN dbo.ProductReviews r
                            ON r.OrderId = o.OrderId AND r.ProductId = d.ProductId AND r.UserId = @userId
                        WHERE o.AccountId = @accountId AND o.OrderStatus = 'Completed'
                          AND d.ProductId = @productId AND r.ReviewId IS NULL
                        GROUP BY o.OrderId
                        ORDER BY o.OrderId DESC",
                        new SqlParameter("@userId", user.UserId),
                        new SqlParameter("@accountId", accountId),
                        new SqlParameter("@productId", productId)).ToList();

                    if (completedOrders.Count > 0)
                    {
                        vm.CanReview = true;
                        if (preferredOrderId.HasValue && completedOrders.Contains(preferredOrderId.Value))
                        {
                            vm.EligibleOrderId = preferredOrderId.Value;
                        }
                        else
                        {
                            vm.EligibleOrderId = completedOrders[0];
                        }
                    }
                }
            }

            return PartialView("~/Areas/Store/Views/Reviews/_Section.cshtml", vm);
        }

        [ChildActionOnly]
        public ActionResult QuickLink(long orderId, long productId)
        {
            long accountId;
            if (!TryGetAccountId(out accountId)) return new EmptyResult();
            User user = db.Users.AsNoTracking().SingleOrDefault(x => x.AccountId == accountId);
            if (user == null) return new EmptyResult();
            bool eligible = db.Database.SqlQuery<int>(@"
                SELECT COUNT(1)
                FROM dbo.Orders o
                INNER JOIN dbo.OrderDetails d ON d.OrderId = o.OrderId
                LEFT JOIN dbo.ProductReviews r
                    ON r.OrderId = o.OrderId AND r.ProductId = d.ProductId AND r.UserId = @userId
                WHERE o.OrderId = @orderId AND o.AccountId = @accountId
                  AND o.OrderStatus = 'Completed' AND d.ProductId = @productId AND r.ReviewId IS NULL",
                new SqlParameter("@userId", user.UserId),
                new SqlParameter("@orderId", orderId),
                new SqlParameter("@accountId", accountId),
                new SqlParameter("@productId", productId)).Single() > 0;
            if (!eligible) return new EmptyResult();
            ViewBag.ReviewUrl = Url.Action("Details", "Home", new { area = "Store", id = productId, orderId = orderId }) + "#review-section";
            return PartialView("~/Areas/Store/Views/Reviews/_QuickLink.cshtml");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Submit(
            long productId,
            long orderId,
            int rating,
            string comment,
            IList<HttpPostedFileBase> reviewImages)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return Json(new { success = false, message = "Vui lòng đăng nhập để gửi đánh giá." });
            if (productId <= 0 || orderId <= 0 || rating < 1 || rating > 5)
                return Json(new { success = false, message = "Thông tin đánh giá không hợp lệ." });

            if (comment == null) comment = string.Empty;
            comment = comment.Trim();
            if (comment.Length == 0 || comment.Length > 1000)
                return Json(new { success = false, message = "Nhận xét cần có từ 1 đến 1000 ký tự." });

            List<HttpPostedFileBase> validFiles = new List<HttpPostedFileBase>();
            if (reviewImages != null)
            {
                for (int fileIndex = 0; fileIndex < reviewImages.Count; fileIndex++)
                {
                    HttpPostedFileBase file = reviewImages[fileIndex];
                    if (file != null && file.ContentLength > 0)
                    {
                        validFiles.Add(file);
                    }
                }
            }

            if (validFiles.Count > 4)
            {
                return Json(new { success = false, message = "Mỗi đánh giá chỉ được đính kèm tối đa 4 ảnh." });
            }

            string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
            for (int fileIndex = 0; fileIndex < validFiles.Count; fileIndex++)
            {
                HttpPostedFileBase file = validFiles[fileIndex];
                string extension = Path.GetExtension(file.FileName);
                if (string.IsNullOrWhiteSpace(extension))
                {
                    return Json(new { success = false, message = "File ảnh không có phần mở rộng hợp lệ." });
                }

                extension = extension.ToLowerInvariant();
                bool extensionAllowed = false;
                for (int extensionIndex = 0; extensionIndex < allowedExtensions.Length; extensionIndex++)
                {
                    if (string.Equals(extension, allowedExtensions[extensionIndex], StringComparison.OrdinalIgnoreCase))
                    {
                        extensionAllowed = true;
                        break;
                    }
                }

                if (!extensionAllowed)
                {
                    return Json(new { success = false, message = "Chỉ nhận ảnh JPG, JPEG, PNG hoặc WEBP." });
                }

                if (file.ContentLength > 5 * 1024 * 1024)
                {
                    return Json(new { success = false, message = "Dung lượng mỗi ảnh không được vượt quá 5MB." });
                }

                if (!HasValidImageSignature(file, extension))
                {
                    return Json(new { success = false, message = "Nội dung file không đúng định dạng ảnh." });
                }
            }

            User user = db.Users.SingleOrDefault(x => x.AccountId == accountId);
            if (user == null)
                return Json(new { success = false, message = "Không tìm thấy hồ sơ khách hàng." });

            Order order = db.Orders.AsNoTracking().SingleOrDefault(x =>
                x.OrderId == orderId && x.AccountId == accountId && x.OrderStatus == "Completed");
            if (order == null)
                return Json(new { success = false, message = "Chỉ đơn hàng đã hoàn thành của bạn mới được đánh giá." });

            OrderDetail detail = db.OrderDetails.AsNoTracking().FirstOrDefault(x =>
                x.OrderId == orderId && x.ProductId == productId);
            if (detail == null)
                return Json(new { success = false, message = "Sản phẩm không nằm trong đơn hàng này." });

            bool duplicate = db.Database.SqlQuery<int>(@"
                SELECT COUNT(1) FROM dbo.ProductReviews
                WHERE UserId = @userId AND ProductId = @productId AND OrderId = @orderId",
                new SqlParameter("@userId", user.UserId),
                new SqlParameter("@productId", productId),
                new SqlParameter("@orderId", orderId)).Single() > 0;
            if (duplicate)
                return Json(new { success = false, message = "Bạn đã đánh giá sản phẩm này trong đơn hàng." });

            List<string> savedPhysicalPaths = new List<string>();
            List<string> savedImageUrls = new List<string>();
            using (DbContextTransaction transaction = db.Database.BeginTransaction())
            {
                try
                {
                    if (validFiles.Count > 0)
                    {
                        string uploadDirectory = Server.MapPath("~/uploads/reviews/");
                        if (!Directory.Exists(uploadDirectory))
                        {
                            Directory.CreateDirectory(uploadDirectory);
                        }

                        for (int fileIndex = 0; fileIndex < validFiles.Count; fileIndex++)
                        {
                            HttpPostedFileBase file = validFiles[fileIndex];
                            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                            string fileName = Guid.NewGuid().ToString("N") + extension;
                            string physicalPath = Path.Combine(uploadDirectory, fileName);
                            string relativeUrl = "/uploads/reviews/" + fileName;
                            file.SaveAs(physicalPath);
                            savedPhysicalPaths.Add(physicalPath);
                            savedImageUrls.Add(relativeUrl);
                        }
                    }

                    string imageUrls = null;
                    if (savedImageUrls.Count > 0)
                    {
                        imageUrls = string.Join(";", savedImageUrls);
                    }

                    object imageUrlsValue;
                    if (string.IsNullOrWhiteSpace(imageUrls))
                    {
                        imageUrlsValue = DBNull.Value;
                    }
                    else
                    {
                        imageUrlsValue = imageUrls;
                    }

                    object variantNameValue;
                    if (detail.VariantNameSnapshot == null)
                        variantNameValue = DBNull.Value;
                    else
                        variantNameValue = detail.VariantNameSnapshot;

                    db.Database.ExecuteSqlCommand(@"
                        INSERT INTO dbo.ProductReviews
                            (ProductId, UserId, OrderId, Rating, VariantName, Comment, ImageUrls, Status, CreatedAt)
                        VALUES
                            (@productId, @userId, @orderId, @rating, @variantName, @comment, @imageUrls, 'approved', GETDATE())",
                        new SqlParameter("@productId", productId),
                        new SqlParameter("@userId", user.UserId),
                        new SqlParameter("@orderId", orderId),
                        new SqlParameter("@rating", rating),
                        new SqlParameter("@variantName", variantNameValue),
                        new SqlParameter("@comment", comment),
                        new SqlParameter("@imageUrls", imageUrlsValue));

                    UpdateProductRating(productId);
                    ReviewRollupRow summary = db.Database.SqlQuery<ReviewRollupRow>(@"
                        SELECT AVG(CAST(Rating AS DECIMAL(5,2))) AS AverageRating,
                               COUNT(1) AS TotalReviews,
                               ISNULL(SUM(CASE WHEN NULLIF(LTRIM(RTRIM(ImageUrls)), '') IS NOT NULL THEN 1 ELSE 0 END), 0) AS ImageReviewCount
                        FROM dbo.ProductReviews WHERE ProductId = @productId AND Status = 'approved'",
                        new SqlParameter("@productId", productId)).Single();
                    decimal averageRating;
                    if (summary.AverageRating.HasValue)
                        averageRating = Math.Round(summary.AverageRating.Value, 1);
                    else
                        averageRating = 0;
                    transaction.Commit();
                    return Json(new
                    {
                        success = true,
                        message = "Cảm ơn bạn đã đánh giá sản phẩm!",
                        customerName = user.FullName,
                        rating = rating,
                        variantName = detail.VariantNameSnapshot,
                        comment = comment,
                        createdAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                        averageRating = averageRating,
                        totalReviews = summary.TotalReviews,
                        imageReviewCount = summary.ImageReviewCount,
                        imageUrls = savedImageUrls
                    });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    for (int fileIndex = 0; fileIndex < savedPhysicalPaths.Count; fileIndex++)
                    {
                        if (System.IO.File.Exists(savedPhysicalPaths[fileIndex]))
                        {
                            System.IO.File.Delete(savedPhysicalPaths[fileIndex]);
                        }
                    }

                    SqlException sqlException = ex as SqlException;
                    if (sqlException != null && (sqlException.Number == 2601 || sqlException.Number == 2627))
                        return Json(new { success = false, message = "Bạn đã đánh giá sản phẩm này trong đơn hàng." });
                    Response.StatusCode = 500;
                    return Json(new { success = false, message = "Chưa gửi được đánh giá. Vui lòng thử lại." });
                }
            }
        }

        private bool HasValidImageSignature(HttpPostedFileBase file, string extension)
        {
            Stream stream = file.InputStream;
            long originalPosition = stream.Position;
            byte[] header = new byte[12];
            int bytesRead = stream.Read(header, 0, header.Length);
            stream.Position = originalPosition;

            if (extension == ".jpg" || extension == ".jpeg")
            {
                return bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            }
            else if (extension == ".png")
            {
                return bytesRead >= 8 && header[0] == 0x89 && header[1] == 0x50 &&
                    header[2] == 0x4E && header[3] == 0x47 && header[4] == 0x0D &&
                    header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
            }
            else if (extension == ".webp")
            {
                return bytesRead >= 12 && header[0] == 0x52 && header[1] == 0x49 &&
                    header[2] == 0x46 && header[3] == 0x46 && header[8] == 0x57 &&
                    header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
            }
            else
            {
                return false;
            }
        }

        private void UpdateProductRating(long productId)
        {
            db.Database.ExecuteSqlCommand(@"
                UPDATE p
                SET RatingAvg = ISNULL(x.AverageRating, 0),
                    RatingCount = ISNULL(x.ReviewCount, 0)
                FROM dbo.Products p
                OUTER APPLY
                (
                    SELECT AVG(CAST(Rating AS DECIMAL(5,2))) AS AverageRating, COUNT(1) AS ReviewCount
                    FROM dbo.ProductReviews
                    WHERE ProductId = p.ProductId AND Status = 'approved'
                ) x
                WHERE p.ProductId = @productId",
                new SqlParameter("@productId", productId));
        }

        private bool TryGetAccountId(out long accountId)
        {
            accountId = 0;
            if (Session == null) return false;
            if (!long.TryParse(Convert.ToString(Session["AccountId"]), out accountId)) return false;
            return accountId > 0;
        }
    }
}
