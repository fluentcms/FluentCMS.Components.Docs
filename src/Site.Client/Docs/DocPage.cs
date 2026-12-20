namespace Site.Client.Docs;

public sealed record DocPage(
    string Id,
    string Kind,
    string Title,
    string? Group,
    string Lede,
    string? Level,
    IReadOnlyList<string> Components,
    string PackagePath,
    string Source)
{
    public string MarkdownAddress => $"/llms/{Id}.md";
}
