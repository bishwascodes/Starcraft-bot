using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shared;

namespace Test;

// Integration tests
public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public MyStarcraftBot? TestBot { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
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
    }
}
