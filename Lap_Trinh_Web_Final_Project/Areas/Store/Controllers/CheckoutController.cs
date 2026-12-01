using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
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
}