using System;
using System.IO;
using System.Linq;

/// <summary>
/// ASP.NET Core replacement for the legacy MultipartFormDataStreamProvider.
/// In ASP.NET Core, file uploads are handled via IFormFile in controller actions.
/// This helper class provides file validation and path resolution for uploaded files.
/// </summary>
public class FileSystemDataStreamProvider
{
    private readonly string _rootPath;

    public FileSystemDataStreamProvider(string path)
    {
        _rootPath = path;
        if (!Directory.Exists(_rootPath))
        {
            Directory.CreateDirectory(_rootPath);
        }
    }

    /// <summary>
    /// Gets the root path where files are stored.
    /// </summary>
    public string RootPath => _rootPath;

    /// <summary>
    /// Validates whether the file extension is allowed and returns the target file path.
    /// Returns null if the extension is not allowed.
    /// </summary>
    public string? GetTargetFilePath(string filename)
    {
        // [PORT-TODO: Pull allowed extensions from config or pass as a parameter]
        var extensions = new[] { "png", "gif", "jpg", "zip", "xml" };
        var cleanFilename = filename.Replace("\"", string.Empty);

        if (cleanFilename.IndexOf('.') < 0)
            return null;

        var extension = cleanFilename.Split('.').Last();

        if (!extensions.Any(i => i.Equals(extension, StringComparison.InvariantCultureIgnoreCase)))
            return null;

        return Path.Combine(_rootPath, cleanFilename);
    }

    /// <summary>
    /// Gets the local file name from the original filename (strips quotes).
    /// </summary>
    public string GetLocalFileName(string originalFileName)
    {
        return originalFileName.Replace("\"", string.Empty);
    }
}
