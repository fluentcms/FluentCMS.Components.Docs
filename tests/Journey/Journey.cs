using System.Text.RegularExpressions;
using System.Web;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

internal enum CheckSet { Docs, Sample, Examples, Button }

internal sealed partial class Journey(IBrowser browser, Uri origin)
{
    private const string Appearance = "?theme=dark&density=compact&dir=rtl";
    private const string Missing = "zz-no-doc-matches-93817";
    private sealed record Mode(string Path, string Renderer)
    {
        public bool Interactive => Path != "static";
        public string Marker => $"[data-render-mode='{Renderer}'][data-interactive='{(Interactive ? "true" : "false")}']";
    }

    public async Task RunAsync(CheckSet scope)
    {
        Mode[] modes = [new("static", "Static"), new("server", "Server"), new("wasm", "WebAssembly")];
        List<string> failures = [];
        foreach (var mode in modes)
        {
            await using var context = await browser.NewContextAsync(new()
            {
                JavaScriptEnabled = mode.Interactive,
                ViewportSize = new() { Width = 1440, Height = 900 },
                Locale = "en-US"
            });
            context.SetDefaultTimeout(10_000);
            context.SetDefaultNavigationTimeout(30_000);
            var page = await context.NewPageAsync();
            bool buttonJourney = scope is CheckSet.Docs or CheckSet.Button;
            if (scope != CheckSet.Sample && mode.Path == "wasm") await StubClipboardAsync(page);
            page.PageError += (_, message) => Console.Error.WriteLine($"Browser: {message}");
            Console.WriteLine($"/{mode.Path}/ (JavaScript {(mode.Interactive ? "on" : "off")})");
            try
            {
                if (scope is CheckSet.Docs or CheckSet.Sample)
                {
                    bool sampleOnly = scope == CheckSet.Sample;
                    await OpenHtmlAsync(page, $"/{mode.Path}/" + (sampleOnly ? "sample" : Appearance));
                    await AtRouteAsync(page, mode, sampleOnly ? "sample" : "", !sampleOnly);
                    await ReadyAsync(page, mode);
                    if (!sampleOnly)
                        await FindDialogAsync(page, mode);
                    await CheckExampleAsync(page, mode);
                }
                if (scope != CheckSet.Sample && !mode.Interactive)
                    await CheckStaticPagesAsync(page, mode, scope);
                if (buttonJourney && !mode.Interactive)
                    await CheckStaticCopyAsync(mode);
                if (scope is CheckSet.Docs or CheckSet.Examples && mode.Path == "server")
                    await CheckLocalPaletteAsync(page, mode);
                if (buttonJourney && mode.Interactive)
                {
                    if (mode.Path == "wasm")
                    {
                        if (scope == CheckSet.Button)
                        {
                            await OpenHtmlAsync(page, $"/wasm/{Appearance}");
                            await ReadyAsync(page, mode);
                        }
                        double document = await page.EvaluateAsync<double>("performance.timeOrigin");
                        var navigation = page.GetByRole(AriaRole.Navigation, new() { Name = "Documentation", Exact = true });
                        await navigation.GetByRole(AriaRole.Link, new() { Name = "Button", Exact = true }).ClickAsync();
                        await AtRouteAsync(page, mode, ButtonRoute);
                        Require(await page.EvaluateAsync<double>("performance.timeOrigin") == document, "WASM Button must be reached via in-app navigation.");
                    }
                    else await OpenHtmlAsync(page, $"/{mode.Path}/{ButtonRoute}{Appearance}");
                    await AtRouteAsync(page, mode, ButtonRoute);
                    await ReadyAsync(page, mode);
                    await CheckSaveDraftAsync(page, mode);
                    await CheckParameterLinksAsync(page);
                    await CheckButtonCallbacksAsync(page, mode);
                    await CheckDraftResetAsync(DraftForm(page), checkBusySubmit: false);
                    if (mode.Path == "wasm") await CheckButtonCopyAsync(page, checkDenial: false);
                }
                if (scope is CheckSet.Docs or CheckSet.Examples && mode.Interactive)
                {
                    if (scope == CheckSet.Examples)
                    {
                        await OpenHtmlAsync(page, $"/{mode.Path}/{Appearance}");
                        await ReadyAsync(page, mode);
                    }
                    await WalkReferencePagesAsync(page, mode);
                }
            }
            catch (Exception error)
            {
                failures.Add(mode.Path);
                Console.Error.WriteLine($"FAIL /{mode.Path}/ at {page.Url}: {error.Message}");
            }
        }
        Require(failures.Count == 0, "Failed modes: " + string.Join(", ", failures));
    }

    private async Task FindDialogAsync(IPage page, Mode mode)
    {
        var main = page.GetByRole(AriaRole.Main);
        var install = new Regex(@"\bdotnet (?:add package|package add) FluentCMS\.Components --version 0\.1\.0-preview\.4(?=\s|$)");
        await Expect(main.GetByText(install).First).ToBeVisibleAsync();

        // The performance timeline belongs to a document, not a URL in Blazor's router.
        double started = mode.Path == "wasm" ? await page.EvaluateAsync<double>("performance.timeOrigin") : 0;
        var findLink = page.GetByRole(AriaRole.Link, new() { NameRegex = new(@"\bFind\b", RegexOptions.IgnoreCase) })
            .And(page.Locator("a[href*='find']")).First;
        await findLink.ClickAsync();
        await AtRouteAsync(page, mode, "find");
        await ReadyAsync(page, mode);

        if (mode.Interactive)
        {
            await page.Keyboard.PressAsync("Control+k");
            var palette = page.GetByRole(AriaRole.Dialog).And(page.Locator("dialog.fl-command-palette:modal"));
            var box = palette.GetByRole(AriaRole.Combobox);
            await Expect(box).ToBeFocusedAsync();
            await Expect(box).ToHaveValueAsync("");
            await Expect(palette.GetByRole(AriaRole.Option).First).ToBeVisibleAsync();
            await box.FillAsync(Missing);
            await Expect(palette.GetByRole(AriaRole.Status)).ToContainTextAsync($"Nothing matches “{Missing}”");
            await Expect(palette.GetByRole(AriaRole.Option)).ToHaveCountAsync(0);
            await box.FillAsync("badge");
            await Expect(palette.GetByRole(AriaRole.Option, new() { NameRegex = new(@"^Badge\b") })).ToHaveCountAsync(1);
            await box.FillAsync("dialog");
            var result = palette.GetByRole(AriaRole.Option, new() { NameRegex = new(@"^Dialog\b", RegexOptions.IgnoreCase) });
            await result.ClickAsync();
        }
        else
        {
            var suggestions = main.GetByRole(AriaRole.Link).And(page.Locator("a[href*='guides/'], a[href*='components/']"));
            await Expect(suggestions.First).ToBeVisibleAsync();
            var result = main.GetByRole(AriaRole.Link, new() { NameRegex = new(@"^Dialog\b", RegexOptions.IgnoreCase) })
                .And(page.Locator("a[href*='components/dialog']"));
            await StaticSearchAsync(page, mode, Missing);
            await Expect(main.GetByRole(AriaRole.Heading, new() { Name = "No matching pages", Exact = true })).ToBeVisibleAsync();
            await Expect(result).ToHaveCountAsync(0);
            await StaticSearchAsync(page, mode, "dialog");
            await result.ClickAsync();
        }

        await AtRouteAsync(page, mode, "components/dialog");
        await ReadyAsync(page, mode);
        await Expect(main).ToHaveCSSAsync("direction", "rtl");
        if (mode.Path == "wasm")
        {
            Require(await page.EvaluateAsync<double>("performance.timeOrigin") == started,
                "Home → Find → Dialog replaced the WASM document; this was not in-app navigation.");
            Console.WriteLine("  WASM Home → Find → Dialog: same browser document");
        }
    }

    private async Task StaticSearchAsync(IPage page, Mode mode, string term)
    {
        var input = page.GetByRole(AriaRole.Main).Locator("form input[name='q']:visible");
        await input.FillAsync(term);
        var request = await page.RunAndWaitForRequestAsync(() => input.PressAsync("Enter"),
            request => request.IsNavigationRequest && request.Frame == page.MainFrame);
        var target = new Uri(request.Url);
        Require(request.Method == "GET" && target.GetLeftPart(UriPartial.Path) == new Uri(origin, "/static/find").AbsoluteUri
            && HttpUtility.ParseQueryString(target.Query)["q"] == term, $"Expected a native GET for '{term}', got {request.Method} {target}");
        await page.WaitForURLAsync(request.Url);
        await AtRouteAsync(page, mode, "find");
        Console.WriteLine($"  GET {target.PathAndQuery}");
    }

    private static async Task CheckExampleAsync(IPage page, Mode mode)
    {
        await Expect(page.Locator("html")).ToHaveCSSAsync("--fl-size-m", new Regex(@"\S"));
        var shell = page.Locator(mode.Marker);
        var opener = shell.GetByRole(AriaRole.Button, new() { Name = "Open example", Exact = true });
        var modal = shell.GetByRole(AriaRole.Dialog, new() { Name = "Review changes", Exact = true })
            .And(page.Locator("dialog:modal"));
        var counter = shell.GetByRole(AriaRole.Status).Filter(new() { HasTextRegex = new(@"^Close callbacks: \d+$") });
        await Expect(counter).ToBeVisibleAsync();
        await Expect(counter).ToHaveTextAsync("Close callbacks: 0");
        await opener.ClickAsync();
        await OpenedAsync();
        if (mode.Path == "wasm" && Environment.GetEnvironmentVariable("JOURNEY_SCREENSHOT") is { Length: > 0 } path)
        {
            await page.ScreenshotAsync(new() { Path = path });
            Console.WriteLine($"  Review screenshot: {path}");
        }
        await modal.GetByRole(AriaRole.Button, new() { Name = "Done", Exact = true }).ClickAsync();
        await ClosedAsync(mode.Interactive ? 1 : 0);

        await page.Keyboard.PressAsync("Enter");
        await OpenedAsync();
        await page.Keyboard.PressAsync("Escape");
        await ClosedAsync(mode.Interactive ? 2 : 0);
        Console.WriteLine($"  {page.Url}: {mode.Renderer}, Done + Escape restore focus; close callbacks {(mode.Interactive ? "0 → 1 → 2" : "0 → 0 → 0")}");

        async Task OpenedAsync()
        {
            await Expect(modal).ToBeVisibleAsync();
            // A native dialog can already be modal before .NET has received its opening toggle.
            if (mode.Interactive)
                await Expect(modal).ToHaveAttributeAsync("data-fl-overlay-open", new Regex(@"^1:[1-9][0-9]*$"));
        }

        async Task ClosedAsync(int count)
        {
            await Expect(modal).ToBeHiddenAsync();
            await Expect(opener).ToBeFocusedAsync();
            await Expect(counter).ToHaveTextAsync($"Close callbacks: {count}");
        }
    }

    private async Task OpenHtmlAsync(IPage page, string path)
    {
        var url = new Uri(origin, path).AbsoluteUri;
        var response = await page.GotoAsync(url, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        Require(response is { Status: 200 } && response.Headers["content-type"].StartsWith("text/html"),
            $"Expected HTML 200 for {url}, got {response?.Status}");
    }

    private async Task AtRouteAsync(IPage page, Mode mode, string route, bool settings = true)
    {
        var path = new Uri(origin, $"/{mode.Path}/{route}").GetLeftPart(UriPartial.Path);
        await page.WaitForURLAsync(url => new Uri(url).GetLeftPart(UriPartial.Path) == path);
        if (settings)
        {
            var query = HttpUtility.ParseQueryString(new Uri(page.Url).Query);
            Require(query["theme"] == "dark" && query["density"] == "compact" && query["dir"] == "rtl",
                $"Lost theme=dark, density=compact or dir=rtl: {page.Url}");
        }
    }

    private static Task ReadyAsync(IPage page, Mode mode) =>
        Expect(page.Locator(mode.Marker)).ToBeVisibleAsync(new() { Timeout = mode.Interactive ? 90_000 : 10_000 });

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
