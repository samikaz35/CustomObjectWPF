using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// SliderCustom.ApplySnap : snap sur les ticks (IsSnapToTickEnabled).
/// Le bornage de RangeBase (WPF) n'est pas extrait : quand le snap est
/// désactivé ou la fréquence invalide, ApplySnap retourne la valeur
/// telle quelle et c'est RangeBase qui borne ensuite.
/// </summary>
public static class TestsSlider
{
    private static string N(double v) => v.ToString("R", CultureInfo.InvariantCulture);

    public static void Test_Slider_SnapBornesEtPas_Fuzz()
    {
        foreach (double v in Cadre.FuzzDoubles(11, 20000))
        {
            if (double.IsNaN(v)) continue;
            double s = SliderExtrait.ApplySnap(v, true, 0.3, -10, 50);
            Cadre.Verifier(!double.IsNaN(s) && s >= -10 && s <= 50,
                $"ApplySnap({N(v)}, freq=0.3, [-10,50]) : attendu dans les bornes, obtenu {N(s)}");
            double k = (s - (-10)) / 0.3;
            Cadre.Verifier(s == -10 || s == 50 || Math.Abs(k - Math.Round(k)) < 1e-6,
                $"ApplySnap({N(v)}, freq=0.3, [-10,50]) : attendu sur un tick (ou borne), obtenu {N(s)}");
            Cadre.VerifierEgal(s, SliderExtrait.ApplySnap(s, true, 0.3, -10, 50),
                $"Idempotence du snap pour {N(v)} (documentée dans le code)");
        }
    }

    public static void Test_Slider_SnapMonotone()
    {
        var valeurs = Cadre.FuzzDoubles(23, 3000).Where(v => !double.IsNaN(v)).OrderBy(v => v).ToList();
        double precedent = double.NegativeInfinity;
        double precedentEntree = double.NegativeInfinity;
        foreach (double v in valeurs)
        {
            double s = SliderExtrait.ApplySnap(v, true, 2.5, 0, 100);
            Cadre.Verifier(s >= precedent,
                $"Monotonie : snap({N(precedentEntree)})={N(precedent)} mais snap({N(v)})={N(s)}");
            precedent = s;
            precedentEntree = v;
        }
    }

    public static void Test_Slider_SnapDesactiveOuFreqInvalide()
    {
        Cadre.VerifierEgal(42.0, SliderExtrait.ApplySnap(42, false, 1, 0, 100), "Snap désactivé : valeur inchangée");
        Cadre.VerifierEgal(42.0, SliderExtrait.ApplySnap(42, true, 0, 0, 100), "TickFrequency=0 : valeur inchangée (garde !(freq>0))");
        Cadre.VerifierEgal(42.0, SliderExtrait.ApplySnap(42, true, -1, 0, 100), "TickFrequency=-1 : valeur inchangée");
        Cadre.VerifierEgal(42.0, SliderExtrait.ApplySnap(42, true, double.NaN, 0, 100), "TickFrequency=NaN : valeur inchangée (garde !(freq>0))");
        Cadre.VerifierEgal(30.0, SliderExtrait.ApplySnap(27.5, true, 10, 0, 100), "Snap 27.5 freq 10 -> 30 (AwayFromZero)");
        Cadre.VerifierEgal(100.0, SliderExtrait.ApplySnap(999, true, 10, 0, 100), "Snap 999 -> borné 100");
    }

    public static void Test_Slider_SnapNaN()
    {
        double s = SliderExtrait.ApplySnap(double.NaN, true, 1, 0, 100);
        Cadre.Verifier(!double.IsNaN(s) && s >= 0 && s <= 100,
            $"ApplySnap(NaN, freq=1, [0,100]) : attendu une valeur bornée (pas NaN), obtenu {N(s)}");
    }

    public static void Test_Slider_SnapFreqInfinie()
    {
        double s = SliderExtrait.ApplySnap(42, true, double.PositiveInfinity, 0, 100);
        Cadre.Verifier(!double.IsNaN(s) && s >= 0 && s <= 100,
            $"ApplySnap(42, TickFrequency=+Infinity, [0,100]) : attendu une valeur bornée, obtenu {N(s)} " +
            "(0 * Infinity = NaN dans le calcul du snap)");
    }

    public static void Test_Slider_RayonSur()
    {
        // v58 (W8) : garde des rayons CornerRadius (Slider,
        // TabControl, Divider — même garde que ScrollViewer).
        Cadre.VerifierEgal(0.0, SliderExtrait.RayonSur(double.NaN), "Rayon NaN -> 0");
        Cadre.VerifierEgal(0.0, SliderExtrait.RayonSur(double.PositiveInfinity), "Rayon +Infini -> 0");
        Cadre.VerifierEgal(0.0, SliderExtrait.RayonSur(double.NegativeInfinity), "Rayon -Infini -> 0");
        Cadre.VerifierEgal(0.0, SliderExtrait.RayonSur(-5), "Rayon -5 -> 0");
        Cadre.VerifierEgal(0.0, SliderExtrait.RayonSur(0), "Rayon 0 respecté (carré)");
        Cadre.VerifierEgal(6.0, SliderExtrait.RayonSur(6), "Rayon 6 respecté");
        Cadre.VerifierEgal(1000.0, SliderExtrait.RayonSur(1000), "Rayon 1000 respecté (pilule)");
        foreach (double v in Cadre.FuzzDoubles(58, 2000))
        {
            double r = SliderExtrait.RayonSur(v);
            Cadre.Verifier(double.IsFinite(r) && r >= 0, $"RayonSur({v}) -> {r} : fini >= 0 attendu");
        }
    }

    public static void Test_Slider_CoercitionsGeometrie()
    {
        Cadre.VerifierEgal(18.0, SliderExtrait.CoerceThumbSize(double.NaN), "ThumbSize NaN -> 18");
        Cadre.VerifierEgal(0.0, SliderExtrait.CoerceThumbSize(-1), "ThumbSize négatif -> 0");
        Cadre.VerifierEgal(18.0, SliderExtrait.CoerceThumbSize(double.PositiveInfinity), "ThumbSize +Infini -> 18");
        Cadre.VerifierEgal(6.0, SliderExtrait.CoerceTrackHeight(double.NaN), "TrackHeight NaN -> 6");
        Cadre.VerifierEgal(0.0, SliderExtrait.CoerceTrackHeight(-3), "TrackHeight négatif -> 0");
    }
}
