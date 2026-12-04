using System.IO.Compression;
using SourceGrader.Api.Services.Exceptions;

namespace SourceGrader.Api.Services.Uploads;

/// <summary>
/// A file received in a submission upload: its path relative to the submission root and its content.
/// </summary>
public record SubmissionUpload(string Path, byte[] Content);

/// <summary>
/// Validates and normalizes the files of a submission upload, and expands zip archives.
/// </summary>
public static class SubmissionUploads
{
    /// <summary>
    /// The maximum combined size of the files in one submission.
    /// </summary>
    public const long MaxTotalBytes = 10 * 1024 * 1024;

    /// <summary>
    /// The maximum number of files in one submission.
    /// </summary>
    public const int MaxFiles = 200;

    private const int MaxPathLength = 500;

    // Folders that are never source code and would only bloat a submission.
    private static readonly HashSet<string> IgnoredFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "__MACOSX", ".git", "node_modules",
    };

    private static readonly HashSet<string> IgnoredFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        ".DS_Store", "Thumbs.db",
    };

    // Plain-text files recognised by extension; everything else must be one of the extensionless names below.
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".c", ".h", ".cpp", ".hpp", ".cc", ".cxx", ".hh", ".cs", ".csx", ".csproj", ".sln", ".slnx", ".props", ".targets",
        ".java", ".kt", ".kts", ".scala", ".groovy", ".gradle", ".py", ".pyi", ".rb", ".php", ".go", ".rs", ".swift",
        ".m", ".mm", ".dart", ".lua", ".pl", ".pm", ".r", ".jl", ".hs", ".ex", ".exs", ".erl", ".clj", ".fs", ".fsx",
        ".vb", ".asm", ".s", ".js", ".jsx", ".mjs", ".cjs", ".ts", ".tsx", ".vue", ".svelte", ".json", ".jsonc",
        ".xml", ".xaml", ".yaml", ".yml", ".toml", ".ini", ".cfg", ".conf", ".properties", ".html", ".htm", ".css",
        ".scss", ".sass", ".less", ".svg", ".md", ".markdown", ".rst", ".txt", ".csv", ".tsv", ".sql", ".sh", ".bash",
        ".zsh", ".bat", ".cmd", ".ps1", ".tf", ".proto", ".graphql", ".gql", ".ipynb", ".tex", ".log",
        ".gitignore", ".gitattributes", ".editorconfig", ".dockerignore",
    };

    private static readonly HashSet<string> TextFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "README", "LICENSE", "Makefile", "Dockerfile", "Gemfile", "Procfile", "CMakeLists", "CODEOWNERS",
    };

    /// <summary>
    /// Whether a path is inside an ignored folder or is an ignored file such as .DS_Store.
    /// </summary>
    public static bool IsIgnored(string path)
    {
        var segments = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length > 0
            && (IgnoredFiles.Contains(segments[^1]) || segments[..^1].Any(IgnoredFolders.Contains));
    }

    /// <summary>
    /// Normalizes paths, drops ignored files and a shared top-level folder, then checks the limits and that
    /// every file is plain text. Throws InvalidRequestException describing the first problem found.
    /// </summary>
    public static IReadOnlyList<SubmissionUpload> Prepare(IEnumerable<SubmissionUpload> uploads)
    {
        var files = uploads
            .Where(u => !IsIgnored(u.Path))
            .Select(u => u with { Path = NormalizePath(u.Path) })
            .ToList();

        if (files.Count == 0)
        {
            throw new InvalidRequestException("Select at least one source code file to submit.");
        }

        if (files.Count > MaxFiles)
        {
            throw new InvalidRequestException($"A submission can contain at most {MaxFiles} files (found {files.Count}).");
        }

        files = StripSharedRoot(files);

        var total = files.Sum(f => (long)f.Content.Length);
        if (total > MaxTotalBytes)
        {
            throw new InvalidRequestException($"The files total {total / 1024 / 1024.0:0.#} MB; a submission can be at most {MaxTotalBytes / 1024 / 1024} MB.");
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files)
        {
            if (!seen.Add(file.Path))
            {
                throw new InvalidRequestException($"The file \"{file.Path}\" was added more than once.");
            }

            if (!IsTextFileName(file.Path))
            {
                throw new InvalidRequestException($"\"{file.Path}\" is not a supported text or source code file.");
            }

            if (Array.IndexOf(file.Content, (byte)0, 0, Math.Min(file.Content.Length, 8000)) >= 0)
            {
                throw new InvalidRequestException($"\"{file.Path}\" is a binary file; only plain-text files can be submitted.");
            }
        }

        return files;
    }

    /// <summary>
    /// Extracts the files of a zip archive, skipping folders and ignored files. Fails if the archive is
    /// not a valid zip or would expand past the submission limits.
    /// </summary>
    public static IReadOnlyList<SubmissionUpload> ExtractZip(Stream zip, long remainingBytes = MaxTotalBytes)
    {
        var uploads = new List<SubmissionUpload>();
        long total = 0;

        try
        {
            using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.EndsWith('/') || IsIgnored(entry.FullName))
                {
                    continue;
                }

                if (uploads.Count >= MaxFiles)
                {
                    throw new InvalidRequestException($"A submission can contain at most {MaxFiles} files.");
                }

                // The declared length can be forged, so the actual read is bounded as well.
                using var stream = entry.Open();
                using var buffer = new MemoryStream();
                var chunk = new byte[81920];
                int read;
                while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
                {
                    total += read;
                    if (total > remainingBytes)
                    {
                        throw new InvalidRequestException($"The archive expands to more than the {MaxTotalBytes / 1024 / 1024} MB limit.");
                    }

                    buffer.Write(chunk, 0, read);
                }

                uploads.Add(new SubmissionUpload(entry.FullName, buffer.ToArray()));
            }
        }
        catch (InvalidDataException)
        {
            throw new InvalidRequestException("The zip file could not be read.");
        }

        return uploads;
    }

    private static string NormalizePath(string path)
    {
        var segments = new List<string>();
        foreach (var segment in path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".")
            {
                continue;
            }

            if (segment == ".." || segment.Any(char.IsControl))
            {
                throw new InvalidRequestException($"\"{path}\" is not a valid file path.");
            }

            segments.Add(segment);
        }

        var normalized = string.Join('/', segments);
        if (normalized.Length == 0 || normalized.Length > MaxPathLength)
        {
            throw new InvalidRequestException($"\"{path}\" is not a valid file path.");
        }

        return normalized;
    }

    // Uploading a folder (or a zip of one) puts everything under that folder's name; the name adds nothing.
    private static List<SubmissionUpload> StripSharedRoot(List<SubmissionUpload> files)
    {
        var firstSegment = files[0].Path.Split('/')[0];
        var shared = files.All(f => f.Path.Contains('/') && f.Path.Split('/')[0] == firstSegment);
        return shared ? files.Select(f => f with { Path = f.Path[(firstSegment.Length + 1)..] }).ToList() : files;
    }

    private static bool IsTextFileName(string path)
    {
        var name = path[(path.LastIndexOf('/') + 1)..];
        var extension = Path.GetExtension(name);
        return extension.Length > 0 ? TextExtensions.Contains(extension) : TextFileNames.Contains(name);
    }
}
