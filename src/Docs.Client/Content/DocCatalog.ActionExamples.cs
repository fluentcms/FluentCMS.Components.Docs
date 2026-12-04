using Docs.Client.Examples;
using FluentCMS.Components;

namespace Docs.Client.Content;

public sealed partial class DocCatalog
{
    private static IReadOnlyList<ComponentExample> SplitButtonExamples() =>
    [
        Sample<SplitActionsAndMenusExample>("actions-and-menus", "Actions and menus", "Review draft opens the draft, while the named toggle opens a menu with a separate checklist. Both use native commands. The group’s id and description pass through AdditionalAttributes.",
            nameof(FlSplitButton.ChildContent), nameof(FlSplitButton.ToggleLabel), nameof(FlSplitButton.Menu), nameof(FlSplitButton.Variant), nameof(FlSplitButton.Icon), nameof(FlSplitButton.AdditionalAttributes)),
        Row<SplitButtonSizesExample>("split-button-sizes", "Split button sizes", "Size applies to both halves. Choose a size with its action or reset the choice from its menu; these are ordinary links.", nameof(FlSplitButton.Size)),
        Sample<SplitLinksAndAlternativesExample>("links-and-alternatives", "Links and alternatives", "The main link jumps to the brief. Its menu links to the checklist instead, keeping the current page and settings.", nameof(FlSplitButton.Href)),
        Sample<SplitFormActionsExample>("form-actions", "Form actions", "The main submitter sends the summary format through ActionAttributes. The menu’s submitter sends details to the same GET form. Neither needs JavaScript.",
            nameof(FlSplitButton.Type), nameof(FlSplitButton.ActionAttributes)),
        Sample<SplitBusyAndDisabledExample>("busy-and-disabled", "Busy and disabled", "Choose a format from the menu, then use Prepare export to simulate local work in an interactive mode. Its busy action stays focusable while the toggle is disabled. The locked report disables both halves.",
            nameof(FlSplitButton.OnClick), nameof(FlSplitButton.Busy), nameof(FlSplitButton.Disabled))
    ];

    private static IReadOnlyList<ComponentExample> MenuExamples() =>
    [
        Sample<MenuOpenExample>("open-a-menu", "Open a menu", "The button names an end-aligned menu by id. Its items open document information or close the menu using native commands, without a callback.",
            "FlMenu.id", "FlMenu.Label", "FlMenu.Align", "FlMenu.ChildContent", "FlMenu.AdditionalAttributes"),
        Sample<MenuLinksAndFormActionsExample>("links-and-form-actions", "Links and form actions", "One item follows a link; the others submit filters. The review item supplies the submitter’s name and value through AdditionalAttributes. All three work without script.",
            "FlMenuItem.Href", "FlMenuItem.Type", "FlMenuItem.AdditionalAttributes"),
        Sample<MenuItemDetailsExample>("item-details", "Item details", "The outline item has leading and trailing icons, a description and a file-type badge. In an interactive mode the host also handles F2 while focus is inside the example.",
            "FlMenuItem.ChildContent", "FlMenuItem.Icon, IconEnd", "FlMenuItem.Description", "FlMenuItem.Badge", "FlMenuItem.Shortcut"),
        Sample<MenuCheckedItemsAndChoicesExample>("checked-items-and-choices", "Checked items and choices", "Toggle the owner column or choose a sort order. Interactive callbacks update the list in place; static links request the same view from the server.",
            "FlMenuItem.Checked", "FlMenuItem.CheckedChanged", "FlMenuItem.Choice", "FlMenuGroup.Label", "FlMenuGroup.Value", "FlMenuGroup.ValueChanged", "FlMenuGroup.ChildContent", "FlMenuGroup.AdditionalAttributes"),
        Sample<MenuUnavailableActionsExample>("unavailable-actions", "Unavailable actions", "The busy export and disabled move remain in the menu but cannot run. Inspect opens natively. Discard removes only the local sample draft and needs interactivity.",
            "FlMenuItem.Danger", "FlMenuItem.Disabled", "FlMenuItem.Busy", "FlMenuItem.OnClick")
    ];
}
