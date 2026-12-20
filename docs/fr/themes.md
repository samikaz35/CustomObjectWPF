**[English](../themes.md)** · Français

# Thèmes

Neuf thèmes intégrés, thèmes personnalisés, clonage, et transitions optionnelles par interpolation ou par vague en goutte d'eau.

## Le système de thèmes (ThemeManager)

La librairie fournit le **système** ; les **thèmes appartiennent à votre application** (le principe du projet, 2026-12-01). `ThemeManager` tient un registre d'objets `Theme` nommés (10 pinceaux chacun) et en applique un en installant ses pinceaux comme dictionnaire fusionné dans `Application.Current.Resources` sous 10 clés fixes — tout ce qui y est lié avec `{DynamicResource}` suit le changement instantanément. Les thèmes sont donc **à l'échelle de l'application** : chaque fenêtre partage le thème actif, et les thèmes `ThemeManager` par fenêtre ne sont pas pris en charge (une fenêtre peut toujours remplacer des pinceaux individuels localement, mais `ApplyTheme` change les clés partagées pour toutes les fenêtres). Les 10 clés appartiennent à `ThemeManager` : une entrée de clé de thème écrite directement dans `Application.Current.Resources` est écrasée par le prochain `ApplyTheme` (personnaliser une couleur avec `CloneTheme` + `RegisterTheme` à la place) :

| Clé de ressource | Propriété `Theme` | Rôle |
| --- | --- | --- |
| `ThemeBackground` | `Background` | Fond de fenêtre |
| `ThemeSurface` | `Surface` | Fond des cartes / panneaux |
| `ThemeForeground` | `Foreground` | Texte principal |
| `ThemeForegroundSecondary` | `ForegroundSecondary` | Texte secondaire (aide, détails) |
| `ThemeAccent` | `Accent` | Accent (sélection, survol, liens) |
| `ThemeAccentForeground` | `AccentForeground` | Texte sur l'accent |
| `ThemeBorder` | `Border` | Bordures |
| `ThemeError` | `Error` | Couleur d'erreur |
| `ThemeSuccess` | `Success` | Couleur de succès |
| `ThemeWarning` | `Warning` | Couleur d'avertissement |

Les contrôles de la librairie gardent leurs propres valeurs par défaut neutres (fond blanc, texte noir) — un thème ne leur impose rien. Vous utilisez les clés là où *votre* application les veut (fond de fenêtre, styles de panneau, liaisons de données `Background`/`Foreground` des contrôles…). Neuf thèmes intégrés sont livrés avec la librairie (`Light`, `Dark`, `Green`, `Sunset`, `Ocean`, `Violet`, `Sakura`, `Crimson`, `Neon`) : des thèmes personnalisés prêts à l'emploi, enregistrés d'emblée et appliqués par nom (`ThemeManager.ApplyTheme("Green")`). Ce sont des points de départ que vous pouvez cloner et ajuster (`CloneTheme`), pas une apparence imposée à votre application.

**Dictionnaire `App.xaml` requis** : le designer de Visual Studio n'exécute pas `ApplyTheme`, donc sans les 10 clés dans `App.xaml`, il ne peut pas résoudre les clés de thème comme `{DynamicResource ThemeBackground}` dans vos fenêtres (erreurs de designer), et le premier rendu avant l'exécution d'`ApplyTheme` n'a aucun pinceau de thème. Déclarer le dictionnaire une fois (valeurs Light ci-dessous ; à l'exécution, le premier `ApplyTheme` remplace ces entrées directes par son dictionnaire de thème fusionné — le designer continue d'utiliser les valeurs d'`App.xaml`) :

```xml
<Application x:Class="MonApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="MainWindow.xaml">
    <Application.Resources>
        <SolidColorBrush x:Key="ThemeBackground" Color="White" />
        <SolidColorBrush x:Key="ThemeSurface" Color="#FFF2F2F2" />
        <SolidColorBrush x:Key="ThemeForeground" Color="Black" />
        <SolidColorBrush x:Key="ThemeForegroundSecondary" Color="#FF666666" />
        <SolidColorBrush x:Key="ThemeAccent" Color="#FF007A99" />
        <SolidColorBrush x:Key="ThemeAccentForeground" Color="White" />
        <SolidColorBrush x:Key="ThemeBorder" Color="#FFCCCCCC" />
        <SolidColorBrush x:Key="ThemeError" Color="#FFE53935" />
        <SolidColorBrush x:Key="ThemeSuccess" Color="#FF43A047" />
        <SolidColorBrush x:Key="ThemeWarning" Color="#FFFB8C00" />
    </Application.Resources>
</Application>
```

Ensuite, en code (thread UI) :

```csharp
ThemeManager.ApplyTheme("Dark");            // by name (case-insensitive); false if unknown
ThemeManager.DefaultTheme;                  // the built-in Light theme (new in v58)
ThemeManager.RegisterTheme("Perso", monTheme); // add/replace a theme in the registry
ThemeManager.ApplyTheme(monTheme);          // apply a Theme object directly
ThemeManager.ThemeChanged += (s, e) => { /* e.OldTheme, e.NewTheme, e.Name */ };
ThemeManager.ThemeChanging += (s, e) => { /* before the switch; e.Cancel = true vetoes it */ };
```

**Cloner un thème et l'ajuster** (nouveau en v56) — partir d'un thème livré et ne changer que ce que vous voulez (une base sombre + votre accent, par exemple). `Theme.Clone()` copie le nom et les 10 pinceaux (les pinceaux non figés sont copiés en profondeur, donc modifier la copie ne touche jamais l'original) ; `ThemeManager.CloneTheme(name)` retourne une telle copie d'un thème enregistré, ou `null` si le nom est inconnu. Le clonage n'enregistre rien : vous enregistrez la copie sous votre propre nom. Le clone **garde le `Name` d'origine** (confirmé en v57) : c'est le même thème jusqu'à ce que vous le renommiez, comme dans l'exemple ci-dessous.

**Retirer ou remplacer le thème actif (v58)** : `RemoveTheme` sur le thème actuellement appliqué retombe immédiatement sur `DefaultTheme` (le Light intégré) au lieu de laisser les anciens pinceaux à l'écran, et réenregistrer un thème sous le nom actif l'applique tout de suite. La fenêtre montre toujours un vrai thème enregistré.

```csharp
Theme? perso = ThemeManager.CloneTheme("Dark");
if (perso != null)
{
    perso.Name = "Perso";
    perso.Accent = new SolidColorBrush(Color.FromRgb(0x7F, 0x07, 0x99));
    ThemeManager.RegisterTheme("Perso", perso);
    ThemeManager.ApplyTheme("Perso");
}
```

**Contrats (durcis le 2026-12-06)** : les recherches par nom ne lèvent jamais d'exception — `ApplyTheme` avec un nom inconnu, null ou vide retourne `false` et ne change rien, `CloneTheme` retourne `null`, `UnregisterTheme` retourne `false` ; les surcharges objet lèvent `ArgumentNullException`/`ArgumentException` sur une entrée null. La correspondance des noms est insensible à la casse et `CurrentName` rapporte la casse du registre (`ApplyTheme("dark")` → `"Dark"`). `{StaticResource ThemeBackground}` se résout une fois au chargement du XAML et reste figé — utiliser `{DynamicResource}` (ou `SetResourceReference`) pour tout ce qui doit suivre les changements de thème. Appeler `ApplyTheme` depuis un gestionnaire `ThemeChanged` est sûr : réappliquer le thème en cours d'annonce est un no-op, appliquer un autre thème le met en file (appliqué et annoncé après la fin de l'événement en cours), et la file est plafonnée à 100 changements par appel externe pour qu'un gestionnaire ping-pong ne puisse pas geler le processus. Un gestionnaire `ThemeChanged` qui lève une exception ne bloque plus les autres gestionnaires : chaque gestionnaire s'exécute, puis la première exception est relancée à l'appelant avec le thème déjà appliqué. `ApplyTheme` depuis un gestionnaire de mise en page comme `SizeChanged` est sûr (l'invalidation des ressources met la mise en page en file, elle ne la force pas ; réappliquer le même thème ne produit aucune vague d'invalidation) — tout de même, ne pas changer de thème en boucle depuis `Measure`/`Arrange`. Appeler `ApplyTheme` avant que l'`Application` n'existe enregistre le thème et installe ses ressources dès que l'application commence à pomper les messages. Si votre code retire le dictionnaire fusionné du thème de `Application.Resources.MergedDictionaries`, le prochain `ApplyTheme` le réinstalle ; les entrées étrangères que vous avez placées dans ce dictionnaire (tout type de clé, y compris les styles à clé `Type`) sont reportées à chaque changement, tandis que les 10 clés de thème appartiennent toujours à `ThemeManager`. Modifier en place les propriétés pinceau d'un thème enregistré ne met pas à jour les ressources installées tant que vous ne le réappliquez pas (ou ne le réenregistrez pas sous le nom actif, ce qui l'applique immédiatement).

---

[← Index de la documentation](../../README.fr.md) · [README du projet](../../README.fr.md)
