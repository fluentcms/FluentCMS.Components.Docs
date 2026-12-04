using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

internal sealed partial class Journey
{
    private static Task StubClipboardAsync(IPage page) => page.AddInitScriptAsync("""
        (() => {
            const probe = window.__journeyClipboard = { writes: [], deny: false };
            probe.api = { writeText: async text => {
                if (probe.deny) throw new DOMException('Denied by test clipboard', 'NotAllowedError');
                probe.writes.push(text);
            } };
            Object.defineProperty(navigator, 'clipboard', { value: probe.api });
            const execute = document.execCommand.bind(document);
            document.execCommand = (command, ...args) => /^(copy|cut)$/i.test(command) ? false : execute(command, ...args);
        })();
        """);

    private async Task CheckStaticCopyAsync(Mode mode)
    {
        await using var context = await browser.NewContextAsync(new() { JavaScriptEnabled = true });
        var page = await context.NewPageAsync();
        await StubClipboardAsync(page);
        await OpenHtmlAsync(page, $"/static/{ButtonRoute}{Appearance}");
        await ReadyAsync(page, mode);
        await CheckButtonCopyAsync(page, checkDenial: true);
    }

    private static async Task<ILocator> CopyButtonAsync(ILocator pair)
    {
        var host = pair.Locator("docs-source-copy[data-source-id]");
        var fullId = await pair.Locator("[data-source] code[data-full-source]").GetAttributeAsync("id");
        Require(!string.IsNullOrEmpty(fullId), "Copy needs to identify the complete source.");
        await Expect(host).ToHaveAttributeAsync("data-source-id", fullId!);
        var title = await pair.GetByRole(AriaRole.Heading).First.InnerTextAsync();
        var button = host.Locator("button");
        await Expect(button).ToHaveTextAsync("Copy");
        await Expect(button).ToHaveAccessibleNameAsync($"Copy {title} code", new() { IgnoreCase = true });
        await Expect(button).ToBeVisibleAsync();
        return button;
    }

    private async Task CheckButtonCopyAsync(IPage page, bool checkDenial)
    {
        if (checkDenial)
            foreach (var id in ButtonIds.Where(id => id != "form")) await CopyButtonAsync(Pair(page, id));

        var form = Pair(page, "form");
        var full = form.Locator("[data-source] code[data-full-source]");
        var copy = await CopyButtonAsync(form);
        var expected = await SourceFenceAsync(page, ButtonRoute, ButtonIds, "form");

        await Expect(form.Locator("[data-source-excerpt]")).ToBeVisibleAsync();
        await Expect(full).ToBeHiddenAsync();
        await CheckCopiedFenceAsync(copy, expected);
        Console.WriteLine($"  {(checkDenial ? "Static, JS on, no circuit" : "WASM, after in-app navigation")}: copied complete collapsed Form ({expected.Length} chars) to stub clipboard");

        if (checkDenial)
        {
            await Expect(full).ToBeHiddenAsync();
            await page.EvaluateAsync("() => { window.__journeyClipboard.deny = true; }");
            await copy.ClickAsync();
            await Expect(full).ToBeVisibleAsync();
            await Expect(form.Locator("[data-source-excerpt]")).ToBeHiddenAsync();
            // Selection.toString() can omit the last rendered LF; the DOM range retains it.
            await page.WaitForFunctionAsync("""
                ({ id, expected }) => {
                    const selection = getSelection(), code = document.getElementById(id);
                    if (!code || selection?.rangeCount !== 1) return false;
                    const range = selection.getRangeAt(0);
                    return code.contains(range.commonAncestorContainer) && range.toString() === code.textContent
                        && range.cloneContents().textContent === code.textContent && code.textContent.replace(/\r\n/g, '\n') === expected;
                }
                """, new { id = await full.GetAttributeAsync("id"), expected });
            Console.WriteLine("  Clipboard denial revealed and selected the exact complete Form source");
        }
    }

    private async Task<string> SourceFenceAsync(IPage page, string route, string[] ids, string id)
    {
        var path = "/llms/" + route + ".md";
        var md = await page.APIRequest.GetAsync(new Uri(origin, path).AbsoluteUri, new() { MaxRedirects = 0 });
        Require(md.Status == 200, $"{path} returned {md.Status}");
        var fences = RazorFences((await md.TextAsync()).Replace("\r\n", "\n"));
        Require(fences.Length == ids.Length, $"Expected {ids.Length} complete fences in {path}, got {fences.Length}.");
        return fences[Array.IndexOf(ids, id)];
    }

    private static async Task CheckCopiedFenceAsync(ILocator copy, string expected)
    {
        var page = copy.Page;
        Require(await page.EvaluateAsync<bool>("!!window.__journeyClipboard && navigator.clipboard === window.__journeyClipboard.api"),
            "Refusing to click Copy: the page-local clipboard stub is not installed.");
        int before = await page.EvaluateAsync<int>("window.__journeyClipboard.writes.length");
        await copy.ClickAsync();
        await page.WaitForFunctionAsync("before => window.__journeyClipboard.writes.length === before + 1", before);
        var written = (await page.EvaluateAsync<string>("window.__journeyClipboard.writes.at(-1)")).Replace("\r\n", "\n");
        Require(written == expected, $"Copied source differs from Markdown at {page.Url} (clipboard {written.Length}, expected {expected.Length} chars).");
    }
}
