**[English](../../controls/RadioButtonCustom.md)** · Français

# RadioButtonCustom

Un bouton radio : un cercle + une étiquette. Un seul choix possible dans un groupe : les radios partageant le même `GroupName` (propriété héritée de `RadioButton`) se décochent les uns les autres.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `GroupName` | `string` | `""` | Le nom du groupe (propriété WPF de base). Les radios du même groupe s'excluent les uns les autres. |
| `IsChecked` | `bool?` | `False` | Coché ou non (propriété WPF de base, liable). L'état indéterminé (`null`) affiche le point central, exactement comme le `RadioButton` natif (depuis la v59) — indéterminé et coché se ressemblent donc, comme dans WPF de base. |
| `CheckColor` | `Brush` | noir | La couleur du point au centre du cercle quand coché. |
| `BoxSize` | `double` | `16` | La taille du cercle, en px. Le point central grandit avec elle (la moitié de `BoxSize` : 8 px pour 16, 12 px pour 24). |
| `BoxSpacing` | `double` | `5` | L'espace entre le cercle et le texte, en px. |
| `BorderHover` | `Brush` | `#FF2997DE` | La couleur de bordure du cercle au survol. |
| `HoverBackground` | `Brush` | `null` (= `Background`) | Le fond du cercle au survol. `null` = le cercle garde son `Background`. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<RadioButtonCustom Content="Petit" GroupName="Size" IsChecked="True" />
<RadioButtonCustom Content="Moyen" GroupName="Size" />
<RadioButtonCustom Content="Grand" GroupName="Size" />
```

---

[ComboBoxCustom](ComboBoxCustom.md) · [Tous les contrôles](README.md) · [ProgressBarCustom](ProgressBarCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
