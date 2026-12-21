# FluentCMS Components: the site

The documentation and showcase site of [FluentCMS.Components](https://github.com/fluentcms/FluentCMS.Components). It references one exact version of the NuGet package and renders the Markdown that package carries. The plan is in [docs/planning/website.md](docs/planning/website.md).

## Run it

```powershell
dotnet run --project src/Site
```

Open `http://localhost:5210`. Every page runs in three render modes: `/static/…`, `/server/…` and `/wasm/…`.

## Write the public site

```powershell
dotnet run --project src/Site -c Release -- export ../../artifacts/site
```

The path is read from `src/Site`, where `dotnet run` starts the site, so `../../artifacts/site` is `artifacts/site` at the root.

The folder holds the static and the WebAssembly pages, the files for agents (`llms.txt`, `llms-full.txt`, `llms/`, `catalog.json`, `skill/SKILL.md`) and `sitemap.xml`. `wrangler.jsonc` describes the Cloudflare Worker that serves it at <https://components.fluentcms.com>.

The **CI** workflow builds and exports the site on every pull request and deploys nothing. A push to `main`, or a manual run on `main`, also deploys it with a pinned version of Wrangler. Only the deploy job runs in the `site` environment, which may deploy from `main` alone and holds `CLOUDFLARE_API_TOKEN` and `CLOUDFLARE_ACCOUNT_ID`. The token needs **Workers Scripts · Edit** on the account and **Workers Routes · Edit** on the `fluentcms.com` zone.

## Move to a new version of the package

1. Change `FluentCmsComponentsVersion` in `Directory.Packages.props`.
2. Run `dotnet restore`, then `dotnet run tools/GenerateExamples.cs`.
3. Build. An example that no longer compiles goes in `src/Site.Client/Examples/excluded.txt`; a page of the package with no group fails the start and names the file to change.

## Layout

| Path | What it is |
| --- | --- |
| `src/Site` | The host: the render modes, the files for agents, the export |
| `src/Site.Client` | The pages, the layout, and the reader of the packed documents |
| `src/Site.Client/Examples` | The live examples, written by `tools/GenerateExamples.cs` |
| `tools` | The generator of the examples |
