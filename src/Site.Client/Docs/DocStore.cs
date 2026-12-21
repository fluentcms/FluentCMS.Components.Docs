using System.Reflection;
using System.Text.RegularExpressions;

namespace Site.Client.Docs;

// The documents of the package, read from the resources the build embedded (Site.Client.csproj).
public static partial class DocStore
{
    public static readonly IReadOnlyList<string> ComponentGroups = ["Actions", "Navigation", "Overlays", "Feedback", "Data", "Forms", "Theme"];

    // Until the package carries a catalog, the site keeps the group of each component page.
    // A page of the package that is not named here fails the start of the site.
    private static readonly Dictionary<string, string> s_groups = new()
    {
        ["button"] = "Actions", ["split-button"] = "Actions", ["menu"] = "Actions",
        ["app-shell"] = "Navigation", ["navigation"] = "Navigation", ["breadcrumb"] = "Navigation", ["tabs"] = "Navigation",
        ["pagination"] = "Navigation", ["command-palette"] = "Navigation",
        ["dialog"] = "Overlays", ["drawer"] = "Overlays", ["popover"] = "Overlays", ["tooltip"] = "Overlays",
        ["alert"] = "Feedback", ["badge"] = "Feedback", ["empty-state"] = "Feedback", ["progress"] = "Feedback",
        ["toast"] = "Feedback", ["problem-summary"] = "Feedback",
        ["avatar"] = "Data", ["card"] = "Data", ["disclosure"] = "Data", ["icon"] = "Data", ["tag"] = "Data",
        ["table"] = "Data", ["tree"] = "Data", ["sortable-list"] = "Data",
        ["field"] = "Forms", ["text-input"] = "Forms", ["text-area"] = "Forms", ["number-input"] = "Forms",
        ["select"] = "Forms", ["combobox"] = "Forms", ["checkbox-radio-switch"] = "Forms", ["checkbox-grid"] = "Forms",
        ["segmented"] = "Forms", ["slider"] = "Forms", ["date-time"] = "Forms", ["file-drop-zone"] = "Forms",
        ["theme-provider"] = "Theme",
    };

    private static readonly Dictionary<string, string> s_guideGroups = new()
    {
        ["setting-up-a-host"] = "Get started", ["theming"] = "Get started", ["render-modes"] = "Get started", ["forms"] = "Get started",
        ["css-patterns"] = "Patterns", ["static-edit-form"] = "Patterns", ["settings-reference"] = "Patterns",
        ["overlays"] = "Patterns", ["text-keys"] = "Patterns", ["reference-screens"] = "Screens",
        ["implementing-a-blazor-component"] = "Contribute", ["visual-baselines"] = "Contribute",
    };

    private static readonly string[] s_guideOrder =
    [
        "setting-up-a-host", "theming", "render-modes", "forms",
        "css-patterns", "static-edit-form", "settings-reference", "overlays", "text-keys",
        "reference-screens", "implementing-a-blazor-component", "visual-baselines",
    ];

    public static IReadOnlyList<DocPage> All { get; } = Load();

    public static IEnumerable<DocPage> Components => All.Where(page => page.Kind == "component");

    public static IEnumerable<DocPage> Guides(string group) => All.Where(page => page.Kind == "guide" && page.Group == group);

    public static DocPage? Find(string id) => All.FirstOrDefault(page => string.Equals(page.Id, id, StringComparison.OrdinalIgnoreCase));

    public static DocPage? ByPackagePath(string path) => All.FirstOrDefault(page => page.PackagePath == path);

    public static string Stylesheet { get; } = Read("fluentcms-components.css");

    private static List<DocPage> Load()
    {
        Assembly assembly = typeof(DocStore).Assembly;
        List<DocPage> pages = [];
        foreach (string name in assembly.GetManifestResourceNames().Order(StringComparer.Ordinal))
        {
            if (!name.StartsWith("docs/", StringComparison.Ordinal) || name.EndsWith("/README.md", StringComparison.Ordinal))
            {
                continue;
            }

            string slug = name[(name.LastIndexOf('/') + 1)..^3];
            string source = Read(name);
            string title = TitleLine().Match(source).Groups[1].Value.Trim();
            string lede = Lede(source);

            if (name.StartsWith("docs/components/", StringComparison.Ordinal))
            {
                if (!s_groups.TryGetValue(slug, out string? group))
                {
                    throw new InvalidOperationException($"The component page {name} has no group. Add it to DocStore.");
                }

                string level = LevelLine().Match(source).Groups[1].Value;
                string[] components = [.. ComponentName().Matches(ComponentsLine().Match(source).Value).Select(match => match.Groups[1].Value)];
                pages.Add(new DocPage($"components/{slug}", "component", title, group, lede, level, components, name, source));
            }
            else if (name.StartsWith("docs/guides/", StringComparison.Ordinal))
            {
                if (!s_guideGroups.TryGetValue(slug, out string? group))
                {
                    throw new InvalidOperationException($"The guide {name} has no group. Add it to DocStore.");
                }

                pages.Add(new DocPage($"guides/{slug}", "guide", title, group, lede, null, [], name, source));
            }
        }

        return [.. pages
            .OrderBy(page => page.Kind == "guide" ? Array.IndexOf(s_guideOrder, page.Id[7..]) : int.MaxValue)
            .ThenBy(page => page.Title, StringComparer.OrdinalIgnoreCase)];
    }

    private static string Read(string name)
    {
        using Stream stream = typeof(DocStore).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The resource {name} is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }

    // The first paragraph under the title, without its Markdown.
    private static string Lede(string source)
    {
        string? paragraph = source.Split("\n\n").Skip(1).FirstOrDefault(block => block.Length > 0 && char.IsLetter(block[0]));
        if (paragraph is null)
        {
            return "";
        }

        string text = MarkdownLink().Replace(paragraph.Replace('\n', ' '), "$1").Replace("`", "").Replace("**", "");
        int end = text.IndexOf(". ", StringComparison.Ordinal);
        return end < 0 ? text : text[..(end + 1)];
    }

    [GeneratedRegex(@"^# (.+)$", RegexOptions.Multiline)]
    private static partial Regex TitleLine();

    [GeneratedRegex(@"^- \*\*Level:\*\* (\w+)", RegexOptions.Multiline)]
    private static partial Regex LevelLine();

    [GeneratedRegex(@"^- \*\*Components:\*\* .+$", RegexOptions.Multiline)]
    private static partial Regex ComponentsLine();

    [GeneratedRegex(@"`([^`]+)`")]
    private static partial Regex ComponentName();

    [GeneratedRegex(@"\[([^\]]+)\]\([^)]*\)|\[([^\]]+)\]\[[^\]]*\]")]
    private static partial Regex MarkdownLink();
}
