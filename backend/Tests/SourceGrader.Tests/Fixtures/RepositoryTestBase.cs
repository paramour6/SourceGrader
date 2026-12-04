using SourceGrader.Data;

namespace SourceGrader.Tests.Fixtures;

/// <summary>
/// Gives each test a clean database and a context to seed and act with.
/// Use NewContext to read back what was actually persisted.
/// </summary>
[Collection(DatabaseCollection.Name)]
public abstract class RepositoryTestBase(DatabaseFixture fixture) : IAsyncLifetime
{
    protected SourceGraderDbContext Context { get; private set; } = null!;

    /// <summary>
    /// Creates a fresh context for reading back persisted data.
    /// </summary>
    protected SourceGraderDbContext NewContext() => fixture.CreateContext();

    /// <summary>
    /// Resets the database and opens the test's context.
    /// </summary>
    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        Context = fixture.CreateContext();
    }

    /// <summary>
    /// Disposes the test's context.
    /// </summary>
    public async Task DisposeAsync() => await Context.DisposeAsync();
}
