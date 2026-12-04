using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SolutionOrdersMobile.Application.Features.Auth.Commands;
using SolutionOrdersMobile.Application.Features.Auth.DTOs;
using SolutionOrdersMobile.Application.Features.Auth.Queries;

namespace SolutionOrdersMobile.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    public AuthController(IMediator mediator) => _mediator = mediator;

    /// <summary>Rejestracja klienta. Zwraca token JWT.</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterDto dto) =>
        Ok(await _mediator.Send(new RegisterCommand(dto.FirstName, dto.LastName, dto.Email, dto.Password, dto.Phone)));

    /// <summary>Logowanie klienta albo administratora. Zwraca token JWT.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto dto) =>
        Ok(await _mediator.Send(new LoginCommand(dto.Email, dto.Password)));

    /// <summary>Dane zalogowanego użytkownika.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<AuthUserDto>> Me() =>
        Ok(await _mediator.Send(new GetCurrentUserQuery()));
}
