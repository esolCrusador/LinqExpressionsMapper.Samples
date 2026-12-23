using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace LinqExpressionsMapper.Samples.Tests;

/// <summary>
/// One disposable PostgreSQL container for the whole Slow-tier test run.
/// Test classes in the "Postgres" collection run sequentially against it;
/// each test resets the schema and reseeds via the sample's own
/// <c>CreateSeeded</c> factory before running the demo.
/// </summary>
public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("school")
        .WithUsername("school")
        .WithPassword("school")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>Drops all tables so the next <c>CreateSeeded</c> starts clean.</summary>
    public void ResetDatabase()
    {
        using var connection = new NpgsqlConnection(ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DROP SCHEMA public CASCADE; CREATE SCHEMA public;";
        command.ExecuteNonQuery();
    }
}

[CollectionDefinition("Postgres")]
public class PostgresCollection : ICollectionFixture<PostgresFixture>
{
}
