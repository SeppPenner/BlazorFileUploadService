// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileApi.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This class contains the HTTP API the WebAssembly client uses to reach the files.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.Server.Api;

/// <summary>
/// This class contains the HTTP API the WebAssembly client uses to reach the files.
/// </summary>
/// <remarks>
/// The Blazor Server host does not need any of this, it talks to
/// <see cref="ServerFileService"/> directly. A browser cannot, so the WebAssembly client goes
/// through here.
/// </remarks>
public static class FileApi
{
    /// <summary>
    /// The name of the CORS policy applied to the API.
    /// </summary>
    public const string CorsPolicyName = "FileApi";

    /// <summary>
    /// The content type used when the caller does not send one.
    /// </summary>
    private const string FallbackContentType = "application/octet-stream";

    /// <summary>
    /// Maps the file API.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    public static void MapFileApi(this IEndpointRouteBuilder endpoints)
    {
        var files = endpoints.MapGroup("api/files").RequireCors(CorsPolicyName);

        files.MapPost("/", UploadFile);
        files.MapGet("{identifier}", GetFile);
        files.MapGet("{identifier}/content", GetFileContent);
    }

    /// <summary>
    /// Stores an uploaded file. The content is the request body, the name comes in as a query parameter.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="fileService">The file service.</param>
    /// <returns>A <see cref="Task"/> yielding the stored <see cref="FileModel"/>.</returns>
    private static async Task<IResult> UploadFile(HttpRequest request, ServerFileService fileService)
    {
        var fileName = request.Query["fileName"].ToString();

        if (string.IsNullOrWhiteSpace(fileName))
        {
            return Results.BadRequest("The query parameter fileName is required.");
        }

        var contentType = string.IsNullOrWhiteSpace(request.ContentType) ? FallbackContentType : request.ContentType;
        var uploadedFile = await fileService.UploadFile(fileName, contentType, request.Body);
        return Results.Created($"/api/files/{uploadedFile.Id}", uploadedFile);
    }

    /// <summary>
    /// Gets the metadata of an uploaded file.
    /// </summary>
    /// <param name="identifier">The identifier.</param>
    /// <param name="fileService">The file service.</param>
    /// <returns>A <see cref="Task"/> yielding the <see cref="FileModel"/> or a not found result.</returns>
    private static async Task<IResult> GetFile(string identifier, ServerFileService fileService)
    {
        var file = await fileService.GetFileById(identifier);
        return file is null ? Results.NotFound() : Results.Ok(file);
    }

    /// <summary>
    /// Gets the content of an uploaded file.
    /// </summary>
    /// <param name="identifier">The identifier.</param>
    /// <param name="fileService">The file service.</param>
    /// <returns>A <see cref="Task"/> yielding the file content or a not found result.</returns>
    private static async Task<IResult> GetFileContent(string identifier, ServerFileService fileService)
    {
        var fileEntry = await fileService.GetStoredFile(identifier);

        // The path is handed over instead of the bytes, so Kestrel streams the file and the whole
        // upload does not have to fit into memory twice.
        return fileEntry is null
                   ? Results.NotFound()
                   : Results.File(fileEntry.FilePath, fileEntry.Type, fileEntry.FileName);
    }
}
