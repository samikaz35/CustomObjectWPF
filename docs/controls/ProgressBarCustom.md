**[Français](../fr/controls/ProgressBarCustom.md)** · English

# ProgressBarCustom

A progress bar: a track + a fill + an optional centered percentage. For downloads, loading, goals.

**Basic use**: you set `Maximum` (the value worth 100%, e.g.: the file's total size) then you update `Value` in code (`myBar.Value = 75;`) — the bar fills on its own. For a download: `Maximum` = the total size in bytes, `Value` = the bytes received.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | The current value (bindable, TwoWay by default since v56 — this control is a `Control`, not a `RangeBase`, so the flag had to be added explicitly). The value is **coerced** between `Minimum` and `Maximum` since v57 (NaN becomes `Minimum`): reading `Value` back gives the effective value — set 150 with `Maximum` 100 and you read 100 — and a TwoWay source receives the effective value too. |
| `Minimum` | `double` | `0` | The lower bound. |
| `Maximum` | `double` | `100` | The upper bound (the value worth 100 %). If `Maximum` = `Minimum`, the bar is empty. |
| `TrackBrush` | `Brush` | `#FF555555` | The track color (the background). |
| `FillBrush` | `Brush` | Cyan `#FF00D1FF` | The fill color. |
| `CornerRadius` | `CornerRadius` | `6` (rectangle, slightly rounded corners) | The bar's rounded corners (track + fill). `0` = sharp rectangle, `1000` = pill (the old default). |
| `ShowPercentage` | `bool` | `False` | Shows the percentage in the bar center (rounded to the integer: “42 %”). |
| `IsIndeterminate` | `bool` | `False` | Loading mode (new in v56, back from v32 — it was removed in v38): an animated block slides back and forth along the track, no % (`Value` is ignored visually). For a load whose duration is unknown. Same name and behavior as `CircularProgressBarCustom.IsIndeterminate` and WPF's `ProgressBar`. The animation stops when the control is unloaded. |
| `PercentageForeground` | `Brush` | `null` | The percentage text color. |
| `BarHeight` | `double` | `18` | The bar height, in px. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<ProgressBarCustom Value="42" Maximum="100" ShowPercentage="True" Width="300" />
<ProgressBarCustom Value="30" Maximum="50" FillBrush="Green" TrackBrush="#FFDDDDDD" />
```

---

[RadioButtonCustom](RadioButtonCustom.md) · [All controls](README.md) · [CircularProgressBarCustom](CircularProgressBarCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
