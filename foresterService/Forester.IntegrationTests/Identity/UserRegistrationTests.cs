using System;
using Forester.Domain.Entities;
using Forester.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Forester.IntegrationTests.Identity;

public class UserRegistrationTests : IClassFixture<ForesterWebFactory>
{
    private readonly ForesterWebFactory factory;
    public UserRegistrationTests(ForesterWebFactory factory)
    {
        this.factory = factory;
    }
    [Fact]
    public async Task CreatedUser_CanBeFoundByUsername()
    {
        var name = "ranger-" + Guid.NewGuid();
        await factory.WithScope(async sp =>
        {
            var users = sp.GetRequiredService<UserManager<User>>();

            var result = await users.CreateAsync(new User() { UserName = name }, "VeryStronkPassword1!");
            var found = await users.FindByNameAsync(name);

            Assert.True(result.Succeeded, string.Join(",", result.Errors.Select(e => e.Code)));
            Assert.NotNull(found);
        });
    }
    [Fact]
    public async Task DuplicateUsername_IsRejected()
    {
        var name = "dup-" + Guid.NewGuid();
        await factory.WithScope(async sp =>
        {
            var users = sp.GetRequiredService<UserManager<User>>();

            await users.CreateAsync(new User() { UserName = name }, "Rammstein1!");
            var second = await users.CreateAsync(new User() { UserName = name }, "Rammstein1!");

            Assert.False(second.Succeeded);
            Assert.Contains(second.Errors, e => e.Code == "DuplicateUserName");
        });
    }
    [Fact]
    public async Task WeakPasword_IsRejected()
    {
        await factory.WithScope(async sp =>
        {
            var users = sp.GetRequiredService<UserManager<User>>();
            var result = await users.CreateAsync(new User() { UserName = "weak-" + Guid.NewGuid() }, "a");

            Assert.False(result.Succeeded);
            Assert.Contains(result.Errors, e => e.Code == "PasswordRequiresDigit");
            Assert.Contains(result.Errors, e => e.Code == "PasswordRequiresUpper");
            Assert.Contains(result.Errors, e => e.Code == "PasswordRequiresNonAlphanumeric");
            Assert.Contains(result.Errors, e => e.Code == "PasswordTooShort");
        });
    }
}
