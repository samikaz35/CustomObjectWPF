// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de DividerCustom.cs:979 le 2026-12-20 — adaptations : motif de trait (v58, W8) : DoubleCollection (WPF) -> List<double> ; corps inchangé (non-finies ignorées, négatifs -> 0, rien de lisible -> null).
// Extrait de DividerCustom.cs:942 le 2026-12-20 — adaptations : marge de pastille (v58, W8) : Thickness (WPF) -> tuple, DP TextSpacing -> paramètre ; corps inchangé (non fini -> automatique 8/2).
// Extrait de DividerCustom.cs:919 le 2026-12-20 — adaptations : composante de marge (v58, W8) : visibilité public ; corps inchangé (non finie -> 8).

#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;

namespace StressConsole.Extractions;

public static class DividerExtrait
{
    public static List<double>? TryParseLinePattern(string? pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern)) return null;
        // D3 (audit 2026-12-05) : entrée bornée — au plus
        // 4096 caractères lus et 64 valeurs gardées, chacune
        // bornée à [0, 10000]. Un motif hostile (« 1,1,1,... »
        // sur 1 Mo) ne peut plus allouer un DashArray géant.
        string source = pattern.Length > 4096 ? pattern[..4096] : pattern;
        string[] morceaux = source.Split(
            new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
        List<double> motif = new();
        foreach (string morceau in morceaux)
        {
            if (double.TryParse(morceau, NumberStyles.Float, CultureInfo.InvariantCulture, out double valeur)
                && Compat.EstFini(valeur))
            {
                motif.Add(Compat.Borner(valeur, 0, 10000));
                if (motif.Count >= 64) break;
            }
        }
        return motif.Count > 0 ? motif : null;
    }
    public static (double Left, double Top, double Right, double Bottom) EffectiveTextPadding(double textSpacing, bool horizontal)
    {
        double left = horizontal ? 8 : 2;
        double top = horizontal ? 2 : 8;
        double right = horizontal ? 8 : 2;
        double bottom = horizontal ? 2 : 8;
        // textSpacing non fini (NaN = automatique par conception,
        // ±infini = garde v58 W8) : marge automatique 8/2. Avant,
        // +infini passait Math.Max et donnait un Padding infini.
        if (Compat.EstFini(textSpacing))
        {
            double spacing = Math.Max(0, textSpacing);
            if (horizontal)
            {
                left = spacing;
                right = spacing;
            }
            else
            {
                top = spacing;
                bottom = spacing;
            }
        }
        return (Math.Max(0, left), Math.Max(0, top), Math.Max(0, right), Math.Max(0, bottom));
    }
    public static double ComposanteMarge(double valeur) =>
        Compat.EstFini(valeur) ? Compat.Borner(valeur, -1000000.0, 1000000.0) : 8.0;
}
