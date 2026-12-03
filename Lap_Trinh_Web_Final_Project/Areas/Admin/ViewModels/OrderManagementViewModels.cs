using System;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels
{
    public class AdminOrdersViewModel
    {
        public string Search
        {
            get; set;
        }
        public string Status
        {
            get; set;
        }
        public DateTime? FromDate
        {
            get; set;
        }
        public DateTime? ToDate
        {
            get; set;
        }
        public int Page
        {
            get; set;
        }
        public int PageSize
        {
            get; set;
        }
        public int TotalCount
        {
            get; set;
        }
        public int TotalPages
        {
            get; set;
        }
        public int PendingCount
        {
            get; set;
        }
        public IDictionary<string, int> StatusCounts
        {
            get; set;
        }
        public IList<AdminOrderCardViewModel> Orders
        {
            get; set;
        }
    }

    public class AdminOrderCardViewModel
    {
        public long OrderId
        {
            get; set;
        }
        public string OrderCode
        {
            get; set;
        }
        public DateTime CreatedAt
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
        public string PaymentMethodText
        {
            get; set;
        }
        public string PaymentStatus
        {
            get; set;
        }
        public string PaymentStatusText
        {
            get; set;
        }
        public string OrderStatus
        {
            get; set;
        }
        public string OrderStatusText
        {
            get; set;
        }
        public string OrderStatusCss
        {
            get; set;
        }
        public string Note
        {
            get; set;
        }
        public string CancellationReason
        {
            get; set;
        }
        public string CancelReason
        {
            get; set;
        }
        public string CancelledBy
        {
            get; set;
        }
        public DateTime? CancelledAt
        {
            get; set;
        }
        public decimal TotalAmount
        {
            get; set;
        }
        public IList<AdminOrderItemViewModel> Items
        {
            get; set;
        }
    }

    public class AdminOrderItemViewModel
    {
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
        public decimal LineTotal
        {
            get; set;
        }
    }
}
