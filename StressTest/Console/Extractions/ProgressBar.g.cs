// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ProgressBarCustom.cs:218 le 2026-12-06 — adaptations : bornes effectives (audit 2026-12-05) : toujours finies (NaN et ±Infini assainis : lo non fini -> 0, hi non fini -> lo, hi < lo -> hi = lo).
// Extrait de ProgressBarCustom.cs:253 le 2026-12-06 — adaptations : ratio anti-débordement (audit 2026-12-05) : normalisation par la plus grande magnitude ; plage nulle -> 1.0 (parité base).
// Extrait de ProgressBarCustom.cs:271 le 2026-12-06 — adaptations : texte % UIA : même ratio que l'affichage, AwayFromZero.
// Extrait de ProgressBarCustom.cs:289 le 2026-12-06 — adaptations : callback de coercition DP -> fonction pure (v57, W3 ; bornes finies audit 2026-12-05 ; VAL-05 round 5) : le cast du contrôle est retiré, Minimum/Maximum et la valeur effective précédente (control.Value, gardée sur pose non finie contre borne infinie ouverte) deviennent des paramètres ; le corps délègue à BornesEffectivesBarre puis borne (NaN ou sous lo -> lo, au-dessus de hi -> hi).
// Extrait de CircularProgressBarCustom.cs:221 le 2026-12-06 — adaptations : mêmes bornes effectives côté anneau (RA5.8).
// Extrait de CircularProgressBarCustom.cs:253 le 2026-12-06 — adaptations : même ratio côté anneau (RA5.8).
// Extrait de CircularProgressBarCustom.cs:287 le 2026-12-06 — adaptations : même coercition côté anneau (RA5.8 : un même défaut partout) ; les tests vérifient que barre et anneau donnent le même résultat.

#nullable enable

using System;
using System.Globalization;

namespace StressConsole.Extractions;

public static class ProgressBarExtrait
{
    public static (double Lo, double Hi) BornesEffectivesBarre(double minimum, double maximum)
    {
        // VAL-05 (round 5) : une borne infinie « ouverte »
        // (Maximum=+Infini, Minimum=-Infini) ne borne pas de
        // son côté — l'ancien assainissement ramenait
        // Maximum=+Infini à Minimum et écrasait Value à 0.
        // NaN reste assaini (Minimum -> 0, Maximum -> lo) et
        // l'inversion est ramenée ; la Value effective reste
        // finie par CoerceProgressValue (pose non finie =
        // valeur précédente gardée).
        double lo = double.IsNaN(minimum) ? 0.0 : minimum;
        double hi = double.IsNaN(maximum) ? lo : maximum;
        if (hi < lo) hi = lo;
        return (lo, hi);
    }
    public static double RatioProgressionBarre(double valeur, double lo, double hi)
    {
        if (hi <= lo) return 1.0;
        double m = Math.Max(Math.Abs(lo), Math.Max(Math.Abs(hi), Math.Abs(valeur)));
        if (m <= 0 || !double.IsFinite(m)) return 0.0;
        double ratio = (valeur / m - lo / m) / (hi / m - lo / m);
        if (!double.IsFinite(ratio)) return 0.0;
        return Math.Max(0, Math.Min(1, ratio));
    }
    public static string TextePourcentageBarre(double valeur, double lo, double hi)
    {
        double pourcentage = RatioProgressionBarre(valeur, lo, hi) * 100.0;
        return Math.Round(pourcentage, MidpointRounding.AwayFromZero)
            .ToString("0", CultureInfo.InvariantCulture) + "%";
    }
    public static double CoerceBarre(double baseValue, double minimum, double maximum, double valeurPrecedente = 0.0)
    {
                (double lo, double hi) = BornesEffectivesBarre(minimum, maximum);
        double v = baseValue;
        double coerced = double.IsNaN(v) ? (double.IsFinite(lo) ? lo : 0.0)
            : v < lo ? lo : v > hi ? hi : v;
        // Pose non finie contre borne ouverte (Value=+Infini,
        // Maximum=+Infini) : la valeur effective précédente
        // est gardée — jamais de Value infinie relisible.
        if (!double.IsFinite(coerced))
        {
            double precedente = valeurPrecedente;
            coerced = double.IsFinite(precedente) ? precedente
                : double.IsFinite(lo) ? lo : 0.0;
        }
        // Correction différée (round 2, VAL-24) : quand la
        // coercition change la valeur (150 -> 100) mais que la
        // valeur effective ne bouge pas (100 -> 100, pose
        // SetCurrentValue(150) sur une barre déjà à 100), aucun
        // callback ne part : la persistance d'OnValueChanged ne
        // tourne pas et le Binding TwoWay pousse la valeur brute
        // 150 au modèle. On planifie donc, hors du callback de
        // coercition (jamais de SetValue dedans), une réécriture
        // de la base à la valeur effective : le modèle reçoit
        // 100 (contrat W3). Fusionnée par drapeau : une seule
        // correction en attente à la fois.
                return coerced;
    }
    public static (double Lo, double Hi) BornesEffectivesAnneau(double minimum, double maximum)
    {
        // VAL-05 (round 5) : une borne infinie « ouverte »
        // (Maximum=+Infini, Minimum=-Infini) ne borne pas de
        // son côté — l'ancien assainissement ramenait
        // Maximum=+Infini à Minimum et écrasait Value à 0.
        // NaN reste assaini (Minimum -> 0, Maximum -> lo) et
        // l'inversion est ramenée ; la Value effective reste
        // finie par CoerceProgressValue (pose non finie =
        // valeur précédente gardée).
        double lo = double.IsNaN(minimum) ? 0.0 : minimum;
        double hi = double.IsNaN(maximum) ? lo : maximum;
        if (hi < lo) hi = lo;
        return (lo, hi);
    }
    public static double RatioProgressionAnneau(double valeur, double lo, double hi)
    {
        if (hi <= lo) return 1.0;
        double m = Math.Max(Math.Abs(lo), Math.Max(Math.Abs(hi), Math.Abs(valeur)));
        if (m <= 0 || !double.IsFinite(m)) return 0.0;
        double ratio = (valeur / m - lo / m) / (hi / m - lo / m);
        if (!double.IsFinite(ratio)) return 0.0;
        return Math.Max(0, Math.Min(1, ratio));
    }
    public static double CoerceAnneau(double baseValue, double minimum, double maximum, double valeurPrecedente = 0.0)
    {
                (double lo, double hi) = BornesEffectivesAnneau(minimum, maximum);
        double v = baseValue;
        double coerced = double.IsNaN(v) ? (double.IsFinite(lo) ? lo : 0.0)
            : v < lo ? lo : v > hi ? hi : v;
        // Pose non finie contre borne ouverte (Value=+Infini,
        // Maximum=+Infini) : la valeur effective précédente
        // est gardée — jamais de Value infinie relisible.
        if (!double.IsFinite(coerced))
        {
            double precedente = valeurPrecedente;
            coerced = double.IsFinite(precedente) ? precedente
                : double.IsFinite(lo) ? lo : 0.0;
        }
        // Correction différée (round 2, VAL-24) : quand la
        // coercition change la valeur (150 -> 100) mais que la
        // valeur effective ne bouge pas (100 -> 100, pose
        // SetCurrentValue(150) sur une barre déjà à 100), aucun
        // callback ne part : la persistance d'OnValueChanged ne
        // tourne pas et le Binding TwoWay pousse la valeur brute
        // 150 au modèle. On planifie donc, hors du callback de
        // coercition (jamais de SetValue dedans), une réécriture
        // de la base à la valeur effective : le modèle reçoit
        // 100 (contrat W3). Fusionnée par drapeau : une seule
        // correction en attente à la fois.
                return coerced;
    }
}
