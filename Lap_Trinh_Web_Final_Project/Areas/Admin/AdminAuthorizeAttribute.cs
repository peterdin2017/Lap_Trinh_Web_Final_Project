using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin
{
    public class AdminAuthorizeAttribute : AuthorizeAttribute
    {
        // true = được vào, false = bị chặn
        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            return httpContext.Session["AdminAccountId"] != null;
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