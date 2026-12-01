<<<<<<< HEAD
﻿using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Services;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Policy;
using System.Web;
using System.Web.Mvc;
using static System.Collections.Specialized.BitVector32;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers.Auth
{
    public class CheckoutController : Controller
    {
        private const string PendingCheckoutSessionKey = "STORE_PENDING_CHECKOUT_ITEMS";

        // TODO: Thay bằng service thực tế của dự án (IProductService / IOrderService / ICartService)
        // private readonly IStoreProductService productService;
        // private readonly IOrderService orderService;

        // Nhận danh sách item đã tick chọn từ cart.js qua AJAX POST trước khi điều hướng sang GET /Store/Checkout
        [HttpPost]
        public ActionResult Prepare(List<CheckoutItemRequest> items)
        {
            var validItems = (items ?? new List<CheckoutItemRequest>())
                .Where(x => x != null && x.ProductId > 0 && x.Quantity > 0)
                .GroupBy(x => new { x.ProductId, x.VariantId })
                .Select(g => new CheckoutItemRequest
                {
                    ProductId = g.Key.ProductId,
                    VariantId = g.Key.VariantId,
                    Quantity = Math.Min(g.Sum(i => i.Quantity), 99)
                })
                .ToList();

            if (!validItems.Any())
            {
                return Json(new
                {
                    success = false,
                    message = "Vui lòng chọn ít nhất một sản phẩm để thanh toán."
                });
            }

            Session[PendingCheckoutSessionKey] = JsonConvert.SerializeObject(validItems);

            return Json(new
            {
                success = true,
                redirectUrl = Url.Action("Index", "Checkout", new { area = "Store" })
            });
        }

        [HttpGet]
        public ActionResult Index()
        {
            var rawItems = LoadPendingItems();
            if (!rawItems.Any())
            {
                TempData["Warning"] = "Không có sản phẩm nào trong danh sách thanh toán.";
                return RedirectToAction("Index", "Cart", new { area = "Store" });
            }

            var vm = BuildCheckoutViewModel(rawItems);
            if (!vm.Items.Any())
            {
                TempData["Warning"] = "Các sản phẩm đã chọn hiện không khả dụng hoặc hết hàng.";
                return RedirectToAction("Index", "Cart", new { area = "Store" });
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(CheckoutViewModel model)
        {
            var rawItems = LoadPendingItems();
            var freshVm = BuildCheckoutViewModel(rawItems);
            model.Items = freshVm.Items;
            model.ShippingFee = freshVm.ShippingFee;

            if (!model.Items.Any())
            {
                TempData["Warning"] = "Giỏ hàng thanh toán trống hoặc sản phẩm đã hết hàng.";
                return RedirectToAction("Index", "Cart", new { area = "Store" });
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Kiểm tra lại tồn kho từng dòng từ DB/service
            foreach (var line in model.Items)
            {
                if (line.StockQuantity <= 0 || line.Quantity > line.StockQuantity)
                {
                    ModelState.AddModelError(string.Empty,
                        string.Format("Sản phẩm \"{0}\" chỉ còn tối đa {1} sản phẩm trong kho.",
                            line.ProductName, Math.Max(0, line.StockQuantity)));
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // TODO: Gọi service lưu Order + OrderDetail trong DB transaction và trừ tồn kho / xóa item đã mua khỏi giỏ
                string generatedOrderCode = "DH" + DateTime.Now.ToString("yyyyMMddHHmmss");

                Session.Remove(PendingCheckoutSessionKey);

                TempData["LastOrder"] = JsonConvert.SerializeObject(new OrderSuccessViewModel
                {
                    OrderCode = generatedOrderCode,
                    FullName = model.FullName,
                    PhoneNumber = model.PhoneNumber,
                    ShippingAddress = model.ShippingAddress,
                    PaymentMethod = model.PaymentMethod,
                    TotalAmount = model.TotalAmount
                });

                return RedirectToAction("Success", "Checkout", new { area = "Store" });
            }
            catch (Exception)
            {
                ModelState.AddModelError(string.Empty, "Không thể tạo đơn hàng lúc này. Vui lòng thử lại.");
                return View(model);
            }
        }

        [HttpGet]
        public ActionResult Success()
        {
            var raw = TempData["LastOrder"] as string;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return RedirectToAction("Index", "Home", new { area = "Store" });
            }

            var successVm = JsonConvert.DeserializeObject<OrderSuccessViewModel>(raw);
            return View(successVm);
        }

        private List<CheckoutItemRequest> LoadPendingItems()
        {
            var json = Session[PendingCheckoutSessionKey] as string;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    return JsonConvert.DeserializeObject<List<CheckoutItemRequest>>(json)
                           ?? new List<CheckoutItemRequest>();
                }
                catch
                {
                    return new List<CheckoutItemRequest>();
                }
            }

            // Fallback nếu người dùng mở trực tiếp /Store/Checkout mà chưa qua Prepare:
            // có thể lấy từ giỏ khách / giỏ user hiện tại nếu bạn muốn
            return new List<CheckoutItemRequest>();
        }

        private CheckoutViewModel BuildCheckoutViewModel(List<CheckoutItemRequest> rawItems)
        {
            var vm = new CheckoutViewModel();
            if (rawItems == null || !rawItems.Any())
            {
                return vm;
            }

            foreach (var req in rawItems)
            {
                // Thay bằng hàm lấy thông tin sản phẩm/biến thể chuẩn từ DB của bạn (VD: productService.LayThongTinThemGio(...))
                // Lưu ý: luôn lấy giá và tồn kho từ DB, không lấy từ client.
                var info = GetProductCheckoutInfoFromDb(req.ProductId, req.VariantId);
                if (info == null || info.StockQuantity <= 0)
                {
                    continue;
                }

                int qty = Math.Min(Math.Max(1, req.Quantity), Math.Min(info.StockQuantity, 99));

                vm.Items.Add(new CheckoutLineViewModel
                {
                    ProductId = req.ProductId,
                    ProductName = info.ProductName,
                    VariantId = req.VariantId,
                    VariantName = info.VariantName,
                    ImageUrl = info.ImageUrl,
                    UnitPrice = info.UnitPrice,
                    StockQuantity = info.StockQuantity,
                    Quantity = qty
                });
            }

            vm.ShippingFee = vm.Subtotal >= 2000000m || vm.Subtotal == 0m ? 0m : 30000m;
            return vm;
        }

        // Helper tạm để bạn nối đúng sang service/repository của dự án
        private readonly ProductService _productService = new ProductService();

        private CheckoutLineViewModel GetProductCheckoutInfoFromDb(long productId, long? variantId)
        {
            return _productService.LayThongTinThanhToan(productId, variantId);
        }
    }
=======
﻿using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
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
                                "Một sản phẩm không còn được kinh doanh.");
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
                        OrderCode = CreateOrderCode(
                            lines[0].ProductId,
                            now),
                        AccountId = accountId,
                        ShippingName = model.ReceiverName.Trim(),
                        ShippingPhone = model.ReceiverPhone.Trim(),
                        ShippingAddress = model.ShippingAddress.Trim(),
                        PaymentMethod = model.PaymentMethod,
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
                    "Sản phẩm không còn được kinh doanh.");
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
                VariantName = variant == null
                    ? null
                    : variant.VariantName,
                ImageUrl = variant != null &&
                           !string.IsNullOrWhiteSpace(variant.ImageUrl)
                    ? variant.ImageUrl
                    : product.ImageUrl,
                UnitPrice = variant == null
                    ? product.Price
                    : variant.Price,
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
            var user = db.Users.FirstOrDefault(
                x => x.AccountId == accountId);

            if (user == null)
                return;

            if (string.IsNullOrWhiteSpace(model.ReceiverName))
                model.ReceiverName = user.FullName;

            if (string.IsNullOrWhiteSpace(model.ReceiverPhone))
                model.ReceiverPhone = user.Phone;

            if (string.IsNullOrWhiteSpace(model.ShippingAddress))
                model.ShippingAddress = user.Address;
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
>>>>>>> feature/address-book-ui
}