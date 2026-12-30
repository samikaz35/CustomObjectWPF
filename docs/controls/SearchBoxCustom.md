**[Français](../fr/controls/SearchBoxCustom.md)** · English

# SearchBoxCustom

> **Hidden owner (v0.2.9, completed v0.2.10)**: if the control becomes invisible (e.g. its page is hidden) while the suggestions list is open or the field has focus, the list closes and does **not** reopen by itself when the page is shown again and focus is restored — click, type, press Down, or set `IsDropDownOpen=true` to reopen. A mouse wheel outside the open popup and the field closes the list and scrolls the page (never a dead scroll).

A search bar: a magnifier on the left, an X to clear (it only appears when there's text), a Watermark, and two events.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Watermark` | `string` | `"Rechercher..."` | The help text when the bar is empty. |
| `SearchDelay` | `int` | `0` (immediate) | Debounce in milliseconds (new in v0.1.60, clamped 0–10 000): typing refilters only after this pause. Enter, the magnifier, choosing a suggestion and `TextChanged` are never delayed. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |
| `IconColor` | `Brush` | `null` (= `Foreground`) | The magnifier color. |
| `IconHoverColor` | `Brush` | `null` | The magnifier color on hover. |
| `ClearIconColor` | `Brush` | `null` (= `IconColor`, else `Foreground`) | The X color. |
| `ClearIconHoverColor` | `Brush` | `null` | The X color on hover. |
| `SearchIconHoverBackground` | `Brush` | `null` (= gray veil) | The background behind the magnifier on hover (it follows the bar's rounded corners). `Transparent` = no hover. |
| `ClearIconHoverBackground` | `Brush` | `null` (= gray veil) | The background behind the X on hover (it follows the bar's rounded corners). |
| `SearchIcon` | `ImageSource` | Magnifier (built-in) | Your own image instead of the magnifier (null = no icon). |
| `ClearIcon` | `ImageSource` | X (built-in) | Your own image instead of the X (null = no icon). |
| `CornerRadius` | `CornerRadius` | `10` | The bar's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the bar has focus. |
| `DropdownBackground` | `Brush` | `null` (= `SuggestionBackground`, white) | The dropdown frame background (the box around the list). |
| `DropdownBorderBrush` | `Brush` | `null` (= the field's `BorderBrush`, gray `#FFABADB3`) | The dropdown frame border color. |
| `DropdownBorderThickness` | `Thickness` | `1` | The dropdown frame border thickness. |
| `DropdownCornerRadius` | `CornerRadius?` | `null` (= the field's `CornerRadius`, `10`) | The dropdown frame's rounded corners. |
| `SuggestionHoverBackground` | `Brush` | Very light blue `#FFE5F1FB` | A suggestion's background when the mouse is over it. |
| `SuggestionHoverForeground` | `Brush` | Black | A suggestion's text color when the mouse is over it. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | same as `ScrollViewerCustom` | The scrollbar of the suggestions list — the same 12 properties as `ScrollViewerCustom` (thumb, track, hover, press, width, corners, opacity, arrows, track corners, arrow colors), same names and defaults. See [ScrollViewerCustom](ScrollViewerCustom.md) for the details. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for this list (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

The default icons are **black** (like the eyes): `IconColor` / `ClearIconColor` tint them. A custom image keeps its own colors (it's not tinted).

**Suggestion source cap (v59)**: materializing the suggestions source stops at **100 000 items** (same cap in `AutoCompleteBoxCustom`). A hostile or broken source whose enumerator never ends would otherwise freeze the UI thread forever; native WPF has no such cap, this is a deliberate safety bound. Legitimate sources of 100 000 items stay fully usable.

```xml
<SearchBoxCustom Watermark="Search for a document..." />
<SearchBoxCustom Text="test" IconColor="DarkBlue" ClearIconColor="Red" />
<SearchBoxCustom SearchIcon="Images/loupe.png" ClearIcon="Images/x.png" />
<SearchBoxCustom SearchIconHoverBackground="LightBlue" ClearIconHoverBackground="LightCoral" />
```

**Working search** (filter a list live):

```xml
<SearchBoxCustom x:Name="search" Watermark="Search for a document..." Search="Search_Search" />
<ListBox x:Name="resultats" />
```

```csharp
private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
{
    resultats.ItemsSource = _documents
        .Where(d => d.Contains(recherche.Text, StringComparison.OrdinalIgnoreCase))
        .ToList();
}

// Enter = Search event.
private void Recherche_Search(object sender, RoutedEventArgs e)
{
    MessageBox.Show($"Search started for “{recherche.Text}”.");
}
```

---

[PasswordRevealCustom](PasswordRevealCustom.md) · [All controls](README.md) · [NumericUpDownCustom](NumericUpDownCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
