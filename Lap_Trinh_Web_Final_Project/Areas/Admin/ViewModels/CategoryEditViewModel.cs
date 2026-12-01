using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class CategoryEditViewModel
    {
        public long CategoryId
        {
            get; set;
        }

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

        public bool CanChangeParent
        {
            get; set;
        }

        public int ChildCount
        {
            get; set;
        }

        public int ProductCount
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

        public List<SelectListItem> ParentOptions
        {
            get; set;
        }
            = new List<SelectListItem>();
    }
}
