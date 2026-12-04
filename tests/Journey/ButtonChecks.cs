using System.Text.RegularExpressions;
using System.Web;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

internal sealed partial class Journey
{
    private static ILocator Button(ILocator scope, string name) => scope.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
    private static ILocator ButtonPreview(IPage page, string id) => Pair(page, id).Locator("[data-preview]");
    private static ILocator DraftForm(IPage page) => ButtonPreview(page, "form").GetByRole(AriaRole.Form, new() { Name = "Draft example", Exact = true });

    private static async Task CheckButtonPreviewAsync(ILocator preview, string id)
    {
        switch (id)
        {
            case "default-buttons" or "danger-buttons":
                var controls = preview.Locator("button");
                string[] labels = ["Primary", "Secondary", "Subtle"];
                string[] weights = [".fl-button--primary", ":not(.fl-button--primary):not(.fl-button--subtle)", ".fl-button--subtle"];
                await Expect(controls).ToHaveCountAsync(3);
                for (int i = 0; i < labels.Length; i++)
                {
                    var tone = id == "danger-buttons" ? ".fl-button--danger" : ":not(.fl-button--danger)";
                    var control = controls.Nth(i).And(preview.Locator("button.fl-button" + weights[i] + tone));
                    await Expect(control).ToHaveTextAsync(id == "danger-buttons" ? "Delete draft" : labels[i]);
                    await Expect(control).ToBeVisibleAsync();
                }
                break;
            case "sizes":
                var saves = preview.Locator("button");
                await Expect(saves).ToHaveTextAsync(new[] { "Save", "Save", "Save" });
                await Expect(saves.Locator("svg, .fl-icon")).ToHaveCountAsync(0);
                var heights = new List<float>();
                foreach (var size in new[] { ".fl-button--s", ":not(.fl-button--s):not(.fl-button--l)", ".fl-button--l" })
                {
                    var button = saves.Nth(heights.Count).And(preview.Locator("button.fl-button" + size));
                    await Expect(button).ToBeVisibleAsync();
                    heights.Add((await button.BoundingBoxAsync())!.Height);
                }
                Require(heights[0] < heights[1] && heights[1] < heights[2], $"Expected Small < Medium < Large, got {string.Join(", ", heights)}px");
                break;
            case "icons":
                await Expect(preview.Locator("button.fl-button")).ToHaveCountAsync(3);
                var iconOnly = preview.Locator("button.fl-button--icon");
                await Expect(iconOnly).ToHaveAccessibleNameAsync(new Regex(@"\S"));
                await Expect(iconOnly.Locator(".fl-icon")).ToBeVisibleAsync();
                await Expect(preview.Locator("[popover], [popovertarget]")).ToHaveCountAsync(0);
                var positions = await preview.Locator("button.fl-button:not(.fl-button--icon)").EvaluateAllAsync<string[]>("""
                    buttons => buttons.map(b => {
                        const icon = b.querySelector('.fl-icon'), words = document.createTreeWalker(b, NodeFilter.SHOW_TEXT);
                        for (let t; (t = words.nextNode());) {
                            if (icon && !icon.contains(t) && t.textContent.trim())
                                return icon.compareDocumentPosition(t) & Node.DOCUMENT_POSITION_FOLLOWING ? 'leading' : 'trailing';
                        }
                        return 'missing';
                    })
                    """);
                Require(positions.Contains("leading") && positions.Contains("trailing"), "Expected both a leading and a trailing icon beside visible button text.");
                break;
            case "directional-icons":
                var next = Button(preview, "Next step");
                await Expect(next).ToHaveCountAsync(2);
                var stepTarget = await next.First.GetAttributeAsync("popovertarget") ?? throw new InvalidOperationException("Next step needs a native popover target.");
                await Expect(next.Last).ToHaveAttributeAsync("popovertarget", stepTarget);
                await Expect(preview.Locator("[popover]")).ToHaveAttributeAsync("id", stepTarget);
                foreach (var direction in new[] { "ltr", "rtl" })
                {
                    var comparison = preview.GetByRole(AriaRole.Region, new() { Name = direction == "ltr" ? "Left to right (LTR)" : "Right to left (RTL)", Exact = true });
                    var trigger = Button(comparison, "Next step");
                    await Expect(trigger).ToHaveCSSAsync("direction", direction);
                    var arrow = trigger.Locator("svg.fl-icon--directional");
                    await Expect(arrow).ToBeVisibleAsync();
                    var xScale = await arrow.EvaluateAsync<double>("svg => svg.getScreenCTM().a");
                    Require(direction == "ltr" ? xScale > 0 : xScale < 0, $"{direction} Next step arrow has screen X scale {xScale}");
                }
                break;
            case "toggle-buttons":
                foreach (var name in new[] { "Bold", "Italic" })
                    await Expect(Button(preview, name).And(preview.Locator("button.fl-button--icon")).Locator(".fl-icon")).ToBeVisibleAsync();
                break;
            case "states":
                await Expect(preview.Locator("button.fl-button[aria-busy='true'][aria-disabled='true']:not(:disabled)").First).ToBeVisibleAsync();
                await Expect(preview.Locator("button.fl-button:disabled:not([aria-busy='true'])").First).ToBeVisibleAsync();
                break;
            case "saving-a-draft":
                await Expect(preview.GetByRole(AriaRole.Checkbox, new() { Name = "Draft reviewed", Exact = true })).ToBeDisabledAsync();
                await Expect(Button(preview, "Save draft")).ToBeDisabledAsync();
                await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("Saved locally: 0");
                await Expect(preview.GetByText("Server or WebAssembly", new() { Exact = false })).ToBeVisibleAsync();
                break;
            case "content-and-attributes":
                await CheckAttachmentsAsync(preview);
                break;
            case "full-width":
                var regular = Button(preview, "Content width");
                await Expect(regular).ToBeVisibleAsync();
                var intrinsic = (await regular.BoundingBoxAsync())!.Width;
                var blocks = preview.Locator("button.fl-button--block");
                await Expect(blocks).ToHaveCountAsync(2);
                foreach (var block in await blocks.AllAsync())
                {
                    var widths = await block.EvaluateAsync<double[]>("""
                        b => { const p = b.parentElement, s = getComputedStyle(p);
                            return [b.getBoundingClientRect().width, p.clientWidth - parseFloat(s.paddingLeft) - parseFloat(s.paddingRight)]; }
                        """);
                    Require(Math.Abs(widths[0] - widths[1]) <= 1 && widths[0] > intrinsic + 1,
                        $"Block {widths[0]}px should fill its {widths[1]}px container; intrinsic control {intrinsic}px.");
                }
                break;
            case "actions-and-links":
                await Expect(Button(preview, "Count a click")).ToBeVisibleAsync();
                break;
            case "form":
                await Expect(preview.GetByRole(AriaRole.Textbox, new() { Name = "Draft title", Exact = true })).ToBeVisibleAsync();
                break;
            default: throw new InvalidOperationException($"No Button check for '{id}'.");
        }
    }

    private static async Task CheckAttachmentsAsync(ILocator preview)
    {
        var attachments = preview.GetByRole(AriaRole.Button, new() { NameRegex = new(@"^Attachments\s*2$") });
        await Expect(attachments).ToContainTextAsync("Attachments");
        await Expect(attachments.Locator(".fl-badge")).ToHaveTextAsync("2");
        var iconOnly = Button(preview, "Show attached files");
        await Expect(iconOnly.Locator(".fl-icon")).ToBeVisibleAsync();
        var popover = preview.GetByRole(AriaRole.Dialog, new() { Name = "Attached files", Exact = true })
            .And(preview.Locator("[popover]:popover-open"));
        foreach (var trigger in new[] { attachments, iconOnly })
        {
            await Expect(trigger).ToHaveAttributeAsync("aria-haspopup", "dialog");
            await Expect(trigger).ToHaveAttributeAsync("aria-describedby", "button-files-help");
            await Expect(trigger).ToHaveAttributeAsync("popovertarget", "button-attached-files");
            await Expect(trigger).ToHaveAccessibleDescriptionAsync(new Regex(@"\S"));
            await trigger.ClickAsync();
            await Expect(popover).ToBeVisibleAsync();
            await Expect(popover.GetByRole(AriaRole.Listitem)).ToHaveTextAsync(new[] { "Outline.pdf", "Review notes.txt" });
            await preview.Page.Keyboard.PressAsync("Escape");
            await Expect(popover).ToBeHiddenAsync();
        }
        Console.WriteLine("  No JS: Attachments 2 and Show attached files both opened the named native file list");
    }

    private static async Task CheckSaveDraftAsync(IPage page, Mode mode)
    {
        var preview = ButtonPreview(page, "saving-a-draft");
        var reviewed = preview.GetByRole(AriaRole.Checkbox, new() { Name = "Draft reviewed", Exact = true });
        var save = Button(preview, "Save draft");
        var status = preview.GetByRole(AriaRole.Status);
        await Expect(status).ToHaveTextAsync("Saved locally: 0");
        await Expect(reviewed).Not.ToBeCheckedAsync();
        await Expect(save).ToBeDisabledAsync();
        await reviewed.CheckAsync();
        await Expect(save).ToBeEnabledAsync();
        await using var original = await save.ElementHandleAsync() ?? throw new InvalidOperationException("Missing Save draft button");
        await save.ClickAsync();
        var busy = preview.Locator("button[aria-busy='true'][aria-disabled='true']");
        await Expect(status).ToHaveTextAsync("Saving draft…");
        Require(await busy.EvaluateAsync<bool>("(button, original) => button === original", original), "Save draft replaced the original control while busy.");
        await Expect(busy).ToBeFocusedAsync();
        // Only a busy button matches, and this pointer click must not wait until it becomes enabled.
        await busy.ClickAsync(new() { Force = true });
        await Expect(save).ToBeEnabledAsync();
        await Expect(status).ToHaveTextAsync("Saved locally: 1");
        Console.WriteLine($"  {mode.Renderer} Save draft: review enabled save, same button went busy; repeat activation produced only Saved locally: 1");
    }

    private static async Task CheckButtonCallbacksAsync(IPage page, Mode mode)
    {
        var actions = ButtonPreview(page, "actions-and-links");
        var toggles = ButtonPreview(page, "toggle-buttons");
        var bold = Button(toggles, "Bold");
        var italic = Button(toggles, "Italic");
        await Expect(actions.GetByText("Clicks: 0", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(bold).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(italic).ToHaveAttributeAsync("aria-pressed", "false");
        await Button(actions, "Count a click").ClickAsync();
        await bold.ClickAsync();
        await italic.PressAsync("Space");
        await Expect(actions.GetByText($"Clicks: {(mode.Interactive ? 1 : 0)}", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(bold).ToHaveAttributeAsync("aria-pressed", mode.Interactive ? "false" : "true");
        await Expect(italic).ToHaveAttributeAsync("aria-pressed", mode.Interactive ? "true" : "false");
        Console.WriteLine($"  {mode.Renderer} Button: {(mode.Interactive ? "Clicks: 1, Bold off / Italic on" : "Clicks: 0, Bold on / Italic off (no JS)")}");
    }

    private async Task CheckButtonFormAsync(IPage page, Mode mode)
    {
        var preview = ButtonPreview(page, "form");
        var form = DraftForm(page);
        await Expect(Button(form, "Disabled submit").And(form.Locator("button:disabled"))).ToBeVisibleAsync();
        int navigations = 0;
        void Track(object? _, IRequest request)
        {
            if (request.IsNavigationRequest && request.Frame == page.MainFrame) Interlocked.Increment(ref navigations);
        }
        page.Request += Track;
        try
        {
            await CheckDraftResetAsync(form, checkBusySubmit: true);
            const string submitted = "Revised draft & notes";
            await form.GetByRole(AriaRole.Textbox, new() { Name = "Draft title", Exact = true }).FillAsync(submitted);
            var submit = Button(form, "Submit example").And(form.Locator("button[type='submit']"));
            var request = await page.RunAndWaitForRequestAsync(() => submit.ClickAsync(), r => r.IsNavigationRequest && r.Frame == page.MainFrame);
            var target = new Uri(request.Url);
            var query = HttpUtility.ParseQueryString(target.Query);
            Require(request.Method == "GET" && target.GetLeftPart(UriPartial.Path) == new Uri(origin, "/static/" + ButtonRoute).AbsoluteUri
                && query["button-title"] == submitted && query["button-result"] == "submitted", $"Unexpected Button submission: {request.Method} {target}");
            await page.WaitForURLAsync(url => new Uri(url).GetLeftPart(UriPartial.Query) == target.GetLeftPart(UriPartial.Query));
            await AtRouteAsync(page, mode, ButtonRoute);
            Require(navigations == 1, $"Only the enabled submit should navigate; observed {navigations} document requests.");
            Require(new Uri(page.Url).Fragment == "#button-submit-result", $"Expected the submitted result fragment: {page.Url}");
            await Expect(preview.Locator(":target")).ToHaveTextAsync($"Submitted title: {submitted}");
            Console.WriteLine($"  Busy reset/submit inert, reset restored First draft; {request.Method} {target.PathAndQuery}");

            var before = new Uri(page.Url);
            var type = ParameterTable(page).Locator("tbody tr > :first-child").GetByRole(AriaRole.Link, new() { Name = "Type", Exact = true });
            var href = new Uri(await type.EvaluateAsync<string>("a => a.href"));
            Require(href.GetLeftPart(UriPartial.Path) == before.GetLeftPart(UriPartial.Path) && href.Fragment == "#form",
                $"Expected Type to link to #form on the submitted Button page, got {href}");
            await type.ClickAsync();
            await page.WaitForURLAsync(url => new Uri(url).Fragment == "#form");
            Require(SamePageAndQuery(before, new Uri(page.Url)), $"Type lost the submitted page or query: {before} → {page.Url}");
            await Expect(Pair(page, "form").And(page.Locator(":target"))).ToBeInViewportAsync();
            var result = preview.Locator("#button-submit-result");
            await Expect(result).ToBeVisibleAsync();
            await Expect(result).ToHaveTextAsync($"Submitted title: {submitted}");
            Console.WriteLine("  No JS: Type → #form retained the full GET query and submitted title");
        }
        finally { page.Request -= Track; }
    }

    private static async Task CheckDraftResetAsync(ILocator form, bool checkBusySubmit)
    {
        var title = form.GetByRole(AriaRole.Textbox, new() { Name = "Draft title", Exact = true });
        await Expect(title).ToHaveValueAsync("First draft");
        var defaultValue = await title.EvaluateAsync<string>("input => input.defaultValue");
        await title.FillAsync("Unsaved edits");
        foreach (var name in checkBusySubmit ? new[] { "Busy reset", "Busy submit" } : new[] { "Busy reset" })
        {
            var busy = Button(form, name);
            await Expect(busy).ToHaveAttributeAsync("aria-busy", "true");
            await busy.FocusAsync();
            await Expect(busy).ToBeFocusedAsync();
            await form.Page.Keyboard.PressAsync("Enter");
            await Expect(title).ToHaveValueAsync("Unsaved edits");
        }
        Console.WriteLine($"  Native reset: initial 'First draft', DOM defaultValue '{defaultValue}', busy reset kept the edit");
        await Button(form, "Reset example").And(form.Locator("button[type='reset']")).ClickAsync();
        await Expect(title).ToHaveValueAsync("First draft");
    }

    private static async Task FollowButtonLinkAsync(IPage page)
    {
        var preview = ButtonPreview(page, "actions-and-links");
        var busy = preview.GetByRole(AriaRole.Link, new() { Name = "Busy link", Exact = true });
        var disabled = preview.GetByRole(AriaRole.Link, new() { Name = "Disabled link", Exact = true });
        await Expect(busy).ToHaveAttributeAsync("aria-busy", "true");
        foreach (var link in new[] { busy, disabled })
        {
            await Expect(link).ToHaveAttributeAsync("aria-disabled", "true");
            Require(await link.GetAttributeAsync("href") is null, "An unavailable Button link still has an href.");
        }
        Require(await disabled.GetAttributeAsync("tabindex") is null or "-1", "Disabled link is a tab stop.");
        await busy.FocusAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        await page.Keyboard.PressAsync("Tab");
        await Expect(busy).ToBeFocusedAsync();
        var current = new Uri(page.Url);
        await page.Keyboard.PressAsync("Enter");
        Require(page.Url == current.AbsoluteUri, "Activating the busy link changed the URL.");
        var live = preview.GetByRole(AriaRole.Link, new() { Name = "Go to details", Exact = true }).And(preview.Locator("a[href]"));
        var target = new Uri(await live.EvaluateAsync<string>("a => a.href"));
        Require(SamePageAndQuery(current, target) && target.Fragment == "#button-link-target", $"Expected same-page details link preserving {current.Query}; got {target}");
        await live.PressAsync("Enter");
        await page.WaitForURLAsync(target.AbsoluteUri);
        await Expect(page.Locator(":target")).ToHaveAttributeAsync("id", "button-link-target");
        Console.WriteLine("  Busy link tabbable without href, disabled link out of tab order; native link reached #button-link-target");
    }

    private static bool SamePageAndQuery(Uri current, Uri target)
    {
        var query = HttpUtility.ParseQueryString(current.Query);
        var next = HttpUtility.ParseQueryString(target.Query);
        return current.GetLeftPart(UriPartial.Path) == target.GetLeftPart(UriPartial.Path) && query.Count == next.Count
            && query.AllKeys.All(key => query.GetValues(key)!.SequenceEqual(next.GetValues(key) ?? []));
    }
}
