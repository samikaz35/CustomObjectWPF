**[English](../../controls/ExpanderCustom.md)** · Français

# ExpanderCustom

Une section repliable : un en-tête cliquable (titre + flèche ▸ / ▾) et un contenu qui se déplie / se replie. Pour les réglages, les détails, les sections avancées.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Header` | `object` | `null` | Le titre de l'en-tête (texte ou contenu). |
| `HeaderTemplate` / `HeaderTemplateSelector` / `HeaderStringFormat` | `DataTemplate` / `DataTemplateSelector` / `string` | `null` | Modèle, sélecteur et format de chaîne pour un `Header` non textuel (parité native `HeaderedContentControl`, tranché le 2026-12-06). |
| `HeaderBackground` | `Brush` | `null` (transparent) | La couleur de la bande d'en-tête. |
| `HeaderForeground` | `Brush` | `null` | La couleur du texte de l'en-tête. |
| `HeaderHoverBackground` | `Brush` | `null` (= voile gris pâle) | La couleur de la bande d'en-tête pendant que la souris la survole (nouveau en v56). `null` conserve l'ancien voile pâle — l'apparence par défaut ne change pas ; une couleur définie remplace le voile exactement. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`, puis `HeaderForeground`) | La couleur de bordure de focus clavier de l'en-tête (nouveau en v56). L'en-tête peut maintenant recevoir le focus : Tab l'atteint, Entrée/Espace déplie/replie comme l'`Expander` WPF, et l'anneau de focus s'affiche pour le focus clavier seulement (pas au clic de souris). |
| `HeaderFontSize` | `double` | `14` | La taille du texte de l'en-tête. |
| `HeaderFontWeight` | `FontWeight` | `SemiBold` | La graisse du texte de l'en-tête. |
| `IsExpanded` | `bool` | `False` | Déplié ou replié (liable, dans les deux sens). À lire et à changer en code. |
| `ExpandDirection` | `ExpandDirection` | `Down` | La direction de déploiement : `Down` (le contenu s'ouvre sous l'en-tête) ou `Up` (au-dessus). |
| `ArrowColor` | `Brush` | `null` | La couleur de la flèche (▸ / ▾ / ▴). |
| `ContentPadding` | `Thickness` | `0,8,0,0` | La marge autour du contenu déplié. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis de la section. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | L'effet Neon. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<ExpanderCustom Header="Détails" IsExpanded="True">
    <TextBlock Text="The hidden content." />
</ExpanderCustom>
```

---

[TabControlCustom](TabControlCustom.md) · [Tous les contrôles](README.md) · [RatingCustom](RatingCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
