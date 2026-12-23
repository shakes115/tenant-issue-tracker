using System.ComponentModel.DataAnnotations;

namespace Tracker.Api.Models;

public sealed record LoginRequest(
    [Required] Guid TenantId,
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(128, MinimumLength = 1)] string Password);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    Guid UserId,
    Guid TenantId,
    string Email,
    string Role);
