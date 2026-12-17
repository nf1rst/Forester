using System;
using Forester.Application.Interfaces;
using Forester.Domain.Entities;
using Forester.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.Extensions.DependencyInjection;

namespace Forester.IntegrationTests.Data;

public class LogServiceIntegrationTests : IClassFixture<ForesterWebFactory>
{
    private readonly ForesterWebFactory factory;
    public LogServiceIntegrationTests(ForesterWebFactory factory)
    {
        this.factory = factory;
    }
    private static UserInput SampleInput() => new()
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
    public async Task SinglePredictionLog_CanBeReadBackForSameUser()
    {
        var user = "single-" + Guid.NewGuid();
        await factory.WithScope(async sp =>
        {

            var service = sp.GetRequiredService<ILogService>();


            await service.LogUserPredictionRequest(SampleInput(), 3, user);

            var logs = await service.GetAllLogsByUserUsername(user);

            var log = Assert.Single(logs);
            Assert.Equal(2500, log.Elevation);
            Assert.Equal(3, log.Prediction);
            Assert.True(string.IsNullOrEmpty(log.Text));
        });
    }
    [Fact]
    public async Task BatchLog_StoresFileNameAndSIzeInText()
    {
        var user = "batch-" + Guid.NewGuid();
        await factory.WithScope(async sp =>
        {
            var service = sp.GetRequiredService<ILogService>();

            await service.LogUserBatchPredictionRequest("data.csv", 128, user);
            var logs = await service.GetAllLogsByUserUsername(user);

            var log = Assert.Single(logs);
            Assert.Contains("data.csv", log.Text);
            Assert.Contains("128", log.Text);
        });
    }
    [Fact]
    public async Task Logs_AreSeparatedPerUser()
    {
        var till = "till-" + Guid.NewGuid();
        var kruspe = "kruspe-" + Guid.NewGuid();

        await factory.WithScope(async sp =>
        {
            var service = sp.GetRequiredService<ILogService>();

            await service.LogUserBatchPredictionRequest("a.csv", 1, till);
            await service.LogUserBatchPredictionRequest("b.csv", 2, kruspe);

            Assert.Single(await service.GetAllLogsByUserUsername(till));
            Assert.Single(await service.GetAllLogsByUserUsername(kruspe));
        });
    }
}
