**[Français](../fr/controls/SliderCustom.md)** · English

# SliderCustom

A slider (track + thumb). The value, minimum and maximum are the base properties of WPF's `Slider` (`Value`, `Minimum`, `Maximum`, `SmallChange`, `LargeChange`).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | The current value (WPF base, bindable). |
| `Minimum` / `Maximum` | `double` | `0` / `100` | The bounds (WPF base). |
| `TrackBrush` | `Brush` | Dark gray `#FF555555` | The track color. |
| `ThumbBrush` | `Brush` | Cyan `#FF00D1FF` | The thumb color. |
| `TrackHeight` | `double` | `6` | The track thickness (in px). |
| `ThumbSize` | `double` | `18` | The thumb size. |
| `TrackCornerRadius` | `CornerRadius` | `1000` (pill) | The track shape: `0` = rectangle, big value = pill. |
| `ThumbCornerRadius` | `CornerRadius` | `1000` (round) | The thumb shape: `0` = square, big value = round. |
| `CornerRadius` | `CornerRadius?` | `null` | One radius for track AND thumb (new in v58): when set, it wins over `TrackCornerRadius` / `ThumbCornerRadius`; `null` = the two fine settings rule. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |
| `ValueTooltip` | `bool` | `False` | Shows a bubble with the value while dragging the thumb (drag only). The bubble is centered above the thumb (repositioned on each move). |
| `ValueTooltipFormat` | `string` | `"0.##"` | The value format in the bubble (e.g.: `"0.0"`, `"0 %"`). `"0.##"` = 2 decimals max, so no mega-float shows while dragging. `null` = the value as-is. An invalid format is ignored. |
| `ValueTooltipBackground` | `Brush` | very dark gray `#FF333333` | The bubble background. |
| `ValueTooltipForeground` | `Brush` | white | The bubble text color. |
| `DragCompleted` | event | — | Fires **once, when you release the thumb** after a drag (new in v56) — the event to save/filter once at the end of the gesture instead of reacting to every intermediate `ValueChanged`. Args are WPF's `DragCompletedEventArgs` (`e.Canceled`, total movement); the final value is in `Value`. A click on the thumb without moving also fires it (movement 0, like WPF's `Thumb`); a track click and the keyboard arrows do **not** (listen to `ValueChanged` for those). It is a gesture event: `SilentUpdate` never suppresses it. |

**NaN-safe snapping (v57)**: the value-snapping math guards NaN — a NaN `Value` or `TickFrequency="Infinity"` no longer leaves the thumb position NaN.

**Track click (v59)**: clicking the track honors the base `IsMoveToPointEnabled` property, like the native `Slider`. By default (`False`) the value steps by `LargeChange` toward the clicked point (snapping to the next tick when `IsSnapToTickEnabled` is on); with `IsMoveToPointEnabled="True"` it jumps straight to the clicked point. `IsDirectionReversed` and right-to-left flow are honored in both modes.

**TwoWay coercion (v59)**: setting `Value` outside the bounds writes the clamped effective value back to a TwoWay source — even when the effective value doesn't change (setting 150 while already at 100 re-sends 100). The native `Slider` keeps the out-of-range value in the source; `SliderCustom` aligns with the library's other range controls (`ProgressBarCustom`, `NumericUpDownCustom`, `RangeSliderCustom`, `RatingCustom`, `PaginationCustom`). `ValueChanged` still only carries effective values.

```xml
<SliderCustom Value="30" Minimum="0" Maximum="100" Width="320" />
<SliderCustom Value="8" Minimum="0" Maximum="10" TrackBrush="DarkBlue" ThumbBrush="Red" />
```

---

[CardCustom](CardCustom.md) · [All controls](README.md) · [ListBoxCustom](ListBoxCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
