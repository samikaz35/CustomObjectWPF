// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de SliderCustom.cs:681 le 2026-12-01 — adaptations : propriétés héritées de Slider/RangeBase (IsSnapToTickEnabled, TickFrequency, Minimum, Maximum) -> paramètres. Le bornage [Minimum, Maximum] de RangeBase n'est PAS extrait (il vit dans WPF) : ApplySnap seul peut retourner une valeur hors bornes quand le snap est désactivé ou la fréquence invalide.
// Extrait de SliderCustom.cs:575 le 2026-12-01 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de SliderCustom.cs:581 le 2026-12-01 — adaptations : callback DP -> fonction pure ; corps inchangé.

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class SliderExtrait
{
    public static double ApplySnap(double value, bool isSnapToTickEnabled, double tickFrequency, double minimum, double maximum)
    {
        if (!isSnapToTickEnabled) return value;

        double freq = tickFrequency;
        // !(freq > 0) couvre aussi NaN (freq <= 0 serait faux pour
        // NaN, et le snap produirait NaN).
        if (!(freq > 0)) return value;

        double snapped = Math.Round((value - minimum) / freq, MidpointRounding.AwayFromZero) * freq + minimum;
        return Math.Max(minimum, Math.Min(maximum, snapped));
    }
    public static double CoerceThumbSize(double baseValue)
    {
        double v = baseValue;
        return double.IsFinite(v) ? Math.Max(0, v) : 18.0;
    }
    public static double CoerceTrackHeight(double baseValue)
    {
        double v = baseValue;
        return double.IsFinite(v) ? Math.Max(0, v) : 6.0;
    }
}
