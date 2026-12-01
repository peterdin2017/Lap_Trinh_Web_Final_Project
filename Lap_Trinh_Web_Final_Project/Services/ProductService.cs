using System;
using System.Collections.Generic;
using System.Data.Entity.Infrastructure;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public enum ProductDeleteStatus
    {
        Deleted,
        NotFound,
        UsedInOrders,
        UsedInCarts
    }

    public class ProductDeleteInfo
    {
        public ProductDeleteStatus Status { get; set; }
        public string ProductName { get; set; }
        public int ReferenceCount { get; set; }
        public List<string> ImagesToDelete { get; set; } = new List<string>();
    }

    public class ProductService
    {
        public const int NGUONG_SAP_HET_HANG = 5;
        private const int TOI_DA_ANH_PHU = 8;

        private static readonly CompareInfo ViCompare = CultureInfo.GetCultureInfo("vi-VN").CompareInfo;

        public List<SelectListItem> LayDanhMucSelect()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Category> categories = db.Categories.AsNoTracking().ToList();
                Dictionary<long, Category> theoId =
                    categories.ToDictionary(c => c.CategoryId);

                return categories
                    .Select(c => new
                    {
                        c.CategoryId,
                        Ten = DuongDan(c, theoId)
                    })
                    .OrderBy(x => x.Ten)
                    .Select(x => new SelectListItem
                    {
                        Value = x.CategoryId.ToString(),
                        Text = x.Ten
                    })
                    .ToList();
            }
        }

        private static string DuongDan(
            Category category,
            Dictionary<long, Category> theoId)
        {
            if (category == null) return string.Empty;

            string result = category.CategoryName;
            int count = 0;

            while (category.ParentId != null
                && theoId.ContainsKey(category.ParentId.Value)
                && count++ < 10)
            {
                category = theoId[category.ParentId.Value];
                result = category.CategoryName + " › " + result;
            }

            return result;
        }

        public List<string> LayThuongHieu()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Products
                    .AsNoTracking()
                    .Where(p => p.Brand != null && p.Brand != "")
                    .Select(p => p.Brand)
                    .Distinct()
                    .OrderBy(brand => brand)
                    .ToList();
            }
        }

        public bool TonTaiDanhMuc(long categoryId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Categories.Any(c => c.CategoryId == categoryId);
            }
        }

        public List<ProductListItem> LayDanhSach()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Category> categories = db.Categories.AsNoTracking().ToList();
                Dictionary<long, Category> catById = categories.ToDictionary(c => c.CategoryId);

                Dictionary<long, int> variantCounts = db.ProductVariants
                    .GroupBy(v => v.ProductId)
                    .Select(g => new { ProductId = g.Key, Count = g.Count() })
                    .ToDictionary(x => x.ProductId, x => x.Count);

                HashSet<long> orderProductIds = new HashSet<long>(
                    db.OrderDetails.Select(od => od.ProductId).Distinct().ToList());
                HashSet<long> cartProductIds = new HashSet<long>(
                    db.CartItems.Select(ci => ci.ProductId).Distinct().ToList());

                List<Product> products = db.Products
                    .AsNoTracking()
                    .OrderByDescending(p => p.ProductId)
                    .ToList();

                return products.Select(p =>
                {
                    Category cat;
                    catById.TryGetValue(p.CategoryId, out cat);
                    int vCount;
                    variantCounts.TryGetValue(p.ProductId, out vCount);

                    return new ProductListItem
                    {
                        ProductId = p.ProductId,
                        CategoryId = p.CategoryId,
                        ParentCategoryId = cat != null ? cat.ParentId : null,
                        ProductName = p.ProductName,
                        CategoryName = cat != null ? cat.CategoryName : string.Empty,
                        CategoryPath = cat != null ? DuongDan(cat, catById) : string.Empty,
                        Brand = p.Brand,
                        Price = p.Price,
                        StockQuantity = p.StockQuantity,
                        Status = p.Status,
                        ImageUrl = p.ImageUrl,
                        VariantCount = vCount,
                        IsInUse = orderProductIds.Contains(p.ProductId) || cartProductIds.Contains(p.ProductId)
                    };
                }).ToList();
            }
        }

        public ProductInventoryViewModel LayDuLieuTonKho(string stockFilter)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Category> categories = db.Categories.AsNoTracking().ToList();
                Dictionary<long, Category> catById = categories.ToDictionary(c => c.CategoryId);

                List<Product> products = db.Products
                    .AsNoTracking()
                    .OrderBy(p => p.StockQuantity)
                    .ThenByDescending(p => p.ProductId)
                    .ToList();

                ILookup<long, ProductVariant> variantsByProduct = db.ProductVariants
                    .AsNoTracking()
                    .OrderBy(v => v.VariantId)
                    .ToLookup(v => v.ProductId);

                List<InventoryProductRow> rows = products.Select(p =>
                {
                    Category cat;
                    catById.TryGetValue(p.CategoryId, out cat);

                    return new InventoryProductRow
                    {
                        ProductId = p.ProductId,
                        CategoryId = p.CategoryId,
                        ParentCategoryId = cat != null ? cat.ParentId : null,
                        CategoryPath = cat != null ? DuongDan(cat, catById) : string.Empty,
                        ProductName = p.ProductName,
                        Brand = p.Brand,
                        Price = p.Price,
                        StockQuantity = p.StockQuantity,
                        Status = p.Status,
                        ImageUrl = p.ImageUrl,
                        Variants = variantsByProduct[p.ProductId]
                            .Select(v => new InventoryVariantRow
                            {
                                VariantId = v.VariantId,
                                VariantName = v.VariantName,
                                Price = v.Price,
                                StockQuantity = v.StockQuantity,
                                ImageUrl = v.ImageUrl
                            })
                            .ToList()
                    };
                }).ToList();

                string normalizedStock = (stockFilter ?? "all").Trim().ToLowerInvariant();
                if (normalizedStock != "out" && normalizedStock != "low" && normalizedStock != "in")
                {
                    normalizedStock = "all";
                }

                return new ProductInventoryViewModel
                {
                    LowStockThreshold = NGUONG_SAP_HET_HANG,
                    InitialStockFilter = normalizedStock,
                    TotalProducts = rows.Count,
                    OutOfStockCount = rows.Count(r => r.StockQuantity <= 0),
                    LowStockCount = rows.Count(r => r.StockQuantity > 0 && r.StockQuantity <= NGUONG_SAP_HET_HANG),
                    InStockCount = rows.Count(r => r.StockQuantity > NGUONG_SAP_HET_HANG),
                    Categories = categories
                        .Select(c => new { c.CategoryId, Ten = DuongDan(c, catById) })
                        .OrderBy(x => x.Ten)
                        .Select(x => new SelectListItem
                        {
                            Value = x.CategoryId.ToString(),
                            Text = x.Ten
                        })
                        .ToList(),
                    Items = rows
                };
            }
        }

        public ProductEditViewModel LayThongTinSua(long productId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Product product = db.Products
                    .AsNoTracking()
                    .SingleOrDefault(p => p.ProductId == productId);

                if (product == null)
                {
                    return null;
                }

                HashSet<long> usedVariantIds = LayVariantIdDangSuDung(db, productId);
                bool productInUse = db.OrderDetails.Any(od => od.ProductId == productId)
                    || db.CartItems.Any(ci => ci.ProductId == productId);

                return new ProductEditViewModel
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    CategoryId = product.CategoryId,
                    Brand = product.Brand,
                    Status = product.Status,
                    WeightGram = product.WeightGram,
                    Price = product.Price,
                    StockQuantity = product.StockQuantity,
                    Description = product.Description,
                    CurrentImageUrl = product.ImageUrl,
                    CreatedAt = product.CreatedAt,
                    UpdatedAt = product.UpdatedAt,
                    PublishedAt = product.PublishedAt,
                    SoldCount = product.SoldCount,
                    IsInUse = productInUse,

                    ExistingExtraImages = db.ProductImages
                        .AsNoTracking()
                        .Where(img => img.ProductId == productId)
                        .OrderBy(img => img.SortOrder)
                        .ThenBy(img => img.ImageId)
                        .Select(img => new ProductExtraImageEditInput
                        {
                            ImageId = img.ImageId,
                            ImageUrl = img.ImageUrl,
                            SortOrder = img.SortOrder,
                            IsDeleted = false
                        })
                        .ToList(),

                    Variants = db.ProductVariants
                        .AsNoTracking()
                        .Where(v => v.ProductId == productId)
                        .OrderBy(v => v.VariantId)
                        .ToList()
                        .Select(v => new ProductVariantEditInput
                        {
                            VariantId = v.VariantId,
                            VariantName = v.VariantName,
                            Price = v.Price,
                            StockQuantity = v.StockQuantity,
                            CurrentImageUrl = v.ImageUrl,
                            IsInUse = usedVariantIds.Contains(v.VariantId)
                        })
                        .ToList()
                };
            }
        }

        // Phục hồi thông tin hệ thống và đường dẫn ảnh thật từ DB khi form Edit báo lỗi trả lại View
        public void NapLaiThongTinSuaTuDb(ProductEditViewModel vm)
        {
            if (vm == null || vm.ProductId <= 0) return;

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Product product = db.Products.AsNoTracking().SingleOrDefault(p => p.ProductId == vm.ProductId);
                if (product == null) return;

                vm.CurrentImageUrl = product.ImageUrl;
                vm.CreatedAt = product.CreatedAt;
                vm.UpdatedAt = product.UpdatedAt;
                vm.PublishedAt = product.PublishedAt;
                vm.SoldCount = product.SoldCount;
                vm.IsInUse = db.OrderDetails.Any(od => od.ProductId == vm.ProductId)
                    || db.CartItems.Any(ci => ci.ProductId == vm.ProductId);

                List<ProductImage> dbImages = db.ProductImages
                    .AsNoTracking()
                    .Where(i => i.ProductId == vm.ProductId)
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.ImageId)
                    .ToList();

                Dictionary<long, ProductExtraImageEditInput> postedImgById =
                    (vm.ExistingExtraImages ?? new List<ProductExtraImageEditInput>())
                    .Where(x => x != null && x.ImageId > 0)
                    .GroupBy(x => x.ImageId)
                    .ToDictionary(g => g.Key, g => g.First());

                vm.ExistingExtraImages = dbImages
                    .Select(dbImg =>
                    {
                        ProductExtraImageEditInput posted;
                        postedImgById.TryGetValue(dbImg.ImageId, out posted);
                        return new ProductExtraImageEditInput
                        {
                            ImageId = dbImg.ImageId,
                            ImageUrl = dbImg.ImageUrl,
                            SortOrder = posted != null ? posted.SortOrder : dbImg.SortOrder,
                            IsDeleted = posted != null && posted.IsDeleted
                        };
                    })
                    .OrderBy(x => x.SortOrder)
                    .ThenBy(x => x.ImageId)
                    .ToList();

                Dictionary<long, string> dbVarImageById = db.ProductVariants
                    .AsNoTracking()
                    .Where(v => v.ProductId == vm.ProductId)
                    .ToDictionary(v => v.VariantId, v => v.ImageUrl);

                HashSet<long> usedVariantIds = LayVariantIdDangSuDung(db, vm.ProductId);
                if (vm.Variants != null)
                {
                    foreach (ProductVariantEditInput v in vm.Variants)
                    {
                        if (v != null && v.VariantId.HasValue)
                        {
                            string dbUrl;
                            if (dbVarImageById.TryGetValue(v.VariantId.Value, out dbUrl))
                            {
                                v.CurrentImageUrl = dbUrl;
                            }
                            v.IsInUse = usedVariantIds.Contains(v.VariantId.Value);
                        }
                    }
                }
            }
        }

        public string KiemTraXoaBienThe(long productId, List<ProductVariantEditInput> inputs)
        {
            if (inputs == null || inputs.Count == 0) return null;

            List<long> deletedIds = inputs
                .Where(x => x != null && x.IsDeleted && x.VariantId.HasValue)
                .Select(x => x.VariantId.Value)
                .Distinct()
                .ToList();

            if (deletedIds.Count == 0) return null;

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                HashSet<long> usedIds = LayVariantIdDangSuDung(db, productId);
                foreach (long vid in deletedIds)
                {
                    if (usedIds.Contains(vid))
                    {
                        string varName = db.ProductVariants
                            .Where(v => v.ProductId == productId && v.VariantId == vid)
                            .Select(v => v.VariantName)
                            .FirstOrDefault() ?? ("#" + vid);

                        return "Không thể xóa biến thể \"" + varName + "\" vì đang được sử dụng trong đơn hàng hoặc giỏ hàng. Hãy đặt tồn kho = 0 nếu muốn ngừng bán biến thể này.";
                    }
                }
            }

            return null;
        }

        public int DemAnhPhuConGiul(long productId, List<ProductExtraImageEditInput> postedExtraImages)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<long> dbIds = db.ProductImages
                    .Where(i => i.ProductId == productId)
                    .Select(i => i.ImageId)
                    .ToList();

                HashSet<long> deletedIds = new HashSet<long>(
                    (postedExtraImages ?? new List<ProductExtraImageEditInput>())
                    .Where(x => x != null && x.IsDeleted && x.ImageId > 0)
                    .Select(x => x.ImageId));

                return dbIds.Count(id => !deletedIds.Contains(id));
            }
        }

        public bool DoiTrangThai(long productId, string status)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Product product = db.Products
                    .SingleOrDefault(p => p.ProductId == productId);

                if (product == null)
                {
                    return false;
                }

                product.Status = status;

                if (status == "active" && product.PublishedAt == null)
                {
                    product.PublishedAt = DateTime.Now;
                }

                product.UpdatedAt = DateTime.Now;
                db.SaveChanges();

                return true;
            }
        }

        public string CapNhatTonKhoSanPham(long productId, int stockQuantity, out string productName)
        {
            productName = null;
            if (stockQuantity < 0)
            {
                return "Số lượng tồn kho phải từ 0 trở lên.";
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Product product = db.Products.SingleOrDefault(p => p.ProductId == productId);
                if (product == null)
                {
                    return "Không tìm thấy sản phẩm.";
                }

                productName = product.ProductName;

                if (db.ProductVariants.Any(v => v.ProductId == productId))
                {
                    return "Sản phẩm \"" + product.ProductName + "\" có biến thể nên tồn kho được tính tự động từ các biến thể. Hãy cập nhật tồn kho theo từng biến thể.";
                }

                product.StockQuantity = stockQuantity;
                product.UpdatedAt = DateTime.Now;
                db.SaveChanges();
                return null;
            }
        }

        public string CapNhatTonKhoBienThe(long variantId, int stockQuantity, out string summaryMessage)
        {
            summaryMessage = null;
            if (stockQuantity < 0)
            {
                return "Tồn kho biến thể phải từ 0 trở lên.";
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                ProductVariant variant = db.ProductVariants.SingleOrDefault(v => v.VariantId == variantId);
                if (variant == null)
                {
                    return "Không tìm thấy biến thể cần cập nhật.";
                }

                Product product = db.Products.SingleOrDefault(p => p.ProductId == variant.ProductId);
                if (product == null)
                {
                    return "Không tìm thấy sản phẩm của biến thể.";
                }

                DateTime now = DateTime.Now;
                variant.StockQuantity = stockQuantity;
                variant.UpdatedAt = now;
                db.SaveChanges();

                int totalStock = db.ProductVariants
                    .Where(v => v.ProductId == product.ProductId)
                    .Select(v => (int?)v.StockQuantity)
                    .Sum() ?? 0;

                product.StockQuantity = totalStock;
                product.UpdatedAt = now;
                db.SaveChanges();

                summaryMessage = string.Format(
                    "Đã cập nhật tồn kho biến thể \"{0}\" ({1}) = {2}. Tổng tồn kho sản phẩm: {3}.",
                    variant.VariantName,
                    product.ProductName,
                    stockQuantity,
                    totalStock);

                return null;
            }
        }

        // Tạo sản phẩm trước để lấy ProductId, sau đó lưu ảnh WEBP.
        public long Tao(
            ProductCreateViewModel vm,
            string status,
            ImageService imageService)
        {
            if (vm == null)
            {
                throw new ArgumentNullException(nameof(vm));
            }

            if (imageService == null)
            {
                throw new ArgumentNullException(nameof(imageService));
            }

            var savedImages = new List<string>();

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    DateTime now = DateTime.Now;

                    List<VariantInput> variants = (vm.Variants
                            ?? new List<VariantInput>())
                        .Where(v => v != null && !v.TrongRong())
                        .ToList();

                    decimal price = vm.Price ?? 0m;
                    int stock = vm.StockQuantity ?? 0;

                    if (variants.Count > 0)
                    {
                        price = variants.Min(v => v.Price.Value);
                        stock = variants.Sum(v => v.StockQuantity ?? 0);
                    }

                    var product = new Product
                    {
                        CategoryId = vm.CategoryId.Value,
                        ProductName = vm.ProductName.Trim(),
                        Description = string.IsNullOrWhiteSpace(vm.Description)
                            ? null
                            : vm.Description.Trim(),
                        Brand = string.IsNullOrWhiteSpace(vm.Brand)
                            ? null
                            : vm.Brand.Trim(),
                        Price = price,
                        StockQuantity = stock,
                        WeightGram = vm.WeightGram,
                        ImageUrl = null,
                        SoldCount = 0,
                        RatingAvg = 0,
                        RatingCount = 0,
                        Status = status,
                        PublishedAt = status == "active"
                            ? (DateTime?)now
                            : null,
                        CreatedAt = now,
                        UpdatedAt = now
                    };

                    db.Products.Add(product);
                    db.SaveChanges();

                    if (vm.MainImage != null && vm.MainImage.ContentLength > 0)
                    {
                        product.ImageUrl = imageService.Luu(
                            vm.MainImage,
                            product.ProductId);

                        savedImages.Add(product.ImageUrl);
                    }

                    List<HttpPostedFileBase> extraImages =
                        (vm.ExtraImages
                            ?? Enumerable.Empty<HttpPostedFileBase>())
                        .Where(f => f != null && f.ContentLength > 0)
                        .ToList();

                    for (int i = 0; i < extraImages.Count; i++)
                    {
                        string path = imageService.Luu(
                            extraImages[i],
                            product.ProductId);

                        savedImages.Add(path);

                        db.ProductImages.Add(new ProductImage
                        {
                            ProductId = product.ProductId,
                            ImageUrl = path,
                            SortOrder = (byte)i,
                            CreatedAt = now,
                            UpdatedAt = now
                        });
                    }

                    foreach (VariantInput input in variants)
                    {
                        string variantImageUrl = null;

                        if (input.Image != null && input.Image.ContentLength > 0)
                        {
                            variantImageUrl = imageService.Luu(
                                input.Image,
                                product.ProductId);

                            savedImages.Add(variantImageUrl);
                        }

                        db.ProductVariants.Add(new ProductVariant
                        {
                            ProductId = product.ProductId,
                            VariantName = input.VariantName.Trim(),
                            Price = input.Price.Value,
                            StockQuantity = input.StockQuantity ?? 0,
                            ImageUrl = variantImageUrl,
                            CreatedAt = now,
                            UpdatedAt = now
                        });
                    }

                    product.UpdatedAt = now;

                    db.SaveChanges();
                    transaction.Commit();

                    return product.ProductId;
                }
                catch
                {
                    transaction.Rollback();
                    imageService.Xoa(savedImages);
                    throw;
                }
            }
        }

        // Cập nhật sản phẩm, ảnh chính/ảnh phụ và biến thể trong cùng một transaction.
        // Trả về danh sách ảnh cũ không còn được tham chiếu để xóa khỏi đĩa sau khi commit.
        public List<string> CapNhat(
            ProductEditViewModel vm,
            ImageService imageService)
        {
            if (vm == null)
            {
                throw new ArgumentNullException(nameof(vm));
            }

            if (imageService == null)
            {
                throw new ArgumentNullException(nameof(imageService));
            }

            var newImages = new List<string>();
            var candidateOldImages = new List<string>();

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        Product product = db.Products
                            .SingleOrDefault(p => p.ProductId == vm.ProductId);

                        if (product == null)
                        {
                            throw new InvalidOperationException("Không tìm thấy sản phẩm.");
                        }

                        List<ProductVariant> dbVariants = db.ProductVariants
                            .Where(v => v.ProductId == vm.ProductId)
                            .ToList();

                        HashSet<long> usedVariantIds = LayVariantIdDangSuDung(db, vm.ProductId);

                        DateTime now = DateTime.Now;

                        product.ProductName = vm.ProductName.Trim();
                        product.CategoryId = vm.CategoryId;
                        product.Brand = string.IsNullOrWhiteSpace(vm.Brand)
                            ? null
                            : vm.Brand.Trim();
                        product.Status = vm.Status;
                        product.WeightGram = vm.WeightGram;
                        product.Description =
                            string.IsNullOrWhiteSpace(vm.Description)
                                ? null
                                : vm.Description.Trim();

                        // 1. Ảnh đại diện chính
                        if (vm.MainImage != null && vm.MainImage.ContentLength > 0)
                        {
                            string newMainImage = imageService.Luu(
                                vm.MainImage,
                                product.ProductId);

                            newImages.Add(newMainImage);

                            if (!string.IsNullOrWhiteSpace(product.ImageUrl))
                            {
                                candidateOldImages.Add(product.ImageUrl);
                            }

                            product.ImageUrl = newMainImage;
                        }
                        else if (vm.RemoveMainImage && !string.IsNullOrWhiteSpace(product.ImageUrl))
                        {
                            candidateOldImages.Add(product.ImageUrl);
                            product.ImageUrl = null;
                        }

                        if (vm.Status == "active" && product.PublishedAt == null)
                        {
                            product.PublishedAt = now;
                        }

                        // 2. Ảnh phụ (ProductImages): xóa ảnh được đánh dấu, sắp xếp lại thứ tự, thêm ảnh phụ mới
                        List<ProductImage> dbExtraImages = db.ProductImages
                            .Where(i => i.ProductId == vm.ProductId)
                            .OrderBy(i => i.SortOrder)
                            .ThenBy(i => i.ImageId)
                            .ToList();

                        Dictionary<long, ProductExtraImageEditInput> postedExtraById =
                            (vm.ExistingExtraImages ?? new List<ProductExtraImageEditInput>())
                            .Where(x => x != null && x.ImageId > 0)
                            .GroupBy(x => x.ImageId)
                            .ToDictionary(g => g.Key, g => g.First());

                        List<ProductImage> keptExtraImages = new List<ProductImage>();
                        foreach (ProductImage dbImg in dbExtraImages)
                        {
                            ProductExtraImageEditInput postedImg;
                            postedExtraById.TryGetValue(dbImg.ImageId, out postedImg);

                            if (postedImg != null && postedImg.IsDeleted)
                            {
                                if (!string.IsNullOrWhiteSpace(dbImg.ImageUrl))
                                {
                                    candidateOldImages.Add(dbImg.ImageUrl);
                                }
                                db.ProductImages.Remove(dbImg);
                            }
                            else
                            {
                                if (postedImg != null)
                                {
                                    int clampedOrder = Math.Max(0, Math.Min(255, postedImg.SortOrder));
                                    dbImg.SortOrder = (byte)clampedOrder;
                                }
                                keptExtraImages.Add(dbImg);
                            }
                        }

                        keptExtraImages = keptExtraImages
                            .OrderBy(i => i.SortOrder)
                            .ThenBy(i => i.ImageId)
                            .ToList();

                        List<HttpPostedFileBase> newExtraFiles =
                            (vm.ExtraImages ?? Enumerable.Empty<HttpPostedFileBase>())
                            .Where(f => f != null && f.ContentLength > 0)
                            .ToList();

                        if (keptExtraImages.Count + newExtraFiles.Count > TOI_DA_ANH_PHU)
                        {
                            throw new InvalidOperationException(
                                "Tổng số ảnh phụ tối đa là " + TOI_DA_ANH_PHU + " ảnh.");
                        }

                        byte sortCursor = 0;
                        foreach (ProductImage keptImg in keptExtraImages)
                        {
                            keptImg.SortOrder = sortCursor++;
                            keptImg.UpdatedAt = now;
                        }

                        foreach (HttpPostedFileBase extraFile in newExtraFiles)
                        {
                            string savedExtraUrl = imageService.Luu(extraFile, product.ProductId);
                            newImages.Add(savedExtraUrl);

                            db.ProductImages.Add(new ProductImage
                            {
                                ProductId = product.ProductId,
                                ImageUrl = savedExtraUrl,
                                SortOrder = sortCursor++,
                                CreatedAt = now,
                                UpdatedAt = now
                            });
                        }

                        // 3. Biến thể (ProductVariants): kiểm tra chặn xóa biến thể đang dùng, xóa trước rồi cập nhật/thêm mới
                        List<ProductVariantEditInput> inputs = vm.Variants
                            ?? new List<ProductVariantEditInput>();

                        List<ProductVariantEditInput> activeInputs = new List<ProductVariantEditInput>();
                        var seenNames = new List<string>();

                        foreach (ProductVariantEditInput input in inputs)
                        {
                            if (input == null) continue;

                            if (input.IsDeleted)
                            {
                                if (input.VariantId.HasValue)
                                {
                                    ProductVariant deleted = dbVariants
                                        .FirstOrDefault(v => v.VariantId == input.VariantId.Value);

                                    if (deleted == null)
                                    {
                                        throw new InvalidOperationException("Biến thể không thuộc sản phẩm này.");
                                    }

                                    if (usedVariantIds.Contains(deleted.VariantId))
                                    {
                                        throw new InvalidOperationException(
                                            "Không thể xóa biến thể \"" + deleted.VariantName + "\" vì đang có trong đơn hàng hoặc giỏ hàng.");
                                    }

                                    if (!string.IsNullOrWhiteSpace(deleted.ImageUrl))
                                    {
                                        candidateOldImages.Add(deleted.ImageUrl);
                                    }

                                    db.ProductVariants.Remove(deleted);
                                    dbVariants.Remove(deleted);
                                }
                                continue;
                            }

                            bool emptyNewRow = !input.VariantId.HasValue
                                && string.IsNullOrWhiteSpace(input.VariantName)
                                && !input.Price.HasValue
                                && (!input.StockQuantity.HasValue || input.StockQuantity.Value == 0)
                                && (input.Image == null || input.Image.ContentLength == 0);

                            if (emptyNewRow) continue;

                            string variantName = (input.VariantName ?? string.Empty).Trim();
                            if (variantName.Length == 0)
                            {
                                throw new InvalidOperationException("Tên biến thể không được để trống.");
                            }

                            if (!input.Price.HasValue || input.Price.Value < 0)
                            {
                                throw new InvalidOperationException("Giá biến thể phải từ 0 trở lên.");
                            }

                            if (!input.StockQuantity.HasValue || input.StockQuantity.Value < 0)
                            {
                                throw new InvalidOperationException("Tồn kho biến thể phải từ 0 trở lên.");
                            }

                            bool isDup = seenNames.Any(existing =>
                                ViCompare.Compare(existing, variantName, CompareOptions.IgnoreCase) == 0);

                            if (isDup)
                            {
                                throw new InvalidOperationException("Tên biến thể không được trùng nhau trong cùng sản phẩm.");
                            }

                            seenNames.Add(variantName);
                            activeInputs.Add(input);
                        }

                        // Lưu bước xóa biến thể trước để không đụng ràng buộc trùng tên
                        db.SaveChanges();

                        // Nếu người dùng hoán đổi tên giữa 2 biến thể cũ, đặt tên tạm trước khi gán tên cuối
                        bool needsTempRename = activeInputs
                            .Where(inp => inp.VariantId.HasValue)
                            .Any(inp =>
                            {
                                string targetName = inp.VariantName.Trim();
                                return dbVariants.Any(other =>
                                    other.VariantId != inp.VariantId.Value
                                    && ViCompare.Compare((other.VariantName ?? string.Empty).Trim(), targetName, CompareOptions.IgnoreCase) == 0);
                            });

                        if (needsTempRename)
                        {
                            foreach (ProductVariant v in dbVariants)
                            {
                                v.VariantName = "__tmp_" + v.VariantId + "_" + Guid.NewGuid().ToString("N").Substring(0, 6);
                            }
                            db.SaveChanges();
                        }

                        foreach (ProductVariantEditInput input in activeInputs)
                        {
                            string variantName = input.VariantName.Trim();
                            ProductVariant variant;

                            if (input.VariantId.HasValue)
                            {
                                variant = dbVariants.FirstOrDefault(v => v.VariantId == input.VariantId.Value);
                                if (variant == null)
                                {
                                    throw new InvalidOperationException("Biến thể không thuộc sản phẩm này.");
                                }

                                variant.VariantName = variantName;
                                variant.Price = input.Price.Value;
                                variant.StockQuantity = input.StockQuantity.Value;
                                variant.UpdatedAt = now;
                            }
                            else
                            {
                                variant = new ProductVariant
                                {
                                    ProductId = product.ProductId,
                                    VariantName = variantName,
                                    Price = input.Price.Value,
                                    StockQuantity = input.StockQuantity.Value,
                                    ImageUrl = null,
                                    CreatedAt = now,
                                    UpdatedAt = now
                                };

                                db.ProductVariants.Add(variant);
                                dbVariants.Add(variant);
                            }

                            if (input.Image != null && input.Image.ContentLength > 0)
                            {
                                string newVariantImage = imageService.Luu(
                                    input.Image,
                                    product.ProductId);

                                newImages.Add(newVariantImage);

                                if (!string.IsNullOrWhiteSpace(variant.ImageUrl))
                                {
                                    candidateOldImages.Add(variant.ImageUrl);
                                }

                                variant.ImageUrl = newVariantImage;
                            }
                        }

                        if (dbVariants.Count > 0)
                        {
                            product.Price = dbVariants.Min(v => v.Price);
                            product.StockQuantity = dbVariants.Sum(v => v.StockQuantity);
                        }
                        else
                        {
                            if (!vm.Price.HasValue || vm.Price.Value < 0)
                            {
                                throw new InvalidOperationException("Giá sản phẩm phải từ 0 trở lên.");
                            }

                            if (!vm.StockQuantity.HasValue || vm.StockQuantity.Value < 0)
                            {
                                throw new InvalidOperationException("Tồn kho sản phẩm phải từ 0 trở lên.");
                            }

                            product.Price = vm.Price.Value;
                            product.StockQuantity = vm.StockQuantity.Value;
                        }

                        product.UpdatedAt = now;

                        db.SaveChanges();
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        imageService.Xoa(newImages);
                        throw;
                    }
                }

                return LocAnhKhongConThamChieu(db, candidateOldImages);
            }
        }

        public ProductDeleteInfo XoaChiTiet(long productId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Product product = db.Products
                    .SingleOrDefault(p => p.ProductId == productId);

                if (product == null)
                {
                    return new ProductDeleteInfo { Status = ProductDeleteStatus.NotFound };
                }

                string prodName = product.ProductName;

                int orderCount = db.OrderDetails.Count(od => od.ProductId == productId);
                if (orderCount > 0)
                {
                    return new ProductDeleteInfo
                    {
                        Status = ProductDeleteStatus.UsedInOrders,
                        ProductName = prodName,
                        ReferenceCount = orderCount
                    };
                }

                int cartCount = db.CartItems.Count(ci => ci.ProductId == productId);
                if (cartCount > 0)
                {
                    return new ProductDeleteInfo
                    {
                        Status = ProductDeleteStatus.UsedInCarts,
                        ProductName = prodName,
                        ReferenceCount = cartCount
                    };
                }

                var candidateImages = new List<string>();
                if (!string.IsNullOrWhiteSpace(product.ImageUrl))
                {
                    candidateImages.Add(product.ImageUrl);
                }

                candidateImages.AddRange(
                    db.ProductImages
                        .Where(image => image.ProductId == productId)
                        .Select(image => image.ImageUrl)
                        .ToList());

                candidateImages.AddRange(
                    db.ProductVariants
                        .Where(variant => variant.ProductId == productId)
                        .Select(variant => variant.ImageUrl)
                        .Where(url => url != null)
                        .ToList());

                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        db.ProductImages.RemoveRange(
                            db.ProductImages.Where(image => image.ProductId == productId));

                        db.ProductVariants.RemoveRange(
                            db.ProductVariants.Where(variant => variant.ProductId == productId));

                        db.Products.Remove(product);
                        db.SaveChanges();
                        transaction.Commit();
                    }
                    catch (DbUpdateException)
                    {
                        transaction.Rollback();
                        return new ProductDeleteInfo
                        {
                            Status = ProductDeleteStatus.UsedInOrders,
                            ProductName = prodName,
                            ReferenceCount = 1
                        };
                    }
                }

                return new ProductDeleteInfo
                {
                    Status = ProductDeleteStatus.Deleted,
                    ProductName = prodName,
                    ImagesToDelete = LocAnhKhongConThamChieu(db, candidateImages)
                };
            }
        }

        public List<string> Xoa(long productId)
        {
            ProductDeleteInfo info = XoaChiTiet(productId);
            if (info.Status == ProductDeleteStatus.NotFound) return null;
            if (info.Status != ProductDeleteStatus.Deleted)
            {
                throw new InvalidOperationException("Sản phẩm đang được sử dụng.");
            }
            return info.ImagesToDelete;
        }

        private static HashSet<long> LayVariantIdDangSuDung(
            Lap_Trinh_Web_Final_Project_Entities db,
            long productId)
        {
            var ids = new HashSet<long>();

            List<long> inOrders = db.OrderDetails
                .Where(od => od.ProductId == productId && od.VariantId.HasValue)
                .Select(od => od.VariantId.Value)
                .Distinct()
                .ToList();

            foreach (long id in inOrders) ids.Add(id);

            List<long> inCarts = db.CartItems
                .Where(ci => ci.ProductId == productId && ci.VariantId.HasValue)
                .Select(ci => ci.VariantId.Value)
                .Distinct()
                .ToList();

            foreach (long id in inCarts) ids.Add(id);

            return ids;
        }

        // Chỉ xóa file vật lý nếu không còn sản phẩm, ảnh phụ, biến thể hay snapshot đơn hàng nào dùng chung URL đó
        private static List<string> LocAnhKhongConThamChieu(
            Lap_Trinh_Web_Final_Project_Entities db,
            IEnumerable<string> candidatePaths)
        {
            var safeToDelete = new List<string>();
            if (candidatePaths == null) return safeToDelete;

            foreach (string path in candidatePaths.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string relPath = ImageService.ChuanHoaDuongDanTuongDoi(path) ?? path.Trim();
                string slashPath = "/" + relPath.TrimStart('/');

                bool usedInProducts = db.Products.Any(p => p.ImageUrl == relPath || p.ImageUrl == slashPath);
                bool usedInExtra = !usedInProducts && db.ProductImages.Any(i => i.ImageUrl == relPath || i.ImageUrl == slashPath);
                bool usedInVariants = !usedInProducts && !usedInExtra
                    && db.ProductVariants.Any(v => v.ImageUrl == relPath || v.ImageUrl == slashPath);
                bool usedInOrderSnapshots = !usedInProducts && !usedInExtra && !usedInVariants
                    && db.OrderDetails.Any(od => od.ImageUrlSnapshot == relPath || od.ImageUrlSnapshot == slashPath);

                if (!usedInProducts && !usedInExtra && !usedInVariants && !usedInOrderSnapshots)
                {
                    safeToDelete.Add(relPath);
                }
            }

            return safeToDelete;
        }
    }
}
