using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public class BrandService
    {
        private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");
        private static readonly CompareInfo ViCompare = ViCulture.CompareInfo;

        public BrandsIndexViewModel LayDuLieuTrangChu()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Product> products = db.Products.AsNoTracking().ToList();
                Dictionary<long, string> categoryNames = db.Categories
                    .AsNoTracking()
                    .ToDictionary(c => c.CategoryId, c => c.CategoryName);

                HashSet<long> usedProductIds = new HashSet<long>(
                    db.OrderDetails.Select(od => od.ProductId)
                    .Union(db.CartItems.Select(ci => ci.ProductId))
                    .ToList());

                List<Product> brandedProducts = products
                    .Where(p => !string.IsNullOrWhiteSpace(p.Brand))
                    .ToList();

                int unbrandedCount = products.Count - brandedProducts.Count;

                // Gộp các tên thương hiệu không phân biệt hoa/thường để thống kê chuẩn xác
                var brandGroups = brandedProducts
                    .GroupBy(p => p.Brand.Trim().ToLower(ViCulture))
                    .Select(g =>
                    {
                        List<Product> list = g.ToList();
                        string canonicalName = list
                            .GroupBy(x => x.Brand.Trim())
                            .OrderByDescending(cg => cg.Count())
                            .First()
                            .Key;

                        string sampleImg = list
                            .Select(x => x.ImageUrl)
                            .FirstOrDefault(u => !string.IsNullOrWhiteSpace(u));

                        return new BrandListItem
                        {
                            BrandName = canonicalName,
                            SampleImageUrl = sampleImg,
                            ProductCount = list.Count,
                            ActiveProductCount = list.Count(x => x.Status == "active"),
                            TotalStock = list.Sum(x => x.StockQuantity),
                            OutOfStockCount = list.Count(x => x.StockQuantity <= 0),
                            MinPrice = list.Min(x => x.Price),
                            MaxPrice = list.Max(x => x.Price),
                            HasOrdersOrCarts = list.Any(x => usedProductIds.Contains(x.ProductId))
                        };
                    })
                    .OrderBy(b => b.BrandName)
                    .ToList();

                List<BrandProductSelectItem> productOptions = products
                    .OrderBy(p => string.IsNullOrWhiteSpace(p.Brand) ? 0 : 1)
                    .ThenByDescending(p => p.ProductId)
                    .Select(p =>
                    {
                        string catName;
                        categoryNames.TryGetValue(p.CategoryId, out catName);
                        return new BrandProductSelectItem
                        {
                            ProductId = p.ProductId,
                            ProductName = p.ProductName,
                            CurrentBrand = string.IsNullOrWhiteSpace(p.Brand) ? null : p.Brand.Trim(),
                            CategoryName = catName ?? string.Empty,
                            Status = p.Status
                        };
                    })
                    .ToList();

                return new BrandsIndexViewModel
                {
                    TotalBrands = brandGroups.Count,
                    BrandedProductCount = brandedProducts.Count,
                    UnbrandedProductCount = unbrandedCount,
                    Brands = brandGroups,
                    AllProducts = productOptions
                };
            }
        }

        public string DoiTenThuongHieu(string oldBrand, string newBrand, out int affectedCount)
        {
            affectedCount = 0;
            string cleanOld = (oldBrand ?? string.Empty).Trim();
            string cleanNew = (newBrand ?? string.Empty).Trim();

            if (cleanOld.Length == 0)
            {
                return "Không xác định được thương hiệu cần đổi tên.";
            }

            if (cleanNew.Length == 0)
            {
                return "Vui lòng nhập tên thương hiệu mới.";
            }

            if (cleanNew.Length > 100)
            {
                return "Tên thương hiệu tối đa 100 ký tự.";
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Product> candidates = db.Products
                    .Where(p => p.Brand != null && p.Brand != "")
                    .ToList()
                    .Where(p => ViCompare.Compare(p.Brand.Trim(), cleanOld, CompareOptions.IgnoreCase) == 0)
                    .ToList();

                if (candidates.Count == 0)
                {
                    return "Không tìm thấy sản phẩm nào thuộc thương hiệu \"" + cleanOld + "\".";
                }

                DateTime now = DateTime.Now;
                foreach (Product product in candidates)
                {
                    product.Brand = cleanNew;
                    product.UpdatedAt = now;
                }

                db.SaveChanges();
                affectedCount = candidates.Count;
                return null;
            }
        }

        public string GanThuongHieuChoSanPham(string brandName, List<long> productIds, out int affectedCount)
        {
            affectedCount = 0;
            string cleanBrand = (brandName ?? string.Empty).Trim();

            if (cleanBrand.Length == 0)
            {
                return "Vui lòng nhập tên thương hiệu.";
            }

            if (cleanBrand.Length > 100)
            {
                return "Tên thương hiệu tối đa 100 ký tự.";
            }

            List<long> ids = (productIds ?? new List<long>()).Where(id => id > 0).Distinct().ToList();
            if (ids.Count == 0)
            {
                return "Vui lòng chọn ít nhất một sản phẩm để gán thương hiệu.";
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Product> targets = db.Products
                    .Where(p => ids.Contains(p.ProductId))
                    .ToList();

                if (targets.Count == 0)
                {
                    return "Không tìm thấy sản phẩm đã chọn.";
                }

                DateTime now = DateTime.Now;
                foreach (Product product in targets)
                {
                    product.Brand = cleanBrand;
                    product.UpdatedAt = now;
                }

                db.SaveChanges();
                affectedCount = targets.Count;
                return null;
            }
        }

        public string GoThuongHieu(string brandName, out int affectedCount)
        {
            affectedCount = 0;
            string cleanBrand = (brandName ?? string.Empty).Trim();

            if (cleanBrand.Length == 0)
            {
                return "Tên thương hiệu không hợp lệ.";
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Product> targets = db.Products
                    .Where(p => p.Brand != null && p.Brand != "")
                    .ToList()
                    .Where(p => ViCompare.Compare(p.Brand.Trim(), cleanBrand, CompareOptions.IgnoreCase) == 0)
                    .ToList();

                if (targets.Count == 0)
                {
                    return "Không tìm thấy thương hiệu \"" + cleanBrand + "\".";
                }

                List<long> targetIds = targets.Select(t => t.ProductId).ToList();

                int inOrders = db.OrderDetails.Count(od => targetIds.Contains(od.ProductId));
                if (inOrders > 0)
                {
                    return "Không thể xóa/gỡ thương hiệu \"" + cleanBrand + "\" vì có sản phẩm đã phát sinh trong đơn hàng. Hãy dùng chức năng Đổi tên nếu cần chuẩn hóa.";
                }

                int inCarts = db.CartItems.Count(ci => targetIds.Contains(ci.ProductId));
                if (inCarts > 0)
                {
                    return "Không thể xóa/gỡ thương hiệu \"" + cleanBrand + "\" vì có sản phẩm đang nằm trong giỏ hàng của khách.";
                }

                int activeCount = targets.Count(t => t.Status == "active");
                if (activeCount > 0)
                {
                    return string.Format(
                        "Không thể gỡ thương hiệu \"{0}\" vì đang có {1} sản phẩm mở bán trên Store. Hãy chuyển các sản phẩm đó sang Ẩn/Nháp trước hoặc dùng Đổi tên thương hiệu.",
                        cleanBrand,
                        activeCount);
                }

                DateTime now = DateTime.Now;
                foreach (Product product in targets)
                {
                    product.Brand = null;
                    product.UpdatedAt = now;
                }

                db.SaveChanges();
                affectedCount = targets.Count;
                return null;
            }
        }
    }
}
