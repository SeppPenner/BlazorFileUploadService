// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileUpload.razor.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This class contains the logic for the <see cref="FileUpload"/> page.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.Core.Pages;

/// <summary>
///     This class contains the logic for the <see cref="FileUpload" /> page.
/// </summary>
public class FileUploadBase : ComponentBase
{
    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger logger = Log.ForContext<FileUploadBase>();

    /// <summary>
    /// Gets or sets the selected files.
    /// </summary>
    protected IFileListEntry[] SelectedFiles { get; set; } = [];

    /// <summary>
    ///     Gets or sets the file service.
    /// </summary>
    [Inject]
    private IFileService? FileService { get; set; }

    /// <summary>
    /// Gets or sets the JavaScript runtime.
    /// </summary>
    [Inject]
    private IJSRuntime? JavascriptRuntime { get; set; }

    /// <summary>
    /// Gets or sets the navigation manager.
    /// </summary>
    [Inject]
    private NavigationManager? NavigationManager { get; set; }

    /// <summary>
    /// Handles the selected files.
    /// </summary>
    /// <param name="files">The files.</param>
    protected void HandleSelection(IFileListEntry[] files)
    {
        this.SelectedFiles = files;
    }

    /// <summary>
    /// Gets the download link for the given file.
    /// </summary>
    /// <param name="file">The given file.</param>
    /// <returns>The download link.</returns>
    protected string GetDownloadLink(IFileListEntry file)
    {
        return string.IsNullOrWhiteSpace(file.NewFileName) ? string.Empty : $"{this.NavigationManager!.BaseUri}file/{file.NewFileName}";
    }

    /// <summary>
    /// Uploads the file.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>A <see cref="Task"/> representing any asynchronous operation.</returns>
    protected async Task UploadFile(IFileListEntry file)
    {
        try
        {
            if (this.FileService is null)
            {
                return;
            }

            file.OnDataRead += (sender, eventArgs) => this.InvokeAsync(this.StateHasChanged);
            var uploadedFile = await this.FileService.UploadFile(file.Name, file.Type, file.Data);
            file.NewFileName = uploadedFile.Id;
        }
        catch (Exception ex)
        {
            await this.TryLogError(ex);
        }
    }

    /// <summary>
    /// ´Tries to log the error to the Browser console and Serilog, catches errors and only logs to Serilog if needed.
    /// </summary>
    /// <param name="ex">The <see cref="Exception"/> to catch.</param>
    /// <returns>A <see cref="Task"/> representing any asynchronous operation.</returns>
    private async Task TryLogError(Exception ex)
    {
        try
        {
            var message = $"Exception: {ex.Message} {ex.StackTrace}";

            if (this.JavascriptRuntime is null)
            {
                return;
            }

            await this.JavascriptRuntime.InvokeAsync<string>("console.log", message);
            this.logger.Error(message);
        }
        catch (Exception exception)
        {
            this.logger.Error("An error occured: {exception}.", exception);
        }
    }
}
