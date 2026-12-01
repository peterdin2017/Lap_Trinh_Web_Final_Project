using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels
{
    public class CheckoutItemRequest
    {
        public long ProductId { get; set; }
        public long? VariantId { get; set; }
        public int Quantity { get; set; }
    }

    public class CheckoutLineViewModel
    {
        public long ProductId { get; set; }
        public string ProductName { get; set; }
        public long? VariantId { get; set; }
        public string VariantName { get; set; }
        public string ImageUrl { get; set; }
        public decimal UnitPrice { get; set; }
        public int StockQuantity { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal => UnitPrice * Quantity;
    }

    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận.")]
        [StringLength(120)]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
        [StringLength(20)]
        public string PhoneNumber { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng.")]
        [StringLength(300)]
        public string ShippingAddress { get; set; }

        [StringLength(500)]
        public string Note { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")]
        public string PaymentMethod { get; set; } = "COD";

        public List<CheckoutLineViewModel> Items { get; set; } = new List<CheckoutLineViewModel>();

        public decimal Subtotal => Items != null ? Items.Sum(x => x.LineTotal) : 0m;
        public decimal ShippingFee { get; set; } = 0m;
        public decimal TotalAmount => Subtotal + ShippingFee;
    }

    public class OrderSuccessViewModel
    {
        public string OrderCode { get; set; }
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string ShippingAddress { get; set; }
        public string PaymentMethod { get; set; }
        public decimal TotalAmount { get; set; }
    }
}