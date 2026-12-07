// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de StressTest/Services/EtalonnageMachine.cs:61 le 2026-12-07 — adaptations : constantes d'ancrage 2026-12-06 (3/7/18 ms/unité, bornes [0,5 ; 4,0]), verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:70 le 2026-12-07 — adaptations : cible de run ≥ 200 ms, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:90 le 2026-12-07 — adaptations : normalisation ms/unité, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:94 le 2026-12-07 — adaptations : médiane de 3 runs, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:106 le 2026-12-07 — adaptations : facteur borné depuis un total, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:118 le 2026-12-07 — adaptations : facteur borné depuis les trois charges, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:128 le 2026-12-07 — adaptations : seuil effectif échelonné, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:132 le 2026-12-07 — adaptations : verdict Lent échelonné, verbatim sauf visibilité.
// Extrait de StressTest/Services/EtalonnageMachine.cs:141 le 2026-12-07 — adaptations : fenêtre gel sans progression, verbatim sauf visibilité.

#nullable enable

using System;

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
    public static long SeuilEffectif(long seuilBaseMs, double facteur)
        => (long)Math.Round(seuilBaseMs * facteur);
    public static bool EstLent(long dureeMs, long seuilBaseMs, double facteur)
        => dureeMs > SeuilEffectif(seuilBaseMs, facteur);
    public static long FenetreSansProgressionMs(double facteur)
        => Math.Max(45000, (long)Math.Round(45000 * facteur));
}
