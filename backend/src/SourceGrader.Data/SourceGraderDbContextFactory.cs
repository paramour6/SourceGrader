using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SourceGrader.Data;

// Used by `dotnet ef` at design time so migrations don't need the API's configuration or a live database.
public class SourceGraderDbContextFactory : IDesignTimeDbContextFactory<SourceGraderDbContext>
{
    public SourceGraderDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Port=5432;Database=sourcegrader;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<SourceGraderDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new SourceGraderDbContext(options);
    }
}
