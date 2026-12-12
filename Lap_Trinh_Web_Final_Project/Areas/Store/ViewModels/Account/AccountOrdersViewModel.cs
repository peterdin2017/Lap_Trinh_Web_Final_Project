using System;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels.Account
{
    public class AccountOrdersViewModel
    {
        public IList<AccountOrderViewModel> Orders { get; set; } = new List<AccountOrderViewModel>();
        public string SelectedStatus
        {
            get; set;
        }
        public int AllCount
        {
            get; set;
        }
        public int PendingCount
        {
            get; set;
        }
        public int ConfirmedCount
        {
            get; set;
        }
        public int ShippingCount
        {
            get; set;
        }
        public int CompletedCount
        {
            get; set;
        }
        public int CancelledCount
        {
            get; set;
        }
    }

    public class AccountOrderViewModel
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
        public DateTime? ReviewDeadline
        {
            get; set;
        }
        public string OrderStatus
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
        public string PaymentMethod
        {
            get; set;
        }
        public string PaymentStatus
        {
            get; set;
        }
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
            get; set;
        }
        public string ShippingAddress
        {
            get; set;
        }
        public string Note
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
        public IList<AccountOrderLineViewModel> Items { get; set; } = new List<AccountOrderLineViewModel>();
    }

    public class AccountOrderLineViewModel
    {
        public long ProductId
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
        public decimal OriginalPrice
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
        public bool IsReviewed
        {
            get; set;
        }
        public int? ReviewedRating
        {
            get; set;
        }
        public string ReviewedComment
        {
            get; set;
        }
    }

    public class AccountReviewStateRow
    {
        public long OrderId
        {
            get; set;
        }
        public long ProductId
        {
            get; set;
        }
        public int Rating
        {
            get; set;
        }
        public string Comment
        {
            get; set;
        }
    }

    public class OrderCancellationInfo
    {
        public long OrderId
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
    }

    public class CancelOrderModalViewModel
    {
        public bool IsAdmin
        {
            get; set;
        }
        public string PostUrl
        {
            get; set;
        }
    }

    public class AccountProfileViewModel
    {
        public string Email
        {
            get; set;
        }
        public string FullName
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
    }

    public class AccountChangePasswordViewModel
    {
        public string CurrentPassword
        {
            get; set;
        }
        public string NewPassword
        {
            get; set;
        }
        public string ConfirmPassword
        {
            get; set;
        }
    }
}
