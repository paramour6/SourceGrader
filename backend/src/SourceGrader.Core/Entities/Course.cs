namespace SourceGrader.Core.Entities;

/// <summary>
/// A course taught by an instructor that students join with a course code.
/// </summary>
public class Course
{
    /// <summary>
    /// The ID of the course.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The name of the course.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The description of the course.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The unique course code that students enter to join the course.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// The optional department the course belongs to.
    /// </summary>
    public string? Department { get; set; }

    /// <summary>
    /// The ID of the instructor who teaches the course.
    /// </summary>
    public int InstructorId { get; set; }
    /// <summary>
    /// The instructor who teaches the course.
    /// </summary>
    public User Instructor { get; set; } = null!;

    /// <summary>
    /// The collection of student enrollments in this course.
    /// </summary>
    public ICollection<StudentCourse> StudentCourses { get; set; } = [];

    /// <summary>
    /// The collection of assignments in this course.
    /// </summary>
    public ICollection<Assignment> Assignments { get; set; } = [];
}
