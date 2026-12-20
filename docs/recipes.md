**[Français](fr/recipes.md)** · English

# Recipes

Practical combinations copied from real application needs.

# Use cases (recipes)

**A login form** — `TextBoxCustom` (name) + `PasswordRevealCustom` (password) + `ButtonCustom` (submit). See [the complete example](getting-started.md#using-it-2-steps).

**A 4-digit PIN code** — `PasswordBoxCustom` with `PasswordChar="*"` and `MaxLength="4"`.

**A quantity in a cart** — `NumericUpDownCustom` with `Minimum="1"`, `Maximum="99"`, `Value="1"`.

**A price** — `NumericUpDownCustom` with `Format="C2"`, `Increment="0.5"`.

**A grade out of 10** — `NumericUpDownCustom` with `Maximum="10"`, or `SliderCustom` with `Maximum="10"`.

**A percentage** — `NumericUpDownCustom` with `Minimum="0"`, `Maximum="100"`, `Increment="5"`, `Format="0' %'"`.

**An age** — `NumericUpDownCustom` with `Minimum="0"`, `Maximum="120"`.

**A search that filters a list** — `SearchBoxCustom` + `TextChanged` (live filter) + `Search` (Enter) or `SearchIconClicked` (click on the magnifier). See [SearchBoxCustom](controls/SearchBoxCustom.md).

**A category (objects)** — `ComboBoxCustom` with `DisplayMemberPath="Nom"` and `SelectedItem` bound to your object. See [ComboBoxCustom](controls/ComboBoxCustom.md).

**Cards in a list** — `ListBoxCustom` with `CardCustom` rows: `SelectedItem` gives you the chosen object directly. See [ListBoxCustom](controls/ListBoxCustom.md).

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

**Pick a file and show it** — `FilePickerCustom` + `Filter` (show only the right type) + `FilePicked` (react to the choice). See [FilePickerCustom](controls/FilePickerCustom.md).

---

**An appointment time** — `TimePickerCustom` with `SelectedTime` bound to your property, `MinuteStep="15"` (by quarter-hours) and `TimeChanged` to react to the choice.
**A document's categories** — `TagBoxCustom`: you type the category, Enter, it's a chip; the X removes. On save, you read `Tags`. See [TagBoxCustom](controls/TagBoxCustom.md).

**A ticket's labels** — `TagBoxCustom` + `TagAdded` / `TagRemoved` (know when to save) + `MaxTags="5"` (no more than 5 labels).

**A recipe's ingredients** — `TagBoxCustom`: you type the ingredients one by one, or you paste “flour, sugar, butter” + Enter (the comma splits, 3 ingredients at once).

---

[← Documentation index](../README.md) · [Project README](../README.md)
