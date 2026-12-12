using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
using Lap_Trinh_Web_Final_Project.Areas.Admin.ViewModels;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services.Mongo;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public class ProductRecommendationService
    {
        private const string CollectionName = "ProductClickLogs";
        private static readonly object IndexLock = new object();
        private static int indexCreationStarted;
        private static bool indexesCreated;
        private static IMongoClient mongoClient;
        private readonly IMongoCollection<ProductClickLog> clickCollection;

        public ProductRecommendationService()
        {
            string connectionString =
                ConfigurationManager.AppSettings["MongoDbConnection"];

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                connectionString = "mongodb://localhost:27017";
            }

            string databaseName =
                ConfigurationManager.AppSettings["MongoDbDatabaseName"];

            if (string.IsNullOrWhiteSpace(databaseName))
            {
                databaseName = "WebsiteBanHang_Logs";
            }

            if (mongoClient == null)
            {
                lock (IndexLock)
                {
                    if (mongoClient == null)
                    {
                        MongoClientSettings settings =
                            MongoClientSettings.FromConnectionString(connectionString);

                        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(3);
                        settings.ConnectTimeout = TimeSpan.FromSeconds(3);
                        mongoClient = new MongoClient(settings);
                    }
                }
            }

            IMongoDatabase database = mongoClient.GetDatabase(databaseName);
            clickCollection =
                database.GetCollection<ProductClickLog>(CollectionName);
        }

        // Trả về giờ Việt Nam hiện tại. Đánh dấu Kind = Utc để driver Mongo
        // lưu nguyên số giờ (11:54 sẽ lưu là 11:54), không đổi thêm lần nữa.
        public static DateTime GetVietnamNow()
        {
            TimeZoneInfo vnZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime vnTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, vnZone);
            return DateTime.SpecifyKind(vnTime, DateTimeKind.Utc);
        }

        public string GetOrCreateVisitorId(HttpContextBase context)
        {
            string visitorId = null;
            HttpCookie requestCookie =
                context.Request.Cookies["visitor_id"];

            if (requestCookie != null)
            {
                visitorId = requestCookie.Value;
            }

            if (string.IsNullOrWhiteSpace(visitorId) ||
                visitorId.Length > 64)
            {
                visitorId = Guid.NewGuid().ToString("N");
            }

            HttpCookie responseCookie =
                new HttpCookie("visitor_id", visitorId);

            responseCookie.Expires = DateTime.Now.AddDays(30);
            responseCookie.HttpOnly = true;
            responseCookie.Path = "/";
            responseCookie.Secure =
                context.Request.IsSecureConnection;
            responseCookie.SameSite = SameSiteMode.Lax;

            context.Response.Cookies.Set(responseCookie);

            return visitorId;
        }

        public async Task LogProductClickAsync(
            long? userId,
            string visitorId,
            long productId,
            long? categoryId,
            string sourcePage)
        {
            if (productId <= 0 ||
                string.IsNullOrWhiteSpace(visitorId))
            {
                return;
            }

            try
            {
                await EnsureIndexesAsync();

                DateTime now = GetVietnamNow();
                DateTime duplicateWindow = now.AddSeconds(-5);

                FilterDefinition<ProductClickLog> duplicateFilter =
                    Builders<ProductClickLog>.Filter.Eq(
                        x => x.VisitorId,
                        visitorId) &
                    Builders<ProductClickLog>.Filter.Eq(
                        x => x.ProductId,
                        productId) &
                    Builders<ProductClickLog>.Filter.Gte(
                        x => x.ClickedAt,
                        duplicateWindow);

                ProductClickLog duplicate = await clickCollection
                    .Find(duplicateFilter)
                    .FirstOrDefaultAsync();

                if (duplicate != null)
                {
                    return;
                }

                ProductClickLog log = new ProductClickLog();
                log.UserId = userId;
                log.VisitorId = visitorId;
                log.ProductId = productId;
                log.CategoryId = categoryId;

                if (string.IsNullOrWhiteSpace(sourcePage))
                {
                    log.SourcePage = "Unknown";
                }
                else
                {
                    log.SourcePage = sourcePage;
                }

                log.ClickedAt = now;
                await clickCollection.InsertOneAsync(log);
            }
            catch (MongoException)
            {
                // MongoDB không khả dụng thì không chặn luồng mua hàng.
            }
            catch (TimeoutException)
            {
                // MongoDB quá thời gian chờ thì bỏ qua log này.
            }
        }

        public long? GetProductCategoryId(long productId)
        {
            using (Lap_Trinh_Web_Final_Project_Entities db =
                   new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Products
                    .Where(x =>
                        x.ProductId == productId &&
                        x.Status == "active")
                    .Select(x => (long?)x.CategoryId)
                    .FirstOrDefault();
            }
        }

        public async Task<List<ProductCardViewModel>>
            GetRecommendedProductsAsync(
                long? userId,
                string visitorId,
                int limit = 8)
        {
            if (limit < 1)
            {
                limit = 8;
            }

            List<ProductCardViewModel> products =
                GetActiveProducts(300);

            if (products.Count == 0)
            {
                return products;
            }

            try
            {
                await EnsureIndexesAsync();

                List<ProductClickLog> history =
                    await GetCustomerHistoryAsync(
                        userId,
                        visitorId,
                        120);

                if (history.Count == 0)
                {
                    return products
                        .OrderByDescending(x => x.SoldCount)
                        .ThenByDescending(x => x.RatingCount)
                        .Take(limit)
                        .ToList();
                }

                HashSet<long> viewedIds = new HashSet<long>();
                Dictionary<long, int> productScores =
                    new Dictionary<long, int>();
                Dictionary<long, int> categoryScores =
                    new Dictionary<long, int>();

                for (int i = 0; i < history.Count; i++)
                {
                    ProductClickLog item = history[i];

                    viewedIds.Add(item.ProductId);
                    AddScore(
                        productScores,
                        item.ProductId,
                        history.Count - i);

                    if (item.CategoryId.HasValue)
                    {
                        AddScore(
                            categoryScores,
                            item.CategoryId.Value,
                            history.Count - i);
                    }
                }

                List<long> seedIds = history
                    .Select(x => x.ProductId)
                    .Distinct()
                    .Take(30)
                    .ToList();

                DateTime relatedSince =
                    GetVietnamNow().AddDays(-180);

                FilterDefinition<ProductClickLog> relatedFilter =
                    Builders<ProductClickLog>.Filter.In(
                        x => x.ProductId,
                        seedIds) &
                    Builders<ProductClickLog>.Filter.Gte(
                        x => x.ClickedAt,
                        relatedSince);

                List<ProductClickLog> relatedClicks =
                    await clickCollection
                        .Find(relatedFilter)
                        .Limit(5000)
                        .ToListAsync();

                HashSet<string> relatedVisitors =
                    new HashSet<string>(StringComparer.Ordinal);
                HashSet<long> relatedUsers =
                    new HashSet<long>();

                for (int i = 0; i < relatedClicks.Count; i++)
                {
                    ProductClickLog item = relatedClicks[i];

                    if (!string.IsNullOrWhiteSpace(visitorId) &&
                        item.VisitorId == visitorId)
                    {
                        continue;
                    }

                    if (userId.HasValue &&
                        item.UserId == userId.Value)
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(item.VisitorId))
                    {
                        relatedVisitors.Add(item.VisitorId);
                    }

                    if (item.UserId.HasValue)
                    {
                        relatedUsers.Add(item.UserId.Value);
                    }
                }

                if (relatedVisitors.Count > 0 ||
                    relatedUsers.Count > 0)
                {
                    FilterDefinition<ProductClickLog> otherCustomers =
                        Builders<ProductClickLog>.Filter.Empty;

                    if (relatedVisitors.Count > 0)
                    {
                        otherCustomers |=
                            Builders<ProductClickLog>.Filter.In(
                                x => x.VisitorId,
                                relatedVisitors.ToList());
                    }

                    if (relatedUsers.Count > 0)
                    {
                        otherCustomers |=
                            Builders<ProductClickLog>.Filter.In(
                                x => x.UserId,
                                relatedUsers
                                    .Select(x => (long?)x)
                                    .ToList());
                    }

                    List<ProductClickLog> coOccurrenceLogs =
                        await clickCollection
                            .Find(
                                otherCustomers &
                                Builders<ProductClickLog>.Filter.Gte(
                                    x => x.ClickedAt,
                                    relatedSince))
                            .Limit(10000)
                            .ToListAsync();

                    for (int i = 0; i < coOccurrenceLogs.Count; i++)
                    {
                        ProductClickLog item = coOccurrenceLogs[i];

                        if (!viewedIds.Contains(item.ProductId))
                        {
                            AddScore(
                                productScores,
                                item.ProductId,
                                2);
                        }
                    }
                }

                HashSet<long> preferredCategories =
                    new HashSet<long>(
                        categoryScores
                            .OrderByDescending(x => x.Value)
                            .Take(5)
                            .Select(x => x.Key));

                List<ProductCardViewModel> recommendations =
                    products
                        .Where(x => !viewedIds.Contains(x.ProductId))
                        .OrderByDescending(x =>
                            productScores.ContainsKey(x.ProductId)
                                ? productScores[x.ProductId]
                                : 0)
                        .ThenByDescending(x =>
                            preferredCategories.Contains(x.CategoryId))
                        .ThenByDescending(x => x.SoldCount)
                        .Take(limit)
                        .ToList();

                return recommendations;
            }
            catch (MongoException)
            {
                return products
                    .OrderByDescending(x => x.SoldCount)
                    .Take(limit)
                    .ToList();
            }
            catch (TimeoutException)
            {
                return products
                    .OrderByDescending(x => x.SoldCount)
                    .Take(limit)
                    .ToList();
            }
        }

        public async Task<List<ProductCardViewModel>>
            GetAlsoViewedProductsAsync(
                long currentProductId,
                int limit = 4)
        {
            if (limit < 1)
            {
                limit = 4;
            }

            try
            {
                await EnsureIndexesAsync();

                DateTime since = GetVietnamNow().AddDays(-180);

                FilterDefinition<ProductClickLog> currentProductFilter =
                    Builders<ProductClickLog>.Filter.Eq(
                        x => x.ProductId,
                        currentProductId) &
                    Builders<ProductClickLog>.Filter.Gte(
                        x => x.ClickedAt,
                        since);

                List<ProductClickLog> clickedBy =
                    await clickCollection
                        .Find(currentProductFilter)
                        .Limit(3000)
                        .ToListAsync();

                HashSet<string> visitorIds =
                    new HashSet<string>(StringComparer.Ordinal);
                HashSet<long> userIds =
                    new HashSet<long>();

                for (int i = 0; i < clickedBy.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(
                        clickedBy[i].VisitorId))
                    {
                        visitorIds.Add(clickedBy[i].VisitorId);
                    }

                    if (clickedBy[i].UserId.HasValue)
                    {
                        userIds.Add(clickedBy[i].UserId.Value);
                    }
                }

                Dictionary<long, int> scores =
                    new Dictionary<long, int>();

                FilterDefinition<ProductClickLog> otherLogs =
                    Builders<ProductClickLog>.Filter.Empty;
                bool hasIdentity = false;

                if (visitorIds.Count > 0)
                {
                    otherLogs |=
                        Builders<ProductClickLog>.Filter.In(
                            x => x.VisitorId,
                            visitorIds.ToList());
                    hasIdentity = true;
                }

                if (userIds.Count > 0)
                {
                    otherLogs |=
                        Builders<ProductClickLog>.Filter.In(
                            x => x.UserId,
                            userIds.Select(x => (long?)x).ToList());
                    hasIdentity = true;
                }

                if (hasIdentity)
                {
                    List<ProductClickLog> coViewed =
                        await clickCollection
                            .Find(
                                otherLogs &
                                Builders<ProductClickLog>.Filter.Gte(
                                    x => x.ClickedAt,
                                    since))
                            .Limit(8000)
                            .ToListAsync();

                    for (int i = 0; i < coViewed.Count; i++)
                    {
                        if (coViewed[i].ProductId != currentProductId)
                        {
                            AddScore(
                                scores,
                                coViewed[i].ProductId,
                                1);
                        }
                    }
                }

                List<ProductCardViewModel> products =
                    GetActiveProducts(300);

                return products
                    .Where(x => x.ProductId != currentProductId)
                    .OrderByDescending(x =>
                        scores.ContainsKey(x.ProductId)
                            ? scores[x.ProductId]
                            : 0)
                    .ThenByDescending(x => x.SoldCount)
                    .Take(limit)
                    .ToList();
            }
            catch (MongoException)
            {
                return GetFallbackRelatedProducts(
                    currentProductId,
                    limit);
            }
            catch (TimeoutException)
            {
                return GetFallbackRelatedProducts(
                    currentProductId,
                    limit);
            }
        }

        public async Task<ProductClickAnalyticsViewModel>
            GetAnalyticsAsync(int topLimit = 20)
        {
            ProductClickAnalyticsViewModel result =
                new ProductClickAnalyticsViewModel();

            if (topLimit < 1)
            {
                topLimit = 20;
            }

            try
            {
                await EnsureIndexesAsync();

                // ClickedAt được lưu bằng giờ Việt Nam nên so sánh trực tiếp với giờ Việt Nam.
                DateTime now = GetVietnamNow();
                DateTime dayStart = now.Date;
                DateTime weekStart = dayStart.AddDays(-6);

                List<ProductClickLog> logs =
                    await clickCollection
                        .Find(
                            Builders<ProductClickLog>.Filter.Gte(
                                x => x.ClickedAt,
                                weekStart))
                        .Limit(50000)
                        .ToListAsync();

                result.ClicksToday =
                    logs.Count(x =>
                        x.ClickedAt >= dayStart &&
                        x.ClickedAt <= now);

                result.ClicksLastSevenDays = logs.Count;

                result.TrackedVisitors = logs
                    .Where(x =>
                        !string.IsNullOrWhiteSpace(x.VisitorId))
                    .Select(x => x.VisitorId)
                    .Distinct()
                    .Count();

                result.UpdatedAt = now;

                List<ProductClickTopRowViewModel> top =
                    logs
                        .GroupBy(x => x.ProductId)
                        .Select(group =>
                            new ProductClickTopRowViewModel
                            {
                                ProductId = group.Key,
                                ClickCount = group.Count()
                            })
                        .OrderByDescending(x => x.ClickCount)
                        .Take(topLimit)
                        .ToList();

                List<long> productIds =
                    top.Select(x => x.ProductId).ToList();

                using (Lap_Trinh_Web_Final_Project_Entities db =
                       new Lap_Trinh_Web_Final_Project_Entities())
                {
                    var productInfo = db.Products
                        .Where(x => productIds.Contains(x.ProductId))
                        .Select(x => new
                        {
                            x.ProductId,
                            x.ProductName,
                            x.ImageUrl,
                            x.Price,
                            x.StockQuantity,
                            x.Status,
                            x.DiscountPercent,
                            x.DiscountStartDate,
                            x.DiscountEndDate,
                            VariantStock = x.ProductVariants
                                .Select(v => (int?)v.StockQuantity)
                                .Sum()
                        })
                        .ToList();

                    for (int i = top.Count - 1; i >= 0; i--)
                    {
                        var product = productInfo
                            .FirstOrDefault(x =>
                                x.ProductId == top[i].ProductId);

                        if (product == null ||
                            product.Status != "active")
                        {
                            top.RemoveAt(i);
                        }
                        else
                        {
                            top[i].ProductName =
                                product.ProductName;
                            top[i].ImageUrl =
                                product.ImageUrl;
                            top[i].Price =
                                product.Price;
                            top[i].StockQuantity =
                                product.VariantStock.HasValue
                                    ? product.VariantStock.Value
                                    : product.StockQuantity;

                            bool activeDiscount =
                                product.DiscountPercent > 0 &&
                                (!product.DiscountStartDate.HasValue ||
                                 product.DiscountStartDate.Value <= now) &&
                                (!product.DiscountEndDate.HasValue ||
                                 product.DiscountEndDate.Value >= now);

                            if (activeDiscount)
                            {
                                top[i].Price = Math.Round(
                                    product.Price *
                                    (100 - product.DiscountPercent) /
                                    100m,
                                    0,
                                    MidpointRounding.AwayFromZero);
                            }
                        }
                    }
                }

                result.TopProducts = top;
                result.MongoAvailable = true;
                return result;
            }
            catch (MongoException)
            {
                result.TopProducts =
                    new List<ProductClickTopRowViewModel>();
                result.MongoAvailable = false;
                result.UpdatedAt = GetVietnamNow();
                return result;
            }
            catch (TimeoutException)
            {
                result.TopProducts =
                    new List<ProductClickTopRowViewModel>();
                result.MongoAvailable = false;
                result.UpdatedAt = GetVietnamNow();
                return result;
            }
        }

        private async Task<List<ProductClickLog>>
            GetCustomerHistoryAsync(
                long? userId,
                string visitorId,
                int limit)
        {
            FilterDefinition<ProductClickLog> identityFilter =
                Builders<ProductClickLog>.Filter.Empty;
            bool hasIdentity = false;

            if (userId.HasValue)
            {
                identityFilter |=
                    Builders<ProductClickLog>.Filter.Eq(
                        x => x.UserId,
                        userId.Value);
                hasIdentity = true;
            }

            if (!string.IsNullOrWhiteSpace(visitorId))
            {
                identityFilter |=
                    Builders<ProductClickLog>.Filter.Eq(
                        x => x.VisitorId,
                        visitorId);
                hasIdentity = true;
            }

            if (!hasIdentity)
            {
                return new List<ProductClickLog>();
            }

            DateTime since = GetVietnamNow().AddDays(-180);

            return await clickCollection
                .Find(
                    identityFilter &
                    Builders<ProductClickLog>.Filter.Gte(
                        x => x.ClickedAt,
                        since))
                .SortByDescending(x => x.ClickedAt)
                .Limit(limit)
                .ToListAsync();
        }

        private List<ProductCardViewModel>
            GetActiveProducts(int limit)
        {
            using (Lap_Trinh_Web_Final_Project_Entities db =
                   new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Products
                    .Where(x => x.Status == "active")
                    .OrderByDescending(x => x.SoldCount)
                    .ThenByDescending(x => x.PublishedAt)
                    .Take(limit)
                    .Select(x => new ProductCardViewModel
                    {
                        ProductId = x.ProductId,
                        CategoryId = x.CategoryId,
                        ProductName = x.ProductName,
                        Brand = x.Brand,
                        CategoryName = x.Category.CategoryName,
                        Price = x.Price,
                        DiscountPercent = x.DiscountPercent,
                        DiscountStartDate =
                            x.DiscountStartDate,
                        DiscountEndDate =
                            x.DiscountEndDate,
                        ImageUrl = x.ImageUrl,
                        SoldCount = x.SoldCount,
                        RatingAvg = x.RatingAvg,
                        RatingCount = x.RatingCount,
                        VariantCount =
                            x.ProductVariants.Count(),
                        HasVariants =
                            x.ProductVariants.Any(),
                        HetHang = x.ProductVariants.Any()
                            ? !x.ProductVariants.Any(
                                v => v.StockQuantity > 0)
                            : x.StockQuantity <= 0
                    })
                    .ToList();
            }
        }

        private List<ProductCardViewModel>
            GetFallbackRelatedProducts(
                long currentProductId,
                int limit)
        {
            long? categoryId =
                GetProductCategoryId(currentProductId);

            using (Lap_Trinh_Web_Final_Project_Entities db =
                   new Lap_Trinh_Web_Final_Project_Entities())
            {
                IQueryable<Product> query = db.Products.Where(x =>
                    x.Status == "active" &&
                    x.ProductId != currentProductId);

                if (categoryId.HasValue)
                {
                    query = query.Where(
                        x => x.CategoryId == categoryId.Value);
                }

                return query
                    .OrderByDescending(x => x.SoldCount)
                    .Take(limit)
                    .Select(x => new ProductCardViewModel
                    {
                        ProductId = x.ProductId,
                        CategoryId = x.CategoryId,
                        ProductName = x.ProductName,
                        Brand = x.Brand,
                        CategoryName = x.Category.CategoryName,
                        Price = x.Price,
                        DiscountPercent = x.DiscountPercent,
                        DiscountStartDate =
                            x.DiscountStartDate,
                        DiscountEndDate =
                            x.DiscountEndDate,
                        ImageUrl = x.ImageUrl,
                        SoldCount = x.SoldCount,
                        RatingAvg = x.RatingAvg,
                        RatingCount = x.RatingCount,
                        VariantCount =
                            x.ProductVariants.Count(),
                        HasVariants =
                            x.ProductVariants.Any(),
                        HetHang = x.ProductVariants.Any()
                            ? !x.ProductVariants.Any(
                                v => v.StockQuantity > 0)
                            : x.StockQuantity <= 0
                    })
                    .ToList();
            }
        }

        private void AddScore(
            Dictionary<long, int> scores,
            long key,
            int value)
        {
            int current;
            if (scores.TryGetValue(key, out current))
            {
                scores[key] = current + value;
            }
            else
            {
                scores.Add(key, value);
            }
        }

        private async Task EnsureIndexesAsync()
        {
            if (indexesCreated)
            {
                return;
            }

            if (Interlocked.CompareExchange(
                ref indexCreationStarted,
                1,
                0) != 0)
            {
                return;
            }

            try
            {
                await clickCollection.Indexes.CreateManyAsync(
                    new[]
                    {
                        new CreateIndexModel<ProductClickLog>(
                            Builders<ProductClickLog>.IndexKeys
                                .Ascending(x => x.VisitorId)),
                        new CreateIndexModel<ProductClickLog>(
                            Builders<ProductClickLog>.IndexKeys
                                .Ascending(x => x.UserId)),
                        new CreateIndexModel<ProductClickLog>(
                            Builders<ProductClickLog>.IndexKeys
                                .Ascending(x => x.ProductId)),
                        new CreateIndexModel<ProductClickLog>(
                            Builders<ProductClickLog>.IndexKeys
                                .Descending(x => x.ClickedAt)),
                        new CreateIndexModel<ProductClickLog>(
                            Builders<ProductClickLog>.IndexKeys
                                .Ascending(x => x.VisitorId)
                                .Ascending(x => x.ProductId)
                                .Descending(x => x.ClickedAt))
                    });

                indexesCreated = true;
            }
            catch (MongoException)
            {
                // Có thể thử tạo index lại ở request tiếp theo.
            }
            finally
            {
                Interlocked.Exchange(
                    ref indexCreationStarted,
                    0);
            }
        }
    }
}