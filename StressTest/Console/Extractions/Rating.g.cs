// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de RatingCustom.cs:531 le 2026-12-01 — adaptations : DP Maximum/AllowHalfIcons lus par la méthode -> paramètres primitifs ; visibilité public. Corps inchangé par ailleurs.
// Extrait de RatingCustom.cs:559 le 2026-12-01 — adaptations : callback de coercition DP -> fonction pure int->int (le cast (int)baseValue devient le paramètre) ; corps inchangé.

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class RatingExtrait
{
    public static double ClampAndSnap(double value, int maximum, bool allowHalfIcons)
    {
        double max = Math.Max(0, maximum);
        double clamped = double.IsNaN(value) ? 0 : Math.Max(0, Math.Min(max, value));
        double step = allowHalfIcons ? 0.5 : 1.0;
        double snapped = Math.Round(clamped / step, MidpointRounding.AwayFromZero) * step;
        return Math.Max(0, Math.Min(max, snapped));
    }
    public static int CoerceMaximum(int baseValue)
    {
        int v = baseValue;
        return v < 1 ? 1 : v;
    }
}
