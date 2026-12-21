**[English](../../controls/DatePickerCustom.md)** · Français

# DatePickerCustom

Un champ de date : tapez la date au clavier, ou cliquez l'icône de calendrier pour choisir dans le calendrier (un vrai `Calendar` WPF). La date tapée est validée quand vous quittez le champ ou sur Entrée (format `DateFormat`, sinon date libre) ; une date invalide restaure la date déjà sélectionnée (pas celle d'aujourd'hui), et un **champ vide efface la date** (`SelectedDate` devient `null`).

**Fond avec une image** : aucune propriété nécessaire — le `Background` hérité accepte un `ImageBrush`. L'image est découpée aux coins arrondis du champ :

```xml
<DatePickerCustom>
    <DatePickerCustom.Background>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </DatePickerCustom.Background>
</DatePickerCustom>
```

**Fond du calendrier avec une image** : même chose, mais sur `CalendarBackground` (c'est le fond du Popup qui s'ouvre, pas du champ) :

```xml
<DatePickerCustom>
    <DatePickerCustom.CalendarBackground>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </DatePickerCustom.CalendarBackground>
</DatePickerCustom>
```

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `SelectedDate` | `DateTime?` | `null` (aucune date) | La date choisie, à lire ou à définir en code (liable, TwoWay par défaut depuis v56). Une date tapée est enregistrée à minuit depuis v57 (taper `18/11/2026 14:30` donne la date à 00:00). |
| `DisplayDate` | `DateTime` | Aujourd'hui | Le mois affiché dans le calendrier. **Il suit `SelectedDate`** (nouveau en v56, comme le `DatePicker` WPF natif) : quand `SelectedDate` change pour une date d'un autre mois — clic dans le calendrier, date tapée, code ou liaison — `DisplayDate` s'y déplace (via `SetCurrentValue`, donc une liaison sur `DisplayDate` survit), de sorte que définir `SelectedDate` à 1972 ouvre le calendrier sur 1972, pas sur le mois courant. Un `DisplayDate` explicite défini ensuite (code, XAML, liaison, flèches du calendrier) gagne jusqu'au prochain changement de `SelectedDate` ; ouvrir le calendrier ne l'écrase pas. Effacer `SelectedDate` (`null`) ne déplace pas `DisplayDate`. `DisplayDate` se lie TwoWay par défaut depuis v57 (le précédent WPF natif). |
| `DateFormat` | `string` | `"dd/MM/yyyy"` | Le format de la date affichée dans le champ. Un format invalide ne fait plus planter le premier affichage (v57) : un format par défaut est utilisé à la place. |
| `Watermark` | `string` | `""` (aucune aide) | Le texte d'aide quand aucune date n'est choisie. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de bordure quand le champ a le focus. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | Le premier jour de la semaine dans le calendrier = la **première colonne** (`Monday` : lun. mar. mer… ; `Sunday` : dim. lun. mar…). En anglais, le dimanche est le premier jour par défaut — avec le défaut (lundi), le calendrier a déjà l'air différent d'un calendrier anglais classique. |
| `CalendarIconColor` | `Brush` | `null` (= `Foreground`) | La couleur de l'icône de calendrier (le petit calendrier à droite du champ). |
| `CalendarBackground` | `Brush` | `null` (blanc) | Le fond du calendrier qui s'ouvre (le Popup). Le calendrier lui-même suit aussi ce fond (plus de bordure blanche quand vous changez la couleur). Accepte aussi une image (`ImageBrush`), comme le fond du champ. |
| `IsDropDownOpen` | `bool` | `False` | Ouvre/ferme le calendrier (liable, en code). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | L'effet Neon. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<DatePickerCustom SelectedDate="2026-12-25" DateFormat="dd/MM/yyyy" Watermark="Choisis une date..." />
```

---

[CircularProgressBarCustom](CircularProgressBarCustom.md) · [Tous les contrôles](README.md) · [TabControlCustom](TabControlCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
