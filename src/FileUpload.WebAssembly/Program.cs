// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This class runs the WebAssembly part.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.WebAssembly;

/// <summary>
/// This class runs the WebAssembly part.
/// </summary>
public class Program
{
    /// <summary>
    /// The culture the application starts in, the same default the server host uses.
    /// </summary>
    private const string DefaultCulture = "de-DE";

    /// <summary>
    /// The configuration key holding the address of the server hosting the API.
    /// </summary>
    private const string ApiBaseAddressKey = "ApiBaseAddress";

    /// <summary>
    /// The main method.
    /// </summary>
    /// <param name="args">Some arguments.</param>
    /// <returns>A <see cref="Task" /> representing any asynchronous operation.</returns>
    public static async Task Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console()
            .CreateLogger();

        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("app");

        builder.Services.AddSingleton(new HttpClient { BaseAddress = GetApiBaseAddress(builder) });
        builder.Services.AddSingleton<IFileService, HttpFileService>();
        builder.Services.AddLocalization(options => options.ResourcesPath = "Translations");

        // Has to happen before the host runs, that is when the satellite assemblies for the current
        // culture are fetched.
        var culture = new CultureInfo(DefaultCulture);
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        await builder.Build().RunAsync();
    }

    /// <summary>
    /// Gets the address of the server hosting the API.
    /// </summary>
    /// <param name="builder">The host builder.</param>
    /// <returns>The configured address, or the address this application itself is served from.</returns>
    /// <remarks>
    /// Unlike the server host this application has no database and no file system of its own, so
    /// everything goes through the API of the server host. That server usually runs somewhere else,
    /// which is what <c>ApiBaseAddress</c> in <c>wwwroot/appsettings.json</c> is for. The fallback
    /// covers the case of this application being served by the API host itself.
    /// </remarks>
    private static Uri GetApiBaseAddress(WebAssemblyHostBuilder builder)
    {
        var configuredAddress = builder.Configuration[ApiBaseAddressKey];

        return string.IsNullOrWhiteSpace(configuredAddress)
                   ? new Uri(builder.HostEnvironment.BaseAddress)
                   : new Uri(configuredAddress);
    }
}
