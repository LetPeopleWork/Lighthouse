namespace Lighthouse.Backend.Startup
{
    /// <summary>
    /// The addresses an operator configured, in the three places the web server takes them from: its own
    /// endpoints, a list of urls, or a list of ports. It opens only the first place that names any address, unless
    /// a setting puts the urls and ports before the endpoints.
    /// </summary>
    public sealed class ConfiguredAddresses(IConfiguration settings)
    {
        private const string WebServerSection = "Kestrel";

        private readonly IConfigurationSection[] endpoints =
            [.. settings.GetSection($"{WebServerSection}:Endpoints").GetChildren()];

        private string[] Urls => ValuesOf(WebHostDefaults.ServerUrlsKey);

        private string[] HttpPorts => ValuesOf(WebHostDefaults.HttpPortsKey);

        private string[] HttpsPorts => ValuesOf(WebHostDefaults.HttpsPortsKey);

        private bool HostNamesNone => Urls.Length == 0 && HttpPorts.Length == 0 && HttpsPorts.Length == 0;

        private bool HostIsPreferred =>
            settings[WebHostDefaults.PreferHostingUrlsKey] is { } value
            && (value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase));

        private bool EndpointsWin => endpoints.Length > 0 && (HostNamesNone || !HostIsPreferred);

        public bool AreNone => endpoints.Length == 0 && HostNamesNone;

        public bool ShareACertificateOfTheWebServer =>
            NamesACertificate(settings.GetSection($"{WebServerSection}:Certificates:Default"));

        public bool IncludeOneWithItsOwnCertificate =>
            EndpointsWin && endpoints.Any(endpoint => IsHttps(endpoint) && BringsItsOwnCertificate(endpoint));

        public bool NeedACertificate
        {
            get
            {
                if (EndpointsWin)
                {
                    return endpoints.Any(NeedsACertificate);
                }

                return Urls.Length > 0 ? Urls.Any(IsHttps) : HttpsPorts.Length > 0;
            }
        }

        // Every place is cleaned, also one that another place wins over today: once the winner has no
        // address left, the web server turns to the next one.
        public AddressChange CloseThoseThatNeedACertificate()
        {
            var hostNamesHttps = Urls.Any(IsHttps) || HttpsPorts.Length > 0;

            return new AddressChange(
                hostNamesHttps ? HostAddresses.HttpOnly(HttpUrls()) : null,
                WebServerSettingsWithout([.. endpoints.Where(NeedsACertificate)]));
        }

        private string[] HttpUrls()
        {
            string[] urls = [.. Urls.Where(url => !IsHttps(url))];

            return urls.Length > 0 ? urls : [.. HttpPorts.Select(port => $"{Uri.UriSchemeHttp}://*:{port}")];
        }

        private IConfigurationSection? WebServerSettingsWithout(IConfigurationSection[] closed)
        {
            if (closed.Length == 0)
            {
                return null;
            }

            var remaining = settings.GetSection(WebServerSection).AsEnumerable()
                .Where(setting => setting.Value is not null && !closed.Any(endpoint => BelongsTo(endpoint, setting.Key)));

            return new ConfigurationBuilder().AddInMemoryCollection(remaining).Build().GetSection(WebServerSection);
        }

        private string[] ValuesOf(string name) =>
            (settings[name] ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        private static bool BelongsTo(IConfigurationSection endpoint, string setting) =>
            setting.StartsWith($"{endpoint.Path}:", StringComparison.OrdinalIgnoreCase);

        private static bool NeedsACertificate(IConfigurationSection endpoint) => IsHttps(endpoint) && !BringsItsOwnCertificate(endpoint);

        private static bool IsHttps(IConfigurationSection endpoint) => IsHttps(endpoint["Url"] ?? string.Empty);

        private static bool IsHttps(string url) => url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        private static bool BringsItsOwnCertificate(IConfigurationSection endpoint) =>
            NamesACertificate(endpoint.GetSection("Certificate"))
            || endpoint.GetSection("Sni").GetChildren().Any(host => NamesACertificate(host.GetSection("Certificate")));

        // The web server finds a certificate by its file or by its name in the machine's certificate store.
        private static bool NamesACertificate(IConfigurationSection certificate) =>
            !string.IsNullOrEmpty(certificate["Path"]) || !string.IsNullOrEmpty(certificate["Subject"]);
    }
}
