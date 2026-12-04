using System.Text;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Extensions.Tables;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Docs.Client.Content;

internal static class DocMarkdown
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables().UseAutoIdentifiers(AutoIdentifierOptions.GitHub).UsePreciseSourceLocation().DisableHtml().Build();

    private static string Text(string source, Block block) =>
        Markdown.ToPlainText(source.Substring(block.Span.Start, block.Span.Length), Pipeline).Trim();

    public static (string Title, string Summary) Describe(string source)
    {
        var document = Markdown.Parse(source, Pipeline);
        var title = Text(source, document.OfType<HeadingBlock>().First(h => h.Level == 1));
        var lede = Text(source, document.OfType<ParagraphBlock>().First());
        var end = lede.IndexOf(". ", StringComparison.Ordinal);
        return (title, end < 0 ? lede : lede[..(end + 1)]);
    }

    public static string ComponentNames(string source)
    {
        const string prefix = "- **Components:**";
        var line = source.Split('\n').FirstOrDefault(line => line.StartsWith(prefix, StringComparison.Ordinal));
        return line is null ? "" : line[prefix.Length..].Replace("`", "").Trim();
    }

    public static IReadOnlyList<(string Id, string Title)> Headings(string source) =>
        Markdown.Parse(source, Pipeline).Descendants<HeadingBlock>()
            .Where(h => h.Level == 2 && h.TryGetAttributes()?.Id is { Length: > 0 })
            .Select(h => (h.GetAttributes().Id!, Text(source, h))).ToList().AsReadOnly();

    public static (int Start, int Length) Section(string source, string id)
    {
        var headings = Markdown.Parse(source, Pipeline).OfType<HeadingBlock>();
        var start = headings.First(h => h.Level == 2 && h.TryGetAttributes()?.Id == id).Span.Start;
        var next = headings.FirstOrDefault(h => h.Span.Start > start && h.Level <= 2);
        return (start, (next?.Span.Start ?? source.Length) - start);
    }

    public static string PinInstall(string source, string install)
    {
        const string floating = "dotnet add package FluentCMS.Components --prerelease";
        var span = Markdown.Parse(source, Pipeline).Descendants<FencedCodeBlock>()
            .Single(b => b.Lines.ToString().Trim() == floating).Span;
        var fence = source.Substring(span.Start, span.Length).Replace(floating, install, StringComparison.Ordinal);
        const string note = "\n\n> Site edition: the NuGet link and install command target the published version documented here. The local builds below are alternatives for library development, not the source of this site.";
        return source.Remove(span.Start, span.Length).Insert(span.Start, fence + note);
    }

    public static string LinkParameters(string source, IReadOnlyDictionary<string, string> targets)
    {
        var result = new StringBuilder(source);
        foreach (var table in Markdown.Parse(source, Pipeline).Descendants<Table>().Reverse())
        {
            if (!IsParameterTable(table, out var group)) continue;
            var prefix = group is null ? "" : Text(source, group).Split(' ', 2)[0] + ".";
            foreach (var row in table.OfType<TableRow>().Where(r => !r.IsHeader).Reverse())
            {
                var name = row.OfType<TableCell>().First().Descendants<CodeInline>().FirstOrDefault();
                if (name is null || !targets.TryGetValue(prefix + name.Content, out var anchor)) continue;
                result.Insert(name.Span.End + 1, $"](#{anchor})");
                result.Insert(name.Span.Start, '[');
            }
        }
        return result.ToString();
    }

    private static bool IsParameterTable(Table table, out HeadingBlock? group)
    {
        group = null;
        if (table.ColumnDefinitions.Count != 4 || table.Parent is not { } parent) return false;
        for (var i = parent.IndexOf(table) - 1; i >= 0; i--)
        {
            if (parent[i] is not HeadingBlock heading) continue;
            if (heading.Level <= 2) return heading.Level == 2 && heading.TryGetAttributes()?.Id == "parameters";
            if (heading.Level == 3) group ??= heading;
        }
        return false;
    }

    public static string Html(string source, Func<string, string> resolve)
    {
        var document = Markdown.Parse(source, Pipeline);
        if (document.FirstOrDefault(b => b is HeadingBlock { Level: 1 }) is { } title)
            document.Remove(title);
        foreach (var link in document.Descendants<LinkInline>())
        {
            link.Url = resolve(link.GetDynamicUrl?.Invoke() ?? link.Url ?? "");
            link.GetDynamicUrl = null;
        }
        foreach (var link in document.Descendants<AutolinkInline>())
            if (!link.IsEmail) link.Url = resolve(link.Url);

        using var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        Pipeline.Setup(renderer);
        renderer.ObjectRenderers.Replace<HtmlTableRenderer>(new ScrollTableRenderer());
        renderer.Render(document);
        return writer.ToString();
    }

    private sealed class ScrollTableRenderer : HtmlTableRenderer
    {
        protected override void Write(HtmlRenderer renderer, Table table)
        {
            SetParameterHeaders(table);
            renderer.EnsureLine();
            renderer.WriteLine("<div class=\"docs-table-scroll\" tabindex=\"0\" role=\"region\" aria-label=\"Reference table\">");
            base.Write(renderer, table);
            renderer.WriteLine("</div>");
        }

        private static void SetParameterHeaders(Table table)
        {
            if (!IsParameterTable(table, out var group)) return;
            var prefix = group is null ? "parameters" : $"parameters-{group.GetAttributes().Id}";

            // Compact rows put the fourth cell below the first three; its column header stays the same.
            foreach (var row in table.Cast<TableRow>())
            {
                row.GetAttributes().AddClass("parameter-row");
                row.GetAttributes().AddProperty("role", "row");
                for (var i = 0; i < row.Count; i++)
                {
                    var cell = row[i].GetAttributes();
                    var headerId = $"{prefix}-column-{i + 1}";
                    cell.AddProperty("role", row.IsHeader ? "columnheader" : "cell");
                    if (row.IsHeader)
                    {
                        cell.Id = headerId;
                        cell.AddProperty("scope", "col");
                    }
                    else cell.AddProperty("headers", headerId);
                }
            }
        }
    }

    public static string Export(string source, Func<string, string> resolve)
    {
        var document = Markdown.Parse(source, Pipeline);
        var edits = new List<(SourceSpan Span, string Url)>();
        void Add(SourceSpan span, string url)
        {
            var destination = resolve(url);
            if (destination != url) edits.Add((span, destination));
        }

        foreach (var link in document.Descendants<LinkInline>())
            if (link.Reference is null && link.Url is not null) Add(link.UrlSpan, link.Url);
        foreach (var definition in document.Descendants<LinkReferenceDefinition>())
            if (definition is not HeadingLinkReferenceDefinition && definition.Url is not null) Add(definition.UrlSpan, definition.Url);
        foreach (var link in document.Descendants<AutolinkInline>())
            if (!link.IsEmail) Add(new(link.Span.Start + 1, link.Span.End - 1), link.Url);

        // Edit only parsed destinations; normalizing the whole document would also rewrite the reader's code.
        var output = new StringBuilder(source);
        foreach (var (span, url) in edits.OrderByDescending(e => e.Span.Start))
            output.Remove(span.Start, span.Length).Insert(span.Start, url);
        return output.ToString();
    }
}
