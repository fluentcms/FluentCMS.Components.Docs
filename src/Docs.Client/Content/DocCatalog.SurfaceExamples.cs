using Docs.Client.Examples;
using FluentCMS.Components;

namespace Docs.Client.Content;

public sealed partial class DocCatalog
{
    private static IReadOnlyList<ComponentExample> TagExamples() =>
    [
        Row<TagPlainTagsExample>("plain-tags", "Plain tags", "These are labels a writer supplied, not status badges. The drawing is decorative; the forwarded lang attribute identifies the Spanish label.", nameof(FlTag.Text), nameof(FlTag.Icon), nameof(FlTag.AdditionalAttributes)),
        Sample<TagListExample>("tags-in-a-list", "Tags in a list", "Name the list and let each tag render its own list item. The author’s topics wrap onto another line when they no longer fit.", nameof(FlTag.InList)),
        Sample<TagRemoveFormExample>("remove-with-a-form", "Remove with a form", "Remove Design and Research in either order. Each native GET carries earlier removals back to this page. Editorial belongs to the series; Restore all topics brings back the two editable values.", nameof(FlTag.Removable), nameof(FlTag.RemoveSubmit), nameof(FlTag.RemoveAttributes), nameof(FlTag.RemoveLabel), nameof(FlTag.Disabled)),
        Sample<TagRemoveCallbackExample>("remove-with-a-callback", "Remove with a callback", "Remove a recipient with Enter or Space in an interactive mode. Focus goes to the next remove button, the previous one at the end, or Restore recipients when none remain. Static rendering shows the recipients as text.", nameof(FlTag.OnRemove))
    ];

    private static IReadOnlyList<ComponentExample> CardExamples() =>
    [
        Sample<CardTitledSectionsExample>("titled-sections", "Titled sections", "Each card uses a level-three heading beneath this example’s heading. The first section is named by its heading’s ID; the second has no ID and takes its title as an accessible name.", nameof(FlCard.Title), nameof(FlCard.HeadingLevel), nameof(FlCard.ChildContent)),
        Sample<CardActionsFooterExample>("actions-and-footer", "Actions and footer", "The handoff link sits beside the title and takes you to the note on this page. The next reviewer’s name stays in the footer, separate from the assignment.", nameof(FlCard.Actions), nameof(FlCard.Footer)),
        Sample<CardFlushContentExample>("flush-content", "Flush content", "Use a flush body for a table that reaches the card border. The table keeps its own headers and the untitled card gets its name from a forwarded aria-label.", nameof(FlCard.Flush), nameof(FlCard.AdditionalAttributes)),
        Sample<CardLinkedCardExample>("linked-card", "Linked card", "Tab to the card and press Enter to reach the checklist. The whole surface is one link, named by its text; there is no second link or button inside it.", nameof(FlCard.Href))
    ];

    private static IReadOnlyList<ComponentExample> AlertExamples() =>
    [
        Sample<AlertTonesExample>("alert-tones", "Alert tones", "These six messages are page content, not live updates. Announce is off and the words explain each state without relying on color. The neutral note also omits its icon.", nameof(FlAlert.Tone), nameof(FlAlert.Announce)),
        Sample<AlertMessageActionsExample>("message-and-actions", "Message and actions", "The forwarded ID lets the title name this warning. The document icon identifies the subject and the action links to the credit format on this page.", nameof(FlAlert.Title), nameof(FlAlert.ChildContent), nameof(FlAlert.Icon), nameof(FlAlert.Actions), nameof(FlAlert.AdditionalAttributes)),
        Sample<AlertLiveAnnouncementsExample>("live-announcements", "Live announcements", "Simulate a save and a failure. The routine status and the assertive alert are present before either action; each replaces its own result without moving focus. Whether and how changes are spoken depends on the screen reader and browser.", nameof(FlAlert.Assertive)),
        Sample<AlertDismissFormExample>("dismiss-with-a-form", "Dismiss with a form", "Close the maintenance notice with its native submit button. The GET requests the same page without the notice; Show notice again drops that choice. No account setting changes.", nameof(FlAlert.Dismissible), nameof(FlAlert.DismissSubmit), nameof(FlAlert.DismissAttributes)),
        Sample<AlertDismissCallbackExample>("dismiss-with-a-callback", "Dismiss with a callback", "In an interactive mode, Close hides the notice and moves focus to Show notice again. Restoring it focuses the notice text. Static rendering shows the notice without a callback-only button.", nameof(FlAlert.OnDismiss))
    ];
}
