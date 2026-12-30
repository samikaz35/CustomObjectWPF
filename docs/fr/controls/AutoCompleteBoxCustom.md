**[English](../../controls/AutoCompleteBoxCustom.md)** · Français

# AutoCompleteBoxCustom

> **Propriétaire caché (v0.2.10)** : si le contrôle devient invisible (ex. sa page est cachée) pendant que la liste de suggestions est ouverte ou que le champ a le focus, la liste se ferme et ne se rouvre **pas** toute seule quand la page réapparaît et que le focus est restauré — cliquez, tapez, flèche Bas, ou posez `IsDropDownOpen=true` pour rouvrir. Une molette hors du popup ouvert et du champ ferme la liste et défile la page (jamais de scroll mort).

Un champ de saisie qui suggère des options pendant que vous tapez. C'est un
`TextBox` (il en hérite, comme `SearchBoxCustom`) avec une
liste de suggestions dans un `Popup` en dessous, filtrée à chaque frappe, insensible à la
casse. Champ vide = toutes les suggestions (jusqu'à `MaxSuggestions`) : vous
voyez les choix dès le focus. Flèches Haut/Bas pour naviguer (la première
suggestion est surlignée tout de suite), Entrée pour choisir, Échap pour fermer,
cliquez une suggestion pour la choisir ; Bas quand la liste est fermée
la rouvre. Le Popup suit le champ pendant le défilement et se ferme au clic ailleurs.
Choisir une suggestion met le `Text` (curseur à la fin) et lève
`SuggestionSelected` avec l'objet choisi (`e.Suggestion`).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Text` | `string` | `""` | Le texte du champ (hérité de `TextBox`, liable dans les deux sens). LA propriété à lire pour obtenir la valeur. |
| `ItemsSource` | `IEnumerable` | `null` | La liste d'items à suggérer. Sans elle, aucune suggestion : le champ est un `TextBox` normal. À définir en code (`myField.ItemsSource = cities;`). |
| `DisplayMemberPath` | `string` | `null` (= `ToString()`) | La propriété à afficher pour chaque item (p. ex. `"Nom"`), quand la liste contient des objets. Les chemins pointés fonctionnent depuis v57 (`"Genre.Nom"`), et un getter qui lève une exception donne un texte vide au lieu de faire planter le filtrage. |
| `FilterMode` | `AutoCompleteFilterMode` | `Contains` | Comment le texte filtre : `Contains` (la suggestion contient le texte) ou `StartsWith` (elle commence par le texte). |
| `MaxSuggestions` | `int` | `0` (= aucune limite) | Le nombre maximal de suggestions affichées. Un nombre négatif = aucune limite, comme 0. |
| `IsDropDownOpen` | `bool` | `False` | Ouvre/ferme la liste de suggestions (liable, en code). |
| `MaxDropDownHeight` | `double` | `200` | La hauteur maximale de la liste (au-delà, elle défile). |
| `Watermark` | `string` | `"Tape pour chercher..."` | Le texte d'aide quand le champ est vide. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ et de la liste. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de bordure quand le champ a le focus (conservée pendant que la liste est ouverte). |
| `SuggestionBackground` | `Brush` | Blanc | Le fond d'une suggestion dans la liste. |
| `SuggestionForeground` | `Brush` | Noir | La couleur du texte d'une suggestion. |
| `SelectedSuggestionBackground` | `Brush` | Cyan `#FF00D1FF` | Le fond de la suggestion surlignée (flèches / souris). |
| `SelectedSuggestionForeground` | `Brush` | Noir | La couleur du texte de la suggestion surlignée. |
| `DropdownBackground` | `Brush` | `null` (= `SuggestionBackground`, blanc) | Le fond du cadre déroulant (la boîte autour de la liste). |
| `DropdownBorderBrush` | `Brush` | `null` (= le `BorderBrush` du champ, gris `#FFABADB3`) | La couleur de bordure du cadre déroulant. |
| `DropdownBorderThickness` | `Thickness` | `1` | L'épaisseur de bordure du cadre déroulant. |
| `DropdownCornerRadius` | `CornerRadius?` | `null` (= le `CornerRadius` du champ, `10`) | Les coins arrondis du cadre déroulant. |
| `SuggestionHoverBackground` | `Brush` | Bleu très pâle `#FFE5F1FB` | Le fond d'une suggestion quand la souris est dessus. |
| `SuggestionHoverForeground` | `Brush` | Noir | La couleur du texte d'une suggestion quand la souris est dessus. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | comme `ScrollViewerCustom` | La barre de défilement de la liste de suggestions — les mêmes 12 propriétés que `ScrollViewerCustom` (curseur, piste, survol, appui, largeur, coins, opacité, flèches, coins de la piste, couleurs des flèches), mêmes noms et mêmes défauts. Voir [ScrollViewerCustom](ScrollViewerCustom.md) pour les détails. |
| `WheelScrollEnabled` | `bool` | `True` | L'arbitrage de molette en tunnel de la librairie pour cette liste (même contrat que `ScrollViewerCustom`) : `False` laisse la molette au comportement natif de base. Voir le contrat 17. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | L'effet Neon. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

**Événement :** `SuggestionSelected` — levé quand vous choisissez une
suggestion (clic ou Entrée). `e.Suggestion` = l'objet sélectionné, tel quel (pas
seulement son texte) ; le `Text` du champ contient déjà son texte affiché.

**Événements (nouveaux en v58) :** `DropDownOpened` / `DropDownClosed` — levés quand la
liste de suggestions s'ouvre et se ferme (la paire que tous les autres contrôles déroulants
avaient déjà). Ce sont des échos de valeur : `SilentUpdate` les supprime.

**Aucun `SelectedItem` — exprès** (RA4.5.a) : le choix devient le
`Text` du champ ; vous obtenez l'objet sélectionné via `e.Suggestion`. Aucun
`IsEditable` non plus (le champ est toujours éditable, c'est un `TextBox`),
aucun événement `Search` (Entrée choisit, elle ne lance pas une recherche —
pour lancer une recherche au choix, vous attachez votre action à
`SuggestionSelected`), et aucun bouton d'effacement (X).

```xml
<AutoCompleteBoxCustom Watermark="Tape une ville..." Width="320" Height="42" />
<AutoCompleteBoxCustom x:Name="myCity" Watermark="Ta ville..." SuggestionSelected="MyCity_SuggestionSelected" />
```

**Lire / écrire la valeur en code-behind :**

```csharp
myCity.ItemsSource = new[] { "Montréal", "Québec", "Laval" }; // the list (in code)
string text = myCity.Text;               // lire the chosen text
myCity.Text = "Montréal";                  // écrire (the suggestions refilter)

private void MaVille_SuggestionSelected(object sender, SuggestionSelectedEventArgs e)
{
    object? city = e.Suggestion;          // the chosen object, as is
}
```

**Autocomplétion dans `SearchBoxCustom` (nouveau en v37) :** les mêmes
propriétés (`ItemsSource`, `DisplayMemberPath`, `FilterMode`,
`MaxSuggestions`, `IsDropDownOpen`, `MaxDropDownHeight`,
`SuggestionBackground` / `SuggestionForeground` /
`SelectedSuggestionBackground` / `SelectedSuggestionForeground`) existent
sur la barre de recherche, avec l'événement `SuggestionChosen` (mêmes
arguments `SuggestionSelectedEventArgs`). Choisir une suggestion met le
`Text` et lève `SuggestionChosen` — cela ne lance **pas** `Search` (Entrée
hors de la liste) ni `SearchIconClicked` (loupe) tout seul : c'est au gestionnaire de
`SuggestionChosen` de lancer la recherche si vous la voulez au choix. Sans
`ItemsSource`, la barre se comporte exactement comme avant v37.
```

---

[ToastCustom](ToastCustom.md) · [Tous les contrôles](README.md) · [SegmentedControlCustom](SegmentedControlCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
