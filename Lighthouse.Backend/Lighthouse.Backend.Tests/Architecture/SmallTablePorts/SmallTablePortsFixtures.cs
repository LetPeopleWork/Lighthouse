using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Architecture.SmallTablePorts.Controls
{
    /// <summary>
    /// Made-up callers that each depend on the generic repository of a made-up table in one of the ways the
    /// rule must see, plus one that depends on the repository of another table. They prove the rule can name a
    /// dependent and can leave a bystander alone, whichever real table it is asked about.
    /// </summary>
    internal static class SmallTablePortsFixtures
    {
        public static string Namespace => typeof(SmallTablePortsFixtures).Namespace!;

        internal sealed class ControlTableRow
        {
            public int Id { get; set; }
        }

        internal sealed class ConstructorParameterDependent
        {
            public ConstructorParameterDependent(IRepository<ControlTableRow> rows)
            {
                RowCount = rows.GetAll().Count();
            }

            public int RowCount { get; }
        }

        internal sealed class FieldDependent
        {
            internal IRepository<ControlTableRow>? Rows;
        }

        internal sealed class MethodBodyDependent
        {
            public int CountRows(IServiceProvider services) => services.GetRequiredService<IRepository<ControlTableRow>>().GetAll().Count();
        }

        internal sealed class OtherTableDependent
        {
            public int CountTeams(IServiceProvider services) => services.GetRequiredService<IRepository<Team>>().GetAll().Count();
        }
    }
}
