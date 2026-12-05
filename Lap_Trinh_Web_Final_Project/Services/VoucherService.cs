using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace Lap_Trinh_Web_Final_Project.Services
{
    /// <summary>Voucher SQL is kept explicit because this project uses an EF6 Database-First EDMX.</summary>
    public static class VoucherService
    {
        public static IList<VoucherViewModel> GetPromotions(Lap_Trinh_Web_Final_Project_Entities db, long userId)
        {
            return db.Database.SqlQuery<VoucherViewModel>(@"
SELECT v.VoucherId, v.Code, v.Title, v.DiscountType, v.DiscountValue,
       v.MaxDiscountAmount, v.MinOrderAmount, v.UsageLimit, v.UsedCount,
       v.StartDate, v.EndDate, v.Status,
       CAST(CASE WHEN uv.UserVoucherId IS NULL THEN 0 ELSE 1 END AS bit) AS IsSaved,
       CAST(ISNULL(uv.IsUsed, 0) AS bit) AS IsUsed,
       uv.SavedAt
FROM dbo.Vouchers v
LEFT JOIN dbo.UserVouchers uv ON uv.VoucherId = v.VoucherId AND uv.UserId = @userId
WHERE v.Status = 'active' AND v.StartDate <= GETDATE() AND v.EndDate >= GETDATE()
  AND v.UsedCount < v.UsageLimit
ORDER BY v.EndDate, v.VoucherId DESC", new SqlParameter("@userId", userId)).ToList();
        }

        public static IList<VoucherViewModel> GetWallet(Lap_Trinh_Web_Final_Project_Entities db, long userId)
        {
            return db.Database.SqlQuery<VoucherViewModel>(@"
SELECT v.VoucherId, v.Code, v.Title, v.DiscountType, v.DiscountValue,
       v.MaxDiscountAmount, v.MinOrderAmount, v.UsageLimit, v.UsedCount,
       v.StartDate, v.EndDate, v.Status, uv.IsUsed, uv.SavedAt,
       CAST(CASE WHEN uv.IsUsed = 0 AND v.Status = 'active' AND v.StartDate <= GETDATE()
                      AND v.EndDate >= GETDATE() AND v.UsedCount < v.UsageLimit THEN 1 ELSE 0 END AS bit) AS IsUsable
FROM dbo.UserVouchers uv
INNER JOIN dbo.Vouchers v ON v.VoucherId = uv.VoucherId
WHERE uv.UserId = @userId
ORDER BY uv.SavedAt DESC", new SqlParameter("@userId", userId)).ToList();
        }

        public static VoucherViewModel FindByCode(Lap_Trinh_Web_Final_Project_Entities db, long userId, string code, decimal subtotal, bool requireSaved)
        {
            code = (code ?? string.Empty).Trim().ToUpperInvariant();
            if (code.Length == 0) throw new InvalidOperationException("Vui lòng nhập mã voucher.");
            var voucher = db.Database.SqlQuery<VoucherViewModel>(@"
SELECT TOP (1) v.VoucherId, v.Code, v.Title, v.DiscountType, v.DiscountValue,
       v.MaxDiscountAmount, v.MinOrderAmount, v.UsageLimit, v.UsedCount,
       v.StartDate, v.EndDate, v.Status,
       CAST(CASE WHEN uv.UserVoucherId IS NULL THEN 0 ELSE 1 END AS bit) AS IsSaved,
       CAST(ISNULL(uv.IsUsed, 0) AS bit) AS IsUsed, uv.SavedAt
FROM dbo.Vouchers v WITH (UPDLOCK, ROWLOCK)
LEFT JOIN dbo.UserVouchers uv ON uv.VoucherId = v.VoucherId AND uv.UserId = @userId
WHERE UPPER(v.Code) = @code", new SqlParameter("@userId", userId), new SqlParameter("@code", code)).FirstOrDefault();
            if (voucher == null) throw new InvalidOperationException("Mã voucher không tồn tại.");
            DateTime now = DateTime.Now;
            if (!string.Equals(voucher.Status, "active", StringComparison.OrdinalIgnoreCase) || voucher.StartDate > now || voucher.EndDate < now)
                throw new InvalidOperationException("Voucher chưa có hiệu lực hoặc đã hết hạn.");
            if (voucher.UsedCount >= voucher.UsageLimit) throw new InvalidOperationException("Voucher đã hết lượt sử dụng.");
            if (requireSaved && !voucher.IsSaved) throw new InvalidOperationException("Hãy lưu voucher vào ví trước khi sử dụng.");
            if (voucher.IsSaved && voucher.IsUsed) throw new InvalidOperationException("Bạn đã sử dụng voucher này rồi.");
            if (subtotal < voucher.MinOrderAmount) throw new InvalidOperationException("Đơn hàng chưa đạt giá trị tối thiểu " + voucher.MinOrderAmount.ToString("N0") + "đ.");
            decimal discount = string.Equals(voucher.DiscountType, "PERCENT", StringComparison.OrdinalIgnoreCase)
                ? subtotal * voucher.DiscountValue / 100m : voucher.DiscountValue;
            if (voucher.MaxDiscountAmount.HasValue && string.Equals(voucher.DiscountType, "PERCENT", StringComparison.OrdinalIgnoreCase))
                discount = Math.Min(discount, voucher.MaxDiscountAmount.Value);
            voucher.DiscountAmount = Math.Min(subtotal, Math.Max(0m, Math.Round(discount, 0, MidpointRounding.AwayFromZero)));
            voucher.IsUsable = true;
            return voucher;
        }

        public static bool Save(Lap_Trinh_Web_Final_Project_Entities db, long userId, long voucherId)
        {
            int rows = db.Database.ExecuteSqlCommand(@"
INSERT INTO dbo.UserVouchers(UserId, VoucherId)
SELECT @userId, v.VoucherId FROM dbo.Vouchers v
WHERE v.VoucherId = @voucherId AND v.Status = 'active'
  AND v.StartDate <= GETDATE() AND v.EndDate >= GETDATE() AND v.UsedCount < v.UsageLimit
  AND NOT EXISTS (SELECT 1 FROM dbo.UserVouchers x WHERE x.UserId = @userId AND x.VoucherId = v.VoucherId)",
                new SqlParameter("@userId", userId), new SqlParameter("@voucherId", voucherId));
            return rows == 1;
        }

        public static void Consume(Lap_Trinh_Web_Final_Project_Entities db, long userId, VoucherViewModel voucher)
        {
            int updated = db.Database.ExecuteSqlCommand(@"
UPDATE dbo.Vouchers SET UsedCount = UsedCount + 1
WHERE VoucherId = @id AND Status = 'active' AND StartDate <= GETDATE() AND EndDate >= GETDATE()
  AND UsedCount < UsageLimit",
                new SqlParameter("@id", voucher.VoucherId));
            if (updated != 1) throw new InvalidOperationException("Voucher vừa hết lượt sử dụng. Vui lòng chọn mã khác.");
            if (voucher.IsSaved)
            {
                updated = db.Database.ExecuteSqlCommand(@"
UPDATE dbo.UserVouchers SET IsUsed = 1, UsedAt = GETDATE()
WHERE UserId = @userId AND VoucherId = @voucherId AND IsUsed = 0",
                    new SqlParameter("@userId", userId), new SqlParameter("@voucherId", voucher.VoucherId));
                if (updated != 1) throw new InvalidOperationException("Voucher trong ví đã được sử dụng hoặc không còn khả dụng.");
            }
        }

        public static void RestoreForCancelledOrder(Lap_Trinh_Web_Final_Project_Entities db, long orderId, long userId)
        {
            db.Database.ExecuteSqlCommand(@"
UPDATE v SET UsedCount = CASE WHEN v.UsedCount > 0 THEN v.UsedCount - 1 ELSE 0 END
FROM dbo.Vouchers v INNER JOIN dbo.Orders o ON o.VoucherId = v.VoucherId
WHERE o.OrderId = @orderId AND o.VoucherId IS NOT NULL;
UPDATE uv SET IsUsed = 0, UsedAt = NULL
FROM dbo.UserVouchers uv INNER JOIN dbo.Orders o ON o.VoucherId = uv.VoucherId
INNER JOIN dbo.Vouchers v ON v.VoucherId = uv.VoucherId
WHERE o.OrderId = @orderId AND uv.UserId = @userId AND uv.IsUsed = 1
  AND v.Status = 'active' AND v.EndDate >= GETDATE();",
                new SqlParameter("@orderId", orderId), new SqlParameter("@userId", userId));
        }

        public static IList<VoucherViewModel> GetAll(Lap_Trinh_Web_Final_Project_Entities db)
        {
            return db.Database.SqlQuery<VoucherViewModel>(@"SELECT VoucherId, Code, Title, DiscountType, DiscountValue, MaxDiscountAmount, MinOrderAmount, UsageLimit, UsedCount, StartDate, EndDate, Status FROM dbo.Vouchers ORDER BY CreatedAt DESC, VoucherId DESC").ToList();
        }
    }
}
