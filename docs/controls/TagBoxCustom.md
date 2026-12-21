**[Français](../fr/controls/TagBoxCustom.md)** · English

# TagBoxCustom

A tag field (chips): you type a word, Enter or comma, and the word becomes a chip with an X to remove it. Backspace on the empty field removes the last tag. The field clears after each add (only if at least one tag was added). If you paste “flour, sugar, butter” then Enter, the comma splits: that's 3 tags at once. The field grows taller when the chips wrap onto several lines.

**Basic use**: you set `Watermark` (the help text), then you read `Tags` in code (`foreach (string tag in myTagBox.Tags)`) to save the tags — for example a document's categories, in a database. To react to each add / remove, listen to `TagAdded` / `TagRemoved` (`e.Tag` = the tag).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Tags` | `ObservableCollection<string>` | empty collection | The tags list (bindable both ways). You can add / remove in code, the chips rebuild themselves. Each control has its own collection. |
| `Watermark` | `string` | `""` | Help text when there are no tags and the field is empty. |
| `WatermarkColor` | `Brush` | gray `#FF808080` | The help text color (always a bit transparent, opacity 0.6). |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= BorderBrush) | Border when the field has focus. |
| `TagBackground` | `Brush` | `null` = light gray | The chips' background. |
| `TagForeground` | `Brush` | `null` = Foreground | The chips' text color (and their X). |
| `TagCornerRadius` | `CornerRadius` | `6` | The chips' rounded corners (6 by default — less round than the pill; 1000 = pill). |
| `TagSpacing` | `double` | `6` | Spacing between two chips (in px), and between the last chip and the field. |
| `AllowDuplicates` | `bool` | `False` | True = the same tag twice accepted. False = the duplicate is refused (the text stays in the field). Exact comparison (case-sensitive). |
| `MaxTags` | `int` | `0` | Maximum number of tags. 0 = unlimited. Beyond that, the tag is refused (the text stays in the field). Only applied by `TryAddTag` (keyboard): a direct `Tags.Add` in code bypasses the limit. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | same as `ScrollViewerCustom` | The scrollbar of the tag field — the same 12 properties as `ScrollViewerCustom` (thumb, track, hover, press, width, corners, opacity, arrows, track corners, arrow colors), same names and defaults. See [ScrollViewerCustom](ScrollViewerCustom.md) for the details. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for this list (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow around the field. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |
| `TagAdded` / `TagRemoved` | events | — | Fire when a tag is added / removed (keyboard, chip X, or `Tags.Add` / `Tags.Remove` in code), with `e.Tag`. |
| `TagsChanged` | event | — | Fires once per collection change (new in v56): `e.Action` (`Add` / `Remove` / `Replace` / `Move` / `Reset`), `e.AddedTags`, `e.RemovedTags`. Unlike `TagAdded`/`TagRemoved`, it also covers `Tags.Clear()` and replacing the whole `Tags` collection (`Reset`, with the removed tags listed) — the one event to listen to for “save the list now”. |

**No `ShowClearButton` (on purpose, RA4.5.a)**: each chip already has its own X; a global X would clear all tags at once. To clear everything in code: `myTagBox.Tags.Clear()`. **No `Text` / `InputText` property (on purpose)**: the text being typed is transient, it becomes a tag on Enter or comma; `Tags` is the only source of truth. **No `IsReadOnly` (on purpose)**: not asked for v37 — `IsEnabled = False` grays the control out for display only.

**Keyboard**: Enter or comma = adds the tag, Backspace on an empty field = removes the last tag. Focus goes to the input field when you click anywhere on the control (or with Tab). **Input veto parity**: if an ancestor marks `PreviewTextInput` as handled (the canonical WPF input veto, e.g. a numeric-only filter on the window), the comma does not commit a tag — exactly like a native `TextBox`, where the same veto keeps the character out (no `TextInput` is raised). The control deliberately does not listen with `handledEventsToo`: committing against your explicit veto would diverge from native behavior.

```xml
<TagBoxCustom Watermark="Add a tag..." />
<TagBoxCustom Watermark="Categories..." TagBackground="#FFD6EAF8" TagForeground="#FF1A5276" TagCornerRadius="6" TagAdded="MesTags_TagAdded" />
```

```csharp
// In code: add, remove, or read all the tags.
bool added = myTagBox.TryAddTag("C#"); // false if duplicate (AllowDuplicates = False) or MaxTags limit reached
myTagBox.Tags.Remove("WPF");
foreach (string tag in myTagBox.Tags) { /* save tag to the database... */ }

// React to each add / remove.
private void MesTags_TagAdded(object sender, TagEventArgs e)
{
    txtResultat.Text = "Added: " + e.Tag;
}
```

**Application case — a document's categories (RépertoireDeCode):** one `TagBoxCustom` replaces a ListBox + a TextBox + an “Add” button + a “Remove” button. You type the category, Enter, it's filed; the X removes. On save, you read `Tags` and record each category. See the showcase's `TagBoxCustom` page (“A document's categories” card).

---

[TimePickerCustom](TimePickerCustom.md) · [All controls](README.md) · [ToastCustom](ToastCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
