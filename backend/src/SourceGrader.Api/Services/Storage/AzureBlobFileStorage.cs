using System.Text;
using Azure;
using Azure.Storage.Blobs;

namespace SourceGrader.Api.Services.Storage;

/// <summary>
/// Stores submission files as blobs in a private Azure Storage container, created on first use.
/// </summary>
public class AzureBlobFileStorage : IFileStorage
{
    /// <summary>
    /// The configuration key holding the storage account connection string (from backend/.env).
    /// </summary>
    public const string ConnectionStringKey = "Azure_Storage_Account_Connection_String";

    /// <summary>
    /// The name of the blob container that holds submission files.
    /// </summary>
    public const string ContainerName = "submissions";

    private readonly string? _connectionString;
    private readonly SemaphoreSlim _containerLock = new(1, 1);
    private BlobContainerClient? _container;

    /// <summary>
    /// Reads the connection string; a missing value only fails when a file is first stored or read.
    /// </summary>
    public AzureBlobFileStorage(IConfiguration configuration)
    {
        _connectionString = configuration[ConnectionStringKey];
    }

    /// <summary>
    /// Stores the content under the blob name, replacing any existing content.
    /// </summary>
    public async Task UploadAsync(string blobName, byte[] content, CancellationToken cancellationToken = default)
    {
        var container = await GetContainerAsync(cancellationToken);
        await container.GetBlobClient(blobName).UploadAsync(BinaryData.FromBytes(content), overwrite: true, cancellationToken);
    }

    /// <summary>
    /// Reads a stored file as UTF-8 text, or returns null if it does not exist.
    /// </summary>
    public async Task<string?> ReadTextAsync(string blobName, CancellationToken cancellationToken = default)
    {
        var container = await GetContainerAsync(cancellationToken);
        try
        {
            var result = await container.GetBlobClient(blobName).DownloadContentAsync(cancellationToken);
            return Encoding.UTF8.GetString(result.Value.Content.ToArray());
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    /// <summary>
    /// Deletes the stored files; names that do not exist are ignored.
    /// </summary>
    public async Task DeleteAsync(IEnumerable<string> blobNames, CancellationToken cancellationToken = default)
    {
        var container = await GetContainerAsync(cancellationToken);
        foreach (var blobName in blobNames)
        {
            await container.GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
        }
    }

    private async Task<BlobContainerClient> GetContainerAsync(CancellationToken cancellationToken)
    {
        if (_container is not null)
        {
            return _container;
        }

        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException($"{ConnectionStringKey} is not configured (backend/.env or environment).");
        }

        await _containerLock.WaitAsync(cancellationToken);
        try
        {
            if (_container is null)
            {
                var container = new BlobContainerClient(_connectionString, ContainerName);
                await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
                _container = container;
            }

            return _container;
        }
        finally
        {
            _containerLock.Release();
        }
    }
}
