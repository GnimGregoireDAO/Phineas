namespace Phineas.Tests.Support;

[CollectionDefinition("postgres")]
public sealed class PostgresCollection
    : ICollectionFixture<PostgresDatabaseFixture>
{
}