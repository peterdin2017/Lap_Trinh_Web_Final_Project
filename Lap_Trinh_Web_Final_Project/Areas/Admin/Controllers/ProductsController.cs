using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class ProductsController : Controller
    {
        private const int TOI_DA_ANH_PHU = 8;
        private const int TOI_DA_BIEN_THE = 20;

        private readonly ProductService productService = new ProductService();
        private readonly ImageService imageService = new ImageService();

        [HttpGet]
        public ActionResult Index()
        {
            return View(productService.LayDanhSach());
        }

        [HttpGet]
        public ActionResult Create()
        {
            var vm = new ProductCreateViewModel();
            NapDuLieuForm(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ProductCreateViewModel vm, string submitAction)
        {
            if (vm == null)
            {
                return new HttpStatusCodeResult(400);
            }

            if (vm.Variants == null)
            {
                vm.Variants = new List<VariantInput>();
            }

            KiemTraDanhMuc(vm);
            KiemTraAnh(vm);
            KiemTraBienThe(vm);

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage =
                    "Thông tin chưa hợp lệ. Hãy kiểm tra các trường được đánh dấu.";
                return TraLaiForm(vm);
            }

            string status = submitAction == "publish"
                ? "active"
                : (vm.Status == "hidden" ? "hidden" : "draft");

            try
            {
                // ProductService tạo sản phẩm trước để lấy ProductId,
                // sau đó lưu ảnh WEBP theo ProductId.
                productService.Tao(vm, status, imageService);

                TempData["Success"] = status == "active"
                    ? "Đã tạo và xuất bản sản phẩm."
                    : "Đã lưu sản phẩm vào bản nháp.";

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                ViewBag.ErrorMessage =
                    "Không thể lưu sản phẩm. Hãy kiểm tra dữ liệu và thử lại.";
                return TraLaiForm(vm);
            }
        }

        [HttpGet]
        public ActionResult Edit(long id)
        {
            ProductEditViewModel vm = productService.LayThongTinSua(id);

            if (vm == null)
            {
                return HttpNotFound();
            }

            NapDuLieuForm(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(ProductEditViewModel vm)
        {
            if (vm == null)
            {
                return new HttpStatusCodeResult(400);
            }

            if (vm.Variants == null)
            {
                vm.Variants = new List<ProductVariantEditInput>();
            }

            if (!productService.TonTaiDanhMuc(vm.CategoryId))
            {
                ModelState.AddModelError(
                    "CategoryId",
                    "Danh mục không tồn tại.");
            }

            string imageError = imageService.KiemTra(vm.MainImage);
            if (imageError != null)
            {
                ModelState.AddModelError("MainImage", imageError);
            }

            KiemTraBienTheEdit(vm);

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage =
                    "Thông tin chưa hợp lệ. Hãy kiểm tra lại các trường.";
                NapDuLieuForm(vm);
                return View(vm);
            }

            try
            {
                // Service lưu ảnh mới theo ProductId, cập nhật database,
                // rồi trả về các ảnh cũ cần dọn.
                List<string> anhCu = productService.CapNhat(vm, imageService);
                imageService.Xoa(anhCu);

                TempData["Success"] = "Đã cập nhật sản phẩm.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                ViewBag.ErrorMessage =
                    "Không thể cập nhật sản phẩm. Hãy thử lại.";
                NapDuLieuForm(vm);
                return View(vm);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangeStatus(long id, string status)
        {
            if (status != "active"
                && status != "draft"
                && status != "hidden")
            {
                return new HttpStatusCodeResult(400);
            }

            try
            {
                if (!productService.DoiTrangThai(id, status))
                {
                    return HttpNotFound();
                }

                TempData["Success"] = "Đã cập nhật trạng thái sản phẩm.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["Error"] = "Không thể cập nhật trạng thái sản phẩm.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(long id)
        {
            try
            {
                List<string> images = productService.Xoa(id);

                if (images == null)
                {
                    return HttpNotFound();
                }

                imageService.Xoa(images);
                TempData["Success"] = "Đã xóa sản phẩm.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["Error"] =
                    "Không thể xóa sản phẩm. Hãy kiểm tra dữ liệu liên quan.";
            }

            return RedirectToAction("Index");
        }

        private void NapDuLieuForm(ProductCreateViewModel vm)
        {
            vm.Categories = productService.LayDanhMucSelect();
            vm.Brands = productService.LayThuongHieu();
        }

        private void NapDuLieuForm(ProductEditViewModel vm)
        {
            vm.Categories = productService.LayDanhMucSelect();
            vm.Brands = productService.LayThuongHieu();
        }

        private ActionResult TraLaiForm(ProductCreateViewModel vm)
        {
            NapDuLieuForm(vm);
            return View("Create", vm);
        }

        private static bool CoFile(HttpPostedFileBase file)
        {
            return file != null && file.ContentLength > 0;
        }

        private void KiemTraDanhMuc(ProductCreateViewModel vm)
        {
            if (vm.CategoryId.HasValue
                && !productService.TonTaiDanhMuc(vm.CategoryId.Value))
            {
                ModelState.AddModelError(
                    "CategoryId",
                    "Danh mục không tồn tại.");
            }
        }

        private void KiemTraAnh(ProductCreateViewModel vm)
        {
            string error = imageService.KiemTra(vm.MainImage);

            if (error != null)
            {
                ModelState.AddModelError("MainImage", error);
            }

            List<HttpPostedFileBase> extras =
                (vm.ExtraImages ?? Enumerable.Empty<HttpPostedFileBase>())
                .Where(CoFile)
                .ToList();

            if (extras.Count > TOI_DA_ANH_PHU)
            {
                ModelState.AddModelError(
                    "ExtraImages",
                    "Tối đa " + TOI_DA_ANH_PHU + " ảnh phụ.");
            }

            for (int i = 0; i < extras.Count; i++)
            {
                error = imageService.KiemTra(extras[i]);

                if (error != null)
                {
                    ModelState.AddModelError("ExtraImages", error);
                    break;
                }
            }
        }

        private void KiemTraBienThe(ProductCreateViewModel vm)
        {
            var names = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            int count = 0;

            for (int i = 0; i < vm.Variants.Count; i++)
            {
                VariantInput variant = vm.Variants[i];

                if (variant == null || variant.TrongRong())
                {
                    continue;
                }

                string key = "Variants[" + i + "]";

                if (++count > TOI_DA_BIEN_THE)
                {
                    ModelState.AddModelError(
                        "Variants",
                        "Tối đa " + TOI_DA_BIEN_THE + " biến thể.");
                    break;
                }

                string name = (variant.VariantName ?? string.Empty).Trim();

                if (name.Length == 0)
                {
                    ModelState.AddModelError(
                        key + ".VariantName",
                        "Nhập tên biến thể.");
                }
                else if (name.Length > 100)
                {
                    ModelState.AddModelError(
                        key + ".VariantName",
                        "Tên biến thể tối đa 100 ký tự.");
                }
                else if (!names.Add(name))
                {
                    ModelState.AddModelError(
                        key + ".VariantName",
                        "Tên biến thể bị trùng.");
                }

                if (!variant.Price.HasValue
                    || variant.Price.Value < 0
                    || variant.Price.Value > 999999999999m)
                {
                    ModelState.AddModelError(
                        key + ".Price",
                        "Giá phải từ 0 trở lên.");
                }

                if (!variant.StockQuantity.HasValue
                    || variant.StockQuantity.Value < 0)
                {
                    ModelState.AddModelError(
                        key + ".StockQuantity",
                        "Tồn kho phải từ 0 trở lên.");
                }

                string imageError = imageService.KiemTra(variant.Image);
                if (imageError != null)
                {
                    ModelState.AddModelError(key + ".Image", imageError);
                }
            }
        }

        private void KiemTraBienTheEdit(ProductEditViewModel vm)
        {
            var names = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            int count = 0;

            for (int i = 0; i < vm.Variants.Count; i++)
            {
                ProductVariantEditInput variant = vm.Variants[i];

                if (variant == null || variant.IsDeleted)
                {
                    continue;
                }

                string key = "Variants[" + i + "]";

                bool dongTrong = !variant.VariantId.HasValue
                    && string.IsNullOrWhiteSpace(variant.VariantName)
                    && !variant.Price.HasValue
                    && !variant.StockQuantity.HasValue
                    && !CoFile(variant.Image);

                if (dongTrong)
                {
                    continue;
                }

                if (++count > TOI_DA_BIEN_THE)
                {
                    ModelState.AddModelError(
                        "Variants",
                        "Tối đa " + TOI_DA_BIEN_THE + " biến thể.");
                    break;
                }

                string name = (variant.VariantName ?? string.Empty).Trim();

                if (name.Length == 0)
                {
                    ModelState.AddModelError(
                        key + ".VariantName",
                        "Nhập tên biến thể.");
                }
                else if (name.Length > 100)
                {
                    ModelState.AddModelError(
                        key + ".VariantName",
                        "Tên biến thể tối đa 100 ký tự.");
                }
                else if (!names.Add(name))
                {
                    ModelState.AddModelError(
                        key + ".VariantName",
                        "Tên biến thể bị trùng.");
                }

                if (!variant.Price.HasValue
                    || variant.Price.Value < 0
                    || variant.Price.Value > 999999999999m)
                {
                    ModelState.AddModelError(
                        key + ".Price",
                        "Giá phải từ 0 trở lên.");
                }

                if (!variant.StockQuantity.HasValue
                    || variant.StockQuantity.Value < 0)
                {
                    ModelState.AddModelError(
                        key + ".StockQuantity",
                        "Tồn kho phải từ 0 trở lên.");
                }

                string imageError = imageService.KiemTra(variant.Image);
                if (imageError != null)
                {
                    ModelState.AddModelError(key + ".Image", imageError);
                }
            }
        }
    }
}