**[Français](../fr/controls/SegmentedControlCustom.md)** · English

# SegmentedControlCustom

Buttons stuck together, one active at a time: a filter (Day / Week /
Month, All / Active / Archived), a view choice, a size (S / M / L).
The active segment takes `SelectedBackground` (cyan by default), the others
keep `Background` (white by default). Click = selection, arrows /
Home / End on the keyboard. The segments share the width (or the
height, vertically) equally. The items come from `ItemsSource`
A segment can also hold an image: a `SegmentedItem` `{ Text, Image }` shows the image on the left and the text on the right (image only or text only, that works too) — size is set with `ImageSize` (20 by default), the image/text gap with `ImageSpacing` (8 by default).
(array, `List`, `ObservableCollection`…) or children written directly
in XAML (`Items`, e.g.: `<sys:String>Day</sys:String>` with
`xmlns:sys="clr-namespace:System;assembly=mscorlib"` on the window).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` (= `Items`) | The segments list (strings or objects). Changing the list rebuilds the segments; the selection is clamped to the new list (the segment at the clamped index becomes active). |
| `Items` | `ObservableCollection<object>` | (empty) | Segments written directly in XAML (control children). Ignored when `ItemsSource` is set. |
| `SelectedItem` | `object` | `null` (= none) | The chosen item (bindable both ways). Setting an item that's not in the list (once the items are known) leaves the selection unchanged — `SelectedItem` snaps back to the active segment, no event. Set before the items arrive (XAML), it is resolved when they do. |
| `SelectedIndex` | `int` | `0` (= first segment) | The chosen segment's index (0 = first, bindable both ways). **Default changed in v56**: the first segment is active at startup (before, `-1` = none until code set the index). Coerced to `[0, count-1]` whenever segments exist — setting `-1` or an oversized index gives the clamped segment, never “none”; `-1` only while the list is empty. A `SelectedIndex` written in XAML (read before the children) is kept pending and applied when the segments arrive, with a single `SelectionChanged`. The default 0 and the single startup `SelectionChanged` are confirmed behavior (v57): your handler learns the starting segment at load. Out-of-range indexes clamp here, where `ComboBoxCustom` clears — each control keeps its WPF precedent. |
| `DisplayMemberPath` | `string` | `null` (= `ToString()`) | The property to show for each item (base WPF property, like `ComboBoxCustom`). |
| `SelectedBackground` | `Brush` | `null` (= cyan `#FF00D1FF`) | The active segment's background. |
| `SelectedForeground` | `Brush` | `null` (= black) | The active segment's text. |
| `HoverBackground` | `Brush` | `null` (= no change) | A segment's background on hover (inactive segments only). |
| `Background` / `Foreground` | `Brush` | White / black | The background and text of NON-selected segments (properties inherited from `Control`). |
| `CornerRadius` | `CornerRadius` | `10` | The group's rounded corners — the OUTER corners only (inner corners stay square when segments are stuck together). With `SegmentSpacing` > 0, each segment gets the full `CornerRadius` back. |
| `SegmentSpacing` | `double` | `0` (= stuck) | The spacing between two segments, in px. At 0, a thin 1 px separator splits two segments. |
| `Orientation` | `Orientation` | `Horizontal` | The segments' direction: `Horizontal` (side by side) or `Vertical` (stacked). |
| `Padding` | `Thickness` | `12,6,12,6` | The inner margin of EACH segment (property inherited from `Control` — there's no own `SegmentPadding`). |
| `FontSize` | `double` | `12` (system) | The segments' text size (property inherited from `Control`). |
| `ImageSize` | `double` | `20` | The segments' image size, in px (square box, proportions kept). Only useful with `SegmentedItem`s that have an `Image`. |
| `ImageSpacing` | `double` | `8` | The gap between a segment's image and text, in px. Only useful with `SegmentedItem`s that have an image AND a text. |
| `SegmentedItem` | class (`DependencyObject`) | `Text` + `Image` | A segment with image and/or text: image on the left, text on the right (strings alone = text, as before). `Image` is an `ImageSource` (a path in XAML converts by itself). `DisplayMemberPath` doesn't apply to `SegmentedItem`. Since v56, `Text` and `Image` are **dependency properties**: `Text="{DynamicResource myKey}"` follows a language switch live, and both are bindable — segments no longer need to be rebuilt in code when the language changes. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | The glow around the whole group (on the background layer, the text stays sharp). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

**Event:** `SelectionChanged` — fired when the selection changes (click, keyboard, code or list change), with the old and new choice (`e.RemovedItems[0]` / `e.AddedItems[0]` — an empty list when there is none). It's the standard WPF event (the same as `ListBox` / `ComboBox`). Raised once per change (re-clicking the active segment raises nothing).

**Selection set before the items — on purpose:** in XAML, attributes are applied BEFORE the children, so `SelectedIndex="1"` or `SelectedItem="Week"` arrives when the list is still empty. The request isn't lost: it's kept and applied as soon as the items arrive. Likewise, `SelectedItem` set in code before `ItemsSource` is resolved when `ItemsSource` arrives.

**Translatable segments** (new in v56): declare `SegmentedItem`s as resources with `{DynamicResource}` texts and bind `ItemsSource` to them — a language switch retranslates the segments in place, no rebuild code:

```xml
<Window.Resources>
    <SegmentedItem x:Key="segDay" Text="{DynamicResource Day}" />
    <SegmentedItem x:Key="segWeek" Text="{DynamicResource Week}" />
</Window.Resources>
<SegmentedControlCustom>
    <SegmentedControlCustom.ItemsSource>
        <x:Array Type="{x:Type SegmentedItem}">
            <StaticResource ResourceKey="segDay" />
            <StaticResource ResourceKey="segWeek" />
        </x:Array>
    </SegmentedControlCustom.ItemsSource>
</SegmentedControlCustom>
```

**What the control deliberately does NOT have (RA4.5.a):** no `Watermark` (nothing to type); no `IsReadOnly` (the selection isn't an input — `IsEnabled="False"` is enough to freeze it); no `PressedBackground` (the click selects immediately, a “pressed” background would only show for an instant); no own `SegmentPadding` (the inherited `Padding` serves as each segment's inner margin); no `FocusedBorderBrush` (no field to outline on focus — the keyboard focus has no own visual for now, see open questions).

```xml
<SegmentedControlCustom SelectedIndex="1"
                        xmlns:sys="clr-namespace:System;assembly=mscorlib">
    <sys:String>Day</sys:String>
    <sys:String>Week</sys:String>
    <sys:String>Month</sys:String>
</SegmentedControlCustom>
<SegmentedControlCustom x:Name="seg" ItemsSource="{Binding Periodes}" SelectedItem="{Binding PeriodeChoisie}" SelectionChanged="Seg_SelectionChanged" />
```

**Get / set the value in code-behind:**

```csharp
int index = seg.SelectedIndex;            // lire
object? choix = seg.SelectedItem;         // lire
seg.SelectedIndex = 2;                    // write (the segments follow)
seg.SelectionChanged += (s, e) =>
{
    if (e.AddedItems.Count == 0) return;  // selection cleared
    string nouveau = (string)e.AddedItems[0];
};
```

**Use case — list filter:** a `SegmentedControlCustom` (All / Active / Archived) + a list below; in the `SelectionChanged` handler, you refilter the list by `(string)e.AddedItems[0]`. See the showcase's `SegmentedControlCustom` page (“List filter” card). **Use case — view change:** Day / Week / Month + a text (or a panel) below that changes with the choice. See the “Day / Week / Month filter” card.

---

[AutoCompleteBoxCustom](AutoCompleteBoxCustom.md) · [All controls](README.md) · [ScrollViewerCustom](ScrollViewerCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
