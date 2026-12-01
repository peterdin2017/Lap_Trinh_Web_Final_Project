using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class CategoryCreateViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
        [StringLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự")]
        public string CategoryName
        {
            get; set;
        }

        public long? ParentId
        {
            get; set;
        }

        public List<SelectListItem> ParentOptions
        {
            get; set;
        }
            = new List<SelectListItem>();
    }

    public class CategoryListItem
    {
        public long CategoryId
        {
            get; set;
        }

        public long? ParentId
        {
            get; set;
        }

        public string CategoryName
        {
            get; set;
        }

        public string ParentName
        {
            get; set;
        }

        public int Cap
        {
            get; set;
        }

        public int SoDanhMucCon
        {
            get; set;
        }

        public int SoSanPham
        {
            get; set;
        }

        public int SoSanPhamCaNhanh
        {
            get; set;
        }

        public DateTime? CreatedAt
        {
            get; set;
        }

        public DateTime? UpdatedAt
        {
            get; set;
        }
    }
}
