using Lighthouse.Backend.Data;
using Lighthouse.Backend.Platform.Logging;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Platform.Logging
{
    public class LogLevelStoreTest
    {
        [Test]
        public void Save_TheDatabaseRefusesTheLevel_LeavesNothingForALaterSaveToTripOver()
        {
            using var harness = new ServicePortHarness();
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Database.ExecuteSqlRaw("CREATE TRIGGER NoNewSetting BEFORE INSERT ON AppSettings BEGIN SELECT RAISE(ABORT, 'read only'); END");
            var store = new LogLevelStore(context);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => store.Save("Error"), Throws.InstanceOf<DbUpdateException>());
                Assert.That(() => context.SaveChanges(), Throws.Nothing);
            }
        }
    }
}
