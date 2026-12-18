using System;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.DependencyInjection;

namespace Forester.IntegrationTests.Fixtures;

public class MLServiceFixture : IAsyncLifetime
{
    private readonly IContainer container = new ContainerBuilder(Environment.GetEnvironmentVariable("ML_IMAGE") ?? "fastapi-container:latest")
        .WithPortBinding(2026, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(8080)))
        .Build();

    public HttpClient HttpClient { get; set; } = default!;

    public async Task DisposeAsync()
    {
        await container.DisposeAsync();
    }

    public async Task InitializeAsync()
    {
        var externalUrl = Environment.GetEnvironmentVariable("ML_URL");
        if (!string.IsNullOrEmpty(externalUrl))
        {
            HttpClient = new HttpClient { BaseAddress = new Uri(externalUrl) };
        }
        await container.StartAsync();
        HttpClient = new HttpClient()
        {
            BaseAddress = new Uri($"http://localhost:{container.GetMappedPublicPort(8000)}")
        };
    }
}
