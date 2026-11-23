using System.Security.Cryptography;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Api.Services;

/// <summary>
/// Handles course management and student enrollment, including join code generation.
/// </summary>
public class CourseService(IUnitOfWork unitOfWork, ILogger<CourseService> logger) : ICourseService
{
    private const int MaxCodeLength = 50;
    private const int GeneratedCodeLength = 6;
    private const int MaxCodeGenerationAttempts = 5;

    // Excludes look-alike characters (0/O, 1/I) since students type the code by hand.
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>
    /// Gets a course for a signed in user; throws if it does not exist or the user has no access to it.
    /// </summary>
    public async Task<Course> GetForUserAsync(int userId, int courseId, CancellationToken cancellationToken = default)
    {
        var user = await unitOfWork.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User {userId} was not found.");
        var course = await unitOfWork.Courses.GetWithInstructorAsync(courseId, cancellationToken)
            ?? throw new NotFoundException($"Course {courseId} was not found.");

        var hasAccess = user.Role == UserRole.Instructor
            ? course.InstructorId == userId
            : await unitOfWork.Courses.IsEnrolledAsync(courseId, userId, cancellationToken);

        return hasAccess ? course : throw new ForbiddenException("You do not have access to this course.");
    }

    /// <summary>
    /// Gets all courses.
    /// </summary>
    public async Task<IReadOnlyList<Course>> GetAllAsync(CancellationToken cancellationToken = default)
        => await unitOfWork.Courses.GetAllAsync(cancellationToken);

    /// <summary>
    /// Gets a course by id, or null if it does not exist.
    /// </summary>
    public async Task<Course?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await unitOfWork.Courses.GetByIdAsync(id, cancellationToken);

    /// <summary>
    /// Gets the courses taught by an instructor.
    /// </summary>
    public async Task<IReadOnlyList<Course>> GetForInstructorAsync(int instructorId, CancellationToken cancellationToken = default)
        => await unitOfWork.Courses.GetByInstructorIdAsync(instructorId, cancellationToken);

    /// <summary>
    /// Gets the courses a student is enrolled in.
    /// </summary>
    public async Task<IReadOnlyList<Course>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default)
        => await unitOfWork.Courses.GetByStudentIdAsync(studentId, cancellationToken);

    /// <summary>
    /// Gets the students enrolled in a course; throws NotFoundException if the course does not exist.
    /// </summary>
    public async Task<IReadOnlyList<User>> GetStudentsAsync(int courseId, CancellationToken cancellationToken = default)
    {
        if (!await unitOfWork.Courses.ExistsAsync(courseId, cancellationToken))
        {
            throw new NotFoundException($"Course {courseId} was not found.");
        }

        return await unitOfWork.Courses.GetStudentsAsync(courseId, cancellationToken);
    }

    /// <summary>
    /// Creates a course. A unique join code is generated if the course code is blank.
    /// </summary>
    public async Task<Course> CreateAsync(Course course, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(course);

        var instructor = await unitOfWork.Users.GetByIdAsync(course.InstructorId, cancellationToken)
            ?? throw new NotFoundException($"Instructor {course.InstructorId} was not found.");
        if (instructor.Role != UserRole.Instructor)
        {
            throw new ForbiddenException("Only instructors can create courses.");
        }

        var newCourse = new Course
        {
            Name = course.Name?.Trim() ?? string.Empty,
            Description = course.Description?.Trim() ?? string.Empty,
            Department = NullIfBlank(course.Department),
            InstructorId = instructor.Id,
        };
        ValidateDetails(newCourse);

        if (string.IsNullOrWhiteSpace(course.Code))
        {
            newCourse.Code = await GenerateUniqueCodeAsync(cancellationToken);
        }
        else
        {
            newCourse.Code = NormalizeCode(course.Code);
            ValidateCode(newCourse.Code);
            if (await unitOfWork.Courses.CodeExistsAsync(newCourse.Code, cancellationToken))
            {
                throw new ConflictException("That course code is already in use.");
            }
        }

        unitOfWork.Courses.Add(newCourse);
        await SaveAsync(newCourse.Code, cancellationToken);
        return newCourse;
    }

    /// <summary>
    /// Updates a course owned by the instructor.
    /// </summary>
    public async Task<Course> UpdateAsync(int instructorId, Course course, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(course);

        var existing = await GetOwnedCourseAsync(instructorId, course.Id, cancellationToken);

        var updated = new Course
        {
            Name = course.Name?.Trim() ?? string.Empty,
            Description = course.Description?.Trim() ?? string.Empty,
            Department = NullIfBlank(course.Department),
            Code = NormalizeCode(course.Code),
        };
        ValidateDetails(updated);
        ValidateCode(updated.Code);

        if (updated.Code != existing.Code && await unitOfWork.Courses.CodeExistsAsync(updated.Code, cancellationToken))
        {
            throw new ConflictException("That course code is already in use.");
        }

        existing.Name = updated.Name;
        existing.Description = updated.Description;
        existing.Department = updated.Department;
        existing.Code = updated.Code;

        await SaveAsync(existing.Code, cancellationToken);
        return existing;
    }

    /// <summary>
    /// Deletes a course (and its enrollments). Courses that still have assignments cannot be deleted.
    /// </summary>
    public async Task DeleteAsync(int instructorId, int id, CancellationToken cancellationToken = default)
    {
        var course = await GetOwnedCourseAsync(instructorId, id, cancellationToken);

        if ((await unitOfWork.Assignments.GetByCourseIdAsync(id, cancellationToken)).Count > 0)
        {
            throw new ConflictException("A course with assignments cannot be deleted. Delete the assignments first.");
        }

        // Enrollments are removed by cascade.
        unitOfWork.Courses.Remove(course);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Enrolls a student in the course matching the given course code.
    /// </summary>
    public async Task<StudentCourse> JoinByCodeAsync(int studentId, string code, CancellationToken cancellationToken = default)
    {
        var student = await unitOfWork.Users.GetByIdAsync(studentId, cancellationToken)
            ?? throw new NotFoundException($"Student {studentId} was not found.");
        if (student.Role != UserRole.Student)
        {
            throw new ForbiddenException("Only students can join courses.");
        }

        var normalizedCode = NormalizeCode(code);
        if (normalizedCode.Length == 0)
        {
            throw new InvalidRequestException("Course code is required.");
        }

        var course = await unitOfWork.Courses.GetByCodeAsync(normalizedCode, cancellationToken)
            ?? throw new NotFoundException("No course matches that code.");

        if (await unitOfWork.Courses.IsEnrolledAsync(course.Id, studentId, cancellationToken))
        {
            throw new ConflictException("You have already joined this course.");
        }

        var enrollment = unitOfWork.Courses.EnrollStudent(course.Id, studentId);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
        {
            // A concurrent request enrolled the same student between the check and the save.
            logger.LogWarning(ex, "Concurrent enrollment conflict for student {StudentId} in course {CourseId}", studentId, course.Id);
            throw new ConflictException("You have already joined this course.");
        }

        return enrollment;
    }

    /// <summary>
    /// Removes a student's enrollment from a course.
    /// </summary>
    public async Task LeaveAsync(int studentId, int courseId, CancellationToken cancellationToken = default)
    {
        if (!await unitOfWork.Courses.UnenrollStudentAsync(courseId, studentId, cancellationToken))
        {
            throw new NotFoundException("The student is not enrolled in this course.");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Course> GetOwnedCourseAsync(int instructorId, int courseId, CancellationToken cancellationToken)
    {
        var course = await unitOfWork.Courses.GetByIdAsync(courseId, cancellationToken)
            ?? throw new NotFoundException($"Course {courseId} was not found.");

        if (course.InstructorId != instructorId)
        {
            throw new ForbiddenException("You can only modify your own courses.");
        }

        return course;
    }

    private async Task<string> GenerateUniqueCodeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaxCodeGenerationAttempts; attempt++)
        {
            var code = new string(RandomNumberGenerator.GetItems<char>(CodeAlphabet, GeneratedCodeLength));
            if (!await unitOfWork.Courses.CodeExistsAsync(code, cancellationToken))
            {
                return code;
            }
        }

        logger.LogError("Could not generate a unique course code after {Attempts} attempts; the code space may be nearly exhausted", MaxCodeGenerationAttempts);
        throw new ConflictException("Could not generate a unique course code. Please try again.");
    }

    private async Task SaveAsync(string code, CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
        {
            logger.LogWarning(ex, "Concurrent course code conflict for code {Code}", code);
            throw new ConflictException("That course code is already in use.");
        }
    }

    private static void ValidateDetails(Course course)
    {
        if (string.IsNullOrWhiteSpace(course.Name))
        {
            throw new InvalidRequestException("Course name is required.");
        }

        if (course.Name.Length > 200 || course.Department?.Length > 200)
        {
            throw new InvalidRequestException("Course name and department cannot exceed 200 characters.");
        }
    }

    private static void ValidateCode(string code)
    {
        if (code.Length == 0 || code.Length > MaxCodeLength || code.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
        {
            throw new InvalidRequestException($"Course code must be 1-{MaxCodeLength} letters, digits or hyphens.");
        }
    }

    // Codes are case-insensitive for students; stored upper-case.
    private static string NormalizeCode(string? code) => code?.Trim().ToUpperInvariant() ?? string.Empty;

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
