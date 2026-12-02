// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de SliderCustom.cs:760 le 2026-12-02 — adaptations : propriétés héritées de Slider/RangeBase (IsSnapToTickEnabled, TickFrequency, Minimum, Maximum) -> paramètres ; les gardes v57 (valeur NaN -> Minimum, fréquence non finie/nulle/négative -> valeur, snap NaN -> valeur, borne NaN -> valeur) sont dans le corps verbatim. Le bornage [Minimum, Maximum] de RangeBase n'est PAS extrait (il vit dans WPF).
// Extrait de SliderCustom.cs:611 le 2026-12-02 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de SliderCustom.cs:617 le 2026-12-02 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de SliderCustom.cs:641 le 2026-12-02 — adaptations : garde géométrique des rayons (v58, W8) : visibilité public ; corps inchangé (non fini ou négatif -> 0). La reconstruction CornerRadius de CoerceCornerRadius (Slider/TabControl/Divider) est de la colle WPF vérifiée par compilation.

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class SliderExtrait
{
    public static double ApplySnap(double value, bool isSnapToTickEnabled, double tickFrequency, double minimum, double maximum)
    {
        // NaN en entrée : RangeBase borne un Value NaN à minimum ;
        // on fait pareil ici pour ne jamais poser NaN en retour.
        // minimum NaN (ne devrait pas arriver via RangeBase)
        // retombe sur le défaut 0.
        if (double.IsNaN(value)) return double.IsNaN(minimum) ? 0.0 : minimum;

        if (!isSnapToTickEnabled) return value;

        double freq = tickFrequency;
        // Fréquence non finie (+∞ / NaN) ou nulle / négative : pas
        // de snap possible, la valeur repart telle quelle et
        // RangeBase la borne au SetCurrentValue des appelants.
        // Avant, +∞ passait le test « freq > 0 » et produisait NaN.
        if (!double.IsFinite(freq) || freq <= 0) return value;

        double snapped = Math.Round((value - minimum) / freq, MidpointRounding.AwayFromZero) * freq + minimum;
        // Filet de sécurité : des bornes infinies peuvent encore
        // donner un snap NaN (∞ - ∞) ; la valeur non snappée vaut
        // mieux qu'un NaN posé dans Value.
        if (double.IsNaN(snapped)) return value;
        double borne = Math.Max(minimum, Math.Min(maximum, snapped));
        return double.IsNaN(borne) ? value : borne;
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
    public static double RayonSur(double rayon)
    {
        return double.IsFinite(rayon) ? Math.Max(0, rayon) : 0;
    }
}
