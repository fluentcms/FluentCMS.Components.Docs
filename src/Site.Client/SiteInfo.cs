using System.Reflection;

namespace Site.Client;

public static class SiteInfo
{
    public const string Name = "FluentCMS Components";
    public const string Address = "https://components.fluentcms.com";
    public const string Repository = "https://github.com/fluentcms/FluentCMS.Components";
    public const string SiteRepository = "https://github.com/fluentcms/FluentCMS.Components.Docs";
    public const string Package = "https://www.nuget.org/packages/FluentCMS.Components";

    // The version of the package the site was built against. The site does not ask nuget.org for it.
    public static readonly string Version = typeof(SiteInfo).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .First(attribute => attribute.Key == "FluentCmsComponentsVersion").Value!;

    public static string InstallCommand => $"dotnet add package FluentCMS.Components --version {Version}";
}
