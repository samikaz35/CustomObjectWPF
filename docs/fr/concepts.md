**[English](../concepts.md)** · Français

# Concepts de base

Comportements partagés utilisés dans l'ensemble des contrôles : badges, Watermarks, valeurs par défaut de liaison, chargement silencieux et attributs de données.

## Un fichier par contrôle, autonome

La librairie est un projet de librairie de classes WPF (`CustomObjectWPF.csproj`, depuis la v39), divisé en un fichier par contrôle (dossier `CustomObjectWPF/Model/`, depuis la v35) : un fichier par contrôle + `Common.cs` (helpers et convertisseurs partagés) + `Version.cs` (VERSION + historique). Les icônes (œil ouvert/fermé, loupe, X) sont intégrées en base64 dans les fichiers : si vous référencez le projet dans un autre projet, les icônes suivent, il ne manque rien. (Les icônes de boîte à outils 16x16, dans `CustomObjectWPF/Icons/` depuis la v42, ont été retirées en v53 à la demande de l'auteur : la boîte à outils affiche les icônes par défaut.)

Pour mettre **vos propres images** à la place des icônes intégrées, il y a une propriété par icône (`RevealImage`, `HideImage`, `SearchIcon`, `ClearIcon`, `Icon`). En XAML :

```xml
<SearchBoxCustom SearchIcon="Images/loupe.png" />
```

Le PNG doit être dans votre projet avec **Build Action = Resource**, sinon l'application plante au démarrage (l'image est introuvable).

<a id="the-neon"></a>
## Le Neon

28 des 31 contrôles ont les mêmes 3 propriétés (exceptions : `DividerCustom`, `ListBoxCustom`, `ScrollViewerCustom`) :

| Propriété | Type | Défaut | Ce qu'elle fait |
| --- | --- | --- | --- |
| `Neon` | `bool` | `False` | Active le halo lumineux autour du contrôle. |
| `NeonRadius` | `double` | `20` | La taille du halo (plus elle est grande, plus il s'étend). |
| `NeonColor` | `Color` | `Cyan` ou `#FF00D1FF` (selon le contrôle, voir sa page) | La couleur du halo. |

```xml
<ButtonCustom Content="Valider" Neon="True" NeonColor="Magenta" NeonRadius="30" />
```

Le halo est peint sur une couche **derrière** le texte : le texte reste net (un effet sur tout le contrôle détruirait le lissage du texte).

<a id="the-badge"></a>
## Le Badge

28 contrôles ont les mêmes 4 propriétés : un petit badge superposé sur un coin du contrôle — un nombre sur un bouton (3 notifications non lues), un point vert sur un avatar (en ligne), une étiquette « New » sur une carte. Le badge est centré sur le coin choisi : il dépasse de 10 px (la moitié d'un badge standard d'environ 20 px de haut). Il n'attrape pas les clics : un clic sur son coin clique l'élément en dessous.

| Propriété | Type | Défaut | Ce qu'elle fait |
| --- | --- | --- | --- |
| `BadgeText` | `string` | `null` (aucun badge) | Le texte du badge (« 3 », « 99+ », « New »). `null` = aucun badge du tout. Vide (`""`) = un simple point, un cercle de 12 x 12 px sans texte. |
| `BadgePosition` | `BadgePosition` | `TopRight` | Le coin : `TopRight` (défaut), `TopLeft`, `BottomRight` (le point « en ligne » d'un avatar), `BottomLeft`. |
| `BadgeBackground` | `Brush` | `null` (= rouge vif `#FFE53935`) | Le fond du badge. Délibérément non neutre (exception à RA5.1) : c'est l'apparence attendue d'un badge, lisible sur fond clair comme sur fond sombre. |
| `BadgeForeground` | `Brush` | `null` (= blanc) | La couleur du texte du badge. |
| `BadgeBorderBrush` | `Brush` | `null` (= blanc) | La couleur de la bordure du badge. |
| `BadgeBorderThickness` | `Thickness` | `2` | L'épaisseur de la bordure du badge. |

```xml
<ButtonCustom Content="Messages" BadgeText="3" Width="140" Height="42" />
<CardCustom Title="Nouveau produit" BadgeText="New" BadgeBackground="#FF42A227" Width="220" />
```

Le badge a des coins en pilule (`CornerRadius` 1000), un Padding de 6,2 en mode texte, un texte gras de 11 px et une bordure blanche de 2 px (pour le détacher d'un fond rouge ou d'une photo) — ces valeurs sont fixes, il n'y a aucune propriété pour les changer. En mode texte, le badge fait au moins 20 x 20 px ; en mode point, 12 x 12 px, sans Padding ni texte. Comme le Neon, le rendu est factorisé dans `BadgeHelper` (`Common.cs`) : le même badge partout, sur les 28 contrôles.

## Le Watermark (texte d'aide)

12 contrôles ont un Watermark (`TextBoxCustom`, `ComboBoxCustom`, `PasswordBoxCustom`, `PasswordRevealCustom`, `SearchBoxCustom`, `DatePickerCustom`, `FilePickerCustom`, `TimePickerCustom`, `TagBoxCustom`, `AutoCompleteBoxCustom`, `ColorPickerCustom` — le `HexWatermark` du champ hexadécimal — et `RichTextBoxCustom`) : un texte d'aide affiché quand le champ est vide, qui disparaît dès que vous tapez et revient si le champ redevient vide.

| Propriété | Type | Défaut | Ce qu'elle fait |
| --- | --- | --- | --- |
| `Watermark` | `string` | `""` (vide = aucune aide) | Le texte d'aide. Pour la recherche, le défaut est `"Rechercher..."`. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |

Deux règles fixes (aucune propriété pour les changer) :

- Le Watermark est **toujours un peu transparent (0.6)**, comme un vrai placeholder. La couleur se choisit avec `WatermarkColor`, la transparence est fixe.
- Sa taille **= la taille de police du champ** (`FontSize`). Aucune propriété de taille séparée.
- Il est **aligné sur le curseur** : le texte d'aide commence exactement là où le curseur clignote (décalé d'un Padding vers la droite, parce que le champ décale son texte à l'interne).

```xml
<TextBoxCustom Watermark="Ex. : jean@email.com" WatermarkColor="DarkBlue" />
```

## Valeurs par défaut neutres (thème blanc)

La librairie suppose que tout est sur un **thème blanc, avec les couleurs par défaut de WPF**. Les valeurs par défaut sont choisies pour être lisibles sur fond blanc :

- **Fond blanc + texte noir par défaut sur les 12 premiers contrôles** (bouton, case à cocher, interrupteur, carte, curseur, liste, champs, recherche, nombre, liste déroulante). Aucun contrôle n'hérite d'une couleur claire illisible sur fond blanc.
- Texte **noir** par défaut sur les champs (fond blanc), bordure grise `#FFABADB3`, taille de base 200 × 32.
- Le Watermark est gris, le titre des cartes est noir.
- La sélection dans les listes est **cyan + texte noir** (lisible), jamais le bleu clair du système sur fond blanc.
- La liste déroulante du ComboBox **suit le champ lors du défilement** (un Popup ne le fait pas de lui-même : la librairie le repositionne).
- Les voiles de survol des petits boutons (œil, X, +/−, champ du ComboBox) sont **gris**, pas blancs : sur un champ blanc, un voile blanc était invisible.

Et la plupart des valeurs par défaut **ne bloquent rien** : elles sont définies sans créer de valeur locale, donc un `Style`, un `Trigger` ou une valeur XAML prend le relais, comme d'habitude. **Exception : le texte noir (`Foreground`)** des contrôles de texte est défini comme valeur locale (sinon il hériterait de la couleur claire de la fenêtre) : pour le changer, écrivez `Foreground="..."` directement sur le contrôle — un `Setter` de `Style` ne le remplace pas.

## Propriétés liées TwoWay par défaut

Un `Binding` sans `Mode` se lie en **TwoWay par défaut** sur les propriétés de valeur ci-dessous (nouvelle cohérence en v56 — avant, plusieurs d'entre elles restaient silencieusement en OneWay, donc une source liée ne recevait jamais les changements de l'utilisateur à moins d'écrire `Mode=TwoWay`). Le tableau est extrait du code (`BindsTwoWayByDefault` sur les métadonnées de la propriété) :

| Contrôle | Propriétés liées TwoWay par défaut |
| --- | --- |
| `ButtonCustom` | `IsSelected` |
| `CircularProgressBarCustom` | `Value` |
| `ColorPickerCustom` | `SelectedColor`, `IsEmpty` |
| `ComboBoxCustom` | `SelectedItem`, `SelectedIndex`, `SelectedValue`, `Text` |
| `DatePickerCustom` | `SelectedDate`, `DisplayDate` |
| `ExpanderCustom` | `IsExpanded` |
| `FilePickerCustom` | `SelectedFilePath` |
| `NumericUpDownCustom` | `Value` |
| `PaginationCustom` | `CurrentPage` |
| `PasswordRevealCustom` | `IsPasswordRevealed` |
| `ProgressBarCustom` | `Value` |
| `RangeSliderCustom` | `LowerValue`, `UpperValue` |
| `RatingCustom` | `Value` |
| `RichTextBoxCustom` | `Text`, `Document` |
| `SegmentedControlCustom` | `SelectedItem`, `SelectedIndex` |
| `TagBoxCustom` | `Tags` |
| `TimePickerCustom` | `SelectedTime`, `IsDropDownOpen` |
| `ToastCustom` | `IsOpen` |

Les propriétés de valeur **héritées de WPF** sont aussi TwoWay par défaut, comme en WPF ordinaire : `SliderCustom.Value` (`RangeBase`), `TextBoxCustom.Text` / `SearchBoxCustom.Text` / `AutoCompleteBoxCustom.Text` (`TextBox`), `SelectedItem` / `SelectedIndex` / `SelectedValue` de `ListBoxCustom` et `TabControlCustom` (`Selector`), `IsChecked` de `CheckBoxCustom` / `ToggleSwitchCustom` / `RadioButtonCustom` (`ToggleButton`).

Deux notes honnêtes :

- `DatePickerCustom.DisplayDate` a rejoint le tableau en v57 : il se lie en TwoWay par défaut (le précédent du WPF natif), et il **suit** toujours `SelectedDate` (voir [DatePickerCustom](controls/DatePickerCustom.md)), donc le calendrier s'ouvre sur le mois choisi sans une deuxième liaison. `RichTextBoxCustom.Document` a aussi rejoint en v57 ; `SearchText` reste OneWay (état d'interface transitoire, pas une donnée).
- Les valeurs bornées sont **contraintes** à la manière de RangeBase : la valeur *effective* est limitée/arrondie, et une source TwoWay reçoit la valeur effective (affichée) — jamais une valeur brute hors limites, et la liaison n'est jamais détruite par la limitation. `RatingCustom` est le cas visible : avec `AllowHalfIcons="False"`, lier `Value` à 4.5 affiche 5 étoiles et votre source est mise à jour à 5. Depuis la v57, cela inclut `ProgressBarCustom.Value` et `CircularProgressBarCustom.Value` (NaN est contraint à `Minimum`).

```xml
<!-- No Mode needed: the source receives every change. -->
<NumericUpDownCustom Value="{Binding Quantity}" Minimum="0" Maximum="99" />
<ComboBoxCustom ItemsSource="{Binding Genres}" SelectedValuePath="Id"
                       SelectedValue="{Binding GenreId}" />
```

<a id="silent-loading-silentupdate"></a>
## Chargement silencieux (SilentUpdate)

Charger un enregistrement dans les contrôles déclenchait autrefois les mêmes événements que les gestes de l'utilisateur — chaque projet finissait par écrire son propre drapeau « chargement » pour éviter les sauvegardes et les cascades. `SilentUpdate` (dans `Common.cs`, nouveau en v56) est ce drapeau, intégré à la librairie :

```csharp
using CustomObjectWPF.Model;

using (SilentUpdate.Begin())
{
    note.Value = film.Note;              // RatingCustom
    editeur.Text = film.Critique;        // RichTextBoxCustom
    dateSortie.SelectedDate = film.Date; // DatePickerCustom
    DataHelper.SetDataValue(carte, "id", film.Id.ToString());
}
// Here the events flow again: the next user gesture raises them as usual.
```

**Ce qui fonctionne toujours pendant la portée** : les valeurs des propriétés changent (contrainte incluse), les liaisons circulent (une source TwoWay reçoit la nouvelle valeur et son setter s'exécute), et la synchronisation interne de chaque contrôle suit (compteurs, aperçus, échantillons de couleur, rendu). Seuls les événements CLR propres à la librairie, levés depuis les callbacks de propriétés de dépendance, sont retenus.

**Supprimés** (les « échos » de la définition d'une valeur) : `ValueChanged` (`NumericUpDownCustom`, `RatingCustom`, `ProgressBarCustom`, `CircularProgressBarCustom`, `RangeSliderCustom`), `SelectionChanged` (`ComboBoxCustom`, `SegmentedControlCustom`), `SelectedDateChanged` / `DisplayDateChanged` / `CalendarOpened` / `CalendarClosed` (`DatePickerCustom`), `TimeChanged` et `DropDownOpened` / `DropDownClosed` (`TimePickerCustom`, `ComboBoxCustom`, `ColorPickerCustom`, `AutoCompleteBoxCustom` depuis la v58), `ColorChanged`, `TagsChanged` / `TagAdded` / `TagRemoved`, `PageChanged`, `Expanded` / `Collapsed`, `PasswordChanged`, `IsPasswordRevealedChanged`, `SelectedFilePathChanged`, `Opened` / `Closed` (`ToastCustom`), `DataChanged` (`DataHelper`), `TextChanged` / `SelectionChanged` (`RichTextBoxCustom`).

**Non supprimés** — délibérément, et bon à savoir :

- **Événements de geste terminé** : `Click`, `DragCompleted` (les deux curseurs), `ColorConfirmed`, `FilePicked`, `Search`, `SearchIconClicked`, `SuggestionChosen` / `SuggestionSelected`, le `Click` de `ToastCustom`, `PasteRefused` (un collage refusé en entier par un plafond). Ils viennent d'un geste, pas de la définition d'une valeur — et aucun geste ne peut se produire pendant la portée de toute façon (elle est synchrone, sur le fil d'interface). `ThemeManager.ThemeChanged` (une action d'application) n'est pas supprimé non plus.
- **Événements hérités de WPF** : `SliderCustom.ValueChanged` (l'événement routé de `RangeBase`), `TextChanged` sur `TextBoxCustom` / `SearchBoxCustom` / `AutoCompleteBoxCustom`, `SelectionChanged` sur `ListBoxCustom` / `TabControlCustom`, `Checked` / `Unchecked`, `Click`. WPF les lève lui-même ; la librairie ne peut pas les intercepter. Les notifications de changement de propriété de dépendance (`AddValueChanged`, liaisons, le `INotifyPropertyChanged` de votre source) continuent aussi de circuler.

Règles d'utilisation : les portées s'imbriquent en sécurité (un compteur par fil) ; `Dispose` est idempotent et s'exécute même si le bloc lève une exception (c'est pour ça que `using` compte). Gardez une portée aux définitions synchrones sur le fil d'interface — et depuis la v57, disposer une portée sur un autre fil (un `await` glissé entre `Begin` et `Dispose`) la ferme quand même sur son fil créateur au lieu de laisser ce fil silencieux pour toujours. `SilentUpdate.IsSilent` vous dit si une portée est ouverte sur le fil courant. Une limite délibérée : `ColorConfirmed` n'est **pas** supprimé pendant une portée — c'est un geste terminé (comme `Click`), pas un écho de valeur, donc un choix de couleur confirmé atteint toujours votre gestionnaire.

**Recette d'ordre de chargement** (l'autre piège de chargement, appris en v52) : un gestionnaire câblé en XAML se déclenche pendant `InitializeComponent`, **avant** que les champs déclarés après le contrôle existent. Protégez chaque gestionnaire de ce type contre les champs null :

```csharp
// XAML: <ToggleSwitchCustom Checked="OptActif_Checked" /> placed
// BEFORE the TextBlock it touches in the XAML file.
private void OptActif_Checked(object sender, RoutedEventArgs e)
{
    // During InitializeComponent, txtResultat is still null:
    // the handler already fires. Guard, then act.
    if (txtResultat == null) return;
    txtResultat.Text = "On";
}
```

## Attributs de données (DataHelper)

`DataHelper` (depuis la v46) colle des paires `name=value` de style HTML sur **n'importe quel** `DependencyObject` — les contrôles de la librairie, mais aussi un `Button`/`TextBox` WPF ordinaire — à travers la propriété attachée `DataHelper.Data`. Les noms sont insensibles à la casse, les valeurs ne le sont pas ; un jeton sans `=` devient une clé avec une valeur vide.

```xml
<ButtonCustom DataHelper.Data="groupe=menu;priorite=1" />
```

```csharp
DataHelper.GetDataValue(monBouton, "groupe");        // "menu" (null if absent)
DataHelper.SetDataValue(monBouton, "priorite", "2"); // set one pair, others kept
DataHelper.RemoveDataValue(monBouton, "groupe");     // true if it existed
DataHelper.FindByData(maFenetre, "groupe", "menu");  // every object in the group
```

`FindByData` parcourt l'arbre logique depuis la racine que vous lui donnez (objets déclarés en XAML, même cachés ; les éléments générés par un `DataTemplate` ne sont pas trouvés). **Limites** : une chaîne `Data` de plus de 1 000 000 de caractères (ou une forme JSON invalide) se relit comme un dictionnaire vide avec un `TraceWarning` — jamais une exception. Le rejet est mémorisé par instance de chaîne comme les analyses réussies : l'avertissement se déclenche une fois par instance, les lectures suivantes retournent le même dictionnaire vide en cache (une nouvelle instance de chaîne, même égale, avertit de nouveau). Chaque changement lève `DataChanged` avec l'élément touché, la clé changée (`Name`, `null` quand toute la chaîne de données a été remplacée) et les anciennes/nouvelles valeurs — réécrire les mêmes paires dans un autre ordre ne lève rien. Et `DataChanged` respecte `SilentUpdate` : définissez des données dans une portée silencieuse pendant le chargement et aucun événement ne se déclenche (les valeurs sont quand même définies).

**Échappement (nouveau en v57)** : les noms et les valeurs peuvent contenir `;` et `=` — `SetDataValue` les échappe à l'écriture (`\\`, `\;`, `\=`, `\n`, `\r`, `\t`, `\s`, `\uXXXX`) et les lectures déséchappent de façon transparente, donc `SetDataValue(el, "note", "a;b=c")` se relit exactement `"a;b=c"` (avant la v57, c'était silencieusement corrompu). Les espaces de début/fin dans les valeurs sont préservés. Les anciennes chaînes écrites avant la v57 se lisent toujours de la même façon : un backslash qui ne commence pas un échappement connu reste littéral. Une chaîne `Data` écrite à la main en XAML continue de fonctionner comme avant — utilisez les échappements seulement quand un nom ou une valeur écrit à la main a besoin d'un `;` ou d'un `=` littéral.

---

---

[← Index de la documentation](README.md) · [README du projet](../../README.fr.md)
