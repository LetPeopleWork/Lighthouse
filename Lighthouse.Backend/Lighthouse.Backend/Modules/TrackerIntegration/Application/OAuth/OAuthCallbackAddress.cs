using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth
{
    public class OAuthCallbackAddress(IServiceConfig serviceConfig, IHttpContextAccessor httpContextAccessor)
    {
        private const string CallbackPath = "/api/oauth/callback";

        public Uri Resolve()
        {
            return new Uri(new Uri(ResolveBaseUrl()), CallbackPath);
        }

        private string ResolveBaseUrl()
        {
            if (!string.IsNullOrWhiteSpace(serviceConfig.BaseUrl))
            {
                return serviceConfig.BaseUrl;
            }

            var request = httpContextAccessor.HttpContext?.Request;
            if (request is null || !request.Host.HasValue)
            {
                throw new InvalidOperationException(
                    "Lighthouse:BaseUrl is not configured and no HTTP request context is available. " +
                    "Set Lighthouse:BaseUrl in server configuration so OAuth callback URLs can be derived.");
            }

            return $"{request.Scheme}://{request.Host.Value}";
        }
    }
}
