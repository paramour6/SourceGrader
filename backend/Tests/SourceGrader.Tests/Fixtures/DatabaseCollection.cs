namespace SourceGrader.Tests.Fixtures;

/// <summary>
/// Database tests share one database and run sequentially.
/// </summary>
[CollectionDefinition(Name)]
public class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "Database";
}
