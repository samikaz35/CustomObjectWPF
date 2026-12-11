// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de StressTest/Services/EtalonnageMachine.cs:71 le 2026-12-09 — adaptations : constantes d'ancrage 2026-12-06 (3/7/18 ms/unité, bornes [0,5 ; 4,0]), verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:80 le 2026-12-09 — adaptations : cible de run ≥ 200 ms, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:100 le 2026-12-09 — adaptations : normalisation ms/unité, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:104 le 2026-12-09 — adaptations : médiane de 3 runs, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:116 le 2026-12-09 — adaptations : facteur borné depuis un total, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:128 le 2026-12-09 — adaptations : facteur borné depuis les trois charges, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:144 le 2026-12-09 — adaptations : base par défaut des plafonds (justification au-delà de 1,5×), verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:158 le 2026-12-09 — adaptations : verdict Lent sous plafond absolu, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:178 le 2026-12-09 — adaptations : garde G1 UIA-13 (jugée > plafond ET normalisée > seuil), verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:190 le 2026-12-09 — adaptations : épisode machine G1 (plafond dépassé, normalisée sous le seuil), verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:202 le 2026-12-09 — adaptations : justification par coût dominant au-delà de 1,5× la base, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:212 le 2026-12-09 — adaptations : durée normalisée diagnostic (÷ facteur), verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:227 le 2026-12-09 — adaptations : alerte de régression du comparatif (× 1,3), verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:245 le 2026-12-09 — adaptations : gardes de segment (Lent nommé par segment), verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:270 le 2026-12-09 — adaptations : fenêtre gel bornée [1,0 ; 1,5], verbatim sauf visibilité.

#nullable enable

using System;
using System.Collections.Generic;

namespace StressConsole.Extractions;

public static class EtalonnageExtrait
{
    public const double ReferenceLayoutParUniteMs = 3.0;
    public const double ReferenceAllocationsParUniteMs = 7.0;
    public const double ReferenceCollectionsParUniteMs = 18.0;
    public const double ReferenceTotaleParUniteMs =
        ReferenceLayoutParUniteMs + ReferenceAllocationsParUniteMs + ReferenceCollectionsParUniteMs;
    public const double FacteurMin = 0.5;
    public const double FacteurMax = 4.0;
    public const double CibleRunMs = 200.0;
    public static double NormaliserParUnite(double ecouleMs, long unites)
        => unites > 0 && ecouleMs > 0 && double.IsFinite(ecouleMs) ? ecouleMs / unites : 0;
    public static double Mediane3(double a, double b, double c)
    {
        double bas = Math.Min(a, Math.Min(b, c));
        double haut = Math.Max(a, Math.Max(b, c));
        return a + b + c - bas - haut;
    }
    public static double FacteurDepuisMesure(double mesureTotaleParUniteMs, double referenceTotaleParUniteMs)
    {
        if (!double.IsFinite(mesureTotaleParUniteMs) || !double.IsFinite(referenceTotaleParUniteMs)
            || referenceTotaleParUniteMs <= 0 || mesureTotaleParUniteMs <= 0) return 1.0;
        return Math.Clamp(mesureTotaleParUniteMs / referenceTotaleParUniteMs, FacteurMin, FacteurMax);
    }
    public static double FacteurDepuisParUnite(double layoutMsParUnite, double allocationsMsParUnite, double collectionsMsParUnite)
    {
        if (!double.IsFinite(layoutMsParUnite) || !double.IsFinite(allocationsMsParUnite)
            || !double.IsFinite(collectionsMsParUnite)
            || layoutMsParUnite <= 0 || allocationsMsParUnite <= 0 || collectionsMsParUnite <= 0) return 1.0;
        return FacteurDepuisMesure(
            layoutMsParUnite + allocationsMsParUnite + collectionsMsParUnite, ReferenceTotaleParUniteMs);
    }
    public const long PlafondBaseDefautMs = 2000;
    public static bool EstLent(long dureeMs, long plafondMs)
        => dureeMs > plafondMs;
    public static bool EstLentG1(long dureeJugeeMs, long plafondMs, long dureeNormaliseeMs, long seuilNormaliseMs)
        => dureeJugeeMs > plafondMs && dureeNormaliseeMs > seuilNormaliseMs;
    public static bool EstEpisodeMachineG1(long dureeJugeeMs, long plafondMs, long dureeNormaliseeMs, long seuilNormaliseMs)
        => dureeJugeeMs > plafondMs && dureeNormaliseeMs <= seuilNormaliseMs;
    public static bool JustificationCoutDominantRequise(long plafondMs)
        => plafondMs > PlafondBaseDefautMs * 3 / 2;
    public static long DureeNormaliseeMs(long dureeMs, double facteur)
        => double.IsFinite(facteur) && facteur > 0
            ? (long)Math.Round(dureeMs / facteur)
            : dureeMs;
    public static bool RegressionNormalisee(double dureeNormaliseeMs, double medianeSaineNormaliseeMs)
        => double.IsFinite(dureeNormaliseeMs) && double.IsFinite(medianeSaineNormaliseeMs)
            && medianeSaineNormaliseeMs > 0
            && dureeNormaliseeMs > medianeSaineNormaliseeMs * 1.3;
    public static (string Nom, long DureeMs, long PlafondMs)? EvaluerGardesSegments(
        IReadOnlyList<(string Nom, long DureeMs)> mesures,
        IReadOnlyList<(string Etape, long PlafondMs)> gardes)
    {
        foreach (var garde in gardes)
        {
            long max = -1;
            foreach (var mesure in mesures)
                if (mesure.Nom == garde.Etape && mesure.DureeMs > max) max = mesure.DureeMs;
            if (max > garde.PlafondMs) return (garde.Etape, max, garde.PlafondMs);
        }
        return null;
    }
    public static long FenetreSansProgressionMs(double facteur)
    {
        double borne = double.IsFinite(facteur) ? Math.Clamp(facteur, 1.0, 1.5) : 1.0;
        return (long)Math.Round(45000 * borne);
    }
}
