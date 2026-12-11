using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Étalonnage machine (T3, 2026-12-06 soir ; modèle
/// plafonds absolus, audit corrigé 2026-12-07) : logique
/// pure extraite d'EtalonnageMachine — normalisation par
/// unité, médiane de 3 runs, facteur diagnostic borné
/// ancré sur les bruts du 2026-12-06 (3/7/18 ms/unité →
/// 1,0), verdict Lent sous plafonds absolus (témoins des
/// flips fermés VIE-12/TXT-17/VAL-57/VIE-17/CLV-03/
/// MAX-09, VAL-14, MAX-04), gardes de segment, fenêtre
/// gel bornée, durée normalisée et alerte de régression
/// du comparatif, repli 1,0 sur mesure dégénérée. Le
/// filet Windows est CAL-01 ; ici, l'arithmétique qui
/// décide des verdicts Lent/Gel est prouvée sans WPF.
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

    public static void Test_Etalonnage_PlafondsAbsolus()
    {
        // Le verdict Lent ne dépend plus du facteur : même
        // durée, même plafond, même verdict. Témoins des
        // flips fermés (audit 2026-12-07, journaux 18-28).
        Cadre.Verifier(EtalonnageExtrait.EstLent(386000, 300000), "386 s > plafond 300 s : Lent");
        Cadre.Verifier(!EtalonnageExtrait.EstLent(300000, 300000), "Durée = plafond : pas Lent (strict)");
        // VIE-12 : médiane 2 007, max 2 759, plafond 2 800.
        Cadre.Verifier(!EtalonnageExtrait.EstLent(2759, 2800), "VIE-12 max 2 759 < 2 800 : OK stable");
        Cadre.Verifier(EtalonnageExtrait.EstLent(2007, 2000), "VIE-12 médiane 2 007 > ancienne base 2 000 : base impossible");
        // TXT-17 : budget 4 clics × 750 ms.
        Cadre.Verifier(!EtalonnageExtrait.EstLent(2434, 3000), "TXT-17 2 434 < 3 000 : OK stable");
        Cadre.Verifier(!EtalonnageExtrait.EstLent(2047, 3000), "TXT-17 2 047 < 3 000 : OK stable");
        // VAL-57 / VIE-17 / CLV-03 / MAX-09.
        Cadre.Verifier(!EtalonnageExtrait.EstLent(4246, 4500), "VAL-57 run 28 (4 246) < 4 500 : OK");
        Cadre.Verifier(!EtalonnageExtrait.EstLent(3718, 4200), "VIE-17 sain 3 718 < 4 200 : OK");
        Cadre.Verifier(EtalonnageExtrait.EstLent(4718, 4200), "VIE-17 pic 4 718 > 4 200 : Lent (pic attrapé)");
        Cadre.Verifier(!EtalonnageExtrait.EstLent(3641, 4000), "CLV-03 max sain 3 641 < 4 000 : OK");
        Cadre.Verifier(!EtalonnageExtrait.EstLent(107500, 110000), "MAX-09 budgets 107 500 < 110 000 : OK");
        // VAL-14 : plafond de segment absolu 9 000.
        Cadre.Verifier(!EtalonnageExtrait.EstLent(7029, 9000), "Pose VAL-14 7 029 < 9 000 : OK");
        Cadre.Verifier(EtalonnageExtrait.EstLent(63106, 9000), "Gel historique 63 106 attrapé par le plafond absolu");
        // MAX-04 : base 30 000 sur maxima forme ; le rendu
        // ×3,2 historique dépasserait (signe assumé, la
        // normalisée nomme la machine).
        Cadre.Verifier(!EtalonnageExtrait.EstLent(19393, 30000), "MAX-04 forme 19 393 < 30 000 : OK");
        Cadre.Verifier(EtalonnageExtrait.EstLent(57092, 30000), "MAX-04 57 092 > 30 000 : dépassement nommé");
        Cadre.Verifier(57092 / 3.2 < 30000, "Équivalent forme 17 841 < plafond 30 000");
        // Justification par coût dominant au-delà de 1,5×.
        Cadre.VerifierEgal(2000L, EtalonnageExtrait.PlafondBaseDefautMs, "Base par défaut 2 000");
        Cadre.Verifier(!EtalonnageExtrait.JustificationCoutDominantRequise(3000), "3 000 = 1,5 × base : non exigée");
        Cadre.Verifier(EtalonnageExtrait.JustificationCoutDominantRequise(3001), "3 001 > 1,5 × base : exigée");
    }

    public static void Test_Etalonnage_GardesSegments()
    {
        // VAL-57 : segments sains du journal 28 sous la
        // garde TagBox 2 500 ; dérive à 2 800 nommée.
        var mesuresSaines = new System.Collections.Generic.List<(string, long)> { ("TagBox pose 6000 tags", 1620), ("TagBox 2000 ajouts directs au-delà du plafond", 307) };
        var gardesVal57 = new System.Collections.Generic.List<(string, long)> { ("TagBox pose 6000 tags", 2500) };
        Cadre.Verifier(EtalonnageExtrait.EvaluerGardesSegments(mesuresSaines, gardesVal57) == null, "VAL-57 segments sains : aucune garde dépassée");
        var mesuresDerive = new System.Collections.Generic.List<(string, long)> { ("TagBox pose 6000 tags", 2800) };
        Cadre.Verifier(EtalonnageExtrait.EvaluerGardesSegments(mesuresDerive, gardesVal57) is ("TagBox pose 6000 tags", 2800, 2500),
            "VAL-57 TagBox 2 800 > 2 500 : garde dépassée nommée");
        // PERF-09 régime B : segment coupable nommé.
        var mesuresPerfB = new System.Collections.Generic.List<(string, long)> { ("10 000 poses source → contrôles", 11348), ("10 000 poses texte source → TextBox", 19435) };
        var gardesPerf = new System.Collections.Generic.List<(string, long)> { ("10 000 poses source → contrôles", 8000), ("10 000 poses texte source → TextBox", 4000) };
        Cadre.Verifier(EtalonnageExtrait.EvaluerGardesSegments(mesuresPerfB, gardesPerf) is ("10 000 poses source → contrôles", 11348, 8000),
            "PERF-09 régime B : garde poses dépassée, segment nommé");
        // Segment absent : ignoré, pas de faux Lent.
        Cadre.Verifier(EtalonnageExtrait.EvaluerGardesSegments(new System.Collections.Generic.List<(string, long)>(), gardesPerf) == null,
            "Aucune mesure : aucune garde dépassée");
        // Durée = plafond de segment : pas dépassée (strict).
        var mesuresEgales = new System.Collections.Generic.List<(string, long)> { ("TagBox pose 6000 tags", 2500) };
        Cadre.Verifier(EtalonnageExtrait.EvaluerGardesSegments(mesuresEgales, gardesVal57) == null, "Segment = plafond : pas dépassé (strict)");
    }

    public static void Test_Etalonnage_GardeG1()
    {
        // G1 (décision Samuel 2026-12-09, UIA-13 seul :
        // plafond 3 700, seuil normalisé 3 300) : Lent
        // seulement si jugée > plafond ET normalisée >
        // seuil ; plafond dépassé + normalisée sous le
        // seuil = épisode machine nommé.
        Cadre.VerifierEgal(3017L, EtalonnageExtrait.DureeNormaliseeMs(4495, 1.49), "Journal 138 : normalisée 4 495 / 1,49");
        Cadre.Verifier(!EtalonnageExtrait.EstLentG1(4495, 3700, 3017, 3300), "Journal 138 : pas Lent (normalisée sous le seuil)");
        Cadre.Verifier(EtalonnageExtrait.EstEpisodeMachineG1(4495, 3700, 3017, 3300), "Journal 138 : épisode machine");
        Cadre.Verifier(!EtalonnageExtrait.EstLentG1(3787, 3700, 3105, 3300), "Journal 139 : pas Lent");
        Cadre.Verifier(EtalonnageExtrait.EstEpisodeMachineG1(3787, 3700, 3105, 3300), "Journal 139 : épisode machine");
        // +800 ms réels (normalisée 3 817) : Lent à
        // facteur 1,0 (jugée 3 817) comme à 1,49
        // (jugée ≈ 5 687).
        Cadre.Verifier(EtalonnageExtrait.EstLentG1(3817, 3700, 3817, 3300), "+800 à 1,0 : Lent");
        Cadre.Verifier(EtalonnageExtrait.EstLentG1(5687, 3700, 3817, 3300), "+800 à 1,49 : Lent");
        Cadre.Verifier(!EtalonnageExtrait.EstEpisodeMachineG1(5687, 3700, 3817, 3300), "+800 : pas un épisode");
        // Bornes strictes.
        Cadre.Verifier(!EtalonnageExtrait.EstLentG1(3700, 3700, 3700, 3300), "Jugée = plafond : pas Lent (strict)");
        Cadre.Verifier(!EtalonnageExtrait.EstLentG1(3701, 3700, 3300, 3300), "Normalisée = seuil : pas Lent (strict)");
        Cadre.Verifier(EtalonnageExtrait.EstEpisodeMachineG1(3701, 3700, 3300, 3300), "Normalisée = seuil : épisode (≤)");
        Cadre.Verifier(EtalonnageExtrait.EstLentG1(3701, 3700, 3301, 3300), "Deux dépassements stricts : Lent");
        // Sous le plafond : ni Lent ni épisode, même à
        // normalisée haute (journal 128, limite
        // préexistante du plafond absolu, inchangée).
        Cadre.Verifier(!EtalonnageExtrait.EstLentG1(3404, 3700, 4037, 3300), "Journal 128 : jugée sous plafond : pas Lent");
        Cadre.Verifier(!EtalonnageExtrait.EstEpisodeMachineG1(3404, 3700, 4037, 3300), "Journal 128 : pas un épisode");
        Cadre.Verifier(!EtalonnageExtrait.EstLentG1(1964, 3700, 2556, 3300), "Journal 125 : OK");
    }

    public static void Test_Etalonnage_Diagnostic()
    {
        // Durée normalisée : diagnostic du comparatif,
        // jamais un verdict.
        Cadre.VerifierEgal(120625L, EtalonnageExtrait.DureeNormaliseeMs(386000, 3.2), "Normalisée 386 000 / 3,2");
        Cadre.VerifierEgal(386000L, EtalonnageExtrait.DureeNormaliseeMs(386000, 1.0), "Normalisée à 1,0 = brute");
        Cadre.VerifierEgal(5000L, EtalonnageExtrait.DureeNormaliseeMs(5000, 0), "Facteur 0 -> brute");
        Cadre.VerifierEgal(5000L, EtalonnageExtrait.DureeNormaliseeMs(5000, double.NaN), "Facteur NaN -> brute");
        Cadre.VerifierEgal(5000L, EtalonnageExtrait.DureeNormaliseeMs(5000, -2), "Facteur négatif -> brute");
        // Alerte de régression du comparatif (× 1,3 strict).
        Cadre.Verifier(EtalonnageExtrait.RegressionNormalisee(1301, 1000), "1 301 > médiane × 1,3 : alerte");
        Cadre.Verifier(!EtalonnageExtrait.RegressionNormalisee(1300, 1000), "= médiane × 1,3 : pas d'alerte (strict)");
        Cadre.Verifier(!EtalonnageExtrait.RegressionNormalisee(5000, 0), "Médiane 0 : pas d'alerte");
        Cadre.Verifier(!EtalonnageExtrait.RegressionNormalisee(double.NaN, 1000), "Durée NaN : pas d'alerte");
    }

    public static void Test_Etalonnage_FenetreGel()
    {
        // Le gel se conclut sur l'absence de progression :
        // la fenêtre suit le facteur borné [1,0 ; 1,5] —
        // à 1,44 (CI observé) 64,8 s couvre la phase
        // synchrone légitime de HORM-08 ; le bornage
        // empêche l'ancien × 4 d'attendre 180 s.
        Cadre.VerifierEgal(45000L, EtalonnageExtrait.FenetreSansProgressionMs(0.5), "Fenêtre 0,5 = plancher");
        Cadre.VerifierEgal(45000L, EtalonnageExtrait.FenetreSansProgressionMs(1.0), "Fenêtre 1,0");
        Cadre.VerifierEgal(64800L, EtalonnageExtrait.FenetreSansProgressionMs(1.44), "Fenêtre 1,44 = 64,8 s");
        Cadre.VerifierEgal(67500L, EtalonnageExtrait.FenetreSansProgressionMs(1.5), "Fenêtre 1,5 = borne haute");
        Cadre.VerifierEgal(67500L, EtalonnageExtrait.FenetreSansProgressionMs(3.2), "Fenêtre 3,2 bornée (pas 144 s)");
        Cadre.VerifierEgal(67500L, EtalonnageExtrait.FenetreSansProgressionMs(4.0), "Fenêtre 4,0 bornée (pas 180 s)");
        Cadre.VerifierEgal(45000L, EtalonnageExtrait.FenetreSansProgressionMs(double.NaN), "Fenêtre NaN -> 45 s");
        Cadre.Verifier(EtalonnageExtrait.FenetreSansProgressionMs(1.5) > EtalonnageExtrait.FenetreSansProgressionMs(1.0),
            "Fenêtre croissante dans les bornes");
    }
}
