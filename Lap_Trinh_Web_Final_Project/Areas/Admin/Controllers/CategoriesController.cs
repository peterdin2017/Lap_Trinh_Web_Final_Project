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
        public ActionResult Create(long? parentId)
        {
            long? validParent = (parentId.HasValue && categoryService.LaDanhMucGoc(parentId.Value))
                ? parentId
                : null;

            var vm = new CategoryCreateViewModel
            {
                ParentId = validParent,
                ParentOptions = categoryService.LayDanhMucGocSelect(validParent)
            };
            return View(vm);
        }

        // Chỉ bind các trường nghiệp vụ, không cho người dùng gửi trường hệ thống (CategoryId, CreatedAt, UpdatedAt)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "CategoryName,ParentId")] CategoryCreateViewModel vm)
        {
            if (vm == null) return new HttpStatusCodeResult(400);

            if (vm.CategoryName != null)
            {
                vm.CategoryName = vm.CategoryName.Trim();
                if (vm.CategoryName.Length == 0)
                {
                    ModelState.AddModelError("CategoryName", "Vui lòng nhập tên danh mục.");
                }
            }

            if (vm.ParentId.HasValue && !categoryService.LaDanhMucGoc(vm.ParentId.Value))
                ModelState.AddModelError("ParentId", "Danh mục cha không hợp lệ (chỉ danh mục gốc mới có thể làm cha).");

            if (ModelState.IsValid && categoryService.TrungTen(vm.CategoryName, vm.ParentId))
                ModelState.AddModelError("CategoryName", "Tên danh mục đã tồn tại trong cùng cấp.");

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = "Dữ liệu chưa hợp lệ. Vui lòng kiểm tra lại.";
                vm.ParentOptions = categoryService.LayDanhMucGocSelect(vm.ParentId);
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
                vm.ParentOptions = categoryService.LayDanhMucGocSelect(vm.ParentId);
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
        public ActionResult Edit([Bind(Include = "CategoryId,CategoryName,ParentId")] CategoryEditViewModel vm)
        {
            if (vm == null) return new HttpStatusCodeResult(400);

            if (vm.CategoryName != null)
            {
                vm.CategoryName = vm.CategoryName.Trim();
                if (vm.CategoryName.Length == 0)
                {
                    ModelState.AddModelError("CategoryName", "Vui lòng nhập tên danh mục.");
                }
            }

            if (ModelState.IsValid && !categoryService.ChaHopLe(vm.CategoryId, vm.ParentId))
                ModelState.AddModelError("ParentId", "Danh mục cha không hợp lệ hoặc danh mục đang có danh mục con nên phải giữ ở cấp gốc.");

            if (ModelState.IsValid
                && categoryService.TrungTen(vm.CategoryName, vm.ParentId, vm.CategoryId))
                ModelState.AddModelError("CategoryName", "Tên danh mục đã tồn tại trong cùng cấp.");

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = "Dữ liệu chưa hợp lệ. Vui lòng kiểm tra lại.";
                NapLaiThongTinHeThong(vm);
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
                NapLaiThongTinHeThong(vm);
                return View(vm);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(long id)
        {
            try
            {
                CategoryDeleteInfo info = categoryService.XoaChiTiet(id);
                switch (info.Status)
                {
                    case CategoryDeleteResult.Deleted:
                        TempData["Success"] = "Đã xóa danh mục \"" + info.CategoryName + "\".";
                        break;

                    case CategoryDeleteResult.HasChildren:
                        TempData["Error"] = string.Format(
                            "Không thể xóa danh mục \"{0}\" vì đang có {1} danh mục con trực thuộc.",
                            info.CategoryName,
                            info.ChildCount);
                        break;

                    case CategoryDeleteResult.HasProducts:
                        TempData["Error"] = string.Format(
                            "Không thể xóa danh mục \"{0}\" vì đang có {1} sản phẩm sử dụng danh mục này.",
                            info.CategoryName,
                            info.ProductCount);
                        break;

                    default:
                        TempData["Error"] = "Không tìm thấy danh mục cần xóa.";
                        break;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["Error"] = "Không thể xóa danh mục vì đang có dữ liệu liên quan.";
            }

            return RedirectToAction("Index");
        }

        private void NapLaiThongTinHeThong(CategoryEditViewModel vm)
        {
            CategoryEditViewModel fresh = categoryService.LayThongTinSua(vm.CategoryId);
            if (fresh == null) return;

            vm.CanChangeParent = fresh.CanChangeParent;
            vm.ChildCount = fresh.ChildCount;
            vm.ProductCount = fresh.ProductCount;
            vm.CreatedAt = fresh.CreatedAt;
            vm.UpdatedAt = fresh.UpdatedAt;
            vm.ParentOptions = categoryService.LayDanhMucChaSelect(vm.CategoryId, vm.ParentId);
        }
    }
}
