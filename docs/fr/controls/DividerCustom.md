**[English](../../controls/DividerCustom.md)** · Français

## DividerCustom

Une ligne pour séparer deux zones, avec du texte au milieu au besoin
(« ou » entre deux boutons, par exemple). La ligne grise par défaut de WPF
ne peut pas être personnalisée : celle-ci a son épaisseur, sa couleur, son
style (plein / tirets / points), son motif personnalisé (`LinePattern`) et son texte.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Orientation` | `Orientation` | `Horizontal` | L'orientation de la ligne : `Horizontal` (elle traverse la largeur) ou `Vertical` (elle traverse la hauteur). Définie ici : le `Separator` de WPF n'en a pas (vérifié à la compilation). |
| `Thickness` | `double` | `1` | L'épaisseur de la ligne, en px. Un NaN redevient 1, une valeur négative est ramenée à 0 (ligne invisible). |
| `LineBrush` | `Brush` | `null` = gris `#FFABADB3` | La couleur de la ligne. |
| `LineStyle` | `DividerLineStyle` | `Solid` | Le style de la ligne : `Solid` (plein), `Dashed` (tirets : 4 px de ligne, 2 px de vide), `Dotted` (points : points de diamètre = l'épaisseur de la ligne). |
| `LinePattern` | `string` | `null` (= `LineStyle`) | Un motif de tirets personnalisé, en texte : `"4,2"` = tiret de 4 px, vide de 2 px. Nombres séparés par une virgule, un espace ou un point-virgule (un point pour les décimales : `"4.5,2"`). Quand il est défini, il gagne sur `LineStyle`. Un motif illisible est ignoré, rien ne plante. |
| `Text` | `string` | `null` | Le texte au milieu de la ligne (p. ex. : « ou »). `null` (ou vide) = aucun texte, juste la ligne. |
| `TextForeground` | `Brush` | `null` = `Foreground` | La couleur du texte. |
| `TextSpacing` | `double` | NaN (= automatique, `8`) | L'espacement entre le texte et les extrémités de la ligne, en px, dans la direction de la ligne. La marge interne de la pastille de texte est automatique (8 px dans la direction de la ligne, 2 px dans l'autre). Négatif = 0. |
| `CornerRadius` | `CornerRadius?` | `null` | Les coins arrondis de la pastille de texte (`0` = rectangulaire, `1000` = pilule ; `null` = `0`). Aucun effet quand `Text` est vide. **Rupture v0.1.83** : `TextCornerRadius` a été retiré (doublon) — migrez `TextCornerRadius="x"` vers `CornerRadius="x"`. |
| `TextBackground` | `Brush` | `null` (= `Background`, blanc) | Le fond de la pastille de texte. `null` + `Background` null = transparent : la ligne passe derrière le texte. |
| `Spacing` | `Thickness` | `8` partout | La marge autour du séparateur. Uniforme exprès : la même valeur fonctionne dans les deux orientations. |
| `Background` | `Brush` | `White` | Le fond de repli de la pastille de texte quand `TextBackground` est null (blanc par défaut). Visible seulement quand `Text` est défini. Sur une fenêtre foncée, mettez `Background` à la couleur du panneau derrière, sinon la pastille reste blanche. |
| `Foreground` | `Brush` | `Black` (défini à la création) | La couleur de texte par défaut (`TextForeground` null = `Foreground`). Défini avec `SetValue` (RA5.4) : un attribut en XAML gagne, mais un `Setter` de `Style` ne peut pas le surcharger. |

**Aucun `Neon` (exprès, RA4.5.a)** : une ligne de 1 px n'a pas
besoin d'effet Neon, et un effet sur la ligne rendrait le texte flou.
**`CornerRadius` (v58)** : arrondit la pastille de texte (le seul
rectangle ici) ; la ligne elle-même reste une ligne. **Aucun `Watermark` (RA4.5)** : il n'y a aucun
texte à taper. **Aucun survol ni focus** : le contrôle ne
prend pas le focus et ne réagit à aucune entrée (c'est la base `Separator`).
**Aucun `Badge` (depuis v53, P5)** : un Badge n'a aucun sens sur un séparateur — les 6 propriétés `Badge*` ont été retirées.
**`BorderBrush` / `BorderThickness` (hérités)** : depuis
v58, la ligne les suit quand les réglages dédiés ne sont pas
définis — `LineBrush` ?? `BorderBrush` pour la couleur, et
`BorderThickness` pour l'épaisseur quand `Thickness` est laissé
à son défaut. **Le texte hérite de `FontSize` /
`FontFamily` / `FontWeight`** du contrôle : `FontSize="16"` agrandit
le « ou ».

**Verticalement**, le séparateur s'étire sur la hauteur que vous lui donnez
(p. ex. : `Height="60"`, ou la hauteur d'un `StackPanel` horizontal).
Dans un `StackPanel` vertical, un séparateur vertical n'a aucune
hauteur à prendre : il s'effondre (même comportement que le `Separator`
de WPF) — il faut lui donner une hauteur ou le mettre dans un `Grid`.

```xml
<custom:DividerCustom />
<custom:DividerCustom Text="or" />
<custom:DividerCustom LineStyle="Dashed" Thickness="2" LineBrush="Red" />
<custom:DividerCustom Orientation="Vertical" Text="or" />
<custom:DividerCustom Text="or" Background="#FF333333" TextForeground="White" />
```

```csharp
// In code: set the text, or remove it.
myDivider.Text = "or";
myDivider.Text = null; // just the line
```

---

[PaginationCustom](PaginationCustom.md) · [Tous les contrôles](README.md) · [RichTextBoxCustom](RichTextBoxCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
