using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>A unit's name and how many days back its finished work counts, read as a few columns and nothing more.</summary>
    public sealed record UnitNameAndCutoff(UnitId Unit, string Name, int DoneItemsCutoffDays);
}
