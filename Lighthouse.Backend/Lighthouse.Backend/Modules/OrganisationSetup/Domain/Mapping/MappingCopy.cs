namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    /// <param name="Result">The target mapping once the source lists are copied; every copied level is written by an admin.</param>
    /// <param name="Removed">The types the copy takes off a level of the target.</param>
    /// <param name="IsAlreadyTheSame">True when the target already lists what the source lists on every copied level.</param>
    public sealed record MappingCopy(ConnectionMapping Result, IReadOnlyList<RemovedType> Removed, bool IsAlreadyTheSame);
}
