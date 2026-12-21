**[Français](../fr/controls/CircularProgressBarCustom.md)** · English

# CircularProgressBarCustom

A progress ring: a circular track + a fill arc + an optional percentage in the center. For downloads, loading, goals — when a bar isn't enough and you want a round indicator.

**Basic use**: you set `Maximum` (the value worth 100%, e.g.: the file's total size) then you update `Value` in code (`myRing.Value = 75;`) — the arc fills on its own. For a download: `Maximum` = the total size in bytes, `Value` = the bytes received. `Value` is bindable both ways (TwoWay by default): a `Slider` can drive the ring by binding, or by `ValueChanged` in code-behind.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | The current value (bindable, TwoWay). Coerced between `Minimum` and `Maximum` since v57 (NaN becomes `Minimum`), like `ProgressBarCustom`: the value you read back is the effective one. |
| `Minimum` | `double` | `0` | The lower bound. |
| `Maximum` | `double` | `100` | The upper bound (the value worth 100 %). If `Maximum` = `Minimum`, the ring is empty (no division by zero). |
| `TrackBrush` | `Brush` | `#FF555555` → gray `#FF555555` | The track color (the background circle). |
| `FillBrush` | `Brush` | `#FF00D1FF` → cyan `#FF00D1FF` | The fill arc color. |
| `RingThickness` | `double` | `8` | The ring thickness, in px. |
| `StartAngle` | `double` | `-90` (at the top) | The arc's start angle, in degrees, clockwise. `0` = right, `90` = down. |
| `ShowPercentage` | `bool` | `True` | Shows the percentage in the ring center (rounded to the integer: “42 %”). |
| `IsIndeterminate` | `bool` | `False` | Loading mode: a spinning arc, no % (the `Value` is ignored). For a load whose duration is unknown. Same animation as `ButtonCustom.IsLoading` (redone in v34, the old Storyboard didn't spin). |
| `PercentageForeground` | `Brush` | `null` | The percentage text color. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | The glow (on the track, the text stays sharp). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

**Size**: 120x120 by default. The ring adapts to the control size — set `Width` / `Height` in XAML to change (base WPF properties). The center text follows `FontSize` (inherited): for a big ring, set `FontSize="24"` for example.

**No `CornerRadius`**: a ring has no corners — the property doesn't exist on this control, on purpose (note in the `.cs`, RA4.5.a). **No `Watermark`** either: a help text makes no sense on a progress indicator (RA4.5).

```xml
<CircularProgressBarCustom Value="42" Maximum="100" ShowPercentage="True" />
<CircularProgressBarCustom Value="30" Maximum="50" FillBrush="Green" TrackBrush="#FFDDDDDD" RingThickness="16" />
<CircularProgressBarCustom Value="75" ShowPercentage="False" Width="180" Height="180" FontSize="24" />
```

---

[ProgressBarCustom](ProgressBarCustom.md) · [All controls](README.md) · [DatePickerCustom](DatePickerCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
