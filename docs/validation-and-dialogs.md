**[Français](fr/validation-and-dialogs.md)** · English

# Validation, events, and dialogs

Shared validation states, library events, and the themed message box.

# Events

**Your own toolbar (new in v0.1.60)**: every formatting action is also a
public method, so an external toolbar never touches the `Document`:
`ToggleBold()` / `ToggleItalic()` / `ToggleUnderline()` /
`ToggleStrikethrough()` (toggles, like Ctrl+B; a mixed selection is
uniformed on the first call), `ApplyColor(color)` (applies and
memorizes) / `ApplyColor()` (re-applies the last color, black at
first), `ApplyHighlight(color)` / `ApplyHighlight()` (toggle, yellow
at first), `ApplyFontFamily("Georgia")`, `ApplyFontSize(20)`
(clamped 6–200), `ApplyAlignment(TextAlignment.Center)`,
`ToggleBulletedList()`, `ToggleNumberedList()` and
`ClearFormatting()` (strips character formatting from the selection,
keeps text and lists). They return `false` and change nothing in
read-only or Markdown preview. `SelectionIsBold` /
`SelectionIsItalic` / `SelectionIsUnderline` /
`SelectionIsStrikethrough` (`true`/`false`/`null` = mixed) keep your
toggle buttons in sync, and `SelectedText` reads the selection.
Clicking a real hyperlink raises `LinkClicked` (`e.Url`,
`e.LinkText`) — the library never navigates by itself.

## Validation state (shared, new in v0.1.60)

Input controls share an HTML-forms-style validation state.
`ValidationState` is `null` by default: the feature is off and takes
**no space**. Set it to `Normal`, `Error` or `Success` and the
message area is allocated immediately, Expander-style: the space is
added below (or above) the field **without ever touching the field
size** — a set `Height` stays the field height and the total becomes
`Height + message area`; back to `null`, the space is removed.
Switching states never moves the layout. Same logic for
`PasswordRevealCustom.ShowPasswordStrength`: `True` allocates the
12 px bar area below a field that keeps its exact size. In `Normal`, no message is shown by default (the area
stays reserved); set `ShowNormalValidationMessage="True"` to show
one there too. On the password controls, `IsValid` (`CustomRegex`)
is the verdict alone: it is not linked to `ValidationState` and
shows no message — your app sets the state itself if it wants a
display. `ValidationMessage` is the text,
`ValidationMessagePosition` puts it `Above` or `Below` the field,
and the colors are plain exposed brushes
(`ValidationErrorBrush`, `ValidationSuccessBrush`,
`ValidationMessageForeground`): nothing is wired to the theme automatically — linking
one is your choice, e.g.
`ValidationErrorBrush="{DynamicResource ThemeError}"`.

## MessageBoxCustom (new in v0.1.60)

The classic message box, themed: same call shape as the native one,
same `MessageBoxButton` / `MessageBoxImage` / `MessageBoxResult`
enums, but it follows the active theme with zero configuration
(brushes stay overridable) and is modal, centered on its owner
(the active window by default).

```csharp
var result = MessageBoxCustom.Show("Delete this file?", "Confirm",
    MessageBoxButton.YesNo, MessageBoxImage.Question);
if (result == MessageBoxResult.Yes) { /* ... */ }
```

All button sets (OK, OK/Cancel, Yes/No, Yes/No/Cancel, Retry/Cancel,
Abort/Retry/Ignore), icons with their system sounds, Enter = default
button, Esc = Cancel/No, initial focus on the default button,
Ctrl+C copies the text, long text grows then scrolls. Button labels
follow the app culture; `UiLanguage` overrides them per box. Plain
text is never interpreted.

| Event | Control | Fires when... | In XAML |
| --- | --- | --- | --- |
| `Search` | `SearchBoxCustom` | You press **Enter** in the bar. | `Search="MyMethod"` |
| `SearchIconClicked` | `SearchBoxCustom` | You **click on the magnifier**. Its own action, separate from `Search`: you attach whatever you want to it (e.g.: start the search). | `SearchIconClicked="MyMethod"` |
| `SuggestionChosen` | `SearchBoxCustom` | You **choose a suggestion** in the search bar (click or Enter). `e.Suggestion` = the chosen object. Doesn't fire `Search` by itself. | `SuggestionChosen="MyMethod"` |
| `ValueChanged` | `RatingCustom` | You **click on a star** (or arrows / code): the rating changes, with the old and new value. | `ValueChanged="MyMethod"` |
| `FilePicked` | `FilePickerCustom` | You pick a file in the dialog (click on “Open” / “Save”). `e.FilePath` gives the picked path directly (new in v56). Not raised if you cancel, not raised for a path typed by hand. | `FilePicked="MyMethod"` |
| `ColorChanged` | `ColorPickerCustom` | The chosen color **changes** (palette, sliders, Hex field, code or binding), with the old and new color. | `ColorChanged="MyMethod"` |
| `TimeChanged` | `TimePickerCustom` | The chosen time **changes** (picker arrows, keyboard input, up / down arrows in the field, or code), with the old and new time (`null` = no time). | `TimeChanged="MyMethod"` |
| `TagAdded` | `TagBoxCustom` | A tag is **added** (Enter / comma in the field, `TryAddTag`, or `Tags.Add` in code). `e.Tag` = the added tag. | `TagAdded="MyMethod"` |
| `TagRemoved` | `TagBoxCustom` | A tag is **removed** (X on the chip, Backspace on the empty field, or `Tags.Remove` in code). `e.Tag` = the removed tag. `Tags.Clear()` doesn't raise `TagRemoved` one by one. | `TagRemoved="MyMethod"` |
| `Click` | `ToastCustom` | You **click on the toast** (anywhere except on the X). The click closes the toast right after. | `Click="MyMethod"` |
| `Closed` | `ToastCustom` | The toast **disappears** (click on it, click on the X, end of `Duration`, or `IsOpen` set to false in code). | `Closed="MyMethod"` |
| `SuggestionSelected` | `AutoCompleteBoxCustom` | You **choose a suggestion** (click or Enter on the highlighted one). `e.Suggestion` = the chosen object. | `SuggestionSelected="MyMethod"` |
| `SelectionChanged` | `SegmentedControlCustom` | The chosen segment **changes** (click, arrows, code or list change), with the old and new choice (`e.RemovedItems[0]` / `e.AddedItems[0]`). | `SelectionChanged="MyMethod"` |
| `LowerValueChanged` | `RangeSliderCustom` | The lower bound **changes** (drag of the lower thumb, click on the track, keyboard, code or binding), with the old and new value (clamped between `Minimum` and `UpperValue`). | `LowerValueChanged="MyMethod"` |
| `UpperValueChanged` | `RangeSliderCustom` | The upper bound **changes** (drag of the upper thumb, click on the track, keyboard, code or binding), with the old and new value (clamped between `LowerValue` and `Maximum`). | `UpperValueChanged="MyMethod"` |
| `PageChanged` | `PaginationCustom` | You **click on a number or a navigation button** (or arrows / code): the page changes, with the old and new page. | `PageChanged="MyMethod"` |
| `TextChanged` | `RichTextBoxCustom` | The text **changes** (typing, paste, code or clear). | `TextChanged="MyMethod"` |
| `LinkClicked` | `RichTextBoxCustom` | A real hyperlink is **clicked** (new in v0.1.60). `e.Url` + `e.LinkText` carry the target and the displayed text; the library never navigates by itself — your handler decides (open a browser, route internally, ignore). Plain text that merely looks like a URL does not raise it. | `LinkClicked="MyMethod"` |
| `FilesDropped` | `FilePickerCustom` | Files are **dropped** on the field (new in v0.1.60, needs `AllowDrop="True"`). Raised *before* the path is set: `e.FilePaths` lists the dropped paths, `e.Handled = true` vetoes the drop — validate extensions/policy in your handler, the library filters nothing. | `FilesDropped="MyMethod"` |
| `SelectionChanged` | `RichTextBoxCustom` | The **selection or caret moves**. | `SelectionChanged="MyMethod"` |
| `ValueChanged` | `NumericUpDownCustom` | The value **changes** (typing, buttons, wheel, arrows, code or binding), with the old and new value (coerced between `Minimum` and `Maximum`). Negative values work when `Minimum` allows them. | `ValueChanged="MyMethod"` |
| `SelectionChanged` | `ComboBoxCustom` | The chosen item **changes** (click, code or binding), with `e.RemovedItems` / `e.AddedItems` — the standard `Selector` event. | `SelectionChanged="MyMethod"` |
| `DropDownOpened` / `DropDownClosed` | `ComboBoxCustom` | The dropdown list **opens / closes**. | `DropDownOpened="MyMethod"` |
| `SelectedDateChanged` | `DatePickerCustom` | The chosen date **changes** (calendar click, typing, code or binding), with the old and new date (`null` = no date). | `SelectedDateChanged="MyMethod"` |
| `DisplayDateChanged` | `DatePickerCustom` | The month shown by the calendar **changes** (navigation arrows, code). | `DisplayDateChanged="MyMethod"` |
| `CalendarOpened` / `CalendarClosed` | `DatePickerCustom` | The calendar **opens / closes**. | `CalendarOpened="MyMethod"` |
| `Expanded` / `Collapsed` | `ExpanderCustom` | The content **opens / closes** (header click or code) — the standard `Expander` events. | `Expanded="MyMethod"` |
| `PasswordChanged` | `PasswordBoxCustom` / `PasswordRevealCustom` | The password **changes** (typing, paste or code). The event carries no password: read `Password` in your handler. | `PasswordChanged="MyMethod"` |
| `IsPasswordRevealedChanged` | `PasswordRevealCustom` | The password becomes **visible / hidden** (eye click or code). | `IsPasswordRevealedChanged="MyMethod"` |
| `ValueChanged` | `ProgressBarCustom` / `CircularProgressBarCustom` | The value **changes** (code or binding), with the old and new value. | `ValueChanged="MyMethod"` |
| `SelectedFilePathChanged` | `FilePickerCustom` | The path **changes** (dialog pick, typing or code), with the old and new path. Unlike `FilePicked`, it also fires for a path typed by hand. | `SelectedFilePathChanged="MyMethod"` |
| `Opened` | `ToastCustom` | The toast **appears** (`IsOpen` set to true). | `Opened="MyMethod"` |
| `DragCompleted` | `SliderCustom` | You **release the thumb** after a drag — once, at the end of the gesture. Final value in `Value`; `e.Canceled` says if the drag was cancelled. Track clicks and keyboard don't raise it. | `DragCompleted="MyMethod"` |
| `DragCompleted` | `RangeSliderCustom` | You **release a thumb** after a drag — once. `e.Thumb` says which bound (`Lower` / `Upper`); final values in `LowerValue` / `UpperValue`. | `DragCompleted="MyMethod"` |
| `ColorConfirmed` | `ColorPickerCustom` | The Popup **closes with a choice** (swatch, sliders, Hex, outside click, clearing) — once. `e.OldColor`/`e.NewColor`, `e.OldIsEmpty`/`e.IsEmpty`. Escape cancels instead: the opening color is restored and no `ColorConfirmed` fires. | `ColorConfirmed="MyMethod"` |
| `DropDownOpened` / `DropDownClosed` | `ColorPickerCustom` / `TimePickerCustom` | The popup **opens / closes**. `DropDownClosed` is the “save once” moment. | `DropDownClosed="MyMethod"` |
| `TagsChanged` | `TagBoxCustom` | The tag list **changes** — add, remove, replace, move, or `Tags.Clear()` / whole-collection replacement (`Reset`). `e.Action`, `e.AddedTags`, `e.RemovedTags`. | `TagsChanged="MyMethod"` |
| `PasteRefused` | `RichTextBoxCustom` / `TextBoxCustom` / `SearchBoxCustom` / `AutoCompleteBoxCustom` / `ComboBoxCustom` | A paste or drop is **refused whole** by a library ceiling (new in v59): field capacity (`e.Reason = FieldCapacity` — the RichTextBox plain surfaces), size ceiling (`GlobalLimit`), or blocked/unreadable format (`FormatRefused`). Nothing is inserted. `e.AttemptedLength` / `e.Capacity` carry the numbers, `e.IsDragDrop` tells a drop from a paste. Fires exactly once per refused attempt — never for an accepted paste, a sanitized fallback, or native `MaxLength` truncation. Bubbles, so an ancestor can observe it. | `PasteRefused="MyMethod"` |

**Loading without the echoes (new in v56):** every event above that is raised from a value change can be held back while you load data — wrap the sets in a `SilentUpdate` scope (see [Silent loading](concepts.md#silent-loading-silentupdate)). Gesture events (`DragCompleted`, `ColorConfirmed`, `FilePicked`, `Search`, `Click`…) and WPF-inherited events are never suppressed.

**Observing values (new in v54):** every control that holds a value now raises a real event when it changes (keyboard, mouse, code or binding), so a project using only the library can react without polling. Bounded values (`NumericUpDownCustom.Value`, `RatingCustom.Value`, the `RangeSliderCustom` bounds, `PaginationCustom.CurrentPage`, `SliderCustom.Value`…) are *coerced* the RangeBase way: the effective value is clamped, but your TwoWay binding is never destroyed by the clamping, and internal gestures (clicks, drags, typing) always write back to your source. The library respects its properties (`Minimum`, `Maximum`, masks…) and imposes no showcase validation: negative numbers, for example, stay possible whenever `Minimum` allows them.

```csharp
// Enter: start the search.
private void Recherche_Search(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}

// Click on the magnifier: the same action, with the mouse.
private void Recherche_SearchIconClicked(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}
```

The magnifier shows a “hand” cursor when the mouse hovers it: you can see it's clickable.

---

## Validation state

Input controls share an HTML-forms-style validation state.
`ValidationState` is `null` by default: the feature is off and takes
**no space**. Set it to `Normal`, `Error` or `Success` and the
message area is allocated immediately, Expander-style: the space is
added below (or above) the field **without ever touching the field
size** — a set `Height` stays the field height and the total becomes
`Height + message area`; back to `null`, the space is removed.
Switching states never moves the layout. Same logic for
`PasswordRevealCustom.ShowPasswordStrength`: `True` allocates the
12 px bar area below a field that keeps its exact size. In `Normal`, no message is shown by default (the area
stays reserved); set `ShowNormalValidationMessage="True"` to show
one there too. On the password controls, `IsValid` (`CustomRegex`)
is the verdict alone: it is not linked to `ValidationState` and
shows no message — your app sets the state itself if it wants a
display. `ValidationMessage` is the text,
`ValidationMessagePosition` puts it `Above` or `Below` the field,
and the colors are plain exposed brushes
(`ValidationErrorBrush`, `ValidationSuccessBrush`,
`ValidationMessageForeground`): nothing is wired to the theme automatically — linking
one is your choice, e.g.
`ValidationErrorBrush="{DynamicResource ThemeError}"`.

## MessageBoxCustom

The classic message box, themed: same call shape as the native one,
same `MessageBoxButton` / `MessageBoxImage` / `MessageBoxResult`
enums, but it follows the active theme with zero configuration
(brushes stay overridable) and is modal, centered on its owner
(the active window by default).

```csharp
var result = MessageBoxCustom.Show("Delete this file?", "Confirm",
    MessageBoxButton.YesNo, MessageBoxImage.Question);
if (result == MessageBoxResult.Yes) { /* ... */ }
```

All button sets (OK, OK/Cancel, Yes/No, Yes/No/Cancel, Retry/Cancel,
Abort/Retry/Ignore), icons with their system sounds, Enter = default
button, Esc = Cancel/No, initial focus on the default button,
Ctrl+C copies the text, long text grows then scrolls. Button labels
follow the app culture; `UiLanguage` overrides them per box. Plain
text is never interpreted.

| Event | Control | Fires when... | In XAML |
| --- | --- | --- | --- |
| `Search` | `SearchBoxCustom` | You press **Enter** in the bar. | `Search="MyMethod"` |
| `SearchIconClicked` | `SearchBoxCustom` | You **click on the magnifier**. Its own action, separate from `Search`: you attach whatever you want to it (e.g.: start the search). | `SearchIconClicked="MyMethod"` |
| `SuggestionChosen` | `SearchBoxCustom` | You **choose a suggestion** in the search bar (click or Enter). `e.Suggestion` = the chosen object. Doesn't fire `Search` by itself. | `SuggestionChosen="MyMethod"` |
| `ValueChanged` | `RatingCustom` | You **click on a star** (or arrows / code): the rating changes, with the old and new value. | `ValueChanged="MyMethod"` |
| `FilePicked` | `FilePickerCustom` | You pick a file in the dialog (click on “Open” / “Save”). `e.FilePath` gives the picked path directly (new in v56). Not raised if you cancel, not raised for a path typed by hand. | `FilePicked="MyMethod"` |
| `ColorChanged` | `ColorPickerCustom` | The chosen color **changes** (palette, sliders, Hex field, code or binding), with the old and new color. | `ColorChanged="MyMethod"` |
| `TimeChanged` | `TimePickerCustom` | The chosen time **changes** (picker arrows, keyboard input, up / down arrows in the field, or code), with the old and new time (`null` = no time). | `TimeChanged="MyMethod"` |
| `TagAdded` | `TagBoxCustom` | A tag is **added** (Enter / comma in the field, `TryAddTag`, or `Tags.Add` in code). `e.Tag` = the added tag. | `TagAdded="MyMethod"` |
| `TagRemoved` | `TagBoxCustom` | A tag is **removed** (X on the chip, Backspace on the empty field, or `Tags.Remove` in code). `e.Tag` = the removed tag. `Tags.Clear()` doesn't raise `TagRemoved` one by one. | `TagRemoved="MyMethod"` |
| `Click` | `ToastCustom` | You **click on the toast** (anywhere except on the X). The click closes the toast right after. | `Click="MyMethod"` |
| `Closed` | `ToastCustom` | The toast **disappears** (click on it, click on the X, end of `Duration`, or `IsOpen` set to false in code). | `Closed="MyMethod"` |
| `SuggestionSelected` | `AutoCompleteBoxCustom` | You **choose a suggestion** (click or Enter on the highlighted one). `e.Suggestion` = the chosen object. | `SuggestionSelected="MyMethod"` |
| `SelectionChanged` | `SegmentedControlCustom` | The chosen segment **changes** (click, arrows, code or list change), with the old and new choice (`e.RemovedItems[0]` / `e.AddedItems[0]`). | `SelectionChanged="MyMethod"` |
| `LowerValueChanged` | `RangeSliderCustom` | The lower bound **changes** (drag of the lower thumb, click on the track, keyboard, code or binding), with the old and new value (clamped between `Minimum` and `UpperValue`). | `LowerValueChanged="MyMethod"` |
| `UpperValueChanged` | `RangeSliderCustom` | The upper bound **changes** (drag of the upper thumb, click on the track, keyboard, code or binding), with the old and new value (clamped between `LowerValue` and `Maximum`). | `UpperValueChanged="MyMethod"` |
| `PageChanged` | `PaginationCustom` | You **click on a number or a navigation button** (or arrows / code): the page changes, with the old and new page. | `PageChanged="MyMethod"` |
| `TextChanged` | `RichTextBoxCustom` | The text **changes** (typing, paste, code or clear). | `TextChanged="MyMethod"` |
| `LinkClicked` | `RichTextBoxCustom` | A real hyperlink is **clicked** (new in v0.1.60). `e.Url` + `e.LinkText` carry the target and the displayed text; the library never navigates by itself — your handler decides (open a browser, route internally, ignore). Plain text that merely looks like a URL does not raise it. | `LinkClicked="MyMethod"` |
| `FilesDropped` | `FilePickerCustom` | Files are **dropped** on the field (new in v0.1.60, needs `AllowDrop="True"`). Raised *before* the path is set: `e.FilePaths` lists the dropped paths, `e.Handled = true` vetoes the drop — validate extensions/policy in your handler, the library filters nothing. | `FilesDropped="MyMethod"` |
| `SelectionChanged` | `RichTextBoxCustom` | The **selection or caret moves**. | `SelectionChanged="MyMethod"` |
| `ValueChanged` | `NumericUpDownCustom` | The value **changes** (typing, buttons, wheel, arrows, code or binding), with the old and new value (coerced between `Minimum` and `Maximum`). Negative values work when `Minimum` allows them. | `ValueChanged="MyMethod"` |
| `SelectionChanged` | `ComboBoxCustom` | The chosen item **changes** (click, code or binding), with `e.RemovedItems` / `e.AddedItems` — the standard `Selector` event. | `SelectionChanged="MyMethod"` |
| `DropDownOpened` / `DropDownClosed` | `ComboBoxCustom` | The dropdown list **opens / closes**. | `DropDownOpened="MyMethod"` |
| `SelectedDateChanged` | `DatePickerCustom` | The chosen date **changes** (calendar click, typing, code or binding), with the old and new date (`null` = no date). | `SelectedDateChanged="MyMethod"` |
| `DisplayDateChanged` | `DatePickerCustom` | The month shown by the calendar **changes** (navigation arrows, code). | `DisplayDateChanged="MyMethod"` |
| `CalendarOpened` / `CalendarClosed` | `DatePickerCustom` | The calendar **opens / closes**. | `CalendarOpened="MyMethod"` |
| `Expanded` / `Collapsed` | `ExpanderCustom` | The content **opens / closes** (header click or code) — the standard `Expander` events. | `Expanded="MyMethod"` |
| `PasswordChanged` | `PasswordBoxCustom` / `PasswordRevealCustom` | The password **changes** (typing, paste or code). The event carries no password: read `Password` in your handler. | `PasswordChanged="MyMethod"` |
| `IsPasswordRevealedChanged` | `PasswordRevealCustom` | The password becomes **visible / hidden** (eye click or code). | `IsPasswordRevealedChanged="MyMethod"` |
| `ValueChanged` | `ProgressBarCustom` / `CircularProgressBarCustom` | The value **changes** (code or binding), with the old and new value. | `ValueChanged="MyMethod"` |
| `SelectedFilePathChanged` | `FilePickerCustom` | The path **changes** (dialog pick, typing or code), with the old and new path. Unlike `FilePicked`, it also fires for a path typed by hand. | `SelectedFilePathChanged="MyMethod"` |
| `Opened` | `ToastCustom` | The toast **appears** (`IsOpen` set to true). | `Opened="MyMethod"` |
| `DragCompleted` | `SliderCustom` | You **release the thumb** after a drag — once, at the end of the gesture. Final value in `Value`; `e.Canceled` says if the drag was cancelled. Track clicks and keyboard don't raise it. | `DragCompleted="MyMethod"` |
| `DragCompleted` | `RangeSliderCustom` | You **release a thumb** after a drag — once. `e.Thumb` says which bound (`Lower` / `Upper`); final values in `LowerValue` / `UpperValue`. | `DragCompleted="MyMethod"` |
| `ColorConfirmed` | `ColorPickerCustom` | The Popup **closes with a choice** (swatch, sliders, Hex, outside click, clearing) — once. `e.OldColor`/`e.NewColor`, `e.OldIsEmpty`/`e.IsEmpty`. Escape cancels instead: the opening color is restored and no `ColorConfirmed` fires. | `ColorConfirmed="MyMethod"` |
| `DropDownOpened` / `DropDownClosed` | `ColorPickerCustom` / `TimePickerCustom` | The popup **opens / closes**. `DropDownClosed` is the “save once” moment. | `DropDownClosed="MyMethod"` |
| `TagsChanged` | `TagBoxCustom` | The tag list **changes** — add, remove, replace, move, or `Tags.Clear()` / whole-collection replacement (`Reset`). `e.Action`, `e.AddedTags`, `e.RemovedTags`. | `TagsChanged="MyMethod"` |
| `PasteRefused` | `RichTextBoxCustom` / `TextBoxCustom` / `SearchBoxCustom` / `AutoCompleteBoxCustom` / `ComboBoxCustom` | A paste or drop is **refused whole** by a library ceiling (new in v59): field capacity (`e.Reason = FieldCapacity` — the RichTextBox plain surfaces), size ceiling (`GlobalLimit`), or blocked/unreadable format (`FormatRefused`). Nothing is inserted. `e.AttemptedLength` / `e.Capacity` carry the numbers, `e.IsDragDrop` tells a drop from a paste. Fires exactly once per refused attempt — never for an accepted paste, a sanitized fallback, or native `MaxLength` truncation. Bubbles, so an ancestor can observe it. | `PasteRefused="MyMethod"` |

**Loading without the echoes (new in v56):** every event above that is raised from a value change can be held back while you load data — wrap the sets in a `SilentUpdate` scope (see [Silent loading](concepts.md#silent-loading-silentupdate)). Gesture events (`DragCompleted`, `ColorConfirmed`, `FilePicked`, `Search`, `Click`…) and WPF-inherited events are never suppressed.

**Observing values (new in v54):** every control that holds a value now raises a real event when it changes (keyboard, mouse, code or binding), so a project using only the library can react without polling. Bounded values (`NumericUpDownCustom.Value`, `RatingCustom.Value`, the `RangeSliderCustom` bounds, `PaginationCustom.CurrentPage`, `SliderCustom.Value`…) are *coerced* the RangeBase way: the effective value is clamped, but your TwoWay binding is never destroyed by the clamping, and internal gestures (clicks, drags, typing) always write back to your source. The library respects its properties (`Minimum`, `Maximum`, masks…) and imposes no showcase validation: negative numbers, for example, stay possible whenever `Minimum` allows them.

```csharp
// Enter: start the search.
private void Recherche_Search(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}

// Click on the magnifier: the same action, with the mouse.
private void Recherche_SearchIconClicked(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}
```

The magnifier shows a “hand” cursor when the mouse hovers it: you can see it's clickable.

---

---

[← Documentation index](../README.md) · [Project README](../README.md)
