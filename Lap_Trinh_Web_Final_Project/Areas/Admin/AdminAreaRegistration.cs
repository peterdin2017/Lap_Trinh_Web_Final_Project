using System.Configuration;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project;

namespace Lap_Trinh_Web_Final_Project.Areas.Admin
{
    public class AdminAreaRegistration : AreaRegistration
    {
        public override string AreaName
        {
            get
            {
                return "Admin";
            }
        }

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "AdminHostHome",
                "",
                new
                {
                    controller = "Home",
                    action = "Index"
                },
                new
                {
                    host = new HostNameConstraint(
                        ConfigurationManager.AppSettings["AdminHost"])
                },
                new[] { "Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers.*" }
            );

            // Địa chỉ gọn: http://admin.localhost:50246/login
            // Phải đặt TRƯỚC Admin_default
            context.MapRoute(
                "AdminLogin",
                "login",
                new
                {
                    controller = "AdminLogin",
                    action = "Index"
                },
                new
                {
                    host = new HostNameConstraint(
                        ConfigurationManager.AppSettings["AdminHost"])
                },
                new[] { "Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers.*" }
            );

            context.MapRoute(
                "AdminCreateAdmin",
                "Admin/CreateAdmin",
                new
                {
                    controller = "Admins",
                    action = "CreateAdmin"
                },
                new
                {
                    host = new HostNameConstraint(
                        ConfigurationManager.AppSettings["AdminHost"])
                },
                new[] { "Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers.*" }
            );

            context.MapRoute(
                "Admin_default",
                "Admin/{controller}/{action}/{id}",
                new
                {
                    action = "Index",
                    id = UrlParameter.Optional
                },
                new
                {
                    host = new HostNameConstraint(
                        ConfigurationManager.AppSettings["AdminHost"])
                },
                new[] { "Lap_Trinh_Web_Final_Project.Areas.Admin.Controllers.*" }
            );
        }
    }
}
