namespace SourceGrader.Api.Services.Storage;

/// <summary>
/// Stores the content of uploaded submission files (Azure blob storage in production).
/// </summary>
public interface IFileStorage
{
    /// <summary>
    /// Stores the content under the blob name, replacing any existing content.
    /// </summary>
    Task UploadAsync(string blobName, byte[] content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads a stored file as UTF-8 text, or returns null if it does not exist.
    /// </summary>
    Task<string?> ReadTextAsync(string blobName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the stored files; names that do not exist are ignored.
    /// </summary>
    Task DeleteAsync(IEnumerable<string> blobNames, CancellationToken cancellationToken = default);
}
