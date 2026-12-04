using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

internal sealed partial class Journey
{
    private static async Task CheckPreviewSourceAsync(ILocator pair, string id, string fence)
    {
        var source = pair.Locator("[data-source]");
        var full = source.Locator("code[data-full-source]");
        var details = source.Locator("details");
        var excerpt = source.Locator("[data-source-excerpt]");
        await Expect(source.GetByText("Razor", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(pair.GetByRole(AriaRole.Heading, new() { NameRegex = new(@"\.razor\b", RegexOptions.IgnoreCase) })).ToHaveCountAsync(0);
        await Expect(pair.GetByRole(AriaRole.Tablist)).ToHaveCountAsync(0);
        await Expect(pair.GetByRole(AriaRole.Button, new() { NameRegex = new(@"^Copy\b", RegexOptions.IgnoreCase) })).ToHaveCountAsync(0);
        var host = source.Locator("docs-source-copy[data-source-id]");
        var fullId = await full.GetAttributeAsync("id") ?? throw new InvalidOperationException($"{id}: missing full-source id.");
        await Expect(host).ToHaveAttributeAsync("data-source-id", fullId);
        await Expect(host.Locator("button")).ToBeHiddenAsync();

        if (id == "form") await Expect(details).ToHaveCountAsync(1);
        if (id is "default-buttons" or "sizes") await Expect(details).ToHaveCountAsync(0);
        bool folded = await details.CountAsync() != 0;
        if (folded)
        {
            await Expect(source.Locator("details[open]")).ToHaveCountAsync(0);
            await Expect(full).ToBeHiddenAsync();
            await Expect(excerpt).ToBeVisibleAsync();
            var sample = (await excerpt.InnerTextAsync()).Replace("\r\n", "\n");
            Require(!string.IsNullOrWhiteSpace(sample) && sample.Length < fence.Length && fence.Contains(sample, StringComparison.Ordinal),
                $"{id}: the visible excerpt must be a verbatim part of the complete Razor fence.");
            await details.Locator("summary").PressAsync("Enter");
            await Expect(excerpt).ToBeHiddenAsync();
        }

        await Expect(full).ToBeVisibleAsync();
        var text = (await full.InnerTextAsync()).Replace("\r\n", "\n");
        Require(text.Length > 0 && text == fence, $"{id}: complete visible source differs from standalone Markdown (HTML {text.Length}, Markdown {fence.Length} chars).");
        if (id is "default-buttons" or "sizes")
        {
            var lines = (text.EndsWith('\n') ? text[..^1] : text).Split('\n');
            string[] labels = id == "sizes" ? ["Save", "Save", "Save"] : ["Primary", "Secondary", "Subtle"];
            Require(lines.Length == 3 && lines.Select((line, i) => Regex.IsMatch(line, $@"^\s*<FlButton(?:\s+[^<>]+)?>{labels[i]}</FlButton>\s*$")).All(matches => matches),
                $"{id}: expected three direct, complete FlButton lines; no loop or wrapper.");
        }
        if (folded)
        {
            await details.Locator("summary").PressAsync("Enter");
            await Expect(excerpt).ToBeVisibleAsync();
            await Expect(full).ToBeHiddenAsync();
        }
    }

    private static async Task CheckPreviewLayoutAsync(ILocator pair, string id, bool narrow)
    {
        var preview = pair.Locator("[data-preview]");
        var source = pair.Locator("[data-source]");
        var a = await preview.BoundingBoxAsync() ?? throw new InvalidOperationException($"{id}: no preview box");
        var b = await source.BoundingBoxAsync() ?? throw new InvalidOperationException($"{id}: no Razor box");
        var cardWidth = await pair.EvaluateAsync<double>("""
            el => { const card = el.querySelector('[data-preview]').closest('.fl-card');
                    return card && card === el.querySelector('[data-source]').closest('.fl-card') ? card.getBoundingClientRect().width : 0; }
            """);
        var overlap = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
        Require(cardWidth > 0 && a.Y + a.Height <= b.Y + 1 && overlap >= cardWidth * 0.75 && (!narrow || cardWidth <= 321),
            $"{id}: expected preview above full-width Razor in one card; card {cardWidth}px, preview ({a.X},{a.Y} {a.Width}×{a.Height}), source ({b.X},{b.Y} {b.Width}×{b.Height})");
        if (id is "default-buttons" or "sizes")
        {
            await Expect(source.Locator("code[data-full-source]")).ToBeVisibleAsync();
            var clipped = await source.Locator("pre").EvaluateAsync<bool>("p => p.scrollHeight > p.clientHeight + 1");
            Require(!clipped, $"{id}: the three-line source is vertically clipped.");
        }
    }

    private static async Task CheckButtonAnchorsAsync(IPage page)
    {
        var url = new Uri(page.Url).GetLeftPart(UriPartial.Query);
        foreach (var (fragment, sample) in new[] { ("variants", "default-buttons"), ("default-buttons", "default-buttons"), ("danger", "danger-buttons"), ("danger-buttons", "danger-buttons") })
        {
            await page.GotoAsync(url + "#" + fragment);
            await Expect(page.Locator(":target")).ToHaveCountAsync(1);
            await Expect(Pair(page, sample).GetByRole(AriaRole.Heading).First).ToBeInViewportAsync();
        }
        Console.WriteLine("  Legacy and current Default buttons / Danger buttons anchors work without JavaScript");
    }
}
