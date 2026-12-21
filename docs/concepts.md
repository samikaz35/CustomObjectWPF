**[Français](fr/concepts.md)** · English

# Core concepts

Shared behavior used across controls: badges, watermarks, binding defaults, silent loading, and data attributes.

## One file per control, standalone

The library is a WPF class library project (`CustomObjectWPF.csproj`, since v39), split into one file per control (`CustomObjectWPF/Model/` folder, since v35): one file per control + `Common.cs` (shared helpers and converters) + `Version.cs` (VERSION + history). The icons (open/closed eye, magnifier, X) are embedded as base64 in the files: if you reference the project in another project, the icons follow, nothing is missing. (The 16x16 toolbox icons, in `CustomObjectWPF/Icons/` since v42, were removed in v53 at the author's request: the toolbox shows the default icons.)

To put **your own images** instead of the built-in icons, there's one property per icon (`RevealImage`, `HideImage`, `SearchIcon`, `ClearIcon`, `Icon`). In XAML:

```xml
<SearchBoxCustom SearchIcon="Images/loupe.png" />
```

The PNG must be in your project with **Build Action = Resource**, otherwise the app crashes at startup (the image can't be found).

## The Neon

28 of the 31 controls have the same 3 properties (exceptions: `DividerCustom`, `ListBoxCustom`, `ScrollViewerCustom`):

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Neon` | `bool` | `False` | Turns the glow on around the control. |
| `NeonRadius` | `double` | `20` | The glow size (the bigger, the more it spreads). |
| `NeonColor` | `Color` | `Cyan` or `#FF00D1FF` (per control, see its page) | The glow color. |

```xml
<ButtonCustom Content="Validate" Neon="True" NeonColor="Magenta" NeonRadius="30" />
```

The glow is painted on a layer **behind** the text: the text stays crisp (an effect on the whole control would kill the text smoothing).

## The Badge

28 controls have the same 4 properties: a small badge overlaid on a control corner — a number on a button (3 unread notifications), a green dot on an avatar (online), a “New” label on a card. The badge is centered on the chosen corner: it sticks out by 10 px (half a standard badge about 20 px high). It doesn't catch clicks: a click on its corner clicks the element below.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `BadgeText` | `string` | `null` (no badge) | The badge text (“3”, “99+”, “New”). `null` = no badge at all. Empty (`""`) = a simple dot, a 12 x 12 px circle with no text. |
| `BadgePosition` | `BadgePosition` | `TopRight` | The corner: `TopRight` (default), `TopLeft`, `BottomRight` (the “inline” dot of an avatar), `BottomLeft`. |
| `BadgeBackground` | `Brush` | `null` (= bright red `#FFE53935`) | The badge background. Deliberately non-neutral (exception to RA5.1): it's the expected badge look, readable on light and dark backgrounds. |
| `BadgeForeground` | `Brush` | `null` (= white) | The badge text color. |
| `BadgeBorderBrush` | `Brush` | `null` (= white) | The badge border color. |
| `BadgeBorderThickness` | `Thickness` | `2` | The badge border thickness. |

```xml
<ButtonCustom Content="Messages" BadgeText="3" Width="140" Height="42" />
<CardCustom Title="New product" BadgeText="New" BadgeBackground="#FF42A227" Width="220" />
```

The badge has pill corners (`CornerRadius` 1000), a Padding of 6,2 in text mode, 11 px bold text, and a 2 px white border (to detach it from a red background or a photo) — these values are fixed, there's no property to change them. In text mode, the badge is at least 20 x 20 px; in dot mode, 12 x 12 px, with no Padding or text. Like the Neon, the rendering is factored into `BadgeHelper` (`Common.cs`): the same badge everywhere, on all 28 controls.

## The Watermark (help text)

12 controls have a Watermark (`TextBoxCustom`, `ComboBoxCustom`, `PasswordBoxCustom`, `PasswordRevealCustom`, `SearchBoxCustom`, `DatePickerCustom`, `FilePickerCustom`, `TimePickerCustom`, `TagBoxCustom`, `AutoCompleteBoxCustom`, `ColorPickerCustom` — the hex field's `HexWatermark` — and `RichTextBoxCustom`): a help text shown when the field is empty, disappearing as soon as you type, and coming back if the field becomes empty again.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Watermark` | `string` | `""` (empty = no help) | The help text. For search, the default is `"Rechercher..."`. |
| `WatermarkColor` | `Brush` | Gray `#FF808080` | The help text color. |

Two fixed rules (no property to change them):

- The Watermark is **always a bit transparent (0.6)**, like a real placeholder. The color is chosen with `WatermarkColor`, the transparency is fixed.
- Its size **= the field's font size** (`FontSize`). No separate size property.
- It is **aligned with the caret**: the help text starts exactly where the caret blinks (shifted one Padding to the right, because the field shifts its text internally).

```xml
<TextBoxCustom Watermark="E.g.: jean@email.com" WatermarkColor="DarkBlue" />
```

## Neutral defaults (white theme)

The library assumes everything is on a **white theme, with WPF's default colors**. The defaults are chosen to be readable on a white background:

- **White background + black text by default on the first 12 controls** (button, checkbox, switch, card, slider, list, fields, search, number, dropdown). No control inherits a light color unreadable on a white background.
- **Black** text by default on fields (white background), gray border `#FFABADB3`, base size 200 × 32.
- The Watermark is gray, the cards' title is black.
- The selection in lists is **cyan + black text** (readable), never the system's light blue on a white background.
- The ComboBox dropdown **follows the field when scrolling** (a Popup doesn't do that on its own: the library repositions it).
- The hover veils of the small buttons (eye, X, +/−, ComboBox field) are **gray**, not white: on a white field, a white veil was invisible.

And most default values **block nothing**: they're set without creating a local value, so a `Style`, a `Trigger` or a XAML value takes over, as usual. **Exception: the black text (`Foreground`)** of text controls is set as a local value (otherwise it would inherit the window's light color): to change it, write `Foreground="..."` directly on the control — a `Style` `Setter` doesn't replace it.

## Properties bound TwoWay by default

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

- `DatePickerCustom.DisplayDate` joined the table in v57: it binds TwoWay by default (the native WPF precedent), and it still **follows** `SelectedDate` (see [DatePickerCustom](controls/DatePickerCustom.md)), so the calendar opens on the chosen month without a second binding. `RichTextBoxCustom.Document` joined in v57 too; `SearchText` stays OneWay (transient UI state, not data).
- Bounded values are **coerced** the RangeBase way: the *effective* value is clamped/rounded, and a TwoWay source receives the effective (displayed) value — never a raw out-of-range one, and the binding is never destroyed by clamping. `RatingCustom` is the visible case: with `AllowHalfIcons="False"`, binding `Value` to 4.5 shows 5 stars and your source is updated to 5. Since v57 this includes `ProgressBarCustom.Value` and `CircularProgressBarCustom.Value` (NaN coerces to `Minimum`).

```xml
<!-- No Mode needed: the source receives every change. -->
<NumericUpDownCustom Value="{Binding Quantity}" Minimum="0" Maximum="99" />
<ComboBoxCustom ItemsSource="{Binding Genres}" SelectedValuePath="Id"
                       SelectedValue="{Binding GenreId}" />
```

## Silent loading (SilentUpdate)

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
// XAML: <ToggleSwitchCustom Checked="OptActif_Checked" /> placed
// BEFORE the TextBlock it touches in the XAML file.
private void OptActif_Checked(object sender, RoutedEventArgs e)
{
    // During InitializeComponent, txtResultat is still null:
    // the handler already fires. Guard, then act.
    if (txtResultat == null) return;
    txtResultat.Text = "On";
}
```

## Data attributes (DataHelper)

`DataHelper` (since v46) sticks HTML-style `name=value` pairs on **any** `DependencyObject` — the library's controls, but also plain WPF `Button`/`TextBox` — through the attached property `DataHelper.Data`. Names are case-insensitive, values are not; a token without `=` becomes a key with an empty value.

```xml
<ButtonCustom DataHelper.Data="groupe=menu;priorite=1" />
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

---

[← Documentation index](README.md) · [Project README](../README.md)
