using NSubstitute;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Application.Features.Auth.Commands;
using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Enums;
using SolutionOrdersMobile.Domain.Exceptions;

namespace SolutionOrdersMobile.UnitTests.Handlers;

public class AuthHandlersTests : HandlerTestBase
{
    private readonly IPasswordService _passwords = Substitute.For<IPasswordService>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();

    public AuthHandlersTests()
    {
        _passwords.Hash(Arg.Any<User>(), Arg.Any<string>()).Returns("hashed");
        _tokens.CreateToken(Arg.Any<User>()).Returns(new AccessToken("jwt", TestData.Now.AddHours(2)));
    }

    [Fact]
    public async Task Register_CreatesCustomerAccount_WithHashedPassword()
    {
        var result = await new RegisterCommandHandler(Uow, _passwords, _tokens).Handle(
            new RegisterCommand("Anna", "Nowak", "  Anna@Example.com ", "Secret123", null), CancellationToken.None);

        await Users.Received(1).AddAsync(Arg.Is<User>(u =>
            u.Email == "anna@example.com" && u.Role == UserRole.Customer && u.PasswordHash == "hashed" && u.Customer != null));
        Assert.Equal("jwt", result.Token);
        Assert.Equal("Customer", result.User.Role);
        Assert.Equal("Anna Nowak", result.User.FullName);
    }

    [Fact]
    public async Task Register_ExistingEmail_IsRejected()
    {
        Users.EmailExistsAsync("anna@example.com", Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<DomainConflictException>(() =>
            new RegisterCommandHandler(Uow, _passwords, _tokens).Handle(
                new RegisterCommand("Anna", "Nowak", "anna@example.com", "Secret123", null), CancellationToken.None));

        await Uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Login_WrongPassword_FailsWithGenericMessage()
    {
        var user = User.CreateAdmin("admin@example.com", TestData.Now);
        Users.GetByEmailAsync("admin@example.com", Arg.Any<CancellationToken>()).Returns(user);
        _passwords.Verify(user, "wrong").Returns(false);

        var ex = await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            new LoginCommandHandler(Uow, _passwords, _tokens).Handle(new LoginCommand("admin@example.com", "wrong"), CancellationToken.None));

        Assert.Equal("Invalid email or password.", ex.Message);
    }

    [Fact]
    public async Task Login_UnknownEmail_FailsWithTheSameMessage()
    {
        var ex = await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            new LoginCommandHandler(Uow, _passwords, _tokens).Handle(new LoginCommand("nobody@example.com", "x"), CancellationToken.None));

        Assert.Equal("Invalid email or password.", ex.Message);
    }
}
