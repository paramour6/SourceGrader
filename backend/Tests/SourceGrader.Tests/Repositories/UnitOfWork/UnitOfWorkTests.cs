using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;
using Uow = SourceGrader.Data.Repositories.UnitOfWork;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Repositories.UnitOfWork;

/// <summary>
/// Tests for UnitOfWork against the test database.
/// </summary>
public class UnitOfWorkTests(DatabaseFixture fixture) : RepositoryTestBase(fixture)
{
    [Fact]
    public async Task Repositories_ShareTheUnitOfWorksContext_SoOneSavePersistsAll()
    {
        var uow = new Uow(Context);
        uow.Users.Add(Make.User(UserRole.Instructor));
        uow.Users.Add(Make.User());

        var saved = await uow.SaveChangesAsync();

        Assert.Equal(2, saved);
        Assert.Equal(2, await NewContext().Users.CountAsync());
    }

    [Fact]
    public async Task SaveChangesAsync_TranslatesUniqueViolation()
    {
        await Seed.UserAsync(Context, username: "taken");
        var uow = new Uow(Context);
        uow.Users.Add(Make.User(username: "taken"));

        var ex = await Assert.ThrowsAsync<UniqueConstraintViolationException>(() => uow.SaveChangesAsync());

        Assert.Contains("Username", ex.ConstraintName);
    }

    [Fact]
    public async Task SaveChangesAsync_DoesNotTranslateOtherDatabaseErrors()
    {
        var uow = new Uow(Context);
        uow.Users.Add(Make.User());
        uow.Courses.Add(Make.Course(instructorId: 9999));

        await Assert.ThrowsAsync<DbUpdateException>(() => uow.SaveChangesAsync());
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_CommitsAndReturnsResult()
    {
        var uow = new Uow(Context);

        var result = await uow.ExecuteInTransactionAsync(async ct =>
        {
            uow.Users.Add(Make.User());
            await uow.SaveChangesAsync(ct);
            return 42;
        });

        Assert.Equal(42, result);
        Assert.Single(await NewContext().Users.ToListAsync());
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_RollsBackEverythingWhenActionThrows()
    {
        var uow = new Uow(Context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.ExecuteInTransactionAsync(async ct =>
        {
            uow.Users.Add(Make.User());
            await uow.SaveChangesAsync(ct);
            uow.Users.Add(Make.User());
            await uow.SaveChangesAsync(ct);
            throw new InvalidOperationException("boom");
        }));

        Assert.Empty(await NewContext().Users.ToListAsync());
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_NonGenericOverloadCommits()
    {
        var uow = new Uow(Context);

        await uow.ExecuteInTransactionAsync(async ct =>
        {
            uow.Users.Add(Make.User());
            await uow.SaveChangesAsync(ct);
        });

        Assert.Single(await NewContext().Users.ToListAsync());
    }
}
