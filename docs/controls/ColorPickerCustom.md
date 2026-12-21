**[Français](../fr/controls/ColorPickerCustom.md)** · English

# ColorPickerCustom

A color picker. The field shows the selected color — a preview (rectangle) and its hex code — visible even when the Popup is closed. On click, a `Popup` opens (a floating window): a preset color palette (clickable), three R / G / B sliders (0-255, with their value) and a Hex field (`#RRGGBB`). The Popup follows the field when scrolling, closes on Escape / click elsewhere / preset color selection, and you can navigate with the keyboard from the opening (Down / Enter / Space to open, Escape to close).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `SelectedColor` | `Color` | Black | The chosen color (bindable both ways). Changing the value in code updates the sliders, the Hex field and the preview. |
| `PresetColors` | `ObservableCollection<Color>` | 16 colors | The predefined color palette (clickable in the Popup). You can add / remove colors in code, the palette rebuilds itself. Each picker has its own collection. |
| `IsDropDownOpen` | `bool` | `False` | Opens/closes the Popup (bindable, in code). |
| `AllowEmpty` | `bool` | `False` | Allows the “no color” state (new in v56). False = the previous behavior (there is always a color, `IsEmpty` stays false). True: a “No color” button appears in the Popup; picking it sets `IsEmpty` and the preview shows a crossed checkerboard. |
| `IsEmpty` | `bool` | `False` | True = no color is chosen (new in v56, TwoWay by default). It can only be true while `AllowEmpty` is true: setting `IsEmpty = True` with `AllowEmpty = False` is coerced back to false (no error, no impossible state), and switching `AllowEmpty` off clears the empty state. `SelectedColor` keeps the last chosen color during the empty state — picking a color again (swatch, slider, Hex, code) restores it and clears `IsEmpty`. |
| `UiLanguage` | `string` | `""` (= inherited `Language`) | Language of the control's own texts — the “No color” button, “Copy” / “Copied!”, the R / G / B slider letters (new in v57, same mechanism as `RichTextBoxCustom` and `FilePickerCustom`): a BCP 47 tag (`"fr-FR"`, `"en-US"`, `"de-DE"`, `"es-ES"`…). Texts are embedded in French, English, German and Spanish; any other language falls back to English. Empty follows the `Language` inherited from the window. The hex code itself is not localized. |
| `CornerRadius` | `CornerRadius` | `10` | The field's, Popup's and preview's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus (kept while the Popup is open). |
| `HexWatermark` | `string` | `"#RRGGBB"` | The Hex field's help text, in the Popup. It only appears when the Hex field is empty (when you clear its content to type a new code). |
| `HexWatermarkColor` | `Brush` | Gray `#FF808080` | The Hex help text color. |
| `DropdownBackground` | `Brush` | `null` (= white) | The dropdown background. |
| `DropdownBorderBrush` | `Brush` | `null` (= gray `#FFABADB3`) | The dropdown border color. |
| `DropdownBorderThickness` | `Thickness` | `1` | The dropdown border thickness. |
| `DropdownCornerRadius` | `CornerRadius?` | `null` (= the field's `CornerRadius`) | The dropdown's rounded corners. |
| `PresetSwatchSize` | `double` | `32` | The preset color swatches' size, in px (minimum 8). |
| `PresetSwatchSpacing` | `double` | `2` | The spacing between the preset color swatches, in px (minimum 0). |
| `PresetSwatchCornerRadius` | `CornerRadius` | `4` | The preset color swatches' rounded corners. |
| `PresetSwatchBorderBrush` | `Brush` | `null` (= gray `#FFABADB3`) | The preset color swatches' border color. |
| `PresetSwatchHoverBorderBrush` | `Brush` | `null` (= black) | The preset color swatches' border color on hover. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

**Events:** `ColorChanged` — fired when the color changes, wherever the change comes from (palette, slider, Hex field, code or binding). `e.OldColor` / `e.NewColor` give the old and new colors. Raised once per change. `ColorConfirmed` (new in v56) — fired **once, when the Popup closes with a choice**: `e.OldColor` / `e.NewColor` are the colors at opening and at closing, `e.OldIsEmpty` / `e.IsEmpty` the empty states (clearing the color counts as a choice). This is the “save once” event, where `ColorChanged` fires on every slider step. `DropDownOpened` / `DropDownClosed` (new in v56) — the Popup opens/closes, like the WPF `ComboBox`.

**Escape cancels** (behavior change in v56): pressing Escape in the Popup now **restores the color (and empty state) from when the Popup opened** and closes without `ColorConfirmed` — slider moves made in between are undone. Before v56, Escape closed the Popup but kept the in-between changes. Closing any other way (click outside, swatch pick, Enter in the Hex field) confirms. (Confirmed as the intended behavior in v57.)

**No `Watermark` on the main field — on purpose** (RA4.5.a): with `AllowEmpty` off the field always shows a color (preview + hex); with the empty state on, the crossed checkerboard preview *is* the “nothing chosen” signal. The Watermark is on the Popup's Hex field (`HexWatermark`).

```xml
<ColorPickerCustom SelectedColor="Red" Width="320" Height="42" />
<ColorPickerCustom x:Name="picker" SelectedColor="#FF00D1FF" ColorChanged="Picker_ColorChanged" />
<ColorPickerCustom AllowEmpty="True" IsEmpty="{Binding SansCouleur}" ColorConfirmed="Picker_ColorConfirmed" />
```

**Get the value in XAML** (another control's background follows the color — you need the converter, as a window resource):

```xml
<Window.Resources>
    <ColorToBrushConverter x:Key="CouleurVersPinceau" />
</Window.Resources>

<Border Background="{Binding SelectedColor, ElementName=picker, Converter={StaticResource CouleurVersPinceau}}" />
```

**Get / set the value in code-behind:**

```csharp
Color couleur = picker.SelectedColor;          // lire
picker.SelectedColor = Colors.Green;           // write (the sliders, the Hex and the preview follow)
picker.ColorChanged += (s, e) => { /* e.NewColor, e.OldColor */ };
string hex = ColorPickerCustom.ToHex(picker.SelectedColor); // "#RRGGBB"
```

**Custom preset palette** (in code, not in XAML):

```csharp
picker.PresetColors = new ObservableCollection<Color>
{
    Colors.Red, Colors.Green, Colors.Blue, Colors.Yellow
};
```

**Hex field:** you type `#RRGGBB` (or `RRGGBB`, or the short form `#RGB`), Enter or focus loss to validate. An invalid code is refused: the field takes back the current color, nothing is lost. Escape cancels the whole popup session: the opening color is restored (see above) and the Popup closes.

---

[FilePickerCustom](FilePickerCustom.md) · [All controls](README.md) · [TimePickerCustom](TimePickerCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
