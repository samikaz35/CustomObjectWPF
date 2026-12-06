// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de PasswordRevealCustom.cs:816 le 2026-12-06 — adaptations : verbatim sauf visibilité (W14 : négatif -> 0 illimité).
// Extrait de PasswordRevealCustom.cs:2487 le 2026-12-06 — adaptations : verbatim sauf visibilité (largeur fixe : MinWidth quand Width est Auto, v58).

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class PasswordRevealExtrait
{
    public static int CoerceMaxLengthValue(int valeur)
    {
        return valeur < 0 ? 0 : valeur;
    }
    public static double LargeurDesireeFixe(double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0) return 200.0;
        return minWidth;
    }
}
