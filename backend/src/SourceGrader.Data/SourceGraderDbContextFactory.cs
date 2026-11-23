using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SourceGrader.Data;

// Used by `dotnet ef` at design time so migrations don't need the API's configuration or a live database.
/// <summary>
/// Creates the database context for EF Core design-time tooling.
/// </summary>
public class SourceGraderDbContextFactory : IDesignTimeDbContextFactory<SourceGraderDbContext>
{
    /// <summary>
    /// Creates a context using the connection string from the environment or .env file.
    /// </summary>
    public SourceGraderDbContext CreateDbContext(string[] args)
    {
        DotNetEnv.Env.TraversePath().NoClobber().Load();

        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? throw new InvalidOperationException("ConnectionStrings__Default is not set. Create backend/.env (see .env.example).");

        var options = new DbContextOptionsBuilder<SourceGraderDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new SourceGraderDbContext(options);
    }
}
