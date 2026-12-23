namespace Tracker.Api.Auth;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Maintainer = "Maintainer";
    public const string Reporter = "Reporter";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Admin,
        Maintainer,
        Reporter
    };
}

public static class IssueStatuses
{
    public const string Open = "Open";
    public const string InProgress = "InProgress";
    public const string Closed = "Closed";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Open,
        InProgress,
        Closed
    };
}
