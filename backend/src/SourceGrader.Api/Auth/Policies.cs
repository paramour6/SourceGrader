namespace SourceGrader.Api.Auth;

/// <summary>
/// Policy names for authorization.
/// </summary>
public static class Policies
{
    /// <summary>
    /// Policy requiring the Instructor role.
    /// </summary>
    public const string InstructorOnly = nameof(InstructorOnly);

    /// <summary>
    /// Policy requiring the Student role.
    /// </summary>
    public const string StudentOnly = nameof(StudentOnly);
}
