using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Lap_Trinh_Web_Final_Project.Models;
using Microsoft.ML;
using Microsoft.ML.Data;
using Newtonsoft.Json;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public class ProductSalesFeature
    {
        [LoadColumn(0)]
        public float StockQuantity
        {
            get; set;
        }
        [LoadColumn(1)]
        public float SoldLast30Days
        {
            get; set;
        }
        [LoadColumn(2)]
        public float DaysSinceCreated
        {
            get; set;
        }
        [LoadColumn(3)]
        public float PriceInMillions
        {
            get; set;
        }
        [LoadColumn(4)]
        public float Label
        {
            get; set;
        }
    }

    public class ProductDiscountPrediction
    {
        [ColumnName("Score")]
        public float PriorityScore
        {
            get; set;
        }
    }

    public class DiscountModelMetadata
    {
        public DateTime TrainedAt
        {
            get; set;
        }
        public double RSquared
        {
            get; set;
        }
        public int TrainingRows
        {
            get; set;
        }
        public string Algorithm
        {
            get; set;
        }
    }

    public class DiscountRecommendation
    {
        public long ProductId
        {
            get; set;
        }
        public string ProductName
        {
            get; set;
        }
        public string ImageUrl
        {
            get; set;
        }
        public decimal Price
        {
            get; set;
        }
        public int StockQuantity
        {
            get; set;
        }
        public int SoldLast30Days
        {
            get; set;
        }
        public int DaysSinceCreated
        {
            get; set;
        }
        public float PriorityScore
        {
            get; set;
        }
        public int RecommendedDiscountPercent
        {
            get; set;
        }
    }

    /// <summary>
    /// ML.NET discount recommendation service for the project's MVC 5 / EF6 application.
    /// </summary>
    public class DiscountLinearMLService
    {
        private static readonly object ModelLock = new object();
        private readonly MLContext mlContext;

        public DiscountLinearMLService()
        {
            mlContext = new MLContext(seed: 42);
        }

        public Task<DiscountModelMetadata> TrainAndSaveModelAsync()
        {
            return Task.Run(delegate { return TrainAndSaveModel(); });
        }

        public Task<List<DiscountRecommendation>> GetRecommendedDiscountProductsAsync(int topN = 10)
        {
            return Task.Run(delegate { return GetRecommendedDiscountProducts(topN); });
        }

        public DiscountModelMetadata ReadMetadata()
        {
            string path = GetMetadataPath();
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(path);
                return JsonConvert.DeserializeObject<DiscountModelMetadata>(json);
            }
            catch
            {
                return null;
            }
        }

        private DiscountModelMetadata TrainAndSaveModel()
        {
            lock (ModelLock)
            {
                List<ProductSalesFeature> rows = BuildTrainingRows();
                IDataView data = mlContext.Data.LoadFromEnumerable(rows);
                var split = mlContext.Data.TrainTestSplit(data, testFraction: 0.2, seed: 42);

                IEstimator<ITransformer> pipeline = mlContext.Transforms
                    .Concatenate("Features",
                        nameof(ProductSalesFeature.StockQuantity),
                        nameof(ProductSalesFeature.SoldLast30Days),
                        nameof(ProductSalesFeature.DaysSinceCreated),
                        nameof(ProductSalesFeature.PriceInMillions))
                    .Append(mlContext.Transforms.NormalizeMinMax("Features"))
                    .Append(mlContext.Regression.Trainers.Sdca(
                        labelColumnName: nameof(ProductSalesFeature.Label),
                        featureColumnName: "Features"));

                ITransformer model = pipeline.Fit(split.TrainSet);
                IDataView predictions = model.Transform(split.TestSet);
                RegressionMetrics metrics = mlContext.Regression.Evaluate(
                    predictions,
                    labelColumnName: nameof(ProductSalesFeature.Label),
                    scoreColumnName: "Score");

                string modelPath = GetModelPath();
                EnsureAppDataDirectory();
                mlContext.Model.Save(model, data.Schema, modelPath);

                double rSquared = metrics.RSquared;
                if (double.IsNaN(rSquared) || double.IsInfinity(rSquared))
                {
                    rSquared = 0d;
                }

                DiscountModelMetadata metadata = new DiscountModelMetadata();
                metadata.TrainedAt = DateTime.Now;
                metadata.RSquared = rSquared;
                metadata.TrainingRows = rows.Count;
                metadata.Algorithm = "Linear Regression · SDCA";
                File.WriteAllText(GetMetadataPath(), JsonConvert.SerializeObject(metadata, Formatting.Indented));
                return metadata;
            }
        }

        private List<ProductSalesFeature> BuildTrainingRows()
        {
            List<ProductSalesFeature> rows = CreateStandardSamples();
            DateTime now = DateTime.Now;
            DateTime since = now.AddDays(-30);

            using (Lap_Trinh_Web_Final_Project_Entities db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                List<Product> products = db.Products.AsNoTracking().ToList();
                List<ProductSalesQuantity> quantities = (from detail in db.OrderDetails.AsNoTracking()
                                                         join order in db.Orders.AsNoTracking() on detail.OrderId equals order.OrderId
                                                         where order.CreatedAt >= since && order.CreatedAt < now && order.OrderStatus != "Cancelled"
                                                         group detail by detail.ProductId into productGroup
                                                         select new ProductSalesQuantity
                                                         {
                                                             ProductId = productGroup.Key,
                                                             Quantity = productGroup.Sum(x => x.Quantity)
                                                         }).ToList();

                for (int i = 0; i < products.Count; i++)
                {
                    Product product = products[i];
                    int sold = 0;
                    for (int j = 0; j < quantities.Count; j++)
                    {
                        if (quantities[j].ProductId == product.ProductId)
                        {
                            sold = quantities[j].Quantity;
                            break;
                        }
                    }

                    DateTime created = product.CreatedAt.HasValue ? product.CreatedAt.Value : now;
                    int days = (int)(now.Date - created.Date).TotalDays;
                    if (days < 0) days = 0;

                    ProductSalesFeature feature = new ProductSalesFeature();
                    feature.StockQuantity = product.StockQuantity;
                    feature.SoldLast30Days = sold;
                    feature.DaysSinceCreated = days;
                    feature.PriceInMillions = (float)(product.Price / 1000000m);
                    feature.Label = CalculateBusinessPriority(feature.StockQuantity, feature.SoldLast30Days,
                        feature.DaysSinceCreated, feature.PriceInMillions);
                    rows.Add(feature);
                }
            }
            return rows;
        }

        private static List<ProductSalesFeature> CreateStandardSamples()
        {
            List<ProductSalesFeature> samples = new List<ProductSalesFeature>();
            int sampleIndex = 0;
            for (int stock = 0; stock < 5; stock++)
            {
                for (int sold = 0; sold < 4; sold++)
                {
                    for (int age = 0; age < 3; age++)
                    {
                        for (int price = 0; price < 2; price++)
                        {
                            ProductSalesFeature sample = new ProductSalesFeature();
                            sample.StockQuantity = 2 + (stock * 12);
                            sample.SoldLast30Days = sold * 5;
                            sample.DaysSinceCreated = 15 + (age * 120);
                            sample.PriceInMillions = 1 + (price * 15) + ((sampleIndex % 3) * 2);
                            sample.Label = CalculateBusinessPriority(sample.StockQuantity, sample.SoldLast30Days,
                                sample.DaysSinceCreated, sample.PriceInMillions);
                            samples.Add(sample);
                            sampleIndex++;
                        }
                    }
                }
            }
            return samples;
        }

        private static float CalculateBusinessPriority(float stock, float sold, float age, float price)
        {
            float score = 20f;
            if (stock >= 15) score += 28f;
            else if (stock >= 8) score += 12f;

            if (sold <= 2) score += 30f;
            else if (sold <= 8) score += 18f;
            else if (sold <= 15) score += 8f;

            if (age >= 180) score += 18f;
            else if (age >= 60) score += 10f;

            if (price >= 20f) score += 4f;
            if (score > 100f) score = 100f;
            if (score < 0f) score = 0f;
            return score;
        }

        private List<DiscountRecommendation> GetRecommendedDiscountProducts(int topN)
        {
            if (topN < 1) topN = 10;
            ITransformer model;
            DataViewSchema schema;
            lock (ModelLock)
            {
                DiscountModelMetadata metadata = ReadMetadata();
                if (!File.Exists(GetModelPath()) || metadata == null)
                {
                    TrainAndSaveModel();
                }

                using (FileStream stream = File.OpenRead(GetModelPath()))
                {
                    model = mlContext.Model.Load(stream, out schema);
                }
            }

            List<Product> products;
            Dictionary<long, int> salesByProduct = new Dictionary<long, int>();
            DateTime now = DateTime.Now;
            DateTime since = now.AddDays(-30);
            using (Lap_Trinh_Web_Final_Project_Entities db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                products = db.Products.AsNoTracking()
                    .Where(p => p.Status == "active" && p.DiscountPercent == 0)
                    .ToList();

                List<ProductSalesQuantity> sales = (from detail in db.OrderDetails.AsNoTracking()
                                                    join order in db.Orders.AsNoTracking() on detail.OrderId equals order.OrderId
                                                    where order.CreatedAt >= since && order.CreatedAt < now && order.OrderStatus != "Cancelled"
                                                    group detail by detail.ProductId into productGroup
                                                    select new ProductSalesQuantity
                                                    {
                                                        ProductId = productGroup.Key,
                                                        Quantity = productGroup.Sum(x => x.Quantity)
                                                    }).ToList();
                for (int i = 0; i < sales.Count; i++)
                {
                    salesByProduct[sales[i].ProductId] = sales[i].Quantity;
                }
            }

            List<DiscountRecommendation> result = new List<DiscountRecommendation>();
            PredictionEngine<ProductSalesFeature, ProductDiscountPrediction> engine =
                mlContext.Model.CreatePredictionEngine<ProductSalesFeature, ProductDiscountPrediction>(model);
            for (int i = 0; i < products.Count; i++)
            {
                Product product = products[i];
                int sold = 0;
                if (salesByProduct.ContainsKey(product.ProductId)) sold = salesByProduct[product.ProductId];
                DateTime created = product.CreatedAt.HasValue ? product.CreatedAt.Value : now;
                int age = (int)(now.Date - created.Date).TotalDays;
                if (age < 0) age = 0;

                ProductSalesFeature input = new ProductSalesFeature();
                input.StockQuantity = product.StockQuantity;
                input.SoldLast30Days = sold;
                input.DaysSinceCreated = age;
                input.PriceInMillions = (float)(product.Price / 1000000m);
                ProductDiscountPrediction prediction = engine.Predict(input);
                float score = prediction.PriorityScore;
                if (float.IsNaN(score) || float.IsInfinity(score)) score = 0f;
                if (score > 100f) score = 100f;
                if (score < 0f) score = 0f;

                int recommendedPercent = 0;
                if (score >= 80f) recommendedPercent = 20;
                else if (score >= 65f) recommendedPercent = 15;
                else if (score >= 50f) recommendedPercent = 10;

                DiscountRecommendation recommendation = new DiscountRecommendation();
                recommendation.ProductId = product.ProductId;
                recommendation.ProductName = product.ProductName;
                recommendation.ImageUrl = product.ImageUrl;
                recommendation.Price = product.Price;
                recommendation.StockQuantity = product.StockQuantity;
                recommendation.SoldLast30Days = sold;
                recommendation.DaysSinceCreated = age;
                recommendation.PriorityScore = score;
                recommendation.RecommendedDiscountPercent = recommendedPercent;
                result.Add(recommendation);
            }

            result = result.OrderByDescending(x => x.PriorityScore).Take(topN).ToList();
            return result;
        }

        private static string GetModelPath()
        {
            return Path.Combine(GetAppDataPath(), "discount_linear_model.zip");
        }

        private static string GetMetadataPath()
        {
            return Path.Combine(GetAppDataPath(), "discount_model_meta.json");
        }

        private static string GetAppDataPath()
        {
            string applicationRoot = HttpRuntime.AppDomainAppPath;
            if (string.IsNullOrWhiteSpace(applicationRoot))
            {
                applicationRoot = AppDomain.CurrentDomain.BaseDirectory;
            }
            return Path.Combine(applicationRoot, "App_Data");
        }

        private static void EnsureAppDataDirectory()
        {
            string path = GetAppDataPath();
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }

        private class ProductSalesQuantity
        {
            public long ProductId
            {
                get; set;
            }
            public int Quantity
            {
                get; set;
            }
        }
    }
}
