using Forester.DAL.Data;
using Forester.DAL.Repos;
using Forester.Domain.Entities;
using Forester.Domain.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Forester.TESTS.DALLayer;

public class LogRepoTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly ForesterDBContext context;
    private readonly ILogRepository repository;
    public LogRepoTests()
    {
        connection.Open();

        var options = new DbContextOptionsBuilder<ForesterDBContext>()
            .UseSqlite(connection)
            .Options;

        context = new ForesterDBContext(options);
        context.Database.EnsureCreated();

        repository = new LogRepository(context);
    }
    private static Log NewLog(string username, string text = "") => new()
    {
        UserUsername = username,
        Text = text,
        TimeStamp = DateTime.UtcNow,
        LogTypeID = 1
    };

    [Fact]
    public async Task GetAllLogsByUserUsername_WhenNoLogs_ReturnsEmpty()
    {
        var result = await repository.GetAllLogsByUserUsername("ranger");

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAllLogsByUserUsername_ReturnsOnlyLogsOfThatUser()
    {
        await repository.InsertLogAsync(NewLog("alice", "a1"));
        await repository.InsertLogAsync(NewLog("alice", "a2"));
        await repository.InsertLogAsync(NewLog("bob", "b1"));
        await context.SaveChangesAsync();

        var result = await repository.GetAllLogsByUserUsername("alice");

        Assert.Equal(2, result.Count);
        Assert.All(result, l => Assert.Equal("alice", l.UserUsername));
    }

    [Fact]
    public async Task GetAllLogsByUserUsername_UnknownUser_ReturnsEmpty()
    {
        await repository.InsertLogAsync(NewLog("alice"));
        await context.SaveChangesAsync();

        var result = await repository.GetAllLogsByUserUsername("nobody");

        Assert.Empty(result);
    }

    // ---------- InsertLogAsync ----------

    [Fact]
    public async Task InsertLogAsync_DoesNotSaveUntilSaveChangesIsCalled()
    {
        await repository.InsertLogAsync(NewLog("alice"));

        // The repository only adds to the context. Saving is someone else's job.
        // A separate query that goes to the database sees nothing yet:
        var countInDb = await context.Logs.AsNoTracking().CountAsync();
        // (AddAsync only tracks the entity, so the table is still empty)
        Assert.Equal(0, countInDb);
    }

    [Fact]
    public async Task InsertLogAsync_AfterSaveChanges_LogIsPersisted()
    {
        var log = NewLog("alice", "Filename: data.csv, FileSize: 128");

        await repository.InsertLogAsync(log);
        await context.SaveChangesAsync();

        var stored = await context.Logs.AsNoTracking().SingleAsync();
        Assert.Equal("alice", stored.UserUsername);
        Assert.Equal("Filename: data.csv, FileSize: 128", stored.Text);
    }

    public void Dispose()
    {
        context.Dispose();
        connection.Dispose();
    }
}
