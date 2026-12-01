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
(`Pages/PageFicheFilm.xaml.cs:119`).

Vérification faite ici : compilation 0 erreur, balayage de résolution des
ressources (0 manquante), parité des clés FR/EN, couverture des 31 contrôles.
Le rendu visuel et le démarrage restent à valider sous Windows (machine de
build Linux : WPF ne s'exécute pas ici).

---

## 1. Ce qui a marché tout seul

- **Démarrage en 3 étapes** : référence de projet + `xmlns:custom` + contrôle
  en XAML. Le README est exact ; l'app compile du premier coup.
- **Branchements XAML** : tous les événements branchés en XAML ont compilé du
  premier coup — TextChanged, SelectionChanged, PasswordChanged, ValueChanged
  (Rating, NumericUpDown, ProgressBar), PageChanged, SelectedDateChanged,
  FilePicked, SuggestionChosen, Click dans un DataTemplate, Checked/Unchecked.
  Aucun quirk wpftmp rencontré dans cette app.
- **Événements v54** : chaque valeur qui change lève un vrai événement
  (clavier, souris, code, Binding). Observer l'app sans polling fonctionne :
  le badge « * » de modifications non sauvegardées (PageFicheFilm) ne tient
  que par abonnements aux événements.
- **Bindings TwoWay qui marchent sans y penser** : Rating.Value,
  Pagination.CurrentPage, ToggleSwitch/CheckBox IsChecked, Slider.Value,
  RangeSlider Lower/Upper, TagBox.Tags, TimePicker.SelectedTime,
  ColorPicker.SelectedColor, SegmentedControl SelectedIndex. La coercition
  façon RangeBase préserve les bindings (une note 4,5 survit au bornage).
- **ThemeManager** : `ApplyTheme("Dark")` en une ligne ; tout ce qui est lié
  en `{DynamicResource Theme*}` suit instantanément. Le thème personnalisé
  (accent choisi) se fait par `RegisterTheme` + `ApplyTheme`.
- **DataHelper** : `Data="page=films"` en XAML, `FindByData` pour
  synchroniser la navigation, `FindByDataName` pour les chips — exactement
  comme documenté.
- **Molette** : l'arbitrage « souris dans mon objet → il défile, sinon la
  page défile » fonctionne avec **zéro code de molette dans l'app** :
  ScrollViewerCustom, listes, RichTextBox et relais aux bouts sont gérés par
  la librairie. C'est la réponse concrète à la question de Samuel du 06:04.
- **Toast** : Title/Message/IsOpen/Duration simples ; **FilePicker** :
  Mode=Save existe, annulation silencieuse, DefaultExt sans point accepté.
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

### ComboBoxCustom : pas de SelectedIndex

C'est un Control, pas un Selector : seul `SelectedItem` (object) existe.
Logique par index = liste gardée en code + IndexOf. Poser un SelectedItem
absent de l'ItemsSource ne montre rien (pas d'erreur) → repli manuel. Cast
`as string` défensif partout (SelectedItem vaut null sans sélection).

### SegmentedControl : items non traduisibles par ressource

`SegmentedItem` n'est pas un DependencyObject : impossible de mettre
`{DynamicResource}` sur Text. Les segments sont construits en code et
**reconstruits à chaque bascule de langue** (sauvegarder/restaurer l'index +
garde, car remplacer ItemsSource fait tomber la sélection à -1 et lève
SelectionChanged). SelectedIndex vaut -1 par défaut : il faut le poser en
code, sinon aucun segment actif au démarrage.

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

### Rating : arrondi silencieux sans AllowHalfIcons

Sans `AllowHalfIcons="True"`, la coercition arrondit Value à l'entier : les
notes semées 4,5/3,5/2,5 auraient été modifiées à l'ouverture. Rien ne le
signale au point d'usage ; il faut découvrir la propriété.

### ProgressBarCustom : pas d'IsIndeterminate, pinceaux propres

Seul CircularProgressBarCustom a IsIndeterminate → la progression de
sauvegarde est simulée par un DispatcherTimer (~25 lignes). Et le rendu
ignore Background/Foreground : il faut TrackBrush/FillBrush
(+ PercentageForeground), défauts non thématisés. Chaque contrôle a ses noms
de pinceaux (Suggestion*, Selected*, Fill/Track/Thumb, On/Off, Filled/Empty…)
à découvrir par lecture du code source — aucun style « theme-aware » par
défaut n'est fourni aux apps externes.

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

### App.xaml : les 10 pinceaux Light recopiés à la main

Pour que le designer résolve les `{DynamicResource Theme*}`, App.xaml doit
définir les 10 brushes avec les valeurs Light — duplication des défauts de
`Theme` (la vitrine fait pareil). Le README « Using it (3 steps) » ne
documente pas cette exigence.

### Theme sans Clone()

« Base sombre + mon accent » = copier les 10 pinceaux à la main (~15 lignes
dans DonneesService.AppliquerTheme). Un `Clone()` ou un constructeur de copie
éliminerait la colle.

### Toast : ni Type, ni helper Show

Aucune propriété de sévérité (succès/erreur visuellement indiscernables — le
paramètre `succes` de AfficherToast est inutilisable visuellement), aucun
helper statique : une instance par fenêtre, Title/Message/IsOpen posés à la
main, file d'attente = code app.

### Badge : pas par item de liste

Le Badge existe sur les contrôles, pas sur les ListBoxItem (classe WPF). La
pastille « nombre de films vus » de la navigation est fabriquée à la main
(Border + TextBlock + logique de visibilité). Le Badge système est démontré
ailleurs : badge « * » de modifications non sauvegardées sur le bouton
Sauvegarder de la fiche.

### Chips : aucun état « sélectionné » sur ButtonCustom

Le surlignage du chip genre actif est de la colle manuelle complète
(FindByDataName pour tout remettre à ThemeSurface, FindByData +
SetResourceReference ThemeAccent pour l'actif). SetResourceReference est
nécessaire (assigner un pinceau direct gèlerait le thème) — pas évident à
découvrir. Les chips étant statiques en XAML (FindByData = arbre logique),
leurs 8 valeurs de genre restent codées en dur dans la page ; les ComboBox
lisent la liste canonique `DonneesService.GenresFixes`
(`Services/DonneesService.cs:130`) — un genre sans film ne disparaît donc
pas des filtres.

### FilePicker : défauts français codés en dur, FilePicked sans chemin

DialogTitle « Choisir un fichier » et ButtonContent « Parcourir… » par
défaut : en mode English ils resteraient français si l'app ne les écrase pas
(fait via DynamicResource). Les libellés du Filter n'ont aucun mécanisme de
langue (texte codé en dur, restera français en mode English). FilePicked ne
transporte pas le chemin (handler nu) : on relit SelectedFilePath. Taper un
chemin dans le champ ne déclenche pas FilePicked (documenté) alors que le
champ visible laisse croire le contraire. SelectedFilePath doit être remis à
"" à la réouverture de la fiche, sinon l'ancien chemin reste affiché.

### ColorPicker : pas d'état « aucune couleur », événements en continu

SelectedColor est un Color non-nullable (défaut Black) alors que le modèle a
CouleurAccent = "" : l'app lit Resources["ThemeAccent"] pour afficher sans
enregistrer, et repose SelectedColor à la main à la bascule de thème.
Conversion hex manuelle (le ColorToHexConverter de la lib est un
IValueConverter XAML, indécouvrable en code-behind). ColorChanged part en
continu pendant le glissement des curseurs : chaque pas = écriture JSON +
AppliquerTheme ; aucun événement « choix terminé » pour différer.

### TimePicker vs modèle, TagBox, divers types

SelectedTime nullable et effaçable vs HeureRappel TimeSpan : repose de
l'ancienne heure si null. TagBox.Tags est `ObservableCollection<string>?`
malgré un constructeur qui crée la collection → garde `?? new()` ; le TagBox
modifie la collection sur place → clonage à l'ouverture ou « Retour » garde
les tags modifiés. CheckBox.IsChecked `bool?` → `== true` partout.
NumericUpDown.Value `double` → `(int)Math.Round` + Format="0" pour un champ
entier (durée, films par page).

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

### DatePicker : SelectedDate en code ne déplace pas DisplayDate

Poser `SelectedDate` en code synchronise le texte et le calendrier, mais ne
déplace pas `DisplayDate` : pour Le Parrain (1972), le calendrier s'ouvrait
sur le mois courant. Contournement : poser aussi
`dateSortie.DisplayDate = _copie.DateSortie` (`Pages/PageFicheFilm.xaml.cs:89`).
Invisible quand les dates sont récentes, gênant dès qu'elles sont anciennes.

### Pagination : entièrement manuelle

Calcul de TotalPages, Skip/Take, retour à la page 1 à chaque filtre, garde
anti-cascade (poser TotalPages borne CurrentPage et lève PageChanged).
TotalPages vaut 10 par défaut → `TotalPages="0"` en XAML pour éviter un
flash de 10 pages avant le premier Rafraichir. ItemsControl sans
virtualisation : les cartes sont régénérées à chaque page (bindings à zéro ;
sans conséquence à 6 par page).

### RangeSlider / SearchBox : événements sans « fin de geste »

RangeSlider n'a pas d'événement de fin de glissement : Lower/UpperValueChanged
partent à chaque pas → Rafraichir complet à chaque pas. SearchBox :
SuggestionChosen arrive après TextChanged (le texte est posé avant
l'événement) → le filtre a déjà tourné, le handler refait un Rafraichir
redondant ; ItemsSource des suggestions reconstruit à chaque frappe.

### Langue : les textes posés en code ne suivent pas

Les {DynamicResource} basculent seuls, mais les textes composés en code
(titre de page, étiquette de note, segments, compteurs) exigent un abonnement
LangueChangee + repose manuelle dans chaque page. La Language de la fenêtre
(correcteur) se pose par fenêtre. C'est le prix du niveau app décidé par
Samuel — le mini-mécanisme lui-même tient en ~30 lignes.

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

## 3. Code de colle dupliqué (candidats à migrer dans la librairie)

Selon le principe de Samuel, ce que l'app de test a dû écrire et que tout
projet externe réécrirait :

1. **Le trio Theme* sur chaque champ** (RA5.4) — le plus gros volume.
   Candidats : poser le Foreground des champs en SetCurrentValue (un Style
   pourrait alors le remplacer), ou fournir des styles par défaut
   « theme-aware » dans la librairie.
2. **Les 10 pinceaux Light dans App.xaml** — candidat : un ResourceDictionary
   fourni par la librairie, fusionné en une ligne.
3. **La copie des 10 pinceaux de Theme** pour « base + accent » — candidat :
   `Theme.Clone()`.
4. **La reconstruction des segments à la bascule de langue** — candidat :
   SegmentedItem en DependencyObject (Text en DP), ou une propriété Key
   résolue via les ressources.
5. **Les gardes de chargement partout** — les événements levés par les poses
   en code sont corrects (c'est le contrat v54), mais le patron de garde
   n'est documenté nulle part ; candidat : une recette dans le README
   (« charger sans déclencher : le garde _chargement »), ou une API de pose
   silencieuse.
6. **Le surlignage de chip actif** — candidat : un état sélectionné sur
   ButtonCustom (ou un ToggleButtonCustom).
7. **Le helper Toast** (une instance + IsOpen à la main, succès/erreur
   indiscernables) — candidat : propriété Type/Severity, ou helper statique
   Show.
8. **La pastille de navigation fabriquée à la main** — candidat : badge par
   item (propriété attachée Badge sur ListBoxItem ?).
9. **La fausse progression de sauvegarde** — candidat : IsIndeterminate sur
   ProgressBarCustom (harmonisation avec CircularProgressBarCustom).
10. **Le suivi de modifications** (badge « * ») : ~10 abonnements
    d'événements — c'est le prix normal de l'observation, et les événements
    v54 le rendent possible ; pas un candidat librairie, mais la preuve que
    le modèle d'événements suffit.

Ce qui est resté côté app à juste titre : pagination Skip/Take, copie de
travail de la fiche (Clone du modèle = code app), mini-mécanisme de langue,
validation (titre requis), JSON.

## 4. Manques (ce qu'un junior chercherait)

- `IsIndeterminate` sur ProgressBarCustom.
- `SelectedIndex` / `SelectedValue` sur ComboBoxCustom.
- Toast : Type/Severity, helper Show, file d'attente.
- Badge par item de liste.
- Bouton bascule (chip avec état sélectionné).
- `Theme.Clone()`.
- Événements « geste terminé » (fin de glissement ColorPicker, RangeSlider,
  Slider) pour différer les sauvegardes.
- Pose de valeur silencieuse (ou recette de garde documentée).
- README : l'exigence App.xaml (pinceaux Theme* par défaut) n'est pas dans
  « Using it (3 steps) » ; ThemeManager, DataHelper n'ont pas de section
  dédiée (seulement la description de la vitrine et l'historique) — la
  découvrabilité repose sur les commentaires XML du code, qui sont bons.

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
| ToastCustom | Login + fenêtre principale |
| AutoCompleteBoxCustom | Fiche (réalisateur) |
| SegmentedControlCustom | PageFilms (Tous/Vus/À voir), statistiques (période) |
| ScrollViewerCustom | Zone de contenu principale |
| RangeSliderCustom | Filtres (note min/max) |
| PaginationCustom | PageFilms |
| DividerCustom | Sidebar, statistiques, paramètres |
| RichTextBoxCustom | Fiche (critique, Markdown) |

Services : ThemeManager ✓ (thèmes + personnalisé), DataHelper ✓ (navigation +
chips), Badge ✓ (badge « * » de sauvegarde ; pastille de navigation fabriquée
à la main — constat §2), Néon ✓ (Connexion, Sauvegarder). LanguageManager :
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
