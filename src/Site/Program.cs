using System.Globalization;
using Site;
using Site.Client;
using Site.Components;

// The site names its culture, so that the text a component prints is the same in every rendering.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-US");

var builder = WebApplication.CreateBuilder(args);

// The export runs from a build, in any environment, so the files of the client and of the package are
// found from the build's manifest. Where the site is published there is no manifest and this does nothing.
builder.WebHost.UseStaticWebAssets();

builder.Services.AddFluentCmsComponents();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}

// A render mode is a base of the application: /static/components/button, /server/components/button and
// /wasm/components/button are the one page "/components/button". App.razor reads the base and sets the mode.
// The agent files and the files of the application have no mode, and are not redirected.
app.Use((context, next) =>
{
    HttpRequest request = context.Request;
    foreach (SiteMode mode in SiteMode.All)
    {
        if (request.Path.StartsWithSegments("/" + mode.Segment, out PathString matched, out PathString rest))
        {
            request.PathBase = request.PathBase.Add(matched);
            request.Path = rest;
            return next(context);
        }
    }

    if (Path.HasExtension(request.Path.Value) || request.Path.StartsWithSegments("/_framework") || request.Path.StartsWithSegments("/_content"))
    {
        return next(context);
    }

    context.Response.Redirect($"{request.PathBase}/{SiteMode.Static.Segment}{request.Path}{request.QueryString}");
    return Task.CompletedTask;
});

app.UseRouting();

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();

foreach ((string path, string contentType, Func<string> content) in AgentFiles.Files())
{
    app.MapGet(path, () => Results.Text(content(), contentType));
}

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Routes).Assembly);

// "dotnet run -- export <folder>" writes the site as files for a static host, and ends.
if (args is ["export", var folder])
{
    await StaticExport.RunAsync(app, folder);
    return;
}

app.Run();
