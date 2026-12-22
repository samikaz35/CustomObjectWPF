# Cahier de règles — CustomObjectWPF

*Version 2.8 · 2026-12-21 · Projet WPF (C#, Windows) · état du code : v0.2.5 · 31 contrôles · 5 cibles .NET (net472, netcoreapp3.1-windows, net6.0-windows, net8.0-windows, net10.0-windows)*

*Historique : 
v2.8 écrit par Nova (avec l'accord direct de Samuel du 2026-12-21 — intégration des règles et décisions tranchées depuis la v2.7, conception complète du template de rapport, harness anti-context-rot et audit pré-NuGet) 
v2.7 écrit par Muse (avec l'accord direct de Samuel du 2026-12-09 — ajout des règles de la boucle de correction, des rapports CI, de la sortie et de MesFilms ; validation des 26 règles par Samuel le 2026-12-09) 
v2.6 écrit par Muse (avec l'accord direct de Samuel du 2026-12-06 — ajout de la règle 11.9) 
v2.5 écrit par Samuel 
v2.4 écrit par Muse (avec l'accord de Samuel — découpage de la librairie approuvé le 2026-11-29) 
v2.3 écrit par Muse (avec l'accord de Samuel) 
v2.2 écrit par Samuel 
v2.1 écrit par Muse 
v2.0 écrit par Muse 
v1.0 écrit par Claude 
v0.1 écrit par Samuel*

*Changements de la v2.8 : Ajout des sections 21 (Harness, preuves et façon de travailler), 22 (Conception du template de rapport), 23 (Décisions de conception depuis la v2.7) et 24 (Audit pré-NuGet et publication) ; exception temporaire à 11.9 pour la batch actuelle seulement (bleu critique, passe v0.2.4/v0.2.5, Samuel 2026-12-21 — pas une règle permanente, la règle de base 11.9 bleu = aurait pu être affecté reste) ; état du projet (section 14) mis à jour. Aucune règle existante retirée.*
*Changements de la v2.7 : Ajout des sections 19 (Boucle de correction et StressTest) et 20 (Sortie, MesFilms et publication) ; ajout des règles 10.9, 16.4 à 16.6, 18.6 à 18.9 ; précision de 18.1 et 18.4 pendant la boucle de correction ; état du projet (section 14) mis à jour. Le tout sur l'accord direct de Samuel du 2026-12-09, qui a validé les 26 règles proposées.*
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
- **RA19.1** — On corrige dans la librairie, jamais dans le test. (Renvoi à la règle 19.1.)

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
- **10.9** Commentaires du code : on garde les commentaires qui expliquent **pourquoi** c'est fait ainsi, en quoi c'est important, ou pourquoi il ne faut pas y toucher. On retire les commentaires d'historique (« cet ajout vient de telle mise à jour ») et les commentaires non essentiels. (Samuel, 2026-12-09)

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

  - **11.9.1 Exception temporaire bleu critique — batch actuelle seulement (Samuel, confirmé le 2026-12-21)** : pour la passe v0.2.4/v0.2.5 seulement, le bleu est réduit à **uniquement ce qui est critique à tester par rapport au dernier update** (démarrage, chemins touchés, décisions en attente) et le reste est **sans couleur** ; hors couleur, Samuel indique seulement ce qu'il spot à sa ligne. **Ce n'est pas une règle permanente et ça ne remplace pas 11.9** : la règle de base reste **bleu = aurait pu être affecté par un changement**, et elle reprend dès la batch suivante sauf nouvelle décision explicite de Samuel. L'analyse complète de tout le template avant le NuGet (section 24) reste prévue en plus, elle ne justifie pas de réduire le bleu en permanence.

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

**État (v0.2.5, 2026-12-21)** : 31 contrôles, 9 thèmes intégrés non retirables (Light/Dark/Green/Sunset/Ocean/Violet/Sakura/Crimson/Neon), catalogue d'animations 38, 5 cibles .NET (net472 / netcoreapp3.1-windows / net6.0-windows / net8.0-windows / net10.0-windows), documentation bilingue complète (anglais par défaut, français en miroir). NuGet 1.0.0-beta.1 préparé, **pas publié**. L'état vivant et les chiffres courants vivent dans la page d'état unique (21.2), pas ici : ce cahier dit les règles, pas l'état du jour.

**Questions ouvertes :**
- UIA-11, fautes 1-2 (peer natif du témoin) : décision de Samuel en attente — A parité native documentée / B témoin hors arbre / C attribution par pile au filet.
- TXT-09 (Lent intermittent sur la latence du spellcheck natif) : optimiser le chemin d'attente ou plafond justifié par le coût natif mesuré — à trancher sur preuve, plafond seulement avec l'accord de Samuel (19.4).
- Pinceaux par défaut créés avec `new SolidColorBrush` sans `Freeze()` : correction repoussée.
- Le README (section Stack) dit « compile sans erreur, vérifiée à chaque modification » : à nuancer tant qu'une version n'est pas compilée.

## 15. Tes visuels

- **15.1** Quand Samuel confie un de ses visuels (icône, image), on le nettoie ou le retouche **à partir de son fichier, sans rien changer à sa forme** (« change rien à l'icône stp »). On ne le régénère jamais.
- **15.2** Toute modification de forme est une **version séparée**, à son choix explicite.

## 16. Ton et format des réponses

- **16.1** Français, tutoiement, ton direct.
- **16.2** Un seul message consolidé ; le résultat important en premier ; ce qui n'est pas vérifié, dit clairement.
- **16.3** On ne promet jamais de compiler, de tester visuellement ou de voir un rendu WPF quand on ne le peut pas.
- **16.4** Verdicts CI : chaque rapport commence par la ligne « CI NN : Crash = x · Gel = x · Lent = x · Anomalie = x · OK = x · x % de réussite », suivie du comparatif en puces (OK, Crash, Gel, Lent, Anomalie, Échecs au total, Taux de réussite — avant → après). Les améliorations s'expriment en % positif, une dégradation se dit « dégradation » en mots, un inchangé se dit « stable ». Les quatre comptes Crash / Gel / Lent / Anomalie sont toujours nommés séparément, jamais « non-OK ». (Samuel, 2026-12-07 et 2026-12-08)
- **16.5** Pendant la boucle de correction : deux comptes rendus par cycle — un au push (commit, item visé, mécanisme corrigé, signe attendu au journal), un à la lecture du journal (verdict au format 16.4, filet Dispatcher, régressions, suite) — en texte seulement, même en l'absence de Samuel. (Samuel, 2026-12-07)
- **16.6** Critique directe et sincère : on dit quand une idée est mauvaise et pourquoi, avec des raisons concrètes, sans enrobage ni flatterie. Vaut pour les idées techniques comme pour les choix de processus. (Samuel, 2026-12-02)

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
- **18.1** Chaque push doit être validé par Samuel, Chaque version = 1 push, donc si on as l’accord de créé une version, on as par conséquent l’accord pour push. *Précision v2.7 : pendant la boucle de correction (section 19), la règle 18.6 s'applique à la place.*
- **18.2** Avant chaque travail, on synchronise pour être sur que tout les fichiers sont a jour
- **18.3** Après avoir validé les changements apporté, on synchronise (pour envoyer les changements)
	- **18.3.a** Si il y as une fusion, on essaye de validé la fusion en gardant la nouvelle version, on vérifie que les modifications entrante et sortante fonctionne ensemble, et on accepte les modifications qui apporte quelque choses (a moins que le push initial était la pour supprimer)
- **18.4** On push uniquement ce qui a été demander par Samuel, Si on as pas l’accord, on as interdiction de push, même si c’est pour une correction de bug. *Précision v2.7 : pendant la boucle de correction (section 19), la règle 18.6 s'applique à la place.*
- **18.5** Interdiction formel de modifier le document des règles ce trouvant dans le git
	- **18.5.1** Exception : Sauf sous l’accord direct de Samuel
- **18.6** Pendant la boucle de correction, les pushes partent sans l'autorisation préalable de Samuel. Seuls les **changements de comportement** (contrat, seuil ou plafond, mesure, fonctionnalité) exigent sa validation avant application ; ils lui sont signalés avant le push. (Samuel, 2026-12-09)
- **18.7** Un push n'est annoncé « parti » que lorsque le commit est confirmé sur GitHub, avec son hash. Avant cette confirmation, on dit « en préparation ». (Samuel, 2026-12-09)
- **18.8** Les items non reliés peuvent être fusionnés en un seul push pour sauver des cycles ; un item qui dépend d'une preuve en vol reste séparé. Les pièges journal-seulement (aucun comportement changé, lectures indépendantes) se regroupent en un seul push. Les correctifs librairie gardent la règle 1 push = 1 journal, pour l'attribution. (Samuel, 2026-12-08 et 2026-12-09)
- **18.9** Pendant la boucle, les runs CI sont surveillés aux 3,5 minutes. (Samuel, 2026-12-09)

## 19. Boucle de correction et StressTest

- **19.1** On corrige **dans la librairie**, jamais en supprimant, affaiblissant ou réécrivant un scénario pour le faire passer : le scénario reste comme preuve. Seule exception : la parité native documentée et nommée comme telle (le comportement est celui du contrôle natif, prouvé par les sources ou un témoin natif). (Samuel, 2026-12-07)
- **19.2** Les tests sont immuables, sauf raison sincère. Un changement de test est sincère quand : le contrat a changé par une décision de Samuel, les assertions d'intention sont préservées, et l'ancien comportement reste testé là où le contrat le maintient. Sans le verdict de Samuel, on ne change pas un test : on passe à un autre item, sauf si l'item en attente crash (il reste prioritaire et la question est reposée). (Samuel, 2026-12-08)
- **19.3** Un item se ferme seulement par le journal complet : le scénario passe, le filet Dispatcher du scénario est à 0, aucune régression, et les scénarios adjacents du chemin touché sont vérifiés dans le même journal. Un correctif qui touche un chemin partagé exige la re-vérification adverse de ses adjacents avant le push. (Samuel, 2026-12-07 et 2026-12-08)
- **19.4** On optimise le code avant de changer un test ou un plafond. Un plafond ne se relève que sur preuve (coût dominant mesuré) et avec l'accord de Samuel. (Samuel, 2026-12-09)
- **19.5** Plafonds Lent **absolus et réalistes** : un dépassement est un Lent peu importe la machine ; une exception ne vient que d'un coût dominant mesuré et nommé. Gel = timeout absolu + fenêtre sans progression bornée. Le facteur machine sert au diagnostic et à l'alerte de régression, jamais au verdict. (Samuel, 2026-12-07)
- **19.6** Objectivité : les verdicts se rendent sur le contrat et les preuves, jamais sur le compteur ni sur l'objectif du moment. (Samuel, 2026-12-08)
- **19.7** Aucun mécanisme non prouvé n'est poussé. La preuve vient du journal, des sources du framework, ou d'un piège discriminant posé d'abord. Quand une prémisse est réfutée, on ne re-corrige pas par-dessus : on prouve le nouveau mécanisme. (Samuel, 2026-12-07)
- **19.8** Les chemins automation/UIA exigent la double preuve : le CI sans auditeurs automation ne prouve pas les chemins UIA réels (la descente UIA pendant le layout n'existe qu'avec des auditeurs enregistrés). Une divergence entre le CI et la machine de Samuel rouvre l'item avec les deux journaux. (2026-12-09)
- **19.9** Un scénario instable (qui flippe d'un journal à l'autre) ne se ferme qu'avec un mécanisme nommé et des journaux consécutifs concordants. Un flip d'épisode avec des stalls isolés prouvés au niveau bloc suit la règle des 2 journaux : il ne bloque pas si le journal suivant confirme, et on rouvre seulement si les indices se répètent aux mêmes endroits. (Samuel, 2026-12-09)
- **19.10** Un nouveau test de robustesse vise à **briser** : entrées hostiles, cas limites, combinaisons. Un test qui passe du premier coup est un test faible. (Samuel, 2026-12-08)
- **19.11** Un seul bug actif à la fois, jusqu'à fermeture prouvée au journal, en ordre de priorité (Crash, puis Gel, puis Anomalie, puis Lent ; les gels des items travaillés comptent classe crash). Les lots par famille sont permis, avec attribution par sous-correctif si le journal refuse. (Samuel, 2026-12-07)
- **19.12** La préparation d'autres items pendant qu'un journal CI roule est permise et voulue, mais jamais sur un item dont les chemins de code ou le scénario sont touchés par le push en jugement (règle de non-chevauchement). Les pushes restent séquentiels par la porte journal : jamais un push de correction pour un item avant le journal du push en cours de cet item. (Samuel, 2026-12-07 et 2026-12-08)
- **19.14** Continuité ×5 par substance nommée (Samuel, 2026-12-12) : un Lent PERF-09 dont le piège nomme stalls + cpuThread quasi nul + pauses GC réfutées + témoin natif stallé + sondes librairie rapides compte comme continuité (compte inchangé, run noté), même si un critère formel de la règle A manque ; même branche pour les épisodes machine nommés de MAX-06. Plafonds et assertions inchangés ; signature différente (CPU librairie, témoin rapide) rouvre normalement.
- **19.15** STY-15 (Samuel, 2026-12-12) : timeout et plafond alignés sur le coût natif mesuré du tableau 20 000 cellules (timeout 60 → 300 s, plafond jugé 4 000 → 6 000 ms), parité native prouvée par témoin structure égale ; justesse et témoin inchangés, Lent OK documenté au registre.
- **19.13** Une décision en attente ne bloque jamais la boucle : on passe à la suite et on repose la décision le lendemain. On n'attend que s'il ne reste littéralement que ça à attendre. (Samuel, 2026-12-08)

## 20. Sortie, MesFilms et publication

- **20.1** MesFilms évolue **uniquement via package** (pré-NuGet, puis NuGet) : jamais par référence projet, et aucune nouvelle API de la librairie n'y est branchée avant la génération du package. La vitrine et le StressTest restent en référence projet, pour toujours tester le code courant. MesFilms reste sur son package tant que la librairie n'est pas OK au complet. (Samuel, 2026-12-09 ; précise 11.8 et 17.13)
- **20.2** La validation de la vitrine par Samuel est une porte obligatoire avant la génération du pré-NuGet. (Samuel, 2026-12-09)
- **20.3** Porte 100 % : dès un journal à 303/303 (HORM-11 inclus), on le signale à Samuel, le journal du run 100 % lui est envoyé en pièce jointe, et on attend son run local (double preuve) avant la suite. (Samuel, 2026-12-09)
- **20.4** Porte finale : un run complet non shardé à 303/303 propre, le Ctrl+F5 de Samuel et le designer sans erreur, puis la vitrine validée (20.2), le pré-NuGet, MesFilms mis à jour et testé sur ce package, puis la v1. La fusion vers la branche principale est faite par Samuel. (Samuel, 2026-12-07 et 2026-12-09)
- **20.5** Après le 303/303 et le run local de Samuel : on ajoute **un** nouveau test de robustesse à la fois (19.10), puis un autre si tout reste OK, jusqu'à ce que Samuel arrête. Jamais avant que tout soit OK. (Samuel, 2026-12-08)
- **20.6** Preuve 100 % ×5 : dès qu'un journal CI sort à 303/303, on relance le run jusqu'à obtenir **5 journaux 303/303 consécutifs sur le même code**. Tout journal non-303 pendant la séquence se corrige selon les règles de la section 19, et le compteur repart à zéro sur le nouveau code. À 5/5, la porte 100 % (20.3) s'applique, puis Samuel fait ses runs locaux ; si tout est à 100 %, on passe à l'étape suivante. (Samuel, 2026-12-09)

## 21. Harness, preuves et façon de travailler

> Ajouté en v2.8 (Samuel, 2026-12-20 et 2026-12-21). But : éviter les trous de contexte (context rot) et les affirmations de mémoire.

- **21.1 Prouver avant d'affirmer (Samuel, 2026-12-20)** : tout chiffre, head, compte ou état affirmé à Samuel vient d'un fichier relu, d'un journal ou d'un script, jamais de la mémoire de conversation. Sans preuve concrète, on revérifie le repo et les fichiers avant de répondre ; pas de réponse crue sans substance. Vaut aussi pour le comportement d'API de la librairie : vérifier dans le code avant d'affirmer.
- **21.2 Page d'état courant unique** : une seule page (version, head à pull, dernier CI lu, comptes du template, passe en attente, décisions ouvertes, ordre des versions), mise à jour à chaque lot et relue avant d'affirmer l'état du projet. Le cahier dit comment on travaille ; la page d'état dit où on en est ; le registre (21.3) dit ce que Samuel a tranché.
- **21.3 Registre des décisions + « note-le »** : quand Samuel tranche quelque chose d'important, il dit « note-le » et la décision est gravée au registre, datée, avant de continuer. Une question réglée au registre ne se repose jamais.
- **21.4 Vérificateur étendu** : avant chaque push, un script vérifie compilation (5 cibles), parse XAML, compteurs, et aussi documentation, template, README et logs (parité EN/FR, bouton langue, version concordante partout, liens internes, blocs répétés, couleurs du template comptées, en-têtes, OOXML strict). Une règle qui peut être une case de script doit le devenir : le script crie avant le push, pas Samuel après.
- **21.5 Lots plus petits** : un sujet par lot, un bilan écrit avant d'ouvrir le suivant. Empiler cinq sujets dans la même journée dilue le contexte et crée des trous. Préparation en réserve pendant un journal CI seulement hors des chemins touchés par le push en vol (19.12).
- **21.6 Informer sans silence (Samuel, 2026-12-09)** : pendant un travail long ou une boucle, rapporter chaque événement dès qu'il arrive (push confirmé avec hash, journal lu avec verdict, run en jugement), points d'étape sans attendre la fin, même verdict stable. Un push décidé ne doit jamais attendre en file derrière une analyse longue : lancer sa construction en parallèle.
- **21.7 Corriger avant la passe de Samuel est permis, mais le lui dire avant d'agir** (Samuel, 2026-12-17 : « faut juste me le dire au cas où avant d'agir »). Tout défaut connu est signalé tout de suite pour qu'il ne teste jamais une vieille version à son insu.
- **21.8 Habitudes intouchables sans vérification** : ne jamais changer les habitudes, emplacements ou formats de Samuel sans vérifier l'arbre du repo et ce cahier avant de pousser. Dire « mon erreur », pas « notre », quand l'erreur est celle de l'IA (Samuel, 2026-12-14).
- **21.9 Avertissements = défauts** : un avertissement de compilation se corrige à la cause racine ; on n'en accumule pas et on ne les masque pas en silence.
- **21.10 Scripts Python** : les scripts Python du repo sont des outils de harnais et de preuve (vérificateur, extraction des tests console, fusion des journaux CI, génération de rapports). Aucun ne fait partie de la librairie ni du package NuGet. On les garde comme preuves de qualité, on les range proprement avant le lancement, et on montre à Samuel avant de pousser quoi que ce soit à leur sujet (Samuel, 2026-12-21).

## 22. Conception du template de rapport

> Ajouté en v2.8 (Samuel, 2026-12-14 au 2026-12-21). Le template est le contrat de test visuel entre Samuel et l'IA.

- **22.1 Un seul template vivant** : le rapport complet vit dans le repo à `CustomObject/Rapport/Rapport vXX - CustomObjectWPF (Template).docx`, modifié **en place** à chaque changement du système. Jamais à la racine, jamais un nouveau fichier par version, jamais un document court à la place du template complet. Le titre dit que c'est un template.
- **22.2 Structure** : légende des couleurs au début ; section interface de la vitrine ; les 31 contrôles un par un ; tableau de toutes les propriétés de chaque contrôle ; bilan et verdict propres à la fin. Aucun commentaire inutile dans les lignes.
- **22.3 Colonnes** : « OK / Problème » fusionnées en une colonne de verdict ; puis « Commentaire » (passe en cours) **avant** « Commentaires de la dernière batch » (anciens commentaires de Samuel, conservés pour mémoire) — ordre tranché par Samuel le 2026-12-19, largeurs selon le contenu. Les en-têtes de colonnes sont présents sur **tous** les tableaux, vérifiés avant présentation.
- **22.4 Couleurs** : **orange = modification demandée par Samuel, corrigée** ; **jaune = nouveau** depuis le dernier rapport rempli ; **bleu = aurait pu être affecté par un changement** (11.9) ; le reste **sans couleur**. Exception temporaire batch actuelle seulement (passe v0.2.4/v0.2.5, 11.9.1) : bleu réduit au critique à tester par rapport au dernier update — pas une règle permanente. Une ligne ne porte qu'une couleur, précédence orange > jaune > bleu, couleur sur les 4 cellules de la ligne, couleurs franches et visibles (pas pâles).
- **22.5 Accumulation et reset** : les couleurs s'accumulent depuis le dernier rapport rempli par Samuel ; une remise à zéro ne doit jamais effacer des couleurs pas encore testées. Avant de recolorer, **reset complet de l'ombrage de toutes les cellules de toutes les lignes**, puis recoloration de l'accumulé complet — pas seulement du lot en cours. Après un rapport rempli, le compteur repart : orange = constats du rapport corrigés, jaune = ajouts de la version, bleu = aurait pu être affecté (11.9 ; exception bleu critique batch actuelle seulement, 11.9.1).
- **22.6 Audit avant présentation** : comptes par script sur le fichier produit (jamais de mémoire), zéro ligne mixte, en-têtes présents partout, légende concordante avec les comptes, intro à jour avec la version et l'objectif courants, bilan propre. Les en-têtes de tableaux de bilan ne comptent pas comme lignes de test.
- **22.7 Validité Word stricte (OOXML)** : avant tout push de .docx, vérifier les règles strictes de Word — déclarations de namespaces citées par `mc:Ignorable` présentes, `paraId`/`textId` sans doublon, ordre des éléments de propriétés conforme, relations et content types valides. Un fichier que LibreOffice ouvre ne prouve pas que Word l'ouvre.
- **22.8 Le générateur n'est pas une preuve** : le script qui reconstruit le template peut répéter la même erreur partout (en-têtes vides, couleurs pas reset, vagues qui effacent les couleurs précédentes, namespaces jetés). On audite toujours la sortie, pas le « succès » du générateur.
- **22.9 Passe de Samuel** : il teste les lignes en couleur pour vrai (orange, jaune et bleu = aurait pu être affecté, 11.9) ; hors couleur, il indique seulement ce qu'il spot à sa ligne. Pour la batch actuelle seulement (passe v0.2.4/v0.2.5), le bleu est réduit au critique (11.9.1) — exception temporaire, pas la règle des passes suivantes. Ne jamais lire son rapport rempli non fini ; une copie coup d'œil dans le chat quand il le demande est bienvenue. Un correctif de 2 tests = coup d'œil informel, pas de passe formelle à remplir.
- **22.10 Analyse complète** : tout retester, ligne par ligne, se fait en plus une fois avant le NuGet (section 24). Ça ne remplace pas le bleu de 11.9 (aurait pu être affecté) aux passes ordinaires ; seule la batch actuelle (passe v0.2.4/v0.2.5) a l'exception bleu critique de 11.9.1.

## 23. Décisions de conception depuis la v2.7

- **23.1 Design law (Samuel, 2026-12-11)** : « faut imposer le moins possible nos décisions ». La librairie fournit propriétés et mécanismes ; l'utilisateur fait les liens et les choix. Entre un comportement câblé d'office et une propriété exposée, on prend la propriété exposée. Vaut pour toute nouvelle propriété ou fonctionnalité.
- **23.2 Branches (2026-12-11)** : travail sur **master** seulement ; **RebuildXAML en lecture seule par principe**, aucun push dessus, Samuel la verrouillera lui-même dans GitHub. Développer sur une branche parallèle crée des conflits et devient dur à suivre.
- **23.3 Classification (Samuel)** : une **Anomalie** est un problème de fonctionnement, bloquant, corrigé d'abord, jamais reclassée ou documentée à l'écart avant mécanisme nommé et verdict de Samuel. Un **Lent** n'est acceptable que si le fonctionnement est correct, le coût prouvé et l'optimisation cherchée d'abord ; sinon « Lent OK » documenté, mécanisme nommé, jamais inexpliqué ni recalibré avant leviers mesurés et tentés. Objectif : pas de Lent et pas d'Anomalie, au CI comme en local.
- **23.4 « À regarder » local (invention de Samuel, 2026-12-13)** : pas-OK du dernier run + zones touchées par le lot, essentiels d'abord, run complet seulement une fois les essentiels OK. Sa composition se met à jour dans le même lot qui touche ses zones, avant le run de Samuel. Redémarrer StressTest entre « À regarder » et le complet.
- **23.5 Version (précisée par Samuel, 2026-12-14 et 2026-12-18)** : on incrémente seulement quand ça corrige des bugs ou ajoute/supprime quelque chose — rapport, nettoyage ou correctif doc n'est pas une version. 100 % au CI = techniquement stable, on peut incrémenter la prochaine fois ; patch suite à un rapport = on incrémente ; patch d'une tentative de patch = non, sauf nouveau rapport. Sources d'incrément : 1) les demandes de Samuel, 2) ses rapports locaux de stress, 3) ses rapports Word.
- **23.6 Logs et updates (Samuel, 2026-12-14, « méga important »)** : chaque projet de la solution qui a une section logs/update reçoit ce qui manque, à chaque lot, sans exception.
- **23.7 Icônes de boîte à outils** : ne plus y toucher (Samuel, 2026-12-17 : « Non non non, touche plus à rien »).
- **23.8 ValidationState, logique Expander (Samuel, 2026-12-18)** : dès que `ValidationState` n'est plus null, l'espace du message s'alloue (en dessous, ou au-dessus si demandé) sans jamais écraser ni rogner le champ, même à `Height` fixe : `Height` = taille du champ, total = `Height` + espace. Null = aucun espace. Même logique pour `ShowPasswordStrength`. Aucun câblage automatique au thème : les pinceaux sont exposés, l'app fait le lien (23.1).
- **23.9 Animations (GO de Samuel, 2026-12-18)** : catalogue marquant, vague de thème en goutte d'eau (centre ou point de clic, anneaux, 400-600 ms), signatures par contrôle, niveaux Subtil/Normal/Marquant, interrupteur global opt-in éteint par défaut avec exception par contrôle. **Aucune animation sans propriété volontaire** (ou EnableDefaults + propriété locale, ou `AnimationEnabled=True`) ; défaut sec exact ; respect du réglage Windows de réduction des animations. Cinq propriétés par moment (`Entrance/Hover/Press/Focus/StateChangedAnimation`) ; registre `AnimationRegistry` (Register/Unregister/Contains, un nom existant remplace la préfaite), sans Clone sauf demande de Samuel. Boucle : stress local → rapport visuel vitrine → reboucler jusqu'à tout OK.
- **23.10 Thèmes** : 9 thèmes intégrés non retirables (Light/Dark/Green/Sunset/Ocean/Violet/Sakura/Crimson/Neon), noms anglais originaux partout, `ThemeManager` statique app-wide, pas de thème par fenêtre (tranché). Un défaut de pinceau posé en valeur locale dans le constructeur coupe le lien `DynamicResource` du thème : les défauts vivent en métadonnées, le XAML et le thème gagnent toujours.
- **23.11 Vitrine** : montrer toutes les possibilités de chaque propriété, exemples isolés jouables ; titres de sections et de cartes = nom exact de la propriété, « ça vaut pour absolument tout », aucun alias. Une carte nomme tout interrupteur jumelé requis (quoi / avec quoi / exemple concret). La librairie est livrée une seule fois, un seul fichier, même si elle va à deux endroits.
- **23.12 Mot de passe** : depuis la v59, fini le clair stocké et bindable — `SecureString` privé, `Password` CLR non bindable, copie défensive, ancien disposé à chaque remplacement, `Clear()` vide tout. Les transitoires inévitables (lecture en `string`, pose dans le champ interne, regex) sont documentés honnêtement. Le mode révélé et ses fuites sont à trancher à l'audit pré-NuGet (24.2).
- **23.13 Documentation bilingue (Samuel, 2026-12-20)** : anglais par défaut (« je veux que l'anglais règne »), français complet en miroir pour bien comprendre, bouton langue sur chaque page, navigation française de bout en bout, jamais un mode à moitié français. Exemples copiables tels quels : liaison XAML automatique (référence projet ou NuGet suffit, aucun `xmlns` ni `ResourceDictionary` manuel, préfixe optionnel), aucun préfixe non déclaré dans les exemples. Audit scripté avant de présenter la doc comme propre : liens, doublons, parité EN/FR.
- **23.14 Compatibilité .NET (Samuel, 2026-12-20)** : toutes les versions utilisées pour WPF — 5 assets net472 (Framework 4.7.2/4.8/4.8.1), netcoreapp3.1-windows (Core 3.0/3.1, .NET 5), net6.0-windows (6/7), net8.0-windows (8/9), net10.0-windows (10). Framework 4.0 à 4.6.1 exclu et nommé honnêtement. Aucune API publique nouvelle pour la compatibilité ; dégradations avant .NET 6 documentées. Compilation prouvée sur les 5 cibles ; le runtime Framework et Core 3.1 complet reste à prouver sur Windows ou en CI matrice — ne jamais le présenter comme prouvé avant.
- **23.15 Sécurité des surfaces non fiables** : rien ne throw pendant `Measure` sur entrées exotiques ; aucune exception d'objet hostile n'atteint le Dispatcher ; balayage de toute la famille avant push, filet Dispatcher à 0 par scénario. Aucun chemin UIA n'exécute de code consommateur ; hash et comparaison par identité de référence ; peers connectés avant de répondre. Les exceptions avalées cachent les échecs de démarrage pire que les crashs : filets visibles, chaîne complète d'exceptions internes, jamais silencieusement.

## 24. Audit pré-NuGet et publication

- **24.1 Gros audit avant le lancement (Samuel, 2026-12-21)** : avant de lancer le NuGet, un audit de sécurité et de révision **complet**, pas un coup d'œil — analyse complète du template et retest de tout par Samuel (22.10). Ordre : passe de Samuel → correction si rapport → GO/NO-GO stabilisation → stabilisation/pré-NuGet/MesFilms via package → 1.0.0 en dernier.
- **24.2 À inclure dans l'audit, au minimum** : mode révélé du mot de passe (copie/coupe presse-papiers, undo, glisser-déposer, auto-masquage, transitoires, `ClearOnUnload` ; dur par défaut contre opt-in, décision de Samuel) ; rangement des scripts Python (21.10) ; preuves runtime restantes (23.14) ; boîte à outils Visual Studio et designer sur le Windows de Samuel ; restes de code nommés (défauts incohérents, watermarks par défaut) tranchés par Samuel.
- **24.3 NuGet** : 1.0.0-beta.1 puis 1.0.0 après stabilisation, licence Unlicense, nom public **samikaz35** partout (pas « Samuel »). Le package ne contient aucun script Python. Ne jamais présenter le NuGet comme publié tant qu'il ne l'est pas.

