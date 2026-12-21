**[English](../../controls/RatingCustom.md)** · Français

# RatingCustom

Une notation en étoiles : cliquez une étoile pour choisir la note, survolez pour prévisualiser (HoverBrush). Pour les avis, les sondages, les favoris. Les étoiles sont dessinées en code (aucune image) : elles suivent IconSize.

**Utilisation de base** : vous définissez `Maximum` (le nombre d'étoiles) puis vous lisez ou définissez `Value` en code (`myRating.Value = 4;` — les étoiles suivent toutes seules). Pour obtenir la note quand l'utilisateur clique, écoutez `ValueChanged`.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | La note actuelle (liable dans les deux sens). Contrainte à 0–Maximum et arrondie à l'entier (ou à 0,5 si `AllowHalfIcons`) à la manière de RangeBase : la valeur *effective* est bornée mais une liaison TwoWay n'est jamais détruite par le bornage (nouveau en v54). Un NaN devient 0. |
| `Maximum` | `int` | `5` | Le nombre d'étoiles (minimum 1). Si `Maximum` descend sous `Value`, `Value` est bornée. |
| `AllowHalfIcons` | `bool` | `False` | Permet les demi-icônes : clic sur la moitié gauche d'une icône = +0,5. |
| `IsReadOnly` | `bool` | `False` | Affichage seulement : pas de clic, pas d'aperçu au survol, pas de clavier. |
| `IconSize` | `double` | `24` | La taille d'une icône, en px (largeur = hauteur). |
| `IconSpacing` | `double` | `4` | L'espacement horizontal entre deux icônes, en px (pas d'espacement après la dernière). |
| `IconShape` | `RatingShape` | `Star` | La forme de l'icône : `Star` (étoile), `Heart` (cœur), `Circle` (cercle), `Diamond` (losange), `Chili` (piment), `Flame` (flamme), `Lightning` (éclair). Pour autre chose que le classement (cœurs pour les favoris, piments pour le niveau d'épice). |
| `FilledBrush` | `Brush` | `null` = doré | La couleur des étoiles remplies. |
| `EmptyBrush` | `Brush` | `null` = gris clair | La couleur des étoiles vides. |
| `HoverBrush` | `Brush` | `null` = `FilledBrush`, sinon doré | La couleur d'aperçu au survol. |
| `IconColor` | `Brush` | `null` | Teinte la partie **remplie** des icônes (nouveau en v58, même idée que `ButtonCustom.IconColor`) : la précédence est `FilledBrush` ?? `IconColor` ?? doré (survol : `HoverBrush` ?? `FilledBrush` ?? `IconColor` ?? doré). La partie vide garde `EmptyBrush`. Sur une icône partielle (demi-étoile), seule la fraction remplie prend la teinte. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | La lueur autour des étoiles. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |
| `ValueChanged` | événement | — | Se déclenche quand `Value` change (clic, clavier ou code), avec l'ancienne et la nouvelle valeur. |

**Pas de `CornerRadius` (exprès, RA4.5.a)** : ce contrôle n'a aucun rectangle à arrondir (seulement des étoiles). **Pas de `Watermark` (RA4.5)** : il n'y a aucun texte à saisir. **Pas de `Foreground` / `Background` par défaut** : les étoiles ont leurs propres replis neutres (doré / gris clair) et le fond reste transparent pour que toute la surface capte les clics. **`BorderBrush` = le contour de chaque icône** (`null` par défaut = aucun contour), `BorderThickness` = son épaisseur (1 si `BorderBrush` est défini mais l'épaisseur vaut 0) — il suit la forme de l'icône, même un cœur.

**Clavier** (en plus de la souris) : flèches droite / haut = +1 (ou +0,5 avec `AllowHalfIcons`), flèches gauche / bas = −1, Début = 0, Fin = `Maximum`. Bloqué quand `IsReadOnly`.

**Arrondi — ce que voit votre source** (vérifié en v56) : `Value` est contrainte — bornée à 0–`Maximum` et accrochée (à l'entier, ou à 0,5 avec `AllowHalfIcons` ; 0,5 arrondit vers le haut, donc 4,5 devient 5 sans demi-icônes). La valeur contrainte est la valeur effective partout : les étoiles l'affichent, `ValueChanged` la rapporte, et une source liée en TwoWay est mise à jour **à la valeur affichée**, jamais laissée avec un 4,5 brut que l'utilisateur ne peut pas voir. Passer `AllowHalfIcons` de true à false ré-accroche (3,5 devient 4) et déclenche `ValueChanged` si la valeur effective a bougé.

```xml
<RatingCustom Value="3" Maximum="5" />
<RatingCustom Value="3.5" Maximum="5" AllowHalfIcons="True" />
<RatingCustom Value="4" IsReadOnly="True" />
<RatingCustom Value="4" FilledBrush="Orange" EmptyBrush="#FF777777" HoverBrush="Red" ValueChanged="MaNote_ValueChanged" />
<RatingCustom Value="4" IconShape="Heart" BorderBrush="Red" BorderThickness="2" />
<RatingCustom Value="3" IconShape="Chili" /> <!-- chili, flame: IconShape="Flame", lightning: IconShape="Lightning" -->
```

```csharp
// In code: set the rating, or get it.
maNote.Value = 4;
double note = maNote.Value;

// React when the user clicks a star.
private void MaNote_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
{
    txtResultat.Text = "Note : " + e.NewValue;
}
```

---

[ExpanderCustom](ExpanderCustom.md) · [Tous les contrôles](README.md) · [FilePickerCustom](FilePickerCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
