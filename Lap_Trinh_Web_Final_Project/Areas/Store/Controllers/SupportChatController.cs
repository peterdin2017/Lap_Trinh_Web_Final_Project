using System;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Models;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class SupportChatController : Controller
    {
        [HttpGet]
        public ActionResult Ticket()
        {
            long userId;
            if (!TryGetCustomerUserId(out userId)) return Unauthorized();

            return Json(new { success = true, ticket = SupportChatTicket.Create(userId, "Customer") }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult History()
        {
            long userId;
            if (!TryGetCustomerUserId(out userId)) return Unauthorized();

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var messages = db.ChatMessages
                    .Where(m => m.ChatConversation.CustomerId == userId)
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

                return Json(new { success = true, messages = messages }, JsonRequestBehavior.AllowGet);
            }
        }

        private ActionResult Unauthorized()
        {
            Response.StatusCode = 401;
            Response.TrySkipIisCustomErrors = true;
            return Json(new { success = false, message = "Đăng nhập để bắt đầu trò chuyện." }, JsonRequestBehavior.AllowGet);
        }

        private bool TryGetCustomerUserId(out long userId)
        {
            userId = 0;
            long accountId;
            if (Session["AccountRole"] as string != "user" ||
                !long.TryParse(Convert.ToString(Session["AccountId"]), out accountId)) return false;

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                var user = db.Users.FirstOrDefault(u => u.AccountId == accountId &&
                    u.Account.Role == "user" && u.Account.Status == "active" && u.Account.IsVerified);
                if (user == null) return false;
                userId = user.UserId;
                return true;
            }
        }
    }
}
