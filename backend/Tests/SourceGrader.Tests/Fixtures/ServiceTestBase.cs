using Microsoft.Extensions.Logging;
using Moq;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Tests.Fixtures;

/// <summary>
/// Base for service tests: a mocked <see cref="IUnitOfWork"/> with mocked repositories, so no database is involved.
/// </summary>
public abstract class ServiceTestBase
{
    protected Mock<IUnitOfWork> UnitOfWork { get; } = new();
    protected Mock<IUserRepository> Users { get; } = new();
    protected Mock<ICourseRepository> Courses { get; } = new();
    protected Mock<IAssignmentRepository> Assignments { get; } = new();
    protected Mock<ISubmissionRepository> Submissions { get; } = new();
    protected Mock<IRubricRepository> Rubrics { get; } = new();

    protected ServiceTestBase()
    {
        UnitOfWork.SetupGet(u => u.Users).Returns(Users.Object);
        UnitOfWork.SetupGet(u => u.Courses).Returns(Courses.Object);
        UnitOfWork.SetupGet(u => u.Assignments).Returns(Assignments.Object);
        UnitOfWork.SetupGet(u => u.Submissions).Returns(Submissions.Object);
        UnitOfWork.SetupGet(u => u.Rubrics).Returns(Rubrics.Object);
    }

    // Moq expression trees cannot use optional arguments, so every call passes this matcher.
    protected static CancellationToken Ct => It.IsAny<CancellationToken>();

    protected void VerifySaved(Times times)
        => UnitOfWork.Verify(u => u.SaveChangesAsync(Ct), times);

    protected void SetupSaveThrowsUniqueViolation()
        => UnitOfWork.Setup(u => u.SaveChangesAsync(Ct))
            .ThrowsAsync(new UniqueConstraintViolationException("IX_Test", new Exception()));

    protected static void VerifyLogged<T>(Mock<ILogger<T>> logger, LogLevel level)
        => logger.Verify(l => l.Log(
            level,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception?>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
}
