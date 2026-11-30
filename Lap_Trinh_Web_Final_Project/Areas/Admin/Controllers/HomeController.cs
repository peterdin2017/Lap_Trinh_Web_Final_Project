using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]   // bắt buộc đăng nhập admin
    public class HomeController : Controller
    {
        public ActionResult Index()
        {
            ViewBag.AdminEmail = Session["AdminEmail"];
            return View();
        }
    }
}