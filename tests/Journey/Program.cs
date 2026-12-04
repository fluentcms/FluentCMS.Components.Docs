using Microsoft.Playwright;

const string usage = "Usage: dotnet run --project tests/Journey -- [origin] | --sample <origin> | --examples <origin> | --button <origin>";
if (args is ["--help" or "-h"])
{
    Console.WriteLine(usage);
    return 0;
}

var address = args switch
{
    [] => "http://localhost:5180",
    [var url] => url,
    ["--sample" or "--examples" or "--button", var url] => url,
    _ => null
};
if (!Uri.TryCreate(address, UriKind.Absolute, out var origin) || origin.Scheme is not ("http" or "https")
    || origin.PathAndQuery != "/" || origin.Fragment.Length != 0 || origin.UserInfo.Length != 0)
{
    Console.Error.WriteLine(usage);
    return 2;
}

try
{
    using var playwright = await Playwright.CreateAsync();
    await using var browser = await playwright.Chromium.LaunchAsync(new()
    {
        Headless = true,
        Channel = Environment.GetEnvironmentVariable("JOURNEY_BROWSER_CHANNEL"),
        ExecutablePath = Environment.GetEnvironmentVariable("JOURNEY_BROWSER_EXECUTABLE")
    });
    var scope = args switch
    {
        ["--sample", _] => CheckSet.Sample,
        ["--examples", _] => CheckSet.Examples,
        ["--button", _] => CheckSet.Button,
        _ => CheckSet.Docs
    };
    Console.WriteLine($"{scope} journey at {origin} (Chromium {browser.Version})");
    await new Journey(browser, origin).RunAsync(scope);
    Console.WriteLine("PASS");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"FAIL: {error.Message}");
    return 1;
}
