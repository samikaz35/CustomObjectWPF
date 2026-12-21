**[Français](../fr/controls/NumericUpDownCustom.md)** · English

# NumericUpDownCustom

A number with +/− buttons, mouse wheel and arrows. Holding a button = repeat. An invalid number = back to the last value.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | The current value (bindable, TwoWay by default since v56 — buttons, wheel, arrows and typing all reach your source without `Mode=TwoWay`). Coerced between `Minimum` and `Maximum` the RangeBase way: the binding survives clamping, and negative values stay possible when `Minimum` allows them. Typed thousands separators are accepted at commit since v57 (`"1,000"` in en-US, `"1 000"` in fr-FR). |
| `Minimum` | `double` | `0` | The lower bound. |
| `Maximum` | `double` | `100` | The upper bound. |
| `Increment` | `double` | `1` | The step (+/−, wheel, arrows). |
| `Format` | `string` | `null` (= raw number) | The display format: `"0.00"` (2 decimals), `"C2"` (price), `"0' %'"` (percentage). Display only: when typing, you type the raw number. An invalid format no longer crashes the first display (v57): the raw number is shown instead. |
| `Symbols` | `StepSymbols` | `Triangles` | The +/− button symbols, like `Visibility` in WPF: predefined options, not free text. `Triangles` = `"▲"` / `"▼"` (default), `PlusMinus` = `"+"` / `"-"`, `Chevrons` = `"˄"` / `"˅"`, `Arrows` = `"↑"` / `"↓"`. |
| `Prefix` | `string` | `null` (nothing) | Text shown **before** the number (e.g.: `"$"`, `"≈"`). Display only: when typing, you just type the number. |
| `Suffix` | `string` | `null` (nothing) | Text shown **after** the number (e.g.: `"kg"`, `"%"`, `"€"`). Display only: when typing, you just type the number. |
| `ShowUpDownButtons` | `bool` | `True` | Are the + / − buttons visible? `False` = just the field (wheel and keyboard only). |
| `IsMouseWheelEnabled` | `bool` | `True` | Does the wheel change the value? `False` = the wheel is ignored (it scrolls the page instead of the number). |
| `ShowButtonsOnHover` | `bool` | `False` | The + / − buttons only appear when the mouse hovers the field (and disappear when it leaves). |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<NumericUpDownCustom Value="5" Minimum="0" Maximum="20" />
<NumericUpDownCustom Value="9.99" Minimum="0" Maximum="100" Increment="0.5" Format="C2" />
<NumericUpDownCustom Value="50" Minimum="0" Maximum="100" Increment="5" Format="0' %'" />
<NumericUpDownCustom Value="25" Minimum="0" Maximum="120" />
<NumericUpDownCustom Value="5" Symbols="PlusMinus" />
<NumericUpDownCustom Value="5" Symbols="Chevrons" />
```

---

[SearchBoxCustom](SearchBoxCustom.md) · [All controls](README.md) · [ComboBoxCustom](ComboBoxCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
