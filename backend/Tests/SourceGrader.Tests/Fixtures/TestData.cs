using SourceGrader.Core.Entities;
using SourceGrader.Data;

namespace SourceGrader.Tests.Fixtures;

/// <summary>
/// In-memory entity builders with valid defaults.
/// </summary>
public static class Make
{
    private static int _counter;
    private static int Next() => Interlocked.Increment(ref _counter);

    public static User User(UserRole role = UserRole.Student, string? username = null)
    {
        var n = Next();
        return new User
        {
            FirstName = "First",
            LastName = "Last",
            Username = username ?? $"user{n}",
            EmailAddress = $"user{n}@example.com",
            PasswordHash = "hash",
            Role = role,
            Department = role == UserRole.Instructor ? "Computer Science" : null,
            Major = role == UserRole.Student ? "Software Engineering" : null,
        };
    }

    public static Course Course(int instructorId, string? code = null)
    {
        var n = Next();
        return new Course
        {
            Name = $"Course {n}",
            Description = "Description",
            Code = code ?? $"CODE{n}",
            InstructorId = instructorId,
        };
    }

    public static Assignment Assignment(int courseId, DateTime? endDate = null, int? rubricId = null)
    {
        var end = endDate ?? DateTime.UtcNow.AddDays(7);
        return new Assignment
        {
            Name = $"Assignment {Next()}",
            Description = "Description",
            StartDate = end.AddDays(-14),
            EndDate = end,
            CourseId = courseId,
            RubricId = rubricId,
        };
    }
}

/// <summary>
/// Persists entities directly through the context so repository tests don't depend on the code under test.
/// </summary>
public static class Seed
{
    public static async Task<User> UserAsync(SourceGraderDbContext db, UserRole role = UserRole.Student, string? username = null)
    {
        var user = Make.User(role, username);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public static async Task<Course> CourseAsync(SourceGraderDbContext db, User instructor, string? code = null)
    {
        var course = Make.Course(instructor.Id, code);
        db.Courses.Add(course);
        await db.SaveChangesAsync();
        return course;
    }

    public static async Task<Assignment> AssignmentAsync(SourceGraderDbContext db, Course course, DateTime? endDate = null, Rubric? rubric = null)
    {
        var assignment = Make.Assignment(course.Id, endDate, rubric?.Id);
        db.Assignments.Add(assignment);
        await db.SaveChangesAsync();
        return assignment;
    }

    public static async Task<StudentCourse> EnrollAsync(SourceGraderDbContext db, Course course, User student)
    {
        var enrollment = new StudentCourse { CourseId = course.Id, StudentId = student.Id };
        db.StudentCourses.Add(enrollment);
        await db.SaveChangesAsync();
        return enrollment;
    }

    public static async Task<Submission> SubmissionAsync(SourceGraderDbContext db, User student, Assignment assignment, DateTime? date = null)
    {
        var submission = new Submission
        {
            StudentId = student.Id,
            AssignmentId = assignment.Id,
            Date = date ?? DateTime.UtcNow,
            UploadedFilesUrl = "https://blob.example.com/files",
        };
        db.Submissions.Add(submission);
        await db.SaveChangesAsync();
        return submission;
    }

    public static async Task<Rubric> RubricAsync(SourceGraderDbContext db, int criteriaCount = 0)
    {
        var rubric = new Rubric { PointsTotal = criteriaCount * 10 };
        for (var i = 1; i <= criteriaCount; i++)
        {
            rubric.Criteria.Add(new RubricCriteria { Name = $"Criteria {i}", PointsWorth = 10 });
        }

        db.Rubrics.Add(rubric);
        await db.SaveChangesAsync();
        return rubric;
    }
}
