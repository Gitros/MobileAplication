using FluentValidation;
using MediatR;
using SolutionOrdersMobile.Application.Common.Exceptions;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Application.Features.Auth.DTOs;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.Application.Features.Auth.Commands;

public record LoginCommand(string Email, string Password) : IRequest<AuthResponseDto>;

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class LoginCommandHandler : IRequestHandler<LoginCommand, AuthResponseDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordService _passwords;
    private readonly ITokenService _tokens;

    public LoginCommandHandler(IUnitOfWork uow, IPasswordService passwords, ITokenService tokens)
    {
        _uow = uow;
        _passwords = passwords;
        _tokens = tokens;
    }

    public async Task<AuthResponseDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _uow.Users.GetByEmailAsync(request.Email, cancellationToken);

        // Ten sam komunikat dla nieznanego e-maila i złego hasła, żeby nie zdradzać, które konta istnieją.
        if (user is null || !_passwords.Verify(user, request.Password))
            throw new AuthenticationFailedException();

        var token = _tokens.CreateToken(user);
        return new AuthResponseDto(token.Token, token.ExpiresAt, AuthUserMapper.ToDto(user));
    }
}
