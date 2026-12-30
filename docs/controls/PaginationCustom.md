**[Français](../fr/controls/PaginationCustom.md)** · English

# PaginationCustom

> **Size (v0.2.9)**: by default the control takes the natural width of its buttons (it does not stretch across its card/cell); set `HorizontalAlignment="Stretch"` or an explicit `Width`/`Height` to size it yourself — the background then follows the posed size. Active page/navigation buttons show a hand cursor; disabled buttons, the ellipsis and the background keep the arrow.

Page navigation: numbers + Previous / Next (+ First / Last in
option). To browse a long list (e.g.: 87 documents over 10 pages)
without reloading the whole list — the `PageChanged` event reloads
just the requested page. The “ … ” appear when there are too many pages
for `MaxVisiblePages`: the first and last pages stay visible,
with a number window around the current page.

**Basic use**: you set `TotalPages` (the page count) then you
read or set `CurrentPage` in code (`myPagination.CurrentPage = 3;` — the
buttons follow on their own). To reload the page when the user
click, listen to `PageChanged`.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `CurrentPage` | `int` | `1` | The current page (1 = first page, bindable both ways). Clamped between 1 and `TotalPages`. Page counts near `int.MaxValue` no longer overflow the page-window math (v57). |
| `TotalPages` | `int` | `10` | The total page count (minimum 0: 0 = no button shown, 1 = just the number “1”). If `TotalPages` drops below `CurrentPage`, `CurrentPage` is clamped. |
| `ShowFirstLastButtons` | `bool` | `True` | Shows the First («) and Last (») buttons. |
| `ShowPreviousNextButtons` | `bool` | `True` | Shows the Previous («) and Next (») buttons. |
| `MaxVisiblePages` | `int` | `5` | The max number of page numbers shown (the “ … ” don't count). A value under 3 is brought back to 3. |
| `SelectedBackground` | `Brush` | `null` = cyan `#FF00D1FF` | The selected page's background color. |
| `SelectedForeground` | `Brush` | `null` = black | The selected page's text color. |
| `CornerRadius` | `CornerRadius` | `6` | The page buttons' (and bar frame's) rounded corners. |
| `ButtonSpacing` | `double` | `4` | The horizontal spacing between two buttons, in px (no spacing after the last one). |
| `PageButtonWidth` | `double` | `32` | The page buttons' minimum width, in px (a 3-digit number widens). NaN = 32, negative = 0. |
| `PageButtonHeight` | `double` | `32` | The page buttons' height, in px. NaN or zero / negative = 32. |
| `PageButtonBackground` | `Brush` | `null` (= `Background`, white) | The unselected page buttons' background (numbers and navigation). The selected page uses `SelectedBackground`. |
| `PageButtonForeground` | `Brush` | `null` (= `Foreground`, black) | The unselected page buttons' text. The selected page uses `SelectedForeground`. |
| `PageButtonBorderBrush` | `Brush` | `null` (= `BorderBrush`, `#FFABADB3`) | The page buttons' border. The “ … ” button stays borderless. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / cyan `#FF00D1FF` | The glow around the pages bar. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |
| `PageChanged` | event | — | Fires when `CurrentPage` changes (click, keyboard, or code), with the old and new page. |

**The “ … ”**: `TotalPages = 10`, `MaxVisiblePages = 5`, page 5 gives
`1 … 4 5 6 … 10`. Page 1 donne `1 2 3 4 … 10`, page 10 donne `1 … 7 8 9 10`
(no “ … ” between two consecutive numbers: the window widens
instead). The “ … ” are disabled buttons, just a visual marker.
Previous / First are disabled on page 1, Next / Last on the
last page.

**No `Watermark` (on purpose, RA4.5.a)**: there's no text to type.
**No `HoverBackground` / `PressedBackground` (on purpose)**: the page
selected (cyan + black text) is already the visual feedback, a colored hover
would only blur the reading. **No `FocusedBorderBrush`**: it's not
an input field.

**Keyboard** (when the control or one of its buttons has focus): left
/ up arrows = page − 1, right / down arrows = page + 1, Home = 1,
End = `TotalPages`. Blocked when the control is disabled.

```xml
<PaginationCustom CurrentPage="1" TotalPages="10" />
<PaginationCustom CurrentPage="5" TotalPages="10" MaxVisiblePages="5" />
<PaginationCustom CurrentPage="3" TotalPages="10" ShowFirstLastButtons="False" />
<PaginationCustom CurrentPage="3" TotalPages="10" SelectedBackground="Violet" SelectedForeground="White" PageChanged="MaPagination_PageChanged" />
```

```csharp
// In code: set the page, or get it.
maPagination.CurrentPage = 3;
int page = maPagination.CurrentPage;

// Reload just the requested page when the user clicks.
private void MaPagination_PageChanged(object sender, RoutedPropertyChangedEventArgs<int> e)
{
    ChargerPage(e.NewValue);
}
```

---

[RangeSliderCustom](RangeSliderCustom.md) · [All controls](README.md) · [DividerCustom](DividerCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
