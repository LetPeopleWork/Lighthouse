namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>
    /// Represents an option required by an authentication method.
    /// </summary>
    public class AuthenticationMethodOption
    {
        public required string Key { get; init; }
        public required string DisplayName { get; init; }
        public required bool IsSecret { get; init; }
        public bool IsOptional { get; init; } = false;
    }
}
