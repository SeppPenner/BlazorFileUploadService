// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IFileService.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This interface contains everything the pages need to store and read uploaded files.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.Core.Services;

/// <summary>
/// This interface contains everything the pages need to store and read uploaded files.
/// </summary>
/// <remarks>
/// The pages are shared between the two hosting models, but the storage is not. The server host
/// talks to SQLite and to its own file system directly, the WebAssembly host cannot do either and
/// calls the server over HTTP instead. This interface is the seam between the two.
/// </remarks>
public interface IFileService
{
    /// <summary>
    /// Stores an uploaded file and returns its new identifier.
    /// </summary>
    /// <param name="fileName">The original file name.</param>
    /// <param name="contentType">The content type reported by the browser.</param>
    /// <param name="data">The file content.</param>
    /// <returns>A <see cref="Task"/> yielding the stored file.</returns>
    Task<FileModel> UploadFile(string fileName, string contentType, Stream data);

    /// <summary>
    /// Gets an uploaded file by its identifier.
    /// </summary>
    /// <param name="identifier">The identifier.</param>
    /// <returns>A <see cref="Task"/> yielding the file, or <c>null</c> if the identifier is unknown.</returns>
    Task<FileModel?> GetFileById(string identifier);

    /// <summary>
    /// Gets the content of an uploaded file by its identifier.
    /// </summary>
    /// <param name="identifier">The identifier.</param>
    /// <returns>A <see cref="Task"/> yielding the file content, or <c>null</c> if the identifier is unknown.</returns>
    Task<byte[]?> GetFileContent(string identifier);
}
