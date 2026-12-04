using System.Text;

namespace Docs.Client.Content;

internal static class SiteContent
{
    public static string Index(DocCatalog catalog, DocPage page, bool includeHtmlLinks)
    {
        var text = new StringBuilder().AppendLine($"# {page.Title}").AppendLine().AppendLine(page.Summary);
        if (page.Route == "")
        {
            text.AppendLine().AppendLine($"This site documents [FluentCMS.Components {catalog.Version}]({catalog.PackageUrl}). Before 1.0, a minor release can change the API.")
                .AppendLine().AppendLine("```sh").AppendLine(catalog.InstallCommand).AppendLine("```")
                .AppendLine().AppendLine("Add the package in the project that renders your components. Start with the [host setup guide](guides/setting-up-a-host.md). The reference comes from the installed package, not the current development branch.");
        }
        else
        {
            text.AppendLine().AppendLine("Search by title, route, group or purpose. An empty search lists every page. These are the guides and references available in this edition, not the full library catalog.");
            if (includeHtmlLinks) text.AppendLine().AppendLine("[Search the site for Dialog](/static/find?q=dialog).");
        }

        foreach (var group in catalog.Pages.Where(p => p != page).GroupBy(p => p.Group))
        {
            text.AppendLine().AppendLine("## " + group.Key).AppendLine();
            foreach (var item in group)
            {
                text.Append($"- [{item.Title}]({DocCatalog.FileName(item)})");
                if (includeHtmlLinks) text.Append($" · [HTML](/static/{item.Route})");
                text.AppendLine(": " + item.Summary);
            }
        }
        if (page.Route == "")
        {
            text.AppendLine().AppendLine("## Read the levels").AppendLine();
            foreach (var (name, description) in catalog.Levels)
                text.AppendLine($"- **{name}**: {description}");
            text.AppendLine().AppendLine("[Read the render modes guide](guides/render-modes.md).");
        }
        return text.AppendLine().AppendLine($"[Markdown index](/llms.txt) · [Package source at this version]({catalog.RepositoryUrl})")
            .ToString().ReplaceLineEndings("\n");
    }

    public static string Samples(IReadOnlyList<ComponentExample> examples, string? instructions)
    {
        var text = new StringBuilder("## Examples\n\nThese compiled site examples replace the Gallery excerpts in the packaged reference. Each listing is the complete component shown on the site.\n\n");
        if (examples.Any(example => example.LinkedParameters.Count > 0))
            text.Append("Choose a name in the [Parameters table](#parameters) to jump to its example.\n\n");
        foreach (var example in examples)
        {
            text.Append("### ").Append(example.Title).Append("\n\n").Append(example.Description)
                .Append("\n\n`").Append(example.FileName).Append("`\n\n```razor\n").Append(example.Source);
            if (!example.Source.EndsWith('\n')) text.Append('\n');
            text.Append("```\n\n");
        }
        if (instructions is not null) text.Append(instructions).Append("\n\n");
        return text.ToString();
    }

    public static string DialogInstructions(string install) => $$"""
        **Try the review.** This site uses one compiled example in place of the Gallery snippets in the packaged reference. Press **Open example** to open **Review changes**. The native buttons name the dialog with `commandfor`; the browser handles `command="show-modal"` and `command="close"` even in static SSR with JavaScript off. Focus starts on **Done**, and Tab stays inside the modal. Press Done or Escape to close. Focus returns to the opener; the package script covers browsers that would otherwise leave focus on the page.

        On a static page, **Close callbacks: 0** stays at zero. Once Server or WebAssembly is interactive, `@bind-Open` keeps the component state in sync through `OpenChanged`. `OnClose` increments **Close callbacks: N** when the reader closes the dialog. It does not say which control closed it. A close callback is not confirmation: neither button saves or approves changes.

        **Use it in a fresh host**

        1. With the .NET 10 SDK, create an empty Blazor Web App. The Auto template registers both interactive modes. From a terminal:

           ```sh
           dotnet new blazor --empty --interactivity Auto --all-interactive --framework net10.0 -n DialogHost -o DialogHost
           cd DialogHost/DialogHost.Client
           {{install}}
           ```

        2. Add `@using FluentCMS.Components` to `DialogHost.Client/_Imports.razor` and `DialogHost/Components/_Imports.razor`. In **both** `Program.cs` files, add `using FluentCMS.Components;` and call `builder.Services.AddFluentCmsComponents();` before `builder.Build()`.
        3. In `DialogHost/Components/App.razor`, put `<link rel="stylesheet" href="@Assets["_content/FluentCMS.Components/fluentcms-components.css"]" />` before the app stylesheet. Change the opening body tag to `<body class="fl-root">`. Keep the template's `_framework/blazor.web.js` script: it loads the package initializer. Do not add a separate library script.
        4. Save the complete example as `DialogHost.Client/Pages/DialogExample.razor`, beside `Home.razor`. Add `<DialogExample />` to that home page, leaving its `@page "/"` directive in place. The example is a component, not another routed page.
        5. From the solution folder (`cd ..` from the client), run `dotnet run --project DialogHost`. Visit the address printed by the server. To try static SSR, remove `@rendermode` from **both** `Routes` and `HeadOutlet` in the server's `Components/App.razor`. To try each interactive mode explicitly, set `@rendermode="InteractiveServer"` or `@rendermode="InteractiveWebAssembly"` on both. Reload after changing modes; wait for interactivity before checking callbacks.

        See [Set up a host application](../guides/setting-up-a-host.md) and [Choose render modes](../guides/render-modes.md#the-three-modes) for the full setup.
        """;
}
