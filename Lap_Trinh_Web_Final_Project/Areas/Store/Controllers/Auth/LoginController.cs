using System;
using System.Configuration;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Google.Apis.Auth;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers.Auth
{
    public class LoginController : Controller
    {
        private readonly AccountService accountService =
            new AccountService();

        private readonly GoogleAccountService googleAccountService =
            new GoogleAccountService();

        private readonly CartService cartService =
            new CartService();

        private string GoogleClientId
        {
            get
            {
                return ConfigurationManager.AppSettings["GoogleClientId"];
            }
        }

        [HttpGet]
        public ActionResult Index(string returnUrl)
        {
            PrepareLoginView(returnUrl);
            ViewBag.ErrorMessage = TempData["LoginError"] as string;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(
            string email,
            string password,
            string returnUrl,
            string guestCartJson)
        {
            email = (email ?? string.Empty)
                .Trim()
                .ToLowerInvariant();

            Account account = email.Length == 0
                ? null
                : accountService.TimTheoEmail(email, "user");

            bool passwordValid = account != null
                && account.Status == "active"
                && account.IsVerified
                && !string.IsNullOrWhiteSpace(account.PasswordHash)
                && !string.IsNullOrEmpty(password)
                && BCrypt.Net.BCrypt.Verify(
                    password,
                    account.PasswordHash);

            if (!passwordValid)
            {
                ViewBag.Email = email;
                PrepareLoginView(returnUrl);
                ViewBag.ErrorMessage =
                    "Email hoặc mật khẩu không đúng, hoặc tài khoản chưa được kích hoạt.";

                return View();
            }

            bool loginCompleted = GhiPhienDangNhap(
                account,
                LayTenHienThi(account, account.Email),
                guestCartJson);

            if (!loginCompleted)
            {
                ViewBag.Email = email;
                PrepareLoginView(returnUrl);
                ViewBag.ErrorMessage =
                    "Không thể đồng bộ giỏ hàng hoặc không tìm thấy hồ sơ người dùng. Giỏ khách vẫn được giữ lại.";

                return View();
            }

            return ChuyenDenTrang(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Google(
            string credential,
            string returnUrl,
            string guestCartJson)
        {
            string clientId = GoogleClientId;

            if (string.IsNullOrWhiteSpace(clientId) ||
                clientId.Contains("YOUR_GOOGLE_CLIENT_ID"))
            {
                TempData["LoginError"] =
                    "Chưa cấu hình Google Client ID trong Web.config.";

                return RedirectToAction(
                    "Index",
                    new
                    {
                        returnUrl = returnUrl
                    });
            }

            if (string.IsNullOrWhiteSpace(credential) ||
                credential.Length > 10000)
            {
                TempData["LoginError"] =
                    "Không nhận được thông tin xác thực từ Google.";

                return RedirectToAction(
                    "Index",
                    new
                    {
                        returnUrl = returnUrl
                    });
            }

            try
            {
                GoogleJsonWebSignature.Payload payload =
                    await GoogleJsonWebSignature.ValidateAsync(
                        credential,
                        new GoogleJsonWebSignature.ValidationSettings
                        {
                            Audience = new[] { clientId }
                        });

                string email = (payload.Email ?? string.Empty)
                    .Trim()
                    .ToLowerInvariant();

                bool googleControlsEmail =
                    email.EndsWith(
                        "@gmail.com",
                        StringComparison.OrdinalIgnoreCase)
                    || email.EndsWith(
                        "@googlemail.com",
                        StringComparison.OrdinalIgnoreCase)
                    || !string.IsNullOrWhiteSpace(payload.HostedDomain);

                if (!payload.EmailVerified ||
                    email.Length == 0 ||
                    !googleControlsEmail)
                {
                    TempData["LoginError"] =
                        "Google chưa xác nhận quyền sở hữu email này. Hãy dùng Gmail hoặc tài khoản Google Workspace.";

                    return RedirectToAction(
                        "Index",
                        new
                        {
                            returnUrl = returnUrl
                        });
                }

                Account account =
                    googleAccountService.LayHoacTaoTaiKhoanUser(
                        email,
                        payload.Name);

                if (account == null)
                {
                    TempData["LoginError"] =
                        "Tài khoản không hoạt động hoặc chưa thể đăng nhập.";

                    return RedirectToAction(
                        "Index",
                        new
                        {
                            returnUrl = returnUrl
                        });
                }

                bool loginCompleted = GhiPhienDangNhap(
                    account,
                    LayTenHienThi(account, payload.Name ?? email),
                    guestCartJson);

                if (!loginCompleted)
                {
                    TempData["LoginError"] =
                        "Không thể đồng bộ giỏ hàng hoặc không tìm thấy hồ sơ người dùng. Giỏ khách vẫn được giữ lại.";

                    return RedirectToAction(
                        "Index",
                        new
                        {
                            returnUrl = returnUrl
                        });
                }

                return ChuyenDenTrang(returnUrl);
            }
            catch (InvalidJwtException)
            {
                TempData["LoginError"] =
                    "Mã xác thực Google không hợp lệ hoặc đã hết hạn. Vui lòng thử lại.";

                return RedirectToAction(
                    "Index",
                    new
                    {
                        returnUrl = returnUrl
                    });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());

                TempData["LoginError"] =
                    "Không thể xác thực với Google lúc này. Vui lòng thử lại.";

                return RedirectToAction(
                    "Index",
                    new
                    {
                        returnUrl = returnUrl
                    });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            // CartItems trong database không bị xóa khi logout.
            Session.Clear();
            Session.Abandon();

            return RedirectToAction(
                "Index",
                "Home",
                new
                {
                    area = "Store"
                });
        }

        private bool GhiPhienDangNhap(
            Account account,
            string displayName,
            string guestCartJson)
        {
            long userId;
            string fullName;

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var user = db.Users
                    .Where(u => u.AccountId == account.AccountId)
                    .Select(u => new
                    {
                        u.UserId,
                        u.FullName
                    })
                    .FirstOrDefault();

                if (user == null)
                    return false;

                userId = Convert.ToInt64(user.UserId);
                fullName = user.FullName;
            }

            if (userId <= 0)
                return false;

            // Dữ liệu gửi từ sessionStorage được ưu tiên.
            // Nếu form không gửi dữ liệu, dùng giỏ guest trong server Session.
            string cartToMerge = !string.IsNullOrWhiteSpace(guestCartJson)
                ? guestCartJson
                : Session["GUEST_CART"] as string;

            if (!string.IsNullOrWhiteSpace(cartToMerge))
            {
                try
                {
                    cartService.MergeGuestCartIntoUser(
                        userId,
                        cartToMerge);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError(ex.ToString());
                    return false;
                }
            }

            // Chỉ xóa Session cũ sau khi gộp giỏ thành công.
            Session.Clear();

            Session["UserId"] = userId;
            Session["AccountId"] = account.AccountId;
            Session["AccountRole"] = account.Role;
            Session["AccountEmail"] = account.Email;
            Session["AccountName"] =
                !string.IsNullOrWhiteSpace(fullName)
                    ? fullName
                    : (!string.IsNullOrWhiteSpace(displayName)
                        ? displayName
                        : account.Email);

            return true;
        }

        private string LayTenHienThi(
            Account account,
            string fallback)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                string name = db.Users
                    .Where(u => u.AccountId == account.AccountId)
                    .Select(u => u.FullName)
                    .FirstOrDefault();

                return string.IsNullOrWhiteSpace(name)
                    ? fallback
                    : name;
            }
        }

        private void PrepareLoginView(string returnUrl)
        {
            ViewBag.Title = "Đăng nhập";
            ViewBag.GoogleClientId = GoogleClientId;
            ViewBag.GoogleReady =
                !string.IsNullOrWhiteSpace(GoogleClientId)
                && !GoogleClientId.Contains("YOUR_GOOGLE_CLIENT_ID");

            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl)
                ? returnUrl
                : Url.Action(
                    "Index",
                    "Home",
                    new
                    {
                        area = "Store"
                    });
        }

        private ActionResult ChuyenDenTrang(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(
                "Index",
                "Home",
                new
                {
                    area = "Store"
                });
        }
    }
}