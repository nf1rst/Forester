using System;
using Forester.Application.Helper;
using Forester.Domain.Entities;
using Forester.IntegrationTests.Fixtures;

namespace Forester.IntegrationTests.MlService;

[Trait("Category", "Docker")]
public class FastAPIClientContactTests : IClassFixture<MLServiceFixture>
{
    private readonly IFastAPIClient client;
    private readonly MLServiceFixture ml;
    public FastAPIClientContactTests(MLServiceFixture ml)
    {
        client = new FastAPIClient(ml.HttpClient);
        this.ml = ml;
    }
    private static UserInput Sample() => new()
    {
        Elevation = 2500,
        Aspect = 90,
        Slope = 15,
        Horizontal_Distance_To_Hydrology = 100,
        Vertical_Distance_To_Hydrology = 20,
        Horizontal_Distance_To_Roadways = 500,
        Hillshade_9am = 200,
        Hillshade_Noon = 220,
        Hillshade_3pm = 140,
        Horizontal_Distance_To_Fire_Points = 1000,
        Wilderness_Area = 1,
        Soil_Type = 1
    };
    [Fact]
    public async Task Health_ReturnsSuccess()
    {
        HttpResponseMessage? response = await ml.HttpClient.GetAsync("/health");
        Assert.True(response.IsSuccessStatusCode);
    }
    [Fact]
    public async Task GetModelVersion_ReturnsNonEmptyText()
    {
        var version = await client.GetModelVersion();
        Assert.False(string.IsNullOrWhiteSpace(version));
    }
    [Fact]
    public async Task PredictAsync_ReturnsBetween1And7()
    {
        var prediction = await client.PredictAsync(Sample());
        Assert.InRange(prediction, 1, 7);
    }
    [Fact]
    public async Task PredictBatchAsync_ReturnsBetween1And7()
    {
        var predictions = await client.PredictBatchAsync(new List<UserInput> { Sample(), Sample() });
        foreach (int p in predictions.predictions)
        {
            Assert.InRange(p, 1, 7);
        }

    }
    [Fact]
    public async Task PredictBatchAsync_ReturnsOnPredictionPerRow()
    {
        BatchPredictionResponse? response = await client.PredictBatchAsync(new List<UserInput> { Sample(), Sample() });
        Assert.Equal(3, response.predictions.Count);
    }
    [Fact]
    public async Task PredictAsync_WithInvalidInput_Throws()
    {
        var bad = Sample();
        bad.Wilderness_Area = 5;

        await Assert.ThrowsAsync<Exception>(() => client.PredictAsync(bad));
    }
}
