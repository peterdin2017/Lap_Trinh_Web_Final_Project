using System.Configuration;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project;

namespace Lap_Trinh_Web_Final_Project.Areas.Auth
{
    public class AuthAreaRegistration : AreaRegistration
    {
        public override string AreaName
        {
            get
            {
                return "Auth";
            }
        }

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Auth_default",
                "Auth/{controller}/{action}/{id}",
                new
                {
                    action = "Index",
                    id = UrlParameter.Optional
                },
                new
                {
                    // Cho phép cả host Store (localhost) và host Admin (admin.localhost)
                    host = new HostNameConstraint(
                        ConfigurationManager.AppSettings["StoreHost"],
                        ConfigurationManager.AppSettings["AdminHost"])
                },
                new[] { "Lap_Trinh_Web_Final_Project.Areas.Auth.Controllers.*" }
            );
        }
    }
}