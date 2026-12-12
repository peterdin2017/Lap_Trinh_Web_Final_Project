using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels.Account;
using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using System.Web.Security;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class AccountController : Controller
    {
        private readonly Lap_Trinh_Web_Final_Project_Entities db =
            new Lap_Trinh_Web_Final_Project_Entities();

        [HttpGet]
        public ActionResult Orders(string status = "All")
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
            {
                return RedirectToAction("Index", "Login", new { area = "Store" });
            }

            List<Order> allOrders = db.Orders.AsNoTracking()
                .Include(x => x.OrderDetails)
                .Include(x => x.OrderDetails.Select(line => line.Product))
                .Include(x => x.OrderDetails.Select(line => line.ProductVariant))
                .Where(x => x.AccountId == accountId)
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.OrderId)
                .ToList();

            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int orderIndex = 0; orderIndex < allOrders.Count; orderIndex++)
            {
                string orderStatus = allOrders[orderIndex].OrderStatus ?? string.Empty;
                int currentCount;
                if (counts.TryGetValue(orderStatus, out currentCount))
                {
                    counts[orderStatus] = currentCount + 1;
                }
                else
                {
                    counts.Add(orderStatus, 1);
                }
            }

            string[] allowedStatuses = { "All", "Pending", "Confirmed", "Shipping", "Completed", "Cancelled" };
            string normalizedStatus = "All";
            string requestedStatus = (status ?? string.Empty).Trim();
            for (int statusIndex = 0; statusIndex < allowedStatuses.Length; statusIndex++)
            {
                if (string.Equals(allowedStatuses[statusIndex], requestedStatus, StringComparison.OrdinalIgnoreCase))
                {
                    normalizedStatus = allowedStatuses[statusIndex];
                    break;
                }
            }

            List<Order> visibleOrders = new List<Order>();
            for (int orderIndex = 0; orderIndex < allOrders.Count; orderIndex++)
            {
                if (normalizedStatus == "All" ||
                    string.Equals(allOrders[orderIndex].OrderStatus, normalizedStatus, StringComparison.OrdinalIgnoreCase))
                {
                    visibleOrders.Add(allOrders[orderIndex]);
                }
            }

            List<long> orderIds = new List<long>();
            for (int orderIndex = 0; orderIndex < allOrders.Count; orderIndex++)
            {
                orderIds.Add(allOrders[orderIndex].OrderId);
            }

            Dictionary<long, OrderCancellationInfo> cancelInfo =
                GetOrderCancellationInfo(orderIds, accountId);

            List<AccountReviewStateRow> reviewRows = new List<AccountReviewStateRow>();
            User currentUser = db.Users.AsNoTracking()
                .FirstOrDefault(item => item.AccountId == accountId);
            if (currentUser != null)
            {
                reviewRows = db.Database.SqlQuery<AccountReviewStateRow>(@"
                    SELECT OrderId, ProductId, Rating, Comment
                    FROM dbo.ProductReviews
                    WHERE UserId = @userId",
                    new SqlParameter("@userId", currentUser.UserId)).ToList();
            }

            var model = new AccountOrdersViewModel
            {
                SelectedStatus = normalizedStatus,
                AllCount = allOrders.Count,
                PendingCount = GetStatusCount(counts, "Pending"),
                ConfirmedCount = GetStatusCount(counts, "Confirmed"),
                ShippingCount = GetStatusCount(counts, "Shipping"),
                CompletedCount = GetStatusCount(counts, "Completed"),
                CancelledCount = GetStatusCount(counts, "Cancelled")
            };

            for (int orderIndex = 0; orderIndex < visibleOrders.Count; orderIndex++)
            {
                Order order = visibleOrders[orderIndex];
                OrderCancellationInfo cancellationInfo;
                cancelInfo.TryGetValue(order.OrderId, out cancellationInfo);

                AccountOrderViewModel orderViewModel = new AccountOrderViewModel();
                orderViewModel.OrderId = order.OrderId;
                orderViewModel.OrderCode = order.OrderCode;
                orderViewModel.CreatedAt = order.CreatedAt;
                orderViewModel.OrderStatus = order.OrderStatus;
                orderViewModel.ReceiverName = order.ShippingName;
                orderViewModel.ReceiverPhone = order.ShippingPhone;
                orderViewModel.PaymentMethod = order.PaymentMethod;
                orderViewModel.PaymentStatus = order.PaymentStatus;
                orderViewModel.Subtotal = order.Subtotal;
                orderViewModel.ShippingFee = order.ShippingFee;
                orderViewModel.DiscountAmount = order.DiscountAmount;
                orderViewModel.TotalAmount = order.TotalAmount;
                orderViewModel.ShippingAddress = order.ShippingAddress;
                orderViewModel.Note = order.Note;
                if (cancellationInfo == null)
                {
                    orderViewModel.CancelReason = order.CancellationReason;
                    orderViewModel.CancelledBy = null;
                    orderViewModel.CancelledAt = null;
                }
                else
                {
                    orderViewModel.CancelReason = cancellationInfo.CancelReason;
                    orderViewModel.CancelledBy = cancellationInfo.CancelledBy;
                    orderViewModel.CancelledAt = cancellationInfo.CancelledAt;
                }

                if (string.Equals(order.OrderStatus, "Completed", StringComparison.OrdinalIgnoreCase))
                {
                    DateTime deadlineBase = order.UpdatedAt.HasValue
                        ? order.UpdatedAt.Value
                        : order.CreatedAt;
                    orderViewModel.ReviewDeadline = deadlineBase.AddDays(15);
                }

                List<OrderDetail> orderLines = order.OrderDetails
                    .OrderBy(item => item.OrderDetailId)
                    .ToList();

                for (int lineIndex = 0; lineIndex < orderLines.Count; lineIndex++)
                {
                    OrderDetail line = orderLines[lineIndex];
                    decimal originalPrice = line.UnitPrice;
                    string imageUrl = line.ImageUrlSnapshot;
                    string productName = line.ProductNameSnapshot;

                    if (line.ProductVariant != null && line.ProductVariant.Price > 0)
                    {
                        originalPrice = line.ProductVariant.Price;
                    }
                    else if (line.Product != null)
                    {
                        originalPrice = line.Product.Price;
                    }

                    if (line.Product != null)
                    {
                        if (string.IsNullOrWhiteSpace(imageUrl))
                        {
                            imageUrl = line.Product.ImageUrl;
                        }

                        if (string.IsNullOrWhiteSpace(productName))
                        {
                            productName = line.Product.ProductName;
                        }
                    }

                    AccountOrderLineViewModel lineViewModel = new AccountOrderLineViewModel();
                    lineViewModel.ProductId = line.ProductId;
                    lineViewModel.ProductName = productName;
                    lineViewModel.VariantName = line.VariantNameSnapshot;
                    lineViewModel.ImageUrl = imageUrl;
                    lineViewModel.UnitPrice = line.UnitPrice;
                    lineViewModel.OriginalPrice = originalPrice;
                    lineViewModel.Quantity = line.Quantity;
                    lineViewModel.LineTotal = line.LineTotal;

                    for (int reviewIndex = 0; reviewIndex < reviewRows.Count; reviewIndex++)
                    {
                        if (reviewRows[reviewIndex].OrderId == order.OrderId &&
                            reviewRows[reviewIndex].ProductId == line.ProductId)
                        {
                            lineViewModel.IsReviewed = true;
                            lineViewModel.ReviewedRating = reviewRows[reviewIndex].Rating;
                            lineViewModel.ReviewedComment = reviewRows[reviewIndex].Comment;
                            break;
                        }
                    }

                    orderViewModel.Items.Add(lineViewModel);
                }

                model.Orders.Add(orderViewModel);
            }

            return View("~/Areas/Store/Views/Account/Orders.cshtml", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmReceived(long orderId)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
            {
                Response.StatusCode = 401;
                return Json(new { success = false, message = "Vui lòng đăng nhập lại." });
            }

            if (orderId <= 0)
            {
                Response.StatusCode = 400;
                return Json(new { success = false, message = "Mã đơn hàng không hợp lệ." });
            }

            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    int updatedRows = db.Database.ExecuteSqlCommand(@"
                        UPDATE dbo.Orders
                        SET OrderStatus = 'Completed',
                            PaymentStatus = CASE WHEN PaymentStatus = 'Paid' THEN PaymentStatus ELSE 'Paid' END,
                            UpdatedAt = @updatedAt
                        WHERE OrderId = @orderId
                          AND AccountId = @accountId
                          AND OrderStatus = 'Shipping'",
                        new SqlParameter("@updatedAt", DateTime.Now),
                        new SqlParameter("@orderId", orderId),
                        new SqlParameter("@accountId", accountId));

                    if (updatedRows != 1)
                    {
                        int ownedOrder = db.Database.SqlQuery<int>(@"
                            SELECT COUNT(1) FROM dbo.Orders
                            WHERE OrderId = @orderId AND AccountId = @accountId",
                            new SqlParameter("@orderId", orderId),
                            new SqlParameter("@accountId", accountId)).Single();
                        transaction.Rollback();

                        if (ownedOrder == 0)
                        {
                            Response.StatusCode = 404;
                            return Json(new { success = false, message = "Không tìm thấy đơn hàng của bạn." });
                        }

                        Response.StatusCode = 409;
                        return Json(new { success = false, message = "Chỉ xác nhận nhận hàng khi đơn đang giao." });
                    }

                    transaction.Commit();
                    return Json(new
                    {
                        success = true,
                        message = "Xác nhận nhận hàng thành công! Bạn có thể đánh giá sản phẩm ngay bây giờ."
                    });
                }
                catch (Exception ex)
                {
                    try
                    {
                        transaction.Rollback();
                    }
                    catch
                    {
                    }

                    System.Diagnostics.Trace.TraceError("ConfirmReceived failed: " + ex);
                    Response.StatusCode = 500;
                    return Json(new { success = false, message = "Không thể xác nhận nhận hàng. Vui lòng thử lại." });
                }
            }
        }

        [HttpGet]
        public ActionResult Vouchers(string tab = "available")
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store", returnUrl = Request.RawUrl });
            long userId;
            if (!long.TryParse(Convert.ToString(Session["UserId"]), out userId) || userId <= 0)
                userId = NotificationService.GetUserIdByAccountId(accountId);
            if (userId <= 0) return new HttpStatusCodeResult(403, "Không tìm thấy hồ sơ người dùng.");

            var vouchers = VoucherService.GetWallet(db, userId);
            string normalized = (tab ?? "available").ToLowerInvariant();
            if (normalized != "used" && normalized != "expired") normalized = "available";
            DateTime now = DateTime.Now;
            vouchers = normalized == "used"
                ? vouchers.Where(x => x.IsUsed).ToList()
                : normalized == "expired"
                    ? vouchers.Where(x => !x.IsUsed && (!x.IsUsable || x.EndDate < now)).ToList()
                    : vouchers.Where(x => !x.IsUsed && x.IsUsable).ToList();
            return View("~/Areas/Store/Views/Account/Vouchers.cshtml", new VoucherWalletViewModel { Tab = normalized, Vouchers = vouchers });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reorder(long orderId)
        {
            long accountId;
            long userId;
            if (!TryGetAccountId(out accountId) ||
                Session["UserId"] == null ||
                !long.TryParse(Session["UserId"].ToString(), out userId) || userId <= 0)
            {
                return RedirectToAction("Index", "Login", new { area = "Store" });
            }

            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    var order = db.Orders.Include(x => x.OrderDetails)
                        .SingleOrDefault(x => x.OrderId == orderId && x.AccountId == accountId);
                    if (order == null)
                    {
                        transaction.Rollback();
                        TempData["Error"] = "Không tìm thấy đơn hàng của bạn.";
                        return RedirectToAction("Orders");
                    }

                    if (!string.Equals(order.OrderStatus, "Completed", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(order.OrderStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
                    {
                        transaction.Rollback();
                        TempData["Warning"] = "Chỉ có thể mua lại đơn đã hoàn thành hoặc đã hủy.";
                        return RedirectToAction("Orders");
                    }

                    int addedQuantity = 0;
                    var remainingProductStock = new Dictionary<long, int>();
                    foreach (var group in order.OrderDetails
                        .GroupBy(x => new { x.ProductId, x.VariantId }))
                    {
                        var product = db.Products.SingleOrDefault(x => x.ProductId == group.Key.ProductId);
                        if (product == null || !string.Equals(product.Status, "active", StringComparison.OrdinalIgnoreCase))
                            continue;

                        ProductVariant variant = null;
                        if (group.Key.VariantId.HasValue)
                        {
                            variant = db.ProductVariants.SingleOrDefault(x =>
                                x.VariantId == group.Key.VariantId.Value && x.ProductId == product.ProductId);
                            if (variant == null) continue;
                        }

                        var cartItem = db.CartItems.FirstOrDefault(x =>
                            x.UserId == userId &&
                            x.ProductId == product.ProductId &&
                            x.VariantId == group.Key.VariantId);
                        int requested = group.Sum(x => x.Quantity);
                        int current = cartItem == null ? 0 : cartItem.Quantity;
                        int productRemaining;
                        if (!remainingProductStock.TryGetValue(product.ProductId, out productRemaining))
                        {
                            int alreadyInCart = db.CartItems
                                .Where(x => x.UserId == userId && x.ProductId == product.ProductId)
                                .Select(x => (int?)x.Quantity)
                                .Sum() ?? 0;
                            productRemaining = Math.Max(0, product.StockQuantity - alreadyInCart);
                        }

                        int variantRemaining = variant == null
                            ? productRemaining
                            : Math.Max(0, variant.StockQuantity - current);
                        int delta = Math.Min(requested, Math.Min(productRemaining, variantRemaining));
                        if (delta <= 0) continue;
                        int nextQuantity = current + delta;
                        remainingProductStock[product.ProductId] = productRemaining - delta;

                        if (cartItem == null)
                        {
                            db.CartItems.Add(new CartItem
                            {
                                UserId = userId,
                                ProductId = product.ProductId,
                                VariantId = group.Key.VariantId,
                                Quantity = nextQuantity
                            });
                        }
                        else
                        {
                            cartItem.Quantity = nextQuantity;
                        }

                        addedQuantity += delta;
                    }

                    if (addedQuantity == 0)
                    {
                        transaction.Rollback();
                        TempData["Warning"] = "Các sản phẩm trong đơn cũ hiện đã hết hàng hoặc ngừng kinh doanh.";
                        return RedirectToAction("Index", "Cart", new { area = "Store" });
                    }

                    db.SaveChanges();
                    transaction.Commit();
                    TempData["Success"] = "Đã thêm " + addedQuantity + " sản phẩm còn hàng vào giỏ.";
                }
                catch (Exception ex)
                {
                    try { transaction.Rollback(); } catch { }
                    System.Diagnostics.Trace.TraceError("Account Reorder failed: " + ex);
                    TempData["Error"] = "Không thể mua lại đơn hàng. Vui lòng thử lại.";
                }
            }

            return RedirectToAction("Index", "Cart", new { area = "Store" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CancelOrder(long orderId, string cancelReason)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            cancelReason = (cancelReason ?? string.Empty).Trim();
            if (cancelReason.Length < 5 || cancelReason.Length > 500)
                return CancelOrderError("Vui lòng nhập lý do hủy từ 5 đến 500 ký tự.", 400);

            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                string orderCode;
                try
                {
                    var order = db.Orders.Include(x => x.OrderDetails)
                        .SingleOrDefault(x => x.OrderId == orderId && x.AccountId == accountId);
                    if (order == null)
                    {
                        transaction.Rollback();
                        return CancelOrderError("Không tìm thấy đơn hàng của bạn.", 404);
                    }

                    if (!string.Equals(order.OrderStatus, "Pending", StringComparison.OrdinalIgnoreCase))
                    {
                        transaction.Rollback();
                        return CancelOrderError("Chỉ có thể tự hủy đơn hàng đang chờ xác nhận.", 409);
                    }

                    long voucherUserId;
                    if (!long.TryParse(Convert.ToString(Session["UserId"]), out voucherUserId) || voucherUserId <= 0)
                        voucherUserId = NotificationService.GetUserIdByAccountId(accountId);
                    VoucherService.RestoreForCancelledOrder(db, orderId, voucherUserId);
                    RestockCancelledOrder(order);
                    int affected = db.Database.ExecuteSqlCommand(
                        @"UPDATE dbo.Orders
                          SET OrderStatus = 'Cancelled',
                              CancelReason = @reason,
                              CancelledBy = 'Customer',
                              CancelledAt = GETDATE(),
                              CancellationReason = @reason,
                              UpdatedAt = GETDATE()
                          WHERE OrderId = @orderId
                            AND AccountId = @accountId
                            AND UPPER(OrderStatus) = 'PENDING'",
                        new SqlParameter("@reason", cancelReason),
                        new SqlParameter("@orderId", orderId),
                        new SqlParameter("@accountId", accountId));

                    if (affected != 1)
                        throw new InvalidOperationException("Đơn hàng vừa được cập nhật. Vui lòng tải lại trang.");

                    db.SaveChanges();
                    orderCode = order.OrderCode;
                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    try { transaction.Rollback(); } catch { }
                    System.Diagnostics.Trace.TraceError(ex.ToString());
                    return CancelOrderError("Không thể hủy đơn hàng. Dữ liệu chưa được thay đổi.", 500);
                }

                string notificationWarning = null;
                try
                {
                    long userId = NotificationService.GetUserIdByAccountId(accountId);
                    if (userId > 0)
                    {
                        new NotificationService().CreateOrderNotification(
                            userId,
                            orderCode,
                            "Bạn đã hủy đơn hàng thành công",
                            "Bạn đã hủy thành công đơn hàng #" + orderCode + ". Lý do: " + cancelReason,
                            "ORDER_CANCELLED");
                    }
                    else notificationWarning = "Đơn đã hủy nhưng không tìm thấy hồ sơ khách hàng để lưu thông báo.";
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Could not create customer cancel notification: " + ex);
                    notificationWarning = "Đơn đã hủy nhưng chưa lưu được thông báo. Kiểm tra kết nối SQL và bảng UserNotifications.";
                }

                string message = "Đã hủy đơn " + orderCode + ".";
                if (Request.IsAjaxRequest())
                    return Json(new { success = true, message = message, notificationWarning = notificationWarning });

                TempData["Success"] = message;
                if (!string.IsNullOrWhiteSpace(notificationWarning)) TempData["Warning"] = notificationWarning;
                return RedirectToAction("Orders");
            }
        }

        private ActionResult CancelOrderError(string message, int statusCode)
        {
            Response.StatusCode = statusCode;
            Response.TrySkipIisCustomErrors = true;
            if (Request.IsAjaxRequest())
                return Json(new { success = false, message = message });

            TempData["Error"] = message;
            return RedirectToAction("Orders");
        }

        [HttpGet]
        public ActionResult OrderDetail(string orderCode)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            if (string.IsNullOrWhiteSpace(orderCode))
                return HttpNotFound();

            var order = db.Orders.AsNoTracking()
                .Include(x => x.OrderDetails)
                .Include(x => x.OrderDetails.Select(line => line.Product))
                .Include(x => x.OrderDetails.Select(line => line.ProductVariant))
                .SingleOrDefault(x => x.AccountId == accountId && x.OrderCode == orderCode.Trim());
            if (order == null)
                return HttpNotFound();

            var cancellation = GetOrderCancellationInfo(
                new[] { order.OrderId }, accountId).FirstOrDefault().Value;

            AccountOrderViewModel model = new AccountOrderViewModel
            {
                OrderId = order.OrderId,
                OrderCode = order.OrderCode,
                CreatedAt = order.CreatedAt,
                OrderStatus = order.OrderStatus,
                ReceiverName = order.ShippingName,
                ReceiverPhone = order.ShippingPhone,
                PaymentMethod = order.PaymentMethod,
                PaymentStatus = order.PaymentStatus,
                Subtotal = order.Subtotal,
                ShippingFee = order.ShippingFee,
                DiscountAmount = order.DiscountAmount,
                TotalAmount = order.TotalAmount,
                ShippingAddress = order.ShippingAddress,
                Note = order.Note,
                CancelReason = cancellation == null ? order.CancellationReason : cancellation.CancelReason,
                CancelledBy = cancellation == null ? null : cancellation.CancelledBy,
                CancelledAt = cancellation == null ? (DateTime?)null : cancellation.CancelledAt
            };

            List<AccountReviewStateRow> reviewRows = new List<AccountReviewStateRow>();
            if (string.Equals(order.OrderStatus, "Completed", StringComparison.OrdinalIgnoreCase))
            {
                DateTime deadlineBase = order.UpdatedAt.HasValue ? order.UpdatedAt.Value : order.CreatedAt;
                model.ReviewDeadline = deadlineBase.AddDays(15);

                User currentUser = db.Users.AsNoTracking()
                    .FirstOrDefault(item => item.AccountId == accountId);
                if (currentUser != null)
                {
                    reviewRows = db.Database.SqlQuery<AccountReviewStateRow>(@"
                        SELECT OrderId, ProductId, Rating, Comment
                        FROM dbo.ProductReviews
                        WHERE UserId = @userId AND OrderId = @orderId",
                        new SqlParameter("@userId", currentUser.UserId),
                        new SqlParameter("@orderId", order.OrderId)).ToList();
                }
            }

            List<OrderDetail> orderLines = order.OrderDetails
                .OrderBy(item => item.OrderDetailId)
                .ToList();
            for (int lineIndex = 0; lineIndex < orderLines.Count; lineIndex++)
            {
                OrderDetail line = orderLines[lineIndex];
                string productName = line.ProductNameSnapshot;
                string imageUrl = line.ImageUrlSnapshot;
                decimal originalPrice = line.UnitPrice;

                if (line.Product != null)
                {
                    if (string.IsNullOrWhiteSpace(productName))
                    {
                        productName = line.Product.ProductName;
                    }
                    if (string.IsNullOrWhiteSpace(imageUrl))
                    {
                        imageUrl = line.Product.ImageUrl;
                    }
                    originalPrice = line.Product.Price;
                }
                if (line.ProductVariant != null && line.ProductVariant.Price > 0)
                {
                    originalPrice = line.ProductVariant.Price;
                }

                AccountOrderLineViewModel itemViewModel = new AccountOrderLineViewModel();
                itemViewModel.ProductId = line.ProductId;
                itemViewModel.ProductName = productName;
                itemViewModel.VariantName = line.VariantNameSnapshot;
                itemViewModel.ImageUrl = imageUrl;
                itemViewModel.UnitPrice = line.UnitPrice;
                itemViewModel.OriginalPrice = originalPrice;
                itemViewModel.Quantity = line.Quantity;
                itemViewModel.LineTotal = line.LineTotal;

                for (int reviewIndex = 0; reviewIndex < reviewRows.Count; reviewIndex++)
                {
                    if (reviewRows[reviewIndex].OrderId == order.OrderId &&
                        reviewRows[reviewIndex].ProductId == line.ProductId)
                    {
                        itemViewModel.IsReviewed = true;
                        itemViewModel.ReviewedRating = reviewRows[reviewIndex].Rating;
                        itemViewModel.ReviewedComment = reviewRows[reviewIndex].Comment;
                        break;
                    }
                }

                model.Items.Add(itemViewModel);
            }

            return View("~/Areas/Store/Views/Account/OrderDetail.cshtml", model);
        }

        [HttpGet]
        public new ActionResult Profile()
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            var account = db.Accounts.SingleOrDefault(x => x.AccountId == accountId);
            var user = db.Users.SingleOrDefault(x => x.AccountId == accountId);
            if (account == null || user == null)
                return HttpNotFound();

            var model = new AccountProfileViewModel
            {
                Email = account.Email,
                FullName = user.FullName,
                Phone = user.Phone,
                CreatedAt = account.CreatedAt
            };
            return View("~/Areas/Store/Views/Account/Profile.cshtml", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public new ActionResult Profile(AccountProfileViewModel model)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            model = model ?? new AccountProfileViewModel();
            model.FullName = (model.FullName ?? string.Empty).Trim();
            model.Phone = (model.Phone ?? string.Empty).Trim();

            if (model.FullName.Length == 0 || model.FullName.Length > 100)
                ModelState.AddModelError("FullName", "Họ tên bắt buộc và không quá 100 ký tự.");
            if (!Regex.IsMatch(model.Phone, @"^0[0-9]{9}$"))
                ModelState.AddModelError("Phone", "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng số 0.");

            var account = db.Accounts.SingleOrDefault(x => x.AccountId == accountId);
            var user = db.Users.SingleOrDefault(x => x.AccountId == accountId);
            if (account == null || user == null)
                return HttpNotFound();

            model.Email = account.Email;
            model.CreatedAt = account.CreatedAt;
            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = FirstModelError();
                return View("~/Areas/Store/Views/Account/Profile.cshtml", model);
            }

            user.FullName = model.FullName;
            user.Phone = model.Phone;
            user.UpdatedAt = DateTime.Now;
            db.SaveChanges();

            // Storefront header sử dụng Session để hiển thị tên tài khoản.
            Session["AccountName"] = user.FullName;
            Session["FullName"] = user.FullName;
            TempData["Success"] = "Đã cập nhật hồ sơ của bạn.";
            return RedirectToAction("Profile");
        }

        [HttpGet]
        public ActionResult ChangePassword()
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            return View(
                "~/Areas/Store/Views/Account/ChangePassword.cshtml",
                new AccountChangePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(AccountChangePasswordViewModel model)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            model = model ?? new AccountChangePasswordViewModel();
            if (string.IsNullOrEmpty(model.CurrentPassword))
                ModelState.AddModelError("CurrentPassword", "Vui lòng nhập mật khẩu hiện tại.");
            if (string.IsNullOrEmpty(model.NewPassword) || model.NewPassword.Length < 6)
                ModelState.AddModelError("NewPassword", "Mật khẩu mới phải có ít nhất 6 ký tự.");
            if (!string.Equals(model.NewPassword, model.ConfirmPassword, StringComparison.Ordinal))
                ModelState.AddModelError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");

            var account = db.Accounts.SingleOrDefault(x => x.AccountId == accountId);
            if (account == null)
                return HttpNotFound();

            if (ModelState.IsValid)
            {
                bool currentMatches;
                try
                {
                    currentMatches = !string.IsNullOrWhiteSpace(account.PasswordHash) &&
                        BCrypt.Net.BCrypt.Verify(model.CurrentPassword, account.PasswordHash);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Password hash verification failed: " + ex);
                    currentMatches = false;
                }

                if (!currentMatches)
                    ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không chính xác.");
                else if (BCrypt.Net.BCrypt.Verify(model.NewPassword, account.PasswordHash))
                    ModelState.AddModelError("NewPassword", "Mật khẩu mới phải khác mật khẩu hiện tại.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = FirstModelError();
                return View(
                    "~/Areas/Store/Views/Account/ChangePassword.cshtml",
                    new AccountChangePasswordViewModel());
            }

            account.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
            account.UpdatedAt = DateTime.Now;
            db.SaveChanges();

            TempData["Success"] = "Đã cập nhật mật khẩu.";
            return RedirectToAction("ChangePassword");
        }

        private void RestockCancelledOrder(Order order)
        {
            foreach (var line in order.OrderDetails)
            {
                var product = db.Products.SingleOrDefault(x => x.ProductId == line.ProductId);
                if (product == null)
                    throw new InvalidOperationException("Không tìm thấy sản phẩm thuộc đơn hàng.");

                product.StockQuantity += line.Quantity;
                product.SoldCount = Math.Max(0, product.SoldCount - line.Quantity);

                if (!line.VariantId.HasValue) continue;
                var variant = db.ProductVariants.SingleOrDefault(x =>
                    x.VariantId == line.VariantId.Value && x.ProductId == line.ProductId);
                if (variant == null)
                    throw new InvalidOperationException("Không tìm thấy phiên bản sản phẩm để hoàn kho.");
                variant.StockQuantity += line.Quantity;
            }
        }

        private Dictionary<long, OrderCancellationInfo> GetOrderCancellationInfo(IList<long> orderIds, long accountId)
        {
            if (orderIds == null || orderIds.Count == 0)
                return new Dictionary<long, OrderCancellationInfo>();

            var parameters = orderIds.Select((id, index) =>
                new SqlParameter("@id" + index, id)).ToArray();
            string inClause = string.Join(",", parameters.Select(x => x.ParameterName));
            string sql = @"SELECT OrderId, CancelReason, CancelledBy, CancelledAt
                           FROM dbo.Orders
                           WHERE AccountId = @accountId AND OrderId IN (" + inClause + ")";
            var allParameters = parameters.Concat(new[] { new SqlParameter("@accountId", accountId) }).ToArray();
            return db.Database.SqlQuery<OrderCancellationInfo>(sql, allParameters)
                .ToList().ToDictionary(x => x.OrderId);
        }

        [HttpGet]
        public ActionResult Addresses()
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            var model = new AccountAddressesViewModel
            {
                Addresses = db.Database.SqlQuery<AccountAddressViewModel>(
                    @"SELECT AddressId,
                             RecipientName AS ReceiverName,
                             Phone, StreetAddress, Province, District,
                             Ward, IsDefault
                      FROM UserAddresses
                      WHERE AccountId = @accountId
                      ORDER BY IsDefault DESC, CreatedAt DESC, AddressId DESC",
                    new SqlParameter("@accountId", accountId)
                ).ToList()
            };

            return View(
                "~/Areas/Store/Views/Account/Addresses.cshtml",
                model);
        }

        [HttpGet]
        public ActionResult CreateAddress()
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            return View(
                "~/Areas/Store/Views/Account/CreateAddress.cshtml",
                new AccountAddressViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateAddress(AccountAddressViewModel model)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            if (model == null)
                model = new AccountAddressViewModel();

            ValidateAddress(model);

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = FirstModelError();
                return View(
                    "~/Areas/Store/Views/Account/CreateAddress.cshtml",
                    model);
            }

            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    int addressCount = db.Database.SqlQuery<int>(
                        @"SELECT COUNT(1)
                          FROM UserAddresses
                          WHERE AccountId = @accountId",
                        new SqlParameter("@accountId", accountId)
                    ).Single();

                    bool makeDefault = model.IsDefault || addressCount == 0;

                    if (makeDefault)
                    {
                        db.Database.ExecuteSqlCommand(
                            @"UPDATE UserAddresses
                              SET IsDefault = 0
                              WHERE AccountId = @accountId",
                            new SqlParameter("@accountId", accountId));
                    }

                    db.Database.ExecuteSqlCommand(
                        @"INSERT INTO UserAddresses
                            (AccountId, RecipientName, Phone, Province,
                             District, Ward, StreetAddress, IsDefault, CreatedAt)
                          VALUES
                            (@accountId, @name, @phone, @province,
                             @district, @ward, @street, @isDefault, GETDATE())",
                        new SqlParameter("@accountId", accountId),
                        new SqlParameter("@name", model.ReceiverName.Trim()),
                        new SqlParameter("@phone", model.Phone.Trim()),
                        new SqlParameter("@province", model.Province.Trim()),
                        new SqlParameter("@district", model.District.Trim()),
                        new SqlParameter("@ward", model.Ward.Trim()),
                        new SqlParameter("@street", model.StreetAddress.Trim()),
                        new SqlParameter("@isDefault", makeDefault));

                    transaction.Commit();
                    TempData["Success"] = "Đã thêm địa chỉ nhận hàng.";
                    return RedirectToAction("Addresses");
                }
                catch
                {
                    transaction.Rollback();
                    ViewBag.ErrorMessage =
                        "Không thể lưu địa chỉ. Vui lòng thử lại.";

                    return View(
                        "~/Areas/Store/Views/Account/CreateAddress.cshtml",
                        model);
                }
            }
        }

        [HttpGet]
        public ActionResult EditAddress(long id)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            var model = db.Database.SqlQuery<AccountAddressViewModel>(
                @"SELECT AddressId,
                         RecipientName AS ReceiverName,
                         Phone, StreetAddress, Province, District,
                         Ward, IsDefault
                  FROM UserAddresses
                  WHERE AddressId = @addressId
                    AND AccountId = @accountId",
                new SqlParameter("@addressId", id),
                new SqlParameter("@accountId", accountId)
            ).FirstOrDefault();

            if (model == null)
            {
                TempData["Error"] = "Không tìm thấy địa chỉ.";
                return RedirectToAction("Addresses");
            }

            return View(
                "~/Areas/Store/Views/Account/EditAddress.cshtml",
                model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditAddress(long id, AccountAddressViewModel model)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            if (model == null)
                model = new AccountAddressViewModel();

            model.AddressId = id;
            ValidateAddress(model);

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = FirstModelError();
                return View(
                    "~/Areas/Store/Views/Account/EditAddress.cshtml",
                    model);
            }

            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    int owned = db.Database.SqlQuery<int>(
                        @"SELECT COUNT(1)
                          FROM UserAddresses
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@addressId", id),
                        new SqlParameter("@accountId", accountId)
                    ).Single();

                    if (owned == 0)
                        throw new InvalidOperationException("Không tìm thấy địa chỉ.");

                    bool makeDefault = model.IsDefault;

                    if (makeDefault)
                    {
                        db.Database.ExecuteSqlCommand(
                            @"UPDATE UserAddresses
                              SET IsDefault = 0
                              WHERE AccountId = @accountId",
                            new SqlParameter("@accountId", accountId));
                    }

                    db.Database.ExecuteSqlCommand(
                        @"UPDATE UserAddresses
                          SET RecipientName = @name,
                              Phone = @phone,
                              Province = @province,
                              District = @district,
                              Ward = @ward,
                              StreetAddress = @street,
                              IsDefault = @isDefault,
                              UpdatedAt = GETDATE()
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@name", model.ReceiverName.Trim()),
                        new SqlParameter("@phone", model.Phone.Trim()),
                        new SqlParameter("@province", model.Province.Trim()),
                        new SqlParameter("@district", model.District.Trim()),
                        new SqlParameter("@ward", model.Ward.Trim()),
                        new SqlParameter("@street", model.StreetAddress.Trim()),
                        new SqlParameter("@isDefault", makeDefault),
                        new SqlParameter("@addressId", id),
                        new SqlParameter("@accountId", accountId));

                    transaction.Commit();
                    TempData["Success"] = "Đã cập nhật địa chỉ nhận hàng.";
                    return RedirectToAction("Addresses");
                }
                catch
                {
                    transaction.Rollback();
                    ViewBag.ErrorMessage =
                        "Không thể cập nhật địa chỉ. Vui lòng thử lại.";

                    return View(
                        "~/Areas/Store/Views/Account/EditAddress.cshtml",
                        model);
                }
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetDefaultAddress(long addressId)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    int owned = db.Database.SqlQuery<int>(
                        @"SELECT COUNT(1)
                          FROM UserAddresses
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@addressId", addressId),
                        new SqlParameter("@accountId", accountId)
                    ).Single();

                    if (owned == 0)
                        throw new InvalidOperationException("Không tìm thấy địa chỉ.");

                    db.Database.ExecuteSqlCommand(
                        @"UPDATE UserAddresses
                          SET IsDefault = 0
                          WHERE AccountId = @accountId",
                        new SqlParameter("@accountId", accountId));

                    db.Database.ExecuteSqlCommand(
                        @"UPDATE UserAddresses
                          SET IsDefault = 1,
                              UpdatedAt = GETDATE()
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@addressId", addressId),
                        new SqlParameter("@accountId", accountId));

                    transaction.Commit();
                    TempData["Success"] = "Đã đặt địa chỉ mặc định.";
                }
                catch
                {
                    transaction.Rollback();
                    TempData["Error"] = "Không thể đổi địa chỉ mặc định.";
                }
            }

            return RedirectToAction("Addresses");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteAddress(long addressId)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    int wasDefault = db.Database.SqlQuery<int>(
                        @"SELECT CASE WHEN IsDefault = 1 THEN 1 ELSE 0 END
                          FROM UserAddresses
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@addressId", addressId),
                        new SqlParameter("@accountId", accountId)
                    ).FirstOrDefault();

                    int deleted = db.Database.ExecuteSqlCommand(
                        @"DELETE FROM UserAddresses
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@addressId", addressId),
                        new SqlParameter("@accountId", accountId));

                    if (deleted == 0)
                        throw new InvalidOperationException("Không tìm thấy địa chỉ.");

                    if (wasDefault == 1)
                    {
                        db.Database.ExecuteSqlCommand(
                            @";WITH NextAddress AS
                              (
                                  SELECT TOP (1) AddressId
                                  FROM UserAddresses
                                  WHERE AccountId = @accountId
                                  ORDER BY CreatedAt DESC, AddressId DESC
                              )
                              UPDATE UserAddresses
                              SET IsDefault = 1,
                                  UpdatedAt = GETDATE()
                              WHERE AddressId = (SELECT AddressId FROM NextAddress)",
                            new SqlParameter("@accountId", accountId));
                    }

                    transaction.Commit();
                    TempData["Success"] = "Đã xóa địa chỉ.";
                }
                catch
                {
                    transaction.Rollback();
                    TempData["Error"] = "Không thể xóa địa chỉ.";
                }
            }

            return RedirectToAction("Addresses");
        }

        private void ValidateAddress(AccountAddressViewModel model)
        {
            if (!Regex.IsMatch(
                model.Phone ?? "",
                @"^[0-9+\s().-]{9,15}$"))
            {
                ModelState.AddModelError(
                    "Phone",
                    "Số điện thoại chưa đúng định dạng.");
            }
        }

        private bool TryGetAccountId(out long accountId)
        {
            accountId = 0;

            return Session["AccountId"] != null &&
                   long.TryParse(Session["AccountId"].ToString(), out accountId) &&
                   accountId > 0;
        }

        private static int GetStatusCount(
            IDictionary<string, int> counts,
            string status)
        {
            int count;
            return counts != null && counts.TryGetValue(status, out count)
                ? count
                : 0;
        }

        private string FirstModelError()
        {
            return ModelState.Values
                .SelectMany(x => x.Errors)
                .Select(x => string.IsNullOrWhiteSpace(x.ErrorMessage)
                    ? "Thông tin địa chỉ không hợp lệ."
                    : x.ErrorMessage)
                .FirstOrDefault()
                ?? "Vui lòng kiểm tra lại thông tin địa chỉ.";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}
