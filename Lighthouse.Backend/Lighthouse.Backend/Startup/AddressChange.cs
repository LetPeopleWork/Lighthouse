namespace Lighthouse.Backend.Startup
{
    /// <summary>
    /// What must differ from the configured addresses. Hosting settings are replaced one by one. The web
    /// server's own settings are replaced as a whole, because an endpoint among them can only be left out,
    /// not emptied. Null means that they stay as they are.
    /// </summary>
    public sealed record AddressChange(
        IReadOnlyDictionary<string, string?> HostingSettings, IConfigurationSection? WebServerSettings)
    {
        public static readonly AddressChange None = new(new Dictionary<string, string?>(), null);
    }
}
