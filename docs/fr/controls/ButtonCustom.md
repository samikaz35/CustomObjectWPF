**[English](../../controls/ButtonCustom.md)** · Français

# ButtonCustom

Un bouton. Il reste « tenu » même si la souris glisse hors du bouton ensuite (le fond d'appui suit le clic, pas seulement le survol).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `CornerRadius` | `CornerRadius` | `15` | Les coins arrondis du bouton. |
| `HoverBackground` | `Brush` | `null` (= `Background`) | Le fond quand la souris survole le bouton. |
| `PressedBackground` | `Brush` | `null` (= `Background`) | Le fond au clic. |
| `Icon` | `ImageSource` | `null` (aucune icône) | Une image à gauche du texte. |
| `IconWidth` | `double` | `20` | La taille de l'icône, largeur et hauteur (carrée). |
| `IconSpacing` | `double` | `5` | L'espacement entre l'icône et le texte. Le groupe icône+texte reste centré dans le bouton. |
| `IconPosition` | `IconPosition` | `Left` | La position de l'icône : `Left` (à gauche du texte) ou `Right` (à droite du texte). L'icône est à `IconSpacing` du texte, le texte reste centré. |
| `IconColor` | `Brush` | `null` (icône d'origine) | La couleur de l'icône (teinte). Elle ne fonctionne que si l'icône est **monochrome** (une seule couleur, comme la loupe noire) : une image en couleur s'affiche telle quelle, sans teinte. |
| `Padding` | `Thickness` | `12,4,12,4` | L'espace entre le bord du bouton et son contenu (nouveau en v54 — avant, `Padding` était ignoré en silence). Le texte reste centré dans la zone restante, le décalage de l'icône s'ajoute par-dessus. |
| `MinHeight` | `double` | `32` | La hauteur minimale du bouton (nouveau en v54 — avant, un bouton sans `Height` était écrasé à environ 18 px). Mettez `MinHeight="0"` pour retrouver l'ancienne liberté. |
| `IsLoading` | `bool` | `False` | Quand il vaut true, le contenu est remplacé par un arc qui tourne, et le clic est ignoré pendant le chargement (`IsEnabled` n'est jamais forcé, et le visuel d'appui s'affiche quand même pendant que vous tenez le bouton). Vous le remettez à `False` quand l'action est terminée. Voir [IsLoading en action](#buttoncustom). |
| `IsSelected` | `bool` | `False` | L'état « sélectionné », pour les puces / filtres / onglets maison (nouveau en v56). Lié TwoWay par défaut. **Contrôlé par votre application** : le bouton ne bascule jamais lui-même au clic — votre gestionnaire `Click` (ou votre liaison) met `IsSelected` sur la puce active et l'efface sur les autres. Aucun nouvel événement : `Click` + la propriété suffisent. |
| `SelectedBackground` | `Brush` | `null` (= cyan `#FF00D1FF`) | Le fond pendant que `IsSelected` vaut true. `null` = le cyan de sélection de la librairie (le même qu'une ligne de liste sélectionnée). |
| `SelectedForeground` | `Brush` | `null` (= noir) | Le texte (et la teinte de l'icône monochrome) pendant la sélection. Le noir se lit sur le cyan par défaut ; si vous mettez un `SelectedBackground` foncé, mettez aussi celui-ci. |
| `SelectedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La bordure pendant la sélection. |
| `LoadingColor` | `Brush` | `null` (= `Foreground`) | La couleur de l'arc qui tourne (le « logo » de chargement). Par défaut, c'est la couleur du texte. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | L'effet Neon (voir [Le Neon](../concepts.md#the-neon)). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<ButtonCustom Content="Valider" Width="140" Height="42" CornerRadius="10" />
<ButtonCustom Content="Rechercher" Icon="Images/loupe.png" IconWidth="24" Height="42" />
<ButtonCustom Content="Supprimer" HoverBackground="DarkBlue" PressedBackground="DarkRed" />
```

**Puces de filtre** (nouveau en v56) : un `ButtonCustom` par filtre, `IsSelected` lié à votre view-model — la puce active prend les couleurs de sélection, le clic ne fait que déplacer l'état :

```xml
<ButtonCustom Content="Tous" IsSelected="{Binding FiltreTous}" Click="Filtre_Click" />
<ButtonCustom Content="Active" IsSelected="{Binding FiltreActifs}" Click="Filtre_Click" />
```

---

[Tous les contrôles](README.md) · [CheckBoxCustom](CheckBoxCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
