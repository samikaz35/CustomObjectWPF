# CustomObjectWPF

[![Version](https://img.shields.io/badge/version-v0.2.11-blue)](docs/version-history.md)
[![.NET](https://img.shields.io/badge/.NET%20Framework%204.7.2%20%7C%20Core%203.1%20%7C%206%20%7C%208%20%7C%2010-512BD4)](docs/getting-started.md#prerequisites)
[![Platform](https://img.shields.io/badge/platform-Windows%20WPF-0078D4)](docs/getting-started.md)
[![License: Unlicense](https://img.shields.io/badge/license-Unlicense-green)](LICENSE)
[![Français](https://img.shields.io/badge/README-Fran%C3%A7ais-blue)](README.fr.md)

**English** · **[Français](README.fr.md)**

**31 custom WPF controls with themes, opt-in animations, validation, and rich text — without giving up normal WPF behavior.**

Created by [samikaz35](https://github.com/samikaz35). Made with AI.

CustomObjectWPF is a WPF class library for applications that want richer controls while keeping `Style`, `Trigger`, and `Binding` working as usual. Defaults stay neutral, features stay explicit, and nothing animates or re-themes your application until you ask for it.

## Highlights

- **31 controls** — inputs, selection, navigation, progress, feedback, and `RichTextBoxCustom`. [Browse the catalogue](docs/controls/README.md)
- **9 built-in themes** — Light, Dark, Green, Sunset, Ocean, Violet, Sakura, Crimson, and Neon, plus custom themes you can register and clone. [Themes](docs/themes.md)
- **38 opt-in animations** — hover, press, focus, entrance, and state-change moments, custom animations, and a water-drop theme wave. New in v0.2.8 (patch from the v0.2.7 report): drawn-effect adorners are synchronized per frame on the element's real bounds, so the `Ring` stays centered and sized during hover/press, `RippleOut` no longer repositions mid-action (a real library bug, not the catalogue example), and the `TiltShine` reflection tilts with the card; `AnimatedText` aligns on the real text X in a TextBox, `CursorSpotlight` lights the pressed (shrunk) border only, `ProgressBar`/`CircularProgressBar` fills sit flush with no 1 px gap, and the five `MiniApps/` smoke apps now include playable animations to prove the engine on each runtime. v0.2.7 (patch from the v0.2.6 report): `Ripple`/`Ring` follow the control size during press/hover and are outline-only by default (transparent fill); the new opt-in `Animations.AnimationFillBrush` sets the circle fill color and opacity; the parasitic square `Glow` in the EnableDefaults example C is gone; `Magnetic` stays clickable where it is rendered (the click zone follows the visual, never wider); five ready-made smoke mini-apps under `MiniApps/` prove each target (net472, netcoreapp3.1, net6/8/10) without retargeting the showcase. v0.2.6 made `Brighten`/`Ripple`/`RippleOut` actually visible (patch from the v0.2.5 report): `Brighten`/`Ripple`/`RippleOut` are actually visible (contrast derived from the background, `AnimationBrush` still wins), focus `Glow`/`Ring` stay visibly held without blinking, `PopupUnfold` reopens cleanly, `CursorSpotlight` is clipped to the real rounded corners, and hover backgrounds across the family default to the theme (`ThemeBorder`/`ThemeAccent`; a set value wins, explicit `Transparent` turns it off). (v0.2.5 added `AnimationBrush`, `MagneticProximity`/`MagneticDistance`, and the Visual Studio toolbox.) [Animations](docs/animations.md)
- **Shared validation** — nullable `ValidationState`, message space that never crushes the field, and a themed `MessageBoxCustom`. [Validation and dialogs](docs/validation-and-dialogs.md)
- **Rich text** — formatting toolbar, Markdown and styled-text views, search, zoom, counts, and hardened paste handling. [Rich text](docs/rich-text.md)
- **Automatic XAML wiring** — referencing the library (project reference or NuGet package) is enough: no extra `xmlns`, no `ResourceDictionary` to merge. Write `<ButtonCustom />` directly, or use the optional `co:` prefix.
- **Visual Studio toolbox** — the NuGet package ships a `VisualStudioToolsManifest.xml` so the 31 controls appear in a **CustomObjectWPF** toolbox tab, with design-time drop sizes and example content (`CustomObjectWPF.DesignTools.dll` in `lib/<tfm>/Design/`, never a compile reference). A new Window gets no library `xmlns` from the template — that is normal: the standard presentation declaration is enough once the project references the library, and dropping a toolbox control in works the same way (any `xmlns` Visual Studio writes appears at drop time, not when the empty Window is created). See [Getting started](docs/getting-started.md).
- **Every WPF version** — one package, five assets: `net472` (.NET Framework 4.7.2/4.8/4.8.1), `netcoreapp3.1` (.NET Core 3.0/3.1 and .NET 5), `net6.0-windows` (6/7), `net8.0-windows` (8/9), and `net10.0-windows`. NuGet picks the nearest compatible asset automatically. The 413 pure-logic console tests compile for all five targets and run on .NET Core 3.1, 6, 8, and 10 (`StressTest/ConsoleMulti`). Framework runtime proof happens on Windows; see [Getting started](docs/getting-started.md#prerequisites) for the honest degradations on old targets (screen-reader notifications, binding redirects).

## Quick start

Reference the library project from your WPF application (or install the NuGet package once it is published):

```xml
<ItemGroup>
  <ProjectReference Include="..\CustomObjectWPF\CustomObjectWPF.csproj" />
</ItemGroup>
```

Then use a control. **The XAML wiring is automatic** — that reference is the only step:

- The library maps its controls into the default WPF presentation namespace (`XmlnsDefinition`), so they work **without any extra `xmlns` declaration** and without a prefix.
- WPF loads the default control templates itself from the library assembly (`ThemeInfo` + `Themes/Generic.xaml`), so there is **no `ResourceDictionary` to merge** in `App.xaml` for the controls to render.

```xml
<StackPanel Margin="24">
    <TextBoxCustom Watermark="Username" Height="42" Margin="0,0,0,12" />
    <PasswordRevealCustom Watermark="Password" Height="42" Margin="0,0,0,16" />
    <ButtonCustom Content="Sign in" Height="42" CornerRadius="10" />
</StackPanel>
```

Prefer an explicit prefix? The optional `co:` prefix is built in:

```xml
<Window xmlns:co="urn:customobjectwpf">
    <co:ButtonCustom Content="Sign in" Height="42" />
</Window>
```

> **NuGet status:** packaging is prepared for `1.0.0-beta.1`, but it is not presented here as published. Use a project reference from this repository until a release announcement says otherwise.

Full setup, prerequisites, and the showcase: **[Getting started](docs/getting-started.md)**.

## Themes in one minute

Declare the ten theme brushes (`ThemeBackground`, `ThemeSurface`, and the eight others listed in [Themes](docs/themes.md)) in `App.xaml` for the designer, bind with `{DynamicResource ThemeBackground}`, then switch at runtime:

```csharp
using CustomObjectWPF.Model;

ThemeManager.ApplyTheme("Dark");
```

Want motion? Theme changes can interpolate, or spread as a water-drop wave from the center or the click point. Both are opt-in. See [Themes](docs/themes.md).

## Animations in one minute

Animations are off by default. Mark only the moments you want:

```xml
<ButtonCustom Content="Send"
              Animations.HoverAnimation="Lift"
              Animations.PressAnimation="Ripple"
              Animations.FocusAnimation="Glow" />
```

A control with no animation property never moves, even when the global defaults switch is on. New in v0.2.11 (mega security audit fixes: revealed password hard by default — copy/cut/drag/context menu blocked, auto re-mask, UIA cannot reveal without opt-in; anti-DoS bounds for formats/RTF/Markdown/StyledText; sealed themes and brush allowlist; deterministic package), then v0.2.10 (patch from the v0.2.9 report — Pagination OK, SearchBox page scrolling dead everywhere once opened): the suggestions list no longer reopens by itself when a hidden page is shown again and focus is restored (SearchBox/AutoComplete reopen on click, typing, Down, or explicit `IsDropDownOpen=true`), and a mouse wheel outside the open popup and field closes the list and scrolls the page instead of dying in the popup's mouse capture. In v0.2.9 (patch from the v0.2.8 report, all 40 colored rows OK): `PaginationCustom` takes its natural button width by default instead of stretching across its card/cell (explicit `HorizontalAlignment="Stretch"` or `Width` still wins) and shows a hand cursor on active buttons only; dropdown popups (SearchBox/AutoComplete family) now close when their owner becomes invisible, so a hidden showcase page no longer keeps a mouse-capturing popup that blocks page scrolling. New in v0.2.8: adorners follow the element's real bounds per frame during hover/press (no layout-snapshot lag). In v0.2.7, `Ripple`/`RippleOut`/`Ring` draw a firm outline with a transparent fill by default — set `Animations.AnimationFillBrush` (color + alpha) only if you want a filled circle; drawn effects follow the element transform, so they keep the control size during press/hover; `Magnetic` is clickable exactly where it is rendered. In v0.2.6, `Brighten` darkens a light background (and lightens a dark one) instead of washing it white, `Ripple`/`RippleOut` draw a tinted fill plus a firm ring held through the gesture, focus `Glow`/`Ring` rest visibly for as long as focus lasts, and `PopupUnfold` cleans its clocks on close so the 2nd/3rd opening unfolds like the 1st. `AnimationIntensity`, `MagneticDistance`, and `MagneticProximity` are independent: intensity scales only the automatic amplitude, never the approach zone. See [Animations](docs/animations.md).

## Documentation

| Guide | What you will find |
| --- | --- |
| [Getting started](docs/getting-started.md) | Installation, first window, showcase, prerequisites |
| [Controls](docs/controls/README.md) | All 31 controls, grouped, one reference page each |
| [Core concepts](docs/concepts.md) | Badge, Watermark, Neon, binding defaults, silent loading |
| [Themes](docs/themes.md) | Built-in and custom themes, cloning, transitions |
| [Animations](docs/animations.md) | Moments, catalogue, custom animations, theme wave |
| [Validation and dialogs](docs/validation-and-dialogs.md) | Validation states, events, `MessageBoxCustom` |
| [Rich text](docs/rich-text.md) | Markdown, styled text, search, paste safety |
| [Recipes](docs/recipes.md) | Practical combinations |
| [FAQ](docs/faq.md) | Common questions and troubleshooting |
| [Contracts](docs/contracts.md) | Settled behavior before 1.0.0 |
| [Contributing](docs/contributing.md) | Repository layout and verification |
| [Version history](docs/version-history.md) | What changed, version by version |

## Showcase

The `CustomObject/` application is the living catalogue: one page per control, one example per property, theme and animation pages, and copy-paste XAML. Open `CustomObject.slnx` in Visual Studio 2022 and press **F5**. The showcase UI is French; the library localizes its own control texts in FR/EN/DE/ES.

## Project status

Current documented version: **v0.2.11**. The library is pre-1.0.0 and still stabilizing; behavior contracts that are already settled are listed in [Behavior contracts](docs/contracts.md). Visual rendering is verified on Windows through the showcase and StressTest harness.

## License

Released under the [Unlicense](LICENSE).
