// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ProgressBarCustom.cs:129 le 2026-12-01 — adaptations : callback de coercition DP -> fonction pure (v57, W3) : le cast du contrôle est retiré, Minimum/Maximum deviennent des paramètres ; corps inchangé (lo = NaN ? 0 : Minimum, hi = NaN ? lo : Maximum, hi < lo -> hi = lo, NaN ou sous lo -> lo, au-dessus de hi -> hi).
// Extrait de CircularProgressBarCustom.cs:142 le 2026-12-01 — adaptations : même coercition côté anneau (RA5.8 : un même défaut partout) ; les tests vérifient que barre et anneau donnent le même résultat.

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class ProgressBarExtrait
{
    public static double CoerceBarre(double baseValue, double minimum, double maximum)
    {
                double lo = double.IsNaN(minimum) ? 0.0 : minimum;
        double hi = double.IsNaN(maximum) ? lo : maximum;
        if (hi < lo) hi = lo;
        double v = baseValue;
        if (double.IsNaN(v) || v < lo) return lo;
        if (v > hi) return hi;
        return v;
    }
    public static double CoerceAnneau(double baseValue, double minimum, double maximum)
    {
                double lo = double.IsNaN(minimum) ? 0.0 : minimum;
        double hi = double.IsNaN(maximum) ? lo : maximum;
        if (hi < lo) hi = lo;
        double v = baseValue;
        if (double.IsNaN(v) || v < lo) return lo;
        if (v > hi) return hi;
        return v;
    }
}
