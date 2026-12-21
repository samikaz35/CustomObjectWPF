**[English](../../controls/SliderCustom.md)** · Français

# SliderCustom

Un curseur coulissant (piste + curseur). La valeur, le minimum et le maximum sont les propriétés de base du `Slider` de WPF (`Value`, `Minimum`, `Maximum`, `SmallChange`, `LargeChange`).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | La valeur actuelle (base WPF, liable). |
| `Minimum` / `Maximum` | `double` | `0` / `100` | Les bornes (base WPF). |
| `TrackBrush` | `Brush` | Gris foncé `#FF555555` | La couleur de la piste. |
| `ThumbBrush` | `Brush` | Cyan `#FF00D1FF` | La couleur du curseur. |
| `TrackHeight` | `double` | `6` | L'épaisseur de la piste (en px). |
| `ThumbSize` | `double` | `18` | La taille du curseur. |
| `TrackCornerRadius` | `CornerRadius` | `1000` (pilule) | La forme de la piste : `0` = rectangle, grande valeur = pilule. |
| `ThumbCornerRadius` | `CornerRadius` | `1000` (rond) | La forme du curseur : `0` = carré, grande valeur = rond. |
| `CornerRadius` | `CornerRadius?` | `null` | Un seul rayon pour la piste ET le curseur (nouveau en v58) : quand il est défini, il gagne sur `TrackCornerRadius` / `ThumbCornerRadius` ; `null` = les deux réglages fins commandent. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | Le halo. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |
| `ValueTooltip` | `bool` | `False` | Montre une bulle avec la valeur pendant le glissement du curseur (glissement seulement). La bulle est centrée au-dessus du curseur (repositionnée à chaque mouvement). |
| `ValueTooltipFormat` | `string` | `"0.##"` | Le format de la valeur dans la bulle (par ex. : `"0.0"`, `"0 %"`). `"0.##"` = 2 décimales max, donc aucun méga-float ne s'affiche pendant le glissement. `null` = la valeur telle quelle. Un format invalide est ignoré. |
| `ValueTooltipBackground` | `Brush` | gris très foncé `#FF333333` | Le fond de la bulle. |
| `ValueTooltipForeground` | `Brush` | blanc | La couleur du texte de la bulle. |
| `DragCompleted` | événement | — | Se déclenche **une fois, quand on relâche le curseur** après un glissement (nouveau en v56) — l'événement pour sauvegarder/filtrer une seule fois à la fin du geste au lieu de réagir à chaque `ValueChanged` intermédiaire. Les arguments sont les `DragCompletedEventArgs` de WPF (`e.Canceled`, mouvement total) ; la valeur finale est dans `Value`. Un clic sur le curseur sans bouger le déclenche aussi (mouvement 0, comme le `Thumb` de WPF) ; un clic sur la piste et les flèches du clavier ne le déclenchent **pas** (écoutez `ValueChanged` pour ceux-là). C'est un événement de geste : `SilentUpdate` ne le supprime jamais. |

**Accrochage protégé contre NaN (v57)** : les calculs d'accrochage de la valeur protègent contre NaN — un `Value` NaN ou `TickFrequency="Infinity"` ne laisse plus la position du curseur à NaN.

**Clic sur la piste (v59)** : cliquer la piste respecte la propriété de base `IsMoveToPointEnabled`, comme le `Slider` natif. Par défaut (`False`), la valeur avance par `LargeChange` vers le point cliqué (en s'accrochant au prochain cran quand `IsSnapToTickEnabled` est activé) ; avec `IsMoveToPointEnabled="True"`, elle saute directement au point cliqué. `IsDirectionReversed` et le flux de droite à gauche sont respectés dans les deux modes.

**Coercition TwoWay (v59)** : définir `Value` hors des bornes réécrit la valeur effective bornée vers une source TwoWay — même quand la valeur effective ne change pas (définir 150 alors qu'on est déjà à 100 renvoie 100). Le `Slider` natif garde la valeur hors limites dans la source ; `SliderCustom` s'aligne sur les autres contrôles à plage de la librairie (`ProgressBarCustom`, `NumericUpDownCustom`, `RangeSliderCustom`, `RatingCustom`, `PaginationCustom`). `ValueChanged` ne transporte toujours que des valeurs effectives.

```xml
<SliderCustom Value="30" Minimum="0" Maximum="100" Width="320" />
<SliderCustom Value="8" Minimum="0" Maximum="10" TrackBrush="DarkBlue" ThumbBrush="Red" />
```

---

[CardCustom](CardCustom.md) · [Tous les contrôles](README.md) · [ListBoxCustom](ListBoxCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
