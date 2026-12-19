## État v0.2.2 (2026-12-19, rapport v0.2.1 Samuel + journal local, « on corrige le plus possible »)

ANIM-37..48 ajoutés (halo dans la boîte/Glow sans fond/RadioRing libre, LiquidWave clip couleur + tête suivie + adorner unique, tenus survol+focus simultanés + focus composite FilePicker, ScrollViewer ThumbGrow au défilement + Divider trait dessiné, Entrance différée jusqu'à visible sans flash, Tilt convergent par image, CheckDraw linéaire + case immobile au décochage, PopupUnfold sans spawn + groupes constants, CometTrail rayon vrai suivi, PillSlide borné + TagPop nouveau tag, Ripple borné vs RippleOut propagé borné en ScrollViewer, contrôles lot B FilePicker/CheckBox/RadioButton/Expander/ListBox/TiltShine tenu), ANIM-02 catalogue 37 (RippleOut, nom à valider), ANIM-22 invariant installations <= images + 1 + journal première image (interpolation une vague par image, RGB linéaire), assertion FilePicker retournée au nouveau contrat décidé par Samuel (défaut éditable, IsEditable=False verrouille ; intention préservée), aucun autre scénario affaibli, aucun plafond touché. Dénominateur 478 -> 490, shards 124/123/122/121 (vérifiés un par un, aucun doublon, shards = registre), zones famille:ANIM = ANIM-01..48 + id:STY-15 ajouté (21 déclarations, console zones à jour), console 403/403 (CanalInterpole linéaire). Journal local 2026-12-19 : Crash 0 Gel 0 Lent 3 (SEC-39 44 755/2 000, STY-15 15 684/6 000, VAL-57 5 893/4 500) Anomalie 2 (MAX-04 15 377/15 000, VAL-08 5 477/5 000) OK 473/478, 99,0 % — VAL-08/SEC-39 signatures locales sous auditeur documentées (109,5 et ~111,9 µs/item, quantum de référence 105-117), seuils de réouverture nommés dans LENTS-JUSTIFIES, aucun levier librairie à contrat inchangé, défaut ExposeItemsToAutomationWhenClosed non touché. Base : CI 391 477/478, 99,8 %, Lent 1 STY-15, Anomalie 0, console 402/402. CI 392 Anomalie 6 -> CI 393 Anomalie 3 -> CI 394 (b2af1f4) Crash 0 Gel 0 Lent 2 (HORM-18 81 232/60 000 facteur 0,64 épisode hôte, PERF-09 segment 4 356/4 000 épisodique) Anomalie 0 OK 488/490, 99,6 %, console 403/403. Correctifs CI sans incrément : Divider (Separator IsEnabled=false par nature) autorisé au moteur, LiquidWave/CometTrail position par transform + gardes angle/bout + transform rayures réutilisé (ANIM-20 LayoutUpdated 19 -> 1), clip adorner dès construction, mesures ANIM-37/38/43/45/46 corrigées, discriminant stall hôte ANIM-35 (écoulé réel journalisé).

CI 391 (565b465) : 477/478, 99,8 %, Lent 1 (STY-15 6 157/6 000, Lent OK documenté), Anomalie 0, console 402/402 — v0.2.1 stable au CI.

CI 390 (bd47149) : 475/478, Lent 2 (DAT-04/DSG-01), Anomalie 1 = ANIM-22 (sondages perdant la course, 2 tentatives) — enregistreur Rendering + minuteur 25 ms au scénario, sans incrément. Console 402/402.

CI 389 (163dfa4) : 477/478, Lent 0, Anomalie 1 = ANIM-22 (stall UI > durée, aucun échantillon intermédiaire ; MAX-09 OK) — réessai frais discriminant au scénario, sans incrément. Console 402/402.

CI 388 (b0d8623) : 476/478, Lent 1 (FMT-17 2187/2000), Anomalie 1 = MAX-09 507/500 (pasteSync 66 / pompe 441, drain layout doc 1,4 M, signature épisodique connue) — re-journal logs seuls, sans incrément, plafond inchangé. ANIM-31/22 OK, console 402/402.

CI 387 (7b2aa0e) : 474/478, Lent 3 (PERF-09 hôte, SEC-23 2050/2000, STY-15 Lent OK), Anomalie 1 = ANIM-31 (filet doublant les images, LayoutUpdated 66 > 57+5) — filet rendu inactif si rendu réel récent (<120 ms), sans incrément. ANIM-22 OK, console 402/402.

CI 386 (4d29e1e) : 476/478, Lent 1 (DRP-10 2307/2000), Anomalie 1 = ANIM-22 (Rendering jamais tiré dans le shard, interpolation stallée) — correctif librairie filet minuteur 50 ms partagé, sans incrément. Console 402/402.

CI 385 (b87e118) : 475/478, Lent 2 (DRP-10 2391/2000 ; PERF-09 segment 60460/8000, épisode hôte nommé), Anomalie 1 = ANIM-22 (échantillon après stall hôte, interpolation finie) — scénario corrigé par sondage en vol 2400 ms, sans incrément. ANIM-30/32..36 OK, console 402/402.

CI 384 (af1424c) : 477/478, Lent 0, Anomalie 1 = ANIM-30 non aligné au contrat v0.2.1 (repli interpolation attendu en mode Wave durée 0 ; corrigé : sec classique, thème installé, repli nommé, sans incrément). ANIM-32..36/31/02 OK, console 402/402.

## État v0.2.1 (2026-12-18 soir, rapport v0.2.0 Samuel + journal local)

ANIM-32..36 ajoutés (aucune animation par défaut sous EnableDefaults, focus tenu + catalogue visible, easing/tailles/couleurs, signatures adoucies, adorner borné/durées libres), ANIM-02 sondage de fin réelle (36 attentes fixes 140 ms = Lent structurel fermé), ANIM-10/14/31 alignés au nouveau contrat (marquage volontaire, durées libres, NaN = sec), aucun scénario affaibli. Dénominateur 473 -> 478, shards ANIM-32..36 répartis 121/120/119/118 (vérifiés un par un, aucun doublon), zones famille:ANIM = ANIM-01..36 + zones journal local (SEC-39/UIA-19/DLY-06/SEC-25/VAL-08/VALSTATE-03/VIE-15/L5F-04/PERF-02), 20 déclarations, console zones à jour. Journal local 2026-12-18 (complet 457/473, Gel 1, Lent 6, Anomalie 9) : mécanisme commun auditeurs UIA des deux runs même processus nommé (base 1 -> ~3464/clé), avertissement ⚠ si base > 100 (redémarrer entre partiel et complet, hors débogueur si possible), UIA-19 piège latence déplacé après le jugé, DLY-06 délai jugé 600 ms, TPL-04 stabilisation 300 ms exclue, SEC-25 DataObject frais + discriminant focus/clipboard, MAX-09 discriminant pasteSync/pompe, L5F-04 observations exclues de la jugée, VIE-15 étapes nommées. Aucun plafond recalibré ; MAX-04/VAL-57 connus, STY-15 Lent OK, non touchés. Vague ANIM-31 : masque pair-impair 56 segments + stylos anneaux gelés (intégration librairie+stress). Base : CI 381 471/473, 99,6 %, Lent 2, Anomalie 0, console 402/402. CI v0.2.1 en attente.

## État v0.2.0 (2026-12-18 soir, « À regarder » mis à jour, sans incrément)

Zones touchées périmées corrigées (déclaration lot 279, 9 contrôles sélection/popup, 155 scénarios par les zones seules, aucun ANIM/VALSTATE/TPL-04/PERF-09) : 11 déclarations, 55 scénarios par les zones seules — famille:ANIM (31, moteur + signatures + vague ThemeManager), famille:VALSTATE (15, contrat Expander v0.1.89 + ShowPasswordStrength + Normal sans message v0.1.88), id:TPL-04 (Circular alignement + fluidité IsIndeterminate), id:PERF-12, id:THM-01, pas-OK récents id:PERF-09 (Lent CI 380), id:MAX-09 (Anomalie CI 367), id:DAT-05/id:STY-02 (Lent CI 365), connus locaux id:MAX-04/id:VAL-57 nommés (verdict essentiels OK inatteignable par eux seuls s'ils ressortent Lent chez Samuel). PushVise aligné sur MarqueurPush.PushCourant (282 ; marqueur non incrémenté depuis le push 284, écart signalé, renumérotation hors lot). Union inchangée : pas-OK + signes de l'historique local s'ajoutent. Aucun scénario, assertion, plafond ou code librairie touché ; test console zones 9 -> 11 déclarations. Durée zones seules par somme des durées CI 379/380 : ~2 min (dominée MAX-09 51-78 s, MAX-04 12-17 s, PERF-09 9-15 s) ; localement plus long sous auditeurs. Base : CI 379 473/473 100 %, CI 380 472/473 Lent 1 PERF-09.

## État v0.2.0 (2026-12-18, animations vague 3 ThemeManager)

Famille ANIM-21..31 ajoutée : sec exact défaut (identité pinceau), interpolation mesurée en vol + dégradé personnalisé sec, interruption depuis la couleur affichée, veto ThemeChanging = aucune animation, reduced motion = sec, vague centre (origine/rayon croissant/clics traversent/couche retirée/capture plafonnée journalisée), vague point de clic (+ point NaN repli centre), distorsion Strong vs Subtle mesurée + anneaux, redimensionnement annule + multi-fenêtre (active seulement), replis (durée vague 0, capture en échec contenu hostile, fenêtre énorme plafonnée), fluidité/coût capture + valeurs hostiles bornées. Aucun scénario existant affaibli ; EtatGlobal restaure aussi les réglages de transition. Dénominateur 462 -> 473, shards mis à jour (ANIM-01..31 vérifiés un par un, aucun doublon). Console inchangée 402. Base : CI 372 v0.2.0 : Crash 0, Gel 0, Lent 1 (STY-15 6304/6000, hors lot), Anomalie 0, OK 461/462, 99,8 %, ANIM-01..20 OK, console 402/402. CI 373 : fusion incomplète 352/356 (shard-4 checkout GitHub en échec, journal absent), Anomalie 4 (MAX-09 hors lot + ANIM-22/30/31 de mon lot, mécanismes nommés au Log v0.2.0, correctif poussé). CI 374 : checkout GitHub en échec sur 4 jobs (infra), shard-4 seul 117/117 OK. CI 375 : 472/473, Anomalie 1 ANIM-22 (horloge pinceau hors arbre), correctif minuteur manuel poussé, CI 376 : 472/473 ANIM-22 (dictionnaire temporaire jeté par l'équivalence), correctif + relabel v0.2.0 poussés, CI 377 : 470/473, Lent 2 hors lot, Anomalie 1 ANIM-22 (pinceau gelé par ResourceDictionary), correctif remplacement d'entrée + règle version consignée, CI 378 : 471/473, Lent 1 STY-15 hors lot, Anomalie 1 ANIM-22 final exact (équivalence), correctif finalisation forcée, CI 379 : 473/473 OK, 100 %, console 402/402, v0.2.0 stable au CI.

## État v0.2.0 (2026-12-18, animations vague 2 généralisation)

Famille ANIM-13..20 ajoutée : RadioRing/StarCascade, ToastBounce/TabSlide, PopupUnfold x5 popups + ouverture réelle, LiquidWave/CometTrail + indéterminé intact, PillSlide/PagePop/TagPop, SearchFocus/ThumbGrow/FieldFocus, éteint identique famille + None/false/reduced motion, interruption/désactivation/50 contrôles mixtes fluidité. ANIM-02 catalogue 23 -> 36 noms. Aucun scénario existant affaibli. Dénominateur 454 -> 462, shards mis à jour (2 ANIM nouveaux par shard, vérifiés un par un). Console inchangée 402. CI 371 : 453/462, Anomalie 9 fuite mémoire de mon lot (DependencyPropertyDescriptor.AddValueChanged retient le composant), ANIM-01..20 OK, console 402/402. Correctif : crochets internes depuis les callbacks DP, descripteurs supprimés. CI en attente du journal correctif (vs CI 370 : 452/454, Lent 2, Anomalie 0).

CI 368 : fusion incomplète 442/454 (ANIM absents des shards, oubli du lot) ; 442 roulés tous OK. Shards corrigés 3 ANIM par shard.

## État v0.2.0 (2026-12-18, animations vague 1 pilote)

Famille ANIM-01..12 ajoutée : éteint identique, catalogue 23 noms, interruption plein vol, désactivé avant/pendant, thème pendant, 100 contrôles (fluidité + LayoutUpdated), délégué hostile contenu + registre, reduced motion, niveaux Subtil/Normal/Marquant mesurés, 5 signatures pilotes, exception par contrôle (None/AnimationEnabled), valeurs hostiles bornées. Aucun scénario existant affaibli. Dénominateur 442 -> 454. Console inchangée 402. CI en attente du journal (vs CI 367 : 441/442, Lent 0, Anomalie 1 MAX-09 nommée hors lot).

## État v0.1.87 (2026-12-17, 5 nouveaux thèmes)

Ocean/Violet/Sakura/Crimson/Neon intégrés (9 thèmes fournis). THM-01 étendu aux 9 (apply/CurrentName/ThemeBackground/ThemeChanged >= 9/unregister refusé) ; console registre attendu 9, extraction régénérée. Dénominateur inchangé 442. CI en attente du journal (vs CI 360 : 442/442).

## CI 358/359 (2026-12-17)

CI 358 v0.1.85 : 438/442, Anomalie 4. CI 359 v0.1.86 : 441/442, Anomalie 1 TPL-04 ancien contrat, corrige scenario arc=piste. Console 402/402.

## État v0.1.86 (2026-12-17, rapport v0.1.84)

Lots 3-5 : ComboBox doublons supprimes + Watermark uniformise alias garde, PasswordReveal IsValid exemple restaure, recherche sans doublons, ColorPicker sliders visibles + PresetSwatchSize 40, cosmetique 1px/hover/tailles, exemples separes, code cartes, ordre liste, ValidationState propriete partagee.
CI en attente du journal.

## État v0.1.85 (2026-12-17, rapport v0.1.84)

Lots 1-2 fonctionnement : crash generateur ToggleSwitch non-fini, molette relais champs fermes + page SearchBox, NumericUpDown negatif exemple, RichTextBox taille police toolbar + StyledText styles paragraphe + tableau GFM, TagBox editable/hauteur, TextBox IsValid separe message + RTL supprime, Button IsLoading IsEnabled jamais force.
CI en attente du journal.

## État v0.1.84 — verdict CI 356 (2026-12-16)

CI 356 (push 284, v0.1.84) : Crash 0, Gel 0, Lent 0,
Anomalie 0, OK 442/442, 100 % de réussite. Console
397/397. Lot fermé au CI ; prochaine étape : passe
visuelle de Samuel sur les lignes en couleur du
template, puis verdict avant animations 0.2.0.
2026-12-17 : titre de fenêtre vitrine dynamique
depuis LibraryVersion.Version (push 8afeef4, sans
incrément), StressTest non touché.

## État v0.1.84 (2026-12-16, lot suivi CI 355)

CI 355 (push 283, v0.1.83) : Crash 0, Gel 0, Lent 1
(PERF-09), Anomalie 6, OK 435/442. Lot suivi : TPL-11
(DatePicker taille naturelle, Calendar transparent),
TPL-04 (piste Circular rentrée de RingThickness),
VALSTATE-12 (champ jamais écrasé sous MinHeight),
TXT-05/TXT-25 (poser SearchText sélectionne la première
occurrence) réécrits au nouveau contrat du rapport
Samuel, intentions préservées, anciens contrats
documentés dans les scénarios. TXT-01 : régression
vraie v0.1.83 prouvée (5 Mo layout 68 742 ms contre
207 ms au CI 354) — fusion Markdown quadratique
corrigée en linéaire + un seul LireModele par rendu
(v0.1.84). PERF-09 : discriminant hôte au journal 355
(seg3 blocs normaux 10-11 ms/500 poses, stalls
2 105/1 855 ms cpuThread 62/31 ms, pauses GC ~2 ms,
témoin natif texte stallé 1 854 ms même signature,
sonde texte-seul 0,022 ms/pose) — aucun plafond
touché, re-journal au prochain push. Dénominateur
inchangé **442 scénarios**. MAX-04 / VAL-57 : connus
locaux proposés, en attente du mot de Samuel.

## État v0.1.83 (2026-12-16)

Batch rapport Samuel (8/10, animations NO-GO) : librairie et
vitrine corrigées (voir Log-v0.1.83). StressTest : usages
`PresentateurContenuGarde` migrés vers `GuardedContentPresenter`
(alias obsolète gardé côté librairie, 0 avertissement ici).
Dénominateur inchangé **442 scénarios** ; scénarios proposés
pour le batch (ComboBox thème, molette, RichTextBox vues,
TagBox collage Excel, validation MinHeight) à ajouter au
prochain lot. MAX-04 / VAL-57 : connus locaux proposés,
réouverture MAX-04 > 23 000 ms, en attente du mot de Samuel.

# RAPPORT DE STRESS — CustomObjectWPF

## État v0.1.82 (2026-12-14)

Correctif Toast surimpression (Samuel, MesFilms) : span complet du
Grid hôte + ZIndex maximal par défaut, scénario **VAL-66** ajouté
(shard-2). Dénominateur **442 scénarios**.

## État v0.1.81 (2026-12-14)

Dénominateur **441 scénarios**, CI 349 : 440/441 (Lent 1 PERF-09 hors
zones, épisode machine). Section « À regarder » en place (pas-OK du
dernier run + zones touchées, essentiels d'abord, run complet ensuite).
Découpage des grands tableaux Markdown > 2 000 cellules et exposition
ComboBox opt-in `ExposeItemsToAutomationWhenClosed` (défaut inchangé,
UIA-21) livrés v0.1.76–0.1.77 ; gains locaux à prouver au prochain
« À regarder » de Samuel. MAX-04 et VAL-57 : aucun levier à contrat
inchangé prouvé, plafonds inchangés, décision connus locaux en attente
du mot de Samuel. Registre des Lents : `LENTS-JUSTIFIES.md`.
Nettoyage 2026-12-14 : journaux CI temporaires `StressTest/journaux/`
retirés du repo (258 fichiers, ~165 Mo) ; les verdicts vivent dans le
registre et l'historique des lots.

# RAPPORT DE STRESS — CustomObjectWPF v56

## État v57 (2026-12-01)

La v57 corrige les constats C1–C27 ci-dessous (lots 1–3 + section 5) :
la suite console passe de 82 OK / 31 échecs à **133 OK, 0 échec**
(113 tests d'origine basculés + 20 nouveaux : échappement DataHelper,
coercition ProgressBar, empilement Toast, résolution SearchBox,
RatioOf, compteur de mots, liste blanche Markdown). Les scénarios du
harnais décrivent maintenant le comportement sain v57 (104 scénarios :
SEC-17, VAL-24 à VAL-33, TXT-13 et TXT-14 ajoutés). Points W :
W1, W2, W11, W12 corrigés (lots 1–3), W3 et W10 corrigés via les
décisions de la section 5 du plan v57 ; **W4–W9 et W13–W17 restent
ouverts**, en attente du journal du run Windows de Samuel et de son
rapport de test v55 (lot 4). Les constats historiques ci-dessous sont
conservés tels quels, comme journal de ce qui a été trouvé en v56.

Projet de stress demandé par Samuel (2026-12-01) : briser les objets,
les pousser à bout, trouver leurs vraies limites et leurs vrais
problèmes (sécurité, optimisation, fonctionnalités, personnalisation).
C'est l'inverse de MesFilms (usage junior normal) : ici, usage expert
et adversarial. **Aucun correctif n'est implémenté dans ce projet** —
les correctifs viendront en v57, avec le rapport de test v55 de Samuel.

## Méthode

Deux volets complémentaires :

1. **Tests console (exécutés ici, Linux)** — la logique pure de la
   librairie est extraite mécaniquement (script `Console/extraire.py`,
   93 extractions, adaptations documentées dans chaque en-tête) puis
   martelée : fuzzing seedé, valeurs limites, invariants assertés.
   113 tests, **82 OK, 31 échecs confirmés** (~24 causes), bilan
   identique sur 3 exécutions. Chaque échec ci-dessous porte son
   entrée exacte.
2. **Harnais WPF (à exécuter sous Windows)** — 91 scénarios groupés
   (Valeurs extrêmes, Texte et RichTextBox, Performance, Cycle de vie,
   Sécurité, Personnalisation extrême), exécution un par un ou en
   rafale, journal horodaté, statut par scénario (OK / Crash / Gel /
   Lent / Anomalie), mesures de durée et de mémoire. Les constats de
   la partie 2 sont confirmés par lecture du code v56 et prouvés par
   les scénarios associés dès l'exécution sous Windows.

## Résumé

### Constats confirmés ici (console), par sévérité

| Sévérité | Tests | Causes |
|---|---|---|
| Gel | 2 | 2 |
| Crash | 4 | 4 |
| Résultat faux | 24 | ~17 |
| Lent | 1 | 1 |
| **Total** | **31** | **~24** |

### Top 5 des problèmes réels

1. **Gel regex (ReDoS)** — InputMask et CustomRegex compilent la regex
   sans timeout et la valident à chaque frappe sur le thread UI.
   27 caractères suffisent à geler l'application (constats C1, C2).
2. **Liens Markdown non restreints** — tout URI absolu devient un lien
   cliquable ouvert via `Process.Start(UseShellExecute)` :
   `javascript:`, `data:`, `file:` passent (constat C3).
3. **Formats invalides qui plantent** — `DateFormat="x"` et
   `Format="x"` lèvent `FormatException` au premier affichage
   (constats C4, C5). TimePicker protège les mêmes chemins.
4. **Validation contournée par `\n` final** — `"123\n"` passe un
   masque `[0-9]+` : le match n'est pas strictement complet
   (constat C9).
5. **DataHelper corrompt en silence** — une valeur contenant `;` ou
   une clé contenant `=` sont détruites à la relecture, sans erreur
   (constats C7, C16).

Juste derrière : la molette `Math.Abs(int.MinValue)` (OverflowException,
constat W1), RangeSlider `Minimum=+∞` qui casse Lower≤Upper (C6),
AutoComplete qui crashe sur un getter qui lève (C8).

---

## Partie 1 — Constats confirmés ici (tests console)

Chaque constat : contrôle, test, reproduction exacte, attendu vs
obtenu, direction de correctif suggérée (non implémentée). Détail
brut : `Console/bin/Debug/net10.0/resultats-console.txt` après
exécution (régénéré à chaque run).

### Gel

**C1 — Gel regex catastrophique, InputMask** · TextBoxCustom ·
`TestsRegex.Test_Regex_GelCatastrophiqueMasque`
Reproduction : `InputMask="(a+)+$"`, texte = 26×`a` + `b` (27 car.).
Attendu : validation terminée (invalide). Obtenu : non terminée après
3000 ms (à 22×`a` déjà 1192 ms : croissance exponentielle). La regex
est créée sans timeout et `ValidateText` roule à chaque frappe.
Correctif suggéré : `Regex` avec `matchTimeout` (ex. 100 ms → invalide
au timeout) ou `RegexOptions.NonBacktracking`.

**C2 — Gel regex catastrophique, CustomRegex** · PasswordBoxCustom,
PasswordRevealCustom · `Test_Regex_GelCatastrophiqueMotDePasse`
Reproduction : `CustomRegex="(x+x+)+y"`, mot de passe 38×`x`.
Obtenu : non terminé après 3000 ms (32×`x` ≈ 900 ms, 35×`x` ≈ 3 s).
Même cause et même correctif que C1. Scénarios Windows : SEC-01,
SEC-02, VAL-21, VAL-22 (dangereux, calibrés).

### Crash

**C4 — DateFormat invalide plante** · DatePickerCustom ·
`TestsDatesHeures.Test_Date_FormatInvalidePlante`
Reproduction : `DateFormat="x"`. Obtenu : `FormatException` dans
`TryParseDate` **et** dans le formatage (`SyncText`). Poser ce format
en XAML plante au premier affichage/commit. TimePicker protège les
deux chemins. Correctif : try/catch avec repli (format par défaut ou
texte brut), comme TimePicker.

**C5 — Format Numeric invalide plante** · NumericUpDownCustom ·
`TestsNumeric.Test_Numeric_FormatInvalidePlante`
Reproduction : `Format="x"`, valeur 1.5. Obtenu : `FormatException`
dans `SyncTextFromValue`, aucun repli. Correctif : même garde que
TimePicker.SyncText.

**C8 — AutoComplete : getter qui lève = crash à chaque frappe** ·
AutoCompleteBoxCustom · `TestsAutoComplete.Test_AutoComplete_GetterQuiLeve`
Reproduction : `DisplayMemberPath="Explose"` (propriété dont le getter
lève `InvalidOperationException`). Obtenu : `TargetInvocationException`
dans le filtrage, à chaque frappe. ComboBox retourne `""` (try/catch).
Correctif : même garde que ComboBox dans `GetDisplayText`.

**C11b — TimePicker : formatage hors bornes plante** · TimePickerCustom ·
`TestsDatesHeures.Test_Heure_FormaterHorsBornes`
Reproduction : `FormaterHeure(TimeSpan.MaxValue)`. Obtenu :
`ArgumentOutOfRangeException` (`DateTime.Today.Add` déborde ; le catch
ne couvre que FormatException). 25h s'affiche « 01:00 », −5h « 19:00 »
(perte silencieuse). Correctif : borner/normaliser avant formatage,
élargir le catch.

### Résultat faux

**C3 — Liens Markdown, schémas non restreints** · RichTextBoxCustom ·
`TestsMarkdown.Test_Markdown_LienSchemaNonRestreint`
Reproduction : `[clic](javascript:alert(1))` → lien créé
(`Url=[javascript:alert(1]` ; `[rel](/page)` → `Url=[file:///page]`.
`Uri.TryCreate(Absolute)` sans liste blanche ; au clic, `OuvrirLien`
lance l'URI via ShellExecute. Un lien `file:///…/calc.exe` lancerait
le programme. Correctif : liste blanche de schémas (http, https,
mailto) à la création du lien et/ou avant `Process.Start`.
Scénarios Windows : TXT-11, SEC-14 (inspection sans clic dangereux).

**C6 — RangeSlider : Minimum=+∞ casse Lower≤Upper** ·
RangeSliderCustom · `TestsRangeSlider.Test_RangeSlider_MinimumInfini_CasseOrdre`
Reproduction : Lower=20, Upper=80, puis Minimum=+Infinity. Attendu :
Maximum remonté à Minimum (Lower≤Upper préservé). Obtenu :
`Minimum=Infinity Maximum=100 Lower=Infinity Upper=100`. Cause :
`CoerceMaximum` ne remonte Maximum que si `double.IsFinite(Minimum)`.
Le fuzz avec infinis casse l'invariant dès la séquence #17.
Correctif : traiter Minimum non fini comme Maximum (remonter, ou
refuser/borner Minimum lui-même).

**C7 — DataHelper : valeur contenant `;` corrompue** · DataHelper ·
`TestsDataHelper.Test_Data_ValeurPointVirguleCorrompue`
Reproduction : `SetDataValue(el, "k", "a;b")` → data `[k=a;b]`,
relu `k="a"` + clé parasite `b=""`. Aucun échappement dans le format
`k=v;k=v`. Correctif : échapper `;` et `=` (ou refuser/documenter
fortement ; l'échappement change le format — à décider).

**C9 — Validation regex contournée par `\n` final** · TextBoxCustom,
PasswordBoxCustom, PasswordRevealCustom · 3 tests
(`Test_Regex_NewlineFinalContourneMasque/MotDePasse/Reveal`)
Reproduction : masque `[0-9]+`, texte `"123\n"` → valide (attendu
invalide, match complet). Le `$` de `^(?:...)$` matche aussi avant
le `\n` final en .NET. Correctif : `\z` au lieu de `$` (ou
`RegexOptions` + ancrage strict `\A(?:...)\z`).

**C10 — TimePicker : heures hors journée acceptées** · TimePickerCustom ·
`TestsDatesHeures.Test_Heure_HorsJourneeAcceptee`
Reproduction : `"-01:00"` → −01:00 ; `"1.14:30"` → 1 jour 14:30.
SelectedTime sort de [0,24h) via le secours `TimeSpan.TryParse`.
Correctif : rejeter ou normaliser hors [0,24h) au commit.

**C12 — Correcteur dans la mauvaise langue** · RichTextBoxCustom,
FilePickerCustom (résolveur partagé) ·
`TestsLangue.Test_Langue_CorrecteurUiItalienHeriteFrancais`
Reproduction : `UiLanguage="it-IT"`, Language héritée `"fr-FR"`.
Attendu : correcteur it-IT (UiLanguage explicite gagne). Obtenu :
fr-FR — la branche « hors des 4 » retourne l'héritée en ignorant
UiLanguage. Correctif : hors des 4, retourner UiLanguage si posée,
sinon l'héritée.

**C14 — « 14h30 » documenté mais refusé** · TimePickerCustom ·
`Test_Heure_14h30DocumenteRefuse`
Reproduction : `"14h30"` (fr-FR) → refusé ; `"14 h 30"` → refusé.
L'exemple du commentaire de `TryParseTime` ne marche pas. Correctif :
accepter le format `HhMM` ou corriger le commentaire.

**C15 — Date avec heure acceptée** · DatePickerCustom ·
`Test_Date_HeureDansDateAcceptee`
Reproduction : `"18/11/2026 14:30"` → SelectedDate porterait 14:30
(attendu : minuit, SelectedDate est une date). Correctif : `.Date`
au commit.

**C16 — DataHelper : clé contenant `=` corrompue** · DataHelper ·
`Test_Data_CleEgalCorrompue`
Reproduction : `SetDataValue(el, "a=b", "1")` → relu `null`
(data `[a=b=1]` relue `a="b=1"`). Même famille que C7.

**C17 — Numeric : séparateurs de milliers refusés** ·
NumericUpDownCustom · `Test_Numeric_CommitMilliersRefuses`
Reproduction : en-US `"1,000"` → refusé ; fr-FR `"1 000"` (U+202F)
→ refusé (`NumberStyles.Float` sans `AllowThousands`). Un
utilisateur qui tape un nombre formaté le voit rejeté. Correctif :
ajouter `AllowThousands` au parse de commit.

**C18 — AutoComplete : DisplayMemberPath pointé vide** ·
AutoCompleteBoxCustom · `Test_AutoComplete_DisplayMemberPathPointe`
Reproduction : `DisplayMemberPath="Genre.Nom"` → `""` (ComboBox
donne `"Rock"`), malgré le commentaire « Comme GetDisplayText du
ComboBoxCustom ». Correctif : résoudre les chemins pointés comme
ComboBox.

**C19 — ComboBox : doublons Equals sans SelectionChanged** ·
ComboBoxCustom · `TestsComboBox.Test_Combo_DoublonSansEvenement`
Reproduction : index 0→1 sur `["a","a","b"]` → 0 événement
(`SyncSelection` compare avec `Equals`). SelectedIndex change mais
l'événement ne part pas. À valider contre le précédent WPF
(Selector lève sur changement d'index). Correctif : comparer les
index, pas les items.

**C20 — SilentUpdate : Dispose sur un autre thread** · SilentUpdate ·
`TestsSilentUpdate.Test_Silent_DisposeAutreThread`
Reproduction : scope de A disposé sur le thread B → B n'est plus
silencieux (son propre scope est terminé), A reste silencieux pour
toujours. Le contrat documenté exige Dispose sur le même thread,
mais un `await` entre Begin et Dispose suffit à le déclencher.
Correctif : capturer le compteur du thread créateur (ou documenter
+ garde Debug).

**C21 — Force mot de passe : accents comptés « spéciaux »** ·
PasswordRevealCustom · `TestsPassword.Test_Force_AccentsComptesSpeciaux`
Reproduction : `"ÉÉÉÉÉÉÉÉÉé1!"` (12 car., 4 types linguistiques) →
attendu Strong, obtenu Fair. Les regex `[a-z]`/`[A-Z]` sont ASCII :
É/é ne comptent jamais comme lettres. Correctif : classes Unicode
(`\p{Lu}`, `\p{Ll}`).

**C22 — Force mot de passe : emoji comptent double** ·
PasswordRevealCustom · `Test_Force_EmojiComptentDouble`
Reproduction : `"aA1!🔒🔒🔒🔒"` (8 caractères visibles) → attendu
Fair, obtenu Strong (longueur en unités UTF-16, Length=12).
Correctif : compter les scalaires Unicode (`StringInfo` /
`EnumerateRunes`).

**C23 — Slider ApplySnap(NaN) → NaN ; TickFrequency=+∞ → NaN** ·
SliderCustom · `TestsSlider.Test_Slider_SnapNaN/SnapFreqInfinie`
Reproduction : `ApplySnap(NaN, 1, [0,100])` → NaN ;
`ApplySnap(42, +∞, [0,100])` → NaN (0 × ∞). **Caveat** : RangeBase
(bornage WPF) n'est pas extrait — à confirmer côté WPF si RangeBase
borne déjà ces cas avant le snap (scénario VAL-01).

**C24 — Segmenter : listes numérotées non-Markdown** ·
RichTextBoxCustom · `TestsMarkdown.Test_Markdown_ListeNumeroteeNegative`
Reproduction : `-1. x`, `+1. x`, `" 1. x"`, `"1 . x"` → tous
`Liste` (`int.TryParse` accepte signe et espaces). Correctif :
valider chiffres ASCII seulement.

**C25 — Segmenter : Longueur inclut le retour final** ·
RichTextBoxCustom · `Test_Markdown_LongueursFinales`
Reproduction : bloc code non fermé `"```\ncode\n"` → Longueur 9
(attendu 8) ; `"a\r"` en fin de source → 2 (attendu 1). Le champ
documente « sans le retour de ligne final ». Impact : correspondance
bloc↔source décalée d'un caractère dans ces cas limites.

**C26 — Pagination : overflow `cur*2`** · PaginationCustom ·
`TestsPagination.Test_Pagination_OverflowMax2`
Reproduction : MaxVisiblePages=2, page 1 500 000 000 / 2 000 000 000
→ `[1500000000,…,2000000000]` au lieu de `[1,…,1500000000]`
(`cur*2` déborde en int). Correctif : comparer en long ou
`cur > TotalPages - cur`.

**C27 — DataHelper : espaces de valeur rognés** · DataHelper ·
`Test_Data_ValeurEspacesRognes`
Reproduction : `SetDataValue("k", " v ")` → relu `"v"` (rognage à la
lecture, documenté). Aller-retour non fidèle pour les valeurs avec
espaces significatifs. À décider : documenter ou préserver.

### Lent

**C13 — Scanner inline Markdown quadratique** · RichTextBoxCustom ·
`TestsMarkdown.Test_Markdown_InlineQuadratiqueCrochets`
Reproduction : `'['` répétés : 100 000 en ~200 ms, 200 000 en
~850-1080 ms (ratio 4,2-5,2 ; linéaire ≈ 2). Chaque `[` relance
`IndexOf(']')` jusqu'à la fin. À 1 M de crochets : ~25 s estimées.
Correctif : mémoriser la position du `]` cherché / balayage unique.
Scénario Windows : TXT-02 (dangereux, calibré).

---

## Partie 2 — Constats par lecture de code, à confirmer sous Windows

Chaque constat est lu dans les sources v56 et couvert par un scénario
du harnais qui le prouvera (ou l'infirmera) à l'exécution.

**W1 — Molette : OverflowException sur Delta=int.MinValue** ·
WheelScrollHelper (Common.cs) · scénario VIE-06
`ScrollInnerList` fait `Math.Abs(e.Delta)` sans garde →
`OverflowException` si Delta = int.MinValue. RichTextBoxCustom garde
explicitement ce cas (`LignesPourMolette`) : deux chemins
incohérents. Déclencheur matériel rare, chemin de crash réel.
Correctif suggéré : même garde que RichTextBox.

**W2 — Molette : coût linéaire sans sortie au bout** ·
WheelScrollHelper · VIE-06
`ScrollInnerList` boucle un `LineDown()` par ligne sans s'arrêter au
bout : Delta=−12 000 000 = 300 000 itérations. `ScrollViewerCustom`
utilise `ScrollToVerticalOffset` (sûr). Correctif : borner les
itérations à la distance restante.

**W3 — ProgressBar/Circular : aucune coercition de Value** ·
ProgressBarCustom, CircularProgressBarCustom · VAL-05
Seuls contrôles numériques sans coercition : Value relue reste
NaN/Infini/150, bornes inversées relues telles quelles (l'affichage
borne le ratio, pas la valeur). Cohérent avec la question ouverte
v54 (coercition RangeBase ?) — le stress la repose avec preuves.

**W4 — NumericUpDown : Clamp renonce, Increment NaN téléporte** ·
NumericUpDownCustom · VAL-03
`Clamp` ne borne pas si Minimum > Maximum ou borne NaN ;
`Increment=NaN` + flèche haut → Value téléportée à 0. `Format="Q"`
lève (C5 confirmé en console).

**W5 — Pagination : CurrentPage non bornée à TotalPages=0** ·
PaginationCustom · VAL-06
`CoerceCurrentPage` retourne la page telle quelle si TotalPages < 1 :
CurrentPage=−5/99999 relus tels quels, contrairement à la doc
« reste à 1 ».

**W6 — ComboBox : énumérateur qui lève → cache périmé** ·
ComboBoxCustom · VAL-08
`_itemsCache = MaterializeItems(...)` n'est jamais assigné si
l'énumération lève : l'ancien cache est conservé, un item absent de
ItemsSource reste sélectionnable.

**W7 — AutoComplete/SearchBox : réflexion par item à chaque frappe** ·
AutoCompleteBoxCustom, SearchBoxCustom · VAL-10, VAL-21
`GetDisplayText` fait `GetProperty` par réflexion à chaque item à
chaque frappe (aucun cache) ; chemin imbriqué « Nom.Length » non
résolu. Mesuré en console : scan complet 50 000 items ≈ 10-76 ms
selon warmup (pas de constat perf à ce volume, mais le coût croît
avec les frappes).

**W8 — TagBox : séparateur virgule seulement, rebuild O(n²), NaN** ·
TagBoxCustom · VAL-13, VAL-14
`AddTagsFromText` sépare sur virgule seulement : un collage
multiligne/Excel donne des tags avec `\n`/`\t` embarqués.
`RebuildTags` complet à chaque changement (rafales O(n²)).
`TagSpacing=NaN` → `Math.Max(0,NaN)=NaN` → Thickness NaN probable.
Même piège Math.Max : RatingCustom `IconSpacing=NaN` → Margin NaN
(VAL-04), DividerCustom `LinePattern="1e999"` → DashArray infini,
`TextSpacing=NaN` (VAL-20).

**W9 — ColorPicker : alpha perdu, #AARRGGBB refusé** ·
ColorPickerCustom · VAL-15, VAL-16
`TryParseHex` refuse 8 chiffres (acceptés par ColorConverter WPF) ;
alpha perdu au round-trip hex (`FromRgb`, `ToHex` sans alpha) et
probablement aux curseurs RGB. Échap restaure couleur+IsEmpty
d'ouverture sans ColorConfirmed (comportement v56, à valider).

**W10 — RichTextBox : poses externes de Text effacent l'Undo** ·
RichTextBoxCustom · TXT-07
`SyncTextToInner` remplace le Document : toute pose externe de Text
détruit l'historique Undo/Redo. Attendu ou non, c'est une perte
silencieuse pour une app qui synchronise Text en TwoWay.

**W11 — RichTextBox : CompterMots ignore les espaces insécables** ·
RichTextBoxCustom · TXT-12
Séparateurs espace/tab/CR/LF seulement : NBSP U+00A0 et U+202F
(français !) ne comptent pas comme séparateurs de mots.

**W12 — FilePicker : Filter non validé** · FilePickerCustom · SEC-08
Le code le documente lui-même (« un filtre mal formé fait planter la
boîte de dialogue ») et `BrowseButton_Click` n'a aucun try/catch
autour de `dialog.Filter = …`.

**W13 — Cultures incohérentes entre contrôles** · SEC-09, SEC-10
NumericUpDown suit CurrentCulture (affichage + parse) ; la bulle du
Slider et les formats Date/Time utilisent InvariantCulture : sous
fr-FR, « 1234,5 » d'un côté, « 1234.5 » de l'autre. DatePicker/
TimePicker : parse exact Invariant puis repli CurrentCulture.

**W14 — PasswordBox : MaxLength désynchronisé** · PasswordBoxCustom,
PasswordRevealCustom · SEC-16
MaxLength ne contraint que la frappe : un Password posé en code plus
long risque la désync propriété/interne. Password en clair bindable
TwoWay (par conception v56, journalisé).

**W15 — ThemeManager : retirer le thème actif** · ThemeManager ·
PERSO-11
`UnregisterTheme` du thème actif réussit mais `Current` et les
ressources restent sur le thème retiré jusqu'au prochain
`ApplyTheme`. Les 4 thèmes fournis sont protégés ; CloneTheme copie
profondément (vérifié par le scénario).

**W16 — Asymétries d'API** · AutoCompleteBoxCustom, ComboBoxCustom
AutoComplete n'a pas d'événement `DropDownClosed` public
(ComboBox/ColorPicker/TimePicker l'ont, DatePicker a
`CalendarClosed`). Le ComboBox éditable n'expose pas de `Text`
public : impossible de piloter son filtre par API (PERF-02 retrouve
le TextBox interne par l'arbre visuel).

**W17 — Limites de simulation documentées** · VIE-03, VIE-06, SEC-14
L'édition de bloc par clic et Shift+molette ne sont pas simulables
sans souris/clavier réels ; le popup orphelin est vérifié par
`IsDropDownOpen` + événements + `IsLoaded` (WPF n'expose pas de
registre de popups). SEC-14 n'active que le lien `javascript:`
(sûr) et documente `file:`/`data:` sans les activer.

---

## Partie 3 — Limites qui ont tenu

Ce qui a résisté est une information aussi importante que ce qui a
cassé.

**Invariants console prouvés (fuzz inclus)** : Rating (bornes, pas,
monotonie, idempotence, NaN→0, AwayFromZero) ; RangeSlider en
valeurs finies (séquences 3000×12) ; Slider snap (bornes, ticks,
idempotence, monotonie) ; Numeric Clamp + refus NaN/infinis ;
Pagination composée (20 000 cas : fenêtre contient CurrentPage,
≤ MaxVisiblePages, ancres, ellipses seulement sur vrai trou) ;
DataHelper (idempotence Parse→Serialize→Parse, clés changées) ; Hex
(aller-retour 10 000 RGB + fuzz) ; AutoComplete (limite, nulls,
ordre) ; TagBox (Trim, doublons, MaxTags) ; Segmenter Markdown
(positions croissantes, gaps blancs seulement, correspondance
Substring exacte, 3000 fuzz, 10 000 blocs ≈ 100 ms) ; résolution de
langue (table complète) ; dates (aller-retour 5 cultures) ; heures
(pas bouclés, MinuteStep=int.MaxValue sans débordement) ;
SilentUpdate (imbrication, exception, isolation entre threads) ;
ComboBox (fuzz 300×20 : index/valeur/attentes cohérents) ; force de
mot de passe (frontières exactes, monotonie).

**Design sain vérifié par lecture** (les scénarios le prouveront sous
Windows) : `ThemeForegroundFallback` s'abonne à ThemeChanged entre
Loaded et Unloaded ; ProgressBar/Circular arrêtent leur animation à
Unloaded ; FindNext du RichTextBox est un IndexOf littéral (sûr,
pas de regex) ; bloc code Markdown non fermé géré à EOF ; profondeur
d'emphase bornée (~2) ; Zoom borné [0,5 ; 3,0], NaN→1,0 ; édition
de bloc accessible au clavier (F2/Entrée) ; Échap ColorPicker
restaure l'état d'ouverture ; CloneTheme copie profondément.

**Observations (pas des échecs, à décider)** : hex AARRGGBB refusé
(documenté) ; AutoComplete ne plie pas les accents (« eli » ne
trouve pas « Élise » — pertinent en français) ; TagBox : `;` ne
sépare pas, `RemoveTag` sans Trim ; Segmenter : `"- - -"` lu comme
puce, `"#\tTitre"` paragraphe, marqueurs seulement en colonne 0 ;
ComboBox `GetPathValue("Item[0]")` → null alors que `"[0]"` marche ;
Numeric Increment NaN → 0 (choix documenté dans Clamp) ; Pagination
TotalPages=0 : CurrentPage non bornée (documenté, voir W5) ; ExpandDirection
n'a que Down/Up (pas Left/Right).

---

## Partie 4 — Inventaire et couverture

**91 scénarios** : Valeurs extrêmes 23 (VAL-00→23), Texte et
RichTextBox 12 (TXT-01→12), Performance 14 (PERF-00→14), Cycle de
vie 11 (VIE-01→11), Sécurité 16 (SEC-00→16), Personnalisation
extrême 12 (PERSO-01→12), exemples inclus. 113 tests console.

### Couverture des 31 contrôles (scénarios principaux)

| Contrôle | Scénarios |
|---|---|
| ButtonCustom | PERF-00/04/09/10, VIE-05/10, SEC-11/12/13, PERSO-01/02/03/04/05/08/10 |
| CheckBoxCustom | VAL-23, VIE-05, SEC-11, PERSO-01/06/07 |
| ToggleSwitchCustom | VAL-23, VIE-05, PERF-04/10 |
| CardCustom | VAL-20, SEC-11/12/13, PERSO-01/02/03/07 |
| SliderCustom | VAL-00/01, PERF-09, VIE-07, SEC-09, PERSO-05/10 |
| ListBoxCustom | VAL-09, PERF-01/13, VIE-06, SEC-12 |
| TextBoxCustom | VAL-21, PERF-00/09, SEC-01/03/11/12/13/15, PERSO-01/02/03/04/08 |
| PasswordBoxCustom | VAL-22, SEC-02/03/11/16 |
| PasswordRevealCustom | VAL-22, SEC-02/11/16 |
| SearchBoxCustom | VAL-21, SEC-11 |
| NumericUpDownCustom | VAL-03, PERF-09, SEC-09 |
| ComboBoxCustom | VAL-07/08, PERF-02, VIE-02/03, SEC-11/12, PERSO-09 |
| RadioButtonCustom | VAL-23, PERSO-10 |
| ProgressBarCustom | VAL-05, PERF-12, VIE-04 |
| DatePickerCustom | VAL-11, VIE-02, SEC-10, PERSO-09 |
| TabControlCustom | VAL-18, VIE-08 |
| ExpanderCustom | VAL-17, VIE-09, SEC-11, PERSO-10 |
| RatingCustom | VAL-04, PERF-09, SEC-09, PERSO-10 |
| CircularProgressBarCustom | VAL-05, PERF-12 |
| FilePickerCustom | SEC-07/08/11, PERF-06 |
| ColorPickerCustom | VAL-15/16, VIE-02/03, PERSO-09 |
| TimePickerCustom | VAL-12, VIE-02, SEC-10 |
| TagBoxCustom | VAL-13/14, SEC-11/12/13/15 |
| ToastCustom | PERF-11, VIE-04 |
| AutoCompleteBoxCustom | VAL-10, PERF-03, VIE-02 |
| SegmentedControlCustom | VAL-19, VIE-09, SEC-12, PERSO-10 |
| ScrollViewerCustom | PERF-13, VIE-06, PERSO-07 |
| RangeSliderCustom | VAL-02 |
| PaginationCustom | VAL-06 |
| DividerCustom | VAL-20 |
| RichTextBoxCustom | TXT-01→12, PERF-04/06/14, VIE-03, SEC-11/13/14/15 |
| ThemeManager | PERF-05, VIE-01/03/04/11, PERSO-11 |
| DataHelper | SEC-00/04/05/06, PERSO-12 |
| Badge / Néon | PERSO-03, PERF-07, SEC-12 |

---

## Partie 5 — Instructions pour Samuel

1. Pull, puis ouvre `StressTest/StressTest.slnx` dans Visual Studio.
2. F5 : le harnais démarre (thème Light). La liste de gauche contient
   les 91 scénarios groupés ; filtre par groupe ou par texte.
3. « Lancer le sélectionné » pour un scénario, « Tout lancer » pour
   le filtre courant. La case « Inclure les dangereux » débloque les
   scénarios qui peuvent geler l'interface quelques secondes
   (confirmation demandée) : SEC-01, SEC-02, VAL-10, VAL-21, VAL-22,
   TXT-02, PERF-04/08/10/14, VIE-06.
4. Lis le journal (horodaté, mesures incluses) ; chaque scénario se
   termine par son statut : OK / CRASH / GEL / LENT / ANOMALIE.
   « Enregistrer (.txt) » écrit le journal dans le dossier temp.
5. Tests console (optionnel, déjà exécutés ici) :
   `dotnet run --project Console/StressConsole.csproj` régénère
   `resultats-console.txt` (31 échecs attendus = les constats C1-C27).
6. Aucun scénario n'ouvre de dialogue fichier bloquant, ne crée de
   fichier hors du dossier temp du système, ni n'active de lien
   dangereux (SEC-14 inspecte sans cliquer `file:`/`data:`).

Après ton exécution Windows, envoie-moi le journal : les statuts
CRASH/GEL/ANOMALIE confirmeront (ou infirmeront) la partie 2, et
l'ensemble alimentera la v57 avec ton rapport de test v55.

---

## Annexe — Fidélité d'extraction (tests console)

Extraction scriptée (`Console/extraire.py`, correspondance
d'accolades ignorant commentaires/chaînes/chars, remplacements
vérifiés — le script échoue si un remplacement est introuvable ;
régénération idempotente vérifiée par md5). Adaptations documentées
dans chaque en-tête `.g.cs`. Limites connues :

- **Slider** : RangeBase (bornage WPF de Value, validation
  TickFrequency) non extrait — C23 est au niveau ApplySnap seul
  (VAL-01 confirmera côté WPF).
- **ComboBox** : callbacks DP simulés par les `On*Internal` extraits ;
  `SetCurrentValue` → affectations, événement → compteur (même
  condition, SilentUpdate réel) ; INotifyCollectionChanged remplacé
  par des appels explicites. Machine à états verbatim.
- **Markdown inline** : Run/Span/Hyperlink aplatis en morceaux
  (drapeaux gras/italique/code/Url) ; balayage, IndexOf et récursion
  inchangés. Le `file:///page` est observé sous Linux ; le constat
  `javascript:` est indépendant de l'OS.
- **Dates/Heures** : CurrentCulture → paramètre (même valeur à
  l'appel) ; `DateTime.Today` conservé dans le formatage d'heure.
- **Regex** : simulateurs fidèles (Regex sans timeout, mêmes
  décisions) ; dans les contrôles, la validation roule à chaque
  frappe sur le thread UI.
- **RangeSlider** : séquences rejouant l'ordre de coercition lu dans
  les callbacks ; C6 tient sur `CoerceMaximum` seul.
- **DataHelper** : DependencyObject → chaîne data ; événement réduit
  aux clés changées. **TagBox** : List au lieu d'ObservableCollection
  (même sémantique Contains pour string). **ColorPicker** : Color →
  uint ARGB. **Langue** : XmlLanguage → étiquette. **SilentUpdate**
  et **Segmenter** : verbatim (déjà purs).

## v0.1.90 — fluidite Circular IsIndeterminate + piege PERF-09 v7 (2026-12-18)
TPL-04 etendu : echantillonnage du spin ~2 s par CompositionTarget.Rendering (pas distincts/seconde, delta median/p95/max journalises), assertions prudentes a toute cadence : rotation avance > 180 deg, arc.Data meme reference et StartPoint inchange pendant le spin, LayoutUpdated = 0. Cause corrigee dans la librairie : plafond SetDesiredFrameRate(anim, 60) retire (seul de la librairie), pleine cadence comme Button IsLoading / ProgressBar. PERF-09 piege v7 journal-seul : heartbeat Timer threadpool 250 ms pendant tout le scenario (ecarts > 1000 ms + CPU processus en fin de scenario), temoin apparie C4v2 deplace avant seg1 (plus de saut borne 60000 ms qui l'a fait manquer au CI 365 Lent 69 383 ms / plafond 21 000), histogramme par pose posesPlus1ms/10ms/40ms par bloc seg1/inverse/seg3. Criteres C1..C5, seuils, gardes et plafond 21 000 inchanges ; aucune optimisation librairie au nom du CI 365 (attente externe en substance, signature formelle indeterminee). Denominateur inchange 442. CI 366 : 438/442, Lent 4 (CLV-02 2 046 et DAT-05 8 072 shard-3, PERF-09 8 647 jugee 8 609 garde seg3 4 262 > 4 000, TPL-04 2 107 par la fenetre d'echantillonnage 2 s — fenetre exclue de la jugee ensuite, assertions inchangees). Fluidite mesuree CI 366 : 60,5 pas/s, delta median 16,0 ms p95 16,6 max 32,0, LayoutUpdated 0, arc.Data meme reference (runner 60 Hz). PERF-09 heartbeat v7 : 34 battements, ecart max 251 ms, aucun ecart > 1000 ms pendant les stalls seg1/seg3 — attente propre au fil UI, pas descheduling processus ; temoin apparie avant seg1 joue (blocs 1 ms, aucun stall).

## v0.1.89 — logique Expander ValidationState/Strength + anneau (2026-12-18)
VALSTATE-01 etendu : 11 controles a Height=42, champ 42 constant null/Normal/Error/retour null, total = 42 + reserve seulement arme ; PasswordReveal ShowPasswordStrength false 42 / true 54 / +validation / referme 42. TPL-04 Circular multi-tailles (120, 121, 201x120, 64, 24, 180 ; epaisseurs 3 a 20 ; indetermine) : exterieurs piste/arc et origines identiques au centieme. Denominateur inchange 442. CI en attente vs CI 362 (441/442, Lent 1).

## v0.1.88 — rapport v0.1.87 (2026-12-18)
VALSTATE-06 au nouveau contrat : Normal sans message par defaut, ShowNormalValidationMessage opt-in, PasswordBox CustomRegex seul effectif null sans reserve. TPL-04 geometrie Circular : bornes arc = Width piste - epaisseur, centrees. Console TestsValidation alignee. CI en attente vs CI 361 (439/442, Lent 3).
