using System.Net;
using System.Net.Http.Headers;
using System.IO.Compression;
using Microsoft.EntityFrameworkCore;
using SourceGrader.Api.Dtos;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Integration;

/// <summary>
/// Integration tests for uploading submissions and listing them for the instructor.
/// </summary>
public class SubmissionIntegrationTests(DatabaseFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task StudentUploadsFolderThenZip_FilesAreStoredBrowsableAndReplacedOnResubmit()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);
        var outsider = await SignUpAsync(UserRole.Student);
        var assignment = await CreateAssignmentWithStudentsAsync(instructor, student);

        var first = await SubmitFilesAsync(student, assignment.Id,
            ("proj/src/index.ts", "const a = 1\nconst b = 2\n"), ("proj/README.md", "# Hi"), ("proj/node_modules/x/y.js", "ignored"));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var submission = await ReadAsync<SubmissionDto>(first);
        Assert.Equal((SubmissionStatus.Submitted, 2, 28L), (submission.Status, submission.FileCount, submission.TotalSizeBytes));

        var detail = await ReadAsync<SubmissionDetailDto>(await instructor.Client.GetAsync($"/api/submissions/{submission.Id}"));
        Assert.Equal(["README.md", "src/index.ts"], detail.Files.Select(f => f.Path));
        var index = detail.Files.Single(f => f.Path == "src/index.ts");
        Assert.Equal("const a = 1\nconst b = 2\n", await (await instructor.Client.GetAsync($"/api/submissions/{submission.Id}/files/{index.Id}")).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await student.Client.GetAsync($"/api/submissions/{submission.Id}/files/{index.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.Client.GetAsync($"/api/submissions/{submission.Id}")).StatusCode);
        Assert.Equal(2, Storage.BlobNames.Count);

        using var zipBytes = new MemoryStream();
        using (var archive = new ZipArchive(zipBytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(archive.CreateEntry("hw/main.py").Open());
            writer.Write("print('v2')");
        }

        var form = new MultipartFormDataContent();
        var zipContent = new ByteArrayContent(zipBytes.ToArray());
        zipContent.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        form.Add(zipContent, "files", "hw.zip");
        var resubmit = await student.Client.PostAsync($"/api/assignments/{assignment.Id}/submission", form);
        Assert.Equal(HttpStatusCode.OK, resubmit.StatusCode);

        var blob = Assert.Single(Storage.BlobNames);
        Assert.EndsWith("/main.py", blob);
        await using var db = NewContext();
        Assert.Equal(["main.py"], await db.SubmissionFiles.Select(f => f.Path).ToListAsync());
        Assert.Equal(1, await db.Submissions.CountAsync());
    }

    [Fact]
    public async Task Upload_RejectsBinaryFilesAndInstructors()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);
        var assignment = await CreateAssignmentWithStudentsAsync(instructor, student);

        var binary = await SubmitFilesAsync(student, assignment.Id, ("app.exe", "MZ"));
        Assert.Equal(HttpStatusCode.BadRequest, binary.StatusCode);
        Assert.Contains("app.exe", (await ReadProblemAsync(binary)).Detail);
        Assert.Equal(HttpStatusCode.Forbidden, (await SubmitFilesAsync(instructor, assignment.Id, ("a.py", "x"))).StatusCode);
        Assert.Empty(Storage.BlobNames);
    }

    [Fact]
    public async Task Roster_ListsEveryStudentWithTheirStatus_ForTheOwningInstructorOnly()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var other = await SignUpAsync(UserRole.Instructor);
        var ann = await SignUpAsync(UserRole.Student, firstName: "Ann", lastName: "Adams");
        var bob = await SignUpAsync(UserRole.Student, firstName: "Bob", lastName: "Brown");
        var assignment = await CreateAssignmentWithStudentsAsync(instructor, ann, bob);
        await SubmitFilesAsync(bob, assignment.Id, ("a.py", "12345"));

        var roster = await ReadAsync<List<SubmissionRosterEntryDto>>(await instructor.Client.GetAsync($"/api/assignments/{assignment.Id}/submissions"));

        Assert.Equal(["Ann Adams", "Bob Brown"], roster.Select(r => r.StudentName));
        Assert.Equal([SubmissionStatus.NotSubmitted, SubmissionStatus.Submitted], roster.Select(r => r.Status));
        Assert.Null(roster[0].SubmissionId);
        Assert.Equal(5, roster[1].TotalSizeBytes);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.Client.GetAsync($"/api/assignments/{assignment.Id}/submissions")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.Client.GetAsync($"/api/assignments/{assignment.Id}/submissions")).StatusCode);
    }
}
