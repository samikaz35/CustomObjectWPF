# Cahier de règles — CustomObjectWPF

*Version 2.6 · 2026-12-06 · Projet WPF (C#, .NET 10, Windows) · état du code : v59*

*Historique : 
v2.6 écrit par Muse (avec l'accord direct de Samuel du 2026-12-06 — ajout de la règle 11.9) 
v2.5 écrit par Samuel 
v2.4 écrit par Muse (avec l'accord de Samuel — découpage de la librairie approuvé le 2026-11-29) 
v2.3 écrit par Muse (avec l'accord de Samuel) 
v2.2 écrit par Samuel 
v2.1 écrit par Muse 
v2.0 écrit par Muse 
v1.0 écrit par Claude 
v0.1 écrit par Samuel*

*Changements de la v2.6 : Ajout de la règle 11.9 (surlignage des rapports de test), sur l'accord direct de Samuel du 2026-12-06*
*Changements de la v2.5 : Ajout des règles concernant GitHub*

## Comment lire les numéros

Chaque règle est une Règle d'affaire (RA). Dans ce document, les règles sont numérotées 1.1, 2.1, etc. Le premier chiffre = la section, les suivants = la règle et ses sous-règles, séparés par des points. Une lettre = un sous-point d'une règle.

- **1.2** = section 1, règle 2.
- **2.2.1** = section 2, règle 2, sous-règle 1.
- **3.5.a** = section 3, règle 5, sous-point a.

Pour citer une règle, on donne son numéro avec RA devant (ex. « selon RA9.3 »), pour qu'on comprenne tout de suite qu'on parle d'une règle.

## Règles à suivre en tout temps

- **0.1** Samuel a toujours le choix final, il est ouvert à la discussion cependant.
- **0.2** Si on n'est pas certain, on demande toujours à Samuel.
- **RA1.2** — L'ordre de priorité : 1) la demande du jour de Samuel, 2) ce cahier, 3) les habitudes de l'IA. (Renvoi à la règle 1.2.)
- **RA4.1** — Vérifier la classe de base d'abord. (Renvoi à la règle 4.1.)

## 1. Comment utiliser ce cahier

- **1.1** Samuel envoie ce cahier avec chaque demande importante. L'IA le relit au complet avant de répondre, et ce à chaque réponse.
- **1.2** Ordre de priorité : **1)** la demande du jour de Samuel, **2)** ce cahier, **3)** les habitudes de l'IA. Si la demande contredit une règle, on fait la demande et on le signale, il serait bien de signaler la contradiction de la règle en la citant et expliquer pourquoi cela pourrait causer problème, Samuel tranchera.
- **1.3** Si une règle est ambiguë ou si deux règles se contredisent, on demande à Samuel avant de coder. On ne devine pas.
- **1.4** On n'invente pas de règle. Ce qui n'est pas ici, c'est une question, pas une permission.
- **1.4.1** On ne peut ajouter ou modifier une règle que sous l'accord de Samuel, sinon la modification de ce document est impossible. (Si Samuel donne son accord pour modifier, l'IA peut modifier le document.)

## 2. Principes de base

- **2.1** **Tout doit être le plus customisable possible.** Chaque partie visible d'un contrôle (couleur, coins, taille, espacement, icône, police) a sa propriété. Les défauts ne forcent rien (section 5).
- **2.2** **1 propriété = 1 exemple.** Chaque carte de la vitrine montre une seule propriété.
  - **2.2.1** Exceptions : la carte « Par défaut », les cas d'utilisation (quantité, note sur 10, prix, courriel, téléphone, PIN…), les démos « en action » (ex. `IsLoading`), et les cartes de vérification marquées comme telles.
  - **2.2.2** Chaque exemple récent porte le label de la version dont il vient (ex. : V31). (Seulement pour les exemples récents, à partir de maintenant. Pour les anciens exemples, on fait comme si leurs labels avaient déjà expiré.)
    - **2.2.2.1** Le label expire après 5 versions : on le supprime. (Exemple : on est à la V32, on supprime donc les labels disant V26 et moins.) Cela sert à la lisibilité et à repérer facilement les nouveautés dans la navigation.
      - **2.2.2.1.1** Exception : si on modifie un élément qui date d'une vieille version, on lui met le label de la nouvelle version. (Exemple : on modifie le système de CornerRadius du bouton, qui date d'une vieille version → on lui met le label V32.)
- **2.3** Les propriétés **déjà dans WPF mais importantes au fonctionnement** (et difficiles à trouver) ont aussi leur carte, marquée « propriété de base de WPF » (ex. `GroupName`, `MaxLength`, `DisplayMemberPath`, `IsDropDownOpen`).
- **2.4** **Un fichier par contrôle pour la librairie** (depuis la v35, à la demande de Samuel) : `ButtonCustom.cs`, `RatingCustom.cs`, etc. (21 fichiers), + `Common.cs` (helpers et converters partagés : `NeonHelper`, `FirstNonNullBrushConverter`…) + `Version.cs` (`VERSION` + historique, un seul endroit). Même namespace `CustomObjectWPF.Model`, même API, aucune dépendance, aucun NuGet. Les icônes (œil, loupe, X) restent en base64 dans les `.cs`, **TOUT** doit se trouver dans les `.cs`. L'enum d'un contrôle va dans le fichier du contrôle (ex. `RatingShape` dans `RatingCustom.cs`). Le `.csproj` SDK-style prend tous les `.cs` du dossier automatiquement : pas besoin de toucher au `.csproj` pour ajouter un fichier.
- **2.5** Les contrôles gardent le comportement normal de WPF : `Style`, `Trigger` et `Binding` doivent continuer à marcher.
- **2.6** Honnêteté d'abord : on dit toujours ce qui est vérifié et ce qui ne l'est pas (section 10).

## 3. Le feu vert

- **3.1** **Par défaut, chaque ajout doit avoir l'accord de Samuel.** Une nouvelle propriété, un nouveau contrôle ou un nouvel exemple : on propose d'abord, on code après son accord.
- **3.2** **Exception : le feu vert.** Samuel peut donner le feu vert à une IA précise (le plus souvent Muse). Avec le feu vert, cette IA ajoute propriétés, contrôles et exemples sans demander avant.
- **3.3** Le feu vert est accordé à une IA en particulier, pas à toutes. Si Samuel teste une autre IA, cette autre IA n'a PAS le feu vert tant que Samuel ne le lui donne pas explicitement. Chaque IA repart de la règle par défaut (accord de Samuel pour chaque ajout) sauf si Samuel lui donne le feu vert.
  - **3.3.1** Un feu vert est à « usage unique » : il vaut pour une seule livraison. Après cette livraison, l'IA ne l'a plus et doit attendre de le ravoir. (Un feu vert couvre toute la livraison, même si elle contient plusieurs ajouts.)
- **3.4** Samuel peut retirer le feu vert à tout moment. Si Samuel dit « retire X », on retire tout (code, exemple, bloc de code, README).
- **3.5** Avec le feu vert, on doit quand même :
  - **3.5.a** vérifier d'abord ce que la classe de base fournit déjà (section 4) ;
  - **3.5.b** lister chaque ajout à la fin, avec une phrase « pourquoi ».
  - **3.5.c** Vérifier si tout fonctionne
  - **3.5.d** Suivre toutes les règles établies
- **3.6** Le feu vert **ne couvre pas** :
  - **3.6.a** changer un défaut existant ;
  - **3.6.b** renommer ou supprimer une propriété publique ;
  - **3.6.c** modifier le look par défaut d'un contrôle existant ;
  - **3.6.d** toucher à ses visuels (section 15) ;
  - **3.6.e** les propriétés refusées (section 13).
- **3.7** Le feu vert n’autorise pas la modification du document des règles

## 4. Avant d'ajouter une propriété

- **4.1** **Vérifier la classe de base d'abord.** Pas de nouvelle propriété si une propriété héritée fait le travail (ex. `Background` sur `CheckBox`, `Minimum` / `Maximum` / `Value` sur `Slider`). Précédent : `CheckedBackground` a été refusée parce qu'elle dupliquait `Background`.
- **4.2** Chercher aussi les usages existants dans `MainWindow.xaml` avant d'ajouter quoi que ce soit.
- **4.3** **Clavier : on laisse la classe de base faire.** Pas d'`OnKeyDown` qui répète ce que la base fait déjà (sinon chaque flèche bouge de 2 × `SmallChange`). Pour devancer la base, utiliser `PreviewKeyDown`.
- **4.4** Réutiliser les noms existants : `CornerRadius`, `Neon` / `NeonRadius` / `NeonColor`, `Watermark` / `WatermarkColor`, `FocusedBorderBrush`, `HoverBackground` / `PressedBackground`, `SelectedItem*`, `Icon*`, etc.
- **4.5** Un nouveau champ de saisie reçoit : `Néon`, `CornerRadius`, `FocusedBorderBrush`, `Watermark` (+ `WatermarkColor`) si nécessaire, et des propriétés d'hover. (« Si nécessaire » : seulement quand ça a du sens — un CheckBox ne peut pas avoir de Watermark, ça serait complètement illogique. « Propriétés d'hover » : toutes les réactions d'hover possibles pour ce contrôle.) **`ListBoxCustom` n'a pas de Néon** (c'est voulu).
  - **4.5.a** On vérifie à chaque fois si une propriété présente sur un nouveau contrôle manque à un ancien contrôle (ex. : un ancien contrôle n'a pas de Néon). Dans ce cas, on part du principe que l'ajout est approuvé : on informe Samuel et on ajoute la propriété. Si Samuel dit non, on ne l'ajoute pas et on retire l'ajout. Si un contrôle n'a volontairement pas une propriété, on met une note dans le `.cs` pour qu'on sache que c'est normal et voulu.

## 5. Valeurs par défaut

- **5.1** **Défaut neutre** : `null` pour un brush, avec retombée sur la valeur héritée (via `FirstNonNullBrushConverter`).
- **5.2** Un nouveau défaut se vérifie **contre la vraie fenêtre sombre de Samuel**, pas seulement contre la vitrine. (Précédent : `HoverBackground` / `PressedBackground` en `#E4E4E4` / `#A8A8A8` rendaient les boutons sombres illisibles ; la vitrine claire cachait le bug.)
- **5.3** `SetCurrentValue` pour les défauts de thème, jamais d'assignation directe (une assignation crée une valeur locale qui bat un `Style`). `Background` n'est pas hérité : `SetCurrentValue` marche.
- **5.4** **Exception propriété héritée** (ex. `Foreground`) : `SetCurrentValue` perd contre l'héritage, donc on utilise `SetValue` **et on le dit franchement** dans le README : un attribut XAML reprend le dessus, mais un `Setter` de `Style` ne peut pas l'écraser.
- **5.5** Assignation directe seulement pour ce qu'aucun `Style` n'est censé définir (ex. `RenderTransformOrigin`).
- **5.6** Tester avec un `Style` implicite dans la fenêtre démo (ex. fond `DarkRed`, `Foreground` blanc) et confirmer que le contrôle le suit.
- **5.7** Thème blanc par défaut : fond blanc, texte noir, bordure `#FFABADB3`, taille de base 200 × 32, sélection cyan `#FF00D1FF` + texte noir, Watermark gris `#FF808080` à opacité fixe 0,6. (Les onglets non sélectionnés du `TabControlCustom` sont sombres par choix.)
- **5.8** **Harmonisation : un même défaut doit être le même partout, sur tous les contrôles**, sauf raison précise notée dans le cahier. (Nouvelle règle, 2026-11-28.)
  - **5.8.1** `NeonRadius` : défaut 20 partout. (Avant : 20 sur les 12 premiers contrôles, 12 sur les 5 plus récents — l'harmonisation dans le code reste à appliquer, voir section 14.)

## 6. Ordre de chargement XAML et état visuel

- **6.1** **Null check au début de chaque handler qui touche un autre contrôle nommé** (`ValueChanged`, `Checked`, `Unchecked`, `SelectionChanged`, `TextChanged` se déclenchent pendant le parsing, avant que les contrôles suivants existent). Pas de null guard pour les handlers d'entrée utilisateur après chargement (clics de bouton).
- **6.2** L'état visuel initial se définit dans `OnApplyTemplate` à partir de la valeur actuelle de la propriété : les `EnterActions` / `ExitActions` ne se déclenchent que sur une transition (précédent : pastille du `ToggleSwitch` à gauche quand `IsChecked` valait déjà `True`).
- **6.3** Dans `OnApplyTemplate`, se désabonner avant de se réabonner (pattern déjà utilisé par `NumericUpDownCustom` et `DatePickerCustom`).
- **6.4** Les parties du template (`FindName`) sont `null` tant que le template n'est pas appliqué : le code doit le gérer (voir `RefreshNeon`).
- **6.5** Ne pas poser en code une valeur locale (ex. `Visibility`) qui bloque un `Trigger` (précédent : le point du `RadioButtonCustom`, réglé en passant à l'opacité).
- **6.6** Les `Freezable` d'un template sont gelés : pour animer, créer l'objet en code (précédent : le `RotateTransform` de `IsLoading`).

## 7. Zone cliquable et interactions

- **7.1** Attacher les handlers souris à la **grille racine**, pas à un élément interne mince (précédent : clic de piste du `Slider` branché sur 6 px dans un contrôle de 18 px).
- **7.2** Ignorer les clics qui tombent sur la pastille (pas de saut de valeur avant un drag) ; donner le focus au contrôle sur un clic de piste ; vérifier la zone cliquable **dans les deux orientations**.
- **7.3** `IsLoading` : le clic est ignoré via `OnClick`, **sans toucher à `IsEnabled`**.
- **7.4** Penser aux divisions par zéro (ex. `Maximum = Minimum` : la barre est vide).

## 8. Effets et texte

- **8.1** `DropShadowEffect` sur une **couche interne derrière le contenu**, jamais sur le contrôle lui-même (ça désactive ClearType et floute le texte).
- **8.2** Passer par `NeonHelper.ApplyEffect`, ré-appliquer l'effet dans `OnApplyTemplate` et mettre `Effect = null` à la racine.

## 9. Livraison des fichiers

- **9.1** On livre **seulement les fichiers modifiés**, **un par un** (pas de zip), **complets, sans ellipses**, à télécharger. On précise quels fichiers n'ont **pas** changé et on ne les envoie pas. (Depuis le découpage v35, « les fichiers modifiés » = les petits fichiers des contrôles touchés, pas toute la librairie. Exception : la migration v35, livrée une seule fois en zip avec les 23 fichiers — après ça, on revient aux fichiers modifiés un par un.)
  - **9.1.1** On ne renvoie pas le fichier des règles, sauf si une modification est demandée.
- **9.2** Si le `.csproj` est touché, on l'inclut, plus les nouvelles images.
  - **9.2.a** Si on ne l'a pas, on le demande à Samuel avant de remettre la version finale.
- **9.3** **Jamais de copier-coller depuis l'aperçu** : ça recrée un espace + BOM invisible au début du fichier (erreur MC3000). Toujours le fichier complet à télécharger.
- **9.4** On conserve **l'encodage et les fins de ligne** de chaque fichier tels que fournis : UTF-8 sans BOM ; les fichiers `.cs` de la librairie, `MainWindow.xaml` et `README.md` en CRLF ; `MainWindow.xaml.cs` en LF.
- **9.5** Mark of the Web : l'enlever des fichiers extraits avant de builder, sinon le build refuse les fichiers Resources. Les noms de fichiers accentués sont identiques sur disque et en XAML.
- **9.6** Un dossier neuf a besoin de `App.xaml` + `App.xaml.cs` (point d'entrée) et du dossier `Images/` (5 PNG chargés depuis le disque en XAML).
- **9.7** Un seul message consolidé. Pour le téléphone de Samuel (il ne peut pas ouvrir le XAML), on donne des aperçus quand c'est utile ; on ne peut pas produire un vrai rendu WPF, donc toute image faite par l'IA est **une maquette, étiquetée comme telle**.
- **9.8** Dès qu'on trouve un bug dans un fichier déjà livré, on le dit tout de suite à Samuel, avec la ligne exacte, le fix et le check qui le prouve.

## 10. Vérification

- **10.1** **Compiler pour vrai quand c'est possible.** Si l'IA ne peut pas compiler (pas de SDK .NET, pas de Windows), elle le dit **au début** de sa réponse : la livraison est « relue, non compilée », et le README l'indique pour cette version. *(Note : Muse a le SDK .NET 10 et compile les projets WPF pour vrai — la v31 a été compilée par Muse le 2026-11-28 : 0 erreur.)*
- **10.2** On relit les fichiers modifiés de haut en bas avant de les envoyer : items de ce cahier, flags commentés, resets d'état manquants, désabonnements d'événements, divisions par zéro.
- **10.3** Sans compilation, on fait **systématiquement** ces contrôles statiques et on donne le résultat :
  - **10.3.a** accolades et parenthèses équilibrées (avant / après) ;
  - **10.3.b** XAML bien formé (XML) ;
  - **10.3.c** `x:Name` uniques ;
  - **10.3.d** noms utilisés par le code-behind présents dans le XAML ;
  - **10.3.e** attributs XAML comparés aux vraies propriétés de chaque contrôle ;
  - **10.3.f** handlers référencés en XAML existants ;
  - **10.3.g** noms de ressources identiques (accents inclus) ;
  - **10.3.h** chaque propriété a son exemple **et** sa place dans le bloc « Code à copier-coller ».
- **10.4** Erreur du designer disant qu'un type n'existe pas dans un `clr-namespace` : c'est un symptôme, pas une cause (le build a échoué, donc pas d'assembly). Lire d'abord l'Error List filtrée sur *Build*, puis vérifier dans l'ordre : handler référencé en XAML inexistant → page / type référencé inexistant → nom de ressource qui ne correspond pas exactement.
- **10.5** Avant de théoriser sur un crash, on demande à Samuel le **message d'erreur exact et la stack trace**.
- **10.6** On ne dit rien à partir d'un affichage tronqué : on relit la ligne entière. Si on se trompe, on le dit.
- **10.7** On teste chaque contrôle **dans un projet isolé**, jamais dans un projet partagé (en v26, des sous-agents se sont écrasé les fichiers ; l'ancien dossier `TestCustomControls` est corrompu et ne doit plus servir).
- **10.8** Piège connu : `DatePickerCustom` formate en `InvariantCulture` pour garder les « / » de `dd/MM/yyyy` (en fr-CA, le séparateur de la culture peut être « - »). Ne pas passer en `CurrentCulture` sans accord.

## 11. À mettre à jour à chaque modification

- **11.1** `Version.cs` : `VERSION` **+1** et une ligne d'historique au format `vNN (AAAA-MM-JJ) : …`, qui explique aussi le **pourquoi**. (La `VERSION` et l'historique complet vivent dans `Version.cs` depuis le découpage v35 ; la constante `LibraryVersion.Version` porte le même numéro.)
- **11.2** `MainWindow.xaml` : titre `Vitrine CustomObjectWPF — vNN` et barre latérale `vNN — N contrôles`.
- **11.3** Nouvelle propriété : une carte d'exemple (titre = nom de la propriété, avec `(nouveau vNN)` si elle est nouvelle ; description = ce que ça fait + la valeur par défaut ; un seul contrôle), le bloc « Code à copier-coller » complété, le tableau du contrôle dans le README, l'historique.
- **11.4** Nouveau contrôle : entrée dans `_navItems`, page `page_<Nom>` (`Visibility="Collapsed"`), `TextBox` `code_<Nom>` rempli dans `RemplirCodesCopierColler()`, carte sur l'accueil, et dans le README : tableau de présentation, section détaillée, recette si utile, compteur de contrôles.
- **11.5** Conventions de la vitrine : cartes `CarteExemple` avec `TitrePropriete` + `Description` ; la carte « Par défaut » en tête de page ; noms `comboDemoN`, `btn…Demo`, `page_<Nom>`, `code_<Nom>` ; les blocs de code sont des chaînes verbatim `@"…"` avec guillemets **doublés** (`""`).
- **11.6** README : version en tête, nombre d'exemples et de blocs **comptés par script** (pas de chiffre au jugé), tableau, historique. Il ne dit jamais « compilé » pour une version qui ne l'est pas.
- **11.7** `Rapport de test` (gabarit de test) : à chaque version, il est mis à jour — chaque propriété ajoutée y est ajoutée, chaque propriété ou contrôle retiré en est retiré, et la date de la version y est inscrite. (Le gabarit liste toutes les propriétés de tous les contrôles + l'interface de la vitrine.)
- **11.8** Projets de test (MesFilms et StressTest) : à chaque version, chaque propriété, événement, effet ou comportement ajouté à la librairie y est ajouté — exemple d'usage normal dans MesFilms, scénario qui le pousse à bout dans le StressTest ; chaque retrait y est retiré ; les rapports de test des deux projets sont régénérés par script et la date de la version y est inscrite.
- **11.9** Surlignage des rapports de test (modèle de Samuel, formalisé le 2026-12-06 sur son accord direct) : dans le gabarit de test (11.7), chaque ligne porte une couleur selon son origine — **orange** = modification demandée par Samuel, **jaune** = nouveau, **bleu** = aurait pu être affecté par un changement. Une ligne ne porte qu'une couleur : en cas de conflit, la précédence est **orange > jaune > bleu**. Chaque couleur a son suffixe dans le titre de la ligne : jaune = « (nouveau vXX) », orange = « (à revoir) », bleu = « (affecté vXX) ». Les couleurs **s'accumulent depuis le dernier rapport rempli par Samuel** : une ligne colorée garde sa couleur d'une version à l'autre tant que Samuel n'a pas rempli le rapport ; après remplissage, les couleurs sont réinitialisées (le compteur repart de zéro). Une remise spéciale (livraison hors du rythme normal des versions) donne lieu à un **rapport complet**, avec le surlignage accumulé au complet.

## 12. Règles propres aux contrôles

- **12.1** `PasswordBox` est scellé en WPF (CS0509) : `PasswordBoxCustom` et `PasswordRevealCustom` sont des wrappers `Control` autour d'un vrai `PasswordBox`, avec `Password` bindable.
- **12.2** `SearchBoxCustom` : `Search` (Entrée) et `SearchIconClicked` (clic sur la loupe), deux événements séparés.
- **12.3** `NumericUpDownCustom` : `Format` + enum `StepSymbols` (`Triangles` ▲/▼ par défaut, `PlusMinus`, `Chevrons`, `Arrows`). `UpText` / `DownText` sont retirés pour de bon.
- **12.4** `ComboBoxCustom` : liste en `Popup` (suit le champ au défilement), `DisplayMemberPath`, `IsEditable` avec Placeholder en watermark gris (opacité 0,6), champ vide quand rien n'est choisi.
- **12.5** `ToggleSwitchCustom` : images de piste et de pastille (`OnTrackImage`, `OffTrackImage`, `OnThumbImage`, `OffThumbImage`, `null` = la couleur) ; exemple jour / nuit = ciel + soleil / lune.
- **12.6** `RadioButtonCustom` : `GroupName` hérité, `CheckColor`, `BoxSize`, `BoxSpacing`, `BorderHover` ; le point passe par l'opacité, diamètre = `BoxSize` / 2.
- **12.7** `ProgressBarCustom` : `ShowPercentage`, `FillBrush` / `TrackBrush`, `BarHeight`, `CornerRadius` par défaut 6 (1000 = pilule).
- **12.8** `DatePickerCustom` : `SelectedDate` TwoWay, `DateFormat` `dd/MM/yyyy`, `FirstDayOfWeek` `Monday` (= première colonne), vrai `Calendar` en `Popup`, icône calendrier dessinée en code (`BuildCalendarIcon`), `CalendarIconColor` `null` = `Foreground`, `CalendarBackground` (accepte un `ImageBrush`). Depuis v31, un champ vide efface la date.
- **12.9** `TabControlCustom` : vrai `TabControl` dessous, enum `TabPosition` ; `TabHeight` 32 ; `TabSpacing` 4, posé sur le `tabBorder` et appliqué **dans le sens de la barre** (gauche / droite en `Top` / `Bottom`, haut / bas en `Left` / `Right`, depuis v31) ; la barre touche le contenu ; coins côté contenu carrés (`TabCornerRadiusConverter`) ; onglet sélectionné sans bordure côté contenu et chevauchement de 1 px.
- **12.10** `ExpanderCustom` : `Header`, `IsExpanded` TwoWay, enum `ExpandDirection` (`Down` / `Up`), `HeaderBackground`, `ArrowColor`.
- **12.11** `ButtonCustom` : `IconPosition` (`Left` par défaut, confirmé le 2026-11-28), `IconSpacing` 16 (texte centré), `IconColor` (teinte seulement si l'icône est monochrome), `IsLoading` + `LoadingColor` (`null` = `Foreground`).
- **12.12** `PasswordRevealCustom` : `RevealOnHover` (faux par défaut, l'œil disparaît quand actif), `ShowPasswordStrength` (faux par défaut) + `Strength` (enum `PasswordStrength` : `Weak` / `Fair` / `Good` / `Strong`).

## 13. Décisions déjà prises

- **13.1** **Approuvées (v23) :** `ComboBoxCustom` `IsEditable` + Placeholder ; `PasswordRevealCustom` `RevealOnHover` et `ShowPasswordStrength` ; `ToggleSwitchCustom` `OnContent` / `OffContent` ; `ListBoxCustom` `EmptyText` ; `NumericUpDownCustom` `ShowUpDownButtons`, `IsMouseWheelEnabled`, `ShowButtonsOnHover`, `Prefix` / `Suffix` ; `CardCustom` `HeaderBackground` ; `ButtonCustom` `IconPosition`, `IconSpacing`, `IconColor`, `IsLoading` ; `TextBoxCustom` `ShowClearButton` + `ClearIcon*`.
- **13.2** **Non approuvées :** `IsReadOnly` sur les deux mots de passe ; `ClearClicked` (intérêt incertain ; piste : l'événement transporte l'ancien texte).
- **13.3** **Refusée :** `CheckedBackground` (doublon de `Background`).

## 14. État du projet et questions ouvertes

**État (v35)** : 21 contrôles + page d'accueil ; 312 exemples + 21 blocs « Code à copier-coller » ; librairie découpée en 23 fichiers (un par contrôle + `Common.cs` + `Version.cs`). **Compilée par Muse le 2026-11-29 : 0 erreur** (13 avertissements nullable préexistants, zéro dans le nouveau code). Reste à vérifier visuellement sous Windows : le bouton seul du `FilePickerCustom` avec ses coins arrondis, la Popup du `ColorPicker`, la boîte de dialogue du `FilePicker`, l'animation indéterminée du `ProgressBarCustom`, et les onglets `Left` / `Right` du `TabControlCustom`.

**Questions ouvertes :**
- Règle 5.8 (`NeonRadius` 20 partout) : appliquée dans le code en v32. Fait.
- Pinceaux par défaut créés avec `new SolidColorBrush` sans `Freeze()` (47 occurrences, 7 `Freeze()`) : correction repoussée.
- Le README (section Stack) dit « compile sans erreur, vérifiée à chaque modification » : à nuancer tant qu'une version n'est pas compilée (vrai pour la v31 depuis le 2026-11-28).

## 15. Tes visuels

- **15.1** Quand Samuel confie un de ses visuels (icône, image), on le nettoie ou le retouche **à partir de son fichier, sans rien changer à sa forme** (« change rien à l'icône stp »). On ne le régénère jamais.
- **15.2** Toute modification de forme est une **version séparée**, à son choix explicite.

## 16. Ton et format des réponses

- **16.1** Français, tutoiement, ton direct.
- **16.2** Un seul message consolidé ; le résultat important en premier ; ce qui n'est pas vérifié, dit clairement.
- **16.3** On ne promet jamais de compiler, de tester visuellement ou de voir un rendu WPF quand on ne le peut pas.

## 17. Checklist de fin de livraison

- **17.1** Fichiers livrés : … / fichiers **inchangés** : …
- **17.2** `VERSION` +1 et ligne d'historique ajoutée
- **17.3** Vitrine : titre, barre latérale, cartes (1 propriété = 1 exemple), bloc de code complété
- **17.4** README à jour (version, compteurs calculés, tableau, historique)
- **17.5** Propriétés héritées vérifiées avant tout ajout ; liste des ajouts + « pourquoi »
- **17.6** Ajout d’un log a coté de la solution avec un maximum de détail sur la dernière mise a jour
- **17.7** **Compilé ? oui / non** · **Rendu visuel vérifié ? oui / non**
- **17.8** Bugs trouvés dans des fichiers déjà livrés : signalés (ligne, fix, preuve)
- **17.9** Questions ouvertes mises à jour (section 14)
- **17.10** Gabarit de test mis à jour (ajouts, retraits, date de la version)
- **17.11** Emplacements vérifiés : chaque ajout est du bon côté — librairie (fonctionnement, événements, propriétés) ou vitrine (exemples, explications, validation de démo). Un contrôle doit fonctionner tout seul dans un projet externe.
- **17.12** ~~Traduction vérifiée : chaque exemple a une traduction fonctionnelle français / anglais (aucun texte d'affichage en dur, hors noms de propriétés).~~ **Retirée le 2026-12-02** (Lot 5 v59) : le mode anglais de la vitrine est supprimé à la demande de Samuel — la vitrine est française seulement, la règle est devenue sans objet. UiLanguage de la librairie et README EN restent. Le numéro 17.12 n'est pas réutilisé.
- **17.13** Projets de test couverts : chaque propriété, événement, effet ou comportement ajouté à la librairie est ajouté dans la même version à MesFilms (exemple d'usage normal) et au StressTest (scénario qui le pousse à bout) ; les rapports de test des deux projets sont régénérés en conséquence (lignes ajoutées, retraits retirés, date de la version inscrite).

## 18. GitHub
- **18.1** Chaque push doit être validé par Samuel, Chaque version = 1 push, donc si on as l’accord de créé une version, on as par conséquent l’accord pour push
- **18.2** Avant chaque travail, on synchronise pour être sur que tout les fichiers sont a jour
- **18.3** Après avoir validé les changements apporté, on synchronise (pour envoyer les changements)
	- **18.3.a** Si il y as une fusion, on essaye de validé la fusion en gardant la nouvelle version, on vérifie que les modifications entrante et sortante fonctionne ensemble, et on accepte les modifications qui apporte quelque choses (a moins que le push initial était la pour supprimer)
- **18.4** On push uniquement ce qui a été demander par Samuel, Si on as pas l’accord, on as interdiction de push, même si c’est pour une correction de bug
- **18.5** Interdiction formel de modifier le document des règles ce trouvant dans le git
	- **18.5.1** Exception : Sauf sous l’accord direct de Samuel