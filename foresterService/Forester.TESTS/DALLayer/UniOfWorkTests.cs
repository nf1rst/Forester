using System;
using Forester.DAL.Data;
using Forester.DAL.Repos;
using Forester.Domain.Entities;
using Forester.Domain.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Forester.TESTS.DALLayer;

public class UniOfWorkTests : IDisposable
{
    private readonly SqliteConnection connection = new SqliteConnection("DataSource=:memory:");
    private readonly ForesterDBContext context;
    private readonly ILogRepository logRepo;
    private readonly IUnitOfWork uow;
    public UniOfWorkTests()
    {
        connection.Open();

        context = new ForesterDBContext(
            new DbContextOptionsBuilder<ForesterDBContext>()
            .UseSqlite(connection).Options);

        context.Database.EnsureCreated();

        logRepo = new LogRepository(context);
        uow = new UnitOfWork(context, logRepo);
    }
    private static Log NewLog(string username) => new Log()
    {
        UserUsername = username,
        LogTypeID = 1
    };
    [Fact]
    public void LogRepo_ReturnsRepositoryItWasGiven()
    {
        Assert.Same(logRepo, uow.Logs);
    }
    [Fact]
    public async Task SaveChangesAsync_PersistsPendingChanges()
    {
        await uow.Logs.InsertLogAsync(NewLog("till"));
        await uow.SaveChangesAsync();

        Assert.Equal(1, await context.Logs.CountAsync());
    }
    [Fact]
    public async Task SaveChangesAsync_ReturnsNumberOfWrittenRows()
    {
        await uow.Logs.InsertLogAsync(NewLog("alice"));
        await uow.Logs.InsertLogAsync(NewLog("bob"));

        var written = await uow.SaveChangesAsync();

        Assert.Equal(2, written);
    }
    [Fact]
    public async Task SaveChangesAsync_WithNothingPending_ReturnsZero()
    {
        var written = await uow.SaveChangesAsync();

        Assert.Equal(0, written);
    }
    [Fact]
    public async Task Dispose_DisposesTheContext()
    {
        uow.Dispose();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => context.Logs.ToListAsync());
    }
    public void Dispose()
    {
        context.Dispose();
        connection.Dispose();
    }
}
