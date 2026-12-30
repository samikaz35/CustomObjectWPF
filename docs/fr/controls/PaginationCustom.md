**[English](../../controls/PaginationCustom.md)** · Français

# PaginationCustom

> **Taille (v0.2.9)** : par défaut le contrôle prend la largeur naturelle de ses boutons (il ne s'étire pas sur toute la carte/cellule) ; posez `HorizontalAlignment="Stretch"` ou un `Width`/`Height` explicite pour le dimensionner vous-même — le fond suit alors la taille posée. Les boutons de page/navigation actifs montrent un curseur main ; boutons désactivés, ellipsis et fond gardent la flèche.

Navigation par pages : numéros + Précédent / Suivant (+ Premier / Dernier en
option). Pour parcourir une longue liste (par ex. : 87 documents sur 10 pages)
sans recharger toute la liste — l'événement `PageChanged` recharge
juste la page demandée. Les « … » apparaissent quand il y a trop de pages
pour `MaxVisiblePages` : la première et la dernière page restent visibles,
avec une fenêtre de numéros autour de la page actuelle.

**Utilisation de base** : vous définissez `TotalPages` (le nombre de pages) puis vous
lisez ou définissez `CurrentPage` en code (`myPagination.CurrentPage = 3;` — les
boutons suivent tout seuls). Pour recharger la page quand l'utilisateur
clique, écoutez `PageChanged`.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `CurrentPage` | `int` | `1` | La page actuelle (1 = première page, liable dans les deux sens). Bornée entre 1 et `TotalPages`. Les nombres de pages proches de `int.MaxValue` ne font plus déborder le calcul de la fenêtre de pages (v57). |
| `TotalPages` | `int` | `10` | Le nombre total de pages (minimum 0 : 0 = aucun bouton affiché, 1 = juste le numéro « 1 »). Si `TotalPages` descend sous `CurrentPage`, `CurrentPage` est bornée. |
| `ShowFirstLastButtons` | `bool` | `True` | Affiche les boutons Premier («) et Dernier (»). |
| `ShowPreviousNextButtons` | `bool` | `True` | Affiche les boutons Précédent («) et Suivant (»). |
| `MaxVisiblePages` | `int` | `5` | Le nombre maximal de numéros de page affichés (les « … » ne comptent pas). Une valeur sous 3 est ramenée à 3. |
| `SelectedBackground` | `Brush` | `null` = cyan `#FF00D1FF` | La couleur de fond de la page sélectionnée. |
| `SelectedForeground` | `Brush` | `null` = noir | La couleur du texte de la page sélectionnée. |
| `CornerRadius` | `CornerRadius` | `6` | Les coins arrondis des boutons de page (et du cadre de la barre). |
| `ButtonSpacing` | `double` | `4` | L'espacement horizontal entre deux boutons, en px (pas d'espacement après le dernier). |
| `PageButtonWidth` | `double` | `32` | La largeur minimale des boutons de page, en px (un numéro à 3 chiffres l'élargit). NaN = 32, négatif = 0. |
| `PageButtonHeight` | `double` | `32` | La hauteur des boutons de page, en px. NaN ou zéro / négatif = 32. |
| `PageButtonBackground` | `Brush` | `null` (= `Background`, blanc) | Le fond des boutons de page non sélectionnés (numéros et navigation). La page sélectionnée utilise `SelectedBackground`. |
| `PageButtonForeground` | `Brush` | `null` (= `Foreground`, noir) | Le texte des boutons de page non sélectionnés. La page sélectionnée utilise `SelectedForeground`. |
| `PageButtonBorderBrush` | `Brush` | `null` (= `BorderBrush`, `#FFABADB3`) | La bordure des boutons de page. Le bouton « … » reste sans bordure. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / cyan `#FF00D1FF` | La lueur autour de la barre de pages. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |
| `PageChanged` | événement | — | Se déclenche quand `CurrentPage` change (clic, clavier ou code), avec l'ancienne et la nouvelle page. |

**Les « … »** : `TotalPages = 10`, `MaxVisiblePages = 5`, page 5 donne
`1 … 4 5 6 … 10`. Page 1 donne `1 2 3 4 … 10`, page 10 donne `1 … 7 8 9 10`
(pas de « … » entre deux numéros consécutifs : la fenêtre s'élargit
à la place). Les « … » sont des boutons désactivés, juste un repère visuel.
Précédent / Premier sont désactivés à la page 1, Suivant / Dernier à la
dernière page.

**Pas de `Watermark` (exprès, RA4.5.a)** : il n'y a aucun texte à saisir.
**Pas de `HoverBackground` / `PressedBackground` (exprès)** : la page
sélectionnée (cyan + texte noir) est déjà le retour visuel, un survol coloré
ne ferait que brouiller la lecture. **Pas de `FocusedBorderBrush`** : ce n'est pas
un champ de saisie.

**Clavier** (quand le contrôle ou un de ses boutons a le focus) : flèches gauche
/ haut = page − 1, flèches droite / bas = page + 1, Début = 1,
Fin = `TotalPages`. Bloqué quand le contrôle est désactivé.

```xml
<PaginationCustom CurrentPage="1" TotalPages="10" />
<PaginationCustom CurrentPage="5" TotalPages="10" MaxVisiblePages="5" />
<PaginationCustom CurrentPage="3" TotalPages="10" ShowFirstLastButtons="False" />
<PaginationCustom CurrentPage="3" TotalPages="10" SelectedBackground="Violet" SelectedForeground="White" PageChanged="MaPagination_PageChanged" />
```

```csharp
// In code: set the page, or get it.
maPagination.CurrentPage = 3;
int page = maPagination.CurrentPage;

// Reload just the requested page when the user clicks.
private void MaPagination_PageChanged(object sender, RoutedPropertyChangedEventArgs<int> e)
{
    ChargerPage(e.NewValue);
}
```

---

[RangeSliderCustom](RangeSliderCustom.md) · [Tous les contrôles](README.md) · [DividerCustom](DividerCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
