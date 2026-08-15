namespace MusicDistribution.API;

public static class AuthorizationPolicies
{
    /// <summary>
    /// Required by every endpoint that changes catalogue state. Named rather
    /// than spelled as [Authorize(Roles = "Admin")] at each call site so the
    /// rule is defined once and cannot drift between controllers.
    /// </summary>
    public const string RequireAdmin = "RequireAdmin";
}
