**[English](../../controls/ToastCustom.md)** · Français

# ToastCustom

Un petit message dans un coin de fenêtre : un titre, un texte, un X pour le fermer. Il reste
affiché jusqu'au X, ou il disparaît tout seul après un moment (`Duration`) — avec une barre
qui se vide en option (`ShowProgressBar`). Un clic dessus le ferme (événement `Click`). On le met dans
le `Grid` racine de la fenêtre : il s'aligne tout seul dans le coin choisi (`Position`). Avec `Host`, il s'aligne dans le coin `Position` de n'importe quel conteneur choisi à la place, comme si ce conteneur était la fenêtre.

**Utilisation de base** : on définit `Title` et `Message`, puis on ouvre avec `IsOpen = true`
(en XAML ou en code). Pour une confirmation qui disparaît toute seule, définissez `Duration = 4` ;
pour une erreur qui doit rester, laissez `Duration = 0`.

| Propriété | Type | Défaut | Rôle |
|---|---|---|---|
| `Title` | `string` | `""` (vide) | Le titre du toast (gras, en haut). Ligne cachée tant qu'il n'y a pas de titre. |
| `Message` | `string` | `""` (vide) | Le texte du toast (sous le titre, retour à la ligne automatique). Ligne cachée tant qu'il n'y a pas de texte. |
| `IsOpen` | `bool` | `False` | True = le toast est montré, false = caché. Le mettre à false le ferme (et déclenche `Closed`). TwoWay par défaut depuis la v56 : un `IsOpen` lié reçoit la fermeture (X, clic, fin de `Duration`) sans `Mode=TwoWay` — les fermetures passent par `SetCurrentValue`, donc la liaison survit. |
| `Type` | `ToastType` | `Info` | Le genre de message (nouveau en v56) : `Info` (ardoise foncée `#FF37474F`, texte blanc), `Success` (vert), `Warning` (orange), `Error` (rouge). `Type` pilote les couleurs **par défaut** — fond, texte et bordure — seulement tant que votre application n'a pas défini ses propres pinceaux : un `Background` / `Foreground` / `BorderBrush` défini en XAML, code, liaison ou `Style` gagne toujours, et changer `Type` ne l'écrase jamais (si vous effacez plus tard votre pinceau, `Type` reprend la main). Les contrastes texte/fond sont ≥ 4.5:1 (WCAG) pour les quatre types, lisibles sur fenêtres claires et foncées. **Changement d'apparence par défaut** : un toast sans pinceau défini est maintenant `Info` foncé, là où la v55 montrait du blanc — définissez `Background`/`Foreground` explicitement pour garder l'ancien look. |
| `Duration` | `double` | `0` | Durée d'affichage en secondes. 0 = reste affiché jusqu'au X. Une valeur négative est ramenée à 0. Changer `Duration` pendant que le toast est ouvert redémarre le compte à rebours. |
| `ShowProgressBar` | `bool` | `True` | Montre la barre qui se vide pendant `Duration`. Elle n'apparaît que si une durée est définie (`Duration > 0`) et que le toast est ouvert. Une fois vide, le toast disparaît. |
| `Position` | `ToastPosition` | `BottomLeft` | Le coin : `BottomLeft` (bas-gauche), `BottomRight`, `TopLeft`, `TopRight`. Le contrôle s'aligne lui-même (+ marge de 16 px au bord). Définissez `Margin` pour un autre écart : elle devient la marge du coin, restaurée à chaque ouverture. Pendant que le toast est fermé, sa `Margin` effective est 0 (un toast fermé ne réserve aucun espace, marges incluses), donc lire `Margin` après la fermeture retourne 0 — votre marge est gardée et réappliquée à l'ouverture (`IsOpen`, `Show`, ou réouverture après `Duration`). Une `Margin` définie pendant qu'il est fermé, y compris 0 ou via une liaison, est adoptée comme nouvelle marge du coin. |
| `Host` | `FrameworkElement` | `null` | Le conteneur dont le toast devient un « enfant » : le toast se montre dans le coin `Position` DE CE CONTENEUR, comme si c'était la fenêtre. Sans `Host`, le toast se montre dans le coin de son parent direct — mettez-le dans le `Grid` racine de la fenêtre pour l'avoir sur les bords de l'écran. Le toast garde sa place dans la mise en page : déclarez-le comme enfant direct d'un `Grid`. |
| `ShowCloseButton` | `bool` | `True` | Montre le bouton X. False : aucun X, le toast ne se ferme qu'en cliquant dessus, à la fin de `Duration`, ou en code. |
| `TitleForeground` | `Brush` | `null` = `Foreground` | La couleur du titre. |
| `MessageForeground` | `Brush` | `null` = `Foreground` | La couleur du texte. |
| `Background` | `Brush` | piloté par `Type` (foncé pour `Info`) | Le fond du toast (hérité de `Control`). Tant qu'il n'est pas défini, `Type` le fournit (voir `Type`) ; le définir — XAML, code, liaison ou `Style` — le rend vôtre. |
| `CornerRadius` | `CornerRadius` | `8` | L'arrondi des coins. 0 = coins nets. |
| `BorderBrush` / `BorderThickness` | `Brush` / `Thickness` | `#FFABADB3` / `1` | Le contour du toast (hérité de `Control`). |
| `ProgressBarBrush` | `Brush` | `null` = `Foreground` | La couleur de la barre qui se vide. La piste se définit avec `ProgressTrackBrush`. |
| `ProgressBarHeight` | `double` | `4` | La hauteur de la barre qui se vide, en px. |
| `ProgressTrackBrush` | `Brush` | `null` (= gris clair `#FFE5E5E5`) | Le fond de la piste de la barre qui se vide (le fond derrière le remplissage). |
| `ProgressBarCornerRadius` | `CornerRadius` | `2` | Les coins arrondis de la barre qui se vide (piste + remplissage). `0` = coins nets. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | Le halo autour du toast. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

| Événement | Se déclenche quand... |
|---|---|
| `Click` | On **clique sur le toast** (n'importe où sauf sur le X). Le clic ferme le toast juste après. Le X ferme sans déclencher `Click`. |
| `Closed` | Le toast **disparaît** (clic dessus, clic sur le X, fin de `Duration`, ou `IsOpen` mis à false en code). |

**Pas de propriété `Opacity` (exprès, RA4.1)** : c'est la propriété héritée `Opacity` de
`UIElement` (0 = invisible, 1 = opaque) — elle marche déjà, pas besoin de la refaire.
**Pas de `Watermark` (RA4.5.a)** : il n'y a pas de texte à taper. **Pas de
`FocusedBorderBrush`** : ce n'est pas un champ de saisie, il ne prend pas le focus. **Pas de
`HoverBackground` / `PressedBackground`** : le clic ferme le toast, il n'y a pas d'état survol /
appuyé à colorer. **`Foreground` noir défini avec `SetValue` (RA5.4)** : un attribut XAML prend
le dessus, mais un `Setter` de `Style` ne peut pas le remplacer — comme les autres contrôles de la librairie.
**`Position` définit aussi `Margin` (16 px)** : pour un autre écart au bord, définissez
`Margin` après `Position` dans le XAML. **Largeur** : `MinWidth` 240 / `MaxWidth` 400 par défaut
(`SetCurrentValue`, un `Width` en XAML prend le dessus).

```xml
<ToastCustom Title="Fichier enregistré" Message="Ton document est enregistré." Duration="4" IsOpen="True" />
<ToastCustom Title="Error" Message="Could not open the file." Duration="0" Background="#FFFDE8E8" TitleForeground="Red" IsOpen="True" />
<ToastCustom Title="Reminder" Message="Top right." Position="TopRight" Duration="8" IsOpen="True" />
```

**Montrer un toast en une ligne** (nouveau en v56) — aucun `ToastCustom` à déclarer en XAML : `Show` crée le toast, l'ajoute au `Panel` le plus proche au-dessus de `host` (le `Grid` racine de la fenêtre idéalement), le montre dans le coin bas-gauche de `host`, et le retire de l'arbre visuel quand il se ferme :

```csharp
ToastCustom.Show(this, "File saved.", ToastType.Success);
ToastCustom.Show(maCarte, "Warning", "Check the Name field.", ToastType.Warning, 6);
```

La durée par défaut est de 4 secondes (`0` = reste jusqu'au X ou un clic). Depuis la v57, plusieurs appels `Show` dans le même coin **s'empilent automatiquement** (écart de 8 px, le plus récent au coin) ; quand un se ferme, les autres redescendent. L'empilement est par coin (`Position`). Si aucun `Panel` n'est trouvé au-dessus de `host` (pas encore dans l'arbre visuel, ou `null`), `Show` ne fait rien — aucune exception : un message de confirmation ne doit pas planter l'application. Il peut être appelé depuis n'importe quel thread (l'appel est transféré au thread UI).

```csharp
// In code: open / close.
monToast.IsOpen = true;
monToast.IsOpen = false;

// React to the click (the toast already closed when the handler runs).
private void MonToast_Click(object sender, RoutedEventArgs e)
{
    // E.g.: reopen the concerned page.
}

// React to the disappearance (click, X, end of Duration, or IsOpen = false in code).
private void MonToast_Closed(object sender, RoutedEventArgs e)
{
    // E.g.: chain another toast.
}
```

---

[TagBoxCustom](TagBoxCustom.md) · [Tous les contrôles](README.md) · [AutoCompleteBoxCustom](AutoCompleteBoxCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
