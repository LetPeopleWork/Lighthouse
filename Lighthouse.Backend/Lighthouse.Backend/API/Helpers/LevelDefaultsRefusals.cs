using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>How the level-defaults route answers an edit it cannot store.</summary>
    public static class LevelDefaultsRefusals
    {
        public const string NotOfferedCode = "level-default-not-offered";

        public const string NotSupportedCode = "connection-default-not-supported";

        public const string FieldUnknownCode = "connection-default-field-unknown";

        public const string ParentSourcesRefusedCode = "connection-parent-sources-refused";

        /// <summary>One answer for every refusal; its code is the first refusal's, and its detail says every one of them.</summary>
        public static ObjectResult LevelDefaultsRefused(this ControllerBase controller, LevelDefaultsWriteOutcome.Refused refused)
        {
            ArgumentNullException.ThrowIfNull(refused);
            return controller.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                CodeOf(refused.Refusals[0]),
                "The level cannot hold these defaults.",
                refused.Message);
        }

        private static string CodeOf(LevelDefaultRefusal refusal) => refusal switch
        {
            LevelDefaultRefusal.NotOfferedOnLevel => NotOfferedCode,
            LevelDefaultRefusal.NotSupportedByTracker => NotSupportedCode,
            LevelDefaultRefusal.NamesNoFieldOfConnection => FieldUnknownCode,
            LevelDefaultRefusal.ParentSourcesCannotBeKept => ParentSourcesRefusedCode,
            _ => throw new InvalidOperationException($"The level-defaults refusal {refusal} has no code; give each refusal kind one."),
        };
    }
}
