using Microsoft.Data.SqlClient;
using Xunit;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class SqlServerIntegrationFixture : IAsyncLifetime
{
    public string? ConnectionString { get; private set; }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(ConnectionString);

    public Task InitializeAsync()
    {
        ConnectionString = Environment.GetEnvironmentVariable("ATITHI_SQLSERVER_TEST_CONNECTION");
        return Task.CompletedTask;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public async Task<SqlConnection> OpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
        {
            throw new InvalidOperationException("Set ATITHI_SQLSERVER_TEST_CONNECTION to enable SQL Server integration tests.");
        }

        var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
