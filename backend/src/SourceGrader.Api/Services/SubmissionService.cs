using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Api.Services.Storage;
using SourceGrader.Api.Services.Uploads;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Api.Services;

/// <summary>
/// Handles submitting, retrieving, and deleting student submissions and their uploaded files.
/// </summary>
public class SubmissionService(
    IUnitOfWork unitOfWork,
    IFileStorage fileStorage,
    TimeProvider timeProvider,
    ILogger<SubmissionService> logger) : ISubmissionService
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
    /// Gets all submissions made by a student.
    /// </summary>
    public async Task<IReadOnlyList<Submission>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default)
        => await unitOfWork.Submissions.GetByStudentIdAsync(studentId, cancellationToken);

    /// <summary>
    /// Gets every student enrolled in the assignment's course with their submission, if any.
    /// Only the course's instructor may do this.
    /// </summary>
    public async Task<IReadOnlyList<SubmissionRosterEntry>> GetRosterAsync(int instructorId, int assignmentId, CancellationToken cancellationToken = default)
    {
        var assignment = await unitOfWork.Assignments.GetByIdAsync(assignmentId, cancellationToken)
            ?? throw new NotFoundException($"Assignment {assignmentId} was not found.");
        var course = await unitOfWork.Courses.GetByIdAsync(assignment.CourseId, cancellationToken)
            ?? throw new NotFoundException($"Course {assignment.CourseId} was not found.");

        if (course.InstructorId != instructorId)
        {
            throw new ForbiddenException("Only the course's instructor can view its submissions.");
        }

        var students = await unitOfWork.Courses.GetStudentsAsync(course.Id, cancellationToken);
        var submissions = (await unitOfWork.Submissions.GetByAssignmentIdAsync(assignmentId, cancellationToken))
            .ToDictionary(s => s.StudentId);

        return students
            .Select(student => new SubmissionRosterEntry(student, submissions.GetValueOrDefault(student.Id)))
            .ToList();
    }

    /// <summary>
    /// Gets a submission with its files, grade, and feedback. Only the submitting student and the course's instructor may do this.
    /// </summary>
    public async Task<Submission> GetDetailAsync(int userId, int submissionId, CancellationToken cancellationToken = default)
    {
        var submission = await unitOfWork.Submissions.GetWithDetailsAsync(submissionId, cancellationToken)
            ?? throw new NotFoundException($"Submission {submissionId} was not found.");

        SubmissionAccess.RequireAccess(submission, userId);
        return submission;
    }

    /// <summary>
    /// Reads the text of one file of a submission. Same access rules as GetDetailAsync.
    /// </summary>
    public async Task<string> ReadFileAsync(int userId, int submissionId, int fileId, CancellationToken cancellationToken = default)
    {
        var submission = await GetDetailAsync(userId, submissionId, cancellationToken);
        var file = submission.Files.FirstOrDefault(f => f.Id == fileId)
            ?? throw new NotFoundException($"File {fileId} was not found in submission {submissionId}.");

        return await fileStorage.ReadTextAsync(file.BlobName, cancellationToken)
            ?? throw new NotFoundException($"The content of \"{file.Path}\" is missing from storage.");
    }

    /// <summary>
    /// Creates the student's submission, or overwrites the existing one (replacing its files and feedback).
    /// Rejected after the assignment end date or once the submission has been graded.
    /// </summary>
    public async Task<Submission> SubmitAsync(int studentId, int assignmentId, IReadOnlyList<SubmissionUpload> files, string? notes, CancellationToken cancellationToken = default)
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

        var prepared = SubmissionUploads.Prepare(files);

        var submission = await unitOfWork.Submissions.GetByStudentAndAssignmentAsync(studentId, assignmentId, cancellationToken);
        if (submission?.GradedAssignment is not null)
        {
            throw new ConflictException("This submission has already been graded and can no longer be changed.");
        }

        var prefix = $"{assignmentId}/{studentId}/{Guid.NewGuid():N}/";
        var newFiles = prepared
            .Select(f => new SubmissionFile { Path = f.Path, BlobName = prefix + f.Path, SizeBytes = f.Content.Length })
            .ToList();
        var oldBlobNames = submission?.Files.Select(f => f.BlobName).ToList() ?? [];

        await UploadAsync(prepared, newFiles, cancellationToken);

        try
        {
            if (submission is null)
            {
                submission = new Submission { StudentId = studentId, AssignmentId = assignmentId };
                unitOfWork.Submissions.Add(submission);
            }
            else
            {
                // New files mean the old feedback no longer points at anything.
                unitOfWork.Submissions.RemoveFiles(submission.Files.ToList());
                await unitOfWork.Feedbacks.RemoveBySubmissionIdAsync(submission.Id, cancellationToken);
                submission.Files.Clear();
            }

            submission.Date = now;
            submission.UploadedFilesUrl = prefix;
            submission.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            foreach (var file in newFiles)
            {
                submission.Files.Add(file);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await TryDeleteBlobsAsync(newFiles.Select(f => f.BlobName));
            if (ex is UniqueConstraintViolationException)
            {
                // A concurrent submit created the row first.
                logger.LogWarning(ex, "Concurrent submission for student {StudentId}, assignment {AssignmentId}", studentId, assignmentId);
                throw new ConflictException("A submission was just made for this assignment. Please try again.");
            }

            throw;
        }

        await TryDeleteBlobsAsync(oldBlobNames);
        return submission;
    }

    /// <summary>
    /// Deletes a submission and its stored files.
    /// </summary>
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var submission = await unitOfWork.Submissions.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Submission {id} was not found.");

        var details = await unitOfWork.Submissions.GetWithDetailsAsync(id, cancellationToken);
        var blobNames = details?.Files.Select(f => f.BlobName).ToList() ?? [];

        unitOfWork.Submissions.Remove(submission);
        await unitOfWork.Feedbacks.RemoveBySubmissionIdAsync(id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await TryDeleteBlobsAsync(blobNames);
    }

    private async Task UploadAsync(IReadOnlyList<SubmissionUpload> uploads, List<SubmissionFile> files, CancellationToken cancellationToken)
    {
        var uploaded = new List<string>();
        try
        {
            for (var i = 0; i < uploads.Count; i++)
            {
                await fileStorage.UploadAsync(files[i].BlobName, uploads[i].Content, cancellationToken);
                uploaded.Add(files[i].BlobName);
            }
        }
        catch
        {
            await TryDeleteBlobsAsync(uploaded);
            throw;
        }
    }

    // Leftover blobs are harmless (nothing references them), so cleanup failures are only logged.
    private async Task TryDeleteBlobsAsync(IEnumerable<string> blobNames)
    {
        var names = blobNames.ToList();
        if (names.Count == 0)
        {
            return;
        }

        try
        {
            await fileStorage.DeleteAsync(names);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not delete {Count} stored file(s)", names.Count);
        }
    }
}
