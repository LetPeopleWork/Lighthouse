using Lighthouse.Backend.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    internal static class PostgresInAWebHost
    {
        /// <summary>
        /// Gives a web host whose set-up registered SQLite a Postgres database instead. The interceptors of the SQLite
        /// registration go with it, so the caller names the one its scenarios need when they store units and items.
        /// </summary>
        public static void StoreInPostgres(this IServiceCollection services, string connectionString, IInterceptor interceptor)
        {
            services.RemoveAll<DbContextOptions<LighthouseAppContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<LighthouseAppContext>>();
            services.AddDbContext<LighthouseAppContext>(options => options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres");
            }).AddInterceptors(interceptor));
        }
    }
}
