using System.IO.Compression;
using System.Text;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Api.Services.Uploads;

namespace SourceGrader.Tests.Services.Uploads;

/// <summary>
/// Unit tests for upload validation, path normalization, and zip extraction.
/// </summary>
public class SubmissionUploadsTests
{
    private static SubmissionUpload File(string path, string content = "x") => new(path, Encoding.UTF8.GetBytes(content));

    private static MemoryStream Zip(params (string Name, string Content)[] entries)
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write(content);
            }
        }

        stream.Position = 0;
        return stream;
    }

    [Fact]
    public void Prepare_NormalizesSeparatorsAndStripsTheSharedRootFolder()
    {
        var result = SubmissionUploads.Prepare([File("proj\\src\\a.ts"), File("proj/README.md"), File("./proj//b.ts")]);

        Assert.Equal(["src/a.ts", "README.md", "b.ts"], result.Select(f => f.Path));
    }

    [Fact]
    public void Prepare_KeepsRootFolderWhenNotShared_AndDropsIgnoredFiles()
    {
        var result = SubmissionUploads.Prepare([File("src/a.ts"), File("README"), File("node_modules/x/index.js"), File(".git/config"), File("__MACOSX/a"), File("src/.DS_Store")]);

        Assert.Equal(["src/a.ts", "README"], result.Select(f => f.Path));
    }

    [Theory]
    [InlineData("../secret.txt")]
    [InlineData("a/../../b.txt")]
    public void Prepare_PathTraversal_Throws(string path)
        => Assert.Throws<InvalidRequestException>(() => SubmissionUploads.Prepare([File(path)]));

    [Theory]
    [InlineData("photo.png")]
    [InlineData("app.exe")]
    [InlineData("noextension")]
    public void Prepare_UnsupportedFileType_Throws(string path)
        => Assert.Throws<InvalidRequestException>(() => SubmissionUploads.Prepare([File(path)]));

    [Fact]
    public void Prepare_BinaryContentWithTextExtension_Throws()
        => Assert.Throws<InvalidRequestException>(() => SubmissionUploads.Prepare([new SubmissionUpload("a.txt", [65, 0, 66])]));

    [Fact]
    public void Prepare_DuplicatePaths_Throws()
        => Assert.Throws<InvalidRequestException>(() => SubmissionUploads.Prepare([File("a.txt"), File("A.TXT")]));

    [Fact]
    public void Prepare_NothingLeft_OrTooManyFiles_OrTooLarge_Throws()
    {
        Assert.Throws<InvalidRequestException>(() => SubmissionUploads.Prepare([File(".git/config")]));
        Assert.Throws<InvalidRequestException>(() => SubmissionUploads.Prepare(Enumerable.Range(0, SubmissionUploads.MaxFiles + 1).Select(i => File($"f{i}.txt"))));
        Assert.Throws<InvalidRequestException>(() => SubmissionUploads.Prepare([new SubmissionUpload("big.txt", new byte[SubmissionUploads.MaxTotalBytes + 1])]));
    }

    [Fact]
    public void ExtractZip_ReadsFilesAndSkipsFoldersAndJunk()
    {
        using var zip = Zip(("proj/", ""), ("proj/a.py", "print(1)"), ("__MACOSX/proj/._a.py", "junk"));

        var files = SubmissionUploads.ExtractZip(zip);

        var file = Assert.Single(files);
        Assert.Equal("proj/a.py", file.Path);
        Assert.Equal("print(1)", Encoding.UTF8.GetString(file.Content));
    }

    [Fact]
    public void ExtractZip_ExpandingPastTheBudget_OrNotAZip_Throws()
    {
        using var bomb = Zip(("big.txt", new string('a', 2000)));
        Assert.Throws<InvalidRequestException>(() => SubmissionUploads.ExtractZip(bomb, remainingBytes: 1000));

        using var notZip = new MemoryStream("definitely not a zip"u8.ToArray());
        Assert.Throws<InvalidRequestException>(() => SubmissionUploads.ExtractZip(notZip));
    }
}
