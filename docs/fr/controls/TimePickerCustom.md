**[English](../../controls/TimePickerCustom.md)** · Français

# TimePickerCustom

Un champ d'heure : tapez l'heure au clavier, ou cliquez l'icône d'horloge pour choisir
avec les flèches + / − (heures et minutes) dans le sélecteur qui s'ouvre (un `Popup`).
Le pendant de `DatePickerCustom`, pour les heures. L'heure tapée est validée quand on
quitte le champ ou sur Entrée (format `TimeFormat`, sinon heure libre) ; une heure invalide
restaure l'heure déjà sélectionnée (pas 00:00), et un **champ vide efface l'heure**
(`SelectedTime` devient `null`). Dans le champ, les flèches haut / bas du clavier
changent les minutes d'un pas (`MinuteStep`).

**Fond avec une image** : aucune propriété nécessaire — le `Background` hérité accepte un
`ImageBrush`. L'image est découpée aux coins arrondis du champ :

```xml
<TimePickerCustom>
    <TimePickerCustom.Background>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </TimePickerCustom.Background>
</TimePickerCustom>
```

**Fond du sélecteur avec une image** : même chose, mais sur `PopupBackground` (c'est le
fond du Popup qui s'ouvre, pas du champ) :

```xml
<TimePickerCustom>
    <TimePickerCustom.PopupBackground>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </TimePickerCustom.PopupBackground>
</TimePickerCustom>
```

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `SelectedTime` | `TimeSpan?` | `null` (aucune heure) | L'heure choisie, à lire ou définir en code (liable, deux sens). Une saisie tapée hors [0, 24 h) est **rejetée** à la validation depuis la v57 (le texte reste, `SelectedTime` inchangé — le précédent `DatePickerCustom`) ; `"14h30"` est accepté. Un `SelectedTime` défini en code n'est pas borné, mais l'affichage normalise modulo 24 h (25:00 montre 01:00) au lieu de planter. |
| `TimeFormat` | `string` | `"HH:mm"` | Le format de l'heure montrée dans le champ. `"HH:mm:ss"` montre aussi les secondes, `"hh:mm tt"` passe en 12 h (02:30 PM). Le format passe par `DateTime` (en `InvariantCulture`) : `TimeSpan` n'accepte que `"hh"` et planterait sur `"HH"`. |
| `Watermark` | `string` | `""` (aucune aide) | Le texte d'aide quand aucune heure n'est choisie. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ et du cadre du sélecteur. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus (gardée pendant que le sélecteur est ouvert). |
| `ClockIconColor` | `Brush` | `null` (= `Foreground`) | La couleur de l'icône d'horloge (la petite horloge à droite du champ). |
| `PopupBackground` | `Brush` | `null` (blanc) | Le fond du sélecteur d'heure qui s'ouvre (le Popup). Accepte aussi une image (`ImageBrush`), comme le fond du champ. |
| `IsDropDownOpen` | `bool` | `False` | Ouvre/ferme le sélecteur (liable, en code). |
| `MinuteStep` | `int` | `1` | Le pas des flèches des minutes, en minutes (1 = une minute à la fois, 15 = quarts d'heure). Borné à 1..60 à l'utilisation. |
| `HourStep` | `int` | `1` | Le pas des flèches des heures, en heures (nouveau en v0.1.60 ; boucle modulo 24, minutes gardées). Respecté tel quel, comme `MinuteStep`. |
| `SecondStep` | `int` | `1` | Le pas des flèches des secondes, en secondes (nouveau en v0.1.60 ; se reporte sur les minutes/heures). Respecté tel quel, comme `MillisecondStep`. |
| `PopupForeground` | `Brush` | `null` (= `Foreground`) | La couleur du texte dans le sélecteur d'heure (le Popup : chiffres et séparateurs « : » / « . », flèches ▲ / ▼ incluses). |
| `MillisecondStep` | `int` | `100` | Le pas des flèches des millisecondes, en millisecondes (100 = un dixième de seconde à la fois). Borné à 1..1000 à l'utilisation. Utile seulement si le format inclut les millisecondes (`"fff"`). |
| `HoverBackground` | `Brush` | `null` (= `Background`) | Le fond du champ quand la souris le survole. |
| `HoverBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure du champ quand la souris le survole. |
| `ClockButtonHoverBackground` | `Brush` | `null` (= un voile gris clair) | Le fond du bouton horloge quand la souris le survole. |
| `ButtonCornerRadius` | `CornerRadius` | `6` | Les coins arrondis du bouton horloge (aussi les flèches ▲ / ▼ du Popup). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | Le halo. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<TimePickerCustom SelectedTime="14:30:00" TimeFormat="HH:mm" Watermark="Choose a time..." />
```

**Événements :** `TimeChanged` — déclenché quand l'heure change (flèches du sélecteur,
saisie au clavier, flèches haut / bas dans le champ, ou code), avec l'ancienne et la
nouvelle heure (`TimeSpan?`, `null` = aucune heure). `DropDownOpened` / `DropDownClosed`
(nouveaux en v56, comme le `ComboBox` WPF) — le sélecteur s'ouvre/se ferme (bouton horloge,
clic à l'extérieur, code ou liaison). `DropDownClosed` est le moment « sauvegarder une fois » :
`TimeChanged` se déclenche à chaque pas de flèche, la fermeture se déclenche une fois.

**Les flèches bouclent** : 23 + 1 h = 00 h, 23:59 + 1 min = 00:00. Quand rien n'est
sélectionné, le sélecteur montre 00:00 comme point de départ (juste l'affichage,
`SelectedTime` reste `null` jusqu'à ce qu'on touche une flèche).

**Secondes et millisecondes** : quand le `TimeFormat` les contient (`"HH:mm:ss"`, `"HH:mm:ss.fff"`), le Popup ajoute une colonne des secondes (flèches par 1 s) et une colonne des millisecondes (flèches par `MillisecondStep`, 100 ms par défaut). Sinon, elles sont gardées telles quelles avec les flèches (elles ne sont modifiables qu'en tapant dans le champ).

**Ce que le contrôle n'a délibérément PAS (RA4.5.a) :** pas de `IsReadOnly` (comme le
`DatePickerCustom` : on le verrouille avec `IsEnabled = False`) ; pas de `PressedBackground` (la couleur de survol du bouton horloge est `ClockButtonHoverBackground`, celle du champ est `HoverBackground`) ; pas de `DisplayTime` (l'équivalent du `DisplayDate`
du `DatePickerCustom` : le Popup n'a pas de « mois affiché », il montre toujours
l'heure choisie, ou 00:00 si rien n'est choisi) ; pas de `ShowSeconds` (les secondes ne
s'affichent que si `TimeFormat` les contient).

---

[ColorPickerCustom](ColorPickerCustom.md) · [Tous les contrôles](README.md) · [TagBoxCustom](TagBoxCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
