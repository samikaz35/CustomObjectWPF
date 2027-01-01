**[English](../../controls/PasswordRevealCustom.md)** · Français

# PasswordRevealCustom

La fusion des deux : un mot de passe + un bouton œil pour révéler le texte. Les deux champs (masqué et visible) partagent les mêmes propriétés visuelles, donc **le champ ne change pas d'aspect quand vous basculez**.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Password` | `string` | `""` | Le mot de passe. **Non liable** (v59, comme le `PasswordBox` natif) : lecture/écriture en code seulement, jamais `null`. Le champ texte interne ne contient le texte en clair que pendant la révélation — le masquage (et `Clear()`) efface son texte et son historique d'annulation. |
| `SecurePassword` | `SecureString` | — | Une copie défensive du mot de passe (propriété en lecture seule), même contrat que `PasswordBoxCustom`. |
| `Clear()` | méthode | — | Vide les deux champs internes (historique d'annulation inclus). Ne déclenche `PasswordChanged` que si le champ n'était pas déjà vide. |
| `IsPasswordRevealed` | `bool` | `False` | L'interrupteur : `True` = texte visible, `False` = masqué. Lecture et modification en code (`get`/`set`) ; TwoWay par défaut depuis la v56, donc une case « afficher le mot de passe » liée reste synchronisée avec l'œil. |
| `RevealOnHover` | `bool` | `False` | Le mot de passe se révèle pendant que la souris survole le champ (sans clic). Quand `True`, l'œil disparaît (il est inutile). La révélation au survol écrit via `SetCurrentValue` (correctif v56) : elle met à jour une source liée en TwoWay au lieu de détruire la liaison. |
| `ShowPasswordStrength` | `bool` | `False` | Affiche 4 segments sous le champ : la force du mot de passe. False par défaut (il faut l'activer, comme Neon). La force est aussi lisible en code : `Strength` (énumération `PasswordStrength` : `Weak` / `Fair` / `Good` / `Strong`) — par ex. : `if (password.Strength >= PasswordStrength.Good)` pour vérifier votre norme. Depuis la v57, la force compte les lettres Unicode (les lettres accentuées sont des lettres — `É` est une majuscule) et un emoji compte comme un caractère. |
| `PasswordChar` | `char` | `●` | Le caractère affiché à la place des lettres. |
| `MaxLength` | `int` | `0` (= illimité) | La longueur maximale. |
| `RevealImage` | `ImageSource` | œil ouvert (intégré) | L'image de l'œil quand le texte est visible. |
| `HideImage` | `ImageSource` | œil fermé (intégré) | L'image de l'œil quand le texte est masqué. |
| `EyeColor` | `Brush` | `null` (noir d'origine) | La couleur de l'œil (elle est reteintée pixel par pixel). |
| `EyeHoverColor` | `Brush` | `null` | La couleur de l'œil au survol (gagne sur `EyeColor`, fonctionne même sans `EyeColor`). |
| `EyeWidth` | `double` | `45` | La largeur du bouton œil. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de bordure quand le champ a le focus. |
| `Watermark` | `string` | `""` (aucune aide) | Le texte d'aide quand le champ est vide. |
| `WatermarkColor` | `Brush` | gris `#FF808080` | La couleur du texte d'aide. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `AllowCopyWhenRevealed` | `bool` | `False` | Le mode révélé bloque copie/coupe/glisser/menu contextuel par défaut ; `True` autorise la copie du clair (v0.2.11). Undo/redo restent coupés et le champ se remasque à la perte de focus, désactivation, masquage et déchargement. |
| `AllowAutomationReveal` | `bool` | `False` | Le Toggle UIA ne peut pas révéler sans cet opt-in ; remasquer reste toujours permis (v0.2.11). |
| `AllowAutomationSetValue` | `bool` | `True` | SetValue UIA peut poser le mot de passe (parité native) ; `False` = opt-out (v0.2.11). |
| `ClearOnUnload` | `bool` | `False` | `True` vide aussi le mot de passe au déchargement (remasquage toujours) (v0.2.11). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<PasswordRevealCustom Password="secret" Watermark="Mot de passe" />
<PasswordRevealCustom Password="secret" IsPasswordRevealed="True" EyeColor="Red" EyeHoverColor="Orange" />
<PasswordRevealCustom Password="secret" RevealImage="Images/oeil-ouvert.png" HideImage="Images/oeil-ferme.png" />
```

**En code** (l'interrupteur) :

```csharp
// Read: is the password visible?
bool visible = pwd.IsPasswordRevealed;
// Change: show the password in plain text.
pwd.IsPasswordRevealed = true;
```

**Mode révélé et presse-papiers (v0.2.11, dur par défaut)** : pendant la révélation, copie/coupe/glisser-déposer et menu contextuel sont **bloqués** sauf si vous posez `AllowCopyWhenRevealed="True"` — révéler pour copier devient un opt-in explicite, et le clair copié peut survivre dans l'historique du presse-papiers (Win+V) et la synchro cloud. Undo/redo sont coupés, le peer interne n'expose jamais le clair à UIA, et le champ se remasque à la perte de focus, désactivation, masquage et déchargement.
---

[PasswordBoxCustom](PasswordBoxCustom.md) · [Tous les contrôles](README.md) · [SearchBoxCustom](SearchBoxCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
