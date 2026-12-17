using System;
using Bunit;
using Bunit.TestDoubles;
using Forester.API.Components.Pages;
using Forester.Application.Helper;
using Forester.Application.Interfaces;
using Forester.Domain.Entities;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SQLitePCL;

namespace Forester.TESTS.APILayer;

public class SinglePredictionTest : BunitContext
{
    private readonly ILogService logService = Substitute.For<ILogService>();
    private readonly IFastAPIClient fastAPIClient = Substitute.For<IFastAPIClient>();
    private readonly BunitAuthorizationContext authContext;

    public SinglePredictionTest()
    {
        Services.AddSingleton(logService);
        Services.AddSingleton(fastAPIClient);

        authContext = this.AddAuthorization();
        authContext.SetAuthorized("testuser@example.com");
    }
    private static void FillInputs(
        IRenderedComponent<SinglePrediction> cut,
        int hillshade9am = 200,
        int hillshadeNoon = 220,
        int hillshade3pm = 140,
        int slope = 15,
        int wilderness = 1,
        int soil = 1)
    {
        var inputsByLabel = new Dictionary<string, string>
        {
            ["Elevation"] = "2500",
            ["Aspect"] = "90",
            ["Slope"] = slope.ToString(),
            ["Vertical distance to hydrology"] = "20",
            ["Horizontal distance to hydrology"] = "100",
            ["Horizontal distance to roadways"] = "500",
            ["Hillshade at 9 am"] = hillshade9am.ToString(),
            ["Hillshade at 12 am"] = hillshadeNoon.ToString(),
            ["Hillshade at 3 pm"] = hillshade3pm.ToString(),
            ["Horizontal distance to fire points"] = "1000",
            ["Wilderness area (1-4)"] = wilderness.ToString(),
            ["Soil type (1-40)"] = soil.ToString(),
        };

        foreach (var entry in inputsByLabel)
        {
            cut.InvokeAsync(() =>
            {
                var row = cut.FindAll(".input-container .input-row")
                    .First(r =>
                        r.QuerySelector("label")?.TextContent.Trim() == entry.Key);

                var input = row.QuerySelector("input[type=number]");

                input!.Change(entry.Value);
            });
        }

    }
    private static async Task Submit(IRenderedComponent<SinglePrediction> cut)
    {
        await cut.Find("button.submit").ClickAsync();
    }
    [Fact]
    public void InitialRender_ShowTitle12InputAndNoError()
    {
        var cut = Render<SinglePrediction>();

        Assert.Contains("Single Prediction", cut.Markup);
        Assert.Equal(12, cut.FindAll("input[type=number]").Count);
        Assert.Equal("", cut.Find("p.error-text").TextContent);
    }
    [Fact]
    public void NotAuthorizedUser_DoesNotSeeContent()
    {
        authContext.SetNotAuthorized();

        var cut = Render<SinglePrediction>();

        Assert.DoesNotContain("Single Prediction", cut.Markup);
    }

    [Theory]
    [InlineData(300, 100, 100)]
    [InlineData(100, -1, 100)]
    [InlineData(100, 100, 256)]
    public async Task Submit_HillshadeOutOfRange_ShowsValidationError(int h9, int hNoon, int h3)
    {
        var cut = Render<SinglePrediction>();
        FillInputs(cut, hillshade9am: h9, hillshadeNoon: hNoon, hillshade3pm: h3);

        await Submit(cut);

        Assert.Contains("Hillshade values must be between 0 and 255", cut.Find("p.error-text").TextContent);
        await fastAPIClient.DidNotReceive().PredictAsync(Arg.Any<UserInput>());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(361)]
    public async Task Submit_SlopeOutOfRange_ShowsValidationError(int slope)
    {
        var cut = Render<SinglePrediction>();
        FillInputs(cut, slope: slope);

        await Submit(cut);

        Assert.Contains("Slope values must be between 0 and 360", cut.Find("p.error-text").TextContent);
        await fastAPIClient.DidNotReceive().PredictAsync(Arg.Any<UserInput>());
    }
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task Submit_WildernessOutOfRange_ShowsValidationError(int wilderness)
    {
        var cut = Render<SinglePrediction>();
        FillInputs(cut, wilderness: wilderness);

        await Submit(cut);

        Assert.Contains("Wilderness area value must be between 1 and 4", cut.Find("p.error-text").TextContent);
        await fastAPIClient.DidNotReceive().PredictAsync(Arg.Any<UserInput>());
    }
    [Theory]
    [InlineData(0)]
    [InlineData(41)]
    public async Task Submit_SoilOutOfRange_ShowsValidationError(int soil)
    {
        var cut = Render<SinglePrediction>();
        FillInputs(cut, soil: soil);

        await Submit(cut);

        Assert.Contains("Soil type value must be between 1 and 40", cut.Find("p.error-text").TextContent);
        await fastAPIClient.DidNotReceive().PredictAsync(Arg.Any<UserInput>());
    }
    [Fact]
    public async Task Submit_InvalidInput_PrefixesMessageAndDoesNotLog()
    {
        var cut = Render<SinglePrediction>();
        FillInputs(cut, soil: 99);

        await Submit(cut);

        Assert.StartsWith("Input values are invalid, please try again:", cut.Find("p.error-text").TextContent);
        await logService.DidNotReceive()
            .LogUserPredictionRequest(Arg.Any<UserInput>(), Arg.Any<int>(), Arg.Any<string?>());
    }
    [Fact]
    public async Task Submit_WhenApiThrows_ShowsModelCannotBeContacted()
    {
        fastAPIClient.PredictAsync(Arg.Any<UserInput>()).ThrowsAsync(new HttpRequestException("boom"));
        var cut = Render<SinglePrediction>();

        FillInputs(cut);

        await Submit(cut);

        var error = cut.Find("p.error-text").TextContent;
        Assert.Contains("Model cannot be contacted", error);
        Assert.Contains("boom", error);
        await logService.DidNotReceive()
            .LogUserPredictionRequest(Arg.Any<UserInput>(), Arg.Any<int>(), Arg.Any<string?>());
    }
    [Fact]
    public async Task Submit_ValidInput_ShowsPredictionAndModelVersion()
    {
        fastAPIClient.PredictAsync(Arg.Any<UserInput>()).Returns(3);
        fastAPIClient.GetModelVersion().Returns("v1.0.0");
        var cut = Render<SinglePrediction>();
        FillInputs(cut);

        await Submit(cut);

        var answer = cut.Find("p.model-answer").TextContent;
        Assert.Contains("3", answer);
        Assert.Contains("v1.0.0", answer);
        Assert.Equal("", cut.Find("p.error-text").TextContent);
    }
    [Fact]
    public async Task Submit_ValidInput_SendsEnteredValuesToApi()
    {
        fastAPIClient.PredictAsync(Arg.Any<UserInput>()).Returns(3);
        fastAPIClient.GetModelVersion().Returns("v1.0.0");
        var cut = Render<SinglePrediction>();
        FillInputs(cut);

        await Submit(cut);

        await fastAPIClient.Received(1).PredictAsync(Arg.Is<UserInput>(i =>
            i.Elevation == 2500 &&
            i.Slope == 15 &&
            i.Wilderness_Area == 1 &&
            i.Soil_Type == 1));
    }
    [Fact]
    public async Task Submit_ValidInput_LogsRequestWithResultAndUser()
    {
        fastAPIClient.PredictAsync(Arg.Any<UserInput>()).Returns(3);
        fastAPIClient.GetModelVersion().Returns("v1.0.0");
        var cut = Render<SinglePrediction>();
        FillInputs(cut);

        await Submit(cut);

        await logService.Received(1)
            .LogUserPredictionRequest(Arg.Any<UserInput>(), 3, "testuser@example.com");
    }
    [Fact]
    public async Task Submit_AfterFailure_ClearsOldErrorOnNextValidSubmit()
    {
        fastAPIClient.PredictAsync(Arg.Any<UserInput>()).Returns(2);
        fastAPIClient.GetModelVersion().Returns("v1.0.0");
        var cut = Render<SinglePrediction>();

        FillInputs(cut, soil: 99);
        await Submit(cut);
        Assert.NotEqual("", cut.Find("p.error-text").TextContent);

        FillInputs(cut, soil: 5);
        await Submit(cut);
        Assert.Equal("", cut.Find("p.error-text").TextContent);
    }
}
