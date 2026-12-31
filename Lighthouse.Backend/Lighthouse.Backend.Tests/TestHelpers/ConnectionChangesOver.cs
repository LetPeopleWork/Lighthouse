using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>Creating and editing connections over the doubles a test holds, with the real rules for the address and the predefined fields.</summary>
    internal static class ConnectionChangesOver
    {
        public static ConnectionChanges TheseSaves(IConnectionSaveService saves, IWorkTrackingConnectorFactory connectors, ILicenseService licence)
            => new(saves, Mock.Of<IConnectionStore>(), new PredefinedAdditionalFields(connectors), new ConnectionAddress(), new ConnectionLicence(licence), Mock.Of<IOfferedTrackers>());

        public static ConnectionChanges ThisStore(IConnectionStore store, IWorkTrackingConnectorFactory connectors, ILicenseService licence, IOfferedTrackers? offeredTrackers = null)
            => new(Mock.Of<IConnectionSaveService>(), store, new PredefinedAdditionalFields(connectors), new ConnectionAddress(), new ConnectionLicence(licence), offeredTrackers ?? Mock.Of<IOfferedTrackers>());
    }
}
