using CampusEvents.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Tests;

internal static class SqlServerTestDatabase
{
    private const string ConnectionEnvironmentVariable = "CEMS_TEST_CONNECTION";
    private const string RequiredDatabaseName = "CampusEvents_Tests";
    private static readonly SemaphoreSlim MigrationLock = new(1, 1);

    public static string GetConnectionString()
    {
        var connectionString =
            Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Set {ConnectionEnvironmentVariable} to an isolated SQL Server test database.");
        }

        var sqlConnectionString = new SqlConnectionStringBuilder(connectionString);
        if (!string.Equals(
                sqlConnectionString.InitialCatalog,
                RequiredDatabaseName,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"{ConnectionEnvironmentVariable} must target '{RequiredDatabaseName}'.");
        }

        return sqlConnectionString.ConnectionString;
    }

    public static ApplicationDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    public static async Task MigrateAsync(ApplicationDbContext context)
    {
        await MigrationLock.WaitAsync();
        try
        {
            await context.Database.MigrateAsync();
        }
        finally
        {
            MigrationLock.Release();
        }
    }
}
