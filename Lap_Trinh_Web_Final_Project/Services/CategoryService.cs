using System;
using System.Collections.Generic;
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

    // Danh mục được giữ tối đa hai cấp: gốc và con.
    public class CategoryService
    {
        public List<CategoryListItem> LayDanhSach()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Category> all = db.Categories.ToList();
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

                    result.Add(ToListItem(root, null, 0, children.Count, productCounts));
                    foreach (Category child in children)
                        result.Add(ToListItem(child, root.CategoryName, 1, 0, productCounts));
                }

                return result;
            }
        }

        private static CategoryListItem ToListItem(
            Category category, string parentName, int level, int childCount,
            Dictionary<long, int> productCounts)
        {
            int products;
            productCounts.TryGetValue(category.CategoryId, out products);
            return new CategoryListItem
            {
                CategoryId = category.CategoryId,
                ParentId = category.ParentId,
                CategoryName = category.CategoryName,
                ParentName = parentName,
                Cap = level,
                SoDanhMucCon = childCount,
                SoSanPham = products,
                CreatedAt = category.CreatedAt
            };
        }

        public List<SelectListItem> LayDanhMucGocSelect()
        {
            return LayDanhMucChaSelect(null);
        }

        public List<SelectListItem> LayDanhMucChaSelect(long? categoryId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Categories
                    .Where(c => c.ParentId == null && (!categoryId.HasValue || c.CategoryId != categoryId.Value))
                    .OrderBy(c => c.CategoryName)
                    .ToList()
                    .Select(c => new SelectListItem
                    {
                        Value = c.CategoryId.ToString(),
                        Text = c.CategoryName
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
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Categories.Any(c => c.ParentId == parentId
                    && c.CategoryName == cleanName
                    && (!exceptCategoryId.HasValue || c.CategoryId != exceptCategoryId.Value));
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
                Category category = db.Categories.SingleOrDefault(c => c.CategoryId == categoryId);
                if (category == null) return null;

                bool hasChildren = db.Categories.Any(c => c.ParentId == categoryId);
                var options = db.Categories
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
                    ParentOptions = options
                };
            }
        }

        public bool ChaHopLe(long categoryId, long? parentId)
        {
            if (!parentId.HasValue) return true;
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Category category = db.Categories.SingleOrDefault(c => c.CategoryId == categoryId);
                Category parent = db.Categories.SingleOrDefault(c => c.CategoryId == parentId.Value);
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

        public CategoryDeleteResult Xoa(long categoryId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                Category category = db.Categories.SingleOrDefault(c => c.CategoryId == categoryId);
                if (category == null) return CategoryDeleteResult.NotFound;
                if (db.Categories.Any(c => c.ParentId == categoryId))
                    return CategoryDeleteResult.HasChildren;
                if (db.Products.Any(p => p.CategoryId == categoryId))
                    return CategoryDeleteResult.HasProducts;

                db.Categories.Remove(category);
                db.SaveChanges();
                return CategoryDeleteResult.Deleted;
            }
        }
    }
}
