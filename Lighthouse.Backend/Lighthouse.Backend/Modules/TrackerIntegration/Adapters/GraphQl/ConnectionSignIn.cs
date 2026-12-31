using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>How a connection signs in at its tracker, and whether that still works.</summary>
    /// <param name="GrantedRights">Null for a connection that is not signed in at its tracker.</param>
    /// <param name="NeedsConsent">The connection writes back, and its sign-in may only read.</param>
    /// <param name="Methods">Every way its tracker lets somebody sign in, also when the tracker is no longer offered for new connections.</param>
    public sealed record ConnectionSignIn(string Method, bool NeedsReconnect, GrantedRights? GrantedRights, bool NeedsConsent, IReadOnlyList<SignInMethod> Methods)
    {
        public static ConnectionSignIn Of(ListedConnection connection)
            => new(connection.SignInMethod, connection.SignIn.NeedsReconnect, connection.SignIn.GrantedRights?.ToSchema(), connection.SignIn.NeedsConsent, [.. AuthenticationMethodSchema.GetMethodsForSystem(connection.Tracker).Select(SignInMethod.Of)]);
    }
}
