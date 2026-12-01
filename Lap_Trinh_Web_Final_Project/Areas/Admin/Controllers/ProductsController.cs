using System;
using System.Collections.Generic;
using System.Data.Entity.Validation;
using System.Globalization;
using System.IO;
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

        private static readonly CompareInfo ViCompare = CultureInfo.GetCultureInfo("vi-VN").CompareInfo;

        private readonly ProductService productService = new ProductService();
        private readonly ImageService imageService = new ImageService();

        [HttpGet]
        public ActionResult Index(long? categoryId, string stock, string brand)
        {
            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.InitialStock = stock;
            ViewBag.SelectedBrand = brand;
            ViewBag.CategoryOptions = productService.LayDanhMucSelect();
            ViewBag.Brands = productService.LayThuongHieu();
            return View(productService.LayDanhSach());
        }

        [HttpGet]
        public ActionResult Brands()
        {
            return RedirectToAction("Index", "Brands", new { area = "Admin" });
        }

        [HttpGet]
        public ActionResult Inventory(string stock)
        {
            ProductInventoryViewModel vm = productService.LayDuLieuTonKho(stock);
            return View(vm);
        }

        [HttpGet]
        public ActionResult Create(string brand)
        {
            var vm = new ProductCreateViewModel
            {
                Brand = string.IsNullOrWhiteSpace(brand) ? null : brand.Trim()
            };
            NapDuLieuForm(vm);
            return View(vm);
        }

        // Chỉ bind các trường nghiệp vụ, không nhận trường hệ thống (ProductId, CreatedAt, UpdatedAt, SoldCount, Rating...)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(
            [Bind(Include = "ProductName,CategoryId,Brand,Status,WeightGram,Price,StockQuantity,Description,MainImage,ExtraImages,Variants")]
            ProductCreateViewModel vm,
            string submitAction)
        {
            if (vm == null)
            {
                return new HttpStatusCodeResult(400);
            }

            if (vm.Variants == null)
            {
                vm.Variants = new List<VariantInput>();
            }

            bool coBienThe = vm.Variants.Any(v => v != null && !v.TrongRong());
            if (coBienThe)
            {
                if (!vm.Price.HasValue)
                {
                    vm.Price = 0;
                    if (ModelState.ContainsKey("Price")) ModelState["Price"].Errors.Clear();
                }
                if (!vm.StockQuantity.HasValue)
                {
                    vm.StockQuantity = 0;
                    if (ModelState.ContainsKey("StockQuantity")) ModelState["StockQuantity"].Errors.Clear();
                }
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
                productService.Tao(vm, status, imageService);

                TempData["Success"] = status == "active"
                    ? "Đã tạo và xuất bản sản phẩm."
                    : "Đã lưu sản phẩm.";

                return RedirectToAction("Index");
            }
            catch (InvalidOperationException ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                return TraLaiForm(vm);
            }
            catch (InvalidDataException ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                return TraLaiForm(vm);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                ViewBag.ErrorMessage = TaoThongBaoLoiLuu(
                    "Không thể lưu sản phẩm. Hãy kiểm tra dữ liệu và thử lại.",
                    ex);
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
        public ActionResult Edit(
            [Bind(Include = "ProductId,ProductName,CategoryId,Brand,Status,WeightGram,Price,StockQuantity,Description,RemoveMainImage,MainImage,ExistingExtraImages,ExtraImages,Variants")]
            ProductEditViewModel vm)
        {
            if (vm == null)
            {
                return new HttpStatusCodeResult(400);
            }

            if (vm.Variants == null)
            {
                vm.Variants = new List<ProductVariantEditInput>();
            }

            if (vm.ExistingExtraImages == null)
            {
                vm.ExistingExtraImages = new List<ProductExtraImageEditInput>();
            }

            bool coBienTheConGiul = vm.Variants.Any(v =>
                v != null
                && !v.IsDeleted
                && (v.VariantId.HasValue
                    || !string.IsNullOrWhiteSpace(v.VariantName)
                    || v.Price.HasValue
                    || (v.StockQuantity.HasValue && v.StockQuantity.Value > 0)
                    || CoFile(v.Image)));

            if (coBienTheConGiul)
            {
                if (!vm.Price.HasValue)
                {
                    vm.Price = 0;
                    if (ModelState.ContainsKey("Price")) ModelState["Price"].Errors.Clear();
                }
                if (!vm.StockQuantity.HasValue)
                {
                    vm.StockQuantity = 0;
                    if (ModelState.ContainsKey("StockQuantity")) ModelState["StockQuantity"].Errors.Clear();
                }
            }

            if (!productService.TonTaiDanhMuc(vm.CategoryId))
            {
                ModelState.AddModelError(
                    "CategoryId",
                    "Danh mục không tồn tại.");
            }

            KiemTraAnhEdit(vm);
            KiemTraBienTheEdit(vm);

            string loiXoaBienThe = productService.KiemTraXoaBienThe(vm.ProductId, vm.Variants);
            if (loiXoaBienThe != null)
            {
                ModelState.AddModelError("Variants", loiXoaBienThe);
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = loiXoaBienThe
                    ?? "Thông tin chưa hợp lệ. Hãy kiểm tra lại các trường.";
                productService.NapLaiThongTinSuaTuDb(vm);
                NapDuLieuForm(vm);
                return View(vm);
            }

            try
            {
                List<string> anhCu = productService.CapNhat(vm, imageService);
                imageService.Xoa(anhCu);

                TempData["Success"] = "Đã cập nhật sản phẩm \"" + vm.ProductName.Trim() + "\".";
                return RedirectToAction("Index");
            }
            catch (InvalidOperationException ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                productService.NapLaiThongTinSuaTuDb(vm);
                NapDuLieuForm(vm);
                return View(vm);
            }
            catch (InvalidDataException ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                productService.NapLaiThongTinSuaTuDb(vm);
                NapDuLieuForm(vm);
                return View(vm);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                ViewBag.ErrorMessage = TaoThongBaoLoiLuu(
                    "Không thể cập nhật sản phẩm. Hãy thử lại.",
                    ex);
                productService.NapLaiThongTinSuaTuDb(vm);
                NapDuLieuForm(vm);
                return View(vm);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangeStatus(long id, string status, string returnUrl)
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

                string nhan = status == "active"
                    ? "Đang bán"
                    : (status == "hidden" ? "Ẩn" : "Bản nháp");
                TempData["Success"] = "Đã chuyển trạng thái sản phẩm sang \"" + nhan + "\".";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["Error"] = "Không thể cập nhật trạng thái sản phẩm.";
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateStock(long id, int? stockQuantity, string returnUrl)
        {
            if (!stockQuantity.HasValue || stockQuantity.Value < 0)
            {
                TempData["Error"] = "Số lượng tồn kho phải là số nguyên từ 0 trở lên.";
            }
            else
            {
                try
                {
                    string prodName;
                    string loi = productService.CapNhatTonKhoSanPham(id, stockQuantity.Value, out prodName);
                    if (loi != null)
                    {
                        TempData["Error"] = loi;
                    }
                    else
                    {
                        TempData["Success"] = string.Format(
                            "Đã cập nhật tồn kho sản phẩm \"{0}\" = {1}.",
                            prodName,
                            stockQuantity.Value);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError(ex.ToString());
                    TempData["Error"] = "Không thể cập nhật tồn kho sản phẩm.";
                }
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Inventory");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateVariantStock(long variantId, int? stockQuantity, string returnUrl)
        {
            if (!stockQuantity.HasValue || stockQuantity.Value < 0)
            {
                TempData["Error"] = "Tồn kho biến thể phải là số nguyên từ 0 trở lên.";
            }
            else
            {
                try
                {
                    string message;
                    string loi = productService.CapNhatTonKhoBienThe(variantId, stockQuantity.Value, out message);
                    if (loi != null)
                    {
                        TempData["Error"] = loi;
                    }
                    else
                    {
                        TempData["Success"] = message;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError(ex.ToString());
                    TempData["Error"] = "Không thể cập nhật tồn kho biến thể.";
                }
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Inventory");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(long id)
        {
            try
            {
                ProductDeleteInfo info = productService.XoaChiTiet(id);
                switch (info.Status)
                {
                    case ProductDeleteStatus.NotFound:
                        TempData["Error"] = "Không tìm thấy sản phẩm cần xóa.";
                        break;

                    case ProductDeleteStatus.UsedInOrders:
                        TempData["Error"] = string.Format(
                            "Không thể xóa sản phẩm \"{0}\" vì đã phát sinh trong đơn hàng ({1} dòng chi tiết đơn). Hãy chuyển trạng thái sang \"Ẩn\" để ngừng bán.",
                            info.ProductName,
                            info.ReferenceCount);
                        break;

                    case ProductDeleteStatus.UsedInCarts:
                        TempData["Error"] = string.Format(
                            "Không thể xóa sản phẩm \"{0}\" vì đang nằm trong giỏ hàng của khách ({1} mục). Hãy chuyển trạng thái sang \"Ẩn\".",
                            info.ProductName,
                            info.ReferenceCount);
                        break;

                    case ProductDeleteStatus.Deleted:
                        imageService.Xoa(info.ImagesToDelete);
                        TempData["Success"] = "Đã xóa sản phẩm \"" + info.ProductName + "\".";
                        break;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["Error"] =
                    "Không thể xóa sản phẩm vì đang có dữ liệu liên quan.";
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

        private static string TaoThongBaoLoiLuu(string macDinh, Exception ex)
        {
            if (ex == null)
            {
                return macDinh;
            }

            if (ex is DbEntityValidationException validationEx)
            {
                string chiTietValidation = string.Join("; ",
                    validationEx.EntityValidationErrors
                        .SelectMany(e => e.ValidationErrors)
                        .Select(e => e.PropertyName + ": " + e.ErrorMessage));

                if (!string.IsNullOrWhiteSpace(chiTietValidation))
                {
                    return macDinh + " (" + chiTietValidation + ")";
                }
            }

            if (ex is UnauthorizedAccessException)
            {
                return "Không có quyền ghi file ảnh vào thư mục Uploads/products. Hãy kiểm tra quyền ghi thư mục dự án.";
            }

            if (ex is IOException)
            {
                return "Không thể lưu file ảnh lên máy chủ. Hãy kiểm tra quyền ghi thư mục Uploads/products và thử lại.";
            }

            return macDinh;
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

        private void KiemTraAnhEdit(ProductEditViewModel vm)
        {
            string mainErr = imageService.KiemTra(vm.MainImage);
            if (mainErr != null)
            {
                ModelState.AddModelError("MainImage", mainErr);
            }

            List<HttpPostedFileBase> newExtras =
                (vm.ExtraImages ?? Enumerable.Empty<HttpPostedFileBase>())
                .Where(CoFile)
                .ToList();

            int keptOldCount = productService.DemAnhPhuConGiul(vm.ProductId, vm.ExistingExtraImages);
            if (keptOldCount + newExtras.Count > TOI_DA_ANH_PHU)
            {
                ModelState.AddModelError(
                    "ExtraImages",
                    string.Format(
                        "Tổng số ảnh phụ tối đa là {0} ảnh (hiện giữ {1} ảnh cũ và chọn thêm {2} ảnh mới).",
                        TOI_DA_ANH_PHU,
                        keptOldCount,
                        newExtras.Count));
            }

            for (int i = 0; i < newExtras.Count; i++)
            {
                string err = imageService.KiemTra(newExtras[i]);
                if (err != null)
                {
                    ModelState.AddModelError("ExtraImages", err);
                    break;
                }
            }
        }

        private void KiemTraBienThe(ProductCreateViewModel vm)
        {
            var seenNames = new List<string>();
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
                else if (seenNames.Any(x => ViCompare.Compare(x, name, CompareOptions.IgnoreCase) == 0))
                {
                    ModelState.AddModelError(
                        key + ".VariantName",
                        "Tên biến thể bị trùng trong cùng sản phẩm.");
                }
                else
                {
                    seenNames.Add(name);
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
            var seenNames = new List<string>();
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
                    && (!variant.StockQuantity.HasValue || variant.StockQuantity.Value == 0)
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
                else if (seenNames.Any(x => ViCompare.Compare(x, name, CompareOptions.IgnoreCase) == 0))
                {
                    ModelState.AddModelError(
                        key + ".VariantName",
                        "Tên biến thể bị trùng trong cùng sản phẩm.");
                }
                else
                {
                    seenNames.Add(name);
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
