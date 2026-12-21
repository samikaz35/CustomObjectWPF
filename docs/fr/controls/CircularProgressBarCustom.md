**[English](../../controls/CircularProgressBarCustom.md)** · Français

# CircularProgressBarCustom

Un anneau de progression : une piste circulaire + un arc de remplissage + un pourcentage optionnel au centre. Pour les téléchargements, les chargements, les objectifs — quand une barre ne suffit pas et que vous voulez un indicateur rond.

**Usage de base** : vous définissez `Maximum` (la valeur qui vaut 100 %, p. ex. : la taille totale du fichier) puis vous mettez à jour `Value` en code (`myRing.Value = 75;`) — l'arc se remplit tout seul. Pour un téléchargement : `Maximum` = la taille totale en octets, `Value` = les octets reçus. `Value` est liable dans les deux sens (TwoWay par défaut) : un `Slider` peut piloter l'anneau par liaison, ou par `ValueChanged` en code-behind.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | La valeur actuelle (liable, TwoWay). Contrainte entre `Minimum` et `Maximum` depuis v57 (NaN devient `Minimum`), comme `ProgressBarCustom` : la valeur relue est la valeur effective. |
| `Minimum` | `double` | `0` | La borne inférieure. |
| `Maximum` | `double` | `100` | La borne supérieure (la valeur qui vaut 100 %). Si `Maximum` = `Minimum`, l'anneau est vide (aucune division par zéro). |
| `TrackBrush` | `Brush` | `#FF555555` → gris `#FF555555` | La couleur de la piste (le cercle de fond). |
| `FillBrush` | `Brush` | `#FF00D1FF` → cyan `#FF00D1FF` | La couleur de l'arc de remplissage. |
| `RingThickness` | `double` | `8` | L'épaisseur de l'anneau, en px. |
| `StartAngle` | `double` | `-90` (en haut) | L'angle de départ de l'arc, en degrés, dans le sens horaire. `0` = droite, `90` = bas. |
| `ShowPercentage` | `bool` | `True` | Affiche le pourcentage au centre de l'anneau (arrondi à l'entier : « 42 % »). |
| `IsIndeterminate` | `bool` | `False` | Mode chargement : un arc qui tourne, aucun % (la `Value` est ignorée). Pour un chargement dont la durée est inconnue. Même animation que `ButtonCustom.IsLoading` (refaite en v34, l'ancien Storyboard ne tournait pas). |
| `PercentageForeground` | `Brush` | `null` | La couleur du texte du pourcentage. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | L'effet Neon (sur la piste, le texte reste net). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

**Taille** : 120x120 par défaut. L'anneau s'adapte à la taille du contrôle — définissez `Width` / `Height` en XAML pour la changer (propriétés WPF de base). Le texte du centre suit `FontSize` (hérité) : pour un grand anneau, mettez `FontSize="24"` par exemple.

**Aucun `CornerRadius`** : un anneau n'a pas de coins — la propriété n'existe pas sur ce contrôle, exprès (note dans le `.cs`, RA4.5.a). **Aucun `Watermark`** non plus : un texte d'aide n'a aucun sens sur un indicateur de progression (RA4.5).

```xml
<CircularProgressBarCustom Value="42" Maximum="100" ShowPercentage="True" />
<CircularProgressBarCustom Value="30" Maximum="50" FillBrush="Green" TrackBrush="#FFDDDDDD" RingThickness="16" />
<CircularProgressBarCustom Value="75" ShowPercentage="False" Width="180" Height="180" FontSize="24" />
```

---

[ProgressBarCustom](ProgressBarCustom.md) · [Tous les contrôles](README.md) · [DatePickerCustom](DatePickerCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
