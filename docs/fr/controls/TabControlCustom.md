**[English](../../controls/TabControlCustom.md)** · Français

## TabControlCustom

Des onglets : une barre d'onglets + une zone de contenu. C'est un vrai `TabControl` WPF en dessous (tout le comportement est hérité : `Items`, `SelectedIndex` / `SelectedItem`, `SelectionChanged`, clavier/flèches) — seul le style est refait.

**Comment ça marche** : on ajoute des onglets en XAML avec `<TabItem Header="...">...</TabItem>`. L'onglet sélectionné s'affiche, les autres sont cachés. Pour changer d'onglet en code : `SelectedIndex = 1;` (0 = le premier) ou `SelectedItem = monOnglet;`. `TabPosition` met la barre en haut (`Top`, défaut), en bas (`Bottom`), à gauche (`Left`) ou à droite (`Right`) — à gauche et à droite, les onglets sont verticaux. Les en-têtes d'onglet sont protégés contre les objets d'en-tête hostiles (un `ToString()` qui lance une exception ne peut pas planter la mise en page) ; définir un `HeaderTemplate` sur un `TabItem` explicite — en XAML ou dynamiquement en code — fait gagner le template proprement, sans trace de liaison de données dans la sortie Visual Studio (le sélecteur protégé est retiré avant que le template atteigne le présentateur d'en-tête, et restauré quand le template est retiré).

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `TabPosition` | `TabPosition` | `Top` | La position de la barre d'onglets : `Top` / `Bottom` / `Left` / `Right` (comme `Visibility` : options prédéfinies). |
| `TabCornerRadius` | `CornerRadius` | `8` | Les coins arrondis des onglets et de la zone de contenu. |
| `SelectedTabBackground` | `Brush` | Cyan `#FF00D1FF` | Le fond de l'onglet sélectionné. |
| `SelectedTabForeground` | `Brush` | Noir | Le texte de l'onglet sélectionné. |
| `UnselectedTabBackground` | `Brush` | `#FF2D2D2D` | Le fond des onglets non sélectionnés. |
| `UnselectedTabForeground` | `Brush` | Blanc | Le texte des onglets non sélectionnés. |
| `TabBorderBrush` | `Brush` | `#FF404040` | La bordure des onglets. |
| `ContentBackground` | `Brush` | Blanc | Le fond de la zone de contenu. |
| `ContentBorderBrush` | `Brush` | `#FF404040` | La bordure de la zone de contenu. |
| `TabPadding` | `Thickness` | `12,6` | La marge interne de chaque onglet. |
| `TabFontSize` | `double` | `14` | La taille du texte des onglets. |
| `TabFontWeight` | `FontWeight` | `Normal` | La graisse du texte des onglets (`Normal`, `Bold`, `SemiBold`…). |
| `TabHeight` | `double` | `32` | La hauteur des onglets, en px. Les onglets ne sont plus coupés. |
| `TabBackground` | `Brush` | `null` (transparent) | Le fond de la barre d'onglets. `null` est vraiment transparent depuis la v58 (avant, un repli blanc peignait derrière les onglets). |
| `CornerRadius` | `CornerRadius?` | `null` | Un seul rayon pour les coins extérieurs (nouveau en v58) : quand il est défini, il gagne sur `TabCornerRadius` pour le cadre extérieur ; `null` = `TabCornerRadius` commande. |
| `TabSpacing` | `double` | `4` | L'espace entre deux onglets, en px, **dans la direction de la barre** : à gauche et à droite de chaque onglet en `Top` / `Bottom`, en haut et en bas en `Left` / `Right` (la taille des onglets n'est pas touchée, ils ne sont plus coupés). |
| `SelectedTabBorderBrush` | `Brush` | `null` (= `TabBorderBrush`) | La bordure de l'onglet sélectionné. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | Le halo (sur la zone de contenu, pas sur les onglets). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

```xml
<custom:TabControlCustom TabPosition="Top" SelectedTabBackground="#FF00D1FF">
    <TabItem Header="Home">
        <TextBlock Text="Welcome to the home page." />
    </TabItem>
    <TabItem Header="Settings">
        <TextBlock Text="Here, the settings." />
    </TabItem>
</custom:TabControlCustom>
```

---

[DatePickerCustom](DatePickerCustom.md) · [Tous les contrôles](README.md) · [ExpanderCustom](ExpanderCustom.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
