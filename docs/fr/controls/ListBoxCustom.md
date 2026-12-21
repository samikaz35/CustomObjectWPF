**[English](../../controls/ListBoxCustom.md)** · Français

# ListBoxCustom

Une liste. La sélection est stylée, et les lignes peuvent contenir n'importe quoi (du texte, ou même des cartes).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` | La liste des éléments (base WPF). |
| `SelectedItem` | `object` | `null` | L'élément choisi (base WPF, liable). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis de la liste. |
| `ItemCornerRadius` | `CornerRadius` | `8` | Les coins arrondis de chaque ligne. |
| `SelectedItemBackground` | `Brush` | cyan `#FF00D1FF` | Le fond de la ligne choisie. |
| `SelectedItemForeground` | `Brush` | noir | Le texte de la ligne choisie. |
| `SelectedItemBorderBrush` | `Brush` | cyan `#FF00D1FF` | La bordure de la ligne choisie. |
| `EmptyText` | `string` | `""` (rien) | Le texte affiché au centre quand la liste est vide (par ex. : « Aucun élément »). Vide = rien ne s'affiche. |
| `EmptyContent` | `object` | `null` (rien) | État vide riche (nouveau en v0.1.60) : n'importe quel contenu (texte, panneau, bouton…) affiché au centre quand la liste est vide. Gagne sur `EmptyText` quand il est non null ; détaché dès que des éléments arrivent. Optionnel — `null` (défaut) n'affiche rien de plus. |
| `EmptyContentTemplate` | `DataTemplate` | `null` | Modèle pour `EmptyContent` quand c'est une donnée plutôt qu'un visuel. |
| `ItemBadgeTextPath` | `string` | `null` (pas de Badge par ligne) | Le chemin de propriété sur **chaque élément** qui donne le texte du Badge de sa ligne (nouveau en v56) — chaque ligne affiche son propre Badge (même aspect que le Badge du contrôle), lié à ce chemin sur les données de la ligne. Valeur `null` = pas de Badge sur cette ligne ; toute autre valeur = le texte (un chemin vide ou composé uniquement d'espaces signifie pas de Badge par ligne du tout — corrigé en v58, avant il affichait le `ToString` de l'élément) (un nombre s'affiche tel quel — utilisez `null`, pas `0`, pour masquer un compteur). Les chemins imbriqués fonctionnent (`"Badge.Texte"`). Les pinceaux et le coin viennent de `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` / `BadgePosition` du contrôle. Un chemin invalide laisse simplement les Badges masqués. Limite : les Badges par ligne vivent dans le modèle de ligne par défaut — remplacer `ItemContainerStyle` par le vôtre les retire. |
| `ItemHoverBackground` | `Brush` | `null` (= bleu clair `#FFE5F1FB`) | Le fond de la ligne pendant que la souris la survole (nouveau en v58). `null` garde le bleu clair historique ; définissez-le par thème (par ex. `{DynamicResource ThemeSurface}`) pour les fenêtres sombres. |
| `ScrollBarThumbBrush` / `ScrollBarTrackBrush` / `ScrollBarHoverBrush` / `ScrollBarPressedBrush` / `ScrollBarWidth` / `ScrollBarCornerRadius` / `ScrollBarOpacity` / `ShowArrowButtons` / `ScrollBarTrackCornerRadius` / `ScrollBarArrowBackground` / `ScrollBarArrowHoverBackground` / `ScrollBarArrowForeground` | `Brush` / `double` / `CornerRadius` / `bool` | mêmes que `ScrollViewerCustom` | La barre de défilement de la liste — les mêmes 12 propriétés que `ScrollViewerCustom` (curseur, piste, survol, appui, largeur, coins, opacité, flèches, coins de piste, couleurs de flèche), mêmes noms et défauts. Voir [ScrollViewerCustom](ScrollViewerCustom.md) pour les détails. |
| `WheelScrollEnabled` | `bool` | `True` | L'arbitrage de molette en tunnel de la librairie pour cette liste (même contrat que `ScrollViewerCustom`) : `False` laisse la molette au comportement natif de base. Voir le contrat 17. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

Survoler une ligne affiche un fond bleu très clair et le texte devient **noir** (lisible sur le fond clair, même si le texte de la liste est blanc, comme la navigation). **Quand vous survolez une ligne déjà sélectionnée, sa sélection reste** (son fond et son texte) : le survol ne masque jamais la sélection, donc un texte blanc sur fond bleu foncé reste lisible.

```xml
<ListBoxCustom Width="320" Height="180" SelectedItem="Code">
    <ListBoxItem>Documents</ListBoxItem>
    <ListBoxItem>Images</ListBoxItem>
    <ListBoxItem>Code</ListBoxItem>
</ListBoxCustom>
```

**Des cartes dans la liste** (bon à savoir) : les lignes peuvent contenir des `CardCustom` — le contenu d'une ligne peut être n'importe quoi, et `SelectedItem` vous donne directement l'objet sélectionné.

```xml
<ListBoxCustom Width="320">
    <ListBoxItem><CardCustom Title="Rapport.docx" CornerRadius="8" /></ListBoxItem>
    <ListBoxItem><CardCustom Title="Budget.xlsx" CornerRadius="8" /></ListBoxItem>
</ListBoxCustom>
```

---

[SliderCustom](SliderCustom.md) · [Tous les contrôles](README.md) · [TextBoxCustom](TextBoxCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
