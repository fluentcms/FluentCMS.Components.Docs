using System.Text.RegularExpressions;
using System.Xml.Linq;
using Docs.Client.Content;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Microsoft.AspNetCore.Components;

var catalog = new DocCatalog();
string[] routes = ["", "find", "guides/setting-up-a-host", "guides/theming", "guides/render-modes", "guides/forms",
    "components/dialog", "components/button", "components/app-shell", "components/command-palette", "components/icon", "components/split-button",
    "components/menu", "components/avatar", "components/badge", "components/tag", "components/card", "components/alert"];

DocPage Page(string route) => catalog.Get(route) ?? throw new Exception($"Missing route: {route}");
static string Href(string route)
{
    var parts = route.Split('#', 2);
    return $"/wasm/{parts[0]}?theme=dark&dir=rtl" + (parts.Length == 2 ? $"#{parts[1]}" : "");
}
static string Resource(string name)
{
    using var stream = typeof(DocCatalog).Assembly.GetManifestResourceStream($"Docs.Content/{name}");
    using var reader = new StreamReader(stream ?? throw new Exception($"Missing embedded {name}"));
    return reader.ReadToEnd();
}
static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

Check(catalog.Pages.Select(p => p.Route).SequenceEqual(routes), "Only the reviewed site routes, in navigation order, without duplicates");
Check(Page("").Title == "FluentCMS Components" && Page("find").Title == "Find", "Site pages have public titles");
var homeMd = catalog.Markdown(Page(""));
Check(homeMd.Contains("## Read the levels") && catalog.Levels.Select(level => level.Name).SequenceEqual(["Static", "Native", "Interactive"])
    && catalog.Levels.All(level => level.Description.Length > 0 && homeMd.Contains($"**{level.Name}**: {level.Description}")), "Home Markdown explains all three levels using the shared definitions");
Check(catalog.Get("components/not-shipped") is null, "Missing routes do not return a substitute page");
Check(catalog.Search("  ").SequenceEqual(catalog.Pages) && catalog.Search("  DIALOG ").Contains(Page("components/dialog"))
    && catalog.Search("nonexistentword").Count == 0, "Find uses the site index and trims queries");
foreach (var typeName in new[] { "FlMenu", "FlMenuItem", "FlMenuGroup", "FlMenuSeparator" })
    Check(catalog.Search(typeName).Contains(Page("components/menu")), $"Find discovers the Menu reference by {typeName}");
Check(catalog.Search("FlBadge").Single().Route == "components/badge", "Badge has one reference");

var manifest = XDocument.Parse(Resource("fluentcms.components.nuspec")).Root!;
var ns = manifest.Name.Namespace;
var metadata = manifest.Element(ns + "metadata")!;
var repository = metadata.Element(ns + "repository")!;
var sha = (string)repository.Attribute("commit")!;
var repo = (string)repository.Attribute("url")!;
var blob = $"{repo}/blob/{sha}";
Check(catalog.Version == (string?)metadata.Element(ns + "version") && catalog.InstallCommand == $"dotnet add package FluentCMS.Components --version {catalog.Version}", "Exact nuspec version is installable");
Check(catalog.RepositoryUrl == $"{repo}/tree/{sha}" && catalog.PackageUrl.EndsWith($"/FluentCMS.Components/{catalog.Version}"), "Repository and package links identify the installed release");

var pipeline = new MarkdownPipelineBuilder().UsePipeTables().UseAutoIdentifiers(AutoIdentifierOptions.GitHub).Build();
var htmlByPage = catalog.Pages.ToDictionary(p => p, p => catalog.RenderHtml(p, Href));
var markdownAnchors = catalog.Pages.ToDictionary(p => p, p => Markdown.Parse(catalog.Markdown(p), pipeline)
    .Descendants<HeadingBlock>().Select(h => h.GetAttributes().Id).OfType<string>().ToHashSet(StringComparer.Ordinal));
var expectedExamples = new Dictionary<string, string[]>
{
    ["components/dialog"] = ["live-example"],
    ["components/button"] = ["default-buttons", "sizes", "danger-buttons", "icons", "directional-icons", "full-width", "states", "saving-a-draft", "toggle-buttons", "content-and-attributes", "actions-and-links", "form"],
    ["components/app-shell"] = ["without-navigation"],
    ["components/command-palette"] = ["palette-items", "palette-search", "palette-fallback"],
    ["components/icon"] = ["icon-sizes", "decorative-and-named-icons", "directional-arrows", "loading-indicator"],
    ["components/split-button"] = ["actions-and-menus", "split-button-sizes", "links-and-alternatives", "form-actions", "busy-and-disabled"],
    ["components/menu"] = ["open-a-menu", "links-and-form-actions", "item-details", "checked-items-and-choices", "unavailable-actions"],
    ["components/avatar"] = ["initials-and-categories", "avatar-sizes", "image-and-icon", "names-and-groups"],
    ["components/badge"] = ["status-tones", "dots-and-icons", "counts-and-codes"],
    ["components/tag"] = ["plain-tags", "tags-in-a-list", "remove-with-a-form", "remove-with-a-callback"],
    ["components/card"] = ["titled-sections", "actions-and-footer", "flush-content", "linked-card"],
    ["components/alert"] = ["alert-tones", "message-and-actions", "live-announcements", "dismiss-with-a-form", "dismiss-with-a-callback"]
};
var linkedRows = 0;
foreach (var page in catalog.Pages)
{
    var markdown = catalog.Markdown(page);
    var html = htmlByPage[page];
    var path = page.Route == "" ? "index" : page.Route;
    Check(catalog.MarkdownPath(page) == $"/llms/{path}.md" && markdown.StartsWith($"# {page.Title}"), $"Markdown path and title: {path}");
    Check(!html.Contains("<h1") && !string.IsNullOrWhiteSpace(page.Summary), $"Body and index summary: {path}");
    var headings = catalog.Headings(page);
    Check(headings.Count == html.Split("<h2 ").Length - 1 && headings.All(h => html.Contains($"<h2 id=\"{h.Id}\"") && h.Title.Length != 0), $"On-page links match the HTML H2s: {path}");
    var examples = catalog.Examples(page);
    Check(examples.Select(e => e.Id).SequenceEqual(expectedExamples.GetValueOrDefault(page.Route) ?? []), $"Registered live examples in order: {path}");

    foreach (var link in Markdown.Parse(markdown, pipeline).Descendants<LinkInline>())
    {
        var url = link.Url!;
        Check(!url.StartsWith($"{repo}/blob/main/") && !url.StartsWith($"{repo}/tree/main/"), $"No mutable source: {url}");
        if (url.StartsWith('/') || Uri.TryCreate(url, UriKind.Absolute, out _)) continue;
        var resolved = new Uri(new Uri("https://example.test" + catalog.MarkdownPath(page)), url);
        var target = catalog.Pages.SingleOrDefault(p => catalog.MarkdownPath(p) == resolved.AbsolutePath);
        Check(target is not null, $"Portable Markdown link from {path}: {url}");
        if (resolved.Fragment.Length > 0)
        {
            var anchor = resolved.Fragment[1..];
            Check(markdownAnchors[target!].Contains(anchor), $"Fragment reaches a standalone Markdown heading from {path}: {url}");
            Check(htmlByPage[target!].Contains($"id=\"{anchor}\"") || catalog.Examples(target!).Any(e => e.Id == anchor), $"Fragment names a rendered section from {path}: {url}");
        }
    }

    if (!path.Contains('/'))
    {
        Check(markdown.Contains("components/dialog.md") && markdown.Contains("/static/"), $"Site index has Markdown and HTML destinations: {path}");
        Check(!markdown.Contains('\r'), $"Identical generated Markdown line endings on server and WASM: {path}");
        continue;
    }
    var original = Resource(path + ".md");
    Check(html.Contains("<table") && html.Contains(blob + "/docs/" + path + ".md"), $"Packed table and attribution: {path}");
    const string region = "<div class=\"docs-table-scroll\" tabindex=\"0\" role=\"region\" aria-label=\"Reference table\">";
    var linesJoined = html.ReplaceLineEndings("");
    var tableCount = linesJoined.Split("<table").Length - 1;
    Check(linesJoined.Split(region + "<table").Length - 1 == tableCount && linesJoined.Split("</table></div>").Length - 1 == tableCount
        && !markdown.Contains(region), $"Keyboard-scrollable region around each actual HTML table only: {path}");
    Check(catalog.SourceUrl(page)?.StartsWith(blob + "/") is true, $"Pinned source: {path}");
    if (expectedExamples.TryGetValue(path, out var ids))
    {
        bool previewFirst = path is not ("components/dialog" or "components/app-shell" or "components/command-palette");
        Check(DocCatalog.UsesStackedExamples(page) == previewFirst, $"The page uses its reviewed example layout: {path}");
        var examplesStart = original.IndexOf("## Examples", StringComparison.Ordinal);
        var parameters = original.IndexOf("## Parameters", StringComparison.Ordinal);
        var seeAlso = original.IndexOf("## See also", StringComparison.Ordinal);
        var plainContract = previewFirst
            ? Regex.Replace(markdown, @"(?m)^\| \[(`[^`\r\n|]+`)\]\(#[\w-]+\) \|", "| $1 |")
            : markdown;
        Check(markdown.StartsWith(original[..examplesStart], StringComparison.Ordinal) && plainContract.Contains(original[parameters..seeAlso]), $"Packed contract around the sample section, apart from links on parameter names: {path}");
        Check(!html.Contains("id=\"examples\"") && !html.Contains("<pre><code class=\"language-razor\""), $"No unpaired sample listings in the rendered package body: {path}");
        Check(Markdown.Parse(markdown).Descendants<FencedCodeBlock>().Count(b => b.Info == "razor") == ids.Length, $"One Razor fence per live example: {path}");
        foreach (var example in examples)
        {
            Check(typeof(IComponent).IsAssignableFrom(example.ComponentType) && example.ComponentType.Assembly == typeof(DocCatalog).Assembly
                && example.FileName == example.ComponentType.Name + ".razor", $"The example names its compiled component: {example.Id}");
            var sample = Resource(example.FileName);
            var fence = "```razor\n" + sample + (sample.EndsWith('\n') ? "" : "\n") + "```";
            Check(example.Source == sample && markdown.Split(fence, StringSplitOptions.None).Length == 2, $"Exactly one unmodified source fence: {example.FileName}");
            Check(example.Title.Length > 0 && example.Description.Length > 0 && markdown.Contains("### " + example.Title + "\n")
                && markdown.Contains(example.Description) && markdown.Contains($"`{example.FileName}`"), $"Sample context is shared with the HTML edition: {example.Id}");
        }
        if (previewFirst)
            linkedRows += CheckParameterExamples(page, original, markdown, html, examples, markdownAnchors[page]);
        continue;
    }
    foreach (var block in Markdown.Parse(original).Descendants<FencedCodeBlock>())
    {
        var fenced = original.Substring(block.Span.Start, block.Span.Length);
        if (path == "guides/setting-up-a-host" && fenced.Contains("--prerelease")) continue;
        Check(markdown.Contains(fenced, StringComparison.Ordinal), $"Fenced bytes changed at {path}:{block.Line + 1}");
    }
}

var setup = Page("guides/setting-up-a-host");
var hostHtml = catalog.RenderHtml(setup, Href);
Check(hostHtml.Contains("/wasm/guides/theming?theme=dark&amp;dir=rtl#your-own-rules-and-the-cascade-layers")
    && hostHtml.Contains("/wasm/guides/setting-up-a-host?theme=dark&amp;dir=rtl#what-the-template-brings"), "Cross-page and self fragments keep the caller's mode and settings");
var hostMd = catalog.Markdown(setup);
Check(hostMd.Contains(catalog.InstallCommand) && !hostMd.Contains("--prerelease") && hostMd.Contains("(theming.md#your-own-rules-and-the-cascade-layers)"), "Pinned setup and relative guide link");
var floatingPackage = catalog.PackageUrl[..catalog.PackageUrl.LastIndexOf('/')];
Check(hostHtml.Contains($"href=\"{catalog.PackageUrl}\"") && !hostHtml.Contains($"href=\"{floatingPackage}\"")
    && hostMd.Contains($"({catalog.PackageUrl})") && !hostMd.Contains($"({floatingPackage})"), "Both setup editions link to this NuGet release, not the floating package page");
const string sdkDownload = "https://dotnet.microsoft.com/download";
Check(hostHtml.Contains($"href=\"{sdkDownload}\"") && hostMd.Contains($"({sdkDownload})"), "The unrelated SDK download link stays unchanged");
foreach (var path in new[] { "gallery/Gallery/Components/App.razor", "docs/decisions/0003-script-policy.md", "docs/components/README.md" })
    Check(hostHtml.Contains($"{blob}/{path}") && hostMd.Contains($"{blob}/{path}"), $"Resolve from the packed article: {path}");

var dialog = Page("components/dialog");
var dialogMd = catalog.Markdown(dialog);
var dialogHtml = catalog.RenderHtml(dialog, Href);
var source = Resource("DialogExample.razor");
Check(source == catalog.DialogSource && dialogMd.Contains("```razor\n" + source, StringComparison.Ordinal), "Markdown embeds the complete compiled example, byte for byte");
Check(!dialogMd.Contains("### Confirmation") && !dialogHtml.Contains("id=\"examples\"") && !dialogHtml.Contains("Open example"), "Only the UI renders the live example on the HTML page");
Check(catalog.SourceUrl(dialog) == blob + "/src/FluentCMS.Components/Overlays/FlDialog.razor", "Link to the actual component source");
var instructions = catalog.DialogInstructionsHtml(Href);
Check(instructions.Contains(catalog.InstallCommand) && dialogMd.Contains(catalog.InstallCommand), "Both paste instructions install the documented version");
Check(new[] { instructions, dialogMd }.All(text => text.Split('\n').Any(line => line.Contains("dotnet new blazor ") && line.Contains("--framework net10.0"))), "Both fresh-host commands select net10.0 explicitly");
foreach (var term in new[] { "--interactivity Auto --all-interactive", "_Imports.razor", "fl-root", "blazor.web.js", "AddFluentCmsComponents", "DialogExample.razor", "Routes", "HeadOutlet", "InteractiveWebAssembly", "OpenChanged", "OnClose", "Escape" })
    Check(instructions.Contains(term) && dialogMd.Contains(term), $"Same paste instructions in both editions: {term}");
Check(instructions.Contains("&lt;DialogExample /&gt;") && dialogMd.Contains("<DialogExample />"), "Paste and use the component, not a second page route");
var samples = catalog.Pages.SelectMany(catalog.Examples).ToArray();
var embeddedSamples = typeof(DocCatalog).Assembly.GetManifestResourceNames().Where(name => name.StartsWith("Docs.Content/") && name.EndsWith(".razor"));
Check(samples.Select(s => s.ComponentType).Distinct().Count() == samples.Length
    && samples.Select(s => "Docs.Content/" + s.FileName).Order().SequenceEqual(embeddedSamples.Order()), "Each embedded sample is registered exactly once");
var button = Page("components/button");
var opening = catalog.Examples(button).Take(2).ToArray();
Check(opening.Select(e => e.Title).SequenceEqual(["Default buttons", "Sizes"])
    && opening.All(e => e.Source.TrimEnd().ReplaceLineEndings("\n").Split('\n') is { Length: 3 } lines
        && lines.All(line => line.StartsWith("<FlButton", StringComparison.Ordinal))), "The opening Button examples each show three explicit Razor lines");
var buttonGallery = blob + "/gallery/Gallery.Client/Pages/Button.razor";
Check(htmlByPage[button].Contains(buttonGallery) && catalog.Markdown(button).Contains(buttonGallery), "Both Button editions link to the Gallery for this release");
var menuMarkdown = catalog.Markdown(Page("components/menu")).ReplaceLineEndings("\n");
foreach (var (group, parameter, anchor) in new[]
{
    ("FlMenu", "Label", "open-a-menu"), ("FlMenu", "ChildContent", "open-a-menu"),
    ("FlMenuItem", "ChildContent", "item-details"), ("FlMenuItem", "Icon, IconEnd", "item-details"),
    ("FlMenuItem", "AdditionalAttributes", "links-and-form-actions"),
    ("FlMenuGroup and FlMenuSeparator", "Label", "checked-items-and-choices"),
    ("FlMenuGroup and FlMenuSeparator", "ChildContent", "checked-items-and-choices")
})
{
    var section = Regex.Match(menuMarkdown, $@"(?ms)^### {Regex.Escape(group)}\n(?<rows>.*?)(?=^#|\z)");
    Check(section.Groups["rows"].Value.Contains($"| [`{parameter}`](#{anchor}) |"), $"{group}.{parameter} points to its own behavior");
}
Check(catalog.Examples(Page("components/app-shell")).Single().FileName == "AppShellExample.razor" && catalog.Examples(dialog).Single().Source == catalog.DialogSource, "Isolated shell and paste-tested dialog use their canonical files");
var guideHtml = htmlByPage[Page("guides/render-modes")];
Check(guideHtml.Contains("&lt;FlButton") && !guideHtml.Contains("<FlButton"), "Guide example markup is code, not rendered HTML");
Console.WriteLine($"Content checks passed: {catalog.Pages.Count} pages, {samples.Length} compiled examples and exact source fences, {linkedRows} packed parameter rows linked to examples, package provenance, headings, table regions and Dialog paste instructions.");

static int CheckParameterExamples(DocPage page, string released, string standalone, string html, IReadOnlyList<ComponentExample> examples, HashSet<string> anchors)
{
    static string Parameters(string markdown) => markdown[markdown.IndexOf("## Parameters", StringComparison.Ordinal)..markdown.IndexOf("## Keyboard and ARIA", StringComparison.Ordinal)];
    var names = Regex.Matches(Parameters(released), @"(?m)^\| `([^`\r\n|]+)` \|").Select(m => m.Groups[1].Value).ToArray();
    var links = Regex.Matches(Parameters(standalone), @"(?m)^\| \[`([^`\r\n|]+)`\]\(#([\w-]+)\) \|")
        .Select(m => (Name: m.Groups[1].Value, Anchor: m.Groups[2].Value)).ToArray();
    Check(names.Length > 0 && names.SequenceEqual(links.Select(l => l.Name)), $"Every released parameter row is linked, in published order: {page.Route}");

    var tableHtml = html[html.IndexOf("<h2 id=\"parameters\"", StringComparison.Ordinal)..html.IndexOf("<h2 id=\"keyboard-and-aria\"", StringComparison.Ordinal)];
    var tables = Regex.Matches(tableHtml, @"<table\b[^>]*>[\s\S]*?</table>");
    Check(tables.Count == (page.Route == "components/menu" ? 3 : 1), $"Expected parameter table groups: {page.Route}");
    var usedHeaders = new HashSet<string>();
    var index = 0;
    foreach (Match table in tables)
    {
        var headers = Regex.Matches(table.Value, "<th\\b(?=[^>]*\\bid=\"([^\"]+)\")(?=[^>]*\\bscope=\"col\")[^>]*>");
        Check(headers.Count == 4 && headers.All(h => usedHeaders.Add(h.Groups[1].Value)), $"Unique scoped column headers: {page.Route}");
        var rows = Regex.Matches(table.Value, @"<tbody>[\s\S]*?</tbody>").Single().Value.Split("</tr>").Length - 1;
        foreach (Match header in headers)
            Check(Regex.Matches(table.Value, $"<td\\b[^>]*\\bheaders=\"{Regex.Escape(header.Groups[1].Value)}\"").Count == rows, $"Reflowed cells keep their own table headers: {page.Route}");
        for (var n = 0; n < rows; n++)
        {
            var (name, anchor) = links[index++];
            Check(examples.Any(e => e.Id == anchor) && anchors.Contains(anchor), $"{page.Route}: {name} has a live sample and a real Markdown heading");
            Check(table.Value.Contains($"href=\"/wasm/{page.Route}?theme=dark&amp;dir=rtl#{anchor}\"><code>{name}</code></a>"), $"{page.Route}: {name} links to the same example in its owning HTML table");
        }
    }
    Check(index == links.Length, $"Read every parameter in {page.Route}");
    return links.Length;
}
