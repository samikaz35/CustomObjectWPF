**[Français](../fr/controls/TabControlCustom.md)** · English

## TabControlCustom

Tabs: a tab bar + a content area. It's a real WPF `TabControl` underneath (all behavior is inherited: `Items`, `SelectedIndex` / `SelectedItem`, `SelectionChanged`, keyboard/arrows) — only the style is redone.

**How it works**: you add tabs in XAML with `<TabItem Header="...">...</TabItem>`. The selected tab shows, the others are hidden. To change tabs in code: `SelectedIndex = 1;` (0 = the first) or `SelectedItem = monOnglet;`. `TabPosition` puts the bar on top (`Top`, default), at the bottom (`Bottom`), on the left (`Left`) or on the right (`Right`) — on the left and right, the tabs are vertical. Tab headers are guarded against hostile header objects (a throwing `ToString()` cannot crash layout); setting a `HeaderTemplate` on an explicit `TabItem` — in XAML or dynamically in code — makes the template win cleanly, with no Data-binding trace in your Visual Studio output (the guarded selector is withdrawn before the template reaches the header presenter, and restored when the template is removed).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `TabPosition` | `TabPosition` | `Top` | The tab bar position: `Top` / `Bottom` / `Left` / `Right` (like `Visibility`: predefined options). |
| `TabCornerRadius` | `CornerRadius` | `8` | The tabs' and content area's rounded corners. |
| `SelectedTabBackground` | `Brush` | Cyan `#FF00D1FF` | The selected tab's background. |
| `SelectedTabForeground` | `Brush` | Black | The selected tab's text. |
| `UnselectedTabBackground` | `Brush` | `#FF2D2D2D` | The unselected tabs' background. |
| `UnselectedTabForeground` | `Brush` | White | The unselected tabs' text. |
| `TabBorderBrush` | `Brush` | `#FF404040` | The tabs' border. |
| `ContentBackground` | `Brush` | White | The content area's background. |
| `ContentBorderBrush` | `Brush` | `#FF404040` | The content area's border. |
| `TabPadding` | `Thickness` | `12,6` | Each tab's inner margin. |
| `TabFontSize` | `double` | `14` | The tabs' text size. |
| `TabFontWeight` | `FontWeight` | `Normal` | The tabs' text weight (`Normal`, `Bold`, `SemiBold`…). |
| `TabHeight` | `double` | `32` | The tabs' height, in px. Tabs are no longer cut off. |
| `TabBackground` | `Brush` | `null` (transparent) | The tab bar background. `null` is really transparent since v58 (before, a white fallback painted behind the tabs). |
| `CornerRadius` | `CornerRadius?` | `null` | One radius for the outer corners (new in v58): when set, it wins over `TabCornerRadius` for the outer frame; `null` = `TabCornerRadius` rules. |
| `TabSpacing` | `double` | `4` | The space between two tabs, in px, **in the bar's direction**: left and right of each tab in `Top` / `Bottom`, top and bottom in `Left` / `Right` (the tab size isn't touched, they're no longer cut off). |
| `SelectedTabBorderBrush` | `Brush` | `null` (= `TabBorderBrush`) | The selected tab's border. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow (on the content area, not on the tabs). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<custom:TabControlCustom TabPosition="Top" SelectedTabBackground="#FF00D1FF">
    <TabItem Header="Home">
        <TextBlock Text="Welcome to the home page." />
    </TabItem>
    <TabItem Header="Settings">
        <TextBlock Text="Here, the settings." />
    </TabItem>
</custom:TabControlCustom>
```

---

[DatePickerCustom](DatePickerCustom.md) · [All controls](README.md) · [ExpanderCustom](ExpanderCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
