using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace Lap_Trinh_Web_Final_Project.Services.Mongo
{
    [BsonIgnoreExtraElements]
    public class ProductClickLog
    {
        [BsonId]
        public ObjectId Id
        {
            get; set;
        }

        [BsonElement("userId")]
        [BsonIgnoreIfNull]
        public long? UserId
        {
            get; set;
        }

        [BsonElement("visitorId")]
        public string VisitorId
        {
            get; set;
        }

        [BsonElement("productId")]
        public long ProductId
        {
            get; set;
        }

        [BsonElement("categoryId")]
        [BsonIgnoreIfNull]
        public long? CategoryId
        {
            get; set;
        }

        [BsonElement("sourcePage")]
        public string SourcePage
        {
            get; set;
        }
        [BsonElement("clickedAt")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime ClickedAt
        {
            get; set;
        }
       
    }
}