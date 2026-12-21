**[English](../../controls/NumericUpDownCustom.md)** · Français

# NumericUpDownCustom

Un nombre avec boutons +/−, molette de souris et flèches. Maintenir un bouton = répétition. Un nombre invalide = retour à la dernière valeur.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | La valeur actuelle (liable, TwoWay par défaut depuis la v56 — boutons, molette, flèches et saisie atteignent tous votre source sans `Mode=TwoWay`). Contrainte entre `Minimum` et `Maximum` à la manière de RangeBase : la liaison survit au bornage, et les valeurs négatives restent possibles quand `Minimum` les permet. Les séparateurs de milliers saisis sont acceptés à la validation depuis la v57 (`"1,000"` en en-US, `"1 000"` en fr-FR). |
| `Minimum` | `double` | `0` | La borne inférieure. |
| `Maximum` | `double` | `100` | La borne supérieure. |
| `Increment` | `double` | `1` | Le pas (+/−, molette, flèches). |
| `Format` | `string` | `null` (= nombre brut) | Le format d'affichage : `"0.00"` (2 décimales), `"C2"` (prix), `"0' %'"` (pourcentage). Affichage seulement : en saisie, vous tapez le nombre brut. Un format invalide ne fait plus planter le premier affichage (v57) : le nombre brut est affiché à la place. |
| `Symbols` | `StepSymbols` | `Triangles` | Les symboles des boutons +/−, comme `Visibility` dans WPF : des options prédéfinies, pas du texte libre. `Triangles` = `"▲"` / `"▼"` (défaut), `PlusMinus` = `"+"` / `"-"`, `Chevrons` = `"˄"` / `"˅"`, `Arrows` = `"↑"` / `"↓"`. |
| `Prefix` | `string` | `null` (rien) | Texte affiché **avant** le nombre (par ex. : `"$"`, `"≈"`). Affichage seulement : en saisie, vous tapez juste le nombre. |
| `Suffix` | `string` | `null` (rien) | Texte affiché **après** le nombre (par ex. : `"kg"`, `"%"`, `"€"`). Affichage seulement : en saisie, vous tapez juste le nombre. |
| `ShowUpDownButtons` | `bool` | `True` | Les boutons + / − sont-ils visibles ? `False` = juste le champ (molette et clavier seulement). |
| `IsMouseWheelEnabled` | `bool` | `True` | La molette change-t-elle la valeur ? `False` = la molette est ignorée (elle fait défiler la page au lieu du nombre). |
| `ShowButtonsOnHover` | `bool` | `False` | Les boutons + / − n'apparaissent que quand la souris survole le champ (et disparaissent quand elle le quitte). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de bordure quand le champ a le focus. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<NumericUpDownCustom Value="5" Minimum="0" Maximum="20" />
<NumericUpDownCustom Value="9.99" Minimum="0" Maximum="100" Increment="0.5" Format="C2" />
<NumericUpDownCustom Value="50" Minimum="0" Maximum="100" Increment="5" Format="0' %'" />
<NumericUpDownCustom Value="25" Minimum="0" Maximum="120" />
<NumericUpDownCustom Value="5" Symbols="PlusMinus" />
<NumericUpDownCustom Value="5" Symbols="Chevrons" />
```

---

[SearchBoxCustom](SearchBoxCustom.md) · [Tous les contrôles](README.md) · [ComboBoxCustom](ComboBoxCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
