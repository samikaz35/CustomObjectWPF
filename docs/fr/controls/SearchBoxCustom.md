**[English](../../controls/SearchBoxCustom.md)** · Français

# SearchBoxCustom

> **Propriétaire caché (v0.2.9, complété v0.2.10)** : si le contrôle devient invisible (ex. sa page est cachée) pendant que la liste de suggestions est ouverte ou que le champ a le focus, la liste se ferme et ne se rouvre **pas** toute seule quand la page réapparaît et que le focus est restauré — cliquez, tapez, flèche Bas, ou posez `IsDropDownOpen=true` pour rouvrir. Une molette hors du popup ouvert et du champ ferme la liste et défile la page (jamais de scroll mort).

Une barre de recherche : une loupe à gauche, un X pour effacer (il n'apparaît que quand il y a du texte), un Watermark, et deux événements.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Watermark` | `string` | `"Rechercher..."` | Le texte d'aide quand la barre est vide. |
| `SearchDelay` | `int` | `0` (immédiat) | Anti-rebond en millisecondes (nouveau en v0.1.60, borné 0–10 000) : la frappe ne refiltre qu'après cette pause. Entrée, la loupe, le choix d'une suggestion et `TextChanged` ne sont jamais retardés. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `IconColor` | `Brush` | `null` (= `Foreground`) | La couleur de la loupe. |
| `IconHoverColor` | `Brush` | `null` | La couleur de la loupe au survol. |
| `ClearIconColor` | `Brush` | `null` (= `IconColor`, sinon `Foreground`) | La couleur du X. |
| `ClearIconHoverColor` | `Brush` | `null` | La couleur du X au survol. |
| `SearchIconHoverBackground` | `Brush` | `null` (= voile gris) | Le fond derrière la loupe au survol (il suit les coins arrondis de la barre). `Transparent` = aucun survol. |
| `ClearIconHoverBackground` | `Brush` | `null` (= voile gris) | Le fond derrière le X au survol (il suit les coins arrondis de la barre). |
| `SearchIcon` | `ImageSource` | Loupe (intégrée) | Votre propre image à la place de la loupe (null = aucune icône). |
| `ClearIcon` | `ImageSource` | X (intégré) | Votre propre image à la place du X (null = aucune icône). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis de la barre. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand la barre a le focus. |
| `DropdownBackground` | `Brush` | `null` (= `SuggestionBackground`, blanc) | Le fond du cadre déroulant (la boîte autour de la liste). |
| `DropdownBorderBrush` | `Brush` | `null` (= le `BorderBrush` du champ, gris `#FFABADB3`) | La couleur de la bordure du cadre déroulant. |
| `DropdownBorderThickness` | `Thickness` | `1` | L'épaisseur de la bordure du cadre déroulant. |
| `DropdownCornerRadius` | `CornerRadius?` | `null` (= le `CornerRadius` du champ, `10`) | Les coins arrondis du cadre déroulant. |
| `SuggestionHoverBackground` | `Brush` | Bleu très clair `#FFE5F1FB` | Le fond d'une suggestion quand la souris est dessus. |
| `SuggestionHoverForeground` | `Brush` | Noir | La couleur du texte d'une suggestion quand la souris est dessus. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | comme `ScrollViewerCustom` | La barre de défilement de la liste de suggestions — les mêmes 12 propriétés que `ScrollViewerCustom` (curseur, piste, survol, appui, largeur, coins, opacité, flèches, coins de la piste, couleurs des flèches), mêmes noms et défauts. Voir [ScrollViewerCustom](ScrollViewerCustom.md) pour les détails. |
| `WheelScrollEnabled` | `bool` | `True` | L'arbitrage tunnel de la molette de la librairie pour cette liste (même contrat que `ScrollViewerCustom`) : `False` laisse la molette au comportement natif de base. Voir le contrat 17. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | Le halo. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

Les icônes par défaut sont **noires** (comme les yeux) : `IconColor` / `ClearIconColor` les teintent. Une image personnalisée garde ses propres couleurs (elle n'est pas teintée).

**Plafond de la source de suggestions (v59)** : la matérialisation de la source de suggestions s'arrête à **100 000 items** (même plafond dans `AutoCompleteBoxCustom`). Une source hostile ou cassée dont l'énumérateur ne se termine jamais gèlerait sinon le thread UI pour toujours ; le WPF natif n'a pas un tel plafond, c'est une borne de sécurité délibérée. Les sources légitimes de 100 000 items restent entièrement utilisables.

```xml
<SearchBoxCustom Watermark="Recherche un document..." />
<SearchBoxCustom Text="test" IconColor="DarkBlue" ClearIconColor="Red" />
<SearchBoxCustom SearchIcon="Images/loupe.png" ClearIcon="Images/x.png" />
<SearchBoxCustom SearchIconHoverBackground="LightBlue" ClearIconHoverBackground="LightCoral" />
```

**Recherche fonctionnelle** (filtrer une liste en direct) :

```xml
<SearchBoxCustom x:Name="search" Watermark="Recherche un document..." Search="Search_Search" />
<ListBox x:Name="resultats" />
```

```csharp
private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
{
    resultats.ItemsSource = _documents
        .Where(d => d.Contains(recherche.Text, StringComparison.OrdinalIgnoreCase))
        .ToList();
}

// Enter = Search event.
private void Recherche_Search(object sender, RoutedEventArgs e)
{
    MessageBox.Show($"Search started for “{recherche.Text}”.");
}
```

---

[PasswordRevealCustom](PasswordRevealCustom.md) · [Tous les contrôles](README.md) · [NumericUpDownCustom](NumericUpDownCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
