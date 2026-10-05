namespace SourceGrader.Core.Entities;

/// <summary>
/// Links a student to a course they have joined.
/// </summary>
public class StudentCourse
{
    /// <summary>
    /// The ID of the enrollment.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The ID of the enrolled student.
    /// </summary>
    public int StudentId { get; set; }
    /// <summary>
    /// The enrolled student.
    /// </summary>
    public User Student { get; set; } = null!;

    /// <summary>
    /// The ID of the course the student joined.
    /// </summary>
    public int CourseId { get; set; }
    /// <summary>
    /// The course the student joined.
    /// </summary>
    public Course Course { get; set; } = null!;
}
