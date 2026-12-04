namespace SourceGrader.Core.Entities;

/// <summary>
/// One source code file uploaded as part of a submission, stored in blob storage.
/// </summary>
public class SubmissionFile
{
    /// <summary>
    /// The ID of the file.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The file's path relative to the submission root, using forward slashes (for example "src/index.ts").
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// The blob storage location of the file's content. Feedback refers to files by this value.
    /// </summary>
    public string BlobName { get; set; } = string.Empty;

    /// <summary>
    /// The size of the file in bytes.
    /// </summary>
    public long SizeBytes { get; set; }

    /// <summary>
    /// The ID of the submission the file belongs to.
    /// </summary>
    public int SubmissionId { get; set; }
    /// <summary>
    /// The submission the file belongs to.
    /// </summary>
    public Submission Submission { get; set; } = null!;
}
