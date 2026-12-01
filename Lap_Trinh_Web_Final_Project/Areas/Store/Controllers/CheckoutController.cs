using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Services;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class CheckoutController : Controller
    {
        private const string PendingCheckoutSessionKey = "STORE_PENDING_CHECKOUT_ITEMS";
        private readonly CheckoutService _checkoutService = new CheckoutService();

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

            long? accountId = GetCurrentAccountId();
            if (!accountId.HasValue)
            {
                string checkoutUrl = Url.Action("Index", "Checkout", new { area = "Store" });
                return Json(new
                {
                    success = true,
                    redirectUrl = Url.Action("Index", "Login", new { area = "Store", returnUrl = checkoutUrl })
                });
            }

            return Json(new
            {
                success = true,
                redirectUrl = Url.Action("Index", "Checkout", new { area = "Store" })
            });
        }

        [HttpGet]
        public ActionResult Index()
        {
            long? accountId = GetCurrentAccountId();
            if (!accountId.HasValue)
            {
                TempData["LoginError"] = "Vui lòng đăng nhập để tiến hành đặt hàng.";
                string returnUrl = Url.Action("Index", "Checkout", new { area = "Store" });
                return RedirectToAction("Index", "Login", new { area = "Store", returnUrl = returnUrl });
            }

            var rawItems = LoadPendingItems();
            if (!rawItems.Any())
            {
                TempData["Warning"] = "Không có sản phẩm nào trong danh sách thanh toán.";
                return RedirectToAction("Index", "Cart", new { area = "Store" });
            }

            string defaultName = Session["AccountName"] as string;
            var vm = _checkoutService.BuildCheckoutViewModel(rawItems, defaultName);

            if (!vm.Items.Any())
            {
                Session.Remove(PendingCheckoutSessionKey);
                TempData["Warning"] = "Các sản phẩm đã chọn hiện không khả dụng hoặc hết hàng.";
                return RedirectToAction("Index", "Cart", new { area = "Store" });
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(CheckoutViewModel model)
        {
            long? accountId = GetCurrentAccountId();
            if (!accountId.HasValue)
            {
                TempData["LoginError"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                string returnUrl = Url.Action("Index", "Checkout", new { area = "Store" });
                return RedirectToAction("Index", "Login", new { area = "Store", returnUrl = returnUrl });
            }

            var rawItems = LoadPendingItems();
            var freshVm = _checkoutService.BuildCheckoutViewModel(rawItems);
            model.Items = freshVm.Items;
            model.ShippingFee = freshVm.ShippingFee;

            if (!model.Items.Any())
            {
                TempData["Warning"] = "Danh sách thanh toán trống hoặc sản phẩm đã hết hàng.";
                return RedirectToAction("Index", "Cart", new { area = "Store" });
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            long? userId = GetCurrentUserId();
            var result = _checkoutService.PlaceOrder(accountId.Value, userId, model, rawItems);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage);
                var reloadedVm = _checkoutService.BuildCheckoutViewModel(rawItems);
                model.Items = reloadedVm.Items;
                model.ShippingFee = reloadedVm.ShippingFee;
                return View(model);
            }

            Session.Remove(PendingCheckoutSessionKey);

            return RedirectToAction("Success", "Checkout", new { area = "Store", id = result.OrderId });
        }

        [HttpGet]
        public ActionResult Success(long? id)
        {
            long? accountId = GetCurrentAccountId();
            if (!accountId.HasValue || !id.HasValue)
            {
                return RedirectToAction("Index", "Home", new { area = "Store" });
            }

            var successVm = _checkoutService.GetOrderConfirmation(id.Value, accountId.Value);
            if (successVm == null)
            {
                return RedirectToAction("Index", "Home", new { area = "Store" });
            }

            return View(successVm);
        }

        private List<CheckoutItemRequest> LoadPendingItems()
        {
            var json = Session[PendingCheckoutSessionKey] as string;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    var parsed = JsonConvert.DeserializeObject<List<CheckoutItemRequest>>(json);
                    if (parsed != null && parsed.Any())
                        return parsed;
                }
                catch
                {
                }
            }

            long? userId = GetCurrentUserId();
            if (userId.HasValue)
            {
                var dbItems = _checkoutService.GetPendingRequestsFromUserCart(userId.Value);
                if (dbItems.Any())
                {
                    Session[PendingCheckoutSessionKey] = JsonConvert.SerializeObject(dbItems);
                    return dbItems;
                }
            }

            return new List<CheckoutItemRequest>();
        }

        private long? GetCurrentAccountId()
        {
            if (Session["AccountId"] != null && long.TryParse(Session["AccountId"].ToString(), out long accountId) && accountId > 0)
            {
                return accountId;
            }
            return null;
        }

        private long? GetCurrentUserId()
        {
            if (Session["UserId"] != null && long.TryParse(Session["UserId"].ToString(), out long userId) && userId > 0)
            {
                return userId;
            }
            return null;
        }
    }
}