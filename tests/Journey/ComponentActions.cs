using System.Web;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

internal sealed partial class Journey
{
    private static async Task<ILocator> OpenMenuAsync(ILocator preview, string name)
    {
        await Button(preview, name).ClickAsync();
        var menu = preview.GetByRole(AriaRole.Menu, new() { Name = name, Exact = true }).And(preview.Locator("[popover]:popover-open"));
        await Expect(menu).ToBeVisibleAsync();
        return menu;
    }

    private async Task SubmitReferenceAsync(ILocator submit, Mode mode, string route, string key, params string[] values)
    {
        var page = submit.Page;
        var request = await page.RunAndWaitForRequestAsync(() => submit.ClickAsync(), r => r.IsNavigationRequest && r.Frame == page.MainFrame);
        var target = new Uri(request.Url);
        var query = HttpUtility.ParseQueryString(target.Query);
        Require(request.Method == "GET" && target.GetLeftPart(UriPartial.Path) == new Uri(origin, $"/{mode.Path}/{route}").AbsoluteUri &&
            (query.GetValues(key) ?? []).SequenceEqual(values), $"Expected native GET {route} with {key}={string.Join(",", values)}, got {request.Method} {target}");
        await page.WaitForURLAsync(url => SamePageAndQuery(target, new Uri(url)));
        await AtRouteAsync(page, mode, route);
        Console.WriteLine($"  Native GET {target.PathAndQuery}");
    }

    private static async Task FollowReferenceAnchorAsync(ILocator link, string fragment)
    {
        var page = link.Page;
        var before = new Uri(page.Url);
        var href = new Uri(await link.EvaluateAsync<string>("a => a.href"));
        Require(SamePageAndQuery(before, href) && href.Fragment == "#" + fragment, $"{before}: wrong in-page link {href}");
        await link.ClickAsync();
        await page.WaitForURLAsync(url => SamePageAndQuery(before, new Uri(url)) && new Uri(url).Fragment == "#" + fragment);
        await Expect(page.Locator(":target")).ToHaveAttributeAsync("id", fragment);
    }

    private async Task CheckNativeReferenceAsync(IPage page, Mode mode, ComponentPage doc)
    {
        if (doc.Slug == "split-button")
        {
            var split = Preview(page, "actions-and-menus");
            await Button(split, "Review draft").ClickAsync();
            await Expect(split.GetByRole(AriaRole.Dialog, new() { Name = "Draft review", Exact = true })).ToBeVisibleAsync();
            await Expect(split.GetByRole(AriaRole.Menu)).ToHaveCountAsync(0);
            await page.Keyboard.PressAsync("Escape");
            var menu = await OpenMenuAsync(split, "More review options");
            await Expect(split.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
            await menu.GetByRole(AriaRole.Menuitem, new() { Name = "Review checklist", Exact = true }).ClickAsync();
            await Expect(split.GetByRole(AriaRole.Dialog, new() { Name = "Review checklist", Exact = true })).ToBeVisibleAsync();
            await page.Keyboard.PressAsync("Escape");

            var report = Preview(page, "form-actions");
            await SubmitReferenceAsync(Button(report, "Preview summary"), mode, doc.Route, "split-report", "summary");
            await Expect(report.GetByRole(AriaRole.Status)).ToHaveTextAsync("Summary: 3 drafts.");
            var formats = await OpenMenuAsync(report, "Other report formats");
            await SubmitReferenceAsync(formats.GetByRole(AriaRole.Menuitem, new() { Name = "Preview details" }), mode, doc.Route, "split-report", "details");
            await Expect(report.GetByRole(AriaRole.Status)).ToHaveTextAsync("Details: 2 in review, 1 ready.");
            var reading = await OpenMenuAsync(Preview(page, "links-and-alternatives"), "Other reading options");
            await FollowReferenceAnchorAsync(reading.GetByRole(AriaRole.Menuitem, new() { Name = "Read the checklist" }), "split-reading-checklist");
            await Expect(report.GetByRole(AriaRole.Status)).ToHaveTextAsync("Details: 2 in review, 1 ready.");
            Console.WriteLine("  No JS: split primary and toggle opened different controls; menu link kept the selected report");
        }
        else if (doc.Slug == "menu")
        {
            var filters = Preview(page, "links-and-form-actions");
            var menu = await OpenMenuAsync(filters, "Browse drafts");
            await SubmitReferenceAsync(menu.GetByRole(AriaRole.Menuitem, new() { Name = "Show review drafts" }), mode, doc.Route, "menu-filter", "review");
            await Expect(filters.GetByRole(AriaRole.Status)).ToHaveTextAsync("Review drafts: Outline.");
            var parameter = ParameterTable(page).Nth(1).GetByRole(AriaRole.Link, new() { Name = "AdditionalAttributes", Exact = true });
            await FollowReferenceAnchorAsync(parameter, "links-and-form-actions");
            await Expect(filters.GetByRole(AriaRole.Status)).ToHaveTextAsync("Review drafts: Outline.");
        }
        else if (doc.Slug == "tag")
        {
            var topics = Preview(page, "remove-with-a-form");
            var values = new List<string>();
            foreach (var topic in new[] { "Design", "Research" })
            {
                values.Add(topic);
                var remove = topics.Locator($"button[type=submit][name=tag-removed][value='{topic}']");
                await SubmitReferenceAsync(remove, mode, doc.Route, "tag-removed", [.. values]);
                await Expect(remove).ToHaveCountAsync(0);
            }
            var parameter = ParameterTable(page).GetByRole(AriaRole.Link, new() { Name = "RemoveSubmit", Exact = true });
            await FollowReferenceAnchorAsync(parameter, "remove-with-a-form");
            await SubmitReferenceAsync(Button(topics, "Restore all topics"), mode, doc.Route, "tag-removed");
            await Expect(topics.Locator("button[name=tag-removed][value=Design]")).ToBeVisibleAsync();
        }
        else if (doc.Slug == "alert")
        {
            var notice = Preview(page, "dismiss-with-a-form");
            await SubmitReferenceAsync(notice.Locator(".fl-alert button[type=submit]"), mode, doc.Route, "alert-dismissed", "maintenance");
            await Expect(notice.Locator(".fl-alert")).ToHaveCountAsync(0);
            await SubmitReferenceAsync(Button(notice, "Show notice again"), mode, doc.Route, "alert-dismissed");
            await Expect(notice.Locator(".fl-alert")).ToBeVisibleAsync();
        }
        else if (doc.Slug == "card")
            await FollowReferenceAnchorAsync(Preview(page, "linked-card").GetByRole(AriaRole.Link), "card-photo-checklist");
    }

    private static async Task CheckReferenceCallbacksAsync(IPage page, ComponentPage doc, Mode mode)
    {
        var before = page.Url;
        if (mode.Path == "server" && doc.Slug == "split-button")
        {
            var export = Preview(page, "busy-and-disabled");
            var toggle = Button(export, "Other export options");
            var status = export.GetByRole(AriaRole.Status);
            await Expect(export.GetByText("Selected format: Full report", new() { Exact = true })).ToBeVisibleAsync();
            await Expect(status).ToHaveTextAsync("Prepared locally: 0");
            await toggle.PressAsync("ArrowDown");
            var menu = export.GetByRole(AriaRole.Menu, new() { Name = "Other export options", Exact = true });
            var items = menu.GetByRole(AriaRole.Menuitem);
            var summary = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Use summary format", Exact = true });
            await Expect(items.First).ToBeFocusedAsync();
            int count = await items.CountAsync();
            for (int i = 0; i < count && !await summary.EvaluateAsync<bool>("item => item === document.activeElement"); i++)
                await page.Keyboard.PressAsync("ArrowDown");
            await Expect(summary).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Expect(menu).ToBeHiddenAsync();
            await Expect(toggle).ToBeEnabledAsync();
            await Expect(toggle).ToBeFocusedAsync();
            await Expect(export.GetByText("Selected format: Summary only", new() { Exact = true })).ToBeVisibleAsync();
            await Expect(status).ToHaveTextAsync("Prepared locally: 0");
            await Button(export, "Prepare export").ClickAsync();
            await Expect(status).ToHaveTextAsync("Preparing export…");
            await Expect(export.Locator("button[aria-busy='true'][aria-disabled='true']")).ToBeFocusedAsync();
            await Expect(toggle).ToBeDisabledAsync();
            await Expect(status).ToHaveTextAsync("Prepared locally: 1");
            await Expect(toggle).ToBeEnabledAsync();
            await Expect(export.GetByText("Last preview: Summary only", new() { Exact = true })).ToBeVisibleAsync();
        }
        else if (mode.Path == "wasm" && doc.Slug == "menu")
        {
            var view = Preview(page, "checked-items-and-choices");
            var menu = await OpenMenuAsync(view, "View options");
            var owner = menu.GetByRole(AriaRole.Menuitemcheckbox, new() { Name = "Show owner", Exact = true });
            var title = menu.GetByRole(AriaRole.Menuitemradio, new() { Name = "Title", Exact = true });
            var updated = menu.GetByRole(AriaRole.Menuitemradio, new() { Name = "Last updated", Exact = true });
            await Expect(owner).ToBeCheckedAsync();
            await Expect(title).ToBeCheckedAsync();
            await owner.ClickAsync();
            await updated.ClickAsync();
            await Expect(view.GetByRole(AriaRole.Status)).ToHaveTextAsync("Owner: hidden · Sort: Last updated");
            await Expect(owner).Not.ToBeCheckedAsync();
            await Expect(title).Not.ToBeCheckedAsync();
            await Expect(updated).ToBeCheckedAsync();
            await page.Keyboard.PressAsync("Escape");
        }
        else if (mode.Path == "wasm" && doc.Slug == "tag")
        {
            var recipients = Preview(page, "remove-with-a-callback").GetByRole(AriaRole.List, new() { Name = "Recipients", Exact = true });
            await Expect(recipients.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(3);
            var jonas = recipients.GetByRole(AriaRole.Listitem).Filter(new() { HasText = "Jonas" });
            await jonas.GetByRole(AriaRole.Button).ClickAsync();
            await Expect(jonas).ToHaveCountAsync(0);
            await Expect(recipients.GetByRole(AriaRole.Listitem).Filter(new() { HasText = "Priya" }).GetByRole(AriaRole.Button)).ToBeFocusedAsync();
        }
        else if (mode.Path == "server" && doc.Slug == "alert")
        {
            var demo = Preview(page, "dismiss-with-a-callback");
            await demo.Locator(".fl-alert button.fl-alert__close").ClickAsync();
            await Expect(demo.Locator(".fl-alert")).ToHaveCountAsync(0);
            var restore = Button(demo, "Show notice again");
            await Expect(restore).ToBeFocusedAsync();
            await restore.ClickAsync();
            await Expect(demo.Locator(".fl-alert")).ToBeVisibleAsync();

            var updates = Preview(page, "live-announcements");
            var (polite, urgent) = await CheckIdleAnnouncementsAsync(updates);
            await using var initialPolite = await polite.ElementHandleAsync();
            await using var initialUrgent = await urgent.ElementHandleAsync();
            foreach (var (name, region, initial, title, result) in new[]
                { ("Simulate a save", polite, initialPolite, "Last successful save", "Simulated save 1 succeeded."),
                  ("Simulate a failure", urgent, initialUrgent, "Last save error", "Simulated failure 1:") })
            {
                await Expect(region).ToHaveTextAsync("");
                await Button(updates, name).ClickAsync();
                await Expect(region).ToContainTextAsync(result);
                Require(await region.EvaluateAsync<bool>("(el, original) => el === original", initial), $"{title}: the live-region node was replaced.");
                await Expect(region).ToHaveAccessibleNameAsync(title);
                var heading = region.GetByText(title, new() { Exact = true });
                await heading.ScrollIntoViewIfNeededAsync();
                await Expect(heading).ToBeInViewportAsync(new() { Ratio = 0.5f });
                await Expect(region.Locator("[role=status], [role=alert]")).ToHaveCountAsync(0);
            }
        }
        else return;
        Require(page.Url == before, $"Local {doc.Title} callback unexpectedly navigated to {page.Url}.");
        Console.WriteLine($"  {mode.Renderer}: local {doc.Title} actions passed without navigation");
    }

    private static async Task<(ILocator Polite, ILocator Urgent)> CheckIdleAnnouncementsAsync(ILocator preview)
    {
        var polite = preview.GetByRole(AriaRole.Status).And(preview.Locator("#alert-save-status"));
        var urgent = preview.GetByRole(AriaRole.Alert).And(preview.Locator("#alert-save-error"));
        await Expect(polite).ToHaveTextAsync("");
        await Expect(urgent).ToHaveTextAsync("");
        return (polite, urgent);
    }
}
