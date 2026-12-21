#:property PublishAot=false
#:property TreatWarningsAsErrors=false

// Writes one Razor component for each fenced Razor example of the packed component reference, so that the live
// control of a page and the source beside it are the same text (docs/planning/website.md, Live examples).
//
//   dotnet run tools/GenerateExamples.cs            writes src/Site.Client/Examples
//   dotnet run tools/GenerateExamples.cs -- --check fails when the files on disk differ from the package
//
// An example that cannot stand alone, such as one that names a field its page does not show, is listed in
// Examples/excluded.txt and is shown as source only.

using System.Text;
using System.Text.RegularExpressions;

string root = Directory.GetCurrentDirectory();
while (!File.Exists(Path.Combine(root, "Directory.Packages.props")))
{
    root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("Run this from the repository.");
}

string version = Regex.Match(File.ReadAllText(Path.Combine(root, "Directory.Packages.props")),
    "<FluentCmsComponentsVersion>(.+?)</FluentCmsComponentsVersion>").Groups[1].Value;
string packages = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
string docs = Path.Combine(packages, "fluentcms.components", version, "docs", "components");
if (!Directory.Exists(docs))
{
    Console.Error.WriteLine($"No packed reference at {docs}. Restore the solution first.");
    return 1;
}

string target = Path.Combine(root, "src", "Site.Client", "Examples");
string excludedFile = Path.Combine(target, "excluded.txt");
HashSet<string> excluded = File.Exists(excludedFile)
    ? [.. File.ReadAllLines(excludedFile).Select(line => line.Split('#')[0].Trim()).Where(line => line.Length > 0)]
    : [];

Dictionary<string, string> files = [];
List<(string Key, string Type)> live = [];

foreach (string file in Directory.GetFiles(docs, "*.md").Order(StringComparer.Ordinal))
{
    string slug = Path.GetFileNameWithoutExtension(file);
    if (slug == "README")
    {
        continue;
    }

    string folder = string.Concat(slug.Split('-').Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
    string source = File.ReadAllText(file).ReplaceLineEndings("\n");
    int index = 0;
    foreach (Match match in Regex.Matches(source, "^```razor\n(.*?)^```$", RegexOptions.Multiline | RegexOptions.Singleline))
    {
        string key = $"{slug}/{index}";
        if (!excluded.Contains(key))
        {
            files[$"{folder}/Ex{index}.razor"] = match.Groups[1].Value;
            live.Add((key, $"Site.Client.Examples.{folder}.Ex{index}"));
        }

        index++;
    }
}

var host = new StringBuilder();
host.Append("@* Written by tools/GenerateExamples.cs. Do not edit. *@\n@switch (Key)\n{\n");
foreach ((string key, string type) in live)
{
    host.Append($"    case \"{key}\":\n        <{type} />\n        break;\n");
}

host.Append("}\n\n@code {\n    [Parameter, EditorRequired] public string Key { get; set; } = \"\";\n\n");
host.Append("    public static bool Has(string key) => key is\n        ");
host.Append(string.Join("\n        or ", live.Select(item => $"\"{item.Key}\"")));
host.Append(";\n}\n");
files["ExampleHost.razor"] = host.ToString();

if (args.Contains("--check"))
{
    List<string> wrong = [];
    foreach ((string name, string content) in files)
    {
        string path = Path.Combine(target, name);
        if (!File.Exists(path) || File.ReadAllText(path).ReplaceLineEndings("\n") != content)
        {
            wrong.Add(name);
        }
    }

    foreach (string path in Directory.GetFiles(target, "*.razor", SearchOption.AllDirectories))
    {
        string name = Path.GetRelativePath(target, path).Replace('\\', '/');
        if (name != "_Imports.razor" && !files.ContainsKey(name))
        {
            wrong.Add(name);
        }
    }

    foreach (string name in wrong)
    {
        Console.Error.WriteLine($"Examples/{name} is not the example of package {version}.");
    }

    return wrong.Count == 0 ? 0 : 1;
}

foreach (string folder in Directory.GetDirectories(target))
{
    Directory.Delete(folder, recursive: true);
}

foreach ((string name, string content) in files)
{
    string path = Path.Combine(target, name);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, content);
}

Console.WriteLine($"{live.Count} live examples of package {version}; {excluded.Count} shown as source only.");
return 0;
