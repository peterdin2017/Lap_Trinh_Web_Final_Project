using System;
using System.Collections.Generic;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels
{
    public class VoucherViewModel
    {
        public long VoucherId
        {
            get; set;
        }
        public string Code
        {
            get; set;
        }
        public string Title
        {
            get; set;
        }
        public string DiscountType
        {
            get; set;
        }
        public decimal DiscountValue
        {
            get; set;
        }
        public decimal? MaxDiscountAmount
        {
            get; set;
        }
        public decimal MinOrderAmount
        {
            get; set;
        }
        public int UsageLimit
        {
            get; set;
        }
        public int UsedCount
        {
            get; set;
        }
        public DateTime StartDate
        {
            get; set;
        }
        public DateTime EndDate
        {
            get; set;
        }
        public string Status
        {
            get; set;
        }
        public bool IsSaved
        {
            get; set;
        }
        public bool IsUsed
        {
            get; set;
        }
        public DateTime? SavedAt
        {
            get; set;
        }
        public decimal DiscountAmount
        {
            get; set;
        }
        public bool IsUsable
        {
            get; set;
        }
        public int UsagePercent
        {
            get
            {
                return UsageLimit <= 0 ? 0 : Math.Min(100, (int)Math.Round(UsedCount * 100m / UsageLimit));
            }
        }
        public string DiscountLabel
        {
            get
            {
                return string.Equals(DiscountType, "PERCENT", StringComparison.OrdinalIgnoreCase)
                    ? "Giảm " + DiscountValue.ToString("0.##") + "%" + (MaxDiscountAmount.HasValue ? " tối đa " + MaxDiscountAmount.Value.ToString("N0") + "đ" : string.Empty)
                    : "Giảm " + DiscountValue.ToString("N0") + "đ";
            }
        }
    }

    public class VoucherWalletViewModel
    {
        public string Tab
        {
            get; set;
        }
        public IList<VoucherViewModel> Vouchers
        {
            get; set;
        }
    }
}
