using System.ComponentModel.DataAnnotations;

namespace Tracker.Api.Models;

public sealed record IssueResponse(
    Guid Id,
    Guid TenantId,
    string Title,
    string Description,
    string Status,
    Guid CreatedByUserId,
    DateTime CreatedAtUtc);

public sealed record CreateIssueRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [StringLength(4000)] string Description = "");

public sealed record UpdateIssueStatusRequest(
    [Required] string Status);
