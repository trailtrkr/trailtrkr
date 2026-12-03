using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrailTrkr.Api.Services;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(PostgresApiDatabase db, JwtTokenService tokens) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthTokenResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken ct)
    {
        try
        {
            var user = await db.RegisterTrailUserAsync(request, ct);
            return Ok(tokens.CreateToken(user));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new ProblemDetails { Title = ex.Message });
        }
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthTokenResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        var user = await db.AuthenticateAsync(request, ct);
        if (user is null)
            return Unauthorized(new ProblemDetails { Title = "Invalid email or password." });

        return Ok(tokens.CreateToken(user));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AuthenticatedUserDto>> Me(CancellationToken ct)
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idClaim, out var userId))
            return Unauthorized();

        var user = await db.GetUserByIdAsync(userId, ct);
        return user is null ? Unauthorized() : Ok(user);
    }
}
