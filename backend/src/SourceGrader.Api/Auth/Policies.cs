namespace SourceGrader.Api.Auth;

/// <summary>
/// Policy names for authorization.
/// </summary>
public static class Policies
{
    public const string InstructorOnly = nameof(InstructorOnly);
    public const string StudentOnly = nameof(StudentOnly);
}
