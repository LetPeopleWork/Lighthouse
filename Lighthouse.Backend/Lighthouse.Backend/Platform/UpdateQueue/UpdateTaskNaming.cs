using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Update;

namespace Lighthouse.Backend.Platform.UpdateQueue
{
    /// <summary>
    /// What to call a piece of work on a screen.
    ///
    /// Resolved as the list is read rather than stored alongside the status, so a rename shows up
    /// immediately and the update path stays ignorant of anything a screen needs. An entity that has gone -
    /// deleted while its own refresh was in flight - still has a type and an id, and saying those is more
    /// use to an operator than a blank row.
    /// </summary>
    public class UpdateTaskNaming : IUpdateTaskNaming
    {
        private readonly IUnitReader units;

        public UpdateTaskNaming(IUnitReader units)
        {
            this.units = units;
        }

        public string NameOf(UpdateStatus work)
        {
            return Describe(work).Name;
        }

        public (string Name, int? Level) Describe(UpdateStatus work)
        {
            Unit? unit = UpdateEntityKinds.Of(work.UpdateType) == UpdateEntityKind.Team
                ? units.FindTeam(work.Id)
                : units.FindUpperUnit(work.Id);
            var name = unit?.Name;

            return (string.IsNullOrWhiteSpace(name) ? $"{work.UpdateType} {work.Id}" : name, unit?.LevelId);
        }
    }
}
