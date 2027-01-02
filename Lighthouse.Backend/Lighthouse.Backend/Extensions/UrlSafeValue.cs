using System.Security.Cryptography;

namespace Lighthouse.Backend.Extensions
{
    public static class UrlSafeValue
    {
        /// <summary>
        /// A cryptographically random value in base64url - safe in a header, a URL and a JSON body
        /// without further escaping.
        /// </summary>
        /// <remarks>
        /// The API key and the OAuth state token spell this out inline. They are security paths with their own
        /// tests, so folding them in belongs in a change that is about them.
        /// </remarks>
        public static string Generate(int byteLength)
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(byteLength))
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }
    }
}
