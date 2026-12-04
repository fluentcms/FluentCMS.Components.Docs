using Docs.Client;
using Docs.Client.Content;
using Docs.Components;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddInteractiveWebAssemblyComponents();
builder.Services.AddFluentCmsComponents();
builder.Services.AddSingleton<DocCatalog>();
builder.Services.AddScoped<SiteLocation>();

var app = builder.Build();
app.Use((context, next) =>
{
    var request = context.Request;
    if (request.Path.StartsWithSegments("/llms") || request.Path == "/llms.txt")
        return next(context);

    foreach (var mode in SiteLocation.Modes)
    {
        if (!request.Path.StartsWithSegments("/" + mode, out var prefix, out var rest))
            continue;

        if (!rest.HasValue || !string.Equals(prefix.Value, "/" + mode, StringComparison.Ordinal))
        {
            context.Response.Redirect($"{request.PathBase}/{mode}{(rest.HasValue ? rest.Value : "/")}{request.QueryString}");
            return Task.CompletedTask;
        }

        request.PathBase += prefix;
        request.Path = rest;
        return next(context);
    }

    context.Response.Redirect($"{request.PathBase}/static{request.Path}{request.QueryString}");
    return Task.CompletedTask;
});

app.UseRouting();
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/llms"),
    branch => branch.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));
app.UseAntiforgery();
app.MapStaticAssets();
app.MapGet("/llms.txt", (DocCatalog catalog) => Results.Text(
    $"# FluentCMS Components\n\n> Documentation for the published {catalog.Version} package.\n\n## Pages\n\n" +
    string.Join('\n', catalog.Pages.Select(page => $"- [{page.Title}]({catalog.MarkdownPath(page)}): {page.Summary}")) + "\n", "text/plain"));
app.MapGet("/llms/{**path}", (string? path, DocCatalog catalog) =>
    catalog.Pages.FirstOrDefault(page => catalog.MarkdownPath(page) == "/llms/" + path) is { } page
        ? Results.Text(catalog.Markdown(page), "text/markdown")
        : Results.NotFound());
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode().AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Routes).Assembly);
app.Run();
