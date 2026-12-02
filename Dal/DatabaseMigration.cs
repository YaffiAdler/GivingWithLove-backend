using Dal.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dal
{
    public static class DatabaseMigration
    {
        // Creates the database on a new server and applies pending migrations. Meant for the first start of a deployment;
        // it is switched on by configuration, so a normal start never changes the schema.
        public static async Task ApplyMigrationsAsync(this IServiceProvider services, CancellationToken ct = default)
        {
            using IServiceScope scope = services.CreateScope();
            DbManager db = scope.ServiceProvider.GetRequiredService<DbManager>();
            await db.Database.MigrateAsync(ct);
        }
    }
}
