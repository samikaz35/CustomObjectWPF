# Registre des Lents justifiés — StressTest CustomObjectWPF

Un Lent est classé **« Lent OK »** (justifié) seulement si les quatre critères de Samuel
(2026-12-09) tiennent ensemble :

1. **Fonctionnalités correctes** : toutes les assertions du scénario passent ; le Lent est
   un temps, pas un comportement cassé.
2. **Mécanisme nommé, non-bug** : le coût dominant est mesuré et attribué (coût natif,
   coût de premier usage, stall d'environnement documenté) ; aucun maillon librairie
   fautif. Un mécanisme librairie = bug → correctif, jamais classification.
3. **Excès borné et stable** : amplitude mesurée, pas de tendance croissante dans
   l'historique des journaux.
4. **Pas d'escalade possible** : le coût ne grandit pas avec la taille des entrées
   (pas de O(n) caché qui deviendrait un gel à plus grande échelle).

Un Lent classé reste journalisé à chaque run ; la classification ne change ni le plafond
ni les assertions. **Critère de réouverture** : tout journal où le mécanisme nommé ne
suffit plus à expliquer l'excès (segment différent, amplitude hors borne, assertion
fonctionnelle touchée) rouvre l'item — correctif d'abord, reclassification ensuite
seulement sur nouvelle preuve.

---

## SEC-09 — Cultures (NumericUpDown, bulle Slider, Rating)

- **Statut** : Lent OK justifié (classé 2026-12-09, journal 145).
- **Plafond** : 4 500 ms (inchangé).
- **Historique** : OK 463–894 ms aux journaux 126–144 (19 journaux) ; Lent unique au
  journal 145 : 4 668 ms (normalisée 6 082, facteur 0,77, shard-3).
- **Mécanisme nommé** : stall isolé de l'intervalle d'installation (création des
  contrôles + première pompe + premier usage des cultures du processus shard-3, dont
  SEC-09 est le seul scénario cultures). Intervalle début → premier bloc fr-FR :
  81–110 ms aux journaux 140–144, **4 093 ms au 145** ; les quatre blocs cultures
  eux-mêmes sont normaux (633 ms au total, contre 507–652 à l'historique) et toutes
  les assertions aller-retour passent. Le premier usage des cultures (chargement des
  données de globalisation ICU une fois par processus) est présent à chaque journal
  sans produire cet excès : l'épisode du 145 est un stall d'environnement sur cet
  intervalle, pas un coût librairie (aucun chemin librairie modifié aux pushes
  143–145 n'est atteignable dans l'intervalle ; voisins du shard normaux).
- **Borne** : excès observé +168 ms au-delà du plafond (jugée 4 668) ; amplitude du
  stall ~4,0 s sur l'intervalle, épisode unique sur 20 journaux, aucune tendance.
- **Escalade** : aucune — l'intervalle ne dépend pas de la taille des entrées.
- **Mesure associée** : warm-up cultures en temps journal-seul préparé en réserve
  (décision Samuel) pour retirer le premier usage du temps jugé et nommer tout
  résidu par sous-chronos ; la classification tient sans lui.
- **Réouverture** : Lent répété sur 2 journaux, excès localisé dans un bloc culture,
  ou assertion aller-retour touchée.

## TXT-16 — Recherche et bascule Source/Aperçu (RichTextBox)

- **Statut** : candidat Lent OK, classification en attente du verdict du piège
  PIEGE-TXT16 (journal 145+).
- **Mécanisme candidat** : stall bimodal récurrent de la phase initiale (intervalle
  création/attache/première pompe 152–444 ms en mode normal, 919–1 341 ms en mode
  stall, depuis le run 94) ; aucun maillon librairie atteignable aux pushes 143–144.
- **Réouverture / fermeture** : le piège nomme le mécanisme intra-intervalle (GC,
  vol CPU, travail réel, layout) ; travail réel ou layout = anormal → optimisation
  librairie d'abord ; stall environnemental borné = Lent OK selon les 4 critères.

## Journal des runs — Preuve ×5 (cahier 20.6)

- Run 153 (code 0f505d4) : 304/304 — Preuve ×5 = 1/5. Relance du run 2/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions) ; code compilé inchangé, compteur keyé sur 0f505d4.
- Run 154 (code 0f505d4) : 304/304 — Preuve ×5 = 2/5. Relance du run 3/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions) ; code compilé inchangé, compteur keyé sur 0f505d4.
- Run 155 (code 0f505d4) : 304/304 — Preuve ×5 = 3/5. Relance du run 4/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions) ; code compilé inchangé, compteur keyé sur 0f505d4.
- Run 156 (code 0f505d4) : 302/304, 2 Lent (UIA-13 flip G1, MAX-06 épisode) — Preuve ×5 cassée à 3/5 ; branche UIA-13 approuvée appliquée au push 157 (b9c2adf, seuil normalisé 3 300 → 4 300 + piège MAX-06), compteur reparti à zéro sur b9c2adf.
- Run 157 (code b9c2adf) : 304/304 — Preuve ×5 = 1/5 sur b9c2adf. Relance du run 2/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions) ; code compilé inchangé, compteur keyé sur b9c2adf.

- Journal 164 (code jugé 62a768a) : 304/304 — Preuve ×5 1/5. TXT-09 lecture (a) PROUVÉE (froid de-DE 1 Mo style-jugé : attente 1 014 ms, total 1 019 ms ; chemin jugé insensible au balayage arrière-plan, épisode 158 stall isolé règle A candidate, warm-up sans objet, fermeture par parité native documentée du coût synchrone hors chemin jugé). Relance 2/5 par ce commit de documentation (code compilé inchangé).

- Journal 165 (code jugé 62a768a) : 304/304 — Preuve ×5 2/5. UIA-13 G1 tenue par la branche jugée (3 598 ≤ 3 700, marge 102 ms ; normalisée 4 359 vs seuil 4 300, facteur 0,83 — branches complémentaires, aucun seuil touché). Relance 3/5 par ce commit de documentation (code compilé inchangé).

- Journal 166 (code jugé 62a768a) : 304/304 — Preuve ×5 3/5. UIA-13 G1 tenue par la branche normalisée (jugée 4 187 > plafond 3 700, normalisée 3 687 ≤ seuil 4 300, facteur 1,14 — épisode machine ; les deux branches de la garde ont alterné entre 165 et 166 sans flip complet). TXT-09 lecture (a) prouvée de nouveau (froid de-DE 1 Mo style-jugé total 1 009 ms, attente 1 003 ms) ; jugée 11 924 vs plafond 12 500 (marge 576 ms, fragile à surveiller). Relance 4/5 par ce commit de documentation (code compilé inchangé).


- Journal 167 (code jugé 62a768a) : 304/304 — Preuve ×5 4/5. UIA-13 G1 tenue par la branche normalisée (jugée 4 175 > plafond 3 700, normalisée 4 109 ≤ seuil 4 300, facteur 1,02 — épisode machine ; marge normalisée réduite à 191 ms, aucun seuil touché, branche conditionnelle du 157 déjà consommée). TXT-09 lecture (a) prouvée de nouveau (froid de-DE 1 Mo style-jugé : attente 1 035 ms, total 1 039 ms) et confortable cette fois (jugée 8 627 vs plafond 12 500, normalisée 9 804 ≤ seuil 12 000 — les deux branches tiennent). Relance 5/5 par ce commit de documentation (code compilé inchangé).

- Journal 168 (code jugé 62a768a) : 304/304 — Preuve ×5 5/5, première preuve complète (journaux 164-168). UIA-13 G1 tenue par la branche normalisée (jugée 3 912 > plafond 3 700, normalisée 3 524 ≤ seuil 4 300, facteur 1,11 — marge normalisée retrouvée 776 ms). Nettoyage librairie poussé ensuite (push 169, 2e3bf39) selon le mandat de nuit.

- Journal 169 (code jugé 2e3bf39, nettoyage librairie) : 304/304 — re-vérification ×5 1/5. UIA-13 G1 tenue des deux côtés (jugée 2 277 ≤ plafond 3 700, normalisée 3 972 ≤ seuil 4 300, facteur 0,57 — runner rapide, marge normalisée 328 ms, aucun seuil touché). TXT-09 lecture (a) prouvée de nouveau (froid de-DE 1 Mo style-jugé total 1 114 ms) ; jugée 9 198 vs plafond 12 500, normalisée 9 265 ≤ seuil 12 000 — les deux branches tiennent. Relance 2/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur keyé sur 2e3bf39).
- Journal 170 (code jugé 2e3bf39, nettoyage librairie) : 304/304 — re-vérification ×5 2/5. UIA-13 G1 tenue des deux côtés (jugée 2 482 ≤ plafond 3 700, normalisée 3 943 ≤ seuil 4 300, facteur 0,63 — marge normalisée 357 ms, aucun seuil touché). TXT-09 lecture (a) prouvée de nouveau (froid de-DE 1 Mo style-jugé total 1 077 ms) ; jugée 8 260 vs plafond 12 500, normalisée 10 352 ≤ seuil 12 000 — les deux branches tiennent. Relance 3/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur keyé sur 2e3bf39).
- Journal 171 (code jugé 2e3bf39, nettoyage librairie) : 304/304 — re-vérification ×5 3/5. UIA-13 G1 tenue par la branche normalisée (jugée 4 262 > plafond 3 700, normalisée 3 914 ≤ seuil 4 300, facteur 1,09 — épisode machine nommé au journal, marge normalisée 386 ms, aucun seuil touché). TXT-09 lecture (a) prouvée de nouveau (froid de-DE 1 Mo style-jugé total 1 040 ms) ; jugée 7 675 vs plafond 12 500 — la garde tient par la branche jugée (normalisée 15 350 à facteur 0,50). Relance 4/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur keyé sur 2e3bf39).
- Journal 172 (code jugé 2e3bf39, nettoyage librairie) : 303/304, PERF-09 Lent — re-vérification ×5 cassée à 3/5, compteur repart à zéro sur le même code. Segment texte 4 057 ms > plafond de segment 4 000 ms (total 8 765 < 21 000) : deux stalls isolés au niveau bloc (seg3 bloc 3 = 1 183 ms, bloc 11 = 1 769 ms, contre ~50 ms pour les 18 autres blocs ; sans eux ≈ 1 060 ms), événements exacts (10 000/10 000), layouts/rendus plats (1/1), sondes par pose normales (texte-seul 0,076 ms/pose) — aucun maillon librairie, règle PERF-09 A (2 journaux) : ce journal est le premier, le prochain tranche. Relance par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur keyé sur 2e3bf39, nouveau compte).
- Journal 173 (code jugé 2e3bf39, nettoyage librairie) : 304/304 — re-vérification ×5 nouveau compte 1/5, épisode PERF-09 fermé règle A (2e journal). PERF-09 ✓ 3 332 ms : segment texte 459 ms, blocs seg3 uniformes 16-26 ms, aucun stall dans le segment qui avait échoué au 172 (un stall isolé absorbé en seg1 bloc 3 = 1 549 ms, segment 2 455 ms sans dépassement — signature d'épisode machine errante, événements exacts, aucun maillon librairie). UIA-13 G1 tenue par la branche normalisée (jugée 4 123 > plafond 3 700, normalisée 3 849 ≤ seuil 4 300, facteur 1,07 — marge normalisée 451 ms, aucun seuil touché). TXT-09 lecture (a) prouvée de nouveau (froid de-DE 1 Mo style-jugé total 1 006 ms) ; jugée 8 207 vs plafond 12 500, normalisée 10 698 ≤ seuil 12 000 — les deux branches tiennent. Relance 2/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur keyé sur 2e3bf39).
- Journal 174 (code jugé 2e3bf39, nettoyage librairie) : 304/304 — re-vérification ×5 2/5 (nouveau compte). Bilan fusionné 304 verdicts uniques (74+79+76+75), HORM-11 ✓ (100000/100000, 195 233 ms). UIA-13 G1 tenue des deux côtés (jugée 2 392 ≤ plafond 3 700, normalisée 3 919 ≤ seuil 4 300, facteur 0,61 — marge normalisée 381 ms, aucun seuil touché). TXT-09 G1 tenue des deux côtés (jugée 8 294 ≤ 12 500, normalisée 11 520 ≤ seuil 12 000 — marge 480 ms ; froid de-DE 1 Mo style-jugé total 1 100 ms, lecture (a) prouvée de nouveau). PERF-09 OK : segment texte propre (927 ms, blocs 37-50 ms) ; un stall isolé seg1 bloc 3 (sync 1 503 ms contre ~65 ms, layouts/rendus plats 2/2, événements exacts 10 000/10 000, total 6 875 < 21 000) — épisode machine absorbé sans maillon librairie, aucun plafond touché, à surveiller au prochain journal. Relance 3/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur keyé sur 2e3bf39).

Journal 175 (run 48534243923, code juge 2e3bf39) : CI 175 : Crash = 0, Gel = 0, Lent = 0, Anomalie = 0, OK = 304, 100 % de reussite ; bilan fusionne 304 verdicts uniques (shards 74+79+76+75, 0 constat et 0 lent aux 4 shards), filet Dispatcher 0, HORM-11 OK 187854. Comparatif vs 174 : tout stable. UIA-13 G1 tenue des deux cotes de justesse cote normalisee (jugee 3022 <= plafond 3700, normalisee 4284 <= seuil 4300, facteur 0,71 runner rapide — marge normalisee 16 ms seulement, trio natif 300 stable, reste librairie 1807 ; aucun seuil touche, un flip complet exigerait le mot de Samuel). TXT-09 G1 tenue des deux cotes (jugee 9643 <= 12500, normalisee 6834 <= seuil 12000 ; froid de-DE 1 Mo style-juge total 1119 ms, lecture (a) prouvee de nouveau). PERF-09 OK 11390 < 21000 : stalls isoles absorbes (seg1 blocs 3/9/14 = 1613/2250/901 ms, seg3 blocs 3/11 = 1436/1359 ms contre ~10-40 ms, evenements exacts, layouts/rendus plats, sondes par pose normales) — signature d'episode machine errante, aucun maillon librairie, fermeture regle A tient, aucun plafond touche. Fragiles OK : UIA-11 jugee 523, UIA-20 jugee 793, TXT-16 jugee 1095, TXT-06 jugee 4886, TXT-08 jugee 22181, MAX-06 18856. Re-verification x5 = 3/5 sur 2e3bf39 (runs 173,174,175). Relance 4/5 par ce commit de documentation (workflow_dispatch et rerun refuses 403, PAT sans scope Actions ; code compile inchange, compteur keye sur 2e3bf39).
Journal 176 (run 48536885329, code juge 2e3bf39) : CI 176 : Crash = 0, Gel = 0, Lent = 0, Anomalie = 0, OK = 304, 100 % de reussite ; bilan fusionne 304 verdicts uniques (shards 74+79+76+75, 304 lignes OK, 0 doublon/manquant), filet Dispatcher 0, HORM-11 OK 210026. Comparatif vs 175 : tout stable. UIA-13 G1 tenue des deux cotes avec marge retrouvee (jugee 2189 <= plafond 3700, normalisee 3705 <= seuil 4300, facteur 0,59 — marge normalisee 595 ms contre 16 ms au 175 ; trio natif 332 stable, aucun seuil touche, un flip complet exigerait toujours le mot de Samuel). TXT-09 G1 tenue par la branche jugee (jugee 6973 <= plafond 12500 ; normalisee 12604 > seuil 12000 a facteur 0,55, runner lent shard-1 — la normalisation gonfle sur runner lent, la jugee fait foi). PERF-09 OK 6221 < 21000 : stalls isoles seg1 blocs 3 = 1555 ms et 9 = 2095 ms absorbes (autres blocs 9-35 ms, evenements exacts 1500/bloc, layouts/rendus plats 2/2, sondes par pose normales : texte-seul 14 ms/1000 poses) — meme signature d'episode machine errante, aucun maillon librairie, fermeture regle A tient, aucun plafond touche. Fragiles OK : UIA-11 jugee 470, UIA-20 jugee 487, TXT-16 jugee 758, TXT-06 jugee 3516, TXT-08 jugee 15948, MAX-06 21483. Re-verification x5 = 4/5 sur 2e3bf39 (runs 173,174,175,176). Relance 5/5 par ce commit de documentation (workflow_dispatch et rerun refuses 403, PAT sans scope Actions ; code compile inchange, compteur keye sur 2e3bf39).
- Journal 177 (code jugé 2e3bf39, nettoyage librairie) : 302/304 — re-vérification ×5 casse à 4/5. Bilan fusionné 304 verdicts uniques (74+79+76+75), filet Dispatcher 0, HORM-11 ✓ (191 093 ms). SEC-23 Lent (2 791 > plafond 2 000) : stall isolé de 2 172 ms dans le bloc image du presse-papiers (journaux 173-176 : 222-265 ms, bloc image ~30 ms) — signature d'épisode, aucun maillon librairie nommé. UIA-13 Lent (jugée 3 992 > plafond 3 700, normalisée 5 071 > seuil G1 4 300, facteur 0,79) : deuxième flip G1, branche du 157 consommée, aucun seuil touché sans le mot de Samuel ; excès concentré dans les pompes UIA (invoke pompe1 1 119 ms, filetIdentite 1 185 ms, lectures RuntimeId client 586/495 ms), trio natif stable (330 ms). Règle des 2 journaux : relance même code, compteur ×5 repart à zéro sur 2e3bf39 ; le journal 178 tranche épisode vs mécanisme — si UIA-13 flippe de nouveau, décision Samuel requise (optimisation du chemin Invoke prouvée par piège, ou recalibration mesurée du seuil G1).

- Journal 179 (code juge c21113a) : 303/304, MAX-06 Gel par stalls hote isoles prouves au piege PIEGE-MAX06 (blocs longs 56 632 / 39 069 / 18 770 / 53 020 ms a ratioCPU 0,00-0,01, blocs sains 34-37 ms, part des 2 blocs max 1,03 >= 0,70, GC gen2 0, notifications 10 000/10 000 exactes) ; SEC-23 OK (jugee 224 ms, piege sans exces, temoin natif rapide) et UIA-12 OK (jugee 1 142 ms, base par phase posee) ; UIA-13 OK des deux cotes G1. Relance pour le 2e journal (regle des 2 journaux) : MAX-06 OK au 180 = episode ferme sans correctif librairie ni plafond touche ; Gel repete = rouvrir avec les deux journaux et nommer le maillon d'attente avant tout correctif.

- Journal 180 (code juge c21113a, relance documentation e17dcef) : 304/304, MAX-06 OK (22 368 ms ; piege PIEGE-MAX06 : blocs longs 4 724 / 2 629 / 8 116 / 6 205 ms a ratioCPU 0,02-0,04, blocs sains 33-36 ms, mediane 252 ms, GC gen2 0, notifications 10 000/10 000 exactes) — 2e journal concordant, episode Gel du 179 ferme sans correctif librairie ni plafond touche ; SEC-23 OK (jugee 231 ms, piege sans exces) et UIA-12 OK (jugee 1 048 ms) — episodes fermes ; UIA-13 OK des deux cotes G1 (jugee 2 288 <= 3 700, normalisee 3 827 <= 4 300) ; filet Dispatcher 0, HORM-11 OK (155 183 ms). Preuve x5 de re-verification : 1/5 sur c21113a ; relance pour le 2e journal (181), code juge inchange.

- Journal 181 (code juge c21113a, relance documentation 0c1e5d7) : 304/304, bilan fusionne 304 verdicts (shards 74+79+76+75, 304 lignes OK, Non-OK 0), filet Dispatcher 0, HORM-11 OK (194 485 ms). Comparatif vs 180 : tout stable. MAX-06 OK (5 794 ms ; piege PIEGE-MAX06 : un seul bloc d'attente hote 5 174 ms a ratioCPU 0,05, blocs sains 55-91 ms, mediane 58 ms, GC gen2 0 — signature d'attente hote toujours bornee, amplitude en baisse 56 s (179) -> 8,1 s (180) -> 5,2 s (181), aucun Gel repete). SEC-23 OK (jugee 210 ms, piege sans exces, blocs juges 26/29/31/3/8 ms) et UIA-12 OK (jugee 1 021 ms, exces 71 ms, attente evenement variable 31 ms) — episodes fermes confirmes. UIA-13 OK des deux cotes G1 (jugee 2 927 <= 3 700, normalisee 2 869 <= 4 300, facteur 1,02 — marge normalisee 1 431 ms). TXT-09 G1 tenue par la branche jugee (jugee 7 686 <= 12 500 ; normalisee 13 020 > seuil 12 000 a facteur 0,59, runner lent shard-1 — la jugee fait foi). TXT-08 OK (jugee 23 265 ms) mais piege toujours indecis (librairie 6 070 us/ins ratio 0,16 vs natif 1 752 ratio 0,39, lib/nat 3,46) — source de l'attente librairie toujours ouverte, pas un bloqueur x5. Preuve x5 de re-verification : 2/5 sur c21113a ; relance pour le 3e journal (182), code juge inchange.
- Journal 182 (2026-12-10) : TXT-03 Lent 18509 ms (plafond 18000, normalisee 20074, facteur 0.92) ; serie 11 journaux precedents normalisee 11760-15649 ; code juge c21113a inchange ; regle des 2 journaux, relance 183 pour trancher episode vs mecanisme. Compteur re-verification x5 reparti a 0 sur c21113a.
- Journal 183 (code juge c21113a, relance documentation 4b7695e) : 304/304, re-verification x5 = 1/5 sur c21113a. TXT-03 OK : episode du 182 (Lent 18509, normalisee 20074) non reproduit, ferme regle des 2 journaux (mecanisme : stall hote isole, code juge inchange). Relance 184 pour le 2/5.

- Journal 189 (2026-12-10, code jugé 4ffc1ef) : 303/304, TXT-09 Lent (jugée 19 205 > plafond 12 500, normalisée 14 542 > seuil G1 12 000, facteur 1,32) — op ApplicationIdle native unique 7 015 ms (n=1, 64 % de la fenêtre), part librairie 0 ms (poseLibrairie 5 = poseDirecte 5, 5e réfutation), froid de-DE 1 Mo style-jugé rapide (total 1 146 ms, lecture (a) prouvée) ; signature stall natif isolé du Speller WPF, candidat épisode règle A. MAX-04 OK (premier affichage Auto restaurée, A1 fermé côté MAX-04), TXT-27 OK 499 ms (piège : blocs distribués rapides, aucun bloc dominant), MAX-06 OK (épisode fermé règle A). Relance règle A TXT-09 après journal 189 (code jugé 4ffc1ef inchangé, op ApplicationIdle native 7 015 ms, part librairie 0) par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur ×5 à 0 sur 4ffc1ef). TXT-09 propre au prochain journal = épisode fermé et 1/5 ; Lent répété même signature = décision Samuel (warm-up correcteur vs Lent OK justifié).
