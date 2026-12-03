using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly Lap_Trinh_Web_Final_Project_Entities db =
            new Lap_Trinh_Web_Final_Project_Entities();

        [HttpGet]
        public ActionResult Index(
            string items,
            long? productId,
            long? variantId,
            int quantity = 1)
        {
            long accountId;
            long userId;

            if (!TryGetLogin(out accountId, out userId))
            {
                return RedirectToAction("Index", "Login", new
                {
                    area = "Store",
                    returnUrl = Request.RawUrl
                });
            }

            bool buyNow = productId.HasValue;

            var model = new CheckoutViewModel
            {
                Source = buyNow ? "buyNow" : "cart",
                SelectedItems = items,
                BuyNowProductId = productId,
                BuyNowVariantId = variantId,
                BuyNowQuantity = Math.Max(quantity, 1),
                PaymentMethod = "COD"
            };

            LoadReceiver(model, accountId);

            try
            {
                model.Items = LoadCheckoutLines(
                    userId,
                    model.Source,
                    items,
                    productId,
                    variantId,
                    quantity);

                if (!model.Items.Any())
                {
                    TempData["Warning"] =
                        "Không có sản phẩm hợp lệ để thanh toán.";

                    return RedirectToAction(
                        "Index", "Cart", new
                        {
                            area = "Store"
                        });
                }

                CalculateTotals(model);
                return View(model);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;

                return RedirectToAction(
                    "Index", "Cart", new
                    {
                        area = "Store"
                    });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PlaceOrder(CheckoutViewModel model)
        {
            long accountId;
            long userId;

            if (!TryGetLogin(out accountId, out userId))
            {
                string returnUrl = Url.Action("Index", "Checkout", new
                {
                    area = "Store",
                    items = model.SelectedItems,
                    productId = model.BuyNowProductId,
                    variantId = model.BuyNowVariantId,
                    quantity = model.BuyNowQuantity
                });

                return RedirectToAction("Index", "Login", new
                {
                    area = "Store",
                    returnUrl = returnUrl
                });
            }

            ComposeShippingAddress(model);

            if ((model.ShippingAddress ?? "").Length > 500)
            {
                ModelState.AddModelError(
                    "ShippingAddress",
                    "Địa chỉ giao hàng không được vượt quá 500 ký tự.");
            }

            if (!Regex.IsMatch(
                model.ReceiverPhone ?? "",
                @"^[0-9+\s().-]{9,20}$"))
            {
                ModelState.AddModelError(
                    "ReceiverPhone",
                    "Số điện thoại chưa đúng định dạng.");
            }

            if (model.PaymentMethod != "COD" &&
                model.PaymentMethod != "BANK_TRANSFER")
            {
                ModelState.AddModelError(
                    "PaymentMethod",
                    "Phương thức thanh toán không hợp lệ.");
            }

            if (!ModelState.IsValid)
            {
                string message = ModelState.Values
                    .SelectMany(x => x.Errors)
                    .Select(x => string.IsNullOrWhiteSpace(x.ErrorMessage)
                        ? "Thông tin đặt hàng chưa hợp lệ."
                        : x.ErrorMessage)
                    .FirstOrDefault();

                TempData["Error"] =
                    message ?? "Vui lòng kiểm tra lại thông tin đặt hàng.";

                return RebuildCheckout(model, userId, accountId);
            }

            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    var lines = LoadCheckoutLines(
                        userId,
                        model.Source,
                        model.SelectedItems,
                        model.BuyNowProductId,
                        model.BuyNowVariantId,
                        model.BuyNowQuantity);

                    if (!lines.Any())
                    {
                        throw new InvalidOperationException(
                            "Không có sản phẩm hợp lệ để đặt hàng.");
                    }

                    foreach (var line in lines)
                    {
                        var product = db.Products.SingleOrDefault(
                            x => x.ProductId == line.ProductId);

                        if (product == null ||
                            !string.Equals(
                                product.Status,
                                "active",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException(
                                "Sản phẩm \"" + line.ProductName +
                                "\" đã bị ẩn hoặc ngừng kinh doanh. Đơn hàng chưa được tạo; vui lòng quay lại giỏ hàng.");
                        }

                        int stock;

                        if (line.VariantId.HasValue)
                        {
                            var variant = db.ProductVariants.SingleOrDefault(x =>
                                x.VariantId == line.VariantId.Value &&
                                x.ProductId == line.ProductId);

                            if (variant == null)
                            {
                                throw new InvalidOperationException(
                                    "Phiên bản sản phẩm không hợp lệ.");
                            }

                            stock = Math.Min(
                                variant.StockQuantity,
                                product.StockQuantity);
                        }
                        else
                        {
                            stock = product.StockQuantity;
                        }

                        if (line.Quantity < 1 || line.Quantity > stock)
                        {
                            throw new InvalidOperationException(
                                "Sản phẩm \"" + line.ProductName +
                                "\" không đủ tồn kho. Vui lòng quay lại giỏ hàng.");
                        }
                    }

                    decimal subtotal = lines.Sum(x => x.LineTotal);
                    decimal shippingFee =
                        subtotal >= 1000000m ? 0m : 30000m;
                    decimal discount = 0m;
                    DateTime now = VietnamNow();

                    var order = new Order
                    {
                        OrderCode = CreateOrderCode(lines[0].ProductId, now),
                        AccountId = accountId,
                        ShippingName = model.ReceiverName.Trim(),
                        ShippingPhone = model.ReceiverPhone.Trim(),
                        ShippingAddress = model.ShippingAddress.Trim(),
                        PaymentMethod = model.PaymentMethod,

                        // Database hiện tại có PaymentStatus = "Pending".
                        PaymentStatus = "Pending",
                        OrderStatus = "Pending",

                        Subtotal = subtotal,
                        ShippingFee = shippingFee,
                        DiscountAmount = discount,
                        TotalAmount = subtotal + shippingFee - discount,
                        Note = string.IsNullOrWhiteSpace(model.Note)
                            ? null
                            : model.Note.Trim(),
                        CreatedAt = now
                    };

                    db.Orders.Add(order);
                    db.SaveChanges();

                    foreach (var line in lines)
                    {
                        var product = db.Products.Single(
                            x => x.ProductId == line.ProductId);

                        if (line.VariantId.HasValue)
                        {
                            var variant = db.ProductVariants.Single(x =>
                                x.VariantId == line.VariantId.Value &&
                                x.ProductId == line.ProductId);

                            variant.StockQuantity -= line.Quantity;
                            product.StockQuantity -= line.Quantity;
                        }
                        else
                        {
                            product.StockQuantity -= line.Quantity;
                        }

                        product.SoldCount += line.Quantity;

                        db.OrderDetails.Add(new OrderDetail
                        {
                            OrderId = order.OrderId,
                            ProductId = line.ProductId,
                            VariantId = line.VariantId,
                            ProductNameSnapshot = line.ProductName,
                            VariantNameSnapshot = line.VariantName,
                            ImageUrlSnapshot = line.ImageUrl,
                            UnitPrice = line.UnitPrice,
                            Quantity = line.Quantity,
                            LineTotal = line.LineTotal,
                            CreatedAt = now
                        });
                    }

                    if (model.Source == "cart")
                    {
                        foreach (var selected in
                            ParseSelectedItems(model.SelectedItems))
                        {
                            var cartItem = db.CartItems.FirstOrDefault(x =>
                                x.UserId == userId &&
                                x.ProductId == selected.ProductId &&
                                x.VariantId == selected.VariantId);

                            if (cartItem != null)
                                db.CartItems.Remove(cartItem);
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    return RedirectToAction("Success", new
                    {
                        orderCode = order.OrderCode
                    });
                }
                catch (InvalidOperationException ex)
                {
                    transaction.Rollback();
                    TempData["Error"] = ex.Message;

                    return RebuildCheckout(model, userId, accountId);
                }
                catch (Exception ex)
                {
                    try
                    {
                        transaction.Rollback();
                    }
                    catch
                    {
                        // Ghi nhận lỗi ban đầu bên dưới.
                    }

                    System.Diagnostics.Trace.TraceError(
                        "Checkout PlaceOrder failed: " + ex);

#if DEBUG
                    TempData["Error"] =
                        "Lỗi đặt hàng: " + ex.GetBaseException().Message;
#else
                    TempData["Error"] =
                        "Đặt hàng chưa thành công. Vui lòng thử lại.";
#endif

                    return RebuildCheckout(model, userId, accountId);
                }
            }
        }

        [HttpGet]
        public ActionResult Success(string orderCode)
        {
            long accountId;
            long userId;

            if (!TryGetLogin(out accountId, out userId))
            {
                return RedirectToAction("Index", "Login", new
                {
                    area = "Store",
                    returnUrl = Request.RawUrl
                });
            }

            var order = db.Orders
                .Include(x => x.OrderDetails)
                .FirstOrDefault(x =>
                    x.AccountId == accountId &&
                    x.OrderCode == orderCode);

            if (order == null)
                return HttpNotFound();

            var model = new CheckoutSuccessViewModel
            {
                OrderId = order.OrderId,
                OrderCode = order.OrderCode,
                ReceiverName = order.ShippingName,
                ReceiverPhone = order.ShippingPhone,
                ShippingAddress = order.ShippingAddress,
                PaymentMethod = order.PaymentMethod,
                PaymentStatus = order.PaymentStatus,
                OrderStatus = order.OrderStatus,
                TotalAmount = order.TotalAmount,
                Items = order.OrderDetails.Select(x =>
                    new CheckoutLineViewModel
                    {
                        ProductId = x.ProductId,
                        VariantId = x.VariantId,
                        ProductName = x.ProductNameSnapshot,
                        VariantName = x.VariantNameSnapshot,
                        ImageUrl = x.ImageUrlSnapshot,
                        UnitPrice = x.UnitPrice,
                        Quantity = x.Quantity
                    }).ToList()
            };

            return View(model);
        }

        private ActionResult RebuildCheckout(
            CheckoutViewModel model,
            long userId,
            long accountId)
        {
            LoadReceiver(model, accountId);

            try
            {
                model.Items = LoadCheckoutLines(
                    userId,
                    model.Source,
                    model.SelectedItems,
                    model.BuyNowProductId,
                    model.BuyNowVariantId,
                    model.BuyNowQuantity);

                CalculateTotals(model);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                model.Items = new List<CheckoutLineViewModel>();
                CalculateTotals(model);
            }

            return View("Index", model);
        }

        private List<CheckoutLineViewModel> LoadCheckoutLines(
            long userId,
            string source,
            string selectedItems,
            long? buyNowProductId,
            long? buyNowVariantId,
            int buyNowQuantity)
        {
            var result = new List<CheckoutLineViewModel>();

            if (source == "buyNow" && buyNowProductId.HasValue)
            {
                AddProductLine(
                    result,
                    buyNowProductId.Value,
                    buyNowVariantId,
                    Math.Max(1, buyNowQuantity));

                return result;
            }

            var selectedItemsList = ParseSelectedItems(selectedItems)
                .GroupBy(x => new { x.ProductId, x.VariantId })
                .Select(x => x.First())
                .ToList();

            foreach (var selected in selectedItemsList)
            {
                var cartItem = db.CartItems.FirstOrDefault(x =>
                    x.UserId == userId &&
                    x.ProductId == selected.ProductId &&
                    x.VariantId == selected.VariantId);

                if (cartItem == null)
                {
                    throw new InvalidOperationException(
                        "Một sản phẩm đã chọn không còn trong giỏ hàng. " +
                        "Vui lòng quay lại giỏ và thử lại.");
                }

                AddProductLine(
                    result,
                    cartItem.ProductId,
                    cartItem.VariantId,
                    cartItem.Quantity);
            }

            return result;
        }

        private void AddProductLine(
            List<CheckoutLineViewModel> lines,
            long productId,
            long? variantId,
            int quantity)
        {
            var product = db.Products.SingleOrDefault(
                x => x.ProductId == productId);

            if (product == null ||
                !string.Equals(
                    product.Status,
                    "active",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    product == null
                        ? "Sản phẩm không còn tồn tại. Vui lòng kiểm tra lại giỏ hàng."
                        : "Sản phẩm \"" + product.ProductName +
                          "\" đã bị ẩn hoặc ngừng kinh doanh. Vui lòng quay lại giỏ hàng.");
            }

            ProductVariant variant = null;

            if (variantId.HasValue)
            {
                variant = db.ProductVariants.SingleOrDefault(x =>
                    x.VariantId == variantId.Value &&
                    x.ProductId == productId);

                if (variant == null)
                {
                    throw new InvalidOperationException(
                        "Phiên bản sản phẩm không hợp lệ.");
                }
            }

            lines.Add(new CheckoutLineViewModel
            {
                ProductId = product.ProductId,
                VariantId = variantId,
                ProductName = product.ProductName,
                VariantName = variant == null ? null : variant.VariantName,
                ImageUrl = variant != null &&
                           !string.IsNullOrWhiteSpace(variant.ImageUrl)
                    ? variant.ImageUrl
                    : product.ImageUrl,
                UnitPrice = variant == null ? product.Price : variant.Price,
                Quantity = quantity,
                AvailableStock = variant == null
                    ? product.StockQuantity
                    : Math.Min(
                        variant.StockQuantity,
                        product.StockQuantity)
            });
        }

        private void LoadReceiver(
            CheckoutViewModel model,
            long accountId)
        {
            model.SavedAddresses = LoadSavedAddresses(accountId);

            CheckoutAddressViewModel selected = null;

            if (model.SelectedAddressId.HasValue)
            {
                selected = model.SavedAddresses.FirstOrDefault(x =>
                    x.AddressId == model.SelectedAddressId.Value);
            }

            if (selected == null)
            {
                selected = model.SavedAddresses.FirstOrDefault(x => x.IsDefault)
                    ?? model.SavedAddresses.FirstOrDefault();
            }

            if (selected != null)
            {
                model.SelectedAddressId = selected.AddressId;

                if (string.IsNullOrWhiteSpace(model.ReceiverName))
                    model.ReceiverName = selected.ReceiverName;

                if (string.IsNullOrWhiteSpace(model.ReceiverPhone))
                    model.ReceiverPhone = selected.Phone;

                if (string.IsNullOrWhiteSpace(model.StreetAddress))
                    model.StreetAddress = selected.StreetAddress;

                if (string.IsNullOrWhiteSpace(model.Province))
                    model.Province = selected.Province;

                if (string.IsNullOrWhiteSpace(model.District))
                    model.District = selected.District;

                if (string.IsNullOrWhiteSpace(model.Ward))
                    model.Ward = selected.Ward;
            }
            else
            {
                var user = db.Users.FirstOrDefault(
                    x => x.AccountId == accountId);

                if (user != null)
                {
                    if (string.IsNullOrWhiteSpace(model.ReceiverName))
                        model.ReceiverName = user.FullName;

                    if (string.IsNullOrWhiteSpace(model.ReceiverPhone))
                        model.ReceiverPhone = user.Phone;

                    if (string.IsNullOrWhiteSpace(model.StreetAddress))
                        model.StreetAddress = user.Address;
                }
            }

            ComposeShippingAddress(model);
        }

        private List<CheckoutAddressViewModel> LoadSavedAddresses(
            long accountId)
        {
            var result = new List<CheckoutAddressViewModel>();
            var connection = db.Database.Connection;
            bool closeAfter = connection.State != ConnectionState.Open;

            if (closeAfter)
                connection.Open();

            try
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                        SELECT AddressId, RecipientName, Phone,
                               StreetAddress, Province, District, Ward, IsDefault
                        FROM dbo.UserAddresses
                        WHERE AccountId = @AccountId
                        ORDER BY IsDefault DESC, CreatedAt DESC, AddressId DESC";

                    var parameter = command.CreateParameter();
                    parameter.ParameterName = "@AccountId";
                    parameter.DbType = DbType.Int64;
                    parameter.Value = accountId;
                    command.Parameters.Add(parameter);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new CheckoutAddressViewModel
                            {
                                AddressId = Convert.ToInt64(reader["AddressId"]),
                                ReceiverName = Convert.ToString(reader["RecipientName"]),
                                Phone = Convert.ToString(reader["Phone"]),
                                StreetAddress = Convert.ToString(reader["StreetAddress"]),
                                Province = Convert.ToString(reader["Province"]),
                                District = Convert.ToString(reader["District"]),
                                Ward = Convert.ToString(reader["Ward"]),
                                IsDefault = Convert.ToBoolean(reader["IsDefault"])
                            });
                        }
                    }
                }
            }
            finally
            {
                if (closeAfter)
                    connection.Close();
            }

            return result;
        }

        private static void ComposeShippingAddress(
            CheckoutViewModel model)
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(model.StreetAddress))
                parts.Add(model.StreetAddress.Trim());

            if (!string.IsNullOrWhiteSpace(model.Ward))
                parts.Add(model.Ward.Trim());

            if (!string.IsNullOrWhiteSpace(model.District))
                parts.Add(model.District.Trim());

            if (!string.IsNullOrWhiteSpace(model.Province))
                parts.Add(model.Province.Trim());

            model.ShippingAddress = string.Join(", ", parts);
        }

        private void CalculateTotals(CheckoutViewModel model)
        {
            if (model.Items == null)
                model.Items = new List<CheckoutLineViewModel>();

            model.Subtotal = model.Items.Sum(x => x.LineTotal);
            model.ShippingFee =
                model.Subtotal >= 1000000m ? 0m : 30000m;
            model.DiscountAmount = 0m;
        }

        private static List<SelectedCartItem> ParseSelectedItems(
            string value)
        {
            var result = new List<SelectedCartItem>();

            if (string.IsNullOrWhiteSpace(value))
                return result;

            foreach (string row in value.Split(
                new[] { ',' },
                StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = row.Split(':');
                long productId;
                long variantId;

                if (parts.Length < 2 ||
                    !long.TryParse(parts[0], out productId) ||
                    productId <= 0)
                {
                    continue;
                }

                long? parsedVariantId = null;

                if (!string.IsNullOrWhiteSpace(parts[1]))
                {
                    if (!long.TryParse(parts[1], out variantId) ||
                        variantId <= 0)
                    {
                        continue;
                    }

                    parsedVariantId = variantId;
                }

                result.Add(new SelectedCartItem
                {
                    ProductId = productId,
                    VariantId = parsedVariantId
                });
            }

            return result;
        }

        private bool TryGetLogin(
            out long accountId,
            out long userId)
        {
            accountId = 0;
            userId = 0;

            return Session["AccountId"] != null &&
                   Session["UserId"] != null &&
                   long.TryParse(
                       Session["AccountId"].ToString(),
                       out accountId) &&
                   long.TryParse(
                       Session["UserId"].ToString(),
                       out userId);
        }

        private string CreateOrderCode(
            long firstProductId,
            DateTime now)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

            string prefix = "DH-" +
                            now.ToString("yyMMdd") +
                            "-" +
                            firstProductId +
                            "-";

            int randomLength = Math.Max(
                2,
                Math.Min(6, 32 - prefix.Length));

            var random = new Random(Guid.NewGuid().GetHashCode());
            string code;

            do
            {
                code = prefix + new string(
                    Enumerable.Range(0, randomLength)
                        .Select(_ => chars[random.Next(chars.Length)])
                        .ToArray());
            }
            while (db.Orders.Any(x => x.OrderCode == code));

            return code;
        }

        private static DateTime VietnamNow()
        {
            TimeZoneInfo zone =
                TimeZoneInfo.FindSystemTimeZoneById(
                    "SE Asia Standard Time");

            return TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow,
                zone);
        }

        private sealed class SelectedCartItem
        {
            public long ProductId
            {
                get; set;
            }
            public long? VariantId
            {
                get; set;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}
