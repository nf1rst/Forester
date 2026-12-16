using System;
using System.ComponentModel;
using Forester.DAL.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Forester.IntegrationTests.Fixtures;

public class ForesterWebFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");
    public ForesterWebFactory()
    {
        connection.Open();
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            var toRemove = services.Where(d =>
                d.ServiceType == typeof(DbContextOptions<ForesterDBContext>) ||
                d.ServiceType == typeof(IDbContextOptionsConfiguration<ForesterDBContext>))
                .ToList();

            foreach (var d in toRemove)
            {
                services.Remove(d);
            }
            services.AddDbContext<ForesterDBContext>(o => o.UseSqlite(connection));
        });
    }
    public async Task WithScope(Func<IServiceProvider, Task> action)
    {
        using var scope = Services.CreateScope();
        await action(scope.ServiceProvider);
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) connection.Dispose();
    }
}
