using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class AdminUserListViewModel
    {
        public string Search
        {
            get; set;
        }
        public string Status
        {
            get; set;
        }
        public int TotalUsers
        {
            get; set;
        }
        public int ActiveUsers
        {
            get; set;
        }
        public int LockedUsers
        {
            get; set;
        }
        public IList<AdminUserRowViewModel> Users { get; set; } = new List<AdminUserRowViewModel>();
    }

    public class AdminUserRowViewModel
    {
        public long AccountId
        {
            get; set;
        }
        public string FullName
        {
            get; set;
        }
        public string Email
        {
            get; set;
        }
        public string Phone
        {
            get; set;
        }
        public DateTime CreatedAt
        {
            get; set;
        }
        public string Status
        {
            get; set;
        }
        public int OrderCount
        {
            get; set;
        }
        public decimal CompletedSpend
        {
            get; set;
        }
    }

    public class AdminUserDetailsViewModel : AdminUserRowViewModel
    {
        public IList<AdminUserAddressRowViewModel> Addresses { get; set; } = new List<AdminUserAddressRowViewModel>();
        public IList<AdminUserOrderRowViewModel> RecentOrders { get; set; } = new List<AdminUserOrderRowViewModel>();
    }

    public class AdminUserAddressRowViewModel
    {
        public string RecipientName
        {
            get; set;
        }
        public string Phone
        {
            get; set;
        }
        public string StreetAddress
        {
            get; set;
        }
        public string Ward
        {
            get; set;
        }
        public string District
        {
            get; set;
        }
        public string Province
        {
            get; set;
        }
        public bool IsDefault
        {
            get; set;
        }
    }

    public class AdminUserOrderRowViewModel
    {
        public string OrderCode
        {
            get; set;
        }
        public DateTime CreatedAt
        {
            get; set;
        }
        public string OrderStatus
        {
            get; set;
        }
        public decimal TotalAmount
        {
            get; set;
        }
    }

    public class AdminAccountListViewModel
    {
        public IList<AdminAccountRowViewModel> Admins { get; set; } = new List<AdminAccountRowViewModel>();
    }

    public class AdminAccountRowViewModel
    {
        public long AccountId
        {
            get; set;
        }
        public string FullName
        {
            get; set;
        }
        public string Email
        {
            get; set;
        }
        public string Phone
        {
            get; set;
        }
        public DateTime CreatedAt
        {
            get; set;
        }
        public string Status
        {
            get; set;
        }
        public bool IsCurrentAdmin
        {
            get; set;
        }
    }

    public class CreateAdminViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
        [StringLength(100)]
        [Display(Name = "Họ và tên quản trị viên")]
        public string FullName
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [StringLength(255)]
        [Display(Name = "Email đăng nhập")]
        public string Email
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [RegularExpression(@"^(0|\+84)(3|5|7|8|9)[0-9]{8}$", ErrorMessage = "Số điện thoại Việt Nam không hợp lệ.")]
        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string Phone
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu khởi tạo")]
        public string Password
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp.")]
        [DataType(DataType.Password)]
        [Display(Name = "Xác nhận mật khẩu")]
        public string ConfirmPassword
        {
            get; set;
        }

        [Display(Name = "Kích hoạt tài khoản ngay")]
        public bool IsActive { get; set; } = true;
    }
}
