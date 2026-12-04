using FluentValidation;
using MediatR;
using SolutionOrdersMobile.Application.Common.Interfaces;
using SolutionOrdersMobile.Application.Features.Auth.DTOs;
using SolutionOrdersMobile.Domain.Entities;
using SolutionOrdersMobile.Domain.Exceptions;
using SolutionOrdersMobile.Domain.Interfaces.Repositories;

namespace SolutionOrdersMobile.Application.Features.Auth.Commands;

public record RegisterCommand(string FirstName, string LastName, string Email, string Password, string? Phone) : IRequest<AuthResponseDto>;

public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Phone).MaximumLength(20).When(x => x.Phone != null);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(100)
            .Matches("[A-Za-z]").WithMessage("Password must contain at least one letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.");
    }
}

/// <summary>Rejestracja klienta: tworzy profil klienta i konto z rolą Customer, zwraca token.</summary>
public class RegisterCommandHandler : IRequestHandler<RegisterCommand, AuthResponseDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordService _passwords;
    private readonly ITokenService _tokens;

    public RegisterCommandHandler(IUnitOfWork uow, IPasswordService passwords, ITokenService tokens)
    {
        _uow = uow;
        _passwords = passwords;
        _tokens = tokens;
    }

    public async Task<AuthResponseDto> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        if (await _uow.Users.EmailExistsAsync(request.Email, cancellationToken))
            throw new DomainConflictException("An account with this email already exists.");

        var now = DateTime.UtcNow;
        var customer = new Customer
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = User.NormalizeEmail(request.Email),
            Phone = request.Phone,
            CreatedAt = now
        };
        var user = User.CreateCustomer(request.Email, customer, now);
        user.SetPasswordHash(_passwords.Hash(user, request.Password));

        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync(cancellationToken);

        var token = _tokens.CreateToken(user);
        return new AuthResponseDto(token.Token, token.ExpiresAt, AuthUserMapper.ToDto(user));
    }
}
