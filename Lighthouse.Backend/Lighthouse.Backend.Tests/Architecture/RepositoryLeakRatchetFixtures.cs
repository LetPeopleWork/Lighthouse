using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Architecture.RatchetFixtures
{
    internal sealed class ConstructorDependent(IRepository<Team> teams)
    {
        public IRepository<Team> Teams { get; } = teams;
    }

    internal sealed class GenericArgumentDependent
    {
        public object Resolve(IServiceProvider services) => services.GetRequiredService<IRepository<Team>>();
    }

    internal sealed class ConcreteRepositoryDependent(TeamRepository teams)
    {
        public TeamRepository Teams { get; } = teams;
    }

    internal sealed class LambdaDependent
    {
        public Func<IServiceProvider, object> Factory { get; } = services => services.GetRequiredService<IRepository<Team>>();
    }

    internal sealed class AsyncDependent
    {
        public async Task<object> ResolveAsync(IServiceProvider services)
        {
            await Task.Yield();
            return services.GetRequiredService<IRepository<Team>>();
        }
    }

    internal sealed class ReadContractDependent(IFeatureListReader reader)
    {
        public IFeatureListReader Reader { get; } = reader;
    }

    internal sealed class OuterWithAnInnerType
    {
        public sealed class Inner
        {
            public int Answer => 42;
        }
    }

    internal sealed class UnrelatedType
    {
        public int Answer => 42;
    }
}
