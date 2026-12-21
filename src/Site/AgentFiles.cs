using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.Json;
using Site.Client;
using Site.Client.Docs;

namespace Site;

// What an agent reads: an index, the same documents in one file, one Markdown file for each document,
// a catalog and a skill. Every one is made from the Markdown of the package; none has prose of its own
// beyond the few lines that say what the files are.
public static class AgentFiles
{
    public static readonly IReadOnlyList<(string Route, string Title, string Lede)> SitePages =
    [
        ("", "Home", "What the library is, how to install it, and where to go next."),
        ("components", "Components", "Every component, by group, with its level and what it is for."),
        ("foundations/tokens", "Tokens", "The custom properties of the shipped stylesheet."),
        ("foundations/icons", "Icons", "The icon set, each name as it is written in Razor."),
        ("foundations/accessibility", "Accessibility", "The accessibility rules the library keeps."),
        ("screens", "Screens", "The sample screens of an admin, built from the components."),
        ("contribute", "Contribute", "How a component is added, and the decisions behind the library."),
        ("ai", "Use with AI", "How a coding agent reads the documents of the library."),
        ("find", "Find", "Find a component or a guide by a word."),
    ];

    private static readonly JsonSerializerOptions s_json = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public static string Index()
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"# {SiteInfo.Name}\n\n");
        text.Append(CultureInfo.InvariantCulture, $"> Blazor components for admin interfaces, version {SiteInfo.Version}. Static server-side rendering first: a component says whether it is Static, Native or Interactive, and what it does where no code runs in the browser.\n\n");
        text.Append(CultureInfo.InvariantCulture, $"Install with `{SiteInfo.InstallCommand}`. The package carries these same documents in its `docs/` folder, so an agent that has the package does not need this site. Every document in one file: [{SiteInfo.Address}/llms-full.txt]({SiteInfo.Address}/llms-full.txt). The catalog: [{SiteInfo.Address}/catalog.json]({SiteInfo.Address}/catalog.json). A skill for a coding agent: [{SiteInfo.Address}/skill/SKILL.md]({SiteInfo.Address}/skill/SKILL.md).\n");

        void Section(string title, IEnumerable<DocPage> pages)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n## {title}\n\n");
            foreach (DocPage page in pages)
            {
                text.Append(CultureInfo.InvariantCulture, $"- [{page.Title}]({SiteInfo.Address}{page.MarkdownAddress}): {page.Lede}\n");
            }
        }

        Section("Get started", DocStore.Guides("Get started"));
        foreach (string group in DocStore.ComponentGroups)
        {
            Section($"Components: {group}", DocStore.Components.Where(page => page.Group == group));
        }

        Section("Patterns", DocStore.Guides("Patterns"));
        Section("Screens", DocStore.Guides("Screens"));
        Section("Contribute", DocStore.Guides("Contribute"));
        return text.ToString();
    }

    public static string Full()
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"# {SiteInfo.Name} {SiteInfo.Version}\n\nEvery document of the package, one after another. Each begins with a line that names its address.\n");
        foreach (DocPage page in DocStore.All)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n\n---\n\nSource: {SiteInfo.Address}{page.MarkdownAddress}\n\n{page.Source.Trim()}\n");
        }

        return text.ToString();
    }

    public static string Catalog()
    {
        var entries = DocStore.All.Select(page => new
        {
            id = page.Id,
            kind = page.Kind,
            title = page.Title,
            group = page.Group,
            lede = page.Lede,
            level = page.Level,
            components = page.Components,
            headings = MarkdownRenderer.Render(page).Headings.Where(heading => heading.Level == 2).Select(heading => heading.Text),
            markdown = page.PackagePath,
            url = $"{SiteInfo.Address}/static/{page.Id}",
            markdownUrl = $"{SiteInfo.Address}{page.MarkdownAddress}",
        }).Cast<object>().Concat(SitePages.Select(page => new
        {
            id = page.Route,
            kind = "site",
            title = page.Title,
            lede = page.Lede,
            url = $"{SiteInfo.Address}/static/{page.Route}",
        }));

        return JsonSerializer.Serialize(
            new { package = "FluentCMS.Components", version = SiteInfo.Version, pages = entries },
            s_json);
    }

    public static string Sitemap()
    {
        var text = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");
        foreach (string route in Routes())
        {
            text.Append(CultureInfo.InvariantCulture, $"  <url><loc>{SiteInfo.Address}/static/{route}</loc></url>\n");
        }

        return text.Append("</urlset>\n").ToString();
    }

    // The skill is the short contract an agent keeps loaded: the rules of the library, and how to find the page
    // of a component. The rules are the ones the guides state; the list is the catalog.
    public static string Skill()
    {
        var text = new StringBuilder();
        text.Append("---\nname: fluentcms-components\n");
        text.Append("description: Build Blazor admin interfaces with the FluentCMS.Components package. Use when a project references FluentCMS.Components or when Razor markup has Fl* components or fl-* classes.\n");
        text.Append(CultureInfo.InvariantCulture, $"metadata:\n  version: {SiteInfo.Version}\n---\n\n");
        text.Append(CultureInfo.InvariantCulture, $"# {SiteInfo.Name} {SiteInfo.Version}\n\n");
        text.Append("## Where the documents are\n\n");
        text.Append("1. In a project that has the package, read `docs/components/<name>.md` and `docs/guides/<name>.md` in the restored package folder, `~/.nuget/packages/fluentcms.components/<version>/docs/`. They are the documents of the version the project uses.\n");
        text.Append(CultureInfo.InvariantCulture, $"2. Otherwise fetch `{SiteInfo.Address}/llms.txt` for the index and `{SiteInfo.Address}/llms/components/<name>.md` for one page.\n\n");
        text.Append("## Rules\n\n");
        text.Append("- Read the page of a component before you write it. Do not guess a parameter: each page has a Parameters table and a Throws list.\n");
        text.Append("- Every component and type begins with `Fl`; every class and custom property with `fl-` and `--fl-`. Do not invent a name with that prefix.\n");
        text.Append("- A page says its level. Static works with no code in the browser. Native needs the script of the package, not a render mode. Interactive needs an interactive render mode, and its page has a Static fallback section. Do not add a render mode to a page for a Static or Native component.\n");
        text.Append("- Load the one stylesheet, `_content/FluentCMS.Components/fluentcms-components.css`, and call `AddFluentCmsComponents()`. See the guide Setting up a host.\n");
        text.Append("- Layout is CSS patterns on plain HTML (`fl-stack`, `fl-cluster`, `fl-page-header`, `fl-toolbar`), not wrapper components and not utility classes. See the guide CSS patterns.\n");
        text.Append("- Colours, sizes and spacing come from the `--fl-*` tokens. Theme with `data-fl-theme` and `data-fl-density`; do not hard-code a colour. See the guide Theming.\n");
        text.Append("- An icon is `<FlIcon Icon=\"FlIcons.Name\" />`, and an icon-only button needs a `Label`.\n");
        text.Append("- A button is an action and a link is a destination: give `FlButton` an `Href` for a destination.\n");
        text.Append("- The library has no charts, scheduler, rich text editor, page layout system or validation framework. Do not look for one.\n\n");
        text.Append("## Guides\n\n");
        foreach (DocPage page in DocStore.All.Where(page => page.Kind == "guide"))
        {
            text.Append(CultureInfo.InvariantCulture, $"- `{page.PackagePath}`: {page.Title}. {page.Lede}\n");
        }

        text.Append("\n## Components\n");
        foreach (string group in DocStore.ComponentGroups)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n### {group}\n\n");
            foreach (DocPage page in DocStore.Components.Where(page => page.Group == group))
            {
                text.Append(CultureInfo.InvariantCulture, $"- `{page.PackagePath}`: {string.Join(", ", page.Components.Select(name => $"`{name}`"))}. {page.Level}. {page.Lede}\n");
            }
        }

        return text.ToString();
    }

    // Every address of a page, without its mode. The export and the sitemap share it.
    public static IEnumerable<string> Routes() =>
        SitePages.Select(page => page.Route).Where(route => route != "find")
            .Concat(DocStore.All.Select(page => page.Id))
            .Append("find");

    public static IEnumerable<(string Path, string ContentType, Func<string> Content)> Files()
    {
        yield return ("/llms.txt", "text/plain; charset=utf-8", Index);
        yield return ("/llms-full.txt", "text/plain; charset=utf-8", Full);
        yield return ("/catalog.json", "application/json; charset=utf-8", Catalog);
        yield return ("/sitemap.xml", "application/xml; charset=utf-8", Sitemap);
        yield return ("/skill/SKILL.md", "text/markdown; charset=utf-8", Skill);
        yield return ("/robots.txt", "text/plain; charset=utf-8", () => $"User-agent: *\nAllow: /\n\nSitemap: {SiteInfo.Address}/sitemap.xml\n");
        foreach (DocPage page in DocStore.All)
        {
            yield return (page.MarkdownAddress, "text/markdown; charset=utf-8", () => page.Source);
        }
    }
}
