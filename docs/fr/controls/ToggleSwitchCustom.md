**[English](../../controls/ToggleSwitchCustom.md)** · Français

# ToggleSwitchCustom

Un interrupteur marche/arrêt. Le curseur glisse d'un côté à l'autre.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `IsChecked` | `bool?` | `False` | Marche ou arrêt (propriété WPF de base, liable). |
| `InvertOnOff` | `bool` | `False` | Fait pivoter tout l'interrupteur de 180° sans changer `IsChecked` (refait en v58 — avant, il échangeait les apparences) : le côté ON garde sa couleur, ses images et son contenu, mais le curseur va à gauche et l'étiquette/le Badge se déplacent à gauche aussi, texte à l'endroit. `IsChecked`, les événements et la liaison sont intacts. |
| `OnBrush` | `Brush` | Cyan `#FF00D1FF` | La couleur de la piste quand c'est en marche. |
| `OffBrush` | `Brush` | Gris foncé `#FF555555` | La couleur de la piste quand c'est à l'arrêt. |
| `ThumbBrush` | `Brush` | Blanc | La couleur du curseur (le cercle). |
| `OnTrackImage` | `ImageSource` | `null` (= `OnBrush`) | L'image de la piste quand c'est en marche (remplace la couleur). |
| `OffTrackImage` | `ImageSource` | `null` (= `OffBrush`) | L'image de la piste quand c'est à l'arrêt. |
| `OnThumbImage` | `ImageSource` | `null` (= `ThumbBrush`) | L'image du curseur quand c'est en marche. |
| `OffThumbImage` | `ImageSource` | `null` (= `ThumbBrush`) | L'image du curseur quand c'est à l'arrêt. |
| `OnContent` | `object` | `null` (= `Content`) | Le texte à droite quand c'est en marche (par ex. : « On »). |
| `OffContent` | `object` | `null` (= `Content`) | Le texte à droite quand c'est à l'arrêt (par ex. : « Off »). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | Le halo. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<ToggleSwitchCustom IsChecked="True" OnBrush="Green" OffBrush="Red" ThumbBrush="Yellow" />
```

**Images jour / nuit** (jour à l'arrêt, nuit en marche) : les 4 images ensemble. L'image de la piste est découpée par la forme pilule, celle du curseur par le cercle.

```xml
<ToggleSwitchCustom OffTrackImage="Images/jour.png" OnTrackImage="Images/nuit.png" OffThumbImage="Images/soleil.png" OnThumbImage="Images/lune.png" />
```

On peut n'en définir qu'une partie : juste les images de la piste (le curseur reste blanc), ou juste celles du curseur (la piste garde ses couleurs). Une image `null` = la couleur pour cet état.

---

[CheckBoxCustom](CheckBoxCustom.md) · [Tous les contrôles](README.md) · [CardCustom](CardCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
