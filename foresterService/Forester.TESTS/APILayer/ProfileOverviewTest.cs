using System;
using AutoMapper;
using Bunit;
using Bunit.TestDoubles;
using Forester.API.Components.Pages;
using Forester.Application.DTO.Logs;
using Forester.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Forester.TESTS.APILayer;

public class ProfileOverviewTest : BunitContext
{
    private readonly ILogService logService = Substitute.For<ILogService>();
    private readonly BunitAuthorizationContext authContext;
    public ProfileOverviewTest()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        Services.AddSingleton(logService);

        authContext = this.AddAuthorization();
        authContext.SetAuthorized("testuser@example.com");
    }
    private static LogDTO SingleLog(int elevation, DateTime time)
    {
        return new LogDTO()
        {
            Elevation = elevation,
            Prediction = 3,
            Text = null,
            UserUsername = "testuser@example.com",
            TimeStamp = time
        };
    }
    private static LogDTO BatchLog(string text, DateTime time) => new()
    {
        Text = text,
        UserUsername = "testuser@example.com",
        TimeStamp = time
    };
    private void SetupLogs(params LogDTO[] logs)
    {
        logService.GetAllLogsByUserUsername("testuser@example.com").Returns(logs.ToList());
    }
    private static void OpenBatchTab(IRenderedComponent<ProfileOverview> cut)
    => cut.FindAll("button.tab")[1].Click();

    private static void OpenSingleTab(IRenderedComponent<ProfileOverview> cut)
    => cut.FindAll("button.tab")[0].Click();

    [Fact]
    public void Render_ShowsGreetingWithUsername_AndAsksServiceForThatUser()
    {
        SetupLogs();

        var cut = Render<ProfileOverview>();

        Assert.Contains("Hi, testuser@example.com", cut.Find("h2").TextContent);
        logService.Received(1).GetAllLogsByUserUsername("testuser@example.com");
    }

    [Fact]
    public void NotAuthorizedUser_DoesNotSeeContent()
    {
        authContext.SetNotAuthorized();
        SetupLogs();

        var cut = Render<ProfileOverview>();

        Assert.DoesNotContain("Take a look at your request history", cut.Markup);
    }
    [Fact]
    public void NoLogs_SingleTab_ShowsEmptyMessage()
    {
        SetupLogs();

        var cut = Render<ProfileOverview>();

        Assert.Contains("No single prediction requests found yet.", cut.Find("p.status-text").TextContent);
        Assert.Empty(cut.FindAll("div.result-display"));
    }
    [Fact]
    public void NoLogs_BatchTab_ShowsEmptyMessage()
    {
        SetupLogs();
        var cut = Render<ProfileOverview>();

        OpenBatchTab(cut);

        Assert.Contains("No batch prediction requests found yet.", cut.Find("p.status-text").TextContent);
    }
    [Fact]
    public void SingleTab_ShowsOnlySingleLogs()
    {
        SetupLogs(
            SingleLog(2500, DateTime.Now),
            BatchLog("Filename: data.csv, FileSize: 128", DateTime.Now));

        var cut = Render<ProfileOverview>();

        Assert.NotNull(cut.Find("div.result-display"));
        Assert.Contains("2500", cut.Markup);
        Assert.DoesNotContain("data.csv", cut.Markup);
    }
    [Fact]
    public void SingleTab_IsActiveByDefault()
    {
        SetupLogs();

        var cut = Render<ProfileOverview>();

        var tabs = cut.FindAll("button.tab");
        Assert.Contains("active", tabs[0].ClassList);
        Assert.DoesNotContain("active", tabs[1].ClassList);
    }
    [Fact]
    public void BatchTab_ParsesFileNameAndSizeFromText()
    {
        SetupLogs(
            SingleLog(2500, DateTime.Now),
            BatchLog("Filename: data.csv, FileSize: 128", DateTime.Now));
        var cut = Render<ProfileOverview>();

        OpenBatchTab(cut);

        Assert.Contains("data.csv", cut.Markup);
        Assert.Contains("128", cut.Markup);
        Assert.DoesNotContain("2500", cut.Markup);
    }
    [Fact]
    public void BatchTab_WhenTextDoesNotMatchFormat_ShowsRawTextAndSizeZero()
    {
        SetupLogs(BatchLog("some unexpected text", DateTime.Now));
        var cut = Render<ProfileOverview>();

        OpenBatchTab(cut);

        Assert.Contains("some unexpected text", cut.Markup);
        Assert.Contains("0", cut.Markup);
    }
    [Fact]
    public void ClickingTabs_SwitchesActiveTabAndBack()
    {
        SetupLogs(SingleLog(2500, DateTime.Now));
        var cut = Render<ProfileOverview>();

        OpenBatchTab(cut);
        Assert.Contains("active", cut.FindAll("button.tab")[1].ClassList);
        Assert.DoesNotContain("active", cut.FindAll("button.tab")[0].ClassList);

        OpenSingleTab(cut);
        Assert.Contains("active", cut.FindAll("button.tab")[0].ClassList);
        Assert.Contains("2500", cut.Markup);
    }
}
