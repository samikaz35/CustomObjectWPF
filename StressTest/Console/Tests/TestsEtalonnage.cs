using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Étalonnage machine (T3, 2026-12-06 soir) : logique pure
/// extraite d'EtalonnageMachine — normalisation par unité,
/// médiane de 3 runs, facteur borné ancré sur les bruts du
/// 2026-12-06 (3/7/18 ms/unité → 1,0), seuils échelonnés
/// (témoins VAL-14 et MAX-04), fenêtre gel sans
/// progression, repli 1,0 sur mesure dégénérée. Le filet
/// Windows est CAL-01 ; ici, l'arithmétique qui décide des
/// verdicts Lent/Gel est prouvée sans WPF.
/// </summary>
public static class TestsEtalonnage
{
    public static void Test_Etalonnage_Ancrage20261206()
    {
        // Bruts du 2026-12-06 (journal 224905) : la machine
        // de Samuel en forme donne 1,0 par construction.
        Cadre.VerifierEgal(28.0, EtalonnageExtrait.ReferenceTotaleParUniteMs, "Référence totale 3+7+18");
        Cadre.VerifierEgal(1.0, EtalonnageExtrait.FacteurDepuisParUnite(3, 7, 18), "Ancrage 3/7/18 -> 1,0");
        double plus5 = EtalonnageExtrait.FacteurDepuisParUnite(3.15, 7.35, 18.9);
        Cadre.Verifier(plus5 >= 0.9 && plus5 <= 1.1, $"Bruts +5 % : facteur {plus5} hors [0,9 ; 1,1]");
        Cadre.VerifierPresque(1.05, plus5, 1e-9, "Bruts +5 % -> 1,05");
        double moins5 = EtalonnageExtrait.FacteurDepuisParUnite(2.85, 6.65, 17.1);
        Cadre.Verifier(moins5 >= 0.9 && moins5 <= 1.1, $"Bruts -5 % : facteur {moins5} hors [0,9 ; 1,1]");
        // Journal 221422 (collections 15, total 25) : 25/28.
        Cadre.VerifierPresque(25.0 / 28.0, EtalonnageExtrait.FacteurDepuisParUnite(3, 7, 15), 1e-9,
            "Variance 221422 (3/7/15) -> 25/28");
        // Anciennes références 900/250/350 : le rapport réel
        // 28/1500 s'écrasait au plancher — la preuve du bug.
        Cadre.VerifierEgal(0.5, EtalonnageExtrait.FacteurDepuisMesure(28, 1500),
            "Ancien ancrage 28/1500 -> plancher 0,5 (bug d'origine)");
    }

    public static void Test_Etalonnage_BornesEtRepli()
    {
        Cadre.VerifierEgal(4.0, EtalonnageExtrait.FacteurDepuisParUnite(30, 70, 180), "Machine ×10 -> plafond 4,0");
        Cadre.VerifierEgal(0.5, EtalonnageExtrait.FacteurDepuisParUnite(0.3, 0.7, 1.8), "Machine ×0,1 -> plancher 0,5");
        Cadre.VerifierPresque(3.2, EtalonnageExtrait.FacteurDepuisParUnite(9.6, 22.4, 57.6), 1e-9, "Machine ×3,2");
        Cadre.VerifierEgal(2.0, EtalonnageExtrait.FacteurDepuisMesure(56, 28), "Total double -> 2,0");
        // Repli 1,0 : mesure interrompue ou dégénérée.
        Cadre.VerifierEgal(1.0, EtalonnageExtrait.FacteurDepuisParUnite(0, 7, 18), "Layout 0 -> 1,0");
        Cadre.VerifierEgal(1.0, EtalonnageExtrait.FacteurDepuisParUnite(3, 0, 18), "Allocations 0 -> 1,0");
        Cadre.VerifierEgal(1.0, EtalonnageExtrait.FacteurDepuisParUnite(3, 7, -1), "Collections négatives -> 1,0");
        Cadre.VerifierEgal(1.0, EtalonnageExtrait.FacteurDepuisParUnite(3, double.NaN, 18), "NaN -> 1,0");
        Cadre.VerifierEgal(1.0, EtalonnageExtrait.FacteurDepuisParUnite(3, 7, double.PositiveInfinity), "Infini -> 1,0");
        Cadre.VerifierEgal(1.0, EtalonnageExtrait.FacteurDepuisMesure(double.NaN, 28), "Total NaN -> 1,0");
        Cadre.VerifierEgal(1.0, EtalonnageExtrait.FacteurDepuisMesure(28, 0), "Référence 0 -> 1,0");
    }

    public static void Test_Etalonnage_NormalisationEtMediane()
    {
        Cadre.VerifierEgal(200.0, EtalonnageExtrait.CibleRunMs, "Cible de run 200 ms");
        Cadre.VerifierEgal(3.0, EtalonnageExtrait.NormaliserParUnite(210, 70), "210 ms / 70 unités");
        Cadre.VerifierEgal(0.0, EtalonnageExtrait.NormaliserParUnite(200, 0), "Unités nulles -> 0");
        Cadre.VerifierEgal(0.0, EtalonnageExtrait.NormaliserParUnite(0, 10), "Écoulé nul -> 0");
        Cadre.VerifierEgal(0.0, EtalonnageExtrait.NormaliserParUnite(double.NaN, 10), "Écoulé NaN -> 0");
        Cadre.VerifierEgal(2.0, EtalonnageExtrait.Mediane3(3, 1, 2), "Médiane (3,1,2)");
        Cadre.VerifierEgal(5.0, EtalonnageExtrait.Mediane3(5, 5, 9), "Médiane (5,5,9)");
        Cadre.VerifierEgal(7.0, EtalonnageExtrait.Mediane3(7, 7, 7), "Médiane (7,7,7)");
        // Run simulé machine en forme : 3 runs ≥ 200 ms,
        // médiane normalisée -> facteur ≈ 1,0.
        double layout = EtalonnageExtrait.Mediane3(
            EtalonnageExtrait.NormaliserParUnite(213.5, 71),
            EtalonnageExtrait.NormaliserParUnite(201.0, 67),
            EtalonnageExtrait.NormaliserParUnite(219.0, 72));
        double facteur = EtalonnageExtrait.FacteurDepuisParUnite(layout, 7.0, 18.0);
        Cadre.Verifier(facteur >= 0.9 && facteur <= 1.1, $"Run simulé : facteur {facteur} hors [0,9 ; 1,1]");
    }

    public static void Test_Etalonnage_SeuilsEchelonnes()
    {
        // Témoin VAL-14 : pose 7 029 ms (2026-12-06 soir),
        // base recalibrée 9 000 (coût dominant = layout).
        Cadre.VerifierEgal(9000L, EtalonnageExtrait.SeuilEffectif(9000, 1.0), "Pose seuil facteur 1,0");
        Cadre.Verifier(!EtalonnageExtrait.EstLent(7029, 9000, 1.0), "Pose du soir à 1,0 : sous la base");
        Cadre.Verifier(EtalonnageExtrait.EstLent(7029, 9000, 0.5), "Pose à 0,5 : vraie régression sur machine rapide");
        Cadre.VerifierEgal(36000L, EtalonnageExtrait.SeuilEffectif(9000, 4.0), "Pose seuil facteur 4,0");
        Cadre.Verifier(EtalonnageExtrait.EstLent(63106, 9000, 4.0), "Gel historique 63 106 attrapé à 4,0");
        // Témoin MAX-04 : rendu froid 57 092 ms sur machine
        // ×3,2 ≈ 17 841 ms équivalent forme, base 30 000.
        Cadre.VerifierEgal(96000L, EtalonnageExtrait.SeuilEffectif(30000, 3.2), "Rendu seuil facteur 3,2");
        Cadre.Verifier(!EtalonnageExtrait.EstLent(57092, 30000, 3.2), "57 092 à 3,2 : coût natif, pas Lent");
        Cadre.Verifier(EtalonnageExtrait.EstLent(57092, 30000, 1.0), "57 092 à 1,0 : vrai dépassement");
        Cadre.Verifier(57092 / 3.2 < 30000, "Équivalent forme 17 841 < base 30 000");
        // Bascules répétées MAX-04 : forme 14 641 ms,
        // base 15 000 — la marge proportionnelle tient aux
        // bornes (×3,2 : 46 851 < 48 000 ; ×0,5 : 7 320 < 7 500).
        Cadre.Verifier(14641 * 3.2 < EtalonnageExtrait.SeuilEffectif(15000, 3.2), "Bascules ×3,2 sous le seuil");
        Cadre.Verifier(14641 * 0.5 < EtalonnageExtrait.SeuilEffectif(15000, 0.5), "Bascules ×0,5 sous le seuil");
        // Témoin HORM-09 (patron d'origine).
        Cadre.Verifier(EtalonnageExtrait.EstLent(386000, 300000, 1.0), "386 s à 1,0 : Lent");
        Cadre.Verifier(!EtalonnageExtrait.EstLent(386000, 300000, 3.2), "386 s à 3,2 : pas Lent");
        Cadre.Verifier(EtalonnageExtrait.EstLent(970000, 300000, 3.2), "970 s à 3,2 : Lent");
    }

    public static void Test_Etalonnage_FenetreGel()
    {
        // Le gel se conclut sur l'absence de progression :
        // la fenêtre s'échelonne mais garde son plancher —
        // à facteur 4,0 un scénario qui progresse n'est pas
        // un gel, un scénario muet l'est toujours.
        Cadre.VerifierEgal(45000L, EtalonnageExtrait.FenetreSansProgressionMs(0.5), "Fenêtre 0,5 = plancher");
        Cadre.VerifierEgal(45000L, EtalonnageExtrait.FenetreSansProgressionMs(1.0), "Fenêtre 1,0");
        Cadre.VerifierEgal(144000L, EtalonnageExtrait.FenetreSansProgressionMs(3.2), "Fenêtre 3,2");
        Cadre.VerifierEgal(180000L, EtalonnageExtrait.FenetreSansProgressionMs(4.0), "Fenêtre 4,0");
        Cadre.Verifier(EtalonnageExtrait.FenetreSansProgressionMs(4.0) > EtalonnageExtrait.FenetreSansProgressionMs(1.0),
            "Fenêtre croissante avec le facteur");
    }
}
