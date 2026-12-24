namespace Lighthouse.Backend.Startup
{
    /// <summary>Keys whose private half is public, so a certificate that uses one protects nothing.</summary>
    /// <param name="Fingerprints">SHA-256 of each public key (SubjectPublicKeyInfo), in lower-case hex.</param>
    public sealed record PublishedKeys(IReadOnlyCollection<string> Fingerprints)
    {
        public static readonly PublishedKeys ShippedWithLighthouse = new([]);
    }
}
