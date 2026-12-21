**[Français](../fr/controls/RatingCustom.md)** · English

# RatingCustom

A star rating: click a star to pick the rating, hover to preview (HoverBrush). For reviews, polls, favorites. The stars are drawn in code (no image): they follow IconSize.

**Basic use**: you set `Maximum` (the number of stars) then you read or set `Value` in code (`myRating.Value = 4;` — the stars follow on their own). To get the rating when the user clicks, listen to `ValueChanged`.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | The current rating (bindable both ways). Coerced to 0–Maximum and rounded to the integer (or to 0.5 if `AllowHalfIcons`) the RangeBase way: the *effective* value is clamped but a TwoWay binding is never destroyed by clamping (new in v54). A NaN becomes 0. |
| `Maximum` | `int` | `5` | The star count (minimum 1). If `Maximum` drops below `Value`, `Value` is clamped. |
| `AllowHalfIcons` | `bool` | `False` | Allows half-icons: click on the left half of an icon = +0.5. |
| `IsReadOnly` | `bool` | `False` | Display only: no click, no hover preview, no keyboard. |
| `IconSize` | `double` | `24` | One icon's size, in px (width = height). |
| `IconSpacing` | `double` | `4` | The horizontal spacing between two icons, in px (no spacing after the last one). |
| `IconShape` | `RatingShape` | `Star` | The icon shape: `Star` (star), `Heart` (heart), `Circle` (circle), `Diamond` (diamond), `Chili` (chili), `Flame` (flame), `Lightning` (lightning). For something other than ranking (hearts for favorites, chilis for spice level). |
| `FilledBrush` | `Brush` | `null` = gold | The filled stars' color. |
| `EmptyBrush` | `Brush` | `null` = light gray | The empty stars' color. |
| `HoverBrush` | `Brush` | `null` = `FilledBrush`, else gold | The hover preview color. |
| `IconColor` | `Brush` | `null` | Tints the **filled** part of the icons (new in v58, same idea as `ButtonCustom.IconColor`): precedence is `FilledBrush` ?? `IconColor` ?? gold (hover: `HoverBrush` ?? `FilledBrush` ?? `IconColor` ?? gold). The empty part keeps `EmptyBrush`. On a partial icon (half star), only the filled fraction takes the tint. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | The glow around the stars. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |
| `ValueChanged` | event | — | Fires when `Value` changes (click, keyboard, or code), with the old and new value. |

**No `CornerRadius` (on purpose, RA4.5.a)**: this control has no rectangle to round (only stars). **No `Watermark` (RA4.5)**: there's no text to type. **No default `Foreground` / `Background`**: the stars have their own neutral fallbacks (gold / light gray) and the background stays transparent so the whole surface catches clicks. **`BorderBrush` = each icon's outline** (`null` by default = no outline), `BorderThickness` = its thickness (1 if `BorderBrush` is set but thickness is 0) — it follows the icon's shape, even a heart.

**Keyboard** (in addition to the mouse): right / up arrows = +1 (or +0.5 with `AllowHalfIcons`), left / down arrows = −1, Home = 0, End = `Maximum`. Blocked when `IsReadOnly`.

**Rounding — what your source sees** (verified in v56): `Value` is coerced — clamped to 0–`Maximum` and snapped (to the integer, or to 0.5 with `AllowHalfIcons`; 0.5 rounds up, so 4.5 becomes 5 without half-icons). The coerced value is the effective value everywhere: the stars show it, `ValueChanged` reports it, and a TwoWay-bound source is updated **to the displayed value**, never left holding a raw 4.5 the user can't see. Switching `AllowHalfIcons` from true to false re-snaps (3.5 becomes 4) and raises `ValueChanged` if the effective value moved.

```xml
<RatingCustom Value="3" Maximum="5" />
<RatingCustom Value="3.5" Maximum="5" AllowHalfIcons="True" />
<RatingCustom Value="4" IsReadOnly="True" />
<RatingCustom Value="4" FilledBrush="Orange" EmptyBrush="#FF777777" HoverBrush="Red" ValueChanged="MaNote_ValueChanged" />
<RatingCustom Value="4" IconShape="Heart" BorderBrush="Red" BorderThickness="2" />
<RatingCustom Value="3" IconShape="Chili" /> <!-- chili, flame: IconShape="Flame", lightning: IconShape="Lightning" -->
```

```csharp
// In code: set the rating, or get it.
maNote.Value = 4;
double note = maNote.Value;

// React when the user clicks a star.
private void MaNote_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
{
    txtResult.Text = Rating: " + e.NewValue;
}
```

---

[ExpanderCustom](ExpanderCustom.md) · [All controls](README.md) · [FilePickerCustom](FilePickerCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
