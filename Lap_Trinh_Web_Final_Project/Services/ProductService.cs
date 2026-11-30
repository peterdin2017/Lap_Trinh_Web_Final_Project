using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public class ProductService
    {
        public List<SelectListItem> LayDanhMucSelect()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Category> categories = db.Categories.ToList();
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

        private string DuongDan(
            Category category,
            Dictionary<long, Category> theoId)
        {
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
                return (
                    from p in db.Products
                    join c in db.Categories
                        on p.CategoryId equals c.CategoryId
                    orderby p.ProductId descending
                    select new ProductListItem
                    {
                        ProductId = p.ProductId,
                        ProductName = p.ProductName,
                        CategoryName = c.CategoryName,
                        Brand = p.Brand,
                        Price = p.Price,
                        StockQuantity = p.StockQuantity,
                        Status = p.Status,
                        ImageUrl = p.ImageUrl,
                        VariantCount = db.ProductVariants.Count(
                            v => v.ProductId == p.ProductId)
                    })
                    .ToList();
            }
        }

        public ProductEditViewModel LayThongTinSua(long productId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Product product = db.Products
                    .SingleOrDefault(p => p.ProductId == productId);

                if (product == null)
                {
                    return null;
                }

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

                    Variants = db.ProductVariants
                        .Where(v => v.ProductId == productId)
                        .OrderBy(v => v.VariantId)
                        .Select(v => new ProductVariantEditInput
                        {
                            VariantId = v.VariantId,
                            VariantName = v.VariantName,
                            Price = v.Price,
                            StockQuantity = v.StockQuantity,
                            CurrentImageUrl = v.ImageUrl
                        })
                        .ToList()
                };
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

                    decimal price = vm.Price.Value;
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

                    List<System.Web.HttpPostedFileBase> extraImages =
                        (vm.ExtraImages
                            ?? Enumerable.Empty<System.Web.HttpPostedFileBase>())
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

        // Cập nhật sản phẩm và biến thể trong cùng một transaction.
        // Trả về ảnh cũ cần xóa sau khi database đã cập nhật thành công.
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
            var oldImages = new List<string>();

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    Product product = db.Products
                        .SingleOrDefault(p => p.ProductId == vm.ProductId);

                    if (product == null)
                    {
                        throw new InvalidOperationException(
                            "Không tìm thấy sản phẩm.");
                    }

                    List<ProductVariant> variants = db.ProductVariants
                        .Where(v => v.ProductId == vm.ProductId)
                        .ToList();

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

                    if (vm.MainImage != null && vm.MainImage.ContentLength > 0)
                    {
                        string newMainImage = imageService.Luu(
                            vm.MainImage,
                            product.ProductId);

                        newImages.Add(newMainImage);

                        if (!string.IsNullOrWhiteSpace(product.ImageUrl))
                        {
                            oldImages.Add(product.ImageUrl);
                        }

                        product.ImageUrl = newMainImage;
                    }

                    if (vm.Status == "active" && product.PublishedAt == null)
                    {
                        product.PublishedAt = now;
                    }

                    List<ProductVariantEditInput> inputs = vm.Variants
                        ?? new List<ProductVariantEditInput>();

                    var names = new HashSet<string>(
                        StringComparer.OrdinalIgnoreCase);

                    foreach (ProductVariantEditInput input in inputs)
                    {
                        if (input == null)
                        {
                            continue;
                        }

                        if (input.IsDeleted)
                        {
                            if (input.VariantId.HasValue)
                            {
                                ProductVariant deleted = variants
                                    .FirstOrDefault(v =>
                                        v.VariantId == input.VariantId.Value);

                                if (deleted == null)
                                {
                                    throw new InvalidOperationException(
                                        "Biến thể không thuộc sản phẩm này.");
                                }

                                if (!string.IsNullOrWhiteSpace(deleted.ImageUrl))
                                {
                                    oldImages.Add(deleted.ImageUrl);
                                }

                                db.ProductVariants.Remove(deleted);
                                variants.Remove(deleted);
                            }

                            continue;
                        }

                        bool emptyNewRow = !input.VariantId.HasValue
                            && string.IsNullOrWhiteSpace(input.VariantName)
                            && !input.Price.HasValue
                            && !input.StockQuantity.HasValue
                            && (input.Image == null
                                || input.Image.ContentLength == 0);

                        if (emptyNewRow)
                        {
                            continue;
                        }

                        string variantName =
                            (input.VariantName ?? string.Empty).Trim();

                        if (variantName.Length == 0)
                        {
                            throw new InvalidOperationException(
                                "Tên biến thể không được để trống.");
                        }

                        if (!input.Price.HasValue || input.Price.Value < 0)
                        {
                            throw new InvalidOperationException(
                                "Giá biến thể phải từ 0 trở lên.");
                        }

                        if (!input.StockQuantity.HasValue
                            || input.StockQuantity.Value < 0)
                        {
                            throw new InvalidOperationException(
                                "Tồn kho biến thể phải từ 0 trở lên.");
                        }

                        if (!names.Add(variantName))
                        {
                            throw new InvalidOperationException(
                                "Tên biến thể không được trùng nhau.");
                        }

                        ProductVariant variant;

                        if (input.VariantId.HasValue)
                        {
                            variant = variants.FirstOrDefault(v =>
                                v.VariantId == input.VariantId.Value);

                            if (variant == null)
                            {
                                throw new InvalidOperationException(
                                    "Biến thể không thuộc sản phẩm này.");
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
                            variants.Add(variant);
                        }

                        if (input.Image != null && input.Image.ContentLength > 0)
                        {
                            string newVariantImage = imageService.Luu(
                                input.Image,
                                product.ProductId);

                            newImages.Add(newVariantImage);

                            if (!string.IsNullOrWhiteSpace(variant.ImageUrl))
                            {
                                oldImages.Add(variant.ImageUrl);
                            }

                            variant.ImageUrl = newVariantImage;
                        }
                    }

                    if (variants.Count > 0)
                    {
                        product.Price = variants.Min(v => v.Price);
                        product.StockQuantity =
                            variants.Sum(v => v.StockQuantity);
                    }
                    else
                    {
                        if (!vm.Price.HasValue || vm.Price.Value < 0)
                        {
                            throw new InvalidOperationException(
                                "Giá sản phẩm phải từ 0 trở lên.");
                        }

                        if (!vm.StockQuantity.HasValue
                            || vm.StockQuantity.Value < 0)
                        {
                            throw new InvalidOperationException(
                                "Tồn kho sản phẩm phải từ 0 trở lên.");
                        }

                        product.Price = vm.Price.Value;
                        product.StockQuantity = vm.StockQuantity.Value;
                    }

                    product.UpdatedAt = now;

                    db.SaveChanges();
                    transaction.Commit();

                    return oldImages;
                }
                catch
                {
                    transaction.Rollback();
                    imageService.Xoa(newImages);
                    throw;
                }
            }
        }

        public List<string> Xoa(long productId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            using (var transaction = db.Database.BeginTransaction())
            {
                Product product = db.Products
                    .SingleOrDefault(p => p.ProductId == productId);

                if (product == null)
                {
                    return null;
                }

                var images = new List<string>();

                if (!string.IsNullOrWhiteSpace(product.ImageUrl))
                {
                    images.Add(product.ImageUrl);
                }

                images.AddRange(
                    db.ProductImages
                        .Where(image => image.ProductId == productId)
                        .Select(image => image.ImageUrl)
                        .ToList());

                images.AddRange(
                    db.ProductVariants
                        .Where(variant => variant.ProductId == productId)
                        .Select(variant => variant.ImageUrl)
                        .Where(url => url != null)
                        .ToList());

                db.ProductImages.RemoveRange(
                    db.ProductImages.Where(image =>
                        image.ProductId == productId));

                db.ProductVariants.RemoveRange(
                    db.ProductVariants.Where(variant =>
                        variant.ProductId == productId));

                db.Products.Remove(product);
                db.SaveChanges();
                transaction.Commit();

                return images;
            }
        }
    }
}