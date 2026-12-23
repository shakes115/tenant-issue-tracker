using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Tracker.Api.Contracts;

namespace Tracker.Tests;

public class RequestContractValidationTests
{
    // ASP.NET Core MVC validates Data Annotations attached to record primary constructor parameters.
    private static bool IsValid(object model)
    {
        var type = model.GetType();
        var primaryCtor = type.GetConstructors().Single();

        foreach (var param in primaryCtor.GetParameters())
        {
            var prop = type.GetProperty(param.Name!, BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(prop);

            var value = prop!.GetValue(model);
            var attributes = param.GetCustomAttributes<ValidationAttribute>(inherit: true).ToList();
            if (attributes.Count == 0)
            {
                continue;
            }

            var context = new ValidationContext(model) { MemberName = param.Name };
            if (!Validator.TryValidateValue(value!, context, new List<ValidationResult>(), attributes))
            {
                return false;
            }
        }

        return true;
    }

    [Fact]
    public void CreateIssueRequest_Passes_WhenTitleAndDescriptionWithinBounds()
    {
        var req = new CreateIssueRequest("Valid title", "Detailed bug description here.");
        Assert.True(IsValid(req));
    }

    [Theory]
    [InlineData("ab", "Valid description")]
    [InlineData("Valid title", "tiny")]
    [InlineData("", "Valid description")]
    [InlineData("Valid title", "")]
    public void CreateIssueRequest_Fails_WhenTooShortOrEmpty(string title, string description)
    {
        var req = new CreateIssueRequest(title, description);
        Assert.False(IsValid(req));
    }

    [Fact]
    public void CreateIssueRequest_Fails_WhenTitleOrDescriptionExceedsMaxLength()
    {
        Assert.False(IsValid(new CreateIssueRequest(new string('a', 121), "Valid description")));
        Assert.False(IsValid(new CreateIssueRequest("Valid title", new string('b', 2001))));
    }

    [Theory]
    [InlineData("Open", true)]
    [InlineData("InProgress", true)]
    [InlineData("Closed", true)]
    [InlineData("open", false)]
    [InlineData("Deleted", false)]
    [InlineData("", false)]
    public void UpdateIssueStatusRequest_EnforcesStatusAllowList(string status, bool expectedValid)
    {
        var req = new UpdateIssueStatusRequest(status);
        Assert.Equal(expectedValid, IsValid(req));
    }

    [Theory]
    [InlineData("Admin", true)]
    [InlineData("Maintainer", true)]
    [InlineData("Reporter", true)]
    [InlineData("admin", false)]
    [InlineData("SuperAdmin", false)]
    [InlineData("", false)]
    public void UpdateUserRoleRequest_EnforcesRoleAllowList(string role, bool expectedValid)
    {
        var req = new UpdateUserRoleRequest(role);
        Assert.Equal(expectedValid, IsValid(req));
    }
}
