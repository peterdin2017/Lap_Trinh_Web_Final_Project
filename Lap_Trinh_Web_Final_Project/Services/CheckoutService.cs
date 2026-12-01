using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public class PlaceOrderResult
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public long OrderId { get; set; }
        public string OrderCode { get; set; }
    }

    public class CheckoutService
    {
        private static readonly HashSet<string> AllowedPaymentMethods =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "COD", "BANK_TRANSFER" };

        public CheckoutViewModel BuildCheckoutViewModel(List<CheckoutItemRequest> requests, string defaultFullName = null)
        {
            var vm = new CheckoutViewModel
            {
                FullName = defaultFullName
            };

            if (requests == null || !requests.Any())
            {
                return vm;
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                foreach (var req in requests)
                {
                    if (req == null || req.ProductId <= 0 || req.Quantity <= 0)
                        continue;

                    var product = db.Products
                        .Include(p => p.ProductImages)
                        .FirstOrDefault(p => p.ProductId == req.ProductId);

                    if (product == null || !string.Equals(product.Status, "active", StringComparison.OrdinalIgnoreCase))
                        continue;

                    bool hasVariants = db.ProductVariants.Any(v => v.ProductId == product.ProductId);

                    decimal unitPrice;
                    int stockQty;
                    string variantName = null;
                    string imageUrl = ResolveProductImage(product, null);

                    if (hasVariants)
                    {
                        if (!req.VariantId.HasValue)
                            continue;

                        var variant = db.ProductVariants.FirstOrDefault(v =>
                            v.ProductId == product.ProductId && v.VariantId == req.VariantId.Value);

                        if (variant == null || variant.StockQuantity <= 0)
                            continue;

                        unitPrice = variant.Price;
                        stockQty = variant.StockQuantity;
                        variantName = variant.VariantName;
                        imageUrl = ResolveProductImage(product, variant);
                    }
                    else
                    {
                        if (req.VariantId.HasValue || product.StockQuantity <= 0)
                            continue;

                        unitPrice = product.Price;
                        stockQty = product.StockQuantity;
                    }

                    int clampedQty = Math.Min(Math.Max(1, req.Quantity), Math.Min(stockQty, 99));

                    vm.Items.Add(new CheckoutLineViewModel
                    {
                        ProductId = product.ProductId,
                        ProductName = product.ProductName,
                        VariantId = req.VariantId,
                        VariantName = variantName,
                        ImageUrl = imageUrl,
                        UnitPrice = unitPrice,
                        StockQuantity = stockQty,
                        Quantity = clampedQty
                    });
                }
            }

            vm.ShippingFee = CalculateShippingFee(vm.Subtotal);
            return vm;
        }

        public List<CheckoutItemRequest> GetPendingRequestsFromUserCart(long userId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.CartItems
                    .Where(c => c.UserId == userId && c.Quantity > 0)
                    .Select(c => new CheckoutItemRequest
                    {
                        ProductId = c.ProductId,
                        VariantId = c.VariantId,
                        Quantity = c.Quantity
                    })
                    .ToList();
            }
        }

        public PlaceOrderResult PlaceOrder(
            long accountId,
            long? userId,
            CheckoutViewModel model,
            List<CheckoutItemRequest> requests)
        {
            if (requests == null || !requests.Any())
            {
                return new PlaceOrderResult
                {
                    Success = false,
                    ErrorMessage = "Không có sản phẩm nào để thanh toán."
                };
            }

            string paymentMethod = (model.PaymentMethod ?? "COD").Trim().ToUpperInvariant();
            if (!AllowedPaymentMethods.Contains(paymentMethod))
            {
                return new PlaceOrderResult
                {
                    Success = false,
                    ErrorMessage = "Phương thức thanh toán không hợp lệ."
                };
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    var account = db.Accounts.FirstOrDefault(a => a.AccountId == accountId && a.Status == "active");
                    if (account == null)
                    {
                        throw new InvalidOperationException("Tài khoản không hợp lệ hoặc đã bị khóa.");
                    }

                    var now = DateTime.Now;
                    decimal subtotal = 0m;
                    var detailEntities = new List<OrderDetail>();

                    var normalizedRequests = requests
                        .Where(x => x != null && x.ProductId > 0 && x.Quantity > 0)
                        .GroupBy(x => new { x.ProductId, x.VariantId })
                        .Select(g => new CheckoutItemRequest
                        {
                            ProductId = g.Key.ProductId,
                            VariantId = g.Key.VariantId,
                            Quantity = g.Sum(i => i.Quantity)
                        })
                        .ToList();

                    if (!normalizedRequests.Any())
                    {
                        throw new InvalidOperationException("Danh sách sản phẩm thanh toán không hợp lệ.");
                    }

                    foreach (var req in normalizedRequests)
                    {
                        var product = db.Products
                            .Include(p => p.ProductImages)
                            .FirstOrDefault(p => p.ProductId == req.ProductId);

                        if (product == null || !string.Equals(product.Status, "active", StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException(
                                string.Format("Sản phẩm (ID: {0}) không tồn tại hoặc đã ngừng kinh doanh.", req.ProductId));
                        }

                        bool hasVariants = db.ProductVariants.Any(v => v.ProductId == product.ProductId);
                        decimal unitPrice;
                        string variantNameSnapshot = null;
                        string imageSnapshot;

                        if (hasVariants)
                        {
                            if (!req.VariantId.HasValue)
                            {
                                throw new InvalidOperationException(
                                    string.Format("Sản phẩm \"{0}\" yêu cầu chọn phiên bản.", product.ProductName));
                            }

                            var variant = db.ProductVariants.FirstOrDefault(v =>
                                v.ProductId == product.ProductId && v.VariantId == req.VariantId.Value);

                            if (variant == null)
                            {
                                throw new InvalidOperationException(
                                    string.Format("Phiên bản của sản phẩm \"{0}\" không tồn tại.", product.ProductName));
                            }

                            if (variant.StockQuantity < req.Quantity)
                            {
                                throw new InvalidOperationException(
                                    string.Format("Sản phẩm \"{0} ({1})\" chỉ còn {2} sản phẩm trong kho.",
                                        product.ProductName, variant.VariantName, Math.Max(0, variant.StockQuantity)));
                            }

                            unitPrice = variant.Price;
                            variantNameSnapshot = variant.VariantName;
                            imageSnapshot = ResolveProductImage(product, variant);

                            variant.StockQuantity -= req.Quantity;
                            variant.UpdatedAt = now;
                        }
                        else
                        {
                            if (req.VariantId.HasValue)
                            {
                                throw new InvalidOperationException(
                                    string.Format("Sản phẩm \"{0}\" không có biến thể.", product.ProductName));
                            }

                            if (product.StockQuantity < req.Quantity)
                            {
                                throw new InvalidOperationException(
                                    string.Format("Sản phẩm \"{0}\" chỉ còn {1} sản phẩm trong kho.",
                                        product.ProductName, Math.Max(0, product.StockQuantity)));
                            }

                            unitPrice = product.Price;
                            imageSnapshot = ResolveProductImage(product, null);

                            product.StockQuantity -= req.Quantity;
                        }

                        product.SoldCount += req.Quantity;
                        product.UpdatedAt = now;

                        decimal lineTotal = unitPrice * req.Quantity;
                        subtotal += lineTotal;

                        detailEntities.Add(new OrderDetail
                        {
                            ProductId = product.ProductId,
                            VariantId = req.VariantId,
                            ProductNameSnapshot = product.ProductName,
                            VariantNameSnapshot = variantNameSnapshot,
                            ImageUrlSnapshot = imageSnapshot,
                            UnitPrice = unitPrice,
                            Quantity = req.Quantity,
                            LineTotal = lineTotal,
                            CreatedAt = now
                        });
                    }

                    decimal shippingFee = CalculateShippingFee(subtotal);
                    decimal discountAmount = 0m;
                    decimal totalAmount = subtotal + shippingFee - discountAmount;

                    var order = new Order
                    {
                        OrderCode = "TMP" + now.Ticks,
                        AccountId = accountId,
                        ShippingName = model.FullName.Trim(),
                        ShippingPhone = model.PhoneNumber.Trim(),
                        ShippingAddress = model.ShippingAddress.Trim(),
                        PaymentMethod = paymentMethod,
                        PaymentStatus = "unpaid",
                        OrderStatus = "pending",
                        Subtotal = subtotal,
                        ShippingFee = shippingFee,
                        DiscountAmount = discountAmount,
                        TotalAmount = totalAmount,
                        Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim(),
                        CreatedAt = now,
                        UpdatedAt = now
                    };

                    db.Orders.Add(order);
                    db.SaveChanges();

                    order.OrderCode = string.Format("DH{0:yyyyMMdd}{1:D5}", now, order.OrderId);

                    foreach (var detail in detailEntities)
                    {
                        detail.OrderId = order.OrderId;
                        db.OrderDetails.Add(detail);
                    }

                    if (userId.HasValue && userId.Value > 0)
                    {
                        var userCartItems = db.CartItems.Where(c => c.UserId == userId.Value).ToList();
                        foreach (var req in normalizedRequests)
                        {
                            var cartRow = userCartItems.FirstOrDefault(c =>
                                c.ProductId == req.ProductId && c.VariantId == req.VariantId);

                            if (cartRow != null)
                            {
                                if (cartRow.Quantity <= req.Quantity)
                                {
                                    db.CartItems.Remove(cartRow);
                                }
                                else
                                {
                                    cartRow.Quantity -= req.Quantity;
                                    cartRow.UpdatedAt = now;
                                }
                            }
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    return new PlaceOrderResult
                    {
                        Success = true,
                        OrderId = order.OrderId,
                        OrderCode = order.OrderCode
                    };
                }
                catch (InvalidOperationException ex)
                {
                    transaction.Rollback();
                    return new PlaceOrderResult
                    {
                        Success = false,
                        ErrorMessage = ex.Message
                    };
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    System.Diagnostics.Trace.TraceError(ex.ToString());
                    return new PlaceOrderResult
                    {
                        Success = false,
                        ErrorMessage = "Không thể tạo đơn hàng lúc này. Giao dịch đã được hoàn tác, vui lòng thử lại."
                    };
                }
            }
        }

        public OrderSuccessViewModel GetOrderConfirmation(long orderId, long accountId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var order = db.Orders
                    .Include(o => o.OrderDetails)
                    .FirstOrDefault(o => o.OrderId == orderId && o.AccountId == accountId);

                if (order == null)
                    return null;

                return new OrderSuccessViewModel
                {
                    OrderId = order.OrderId,
                    OrderCode = order.OrderCode,
                    FullName = order.ShippingName,
                    PhoneNumber = order.ShippingPhone,
                    ShippingAddress = order.ShippingAddress,
                    PaymentMethod = order.PaymentMethod,
                    OrderStatus = order.OrderStatus,
                    Subtotal = order.Subtotal,
                    ShippingFee = order.ShippingFee,
                    TotalAmount = order.TotalAmount,
                    CreatedAt = order.CreatedAt,
                    Items = order.OrderDetails.Select(d => new OrderSuccessItemViewModel
                    {
                        ProductName = d.ProductNameSnapshot,
                        VariantName = d.VariantNameSnapshot,
                        UnitPrice = d.UnitPrice,
                        Quantity = d.Quantity,
                        LineTotal = d.LineTotal
                    }).ToList()
                };
            }
        }

        public static decimal CalculateShippingFee(decimal subtotal)
        {
            return (subtotal >= 2000000m || subtotal == 0m) ? 0m : 30000m;
        }

        private static string ResolveProductImage(Product product, ProductVariant variant)
        {
            if (variant != null && !string.IsNullOrWhiteSpace(variant.ImageUrl))
                return variant.ImageUrl;

            if (!string.IsNullOrWhiteSpace(product.ImageUrl))
                return product.ImageUrl;

            var galleryImg = product.ProductImages?
                .Select(i => i.ImageUrl)
                .FirstOrDefault(u => !string.IsNullOrWhiteSpace(u));

            return string.IsNullOrWhiteSpace(galleryImg) ? "/images/fallback.jpg" : galleryImg;
        }
    }
}