using System;
using Bunit;
using Forester.API.Components.Pages;
using Forester.Domain.Entities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Forester.TESTS.APILayer;

public class LoginTest : BunitContext
{
    private readonly SignInManager<User> signInManager;
    private readonly UserManager<User> userManager;
    public LoginTest()
    {
        userManager = CreateUserManager();
        signInManager = CreateSignInManager(userManager);

        Services.AddSingleton(userManager);
        Services.AddSingleton(signInManager);
    }
    private static UserManager<User> CreateUserManager()
    {
        return Substitute.For<UserManager<User>>(
            Substitute.For<IUserStore<User>>(),
            null, null, null, null, null, null, null, null
        );
    }
    private static SignInManager<User> CreateSignInManager(UserManager<User> userManager)
    {
        return Substitute.For<SignInManager<User>>(
            userManager,
            Substitute.For<IHttpContextAccessor>(),
            Substitute.For<IUserClaimsPrincipalFactory<User>>(),
            null, null, null, null
        );
    }
    private static void FillAndSubmit(IRenderedComponent<Login> cut, string username, string password)
    {
        cut.Find("input:not([type=password])").Change(username);
        cut.Find("input[type=password]").Change(password);
        cut.Find("form").Submit();
    }
    private void SetSignInResult(SignInResult result)
    {
        signInManager
            .PasswordSignInAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns(result);
    }
    private static string Message(IRenderedComponent<Login> cut)
    {
        return cut.Find("div.validation-message").TextContent;
    }
    [Fact]
    public void InitialReader_ShowsLoginFormAndNoMessage()
    {
        var cut = Render<Login>();

        Assert.Contains("Login", cut.Find("h2").TextContent);
        Assert.Equal(2, cut.FindAll("input").Count);
        Assert.Equal("", Message(cut));
    }
    [Theory]
    [InlineData("", "")]
    [InlineData("user", "")]
    [InlineData("", "secret")]
    [InlineData("   ", "secret")]
    public void Submit_WithMissingFields_ShowsMessageAndDoesNotSign(string username, string password)
    {
        var cut = Render<Login>();
        FillAndSubmit(cut, username, password);

        Assert.Equal("Please enter both a username and a password.", Message(cut));
        signInManager.DidNotReceive()
            .PasswordSignInAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<bool>());
    }
    [Fact]
    public void Submit_ValidCredentials_CallsSignInWithEnteredValues()
    {
        SetSignInResult(SignInResult.Success);
        var cut = Render<Login>();

        FillAndSubmit(cut, "ranger", "secret");

        // username, password, isPersistent = false, lockoutOnFailure = true
        signInManager.Received(1).PasswordSignInAsync("ranger", "secret", false, true);
    }
    [Fact]
    public void Submit_AccountLockedOut_ShowLockedMessage()
    {
        SetSignInResult(SignInResult.LockedOut);
        var cut = Render<Login>();

        FillAndSubmit(cut, "ranger", "secret");

        Assert.Contains("temporarily locked", Message(cut));
    }
    [Fact]
    public void Submit_NotAllowed_ShowsNotAllowedMessage()
    {
        SetSignInResult(SignInResult.NotAllowed);
        var cut = Render<Login>();

        FillAndSubmit(cut, "ranger", "secret");

        Assert.Equal("This account is not allowed to sign in.", Message(cut));
    }
    [Fact]
    public void Submit_UnknownUser_ShowsNoAccountMessage()
    {
        SetSignInResult(SignInResult.Failed);
        userManager.FindByNameAsync("ghost").Returns((User?)null);
        var cut = Render<Login>();

        FillAndSubmit(cut, "ghost", "secret");

        Assert.Equal("No account exists with the username 'ghost'.", Message(cut));
    }
    [Fact]
    public void Submit_WrongPassword_ShowsIncorrectPasswordMessage()
    {
        SetSignInResult(SignInResult.Failed);
        userManager.FindByNameAsync("ranger").Returns(new User());
        var cut = Render<Login>();

        FillAndSubmit(cut, "ranger", "wrong");

        Assert.Equal("Incorrect password, please try again.", Message(cut));
    }
    [Fact]
    public void Submit_AfterFailedLogin_ClearsBothInputs()
    {
        SetSignInResult(SignInResult.Failed);
        userManager.FindByNameAsync("ranger").Returns(new User());
        var cut = Render<Login>();

        FillAndSubmit(cut, "ranger", "wrong");

        Assert.Equal("", cut.Find("input:not([type=password])").GetAttribute("value") ?? "");
        Assert.Equal("", cut.Find("input[type=password]").GetAttribute("value") ?? "");
    }
    [Fact]
    public void Submit_WhenSignInThrows_ShowsGenericErrorMessage()
    {
        signInManager
            .PasswordSignInAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<bool>())
            .ThrowsAsync(new InvalidOperationException("db down"));
        var cut = Render<Login>();

        FillAndSubmit(cut, "ranger", "secret");

        Assert.Equal("Something went wrong while logging in, please try again later.", Message(cut));
    }
}
