using Microsoft.EntityFrameworkCore;
using Npgsql;
using SourceGrader.Data;

namespace SourceGrader.Tests.Fixtures;

/// <summary>
/// Creates a throwaway PostgreSQL database (from the connection string in backend/.env or the environment),
/// applies the real migrations once, and drops it when the test run finishes. The dev database is never touched.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly string _connectionString;

    /// <summary>
    /// The connection string of the throwaway test database.
    /// </summary>
    public string ConnectionString => _connectionString;

    /// <summary>
    /// Builds the connection string for a uniquely named test database.
    /// </summary>
    public DatabaseFixture()
    {
        DotNetEnv.Env.TraversePath().NoClobber().Load();

        var configured = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? throw new InvalidOperationException("ConnectionStrings__Default is not set (backend/.env or environment).");

        _connectionString = new NpgsqlConnectionStringBuilder(configured)
        {
            Database = $"sourcegrader_tests_{Guid.NewGuid():N}",
            Pooling = false,
        }.ConnectionString;
    }

    /// <summary>
    /// Creates a new context connected to the test database.
    /// </summary>
    public SourceGraderDbContext CreateContext()
        => new(new DbContextOptionsBuilder<SourceGraderDbContext>().UseNpgsql(_connectionString).Options);

    /// <summary>
    /// Creates the test database and applies the migrations.
    /// </summary>
    public async Task InitializeAsync()
    {
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    /// <summary>
    /// Drops the test database.
    /// </summary>
    public async Task DisposeAsync()
    {
        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
    }

    /// <summary>
    /// Empties every table so each test starts from a clean database.
    /// </summary>
    public async Task ResetAsync()
    {
        await using var context = CreateContext();
        var tables = context.Model.GetEntityTypes()
            .Select(e => $"\"{e.GetTableName()}\"")
            .Distinct();

#pragma warning disable EF1002 // table names come from the model, not user input
        await context.Database.ExecuteSqlRawAsync($"TRUNCATE TABLE {string.Join(", ", tables)} RESTART IDENTITY CASCADE");
#pragma warning restore EF1002
    }
}
