using System;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.DependencyInjection;

namespace Forester.IntegrationTests.Fixtures;

public class MLServiceFixture
{
    public HttpClient HttpClient { get; }

    public MLServiceFixture()
    {
        var url = Environment.GetEnvironmentVariable("ML_URL") ?? "http://localhost:8000";
        var key = Environment.GetEnvironmentVariable("ML_SERVICE_API_KEY") ?? "local-dev-key";

        HttpClient = new HttpClient { BaseAddress = new Uri(url) };
        HttpClient.DefaultRequestHeaders.Add("X-API-Key", key);
    }
}
