**[Français](../fr/controls/PasswordRevealCustom.md)** · English

# PasswordRevealCustom

The fusion of both: a password + an eye button to reveal the text. Both fields (masked and visible) share the same visual properties, so **the field doesn't change its look when you switch**.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Password` | `string` | `""` | The password. **Not bindable** (v59, like the native `PasswordBox`): read/write in code only, never `null`. The inner text field holds the plain text only while revealed — masking (and `Clear()`) wipes its text and its undo history. |
| `SecurePassword` | `SecureString` | — | A defensive copy of the password (read-only property), same contract as `PasswordBoxCustom`. |
| `Clear()` | method | — | Empties both inner fields (undo history included). Raises `PasswordChanged` only if the field was not already empty. |
| `IsPasswordRevealed` | `bool` | `False` | The switch: `True` = visible text, `False` = masked. Read and change in code (`get`/`set`); TwoWay by default since v56, so a bound “show password” checkbox stays in sync with the eye. |
| `RevealOnHover` | `bool` | `False` | The password reveals while the mouse hovers the field (no click). When `True`, the eye disappears (it's useless). The hover reveal writes through `SetCurrentValue` (v56 fix): it updates a TwoWay-bound source instead of destroying the binding. |
| `ShowPasswordStrength` | `bool` | `False` | Shows 4 segments under the field: the password strength. False by default (you have to turn it on, like Neon). The strength is also readable in code: `Strength` (`PasswordStrength` enum: `Weak` / `Fair` / `Good` / `Strong`) — e.g.: `if (password.Strength >= PasswordStrength.Good)` to check your standard. Since v57 the strength counts Unicode letters (accented letters are letters — `É` is uppercase) and an emoji counts as one character. |
| `PasswordChar` | `char` | `●` | The character shown instead of the letters. |
| `MaxLength` | `int` | `0` (= unlimited) | The max length. |
| `RevealImage` | `ImageSource` | Open eye (built-in) | The eye image when the text is visible. |
| `HideImage` | `ImageSource` | Closed eye (built-in) | The eye image when the text is masked. |
| `EyeColor` | `Brush` | `null` (original black) | The eye color (it's re-tinted pixel by pixel). |
| `EyeHoverColor` | `Brush` | `null` | The eye color on hover (wins over `EyeColor`, works even without `EyeColor`). |
| `EyeWidth` | `double` | `45` | The eye button width. |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus. |
| `Watermark` | `string` | `""` (no help) | The help text when the field is empty. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `AllowCopyWhenRevealed` | `bool` | `False` | Revealed mode blocks Copy/Cut/drag/context menu by default; `True` opts in to copying the clear text (v0.2.11). Undo/redo stay cut and the field re-masks on focus loss, disable, hide and unload. |
| `AllowAutomationReveal` | `bool` | `False` | UIA Toggle cannot reveal without this opt-in; re-masking is always allowed (v0.2.11). |
| `AllowAutomationSetValue` | `bool` | `True` | UIA SetValue may set the password (native parity); `False` = opt-out (v0.2.11). |
| `ClearOnUnload` | `bool` | `False` | `True` also empties the password on unload (re-masking always happens) (v0.2.11). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<PasswordRevealCustom Password="secret" Watermark="Password" />
<PasswordRevealCustom Password="secret" IsPasswordRevealed="True" EyeColor="Red" EyeHoverColor="Orange" />
<PasswordRevealCustom Password="secret" RevealImage="Images/oeil-ouvert.png" HideImage="Images/oeil-ferme.png" />
```

**In code** (the switch):

```csharp
// Read: is the password visible?
bool visible = pwd.IsPasswordRevealed;
// Change: show the password in plain text.
pwd.IsPasswordRevealed = true;
```

**Revealed mode and the clipboard (v0.2.11, hard by default)**: while revealed, Copy/Cut/drag-and-drop and the context menu are **blocked** unless you set `AllowCopyWhenRevealed="True"` — revealing to copy is then an explicit opt-in, and the copied clear text can live on in clipboard history (Win+V) and cloud sync. Undo/redo are cut, the inner peer never exposes clear text to UIA, and the field re-masks itself on focus loss, disable, hide and unload.
---

[PasswordBoxCustom](PasswordBoxCustom.md) · [All controls](README.md) · [SearchBoxCustom](SearchBoxCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
