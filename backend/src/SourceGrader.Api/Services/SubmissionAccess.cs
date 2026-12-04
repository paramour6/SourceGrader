using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Access rules shared by the services that work on a submission loaded with its assignment and course.
/// </summary>
internal static class SubmissionAccess
{
    /// <summary>
    /// Allows the submitting student and the course's instructor; anyone else gets a ForbiddenException.
    /// </summary>
    public static void RequireAccess(Submission submission, int userId)
    {
        if (submission.StudentId != userId && submission.Assignment.Course.InstructorId != userId)
        {
            throw new ForbiddenException("You do not have access to this submission.");
        }
    }

    /// <summary>
    /// Allows only the course's instructor; anyone else gets a ForbiddenException.
    /// </summary>
    public static void RequireInstructor(Submission submission, int userId)
    {
        if (submission.Assignment.Course.InstructorId != userId)
        {
            throw new ForbiddenException("Only the course's instructor can do this.");
        }
    }
}
