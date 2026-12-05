using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class PromotionsController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            long userId = 0;
            long.TryParse(Convert.ToString(Session["UserId"]), out userId);
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
                return View(VoucherService.GetPromotions(db, userId));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SaveVoucher(long id)
        {
            long userId;
            if (!long.TryParse(Convert.ToString(Session["UserId"]), out userId) || userId <= 0)
            {
                long accountId;
                if (long.TryParse(Convert.ToString(Session["AccountId"]), out accountId) && accountId > 0)
                    userId = NotificationService.GetUserIdByAccountId(accountId);
            }

            if (userId <= 0)
            {
                string loginUrl = Url.Action("Index", "Login", new { area = "Store", returnUrl = "/Promotions" });
                if (!Request.IsAjaxRequest())
                    return Redirect(loginUrl);

                Response.StatusCode = 401;
                Response.TrySkipIisCustomErrors = true;
                return Json(new
                {
                    success = false,
                    requireLogin = true,
                    loginUrl = loginUrl,
                    message = "Vui lòng đăng nhập để lưu voucher vào ví."
                });
            }

            try
            {
                using (var db = new Lap_Trinh_Web_Final_Project_Entities())
                using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var voucherExists = db.Database.SqlQuery<int>(@"
SELECT COUNT(1)
FROM dbo.Vouchers
WHERE VoucherId = @id
  AND Status = 'active'
  AND StartDate <= GETDATE()
  AND EndDate >= GETDATE()
  AND UsedCount < UsageLimit", new SqlParameter("@id", id)).Single() > 0;

                    if (!voucherExists)
                    {
                        return SaveResponse(false, "Voucher không còn hiệu lực hoặc đã hết lượt sử dụng.", 409);
                    }

                    bool alreadySaved = db.Database.SqlQuery<int>(@"
SELECT COUNT(1) FROM dbo.UserVouchers WHERE UserId = @userId AND VoucherId = @voucherId",
                        new SqlParameter("@userId", userId),
                        new SqlParameter("@voucherId", id)).Single() > 0;

                    if (alreadySaved)
                        return SaveResponse(true, "Mã này đã có trong ví Voucher của bạn!", 200, true);

                    int inserted = db.Database.ExecuteSqlCommand(@"
INSERT INTO dbo.UserVouchers(UserId, VoucherId, IsUsed, SavedAt)
SELECT @userId, VoucherId, 0, GETDATE()
FROM dbo.Vouchers
WHERE VoucherId = @voucherId
  AND Status = 'active'
  AND StartDate <= GETDATE()
  AND EndDate >= GETDATE()
  AND UsedCount < UsageLimit
  AND NOT EXISTS (
      SELECT 1 FROM dbo.UserVouchers WITH (UPDLOCK, HOLDLOCK)
      WHERE UserId = @userId AND VoucherId = @voucherId
  )",
                        new SqlParameter("@userId", userId),
                        new SqlParameter("@voucherId", id));

                    if (inserted != 1)
                    {
                        bool savedAfterRace = db.Database.SqlQuery<int>(@"
SELECT COUNT(1) FROM dbo.UserVouchers WHERE UserId = @userId AND VoucherId = @voucherId",
                            new SqlParameter("@userId", userId),
                            new SqlParameter("@voucherId", id)).Single() > 0;

                        if (savedAfterRace)
                            return SaveResponse(true, "Mã này đã có trong ví Voucher của bạn!", 200, true);

                        return SaveResponse(false, "Voucher vừa hết lượt hoặc không còn hiệu lực. Vui lòng tải lại trang.", 409);
                    }

                    transaction.Commit();
                }

                return SaveResponse(true, "Đã lưu mã giảm giá vào ví của bạn!");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Save voucher failed: " + ex);
                return SaveResponse(false, "Không thể lưu voucher vào cơ sở dữ liệu. Vui lòng thử lại.", 500);
            }
        }

        private ActionResult SaveResponse(bool success, string message, int statusCode = 200, bool alreadySaved = false)
        {
            if (!Request.IsAjaxRequest())
            {
                TempData[success ? "Success" : "Error"] = message;
                return RedirectToAction("Index");
            }

            Response.StatusCode = statusCode;
            Response.TrySkipIisCustomErrors = true;
            return Json(new
            {
                success = success,
                alreadySaved = alreadySaved,
                message = message,
                walletUrl = Url.Action("Vouchers", "Account", new
                {
                    area = "Store"
                })
            });
        }
    }
}
