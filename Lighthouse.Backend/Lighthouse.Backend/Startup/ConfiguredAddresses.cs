namespace Lighthouse.Backend.Startup
{
    /// <summary>
    /// The addresses an operator configured, in the three places the web server takes them from: its own
    /// endpoints, a list of urls, or a list of ports. The first place that names any address wins.
    /// </summary>
    public sealed class ConfiguredAddresses(IConfiguration settings)
    {
        private const string WebServerSection = "Kestrel";
        private const string DefaultAddresses = "http://localhost:5000;https://localhost:5001";

        private readonly IConfigurationSection[] endpoints =
            [.. settings.GetSection($"{WebServerSection}:Endpoints").GetChildren()];

        private string[] Urls => ValuesOf(WebHostDefaults.ServerUrlsKey);

        private string[] HttpsPorts => ValuesOf(WebHostDefaults.HttpsPortsKey);

        public bool AreNone =>
            endpoints.Length == 0 && Urls.Length == 0 && HttpsPorts.Length == 0
            && ValuesOf(WebHostDefaults.HttpPortsKey).Length == 0;

        public bool ShareACertificateOfTheWebServer =>
            NamesACertificate(settings.GetSection($"{WebServerSection}:Certificates:Default"));

        public bool IncludeOneWithItsOwnCertificate => endpoints.Any(endpoint => IsHttps(endpoint) && BringsItsOwnCertificate(endpoint));

        public bool NeedACertificate
        {
            get
            {
                if (endpoints.Length > 0)
                {
                    return endpoints.Any(NeedsACertificate);
                }

                return Urls.Length > 0 ? Urls.Any(IsHttps) : HttpsPorts.Length > 0;
            }
        }

        public static AddressChange OpenTheDefaults() =>
            new(new Dictionary<string, string?> { [WebHostDefaults.ServerUrlsKey] = DefaultAddresses }, null);

        // Every place is cleaned, also one that another place wins over today: once the winner has no
        // address left, the web server turns to the next one.
        public AddressChange CloseThoseThatNeedACertificate()
        {
            var hostingSettings = new Dictionary<string, string?>();

            if (Urls.Any(IsHttps))
            {
                hostingSettings[WebHostDefaults.ServerUrlsKey] = string.Join(';', Urls.Where(url => !IsHttps(url)));
            }

            if (HttpsPorts.Length > 0)
            {
                hostingSettings[WebHostDefaults.HttpsPortsKey] = string.Empty;
            }

            return new AddressChange(hostingSettings, WebServerSettingsWithout([.. endpoints.Where(NeedsACertificate)]));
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
