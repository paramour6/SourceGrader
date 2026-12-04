using System.Collections.Concurrent;
using System.Text;
using SourceGrader.Api.Services.Storage;

namespace SourceGrader.Tests.Fixtures;

/// <summary>
/// Dictionary-backed IFileStorage so tests never touch Azure.
/// </summary>
public sealed class InMemoryFileStorage : IFileStorage
{
    private readonly ConcurrentDictionary<string, byte[]> _blobs = new();

    /// <summary>
    /// The blob names currently stored.
    /// </summary>
    public IReadOnlyCollection<string> BlobNames => _blobs.Keys.ToList();

    /// <summary>
    /// Stores the content under the blob name.
    /// </summary>
    public Task UploadAsync(string blobName, byte[] content, CancellationToken cancellationToken = default)
    {
        _blobs[blobName] = content;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Reads a stored file as UTF-8 text, or null if missing.
    /// </summary>
    public Task<string?> ReadTextAsync(string blobName, CancellationToken cancellationToken = default)
        => Task.FromResult(_blobs.TryGetValue(blobName, out var content) ? Encoding.UTF8.GetString(content) : null);

    /// <summary>
    /// Deletes the stored files.
    /// </summary>
    public Task DeleteAsync(IEnumerable<string> blobNames, CancellationToken cancellationToken = default)
    {
        foreach (var name in blobNames)
        {
            _blobs.TryRemove(name, out _);
        }

        return Task.CompletedTask;
    }
}
