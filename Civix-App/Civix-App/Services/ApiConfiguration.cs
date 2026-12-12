using System;
using System.Linq;
using System.Reflection;

namespace CivixApp.Services
{
    internal static class ApiConfiguration
    {
        internal static Uri GetBaseAddress(string developmentHost)
        {
            var configuredUrl = typeof(ApiConfiguration).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(attribute => attribute.Key == "CivixApiBaseUrl")?.Value;
            return GetBaseAddress(configuredUrl, developmentHost);
        }

        internal static Uri GetBaseAddress(string configuredUrl, string developmentHost)
        {
#if DEBUG
            if (string.IsNullOrWhiteSpace(configuredUrl) && developmentHost != null)
            {
                configuredUrl = $"http://{developmentHost}:8000";
            }
#endif
            if (!Uri.TryCreate(configuredUrl?.Trim(), UriKind.Absolute, out var url) ||
                string.IsNullOrEmpty(url.Host) || url.UserInfo.Length > 0 ||
                url.Query.Length > 0 || url.Fragment.Length > 0)
            {
                return null;
            }

            var allowed = url.Scheme == Uri.UriSchemeHttps;
#if DEBUG
            allowed = allowed || (url.Scheme == Uri.UriSchemeHttp &&
                string.Equals(url.Host, developmentHost, StringComparison.OrdinalIgnoreCase));
#endif
            return allowed ? new Uri(url.AbsoluteUri.TrimEnd('/') + "/") : null;
        }
    }
}
