using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class CartController : Controller
    {
        private const string GuestCartSessionKey = "GUEST_CART";

        private readonly CartService cartService = new CartService();
        private readonly StoreProductService productService =
            new StoreProductService();

        public ActionResult Index()
        {
            List<StoreCartLineViewModel> items;

            long userId;
            if (TryGetUserId(out userId))
            {
                items = cartService.GetUserCart(userId);
            }
            else
            {
                items = GetGuestCartLines();
            }

            var viewModel = new StoreCartViewModel
            {
                Items = items,
                TotalQuantity = items
                    .Where(x => !x.IsUnavailable)
                    .Sum(x => x.Quantity),
                TotalAmount = items
                    .Where(x => !x.IsUnavailable)
                    .Sum(x => x.UnitPrice * x.Quantity)
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Add(
            long productId,
            int quantity = 1,
            long? variantId = null,
            bool buyNow = false,
            string returnUrl = null)
        {
            // Mua ngay: đi thẳng đến Checkout, không thêm vào giỏ trước.
            if (buyNow)
            {
                if (productId <= 0 || quantity < 1 || quantity > 99)
                {
                    TempData["Warning"] = "Thông tin sản phẩm hoặc số lượng không hợp lệ.";
                    return RedirectToAction(
                        "Details",
                        "Home",
                        new
                        {
                            area = "Store",
                            id = productId
                        });
                }

                string checkoutUrl = Url.Action(
                    "Index",
                    "Checkout",
                    new
                    {
                        area = "Store",
                        productId = productId,
                        variantId = variantId,
                        quantity = quantity
                    });

                long userId;
                if (!TryGetUserId(out userId))
                {
                    return RedirectToAction(
                        "Index",
                        "Login",
                        new
                        {
                            area = "Store",
                            returnUrl = checkoutUrl
                        });
                }

                return Redirect(checkoutUrl);
            }

            CartService.CartResult result =
                AddItem(productId, variantId, quantity);

            if (!result.Success)
            {
                TempData["Warning"] = result.Message;

                if (result.Message != null &&
                    result.Message.IndexOf(
                        "chọn phiên bản",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return RedirectToAction(
                        "Details",
                        "Home",
                        new
                        {
                            area = "Store",
                            id = productId
                        });
                }

                return RedirectBack(returnUrl);
            }

            TempData["Success"] = result.Message;
            return RedirectBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddAjax(
            long productId,
            int quantity = 1,
            long? variantId = null)
        {
            CartService.CartResult result =
                AddItem(productId, variantId, quantity);

            return Json(new
            {
                success = result.Success,
                message = result.Message,
                totalItems = result.TotalItems
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Update(
            long productId,
            long? variantId,
            int quantity)
        {
            long userId;

            if (TryGetUserId(out userId))
            {
                CartService.CartResult result =
                    cartService.UpdateUserItem(
                        userId,
                        productId,
                        variantId,
                        quantity);

                TempData[result.Success ? "Success" : "Warning"] =
                    result.Message;

                return RedirectToAction("Index");
            }

            return UpdateGuestItem(productId, variantId, quantity);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateAjax(
            long productId,
            long? variantId,
            int quantity)
        {
            CartService.CartResult result;
            long userId;

            if (productId <= 0 || quantity < 1 || quantity > 99)
            {
                result = new CartService.CartResult
                {
                    Success = false,
                    Message = "Số lượng không hợp lệ."
                };
            }
            else if (TryGetUserId(out userId))
            {
                result = cartService.UpdateUserItem(
                    userId,
                    productId,
                    variantId,
                    quantity);
            }
            else
            {
                result = UpdateGuestItemForAjax(
                    productId,
                    variantId,
                    quantity);
            }

            List<StoreCartLineViewModel> lines;

            if (TryGetUserId(out userId))
                lines = cartService.GetUserCart(userId);
            else
                lines = GetGuestCartLines();

            var currentLine = lines.FirstOrDefault(x =>
                x.ProductId == productId &&
                x.VariantId == variantId);

            return Json(new
            {
                success = result.Success,
                message = result.Message,
                quantity = currentLine == null ? 0 : currentLine.Quantity,
                totalItems = lines.Where(x => !x.IsUnavailable).Sum(x => x.Quantity),
                totalAmount = lines.Where(x => !x.IsUnavailable)
                    .Sum(x => x.UnitPrice * x.Quantity)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RemoveAjax(
            long productId,
            long? variantId)
        {
            CartService.CartResult result;
            long userId;

            if (TryGetUserId(out userId))
            {
                result = cartService.RemoveUserItem(
                    userId,
                    productId,
                    variantId);
            }
            else
            {
                var guestItems = GetGuestCart();

                int removed = guestItems.RemoveAll(x =>
                    x.ProductId == productId &&
                    x.VariantId == variantId);

                SaveGuestCart(guestItems);

                result = new CartService.CartResult
                {
                    Success = removed > 0,
                    Message = removed > 0
                        ? "Đã xóa sản phẩm khỏi giỏ hàng."
                        : "Không tìm thấy sản phẩm trong giỏ hàng."
                };
            }

            List<StoreCartLineViewModel> lines;

            if (TryGetUserId(out userId))
                lines = cartService.GetUserCart(userId);
            else
                lines = GetGuestCartLines();

            return Json(new
            {
                success = result.Success,
                message = result.Message,
                totalItems = lines.Where(x => !x.IsUnavailable).Sum(x => x.Quantity),
                totalAmount = lines.Where(x => !x.IsUnavailable)
                    .Sum(x => x.UnitPrice * x.Quantity)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Remove(
            long productId,
            long? variantId)
        {
            long userId;

            if (TryGetUserId(out userId))
            {
                CartService.CartResult result =
                    cartService.RemoveUserItem(
                        userId,
                        productId,
                        variantId);

                TempData[result.Success ? "Success" : "Warning"] =
                    result.Message;

                return RedirectToAction("Index");
            }

            List<GuestCartItem> items = GetGuestCart();

            int removed = items.RemoveAll(x =>
                x.ProductId == productId &&
                x.VariantId == variantId);

            SaveGuestCart(items);

            TempData[removed > 0 ? "Success" : "Warning"] =
                removed > 0
                    ? "Đã xóa sản phẩm khỏi giỏ hàng."
                    : "Không tìm thấy sản phẩm trong giỏ hàng.";

            return RedirectToAction("Index");
        }

        private CartService.CartResult AddItem(
            long productId,
            long? variantId,
            int quantity)
        {
            if (quantity < 1 || quantity > 99)
            {
                return new CartService.CartResult
                {
                    Success = false,
                    Message = "Số lượng phải từ 1 đến 99.",
                    TotalItems = GetTotalItems()
                };
            }

            long userId;

            if (TryGetUserId(out userId))
            {
                return cartService.AddUserItem(
                    userId,
                    productId,
                    variantId,
                    quantity);
            }

            string guestCartJson =
                Session[GuestCartSessionKey] as string;

            CartService.CartResult guestResult =
                cartService.AddGuestItem(
                    guestCartJson,
                    productId,
                    variantId,
                    quantity);

            if (!string.IsNullOrWhiteSpace(guestResult.GuestCartJson))
            {
                Session[GuestCartSessionKey] =
                    guestResult.GuestCartJson;
            }

            return guestResult;
        }

        private ActionResult UpdateGuestItem(
            long productId,
            long? variantId,
            int quantity)
        {
            List<GuestCartItem> items = GetGuestCart();

            GuestCartItem line = items.FirstOrDefault(x =>
                x.ProductId == productId &&
                x.VariantId == variantId);

            if (line == null)
            {
                TempData["Warning"] =
                    "Không tìm thấy sản phẩm trong giỏ hàng.";

                return RedirectToAction("Index");
            }

            if (quantity <= 0)
            {
                items.Remove(line);
                SaveGuestCart(items);

                TempData["Success"] =
                    "Đã xóa sản phẩm khỏi giỏ hàng.";

                return RedirectToAction("Index");
            }

            if (quantity > 99)
                quantity = 99;

            var product = productService.LayThongTinThemGio(
                productId,
                variantId);

            if (product == null || quantity > product.StockQuantity)
            {
                TempData["Warning"] =
                    "Số lượng yêu cầu vượt quá tồn kho hiện tại.";

                return RedirectToAction("Index");
            }

            line.Quantity = quantity;
            SaveGuestCart(items);

            TempData["Success"] = "Đã cập nhật giỏ hàng.";

            return RedirectToAction("Index");
        }

        private CartService.CartResult UpdateGuestItemForAjax(
            long productId,
            long? variantId,
            int quantity)
        {
            List<GuestCartItem> items = GetGuestCart();

            GuestCartItem line = items.FirstOrDefault(x =>
                x.ProductId == productId &&
                x.VariantId == variantId);

            if (line == null)
            {
                return new CartService.CartResult
                {
                    Success = false,
                    Message = "Không tìm thấy sản phẩm trong giỏ hàng.",
                    TotalItems = GetTotalItems()
                };
            }

            var product = productService.LayThongTinThemGio(
                productId,
                variantId);

            if (product == null || quantity > product.StockQuantity)
            {
                return new CartService.CartResult
                {
                    Success = false,
                    Message = "Số lượng yêu cầu vượt quá tồn kho hiện tại.",
                    TotalItems = GetTotalItems()
                };
            }

            line.Quantity = quantity;
            SaveGuestCart(items);

            return new CartService.CartResult
            {
                Success = true,
                Message = "Đã cập nhật số lượng.",
                TotalItems = GetTotalItems()
            };
        }

        private List<StoreCartLineViewModel> GetGuestCartLines()
        {
            List<GuestCartItem> guestItems = GetGuestCart();
            var lines = new List<StoreCartLineViewModel>();
            bool changed = false;

            foreach (GuestCartItem guestItem in guestItems.ToList())
            {
                var product = productService.LayThongTinGioHang(
                    guestItem.ProductId,
                    guestItem.VariantId);

                if (product == null || guestItem.Quantity <= 0)
                {
                    guestItems.Remove(guestItem);
                    changed = true;
                    continue;
                }

                lines.Add(new StoreCartLineViewModel
                {
                    ProductId = product.ProductId,
                    RatingAvg = product.RatingAvg,
                    RatingCount = product.RatingCount,
                    VariantId = product.VariantId,
                    ProductName = product.ProductName,
                    VariantName = product.VariantName,
                    ImageUrl = product.ImageUrl,
                    UnitPrice = product.Price,
                    OriginalUnitPrice = product.OriginalPrice,
                    DiscountPercent = product.DiscountPercent,
                    IsDiscountActive = product.IsDiscountActive,
                    Quantity = guestItem.Quantity,
                    AvailableStock = product.StockQuantity,
                    IsUnavailable = !product.IsActive ||
                                    product.StockQuantity <= 0,
                    UnavailableMessage = !product.IsActive
                        ? "Sản phẩm đã ngừng kinh doanh"
                        : product.StockQuantity <= 0
                            ? "Sản phẩm đã hết hàng"
                            : null
                });
            }

            if (changed)
                SaveGuestCart(guestItems);

            return lines;
        }

        private List<GuestCartItem> GetGuestCart()
        {
            return cartService.ReadGuestCart(
                Session[GuestCartSessionKey] as string);
        }

        private void SaveGuestCart(List<GuestCartItem> items)
        {
            Session[GuestCartSessionKey] =
                cartService.WriteGuestCart(items);
        }

        private int GetTotalItems()
        {
            long userId;

            if (TryGetUserId(out userId))
                return cartService.GetUserTotalItems(userId);

            return cartService.GetGuestTotalItems(
                Session[GuestCartSessionKey] as string);
        }

        private bool TryGetUserId(out long userId)
        {
            userId = 0;

            if (Session["AccountId"] == null ||
                Session["UserId"] == null)
            {
                return false;
            }

            try
            {
                userId = Convert.ToInt64(Session["UserId"]);
                return userId > 0;
            }
            catch
            {
                userId = 0;
                return false;
            }
        }

        private ActionResult RedirectBack(string returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) &&
                Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(
                "Index",
                "Home",
                new
                {
                    area = "Store"
                });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SyncGuestCart(string cartJson)
        {
            long userId;

            if (TryGetUserId(out userId))
            {
                return Json(new
                {
                    success = false,
                    message = "Tài khoản đã đăng nhập đang dùng giỏ hàng trong database."
                });
            }

            if (!string.IsNullOrWhiteSpace(cartJson) &&
                cartJson.Length > 100000)
            {
                return Json(new
                {
                    success = false,
                    message = "Dữ liệu giỏ hàng quá lớn."
                });
            }

            List<GuestCartItem> requestedItems;

            try
            {
                requestedItems = string.IsNullOrWhiteSpace(cartJson)
                    ? new List<GuestCartItem>()
                    : cartService.ReadGuestCart(cartJson);
            }
            catch
            {
                return Json(new
                {
                    success = false,
                    message = "Dữ liệu giỏ hàng không hợp lệ."
                });
            }

            var acceptedItems = new List<GuestCartItem>();

            foreach (GuestCartItem requested in requestedItems)
            {
                if (requested == null ||
                    requested.ProductId <= 0 ||
                    requested.Quantity <= 0)
                {
                    continue;
                }

                var product = productService.LayThongTinGioHang(
                    requested.ProductId,
                    requested.VariantId);

                if (product == null)
                    continue;

                int quantity = Math.Min(requested.Quantity, 99);
                if (product.IsActive && product.StockQuantity > 0)
                    quantity = Math.Min(quantity, product.StockQuantity);

                GuestCartItem existing = acceptedItems.FirstOrDefault(x =>
                    x.ProductId == requested.ProductId &&
                    x.VariantId == requested.VariantId);

                if (existing == null)
                {
                    acceptedItems.Add(new GuestCartItem
                    {
                        ProductId = requested.ProductId,
                        VariantId = requested.VariantId,
                        Quantity = quantity
                    });
                }
                else
                {
                    existing.Quantity = Math.Min(
                        existing.Quantity + quantity,
                        product.IsActive && product.StockQuantity > 0
                            ? Math.Min(product.StockQuantity, 99)
                            : 99);
                }
            }

            SaveGuestCart(acceptedItems);

            string normalizedCartJson =
                cartService.WriteGuestCart(acceptedItems);

            return Json(new
            {
                success = true,
                message = "Đã đồng bộ giỏ hàng.",
                totalItems = acceptedItems.Sum(x => x.Quantity),
                cartJson = normalizedCartJson
            });
        }
    }
}
