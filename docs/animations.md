**[Français](fr/animations.md)** · English

# Animations

Opt-in animation moments, a 38-animation catalogue, custom animations, and theme transitions. Nothing moves until you ask for it.

## Animations (AnimationManager)

New in v0.2.0, corrected in v0.2.1 and v0.2.2 after the author's reports (wave 3 ThemeManager transitions; wave 2 generalization; wave 1 pilot): one shared animation engine, one common vocabulary, attached properties per moment available on **every** element. Default is everything off — behavior is exactly as before until you ask. Nothing is imposed.

```xml
<ButtonCustom Content="Send"
              Animations.HoverAnimation="Lift"
              Animations.PressAnimation="Ripple"
              Animations.FocusAnimation="Glow"
              Animations.EntranceAnimation="FadeUp"
              Animations.AnimationDuration="150"
              Animations.AnimationIntensity="1" />
```

- Moments: `EntranceAnimation`, `HoverAnimation`, `PressAnimation`, `FocusAnimation`, `StateChangedAnimation` (default `null`; explicit `"None"` blocks that moment). Settings: `AnimationDuration` (ms, default 150), `AnimationIntensity` (default 1.0), `AnimationEasing` (`EaseOut` default, `EaseIn`, `EaseInOut`, `Linear`, `Bounce`, `Elastic`).
- Catalogue (21 generic, everywhere): `Fade`, `FadeUp`, `SlideIn`, `ZoomIn`, `DropIn`, `Lift`, `Scale`, `Glow`, `Brighten`, `Tilt`, `Press`, `Ripple` (bounded to the control), `RippleOut` (v0.2.2, name to validate: same wave propagating outside the control, bounded to its own radius), `Pulse`, `Bounce`, `Ring`, `Underline`, `Shake`, `Pop`, `Flip`, `Magnetic` (new in v0.2.4) — plus 17 signatures: `CheckDraw`, `Droplet`, `ElasticExpand`, `TiltShine`, `RadioRing`, `StarCascade`, `ToastBounce`, `TabSlide`, `PopupUnfold`, `LiquidWave`, `CometTrail`, `PillSlide`, `PagePop`, `TagPop`, `SearchFocus`, `ThumbGrow`, `FieldFocus`.
- New in v0.2.4 (catalogue 37 → 38 with `Magnetic`; `AnimatedText`/`AnimatedNumber` and `CursorSpotlight` are attached properties outside the catalogue), all opt-in like the rest:
  - `AnimatedText` — animates **any text** (a `TextBlock`, a button's content, a field, a label): the animation plays **only when the text changes**. Nothing plays on load, on hover, or when the same text is set again; a real change (typing result, binding update, code set) is the only trigger.
  - `Magnetic` — the **whole element** is elastically attracted toward the cursor while it hovers, and springs back when the cursor leaves. Amplitude follows `IntensityLevel`: **8 px (Subtil) / 14 px (Normal) / 22 px (Marquant)**. The **click point stays fixed**: the element moves visually, but clicking still lands where the element sits, so the target never slides out from under the cursor.
  - `CursorSpotlight` — a soft light that follows the cursor **under the content** (text and controls stay readable and clickable on top of it). The light **crosses control borders** instead of being clipped by each element: put it on the **whole window**, or limit it to **one zone** (a panel or card) — inside that scope it flows across every border it meets.
```xml
<TextBlock Animations.AnimatedText="{Binding Status}" />
<TextBlock Animations.AnimatedNumber="{Binding Total}" Animations.NumberFormat="C2" />
<ButtonCustom Content="Send" Animations.HoverAnimation="Magnetic" />
<Grid Animations.CursorSpotlight="True" Animations.SpotlightRadius="220">
    <!-- content: the light stays under it and crosses borders -->
</Grid>
```

- New in v0.2.5 (corrections from the author's v0.2.4 report, still opt-in):
  - Rounded corners — the drawn effects (halo, ring, veil, shine) now follow the element's real `CornerRadius` instead of a fixed radius; `CursorSpotlight` also follows each control's real `CornerRadius`, recognizes library controls even without a set border brush, covers large windows, and no longer lights distant borders that are not targeted. `PopupUnfold` no longer squashes sideways, and `FieldFocus` is an outline ring only.
  - `AnimationBrush` — the brush of the drawn effects (`Ripple`, `RippleOut`, `Glow`, `Ring`, `FieldFocus`, and the underline). Default `null` = the current theme accent. Setting it is a plain setting: it does not mark the control and starts no animation by itself — a moment property is still what asks for motion. A hostile brush falls back to the accent.
  - `MagneticDistance` — `Magnetic` amplitude in pixels. Default `NaN` = automatic: 8 / 14 / 22 px for Subtil / Normal / Marquant, scaled by `AnimationIntensity`. A set value is absolute (the intensity level no longer scales it) and bounded to 0–64.
  - `MagneticProximity` — approach zone in pixels: with an explicit `HoverAnimation="Magnetic"`, the element starts following the cursor before hover, as soon as the cursor enters this perimeter around its box. Default 56, bounded to 0–400; `0` = hover only (the previous behavior). The click point stays fixed either way.
```xml
<ButtonCustom Content="Send"
              Animations.PressAnimation="Ripple"
              Animations.AnimationBrush="#FF7C4DFF" />
<ButtonCustom Content="Send"
              Animations.HoverAnimation="Magnetic"
              Animations.MagneticDistance="18"
              Animations.MagneticProximity="56" />
```

- Corrections in v0.2.6 (author's v0.2.5 report): `Brighten` contrasts with the effective background (darkens a light control, lightens a dark one) instead of a fixed white veil; `Ripple`/`RippleOut` draw a tinted fill plus a firm ring whose opacity is held through the gesture; without `AnimationBrush`, drawn effects use the theme accent only when it contrasts with the background, otherwise a contrasted color derived from that background. Focus `Glow`/`Ring` rest visibly held for as long as focus lasts (mouse or keyboard, one clock — no blinking, no fading to invisible), a transient focus loss inside a composite control does not replay them, and leaving a hovered control always releases its hover transform even while focus is held. `PopupUnfold` cleans its clocks on close, so reopening (Combo/Date/Time/Color/AutoComplete) unfolds cleanly every time. `CursorSpotlight` is clipped to the zone's real rounded corners. Hover backgrounds/borders across the family now default to the theme (`ThemeBorder`/`ThemeAccent`); a value you set wins, explicit `Transparent`/`null` turns it off. Three independent Magnetic settings: `AnimationIntensity` scales only the automatic amplitude — it never shrinks `MagneticProximity` (the approach zone), and a set `MagneticDistance` is absolute.
Attached settings: `AnimatedTextDuration` (ms, default 450), `NumberFormat`, `SpotlightRadius` (default 220), `SpotlightOpacity` (default 0.18), `SpotlightBrush`, `AnimationBrush` (default `null` = theme accent), `MagneticDistance` (default `NaN` = automatic 8/14/22 px, bounded 0–64), `MagneticProximity` (default 56, bounded 0–400, `0` = hover only).
- **No default or mandatory animation (v0.2.1 contract)**: a control with no animation property never moves, global switch on or off. Global opt-in: `AnimationManager.EnableDefaults = true` only completes the unset moments of controls you already marked (a moment property, `CustomAnimation`, or `AnimationEnabled="True"`); a mere setting (duration/intensity/easing) does not mark a control. Signatures play only when explicitly given or on a marked control (Button ripple from the click point, CheckBox drawn check, ToggleSwitch droplet thumb, Expander elastic unfold, Card tilt + shine, RadioButton growing dot + expanding ring, Rating star cascade, Toast bounce entrance, TabControl content sliding in the change direction, popups unfolding from their button, ProgressBar scrolling stripes + liquid head, CircularProgressBar comet head + trail, SegmentedControl sliding/stretching pill, Pagination active-number pop, TagBox tag pop, SearchBox rotating magnifier + widening bar, Slider/RangeSlider growing thumbs, field focus ring + underline; ListBox selection Pop, ScrollViewer thumb grow on scroll, Divider line drawing itself, RichTextBox field focus). `AnimationManager.IntensityLevel` = `Subtil` / `Normal` (default) / `Marquant` scales amplitude and duration. A per-control exception always wins: `Animations.AnimationEnabled="False"` blocks everything on that element, `"True"` forces defaults/signature without the global switch.
- Your own animations: level 2, `AnimationRegistry.Register("MyLift", (element, duration) => { ... })` then `HoverAnimation="MyLift"` anywhere; level 3, a free delegate (`Animations.CustomAnimation` / `AnimationManager.PlayCustom`) — plain WPF Storyboards stay available, nothing is blocked. Hostile delegates are contained, never propagated to the host.
- Theme transitions (new in v0.2.0, opt-in): `ThemeManager.TransitionMode` = `None` (default, instant switch, exact current behavior), `Interpolation` (the 10 brushes glide color to color, linear RGB steps evenly spread over the duration, one invalidation wave per frame; `ThemeTransitionDuration` ms, default 250, 0 = classic instant switch even in Interpolation mode, no imposed bound, interruption restarts from the displayed color, a custom gradient brush switches instantly while solid brushes glide, exact theme brushes reinstalled at the end), or `Wave` (water-drop: a circle grows from `ThemeWaveOrigin.Center` or from the click point via `ApplyTheme(name, point)`, new theme inside, old theme outside, wavy geometric border + secondary rings, `ThemeWaveDistortion.Subtle` (current default) or `Strong` to compare visually, `ThemeWaveDuration` 500 ms default, any speed honored, no imposed cap). The wave captures the old display (capped at 4.2 Mpx, even-odd mask, frozen ring pens — fluidity v0.2.1) into a non-clickable adorner over the already-installed new theme — the real state is the new theme during the whole effect, clicks pass through, resizing cancels cleanly, only the active window waves (others switch instantly), open popups/menus are not captured. Fallbacks never block the theme change: capture failure, `ThemeWaveDuration = 0`, reduced motion, or a `ThemeChanging` veto (no animation at all) fall back to instant (the mode decides: `ThemeWaveDuration = 0` in Wave mode is a classic instant switch, never an imposed interpolation). `StopThemeTransition()`, `IsThemeTransitionInProgress`, `IsThemeWaveInProgress` complete the API. Distortion is geometric (border + rings), not a refraction shader — the captured image is not deformed pixel by pixel. Showcase pages: **Themes** and **Animations**.
- Engine rules: opacity and transforms only (ripple/glow/ring/underline via adorner, no layout), clean interruption from the current position, Windows "reduce animations" respected (`AnimationManager.IsReducedMotion`; `ForceReducedMotion` overrides for tests), never animates a disabled control, disabling mid-flight stops and restores. `AnimationManager.Play(element, "Ripple")`, `Stop(element)`, `IsAnimating(element)` and `Catalogue` complete the API. Showcase page: **Animations**.

---

[← Documentation index](README.md) · [Project README](../README.md)
