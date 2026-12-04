param([uri]$BaseUri = 'http://localhost:5180')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$handler = [Net.Http.HttpClientHandler]::new()
$handler.AllowAutoRedirect = $false
$client = [Net.Http.HttpClient]::new($handler)
$client.BaseAddress = $BaseUri

try {
    $cases = @(
        @('/find?q=dialog&dir=rtl', 302, '/static/find?q=dialog&dir=rtl'),
        @('/WASM/components/dialog?theme=dark', 302, '/wasm/components/dialog?theme=dark'),
        @('/Server', 302, '/server/'),
        @('/llms.txt', 200, 'text/plain'),
        @('/llms/components/dialog.md', 200, 'text/markdown'),
        @('/components/menu?dir=rtl', 302, '/static/components/menu?dir=rtl'),
        @('/llms/components/menu.md', 200, 'text/markdown'),
        @('/static/examples/app-shell?dir=rtl', 200, 'text/html'),
        @('/llms/examples/app-shell.md', 404, ''),
        @('/llms/components/not-shipped.md', 404, ''),
        @('/static/not-a-doc', 404, ''),
        @('/static/_content/FluentCMS.Components/fluentcms-components.css', 200, 'text/css')
    )
    foreach ($case in $cases) {
        $response = $client.GetAsync([string]$case[0]).GetAwaiter().GetResult()
        try {
            $status = [int]$response.StatusCode
            $detail = if ($status -eq 302) { [string]$response.Headers.Location } else { [string]$response.Content.Headers.ContentType.MediaType }
            if ($status -ne $case[1] -or ($case[2] -and $detail -ne $case[2])) {
                throw "$($case[0]): got $status $detail; expected $($case[1]) $($case[2])"
            }
            Write-Output "$status $($case[0]) $detail"
        } finally { $response.Dispose() }
    }
    $index = $client.GetStringAsync('/llms.txt').GetAwaiter().GetResult()
    $paths = @([regex]::Matches($index, '(?m)^- \[[^\]\n]+\]\((/llms/[^)\s]+\.md)\)') | ForEach-Object { $_.Groups[1].Value })
    if (!$paths.Count -or @($paths | Sort-Object -Unique).Count -ne $paths.Count) { throw 'Expected a nonempty, deduplicated Markdown index.' }
    foreach ($component in 'icon','split-button','menu','avatar','badge','tag','card','alert') {
        if ($paths -cnotcontains "/llms/components/$component.md") { throw "Missing $component in /llms.txt" }
    }
    Write-Output "Agent index: $($paths.Count) distinct documents, including all eight requested references."
} finally { $client.Dispose() }
