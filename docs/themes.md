**[Français](fr/themes.md)** · English

# Themes

Nine built-in themes, custom themes, cloning, and optional interpolation or water-drop wave transitions.

## The theme system (ThemeManager)

The library provides the **system**; the **themes belong to your application** (the project principle, 2026-12-01). `ThemeManager` keeps a registry of named `Theme` objects (10 brushes each) and applies one by installing its brushes as a merged dictionary in `Application.Current.Resources` under 10 fixed keys — anything bound to them with `{DynamicResource}` follows the change instantly. Themes are therefore **application-wide**: every window shares the active theme, and per-window `ThemeManager` themes are not supported (a window can still override individual brushes locally, but `ApplyTheme` changes the shared keys for all windows). The 10 keys belong to `ThemeManager`: a theme-key entry written directly into `Application.Current.Resources` is overwritten by the next `ApplyTheme` (customize a color with `CloneTheme` + `RegisterTheme` instead):

| Resource key | `Theme` property | Role |
| --- | --- | --- |
| `ThemeBackground` | `Background` | Window background |
| `ThemeSurface` | `Surface` | Cards / panels background |
| `ThemeForeground` | `Foreground` | Main text |
| `ThemeForegroundSecondary` | `ForegroundSecondary` | Secondary text (help, details) |
| `ThemeAccent` | `Accent` | Accent (selection, hover, links) |
| `ThemeAccentForeground` | `AccentForeground` | Text on the accent |
| `ThemeBorder` | `Border` | Borders |
| `ThemeError` | `Error` | Error color |
| `ThemeSuccess` | `Success` | Success color |
| `ThemeWarning` | `Warning` | Warning color |

The library's controls keep their own neutral defaults (white background, black text) — a theme forces nothing on them. You use the keys where *your* application wants them (window background, panel styles, control `Background`/`Foreground` bindings…). Nine built-in themes ship with the library (`Light`, `Dark`, `Green`, `Sunset`, `Ocean`, `Violet`, `Sakura`, `Crimson`, `Neon`): ready-made personalized themes, registered out of the box and applied by name (`ThemeManager.ApplyTheme("Green")`). They are starting points you can clone and adjust (`CloneTheme`), not a look imposed on your app.

**Required `App.xaml` dictionary**: the Visual Studio designer does not run `ApplyTheme`, so without the 10 keys in `App.xaml` it cannot resolve theme keys such as `{DynamicResource ThemeBackground}` in your windows (designer errors), and the first render before `ApplyTheme` runs has no theme brushes. Declare the dictionary once (Light values below; at runtime the first `ApplyTheme` replaces these direct entries with its merged theme dictionary — the designer keeps using the `App.xaml` values):

```xml
<Application x:Class="MonApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="MainWindow.xaml">
    <Application.Resources>
        <SolidColorBrush x:Key="ThemeBackground" Color="White" />
        <SolidColorBrush x:Key="ThemeSurface" Color="#FFF2F2F2" />
        <SolidColorBrush x:Key="ThemeForeground" Color="Black" />
        <SolidColorBrush x:Key="ThemeForegroundSecondary" Color="#FF666666" />
        <SolidColorBrush x:Key="ThemeAccent" Color="#FF007A99" />
        <SolidColorBrush x:Key="ThemeAccentForeground" Color="White" />
        <SolidColorBrush x:Key="ThemeBorder" Color="#FFCCCCCC" />
        <SolidColorBrush x:Key="ThemeError" Color="#FFE53935" />
        <SolidColorBrush x:Key="ThemeSuccess" Color="#FF43A047" />
        <SolidColorBrush x:Key="ThemeWarning" Color="#FFFB8C00" />
    </Application.Resources>
</Application>
```

Then, in code (UI thread):

```csharp
ThemeManager.ApplyTheme("Dark");            // by name (case-insensitive); false if unknown
ThemeManager.DefaultTheme;                  // the built-in Light theme (new in v58)
ThemeManager.RegisterTheme("Perso", monTheme); // add/replace a theme in the registry
ThemeManager.ApplyTheme(monTheme);          // apply a Theme object directly
ThemeManager.ThemeChanged += (s, e) => { /* e.OldTheme, e.NewTheme, e.Name */ };
ThemeManager.ThemeChanging += (s, e) => { /* before the switch; e.Cancel = true vetoes it */ };
```

**Clone a theme and tweak it** (new in v56) — start from a shipped theme and change only what you want (a dark base + your accent, for example). `Theme.Clone()` copies the name and the 10 brushes (non-frozen brushes are deep-copied, so editing the copy never touches the original); `ThemeManager.CloneTheme(name)` returns such a copy of a registered theme, or `null` if the name is unknown. Cloning registers nothing: you register the copy under your own name. The clone **keeps the original `Name`** (confirmed in v57): it is the same theme until you rename it, as in the example below.

**Removing or replacing the active theme (v58)**: `UnregisterTheme` on the theme currently applied falls back immediately to `DefaultTheme` (the built-in Light) instead of leaving the old brushes on screen, and re-registering a theme under the active name applies it right away. The window always shows a real, registered theme.

```csharp
Theme? perso = ThemeManager.CloneTheme("Dark");
if (perso != null)
{
    perso.Name = "Perso";
    perso.Accent = new SolidColorBrush(Color.FromRgb(0x7F, 0x07, 0x99));
    ThemeManager.RegisterTheme("Perso", perso);
    ThemeManager.ApplyTheme("Perso");
}
```

**Contracts (hardened 2026-12-06)**: name lookups never throw — `ApplyTheme` with an unknown, null or blank name returns `false` and changes nothing, `CloneTheme` returns `null`, `UnregisterTheme` returns `false`; the object overloads throw `ArgumentNullException`/`ArgumentException` on null input. Name matching is case-insensitive and `CurrentName` reports the registry's casing (`ApplyTheme("dark")` → `"Dark"`). `{StaticResource ThemeBackground}` resolves once at XAML load and stays frozen — use `{DynamicResource}` (or `SetResourceReference`) for anything that must follow theme switches. Calling `ApplyTheme` from a `ThemeChanged` handler is safe: re-applying the theme being announced is a no-op, applying another theme queues it (applied and announced after the current event completes), and the queue is capped at 100 switches per outer call so a ping-pong handler cannot freeze the process. A `ThemeChanged` handler that throws no longer blocks the other handlers: every handler runs, then the first exception is rethrown to the caller with the theme already applied. `ApplyTheme` from a layout handler such as `SizeChanged` is safe (resource invalidation queues layout, it does not force it; re-applying the same theme produces no invalidation wave) — still, do not switch themes in a loop from `Measure`/`Arrange`. Calling `ApplyTheme` before the `Application` exists records the theme and installs its resources as soon as the application starts pumping. If your code removes the theme's merged dictionary from `Application.Resources.MergedDictionaries`, the next `ApplyTheme` reinstalls it; foreign entries you placed inside that dictionary (any key type, including `Type`-keyed styles) are carried over on every switch, while the 10 theme keys always belong to `ThemeManager`. Mutating a registered theme's brush properties in place does not update the installed resources until you re-apply it (or re-register it under the active name, which applies it immediately).

---

[← Documentation index](README.md) · [Project README](../README.md)
