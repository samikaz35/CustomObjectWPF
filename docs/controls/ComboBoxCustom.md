**[Français](../fr/controls/ComboBoxCustom.md)** · English

# ComboBoxCustom

A dropdown list. The list is a `Popup` (a floating window): it follows the field when scrolling, closes on Enter / Escape / click elsewhere, and you can navigate with arrows from the opening. The field text is bound to the control's `Foreground` (black by default), and **when you hover an already selected item in the list, its selection stays** (like for the ListBox).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` | The choices list. |
| `SelectedItem` | `object` | `null` | The chosen item (bindable, TwoWay by default since v56 — before, the doc promised it but the binding silently stayed OneWay). Setting an item that is not in the list keeps it as the choice with `SelectedIndex = -1` (WPF precedent): if the item arrives later, the index syncs itself. Replacing `ItemsSource` with a list that no longer contains it clears the selection instead. |
| `SelectedIndex` | `int` | `-1` (nothing chosen) | The chosen item's position in `ItemsSource` (0 = first), TwoWay by default (new in v56). Setting a valid index chooses that item; `-1` or an out-of-range index clears the selection. The index always counts the **full** `ItemsSource` — the editable-mode filter never shifts it. |
| `SelectedValue` | `object` | `null` | The chosen item's value, extracted by `SelectedValuePath` (e.g. a category `Id`), TwoWay by default (new in v56). Reading: the path's value on `SelectedItem` (the item itself if the path is empty, `null` if nothing is chosen). Writing: the first item whose path value equals the set value becomes the choice; no match (or `null`) clears the selection. The comparison is a strict `Equals`: an `int` id does not match the string `"3"` — bind an `int` to an `int`. |
| `SelectedValuePath` | `string` | `""` (the item itself) | The property path that gives `SelectedValue` for each item (new in v56): simple (`"Id"`), dotted (`"Genre.Id"`) or with an indexer (`"Extra[note]"`) — public properties and `string`/`int` indexers, null-safe (a missing link gives `null`, no crash). Changing the path recomputes `SelectedValue` without changing the selection. |
| `DisplayMemberPath` | `string` | `null` | The property to show when the choices are objects (e.g.: `"Nom"`). |
| `Watermark` | `string` | `"Choisir..."` | The text when nothing is chosen. `Placeholder` is a synced alias (same value, both names work). |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The Watermark color. `PlaceholderColor` is a synced alias. |
| `MaxDropDownHeight` | `double` | `200` | The list's max height (it scrolls beyond). |
| `IsDropDownOpen` | `bool` | `False` | Opens/closes the list (bindable, in code). |
| `IsEditable` | `bool` | `False` | The field is editable: you can type in it to filter the list (the text filters the choices, case-insensitive). The `Watermark` shows in gray in the field while it's empty (watermark) — the field is empty when nothing is chosen, the `Watermark` is never written there as text. The arrow always unrolls the full list. |
| `Text` | `string` | `""` | The field's text (new in v58, TwoWay by default): the selected item's display text, or what the user typed in editable mode. Setting it updates the field; typing updates it. |
| `SelectedItemBackground` | `Brush` | Cyan `#FF00D1FF` | The chosen item's background in the list. |
| `SelectedItemForeground` | `Brush` | Black | The chosen item's text in the list. |
| `SelectedItemBorderBrush` | `Brush` | Cyan `#FF00D1FF` | The chosen item's border in the list. |
| `CornerRadius` | `CornerRadius` | `10` | The field **and** list frame's rounded corners — rows follow this radius too (no more rectangle inside the rectangle). |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus (kept while the list is open). |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | same as `ScrollViewerCustom` | The scrollbar of the dropdown list — the same 12 properties as `ScrollViewerCustom` (thumb, track, hover, press, width, corners, opacity, arrows, track corners, arrow colors), same names and defaults. See [ScrollViewerCustom](ScrollViewerCustom.md) for the details. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for this list (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `ExposeItemsToAutomationWhenClosed` | `bool` | `True` | Are the items exposed to accessibility clients (UIA) while the list is closed? `True` (default, current behavior): one virtual item peer per visible choice, closed or open, like the native `Selector` — a screen reader can browse and pick without opening. `False` (opt-in for very large lists): no item peer is exposed while closed (only the edit field in editable mode); opening exposes every item as usual, closing removes them again. Under a real accessibility client, every source/selection change on a closed list makes the client re-read all item peers (~0.11 ms per item measured: 100,000 items ≈ 11 s per change); with `False` that cost drops to near zero and is only paid on opening. Selection (keyboard, closed wheel, code, binding), the `Value`, `Selection`, `ExpandCollapse` and `ItemContainer` patterns (`FindItemByProperty` still searches on explicit client request), and item peers a client already holds all keep working while closed. Toggling the property while closed notifies clients (the tree is re-read); toggling while open takes effect on closing. Set `False` before a huge `ItemsSource` to skip the first walk; switching back to `True` while closed re-exposes everything at once (the client's re-read is paid once). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<ComboBoxCustom ItemsSource="{Binding Categories}" SelectedItem="{Binding CategorieChoisie}" DisplayMemberPath="Nom" Watermark="Choose a category..." />
<ComboBoxCustom x:Name="combo" Watermark="Choose..." IsDropDownOpen="True" />
<ComboBoxCustom ItemsSource="{Binding Genres}" DisplayMemberPath="Nom" SelectedValuePath="Id" SelectedValue="{Binding GenreId}" />
```

**Accessibility (UIA)**: with the list closed, the control exposes one virtual item peer per visible choice (like the native `Selector`), so a screen reader can browse and pick without opening the list. Enumerating those peers is O(n) in the number of choices — inherent to the UIA tree shape, same as native WPF — but the visible-index set is cached (recomputed only when items or filter change) and `PositionInSet` / `SizeOfSet` are O(1) reads, so reading every item's position stays linear overall, not quadratic. For very large lists, `ExposeItemsToAutomationWhenClosed = False` (opt-in, default `True` = the behavior above) exposes no item peer while closed — the per-change client re-read of every item disappears — and restores the full exposure on opening; selection, keyboard and the `Value`/`Selection`/`ItemContainer` patterns are unaffected.

**Selection, kept in sync three ways**: `SelectedItem`, `SelectedIndex` and `SelectedValue` always agree (one central synchronization, new in v56) — set any of the three, by click, code or binding, and the other two follow. Requests made before the items exist (XAML attribute order) are kept pending and applied when `ItemsSource` arrives. An `ObservableCollection` is watched: adding the chosen item syncs its index, removing it clears the selection. The editable filter no longer destroys the selection while you type. Since v57, `SelectionChanged` fires on **index** changes, duplicates included: moving from the first `"a"` to the second `"a"` raises the event (the WPF `Selector` precedent). Out-of-list sets keep each control's WPF precedent (confirmed in v57): an out-of-range `SelectedIndex`/`SelectedValue` clears the ComboBox selection (a directly-set `SelectedItem` is kept pending, see above), while `SegmentedControlCustom` clamps to the nearest segment.

**With objects** (the shown text comes from the `Nom` property):

```csharp
public record Categorie(string Nom);
combo.ItemsSource = new List<Categorie> { new("Documents"), new("Images"), new("Code") };
```

```xml
<ComboBoxCustom x:Name="combo" DisplayMemberPath="Nom" />
```

---

---

[NumericUpDownCustom](NumericUpDownCustom.md) · [All controls](README.md) · [RadioButtonCustom](RadioButtonCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
