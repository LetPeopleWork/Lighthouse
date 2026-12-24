namespace Lighthouse.Backend.Startup
{
    /// <summary>
    /// The addresses the host opens. There is always at least one: the host remembers the urls it was created
    /// with and goes back to them when it finds none, so "nothing left" would open what was just closed.
    /// </summary>
    public sealed record HostAddresses
    {
        private const string DefaultHttp = "http://localhost:5000";
        private const string DefaultHttps = "https://localhost:5001";

        public static readonly HostAddresses Defaults = new([DefaultHttp, DefaultHttps]);

        private HostAddresses(string[] urls)
        {
            Urls = string.Join(';', urls);
        }

        public string Urls { get; }

        public static HostAddresses HttpOnly(string[] urls) => new(urls.Length > 0 ? urls : [DefaultHttp]);
    }
}
