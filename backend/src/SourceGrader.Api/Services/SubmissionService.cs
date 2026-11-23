using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Api.Services;

/// <summary>
/// Handles submitting, retrieving, and deleting student submissions.
/// </summary>
public class SubmissionService(IUnitOfWork unitOfWork, TimeProvider timeProvider, ILogger<SubmissionService> logger) : ISubmissionService
{
    /// <summary>
    /// Gets a submission by id, or null if it does not exist.
    /// </summary>
    public async Task<Submission?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await unitOfWork.Submissions.GetByIdAsync(id, cancellationToken);

    /// <summary>
    /// Gets a student's submission for an assignment, or null if there is none.
    /// </summary>
    public async Task<Submission?> GetForStudentAsync(int studentId, int assignmentId, CancellationToken cancellationToken = default)
        => await unitOfWork.Submissions.GetByStudentAndAssignmentAsync(studentId, assignmentId, cancellationToken);

    /// <summary>
    /// Gets all submissions for an assignment.
    /// </summary>
    public async Task<IReadOnlyList<Submission>> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default)
        => await unitOfWork.Submissions.GetByAssignmentIdAsync(assignmentId, cancellationToken);

    /// <summary>
    /// Gets all submissions made by a student.
    /// </summary>
    public async Task<IReadOnlyList<Submission>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default)
        => await unitOfWork.Submissions.GetByStudentIdAsync(studentId, cancellationToken);

    /// <summary>
    /// Creates the student's submission, or overwrites the existing one. Rejected after the assignment end date.
    /// </summary>
    public async Task<Submission> SubmitAsync(int studentId, int assignmentId, string uploadedFilesUrl, string? notes, CancellationToken cancellationToken = default)
    {
        var assignment = await unitOfWork.Assignments.GetByIdAsync(assignmentId, cancellationToken)
            ?? throw new NotFoundException($"Assignment {assignmentId} was not found.");

        if (!await unitOfWork.Courses.IsEnrolledAsync(assignment.CourseId, studentId, cancellationToken))
        {
            throw new ForbiddenException("You must be enrolled in the course to submit to this assignment.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (now > assignment.EndDate)
        {
            throw new InvalidRequestException("The assignment has ended and no longer accepts submissions.");
        }

        var submission = await unitOfWork.Submissions.GetByStudentAndAssignmentAsync(studentId, assignmentId, cancellationToken);
        if (submission is null)
        {
            submission = new Submission { StudentId = studentId, AssignmentId = assignmentId };
            unitOfWork.Submissions.Add(submission);
        }

        submission.Date = now;
        submission.UploadedFilesUrl = uploadedFilesUrl ?? string.Empty;
        submission.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
        {
            // A concurrent submit created the row first.
            logger.LogWarning(ex, "Concurrent submission for student {StudentId}, assignment {AssignmentId}", studentId, assignmentId);
            throw new ConflictException("A submission was just made for this assignment. Please try again.");
        }

        return submission;
    }

    /// <summary>
    /// Deletes a submission.
    /// </summary>
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var submission = await unitOfWork.Submissions.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Submission {id} was not found.");

        unitOfWork.Submissions.Remove(submission);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
