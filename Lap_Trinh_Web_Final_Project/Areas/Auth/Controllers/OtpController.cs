using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Areas.Auth.Controllers
{
    public class OtpController : Controller
    {
        AccountService accountService = new AccountService();
        OtpService otpService = new OtpService();

        // ---------- Các hàm nhỏ dùng nội bộ ----------

        // Chỉ chấp nhận "reset", còn lại coi là "register".
        // Host Admin không có đăng ký nên luôn là "reset".
        private string ChuanHoaFlow(string flow)
        {
            if (PortalResolver.TuHost(Request) == PortalResolver.Admin) return "reset";
            return flow == "reset" ? "reset" : "register";
        }

        // Giá trị purpose lưu trong bảng Otps
        private string MucDich(string flow)
        {
            return flow == "reset" ? "reset_password" : "register";
        }

        // Lấy tài khoản đang xác thực từ Session. Không hợp lệ thì trả về null.
        private Account LayTaiKhoan(string flow)
        {
            object idDaLuu;
            string vaiTroCanCo;

            if (flow == "reset")
            {
                idDaLuu = Session["ForgotAccountId"];
                // Vai trò do HOST quyết định, không tin dữ liệu client gửi lên
                vaiTroCanCo = (PortalResolver.TuHost(Request) == PortalResolver.Admin) ? "admin" : "user";
            }
            else
            {
                idDaLuu = Session["RegisterAccountId"];
                vaiTroCanCo = "user";
            }

            if (idDaLuu == null) return null;

            Account acc = accountService.TimTheoId(System.Convert.ToInt64(idDaLuu));
            if (acc == null || acc.Role != vaiTroCanCo) return null;

            return acc;
        }

        // Không có phiên xác thực thì đưa về bước đầu của luồng
        private ActionResult VeBuocDau(string flow)
        {
            TempData.Remove("Success"); // phiên không hợp lệ thì bỏ thông báo cũ

            if (flow == "reset")
            {
                return RedirectToAction("Email", "ForgotPassword");
            }

            return RedirectToAction("Index", "Register", new { area = "Store" });
        }

        // Gán dữ liệu cho view Otp/Index (kèm số giây còn lại để view đếm ngược)
        private void ChuanBiView(string flow, Account acc)
        {
            int giayHetHan;
            int giayChoGuiLai;
            otpService.LayThoiGianConLai(acc.AccountId, MucDich(flow), out giayHetHan, out giayChoGuiLai);

            ViewBag.Flow = flow;
            ViewBag.Email = acc.Email;
            ViewBag.GiayHetHan = giayHetHan;
            ViewBag.GiayChoGuiLai = giayChoGuiLai;
        }

        // ---------- Các action ----------

        // GET /Auth/Otp?flow=register  hoặc  /Auth/Otp?flow=reset
        [HttpGet]
        public ActionResult Index(string flow)
        {
            flow = ChuanHoaFlow(flow);

            Account acc = LayTaiKhoan(flow);
            if (acc == null) return VeBuocDau(flow);

            ChuanBiView(flow, acc);
            return View();
        }

        // POST /Auth/Otp/Verify: kiểm tra mã người dùng nhập
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Verify(string flow, string otpCode)
        {
            flow = ChuanHoaFlow(flow);

            Account acc = LayTaiKhoan(flow);
            if (acc == null) return VeBuocDau(flow);

            List<string> loi = new List<string>();
            string ma = (otpCode ?? "").Trim();

            if (ma == "")
            {
                loi.Add("Vui lòng nhập mã OTP.");
            }
            else if (!Regex.IsMatch(ma, @"^\d{6}$"))
            {
                loi.Add("Mã OTP phải gồm đúng 6 chữ số.");
            }
            else
            {
                string ketQua = otpService.XacMinh(acc.AccountId, MucDich(flow), ma);
                if (ketQua != null) loi.Add(ketQua);
            }

            if (loi.Count > 0)
            {
                ChuanBiView(flow, acc);
                ViewBag.Loi = loi;
                return View("Index");
            }

            // OTP đúng: đánh dấu đã xác minh rồi sang bước tiếp theo
            if (flow == "reset")
            {
                Session["ForgotVerified"] = true;
                return RedirectToAction("Password", "ForgotPassword");
            }

            Session["RegisterVerified"] = true;
            return RedirectToAction("Password", "Register", new { area = "Store" });
        }

        // POST /Auth/Otp/Resend: gửi lại mã mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Resend(string flow)
        {
            flow = ChuanHoaFlow(flow);

            Account acc = LayTaiKhoan(flow);
            if (acc == null) return VeBuocDau(flow);

            string loiGui = otpService.TaoVaGui(acc, MucDich(flow));
            if (loiGui != null)
            {
                ChuanBiView(flow, acc);
                ViewBag.Loi = new List<string> { loiGui };
                return View("Index");
            }

            TempData["Success"] = "Đã gửi mã OTP mới. Vui lòng kiểm tra email.";
            return RedirectToAction("Index", new { flow = flow });
        }
    }
}