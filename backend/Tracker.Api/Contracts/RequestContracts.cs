using System.ComponentModel.DataAnnotations;

namespace Tracker.Api.Contracts;

public record CreateIssueRequest(
    [Required, StringLength(120, MinimumLength = 3)] string Title,
    [Required, StringLength(2000, MinimumLength = 5)] string Description);

public record UpdateIssueStatusRequest(
    [Required, RegularExpression("^(Open|InProgress|Closed)$")] string Status);

public record UpdateUserRoleRequest(
    [Required, RegularExpression("^(Admin|Maintainer|Reporter)$")] string Role);
