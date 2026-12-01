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

    public class CheckoutViewModel
    {
        public string Source
        {
            get; set;
        }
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

        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận")]
        [StringLength(100)]
        public string ReceiverName
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [StringLength(20)]
        public string ReceiverPhone
        {
            get; set;
        }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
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

        [Required]
        public string PaymentMethod
        {
            get; set;
        }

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