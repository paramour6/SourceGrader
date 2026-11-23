namespace SourceGrader.Core.Entities;

/// <summary>
/// A platform user, either a student or an instructor.
/// </summary>
public class User
{
    /// <summary>
    /// The ID of the user.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The first name of the user.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// The last name of the user.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// The unique username of the user.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// The unique email address of the user.
    /// </summary>
    public string EmailAddress { get; set; } = string.Empty;

    /// <summary>
    /// The hashed password of the user.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Whether the user is a student or an instructor.
    /// </summary>
    public UserRole Role { get; set; }

    /// <summary>
    /// Instructor department (instructors only).
    /// </summary>
    public string? Department { get; set; }

    /// <summary>
    /// Student major (students only).
    /// </summary>
    public string? Major { get; set; }

    /// <summary>
    /// Courses taught by this user (instructors only).
    /// </summary>
    public ICollection<Course> TaughtCourses { get; set; } = new List<Course>();

    /// <summary>
    /// Course enrollments (students only).
    /// </summary>
    public ICollection<StudentCourse> StudentCourses { get; set; } = new List<StudentCourse>();

    /// <summary>
    /// Submissions made by this user (students only).
    /// </summary>
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}
