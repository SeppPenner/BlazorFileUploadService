// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ServerFileService.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This class stores and reads uploaded files on the machine running the server.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.Server.Services;

/// <inheritdoc cref="IFileService"/>
/// <summary>
/// This class stores and reads uploaded files on the machine running the server.
/// </summary>
/// <seealso cref="IFileService" />
public class ServerFileService : IFileService
{
    /// <summary>
    /// The database helper.
    /// </summary>
    private readonly IDatabaseHelper databaseHelper;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServerFileService"/> class.
    /// </summary>
    /// <param name="databaseHelper">The database helper.</param>
    public ServerFileService(IDatabaseHelper databaseHelper)
    {
        this.databaseHelper = databaseHelper;
    }

    /// <inheritdoc cref="IFileService" />
    /// <summary>
    /// Stores an uploaded file and returns it.
    /// </summary>
    /// <param name="fileName">The original file name.</param>
    /// <param name="contentType">The content type reported by the browser.</param>
    /// <param name="data">The file content.</param>
    /// <returns>A <see cref="Task"/> yielding the stored file.</returns>
    /// <seealso cref="IFileService" />
    public async Task<FileModel> UploadFile(string fileName, string contentType, Stream data)
    {
        var identifier = Path.GetRandomFileName().Replace(".", string.Empty);
        var storedFileName = $"{identifier}{GetSafeExtension(fileName)}";
        var filePath = Path.Combine(this.databaseHelper.GetFilesPath(), storedFileName);

        long size;

        await using (var stream = File.Create(filePath))
        {
            await data.CopyToAsync(stream);
            size = stream.Length;
        }

        var fileEntry = new FileEntry
        {
            Id = identifier,
            FileName = fileName,
            FilePath = filePath,
            Size = size,
            Type = contentType
        };

        await this.databaseHelper.InsertFile(fileEntry);
        return fileEntry.ToFileModel();
    }

    /// <inheritdoc cref="IFileService" />
    /// <summary>
    /// Gets an uploaded file by its identifier.
    /// </summary>
    /// <param name="identifier">The identifier.</param>
    /// <returns>A <see cref="Task"/> yielding the file, or <c>null</c> if the identifier is unknown.</returns>
    /// <seealso cref="IFileService" />
    public async Task<FileModel?> GetFileById(string identifier)
    {
        var fileEntry = await this.databaseHelper.GetFileById(identifier);
        return fileEntry?.ToFileModel();
    }

    /// <inheritdoc cref="IFileService" />
    /// <summary>
    /// Gets the content of an uploaded file by its identifier.
    /// </summary>
    /// <param name="identifier">The identifier.</param>
    /// <returns>A <see cref="Task"/> yielding the file content, or <c>null</c> if the identifier is unknown.</returns>
    /// <seealso cref="IFileService" />
    public async Task<byte[]?> GetFileContent(string identifier)
    {
        var fileEntry = await this.GetStoredFile(identifier);
        return fileEntry is null ? null : await File.ReadAllBytesAsync(fileEntry.FilePath);
    }

    /// <summary>
    /// Gets an uploaded file including its path, after checking that the path is still inside the
    /// files folder and that the file is actually there.
    /// </summary>
    /// <param name="identifier">The identifier.</param>
    /// <returns>
    /// A <see cref="Task"/> yielding the row, or <c>null</c> if the identifier is unknown, the file
    /// is gone or the stored path points outside the files folder.
    /// </returns>
    /// <remarks>
    /// The API hands the path straight to Kestrel instead of reading the file into memory, which is
    /// why this exists next to <see cref="GetFileContent"/>.
    /// </remarks>
    public async Task<FileEntry?> GetStoredFile(string identifier)
    {
        var fileEntry = await this.databaseHelper.GetFileById(identifier);

        if (fileEntry is null)
        {
            return null;
        }

        var filesPath = Path.GetFullPath(this.databaseHelper.GetFilesPath());
        var filePath = Path.GetFullPath(fileEntry.FilePath);

        // The path comes out of the database, so it is only as trustworthy as whatever wrote it.
        // Serving something from outside the files folder is never intended.
        if (!filePath.StartsWith(filesPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!File.Exists(filePath))
        {
            return null;
        }

        fileEntry.FilePath = filePath;
        return fileEntry;
    }

    /// <summary>
    /// Gets the extension of the given file name, reduced to characters that are valid in a file name.
    /// </summary>
    /// <param name="fileName">The original file name.</param>
    /// <returns>The extension including the leading dot, or an empty <see cref="string"/>.</returns>
    /// <remarks>
    /// The name is chosen by whoever calls the upload, so it is not trusted. Only the extension is
    /// kept and even that is filtered: on Windows a colon in an extension would create an alternate
    /// data stream instead of the file that was meant.
    /// </remarks>
    private static string GetSafeExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName);

        if (string.IsNullOrEmpty(extension))
        {
            return string.Empty;
        }

        var invalidCharacters = Path.GetInvalidFileNameChars();
        var safeExtension = new string([.. extension.Where(character => !invalidCharacters.Contains(character))]);
        return safeExtension == "." ? string.Empty : safeExtension;
    }
}
