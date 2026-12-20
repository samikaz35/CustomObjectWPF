**[Français](../fr/controls/DividerCustom.md)** · English

## DividerCustom

A line to separate two areas, with text in the middle if needed
(“or” between two buttons, for example). WPF's default gray line
can't be customized: this one has its thickness, its color, its
style (solid / dashes / dots), its custom pattern (`LinePattern`) and its text.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Orientation` | `Orientation` | `Horizontal` | The line orientation: `Horizontal` (it crosses the width) or `Vertical` (it crosses the height). Defined here: WPF's `Separator` doesn't have one (verified at compile time). |
| `Thickness` | `double` | `1` | The line thickness, in px. A NaN becomes 1 again, a negative value is brought back to 0 (invisible line). |
| `LineBrush` | `Brush` | `null` = gray `#FFABADB3` | The line color. |
| `LineStyle` | `DividerLineStyle` | `Solid` | The line style: `Solid` (solid), `Dashed` (dashes: 4 px of line, 2 px of gap), `Dotted` (dots: dots with diameter = the line thickness). |
| `LinePattern` | `string` | `null` (= `LineStyle`) | A custom dash pattern, as text: `"4,2"` = 4 px dash, 2 px gap. Numbers separated by a comma, a space or a semicolon (a dot for decimals: `"4.5,2"`). When set, it wins over `LineStyle`. An unreadable pattern is ignored, nothing crashes. |
| `Text` | `string` | `null` | The text in the middle of the line (e.g.: “or”). `null` (or empty) = no text, just the line. |
| `TextForeground` | `Brush` | `null` = `Foreground` | The text color. |
| `TextSpacing` | `double` | NaN (= automatic, `8`) | The spacing between the text and the line ends, in px, in the line's direction. The text chip's inner margin is automatic (8 px in the line's direction, 2 px in the other). Negative = 0. |
| `CornerRadius` | `CornerRadius?` | `null` | The text chip's rounded corners (`0` = rectangular, `1000` = pill; `null` = `0`). No effect when `Text` is empty. **Breaking v0.1.83**: `TextCornerRadius` was removed (duplicate) — migrate `TextCornerRadius="x"` to `CornerRadius="x"`. |
| `TextBackground` | `Brush` | `null` (= `Background`, white) | The text chip's background. `null` + `Background` null = transparent: the line passes behind the text. |
| `Spacing` | `Thickness` | `8` everywhere | The margin around the divider. Uniform on purpose: the same value works in both orientations. |
| `Background` | `Brush` | `White` | The text chip background fallback when `TextBackground` is null (white by default). Only visible when `Text` is set. On a dark window, set `Background` to the panel color behind, or the chip stays white. |
| `Foreground` | `Brush` | `Black` (set at creation) | The default text color (`TextForeground` null = `Foreground`). Set with `SetValue` (RA5.4): an attribute in XAML wins, but a `Style` `Setter` can't override it. |

**No `Neon` (on purpose, RA4.5.a)**: a 1 px line has no
need for glow, and an effect on the line would blur the text.
**`CornerRadius` (v58)**: rounds the text chip (the only
rectangle here); the line itself stays a line. **No `Watermark` (RA4.5)**: there's no
text to type. **No hover or focus**: the control doesn't
take focus and doesn't react to any input (it's the `Separator` base).
**No `Badge` (since v53, P5)**: a badge makes no sense on a separator — the 6 `Badge*` properties were removed.
**`BorderBrush` / `BorderThickness` (inherited)**: since
v58 the line follows them when the dedicated settings are
unset — `LineBrush` ?? `BorderBrush` for the color, and
`BorderThickness` for the thickness when `Thickness` is left
at its default. **The text inherits `FontSize` /
`FontFamily` / `FontWeight`** from the control: `FontSize="16"` enlarges
the “or”.

**Vertically**, the divider stretches over the height you give it
(e.g.: `Height="60"`, or the height of a horizontal `StackPanel`).
In a vertical `StackPanel`, a vertical divider has no
height to take: it collapses (same behavior as the `Separator`
of WPF) — you have to give it a height or put it in a `Grid`.

```xml
<custom:DividerCustom />
<custom:DividerCustom Text="or" />
<custom:DividerCustom LineStyle="Dashed" Thickness="2" LineBrush="Red" />
<custom:DividerCustom Orientation="Vertical" Text="or" />
<custom:DividerCustom Text="or" Background="#FF333333" TextForeground="White" />
```

```csharp
// In code: set the text, or remove it.
myDivider.Text = "or";
myDivider.Text = null; // just the line
```

---

[PaginationCustom](PaginationCustom.md) · [All controls](README.md) · [RichTextBoxCustom](RichTextBoxCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
