using System.ComponentModel.DataAnnotations;

namespace Tracker.Api.Models;

public sealed record LoginRequest(
    [Required] Guid TenantId,
    [Required, EmailAddress] string Email,
    [Required] string Password);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    Guid UserId,
    Guid TenantId,
    string Email,
    string Role);
