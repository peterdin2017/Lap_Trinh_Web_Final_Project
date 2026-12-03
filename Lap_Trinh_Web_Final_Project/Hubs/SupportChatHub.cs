using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Hubs
{
    public class SupportChatHub : Hub
    {
        private const string AdminsGroup = "Admins_Support";

        public override async Task OnConnected()
        {
            var identity = SupportChatTicket.Read(Context.QueryString["ticket"]);

            if (identity == null)
                throw new HubException("Cần đăng nhập để sử dụng hỗ trợ trực tuyến.");

            if (identity.Role == "Admin")
                await Groups.Add(Context.ConnectionId, AdminsGroup);
            else
                await Groups.Add(
                    Context.ConnectionId,
                    CustomerGroup(identity.UserId));

            await base.OnConnected();
        }

        public Task SendMessageFromCustomer(string content)
        {
            var identity = RequireIdentity("Customer");
            content = NormalizeContent(content);

            ChatMessage message;
            long conversationId;

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var conversation = db.ChatConversations
                    .FirstOrDefault(c => c.CustomerId == identity.UserId);

                DateTime now = DateTime.Now;

                if (conversation == null)
                {
                    conversation = new ChatConversation
                    {
                        CustomerId = identity.UserId,
                        LastMessage = content,
                        LastMessageAt = now,
                        UnreadAdminCount = 1,
                        UnreadCustomerCount = 0,
                        CreatedAt = now
                    };

                    db.ChatConversations.Add(conversation);
                }
                else
                {
                    conversation.LastMessage = content;
                    conversation.LastMessageAt = now;
                    conversation.UnreadAdminCount++;
                }

                db.SaveChanges();
                conversationId = conversation.ConversationId;

                message = new ChatMessage
                {
                    ConversationId = conversationId,
                    SenderId = identity.UserId,
                    SenderRole = "Customer",
                    Content = content,
                    IsRead = false,
                    CreatedAt = now
                };

                db.ChatMessages.Add(message);
                db.SaveChanges();
                transaction.Commit();
            }

            var dto = NewMessage(message);

            Clients.Group(AdminsGroup).ReceiveCustomerMessage(new
            {
                conversationId = conversationId,
                customerId = identity.UserId,
                message = dto
            });

            Clients.Group(AdminsGroup)
                .UnreadTotalUpdated(GetUnreadAdminTotal());

            Clients.Caller.ReceiveCustomerMessage(dto);
            return Task.FromResult(0);
        }

        public Task SendMessageFromAdmin(long conversationId, string content)
        {
            var identity = RequireIdentity("Admin");
            content = NormalizeContent(content);

            ChatMessage message;
            long customerId;

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                var conversation = db.ChatConversations
                    .SingleOrDefault(c => c.ConversationId == conversationId);

                if (conversation == null)
                    throw new HubException("Không tìm thấy cuộc hội thoại.");

                DateTime now = DateTime.Now;
                customerId = conversation.CustomerId;

                conversation.LastMessage = content;
                conversation.LastMessageAt = now;
                conversation.UnreadCustomerCount++;

                message = new ChatMessage
                {
                    ConversationId = conversationId,
                    SenderId = identity.UserId,
                    SenderRole = "Admin",
                    Content = content,
                    IsRead = false,
                    CreatedAt = now
                };

                db.ChatMessages.Add(message);
                db.SaveChanges();
                transaction.Commit();
            }

            var dto = NewMessage(message);

            Clients.Group(CustomerGroup(customerId)).ReceiveAdminMessage(dto);
            Clients.Group(AdminsGroup).ReceiveAdminMessage(new
            {
                conversationId = conversationId,
                customerId = customerId,
                message = dto
            });

            return Task.FromResult(0);
        }

        public Task MarkAsReadByAdmin(long conversationId)
        {
            RequireIdentity("Admin");

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var conversation = db.ChatConversations
                    .SingleOrDefault(c => c.ConversationId == conversationId);

                if (conversation == null)
                    return Task.FromResult(0);

                foreach (var message in db.ChatMessages.Where(m =>
                    m.ConversationId == conversationId &&
                    m.SenderRole == "Customer" &&
                    !m.IsRead))
                {
                    message.IsRead = true;
                }

                conversation.UnreadAdminCount = 0;
                db.SaveChanges();
            }

            Clients.Group(AdminsGroup).ConversationRead(new
            {
                conversationId = conversationId,
                role = "Admin"
            });

            Clients.Group(AdminsGroup)
                .UnreadTotalUpdated(GetUnreadAdminTotal());

            return Task.FromResult(0);
        }

        public Task MarkAsReadByCustomer()
        {
            var identity = RequireIdentity("Customer");
            long conversationId;

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var conversation = db.ChatConversations
                    .SingleOrDefault(c => c.CustomerId == identity.UserId);

                if (conversation == null)
                    return Task.FromResult(0);

                conversationId = conversation.ConversationId;

                foreach (var message in db.ChatMessages.Where(m =>
                    m.ConversationId == conversationId &&
                    m.SenderRole == "Admin" &&
                    !m.IsRead))
                {
                    message.IsRead = true;
                }

                conversation.UnreadCustomerCount = 0;
                db.SaveChanges();
            }

            Clients.Group(AdminsGroup).ConversationRead(new
            {
                conversationId = conversationId,
                role = "Customer"
            });

            return Task.FromResult(0);
        }

        private SupportChatIdentity RequireIdentity(string role)
        {
            // SignalR 2 HubCallerContext không có Items.
            // Xác thực lại vé đã ký trên mỗi lần gọi Hub.
            var identity = SupportChatTicket.Read(
                Context.QueryString["ticket"]);

            if (identity == null || identity.Role != role)
                throw new HubException(
                    "Phiên hỗ trợ không hợp lệ hoặc đã hết hạn.");

            return identity;
        }

        private static string NormalizeContent(string content)
        {
            content = (content ?? string.Empty).Trim();

            if (content.Length == 0)
                throw new HubException("Vui lòng nhập nội dung tin nhắn.");

            if (content.Length > 2000)
                throw new HubException("Tin nhắn tối đa 2000 ký tự.");

            return content;
        }

        private static string CustomerGroup(long userId)
        {
            return "Customer_" + userId;
        }

        private static int GetUnreadAdminTotal()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                return db.ChatConversations
                    .Select(c => (int?)c.UnreadAdminCount)
                    .Sum() ?? 0;
            }
        }

        private static object NewMessage(ChatMessage message)
        {
            return new
            {
                messageId = message.MessageId,
                conversationId = message.ConversationId,
                senderId = message.SenderId,
                senderRole = message.SenderRole,
                content = message.Content,
                isRead = message.IsRead,
                createdAt = message.CreatedAt
            };
        }
    }
}