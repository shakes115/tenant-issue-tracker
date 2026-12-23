namespace Tracker.Api.Models;

public sealed record IssueResponse(
    Guid Id,
    Guid TenantId,
    string Title,
    string Description,
    string Status,
    Guid CreatedByUserId,
    DateTime CreatedAtUtc);
