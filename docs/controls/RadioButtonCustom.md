**[Français](../fr/controls/RadioButtonCustom.md)** · English

# RadioButtonCustom

A radio button: a circle + a label. One choice possible in a group: radios sharing the same `GroupName` (property inherited from `RadioButton`) uncheck each other.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `GroupName` | `string` | `""` | The group name (base WPF property). Radios in the same group exclude each other. |
| `IsChecked` | `bool?` | `False` | Checked or not (base WPF property, bindable). The indeterminate state (`null`) shows the center dot, exactly like the native `RadioButton` (since v59) — so indeterminate and checked look alike, as in base WPF. |
| `CheckColor` | `Brush` | Black | The dot color in the circle center when checked. |
| `BoxSize` | `double` | `16` | The circle size, in px. The center dot grows with it (half of `BoxSize`: 8 px for 16, 12 px for 24). |
| `BoxSpacing` | `double` | `5` | The space between the circle and the text, in px. |
| `BorderHover` | `Brush` | `#FF2997DE` | The circle border color on hover. |
| `HoverBackground` | `Brush` | `null` (= `Background`) | The circle background on hover. `null` = the circle keeps its `Background`. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<RadioButtonCustom Content="Small" GroupName="Size" IsChecked="True" />
<RadioButtonCustom Content="Medium" GroupName="Size" />
<RadioButtonCustom Content="Large" GroupName="Size" />
```

---

[ComboBoxCustom](ComboBoxCustom.md) · [All controls](README.md) · [ProgressBarCustom](ProgressBarCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
