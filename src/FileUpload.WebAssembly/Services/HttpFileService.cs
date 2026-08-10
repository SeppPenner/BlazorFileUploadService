// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HttpFileService.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This class reaches the uploaded files through the API of the server host.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.WebAssembly.Services;

/// <inheritdoc cref="IFileService"/>
/// <summary>
/// This class reaches the uploaded files through the API of the server host.
/// </summary>
/// <remarks>
/// A browser has neither the SQLite database nor the file system the files live on, so every call
/// goes over HTTP. This is the whole reason the pages talk to <see cref="IFileService"/> instead of
/// touching the database directly.
/// </remarks>
/// <seealso cref="IFileService" />
public class HttpFileService : IFileService
{
    /// <summary>
    /// The content type used when the browser does not report one.
    /// </summary>
    private const string FallbackContentType = "application/octet-stream";

    /// <summary>
    /// The HTTP client pointing at the server host.
    /// </summary>
    private readonly HttpClient httpClient;

    /// <summary>
    /// Initializes a new instance of the <see cref="HttpFileService"/> class.
    /// </summary>
    /// <param name="httpClient">The HTTP client pointing at the server host.</param>
    public HttpFileService(HttpClient httpClient)
    {
        this.httpClient = httpClient;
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
        using var content = new StreamContent(data);
        content.Headers.ContentType = GetContentType(contentType);

        using var response = await this.httpClient.PostAsync($"api/files?fileName={Uri.EscapeDataString(fileName)}", content);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<FileModel>()
               ?? throw new InvalidOperationException("The server accepted the upload but did not answer with a file.");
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
        using var response = await this.httpClient.GetAsync($"api/files/{Uri.EscapeDataString(identifier)}");

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<FileModel>();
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
        using var response = await this.httpClient.GetAsync($"api/files/{Uri.EscapeDataString(identifier)}/content");

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync();
    }

    /// <summary>
    /// Gets the content type header value for the given content type.
    /// </summary>
    /// <param name="contentType">The content type reported by the browser.</param>
    /// <returns>The parsed header value, or the fallback if the browser reported nothing usable.</returns>
    private static MediaTypeHeaderValue GetContentType(string contentType)
    {
        return MediaTypeHeaderValue.TryParse(contentType, out var parsedContentType) && parsedContentType is not null
                   ? parsedContentType
                   : new MediaTypeHeaderValue(FallbackContentType);
    }
}
