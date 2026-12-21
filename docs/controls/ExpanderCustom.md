**[Français](../fr/controls/ExpanderCustom.md)** · English

# ExpanderCustom

A collapsible section: a clickable header (title + ▸ / ▾ arrow) and content that expands / collapses. For settings, details, advanced sections.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Header` | `object` | `null` | The header title (text or content). |
| `HeaderTemplate` / `HeaderTemplateSelector` / `HeaderStringFormat` | `DataTemplate` / `DataTemplateSelector` / `string` | `null` | Template, selector and string format for a non-text `Header` (native `HeaderedContentControl` parity, settled 2026-12-06). |
| `HeaderBackground` | `Brush` | `null` (transparent) | The header band color. |
| `HeaderForeground` | `Brush` | `null` | The header text color. |
| `HeaderHoverBackground` | `Brush` | `null` (= light gray veil) | The header band color while the mouse hovers it (new in v56). `null` keeps the previous light veil — the default look doesn't change; a set color replaces the veil exactly. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`, then `HeaderForeground`) | The header's keyboard-focus border color (new in v56). The header is now focusable: Tab reaches it, Enter/Space expands/collapses like the WPF `Expander`, and the focus ring shows for keyboard focus only (not on mouse click). |
| `HeaderFontSize` | `double` | `14` | The header text size. |
| `HeaderFontWeight` | `FontWeight` | `SemiBold` | The header text weight. |
| `IsExpanded` | `bool` | `False` | Expanded or collapsed (bindable, two-way). Read and change in code. |
| `ExpandDirection` | `ExpandDirection` | `Down` | The expand direction: `Down` (content opens under the header) or `Up` (above). |
| `ArrowColor` | `Brush` | `null` | The arrow color (▸ / ▾ / ▴). |
| `ContentPadding` | `Thickness` | `0,8,0,0` | The margin around the expanded content. |
| `CornerRadius` | `CornerRadius` | `10` | The section's rounded corners. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<ExpanderCustom Header="Details" IsExpanded="True">
    <TextBlock Text="The hidden content." />
</ExpanderCustom>
```

---

[TabControlCustom](TabControlCustom.md) · [All controls](README.md) · [RatingCustom](RatingCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
