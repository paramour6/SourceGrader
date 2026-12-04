using Microsoft.Extensions.Logging;
using Moq;
using SourceGrader.Api.Services;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Services.Grading;

/// <summary>
/// Unit tests for GradingService, FeedbackService, and RubricService using a mocked unit of work.
/// </summary>
public class GradingServiceTests : ServiceTestBase
{
    private const int InstructorId = 1;
    private const int SubmissionId = 9;

    private static readonly DateTime Now = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// A time provider that always returns the same UTC time.
    /// </summary>
    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow);
    }

    private readonly GradingService _grading;
    private readonly FeedbackService _feedback;
    private readonly RubricService _rubrics;
    private readonly Rubric _rubric = new()
    {
        Id = 4,
        PointsTotal = 15,
        Criteria = [new RubricCriteria { Id = 1, Name = "Clean", PointsWorth = 5 }, new RubricCriteria { Id = 2, Name = "Works", PointsWorth = 10 }],
    };

    /// <summary>
    /// Creates the services under test and a submission in an instructor's course with a rubric.
    /// </summary>
    public GradingServiceTests()
    {
        _grading = new GradingService(UnitOfWork.Object, new FixedTimeProvider(Now), new Mock<ILogger<GradingService>>().Object);
        _feedback = new FeedbackService(UnitOfWork.Object);
        _rubrics = new RubricService(UnitOfWork.Object, new Mock<ILogger<RubricService>>().Object);

        var assignment = Make.Assignment(10, rubricId: 4);
        assignment.Course = Make.Course(InstructorId);
        var submission = new Submission
        {
            Id = SubmissionId,
            StudentId = 2,
            Assignment = assignment,
            Files = [new SubmissionFile { Id = 1, Path = "a.py", BlobName = "blob/a.py" }],
        };
        Submissions.Setup(r => r.GetWithDetailsAsync(SubmissionId, Ct)).ReturnsAsync(submission);
        Rubrics.Setup(r => r.GetWithCriteriaAsync(4, Ct)).ReturnsAsync(_rubric);
        UnitOfWork.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), Ct))
            .Returns((Func<CancellationToken, Task> action, CancellationToken ct) => action(ct));
    }

    [Fact]
    public async Task GradeSubmissionAsync_InsertsCriteriaThenGradeThenLinks()
    {
        var gradedCriteria = new List<GradedCriteria>();
        GradedAssignments.Setup(r => r.AddGradedCriteria(It.IsAny<IEnumerable<GradedCriteria>>()))
            .Callback((IEnumerable<GradedCriteria> c) =>
            {
                gradedCriteria.AddRange(c);
                foreach (var item in gradedCriteria) item.Id = item.RubricCriteriaId * 100;
            });
        GradedAssignment? added = null;
        GradedAssignments.Setup(r => r.Add(It.IsAny<GradedAssignment>())).Callback((GradedAssignment g) => { g.Id = 50; added = g; });

        await _grading.GradeSubmissionAsync(InstructorId, SubmissionId, [new CriteriaScore(1, 4, " nice "), new CriteriaScore(2, 10, null)]);

        Assert.Equal(14, added!.TotalPointsReceived);
        Assert.Equal(Now, added.Date);
        Assert.Equal("nice", gradedCriteria.Single(c => c.RubricCriteriaId == 1).Message);
        GradedAssignments.Verify(r => r.LinkCriteria(50, 100), Times.Once);
        GradedAssignments.Verify(r => r.LinkCriteria(50, 200), Times.Once);
        VerifySaved(Times.Exactly(2));
    }

    [Fact]
    public async Task GradeSubmissionAsync_Regrade_RemovesTheEarlierGrade()
    {
        var existing = new GradedAssignment { Id = 3, SubmissionId = SubmissionId };
        GradedAssignments.Setup(r => r.GetBySubmissionIdAsync(SubmissionId, Ct)).ReturnsAsync(existing);

        await _grading.GradeSubmissionAsync(InstructorId, SubmissionId, [new CriteriaScore(1, 5, null), new CriteriaScore(2, 0, null)]);

        GradedAssignments.Verify(r => r.RemoveGradeAsync(existing, Ct), Times.Once);
    }

    [Theory]
    [InlineData(6, 10)]
    [InlineData(-1, 10)]
    public async Task GradeSubmissionAsync_PointsOutsideTheCriteriaRange_Throws(int clean, int works)
    {
        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            _grading.GradeSubmissionAsync(InstructorId, SubmissionId, [new CriteriaScore(1, clean, null), new CriteriaScore(2, works, null)]));
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task GradeSubmissionAsync_MissingDuplicateOrUnknownCriteria_Throws()
    {
        await Assert.ThrowsAsync<InvalidRequestException>(() => _grading.GradeSubmissionAsync(InstructorId, SubmissionId, [new CriteriaScore(1, 1, null)]));
        await Assert.ThrowsAsync<InvalidRequestException>(() => _grading.GradeSubmissionAsync(InstructorId, SubmissionId, [new CriteriaScore(1, 1, null), new CriteriaScore(1, 1, null), new CriteriaScore(2, 1, null)]));
        await Assert.ThrowsAsync<InvalidRequestException>(() => _grading.GradeSubmissionAsync(InstructorId, SubmissionId, [new CriteriaScore(1, 1, null), new CriteriaScore(99, 1, null)]));
    }

    [Fact]
    public async Task GradeSubmissionAsync_OtherInstructor_Throws()
        => await Assert.ThrowsAsync<ForbiddenException>(() => _grading.GradeSubmissionAsync(77, SubmissionId, [new CriteriaScore(1, 1, null), new CriteriaScore(2, 1, null)]));

    [Fact]
    public async Task GradeSubmissionAsync_AssignmentWithoutRubric_Throws()
    {
        var assignment = Make.Assignment(10);
        assignment.Course = Make.Course(InstructorId);
        Submissions.Setup(r => r.GetWithDetailsAsync(SubmissionId, Ct)).ReturnsAsync(new Submission { Id = SubmissionId, Assignment = assignment });

        await Assert.ThrowsAsync<InvalidRequestException>(() => _grading.GradeSubmissionAsync(InstructorId, SubmissionId, []));
    }

    [Fact]
    public async Task AddFeedbackAsync_StoresValidLineAndCharacterRanges()
    {
        Feedback? added = null;
        Feedbacks.Setup(r => r.AddForSubmission(It.IsAny<Feedback>(), SubmissionId)).Callback((Feedback f, int _) => added = f);

        await _feedback.AddAsync(InstructorId, SubmissionId, new FeedbackInput("blob/a.py", 3, null, 5, null, "  hmm "));

        Assert.Equal((3, 3, 5, 5, "hmm", false), (added!.LineStart, added.LineEnd, added.ColumnStart, added.ColumnEnd, added.Message, added.FromStudent));
    }

    [Theory]
    [InlineData("blob/other.py", 1, 1, null, null, "msg")]
    [InlineData("blob/a.py", 0, null, null, null, "msg")]
    [InlineData("blob/a.py", 5, 2, null, null, "msg")]
    [InlineData("blob/a.py", 2, 3, 1, 2, "msg")]
    [InlineData("blob/a.py", 2, 2, 4, 3, "msg")]
    [InlineData("blob/a.py", null, null, 1, 1, "msg")]
    [InlineData("blob/a.py", 1, 1, null, null, "  ")]
    public async Task AddFeedbackAsync_InvalidInput_Throws(string file, int? lineStart, int? lineEnd, int? columnStart, int? columnEnd, string message)
    {
        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            _feedback.AddAsync(InstructorId, SubmissionId, new FeedbackInput(file, lineStart, lineEnd, columnStart, columnEnd, message)));
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task AddFeedbackAsync_NotTheInstructor_Throws()
        => await Assert.ThrowsAsync<ForbiddenException>(() => _feedback.AddAsync(2, SubmissionId, new FeedbackInput("blob/a.py", 1, 1, null, null, "msg")));

    [Fact]
    public async Task CreateRubricAsync_TotalsPointsAndAttachesToTheAssignment()
    {
        var assignment = Make.Assignment(10);
        assignment.Course = Make.Course(InstructorId);
        Assignments.Setup(r => r.GetWithRubricAsync(20, Ct)).ReturnsAsync(assignment);

        var rubric = await _rubrics.CreateForAssignmentAsync(InstructorId, 20,
            [new RubricCriteria { Name = " Clean ", Description = " ", PointsWorth = 5 }, new RubricCriteria { Name = "Works", PointsWorth = 10 }]);

        Assert.Equal(15, rubric.PointsTotal);
        Assert.Equal("Clean", rubric.Criteria.First().Name);
        Assert.Null(rubric.Criteria.First().Description);
        Assert.Same(rubric, assignment.Rubric);
        Rubrics.Verify(r => r.Add(rubric), Times.Once);
    }

    [Fact]
    public async Task CreateRubricAsync_InvalidOrDuplicateRubric_Throws()
    {
        var assignment = Make.Assignment(10);
        assignment.Course = Make.Course(InstructorId);
        Assignments.Setup(r => r.GetWithRubricAsync(20, Ct)).ReturnsAsync(assignment);

        await Assert.ThrowsAsync<InvalidRequestException>(() => _rubrics.CreateForAssignmentAsync(InstructorId, 20, []));
        await Assert.ThrowsAsync<InvalidRequestException>(() => _rubrics.CreateForAssignmentAsync(InstructorId, 20, [new RubricCriteria { Name = "x", PointsWorth = 0 }]));
        await Assert.ThrowsAsync<InvalidRequestException>(() => _rubrics.CreateForAssignmentAsync(InstructorId, 20, [new RubricCriteria { Name = " ", PointsWorth = 5 }]));
        await Assert.ThrowsAsync<ForbiddenException>(() => _rubrics.CreateForAssignmentAsync(77, 20, [new RubricCriteria { Name = "x", PointsWorth = 5 }]));

        assignment.Rubric = _rubric;
        await Assert.ThrowsAsync<ConflictException>(() => _rubrics.CreateForAssignmentAsync(InstructorId, 20, [new RubricCriteria { Name = "x", PointsWorth = 5 }]));
    }
}
