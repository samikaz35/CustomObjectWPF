**[English](../../controls/CheckBoxCustom.md)** · Français

# CheckBoxCustom

Une case à cocher. Le crochet s'adapte automatiquement à la taille de la case.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `IsChecked` | `bool?` | `False` | Cochée ou non (propriété WPF de base, liable). Le troisième état (`null`, indéterminé) affiche un carré plein dans la case (depuis v59, comme le `CheckBox` natif) au lieu d'avoir l'air décoché ; mettez `IsThreeState="True"` pour laisser les clics passer par cet état. |
| `CheckColor` | `Brush` | Noir | La couleur du crochet (et du remplissage du carré indéterminé). |
| `BoxSize` | `double` | `14` | La taille de la case (côté, en px). |
| `BoxSpacing` | `double` | `5` | L'espacement entre la case et l'étiquette. |
| `BorderHover` | `Brush` | Bleu `#FF2997DE` | La couleur de bordure de la case au survol. |
| `CornerRadius` | `CornerRadius` | `3` | Les coins arrondis de la case. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | L'effet Neon. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<CheckBoxCustom Content="Remember me" IsChecked="True" CheckColor="Green" />
<CheckBoxCustom Content="Big box" BoxSize="28" BoxSpacing="20" />
```

---

[ButtonCustom](ButtonCustom.md) · [Tous les contrôles](README.md) · [ToggleSwitchCustom](ToggleSwitchCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
