using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

internal sealed partial class Journey
{
    private sealed record ComponentPage(string Slug, string Title, string Control, int[] Rows, string[] Ids)
    {
        public string Route => "components/" + Slug;
    }

    private static readonly ComponentPage[] AddedPages =
    [
        new("icon", "Icon", "svg.fl-icon", [5], ["icon-sizes", "decorative-and-named-icons", "directional-arrows", "loading-indicator"]),
        new("split-button", "Split button", ".fl-split-button[role='group']", [13], ["actions-and-menus", "split-button-sizes", "links-and-alternatives", "form-actions", "busy-and-disabled"]),
        new("menu", "Menu", "button[aria-haspopup='menu'][popovertarget]", [5, 15, 5], ["open-a-menu", "links-and-form-actions", "item-details", "checked-items-and-choices", "unavailable-actions"]),
        new("avatar", "Avatar", ".fl-avatar", [8], ["initials-and-categories", "avatar-sizes", "image-and-icon", "names-and-groups"]),
        new("badge", "Badge", ".fl-badge", [6], ["status-tones", "dots-and-icons", "counts-and-codes"]),
        new("tag", "Tag", ".fl-tag", [10], ["plain-tags", "tags-in-a-list", "remove-with-a-form", "remove-with-a-callback"]),
        new("card", "Card", ".fl-card", [8], ["titled-sections", "actions-and-footer", "flush-content", "linked-card"]),
        new("alert", "Alert", ".fl-alert", [12], ["alert-tones", "message-and-actions", "live-announcements", "dismiss-with-a-form", "dismiss-with-a-callback"])
    ];

    private static ILocator Preview(IPage page, string id) => Pair(page, id).Locator("[data-preview]");

    private async Task CheckCatalogLinksAsync(IPage page)
    {
        var components = Documents.Where(d => d.Route.StartsWith("components/", StringComparison.Ordinal)).ToArray();
        var home = page.GetByRole(AriaRole.Region, new() { Name = "Component reference", Exact = true });
        var nav = page.GetByRole(AriaRole.Navigation, new() { Name = "Documentation", Exact = true });
        var group = nav.GetByRole(AriaRole.List, new() { Name = "Components", Exact = true });
        foreach (var list in new[] { home, group })
        {
            var links = list.GetByRole(AriaRole.Link);
            await Expect(links).ToHaveTextAsync(components.Select(d => d.Title).ToArray());
            var urls = await links.EvaluateAllAsync<string[]>("links => links.map(a => a.href)");
            for (int i = 0; i < urls.Length; i++)
                Require(SamePageAndQuery(new Uri(origin, "/static/" + components[i].Route + Appearance), new Uri(urls[i])), $"Wrong catalog link: {urls[i]}");
        }
        Console.WriteLine($"  Home and native navigation list {components.Length} distinct components in order (Badge once)");
    }

    private async Task DiscoverBadgeAsync(IPage page, Mode mode)
    {
        await StaticSearchAsync(page, mode, "badge");
        var results = page.GetByRole(AriaRole.Region, new() { NameRegex = new(@"^Search results") });
        var badge = results.GetByRole(AriaRole.Link, new() { Name = "Badge", Exact = true });
        await Expect(badge).ToHaveCountAsync(1);
        await badge.ClickAsync();
        await AtRouteAsync(page, mode, "components/badge");
        await Expect(page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Heading, new() { Level = 1, Name = "Badge", Exact = true })).ToBeVisibleAsync();
    }

    private async Task WalkReferencePagesAsync(IPage page, Mode mode)
    {
        var navigation = page.GetByRole(AriaRole.Navigation, new() { Name = "Documentation", Exact = true });
        double document = await page.EvaluateAsync<double>("performance.timeOrigin");
        foreach (var doc in AddedPages)
        {
            await navigation.GetByRole(AriaRole.Link, new() { Name = doc.Title, Exact = true }).ClickAsync();
            await AtRouteAsync(page, mode, doc.Route);
            await ReadyAsync(page, mode);
            await Expect(page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Heading, new() { Level = 1, Name = doc.Title, Exact = true })).ToBeVisibleAsync();
            await Expect(page.Locator("head link[rel~='alternate'][type='text/markdown']")).ToHaveAttributeAsync("href", $"/llms/{doc.Route}.md");
            await Expect(Preview(page, doc.Ids[0]).Locator(doc.Control).First).ToBeVisibleAsync();
            Require(await page.EvaluateAsync<double>("performance.timeOrigin") == document, $"In-app navigation replaced the {mode.Renderer} document at {page.Url}.");
            await CheckReferenceCallbacksAsync(page, doc, mode);
            if (mode.Path == "wasm")
            {
                var id = doc.Ids[^1];
                var copy = await CopyButtonAsync(Pair(page, id));
                await CheckCopiedFenceAsync(copy, await SourceFenceAsync(page, doc.Route, doc.Ids, id));
            }
        }
        Console.WriteLine($"  {mode.Renderer}: all {AddedPages.Length} reference pages reached by native links in the activated document" +
            (mode.Path == "wasm" ? "; exact full-source copy on each" : ""));
    }

    private static async Task CheckReferenceParametersAsync(IPage page, ComponentPage doc, string markdown)
    {
        var tables = ParameterTable(page);
        await Expect(tables).ToHaveCountAsync(doc.Rows.Length);
        var current = new Uri(page.Url);
        var section = Regex.Match(markdown, @"(?ms)^## Parameters\n(?<body>.*?)(?=^## |\z)").Groups["body"].Value;
        var fromMarkdown = Regex.Matches(section, @"(?m)^\|\s*\[`(?<name>[^`\n]+)`\]\(#(?<id>[\w-]+)\)\s*\|")
            .Select(m => (m.Groups["name"].Value, m.Groups["id"].Value)).ToArray();
        Require(fromMarkdown.Length == doc.Rows.Sum(), $"{doc.Title}: expected {doc.Rows.Sum()} linked parameter rows in Markdown, got {fromMarkdown.Length}.");
        int index = 0;
        for (int i = 0; i < doc.Rows.Length; i++)
        {
            var table = tables.Nth(i);
            if (doc.Slug == "menu")
            {
                string[] titles = ["FlMenu", "FlMenuItem", "FlMenuGroup and FlMenuSeparator"];
                var heading = await table.EvaluateAsync<string>("t => [...t.closest('article').querySelectorAll('h2,h3')].filter(h => h.compareDocumentPosition(t) & Node.DOCUMENT_POSITION_FOLLOWING).at(-1)?.textContent");
                Require(heading == titles[i], $"Menu table {i + 1} followed '{heading}', expected '{titles[i]}'.");
                Require(await table.EvaluateAsync<bool>("t => [...t.tBodies[0].rows].every(r => [...r.cells].every((c,i) => document.getElementById(c.headers) === t.tHead.rows[0].cells[i]))"),
                    $"Menu table '{heading}' lost its own column-header associations.");
            }
            await Expect(table.GetByRole(AriaRole.Columnheader)).ToHaveTextAsync(new[] { "Parameter", "Type", "Default", "What it does" });
            var rows = table.Locator("tbody tr");
            await Expect(rows).ToHaveCountAsync(doc.Rows[i]);
            Require(await rows.EvaluateAllAsync<bool>("rs => rs.every(r => r.cells.length === 4 && r.cells[0].querySelectorAll('a[href]').length === 1)"),
                $"{doc.Title}: expected four columns and one linked parameter name per row.");
            var actual = await table.Locator("tbody tr > :first-child").GetByRole(AriaRole.Link).EvaluateAllAsync<string[][]>("""
                links => links.map(a => [a.innerText.trim(), a.href, document.getElementById(new URL(a.href).hash.slice(1))?.closest('[data-example]')?.dataset.example ?? ''])
                """);
            Require(actual.Length == doc.Rows[i], $"{doc.Title}: wrong number of accessible parameter links in table {i + 1}.");
            foreach (var link in actual)
            {
                var (name, id) = fromMarkdown[index++];
                var target = new Uri(link[1]);
                Require(link[0] == name && link[2] == id && doc.Ids.Contains(id) && target.Fragment == "#" + id && SamePageAndQuery(current, target),
                    $"{doc.Title}.{name}: expected an in-page link to {id} preserving the query, got {target} (example '{link[2]}').");
                if (doc.Slug == "menu" && name == "ChildContent")
                {
                    string[] targets = ["open-a-menu", "item-details", "checked-items-and-choices"];
                    Require(id == targets[i], $"Menu table {i + 1}: ChildContent linked to '{id}' instead of '{targets[i]}'.");
                }
            }
        }
        await CheckReferenceTableSpaceAsync(page, doc);
    }

    private static async Task CheckReferenceTableSpaceAsync(IPage page, ComponentPage doc)
    {
        foreach (var table in await ParameterTable(page).AllAsync())
        {
            var space = await MeasureParametersAsync(table);
            Require(space.PageFits && space.Clipped == "" && space.Visible >= space.Column - 1,
                $"{doc.Title} at {page.ViewportSize?.Width}px: visible description {space.Visible:F0}/{space.Column:F0}px, clipped row '{space.Clipped}'.");
        }
    }

    private static async Task CheckAddedPreviewAsync(ComponentPage doc, ILocator preview, string id)
    {
        if (id == "live-announcements")
        {
            await Expect(preview.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
            await CheckIdleAnnouncementsAsync(preview);
            return;
        }
        await Expect(preview.Locator(doc.Control).First).ToBeVisibleAsync();
        switch (id)
        {
            case "decorative-and-named-icons":
                await Expect(preview.Locator("svg.fl-icon[aria-hidden='true']").First).ToBeVisibleAsync();
                await Expect(preview.GetByRole(AriaRole.Img, new() { Name = "Private document", Exact = true })).ToBeVisibleAsync();
                await Expect(preview.GetByText("Scheduled", new() { Exact = true })).ToBeVisibleAsync();
                break;
            case "loading-indicator":
                await Expect(preview.GetByRole(AriaRole.Status)).ToContainTextAsync("Loading revisions");
                var spinner = preview.Locator(".fl-icon--spin[aria-hidden='true']");
                await Expect(spinner).ToBeVisibleAsync();
                await preview.Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
                await Expect(spinner).ToHaveCSSAsync("animation-name", "none");
                await preview.Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
                break;
            case "names-and-groups":
                var group = preview.GetByRole(AriaRole.Group, new() { Name = "5 editors", Exact = true });
                await Expect(group.GetByRole(AriaRole.Img, new() { Name = "3 more editors", Exact = true })).ToHaveTextAsync("+3");
                break;
            case "image-and-icon":
                var portrait = preview.GetByRole(AriaRole.Img, new() { Name = "Noor Ali", Exact = true });
                await Expect(portrait.Locator("img[alt='']")).ToBeVisibleAsync();
                await Expect(preview.GetByRole(AriaRole.Img, new() { Name = "Build bot", Exact = true })).ToBeVisibleAsync();
                break;
            case "counts-and-codes":
                await Expect(preview.Locator(".fl-badge").Filter(new() { HasText = "12 drafts awaiting review" })).ToBeVisibleAsync();
                await Expect(preview.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
                break;
            case "remove-with-a-callback" or "dismiss-with-a-callback":
                await Expect(preview.Locator(".fl-tag__remove, .fl-alert__close")).ToHaveCountAsync(0);
                break;
            case "linked-card":
                var link = preview.GetByRole(AriaRole.Link).And(preview.Locator("a.fl-card[href]"));
                await Expect(link).ToHaveAccessibleNameAsync(new Regex(@"\S"));
                await Expect(link.Locator("a, button, input, select")).ToHaveCountAsync(0);
                break;
            case "open-a-menu":
                await Expect(preview.Locator("[role='menu'].fl-menu[popover]")).ToHaveCountAsync(1);
                break;
        }
    }
}
