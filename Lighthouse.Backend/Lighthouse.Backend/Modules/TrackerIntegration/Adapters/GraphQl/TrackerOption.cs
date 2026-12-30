using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>A setting of a new connection with the value it starts with.</summary>
    public sealed record TrackerOption(string Key, string Value, bool IsSecret, bool IsOptional)
    {
        public static TrackerOption Of(WorkTrackingSystemConnectionOption option) => new(option.Key, option.Value, option.IsSecret, option.IsOptional);
    }
}
