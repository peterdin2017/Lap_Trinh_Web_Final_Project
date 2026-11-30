using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class HomeController : Controller
    {
        private readonly StoreProductService productService = new StoreProductService();

        // GET: / hoặc /?categoryId=3 hoặc /?q=ao
        public ActionResult Index(long? categoryId, string q)
        {
            string tuKhoa = (q ?? "").Trim();
            if (tuKhoa.Length > 100) tuKhoa = tuKhoa.Substring(0, 100);

            var vm = new StoreHomeViewModel
            {
                Categories = productService.LayDanhMucGoc(),
                Products = productService.LaySanPhamCongKhai(categoryId, tuKhoa, 12),
                SelectedCategoryId = categoryId,
                Keyword = tuKhoa
            };

            if (categoryId != null)
                vm.SelectedCategoryName = productService.LayTenDanhMuc(categoryId.Value);

            return View(vm);
        }

        // GET: /Home/Details/123
        public ActionResult Details(long id)
        {
            if (id <= 0)
                return HttpNotFound();

            var product = productService.LayChiTietSanPham(id);
            if (product == null)
                return HttpNotFound();

            return View(product);
        }
    }
}
