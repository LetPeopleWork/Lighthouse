using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>An option as it may be shown: a secret has no value, and says whether it can still be read where that was looked up.</summary>
    public sealed record ListedConnectionOption
    {
        private ListedConnectionOption()
        {
        }

        public string Key { get; private init; } = string.Empty;

        public string Value { get; private init; } = string.Empty;

        public bool IsSecret { get; private init; }

        public bool IsOptional { get; private init; }

        public SecretState? SecretState { get; private init; }

        public static ListedConnectionOption Of(WorkTrackingSystemConnectionOption option, SecretState? secretState = null)
            => new()
            {
                Key = option.Key,
                Value = option.IsSecret ? string.Empty : option.Value,
                IsSecret = option.IsSecret,
                IsOptional = option.IsOptional,
                SecretState = option.IsSecret ? secretState : null,
            };
    }
}
