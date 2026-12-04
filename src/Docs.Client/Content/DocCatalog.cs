using System.Diagnostics.CodeAnalysis;
using System.Xml.Linq;
using Docs.Client.Examples;
using FluentCMS.Components;
using Microsoft.AspNetCore.Components;

namespace Docs.Client.Content;

public record DocPage(string Route, string Title, string Group, string Summary, string ComponentNames = "");

public sealed partial class DocCatalog
{
    private const string Dialog = "components/dialog";
    private const string Setup = "guides/setting-up-a-host";
    private static readonly (string Route, string? ComponentFile)[] Articles =
    [
        (Setup, null), ("guides/theming", null), ("guides/render-modes", null), ("guides/forms", null),
        (Dialog, "Overlays/FlDialog.razor"), ("components/button", "Foundations/FlButton.razor"),
        ("components/app-shell", "Layout/FlAppShell.razor"), ("components/command-palette", "Overlays/FlCommandPalette.razor"),
        ("components/icon", "Foundations/FlIcon.razor"), ("components/split-button", "Overlays/FlSplitButton.razor"),
        ("components/menu", "Overlays/FlMenu.razor"), ("components/avatar", "Data/FlAvatar.razor"),
        ("components/badge", "Data/FlBadge.razor"), ("components/tag", "Data/FlTag.razor"),
        ("components/card", "Layout/FlCard.razor"), ("components/alert", "Feedback/FlAlert.razor")
    ];

    private sealed record Edition(string Body, string Markdown, IReadOnlyList<(string Id, string Title)> Headings);
    private readonly Dictionary<string, Edition> _editions = [];
    private readonly Dictionary<string, string> _sourceUrls = [];
    private readonly Dictionary<string, IReadOnlyList<ComponentExample>> _examples = new()
    {
        [Dialog] = [Sample<DialogExample>("live-example", "Live example", "Open the review, then close it with Done or Escape. Compare the close callback count in static and interactive modes.")],
        ["components/button"] =
        [
            Row<ButtonVariantsExample>("default-buttons", "Default buttons", "Use primary for the main action. Secondary is the default; subtle gives a supporting action less emphasis.", nameof(FlButton.Variant)),
            Row<ButtonSizesExample>("sizes", "Sizes", "The same action in small, medium and large. Medium is the default.", nameof(FlButton.Size)),
            Row<ButtonDangerExample>("danger-buttons", "Danger buttons", "Use Danger for a destructive action at any emphasis. These buttons show the three treatments without deleting anything.", nameof(FlButton.Danger)),
            Row<ButtonIconsExample>("icons", "Icons", "Use Icon before the label or IconEnd after it. An icon-only button needs a Label so it still has an accessible name.", nameof(FlButton.Icon), nameof(FlButton.IconEnd)),
            Sample<ButtonDirectionalIconsExample>("directional-icons", "Directional icons", "Compare the same arrow in left-to-right and right-to-left text. Either Next step button opens the review note; Back closes it.", nameof(FlButton.DirectionalIcon)),
            Sample<ButtonFullWidthExample>("full-width", "Full width", "In this start-aligned stack, the regular button fits its label. The two Block buttons fill the available width.", nameof(FlButton.Block)),
            Sample<ButtonStatesExample>("states", "States", "Hover, focus or hold Default to see a temporary state; a toggle stays selected after release. Busy stays focusable, while Disabled leaves the tab order."),
            Sample<ButtonSaveDraftExample>("saving-a-draft", "Saving a draft", "Disabled prevents saving until the draft is reviewed. Busy keeps the button focusable without starting a second save. Try both in an interactive mode; this example only counts simulated saves.", nameof(FlButton.Busy), nameof(FlButton.Disabled)),
            Sample<ButtonToggleExample>("toggle-buttons", "Toggle buttons", "Bold starts selected and Italic starts off. The host owns each pressed state; click to change it once .NET is interactive. The accessible names stay the same.", nameof(FlButton.Pressed)),
            Sample<ButtonContentAndAttributesExample>("content-and-attributes", "Content and attributes", "ChildContent supplies the attachment label and badge; Label names the icon-only button. Both use AdditionalAttributes to open the same file list without JavaScript.", nameof(FlButton.ChildContent), nameof(FlButton.AdditionalAttributes), nameof(FlButton.IconOnly), nameof(FlButton.Label)),
            Sample<ButtonActionsAndLinksExample>("actions-and-links", "Actions and links", "Counting clicks needs an interactive render mode. The details link works without script; the busy link stays focusable, but neither unavailable link can navigate.", nameof(FlButton.Href), nameof(FlButton.OnClick)),
            Sample<ButtonFormExample>("form", "Form", "Edit the draft title and submit it with a native GET, or reset the field to its starting value. The busy and disabled controls cannot submit or reset the form.", nameof(FlButton.Type))
        ],
        ["components/app-shell"] = [Sample<AppShellExample>("without-navigation", "Without navigation", "A workspace awaiting an invitation has no navigation yet. Tab to its skip link and press Enter to move to the main region; no empty sidebar or menu button is drawn.")],
        ["components/command-palette"] =
        [
            Sample<PaletteItemsExample>("palette-items", "Palette items", "Choose a command to change the review status. In static rendering the opener offers a GET search of this site's Find page instead. In your host, set SearchAction to your results page."),
            Sample<PaletteSearchExample>("palette-search", "Palette search", "Search by title or topic: publishing finds Release checklist. Select it to see the article name. Static rendering searches this site's Find page instead of running the callback; supply your own GET results page when adapting the example."),
            Sample<PaletteFallbackExample>("palette-fallback", "Palette fallback", "In static rendering, open the palette, enter a topic such as dialog and press Enter. The host reads q and lists matches on this page. The ordinary GET form works in every mode; interactive palette results link to the same search.")
        ],
        ["components/icon"] = IconExamples(),
        ["components/split-button"] = SplitButtonExamples(),
        ["components/menu"] = MenuExamples(),
        ["components/avatar"] = AvatarExamples(),
        ["components/badge"] = BadgeExamples(),
        ["components/tag"] = TagExamples(),
        ["components/card"] = CardExamples(),
        ["components/alert"] = AlertExamples()
    };
    private readonly Dictionary<string, DocPage> _index;
    private readonly DocLinks _links;
    private readonly string _dialogInstructions;

    public DocCatalog()
    {
        var root = XDocument.Parse(Read("fluentcms.components.nuspec")).Root!;
        var ns = root.Name.Namespace;
        var metadata = root.Element(ns + "metadata")!;
        var id = metadata.Element(ns + "id")!.Value;
        Version = metadata.Element(ns + "version")!.Value;
        var repository = metadata.Element(ns + "repository")!;
        var repo = repository.Attribute("url")!.Value.TrimEnd('/');
        var sha = repository.Attribute("commit")?.Value;
        if (sha is not { Length: 40 } || !sha.All(Uri.IsHexDigit))
            throw new InvalidDataException("The package nuspec must identify an immutable repository commit.");

        RepositoryUrl = $"{repo}/tree/{sha}";
        PackageUrl = $"https://www.nuget.org/packages/{id}/{Version}";
        InstallCommand = $"dotnet add package {id} --version {Version}";
        _dialogInstructions = SiteContent.DialogInstructions(InstallCommand);

        List<DocPage> pages =
        [
            new("", "FluentCMS Components", "Start here", metadata.Element(ns + "description")!.Value),
            new("find", "Find", "Start here", "Search the guides and component references on this site.")
        ];
        var originals = new Dictionary<string, string>();
        var galleryUrls = new Dictionary<string, string>();
        foreach (var (route, componentFile) in Articles)
        {
            var text = Read(route + ".md");
            var (title, summary) = DocMarkdown.Describe(text);
            var page = new DocPage(route, title, componentFile is null ? "Get started" : "Components", summary,
                componentFile is null ? "" : DocMarkdown.ComponentNames(text));
            pages.Add(page);
            originals.Add(route, text);
            var path = componentFile is null ? $"docs/{route}.md" : $"src/FluentCMS.Components/{componentFile}";
            _sourceUrls.Add(route, $"{repo}/blob/{sha}/{path}");
            if (componentFile is not null && UsesStackedExamples(page))
            {
                var name = Path.GetFileNameWithoutExtension(componentFile)[2..];
                galleryUrls.Add(route, $"{repo}/blob/{sha}/gallery/Gallery.Client/Pages/{name}.razor");
            }
        }
        Pages = pages.AsReadOnly();
        _index = pages.ToDictionary(page => page.Route, StringComparer.OrdinalIgnoreCase);
        _links = new DocLinks(repo, sha, PackageUrl, Pages);

        foreach (var page in Pages)
        {
            string body, markdown;
            if (originals.TryGetValue(page.Route, out var original))
            {
                body = markdown = original;
                if (page.Route == Setup)
                    body = markdown = DocMarkdown.PinInstall(original, InstallCommand);
                if (_examples.TryGetValue(page.Route, out var samples))
                {
                    var section = DocMarkdown.Section(original, "examples");
                    body = original.Remove(section.Start, section.Length);
                    markdown = body.Insert(section.Start, SiteContent.Samples(samples, page.Route == Dialog ? _dialogInstructions : null));
                }

                var attribution = $"\n\n[Packaged Markdown]({repo}/blob/{sha}/docs/{page.Route}.md)";
                if (page.Route.StartsWith("components/", StringComparison.Ordinal))
                    attribution += $" · [Component source]({SourceUrl(page)})";
                if (galleryUrls.TryGetValue(page.Route, out var gallery))
                    attribution += $" · [{page.Title} Gallery examples]({gallery})";
                body += attribution + "\n";
                markdown = DocMarkdown.Export(markdown, url => _links.Resolve(page, url, null)) + attribution + "\n";
                if (samples is not null && samples.Any(s => s.LinkedParameters.Count > 0))
                {
                    var targets = samples.SelectMany(s => s.LinkedParameters.Select(name => (Name: name, Anchor: s.Id)))
                        .ToDictionary(p => p.Name, p => p.Anchor, StringComparer.Ordinal);
                    body = DocMarkdown.LinkParameters(body, targets);
                    markdown = DocMarkdown.LinkParameters(markdown, targets);
                }
            }
            else
            {
                body = SiteContent.Index(this, page, includeHtmlLinks: false);
                markdown = SiteContent.Index(this, page, includeHtmlLinks: true);
            }
            _editions.Add(page.Route, new(body, markdown, DocMarkdown.Headings(body)));
        }
    }

    public IReadOnlyList<DocPage> Pages { get; }
    public IReadOnlyList<(string Name, string Description)> Levels { get; } = Array.AsReadOnly<(string, string)>(
    [
        ("Static", "Markup and CSS. Links and form submissions need no script."),
        ("Native", "Browser elements and the library’s script provide the behavior in static server-side rendering."),
        ("Interactive", "Server or WebAssembly interactivity provides the full behavior. The reference describes the static fallback.")
    ]);
    public string Version { get; }
    public string InstallCommand { get; }
    public string DialogSource => _examples[Dialog][0].Source;
    public string RepositoryUrl { get; }
    public string PackageUrl { get; }

    public DocPage? Get(string route) => _index.GetValueOrDefault(route.Trim('/'));

    public IReadOnlyList<DocPage> Search(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return Pages;
        var terms = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return Pages.Where(page =>
        {
            var text = $"{page.Title} {page.Route} {page.Group} {page.Summary} {page.ComponentNames}";
            return terms.All(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
        }).ToList().AsReadOnly();
    }

    public string MarkdownPath(DocPage page) => "/llms/" + FileName(page);
    public static bool UsesStackedExamples(DocPage page) => page.Route.StartsWith("components/", StringComparison.Ordinal)
        && page.Route is not (Dialog or "components/app-shell" or "components/command-palette");
    public IReadOnlyList<ComponentExample> Examples(DocPage page) => _examples.GetValueOrDefault(page.Route) ?? [];
    public string? SourceUrl(DocPage page) => _sourceUrls.GetValueOrDefault(page.Route);
    public string Markdown(DocPage page) => _editions[page.Route].Markdown;
    public IReadOnlyList<(string Id, string Title)> Headings(DocPage page) => _editions[page.Route].Headings;
    public string RenderHtml(DocPage page, Func<string, string> href) =>
        DocMarkdown.Html(_editions[page.Route].Body, url => _links.Resolve(page, url, href));
    public string DialogInstructionsHtml(Func<string, string> href) =>
        DocMarkdown.Html(_dialogInstructions, url => _links.Resolve(_index[Dialog], url, href));

    internal static string FileName(DocPage page) => (page.Route.Length == 0 ? "index" : page.Route) + ".md";

    private static ComponentExample Sample<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] T>(string id, string title, string description, params string[] parameters) where T : IComponent
    {
        var fileName = typeof(T).Name + ".razor";
        return new(id, title, description, fileName, Read(fileName), typeof(T), Array.AsReadOnly(parameters));
    }

    private static ComponentExample Row<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] T>(string id, string title, string description, params string[] parameters) where T : IComponent =>
        Sample<T>(id, title, description, parameters) with { InRow = true };

    private static string Read(string name)
    {
        using var stream = typeof(DocCatalog).Assembly.GetManifestResourceStream("Docs.Content/" + name)
            ?? throw new InvalidDataException($"Missing embedded documentation: {name}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
