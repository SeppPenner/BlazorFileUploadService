// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Startup.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This class does all the startup configuration for the server part.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.Server;

/// <summary>
/// This class does all the startup configuration for the server part.
/// </summary>
public class Startup
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Startup"/> class.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    public Startup(IConfiguration configuration)
    {
        this.Configuration = configuration;
    }

    /// <summary>
    /// Gets the configuration.
    /// </summary>
    public IConfiguration Configuration { get; }

    /// <summary>
    /// Configures the services.
    /// </summary>
    /// <param name="services">The services collection.</param>
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddRazorPages();
        services.AddServerSideBlazor();
        services.AddSingleton<IDatabaseHelper, DatabaseHelper>();

        // Registered twice on purpose: the pages get the interface, the API gets the concrete type
        // because it also needs the stored path, which the interface deliberately does not expose.
        services.AddSingleton<ServerFileService>();
        services.AddSingleton<IFileService>(provider => provider.GetRequiredService<ServerFileService>());

        services.AddLocalization(options => options.ResourcesPath = "Translations");
        services.AddCors(options => options.AddPolicy(FileApi.CorsPolicyName, policy => policy
            .WithOrigins(this.GetApiClientOrigins())
            .WithHeaders(HeaderNames.ContentType)
            .WithMethods(HttpMethods.Get, HttpMethods.Post)));
    }

    /// <summary>
    /// Configures the application.
    /// </summary>
    /// <param name="app">The <see cref="IApplicationBuilder"/>.</param>
    /// <param name="env">The <see cref="IWebHostEnvironment"/>.</param>
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.Use((context, next) =>
        {
            var service = context.Features.Get<IHttpMaxRequestBodySizeFeature>();

            if (service is not null)
            {
                service.MaxRequestBodySize = null;
            }

            return next.Invoke();
        });

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();

        app.UseRequestLocalization(options =>
        {
            options.AddSupportedCultures("en-US", "de-DE");
            options.AddSupportedUICultures("en-US", "de-DE");
            options.RequestCultureProviders.Clear();
            options.RequestCultureProviders.Add(new CookieRequestCultureProvider());
            options.SetDefaultCulture("de-DE");
        });

        app.UseRouting();
        app.UseCors();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapFileApi();
            endpoints.MapBlazorHub();
            endpoints.MapFallbackToPage("/_Host");
        });
    }

    /// <summary>
    /// Gets the origins allowed to call the API from a browser.
    /// </summary>
    /// <returns>The configured origins, an empty array if none are configured.</returns>
    /// <remarks>
    /// Empty by default, which means no cross origin access at all. Only the standalone WebAssembly
    /// client needs this, and only because it is served from its own origin.
    /// </remarks>
    private string[] GetApiClientOrigins()
    {
        return this.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    }
}
