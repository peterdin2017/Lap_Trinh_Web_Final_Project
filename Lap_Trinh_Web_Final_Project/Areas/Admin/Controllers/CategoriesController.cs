using System;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class CategoriesController : Controller
    {
        private readonly CategoryService categoryService = new CategoryService();

        [HttpGet]
        public ActionResult Index()
        {
            return View(categoryService.LayDanhSach());
        }

        [HttpGet]
        public ActionResult Create()
        {
            var vm = new CategoryCreateViewModel
            {
                ParentOptions = categoryService.LayDanhMucGocSelect()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(CategoryCreateViewModel vm)
        {
            if (vm == null) return new HttpStatusCodeResult(400);

            if (vm.ParentId.HasValue && !categoryService.LaDanhMucGoc(vm.ParentId.Value))
                ModelState.AddModelError("ParentId", "Danh mục cha không hợp lệ.");

            if (ModelState.IsValid && categoryService.TrungTen(vm.CategoryName, vm.ParentId))
                ModelState.AddModelError("CategoryName", "Tên danh mục đã tồn tại trong cùng cấp.");

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = "Dữ liệu chưa hợp lệ. Vui lòng kiểm tra lại.";
                vm.ParentOptions = categoryService.LayDanhMucGocSelect();
                return View(vm);
            }

            try
            {
                categoryService.Tao(vm.CategoryName, vm.ParentId);
                TempData["Success"] = "Đã thêm danh mục \"" + vm.CategoryName.Trim() + "\".";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                ViewBag.ErrorMessage = "Không thể lưu danh mục. Vui lòng thử lại.";
                vm.ParentOptions = categoryService.LayDanhMucGocSelect();
                return View(vm);
            }
        }

        [HttpGet]
        public ActionResult Edit(long id)
        {
            CategoryEditViewModel vm = categoryService.LayThongTinSua(id);
            if (vm == null) return HttpNotFound();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(CategoryEditViewModel vm)
        {
            if (vm == null) return new HttpStatusCodeResult(400);

            if (ModelState.IsValid && !categoryService.ChaHopLe(vm.CategoryId, vm.ParentId))
                ModelState.AddModelError("ParentId", "Danh mục cha không hợp lệ hoặc có thể tạo vòng lặp.");

            if (ModelState.IsValid
                && categoryService.TrungTen(vm.CategoryName, vm.ParentId, vm.CategoryId))
                ModelState.AddModelError("CategoryName", "Tên danh mục đã tồn tại trong cùng cấp.");

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = "Dữ liệu chưa hợp lệ. Vui lòng kiểm tra lại.";
                CategoryEditViewModel fresh = categoryService.LayThongTinSua(vm.CategoryId);
                if (fresh == null) return HttpNotFound();
                vm.CanChangeParent = fresh.CanChangeParent;
                vm.ParentOptions = fresh.ParentOptions;
                return View(vm);
            }

            try
            {
                if (!categoryService.CapNhat(vm.CategoryId, vm.CategoryName, vm.ParentId))
                    return HttpNotFound();

                TempData["Success"] = "Đã cập nhật danh mục \"" + vm.CategoryName.Trim() + "\".";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                ViewBag.ErrorMessage = "Không thể cập nhật danh mục. Vui lòng thử lại.";
                CategoryEditViewModel fresh = categoryService.LayThongTinSua(vm.CategoryId);
                if (fresh == null) return HttpNotFound();
                vm.CanChangeParent = fresh.CanChangeParent;
                vm.ParentOptions = fresh.ParentOptions;
                return View(vm);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(long id)
        {
            try
            {
                CategoryDeleteResult result = categoryService.Xoa(id);
                switch (result)
                {
                    case CategoryDeleteResult.Deleted:
                        TempData["Success"] = "Đã xóa danh mục.";
                        break;
                    case CategoryDeleteResult.HasChildren:
                        TempData["Warning"] = "Không thể xóa: danh mục vẫn còn danh mục con.";
                        break;
                    case CategoryDeleteResult.HasProducts:
                        TempData["Warning"] = "Không thể xóa: vẫn còn sản phẩm đang dùng danh mục này.";
                        break;
                    default:
                        TempData["Error"] = "Không tìm thấy danh mục cần xóa.";
                        break;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["Error"] = "Không thể xóa danh mục. Hãy kiểm tra các dữ liệu liên quan.";
            }

            return RedirectToAction("Index");
        }
    }
}
