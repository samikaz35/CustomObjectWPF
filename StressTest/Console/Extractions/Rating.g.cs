// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de RatingCustom.cs:747 le 2026-12-20 — adaptations : DP Maximum/AllowHalfIcons lus par la méthode -> paramètres primitifs ; visibilité public. Corps inchangé par ailleurs.
// Extrait de RatingCustom.cs:801 le 2026-12-20 — adaptations : callback de coercition DP -> fonction pure int->int (le cast (int)baseValue devient le paramètre) ; corps inchangé.
// Extrait de RatingCustom.cs:301 le 2026-12-20 — adaptations : coercition IconSize (v58, W8) : callback DP -> fonction pure ; corps inchangé (non fini -> défaut 24, sinon max(1, v)).
// Extrait de RatingCustom.cs:307 le 2026-12-20 — adaptations : coercition IconSpacing (v58, W8) : callback DP -> fonction pure ; corps inchangé (non fini -> défaut 4, sinon max(0, v)).
// Extrait de RatingCustom.cs:1074 le 2026-12-20 — adaptations : résolution des couleurs (v58, IconColor) : Brush -> jetons string ; FirstNonNullBrushConverter (Common.cs : premier Brush non nul, sinon UnsetValue) -> premier jeton non nul. Les chaînes testées sont celles d'EffectiveFilledBrush / EffectiveHoverBrush / EffectiveEmptyBrush.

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
        return Compat.Borner(v, 1, 100);
    }
    public static double CoerceIconSize(double baseValue)
    {
        double v = baseValue;
        return Compat.EstFini(v) ? Compat.Borner(v, 1.0, BornesExtrait.TailleLayoutMax) : 24.0;
    }
    public static double CoerceIconSpacing(double baseValue)
    {
        double v = baseValue;
        return BornesExtrait.TailleLayout(v, 4.0);
    }
    public static string? ResolveBrush(params string?[] values)
    {
        foreach (string? v in values) if (v != null) return v;
        return null;
    }
}
