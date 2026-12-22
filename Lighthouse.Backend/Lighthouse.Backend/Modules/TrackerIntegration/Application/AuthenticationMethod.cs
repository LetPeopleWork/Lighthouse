namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>
    /// Represents an authentication method with its display name and required options.
    /// </summary>
    public class AuthenticationMethod
    {
        public required string Key { get; init; }
        public required string DisplayName { get; init; }
        public required List<AuthenticationMethodOption> Options { get; init; }
        public bool IsPremium { get; init; }
    }
}
