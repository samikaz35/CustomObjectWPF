**[Français](../fr/controls/RangeSliderCustom.md)** · English

# RangeSliderCustom

A two-thumb slider to pick a RANGE (min / max): you drag
each thumb, or you click on the track — it's the closest thumb
that jumps there. For a price range, an age bracket, a
temperature range… The `SliderCustom` (one value) doesn't do that.

**The order rule:** `LowerValue` is always `<= UpperValue`. When you
drag a thumb onto the other, it's BLOCKED at the other thumb: it doesn't
pass it, it doesn't swap it — the left thumb stays the lower
low, the right one stays the upper bound. Setting `LowerValue` above
`UpperValue` in code / XAML brings it back to `UpperValue` (and the reverse for
`UpperValue`). When both thumbs overlap, the upper one is
on top for the mouse; the lower one stays movable by keyboard (it's the
active thumb by default) or by a track click (at equal distance,
it's the low one that moves).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Minimum` | `double` | `0` | The smallest possible value. If `Minimum` rises above `Maximum`, `Maximum` is raised to `Minimum`. Non-finite bounds are bounded since v57: `Minimum="Infinity"` can no longer break the Lower ≤ Upper invariant. |
| `Maximum` | `double` | `100` | The largest possible value. If `Maximum` drops below `Minimum`, it's raised to `Minimum`. |
| `LowerValue` | `double` | `0` | The range's lower bound (bindable both ways). Clamped to `Minimum`–`UpperValue`; a NaN becomes `Minimum`. |
| `UpperValue` | `double` | `100` | The range's upper bound (bindable both ways). Clamped to `LowerValue`–`Maximum`; a NaN becomes `Maximum`. |
| `FillBrush` | `Brush` | `#FF00D1FF` = cyan `#FF00D1FF` | The color of the range between the two thumbs. |
| `TrackBrush` | `Brush` | `#FF555555` = gray `#FF555555` | The track color (the whole bar). |
| `ThumbBrush` | `Brush` | `#FF00D1FF` = cyan `#FF00D1FF` | The color of both thumbs (the same for both). |
| `ThumbSize` | `double` | `18` | The thumbs' diameter, in px. |
| `Orientation` | `Orientation` | `Horizontal` | The slider direction: `Horizontal` (default) or `Vertical` (0 at the bottom, 100 at the top). |
| `CornerRadius` | `CornerRadius` | `1000` | The track's, range's and thumbs' rounded corners. `0` = sharp corners, `1000` = pill (default, like the `SliderCustom` track). |
| `ShowValuesLabel` | `bool` | `False` | Always shows both values below the slider (“20 – 80”), updated as you drag the thumbs. |
| `SmallChange` | `double` | `1` | The arrow-key step on the active thumb (new in v54). Same name and default as `RangeBase.SmallChange`. A negative step reverses the arrows, `0` freezes them; NaN / infinity falls back to `1`. |
| `LargeChange` | `double` | `10` | The PageUp / PageDown step on the active thumb (new in v54). Same name and default as `RangeBase.LargeChange`. NaN / infinity falls back to `10`. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | The glow around the track. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

**Events:** `LowerValueChanged` and `UpperValueChanged` — fired when
the bound changes (drag, click on the track, keyboard, or code), with the old
and the new value (clamped). `DragCompleted` (new in v56) — fired **once,
when a thumb is released** after a drag: `e.Thumb` (`RangeThumb.Lower` /
`RangeThumb.Upper`) says which bound was released, `e.Canceled` whether the
drag was cancelled; the final values are in `LowerValue` / `UpperValue`. The
event to filter/save once at the end of the gesture. Track clicks and the
keyboard don't raise it (listen to `LowerValueChanged` / `UpperValueChanged`
for those), and `SilentUpdate` never suppresses it. See also the “Events”
table.

**No `Watermark` (on purpose, RA4.5.a)**: there's no text to type.
**No `TrackHeight`**: the track stays 6 px like the `SliderCustom`
(on purpose, same silhouette). **`ValueTooltip`** (value bubble) — like `SliderCustom`: a bubble above each thumb while dragging, `ValueTooltipFormat` for the format, `ValueTooltipBackground` / `ValueTooltipForeground` for its colors; `ValueTooltipCombined` shows a single “20 – 80” bubble instead of two. **No `Background`
white set** (like the `SliderCustom`): the background stays transparent, the part
visible is the track.

**Keyboard** (in addition to the mouse): both thumbs are tab stops since v59 — Tab reaches the lower thumb, then the upper one, and the focused thumb becomes the active one (a focus halo shows which). Right / up arrows = +`SmallChange`
(1 by default), left / down arrows = −`SmallChange`, PgUp / PgDn =
±`LargeChange` (10 by default), Home / End = bounds — on the active
thumb, i.e. the focused one, or the last dragged or clicked (the lower one by default). Track clicks and drags focus the thumb they move. Blocked when `IsEnabled` is false. In right-to-left flow the rendering, clicks, drags and arrow keys all mirror together (value grows right-to-left, like the native `Slider`).

```xml
<RangeSliderCustom LowerValue="20" UpperValue="80" />
<RangeSliderCustom Minimum="0" Maximum="500" LowerValue="20" UpperValue="80" />
<RangeSliderCustom Minimum="0" Maximum="120" LowerValue="18" UpperValue="65" />
<RangeSliderCustom LowerValue="20" UpperValue="80" SmallChange="5" LargeChange="25" />
<RangeSliderCustom LowerValue="20" UpperValue="80" FillBrush="Orange" TrackBrush="DarkBlue" ThumbBrush="Red" LowerValueChanged="MonSlider_LowerValueChanged" UpperValueChanged="MonSlider_UpperValueChanged" />
```

```csharp
// In code: read or set the range.
double bas = mySlider.LowerValue;
double haut = mySlider.UpperValue;
mySlider.LowerValue = 10;
mySlider.UpperValue = 90;

// React when the user moves a thumb.
private void MonSlider_LowerValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
{
    txtResult.Text = Range: " + e.NewValue + " – " + mySlider.UpperValue;
}
```

---

[ScrollViewerCustom](ScrollViewerCustom.md) · [All controls](README.md) · [PaginationCustom](PaginationCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
