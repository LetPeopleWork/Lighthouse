using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>Something to enter for a way to sign in.</summary>
    /// <param name="IsAddress">Says where the secrets are sent, so another value asks for them again.</param>
    public sealed record SignInMethodOption(string Key, string DisplayName, bool IsSecret, bool IsOptional, bool IsAddress)
    {
        public static SignInMethodOption Of(AuthenticationMethodOption option)
            => new(option.Key, option.DisplayName, option.IsSecret, option.IsOptional, option.IsAddress);
    }
}
