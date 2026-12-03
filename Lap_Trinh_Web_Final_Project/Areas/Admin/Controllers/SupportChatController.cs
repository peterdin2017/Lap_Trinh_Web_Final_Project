using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers
{
    [AdminAuthorize]
    public class SupportChatController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            ViewBag.Title = "Hỗ trợ khách hàng";
            ViewBag.PageTitle = "Hỗ trợ khách hàng";
            ViewBag.PageSubtitle = "Tiếp nhận và phản hồi tư vấn trực tuyến";
            ViewBag.ActiveMenu = "support-chat";
            return View();
        }

        [HttpGet]
        public ActionResult UnreadTotal()
        {
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                int count = db.ChatConversations.Select(c => (int?)c.UnreadAdminCount).Sum() ?? 0;
                return Content(count.ToString());
            }
        }

        [HttpGet]
        public ActionResult Ticket()
        {
            long accountId;
            if (!long.TryParse(Convert.ToString(Session["AdminAccountId"]), out accountId))
                return Json(new { success = false, message = "Phiên quản trị đã hết hạn." }, JsonRequestBehavior.AllowGet);

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var user = db.Users.FirstOrDefault(u => u.AccountId == accountId &&
                    u.Account.Role == "admin" && u.Account.Status == "active" && u.Account.IsVerified);
                if (user == null)
                    return Json(new { success = false, message = "Tài khoản quản trị chưa có hồ sơ chat trong Users. Hãy chạy script LiveChat.sql trước." }, JsonRequestBehavior.AllowGet);

                return Json(new { success = true, ticket = SupportChatTicket.Create(user.UserId, "Admin") }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public ActionResult Conversations(string q = null)
        {
            string search = (q ?? string.Empty).Trim();
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var query = db.ChatConversations.AsQueryable();
                if (search.Length > 0)
                {
                    query = query.Where(c => c.User.FullName.Contains(search) ||
                        c.User.Phone.Contains(search) || c.User.Account.Email.Contains(search));
                }

                var items = query.OrderByDescending(c => c.LastMessageAt)
                    .ThenByDescending(c => c.ConversationId)
                    .Select(c => new
                    {
                        conversationId = c.ConversationId,
                        customerId = c.CustomerId,
                        customerName = c.User.FullName,
                        phone = c.User.Phone,
                        email = c.User.Account.Email,
                        lastMessage = c.LastMessage,
                        lastMessageAt = c.LastMessageAt,
                        unreadAdminCount = c.UnreadAdminCount
                    }).ToList();

                return Json(new { success = true, conversations = items }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public ActionResult Messages(long conversationId)
        {
            if (conversationId <= 0) return new HttpStatusCodeResult(400);
            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var items = db.ChatMessages.Where(m => m.ConversationId == conversationId)
                    .OrderBy(m => m.CreatedAt).ThenBy(m => m.MessageId)
                    .Select(m => new
                    {
                        messageId = m.MessageId,
                        conversationId = m.ConversationId,
                        senderId = m.SenderId,
                        senderRole = m.SenderRole,
                        content = m.Content,
                        isRead = m.IsRead,
                        createdAt = m.CreatedAt
                    }).ToList();

                return Json(new { success = true, messages = items }, JsonRequestBehavior.AllowGet);
            }
        }
    }
}
