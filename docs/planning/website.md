# The website

Status: plan, 3 December 2026, changed 19 December 2026. It says what the public site is, and what stays in the library repository. It is not a decision record. [D18](https://github.com/fluentcms/FluentCMS.Components/blob/main/docs/decisions/README.md) still says the site is the WebAssembly build of the library repository on GitHub Pages. This plan replaces that: the public site is this repository, and it runs all three render modes. D18 is replaced when this plan is accepted.

The choices already made:

- The tests and the Gallery stay in the library repository. The Gallery remains the browser-test target and the source of the generated reference. Its routes do not move for the sake of the site.
- The public site is [fluentcms/FluentCMS.Components.Docs](https://github.com/fluentcms/FluentCMS.Components.Docs). This file lives there.
- That site references the NuGet package `FluentCMS.Components`. It has no project reference to the library repository, and it does not float to an unpublished `main`.
- The first site includes the adopter pages and the contributor pages: the guides, the decision records, the implementation guide and the releases.
- Agents get a Markdown contract: `llms.txt`, a Markdown file for each document, a control that copies that file, and a generated catalog. No chat and no MCP server in this version.
- The site's own addresses are new. They are not aliases of the Gallery routes, and the tests are not rewritten to match them.

## Changes of 19 December 2026

The first build of the site changed six things in this plan. Where a section below says otherwise, this section holds.

- **The home page is a showcase.** It keeps what the README says, and adds a hero with live components, the three levels, the reasons to use the library, the theme, density and direction switches, and a section for coding agents. It is still not a second source of prose about a component.
- **The site is files on a static host.** It is published to a Cloudflare Worker with static assets, as the Gallery is. `dotnet run --project src/Site -- export <folder>` asks the running application for every page and keeps the answers. `/static/…` pages are plain HTML and are the canonical ones. `/wasm/…` pages are the same pages, prerendered, which WebAssembly then makes interactive. `/server/…` needs a server, so it exists only where the site runs from a checkout; the mode menu offers it on a loopback address alone.
- **The switches are kept in the browser, not in the query string.** A static host does not read a query, so the theme, the density and the direction are stored by the script of the site and applied before the page is drawn.
- **Agents get more than the Markdown contract.** Each page has Copy page, View as Markdown, Open in Claude and Open in ChatGPT. The site serves a skill at `/skill/SKILL.md` and has a page, Use with AI, for each tool. There is still no chat and no MCP server.
- **The site was built before step 1 of the order.** It references `FluentCMS.Components` 1.2.1, which has no catalog, no **When to use** sections and no packed decisions. Until a package carries them, the site keeps the group of each page in `DocStore`, makes `/catalog.json` itself, and links the decisions on GitHub.
- **The address is `components.fluentcms.com`**, which the Gallery has today. The Gallery moves or goes back to a checkout before the site is deployed there.

Live examples are written by `tools/GenerateExamples.cs` from the fenced Razor examples of the packed reference, one component for each, so the source a reader copies is the source that runs. An example that cannot stand alone is listed in `src/Site.Client/Examples/excluded.txt` and is shown as source only. In 1.2.1 that is 4 of 119: a whole app shell, a style sheet, and two toast regions that show nothing by themselves. In 1.2.0 it was 74, and the fix was in the library repository: an example that carries the few lines of `@code` it needs is live here with no change to the site. The layout of the site has the one toast region that draws what the examples raise. An example is a part of an application, so its links and forms go to addresses the site does not have: `site.js` keeps a link or a form of an example that would open another page of the site on its page, and a note says where it goes in an application. A link or a form that .NET handles on an interactive page works as it does in an application. The pages of the export say that they are files, and there a form that posts stays too, because nothing answers it.

## Two repositories

| | The library repository | This repository |
| --- | --- | --- |
| Holds | The library, the Gallery, the tests, the guides, the decision records | The public site only |
| Builds against | The library project | One exact prerelease of `FluentCMS.Components` |
| Proves | Markup, behaviour, accessibility, and that the packed reference matches the Gallery | That the site renders the docs of the package it references |
| A reader uses it | No. It runs from a checkout, as it does now | Yes |

A component change is still one pull request in the library repository: the component, its Gallery page, the regenerated reference, and the tests. The site changes only when a package version is published and the site is rebuilt against it. The site can lag `main`. That is the point: a reader sees the version they can install.

The site does not copy the Markdown into its own git history. The package already carries `docs/components/` and `docs/guides/`. Those files are packed as package files, not as `contentFiles`, so a restore does not copy them into the site project. The site build reads them from the restored package folder, `fluentcms.components/<version>/docs/`. A missing folder fails the site build.

The decision records are not packed today. When the site work starts, the library repository also packs `docs/decisions/` and, once it exists, `docs/releases.md`, the same way it packs the guides. The site then renders those files from the package. It does not keep a second copy, and it does not read them from GitHub at runtime.

`docs/catalog.json` is generated with the component reference and packed beside it. The site publishes that file. It may add its own pages, such as Home and Find, to the index it serves. It does not hand-write the component entries.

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
- The WebAssembly-only publish of the Gallery as the public site. That publish stays for the standalone browser check in [CONTRIBUTING.md](https://github.com/fluentcms/FluentCMS.Components/blob/main/CONTRIBUTING.md).
- A move of the Gallery, or a rewrite of its routes, so that the site can have pretty addresses.

## What the site takes from the package

The prose and the API contract come from the package. The site does not retype a parameter table.

| Packed file | Site page |
| --- | --- |
| `docs/components/<file>.md` | The component page. The file name is the last segment of the route. |
| `docs/guides/setting-up-a-host.md`, `theming.md`, `render-modes.md`, `forms.md` | Get started |
| `docs/guides/css-patterns.md`, `static-edit-form.md`, `settings-reference.md`, `reference-screens.md` | Patterns and screens, as articles |
| `docs/guides/implementing-a-blazor-component.md`, `visual-baselines.md` | Contribute |
| `docs/decisions/` | Contribute, once packed |
| `docs/catalog.json` | Find, the component index, and `/catalog.json` |

A link in a packed guide to another file under `docs/` becomes a link to the site page. A link to a Gallery source file, or to a Gallery route such as `/static/button`, stays a link to the library repository. The site does not serve the Gallery.

### Live examples

A component page on the site has a live example beside the source. The source a reader copies is the fenced example in the packed reference, not a second snippet written for the site. The live control is Razor in the site repository, compiled against the package. The site build fails if the source it shows is not one of those fenced examples.

The live example illustrates the packed contract. It is not a specimen. The Gallery specimens stay here, and a test still opens them. The site does not have to show every state the Gallery shows. It shows the examples the reference keeps.

The four reference screens are the same kind of sample. The site may host them, written against the package, and they are not the browser tests. Until they are ported, the Screens section renders [the reference-screens guide](https://github.com/fluentcms/FluentCMS.Components/blob/main/docs/guides/reference-screens.md) and says the working screens run in the Gallery of the library repository. It does not pretend a missing port is online.

Tokens, texts and the icon set need live pages, because a table of names is not enough. Those pages are written in the site against the package: the tokens are the custom properties of the shipped stylesheet, the texts are the keys the library asks for, and each icon name copies as `FlIcons.Search`. They are not generated from a Gallery page.

## Addresses

The site host uses the same rule as the Gallery, because a mode has to be a base of the application. The first segment is the render mode: `/static/components/button`, `/server/components/button` and `/wasm/components/button` are one page. The site sets the mode in one place. A page never names one. A link inside the site is relative to that base. A link to another mode leaves the base and loads a new document.

An address with no mode redirects to the static one and keeps the query string. The canonical address is the static one.

Theme, density and direction are in the query string: `theme`, `density` and `dir`, with `auto`, `light` or `dark`, `comfortable` or `compact`, and `ltr` or `rtl`. The switches are links. Every link the site writes keeps them.

These addresses are not pages of a mode. The mode middleware does not see them, and it does not redirect them:

| Address | What it is |
| --- | --- |
| `/llms.txt` | The index for agents |
| `/llms-full.txt` | The same documents in one file |
| `/llms/` | One Markdown file for each document, copied from the package at build |
| `/catalog.json` | The packed catalog, plus the site's own pages |
| `/sitemap.xml` | The public HTML addresses, in the static mode |

`<base href>` is the mode. A link to one of these files is root-absolute, or the browser would ask for it under `/static/`.

The Gallery in the library repository keeps its own addresses, `/static/button` and the rest. Nothing redirects between the two hosts.

## Sections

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

The home page says what the [README](https://github.com/fluentcms/FluentCMS.Components/blob/main/README.md) says, and no more.

- The one-sentence description, the package version, and that this is a preview: before `1.0.0` a minor version may change the API.
- The install command, `dotnet add package FluentCMS.Components --prerelease`, with the version the site was built against.
- The four guides: set up a host, theme, render modes, forms.
- The three levels, in the words the component pages already use.
- The components, in the groups below, each with its one-line purpose from the catalog.
- A link to the screens.
- What the library does not contain: charts, a scheduler, a rich text editor, a page layout system, a utility-class framework, a form validation framework, and CMS field editors. The list is the one in the [implementation plan](https://github.com/fluentcms/FluentCMS.Components/blob/main/docs/planning/implementation-plan.md).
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

A component page is the packed reference, in the order the generator already writes, with two sections added in the library repository before the site exists:

1. Title, lede and level.
2. **When to use.** Two or three sentences.
3. **When not to use.** The neighbour to use instead, named. A button is not a link. A tooltip is not a label. A toast is not an error that must be fixed.
4. Examples. On the site, each example is live, and the source beside it is the fenced example.
5. **Static fallback**, on an Interactive page. A Static or Native page omits it.
6. Parameters.
7. Keyboard and ARIA. Where the page has keys, they are a table: key, then what it does.
8. Spec: element, unavailable state, classes, tokens, and the `data-fl-*` attributes the script reads.
9. Throws. Still generated from the source in the library repository, not typed into the site.
10. Related.
11. The decision record, when one exists.
12. A link to the source file in the library repository.

The generator in `tests/FluentCMS.Components.Tests/Reference` learns **When to use**, **When not to use**, and the related list. A component page that omits the first two fails the reference check. The packed files stay the output of that check. The site does not edit them.

The public route uses the reference file name. The Gallery route `choices` is the site route `/components/checkbox-radio-switch`, because the packed file is `checkbox-radio-switch.md`. The Gallery route stays `choices`.

### Patterns

The article is the packed [css-patterns guide](https://github.com/fluentcms/FluentCMS.Components/blob/main/docs/guides/css-patterns.md). The site also has a live page at `/patterns` for the patterns a reader needs to see: stack, cluster, page header, toolbar, tile grid, standalone page. The class names on that page are the ones in the guide. The guide remains the contract. The Gallery patterns page stays the specimen.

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
- the main region, which carries `data-render-mode` and `data-interactive`;
- the list of sections on this page;
- previous and next, within the group, in the order of the navigation;
- a footer: the MIT license, the supported browsers, and `llms.txt`.

On each example, a control copies the source. The source is already on the page. On each document, a link **View as Markdown** goes to the file under `/llms/`. It works with no script. A copy control beside it is an addition, not the contract.

A heading in the list of sections is a permalink.

Find is a form, method GET, action `find`, field `q`. With no script it lists the matching pages and keeps the theme, the density and the direction on each link. An empty query lists the sections. In an interactive mode the same index feeds `FlCommandPalette`, and the form is the static fallback. Find is not the sample search of the screens.

A page links to the file it is made from. A component page links to the component source in the library repository. A guide links to the Markdown file in the library repository. The site does not pretend the prose was written in the site repository.

Every page holds in the three modes, in dark, in compact density, in right to left, and at 320 pixels wide. A page has no `@rendermode`, no inline style and no inline script.

## Agents

The contract is files, not a conversation. The site serves the packed Markdown. It does not rewrite it.

`/llms.txt` follows the [llms.txt](https://llmstxt.org/) shape: a title, a short summary, then lists of links to the Markdown files. The summary carries the rules an agent gets wrong without them:

- The library is a package. Do not copy a component out and restyle it.
- Do not work around a missing behaviour with the library's classes, tokens or structure. Report the gap as an issue.
- A component has a level. An Interactive component has a static fallback. Use that fallback; do not assume a circuit.
- The three render modes are the host's choice. The library never sets one.
- Before `1.0.0` a minor version may change the API.
- The site documents the package version in the header. The same files are in that package, under `docs/`.
- The site is not the Gallery. A Gallery route is not a page of the site.

The lists are: Start here, Components, Patterns and screens, Foundations, Decisions, Contribute. Each link has a one-line note. Gallery specimens are not listed.

`/llms-full.txt` is those files in that order, joined. An agent that can fetch one file uses the index and fetches the page it needs.

Each HTML document points at its Markdown with `rel="alternate"` and `type="text/markdown"`. The href is root-absolute. The same relation may be a `Link` response header.

The catalog entry, generated in the library repository, has:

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

The site adds `url`, the canonical static address, when it serves the catalog. `/sitemap.xml` lists those addresses. It omits the agent files and the other two modes.

The component README keeps its section for coding agents. It gains the site address when the site has one. It does not lose the package path.

## The library repository

The Gallery stays as it is, except for the reference sections the generator must learn, and the extra files the package must carry.

- Routes stay. `OpenAsync`, `[ModeData]`, the visual routes and the URL assertions do not change because the site exists.
- `data-render-mode` and `data-interactive` stay.
- The reference generator reads the Gallery pages, as it does now. `docs/components/` is regenerated when those pages gain **When to use**, **When not to use**, and related links.
- The catalog is produced by that same test, and committed under `docs/`, so the package of a version carries the index of that version.
- The package gains `docs/decisions/`. It gains `docs/releases.md` when the file exists. It does not gain the implementation plan, the design system, or the Gallery.
- Guides that tell a contributor to run the Gallery keep those routes. They are not rewritten to site routes.

## Order

1. **In the library repository.** Add the two sections to the Gallery component pages, teach the generator, pack the decisions, and pack the catalog. The Gallery routes stay. The tests stay green.
2. **The site repository.** A Blazor host with a package reference at one exact version. It reads `docs/` from the restored package, renders the sections above, and runs the three modes. Live examples show the fenced samples and fail the build if they substitute their own.
3. **Agent files and Find.** Served by the site from the packed Markdown and the catalog. No second prose.
4. **Screens.** Ported onto the site when a preview is worth showing whole. The Gallery screens remain the tests either way.

The site is deployed when a maintainer has a host for it. Until then it runs from a checkout of this repository. The library repository does not turn on GitHub Pages for the Gallery.
