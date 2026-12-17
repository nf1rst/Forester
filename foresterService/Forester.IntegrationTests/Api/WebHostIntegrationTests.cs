using System;
using System.Net;
using Forester.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Forester.IntegrationTests.Api;

public class WebHostIntegrationTests : IClassFixture<ForesterWebFactory>
{
    private readonly HttpClient client;
    public WebHostIntegrationTests(ForesterWebFactory factory)
    {
        client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }
    [Theory]
    [InlineData("/login")]
    [InlineData("/register")]
    public async Task PublicPages_ReturnOk(string url)
    {
        var response = await client.GetAsync(url);
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
    }
    [Fact]
    public async Task LoginPage_ContainsLoginForm()
    {
        var html = await client.GetStringAsync("/login");
        Assert.Contains("Login", html);
        Assert.Contains("type=\"password\"", html);
    }
    [Theory]
    [InlineData("/batchPrediction")]
    [InlineData("/singlePrediction")]
    [InlineData("/profileOverview")]
    [InlineData("/instructions")]
    [InlineData("/")]
    public async Task ProtectedPages_WithoutLogin_AreNotShown(string url)
    {
        var response = await client.GetAsync(url);

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }
}
