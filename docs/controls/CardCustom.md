**[Français](../fr/controls/CardCustom.md)** · English

# CardCustom

A card: a panel with an optional title and any content (text, image, button, list...). Useful to structure sections.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Title` | `string` | `""` (no title) | The card title. Empty = no title shown. |
| `TitleForeground` | `Brush` | `null` | The title color. |
| `TitleFontSize` | `double` | `14` | The title size. |
| `TitleFontWeight` | `FontWeight` | `SemiBold` | The title weight (`Normal`, `SemiBold`, `Bold`...). |
| `HeaderBackground` | `Brush` | `null` (no band) | The band color behind the title. `null` = no band, the title sits on the card background. The band follows the card's rounded corners (`CornerRadius`). |
| `CornerRadius` | `CornerRadius` | `0` (square) | The card's rounded corners. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<CardCustom Title="Settings" CornerRadius="10" Width="320">
    <StackPanel>
        <TextBlock Text="Card content..." />
        <ButtonCustom Content="Save" />
    </StackPanel>
</CardCustom>
```

---

[ToggleSwitchCustom](ToggleSwitchCustom.md) · [All controls](README.md) · [SliderCustom](SliderCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
