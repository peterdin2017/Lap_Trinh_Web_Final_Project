using Microsoft.AspNet.SignalR;
using Microsoft.Owin;
using Owin;

[assembly: OwinStartup(typeof(Lap_Trinh_Web_Final_Project.Startup))]

namespace Lap_Trinh_Web_Final_Project
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            app.MapSignalR("/supportChatHub", new HubConfiguration
            {
                EnableDetailedErrors = false
            });
        }
    }
}