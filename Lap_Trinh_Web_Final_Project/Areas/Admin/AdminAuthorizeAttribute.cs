using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using System;
using System.Linq;
using Lap_Trinh_Web_Final_Project.Models;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin
{
    public class AdminAuthorizeAttribute : AuthorizeAttribute
    {
        // true = được vào, false = bị chặn
        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            if (httpContext == null || httpContext.Session == null) return false;
            long accountId;
            if (!long.TryParse(Convert.ToString(httpContext.Session["AdminAccountId"]), out accountId)) return false;

            using (var db = new Lap_Trinh_Web_Final_Project_Entities())
            {
                bool allowed = db.Accounts.Any(a => a.AccountId == accountId && a.Role == "admin" && a.Status == "active" && a.IsVerified);
                if (!allowed)
                {
                    httpContext.Session.Remove("AdminAccountId");
                    httpContext.Session.Remove("AdminEmail");
                }
                return allowed;
            }
        }

        // Bị chặn thì chuyển về trang đăng nhập admin
        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            filterContext.Result = new RedirectToRouteResult(
                new RouteValueDictionary(new
                {
                    area = "Admin",
                    controller = "AdminLogin",
                    action = "Index"
                }));
        }
    }
}
