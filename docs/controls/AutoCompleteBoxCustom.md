**[Français](../fr/controls/AutoCompleteBoxCustom.md)** · English

# AutoCompleteBoxCustom

> **Hidden owner (v0.2.10)**: if the control becomes invisible (e.g. its page is hidden) while the suggestions list is open or the field has focus, the list closes and does **not** reopen by itself when the page is shown again and focus is restored — click, type, press Down, or set `IsDropDownOpen=true` to reopen. A mouse wheel outside the open popup and the field closes the list and scrolls the page (never a dead scroll).

An input field that suggests options as you type. It's a
`TextBox` (it inherits from it, like `SearchBoxCustom`) with a
suggestion list in a `Popup` below, filtered on each keystroke, case-
insensitive. Empty field = all suggestions (up to `MaxSuggestions`): you
see the choices from the focus. Up/Down arrows to navigate (the first
suggestion is highlighted right away), Enter to pick, Escape to close,
click a suggestion to pick it; Down when the list is closed
reopens it. The Popup follows the field when scrolling and closes on click elsewhere.
Picking a suggestion sets the `Text` (caret at the end) and raises
`SuggestionSelected` with the chosen object (`e.Suggestion`).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Text` | `string` | `""` | The field text (inherited from `TextBox`, bindable both ways). THE property to read to get the value. |
| `ItemsSource` | `IEnumerable` | `null` | The items list to suggest. Without it, no suggestions: the field is a normal `TextBox`. Set in code (`myField.ItemsSource = cities;`). |
| `DisplayMemberPath` | `string` | `null` (= `ToString()`) | The property to show for each item (e.g. `"Nom"`), when the list contains objects. Dotted paths work since v57 (`"Genre.Nom"`), and a getter that throws yields an empty text instead of crashing the filtering. |
| `FilterMode` | `AutoCompleteFilterMode` | `Contains` | How the text filters: `Contains` (the suggestion contains the text) or `StartsWith` (it starts with the text). |
| `MaxSuggestions` | `int` | `0` (= no limit) | The max number of suggestions shown. A negative number = no limit, like 0. |
| `IsDropDownOpen` | `bool` | `False` | Opens/closes the suggestions list (bindable, in code). |
| `MaxDropDownHeight` | `double` | `200` | The list's max height (beyond that, it scrolls). |
| `Watermark` | `string` | `"Tape pour chercher..."` | The help text when the field is empty. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |
| `CornerRadius` | `CornerRadius` | `10` | The field's and list's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus (kept while the list is open). |
| `SuggestionBackground` | `Brush` | White | A suggestion's background in the list. |
| `SuggestionForeground` | `Brush` | Black | A suggestion's text color. |
| `SelectedSuggestionBackground` | `Brush` | Cyan `#FF00D1FF` | The highlighted suggestion's background (arrows / mouse). |
| `SelectedSuggestionForeground` | `Brush` | Black | The highlighted suggestion's text color. |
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

**Event:** `SuggestionSelected` — fired when you pick a
suggestion (click or Enter). `e.Suggestion` = the selected object, as-is (not
just its text); the field's `Text` already holds its shown text.

**Events (new in v58):** `DropDownOpened` / `DropDownClosed` — fired when the
suggestions list opens and closes (the pair every other dropdown control
already had). They are value echoes: `SilentUpdate` suppresses them.

**No `SelectedItem` — on purpose** (RA4.5.a): the choice becomes the
field's `Text`; you get the selected object via `e.Suggestion`. No
`IsEditable` either (the field is always editable, it's a `TextBox`),
no `Search` event (Enter picks, it doesn't start a search —
to start a search on pick, you attach your action to
`SuggestionSelected`), and no clear button (X).

```xml
<AutoCompleteBoxCustom Watermark="Type a city..." Width="320" Height="42" />
<AutoCompleteBoxCustom x:Name="myCity" Watermark="Your city..." SuggestionSelected="MyCity_SuggestionSelected" />
```

**Get / set the value in code-behind:**

```csharp
myCity.ItemsSource = new[] { "Montréal", "Québec", "Laval" }; // the list (in code)
string text = myCity.Text;               // read the chosen text
myCity.Text = "Montréal";                  // write (the suggestions refilter)

private void MaVille_SuggestionSelected(object sender, SuggestionSelectedEventArgs e)
{
    object? city = e.Suggestion;          // the chosen object, as is
}
```

**Autocomplete in `SearchBoxCustom` (new in v37):** the same
properties (`ItemsSource`, `DisplayMemberPath`, `FilterMode`,
`MaxSuggestions`, `IsDropDownOpen`, `MaxDropDownHeight`,
`SuggestionBackground` / `SuggestionForeground` /
`SelectedSuggestionBackground` / `SelectedSuggestionForeground`) existent
on the search bar, with the `SuggestionChosen` event (same
arguments `SuggestionSelectedEventArgs`). Choosing a suggestion sets the
`Text` and raises `SuggestionChosen` — it does **not** start `Search` (Enter
outside the list) nor `SearchIconClicked` (magnifier) alone: it's up to the handler of
`SuggestionChosen` to start the search if you want it on choice. Without
`ItemsSource`, the bar behaves exactly as before v37.
```

---

[ToastCustom](ToastCustom.md) · [All controls](README.md) · [SegmentedControlCustom](SegmentedControlCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
