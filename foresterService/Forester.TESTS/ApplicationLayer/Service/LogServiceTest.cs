using AutoMapper;
using Forester.Application.DTO.Logs;
using Forester.Application.Services;
using Forester.Domain.Entities;
using Forester.Domain.Interfaces;
using Moq;
using NSubstitute;
using static System.DateTime;

namespace Forester.TESTS.ApplicationLayer.Service;

public class LogServiceTest
{
    private readonly IUnitOfWork uow = Substitute.For<IUnitOfWork>();
    private readonly ILogRepository logRepo = Substitute.For<ILogRepository>();
    private readonly IMapper mapper = Substitute.For<IMapper>();
    private readonly LogService logService;
    string username = "username";

    public LogServiceTest()
    {
        uow.Logs.Returns(logRepo);
        logService = new LogService(uow, mapper);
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
        Wilderness_Area = 2,
        Soil_Type = 7
    };
    [Fact]
    public async Task GetAllLogsByUserUsername_ReturnsWhatTheMapperProduces()
    {
        var logs = new List<Log> { new() { Id = 1, UserUsername = username } };
        var dtos = new List<LogDTO> { new() { UserUsername = username } };
        logRepo.GetAllLogsByUserUsername(username).Returns(logs);
        mapper.Map<ICollection<LogDTO>>(logs).Returns(dtos);

        var result = await logService.GetAllLogsByUserUsername(username);

        Assert.Same(dtos, result);
    }
    [Fact]
    public async Task GetAllLogsByUserUsername_PassesRepositoryLogsToMapper()
    {
        var logs = new List<Log> { new() { Id = 1, UserUsername = username } };
        logRepo.GetAllLogsByUserUsername(username).Returns(logs);

        await logService.GetAllLogsByUserUsername(username);

        mapper.Received(1).Map<ICollection<LogDTO>>(logs);
    }
    [Fact]
    public async Task GetAllLogsByUserUsername_WhenNoLogs_ReturnsEmpty()
    {
        var empty = new List<Log>();
        logRepo.GetAllLogsByUserUsername(username).Returns(empty);
        mapper.Map<ICollection<LogDTO>>(empty).Returns(new List<LogDTO>());

        var result = await logService.GetAllLogsByUserUsername(username);

        Assert.Empty(result);
    }
    [Theory]
    [InlineData("ivan")]
    [InlineData("marko")]
    [InlineData("user with spaces")]
    public async Task GetAllLogsByUserUsername_AsksRepositoryOnceForExactUsername(string name)
    {
        logRepo.GetAllLogsByUserUsername(name).Returns(new List<Log>());

        await logService.GetAllLogsByUserUsername(name);

        await logRepo.Received(1).GetAllLogsByUserUsername(name);
    }
    [Fact]
    public async Task LogUserBatchPredictionRequest_InsertsLogWithFileInfoAndUser()
    {
        await logService.LogUserBatchPredictionRequest("data.csv", 126, "flake");

        await logRepo.Received(1).InsertLogAsync(Arg.Is<Log>(l =>
            l.UserUsername == "flake" &&
            l.Text.Contains("data.csv") &&
            l.Text.Contains("126")));
    }
    [Fact]
    public async Task LogUserBatchPredictionRequest_SavesChanges()
    {
        await logService.LogUserBatchPredictionRequest("data.csv", 126, "flake");

        await uow.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task LogUserBatchPredictionRequest_TextMatchesFormatParsedByHistoryPage()
    {
        // RequestHistory parses this text with a regex, so the format is a contract
        await logService.LogUserBatchPredictionRequest("data.csv", 126, "flake");

        await logRepo.Received(1).InsertLogAsync(Arg.Is<Log>(l =>
            System.Text.RegularExpressions.Regex.IsMatch(
                l.Text, @"Filename:\s*data\.csv,\s*FileSize:\s*126")));
    }

    [Fact]
    public async Task LogUserBatchPredictionRequest_DoesNotFillFeatureColumns()
    {
        await logService.LogUserBatchPredictionRequest("data.csv", 126, "flake");

        await logRepo.Received(1).InsertLogAsync(Arg.Is<Log>(l =>
            l.Elevation == 0 && l.Prediction == 0));
    }
    [Fact]
    public async Task LogUserPredictionRequest_CopiesAllInputValuesAndPrediction()
    {
        await logService.LogUserPredictionRequest(SampleInput(), 3, "flake");

        await logRepo.Received(1).InsertLogAsync(Arg.Is<Log>(l =>
            l.UserUsername == "flake" &&
            l.Prediction == 3 &&
            l.Elevation == 2500 &&
            l.Aspect == 90 &&
            l.Slope == 15 &&
            l.Horizontal_Distance_To_Hydrology == 100 &&
            l.Vertical_Distance_To_Hydrology == 20 &&
            l.Horizontal_Distance_To_Roadways == 500 &&
            l.Hillshade_9am == 200 &&
            l.Hillshade_Noon == 220 &&
            l.Hillshade_3pm == 140 &&
            l.Horizontal_Distance_To_Fire_Points == 1000 &&
            l.Wilderness_Area == 2 &&
            l.Soil_Type == 7));
    }

    [Fact]
    public async Task LogUserPredictionRequest_LeavesTextEmpty_SoPageTreatsItAsSingle()
    {
        await logService.LogUserPredictionRequest(SampleInput(), 3, "flake");

        await logRepo.Received(1).InsertLogAsync(Arg.Is<Log>(l => string.IsNullOrEmpty(l.Text)));
    }

    [Fact]
    public async Task LogUserPredictionRequest_SavesChanges()
    {
        await logService.LogUserPredictionRequest(SampleInput(), 3, "flake");

        await uow.Received(1).SaveChangesAsync();
    }
    [Fact]
    public async Task LogUserPredictionRequest_InsertsBeforeSaving()
    {
        await logService.LogUserPredictionRequest(SampleInput(), 3, "flake");

        Received.InOrder(() =>
        {
            logRepo.InsertLogAsync(Arg.Any<Log>());
            uow.SaveChangesAsync();
        });
    }

    [Fact]
    public async Task LogUserBatchPredictionRequest_InsertsBeforeSaving()
    {
        await logService.LogUserBatchPredictionRequest("data.csv", 126, "flake");

        Received.InOrder(() =>
        {
            logRepo.InsertLogAsync(Arg.Any<Log>());
            uow.SaveChangesAsync();
        });
    }
}
