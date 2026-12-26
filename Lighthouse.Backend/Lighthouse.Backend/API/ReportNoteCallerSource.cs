using System.Security.Claims;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.API
{
    /// <summary>Who writes a note, taken from the profile of whoever asks.</summary>
    public sealed class ReportNoteCallerSource(RequestCaller request, IAuthModeResolver authModes, ICurrentUserProfileService profiles, CallerReadsInTurn reads) : IReportNoteCallerSource
    {
        private readonly Lock gate = new();

        private Task<ReportNoteCaller>? noteCaller;

        // Several fields of one request ask at the same moment, and the profile is read only once for all of them.
        public Task<ReportNoteCaller> NoteCaller(CancellationToken cancellationToken)
        {
            lock (gate)
            {
                if (noteCaller is null)
                {
                    var principal = request.Principal;
                    noteCaller = reads.Run(() => Resolve(principal, cancellationToken), cancellationToken);
                }

                return noteCaller;
            }
        }

        private async Task<ReportNoteCaller> Resolve(ClaimsPrincipal principal, CancellationToken cancellationToken)
        {
            var mode = authModes.Resolve().Mode;
            var profile = mode == AuthMode.Enabled
                ? await profiles.GetOrCreateFromPrincipalAsync(principal, cancellationToken)
                : null;

            return ReportNoteCallers.Of(mode, profile);
        }
    }
}
