using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public class StoreProductService
    {
        private const int SO_DANH_MUC_TRANG_CHU = 8;

        public List<CategoryItemViewModel> LayDanhMucGoc()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Categories
                    .Where(c => c.ParentId == null)
                    .OrderBy(c => c.CategoryName)
                    .Take(SO_DANH_MUC_TRANG_CHU)
                    .Select(c => new CategoryItemViewModel
                    {
                        CategoryId = c.CategoryId,
                        CategoryName = c.CategoryName
                    })
                    .ToList();
            }
        }

        public string LayTenDanhMuc(long categoryId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Categories
                    .Where(c => c.CategoryId == categoryId)
                    .Select(c => c.CategoryName)
                    .FirstOrDefault();
            }
        }

        public List<ProductCardViewModel> LaySanPhamCongKhai(
            long? categoryId,
            string tuKhoa,
            int soLuong)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var query = db.Products.Where(p => p.Status == "active");

                if (categoryId != null)
                {
                    long id = categoryId.Value;

                    List<long> dsId = db.Categories
                        .Where(c => c.ParentId == id)
                        .Select(c => c.CategoryId)
                        .ToList();

                    dsId.Add(id);
                    query = query.Where(p => dsId.Contains(p.CategoryId));
                }

                if (!string.IsNullOrWhiteSpace(tuKhoa))
                {
                    query = query.Where(p =>
                        p.ProductName.Contains(tuKhoa)
                        || p.Brand.Contains(tuKhoa));
                }

                return query
                    .OrderByDescending(p => p.PublishedAt)
                    .ThenByDescending(p => p.ProductId)
                    .Take(soLuong)
                    .Select(p => new ProductCardViewModel
                    {
                        ProductId = p.ProductId,
                        ProductName = p.ProductName,
                        Brand = p.Brand,
                        CategoryName = p.Category.CategoryName,
                        Price = p.Price,
                        DiscountPercent = p.DiscountPercent,
                        DiscountStartDate = p.DiscountStartDate,
                        DiscountEndDate = p.DiscountEndDate,
                        ImageUrl = p.ImageUrl,
                        SoldCount = p.SoldCount,
                        RatingAvg = p.RatingAvg,
                        RatingCount = p.RatingCount,
                        VariantCount = p.ProductVariants.Count(),
                        HasVariants = p.ProductVariants.Any(),
                        HetHang = p.ProductVariants.Any()
                            ? !p.ProductVariants.Any(v => v.StockQuantity > 0)
                            : p.StockQuantity <= 0
                    })
                    .ToList();
            }
        }

        public List<ProductCardViewModel> LaySanPhamBanChay(int soLuong)
        {
            if (soLuong < 1)
            {
                soLuong = 8;
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Products
                    .Where(p => p.Status == "active")
                    .OrderByDescending(p => p.SoldCount)
                    .ThenByDescending(p => p.PublishedAt)
                    .Take(soLuong)
                    .Select(p => new ProductCardViewModel
                    {
                        ProductId = p.ProductId,
                        CategoryId = p.CategoryId,
                        ProductName = p.ProductName,
                        Brand = p.Brand,
                        CategoryName = p.Category.CategoryName,
                        Price = p.Price,
                        DiscountPercent = p.DiscountPercent,
                        DiscountStartDate = p.DiscountStartDate,
                        DiscountEndDate = p.DiscountEndDate,
                        ImageUrl = p.ImageUrl,
                        SoldCount = p.SoldCount,
                        RatingAvg = p.RatingAvg,
                        RatingCount = p.RatingCount,
                        VariantCount = p.ProductVariants.Count(),
                        HasVariants = p.ProductVariants.Any(),
                        HetHang = p.ProductVariants.Any()
                            ? !p.ProductVariants.Any(v => v.StockQuantity > 0)
                            : p.StockQuantity <= 0
                    })
                    .ToList();
            }
        }

        public ProductDetailViewModel LayChiTietSanPham(long productId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var product = db.Products
                    .Include(p => p.Category)
                    .Include(p => p.ProductImages)
                    .Include(p => p.ProductVariants)
                    .FirstOrDefault(p =>
                        p.ProductId == productId
                        && p.Status == "active");

                if (product == null)
                    return null;

                string parentCategoryName = null;
                long? parentCategoryId = null;

                if (product.Category != null && product.Category.ParentId.HasValue)
                {
                    parentCategoryId = product.Category.ParentId.Value;

                    parentCategoryName = db.Categories
                        .Where(c => c.CategoryId == parentCategoryId.Value)
                        .Select(c => c.CategoryName)
                        .FirstOrDefault();
                }

                var variants = product.ProductVariants
                    .OrderBy(v => v.VariantName)
                    .Select(v => new ProductVariantDetailViewModel
                    {
                        VariantId = v.VariantId,
                        VariantName = v.VariantName,
                        Price = v.Price,
                        DiscountPercent = product.DiscountPercent,
                        DiscountStartDate = product.DiscountStartDate,
                        DiscountEndDate = product.DiscountEndDate,
                        StockQuantity = v.StockQuantity,
                        ImageUrl = v.ImageUrl
                    })
                    .ToList();

                var gallery = new List<ProductDetailImageViewModel>();

                if (!string.IsNullOrWhiteSpace(product.ImageUrl))
                {
                    gallery.Add(new ProductDetailImageViewModel
                    {
                        ImageUrl = product.ImageUrl,
                        AltText = product.ProductName
                    });
                }

                foreach (var image in product.ProductImages.OrderBy(i => i.SortOrder))
                {
                    if (!string.IsNullOrWhiteSpace(image.ImageUrl)
                        && !gallery.Any(x => x.ImageUrl == image.ImageUrl))
                    {
                        gallery.Add(new ProductDetailImageViewModel
                        {
                            ImageUrl = image.ImageUrl,
                            AltText = product.ProductName
                        });
                    }
                }

                foreach (var variant in variants)
                {
                    if (!string.IsNullOrWhiteSpace(variant.ImageUrl)
                        && !gallery.Any(x => x.ImageUrl == variant.ImageUrl))
                    {
                        gallery.Add(new ProductDetailImageViewModel
                        {
                            ImageUrl = variant.ImageUrl,
                            VariantId = variant.VariantId,
                            AltText = product.ProductName + " - " + variant.VariantName
                        });
                    }
                }

                var relatedProducts = db.Products
                    .Where(p => p.CategoryId == product.CategoryId
                        && p.ProductId != product.ProductId
                        && p.Status == "active")
                    .OrderByDescending(p => p.SoldCount)
                    .ThenByDescending(p => p.PublishedAt)
                    .Take(4)
                    .Select(p => new ProductCardViewModel
                    {
                        ProductId = p.ProductId,
                        ProductName = p.ProductName,
                        Brand = p.Brand,
                        CategoryName = p.Category.CategoryName,
                        Price = p.Price,
                        DiscountPercent = p.DiscountPercent,
                        DiscountStartDate = p.DiscountStartDate,
                        DiscountEndDate = p.DiscountEndDate,
                        ImageUrl = p.ImageUrl,
                        SoldCount = p.SoldCount,
                        RatingAvg = p.RatingAvg,
                        RatingCount = p.RatingCount,
                        VariantCount = p.ProductVariants.Count(),
                        HasVariants = p.ProductVariants.Any(),
                        HetHang = p.ProductVariants.Any()
                            ? !p.ProductVariants.Any(v => v.StockQuantity > 0)
                            : p.StockQuantity <= 0
                    })
                    .ToList();

                return new ProductDetailViewModel
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    Description = product.Description,
                    Brand = product.Brand,
                    CategoryId = product.CategoryId,
                    ParentCategoryId = parentCategoryId,
                    CategoryName = product.Category == null
                        ? null
                        : product.Category.CategoryName,
                    ParentCategoryName = parentCategoryName,
                    Price = product.Price,
                    DiscountPercent = product.DiscountPercent,
                    DiscountStartDate = product.DiscountStartDate,
                    DiscountEndDate = product.DiscountEndDate,
                    RatingAvg = product.RatingAvg,
                    RatingCount = product.RatingCount,
                    SoldCount = product.SoldCount,
                    StockQuantity = product.StockQuantity,
                    WeightGram = product.WeightGram,
                    ImageUrl = product.ImageUrl,
                    GalleryImages = gallery,
                    Variants = variants,
                    RelatedProducts = relatedProducts
                };
            }
        }

        public StoreCartProductInfo LayThongTinThemGio(
            long productId,
            long? variantId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var product = db.Products
                    .Include(p => p.ProductVariants)
                    .FirstOrDefault(p =>
                        p.ProductId == productId
                        && p.Status == "active");

                if (product == null)
                    return null;

                bool hasVariants = product.ProductVariants.Any();

                if (hasVariants && !variantId.HasValue)
                {
                    return new StoreCartProductInfo
                    {
                        HasVariants = true,
                        ProductId = product.ProductId
                    };
                }

                if (!hasVariants && variantId.HasValue)
                    return null;

                if (hasVariants)
                {
                    var variant = product.ProductVariants
                        .FirstOrDefault(v => v.VariantId == variantId.Value);

                    if (variant == null)
                        return null;

                    return new StoreCartProductInfo
                    {
                        ProductId = product.ProductId,
                        RatingAvg = product.RatingAvg,
                        RatingCount = product.RatingCount,
                        ProductName = product.ProductName,
                        Brand = product.Brand,
                        ImageUrl = string.IsNullOrWhiteSpace(variant.ImageUrl)
                            ? product.ImageUrl
                            : variant.ImageUrl,
                        HasVariants = true,
                        VariantId = variant.VariantId,
                        VariantName = variant.VariantName,
                        Price = product.GetFinalPrice(variant.Price),
                        OriginalPrice = variant.Price,
                        DiscountPercent = product.DiscountPercent,
                        IsDiscountActive = product.IsDiscountActive,
                        StockQuantity = variant.StockQuantity
                    };
                }

                return new StoreCartProductInfo
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    Brand = product.Brand,
                    ImageUrl = product.ImageUrl,
                    HasVariants = false,
                    Price = product.FinalPrice,
                    OriginalPrice = product.Price,
                    DiscountPercent = product.DiscountPercent,
                    IsDiscountActive = product.IsDiscountActive,
                    StockQuantity = product.StockQuantity
                };
            }
        }

        // Đọc các dòng đã có trong giỏ, kể cả khi sản phẩm bị ẩn/hết hàng.
        // LayThongTinThemGio vẫn chỉ trả sản phẩm đang bán để chặn thêm mới.
        public StoreCartProductInfo LayThongTinGioHang(
            long productId,
            long? variantId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var product = db.Products
                    .Include(p => p.ProductVariants)
                    .FirstOrDefault(p => p.ProductId == productId);

                if (product == null)
                    return null;

                bool hasVariants = product.ProductVariants.Any();
                bool isActive = string.Equals(
                    product.Status,
                    "active",
                    System.StringComparison.OrdinalIgnoreCase);

                if (hasVariants)
                {
                    if (!variantId.HasValue)
                        return null;

                    var variant = product.ProductVariants.FirstOrDefault(v =>
                        v.VariantId == variantId.Value);
                    if (variant == null)
                        return null;

                    return new StoreCartProductInfo
                    {
                        ProductId = product.ProductId,
                        RatingAvg = product.RatingAvg,
                        RatingCount = product.RatingCount,
                        ProductName = product.ProductName,
                        Brand = product.Brand,
                        ImageUrl = string.IsNullOrWhiteSpace(variant.ImageUrl)
                            ? product.ImageUrl
                            : variant.ImageUrl,
                        HasVariants = true,
                        VariantId = variant.VariantId,
                        VariantName = variant.VariantName,
                        Price = product.GetFinalPrice(variant.Price),
                        OriginalPrice = variant.Price,
                        DiscountPercent = product.DiscountPercent,
                        IsDiscountActive = product.IsDiscountActive,
                        StockQuantity = System.Math.Min(
                            product.StockQuantity,
                            variant.StockQuantity),
                        IsActive = isActive
                    };
                }

                if (variantId.HasValue)
                    return null;

                return new StoreCartProductInfo
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    Brand = product.Brand,
                    ImageUrl = product.ImageUrl,
                    HasVariants = false,
                    Price = product.FinalPrice,
                    OriginalPrice = product.Price,
                    DiscountPercent = product.DiscountPercent,
                    IsDiscountActive = product.IsDiscountActive,
                    StockQuantity = product.StockQuantity,
                    IsActive = isActive
                };
            }
        }
    }
}
