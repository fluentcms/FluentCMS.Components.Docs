using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

internal sealed partial class Journey
{
    private const string AttributesDescription = "Other attributes go on the native element. Your classes are added to its own; its action and ARIA state cannot be overridden.";
    private static readonly Dictionary<string, string> ParameterTargets = new()
    {
        ["Variant"] = "default-buttons", ["Danger"] = "danger-buttons", ["Size"] = "sizes",
        ["Icon"] = "icons", ["IconEnd"] = "icons", ["DirectionalIcon"] = "directional-icons",
        ["IconOnly"] = "content-and-attributes", ["Label"] = "content-and-attributes", ["Href"] = "actions-and-links",
        ["Type"] = "form", ["Pressed"] = "toggle-buttons", ["Busy"] = "saving-a-draft", ["Disabled"] = "saving-a-draft",
        ["Block"] = "full-width", ["OnClick"] = "actions-and-links", ["ChildContent"] = "content-and-attributes",
        ["AdditionalAttributes"] = "content-and-attributes"
    };

    private static ILocator ParameterTable(IPage page) => page.Locator("table").Filter(new()
    {
        Has = page.GetByRole(AriaRole.Columnheader, new() { Name = "What it does", Exact = true })
    });

    private static async Task CheckParameterLinksAsync(IPage page)
    {
        var table = ParameterTable(page);
        await Expect(table.GetByRole(AriaRole.Columnheader)).ToHaveTextAsync(new[] { "Parameter", "Type", "Default", "What it does" });
        var rows = table.Locator("tbody tr");
        await Expect(rows).ToHaveCountAsync(ParameterTargets.Count);
        Require(await rows.EvaluateAllAsync<bool>("rows => rows.every(r => r.cells.length === 4)"), "Parameters must retain four cells per row.");
        var links = table.Locator("tbody tr > :first-child").GetByRole(AriaRole.Link);
        await Expect(links).ToHaveCountAsync(ParameterTargets.Count);
        var actual = await links.EvaluateAllAsync<string[][]>("""
            links => links.map(a => [a.innerText.trim(), a.href,
                document.getElementById(new URL(a.href).hash.slice(1))?.closest('[data-example]')?.dataset.example ?? ''])
            """);
        var current = new Uri(page.Url);
        var seen = new HashSet<string>();
        foreach (var link in actual)
        {
            var target = new Uri(link[1]);
            Require(seen.Add(link[0]) && ParameterTargets.TryGetValue(link[0], out var sample) && link[2] == sample
                && target.Fragment == "#" + sample && SamePageAndQuery(current, target),
                $"Parameter '{link[0]}' at {page.Url} links to {target} (example '{link[2]}').");
        }
        Console.WriteLine($"  {current.AbsolutePath}: {seen.Count} first-cell parameter links reach live examples in the current mode and appearance");
    }

    private sealed record TableView(double Article, double Port, double Column, double From, double To, double Phrase, bool PageFits, string Clipped)
    {
        public double Visible => Math.Max(0, Math.Min(Column, To) - Math.Max(0, From));
    }

    private static async Task<TableView> MeasureParametersAsync(ILocator table)
    {
        var metrics = await table.EvaluateAsync<string>("""
        t => {
            const port = t.closest('[role=region]'), main = t.closest('main'), root = document.documentElement;
            const left = Math.max(0, main.getBoundingClientRect().left + main.clientLeft, port.getBoundingClientRect().left + port.clientLeft);
            const right = Math.min(root.clientWidth, main.getBoundingClientRect().left + main.clientLeft + main.clientWidth,
                port.getBoundingClientRect().left + port.clientLeft + port.clientWidth);
            const rows = [...t.tBodies[0].rows], desc = rows.at(-1).cells[3], box = desc.getBoundingClientRect();
            const pen = document.createElement('canvas').getContext('2d');
            pen.font = getComputedStyle(desc).font;
            function clipsText(cell, insidePort) {
                if (cell.scrollWidth > cell.clientWidth + 1 || cell.scrollHeight > cell.clientHeight + 1) return true;
                const bounds = cell.getBoundingClientRect(), words = document.createTreeWalker(cell, NodeFilter.SHOW_TEXT);
                for (let node; (node = words.nextNode());) {
                    if (!node.textContent.trim()) continue;
                    for (let el = node.parentElement; el !== cell; el = el.parentElement) {
                        const style = getComputedStyle(el);
                        if ((el.clientWidth && el.scrollWidth > el.clientWidth + 1 && style.overflowX !== 'visible') ||
                            (el.clientHeight && el.scrollHeight > el.clientHeight + 1 && style.overflowY !== 'visible')) return true;
                    }
                    const range = document.createRange(); range.selectNodeContents(node);
                    const lines = [...range.getClientRects()];
                    if (!lines.length || lines.some(r => r.left < bounds.left - 1 || r.right > bounds.right + 1 ||
                        (insidePort && (r.left < left - 1 || r.right > right + 1)) ||
                        r.top < bounds.top - 1 || r.bottom > bounds.bottom + 1)) return true;
                }
                return false;
            }
            const clipped = rows.find(row => clipsText(row.cells[1], false) || clipsText(row.cells[3], true));
            return JSON.stringify({ Article: t.closest('article').clientWidth, Port: right - left, Column: box.width,
                From: left - box.left, To: right - box.left, Phrase: pen.measureText('Other attributes go on the native').width,
                PageFits: root.scrollWidth <= root.clientWidth + 1 && main.scrollWidth <= main.clientWidth + 1,
                Clipped: clipped?.cells[0].innerText ?? '' });
        }
        """);
        return JsonSerializer.Deserialize<TableView>(metrics)!;
    }

    private async Task CheckWideParametersAsync(IPage page)
    {
        await OpenHtmlAsync(page, "/static/" + ButtonRoute + "#parameters");
        var table = ParameterTable(page);
        await Expect(table.Locator("tbody tr").Last.Locator("td").Last).ToHaveTextAsync(AttributesDescription);
        foreach (var width in new[] { 1440, 1024 })
        {
            await page.SetViewportSizeAsync(width, 900);
            var v = await MeasureParametersAsync(table);
            var geometry = $"{width}px: article {v.Article:F0}px, table viewport {v.Port:F0}px, description visible {v.Visible:F0}/{v.Column:F0}px";
            Require(v.From <= 1 && v.To >= v.Column - 1 && v.Visible >= v.Phrase && v.Clipped == "" && v.PageFits,
                $"Cropped or squeezed Parameters at {geometry}; clipped type/prose row '{v.Clipped}'.");
            Console.WriteLine("  Parameters " + geometry);
        }
    }

    private static async Task CheckNarrowParametersAsync(IPage page)
    {
        await page.SetViewportSizeAsync(320, 800);
        var table = ParameterTable(page);
        var port = page.GetByRole(AriaRole.Region).Filter(new() { Has = table }).And(page.Locator("[tabindex]"));
        await Expect(page.GetByRole(AriaRole.Main)).ToHaveCSSAsync("direction", "rtl");
        var view = await MeasureParametersAsync(table);
        Require(view.PageFits && view.Clipped == "" && view.Visible > 0,
            $"320px RTL: description must be readable before horizontal scrolling (visible {view.Visible:F0}/{view.Column:F0}px, cropped '{view.Clipped}').");
        await Expect(table.And(page.GetByRole(AriaRole.Table))).ToBeVisibleAsync();
        await Expect(table.GetByRole(AriaRole.Row)).ToHaveCountAsync(ParameterTargets.Count + 1);
        await Expect(table.GetByRole(AriaRole.Columnheader)).ToHaveTextAsync(new[] { "Parameter", "Type", "Default", "What it does" });
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = AttributesDescription })).ToBeVisibleAsync();
        await Expect(port).ToHaveAccessibleNameAsync(new Regex(@"\S"));
        await port.FocusAsync();
        await Expect(port).ToBeFocusedAsync();
        Require(await port.EvaluateAsync<int>("p => p.tabIndex") == 0, "The narrow table is not a keyboard tab stop.");
        Console.WriteLine($"  320px RTL: all description text fits the initial {view.Port:F0}px table viewport; 4 accessible columns, keyboard focus, no page overflow");
        await page.SetViewportSizeAsync(1440, 900);
    }
}
