using System;
using Bunit;
using Forester.API.Components.Pages;
using Forester.Domain.Entities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Forester.TESTS.APILayer;

public class RegisterTest : BunitContext
{
    private readonly UserManager<User> userManager;
    public RegisterTest()
    {
        userManager = Substitute.For<UserManager<User>>(
            Substitute.For<IUserStore<User>>(),
            null, null, null, null, null, null, null, null);

        Services.AddSingleton(userManager);
    }
    private static async Task FillAndSubmit(IRenderedComponent<Register> cut, string username, string password)
    {
        cut.Find("input.input-username").Change(username);
        cut.Find("input.input-password").Change(password);
        await cut.Find("button").ClickAsync();
    }
    private static string Message(IRenderedComponent<Register> cut)
    {
        return cut.Find("p.error-message").TextContent;
    }
    private static IdentityResult Failed(string code)
    {
        return IdentityResult.Failed(new IdentityError() { Code = code, Description = "original description" });
    }
    [Fact]
    public void InitialRender_ShowsFormAndNoMessage()
    {
        var cut = Render<Register>();
        Assert.Contains("Register", cut.Find("h2").TextContent);
        Assert.Equal("", Message(cut));
    }
    [Theory]
    [InlineData("", "")]
    [InlineData("user", "")]
    [InlineData("", "secret")]
    [InlineData("   ", "secret")]
    public async Task Submit_MissingFields_ShowsMessageAndSkipsUserManager(string username, string password)
    {
        var cut = Render<Register>();

        await FillAndSubmit(cut, username, password);

        Assert.Equal("Please enter both a username and a password.", Message(cut));
        await userManager.DidNotReceive().FindByNameAsync(Arg.Any<string>());
        await userManager.DidNotReceive().CreateAsync(Arg.Any<User>(), Arg.Any<string>());
    }
    [Fact]
    public async Task Submit_UsernameAlreadyExists_ShowsTakenMessageAndDoesNotCreate()
    {
        userManager.FindByNameAsync("ranger").Returns(new User());
        var cut = Render<Register>();

        await FillAndSubmit(cut, "ranger", "Secret1!");

        Assert.Equal("The username 'ranger' is already taken, please choose another one.", Message(cut));
        await userManager.DidNotReceive().CreateAsync(Arg.Any<User>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Submit_NewUser_CreatesUserWithEnteredValues()
    {
        userManager.FindByNameAsync("ranger").Returns((User?)null);
        userManager.CreateAsync(Arg.Any<User>(), Arg.Any<string>()).Returns(IdentityResult.Success);
        var cut = Render<Register>();

        await FillAndSubmit(cut, "ranger", "Secret1!");

        await userManager.Received(1).CreateAsync(Arg.Is<User>(u => u.UserName == "ranger"), "Secret1!");
    }
    [Fact]
    public async Task Submit_NewUser_ShowsSuccessAndNavigatesToLogin()
    {
        userManager.FindByNameAsync("ranger").Returns((User?)null);
        userManager.CreateAsync(Arg.Any<User>(), Arg.Any<string>()).Returns(IdentityResult.Success);
        var cut = Render<Register>();
        var navigation = Services.GetRequiredService<NavigationManager>();

        await FillAndSubmit(cut, "ranger", "Secret1!");

        Assert.Equal("Register successful, redirecting to login...", Message(cut));
        Assert.EndsWith("/login", navigation.Uri);
    }
    [Theory]
    [InlineData("DuplicateUserName", "This username is already taken.")]
    [InlineData("InvalidUserName", "The username contains characters that are not allowed.")]
    [InlineData("PasswordTooShort", "The password is too short.")]
    [InlineData("PasswordRequiresDigit", "The password needs at least one digit (0-9).")]
    [InlineData("PasswordRequiresLower", "The password needs at least one lowercase letter.")]
    [InlineData("PasswordRequiresUpper", "The password needs at least one uppercase letter.")]
    [InlineData("PasswordRequiresNonAlphanumeric", "The password needs at least one special character.")]
    [InlineData("PasswordRequiresUniqueChars", "The password needs more different characters.")]
    [InlineData("SomethingUnknown", "original description")]
    public async Task Submit_IdentityError_ShowsFriendlyMessage(string code, string expectedText)
    {
        userManager.FindByNameAsync("ranger").Returns((User?)null);
        userManager.CreateAsync(Arg.Any<User>(), Arg.Any<string>()).Returns(Failed(code));
        var cut = Render<Register>();

        await FillAndSubmit(cut, "ranger", "weak");

        Assert.Equal("Register invalid: " + expectedText, Message(cut));
    }
    [Fact]
    public async Task Submit_MultipleIdentityErrors_JoinsAllMessages()
    {
        userManager.FindByNameAsync("ranger").Returns((User?)null);
        userManager.CreateAsync(Arg.Any<User>(), Arg.Any<string>()).Returns(
            IdentityResult.Failed(
                new IdentityError { Code = "PasswordTooShort" },
                new IdentityError { Code = "PasswordRequiresDigit" }));
        var cut = Render<Register>();

        await FillAndSubmit(cut, "ranger", "abc");

        Assert.Equal(
            "Register invalid: The password is too short. The password needs at least one digit (0-9).",
            Message(cut));
    }
    [Fact]
    public async Task Submit_WhenUserManagerThrows_ShowsGenericErrorMessage()
    {
        userManager.FindByNameAsync(Arg.Any<string>()).ThrowsAsync(new InvalidOperationException("db down"));
        var cut = Render<Register>();

        await FillAndSubmit(cut, "ranger", "Secret1!");

        Assert.Equal("Something went wrong while registering, please try again later.", Message(cut));
    }
}
