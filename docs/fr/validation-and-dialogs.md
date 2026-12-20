**[English](../validation-and-dialogs.md)** · Français

# Validation, événements et dialogues

États de validation partagés, événements de la librairie et boîte de message thématisée.

<a id="events"></a>
# Événements

**Votre propre barre d'outils (nouveau en v0.1.60)** : chaque action de mise en forme est aussi une
méthode publique, donc une barre d'outils externe ne touche jamais au `Document` :
`ToggleBold()` / `ToggleItalic()` / `ToggleUnderline()` /
`ToggleStrikethrough()` (bascules, comme Ctrl+B ; une sélection mixte est
uniformisée au premier appel), `ApplyColor(color)` (applique et
mémorise) / `ApplyColor()` (réapplique la dernière couleur, noir au
départ), `ApplyHighlight(color)` / `ApplyHighlight()` (bascule, jaune
au départ), `ApplyFontFamily("Georgia")`, `ApplyFontSize(20)`
(limitée à 6–200), `ApplyAlignment(TextAlignment.Center)`,
`ToggleBulletedList()`, `ToggleNumberedList()` et
`ClearFormatting()` (retire la mise en forme des caractères de la sélection,
garde le texte et les listes). Elles retournent `false` et ne changent rien en
lecture seule ou en aperçu Markdown. `SelectionIsBold` /
`SelectionIsItalic` / `SelectionIsUnderline` /
`SelectionIsStrikethrough` (`true`/`false`/`null` = mixte) gardent vos
boutons bascule synchronisés, et `SelectedText` lit la sélection.
Cliquer un vrai lien hypertexte lève `LinkClicked` (`e.Url`,
`e.LinkText`) — la librairie ne navigue jamais d'elle-même.

## État de validation (partagé, nouveau en v0.1.60)

Les contrôles de saisie partagent un état de validation de style formulaires HTML.
`ValidationState` est `null` par défaut : la fonctionnalité est désactivée et ne prend
**aucun espace**. Définissez-le à `Normal`, `Error` ou `Success` et la
zone de message est allouée immédiatement, à la manière d'Expander : l'espace est
ajouté sous (ou au-dessus) le champ **sans jamais toucher à la taille du
champ** — un `Height` défini reste la hauteur du champ et le total devient
`Height + zone de message` ; de retour à `null`, l'espace est retiré.
Changer d'état ne déplace jamais la mise en page. Même logique pour
`PasswordRevealCustom.ShowPasswordStrength` : `True` alloue la
zone de barre de 12 px sous un champ qui garde sa taille exacte. En `Normal`, aucun message n'est affiché par défaut (la zone
reste réservée) ; définissez `ShowNormalValidationMessage="True"` pour en afficher
un là aussi. Sur les contrôles de mot de passe, `IsValid` (`CustomRegex`)
est le verdict seul : il n'est pas lié à `ValidationState` et
n'affiche aucun message — votre application définit elle-même l'état si elle veut un
affichage. `ValidationMessage` est le texte,
`ValidationMessagePosition` le met `Above` ou `Below` le champ,
et les couleurs sont de simples pinceaux exposés
(`ValidationErrorBrush`, `ValidationSuccessBrush`,
`ValidationMessageForeground`) : rien n'est câblé au thème automatiquement — en lier
un est votre choix, par ex.
`ValidationErrorBrush="{DynamicResource ThemeError}"`.

## MessageBoxCustom (nouveau en v0.1.60)

La boîte de message classique, thématisée : même forme d'appel que la native,
mêmes enums `MessageBoxButton` / `MessageBoxImage` / `MessageBoxResult`,
mais elle suit le thème actif avec zéro configuration
(les pinceaux restent remplaçables) et est modale, centrée sur son propriétaire
(la fenêtre active par défaut).

```csharp
var result = MessageBoxCustom.Show("Delete this file?", "Confirm",
    MessageBoxButton.YesNo, MessageBoxImage.Question);
if (result == MessageBoxResult.Yes) { /* ... */ }
```

Tous les ensembles de boutons (OK, OK/Cancel, Yes/No, Yes/No/Cancel, Retry/Cancel,
Abort/Retry/Ignore), icônes avec leurs sons système, Enter = bouton
par défaut, Esc = Cancel/No, focus initial sur le bouton par défaut,
Ctrl+C copie le texte, le texte long grandit puis défile. Les étiquettes des boutons
suivent la culture de l'application ; `UiLanguage` les remplace par boîte. Le texte
brut n'est jamais interprété.

| Événement | Contrôle | Se déclenche quand... | En XAML |
| --- | --- | --- | --- |
| `Search` | `SearchBoxCustom` | Vous appuyez sur **Enter** dans la barre. | `Search="MyMethod"` |
| `SearchIconClicked` | `SearchBoxCustom` | Vous **cliquez sur la loupe**. Sa propre action, séparée de `Search` : vous y attachez ce que vous voulez (par ex. : lancer la recherche). | `SearchIconClicked="MyMethod"` |
| `SuggestionChosen` | `SearchBoxCustom` | Vous **choisissez une suggestion** dans la barre de recherche (clic ou Enter). `e.Suggestion` = l'objet choisi. Ne déclenche pas `Search` de lui-même. | `SuggestionChosen="MyMethod"` |
| `ValueChanged` | `RatingCustom` | Vous **cliquez sur une étoile** (ou flèches / code) : la note change, avec l'ancienne et la nouvelle valeur. | `ValueChanged="MyMethod"` |
| `FilePicked` | `FilePickerCustom` | Vous choisissez un fichier dans le dialogue (clic sur « Open » / « Save »). `e.FilePath` donne directement le chemin choisi (nouveau en v56). Non levé si vous annulez, non levé pour un chemin tapé à la main. | `FilePicked="MyMethod"` |
| `ColorChanged` | `ColorPickerCustom` | La couleur choisie **change** (palette, curseurs, champ Hex, code ou liaison), avec l'ancienne et la nouvelle couleur. | `ColorChanged="MyMethod"` |
| `TimeChanged` | `TimePickerCustom` | L'heure choisie **change** (flèches du sélecteur, saisie au clavier, flèches haut / bas dans le champ, ou code), avec l'ancienne et la nouvelle heure (`null` = aucune heure). | `TimeChanged="MyMethod"` |
| `TagAdded` | `TagBoxCustom` | Une étiquette est **ajoutée** (Enter / virgule dans le champ, `TryAddTag`, ou `Tags.Add` en code). `e.Tag` = l'étiquette ajoutée. | `TagAdded="MyMethod"` |
| `TagRemoved` | `TagBoxCustom` | Une étiquette est **retirée** (X sur la puce, Backspace sur le champ vide, ou `Tags.Remove` en code). `e.Tag` = l'étiquette retirée. `Tags.Clear()` ne lève pas `TagRemoved` un par un. | `TagRemoved="MyMethod"` |
| `Click` | `ToastCustom` | Vous **cliquez sur le toast** (partout sauf sur le X). Le clic ferme le toast juste après. | `Click="MyMethod"` |
| `Closed` | `ToastCustom` | Le toast **disparaît** (clic dessus, clic sur le X, fin de `Duration`, ou `IsOpen` mis à false en code). | `Closed="MyMethod"` |
| `SuggestionSelected` | `AutoCompleteBoxCustom` | Vous **choisissez une suggestion** (clic ou Enter sur celle en surbrillance). `e.Suggestion` = l'objet choisi. | `SuggestionSelected="MyMethod"` |
| `SelectionChanged` | `SegmentedControlCustom` | Le segment choisi **change** (clic, flèches, code ou changement de liste), avec l'ancien et le nouveau choix (`e.RemovedItems[0]` / `e.AddedItems[0]`). | `SelectionChanged="MyMethod"` |
| `LowerValueChanged` | `RangeSliderCustom` | La borne inférieure **change** (glissement du pouce inférieur, clic sur la piste, clavier, code ou liaison), avec l'ancienne et la nouvelle valeur (limitée entre `Minimum` et `UpperValue`). | `LowerValueChanged="MyMethod"` |
| `UpperValueChanged` | `RangeSliderCustom` | La borne supérieure **change** (glissement du pouce supérieur, clic sur la piste, clavier, code ou liaison), avec l'ancienne et la nouvelle valeur (limitée entre `LowerValue` et `Maximum`). | `UpperValueChanged="MyMethod"` |
| `PageChanged` | `PaginationCustom` | Vous **cliquez sur un numéro ou un bouton de navigation** (ou flèches / code) : la page change, avec l'ancienne et la nouvelle page. | `PageChanged="MyMethod"` |
| `TextChanged` | `RichTextBoxCustom` | Le texte **change** (frappe, collage, code ou effacement). | `TextChanged="MyMethod"` |
| `LinkClicked` | `RichTextBoxCustom` | Un vrai lien hypertexte est **cliqué** (nouveau en v0.1.60). `e.Url` + `e.LinkText` portent la cible et le texte affiché ; la librairie ne navigue jamais d'elle-même — votre gestionnaire décide (ouvrir un navigateur, router à l'interne, ignorer). Un texte brut qui ressemble simplement à une URL ne le lève pas. | `LinkClicked="MyMethod"` |
| `FilesDropped` | `FilePickerCustom` | Des fichiers sont **déposés** sur le champ (nouveau en v0.1.60, nécessite `AllowDrop="True"`). Levé *avant* que le chemin soit défini : `e.FilePaths` liste les chemins déposés, `e.Handled = true` met un veto au dépôt — validez les extensions/la politique dans votre gestionnaire, la librairie ne filtre rien. | `FilesDropped="MyMethod"` |
| `SelectionChanged` | `RichTextBoxCustom` | La **sélection ou le curseur bouge**. | `SelectionChanged="MyMethod"` |
| `ValueChanged` | `NumericUpDownCustom` | La valeur **change** (frappe, boutons, molette, flèches, code ou liaison), avec l'ancienne et la nouvelle valeur (contrainte entre `Minimum` et `Maximum`). Les valeurs négatives fonctionnent quand `Minimum` les permet. | `ValueChanged="MyMethod"` |
| `SelectionChanged` | `ComboBoxCustom` | L'élément choisi **change** (clic, code ou liaison), avec `e.RemovedItems` / `e.AddedItems` — l'événement `Selector` standard. | `SelectionChanged="MyMethod"` |
| `DropDownOpened` / `DropDownClosed` | `ComboBoxCustom` | La liste déroulante **s'ouvre / se ferme**. | `DropDownOpened="MyMethod"` |
| `SelectedDateChanged` | `DatePickerCustom` | La date choisie **change** (clic dans le calendrier, frappe, code ou liaison), avec l'ancienne et la nouvelle date (`null` = aucune date). | `SelectedDateChanged="MyMethod"` |
| `DisplayDateChanged` | `DatePickerCustom` | Le mois affiché par le calendrier **change** (flèches de navigation, code). | `DisplayDateChanged="MyMethod"` |
| `CalendarOpened` / `CalendarClosed` | `DatePickerCustom` | Le calendrier **s'ouvre / se ferme**. | `CalendarOpened="MyMethod"` |
| `Expanded` / `Collapsed` | `ExpanderCustom` | Le contenu **s'ouvre / se ferme** (clic sur l'en-tête ou code) — les événements `Expander` standard. | `Expanded="MyMethod"` |
| `PasswordChanged` | `PasswordBoxCustom` / `PasswordRevealCustom` | Le mot de passe **change** (frappe, collage ou code). L'événement ne porte aucun mot de passe : lisez `Password` dans votre gestionnaire. | `PasswordChanged="MyMethod"` |
| `IsPasswordRevealedChanged` | `PasswordRevealCustom` | Le mot de passe devient **visible / caché** (clic sur l'œil ou code). | `IsPasswordRevealedChanged="MyMethod"` |
| `ValueChanged` | `ProgressBarCustom` / `CircularProgressBarCustom` | La valeur **change** (code ou liaison), avec l'ancienne et la nouvelle valeur. | `ValueChanged="MyMethod"` |
| `SelectedFilePathChanged` | `FilePickerCustom` | Le chemin **change** (choix dans le dialogue, frappe ou code), avec l'ancien et le nouveau chemin. Contrairement à `FilePicked`, il se déclenche aussi pour un chemin tapé à la main. | `SelectedFilePathChanged="MyMethod"` |
| `Opened` | `ToastCustom` | Le toast **apparaît** (`IsOpen` mis à true). | `Opened="MyMethod"` |
| `DragCompleted` | `SliderCustom` | Vous **relâchez le pouce** après un glissement — une fois, à la fin du geste. Valeur finale dans `Value` ; `e.Canceled` dit si le glissement a été annulé. Les clics sur la piste et le clavier ne le lèvent pas. | `DragCompleted="MyMethod"` |
| `DragCompleted` | `RangeSliderCustom` | Vous **relâchez un pouce** après un glissement — une fois. `e.Thumb` dit quelle borne (`Lower` / `Upper`) ; valeurs finales dans `LowerValue` / `UpperValue`. | `DragCompleted="MyMethod"` |
| `ColorConfirmed` | `ColorPickerCustom` | Le Popup **se ferme avec un choix** (échantillon, curseurs, Hex, clic à l'extérieur, effacement) — une fois. `e.OldColor`/`e.NewColor`, `e.OldIsEmpty`/`e.IsEmpty`. Escape annule plutôt : la couleur d'ouverture est restaurée et aucun `ColorConfirmed` ne se déclenche. | `ColorConfirmed="MyMethod"` |
| `DropDownOpened` / `DropDownClosed` | `ColorPickerCustom` / `TimePickerCustom` | Le popup **s'ouvre / se ferme**. `DropDownClosed` est le moment « sauvegarder une fois ». | `DropDownClosed="MyMethod"` |
| `TagsChanged` | `TagBoxCustom` | La liste d'étiquettes **change** — ajout, retrait, remplacement, déplacement, ou `Tags.Clear()` / remplacement de toute la collection (`Reset`). `e.Action`, `e.AddedTags`, `e.RemovedTags`. | `TagsChanged="MyMethod"` |
| `PasteRefused` | `RichTextBoxCustom` / `TextBoxCustom` / `SearchBoxCustom` / `AutoCompleteBoxCustom` / `ComboBoxCustom` | Un collage ou un dépôt est **refusé en entier** par un plafond de la librairie (nouveau en v59) : capacité du champ (`e.Reason = FieldCapacity` — les surfaces texte brut du RichTextBox), plafond de taille (`GlobalLimit`), ou format bloqué/illisible (`FormatRefused`). Rien n'est inséré. `e.AttemptedLength` / `e.Capacity` portent les nombres, `e.IsDragDrop` distingue un dépôt d'un collage. Se déclenche exactement une fois par tentative refusée — jamais pour un collage accepté, un repli assaini, ou la troncature native `MaxLength`. Remonte (bubbles), donc un ancêtre peut l'observer. | `PasteRefused="MyMethod"` |

**Chargement sans les échos (nouveau en v56) :** chaque événement ci-dessus qui est levé depuis un changement de valeur peut être retenu pendant que vous chargez des données — enveloppez les définitions dans une portée `SilentUpdate` (voir [Chargement silencieux](concepts.md#silent-loading-silentupdate)). Les événements de geste (`DragCompleted`, `ColorConfirmed`, `FilePicked`, `Search`, `Click`…) et les événements hérités de WPF ne sont jamais supprimés.

**Observer les valeurs (nouveau en v54) :** chaque contrôle qui détient une valeur lève maintenant un vrai événement quand elle change (clavier, souris, code ou liaison), donc un projet qui n'utilise que la librairie peut réagir sans sondage. Les valeurs bornées (`NumericUpDownCustom.Value`, `RatingCustom.Value`, les bornes de `RangeSliderCustom`, `PaginationCustom.CurrentPage`, `SliderCustom.Value`…) sont *contraintes* à la manière de RangeBase : la valeur effective est limitée, mais votre liaison TwoWay n'est jamais détruite par la limitation, et les gestes internes (clics, glissements, frappe) écrivent toujours en retour dans votre source. La librairie respecte ses propriétés (`Minimum`, `Maximum`, masques…) et n'impose aucune validation de vitrine : les nombres négatifs, par exemple, restent possibles chaque fois que `Minimum` les permet.

```csharp
// Enter: start the search.
private void Recherche_Search(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}

// Click on the magnifier: the same action, with the mouse.
private void Recherche_SearchIconClicked(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}
```

La loupe affiche un curseur « main » quand la souris la survole : on voit qu'elle est cliquable.

---

<a id="validation-state"></a>
## État de validation

Les contrôles de saisie partagent un état de validation de style formulaires HTML.
`ValidationState` est `null` par défaut : la fonctionnalité est désactivée et ne prend
**aucun espace**. Définissez-le à `Normal`, `Error` ou `Success` et la
zone de message est allouée immédiatement, à la manière d'Expander : l'espace est
ajouté sous (ou au-dessus) le champ **sans jamais toucher à la taille du
champ** — un `Height` défini reste la hauteur du champ et le total devient
`Height + zone de message` ; de retour à `null`, l'espace est retiré.
Changer d'état ne déplace jamais la mise en page. Même logique pour
`PasswordRevealCustom.ShowPasswordStrength` : `True` alloue la
zone de barre de 12 px sous un champ qui garde sa taille exacte. En `Normal`, aucun message n'est affiché par défaut (la zone
reste réservée) ; définissez `ShowNormalValidationMessage="True"` pour en afficher
un là aussi. Sur les contrôles de mot de passe, `IsValid` (`CustomRegex`)
est le verdict seul : il n'est pas lié à `ValidationState` et
n'affiche aucun message — votre application définit elle-même l'état si elle veut un
affichage. `ValidationMessage` est le texte,
`ValidationMessagePosition` le met `Above` ou `Below` le champ,
et les couleurs sont de simples pinceaux exposés
(`ValidationErrorBrush`, `ValidationSuccessBrush`,
`ValidationMessageForeground`) : rien n'est câblé au thème automatiquement — en lier
un est votre choix, par ex.
`ValidationErrorBrush="{DynamicResource ThemeError}"`.

## MessageBoxCustom

La boîte de message classique, thématisée : même forme d'appel que la native,
mêmes enums `MessageBoxButton` / `MessageBoxImage` / `MessageBoxResult`,
mais elle suit le thème actif avec zéro configuration
(les pinceaux restent remplaçables) et est modale, centrée sur son propriétaire
(la fenêtre active par défaut).

```csharp
var result = MessageBoxCustom.Show("Delete this file?", "Confirm",
    MessageBoxButton.YesNo, MessageBoxImage.Question);
if (result == MessageBoxResult.Yes) { /* ... */ }
```

Tous les ensembles de boutons (OK, OK/Cancel, Yes/No, Yes/No/Cancel, Retry/Cancel,
Abort/Retry/Ignore), icônes avec leurs sons système, Enter = bouton
par défaut, Esc = Cancel/No, focus initial sur le bouton par défaut,
Ctrl+C copie le texte, le texte long grandit puis défile. Les étiquettes des boutons
suivent la culture de l'application ; `UiLanguage` les remplace par boîte. Le texte
brut n'est jamais interprété.

| Événement | Contrôle | Se déclenche quand... | En XAML |
| --- | --- | --- | --- |
| `Search` | `SearchBoxCustom` | Vous appuyez sur **Enter** dans la barre. | `Search="MyMethod"` |
| `SearchIconClicked` | `SearchBoxCustom` | Vous **cliquez sur la loupe**. Sa propre action, séparée de `Search` : vous y attachez ce que vous voulez (par ex. : lancer la recherche). | `SearchIconClicked="MyMethod"` |
| `SuggestionChosen` | `SearchBoxCustom` | Vous **choisissez une suggestion** dans la barre de recherche (clic ou Enter). `e.Suggestion` = l'objet choisi. Ne déclenche pas `Search` de lui-même. | `SuggestionChosen="MyMethod"` |
| `ValueChanged` | `RatingCustom` | Vous **cliquez sur une étoile** (ou flèches / code) : la note change, avec l'ancienne et la nouvelle valeur. | `ValueChanged="MyMethod"` |
| `FilePicked` | `FilePickerCustom` | Vous choisissez un fichier dans le dialogue (clic sur « Open » / « Save »). `e.FilePath` donne directement le chemin choisi (nouveau en v56). Non levé si vous annulez, non levé pour un chemin tapé à la main. | `FilePicked="MyMethod"` |
| `ColorChanged` | `ColorPickerCustom` | La couleur choisie **change** (palette, curseurs, champ Hex, code ou liaison), avec l'ancienne et la nouvelle couleur. | `ColorChanged="MyMethod"` |
| `TimeChanged` | `TimePickerCustom` | L'heure choisie **change** (flèches du sélecteur, saisie au clavier, flèches haut / bas dans le champ, ou code), avec l'ancienne et la nouvelle heure (`null` = aucune heure). | `TimeChanged="MyMethod"` |
| `TagAdded` | `TagBoxCustom` | Une étiquette est **ajoutée** (Enter / virgule dans le champ, `TryAddTag`, ou `Tags.Add` en code). `e.Tag` = l'étiquette ajoutée. | `TagAdded="MyMethod"` |
| `TagRemoved` | `TagBoxCustom` | Une étiquette est **retirée** (X sur la puce, Backspace sur le champ vide, ou `Tags.Remove` en code). `e.Tag` = l'étiquette retirée. `Tags.Clear()` ne lève pas `TagRemoved` un par un. | `TagRemoved="MyMethod"` |
| `Click` | `ToastCustom` | Vous **cliquez sur le toast** (partout sauf sur le X). Le clic ferme le toast juste après. | `Click="MyMethod"` |
| `Closed` | `ToastCustom` | Le toast **disparaît** (clic dessus, clic sur le X, fin de `Duration`, ou `IsOpen` mis à false en code). | `Closed="MyMethod"` |
| `SuggestionSelected` | `AutoCompleteBoxCustom` | Vous **choisissez une suggestion** (clic ou Enter sur celle en surbrillance). `e.Suggestion` = l'objet choisi. | `SuggestionSelected="MyMethod"` |
| `SelectionChanged` | `SegmentedControlCustom` | Le segment choisi **change** (clic, flèches, code ou changement de liste), avec l'ancien et le nouveau choix (`e.RemovedItems[0]` / `e.AddedItems[0]`). | `SelectionChanged="MyMethod"` |
| `LowerValueChanged` | `RangeSliderCustom` | La borne inférieure **change** (glissement du pouce inférieur, clic sur la piste, clavier, code ou liaison), avec l'ancienne et la nouvelle valeur (limitée entre `Minimum` et `UpperValue`). | `LowerValueChanged="MyMethod"` |
| `UpperValueChanged` | `RangeSliderCustom` | La borne supérieure **change** (glissement du pouce supérieur, clic sur la piste, clavier, code ou liaison), avec l'ancienne et la nouvelle valeur (limitée entre `LowerValue` et `Maximum`). | `UpperValueChanged="MyMethod"` |
| `PageChanged` | `PaginationCustom` | Vous **cliquez sur un numéro ou un bouton de navigation** (ou flèches / code) : la page change, avec l'ancienne et la nouvelle page. | `PageChanged="MyMethod"` |
| `TextChanged` | `RichTextBoxCustom` | Le texte **change** (frappe, collage, code ou effacement). | `TextChanged="MyMethod"` |
| `LinkClicked` | `RichTextBoxCustom` | Un vrai lien hypertexte est **cliqué** (nouveau en v0.1.60). `e.Url` + `e.LinkText` portent la cible et le texte affiché ; la librairie ne navigue jamais d'elle-même — votre gestionnaire décide (ouvrir un navigateur, router à l'interne, ignorer). Un texte brut qui ressemble simplement à une URL ne le lève pas. | `LinkClicked="MyMethod"` |
| `FilesDropped` | `FilePickerCustom` | Des fichiers sont **déposés** sur le champ (nouveau en v0.1.60, nécessite `AllowDrop="True"`). Levé *avant* que le chemin soit défini : `e.FilePaths` liste les chemins déposés, `e.Handled = true` met un veto au dépôt — validez les extensions/la politique dans votre gestionnaire, la librairie ne filtre rien. | `FilesDropped="MyMethod"` |
| `SelectionChanged` | `RichTextBoxCustom` | La **sélection ou le curseur bouge**. | `SelectionChanged="MyMethod"` |
| `ValueChanged` | `NumericUpDownCustom` | La valeur **change** (frappe, boutons, molette, flèches, code ou liaison), avec l'ancienne et la nouvelle valeur (contrainte entre `Minimum` et `Maximum`). Les valeurs négatives fonctionnent quand `Minimum` les permet. | `ValueChanged="MyMethod"` |
| `SelectionChanged` | `ComboBoxCustom` | L'élément choisi **change** (clic, code ou liaison), avec `e.RemovedItems` / `e.AddedItems` — l'événement `Selector` standard. | `SelectionChanged="MyMethod"` |
| `DropDownOpened` / `DropDownClosed` | `ComboBoxCustom` | La liste déroulante **s'ouvre / se ferme**. | `DropDownOpened="MyMethod"` |
| `SelectedDateChanged` | `DatePickerCustom` | La date choisie **change** (clic dans le calendrier, frappe, code ou liaison), avec l'ancienne et la nouvelle date (`null` = aucune date). | `SelectedDateChanged="MyMethod"` |
| `DisplayDateChanged` | `DatePickerCustom` | Le mois affiché par le calendrier **change** (flèches de navigation, code). | `DisplayDateChanged="MyMethod"` |
| `CalendarOpened` / `CalendarClosed` | `DatePickerCustom` | Le calendrier **s'ouvre / se ferme**. | `CalendarOpened="MyMethod"` |
| `Expanded` / `Collapsed` | `ExpanderCustom` | Le contenu **s'ouvre / se ferme** (clic sur l'en-tête ou code) — les événements `Expander` standard. | `Expanded="MyMethod"` |
| `PasswordChanged` | `PasswordBoxCustom` / `PasswordRevealCustom` | Le mot de passe **change** (frappe, collage ou code). L'événement ne porte aucun mot de passe : lisez `Password` dans votre gestionnaire. | `PasswordChanged="MyMethod"` |
| `IsPasswordRevealedChanged` | `PasswordRevealCustom` | Le mot de passe devient **visible / caché** (clic sur l'œil ou code). | `IsPasswordRevealedChanged="MyMethod"` |
| `ValueChanged` | `ProgressBarCustom` / `CircularProgressBarCustom` | La valeur **change** (code ou liaison), avec l'ancienne et la nouvelle valeur. | `ValueChanged="MyMethod"` |
| `SelectedFilePathChanged` | `FilePickerCustom` | Le chemin **change** (choix dans le dialogue, frappe ou code), avec l'ancien et le nouveau chemin. Contrairement à `FilePicked`, il se déclenche aussi pour un chemin tapé à la main. | `SelectedFilePathChanged="MyMethod"` |
| `Opened` | `ToastCustom` | Le toast **apparaît** (`IsOpen` mis à true). | `Opened="MyMethod"` |
| `DragCompleted` | `SliderCustom` | Vous **relâchez le pouce** après un glissement — une fois, à la fin du geste. Valeur finale dans `Value` ; `e.Canceled` dit si le glissement a été annulé. Les clics sur la piste et le clavier ne le lèvent pas. | `DragCompleted="MyMethod"` |
| `DragCompleted` | `RangeSliderCustom` | Vous **relâchez un pouce** après un glissement — une fois. `e.Thumb` dit quelle borne (`Lower` / `Upper`) ; valeurs finales dans `LowerValue` / `UpperValue`. | `DragCompleted="MyMethod"` |
| `ColorConfirmed` | `ColorPickerCustom` | Le Popup **se ferme avec un choix** (échantillon, curseurs, Hex, clic à l'extérieur, effacement) — une fois. `e.OldColor`/`e.NewColor`, `e.OldIsEmpty`/`e.IsEmpty`. Escape annule plutôt : la couleur d'ouverture est restaurée et aucun `ColorConfirmed` ne se déclenche. | `ColorConfirmed="MyMethod"` |
| `DropDownOpened` / `DropDownClosed` | `ColorPickerCustom` / `TimePickerCustom` | Le popup **s'ouvre / se ferme**. `DropDownClosed` est le moment « sauvegarder une fois ». | `DropDownClosed="MyMethod"` |
| `TagsChanged` | `TagBoxCustom` | La liste d'étiquettes **change** — ajout, retrait, remplacement, déplacement, ou `Tags.Clear()` / remplacement de toute la collection (`Reset`). `e.Action`, `e.AddedTags`, `e.RemovedTags`. | `TagsChanged="MyMethod"` |
| `PasteRefused` | `RichTextBoxCustom` / `TextBoxCustom` / `SearchBoxCustom` / `AutoCompleteBoxCustom` / `ComboBoxCustom` | Un collage ou un dépôt est **refusé en entier** par un plafond de la librairie (nouveau en v59) : capacité du champ (`e.Reason = FieldCapacity` — les surfaces texte brut du RichTextBox), plafond de taille (`GlobalLimit`), ou format bloqué/illisible (`FormatRefused`). Rien n'est inséré. `e.AttemptedLength` / `e.Capacity` portent les nombres, `e.IsDragDrop` distingue un dépôt d'un collage. Se déclenche exactement une fois par tentative refusée — jamais pour un collage accepté, un repli assaini, ou la troncature native `MaxLength`. Remonte (bubbles), donc un ancêtre peut l'observer. | `PasteRefused="MyMethod"` |

**Chargement sans les échos (nouveau en v56) :** chaque événement ci-dessus qui est levé depuis un changement de valeur peut être retenu pendant que vous chargez des données — enveloppez les définitions dans une portée `SilentUpdate` (voir [Chargement silencieux](concepts.md#silent-loading-silentupdate)). Les événements de geste (`DragCompleted`, `ColorConfirmed`, `FilePicked`, `Search`, `Click`…) et les événements hérités de WPF ne sont jamais supprimés.

**Observer les valeurs (nouveau en v54) :** chaque contrôle qui détient une valeur lève maintenant un vrai événement quand elle change (clavier, souris, code ou liaison), donc un projet qui n'utilise que la librairie peut réagir sans sondage. Les valeurs bornées (`NumericUpDownCustom.Value`, `RatingCustom.Value`, les bornes de `RangeSliderCustom`, `PaginationCustom.CurrentPage`, `SliderCustom.Value`…) sont *contraintes* à la manière de RangeBase : la valeur effective est limitée, mais votre liaison TwoWay n'est jamais détruite par la limitation, et les gestes internes (clics, glissements, frappe) écrivent toujours en retour dans votre source. La librairie respecte ses propriétés (`Minimum`, `Maximum`, masques…) et n'impose aucune validation de vitrine : les nombres négatifs, par exemple, restent possibles chaque fois que `Minimum` les permet.

```csharp
// Enter: start the search.
private void Recherche_Search(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}

// Click on the magnifier: the same action, with the mouse.
private void Recherche_SearchIconClicked(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}
```

La loupe affiche un curseur « main » quand la souris la survole : on voit qu'elle est cliquable.

---

---

[← Index de la documentation](../../README.fr.md) · [README du projet](../../README.fr.md)
