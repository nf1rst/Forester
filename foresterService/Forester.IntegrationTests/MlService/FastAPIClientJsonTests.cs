using System;
using System.Net;
using System.Text;
using Forester.Application.Helper;
using Forester.Domain.Entities;

namespace Forester.IntegrationTests.MlService;

public class FastAPIClientJsonTests
{
    private class FakeHandler(string json, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
    private static FastAPIClient ClientReturning(string json, HttpStatusCode status = HttpStatusCode.OK)
        => new(new HttpClient(new FakeHandler(json, status)) { BaseAddress = new Uri("http://fake") });
    [Fact]
    public async Task PredictAsync_ParsesPredictionField()
    {
        var client = ClientReturning("{\"prediction\": 4}");
        var result = await client.PredictAsync(new UserInput());

        Assert.Equal(4, result);
    }
    [Fact]
    public async Task PredictBatchAsync_ParsesPredictionsList()
    {
        var client = ClientReturning("{\"predictions\": [1, 2, 3]}");

        var result = await client.PredictBatchAsync(new List<UserInput> { new(), new(), new() });

        Assert.Equal(new[] { 1, 2, 3 }, result.predictions);
    }
    [Fact]
    public async Task PredictAsync_WhenServerReturns500_Throws()
    {
        var client = ClientReturning("{}", HttpStatusCode.InternalServerError);

        await Assert.ThrowsAnyAsync<Exception>(() => client.PredictAsync(new UserInput()));
    }
}
