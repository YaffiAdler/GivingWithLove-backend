using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Dal.Models;

// Used only by the EF tools (migrations add / script / update). It lets them build the model without the
// web host, so no application secrets are needed to create a migration. For "database update" set the
// GWL_CONNECTION environment variable to the target connection string.
public sealed class DbManagerDesignTimeFactory : IDesignTimeDbContextFactory<DbManager>
{
    private const string ConnectionVariable = "GWL_CONNECTION";
    private const string OfflineConnection = "Server=.;Database=GivingWithLove;Trusted_Connection=True;TrustServerCertificate=True";

    public DbManager CreateDbContext(string[] args)
    {
        string connection = Environment.GetEnvironmentVariable(ConnectionVariable) ?? OfflineConnection;
        DbContextOptions<DbManager> options = new DbContextOptionsBuilder<DbManager>()
            .UseSqlServer(connection)
            .Options;
        return new DbManager(options);
    }
}
