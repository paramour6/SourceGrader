using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Data.Repositories;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Repositories.Rubrics;

/// <summary>
/// Tests for RubricRepository against the test database.
/// </summary>
public class RubricRepositoryTests(DatabaseFixture fixture) : RepositoryTestBase(fixture)
{
    /// <summary>
    /// Creates the repository under test over the test context.
    /// </summary>
    private RubricRepository Repo => new(Context);

    [Fact]
    public async Task GetWithCriteriaAsync_LoadsCriteria_OrNullWhenMissing()
    {
        var rubric = await Seed.RubricAsync(Context, criteriaCount: 3);
        Context.ChangeTracker.Clear();

        Assert.Equal(3, (await Repo.GetWithCriteriaAsync(rubric.Id))!.Criteria.Count);
        Assert.Null(await Repo.GetWithCriteriaAsync(rubric.Id + 1000));
    }

    [Fact]
    public async Task GetCriteriaByIdAsync_ReturnsCriteria_OrNullWhenMissing()
    {
        var rubric = await Seed.RubricAsync(Context, criteriaCount: 1);
        var criteriaId = rubric.Criteria.Single().Id;

        Assert.Equal(criteriaId, (await Repo.GetCriteriaByIdAsync(criteriaId))!.Id);
        Assert.Null(await Repo.GetCriteriaByIdAsync(criteriaId + 1000));
    }

    [Fact]
    public async Task AddUpdateAndRemoveCriteria_PersistAfterSave()
    {
        var rubric = await Seed.RubricAsync(Context);
        var criteria = new RubricCriteria { RubricId = rubric.Id, Name = "Style", PointsWorth = 5 };

        Repo.AddCriteria(criteria);
        await Context.SaveChangesAsync();
        Assert.Single(await NewContext().RubricCriterias.ToListAsync());

        criteria.PointsWorth = 8;
        Repo.UpdateCriteria(criteria);
        await Context.SaveChangesAsync();
        Assert.Equal(8, (await NewContext().RubricCriterias.SingleAsync()).PointsWorth);

        Repo.RemoveCriteria(criteria);
        await Context.SaveChangesAsync();
        Assert.Empty(await NewContext().RubricCriterias.ToListAsync());
    }

    [Fact]
    public async Task Remove_CascadesCriteria()
    {
        var rubric = await Seed.RubricAsync(Context, criteriaCount: 2);

        Repo.Remove(rubric);
        await Context.SaveChangesAsync();

        Assert.Empty(await NewContext().RubricCriterias.ToListAsync());
    }
}
