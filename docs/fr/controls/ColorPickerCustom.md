**[English](../../controls/ColorPickerCustom.md)** · Français

# ColorPickerCustom

Un sélecteur de couleur. Le champ montre la couleur sélectionnée — un aperçu (rectangle) et son code hexadécimal — visible même quand le Popup est fermé. Au clic, un `Popup` s'ouvre (une fenêtre flottante) : une palette de couleurs prédéfinies (cliquable), trois curseurs R / G / B (0-255, avec leur valeur) et un champ Hex (`#RRGGBB`). Le Popup suit le champ pendant le défilement, se ferme sur Échap / clic ailleurs / sélection d'une couleur prédéfinie, et on peut naviguer au clavier dès l'ouverture (Bas / Entrée / Espace pour ouvrir, Échap pour fermer).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `SelectedColor` | `Color` | Noir | La couleur choisie (liable dans les deux sens). Changer la valeur en code met à jour les curseurs, le champ Hex et l'aperçu. |
| `PresetColors` | `ObservableCollection<Color>` | 16 couleurs | La palette de couleurs prédéfinies (cliquable dans le Popup). Vous pouvez ajouter / retirer des couleurs en code, la palette se reconstruit elle-même. Chaque sélecteur a sa propre collection. |
| `IsDropDownOpen` | `bool` | `False` | Ouvre/ferme le Popup (liable, en code). |
| `AllowEmpty` | `bool` | `False` | Autorise l'état « aucune couleur » (nouveau en v56). False = le comportement précédent (il y a toujours une couleur, `IsEmpty` reste false). True : un bouton « No color » apparaît dans le Popup ; le choisir met `IsEmpty` et l'aperçu montre un damier barré. |
| `IsEmpty` | `bool` | `False` | True = aucune couleur n'est choisie (nouveau en v56, TwoWay par défaut). Il ne peut valoir true que pendant que `AllowEmpty` vaut true : mettre `IsEmpty = True` avec `AllowEmpty = False` est contraint de nouveau à false (aucune erreur, aucun état impossible), et désactiver `AllowEmpty` efface l'état vide. `SelectedColor` conserve la dernière couleur choisie pendant l'état vide — choisir une couleur de nouveau (échantillon, curseur, Hex, code) la restaure et efface `IsEmpty`. |
| `UiLanguage` | `string` | `""` (= `Language` hérité) | Langue des textes propres au contrôle — le bouton « No color », « Copy » / « Copied! », les lettres des curseurs R / G / B (nouveau en v57, même mécanisme que `RichTextBoxCustom` et `FilePickerCustom`) : une étiquette BCP 47 (`"fr-FR"`, `"en-US"`, `"de-DE"`, `"es-ES"`…). Les textes sont intégrés en français, anglais, allemand et espagnol ; toute autre langue retombe sur l'anglais. Vide suit le `Language` hérité de la fenêtre. Le code hexadécimal lui-même n'est pas localisé. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ, du Popup et de l'aperçu. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de bordure quand le champ a le focus (conservée pendant que le Popup est ouvert). |
| `HexWatermark` | `string` | `"#RRGGBB"` | Le texte d'aide du champ Hex, dans le Popup. Il n'apparaît que quand le champ Hex est vide (quand vous effacez son contenu pour taper un nouveau code). |
| `HexWatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide Hex. |
| `DropdownBackground` | `Brush` | `null` (= blanc) | Le fond du déroulant. |
| `DropdownBorderBrush` | `Brush` | `null` (= gris `#FFABADB3`) | La couleur de bordure du déroulant. |
| `DropdownBorderThickness` | `Thickness` | `1` | L'épaisseur de bordure du déroulant. |
| `DropdownCornerRadius` | `CornerRadius?` | `null` (= le `CornerRadius` du champ) | Les coins arrondis du déroulant. |
| `PresetSwatchSize` | `double` | `32` | La taille des échantillons de couleurs prédéfinies, en px (minimum 8). |
| `PresetSwatchSpacing` | `double` | `2` | L'espacement entre les échantillons de couleurs prédéfinies, en px (minimum 0). |
| `PresetSwatchCornerRadius` | `CornerRadius` | `4` | Les coins arrondis des échantillons de couleurs prédéfinies. |
| `PresetSwatchBorderBrush` | `Brush` | `null` (= gris `#FFABADB3`) | La couleur de bordure des échantillons de couleurs prédéfinies. |
| `PresetSwatchHoverBorderBrush` | `Brush` | `null` (= noir) | La couleur de bordure des échantillons de couleurs prédéfinies au survol. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | L'effet Neon. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

**Événements :** `ColorChanged` — levé quand la couleur change, d'où que vienne le changement (palette, curseur, champ Hex, code ou liaison). `e.OldColor` / `e.NewColor` donnent l'ancienne et la nouvelle couleur. Levé une fois par changement. `ColorConfirmed` (nouveau en v56) — levé **une fois, quand le Popup se ferme avec un choix** : `e.OldColor` / `e.NewColor` sont les couleurs à l'ouverture et à la fermeture, `e.OldIsEmpty` / `e.IsEmpty` les états vides (effacer la couleur compte comme un choix). C'est l'événement « enregistrer une fois », là où `ColorChanged` se lève à chaque pas de curseur. `DropDownOpened` / `DropDownClosed` (nouveaux en v56) — le Popup s'ouvre/se ferme, comme le `ComboBox` WPF.

**Échap annule** (changement de comportement en v56) : appuyer sur Échap dans le Popup **restaure maintenant la couleur (et l'état vide) du moment où le Popup s'est ouvert** et ferme sans `ColorConfirmed` — les déplacements de curseur faits entre-temps sont annulés. Avant v56, Échap fermait le Popup mais conservait les changements intermédiaires. Fermer de toute autre façon (clic à l'extérieur, choix d'un échantillon, Entrée dans le champ Hex) confirme. (Confirmé comme le comportement voulu en v57.)

**Aucun `Watermark` sur le champ principal — exprès** (RA4.5.a) : avec `AllowEmpty` désactivé, le champ montre toujours une couleur (aperçu + hex) ; avec l'état vide activé, l'aperçu en damier barré *est* le signal « rien de choisi ». Le Watermark est sur le champ Hex du Popup (`HexWatermark`).

```xml
<ColorPickerCustom SelectedColor="Red" Width="320" Height="42" />
<ColorPickerCustom x:Name="picker" SelectedColor="#FF00D1FF" ColorChanged="Picker_ColorChanged" />
<ColorPickerCustom AllowEmpty="True" IsEmpty="{Binding SansCouleur}" ColorConfirmed="Picker_ColorConfirmed" />
```

**Obtenir la valeur en XAML** (le fond d'un autre contrôle suit la couleur — il vous faut le convertisseur, comme ressource de fenêtre) :

```xml
<Window.Resources>
    <ColorToBrushConverter x:Key="CouleurVersPinceau" />
</Window.Resources>

<Border Background="{Binding SelectedColor, ElementName=picker, Converter={StaticResource CouleurVersPinceau}}" />
```

**Lire / écrire la valeur en code-behind :**

```csharp
Color couleur = picker.SelectedColor;          // lire
picker.SelectedColor = Colors.Green;           // écrire (the sliders, the Hex and the preview follow)
picker.ColorChanged += (s, e) => { /* e.NewColor, e.OldColor */ };
string hex = ColorPickerCustom.ToHex(picker.SelectedColor); // "#RRGGBB"
```

**Palette prédéfinie personnalisée** (en code, pas en XAML) :

```csharp
picker.PresetColors = new ObservableCollection<Color>
{
    Colors.Red, Colors.Green, Colors.Blue, Colors.Yellow
};
```

**Champ Hex :** vous tapez `#RRGGBB` (ou `RRGGBB`, ou la forme courte `#RGB`), Entrée ou perte de focus pour valider. Un code invalide est refusé : le champ reprend la couleur actuelle, rien n'est perdu. Échap annule toute la session du popup : la couleur d'ouverture est restaurée (voir plus haut) et le Popup se ferme.

---

[FilePickerCustom](FilePickerCustom.md) · [Tous les contrôles](README.md) · [TimePickerCustom](TimePickerCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
