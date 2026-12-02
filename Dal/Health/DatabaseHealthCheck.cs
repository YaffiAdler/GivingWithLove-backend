using Dal.Models;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Dal.Health;

// Reports healthy when the database accepts a connection; used by the container health check.
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly DbManager db;

    public DatabaseHealthCheck(DbManager db)
    {
        this.db = db;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        bool canConnect = await db.Database.CanConnectAsync(cancellationToken);
        return canConnect
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The database does not accept connections.");
    }
}
