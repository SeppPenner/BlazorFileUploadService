// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This class runs the server part.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.Server;

/// <summary>
/// This class runs the server part.
/// </summary>
public class Program
{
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
            .WriteTo.Trace()
            .CreateLogger();

        var host = CreateHostBuilder(args).Build();
        await PrepareDatabase(host.Services);
        await host.RunAsync();
    }

    /// <summary>
    /// Creates the <see cref="IHostBuilder"/>.
    /// </summary>
    /// <param name="args">Some arguments.</param>
    /// <returns>The <see cref="IHostBuilder"/>.</returns>
    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.UseStartup<Startup>();
            });

    /// <summary>
    /// Creates the folders, the database file and the table if they are not there yet.
    /// </summary>
    /// <param name="services">The service provider.</param>
    /// <returns>A <see cref="Task" /> representing any asynchronous operation.</returns>
    /// <remarks>
    /// This used to happen on the first render of the upload page, which meant a download link
    /// opened on a fresh installation ran into a database that did not exist yet. Doing it here
    /// covers both pages and the API.
    /// </remarks>
    private static async Task PrepareDatabase(IServiceProvider services)
    {
        var databaseHelper = services.GetRequiredService<IDatabaseHelper>();
        databaseHelper.CreateFilesFolderIfNotExist();
        databaseHelper.CreateDatabaseIfNotExists();
        await databaseHelper.CreateFilesTableIfNotExists();
    }
}
