using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels;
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
    public class KMeansRecommendationService
    {
        private const string CollectionName = "ProductClickLogs";

        private static readonly object MongoLock = new object();
        private static int indexCreationStarted;
        private static bool indexesCreated;
        private static IMongoClient mongoClient;

        private readonly IMongoCollection<ProductClickLog> clickCollection;

        public KMeansRecommendationService()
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
                lock (MongoLock)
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

        public string GetOrCreateVisitorId(HttpContextBase context)
        {
            if (context == null || context.Request == null ||
                context.Response == null)
            {
                return Guid.NewGuid().ToString("N");
            }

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

                ProductClickLog log = new ProductClickLog();
                log.UserId = userId;
                log.VisitorId = visitorId;
                log.ProductId = productId;
                log.CategoryId = categoryId;
                log.SourcePage =
                    string.IsNullOrWhiteSpace(sourcePage)
                        ? "Unknown"
                        : sourcePage;
                log.ClickedAt = DateTime.UtcNow;

                await clickCollection.InsertOneAsync(log);
            }
            catch (MongoException)
            {
                // MongoDB logging is optional; it must not block shopping.
            }
            catch (TimeoutException)
            {
                // Keep the storefront available when MongoDB times out.
            }
        }

        public async Task<KMeansRecommendationResult>
    GetRecommendedProductsByClusterAsync(
        long? userId,
        string visitorId,
        int limit = 8)
        {
            if (limit < 1)
            {
                limit = 8;
            }

            KMeansRecommendationResult result =
                new KMeansRecommendationResult();

            List<ProductClickLog> recentClicks =
                new List<ProductClickLog>();

            try
            {
                await EnsureIndexesAsync();

                recentClicks = await GetRecentClicksAsync(
                    userId,
                    visitorId,
                    10);
            }
            catch (MongoException)
            {
                recentClicks = new List<ProductClickLog>();
            }
            catch (TimeoutException)
            {
                recentClicks = new List<ProductClickLog>();
            }

            long? targetCategoryId = null;

            if (recentClicks.Count > 0)
            {
                ProductClickLog latestClick = recentClicks[0];

                if (latestClick.CategoryId.HasValue)
                {
                    targetCategoryId = latestClick.CategoryId.Value;
                }
                else
                {
                    targetCategoryId =
                        GetProductCategoryId(latestClick.ProductId);
                }
            }

            if (targetCategoryId.HasValue)
            {
                List<ProductCardViewModel> products =
                    GetActiveInStockProducts(targetCategoryId.Value);

                // Giữ điều kiện danh mục ngay cả sau khi đã truy vấn dữ liệu.
                // Vì vậy sản phẩm từ danh mục khác không thể lọt vào kết quả.
                products.RemoveAll(
                    item => item.CategoryId != targetCategoryId.Value);

                Dictionary<long, int> clickScores =
                    BuildClickScores(recentClicks);

                products.Sort(
                    delegate (
                        ProductCardViewModel first,
                        ProductCardViewModel second)
                    {
                        bool firstViewed =
                            clickScores.ContainsKey(first.ProductId);
                        bool secondViewed =
                            clickScores.ContainsKey(second.ProductId);

                        if (firstViewed != secondViewed)
                        {
                            if (firstViewed)
                            {
                                return 1;
                            }

                            return -1;
                        }

                        int firstScore = 0;
                        int secondScore = 0;

                        clickScores.TryGetValue(
                            first.ProductId,
                            out firstScore);

                        clickScores.TryGetValue(
                            second.ProductId,
                            out secondScore);

                        if (firstScore != secondScore)
                        {
                            return secondScore.CompareTo(firstScore);
                        }

                        return second.SoldCount.CompareTo(first.SoldCount);
                    });

                if (products.Count > limit)
                {
                    products = products.Take(limit).ToList();
                }

                result.Products = products;
                result.CategoryId = targetCategoryId.Value;
                result.HasCategoryPreference = true;
                result.Subtitle = "Dựa trên sản phẩm bạn vừa xem";

                if (products.Count > 0 &&
                    !string.IsNullOrWhiteSpace(products[0].CategoryName))
                {
                    result.CategoryName = products[0].CategoryName;
                    result.Title =
                        "Gợi ý " + products[0].CategoryName +
                        " dành riêng cho bạn";
                }
                else
                {
                    result.CategoryName = string.Empty;
                    result.Title = "Gợi ý sản phẩm dành riêng cho bạn";
                }

                return result;
            }

            result.Products = GetBestSellingProducts(limit);
            result.CategoryId = null;
            result.CategoryName = string.Empty;
            result.HasCategoryPreference = false;
            result.Title = "Sản phẩm nổi bật";
            result.Subtitle = "Các sản phẩm bán chạy tại cửa hàng";

            return result;
        }

        public async Task<List<ProductCardViewModel>>
            GetSimilarProductsInSameClusterAsync(
                long currentProductId,
                int limit = 4)
        {
            if (currentProductId <= 0)
            {
                return new List<ProductCardViewModel>();
            }

            if (limit < 1)
            {
                limit = 4;
            }

            long? currentCategoryId =
                GetProductCategoryId(currentProductId);

            if (!currentCategoryId.HasValue)
            {
                return new List<ProductCardViewModel>();
            }

            Dictionary<long, int> clickScores =
                new Dictionary<long, int>();

            try
            {
                await EnsureIndexesAsync();

                List<ProductClickLog> currentProductClicks =
                    await clickCollection
                        .Find(
                            Builders<ProductClickLog>.Filter.Eq(
                                item => item.ProductId,
                                currentProductId))
                        .SortByDescending(item => item.ClickedAt)
                        .Limit(500)
                        .ToListAsync();

                HashSet<string> visitorIds =
                    new HashSet<string>(StringComparer.Ordinal);

                HashSet<long> userIds = new HashSet<long>();

                for (int i = 0; i < currentProductClicks.Count; i++)
                {
                    ProductClickLog item = currentProductClicks[i];

                    if (!string.IsNullOrWhiteSpace(item.VisitorId))
                    {
                        visitorIds.Add(item.VisitorId);
                    }

                    if (item.UserId.HasValue)
                    {
                        userIds.Add(item.UserId.Value);
                    }
                }

                FilterDefinition<ProductClickLog> identityFilter =
                    Builders<ProductClickLog>.Filter.Empty;

                bool hasIdentity = false;

                if (visitorIds.Count > 0)
                {
                    identityFilter |=
                        Builders<ProductClickLog>.Filter.In(
                            item => item.VisitorId,
                            visitorIds.ToList());

                    hasIdentity = true;
                }

                if (userIds.Count > 0)
                {
                    identityFilter |=
                        Builders<ProductClickLog>.Filter.In(
                            item => item.UserId,
                            userIds.Select(id => (long?)id).ToList());

                    hasIdentity = true;
                }

                if (hasIdentity)
                {
                    List<ProductClickLog> relatedClicks =
                        await clickCollection
                            .Find(identityFilter)
                            .Limit(5000)
                            .ToListAsync();

                    for (int i = 0; i < relatedClicks.Count; i++)
                    {
                        ProductClickLog item = relatedClicks[i];

                        if (item.ProductId != currentProductId)
                        {
                            AddScore(clickScores, item.ProductId, 1);
                        }
                    }
                }
            }
            catch (MongoException)
            {
                clickScores.Clear();
            }
            catch (TimeoutException)
            {
                clickScores.Clear();
            }

            List<ProductCardViewModel> products =
                GetActiveInStockProducts(currentCategoryId.Value);

            products.RemoveAll(
                item => item.ProductId == currentProductId ||
                        item.CategoryId != currentCategoryId.Value);

            products.Sort(
                delegate (
                    ProductCardViewModel first,
                    ProductCardViewModel second)
                {
                    int firstScore = 0;
                    int secondScore = 0;

                    clickScores.TryGetValue(
                        first.ProductId,
                        out firstScore);

                    clickScores.TryGetValue(
                        second.ProductId,
                        out secondScore);

                    if (firstScore != secondScore)
                    {
                        return secondScore.CompareTo(firstScore);
                    }

                    return second.SoldCount.CompareTo(first.SoldCount);
                });

            if (products.Count > limit)
            {
                products = products.Take(limit).ToList();
            }

            return products;
        }

        private async Task<List<ProductClickLog>> GetRecentClicksAsync(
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
                        item => item.UserId,
                        userId.Value);

                hasIdentity = true;
            }

            if (!string.IsNullOrWhiteSpace(visitorId))
            {
                identityFilter |=
                    Builders<ProductClickLog>.Filter.Eq(
                        item => item.VisitorId,
                        visitorId);

                hasIdentity = true;
            }

            if (!hasIdentity)
            {
                return new List<ProductClickLog>();
            }

            return await clickCollection
                .Find(identityFilter)
                .SortByDescending(item => item.ClickedAt)
                .Limit(limit)
                .ToListAsync();
        }

        private Dictionary<long, int> BuildClickScores(
            List<ProductClickLog> clicks)
        {
            Dictionary<long, int> scores =
                new Dictionary<long, int>();

            for (int i = 0; i < clicks.Count; i++)
            {
                ProductClickLog item = clicks[i];
                int score = clicks.Count - i;

                AddScore(scores, item.ProductId, score);
            }

            return scores;
        }

        private long? GetProductCategoryId(long productId)
        {
            using (Lap_Trinh_Web_Final_Project_Entities db =
                new Lap_Trinh_Web_Final_Project_Entities())
            {
                Product product = db.Products.FirstOrDefault(
                    item => item.ProductId == productId);

                if (product == null)
                {
                    return null;
                }

                return product.CategoryId;
            }
        }

        private List<ProductCardViewModel>
            GetActiveInStockProducts(long categoryId)
        {
            using (Lap_Trinh_Web_Final_Project_Entities db =
                new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Products
                    .Where(item =>
                        item.Status == "active" &&
                        item.CategoryId == categoryId &&
                        (
                            item.ProductVariants.Any()
                                ? item.ProductVariants.Any(
                                    variant => variant.StockQuantity > 0)
                                : item.StockQuantity > 0
                        ))
                    .OrderByDescending(item => item.SoldCount)
                    .Select(item => new ProductCardViewModel
                    {
                        ProductId = item.ProductId,
                        CategoryId = item.CategoryId,
                        ProductName = item.ProductName,
                        Brand = item.Brand,
                        CategoryName = item.Category.CategoryName,
                        Price = item.Price,
                        DiscountPercent = item.DiscountPercent,
                        DiscountStartDate = item.DiscountStartDate,
                        DiscountEndDate = item.DiscountEndDate,
                        ImageUrl = item.ImageUrl,
                        SoldCount = item.SoldCount,
                        RatingAvg = item.RatingAvg,
                        RatingCount = item.RatingCount,
                        VariantCount = item.ProductVariants.Count(),
                        HasVariants = item.ProductVariants.Any(),
                        HetHang = false
                    })
                    .ToList();
            }
        }

        private List<ProductCardViewModel> GetBestSellingProducts(int limit)
        {
            using (Lap_Trinh_Web_Final_Project_Entities db =
                new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Products
                    .Where(item =>
                        item.Status == "active" &&
                        (
                            item.ProductVariants.Any()
                                ? item.ProductVariants.Any(
                                    variant => variant.StockQuantity > 0)
                                : item.StockQuantity > 0
                        ))
                    .OrderByDescending(item => item.SoldCount)
                    .ThenByDescending(item => item.PublishedAt)
                    .Take(limit)
                    .Select(item => new ProductCardViewModel
                    {
                        ProductId = item.ProductId,
                        CategoryId = item.CategoryId,
                        ProductName = item.ProductName,
                        Brand = item.Brand,
                        CategoryName = item.Category.CategoryName,
                        Price = item.Price,
                        DiscountPercent = item.DiscountPercent,
                        DiscountStartDate = item.DiscountStartDate,
                        DiscountEndDate = item.DiscountEndDate,
                        ImageUrl = item.ImageUrl,
                        SoldCount = item.SoldCount,
                        RatingAvg = item.RatingAvg,
                        RatingCount = item.RatingCount,
                        VariantCount = item.ProductVariants.Count(),
                        HasVariants = item.ProductVariants.Any(),
                        HetHang = false
                    })
                    .ToList();
            }
        }

        private void AddScore(
            Dictionary<long, int> scores,
            long productId,
            int value)
        {
            int currentScore;

            if (scores.TryGetValue(productId, out currentScore))
            {
                scores[productId] = currentScore + value;
            }
            else
            {
                scores.Add(productId, value);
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
                List<CreateIndexModel<ProductClickLog>> indexes =
                    new List<CreateIndexModel<ProductClickLog>>();

                indexes.Add(
                    new CreateIndexModel<ProductClickLog>(
                        Builders<ProductClickLog>.IndexKeys
                            .Ascending(item => item.UserId)));

                indexes.Add(
                    new CreateIndexModel<ProductClickLog>(
                        Builders<ProductClickLog>.IndexKeys
                            .Ascending(item => item.VisitorId)));

                indexes.Add(
                    new CreateIndexModel<ProductClickLog>(
                        Builders<ProductClickLog>.IndexKeys
                            .Ascending(item => item.ProductId)));

                indexes.Add(
                    new CreateIndexModel<ProductClickLog>(
                        Builders<ProductClickLog>.IndexKeys
                            .Descending(item => item.ClickedAt)));

                await clickCollection.Indexes.CreateManyAsync(indexes);
                indexesCreated = true;
            }
            catch (MongoException)
            {
                // Thử tạo index lại ở request sau nếu MongoDB đang bận.
            }
            finally
            {
                Interlocked.Exchange(ref indexCreationStarted, 0);
            }
        }
    }
}
