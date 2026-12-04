# The website

Status: 18-page review draft, updated 4 December 2026. The site is an ASP.NET Core Blazor Web App in this repository. It is not the standalone Gallery publish described by [D18 in the library's implementation plan](https://github.com/fluentcms/FluentCMS.Components/blob/v0.1.0-preview.4/docs/planning/implementation-plan.md). The docs project does not change library decisions or its release schedule.

The choices already made:

- The tests and the Gallery stay in the library repository. The Gallery remains the browser-test target and the source of the generated reference. Its routes do not move for the sake of the site.
- The public site is [fluentcms/FluentCMS.Components.Docs](https://github.com/fluentcms/FluentCMS.Components.Docs). This file lives there.
- That site references the NuGet package `FluentCMS.Components`. It has no project reference to the library repository, and it does not float to an unpublished `main`.
- The first review covered Home → Find → Dialog and seven more pages from the same package. The second adds eight requested component references. Contributor pages, screens and the full catalog are not in the draft.
- Agents get `llms.txt` and a standalone Markdown edition of each review page. A library-generated catalog is not part of this release. No chat and no MCP server.
- The site's own addresses are new. They are not aliases of the Gallery routes, and the tests are not rewritten to match them.

## Review draft: 18 pages

| Group | Included pages |
| --- | --- |
| Start here | Home, Find |
| Get started | Set up a host, Theming, Render modes, Forms |
| Components | Dialog, Button, App shell, Command palette, Icon, Split button, Menu, Avatar, Badge, Tag, Card, Alert |

The host uses `FlAppShell`, `FlNavigation` and published controls as its own interface, with their default styling. Local CSS is for the documentation layout and for containing wide examples and tables, not for reskinning the library. The site index lists only pages that can be opened. It takes article titles and descriptions from the restored package. It does not claim to be the library's catalog. Gallery routes and tests stay in the library repository.

## Two repositories

| | The library repository | This repository |
| --- | --- | --- |
| Holds | The library, the Gallery, the tests, the guides, the decision records | The public site only |
| Builds against | The library project | The exact nuget.org release `FluentCMS.Components` `0.1.0-preview.4` |
| Proves | Markup, behaviour, accessibility, and that the packed reference matches the Gallery | That the site renders the docs of the package it references |
| A reader uses it | No. It runs from a checkout, as it does now | Yes |

The site can change its own pages and examples without a library change. Adopting a different package is a deliberate change of the exact pin. A reader sees the version they can install.

The site does not copy the library Markdown into its git history. The [published archive](https://api.nuget.org/v3-flatcontainer/fluentcms.components/0.1.0-preview.4/fluentcms.components.0.1.0-preview.4.nupkg) carries 38 files under `docs/components/` (including the index), ten guides, a `net10.0` assembly and static assets. The selected files are embedded from the restored package into the client assembly at build time. They work during SSR and after WebAssembly navigation; neither needs runtime access to a NuGet folder or GitHub.

There is no `docs/catalog.json`, `docs/decisions/`, `docs/releases.md` or standalone `.razor` example in this archive. None is a prerequisite. For non-hosted material, link to the tag or the repository commit in the package metadata (`f47b4688aab762872a0364ffbd4eb190719fedef` for this edition). Possible upstream improvements can be proposed as issues for the library team to consider independently.

## What the site is

The site is the documentation of FluentCMS Components. A person reads it in a browser. An agent reads the Markdown of the same documents. The package keeps shipping that Markdown under `docs/`, so an agent with the package does not need the site.

The public name is FluentCMS Components. The header shows the package version the site was built against, and the word Preview until `1.0.0`. The site does not ask nuget.org for the version.

The voice stays the voice of the guides: short sentences, what a thing is for, and what it refuses. The home page is not a marketing page.

The Gallery is not the site. Its header may still say Gallery. Cleaning that chrome is not part of this plan.

## What it is not

These are out of this version. A later plan can add one; this one does not leave a place for it.

- A chat on the site, an MCP server, or an agent skill file.
- A prop playground. Examples are chosen. A host does not restyle a component by turning knobs.
- A second visual source. `design/system/` stays the drawing source in the library repository. The site links to it on GitHub from Contribute. It does not publish those HTML pages.
- A block marketplace, a CLI, or a copy-paste registry. The library is a package.
- A versioned documentation site. Until `1.0.0` there is one site, for the preview, and the header says which preview.
- The WebAssembly-only publish of the Gallery as the public site. That publish stays for the standalone browser check in [CONTRIBUTING.md](https://github.com/fluentcms/FluentCMS.Components/blob/v0.1.0-preview.4/CONTRIBUTING.md).
- A move of the Gallery, or a rewrite of its routes, so that the site can have pretty addresses.

## What the site takes from the package

The prose and the API contract come from the package. The site does not retype a parameter table. The table below describes the wider roadmap; only the sixteen package articles in the review table are local pages now.

| Packed file | Site page |
| --- | --- |
| `docs/components/<file>.md` | The component page. The file name is the last segment of the route. |
| `docs/guides/setting-up-a-host.md`, `theming.md`, `render-modes.md`, `forms.md` | Get started |
| `docs/guides/css-patterns.md`, `static-edit-form.md`, `settings-reference.md`, `reference-screens.md` | Patterns and screens, as articles |
| `docs/guides/implementing-a-blazor-component.md`, `visual-baselines.md` | Contribute |
| `docs/decisions/` | Contribute, once packed |
| `docs/catalog.json`, if a future package offers it | A wider generated index, not the review draft's Find |

A link to an included document becomes a link in the current mode in HTML, or to the corresponding Markdown document in the standalone edition. Keep its fragment. Unhosted documents, decisions and Gallery sources link to the library release, not to `main` or a missing local page. The site does not serve the Gallery.

### Live examples

Each component example pairs a working preview with the exact Razor that produced it. Button and the eight references added in the second review share the approved preview-first layout. Short examples show all of their Razor in the card; longer ones show an excerpt above a native disclosure. The whole file is available without JavaScript, and Copy uses the complete source. Dialog, App shell and Command palette keep their side-by-side presentation where it fits, stacking on narrow screens.

Each example in this edition is a docs-owned `.razor` file compiled against the published package. The same file supplies its HTML listing and complete standalone Markdown fence; the examples do not borrow styling or markup from another library. The packed reference remains linked.

On the preview-first pages, each parameter row links to a working example in the current mode, or to the matching heading in standalone Markdown. A single example can explain related parameters together. Menu keeps separate tables for its menu, item and group, so repeated names aren't mixed up. The types, defaults and descriptions remain the package's text; document tables are not confined to the prose reading width.

The App shell example runs in a titled frame with its own document so its landmarks do not nest inside the documentation shell. A palette example does not claim the site's Ctrl+K shortcut. These examples do not add pages to Find or move Gallery specimens.

The invoker, modal focus, Escape and the Done button work without a Blazor callback. A bound `Open` change and the `OnClose` counter require an interactive renderer. A dismissal is not a confirmation or a save. Put the copied component in a clean Blazor host to verify the instructions, not just in this site's layout.

Reference screens are outside the draft. The [reference-screens guide](https://github.com/fluentcms/FluentCMS.Components/blob/v0.1.0-preview.4/docs/guides/reference-screens.md) describes the screens that run in the Gallery; the site does not pretend a missing port is online.

Tokens, texts and the icon set need live pages, because a table of names is not enough. Those pages are written in the site against the package: the tokens are the custom properties of the shipped stylesheet, the texts are the keys the library asks for, and each icon name copies as `FlIcons.Search`. They are not generated from a Gallery page.

## Addresses

The site host uses the same rule as the Gallery, because a mode has to be a base of the application. The first segment is the render mode: `/static/components/button`, `/server/components/button` and `/wasm/components/button` are one page. The site sets the mode in one place. A page never names one. A link inside the site is relative to that base. A link to another mode leaves the base and loads a new document.

An address with no mode redirects to the static one and keeps the query string. The canonical address is the static one.

Theme, density and direction are in the query string: `theme`, `density` and `dir`, with `auto`, `light` or `dark`, `comfortable` or `compact`, and `ltr` or `rtl`. The switches are links. Every link the site writes keeps them.

These addresses are not pages of a mode. The mode middleware does not see them, and it does not redirect them:

| Address | What it is |
| --- | --- |
| `/llms.txt` | The index for agents |
| `/llms/` | One standalone Markdown edition for every page in the draft |

`/llms-full.txt`, `/catalog.json` and a public sitemap are later possibilities, not draft endpoints.

`<base href>` is the mode. A link to one of these files is root-absolute, or the browser would ask for it under `/static/`.

The Gallery in the library repository keeps its own addresses, `/static/button` and the rest. Nothing redirects between the two hosts.

## Sections after the draft

The navigation is grouped. Doc pages use the library's app shell, so the site is itself an example. A reference screen, if the site hosts it, brings its own shell. Its switches sit in an About section at the end of the screen.

| Section | For | Address |
| --- | --- | --- |
| Home | What the library is, how to install it, and where to go next | `/` |
| Get started | The four tasks that take a new host to a working page | `/guides/setting-up-a-host` and the three guides beside it |
| Components | One page for each component, grouped | `/components` |
| Patterns | The CSS patterns, which are not components | `/patterns` |
| Foundations | Tokens, texts, icons and the accessibility rules | `/foundations/tokens` |
| Screens | The sample screens, which are not a CMS | `/screens` |
| Contribute | How a component is added, the decisions, and a release | `/contribute` |

Find is a page, not a section: `/find`.

### Home

The home page says what the [release README](https://github.com/fluentcms/FluentCMS.Components/blob/v0.1.0-preview.4/README.md) says, and no more. Show only links with a working destination.

- The one-sentence description, the package version, and that this is a preview: before `1.0.0` a minor version may change the API.
- The exact install command, `dotnet add package FluentCMS.Components --version 0.1.0-preview.4` for this edition, derived from the same package as the reference.
- The four guides: set up a host, theme, render modes, forms.
- The three levels, in the words the component pages already use.
- The components, in the groups below, each with its one-line purpose from the catalog.
- A link to the screens.
- What the library does not contain: charts, a scheduler, a rich text editor, a page layout system, a utility-class framework, a form validation framework, and CMS field editors. The list is the one in the [implementation plan](https://github.com/fluentcms/FluentCMS.Components/blob/v0.1.0-preview.4/docs/planning/implementation-plan.md).
- Where an agent reads: the package `docs/` folder, and `/llms.txt` on the site.

### Components

The index lists every component under one group, with its level and its one-line purpose. The purpose is the lede of its packed reference.

| Group | Pages |
| --- | --- |
| Actions | Button, Split button, Menu |
| Navigation | App shell, Navigation, Breadcrumb, Tabs, Pagination, Command palette |
| Overlays | Dialog, Drawer, Popover, Tooltip |
| Feedback | Alert, Badge, Empty state, Progress, Toast, Problem summary |
| Data | Avatar, Card, Disclosure, Icon, Tag, Table, Tree, Sortable list |
| Forms | Field, Text input, Text area, Number input, Select, Combobox, Checkbox radio and switch, Segmented, Date and time, File drop zone |
| Theme | Theme provider |

Icon is also linked from Foundations. It has one page.

The wider reference could present the following sections where the installed release provides them. Do not invent missing library guidance or require the generator to change:

1. Title, lede and level.
2. **When to use.** Two or three sentences.
3. **When not to use.** The neighbour to use instead, named. A button is not a link. A tooltip is not a label. A toast is not an error that must be fixed.
4. Examples. On the site, each preview is paired with the same source as its Markdown fence.
5. **Static fallback**, on an Interactive page. A Static or Native page omits it.
6. Parameters.
7. Keyboard and ARIA. Where the page has keys, they are a table: key, then what it does.
8. Spec: element, unavailable state, classes, tokens, and the `data-fl-*` attributes the script reads.
9. Throws. Still generated from the source in the library repository, not typed into the site.
10. Related.
11. The decision record, when one exists.
12. A link to the source file in the library repository.

The generator in `tests/FluentCMS.Components.Tests/Reference` and its checks belong to the library team. The site consumes the files a version actually ships.

The public route uses the reference file name. The Gallery route `choices` is the site route `/components/checkbox-radio-switch`, because the packed file is `checkbox-radio-switch.md`. The Gallery route stays `choices`.

### Patterns

The article would be the packed [css-patterns guide](https://github.com/fluentcms/FluentCMS.Components/blob/v0.1.0-preview.4/docs/guides/css-patterns.md). A later `/patterns` page could show stack, cluster, page header, toolbar, tile grid and standalone page. The guide remains the contract. The Gallery patterns page stays the specimen.

### Foundations

| Page | What it is |
| --- | --- |
| Tokens | The custom properties of the shipped stylesheet, in the theme, density and direction the switches select. |
| Texts | Every key the library asks a host to supply, with its English text. |
| Icons | How an icon is used, then the set, each name copyable as `FlIcons.Search`. |
| Accessibility | A short page, new, written in the site. It states the rules the library already keeps: WCAG 2.2 AA, keyboard use, right to left, reduced motion, forced colours, and contrast of the tokens. It links to the keyboard section of each component. It does not claim a screen reader pass or a Safari pass that has not been run. |

### Screens

An index says these are samples of an admin, built from the components, with sample data. They are not FluentCMS, and they are not a template to copy as an application.

| Screen | Route | Shell |
| --- | --- | --- |
| Dashboard | `screens/dashboard` | Its own |
| Content list | `screens/content-list` | Its own |
| Entry editor | `screens/content-list/entry` | Its own |
| Settings | `screens/settings` | Its own |
| Search results | `screens/search` | Its own. This is the sample search, not Find. |
| Standalone | `screens/standalone` | Its own |

The article is the packed reference-screens guide. A screen page links to it. The screen is not itself the article. The Gallery routes `dashboard`, `content-list`, `content-list/entry` and `settings` stay the test targets in the library repository.

### Contribute

| Page | Source in the package |
| --- | --- |
| Implementing a component | `docs/guides/implementing-a-blazor-component.md` |
| Decision records | `docs/decisions/`, once packed |
| Visual baselines | `docs/guides/visual-baselines.md` |
| Releasing | A link to the Releasing section of CONTRIBUTING.md on GitHub, and `docs/releases.md` when that file is packed |

There is no changelog in the library repository today. This plan does not invent one. Until `docs/releases.md` exists, the releases page says that a version is a maintainer's tag, that a preview is published to nuget.org, and that a version with no preview part also gets a GitHub release. The notes are written at release time, in that file. The procedure is not copied onto the site.

The implementation plan stays a plan in the library repository. It is linked from Contribute. It is not packed, and it is not rewritten into a site section.

The Script page stays a Gallery specimen. The site links to decision record 0003 for the script policy. It does not rehost that specimen.

## Chrome

On a doc page the shell has:

- a skip link to the main region;
- the name, linking home;
- the package version, and the word Preview until `1.0.0`;
- links to the package on nuget.org and to the library repository;
- Find;
- the four switches: render mode, theme, density, direction;
- the grouped navigation;
- the shell's own main region; `data-render-mode` and `data-interactive` on its outer element report the actual renderer, not just the requested URL;
- the list of sections on this page;
- previous and next, within the group, in the order of the navigation;
- a footer: the MIT license, the supported browsers, and `llms.txt`.

On each example, a control copies the source. The source is already on the page. On each document, a link **View as Markdown** goes to the file under `/llms/`. It works with no script. A copy control beside it is an addition, not the contract.

A heading in the list of sections is a permalink.

Find is a form, method GET, action `find`, field `q`. With no script it lists the matching pages and keeps the theme, the density and the direction on each link. An empty query lists the sections. In an interactive mode the same index feeds `FlCommandPalette`, and the form is the static fallback. Find is not the sample search of the screens.

A page links to the file it is made from. A component page links to the component source in the library repository. A guide links to the Markdown file in the library repository. The site does not pretend the prose was written in the site repository.

Every page holds in the three modes, in dark, in compact density, in right to left, and at 320 pixels wide. A page has no `@rendermode`, no inline style and no inline script.

## Agents

The contract is files, not a conversation. Preserve the package reference and guide prose except for explicit site adaptations: working links, a version-pinned install command and the labelled site-owned runnable examples in place of illustrative component snippets. A downloaded Markdown document must not depend on a Blazor base URL or the Gallery checkout.

`/llms.txt` follows the [llms.txt](https://llmstxt.org/) shape: a title, a short summary with the documented version, then annotated links to the available Markdown files. In a wider edition, the summary can also point readers to these rules:

- The library is a package. Do not copy a component out and restyle it.
- Do not work around a missing behaviour with the library's classes, tokens or structure. Report the gap as an issue.
- A component has a level. An Interactive component has a static fallback. Use that fallback; do not assume a circuit.
- The three render modes are the host's choice. The library never sets one.
- Before `1.0.0` a minor version may change the API.
- The site documents the package version in the header. The same files are in that package, under `docs/`.
- The site is not the Gallery. A Gallery route is not a page of the site.

Only documents with a working Markdown address are listed. Patterns, screens, foundations, decisions and contributor pages can be added after review; Gallery specimens are not listed.

An agent reads the index and fetches the page it needs. A later `/llms-full.txt` could join the documents in reading order.

Each HTML document points at its Markdown with `rel="alternate"` and `type="text/markdown"`. The href is root-absolute. The same relation may be a `Link` response header.

A future catalog, **if** one is published by the library team, might supply the following fields. This is not a requirement on the library or a description of a shipped file:

| Field | What it is |
| --- | --- |
| `id` | The site route, such as `components/button` |
| `kind` | `component`, `guide`, `foundation`, `screen`, `decision` or `contribute` |
| `title` | The title |
| `group` | The navigation group, or none |
| `lede` | The first sentence |
| `level` | Static, Native or Interactive, for a component |
| `components` | The public type names, for a component page |
| `headings` | The section titles |
| `related` | Other ids |
| `markdown` | The path inside the package, such as `docs/components/button.md` |
| `gallery` | The Gallery route a test opens, when there is one |

If the site later serves a catalog or sitemap, use the canonical static address there. Find results on the running site must stay in the current render mode instead.

The library team owns the package README. This draft needs no change to it.

## The library repository

No changes. The Gallery, its routes, specimens, generator, browser and visual tests stay in the library repository. Docs-site tests exercise the separate consumer application. A possible issue about a generated catalog, packed decisions or complete examples is a suggestion, not a dependency or a promise.

## Order

1. Build the initial ten-page journey here, using only the verified package pin. Extend it with the eight component pages listed in the second review, not the entire library catalog.
2. Verify Home → Find → Dialog on a real ASP.NET Core host. Static: JavaScript disabled, submit a GET, keep appearance settings, operate the native modal. Server and WebAssembly: navigate after activation, select the live palette result in the current mode and observe a .NET close callback. A prerendered heading or native dialog opening alone is not proof of interactivity.
3. Check every draft HTML page and its standalone Markdown, link targets and exact sample text. Paste that served source into a fresh `.NET 10` Blazor host with only the package and the documented setup; run it in all three modes.
4. Review the draft before extending the catalog or porting any screens. Deployment needs an ASP.NET Core host capable of SSR, Server circuits and serving WASM assets; GitHub Pages cannot supply all three.

The site is deployed when a maintainer has a host for it. Until then it runs from a checkout of this repository. The library repository does not turn on GitHub Pages for the Gallery.
