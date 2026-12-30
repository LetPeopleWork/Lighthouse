namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>A setting of a connection as the page sends it. A secret that is left as it is comes without a value.</summary>
    public sealed record ConnectionOptionInput(string Key, string Value, bool IsSecret, bool IsOptional);
}
