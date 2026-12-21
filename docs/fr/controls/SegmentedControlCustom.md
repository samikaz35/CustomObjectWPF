**[English](../../controls/SegmentedControlCustom.md)** · Français

# SegmentedControlCustom

Des boutons collés ensemble, un actif à la fois : un filtre (Jour / Semaine /
Mois, Tous / Actifs / Archivés), un choix de vue, une taille (S / M / L).
Le segment actif prend `SelectedBackground` (cyan par défaut), les autres
gardent `Background` (blanc par défaut). Clic = sélection, flèches /
Home / End au clavier. Les segments se partagent la largeur (ou la
hauteur, à la verticale) également. Les items viennent de `ItemsSource`
Un segment peut aussi contenir une image : un `SegmentedItem` `{ Text, Image }` montre l'image à gauche et le texte à droite (image seule ou texte seul, ça marche aussi) — la taille se règle avec `ImageSize` (20 par défaut), l'écart image/texte avec `ImageSpacing` (8 par défaut).
(tableau, `List`, `ObservableCollection`…) ou d'enfants écrits directement
en XAML (`Items`, par ex. : `<sys:String>Day</sys:String>` avec
`xmlns:sys="clr-namespace:System;assembly=mscorlib"` sur la fenêtre).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` (= `Items`) | La liste des segments (chaînes ou objets). Changer la liste reconstruit les segments ; la sélection est bornée à la nouvelle liste (le segment à l'index borné devient actif). |
| `Items` | `ObservableCollection<object>` | (vide) | Segments écrits directement en XAML (enfants du contrôle). Ignoré quand `ItemsSource` est défini. |
| `SelectedItem` | `object` | `null` (= aucun) | L'item choisi (liable dans les deux sens). Définir un item qui n'est pas dans la liste (une fois les items connus) laisse la sélection inchangée — `SelectedItem` revient au segment actif, aucun événement. Défini avant l'arrivée des items (XAML), il est résolu quand ils arrivent. |
| `SelectedIndex` | `int` | `0` (= premier segment) | L'index du segment choisi (0 = premier, liable dans les deux sens). **Défaut changé en v56** : le premier segment est actif au démarrage (avant, `-1` = aucun jusqu'à ce que le code définisse l'index). Borné à `[0, count-1]` dès qu'il existe des segments — définir `-1` ou un index trop grand donne le segment borné, jamais « aucun » ; `-1` seulement pendant que la liste est vide. Un `SelectedIndex` écrit en XAML (lu avant les enfants) est gardé en attente et appliqué quand les segments arrivent, avec un seul `SelectionChanged`. Le défaut 0 et le seul `SelectionChanged` de démarrage sont un comportement confirmé (v57) : votre gestionnaire apprend le segment de départ au chargement. Les index hors limites sont bornés ici, là où `ComboBoxCustom` efface — chaque contrôle garde son précédent WPF. |
| `DisplayMemberPath` | `string` | `null` (= `ToString()`) | La propriété à montrer pour chaque item (propriété WPF de base, comme `ComboBoxCustom`). |
| `SelectedBackground` | `Brush` | `null` (= cyan `#FF00D1FF`) | Le fond du segment actif. |
| `SelectedForeground` | `Brush` | `null` (= noir) | Le texte du segment actif. |
| `HoverBackground` | `Brush` | `null` (= aucun changement) | Le fond d'un segment au survol (segments inactifs seulement). |
| `Background` / `Foreground` | `Brush` | Blanc / noir | Le fond et le texte des segments NON sélectionnés (propriétés héritées de `Control`). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du groupe — les coins EXTÉRIEURS seulement (les coins intérieurs restent carrés quand les segments sont collés ensemble). Avec `SegmentSpacing` > 0, chaque segment récupère le `CornerRadius` complet. |
| `SegmentSpacing` | `double` | `0` (= collés) | L'espacement entre deux segments, en px. À 0, un fin séparateur de 1 px sépare deux segments. |
| `Orientation` | `Orientation` | `Horizontal` | La direction des segments : `Horizontal` (côte à côte) ou `Vertical` (empilés). |
| `Padding` | `Thickness` | `12,6,12,6` | La marge interne de CHAQUE segment (propriété héritée de `Control` — il n'y a pas de `SegmentPadding` propre). |
| `FontSize` | `double` | `12` (système) | La taille du texte des segments (propriété héritée de `Control`). |
| `ImageSize` | `double` | `20` | La taille de l'image des segments, en px (boîte carrée, proportions gardées). Utile seulement avec des `SegmentedItem` qui ont une `Image`. |
| `ImageSpacing` | `double` | `8` | L'écart entre l'image et le texte d'un segment, en px. Utile seulement avec des `SegmentedItem` qui ont une image ET un texte. |
| `SegmentedItem` | classe (`DependencyObject`) | `Text` + `Image` | Un segment avec image et/ou texte : image à gauche, texte à droite (chaînes seules = texte, comme avant). `Image` est un `ImageSource` (un chemin en XAML se convertit tout seul). `DisplayMemberPath` ne s'applique pas à `SegmentedItem`. Depuis la v56, `Text` et `Image` sont des **propriétés de dépendance** : `Text="{DynamicResource myKey}"` suit un changement de langue en direct, et les deux sont liables — les segments n'ont plus besoin d'être reconstruits en code quand la langue change. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `#FF00D1FF` | Le halo autour de tout le groupe (sur la couche de fond, le texte reste net). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

**Événement :** `SelectionChanged` — déclenché quand la sélection change (clic, clavier, code ou changement de liste), avec l'ancien et le nouveau choix (`e.RemovedItems[0]` / `e.AddedItems[0]` — une liste vide quand il n'y en a pas). C'est l'événement WPF standard (le même que `ListBox` / `ComboBox`). Déclenché une fois par changement (recliquer le segment actif ne déclenche rien).

**Sélection définie avant les items — exprès :** en XAML, les attributs sont appliqués AVANT les enfants, donc `SelectedIndex="1"` ou `SelectedItem="Week"` arrive quand la liste est encore vide. La demande n'est pas perdue : elle est gardée et appliquée dès que les items arrivent. De même, `SelectedItem` défini en code avant `ItemsSource` est résolu quand `ItemsSource` arrive.

**Segments traduisibles** (nouveau en v56) : déclarez des `SegmentedItem` comme ressources avec des textes `{DynamicResource}` et liez `ItemsSource` à eux — un changement de langue retraduit les segments en place, aucun code de reconstruction :

```xml
<Window.Resources>
    <SegmentedItem x:Key="segDay" Text="{DynamicResource Day}" />
    <SegmentedItem x:Key="segWeek" Text="{DynamicResource Week}" />
</Window.Resources>
<SegmentedControlCustom>
    <SegmentedControlCustom.ItemsSource>
        <x:Array Type="{x:Type SegmentedItem}">
            <StaticResource ResourceKey="segDay" />
            <StaticResource ResourceKey="segWeek" />
        </x:Array>
    </SegmentedControlCustom.ItemsSource>
</SegmentedControlCustom>
```

**Ce que le contrôle n'a délibérément PAS (RA4.5.a) :** pas de `Watermark` (rien à taper) ; pas de `IsReadOnly` (la sélection n'est pas une saisie — `IsEnabled="False"` suffit à la geler) ; pas de `PressedBackground` (le clic sélectionne immédiatement, un fond « appuyé » ne se montrerait qu'un instant) ; pas de `SegmentPadding` propre (le `Padding` hérité sert de marge interne à chaque segment) ; pas de `FocusedBorderBrush` (aucun champ à encadrer au focus — le focus clavier n'a pas de visuel propre pour l'instant, voir les questions ouvertes).

```xml
<SegmentedControlCustom SelectedIndex="1"
                        xmlns:sys="clr-namespace:System;assembly=mscorlib">
    <sys:String>Jour</sys:String>
    <sys:String>Semaine</sys:String>
    <sys:String>Mois</sys:String>
</SegmentedControlCustom>
<SegmentedControlCustom x:Name="seg" ItemsSource="{Binding Periodes}" SelectedItem="{Binding PeriodeChoisie}" SelectionChanged="Seg_SelectionChanged" />
```

**Lire / définir la valeur en code-behind :**

```csharp
int index = seg.SelectedIndex;            // lire
object? choix = seg.SelectedItem;         // lire
seg.SelectedIndex = 2;                    // écrire (the segments follow)
seg.SelectionChanged += (s, e) =>
{
    if (e.AddedItems.Count == 0) return;  // selection cleared
    string nouveau = (string)e.AddedItems[0];
};
```

**Cas d'utilisation — filtre de liste :** un `SegmentedControlCustom` (Tous / Actifs / Archivés) + une liste en dessous ; dans le gestionnaire `SelectionChanged`, on refiltre la liste par `(string)e.AddedItems[0]`. Voir la page `SegmentedControlCustom` de la vitrine (carte « Filtre de liste »). **Cas d'utilisation — changement de vue :** Jour / Semaine / Mois + un texte (ou un panneau) en dessous qui change avec le choix. Voir la carte « Filtre Jour / Semaine / Mois ».

---

[AutoCompleteBoxCustom](AutoCompleteBoxCustom.md) · [Tous les contrôles](README.md) · [ScrollViewerCustom](ScrollViewerCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
