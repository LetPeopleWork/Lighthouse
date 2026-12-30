using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>One setting of a connection.</summary>
    /// <param name="Value">Null for a secret, which never leaves the server.</param>
    /// <param name="SecretState">Null for an option that is no secret.</param>
    public sealed record ConnectionOption(string Key, string? Value, bool IsOptional, ConnectionSecretState? SecretState)
    {
        public static ConnectionOption Of(ListedConnectionOption option)
            => new(option.Key, option.IsSecret ? null : option.Value, option.IsOptional, option.SecretState?.ToSchema());
    }
}
