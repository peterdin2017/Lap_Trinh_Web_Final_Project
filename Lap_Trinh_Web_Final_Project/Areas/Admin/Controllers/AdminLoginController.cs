using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Models; // đổi theo namespace Model của bạn

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    // KHÔNG gắn [AdminAuthorize] ở đây, nếu gắn sẽ bị chuyển hướng lặp
    public class AdminLoginController : Controller
    {
        private const string LOI_CHUNG = "Email hoặc mật khẩu không đúng, hoặc tài khoản không có quyền quản trị.";

        // GET: Admin/AdminLogin
        public ActionResult Index()
        {
            // Đã đăng nhập rồi thì vào thẳng trang chủ admin
            if (Session["AdminAccountId"] != null)
                return RedirectToAction("Index", "Home", new { area = "Admin" });

            return View();
        }

        // POST: Admin/AdminLogin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.ErrorMessage = LOI_CHUNG;
                return View();
            }

            email = email.Trim().ToLower();

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                // Chỉ tìm tài khoản có Role = admin
                var tk = db.Accounts.FirstOrDefault(x => x.Email == email && x.Role == "admin");

                // Sai bất kỳ điều kiện nào cũng chỉ báo một câu chung
                if (tk == null
                    || tk.Status != "active"
                    || tk.IsVerified != true
                    || !KiemTraMatKhau(password, tk.PasswordHash))
                {
                    ViewBag.ErrorMessage = LOI_CHUNG;
                    return View();
                }

                Session["AdminAccountId"] = tk.AccountId;
                Session["AdminEmail"] = tk.Email;
            }

            return RedirectToAction("Index", "Home", new { area = "Admin" });
        }

        // POST: Admin/AdminLogin/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            Session.Remove("AdminAccountId");
            Session.Remove("AdminEmail");
            return RedirectToAction("Index", "AdminLogin", new { area = "Admin" });
        }

        // !!! PHẢI giống cách Register/Đặt mật khẩu đang băm mật khẩu !!!
        // Ví dụ nếu bạn dùng BCrypt.Net-Next:
        private bool KiemTraMatKhau(string matKhauNhap, string hashTrongDb)
        {
            return BCrypt.Net.BCrypt.Verify(matKhauNhap, hashTrongDb);
        }
    }
}