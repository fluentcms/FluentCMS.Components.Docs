using System.Web;
using Microsoft.AspNetCore.Components;

namespace Docs.Client;

public sealed class SiteLocation(NavigationManager navigation)
{
    public static IReadOnlyList<string> Modes { get; } = ["static", "server", "wasm"];

    private static readonly IReadOnlyDictionary<string, string[]> Settings = new Dictionary<string, string[]>
    {
        ["theme"] = ["auto", "light", "dark"],
        ["density"] = ["comfortable", "compact"],
        ["dir"] = ["ltr", "rtl"]
    };

    private Uri Current => new(navigation.Uri);
    private Uri Base => new(navigation.BaseUri);
    public string Mode => Base.Segments.Last().Trim('/');
    public string Route => navigation.ToBaseRelativePath(navigation.Uri).Split('?', '#')[0].Trim('/');
    public string CanonicalUrl => new Uri(Base, "../static/" + Route).AbsoluteUri;
    public string Query => HttpUtility.ParseQueryString(Current.Query)["q"] ?? "";
    public string Theme => Appearance.GetValueOrDefault("theme", "auto");
    public string Density => Appearance.GetValueOrDefault("density", "comfortable");
    public string Direction => Appearance.GetValueOrDefault("dir", "ltr");

    public IReadOnlyDictionary<string, string> Appearance
    {
        get
        {
            var query = HttpUtility.ParseQueryString(Current.Query);
            return Settings.Where(pair => query[pair.Key] is { } value && pair.Value.Contains(value))
                .ToDictionary(pair => pair.Key, pair => query[pair.Key]!);
        }
    }

    public string Href(string route)
    {
        var hash = route.IndexOf('#');
        if (hash >= 0 && (hash == 0 || route[..hash].Trim('/').Equals(Route, StringComparison.OrdinalIgnoreCase)))
        {
            // A jump within this document must not clear a submitted form or remount its examples.
            var here = navigation.ToBaseRelativePath(navigation.Uri).Split('#', 2)[0];
            return (here.Length == 0 ? "./" : here) + route[hash..];
        }
        var target = new Uri(Base, route.Length == 0 ? "./" : route);
        var query = HttpUtility.ParseQueryString(target.Query);
        foreach (var (key, value) in Appearance)
            query[key] = value;

        var path = Base.MakeRelativeUri(new Uri(target.GetLeftPart(UriPartial.Path))).ToString();
        return (path.Length == 0 ? "./" : path) + (query.Count == 0 ? "" : "?" + query) + target.Fragment;
    }

    public string SwitchMode(string mode)
    {
        if (!Modes.Contains(mode))
            throw new ArgumentOutOfRangeException(nameof(mode));

        var relative = navigation.ToBaseRelativePath(navigation.Uri);
        return new Uri(Base, $"../{mode}/{relative}").PathAndQuery + Current.Fragment;
    }

    public string WithSetting(string name, string value)
    {
        if (!Settings.TryGetValue(name, out var allowed) || !allowed.Contains(value))
            throw new ArgumentOutOfRangeException(nameof(value));

        var query = HttpUtility.ParseQueryString(Current.Query);
        query[name] = value;
        return Current.AbsolutePath + "?" + query + Current.Fragment;
    }
}
