**[Français](../fr/controls/PasswordBoxCustom.md)** · English

# PasswordBoxCustom

A classic password. In WPF, `PasswordBox` is **sealed** (you can't inherit from it), so it's a wrapper (`Control`) around a real `PasswordBox`. Since v59 the password contract matches the native one exactly: `Password` is a plain CLR property, **not bindable** — there is no `PasswordProperty`, so a `Binding` on it has no effect and the plain text never travels into a binding source. Read it in code, react to `PasswordChanged`, take a `SecurePassword` copy for real secrets, empty the field with `Clear()`. Internally the password lives in a `SecureString`; the unavoidable transient strings (the `Password` getter, the inner field, the regex match) are documented on the property. `MaxLength` constrains typing and pasting only: a longer password set in code is kept whole (the native precedent).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Password` | `string` | `""` | The password. **Not bindable** (v59, like the native `PasswordBox`): read/write in code only, never `null` (setting `null` empties the field). Setting the same value raises nothing. |
| `SecurePassword` | `SecureString` | — | A defensive copy of the password (read-only property): each read returns an independent copy you own (`using`/`Dispose`); changing it never touches the control. |
| `Clear()` | method | — | Empties the field (inner field included), like `PasswordBox.Clear()`. Raises `PasswordChanged` only if the field was not already empty. |
| `PasswordChar` | `char` | `●` | The character shown instead of the letters. |
| `MaxLength` | `int` | `0` (= unlimited) | The max length. |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus. |
| `Watermark` | `string` | `""` (no help) | The help text when the field is empty. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `AllowAutomationSetValue` | `bool` | `True` | UIA `ValuePattern.SetValue` may set the password (native parity). `False` = opt-out: SetValue is refused and UIA `IsReadOnly` is true (v0.2.11). |
| `ClearOnUnload` | `bool` | `False` | `True` empties the password when the control unloads (v0.2.11). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<PasswordBoxCustom Password="secret" Watermark="Password" />
<PasswordBoxCustom Password="1234" PasswordChar="*" MaxLength="4" Watermark="PIN code" />
```

**MVVM without binding the password** — the standard attached-behavior pattern (the library ships no helper that would retain the plain text by default; this one lives in your app and forwards a `SecureString`):

```csharp
public static class PasswordBehavior
{
    public static readonly DependencyProperty SecurePasswordProperty =
        DependencyProperty.RegisterAttached("SecurePassword", typeof(SecureString),
            typeof(PasswordBehavior), new PropertyMetadata(null, OnSecurePasswordChanged));

    public static SecureString GetSecurePassword(DependencyObject d) =>
        (SecureString)d.GetValue(SecurePasswordProperty);
    public static void SetSecurePassword(DependencyObject d, SecureString value) =>
        d.SetValue(SecurePasswordProperty, value);

    private static void OnSecurePasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The ViewModel pushes a SecureString in; keep this direction
        // one-way unless you really need pre-fill.
        if (d is PasswordBoxCustom pwd && e.NewValue is SecureString s)
            pwd.Password = new System.Net.NetworkCredential(string.Empty, s).Password;
    }
}
```

Wire the other direction in code-behind (or an interaction trigger): on `PasswordChanged`, push `pwd.SecurePassword` into the ViewModel. The plain text then exists only where your code chooses to materialize it.

---

[TextBoxCustom](TextBoxCustom.md) · [All controls](README.md) · [PasswordRevealCustom](PasswordRevealCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
