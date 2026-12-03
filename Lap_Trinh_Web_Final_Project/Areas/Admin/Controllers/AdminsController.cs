using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class AdminsController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            long currentId = CurrentAdminId;
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var vm = new AdminAccountListViewModel
                {
                    Admins = db.Accounts.AsNoTracking().Where(a => a.Role == "admin")
                        .OrderBy(a => a.Email)
                        .Select(a => new AdminAccountRowViewModel
                        {
                            AccountId = a.AccountId,
                            Email = a.Email,
                            FullName = a.Users.Select(u => u.FullName).FirstOrDefault(),
                            Phone = a.Users.Select(u => u.Phone).FirstOrDefault(),
                            CreatedAt = a.CreatedAt,
                            Status = a.Status
                        }).ToList()
                };
                foreach (var row in vm.Admins) row.IsCurrentAdmin = row.AccountId == currentId;
                SetPage("Cấp tài khoản quản trị", "Danh sách tài khoản có quyền truy cập Admin Panel", "admins");
                return View(vm);
            }
        }

        [HttpGet]
        public ActionResult CreateAdmin()
        {
            SetPage("Cấp tài khoản quản trị", "Tạo tài khoản mới cho quản trị viên", "admins-create");
            return View("CreateAdmin", new CreateAdminViewModel { IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateAdmin(CreateAdminViewModel model)
        {
            model.Email = (model.Email ?? string.Empty).Trim().ToLowerInvariant();
            model.FullName = (model.FullName ?? string.Empty).Trim();
            model.Phone = (model.Phone ?? string.Empty).Trim();

            if (ModelState.IsValid)
            {
                using (var db = new Lap_Trinh_Web_Final_Project_Entities())
                {
                    if (db.Accounts.Any(a => a.Email == model.Email))
                        ModelState.AddModelError("Email", "Email này đã được sử dụng.");
                    else
                    {
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            var now = DateTime.Now;
                            var account = new Account
                            {
                                Email = model.Email,
                                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                                Role = "admin",
                                Status = model.IsActive ? "active" : "locked",
                                IsVerified = true,
                                CreatedAt = now,
                                UpdatedAt = now
                            };
                            db.Accounts.Add(account);
                            db.SaveChanges();
                            db.Users.Add(new User
                            {
                                AccountId = account.AccountId,
                                FullName = model.FullName,
                                Phone = model.Phone,
                                CreatedAt = now,
                                UpdatedAt = now
                            });
                            db.SaveChanges();
                            transaction.Commit();
                        }
                        TempData["Success"] = "Đã cấp tài khoản quản trị mới.";
                        return RedirectToAction("Index");
                    }
                }
            }

            SetPage("Cấp tài khoản quản trị", "Tạo tài khoản mới cho quản trị viên", "admins-create");
            return View("CreateAdmin", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(long id, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6 || newPassword != confirmPassword)
            {
                TempData["Error"] = "Mật khẩu cần tối thiểu 6 ký tự và hai ô phải khớp nhau.";
                return RedirectToAction("Index");
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var account = db.Accounts.FirstOrDefault(a => a.AccountId == id && a.Role == "admin");
                if (account == null)
                {
                    TempData["Error"] = "Không tìm thấy tài khoản quản trị.";
                    return RedirectToAction("Index");
                }
                account.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
                account.UpdatedAt = DateTime.Now;
                db.SaveChanges();
                TempData["Success"] = "Đã đặt lại mật khẩu quản trị viên.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleStatus(long id)
        {
            if (id == CurrentAdminId)
            {
                TempData["Error"] = "Bạn không thể khóa tài khoản quản trị đang đăng nhập.";
                return RedirectToAction("Index");
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var account = db.Accounts.FirstOrDefault(a => a.AccountId == id && a.Role == "admin");
                if (account == null)
                {
                    TempData["Error"] = "Không tìm thấy tài khoản quản trị.";
                    return RedirectToAction("Index");
                }
                account.Status = account.Status == "active" ? "locked" : "active";
                account.UpdatedAt = DateTime.Now;
                db.SaveChanges();
                TempData["Success"] = account.Status == "active" ? "Đã mở khóa tài khoản quản trị." : "Đã khóa tài khoản quản trị.";
            }
            return RedirectToAction("Index");
        }

        private long CurrentAdminId
        {
            get
            {
                long value;
                return long.TryParse(Convert.ToString(Session["AdminAccountId"]), out value) ? value : 0L;
            }
        }

        private void SetPage(string title, string subtitle, string active)
        {
            ViewBag.Title = title;
            ViewBag.PageTitle = title;
            ViewBag.PageSubtitle = subtitle;
            ViewBag.ActiveMenu = active;
        }
    }
}
