**[Français](../fr/controls/ToggleSwitchCustom.md)** · English

# ToggleSwitchCustom

An on/off switch. The thumb slides from one side to the other.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `IsChecked` | `bool?` | `False` | On or off (base WPF property, bindable). |
| `InvertOnOff` | `bool` | `False` | Rotates the whole switch 180° without changing `IsChecked` (reworked in v58 — before, it swapped the looks): the ON side keeps its color, images and content, but the thumb goes to the left and the label/badge move to the left too, text upright. `IsChecked`, events and binding are untouched. |
| `OnBrush` | `Brush` | Cyan `#FF00D1FF` | The track color when on. |
| `OffBrush` | `Brush` | Dark gray `#FF555555` | The track color when off. |
| `ThumbBrush` | `Brush` | White | The thumb color (the circle). |
| `OnTrackImage` | `ImageSource` | `null` (= `OnBrush`) | The track image when on (replaces the color). |
| `OffTrackImage` | `ImageSource` | `null` (= `OffBrush`) | The track image when off. |
| `OnThumbImage` | `ImageSource` | `null` (= `ThumbBrush`) | The thumb image when on. |
| `OffThumbImage` | `ImageSource` | `null` (= `ThumbBrush`) | The thumb image when off. |
| `OnContent` | `object` | `null` (= `Content`) | The text on the right when on (e.g.: “On”). |
| `OffContent` | `object` | `null` (= `Content`) | The text on the right when off (e.g.: “Off”). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<ToggleSwitchCustom IsChecked="True" OnBrush="Green" OffBrush="Red" ThumbBrush="Yellow" />
```

**Day / night images** (day when off, night when on): the 4 images together. The track image is clipped by the pill shape, the thumb's by the circle.

```xml
<ToggleSwitchCustom OffTrackImage="Images/jour.png" OnTrackImage="Images/nuit.png" OffThumbImage="Images/soleil.png" OnThumbImage="Images/lune.png" />
```

You can set only part of them: just the track images (the thumb stays white), or just the thumb's (the track keeps its colors). A `null` image = the color for that state.

---

[CheckBoxCustom](CheckBoxCustom.md) · [All controls](README.md) · [CardCustom](CardCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
