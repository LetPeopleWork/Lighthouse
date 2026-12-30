using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>One way to sign in at a tracker.</summary>
    public sealed record SignInMethod(string Key, string DisplayName, bool IsPremium, IReadOnlyList<SignInMethodOption> Options)
    {
        public static SignInMethod Of(AuthenticationMethod method)
            => new(method.Key, method.DisplayName, method.IsPremium, [.. method.Options.Select(SignInMethodOption.Of)]);
    }
}
