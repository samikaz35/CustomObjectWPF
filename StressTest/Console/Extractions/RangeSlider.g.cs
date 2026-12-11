// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de RangeSliderCustom.cs:1096 le 2026-12-08 — adaptations : borne effective haute (v57, C6) : DP Maximum -> paramètre ; corps inchangé (NaN -> défaut 100).
// Extrait de RangeSliderCustom.cs:1084 le 2026-12-08 — adaptations : borne effective basse (v57, C6) : DP Minimum -> paramètre, l'appel EffectiveMaximum() reçoit le paramètre maximum ; corps inchangé (NaN -> 0, inversion -> borne haute).
// Extrait de RangeSliderCustom.cs:1111 le 2026-12-08 — adaptations : DP Minimum/UpperValue/Maximum -> paramètres, passés aux bornes effectives v57 ; corps inchangé.
// Extrait de RangeSliderCustom.cs:1122 le 2026-12-08 — adaptations : DP Minimum/LowerValue/Maximum -> paramètres, passés aux bornes effectives v57 ; corps inchangé.
// Extrait de RangeSliderCustom.cs:1178 le 2026-12-08 — adaptations : callback DP -> fonction pure ; le test 'd is RangeSliderCustom c' (toujours vrai quand le callback roule) est retiré, c.Maximum devient le paramètre maximum (v57, C6 : Minimum +infini borné à Maximum).
// Extrait de RangeSliderCustom.cs:1758 le 2026-12-08 — adaptations : ratio géométrique borné (v57, C6) : DP Minimum/Maximum -> paramètres ; corps inchangé (range non positif ou NaN -> 0, ratio NaN -> 1 à Maximum sinon 0).
// Extrait de RangeSliderCustom.cs:1198 le 2026-12-08 — adaptations : callback DP -> fonction pure ; le test 'd is RangeSliderCustom c' (toujours vrai quand le callback roule sur le contrôle) est retiré, c.Minimum devient le paramètre minimum.
// Extrait de RangeSliderCustom.cs:1245 le 2026-12-08 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de RangeSliderCustom.cs:1251 le 2026-12-08 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de RangeSliderCustom.cs:1212 le 2026-12-08 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de RangeSliderCustom.cs:1234 le 2026-12-08 — adaptations : garde géométrique des rayons (v59, lot 5B — même garde que SliderCustom W8) : visibilité public ; plafond central BornesExtrait.TailleLayoutMax (fuzz équipe 4). La reconstruction CornerRadius de CoerceCornerRadius est de la colle WPF vérifiée par compilation.
// Extrait de RangeSliderCustom.cs:1828 le 2026-12-08 — adaptations : delta de glissement (v59, lot 5B) : visibilité public ; corps inchangé (delta NaN -> null, delta infini conservé pour bornage par coercition).

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class RangeSliderExtrait
{
    public static double EffectiveMaximum(double maximum, double minimum = 0)
    {
        // Filet fini : -infini lu ici vaut minimum (ou 0 si
        // minimum n'est pas fini non plus), NaN / +infini valent
        // le défaut 100 — les mêmes replis que CoerceMaximum.
        if (double.IsFinite(maximum)) return maximum;
        if (double.IsNegativeInfinity(maximum))
            return double.IsFinite(minimum) ? minimum : 0.0;
        return 100.0;
    }
    public static double EffectiveMinimum(double minimum, double maximum)
    {
        double max = EffectiveMaximum(maximum, minimum);
        // Filet fini : +infini lu ici vaut Maximum (les pastilles
        // se rejoignent), NaN / -infini valent le défaut 0 — les
        // mêmes replis que CoerceMinimum.
        double min = double.IsFinite(minimum)
            ? minimum
            : double.IsPositiveInfinity(minimum) ? max : 0.0;
        return min > max ? max : min;
    }
    public static double ClampLower(double value, double minimum, double upperValue, double maximum)
    {
        double min = EffectiveMinimum(minimum, maximum);
        if (double.IsNaN(value)) return min;
        double haut = Math.Min(upperValue, EffectiveMaximum(maximum));
        if (double.IsNaN(haut) || haut < min) haut = min;
        return Math.Clamp(value, min, haut);
    }
    public static double ClampUpper(double value, double minimum, double lowerValue, double maximum)
    {
        double max = EffectiveMaximum(maximum);
        if (double.IsNaN(value)) return max;
        double bas = Math.Max(lowerValue, EffectiveMinimum(minimum, maximum));
        if (double.IsNaN(bas) || bas > max) bas = max;
        return Math.Clamp(value, bas, max);
    }
    public static double CoerceMinimum(double baseValue, double maximum)
    {
        double v = baseValue;
        if (double.IsNaN(v) || double.IsNegativeInfinity(v)) return 0.0;
        if (double.IsPositiveInfinity(v))
            return double.IsFinite(maximum) ? maximum : 100.0;
        return v;
    }
    public static double RatioOf(double value, double range, double minimum, double maximum)
    {
        if (!(range > 0)) return 0;
        double ratio = (value - minimum) / range;
        if (double.IsNaN(ratio)) return value >= maximum ? 1 : 0;
        return Math.Max(0, Math.Min(1, ratio)); // clamp 0..1
    }
    public static double CoerceMaximum(double baseValue, double minimum)
    {
        double v = baseValue;
        if (double.IsNaN(v) || double.IsPositiveInfinity(v)) v = 100.0;
        if (double.IsFinite(minimum) && v < minimum)
            return minimum;
        // Filet : -infini sans Minimum fini (inatteignable une fois
        // CoerceMinimum passé) retombe sur 0 plutôt que de laisser
        // une borne non finie.
        return double.IsFinite(v) ? v : 0.0;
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
        return BornesExtrait.TailleLayout(v, 18.0);
    }
    public static double RayonSur(double rayon)
    {
        return double.IsFinite(rayon) ? Math.Clamp(rayon, 0.0, BornesExtrait.TailleLayoutMax) : 0.0;
    }
    public static double? DeltaGlissement(double changement, double course, double plage, bool vertical)
    {
        double delta = (vertical ? -changement : changement) / course * plage;
        return double.IsNaN(delta) ? null : delta;
    }
}
