**[English](../../controls/TextBoxCustom.md)** · Français

# TextBoxCustom

Un champ de texte classique (c'est un vrai `TextBox` WPF, avec `Text`, `MaxLength`, `IsReadOnly`...), plus :

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus. |
| `Watermark` | `string` | `""` (aucune aide) | Le texte d'aide quand le champ est vide. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `ShowClearButton` | `bool` | `False` | Montre un X à droite du champ pour tout effacer d'un coup. False par défaut (il faut l'activer, comme Neon). Le X n'apparaît que quand le champ n'est pas vide. |
| `ClearIcon` | `ImageSource` | X (intégré) | L'image du X (à la place de celle intégrée). |
| `ClearIconColor` | `Brush` | `null` (noir d'origine) | La couleur du X (il est reteinté pixel par pixel). |
| `ClearIconHoverColor` | `Brush` | `null` | La couleur du X au survol. |
| `ClearIconHoverBackground` | `Brush` | `null` (= gris clair) | Le fond derrière le X quand la souris est dessus. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | Le halo. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |
| `InputMask` | `string` | `null` (aucun masque) | Le masque de saisie (regex) : le texte doit correspondre au motif en entier (par ex. téléphone `\d{3}-\d{3}-\d{4}`, code postal `[A-Za-z]\d[A-Za-z] \d[A-Za-z]\d`). La frappe n'est jamais bloquée, seulement validée. Depuis la v57, le motif roule avec un délai maximal de 100 ms (un motif pathologique comme `(a+)+$` marque le texte invalide au lieu de geler l'UI) et doit correspondre strictement du début à la fin (`\A…\z` : un saut de ligne final ne passe plus en douce). Le même durcissement s'applique au `CustomRegex` des mots de passe. |
| `IsValid` | `bool` | `True` | True quand le texte correspond au masque (ou quand il n'y a aucun masque). **Lecture seule** : calculé à chaque changement de texte et au chargement. Un champ vide est toujours valide. |
| `ErrorMessage` | `string` | `null` (= « Invalid format ») | Le message montré sous le champ quand le texte est invalide. Si le masque est mal formé, le message est « Invalid mask ». |
| `ErrorBorderBrush` | `Brush` | `null` (= rouge) | La couleur de la bordure quand le texte est invalide. |
| `ErrorBorderThickness` | `Thickness?` | `null` (= `BorderThickness`) | L'épaisseur de la bordure quand le texte est invalide. `null` = le `BorderThickness` du champ : la bordure change de couleur, pas d'épaisseur. Le champ ne change pas de taille. |
| `ErrorForeground` | `Brush` | `null` (= rouge) | La couleur du message d'erreur sous le champ. |
| `ShowErrorMessage` | `bool` | `True` | Montre le message sous le champ ou non. False = la bordure devient quand même rouge, mais aucun message. |

```xml
<TextBoxCustom Text="Bonjour" Watermark="Tape ton nom..." CornerRadius="20" />
<TextBoxCustom Watermark="Ex. : jean@email.com" WatermarkColor="DarkBlue" MaxLength="10" />
```

---

[ListBoxCustom](ListBoxCustom.md) · [Tous les contrôles](README.md) · [PasswordBoxCustom](PasswordBoxCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
