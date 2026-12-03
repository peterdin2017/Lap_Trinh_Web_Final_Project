using System;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class UsersController : Controller
    {
        [HttpGet]
        public ActionResult Index(string q = null, string status = "all")
        {
            q = (q ?? string.Empty).Trim();
            status = (status ?? "all").Trim().ToLowerInvariant();

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var customers = db.Accounts.AsNoTracking().Where(a => a.Role == "user");
                var vm = new AdminUserListViewModel
                {
                    Search = q,
                    Status = status,
                    TotalUsers = customers.Count(),
                    ActiveUsers = customers.Count(a => a.Status == "active"),
                    LockedUsers = customers.Count(a => a.Status != "active")
                };

                if (status == "active") customers = customers.Where(a => a.Status == "active");
                else if (status == "locked") customers = customers.Where(a => a.Status != "active");

                if (!string.IsNullOrWhiteSpace(q))
                    customers = customers.Where(a => a.Email.Contains(q) || a.Users.Any(u =>
                        (u.FullName != null && u.FullName.Contains(q)) ||
                        (u.Phone != null && u.Phone.Contains(q))));

                vm.Users = customers.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.AccountId)
                    .Take(300)
                    .Select(a => new AdminUserRowViewModel
                    {
                        AccountId = a.AccountId,
                        Email = a.Email,
                        FullName = a.Users.Select(u => u.FullName).FirstOrDefault(),
                        Phone = a.Users.Select(u => u.Phone).FirstOrDefault(),
                        CreatedAt = a.CreatedAt,
                        Status = a.Status,
                        OrderCount = a.Orders.Count(),
                        CompletedSpend = a.Orders.Where(o => o.OrderStatus == "Completed")
                            .Select(o => (decimal?)o.TotalAmount).Sum() ?? 0m
                    }).ToList();

                SetPage("Quản lý người dùng", "Quản lý tài khoản khách hàng và lịch sử mua hàng", "users");
                return View(vm);
            }
        }

        [HttpGet]
        public ActionResult Details(long id)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var account = db.Accounts.AsNoTracking().FirstOrDefault(a => a.AccountId == id && a.Role == "user");
                if (account == null) return HttpNotFound();

                var profile = db.Users.AsNoTracking().FirstOrDefault(u => u.AccountId == id);
                var vm = new AdminUserDetailsViewModel
                {
                    AccountId = account.AccountId,
                    Email = account.Email,
                    Status = account.Status,
                    CreatedAt = account.CreatedAt,
                    FullName = profile == null ? null : profile.FullName,
                    Phone = profile == null ? null : profile.Phone,
                    OrderCount = db.Orders.Count(o => o.AccountId == id),
                    CompletedSpend = db.Orders.Where(o => o.AccountId == id && o.OrderStatus == "Completed")
                        .Select(o => (decimal?)o.TotalAmount).Sum() ?? 0m,
                    Addresses = db.UserAddresses.AsNoTracking().Where(a => a.AccountId == id)
                        .OrderByDescending(a => a.IsDefault).ThenByDescending(a => a.CreatedAt)
                        .Select(a => new AdminUserAddressRowViewModel
                        {
                            RecipientName = a.RecipientName,
                            Phone = a.Phone,
                            StreetAddress = a.StreetAddress,
                            Ward = a.Ward,
                            District = a.District,
                            Province = a.Province,
                            IsDefault = a.IsDefault
                        }).ToList(),
                    RecentOrders = db.Orders.AsNoTracking().Where(o => o.AccountId == id)
                        .OrderByDescending(o => o.CreatedAt).Take(10)
                        .Select(o => new AdminUserOrderRowViewModel
                        {
                            OrderCode = o.OrderCode,
                            CreatedAt = o.CreatedAt,
                            OrderStatus = o.OrderStatus,
                            TotalAmount = o.TotalAmount
                        }).ToList()
                };

                SetPage("Chi tiết người dùng", "Hồ sơ, sổ địa chỉ và lịch sử đơn hàng", "users");
                return View(vm);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleStatus(long id)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var account = db.Accounts.FirstOrDefault(a => a.AccountId == id && a.Role == "user");
                if (account == null)
                {
                    TempData["Error"] = "Không tìm thấy tài khoản khách hàng.";
                    return RedirectToAction("Index");
                }

                account.Status = account.Status == "active" ? "locked" : "active";
                account.UpdatedAt = DateTime.Now;
                db.SaveChanges();
                TempData["Success"] = account.Status == "active" ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản.";
            }
            return RedirectToAction("Index", new { q = Request.Form["q"], status = Request.Form["status"] });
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
