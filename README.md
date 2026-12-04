# FluentCMS Components documentation

An 18-page Blazor reference app for the published **FluentCMS.Components 0.1.0-preview.4** package. The app uses the package for its own shell, navigation, search controls and live examples. The library checkout and its Gallery are not needed.

## Review the draft

With the .NET 10 SDK installed, run from this directory:

```sh
dotnet run --project src/Docs
```

Open **[Home](http://localhost:5180/)**, go to **Find**, search for **Dialog**, and open the example. Follow **View as Markdown** for the standalone edition and the complete copyable component.

Button and the eight new component pages use the same source viewer: a full-width preview above its Razor. Short examples are visible in full. **Expand code** reveals the rest of a longer example even without JavaScript; **Copy** copies the whole file. Each parameter in these references links to an example. Dialog, App shell and Command palette retain their side-by-side layouts. The [App shell example](http://localhost:5180/static/components/app-shell) has its own frame so its landmarks are independent of the handbook. The controls use the published styles.

Choose a name in the [Button parameter table](http://localhost:5180/static/components/button#parameters) to jump to an example; the standalone Markdown links to the same examples. Try [content and HTML attributes](http://localhost:5180/static/components/button#content-and-attributes) to open an attachment list without JavaScript, or [save a reviewed draft](http://localhost:5180/server/components/button#saving-a-draft) to see the difference between disabled and busy. The directional icon preview shows LTR and RTL together. Hover, focus and active states come from real interactions rather than Gallery-only styles.

| Group | Pages |
| --- | --- |
| Start here | Home, Find |
| Get started | Set up a host, Theming, Render modes, Forms |
| Components | Dialog, Button, App shell, Command palette, [Icon](http://localhost:5180/static/components/icon), [Split button](http://localhost:5180/static/components/split-button), [Menu](http://localhost:5180/static/components/menu), [Avatar](http://localhost:5180/static/components/avatar), [Badge](http://localhost:5180/static/components/badge), [Tag](http://localhost:5180/static/components/tag), [Card](http://localhost:5180/static/components/card), [Alert](http://localhost:5180/static/components/alert) |

The first path segment selects the renderer: [Static](http://localhost:5180/static/), [Interactive Server](http://localhost:5180/server/) or [Interactive WebAssembly](http://localhost:5180/wasm/). Static Find submits a GET even with JavaScript disabled. In the interactive modes, open the command palette with Ctrl+K (Cmd+K on macOS). The [Markdown index](http://localhost:5180/llms.txt) is outside the mode routes.

## Where the content comes from

The client project pins the exact NuGet version. Selected guides, references and package metadata are embedded **from the restored package**, so the already-running WebAssembly client has them too. Markdig renders the articles. In-scope links stay in the current mode in HTML or lead to another `.md` in the Markdown edition. Other library links point to the release commit.

This preview does not ship a generated catalog, decision records or complete `.razor` examples. Find indexes only the pages above. The [runnable examples](src/Docs.Client/Examples/) belong to this site. Each `.razor` file is compiled for the preview and embedded for the HTML and Markdown source listings. The rest of the component reference comes from the package, with a pinned link to the original examples. No upstream change is required.

## Verify the journey

Build the solution first and start the host from that build:

```sh
dotnet build FluentCMS.Components.Docs.slnx
dotnet run --no-build --project src/Docs
```

In a second terminal:

```sh
dotnet run --no-build --project tests/ContentChecks
dotnet run --no-build --project tests/Journey -- http://localhost:5180
```

After changing source, restart the host from the new solution build so its WebAssembly asset map matches the client files.

For the component pages, run `dotnet run --no-build --project tests/Journey -- --examples http://localhost:5180`. It checks the rendered previews against the Markdown fences, responsive layouts and sample interactions.

The browser checks use Playwright Chromium. If its browser is not installed, see the [one-time browser setup or installed Chrome/Edge option](tests/Journey/README.md#browser).

The HTTP and fresh-host checks run with PowerShell:

```powershell
./tests/Test-Host.ps1
./tests/Test-FreshHost.ps1
```

The last check downloads the **served** install command and the Razor fences for every component in the local package-content allowlist. It matches each fence to a reviewed example, pastes the served code into a new empty .NET 10 Blazor Web App and builds all the examples. It checks Button, Split button and Menu forms against routes in the new host and exercises Dialog in all three modes. The temporary application has no project reference to either checkout. Nothing is published or deployed.

The broader roadmap is in [the website plan](docs/planning/website.md). The Gallery, its routes and its tests remain in the library repository.
