using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Tracker.Api.Auth;
using Tracker.Api.Data;

namespace Tracker.Tests;

public class JwtTokenServiceTests
{
    private const string TestSigningKey = "super-secret-test-signing-key-at-least-48-bytes-long!";

    [Fact]
    public async Task CreateToken_MintsValidHmacSha256Jwt_WithAllFourRequiredClaims_AndMapInboundClaimsFalse()
    {
        var options = new JwtOptions
        {
            Issuer = "TenantIssueTracker",
            Audience = "TenantIssueTracker.Web",
            SigningKey = TestSigningKey,
            ExpirationMinutes = 60
        };
        var sut = new JwtTokenService(Options.Create(options));

        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Email = "admin@acme.test",
            Role = "Admin"
        };

        var before = DateTime.UtcNow;
        var (token, expiresAtUtc) = sut.CreateToken(user);

        Assert.InRange(expiresAtUtc, before.AddMinutes(59), before.AddMinutes(61));

        var handler = new JsonWebTokenHandler { MapInboundClaims = false };
        var result = await handler.ValidateTokenAsync(
            token,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = options.Issuer,
                ValidateAudience = true,
                ValidAudience = options.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1),
                NameClaimType = ClaimTypes.NameIdentifier,
                RoleClaimType = ClaimTypes.Role
            });

        Assert.True(result.IsValid);
        var jwt = Assert.IsType<JsonWebToken>(result.SecurityToken);
        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.Alg);

        var principal = new ClaimsPrincipal(result.ClaimsIdentity);
        Assert.Equal(user.Id.ToString(), principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal(user.TenantId.ToString(), principal.FindFirstValue("tenant_id"));
        Assert.Equal(user.Email, principal.FindFirstValue(ClaimTypes.Email));
        Assert.Equal("Admin", principal.FindFirstValue(ClaimTypes.Role));
        Assert.True(principal.IsInRole("Admin"));
    }

    [Fact]
    public void CreateToken_Throws_WhenSigningKeyIsTooShort()
    {
        var options = new JwtOptions
        {
            Issuer = "TenantIssueTracker",
            Audience = "TenantIssueTracker.Web",
            SigningKey = "too-short"
        };
        var sut = new JwtTokenService(Options.Create(options));

        Assert.Throws<InvalidOperationException>(() => sut.CreateToken(new User()));
    }

    [Fact]
    public void PasswordHasher_HashesAndVerifiesWithoutPlaintext()
    {
        var hasher = new PasswordHasher<User>();
        var user = new User { Id = Guid.NewGuid(), Email = "reporter@acme.test" };

        var hash = hasher.HashPassword(user, "DemoPass123!");

        Assert.NotEqual("DemoPass123!", hash);
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(user, hash, "DemoPass123!"));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, hash, "WrongPass!"));
    }
}
