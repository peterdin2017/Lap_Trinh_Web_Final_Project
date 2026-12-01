using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels.Account
{
    public class AccountAddressViewModel
    {
        public long AddressId
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
        [StringLength(100)]
        public string ReceiverName
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [StringLength(15)]
        public string Phone
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ cụ thể.")]
        [StringLength(255)]
        public string StreetAddress
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập tỉnh/thành phố.")]
        [StringLength(100)]
        public string Province
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập quận/huyện.")]
        [StringLength(100)]
        public string District
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập phường/xã.")]
        [StringLength(100)]
        public string Ward
        {
            get; set;
        }

        public bool IsDefault
        {
            get; set;
        }

        public string FullAddress
        {
            get
            {
                return string.Join(", ", new[]
                {
                    StreetAddress,
                    Ward,
                    District,
                    Province
                });
            }
        }
    }

    public class AccountAddressesViewModel
    {
        public List<AccountAddressViewModel> Addresses
        {
            get; set;
        }
            = new List<AccountAddressViewModel>();
    }
}