**[English](../../controls/TagBoxCustom.md)** · Français

# TagBoxCustom

Un champ d'étiquettes (chips) : on tape un mot, Entrée ou virgule, et le mot devient un chip avec un X pour le retirer. Retour arrière sur le champ vide retire la dernière étiquette. Le champ s'efface après chaque ajout (seulement si au moins une étiquette a été ajoutée). Si on colle « flour, sugar, butter » puis Entrée, la virgule sépare : ça fait 3 étiquettes d'un coup. Le champ grandit en hauteur quand les chips passent sur plusieurs lignes.

**Utilisation de base** : on définit `Watermark` (le texte d'aide), puis on lit `Tags` en code (`foreach (string tag in myTagBox.Tags)`) pour sauvegarder les étiquettes — par exemple les catégories d'un document, dans une base de données. Pour réagir à chaque ajout / retrait, écoutez `TagAdded` / `TagRemoved` (`e.Tag` = l'étiquette).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Tags` | `ObservableCollection<string>` | collection vide | La liste des étiquettes (liable dans les deux sens). On peut ajouter / retirer en code, les chips se reconstruisent tout seuls. Chaque contrôle a sa propre collection. |
| `Watermark` | `string` | `""` | Texte d'aide quand il n'y a aucune étiquette et que le champ est vide. |
| `WatermarkColor` | `Brush` | gris `#FF808080` | La couleur du texte d'aide (toujours un peu transparente, opacité 0.6). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= BorderBrush) | Bordure quand le champ a le focus. |
| `TagBackground` | `Brush` | `null` = gris clair | Le fond des chips. |
| `TagForeground` | `Brush` | `null` = Foreground | La couleur du texte des chips (et de leur X). |
| `TagCornerRadius` | `CornerRadius` | `6` | Les coins arrondis des chips (6 par défaut — moins rond que la pilule ; 1000 = pilule). |
| `TagSpacing` | `double` | `6` | Espacement entre deux chips (en px), et entre le dernier chip et le champ. |
| `AllowDuplicates` | `bool` | `False` | True = la même étiquette deux fois acceptée. False = le doublon est refusé (le texte reste dans le champ). Comparaison exacte (sensible à la casse). |
| `MaxTags` | `int` | `0` | Nombre maximal d'étiquettes. 0 = illimité. Au-delà, l'étiquette est refusée (le texte reste dans le champ). Appliqué seulement par `TryAddTag` (clavier) : un `Tags.Add` direct en code contourne la limite. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | comme `ScrollViewerCustom` | La barre de défilement du champ d'étiquettes — les mêmes 12 propriétés que `ScrollViewerCustom` (curseur, piste, survol, appui, largeur, coins, opacité, flèches, coins de la piste, couleurs des flèches), mêmes noms et défauts. Voir [ScrollViewerCustom](ScrollViewerCustom.md) pour les détails. |
| `WheelScrollEnabled` | `bool` | `True` | L'arbitrage tunnel de la molette de la librairie pour cette liste (même contrat que `ScrollViewerCustom`) : `False` laisse la molette au comportement natif de base. Voir le contrat 17. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | Le halo autour du champ. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |
| `TagAdded` / `TagRemoved` | événements | — | Se déclenchent quand une étiquette est ajoutée / retirée (clavier, X du chip, ou `Tags.Add` / `Tags.Remove` en code), avec `e.Tag`. |
| `TagsChanged` | événement | — | Se déclenche une fois par changement de collection (nouveau en v56) : `e.Action` (`Add` / `Remove` / `Replace` / `Move` / `Reset`), `e.AddedTags`, `e.RemovedTags`. Contrairement à `TagAdded`/`TagRemoved`, il couvre aussi `Tags.Clear()` et le remplacement de toute la collection `Tags` (`Reset`, avec les étiquettes retirées listées) — le seul événement à écouter pour « sauvegarder la liste maintenant ». |

**Pas de `ShowClearButton` (exprès, RA4.5.a)** : chaque chip a déjà son propre X ; un X global effacerait toutes les étiquettes d'un coup. Pour tout effacer en code : `myTagBox.Tags.Clear()`. **Pas de propriété `Text` / `InputText` (exprès)** : le texte en cours de frappe est transitoire, il devient une étiquette sur Entrée ou virgule ; `Tags` est la seule source de vérité. **Pas de `IsReadOnly` (exprès)** : non demandé pour la v37 — `IsEnabled = False` grise le contrôle pour l'affichage seulement.

**Clavier** : Entrée ou virgule = ajoute l'étiquette, Retour arrière sur un champ vide = retire la dernière étiquette. Le focus va au champ de saisie quand on clique n'importe où sur le contrôle (ou avec Tab). **Parité du veto de saisie** : si un ancêtre marque `PreviewTextInput` comme traité (le veto de saisie WPF canonique, par ex. un filtre numérique seulement sur la fenêtre), la virgule ne valide pas d'étiquette — exactement comme un `TextBox` natif, où le même veto garde le caractère dehors (aucun `TextInput` n'est déclenché). Le contrôle n'écoute délibérément pas avec `handledEventsToo` : valider contre votre veto explicite divergerait du comportement natif.

```xml
<TagBoxCustom Watermark="Add a tag..." />
<TagBoxCustom Watermark="Catégories..." TagBackground="#FFD6EAF8" TagForeground="#FF1A5276" TagCornerRadius="6" TagAdded="MesTags_TagAdded" />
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

**Cas d'application — les catégories d'un document (RépertoireDeCode) :** un `TagBoxCustom` remplace un ListBox + un TextBox + un bouton « Ajouter » + un bouton « Retirer ». On tape la catégorie, Entrée, c'est classé ; le X retire. À la sauvegarde, on lit `Tags` et on enregistre chaque catégorie. Voir la page `TagBoxCustom` de la vitrine (carte « Les catégories d'un document »).

---

[TimePickerCustom](TimePickerCustom.md) · [Tous les contrôles](README.md) · [ToastCustom](ToastCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
