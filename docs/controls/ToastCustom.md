**[Français](../fr/controls/ToastCustom.md)** · English

# ToastCustom

A small message in a window corner: a title, a text, an X to close it. It stays
shown until the X, or it disappears on its own after a while (`Duration`) — with an emptying
bar as an option (`ShowProgressBar`). A click on it closes it (`Click` event). You put it in
the window's root `Grid`: it aligns on its own in the chosen corner (`Position`). With `Host`, it aligns in the `Position` corner of any container you choose instead, as if that container were the window.

**Basic use**: you set `Title` and `Message`, then you open with `IsOpen = true`
(in XAML or in code). For a confirmation that disappears on its own, set `Duration = 4`;
for an error that must stay, leave `Duration = 0`.

| Property | Type | Default | What it does |
|---|---|---|---|
| `Title` | `string` | `""` (empty) | The toast title (bold, on top). Line hidden while there's no title. |
| `Message` | `string` | `""` (empty) | The toast text (under the title, automatic line wrap). Line hidden while there's no text. |
| `IsOpen` | `bool` | `False` | True = the toast is shown, false = hidden. Setting it to false closes it (and raises `Closed`). TwoWay by default since v56: a bound `IsOpen` receives the close (X, click, end of `Duration`) without `Mode=TwoWay` — closes go through `SetCurrentValue`, so the binding survives. |
| `Type` | `ToastType` | `Info` | The message kind (new in v56): `Info` (dark slate `#FF37474F`, white text), `Success` (green), `Warning` (orange), `Error` (red). `Type` drives the **default** colors — background, text and border — only while your application hasn't set its own brushes: a `Background` / `Foreground` / `BorderBrush` set in XAML, code, binding or `Style` always wins, and changing `Type` never overwrites it (if you later clear your brush, `Type` takes over again). Text/background contrasts are ≥ 4.5:1 (WCAG) for all four types, readable on light and dark windows. **Default look change**: a toast with no brush set is now dark `Info`, where v55 showed white — set `Background`/`Foreground` explicitly to keep the old look. |
| `Duration` | `double` | `0` | Display duration in seconds. 0 = stays shown until the X. A negative value is brought back to 0. Changing `Duration` while the toast is open restarts the countdown. |
| `ShowProgressBar` | `bool` | `True` | Shows the draining bar during `Duration`. It only appears if a duration is set (`Duration > 0`) and the toast is open. Once empty, the toast disappears. |
| `Position` | `ToastPosition` | `BottomLeft` | The corner: `BottomLeft` (bottom-left), `BottomRight`, `TopLeft`, `TopRight`. The control aligns itself (+ 16 px margin at the edge). Set `Margin` for a different gap: it becomes the corner margin, restored at every opening. While the toast is closed its effective `Margin` is 0 (a closed toast reserves no space, margins included), so reading `Margin` after closing returns 0 — your margin is kept and re-applied on opening (`IsOpen`, `Show`, or reopening after `Duration`). A `Margin` set while closed, including 0 or through a binding, is adopted as the new corner margin. |
| `Host` | `FrameworkElement` | `null` | The container the toast becomes a “child” of: the toast shows in the `Position` corner OF THAT CONTAINER, as if it were the window. Without `Host`, the toast shows in the corner of its direct parent — put it in the window's root `Grid` to have it on the screen edges. The toast keeps its layout slot: declare it as a direct child of a `Grid`. |
| `ShowCloseButton` | `bool` | `True` | Shows the X button. False: no X, the toast only closes by clicking on it, at the end of `Duration`, or in code. |
| `TitleForeground` | `Brush` | `null` = `Foreground` | The title color. |
| `MessageForeground` | `Brush` | `null` = `Foreground` | The text color. |
| `Background` | `Brush` | `Type`-driven (dark for `Info`) | The toast background (inherited from `Control`). While unset, `Type` provides it (see `Type`); setting it — XAML, code, binding or `Style` — makes it yours. |
| `CornerRadius` | `CornerRadius` | `8` | The corners' rounding. 0 = sharp corners. |
| `BorderBrush` / `BorderThickness` | `Brush` / `Thickness` | `#FFABADB3` / `1` | The toast outline (inherited from `Control`). |
| `ProgressBarBrush` | `Brush` | `null` = `Foreground` | The draining bar color. The track is set with `ProgressTrackBrush`. |
| `ProgressBarHeight` | `double` | `4` | The draining bar height, in px. |
| `ProgressTrackBrush` | `Brush` | `null` (= light gray `#FFE5E5E5`) | The draining bar's track background (the background behind the fill). |
| `ProgressBarCornerRadius` | `CornerRadius` | `2` | The draining bar's rounded corners (track + fill). `0` = sharp corners. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | The glow around the toast. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

| Event | Fires when... |
|---|---|
| `Click` | You **click on the toast** (anywhere except on the X). The click closes the toast right after. The X closes without raising `Click`. |
| `Closed` | The toast **disappears** (click on it, click on the X, end of `Duration`, or `IsOpen` set to false in code). |

**No `Opacity` property (on purpose, RA4.1)**: it's the inherited `Opacity` property of
`UIElement` (0 = invisible, 1 = opaque) — it already works, no need to redo it.
**No `Watermark` (RA4.5.a)**: there's no text to type. **No
`FocusedBorderBrush`**: it's not an input field, it doesn't take focus. **No
`HoverBackground` / `PressedBackground`**: the click closes the toast, there's no hover /
pressed state to color. **`Foreground` black set with `SetValue` (RA5.4)**: a XAML attribute takes
over, but a `Style` `Setter` can't override it — like the library's other controls.
**`Position` also sets `Margin` (16 px)**: for another edge gap, set
`Margin` after `Position` in the XAML. **Width**: `MinWidth` 240 / `MaxWidth` 400 by default
(`SetCurrentValue`, a `Width` in XAML takes over).

```xml
<ToastCustom Title="File saved" Message="Your document is saved." Duration="4" IsOpen="True" />
<ToastCustom Title="Error" Message="Could not open the file." Duration="0" Background="#FFFDE8E8" TitleForeground="Red" IsOpen="True" />
<ToastCustom Title="Reminder" Message="Top right." Position="TopRight" Duration="8" IsOpen="True" />
```

**Show a toast in one line** (new in v56) — no `ToastCustom` to declare in XAML: `Show` creates the toast, adds it to the nearest `Panel` above `host` (the window's root `Grid` ideally), shows it in `host`'s bottom-left corner, and removes it from the visual tree when it closes:

```csharp
ToastCustom.Show(this, "File saved.", ToastType.Success);
ToastCustom.Show(maCarte, "Warning", "Check the Name field.", ToastType.Warning, 6);
```

The default duration is 4 seconds (`0` = stays until the X or a click). Since v57, several `Show` calls in the same corner **stack automatically** (8 px gap, newest at the corner); when one closes, the others slide back down. Stacking is per corner (`Position`). If no `Panel` is found above `host` (not in the visual tree yet, or `null`), `Show` does nothing — no exception: a confirmation message must not crash the application. It can be called from any thread (the call is marshalled to the UI thread).

```csharp
// In code: open / close.
monToast.IsOpen = true;
monToast.IsOpen = false;

// React to the click (the toast already closed when the handler runs).
private void MonToast_Click(object sender, RoutedEventArgs e)
{
    // E.g.: reopen the concerned page.
}

// React to the disappearance (click, X, end of Duration, or IsOpen = false in code).
private void MonToast_Closed(object sender, RoutedEventArgs e)
{
    // E.g.: chain another toast.
}
```

---

[TagBoxCustom](TagBoxCustom.md) · [All controls](README.md) · [AutoCompleteBoxCustom](AutoCompleteBoxCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
