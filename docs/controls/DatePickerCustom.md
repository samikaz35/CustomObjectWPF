**[Français](../fr/controls/DatePickerCustom.md)** · English

# DatePickerCustom

A date field: type the date on the keyboard, or click the calendar icon to pick in the calendar (a real WPF `Calendar`). The typed date is validated when you leave the field or on Enter (`DateFormat` format, otherwise free date); an invalid date restores the already selected date (not today's), and an **empty field clears the date** (`SelectedDate` becomes `null`).

**Background with an image**: no property needed — the inherited `Background` accepts an `ImageBrush`. The image is clipped to the field's rounded corners:

```xml
<DatePickerCustom>
    <DatePickerCustom.Background>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </DatePickerCustom.Background>
</DatePickerCustom>
```

**Calendar background with an image**: same thing, but on `CalendarBackground` (it's the background of the Popup that opens, not the field):

```xml
<DatePickerCustom>
    <DatePickerCustom.CalendarBackground>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </DatePickerCustom.CalendarBackground>
</DatePickerCustom>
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
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<DatePickerCustom SelectedDate="2026-12-25" DateFormat="dd/MM/yyyy" Watermark="Choose a date..." />
```

---

[CircularProgressBarCustom](CircularProgressBarCustom.md) · [All controls](README.md) · [TabControlCustom](TabControlCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
