using StressTest.Services;

namespace StressTest.Models.Scenarios;

// =====================================================================
// CAL-01 — Filet de l'étalonnage machine (demande de Samuel,
// 2026-12-06 ; recalibration T3, 2026-12-06 soir).
//
// L'étalonnage lui-même vit au démarrage de l'application
// (EtalonnageMachine.MesurerAsync, une fois par session) :
// charges fixes (layout WPF sur contrôles librairie,
// allocations, collections) répétées par unité jusqu'à
// ≥ 200 ms par run, médiane de 3 runs en ms/unité,
// facteur = total mesuré / référence (bruts du
// 2026-12-06 : 3/7/18 ms/unité, total 28 — machine de
// Samuel en forme = 1,0 par construction) borné
// [0,5 ; 4,0]. Les seuils Lent, les timeouts de coût et
// les seuils internes échelonnés (VAL-14, MAX-04) de la
// session sont multipliés par ce facteur ; les gels se
// concluent sur l'absence de progression (heartbeat des
// étapes), pas sur le seul temps mural. CAL-01 prouve le
// calcul, l'ancrage et l'application des seuils — il ne
// re-mesure pas. La logique pure est aussi prouvée en
// console (TestsEtalonnage, extraction Etalonnage.g.cs).
// =====================================================================
public sealed class Cal01Etalonnage : ScenarioBase
{
    public override string Id => "CAL-01";
    public override string Groupe => "Harnais";
    public override string Titre => "Étalonnage machine : facteur borné, seuils échelonnés, journal complet";
    public override string Controle => "Harnais (EtalonnageMachine, ScenarioRunner)";
    public override string Description =>
        "Prouve le mécanisme d'étalonnage recalibré : facteur borné [0,5 ; 4,0] depuis la mesure de démarrage " +
        "en ms/unité (runs ≥ 200 ms, médiane de 3), ancrage sur les bruts du 2026-12-06 (3/7/18 ms/unité → 1,0), " +
        "seuil Lent effectif = seuil de base × facteur (témoins HORM-09, VAL-14 et MAX-04), " +
        "fenêtre sans progression échelonnée pour les gels, repli 1,0 sur mesure dégénérée, et journal complet (ms/unité et unités/run). " +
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

        ctx.Etape("Seuils échelonnés");
        // Témoin à coût dominant mesuré (patron HORM-09 :
        // 85 754 ms machine en forme, seuil base 300 000 ;
        // machine lente ×3,2 -> ~274 000 ms, toujours sous
        // le seuil échelonné 960 000, mais un coût ×4,5
        // (386 000 ms) serait Lent à facteur 1,0 et OK à
        // facteur 3,2 — c'est exactement le faux Lent que
        // l'étalonnage retire).
        ctx.VerifierEgal(300000L, EtalonnageMachine.SeuilEffectif(300000, 1.0), "Seuil effectif facteur 1");
        ctx.VerifierEgal(960000L, EtalonnageMachine.SeuilEffectif(300000, 3.2), "Seuil effectif facteur 3,2");
        ctx.Verifier(EtalonnageMachine.EstLent(386000, 300000, 1.0), "386 s à facteur 1,0 : Lent attendu");
        ctx.Verifier(!EtalonnageMachine.EstLent(386000, 300000, 3.2), "386 s à facteur 3,2 : pas Lent (machine lente)");
        ctx.Verifier(EtalonnageMachine.EstLent(970000, 300000, 3.2), "970 s à facteur 3,2 : Lent (vrai dépassement)");
        // Témoin VAL-14 (2026-12-06 soir : pose 1000 tags
        // 7 029 ms, base recalibrée 9 000, coût dominant =
        // layout des pastilles) : à 1,0 la pose du soir
        // passe ; à 0,5 (machine 2× plus rapide que la
        // forme) la même durée serait une vraie régression ;
        // à 4,0 le seuil 36 000 attrape toujours le gel
        // historique de 63 106 ms.
        ctx.Verifier(!EtalonnageMachine.EstLent(7029, 9000, 1.0), "Pose VAL-14 du 2026-12-06 à facteur 1,0 : sous la base 9 000");
        ctx.Verifier(EtalonnageMachine.EstLent(7029, 9000, 0.5), "Pose VAL-14 à facteur 0,5 : Lent (machine rapide, vraie régression)");
        ctx.VerifierEgal(36000L, EtalonnageMachine.SeuilEffectif(9000, 4.0), "Pose VAL-14 seuil facteur 4,0");
        ctx.Verifier(EtalonnageMachine.EstLent(63106, 9000, 4.0), "Gel historique VAL-14 (63 106 ms) attrapé même à facteur 4,0");
        // Témoin MAX-04 (run 87032df : rendu froid 57 092 ms
        // sur machine ×3,2 ≈ 17 841 ms équivalent forme,
        // base 30 000) : à 3,2 le seuil 96 000 laisse
        // passer le coût natif ; à 1,0, 57 092 ms serait un
        // vrai dépassement ; bascules répétées forme
        // 14 641 ms -> ×3,2 = 46 851 < 48 000 échelonné.
        ctx.Verifier(!EtalonnageMachine.EstLent(57092, 30000, 3.2), "Rendu MAX-04 57 092 ms à facteur 3,2 : pas Lent");
        ctx.Verifier(EtalonnageMachine.EstLent(57092, 30000, 1.0), "Rendu MAX-04 57 092 ms à facteur 1,0 : Lent (vrai dépassement)");
        ctx.Verifier(57092 / 3.2 < 30000, "Équivalent forme MAX-04 (17 841 ms) sous la base 30 000");
        ctx.VerifierEgal(48000L, EtalonnageMachine.SeuilEffectif(15000, 3.2), "Bascules MAX-04 seuil facteur 3,2");
        ctx.Verifier(14641 * 3.2 < 48000, "Bascules forme 14 641 ms ×3,2 sous le seuil échelonné");
        ctx.VerifierEgal(7500L, EtalonnageMachine.SeuilEffectif(15000, 0.5), "Bascules MAX-04 seuil facteur 0,5");

        ctx.Etape("Fenêtre sans progression");
        ctx.VerifierEgal(45000L, EtalonnageMachine.FenetreSansProgressionMs(0.5), "Fenêtre plancher 45 s");
        ctx.VerifierEgal(45000L, EtalonnageMachine.FenetreSansProgressionMs(1.0), "Fenêtre facteur 1,0");
        ctx.VerifierEgal(144000L, EtalonnageMachine.FenetreSansProgressionMs(3.2), "Fenêtre échelonnée 3,2");
        ctx.VerifierEgal(180000L, EtalonnageMachine.FenetreSansProgressionMs(4.0), "Fenêtre plafond 4,0");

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
        ctx.Journal($"CAL-01 : ancrage 3/7/18 -> 1,0 prouvé, facteur borné, seuils échelonnés (HORM-09, VAL-14, MAX-04), fenêtre gel échelonnée ; facteur de session {facteur:0.00}×.");
        return Task.CompletedTask;
    }
}
