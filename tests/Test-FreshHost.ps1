param([uri]$DocsUrl = 'http://localhost:5180', [int]$Port = 0, [string]$WorkRoot = [IO.Path]::GetTempPath())

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$repository = Split-Path $PSScriptRoot
$utf8 = [Text.UTF8Encoding]::new($false)
if (!$DocsUrl.IsLoopback -or $DocsUrl.Scheme -notin @('http','https')) { throw 'Use the local docs host on a loopback address.' }
$handler = [Net.Http.HttpClientHandler]::new()
$handler.AllowAutoRedirect = $false
$http = [Net.Http.HttpClient]::new($handler)
$http.BaseAddress = $DocsUrl
$content = [xml][IO.File]::ReadAllText("$repository/src/Docs.Client/PackageContent.props")
$components = @(([string]$content.Project.ItemGroup._SiteComponent.Include).Split(';'))
if (!$components.Count -or @($components | Where-Object { $_ -cnotmatch '^[a-z0-9]+(?:-[a-z0-9]+)*$' }).Count -ne 0 -or
    (@($components | Sort-Object -Unique).Count -ne $components.Count)) { throw 'Expected a unique local component allowlist.' }
try {
    $homeMarkdown = $http.GetStringAsync('/llms/index.md').GetAwaiter().GetResult()
    $fences = @(foreach ($component in $components) {
        $article = $http.GetStringAsync("/llms/components/$component.md").GetAwaiter().GetResult()
        foreach ($fence in [regex]::Matches($article, '(?ms)^```razor[^\S\n]*\n(.*?)^```[^\S\n]*$')) { $fence.Groups[1].Value }
    })
} finally { $http.Dispose() }

$install = [regex]::Match($homeMarkdown, '(?m)^dotnet add package FluentCMS\.Components --version ([0-9][0-9A-Za-z.\-]+)\s*$')
if (!$install.Success) { throw 'Expected an exact install command in the served Markdown.' }
$version = $install.Groups[1].Value
$clientProject = [xml][IO.File]::ReadAllText("$repository/src/Docs.Client/Docs.Client.csproj")
$pin = ($clientProject.Project.ItemGroup.PackageReference | Where-Object Include -eq 'FluentCMS.Components').Version
if ($pin -cne "[$version]") { throw "Refusing to build: served version $version does not match the docs project pin $pin." }
$samples = @{}
foreach ($file in Get-ChildItem "$repository/src/Docs.Client/Examples" -File -Filter '*Example.razor') {
    $reviewed = [IO.File]::ReadAllText($file.FullName).Replace("`r`n", "`n")
    $matching = @($fences | Where-Object { [string]::Equals($_.Replace("`r`n", "`n"), $reviewed, [StringComparison]::Ordinal) })
    if ($matching.Count -ne 1) { throw "Refusing to build: expected exactly one served fence matching reviewed $($file.Name)." }
    $samples[$file.Name] = $matching[0]
}
if (!$samples.ContainsKey('DialogExample.razor') -or $samples.Count -ne $fences.Count) { throw 'Refusing to build: unpaired or unreviewed Razor source.' }

function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args -join ' ') exited $LASTEXITCODE" }
}

function Change-Template([string]$Path, [string]$Before, [string]$After) {
    $text = [IO.File]::ReadAllText($Path)
    if (!$text.Contains($Before)) { throw "Template changed: '$Before' was not found in $Path" }
    [IO.File]::WriteAllText($Path, $text.Replace($Before, $After), $utf8)
}

$work = Join-Path $WorkRoot ('FluentDocs-Paste-' + [guid]::NewGuid().ToString('N'))
Write-Output "Fresh host: $work"
Invoke-Dotnet new blazor --name PasteHost --framework net10.0 --empty --interactivity Auto --all-interactive --no-restore --output $work
Copy-Item (Join-Path $repository 'NuGet.Config') $work
$server = Join-Path $work 'PasteHost'
$client = Join-Path $work 'PasteHost.Client'
Invoke-Dotnet add "$client/PasteHost.Client.csproj" package FluentCMS.Components --version $version --no-restore

foreach ($sample in $samples.GetEnumerator()) { [IO.File]::WriteAllText("$client/Pages/$($sample.Key)", $sample.Value, $utf8) }
Write-Output "Pasted $($samples.Count) matched sample files from the served Markdown."
$page = @'
@page "/static/sample"
@page "/server/sample"
@page "/wasm/sample"

<h1>Pasted example</h1>
<div data-render-mode="@RendererInfo.Name" data-interactive="@(RendererInfo.IsInteractive ? "true" : "false")">
    <DialogExample />
</div>
'@
[IO.File]::WriteAllText("$client/Pages/Sample.razor", $page, $utf8)
[IO.File]::WriteAllText("$client/Pages/PastedForm.razor", "@page `"/pasted-form`"`n<ButtonFormExample />`n", $utf8)
[IO.File]::WriteAllText("$client/Pages/PastedActions.razor", "@page `"/pasted-actions`"`n<SplitFormActionsExample />`n<MenuLinksAndFormActionsExample />`n", $utf8)
foreach ($imports in @("$client/_Imports.razor", "$server/Components/_Imports.razor")) {
    [IO.File]::AppendAllText($imports, "`n@using FluentCMS.Components`n", $utf8)
}
Change-Template "$server/Program.cs" 'var app = builder.Build();' "builder.Services.AddFluentCmsComponents();`nvar app = builder.Build();"
Change-Template "$client/Program.cs" 'await builder.Build().RunAsync();' "builder.Services.AddFluentCmsComponents();`nawait builder.Build().RunAsync();"
$app = "$server/Components/App.razor"
Change-Template $app '<body>' '<body class="fl-root">'
Change-Template $app '<ResourcePreloader />' '<link rel="stylesheet" href="@Assets["_content/FluentCMS.Components/fluentcms-components.css"]" />'
Change-Template $app '@rendermode="InteractiveAuto"' '@rendermode="SampleMode"'
$modes = @'

@inject NavigationManager Navigation
@code {
    private IComponentRenderMode? SampleMode => new Uri(Navigation.Uri).AbsolutePath switch
    {
        "/server/sample" => InteractiveServer,
        "/wasm/sample" => InteractiveWebAssembly,
        _ => null
    };
}
'@
[IO.File]::AppendAllText($app, $modes, $utf8)
Invoke-Dotnet restore "$server/PasteHost.csproj" --configfile "$work/NuGet.Config" --verbosity quiet
Invoke-Dotnet build "$server/PasteHost.csproj" --no-restore --verbosity quiet
$assets = Get-Content -Raw "$client/obj/project.assets.json" | ConvertFrom-Json
if ($assets.libraries.PSObject.Properties.Name -notcontains "FluentCMS.Components/$version") { throw 'Fresh host restored a different component version.' }

if ($Port -eq 0) {
    $socket = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $socket.Start()
    try { $Port = $socket.LocalEndpoint.Port } finally { $socket.Stop() }
}
$origin = "http://127.0.0.1:$Port"
$previous = $env:ASPNETCORE_ENVIRONMENT
$env:ASPNETCORE_ENVIRONMENT = 'Development'
try {
    $process = Start-Process dotnet -ArgumentList @('"bin/Debug/net10.0/PasteHost.dll"', '--urls', $origin) -WorkingDirectory $server -RedirectStandardOutput "$work/host.out" -RedirectStandardError "$work/host.err" -PassThru -NoNewWindow
} finally { $env:ASPNETCORE_ENVIRONMENT = $previous }

$http = [Net.Http.HttpClient]::new()
try {
    $ready = $false
    $until = [DateTime]::UtcNow.AddSeconds(35)
    while (!$ready -and [DateTime]::UtcNow -lt $until -and !$process.HasExited) {
        try { $ready = $http.GetStringAsync("$origin/static/sample").GetAwaiter().GetResult().Contains('Open example') }
        catch [Net.Http.HttpRequestException] { Start-Sleep -Milliseconds 250 }
    }
    if (!$ready) { throw "Fresh host failed to render; see $work/host.out and host.err" }
    $form = $http.GetStringAsync("$origin/pasted-form?button-title=Pasted%20draft&button-result=submitted").GetAwaiter().GetResult()
    if (!$form.Contains('action="/pasted-form#button-submit-result"') -or ($form -replace '<[^>]*>', '') -notmatch 'Submitted title:\s*Pasted draft') {
        throw 'The pasted Button form did not target its new host page and render its GET result.'
    }
    Write-Output 'Pasted Button form targeted /pasted-form and rendered its submitted title.'
    $actions = $http.GetStringAsync("$origin/pasted-actions?split-report=details&menu-filter=review").GetAwaiter().GetResult()
    if (!$actions.Contains('action="/pasted-actions#split-report-result"') -or !$actions.Contains('Details: 2 in review, 1 ready.') -or
        !$actions.Contains('action="/pasted-actions#menu-filter-results"') -or !$actions.Contains('Review drafts: Outline.')) {
        throw 'Pasted split-button and menu forms must target their own host and render the requested results.'
    }
    Write-Output 'Pasted Split button and Menu examples target /pasted-actions and read their native GET values.'
    Invoke-Dotnet run --project "$PSScriptRoot/Journey" -- --sample $origin
} finally {
    $http.Dispose()
    if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
    $process.Dispose()
}
