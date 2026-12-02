namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public interface ITerminologyStore : ITerminologyRows
    {
        Task Save();
    }
}
