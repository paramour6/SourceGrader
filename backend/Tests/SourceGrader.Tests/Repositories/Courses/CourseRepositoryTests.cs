using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Data.Repositories;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Repositories.Courses;

/// <summary>
/// Tests for CourseRepository against the test database.
/// </summary>
public class CourseRepositoryTests(DatabaseFixture fixture) : RepositoryTestBase(fixture)
{
    /// <summary>
    /// Creates the repository under test over the test context.
    /// </summary>
    private CourseRepository Repo => new(Context);

    [Fact]
    public async Task GetByCodeAsync_And_CodeExistsAsync_MatchExactCode()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var course = await Seed.CourseAsync(Context, instructor, "ABC123");

        Assert.Equal(course.Id, (await Repo.GetByCodeAsync("ABC123"))!.Id);
        Assert.Null(await Repo.GetByCodeAsync("ZZZ999"));
        Assert.True(await Repo.CodeExistsAsync("ABC123"));
        Assert.False(await Repo.CodeExistsAsync("ZZZ999"));
    }

    [Fact]
    public async Task GetByInstructorIdAsync_ReturnsOnlyThatInstructorsCourses()
    {
        var mine = await Seed.UserAsync(Context, UserRole.Instructor);
        var other = await Seed.UserAsync(Context, UserRole.Instructor);
        var course = await Seed.CourseAsync(Context, mine);
        await Seed.CourseAsync(Context, other);

        var result = await Repo.GetByInstructorIdAsync(mine.Id);

        Assert.Equal(course.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task GetByStudentIdAsync_And_GetStudentsAsync_FollowEnrollments()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var student = await Seed.UserAsync(Context);
        var otherStudent = await Seed.UserAsync(Context);
        var joined = await Seed.CourseAsync(Context, instructor);
        await Seed.CourseAsync(Context, instructor);
        await Seed.EnrollAsync(Context, joined, student);
        await Seed.EnrollAsync(Context, joined, otherStudent);

        Assert.Equal(joined.Id, Assert.Single(await Repo.GetByStudentIdAsync(student.Id)).Id);
        Assert.Equal(2, (await Repo.GetStudentsAsync(joined.Id)).Count);
        Assert.Empty(await Repo.GetStudentsAsync(joined.Id + 1000));
    }

    [Fact]
    public async Task CourseQueries_IncludeInstructor()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var student = await Seed.UserAsync(Context);
        var course = await Seed.CourseAsync(Context, instructor);
        await Seed.EnrollAsync(Context, course, student);

        Assert.Equal(instructor.Id, (await Repo.GetWithInstructorAsync(course.Id))!.Instructor.Id);
        Assert.Null(await Repo.GetWithInstructorAsync(course.Id + 1000));
        Assert.Equal(instructor.Id, Assert.Single(await Repo.GetByInstructorIdAsync(instructor.Id)).Instructor.Id);
        Assert.Equal(instructor.Id, Assert.Single(await Repo.GetByStudentIdAsync(student.Id)).Instructor.Id);
    }

    [Fact]
    public async Task IsEnrolledAsync_ReflectsEnrollment()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var student = await Seed.UserAsync(Context);
        var course = await Seed.CourseAsync(Context, instructor);
        await Seed.EnrollAsync(Context, course, student);

        Assert.True(await Repo.IsEnrolledAsync(course.Id, student.Id));
        Assert.False(await Repo.IsEnrolledAsync(course.Id, student.Id + 1000));
    }

    [Fact]
    public async Task EnrollStudent_PersistsOnlyAfterSave()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var student = await Seed.UserAsync(Context);
        var course = await Seed.CourseAsync(Context, instructor);

        var enrollment = Repo.EnrollStudent(course.Id, student.Id);
        Assert.Empty(await NewContext().StudentCourses.ToListAsync());

        await Context.SaveChangesAsync();
        Assert.True(enrollment.Id > 0);
        Assert.Single(await NewContext().StudentCourses.ToListAsync());
    }

    [Fact]
    public async Task UnenrollStudentAsync_RemovesEnrollment_AndReportsMissing()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var student = await Seed.UserAsync(Context);
        var course = await Seed.CourseAsync(Context, instructor);
        await Seed.EnrollAsync(Context, course, student);

        Assert.True(await Repo.UnenrollStudentAsync(course.Id, student.Id));
        await Context.SaveChangesAsync();
        Assert.Empty(await NewContext().StudentCourses.ToListAsync());

        Assert.False(await Repo.UnenrollStudentAsync(course.Id, student.Id));
    }

    [Fact]
    public async Task Remove_CascadesEnrollments()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var student = await Seed.UserAsync(Context);
        var course = await Seed.CourseAsync(Context, instructor);
        await Seed.EnrollAsync(Context, course, student);

        Repo.Remove(course);
        await Context.SaveChangesAsync();

        Assert.Empty(await NewContext().StudentCourses.ToListAsync());
    }
}
