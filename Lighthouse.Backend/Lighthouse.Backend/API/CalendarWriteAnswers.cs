using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    internal static class CalendarWriteAnswers
    {
        public static IActionResult Answering<TEntry>(this ControllerBase controller, CalendarWriteOutcome<TEntry> outcome, Func<TEntry, IActionResult> written)
            => outcome switch
            {
                CalendarWriteOutcome<TEntry>.Written saved => written(saved.Entry),
                CalendarWriteOutcome<TEntry>.NotAccepted refused => controller.BadRequest(refused.Sentence),
                CalendarWriteOutcome<TEntry>.NotFound missing => controller.NotFound(missing.Sentence),
                CalendarWriteOutcome<TEntry>.NotPremium => controller.StatusCode(StatusCodes.Status403Forbidden, ILicenseService.PremiumRequired),
                _ => throw new InvalidOperationException($"No answer is written for {outcome.GetType().Name}."),
            };
    }
}
