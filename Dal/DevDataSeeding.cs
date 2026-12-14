using Dal.Seeding;
using Microsoft.Extensions.DependencyInjection;

namespace Dal
{
    public static class DevDataSeeding
    {
        // Fills an empty development database with fake data. Returns false when the seed was refused.
        public static async Task<bool> SeedDevDataAsync(this IServiceProvider services, CancellationToken ct = default)
        {
            using IServiceScope scope = services.CreateScope();
            DevDataSeeder seeder = scope.ServiceProvider.GetRequiredService<DevDataSeeder>();
            return await seeder.SeedAsync(ct);
        }
    }
}
