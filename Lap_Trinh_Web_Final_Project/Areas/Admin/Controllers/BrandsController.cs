using System;
using System.Collections.Generic;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class BrandsController : Controller
    {
        private readonly BrandService brandService = new BrandService();

        // GET: /Admin/Brands
        [HttpGet]
        public ActionResult Index()
        {
            BrandsIndexViewModel vm = brandService.LayDuLieuTrangChu();
            return View(vm);
        }

        // POST: /Admin/Brands/Rename
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Rename(string oldBrand, string newBrand)
        {
            try
            {
                int count;
                string error = brandService.DoiTenThuongHieu(oldBrand, newBrand, out count);
                if (error != null)
                {
                    TempData["Error"] = error;
                }
                else
                {
                    TempData["Success"] = string.Format(
                        "Đã cập nhật thương hiệu \"{0}\" thành \"{1}\" cho {2} sản phẩm.",
                        (oldBrand ?? string.Empty).Trim(),
                        (newBrand ?? string.Empty).Trim(),
                        count);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["Error"] = "Không thể đổi tên thương hiệu. Vui lòng thử lại.";
            }

            return RedirectToAction("Index");
        }

        // POST: /Admin/Brands/Assign
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Assign(string brandName, List<long> productIds)
        {
            try
            {
                int count;
                string error = brandService.GanThuongHieuChoSanPham(brandName, productIds, out count);
                if (error != null)
                {
                    TempData["Error"] = error;
                }
                else
                {
                    TempData["Success"] = string.Format(
                        "Đã gán thương hiệu \"{0}\" cho {1} sản phẩm.",
                        (brandName ?? string.Empty).Trim(),
                        count);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["Error"] = "Không thể gán thương hiệu. Vui lòng thử lại.";
            }

            return RedirectToAction("Index");
        }

        // POST: /Admin/Brands/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Remove(string brandName)
        {
            try
            {
                int count;
                string error = brandService.GoThuongHieu(brandName, out count);
                if (error != null)
                {
                    TempData["Error"] = error;
                }
                else
                {
                    TempData["Success"] = string.Format(
                        "Đã gỡ thương hiệu \"{0}\" khỏi {1} sản phẩm.",
                        (brandName ?? string.Empty).Trim(),
                        count);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                TempData["Error"] = "Không thể gỡ thương hiệu. Vui lòng thử lại.";
            }

            return RedirectToAction("Index");
        }
    }
}
