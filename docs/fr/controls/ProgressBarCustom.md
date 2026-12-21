**[English](../../controls/ProgressBarCustom.md)** · Français

# ProgressBarCustom

Une barre de progression : une piste + un remplissage + un pourcentage centré optionnel. Pour les téléchargements, les chargements, les objectifs.

**Utilisation de base** : vous définissez `Maximum` (la valeur qui vaut 100 %, par ex. : la taille totale du fichier) puis vous mettez `Value` à jour en code (`myBar.Value = 75;`) — la barre se remplit toute seule. Pour un téléchargement : `Maximum` = la taille totale en octets, `Value` = les octets reçus.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | La valeur actuelle (liable, TwoWay par défaut depuis la v56 — ce contrôle est un `Control`, pas un `RangeBase`, donc l'indicateur a dû être ajouté explicitement). La valeur est **contrainte** entre `Minimum` et `Maximum` depuis la v57 (NaN devient `Minimum`) : relire `Value` donne la valeur effective — définissez 150 avec `Maximum` 100 et vous lisez 100 — et une source TwoWay reçoit aussi la valeur effective. |
| `Minimum` | `double` | `0` | La borne inférieure. |
| `Maximum` | `double` | `100` | La borne supérieure (la valeur qui vaut 100 %). Si `Maximum` = `Minimum`, la barre est vide. |
| `TrackBrush` | `Brush` | `#FF555555` | La couleur de la piste (le fond). |
| `FillBrush` | `Brush` | cyan `#FF00D1FF` | La couleur du remplissage. |
| `CornerRadius` | `CornerRadius` | `6` (rectangle, coins légèrement arrondis) | Les coins arrondis de la barre (piste + remplissage). `0` = rectangle net, `1000` = pilule (l'ancien défaut). |
| `ShowPercentage` | `bool` | `False` | Affiche le pourcentage au centre de la barre (arrondi à l'entier : « 42 % »). |
| `IsIndeterminate` | `bool` | `False` | Mode chargement (nouveau en v56, de retour de la v32 — il avait été retiré en v38) : un bloc animé glisse d'avant en arrière le long de la piste, pas de % (`Value` est ignorée visuellement). Pour un chargement dont la durée est inconnue. Même nom et même comportement que `CircularProgressBarCustom.IsIndeterminate` et le `ProgressBar` de WPF. L'animation s'arrête quand le contrôle est déchargé. |
| `PercentageForeground` | `Brush` | noir | La couleur du texte du pourcentage. |
| `BarHeight` | `double` | `18` | La hauteur de la barre, en px. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<ProgressBarCustom Value="42" Maximum="100" ShowPercentage="True" Width="300" />
<ProgressBarCustom Value="30" Maximum="50" FillBrush="Green" TrackBrush="#FFDDDDDD" />
```

---

[RadioButtonCustom](RadioButtonCustom.md) · [Tous les contrôles](README.md) · [CircularProgressBarCustom](CircularProgressBarCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
