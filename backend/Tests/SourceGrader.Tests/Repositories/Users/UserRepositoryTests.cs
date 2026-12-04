using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Data.Repositories;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Repositories.Users;

// Also covers the shared Repository<T> base behavior (get, add, update, remove, exists).
/// <summary>
/// Tests for UserRepository against the test database.
/// </summary>
public class UserRepositoryTests(DatabaseFixture fixture) : RepositoryTestBase(fixture)
{
    /// <summary>
    /// Creates the repository under test over the test context.
    /// </summary>
    private UserRepository Repo => new(Context);

    [Fact]
    public async Task Add_PersistsOnlyAfterSave()
    {
        var user = Make.User();

        Repo.Add(user);
        Assert.Empty(await NewContext().Users.ToListAsync());

        await Context.SaveChangesAsync();
        Assert.Single(await NewContext().Users.ToListAsync());
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsUser_OrNullWhenMissing()
    {
        var user = await Seed.UserAsync(Context);

        Assert.Equal(user.Username, (await Repo.GetByIdAsync(user.Id))!.Username);
        Assert.Null(await Repo.GetByIdAsync(user.Id + 1000));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllUsers()
    {
        await Seed.UserAsync(Context);
        await Seed.UserAsync(Context, UserRole.Instructor);

        Assert.Equal(2, (await Repo.GetAllAsync()).Count);
    }

    [Fact]
    public async Task ExistsAsync_ReflectsPresence()
    {
        var user = await Seed.UserAsync(Context);

        Assert.True(await Repo.ExistsAsync(user.Id));
        Assert.False(await Repo.ExistsAsync(user.Id + 1000));
    }

    [Fact]
    public async Task Update_PersistsChangesOnDetachedEntity()
    {
        var user = await Seed.UserAsync(Context);
        await using var other = NewContext();
        var detached = await other.Users.FindAsync(user.Id);
        detached!.FirstName = "Changed";
        Context.ChangeTracker.Clear();

        new UserRepository(Context).Update(detached);
        await Context.SaveChangesAsync();

        Assert.Equal("Changed", (await NewContext().Users.FindAsync(user.Id))!.FirstName);
    }

    [Fact]
    public async Task Remove_DeletesUserAfterSave()
    {
        var user = await Seed.UserAsync(Context);

        Repo.Remove(user);
        await Context.SaveChangesAsync();

        Assert.Empty(await NewContext().Users.ToListAsync());
    }

    [Fact]
    public async Task GetByUsernameAsync_FindsExactMatchOnly()
    {
        var user = await Seed.UserAsync(Context, username: "alice");

        Assert.Equal(user.Id, (await Repo.GetByUsernameAsync("alice"))!.Id);
        Assert.Null(await Repo.GetByUsernameAsync("bob"));
    }

    [Fact]
    public async Task GetByEmailAsync_FindsExactMatchOnly()
    {
        var user = await Seed.UserAsync(Context);

        Assert.Equal(user.Id, (await Repo.GetByEmailAsync(user.EmailAddress))!.Id);
        Assert.Null(await Repo.GetByEmailAsync("nobody@example.com"));
    }

    [Fact]
    public async Task GetByRoleAsync_ReturnsOnlyMatchingRole()
    {
        await Seed.UserAsync(Context, UserRole.Student);
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);

        var result = await Repo.GetByRoleAsync(UserRole.Instructor);

        Assert.Equal(instructor.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task UsernameAndEmailExistsAsync_ReflectPresence()
    {
        var user = await Seed.UserAsync(Context, username: "alice");

        Assert.True(await Repo.UsernameExistsAsync("alice"));
        Assert.False(await Repo.UsernameExistsAsync("bob"));
        Assert.True(await Repo.EmailExistsAsync(user.EmailAddress));
        Assert.False(await Repo.EmailExistsAsync("nobody@example.com"));
    }
}
