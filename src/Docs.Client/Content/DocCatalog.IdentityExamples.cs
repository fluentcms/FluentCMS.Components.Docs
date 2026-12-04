using Docs.Client.Examples;
using FluentCMS.Components;

namespace Docs.Client.Content;

public sealed partial class DocCatalog
{
    private static IReadOnlyList<ComponentExample> IconExamples() =>
    [
        Row<IconSizesExample>("icon-sizes", "Icon sizes", "Compare the same search icon at small, medium and large sizes. Omit Size for medium.", nameof(FlIcon.Icon), nameof(FlIcon.Size)),
        Sample<IconLabelsExample>("decorative-and-named-icons", "Decorative and named icons", "The clock is decorative: Scheduled already says what it means. The lock stands alone, so its label names it as a private document. Neither icon is a button.", nameof(FlIcon.Label)),
        Sample<IconDirectionalArrowsExample>("directional-arrows", "Directional arrows", "Both arrows mean next page. Directional mirrors the arrow for right-to-left Arabic without changing the drawing you supply.", nameof(FlIcon.Directional)),
        Sample<IconLoadingIndicatorExample>("loading-indicator", "Loading indicator", "Loading revisions tells the reader what is happening. The spinner turns by default and stays still when the reader requests reduced motion.", nameof(FlIcon.Spin))
    ];

    private static IReadOnlyList<ComponentExample> AvatarExamples() =>
    [
        Row<AvatarInitialsAndCategoriesExample>("initials-and-categories", "Initials and categories", "Mira Sol gets MS and a stable color from the name alone. Categories 1 to 6 distinguish people or teams, not their status; 0 is neutral. The team avatar passes lang=\"fr\" for its French name.", nameof(FlAvatar.Name), nameof(FlAvatar.Category), nameof(FlAvatar.AdditionalAttributes)),
        Row<AvatarSizesExample>("avatar-sizes", "Avatar sizes", "Compare Mira’s initials at small, medium (the default), large and extra large. The name and category stay the same.", nameof(FlAvatar.Size)),
        Row<AvatarImageAndIconExample>("image-and-icon", "Image and icon", "Noor’s square portrait covers the initials NA; they remain visible if the image cannot load. This sample needs data: in the host’s img-src policy. For a self-only policy, use a same-origin image instead. Build bot uses an icon on the default neutral fill.", nameof(FlAvatar.Src), nameof(FlAvatar.Icon)),
        Sample<AvatarNamesAndGroupsExample>("names-and-groups", "Names and groups", "The lead editors’ avatars are decorative beside their names, so each name is read once. The group shows two of the five editors individually. Its +3 avatar is named 3 more editors.", nameof(FlAvatar.Initials), nameof(FlAvatar.Decorative))
    ];

    private static IReadOnlyList<ComponentExample> BadgeExamples() =>
    [
        Row<BadgeStatusTonesExample>("status-tones", "Status tones", "Choose words that tell the reader the status even without color. Draft uses the default neutral tone; the other six tones reinforce their labels.", nameof(FlBadge.Tone)),
        Row<BadgeDotsAndIconsExample>("dots-and-icons", "Dots and icons", "A dot marks a sync in progress. A check or alert icon takes the place of the dot for the result. Keep the text in each badge; use Dot or Icon, not both.", nameof(FlBadge.Dot), nameof(FlBadge.Icon)),
        Sample<BadgeCountsAndCodesExample>("counts-and-codes", "Counts and codes", "Use Square for a count or short code. Hidden text tells a screen reader what 12 counts. The translate attribute keeps the PDF file code unchanged in translation.", nameof(FlBadge.Square), nameof(FlBadge.ChildContent), nameof(FlBadge.AdditionalAttributes))
    ];
}
