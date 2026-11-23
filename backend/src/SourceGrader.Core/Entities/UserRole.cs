namespace SourceGrader.Core.Entities;

/// <summary>
/// The role a user has on the platform.
/// </summary>
public enum UserRole
{
    /// <summary>
    /// A student who joins courses and submits code.
    /// </summary>
    Student = 0,

    /// <summary>
    /// An instructor who creates courses and grades submissions.
    /// </summary>
    Instructor = 1
}
