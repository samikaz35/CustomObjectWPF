**[Français](../fr/controls/ListBoxCustom.md)** · English

# ListBoxCustom

A list. The selection is styled, and rows can hold anything (text, or even cards).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` | The items list (WPF base). |
| `SelectedItem` | `object` | `null` | The chosen item (WPF base, bindable). |
| `CornerRadius` | `CornerRadius` | `10` | The list's rounded corners. |
| `ItemCornerRadius` | `CornerRadius` | `8` | Each row's rounded corners. |
| `SelectedItemBackground` | `Brush` | Cyan `#FF00D1FF` | The chosen row's background. |
| `SelectedItemForeground` | `Brush` | Black | The chosen row's text. |
| `SelectedItemBorderBrush` | `Brush` | Cyan `#FF00D1FF` | The chosen row's border. |
| `EmptyText` | `string` | `""` (nothing) | The text shown in the center when the list is empty (e.g.: “No items”). Empty = nothing shows. |
| `EmptyContent` | `object` | `null` (nothing) | Rich empty state (new in v0.1.60): any content (text, panel, button…) shown centered when the list is empty. Wins over `EmptyText` when non-null; detached as soon as items arrive. Optional — `null` (default) shows nothing extra. |
| `EmptyContentTemplate` | `DataTemplate` | `null` | Template for `EmptyContent` when it is data rather than a visual. |
| `ItemBadgeTextPath` | `string` | `null` (no per-row badge) | The property path on **each item** that gives its row badge text (new in v56) — every row shows its own badge (same look as the control badge), bound to that path on the row's data. `null` value = no badge on that row; anything else = the text (an empty or whitespace-only path means no per-row badge at all — fixed in v58, it used to show the item's `ToString`) (a number shows as-is — use `null`, not `0`, to hide a counter). Nested paths work (`"Badge.Texte"`). Brushes and corner come from the control's `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` / `BadgePosition`. An invalid path just leaves the badges hidden. Limit: the per-row badges live in the default row template — replacing `ItemContainerStyle` with your own removes them. |
| `ItemHoverBackground` | `Brush` | `null` (= light blue `#FFE5F1FB`) | The row background while the mouse hovers it (new in v58). `null` keeps the historical light blue; set it per theme (e.g. `{DynamicResource ThemeSurface}`) for dark windows. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | same as `ScrollViewerCustom` | The scrollbar of the list — the same 12 properties as `ScrollViewerCustom` (thumb, track, hover, press, width, corners, opacity, arrows, track corners, arrow colors), same names and defaults. See [ScrollViewerCustom](ScrollViewerCustom.md) for the details. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for this list (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

Hovering a row shows a very light blue background and the text turns **black** (readable on the light background, even if the list text is white, like the navigation). **When you hover an already selected row, its selection stays** (its background and text): hover never hides the selection, so white text on a dark blue background stays readable.

```xml
<ListBoxCustom Width="320" Height="180" SelectedItem="Code">
    <ListBoxItem>Documents</ListBoxItem>
    <ListBoxItem>Images</ListBoxItem>
    <ListBoxItem>Code</ListBoxItem>
</ListBoxCustom>
```

**Cards in the list** (good to know): rows can hold `CardCustom` — a row's content can be anything, and `SelectedItem` gives you the selected object directly.

```xml
<ListBoxCustom Width="320">
    <ListBoxItem><CardCustom Title="Rapport.docx" CornerRadius="8" /></ListBoxItem>
    <ListBoxItem><CardCustom Title="Budget.xlsx" CornerRadius="8" /></ListBoxItem>
</ListBoxCustom>
```

---

[SliderCustom](SliderCustom.md) · [All controls](README.md) · [TextBoxCustom](TextBoxCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
