using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels.Account;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services;
using System.Data.SqlClient;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class OrdersController : Controller
    {
        private const int PageSize = 10;
        private static readonly string[] OrderStatuses =
        {
            "Pending", "Confirmed", "Shipping", "Completed", "Cancelled"
        };

        [HttpGet]
        public ActionResult Index(
            string status = "All",
            string q = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            int page = 1)
        {
            status = NormalizeStatus(status);
            q = (q ?? string.Empty).Trim();
            page = Math.Max(1, page);

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var statusCounts = GetStatusCounts(db);
                ViewBag.PendingOrdersCount = statusCounts["Pending"];
                ViewBag.PageTitle = "Quản lý đơn hàng";
                ViewBag.PageSubtitle = "Theo dõi và xử lý đơn hàng của cửa hàng";
                ViewBag.ActiveMenu = "orders";

                IQueryable<Order> query = db.Orders.AsNoTracking();

                if (status != "All")
                    query = query.Where(x => x.OrderStatus == status);

                if (!string.IsNullOrWhiteSpace(q))
                {
                    query = query.Where(x =>
                        x.OrderCode.Contains(q) ||
                        x.ShippingName.Contains(q) ||
                        x.ShippingPhone.Contains(q));
                }

                if (fromDate.HasValue)
                {
                    DateTime start = fromDate.Value.Date;
                    query = query.Where(x => x.CreatedAt >= start);
                }

                if (toDate.HasValue)
                {
                    DateTime endExclusive = toDate.Value.Date.AddDays(1);
                    query = query.Where(x => x.CreatedAt < endExclusive);
                }

                int totalCount = query.Count();
                int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
                page = Math.Min(page, totalPages);

                var orderEntities = query
                    .Include(x => x.OrderDetails)
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.OrderId)
                    .Skip((page - 1) * PageSize)
                    .Take(PageSize)
                    .ToList();

                var cancellationInfo = GetCancellationInfo(
                    db,
                    orderEntities.Select(x => x.OrderId).ToList());
                var orders = orderEntities
                    .Select(x => MapOrder(x, cancellationInfo.ContainsKey(x.OrderId)
                        ? cancellationInfo[x.OrderId]
                        : null))
                    .ToList();

                return View(new AdminOrdersViewModel
                {
                    Search = q,
                    Status = status,
                    FromDate = fromDate,
                    ToDate = toDate,
                    Page = page,
                    PageSize = PageSize,
                    TotalCount = totalCount,
                    TotalPages = totalPages,
                    PendingCount = statusCounts["Pending"],
                    StatusCounts = statusCounts,
                    Orders = orders
                });
            }
        }

        [ChildActionOnly]
        public ActionResult PendingCount()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                int count = db.Orders.AsNoTracking().Count(x => x.OrderStatus == "Pending");
                return Content(count.ToString());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CancelOrder(long orderId, string expectedStatus, string cancelReason)
        {
            cancelReason = (cancelReason ?? string.Empty).Trim();
            expectedStatus = (expectedStatus ?? string.Empty).Trim();
            if (cancelReason.Length < 5 || cancelReason.Length > 500)
                return StatusError("Vui lòng nhập lý do hủy từ 5 đến 500 ký tự.", 400);

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                string orderCode;
                long accountId;
                try
                {
                    var order = db.Orders.Include(x => x.OrderDetails)
                        .SingleOrDefault(x => x.OrderId == orderId);
                    if (order == null)
                    {
                        transaction.Rollback();
                        return StatusError("Không tìm thấy đơn hàng.", 404);
                    }

                    if ((order.OrderStatus != "Pending" && order.OrderStatus != "Confirmed") ||
                        order.OrderStatus != expectedStatus)
                    {
                        transaction.Rollback();
                        return StatusError("Đơn hàng này không còn ở trạng thái được phép hủy.", 409);
                    }

                    long userId = NotificationService.GetUserIdByAccountId(order.AccountId);
                    VoucherService.RestoreForCancelledOrder(db, orderId, userId);
                    RestockOrder(db, order);

                    int affected = db.Database.ExecuteSqlCommand(
                        @"UPDATE dbo.Orders
                          SET OrderStatus = 'Cancelled',
                              CancelReason = @reason,
                              CancelledBy = 'Admin',
                              CancelledAt = GETDATE(),
                              CancellationReason = @reason,
                              UpdatedAt = GETDATE()
                          WHERE OrderId = @orderId
                            AND OrderStatus = @expectedStatus",
                        new SqlParameter("@reason", cancelReason),
                        new SqlParameter("@orderId", orderId),
                        new SqlParameter("@expectedStatus", expectedStatus));

                    if (affected != 1)
                        throw new InvalidOperationException("Đơn hàng vừa được cập nhật. Vui lòng tải lại trang.");

                    db.SaveChanges();
                    orderCode = order.OrderCode;
                    accountId = order.AccountId;
                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    try { transaction.Rollback(); } catch { }
                    System.Diagnostics.Trace.TraceError(ex.ToString());
                    return StatusError(
                        "Không thể hủy đơn hàng: " + ex.GetBaseException().Message,
                        500);
                }

                string notificationWarning;
                SendOrderNotification(accountId, orderCode, "Cancelled", cancelReason, out notificationWarning);

                string message = "Đã hủy đơn " + orderCode + ".";
                if (Request.IsAjaxRequest())
                    return Json(new { success = true, message = message, notificationWarning = notificationWarning, counts = GetStatusCounts(db) });

                TempData["Success"] = message;
                if (!string.IsNullOrWhiteSpace(notificationWarning)) TempData["Warning"] = notificationWarning;
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateStatus(
            long orderId,
            string newStatus,
            string expectedStatus,
            string currentStatus = "All",
            string q = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            int page = 1)
        {
            newStatus = (newStatus ?? string.Empty).Trim();
            expectedStatus = (expectedStatus ?? string.Empty).Trim();

            if (!OrderStatuses.Contains(newStatus))
                return StatusError("Trạng thái đơn hàng không hợp lệ.", 400);
            if (newStatus == "Cancelled")
                return StatusError("Vui lòng dùng nút Hủy đơn và nhập lý do hủy.", 400);

            // Đơn chỉ hoàn tất khi khách bấm "Đã nhận hàng" ở trang Đơn hàng của khách.
            if (newStatus == "Completed")
                return StatusError("Đơn hàng chỉ hoàn tất khi khách hàng xác nhận đã nhận hàng.", 400);

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                string updatedOrderCode;
                long updatedOrderId;
                string updatedOrderStatus;
                string updatedPaymentStatus;
                long updatedAccountId;
                try
                {
                    var order = db.Orders
                        .Include(x => x.OrderDetails)
                        .SingleOrDefault(x => x.OrderId == orderId);

                    if (order == null)
                    {
                        transaction.Rollback();
                        return StatusError("Không tìm thấy đơn hàng.", 404);
                    }

                    if (!string.Equals(order.OrderStatus, expectedStatus, StringComparison.Ordinal))
                    {
                        transaction.Rollback();
                        return StatusError("Đơn hàng đã được cập nhật ở nơi khác. Hãy tải lại trang.", 409);
                    }

                    if (!CanTransition(order.OrderStatus, newStatus))
                    {
                        transaction.Rollback();
                        return StatusError("Không thể chuyển đơn hàng sang trạng thái này.", 400);
                    }

                    order.OrderStatus = newStatus;

                    order.UpdatedAt = DateTime.Now;
                    db.SaveChanges();
                    transaction.Commit();
                    updatedOrderCode = order.OrderCode;
                    updatedOrderId = order.OrderId;
                    updatedOrderStatus = order.OrderStatus;
                    updatedPaymentStatus = order.PaymentStatus;
                    updatedAccountId = order.AccountId;
                }
                catch (Exception ex)
                {
                    try { transaction.Rollback(); }
                    catch { /* Transaction đã kết thúc hoặc kết nối đã đóng. */ }
                    System.Diagnostics.Trace.TraceError(ex.ToString());
                    string cause = ex.GetBaseException().Message;
                    return StatusError(
                        "Không thể cập nhật đơn hàng: " + cause,
                        500);
                }

                string notificationWarning;
                SendOrderNotification(updatedAccountId, updatedOrderCode, updatedOrderStatus, null, out notificationWarning);

                string successMessage = "Đã cập nhật trạng thái đơn " + updatedOrderCode + ".";
                if (Request.IsAjaxRequest())
                {
                    return Json(new
                    {
                        success = true,
                        message = successMessage,
                        orderId = updatedOrderId,
                        orderStatus = updatedOrderStatus,
                        paymentStatus = updatedPaymentStatus,
                        notificationWarning = notificationWarning,
                        counts = GetStatusCounts(db)
                    });
                }

                TempData["Success"] = successMessage;
                if (!string.IsNullOrWhiteSpace(notificationWarning)) TempData["Warning"] = notificationWarning;
                return RedirectToAction("Index", new
                {
                    status = NormalizeStatus(currentStatus),
                    q = q,
                    fromDate = fromDate.HasValue ? fromDate.Value.ToString("yyyy-MM-dd") : null,
                    toDate = toDate.HasValue ? toDate.Value.ToString("yyyy-MM-dd") : null,
                    page = page
                });
            }
        }

        private ActionResult StatusError(string message, int statusCode)
        {
            Response.StatusCode = statusCode;
            Response.TrySkipIisCustomErrors = true;
            if (Request.IsAjaxRequest())
                return Json(new { success = false, message = message });

            TempData["Error"] = message;
            return RedirectToAction("Index");
        }

        private static void SendOrderNotification(long accountId, string orderCode, string status, string cancelReason, out string warning)
        {
            warning = null;
            string title;
            string message;
            string type;
            switch (status)
            {
                case "Confirmed":
                    title = "Đơn hàng đã được xác nhận";
                    message = "Đơn hàng #" + orderCode + " đã được xác nhận và đang chuẩn bị hàng.";
                    type = "ORDER_CONFIRMED";
                    break;
                case "Shipping":
                    title = "Đơn hàng đang được giao";
                    message = "Đơn hàng #" + orderCode + " đã được bàn giao cho đơn vị vận chuyển.";
                    type = "ORDER_SHIPPING";
                    break;
                case "Completed":
                    title = "Đơn hàng đã hoàn tất";
                    message = "Đơn hàng #" + orderCode + " đã giao thành công. Cảm ơn bạn đã mua sắm!";
                    type = "ORDER_COMPLETED";
                    break;
                case "Cancelled":
                    title = "Đơn hàng đã bị hủy";
                    message = "Đơn hàng #" + orderCode + " đã bị hủy bởi cửa hàng. Lý do: " + (cancelReason ?? "Không có lý do.");
                    type = "ORDER_CANCELLED";
                    break;
                default:
                    return;
            }

            try
            {
                long userId = NotificationService.GetUserIdByAccountId(accountId);
                if (userId > 0)
                    new NotificationService().CreateOrderNotification(userId, orderCode, title, message, type);
                else
                    warning = "Đơn đã cập nhật nhưng không tìm thấy hồ sơ khách hàng để lưu thông báo.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Could not create customer order notification: " + ex);
                warning = "Đơn đã cập nhật nhưng chưa lưu được thông báo. Kiểm tra kết nối SQL và bảng UserNotifications.";
            }
        }

        private static bool CanTransition(string current, string next)
        {
            if (current == "Pending")
                return next == "Confirmed";
            if (current == "Confirmed")
                return next == "Shipping";

            // Shipping -> Completed do khách xác nhận nhận hàng (AccountController.ConfirmReceived),
            // admin không được chuyển bước này.
            return false;
        }

        private static string NormalizeStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status) || status == "All")
                return "All";
            return OrderStatuses.Contains(status) ? status : "All";
        }

        private static Dictionary<string, int> GetStatusCounts(Lap_Trinh_Web_Final_Project_Entities db)
        {
            var counts = new Dictionary<string, int>
            {
                { "All", db.Orders.Count() },
                { "Pending", 0 },
                { "Confirmed", 0 },
                { "Shipping", 0 },
                { "Completed", 0 },
                { "Cancelled", 0 }
            };

            foreach (var group in db.Orders.AsNoTracking()
                .GroupBy(x => x.OrderStatus)
                .Select(x => new { Status = x.Key, Count = x.Count() })
                .ToList())
            {
                if (group.Status != null && counts.ContainsKey(group.Status))
                    counts[group.Status] = group.Count;
            }

            return counts;
        }

        private static Dictionary<long, OrderCancellationInfo> GetCancellationInfo(
            Lap_Trinh_Web_Final_Project_Entities db,
            IList<long> orderIds)
        {
            if (orderIds == null || orderIds.Count == 0)
                return new Dictionary<long, OrderCancellationInfo>();

            var parameters = orderIds.Select((id, index) =>
                new SqlParameter("@id" + index, id)).ToArray();
            string inClause = string.Join(",", parameters.Select(x => x.ParameterName));
            string sql = @"SELECT OrderId, CancelReason, CancelledBy, CancelledAt
                           FROM dbo.Orders
                           WHERE OrderId IN (" + inClause + ")";

            return db.Database.SqlQuery<OrderCancellationInfo>(sql, parameters)
                .ToList()
                .ToDictionary(x => x.OrderId);
        }

        private static void RestockOrder(Lap_Trinh_Web_Final_Project_Entities db, Order order)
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

        private static AdminOrderCardViewModel MapOrder(Order order, OrderCancellationInfo cancellationInfo)
        {
            string statusText;
            string statusCss;
            switch (order.OrderStatus)
            {
                case "Pending": statusText = "Chờ xác nhận"; statusCss = "pending"; break;
                case "Confirmed": statusText = "Đang xử lý"; statusCss = "confirmed"; break;
                case "Shipping": statusText = "Đang giao hàng"; statusCss = "shipping"; break;
                case "Completed": statusText = "Đã hoàn thành"; statusCss = "completed"; break;
                default: statusText = "Đã hủy"; statusCss = "cancelled"; break;
            }

            return new AdminOrderCardViewModel
            {
                OrderId = order.OrderId,
                OrderCode = order.OrderCode,
                CreatedAt = order.CreatedAt,
                ReceiverName = order.ShippingName,
                ReceiverPhone = order.ShippingPhone,
                ShippingAddress = order.ShippingAddress,
                PaymentMethod = order.PaymentMethod,
                PaymentMethodText = order.PaymentMethod == "BANK_TRANSFER" ? "Chuyển khoản" : "COD",
                PaymentStatus = order.PaymentStatus,
                PaymentStatusText = order.PaymentStatus == "Paid" ? "Đã thanh toán" : "Chưa thanh toán",
                OrderStatus = order.OrderStatus,
                OrderStatusText = statusText,
                OrderStatusCss = statusCss,
                Note = order.Note,
                CancelReason = cancellationInfo == null ? order.CancellationReason : cancellationInfo.CancelReason,
                CancelledBy = cancellationInfo == null ? null : cancellationInfo.CancelledBy,
                CancelledAt = cancellationInfo == null ? (DateTime?)null : cancellationInfo.CancelledAt,
                TotalAmount = order.TotalAmount,
                Items = order.OrderDetails
                    .OrderBy(x => x.OrderDetailId)
                    .Select(x => new AdminOrderItemViewModel
                    {
                        ProductName = x.ProductNameSnapshot,
                        VariantName = x.VariantNameSnapshot,
                        ImageUrl = x.ImageUrlSnapshot,
                        UnitPrice = x.UnitPrice,
                        Quantity = x.Quantity,
                        LineTotal = x.LineTotal
                    })
                    .ToList()
            };
        }
    }
}