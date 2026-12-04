using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

internal sealed partial class Journey
{
    private static readonly (string Route, string Title, string? PackedHeading)[] OriginalDocuments =
    [
        ("", "FluentCMS Components", null), ("find", "Find", null),
        ("guides/setting-up-a-host", "Set up a host application", "What you need"),
        ("guides/theming", "Theme a host application", "Radius and typeface"),
        ("guides/render-modes", "Choose render modes", "The three modes"),
        ("guides/forms", "Build forms", "The inputs and the field"),
        ("components/dialog", "Dialog", "Parameters"),
        ("components/button", "Button", "Parameters"),
        ("components/app-shell", "App shell", "Parameters"),
        ("components/command-palette", "Command palette", "Parameters")
    ];

    private static IEnumerable<(string Route, string Title, string? PackedHeading)> Documents =>
        OriginalDocuments.Concat(AddedPages.Select(p => (p.Route, p.Title, (string?)"Parameters")));

    private async Task CheckStaticPagesAsync(IPage page, Mode mode, CheckSet scope)
    {
        var main = page.GetByRole(AriaRole.Main);
        foreach (var (route, title, packedHeading) in Documents)
        {
            ExampleIds.TryGetValue(route, out var ids);
            var added = AddedPages.SingleOrDefault(p => p.Route == route);
            ids ??= added?.Ids;
            if (scope == CheckSet.Button && route != ButtonRoute || scope == CheckSet.Examples && ids is null && route is not ("" or "find")) continue;
            bool settings = scope == CheckSet.Docs || added is not null || route is "" or "find" or ButtonRoute or "components/command-palette";
            if (route == ButtonRoute) await CheckWideParametersAsync(page);
            await OpenHtmlAsync(page, $"/static/{route}" + (settings ? Appearance : ""));
            await AtRouteAsync(page, mode, route, settings);
            await ReadyAsync(page, mode);
            await Expect(main.GetByRole(AriaRole.Heading, new() { Level = 1, Name = title })).ToBeVisibleAsync();

            var path = $"/llms/{(route == "" ? "index" : route)}.md";
            var alternate = page.Locator("head link[rel~='alternate'][type='text/markdown']");
            await Expect(alternate).ToHaveAttributeAsync("href", path);
            await Expect(page.GetByRole(AriaRole.Link).And(page.Locator($"a[href='{path}']")).First).ToBeVisibleAsync();
            var response = await page.APIRequest.GetAsync(new Uri(origin, path).AbsoluteUri, new() { MaxRedirects = 0 });
            Require(response.Status == 200 && response.Headers["content-type"].StartsWith("text/markdown"),
                $"Expected Markdown 200 at {path}, got {response.Status}");
            var markdown = (await response.TextAsync()).Replace("\r\n", "\n");
            var firstLine = $"# {title}\n";
            Require(markdown.StartsWith(firstLine, StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(markdown[firstLine.Length..]),
                $"Expected '{title}' and a nonempty document body in {path}");
            if (packedHeading is not null)
            {
                Require(markdown.Contains($"\n## {packedHeading}\n"), $"Missing section '{packedHeading}' in {path}");
                await Expect(main.GetByRole(AriaRole.Heading, new() { Name = packedHeading }).First).ToBeVisibleAsync();
            }
            Console.WriteLine($"  200 {new Uri(page.Url).AbsolutePath} ↔ {path} ({markdown.Length} chars)");
            if (route == "") await CheckCatalogLinksAsync(page);
            if (route == "find") await DiscoverBadgeAsync(page, mode);
            if (added is not null) await CheckReferenceParametersAsync(page, added, markdown);
            if (route == ButtonRoute)
            {
                await CheckNarrowParametersAsync(page);
                await CheckParameterLinksAsync(page);
                await ParameterTable(page).GetByRole(AriaRole.Link, new() { Name = "AdditionalAttributes", Exact = true }).ClickAsync();
                await AtRouteAsync(page, mode, route);
                Require(new Uri(page.Url).Fragment == "#content-and-attributes", $"AdditionalAttributes lost its fragment: {page.Url}");
                await Expect(Pair(page, "content-and-attributes").GetByRole(AriaRole.Heading).First).ToBeInViewportAsync();
            }
            if (ids is not null)
                await CheckPairsAsync(page, ids, markdown, added);
            if (added is not null)
                await CheckNativeReferenceAsync(page, mode, added);
            if (route == "guides/setting-up-a-host")
                await CheckPackedLinksAsync(page, mode);
            if (route == "components/dialog" && scope == CheckSet.Docs)
            {
                await CheckSourceAsync(page, markdown);
                await CheckNarrowShellAsync(page);
            }
            if (route == "components/command-palette")
                await CheckLocalFallbackAsync(page, mode);
            if (route == ButtonRoute)
            {
                await CheckButtonCallbacksAsync(page, mode);
                await CheckButtonFormAsync(page, mode);
                await FollowButtonLinkAsync(page);
                await CheckButtonAnchorsAsync(page);
            }
        }
    }

    private async Task CheckPackedLinksAsync(IPage page, Mode mode)
    {
        const string blob = "https://github.com/fluentcms/FluentCMS.Components/blob/f47b4688aab762872a0364ffbd4eb190719fedef/";
        var main = page.GetByRole(AriaRole.Main);
        await Expect(main.GetByRole(AriaRole.Link, new() { Name = "Decision record 0003", Exact = true }))
            .ToHaveAttributeAsync("href", blob + "docs/decisions/0003-script-policy.md");
        await Expect(main.GetByRole(AriaRole.Link, new() { Name = "gallery host", Exact = true }))
            .ToHaveAttributeAsync("href", blob + "gallery/Gallery/Components/App.razor");

        await FollowAsync("What the template brings", "guides/setting-up-a-host", "what-the-template-brings");
        await FollowAsync("Theming", "guides/theming", "your-own-rules-and-the-cascade-layers");
        Console.WriteLine("  Same-page and cross-guide fragments reached; out-of-slice doc/source URLs pinned");

        async Task FollowAsync(string name, string route, string fragment)
        {
            var link = main.GetByRole(AriaRole.Link, new() { Name = name, Exact = true })
                .And(page.Locator($"a[href$='#{fragment}']"));
            await link.ClickAsync();
            await AtRouteAsync(page, mode, route);
            Require(new Uri(page.Url).Fragment == "#" + fragment, $"Lost packed guide fragment: {page.Url}");
            await Expect(page.Locator(":target")).ToBeInViewportAsync();
        }
    }

    private static async Task CheckSourceAsync(IPage page, string markdown)
    {
        var source = page.Locator("#dialog-source");
        await Expect(source).ToBeVisibleAsync();
        var htmlText = (await source.InnerTextAsync()).Replace("\r\n", "\n");
        var samples = Regex.Matches(markdown, @"(?m)^```razor\n(?<body>[\s\S]*?)^```$")
            .Select(match => match.Groups["body"].Value)
            .Where(body => body.Contains("Open example") && body.Contains("Review changes") && body.Contains("@code"))
            .ToArray();
        Require(samples.Length == 1, $"Expected one complete Review changes Razor fence in Dialog Markdown; found {samples.Length}.");
        Require(htmlText == samples[0], $"#dialog-source differs from the Markdown fence (HTML {htmlText.Length} chars, Markdown {samples[0].Length}; only CRLF normalized).");
        Console.WriteLine($"  #dialog-source = complete Markdown sample ({htmlText.Length} chars)");
    }

    private static async Task CheckNarrowShellAsync(IPage page)
    {
        await page.SetViewportSizeAsync(320, 800);
        var widths = await page.GetByRole(AriaRole.Main).EvaluateAsync<int[]>(
            "el => [document.documentElement.clientWidth, document.documentElement.scrollWidth, el.clientWidth, el.scrollWidth]");
        Require(widths[1] <= widths[0] && widths[3] <= widths[2],
            $"Horizontal overflow at 320px (document {widths[1]}/{widths[0]}, main {widths[3]}/{widths[2]})");
        var menu = page.GetByRole(AriaRole.Button, new() { Name = "Open navigation", Exact = true });
        await menu.ClickAsync();
        var drawer = page.GetByRole(AriaRole.Dialog).And(page.Locator("dialog:modal"));
        var current = drawer.GetByRole(AriaRole.Link, new() { Name = "Dialog", Exact = true });
        await Expect(current).ToHaveAttributeAsync("aria-current", "page");
        await page.Keyboard.PressAsync("Escape");
        await Expect(menu).ToBeFocusedAsync();
        Console.WriteLine("  320px, RTL, no JS: no horizontal overflow; native navigation exposes current page and restores focus");
        await page.SetViewportSizeAsync(1440, 900);
    }
}
