**[English](../../controls/PasswordBoxCustom.md)** · Français

# PasswordBoxCustom

Un mot de passe classique. Dans WPF, `PasswordBox` est **scellé** (on ne peut pas en hériter), c'est donc un emballage (`Control`) autour d'un vrai `PasswordBox`. Depuis la v59, le contrat du mot de passe correspond exactement au natif : `Password` est une simple propriété CLR, **non liable** — il n'y a pas de `PasswordProperty`, donc une `Binding` dessus n'a aucun effet et le texte en clair ne voyage jamais dans une source de liaison. Lisez-le en code, réagissez à `PasswordChanged`, prenez une copie `SecurePassword` pour les vrais secrets, videz le champ avec `Clear()`. En interne, le mot de passe vit dans un `SecureString` ; les chaînes transitoires inévitables (le getter `Password`, le champ interne, la correspondance regex) sont documentées sur la propriété. `MaxLength` contraint seulement la saisie et le collage : un mot de passe plus long défini en code est conservé en entier (le précédent natif).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Password` | `string` | `""` | Le mot de passe. **Non liable** (v59, comme le `PasswordBox` natif) : lecture/écriture en code seulement, jamais `null` (définir `null` vide le champ). Définir la même valeur ne déclenche rien. |
| `SecurePassword` | `SecureString` | — | Une copie défensive du mot de passe (propriété en lecture seule) : chaque lecture renvoie une copie indépendante qui vous appartient (`using`/`Dispose`) ; la modifier ne touche jamais le contrôle. |
| `Clear()` | méthode | — | Vide le champ (champ interne inclus), comme `PasswordBox.Clear()`. Ne déclenche `PasswordChanged` que si le champ n'était pas déjà vide. |
| `PasswordChar` | `char` | `●` | Le caractère affiché à la place des lettres. |
| `MaxLength` | `int` | `0` (= illimité) | La longueur maximale. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de bordure quand le champ a le focus. |
| `Watermark` | `string` | `""` (aucune aide) | Le texte d'aide quand le champ est vide. |
| `WatermarkColor` | `Brush` | gris `#FF808080` | La couleur du texte d'aide. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `AllowAutomationSetValue` | `bool` | `True` | Le `ValuePattern.SetValue` UIA peut poser le mot de passe (parité native). `False` = opt-out : SetValue refusé, `IsReadOnly` UIA vrai (v0.2.11). |
| `ClearOnUnload` | `bool` | `False` | `True` vide le mot de passe au déchargement du contrôle (v0.2.11). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<PasswordBoxCustom Password="secret" Watermark="Mot de passe" />
<PasswordBoxCustom Password="1234" PasswordChar="*" MaxLength="4" Watermark="PIN code" />
```

**MVVM sans lier le mot de passe** — le patron standard de comportement attaché (la librairie ne fournit aucun aide qui retiendrait le texte en clair par défaut ; celui-ci vit dans votre application et transmet un `SecureString`) :

```csharp
public static class PasswordBehavior
{
    public static readonly DependencyProperty SecurePasswordProperty =
        DependencyProperty.RegisterAttached("SecurePassword", typeof(SecureString),
            typeof(PasswordBehavior), new PropertyMetadata(null, OnSecurePasswordChanged));

    public static SecureString GetSecurePassword(DependencyObject d) =>
        (SecureString)d.GetValue(SecurePasswordProperty);
    public static void SetSecurePassword(DependencyObject d, SecureString value) =>
        d.SetValue(SecurePasswordProperty, value);

    private static void OnSecurePasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The ViewModel pushes a SecureString in; keep this direction
        // one-way unless you really need pre-fill.
        if (d is PasswordBoxCustom pwd && e.NewValue is SecureString s)
            pwd.Password = new System.Net.NetworkCredential(string.Empty, s).Password;
    }
}
```

Branchez l'autre sens dans le code-behind (ou un déclencheur d'interaction) : sur `PasswordChanged`, poussez `pwd.SecurePassword` dans le ViewModel. Le texte en clair n'existe alors que là où votre code choisit de le matérialiser.

---

[TextBoxCustom](TextBoxCustom.md) · [Tous les contrôles](README.md) · [PasswordRevealCustom](PasswordRevealCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
