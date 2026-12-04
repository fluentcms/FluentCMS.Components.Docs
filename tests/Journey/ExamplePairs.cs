using System.Text.RegularExpressions;
using System.Web;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

internal sealed partial class Journey
{
    private const string ButtonRoute = "components/button";
    private static readonly string[] ButtonIds = ["default-buttons", "sizes", "danger-buttons", "icons", "directional-icons", "full-width", "states", "saving-a-draft", "toggle-buttons", "content-and-attributes", "actions-and-links", "form"];
    private static readonly Dictionary<string, string[]> ExampleIds = new()
    {
        ["components/dialog"] = ["live-example"],
        [ButtonRoute] = ButtonIds,
        ["components/app-shell"] = ["without-navigation"],
        ["components/command-palette"] = ["palette-items", "palette-search", "palette-fallback"]
    };

    private static ILocator Pair(IPage page, string id) => page.GetByRole(AriaRole.Main).Locator($"[data-example='{id}']");
    private static ILocator Invoker(ILocator preview) => preview.GetByRole(AriaRole.Button).And(preview.Locator("button[command='show-modal']"));

    private static string[] RazorFences(string markdown) => Regex.Matches(markdown, @"(?m)^```razor[ \t]*\n(?<body>[\s\S]*?)^```[ \t]*$")
        .Select(match => match.Groups["body"].Value).ToArray();

    private static async Task CheckPairsAsync(IPage page, string[] ids, string markdown, ComponentPage? added)
    {
        bool previewFirst = ids == ButtonIds || added is not null;
        var groups = page.GetByRole(AriaRole.Main).Locator("[data-example]");
        await Expect(groups).ToHaveCountAsync(ids.Length);
        var fences = RazorFences(markdown);
        Require(fences.Length == ids.Length, $"Expected {ids.Length} Razor fences in {page.Url}'s standalone Markdown, got {fences.Length}.");

        await page.SetViewportSizeAsync(1920, 1080);
        for (int i = 0; i < ids.Length; i++)
        {
            var id = ids[i];
            if (previewFirst) await Expect(groups.Nth(i)).ToHaveAttributeAsync("data-example", id);
            var pair = Pair(page, id);
            await Expect(pair).ToHaveAccessibleNameAsync(new Regex(@"\S"));
            var preview = pair.Locator("[data-preview]");
            await Expect(preview).ToBeVisibleAsync();
            if (previewFirst)
            {
                await CheckPreviewSourceAsync(pair, id, fences[i]);
                await CheckPreviewLayoutAsync(pair, id, narrow: false);
            }
            else
            {
                var code = pair.Locator("[data-source] pre code");
                await Expect(code).ToBeVisibleAsync();
                var source = (await code.InnerTextAsync()).Replace("\r\n", "\n");
                Require(!string.IsNullOrWhiteSpace(source) && source == fences[i],
                    $"{id}: visible source differs from Razor fence {i + 1} (HTML {source.Length}, Markdown {fences[i].Length} chars; only CRLF normalized).");
                await CheckBoundsAsync(pair, id, wide: true);
            }
            if (added is null) await CheckPublishedControlAsync(page, preview, id);
            else await CheckAddedPreviewAsync(added, preview, id);
        }

        await page.SetViewportSizeAsync(320, 800);
        foreach (var id in ids)
        {
            if (previewFirst) await CheckPreviewLayoutAsync(Pair(page, id), id, narrow: true);
            else await CheckBoundsAsync(Pair(page, id), id, wide: false);
        }
        if (added is not null) await CheckReferenceTableSpaceAsync(page, added);
        await page.SetViewportSizeAsync(1440, 900);
        var layout = previewFirst ? "one card, preview above Razor at 1920px and 320px" : "side by side at 1920px / stacked at 320px";
        Console.WriteLine($"  {string.Join(", ", ids)}: live controls, exact Razor fences, {layout}");
    }

    private static async Task CheckPublishedControlAsync(IPage page, ILocator preview, string id)
    {
        switch (id)
        {
            case "live-example":
                await Expect(preview.GetByRole(AriaRole.Button, new() { Name = "Open example", Exact = true })).ToBeVisibleAsync();
                await Expect(preview.Locator("dialog.fl-dialog")).ToHaveCountAsync(1);
                break;
            case var buttonId when ButtonIds.Contains(buttonId):
                await CheckButtonPreviewAsync(preview, buttonId);
                break;
            case "without-navigation":
                await Expect(page.Locator("main, [role='main']")).ToHaveCountAsync(1);
                var iframe = preview.Locator("iframe[title='App shell preview']");
                await Expect(iframe).ToBeVisibleAsync();
                await iframe.ScrollIntoViewIfNeededAsync();
                var frame = iframe.ContentFrame;
                await Expect(frame.Locator(".fl-app-shell").GetByRole(AriaRole.Main)).ToBeVisibleAsync();
                await Expect(frame.Locator("main, [role='main']")).ToHaveCountAsync(1);
                Require(await iframe.EvaluateAsync<bool>("f => !!f.contentDocument?.querySelector('main, [role=main]')"),
                    "The shell preview must be a same-origin document with its own main.");
                break;
            case "palette-items" or "palette-search" or "palette-fallback":
                await Expect(Invoker(preview)).ToBeVisibleAsync();
                await Expect(preview.Locator("dialog.fl-command-palette")).ToHaveCountAsync(1);
                break;
            default: throw new InvalidOperationException($"No preview check for '{id}'.");
        }
    }

    private static async Task CheckBoundsAsync(ILocator pair, string id, bool wide)
    {
        var a = await pair.Locator("[data-preview]").BoundingBoxAsync() ?? throw new InvalidOperationException($"{id}: no preview box");
        var b = await pair.Locator("[data-source]").BoundingBoxAsync() ?? throw new InvalidOperationException($"{id}: no source box");
        float overlapX = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
        float overlapY = Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y);
        bool fits = wide ? overlapX <= 1 && overlapY > 1 : overlapY <= 1 && overlapX > 1 && Math.Max(a.Width, b.Width) <= 321;
        Require(fits, $"{id}: expected {(wide ? "side by side" : "stacked at 320px")}; preview ({a.X},{a.Y} {a.Width}×{a.Height}), source ({b.X},{b.Y} {b.Width}×{b.Height})");
    }

    private async Task CheckLocalFallbackAsync(IPage page, Mode mode)
    {
        var preview = Pair(page, "palette-fallback").Locator("[data-preview]");
        var form = preview.GetByRole(AriaRole.Form, new() { Name = "Topic search form", Exact = true })
            .Or(preview.GetByRole(AriaRole.Search, new() { Name = "Topic search form", Exact = true }));
        await SubmitLocalGetAsync(page, mode, form.Locator("input[name='q']"), "components/command-palette");
        Require(new Uri(page.Url).Fragment == "#sample-topic-results", $"Expected the topic results fragment: {page.Url}");
        var target = preview.GetByRole(AriaRole.Heading, new() { Name = "Matching topics", Exact = true }).And(page.Locator(":target"));
        await Expect(target).ToBeVisibleAsync();
        await Expect(preview.GetByText("Dialog", new() { Exact = true })).ToBeVisibleAsync();

        var items = Pair(page, "palette-items").Locator("[data-preview]");
        await items.GetByRole(AriaRole.Button, new() { Name = "Choose review status", Exact = true }).ClickAsync();
        var local = items.GetByRole(AriaRole.Dialog, new() { Name = "Review commands", Exact = true });
        await SubmitLocalGetAsync(page, mode, local.Locator("form input[name='q']"), "find");
        await Expect(page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Link, new() { Name = "Dialog", Exact = true })).ToBeVisibleAsync();
    }

    private async Task SubmitLocalGetAsync(IPage page, Mode mode, ILocator input, string route)
    {
        await input.FillAsync("dialog");
        var request = await page.RunAndWaitForRequestAsync(() => input.PressAsync("Enter"),
            r => r.IsNavigationRequest && r.Frame == page.MainFrame);
        var target = new Uri(request.Url);
        Require(request.Method == "GET" && target.GetLeftPart(UriPartial.Path) == new Uri(origin, "/static/" + route).AbsoluteUri
            && HttpUtility.ParseQueryString(target.Query)["q"] == "dialog", $"Expected a native GET to {route} for dialog, got {request.Method} {target}");
        await page.WaitForURLAsync(url => new Uri(url).GetLeftPart(UriPartial.Query) == target.GetLeftPart(UriPartial.Query));
        await AtRouteAsync(page, mode, route);
        Console.WriteLine($"  Local palette fallback (JS off): {request.Method} {target.PathAndQuery}");
    }

    private async Task CheckLocalPaletteAsync(IPage page, Mode mode)
    {
        await OpenHtmlAsync(page, "/server/components/command-palette");
        await ReadyAsync(page, mode);
        var preview = Pair(page, "palette-items").Locator("[data-preview]");
        var opener = preview.GetByRole(AriaRole.Button, new() { Name = "Choose review status", Exact = true });
        await opener.ClickAsync();
        var local = preview.GetByRole(AriaRole.Dialog, new() { Name = "Review commands", Exact = true })
            .And(page.Locator("dialog.fl-command-palette:modal"));
        var box = local.GetByRole(AriaRole.Combobox, new() { Name = "Search review commands", Exact = true });
        var options = local.GetByRole(AriaRole.Option);
        await Expect(box).ToBeFocusedAsync();
        await Expect(options.First).ToBeVisibleAsync();
        await box.FillAsync(Missing);
        await Expect(local.GetByRole(AriaRole.Status)).ToContainTextAsync(Missing);
        await Expect(options).ToHaveCountAsync(0);
        await box.FillAsync("ready");
        await local.GetByRole(AriaRole.Option, new() { Name = "Mark as ready" }).ClickAsync();
        await Expect(local).ToBeHiddenAsync();
        await Expect(preview.GetByText("Review status: Ready", new() { Exact = true })).ToBeVisibleAsync();

        await page.Keyboard.PressAsync("Control+k");
        var site = page.Locator("dialog.fl-command-palette:modal");
        await Expect(site.GetByRole(AriaRole.Combobox)).ToBeFocusedAsync();
        Require(!await site.EvaluateAsync<bool>("d => !!d.closest('[data-example]')"), "Ctrl+K opened a local example instead of the site's palette.");
        await site.GetByRole(AriaRole.Combobox).FillAsync("dialog");
        await Expect(site.GetByRole(AriaRole.Option, new() { NameRegex = new(@"^Dialog\b") })).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        Console.WriteLine("  Local Server palette filtered 'ready' and set Review status: Ready; separate Ctrl+K site palette found Dialog");
    }
}
