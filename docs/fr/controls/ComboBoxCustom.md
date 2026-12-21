**[English](../../controls/ComboBoxCustom.md)** · Français

# ComboBoxCustom

Une liste déroulante. La liste est un `Popup` (une fenêtre flottante) : elle suit le champ pendant le défilement, se ferme sur Entrée / Échap / clic ailleurs, et on peut naviguer avec les flèches dès l'ouverture. Le texte du champ est lié au `Foreground` du contrôle (noir par défaut), et **quand vous survolez un item déjà sélectionné dans la liste, sa sélection reste** (comme pour la ListBox).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` | La liste des choix. |
| `SelectedItem` | `object` | `null` | L'item choisi (liable, TwoWay par défaut depuis v56 — avant, la doc le promettait mais la liaison restait OneWay en silence). Définir un item qui n'est pas dans la liste le conserve comme choix avec `SelectedIndex = -1` (précédent WPF) : si l'item arrive plus tard, l'index se synchronise lui-même. Remplacer `ItemsSource` par une liste qui ne le contient plus efface plutôt la sélection. |
| `SelectedIndex` | `int` | `-1` (rien de choisi) | La position de l'item choisi dans `ItemsSource` (0 = premier), TwoWay par défaut (nouveau en v56). Définir un index valide choisit cet item ; `-1` ou un index hors limites efface la sélection. L'index compte toujours l'`ItemsSource` **complet** — le filtre du mode éditable ne le décale jamais. |
| `SelectedValue` | `object` | `null` | La valeur de l'item choisi, extraite par `SelectedValuePath` (p. ex. un `Id` de catégorie), TwoWay par défaut (nouveau en v56). Lecture : la valeur du chemin sur `SelectedItem` (l'item lui-même si le chemin est vide, `null` si rien n'est choisi). Écriture : le premier item dont la valeur de chemin égale la valeur définie devient le choix ; aucune correspondance (ou `null`) efface la sélection. La comparaison est un `Equals` strict : un id `int` ne correspond pas à la chaîne `"3"` — liez un `int` à un `int`. |
| `SelectedValuePath` | `string` | `""` (l'item lui-même) | Le chemin de propriété qui donne `SelectedValue` pour chaque item (nouveau en v56) : simple (`"Id"`), pointé (`"Genre.Id"`) ou avec un indexeur (`"Extra[note]"`) — propriétés publiques et indexeurs `string`/`int`, sûrs face aux nulls (un maillon manquant donne `null`, aucun plantage). Changer le chemin recalcule `SelectedValue` sans changer la sélection. |
| `DisplayMemberPath` | `string` | `null` | La propriété à afficher quand les choix sont des objets (p. ex. : `"Nom"`). |
| `Watermark` | `string` | `"Choisir..."` | Le texte quand rien n'est choisi. `Placeholder` est un alias synchronisé (même valeur, les deux noms fonctionnent). |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du Watermark. `PlaceholderColor` est un alias synchronisé. |
| `MaxDropDownHeight` | `double` | `200` | La hauteur maximale de la liste (elle défile au-delà). |
| `IsDropDownOpen` | `bool` | `False` | Ouvre/ferme la liste (liable, en code). |
| `IsEditable` | `bool` | `False` | Le champ est éditable : vous pouvez y taper pour filtrer la liste (le texte filtre les choix, insensible à la casse). Le `Watermark` s'affiche en gris dans le champ pendant qu'il est vide (watermark) — le champ est vide quand rien n'est choisi, le `Watermark` n'y est jamais écrit comme texte. La flèche déroule toujours la liste complète. |
| `Text` | `string` | `""` | Le texte du champ (nouveau en v58, TwoWay par défaut) : le texte d'affichage de l'item sélectionné, ou ce que l'utilisateur a tapé en mode éditable. Le définir met à jour le champ ; taper le met à jour. |
| `SelectedItemBackground` | `Brush` | Cyan `#FF00D1FF` | Le fond de l'item choisi dans la liste. |
| `SelectedItemForeground` | `Brush` | Noir | Le texte de l'item choisi dans la liste. |
| `SelectedItemBorderBrush` | `Brush` | Cyan `#FF00D1FF` | La bordure de l'item choisi dans la liste. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ **et** du cadre de la liste — les lignes suivent aussi ce rayon (plus de rectangle dans le rectangle). |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de bordure quand le champ a le focus (conservée pendant que la liste est ouverte). |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | comme `ScrollViewerCustom` | La barre de défilement de la liste déroulante — les mêmes 12 propriétés que `ScrollViewerCustom` (curseur, piste, survol, appui, largeur, coins, opacité, flèches, coins de la piste, couleurs des flèches), mêmes noms et mêmes défauts. Voir [ScrollViewerCustom](ScrollViewerCustom.md) pour les détails. |
| `WheelScrollEnabled` | `bool` | `True` | L'arbitrage de molette en tunnel de la librairie pour cette liste (même contrat que `ScrollViewerCustom`) : `False` laisse la molette au comportement natif de base. Voir le contrat 17. |
| `ExposeItemsToAutomationWhenClosed` | `bool` | `True` | Les items sont-ils exposés aux clients d'accessibilité (UIA) pendant que la liste est fermée ? `True` (défaut, comportement actuel) : un pair d'item virtuel par choix visible, fermée ou ouverte, comme le `Selector` natif — un lecteur d'écran peut parcourir et choisir sans ouvrir. `False` (optionnel pour les très grandes listes) : aucun pair d'item n'est exposé pendant la fermeture (seulement le champ d'édition en mode éditable) ; ouvrir expose chaque item comme d'habitude, fermer les retire de nouveau. Sous un vrai client d'accessibilité, chaque changement de source/sélection sur une liste fermée fait relire au client tous les pairs d'items (~0,11 ms par item mesuré : 100 000 items ≈ 11 s par changement) ; avec `False`, ce coût tombe près de zéro et n'est payé qu'à l'ouverture. La sélection (clavier, molette fermée, code, liaison), les motifs `Value`, `Selection`, `ExpandCollapse` et `ItemContainer` (`FindItemByProperty` cherche toujours sur demande explicite du client), et les pairs d'items qu'un client détient déjà continuent tous de fonctionner pendant la fermeture. Basculer la propriété pendant la fermeture avise les clients (l'arbre est relu) ; la basculer pendant l'ouverture prend effet à la fermeture. Mettez `False` avant un énorme `ItemsSource` pour sauter le premier parcours ; revenir à `True` pendant la fermeture réexpose tout d'un coup (la relecture du client est payée une fois). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | L'effet Neon. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<ComboBoxCustom ItemsSource="{Binding Categories}" SelectedItem="{Binding CategorieChoisie}" DisplayMemberPath="Nom" Watermark="Choose a category..." />
<ComboBoxCustom x:Name="combo" Watermark="Choose..." IsDropDownOpen="True" />
<ComboBoxCustom ItemsSource="{Binding Genres}" DisplayMemberPath="Nom" SelectedValuePath="Id" SelectedValue="{Binding GenreId}" />
```

**Accessibilité (UIA)** : liste fermée, le contrôle expose un pair d'item virtuel par choix visible (comme le `Selector` natif), donc un lecteur d'écran peut parcourir et choisir sans ouvrir la liste. Énumérer ces pairs est O(n) dans le nombre de choix — inhérent à la forme de l'arbre UIA, comme le WPF natif — mais l'ensemble des index visibles est mis en cache (recalculé seulement quand les items ou le filtre changent) et `PositionInSet` / `SizeOfSet` sont des lectures O(1), donc lire la position de chaque item reste linéaire au total, pas quadratique. Pour les très grandes listes, `ExposeItemsToAutomationWhenClosed = False` (optionnel, défaut `True` = le comportement ci-dessus) n'expose aucun pair d'item pendant la fermeture — la relecture par le client de chaque item à chaque changement disparaît — et restaure l'exposition complète à l'ouverture ; la sélection, le clavier et les motifs `Value`/`Selection`/`ItemContainer` ne sont pas affectés.

**Sélection, synchronisée de trois façons** : `SelectedItem`, `SelectedIndex` et `SelectedValue` concordent toujours (une synchronisation centrale, nouveau en v56) — définissez l'un des trois, par clic, code ou liaison, et les deux autres suivent. Les demandes faites avant que les items existent (ordre des attributs XAML) sont conservées en attente et appliquées quand `ItemsSource` arrive. Un `ObservableCollection` est surveillé : ajouter l'item choisi synchronise son index, le retirer efface la sélection. Le filtre éditable ne détruit plus la sélection pendant que vous tapez. Depuis v57, `SelectionChanged` se lève sur les changements d'**index**, doublons inclus : passer du premier `"a"` au deuxième `"a"` lève l'événement (le précédent du `Selector` WPF). Les définitions hors liste conservent le précédent WPF de chaque contrôle (confirmé en v57) : un `SelectedIndex`/`SelectedValue` hors limites efface la sélection du ComboBox (un `SelectedItem` défini directement est conservé en attente, voir plus haut), pendant que `SegmentedControlCustom` se contraint au segment le plus proche.

**Avec des objets** (le texte affiché vient de la propriété `Nom`) :

```csharp
public record Categorie(string Nom);
combo.ItemsSource = new List<Categorie> { new("Documents"), new("Images"), new("Code") };
```

```xml
<ComboBoxCustom x:Name="combo" DisplayMemberPath="Nom" />
```

---

---

[NumericUpDownCustom](NumericUpDownCustom.md) · [Tous les contrôles](README.md) · [RadioButtonCustom](RadioButtonCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
