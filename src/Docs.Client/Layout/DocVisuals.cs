using FluentCMS.Components;

namespace Docs.Client.Layout;

internal static class DocVisuals
{
    public static FlIconDefinition Icon(string route) => route switch
    {
        "" => FlIcons.House,
        "find" => FlIcons.Search,
        "guides/setting-up-a-host" => FlIcons.Plug,
        "guides/theming" => FlIcons.SlidersHorizontal,
        "guides/render-modes" => FlIcons.Layers,
        "guides/forms" => FlIcons.List,
        "components/dialog" => FlIcons.MessageSquare,
        "components/button" => FlIcons.Zap,
        "components/app-shell" => FlIcons.PanelLeft,
        "components/command-palette" => FlIcons.Command,
        "components/icon" => FlIcons.Star,
        "components/split-button" => FlIcons.ChevronDown,
        "components/menu" => FlIcons.Menu,
        "components/avatar" => FlIcons.User,
        "components/badge" => FlIcons.CircleCheck,
        "components/tag" => FlIcons.Tag,
        "components/card" => FlIcons.PanelRight,
        "components/alert" => FlIcons.CircleAlert,
        _ => FlIcons.FileText
    };

    public static string GroupId(string group) => group.ToLowerInvariant().Replace(' ', '-');
}
