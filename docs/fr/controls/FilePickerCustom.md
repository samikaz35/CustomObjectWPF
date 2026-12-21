**[English](../../controls/FilePickerCustom.md)** · Français

# FilePickerCustom

Un champ affichant un chemin de fichier + un bouton « Parcourir… » qui ouvre la boîte de dialogue Windows. Si vous annulez la boîte de dialogue, rien ne change. Le chemin sélectionné se trouve dans `SelectedFilePath` (lisible et modifiable en code, liable), et l'événement `FilePicked` se déclenche quand un fichier est choisi.

| Propriété | Type | Défaut | Rôle |
|---|---|---|---|
| `SelectedFilePath` | `string` | `""` | Le chemin complet du fichier choisi. TwoWay : lisible, modifiable en code, liable. `null` est ramené à `""`. |
| `AllowDrop` | `bool` | `False` | Glisser-déposer (nouveau en v0.1.60) : `True` permet à l'utilisateur de déposer des fichiers sur le champ ; le premier chemin déposé devient `SelectedFilePath`. Refusé en mode Save. |
| `IsFileDragOver` | `bool` | lecture seule | `True` pendant que des fichiers sont glissés au-dessus du champ (à styler via `FocusedBorderBrush`). |
| `Filter` | `string` | `null` (= « tous les fichiers » localisé) | Le filtre de la boîte de dialogue, au format Windows (`"Name\|*.ext\|Name\|*.ext"`). `null` (défaut depuis la v56) = le filtre « tous les fichiers » localisé pour `UiLanguage` (`"All files\|*.*"`, `"Tous les fichiers\|*.*"`…), résolu à l'ouverture de la boîte de dialogue ; une valeur explicite gagne toujours. Un `Filter` mal formé ne fait plus planter la boîte de dialogue (v57) : il retombe sur le filtre « tous les fichiers » localisé. |
| `DialogTitle` | `string` | `null` (= titre localisé) | Titre affiché en haut de la fenêtre Windows quand vous cliquez sur « Parcourir… » (la barre de titre de la boîte de dialogue). `null` = localisé (`"Choose a file"`, `"Choisir un fichier"`…) ; vide = une boîte de dialogue sans titre. |
| `Mode` | `FilePickerMode` | `Open` | `Open` = OpenFileDialog (choisir un fichier existant), `Save` = SaveFileDialog (« Enregistrer sous... »). |
| `DefaultExt` | `string` | `null` | Extension suggérée en mode Save (par ex. : `"json"` — avec ou sans le point). Si le nom saisi n'a pas d'extension, Windows ajoute celle-ci (si `AddExtension` vaut true). `null` = Windows suggère `.txt`. |
| `AddExtension` | `bool` | `True` | En mode Save, ajoute automatiquement l'extension si le nom saisi n'en a pas (comportement Windows standard). |
| `ButtonContent` | `object` | `null` (= « Parcourir… » localisé) | Le contenu du bouton. `null` = le texte « parcourir » localisé pour `UiLanguage` ; une valeur explicite gagne toujours. `object` : du texte, ou une image. |
| `UiLanguage` | `string` | `""` (= `Language` hérité) | Langue des textes par défaut propres au contrôle — le bouton parcourir, le titre et le filtre de la boîte de dialogue, le texte d'aide (nouveau en v56, même mécanisme que `RichTextBoxCustom`) : une étiquette BCP 47 (`"fr-FR"`, `"en-US"`, `"de-DE"`, `"es-ES"`…). Les textes sont intégrés en français, anglais, allemand et espagnol ; toute autre langue retombe sur l'anglais. Vide suit le `Language` hérité de la fenêtre. Un `Filter` / `DialogTitle` / `ButtonContent` / `Watermark` défini explicitement gagne toujours sur la table. |
| `InitialDirectory` | `string` | `null` | Dossier ouvert par la boîte de dialogue au départ. `null` = Windows choisit, ou le dossier du fichier déjà choisi. |
| `IsEditable` | `bool` | `True` | `True` (défaut depuis la v0.2.2, comme les autres champs) = vous pouvez saisir / coller un chemin à la main (SelectedFilePath se met à jour à chaque lettre). `False` = lecture seule, choix par la boîte de dialogue uniquement. |
| `ShowTextBox` | `bool` | `True` | `False` = la zone de texte est masquée, seul le bouton reste (il s'étire sur toute la largeur, marge 0, cadre du champ masqué, CornerRadius complet). Pratique pour « Enregistrer sous... ». |
| `Watermark` | `string` | `null` (= texte d'aide localisé) | Texte d'aide quand aucun fichier n'est choisi. `null` = localisé (`"No file selected"`, `"Aucun fichier choisi"`…) ; vide = aucun texte d'aide. |
| `WatermarkColor` | `Brush` | gris `#FF808080` | La couleur du texte d'aide. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. Le bouton suit les coins de droite. |
| `FocusedBorderBrush` | `Brush` | `null` (= BorderBrush) | Bordure quand le champ a le focus. |
| `HoverBackground` | `Brush` | `null` (= Background) | Le fond du champ quand la souris est dessus. |
| `HoverBorderBrush` | `Brush` | `null` (= BorderBrush) | La bordure du champ quand la souris est dessus. |
| `ButtonBackground` | `Brush` | gris clair `#FFF0F0F0` | Le fond du bouton « Parcourir… ». |
| `ButtonHoverBackground` | `Brush` | `null` (= garde `ButtonBackground`) | Le fond du bouton quand la souris est dessus. `null` n'impose aucune couleur de survol. |
| `ButtonForeground` | `Brush` | `null` (= Foreground) | La couleur du texte du bouton. |
| `Neon` | `bool` | `False` | Lueur autour du champ (sur la bordure, le texte reste net). |
| `NeonRadius` | `double` | `20` | La taille du halo. |
| `NeonColor` | `Color` | `Cyan` | La couleur du halo. |
| `NeonColor` | `Color` | `Cyan` | La couleur de la lueur. |
| `NeonRadius` | `double` | `20` | La taille de la lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

Propriétés héritées de `Control` (déjà dans WPF, sans doublon — RA4.1) : `Background` (blanc par défaut), `BorderBrush` (`#FFABADB3`), `BorderThickness` (`1`), `Foreground` (noir par défaut — défini avec `SetValue`, RA5.4 : un attribut XAML prend le dessus, un `Setter` de `Style` non), `FontSize`, `Padding`, `IsEnabled`.

```xml
<FilePickerCustom Watermark="Aucun fichier choisi" FilePicked="MonPicker_FilePicked" />
<FilePickerCustom Filter="Images|*.png;*.jpg;*.jpeg" DialogTitle="Choose an image" />
<FilePickerCustom Mode="Save" DialogTitle="Save as..." Filter="Text|*.txt|All files|*.*" />
<FilePickerCustom ButtonContent="Choose..." IsEditable="True" />
<FilePickerCustom Mode="Save" DefaultExt="json" Filter="JSON files|*.json" />
<FilePickerCustom Mode="Save" ShowTextBox="False" ButtonContent="Save as..." />
```

**Récupérer le chemin en code :**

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

**Défauts localisés — relire les propriétés** : depuis la v56, `Filter`, `DialogTitle`, `ButtonContent` et `Watermark` se relisent à `null` quand vous ne les avez pas définis (le texte localisé est résolu au moment de l'utilisation, pas écrit dans la propriété). Le code qui comparait `picker.Filter == "All files|*.*"` devrait plutôt tester `null`. Les gestionnaires `(object, RoutedEventArgs)` existants pour `FilePicked` continuent de compiler (contravariance) ; les nouveaux gestionnaires peuvent prendre `FilePickedEventArgs` et lire `e.FilePath`.

**Cas d'application — choisir une photo de profil et l'afficher :** un `FilePickerCustom` avec `Filter="Images|*.png;*.jpg;*.jpeg"`, `DialogTitle="Choose your profile picture"`, et dans le gestionnaire `FilePicked`, vous mettez le chemin dans un contrôle `Image` (`new BitmapImage(new Uri(chemin))`). Le filtre empêche de choisir autre chose qu'une image, annuler ne change rien, et le chemin reste disponible dans `SelectedFilePath` pour l'enregistrer plus tard (dans une base de données, par exemple). Voir la page `FilePickerCustom` de la vitrine (carte « Filter + FilePicked »).

**Ce que le contrôle n'a délibérément PAS (RA4.5.a) :** pas de bouton X pour effacer — un chemin s'efface en choisissant un autre fichier, ou en définissant `SelectedFilePath = ""` en code. Pas de propriété d'icône — `ButtonContent` accepte déjà n'importe quel contenu (texte ou image). **Note :** un chemin saisi à la main (`IsEditable="True"`) ne déclenche **pas** `FilePicked` : cet événement signifie « un fichier a été choisi dans la boîte de dialogue ». Pour réagir à un chemin saisi, surveillez `SelectedFilePath` (liaison ou rappel).

---

[RatingCustom](RatingCustom.md) · [Tous les contrôles](README.md) · [ColorPickerCustom](ColorPickerCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
