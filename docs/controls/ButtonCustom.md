**[Français](../fr/controls/ButtonCustom.md)** · English

# ButtonCustom

A button. It stays “held” even if the mouse slides off the button afterwards (the pressed background follows the click, not just the hover).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `CornerRadius` | `CornerRadius` | `15` | The button's rounded corners. |
| `HoverBackground` | `Brush` | `null` (= `Background`) | The background when the mouse hovers over it. |
| `PressedBackground` | `Brush` | `null` (= `Background`) | The background when clicked. |
| `Icon` | `ImageSource` | `null` (no icon) | An image to the left of the text. |
| `IconWidth` | `double` | `20` | The icon size, width and height (square). |
| `IconSpacing` | `double` | `5` | The spacing between the icon and the text. The icon+text group stays centered in the button. |
| `IconPosition` | `IconPosition` | `Left` | The icon position: `Left` (left of the text) or `Right` (right of the text). The icon is at `IconSpacing` from the text, the text stays centered. |
| `IconColor` | `Brush` | `null` (original icon) | The icon color (tint). It only works if the icon is **monochrome** (one color, like the black magnifier): a color image shows as-is, with no tint. |
| `Padding` | `Thickness` | `12,4,12,4` | The space between the button's edge and its content (new in v54 — before, `Padding` was silently ignored). The text stays centered in the remaining area, the icon offset is added on top. |
| `MinHeight` | `double` | `32` | The button's minimum height (new in v54 — before, a button with no `Height` was squeezed to about 18 px). Set `MinHeight="0"` to get the old freedom back. |
| `IsLoading` | `bool` | `False` | When true, the content is replaced by a spinning arc, and the click is ignored while loading (`IsEnabled` is never forced, and the pressed visual still shows while you hold the button). You set it back to `False` when the action is done. See [IsLoading in action](#buttoncustom). |
| `IsSelected` | `bool` | `False` | The “selected” state, for chips / filters / homemade tabs (new in v56). Bound TwoWay by default. **Controlled by your application**: the button never toggles itself on click — your `Click` handler (or your binding) sets `IsSelected` on the active chip and clears it on the others. No new event: `Click` + the property are enough. |
| `SelectedBackground` | `Brush` | `null` (= cyan `#FF00D1FF`) | The background while `IsSelected` is true. `null` = the library's selection cyan (same as a selected list row). |
| `SelectedForeground` | `Brush` | `null` (= black) | The text (and monochrome icon tint) while selected. Black reads on the default cyan; if you set a dark `SelectedBackground`, set this too. |
| `SelectedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border while selected. |
| `LoadingColor` | `Brush` | `null` (= `Foreground`) | The spinning arc color (the loading “logo”). By default, it's the text color. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow (see [The Neon](../concepts.md#the-neon)). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<ButtonCustom Content="Validate" Width="140" Height="42" CornerRadius="10" />
<ButtonCustom Content="Search" Icon="Images/loupe.png" IconWidth="24" Height="42" />
<ButtonCustom Content="Delete" HoverBackground="DarkBlue" PressedBackground="DarkRed" />
```

**Filter chips** (new in v56): one `ButtonCustom` per filter, `IsSelected` bound to your view-model — the active chip takes the selection colors, the click just moves the state:

```xml
<ButtonCustom Content="All" IsSelected="{Binding FiltreTous}" Click="Filtre_Click" />
<ButtonCustom Content="Active" IsSelected="{Binding FiltreActifs}" Click="Filtre_Click" />
```

---

[All controls](README.md) · [CheckBoxCustom](CheckBoxCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
