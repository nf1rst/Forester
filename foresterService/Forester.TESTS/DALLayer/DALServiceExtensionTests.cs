using System;
using Forester.Application.Extensions;
using Forester.Application.Helper;
using Forester.Application.Interfaces;
using Forester.DAL.Data;
using Forester.DAL.Extensions;
using Forester.DAL.Repos;
using Forester.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forester.TESTS.DALLayer;

public class DALServiceExtensionTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();

        services.AddDbContext<ForesterDBContext>(o => o.UseSqlite("DataSouce=:memory:"));

        services.AddHttpClient();

        services.SetDALServices("DataSouce=:memory:");
        services.SetApplicationServices();

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });
    }
    [Fact]
    public void Container_BuildsWithoutErrors()
    {
        using var provider = BuildProvider();
    }
    [Fact]
    public void Interfaces_ResolveToConcreteTypes()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        Assert.IsType<UnitOfWork>(sp.GetRequiredService<IUnitOfWork>());
        Assert.IsType<LogRepository>(sp.GetRequiredService<ILogRepository>());
        Assert.NotNull(sp.GetRequiredService<ILogService>());
        Assert.NotNull(sp.GetRequiredService<IFastAPIClient>());
    }
    [Fact]
    public void ScopedServices_AreSharedInsideOneScope_ButNotAcrossScopes()
    {
        using var provider = BuildProvider();
        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();

        var a1 = scope1.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var a2 = scope1.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var b = scope2.ServiceProvider.GetRequiredService<IUnitOfWork>();

        Assert.Same(a1, a2);
        Assert.NotSame(a1, b);
    }

}
