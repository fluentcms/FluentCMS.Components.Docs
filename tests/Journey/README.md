# Browser acceptance checks

Run against an **already running** ASP.NET Core host, from the repository root:

```powershell
dotnet run --project tests/Journey                         # http://localhost:5180
dotnet run --project tests/Journey -- http://localhost:5181
dotnet run --project tests/Journey -- --examples http://localhost:5180
dotnet run --project tests/Journey -- --button http://localhost:5180
dotnet run --project tests/Journey -- --sample http://localhost:5190
```

The normal run opens Home in each mode and reaches Dialog through Find. Static uses native GET with scripting disabled. Server and WebAssembly wait for the renderer to activate, then use Ctrl+K and a live palette result. The WASM journey must keep the original browser document. In all three modes, Done and Escape close the real modal and restore focus; the counter must stay at zero in Static and advance after each close in the other modes. Static also checks the 18 HTML/Markdown pairs, rewritten links, and the navigation drawer at 320px.

`--examples <origin>` checks discovery on Home and Find and all 12 component pages in no-JS Static. Dialog, App shell and Command palette keep the side-by-side desktop layout; the other nine stack their preview above the complete Razor source at both desktop and 320px widths. The checks open native disclosures, compare each fence, follow parameter links, and submit real Split button, Menu, Tag and Alert forms with appearance settings preserved. Menu's three parameter tables must keep their own headers and sample targets.

After Server and WebAssembly activate, the driver clicks through Icon, Split button, Menu, Avatar, Badge, Tag, Card and Alert without replacing the document. Representative callbacks exercise checked menu items and choices, split-button work and dismissal/removal with focus restoration. On WASM, a copy from each new page must exactly match its standalone Markdown fence; the clipboard is stubbed before the application starts.

`--button <origin>` runs just the Button coverage included in the normal run. Static checks all twelve examples, the legacy and current anchors, the native attachments popover, busy/disabled controls, a real link and a native GET submission. The Parameters descriptions must be readable at 1440px, 1024px and 320px RTL without horizontal scrolling. The table keeps its four accessible columns and focusable region. Each of its 17 names links to a runnable example in the current mode and appearance.

Copy is absent without JavaScript; a separate JS-enabled Static page and same-document WebAssembly navigation test copying the full, collapsed Form source. Clipboard writes are stubbed on those pages, never sent to the OS. A denied write must reveal and select the source. All modes check native reset. Server and WebAssembly must activate before the click counter, review/save workflow and named Bold/Italic toggles change.

`--sample <origin>` checks only the example at `/{static,server,wasm}/sample` on an independent host. It does not need any docs routes, search, or chrome. None of the commands start, build, or publish a site. A failed check exits nonzero and prints the URL.

## Browser

Requires .NET 10 and a recent Chromium with native `commandfor` support. The test-only Microsoft.Playwright NuGet package includes its driver; no Node project or library/Gallery checkout is used. It defaults to Playwright's cached Chromium headless shell. If needed, install the matching shell once:

```powershell
dotnet build tests/Journey
pwsh tests/Journey/bin/Debug/net10.0/playwright.ps1 install chromium --only-shell
```

Instead of installing a shell, set `JOURNEY_BROWSER_CHANNEL` to `chrome` or `msedge` to use that installed browser. For an explicit browser or headless-shell binary, set `JOURNEY_BROWSER_EXECUTABLE` to its full path instead.

Optional: set `JOURNEY_SCREENSHOT` to a `.png` path outside the checkout to capture the WebAssembly **Review changes** modal. No screenshot is written by default.
