**[English](../../controls/ScrollViewerCustom.md)** · Français

## ScrollViewerCustom

Une zone de défilement dont la barre de défilement est entièrement personnalisable : on y enveloppe
n'importe quel contenu (texte, liste, images) et la barre est pilotée par des propriétés.
Le défilement lui-même (clavier, `ScrollTo*`, `CanContentScroll`) vient du
`ScrollViewer` de WPF ; la molette de la souris est gérée par le contrôle lui-même (depuis la v53 : il fait défiler son propre contenu même quand un ancêtre a avalé la molette en tunnel, et laisse les contrôles défilants imbriqués défiler d'abord). `ListBoxCustom`, `ComboBoxCustom`, `AutoCompleteBoxCustom`, `SearchBoxCustom` et `TagBoxCustom`
exposent les mêmes 12 propriétés pour leurs listes internes.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `ScrollBarThumbBrush` | `Brush` | Gris clair `#FFC8C8C8` | La couleur du curseur (la partie qu'on saisit). `null` = ce même gris. |
| `ScrollBarTrackBrush` | `Brush` | Gris très clair `#FFF0F0F0` | La couleur de la piste (le fond de la barre). `null` = ce même gris. C'est aussi la couleur du petit carré dans le coin inférieur droit quand les deux barres sont visibles. |
| `ScrollBarHoverBrush` | `Brush` | Gris moyen `#FFA8A8A8` | La couleur du curseur quand la souris le survole. `null` = ce même gris. |
| `ScrollBarPressedBrush` | `Brush` | Gris foncé `#FF808080` | La couleur du curseur quand on le saisit (pendant le glissement). `null` = ce même gris. |
| `ScrollBarWidth` | `double` | `12` | La largeur de la barre verticale (et la hauteur de la barre horizontale), en px. NaN, négative ou sous 4 px = ramenée à 12. |
| `WheelScrollEnabled` | `bool` | `True` | L'arbitrage tunnel de la molette de la librairie : tant qu'il est vrai, la molette ne fait défiler ce viewer que lorsqu'il peut encore bouger dans cette direction, et la page derrière prend le relais sinon. `False` = aucune interception en tunnel ; le comportement natif de la molette du `ScrollViewer` s'applique. Voir le contrat 17. |
| `ScrollBarCornerRadius` | `CornerRadius` | `6` | Les coins arrondis du curseur. `0` = curseur rectangulaire. |
| `ScrollBarOpacity` | `double` | `1` | L'opacité de la barre (0 = invisible, 1 = opaque). À 0, la barre est invisible mais toujours cliquable : pour la cacher complètement, `VerticalScrollBarVisibility` / `HorizontalScrollBarVisibility` = `Hidden`. |
| `ShowArrowButtons` | `bool` | `False` | Des flèches aux deux extrémités de la barre (haut / bas, gauche / droite) pour défiler ligne par ligne, comme la barre de défilement WPF classique. Les flèches prennent la couleur du curseur. |
| `CornerRadius` | `CornerRadius?` | `null` | Les coins arrondis du cadre (nouveau en v58) : la bordure racine le suit, le contenu est découpé en rond, et les coins de la barre de défilement le suivent aussi (un `ScrollBarCornerRadius` / `ScrollBarTrackCornerRadius` explicite gagne toujours). |
| `ScrollBarTrackCornerRadius` | `CornerRadius` | `6` (= `ScrollBarCornerRadius`) | Les coins arrondis de la piste (le fond sur lequel le curseur glisse). `6` par défaut, comme le curseur : la piste ne dépasse plus d'un cadre de liste déroulante arrondi. `0` = piste carrée. |
| `ScrollBarArrowBackground` | `Brush` | `null` (= transparent) | Le fond des boutons flèche (quand `ShowArrowButtons` est vrai). `null` = transparent : les flèches flottent sur la piste. |
| `ScrollBarArrowHoverBackground` | `Brush` | `null` (= `ScrollBarArrowBackground`) | Le fond des boutons flèche au survol. `null` = garde `ScrollBarArrowBackground`. |
| `ScrollBarArrowForeground` | `Brush` | `null` (= `ScrollBarThumbBrush`) | La couleur des triangles des flèches. `null` = suit `ScrollBarThumbBrush`. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

**Propriétés héritées (non redéfinies) :** `VerticalScrollBarVisibility` /
`HorizontalScrollBarVisibility` (`Auto` / `Visible` / `Hidden` / `Disabled`) —
elles pilotent quand la barre apparaît ; `Content`, `CanContentScroll`, `Padding`,
`Background`, `BorderBrush`, `BorderThickness`.

```xml
<custom:ScrollViewerCustom Height="150" ScrollBarThumbBrush="Cyan"
             ScrollBarTrackBrush="#FFE8E8E8" ScrollBarWidth="10"
             ScrollBarCornerRadius="5">
    <StackPanel>
        <!-- Contenu long... -->
    </StackPanel>
</custom:ScrollViewerCustom>
```

**Ni `CornerRadius` ni `Neon` sur ce contrôle — exprès** (RA4.5.a) :
c'est une enveloppe de défilement, pas un cadre — le cadre arrondi appartient au
conteneur autour (par ex. : un `CardCustom` ou un `Border`), et un halo sur la zone
qui défile brouillerait le contenu. Pas de `Watermark` non plus : il n'y a pas de
texte à taper. Aucun fond imposé : `Background` reste transparent par défaut
(le fond vient du conteneur).

**Détail d'implémentation :** les trois parties du `Track` (`DecreaseRepeatButton`,
`IncreaseRepeatButton`, `Thumb`) sont des propriétés CLR, pas des
`DependencyProperties` — elles ne peuvent pas être définies dans un template construit en code,
donc elles sont créées et branchées au `Loaded` de chaque barre. Le
curseur a une taille minimale de 20 px pour rester saisissable quand le contenu est
très long.

---

[SegmentedControlCustom](SegmentedControlCustom.md) · [Tous les contrôles](README.md) · [RangeSliderCustom](RangeSliderCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
