using SourceGrader.Core.Entities;
using SourceGrader.Data.Repositories;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Repositories.Submissions;

/// <summary>
/// Tests for SubmissionRepository against the test database.
/// </summary>
public class SubmissionRepositoryTests(DatabaseFixture fixture) : RepositoryTestBase(fixture)
{
    /// <summary>
    /// Creates the repository under test over the test context.
    /// </summary>
    private SubmissionRepository Repo => new(Context);

    /// <summary>
    /// Seeds a student and an assignment to submit to.
    /// </summary>
    private async Task<(User Student, Assignment Assignment)> SeedAsync()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var course = await Seed.CourseAsync(Context, instructor);
        return (await Seed.UserAsync(Context), await Seed.AssignmentAsync(Context, course));
    }

    [Fact]
    public async Task GetByStudentAndAssignmentAsync_FindsOnlyThatPair()
    {
        var (student, assignment) = await SeedAsync();
        var otherStudent = await Seed.UserAsync(Context);
        var submission = await Seed.SubmissionAsync(Context, student, assignment);

        Assert.Equal(submission.Id, (await Repo.GetByStudentAndAssignmentAsync(student.Id, assignment.Id))!.Id);
        Assert.Null(await Repo.GetByStudentAndAssignmentAsync(otherStudent.Id, assignment.Id));
    }

    [Fact]
    public async Task GetByAssignmentIdAsync_IncludesStudentAndOrdersByDate()
    {
        var (student, assignment) = await SeedAsync();
        var otherStudent = await Seed.UserAsync(Context);
        var later = await Seed.SubmissionAsync(Context, student, assignment, DateTime.UtcNow);
        var earlier = await Seed.SubmissionAsync(Context, otherStudent, assignment, DateTime.UtcNow.AddHours(-5));

        var result = await Repo.GetByAssignmentIdAsync(assignment.Id);

        Assert.Equal([earlier.Id, later.Id], result.Select(s => s.Id));
        Assert.All(result, s => Assert.NotNull(s.Student));
    }

    [Fact]
    public async Task GetByStudentIdAsync_IncludesAssignmentAndOrdersNewestFirst()
    {
        var (student, assignment) = await SeedAsync();
        var course = await Context.Courses.FindAsync(assignment.CourseId);
        var secondAssignment = await Seed.AssignmentAsync(Context, course!);
        var older = await Seed.SubmissionAsync(Context, student, assignment, DateTime.UtcNow.AddDays(-2));
        var newer = await Seed.SubmissionAsync(Context, student, secondAssignment, DateTime.UtcNow);

        var result = await Repo.GetByStudentIdAsync(student.Id);

        Assert.Equal([newer.Id, older.Id], result.Select(s => s.Id));
        Assert.All(result, s => Assert.NotNull(s.Assignment));
    }

    [Fact]
    public async Task AnyForAssignmentAsync_And_AnyForStudentAsync_ReflectSubmissions()
    {
        var (student, assignment) = await SeedAsync();
        var otherStudent = await Seed.UserAsync(Context);
        await Seed.SubmissionAsync(Context, student, assignment);

        Assert.True(await Repo.AnyForAssignmentAsync(assignment.Id));
        Assert.False(await Repo.AnyForAssignmentAsync(assignment.Id + 1000));
        Assert.True(await Repo.AnyForStudentAsync(student.Id));
        Assert.False(await Repo.AnyForStudentAsync(otherStudent.Id));
    }
}
