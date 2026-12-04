using System;
using System.Linq;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project.Services;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class NotificationsController : Controller
    {
        private readonly NotificationService service = new NotificationService();

        [HttpGet]
        public ActionResult GetRecent()
        {
            long userId;
            if (!TryGetUserId(out userId)) return Unauthorized();
            return Json(new
            {
                success = true,
                notifications = service.GetRecent(userId, 12).Select(item => new
                {
                    notificationId = item.NotificationId,
                    title = item.Title,
                    message = item.Message,
                    type = item.Type,
                    referenceUrl = item.ReferenceUrl,
                    isRead = item.IsRead,
                    createdAt = item.CreatedAt
                }),
                unreadCount = service.GetUnreadCount(userId)
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MarkAsRead(long id)
        {
            long userId;
            if (!TryGetUserId(out userId)) return Unauthorized();
            service.MarkAsRead(userId, id);
            return Json(new { success = true, unreadCount = service.GetUnreadCount(userId) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MarkAllAsRead()
        {
            long userId;
            if (!TryGetUserId(out userId)) return Unauthorized();
            service.MarkAllAsRead(userId);
            return Json(new { success = true, unreadCount = 0 });
        }

        private bool TryGetUserId(out long userId)
        {
            userId = 0;
            return Session["AccountRole"] as string == "user" &&
                long.TryParse(Convert.ToString(Session["UserId"]), out userId) && userId > 0;
        }

        private ActionResult Unauthorized()
        {
            Response.StatusCode = 401;
            Response.TrySkipIisCustomErrors = true;
            return Json(new { success = false, message = "Vui lòng đăng nhập để xem thông báo." }, JsonRequestBehavior.AllowGet);
        }
    }
}
