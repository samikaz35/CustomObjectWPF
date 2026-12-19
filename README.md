# CustomObjectWPF

Created by [samikaz35](https://github.com/samikaz35).

Made with AI.

> **Current version: v0.2.2** — 31 controls, 834 example cards in the showcase, 918 properties, 54 events. Library = the `CustomObjectWPF` project (WPF class library, 75 files: one `.cs` + one `.xaml` template per control, plus shared helpers). v59 is the architecture transfer: all 31 controls now use real XAML templates (`Themes/Generic.xaml`, `DefaultStyleKey`, `TemplatePart`), multi-targeted net6/8/10 with no `#if`. `RichTextBoxCustom` is rebuilt on a public, hardened Markdown API (`MarkdownParser` / `MarkdownRenderer`); XAML paste is blocked by default (`AllowXamlPaste`); `DataHelper` writes versioned JSON and still reads the legacy format; `ComboBoxCustom` uses a dedicated view (dropdown order = source order, host state untouched). **Breaking**: passwords follow the base WPF contract — `Password` is no longer bindable; use `SecurePassword` (defensive copy) and `Clear()`. Hardening: UIA AutomationPeers on the 17 controls without an inherited peer, complete XML documentation, NuGet packaging (`1.0.0-beta.1`, SourceLink + symbols), `XmlnsDefinition` (controls work with no extra `xmlns` line: `<ButtonCustom />`), and a design-time assembly so toolbox drag-and-drop lands with a real size, sample content, and Width/Height resizing like native WPF controls. The showcase is French-only (the library `UiLanguage` FR/EN/DE/ES stays).

---

## Table of contents

- [What is it?](#what-is-it)
- [Using it (3 steps)](#using-it-3-steps)
- [The showcase (demo)](#the-showcase-demo)
- [The basic ideas (read once)](#the-basic-ideas-read-once)
  - [One file per control, standalone](#one-file-per-control-standalone)
  - [The Neon](#the-neon)
  - [The Badge](#the-badge)
  - [The Watermark (help text)](#the-watermark-help-text)
  - [Neutral defaults (white theme)](#neutral-defaults-white-theme)
  - [Properties bound TwoWay by default](#properties-bound-twoway-by-default)
  - [Silent loading (SilentUpdate)](#silent-loading-silentupdate)
  - [The theme system (ThemeManager)](#the-theme-system-thememanager)
  - [Data attributes (DataHelper)](#data-attributes-datahelper)
  - [Animations (AnimationManager)](#animations-animationmanager)
- [Settled behavior contracts (2026-12-06)](#settled-behavior-contracts-2026-12-06)
- [The 31 controls, in detail](#the-31-controls-in-detail)
  - [ButtonCustom](#buttoncustom)
  - [CheckBoxCustom](#checkboxcustom)
  - [ToggleSwitchCustom](#toggleswitchcustom)
  - [CardCustom](#cardcustom)
  - [SliderCustom](#slidercustom)
  - [ListBoxCustom](#listboxcustom)
  - [TextBoxCustom](#textboxcustom)
  - [PasswordBoxCustom](#passwordboxcustom)
  - [PasswordRevealCustom](#passwordrevealcustom)
  - [SearchBoxCustom](#searchboxcustom)
  - [NumericUpDownCustom](#numericupdowncustom)
  - [ComboBoxCustom](#comboboxcustom)
  - [RadioButtonCustom](#radiobuttoncustom)
  - [ProgressBarCustom](#progressbarcustom)
  - [CircularProgressBarCustom](#circularprogressbarcustom)
  - [DatePickerCustom](#datepickercustom)
  - [TabControlCustom](#tabcontrolcustom)
  - [ExpanderCustom](#expandercustom)
  - [RatingCustom](#ratingcustom)
  - [FilePickerCustom](#filepickercustom)
  - [ColorPickerCustom](#colorpickercustom)
  - [TimePickerCustom](#timepickercustom)
  - [TagBoxCustom](#tagboxcustom)
  - [ToastCustom](#toastcustom)
  - [AutoCompleteBoxCustom](#autocompleteboxcustom)
  - [SegmentedControlCustom](#segmentedcontrolcustom)
  - [ScrollViewerCustom](#scrollviewercustom)
  - [RangeSliderCustom](#rangeslidercustom)
  - [PaginationCustom](#paginationcustom)
  - [DividerCustom](#dividercustom)
  - [RichTextBoxCustom](#richtextboxcustom)
  - [Validation state (shared)](#validation-state-shared-new-in-v0160)
  - [MessageBoxCustom](#messageboxcustom-new-in-v0160)
- [Events](#events)
- [Use cases (recipes)](#use-cases-recipes)
- [Roadmap after 1.0.0](#roadmap-after-100)
- [Version history](#version-history)
- [Stack and prerequisites](#stack-and-prerequisites)

---

## What is it?

A library of **31 custom WPF controls** in **35 C# files** (one per control + `Common.cs` + `Version.cs` + `ThemeManager.cs` + `DataHelper.cs`), with no external dependencies. The images (eye, magnifier, X) are embedded directly in the file as base64: **the file travels alone**, no image folder needed.

Each control has its own useful properties (rounded corners, neon, help text, icons...) and **keeps normal WPF behavior**: `Style`, `Trigger` and `Binding` work as usual.

| Control | What it is, in one sentence |
| --- | --- |
| `ButtonCustom` | Button with rounded corners, hover and click colors, neon and icon. |
| `CheckBoxCustom` | Styled checkbox: box size, colored check, neon. |
| `ToggleSwitchCustom` | On/off switch with custom colors. |
| `CardCustom` | Card with title, content and neon. |
| `SliderCustom` | Slider with colored track and thumb. |
| `ListBoxCustom` | List with styled selection — even cards inside — and customizable scrollbar. |
| `TextBoxCustom` | Text field with Watermark and neon. |
| `PasswordBoxCustom` | Classic password, aligned on the native `PasswordBox` contract (non-bindable `Password`, `SecurePassword`, `Clear()`). |
| `PasswordRevealCustom` | Password + eye to reveal the text. |
| `SearchBoxCustom` | Search bar: clickable magnifier, X to clear, Watermark, events. |
| `NumericUpDownCustom` | Number with +/− buttons, wheel, arrows and display format. |
| `ComboBoxCustom` | Dropdown list with Watermark, readable selection and customizable scrollbar. |
| `RadioButtonCustom` | Radio button: circle + label, one choice per `GroupName`. |
| `ProgressBarCustom` | Progress bar with colored fill and optional percentage. |
| `CircularProgressBarCustom` | Progress ring: circular track + arc + percentage in the center. |
| `DatePickerCustom` | Date field: keyboard input or calendar, format and Watermark. |
| `TabControlCustom` | Styled tabs: bar position, selected / unselected colors. |
| `ExpanderCustom` | Collapsible section: clickable header and arrow. |
| `RatingCustom` | Star rating, clickable, with half-stars and read-only. |
| `FilePickerCustom` | Pick a file: field + “Browse…” button, Windows dialog. |
| `ColorPickerCustom` | Color picker: preview + palette, R / G / B sliders and Hex field. |
| `TimePickerCustom` | Time field: keyboard input or picker with + / − arrows, format and Watermark. |
| `TagBoxCustom` | Tag field: type a word, Enter or comma, it becomes a chip with an X to remove it. |
| `ToastCustom` | Small message in a corner: title + text, stays until the X or disappears after a while, draining bar, click to close. |
| `AutoCompleteBoxCustom` | Input field with suggestions while typing (filtered Popup, keyboard, choice). Autocomplete works in `SearchBoxCustom` too. |
| `SegmentedControlCustom` | Stuck buttons, one active: filters, view choice, S / M / L size. |
| `ScrollViewerCustom` | Scroll area: fully customizable scrollbar (thumb, track, hover, press, width, corners, opacity, arrows). |
| `RangeSliderCustom` | Two-thumb slider: pick a range (price, age), with bounds that never cross. |
| `PaginationCustom` | Page navigation: numbers + Previous / Next, with “ … ” when there are too many pages. |
| `DividerCustom` | Styled divider: solid line, dashes or dots, with text in the middle if needed. |
| `RichTextBoxCustom` | Rich text field: Word-style toolbar, Markdown reading, search, zoom and word count. |

---

## Using it (3 steps)

**1.** Reference the `CustomObjectWPF` project in your project: right-click your project → **Add** → **Project Reference** → check `CustomObjectWPF`. Or add this in your `.csproj`:

```xml
<ItemGroup>
  <ProjectReference Include="..\CustomObjectWPF\CustomObjectWPF.csproj" />
</ItemGroup>
```

**2.** Add the namespace in your XAML:

```xml
xmlns:custom="clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF"
```

**3.** Use a control:

```xml
<custom:PasswordRevealCustom Password="secret123" Width="320" Height="42"
                             CornerRadius="10" Watermark="Password" />
```

That's it. **No NuGet package, no DLL to copy, no image folder to copy — just a project reference.**

### A complete example (login window)

```xml
<Window x:Class="MonApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:custom="clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF"
        Title="Login" Width="400" Height="300">
    <StackPanel Margin="24" VerticalAlignment="Center">
        <custom:TextBoxCustom Watermark="Username"
                              Height="42" FontSize="16" Margin="0,0,0,12" />
        <custom:PasswordRevealCustom Watermark="Password"
                                    Height="42" FontSize="16" Margin="0,0,0,16" />
        <custom:ButtonCustom Content="Sign in" Height="42" FontSize="16"
                             CornerRadius="10" />
    </StackPanel>
</Window>
```

---

## The showcase (demo)

The `Vitrine/` project shows **all the controls** with navigation: **one page per control, one example per property** (555 examples + 39 code blocks, 42 pages: the home + one page per control, 2 system pages, 7 shared-property pages and the generator), with concrete use cases (quantity, rating out of 10, price, email, phone...). The sidebar groups are collapsible sections (`ExpanderCustom`, expanded by default — new in v54): click a group header to fold it; while you search, groups with results unfold automatically and your folds come back when the search is cleared.

To launch it:

- Open `CustomObject.slnx` in Visual Studio 2022 (the solution: showcase + library), then **F5** (or `dotnet run`).
- The search bar at the top of the sidebar filters the control list (type “pass”: only the passwords remain).
- Click a control in the list (or a home card): its page shows.
- The theme picker is a `ComboBoxCustom` in the sidebar (Light / Dark / Green; Dark is the default at first launch); the whole app theme goes through `ThemeManager` (the `Theme*` resources in `Application.Resources`).
- The showcase is French-only since v59 (its English mode and `LanguageManager` were removed; the library is the public part, the showcase is Samuel's test bench). The controls with their own texts localize themselves: `RichTextBoxCustom` (toolbar tooltips, status-bar counts, spell checker), `FilePickerCustom` (button, dialog texts) and, since v57, `ColorPickerCustom` (“No color” button, Copy/Copied, slider letters) follow `UiLanguage` (or the inherited `Language`), with French, English, German and Spanish texts embedded in the controls, and any other language falls back to English for the texts. Data values, city names and handler names stay in French in both languages (as decided for v50); event history (a toast that was just closed, a search result…) keeps the language of the moment and switches on the next event.
- **At the bottom of each page, a “Code to copy-paste” block**: the control's full XAML, with all its properties (example values = the defaults). You select, copy, paste into your XAML (you just need the `xmlns:custom`, already at the top of the showcase window).
- The example cards are **dark** (the showcase decor): the controls there show their real defaults (white background, black text). Each example only changes the property it shows — the rest is the default.

The showcase is dressed in dark (that's its decor), but **the library's default look hasn't changed**: classic white background, black text, readable on a white theme.

---

## The basic ideas (read once)

### One file per control, standalone

The library is a WPF class library project (`CustomObjectWPF.csproj`, since v39), split into one file per control (`CustomObjectWPF/Model/` folder, since v35): one file per control + `Common.cs` (shared helpers and converters) + `Version.cs` (VERSION + history). The icons (open/closed eye, magnifier, X) are embedded as base64 in the files: if you reference the project in another project, the icons follow, nothing is missing. (The 16x16 toolbox icons, in `CustomObjectWPF/Icons/` since v42, were removed in v53 at Samuel's request: the toolbox shows the default icons.)

To put **your own images** instead of the built-in icons, there's one property per icon (`RevealImage`, `HideImage`, `SearchIcon`, `ClearIcon`, `Icon`). In XAML:

```xml
<custom:SearchBoxCustom SearchIcon="Images/loupe.png" />
```

The PNG must be in your project with **Build Action = Resource**, otherwise the app crashes at startup (the image can't be found).

### The Neon

All controls have the same 3 properties:

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Neon` | `bool` | `False` | Turns the glow on around the control. |
| `NeonRadius` | `double` | `20` | The glow size (the bigger, the more it spreads). |
| `NeonColor` | `Color` | `Cyan` | The glow color. |

```xml
<custom:ButtonCustom Content="Validate" Neon="True" NeonColor="Magenta" NeonRadius="30" />
```

The glow is painted on a layer **behind** the text: the text stays crisp (an effect on the whole control would kill the text smoothing).

### The Badge

28 controls have the same 4 properties: a small badge overlaid on a control corner — a number on a button (3 unread notifications), a green dot on an avatar (online), a “New” label on a card. The badge is centered on the chosen corner: it sticks out by 10 px (half a standard badge about 20 px high). It doesn't catch clicks: a click on its corner clicks the element below.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `BadgeText` | `string` | `null` (no badge) | The badge text (“3”, “99+”, “New”). `null` = no badge at all. Empty (`""`) = a simple dot, a 12 x 12 px circle with no text. |
| `BadgePosition` | `BadgePosition` | `TopRight` | The corner: `TopRight` (default), `TopLeft`, `BottomRight` (the “inline” dot of an avatar), `BottomLeft`. |
| `BadgeBackground` | `Brush` | `null` (= bright red `#FFE53935`) | The badge background. Deliberately non-neutral (exception to RA5.1): it's the expected badge look, readable on light and dark backgrounds. |
| `BadgeForeground` | `Brush` | `null` (= white) | The badge text color. |

```xml
<custom:ButtonCustom Content="Messages" BadgeText="3" Width="140" Height="42" />
<custom:CardCustom Title="New product" BadgeText="New" BadgeBackground="#FF42A227" Width="220" />
```

The badge has pill corners (`CornerRadius` 1000), a Padding of 6,2 in text mode, 11 px bold text, and a 2 px white border (to detach it from a red background or a photo) — these 4 values are fixed, there's no property to change them. In text mode, the badge is at least 20 x 20 px; in dot mode, 12 x 12 px, with no Padding or text. Like the Neon, the rendering is factored into `BadgeHelper` (`Common.cs`): the same badge everywhere, on all 28 controls.

### The Watermark (help text)

11 controls have a Watermark (`TextBoxCustom`, `PasswordBoxCustom`, `PasswordRevealCustom`, `SearchBoxCustom`, `DatePickerCustom`, `FilePickerCustom`, `TimePickerCustom`, `TagBoxCustom`, `AutoCompleteBoxCustom`, `ColorPickerCustom` — the hex field's `HexWatermark` — and `RichTextBoxCustom`): a help text shown when the field is empty, disappearing as soon as you type, and coming back if the field becomes empty again.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Watermark` | `string` | `""` (empty = no help) | The help text. For search, the default is `"Search..."`. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |

Two fixed rules (no property to change them):

- The Watermark is **always a bit transparent (0.6)**, like a real placeholder. The color is chosen with `WatermarkColor`, the transparency is fixed.
- Its size **= the field's font size** (`FontSize`). No separate size property.
- It is **aligned with the caret**: the help text starts exactly where the caret blinks (shifted one Padding to the right, because the field shifts its text internally).

```xml
<custom:TextBoxCustom Watermark="E.g.: jean@email.com" WatermarkColor="DarkBlue" />
```

### Neutral defaults (white theme)

The library assumes everything is on a **white theme, with WPF's default colors**. The defaults are chosen to be readable on a white background:

- **White background + black text by default on the first 12 controls** (button, checkbox, switch, card, slider, list, fields, search, number, dropdown). No control inherits a light color unreadable on a white background.
- **Black** text by default on fields (white background), gray border `#FFABADB3`, base size 200 × 32.
- The Watermark is gray, the cards' title is black.
- The selection in lists is **cyan + black text** (readable), never the system's light blue on a white background.
- The ComboBox dropdown **follows the field when scrolling** (a Popup doesn't do that on its own: the library repositions it).
- The hover veils of the small buttons (eye, X, +/−, ComboBox field) are **gray**, not white: on a white field, a white veil was invisible.

And most default values **block nothing**: they're set without creating a local value, so a `Style`, a `Trigger` or a XAML value takes over, as usual. **Exception: the black text (`Foreground`)** of text controls is set as a local value (otherwise it would inherit the window's light color): to change it, write `Foreground="..."` directly on the control — a `Style` `Setter` doesn't replace it.

### Properties bound TwoWay by default

A `Binding` without `Mode` binds **TwoWay by default** on the value properties below (new coherence in v56 — before, several of them silently stayed OneWay, so a bound source never received the user's changes unless you wrote `Mode=TwoWay`). The table is extracted from the code (`BindsTwoWayByDefault` on the property's metadata):

| Control | Properties bound TwoWay by default |
| --- | --- |
| `ButtonCustom` | `IsSelected` |
| `CircularProgressBarCustom` | `Value` |
| `ColorPickerCustom` | `SelectedColor`, `IsEmpty` |
| `ComboBoxCustom` | `SelectedItem`, `SelectedIndex`, `SelectedValue`, `Text` |
| `DatePickerCustom` | `SelectedDate`, `DisplayDate` |
| `ExpanderCustom` | `IsExpanded` |
| `FilePickerCustom` | `SelectedFilePath` |
| `NumericUpDownCustom` | `Value` |
| `PaginationCustom` | `CurrentPage` |
| `PasswordRevealCustom` | `IsPasswordRevealed` |
| `ProgressBarCustom` | `Value` |
| `RangeSliderCustom` | `LowerValue`, `UpperValue` |
| `RatingCustom` | `Value` |
| `RichTextBoxCustom` | `Text`, `Document` |
| `SegmentedControlCustom` | `SelectedItem`, `SelectedIndex` |
| `TagBoxCustom` | `Tags` |
| `TimePickerCustom` | `SelectedTime`, `IsDropDownOpen` |
| `ToastCustom` | `IsOpen` |

The value properties **inherited from WPF** are TwoWay by default too, as in plain WPF: `SliderCustom.Value` (`RangeBase`), `TextBoxCustom.Text` / `SearchBoxCustom.Text` / `AutoCompleteBoxCustom.Text` (`TextBox`), `ListBoxCustom` and `TabControlCustom` `SelectedItem` / `SelectedIndex` / `SelectedValue` (`Selector`), `CheckBoxCustom` / `ToggleSwitchCustom` / `RadioButtonCustom` `IsChecked` (`ToggleButton`).

Two honest notes:

- `DatePickerCustom.DisplayDate` joined the table in v57: it binds TwoWay by default (the native WPF precedent), and it still **follows** `SelectedDate` (see [DatePickerCustom](#datepickercustom)), so the calendar opens on the chosen month without a second binding. `RichTextBoxCustom.Document` joined in v57 too; `SearchText` stays OneWay (transient UI state, not data).
- Bounded values are **coerced** the RangeBase way: the *effective* value is clamped/rounded, and a TwoWay source receives the effective (displayed) value — never a raw out-of-range one, and the binding is never destroyed by clamping. `RatingCustom` is the visible case: with `AllowHalfIcons="False"`, binding `Value` to 4.5 shows 5 stars and your source is updated to 5. Since v57 this includes `ProgressBarCustom.Value` and `CircularProgressBarCustom.Value` (NaN coerces to `Minimum`).

```xml
<!-- No Mode needed: the source receives every change. -->
<custom:NumericUpDownCustom Value="{Binding Quantity}" Minimum="0" Maximum="99" />
<custom:ComboBoxCustom ItemsSource="{Binding Genres}" SelectedValuePath="Id"
                       SelectedValue="{Binding GenreId}" />
```

### Silent loading (SilentUpdate)

Loading a record into controls used to fire the same events as user gestures — every project ended up writing its own “loading” flag to avoid saves and cascades. `SilentUpdate` (in `Common.cs`, new in v56) is that flag, built into the library:

```csharp
using CustomObjectWPF.Model;

using (SilentUpdate.Begin())
{
    note.Value = film.Note;              // RatingCustom
    editeur.Text = film.Critique;        // RichTextBoxCustom
    dateSortie.SelectedDate = film.Date; // DatePickerCustom
    DataHelper.SetDataValue(carte, "id", film.Id.ToString());
}
// Here the events flow again: the next user gesture raises them as usual.
```

**What still works during the scope**: the property values change (coercion included), bindings circulate (a TwoWay source receives the new value and its setter runs), and each control's internal synchronization follows (counters, previews, swatches, rendering). Only the library's own CLR events raised from dependency-property callbacks are held back.

**Suppressed** (the “echoes” of setting a value): `ValueChanged` (`NumericUpDownCustom`, `RatingCustom`, `ProgressBarCustom`, `CircularProgressBarCustom`, `RangeSliderCustom`), `SelectionChanged` (`ComboBoxCustom`, `SegmentedControlCustom`), `SelectedDateChanged` / `DisplayDateChanged` / `CalendarOpened` / `CalendarClosed` (`DatePickerCustom`), `TimeChanged` and `DropDownOpened` / `DropDownClosed` (`TimePickerCustom`, `ComboBoxCustom`, `ColorPickerCustom`, `AutoCompleteBoxCustom` since v58), `ColorChanged`, `TagsChanged` / `TagAdded` / `TagRemoved`, `PageChanged`, `Expanded` / `Collapsed`, `PasswordChanged`, `IsPasswordRevealedChanged`, `SelectedFilePathChanged`, `Opened` / `Closed` (`ToastCustom`), `DataChanged` (`DataHelper`), `TextChanged` / `SelectionChanged` (`RichTextBoxCustom`).

**Not suppressed** — deliberately, and worth knowing:

- **Gesture-finished events**: `Click`, `DragCompleted` (both sliders), `ColorConfirmed`, `FilePicked`, `Search`, `SearchIconClicked`, `SuggestionChosen` / `SuggestionSelected`, the `ToastCustom` `Click`, `PasteRefused` (a paste refused whole by a ceiling). They come from a gesture, not from setting a value — and no gesture can happen during the scope anyway (it is synchronous, on the UI thread). `ThemeManager.ThemeChanged` (an application action) is not suppressed either.
- **Events inherited from WPF**: `SliderCustom.ValueChanged` (the `RangeBase` routed event), `TextChanged` on `TextBoxCustom` / `SearchBoxCustom` / `AutoCompleteBoxCustom`, `SelectionChanged` on `ListBoxCustom` / `TabControlCustom`, `Checked` / `Unchecked`, `Click`. WPF raises them itself; the library cannot intercept them. Dependency-property change notifications (`AddValueChanged`, bindings, your source's `INotifyPropertyChanged`) also keep flowing.

Rules of use: scopes nest safely (a counter per thread); `Dispose` is idempotent and runs even if the block throws (that's why `using` matters). Keep a scope to the synchronous sets on the UI thread — and since v57, disposing a scope on another thread (an `await` slipped between `Begin` and `Dispose`) still closes it on its creating thread instead of leaving that thread silent forever. `SilentUpdate.IsSilent` tells you whether a scope is open on the current thread. One deliberate limit: `ColorConfirmed` is **not** suppressed during a scope — it is a finished gesture (like `Click`), not a value echo, so a confirmed color choice always reaches your handler.

**Load-order recipe** (the other loading trap, learned in v52): a handler wired in XAML fires during `InitializeComponent`, **before** the fields declared after the control exist. Guard every such handler against null fields:

```csharp
// XAML: <custom:ToggleSwitchCustom Checked="OptActif_Checked" /> placed
// BEFORE the TextBlock it touches in the XAML file.
private void OptActif_Checked(object sender, RoutedEventArgs e)
{
    // During InitializeComponent, txtResultat is still null:
    // the handler already fires. Guard, then act.
    if (txtResultat == null) return;
    txtResultat.Text = "On";
}
```

### The theme system (ThemeManager)

The library provides the **system**; the **themes belong to your application** (Samuel's principle, 2026-12-01). `ThemeManager` keeps a registry of named `Theme` objects (10 brushes each) and applies one by installing its brushes as a merged dictionary in `Application.Current.Resources` under 10 fixed keys — anything bound to them with `{DynamicResource}` follows the change instantly. Themes are therefore **application-wide**: every window shares the active theme, and per-window `ThemeManager` themes are not supported (a window can still override individual brushes locally, but `ApplyTheme` changes the shared keys for all windows). The 10 keys belong to `ThemeManager`: a `Theme*` entry written directly into `Application.Current.Resources` is overwritten by the next `ApplyTheme` (customize a color with `CloneTheme` + `RegisterTheme` instead):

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

**Required `App.xaml` dictionary**: the Visual Studio designer does not run `ApplyTheme`, so without the 10 keys in `App.xaml` it cannot resolve any `{DynamicResource Theme*}` in your windows (designer errors), and the first render before `ApplyTheme` runs has no theme brushes. Declare the dictionary once (Light values below; at runtime the first `ApplyTheme` replaces these direct entries with its merged theme dictionary — the designer keeps using the `App.xaml` values):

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

**Removing or replacing the active theme (v58)**: `RemoveTheme` on the theme currently applied falls back immediately to `DefaultTheme` (the built-in Light) instead of leaving the old brushes on screen, and re-registering a theme under the active name applies it right away. The window always shows a real, registered theme.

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

**Contracts (hardened 2026-12-06)**: name lookups never throw — `ApplyTheme` with an unknown, null or blank name returns `false` and changes nothing, `CloneTheme` returns `null`, `UnregisterTheme` returns `false`; the object overloads throw `ArgumentNullException`/`ArgumentException` on null input. Name matching is case-insensitive and `CurrentName` reports the registry's casing (`ApplyTheme("dark")` → `"Dark"`). `{StaticResource Theme*}` resolves once at XAML load and stays frozen — use `{DynamicResource}` (or `SetResourceReference`) for anything that must follow theme switches. Calling `ApplyTheme` from a `ThemeChanged` handler is safe: re-applying the theme being announced is a no-op, applying another theme queues it (applied and announced after the current event completes), and the queue is capped at 100 switches per outer call so a ping-pong handler cannot freeze the process. A `ThemeChanged` handler that throws no longer blocks the other handlers: every handler runs, then the first exception is rethrown to the caller with the theme already applied. `ApplyTheme` from a layout handler such as `SizeChanged` is safe (resource invalidation queues layout, it does not force it; re-applying the same theme produces no invalidation wave) — still, do not switch themes in a loop from `Measure`/`Arrange`. Calling `ApplyTheme` before the `Application` exists records the theme and installs its resources as soon as the application starts pumping. If your code removes the theme's merged dictionary from `Application.Resources.MergedDictionaries`, the next `ApplyTheme` reinstalls it; foreign entries you placed inside that dictionary (any key type, including `Type`-keyed styles) are carried over on every switch, while the 10 `Theme*` keys always belong to `ThemeManager`. Mutating a registered theme's brush properties in place does not update the installed resources until you re-apply it (or re-register it under the active name, which applies it immediately).

### Data attributes (DataHelper)

`DataHelper` (since v46) sticks HTML-style `name=value` pairs on **any** `DependencyObject` — the library's controls, but also plain WPF `Button`/`TextBox` — through the attached property `DataHelper.Data`. Names are case-insensitive, values are not; a token without `=` becomes a key with an empty value.

```xml
<custom:ButtonCustom local:DataHelper.Data="groupe=menu;priorite=1" />
```

```csharp
DataHelper.GetDataValue(monBouton, "groupe");        // "menu" (null if absent)
DataHelper.SetDataValue(monBouton, "priorite", "2"); // set one pair, others kept
DataHelper.RemoveDataValue(monBouton, "groupe");     // true if it existed
DataHelper.FindByData(maFenetre, "groupe", "menu");  // every object in the group
```

`FindByData` walks the logical tree from the root you give it (XAML-declared objects, even hidden ones; elements generated by a `DataTemplate` are not found). **Bounds**: a `Data` string over 1,000,000 characters (or an invalid JSON form) reads back as an empty dictionary with a `TraceWarning` — never an exception. The rejection is memoized per string instance like successful parses: the warning fires once per instance, later reads return the same cached empty dictionary (a new string instance, even an equal one, warns again). Every change raises `DataChanged` with the touched element, the changed key (`Name`, `null` when the whole data string was replaced), and the old/new values — rewriting the same pairs in another order raises nothing. And `DataChanged` respects `SilentUpdate`: set data inside a silent scope while loading and no event fires (the values are still set).

**Escaping (new in v57)**: names and values may contain `;` and `=` — `SetDataValue` escapes them on write (`\\`, `\;`, `\=`, `\n`, `\r`, `\t`, `\s`, `\uXXXX`) and reads unescape transparently, so `SetDataValue(el, "note", "a;b=c")` reads back exactly `"a;b=c"` (before v57 it was silently corrupted). Leading/trailing spaces in values are preserved. Old strings written before v57 still read the same: a backslash that doesn't start a known escape stays literal. A hand-written `Data` string in XAML keeps working as before — use the escapes only when a hand-written name or value needs a literal `;` or `=`.

---

### Animations (AnimationManager)

New in v0.2.0, corrected in v0.2.1 and v0.2.2 after Samuel's reports (wave 3 ThemeManager transitions; wave 2 generalization; wave 1 pilot): one shared animation engine, one common vocabulary, attached properties per moment available on **every** element. Default is everything off — behavior is exactly as before until you ask. Nothing is imposed.

```xml
<ButtonCustom Content="Send"
              custom:Animations.HoverAnimation="Lift"
              custom:Animations.PressAnimation="Ripple"
              custom:Animations.FocusAnimation="Glow"
              custom:Animations.EntranceAnimation="FadeUp"
              custom:Animations.AnimationDuration="150"
              custom:Animations.AnimationIntensity="1" />
```

- Moments: `EntranceAnimation`, `HoverAnimation`, `PressAnimation`, `FocusAnimation`, `StateChangedAnimation` (default `null`; explicit `"None"` blocks that moment). Settings: `AnimationDuration` (ms, default 150), `AnimationIntensity` (default 1.0), `AnimationEasing` (`EaseOut` default, `EaseIn`, `EaseInOut`, `Linear`, `Bounce`, `Elastic`).
- Catalogue (20 generic, everywhere): `Fade`, `FadeUp`, `SlideIn`, `ZoomIn`, `DropIn`, `Lift`, `Scale`, `Glow`, `Brighten`, `Tilt`, `Press`, `Ripple` (bounded to the control), `RippleOut` (v0.2.2, name to validate: same wave propagating outside the control, bounded to its own radius), `Pulse`, `Bounce`, `Ring`, `Underline`, `Shake`, `Pop`, `Flip` — plus 17 signatures: `CheckDraw`, `Droplet`, `ElasticExpand`, `TiltShine`, `RadioRing`, `StarCascade`, `ToastBounce`, `TabSlide`, `PopupUnfold`, `LiquidWave`, `CometTrail`, `PillSlide`, `PagePop`, `TagPop`, `SearchFocus`, `ThumbGrow`, `FieldFocus`.
- **No default or mandatory animation (v0.2.1 contract)**: a control with no animation property never moves, global switch on or off. Global opt-in: `AnimationManager.EnableDefaults = true` only completes the unset moments of controls you already marked (a moment property, `CustomAnimation`, or `AnimationEnabled="True"`); a mere setting (duration/intensity/easing) does not mark a control. Signatures play only when explicitly given or on a marked control (Button ripple from the click point, CheckBox drawn check, ToggleSwitch droplet thumb, Expander elastic unfold, Card tilt + shine, RadioButton growing dot + expanding ring, Rating star cascade, Toast bounce entrance, TabControl content sliding in the change direction, popups unfolding from their button, ProgressBar scrolling stripes + liquid head, CircularProgressBar comet head + trail, SegmentedControl sliding/stretching pill, Pagination active-number pop, TagBox tag pop, SearchBox rotating magnifier + widening bar, Slider/RangeSlider growing thumbs, field focus ring + underline; ListBox selection Pop, ScrollViewer thumb grow on scroll, Divider line drawing itself, RichTextBox field focus). `AnimationManager.IntensityLevel` = `Subtil` / `Normal` (default) / `Marquant` scales amplitude and duration. A per-control exception always wins: `Animations.AnimationEnabled="False"` blocks everything on that element, `"True"` forces defaults/signature without the global switch.
- Your own animations: level 2, `AnimationRegistry.Register("MyLift", (element, duration) => { ... })` then `HoverAnimation="MyLift"` anywhere; level 3, a free delegate (`Animations.CustomAnimation` / `AnimationManager.PlayCustom`) — plain WPF Storyboards stay available, nothing is blocked. Hostile delegates are contained, never propagated to the host.
- Theme transitions (new in v0.2.0, opt-in): `ThemeManager.TransitionMode` = `None` (default, instant switch, exact current behavior), `Interpolation` (the 10 brushes glide color to color, linear RGB steps evenly spread over the duration, one invalidation wave per frame; `ThemeTransitionDuration` ms, default 250, 0 = classic instant switch even in Interpolation mode, no imposed bound, interruption restarts from the displayed color, a custom gradient brush switches instantly while solid brushes glide, exact theme brushes reinstalled at the end), or `Wave` (water-drop: a circle grows from `ThemeWaveOrigin.Center` or from the click point via `ApplyTheme(name, point)`, new theme inside, old theme outside, wavy geometric border + secondary rings, `ThemeWaveDistortion.Subtle` (current default) or `Strong` to compare visually, `ThemeWaveDuration` 500 ms default, any speed honored, no imposed cap). The wave captures the old display (capped at 4.2 Mpx, even-odd mask, frozen ring pens — fluidity v0.2.1) into a non-clickable adorner over the already-installed new theme — the real state is the new theme during the whole effect, clicks pass through, resizing cancels cleanly, only the active window waves (others switch instantly), open popups/menus are not captured. Fallbacks never block the theme change: capture failure, `ThemeWaveDuration = 0`, reduced motion, or a `ThemeChanging` veto (no animation at all) fall back to instant (the mode decides: `ThemeWaveDuration = 0` in Wave mode is a classic instant switch, never an imposed interpolation). `StopThemeTransition()`, `IsThemeTransitionInProgress`, `IsThemeWaveInProgress` complete the API. Distortion is geometric (border + rings), not a refraction shader — the captured image is not deformed pixel by pixel. Showcase pages: **Themes** and **Animations**.
- Engine rules: opacity and transforms only (ripple/glow/ring/underline via adorner, no layout), clean interruption from the current position, Windows "reduce animations" respected (`AnimationManager.IsReducedMotion`; `ForceReducedMotion` overrides for tests), never animates a disabled control, disabling mid-flight stops and restores. `AnimationManager.Play(element, "Ripple")`, `Stop(element)`, `IsAnimating(element)` and `Catalogue` complete the API. Showcase page: **Animations**.

## Settled behavior contracts (2026-12-06)

These behaviors were reviewed against the code and settled as contracts on 2026-12-06: they are deliberate, tested, and will not change silently before 1.0.0. Where the contract is native WPF parity, it says so.

1. **NaN on numeric values (Slider, NumericUpDown)** — native `RangeBase` parity. `SliderCustom.Value`: NaN is rejected by the base validation — a direct set throws `ArgumentException` and keeps the previous value; a NaN pushed by a Binding falls back to the coerced metadata default (0 clamped into `[Minimum, Maximum]`, i.e. `Minimum` with the usual `Minimum ≥ 0`), exactly like a native Slider. `NumericUpDownCustom` is stricter: `Value`, `Minimum` and `Maximum` accept finite doubles only — NaN and ±∞ are rejected the same way (direct set throws, previous value kept; a Binding NaN falls back to the default 0 coerced to `Minimum`, and the Binding stays alive).
2. **DatePicker reentrancy bound: 10** — a `SelectedDateChanged` (or `DisplayDateChanged`) handler that sets `SelectedDate`/`DisplayDate` again does not loop and never receives a stale event: the re-set is queued, the last value wins, and each event announces last-announced → effective. At most **10 chained events** per initial change (`DisplayDateChanged` and `SelectedDateChanged` share the budget); beyond that, the last value is kept **without an event**, and the next change is announced from the kept value. Re-setting the already-announced value raises nothing.
3. **RichTextBox `TextChanged` on a same-text `Document` set** — replacing `Document` with a different `FlowDocument` instance raises `TextChanged` even when the plain text is identical (a formatting-only change is a real change, and the UIA text event follows). Re-setting the **same** instance raises nothing.
4. **ToggleSwitch UIA role** — the peer is a native CheckBox peer with the Toggle pattern (base parity). `IsChecked = null` displays as Off; toggling from null goes to `true` in two-state mode and to `false` in three-state mode (the native cycle `false → true → null → false`); the UIA `ToggleState` reports `Indeterminate` for null, like the native CheckBox peer.
5. **SegmentedControl UIA name** — an explicit name wins first (`AutomationProperties.Name`, then the `LabeledBy` label); with neither, the container's name falls back to the **selected segment's** text, so a screen reader announces which segment is active.
6. **ListBox selection events (documented residual)** — selection UIA events go through the native `ListBoxAutomationPeer`/`ListBoxItemAutomationPeer` path, keeping grouping and child fidelity. One residual is accepted as native parity: WPF's internal selection-event path indexes items internally (not overridable) and can surface a hostile item's exception exactly like a native ListBox. Every other UIA read path is guarded against hostile items (no consumer `GetHashCode`/`Equals`/`ToString` is executed).
7. **FilePicker UIA write** — a screen reader may set the path through the Value pattern even when `IsEditable` is false (UIA is a legitimate input channel; this deliberately diverges from the native TextBox peer, which refuses). `IsReadOnly` is true only when the control is disabled; a null value throws `ArgumentNullException`. The path is treated exactly like a typed or dialog path: the library validates nothing (no extension, existence, or canonicalization check — see the security note in [FilePickerCustom](#filepickercustom); validation belongs to your app). Paths over 32 767 characters are coerced to `""`.
8. **Expander header templating** — `HeaderTemplate`, `HeaderTemplateSelector` and `HeaderStringFormat` are part of the public API (native `HeaderedContentControl` parity): set them to template a non-text `Header`. They are kept for 1.0.0.
9. **Toast closed `Margin`** — while a toast is closed, its effective `Margin` is 0 (reading `Margin` returns 0, and the closed toast reserves no space, margins included), but the value you set — directly, by Style, or by Binding — is kept and restored on open (plus the stacking offset when stacked). Setting `Margin` while closed is adopted and takes effect at the next open.
10. **ColorPicker UIA name fallback** — if the base name chain throws on hostile content (a throwing label peer or `Content.ToString()`), the peer falls back to the `AutomationProperties.Name` you set (empty when none) instead of letting the exception reach the screen reader. The same guard covers help text and the access key.
11. **RangeSlider thumbs** — the thumbs are the library's own round discs (`CornerRadius` 1000 by default, `ThumbSize` 18) with a keyboard-focus halo ring, not the native Slider thumb shape. Both thumbs are focusable Tab stops with full keyboard support.
12. **RadioButton indeterminate** — `IsChecked = null` shows the filled dot, exactly like checked (native parity; a three-state radio is rare and a distinct visual would be non-standard). `CheckBoxCustom` keeps its distinct indeterminate square.
13. **Paste refusal falls back to text** — paste formats are judged one by one against size caps (text 10 000 000 chars, RTF 20 000 000, image 16 000 000 pixels, XAML 20 000 000 when allowed). A refused format is dropped and the paste falls back to the best kept format (plain text when present) instead of rejecting the whole paste; nothing is pasted only when every format is refused. XAML/XamlPackage are never kept while `AllowXamlPaste` is false (the default), so pasted XAML cannot instantiate arbitrary types; the caps still apply when `AllowXamlPaste` is true. When nothing is pasted (every format refused, or a plain-surface paste exceeding the field capacity), the control raises `PasteRefused` once with the reason (`FieldCapacity` / `GlobalLimit` / `FormatRefused`), the attempted size and the ceiling — a sanitized fallback that inserts something raises nothing.
14. **RichTextBox vertical scrollbar stays `Auto`** — editor and Markdown preview both use `VerticalScrollBarVisibility="Auto"`. For a large document (over 200 blocks or 50 000 characters) the library transiently poses `Visible` before the first measure so WPF formats once instead of twice, then restores `Auto` (skipped when the document is estimated to fit the viewport). There is no permanent visible bar on short documents.
15. **TagBox Tab order (roving tabindex)** — Tab lands on one pill first (the last focused pill, else the first), then on the input field; arrow keys move between pills and the field, Shift+Tab leaves backwards. The control itself is not a Tab stop (`Focusable` stays true, so programmatic `Focus()` still works and is redirected). With no pills, Tab goes straight to the field.
16. **ComboBox wheel while closed** — native parity: with keyboard focus inside a closed `ComboBoxCustom`, the wheel moves the selection (down = next, up = previous, bounded, no wrap; with no selection, down selects the first item and up does nothing — the native asymmetry). The event is handled whenever focus is inside, bounds included, so the page behind never scrolls; open, the wheel scrolls the list; unfocused, the page scrolls. One documented deviation: a synthetic `Delta = 0` changes nothing (the native falls into its "previous" branch; Delta 0 never occurs from a real wheel).
17. **`WheelScrollEnabled` (new)** — the seven scrollable controls (`ScrollViewerCustom`, `ListBoxCustom`, `ComboBoxCustom`, `RichTextBoxCustom`, `SearchBoxCustom`, `AutoCompleteBoxCustom`, `TagBoxCustom`) expose `WheelScrollEnabled` (default `true` = current behavior). `false` disables the library's tunnel wheel arbitration on that control: the event is left to the native base behavior (a `ScrollViewerCustom` still scrolls by its native bubble handling; inner lists no longer pre-empt the page). The closed-ComboBox wheel selection (contract 16) is native bubble behavior and is not gated. `NumericUpDownCustom` keeps its own `IsMouseWheelEnabled`.
18. **Badge announced as ItemStatus** — every badge host's UIA peer reports the badge through `ItemStatus`: a text badge announces its displayed text (256-char display cap), a dot badge (`BadgeText=""`) announces a localized "notification" (FR/EN "notification", DE "Benachrichtigung", ES "notificación"), no badge announces nothing. An `AutomationProperties.ItemStatus` you set wins over the badge (give the dot your own meaning, e.g. "online"). `BadgeText` changes raise the `ItemStatus` property-changed event. ListBox item badges (`ItemBadgeTextPath`) announce the same way per row. The visual pill itself stays out of the Control/Content views (no duplicate announcement).
19. **Icon tint, one pass** — tinting writes directly into the result bitmap's backbuffer (no intermediate copies); the produced pixels are identical (same Bgra32 conversion, alpha kept, transparent pixels untouched, same 4 Mpx cap above which the source shows untinted). Measured on a 256×256 icon: allocations drop from 524 336 to 266 264 bytes per tint.
20. **ComboBox keyboard parity** — `ComboBoxCustom` follows the native ComboBox keyboard contract: one Tab stop for the whole control (editable mode lands in the text field without opening the list), Down/Up move the selection while closed, Left/Right do the same in the non-editable mode with RTL mirroring, Home/End jump to the ends, F4 and Alt+Down/Alt+Up toggle the list, Escape closes it, and type-ahead search selects by prefix (1 s accumulation window, culture-sensitive comparison) without opening. Enter/Space still open the list, as before.
21. **Culture-sensitive text matching and native digits** — suggestion filtering, ComboBox type-ahead and the UIA/display equality checks compare text with the current culture (ordinal first, then `CompareInfo` ignore-case), matching WPF `TextSearch` behavior in cultures such as tr-TR (`I` matches `ı`, `i` matches `İ`). Numeric, date, time and hex inputs accept the culture's native digits (for example Arabic-Indic digits under ar-EG) by normalizing them to ASCII before parsing; display formats stay as documented (dates keep their `/` separators).
22. **Hostile drag-and-drop data** — plain text surfaces probe a drop's `IDataObject` in `PreviewDrop` before WPF's native paste path reads it. If `GetDataPresent`/`GetData` throws, the drop is refused cleanly (`Effects = None`, `PasteRefused` with `FormatRefused` on guarded fields) instead of crashing the host; legitimate text drops and the existing paste caps are unchanged. Dropping files on a text field has no effect, as with a native TextBox.
23. **Single Tab stops on composite fields** — `DatePickerCustom`, `TimePickerCustom` and `ColorPickerCustom` are one Tab stop each: focus lands in the typing field (or on the color field) and typing works immediately; F4 toggles their popup (Escape still cancels the color picker). Their inner buttons remain mouse targets, not extra Tab stops. `CheckBoxCustom`, `RadioButtonCustom` and `ToggleSwitchCustom` recognize access keys in their content (`_Fichier` shows `Fichier` and Alt+F activates), like their native counterparts.

---

## The 31 controls, in detail

> In the tables, **Default** = the value when you set nothing. Base properties inherited from WPF (e.g.: `IsEnabled`, `Width`, `Height`, `FontSize`, `Background`, `BorderBrush`) are not listed: they work as usual.

### ButtonCustom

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
| `IsLoading` | `bool` | `False` | When true, the content is replaced by a spinning arc, and the click is ignored while loading (`IsEnabled` is never forced, and the pressed visual still shows while you hold the button). You set it back to `False` when the action is done. See [IsLoading in action](#isloading-en-action). |
| `IsSelected` | `bool` | `False` | The “selected” state, for chips / filters / homemade tabs (new in v56). Bound TwoWay by default. **Controlled by your application**: the button never toggles itself on click — your `Click` handler (or your binding) sets `IsSelected` on the active chip and clears it on the others. No new event: `Click` + the property are enough. |
| `SelectedBackground` | `Brush` | `null` (= cyan `#FF00D1FF`) | The background while `IsSelected` is true. `null` = the library's selection cyan (same as a selected list row). |
| `SelectedForeground` | `Brush` | `null` (= black) | The text (and monochrome icon tint) while selected. Black reads on the default cyan; if you set a dark `SelectedBackground`, set this too. |
| `SelectedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border while selected. |
| `LoadingColor` | `Brush` | `null` (= `Foreground`) | The spinning arc color (the loading “logo”). By default, it's the text color. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow (see [The Neon](#the-neon)). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:ButtonCustom Content="Validate" Width="140" Height="42" CornerRadius="10" />
<custom:ButtonCustom Content="Search" Icon="Images/loupe.png" IconWidth="24" Height="42" />
<custom:ButtonCustom Content="Delete" HoverBackground="DarkBlue" PressedBackground="DarkRed" />
```

**Filter chips** (new in v56): one `ButtonCustom` per filter, `IsSelected` bound to your view-model — the active chip takes the selection colors, the click just moves the state:

```xml
<custom:ButtonCustom Content="All" IsSelected="{Binding FiltreTous}" Click="Filtre_Click" />
<custom:ButtonCustom Content="Active" IsSelected="{Binding FiltreActifs}" Click="Filtre_Click" />
```

### CheckBoxCustom

A checkbox. The checkmark adapts automatically to the box size.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `IsChecked` | `bool?` | `False` | Checked or not (base WPF property, bindable). The third state (`null`, indeterminate) shows a filled square in the box (since v59, like the native `CheckBox`) instead of looking unchecked; set `IsThreeState="True"` to let clicks cycle through it. |
| `CheckColor` | `Brush` | Black | The checkmark color (and the indeterminate square's fill). |
| `BoxSize` | `double` | `14` | The box size (side, in px). |
| `BoxSpacing` | `double` | `5` | The spacing between the box and the label. |
| `BorderHover` | `Brush` | Blue `#FF2997DE` | The box border color on hover. |
| `CornerRadius` | `CornerRadius` | `0` (square) | The box's rounded corners. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:CheckBoxCustom Content="Remember me" IsChecked="True" CheckColor="Green" />
<custom:CheckBoxCustom Content="Big box" BoxSize="28" BoxSpacing="20" />
```

### ToggleSwitchCustom

An on/off switch. The thumb slides from one side to the other.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `IsChecked` | `bool?` | `False` | On or off (base WPF property, bindable). |
| `InvertOnOff` | `bool` | `False` | Rotates the whole switch 180° without changing `IsChecked` (reworked in v58 — before, it swapped the looks): the ON side keeps its color, images and content, but the thumb goes to the left and the label/badge move to the left too, text upright. `IsChecked`, events and binding are untouched. |
| `OnBrush` | `Brush` | Cyan `#FF00D1FF` | The track color when on. |
| `OffBrush` | `Brush` | Dark gray `#FF555555` | The track color when off. |
| `ThumbBrush` | `Brush` | White | The thumb color (the circle). |
| `OnTrackImage` | `ImageSource` | `null` (= `OnBrush`) | The track image when on (replaces the color). |
| `OffTrackImage` | `ImageSource` | `null` (= `OffBrush`) | The track image when off. |
| `OnThumbImage` | `ImageSource` | `null` (= `ThumbBrush`) | The thumb image when on. |
| `OffThumbImage` | `ImageSource` | `null` (= `ThumbBrush`) | The thumb image when off. |
| `OnContent` | `object` | `null` (= `Content`) | The text on the right when on (e.g.: “On”). |
| `OffContent` | `object` | `null` (= `Content`) | The text on the right when off (e.g.: “Off”). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:ToggleSwitchCustom IsChecked="True" OnBrush="Green" OffBrush="Red" ThumbBrush="Yellow" />
```

**Day / night images** (day when off, night when on): the 4 images together. The track image is clipped by the pill shape, the thumb's by the circle.

```xml
<custom:ToggleSwitchCustom OffTrackImage="Images/jour.png" OnTrackImage="Images/nuit.png" OffThumbImage="Images/soleil.png" OnThumbImage="Images/lune.png" />
```

You can set only part of them: just the track images (the thumb stays white), or just the thumb's (the track keeps its colors). A `null` image = the color for that state.

### CardCustom

A card: a panel with an optional title and any content (text, image, button, list...). Useful to structure sections.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Title` | `string` | `""` (no title) | The card title. Empty = no title shown. |
| `TitleForeground` | `Brush` | Black | The title color. |
| `TitleFontSize` | `double` | `14` | The title size. |
| `TitleFontWeight` | `FontWeight` | `SemiBold` | The title weight (`Normal`, `SemiBold`, `Bold`...). |
| `HeaderBackground` | `Brush` | `null` (no band) | The band color behind the title. `null` = no band, the title sits on the card background. The band follows the card's rounded corners (`CornerRadius`). |
| `CornerRadius` | `CornerRadius` | `0` (square) | The card's rounded corners. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:CardCustom Title="Settings" CornerRadius="10" Width="320">
    <StackPanel>
        <TextBlock Text="Card content..." />
        <custom:ButtonCustom Content="Save" />
    </StackPanel>
</custom:CardCustom>
```

### SliderCustom

A slider (track + thumb). The value, minimum and maximum are the base properties of WPF's `Slider` (`Value`, `Minimum`, `Maximum`, `SmallChange`, `LargeChange`).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | The current value (WPF base, bindable). |
| `Minimum` / `Maximum` | `double` | `0` / `100` | The bounds (WPF base). |
| `TrackBrush` | `Brush` | Dark gray `#FF555555` | The track color. |
| `ThumbBrush` | `Brush` | Cyan `#FF00D1FF` | The thumb color. |
| `TrackHeight` | `double` | `6` | The track thickness (in px). |
| `ThumbSize` | `double` | `18` | The thumb size. |
| `TrackCornerRadius` | `CornerRadius` | `1000` (pill) | The track shape: `0` = rectangle, big value = pill. |
| `ThumbCornerRadius` | `CornerRadius` | `1000` (round) | The thumb shape: `0` = square, big value = round. |
| `CornerRadius` | `CornerRadius?` | `null` | One radius for track AND thumb (new in v58): when set, it wins over `TrackCornerRadius` / `ThumbCornerRadius`; `null` = the two fine settings rule. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |
| `ValueTooltip` | `bool` | `False` | Shows a bubble with the value while dragging the thumb (drag only). The bubble is centered above the thumb (repositioned on each move). |
| `ValueTooltipFormat` | `string` | `"0.##"` | The value format in the bubble (e.g.: `"0.0"`, `"0 %"`). `"0.##"` = 2 decimals max, so no mega-float shows while dragging. `null` = the value as-is. An invalid format is ignored. |
| `ValueTooltipBackground` | `Brush` | very dark gray `#FF333333` | The bubble background. |
| `ValueTooltipForeground` | `Brush` | white | The bubble text color. |
| `DragCompleted` | event | — | Fires **once, when you release the thumb** after a drag (new in v56) — the event to save/filter once at the end of the gesture instead of reacting to every intermediate `ValueChanged`. Args are WPF's `DragCompletedEventArgs` (`e.Canceled`, total movement); the final value is in `Value`. A click on the thumb without moving also fires it (movement 0, like WPF's `Thumb`); a track click and the keyboard arrows do **not** (listen to `ValueChanged` for those). It is a gesture event: `SilentUpdate` never suppresses it. |

**NaN-safe snapping (v57)**: the value-snapping math guards NaN — a NaN `Value` or `TickFrequency="Infinity"` no longer leaves the thumb position NaN.

**Track click (v59)**: clicking the track honors the base `IsMoveToPointEnabled` property, like the native `Slider`. By default (`False`) the value steps by `LargeChange` toward the clicked point (snapping to the next tick when `IsSnapToTickEnabled` is on); with `IsMoveToPointEnabled="True"` it jumps straight to the clicked point. `IsDirectionReversed` and right-to-left flow are honored in both modes.

**TwoWay coercion (v59)**: setting `Value` outside the bounds writes the clamped effective value back to a TwoWay source — even when the effective value doesn't change (setting 150 while already at 100 re-sends 100). The native `Slider` keeps the out-of-range value in the source; `SliderCustom` aligns with the library's other range controls (`ProgressBarCustom`, `NumericUpDownCustom`, `RangeSliderCustom`, `RatingCustom`, `PaginationCustom`). `ValueChanged` still only carries effective values.

```xml
<custom:SliderCustom Value="30" Minimum="0" Maximum="100" Width="320" />
<custom:SliderCustom Value="8" Minimum="0" Maximum="10" TrackBrush="DarkBlue" ThumbBrush="Red" />
```

### ListBoxCustom

A list. The selection is styled, and rows can hold anything (text, or even cards).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` | The items list (WPF base). |
| `SelectedItem` | `object` | `null` | The chosen item (WPF base, bindable). |
| `CornerRadius` | `CornerRadius` | `10` | The list's rounded corners. |
| `ItemCornerRadius` | `CornerRadius` | `8` | Each row's rounded corners. |
| `SelectedItemBackground` | `Brush` | Cyan `#FF00D1FF` | The chosen row's background. |
| `SelectedItemForeground` | `Brush` | Black | The chosen row's text. |
| `SelectedItemBorderBrush` | `Brush` | Cyan `#FF00D1FF` | The chosen row's border. |
| `EmptyText` | `string` | `""` (nothing) | The text shown in the center when the list is empty (e.g.: “No items”). Empty = nothing shows. |
| `EmptyContent` | `object` | `null` (nothing) | Rich empty state (new in v0.1.60): any content (text, panel, button…) shown centered when the list is empty. Wins over `EmptyText` when non-null; detached as soon as items arrive. Optional — `null` (default) shows nothing extra. |
| `EmptyContentTemplate` | `DataTemplate` | `null` | Template for `EmptyContent` when it is data rather than a visual. |
| `ItemBadgeTextPath` | `string` | `null` (no per-row badge) | The property path on **each item** that gives its row badge text (new in v56) — every row shows its own badge (same look as the control badge), bound to that path on the row's data. `null` value = no badge on that row; anything else = the text (an empty or whitespace-only path means no per-row badge at all — fixed in v58, it used to show the item's `ToString`) (a number shows as-is — use `null`, not `0`, to hide a counter). Nested paths work (`"Badge.Texte"`). Brushes and corner come from the control's `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` / `BadgePosition`. An invalid path just leaves the badges hidden. Limit: the per-row badges live in the default row template — replacing `ItemContainerStyle` with your own removes them. |
| `ItemHoverBackground` | `Brush` | `null` (= light blue `#FFE5F1FB`) | The row background while the mouse hovers it (new in v58). `null` keeps the historical light blue; set it per theme (e.g. `{DynamicResource ThemeSurface}`) for dark windows. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | same as `ScrollViewerCustom` | The scrollbar of the list — the same 12 properties as `ScrollViewerCustom` (thumb, track, hover, press, width, corners, opacity, arrows, track corners, arrow colors), same names and defaults. See [ScrollViewerCustom](#scrollviewercustom) for the details. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for this list (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

Hovering a row shows a very light blue background and the text turns **black** (readable on the light background, even if the list text is white, like the navigation). **When you hover an already selected row, its selection stays** (its background and text): hover never hides the selection, so white text on a dark blue background stays readable.

```xml
<custom:ListBoxCustom Width="320" Height="180" SelectedItem="Code">
    <ListBoxItem>Documents</ListBoxItem>
    <ListBoxItem>Images</ListBoxItem>
    <ListBoxItem>Code</ListBoxItem>
</custom:ListBoxCustom>
```

**Cards in the list** (good to know): rows can hold `CardCustom` — a row's content can be anything, and `SelectedItem` gives you the selected object directly.

```xml
<custom:ListBoxCustom Width="320">
    <ListBoxItem><custom:CardCustom Title="Rapport.docx" CornerRadius="8" /></ListBoxItem>
    <ListBoxItem><custom:CardCustom Title="Budget.xlsx" CornerRadius="8" /></ListBoxItem>
</custom:ListBoxCustom>
```

### TextBoxCustom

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
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |
| `InputMask` | `string` | `null` (no mask) | The input mask (regex): the text must match the pattern in full (e.g. phone `\d{3}-\d{3}-\d{4}`, postal code `[A-Za-z]\d[A-Za-z] \d[A-Za-z]\d`). Typing is never blocked, only validated. Since v57 the pattern runs with a 100 ms timeout (a pathological pattern like `(a+)+$` marks the text invalid instead of freezing the UI) and must match strictly from start to end (`\A…\z`: a trailing newline no longer sneaks through). The same hardening applies to the passwords' `CustomRegex`. |
| `IsValid` | `bool` | `True` | True when the text matches the mask (or when there's no mask). **Read-only**: computed on each text change and at load. An empty field is always valid. |
| `ErrorMessage` | `string` | `null` (= “Invalid format”) | The message shown under the field when the text is invalid. If the mask is malformed, the message is “Invalid mask”. |
| `ErrorBorderBrush` | `Brush` | `null` (= red) | The border color when the text is invalid. |
| `ErrorBorderThickness` | `Thickness?` | `null` (= `BorderThickness`) | The border thickness when the text is invalid. `null` = the field's `BorderThickness`: the border changes color, not thickness. The field doesn't change size. |
| `ErrorForeground` | `Brush` | `null` (= red) | The error message color under the field. |
| `ShowErrorMessage` | `bool` | `True` | Shows the message under the field or not. False = the border still turns red, but no message. |

```xml
<custom:TextBoxCustom Text="Hello" Watermark="Type your name..." CornerRadius="20" />
<custom:TextBoxCustom Watermark="E.g.: jean@email.com" WatermarkColor="DarkBlue" MaxLength="10" />
```

### PasswordBoxCustom

A classic password. In WPF, `PasswordBox` is **sealed** (you can't inherit from it), so it's a wrapper (`Control`) around a real `PasswordBox`. Since v59 the password contract matches the native one exactly: `Password` is a plain CLR property, **not bindable** — there is no `PasswordProperty`, so a `Binding` on it has no effect and the plain text never travels into a binding source. Read it in code, react to `PasswordChanged`, take a `SecurePassword` copy for real secrets, empty the field with `Clear()`. Internally the password lives in a `SecureString`; the unavoidable transient strings (the `Password` getter, the inner field, the regex match) are documented on the property. `MaxLength` constrains typing and pasting only: a longer password set in code is kept whole (the native precedent).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Password` | `string` | `""` | The password. **Not bindable** (v59, like the native `PasswordBox`): read/write in code only, never `null` (setting `null` empties the field). Setting the same value raises nothing. |
| `SecurePassword` | `SecureString` | — | A defensive copy of the password (read-only property): each read returns an independent copy you own (`using`/`Dispose`); changing it never touches the control. |
| `Clear()` | method | — | Empties the field (inner field included), like `PasswordBox.Clear()`. Raises `PasswordChanged` only if the field was not already empty. |
| `PasswordChar` | `char` | `•` | The character shown instead of the letters. |
| `MaxLength` | `int` | `0` (= unlimited) | The max length. |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus. |
| `Watermark` | `string` | `""` (no help) | The help text when the field is empty. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:PasswordBoxCustom Password="secret" Watermark="Password" />
<custom:PasswordBoxCustom Password="1234" PasswordChar="*" MaxLength="4" Watermark="PIN code" />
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

### PasswordRevealCustom

The fusion of both: a password + an eye button to reveal the text. Both fields (masked and visible) share the same visual properties, so **the field doesn't change its look when you switch**.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Password` | `string` | `""` | The password. **Not bindable** (v59, like the native `PasswordBox`): read/write in code only, never `null`. The inner text field holds the plain text only while revealed — masking (and `Clear()`) wipes its text and its undo history. |
| `SecurePassword` | `SecureString` | — | A defensive copy of the password (read-only property), same contract as `PasswordBoxCustom`. |
| `Clear()` | method | — | Empties both inner fields (undo history included). Raises `PasswordChanged` only if the field was not already empty. |
| `IsPasswordRevealed` | `bool` | `False` | The switch: `True` = visible text, `False` = masked. Read and change in code (`get`/`set`); TwoWay by default since v56, so a bound “show password” checkbox stays in sync with the eye. |
| `RevealOnHover` | `bool` | `False` | The password reveals while the mouse hovers the field (no click). When `True`, the eye disappears (it's useless). The hover reveal writes through `SetCurrentValue` (v56 fix): it updates a TwoWay-bound source instead of destroying the binding. |
| `ShowPasswordStrength` | `bool` | `False` | Shows 4 segments under the field: the password strength. False by default (you have to turn it on, like Neon). The strength is also readable in code: `Strength` (`PasswordStrength` enum: `Weak` / `Fair` / `Good` / `Strong`) — e.g.: `if (password.Strength >= PasswordStrength.Good)` to check your standard. Since v57 the strength counts Unicode letters (accented letters are letters — `É` is uppercase) and an emoji counts as one character. |
| `PasswordChar` | `char` | `•` | The character shown instead of the letters. |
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
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:PasswordRevealCustom Password="secret" Watermark="Password" />
<custom:PasswordRevealCustom Password="secret" IsPasswordRevealed="True" EyeColor="Red" EyeHoverColor="Orange" />
<custom:PasswordRevealCustom Password="secret" RevealImage="Images/oeil-ouvert.png" HideImage="Images/oeil-ferme.png" />
```

**In code** (the switch):

```csharp
// Read: is the password visible?
bool visible = pwd.IsPasswordRevealed;
// Change: show the password in plain text.
pwd.IsPasswordRevealed = true;
```

**Revealed mode and the clipboard (read this)**: while the password is revealed, the field behaves like a plain text box — Copy, Cut and drag-and-drop put the **plain text** on the clipboard, where the Windows clipboard history (Win+V) and cloud clipboard sync can keep it. The native masked `PasswordBox` blocks Copy/Cut; `PasswordRevealCustom` deliberately does **not** block them in revealed mode, because revealing the password to copy it is a legitimate use. Masking wipes the inner field's text and undo history, but it cannot wipe a copy the user already made. If your app handles high-value secrets, treat revealed mode as plain text exposure and prefer `PasswordBoxCustom` (always masked, native clipboard behavior).

### SearchBoxCustom

A search bar: a magnifier on the left, an X to clear (it only appears when there's text), a Watermark, and two events.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Watermark` | `string` | `"Search..."` | The help text when the bar is empty. |
| `SearchDelay` | `int` | `0` (immediate) | Debounce in milliseconds (new in v0.1.60, clamped 0–10 000): typing refilters only after this pause. Enter, the magnifier, choosing a suggestion and `TextChanged` are never delayed. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |
| `IconColor` | `Brush` | `null` (= `Foreground`) | The magnifier color. |
| `IconHoverColor` | `Brush` | `null` | The magnifier color on hover. |
| `ClearIconColor` | `Brush` | `null` (= `IconColor`, else `Foreground`) | The X color. |
| `ClearIconHoverColor` | `Brush` | `null` | The X color on hover. |
| `SearchIconHoverBackground` | `Brush` | `null` (= gray veil) | The background behind the magnifier on hover (it follows the bar's rounded corners). `Transparent` = no hover. |
| `ClearIconHoverBackground` | `Brush` | `null` (= gray veil) | The background behind the X on hover (it follows the bar's rounded corners). |
| `SearchIcon` | `ImageSource` | Magnifier (built-in) | Your own image instead of the magnifier (null = no icon). |
| `ClearIcon` | `ImageSource` | X (built-in) | Your own image instead of the X (null = no icon). |
| `CornerRadius` | `CornerRadius` | `10` | The bar's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the bar has focus. |
| `DropdownBackground` | `Brush` | `null` (= `SuggestionBackground`, white) | The dropdown frame background (the box around the list). |
| `DropdownBorderBrush` | `Brush` | `null` (= the field's `BorderBrush`, gray `#FFABADB3`) | The dropdown frame border color. |
| `DropdownBorderThickness` | `Thickness` | `1` | The dropdown frame border thickness. |
| `DropdownCornerRadius` | `CornerRadius?` | `null` (= the field's `CornerRadius`, `10`) | The dropdown frame's rounded corners. |
| `SuggestionHoverBackground` | `Brush` | Very light blue `#FFE5F1FB` | A suggestion's background when the mouse is over it. |
| `SuggestionHoverForeground` | `Brush` | Black | A suggestion's text color when the mouse is over it. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | same as `ScrollViewerCustom` | The scrollbar of the suggestions list — the same 12 properties as `ScrollViewerCustom` (thumb, track, hover, press, width, corners, opacity, arrows, track corners, arrow colors), same names and defaults. See [ScrollViewerCustom](#scrollviewercustom) for the details. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for this list (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

The default icons are **black** (like the eyes): `IconColor` / `ClearIconColor` tint them. A custom image keeps its own colors (it's not tinted).

**Suggestion source cap (v59)**: materializing the suggestions source stops at **100 000 items** (same cap in `AutoCompleteBoxCustom`). A hostile or broken source whose enumerator never ends would otherwise freeze the UI thread forever; native WPF has no such cap, this is a deliberate safety bound. Legitimate sources of 100 000 items stay fully usable.

```xml
<custom:SearchBoxCustom Watermark="Search for a document..." />
<custom:SearchBoxCustom Text="test" IconColor="DarkBlue" ClearIconColor="Red" />
<custom:SearchBoxCustom SearchIcon="Images/loupe.png" ClearIcon="Images/x.png" />
<custom:SearchBoxCustom SearchIconHoverBackground="LightBlue" ClearIconHoverBackground="LightCoral" />
```

**Working search** (filter a list live):

```xml
<custom:SearchBoxCustom x:Name="search" Watermark="Search for a document..." Search="Search_Search" />
<ListBox x:Name="resultats" />
```

```csharp
private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
{
    resultats.ItemsSource = _documents
        .Where(d => d.Contains(recherche.Text, StringComparison.OrdinalIgnoreCase))
        .ToList();
}

// Enter = Search event.
private void Recherche_Search(object sender, RoutedEventArgs e)
{
    MessageBox.Show($"Search started for “{recherche.Text}”.");
}
```

### NumericUpDownCustom

A number with +/− buttons, mouse wheel and arrows. Holding a button = repeat. An invalid number = back to the last value.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | The current value (bindable, TwoWay by default since v56 — buttons, wheel, arrows and typing all reach your source without `Mode=TwoWay`). Coerced between `Minimum` and `Maximum` the RangeBase way: the binding survives clamping, and negative values stay possible when `Minimum` allows them. Typed thousands separators are accepted at commit since v57 (`"1,000"` in en-US, `"1 000"` in fr-FR). |
| `Minimum` | `double` | `0` | The lower bound. |
| `Maximum` | `double` | `100` | The upper bound. |
| `Increment` | `double` | `1` | The step (+/−, wheel, arrows). |
| `Format` | `string` | `null` (= raw number) | The display format: `"0.00"` (2 decimals), `"C2"` (price), `"0' %'"` (percentage). Display only: when typing, you type the raw number. An invalid format no longer crashes the first display (v57): the raw number is shown instead. |
| `Symbols` | `StepSymbols` | `Triangles` | The +/− button symbols, like `Visibility` in WPF: predefined options, not free text. `Triangles` = `"▲"` / `"▼"` (default), `PlusMinus` = `"+"` / `"-"`, `Chevrons` = `"˄"` / `"˅"`, `Arrows` = `"↑"` / `"↓"`. |
| `Prefix` | `string` | `null` (nothing) | Text shown **before** the number (e.g.: `"$"`, `"≈"`). Display only: when typing, you just type the number. |
| `Suffix` | `string` | `null` (nothing) | Text shown **after** the number (e.g.: `"kg"`, `"%"`, `"€"`). Display only: when typing, you just type the number. |
| `ShowUpDownButtons` | `bool` | `True` | Are the + / − buttons visible? `False` = just the field (wheel and keyboard only). |
| `IsMouseWheelEnabled` | `bool` | `True` | Does the wheel change the value? `False` = the wheel is ignored (it scrolls the page instead of the number). |
| `ShowButtonsOnHover` | `bool` | `False` | The + / − buttons only appear when the mouse hovers the field (and disappear when it leaves). |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:NumericUpDownCustom Value="5" Minimum="0" Maximum="20" />
<custom:NumericUpDownCustom Value="9.99" Minimum="0" Maximum="100" Increment="0.5" Format="C2" />
<custom:NumericUpDownCustom Value="50" Minimum="0" Maximum="100" Increment="5" Format="0' %'" />
<custom:NumericUpDownCustom Value="25" Minimum="0" Maximum="120" />
<custom:NumericUpDownCustom Value="5" Symbols="PlusMinus" />
<custom:NumericUpDownCustom Value="5" Symbols="Chevrons" />
```

### ComboBoxCustom

A dropdown list. The list is a `Popup` (a floating window): it follows the field when scrolling, closes on Enter / Escape / click elsewhere, and you can navigate with arrows from the opening. The field text is bound to the control's `Foreground` (black by default), and **when you hover an already selected item in the list, its selection stays** (like for the ListBox).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` | The choices list. |
| `SelectedItem` | `object` | `null` | The chosen item (bindable, TwoWay by default since v56 — before, the doc promised it but the binding silently stayed OneWay). Setting an item that is not in the list keeps it as the choice with `SelectedIndex = -1` (WPF precedent): if the item arrives later, the index syncs itself. Replacing `ItemsSource` with a list that no longer contains it clears the selection instead. |
| `SelectedIndex` | `int` | `-1` (nothing chosen) | The chosen item's position in `ItemsSource` (0 = first), TwoWay by default (new in v56). Setting a valid index chooses that item; `-1` or an out-of-range index clears the selection. The index always counts the **full** `ItemsSource` — the editable-mode filter never shifts it. |
| `SelectedValue` | `object` | `null` | The chosen item's value, extracted by `SelectedValuePath` (e.g. a category `Id`), TwoWay by default (new in v56). Reading: the path's value on `SelectedItem` (the item itself if the path is empty, `null` if nothing is chosen). Writing: the first item whose path value equals the set value becomes the choice; no match (or `null`) clears the selection. The comparison is a strict `Equals`: an `int` id does not match the string `"3"` — bind an `int` to an `int`. |
| `SelectedValuePath` | `string` | `""` (the item itself) | The property path that gives `SelectedValue` for each item (new in v56): simple (`"Id"`), dotted (`"Genre.Id"`) or with an indexer (`"Extra[note]"`) — public properties and `string`/`int` indexers, null-safe (a missing link gives `null`, no crash). Changing the path recomputes `SelectedValue` without changing the selection. |
| `DisplayMemberPath` | `string` | `null` | The property to show when the choices are objects (e.g.: `"Nom"`). |
| `Watermark` | `string` | `"Choose..."` | The text when nothing is chosen. `Placeholder` is a synced alias (same value, both names work). |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The Watermark color. `PlaceholderColor` is a synced alias. |
| `MaxDropDownHeight` | `double` | `200` | The list's max height (it scrolls beyond). |
| `IsDropDownOpen` | `bool` | `False` | Opens/closes the list (bindable, in code). |
| `IsEditable` | `bool` | `False` | The field is editable: you can type in it to filter the list (the text filters the choices, case-insensitive). The `Watermark` shows in gray in the field while it's empty (watermark) — the field is empty when nothing is chosen, the `Watermark` is never written there as text. The arrow always unrolls the full list. |
| `Text` | `string` | `""` | The field's text (new in v58, TwoWay by default): the selected item's display text, or what the user typed in editable mode. Setting it updates the field; typing updates it. |
| `SelectedItemBackground` | `Brush` | Cyan `#FF00D1FF` | The chosen item's background in the list. |
| `SelectedItemForeground` | `Brush` | Black | The chosen item's text in the list. |
| `SelectedItemBorderBrush` | `Brush` | Cyan `#FF00D1FF` | The chosen item's border in the list. |
| `CornerRadius` | `CornerRadius` | `10` | The field **and** list frame's rounded corners — rows follow this radius too (no more rectangle inside the rectangle). |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus (kept while the list is open). |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | same as `ScrollViewerCustom` | The scrollbar of the dropdown list — the same 12 properties as `ScrollViewerCustom` (thumb, track, hover, press, width, corners, opacity, arrows, track corners, arrow colors), same names and defaults. See [ScrollViewerCustom](#scrollviewercustom) for the details. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for this list (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `ExposeItemsToAutomationWhenClosed` | `bool` | `True` | Are the items exposed to accessibility clients (UIA) while the list is closed? `True` (default, current behavior): one virtual item peer per visible choice, closed or open, like the native `Selector` — a screen reader can browse and pick without opening. `False` (opt-in for very large lists): no item peer is exposed while closed (only the edit field in editable mode); opening exposes every item as usual, closing removes them again. Under a real accessibility client, every source/selection change on a closed list makes the client re-read all item peers (~0.11 ms per item measured: 100,000 items ≈ 11 s per change); with `False` that cost drops to near zero and is only paid on opening. Selection (keyboard, closed wheel, code, binding), the `Value`, `Selection`, `ExpandCollapse` and `ItemContainer` patterns (`FindItemByProperty` still searches on explicit client request), and item peers a client already holds all keep working while closed. Toggling the property while closed notifies clients (the tree is re-read); toggling while open takes effect on closing. Set `False` before a huge `ItemsSource` to skip the first walk; switching back to `True` while closed re-exposes everything at once (the client's re-read is paid once). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:ComboBoxCustom ItemsSource="{Binding Categories}" SelectedItem="{Binding CategorieChoisie}" DisplayMemberPath="Nom" Watermark="Choose a category..." />
<custom:ComboBoxCustom x:Name="combo" Watermark="Choose..." IsDropDownOpen="True" />
<custom:ComboBoxCustom ItemsSource="{Binding Genres}" DisplayMemberPath="Nom" SelectedValuePath="Id" SelectedValue="{Binding GenreId}" />
```

**Accessibility (UIA)**: with the list closed, the control exposes one virtual item peer per visible choice (like the native `Selector`), so a screen reader can browse and pick without opening the list. Enumerating those peers is O(n) in the number of choices — inherent to the UIA tree shape, same as native WPF — but the visible-index set is cached (recomputed only when items or filter change) and `PositionInSet` / `SizeOfSet` are O(1) reads, so reading every item's position stays linear overall, not quadratic. For very large lists, `ExposeItemsToAutomationWhenClosed = False` (opt-in, default `True` = the behavior above) exposes no item peer while closed — the per-change client re-read of every item disappears — and restores the full exposure on opening; selection, keyboard and the `Value`/`Selection`/`ItemContainer` patterns are unaffected.

**Selection, kept in sync three ways**: `SelectedItem`, `SelectedIndex` and `SelectedValue` always agree (one central synchronization, new in v56) — set any of the three, by click, code or binding, and the other two follow. Requests made before the items exist (XAML attribute order) are kept pending and applied when `ItemsSource` arrives. An `ObservableCollection` is watched: adding the chosen item syncs its index, removing it clears the selection. The editable filter no longer destroys the selection while you type. Since v57, `SelectionChanged` fires on **index** changes, duplicates included: moving from the first `"a"` to the second `"a"` raises the event (the WPF `Selector` precedent). Out-of-list sets keep each control's WPF precedent (confirmed in v57): an out-of-range `SelectedIndex`/`SelectedValue` clears the ComboBox selection (a directly-set `SelectedItem` is kept pending, see above), while `SegmentedControlCustom` clamps to the nearest segment.

**With objects** (the shown text comes from the `Nom` property):

```csharp
public record Categorie(string Nom);
combo.ItemsSource = new List<Categorie> { new("Documents"), new("Images"), new("Code") };
```

```xml
<custom:ComboBoxCustom x:Name="combo" DisplayMemberPath="Nom" />
```

---

### RadioButtonCustom

A radio button: a circle + a label. One choice possible in a group: radios sharing the same `GroupName` (property inherited from `RadioButton`) uncheck each other.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `GroupName` | `string` | `""` | The group name (base WPF property). Radios in the same group exclude each other. |
| `IsChecked` | `bool?` | `False` | Checked or not (base WPF property, bindable). The indeterminate state (`null`) shows the center dot, exactly like the native `RadioButton` (since v59) — so indeterminate and checked look alike, as in base WPF. |
| `CheckColor` | `Brush` | Black | The dot color in the circle center when checked. |
| `BoxSize` | `double` | `16` | The circle size, in px. The center dot grows with it (half of `BoxSize`: 8 px for 16, 12 px for 24). |
| `BoxSpacing` | `double` | `5` | The space between the circle and the text, in px. |
| `BorderHover` | `Brush` | `#FF2997DE` | The circle border color on hover. |
| `HoverBackground` | `Brush` | `null` (= `Background`) | The circle background on hover. `null` = the circle keeps its `Background`. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:RadioButtonCustom Content="Small" GroupName="Size" IsChecked="True" />
<custom:RadioButtonCustom Content="Medium" GroupName="Size" />
<custom:RadioButtonCustom Content="Large" GroupName="Size" />
```

### ProgressBarCustom

A progress bar: a track + a fill + an optional centered percentage. For downloads, loading, goals.

**Basic use**: you set `Maximum` (the value worth 100%, e.g.: the file's total size) then you update `Value` in code (`myBar.Value = 75;`) — the bar fills on its own. For a download: `Maximum` = the total size in bytes, `Value` = the bytes received.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | The current value (bindable, TwoWay by default since v56 — this control is a `Control`, not a `RangeBase`, so the flag had to be added explicitly). The value is **coerced** between `Minimum` and `Maximum` since v57 (NaN becomes `Minimum`): reading `Value` back gives the effective value — set 150 with `Maximum` 100 and you read 100 — and a TwoWay source receives the effective value too. |
| `Minimum` | `double` | `0` | The lower bound. |
| `Maximum` | `double` | `100` | The upper bound (the value worth 100 %). If `Maximum` = `Minimum`, the bar is empty. |
| `TrackBrush` | `Brush` | `#FF555555` | The track color (the background). |
| `FillBrush` | `Brush` | Cyan `#FF00D1FF` | The fill color. |
| `CornerRadius` | `CornerRadius` | `6` (rectangle, slightly rounded corners) | The bar's rounded corners (track + fill). `0` = sharp rectangle, `1000` = pill (the old default). |
| `ShowPercentage` | `bool` | `False` | Shows the percentage in the bar center (rounded to the integer: “42 %”). |
| `IsIndeterminate` | `bool` | `False` | Loading mode (new in v56, back from v32 — it was removed in v38): an animated block slides back and forth along the track, no % (`Value` is ignored visually). For a load whose duration is unknown. Same name and behavior as `CircularProgressBarCustom.IsIndeterminate` and WPF's `ProgressBar`. The animation stops when the control is unloaded. |
| `PercentageForeground` | `Brush` | Black | The percentage text color. |
| `BarHeight` | `double` | `18` | The bar height, in px. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:ProgressBarCustom Value="42" Maximum="100" ShowPercentage="True" Width="300" />
<custom:ProgressBarCustom Value="30" Maximum="50" FillBrush="Green" TrackBrush="#FFDDDDDD" />
```

### CircularProgressBarCustom

A progress ring: a circular track + a fill arc + an optional percentage in the center. For downloads, loading, goals — when a bar isn't enough and you want a round indicator.

**Basic use**: you set `Maximum` (the value worth 100%, e.g.: the file's total size) then you update `Value` in code (`myRing.Value = 75;`) — the arc fills on its own. For a download: `Maximum` = the total size in bytes, `Value` = the bytes received. `Value` is bindable both ways (TwoWay by default): a `Slider` can drive the ring by binding, or by `ValueChanged` in code-behind.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | The current value (bindable, TwoWay). Coerced between `Minimum` and `Maximum` since v57 (NaN becomes `Minimum`), like `ProgressBarCustom`: the value you read back is the effective one. |
| `Minimum` | `double` | `0` | The lower bound. |
| `Maximum` | `double` | `100` | The upper bound (the value worth 100 %). If `Maximum` = `Minimum`, the ring is empty (no division by zero). |
| `TrackBrush` | `Brush` | `null` → gray `#FF555555` | The track color (the background circle). |
| `FillBrush` | `Brush` | `null` → cyan `#FF00D1FF` | The fill arc color. |
| `RingThickness` | `double` | `8` | The ring thickness, in px. |
| `StartAngle` | `double` | `-90` (at the top) | The arc's start angle, in degrees, clockwise. `0` = right, `90` = down. |
| `ShowPercentage` | `bool` | `True` | Shows the percentage in the ring center (rounded to the integer: “42 %”). |
| `IsIndeterminate` | `bool` | `False` | Loading mode: a spinning arc, no % (the `Value` is ignored). For a load whose duration is unknown. Same animation as `ButtonCustom.IsLoading` (redone in v34, the old Storyboard didn't spin). |
| `PercentageForeground` | `Brush` | Black | The percentage text color. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow (on the track, the text stays sharp). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

**Size**: 120x120 by default. The ring adapts to the control size — set `Width` / `Height` in XAML to change (base WPF properties). The center text follows `FontSize` (inherited): for a big ring, set `FontSize="24"` for example.

**No `CornerRadius`**: a ring has no corners — the property doesn't exist on this control, on purpose (note in the `.cs`, RA4.5.a). **No `Watermark`** either: a help text makes no sense on a progress indicator (RA4.5).

```xml
<custom:CircularProgressBarCustom Value="42" Maximum="100" ShowPercentage="True" />
<custom:CircularProgressBarCustom Value="30" Maximum="50" FillBrush="Green" TrackBrush="#FFDDDDDD" RingThickness="16" />
<custom:CircularProgressBarCustom Value="75" ShowPercentage="False" Width="180" Height="180" FontSize="24" />
```

### DatePickerCustom

A date field: type the date on the keyboard, or click the calendar icon to pick in the calendar (a real WPF `Calendar`). The typed date is validated when you leave the field or on Enter (`DateFormat` format, otherwise free date); an invalid date restores the already selected date (not today's), and an **empty field clears the date** (`SelectedDate` becomes `null`).

**Background with an image**: no property needed — the inherited `Background` accepts an `ImageBrush`. The image is clipped to the field's rounded corners:

```xml
<custom:DatePickerCustom>
    <custom:DatePickerCustom.Background>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </custom:DatePickerCustom.Background>
</custom:DatePickerCustom>
```

**Calendar background with an image**: same thing, but on `CalendarBackground` (it's the background of the Popup that opens, not the field):

```xml
<custom:DatePickerCustom>
    <custom:DatePickerCustom.CalendarBackground>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </custom:DatePickerCustom.CalendarBackground>
</custom:DatePickerCustom>
```

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `SelectedDate` | `DateTime?` | `null` (no date) | The chosen date, to read or set in code (bindable, TwoWay by default since v56). A typed date is committed at midnight since v57 (typing `18/11/2026 14:30` gives the date at 00:00). |
| `DisplayDate` | `DateTime` | Today | The month shown in the calendar. **It follows `SelectedDate`** (new in v56, like the native WPF `DatePicker`): when `SelectedDate` changes to a date in another month — calendar click, typed date, code or binding — `DisplayDate` moves to it (via `SetCurrentValue`, so a binding on `DisplayDate` survives), so setting `SelectedDate` to 1972 opens the calendar on 1972, not on the current month. An explicit `DisplayDate` set afterwards (code, XAML, binding, calendar arrows) wins until the next `SelectedDate` change; opening the calendar does not overwrite it. Clearing `SelectedDate` (`null`) does not move `DisplayDate`. `DisplayDate` binds TwoWay by default since v57 (the native WPF precedent). |
| `DateFormat` | `string` | `"dd/MM/yyyy"` | The format of the date shown in the field. An invalid format no longer crashes the first display (v57): a default format is used instead. |
| `Watermark` | `string` | `""` (no help) | The help text when no date is chosen. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | The week's first day in the calendar = the **first column** (`Monday`: Mon. Tue. Wed… ; `Sunday`: Sun. Mon. Tue…). In English, Sunday is the first day by default — with the default (Monday), the calendar already looks different from a classic English one. |
| `CalendarIconColor` | `Brush` | `null` (= `Foreground`) | The calendar icon color (the small calendar right of the field). |
| `CalendarBackground` | `Brush` | `null` (white) | The background of the calendar that opens (the Popup). The calendar itself follows this background too (no more white border when you change the color). Also accepts an image (`ImageBrush`), like the field background. |
| `IsDropDownOpen` | `bool` | `False` | Opens/closes the calendar (bindable, in code). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:DatePickerCustom SelectedDate="2026-12-25" DateFormat="dd/MM/yyyy" Watermark="Choose a date..." />
```

### TabControlCustom

Tabs: a tab bar + a content area. It's a real WPF `TabControl` underneath (all behavior is inherited: `Items`, `SelectedIndex` / `SelectedItem`, `SelectionChanged`, keyboard/arrows) — only the style is redone.

**How it works**: you add tabs in XAML with `<TabItem Header="...">...</TabItem>`. The selected tab shows, the others are hidden. To change tabs in code: `SelectedIndex = 1;` (0 = the first) or `SelectedItem = monOnglet;`. `TabPosition` puts the bar on top (`Top`, default), at the bottom (`Bottom`), on the left (`Left`) or on the right (`Right`) — on the left and right, the tabs are vertical. Tab headers are guarded against hostile header objects (a throwing `ToString()` cannot crash layout); setting a `HeaderTemplate` on an explicit `TabItem` — in XAML or dynamically in code — makes the template win cleanly, with no Data-binding trace in your Visual Studio output (the guarded selector is withdrawn before the template reaches the header presenter, and restored when the template is removed).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `TabPosition` | `TabPosition` | `Top` | The tab bar position: `Top` / `Bottom` / `Left` / `Right` (like `Visibility`: predefined options). |
| `TabCornerRadius` | `CornerRadius` | `8` | The tabs' and content area's rounded corners. |
| `SelectedTabBackground` | `Brush` | Cyan `#FF00D1FF` | The selected tab's background. |
| `SelectedTabForeground` | `Brush` | Black | The selected tab's text. |
| `UnselectedTabBackground` | `Brush` | `#FF2D2D2D` | The unselected tabs' background. |
| `UnselectedTabForeground` | `Brush` | White | The unselected tabs' text. |
| `TabBorderBrush` | `Brush` | `#FF404040` | The tabs' border. |
| `ContentBackground` | `Brush` | White | The content area's background. |
| `ContentBorderBrush` | `Brush` | `#FF404040` | The content area's border. |
| `TabPadding` | `Thickness` | `12,6` | Each tab's inner margin. |
| `TabFontSize` | `double` | `14` | The tabs' text size. |
| `TabFontWeight` | `FontWeight` | `Normal` | The tabs' text weight (`Normal`, `Bold`, `SemiBold`…). |
| `TabHeight` | `double` | `32` | The tabs' height, in px. Tabs are no longer cut off. |
| `TabBackground` | `Brush` | `null` (transparent) | The tab bar background. `null` is really transparent since v58 (before, a white fallback painted behind the tabs). |
| `CornerRadius` | `CornerRadius?` | `null` | One radius for the outer corners (new in v58): when set, it wins over `TabCornerRadius` for the outer frame; `null` = `TabCornerRadius` rules. |
| `TabSpacing` | `double` | `4` | The space between two tabs, in px, **in the bar's direction**: left and right of each tab in `Top` / `Bottom`, top and bottom in `Left` / `Right` (the tab size isn't touched, they're no longer cut off). |
| `SelectedTabBorderBrush` | `Brush` | `null` (= `TabBorderBrush`) | The selected tab's border. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow (on the content area, not on the tabs). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:TabControlCustom TabPosition="Top" SelectedTabBackground="#FF00D1FF">
    <TabItem Header="Home">
        <TextBlock Text="Welcome to the home page." />
    </TabItem>
    <TabItem Header="Settings">
        <TextBlock Text="Here, the settings." />
    </TabItem>
</custom:TabControlCustom>
```

### ExpanderCustom

A collapsible section: a clickable header (title + ▸ / ▾ arrow) and content that expands / collapses. For settings, details, advanced sections.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Header` | `object` | `null` | The header title (text or content). |
| `HeaderTemplate` / `HeaderTemplateSelector` / `HeaderStringFormat` | `DataTemplate` / `DataTemplateSelector` / `string` | `null` | Template, selector and string format for a non-text `Header` (native `HeaderedContentControl` parity, settled 2026-12-06). |
| `HeaderBackground` | `Brush` | `null` (transparent) | The header band color. |
| `HeaderForeground` | `Brush` | Black | The header text color. |
| `HeaderHoverBackground` | `Brush` | `null` (= light gray veil) | The header band color while the mouse hovers it (new in v56). `null` keeps the previous light veil — the default look doesn't change; a set color replaces the veil exactly. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`, then `HeaderForeground`) | The header's keyboard-focus border color (new in v56). The header is now focusable: Tab reaches it, Enter/Space expands/collapses like the WPF `Expander`, and the focus ring shows for keyboard focus only (not on mouse click). |
| `HeaderFontSize` | `double` | `14` | The header text size. |
| `HeaderFontWeight` | `FontWeight` | `SemiBold` | The header text weight. |
| `IsExpanded` | `bool` | `False` | Expanded or collapsed (bindable, two-way). Read and change in code. |
| `ExpandDirection` | `ExpandDirection` | `Down` | The expand direction: `Down` (content opens under the header) or `Up` (above). |
| `ArrowColor` | `Brush` | Black | The arrow color (▸ / ▾ / ▴). |
| `ContentPadding` | `Thickness` | `0,8,0,0` | The margin around the expanded content. |
| `CornerRadius` | `CornerRadius` | `10` | The section's rounded corners. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:ExpanderCustom Header="Details" IsExpanded="True">
    <TextBlock Text="The hidden content." />
</custom:ExpanderCustom>
```

### RatingCustom

A star rating: click a star to pick the rating, hover to preview (HoverBrush). For reviews, polls, favorites. The stars are drawn in code (no image): they follow IconSize.

**Basic use**: you set `Maximum` (the number of stars) then you read or set `Value` in code (`myRating.Value = 4;` — the stars follow on their own). To get the rating when the user clicks, listen to `ValueChanged`.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | The current rating (bindable both ways). Coerced to 0–Maximum and rounded to the integer (or to 0.5 if `AllowHalfIcons`) the RangeBase way: the *effective* value is clamped but a TwoWay binding is never destroyed by clamping (new in v54). A NaN becomes 0. |
| `Maximum` | `int` | `5` | The star count (minimum 1). If `Maximum` drops below `Value`, `Value` is clamped. |
| `AllowHalfIcons` | `bool` | `False` | Allows half-icons: click on the left half of an icon = +0.5. |
| `IsReadOnly` | `bool` | `False` | Display only: no click, no hover preview, no keyboard. |
| `IconSize` | `double` | `24` | One icon's size, in px (width = height). |
| `IconSpacing` | `double` | `4` | The horizontal spacing between two icons, in px (no spacing after the last one). |
| `IconShape` | `RatingShape` | `Star` | The icon shape: `Star` (star), `Heart` (heart), `Circle` (circle), `Diamond` (diamond), `Chili` (chili), `Flame` (flame), `Lightning` (lightning). For something other than ranking (hearts for favorites, chilis for spice level). |
| `FilledBrush` | `Brush` | `null` = gold | The filled stars' color. |
| `EmptyBrush` | `Brush` | `null` = light gray | The empty stars' color. |
| `HoverBrush` | `Brush` | `null` = `FilledBrush`, else gold | The hover preview color. |
| `IconColor` | `Brush` | `null` | Tints the **filled** part of the icons (new in v58, same idea as `ButtonCustom.IconColor`): precedence is `FilledBrush` ?? `IconColor` ?? gold (hover: `HoverBrush` ?? `FilledBrush` ?? `IconColor` ?? gold). The empty part keeps `EmptyBrush`. On a partial icon (half star), only the filled fraction takes the tint. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow around the stars. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |
| `ValueChanged` | event | — | Fires when `Value` changes (click, keyboard, or code), with the old and new value. |

**No `CornerRadius` (on purpose, RA4.5.a)**: this control has no rectangle to round (only stars). **No `Watermark` (RA4.5)**: there's no text to type. **No default `Foreground` / `Background`**: the stars have their own neutral fallbacks (gold / light gray) and the background stays transparent so the whole surface catches clicks. **`BorderBrush` = each icon's outline** (`null` by default = no outline), `BorderThickness` = its thickness (1 if `BorderBrush` is set but thickness is 0) — it follows the icon's shape, even a heart.

**Keyboard** (in addition to the mouse): right / up arrows = +1 (or +0.5 with `AllowHalfIcons`), left / down arrows = −1, Home = 0, End = `Maximum`. Blocked when `IsReadOnly`.

**Rounding — what your source sees** (verified in v56): `Value` is coerced — clamped to 0–`Maximum` and snapped (to the integer, or to 0.5 with `AllowHalfIcons`; 0.5 rounds up, so 4.5 becomes 5 without half-icons). The coerced value is the effective value everywhere: the stars show it, `ValueChanged` reports it, and a TwoWay-bound source is updated **to the displayed value**, never left holding a raw 4.5 the user can't see. Switching `AllowHalfIcons` from true to false re-snaps (3.5 becomes 4) and raises `ValueChanged` if the effective value moved.

```xml
<custom:RatingCustom Value="3" Maximum="5" />
<custom:RatingCustom Value="3.5" Maximum="5" AllowHalfIcons="True" />
<custom:RatingCustom Value="4" IsReadOnly="True" />
<custom:RatingCustom Value="4" FilledBrush="Orange" EmptyBrush="#FF777777" HoverBrush="Red" ValueChanged="MaNote_ValueChanged" />
<custom:RatingCustom Value="4" IconShape="Heart" BorderBrush="Red" BorderThickness="2" />
<custom:RatingCustom Value="3" IconShape="Chili" /> <!-- chili, flame: IconShape="Flame", lightning: IconShape="Lightning" -->
```

```csharp
// In code: set the rating, or get it.
maNote.Value = 4;
double note = maNote.Value;

// React when the user clicks a star.
private void MaNote_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
{
    txtResultat.Text = "Note : " + e.NewValue;
}
```

### FilePickerCustom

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
| `NeonColor` | `Color` | `Cyan` | The glow color. |
| `NeonRadius` | `double` | `20` | The glow size. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

Properties inherited from `Control` (already in WPF, no duplicate — RA4.1): `Background` (white by default), `BorderBrush` (`#FFABADB3`), `BorderThickness` (`1`), `Foreground` (black by default — set with `SetValue`, RA5.4: a XAML attribute takes over, a `Style` `Setter` doesn't), `FontSize`, `Padding`, `IsEnabled`.

```xml
<custom:FilePickerCustom Watermark="No file chosen" FilePicked="MonPicker_FilePicked" />
<custom:FilePickerCustom Filter="Images|*.png;*.jpg;*.jpeg" DialogTitle="Choose an image" />
<custom:FilePickerCustom Mode="Save" DialogTitle="Save as..." Filter="Text|*.txt|All files|*.*" />
<custom:FilePickerCustom ButtonContent="Choose..." IsEditable="True" />
<custom:FilePickerCustom Mode="Save" DefaultExt="json" Filter="JSON files|*.json" />
<custom:FilePickerCustom Mode="Save" ShowTextBox="False" ButtonContent="Save as..." />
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

### ColorPickerCustom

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
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

**Events:** `ColorChanged` — fired when the color changes, wherever the change comes from (palette, slider, Hex field, code or binding). `e.OldColor` / `e.NewColor` give the old and new colors. Raised once per change. `ColorConfirmed` (new in v56) — fired **once, when the Popup closes with a choice**: `e.OldColor` / `e.NewColor` are the colors at opening and at closing, `e.OldIsEmpty` / `e.IsEmpty` the empty states (clearing the color counts as a choice). This is the “save once” event, where `ColorChanged` fires on every slider step. `DropDownOpened` / `DropDownClosed` (new in v56) — the Popup opens/closes, like the WPF `ComboBox`.

**Escape cancels** (behavior change in v56): pressing Escape in the Popup now **restores the color (and empty state) from when the Popup opened** and closes without `ColorConfirmed` — slider moves made in between are undone. Before v56, Escape closed the Popup but kept the in-between changes. Closing any other way (click outside, swatch pick, Enter in the Hex field) confirms. (Confirmed as the intended behavior in v57.)

**No `Watermark` on the main field — on purpose** (RA4.5.a): with `AllowEmpty` off the field always shows a color (preview + hex); with the empty state on, the crossed checkerboard preview *is* the “nothing chosen” signal. The Watermark is on the Popup's Hex field (`HexWatermark`).

```xml
<custom:ColorPickerCustom SelectedColor="Red" Width="320" Height="42" />
<custom:ColorPickerCustom x:Name="picker" SelectedColor="#FF00D1FF" ColorChanged="Picker_ColorChanged" />
<custom:ColorPickerCustom AllowEmpty="True" IsEmpty="{Binding SansCouleur}" ColorConfirmed="Picker_ColorConfirmed" />
```

**Get the value in XAML** (another control's background follows the color — you need the converter, as a window resource):

```xml
<Window.Resources>
    <custom:ColorToBrushConverter x:Key="CouleurVersPinceau" />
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

### TimePickerCustom

A time field: type the time on the keyboard, or click the clock icon to pick
with the + / − arrows (hours and minutes) in the picker that opens (a `Popup`).
The `DatePickerCustom` counterpart, for times. The typed time is validated when you
leave the field or on Enter (`TimeFormat` format, otherwise free time); an invalid
time restores the already selected time (not 00:00), and an **empty field clears the time**
(`SelectedTime` becomes `null`). In the field, the keyboard up / down arrows
change the minutes by one step (`MinuteStep`).

**Background with an image**: no property needed — the inherited `Background` accepts a
`ImageBrush`. The image is clipped to the field's rounded corners:

```xml
<custom:TimePickerCustom>
    <custom:TimePickerCustom.Background>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </custom:TimePickerCustom.Background>
</custom:TimePickerCustom>
```

**Picker background with an image**: same thing, but on `PopupBackground` (it's the
background of the Popup that opens, not the field):

```xml
<custom:TimePickerCustom>
    <custom:TimePickerCustom.PopupBackground>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </custom:TimePickerCustom.PopupBackground>
</custom:TimePickerCustom>
```

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `SelectedTime` | `TimeSpan?` | `null` (no time) | The chosen time, to read or set in code (bindable, two-way). Typed input outside [0, 24 h) is **rejected** at commit since v57 (the text stays, `SelectedTime` unchanged — the `DatePickerCustom` precedent); `"14h30"` is accepted. A `SelectedTime` set in code is not coerced, but the display normalizes modulo 24 h (25:00 shows 01:00) instead of crashing. |
| `TimeFormat` | `string` | `"HH:mm"` | The format of the time shown in the field. `"HH:mm:ss"` also shows seconds, `"hh:mm tt"` switches to 12 h (02:30 PM). The format goes through `DateTime` (in `InvariantCulture`): `TimeSpan` only accepts `"hh"` and would crash on `"HH"`. |
| `Watermark` | `string` | `""` (no help) | The help text when no time is chosen. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |
| `CornerRadius` | `CornerRadius` | `10` | The field's and picker frame's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus (kept while the picker is open). |
| `ClockIconColor` | `Brush` | `null` (= `Foreground`) | The clock icon color (the small clock right of the field). |
| `PopupBackground` | `Brush` | `null` (white) | The time picker background that opens (the Popup). Also accepts an image (`ImageBrush`), like the field background. |
| `IsDropDownOpen` | `bool` | `False` | Opens/closes the picker (bindable, in code). |
| `MinuteStep` | `int` | `1` | The minute arrows' step, in minutes (1 = one minute at a time, 15 = quarter-hours). Clamped to 1..60 when used. |
| `HourStep` | `int` | `1` | The hour arrows' step, in hours (new in v0.1.60; wraps modulo 24, minutes kept). Respected as-is, like `MinuteStep`. |
| `SecondStep` | `int` | `1` | The second arrows' step, in seconds (new in v0.1.60; carries into minutes/hours). Respected as-is, like `MillisecondStep`. |
| `PopupForeground` | `Brush` | `null` (= `Foreground`) | The text color in the time picker (the Popup: numbers and “:” / “.” separators, ▲ / ▼ arrows included). |
| `MillisecondStep` | `int` | `100` | The millisecond arrows' step, in milliseconds (100 = a tenth of a second at a time). Clamped to 1..1000 when used. Only useful if the format includes milliseconds (`"fff"`). |
| `HoverBackground` | `Brush` | `null` (= `Background`) | The field background when the mouse hovers it. |
| `HoverBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The field border color when the mouse hovers it. |
| `ClockButtonHoverBackground` | `Brush` | `null` (= a light gray veil) | The clock button background when the mouse hovers it. |
| `ButtonCornerRadius` | `CornerRadius` | `6` | The clock button's rounded corners (also the ▲ / ▼ arrows of the Popup). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

```xml
<custom:TimePickerCustom SelectedTime="14:30:00" TimeFormat="HH:mm" Watermark="Choose a time..." />
```

**Events:** `TimeChanged` — fired when the time changes (picker arrows,
keyboard input, up / down arrows in the field, or code), with the old and the
new time (`TimeSpan?`, `null` = no time). `DropDownOpened` / `DropDownClosed`
(new in v56, like the WPF `ComboBox`) — the picker opens/closes (clock button,
outside click, code or binding). `DropDownClosed` is the “save once” moment:
`TimeChanged` fires on every arrow step, the close fires once.

**The arrows wrap around**: 23 + 1 h = 00 h, 23:59 + 1 min = 00:00. When nothing is
selected, the picker shows 00:00 as a starting point (just the display,
`SelectedTime` stays `null` until you touch an arrow).

**Seconds and milliseconds**: when the `TimeFormat` holds them (`"HH:mm:ss"`, `"HH:mm:ss.fff"`), the Popup adds a seconds column (arrows by 1 s) and a milliseconds column (arrows by `MillisecondStep`, 100 ms by default). Otherwise, they're kept as-is when using the arrows (they're only editable by typing in the field).

**What the control deliberately does NOT have (RA4.5.a):** no `IsReadOnly` (like the
`DatePickerCustom`: you lock it with `IsEnabled = False`); no `PressedBackground` (the clock button's hover color is `ClockButtonHoverBackground`, the field's is `HoverBackground`); no `DisplayTime` (the `DisplayDate`
equivalent of the `DatePickerCustom`: the Popup has no “displayed month”, it always shows
the chosen time, or 00:00 if nothing is chosen); no `ShowSeconds` (the seconds don't
show only if `TimeFormat` contains them).
### TagBoxCustom

A tag field (chips): you type a word, Enter or comma, and the word becomes a chip with an X to remove it. Backspace on the empty field removes the last tag. The field clears after each add (only if at least one tag was added). If you paste “flour, sugar, butter” then Enter, the comma splits: that's 3 tags at once. The field grows taller when the chips wrap onto several lines.

**Basic use**: you set `Watermark` (the help text), then you read `Tags` in code (`foreach (string tag in myTagBox.Tags)`) to save the tags — for example a document's categories, in a database. To react to each add / remove, listen to `TagAdded` / `TagRemoved` (`e.Tag` = the tag).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Tags` | `ObservableCollection<string>` | empty collection | The tags list (bindable both ways). You can add / remove in code, the chips rebuild themselves. Each control has its own collection. |
| `Watermark` | `string` | `""` | Help text when there are no tags and the field is empty. |
| `WatermarkColor` | `Brush` | gray `#FF808080` | The help text color (always a bit transparent, opacity 0.6). |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= BorderBrush) | Border when the field has focus. |
| `TagBackground` | `Brush` | `null` = light gray | The chips' background. |
| `TagForeground` | `Brush` | `null` = Foreground | The chips' text color (and their X). |
| `TagCornerRadius` | `CornerRadius` | `6` | The chips' rounded corners (6 by default — less round than the pill; 1000 = pill). |
| `TagSpacing` | `double` | `6` | Spacing between two chips (in px), and between the last chip and the field. |
| `AllowDuplicates` | `bool` | `False` | True = the same tag twice accepted. False = the duplicate is refused (the text stays in the field). Exact comparison (case-sensitive). |
| `MaxTags` | `int` | `0` | Maximum number of tags. 0 = unlimited. Beyond that, the tag is refused (the text stays in the field). Only applied by `TryAddTag` (keyboard): a direct `Tags.Add` in code bypasses the limit. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | same as `ScrollViewerCustom` | The scrollbar of the tag field — the same 12 properties as `ScrollViewerCustom` (thumb, track, hover, press, width, corners, opacity, arrows, track corners, arrow colors), same names and defaults. See [ScrollViewerCustom](#scrollviewercustom) for the details. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for this list (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow around the field. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |
| `TagAdded` / `TagRemoved` | events | — | Fire when a tag is added / removed (keyboard, chip X, or `Tags.Add` / `Tags.Remove` in code), with `e.Tag`. |
| `TagsChanged` | event | — | Fires once per collection change (new in v56): `e.Action` (`Add` / `Remove` / `Replace` / `Move` / `Reset`), `e.AddedTags`, `e.RemovedTags`. Unlike `TagAdded`/`TagRemoved`, it also covers `Tags.Clear()` and replacing the whole `Tags` collection (`Reset`, with the removed tags listed) — the one event to listen to for “save the list now”. |

**No `ShowClearButton` (on purpose, RA4.5.a)**: each chip already has its own X; a global X would clear all tags at once. To clear everything in code: `myTagBox.Tags.Clear()`. **No `Text` / `InputText` property (on purpose)**: the text being typed is transient, it becomes a tag on Enter or comma; `Tags` is the only source of truth. **No `IsReadOnly` (on purpose)**: not asked for v37 — `IsEnabled = False` grays the control out for display only.

**Keyboard**: Enter or comma = adds the tag, Backspace on an empty field = removes the last tag. Focus goes to the input field when you click anywhere on the control (or with Tab). **Input veto parity**: if an ancestor marks `PreviewTextInput` as handled (the canonical WPF input veto, e.g. a numeric-only filter on the window), the comma does not commit a tag — exactly like a native `TextBox`, where the same veto keeps the character out (no `TextInput` is raised). The control deliberately does not listen with `handledEventsToo`: committing against your explicit veto would diverge from native behavior.

```xml
<custom:TagBoxCustom Watermark="Add a tag..." />
<custom:TagBoxCustom Watermark="Categories..." TagBackground="#FFD6EAF8" TagForeground="#FF1A5276" TagCornerRadius="6" TagAdded="MesTags_TagAdded" />
```

```csharp
// In code: add, remove, or read all the tags.
bool added = myTagBox.TryAddTag("C#"); // false if duplicate (AllowDuplicates = False) or MaxTags limit reached
myTagBox.Tags.Remove("WPF");
foreach (string tag in myTagBox.Tags) { /* save tag to the database... */ }

// React to each add / remove.
private void MesTags_TagAdded(object sender, TagEventArgs e)
{
    txtResultat.Text = "Added: " + e.Tag;
}
```

**Application case — a document's categories (RépertoireDeCode):** one `TagBoxCustom` replaces a ListBox + a TextBox + an “Add” button + a “Remove” button. You type the category, Enter, it's filed; the X removes. On save, you read `Tags` and record each category. See the showcase's `TagBoxCustom` page (“A document's categories” card).
### ToastCustom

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
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow around the toast. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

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
<custom:ToastCustom Title="File saved" Message="Your document is saved." Duration="4" IsOpen="True" />
<custom:ToastCustom Title="Error" Message="Could not open the file." Duration="0" Background="#FFFDE8E8" TitleForeground="Red" IsOpen="True" />
<custom:ToastCustom Title="Reminder" Message="Top right." Position="TopRight" Duration="8" IsOpen="True" />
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
### AutoCompleteBoxCustom

An input field that suggests options as you type. It's a
`TextBox` (it inherits from it, like `SearchBoxCustom`) with a
suggestion list in a `Popup` below, filtered on each keystroke, case-
insensitive. Empty field = all suggestions (up to `MaxSuggestions`): you
see the choices from the focus. Up/Down arrows to navigate (the first
suggestion is highlighted right away), Enter to pick, Escape to close,
click a suggestion to pick it; Down when the list is closed
reopens it. The Popup follows the field when scrolling and closes on click elsewhere.
Picking a suggestion sets the `Text` (caret at the end) and raises
`SuggestionSelected` with the chosen object (`e.Suggestion`).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Text` | `string` | `""` | The field text (inherited from `TextBox`, bindable both ways). THE property to read to get the value. |
| `ItemsSource` | `IEnumerable` | `null` | The items list to suggest. Without it, no suggestions: the field is a normal `TextBox`. Set in code (`myField.ItemsSource = cities;`). |
| `DisplayMemberPath` | `string` | `null` (= `ToString()`) | The property to show for each item (e.g. `"Nom"`), when the list contains objects. Dotted paths work since v57 (`"Genre.Nom"`), and a getter that throws yields an empty text instead of crashing the filtering. |
| `FilterMode` | `AutoCompleteFilterMode` | `Contains` | How the text filters: `Contains` (the suggestion contains the text) or `StartsWith` (it starts with the text). |
| `MaxSuggestions` | `int` | `0` (= no limit) | The max number of suggestions shown. A negative number = no limit, like 0. |
| `IsDropDownOpen` | `bool` | `False` | Opens/closes the suggestions list (bindable, in code). |
| `MaxDropDownHeight` | `double` | `200` | The list's max height (beyond that, it scrolls). |
| `Watermark` | `string` | `"Type to search..."` | The help text when the field is empty. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |
| `CornerRadius` | `CornerRadius` | `10` | The field's and list's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus (kept while the list is open). |
| `SuggestionBackground` | `Brush` | White | A suggestion's background in the list. |
| `SuggestionForeground` | `Brush` | Black | A suggestion's text color. |
| `SelectedSuggestionBackground` | `Brush` | Cyan `#FF00D1FF` | The highlighted suggestion's background (arrows / mouse). |
| `SelectedSuggestionForeground` | `Brush` | Black | The highlighted suggestion's text color. |
| `DropdownBackground` | `Brush` | `null` (= `SuggestionBackground`, white) | The dropdown frame background (the box around the list). |
| `DropdownBorderBrush` | `Brush` | `null` (= the field's `BorderBrush`, gray `#FFABADB3`) | The dropdown frame border color. |
| `DropdownBorderThickness` | `Thickness` | `1` | The dropdown frame border thickness. |
| `DropdownCornerRadius` | `CornerRadius?` | `null` (= the field's `CornerRadius`, `10`) | The dropdown frame's rounded corners. |
| `SuggestionHoverBackground` | `Brush` | Very light blue `#FFE5F1FB` | A suggestion's background when the mouse is over it. |
| `SuggestionHoverForeground` | `Brush` | Black | A suggestion's text color when the mouse is over it. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | same as `ScrollViewerCustom` | The scrollbar of the suggestions list — the same 12 properties as `ScrollViewerCustom` (thumb, track, hover, press, width, corners, opacity, arrows, track corners, arrow colors), same names and defaults. See [ScrollViewerCustom](#scrollviewercustom) for the details. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for this list (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

**Event:** `SuggestionSelected` — fired when you pick a
suggestion (click or Enter). `e.Suggestion` = the selected object, as-is (not
just its text); the field's `Text` already holds its shown text.

**Events (new in v58):** `DropDownOpened` / `DropDownClosed` — fired when the
suggestions list opens and closes (the pair every other dropdown control
already had). They are value echoes: `SilentUpdate` suppresses them.

**No `SelectedItem` — on purpose** (RA4.5.a): the choice becomes the
field's `Text`; you get the selected object via `e.Suggestion`. No
`IsEditable` either (the field is always editable, it's a `TextBox`),
no `Search` event (Enter picks, it doesn't start a search —
to start a search on pick, you attach your action to
`SuggestionSelected`), and no clear button (X).

```xml
<custom:AutoCompleteBoxCustom Watermark="Type a city..." Width="320" Height="42" />
<custom:AutoCompleteBoxCustom x:Name="myCity" Watermark="Your city..." SuggestionSelected="MyCity_SuggestionSelected" />
```

**Get / set the value in code-behind:**

```csharp
myCity.ItemsSource = new[] { "Montréal", "Québec", "Laval" }; // the list (in code)
string text = myCity.Text;               // read the chosen text
myCity.Text = "Montréal";                  // write (the suggestions refilter)

private void MaVille_SuggestionSelected(object sender, SuggestionSelectedEventArgs e)
{
    object? city = e.Suggestion;          // the chosen object, as is
}
```

**Autocomplete in `SearchBoxCustom` (new in v37):** the same
properties (`ItemsSource`, `DisplayMemberPath`, `FilterMode`,
`MaxSuggestions`, `IsDropDownOpen`, `MaxDropDownHeight`,
`SuggestionBackground` / `SuggestionForeground` /
`SelectedSuggestionBackground` / `SelectedSuggestionForeground`) existent
on the search bar, with the `SuggestionChosen` event (same
arguments `SuggestionSelectedEventArgs`). Choosing a suggestion sets the
`Text` and raises `SuggestionChosen` — it does **not** start `Search` (Enter
outside the list) nor `SearchIconClicked` (magnifier) alone: it's up to the handler of
`SuggestionChosen` to start the search if you want it on choice. Without
`ItemsSource`, the bar behaves exactly as before v37.
```
### SegmentedControlCustom

Buttons stuck together, one active at a time: a filter (Day / Week /
Month, All / Active / Archived), a view choice, a size (S / M / L).
The active segment takes `SelectedBackground` (cyan by default), the others
keep `Background` (white by default). Click = selection, arrows /
Home / End on the keyboard. The segments share the width (or the
height, vertically) equally. The items come from `ItemsSource`
A segment can also hold an image: a `SegmentedItem` `{ Text, Image }` shows the image on the left and the text on the right (image only or text only, that works too) — size is set with `ImageSize` (20 by default), the image/text gap with `ImageSpacing` (8 by default).
(array, `List`, `ObservableCollection`…) or children written directly
in XAML (`Items`, e.g.: `<sys:String>Day</sys:String>` with
`xmlns:sys="clr-namespace:System;assembly=mscorlib"` on the window).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` (= `Items`) | The segments list (strings or objects). Changing the list rebuilds the segments; the selection is clamped to the new list (the segment at the clamped index becomes active). |
| `Items` | `ObservableCollection<object>` | (empty) | Segments written directly in XAML (control children). Ignored when `ItemsSource` is set. |
| `SelectedItem` | `object` | `null` (= none) | The chosen item (bindable both ways). Setting an item that's not in the list (once the items are known) leaves the selection unchanged — `SelectedItem` snaps back to the active segment, no event. Set before the items arrive (XAML), it is resolved when they do. |
| `SelectedIndex` | `int` | `0` (= first segment) | The chosen segment's index (0 = first, bindable both ways). **Default changed in v56**: the first segment is active at startup (before, `-1` = none until code set the index). Coerced to `[0, count-1]` whenever segments exist — setting `-1` or an oversized index gives the clamped segment, never “none”; `-1` only while the list is empty. A `SelectedIndex` written in XAML (read before the children) is kept pending and applied when the segments arrive, with a single `SelectionChanged`. The default 0 and the single startup `SelectionChanged` are confirmed behavior (v57): your handler learns the starting segment at load. Out-of-range indexes clamp here, where `ComboBoxCustom` clears — each control keeps its WPF precedent. |
| `DisplayMemberPath` | `string` | `null` (= `ToString()`) | The property to show for each item (base WPF property, like `ComboBoxCustom`). |
| `SelectedBackground` | `Brush` | `null` (= cyan `#FF00D1FF`) | The active segment's background. |
| `SelectedForeground` | `Brush` | `null` (= black) | The active segment's text. |
| `HoverBackground` | `Brush` | `null` (= no change) | A segment's background on hover (inactive segments only). |
| `Background` / `Foreground` | `Brush` | White / black | The background and text of NON-selected segments (properties inherited from `Control`). |
| `CornerRadius` | `CornerRadius` | `10` | The group's rounded corners — the OUTER corners only (inner corners stay square when segments are stuck together). With `SegmentSpacing` > 0, each segment gets the full `CornerRadius` back. |
| `SegmentSpacing` | `double` | `0` (= stuck) | The spacing between two segments, in px. At 0, a thin 1 px separator splits two segments. |
| `Orientation` | `Orientation` | `Horizontal` | The segments' direction: `Horizontal` (side by side) or `Vertical` (stacked). |
| `Padding` | `Thickness` | `12,6,12,6` | The inner margin of EACH segment (property inherited from `Control` — there's no own `SegmentPadding`). |
| `FontSize` | `double` | `12` (system) | The segments' text size (property inherited from `Control`). |
| `ImageSize` | `double` | `20` | The segments' image size, in px (square box, proportions kept). Only useful with `SegmentedItem`s that have an `Image`. |
| `ImageSpacing` | `double` | `8` | The gap between a segment's image and text, in px. Only useful with `SegmentedItem`s that have an image AND a text. |
| `SegmentedItem` | class (`DependencyObject`) | `Text` + `Image` | A segment with image and/or text: image on the left, text on the right (strings alone = text, as before). `Image` is an `ImageSource` (a path in XAML converts by itself). `DisplayMemberPath` doesn't apply to `SegmentedItem`. Since v56, `Text` and `Image` are **dependency properties**: `Text="{DynamicResource myKey}"` follows a language switch live, and both are bindable — segments no longer need to be rebuilt in code when the language changes. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow around the whole group (on the background layer, the text stays sharp). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

**Event:** `SelectionChanged` — fired when the selection changes (click, keyboard, code or list change), with the old and new choice (`e.RemovedItems[0]` / `e.AddedItems[0]` — an empty list when there is none). It's the standard WPF event (the same as `ListBox` / `ComboBox`). Raised once per change (re-clicking the active segment raises nothing).

**Selection set before the items — on purpose:** in XAML, attributes are applied BEFORE the children, so `SelectedIndex="1"` or `SelectedItem="Week"` arrives when the list is still empty. The request isn't lost: it's kept and applied as soon as the items arrive. Likewise, `SelectedItem` set in code before `ItemsSource` is resolved when `ItemsSource` arrives.

**Translatable segments** (new in v56): declare `SegmentedItem`s as resources with `{DynamicResource}` texts and bind `ItemsSource` to them — a language switch retranslates the segments in place, no rebuild code:

```xml
<Window.Resources>
    <custom:SegmentedItem x:Key="segDay" Text="{DynamicResource Day}" />
    <custom:SegmentedItem x:Key="segWeek" Text="{DynamicResource Week}" />
</Window.Resources>
<custom:SegmentedControlCustom>
    <custom:SegmentedControlCustom.ItemsSource>
        <x:Array Type="{x:Type custom:SegmentedItem}">
            <StaticResource ResourceKey="segDay" />
            <StaticResource ResourceKey="segWeek" />
        </x:Array>
    </custom:SegmentedControlCustom.ItemsSource>
</custom:SegmentedControlCustom>
```

**What the control deliberately does NOT have (RA4.5.a):** no `Watermark` (nothing to type); no `IsReadOnly` (the selection isn't an input — `IsEnabled="False"` is enough to freeze it); no `PressedBackground` (the click selects immediately, a “pressed” background would only show for an instant); no own `SegmentPadding` (the inherited `Padding` serves as each segment's inner margin); no `FocusedBorderBrush` (no field to outline on focus — the keyboard focus has no own visual for now, see open questions).

```xml
<custom:SegmentedControlCustom SelectedIndex="1">
    <sys:String>Day</sys:String>
    <sys:String>Week</sys:String>
    <sys:String>Month</sys:String>
</custom:SegmentedControlCustom>
<custom:SegmentedControlCustom x:Name="seg" ItemsSource="{Binding Periodes}" SelectedItem="{Binding PeriodeChoisie}" SelectionChanged="Seg_SelectionChanged" />
```

**Get / set the value in code-behind:**

```csharp
int index = seg.SelectedIndex;            // lire
object? choix = seg.SelectedItem;         // lire
seg.SelectedIndex = 2;                    // write (the segments follow)
seg.SelectionChanged += (s, e) =>
{
    if (e.AddedItems.Count == 0) return;  // selection cleared
    string nouveau = (string)e.AddedItems[0];
};
```

**Use case — list filter:** a `SegmentedControlCustom` (All / Active / Archived) + a list below; in the `SelectionChanged` handler, you refilter the list by `(string)e.AddedItems[0]`. See the showcase's `SegmentedControlCustom` page (“List filter” card). **Use case — view change:** Day / Week / Month + a text (or a panel) below that changes with the choice. See the “Day / Week / Month filter” card.
### ScrollViewerCustom

A scroll area whose scrollbar is fully customizable: you wrap
any content (text, list, images) and the bar is driven by properties.
The scrolling itself (keyboard, `ScrollTo*`, `CanContentScroll`) comes from the
WPF `ScrollViewer`; the mouse wheel is handled by the control itself (since v53: it scrolls its own content even when an ancestor swallowed the wheel in tunnel, and lets nested scrollable controls scroll first). `ListBoxCustom`, `ComboBoxCustom`, `AutoCompleteBoxCustom`, `SearchBoxCustom` and `TagBoxCustom`
expose the same 12 properties for their internal lists.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `ScrollBarThumbBrush` | `Brush` | Light gray `#FFC8C8C8` | The thumb color (the part you grab). `null` = this same gray. |
| `ScrollBarTrackBrush` | `Brush` | Very light gray `#FFF0F0F0` | The track color (the bar background). `null` = this same gray. It's also the color of the small square in the bottom-right corner when both bars are visible. |
| `ScrollBarHoverBrush` | `Brush` | Medium gray `#FFA8A8A8` | The thumb color when the mouse hovers it. `null` = this same gray. |
| `ScrollBarPressedBrush` | `Brush` | Dark gray `#FF808080` | The thumb color when you grab it (during the drag). `null` = this same gray. |
| `ScrollBarWidth` | `double` | `12` | The vertical bar width (and horizontal bar height), in px. NaN, negative or under 4 px = brought back to 12. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration: while true, the wheel scrolls this viewer only when it can still move in that direction, and the page behind takes the relay otherwise. `False` = no tunnel interception; the native `ScrollViewer` wheel behavior applies. See contract 17. |
| `ScrollBarCornerRadius` | `CornerRadius` | `6` | The thumb's rounded corners. `0` = rectangular thumb. |
| `ScrollBarOpacity` | `double` | `1` | The bar opacity (0 = invisible, 1 = opaque). At 0, the bar is invisible but still clickable: to hide it completely, `VerticalScrollBarVisibility` / `HorizontalScrollBarVisibility` = `Hidden`. |
| `ShowArrowButtons` | `bool` | `False` | Arrows at both ends of the bar (top / bottom, left / right) to scroll line by line, like the classic WPF scrollbar. The arrows take the thumb color. |
| `CornerRadius` | `CornerRadius?` | `null` | The frame's rounded corners (new in v58): the root border follows it, the content is clipped round, and the scrollbar corners follow it too (an explicit `ScrollBarCornerRadius` / `ScrollBarTrackCornerRadius` still wins). |
| `ScrollBarTrackCornerRadius` | `CornerRadius` | `6` (= `ScrollBarCornerRadius`) | The track's rounded corners (the background the thumb slides on). `6` by default, like the thumb: the track no longer sticks out of a rounded dropdown frame. `0` = square track. |
| `ScrollBarArrowBackground` | `Brush` | `null` (= transparent) | The arrow buttons' background (when `ShowArrowButtons` is true). `null` = transparent: the arrows float on the track. |
| `ScrollBarArrowHoverBackground` | `Brush` | `null` (= `ScrollBarArrowBackground`) | The arrow buttons' background on hover. `null` = keeps `ScrollBarArrowBackground`. |
| `ScrollBarArrowForeground` | `Brush` | `null` (= `ScrollBarThumbBrush`) | The arrow triangles' color. `null` = follows `ScrollBarThumbBrush`. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

**Inherited properties (not redefined):** `VerticalScrollBarVisibility` /
`HorizontalScrollBarVisibility` (`Auto` / `Visible` / `Hidden` / `Disabled`) —
they drive when the bar appears; `Content`, `CanContentScroll`, `Padding`,
`Background`, `BorderBrush`, `BorderThickness`.

```xml
<custom:ScrollViewerCustom Height="150" ScrollBarThumbBrush="Cyan"
             ScrollBarTrackBrush="#FFE8E8E8" ScrollBarWidth="10"
             ScrollBarCornerRadius="5">
    <StackPanel>
        <!-- Contenu long... -->
    </StackPanel>
</custom:ScrollViewerCustom>
```

**No `CornerRadius` or `Neon` on this control — on purpose** (RA4.5.a):
it's a scroll wrapper, not a frame — the rounded frame belongs to the
container around it (e.g.: a `CardCustom` or a `Border`), and a glow on the zone
scrolling would blur the content. No `Watermark` either: there's no
text to type. No imposed background: `Background` stays transparent by default
(the background comes from the container).

**Implementation detail:** the `Track`'s three parts (`DecreaseRepeatButton`,
`IncreaseRepeatButton`, `Thumb`) are CLR properties, not
`DependencyProperties` — they can't be set in a code-built template,
so they're created and wired at each bar's `Loaded`. The
thumb has a minimum size of 20 px to stay grabbable when the content is
very long.
### RangeSliderCustom

A two-thumb slider to pick a RANGE (min / max): you drag
each thumb, or you click on the track — it's the closest thumb
that jumps there. For a price range, an age bracket, a
temperature range… The `SliderCustom` (one value) doesn't do that.

**The order rule:** `LowerValue` is always `<= UpperValue`. When you
drag a thumb onto the other, it's BLOCKED at the other thumb: it doesn't
pass it, it doesn't swap it — the left thumb stays the lower
low, the right one stays the upper bound. Setting `LowerValue` above
`UpperValue` in code / XAML brings it back to `UpperValue` (and the reverse for
`UpperValue`). When both thumbs overlap, the upper one is
on top for the mouse; the lower one stays movable by keyboard (it's the
active thumb by default) or by a track click (at equal distance,
it's the low one that moves).

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Minimum` | `double` | `0` | The smallest possible value. If `Minimum` rises above `Maximum`, `Maximum` is raised to `Minimum`. Non-finite bounds are bounded since v57: `Minimum="Infinity"` can no longer break the Lower ≤ Upper invariant. |
| `Maximum` | `double` | `100` | The largest possible value. If `Maximum` drops below `Minimum`, it's raised to `Minimum`. |
| `LowerValue` | `double` | `0` | The range's lower bound (bindable both ways). Clamped to `Minimum`–`UpperValue`; a NaN becomes `Minimum`. |
| `UpperValue` | `double` | `100` | The range's upper bound (bindable both ways). Clamped to `LowerValue`–`Maximum`; a NaN becomes `Maximum`. |
| `FillBrush` | `Brush` | `null` = cyan `#FF00D1FF` | The color of the range between the two thumbs. |
| `TrackBrush` | `Brush` | `null` = gray `#FF555555` | The track color (the whole bar). |
| `ThumbBrush` | `Brush` | `null` = cyan `#FF00D1FF` | The color of both thumbs (the same for both). |
| `ThumbSize` | `double` | `18` | The thumbs' diameter, in px. |
| `Orientation` | `Orientation` | `Horizontal` | The slider direction: `Horizontal` (default) or `Vertical` (0 at the bottom, 100 at the top). |
| `CornerRadius` | `CornerRadius` | `1000` | The track's, range's and thumbs' rounded corners. `0` = sharp corners, `1000` = pill (default, like the `SliderCustom` track). |
| `ShowValuesLabel` | `bool` | `False` | Always shows both values below the slider (“20 – 80”), updated as you drag the thumbs. |
| `SmallChange` | `double` | `1` | The arrow-key step on the active thumb (new in v54). Same name and default as `RangeBase.SmallChange`. A negative step reverses the arrows, `0` freezes them; NaN / infinity falls back to `1`. |
| `LargeChange` | `double` | `10` | The PageUp / PageDown step on the active thumb (new in v54). Same name and default as `RangeBase.LargeChange`. NaN / infinity falls back to `10`. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | The glow around the track. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

**Events:** `LowerValueChanged` and `UpperValueChanged` — fired when
the bound changes (drag, click on the track, keyboard, or code), with the old
and the new value (clamped). `DragCompleted` (new in v56) — fired **once,
when a thumb is released** after a drag: `e.Thumb` (`RangeThumb.Lower` /
`RangeThumb.Upper`) says which bound was released, `e.Canceled` whether the
drag was cancelled; the final values are in `LowerValue` / `UpperValue`. The
event to filter/save once at the end of the gesture. Track clicks and the
keyboard don't raise it (listen to `LowerValueChanged` / `UpperValueChanged`
for those), and `SilentUpdate` never suppresses it. See also the “Events”
table.

**No `Watermark` (on purpose, RA4.5.a)**: there's no text to type.
**No `TrackHeight`**: the track stays 6 px like the `SliderCustom`
(on purpose, same silhouette). **`ValueTooltip`** (value bubble) — like `SliderCustom`: a bubble above each thumb while dragging, `ValueTooltipFormat` for the format, `ValueTooltipBackground` / `ValueTooltipForeground` for its colors; `ValueTooltipCombined` shows a single “20 – 80” bubble instead of two. **No `Background`
white set** (like the `SliderCustom`): the background stays transparent, the part
visible is the track.

**Keyboard** (in addition to the mouse): both thumbs are tab stops since v59 — Tab reaches the lower thumb, then the upper one, and the focused thumb becomes the active one (a focus halo shows which). Right / up arrows = +`SmallChange`
(1 by default), left / down arrows = −`SmallChange`, PgUp / PgDn =
±`LargeChange` (10 by default), Home / End = bounds — on the active
thumb, i.e. the focused one, or the last dragged or clicked (the lower one by default). Track clicks and drags focus the thumb they move. Blocked when `IsEnabled` is false. In right-to-left flow the rendering, clicks, drags and arrow keys all mirror together (value grows right-to-left, like the native `Slider`).

```xml
<custom:RangeSliderCustom LowerValue="20" UpperValue="80" />
<custom:RangeSliderCustom Minimum="0" Maximum="500" LowerValue="20" UpperValue="80" />
<custom:RangeSliderCustom Minimum="0" Maximum="120" LowerValue="18" UpperValue="65" />
<custom:RangeSliderCustom LowerValue="20" UpperValue="80" SmallChange="5" LargeChange="25" />
<custom:RangeSliderCustom LowerValue="20" UpperValue="80" FillBrush="Orange" TrackBrush="DarkBlue" ThumbBrush="Red" LowerValueChanged="MonSlider_LowerValueChanged" UpperValueChanged="MonSlider_UpperValueChanged" />
```

```csharp
// In code: read or set the range.
double bas = monSlider.LowerValue;
double haut = monSlider.UpperValue;
monSlider.LowerValue = 10;
monSlider.UpperValue = 90;

// React when the user moves a thumb.
private void MonSlider_LowerValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
{
    txtResultat.Text = "Plage : " + e.NewValue + " – " + monSlider.UpperValue;
}
```
### PaginationCustom

Page navigation: numbers + Previous / Next (+ First / Last in
option). To browse a long list (e.g.: 87 documents over 10 pages)
without reloading the whole list — the `PageChanged` event reloads
just the requested page. The “ … ” appear when there are too many pages
for `MaxVisiblePages`: the first and last pages stay visible,
with a number window around the current page.

**Basic use**: you set `TotalPages` (the page count) then you
read or set `CurrentPage` in code (`myPagination.CurrentPage = 3;` — the
buttons follow on their own). To reload the page when the user
click, listen to `PageChanged`.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `CurrentPage` | `int` | `1` | The current page (1 = first page, bindable both ways). Clamped between 1 and `TotalPages`. Page counts near `int.MaxValue` no longer overflow the page-window math (v57). |
| `TotalPages` | `int` | `10` | The total page count (minimum 0: 0 = no button shown, 1 = just the number “1”). If `TotalPages` drops below `CurrentPage`, `CurrentPage` is clamped. |
| `ShowFirstLastButtons` | `bool` | `True` | Shows the First («) and Last (») buttons. |
| `ShowPreviousNextButtons` | `bool` | `True` | Shows the Previous («) and Next (») buttons. |
| `MaxVisiblePages` | `int` | `5` | The max number of page numbers shown (the “ … ” don't count). A value under 3 is brought back to 3. |
| `SelectedBackground` | `Brush` | `null` = cyan `#FF00D1FF` | The selected page's background color. |
| `SelectedForeground` | `Brush` | `null` = black | The selected page's text color. |
| `CornerRadius` | `CornerRadius` | `6` | The page buttons' (and bar frame's) rounded corners. |
| `ButtonSpacing` | `double` | `4` | The horizontal spacing between two buttons, in px (no spacing after the last one). |
| `PageButtonWidth` | `double` | `32` | The page buttons' minimum width, in px (a 3-digit number widens). NaN = 32, negative = 0. |
| `PageButtonHeight` | `double` | `32` | The page buttons' height, in px. NaN or zero / negative = 32. |
| `PageButtonBackground` | `Brush` | `null` (= `Background`, white) | The unselected page buttons' background (numbers and navigation). The selected page uses `SelectedBackground`. |
| `PageButtonForeground` | `Brush` | `null` (= `Foreground`, black) | The unselected page buttons' text. The selected page uses `SelectedForeground`. |
| `PageButtonBorderBrush` | `Brush` | `null` (= `BorderBrush`, `#FFABADB3`) | The page buttons' border. The “ … ” button stays borderless. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / cyan `#FF00D1FF` | The glow around the pages bar. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |
| `PageChanged` | event | — | Fires when `CurrentPage` changes (click, keyboard, or code), with the old and new page. |

**The “ … ”**: `TotalPages = 10`, `MaxVisiblePages = 5`, page 5 gives
`1 … 4 5 6 … 10`. Page 1 donne `1 2 3 4 … 10`, page 10 donne `1 … 7 8 9 10`
(no “ … ” between two consecutive numbers: the window widens
instead). The “ … ” are disabled buttons, just a visual marker.
Previous / First are disabled on page 1, Next / Last on the
last page.

**No `Watermark` (on purpose, RA4.5.a)**: there's no text to type.
**No `HoverBackground` / `PressedBackground` (on purpose)**: the page
selected (cyan + black text) is already the visual feedback, a colored hover
would only blur the reading. **No `FocusedBorderBrush`**: it's not
an input field.

**Keyboard** (when the control or one of its buttons has focus): left
/ up arrows = page − 1, right / down arrows = page + 1, Home = 1,
End = `TotalPages`. Blocked when the control is disabled.

```xml
<custom:PaginationCustom CurrentPage="1" TotalPages="10" />
<custom:PaginationCustom CurrentPage="5" TotalPages="10" MaxVisiblePages="5" />
<custom:PaginationCustom CurrentPage="3" TotalPages="10" ShowFirstLastButtons="False" />
<custom:PaginationCustom CurrentPage="3" TotalPages="10" SelectedBackground="Violet" SelectedForeground="White" PageChanged="MaPagination_PageChanged" />
```

```csharp
// In code: set the page, or get it.
maPagination.CurrentPage = 3;
int page = maPagination.CurrentPage;

// Reload just the requested page when the user clicks.
private void MaPagination_PageChanged(object sender, RoutedPropertyChangedEventArgs<int> e)
{
    ChargerPage(e.NewValue);
}
```
### DividerCustom

A line to separate two areas, with text in the middle if needed
(“or” between two buttons, for example). WPF's default gray line
can't be customized: this one has its thickness, its color, its
style (solid / dashes / dots), its custom pattern (`LinePattern`) and its text.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Orientation` | `Orientation` | `Horizontal` | The line orientation: `Horizontal` (it crosses the width) or `Vertical` (it crosses the height). Defined here: WPF's `Separator` doesn't have one (verified at compile time). |
| `Thickness` | `double` | `1` | The line thickness, in px. A NaN becomes 1 again, a negative value is brought back to 0 (invisible line). |
| `LineBrush` | `Brush` | `null` = gray `#FFABADB3` | The line color. |
| `LineStyle` | `DividerLineStyle` | `Solid` | The line style: `Solid` (solid), `Dashed` (dashes: 4 px of line, 2 px of gap), `Dotted` (dots: dots with diameter = the line thickness). |
| `LinePattern` | `string` | `null` (= `LineStyle`) | A custom dash pattern, as text: `"4,2"` = 4 px dash, 2 px gap. Numbers separated by a comma, a space or a semicolon (a dot for decimals: `"4.5,2"`). When set, it wins over `LineStyle`. An unreadable pattern is ignored, nothing crashes. |
| `Text` | `string` | `null` | The text in the middle of the line (e.g.: “or”). `null` (or empty) = no text, just the line. |
| `TextForeground` | `Brush` | `null` = `Foreground` | The text color. |
| `TextSpacing` | `double` | NaN (= automatic, `8`) | The spacing between the text and the line ends, in px, in the line's direction. The text chip's inner margin is automatic (8 px in the line's direction, 2 px in the other). Negative = 0. |
| `CornerRadius` | `CornerRadius?` | `null` | The text chip's rounded corners (`0` = rectangular, `1000` = pill; `null` = `0`). No effect when `Text` is empty. **Breaking v0.1.83**: `TextCornerRadius` was removed (duplicate) — migrate `TextCornerRadius="x"` to `CornerRadius="x"`. |
| `TextBackground` | `Brush` | `null` (= `Background`, white) | The text chip's background. `null` + `Background` null = transparent: the line passes behind the text. |
| `Spacing` | `Thickness` | `8` everywhere | The margin around the divider. Uniform on purpose: the same value works in both orientations. |
| `Background` | `Brush` | `White` | The text chip background fallback when `TextBackground` is null (white by default). Only visible when `Text` is set. On a dark window, set `Background` to the panel color behind, or the chip stays white. |
| `Foreground` | `Brush` | `Black` (set at creation) | The default text color (`TextForeground` null = `Foreground`). Set with `SetValue` (RA5.4): an attribute in XAML wins, but a `Style` `Setter` can't override it. |

**No `Neon` (on purpose, RA4.5.a)**: a 1 px line has no
need for glow, and an effect on the line would blur the text.
**`CornerRadius` (v58)**: rounds the text chip (the only
rectangle here); the line itself stays a line. **No `Watermark` (RA4.5)**: there's no
text to type. **No hover or focus**: the control doesn't
take focus and doesn't react to any input (it's the `Separator` base).
**No `Badge` (since v53, P5)**: a badge makes no sense on a separator — the 6 `Badge*` properties were removed.
**`BorderBrush` / `BorderThickness` (inherited)**: since
v58 the line follows them when the dedicated settings are
unset — `LineBrush` ?? `BorderBrush` for the color, and
`BorderThickness` for the thickness when `Thickness` is left
at its default. **The text inherits `FontSize` /
`FontFamily` / `FontWeight`** from the control: `FontSize="16"` enlarges
the “or”.

**Vertically**, the divider stretches over the height you give it
(e.g.: `Height="60"`, or the height of a horizontal `StackPanel`).
In a vertical `StackPanel`, a vertical divider has no
height to take: it collapses (same behavior as the `Separator`
of WPF) — you have to give it a height or put it in a `Grid`.

```xml
<custom:DividerCustom />
<custom:DividerCustom Text="or" />
<custom:DividerCustom LineStyle="Dashed" Thickness="2" LineBrush="Red" />
<custom:DividerCustom Orientation="Vertical" Text="or" />
<custom:DividerCustom Text="or" Background="#FF333333" TextForeground="White" />
```

```csharp
// In code: set the text, or remove it.
myDivider.Text = "or";
myDivider.Text = null; // just the line
```

### RichTextBoxCustom

A rich text field, like Word's editing area: a formatting toolbar
on top, Markdown reading, in-text search, zoom and word count.
The toolbar is hidden by default (`ShowToolbar`): the field looks
like a plain text box until you turn it on.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Text` | `string` | `""` | The plain text, without formatting. Setting `Text` replaces the whole document (formatting lost). Bound TwoWay by default since v56 (like the WPF `TextBox`): typing reaches your source on every change (not only on focus loss), and `null` from a binding is coerced to `""`. |
| `Document` | `FlowDocument` | `null` (= a fresh empty document) | The full document (text + formatting). Set it to start from formatted text; `Text` replaces it afterwards. Bound TwoWay by default since v57. Setting `Text`/`Document` to the content already shown (line endings normalized) keeps the Undo/Redo history (v57); different content replaces the document and clears it. |
| `StyledText` | `string` | `""` | The styled view of the document (new in v60): short tags (`[bold]`, `[color=#FF0000]`, `[h1]`, `[list]`, `[codeblock]`, `[hr]`…) covering every toolbar style. Setting it replaces the document (one Undo unit); reading it returns the canonical form of the current document, so set → get may normalize the string and get → set is stable. Bound TwoWay by default. Unknown or malformed tags degrade to literal text, never an exception; colors are hex only (`#RRGGBB` / `#AARRGGBB`), `[size=]` is clamped to 1–512, links keep http/https/mailto only, and the input is truncated to `MaxPasteTextChars` before parsing. See [StyledText and MarkdownText](#styledtext-and-markdowntext-new-in-v60). |
| `MarkdownText` | `string` | `""` | The standard-Markdown view of the same document (new in v60): `#` headings, `**bold**`, lists (nested, ordered), quotes, fenced code, `---` rules and GFM tables rendered as real tables. Setting it replaces the document with the Markdown described (one Undo unit); reading it returns the canonical Markdown (headings as `#`, lists renumbered, tables re-emitted with their alignments). Bound TwoWay by default. In Markdown preview mode it reflects the current source, and setting it replaces the source and re-renders the preview: one truth. Font, color, size, underline, highlight, superscript/subscript and alignment do not survive `MarkdownText` (documented losses; `StyledText` keeps them). See [StyledText and MarkdownText](#styledtext-and-markdowntext-new-in-v60). |
| `ShowToolbar` | `bool` | `False` | Shows the formatting toolbar above the field: font, size, bold / italic / underline / strikethrough, text color, highlighter, alignment, bullets, numbering, undo / redo, clear formatting, the search button (magnifier) and the visible “Source ⇄ Preview” switch at the end. |
| `MarkdownPreview` | `bool` | `False` | Reads the text as Markdown (like Obsidian): titles, bold, italic, code, lists, quotes, links and rules. Use the visible “Source ⇄ Preview” button at the end of the toolbar to switch between the source and the preview: in preview, the formatting buttons are disabled (greyed out), only the switch stays clickable. The source text is never changed. In preview, **click a block to edit its Markdown source in place** (like Obsidian's live preview, simplified): the block is replaced by an editable field with its source — **Esc cancels, Ctrl+Enter (or clicking elsewhere) confirms** and the preview re-renders. Enter or F2 on a focused block does the same; clicking below the last block starts a new one. One block at a time, and never when `IsReadOnly` is true. The word/character counts update live while you type in the block (Esc restores the previous counts). The mouse wheel scrolls the preview even while a block is being edited, and at the top/bottom ends the wheel is handed over to the surrounding page instead of getting stuck. Editing is per block (a whole list at once), not character-by-character WYSIWYG. |
| `MarkdownBlockEditingEnabled` | `bool` | `True` | Allows editing a Markdown block in place inside the preview (new in v57). `False` = the preview stays read-only (selection and copy still work) while source mode stays editable — unlike `IsReadOnly`, which locks everything. Switching to `False` during a block edit confirms the edit. |
| `Zoom` | `double` | `1` | Zooms the whole field (editor + preview), from 0.5 to 3.0. Outside the range = brought back inside; NaN = 1.0. |
| `SearchText` | `string` | `""` | The text to search for. `FindNext()` / `FindPrevious()` select the next / previous match (wrap-around), case-insensitive, `false` when empty or not found. The match is highlighted exactly on the searched word. The toolbar also has its own search button (magnifier, at the end): it opens a small search box with Next / Previous. |
| `WordCount` | `int` | read-only | The number of words (blocks separated by spaces, like Word). Non-breaking spaces (U+00A0, U+202F — French punctuation) count as separators since v57. |
| `CharacterCount` | `int` | read-only | The number of characters (spaces and line breaks included). |
| `SelectedText` | `string` | read-only | The currently selected text (new in v0.1.60), `""` when nothing is selected. Read it from your own toolbar or status bar. |
| `IsReadOnly` | `bool` | `False` | Blocks editing (the text stays selectable and copyable). |
| `SpellCheckEnabled` | `bool` | `False` | The spell checker (red wavy underline, like Word). Its dictionary follows `UiLanguage` (or the inherited `Language`): French, English, German or Spanish. |
| `UiLanguage` | `string` | `""` (= inherited `Language`) | Language of the control's own texts — toolbar tooltips, the status-bar counts and the spell checker: `fr-FR`, `en-US`, `de-DE`, `es-ES`… The texts are embedded in the control (French, English, German, Spanish; any other language falls back to English for the texts, but the spell checker follows the `UiLanguage` you set (v57: `UiLanguage="it-IT"` gives an Italian spell checker with English texts); with no `UiLanguage`, the spell checker keeps the inherited `Language`). Empty (default) follows the `Language` inherited from the window, so setting `Language="fr-FR"` on your window localizes the field with no extra code. Toolbar tooltips, UIA names and the status text switch synchronously when the language changes; the spell-checker dictionary reload is coalesced to the next render pass (it is the expensive part, and the underlines recompute deferred anyway). |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus. |
| `Watermark` / `WatermarkColor` | `string` / `Brush` | `""` / gray `#FF808080` | The help text (hidden in Markdown preview). |
| `Neon` / `NeonColor` / `NeonRadius` | `bool` / `Color` / `double` | `False` / `Cyan` / `20` | The glow (see [The Neon](#the-neon)). |
| `ToolbarBackground` | `Brush` | `null` (= transparent) | The toolbar's background. |
| `ToolbarButtonBackground` | `Brush` | `null` (= transparent) | The background of every toolbar button. |
| `ToolbarButtonHoverBackground` | `Brush` | `null` (= `#14000000`) | The background of a toolbar button on hover. |
| `ToolbarButtonPressedBackground` | `Brush` | `null` (= `#29000000`) | The background of a toolbar button while pressed. |
| `ToolbarButtonActiveBackground` | `Brush` | `null` (= `#FFC7E8F3`) | The background of a toolbar button when its state is active (bold on bold text). |
| `ToolbarButtonForeground` | `Brush` | `null` (= `Foreground`) | The color of the toolbar buttons' icons and labels. |
| `ToolbarButtonCornerRadius` | `CornerRadius` | `4` | The rounded corners of every toolbar button. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for the editor and the Markdown preview (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `ShowStatusBar` | `bool` | `True` | Shows the status bar at the bottom of the field, with the word and character counts, like in Word. The bar is visible at the same time as the toolbar, in source mode and in Markdown preview, and the counts update live on every change (typing, paste, undo/redo, `Text`/`Document` set in code or by binding, and while editing a Markdown block). The counts stay readable from `WordCount` and `CharacterCount` when the bar is hidden. |
| `ToolbarDropDownBackground` | `Brush` | `null` (= the system's list background) | The background of the font and size drop-down lists in the toolbar. One setting for both lists. |
| `ToolbarDropDownForeground` | `Brush` | `null` (= the system's list color) | The text color of the font and size drop-down lists in the toolbar. One setting for both lists. |
| `ToolbarDropDownBorderBrush` | `Brush` | `null` (= the system's border) | The border color of the font and size drop-down lists in the toolbar. One setting for both lists. It also sets the border of the closed list field. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) | The badge (see [The Badge](#the-badge)). |

**One setting for all toolbar buttons, on purpose**: the
background, hover, pressed, active, foreground and corners are
shared by every button — there is no per-button property (60
properties would have been unmanageable). The icons are drawn
in code (geometric shapes): they follow `ToolbarButtonForeground`
and can't be changed one by one.

**The toolbar is responsive**: when the field is too narrow,
the buttons that don't fit fall into a ≡ (hamburger) menu
that opens a dropdown, like a Bootstrap navbar.

**Large documents**: a big document (> 50,000 characters or
> 200 blocks) is formatted once at its final width on first
display — the vertical scrollbar is pre-shown for the first
measure, then restored to `Auto`, so WPF does not format
twice when the bar appears. When the box is already laid
out and a bounded height estimate shows the document fits
the viewport without scrolling, the pre-show is skipped
(it would cost the extra formatting it exists to save);
at first display the viewport is not known before the
first measure, so a fitting document in a giant viewport
can still pay that one extra formatting (~0.75 s at the
50,000-character threshold, scaling with size).

**Markdown is a subset** (titles `#` … `######`, bold
`**x**`, italic `*x*`, strikethrough `~~x~~`, inline code
`` `x` `` and fenced blocks `` ``` ``, lists `-` / `1.`
(nested), quotes `>`, links `[text](url)`, rules `---`,
GFM tables, and backslash escapes). A marker without its
closing marker stays plain text (nothing crashes, nothing
is eaten).
Links open in the default browser — only `http`, `https` and `mailto` become clickable since v57: a `javascript:` or `file:` link, and relative links, stay plain text, and the same allowlist is checked again before opening, so a document loaded from elsewhere can't smuggle a dangerous link. Two documented limits of the link syntax: a URL longer than **8 192 characters** stays literal text, and the URL ends at the first `)` — a URL containing balanced parentheses (`[x](http://a/(b))`) is cut there (rare in practice; percent-encode the parentheses, `%28` / `%29`, to link such an address). A `mailto:` link carrying an `attach=` parameter (some mail clients would attach a local file) is rejected and stays plain text; `subject=` / `body=` keep working. It's the useful
subset for quick reading and round-tripping, not a full
CommonMark parser.

**Markdown safety caps (v59)**: the public `MarkdownParser` / `MarkdownRenderer` API is hardened against hostile input. `MarkdownOptions` bounds the work: `MaxInputLength` (1 000 000 characters analyzed), `MaxBlocks` (10 000 blocks) and `MaxInlines` (100 000 inline elements + list items in total — a single block stuffed with 300 000 emphasis spans can't freeze the layout). Past a cap, the rest renders as plain text and `MarkdownDocument.Truncated` is `true` (the preview's status bar shows a “preview truncated” note). Pathological bracket nesting stays linear-time. Heading sizes are clamped to what WPF accepts, so a hostile `Heading1FontSize` can't crash `Render`.

**Paste safety caps (v59)**: XAML paste stays blocked by default (`AllowXamlPaste=false`, paste and drop). RTF pastes are inspected before insertion: an `INCLUDEPICTURE` field (which would download a remote image on paste) refuses the RTF format and falls back to plain text; embedded OLE `\object` content is refused the same way; `\wmetafile` images (e.g. copied from Word) are accepted under a **16 000 000-pixel** cap, with image headers read before any decoding (decompression bombs are refused closed). With `AllowXamlPaste=true`, a XamlPackage's decompressed content is counted while streaming and capped at **96 MB** total (zip bombs refused). Refused formats never resurrect through the native paste fallback: what the policy rejects stays out, and the sanitized content is what gets inserted. Whole-paste refusals are observable: the `PasteRefused` event fires exactly once per refused attempt (see [Events](#events)).

**Search is exact**: `FindNext()` /
`FindPrevious()` search the plain `Text`, then convert the
character index to a document position Run by Run — the
selection lands exactly on the searched word, even with mixed
formatting (fixed in v53, P9).

**`TextChanged` / `SelectionChanged` are re-raised** (plain
`EventHandler`): the inner `RichTextBox` events, relayed
by the control. Since v56, `TextChanged` is also raised when
`Text` (or `Document`) is set from outside — code or binding —
so an external project can observe loads the same way it
observes typing. To load a text **without** the event, set it
inside a [`SilentUpdate` scope](#silent-loading-silentupdate):
the value and the binding circulate, the event is held back.

**StyledText and MarkdownText (new in v60)**: the document
is the hub — `Text`, `StyledText` and `MarkdownText` are
three string views of the same document. Setting any view
replaces the document (one Undo unit, like setting `Text`);
reading any view returns its canonical form, and
set → get → set is stable. Both new properties are bound
TwoWay by default: a binding receives the canonical form on
every mutation (typing, toolbar, `Text`/`Document` set).
The word/character counters always stay on `Text`.
`null` is coerced to `""`.

`StyledText` keeps every toolbar style with short tags.
Inline: `[bold]`, `[italic]`, `[underline]`,
`[strikethrough]`, `[font=Arial]`, `[size=14]`,
`[color=#FF0000]`, `[highlight=#FFFF00]`, `[sup]`, `[sub]`,
`[code]`, `[link=https://example.com]text[/link]`. Blocks:
`[h1]`…`[h6]`, `[quote]` (several paragraphs),
`[list][item]…[/item][/list]`, `[list=ordered]`,
`[codeblock]…[/codeblock]` (literal text; escape a typed
`[/codeblock]` as `\[/codeblock]`), `[align=center]`
(`left`/`center`/`right`/`justify`), `[hr]`. A blank line
separates paragraphs; a single newline is a line break.
Nested tags are re-emitted in a fixed canonical order
(link, font, size, color, highlight, bold, italic,
underline, strikethrough, sup/sub, code), so two visually
identical documents give the same string.

Escaping is the contract that protects user text: when
serializing, `\` is doubled and `[` becomes `\[` — nothing
else. Typed text `C:\dossier` reads back as
`C:\\dossier` in `StyledText`, and a typed `[font=Arial]`
reads back as `\[font=Arial]` and stays literal text when
set again. `*`, `#` and backticks mean nothing in
`StyledText` and are never escaped. An unknown or malformed
tag is literal text, an unclosed tag styles to the end of
its block, crossed tags (`[bold][italic]x[/bold]y[/italic]`)
close the inner tag with the outer one and leave the rest
literal — never an exception, whatever the input. Colors
are hex only (`#RRGGBB` or `#AARRGGBB`; `[color=red]` stays
literal text), `[size=]` is clamped to 1–512
(`[size=0]` reads back `[size=1]`, `[size=9999]` reads back
`[size=512]`), links keep http/https/mailto only, and the
input is truncated to `MaxPasteTextChars` before parsing.

`MarkdownText` is pure standard Markdown — no house tags —
so Markdown pasted from the real world works as-is, and
the canonical form re-emits headings as `#`, renumbers
ordered lists and re-emits tables with their alignments.
**Documented losses**: font, size, color, highlight,
underline, superscript/subscript and paragraph alignment
exist in the document and in `StyledText`, but they do not
survive a round trip through `MarkdownText`; the text
itself always survives. That is exactly why the two
entities are separate. A line break inside a paragraph
becomes a space in `MarkdownText`. Hostile Markdown
degrades the same honest way: `javascript:` links lose the
link and keep the text, inline HTML is read as literal
text, images become their alternative text.

**GFM tables** render as real tables (header, left/center/
right column alignments, bold/links/code in cells, `\|`
for a literal pipe in a cell) and round-trip with their
alignments. A malformed table (missing separator row,
inconsistent rows) stays literal text. `StyledText` has no
table tag: reading a document with a table as `StyledText`
degrades it to plain text (cells joined by spaces, rows by
line breaks, cell styles lost) — a documented loss, with
the `Text` counters unchanged.

The intended use: save a formatted note as a string.
`note.StyledText` goes into JSON or a database column as-is
(`"note": "[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]"`);
setting it back restores the note with its styles, typed
characters intact. Read `Text` instead when you only want
the plain text, e.g. for full-text search. The showcase's
`RichTextBoxCustom` page shows every tag and block live,
with the recovered string under each example.

```xml
<custom:RichTextBoxCustom ShowToolbar="True" Text="Hello world" Watermark="Write your note here..." />
<custom:RichTextBoxCustom ShowToolbar="True" MarkdownPreview="True" Text="# My note&#10;&#10;Some **bold** text." />
<custom:RichTextBoxCustom ShowToolbar="True" StyledText="[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]" />
<custom:RichTextBoxCustom ShowToolbar="True" MarkdownText="# My note&#10;&#10;Some **bold** text and a list:&#10;&#10;- first&#10;- second" />
```

```csharp
// In code: toolbar, Markdown preview, search, count.
monTexte.ShowToolbar = true;
monTexte.MarkdownPreview = true;
monTexte.SearchText = "fox";
bool trouve = monTexte.FindNext(); // selects the next "fox"
int mots = monTexte.WordCount; // read-only
monTexte.StyledText = "[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]"; // styled view (v60)
string sauvegarde = monTexte.StyledText; // store as-is (JSON, database); set it back to restore the styles
monTexte.MarkdownText = "# My note"; // standard-Markdown view of the same document (v60)
string markdown = monTexte.MarkdownText; // canonical: "#" headings, renumbered lists, tables with alignments
```

## Events

**Your own toolbar (new in v0.1.60)**: every formatting action is also a
public method, so an external toolbar never touches the `Document`:
`ToggleBold()` / `ToggleItalic()` / `ToggleUnderline()` /
`ToggleStrikethrough()` (toggles, like Ctrl+B; a mixed selection is
uniformed on the first call), `ApplyColor(color)` (applies and
memorizes) / `ApplyColor()` (re-applies the last color, black at
first), `ApplyHighlight(color)` / `ApplyHighlight()` (toggle, yellow
at first), `ApplyFontFamily("Georgia")`, `ApplyFontSize(20)`
(clamped 6–200), `ApplyAlignment(TextAlignment.Center)`,
`ToggleBulletedList()`, `ToggleNumberedList()` and
`ClearFormatting()` (strips character formatting from the selection,
keeps text and lists). They return `false` and change nothing in
read-only or Markdown preview. `SelectionIsBold` /
`SelectionIsItalic` / `SelectionIsUnderline` /
`SelectionIsStrikethrough` (`true`/`false`/`null` = mixed) keep your
toggle buttons in sync, and `SelectedText` reads the selection.
Clicking a real hyperlink raises `LinkClicked` (`e.Url`,
`e.LinkText`) — the library never navigates by itself.

### Validation state (shared, new in v0.1.60)

Input controls share an HTML-forms-style validation state.
`ValidationState` is `null` by default: the feature is off and takes
**no space**. Set it to `Normal`, `Error` or `Success` and the
message area is allocated immediately, Expander-style: the space is
added below (or above) the field **without ever touching the field
size** — a set `Height` stays the field height and the total becomes
`Height + message area`; back to `null`, the space is removed.
Switching states never moves the layout. Same logic for
`PasswordRevealCustom.ShowPasswordStrength`: `True` allocates the
12 px bar area below a field that keeps its exact size. In `Normal`, no message is shown by default (the area
stays reserved); set `ShowNormalValidationMessage="True"` to show
one there too. On the password controls, `IsValid` (`CustomRegex`)
is the verdict alone: it is not linked to `ValidationState` and
shows no message — your app sets the state itself if it wants a
display. `ValidationMessage` is the text,
`ValidationMessagePosition` puts it `Above` or `Below` the field,
and the colors are plain exposed brushes
(`ValidationErrorBrush`, `ValidationSuccessBrush`,
`ValidationMessageForeground`): nothing is wired to the theme automatically — linking
one is your choice, e.g.
`ValidationErrorBrush="{DynamicResource ThemeError}"`.

### MessageBoxCustom (new in v0.1.60)

The classic message box, themed: same call shape as the native one,
same `MessageBoxButton` / `MessageBoxImage` / `MessageBoxResult`
enums, but it follows the active theme with zero configuration
(brushes stay overridable) and is modal, centered on its owner
(the active window by default).

```csharp
var result = MessageBoxCustom.Show("Delete this file?", "Confirm",
    MessageBoxButton.YesNo, MessageBoxImage.Question);
if (result == MessageBoxResult.Yes) { /* ... */ }
```

All button sets (OK, OK/Cancel, Yes/No, Yes/No/Cancel, Retry/Cancel,
Abort/Retry/Ignore), icons with their system sounds, Enter = default
button, Esc = Cancel/No, initial focus on the default button,
Ctrl+C copies the text, long text grows then scrolls. Button labels
follow the app culture; `UiLanguage` overrides them per box. Plain
text is never interpreted.

| Event | Control | Fires when... | In XAML |
| --- | --- | --- | --- |
| `Search` | `SearchBoxCustom` | You press **Enter** in the bar. | `Search="MyMethod"` |
| `SearchIconClicked` | `SearchBoxCustom` | You **click on the magnifier**. Its own action, separate from `Search`: you attach whatever you want to it (e.g.: start the search). | `SearchIconClicked="MyMethod"` |
| `SuggestionChosen` | `SearchBoxCustom` | You **choose a suggestion** in the search bar (click or Enter). `e.Suggestion` = the chosen object. Doesn't fire `Search` by itself. | `SuggestionChosen="MyMethod"` |
| `ValueChanged` | `RatingCustom` | You **click on a star** (or arrows / code): the rating changes, with the old and new value. | `ValueChanged="MyMethod"` |
| `FilePicked` | `FilePickerCustom` | You pick a file in the dialog (click on “Open” / “Save”). `e.FilePath` gives the picked path directly (new in v56). Not raised if you cancel, not raised for a path typed by hand. | `FilePicked="MyMethod"` |
| `ColorChanged` | `ColorPickerCustom` | The chosen color **changes** (palette, sliders, Hex field, code or binding), with the old and new color. | `ColorChanged="MyMethod"` |
| `TimeChanged` | `TimePickerCustom` | The chosen time **changes** (picker arrows, keyboard input, up / down arrows in the field, or code), with the old and new time (`null` = no time). | `TimeChanged="MyMethod"` |
| `TagAdded` | `TagBoxCustom` | A tag is **added** (Enter / comma in the field, `TryAddTag`, or `Tags.Add` in code). `e.Tag` = the added tag. | `TagAdded="MyMethod"` |
| `TagRemoved` | `TagBoxCustom` | A tag is **removed** (X on the chip, Backspace on the empty field, or `Tags.Remove` in code). `e.Tag` = the removed tag. `Tags.Clear()` doesn't raise `TagRemoved` one by one. | `TagRemoved="MyMethod"` |
| `Click` | `ToastCustom` | You **click on the toast** (anywhere except on the X). The click closes the toast right after. | `Click="MyMethod"` |
| `Closed` | `ToastCustom` | The toast **disappears** (click on it, click on the X, end of `Duration`, or `IsOpen` set to false in code). | `Closed="MyMethod"` |
| `SuggestionSelected` | `AutoCompleteBoxCustom` | You **choose a suggestion** (click or Enter on the highlighted one). `e.Suggestion` = the chosen object. | `SuggestionSelected="MyMethod"` |
| `SelectionChanged` | `SegmentedControlCustom` | The chosen segment **changes** (click, arrows, code or list change), with the old and new choice (`e.RemovedItems[0]` / `e.AddedItems[0]`). | `SelectionChanged="MyMethod"` |
| `LowerValueChanged` | `RangeSliderCustom` | The lower bound **changes** (drag of the lower thumb, click on the track, keyboard, code or binding), with the old and new value (clamped between `Minimum` and `UpperValue`). | `LowerValueChanged="MyMethod"` |
| `UpperValueChanged` | `RangeSliderCustom` | The upper bound **changes** (drag of the upper thumb, click on the track, keyboard, code or binding), with the old and new value (clamped between `LowerValue` and `Maximum`). | `UpperValueChanged="MyMethod"` |
| `PageChanged` | `PaginationCustom` | You **click on a number or a navigation button** (or arrows / code): the page changes, with the old and new page. | `PageChanged="MyMethod"` |
| `TextChanged` | `RichTextBoxCustom` | The text **changes** (typing, paste, code or clear). | `TextChanged="MyMethod"` |
| `LinkClicked` | `RichTextBoxCustom` | A real hyperlink is **clicked** (new in v0.1.60). `e.Url` + `e.LinkText` carry the target and the displayed text; the library never navigates by itself — your handler decides (open a browser, route internally, ignore). Plain text that merely looks like a URL does not raise it. | `LinkClicked="MyMethod"` |
| `FilesDropped` | `FilePickerCustom` | Files are **dropped** on the field (new in v0.1.60, needs `AllowDrop="True"`). Raised *before* the path is set: `e.FilePaths` lists the dropped paths, `e.Handled = true` vetoes the drop — validate extensions/policy in your handler, the library filters nothing. | `FilesDropped="MyMethod"` |
| `SelectionChanged` | `RichTextBoxCustom` | The **selection or caret moves**. | `SelectionChanged="MyMethod"` |
| `ValueChanged` | `NumericUpDownCustom` | The value **changes** (typing, buttons, wheel, arrows, code or binding), with the old and new value (coerced between `Minimum` and `Maximum`). Negative values work when `Minimum` allows them. | `ValueChanged="MyMethod"` |
| `SelectionChanged` | `ComboBoxCustom` | The chosen item **changes** (click, code or binding), with `e.RemovedItems` / `e.AddedItems` — the standard `Selector` event. | `SelectionChanged="MyMethod"` |
| `DropDownOpened` / `DropDownClosed` | `ComboBoxCustom` | The dropdown list **opens / closes**. | `DropDownOpened="MyMethod"` |
| `SelectedDateChanged` | `DatePickerCustom` | The chosen date **changes** (calendar click, typing, code or binding), with the old and new date (`null` = no date). | `SelectedDateChanged="MyMethod"` |
| `DisplayDateChanged` | `DatePickerCustom` | The month shown by the calendar **changes** (navigation arrows, code). | `DisplayDateChanged="MyMethod"` |
| `CalendarOpened` / `CalendarClosed` | `DatePickerCustom` | The calendar **opens / closes**. | `CalendarOpened="MyMethod"` |
| `Expanded` / `Collapsed` | `ExpanderCustom` | The content **opens / closes** (header click or code) — the standard `Expander` events. | `Expanded="MyMethod"` |
| `PasswordChanged` | `PasswordBoxCustom` / `PasswordRevealCustom` | The password **changes** (typing, paste or code). The event carries no password: read `Password` in your handler. | `PasswordChanged="MyMethod"` |
| `IsPasswordRevealedChanged` | `PasswordRevealCustom` | The password becomes **visible / hidden** (eye click or code). | `IsPasswordRevealedChanged="MyMethod"` |
| `ValueChanged` | `ProgressBarCustom` / `CircularProgressBarCustom` | The value **changes** (code or binding), with the old and new value. | `ValueChanged="MyMethod"` |
| `SelectedFilePathChanged` | `FilePickerCustom` | The path **changes** (dialog pick, typing or code), with the old and new path. Unlike `FilePicked`, it also fires for a path typed by hand. | `SelectedFilePathChanged="MyMethod"` |
| `Opened` | `ToastCustom` | The toast **appears** (`IsOpen` set to true). | `Opened="MyMethod"` |
| `DragCompleted` | `SliderCustom` | You **release the thumb** after a drag — once, at the end of the gesture. Final value in `Value`; `e.Canceled` says if the drag was cancelled. Track clicks and keyboard don't raise it. | `DragCompleted="MyMethod"` |
| `DragCompleted` | `RangeSliderCustom` | You **release a thumb** after a drag — once. `e.Thumb` says which bound (`Lower` / `Upper`); final values in `LowerValue` / `UpperValue`. | `DragCompleted="MyMethod"` |
| `ColorConfirmed` | `ColorPickerCustom` | The Popup **closes with a choice** (swatch, sliders, Hex, outside click, clearing) — once. `e.OldColor`/`e.NewColor`, `e.OldIsEmpty`/`e.IsEmpty`. Escape cancels instead: the opening color is restored and no `ColorConfirmed` fires. | `ColorConfirmed="MyMethod"` |
| `DropDownOpened` / `DropDownClosed` | `ColorPickerCustom` / `TimePickerCustom` | The popup **opens / closes**. `DropDownClosed` is the “save once” moment. | `DropDownClosed="MyMethod"` |
| `TagsChanged` | `TagBoxCustom` | The tag list **changes** — add, remove, replace, move, or `Tags.Clear()` / whole-collection replacement (`Reset`). `e.Action`, `e.AddedTags`, `e.RemovedTags`. | `TagsChanged="MyMethod"` |
| `PasteRefused` | `RichTextBoxCustom` / `TextBoxCustom` / `SearchBoxCustom` / `AutoCompleteBoxCustom` / `ComboBoxCustom` | A paste or drop is **refused whole** by a library ceiling (new in v59): field capacity (`e.Reason = FieldCapacity` — the RichTextBox plain surfaces), size ceiling (`GlobalLimit`), or blocked/unreadable format (`FormatRefused`). Nothing is inserted. `e.AttemptedLength` / `e.Capacity` carry the numbers, `e.IsDragDrop` tells a drop from a paste. Fires exactly once per refused attempt — never for an accepted paste, a sanitized fallback, or native `MaxLength` truncation. Bubbles, so an ancestor can observe it. | `PasteRefused="MyMethod"` |

**Loading without the echoes (new in v56):** every event above that is raised from a value change can be held back while you load data — wrap the sets in a `SilentUpdate` scope (see [Silent loading](#silent-loading-silentupdate)). Gesture events (`DragCompleted`, `ColorConfirmed`, `FilePicked`, `Search`, `Click`…) and WPF-inherited events are never suppressed.

**Observing values (new in v54):** every control that holds a value now raises a real event when it changes (keyboard, mouse, code or binding), so a project using only the library can react without polling. Bounded values (`NumericUpDownCustom.Value`, `RatingCustom.Value`, the `RangeSliderCustom` bounds, `PaginationCustom.CurrentPage`, `SliderCustom.Value`…) are *coerced* the RangeBase way: the effective value is clamped, but your TwoWay binding is never destroyed by the clamping, and internal gestures (clicks, drags, typing) always write back to your source. The library respects its properties (`Minimum`, `Maximum`, masks…) and imposes no showcase validation: negative numbers, for example, stay possible whenever `Minimum` allows them.

```csharp
// Enter: start the search.
private void Recherche_Search(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}

// Click on the magnifier: the same action, with the mouse.
private void Recherche_SearchIconClicked(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}
```

The magnifier shows a “hand” cursor when the mouse hovers it: you can see it's clickable.

---

## Use cases (recipes)

**A login form** — `TextBoxCustom` (name) + `PasswordRevealCustom` (password) + `ButtonCustom` (submit). See [the complete example](#using-it-3-steps).

**A 4-digit PIN code** — `PasswordBoxCustom` with `PasswordChar="*"` and `MaxLength="4"`.

**A quantity in a cart** — `NumericUpDownCustom` with `Minimum="1"`, `Maximum="99"`, `Value="1"`.

**A price** — `NumericUpDownCustom` with `Format="C2"`, `Increment="0.5"`.

**A grade out of 10** — `NumericUpDownCustom` with `Maximum="10"`, or `SliderCustom` with `Maximum="10"`.

**A percentage** — `NumericUpDownCustom` with `Minimum="0"`, `Maximum="100"`, `Increment="5"`, `Format="0' %'"`.

**An age** — `NumericUpDownCustom` with `Minimum="0"`, `Maximum="120"`.

**A search that filters a list** — `SearchBoxCustom` + `TextChanged` (live filter) + `Search` (Enter) or `SearchIconClicked` (click on the magnifier). See [SearchBoxCustom](#searchboxcustom).

**A category (objects)** — `ComboBoxCustom` with `DisplayMemberPath="Nom"` and `SelectedItem` bound to your object. See [ComboBoxCustom](#comboboxcustom).

**Cards in a list** — `ListBoxCustom` with `CardCustom` rows: `SelectedItem` gives you the chosen object directly. See [ListBoxCustom](#listboxcustom).

**An options panel** — `CardCustom` with a title and controls inside (button, switch, checkbox...).

**<a id="isloading-en-action"></a>A loading button (save, download)** — `ButtonCustom` with `IsLoading="True"` during the operation, then `False` when it's done. The click is ignored while loading, so no double-click restarting the action:

```csharp
saveButton.IsLoading = true;
await SaveAsync(); // your API call / your save
saveButton.IsLoading = false;
```

**A download with a progress bar** — `ProgressBarCustom` with `Maximum` = the total size, `Value` = the bytes received:

```csharp
bar.Maximum = totalSize;
bar.Value = receivedBytes; // the bar fills on its own
```

**A password meeting a standard** — `PasswordRevealCustom` with `ShowPasswordStrength="True"`, then you read `Strength` in code to check the password is strong enough before accepting:

```csharp
if (motDePasse.Strength >= PasswordStrength.Good)
{
    // password accepted (at least 3 criteria out of 4: 8+ characters,
    // uppercase + lowercase, digit, special character)
}
```

**A single choice (size, color, plan)** — `RadioButtonCustom` with the same `GroupName` for the whole group.

**A birth date / an appointment date** — `DatePickerCustom` with `SelectedDate` bound to your property, `DateFormat="dd/MM/yyyy"`.

**Settings in tabs** — `TabControlCustom` with one `TabItem` per section (`Header="General"`, `Header="Account"`, `Header="Advanced"`).

**A collapsible advanced section** — `ExpanderCustom` with `Header="Advanced options"` and `IsExpanded="False"` by default.

**Pick a file and show it** — `FilePickerCustom` + `Filter` (show only the right type) + `FilePicked` (react to the choice). See [FilePickerCustom](#filepickercustom).

---

**An appointment time** — `TimePickerCustom` with `SelectedTime` bound to your property, `MinuteStep="15"` (by quarter-hours) and `TimeChanged` to react to the choice.
**A document's categories** — `TagBoxCustom`: you type the category, Enter, it's a chip; the X removes. On save, you read `Tags`. See [TagBoxCustom](#tagboxcustom).

**A ticket's labels** — `TagBoxCustom` + `TagAdded` / `TagRemoved` (know when to save) + `MaxTags="5"` (no more than 5 labels).

**A recipe's ingredients** — `TagBoxCustom`: you type the ingredients one by one, or you paste “flour, sugar, butter” + Enter (the comma splits, 3 ingredients at once).

## Roadmap after 1.0.0

- **Semantic UIA headings in the Markdown preview** — rendered Markdown headings currently carry no UIA heading semantics (style ranges + paragraph markers only), so a screen reader cannot navigate the preview by headings. This is a dedicated post-1.0.0 project: it touches the renderer deeply and will be validated with Narrator.
- **Native DE/ES proofreading** — the 71 UIA string keys × 4 languages (FR/EN/DE/ES) ship as-is in the beta; a native-speaker proofread of the German and Spanish strings is planned before the 1.0.0 final.

## Version history

- **v1–v3** — The 3 fields (text, password, password + eye). `PasswordBox` is sealed in WPF: passwords are wrappers (`Control`), not inheritances.
- **v4–v5** — Eyes embedded as base64 in the `.cs` (the file travels alone) + warning fixes.
- **v6** — Neon on the 3 fields + base size + high-quality eye.
- **v7** — White background by default + the eye moved out of the button (that was the real `EyeColor` bug) + `VERSION` counter at the top of the file.
- **v8** — The eye is re-tinted pixel by pixel (same size, same position) + `EyeHoverColor` + the field no longer grows with the text.
- **v9** — `SearchBoxCustom` + `NumericUpDownCustom`.
- **v10** — `ComboBoxCustom` + full verification pass.
- **v11** — `Watermark` / `WatermarkColor` on the 3 fields + custom icons for search.
- **v12** — Magnifier + X embedded as base64, exactly like the eyes.
- **v13** — Neon on `CardCustom` + black text by default + semi-transparent Watermark (0.6) + Watermark behind the text + `IconHoverColor` / `ClearIconHoverColor`.
- **v14** — White theme: readable dropdown selection + the list follows the field when scrolling + black card titles by default + row hover + gray hover veils.
- **v15** — Button with icon (`Icon` / `IconWidth` / `IconSpacing`) + magnifier click (`SearchIconClicked`) + number `Format` + `TitleFontWeight`.
- **v16** — Hover no longer hides the selection (ListBox + ComboBox list) + Watermark aligned with the caret + ComboBox field text bound to `Foreground` (black by default).
- **v17** — Defaults cleaned up (white background + black text on the 12 controls, no more pale gray on pale gray) + light example cards in the showcase (the examples show the real defaults) + one “Code to copy-paste” block per control (all properties).
- **v18** — Hover turns the text black (ListBox + ComboBox list): white text no longer stays white on the light hover background.
- **v19** — `NumericUpDownCustom`: `UpText` / `DownText` — the +/− button symbols are changeable (`"+"` / `"-"`, `"˄"` / `"˅"`, `"↑"` / `"↓"`...; default `"▲"` / `"▼"`).
- **v20** — `UpText` / `DownText` **removed**, replaced by `Symbols` (`StepSymbols` enum, like `Visibility` in WPF: predefined options, not free text): `Triangles` (default), `PlusMinus`, `Chevrons`, `Arrows`.
- **v21** — Black `Foreground` by default **set at creation** (`SetValue`, not `SetCurrentValue`: the window's light `Foreground` inheritance overrode it, you had to write `Foreground="Black"` in XAML); showcase example cards dark again; `PasswordBox` / `PasswordReveal` watermark re-aligned (the v16 `Padding` pushed it too far right); `SearchBox`: round hover for the magnifier + `SearchIconHoverBackground` / `ClearIconHoverBackground`; the mouse wheel scrolls the page even on a text field; `ComboBox` `IsDropDownOpen` example in 2nd position.
- **v22** — `ToggleSwitchCustom`: images for the track and thumb (`OnTrackImage` / `OffTrackImage` / `OnThumbImage` / `OffThumbImage`, `ImageSource`, `null` = the color) — the image replaces the color for that state, clipped by the shape (pill / circle); the track and thumb are updated in code (`RefreshTrackAndThumb`, `ImageBrush` `UniformToFill`).
- **v23** — `ComboBoxCustom`: `IsEditable` (type to filter the list); `PasswordRevealCustom`: `RevealOnHover` (`bool`, false by default — the eye disappears when active, hovering the field reveals the password); `ToggleSwitchCustom`: `OnContent` / `OffContent` (`null` by default = `Content`); `ListBoxCustom`: `EmptyText` (text when the list is empty); `NumericUpDownCustom`: `ShowUpDownButtons` (true by default), `IsMouseWheelEnabled` (true by default — false = the wheel scrolls the page), `ShowButtonsOnHover` (buttons visible only on hover); `CardCustom`: `HeaderBackground` (`null` by default = no band); `ButtonCustom`: `IconPosition` (`Left` / `Right` enum, `Left` by default). `IsReadOnly` (passwords) and `ClearClicked` (search) not implemented — awaiting a decision.
- **v24** — `ButtonCustom`: the icon is stuck to the edge (`IconSpacing` = distance to the edge), the text stays centered (grid instead of the centered StackPanel); `CardCustom`: `HeaderBackground` follows the card's `CornerRadius`; `SearchBoxCustom`: the magnifier/X hover didn't show (the borders didn't exist yet at `OnApplyTemplate` — found on demand) and the hover follows the bar's `CornerRadius`; `ComboBoxCustom`: the `Placeholder` becomes a watermark in the `IsEditable` field; showcase: the wheel on a `NumericUpDown` changes its value (the showcase's `PreviewMouseWheel` swallowed it and scrolled the page instead).
- **v25** — `ButtonCustom`: the icon is “in between” — at `IconSpacing` from the text, centered text (the row is shifted by half of `IconWidth` + `IconSpacing`); `IconSpacing` is the icon/text spacing again, default 16 (was 8, then distance to the edge in v24); `ComboBoxCustom`: `RefreshDisplayText` no longer writes the `Placeholder` in the editable field (it stayed as black text over the watermark); showcase: the button examples icon is black (new image `loupe-noir.png`), the `HeaderBackground` example has a rounded card (`CornerRadius` 10).
- **v26** — 5 new controls: `RadioButtonCustom` (circle + `GroupName`, `CheckColor`, `BoxSize`, `BoxSpacing`); `ProgressBarCustom` (`Value` / `Minimum` / `Maximum`, `ShowPercentage`, `FillBrush` / `TrackBrush`, `BarHeight`); `DatePickerCustom` (`SelectedDate`, `DateFormat`, `FirstDayOfWeek`, `Watermark`, `Calendar` calendar; image background already possible with `Background` = `ImageBrush`, documented, no property added); `TabControlCustom` (real `TabControl` underneath, `TabPosition` = `Top` / `Bottom` / `Left` / `Right`, selected / unselected tab colors); `ExpanderCustom` (`Header`, `IsExpanded`, `ExpandDirection` = `Down` / `Up`, `HeaderBackground`, `ArrowColor`). New properties: `ButtonCustom` `IconColor` (tint, monochrome only — a color image stays as-is) + `IsLoading` (spinning arc, click ignored); `NumericUpDownCustom` `Prefix` / `Suffix` (display only); `TextBoxCustom` `ShowClearButton` (false by default) + `ClearIcon` / `ClearIconColor` / `ClearIconHoverColor` / `ClearIconHoverBackground` (like search); `PasswordRevealCustom` `ShowPasswordStrength` (false by default) + `PasswordStrength` enum (`Weak` / `Fair` / `Good` / `Strong`, readable in code via `Strength`).
- **v27** — Fixes from Samuel's visual test. `ButtonCustom` `IsLoading`: the template's `RotateTransform` was frozen (WPF freezes template objects) — animating its `Angle` raised `InvalidOperationException` (the exception when clicking `ButtonCustom` in the nav); the rotation is created in code (not frozen). `RadioButtonCustom`: the dot never showed (its `Visibility` set in code blocked the `IsChecked` trigger) — it uses `Opacity` like `CheckBox`'s checkmark, and its size follows `BoxSize` (diameter = `BoxSize` / 2). `ProgressBarCustom`: default `CornerRadius` `1000` (pill) → `6` (rectangle, slightly rounded corners). `DatePickerCustom`: the ▼ arrow becomes a code-drawn calendar icon + `CalendarIconColor` (`null` = `Foreground`) + `CalendarBackground` (Popup background, `null` = white, accepts `ImageBrush`); `FirstDayOfWeek` explained (first calendar column). `TabControlCustom`: `TabHeight` (`32`, tabs no longer cut) + `TabBackground` (bar background) + `TabFontWeight` + `SelectedTabBorderBrush` (`null` = `TabBorderBrush`) + `TabSpacing` (`4`); the tab bar touches the content area (no more 4 px gap).
- **v28** — Fixes from Samuel's visual test. `ButtonCustom`: new `LoadingColor` property (`Brush`, `null` = `Foreground`) — the loading arc color (before, it was always the text color). `DatePickerCustom`: the `Calendar` now follows `CalendarBackground` — before, its white inner background stayed visible as a white border around the calendar when changing the Popup background (when `CalendarBackground` isn't set, the calendar stays transparent). `TabControlCustom`: `TabSpacing` no longer adds top or bottom margin — the uniform margin cut the tabs (the `TabPanel` doesn't count vertical margin in its height); the converter is renamed `DoubleToHorizontalMarginConverter` (`TabSpacing` / 2 left and right, 0 top and bottom).
- **v29** — `TabControlCustom`: the tabs were no longer cut, but their 4 rounded corners left a dark notch on the content side. The content-side corners are now square (`TabCornerRadiusConverter`): the tab sits flat on the content area.
- **v30** — `TabControlCustom`: tabs cut on the right and bottom, and badly embedded. The `TabSpacing` margin moves from the `TabItem` to the `tabBorder` (in the template, so in the desired size); the selected tab no longer has a border on the content side and overlaps the page border by 1 px (one single surface).
- **v58** — Samuel's v57 test report (19 OK / 17 Problems) + the VIE-02 crash from his Windows journal, all fixed at the root: popup controls (7) no longer call `PointToScreen` on a disconnected visual and close cleanly on unload; the mouse wheel has a single owner (lists no longer jump to the end in one notch; 3 lines per notch); `RichTextBoxCustom` popups re-anchor to a visible target (color, highlight and search work at 400 px), block editing by click is reliable, counters are incremental (typing ~70× cheaper at 100k characters), and the Source/Preview toggle only shows in Markdown mode; `ToggleSwitchCustom.InvertOnOff` is a real 180° rotation; `ListBoxCustom.ItemBadgeTextPath` resolves against each item (and repairs itself on late containers); `TagBoxCustom` layout is stable (no more oscillation, no Dispatcher saturation) and accepts Excel-style separators (`,;` tab, line breaks — pasted text converts immediately); `Badge` bottom positions use the full cell; the calendar's square artifact is clipped round; Toast stacking no longer oscillates; all 7 text fields keep a fixed width while typing; `BorderBrush` / `BorderThickness` are honored everywhere with WPF-standard defaults; brushes frozen (119 sites). New: `RatingCustom.IconColor`, `ListBoxCustom.ItemHoverBackground`, `ComboBoxCustom.Text`, `AutoCompleteBoxCustom.DropDownOpened` / `DropDownClosed`, `CornerRadius` on `SliderCustom` / `TabControlCustom` / `DividerCustom` / `ScrollViewerCustom`, `ThemeManager.DefaultTheme` (removing the active theme falls back to Light). W4–W9 and W14–W16 from the StressTest report are fixed (bounds coercions, alpha hex `#AARRGGBB`, `MaxLength` keeps programmatic passwords whole). Defaults Samuel asked for: transparent tab-bar background, `DividerCustom` = plain line by default. Showcase: generator rebuilt (fixed light preview scene, real witnesses, text-line editors for Card/ScrollViewer, shared-page links generated from the real properties, Scrollbar page reduced from 48 to 14 cards), themes page with code examples. Showcase: 545 examples + 45 code blocks, 42 pages, 751 properties, 45 events, 1229 language keys. Tests: console 187 OK, StressTest harness 119 scenarios, MesFilms covers every novelty. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test and the full harness run are still to do.
- **v0.2.2** — Corrections from Samuel's v0.2.1 report (39 OK / 21 minor / 9 major) + local journal: halo family actually visible (Ring/FieldFocus inside the box, Glow soft with no fill, held glow settles instead of a permanent neon frame, hover+focus held effects coexist, composite focus kept), LiquidWave stripes clipped to the colored fill with head following the value both ways, CometTrail centered on the true ring and followed, CheckDraw linear trace + box-only unchecked bounce, PopupUnfold no spawn, PillSlide true travel bounded at the ends, TagPop on the new tag, SearchFocus without parasitic underline, Tilt pseudo-perspective converging per frame with synchronized held TiltShine reflection, Entrance deferred until visible, ScrollViewer/Divider/ListBox interaction defaults, new `RippleOut` (name to validate, catalogue 37). Controls: `FilePickerCustom.IsEditable` defaults to `true` (explicit `False` locks), CheckBox/RadioButton collision = content not the full row, Expander string Header/Content wrap multiline. Theme interpolation: linear RGB evenly spread (Samuel's request), one dictionary wave per frame, no identical-color install, first-frame anchored clock. Showcase: EnableDefaults A/B/C witnesses, generator completed (Duration/Intensity/Easing/Enabled + CustomAnimation named, clamped generation), live IsThemeTransitionInProgress example, RippleOut + Expander multiline cards (834 cards). StressTest ANIM-37..48 (denominator 490), console 403. VAL-08/SEC-39 local signatures documented with reopening thresholds, no ceiling touched.
- **v0.2.1** — Corrections from Samuel's v0.2.0 report (43 non-OK + 3 reserves): no default/mandatory animation (`EnableDefaults` completes only marked controls), held focus/glow family, visible catalogue (Flip 360°, bounded TiltShine, LiquidWave halved + `FillBrush` color, Ripple transparent ring), adorner bounded to its element (neon-rectangle closed), vsync interpolation + fluid wave, free theme durations (0 ms = classic), easing applied to keyframes. Showcase: one animation per example, ListBox/ScrollViewer/Divider/RichTextBox examples, findable Reduced motion / off-identical cards, `AnimationRegistry` generator with copyable XAML + C#, animation properties in the generator, give/create explanations (833 cards). StressTest ANIM-32..36 (denominator 478) + local-journal harness fixes.
- **v0.2.0** — Animations wave 3 ThemeManager (Samuel GO 2026-12-18): opt-in theme transitions — `TransitionMode` None (default, instant exact) / Interpolation (`ThemeTransitionDuration`, 0 = instant, 250 ms default, interruption from displayed color, custom gradient switches instantly, exact brushes reinstalled) / Wave water-drop (`ThemeWaveDuration` 500 ms, origin Center or click point via `ApplyTheme(name, point)`, `ThemeWaveDistortion` Subtle default / Strong to compare visually, wavy geometric border + secondary rings, capped capture in a non-clickable adorner over the already-installed new theme, active window only, named fallbacks to interpolation/instant, veto = no animation, reduced motion = instant). Showcase Themes +6 cards and Animations +2 cards (820), ANIM-21..31 stress scenarios (denominator 473).
- **v0.2.0** — Animations wave 2 generalization (Samuel GO 2026-12-18): 13 new signatures on all remaining controls (RadioRing, StarCascade, ToastBounce, TabSlide, PopupUnfold, LiquidWave, CometTrail, PillSlide, PagePop, TagPop, SearchFocus, ThumbGrow, FieldFocus), per-control `EnableDefaults` defaults documented, `Attach` in all 31 constructors, per-control exception still wins, off = exact current behavior. Showcase Animations page +13 cards (812), ANIM-13..20 stress scenarios (denominator 462).
- **v0.2.0** — Animations wave 1 pilot (Samuel GO 2026-12-18, full striking catalogue delivered in waves): shared engine `Animations.cs` — `AnimationManager.EnableDefaults` opt-in (default off = exact current behavior), `IntensityLevel` Subtil/Normal/Marquant (amplitude + duration), attached moment properties everywhere (Entrance/Hover/Press/Focus/StateChanged, default null, explicit `None` and `AnimationEnabled=false` win over the global), `AnimationDuration` 150 ms / `AnimationIntensity` / `AnimationEasing`, 19 generic catalogue animations + 4 pilot signatures (Button Ripple from click point + elastic press, CheckBox drawn check + bounce + mini ripple, ToggleSwitch droplet thumb, Expander elastic unfold, Card mouse tilt + shine), `AnimationRegistry` level 2, contained free delegate level 3, Windows reduced-motion respected, opacity/transforms only, interruption from current position. Showcase Animations page (16 cards), ANIM-01..12 stress scenarios (denominator 454). Wave 3 (ThemeManager wave) not started.
- **v0.1.90** — Fluidity lot (Samuel's v0.1.89 report: CircularProgressBar `IsIndeterminate` animation "a bit laggy again"): removed the library's only `Timeline.SetDesiredFrameRate(anim, 60)` cap — `DesiredFrameRate` limits, it never guarantees 60 fps — so the spinner now runs at the display refresh rate like ButtonCustom `IsLoading` and ProgressBarCustom (geometry/alignment from v0.1.89 untouched); TPL-04 samples the spin for ~2 s (distinct steps/s, median/p95 delta, `arc.Data` same reference, `LayoutUpdated` = 0). PERF-09 (CI 365 Lent 69,383 ms / 21,000 ceiling): no library optimization on that journal (98.1 % external wait, cpuThread 0–0.87 %, GC pauses 0–3.7 ms, healthy counterfactual ~1.4 s; formal signature indeterminate, paired witness skipped) — journal-only v7 discriminant trap: independent-thread 250 ms heartbeat for the whole scenario, paired witness moved before seg1, per-pose >1/>10/>40 ms histogram per block; C1..C5 criteria, thresholds and ceilings unchanged.
- **v0.1.89** — Expander logic requested by Samuel: non-null `ValidationState` allocates the message space below/above without touching the field size (`Height` = field height, total = `Height + space`, `null` removes it), same for `ShowPasswordStrength="True"` (+12 px below, field untouched); CircularProgressBar track/arc re-aligned at odd and non-square sizes (layout rounding off on both, identical centers), multi-size TPL-04 proof, VALSTATE-01 fixed-Height family proof.
- **v0.1.88** — Report v0.1.87 corrections (NO-GO 0.2.0): ValidationState Normal shows no message by default (new shared `ShowNormalValidationMessage`, opt-in), Button `IsLoading` pressed feedback restored (click still blocked in OnClick, IsEnabled untouched), password `IsValid` decoupled from ValidationState (verdict only, no imposed message), FilePicker hover neutral by default, CircularProgressBar track/arc exactly overlaid, `PresetSwatchSize` default 32, ComboBox text inset aligned with TextBoxCustom, PasswordReveal open-eye +1px and strength bar below a normal-size field, separated FilePicker/PasswordBox examples, `IsRegexValid` example, LinkClicked link-creation example.
- **v0.1.87** — Five new built-in themes requested by Samuel: `Ocean`, `Violet`, `Sakura`, `Crimson`, `Neon` (nine built-in themes total, 10 brushes each, registered out of the box, non-removable like the first four). Showcase selector and ThemeManager page updated (nine apply buttons); THM-01 and the console registry test now cover all nine.
- **v0.1.85–v0.1.86** — Samuel's filled v0.1.84 report batches: generator crash fixed, wheel relay, SearchBox scroll, NumericUpDown negatives, RichTextBox toolbar font + StyledText, TagBox editable, IsValid separated from the error message, ComboBox duplicates removed, Watermark unified (Placeholder alias kept), ColorPicker sliders + `PresetSwatchSize` 40, cosmetic 1px/hover fixes, separated examples, code on cards, shared ValidationState. CI 360: 442/442.
- **v0.1.84** — CI 355 follow-up: fixed a real regression from the v0.1.83 always-push views (TXT-01, 5 MB document: layout 68,742 ms vs 207 ms at CI 354) — Markdown segment merging is now linear (StringBuilder instead of quadratic string concatenation) and one model read feeds both StyledText/MarkdownText per render. Scenarios TPL-11/TPL-04/VALSTATE-12/TXT-05/TXT-25 updated to the new report contracts; PERF-09 Lent proven a host episode in the journal (native text witness stalled identically), no ceiling changed.
- **v0.1.83** — Samuel's filled report batch (2026-12-16, 8/10, animations NO-GO until everything is OK): theme selector follows the theme, CircularProgressBar visible by default, wheel fixes (NumericUpDown/Password/AutoComplete), RichTextBox (font size keeps selection, SearchText highlights, ToolbarBackground corners, MarkdownText/StyledText always pushed), TagBox Excel paste, validation never crushes the field, Expander/Card/FilePicker, DatePicker popup, Button `IconSpacing` 8 + `IsLoading` blocks input, ComboBox `Watermark`/`WatermarkColor` aliases, CheckBox `CornerRadius` 3 + `HoverBackground`, ColorPicker sliders + `PresetSwatchSize` 15, MessageBox centered + owner icon, public names `IsTrack`/`GuardedContentPresenter` (obsolete aliases kept). **Breaking**: `DividerCustom.TextCornerRadius` removed — use `CornerRadius`. Showcase: exact property-name titles everywhere, Light/Dark/Green/Sunset, search selects only on click, Generator witness show/hide, missing examples added.
- **v0.1.82** — Toast overlay fix: `ToastCustom.Show` spans the whole host Grid (no longer squeezed into cell 0,0, e.g. the MesFilms sidebar column) with maximum ZIndex; declared toasts also default to maximum ZIndex (toast-over-toast allowed, click stops at the top one). Scenario VAL-66, denominator 442.
- **v0.1.60–v0.1.81** — Post-v59 hardening loop (2026-12-12 → 2026-12-14): StyledText/MarkdownText two-view RichTextBox, LinkClicked, Apply/Toggle formatting, shared ValidationState, MessageBoxCustom, ThemeChanging, FilePicker drag-and-drop, SearchDelay, TimePicker steps, ListBox EmptyContent, large Markdown tables split above 2,000 cells, ComboBox `ExposeItemsToAutomationWhenClosed` opt-in, theme-linked selection popups, zero build warnings. Stress denominator 441 scenarios; CI 349: 440/441.
- **v59** — Architecture transfer (lots 1–5) + hardening. All 31 controls converted to XAML templates (`Themes/Generic.xaml`, `DefaultStyleKey`, `TemplatePart` ×261), multi-target net6/8/10, no `#if`; shared helpers (popup follow/anchor, 72-key ×4-language string table, icon tint, safety bounds). `RichTextBoxCustom` split: public hardened `MarkdownParser` / `MarkdownRenderer` / `MarkdownOptions` (1M-char / 10 000-block caps, controlled links, iterative search). **Breaking**: passwords aligned on the base WPF contract — `Password` is no longer a dependency property; `SecurePassword` returns a defensive copy, `Clear()` exists, the reveal field is erased (text + undo) on mask. `DataHelper` writes versioned JSON and reads both formats (legacy parser kept bit-for-bit). `ComboBoxCustom` got a dedicated view: dropdown order = source order, host view state never corrupted. XAML paste blocked by default (`AllowXamlPaste=false`, paste and drop). The showcase English mode was removed (library `UiLanguage` kept). Validation fixes: invalid `BasedOn {x:Type Control}` removed, template resources moved to `ControlTemplate.Resources`, `MultiTrigger`→`MultiDataTrigger` sealing fix, highlighter toggle + single color button with integrated chevron + outside-click dismissal (Escape cancels). Hardening: UIA AutomationPeers on 17 controls, `Common.cs` split into 6 thematic files, complete XML docs, NuGet packaging 1.0.0-beta.1 (SourceLink, symbols, package validation), `XmlnsDefinition` (no `xmlns` line needed), design-time assembly (toolbox drop = real Width/Height + sample content, resize edits size like native controls) and default minimum sizes. Showcase: 627 examples, 42 pages, 778 properties, 50 events. Tests: console 345 OK, StressTest harness 302 scenarios (28 added 2026-12-06 after the 0f2d321 run: VAL-62..65, UIA-19, VIE-17, HORM-19, THM-02, SEC-38..40, DRG-01, CLV-01..03, AK-01, CUL-01/02, DPI-01, IMP-01, FUZZ-01..05, DEM-01..03) (UIA-01..18, VIE-16, DSG-01, TXT-19/20/21/22, THM-01, SEC-37 hostile DataHelper pushed to the limit, MAX-01..10 maximal stress, HORM-01..19 extreme stress: endurance, multi-window popups, DPI scales, real SendInput, UIA tree walk, extreme cultures/dates, 5 000 controls, 1 000 popups, 5M-char text, 100 000 bindings, 1 000 theme switches, threaded sets, pathological Markdown). Journal fixes (2026-12-04 first Windows run, 13 crashes / 2 freezes / 65 anomalies / 17 slow): Segmented UIA provider casts, ComboBox/AutoComplete/SearchBox item text resolved by the library instead of WPF DisplayMemberPath (hostile-dictionary crash), RichTextBox Document ownership on template reapply, TagBox incremental pastille sync, frozen-brush clone independence, SecureString 65 536 cap, toolbar Toggle via UIA, overflow hamburger fix, wheel relay single-scroll, Rating/search hot-path optimizations; `RichTextBoxCustom` gained the harmonized ScrollBar* property set (12 properties, same names/defaults as ScrollViewerCustom). Round-2 fixes (2026-12-04 second Windows run, 151 OK / 4 crashes / 1 freeze / 37 anomalies / 17 slow): RichTextBox UIA peer works before layout (implicit style resolution), GDI clipboard images convert and paste, theme string-key resources resolved through the theme style (preset swatches, ScrollViewer thumb), Pagination coercion persistence across TotalPages=0, ProgressBar/Circular TwoWay source rewritten to the effective value, DatePicker calendar focus + Escape, Delta=0 wheel swallowed, consumer toolbar elements keep their declared order after overflow, Markdown preview render cache, password strength Good at 12+ chars / 2 types. Round-3 fixes (2026-12-04 third Windows run, 186 OK / 2 crashes / 1 freeze / 21 anomalies / 16 slow): ListBox item badges actually created (template root found by FindName — they were silently missing), DatePicker/TimePicker open-close no longer commits an untouched text (time-of-day preserved at the MaxValue bound), RichTextBox UIA peer loads the library theme style itself when queried before connection, image-only paste inserted directly by the library (native XamlPackage round-trip dropped), append-only external Text sets extend the existing Run instead of reformatting the whole document (journal-style hosts), Rating icon updates touch only changed icons (~230 → ~34 dependency-property sets per cycle at Maximum=100), ColorPicker swatches updated in place instead of rebuilt, CardCustom gained a UIA Group peer (it was invisible to screen readers), vertical Slider/RangeSlider track width honors TrackHeight/ThumbSize, NumericUpDown reformats when the Language property changes. Exhaustive line-by-line audit (2026-12-05, team 3 — display/containers/scrolling): Expander badge crash on template reapply and CircularProgressBar badge crash fixed; Button hover no longer destroys a consumer RenderTransform, IsLoading now coerces IsEnabled, selected text readable (presenter-targeted SelectedForeground), access keys work, content alignments honored; Expander gained HeaderTemplate/HeaderTemplateSelector/HeaderStringFormat (+3 properties); wheel scrolling rewritten on the IScrollInfo line contract (RichTextBox/pixel lists ~48 px per notch, Shift+wheel horizontal, page-scroll setting honored, relay to plain WPF ancestors); RichTextBox text-cache splice can no longer corrupt Text on lists/tables/embedded elements, read-only toolbar inert, shared Document cloned instead of crashing, FindNext follows the caret; Toast closed reserves no space, consumer Margin/transform respected, timer pauses off-tree; ProgressBar/Circular finite bounds + overflow-safe ratio + Value animations preserved; Divider renders at full opacity by default. Exhaustive UIA audit (2026-12-05, team 6 — every AutomationPeer traced into the base WPF mechanisms): real-client pattern exposure verified end-to-end (GetPattern, not casts), every peer guarded against hostile consumer objects (names, help, access keys, item peers, selection providers — a hostile item can no longer crash the host through fireAutomationEvents), ComboBox exposes Selection with per-index item peers (duplicates distinguished) and real children when open, composite façades focus correctly through UIA SetFocus, ProgressBar/Circular withdraw RangeValue when indeterminate, RangeSlider RangeValue.Maximum follows UpperValue, Pagination bounds stay coherent at TotalPages=0, UIA poses use SetCurrentValue (TwoWay bindings survive screen-reader interaction), UIA names localized (FR/EN/DE/ES: Pagination, TimePicker/DatePicker buttons, TagBox remove buttons, Toast close, RichTextBox toolbar), RichTextBox preview serves the rendered text to screen readers with promoted link children and a single TextChanged event per change, a FlowDocument already hosted elsewhere is cloned (bounded) instead of crashing layout, Password peers expose Text/Scroll without ever revealing the clear text. Round-5 partial fixes (2026-12-05 Windows run, 53 OK / 2 crashes / 10 anomalies before the L5F-04 freeze): ListBox/TabControl guarded DisplayMemberPath no longer throws on the native selector posed by the base callback (aligned on ItemsControl.CheckTemplateSource, Style-selector + local DisplayMemberPath permitted); RichTextBox UIA TextChanged coalesced to one event per Text set; TextBox clear button UIA name actually posed on the live button; ComboBox item peers report PositionInSet/SizeOfSet; Toast.Show honors a Panel host and a closed Toast measures 0 regardless of template; style MinWidth/MinHeight removed from 14 controls (explicit Width/Height honored again, drop size comes from the design-time initializers); wheel over a popup at its end no longer scrolls the page behind; Toast host-follow restores a null RenderTransform; scrollbar thumbs keep a 20 px minimum. **Compiled, 0 errors ×3 targets**; Anomalies deep-dive (2026-12-05, after the full round-5 run): RichTextBox UIA TextChanged now exactly one per pose on all four paths (typing, preview toggle, Document set, Text set — including same-text formatting-only Document replacement and mid-block-edit toggles); item-peer caches hold weak values with purge (hostile items no longer retained for the peer's lifetime under churn); spinner clocks track their animated transform (no orphan Forever clock on transform swap, consumer transforms restored, Button spinner pauses off-screen); closed Toast adopts an explicit Margin=0 and a Margin Binding survives (effective margin 0 while closed, restored on open); Markdown parser differentially verified against a reference implementation (>6 000 cases incl. pathological charges, zero divergence). Latent-anomaly sweep (2026-12-05): every AutomationPeer guarded against hostile consumer objects on all read paths (AccessKey, LabeledBy, item cores, ScrollItem, delegated Scroll with correct ParamName); UIA SetValue on TextBox/SearchBox/AutoComplete/Slider no longer destroys TwoWay bindings (guarded providers posing SetCurrentValue — the native peers end on the CLR setter); SearchBox/AutoComplete suggestion lists exposed as UIA children when open; localized UIA names for NumericUpDown ± buttons, ColorPicker channel sliders, RangeSlider thumbs, FilePicker browse and field buttons, refreshed on language change (72 keys ×4 languages). Round-5 complete-run fixes (2026-12-05 Windows run, 258 OK / 2 crashes / 2 freezes / 37 anomalies; slow scenarios set aside by Samuel's decision): VAL-60 crash closed (guarded DisplayMemberPath check now refuses exactly what native ItemsControl refuses, Style case permitted); VAL-13 crash closed (TagBox TagEventArgs/TagsChangedEventArgs invoke handlers directly — DynamicInvoke no longer wraps handler exceptions in TargetInvocationException); TXT-08 freeze closed (RichTextBox text-cache splice computed in document space — it failed on every keystroke at a paragraph end, O(n²)); VAL-08 freeze closed (ComboBox dedicated-view Refresh deferred to popup open while closed — a 50 000-item pose no longer generates invisible containers, ~70 s → immediate); UIA-08 closed for real (the text-adapter unsubscribe went through an internal delegate type that threw silently — now unsubscribed via the container's ChangedHandler field, exactly one UIA TextChanged per pose); INCC leak closed (ComboBox/Segmented/SearchBox/AutoCompleteBox/TagBox subscriptions to consumer collections are tree-bound — unsubscribed on Unloaded, resynchronized on Loaded; a shared long-lived ObservableCollection no longer retains a removed control; new scenario VIE-16, and the VIE-01 bisection named the ItemsControl family); TagBox TagsChanged raises Reset on return to the tree so bindings resync; NumericUpDown invalid poses keep the previous effective value under Binding too (native RangeBase parity, VAL-49); ListBox/TabControl guarded text selector is permanent (no native-selector window); popup focus is deferred until the popup content is loaded (DatePicker/TimePicker/ComboBox focus no longer lost); ProgressBar/Circular infinite bounds are open (VAL-05: Maximum=+∞ no longer crushes Value to 0, a non-finite pose keeps the previous effective value); FindNext/FindPrevious start-of-search and overlap semantics corrected; block-edit confirmation is one Undo unit again (trailing-paragraph comparison fixed); toolbar overflow stays open during font choice (StaysOpen + manual outside dismissal); block editor focus establishment verified over two dispatcher cycles. DataHelper hostile pass (2026-12-05, SEC-37 at Samuel's request): parse results memoized per string instance (ConditionalWeakTable — repeated GetDataValue/FindByData no longer re-parse; 10 000 Gets on a 100 000-pair Data went from quadratic to dictionary lookups, GetAllData still returns a copy); FindByData with a null value no longer matches elements lacking the key (presence is FindByDataName's job) and parses each element once; JSON marker detection is whitespace/case tolerant for routing while acceptance still requires the exact compact marker, so a spaced forged marker is rejected cleanly instead of producing legacy ghost keys. Windows validation by Samuel. Mega-mandate (2026-12-05 run 507d5b1: 229 OK / 0 crashes — first crash-free run — / 1 freeze / 17 anomalies / 26 slow; objective: next run 0 freezes, 0 anomalies): VAL-08 freeze closed at the root (the closed ComboBox list detaches its ItemsSource while the dedicated view is dirty, so a 50 000-item pose generates zero containers until the popup opens); VAL-60 dispatcher exception closed (deferred re-posing of the guarded selector on ListBox/TabControl — no DisplayMemberPath/ItemStringFormat/ItemTemplateSelector combination throws anymore, both orders, both controls); UIA-11/15 closed (guarded item names are findable through the real ItemContainer.FindItemByProperty client path); TXT-04/TXT-08 closed (block confirmation applies and closes again; paragraph-fusion deletions count symbols in document space — counters exact after fusion); L5F-04 slow layout cycle cut at the source; HORM-09 closed (sibling-popup focus exemption — AutoComplete opens during simultaneous popup phases); TPL-01/02/10 closed (Card badge hidden on null, vertical Slider badge anchored Bottom via a dedicated vertical trigger, TagBox comma commits via OriginalSource guard); MAX-04 cold render cut by keeping the transient Visible scrollbar before first measure; MAX-09 RTF paste threshold recalibrated on measured inherent cost; retention family VIE-01/16/MAX-07 closed with discriminating filets (forced-cleanup expiration + split bisection); slow-scenario pass: FindNext pointer cache (quadratic ~25M symbol steps removed), language refresh coalesced, scrollbar preparation skipped when already visible, alignment applications coalesced last-wins with already-aligned skip, TagBox lot sync incremental (append-only lots insert only new pills), Rating/Slider pose coalescing, SecureString built in one pass, and every remaining slow scenario justified by a measured dominant cost with separated timers (SEC-36/22, HORM-08, MAX-03, TPL-05, VIE-14 thresholds recalibrated on measured inherent costs; the HORM-08 merged-dictionary theme optimization stays a pending decision). Independent re-verification round (2026-12-06, three read-only auditors re-reading every mandate fix against its proven mechanism): residual holes found and closed — ComboBox selection now preserves the selected occurrence among equal duplicates and raises SelectionChanged when a kept absent item appears; the guarded template selector yields to implicit DataType templates, no longer destroys a consumer Binding on ItemTemplateSelector, and explicit TabItem headers ignore DisplayMemberPath like native; UIA item names honor LabeledBy and access-key markers, FindItemByProperty pagination advances past equal duplicates, and the closed ComboBox exposes ItemContainer; the sibling-popup focus exemption re-arms after the sibling closes; vertical Slider track dimensions survive runtime TrackHeight poses; TagBox commits multi-character compositions and UIA-set text with separators, and background-thread lots marshal to the UI thread; RichTextBox FindNext stays exact after formatting-only Run splits, a real alignment Click wins over a deferred UIA toggle, and large Document poses are prepared before display; DataHelper routing decodes escaped JSON keys (\u0066ormat can no longer smuggle a forged marker past the legacy guard); SecureString copies of the native read-only password are built in one pass. Every fix carries a discriminating filet in the harness or the console suite (313 tests). Triage of the 0f2d321 run (2026-12-06, 185 OK / 3 crashes / 2 freezes / 9 anomalies): the ComboBox closed-list detachment was withdrawn — the dedicated view now refreshes synchronously on source replacement (a silently mutated count left the generator on stale state; VAL-08 froze in the layout pump and opening threw), incremental changes while closed still defer to open with a live count, the filter re-applies on open only when text was posed while closed, and opening scroll is deferred to Loaded; RichTextBox FindNext pointer cache invalidated on nested formatting mutations (stale pointer after a Run split), the transient scrollbar restoration no longer traps itself on its own pose (consumer intervention detected by value-change, Background fallback), and plain-surface pastes exceeding the field capacity are refused whole instead of silently truncating; cross-thread public APIs (TagBox, DataHelper, RichTextBox edits, password Clear, ThemeManager, badge/neon/wheel helpers) now marshal synchronously to the UI thread instead of throwing VerifyAccess; ColorPicker/TimePicker popups hold SubTree capture with recapture (a lost PopupRoot capture no longer self-closes them, new HORM-19 filet); consumer-collection subscriptions moved to weak CollectionChangedEventManager listeners; VS Data traces cleaned (guarded selector withdrawn while a consumer ItemTemplate is present and re-posed when it leaves, TabControl selector only for generated containers, constant template sources, non-negative watermark padding — new VAL-62 trace filet, zero Error 5/25/26 and Warning 40 on covered paths); the harness now fails startup loudly (journal + visible summary + clean shutdown) instead of swallowing the first exception into an invisible process. General re-verification (2026-12-06, five family sweeps at Samuel's request): Fluent-theme template-swap triggers closed (Slider Horizontal, TabControl TabStripPlacement B/L/R — Aero2 never swapped them, Fluent did); item-peer property reads (GetItemStatus/IsRequiredForForm/IsPassword/IsContentElement/IsControlElement) no longer run a hostile Equals through the base wrapper; Segmented stale peer reports ElementNotAvailable on every read; ComboBox item materialization capped at 100 000 (an infinite enumerator no longer freezes the UI thread); size dependency properties capped at layout-safe bounds (100 000, fonts 1024, ScrollBarWidth 200) with missing coercions added family-wide, CornerRadius sanitized (NaN corners no longer reach clip geometry), plain-surface pastes over 10M chars refused whole, ColorPicker copy timer stopped on Unloaded; showcase completed to 613 cards (every public property demonstrated, false texts corrected). New filets SEC-38/SEC-39/VIE-17, console 313. Settled decisions (2026-12-06): 15 behavior contracts verified against the code and written in [Settled behavior contracts](#settled-behavior-contracts-2026-12-06) (NaN parity, DatePicker 10-event reentrancy bound, same-text Document `TextChanged`, ToggleSwitch/Segmented/ColorPicker UIA contracts, FilePicker UIA write, Expander `HeaderTemplate` family kept, Toast closed-Margin contract, RangeSlider thumbs, RadioButton indeterminate parity, paste text fallback, scrollbar `Auto` + transient, TagBox roving Tab); Markdown heading semantics and native DE/ES proofreading moved to the post-1.0.0 roadmap. PasteRefused (2026-12-06, Samuel's decision): the five paste-receiving controls raise a bubbling `PasteRefused` event when a paste/drop is refused whole by a ceiling — typed args (`PasteRefusedReason`, attempted size, capacity, drag-drop flag), exactly once per attempt, never for an accepted paste, a sanitized fallback or native `MaxLength` truncation (passwords truncate natively and raise nothing); SEC-25 filet extended (reason/size/count proofs, plain-field global refusal, truncation silence), MesFilms shows a toast on refusal.
- **v57** — The StressTest hardening: the stress project (91 scenarios + 113 console tests) proved what could freeze, crash or silently mislead in v56, and v57 fixes it. **Security**: `InputMask`/`CustomRegex` run with a 100 ms timeout and strict `\A…\z` anchoring (a trapped pattern marks the text invalid instead of freezing typing); Markdown links are allowlisted (`http`/`https`/`mailto` — relative links stay text, rechecked before opening); a malformed FilePicker `Filter` falls back instead of crashing the dialog. **Crashes & parsing**: invalid `DateFormat`/`Format` fall back instead of throwing at first display; `AutoCompleteBoxCustom` resolves dotted `DisplayMemberPath`s and survives throwing getters; `TimePickerCustom` rejects typed times outside [0, 24 h) at commit (`"14h30"` accepted, display normalized modulo 24 h, code-set values not coerced); `DatePickerCustom` commits typed dates at midnight; `NumericUpDownCustom` accepts thousands separators. **Wrong results**: ComboBox `SelectionChanged` fires on index changes (duplicates included); `SilentUpdate` disposed on another thread closes on its creating thread; `RangeSliderCustom` bounds non-finite bounds; `DataHelper` escapes names/values (`\\` `\;` `\=` `\n` `\r` `\t` `\s` `\uXXXX`, backward-compatible reads, value spaces preserved); Slider snapping is NaN-safe; Pagination no longer overflows; password strength counts Unicode letters (emoji = 1 character); the word counter treats U+00A0/U+202F as separators; the Markdown scanner is linear; the spell checker follows a set `UiLanguage` outside the 4 embedded languages; re-setting identical `Text` keeps the Undo history. **Decisions settled**: `DisplayDate` and `Document` bind TwoWay by default; `ProgressBarCustom`/`CircularProgressBarCustom` `Value` is coerced (NaN → `Minimum`); `ToastCustom.Show` stacks per corner (8 px gap); Segmented default 0 + startup `SelectionChanged` kept; ComboBox clears out-of-list where Segmented clamps (each keeps its WPF precedent); `Theme.Clone()` keeps the `Name`; `ColorConfirmed` stays unsuppressed by `SilentUpdate` (a gesture). **New**: `RichTextBoxCustom.MarkdownBlockEditingEnabled` (default `True` — `False` keeps the preview read-only while source mode stays editable) and `ColorPickerCustom.UiLanguage` (FR/EN/DE/ES embedded, unknown → English). Showcase: 555 examples + 39 code blocks, 42 pages, 744 properties, 43 events, 1162 language keys. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v56** — The MesFilms frictions, fixed: the external test project (v55) proved what hurt when using the library alone, without showcase glue code, and v56 corrects it. **Coherent TwoWay-by-default bindings** — `NumericUpDownCustom.Value`, `DatePickerCustom.SelectedDate`, `ComboBoxCustom.SelectedItem`, `RichTextBoxCustom.Text`, both passwords' `Password`, `PasswordRevealCustom.IsPasswordRevealed`, `ToastCustom.IsOpen` and `ProgressBarCustom.Value` now bind two-way without `Mode=TwoWay` (before, the binding silently stayed OneWay). **ComboBox selection completed**: `SelectedIndex` / `SelectedValue` / `SelectedValuePath` with one central synchronization (pending requests at load, strict `Equals`, index over the full list during filtering). **DatePicker**: `DisplayDate` follows `SelectedDate`. **Silent loading**: `SilentUpdate.Begin()` sets values without the dependency-property echo events (gesture events and WPF-inherited events are honestly not suppressed); the RichTextBox is its first consumer, `DataHelper.DataChanged` respects it too. **Gesture-finished events**: `DragCompleted` on both sliders, `ColorPickerCustom.ColorConfirmed` (Escape now cancels and restores the opening color), `DropDownOpened`/`Closed` on `ColorPickerCustom` and `TimePickerCustom`, `TagBoxCustom.TagsChanged` (covers `Tags.Clear()`). **Missing pieces**: `ProgressBarCustom.IsIndeterminate`, `SegmentedItem` as a `DependencyObject` (translatable `Text`/`Image`) with `SelectedIndex` defaulting to 0, `FilePickerCustom.UiLanguage` + localized defaults (getters read `null` when unset) and `FilePicked`'s `e.FilePath`, `ToastCustom.Type` + `ToastCustom.Show`, `ListBoxCustom.ItemBadgeTextPath`, `ButtonCustom.IsSelected` chips, `ColorPickerCustom.AllowEmpty`/`IsEmpty`, `ExpanderCustom` header hover + keyboard focus, `Theme.Clone()` / `ThemeManager.CloneTheme`. **Behavior changes to validate**: `SegmentedControlCustom.SelectedIndex` default 0, `RichTextBoxCustom.TextChanged` raised on external `Text` sets, `ToastCustom` default look (dark `Info`), ColorPicker Escape restores the opening color, `FilePickerCustom` getters `null` when unset. Showcase: 550 examples + 39 code blocks, 42 pages, 742 properties, 43 events, 1142 language keys. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v55** — `LanguageManager` moves into the showcase: the FR/EN switch is an application feature, not a control feature, so the language registry (in the library since v52 by a placement misunderstanding) now lives in the showcase project, and the library is back to 35 files. `RichTextBoxCustom` — the one control with its own texts — now localizes itself: new `UiLanguage` property (`""` = the inherited `Language`), toolbar tooltips, status-bar counts and spell checker in French, English, German and Spanish with the texts embedded in the control; any other language falls back to English for the texts (the spell checker keeps the inherited `Language` as-is). The showcase's language switch now also sets the window `Language`, so the field follows the switch with no extra code — and in your own project, `Language="fr-FR"` on your window is all it takes. Showcase: 527 examples + 39 code blocks, 42 pages, 725 properties, 35 events, 1080 language keys. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v54** — The rest of the v52 test report + Samuel's 2026-12-01 requests: **17 new events** on 10 controls (`NumericUpDownCustom.ValueChanged`, `ComboBoxCustom.SelectionChanged` + `DropDownOpened`/`Closed`, `DatePickerCustom.SelectedDateChanged` + `DisplayDateChanged` + `CalendarOpened`/`Closed`, `ExpanderCustom.Expanded`/`Collapsed`, `PasswordChanged` on both password fields, `PasswordRevealCustom.IsPasswordRevealedChanged`, `ValueChanged` on both progress bars, `FilePickerCustom.SelectedFilePathChanged`, `ToastCustom.Opened`) — the showcase's `Surveiller*` workarounds are gone, it now uses the real events; **library-only audit**: bounded values are coerced the RangeBase way everywhere (a TwoWay binding survives clamping, internal gestures write back to the source, negatives stay possible when `Minimum` allows them, no more showcase validation inside the library); **Markdown preview is editable per block** (click a rendered block = edit its Markdown source in place, Esc cancels, Ctrl+Enter confirms); the whole **RichTextBox page now translates** FR/EN (25 descriptions were hard-coded English); remaining v53 fixes — loading time (V15: 15 pages initialize on first visit, code blocks fill per page, `ApplyLanguage`/`ApplyTheme` skip useless rewrites), `RatingCustom` neon effect per icon (RA8.1) + `AllowHalfStars` renamed `AllowHalfIcons`, the squashed Neon-page button (`ButtonCustom` now has `MinHeight` 32 and a working `Padding` 12,4,12,4), `RadioButtonCustom` dark text (theme/ancestor foreground fallback, same as `CheckBoxCustom`), `RangeSliderCustom.SmallChange`/`LargeChange` (RangeBase names and defaults); `loupe-noir.png` replaced by a real PNG (the repo file was a renamed WebP); the showcase sidebar groups are now collapsible `ExpanderCustom` sections (expanded by default; search unfolds the matching groups); test template updated (RA11.7/RA17.10) + new rules 17.11/17.12 verified. Showcase: 526 examples + 39 code blocks, 42 pages, 724 properties, 35 events, 1106 language keys. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v53** — Fixes from Samuel's v52 test report (721 OK, 18 Problems, 36 actionable lines): crashes fixed — `RichTextBoxCustom` Clear Formatting + mouse wheel (the crash was in the showcase's wheel handler: a `FlowDocument` is not a `Visual`), generator validation (no more crash on invalid values); properties fixed / added / removed — `DividerCustom`: `TextPadding` + the 6 `Badge*` removed, `LinePattern` added (custom dash pattern as text); `RatingCustom`: `StarSize` / `StarSpacing` / `StarShape` renamed `IconSize` / `IconSpacing` / `IconShape`, Flame redrawn with a hole; new: `TextBoxCustom.ErrorBorderThickness`, `ToggleSwitchCustom.InvertOnOff`, `RangeSliderCustom.ShowValuesLabel`, `RadioButtonCustom.HoverBackground`, `RichTextBoxCustom.ShowStatusBar` (true by default, Word-style counts bar) + `ToolbarDropDownBackground` / `Foreground` / `BorderBrush`, the 12 shared scrollbar properties (`ScrollBar*`, incl. `ScrollBarTrackCornerRadius` + `ScrollBarArrow*`) on `ComboBoxCustom`, `ListBoxCustom`, `AutoCompleteBoxCustom`, `ScrollViewerCustom`, `SearchBoxCustom` and `TagBoxCustom`, `TimePickerCustom` hover properties + `ClockButtonHoverBackground` / `ButtonCornerRadius`, `ColorPickerCustom` dropdown + preset swatch properties, `ToastCustom.Host`; visuals — dark-theme text (`CheckBoxCustom`, progress percentages), `NumericUpDown` drawn symbols, uniform `SearchBox` / `TextBox` sizes, single-background `TabControl`, `TagBox` input lowered, `AutoCompleteBox` widths, Neon page ring, sidebar scrollbar; generator — validation everywhere, responsive color pickers, CornerRadius (single / per-corner), Copy button, visible labeled witness; Themes page rebuilt + greener Green theme + 4th theme Sunset (custom-theme playground); shared-property example cards removed from the control pages (link cards kept); toolbox icons removed at Samuel's request (`.bmp` files, `[ToolboxBitmap]` attributes, `EmbeddedResource` in the `.csproj`); test template updated (RA11.7 / RA17.10). Not fixed: loading time (V15 — investigated, no sure cause found) and the `RatingCustom` RA8.1 letter (to be decided by Samuel); `AllowHalfStars` keeps its name (to be decided by Samuel). Showcase: 524 examples + 39 code blocks, 42 pages (2 new shared pages: Hover, Scrollbar). **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v52** — French / English switch in the showcase (v50 had replaced French with English; v52 brings both back, switchable at will, English by default): `LanguageManager` (string-table registry, `ApplyLanguage`, `Get`, `Format`, `LanguageChanged` event), `LanguageStrings` (dictionaries generated from a bilingual table of 1113 keys), XAML texts as `{DynamicResource}`, C# texts via `Get`/`Format`, navigation / themes / segments rebuilt in the current language, `languageCombo` in the sidebar; fix: `RichTextBoxCustom` was missing from `_navControles` since v51 (the sidebar didn't show it). Showcase: 641 examples + 39 code blocks, 40 pages. Labels v46 and older removed (RA2.2.2.1). **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (toggle FR→EN→FR, navigation, search, generator, themes).
- **v51** — New control: `RichTextBoxCustom` (Word-style field: formatting toolbar with code-drawn icons, one shared setting for all buttons, responsive hamburger menu, Markdown reading like Obsidian, search with `FindNext()` / `FindPrevious()`, zoom 0.5–3.0, word / character count, `Text` + `Document`, `IsReadOnly`, spell check, `ShowToolbar`; + its 16x16 toolbox icon). Showcase: 641 examples + 39 code blocks, 40 pages. Labels v45 and older removed (RA2.2.2.1). **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (toolbar, formatting buttons, hamburger on a narrow field, Markdown preview, color popups).
- **v50** — English version: the whole showcase goes English (UI text, code samples, README); page names renamed (Home, Neon, Rounded corners, Border, Themes, Data, Generator), themes renamed (Light, Dark, Green); data attribute keys and values, city names and handler names stay in French; search index fixed (Badge no longer suggested on TabControl / ScrollViewer). Showcase: 612 examples + 38 code blocks, 39 pages. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (renamed navigation + English UI + Toast / Card / FilePicker demos).
- **v49** — Navigation + visual redesign: sidebar in 4 sections (Controls, Systems, Shared properties, Generator) with a highlighted Home button, search filtering each section (empty sections hide), full app theme via ThemeManager (the Vitrine* resources are removed), Light/Dark/Green theme picker in the sidebar, Home split into 4 groups with titles. Example cards unchanged. Showcase: 612 examples + 38 code blocks, 39 pages. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v48** — Generator page (mega-custom): pick a control, adjust all its properties (its own and those inherited from WPF) with our own controls (ToggleSwitch, NumericUpDown, ColorPicker, ComboBox, TextBox, DatePicker, TimePicker), get the generated XAML and C# — only what changed from the base control; control search + property filter; lists (ItemsSource) and images not generated (add by hand). Showcase: 612 examples + 38 code blocks, 39 pages. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v47** — Shared properties + enriched Data: “Shared properties” card on the 30 control pages (links to the shared pages); 5 new shared pages — Neon (27 controls), Rounded corners (28), Badge (28), Border (all + FocusedBorderBrush on 12 fields), Watermark (10 fields) — each with search, full-custom mode (our own controls) and copyable generated XAML; Data page: +10 utility cards (required fields, priorities, group, filter, id, favorites, DataChanged, toolbox, GetAllData, FindByDataName); Theme: no per-control link card (it's a system, not a property). Showcase: 607 examples + 37 code blocks, 38 pages. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v46** — The 3 approved ideas + CustomRegex, theme and data: PasswordReveal `MinimumStrength` + `IsStrongEnough`; `CustomRegex` + `IsValid` + validator (`IsRegexValid` + `RegexError`) on the 2 passwords; ColorPicker: “Copy the Hex” button; RangeSlider: `ValueTooltipCombined` (single “20 – 80” bubble); new theme system (`Theme` + `ThemeManager`, Light/Dark built-in, `ApplyTheme`, `ThemeChanged`); new data-attributes system (`DataHelper`, `FindByData`, `DataChanged`); Showcase: 550 examples + 32 code blocks, 33 pages (Themes + Data). **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v45** — Fixes requested by Samuel: RangeSlider `ValueTooltip` (value bubble on each thumb); ScrollViewer: horizontal example with no vertical bar; TagBox: text zone lowered by 2 px + centered; ColorPicker: sharp preview square and swatches, PresetColors code visible in the card; TabControl: content area linked to the tabs (square corners on the tab side); Showcase: the 12 open-dropdown examples closed by default + “Open” button to open on demand; PasswordReveal: strength by real regexes (Strong = 12+ characters AND 4 types), `Strength` readable even if the bar is hidden, new “Validate the strength” card. Showcase: 541 examples + 30 code blocks. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v44** — Fixes requested by Samuel after his visual test: RangeSlider rendering fixed (direct defaults + simple Bindings, the MultiBinding fallback produced nothing); Badge: `BadgeBorderBrush` + `BadgeBorderThickness` (28 controls), Badge removed from TabControl and ScrollViewer, Badge next to the text (CheckBox / ToggleSwitch / RadioButton), Rating Badge moved 4 px away, Card Badge independent pill; TagBox: empty text zone centered in Y; DividerCustom: `TextLineGap` (empty gap between the text and the line); Showcase: clear theme-switch text in dark, distinct nav scrollbar track, nav lines spaced from the scrollbar, CheckBox / RadioButton / ToggleSwitch text clear in dark (inherited Foreground), horizontal scroll example redone. Showcase: 539 examples + 30 code blocks. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v43** — `[ToolboxBitmap]` attribute added on the 30 controls: it points explicitly to the embedded icon (`CustomObjectWPF.Model.<Nom>.bmp`) so Visual Studio shows it in the toolbox (the resource-name convention alone wasn't enough — the icons didn't appear despite Clean + Rebuild + Reset + VS restart). Showcase: 538 examples + 30 code blocks. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (the toolbox icons).
- **v42** — The 30 icons move to a separate folder (`CustomObjectWPF/Icons/`, instead of `Model/`); the `.csproj` embeds `Icons\*.bmp` with a `LogicalName` keeping the resource name Visual Studio expects (`CustomObjectWPF.Model.<Nom>.bmp`) so the icons appear in the toolbox. Icons redone, smoother (256x256 drawing + LANCZOS downscale to 16x16). Showcase: 538 examples + 30 code blocks. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (the toolbox icons).
- **v41** — Icons redone: smoother and more detailed (anti-aliasing — 64x64 drawing then LANCZOS downscale to 16x16, smooth edges like WPF's base icons; `PaginationCustom` and `DividerCustom` redrawn). The v40 icons were too pixelated. Showcase: 538 examples + 30 code blocks. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (the toolbox icons).
- **v40** — 16x16 icons for the toolbox: one icon per control (30 `.bmp` files, clean geometric shapes drawn in code, transparent background, embedded in the DLL as `EmbeddedResource` — Visual Studio convention `CustomObjectWPF.Model.<Nom>.bmp`). Showcase: 538 examples + 30 code blocks; 1 “(new in v34)” label removed (RA2.2.2.1: at v40, v34 and below). **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (the toolbox icons).
- **v39** — The library becomes a reusable WPF class library project (`CustomObjectWPF.csproj`, `net10.0-windows` + `UseWPF`): the 32 files (30 controls + `Common.cs` + `Version.cs`) move from `CustomObject/Model/` to `CustomObjectWPF/Model/` (same `CustomObjectWPF.Model` namespace, no code change); `Class1.cs` (empty template) removed; the showcase references the library by `ProjectReference`; the `xmlns` becomes `clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF`; logs move to `CustomObjectWPF/Updates Logs/` (`Log-v39.txt` = detailed RA17.6 log). Showcase: 538 examples + 30 code blocks; 6 “(new in v33)” labels removed (RA2.2.2.1: at v39, v33 and below). **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v38** — Removals: `ProgressBarCustom.IsIndeterminate` + `IndeterminateBlockWidth` (the animated block — only `CircularProgressBarCustom.IsIndeterminate`'s spinning arc stays, gif mode), `BadgeCustom` + `EmptyStateCustom` (the badge becomes a property everywhere, the empty state has no dedicated control anymore). Badge as a property on all 30 controls: `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` (null text = no badge, `""` = 12 px dot, `TopRight` position, red `#FFE53935` background, white text, 10 px overflow, 2 px white border). Code zones redone: simple XAML without comments + C# (how to interact with the control). New properties: `SearchBoxCustom` + `AutoCompleteBoxCustom` (`DropdownBackground` / `DropdownBorderBrush` / `DropdownBorderThickness` / `DropdownCornerRadius`, `SuggestionHoverBackground` / `SuggestionHoverForeground`), `TimePickerCustom` (`PopupForeground`, `MillisecondStep` = 100 — `TimeFormat` now drives the Popup: seconds and milliseconds when the format holds them), `ToastCustom` (`ProgressTrackBrush`, `ProgressBarCornerRadius` = 2), `SegmentedControlCustom` (`ImageSize` = 20, `ImageSpacing` = 8, `SegmentedItem` `{ Text, Image }`), `PaginationCustom` (`PageButtonWidth` / `PageButtonHeight` = 32, `PageButtonBackground` / `PageButtonForeground` / `PageButtonBorderBrush`), `DividerCustom` (`TextSpacing`, `TextCornerRadius` = 0, `TextBackground`, `TextPadding`); `TagBoxCustom`: default `TagCornerRadius` 6 (instead of 1000). Fixes: wheel on `ListBoxCustom` / `ComboBoxCustom`, bottom corners of the `ComboBoxCustom` inner rectangle, `TagBoxCustom` (corners, couldn't type when empty, watermark centered in Y), `ToastCustom` (Neon on inner layer — the text no longer blurs —, X shifted on hover, jerky + customizable progress bar), `RangeSliderCustom` reworked (thumbs and range show). Showcase: theme by `ToggleSwitchCustom` in the sidebar (instead of the big button) + theme-following scrollbars. Showcase: 538 examples + 30 code blocks; 80 “(new in v38)” labels; v32 labels removed (RA2.2.2.1: at v38, v32 and below). **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v37** — 11 new controls: `TimePickerCustom` (time field, `SelectedTime` TwoWay, `TimeFormat` = `"HH:mm"`, `MinuteStep`, Popup picker with arrows, `ClockIconColor`, `PopupBackground`, `TimeChanged` event), `TagBoxCustom` (tag field, chips with X, `Tags`, `TagBackground` / `TagForeground`, `AllowDuplicates`, `MaxTags`, `TagAdded` / `TagRemoved` events), `ToastCustom` (title + text, `IsOpen`, `Duration` in seconds — 0 = stays until the X —, `ShowProgressBar`, bottom-left `Position` by default, `ShowCloseButton`, `Click` / `Closed` events), `AutoCompleteBoxCustom` (suggestions while typing, `ItemsSource`, `DisplayMemberPath`, `FilterMode`, `MaxSuggestions`, `SuggestionSelected` event) + autocomplete in `SearchBoxCustom` (same properties + `SuggestionChosen` event, which doesn't start `Search` on its own), `SegmentedControlCustom` (stuck buttons, one active, `SelectedItem` / `SelectedIndex`, `SelectionChanged`), `BadgeCustom` (badge on an element: number, dot, label), `ScrollViewerCustom` (fully customizable scrollbar: thumb, track, hover, press, width, corners, opacity, arrows) + the same 8 scrollbar properties on `ListBoxCustom` and `ComboBoxCustom`, `RangeSliderCustom` (two-thumb slider, min/max range, `LowerValue` / `UpperValue`, `LowerValueChanged` / `UpperValueChanged` events), `PaginationCustom` (numbers + Previous / Next, `MaxVisiblePages` with “ … ”, `PageChanged` event), `EmptyStateCustom` (empty state: `IconKind` + `Icon`, `Title` / `Description`, `ButtonContent`, `ButtonClicked` event), `DividerCustom` (styled divider, `LineStyle` Solid / Dashed / Dotted, `Text` in the middle); `TextBoxCustom`: `InputMask` (regex) + visual validation (`IsValid` / `ErrorMessage`, red border + message under the field); showcase: dark / light theme switch (button in the sidebar) + advanced navigation search (controls + properties, with autocomplete). Showcase: 495 examples + 32 code blocks (183 new cards + 11 blocks); 2 expired labels removed (RA2.2.2.1: at v37, v31 and below). **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do.
- **v36** — `SliderCustom`: the `ValueTooltip` bubble is centered above the thumb (the ball), no longer above the mouse — when you grab the thumb by the edge, the mouse is offset from the center, and the bubble looked crooked (Samuel's request, “latest fix so far”). Showcase: 312 examples + 21 code blocks (no new card). **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (bubble above the thumb, FilePicker button alone with its rounded corners, ColorPicker Popup, FilePicker dialog, indeterminate animation).
- **v35** — SPLITTING the library into one file per control (23 files: one per control + `Common.cs` (shared helpers and converters) + `Version.cs` (VERSION + history, one place); same `CustomObjectWPF.Model` namespace, same API — no change for code using the controls; the SDK-style `.csproj` picks up all `.cs` files in the folder automatically, so you just delete the old `CustomObjectWPF.cs` and put the 23 files instead). `FilePickerCustom`: in button-alone mode (`ShowTextBox` = false), the button takes the control's FULL `CornerRadius` (before, right corners only, it looked square); applied at the button's `Loaded` (its template applies after the control's). Showcase: 312 examples + 21 code blocks (no new card). **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (FilePicker button alone with its rounded corners, ColorPicker Popup, FilePicker dialog, indeterminate animation).
- **v34** — Fixes from Samuel's 2nd visual test: `SliderCustom`: the `ValueTooltip` bubble now follows the mouse (screen-coordinate placement, repositioned on each move — `PlacementTarget` didn't follow); `CircularProgressBarCustom.IsIndeterminate` redone like `ButtonCustom.IsLoading` (direct `BeginAnimation`, no more non-spinning `Storyboard`); `RatingCustom.StarShape` gains `Chili` (chili), `Flame` (flame), `Lightning` (lightning); `FilePickerCustom.ShowTextBox` = false = really just the button (field frame hidden, margin 0). Showcase: 1 expired label removed (RA2.2.2.1: at v34, v28 and below), 1 new card (the 3 new shapes). Showcase: 312 examples + 21 code blocks. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (Slider bubble, circular spinner, new shapes, FilePicker button alone, ColorPicker Popup, FilePicker dialog, indeterminate animation).
- **v33** — Fixes from Samuel's visual test: `SearchBoxCustom`: the X appears when you type (visibility handled in code, not just by trigger); `RatingCustom`: `BorderBrush` = each icon's outline (+ `BorderThickness` = thickness) and `StarShape` (`Star` / `Heart` / `Circle` / `Diamond`); `CircularProgressBarCustom.IsIndeterminate` (animated spinning arc, no %); `SliderCustom.ValueTooltipFormat` by default `"0.##"` (2 decimals max, no more mega-float); `FilePickerCustom`: `DefaultExt` + `AddExtension` (pick the extension in Save) and `ShowTextBox` (button alone). Showcase: sidebar in Grid (the list finally scrolls), wider search, 43 expired labels removed (RA2.2.2.1), generic example paths (`C:\Users\Public\Documents`). Showcase: 311 examples + 21 code blocks. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (ColorPicker Popup, FilePicker dialog, Slider bubble, indeterminate animation, circular spinner).
- **v32** — 4 new controls: `RatingCustom` (star rating: `Value` TwoWay, `Maximum` = 5, `AllowHalfStars`, `IsReadOnly`, `StarSize` / `StarSpacing`, `FilledBrush` / `EmptyBrush` / `HoverBrush`, `ValueChanged` event, arrow / Home / End keyboard); `CircularProgressBarCustom` (ring: `Value` / `Minimum` / `Maximum`, `RingThickness` = 8, `StartAngle` = -90, `ShowPercentage` true by default, `PercentageForeground`); `FilePickerCustom` (file pick: `SelectedFilePath` TwoWay, `Filter`, `Mode` Open/Save, `ButtonContent`, `FilePicked` event); `ColorPickerCustom` (color picker: `SelectedColor` TwoWay, `PresetColors`, `IsDropDownOpen`, Hex field, `ColorChanged` event). `ProgressBarCustom.IsIndeterminate` (animated block + `IndeterminateBlockWidth` = 0.4); `SliderCustom.ValueTooltip` (bubble during drag + `ValueTooltipFormat` / `Background` / `Foreground`). `NeonRadius` harmonized to 20 everywhere (RA5.8.1: the 5 recent controls were at 12). Showcase: 305 examples + 21 code blocks. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test is still to do (ColorPicker Popup, FilePicker dialog, Slider bubble, indeterminate animation).
- **v31** — Code review + missing examples. `TabControlCustom`: `TabSpacing` now follows the bar direction (`TabSpacingMarginConverter`: left / right in `Top` / `Bottom`, top / bottom in `Left` / `Right` — before, in `Left` / `Right`, no gap between stacked tabs and a `TabSpacing / 2` void on the content side); bottom-left / bottom-right corners swapped fixed in `Bottom` position. `DatePickerCustom`: an empty field **clears** the date (`SelectedDate = null`, before the old date always came back) and the field is reformatted after a valid input. `NumericUpDownCustom`: the text “NaN” is no longer accepted. Showcase: 41 new example cards (246 total, one per property — `TabPosition = Right`, tab colors, `ComboBoxCustom` selection colors, `NeonColor` / `NeonRadius` everywhere, etc.) and completed “Code to copy-paste” blocks. **Compiled, 0 errors** (verified here, .NET 10 SDK); the Windows visual test of the tabs (especially `Left` / `Right`) is still to do.

The project version lives in `Version.cs` (`LibraryVersion.Version`, one place only): **0.1.60** since 2026-12-12 (formerly the v61 counter) — **each update increments the last number** (0.1.61, 0.1.62…). Push numbering continues separately, unchanged.

---

## Stack and prerequisites

- C# / WPF (.NET 10, Windows) — every version is compiled without errors and covered by automated tests (a console suite for the extractable logic + the StressTest harness scenarios) before delivery.
- Coded in dialogue with an AI (vibe coding), reviewed and compile-tested at each step. The visual rendering and the full harness run are tested on Windows by Samuel — that run is the final proof for anything visual.
- No external dependencies, no NuGet package.
 

Correctifs du journal round 4 (2026-12-04) : cause racine UIA-08 trouvée (le peer RichTextBox de base n'implémente pas ITextProvider — GetPattern rend le TextAdaptor ; le cast direct rendait toujours null), peer Segmented gardé contre les items hostiles (TPL-05), peer Toast ajouté (couverture UIA 31/31), spinner IsLoading du Button arrêté au déchargement, sources TwoWay réécrites à la valeur coercée même sans changement effectif (NumericUpDown, RangeSlider, Rating, Pagination, TimePicker — Slider garde la parité RangeBase), cache texte RichTextBox (splice incrémental vérifié), piste verticale Slider/RangeSlider en AncestorType, focus AutoComplete/SearchBox restauré à la fermeture de popup, édition de bloc confirmée seulement sur focus vers un élément réel, journal écran du harnais mitigé (rafraîchissement borné + liste virtualisée) — la hausse des Lent du round 4 était ce journal (×1,36 en fin de run), pas la librairie. Scénarios : 230 (VAL-44, VIE-13 nouveaux).

Audit profond du 2026-12-05 (relecture complète des chaînes d'appels de chaque crash/gel/anomalie) : motifs UIA Value/ExpandCollapse/Text désormais exposés par GetPattern sur 10 peers (invisibles aux vrais clients avant), adaptateur texte RichTextBox recréé au remplacement du Document, famille « peer qui lève sur objet hostile » fermée (peers hérités et peers d'items inclus), SelectedForeground du Button enfin appliqué, ToggleSwitch transmet ContentTemplate/StringFormat, garde d'établissement d'édition de bloc (le voleur de focus de session était la réévaluation de focus WPF pendant les re-layouts du journal écran), focus orphelin restauré après fermeture des popups ColorPicker/TimePicker/recherche/hamburger.
