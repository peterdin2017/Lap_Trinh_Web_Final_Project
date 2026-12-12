using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class ProductsController : Controller
    {
        private const int PageSize = 12;

        public ActionResult Index(
            long? categoryId,
            string brand,
            decimal? minPrice,
            decimal? maxPrice,
            bool onlyDiscount = false,
            string keyword = null,
            string sort = "featured",
            int page = 1)
        {
            if (page < 1)
            {
                page = 1;
            }

            if (minPrice.HasValue && minPrice.Value < 0)
            {
                minPrice = 0;
            }

            if (maxPrice.HasValue && maxPrice.Value < 0)
            {
                maxPrice = null;
            }

            if (minPrice.HasValue && maxPrice.HasValue && minPrice.Value > maxPrice.Value)
            {
                decimal oldMinPrice = minPrice.Value;
                minPrice = maxPrice.Value;
                maxPrice = oldMinPrice;
            }

            string safeKeyword = (keyword ?? string.Empty).Trim();
            if (safeKeyword.Length > 100)
            {
                safeKeyword = safeKeyword.Substring(0, 100);
            }
            string normalizedKeyword = safeKeyword.ToLowerInvariant();

            string safeBrand = (brand ?? string.Empty).Trim();
            if (safeBrand.Length > 80)
            {
                safeBrand = safeBrand.Substring(0, 80);
            }

            string safeSort = NormalizeSort(sort);
            ProductsIndexViewModel model = new ProductsIndexViewModel();
            model.CategoryId = categoryId;
            model.Brand = safeBrand;
            model.Keyword = safeKeyword;
            model.MinPrice = minPrice;
            model.MaxPrice = maxPrice;
            model.OnlyDiscount = onlyDiscount;
            model.Sort = safeSort;
            model.Page = page;
            model.PageSize = PageSize;

            using (Lap_Trinh_Web_Final_Project_Entities db =
                   new Lap_Trinh_Web_Final_Project_Entities())
            {
                model.Categories = db.Categories
                    .OrderBy(item => item.CategoryName)
                    .Select(item => new CategoryItemViewModel
                    {
                        CategoryId = item.CategoryId,
                        CategoryName = item.CategoryName
                    })
                    .ToList();

                List<string> availableBrands = db.Products
                    .Where(item => item.Status == "active" && item.Brand != null && item.Brand != "")
                    .Select(item => item.Brand)
                    .Distinct()
                    .OrderBy(item => item)
                    .ToList();

                string[] preferredBrands =
                {
                    "Apple", "Samsung", "Xiaomi", "OPPO", "Dell", "Asus",
                    "Lenovo", "Anker", "Logitech", "Garmin", "Sony", "JBL", "Baseus"
                };

                model.Brands = new List<string>();

                for (int brandIndex = 0; brandIndex < preferredBrands.Length; brandIndex++)
                {
                    for (int availableIndex = 0; availableIndex < availableBrands.Count; availableIndex++)
                    {
                        if (string.Equals(
                            preferredBrands[brandIndex],
                            availableBrands[availableIndex],
                            StringComparison.OrdinalIgnoreCase))
                        {
                            model.Brands.Add(availableBrands[availableIndex]);
                            break;
                        }
                    }
                }

                if (categoryId.HasValue)
                {
                    model.CategoryName = db.Categories
                        .Where(item => item.CategoryId == categoryId.Value)
                        .Select(item => item.CategoryName)
                        .FirstOrDefault();
                }

                IQueryable<Product> query = db.Products
                    .Where(item => item.Status == "active");

                if (categoryId.HasValue)
                {
                    List<long> categoryIds = GetCategoryAndChildIds(db, categoryId.Value);
                    query = query.Where(item => categoryIds.Contains(item.CategoryId));
                }

                if (!string.IsNullOrWhiteSpace(safeBrand))
                {
                    query = query.Where(item => item.Brand == safeBrand);
                }

                if (minPrice.HasValue)
                {
                    query = query.Where(item => item.Price >= minPrice.Value);
                }

                if (maxPrice.HasValue)
                {
                    query = query.Where(item => item.Price <= maxPrice.Value);
                }

                if (onlyDiscount)
                {
                    DateTime now = DateTime.Now;
                    query = query.Where(item =>
                        item.DiscountPercent > 0 &&
                        (!item.DiscountStartDate.HasValue || item.DiscountStartDate.Value <= now) &&
                        (!item.DiscountEndDate.HasValue || item.DiscountEndDate.Value >= now));
                }

                if (!string.IsNullOrWhiteSpace(safeKeyword))
                {
                    query = query.Where(item =>
                        item.ProductName.ToLower().Contains(normalizedKeyword) ||
                        (item.Brand != null && item.Brand.ToLower().Contains(normalizedKeyword)));
                }

                model.TotalCount = query.Count();
                model.TotalPages = model.TotalCount == 0
                    ? 0
                    : (int)Math.Ceiling((double)model.TotalCount / PageSize);

                if (model.TotalPages > 0 && page > model.TotalPages)
                {
                    page = model.TotalPages;
                    model.Page = page;
                }

                if (safeSort == "bestselling")
                {
                    query = query.OrderByDescending(item => item.SoldCount)
                        .ThenByDescending(item => item.PublishedAt);
                }
                else if (safeSort == "newest")
                {
                    query = query.OrderByDescending(item => item.PublishedAt)
                        .ThenByDescending(item => item.ProductId);
                }
                else if (safeSort == "price-asc")
                {
                    query = query.OrderBy(item => item.Price)
                        .ThenByDescending(item => item.PublishedAt);
                }
                else if (safeSort == "price-desc")
                {
                    query = query.OrderByDescending(item => item.Price)
                        .ThenByDescending(item => item.PublishedAt);
                }
                else
                {
                    query = query.OrderByDescending(item => item.SoldCount)
                        .ThenByDescending(item => item.PublishedAt);
                }

                int skip = (page - 1) * PageSize;
                model.Products = query
                    .Skip(skip)
                    .Take(PageSize)
                    .Select(item => new ProductCardViewModel
                    {
                        ProductId = item.ProductId,
                        CategoryId = item.CategoryId,
                        ProductName = item.ProductName,
                        Brand = item.Brand,
                        CategoryName = item.Category.CategoryName,
                        Price = item.Price,
                        DiscountPercent = item.DiscountPercent,
                        DiscountStartDate = item.DiscountStartDate,
                        DiscountEndDate = item.DiscountEndDate,
                        ImageUrl = item.ImageUrl,
                        SoldCount = item.SoldCount,
                        RatingAvg = item.RatingAvg,
                        RatingCount = item.RatingCount,
                        VariantCount = item.ProductVariants.Count(),
                        HasVariants = item.ProductVariants.Any(),
                        HetHang = item.ProductVariants.Any()
                            ? !item.ProductVariants.Any(variant => variant.StockQuantity > 0)
                            : item.StockQuantity <= 0
                    })
                    .ToList();
            }

            ViewBag.Title = "Sản phẩm";
            string requestedWith = Request.Headers["X-Requested-With"];
            if (string.Equals(requestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
            {
                return PartialView("_ProductGridPartial", model);
            }
            else
            {
                return View(model);
            }
        }

        [HttpGet]
        public ActionResult LiveSearch(string keyword)
        {
            string safeKeyword = (keyword ?? string.Empty).Trim();
            if (safeKeyword.Length > 100)
            {
                safeKeyword = safeKeyword.Substring(0, 100);
            }

            List<object> results = new List<object>();
            if (safeKeyword.Length < 2)
            {
                return Json(results, JsonRequestBehavior.AllowGet);
            }

            DateTime now = DateTime.Now;
            string normalizedKeyword = safeKeyword.ToLowerInvariant();
            using (Lap_Trinh_Web_Final_Project_Entities db =
                   new Lap_Trinh_Web_Final_Project_Entities())
            {
                var products = db.Products
                    .Where(item => item.Status == "active" &&
                        (item.ProductName.ToLower().Contains(normalizedKeyword) ||
                         (item.Brand != null && item.Brand.ToLower().Contains(normalizedKeyword))))
                    .OrderByDescending(item => item.ProductVariants.Any()
                        ? item.ProductVariants.Any(variant => variant.StockQuantity > 0)
                        : item.StockQuantity > 0)
                    .ThenByDescending(item => item.SoldCount)
                    .Take(6)
                    .Select(item => new
                    {
                        item.ProductId,
                        item.ProductName,
                        item.Brand,
                        item.ImageUrl,
                        item.Price,
                        item.DiscountPercent,
                        item.DiscountStartDate,
                        item.DiscountEndDate,
                        item.StockQuantity,
                        VariantStock = item.ProductVariants
                            .Select(variant => (int?)variant.StockQuantity)
                            .Sum()
                    })
                    .ToList();

                for (int i = 0; i < products.Count; i++)
                {
                    bool isDiscountActive = products[i].DiscountPercent > 0 &&
                        (!products[i].DiscountStartDate.HasValue || products[i].DiscountStartDate.Value <= now) &&
                        (!products[i].DiscountEndDate.HasValue || products[i].DiscountEndDate.Value >= now);

                    decimal finalPrice = products[i].Price;
                    if (isDiscountActive)
                    {
                        finalPrice = Math.Round(
                            products[i].Price * (100 - products[i].DiscountPercent) / 100m,
                            0,
                            MidpointRounding.AwayFromZero);
                    }

                    int stockQuantity = products[i].VariantStock.HasValue
                        ? products[i].VariantStock.Value
                        : products[i].StockQuantity;

                    string imageUrl = products[i].ImageUrl ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(imageUrl) &&
                        !imageUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                        !imageUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        imageUrl = Url.Content("~/" + imageUrl.TrimStart('~', '/', '\\'));
                    }

                    results.Add(new
                    {
                        productId = products[i].ProductId,
                        productName = products[i].ProductName,
                        brand = products[i].Brand,
                        imageUrl = imageUrl,
                        price = finalPrice,
                        originalPrice = products[i].Price,
                        discountPercent = products[i].DiscountPercent,
                        isDiscountActive = isDiscountActive,
                        stockQuantity = stockQuantity
                    });
                }
            }

            return Json(results, JsonRequestBehavior.AllowGet);
        }

        private List<long> GetCategoryAndChildIds(
            Lap_Trinh_Web_Final_Project_Entities db,
            long rootCategoryId)
        {
            List<long> categoryIds = new List<long>();
            categoryIds.Add(rootCategoryId);

            for (int i = 0; i < categoryIds.Count; i++)
            {
                long parentId = categoryIds[i];
                List<long> childIds = db.Categories
                    .Where(item => item.ParentId == parentId)
                    .Select(item => item.CategoryId)
                    .ToList();

                for (int childIndex = 0; childIndex < childIds.Count; childIndex++)
                {
                    if (!categoryIds.Contains(childIds[childIndex]))
                    {
                        categoryIds.Add(childIds[childIndex]);
                    }
                }
            }

            return categoryIds;
        }

        private string NormalizeSort(string sort)
        {
            if (string.Equals(sort, "bestselling", StringComparison.OrdinalIgnoreCase))
            {
                return "bestselling";
            }

            if (string.Equals(sort, "newest", StringComparison.OrdinalIgnoreCase))
            {
                return "newest";
            }

            if (string.Equals(sort, "price-asc", StringComparison.OrdinalIgnoreCase))
            {
                return "price-asc";
            }

            if (string.Equals(sort, "price-desc", StringComparison.OrdinalIgnoreCase))
            {
                return "price-desc";
            }

            return "featured";
        }
    }
}
