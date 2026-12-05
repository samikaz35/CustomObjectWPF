// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ProgressBarCustom.cs:179 le 2026-12-04 — adaptations : callback de coercition DP -> fonction pure (v57, W3) : le cast du contrôle est retiré, Minimum/Maximum deviennent des paramètres ; corps inchangé (lo = NaN ? 0 : Minimum, hi = NaN ? lo : Maximum, hi < lo -> hi = lo, NaN ou sous lo -> lo, au-dessus de hi -> hi).
// Extrait de CircularProgressBarCustom.cs:189 le 2026-12-04 — adaptations : même coercition côté anneau (RA5.8 : un même défaut partout) ; les tests vérifient que barre et anneau donnent le même résultat.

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
        double coerced = double.IsNaN(v) || v < lo ? lo : v > hi ? hi : v;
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
    public static double CoerceAnneau(double baseValue, double minimum, double maximum)
    {
                double lo = double.IsNaN(minimum) ? 0.0 : minimum;
        double hi = double.IsNaN(maximum) ? lo : maximum;
        if (hi < lo) hi = lo;
        double v = baseValue;
        double coerced = double.IsNaN(v) || v < lo ? lo : v > hi ? hi : v;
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
