using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Site.Client;

public sealed record SiteMode(string Segment, string Name, string ShortName, string Summary)
{
    public static readonly SiteMode Static = new("static", "Static server-side rendering", "Static", "Plain HTML. No code of the page runs in the browser.");
    public static readonly SiteMode Server = new("server", "Interactive server", "Server", "Interactive over a connection to the server.");
    public static readonly SiteMode WebAssembly = new("wasm", "Interactive WebAssembly", "WebAssembly", "The same page, made interactive in the browser.");

    public static readonly IReadOnlyList<SiteMode> All = [Static, Server, WebAssembly];

    public static SiteMode Of(IComponentRenderMode? renderMode) => renderMode switch
    {
        InteractiveServerRenderMode => Server,
        InteractiveWebAssemblyRenderMode => WebAssembly,
        _ => Static,
    };

    public static SiteMode? FromBase(string baseAddress)
    {
        string path = Uri.TryCreate(baseAddress, UriKind.Absolute, out Uri? uri) ? uri.AbsolutePath : baseAddress;
        string segment = path.TrimEnd('/');
        segment = segment[(segment.LastIndexOf('/') + 1)..];
        return All.FirstOrDefault(mode => mode.Segment == segment);
    }

    // The public site is files on a static host, which cannot run the Server mode.
    // That mode is offered only where the site runs from a checkout.
    public static bool ServerAvailable(string baseAddress) =>
        Uri.TryCreate(baseAddress, UriKind.Absolute, out Uri? uri) && uri.IsLoopback;
}
