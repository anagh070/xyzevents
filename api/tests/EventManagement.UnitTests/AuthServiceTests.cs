using EventManagement.Application.DTOs;
using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Auth;
using EventManagement.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace EventManagement.UnitTests;

public class AuthServiceTests
{
    private static AuthService CreateSut(TestDbContextScope scope)
    {
        var hasher = new PasswordHasher<User>();
        var jwt = new JwtTokenGenerator(Options.Create(new JwtOptions
        {
            Key = "UNIT_TEST_SECRET_KEY_AT_LEAST_32_CHARS_LONG",
            Issuer = "EventManagement.Api",
            Audience = "EventManagement.Web",
            ExpiryMinutes = 60
        }));
        return new AuthService(scope.Db, hasher, jwt);
    }

    [Fact]
    public async Task Register_CreatesParticipantAndReturnsJwt()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var sut = CreateSut(scope);

        var res = await sut.RegisterAsync(new RegisterRequest("Anagh", "anagh@xyzevents.com", "Pass@123"));

        Assert.True(res.IsSuccess);
        Assert.Equal(201, res.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(res.Data!.Token));
        Assert.Equal("Participant", res.Data.User.Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var sut = CreateSut(scope);

        await sut.RegisterAsync(new RegisterRequest("User One", "dup@xyzevents.com", "Pass@123"));
        var second = await sut.RegisterAsync(new RegisterRequest("User Two", "DUP@xyzevents.com", "Pass@123"));

        Assert.False(second.IsSuccess);
        Assert.Equal(409, second.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var sut = CreateSut(scope);

        await sut.RegisterAsync(new RegisterRequest("Anagh", "anagh@xyzevents.com", "Correct@123"));
        var login = await sut.LoginAsync(new LoginRequest("anagh@xyzevents.com", "Wrong@123"));

        Assert.False(login.IsSuccess);
        Assert.Equal(401, login.StatusCode);
    }
}
