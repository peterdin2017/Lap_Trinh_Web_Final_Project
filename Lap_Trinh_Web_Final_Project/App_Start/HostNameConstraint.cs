using System;
using System.Collections.Generic;
using System.Configuration;
using System.Web;
using System.Web.Routing;

namespace Lap_Trinh_Web_Final_Project
{
    public sealed class HostNameConstraint : IRouteConstraint
    {
        private readonly HashSet<string> allowedHosts;

        public HostNameConstraint(string primaryHost, params string[] aliases)
        {
            allowedHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(primaryHost))
                allowedHosts.Add(primaryHost.Trim());

            if (aliases == null) return;

            foreach (string alias in aliases)
            {
                if (!string.IsNullOrWhiteSpace(alias))
                    allowedHosts.Add(alias.Trim());
            }
        }

        public bool Match(
            HttpContextBase httpContext,
            Route route,
            string parameterName,
            RouteValueDictionary values,
            RouteDirection routeDirection)
        {
            if (routeDirection == RouteDirection.UrlGeneration)
                return true;

            string host = httpContext?.Request?.Url?.Host;
            return !string.IsNullOrEmpty(host) && allowedHosts.Contains(host);
        }
    }

    // Xác định request đang vào cổng nào (store hay admin) dựa trên HOST.
    // Dùng thay cho tham số "portal" do client gửi lên, vì client có thể sửa tùy ý.
    public static class PortalResolver
    {
        public const string Admin = "admin";
        public const string Store = "store";

        // Host trùng AdminHost trong Web.config thì là admin, còn lại là store
        public static string TuHost(HttpRequestBase request)
        {
            string host = request?.Url?.Host;
            string adminHost = ConfigurationManager.AppSettings["AdminHost"];

            if (!string.IsNullOrWhiteSpace(host)
                && !string.IsNullOrWhiteSpace(adminHost)
                && string.Equals(host, adminHost.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return Admin;
            }

            return Store;
        }
    }
}