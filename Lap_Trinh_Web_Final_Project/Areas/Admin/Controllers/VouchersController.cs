using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services;
using System;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class VouchersController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                ViewBag.PageTitle = "Quản lý Voucher";
                ViewBag.PageSubtitle = "Tạo mã giảm giá và theo dõi lượt sử dụng";
                ViewBag.ActiveMenu = "vouchers";
                return View(VoucherService.GetAll(db));
            }
        }

        [HttpGet]
        public ActionResult Create()
        {
            SetPage(); return View("Form", new VoucherViewModel { DiscountType = "FIXED", Status = "active", UsageLimit = 100, StartDate = DateTime.Now, EndDate = DateTime.Now.AddDays(7) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(VoucherViewModel model)
        {
            string error = Validate(model);
            if (error != null) { ModelState.AddModelError("", error); SetPage(); return View("Form", model); }
            try
            {
                using (var db = new Lap_Trinh_Web_Final_Project_Entities())
                    db.Database.ExecuteSqlCommand(@"INSERT dbo.Vouchers(Code,Title,DiscountType,DiscountValue,MaxDiscountAmount,MinOrderAmount,UsageLimit,UsedCount,StartDate,EndDate,Status) VALUES(@code,@title,@type,@value,@max,@min,@limit,0,@start,@end,@status)",
                        new SqlParameter("@code", model.Code.Trim().ToUpperInvariant()), new SqlParameter("@title", model.Title.Trim()), new SqlParameter("@type", model.DiscountType), new SqlParameter("@value", model.DiscountValue), new SqlParameter("@max", (object)model.MaxDiscountAmount ?? DBNull.Value), new SqlParameter("@min", model.MinOrderAmount), new SqlParameter("@limit", model.UsageLimit), new SqlParameter("@start", model.StartDate), new SqlParameter("@end", model.EndDate), new SqlParameter("@status", model.Status == "inactive" ? "inactive" : "active"));
                TempData["Success"] = "Đã tạo voucher."; return RedirectToAction("Index");
            }
            catch (Exception ex) { ModelState.AddModelError("", ex.GetBaseException().Message.Contains("UQ_Vouchers_Code") ? "Mã voucher đã tồn tại." : "Không thể lưu voucher. Hãy kiểm tra lại dữ liệu."); SetPage(); return View("Form", model); }
        }

        [HttpGet]
        public ActionResult Edit(long id)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var model = db.Database.SqlQuery<VoucherViewModel>("SELECT * FROM dbo.Vouchers WHERE VoucherId=@id", new SqlParameter("@id", id)).FirstOrDefault();
                if (model == null) return HttpNotFound(); SetPage(); return View("Form", model);
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(VoucherViewModel model)
        {
            string error = Validate(model);
            if (error != null) { ModelState.AddModelError("", error); SetPage(); return View("Form", model); }
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                int rows = db.Database.ExecuteSqlCommand(@"UPDATE dbo.Vouchers SET Code=@code,Title=@title,DiscountType=@type,DiscountValue=@value,MaxDiscountAmount=@max,MinOrderAmount=@min,UsageLimit=@limit,StartDate=@start,EndDate=@end,Status=@status WHERE VoucherId=@id",
                    new SqlParameter("@code", model.Code.Trim().ToUpperInvariant()), new SqlParameter("@title", model.Title.Trim()), new SqlParameter("@type", model.DiscountType), new SqlParameter("@value", model.DiscountValue), new SqlParameter("@max", (object)model.MaxDiscountAmount ?? DBNull.Value), new SqlParameter("@min", model.MinOrderAmount), new SqlParameter("@limit", Math.Max(model.UsageLimit, model.UsedCount)), new SqlParameter("@start", model.StartDate), new SqlParameter("@end", model.EndDate), new SqlParameter("@status", model.Status == "inactive" ? "inactive" : "active"), new SqlParameter("@id", model.VoucherId));
                TempData[rows == 1 ? "Success" : "Error"] = rows == 1 ? "Đã cập nhật voucher." : "Không tìm thấy voucher.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Toggle(long id)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
                db.Database.ExecuteSqlCommand("UPDATE dbo.Vouchers SET Status=CASE WHEN Status='active' THEN 'inactive' ELSE 'active' END WHERE VoucherId=@id", new SqlParameter("@id", id));
            TempData["Success"] = "Đã cập nhật trạng thái voucher."; return RedirectToAction("Index");
        }

        private string Validate(VoucherViewModel m)
        {
            if (m == null) return "Dữ liệu voucher không hợp lệ.";
            m.Code = (m.Code ?? "").Trim().ToUpperInvariant();
            if (m.Code.Length < 2 || m.Code.Length > 30 || !m.Code.All(c => char.IsLetterOrDigit(c) || c == '_')) return "Mã chỉ gồm chữ, số hoặc dấu gạch dưới (2–30 ký tự).";
            if (string.IsNullOrWhiteSpace(m.Title) || m.Title.Trim().Length > 150) return "Vui lòng nhập tên chương trình tối đa 150 ký tự.";
            if (m.DiscountType != "FIXED" && m.DiscountType != "PERCENT") return "Loại giảm giá không hợp lệ.";
            if (m.DiscountValue <= 0 || (m.DiscountType == "PERCENT" && m.DiscountValue > 100)) return "Mức giảm không hợp lệ.";
            if (m.MinOrderAmount < 0 || m.UsageLimit < m.UsedCount || m.UsageLimit < 1 || m.EndDate < m.StartDate) return "Hạn mức hoặc thời gian hiệu lực không hợp lệ.";
            return null;
        }

        private void SetPage()
        {
            ViewBag.PageTitle = "Voucher"; ViewBag.PageSubtitle = "Thông tin mã giảm giá"; ViewBag.ActiveMenu = "vouchers";
        }
    }
}
