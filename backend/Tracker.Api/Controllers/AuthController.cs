using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tracker.Api.Auth;
using Tracker.Api.Data;
using Tracker.Api.Models;

namespace Tracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly TrackerDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthController(
        TrackerDbContext db,
        IPasswordHasher<User> passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        if (request.TenantId == Guid.Empty)
        {
            return Problem(
                title: "Invalid login request",
                detail: "TenantId is required.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        // IgnoreQueryFilters() is required ONLY at login because no JWT (and therefore no TenantId claim) exists yet.
        var user = await _db.Users
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                u => u.TenantId == request.TenantId && u.Email == normalizedEmail,
                cancellationToken);

        if (user is null)
        {
            return Problem(
                title: "Invalid credentials",
                detail: "The tenant, email, or password is incorrect.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return Problem(
                title: "Invalid credentials",
                detail: "The tenant, email, or password is incorrect.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var (accessToken, expiresAtUtc) = _jwtTokenService.CreateToken(user);

        return Ok(new LoginResponse(
            accessToken,
            expiresAtUtc,
            user.Id,
            user.TenantId,
            user.Email,
            user.Role));
    }
}
