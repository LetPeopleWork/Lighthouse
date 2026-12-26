using Lighthouse.Backend.Models.Auth;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    public static class ReportNoteCallers
    {
        public static ReportNoteCaller Of(AuthMode mode, UserProfile? profile) => (mode, profile) switch
        {
            (AuthMode.Disabled, _) => new ReportNoteCaller.Anonymous(),
            (AuthMode.Enabled, UserProfile signedIn) => new ReportNoteCaller.Signed(signedIn.Id, signedIn.DisplayName),
            _ => new ReportNoteCaller.Unresolved(),
        };
    }
}
