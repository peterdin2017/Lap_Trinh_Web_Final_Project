using System;
using System.Collections.Generic;
using System.Data.Entity.Infrastructure;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public enum CategoryDeleteResult
    {
        Deleted,
        NotFound,
        HasChildren,
        HasProducts
    }

    public class CategoryDeleteInfo
    {
        public CategoryDeleteResult Status { get; set; }
        public string CategoryName { get; set; }
        public int ChildCount { get; set; }
        public int ProductCount { get; set; }
    }

    // Danh mục được giữ tối đa hai cấp: gốc và con.
    public class CategoryService
    {
        private static readonly CompareInfo ViCompare = CultureInfo.GetCultureInfo("vi-VN").CompareInfo;

        public List<CategoryListItem> LayDanhSach()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Category> all = db.Categories.AsNoTracking().ToList();
                Dictionary<long, int> productCounts = db.Products
                    .GroupBy(p => p.CategoryId)
                    .Select(g => new { Id = g.Key, Count = g.Count() })
                    .ToDictionary(x => x.Id, x => x.Count);

                var result = new List<CategoryListItem>();
                foreach (Category root in all
                    .Where(c => c.ParentId == null)
                    .OrderBy(c => c.CategoryName))
                {
                    List<Category> children = all
                        .Where(c => c.ParentId == root.CategoryId)
                        .OrderBy(c => c.CategoryName)
                        .ToList();

                    int directRootProducts;
                    productCounts.TryGetValue(root.CategoryId, out directRootProducts);

                    int childBranchProducts = children.Sum(ch =>
                    {
                        int cnt;
                        productCounts.TryGetValue(ch.CategoryId, out cnt);
                        return cnt;
                    });

                    result.Add(ToListItem(
                        root,
                        null,
                        0,
                        children.Count,
                        directRootProducts,
                        directRootProducts + childBranchProducts));

                    foreach (Category child in children)
                    {
                        int childProducts;
                        productCounts.TryGetValue(child.CategoryId, out childProducts);
                        result.Add(ToListItem(child, root.CategoryName, 1, 0, childProducts, childProducts));
                    }
                }

                return result;
            }
        }

        private static CategoryListItem ToListItem(
            Category category,
            string parentName,
            int level,
            int childCount,
            int directProducts,
            int branchProducts)
        {
            return new CategoryListItem
            {
                CategoryId = category.CategoryId,
                ParentId = category.ParentId,
                CategoryName = category.CategoryName,
                ParentName = parentName,
                Cap = level,
                SoDanhMucCon = childCount,
                SoSanPham = directProducts,
                SoSanPhamCaNhanh = branchProducts,
                CreatedAt = category.CreatedAt,
                UpdatedAt = category.UpdatedAt
            };
        }

        public List<SelectListItem> LayDanhMucGocSelect(long? selectedParentId = null)
        {
            return LayDanhMucChaSelect(null, selectedParentId);
        }

        public List<SelectListItem> LayDanhMucChaSelect(long? excludeCategoryId, long? selectedParentId = null)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Categories
                    .AsNoTracking()
                    .Where(c => c.ParentId == null && (!excludeCategoryId.HasValue || c.CategoryId != excludeCategoryId.Value))
                    .OrderBy(c => c.CategoryName)
                    .ToList()
                    .Select(c => new SelectListItem
                    {
                        Value = c.CategoryId.ToString(),
                        Text = c.CategoryName,
                        Selected = selectedParentId.HasValue && c.CategoryId == selectedParentId.Value
                    })
                    .ToList();
            }
        }

        public bool LaDanhMucGoc(long categoryId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
                return db.Categories.Any(c => c.CategoryId == categoryId && c.ParentId == null);
        }

        public bool TrungTen(string name, long? parentId, long? exceptCategoryId = null)
        {
            string cleanName = (name ?? string.Empty).Trim();
            if (cleanName.Length == 0) return false;

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<string> siblingNames = db.Categories
                    .AsNoTracking()
                    .Where(c => c.ParentId == parentId
                        && (!exceptCategoryId.HasValue || c.CategoryId != exceptCategoryId.Value))
                    .Select(c => c.CategoryName)
                    .ToList();

                return siblingNames.Any(existing =>
                    ViCompare.Compare((existing ?? string.Empty).Trim(), cleanName, CompareOptions.IgnoreCase) == 0);
            }
        }

        public long Tao(string name, long? parentId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                DateTime now = DateTime.Now;
                var category = new Category
                {
                    ParentId = parentId,
                    CategoryName = name.Trim(),
                    CreatedAt = now,
                    UpdatedAt = now
                };
                db.Categories.Add(category);
                db.SaveChanges();
                return category.CategoryId;
            }
        }

        public CategoryEditViewModel LayThongTinSua(long categoryId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Category category = db.Categories.AsNoTracking().SingleOrDefault(c => c.CategoryId == categoryId);
                if (category == null) return null;

                int childCount = db.Categories.Count(c => c.ParentId == categoryId);
                int productCount = db.Products.Count(p => p.CategoryId == categoryId);
                bool hasChildren = childCount > 0;

                var options = db.Categories
                    .AsNoTracking()
                    .Where(c => c.ParentId == null && c.CategoryId != categoryId)
                    .OrderBy(c => c.CategoryName)
                    .ToList()
                    .Select(c => new SelectListItem
                    {
                        Value = c.CategoryId.ToString(),
                        Text = c.CategoryName,
                        Selected = category.ParentId == c.CategoryId
                    })
                    .ToList();

                return new CategoryEditViewModel
                {
                    CategoryId = category.CategoryId,
                    CategoryName = category.CategoryName,
                    ParentId = category.ParentId,
                    CanChangeParent = !hasChildren,
                    ChildCount = childCount,
                    ProductCount = productCount,
                    CreatedAt = category.CreatedAt,
                    UpdatedAt = category.UpdatedAt,
                    ParentOptions = options
                };
            }
        }

        public bool ChaHopLe(long categoryId, long? parentId)
        {
            if (!parentId.HasValue) return true;
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Category category = db.Categories.AsNoTracking().SingleOrDefault(c => c.CategoryId == categoryId);
                Category parent = db.Categories.AsNoTracking().SingleOrDefault(c => c.CategoryId == parentId.Value);
                if (category == null || parent == null) return false;
                if (categoryId == parentId.Value || parent.ParentId != null) return false;
                // Không chuyển danh mục gốc đang có con thành danh mục con (tránh cấp thứ ba).
                if (db.Categories.Any(c => c.ParentId == categoryId)) return false;
                return true;
            }
        }

        public bool CapNhat(long categoryId, string name, long? parentId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Category category = db.Categories.SingleOrDefault(c => c.CategoryId == categoryId);
                if (category == null) return false;
                category.CategoryName = name.Trim();
                category.ParentId = parentId;
                category.UpdatedAt = DateTime.Now;
                db.SaveChanges();
                return true;
            }
        }

        public CategoryDeleteInfo XoaChiTiet(long categoryId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Category category = db.Categories.SingleOrDefault(c => c.CategoryId == categoryId);
                if (category == null)
                {
                    return new CategoryDeleteInfo { Status = CategoryDeleteResult.NotFound };
                }

                string catName = category.CategoryName;
                int childCount = db.Categories.Count(c => c.ParentId == categoryId);
                if (childCount > 0)
                {
                    return new CategoryDeleteInfo
                    {
                        Status = CategoryDeleteResult.HasChildren,
                        CategoryName = catName,
                        ChildCount = childCount
                    };
                }

                int productCount = db.Products.Count(p => p.CategoryId == categoryId);
                if (productCount > 0)
                {
                    return new CategoryDeleteInfo
                    {
                        Status = CategoryDeleteResult.HasProducts,
                        CategoryName = catName,
                        ProductCount = productCount
                    };
                }

                db.Categories.Remove(category);
                try
                {
                    db.SaveChanges();
                }
                catch (DbUpdateException)
                {
                    return new CategoryDeleteInfo
                    {
                        Status = CategoryDeleteResult.HasProducts,
                        CategoryName = catName,
                        ProductCount = 1
                    };
                }

                return new CategoryDeleteInfo
                {
                    Status = CategoryDeleteResult.Deleted,
                    CategoryName = catName
                };
            }
        }

        public CategoryDeleteResult Xoa(long categoryId)
        {
            return XoaChiTiet(categoryId).Status;
        }
    }
}
