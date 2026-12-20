**[Français](../fr/controls/ScrollViewerCustom.md)** · English

## ScrollViewerCustom

A scroll area whose scrollbar is fully customizable: you wrap
any content (text, list, images) and the bar is driven by properties.
The scrolling itself (keyboard, `ScrollTo*`, `CanContentScroll`) comes from the
WPF `ScrollViewer`; the mouse wheel is handled by the control itself (since v53: it scrolls its own content even when an ancestor swallowed the wheel in tunnel, and lets nested scrollable controls scroll first). `ListBoxCustom`, `ComboBoxCustom`, `AutoCompleteBoxCustom`, `SearchBoxCustom` and `TagBoxCustom`
expose the same 12 properties for their internal lists.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `ScrollBarThumbBrush` | `Brush` | Light gray `#FFC8C8C8` | The thumb color (the part you grab). `null` = this same gray. |
| `ScrollBarTrackBrush` | `Brush` | Very light gray `#FFF0F0F0` | The track color (the bar background). `null` = this same gray. It's also the color of the small square in the bottom-right corner when both bars are visible. |
| `ScrollBarHoverBrush` | `Brush` | Medium gray `#FFA8A8A8` | The thumb color when the mouse hovers it. `null` = this same gray. |
| `ScrollBarPressedBrush` | `Brush` | Dark gray `#FF808080` | The thumb color when you grab it (during the drag). `null` = this same gray. |
| `ScrollBarWidth` | `double` | `12` | The vertical bar width (and horizontal bar height), in px. NaN, negative or under 4 px = brought back to 12. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration: while true, the wheel scrolls this viewer only when it can still move in that direction, and the page behind takes the relay otherwise. `False` = no tunnel interception; the native `ScrollViewer` wheel behavior applies. See contract 17. |
| `ScrollBarCornerRadius` | `CornerRadius` | `6` | The thumb's rounded corners. `0` = rectangular thumb. |
| `ScrollBarOpacity` | `double` | `1` | The bar opacity (0 = invisible, 1 = opaque). At 0, the bar is invisible but still clickable: to hide it completely, `VerticalScrollBarVisibility` / `HorizontalScrollBarVisibility` = `Hidden`. |
| `ShowArrowButtons` | `bool` | `False` | Arrows at both ends of the bar (top / bottom, left / right) to scroll line by line, like the classic WPF scrollbar. The arrows take the thumb color. |
| `CornerRadius` | `CornerRadius?` | `null` | The frame's rounded corners (new in v58): the root border follows it, the content is clipped round, and the scrollbar corners follow it too (an explicit `ScrollBarCornerRadius` / `ScrollBarTrackCornerRadius` still wins). |
| `ScrollBarTrackCornerRadius` | `CornerRadius` | `6` (= `ScrollBarCornerRadius`) | The track's rounded corners (the background the thumb slides on). `6` by default, like the thumb: the track no longer sticks out of a rounded dropdown frame. `0` = square track. |
| `ScrollBarArrowBackground` | `Brush` | `null` (= transparent) | The arrow buttons' background (when `ShowArrowButtons` is true). `null` = transparent: the arrows float on the track. |
| `ScrollBarArrowHoverBackground` | `Brush` | `null` (= `ScrollBarArrowBackground`) | The arrow buttons' background on hover. `null` = keeps `ScrollBarArrowBackground`. |
| `ScrollBarArrowForeground` | `Brush` | `null` (= `ScrollBarThumbBrush`) | The arrow triangles' color. `null` = follows `ScrollBarThumbBrush`. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](../concepts.md#the-badge)). |

**Inherited properties (not redefined):** `VerticalScrollBarVisibility` /
`HorizontalScrollBarVisibility` (`Auto` / `Visible` / `Hidden` / `Disabled`) —
they drive when the bar appears; `Content`, `CanContentScroll`, `Padding`,
`Background`, `BorderBrush`, `BorderThickness`.

```xml
<custom:ScrollViewerCustom Height="150" ScrollBarThumbBrush="Cyan"
             ScrollBarTrackBrush="#FFE8E8E8" ScrollBarWidth="10"
             ScrollBarCornerRadius="5">
    <StackPanel>
        <!-- Contenu long... -->
    </StackPanel>
</custom:ScrollViewerCustom>
```

**No `CornerRadius` or `Neon` on this control — on purpose** (RA4.5.a):
it's a scroll wrapper, not a frame — the rounded frame belongs to the
container around it (e.g.: a `CardCustom` or a `Border`), and a glow on the zone
scrolling would blur the content. No `Watermark` either: there's no
text to type. No imposed background: `Background` stays transparent by default
(the background comes from the container).

**Implementation detail:** the `Track`'s three parts (`DecreaseRepeatButton`,
`IncreaseRepeatButton`, `Thumb`) are CLR properties, not
`DependencyProperties` — they can't be set in a code-built template,
so they're created and wired at each bar's `Loaded`. The
thumb has a minimum size of 20 px to stay grabbable when the content is
very long.

---

[SegmentedControlCustom](SegmentedControlCustom.md) · [All controls](README.md) · [RangeSliderCustom](RangeSliderCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
