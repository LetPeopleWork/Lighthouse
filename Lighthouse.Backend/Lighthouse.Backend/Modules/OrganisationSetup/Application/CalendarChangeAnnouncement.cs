using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    internal static class CalendarChangeAnnouncement
    {
        // Forecasts and charts read the calendar again, so the change is stored before they hear of it.
        public static async Task AnnounceCalendarChange(this IDomainEventDispatcher dispatcher, Func<Task> storeTheChange)
        {
            await storeTheChange();
            await dispatcher.PublishAsync(new BlackoutConfigurationChanged());
        }
    }
}
