**[Français](../fr/controls/FilePickerCustom.md)** · English

# FilePickerCustom

A field showing a file path + a “Browse…” button opening the Windows dialog. If you cancel the dialog, nothing changes. The selected path is in `SelectedFilePath` (readable and changeable in code, bindable), and the `FilePicked` event fires when a file is picked.

| Property | Type | Default | What it does |
|---|---|---|---|
| `SelectedFilePath` | `string` | `""` | The chosen file's full path. TwoWay: readable, editable in code, bindable. `null` is brought back to `""`. |
| `AllowDrop` | `bool` | `False` | Drag-and-drop (new in v0.1.60): `True` lets the user drop files on the field; the first dropped path becomes `SelectedFilePath`. Refused in Save mode. |
| `IsFileDragOver` | `bool` | read-only | `True` while files are dragged over the field (style it via `FocusedBorderBrush`). |
| `Filter` | `string` | `null` (= localized “all files”) | The dialog filter, in Windows format (`"Name\|*.ext\|Name\|*.ext"`). `null` (default since v56) = the localized all-files filter for `UiLanguage` (`"All files\|*.*"`, `"Tous les fichiers\|*.*"`…), resolved when the dialog opens; an explicit value always wins. A malformed `Filter` no longer crashes the dialog (v57): it falls back to the localized all-files filter. |
| `DialogTitle` | `string` | `null` (= localized title) | Title shown at the top of the Windows window when you click “Browse…” (the dialog's title bar). `null` = localized (`"Choose a file"`, `"Choisir un fichier"`…); empty = a dialog without title. |
| `Mode` | `FilePickerMode` | `Open` | `Open` = OpenFileDialog (pick an existing file), `Save` = SaveFileDialog (“Save as...”). |
| `DefaultExt` | `string` | `null` | Extension suggested in Save mode (e.g.: `"json"` — with or without the dot). If the typed name has no extension, Windows adds this one (if `AddExtension` is true). `null` = Windows suggests `.txt`. |
| `AddExtension` | `bool` | `True` | In Save mode, automatically adds the extension if the typed name doesn't have one (standard Windows behavior). |
| `ButtonContent` | `object` | `null` (= localized “Browse…”) | The button content. `null` = the localized browse text for `UiLanguage`; an explicit value always wins. `object`: text, or an image. |
| `UiLanguage` | `string` | `""` (= inherited `Language`) | Language of the control's own default texts — the browse button, the dialog title and filter, the help text (new in v56, same mechanism as `RichTextBoxCustom`): a BCP 47 tag (`"fr-FR"`, `"en-US"`, `"de-DE"`, `"es-ES"`…). Texts are embedded in French, English, German and Spanish; any other language falls back to English. Empty follows the `Language` inherited from the window. An explicitly set `Filter` / `DialogTitle` / `ButtonContent` / `Watermark` always wins over the table. |
| `InitialDirectory` | `string` | `null` | Folder opened by the dialog at first. `null` = Windows chooses, or the already-chosen file's folder. |
| `IsEditable` | `bool` | `True` | `True` (default since v0.2.2, like the other fields) = you can type / paste a path by hand (SelectedFilePath updates on each letter). `False` = read-only, pick via the dialog only. |
| `ShowTextBox` | `bool` | `True` | `False` = the text zone is hidden, only the button remains (it stretches over the full width, margin 0, field frame hidden, full CornerRadius). Handy for “Save as...”. |
| `Watermark` | `string` | `null` (= localized help text) | Help text when no file is chosen. `null` = localized (`"No file selected"`, `"Aucun fichier choisi"`…); empty = no help text. |
| `WatermarkColor` | `Brush` | gray `#FF808080` | The help text color. |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. The button follows the right corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= BorderBrush) | Border when the field has focus. |
| `HoverBackground` | `Brush` | `null` (= Background) | The field's background when the mouse is over it. |
| `HoverBorderBrush` | `Brush` | `null` (= BorderBrush) | The field's border when the mouse is over it. |
| `ButtonBackground` | `Brush` | light gray `#FFF0F0F0` | The “Browse…” button's background. |
| `ButtonHoverBackground` | `Brush` | `null` (= keeps `ButtonBackground`) | The button's background when the mouse is over it. `null` imposes no hover color. |
| `ButtonForeground` | `Brush` | `null` (= Foreground) | The button's text color. |
| `Neon` | `bool` | `False` | Glow around the field (on the border, the text stays sharp). |
| `NeonRadius` | `double` | `20` | The glow size. |
| `NeonColor` | `Color` | `Cyan` | The glow color. |
| `NeonColor` | `Color` | `Cyan` | The glow color. |
| `NeonRadius` | `double` | `20` | The glow size. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

Properties inherited from `Control` (already in WPF, no duplicate — RA4.1): `Background` (white by default), `BorderBrush` (`#FFABADB3`), `BorderThickness` (`1`), `Foreground` (black by default — set with `SetValue`, RA5.4: a XAML attribute takes over, a `Style` `Setter` doesn't), `FontSize`, `Padding`, `IsEnabled`.

```xml
<FilePickerCustom Watermark="No file chosen" FilePicked="MonPicker_FilePicked" />
<FilePickerCustom Filter="Images|*.png;*.jpg;*.jpeg" DialogTitle="Choose an image" />
<FilePickerCustom Mode="Save" DialogTitle="Save as..." Filter="Text|*.txt|All files|*.*" />
<FilePickerCustom ButtonContent="Choose..." IsEditable="True" />
<FilePickerCustom Mode="Save" DefaultExt="json" Filter="JSON files|*.json" />
<FilePickerCustom Mode="Save" ShowTextBox="False" ButtonContent="Save as..." />
```

**Get the path in code:**

```csharp
// In the FilePicked handler (choice in the dialog):
private void MonPicker_FilePicked(object sender, FilePickedEventArgs e)
{
    string chemin = e.FilePath; // new in v56: the picked path, directly
    // ... open the file, display it, copy it, etc.
}

// Or anytime (button, save, ...):
string chemin = monPicker.SelectedFilePath;
if (string.IsNullOrEmpty(chemin)) { /* aucun fichier choisi */ }
```

**Localized defaults — reading the properties back**: since v56, `Filter`, `DialogTitle`, `ButtonContent` and `Watermark` read back as `null` when you haven't set them (the localized text is resolved at use time, not written into the property). Code that compared `picker.Filter == "All files|*.*"` should test for `null` instead. Existing `(object, RoutedEventArgs)` handlers for `FilePicked` keep compiling (contravariance); new handlers can take `FilePickedEventArgs` and read `e.FilePath`.

**Application case — pick a profile picture and show it:** a `FilePickerCustom` with `Filter="Images|*.png;*.jpg;*.jpeg"`, `DialogTitle="Choose your profile picture"`, and in the `FilePicked` handler, you put the path in an `Image` control (`new BitmapImage(new Uri(chemin))`). The filter prevents picking anything but an image, cancelling changes nothing, and the path stays available in `SelectedFilePath` to save it later (in a database, for example). See the showcase's `FilePickerCustom` page (“Filter + FilePicked” card).

**What the control deliberately does NOT have (RA4.5.a):** no X button to clear — a path clears by picking another file, or by setting `SelectedFilePath = ""` in code. No icon property — `ButtonContent` already accepts any content (text or image). **Note:** a path typed by hand (`IsEditable="True"`) does **not** fire `FilePicked`: that event means “a file was picked in the dialog”. To react to a typed path, watch `SelectedFilePath` (binding or callback).

---

[RatingCustom](RatingCustom.md) · [All controls](README.md) · [ColorPickerCustom](ColorPickerCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
