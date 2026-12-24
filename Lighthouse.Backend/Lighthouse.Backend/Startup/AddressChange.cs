namespace Lighthouse.Backend.Startup
{
    /// <param name="Host">What the host opens instead of its configured urls and ports. Null when those stay.</param>
    /// <param name="WebServerSettings">
    /// Replaces the web server's own settings as a whole, because an endpoint among them can only be left out,
    /// not emptied. Null when those stay.
    /// </param>
    public sealed record AddressChange(HostAddresses? Host, IConfigurationSection? WebServerSettings)
    {
        public static readonly AddressChange None = new(null, null);
    }
}
