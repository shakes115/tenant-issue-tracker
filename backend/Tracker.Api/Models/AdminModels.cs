using System.ComponentModel.DataAnnotations;

namespace Tracker.Api.Models;

public sealed record UserResponse(
    Guid Id,
    Guid TenantId,
    string Email,
    string Role);

public sealed record UpdateUserRoleRequest(
    [Required] string Role);

public sealed record AuditLogResponse(
    Guid Id,
    Guid TenantId,
    Guid? ActorUserId,
    string Action,
    string TargetType,
    string TargetId,
    DateTime CreatedAtUtc);
