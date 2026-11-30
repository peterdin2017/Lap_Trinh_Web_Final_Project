using System.Configuration;
using System.Web.Mvc;
using Lap_Trinh_Web_Final_Project;

namespace Lap_Trinh_Web_Final_Project.Areas.Store
{
    public class StoreAreaRegistration : AreaRegistration
    {
        public override string AreaName
        {
            get
            {
                return "Store";
            }
        }

        public override void RegisterArea(AreaRegistrationContext context)
        {
            // Store chạy ở host localhost nên không cần tiền tố /Store
            // Ví dụ: /login, /register, /products, và / là trang chủ
            context.MapRoute(
                "Store_default",
                "{controller}/{action}/{id}",
                new
                {
                    controller = "Home",
                    action = "Index",
                    id = UrlParameter.Optional
                },
                new
                {
                    host = new HostNameConstraint(
                        ConfigurationManager.AppSettings["StoreHost"]),

                    // Không khớp /Auth/... (để area Auth xử lý)
                    controller = @"^(?!Auth$).+$"
                },
                new[] { "Lap_Trinh_Web_Final_Project.Areas.Store.Controllers.*" }
            );
        }
    }
}