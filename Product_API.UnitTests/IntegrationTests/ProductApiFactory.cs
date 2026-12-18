using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Product_API.Data;

namespace Product_API.UnitTests.IntegrationTests;

public class ProductApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // builder.ConfigureAppConfiguration((context, config) =>
        // {
        //     config.AddInMemoryCollection(new Dictionary<string, string?>
        //     {
        //         ["JWT_KEY"] = "ThisIsATestSecretKeyThatIsLongEnoughForHmacSha256!",
        //         ["JWT_ISSUER"] = "ProductApiTests",
        //         ["JWT_AUDIENCE"] = "ProductApiTestClients"
        //     });
        // });

        builder.UseSetting("JWT_KEY", "ThisIsATestSecretKeyThatIsLongEnoughForHmacSha256!");
        builder.UseSetting("JWT_ISSUER", "ProductApiTests");
        builder.UseSetting("JWT_AUDIENCE", "ProductApiTestClients");

        builder.ConfigureServices(services =>
        {
            // Remove the existing SQL Server DbContext registration
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();


            // Register an in-memory database for testing
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseInMemoryDatabase("ProductApiTestDb");
            });
        });
    }
}