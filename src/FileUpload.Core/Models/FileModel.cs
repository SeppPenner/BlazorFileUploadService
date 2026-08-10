// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileModel.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This class contains the data of an uploaded file that the pages need.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.Core.Models;

/// <summary>
/// This class contains the data of an uploaded file that the pages need.
/// </summary>
/// <remarks>
/// This is the model the pages work with and the model the WebAssembly client receives over the
/// API. It deliberately carries no path: where the file sits on the server is none of the client's
/// business.
/// </remarks>
public class FileModel
{
    /// <summary>
    /// Gets or sets the identifier. (A random file name used on the server side).
    /// </summary>
    public string Id { get; set; } = string.Empty;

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
}
