using System.Net.Http.Headers;
using System.Text;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Where a card repository is, together with the token for it. A token exists only beside an https address, so no later step
    /// can send one in the open. This is not a record, because a record prints everything it holds.
    /// </summary>
    public sealed class CardRepositoryAddress : IEquatable<CardRepositoryAddress>
    {
        private const string UserNameBesideAToken = "x-access-token";

        private readonly string address;

        private readonly string? token;

        private CardRepositoryAddress(Uri uri, string? token)
        {
            address = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
            Host = uri.Host;
            this.token = token;
        }

        public string Host { get; }

        /// <exception cref="KanbanAsCodeReadException">Lighthouse does not send anything to such an address.</exception>
        public static CardRepositoryAddress From(string entered, string? token)
        {
            if (!Uri.TryCreate(entered.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            {
                throw KanbanAsCodeReadException.NoWebAddress();
            }

            if (uri.UserInfo.Length > 0)
            {
                throw KanbanAsCodeReadException.SignInInTheAddress();
            }

            if (uri.Query.Length > 0 || uri.Fragment.Length > 0)
            {
                throw KanbanAsCodeReadException.MoreThanAnAddress();
            }

            var hasToken = !string.IsNullOrWhiteSpace(token);
            if (hasToken && uri.Scheme != Uri.UriSchemeHttps)
            {
                throw KanbanAsCodeReadException.TokenWithoutEncryption();
            }

            return new CardRepositoryAddress(uri, hasToken ? token : null);
        }

        public override string ToString() => address;

        /// <summary>Two are equal only when the token is the same too.</summary>
        public bool Equals(CardRepositoryAddress? other) => other is not null && address == other.address && token == other.token;

        public override bool Equals(object? obj) => Equals(obj as CardRepositoryAddress);

        public override int GetHashCode() => HashCode.Combine(address, token);

        /// <summary>A request to a path below the address. It is the only place that hands out the token.</summary>
        internal HttpRequestMessage RequestTo(string path, HttpContent? content)
        {
            var request = new HttpRequestMessage(content is null ? HttpMethod.Get : HttpMethod.Post, $"{address}{path}") { Content = content };
            if (token is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{UserNameBesideAToken}:{token}")));
            }

            return request;
        }
    }
}
