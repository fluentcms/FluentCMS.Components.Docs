namespace Docs.Client.Content;

internal sealed class DocLinks(string repository, string commit, string packageUrl, IReadOnlyList<DocPage> pages)
{
    private readonly Uri _blobRoot = new($"{repository}/blob/{commit}/");
    private readonly string _packagePath = new Uri(new Uri(packageUrl), ".").AbsolutePath.TrimEnd('/');
    private readonly Dictionary<string, string> _routes = pages.ToDictionary(p => "docs/" + DocCatalog.FileName(p), p => p.Route);

    public string Resolve(DocPage page, string url, Func<string, string>? href)
    {
        if (url == "/llms.txt") return url;
        if (url.StartsWith('/') || url.Contains('\\') || url.Any(char.IsControl))
            throw new InvalidDataException($"Expected a document or repository file, not a site or Gallery path: {url}");

        if (Uri.TryCreate(url, UriKind.Absolute, out var absolute))
        {
            if (absolute.Scheme is not ("https" or "http" or "mailto"))
                throw new InvalidDataException($"Unsupported documentation link: {url}");
            if (absolute.Host is ("www.nuget.org" or "nuget.org") && absolute.IsDefaultPort
                && absolute.AbsolutePath.TrimEnd('/').Equals(_packagePath, StringComparison.OrdinalIgnoreCase))
                return packageUrl + absolute.Query + absolute.Fragment;
            if (url.TrimEnd('/') == repository) return $"{repository}/tree/{commit}";
            foreach (var kind in new[] { "blob", "tree" })
            {
                var branch = $"{repository}/{kind}/main";
                if (url == branch || url.StartsWith(branch + "/", StringComparison.Ordinal))
                    return $"{repository}/{kind}/{commit}" + url[branch.Length..];
            }
            return url;
        }

        var source = new Uri(_blobRoot, "docs/" + DocCatalog.FileName(page));
        var target = new Uri(source, url);
        if (!_blobRoot.IsBaseOf(target))
            throw new InvalidDataException($"Link outside the package repository in {page.Route}: {url}");
        var path = target.AbsolutePath[_blobRoot.AbsolutePath.Length..];
        if (!_routes.TryGetValue(path, out var route)) return target.AbsoluteUri;

        return href is null
            ? new Uri(source, ".").MakeRelativeUri(target).ToString()
            : href(route + target.Query + target.Fragment);
    }
}
