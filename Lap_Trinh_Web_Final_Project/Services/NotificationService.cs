using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using Microsoft.AspNet.SignalR;
using Lap_Trinh_Web_Final_Project.Hubs;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public class NotificationService
    {
        public void CreateOrderNotification(
            long userId,
            string orderCode,
            string title,
            string message,
            string type)
        {
            if (userId <= 0) throw new ArgumentOutOfRangeException("userId");
            if (string.IsNullOrWhiteSpace(title) || title.Length > 150)
                throw new ArgumentException("Tiêu đề thông báo không hợp lệ.", "title");
            if (string.IsNullOrWhiteSpace(message))
                throw new ArgumentException("Nội dung thông báo không hợp lệ.", "message");

            string normalizedType = NormalizeType(type);
            if (message.Length > 500) message = message.Substring(0, 500);
            string referenceUrl = string.IsNullOrWhiteSpace(orderCode)
                ? "/Account/Orders"
                : "/Account/OrderDetail?orderCode=" + Uri.EscapeDataString(orderCode);

            long notificationId;
            DateTime createdAt = DateTime.Now;
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                notificationId = db.Database.SqlQuery<long>(
                    @"INSERT INTO dbo.UserNotifications
                        (UserId, Title, Message, Type, ReferenceUrl, IsRead, CreatedAt)
                      VALUES
                        (@userId, @title, @message, @type, @url, 0, GETDATE());
                      SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
                    new SqlParameter("@userId", userId),
                    new SqlParameter("@title", title),
                    new SqlParameter("@message", message),
                    new SqlParameter("@type", normalizedType),
                    new SqlParameter("@url", (object)referenceUrl ?? DBNull.Value))
                    .Single();
            }

            var notification = new UserNotification
            {
                NotificationId = notificationId,
                UserId = userId,
                Title = title,
                Message = message,
                Type = normalizedType,
                ReferenceUrl = referenceUrl,
                IsRead = false,
                CreatedAt = createdAt
            };

            // Notification is already persisted. A SignalR failure must not undo the order update.
            try
            {
                var hub = GlobalHost.ConnectionManager.GetHubContext<SupportChatHub>();
                hub.Clients.Group("Customer_" + userId).ReceiveNotification(notification);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Notification SignalR broadcast failed: " + ex);
            }
        }

        public IList<UserNotification> GetRecent(long userId, int take = 12)
        {
            take = Math.Max(1, Math.Min(15, take));
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Database.SqlQuery<UserNotification>(
                    @"SELECT TOP (@take) NotificationId, UserId, Title, Message, Type,
                             ReferenceUrl, IsRead, CreatedAt
                      FROM dbo.UserNotifications
                      WHERE UserId = @userId
                      ORDER BY CreatedAt DESC, NotificationId DESC",
                    new SqlParameter("@take", take),
                    new SqlParameter("@userId", userId)).ToList();
            }
        }

        public int GetUnreadCount(long userId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Database.SqlQuery<int>(
                    "SELECT COUNT(1) FROM dbo.UserNotifications WHERE UserId = @userId AND IsRead = 0",
                    new SqlParameter("@userId", userId)).Single();
            }
        }

        public bool MarkAsRead(long userId, long notificationId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Database.ExecuteSqlCommand(
                    @"UPDATE dbo.UserNotifications SET IsRead = 1
                      WHERE UserId = @userId AND NotificationId = @notificationId AND IsRead = 0",
                    new SqlParameter("@userId", userId),
                    new SqlParameter("@notificationId", notificationId)) > 0;
            }
        }

        public int MarkAllAsRead(long userId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                db.Database.ExecuteSqlCommand(
                    "UPDATE dbo.UserNotifications SET IsRead = 1 WHERE UserId = @userId AND IsRead = 0",
                    new SqlParameter("@userId", userId));
            }
            return 0;
        }

        public static long GetUserIdByAccountId(long accountId)
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.Users.Where(x => x.AccountId == accountId)
                    .Select(x => (long?)x.UserId).FirstOrDefault() ?? 0;
            }
        }

        private static string NormalizeType(string type)
        {
            string[] allowed = { "ORDER_CONFIRMED", "ORDER_SHIPPING", "ORDER_COMPLETED", "ORDER_CANCELLED" };
            return allowed.Contains(type) ? type : "ORDER";
        }
    }
}
