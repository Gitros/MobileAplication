namespace SolutionOrdersMobile.Application.Features.Auth.DTOs;

public record RegisterDto(string FirstName, string LastName, string Email, string Password, string? Phone);
public record LoginDto(string Email, string Password);

public record AuthUserDto(int Id, string Email, string Role, int? CustomerId, string? FullName);
public record AuthResponseDto(string Token, DateTime ExpiresAt, AuthUserDto User);
