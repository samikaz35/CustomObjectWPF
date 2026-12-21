**[English](../animations.md)** · Français

# Animations

Moments d'animation opt-in, un catalogue de 38 animations, des animations personnalisées et des transitions de thème. Rien ne bouge tant que vous ne le demandez pas.

## Animations (AnimationManager)

Nouveau en v0.2.0, corrigé en v0.2.1 et v0.2.2 après les rapports de l'auteur (vague 3 : transitions ThemeManager ; vague 2 : généralisation ; vague 1 : pilote) : un seul moteur d'animation partagé, un vocabulaire commun, des propriétés attachées par moment disponibles sur **chaque** élément. Par défaut, tout est éteint — le comportement est exactement comme avant tant que vous ne demandez rien. Rien n'est imposé.

```xml
<ButtonCustom Content="Envoyer"
              Animations.HoverAnimation="Lift"
              Animations.PressAnimation="Ripple"
              Animations.FocusAnimation="Glow"
              Animations.EntranceAnimation="FadeUp"
              Animations.AnimationDuration="150"
              Animations.AnimationIntensity="1" />
```

- Moments : `EntranceAnimation`, `HoverAnimation`, `PressAnimation`, `FocusAnimation`, `StateChangedAnimation` (défaut `null` ; `"None"` explicite bloque ce moment). Réglages : `AnimationDuration` (ms, défaut 150), `AnimationIntensity` (défaut 1.0), `AnimationEasing` (`EaseOut` par défaut, `EaseIn`, `EaseInOut`, `Linear`, `Bounce`, `Elastic`).
- Catalogue (21 génériques, partout) : `Fade`, `FadeUp`, `SlideIn`, `ZoomIn`, `DropIn`, `Lift`, `Scale`, `Glow`, `Brighten`, `Tilt`, `Press`, `Ripple` (borné au contrôle), `RippleOut` (v0.2.2, nom à valider : la même vague qui se propage hors du contrôle, bornée à son propre rayon), `Pulse`, `Bounce`, `Ring`, `Underline`, `Shake`, `Pop`, `Flip`, `Magnetic` (nouveau en v0.2.4) — plus 17 signatures : `CheckDraw`, `Droplet`, `ElasticExpand`, `TiltShine`, `RadioRing`, `StarCascade`, `ToastBounce`, `TabSlide`, `PopupUnfold`, `LiquidWave`, `CometTrail`, `PillSlide`, `PagePop`, `TagPop`, `SearchFocus`, `ThumbGrow`, `FieldFocus`.
- Nouveautés v0.2.4 (catalogue 37 → 38 avec `Magnetic` ; `AnimatedText`/`AnimatedNumber` et `CursorSpotlight` sont des propriétés attachées hors catalogue), toutes opt-in comme le reste :
  - `AnimatedText` — anime **tout texte** (un `TextBlock`, le contenu d'un bouton, un champ, une étiquette) : l'animation se joue **seulement quand le texte change**. Rien au chargement, rien au survol, rien quand on repose le même texte ; un vrai changement (résultat de frappe, mise à jour de liaison, pose en code) est le seul déclencheur.
  - `Magnetic` — l'**élément entier** est attiré de façon élastique vers le curseur pendant le survol, et revient comme un ressort quand le curseur sort. L'amplitude suit `IntensityLevel` : **8 px (Subtil) / 14 px (Normal) / 22 px (Marquant)**. Le **point de clic reste fixe** : l'élément bouge visuellement, mais le clic tombe toujours là où l'élément se trouve, la cible ne glisse jamais sous le curseur.
  - `CursorSpotlight` — une lumière douce qui suit le curseur **sous le contenu** (le texte et les contrôles restent lisibles et cliquables par-dessus). La lumière **traverse les bordures des contrôles** au lieu d'être coupée par chaque élément : posez-la sur **toute la fenêtre**, ou limitez-la à **une seule zone** (un panneau ou une carte) — dans ce périmètre, elle coule à travers chaque bordure qu'elle rencontre.
```xml
<TextBlock Animations.AnimatedText="{Binding Statut}" />
<TextBlock Animations.AnimatedNumber="{Binding Total}" Animations.NumberFormat="C2" />
<ButtonCustom Content="Envoyer" Animations.HoverAnimation="Magnetic" />
<Grid Animations.CursorSpotlight="True" Animations.SpotlightRadius="220">
    <!-- contenu : la lumière reste dessous et traverse les bordures -->
</Grid>
```

- Nouveautés v0.2.5 (corrections du rapport v0.2.4 de l'auteur, toujours opt-in) :
  - Coins arrondis — les effets dessinés (halo, anneau, voile, reflet) suivent maintenant le vrai `CornerRadius` de l'élément au lieu d'un rayon fixe ; `CursorSpotlight` suit aussi le vrai `CornerRadius` de chaque contrôle, reconnaît les contrôles de la bibliothèque même sans pinceau de bordure posé, couvre les grandes fenêtres et n'illumine plus les bordures lointaines non visées. `PopupUnfold` n'écrase plus latéralement, et `FieldFocus` est un anneau contour seul.
  - `AnimationBrush` — le pinceau des effets dessinés (`Ripple`, `RippleOut`, `Glow`, `Ring`, `FieldFocus` et le soulignement). Défaut `null` = l'accent du thème courant. Le poser est un simple réglage : il ne marque pas le contrôle et ne démarre aucune animation à lui seul — c'est toujours une propriété de moment qui demande le mouvement. Un pinceau hostile retombe sur l'accent.
  - `MagneticDistance` — amplitude de `Magnetic` en pixels. Défaut `NaN` = automatique : 8 / 14 / 22 px pour Subtil / Normal / Marquant, échelonné par `AnimationIntensity`. Une valeur posée est absolue (le niveau d'intensité ne l'échelonne plus) et bornée de 0 à 64.
  - `MagneticProximity` — zone d'approche en pixels : avec un `HoverAnimation="Magnetic"` explicite, l'élément commence à suivre le curseur avant le survol, dès que le curseur entre dans ce périmètre autour de sa boîte. Défaut 56, borné de 0 à 400 ; `0` = survol seul (le comportement précédent). Le point de clic reste fixe dans les deux cas.
```xml
<ButtonCustom Content="Envoyer"
              Animations.PressAnimation="Ripple"
              Animations.AnimationBrush="#FF7C4DFF" />
<ButtonCustom Content="Envoyer"
              Animations.HoverAnimation="Magnetic"
              Animations.MagneticDistance="18"
              Animations.MagneticProximity="56" />
```

Réglages attachés : `AnimatedTextDuration` (ms, défaut 450), `NumberFormat`, `SpotlightRadius` (défaut 220), `SpotlightOpacity` (défaut 0,18), `SpotlightBrush`, `AnimationBrush` (défaut `null` = accent du thème), `MagneticDistance` (défaut `NaN` = automatique 8/14/22 px, borné de 0 à 64), `MagneticProximity` (défaut 56, borné de 0 à 400, `0` = survol seul).
- **Aucune animation par défaut ou obligatoire (contrat v0.2.1)** : un contrôle sans propriété d'animation ne bouge jamais, interrupteur global allumé ou non. Opt-in global : `AnimationManager.EnableDefaults = true` complète seulement les moments non posés des contrôles que vous avez déjà marqués (une propriété de moment, `CustomAnimation`, ou `AnimationEnabled="True"`) ; un simple réglage (durée/intensité/courbe) ne marque pas un contrôle. Les signatures se jouent seulement quand elles sont données explicitement ou sur un contrôle marqué (Ripple de bouton depuis le point de clic, coche dessinée de CheckBox, pouce goutte de ToggleSwitch, dépliage élastique d'Expander, inclinaison + reflet de Card, point qui grandit + anneau qui s'étend de RadioButton, cascade d'étoiles de Rating, entrée rebondissante de Toast, contenu de TabControl qui glisse dans le sens du changement, popups qui se déplient depuis leur bouton, rayures défilantes + tête liquide de ProgressBar, tête comète + traînée de CircularProgressBar, pastille qui glisse/s'étire de SegmentedControl, pop du numéro actif de Pagination, pop de tag de TagBox, loupe qui tourne + barre qui s'élargit de SearchBox, pouces qui grandissent de Slider/RangeSlider, anneau de focus + soulignement des champs ; Pop de sélection de ListBox, pouce qui grandit au défilement de ScrollViewer, trait de Divider qui se dessine, focus de champ de RichTextBox). `AnimationManager.IntensityLevel` = `Subtil` / `Normal` (défaut) / `Marquant` échelonne l'amplitude et la durée. Une exception par contrôle gagne toujours : `Animations.AnimationEnabled="False"` bloque tout sur cet élément, `"True"` force les défauts/la signature sans l'interrupteur global.
- Vos propres animations : niveau 2, `AnimationRegistry.Register("MyLift", (element, duration) => { ... })` puis `HoverAnimation="MyLift"` n'importe où ; niveau 3, un délégué libre (`Animations.CustomAnimation` / `AnimationManager.PlayCustom`) — les Storyboards WPF ordinaires restent disponibles, rien n'est bloqué. Les délégués hostiles sont contenus, jamais propagés à l'hôte.
- Transitions de thème (nouveau en v0.2.0, opt-in) : `ThemeManager.TransitionMode` = `None` (défaut, changement instantané, comportement actuel exact), `Interpolation` (les 10 pinceaux glissent de couleur en couleur, pas RGB linéaires répartis également sur la durée, une seule vague d'invalidation par image ; `ThemeTransitionDuration` ms, défaut 250, 0 = changement instantané classique même en mode Interpolation, aucune borne imposée, l'interruption repart de la couleur affichée, un pinceau dégradé personnalisé change instantanément pendant que les pinceaux unis glissent, les pinceaux exacts du thème sont réinstallés à la fin), ou `Wave` (goutte d'eau : un cercle grandit depuis `ThemeWaveOrigin.Center` ou depuis le point de clic via `ApplyTheme(name, point)`, nouveau thème dedans, ancien thème dehors, bordure géométrique ondulée + anneaux secondaires, `ThemeWaveDistortion.Subtle` (défaut actuel) ou `Strong` à comparer visuellement, `ThemeWaveDuration` 500 ms par défaut, toute vitesse honorée, aucun plafond imposé). La vague capture l'ancien affichage (plafond 4,2 Mpx, masque pair-impair, stylos d'anneaux gelés — fluidité v0.2.1) dans un adorner non cliquable par-dessus le nouveau thème déjà installé — l'état réel est le nouveau thème pendant tout l'effet, les clics passent à travers, le redimensionnement annule proprement, seule la fenêtre active ondule (les autres changent instantanément), les popups/menus ouverts ne sont pas capturés. Les replis ne bloquent jamais le changement de thème : échec de capture, `ThemeWaveDuration = 0`, mouvement réduit, ou veto `ThemeChanging` (aucune animation) retombent sur l'instantané (le mode décide : `ThemeWaveDuration = 0` en mode Wave est un changement instantané classique, jamais une interpolation imposée). `StopThemeTransition()`, `IsThemeTransitionInProgress`, `IsThemeWaveInProgress` complètent l'API. La distorsion est géométrique (bordure + anneaux), pas un shader de réfraction — l'image capturée n'est pas déformée pixel par pixel. Pages vitrine : **Thèmes** et **Animations**.
- Règles du moteur : opacité et transformations seulement (ripple/glow/anneau/soulignement par adorner, aucun layout), interruption propre depuis la position courante, « réduire les animations » de Windows respecté (`AnimationManager.IsReducedMotion` ; `ForceReducedMotion` surcharge pour les tests), n'anime jamais un contrôle désactivé, désactiver en plein vol arrête et restaure. `AnimationManager.Play(element, "Ripple")`, `Stop(element)`, `IsAnimating(element)` et `Catalogue` complètent l'API. Page vitrine : **Animations**.

---

[← Index de la documentation](README.md) · [README du projet](../../README.fr.md)
