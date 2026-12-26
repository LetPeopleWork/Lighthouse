using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.API
{
    // Who writes a note is looked up only when a note asks, so reading and changing reports need no sign-in services.
    public sealed class ReportCallerRights(RequestCaller request, IServiceProvider services, IReportOwnerLookup owners, IRbacAdministrationService rbacAdministrationService) : IReportCallerRights
    {
        private readonly Lock gate = new();

        private Task<ReportNoteCaller>? noteCaller;

        private Task<IReadOnlyCollection<ReportOwner>>? readableOwners;

        // Several fields of one request ask at the same moment, and the profile is read only once for all of them.
        public Task<ReportNoteCaller> NoteCaller(CancellationToken cancellationToken)
        {
            lock (gate)
            {
                return noteCaller ??= Resolve(cancellationToken);
            }
        }

        // The list and the choices of the page ask at the same moment, and the units are looked up only once for both.
        public Task<IReadOnlyCollection<ReportOwner>> ReadableOwners(CancellationToken cancellationToken)
        {
            lock (gate)
            {
                return readableOwners ??= new ReadableReportOwners(owners, new ReportOwnerReadAccess(rbacAdministrationService, request.Principal)).All(cancellationToken);
            }
        }

        public IReportOwnerWriteAccess OwnerWriteAccess() => new ReportOwnerWriteAccess(rbacAdministrationService, request.Principal);

        private async Task<ReportNoteCaller> Resolve(CancellationToken cancellationToken)
        {
            var principal = request.Principal;
            var mode = services.GetRequiredService<IAuthModeResolver>().Resolve().Mode;
            var profile = mode == AuthMode.Enabled
                ? await services.GetRequiredService<ICurrentUserProfileService>().GetOrCreateFromPrincipalAsync(principal, cancellationToken)
                : null;

            return ReportNoteCallers.Of(mode, profile);
        }
    }
}
