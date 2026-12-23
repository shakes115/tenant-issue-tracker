using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Tracker.Api.Controllers;

namespace Tracker.Tests;

public class RbacAttributeTests
{
    [Theory]
    [InlineData(typeof(IssuesController), nameof(IssuesController.GetIssues), "Reporter,Maintainer,Admin")]
    [InlineData(typeof(IssuesController), nameof(IssuesController.GetIssueById), "Reporter,Maintainer,Admin")]
    [InlineData(typeof(IssuesController), nameof(IssuesController.CreateIssue), "Reporter,Maintainer,Admin")]
    [InlineData(typeof(IssuesController), nameof(IssuesController.UpdateStatus), "Maintainer,Admin")]
    [InlineData(typeof(UsersController), nameof(UsersController.GetUsers), "Admin")]
    [InlineData(typeof(UsersController), nameof(UsersController.UpdateRole), "Admin")]
    [InlineData(typeof(AuditLogsController), nameof(AuditLogsController.GetAuditLogs), "Admin")]
    public void ControllerActions_HaveExpectedAuthorizeRoleAttributes(
        Type controllerType,
        string methodName,
        string expectedRoles)
    {
        var classAuthorize = controllerType.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(classAuthorize);

        var method = controllerType.GetMethod(methodName);
        Assert.NotNull(method);

        var methodAuthorize = method!.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(methodAuthorize);
        Assert.Equal(expectedRoles, methodAuthorize!.Roles);
    }
}
