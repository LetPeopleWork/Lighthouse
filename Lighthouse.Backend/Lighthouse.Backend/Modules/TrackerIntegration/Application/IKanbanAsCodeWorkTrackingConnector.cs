using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>
    /// What the connector factory asks for when a connection reads a card repository, so that the application layer need not know
    /// the adapter. The boards it offers are the workflow files of the repository.
    /// </summary>
    public interface IKanbanAsCodeWorkTrackingConnector : IWorkTrackingConnector, IBoardInformationProvider
    {
    }
}
