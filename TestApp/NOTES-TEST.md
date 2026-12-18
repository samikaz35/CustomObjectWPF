## État v0.2.0 (2026-12-18)

Animations vague 3 ThemeManager : transition de thème opt-in (interpolation des pinceaux, vague goutte d'eau centre/point de clic, distorsion Subtle/Strong à comparer à l'œil dans la vitrine pages Thèmes et Animations). Défaut sec exact, rien imposé. MesFilms reste sur le package v58, aucune nouvelle API branchée avant le package final (règle 20.1).

## État v0.2.0 (2026-12-18)

Animations vague 2 : signatures sur tous les contrôles (moteur opt-in, éteint par défaut, exception par contrôle gagne). Page vitrine Animations : 13 cartes signatures v0.2.0 jouables. MesFilms reste sur le package v58, aucune nouvelle API branchée avant le package final (règle 20.1). Vague 3 ThemeManager non lancée.

## État v0.2.0 (2026-12-18)

Animations vague 1 pilote dans la librairie (moteur opt-in, éteint par défaut). MesFilms reste sur le package v58, aucune nouvelle API branchée avant le package final (règle 20.1).

## État v0.1.87 (2026-12-17)

5 nouveaux thèmes intégrés Ocean/Violet/Sakura/Crimson/Neon (9 fournis). MesFilms reste sur le package v58, aucune nouvelle API branchée avant le package final.

## CI 358/359 (2026-12-17)

v0.1.85 438/442, v0.1.86 441/442, TPL-04 scenario au nouveau contrat. MesFilms package v58.

## État v0.1.86 (2026-12-17)

Lots 3-5 : ComboBox doublons supprimes + Watermark uniformise alias garde, PasswordReveal IsValid exemple restaure, recherche sans doublons, ColorPicker sliders visibles + PresetSwatchSize 40, cosmetique 1px/hover/tailles, exemples separes, code cartes, ordre liste, ValidationState propriete partagee.
MesFilms reste sur le package v58.

## État v0.1.85 (2026-12-17)

Lots 1-2 fonctionnement : crash generateur ToggleSwitch non-fini, molette relais champs fermes + page SearchBox, NumericUpDown negatif exemple, RichTextBox taille police toolbar + StyledText styles paragraphe + tableau GFM, TagBox editable/hauteur, TextBox IsValid separe message + RTL supprime, Button IsLoading IsEnabled jamais force.
MesFilms reste sur le package v58.

## État v0.1.84 — lot fermé CI 356 (2026-12-16)

CI 356 : 442/442, 100 %. MesFilms reste sur le
**package v58**, rien branché ici : les correctifs
arriveront au prochain package, à re-vérifier alors.
2026-12-17 : titre vitrine dynamique (8afeef4, sans
incrément), TestApp non touché.

## État v0.1.84 (2026-12-16)

Lot suivi CI 355 : correctif librairie TXT-01
(sérialisation Markdown linéaire, vues RichTextBox
partagées par rendu) + scénarios au nouveau contrat.
MesFilms reste sur le **package v58**, rien branché
ici : les correctifs arriveront au prochain package,
à re-vérifier alors (dont toast v0.1.82 et rupture
`DividerCustom.TextCornerRadius` → `CornerRadius`).

## État v0.1.83 (2026-12-16)

Batch rapport Samuel (8/10, animations NO-GO, tout OK d'abord) :
correctifs librairie + vitrine v0.1.83 (voir Log-v0.1.83).
MesFilms reste sur le **package v58**, rien branché ici : les
correctifs (dont toast v0.1.82) arriveront au prochain package,
à re-vérifier alors. Rupture à connaître au branchement :
`DividerCustom.TextCornerRadius` retiré → `CornerRadius`.

## État v0.1.82 (2026-12-14)

Toast écrasé vu par Samuel dans MesFilms : corrigé côté librairie
v0.1.82 (span complet du Grid hôte + ZIndex maximal, toast sur toast
permis, clic arrêté à celui du dessus). MesFilms reste sur le
package v58, rien branché ici : le correctif arrivera au prochain
package, à re-vérifier alors (toast par-dessus tout, coin bas-gauche).

## État v0.1.81 (2026-12-14)

MesFilms reste sur le **package v58** jusqu'à la séquence de sortie :
validation visuelle vitrine → animations 0.2.0 → stabilisation →
pré-NuGet → MesFilms branché via package et mis à jour avec toutes les
nouveautés (StyledText, ValidationState, MessageBoxCustom, LinkClicked,
Apply/Toggle, drag-drop FilePicker, SearchDelay, pas TimePicker,
EmptyContent, ThemeChanging, découpage tableaux, exposition opt-in) →
1.0.0. Aucune nouvelle API câblée avant le package final (décision
Samuel). À brancher alors : MaxPasteTextChars sur la critique.

# NOTES-TEST — MesFilms, zone de test CustomObjectWPF

Application de test demandée par Samuel (2026-12-01) : une bibliothèque de
films « MesFilms » écrite comme un junior qui connaît à peine WPF, avec
**seulement** l'API publique de la librairie CustomObjectWPF (aucun ajout,
aucun contournement inventé). But : prouver que la librairie fonctionne hors
de la vitrine, et noter chaque friction, chaque bout de colle dupliqué et
chaque manque d'API — selon le principe de Samuel : « si tu as besoin de
mettre du code dans la vitrine et dans l'exemple test ça signifie souvent que
ce code devrais être dans la bibliothèque (tout est relatif) ».

**Domaine** : films, choisi pour ne pas copier RépertoireDeCode (demande de
Samuel, 2026-12-01 06:49 — il compte le refaire lui-même et ne veut pas être
influencé). Même structure junior (Models/Pages/Services, code-behind), même
couverture des 31 contrôles.

**Langue** : décision de Samuel (2026-12-01 06:35/06:39) — la bascule de
langue de l'app est un niveau app/vitrine, pas librairie. MesFilms a donc son
propre mini-mécanisme (`Langues.cs`, ~30 lignes : 2 dictionnaires FR/EN,
écriture dans Application.Resources, Get avec repli, événement LangueChangee)
et pose `Language="fr-FR"/"en-US"` sur les fenêtres à la bascule (le
correcteur suit). Les textes du RichTextBoxCustom (infobulles, statut) sont
codés en dur dans la librairie (v55, poussée 9b4546e : propriété UiLanguage +
tables embarquées FR/EN/DE/ES, langue inconnue → anglais). Avant la v55, ses
infobulles restaient sur le repli anglais dans un projet externe (le contrôle
lisait les tables de LanguageManager, pas les ressources de l'app) ; après la
v55, elles suivent UiLanguage ou la Language héritée — **constat résolu par
la v55**. MesFilms démontre UiLanguage sur l'éditeur de critique : posé
depuis la langue de l'app dans `PageFicheFilm.Rafraichir()`
(`Pages/PageFicheFilm.xaml.cs:125`).

Vérification faite ici : compilation 0 erreur, balayage de résolution des
ressources (0 manquante), parité des clés FR/EN, couverture des 31 contrôles.
Le rendu visuel et le démarrage restent à valider sous Windows (machine de
build Linux : WPF ne s'exécute pas ici).

**Mise à jour v58 (2026-12-01)** : la v58 corrige le crash VIE-02
(popups fermés proprement au retrait du parent), la molette qui
sautait à la fin (relais propriétaire unique), le RichTextBox
(surlignage, couleur de texte, recherche, compteurs
incrémentaux), le badge Bottom, l'oscillation TagBox, le Toast
hôte, InvertOnOff, ItemBadgeTextPath, PasswordReveal à taille
fixe, et les points W4-W9/W14-W16 du StressTest. Nouveautés
exercées ici : `IconColor` sur la note, `InvertOnOff` sur les
notifications, critique en `MarkdownPreview="True"` au
démarrage, badge « * » en BottomRight, `ItemHoverBackground`
sur la navigation, `Text` éditable du genre, `DropDownClosed`
du réalisateur, collage Excel dans les acteurs, `CornerRadius`
(Slider, TabControl, Divider, ScrollViewer de contenu),
TabControl sans `TabBackground`, alpha du ColorPicker,
MaxLength W14 du mot de passe. La section 9 liste quoi tester.

**Mise à jour v57 (2026-12-01)** : la v57 corrige les constats du
StressTest (regex à timeout, liens Markdown en liste blanche,
échappement DataHelper, bornes non finies, saisie d'heures et de
dates, séparateurs de milliers…) et ajoute trois comportements
visibles dans MesFilms : l'interrupteur « Édition par bloc » sur la
critique, les textes du ColorPicker qui suivent la langue de
l'app, et les toasts `Show` qui s'empilent au lieu de se
recouvrir. Un genre hybride « Drame; comédie » (Intouchables)
exerce l'échappement DataHelper de bout en bout. La section 8
liste quoi tester ; les rapports de test (MesFilms et StressTest)
sont régénérés en v57.

**Mise à jour v56 (2026-12-01)** : la v56 a corrigé les frictions ci-dessous
(feu vert de Samuel 07:44). MesFilms a été remis à jour pour utiliser les
corrections et retirer les contournements devenus inutiles — c'est la preuve
de régression. Chaque friction de la section 2 est annotée « Résolu en v56 »
ou « Reste » (avec la raison) ; la section 7 liste les contournements
retirés et les gardes conservées volontairement. Les thèmes restent un
niveau application (principe de Samuel, 07:18) : le trio Theme* et les 10
pinceaux d'App.xaml ne sont pas des frictions à corriger, ils sont
documentés au README.

---

## 1. Ce qui a marché tout seul

- **Démarrage en 3 étapes** : référence de projet + `xmlns:custom` + contrôle
  en XAML. Le README est exact ; l'app compile du premier coup.
- **Branchements XAML** : tous les événements branchés en XAML ont compilé du
  premier coup — TextChanged, SelectionChanged, PasswordChanged, ValueChanged
  (Rating, NumericUpDown, ProgressBar), PageChanged, SelectedDateChanged,
  FilePicked, SuggestionChosen, Click dans un DataTemplate, Checked/Unchecked.
  Aucun quirk wpftmp rencontré dans cette app.
- **Événements v54 + poses silencieuses v56** : chaque valeur qui change
  lève un vrai événement (clavier, souris, code, Binding). Observer l'app
  sans polling fonctionne : le badge « * » de modifications non sauvegardées
  (PageFicheFilm) ne tient que par abonnements aux événements — et depuis la
  v56, `SilentUpdate.Begin()` rend les poses de chargement silencieuses
  (événements librairie), donc le badge ne part plus au chargement sans
  garde maison sur ces événements-là.
- **Bindings TwoWay qui marchent sans y penser** : Rating.Value,
  Pagination.CurrentPage, ToggleSwitch/CheckBox IsChecked, Slider.Value,
  RangeSlider Lower/Upper, TagBox.Tags, TimePicker.SelectedTime,
  ColorPicker.SelectedColor, SegmentedControl SelectedIndex — et depuis la
  v56 aussi NumericUpDown.Value, DatePicker.SelectedDate,
  ComboBox.SelectedItem/SelectedIndex/SelectedValue, RichTextBox.Text,
  Password, Toast.IsOpen, ProgressBar.Value. La fiche film lie maintenant
  tous ses champs à la copie de travail par bindings, sans un seul
  Mode=TwoWay écrit. La coercition façon RangeBase préserve les bindings
  (une note 4,5 survit au bornage).
- **ThemeManager** : `ApplyTheme("Dark")` en une ligne ; tout ce qui est lié
  en `{DynamicResource Theme*}` suit instantanément. Le thème personnalisé
  (accent choisi) se fait par `CloneTheme` (v56) + `RegisterTheme` +
  `ApplyTheme` — plus de copie des 10 pinceaux à la main.
- **DataHelper** : `Data="page=films"` en XAML, `FindByData` pour
  synchroniser la navigation, `FindByDataName` pour les chips — exactement
  comme documenté.
- **Molette** : l'arbitrage « souris dans mon objet → il défile, sinon la
  page défile » fonctionne avec **zéro code de molette dans l'app** :
  ScrollViewerCustom, listes, RichTextBox et relais aux bouts sont gérés par
  la librairie. C'est la réponse concrète à la question de Samuel du 06:04.
- **Toast** : Title/Message/IsOpen/Duration simples, et depuis la v56
  `ToastCustom.Show` + `Type` (succès vert / erreur rouge en une ligne, sans
  instance déclarée) ; **FilePicker** : Mode=Save existe, annulation
  silencieuse, DefaultExt sans point accepté, défauts localisés (v56) et
  chemin dans `e.FilePath`.
- **RichTextBox** : FontSize héritée se propage à l'éditeur, à l'aperçu
  Markdown et au watermark ; compteurs de la barre de statut vivants ;
  aperçu Markdown éditable par bloc accessible via Text.
- **AutoCompleteBox** en texte libre : on relit Text à la sauvegarde, aucune
  sélection forcée. **SearchBox** : suggestions + Search/SuggestionChosen.
- **Pagination** : TotalPages=0 géré (état vide propre).
- **Découvrabilité** : les commentaires XML des contrôles donnent la syntaxe
  XAML exacte des événements et des propriétés — un junior qui lit le code
  source trouve presque tout.

## 2. Frictions

### Liaison TwoWay par défaut : incohérente (et docs trompeuses)

`Rating.Value`, `Pagination.CurrentPage`, `TimePicker.SelectedTime`,
`TagBox.Tags`, RangeSlider, ColorPicker, SegmentedControl lient TwoWay par
défaut. Mais **`NumericUpDown.Value`, `DatePicker.SelectedDate`,
`ComboBox.SelectedItem` et `RichTextBox.Text` ne le font pas** (metadata
simple, pas de `BindsTwoWayByDefault`) — alors que les commentaires XML de
ComboBox et DatePicker disent « Bindable dans les deux sens ». Un junior qui
écrit `{Binding Priorite}` voit la valeur affichée mais ses clics ne
remontent pas dans le modèle, en silence. Dans MesFilms : Mode=TwoWay
explicite ou lecture/écriture en code partout où ça compte. Candidat
harmonisation RA5.8.

**Résolu en v56** : `BindsTwoWayByDefault` partout où ça manquait
(NumericUpDown.Value, DatePicker.SelectedDate, ComboBox.SelectedItem +
SelectedIndex/SelectedValue nouveaux, RichTextBox.Text, Password,
IsPasswordRevealed, Toast.IsOpen, ProgressBar.Value,
CircularProgressBar.Value). MesFilms ne contenait aucun Mode=TwoWay
explicite (le junior avait choisi les poses en code) : la fiche film a été
convertie en bindings contre la copie de travail (`DataContext`), ce qui
prouve les quatre défauts nommés ici — pose et lecture en code retirées
(voir §7).

### ComboBoxCustom : pas de SelectedIndex

C'est un Control, pas un Selector : seul `SelectedItem` (object) existe.
Logique par index = liste gardée en code + IndexOf. Poser un SelectedItem
absent de l'ItemsSource ne montre rien (pas d'erreur) → repli manuel. Cast
`as string` défensif partout (SelectedItem vaut null sans sélection).

**Résolu en v56** : `SelectedIndex`, `SelectedValue` et `SelectedValuePath`
ajoutés, synchronisés avec SelectedItem. MesFilms pose et lit maintenant
par `SelectedIndex` (filtre genre de PageFilms, langue des Paramètres) :
l'IndexOf manuel sur les textes traduits a disparu. `SelectedValue` n'est
pas utilisé : les items sont des strings, SelectedIndex suffit (ne pas
forcer). Un SelectedItem absent de la liste est maintenant gardé comme
choix avec SelectedIndex = -1 (documenté) ; la fiche normalise quand même
un genre hors liste vers « Drame » avant de lier, comme avant.

### SegmentedControl : items non traduisibles par ressource

`SegmentedItem` n'est pas un DependencyObject : impossible de mettre
`{DynamicResource}` sur Text. Les segments sont construits en code et
**reconstruits à chaque bascule de langue** (sauvegarder/restaurer l'index +
garde, car remplacer ItemsSource fait tomber la sélection à -1 et lève
SelectionChanged). SelectedIndex vaut -1 par défaut : il faut le poser en
code, sinon aucun segment actif au démarrage.

**Résolu en v56** : `SegmentedItem` est un DependencyObject, Text/Image sont
des DependencyProperty — les segments vivent en XAML avec
`Text="{DynamicResource seg_tous}"` et suivent la langue tout seuls.
`SelectedIndex` vaut 0 par défaut (borné par coercition). Les deux
`ReconstruireSegments` (Films, Statistiques) et leurs gardes sont retirés ;
les handlers lisent `SelectedIndex`.

### Événements levés par les poses en code → gardes partout

Poser une valeur en code lève les mêmes événements que l'utilisateur
(callbacks DP), et certains partent **pendant InitializeComponent** (ex.
RangeSlider : `Maximum="5"` borne UpperValue de 100 à 5 et lève
UpperValueChanged avant que les champs déclarés plus bas existent — même
piège que la leçon v52). Chaque page a dû écrire ses gardes
(`_chargement`, `_pret`, `_enChargement`, `IsLoaded`) : recharger une page
sans garde déclenche Sauvegarder/AppliquerTheme en cascade (pire : ouvrir
Paramètres écrirait CouleurAccent = accent du thème alors qu'il vaut "").
Aucune API pour poser une valeur silencieusement. Même famille : le
TwoWay de Rating sur les cartes met le modèle à jour, mais rien ne persiste
sans abonnement `ValueChanged` → Sauvegarder (avec garde IsLoaded, car la
liaison initiale lève aussi l'événement) — aucun événement « changement par
l'utilisateur » distinct du changement par liaison.

**Résolu en grande partie en v56** : `SilentUpdate.Begin()` supprime les
événements levés depuis les callbacks de DependencyProperty de la librairie
(ValueChanged, SelectionChanged, SelectedDateChanged, ColorChanged,
TagsChanged, PageChanged, TextChanged du RichTextBox…) pendant les poses
de chargement/rafraîchissement. Les gardes `_pret` (PageFilms) et les
checks `_chargement` des handlers librairie sont retirés ; `InitializeComponent`
est enveloppé dans un scope là où des poses XAML levaient des événements
(RangeSlider borné, segments, NumericUpDown). **Restent, documentées dans
le code**, les gardes qui protègent contre des événements hérités de WPF
que SilentUpdate ne peut pas supprimer : `TextChanged` des champs texte
(AppliquerRecherche, titre/réalisateur de la fiche), `Checked/Unchecked`
(interrupteurs, radios, case Vu), `Slider.ValueChanged` (RangeBase),
`Selector.SelectionChanged` (synchronisation du menu), et les poses par
Binding des cartes (garde IsLoaded — c'est WPF qui pose, hors de tout
scope). Vérifié par lecture du code : le badge « * » ne peut plus partir
au chargement (événements librairie silencieux, événements WPF filtrés par
la garde réduite, `BadgeText = null` explicite conservé en ceinture).

### Rating : arrondi silencieux sans AllowHalfIcons

Sans `AllowHalfIcons="True"`, la coercition arrondit Value à l'entier : les
notes semées 4,5/3,5/2,5 auraient été modifiées à l'ouverture. Rien ne le
signale au point d'usage ; il faut découvrir la propriété.

**Résolu en v56** (documentation) : l'arrondi est maintenant documenté sur
le contrôle (coercition vérifiée par test console côté librairie).
Vérifié dans MesFilms : `AllowHalfIcons="True"` est posé aux deux endroits
où des demi-notes existent (cartes PageFilms, fiche) — les notes 4,5/3,5
semées survivent, y compris via le nouveau binding de la fiche.

### ProgressBarCustom : pas d'IsIndeterminate, pinceaux propres

Seul CircularProgressBarCustom a IsIndeterminate → la progression de
sauvegarde est simulée par un DispatcherTimer (~25 lignes). Et le rendu
ignore Background/Foreground : il faut TrackBrush/FillBrush
(+ PercentageForeground), défauts non thématisés. Chaque contrôle a ses noms
de pinceaux (Suggestion*, Selected*, Fill/Track/Thumb, On/Off, Filled/Empty…)
à découvrir par lecture du code source — aucun style « theme-aware » par
défaut n'est fourni aux apps externes.

**Résolu en v56 pour IsIndeterminate** : `ProgressBarCustom.IsIndeterminate`
ajouté ; le DispatcherTimer simulé de la fiche est retiré (barre
indéterminée pendant l'écriture JSON, affichée via BeginInvoke le temps
d'un rendu). **Reste** : les noms de pinceaux par contrôle et l'absence de
style « theme-aware » par défaut — conséquence du principe « les thèmes
appartiennent aux applications » (Samuel, 07:18) : la librairie fournit le
système (ThemeManager + convention Theme*), pas de contenu de thème. Le
trio Theme* par champ reste donc côté app, documenté au README.

### RA5.4 : le Foreground noir local force la colle Theme*

Le Foreground noir des champs est posé en valeur locale : un Style ne peut
pas le remplacer. Résultat : `Foreground/Background/BorderBrush=
"{DynamicResource Theme*}"` répétés sur **chaque champ** (17 occurrences dans
la coquille, 45 dans le seul XAML de la fiche, ~30 dans Paramètres, ~60
lignes d'attributs dans la page Films). C'est la colle la plus volumineuse de
l'app. Pour Slider/ToggleSwitch, Background/BorderBrush ne peignent même
rien de visible (TrackBrush/ThumbBrush, OnBrush/OffBrush comptent) : le
junior pose 5 attributs par champ faute de savoir lesquels le template
consomme.

**Reste (par décision)** : principe de Samuel (2026-12-01 07:18) — les
thèmes sont relatifs à chaque application ; la librairie fournit le système
pour faciliter leur création, elle ne livre pas de styles/pinceaux par
défaut. Le trio Theme* reste dans MesFilms (styles de l'app), et
l'exigence est documentée au README v56 (section ThemeManager).

### App.xaml : les 10 pinceaux Light recopiés à la main

Pour que le designer résolve les `{DynamicResource Theme*}`, App.xaml doit
définir les 10 brushes avec les valeurs Light — duplication des défauts de
`Theme` (la vitrine fait pareil). Le README « Using it (3 steps) » ne
documente pas cette exigence.

**Reste (par décision), documenté en v56** : les 10 pinceaux restent dans
App.xaml (c'est le dictionnaire de l'app, pas du contenu livré par la
librairie), mais l'exigence est maintenant écrite au README (« Required
App.xaml dictionary », section ThemeManager, avec le dictionnaire Light à
copier).

### Theme sans Clone()

« Base sombre + mon accent » = copier les 10 pinceaux à la main (~15 lignes
dans DonneesService.AppliquerTheme). Un `Clone()` ou un constructeur de copie
éliminerait la colle.

**Résolu en v56** : `Theme.Clone()` + `ThemeManager.CloneTheme(name)`.
`DonneesService.AppliquerTheme` clone la base, remplace Accent, enregistre
« Personnalisé » — la copie manuelle des 10 pinceaux est retirée.

### Toast : ni Type, ni helper Show

Aucune propriété de sévérité (succès/erreur visuellement indiscernables — le
paramètre `succes` de AfficherToast est inutilisable visuellement), aucun
helper statique : une instance par fenêtre, Title/Message/IsOpen posés à la
main, file d'attente = code app.

**Résolu en v56** : `ToastType` (Info/Success/Warning/Error) colore par
défaut, et `ToastCustom.Show` crée/affiche/retire le toast en une ligne.
MesFilms : `AfficherToast` passe `ToastType.Success/Error` selon son
paramètre `succes` (enfin visible), les deux instances déclarées (Login,
MainWindow) sont retirées. Deux nuances constatées : (1) l'hôte de Show
doit être un Panel ou un élément dans un Panel — `Show(this, ...)` depuis
une fenêtre est un no-op silencieux documenté (une fenêtre n'a pas de
Panel ancêtre) ; MesFilms passe son Grid racine, comme le recommande la
doc ; (2) Show place le toast en BottomLeft sans paramètre de position —
l'ancienne instance de MainWindow était BottomRight, le coin change donc
(mineur, à confirmer par Samuel). Pas de file d'attente : plusieurs Show
se superposent dans le même coin (documenté) ; MesFilms n'enchaîne pas les
toasts, donc rien à faire.

### Badge : pas par item de liste

Le Badge existe sur les contrôles, pas sur les ListBoxItem (classe WPF). La
pastille « nombre de films vus » de la navigation est fabriquée à la main
(Border + TextBlock + logique de visibilité). Le Badge système est démontré
ailleurs : badge « * » de modifications non sauvegardées sur le bouton
Sauvegarder de la fiche.

**Résolu en v56** : `ListBoxCustom.ItemBadgeTextPath` lit le texte de
pastille sur le DataContext de chaque ligne (null = cachée). La pastille
manuelle est retirée ; chaque item de navigation reçoit un `ElementNav`
modèle minimal (NbVus en INotifyPropertyChanged, null sauf pour Vus) et
les pinceaux du badge suivent ThemeAccent/ThemeAccentForeground. Nuances :
le badge se place au coin de la ligne (BadgePosition), plus en ligne après
le texte ; et le mécanisme suppose un DataContext par item — pour une
navigation statique en XAML, il faut quand même un mini-modèle (28 lignes)
là où la pastille manuelle en prenait 16. Le badge « * » de la fiche reste
le Badge système du bouton.

### Chips : aucun état « sélectionné » sur ButtonCustom

Le surlignage du chip genre actif est de la colle manuelle complète
(FindByDataName pour tout remettre à ThemeSurface, FindByData +
SetResourceReference ThemeAccent pour l'actif). SetResourceReference est
nécessaire (assigner un pinceau direct gèlerait le thème) — pas évident à
découvrir. Les chips étant statiques en XAML (FindByData = arbre logique),
leurs 8 valeurs de genre restent codées en dur dans la page ; les ComboBox
lisent la liste canonique `DonneesService.GenresFixes`
(`Services/DonneesService.cs:122`) — un genre sans film ne disparaît donc
pas des filtres.

**Résolu en v56** : `ButtonCustom.IsSelected` + `SelectedBackground/
SelectedForeground/SelectedBorderBrush`. Les chips posent les pinceaux
Selected* en XAML (ThemeAccent/ThemeAccentForeground) et
`SurlignerChipGenre` ne fait plus que `chip.IsSelected = ...` — les
SetResourceReference manuels sont retirés. DataHelper reste utilisé pour
trouver les chips et lire leur genre (c'est son rôle).

### FilePicker : défauts français codés en dur, FilePicked sans chemin

DialogTitle « Choisir un fichier » et ButtonContent « Parcourir… » par
défaut : en mode English ils resteraient français si l'app ne les écrase pas
(fait via DynamicResource). Les libellés du Filter n'ont aucun mécanisme de
langue (texte codé en dur, restera français en mode English). FilePicked ne
transporte pas le chemin (handler nu) : on relit SelectedFilePath. Taper un
chemin dans le champ ne déclenche pas FilePicked (documenté) alors que le
champ visible laisse croire le contraire. SelectedFilePath doit être remis à
"" à la réouverture de la fiche, sinon l'ancien chemin reste affiché.

**Résolu en v56** : les défauts (Filter/DialogTitle/ButtonContent/
Watermark) sont localisés FR/EN/DE/ES et suivent `UiLanguage` ou la
`Language` héritée de la fenêtre (MesFilms pose déjà la Language des
fenêtres : aucun UiLanguage à poser, les défauts suivent — vérifié dans le
code librairie : le contrôle rafraîchit ses textes sur changement de
Language). Les DynamicResource qui écrasaient DialogTitle/ButtonContent
sont retirés des deux FilePicker, et les 3 clés Langues devenues
orphelines (fiche_importer, param_exporter, param_export_titre) aussi.
`FilePicked` transporte `e.FilePath` : les deux handlers l'utilisent.
**Reste** : les libellés d'un Filter explicite sont à l'app (le filtre
« Fichiers texte (*.txt) » de l'import reste français en mode English —
seul le filtre par défaut est localisé) ; taper un chemin ne lève toujours
pas FilePicked (documenté, inchangé) ; SelectedFilePath remis à "" à la
réouverture (inchangé, comportement voulu). Le bouton dit maintenant
« Parcourir… »/« Browse… » au lieu de « Importer un synopsis »/« Exporter »
— les défauts localisés suffisent, le libellé spécifique était un
contournement.

### ColorPicker : pas d'état « aucune couleur », événements en continu

SelectedColor est un Color non-nullable (défaut Black) alors que le modèle a
CouleurAccent = "" : l'app lit Resources["ThemeAccent"] pour afficher sans
enregistrer, et repose SelectedColor à la main à la bascule de thème.
Conversion hex manuelle (le ColorToHexConverter de la lib est un
IValueConverter XAML, indécouvrable en code-behind). ColorChanged part en
continu pendant le glissement des curseurs : chaque pas = écriture JSON +
AppliquerTheme ; aucun événement « choix terminé » pour différer.

**Résolu en v56** : `AllowEmpty`/`IsEmpty` donnent l'état « aucune couleur »
natif — CouleurAccent = "" se pose par `IsEmpty = true`, la lecture de
Resources["ThemeAccent"] et la repose à la bascule de thème sont retirées
(sans accent, le contrôle est vide et suit le thème ; avec accent, la
couleur ne change pas quand le thème bascule). `ColorConfirmed` (fermeture
avec choix, effacer inclus) porte l'enregistrement + AppliquerTheme ;
`ColorChanged` ne fait plus qu'un aperçu en direct du thème (sans
enregistrer), et `DropDownClosed` réapplique le thème enregistré — ce qui
efface l'aperçu après une annulation (Échap restaure la couleur
d'ouverture côté librairie, sans ColorConfirmed). **Reste mineur** : la
conversion hex reste manuelle, mais `Color.ToString()` /
`ColorConverter.ConvertFromString` suffisent ici.

### TimePicker vs modèle, TagBox, divers types

SelectedTime nullable et effaçable vs HeureRappel TimeSpan : repose de
l'ancienne heure si null. TagBox.Tags est `ObservableCollection<string>?`
malgré un constructeur qui crée la collection → garde `?? new()` ; le TagBox
modifie la collection sur place → clonage à l'ouverture ou « Retour » garde
les tags modifiés. CheckBox.IsChecked `bool?` → `== true` partout.
NumericUpDown.Value `double` → `(int)Math.Round` + Format="0" pour un champ
entier (durée, films par page).

**Reste en partie** : la repose de l'heure si null est un choix d'app
(une heure de séance doit exister) — elle est maintenant silencieuse via
SilentUpdate, sans garde. `TagsChanged` (v56) remplace le couple
TagAdded/TagRemoved dans la fiche (une seule subscription) ; le clonage
des tags à l'ouverture reste (copie de travail = code app, à juste titre).
CheckBox `bool?` → `== true` : inchangé (WPF). NumericUpDown double : la
fiche lie maintenant `Value="{Binding DureeMinutes}"` (int) — la
conversion double↔int est faite par le moteur de Binding WPF ; **à
valider sous Windows** (la durée doit survivre à un aller-retour).

### RichTextBox : Text remplace le document

Poser Text remplace le document : la mise en forme de la barre d'outils
(gras/italique) ne survit pas à un aller-retour via un modèle texte brut —
pour des critiques Markdown c'est correct, mais la barre d'outils promet une
mise en forme que le modèle ne garde pas (seul l'aperçu Markdown est
réellement utile ici). Text pas TwoWay par défaut → chargement/sauvegarde en
code. L'étiquette de note formate avec la culture système (virgule/point),
pas la langue de l'app. Infobulles et statut : repli anglais dans un projet
externe avant la v55 (le contrôle lisait les tables de LanguageManager) ;
**résolu par la v55** (tables embarquées FR/EN/DE/ES + UiLanguage, correcteur
sur la langue effective). MesFilms pose UiLanguage depuis la langue de l'app.

**Résolu en v56 pour le TwoWay** : `Text` est TwoWay par défaut ; la fiche
lie `Text="{Binding Critique}"` (chargement/sauvegarde en code retirés).
Changement de contrat v56 à noter : TextChanged est maintenant levé sur
pose externe — le badge « * » en profite (importer un synopsis marque la
fiche modifiée), et SilentUpdate le rend silencieux pendant Charger.
**Reste** : Text remplace le document (la mise en forme de la barre
d'outils ne survit pas à un modèle texte — par nature, le Markdown est le
modèle) ; l'étiquette de note suit la culture système (mineur, inchangé).

### DatePicker : SelectedDate en code ne déplace pas DisplayDate

Poser `SelectedDate` en code synchronise le texte et le calendrier, mais ne
déplace pas `DisplayDate` : pour Le Parrain (1972), le calendrier s'ouvrait
sur le mois courant. Contournement : poser aussi
`dateSortie.DisplayDate = _copie.DateSortie`. Invisible quand les dates sont
récentes, gênant dès qu'elles sont anciennes.

**Résolu en v56** : DisplayDate suit SelectedDate (sauf pose explicite plus
récente, garantie à l'ouverture). La pose manuelle est retirée ; avec le
binding `SelectedDate="{Binding DateSortie}"`, le calendrier du Parrain
s'ouvre sur mars 1972.

### Pagination : entièrement manuelle

Calcul de TotalPages, Skip/Take, retour à la page 1 à chaque filtre, garde
anti-cascade (poser TotalPages borne CurrentPage et lève PageChanged).
TotalPages vaut 10 par défaut → `TotalPages="0"` en XAML pour éviter un
flash de 10 pages avant le premier Rafraichir. ItemsControl sans
virtualisation : les cartes sont régénérées à chaque page (bindings à zéro ;
sans conséquence à 6 par page).

**Reste (code app à juste titre), garde retirée** : Skip/Take et le calcul
de TotalPages restent dans l'app ; la garde anti-cascade, elle, est
remplacée par SilentUpdate (PageChanged est silencieux pendant les poses
de TotalPages/CurrentPage). `TotalPages="0"` en XAML conservé : le défaut
10 n'a pas changé.

### RangeSlider / SearchBox : événements sans « fin de geste »

RangeSlider n'a pas d'événement de fin de glissement : Lower/UpperValueChanged
partent à chaque pas → Rafraichir complet à chaque pas. SearchBox :
SuggestionChosen arrive après TextChanged (le texte est posé avant
l'événement) → le filtre a déjà tourné, le handler refait un Rafraichir
redondant ; ItemsSource des suggestions reconstruit à chaque frappe.

**Résolu en v56 pour les sliders** : `DragCompleted` existe sur Slider et
RangeSlider (RangeDragCompletedEventArgs dit quelle pastille). MesFilms
branche `Note_DragTermine` → Rafraichir final, et garde le filtre en
direct sur Lower/UpperValueChanged : le clavier déplace les pastilles
sans lever DragCompleted, et aucune écriture ne dépend de ce chemin
(rien à différer). Le Slider des Paramètres garde sa sauvegarde sur
ValueChanged pour la même raison (clavier). **Reste** : SearchBox —
SuggestionChosen après TextChanged → Rafraichir redondant (inchangé ;
les suggestions ne sont reposées que si les titres changent, déjà
optimisé).

### Langue : les textes posés en code ne suivent pas

Les {DynamicResource} basculent seuls, mais les textes composés en code
(titre de page, étiquette de note, segments, compteurs) exigent un abonnement
LangueChangee + repose manuelle dans chaque page. La Language de la fenêtre
(correcteur) se pose par fenêtre. C'est le prix du niveau app décidé par
Samuel — le mini-mécanisme lui-même tient en ~30 lignes.

**Reste, réduit** : les segments sont sortis de cette liste (DP +
DynamicResource, v56). Restent le titre de page, l'étiquette de note et
les compteurs (textes composés en code) : LangueChangee + Rafraichir par
page, comme avant. C'est le niveau app décidé par Samuel ; les contrôles
qui ont leurs propres textes (RichTextBox, FilePicker) suivent UiLanguage
ou la Language héritée.

### Divers

- TabControlCustom : 3 bordures distinctes à découvrir (BorderBrush hérité,
  TabBorderBrush, ContentBorderBrush).
- Radios sans valeur attachée → handler partagé qui compare les références
  sender pour savoir quel tri est choisi.
- Les genres sont des valeurs de données non traduites : en UI anglaise, les
  chips et le ComboBox affichent « Fantastique », « Comédie »… (traduire les
  libellés casserait la comparaison avec Film.Genre). Seul le sentinel
  « Tous » est traduit — d'où la comparaison par état/index, jamais par
  texte. Constat de domaine, cohérent avec la règle « les valeurs de données
  restent en français ».
- Tags non affichés sur les cartes : joindre une ObservableCollection en
  texte demande un convertisseur ; aucun n'existe dans les contrats de l'app
  → omis plutôt qu'inventé (colle app, mineur).

**Divers — reste** : les quatre points ci-dessus sont inchangés en v56
(découvrabilité des bordures TabControl, radios sans valeur attachée,
genres = valeurs de données non traduites, tags des cartes omis). Ce sont
des constats d'app/domaine, pas des manques librairie bloquants.

## 3. Code de colle dupliqué (candidats à migrer dans la librairie)

Selon le principe de Samuel, ce que l'app de test a dû écrire et que tout
projet externe réécrirait :

1. **Le trio Theme* sur chaque champ** (RA5.4) — le plus gros volume.
   Candidats : poser le Foreground des champs en SetCurrentValue (un Style
   pourrait alors le remplacer), ou fournir des styles par défaut
   « theme-aware » dans la librairie.
   → **Reste (décision Samuel 07:18)** : les thèmes appartiennent aux
   applications ; la librairie fournit le système (ThemeManager +
   convention Theme*), pas de contenu de thème. Le trio reste côté app,
   documenté au README.
2. **Les 10 pinceaux Light dans App.xaml** — candidat : un ResourceDictionary
   fourni par la librairie, fusionné en une ligne.
   → **Reste (même décision), documenté** : le dictionnaire est à l'app ;
   le README v56 donne l'exigence et le dictionnaire Light à copier.
3. **La copie des 10 pinceaux de Theme** pour « base + accent » — candidat :
   `Theme.Clone()`.
   → **Résolu en v56** : `Theme.Clone()` / `ThemeManager.CloneTheme`.
4. **La reconstruction des segments à la bascule de langue** — candidat :
   SegmentedItem en DependencyObject (Text en DP), ou une propriété Key
   résolue via les ressources.
   → **Résolu en v56** : SegmentedItem DependencyObject, Text/Image en DP.
5. **Les gardes de chargement partout** — les événements levés par les poses
   en code sont corrects (c'est le contrat v54), mais le patron de garde
   n'est documenté nulle part ; candidat : une recette dans le README
   (« charger sans déclencher : le garde _chargement »), ou une API de pose
   silencieuse.
   → **Résolu en v56** : `SilentUpdate` (API de pose silencieuse) + section
   README dédiée. Les gardes restantes ne couvrent que les événements
   hérités de WPF, documentées dans le code (voir §7).
6. **Le surlignage de chip actif** — candidat : un état sélectionné sur
   ButtonCustom (ou un ToggleButtonCustom).
   → **Résolu en v56** : `ButtonCustom.IsSelected` + pinceaux Selected*.
7. **Le helper Toast** (une instance + IsOpen à la main, succès/erreur
   indiscernables) — candidat : propriété Type/Severity, ou helper statique
   Show.
   → **Résolu en v56** : `ToastType` + `ToastCustom.Show`.
8. **La pastille de navigation fabriquée à la main** — candidat : badge par
   item (propriété attachée Badge sur ListBoxItem ?).
   → **Résolu en v56** : `ListBoxCustom.ItemBadgeTextPath` (chemin lu sur
   le DataContext de la ligne).
9. **La fausse progression de sauvegarde** — candidat : IsIndeterminate sur
   ProgressBarCustom (harmonisation avec CircularProgressBarCustom).
   → **Résolu en v56** : `ProgressBarCustom.IsIndeterminate`.
10. **Le suivi de modifications** (badge « * ») : ~10 abonnements
    d'événements — c'est le prix normal de l'observation, et les événements
    v54 le rendent possible ; pas un candidat librairie, mais la preuve que
    le modèle d'événements suffit.
    → **Inchangé, simplifié** : les abonnements restent (c'est
    l'observation), mais le chargement ne les déclenche plus (SilentUpdate
    + garde WPF réduite) ; TagsChanged remplace TagAdded/TagRemoved.

Ce qui est resté côté app à juste titre : pagination Skip/Take, copie de
travail de la fiche (Clone du modèle = code app), mini-mécanisme de langue,
validation (titre requis), JSON.

## 4. Manques (ce qu'un junior chercherait)

- `IsIndeterminate` sur ProgressBarCustom. → **fait en v56**.
- `SelectedIndex` / `SelectedValue` sur ComboBoxCustom. → **fait en v56**
  (+ SelectedValuePath).
- Toast : Type/Severity, helper Show, file d'attente. → **fait en v56**
  (Type + Show) ; empilement dans le même coin **fait en v57** (les
  toasts Show se décalent et redescendent à la fermeture, voir §8) ;
  **reste** : pas de paramètre Position sur Show.
- Badge par item de liste. → **fait en v56** (ItemBadgeTextPath).
- Bouton bascule (chip avec état sélectionné). → **fait en v56**
  (IsSelected sur ButtonCustom, contrôlé par l'app).
- `Theme.Clone()`. → **fait en v56** (Clone + CloneTheme).
- Événements « geste terminé » (fin de glissement ColorPicker, RangeSlider,
  Slider) pour différer les sauvegardes. → **fait en v56** : ColorConfirmed,
  DragCompleted (Slider + RangeSlider), DropDownOpened/Closed
  (ColorPicker, TimePicker, ComboBox), TagsChanged.
- Pose de valeur silencieuse (ou recette de garde documentée). → **fait en
  v56** : SilentUpdate + section README (limites honnêtes incluses :
  événements hérités de WPF non supprimables).
- README : l'exigence App.xaml (pinceaux Theme* par défaut) n'est pas dans
  « Using it (3 steps) » ; ThemeManager, DataHelper n'ont pas de section
  dédiée (seulement la description de la vitrine et l'historique) — la
  découvrabilité repose sur les commentaires XML du code, qui sont bons.
  → **fait en v56** : sections dédiées ThemeManager (exigence App.xaml +
  dictionnaire à copier + CloneTheme), DataHelper, SilentUpdate, TwoWay
  par défaut.

## 5. Couverture des 31 contrôles

| Contrôle | Où |
|---|---|
| ButtonCustom | Login (Connexion), nav Déconnexion, cartes Détails, fiche (Sauvegarder/Supprimer/Retour), paramètres |
| CheckBoxCustom | Login (Se souvenir), filtres (Vus seulement), fiche (Vu) |
| ToggleSwitchCustom | Cartes (Vu), paramètres (thème, notifications) |
| CardCustom | Cartes de films (PageFilms) |
| SliderCustom | Statistiques (aperçu police), paramètres (police) |
| ListBoxCustom | Navigation principale |
| TextBoxCustom | Login (utilisateur), fiche (titre) |
| PasswordBoxCustom | Paramètres (nouveau mot de passe) |
| PasswordRevealCustom | Login (mot de passe) |
| SearchBoxCustom | Sidebar (globale), PageFilms (filtre) |
| NumericUpDownCustom | Fiche (durée), paramètres (films par page) |
| ComboBoxCustom | Filtres (genre), fiche (genre), paramètres (langue) |
| RadioButtonCustom | Paramètres (tri) |
| ProgressBarCustom | Fiche (sauvegarde), statistiques (par genre) |
| DatePickerCustom | Filtres (sortis après le), fiche (date de sortie) |
| TabControlCustom | Statistiques (2 onglets) |
| ExpanderCustom | Filtres avancés (PageFilms) |
| RatingCustom | Cartes (TwoWay), fiche (note) |
| CircularProgressBarCustom | Statistiques (% vus) |
| FilePickerCustom | Fiche (import synopsis), paramètres (export Save) |
| ColorPickerCustom | Paramètres (accent) |
| TimePickerCustom | Statistiques (heure de séance) |
| TagBoxCustom | Fiche (acteurs) |
| ToastCustom | ToastCustom.Show (Login + fenêtre principale) |
| AutoCompleteBoxCustom | Fiche (réalisateur) |
| SegmentedControlCustom | PageFilms (Tous/Vus/À voir), statistiques (période) |
| ScrollViewerCustom | Zone de contenu principale |
| RangeSliderCustom | Filtres (note min/max) |
| PaginationCustom | PageFilms |
| DividerCustom | Sidebar, statistiques, paramètres |
| RichTextBoxCustom | Fiche (critique, Markdown) |

Services : ThemeManager ✓ (thèmes + personnalisé par CloneTheme), DataHelper ✓
(navigation + chips), Badge ✓ (badge « * » de sauvegarde + badge par item
ItemBadgeTextPath sur la navigation, v56), Néon ✓ (Connexion, Sauvegarder).
SilentUpdate ✓ (poses silencieuses de chargement, v56). LanguageManager :
non utilisé (décision Samuel 06:35 — la langue est un niveau app).

## 6. Limites de ce test

- Compilation + balayages seulement (Linux) : le rendu visuel, le démarrage
  et les comportements runtime fins (gardes IsLoaded, effet des pinceaux
  Theme* sur certains templates) restent à valider par le test Windows de
  Samuel.
- L'app est volontairement junior et incomplète par endroits (mot de passe
  démo, pas de virtualisation) : le but est de tester la librairie, pas de
  livrer un produit.
- Observations d'app (pas des défauts librairie) : les périodes Semaine et
  Mois donnent des résultats identiques avec les données semées (les dates
  de sortie s'étendent de 1972 à 2021, les fenêtres relatives à la date max
  ne contiennent que Dune) ; l'étiquette « Films au total » affiche le total
  de la période choisie ; deux sliders « Taille de police » coexistent
  (aperçu local des statistiques, non sauvegardé, et réglage des paramètres,
  sauvegardé).

---

## 7. v56 : contournements retirés

Mise à jour de MesFilms pour utiliser les corrections v56 (preuve de
régression). Comptage : lignes du contournement retirées, comptées sur le
code du contournement (hors commentaires réécrits) ; au diff brut,
318 lignes retirées / 389 ajoutées (commentaires explicatifs inclus),
total app 2890 → 2989 lignes (dont le nouveau `Models/ElementNav.cs`,
28 lignes). Compilation 0 erreur / 0 avertissement, balayage ressources
0 manquante (75 DynamicResource distinctes), parité FR/EN 89/89 clés
(92 avant le retrait des 3 clés orphelines du FilePicker).

| Contournement retiré | Remplacé par | Lignes retirées |
|---|---|---|
| Reconstruction des segments à la bascule de langue (2 méthodes `ReconstruireSegments` + appels) | SegmentedItem en XAML, `Text="{DynamicResource ...}"`, SelectedIndex défaut 0 | 33 |
| Pose manuelle `dateSortie.DisplayDate` | DisplayDate suit SelectedDate (binding) | 3 |
| Gardes de chargement (`_pret`, checks et poses `_enMiseAJour`, checks `_chargement` des handlers librairie, sets `_chargement` de Rafraichir/HeureSeance) | `using (SilentUpdate.Begin())` sur les poses (y compris InitializeComponent) | ~30 |
| Surlignage chips par SetResourceReference | `IsSelected` + SelectedBackground/SelectedForeground en XAML | 6 |
| Pastille de navigation manuelle (Border + TextBlock + visibilité) | `ItemBadgeTextPath="NbVus"` + ElementNav (DataContext par item) | 16 |
| IndexOf manuels ComboBox (pose SelectedItem, handler par texte) | `SelectedIndex` (pose + lecture) | 7 |
| Poses/lectures en code de la fiche (10 poses Charger, 7 lignes LireChamps) | Bindings TwoWay par défaut sur la copie (DataContext) | 16 |
| Instances Toast déclarées + poses Title/Message/IsOpen | `ToastCustom.Show` + `ToastType` | 8 |
| DispatcherTimer de fausse progression (champ, Tick, poses Value) | `IsIndeterminate` + BeginInvoke | 24 |
| Lecture Resources["ThemeAccent"] + repose à la bascule (CouleurAffichee) | `AllowEmpty`/`IsEmpty` natifs | 28 |
| Copie manuelle des 10 pinceaux de Theme | `ThemeManager.CloneTheme` | 19 |
| Sauvegarde+thème à chaque pas du ColorPicker | Aperçu sur ColorChanged, enregistrement sur ColorConfirmed, restauration sur DropDownClosed | — (réorganisé) |
| Overrides DynamicResource DialogTitle/ButtonContent (2 FilePicker) + lectures SelectedFilePath | Défauts localisés v56 (Language héritée) + `e.FilePath` ; 3 clés Langues orphelines retirées | 12 |
| TagAdded + TagRemoved (2 abonnements) | `TagsChanged` (1 abonnement) | 1 |

Total : ~200 lignes de contournements retirées.

**Gardes conservées volontairement** (événements hérités de WPF que
SilentUpdate ne peut pas supprimer — documentées dans le code) :

- `_enMiseAJour` (PageFilms) : pose du texte de recherche → TextChanged.
- `_chargement` (fiche) : TextChanged titre/réalisateur + Checked/Unchecked
  de la case Vu, pendant le remplissage par bindings.
- `_chargement` (Paramètres, Statistiques) : Checked/Unchecked des
  interrupteurs et radios, `Slider.ValueChanged` (RangeBase) — y compris
  pendant InitializeComponent.
- `_synchronisation` (MainWindow) : `Selector.SelectionChanged` du menu.
- Gardes `IsLoaded` des cartes (ToggleSwitch Vu, Rating) : les poses par
  Binding à l'affichage sont faites par WPF, hors de tout scope
  SilentUpdate ; Checked est un événement routé WPF.

**Choix tranchés dans ce lot** :

- RangeSlider : filtre en direct conservé sur ValueChanged (le clavier ne
  lève pas DragCompleted) + DragCompleted branché pour le rafraîchissement
  final ; aucune écriture sur ce chemin, donc rien à différer.
- ColorPicker : aperçu en direct du thème sur ColorChanged (sans
  enregistrer), enregistrement sur ColorConfirmed, réapplication du thème
  enregistré sur DropDownClosed (efface l'aperçu après Échap).
- Toast : hôte = Grid racine des fenêtres (Show cherche un Panel ancêtre) ;
  coin BottomLeft de Show (l'ancienne instance MainWindow était
  BottomRight — pas de paramètre Position sur Show).
- ComboBox : SelectedIndex partout ; SelectedValue/SelectedValuePath non
  utilisés (items string, rien à extraire).
- Fiche : conversion en bindings (le lot 7 ne trouvait aucun Mode=TwoWay
  explicite à retirer — les poses en code tenaient lieu de contournement).

**À valider sous Windows** (Linux ne peut pas le prouver) : badge par item
sur items XAML littéraux (rendu au coin de la ligne), conversion
double↔int du binding durée, aperçu ColorPicker + annulation Échap,
DragCompleted au relâchement, coin et empilement des toasts Show, badge
« * » absent au chargement de la fiche, calendrier du Parrain sur 1972.

## 8. Nouveautés v57 à tester (2026-12-01)

La v57 corrige surtout des comportements limites trouvés par le
StressTest. Voici ce qui se teste dans MesFilms, page par page.
Les correctifs que MesFilms n'exerce pas (masques regex
catastrophiques, force de mot de passe, RangeSlider à borne
infinie, Filter de FilePicker invalide) sont couverts par les
scénarios du StressTest et ses tests console, pas ici.

### Fiche film — critique

- **Interrupteur « Édition par bloc »** (nouveau, à côté du titre
  Critique) : il est allumé par défaut. Allumé, un clic sur un
  bloc de l'aperçu rouvre son édition comme avant. Éteint,
  l'aperçu reste lisible et défilable, mais un clic (ou F2) sur
  un bloc n'ouvre plus l'éditeur ; le texte n'est pas touché.
  Éteindre l'interrupteur pendant une édition de bloc abandonne
  l'édition en cours sans appliquer le brouillon. L'état de
  l'interrupteur persiste d'une fiche à l'autre pendant la
  session (la page est réutilisée) : c'est une préférence de vue,
  pas une donnée du film.
- **Liens Markdown** : un lien `[site](https://exemple.com)` ou
  `[courriel](mailto:a@b.ca)` reste cliquable dans l'aperçu. Un
  lien `[piège](javascript:alert(1))`, `[fichier](file:///C:/x)`
  ou un lien relatif `[notes](notes.md)` s'affiche en texte
  ordinaire, sans soulignement et sans action au clic (liste
  blanche http/https/mailto de la v57).
- **Compteur de mots** : taper `Bonjour ! Ça va ?` avec des
  espaces insécables (Alt+0160) avant le `!` et le `?` : le
  compteur compte 5 mots (avant la v57, les insécables collaient
  les mots).
- **Annulation (Ctrl+Z) préservée** : taper dans la critique,
  puis importer un fichier .txt au contenu identique à la
  critique affichée (à retours de ligne près) : Ctrl+Z annule
  toujours la frappe d'avant l'import (avant la v57, toute pose
  externe de Text effaçait l'historique). Un import au contenu
  différent remplace le document, comme avant.
- **Liste numérotée** : une ligne `-1. texte` ou `١. texte`
  (chiffre arabe) reste un paragraphe ordinaire ; seules les
  listes `1.` à `999999999.` en chiffres ASCII sont reconnues.
- **Correcteur orthographique** : en mode English, le correcteur
  de la critique suit l'anglais (il suit `UiLanguage`, pas la
  langue héritée de la fenêtre).
- **Document TwoWay** : la critique reste liée par `Text` (le
  modèle stocke une chaîne, c'est le contrat juste). Depuis la
  v57, la propriété `Document` du RichTextBox est aussi TwoWay
  par défaut : une application dont le modèle garderait un
  `FlowDocument` peut lier `Document` directement, sans
  convertisseur. Rien à tester ici, c'est noté pour mémoire.

### Films — genre avec point-virgule

- Le chip **« Drame; comédie »** (nouveau) filtre Intouchables
  (1 film) et se surligne comme les autres chips. Le chip écrit
  `Data="genre=Drame\; comédie"` : le `\;` est l'échappement
  DataHelper de la v57, qui fait relire « Drame; comédie » entier
  au lieu de couper la valeur au `;`. Le même genre se retrouve
  dans le ComboBox Genre des filtres avancés, dans la fiche
  d'Intouchables et dans l'onglet Par genre des Statistiques
  (9 genres fixes). Avant la v57, ce chip n'aurait rien trouvé.
- Le genre Comédie ne compte plus qu'Amélie Poulain (Intouchables
  est passé en « Drame; comédie »).

### Statistiques — heures, nombres, jauges

- **Heure de rappel** : taper `14h30` (ou `9h05`, `14h`) puis
  Entrée ou quitter le champ : l'heure est acceptée et affichée
  `14:30`. Taper `25:00`, `24:00` ou `-01:00` : la saisie est
  refusée, l'heure précédente est gardée et réaffichée (avant la
  v57, `25:00` était accepté puis cassait l'affichage). Si
  `HeureRappel` vaut plus de 24 h dans `donnees.json` (fichier
  modifié à la main), le champ affiche l'heure modulo 24 h
  (25:30 → 01:30) sans planter ; la valeur stockée n'est pas
  réécrite tant qu'on ne valide pas le champ.
- **Films par page** : taper `1 000` (avec espace de milliers,
  selon la culture) : accepté comme 1000, puis borné à 24 par
  le Maximum du champ. Dans la fiche, une durée tapée `1 000`
  est bornée à 600 de la même façon.
- **Jauges** : l'anneau « % vus » et les barres par genre
  affichent les mêmes valeurs qu'en v56 ; en v57 leur `Value`
  est coercée dans [Minimum, Maximum], donc une valeur hors
  bornes ne peut plus donner un affichage faux (invisible en
  usage normal, c'est une protection).

### Fiche film — date de sortie

- Taper `18/11/2026 14:30` dans la date de sortie : la date
  retenue est le 18/11/2026 à minuit (l'heure tapée est
  abandonnée au commit, comme avec le calendrier). Le calendrier
  ouvert ensuite montre novembre 2026 (le `DisplayDate` suit la
  date choisie, et il est TwoWay par défaut depuis la v57).
- Une date invalide (`32/13/2026`) reste refusée proprement,
  champ restauré.

### Paramètres — couleur d'accent

- Basculer la langue FR/EN : les textes du sélecteur de couleur
  suivent (« Aucune couleur » / « No color », bouton « Copier »
  / « Copy », lettres R/V/B en français, R/G/B en anglais) —
  le `ColorPicker` reçoit maintenant `UiLanguage` comme le
  RichTextBox de la critique.

### Toasts empilés

- Sauvegarder un film, puis déclencher aussitôt une deuxième
  action à toast (par exemple sauvegarder un autre film ou
  changer le mot de passe) : les deux toasts s'empilent dans le
  coin bas-gauche sans se recouvrir ; quand le premier
  disparaît (4 s), le second redescend à sa place. Avant la
  v57, le second recouvrait le premier.

### Régressions à revérifier vite

- Le badge « * » de Sauvegarder n'apparaît qu'après une vraie
  modification (chargement d'une fiche : pas de badge).
- La molette défile dans la liste des films, le ComboBox Genre
  et la critique sans faire défiler la page en même temps.
- La bascule FR/EN retraduit tout, y compris le nouvel
  interrupteur « Édition par bloc » / « Block editing ».

## 9. Nouveautés v58 à tester (2026-12-01)

### Fiche film — critique, note, genre, réalisateur

- **Critique en aperçu au démarrage** : ouvrir une fiche — la
  critique s'affiche rendue (MarkdownPreview), la bascule
  Source/Aperçu est visible dans la barre ; passer en Source,
  la bascule reste là pour revenir.
- **Surlignage** : en vue Source, sélectionner un passage,
  ouvrir le surligneur, cliquer une pastille (fond appliqué),
  cliquer une 2e pastille (même passage recoloré), fermer —
  la sélection se réduit et la couleur se voit.
- **Couleur de texte** : sélectionner, ouvrir la couleur de
  texte, bouger les curseurs R/V/B plusieurs fois (le même
  passage suit), Échap dans la palette (couleur d'ouverture
  restaurée).
- **Recherche** : bouton rechercher, taper un mot présent
  (première occurrence sélectionnée), Entrée (suivante) ;
  refaire en aperçu Markdown (sélection dans le texte rendu).
- **Édition par bloc au clic** : en aperçu, cliquer un
  paragraphe (l'éditeur s'ouvre), taper, passer l'interrupteur
  « Édition par bloc » à faux pendant l'édition (le texte est
  confirmé, pas perdu) ; à faux, cliquer un bloc ne fait rien.
- **Note rouge** : les étoiles remplies sont rouges
  (IconColor = couleur d'erreur du thème), les vides restent
  grises ; demi-étoile : moitié rouge, moitié grise.
- **Genre tapé** : taper un genre hors liste (ex. « Western »)
  dans le champ Genre, sauvegarder, rouvrir — le genre tapé
  est conservé ; choisir dans la liste fonctionne comme avant ;
  le badge « * » apparaît dès la frappe.
- **Réalisateur normalisé** : taper un nom avec des espaces en
  trop («  Jean   Dupont »), fermer les suggestions (Échap ou
  clic ailleurs) — le nom est normalisé en « Jean Dupont ».
- **Acteurs — collage Excel** : copier une colonne ou une
  grille de noms dans Excel (ou un texte avec tabulations et
  retours), coller dans Acteurs — un tag par cellule ; un
  doublon refusé reste dans le champ pour correction.
- **Badge « * » en bas** : modifier la fiche — la pastille
  « * » de Sauvegarder est au coin bas-droit du bouton.
- **Calendrier** : ouvrir la date de sortie — les coins du
  calendrier sont arrondis, aucun coin carré.

### Films — molette, pagination, navigation

- **Molette** : sur la liste des films, 1 cran = un pas
  normal (pas la fin) ; arrivé au bout de la page, la molette
  ne fait plus rien de bizarre ; dans le dropdown du filtre
  Genre ouvert, 1 cran = 3 items.
- **Pagination W5** : filtrer jusqu'à 0 résultat (aucune
  page), puis retirer le filtre — la pagination repart à la
  page 1 proprement.
- **Navigation** : survoler les items de navigation — le fond
  de survol suit le thème (ItemHoverBackground) ; la pastille
  du nombre de films vus suit les changements (ItemBadgeTextPath).

### Paramètres — interrupteur inversé, couleur, mot de passe

- **Notifications inversées** : le libellé est à gauche de
  l'interrupteur, la pastille ON est à gauche ; basculer
  fonctionne comme les autres interrupteurs.
- **Curseur de police arrondi** : piste et pastille au rayon 6.
- **Couleur d'accent avec alpha** : dans le sélecteur, taper
  `#80FF0000` dans le champ hex (accepté, 9 caractères),
  bouger les curseurs R/V/B — l'accent reste translucide.
- **Mot de passe W14** : le champ montre 20 points malgré
  MaxLength=8 (valeur posée en code, précédent WPF) ; taper
  n'ajoute rien, effacer fonctionne ; « Changer » avec le
  champ vidé refuse comme avant.
- **Séparateur Mot de passe** : texte dans une pastille
  arrondie (CornerRadius 14).

### Statistiques — onglets transparents

- La barre d'onglets laisse voir le fond de la page (plus de
  TabBackground) ; onglets arrondis (CornerRadius 12) ;
  séparateur « Aperçu » arrondi ; curseur de police au rayon 6.

### Connexion — mot de passe long

- Taper un mot de passe très long (100+ caractères) : le
  champ défile sans s'élargir, la barre de force reste alignée
  (segments égaux) ; l'œil révèle et remasque sans perte.

### Régressions à revérifier vite

- Toasts : deux sauvegardes rapprochées — les toasts
  s'empilent sans se recouvrir et restent stables quand on
  redimensionne la fenêtre.
- Le badge « * » n'apparaît qu'après une vraie modification.
- La bascule FR/EN retraduit tout.

### Fiche film — aperçu Markdown public (v59)

- Sous l'éditeur de critique, un aperçu rendu par
  MarkdownParser + MarkdownRenderer (API publique) dans un
  FlowDocumentScrollViewer de base : aucun RichTextBoxCustom
  dans ce chemin. Taper du Markdown (titres, listes, liens,
  code) : l'aperçu public suit la frappe et doit montrer le
  même rendu que l'aperçu intégré du RichTextBox.

## v0.1.90 — fluidite CircularProgressBar (2026-12-18)
A retester : vitrine page CircularProgressBar, carte IsIndeterminate — l'arc doit tourner a la cadence de l'ecran, sans le plafond 60 ips (discriminant sur ecran > 60 Hz ; a 60 Hz, aucun changement attendu). Alignement arc/piste inchange. PERF-09 : rien a tester cote MesFilms, piege journal-seul cote StressTest.

## v0.1.89 — logique Expander (2026-12-18)
A retester : champ Height=42, ValidationState null -> Normal -> Error -> null : champ toujours 42, espace seulement arme ; ShowPasswordStrength true/false meme logique (+12 dessous) ; CircularProgressBar arc/piste superposes tailles variees et indetermine.

## v0.1.88 — rapport v0.1.87 (2026-12-18)
A retester : ValidationState Normal sans message, IsLoading presse visuel, FilePicker hover, Circular superpose, PresetSwatchSize 32, ComboBox aligne TextBox, oeil +1px, strength dessous, exemples separes FilePicker/PasswordBox, IsRegexValid, LinkClicked.
