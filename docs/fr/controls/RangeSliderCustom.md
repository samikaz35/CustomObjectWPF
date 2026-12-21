**[English](../../controls/RangeSliderCustom.md)** · Français

# RangeSliderCustom

Un curseur à deux poignées pour choisir une PLAGE (min / max) : vous glissez
chaque poignée, ou vous cliquez sur la piste — c'est la poignée la plus proche
qui y saute. Pour une plage de prix, une tranche d'âge, une
plage de température… Le `SliderCustom` (une valeur) ne fait pas ça.

**La règle d'ordre :** `LowerValue` est toujours `<= UpperValue`. Quand vous
glissez une poignée sur l'autre, elle est BLOQUÉE à l'autre poignée : elle ne la
dépasse pas, elle ne l'échange pas — la poignée de gauche reste la borne
basse, celle de droite reste la borne haute. Définir `LowerValue` au-dessus de
`UpperValue` en code / XAML la ramène à `UpperValue` (et l'inverse pour
`UpperValue`). Quand les deux poignées se chevauchent, celle du haut est
au-dessus pour la souris ; celle du bas reste déplaçable au clavier (c'est la
poignée active par défaut) ou par un clic sur la piste (à distance égale,
c'est celle du bas qui bouge).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Minimum` | `double` | `0` | La plus petite valeur possible. Si `Minimum` monte au-dessus de `Maximum`, `Maximum` est relevé à `Minimum`. Les bornes non finies sont bornées depuis la v57 : `Minimum="Infinity"` ne peut plus briser l'invariant Lower ≤ Upper. |
| `Maximum` | `double` | `100` | La plus grande valeur possible. Si `Maximum` descend sous `Minimum`, il est relevé à `Minimum`. |
| `LowerValue` | `double` | `0` | La borne inférieure de la plage (liable dans les deux sens). Bornée à `Minimum`–`UpperValue` ; un NaN devient `Minimum`. |
| `UpperValue` | `double` | `100` | La borne supérieure de la plage (liable dans les deux sens). Bornée à `LowerValue`–`Maximum` ; un NaN devient `Maximum`. |
| `FillBrush` | `Brush` | `#FF00D1FF` = cyan `#FF00D1FF` | La couleur de la plage entre les deux poignées. |
| `TrackBrush` | `Brush` | `#FF555555` = gris `#FF555555` | La couleur de la piste (toute la barre). |
| `ThumbBrush` | `Brush` | `#FF00D1FF` = cyan `#FF00D1FF` | La couleur des deux poignées (la même pour les deux). |
| `ThumbSize` | `double` | `18` | Le diamètre des poignées, en px. |
| `Orientation` | `Orientation` | `Horizontal` | La direction du curseur : `Horizontal` (défaut) ou `Vertical` (0 en bas, 100 en haut). |
| `CornerRadius` | `CornerRadius` | `1000` | Les coins arrondis de la piste, de la plage et des poignées. `0` = coins nets, `1000` = pilule (défaut, comme la piste de `SliderCustom`). |
| `ShowValuesLabel` | `bool` | `False` | Affiche toujours les deux valeurs sous le curseur (« 20 – 80 »), mises à jour pendant que vous glissez les poignées. |
| `SmallChange` | `double` | `1` | Le pas des touches fléchées sur la poignée active (nouveau en v54). Même nom et même défaut que `RangeBase.SmallChange`. Un pas négatif inverse les flèches, `0` les fige ; NaN / infini retombe sur `1`. |
| `LargeChange` | `double` | `10` | Le pas Page haut / Page bas sur la poignée active (nouveau en v54). Même nom et même défaut que `RangeBase.LargeChange`. NaN / infini retombe sur `10`. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | La lueur autour de la piste. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

**Événements :** `LowerValueChanged` et `UpperValueChanged` — déclenchés quand
la borne change (glisser, clic sur la piste, clavier ou code), avec l'ancienne
et la nouvelle valeur (bornée). `DragCompleted` (nouveau en v56) — déclenché **une fois,
quand une poignée est relâchée** après un glisser : `e.Thumb` (`RangeThumb.Lower` /
`RangeThumb.Upper`) dit quelle borne a été relâchée, `e.Canceled` si le
glisser a été annulé ; les valeurs finales sont dans `LowerValue` / `UpperValue`. L'événement
pour filtrer/enregistrer une fois à la fin du geste. Les clics sur la piste et le
clavier ne le déclenchent pas (écoutez `LowerValueChanged` / `UpperValueChanged`
pour ceux-là), et `SilentUpdate` ne le supprime jamais. Voir aussi le tableau « Événements ».

**Pas de `Watermark` (exprès, RA4.5.a)** : il n'y a aucun texte à saisir.
**Pas de `TrackHeight`** : la piste reste à 6 px comme le `SliderCustom`
(exprès, même silhouette). **`ValueTooltip`** (bulle de valeur) — comme `SliderCustom` : une bulle au-dessus de chaque poignée pendant le glisser, `ValueTooltipFormat` pour le format, `ValueTooltipBackground` / `ValueTooltipForeground` pour ses couleurs ; `ValueTooltipCombined` affiche une seule bulle « 20 – 80 » au lieu de deux. **Pas de `Background`
blanc défini** (comme le `SliderCustom`) : le fond reste transparent, la partie
visible est la piste.

**Clavier** (en plus de la souris) : les deux poignées sont des arrêts de tabulation depuis la v59 — Tab atteint la poignée basse, puis la haute, et la poignée focalisée devient l'active (un halo de focus montre laquelle). Flèches droite / haut = +`SmallChange`
(1 par défaut), flèches gauche / bas = −`SmallChange`, PgUp / PgDn =
±`LargeChange` (10 par défaut), Début / Fin = bornes — sur la poignée active,
c'est-à-dire la focalisée, ou la dernière glissée ou cliquée (celle du bas par défaut). Les clics sur la piste et les glissers focalisent la poignée qu'ils déplacent. Bloqué quand `IsEnabled` est false. En flux de droite à gauche, le rendu, les clics, les glissers et les touches fléchées se reflètent tous ensemble (la valeur croît de droite à gauche, comme le `Slider` natif).

```xml
<RangeSliderCustom LowerValue="20" UpperValue="80" />
<RangeSliderCustom Minimum="0" Maximum="500" LowerValue="20" UpperValue="80" />
<RangeSliderCustom Minimum="0" Maximum="120" LowerValue="18" UpperValue="65" />
<RangeSliderCustom LowerValue="20" UpperValue="80" SmallChange="5" LargeChange="25" />
<RangeSliderCustom LowerValue="20" UpperValue="80" FillBrush="Orange" TrackBrush="DarkBlue" ThumbBrush="Red" LowerValueChanged="MonSlider_LowerValueChanged" UpperValueChanged="MonSlider_UpperValueChanged" />
```

```csharp
// In code: read or set the range.
double bas = monSlider.LowerValue;
double haut = monSlider.UpperValue;
monSlider.LowerValue = 10;
monSlider.UpperValue = 90;

// React when the user moves a thumb.
private void MonSlider_LowerValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
{
    txtResultat.Text = "Plage : " + e.NewValue + " – " + monSlider.UpperValue;
}
```

---

[ScrollViewerCustom](ScrollViewerCustom.md) · [Tous les contrôles](README.md) · [PaginationCustom](PaginationCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
