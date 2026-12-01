using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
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
        [StringLength(120, ErrorMessage = "Họ tên tối đa 120 ký tự.")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [RegularExpression(@"^(0|\+84)[0-9]{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ (VD: 0901234567).")]
        [StringLength(20)]
        public string PhoneNumber { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng.")]
        [StringLength(300, ErrorMessage = "Địa chỉ giao hàng tối đa 300 ký tự.")]
        public string ShippingAddress { get; set; }

        [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
        public string Note { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")]
        public string PaymentMethod { get; set; } = "COD";

        public List<CheckoutLineViewModel> Items { get; set; } = new List<CheckoutLineViewModel>();

        public decimal Subtotal => Items != null ? Items.Sum(x => x.LineTotal) : 0m;
        public decimal ShippingFee { get; set; } = 0m;
        public decimal TotalAmount => Subtotal + ShippingFee;
    }

    public class OrderSuccessItemViewModel
    {
        public string ProductName { get; set; }
        public string VariantName { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class OrderSuccessViewModel
    {
        public long OrderId { get; set; }
        public string OrderCode { get; set; }
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string ShippingAddress { get; set; }
        public string PaymentMethod { get; set; }
        public string OrderStatus { get; set; }
        public decimal Subtotal { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<OrderSuccessItemViewModel> Items { get; set; } = new List<OrderSuccessItemViewModel>();
    }
}