**[Français](../fr/controls/TimePickerCustom.md)** · English

# TimePickerCustom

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
<TimePickerCustom>
    <TimePickerCustom.Background>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </TimePickerCustom.Background>
</TimePickerCustom>
```

**Picker background with an image**: same thing, but on `PopupBackground` (it's the
background of the Popup that opens, not the field):

```xml
<TimePickerCustom>
    <TimePickerCustom.PopupBackground>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </TimePickerCustom.PopupBackground>
</TimePickerCustom>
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
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | The glow. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

```xml
<TimePickerCustom SelectedTime="14:30:00" TimeFormat="HH:mm" Watermark="Choose a time..." />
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

---

[ColorPickerCustom](ColorPickerCustom.md) · [All controls](README.md) · [TagBoxCustom](TagBoxCustom.md) · [Documentation](../README.md) · [Project README](../../README.md)
