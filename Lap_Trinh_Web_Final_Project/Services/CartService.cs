using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web.Script.Serialization;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public class CartService
    {
        private readonly JavaScriptSerializer serializer =
            new JavaScriptSerializer();

        private readonly StoreProductService productService =
            new StoreProductService();

        public class CartResult
        {
            public bool Success
            {
                get; set;
            }
            public string Message
            {
                get; set;
            }
            public int TotalItems
            {
                get; set;
            }

            // Controller dùng giá trị này để cập nhật Session khách.
            public string GuestCartJson
            {
                get; set;
            }
        }

        private class ProductAvailability
        {
            public bool IsActive
            {
                get; set;
            }
            public bool HasVariants
            {
                get; set;
            }
            public bool VariantIsValid
            {
                get; set;
            }
            public int Stock
            {
                get; set;
            }
        }

        public List<GuestCartItem> ReadGuestCart(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<GuestCartItem>();

            try
            {
                List<GuestCartItem> items =
                    serializer.Deserialize<List<GuestCartItem>>(json);

                return items ?? new List<GuestCartItem>();
            }
            catch
            {
                return new List<GuestCartItem>();
            }
        }

        public string WriteGuestCart(List<GuestCartItem> items)
        {
            return serializer.Serialize(
                items ?? new List<GuestCartItem>());
        }

        public CartResult AddGuestItem(
            string guestCartJson,
            long productId,
            long? variantId,
            int quantity)
        {
            List<GuestCartItem> items = ReadGuestCart(guestCartJson);

            if (quantity < 1)
                return GuestFailure("Số lượng phải lớn hơn 0.", items);

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                ProductAvailability availability =
                    GetAvailability(db, productId, variantId);

                string error = ValidateProduct(availability, variantId);

                if (error != null)
                    return GuestFailure(error, items);

                GuestCartItem existing = items.FirstOrDefault(x =>
                    x.ProductId == productId &&
                    x.VariantId == variantId);

                int currentQuantity = existing == null
                    ? 0
                    : existing.Quantity;

                int newQuantity = currentQuantity + quantity;

                if (newQuantity > availability.Stock)
                {
                    return GuestFailure(
                        "Số lượng trong giỏ vượt quá tồn kho hiện tại.",
                        items);
                }

                if (existing == null)
                {
                    items.Add(new GuestCartItem
                    {
                        ProductId = productId,
                        VariantId = variantId,
                        Quantity = quantity
                    });
                }
                else
                {
                    existing.Quantity = newQuantity;
                }
            }

            return new CartResult
            {
                Success = true,
                Message = "Đã thêm sản phẩm vào giỏ hàng.",
                TotalItems = CountItems(items),
                GuestCartJson = WriteGuestCart(items)
            };
        }

        public CartResult AddUserItem(
            long userId,
            long productId,
            long? variantId,
            int quantity)
        {
            if (quantity < 1)
            {
                return Failure(
                    "Số lượng phải lớn hơn 0.",
                    GetUserTotalItems(userId));
            }

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                ProductAvailability availability =
                    GetAvailability(db, productId, variantId);

                string error = ValidateProduct(availability, variantId);

                if (error != null)
                {
                    transaction.Rollback();
                    return Failure(error, GetUserTotalItems(userId));
                }

                CartItem existing = db.CartItems.FirstOrDefault(x =>
                    x.UserId == userId &&
                    x.ProductId == productId &&
                    x.VariantId == variantId);

                int currentQuantity = existing == null
                    ? 0
                    : existing.Quantity;

                int newQuantity = currentQuantity + quantity;

                if (newQuantity > availability.Stock)
                {
                    transaction.Rollback();

                    return Failure(
                        "Số lượng trong giỏ vượt quá tồn kho hiện tại.",
                        GetUserTotalItems(userId));
                }

                if (existing == null)
                {
                    db.CartItems.Add(new CartItem
                    {
                        UserId = userId,
                        ProductId = productId,
                        VariantId = variantId,
                        Quantity = quantity,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    });
                }
                else
                {
                    existing.Quantity = newQuantity;
                    existing.UpdatedAt = DateTime.Now;
                }

                db.SaveChanges();
                transaction.Commit();
            }

            return new CartResult
            {
                Success = true,
                Message = "Đã thêm sản phẩm vào giỏ hàng.",
                TotalItems = GetUserTotalItems(userId)
            };
        }

        public List<StoreCartLineViewModel> GetUserCart(long userId)
        {
            List<StoreCartLineViewModel> result =
                new List<StoreCartLineViewModel>();

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<CartItem> cartItems = db.CartItems
                    .Where(x => x.UserId == userId)
                    .ToList();

                bool changed = false;

                foreach (CartItem item in cartItems)
                {
                    var product = productService.LayThongTinGioHang(
                        item.ProductId,
                        item.VariantId);

                    if (product == null || item.Quantity <= 0)
                    {
                        db.CartItems.Remove(item);
                        changed = true;
                        continue;
                    }

                    result.Add(new StoreCartLineViewModel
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
                        Quantity = item.Quantity,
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
                    db.SaveChanges();
            }

            return result;
        }

        public CartResult UpdateUserItem(
            long userId,
            long productId,
            long? variantId,
            int quantity)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                CartItem item = db.CartItems.FirstOrDefault(x =>
                    x.UserId == userId &&
                    x.ProductId == productId &&
                    x.VariantId == variantId);

                if (item == null)
                {
                    return Failure(
                        "Không tìm thấy sản phẩm trong giỏ hàng.",
                        GetUserTotalItems(userId));
                }

                if (quantity <= 0)
                {
                    db.CartItems.Remove(item);
                    db.SaveChanges();

                    return Success(
                        "Đã xóa sản phẩm khỏi giỏ hàng.",
                        GetUserTotalItems(userId));
                }

                ProductAvailability availability =
                    GetAvailability(db, productId, variantId);

                string error = ValidateProduct(availability, variantId);

                if (error != null)
                    return Failure(error, GetUserTotalItems(userId));

                if (quantity > availability.Stock)
                {
                    return Failure(
                        "Số lượng yêu cầu vượt quá tồn kho hiện tại.",
                        GetUserTotalItems(userId));
                }

                item.Quantity = quantity;
                item.UpdatedAt = DateTime.Now;
                db.SaveChanges();
            }

            return Success(
                "Đã cập nhật giỏ hàng.",
                GetUserTotalItems(userId));
        }

        public CartResult RemoveUserItem(
            long userId,
            long productId,
            long? variantId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                CartItem item = db.CartItems.FirstOrDefault(x =>
                    x.UserId == userId &&
                    x.ProductId == productId &&
                    x.VariantId == variantId);

                if (item == null)
                {
                    return Failure(
                        "Không tìm thấy sản phẩm trong giỏ hàng.",
                        GetUserTotalItems(userId));
                }

                db.CartItems.Remove(item);
                db.SaveChanges();
            }

            return Success(
                "Đã xóa sản phẩm khỏi giỏ hàng.",
                GetUserTotalItems(userId));
        }

        public int GetUserTotalItems(long userId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.CartItems
                    .Where(x => x.UserId == userId)
                    .Select(x => (int?)x.Quantity)
                    .Sum() ?? 0;
            }
        }

        public int GetGuestTotalItems(string guestCartJson)
        {
            return CountItems(ReadGuestCart(guestCartJson));
        }

        public void MergeGuestCartIntoUser(
            long userId,
            string guestCartJson)
        {
            List<GuestCartItem> guestItems = ReadGuestCart(guestCartJson);

            if (guestItems.Count == 0)
                return;

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                foreach (GuestCartItem guestItem in guestItems)
                {
                    if (guestItem == null || guestItem.Quantity <= 0)
                        continue;

                    ProductAvailability availability =
                        GetAvailability(
                            db,
                            guestItem.ProductId,
                            guestItem.VariantId);

                    if (availability == null ||
                        !availability.VariantIsValid ||
                        (availability.HasVariants &&
                         !guestItem.VariantId.HasValue))
                    {
                        continue;
                    }

                    CartItem existing = db.CartItems.FirstOrDefault(x =>
                        x.UserId == userId &&
                        x.ProductId == guestItem.ProductId &&
                        x.VariantId == guestItem.VariantId);

                    int currentQuantity = existing == null
                        ? 0
                        : existing.Quantity;

                    int quantityLimit = 99;
                    if (availability.IsActive && availability.Stock > 0)
                    {
                        quantityLimit = Math.Min(
                            quantityLimit,
                            availability.Stock);
                    }

                    int mergedQuantity = Math.Min(
                        currentQuantity + guestItem.Quantity,
                        quantityLimit);

                    if (mergedQuantity <= 0)
                        continue;

                    if (existing == null)
                    {
                        db.CartItems.Add(new CartItem
                        {
                            UserId = userId,
                            ProductId = guestItem.ProductId,
                            VariantId = guestItem.VariantId,
                            Quantity = mergedQuantity,
                            CreatedAt = DateTime.Now,
                            UpdatedAt = DateTime.Now
                        });
                    }
                    else
                    {
                        existing.Quantity = mergedQuantity;
                        existing.UpdatedAt = DateTime.Now;
                    }
                }

                db.SaveChanges();
                transaction.Commit();
            }
        }

        private ProductAvailability GetAvailability(
            Lap_Trinh_Web_Final_Project_Entities db,
            long productId,
            long? variantId)
        {
            var product = db.Products.FirstOrDefault(
                x => x.ProductId == productId);

            if (product == null)
                return null;

            bool hasVariants = db.ProductVariants.Any(
                x => x.ProductId == productId);

            if (!hasVariants)
            {
                return new ProductAvailability
                {
                    IsActive = string.Equals(
                        product.Status,
                        "active",
                        StringComparison.OrdinalIgnoreCase),
                    HasVariants = false,
                    VariantIsValid = !variantId.HasValue,
                    Stock = product.StockQuantity
                };
            }

            if (!variantId.HasValue)
            {
                return new ProductAvailability
                {
                    IsActive = string.Equals(
                        product.Status,
                        "active",
                        StringComparison.OrdinalIgnoreCase),
                    HasVariants = true,
                    VariantIsValid = false,
                    Stock = 0
                };
            }

            var variant = db.ProductVariants.FirstOrDefault(x =>
                x.ProductId == productId &&
                x.VariantId == variantId.Value);

            return new ProductAvailability
            {
                IsActive = string.Equals(
                    product.Status,
                    "active",
                    StringComparison.OrdinalIgnoreCase),
                HasVariants = true,
                VariantIsValid = variant != null,
                Stock = variant == null ? 0 : variant.StockQuantity
            };
        }

        private string ValidateProduct(
            ProductAvailability availability,
            long? variantId)
        {
            if (availability == null)
                return "Không tìm thấy sản phẩm.";

            if (!availability.IsActive)
                return "Sản phẩm hiện không được mở bán.";

            if (availability.HasVariants && !variantId.HasValue)
                return "Vui lòng chọn phiên bản sản phẩm.";

            if (!availability.VariantIsValid)
                return "Phiên bản sản phẩm không hợp lệ.";

            if (availability.Stock <= 0)
                return "Sản phẩm hoặc phiên bản này hiện đã hết hàng.";

            return null;
        }

        private int CountItems(List<GuestCartItem> items)
        {
            return items == null
                ? 0
                : items.Sum(x =>
                    x == null ? 0 : Math.Max(0, x.Quantity));
        }

        private CartResult GuestFailure(
            string message,
            List<GuestCartItem> items)
        {
            return new CartResult
            {
                Success = false,
                Message = message,
                TotalItems = CountItems(items),
                GuestCartJson = WriteGuestCart(items)
            };
        }

        private CartResult Failure(string message, int totalItems)
        {
            return new CartResult
            {
                Success = false,
                Message = message,
                TotalItems = totalItems
            };
        }

        private CartResult Success(string message, int totalItems)
        {
            return new CartResult
            {
                Success = true,
                Message = message,
                TotalItems = totalItems
            };
        }
    }
}
