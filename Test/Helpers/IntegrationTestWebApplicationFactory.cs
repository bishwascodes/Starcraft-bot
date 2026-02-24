using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared;
using Web.Data;

namespace Test;

// Integration tests
public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private SqliteConnection? _connection;
    public MyStarcraftBot? TestBot { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the existing DbContext registration
            var dbDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<StarcraftDbContext>));
            if (dbDescriptor != null)
            {
                services.Remove(dbDescriptor);
            }

            // Create and keep open a SQLite in-memory connection
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            // Add DbContext with the persistent in-memory connection
            services.AddDbContext<StarcraftDbContext>(options =>
            {
                options.UseSqlite(_connection);
            });

            // Remove the existing bot registration
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(MyStarcraftBot));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Add a test bot instance
            TestBot = new MyStarcraftBot();
            services.AddSingleton(TestBot);
        });

        builder.UseEnvironment("Testing");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection?.Close();
            _connection?.Dispose();
        }
        base.Dispose(disposing);
    }
}
