using System.Text.Json;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Site.Client;

namespace Site;

// Writes the site as files. The public host serves files only, so each page is asked of the running
// application once in the static mode and once in the WebAssembly mode, and what it answers is kept.
// The Server mode needs a server and is not written.
public static class StaticExport
{
    // A page that is written as a file says so (App.razor), because nothing answers a form that posts to it.
    public static bool Running { get; private set; }

    public static async Task RunAsync(WebApplication app, string folder)
    {
        Running = true;
        app.Urls.Clear();
        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();

        string address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(address) };

        // The pages take their base, and the choice of modes they offer, from the host of the request.
        client.DefaultRequestHeaders.Host = new Uri(SiteInfo.Address).Host;

        folder = Path.GetFullPath(folder);
        int count = 0;

        async Task SaveAsync(string path, string file)
        {
            using HttpResponseMessage response = await client.GetAsync(path);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"{path} answered {(int)response.StatusCode}.");
            }

            string target = Path.Combine(folder, file.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await File.WriteAllBytesAsync(target, await response.Content.ReadAsByteArrayAsync());
            count++;
        }

        foreach (SiteMode mode in new[] { SiteMode.Static, SiteMode.WebAssembly })
        {
            foreach (string route in AgentFiles.Routes())
            {
                string path = $"/{mode.Segment}/{route}".TrimEnd('/');
                // "components/button.html" answers the address "components/button" on the static host, with no redirect.
                await SaveAsync(route.Length == 0 ? path + "/" : path, route.Length == 0 ? $"{mode.Segment}/index.html" : $"{mode.Segment}/{route}.html");
            }
        }

        foreach ((string path, _, _) in AgentFiles.Files())
        {
            await SaveAsync(path, path);
        }

        // The files of the application and of the package. A page asks for them under the base of its mode,
        // so each mode has its own copy; the static mode needs the script of Blazor and none of the runtime.
        string manifest = Path.Combine(AppContext.BaseDirectory, "Site.staticwebassets.endpoints.json");
        using (JsonDocument endpoints = JsonDocument.Parse(await File.ReadAllTextAsync(manifest)))
        {
            foreach (string asset in endpoints.RootElement.GetProperty("Endpoints").EnumerateArray()
                .Select(endpoint => endpoint.GetProperty("Route").GetString()!)
                .Where(asset => !asset.EndsWith(".gz", StringComparison.Ordinal) && !asset.EndsWith(".br", StringComparison.Ordinal))
                .Distinct())
            {
                bool runtime = asset.StartsWith("_framework/", StringComparison.Ordinal) && !asset.StartsWith("_framework/blazor.web.", StringComparison.Ordinal);
                await SaveAsync($"/{SiteMode.WebAssembly.Segment}/{asset}", $"{SiteMode.WebAssembly.Segment}/{asset}");
                if (!runtime)
                {
                    await SaveAsync($"/{SiteMode.Static.Segment}/{asset}", $"{SiteMode.Static.Segment}/{asset}");
                    await SaveAsync($"/{asset}", asset);
                }
            }
        }

        // The WebAssembly pages ask for one more file, the list of the application's files, which the host makes
        // as it runs and no manifest lists. Its address is among the endpoints of the application.
        foreach (string collection in ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints).OfType<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText ?? "")
            .Where(route => route.Contains("resource-collection", StringComparison.Ordinal) && route.EndsWith(".js", StringComparison.Ordinal))
            .Distinct())
        {
            string file = collection.TrimStart('/');
            await SaveAsync($"/{SiteMode.WebAssembly.Segment}/{file}", $"{SiteMode.WebAssembly.Segment}/{file}");
        }

        // The page a static host answers an address of no file with.
        using (HttpResponseMessage missing = await client.GetAsync("/static/not-found"))
        {
            await File.WriteAllBytesAsync(Path.Combine(folder, "404.html"), await missing.Content.ReadAsByteArrayAsync());
        }

        // An address with no mode goes to the static one. A static host has no redirect of its own for the root.
        await File.WriteAllTextAsync(Path.Combine(folder, "index.html"),
            "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>FluentCMS Components</title>" +
            "<meta http-equiv=\"refresh\" content=\"0; url=/static/\"><link rel=\"canonical\" href=\"/static/\"></head>" +
            "<body><a href=\"/static/\">FluentCMS Components</a></body></html>");

        await app.StopAsync();
        Console.WriteLine($"{count} files written to {folder}.");
    }
}
