using System.Security.Claims;

namespace Lighthouse.Backend.Modules.Access.Contracts
{
    /// <summary>The identity of one request, the same one the access check of a schema field judges.</summary>
    public sealed class RequestCaller
    {
        private ClaimsPrincipal? principal;

        /// <summary>Throws while nobody has said who asks, so that this is never read as somebody anonymous.</summary>
        public ClaimsPrincipal Principal
            => principal ?? throw new InvalidOperationException(
                "Who asks is unknown. No schema field of this request has passed the access step. Give the field UnitRead, UnitWrite or ChecksAccessItself.");

        public void Is(ClaimsPrincipal caller) => principal = caller;
    }
}
