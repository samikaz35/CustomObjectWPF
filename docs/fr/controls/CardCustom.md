**[English](../../controls/CardCustom.md)** · Français

## CardCustom

Une carte : un panneau avec un titre optionnel et n'importe quel contenu (texte, image, bouton, liste...). Utile pour structurer des sections.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Title` | `string` | `""` (aucun titre) | Le titre de la carte. Vide = aucun titre affiché. |
| `TitleForeground` | `Brush` | Noir | La couleur du titre. |
| `TitleFontSize` | `double` | `14` | La taille du titre. |
| `TitleFontWeight` | `FontWeight` | `SemiBold` | La graisse du titre (`Normal`, `SemiBold`, `Bold`...). |
| `HeaderBackground` | `Brush` | `null` (aucune bande) | La couleur de la bande derrière le titre. `null` = aucune bande, le titre repose sur le fond de la carte. La bande suit les coins arrondis de la carte (`CornerRadius`). |
| `CornerRadius` | `CornerRadius` | `0` (carré) | Les coins arrondis de la carte. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | L'effet Neon. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<custom:CardCustom Title="Settings" CornerRadius="10" Width="320">
    <StackPanel>
        <TextBlock Text="Card content..." />
        <custom:ButtonCustom Content="Save" />
    </StackPanel>
</custom:CardCustom>
```

---

[ToggleSwitchCustom](ToggleSwitchCustom.md) · [Tous les contrôles](README.md) · [SliderCustom](SliderCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
