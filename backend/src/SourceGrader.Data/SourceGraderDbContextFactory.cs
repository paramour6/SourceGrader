using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SourceGrader.Data;

// Used by `dotnet ef` at design time so migrations don't need the API's configuration or a live database.
public class SourceGraderDbContextFactory : IDesignTimeDbContextFactory<SourceGraderDbContext>
{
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
