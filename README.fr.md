# CustomObjectWPF

[![Version](https://img.shields.io/badge/version-v0.2.11-blue)](docs/fr/version-history.md)
[![.NET](https://img.shields.io/badge/.NET%20Framework%204.7.2%20%7C%20Core%203.1%20%7C%206%20%7C%208%20%7C%2010-512BD4)](docs/fr/getting-started.md#prerequisites)
[![Plateforme](https://img.shields.io/badge/plateforme-Windows%20WPF-0078D4)](docs/fr/getting-started.md)
[![Licence : Unlicense](https://img.shields.io/badge/licence-Unlicense-green)](LICENSE)
[![English](https://img.shields.io/badge/README-English-lightgrey)](README.md)

**[English](README.md)** · **Français**

**31 contrôles WPF personnalisés avec thèmes, animations opt-in, validation et texte riche — sans abandonner le comportement WPF normal.**

Créé par [samikaz35](https://github.com/samikaz35). Fait avec l'IA.

CustomObjectWPF est une bibliothèque de classes WPF pour les applications qui veulent des contrôles plus riches tout en gardant `Style`, `Trigger` et `Binding` fonctionnels comme d'habitude. Les défauts restent neutres, les fonctionnalités restent explicites, et rien ne s'anime ni ne change le thème de votre application tant que vous ne le demandez pas.

## Points forts

- **31 contrôles** — saisie, sélection, navigation, progression, rétroaction et `RichTextBoxCustom`. [Parcourir le catalogue](docs/fr/controls/README.md)
- **9 thèmes intégrés** — Light, Dark, Green, Sunset, Ocean, Violet, Sakura, Crimson et Neon, plus des thèmes personnalisés que vous pouvez enregistrer et cloner. [Thèmes](docs/fr/themes.md)
- **38 animations opt-in** — moments survol, clic, focus, entrée et changement d'état, animations personnalisées et vague de thème en goutte d'eau. Nouveautés v0.2.8 (patch suite au rapport v0.2.7) : les adorners des effets dessinés sont synchronisés par image sur les bornes réelles de l'élément, donc le `Ring` reste centré et à la bonne taille pendant le survol/clic, `RippleOut` ne se repositionne plus en pleine action (vrai bug librairie, pas l'exemple du catalogue) et le reflet `TiltShine` s'incline avec la carte ; `AnimatedText` s'aligne sur le vrai X du texte dans un TextBox, `CursorSpotlight` n'éclaire que la bordure réduite au clic, les remplissages `ProgressBar`/`CircularProgressBar` affleurent sans le 1 px manquant, et les cinq mini-apps `MiniApps/` ont maintenant des animations jouables pour prouver le moteur sur chaque runtime. La v0.2.7 (patch suite au rapport v0.2.6) : `Ripple`/`Ring` suivent la taille du contrôle pendant le clic/survol et sont en contour seulement par défaut (fond transparent) ; la nouvelle propriété opt-in `Animations.AnimationFillBrush` règle la couleur et l’opacité du fond du cercle ; le carré `Glow` parasite de l’exemple C EnableDefaults est retiré ; `Magnetic` reste cliquable là où il est rendu (la zone de clic suit le visuel, jamais plus large) ; cinq mini-apps fumée toutes faites sous `MiniApps/` prouvent chaque cible (net472, netcoreapp3.1, net6/8/10) sans retargeter la vitrine. La v0.2.6 a rendu `Brighten`/`Ripple`/`RippleOut` enfin visibles (patch suite au rapport v0.2.5) : `Brighten`/`Ripple`/`RippleOut` sont enfin visibles (contraste dérivé du fond, `AnimationBrush` gagne toujours), le `Glow`/`Ring` de focus reste tenu visible sans clignoter, `PopupUnfold` se rouvre proprement, `CursorSpotlight` est clippé aux vrais coins arrondis, et les fonds de survol de la famille suivent le thème par défaut (`ThemeBorder`/`ThemeAccent` ; une valeur posée gagne, `Transparent` explicite éteint). (La v0.2.5 avait ajouté `AnimationBrush`, `MagneticProximity`/`MagneticDistance` et la boîte à outils Visual Studio.) [Animations](docs/fr/animations.md)
- **Validation partagée** — `ValidationState` nullable, espace de message qui n'écrase jamais le champ et `MessageBoxCustom` thématisé. [Validation et dialogues](docs/fr/validation-and-dialogs.md)
- **Texte riche** — barre d'outils de formatage, vues Markdown et texte stylé, recherche, zoom, compteurs et gestion durcie du collage. [Texte riche](docs/fr/rich-text.md)
- **Liaison XAML automatique** — référencer la bibliothèque (référence de projet ou paquet NuGet) suffit : aucun `xmlns` supplémentaire, aucun `ResourceDictionary` à fusionner. Écrivez `<ButtonCustom />` directement, ou utilisez le préfixe optionnel `co:`.
- **Boîte à outils Visual Studio** — le paquet NuGet livre un `VisualStudioToolsManifest.xml` pour que les 31 contrôles apparaissent dans un onglet **CustomObjectWPF** de la boîte à outils, avec tailles de dépôt et contenu d'exemple design-time (`CustomObjectWPF.DesignTools.dll` dans `lib/<tfm>/Design/`, jamais une référence de compilation). Une nouvelle Window ne reçoit aucun `xmlns` de librairie du gabarit — c'est normal : la déclaration de présentation standard suffit une fois le projet référencé à la librairie, et déposer un contrôle de la boîte à outils fonctionne pareil (un éventuel `xmlns` écrit par Visual Studio apparaît au dépôt, pas à la création de la Window vide). Voir [Démarrage](docs/fr/getting-started.md).
- **Toutes les versions WPF** — un paquet, cinq assets : `net472` (.NET Framework 4.7.2/4.8/4.8.1), `netcoreapp3.1` (.NET Core 3.0/3.1 et .NET 5), `net6.0-windows` (6/7), `net8.0-windows` (8/9) et `net10.0-windows`. NuGet choisit automatiquement l’asset compatible le plus proche. Les 413 tests console de logique pure compilent pour les cinq cibles et roulent sur .NET Core 3.1, 6, 8 et 10 (`StressTest/ConsoleMulti`). La preuve runtime Framework se fait sur Windows ; voir [Démarrage](docs/fr/getting-started.md#prerequisites) pour les dégradations honnêtes des anciennes cibles (notifications lecteur d’écran, redirections de liaison).

## Démarrage rapide

Référencez le projet de la bibliothèque depuis votre application WPF (ou installez le paquet NuGet une fois publié) :

```xml
<ItemGroup>
  <ProjectReference Include="..\CustomObjectWPF\CustomObjectWPF.csproj" />
</ItemGroup>
```

Utilisez ensuite un contrôle. **La liaison XAML est automatique** — cette référence est la seule étape :

- La bibliothèque mappe ses contrôles dans l'espace de noms de présentation WPF par défaut (`XmlnsDefinition`), donc ils fonctionnent **sans aucune déclaration `xmlns` supplémentaire** et sans préfixe.
- WPF charge lui-même les gabarits de contrôle par défaut depuis l'assembly de la bibliothèque (`ThemeInfo` + `Themes/Generic.xaml`), donc il n'y a **aucun `ResourceDictionary` à fusionner** dans `App.xaml` pour que les contrôles s'affichent.

```xml
<StackPanel Margin="24">
    <TextBoxCustom Watermark="Nom d'utilisateur" Height="42" Margin="0,0,0,12" />
    <PasswordRevealCustom Watermark="Mot de passe" Height="42" Margin="0,0,0,16" />
    <ButtonCustom Content="Se connecter" Height="42" CornerRadius="10" />
</StackPanel>
```

Vous préférez un préfixe explicite ? Le préfixe optionnel `co:` est intégré :

```xml
<Window xmlns:co="urn:customobjectwpf">
    <co:ButtonCustom Content="Se connecter" Height="42" />
</Window>
```

> **État NuGet :** l'empaquetage est préparé pour `1.0.0-beta.1`, mais il n'est pas présenté ici comme publié. Utilisez une référence de projet depuis ce dépôt jusqu'à ce qu'une annonce de version dise le contraire.

Installation complète, prérequis et vitrine : **[Démarrage](docs/fr/getting-started.md)**.

## Les thèmes en une minute

Déclarez les dix pinceaux de thème (`ThemeBackground`, `ThemeSurface` et les huit autres listés dans [Thèmes](docs/fr/themes.md)) dans `App.xaml` pour le concepteur, liez avec `{DynamicResource ThemeBackground}`, puis changez à l'exécution :

```csharp
using CustomObjectWPF.Model;

ThemeManager.ApplyTheme("Dark");
```

Envie de mouvement ? Les changements de thème peuvent s'interpoler, ou se répandre en vague de goutte d'eau depuis le centre ou le point de clic. Les deux sont opt-in. Voir [Thèmes](docs/fr/themes.md).

## Les animations en une minute

Les animations sont éteintes par défaut. Marquez seulement les moments que vous voulez :

```xml
<ButtonCustom Content="Envoyer"
              Animations.HoverAnimation="Lift"
              Animations.PressAnimation="Ripple"
              Animations.FocusAnimation="Glow" />
```

Un contrôle sans propriété d'animation ne bouge jamais, même quand l'interrupteur global des défauts est allumé. Nouveautés v0.2.11 (corrections du méga audit sécurité : mot de passe révélé dur par défaut — copie/coupe/glisser/menu bloqués, remasquage automatique, UIA ne révèle pas sans opt-in ; bornes anti-DoS formats/RTF/Markdown/StyledText ; thèmes scellés et liste blanche de pinceaux ; package déterministe) puis v0.2.10 (patch suite au rapport v0.2.9 — Pagination OK, page SearchBox scroll mort nulle part une fois ouverte) : la liste de suggestions ne se rouvre plus toute seule quand une page cachée réapparaît et que le focus est restauré (SearchBox/AutoComplete rouvrent au clic, à la frappe, à la flèche Bas ou par `IsDropDownOpen=true` explicite), et une molette hors du popup ouvert et du champ ferme la liste et défile la page au lieu de mourir dans la capture souris du popup. Nouveautés v0.2.9 (patch suite au rapport v0.2.8, 40 lignes couleur toutes OK) : `PaginationCustom` prend la largeur naturelle de ses boutons par défaut au lieu de s'étirer sur toute la carte/cellule (`HorizontalAlignment="Stretch"` ou `Width` explicites gagnent toujours) et curseur main sur les boutons actifs seulement ; les popups dropdown (famille SearchBox/AutoComplete) se ferment quand leur propriétaire devient invisible, une page cachée ne garde plus un popup qui capture la molette et bloque le défilement. Nouveautés v0.2.8 : les adorners suivent les bornes réelles de l'élément par image pendant le survol/clic (plus d'instantané de layout en retard). En v0.2.7, `Ripple`/`RippleOut`/`Ring` dessinent un contour franc avec un fond transparent par défaut — posez `Animations.AnimationFillBrush` (couleur + alpha) seulement si vous voulez un cercle rempli ; les effets dessinés suivent le transform de l’élément, donc ils gardent la taille du contrôle pendant le clic/survol ; `Magnetic` est cliquable exactement là où il est rendu. En v0.2.6, `Brighten` fonce un fond clair (et éclaircit un fond sombre) au lieu de le délaver en blanc, `Ripple`/`RippleOut` dessinent un remplissage teinté plus un anneau franc tenu pendant le geste, le `Glow`/`Ring` de focus repose visiblement tant que le focus dure, et `PopupUnfold` nettoie ses horloges à la fermeture pour que la 2e/3e ouverture déplie comme la 1re. `AnimationIntensity`, `MagneticDistance` et `MagneticProximity` sont indépendantes : l’intensité ne module que l’amplitude automatique, jamais la zone d’approche. Voir [Animations](docs/fr/animations.md).

## Documentation

Toute la documentation existe en français : en mode français, chaque lien reste dans les pages françaises, et chaque page a son bouton pour passer à l'anglais.

| Guide | Ce que vous y trouverez |
| --- | --- |
| [Démarrage](docs/fr/getting-started.md) | Installation, première fenêtre, vitrine, prérequis |
| [Contrôles](docs/fr/controls/README.md) | Les 31 contrôles, groupés, une page de référence chacun |
| [Concepts de base](docs/fr/concepts.md) | Badge, Watermark, Neon, défauts de liaison, chargement silencieux |
| [Thèmes](docs/fr/themes.md) | Thèmes intégrés et personnalisés, clonage, transitions |
| [Animations](docs/fr/animations.md) | Moments, catalogue, animations personnalisées, vague de thème |
| [Validation et dialogues](docs/fr/validation-and-dialogs.md) | États de validation, événements, `MessageBoxCustom` |
| [Texte riche](docs/fr/rich-text.md) | Markdown, texte stylé, recherche, sécurité du collage |
| [Recettes](docs/fr/recipes.md) | Combinaisons pratiques |
| [FAQ](docs/fr/faq.md) | Questions fréquentes et dépannage |
| [Contrats](docs/fr/contracts.md) | Comportement arrêté avant la 1.0.0 |
| [Contribuer](docs/fr/contributing.md) | Structure du dépôt et vérification |
| [Historique des versions](docs/fr/version-history.md) | Ce qui a changé, version par version |

## Vitrine

L'application `CustomObject/` est le catalogue vivant : une page par contrôle, un exemple par propriété, pages de thèmes et d'animations, et du XAML à copier-coller. Ouvrez `CustomObject.slnx` dans Visual Studio 2022 et appuyez sur **F5**. L'interface de la vitrine est en français ; la bibliothèque localise ses propres textes de contrôle en FR/EN/DE/ES.

## État du projet

Version documentée actuelle : **v0.2.11**. La bibliothèque est pré-1.0.0 et encore en stabilisation ; les contrats de comportement déjà arrêtés sont listés dans [Contrats de comportement](docs/fr/contracts.md). Le rendu visuel est vérifié sur Windows via la vitrine et le harnais StressTest.

## Licence

Publié sous la [Unlicense](LICENSE).
