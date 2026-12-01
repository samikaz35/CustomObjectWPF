// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de RangeSliderCustom.cs:865 le 2026-12-01 — adaptations : DP Minimum/UpperValue/Maximum -> paramètres ; corps inchangé.
// Extrait de RangeSliderCustom.cs:875 le 2026-12-01 — adaptations : DP Minimum/LowerValue/Maximum -> paramètres ; corps inchangé.
// Extrait de RangeSliderCustom.cs:895 le 2026-12-01 — adaptations : callback DP -> fonction pure double->double ; corps inchangé.
// Extrait de RangeSliderCustom.cs:905 le 2026-12-01 — adaptations : callback DP -> fonction pure ; le test 'd is RangeSliderCustom c' (toujours vrai quand le callback roule sur le contrôle) est retiré, c.Minimum devient le paramètre minimum.
// Extrait de RangeSliderCustom.cs:928 le 2026-12-01 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de RangeSliderCustom.cs:934 le 2026-12-01 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de RangeSliderCustom.cs:916 le 2026-12-01 — adaptations : callback DP -> fonction pure ; corps inchangé.

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class RangeSliderExtrait
{
    public static double ClampLower(double value, double minimum, double upperValue, double maximum)
    {
        if (double.IsNaN(value)) return minimum;
        double haut = Math.Min(upperValue, maximum);
        if (haut < minimum) haut = minimum;
        return Math.Clamp(value, minimum, haut);
    }
    public static double ClampUpper(double value, double minimum, double lowerValue, double maximum)
    {
        if (double.IsNaN(value)) return maximum;
        double bas = Math.Max(lowerValue, minimum);
        if (bas > maximum) bas = maximum;
        return Math.Clamp(value, bas, maximum);
    }
    public static double CoerceMinimum(double baseValue)
    {
        double v = baseValue;
        return double.IsNaN(v) ? 0.0 : v;
    }
    public static double CoerceMaximum(double baseValue, double minimum)
    {
        double v = baseValue;
        if (double.IsNaN(v)) v = 100.0;
        return double.IsFinite(minimum) && v < minimum ? minimum : v;
    }
    public static double CoerceSmallChange(double baseValue)
    {
        double v = baseValue;
        return double.IsFinite(v) ? v : 1.0;
    }
    public static double CoerceLargeChange(double baseValue)
    {
        double v = baseValue;
        return double.IsFinite(v) ? v : 10.0;
    }
    public static double CoerceThumbSize(double baseValue)
    {
        double v = baseValue;
        return double.IsFinite(v) ? Math.Max(0, v) : 18.0;
    }
}
