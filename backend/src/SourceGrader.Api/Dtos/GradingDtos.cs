using System.ComponentModel.DataAnnotations;
using SourceGrader.Api.Services;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Dtos;

/// <summary>
/// A file of a submission. FileUrl is the identifier feedback uses to refer to the file.
/// </summary>
public record SubmissionFileDto(int Id, string Path, long SizeBytes, string FileUrl);

/// <summary>
/// One student in an assignment's roster: who they are and where their work stands.
/// </summary>
public record SubmissionRosterEntryDto(
    int StudentId,
    string StudentName,
    int? SubmissionId,
    DateTime? SubmittedAt,
    long TotalSizeBytes,
    SubmissionStatus Status,
    int? PointsReceived);

/// <summary>
/// A comment left on a file; lines and columns are 1-based and null when not line- or character-specific.
/// </summary>
public record FeedbackDto(int Id, string FileUrl, int? LineStart, int? LineEnd, int? ColumnStart, int? ColumnEnd, string Message, bool FromStudent);

/// <summary>
/// The points received for one rubric criteria.
/// </summary>
public record GradedCriteriaDto(int RubricCriteriaId, string Name, string? Description, int PointsWorth, int PointsReceived, string? Message);

/// <summary>
/// The grade of a submission.
/// </summary>
public record GradeDto(DateTime Date, int TotalPointsReceived, int TotalPointsPossible, IReadOnlyList<GradedCriteriaDto> Criteria);

/// <summary>
/// A submission with its files, grade, and feedback. Students only see feedback once the submission is graded.
/// </summary>
public record SubmissionDetailDto(
    int Id,
    int AssignmentId,
    string AssignmentName,
    int CourseId,
    int StudentId,
    string StudentName,
    DateTime Date,
    string? Notes,
    SubmissionStatus Status,
    long TotalSizeBytes,
    IReadOnlyList<SubmissionFileDto> Files,
    GradeDto? Grade,
    IReadOnlyList<FeedbackDto> Feedback);

/// <summary>
/// One criteria of an assignment's rubric.
/// </summary>
public record RubricCriteriaDto(int Id, string Name, string? Description, int PointsWorth);

/// <summary>
/// An assignment's rubric.
/// </summary>
public record RubricDto(int Id, int PointsTotal, IReadOnlyList<RubricCriteriaDto> Criteria);

/// <summary>
/// A criteria in a request to create a rubric.
/// </summary>
public class RubricCriteriaRequest
{
    /// <summary>
    /// The criteria name.
    /// </summary>
    [Required] public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional description of what is expected.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// The points the criteria is worth.
    /// </summary>
    public int PointsWorth { get; set; }
}

/// <summary>
/// Request body for adding a rubric to an assignment.
/// </summary>
public class CreateRubricRequest
{
    /// <summary>
    /// The rubric's criteria.
    /// </summary>
    [Required] public List<RubricCriteriaRequest> Criteria { get; set; } = [];
}

/// <summary>
/// Request body for leaving feedback on a file.
/// </summary>
public class CreateFeedbackRequest
{
    /// <summary>
    /// The FileUrl of the commented file.
    /// </summary>
    [Required] public string FileUrl { get; set; } = string.Empty;

    /// <summary>
    /// The first commented line (1-based).
    /// </summary>
    public int? LineStart { get; set; }

    /// <summary>
    /// The last commented line; defaults to LineStart.
    /// </summary>
    public int? LineEnd { get; set; }

    /// <summary>
    /// The first commented character (1-based) of a single line.
    /// </summary>
    public int? ColumnStart { get; set; }

    /// <summary>
    /// The last commented character (inclusive) of a single line.
    /// </summary>
    public int? ColumnEnd { get; set; }

    /// <summary>
    /// The comment.
    /// </summary>
    [Required] public string Message { get; set; } = string.Empty;
}

/// <summary>
/// The points awarded for one rubric criteria in a grading request.
/// </summary>
public class CriteriaScoreRequest
{
    /// <summary>
    /// The rubric criteria being scored.
    /// </summary>
    public int RubricCriteriaId { get; set; }

    /// <summary>
    /// The points awarded.
    /// </summary>
    public int PointsReceived { get; set; }

    /// <summary>
    /// An optional comment on the score.
    /// </summary>
    public string? Message { get; set; }
}

/// <summary>
/// Request body for grading a submission.
/// </summary>
public class GradeSubmissionRequest
{
    /// <summary>
    /// One score per rubric criteria.
    /// </summary>
    [Required] public List<CriteriaScoreRequest> Scores { get; set; } = [];
}

/// <summary>
/// Maps submission, rubric, and feedback entities to DTOs.
/// </summary>
public static class GradingMapper
{
    /// <summary>
    /// Maps a roster entry; students without a submission are NotSubmitted.
    /// </summary>
    public static SubmissionRosterEntryDto ToDto(this SubmissionRosterEntry entry)
    {
        var submission = entry.Submission;
        return new SubmissionRosterEntryDto(
            entry.Student.Id,
            $"{entry.Student.FirstName} {entry.Student.LastName}".Trim(),
            submission?.Id,
            submission?.Date,
            submission?.Files.Sum(f => f.SizeBytes) ?? 0,
            submission?.StatusOf() ?? SubmissionStatus.NotSubmitted,
            submission?.GradedAssignment?.TotalPointsReceived);
    }

    /// <summary>
    /// Maps a submission loaded with its details. Feedback is only included for the instructor or once graded.
    /// </summary>
    public static SubmissionDetailDto ToDetailDto(this Submission submission, bool isInstructor)
    {
        var status = submission.StatusOf();
        var feedback = isInstructor || status == SubmissionStatus.Graded
            ? submission.SubmissionFeedbacks.Select(sf => sf.Feedback.ToDto()).OrderBy(f => f.FileUrl).ThenBy(f => f.LineStart).ThenBy(f => f.Id).ToList()
            : [];

        return new SubmissionDetailDto(
            submission.Id,
            submission.AssignmentId,
            submission.Assignment.Name,
            submission.Assignment.CourseId,
            submission.StudentId,
            $"{submission.Student.FirstName} {submission.Student.LastName}".Trim(),
            submission.Date,
            submission.Notes,
            status,
            submission.Files.Sum(f => f.SizeBytes),
            submission.Files.OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase).Select(f => new SubmissionFileDto(f.Id, f.Path, f.SizeBytes, f.BlobName)).ToList(),
            submission.GradedAssignment?.ToDto(),
            feedback);
    }

    /// <summary>
    /// Maps a grade with its graded criteria in rubric order.
    /// </summary>
    public static GradeDto ToDto(this GradedAssignment grade)
    {
        var criteria = grade.GradedAssignmentCriterias
            .Select(gac => gac.GradedCriteria)
            .OrderBy(gc => gc.RubricCriteriaId)
            .Select(gc => new GradedCriteriaDto(gc.RubricCriteriaId, gc.RubricCriteria.Name, gc.RubricCriteria.Description, gc.RubricCriteria.PointsWorth, gc.PointsReceived, gc.Message))
            .ToList();

        return new GradeDto(grade.Date, grade.TotalPointsReceived, criteria.Sum(c => c.PointsWorth), criteria);
    }

    /// <summary>
    /// Maps a feedback entry.
    /// </summary>
    public static FeedbackDto ToDto(this Feedback feedback) => new(
        feedback.Id, feedback.FileUrl, feedback.LineStart, feedback.LineEnd, feedback.ColumnStart, feedback.ColumnEnd, feedback.Message, feedback.FromStudent);

    /// <summary>
    /// Maps a rubric with its criteria in creation order.
    /// </summary>
    public static RubricDto ToDto(this Rubric rubric) => new(
        rubric.Id,
        rubric.PointsTotal,
        rubric.Criteria.OrderBy(c => c.Id).Select(c => new RubricCriteriaDto(c.Id, c.Name, c.Description, c.PointsWorth)).ToList());
}
