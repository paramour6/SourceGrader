using SourceGrader.Core.Entities;
using SourceGrader.Data.Repositories;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Repositories.Assignments;

/// <summary>
/// Tests for AssignmentRepository against the test database.
/// </summary>
public class AssignmentRepositoryTests(DatabaseFixture fixture) : RepositoryTestBase(fixture)
{
    /// <summary>
    /// Creates the repository under test over the test context.
    /// </summary>
    private AssignmentRepository Repo => new(Context);

    /// <summary>
    /// Seeds a course owned by the given or a new instructor.
    /// </summary>
    private async Task<Course> SeedCourseAsync(User? instructor = null)
        => await Seed.CourseAsync(Context, instructor ?? await Seed.UserAsync(Context, UserRole.Instructor));

    [Fact]
    public async Task GetWithRubricAsync_LoadsCourseRubricAndCriteria()
    {
        var course = await SeedCourseAsync();
        var rubric = await Seed.RubricAsync(Context, criteriaCount: 2);
        var assignment = await Seed.AssignmentAsync(Context, course, rubric: rubric);
        Context.ChangeTracker.Clear();

        var result = await Repo.GetWithRubricAsync(assignment.Id);

        Assert.Equal(course.Id, result!.Course.Id);
        Assert.Equal(2, result.Rubric!.Criteria.Count);
    }

    [Fact]
    public async Task GetWithRubricAsync_ReturnsNullWhenMissing_AndAllowsNoRubric()
    {
        var assignment = await Seed.AssignmentAsync(Context, await SeedCourseAsync());
        Context.ChangeTracker.Clear();

        Assert.Null((await Repo.GetWithRubricAsync(assignment.Id))!.Rubric);
        Assert.Null(await Repo.GetWithRubricAsync(assignment.Id + 1000));
    }

    [Fact]
    public async Task GetByCourseIdAsync_ReturnsCourseAssignmentsOrderedByEndDate()
    {
        var course = await SeedCourseAsync();
        var later = await Seed.AssignmentAsync(Context, course, DateTime.UtcNow.AddDays(10));
        var sooner = await Seed.AssignmentAsync(Context, course, DateTime.UtcNow.AddDays(2));
        await Seed.AssignmentAsync(Context, await SeedCourseAsync());

        var result = await Repo.GetByCourseIdAsync(course.Id);

        Assert.Equal([sooner.Id, later.Id], result.Select(a => a.Id));
    }

    [Fact]
    public async Task GetByStudentIdAsync_ReturnsAssignmentsOfEnrolledCoursesOnly()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var student = await Seed.UserAsync(Context);
        var joined = await SeedCourseAsync(instructor);
        var notJoined = await SeedCourseAsync(instructor);
        var assignment = await Seed.AssignmentAsync(Context, joined);
        await Seed.AssignmentAsync(Context, notJoined);
        await Seed.EnrollAsync(Context, joined, student);

        var result = await Repo.GetByStudentIdAsync(student.Id);

        Assert.Equal(assignment.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task GetEndedAsync_ReturnsOnlyEndedAssignments_FilteredByCourseAndInstructor()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var course = await SeedCourseAsync(instructor);
        var otherCourse = await SeedCourseAsync(instructor);
        var foreignCourse = await SeedCourseAsync();
        var ended = await Seed.AssignmentAsync(Context, course, DateTime.UtcNow.AddDays(-1));
        var endedElsewhere = await Seed.AssignmentAsync(Context, otherCourse, DateTime.UtcNow.AddDays(-2));
        await Seed.AssignmentAsync(Context, foreignCourse, DateTime.UtcNow.AddDays(-3));
        await Seed.AssignmentAsync(Context, course, DateTime.UtcNow.AddDays(5));

        var all = await Repo.GetEndedAsync();
        var forCourse = await Repo.GetEndedAsync(courseId: course.Id);
        var forInstructor = await Repo.GetEndedAsync(instructorId: instructor.Id);

        Assert.Equal(3, all.Count);
        Assert.Equal(ended.Id, Assert.Single(forCourse).Id);
        Assert.Equal([endedElsewhere.Id, ended.Id], forInstructor.Select(a => a.Id));
    }

    [Fact]
    public async Task IsRubricInUseAsync_DetectsOtherAssignmentsUsingTheRubric()
    {
        var course = await SeedCourseAsync();
        var rubric = await Seed.RubricAsync(Context);
        var assignment = await Seed.AssignmentAsync(Context, course, rubric: rubric);

        Assert.True(await Repo.IsRubricInUseAsync(rubric.Id));
        Assert.False(await Repo.IsRubricInUseAsync(rubric.Id, excludeAssignmentId: assignment.Id));
        Assert.False(await Repo.IsRubricInUseAsync(rubric.Id + 1000));
    }
}
