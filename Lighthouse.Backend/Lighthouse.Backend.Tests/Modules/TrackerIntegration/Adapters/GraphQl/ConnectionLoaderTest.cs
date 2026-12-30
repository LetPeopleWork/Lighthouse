using GreenDonut;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.GraphQl
{
    [TestFixture]
    public class ConnectionLoaderTest
    {
        [Test]
        public async Task The_fields_of_a_listed_connection_are_answered_from_the_list_that_was_read()
        {
            var stored = new Mock<IConnectionReader>();
            stored.Setup(reader => reader.All()).Returns([new WorkTrackingSystemConnection { Id = 4, Name = "Northwind Jira" }]);
            var signIns = new Mock<IOAuthCredentialReader>();
            signIns.Setup(reader => reader.AllByConnection()).Returns(new Dictionary<int, OAuthCredential>());
            await using var services = new ServiceCollection()
                .AddSingleton(new ConnectionList(stored.Object, signIns.Object, Mock.Of<ICryptoService>()))
                .BuildServiceProvider();
            var loader = new ConnectionLoader(services.GetRequiredService<IServiceScopeFactory>(), AutoBatchScheduler.Default, new DataLoaderOptions { Cache = new PromiseCache(16) });

            await loader.LoadAll();
            var listed = await loader.LoadRequiredAsync(4);

            Assert.That(listed.Name, Is.EqualTo("Northwind Jira"));
            stored.Verify(
                reader => reader.All(),
                Times.Once(),
                "WHAT: the connections were read again for a field of the list. WHY: one request then reads the same rows and checks the same secrets twice. HOW: answer the fields from the list that was read.");
        }
    }
}
