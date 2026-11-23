using System.ComponentModel.DataAnnotations;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Dtos;

public record CourseDto(
    int Id,
    string Name,
    string Description,
    string? Department,
    string InstructorName,
    string? Code);

public class CreateCourseRequest
{
    [Required] public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Department { get; set; }
}

public class JoinCourseRequest
{
    [Required] public string Code { get; set; } = string.Empty;
}

public record AssignmentDto(
    int Id,
    int CourseId,
    string Name,
    string Description,
    DateTime StartDate,
    DateTime EndDate);

public record SubmissionDto(
    int Id,
    int AssignmentId,
    DateTime Date,
    string? Notes);

public class SubmitAssignmentRequest
{
    [MaxLength(2000)] public string? Notes { get; set; }
}

public class CreateAssignmentRequest
{
    [Required] public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    [Required] public DateTime? StartDate { get; set; }

    [Required] public DateTime? EndDate { get; set; }
}

public static class CourseMapper
{
    public static CourseDto ToDto(this Course course, bool includeCode) => new(
        course.Id,
        course.Name,
        course.Description,
        course.Department,
        $"{course.Instructor.FirstName} {course.Instructor.LastName}".Trim(),
        includeCode ? course.Code : null);

    public static SubmissionDto ToDto(this Submission submission) => new(
        submission.Id,
        submission.AssignmentId,
        submission.Date,
        submission.Notes);

    public static AssignmentDto ToDto(this Assignment assignment) => new(
        assignment.Id,
        assignment.CourseId,
        assignment.Name,
        assignment.Description,
        assignment.StartDate,
        assignment.EndDate);
}
