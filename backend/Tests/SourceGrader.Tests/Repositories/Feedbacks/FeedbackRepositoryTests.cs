using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Data.Repositories;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Repositories.Feedbacks;

public class FeedbackRepositoryTests(DatabaseFixture fixture) : RepositoryTestBase(fixture)
{
    private FeedbackRepository Repo => new(Context);

    private async Task<Submission> SeedSubmissionAsync()
    {
        var instructor = await Seed.UserAsync(Context, UserRole.Instructor);
        var course = await Seed.CourseAsync(Context, instructor);
        var assignment = await Seed.AssignmentAsync(Context, course);
        return await Seed.SubmissionAsync(Context, await Seed.UserAsync(Context), assignment);
    }

    private static Feedback Feedback(string fileUrl, int? lineStart = null)
        => new() { FileUrl = fileUrl, LineStart = lineStart, LineEnd = lineStart, Message = "Comment" };

    [Fact]
    public async Task AddForSubmission_CreatesFeedbackAndLinkTogether()
    {
        var submission = await SeedSubmissionAsync();

        Repo.AddForSubmission(Feedback("a.cs", 3), submission.Id);
        await Context.SaveChangesAsync();

        var link = await NewContext().SubmissionFeedbacks.SingleAsync();
        Assert.Equal(submission.Id, link.SubmissionId);
        Assert.Single(await NewContext().Feedbacks.ToListAsync());
    }

    [Fact]
    public async Task GetBySubmissionIdAsync_ReturnsOnlyThatSubmissionsFeedbackOrderedByFileThenLine()
    {
        var submission = await SeedSubmissionAsync();
        var other = await SeedSubmissionAsync();
        Repo.AddForSubmission(Feedback("b.cs", 1), submission.Id);
        Repo.AddForSubmission(Feedback("a.cs", 9), submission.Id);
        Repo.AddForSubmission(Feedback("a.cs", 2), submission.Id);
        Repo.AddForSubmission(Feedback("a.cs", 1), other.Id);
        await Context.SaveChangesAsync();

        var result = await Repo.GetBySubmissionIdAsync(submission.Id);

        Assert.Equal([("a.cs", 2), ("a.cs", 9), ("b.cs", 1)], result.Select(f => (f.FileUrl, f.LineStart!.Value)));
    }

    [Fact]
    public async Task GetBySubmissionAndFileAsync_FiltersByFile_OrderedByLine()
    {
        var submission = await SeedSubmissionAsync();
        Repo.AddForSubmission(Feedback("a.cs", 5), submission.Id);
        Repo.AddForSubmission(Feedback("a.cs"), submission.Id);
        Repo.AddForSubmission(Feedback("b.cs", 1), submission.Id);
        await Context.SaveChangesAsync();

        var result = await Repo.GetBySubmissionAndFileAsync(submission.Id, "a.cs");

        // PostgreSQL sorts NULLs last in ascending order.
        Assert.Equal([5, null], result.Select(f => f.LineStart));
    }

    [Fact]
    public async Task Remove_CascadesSubmissionFeedbackLink()
    {
        var submission = await SeedSubmissionAsync();
        var feedback = Feedback("a.cs");
        Repo.AddForSubmission(feedback, submission.Id);
        await Context.SaveChangesAsync();

        Repo.Remove(feedback);
        await Context.SaveChangesAsync();

        Assert.Empty(await NewContext().SubmissionFeedbacks.ToListAsync());
    }
}
