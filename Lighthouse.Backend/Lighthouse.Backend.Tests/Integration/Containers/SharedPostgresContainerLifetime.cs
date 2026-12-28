namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>Stops the shared Postgres server after the last test of this namespace, if a test started it.</summary>
    // Without the attribute NUnit runs a set-up fixture, and every class below it, apart from all other tests.
    [SetUpFixture]
    [Parallelizable(ParallelScope.Self | ParallelScope.Fixtures)]
    public class SharedPostgresContainerLifetime
    {
        [OneTimeTearDown]
        public Task StopTheServer() => SharedPostgresContainer.StopIfStartedAsync();
    }
}
