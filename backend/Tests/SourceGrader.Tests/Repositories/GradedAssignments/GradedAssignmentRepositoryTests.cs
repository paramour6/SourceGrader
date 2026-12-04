using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Data.Repositories;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Repositories.GradedAssignments;

/// <summary>
/// Tests for GradedAssignmentRepository against the test database.
/// </summary>
public class GradedAssignmentRepositoryTests(DatabaseFixture fixture) : RepositoryTestBase(fixture)
{
    /// <summary>
    /// Creates the repository under test over the test context.
    /// </summary>
    private GradedAssignmentRepository Repo => new(Context);

    /// <summary>
    /// The seeded entities needed to grade a submission.
    /// </summary>
    private record Setup(User Student, Assignment Assignment, Submission Submission, Rubric Rubric);

    /// <summary>
    /// Seeds a course, rubric, assignment and a student's submission.
    /// </summary>
    private async Task<Setup> SeedAsync(int criteriaCount = 2)
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var course = await Seed.CourseAsync(Context, instructor);
        var rubric = await Seed.RubricAsync(Context, criteriaCount);
        var assignment = await Seed.AssignmentAsync(Context, course, rubric: rubric);
        var student = await Seed.UserAsync(Context);
        var submission = await Seed.SubmissionAsync(Context, student, assignment);
        return new Setup(student, assignment, submission, rubric);
    }

    /// <summary>
    /// Mirrors the grading flow: criteria first, then the grade, then the links, saving between steps.
    /// </summary>
    private async Task<GradedAssignment> GradeAsync(Setup setup)
    {
        var graded = setup.Rubric.Criteria
            .Select(c => new GradedCriteria { RubricCriteriaId = c.Id, PointsReceived = 7 })
            .ToList();
        Repo.AddGradedCriteria(graded);
        await Context.SaveChangesAsync();

        var grade = new GradedAssignment { SubmissionId = setup.Submission.Id, Date = DateTime.UtcNow, TotalPointsReceived = graded.Sum(g => g.PointsReceived) };
        Repo.Add(grade);
        await Context.SaveChangesAsync();

        foreach (var criteria in graded)
        {
            Repo.LinkCriteria(grade.Id, criteria.Id);
        }

        await Context.SaveChangesAsync();
        return grade;
    }

    [Fact]
    public async Task GradingFlow_PersistsCriteriaGradeAndLinks_AndGetBySubmissionIdLoadsThem()
    {
        var setup = await SeedAsync();
        await GradeAsync(setup);
        Context.ChangeTracker.Clear();

        var result = await Repo.GetBySubmissionIdAsync(setup.Submission.Id);

        Assert.Equal(14, result!.TotalPointsReceived);
        Assert.Equal(2, result.GradedAssignmentCriterias.Count);
        Assert.All(result.GradedAssignmentCriterias, l => Assert.NotNull(l.GradedCriteria.RubricCriteria));
    }

    [Fact]
    public async Task GetBySubmissionIdAsync_ReturnsNullWhenUngraded()
    {
        var setup = await SeedAsync();

        Assert.Null(await Repo.GetBySubmissionIdAsync(setup.Submission.Id));
    }

    [Fact]
    public async Task GetByAssignmentIdAsync_And_GetByStudentIdAsync_FilterThroughSubmission()
    {
        var setup = await SeedAsync();
        var otherSetup = await SeedAsync();
        var grade = await GradeAsync(setup);
        await GradeAsync(otherSetup);

        var byAssignment = await Repo.GetByAssignmentIdAsync(setup.Assignment.Id);
        var byStudent = await Repo.GetByStudentIdAsync(setup.Student.Id);

        Assert.Equal(grade.Id, Assert.Single(byAssignment).Id);
        Assert.Equal(grade.Id, Assert.Single(byStudent).Id);
        Assert.NotNull(byStudent[0].Submission);
    }

    [Fact]
    public async Task RemoveGradeAsync_RemovesGradeLinksAndGradedCriteria_ButKeepsRubric()
    {
        var setup = await SeedAsync();
        var grade = await GradeAsync(setup);

        await Repo.RemoveGradeAsync(grade);
        await Context.SaveChangesAsync();

        var db = NewContext();
        Assert.Empty(await db.GradedAssignments.ToListAsync());
        Assert.Empty(await db.GradedAssignmentCriterias.ToListAsync());
        Assert.Empty(await db.GradedCriterias.ToListAsync());
        Assert.Equal(2, await db.RubricCriterias.CountAsync());
    }
}
