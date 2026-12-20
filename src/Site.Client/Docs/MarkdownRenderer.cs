using System.Net;
using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Site.Client.Docs;

public sealed record DocSegment(string? Html, string? Code = null, string? Language = null, int Example = -1);

public sealed record DocHeading(int Level, string Id, string Text);

public sealed record RenderedDoc(IReadOnlyList<DocSegment> Segments, IReadOnlyList<DocHeading> Headings);

public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline s_pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseAutoIdentifiers(Markdig.Extensions.AutoIdentifiers.AutoIdentifierOptions.GitHub)
        .Build();

    // The document is cut at each fenced block of its top level, so that a page can put a copy button
    // on the block and, for a Razor example of a component, the live control beside it.
    public static RenderedDoc Render(DocPage page)
    {
        MarkdownDocument document = Markdown.Parse(page.Source, s_pipeline);

        foreach (LinkInline link in document.Descendants<LinkInline>())
        {
            if (!link.IsImage && link.Url is not null)
            {
                link.Url = Rewrite(link.Url, page);
            }
        }

        List<DocSegment> segments = [];
        List<DocHeading> headings = [];
        var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        s_pipeline.Setup(renderer);
        int example = 0;

        void Flush()
        {
            writer.Flush();
            string html = writer.ToString();
            if (html.Length > 0)
            {
                segments.Add(new DocSegment(html
                    .Replace("<table>", "<div class=\"doc-table\" tabindex=\"0\" role=\"group\" aria-label=\"Table\"><table>", StringComparison.Ordinal)
                    .Replace("</table>", "</table></div>", StringComparison.Ordinal)));
                writer.GetStringBuilder().Clear();
            }
        }

        foreach (Block block in document)
        {
            switch (block)
            {
                // The page writes the title itself.
                case HeadingBlock { Level: 1 }:
                    break;

                case FencedCodeBlock fenced:
                    Flush();
                    string language = fenced.Info ?? "";
                    bool live = page.Kind == "component" && language == "razor";
                    segments.Add(new DocSegment(null, fenced.Lines.ToString(), language, live ? example++ : -1));
                    break;

                default:
                    if (block is HeadingBlock { Level: 2 or 3 } heading)
                    {
                        headings.Add(new DocHeading(heading.Level, heading.GetAttributes().Id ?? "", Text(heading.Inline)));
                    }

                    renderer.Render(block);
                    break;
            }
        }

        Flush();
        return new RenderedDoc(segments, headings);
    }

    public static string Encode(string text) => WebUtility.HtmlEncode(text);

    private static string Text(ContainerInline? inline) =>
        inline is null ? "" : string.Concat(inline.Descendants().Select(item => item switch
        {
            LiteralInline literal => literal.Content.ToString(),
            CodeInline code => code.Content,
            _ => "",
        }));

    // A link to another packed document becomes a link to its page of the site. Any other file is a file
    // of the library repository. The base of the document is the render mode, so a fragment names its page.
    private static string Rewrite(string url, DocPage page)
    {
        if (url.StartsWith('#'))
        {
            return page.Id + url;
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out _))
        {
            return url;
        }

        string fragment = "";
        int hash = url.IndexOf('#');
        if (hash >= 0)
        {
            fragment = url[hash..];
            url = url[..hash];
        }

        List<string> parts = [.. page.PackagePath.Split('/')[..^1]];
        foreach (string part in url.Split('/'))
        {
            if (part == "..")
            {
                if (parts.Count > 0)
                {
                    parts.RemoveAt(parts.Count - 1);
                }
            }
            else if (part is not ("." or ""))
            {
                parts.Add(part);
            }
        }

        string path = string.Join('/', parts);
        if (path == "docs/components/README.md")
        {
            return "components" + fragment;
        }

        return DocStore.ByPackagePath(path) is { } target
            ? target.Id + fragment
            : $"{SiteInfo.Repository}/blob/main/{path}{fragment}";
    }
}
