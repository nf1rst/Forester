using System;
using Forester.Application.Interfaces;
using Bunit;
using Forester.Application.Helper;
using AutoMapper.Configuration.Annotations;
using Bunit.TestDoubles;
using NSubstitute;
using Microsoft.Extensions.DependencyInjection;
using Forester.Application.Services;
using Microsoft.AspNetCore.Components.Forms;
using Forester.API.Components.Pages;
using AngleSharp.Css.Values;
using Forester.Domain.Entities;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using NSubstitute.Core.Arguments;

namespace Forester.TESTS.APILayer;

public class BatchPredictionTest : BunitContext
{
    private readonly ILogService logService = Substitute.For<ILogService>();
    private readonly FastAPIClient fastAPIClient;
    private readonly BunitAuthorizationContext authContext;

    private const string ValidCsv = "2500,90,15,100,20,500,220,240,140,1000,1,1\n";

    public BatchPredictionTest()
    {
        JSInterop.Mode = JSRuntimeMode.Loose; // QuickGrid needs JS
        fastAPIClient = Substitute.For<FastAPIClient>(new HttpClient());

        Services.AddSingleton(logService);
        Services.AddSingleton(fastAPIClient);

        authContext = this.AddAuthorization();
        authContext.SetAuthorized("testuser@example.com");
    }

    private void SetUpApi(params int[] predictions)
    {
        fastAPIClient.PredictBatchAsync(Arg.Any<List<UserInput>>())
            .Returns(new FastAPIClient.BatchPredictionResponse { predictions = predictions.ToList() });

        fastAPIClient.GetModelVersion().Returns("version: v1.0.0");
    }
    private static void Upload(IRenderedComponent<BatchPrediction> cut, string csv, string name = "test.csv")
    {
        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText(csv, name));
    }
    private static async Task Submit(IRenderedComponent<BatchPrediction> cut)
    {
        await cut.Find("button.submit").ClickAsync();
    }
    [Fact]
    public void InitialReader_ShowsDefaultStateAndToggleText()
    {
        var cut = Render<BatchPrediction>();

        Assert.Contains("Batch Prediction", cut.Markup);
        Assert.Contains("File contains binary soil type and wilderness area", cut.Markup);
        Assert.Contains("True", cut.Find("button.binary-values-toggle").TextContent);
        Assert.Empty(cut.FindAll("div.result-display"));
    }
    [Fact]
    public void NotAuthorizedUser_DoesNotSeeContent()
    {
        authContext.SetNotAuthorized();

        var cut = Render<BatchPrediction>();

        Assert.DoesNotContain("Batch Prediction", cut.Markup);
    }
    [Fact]
    public void HandleBinaryToggle_FlipsFileContainsBinaryValues()
    {
        var cut = Render<BatchPrediction>();

        cut.Find("button.binary-values-toggle").Click();
        Assert.Contains("False", cut.Find("button.binary-values-toggle").TextContent);

        cut.Find("button.binary-values-toggle").Click();
        Assert.Contains("True", cut.Find("button.binary-values-toggle").TextContent);
    }

    [Fact]
    public async Task Submit_WhenNoFIleSelected_ShowsErrorAndCallsNothing()
    {
        var cut = Render<BatchPrediction>();

        await Submit(cut);

        Assert.Equal("No file selected, please try again", cut.Find("p.error").TextContent);
        await fastAPIClient.DidNotReceive().PredictBatchAsync(Arg.Any<List<UserInput>>());
        await logService.DidNotReceive().LogUserBatchPredictionRequest(Arg.Any<string>(), Arg.Any<long>(), Arg.Any<string>());
    }
    [Fact]
    public async Task Submit_WhenCsvInInvalid_ShowUploadFailedAndStops()
    {
        var cut = Render<BatchPrediction>();
        Upload(cut, "not,a,valid,row\n", "invalid.csv");

        await Submit(cut);

        Assert.StartsWith("Upload failed:", cut.Find("p.error").TextContent);
        Assert.Empty(cut.FindAll("div.result-display"));
        await fastAPIClient.DidNotReceive().PredictBatchAsync(Arg.Any<List<UserInput>>());
        await logService.DidNotReceive().LogUserBatchPredictionRequest(Arg.Any<string>(), Arg.Any<long>(), Arg.Any<string>());
    }
    [Fact]
    public async Task Submit_ValidCsv_CallsApiWithParsedInput()
    {
        SetUpApi(2);
        var cut = Render<BatchPrediction>();
        cut.Find("button.binary-values-toggle").Click();
        Upload(cut, ValidCsv);

        await Submit(cut);

        await fastAPIClient.Received(1)
            .PredictBatchAsync(Arg.Is<List<UserInput>>(list => list.Count == 1));
    }
    [Fact]
    public async Task SubmitValidCsv_ShowsResultGridWithInputAndPrediction()
    {
        SetUpApi(2);
        var cut = Render<BatchPrediction>();
        cut.Find("button.binary-values-toggle").Click();
        Upload(cut, ValidCsv);

        await Submit(cut);

        Assert.NotNull(cut.Find("div.result-display"));
        Assert.Contains("2500", cut.Markup);
        Assert.Contains("Prediction", cut.Markup);
    }
    [Fact]
    public async Task Submit_ValidCsv_ShowsModelVersion()
    {
        SetUpApi(2);
        var cut = Render<BatchPrediction>();
        cut.Find("button.binary-values-toggle").Click();
        Upload(cut, ValidCsv);

        await Submit(cut);

        Assert.Contains("v1.0.0", cut.Find("p.error").TextContent);
    }

    [Fact]
    public async Task Submit_ValidCsv_LogsRequestWithFileNameAndUser()
    {
        SetUpApi(2);
        var cut = Render<BatchPrediction>();
        cut.Find("button.binary-values-toggle").Click();
        Upload(cut, ValidCsv, "test_inputs.csv");

        await Submit(cut);

        await logService.Received(1)
            .LogUserBatchPredictionRequest("test_inputs.csv", Arg.Any<long>(), "testuser@example.com");
    }

}
