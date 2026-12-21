**[Français](../fr/controls/TextBoxCustom.md)** · English

# TextBoxCustom

A classic text field (it's a real WPF `TextBox`, with `Text`, `MaxLength`, `IsReadOnly`...), plus:

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus. |
| `Watermark` | `string` | `""` (no help) | The help text when the field is empty. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |
| `ShowClearButton` | `bool` | `False` | Shows an X on the right of the field to clear everything at once. False by default (you have to turn it on, like Neon). The X only appears when the field isn't empty. |
| `ClearIcon` | `ImageSource` | X (built-in) | The X image (instead of the built-in one). |
| `ClearIconColor` | `Brush` | `null` (original black) | The X color (it's re-tinted pixel by pixel). |
| `ClearIconHoverColor` | `Brush` | `null` | The X color on hover. |
| `ClearIconHoverBackground` | `Brush` | `null` (= light gray) | The background behind the X when the mouse is over it. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |
| `InputMask` | `string` | `null` (no mask) | The input mask (regex): the text must match the pattern in full (e.g. phone `\d{3}-\d{3}-\d{4}`, postal code `[A-Za-z]\d[A-Za-z] \d[A-Za-z]\d`). Typing is never blocked, only validated. Since v57 the pattern runs with a 100 ms timeout (a pathological pattern like `(a+)+$` marks the text invalid instead of freezing the UI) and must match strictly from start to end (`\A…\z`: a trailing newline no longer sneaks through). The same hardening applies to the passwords' `CustomRegex`. |
| `IsValid` | `bool` | `True` | True when the text matches the mask (or when there's no mask). **Read-only**: computed on each text change and at load. An empty field is always valid. |
| `ErrorMessage` | `string` | `null` (= “Invalid format”) | The message shown under the field when the text is invalid. If the mask is malformed, the message is “Invalid mask”. |
| `ErrorBorderBrush` | `Brush` | `null` (= red) | The border color when the text is invalid. |
| `ErrorBorderThickness` | `Thickness?` | `null` (= `BorderThickness`) | The border thickness when the text is invalid. `null` = the field's `BorderThickness`: the border changes color, not thickness. The field doesn't change size. |
| `ErrorForeground` | `Brush` | `null` (= red) | The error message color under the field. |
| `ShowErrorMessage` | `bool` | `True` | Shows the message under the field or not. False = the border still turns red, but no message. |

```xml
<TextBoxCustom Text="Hello" Watermark="Type your name..." CornerRadius="20" />
<TextBoxCustom Watermark="E.g.: jean@email.com" WatermarkColor="DarkBlue" MaxLength="10" />
```

---

[ListBoxCustom](ListBoxCustom.md) · [All controls](README.md) · [PasswordBoxCustom](PasswordBoxCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
