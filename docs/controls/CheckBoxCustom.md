**[Français](../fr/controls/CheckBoxCustom.md)** · English

# CheckBoxCustom

A checkbox. The checkmark adapts automatically to the box size.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `IsChecked` | `bool?` | `False` | Checked or not (base WPF property, bindable). The third state (`null`, indeterminate) shows a filled square in the box (since v59, like the native `CheckBox`) instead of looking unchecked; set `IsThreeState="True"` to let clicks cycle through it. |
| `CheckColor` | `Brush` | Black | The checkmark color (and the indeterminate square's fill). |
| `BoxSize` | `double` | `14` | The box size (side, in px). |
| `BoxSpacing` | `double` | `5` | The spacing between the box and the label. |
| `BorderHover` | `Brush` | Blue `#FF2997DE` | The box border color on hover. |
| `CornerRadius` | `CornerRadius` | `3` | The box's rounded corners. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<CheckBoxCustom Content="Remember me" IsChecked="True" CheckColor="Green" />
<CheckBoxCustom Content="Big box" BoxSize="28" BoxSpacing="20" />
```

---

[ButtonCustom](ButtonCustom.md) · [All controls](README.md) · [ToggleSwitchCustom](ToggleSwitchCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
