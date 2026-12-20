using System.Net;

namespace Lighthouse.Backend.Tests.Contracts.Connections
{
    /// <summary>With sign-in off every caller is treated as a System Admin, so a connection reads in full with its secrets blanked.</summary>
    public class ConnectionReadSignInOffWireContractTest : ConnectionReadWireContract
    {
        [Test]
        public async Task S2_AuthOff_GetSingleConnection_AnswersAsForASystemAdmin()
        {
            var response = await Client.GetAsync(SeededConnectionPath);
            var unknownConnection = await Client.GetAsync(ConnectionPath(ConnectionIdNobodyHolds));

            await AssertFullConnectionWithSecretsBlanked(response);
            Assert.That(unknownConnection.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }
    }
}
