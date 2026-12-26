using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.API
{
    public sealed class ReportCallerRights(RequestCaller request, ICurrentUserProfileService profiles, IAuthModeResolver authModes) : IReportCallerRights
    {
        private readonly Lock gate = new();

        private Task<ReportNoteCaller>? noteCaller;

        // Several fields of one request ask at the same moment, and the profile is read only once for all of them.
        public Task<ReportNoteCaller> NoteCaller(CancellationToken cancellationToken)
        {
            lock (gate)
            {
                return noteCaller ??= Resolve(cancellationToken);
            }
        }

        private async Task<ReportNoteCaller> Resolve(CancellationToken cancellationToken)
        {
            var principal = request.Principal;
            var mode = authModes.Resolve().Mode;
            var profile = mode == AuthMode.Enabled
                ? await profiles.GetOrCreateFromPrincipalAsync(principal, cancellationToken)
                : null;

            return ReportNoteCallers.Of(mode, profile);
        }
    }
}
