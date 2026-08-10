// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileEntry.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This class contains a row of the files table.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.Server.Database;

/// <summary>
/// This class contains a row of the files table.
/// </summary>
/// <remarks>
/// This stays inside the server. The path is the reason: it is an absolute path on the machine
/// running the application and has no business leaving it. What the pages and the WebAssembly
/// client get is a <see cref="FileModel"/>.
/// </remarks>
public class FileEntry
{
    /// <summary>
    /// Gets or sets the identifier. (A random file name used on the server side).
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the path to the file.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the original file name.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the file size.
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// Gets or sets the file type.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Converts this row into the model handed out to the pages and to the API callers.
    /// </summary>
    /// <returns>The <see cref="FileModel"/> without the path.</returns>
    public FileModel ToFileModel()
    {
        return new FileModel
        {
            Id = this.Id,
            FileName = this.FileName,
            Size = this.Size,
            Type = this.Type
        };
    }
}
