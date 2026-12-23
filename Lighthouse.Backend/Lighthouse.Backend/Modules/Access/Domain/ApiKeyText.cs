using System.Buffers;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>
    /// The text of an API key, and the one place that knows its two forms. A new key is "lh_", an ID, "_" and a secret;
    /// a key from before has no ID and is only as long as a secret. Both are told apart by length and position, because
    /// the secret may contain "_" and an old key may happen to start with "lh_".
    /// </summary>
    public abstract class ApiKeyText
    {
        private const string Start = "lh_";

        private const char Separator = '_';

        private const int IdByteLength = 8;

        private const int IdLength = IdByteLength * 2;

        private const int ShownIdLength = 8;

        private const int SecretByteLength = 32;

        private const int SecretLength = 43;

        private static readonly int SeparatorPosition = Start.Length + IdLength;

        private static readonly int LengthWithId = SeparatorPosition + 1 + SecretLength;

        private static readonly SearchValues<char> IdCharacters = SearchValues.Create("0123456789abcdef");

        private static readonly SearchValues<char> SecretCharacters = SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_");

        private ApiKeyText(string text)
        {
            Text = text;
            Digest = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        }

        public string Text { get; }

        /// <summary>The fast hash over the whole text. It is enough because the secret is long and random.</summary>
        public string Digest { get; }

        public static WithId Make()
        {
            var publicId = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(IdByteLength));
            var secret = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(SecretByteLength));
            return new WithId($"{Start}{publicId}{Separator}{secret}", publicId);
        }

        /// <summary>The key a caller sent, or nothing when the text has neither form.</summary>
        public static ApiKeyText? Read(string? presented)
        {
            if (presented is null)
            {
                return null;
            }

            if (HasTheFormWithId(presented))
            {
                return new WithId(presented, presented.Substring(Start.Length, IdLength));
            }

            return IsASecret(presented) ? new WithoutId(presented) : null;
        }

        /// <summary>How the key with this ID starts, enough for a person to recognise it in a list.</summary>
        public static string StartOf(string publicId) => Start + publicId[..ShownIdLength];

        // A key that lands in a log could be used by whoever reads the log.
        public sealed override string ToString() => "an API key";

        private static bool HasTheFormWithId(ReadOnlySpan<char> text)
        {
            return text.Length == LengthWithId
                && text.StartsWith(Start, StringComparison.Ordinal)
                && !text[Start.Length..SeparatorPosition].ContainsAnyExcept(IdCharacters)
                && text[SeparatorPosition] == Separator
                && IsASecret(text[(SeparatorPosition + 1)..]);
        }

        private static bool IsASecret(ReadOnlySpan<char> text)
        {
            return text.Length == SecretLength && !text.ContainsAnyExcept(SecretCharacters);
        }

        public sealed class WithId : ApiKeyText
        {
            internal WithId(string text, string publicId)
                : base(text)
            {
                PublicId = publicId;
            }

            public string PublicId { get; }
        }

        public sealed class WithoutId : ApiKeyText
        {
            internal WithoutId(string text)
                : base(text)
            {
            }
        }
    }
}
