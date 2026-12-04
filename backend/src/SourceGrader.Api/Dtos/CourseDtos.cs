using System.ComponentModel.DataAnnotations;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Dtos;

/// <summary>
/// A course as shown to a user; the join Code is only set for the owning instructor.
/// </summary>
public record CourseDto(
    int Id,
    string Name,
    string Description,
    string? Department,
    string InstructorName,
    string? Code);

/// <summary>
/// Request body for creating a course.
/// </summary>
public class CreateCourseRequest
{
    /// <summary>
    /// The course name.
    /// </summary>
    [Required] public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional course description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Optional department the course belongs to.
    /// </summary>
    public string? Department { get; set; }
}

/// <summary>
/// Request body for joining a course by its join code.
/// </summary>
public class JoinCourseRequest
{
    /// <summary>
    /// The course join code.
    /// </summary>
    [Required] public string Code { get; set; } = string.Empty;
}

/// <summary>
/// An assignment within a course, including its start and end dates.
/// </summary>
public record AssignmentDto(
    int Id,
    int CourseId,
    string Name,
    string Description,
    DateTime StartDate,
    DateTime EndDate);

/// <summary>
/// Where a student's work on an assignment stands.
/// </summary>
public enum SubmissionStatus
{
    /// <summary>
    /// The student has not submitted anything.
    /// </summary>
    NotSubmitted,

    /// <summary>
    /// The student has submitted and the instructor has not finished grading.
    /// </summary>
    Submitted,

    /// <summary>
    /// The instructor has graded the submission.
    /// </summary>
    Graded,
}

/// <summary>
/// A student's submission for an assignment, with its date, notes, status, and the size of its files.
/// </summary>
public record SubmissionDto(
    int Id,
    int AssignmentId,
    DateTime Date,
    string? Notes,
    SubmissionStatus Status,
    int FileCount,
    long TotalSizeBytes,
    int? PointsReceived);

/// <summary>
/// Request body for submitting work for an assignment (sent as multipart form data).
/// Zip files are expanded on the server; for other files Paths[i] is the relative path of Files[i].
/// </summary>
public class SubmitAssignmentRequest
{
    /// <summary>
    /// The uploaded files and/or zip archives.
    /// </summary>
    public List<IFormFile> Files { get; set; } = [];

    /// <summary>
    /// The relative path of each file (same order as Files); the file name is used when missing.
    /// </summary>
    public List<string> Paths { get; set; } = [];

    /// <summary>
    /// Optional notes from the student.
    /// </summary>
    [MaxLength(2000)] public string? Notes { get; set; }
}

/// <summary>
/// Request body for creating an assignment.
/// </summary>
public class CreateAssignmentRequest
{
    /// <summary>
    /// The assignment name.
    /// </summary>
    [Required] public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional assignment description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// When the assignment opens.
    /// </summary>
    [Required] public DateTime? StartDate { get; set; }

    /// <summary>
    /// When submissions close.
    /// </summary>
    [Required] public DateTime? EndDate { get; set; }
}

/// <summary>
/// Maps course, assignment, and submission entities to DTOs.
/// </summary>
public static class CourseMapper
{
    /// <summary>
    /// Maps a course to a DTO, including the join code only when requested.
    /// </summary>
    public static CourseDto ToDto(this Course course, bool includeCode) => new(
        course.Id,
        course.Name,
        course.Description,
        course.Department,
        $"{course.Instructor.FirstName} {course.Instructor.LastName}".Trim(),
        includeCode ? course.Code : null);

    /// <summary>
    /// Maps a submission to a DTO.
    /// </summary>
    public static SubmissionDto ToDto(this Submission submission) => new(
        submission.Id,
        submission.AssignmentId,
        submission.Date,
        submission.Notes,
        submission.StatusOf(),
        submission.Files.Count,
        submission.Files.Sum(f => f.SizeBytes),
        submission.GradedAssignment?.TotalPointsReceived);

    /// <summary>
    /// Gets Graded when the submission has a grade, otherwise Submitted.
    /// </summary>
    public static SubmissionStatus StatusOf(this Submission submission)
        => submission.GradedAssignment is null ? SubmissionStatus.Submitted : SubmissionStatus.Graded;

    /// <summary>
    /// Maps an assignment to a DTO.
    /// </summary>
    public static AssignmentDto ToDto(this Assignment assignment) => new(
        assignment.Id,
        assignment.CourseId,
        assignment.Name,
        assignment.Description,
        assignment.StartDate,
        assignment.EndDate);
}
