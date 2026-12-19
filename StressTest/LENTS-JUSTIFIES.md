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

- Journal 190 (2026-12-10, code jugé 4ffc1ef) : 303/304, TXT-07 Lent (jugée 34 009 > plafond absolu 8 000 ; frappes 29 364 ms, blocs 3-5 ≈ 8 800 ms/100 insertions à CPU ≈ 150 ms, ratio pondéré 0,03 — le fil attend, il ne calcule pas ; layouts/rendus sync 0, GC négligeable ; témoin natif séquentiel 117 ms ; V2 régime établi rapide 172 ms/300, variantes sans effet) — TXT-09 FERMÉ règle A (jugée 8 911 ≤ 12 500, normalisée 9 832 ≤ 12 000, 2e journal propre sur 4ffc1ef), A1 tient (MAX-04 ✓, TXT-03 jugée 9 429, TXT-06 ✓, TXT-08 ✓, PERF-09 ✓, HORM-11 ✓), filet Dispatcher 0, aucune régression librairie. Analyse sources (cycle 190→191) : aucun appel bloquant librairie sur le chemin d'insertion (splice/compteurs incrémentaux, barre coalescée, UIA sous garde ListenerExists=False, spellcheck éteint) ; attente par changement armée par l'état de l'instance jugée (conteneur/TextStore long-lived), propriétaire non prouvé — hypothèse résiduelle n° 1 : notification TSF/TextStore native (aucun levier librairie), amplificateur hôte pour le facteur ~10× vs la miniature des journaux 187-189 (~9 ms/insertion). Épisode classé, candidat règle A. Relance règle A TXT-07 après journal 190 (code jugé 4ffc1ef inchangé) par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur ×5 à 0 sur 4ffc1ef). TXT-07 propre au prochain journal = épisode fermé et 1/5 ; Lent répété même signature = piège discriminant V3 prêt (témoins entrelacés pendant l'épisode + compteurs de segments + échantillonneur du fil UI, seuils pré-enregistrés, dossier proactivity txt07-piege-discriminant-2026-12-10).

Journal 191 (2026-12-10) : CI 191 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 0 · OK = 303 · 99,7 % de réussite (code jugé 4ffc1efe2cf5e3beb45ffd0dee492e7f534433b6, run 48590741764, journal commit e4272a440c53 [skip ci], fusion 304 verdicts uniques recomptée par script, filet Dispatcher 0). TXT-07 FERMÉ règle A : jugée 3 237 ≤ plafond 8 000, frappes 362 ms (seuil pré-enregistré ≤ 5 500 tenu, ratio pondéré 1,47, blocs ratio<0,5 = 0/5, verdict du piège épisode149FerméA=True) — 2e journal propre après l'épisode du 190, piège V3 non déclenché, reste en réserve. A1 tient : MAX-04 ✓ (raffinement prouvé), TXT-03 ✓ jugée 13 483 (normalisée 15 126), TXT-06 ✓, TXT-08 ✓, TXT-09 ✓, PERF-09 ✓, TXT-16 ✓ jugée 1 019, HORM-11 ✓ 206 390 — aucune régression librairie. UIA-13 ⚠ LENT seul échec, flip G1 complet : jugée 5 109 > plafond 3 700, normalisée 4 706 > seuil 4 300 (facteur 1,09). Mécanisme nommé au niveau bloc (piège PIEGE-UIA13, série 187-191) : inflation concentrée dans les allers-retours client UIA COM — filetIdentite 1 805 (lectures RuntimeId client 1 152 + 490, maxima de série), INVOKE handler 517 ms (enregistrement client AddAutomationPropertyChangedEventHandler, contre 4-6 ms aux journaux 187-190) et pompe1 977 ; le travail calculé librairie reste aux écarts habituels (enumeration −9, findFirst +67/+60, marchePeers 0/0, ISENABLED 137/160) et le témoin natif est stable dans le même processus (trioNatif 397, invokeDelayNatif 348, handler natif 0). Même signature que le flip du 177, fermé épisode au 178. Candidat règle A. Honnêtement : 3e événement de variance des pompes client (177 flip, 190 jugée 4 575 sauvée par la normalisée, 191 flip complet) — la marge de la garde G1 est mince ; si le 192 flippe de nouveau, plus de relance : piège discriminant Invoke + décision de Samuel (optimisation prouvée par piège / recalibration mesurée / Lent OK par coût dominant mesuré), aucun seuil touché sans son mot. Relance règle A UIA-13 après journal 191 (code jugé 4ffc1ef inchangé) par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur ×5 à 0 sur 4ffc1ef). UIA-13 propre au prochain journal = épisode fermé et 1/5.

Journal 192 (2026-12-10) : CI 192 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 0 · OK = 303 · 99,7 % de réussite (code jugé 4ffc1efe2cf5e3beb45ffd0dee492e7f534433b6, run 48594106266, journal commit ad53770252335843de370737d1fd49c3e8e76ad6 [skip ci], bilan fusionné 304 verdicts uniques, shards 74/79/76/75, facteurs 1,40 / 0,90 / 0,71 / 1,36, filet Dispatcher 0). UIA-13 ⚠ LENT seul échec, flip G1 complet de justesse : jugée 4 022 > plafond 3 700 (+322), normalisée 4 485 > seuil 4 300 (+185), facteur 0,90 (shard-2). Mécanisme nommé au niveau bloc (piège PIEGE-UIA13) : filetIdentite 1 426 (lectures RuntimeId client 727 + 603, lectures fournisseur 0/0), invokeDelay 1 395 (handler 5, invoke 0, pompe1 1 119, delay 250, pompe2 18), trioNatif 376, ecartFindFirst 76, ecartFindFirstChaud 110, ecartEnumeration +20, marchePeers 0, ISENABLED froid 167 / chaud 172, totalLibrairie 3 992, resteLibrairie 2 356. Vs 191 : le stall handler 517 a disparu (5), runtimeClientAvant 1 152 → 727 ; pompe1 reste le gros bloc (1 119 contre 63 natif). Les compteurs fournisseur restent centraux : aucun maillon librairie, pas une régression — mais 2e flip G1 consécutif (177, 191, 192 : 3 flips complets sur 20 journaux ≈ 15 %, soit ~44 % de chances que UIA-13 seul laisse passer 5 journaux consécutifs) : la règle A est épuisée, la fragilité de la garde est structurelle. Adjacents verts, aucune régression : MAX-04 ✓, TXT-03 ✓ jugée 11 838 (normalisée 8 735), TXT-07 ✓ jugée 7 440, TXT-09 ✓ jugée 10 609, UIA-11 ✓ jugée 735, UIA-20 ✓ jugée 1 144, PERF-09 ✓, HORM-11 ✓ 183 225, TXT-06/TXT-08/TXT-16 ✓. Branche pré-enregistrée au journal 191 déclenchée (« si le 192 flippe de nouveau, plus de relance : piège discriminant Invoke + décision de Samuel ») : push 193 = piège discriminant pompe1 PIEGE-UIA13-POMPE1 (harnais seul, journal-seul, temps exclu avec le témoin ; (a) retrait par code sans Invoke, (b) Invoke sans le gros ComboBox 5 000, (c) Invoke sans handler client ; seuils pré-enregistrés journalisés avant les mesures ; aucun plafond, seuil ni assertion touché). Décision de Samuel reposée : 1) piège pompe1 en cours (push 193, il conclura au journal 193) ; 2) garde de segment fournisseur + seuil recalibré (option 2c, recommandée si le piège confirme le coût client) ; 3) Lent OK justifié (exige sa définition de la porte 100 %). Sans réponse : aucun seuil ne bouge, la boucle continue sur le code du piège. Compteur ×5 repart à zéro sur le code du push 193 (harnais changé, nouveau code jugé).

- Journal 194 (2026-12-10, code jugé b1f7484) : 303/304, MAX-06 Lent (79 158 > plafond absolu 68 000 ; piège PIEGE-MAX06 : médiane bloc 122 ms, bloc 7 mur 68 869 cpu 515 ratioCPU 0,01, bloc 9 mur 6 268 ratio 0,04, deux blocs max 75 137, part excès 6,75, notifications 10 000/10 000, GC2=0 — stall hôte isolé prouvé au bloc, aucun maillon librairie, candidat épisode règle A ; précédent 188 même signature fermé au 189). UIA-13 ✓ OK jugée 3 313 < 3 700 (L2 prouvé : ISENABLED froid 2 / chaud 1 contre 159/215 au 193, pompe1 520 contre 1 077, verdicts 5 000/5 000, VAL-65 ✓ ; normalisée 5 097 > seuil 4 300 facteur 0,65 — tenue par la jugée G1, marge mince, 2e journal concordant requis ; pièges (d) pompe1d=42 (e) pompe1e=11 : coût restant = Invoke + sous-arbre focalisé ensemble). Relance règle A après journal 194 (code jugé b1f7484 inchangé) par ce commit de documentation (workflow_dispatch et rerun refusés 403 aux cycles précédents, PAT sans scope Actions ; code compilé inchangé, compteur ×5 à 0 sur b1f7484). Journal 195 propre (MAX-06 OK + UIA-13 OK) = épisode MAX-06 fermé, UIA-13 2 journaux concordants post-L2, et Preuve ×5 1/5 ; MAX-06 Lent répété même signature bloc = décision Samuel (garde de segment mesurée vs Lent OK justifié) ; UIA-13 flip répété = L1 différé soumis à Samuel (changements observables nommés avant push).

- Journal 196 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48608300190) : 304/304 — Preuve ×5 1/5 sur le code du push 196 (L1 UIA-13). Relance preuve ×5 2/5 après journal 196 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 5b200ce, compte 1/5, runs=196). Journal 197 propre (304/304, filet Dispatcher 0) = Preuve ×5 2/5 ; tout journal non-304/304 = correctif selon les règles de boucle et compteur repart à zéro sur le nouveau code.

- Journal 197 (2026-12-10) : CI 197 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 1 · OK = 303 · 99,7 % de réussite (code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48611001229, journal commit 2dbfab3762fbca54791f09859b8028b72ee9c61c [skip ci], bilan fusionné 304 verdicts uniques, shards 74/79/76/75, filet Dispatcher 0). TXT-05 ⚠ ANOMALIE seul écart vs 196 (304/304) : rafale 5000 FindNext 13 434 ms > borne parité max(5 000, E1 4 420 ×3) = 13 260 (+174) — mécanisme nommé au niveau bloc : la librairie est plus rapide qu'au 196 (rafale 19 956 → 13 434, 2,69 ms/appel) ; le témoin E1 (Select brut sans focus) s'est effondré (10 540 → 4 420) en échantillonnant une fenêtre pré-formatée par la rafale (blocs E1 1-3 = 113/118/121 ms sur caret déjà formaté contre blocs rafale 6-10 = 2 240-2 263 ms avec focus+scroll) ; le témoin like-for-like E3 (FindNext natif focus+pompe) = 8 511 ms (3,40 ms/appel) reste plus lent par appel que la librairie ; blocs coûteux librairie 2 240-2 263 ≈ E3 2 267-2 309 ≈ F3 2 262-2 286, blocs bon marché 104-122 ≈ E1 113-121 — parité native bloc par bloc prouvée, aucun levier librairie (coût = Select natif au-delà de la frontière formatée), borne E1×3 fragile quand le mélange bon marché/coûteux échantillonné par E1 diffère de celui de la rafale (défaut de mesure, pas régression). Adjacents verts : UIA-13 ✓ jugée 2 398 (normalisée 4 203 vs seuil 4 300, facteur 0,57), UIA-11/UIA-20/VAL-65/FUZZ-03 (0 faute)/MAX-06/TXT-16/TXT-06/HORM-11/TXT-08 ✓, filet Dispatcher 0, diff verdicts 196→197 = TXT-05 seul. Preuve ×5 : série brisée, compteur remis à zéro sur 5b200ce. Relance règle A TXT-05 après journal 197 (code jugé 5b200ce inchangé) par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché). Journal 198 : TXT-05 propre = épisode borne-collapse fermé règle A et Preuve ×5 1/5 ; flip répété même signature = correctif de mesure (témoin E3) soumis à Samuel, aucun levier librairie. Décision mesure en préparation en réserve (paquet txt05-borne-mesure-2026-12-10), aucun push de ce correctif sans son mot.

- Journal 198 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48614602030) : 304/304 — Preuve ×5 1/5 sur 5b200ce. TXT-05 ✓ OK : rafale 20 560 ms (4,11/appel), E1 11 062 (4,42), E3 11 176 (4,47), borne 33 186, parité prouvée — épisode effondrement-E1 du journal 197 fermé règle A (flip prouvé au bloc au 197 + journal propre au 198, code inchangé). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75), filet Dispatcher 0, HORM-11 ✓ OK 184 959 ms. Relance preuve ×5 2/5 après journal 198 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 5b200ce, compte 1/5, runs=198). Journal 199 propre (304/304, filet Dispatcher 0) = Preuve ×5 2/5 ; tout journal non-304/304 = correctif selon les règles de boucle et compteur repart à zéro sur le nouveau code.

- Journal 199 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48617556060) : 304/304 — Preuve ×5 2/5 sur 5b200ce. CI 199 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite. Bilan fusionné 304 verdicts uniques (shards 74+79+76+75), filet Dispatcher 0, HORM-11 ✓ OK 190 885 ms, journal commit 919999d789451d0c4c8e1228fb9cb4b01e989306 [skip ci]. Relance preuve ×5 3/5 après journal 199 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 5b200ce, compte 2/5, runs=198,199). Journal 200 propre (304/304, filet Dispatcher 0) = Preuve ×5 3/5 ; tout journal non-304/304 = correctif selon les règles de boucle et compteur repart à zéro sur le nouveau code.

- Journal 200 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48620689825) : 304/304 — Preuve ×5 3/5 sur 5b200ce. CI 200 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite. Bilan fusionné 304 verdicts uniques (shards 74+79+76+75, même ensemble d'ID qu'au journal 199, 0 doublon/manquant), filet Dispatcher 0 (0 constat Crash/Gel/Anomalie et 0 lent aux 4 shards), HORM-11 ✓ OK 186 663 ms, journal commit 76414e357994227112ad083c04ab8d0ab9a2a1b2 [skip ci]. TXT-05 ✓ OK en régime coûteux des deux côtés : rafale 21 888 ms (4,38/appel), E1 10 471 (4,19), E3 10 607 (4,24), borne 31 413, parité prouvée — la fragilité E1 nommée au journal 197 reste ouverte (décision mesure E3×3 en attente du mot de Samuel, aucun push de ce correctif sans son mot). UIA-13 ✓ OK : jugée 2 890 vs plafond 3 700, normalisée 3 974 vs seuil 4 300 (facteur 0,73), marge normalisée 326 ms. Relance preuve ×5 4/5 après journal 200 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 5b200ce, compte 3/5, runs=198,199,200). Journal 201 propre (304/304, filet Dispatcher 0) = Preuve ×5 4/5 ; tout journal non-304/304 = correctif selon les règles de boucle et compteur repart à zéro sur le nouveau code.

- Journal 201 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48622859394) : 304/304 — Preuve ×5 4/5 sur 5b200ce. CI 201 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite. Bilan fusionné 304 verdicts uniques (shards 74+79+76+75, même ensemble d'ID qu'au journal 200, 0 doublon/manquant), filet Dispatcher 0 (0 constat Crash/Gel/Anomalie et 0 lent aux 4 shards), HORM-11 ✓ OK 190 114 ms, journal commit e912ee3731a5b9124f6f98fa7bc9285b14c0bd9a [skip ci]. TXT-05 ✓ OK : rafale 21 032 ms (4,21/appel), E1 90 300 (36,12), E3 11 478 (4,59), borne 270 900, parité prouvée — le bloc se finit sur la borne E1 actuelle (décision Samuel 2026-12-10) et le correctif de mesure E3×3 reste en réserve, à pousser seulement après le 5/5. UIA-13 ✓ OK : jugée 2 914 vs plafond 3 700, normalisée 3 450 vs seuil 4 300 (facteur 0,84). Relance preuve ×5 5/5 après journal 201 par ce commit de documentation (workflow_dispatch refusé 403 et rerun refusé 403 à cette tentative, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 5b200ce, compte 4/5, runs=198,199,200,201). Journal 202 propre (304/304, filet Dispatcher 0) = Preuve ×5 5/5, porte 100 % complète (E3×3 seulement ensuite, décision Samuel) ; tout journal non-304/304 = correctif selon les règles de boucle et compteur repart à zéro sur le nouveau code.

- Journal 202 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48625720886) : 302/304 — Preuve ×5 cassée à 4/5 (runs 198-201 propres), compteur remis à zéro sur 5b200ce. CI 202 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 1 · OK = 302 · 99,3 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75), filet Dispatcher 0, aucun Crash/Gel, HORM-11 ✓ OK 46 605 ms, journal commit 38c010995f871e6236be0075c86bd2a65d8e0f62 [skip ci]. PERF-09 Lent : segment texte 4 447 ms > plafond de segment 4 000 (total 8 260 < plafond absolu 21 000) — mécanisme au niveau bloc : 18 blocs sains 26-80 ms, deux stalls isolés bloc 11 = 1 539 ms et bloc 19 = 2 057 ms, compteurs identiques aux blocs sains (layouts 1, rendus 1, événements 500, dGC0=1) ; sans les deux stalls le segment vaut ~851 ms (série 196-201 : 741/655/887/2 784/2 741/2 867, un stall ~2 s par journal aux 199-201) ; sondes après segment : texte-seul 0,042 ms/pose sync — aucun maillon librairie, épisode stalls hôte isolés, candidat règle A (règle des 2 journaux PERF-09). TXT-05 Anomalie : rafale 13 035 ms (2,61/appel) > borne E1×3 = 12 333 (E1 4 111, 1,64/appel) de +702 — signature effondrement E1 (même mécanisme qu'au journal 197) : témoin like-for-like E3 FindNext = 8 218 ms (3,29/appel), ratio rafale/E3 par appel = 0,79 (librairie plus rapide que le natif like-for-like), borne E3×3 rétroactive = 24 654, marge large ; blocs rafale coûteux 2 270-2 359 ≈ E3 2 314-2 334 — aucun levier librairie, défaut de mesure E1 ; premier flip E1 de ce bloc (198-201 propres), un seul flip = règle A normale. UIA-13 ✓ OK jugée 2 884 (normalisée 3 040, seuil 4 300, facteur 0,95). Aucune régression librairie. Relance règle A PERF-09/TXT-05 après journal 202 (code jugé 5b200ce inchangé) par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 à 0 sur 5b200ce). Branches pré-enregistrées : journal 203 propre (304/304, filet Dispatcher 0) = PERF-09 épisode fermé règle A (2 journaux concordants : stall prouvé au bloc au 202 + journal propre au 203) + TXT-05 épisode effondrement-E1 fermé règle A, et Preuve ×5 1/5 sur 5b200ce ; PERF-09 Lent répété au 203 avec stalls isolés au bloc = 3e journal requis ou décision Samuel (garde de segment mesurée vs Lent OK justifié par coût dominant mesuré), aucun plafond touché sans son mot ; TXT-05 flip répété au 203 avec signature effondrement E1 (anomalie + ratio rafale/E3 ≤ 1,0) = deux flips de suite : la surveillance rapporte à Samuel pour décision (avancer le push E3×3 préparé en réserve, ou continuer la règle A), aucun push E3 sans son mot (le push E3×3 reste réservé après un 5/5, décision Samuel 2026-12-10 14:03 EST) ; tout autre échec = règle de boucle normale, mécanisme d'abord.

- Journal 203 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48628810653) : 304/304 — Preuve ×5 1/5 sur 5b200ce. CI 203 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite. Bilan fusionné 304 verdicts uniques (shards 74+79+76+75), filet Dispatcher 0, HORM-11 ✓ OK 279 465 ms, journal commit 7db8a8fceefde70158a10e411dba4abe44d854c4 [skip ci]. PERF-09 ✓ OK 3 630 ms : segment texte (seg3) propre — blocs uniformes 14-19 ms (bloc 19 = 107 ms), aucun stall dans le segment qui avait échoué au 202 ; un stall isolé absorbé en seg1 bloc 3 (sync 1 715 ms contre ~18 ms, layouts/rendus plats 2/2, événements exacts 1 500/bloc) — signature d'épisode machine errante, aucun maillon librairie : épisode PERF-09 du journal 202 fermé règle A (stall prouvé au bloc au 202 + journal propre au 203, code inchangé). TXT-05 ✓ OK : rafale 20 331 ms (4,07/appel), E1 10 850 (4,34), E3 11 111 (4,44), borne 32 550, parité prouvée — épisode effondrement-E1 du journal 202 fermé règle A ; le correctif de mesure E3×3 reste en réserve, à pousser seulement après le 5/5 (décision Samuel 2026-12-10 14:03 EST). UIA-13 ✓ OK : jugée 3 575 vs plafond 3 700 (marge 125 ms, mince côté jugée), normalisée 2 472 vs seuil 4 300 (facteur 1,45) — G1 tenue des deux côtés, aucun seuil touché. Relance preuve ×5 2/5 après journal 203 par ce commit de documentation (workflow_dispatch refusé 403 et rerun refusé 403 à cette tentative, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 5b200ce, compte 1/5, runs=203). Journal 204 propre (304/304, filet Dispatcher 0) = Preuve ×5 2/5 ; tout journal non-304/304 = mécanisme d'abord (règle A si stalls isolés prouvés au bloc / flip E1 avec signature ; deux flips E1 de suite = rapport décision Samuel, aucun push E3×3 sans son mot), compteur repart à zéro sur le nouveau code.

- Journal 204 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48631903933) : 303/304 — Preuve ×5 cassée à 1/5 (journal 203 propre), compteur remis à zéro sur 5b200ce. CI 204 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 1 · OK = 303 · 99,7 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75), filet Dispatcher 0, aucun Crash/Gel, HORM-11 ✓ OK 59 725 ms, journal commit f1f57477775bc27a798ebf7b45eebd9e9c0b99f5 [skip ci]. TXT-05 Anomalie : rafale 12 306 ms (2,46/appel) > borne E1×3 = 10 686 (E1 3 562, 1,42/appel) de +1 620 — signature effondrement E1 prouvée au bloc : E1 blocs 115/122/134/900/2 284 (3 blocs bon marché pré-frontière, appels>1ms 0/0/0 puis 176 puis 500), témoin like-for-like E3 FindNext = 7 965 ms (3,19/appel), ratio rafale/E3 par appel = 0,77 (librairie plus rapide que le natif like-for-like), borne E3×3 rétroactive = 23 895, marge 48,5 % ; rafale blocs 114/115/121/114/416 puis 2 310/2 262/2 294/2 293/2 268 ≈ E3 blocs coûteux 2 303/2 323/2 359 — aucun maillon librairie, défaut de mesure E1, parité native documentée ; flip E1 isolé (203 propre), ratio ≤ 1,0 = relance règle A normale selon la branche pré-enregistrée au journal 203. PERF-09 ✓ OK 3 955 ms. UIA-13 ✓ OK : jugée 2 359 vs plafond 3 700, normalisée 3 792 vs seuil 4 300 (facteur 0,62). Aucune régression librairie. Relance règle A TXT-05 après journal 204 (code jugé 5b200ce inchangé) par ce commit de documentation (workflow_dispatch refusé 403 et rerun refusé 403 à cette tentative, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 à 0 sur 5b200ce). Branches pré-enregistrées : journal 205 propre (304/304, filet Dispatcher 0) = épisode TXT-05 du journal 204 fermé règle A (flip E1 isolé prouvé au bloc au 204 + journal propre au 205, code inchangé) et Preuve ×5 1/5 sur 5b200ce ; TXT-05 flip E1 répété au 205 avec signature (anomalie + ratio rafale/E3 par appel ≤ 1,0) = deux flips de suite : rapport décision à Samuel, aucun push E3×3 sans son mot (le patch E3×3 préparé en réserve reste en réserve, réservé après un 5/5, décision Samuel 2026-12-10 14:03 EST) ; tout autre échec = règle de boucle normale, mécanisme d'abord.
- Journal 205 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48635202866) : 304/304 — Preuve ×5 1/5 sur 5b200ce (runs=205). CI 205 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75), filet Dispatcher 0 (0 constat sur les 4 shards), aucun Crash/Gel, HORM-11 ✓ OK 219 954 ms, journal commit d8cddfed816bd0b8f65e55b6c14a619a10c056de [skip ci]. TXT-05 ✓ OK : rafale 21 776 ms (4,36/appel), témoin E1 Select brut 10 179 ms (4,07/appel, blocs 1 048/2 278/2 279/2 298/2 271 — régime coûteux, aucun effondrement), E3 FindNext 10 206 ms (4,08/appel), borne parité 30 537, parité prouvée — épisode effondrement-E1 du journal 204 fermé règle A (flip isolé prouvé au bloc au 204 + journal propre au 205, code inchangé) ; le correctif de mesure E3×3 reste en réserve, à pousser seulement après le 5/5 (décision Samuel 2026-12-10 14:03 EST). UIA-13 ✓ OK : jugée 3 539 vs plafond 3 700 (marge 161 ms, mince côté jugée), normalisée 2 724 vs seuil 4 300 (facteur 1,30) — G1 tenue des deux côtés, aucun seuil touché, vigilance nommée. PERF-09 ✓ OK 6 541 ms. Aucune régression librairie. Relance preuve ×5 2/5 après journal 205 par ce commit de documentation (workflow_dispatch refusé 403 et rerun refusé 403 à cette tentative, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 keyé sur le code jugé 5b200ce, compte 1/5, runs=205). Branches pré-enregistrées : journal 206 propre (304/304, filet Dispatcher 0) = Preuve ×5 2/5 ; tout journal non-304/304 = mécanisme d'abord (règle A si flip E1 avec signature ou stalls isolés prouvés au bloc ; deux flips E1 de suite = rapport décision à Samuel, aucun push E3×3 sans son mot), compteur repart à zéro sur le nouveau code ; à 5/5, séquence Samuel 2026-12-10 14:03 EST : push E3×3, journal de vérification vert, puis merge.
- Journal 206 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48637920013) : 303/304 — Preuve ×5 cassée à 1/5 (journal 205 propre), compteur remis à zéro sur le même code jugé 5b200ce (règle A sans nouveau code). CI 206 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 0 · OK = 303 · 99,7 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75 ; OK 73+79+76+75), filet Dispatcher 0, HORM-11 ✓ OK 205 975 ms, journal commit 56f7aa57d545f97feff07cc709e0cc8fb6077340 [skip ci]. Seul échec : TXT-09 Lent, jugée 17 340 ms vs plafond absolu 12 500, normalisée 14 631 vs seuil normalisé 12 000, facteur 1,19 (G1 échoue des deux côtés). Mécanisme prouvé au bloc/op (règle A, stall isolé, aucun maillon librairie) : segment SpellCheck 1 Mo = 10 434 ms (205 : 4 214, 204 : 1 800) ; poseSync mur 2 130 ms pour CPU pose 93 ms, 0 layout/0 rendu ; attente 8 299 ms, echeanceTimer 1 000 ms (timer à l'heure, réfute un retard thread-pool), reprise 7 299 ms, CPU attente+pompe 1 250 ms ratio 15 % (réfute un balayage natif CPU : seuils pré-enregistrés exigent ratio≥70 % et CPU≥2 000) ; ops Dispatcher 8 059 ms dont UNE op ApplicationIdle de 7 415 ms (série 198-205 : 976/0/1 088/869/1 068/1 024/1 123/2 540) — mur≫CPU sur pose ET attente = stall hôte isolé pendant l'op native. Maillons : scénario SpellCheckEnabled=true → OnSpellCheckChanged → SpellCheck.SetIsEnabled(_innerBox,true), seul appel librairie synchrone ; témoin natif poseSync 5 ms, réactivation chaude 8 ms, froid de-DE 1 Mo du même journal total 1 009 ms reprise 3 ms (lecture (a) prouvée) — part librairie ~0, aucun correctif librairie possible ni requis. Adjacents verts : TXT-05 ✓ (rafale 21 080, 4,22/appel ; E1 9 757, 3,90 ; E3 11 360, 4,54 ; borne 29 271, parité prouvée), UIA-13 ✓ jugée 3 501/3 700 normalisée 4 097/4 300, TXT-06/TXT-08/TXT-16/PERF-09 ✓. Aucune régression. Relance règle A TXT-09 après journal 206 (code jugé 5b200ce inchangé) par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token » et rerun du run 48637920013 refusé 403 même message à cette tentative, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 à 0 sur 5b200ce). Branches pré-enregistrées : journal 207 propre (304/304, filet Dispatcher 0) = épisode TXT-09 du journal 206 fermé règle A (stall prouvé au bloc au 206 + journal propre au 207, code inchangé) et Preuve ×5 1/5 sur 5b200ce ; TXT-09 Lent au 207 avec signature CPU native (reprise+pompe≥3 000, ratio≥70 %, CPU≥2 000) = branche (b) pré-enregistrée, rapport décision à Samuel (warm-up correcteur ou Lent justifié), aucun plafond touché sans son mot ; TXT-09 Lent au 207 avec signature stall répétée = rapport avec série complète, aucun plafond touché ; tout autre échec = règle de boucle normale, mécanisme d'abord ; le patch E3×3 reste en réserve, à pousser seulement après un 5/5 (décision Samuel 2026-12-10 14:03 EST).
- Journal 207 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48641345292) : 303/304 — compteur Preuve ×5 à 0 sur 5b200ce (207 non-304/304). CI 207 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 0 · OK = 303 · 99,7 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75), filet Dispatcher 0, HORM-11 ✓ OK 191 239 ms, journal commit 16b2231c107aa5e6762c330f962f888ef276e378 [skip ci], fichier StressTest/journaux/stress-journal-20261210-204222.txt. Seul échec : MAX-06 Lent 71 843 ms (plafond absolu 68 000). Mécanisme prouvé au bloc par le piège PIEGE-MAX06 (seuils pré-enregistrés : blocSainMediane<=6800, episodeIsole=part2BlocsMax>=0.70 de l'excès ET ratioCPU<0.50, coutReelUniforme=mediane>6800 ET ratioCPU>=0.80, gcDominant=dGen2>=1 ou dAllocMio>50 avec ratioCPU>=0.80) : blocs 207 : 1 mur=6164 cpu=234 ratio0.04 ; 2 mur=57 cpu=62 ; 3 mur=4241 cpu=125 ratio0.03 ; 4 mur=54 ; 5 mur=2117 cpu=93 ratio0.04 ; 6 mur=54 ; 7 mur=55 ; 8 mur=53 ; 9 mur=76 ; 10 mur=58901 cpu=453 ratio0.01 ; synthèse : totalBlocs=71772 medianeBloc=66 deuxBlocsMax=65065 exces=3772 ; dGen2=0 partout, dAllocMio=7 constant par bloc ; notifications source 10000/10000 exactes, événements Slider/Rating/Numeric/TextChanged ×10000 chacun. Médiane 66 ms << 6800 = coût réel sain ; l'excès vient de stalls isolés à CPU quasi nul = épisode machine, aucun maillon librairie, aucun GC dominant. Au journal 206, MAX-06 était ✓ OK 13 801 ms (médiane 99). TXT-09 fermé règle A au 207 : ✓ OK, jugée 7 643 vs plafond 12 500, normalisée 7 115 vs seuil 12 000 (stall prouvé au bloc au 206 + TXT-09 propre au 207, code inchangé). Relance règle A MAX-06 après journal 207 (code jugé 5b200ce inchangé) par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token » et rerun du run 48641345292 refusé 403 même message à cette tentative, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 à 0 sur 5b200ce). Branches pré-enregistrées : journal 208 propre (304/304, filet Dispatcher 0) = épisode MAX-06 du 207 fermé règle A (stalls isolés prouvés au bloc au 207 : médiane 66 ms, bloc 10 mur 58901/cpu 453 ratio 0,01, dGen2=0 + journal propre au 208, code inchangé) et Preuve ×5 1/5 sur 5b200ce ; enchaîner les relances ×5 ; MAX-06 Lent au 208 avec médiane saine et stalls isolés CPU~0 répétés = deuxième épisode consécutif, la règle des 2 journaux ne ferme pas : rapporter à Samuel avec mécanisme nommé (fréquence d'épisodes machine sur ce scénario), aucun plafond touché, aucune relance automatique supplémentaire sans son mot ; MAX-06 Lent au 208 avec médiane > 6800 et ratioCPU >= 0,80 (coût réel uniforme) ou GC dominant = maillon librairie/harnais à nommer par les compteurs avant tout correctif, compteur ×5 à zéro ; tout autre échec au 208 = mécanisme d'abord (règle A seulement si stalls isolés prouvés au bloc / signature pré-enregistrée), compteur repart à zéro ; le patch E3×3 reste en réserve, à pousser seulement après un 5/5 (décision Samuel 2026-12-10 14:03 EST).
- Journal 208 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48644196639) : 304/304 — Preuve ×5 1/5 sur 5b200ce (runs=208). CI 208 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75, 304 lignes « ✓ OK », 0 ⚠, 0 ✗), filet Dispatcher 0, aucun Crash/Gel/Lent/Anomalie, HORM-11 ✓ OK 168 420 ms, journal commit 264bcd45d5f877c2ebf1411c54c1ac4fce8adb19 [skip ci], fichier StressTest/journaux/stress-journal-20261210-205636.txt. MAX-06 ✓ OK 23 583 ms (plafond 68 000 ; médiane bloc 707 ms, blocs 1/2/8/10 à ratioCPU 0,07/0,04/0,03/0,04 = stalls machine résiduels sous le plafond, notifications 10000/10000) — épisode du 207 fermé règle A (207 : 71 843 ms, médiane 66 ms, bloc 10 mur=58901 cpu=453 ratio=0,01, partExcesDeuxMax=17,21 : épisode isolé prouvé au bloc + journal propre au 208, code inchangé). TXT-09 ✓ OK jugée 8 725 vs plafond 12 500, normalisée 10 317 vs seuil 12 000. TXT-05 ✓ OK rafale 22 263 (4,45/appel), E1 10 600 (4,24), E3 10 494 (4,20), borne 31 800, parité prouvée. UIA-13 ✓ OK jugée 3 664 vs plafond 3 700, normalisée 2 741 vs seuil 4 300. UIA-11 ✓ 898, UIA-20 ✓ 715. Aucune régression librairie. Relance Preuve ×5 (2/5) après journal 208 par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token » et rerun du run 48644196639 refusé 403 même message à cette tentative, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 keyé sur le code jugé 5b200ce, compte 1/5, runs=208). Branches pré-enregistrées : journal 209 propre (304/304, filet Dispatcher 0) = Preuve ×5 2/5 sur 5b200ce, enchaîner la relance 3/5 ; tout journal non-304/304 = mécanisme d'abord selon les règles de boucle (règle A seulement si stalls isolés prouvés au bloc / signature pré-enregistrée), compteur repart à zéro sur le nouveau code ; à 5/5, séquence Samuel 2026-12-10 14:03 EST : push E3×3, journal de vérification vert, puis merge ; le patch E3×3 reste en réserve, à pousser seulement après un 5/5.
- Journal 209 (2026-12-10, code jugé 5b200cee8ef4d4b0e6cf0535bb0827df5eb36bcd, run 48647073153) : 304/304 — Preuve ×5 2/5 sur 5b200ce (runs=208,209). CI 209 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts (shards 74+79+76+75, 304 lignes « ✓ OK », 0 ⚠, 0 ✗, Non-OK (0)), filet Dispatcher 0 (0 constat Crash/Gel/Anomalie aux 4 shards, 0 lent), HORM-11 ✓ OK 176 536 ms, journal commit c6cbfa530eb0380cb1c95019484741b1872c3cea [skip ci], fichier StressTest/journaux/stress-journal-20261210-211237.txt. Comparatif vs 208 : tout stable (OK 304→304, échecs 0→0, taux 100 %→100 %), aucune régression, même code jugé. MAX-06 ✓ OK 24 870 ms (plafond 68 000 ; médiane bloc 78 ms, blocs 5/6/7/9 mur=6685/8047/5629/4067 cpu=187/375/140/156 ratioCPU 0,03/0,05/0,02/0,04 = stalls machine bornés sous le plafond, exces=0, notifications 10000/10000) — l'épisode du 207 reste fermé règle A, deuxième journal concordant après le 208. TXT-09 ✓ OK jugée 8 435 vs plafond 12 500, normalisée 10 330 vs seuil 12 000. TXT-05 ✓ OK rafale 20 944 (4,19/appel), E1 11 416 (4,57), E3 10 946 (4,38), borne 34 248, parité prouvée (régime coûteux des deux côtés, aucun effondrement E1). UIA-13 ✓ OK jugée 2 900 vs plafond 3 700, normalisée 3 936 vs seuil 4 300 (marges retrouvées des deux côtés). UIA-11 ✓ jugée 621, UIA-20 ✓ jugée 592, TXT-16 ✓ jugée 1 595, TXT-06 ✓ jugée 3 307, PERF-09 ✓ 4 426, FUZZ-03 ✓, VAL-65 ✓. Aucune régression librairie. Relance Preuve ×5 (3/5) après journal 209 par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token » et rerun du run 48647073153 refusé 403 même message à cette tentative, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 keyé sur le code jugé 5b200ce, compte 2/5, runs=208,209). Branches pré-enregistrées : journal 210 propre (304/304, filet Dispatcher 0) = Preuve ×5 3/5 sur 5b200ce, enchaîner la relance 4/5 ; tout journal non-304/304 = mécanisme d'abord selon les règles de boucle (règle A seulement si stalls isolés prouvés au bloc / signature pré-enregistrée), compteur repart à zéro sur le nouveau code ; à 5/5, séquence Samuel 2026-12-10 14:03 EST : verdict + journal du 5e run joint, push E3×3, journal de vérification vert, puis merge ; le patch E3×3 reste en réserve, à pousser seulement après un 5/5.

- Journal 211 (code jugé 0f2247b) : 304/304 — Preuve ×5 3/5 en continuité décidée par Samuel (runs 208, 209, 211 comptent ; journal 210 = épisode machine « fenêtre lente soutenue » sans reset). E3×3 vérifiée : rafale 20 178 ms, E3 10 766, borne 32 298, parité prouvée. Relance Preuve ×5 (4/5) après journal 211 par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token » et rerun du run 48653108082 refusé 403 même message à cette tentative, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 keyé sur le code jugé 0f2247b, compte 3/5, runs=208,209,211). Branches pré-enregistrées : journal 212 propre (304/304, filet Dispatcher 0) = Preuve ×5 4/5 sur 0f2247b, enchaîner la relance 5/5 ; tout journal non-304/304 = mécanisme d'abord selon les règles de boucle (signe d'arrêt : rafale > E3×3 hors fenêtre lente = signal réel, rapporter avant merge) ; à 5/5, séquence Samuel : merge RebuildXAML → master par Nova, puis 5/5 post-merge, puis v60.
- Journal 212 (code jugé 0f2247b) : 304/304 — Preuve ×5 4/5 en continuité décidée par Samuel (runs 208, 209, 211, 212 comptent ; journal 210 = épisode machine sans reset). E3×3 tient, 2e journal concordant : rafale 13 449 ms, E3 8 464, borne 25 392, parité prouvée. Relance Preuve ×5 (5/5) après journal 212 par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token » et rerun du run 48656241678 refusé 403 même message à cette tentative, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 keyé sur le code jugé 0f2247b, compte 4/5, runs=208,209,211,212). Branches pré-enregistrées : journal 213 propre (304/304, filet Dispatcher 0) = Preuve ×5 5/5 sur 0f2247b, porte 100 % complète (signaler à Samuel, journal du 5e run joint) puis séquence Samuel : merge RebuildXAML → master par Nova, puis 5/5 post-merge, puis v60 ; tout journal non-304/304 = mécanisme d'abord selon les règles de boucle (signe d'arrêt : rafale > E3×3 hors fenêtre lente = signal réel, rapporter avant merge).

- Journal 213 (2026-12-10, code jugé 0f2247b229c307a4cd1504d486bcf6abb78e5ec5, relance 612bd0e, run 48659051297) : 303/304 — 5/5 refusé, Preuve ×5 repart à zéro sur le nouveau code du piège TXT-07 v3 (802066b). CI 213 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 0 · OK = 303 · 99,7 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75), filet Dispatcher 0, HORM-11 ✓ OK 183 479 ms, journal commit cacec7684982f4859c58e5a54f3f95edd92e60fe [skip ci], fichier StressTest/journaux/stress-journal-20261210-221639.txt. Seul échec : TXT-07 Lent, jugée 8 079 ms (plafond absolu 8 000) : frappes 3 413 ms, Undo 1 900, Redo 2 271 (Undo+Redo mural 4 171 contre 444 au 212, même code) ; témoin natif 500 insertions 117 ms plein CPU, instance fraîche Undo+Redo 278 ms — aucun coût CPU librairie prouvé, attente sur contrôle vécu, propriétaire à nommer par le piège v3. Série TXT-07 à code identique : 7 489, 6 905, 7 533, 7 687, 4 470, 8 079 (distribution collée au plafond).
- Journal 214 (2026-12-10, code jugé 802066bcf5845a9325cc97656782091e3bed8e80, run 48663740462) : 304/304 — Preuve ×5 1/5 sur 802066b (runs=214). CI 214 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75, 304 lignes « ✓ OK », 0 ⚠, 0 ✗, Non-OK (0)), filet Dispatcher 0, HORM-11 ✓ OK 189 768 ms, journal commit f3b42018c054f91f22c42008f7b376d967ed78a8 [skip ci], fichier StressTest/journaux/stress-journal-20261210-224329.txt. TXT-07 ✓ OK, jugée 7 532 ms (plafond 8 000, marge 468) : frappes 4 445 ms (ratio CPU pondéré 0,15, layouts sync 0, GC2 0), Undo 1 134, Redo 1 444 (Undo+Redo mural 2 578 contre 4 171 au 213). Piège v3 (seuils pré-enregistrés) : ratio pondéré Undo+Redo 0,26, blocs ratio<0,5 = 5/10, attente=True, coûtCPU=False, zoneIndécise=False ; stallsIsolés=False (part top5 % Undo 23,05 %, Redo 0 %), attenteUniforme=False (médianes Undo 1,13 ms / Redo 4,00 ms, p95 6,00) ; attente concentrée aux blocs tardifs (Undo blocs 4-5 : 434+465 ms ratios 0,29/0,03 ; Redo blocs 3-5 : 418+471+477 ms ratios 0,19/0,10/0,19). Témoin natif frappes 128 ms (ratio 1,09) ; instance fraîche V2 médiane 0,50 ms, aucune variante ne chute ≥ 50 % (barre-masquée chute -0,68 %, spellcheck chute -1,99 %, handler chute -0,99 %), Undo+Redo frais librairie 254 ms contre natif 13 (part native 5,12 %) : attente machinerie/hôte sur contrôle vécu, aucun coût CPU librairie prouvé, plafond inchangé. TXT-05 parité E3×3 tient : rafale 22 972 ms (4,59 ms/appel), E3 10 984 (4,39), borne 32 952. Relance Preuve ×5 (2/5) après journal 214 par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token », rerun refusé 403 aussi).

Journal 222 (code jugé eb5c4c7, push 219 correctif A1) : bilan fusionné 304 verdicts uniques (OK 304, Crash 0, Gel 0, Lent 0, Anomalie 0), filet Dispatcher 0, HORM-11 ✓, adjacents A1 (TXT-03, MAX-04, TXT-06, TXT-07) verts dans le même journal, L4B-04 jugée 1 758, UIA-13 par G1 (normalisée 3 680 vs seuil 4 300), TXT-07 jugée 7 785 (marge 215 ms, signature pompe pré-enregistrée). Preuve ×5 : 1/5 sur eb5c4c7. Relance Preuve ×5 (2/5) après journal 222 par ce commit de documentation (workflow_dispatch refusé 403, rerun refusé 403 ; code compilé inchangé, compteur keyé sur eb5c4c7).

- Journal 223 (2026-12-10, code jugé eb5c4c7bad0f170be9c15c422538ce82995f19f3, relance 059969b, run 48704837975) : 304/304 — Preuve ×5 à 2/5. CI 223 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts uniques, 0 doublon/manquant, filet Dispatcher 0, HORM-11 ✓ OK 39 160 ms, journal commit d04feb4b02c6afadfe519100dac6811a07bb48ce [skip ci], fichier StressTest/journaux/stress-journal-20261211-032708.txt. Relance 3/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions) ; code compilé inchangé eb5c4c7, compteur keyé sur eb5c4c7.

- Journal 224 (2026-12-10, code jugé eb5c4c7bad0f170be9c15c422538ce82995f19f3, relance ae98b48, run 48706894919) : 304/304 — Preuve ×5 à 3/5. CI 224 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts uniques, 0 doublon/manquant, filet Dispatcher 0, HORM-11 ✓, journal commit 97e1a1e14866903032eeb21496ef7fa5b35cc2f7 [skip ci], fichier StressTest/journaux/stress-journal-20261211-034454.txt. Relance 4/5 par ce commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions) ; code compilé inchangé eb5c4c7, compteur keyé sur eb5c4c7.

- Journal 228 (2026-12-11, code jugé 4a8fef8bf10b27481539a16b11ea642c887db7dc, push 222 piège PERF-09 v3, run 48718095183) : 303/304 — Preuve ×5 à 0 sur 4a8fef8. CI 228 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 0 · OK = 303 · 99,7 % de réussite (base 304). Bilan fusionné 304 verdicts uniques, 0 doublon/manquant, filet Dispatcher 0, HORM-11 ✓ OK 201 867 ms, journal commit 63d94a93f640f93f84db04a681a9b23ca37f48a5 [skip ci], fichier StressTest/journaux/stress-journal-20261211-051529.txt. PERF-09 ✓ OK 11 594 ms (plafond 21 000) — waiter nommé par la v3 : stalls seg1 8/13/18 + seg3 0/8, pauseGcMs 1,4-3,5 ms partout (R6 waiter GC réfuté), R2 arrière-plan au seuil GC (seg1/seg3-0) + R1+R7 déscheduling hôte hors GC (seg3-8, sondes texte-seul et témoin natif), R5 parité native, maxPose ≤6,6 ms — aucun maillon librairie, 3 journaux concordants au niveau bloc (226/227/228). TXT-09 ⚠ Lent, jugée 16 616 ms (plafond 12 500, normalisée 17 900 vs seuil G1 12 000) — épisode froid natif one-shot prouvé au niveau bloc : segment SpellCheck 1 Mo 9 751 ms, poseSync mur 3 314 ms pour CPU pose 172 ms, ApplicationIdle n=1 5 507 ms (balayage Speller natif du document vécu 1 Mo), echeanceTimer 1 001 ms (timer à l'heure), T1 partLibrairie −1 ms (librairie réfutée, seul appel synchrone SetIsEnabled), témoin natif chaud 5 ms, réactivation chaude 6 ms, jugée hors épisode ≈ 7 967 ms < 12 500 — aucun maillon librairie, aucun plafond/seuil/assertion touché. Relance règle A après journal 228 (TXT-09 épisode froid natif + PERF-09 waiter nommé, code jugé 4a8fef8 inchangé) par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token » et rerun du run 48718095183 refusé 403 même message à cette tentative, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 4a8fef8, compte 0). Branches pré-enregistrées : journal 229 propre (304/304, filet Dispatcher 0) = 2e journal concordant règle A pour TXT-09/PERF-09 et Preuve ×5 1/5 sur 4a8fef8, enchaîner la relance 2/5 ; TXT-09 Lent répété au 229 avec signature épisode froid natif prouvée au bloc = rapport décision à Samuel (warm-up correcteur journal-seul ou Lent OK justifié par coût dominant mesuré), aucun plafond touché sans son mot ; PERF-09 Lent au 229 avec waiter nommé hors librairie = rapport décision règle A révisée à Samuel, aucun plafond touché sans son mot ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code.

- Journal 229 (2026-12-11, code jugé 4a8fef8bf10b27481539a16b11ea642c887db7dc, run 48720033455) : 304/304 — Preuve ×5 1/5 sur 4a8fef8 (runs=229). CI 229 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304), journal obtenu via la relance règle A 1d98e73 — 2e journal concordant règle A pour TXT-09/PERF-09. Relance Preuve ×5 (2/5) après journal 229 par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token » et rerun du run 48720033455 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 4a8fef8, compte 1). Branches : journal 230 propre (304/304, filet Dispatcher 0) = Preuve ×5 2/5, enchaîner la relance 3/5 ; si TXT-09/PERF-09/TXT-07/L4B-04 reflippe en Lent : mécanisme relu au niveau bloc, rapport décision à Samuel, aucun plafond touché sans son mot ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code.
- Journal 231 (2026-12-11, code jugé 93328c52b4b9f2b5225dc12c917831105c275fa1, run 48723225986) : 304/304 — Preuve ×5 1/5 sur 93328c5 (runs=231). CI 231 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75), filet Dispatcher 0, HORM-11 ✓, journal commit b0751b5db81aaa14f65c8da1573afa2401055c0f [skip ci], fichier StressTest/journaux/stress-journal-20261211-055629.txt. Signes : WARMUP-TXT09 appel1 en-us 708 / de-DE 5 716 / es-ES 6 187, appel2 = 0 partout ; TXT-09 jugée 7 612 vs plafond 12 500 ; adjacents TXT-07/08/16, TXT-06, PERF-09, L4B-04 verts ; UIA-13 OK par G1 (épisode machine, normalisée 3 394 vs seuil 4 300). Relance Preuve ×5 (2/5) après journal 231 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » refusé 403 « Resource not accessible by personal access token », rerun du run 48723225986 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 93328c5, compte 1). Branches : journal 232 propre (304/304, filet Dispatcher 0) = Preuve ×5 2/5, enchaîner la relance 3/5 ; tout échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif ; aucun plafond ni seuil touché sans le mot de Samuel.
- Journal 232 (2026-12-11, code jugé 93328c52b4b9f2b5225dc12c917831105c275fa1, run 48724886888) : 304/304 — Preuve ×5 2/5 sur 93328c5 (runs=231,232). CI 232 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75, 0 doublon/manquant), filet Dispatcher 0, HORM-11 ✓, journal commit e46d7fe2e0ff4d1d4eaf896ab73c5c0087af2abd [skip ci], fichier StressTest/journaux/stress-journal-20261211-060945.txt. Relance Preuve ×5 (3/5) après journal 232 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » refusé 403 « Resource not accessible by personal access token », rerun du run 48724886888 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 93328c5, compte 2). Branches : journal 233 propre (304/304, filet Dispatcher 0) = Preuve ×5 3/5, enchaîner la relance 4/5 ; tout échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif ; aucun plafond ni seuil touché sans le mot de Samuel.
- Journal 233 (2026-12-11, code jugé 93328c52b4b9f2b5225dc12c917831105c275fa1, run 48726959690) : 302/304 — Preuve ×5 CASSÉE à 2/5 sur 93328c5 (compteur repart à zéro). CI 233 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 2 · OK = 302 · 99,3 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75, 0 doublon/manquant), filet Dispatcher 0, HORM-11 ✓, TXT-09 ✓ jugée 5 634 (warm-up prouvé 3e journal), journal commit 4cdf32b54c571de51ff99e4e04218484a0b6161a [skip ci], fichier StressTest/journaux/stress-journal-20261211-062755.txt. Échecs : TXT-07 Anomalie (500 Undo+Redo 29 315 ms, attendu < 10 000) et TXT-08 Anomalie (4 000 frappes 155 919 ms, attendu < 55 000), shard-2, fenêtre 06:20:31-06:24:45 UTC bornée (scénarios shard-2 avant/après normaux, TXT-10 ✓ juste après). Mécanisme nommé : attente, pas calcul — CPU absolu inchangé vs 231/232 (TXT-07 frappes CPU 516 ms vs 843/437, ratio pondéré 0,02, 4/5 blocs < 0,50 = branche « stall hôte » pré-enregistrée atteinte ; Undo+Redo ratio combiné 0,02, attente=True, coûtCPU=False, layouts sync 0, GC2 0 ; TXT-08 blocs ratio 0,03-0,08, témoin natif aussi en attente ratio 0,05, round 3 natif 30 330 µs/ins ratio 0,02) ; PIEGE-TXT07-V2 aucune nomination (chutes variantes ≤ 3,11 % < seuil 50 %) ; PIEGE-TXT07-V4 sauté par garde budget (jugé 53 103 ≥ 20 000) donc nomination vécu natif vs machinerie TextEditor non tranchée ce journal ; lecture TXT-08 indécis (témoin librairie interrompu à 152 ins). Aucun maillon librairie CPU nouveau prouvé ; même code vert aux 231/232. Relance Preuve ×5 (1/5) après journal 233 par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token », rerun du run 48726959690 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 93328c5, compte 0). Branches : journal 234 propre (304/304, filet Dispatcher 0) = Preuve ×5 1/5, enchaîner la relance 2/5 (V4 TXT-07 tournera si le jugé laisse le budget et nommera le vécu) ; si TXT-07/TXT-08 reflippe même signature d'attente : piège discriminant journal-seul d'abord (V4 borné même quand le jugé dépasse 20 000 + propriétaire de l'attente par bloc), aucun plafond ni seuil touché sans le mot de Samuel ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code.
- Journal 234 (2026-12-11, code jugé 93328c52b4b9f2b5225dc12c917831105c275fa1, run 48728974807) : 304/304 — Preuve ×5 1/5 sur 93328c5 (runs=234). CI 234 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75, 0 doublon/manquant), filet Dispatcher 0, HORM-11 ✓ 220 989, journal commit c64b596b82472229e36df84ed449737c210adc90 [skip ci], fichier StressTest/journaux/stress-journal-20261211-064158.txt. TXT-07 ✓ jugée 7 307 ≤ 8 000 et TXT-08 ✓ jugée 19 267 — les deux épisodes du 233 fermés par journal concordant sur le même code (fenêtre d'attente shard-2 du 233, CPU absolu inchangé, témoin natif en attente aussi). V4 TXT-07 tourné (jugé < 20 000) : segment nommé par pompe — base vécue ratio tardif 0,05, mural tardif 4,75 ms/op ; variante pompe chute du mural tardif 86,19 % (0,66 ms/op, nomination seuil 50 % atteinte) ; focus ne nomme pas (4,21 %) ; le coût tardif Undo/Redo du vécu est de l'attente de travail différé Dispatcher, pas du calcul CPU ; aucun maillon CPU librairie prouvé, décision Lent OK TXT-07 toujours à Samuel, plafond inchangé. TXT-08 entrelacé : attente spécifique librairie, source dominante GC (allocations 145 119 080 vs 62 320 728 octets, ×2,33 ; layouts 48 vs 24, ×2,00), jugée verte avec marge (19 267 vs 55 000) — source nommée au niveau candidat, aucun correctif sans Lent (×5 en cours, mécanisme d'abord si reflip). TXT-09 ✓ jugée 5 683, warm-up prouvé 4e journal (appel1 784/5 626/5 641 → appel2 0). Relance Preuve ×5 (2/5) après journal 234 par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token », rerun du run 48728974807 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 93328c5, compte 1). Branches : journal 235 propre (304/304, filet Dispatcher 0) = Preuve ×5 2/5, enchaîner la relance 3/5 ; reflip TXT-07/TXT-08 même signature d'attente = piège discriminant journal-seul d'abord (V4 borné + propriétaire de l'attente par bloc), aucun plafond ni seuil touché sans le mot de Samuel ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code.
- Journal 235 (2026-12-11, code jugé 93328c52b4b9f2b5225dc12c917831105c275fa1, run 48730735235) : 304/304 — Preuve ×5 2/5 sur 93328c5 (runs=234,235). CI 235 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75, 0 doublon/manquant), filet Dispatcher 0, HORM-11 ✓ (172 636 ms), journal commit b79eb2f51dbab006cb2d999b6d87c3d7084fe3da [skip ci], fichier StressTest/journaux/stress-journal-20261211-065403.txt. Signes : WARMUP-TXT09 appel1 en-us 708 / de-DE 5 447 / es-ES 5 454, appel2 = 0 partout, TXT-09 jugée 6 375 vs plafond 12 500 (warm-up confirmé un 5e journal de suite) ; TXT-07 jugée 7 669 vs plafond 8 000 (marge 331, mince — décision Lent OK documenté toujours en attente du mot de Samuel, aucun plafond touché) ; TXT-08 jugée 26 540, piège entrelacé indécis en zone 2 000-6 000 µs/ins (lib 5 340, natif 3 754, layouts ×2, alloc ×2,37, latence Dispatcher 27/27 — le journal suivant tranche) ; TXT-16 jugée 1 746 ; L4B-04 jugée 4 084 ; PERF-09 ✓ ; UIA-13 OK par G1 (jugée 4 598 vs plafond 3 700, normalisée 3 665 vs seuil normalisé 4 300, épisode machine). Relance Preuve ×5 (3/5) après journal 235 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » refusé 403 « Resource not accessible by personal access token », rerun du run 48730735235 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 93328c5, compte 2). Branches : journal 236 propre (304/304, filet Dispatcher 0) = Preuve ×5 3/5, enchaîner la relance 4/5 ; reflip TXT-07/TXT-08 même signature d'attente = piège discriminant journal-seul d'abord (V4 borné + propriétaire de l'attente par bloc), aucun plafond ni seuil touché sans le mot de Samuel ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code.
- Journal 236 (run 48732131047, journal commit 8802eba [skip ci], stress-journal-20261211-070521.txt) : 304/304, bilan fusionné 304 verdicts uniques, Non-OK (0), filet Dispatcher 0, HORM-11 ✓. TXT-09 ✓ jugée 5 700 (plafond 12 500), warm-up prouvé 6e journal : appel1 712/4 737/4 836 → appel2 0. TXT-07 ✓ jugée 6 305 ≤ 8 000 (marge 1 695), TXT-08 ✓ jugée 26 499, UIA-13 ✓ par G1 (jugée 2 845 ≤ 3 700, normalisée 4 214 vs seuil 4 300, marge mince 86), PERF-09 ✓, L4B-04 ✓ jugée 4 629. Relance Preuve ×5 (4/5) après journal 236 par ce commit de documentation (workflow_dispatch refusé 403 « Resource not accessible by personal access token », rerun du run 48732131047 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 93328c5, compte 3). Branches : journal 237 propre (304/304, filet Dispatcher 0) = Preuve ×5 4/5, enchaîner la relance 5/5 ; journal 238 propre = 5/5, porte 100 % complète, signaler à Samuel avec le journal du 5e run en pièce jointe puis moment 2 ; reflip TXT-07/TXT-08 même signature d'attente = piège discriminant journal-seul d'abord, aucun plafond ni seuil touché sans le mot de Samuel ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code.
- Journal 237 (2026-12-11, code jugé 93328c52b4b9f2b5225dc12c917831105c275fa1, run 48734311502) : 304/304 — Preuve ×5 4/5 sur 93328c5 (runs=234,235,236,237). CI 237 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Bilan fusionné 304 verdicts uniques (shards 74+79+76+75, 0 doublon/manquant), filet Dispatcher 0, HORM-11 ✓ 204 545, journal commit 7bca326be3701c52d6e31ef277418be7a2fef096 [skip ci], fichier StressTest/journaux/stress-journal-20261211-072714.txt. Signes : WARMUP-TXT09 appel1 en-us 514 / de-DE 3 321 / es-ES 3 069, appel2 = 0 partout, TXT-09 jugée 9 457 vs plafond 12 500 (warm-up confirmé un 7e journal de suite) ; TXT-07 jugée 6 508 vs plafond 8 000 (marge 1 492) ; TXT-08 jugée 22 814 ; UIA-13 OK par G1 (jugée 2 217 vs plafond 3 700, normalisée 3 673 vs seuil normalisé 4 300, marge 627 — nette amélioration vs marge 86 au 236) ; L4B-04 jugée 1 700 ; PERF-09 ✓ ; TXT-16 jugée 747 ; UIA-11 jugée 484 ; UIA-20 jugée 470. Relance Preuve ×5 (5/5) après journal 237 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » refusé 403 « Resource not accessible by personal access token », rerun du run 48734311502 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, compteur ×5 keyé sur le code jugé 93328c5, compte 4). Branches : journal 238 propre (304/304, filet Dispatcher 0) = Preuve ×5 5/5, porte 100 % complète — signaler à Samuel avec le journal du 5e run en pièce jointe, commit final 93328c5 pour son moment 2, puis séquence : Nova merge RebuildXAML → master, 5/5 post-merge, v60 ; reflip TXT-07/TXT-08 même signature d'attente = piège discriminant journal-seul d'abord, aucun plafond ni seuil touché sans le mot de Samuel ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code.

## Journal 239 (run 48739964532, master 5f17fc7, post-merge) — PERF-09 Lent, épisode déscheduling hôte nommé, relance ×5 post-merge (1/5)

Bilan fusionné 304 verdicts uniques (shards 74+79+76+75, 0 doublon/manquant) : OK 303 · Lent 1 · Crash 0 · Gel 0 · Anomalie 0 (99,7 %). Seul échec : PERF-09 Lent 71 854 ms (plafond absolu 21 000 ; segment « 10 000 poses source → contrôles » 42 040 > plafond de segment 8 000). Mécanisme nommé au niveau bloc par le piège PIEGE-PERF09 : quatre stalls isolés — seg1 blocs 8/13/18 (sync 15 018 / 14 619 / 11 798 ms) et seg3 bloc 0 (14 409 ms) — pendant lesquels le fil UI ne consomme que 47 à 140 ms de CPU sur ~15 s mur (déscheduling de l'hôte), pauses GC mesurées 1,6 à 3,7 ms (pause GC réfutée), blocs normaux à 13 ms, sondes librairie 0,003 à 0,021 ms/pose ; le témoin natif texte paie le même stall dans le même journal (bloc 1 : 14 807 ms, CPU fil 94 ms, pause GC 1,8 ms) — parité native prouvée, aucun maillon librairie. Sans les quatre stalls jugés (~55 844 ms), la jugée tombe à ~16 000 ms < plafond 21 000 et le segment coupable à ~600 ms < 8 000. Signature identique à l'épisode PERF-09 fermé au journal 228 (indices fixes 8/13/18 aux blocs de collection, mécanisme allocation → déscheduling hôte, hors librairie) ; le code jugé est l'arbre master 5f17fc7, identique au code prouvé 93328c5 — aucune régression du merge. Filet : 0 constat Crash/Gel/Anomalie, FUZZ-01 ✓, FUZZ-03 ✓, HORM-11 ✓ 243 066, console 372/372. Fragiles verts : TXT-07 jugée 7 303 vs plafond 8 000 (marge 697), TXT-08 jugée 25 041, TXT-09 jugée 6 361 vs plafond 12 500 (warm-up confirmé), UIA-13 OK par G1 (normalisée 3 362 vs seuil 4 300, marge 938, épisode machine nommé par le harnais), L4B-04 jugée 4 584. Journal en artefact stress-journal-master-239 (l'étape de commit du journal exclut master), sauvegardé ~/workspace/user/files/journal-ci-239.txt. Relance Preuve ×5 post-merge (1/5) après journal 239 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » sur master refusé 403 « Resource not accessible by personal access token », rerun du run 48739964532 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, compteur ×5 post-merge keyé sur le code jugé 5f17fc7, compte 0). Branches : journal 240 propre (304/304, filet 0) = épisode PERF-09 fermé par journal concordant (règle A, 2 journaux) et Preuve ×5 post-merge 1/5, relances suivantes jusqu'à 5/5 post-merge puis v60 selon la séquence ; reflip PERF-09 même signature au 240 = aucun correctif librairie (témoin natif), la décision de Samuel sur la règle A révisée / Lent OK documenté devient le chemin, aucun plafond ni seuil touché sans son mot ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code. Moment 2 de Samuel inchangé : tester master 5f17fc7 (UIA-13/14/19, VIE-04, L4B-04 T2, SEC-25, famille 50 000) — le Lent 239 ne rouvre aucun item librairie.

## Journal 240 (run 48742336973, master f1037ea, post-merge) — 304/304, Preuve ×5 post-merge 1/5, relance (2/5)

Bilan fusionné 304 verdicts uniques recomptés par script (shards 74+79+76+75, 0 doublon/manquant) : OK 304 · Crash 0 · Gel 0 · Lent 0 · Anomalie 0 (100 %). CI 240 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Code jugé 5f17fc7c50596a8ed88c0ea5cb3e0075d697839f via la relance 1/5 f1037eaaedf072d6a0063af5f841fcf7657cb0ab — Preuve ×5 post-merge 1/5 sur 5f17fc7 (runs=240). Filet Dispatcher 0 (4 shards × 0 constat), HORM-11 ✓ 213 682. PERF-09 ✓ 9 753 — l'épisode hôte du journal 239 (Lent 71 854, stalls isolés déscheduling prouvés au bloc, témoin natif même stall) est fermé par journal concordant sur le même code (règle des 2 journaux), aucun maillon librairie. TXT-09 ✓ jugée 4 574 (warm-up correcteur confirmé, 10e journal), TXT-07 ✓ jugée 7 513, UIA-13 ✓ par G1. Journal sauvegardé ~/workspace/user/files/journal-ci-240.txt. Relance Preuve ×5 post-merge (2/5) après journal 240 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » sur master refusé 403 « Resource not accessible by personal access token », rerun du run 48742336973 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 post-merge keyé sur le code jugé 5f17fc7, compte 1, runs=240). Branches : journal 241 propre (304/304, filet Dispatcher 0) = Preuve ×5 post-merge 2/5, enchaîner la relance 3/5 ; reflip PERF-09 même signature (indices fixes, stalls CPU~0, témoin natif) = épisode hôte nommé hors librairie, règle A, rapport décision à Samuel si la fréquence l'exige, aucun plafond ni seuil touché sans son mot ; TXT-07/TXT-09/UIA-13 à surveiller au niveau bloc si Lent (warm-up TXT-09, pompe TXT-07, G1 UIA-13) ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif.

## Journal 241 (run 48744718369, master 5cabdf0, post-merge) — 302/304, PERF-09 reflip + VAL-57 Lent, Preuve ×5 post-merge repart à 0, relance (1/5)

Bilan fusionné 304 verdicts uniques : OK 302 · Lent 2 · Crash 0 · Gel 0 · Anomalie 0 (99,3 %). CI 241 : Crash = 0 · Gel = 0 · Lent = 2 · Anomalie = 0 · OK = 302 · 99,3 % de réussite (base 304). Code jugé 5f17fc7c50596a8ed88c0ea5cb3e0075d697839f (merge master, arbre = 93328c5 prouvé) — la Preuve ×5 post-merge repart à 0 après ce journal. Premier échec : PERF-09 Lent 52 892 ms, reflip de la signature hôte/parité native après fermeture au 240 — blocs seg1 8/13/18 sync 11 538 / 12 421 / 8 593 ms avec cpuThread 78-79 ms (le fil UI n'est pas le propriétaire du temps), pauses GC ≤ 3,6 ms (pause GC réfutée), témoin natif texte 8 531 ms dans le même journal : déscheduling hôte + parité native, aucun maillon librairie ; décision Samuel en attente (règle A révisée / Lent OK documenté), aucun plafond ni seuil touché sans son mot. Deuxième échec : VAL-57 Lent jugée 5 043 > plafond 4 500 — TagBox 6000 tags 2 339 ms, ajouts directs 1 960 ms, drain génération 95 % TagBox / 69 % témoin, ratio témoin/TagBox 0,79, heap départ 1 104 981 Kio Δ −570 266, gen2 115→120 : génération native dominante amplifiée par pression GC du shard (heap 1,1 Gio), aucun maillon librairie nommé ; journal concordant requis avant tout dossier VAL-57. Journal sauvegardé ~/workspace/user/files/journal-ci-241.txt. Relance Preuve ×5 post-merge (1/5) après journal 241 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » sur master refusé 403 « Resource not accessible by personal access token », rerun du run 48744718369 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 post-merge keyé sur le code jugé 5f17fc7, compte 0). Branches : journal 242 propre (304/304, filet Dispatcher 0) = Preuve ×5 post-merge 1/5 et journal concordant pour PERF-09/VAL-57, enchaîner les relances jusqu'à 5/5 post-merge puis v60 selon la séquence ; reflip PERF-09 même signature (indices fixes, cpuThread bas, témoin natif) = épisode hôte nommé hors librairie, la décision de Samuel (règle A révisée / Lent OK) devient le chemin, aucun plafond touché sans son mot ; reflip VAL-57 même signature génération/GC = dossier VAL-57 à Samuel sur journaux concordants, aucun plafond touché sans son mot ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif.

## Journal 242 (run 48747176473, master 3bcb3bd, post-merge) — 304/304, Preuve ×5 post-merge 1/5, relance (2/5)

Bilan fusionné 304 verdicts uniques (shards 74+79+76+75) : OK 304 · Crash 0 · Gel 0 · Lent 0 · Anomalie 0 (100 %). CI 242 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Code jugé 5f17fc7c50596a8ed88c0ea5cb3e0075d697839f inchangé, HORM-11 ✓, console 372/372 — Preuve ×5 post-merge 1/5 sur 5f17fc7 (compte=1, runs=242). Relance Preuve ×5 post-merge (2/5) après journal 242 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » sur master refusé 403 « Resource not accessible by personal access token », rerun du run 48747176473 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, aucun fichier CustomObjectWPF/** ni code StressTest/** touché, aucun plafond/seuil/assertion touché). Branches : journal 243 propre (304/304, filet Dispatcher 0) = Preuve ×5 post-merge 2/5, enchaîner les relances jusqu'à 5/5 post-merge ; tout échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif, aucun plafond touché sans le mot de Samuel.

## Journal 243 (run 48749495715, master b0727a0, post-merge) — 303/304, UIA-12 Lent épisode localisé Badge-preparation, Preuve ×5 post-merge repart à 0, relance (1/5)

Bilan fusionné 304 verdicts uniques recomptés par script (shards 74+79+76+75, 0 doublon/manquant) : OK 303 · Lent 1 · Crash 0 · Gel 0 · Anomalie 0 (99,7 %). CI 243 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 0 · OK = 303 · 99,7 % de réussite (base 304). Code jugé 5f17fc7c50596a8ed88c0ea5cb3e0075d697839f inchangé (relance 2/5 b0727a07b72b1f3d6b8992c6a359d10726235877, documentation seule) — la Preuve ×5 post-merge repart à 0 après ce journal. Seul échec : UIA-12 Lent, jugée 2 065 ms > plafond absolu 2 000 (+65 ms, normalisée 2 106, facteur shard-3 0,98). Mécanisme nommé par le piège PIEGE179-UIA12 aux seuils pré-enregistrés : phase dominante Badge-preparation = 1 271 ms (72 % de l'excès 1 747 sur base 950 ; série 181/195/258/214/206 aux journaux 238-242), pompes 30 ms, GC 0/0/0, cpu processus 750 ms ; attente d'événement variable 58 ms et premier événement à 4 ms (aucun stall d'événement) ; répétition chaude non répétée : pose témoin 28 ms, repetitionBadge hors delay 124 ms, tous deux très sous le seuil de nomination librairie (répétition ≥ 50 % de la phase) — lecture du piège : « phase dominante Badge-preparation non repetee chaude : episode localise ». Scénarios shard-3 avant/après normaux (UIA-01/02/05 puis UIA-15/16/18), aucun maillon librairie nommé, aucun plafond ni seuil touché. Filet Dispatcher 0 (0 constat Crash/Gel/Anomalie aux 4 shards), HORM-11 ✓ 211 945, console 372/372. Adjacents verts : PERF-09 ✓ 13 573, VAL-57 ✓ jugée 2 569, TXT-09 ✓ jugée 4 883 (warm-up confirmé), TXT-07 ✓ jugée 6 724, UIA-13 ✓ par G1 (jugée 2 950 vs plafond 3 700, normalisée 4 088 vs seuil 4 300, marge 212), UIA-11 ✓ jugée 563, UIA-20 ✓ jugée 549, L4B-04 ✓ jugée 2 663. Journal en artefact stress-journal-master-243, sauvegardé ~/workspace/user/files/journal-ci-243.txt. Relance Preuve ×5 post-merge (1/5) après journal 243 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » sur master refusé 403 « Resource not accessible by personal access token », rerun du run 48749495715 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 post-merge keyé sur le code jugé 5f17fc7, compte 0). Branches : journal 244 propre (304/304, filet Dispatcher 0) = épisode UIA-12 fermé par journal concordant (règle des 2 journaux) et Preuve ×5 post-merge 1/5, enchaîner les relances jusqu'à 5/5 post-merge ; reflip UIA-12 même phase Badge-preparation = piège discriminant journal-seul d'abord (sous-phases : création/pose des contrôles Badge, FindFirst client depuis RootElement, lectures ItemStatus, marches TreeWalker Control/Content), aucun plafond touché sans le mot de Samuel, correctif librairie seulement si un maillon est nommé par répétition chaude ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif. Moment 2 de Samuel inchangé : tester master 5f17fc7 (UIA-13/14/19 avec auditeurs réels, VIE-04, L4B-04 au seuil T2, SEC-25, famille 50 000) — le Lent UIA-12 du 243 ne rouvre aucun item librairie, et les chemins UIA réels restent à prouver localement (double preuve).

## Journal 244 (run 48751953046, master 26b86e5, post-merge) — 304/304, épisode UIA-12 fermé par concordance, Preuve ×5 post-merge 1/5, relance (2/5)

Bilan fusionné 304 verdicts uniques recomptés par script (shards 74+79+76+75, 0 doublon/manquant) : OK 304 · Crash 0 · Gel 0 · Lent 0 · Anomalie 0 (100 %). CI 244 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304). Code jugé 5f17fc7c50596a8ed88c0ea5cb3e0075d697839f inchangé (relance 1/5 26b86e5b71cde0dc65b6bfaa40eec57a8689b04d, documentation seule) — Preuve ×5 post-merge 1/5 sur 5f17fc7 (compte=1, runs=244). UIA-12 ✓ jugée 920 ms (plafond absolu 2 000) : l'épisode du journal 243 est fermé par journal concordant (règle des 2 journaux) — PIEGE179-UIA12 phase Badge-preparation retombée à 214 ms, dans sa série 181-258 des journaux 238-242 (1 271 ms au 243), lecture « informatif (juge non-Lent) », répétition chaude 144 ms hors delay, aucun maillon librairie, aucun plafond ni seuil touché. Filet Dispatcher 0 (0 constat Crash/Gel/Anomalie aux 4 shards), HORM-11 ✓ 207 388, console 372/372. Adjacents verts : PERF-09 ✓ 4 261 (seg1 blocs 8/13/18 sync 49/41/35 ms, aucun stall aux indices fixes ; un bloc seg3 isolé sync 2 240 ms cpuThread 78 ms, magnitude hôte très sous le plafond 21 000), VAL-57 ✓ jugée 3 025 (plafond 4 500), TXT-09 ✓ jugée 4 028 vs plafond 12 500 (WARMUP-TXT09 appel1 en-us 557 / de-DE 3 216 / es-ES 3 124, appel2 = 0 partout), TXT-07 ✓ jugée 6 748 (marge 1 252 vs plafond 8 000), TXT-08 ✓ jugée 26 530, UIA-13 ✓ par G1 (jugée 3 634 vs plafond 3 700, normalisée 3 757 vs seuil normalisé 4 300, marge normalisée 543), UIA-11 ✓ jugée 820, UIA-20 ✓ jugée 694, L4B-04 ✓ jugée 1 744, DPI-01 ✓ 571, SEC-25 ✓, FUZZ-01 ✓, FUZZ-03 ✓. Journal en artefact stress-journal-master-244, sauvegardé ~/workspace/user/files/journal-ci-244.txt. Relance Preuve ×5 post-merge (2/5) après journal 244 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » sur master refusé 403 « Resource not accessible by personal access token », rerun du run 48751953046 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 post-merge keyé sur le code jugé 5f17fc7, compte 1, runs=244). Branches : journal 245 propre (304/304, filet Dispatcher 0) = Preuve ×5 post-merge 2/5, enchaîner les relances jusqu'à 5/5 post-merge puis v60 RichTextBox selon la séquence ; reflip UIA-12 même phase Badge-preparation = piège discriminant journal-seul d'abord (sous-phases : création/pose des contrôles Badge, FindFirst client depuis RootElement, lectures ItemStatus, marches TreeWalker Control/Content), aucun plafond touché sans le mot de Samuel, correctif librairie seulement si un maillon est nommé par répétition chaude ; reflip PERF-09 même signature hôte = épisode nommé hors librairie, décision Samuel règle A révisée / Lent OK toujours ouverte ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif. Moment 2 de Samuel inchangé : tester master 5f17fc7 (UIA-13/14/19 avec auditeurs réels, VIE-04, L4B-04 au seuil T2, SEC-25, famille 50 000) — le 304/304 CI ne prouve pas les chemins UIA réels (double preuve locale toujours requise).

## Journal 245 (run 48754335137, master b33a3e4, post-merge) — 303/304, PERF-09 Lent reflip signature hôte (déscheduling, parité native), Preuve ×5 post-merge repart à 0, relance (1/5)

Bilan fusionné 304 verdicts uniques recomptés par script (shards 74+79+76+75, 0 doublon/manquant) : OK 303 · Lent 1 · Crash 0 · Gel 0 · Anomalie 0 (99,7 %). CI 245 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 0 · OK = 303 · 99,7 % de réussite (base 304). Code jugé 5f17fc7c50596a8ed88c0ea5cb3e0075d697839f inchangé (relance 2/5 b33a3e47aebffc2fd9f1e1f745cad0b498bfbf0b, documentation seule) — la Preuve ×5 post-merge repart à 0 après ce journal. Comparatif vs 244 : OK 304→303 (dégradation), Crash/Gel/Anomalie 0→0 (stable), Lent 0→1 (dégradation), échecs au total 0→1 (dégradation), taux 100 %→99,7 % ; seul delta de statut par script = PERF-09 OK→Lent, aucune autre régression. Seul échec : PERF-09 Lent 55 454 ms > plafond absolu 21 000 (segment coupable « 10 000 poses source → contrôles » 35 683 > plafond de segment 8 000 ; normalisée 96 536, facteur shard-3 0,57 diagnostic). Mécanisme nommé par PIEGE-PERF09, signature exacte des épisodes fermés (228, 239, 241) : 4 stalls isolés seg1 blocs 8/13/18 + seg3 bloc 0 (sync 12 478/14 119/8 710/13 800 ms, cpuThreadMs 31/47/16/32, pauses GC max 1,7/3,6/1,5/1,5 ms — pause GC réfutée, allocations ~2,15 Mo/bloc comme les blocs sains, dGcIdx=1 heap en chute au seuil GC), blocs normaux 8-22 ms, maxPose ~48 ms aux blocs stallés, sondes librairie 0,002-0,022 ms/pose ; le témoin natif texte bloc 1 paie le même stall dans le même journal (sync 5 546 ms, cpuThreadMs 16, pauseGc 1,7 ms) ; sans les 4 stalls, jugée ≈6 400 < 21 000. Déscheduling de l'hôte à parité native, aucun maillon librairie, aucun correctif poussé, aucun plafond ni seuil touché. Branche pré-enregistrée : troisième reflip post-merge de la même signature (239, 241, 245, fermetures concordantes aux 240, 242, 244) — la décision Samuel « règle A révisée (la signature stalls isolés prouvés au niveau bloc ne rouvre plus automatiquement) ou Lent OK documenté » reste requise ; sans réponse, les relances continuent et le compteur repart à zéro à chaque reflip hôte. Filet Dispatcher 0 (0 constat Crash/Gel/Anomalie aux 4 shards), HORM-11 ✓ 211 080, console 372/372, run ~10 min shardé normal. Adjacents verts : VAL-57 ✓ jugée 2 466 (plafond 4 500, marge 2 034), TXT-09 ✓ jugée 6 392 vs plafond 12 500 (WARMUP-TXT09 appel1 en-us 601 / de-DE 5 314 / es-ES 5 192, appel2 = 0 partout), TXT-07 ✓ jugée 2 123 (marge 5 877 vs plafond 8 000, décision Lent OK documenté toujours ouverte), TXT-08 ✓ jugée 14 658, UIA-13 ✓ par G1 (jugée 3 043 vs plafond 3 700, normalisée 2 198 vs seuil normalisé 4 300, marge normalisée 2 102), UIA-12 ✓ jugée 742 (Badge-preparation 148 ms, série tenue), UIA-11 ✓ jugée 838, UIA-20 ✓ jugée 648, L4B-04 ✓ jugée 3 327, DPI-01 ✓ 675, SEC-25 ✓, FUZZ-01 ✓, FUZZ-03 ✓. Journal en artefact stress-journal-master-245, sauvegardé ~/workspace/user/files/journal-ci-245.txt. Relance Preuve ×5 post-merge (1/5) après journal 245 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » sur master refusé 403 « Resource not accessible by personal access token », rerun du run 48754335137 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 post-merge keyé sur le code jugé 5f17fc7, compte 0, runs=). Branches : journal 246 propre (304/304, filet Dispatcher 0) = épisode PERF-09 fermé par règle des 2 journaux + Preuve ×5 post-merge 1/5, enchaîner les relances jusqu'à 5/5 post-merge puis v60 RichTextBox selon la séquence ; reflip PERF-09 même signature = épisode hôte nommé, décision règle A révisée / Lent OK de Samuel toujours requise, aucun plafond touché sans son mot ; reflip UIA-12 même phase Badge-preparation = piège discriminant journal-seul sous-phases d'abord ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif. Moment 2 de Samuel inchangé : tester master 5f17fc7 (UIA-13/14/19 avec auditeurs réels, VIE-04, L4B-04 au seuil T2, SEC-25, famille 50 000) — le 304/304 CI ne prouve pas les chemins UIA réels (double preuve locale toujours requise).

## Journal 246 (run 48756901170, master b529280, post-merge) — 304/304, épisode PERF-09 fermé par règle des 2 journaux, Preuve ×5 post-merge 1/5, relance (2/5)

CI 246 : Crash = 0 · Gel = 0 · Lent = 0 · Anomalie = 0 · OK = 304 · 100 % de réussite (base 304, branche master, code jugé 5f17fc7c50596a8ed88c0ea5cb3e0075d697839f inchangé via relance 1/5 b529280630bed0a6699ef7538b10fcc8b383d95c ; bilan fusionné 304 verdicts uniques recomptés par script, 0 doublon, shards 74/79/76/75, 0 constat Crash/Gel/Anomalie aux 4 shards = filet Dispatcher 0, HORM-11 ✓ 199 524, console 372/372). Comparatif vs 245 : OK 303→304 (amélioration +0,3 %), Crash/Gel/Anomalie 0→0 (stable), Lent 1→0 (amélioration +100 %), échecs au total 1→0 (amélioration +100 %), taux 99,7 %→100 % ; seul delta de statut par script = PERF-09 Lent→OK, aucune régression. PERF-09 ✓ jugée 3 629 ms (plafond absolu 21 000) : seg1 blocs 8/13/18 sync 42/35/40 ms contre 12 478/14 119/8 710 au 245, seg3 bloc 1 1 771 ms avec cpuProcMs 1 657 (collecte GC, heap 109 837→31 720 Kio) absorbée sans approcher le plafond, sondes librairie 0,000-0,034 ms/pose, témoins natifs plats ; l'épisode du 245 se ferme par la règle des 2 journaux (signature hôte nommée au 245 : stalls aux indices du cycle d'allocation, fil UI à 16-47 ms de CPU, témoin natif stallé à 5 546 ms dans le même journal, pauses GC réfutées ; journal 246 concordant vert sur le même code). Aucun plafond/seuil/assertion touché ; la décision Samuel « règle A révisée ou Lent OK documenté » pour les reflips PERF-09 futurs reste ouverte sans bloquer. Adjacents verts même journal : VAL-57 ✓ jugée 2 343 (plafond 4 500, marge 2 157), TXT-09 ✓ jugée 5 794 vs plafond 12 500 (warm-up confirmé : WARMUP-TXT09 en-us appel1 768, de-DE 5 409, es-ES 5 428, appel2 = 0 partout), TXT-07 ✓ jugée 7 042 (marge 958 vs plafond 8 000, décision Lent OK documenté toujours ouverte), TXT-08 ✓ jugée 20 587, UIA-13 ✓ par G1 (jugée 2 928 vs plafond 3 700, normalisée 3 977 vs seuil normalisé 4 300, marge 323), UIA-12 ✓ jugée 1 616, UIA-11 ✓ jugée 527, UIA-20 ✓ jugée 522, L4B-04 ✓ jugée 2 598, DPI-01 ✓ 572, SEC-25 ✓, FUZZ-01 ✓, FUZZ-03 ✓. Journal en artefact stress-journal-master-246, sauvegardé ~/workspace/user/files/journal-ci-246.txt. Relance Preuve ×5 post-merge (2/5) après journal 246 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » sur master refusé 403 « Resource not accessible by personal access token », rerun du run 48756901170 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 post-merge keyé sur le code jugé 5f17fc7, compte 1, runs=246). Branches : journal 247 propre (304/304, filet Dispatcher 0) = Preuve ×5 post-merge 2/5, enchaîner les relances jusqu'à 5/5 post-merge puis v60 RichTextBox selon la séquence ; reflip PERF-09 même signature = épisode hôte nommé, décision règle A révisée / Lent OK de Samuel toujours requise, aucun plafond touché sans son mot ; reflip UIA-12 même phase Badge-preparation = piège discriminant journal-seul sous-phases d'abord ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif. Moment 2 de Samuel inchangé : tester master 5f17fc7 (UIA-13/14/19 avec auditeurs réels, VIE-04, L4B-04 au seuil T2, SEC-25, famille 50 000) — le 304/304 CI ne prouve pas les chemins UIA réels (double preuve locale toujours requise).

## Journal 247 (run 48759389208, master 392f569, post-merge) — 303/304, PERF-09 Lent épisode hôte nommé sous la règle A révisée (continuité ×5), relance (2/5)

Bilan fusionné 304 verdicts uniques recomptés par script (shards 74+79+76+75, 0 doublon/manquant) : OK 303 · Lent 1 · Crash 0 · Gel 0 · Anomalie 0 (99,7 %). CI 247 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 0 · OK = 303 · 99,7 % de réussite (base 304). Code jugé 5f17fc7c50596a8ed88c0ea5cb3e0075d697839f inchangé (relance 392f569faed9b6ee8a9a6082da2800e9ebb4f29d, documentation seule). Comparatif vs 246 : OK 304→303 (dégradation), Lent 0→1 (dégradation), échecs 0→1 (dégradation), taux 100 %→99,7 % ; Crash/Gel/Anomalie 0→0 (stable). Seul échec : PERF-09 Lent jugée 43 133 > plafond absolu 21 000 (segment « 10 000 poses source → contrôles » 35 089 > plafond de segment 8 000). Signature hôte complète nommée par PIEGE-PERF09 sous la règle A révisée approuvée par Samuel le 2026-12-11 05:00 EST : stalls aux indices du cycle d'allocation (seg1 blocs 8/13/18 : sync 14 083 / 15 152 / 5 250 ms ; seg3 bloc 0 : 4 155 ms), cpuThread quasi nul pendant les stalls (110 / 172 / 62 / 78 ms sur 5 250-15 152 ms mur, ~1 %), pauses GC mesurées réfutées (3,7 / 1,9 / 1,7 / 1,5 ms), témoin natif stallé dans le même journal (sonde temoin-natif-texte bloc 1 : sync 3 328 ms, cpuThread 62 ms, pause GC 2,0 ms), sondes librairie 0,003-0,022 ms/pose (slider 0,003, rating 0,004, numeric 0,022, texte 0,018), blocs normaux 13-18 ms. Verdict : épisode hôte nommé (déscheduling, parité native) — aucun maillon librairie, aucun correctif, plafond 21 000 et assertions inchangés ; le journal compte comme continuité dans la Preuve ×5 post-merge (compte inchangé à 2/5, runs comptés 244 et 246, continuité 245 et 247), il ne remet pas le compteur à zéro. Journal en artefact stress-journal-master-247, sauvegardé ~/workspace/user/files/journal-ci-247.txt. Relance Preuve ×5 post-merge (2/5) après journal 247 par ce commit de documentation (workflow_dispatch du workflow « Stress Windows » sur master refusé 403 « Resource not accessible by personal access token », rerun du run 48759389208 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 post-merge keyé sur le code jugé 5f17fc7, compte 2, runs=244,246, continuité 245,247). Branches : journal 248 propre (304/304, filet Dispatcher 0) = Preuve ×5 post-merge 3/5, enchaîner les relances jusqu'à 5/5 post-merge puis v60 RichTextBox selon la séquence ; reflip PERF-09 même signature hôte complète = continuité règle A révisée (compte inchangé) ; toute signature différente (pause GC réelle, témoin natif rapide, sondes librairie élevées, stalls hors indices) rouvre PERF-09 normalement ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif. Moment 2 de Samuel inchangé : tester master 5f17fc7 (UIA-13/14/19 avec auditeurs réels, VIE-04, L4B-04 au seuil T2, SEC-25, famille 50 000) — le CI headless ne prouve pas les chemins UIA réels (double preuve locale toujours requise) ; ne pas tester ce commit de relance comme version.

## TXT-07 — Lent OK justifié (décision Samuel, 2026-12-11)

- **Verdict** : Lent OK documenté. Aucun correctif librairie à chercher ; plafond absolu 8 000 ms et assertions inchangés.
- **Mécanisme nommé (niveau segment, piège V4, journal 234)** : attente de travail différé natif du TextEditor WPF sur le contrôle « vécu ». Le coût tardif des Undo/Redo tombe de 4,75 à 0,66 ms/op (chute de 86 %) quand on pompe entre les opérations — le différé drainé par la pompe est substantiellement natif ; aucun maillon CPU librairie (instance fraîche plein CPU à 0,50-0,52 ms/insertion pendant que le jugé attend ~3,7-9,5 ms/insertion).
- **Parité native (fenêtre comparable)** : librairie 2,51 ms/op contre natif vécu 3,13 ms/op (moment 1 local, journal 214) — la librairie est plus rapide par opération dans la fenêtre comparable ; le natif vécu attend aussi. Réduire UndoLimit serait un changement de fonctionnalité, refusé.
- **Distribution** : médiane CI ~7 511 ms contre plafond 8 000 — la distribution chevauche le plafond par construction ; un flip reste possible dans une fenêtre machine lente (ex. journal 233, TXT-07 + TXT-08 ensemble, ratio CPU/mur 0,02, fermé par concordance au 234). Un flip avec la signature pompe nommée se ferme par journal concordant ; une signature différente (coût CPU librairie, témoin natif rapide dans la même fenêtre) rouvre l'item.
- **Preuves** : journaux CI 213/214/215/233/234 + locaux 211/214 ; pièges V3/V4 conservés en surveillance.

## Journal 248 (run 48761985188, master 0bbf255, post-merge) — 303/304, TXT-07 Lent à signature pompe (Lent OK Samuel), PERF-09 revenu OK, relance après 248

Bilan fusionné 304 verdicts uniques recomptés par script (shards 74+79+76+75, 0 doublon/manquant) : OK 303 · Lent 1 · Crash 0 · Gel 0 · Anomalie 0 (99,7 %). CI 248 : Crash = 0 · Gel = 0 · Lent = 1 · Anomalie = 0 · OK = 303 · 99,7 % de réussite (base 304). Code jugé 5f17fc7c50596a8ed88c0ea5cb3e0075d697839f inchangé (relance 0bbf255c520cf7fe5055877014470fc66de81f62, documentation seule) ; console 372/372 ; 0 constat Crash/Gel/Anomalie aux 4 shards, VIE-15 verdict exceptions Dispatcher OK, FUZZ-01/FUZZ-03 OK = filet Dispatcher 0 ; HORM-11 ✓ 201 417. Comparatif vs 247 : OK 303→303 (stable), Crash 0→0 (stable), Gel 0→0 (stable), Lent 1→1 (stable), Anomalie 0→0 (stable), échecs au total 1→1 (stable), taux 99,7 %→99,7 % ; seuls deltas de statut par script : PERF-09 Lent→OK et TXT-07 OK→Lent, aucune régression. Seul échec : TXT-07 Lent, jugée 8 100 ms contre plafond absolu 8 000 (dépassement 100 ms, normalisée 8 262, facteur 0,98 diagnostic ; 247 : jugée 7 612). Signature pompe nommée par les pièges, conforme au mécanisme du Lent OK décidé par Samuel le 2026-12-11 05:19 EST : V3 attente=True (ratio CPU/mur pondéré Undo+Redo 0,13, 9/10 blocs < 0,50, coûtCPU=False ; médianes Undo 4,01 ms / Redo 4,99 ms, p95 6,00 ms, attente uniforme sans stalls isolés), V4 pompe nommée (chute du mural tardif 68,75 %, mural tardif/op 4,65 → 1,45 ms/op quand on pompe entre les opérations), base fraîche rapide des deux côtés (librairie 130 ms, médiane 0,39 ms ; témoin natif frais 99 ms) et fenêtre comparable 61-100 du natif vécu à 4,51 ms/op contre 4,92 librairie — le différé drainé par la pompe est substantiellement natif, aucun maillon CPU librairie. Verdict : flip TXT-07 à signature pompe = Lent OK documenté, aucun correctif, plafond 8 000 et assertions inchangés ; fermeture par journal concordant (signature différente = réouverture). PERF-09 ✓ jugée 9 363 ms (plafond 21 000) : l'épisode hôte du 247 reste fermé en continuité règle A révisée. Adjacents verts même journal : VAL-57 jugée 3 626 (plafond 4 500), TXT-09 jugée 6 536 (plafond 12 500), TXT-08 jugée 19 932, UIA-13 jugée 3 107 vs plafond 3 700 et normalisée 3 169 vs seuil 4 300, UIA-12 jugée 938, UIA-11 jugée 675, UIA-20 jugée 570, L4B-04 jugée 3 698, DPI-01 520, SEC-25 ✓. Preuve ×5 post-merge : le journal 248 n'est pas un 304/304, donc sous le comptage strict du cahier 20.6 le compteur repart à 0 (compte 0, concordance TXT-07 en attente au prochain journal) ; l'extension de la continuité règle A aux flips TXT-07 à signature pompe est une décision de Samuel en attente (sans son mot, le comptage strict s'applique ; avec son mot, le compteur se restaure sans perdre de journal : runs comptés 244 et 246, continuité 245, 247 et 248). Journal en artefact stress-journal-master-248, sauvegardé ~/workspace/user/files/journal-ci-248.txt. Relance après journal 248 par ce commit de documentation, qui inscrit aussi l'entrée « TXT-07 — Lent OK justifié » ci-dessus au registre (workflow_dispatch du workflow « Stress Windows » sur master refusé 403 « Resource not accessible by personal access token », rerun du run 48761985188 refusé 403 même message, PAT sans scope Actions ; code compilé inchangé, aucun plafond/seuil/assertion touché, compteur ×5 post-merge keyé sur le code jugé 5f17fc7, compte 0 en comptage strict). Branches : journal 249 propre (304/304, filet Dispatcher 0) = concordance TXT-07 fermée et Preuve ×5 post-merge 1/5 en comptage strict (3/5 si Samuel étend la continuité aux flips TXT-07 pompe), enchaîner les relances jusqu'à 5/5 post-merge puis pushes v60 sur v60-test selon la séquence ; reflip TXT-07 à signature pompe = Lent OK, concordance à nouveau ; signature TXT-07 différente (coût CPU librairie, témoin natif rapide en fenêtre comparable) rouvre l'item ; reflip PERF-09 à signature hôte complète = continuité règle A révisée ; tout autre échec = mécanisme d'abord selon les règles de boucle, compteur repart à zéro sur le nouveau code si correctif. Moment 2 de Samuel inchangé : tester master 5f17fc7 (UIA-13/14/19 avec auditeurs réels, VIE-04, L4B-04 au seuil T2, SEC-25, famille 50 000) — le CI headless ne prouve pas les chemins UIA réels (double preuve locale toujours requise) ; ne pas tester ce commit de relance comme version.

## Preuve ×5 master — journal 293 (440/440, 100 %), relance 2/5

Journal 293 : 440/440 OK, Crash 0 · Gel 0 · Lent 0 · Anomalie 0, filet Dispatcher 0, code jugé 5f7197eb6bb19b7587273384a4dc1188eaf9bf34 (push 257, lot correctif 292). Compteur ×5 : 1/5. Relance par commit de documentation (workflow_dispatch et rerun refusés 403, PAT sans scope Actions) ; code compilé inchangé, compteur keyé sur le sha du code jugé.

## Preuve ×5 master — journal 294 (439/440, PERF-09 Lent seul), relance

Journal 294 : 439/440, seul échec PERF-09 Lent 56611 ms (plafond 21000, segment poses 29434 > 8000), signature hôte complète non journalisée ; comptage strict : compteur remis à 0, continuité notée 294 en attente décision Samuel. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 295 (439/440, PERF-09 Lent seul), relance

Journal 295 : 439/440, seul échec PERF-09 Lent. Comptage strict : compteur 0, continuité 294,295 en attente décision Samuel (continuité par substance nommée). Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 296 (440/440, 100 %), relance 2/5

Journal 296 : 440/440 OK. Compteur strict 1/5 (continuité PERF-09 294,295 en attente décision Samuel). Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 297 (439/440, STY-15 Lent seul), relance

Journal 297 : 439/440, seul échec STY-15 Lent 46392 ms (décision timeout Samuel en attente, rien classé). Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 298 (439/440, STY-15 Lent seul), relance

Journal 298 : 439/440, seul échec STY-15 Lent 39120 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 299 (438/440, STY-15 + VAL-57 Lent), relance

Journal 299 : 438/440, Lent STY-15 45195 ms et VAL-57 11202 ms, aucun Crash/Gel/Anomalie. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 300 (439/440, STY-15 Lent seul), relance

Journal 300 : 439/440, seul échec STY-15 Lent 38432 ms (4e journal de suite STY-15 Lent : 297/298/299/300). Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 301 (440/440, 100 %), relance 2/5

Journal 301 : 440/440 OK. Compteur strict 1/5. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 302 (440/440, 100 %), relance 3/5

Journal 302 : 440/440 OK. Compteur strict 2/5. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 303 (439/440, PERF-09 Lent seul), relance

Journal 303 : 439/440, seul échec PERF-09 Lent. Comptage strict compteur 0 (était 2/5). Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 304 (439/440, PERF-09 Lent seul), relance

Journal 304 : 439/440, seul échec PERF-09 Lent 52513 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 305 (439/440, PERF-09 Lent seul), relance

Journal 305 : 439/440, seul échec PERF-09 Lent 65928 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 306 (440/440, 100 %), relance 2/5

Journal 306 : 440/440 OK. Compteur strict 1/5. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 307 (439/440, STY-15 Lent seul), relance

Journal 307 : 439/440, seul échec STY-15 Lent 41551 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 308 (438/440, HORM-18 + PERF-09 Lent), relance

Journal 308 : 438/440, Lent HORM-18 82161 ms et PERF-09 94544 ms, aucun Crash/Gel/Anomalie. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 309 (439/440, PERF-09 Lent seul), relance

Journal 309 : 439/440, seul échec PERF-09 Lent 11924 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 310 (439/440, PERF-09 Lent seul), relance

Journal 310 : 439/440, seul échec PERF-09 Lent 93332 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 311 (440/440, 100 %), relance 2/5

Journal 311 : 440/440 OK. Compteur strict 1/5. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 312 (439/440, STY-15 Lent seul), relance

Journal 312 : 439/440, seul échec STY-15 Lent 39496 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 313 (439/440, PERF-09 Lent seul), relance

Journal 313 : 439/440, seul échec PERF-09 Lent 92836 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.
## Preuve ×5 master — journal 314 (438/440, STY-15 + STY-20 Lent), relance

Journal 314 : 438/440, Lent STY-15 jugée 4482 ms (plafond 4000, piège lentOkProposable, égal 95 % du direct) et STY-20 28594 ms (plafond 20000, 1200 cas fuzz, 0 faute), aucun Crash/Gel/Anomalie. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.


## Preuve ×5 master — journal 315 (440/440, 100 %), relance 2/5

Journal 315 : 440/440 OK. Compteur strict 1/5. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 316 (440/440, 100 %), relance 3/5

Journal 316 : 440/440 OK. Compteur strict 2/5. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 317 (439/440, STY-15 Lent seul), relance

Journal 317 : 439/440, seul échec STY-15 Lent 40817 ms. Comptage strict compteur 0 (était 2/5). Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 318 (440/440, 100 %), relance 2/5

Journal 318 : 440/440 OK. Compteur strict 1/5. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 319 (438/440, PERF-09 + TXT-27 Lent), relance

Journal 319 : 438/440, Lent PERF-09 92906 ms et TXT-27 3377 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 320 (438/440, PERF-09 + STY-15 Lent), relance

Journal 320 : 438/440, Lent PERF-09 12510 ms et STY-15 48415 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 321 (440/440, 100 %), relance 2/5

Journal 321 : 440/440 OK. Compteur strict 1/5. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 322 (439/440, STY-15 Lent seul), relance

Journal 322 : 439/440, seul échec STY-15 Lent 39712 ms. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 323 (436/440, Lent HORM-18/PERF-09/STY-15/VAL-57), relance

Journal 323 : 436/440, échecs Lent HORM-18 142358 ms, PERF-09 49708 ms, STY-15 42330 ms, VAL-57 11478 ms, aucun Crash/Gel/Anomalie. Comptage strict compteur 0. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 324 (440/440, 100 %), relance 2/5

Journal 324 : 440/440 OK. Compteur strict 1/5. Code jugé 5f7197e inchangé. Relance documentation seule.

## Preuve ×5 master — journal 325 (440/440, 100 %), relance 3/5

Journal 325 : 440/440 OK. Compteur strict 2/5. Code jugé 5f7197e inchangé. Relance documentation seule.

## STY-15 — Lent OK documenté, alignement coût natif (décision Samuel 2026-12-12 07:49 EST)

Mécanisme nommé : coût de layout natif du Table WPF à 20 000 cellules, parité native prouvée par le témoin structure égale du piège v3 (mêmes cellules/paragraphes/runs, colonnes étoile, bordures/padding par cellule). Mesures : local Samuel natif 128 s, notre contrôle 159 s, ancien timeout scénario 60 s impossible ; CI durée jugée 3,0-4,8 s (journaux 293-325), ancien plafond 4 000 ms chevauché par la distribution. Application : timeout 60 → 300 s, plafond jugé 4 000 → 6 000 ms. Vérification de justesse et comparaison au témoin natif inchangées. Journal 326 : 440/440 (compteur strict 3/5 avant ce push ; ce push touche StressTest, nouveau code jugé, compteur repart à 0).

## Continuité ×5 par substance nommée — PERF-09 et MAX-06 (décision Samuel 2026-12-12 07:49 EST)

Un Lent PERF-09 dont le piège nomme stalls + cpuThread quasi nul + pauses GC réfutées + témoin natif stallé + sondes librairie rapides compte comme continuité ×5 (compte inchangé, run noté), même si un critère formel de la règle A manque. Même branche pour les épisodes machine nommés de MAX-06. Plafond PERF-09 21 000 et assertions inchangés. Signature différente (CPU librairie, témoin rapide) rouvre normalement.

## SEC-39 / VAL-08 — plafonds « sans auditeur », exposition liste fermée gardée (décision Samuel 2026-12-13)

- **Statut** : signature locale sous auditeur réel documentée, **pas** un classement
  « Lent OK » et aucun verdict changé : SEC-39 reste Lent et VAL-08 reste Anomalie
  dans les journaux locaux sous auditeur ; les plafonds (SEC-39 2 000 ms jugées,
  VAL-08 pose 50 000 < 5 000 ms) sont des **plafonds sans auditeur** — au CI sans
  auditeur, SEC-39 ≈ 57 ms et VAL-08 ≈ 575 ms. Samuel garde l'exposition des items
  liste fermée (contrat VAL-65 option B) en connaissance du prix ci-dessous ;
  relever les plafonds ou classer en silence est refusé.
- **Mécanisme nommé** : sous auditeur UIA réel, chaque mutation (pose de source,
  sélection) d'un ComboBox fermé à grand volume paie une marche/relecture client
  complète des enfants exposés. Coût propre librairie ≈ 1 % (pose sync 36-53 ms,
  `GetChildrenCore` 90-98 ms/100 000, descente cores 16-21 ms/100 000, 0 conteneur
  réalisé) ; la tempête PropertyChanged (Name/IsEnabled/IsOffscreen, 3/item) est
  levée par le framework (`UpdateSubtree`), pas par la librairie.
- **Mesures locales Samuel (Release, auditeur réel)** :

  | Journal | SEC-39 jugée (plafond 2 000) | par segment 100 000 | VAL-08 pose 50 000 (plafond 5 000) | chargement piège VAL-08 |
  |---|---|---|---|---|
  | 2026-12-12 18 h 11 (push 257, facteur 0,89) | 43 291 ms | ~10 645-10 719 ms = ~107 µs/item | 5 257 ms = 105 µs/item | 5 300 + 5 317 ms = ~106 µs/item |
  | 2026-12-12 21 h 16 (push 261, levier A, facteur 0,95) | 89 689 ms | 22 148-22 722 ms = ~223 µs/item | 5 913 ms = 118 µs/item | 5 755 + 5 576 ms |
  | 2026-12-13 11 h 11 (push 262, retour arrière levier A + garde P3, facteur 1,04) | 95 885 ms | 23 251-24 267 ms = ~238 µs/item | 8 887 ms = 178 µs/item | 7 387 + 7 290 ms = ~147 µs/item |

  Le retour arrière du levier A n'a donc **pas** restauré l'état du 18 h 11 :
  SEC-39 reste à ~2,2× et VAL-08 monte à 1,69× le 18 h 11. Au journal du
  2026-12-13, les compteurs PASSES-SEC39 montrent 0-1 `ChildrenInvalidated` par
  segment, sourcés au ComboBox seul (garde P3 prouvée : plus aucun signal des
  peers d'items), `DiagEnfantsMaterialisesUIA +100 001` par segment (relecture
  client complète à chaque mutation) et 67 078-113 007 PropertyChanged livrés
  par segment (somme 371 004/400 000 : la livraison déborde d'un segment sur
  l'autre). Le prix de référence du contrat reste ~107 µs/item/mutation (état
  mesuré du 18 h 11) ; l'excès actuel (~2 quanta par segment SEC-39) n'est pas
  attribué : hypothèse principale = auditeur de plus en plus chargé au fil du
  run (81 auditeurs EventMap à ~2 min du run du 2026-12-13, 151 à ~3,5 min,
  **28 051 à VALSTATE-03**, scénario 428/440, ~66 min ; SEC-39 est le scénario
  258/440 à ~38 min et VAL-08 le 368/440 à ~63 min, sans relevé d'auditeurs à
  ces instants avant le lot 263). Hypothèses concurrentes non réfutées :
  compteur PASSES-SEC39 lui-même (abonné `TreeScope.Subtree` depuis le lot 261,
  absent au 18 h 11) et état du client externe. Les relevés `COUT-AUDITEUR`
  du lot 263 (auditeurs + âge du processus + µs/item à SEC-39 et VAL-08,
  journal-seul, seuils pré-enregistrés dans le journal) tranchent au prochain
  run local.
- **Borne** : linéaire en nombre d'items exposés, par mutation ; 10 000 items
  ≈ 1,1 s/mutation au quantum de référence, 50 000 ≈ 5,3 s, 100 000 ≈ 10,7 s
  (×4 mutations SEC-39 = 43 s). Sans auditeur : aucun coût (marquage paresseux
  `ChildrenValid=false`, push 259).
- **Escalade** : assumée par le contrat d'exposition (c'est le prix de la
  navigation lecteur d'écran liste fermée complète), bornée par le plafond de
  matérialisation 100 000 items ; aucun O(n) caché supplémentaire côté librairie
  mesuré. L'excès au-delà du quantum de référence, lui, n'est pas borné tant
  que son mécanisme n'est pas nommé — d'où les compteurs du lot 263.
- **Réouverture / fermeture** : si `COUT-AUDITEUR` réfute l'hypothèse auditeur
  chargé (auditeurs stables ~150 et coût ~2× le quantum), l'excès redevient un
  problème de fonctionnement à corriger (signal/handler restant), pas une
  signature à documenter. Si elle est confirmée, la signature locale attendue
  est : SEC-39 Lent et VAL-08 Anomalie sous auditeur, amplitudes lues avec le
  relevé d'auditeurs du même journal ; tout écart de mécanisme (segment
  différent, assertion fonctionnelle touchée, coût propre librairie en hausse)
  rouvre l'item.

- **Mise à jour lot 264 (journal 2026-12-13 16 h 21)** : troisième état, ni
  confirmation ni réfutation propre de l'hypothèse « auditeur chargé
  croissant » : SEC-39 jugée 86 718 ms (segments 214-218 µs/item,
  26 672 auditeurs) contre VAL-08 pose 6 062 ms (121 µs/item,
  27 190 auditeurs) — +1,9 % d'auditeurs, −44 % de coût/item. Le témoin
  F50000 SEC-39 sans compteur PASSES paie ~118 µs/item sous les mêmes
  auditeurs ; confondant principal restant = compteur PASSES abonné
  `TreeScope.Subtree` pendant les seuls segments jugés SEC-39 (quantum
  fixe supplémentaire, relecture +100 001/segment). Discriminant bras
  alternés journal-seul du lot 264 (SANS / AVEC-LES-DEUX / SANS /
  STRUCTURE-SEULE / PROPRIETE-SEULE, lectures pré-enregistrées) : ratio
  ≥ 1,5 = PASSES prouvé, sortir le compteur du chemin jugé (décision
  alors à appliquer, gain attendu jugée ~86 718 → ~47 000 ms, reste Lent
  sous auditeur) ; 0,85-1,15 = confondant réfuté, excès à réattribuer.
  MAX-04 reconfirmé au même journal : bascule 21 955 ms, témoin natif
  ratio 2,15, pompe client 75,1 % ; VAL-57 ratio forme 1,06 reconfirmé.

- **Mise à jour 2026-12-19 (journal local v0.2.1, lot v0.2.2)** : VAL-08
  Anomalie 5 477/5 000 = 109,5 µs/item et SEC-39 Lent 44 755/2 000 =
  ~111,9 µs/item, dans le quantum de référence documenté (105-117 µs/item),
  SEC-39 à 24 ms du 44 731 du lot 266. Signature locale sous auditeur
  exactement documentée, ni épisode hôte ni régression, aucun levier
  librairie à contrat inchangé (leviers A/coalescence déjà réfutés par la
  mesure), aucun plafond touché, défaut
  `ExposeItemsToAutomationWhenClosed=true` non touché sans le mot de
  Samuel (opt-in false disponible pour les grosses listes). Discriminants
  déjà journalisés : `COUT-AUDITEUR` (auditeurs + µs/item), décomposition
  pose sync / pompes, `PASSES-SEC39` par segment. **Seuils de réouverture**
  (correctif d'abord, pas de reclassement) : pose VAL-08 ou segment SEC-39
  > ~135 µs/item (> ~6 750 ms la pose), ou pose sync dominante, ou
  conteneurs liste fermée >= 100, ou dépassement sans auditeur (CI), ou
  assertion fonctionnelle touchée.

## VAL-57 — Lent OK documenté, segment TagBox = forme d'arbre (décision Samuel 2026-12-13, « tout ça »)

- **Verdict** : Lent OK documenté. Aucun correctif librairie à chercher ; plafond absolu 4 500 ms, garde de segment « TagBox pose 6000 tags » 2 500 ms et assertions inchangés.
- **Mesure locale (journal 20261213-111113-231, auditeurs réels)** : jugée 15 119 ms, segment coupable « TagBox pose 6000 tags » 12 441 ms > garde 2 500 ms ; décomposition : pose 0 ms, pompe 12 439 ms, layout 0 ms ; segmenté : drain Render 11 592 ms (5 000 pastilles, layouts +1), mesure forcée panneau 37 ms, UpdateLayout 44 ms, pompe Background résiduelle 488 ms ; répétition chaude 11 999 ms (même signature, pas un épisode) ; panneau WrapPanel non virtualisant, 5 001 enfants, 6 000 tags (plafond pastilles 5 000).
- **Mécanisme nommé, seuil pré-enregistré atteint** : témoin-forme PIEGE-VAL57-FORME (même forme d'arbre, 5 000 pastilles sans librairie) total 12 726 ms, drain Render 11 402 ms, ratio forme/TagBox 1,05 — seuil pré-enregistré « témoin-forme ≥ 90 % du TagBox segmenté ⇒ excès = forme d'arbre » atteint (105 %). Témoin natif WrapPanel 5 000 boutons : drain Render 7 971 ms (forme plus simple, ratio forme/boutons 1,45). Le coût est la génération/layout/rendu de 5 000 pastilles dans un WrapPanel non virtualisant, payé à parité par la forme témoin sans aucun code librairie ; aucun maillon librairie nommé (pose synchrone 0 ms, peers directs 10 004 lus en 22 ms).
- **Borne et escalade** : excès borné par le plafond pastilles (5 000) ; le coût grandit avec le nombre de pastilles affichées, qui est le contrat du contrôle (pas de virtualisation du panneau de pastilles) — pas de O(n) caché au-delà de l'affiché. En CI sans auditeur le segment reste sous la garde (journaux 293-325 : VAL-57 Lent seulement aux 299 et 323, jugée 3 626 au 248) ; le flip local avec auditeurs réels à cette signature est le Lent OK documenté.
- **Réouverture** : segment dominant différent (pose synchrone ou UpdateLayout ≥ 50 %), ratio témoin-forme ≤ 75 % à un journal suivant, ou assertion fonctionnelle touchée (Count hostile, SetValue/Binding) — correctif d'abord, reclassification seulement sur nouvelle preuve.

## MAX-04 — Plafond bascule 15 000 ms documenté « sans auditeur » (décision Samuel 2026-12-13, « tout ça »)

- **Verdict** : la borne interne de 15 000 ms des bascules répétées (cache) vaut **sans auditeur UIA**. Aucun correctif librairie à chercher ; borne 15 000 ms, borne froide 30 000 ms, plafond scénario 40 000 ms et assertions inchangés. Avec auditeurs réels, le dépassement à la signature ci-dessous est documenté, pas un bug.
- **Mesure locale (journal 20261213-111113-231, auditeurs réels)** : anomalie « Bascule 2 (répétée, cache) : 17 136 ms, attendu < 15 000 » ; bascules 3-5 journal-seul 25 778 / 25 988 / 25 789 ms ; bascule segmentée contrôle du scénario 34 619 ms : parse 21 ms, construction FlowDocument 795 ms (10 000 blocs), pose source 29 ms, pompe Background 1 104 ms, pose aperçu 5 ms, UpdateLayout 8 596 ms (24,8 %), pompe Background 2 25 885 ms (75,1 % — seuil pré-enregistré « pompe ≥ 50 % + enfants peer ≈ 10 000 ⇒ marche client dominante » atteint).
- **Parité native, seuil pré-enregistré atteint** : témoin natif PIEGE-MAX04-NATIF (même document, RichTextBox natif) cycle 2 répété 73 014 ms (pompe Background 36 466 + UpdateLayout 18 325 + pompe 18 216), ratio natif/librairie 2,11 — seuil pré-enregistré « cycle natif répété ≥ 50 % de la bascule librairie ⇒ coût natif/client dominant » atteint à 211 % : la librairie est plus de deux fois plus rapide que le natif comparable dans la même fenêtre avec auditeurs. Témoin frais sans peer matérialisé : 36 308 ms, même répartition (pompe 75,2 %) — la marche client ne vient pas d'une matérialisation librairie.
- **Borne et escalade** : le coût est la marche UIA du client auditeur sur ~10 000 blocs promus sous le peer + le formatage natif du document de ~1M caractères ; borné par la taille du document (plafond MaxInputLength 1M), pas d'escalade cachée. Sans auditeur (CI), les bascules répétées mesurées 14 002-14 641 ms (round 4) tiennent sous la borne.
- **Réouverture** : dépassement sans auditeur, UpdateLayout dominant (≥ 50 %) à un journal suivant, témoin natif rapide (ratio ≤ 20 % selon le seuil pré-enregistré du piège), ou assertion fonctionnelle touchée — correctif d'abord.

## Lot 266 — partiel « À regarder » 2026-12-13 20 h 27 (73/81), planchers sous auditeur et nettoyage des pièges prouvés

Journal `journal-20261213-202740-242.txt`, push 265 `90df029`, facteur 0,86,
durée murale 32 min 25 s. Les 5 items volet B : MAX-04 Anomalie bascule 2
22518/15000 (segmentée pompe 75,4 %, UpdateLayout 24,5 %, parse 13 ms,
témoin natif cycle 2 55951, ratio 1,88 segmentée / 2,48 bascule jugée,
3e confirmation après 2,11 et 2,15) ; VAL-08 Anomalie pose 5871/5000
(117,4 µs/item, pose sync 18 ms, GetChildren 10 ms, cores ~0) ; SEC-39
Lent jugée 44731/plafond 2000 sans auditeur (4 segments 10994-11159 ms,
110-112 µs/item : quantum de référence restauré après retrait du compteur
PASSES, discriminant reconfirmé AVEC 222,2 / PROPRIETE 229,5 /
STRUCTURE 148,6 contre SANS 116,4 µs/item) ; VAL-57 Lent jugée 9827,
segment TagBox 7372/garde 2500 (ratio forme 1,04, 3e confirmation) ;
STY-15 Lent jugée 151963/plafond 6000 sans auditeur (aperçu sync 1288 ms,
pompe ~149 s ; EGAL 151382 = 107 % LIBDIRECT, aucun levier).
Aucun levier librairie prouvé à exposition égale sur les 5 : coût propre
mesuré 0-3 % (parse/construction/cores/pose sync), le reste est marche
client UIA + formatage natif, à parité ou mieux que le natif comparable.
Tenir les bornes sous auditeur exigerait de réduire l'exposition
(enfants liste fermée, liens promus, pastilles, cellules) = décision
contrat de Samuel, non appliquée. Plafonds/assertions/verdicts inchangés.
Nettoyage journal-seul lot 266 (durée murale seulement, jugée inchangée) :
SEC-39 discriminant+F50000 retirés (~47,8 s), VAL-08 piège ouverture+
F50000 retirés (~22,1 s), VAL-57 répétition+segmenté+témoins retirés
(~39,3 s), MAX-04 défilement segmenté/témoin frais retirés, bascules
après échec limitées à 1, témoin natif 1 cycle (~250,0 s), STY-15
variantes 5000 cellules et secondaires sautées en régime lent
(842,5 s -> ~126 s attendues). Gain mural total attendu ~1075 s
(~17,9 min), partiel ~32,4 -> ~14,5 min à signature égale.
Réouvertures : segment SEC-39 > ~135 µs/item, ouverture VAL-08 jugée
> ~1000 ms, pose/layout VAL-57 >= 50 % du segment, MAX-04 UpdateLayout
dominant ou ratio natif <= 20 %, STY-15 egal < 70 % libDirect ou hôte
>= 30 % à 5000 cellules -> ré-ajouter le piège retiré (historique git)
ou re-mesurer à taille pleine avant tout classement.

## Lot 267 — partiel « À regarder » 2026-12-13 21 h 40 (34/40), signatures restantes et nettoyage MAX-04

Journal `journal-20261213-214051-651.txt`, push 266 `9f69f5a`, facteur 0,97,
durée murale 10 min 18 s, composition 40/440 (pas-OK 8, zones 40, signes 2
[UIA-12, UIA-19]), historique 81 verdicts sauvegardé, recomposition pas-OK 6.
Aucun échec nouveau : VAL-08 (OK 5212, pose 4470 ms = 89,4 µs/item contre
117,4 à 20 h 27) et VALSTATE-03 (OK 765 ms, attente extension 0, auditeurs
251) rentrés ; restent UIA-13/14, MAX-04, SEC-39, STY-15, VAL-57, tous à
signature documentée. MAX-04 Anomalie bascule 2 20835/15000 (segmentée
pompe 75,7 %, UpdateLayout 24,2 %, parse 15 ms ; témoin natif cycle 57766,
ratio 2,05, 4e confirmation après 2,11/2,15/1,88) ; SEC-39 Lent jugée
36472 (segments 88-92 µs/item, sous le seuil de réouverture ~135) ; STY-15
Lent jugée 137493 (aperçu sync 1340 ms ; piège 5000 cellules : EGAL 8774 =
102 % LIBDIRECT, structureEgale=True, LIBCUSTOM 10024 = hôte +16,5 % —
entre le seuil Lent OK proposable < 10 % et le seuil levier hôte 30 %,
secondaires sautées en régime lent : discriminant conservé, aucun nettoyage
sûr) ; VAL-57 Lent jugée 5453, segment TagBox 3484/garde 2500 (pose 0,
pompe 3482, layout 0). Planchers sous auditeur reconfirmés, aucun levier
librairie à exposition égale, plafonds/assertions/verdicts inchangés.
Nettoyage journal-seul lot 267 (durée murale seulement, jugée inchangée) :
MAX-04 témoin natif retiré (~91,9 s) et bascule après échec retirée
(~20,8 s), bascule segmentée contrôle conservée comme discriminant
(~28,9 s exclues). Gain mural attendu ~112,7 s à signature égale.
Réouvertures : MAX-04 segmentée pompe < 50 % ou UpdateLayout >= 50 % ou
bascule jugée hors zone 17-23 s sous auditeur ou bascules jugées 1-2
divergentes > 10 % -> ré-ajouter le piège retiré (historique git) avant
tout classement ; STY-15 hôte >= 30 % ou egal < 70 % libDirect ->
re-mesurer à 20000 cellules.

Nettoyage UIA-13 intégré au lot 267 (§3.2) : témoin natif A2
PIEGE-UIA13-NATIF (~4,5 s mural, parité quanta native répétée :
invokeDelayNatif 4282 contre quanta librairie 4001 + 3992) et
PIEGE-UIA13-POMPE1 (~25,3 s mural, pompe1 jugée 60 ms au régime
actuel, discriminant conçu pour pompe1 > 600 ms) retirés,
journal-seul, jugée UIA-13 inchangée ; PIEGE-UIA13-ISENABLED +
LireCompteursUia13 conservés avec chrono d'exclusion propre,
synthèse PIEGE-UIA13-COMPTABILITE conservée. Gain mural combiné
~29,8 s ; avec MAX-04, partiel attendu ~7 min 56 s à signature
et composition égales (composition réduite par les zones lot 267
en plus). Réouverture : pompe1 jugée > 600 ms à un journal
suivant -> ré-ajouter le piège (historique git).

## Lot 268 — partiel « À regarder » 2026-12-14 06 h 18 (24 scénarios, 19 OK, Lent 4, Anomalie 1), réouvertures journal-seul

UIA-13/14 rentrés OK (quanta disparus, levier fond indécis : quantum
absent en sync aussi au discriminant). Restent, à signature déplacée :
UIA-20 Lent 2020/1800 (régime lent récurrent, même travail compteurs
identiques, CPU = travail réel) ; MAX-04 Anomalie bascule 1 froide
36173/30000 (segmentée contrôle 25909, bascule 2 non mesurée, boucle
cassée) ; SEC-39 Lent 57987, segments 142-148 µs/item, au-dessus du
seuil de réouverture ~135 (4/4 segments) ; STY-15/VAL-57 planchers,
pièges non supprimables. Lot 268 journal-seul uniquement, aucun
verdict/plafond/assertion touché, aucune décision Samuel appliquée
(pas d'exclusion quanta UIA-13/14, pas d'exposition opt-in, pas de
connus non bloquants) : MAX-04 bascule 1 jugée segmentée dans son
chrono (pompe Background / UpdateLayout / pose aperçu
parse+construction, coût mural nul) + bascule 2 mesurée après échec
en temps exclu + témoin natif ré-ajouté (réouverture écrite du lot 267 :
bascule jugée hors zone -> ré-ajouter avant classement, coût mural
attendu ~85-95 s gardé malgré le coût) ; UIA-20 témoin natif même
churn 10 lots x 50, mêmes sous-chronos (natif ~1700 = parité native
sous auditeur, dossier décision ; natif ~1000 et librairie ~1700 =
maillon librairie coalescence StructureChanged) ; SEC-39 discriminant
PASSES bras alternés ré-ajouté (réouverture >135 déclenchée ; bras
SANS frais ~142-148 = régime auditeur/client général, SANS ~110-116
= état du combo jugé ; perturbation propre du discriminant notée :
les bras abonnés gonflent leur segment, seul SANS est comparable aux
jugés). Zones lot 268 : familles UIA/MAX/SEC + UIA-20/MAX-04/SEC-39/
STY-15/VAL-57, union pas-OK + signes au prochain partiel.

## Lot 269 — optimisation STY-15/SEC-39 (directive Samuel 2026-12-14 06 h 39) + pièges CHUNKS/STYLE

Le lot 268 journal-seul (v0.1.70, push 268 `f17d02a`) était déjà poussé
à 06 h 37 EST, avant la directive de 06 h 39 ; CI 338 : 440/440 OK
(Crash/Gel/Lent/Anomalie 0). L'optimisation arrive donc en lot 269
(v0.1.71). Patch librairie contrat/rendu inchangés (rapport
optim-sty15-sec39-2026-12-14) : MarkdownParser découpe de rangée par
tranches sans échappement/code (parse tableau géant -36 % mesuré
console sur ~13,5 ms, fuzz équivalence 4000 sources identique) ;
RichTextBoxCustom estimation de hauteur arrêtée dès le seuil prouvé ;
ComboBoxCustom gardes générateur jamais démarré + fast-path style
avant résolution + capacités pré-dimensionnées, HelpersInternes nom
sans marqueur en un balayage (gain SEC-39 estimé 400-1600 ms sur
57987, à confirmer au prochain partiel, DiagFastPathStyleLibrairie
~+100000/segment attendu comme preuve du chemin). Pièges STY-15 v3
journal-seul temps exclu ajoutés à 5000 cellules : CHUNKS (10 tables
x 500, pompe prédite ~3,1 s si quadratique par-table vs ~9,3-10,3 s
si global ; seuil <= 50 % pompe EGAL = levier découpage, >= 85 % =
réfuté) et STYLE (locaux -> style implicite, total build+pompe ;
seuil total <= 90 % EGAL = patch renderer). Mural ajouté attendu
sous auditeur ~17-24 s (CHUNKS ~5,5-12,5 s + STYLE ~11,7 s), temps
exclu. Aucun verdict/plafond/assertion touché. Décisions de contrat
chiffrées, rien appliqué sans le mot de Samuel : découpage en
morceaux si CHUNKS prouve (pompe géant 137 s -> ~22 s en 10
morceaux), plafond cellules 20000 -> ~3300 pour rentrer sous
6000 ms, exposition opt-in SEC-39 (57987 -> ~509 ms), plafond de
matérialisation 100000 -> 10000 (~6,0 s). Zones lot 269 : familles
UIA/MAX/SEC/STY + UIA-20/MAX-04/SEC-39/STY-15/VAL-57.

## Lot 272 — partiel « À regarder » 2026-12-14 11 h 22 (98 scénarios, 94 OK, Lent 3, Anomalie 1), nettoyage journal-seul

Journal `journal-20261214-112213-145.txt`, push 271 `2da7178`,
v0.1.73, facteur 0,88, durée murale ~14 min 46. Pas-OK : MAX-04
Anomalie (bascule 2 répétée 22534/15000, bascule 1 froide jugée
segmentée 22266 pompe Background 99,9 %), SEC-39 Lent jugée 50697
(segments 115,7-134,1 µs/item, sous le seuil ~135), STY-15 Lent
jugée 149029 (géant 148548), VAL-57 Lent (segment TagBox 3933/2500).
UIA-20 rentré OK (jugée 1238/1800). Lot 272 journal-seul
uniquement, aucun fichier librairie hors Version.cs, aucun
verdict/plafond/assertion touché, décisions de contrat en attente
NON appliquées (pas de découpage tableaux, pas de plafond
cellules/matérialisation, pas d'exposition opt-in, pas de connus
non bloquants, pas d'exclusion quanta).

Nettoyage des pièges ayant livré leur preuve (chaque retrait a sa
ligne journal « nettoyage lot 272 : … ; réouverture si … ») :
MAX-04 témoin natif + segmentée contrôle (~76,0 s exclues ; ratio
natif 1,44, 5e confirmation ; segmentation bascule 1 jugée gardée
coût nul, bascule 2 après échec gardée) ; STY-15 v3 discriminant
complet (~49,4 s ; EGAL 108 % LIBDIRECT structure égale, CHUNKS
pompe 1002/9383 = 10 % levier découpage prouvé, STYLE 96 % locaux
conservés) ; SEC-39 discriminant PASSES 5 bras (~35,3 s ; bras
1-SANS 109,9 µs/item, jugés sous le seuil ; ligne réouverture
segments >135 µs/item gardée au point de retrait) ; UIA-19
LIVRAISON 4 bras (~17,3 s ; A 2/3 ms, B 2/3 ms, C 1/0 ms, D
1/356 ms) et LATENCE réduite aux bras 1-calme + 2-burst (bras
3/4 retirés, latences 2/10 ms contre calme 5 ms ; ÉCART À LA
RÈGLE écrit au helper : sentinelle calme/burst gardée malgré la
preuve du jour, latence du cœur variable, burst seul écart
185 ms, coût gardé ~8 s exclues) ; QUANTUM v2 UIA-14 (~13,9 s ;
addSync 0/3991/4001 contre fond 28/59, levier fond prouvé) ;
STY-11 géant/budget (~8,1 s ; repose budget 228 ms < 1500) ;
UIA-12 témoin chaud PIEGE179 (~4,4 s ; jugée 781 OK, témoin
441 ms) ; appels PORTES UIA-12/13/14/19 (~5,3 s ; 8 lectures
porte=ouvertes, helper PiegePortesUia intact, mutations et
attentes jugées inchangées) ; petits STY-08/STY-10/SEC-23
(~0,7 s ; correctifs prouvés / jugée non Lent). Gardés : MAX-07
conditionnel, STY-06, AUDITEURS-UIA, COUT-AUDITEUR/PASSES dans
les segments jugés, PIEGE-CACHE, contexte UIA, attentes bornées.

UIA-20 : témoin natif actuel non comparable (items bénins natif
26 ms contre hostiles librairie 993 ms, ratio 0,03 = prix des
gardes hostiles, coalescence réfutée) — libellé et seuils journal
corrigés ; témoin librairie BÉNIN ajouté (même churn 10x50
ItemBeninNatifUia20 dans ListBoxCustom, sous-chronos, seuils
pré-enregistrés : bénin <= 2x natif bénin => écart = gardes
hostiles ; bénin >> natif et >= 50 % du filet hostile => levier
template/peer) ; compteurs d'attribution des sondes par site
ajoutés journal-seul sans toucher la librairie (premier cadre
librairie gardé + opération, ligne PIEGE-UIA20 sondesParSite).
Temps exclu, verdict inchangé.

Étiquettes trompeuses corrigées journal-seul : synthèse SEC-39
(bras 3-SANS 12 ms sans marche jamais moyenné, référence bras 1
seul 109,9 µs/item, ratio AVEC/SANS1 = 2,00 et non 3,98) ;
attributions d'étapes hors temps exclu (▸, Étapes, Coût dominant
sur durées jugées par étape, brute et exclu nommés ; gardes de
segment inchangées sur la brute) ; comptes CHUNKS (le code du
piège ne survit pas : les comptes journalisés 500 cellules ne
comptaient que la première des 10 tables, pas les 5000 totales,
la pompe mesurée portait bien les 10 tables). DureeMs des signes
« À regarder » NON corrigée : sémantique de composition =
décision Samuel en attente (signes UIA-12/13/14/19 du partiel
11 h 22 calculés sur durée brute incluant l'exclu).

Zones lot 272 : id: seulement (UIA-12/13/14/19/20, MAX-04,
SEC-23, SEC-39, STY-08/10/11/15, 12 déclarations, compteur
console zones 9 -> 12), PushVise=272 ; composition prédite
~15 scénarios (zones + pas-OK VAL-57 + signes), ~8 min.
Décisions de contrat toujours en attente, inchangées : découpage
tableaux STY-15 (137 s -> ~22 s en 10 morceaux, prouvé CHUNKS),
plafond cellules ~3300, exposition opt-in SEC-39, plafond
matérialisation 10000, exclusion quanta UIA-13/14 (levier fond
prouvé, peut être inutile), connus non bloquants / STY-15 hors
essentiels, DureeMs signes.

## Lot 273 — partiel « À regarder » 2026-12-14 12 h 06 (15 scénarios, 11 OK, Lent 3, Anomalie 1), discriminant UIA-20 bénin

Journal `journal-20261214-120653-436.txt`, push 272 `fc6095e`,
v0.1.74, CI 342 440/440. Pas-OK inchangés : MAX-04 Anomalie,
SEC-39/STY-15/VAL-57 Lent. UIA-20 OK jugée 1187 ; témoin
librairie bénin exclu 269 ms contre natif bénin 28 (ratio 9,61),
hostile 1015 (ratio bénin/hostile 0,27), pompes bénin 240/269,
dSondesDiag 15399, dToString 510 (1/item, non-levier) : écart
bénin/natif réel, non attribué, entre les seuils lot 272
(> 2x natif mais < 50 % du filet hostile).

Lot 273 journal-seul uniquement, aucun fichier librairie hors
Version.cs, aucun verdict/plafond/assertion touché, aucun levier
librairie appliqué (attribution non prouvée, gardes
sélection/hostile sensibles), décisions de contrat en attente
NON appliquées. Discriminant ajouté au témoin bénin UIA-20 :
deltas des compteurs diag existants lus par réflexion (même
patron que LireDiagCache — SelectionSelectorGarde
EstImplique/coercitions/IndexReference/Vue, UiaHelper
inerte/retirer/neutralisations/sondes, BornesSecurite EgalSur)
avant pose, avant lots, après chaque phase de chaque lot
(ajouts, pompeAjouts, finditem, retraits, pompeRetraits —
lectures après capture du sous-chrono, avant Restart, aucun
sous-chrono gonflé), après lots et après retrait de la liste ;
lignes PIEGE-UIA20-BENIN-DIAG deltasPose/deltasLots/
deltasRetraitListe, phases agrégées (ms, part du filet,
compteurs clés) et lecture aux seuils pré-enregistrés
(1000 mutations, compte moyen ~35) : MUTATIONS appels >= 1000
et itérations EstImplique >= 17500 concentrées >= 70 %
ajouts+retraits sync contre < 1000 réfutées ; BALAYAGE entrées
balayées >= 17500 concentrées >= 70 % pompes contre < 1000
réfuté ; NEUTRALISATIONS >= 1000 contre <= 20 réfutées pour le
churn ; SONDES >= 5000 contre < 500 réfutées ; TEMPS part
pompes >= 70 % contre part sync >= 50 %. Leviers candidats
seulement après attribution : énumération des conteneurs
réalisés, génération au lieu d'empreinte, index connu interne,
FieldInfo statiques.

Zones lot 273 : id: seulement, resserrées aux 4 pas-OK du
partiel 12 h 06 (MAX-04, SEC-39, STY-15, VAL-57) + UIA-20
(5 déclarations, compteur console zones 12 -> 5), PushVise=273 ;
composition prédite ~7 scénarios (zones + signes MAX-09/STY-06),
durée dominée par MAX-04/STY-15/SEC-39. Décisions de contrat
toujours en attente, inchangées : découpage tableaux STY-15,
plafond cellules, exposition opt-in SEC-39, plafond
matérialisation, exclusion quanta UIA-13/14, connus non
bloquants / STY-15 hors essentiels, DureeMs signes.

Lot 274 pièce B — exposition ComboBox en opt-in (décision Samuel
2026-12-14 13 h 14, reco présentée 2 fois) :
ExposeItemsToAutomationWhenClosed (bool, défaut vrai =
exposition actuelle VAL-65 B, SEC-39 jugé sur le défaut
INCHANGÉ, aucun plafond/assertion SEC-39 touché). Faux, liste
fermée : aucun peer d'item exposé (champ d'édition seul en
éditable), ouverture = exposition complète, fermeture =
retrait, bascule à chaud notifiée (enfants marqués invalides +
InvalidatePeer si auditeur de structure). Sélection, clavier
fermé, Value, GetSelection, FindItemByProperty et peer détenu
fonctionnels fermé. Nouveau scénario UIA-21 (dénominateur
440 -> 441) : bascules petit combo + pose/sélections/
remplacement 100 000 items opt-in, segments gardés 2 000 ms
(quantum marche SEC-39 ~11 s/mutation sous auditeur, journal
2026-12-14 13 h 07 : jugée 44 050 ms, ~106-113 µs/item,
auditeurs=10) ; retour au défaut ré-expose prouvé sur petit
combo seulement (à 100 000 fermés, la relecture client se
paie une fois, documenté). Zones : + id:UIA-21 (6
déclarations, compteur console zones 5 -> 6), id:SEC-39 gardé.
PushVise/version = coordinateur du lot 274.

## Lots 274–279 + nettoyage (2026-12-14)

Découpage tableaux > 2 000 cellules (STY-15 local attendu ~17–24 s
contre 119 828 ms) et `ExposeItemsToAutomationWhenClosed` défaut vrai
(SEC-39 ~44 s → ~0,5 s à faux, UIA-21) ; CI 345 441/441, CI 349
440/441 (PERF-09). MAX-04/VAL-57 inchangés, décision en attente.
Journaux CI temporaires retirés du repo au nettoyage du 2026-12-14.
