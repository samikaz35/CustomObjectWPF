// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de SliderCustom.cs:1148 le 2026-12-20 — adaptations : propriétés héritées de Slider/RangeBase (IsSnapToTickEnabled, TickFrequency, Minimum, Maximum) -> paramètres ; les gardes v57 (valeur NaN -> Minimum, fréquence non finie/nulle/négative -> valeur, snap NaN -> valeur, borne NaN -> valeur) sont dans le corps verbatim. Le bornage [Minimum, Maximum] vit depuis le 2026-12-05 dans CoerceValueSlider (reproduction de ConstrainToRange + réécriture TwoWay différée) : non extrait, prouvé par le harnais (VAL-44), la partie pure est le clamp ci-dessus.
// Extrait de SliderCustom.cs:912 le 2026-12-20 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de SliderCustom.cs:918 le 2026-12-20 — adaptations : callback DP -> fonction pure ; corps inchangé.
// Extrait de SliderCustom.cs:942 le 2026-12-20 — adaptations : garde géométrique des rayons (v58, W8) : visibilité public ; plafond central BornesExtrait.TailleLayoutMax (fuzz équipe 4). La reconstruction CornerRadius de CoerceCornerRadius (Slider/TabControl/Divider) est de la colle WPF vérifiée par compilation.

#nullable enable

using System;
using System.Collections.Generic;

namespace StressConsole.Extractions;

public static class SliderExtrait
{
    public static double ApplySnap(double value, bool isSnapToTickEnabled, double tickFrequency, double minimum, double maximum, IReadOnlyList<double>? ticks = null)
    {
        // NaN en entrée : RangeBase borne un Value NaN à minimum ;
        // on fait pareil ici pour ne jamais poser NaN en retour.
        // minimum NaN (ne devrait pas arriver via RangeBase)
        // retombe sur le défaut 0.
        if (double.IsNaN(value)) return double.IsNaN(minimum) ? 0.0 : minimum;

        if (!isSnapToTickEnabled) return value;

        // Ticks explicites (audit exhaustif 2026-12-05) : le
        // Slider de base snappe sur la collection Ticks quand
        // elle est non vide et IGNORE alors tickFrequency
        // (Slider.SnapToTick, sources WPF) — le drag maison ne
        // connaissait que tickFrequency : avec des Ticks posés,
        // le clavier snappait juste et le drag faux. Même
        // algorithme que la base : tick précédent / suivant,
        // égalité -> suivant.
        
        if (ticks != null && ticks.Count > 0)
        {
            double precedent = minimum;
            double suivant = maximum;
            for (int i = 0; i < ticks.Count; i++)
            {
                double tick = ticks[i];
                if (double.IsNaN(tick)) continue;
                if (tick < value && tick > precedent) precedent = tick;
                else if (tick > value && tick < suivant) suivant = tick;
                else if (tick == value) return value;
            }
            return value >= (precedent + suivant) * 0.5 ? suivant : precedent;
        }

        double freq = tickFrequency;
        // Fréquence non finie (+∞ / NaN) ou nulle / négative : pas
        // de snap possible, la valeur repart telle quelle et
        // RangeBase la borne au SetCurrentValue des appelants.
        // Avant, +∞ passait le test « freq > 0 » et produisait NaN.
        if (!Compat.EstFini(freq) || freq <= 0) return value;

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
        return BornesExtrait.TailleLayout(v, 18.0);
    }
    public static double CoerceTrackHeight(double baseValue)
    {
        double v = baseValue;
        return BornesExtrait.TailleLayout(v, 6.0);
    }
    public static double RayonSur(double rayon)
    {
        return Compat.EstFini(rayon) ? Compat.Borner(rayon, 0.0, BornesExtrait.TailleLayoutMax) : 0.0;
    }
}
