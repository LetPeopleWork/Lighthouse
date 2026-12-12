using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public sealed record PlannedLevel(LevelId Id, int Ordinal, TermPair UnitName, TermPair ItemName);
}
