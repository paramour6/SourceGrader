using SourceGrader.Data;

namespace SourceGrader.Tests.Fixtures;

/// <summary>
/// Gives each test a clean database and a context to seed and act with.
/// Use <see cref="NewContext"/> to read back what was actually persisted.
/// </summary>
[Collection(DatabaseCollection.Name)]
public abstract class RepositoryTestBase(DatabaseFixture fixture) : IAsyncLifetime
{
    protected SourceGraderDbContext Context { get; private set; } = null!;

    protected SourceGraderDbContext NewContext() => fixture.CreateContext();

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        Context = fixture.CreateContext();
    }

    public async Task DisposeAsync() => await Context.DisposeAsync();
}
