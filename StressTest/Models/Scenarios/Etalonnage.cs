using StressTest.Services;

namespace StressTest.Models.Scenarios;

// =====================================================================
// CAL-01 — Filet de l'étalonnage machine (demande de Samuel,
// 2026-12-06 ; recalibration T3, 2026-12-06 soir ; modèle
// plafonds absolus, audit corrigé 2026-12-07).
//
// L'étalonnage lui-même vit au démarrage de l'application
// (EtalonnageMachine.MesurerAsync, une fois par session) :
// charges fixes (layout WPF sur contrôles librairie,
// allocations, collections) répétées par unité jusqu'à
// ≥ 200 ms par run, médiane de 3 runs en ms/unité,
// facteur = total mesuré / référence (bruts du
// 2026-12-06 : 3/7/18 ms/unité, total 28 — machine de
// Samuel en forme = 1,0 par construction) borné
// [0,5 ; 4,0]. Depuis le modèle plafonds absolus, le
// facteur n'échelonne plus aucun verdict : le verdict
// Lent compare la durée au plafond absolu audité du
// scénario (SeuilLentMs) et les seuils internes sont
// des plafonds de segment absolus à valeur inchangée
// (VAL-14, MAX-04, MAX-09…) ; le Timeout de gel est
// absolu et seule la fenêtre sans progression garde un
// échelonnage borné [1,0 ; 1,5]. Le facteur reste un
// diagnostic : durée normalisée au journal, alerte de
// régression du comparatif. CAL-01 prouve le calcul,
// l'ancrage, les plafonds, les gardes de segment et la
// fenêtre bornée — il ne re-mesure pas. La logique pure
// est aussi prouvée en console (TestsEtalonnage,
// extraction Etalonnage.g.cs).
// =====================================================================
public sealed class Cal01Etalonnage : ScenarioBase
{
    public override string Id => "CAL-01";
    public override string Groupe => "Harnais";
    public override string Titre => "Étalonnage machine : facteur diagnostic borné, plafonds absolus, fenêtre gel bornée";
    public override string Controle => "Harnais (EtalonnageMachine, ScenarioRunner)";
    public override string Description =>
        "Prouve le modèle plafonds absolus (audit corrigé 2026-12-07) : facteur borné [0,5 ; 4,0] depuis la mesure de démarrage " +
        "en ms/unité (runs ≥ 200 ms, médiane de 3), ancrage sur les bruts du 2026-12-06 (3/7/18 ms/unité → 1,0), " +
        "verdict Lent = durée > plafond absolu du scénario sans facteur (témoins des flips fermés : VIE-12, TXT-17, VAL-57, VIE-17, CLV-03, MAX-09, VAL-14, MAX-04), " +
        "gardes de segment nommées (VAL-57 TagBox, PERF-09 poses/texte), fenêtre sans progression bornée [45 s ; 67,5 s], " +
        "durée normalisée et alerte de régression du comparatif (diagnostic, pas un verdict), justification par coût dominant exigée au-delà de 3 000 ms, " +
        "repli 1,0 sur mesure dégénérée, et journal complet (ms/unité et unités/run). " +
        "La mesure vit au démarrage de l'app : les relances individuelles utilisent le facteur de session.";

    public override Task ExecuterAsync(ContexteScenario ctx)
    {
        ctx.Etape("Facteur borné");
        // Bornes : machine infiniment rapide -> 0,5 ; machine
        // infiniment lente -> 4,0 ; mesure = référence -> 1,0 ;
        // mesure dégénérée -> repli 1,0.
        double reference = EtalonnageMachine.ReferenceTotaleParUniteMs;
        ctx.VerifierEgal(0.5, EtalonnageMachine.FacteurDepuisMesure(0.01, reference), "Facteur plancher");
        ctx.VerifierEgal(4.0, EtalonnageMachine.FacteurDepuisMesure(10000, reference), "Facteur plafond");
        ctx.VerifierEgal(1.0, EtalonnageMachine.FacteurDepuisMesure(reference, reference), "Facteur à la référence");
        ctx.VerifierEgal(2.0, EtalonnageMachine.FacteurDepuisMesure(reference * 2, reference), "Facteur double");
        ctx.VerifierEgal(1.0, EtalonnageMachine.FacteurDepuisMesure(0, reference), "Mesure nulle -> 1,0");
        ctx.VerifierEgal(1.0, EtalonnageMachine.FacteurDepuisMesure(double.NaN, reference), "Mesure NaN -> 1,0");
        ctx.VerifierEgal(1.0, EtalonnageMachine.FacteurDepuisMesure(reference, 0), "Référence nulle -> 1,0");
        ctx.VerifierEgal(1.0, EtalonnageMachine.FacteurDepuisParUnite(0, 7, 18), "Charge layout dégénérée -> 1,0");
        ctx.VerifierEgal(1.0, EtalonnageMachine.FacteurDepuisParUnite(3, double.NaN, 18), "Charge allocations NaN -> 1,0");

        ctx.Etape("Ancrage 2026-12-06");
        // Bruts du 2026-12-06 (journal 224905 : 3/7/18
        // ms/unité) : facteur 1,0 par construction, dans
        // [0,9 ; 1,1] même à ±5 % par charge. Le journal
        // 221422 mesurait collections 15 (total 25) :
        // facteur 25/28 ≈ 0,89 — variance inter-runs de
        // l'ancienne mesure en une passe, que les runs
        // ≥ 200 ms réduisent.
        double ancrage = EtalonnageMachine.FacteurDepuisParUnite(3, 7, 18);
        ctx.VerifierEgal(1.0, ancrage, "Ancrage 3/7/18 -> 1,0");
        ctx.Verifier(ancrage >= 0.9 && ancrage <= 1.1, $"Ancrage {ancrage:0.00} hors [0,9 ; 1,1]");
        double plus5 = EtalonnageMachine.FacteurDepuisParUnite(3.15, 7.35, 18.9);
        ctx.Verifier(plus5 >= 0.9 && plus5 <= 1.1, $"Bruts +5 % : facteur {plus5:0.00} hors [0,9 ; 1,1]");
        double moins5 = EtalonnageMachine.FacteurDepuisParUnite(2.85, 6.65, 17.1);
        ctx.Verifier(moins5 >= 0.9 && moins5 <= 1.1, $"Bruts -5 % : facteur {moins5:0.00} hors [0,9 ; 1,1]");
        double variance221422 = EtalonnageMachine.FacteurDepuisParUnite(3, 7, 15);
        ctx.Verifier(Math.Abs(variance221422 - 25.0 / 28.0) < 0.001,
            $"Variance 221422 (3/7/15) : facteur {variance221422:0.000}, attendu 25/28 ≈ 0,893");
        ctx.Verifier(Math.Abs(EtalonnageMachine.FacteurDepuisParUnite(9.6, 22.4, 57.6) - 3.2) < 0.001, "Machine ×3,2 : facteur ≈ 3,2");
        ctx.VerifierEgal(4.0, EtalonnageMachine.FacteurDepuisParUnite(30, 70, 180), "Machine ×10 -> plafond 4,0");
        ctx.VerifierEgal(0.5, EtalonnageMachine.FacteurDepuisParUnite(0.3, 0.7, 1.8), "Machine ×0,1 -> plancher 0,5");

        ctx.Etape("Normalisation et médiane");
        ctx.VerifierEgal(3.0, EtalonnageMachine.NormaliserParUnite(210, 70), "210 ms / 70 unités");
        ctx.VerifierEgal(0.0, EtalonnageMachine.NormaliserParUnite(200, 0), "Unités nulles -> 0");
        ctx.VerifierEgal(0.0, EtalonnageMachine.NormaliserParUnite(0, 10), "Écoulé nul -> 0");
        ctx.VerifierEgal(2.0, EtalonnageMachine.Mediane3(3, 1, 2), "Médiane (3,1,2)");
        ctx.VerifierEgal(5.0, EtalonnageMachine.Mediane3(5, 5, 9), "Médiane (5,5,9)");

        ctx.Etape("Plafonds absolus");
        // Le verdict Lent ne dépend plus du facteur : même
        // durée, même plafond, même verdict à tout facteur
        // (le facteur n'entre plus dans EstLent). Témoins
        // des flips fermés par l'audit 2026-12-07 — les
        // durées sont celles des journaux 18-28.
        ctx.Verifier(EtalonnageMachine.EstLent(386000, 300000), "386 s > plafond 300 s : Lent");
        ctx.Verifier(!EtalonnageMachine.EstLent(300000, 300000), "Durée = plafond : pas Lent (dépassement strict)");
        // VIE-12 : médiane 2 007, max 2 759 — OK sous le
        // plafond 2 800 ; l'ancienne base 2 000 était
        // impossible (ratée de 7 ms par la médiane).
        ctx.Verifier(!EtalonnageMachine.EstLent(2759, 2800), "VIE-12 max 2 759 < plafond 2 800 : OK stable");
        ctx.Verifier(EtalonnageMachine.EstLent(2007, 2000), "VIE-12 médiane 2 007 > ancienne base 2 000 : la base était impossible");
        // TXT-17 : durées saines 2 216/2 434/2 047 sous le
        // budget 4 clics × 750 ms.
        ctx.Verifier(!EtalonnageMachine.EstLent(2434, 3000), "TXT-17 2 434 < plafond 3 000 : OK stable");
        ctx.Verifier(!EtalonnageMachine.EstLent(2047, 3000), "TXT-17 2 047 < plafond 3 000 : OK stable");
        // VAL-57 : run 28 à 4 246 sous le plafond par
        // segments 4 500.
        ctx.Verifier(!EtalonnageMachine.EstLent(4246, 4500), "VAL-57 run 28 (4 246) < plafond 4 500 : OK");
        // VIE-17 : régime sain sous 4 200, pic du run 23
        // attrapé.
        ctx.Verifier(!EtalonnageMachine.EstLent(3718, 4200), "VIE-17 régime sain 3 718 < 4 200 : OK");
        ctx.Verifier(EtalonnageMachine.EstLent(4718, 4200), "VIE-17 pic 4 718 > plafond 4 200 : Lent (le plafond attrape le pic)");
        // CLV-03 et MAX-09 : coûts délibérés sous leurs
        // plafonds par segments.
        ctx.Verifier(!EtalonnageMachine.EstLent(3641, 4000), "CLV-03 max sain 3 641 < 4 000 : OK");
        ctx.Verifier(!EtalonnageMachine.EstLent(107500, 110000), "MAX-09 somme des budgets 107 500 < 110 000 : OK");
        // Témoin VAL-14 : plafond de segment absolu 9 000 —
        // la pose saine passe, le gel historique est
        // attrapé sans aucun facteur.
        ctx.Verifier(!EtalonnageMachine.EstLent(7029, 9000), "Pose VAL-14 7 029 < plafond absolu 9 000 : OK");
        ctx.Verifier(EtalonnageMachine.EstLent(63106, 9000), "Gel historique VAL-14 (63 106 ms) attrapé par le plafond absolu 9 000");
        // Témoin MAX-04 : base 30 000 auditée sur les
        // maxima machine en forme (19 393 ms round 5) ; le
        // rendu de la machine ×3,2 historique (57 092 ms)
        // dépasserait — signe assumé du modèle, la durée
        // normalisée au journal nomme la machine.
        ctx.Verifier(!EtalonnageMachine.EstLent(19393, 30000), "Rendu MAX-04 machine en forme 19 393 < 30 000 : OK");
        ctx.Verifier(EtalonnageMachine.EstLent(57092, 30000), "Rendu MAX-04 57 092 > plafond absolu 30 000 : dépassement nommé, normalisée au journal");
        ctx.Verifier(57092 / 3.2 < 30000, "Équivalent forme MAX-04 (17 841 ms) sous le plafond 30 000 : la normalisée discrimine machine et librairie");

        ctx.Etape("Garde G1 (UIA-13, opt-in)");
        // G1 (décision Samuel 2026-12-09 15:37 EST,
        // dossier UIA-13 §4.3 option 1) : Lent seulement
        // si jugée > plafond ET normalisée > seuil
        // normalisé. UIA-13 seul l'active (3 700 / 3 300) ;
        // EstLent (plafond absolu) reste le défaut de
        // tous les autres scénarios.
        ctx.VerifierEgal(3017L, EtalonnageMachine.DureeNormaliseeMs(4495, 1.49), "Journal 138 : normalisée 4 495 / 1,49");
        ctx.Verifier(!EtalonnageMachine.EstLentG1(4495, 3700, 3017, 3300), "Journal 138 : jugée 4 495 > 3 700 mais normalisée 3 017 ≤ 3 300 : pas Lent");
        ctx.Verifier(EtalonnageMachine.EstEpisodeMachineG1(4495, 3700, 3017, 3300), "Journal 138 : épisode machine nommé");
        ctx.Verifier(!EtalonnageMachine.EstLentG1(3787, 3700, 3105, 3300), "Journal 139 : jugée 3 787 > 3 700 mais normalisée 3 105 ≤ 3 300 : pas Lent");
        ctx.Verifier(EtalonnageMachine.EstEpisodeMachineG1(3787, 3700, 3105, 3300), "Journal 139 : épisode machine nommé");
        // Détection +800 ms réels (coût normalisé 3 017
        // + 800 = 3 817) : Lent aux deux extrémités de
        // facteur — à 1,0 la jugée vaut 3 817, à 1,49
        // elle vaut 3 817 × 1,49 ≈ 5 687.
        ctx.Verifier(EtalonnageMachine.EstLentG1(3817, 3700, 3817, 3300), "+800 réels à facteur 1,0 : jugée 3 817 > 3 700 et normalisée 3 817 > 3 300 : Lent");
        ctx.Verifier(EtalonnageMachine.EstLentG1(5687, 3700, 3817, 3300), "+800 réels à facteur 1,49 : jugée 5 687 > 3 700 et normalisée 3 817 > 3 300 : Lent");
        ctx.Verifier(!EtalonnageMachine.EstEpisodeMachineG1(5687, 3700, 3817, 3300), "+800 réels : pas un épisode machine");
        // Bornes strictes des deux conditions.
        ctx.Verifier(!EtalonnageMachine.EstLentG1(3700, 3700, 3700, 3300), "Jugée = plafond : pas Lent (strict)");
        ctx.Verifier(!EtalonnageMachine.EstLentG1(3701, 3700, 3300, 3300), "Normalisée = seuil : pas Lent (strict)");
        ctx.Verifier(EtalonnageMachine.EstEpisodeMachineG1(3701, 3700, 3300, 3300), "Normalisée = seuil : épisode machine (≤)");
        ctx.Verifier(EtalonnageMachine.EstLentG1(3701, 3700, 3301, 3300), "Les deux dépassements stricts : Lent");
        // Sous le plafond : ni Lent ni épisode, même à
        // normalisée haute (limite préexistante du
        // plafond absolu à bas facteur, inchangée par G1).
        ctx.Verifier(!EtalonnageMachine.EstLentG1(3404, 3700, 4037, 3300), "Journal 128 : jugée 3 404 ≤ 3 700 malgré normalisée 4 037 : pas Lent (plafond absolu, inchangé)");
        ctx.Verifier(!EtalonnageMachine.EstEpisodeMachineG1(3404, 3700, 4037, 3300), "Journal 128 : pas un épisode machine (plafond non dépassé)");
        ctx.Verifier(!EtalonnageMachine.EstLentG1(1964, 3700, 2556, 3300), "Journal 125 : sous les deux seuils : OK");

        ctx.Etape("Gardes de segment");
        // VAL-57 : segments sains du journal 28 (TagBox
        // 1 620, ajouts 307) sous la garde 2 500 ; une
        // dérive TagBox à 2 800 est Lent nommé par segment
        // même sous le plafond total 4 500.
        var mesuresSaines = new List<(string, long)> { ("TagBox pose 6000 tags", 1620), ("TagBox 2000 ajouts directs au-delà du plafond", 307) };
        var gardesVal57 = new List<(string, long)> { ("TagBox pose 6000 tags", 2500) };
        ctx.Verifier(EtalonnageMachine.EvaluerGardesSegments(mesuresSaines, gardesVal57) == null, "VAL-57 segments sains : aucune garde dépassée");
        var mesuresDerive = new List<(string, long)> { ("TagBox pose 6000 tags", 2800) };
        ctx.Verifier(EtalonnageMachine.EvaluerGardesSegments(mesuresDerive, gardesVal57) is ("TagBox pose 6000 tags", 2800, 2500),
            "VAL-57 TagBox 2 800 > 2 500 : garde dépassée nommée");
        // PERF-09 régime B (runs 26-27) : poses 11 348 et
        // texte 19 435 — la première garde dépassée nomme
        // le segment coupable.
        var mesuresPerfB = new List<(string, long)> { ("10 000 poses source → contrôles", 11348), ("10 000 poses texte source → TextBox", 19435) };
        var gardesPerf = new List<(string, long)> { ("10 000 poses source → contrôles", 8000), ("10 000 poses texte source → TextBox", 4000) };
        ctx.Verifier(EtalonnageMachine.EvaluerGardesSegments(mesuresPerfB, gardesPerf) is ("10 000 poses source → contrôles", 11348, 8000),
            "PERF-09 régime B : garde poses dépassée (11 348 > 8 000), segment coupable nommé");
        // Segment absent : ignoré — la garde ne juge que
        // ce qui a été mesuré, pas de faux Lent.
        ctx.Verifier(EtalonnageMachine.EvaluerGardesSegments(new List<(string, long)>(), gardesPerf) == null, "Aucune mesure : aucune garde dépassée");

        ctx.Etape("Diagnostic : normalisée, régression, justification");
        ctx.VerifierEgal(120625L, EtalonnageMachine.DureeNormaliseeMs(386000, 3.2), "Normalisée 386 000 / 3,2");
        ctx.VerifierEgal(386000L, EtalonnageMachine.DureeNormaliseeMs(386000, 1.0), "Normalisée à facteur 1,0 = brute");
        ctx.VerifierEgal(5000L, EtalonnageMachine.DureeNormaliseeMs(5000, 0), "Facteur 0 -> brute");
        ctx.VerifierEgal(5000L, EtalonnageMachine.DureeNormaliseeMs(5000, double.NaN), "Facteur NaN -> brute");
        ctx.Verifier(EtalonnageMachine.RegressionNormalisee(1301, 1000), "Normalisée 1 301 > médiane saine × 1,3 : alerte comparatif");
        ctx.Verifier(!EtalonnageMachine.RegressionNormalisee(1300, 1000), "Normalisée = médiane × 1,3 : pas d'alerte (strict)");
        ctx.Verifier(!EtalonnageMachine.RegressionNormalisee(5000, 0), "Médiane dégénérée : pas d'alerte");
        ctx.Verifier(!EtalonnageMachine.JustificationCoutDominantRequise(3000), "Plafond 3 000 = 1,5 × base : justification non exigée");
        ctx.Verifier(EtalonnageMachine.JustificationCoutDominantRequise(3001), "Plafond 3 001 > 1,5 × base : justification par coût dominant exigée");
        ctx.Verifier(EtalonnageMachine.JustificationCoutDominantRequise(4500), "VAL-57 (4 500) : justification exigée et écrite au scénario");

        ctx.Etape("Fenêtre sans progression bornée");
        ctx.VerifierEgal(45000L, EtalonnageMachine.FenetreSansProgressionMs(0.5), "Fenêtre facteur 0,5 = plancher 45 s");
        ctx.VerifierEgal(45000L, EtalonnageMachine.FenetreSansProgressionMs(1.0), "Fenêtre facteur 1,0");
        ctx.VerifierEgal(64800L, EtalonnageMachine.FenetreSansProgressionMs(1.44), "Fenêtre facteur 1,44 (CI observé) = 64,8 s");
        ctx.VerifierEgal(67500L, EtalonnageMachine.FenetreSansProgressionMs(1.5), "Fenêtre facteur 1,5 = borne haute 67,5 s");
        ctx.VerifierEgal(67500L, EtalonnageMachine.FenetreSansProgressionMs(3.2), "Fenêtre facteur 3,2 bornée à 67,5 s (pas 144 s)");
        ctx.VerifierEgal(67500L, EtalonnageMachine.FenetreSansProgressionMs(4.0), "Fenêtre facteur 4,0 bornée à 67,5 s (pas 180 s)");
        ctx.VerifierEgal(45000L, EtalonnageMachine.FenetreSansProgressionMs(double.NaN), "Fenêtre facteur NaN -> 45 s");

        ctx.Etape("État de session");
        double facteur = EtalonnageMachine.Facteur;
        ctx.Verifier(facteur >= EtalonnageMachine.FacteurMin && facteur <= EtalonnageMachine.FacteurMax,
            $"Facteur de session {facteur:0.00} hors bornes [{EtalonnageMachine.FacteurMin} ; {EtalonnageMachine.FacteurMax}]");
        if (EtalonnageMachine.MesureFaite)
        {
            var (layout, allocations, collections) = EtalonnageMachine.MesuresParUnite;
            var (uLayout, uAllocations, uCollections) = EtalonnageMachine.UnitesParRun;
            ctx.Journal($"Mesures de session : layout {layout:0.00} ms/unité ({uLayout} unités/run), allocations {allocations:0.00} ms/unité ({uAllocations} unités/run), collections {collections:0.00} ms/unité ({uCollections} unités/run) — facteur {facteur:0.00}×.");
            ctx.Verifier(layout > 0 && allocations > 0 && collections > 0,
                "Mesures par unité nulles malgré MesureFaite");
            ctx.Verifier(uLayout > 0 && uAllocations > 0 && uCollections > 0,
                "Unités par run nulles malgré MesureFaite");
            ctx.VerifierEgal(facteur, EtalonnageMachine.FacteurDepuisParUnite(layout, allocations, collections),
                "Facteur de session = recalcul depuis les mesures par unité");
        }
        else
        {
            ctx.Journal("Étalonnage de session absent (échec au démarrage) : facteur 1,00× par défaut, journalisé au démarrage.");
            ctx.VerifierEgal(1.0, facteur, "Facteur par défaut sans mesure");
        }
        ctx.Journal($"CAL-01 : ancrage 3/7/18 -> 1,0 prouvé, facteur diagnostic borné, plafonds absolus (flips VIE-12/TXT-17/VAL-57 fermés, pic VIE-17 attrapé), gardes de segment (VAL-57, PERF-09), fenêtre gel bornée [45 s ; 67,5 s] ; facteur de session {facteur:0.00}×.");
        return Task.CompletedTask;
    }
}
