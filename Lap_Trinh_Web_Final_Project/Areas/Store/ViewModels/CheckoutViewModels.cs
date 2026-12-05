using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels
{
    public class CheckoutLineViewModel
    {
        public long ProductId
        {
            get; set;
        }
        public long? VariantId
        {
            get; set;
        }
        public string ProductName
        {
            get; set;
        }
        public string VariantName
        {
            get; set;
        }
        public string ImageUrl
        {
            get; set;
        }
        public decimal UnitPrice
        {
            get; set;
        }
        public decimal OriginalUnitPrice
        {
            get; set;
        }
        public int DiscountPercent
        {
            get; set;
        }
        public int Quantity
        {
            get; set;
        }
        public int AvailableStock
        {
            get; set;
        }

        public decimal LineTotal
        {
            get
            {
                return UnitPrice * Quantity;
            }
        }
    }

    public class CheckoutAddressViewModel
    {
        public long AddressId
        {
            get; set;
        }
        public string ReceiverName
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
        public string Province
        {
            get; set;
        }
        public string District
        {
            get; set;
        }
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
                var parts = new List<string>();

                if (!string.IsNullOrWhiteSpace(StreetAddress))
                    parts.Add(StreetAddress.Trim());

                if (!string.IsNullOrWhiteSpace(Ward))
                    parts.Add(Ward.Trim());

                if (!string.IsNullOrWhiteSpace(District))
                    parts.Add(District.Trim());

                if (!string.IsNullOrWhiteSpace(Province))
                    parts.Add(Province.Trim());

                return string.Join(", ", parts);
            }
        }
    }

    public class QuickAddAddressViewModel
    {
        public string ReceiverName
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
        public string Province
        {
            get; set;
        }
        public string District
        {
            get; set;
        }
        public string Ward
        {
            get; set;
        }
    }

    public class CheckoutViewModel
    {
        public string Source
        {
            get; set;
        }
        public string VoucherCode
        {
            get; set;
        }
        public long? VoucherId
        {
            get; set;
        }
        public List<VoucherViewModel> SavedVouchers { get; set; } = new List<VoucherViewModel>();
        public string SelectedItems
        {
            get; set;
        }
        public long? BuyNowProductId
        {
            get; set;
        }
        public long? BuyNowVariantId
        {
            get; set;
        }
        public int BuyNowQuantity
        {
            get; set;
        }
        public long? SelectedAddressId
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận.")]
        [StringLength(100)]
        public string ReceiverName
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [StringLength(20)]
        public string ReceiverPhone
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

        // Controller ghép các trường địa chỉ này trước khi lưu đơn.
        [StringLength(500)]
        public string ShippingAddress
        {
            get; set;
        }

        [StringLength(1000)]
        public string Note
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")]
        public string PaymentMethod
        {
            get; set;
        }

        public List<CheckoutAddressViewModel> SavedAddresses
        {
            get; set;
        }
            = new List<CheckoutAddressViewModel>();

        public List<CheckoutLineViewModel> Items
        {
            get; set;
        }
            = new List<CheckoutLineViewModel>();

        public decimal Subtotal
        {
            get; set;
        }
        public decimal ShippingFee
        {
            get; set;
        }
        public decimal DiscountAmount
        {
            get; set;
        }

        public decimal TotalAmount
        {
            get
            {
                return Subtotal + ShippingFee - DiscountAmount;
            }
        }

        public string ErrorMessage
        {
            get; set;
        }
    }

    public class CheckoutSuccessViewModel
    {
        public long OrderId
        {
            get; set;
        }
        public string OrderCode
        {
            get; set;
        }
        public string ReceiverName
        {
            get; set;
        }
        public string ReceiverPhone
        {
            get; set;
        }
        public string ShippingAddress
        {
            get; set;
        }
        public string PaymentMethod
        {
            get; set;
        }
        public string PaymentStatus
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

        public List<CheckoutLineViewModel> Items
        {
            get; set;
        }
            = new List<CheckoutLineViewModel>();
    }
}
