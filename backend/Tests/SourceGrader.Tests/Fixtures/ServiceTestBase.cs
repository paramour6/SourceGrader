using Microsoft.Extensions.Logging;
using Moq;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Tests.Fixtures;

/// <summary>
/// Base for service tests: a mocked IUnitOfWork with mocked repositories, so no database is involved.
/// </summary>
public abstract class ServiceTestBase
{
    // Moq expression trees cannot use optional arguments, so every call passes this matcher.
    protected static CancellationToken Ct => It.IsAny<CancellationToken>();

    protected Mock<IUnitOfWork> UnitOfWork { get; } = new();
    protected Mock<IUserRepository> Users { get; } = new();
    protected Mock<ICourseRepository> Courses { get; } = new();
    protected Mock<IAssignmentRepository> Assignments { get; } = new();
    protected Mock<ISubmissionRepository> Submissions { get; } = new();
    protected Mock<IRubricRepository> Rubrics { get; } = new();
    protected Mock<IMessageRepository> Messages { get; } = new();
    protected Mock<IFeedbackRepository> Feedbacks { get; } = new();
    protected Mock<IGradedAssignmentRepository> GradedAssignments { get; } = new();

    /// <summary>
    /// Wires the mocked repositories into the mocked unit of work.
    /// </summary>
    protected ServiceTestBase()
    {
        UnitOfWork.SetupGet(u => u.Users).Returns(Users.Object);
        UnitOfWork.SetupGet(u => u.Courses).Returns(Courses.Object);
        UnitOfWork.SetupGet(u => u.Assignments).Returns(Assignments.Object);
        UnitOfWork.SetupGet(u => u.Submissions).Returns(Submissions.Object);
        UnitOfWork.SetupGet(u => u.Rubrics).Returns(Rubrics.Object);
        UnitOfWork.SetupGet(u => u.Messages).Returns(Messages.Object);
        UnitOfWork.SetupGet(u => u.Feedbacks).Returns(Feedbacks.Object);
        UnitOfWork.SetupGet(u => u.GradedAssignments).Returns(GradedAssignments.Object);
    }

    /// <summary>
    /// Verifies SaveChangesAsync was called the given number of times.
    /// </summary>
    protected void VerifySaved(Times times)
        => UnitOfWork.Verify(u => u.SaveChangesAsync(Ct), times);

    /// <summary>
    /// Makes SaveChangesAsync throw a unique constraint violation.
    /// </summary>
    protected void SetupSaveThrowsUniqueViolation()
        => UnitOfWork.Setup(u => u.SaveChangesAsync(Ct))
            .ThrowsAsync(new UniqueConstraintViolationException("IX_Test", new Exception()));

    /// <summary>
    /// Verifies the logger wrote exactly one entry at the given level.
    /// </summary>
    protected static void VerifyLogged<T>(Mock<ILogger<T>> logger, LogLevel level)
        => logger.Verify(l => l.Log(
            level,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception?>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
}
