namespace SourceGrader.Tests.Fixtures;

/// <summary>
/// Database tests share one database and run sequentially.
/// </summary>
[CollectionDefinition(Name)]
public class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    /// <summary>
    /// The name of the shared database collection.
    /// </summary>
    public const string Name = "Database";
}
