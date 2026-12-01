using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// RangeSliderCustom : coercitions Minimum/Maximum/Lower/Upper et pas.
/// Les séquences rejouent l'ordre des callbacks du contrôle
/// (Minimum changé -> Coerce Maximum, Lower, Upper ; Maximum changé ->
/// Coerce Lower, Upper).
/// </summary>
public static class TestsRangeSlider
{
    private static string N(double v) => v.ToString("R", CultureInfo.InvariantCulture);

    private sealed class Etat
    {
        public double Min = 0, Max = 100, Lo = 0, Up = 100;

        public void PoserMinimum(double v)
        {
            Min = RangeSliderExtrait.CoerceMinimum(v);
            Max = RangeSliderExtrait.CoerceMaximum(Max, Min);
            Lo = RangeSliderExtrait.ClampLower(Lo, Min, Up, Max);
            Up = RangeSliderExtrait.ClampUpper(Up, Min, Lo, Max);
        }

        public void PoserMaximum(double v)
        {
            Max = RangeSliderExtrait.CoerceMaximum(v, Min);
            Lo = RangeSliderExtrait.ClampLower(Lo, Min, Up, Max);
            Up = RangeSliderExtrait.ClampUpper(Up, Min, Lo, Max);
        }

        public void PoserLower(double v) => Lo = RangeSliderExtrait.ClampLower(v, Min, Up, Max);
        public void PoserUpper(double v) => Up = RangeSliderExtrait.ClampUpper(v, Min, Lo, Max);

        public string Decrire() => $"Minimum={N(Min)} Maximum={N(Max)} Lower={N(Lo)} Upper={N(Up)}";
    }

    public static void Test_RangeSlider_SequenceFuzzFinie()
    {
        var rnd = new Random(5);
        for (int i = 0; i < 3000; i++)
        {
            var e = new Etat();
            for (int pas = 0; pas < 12; pas++)
            {
                double v = rnd.Next(5) switch
                {
                    0 => 0.0,
                    1 => -0.0,
                    2 => (rnd.NextDouble() - 0.5) * 2e6,
                    3 => rnd.Next(-200, 301),
                    _ => (rnd.NextDouble() - 0.5) * 400,
                };
                int op = rnd.Next(4);
                switch (op)
                {
                    case 0: e.PoserMinimum(v); break;
                    case 1: e.PoserMaximum(v); break;
                    case 2: e.PoserLower(v); break;
                    default: e.PoserUpper(v); break;
                }
                Cadre.Verifier(!double.IsNaN(e.Lo) && !double.IsNaN(e.Up) && e.Lo <= e.Up,
                    $"Invariant Lower<=Upper, séquence #{i} pas {pas} op={op} v={N(v)} : {e.Decrire()}");
                Cadre.Verifier(e.Min <= e.Max && e.Lo >= e.Min && e.Up <= e.Max,
                    $"Invariant bornes, séquence #{i} pas {pas} op={op} v={N(v)} : {e.Decrire()}");
            }
        }
    }

    public static void Test_RangeSlider_MinimumInfini_CasseOrdre()
    {
        var e = new Etat();
        e.PoserLower(20);
        e.PoserUpper(80);
        e.PoserMinimum(double.PositiveInfinity);
        Cadre.Verifier(e.Lo <= e.Up,
            $"Entrée : Lower=20 Upper=80 puis Minimum=+Infinity : attendu Lower<=Upper " +
            $"(Maximum remonté à Minimum), obtenu {e.Decrire()}");
    }

    public static void Test_RangeSlider_FuzzAvecInfinis()
    {
        var rnd = new Random(5);
        for (int i = 0; i < 3000; i++)
        {
            var e = new Etat();
            var historique = new List<string>();
            for (int pas = 0; pas < 12; pas++)
            {
                double v = Cadre.FuzzDoubles(1000 + i * 31 + pas, 1).First();
                int op = rnd.Next(4);
                historique.Add($"{new[] { "Min", "Max", "Lo", "Up" }[op]}={N(v)}");
                switch (op)
                {
                    case 0: e.PoserMinimum(v); break;
                    case 1: e.PoserMaximum(v); break;
                    case 2: e.PoserLower(v); break;
                    default: e.PoserUpper(v); break;
                }
                Cadre.Verifier(!double.IsNaN(e.Lo) && !double.IsNaN(e.Up) && e.Lo <= e.Up,
                    $"Invariant Lower<=Upper cassé, séquence #{i} [{string.Join(" ", historique)}] : {e.Decrire()}");
            }
        }
    }

    public static void Test_RangeSlider_NaN()
    {
        Cadre.VerifierEgal(0.0, RangeSliderExtrait.CoerceMinimum(double.NaN), "CoerceMinimum(NaN) -> défaut 0");
        Cadre.VerifierEgal(100.0, RangeSliderExtrait.CoerceMaximum(double.NaN, 50), "CoerceMaximum(NaN, Min=50) -> défaut 100");
        Cadre.VerifierEgal(150.0, RangeSliderExtrait.CoerceMaximum(double.NaN, 150), "CoerceMaximum(NaN, Min=150) -> 150");
        Cadre.VerifierEgal(10.0, RangeSliderExtrait.ClampLower(double.NaN, 10, 80, 100), "ClampLower(NaN) -> Minimum");
        Cadre.VerifierEgal(100.0, RangeSliderExtrait.ClampUpper(double.NaN, 10, 20, 100), "ClampUpper(NaN) -> Maximum");
        Cadre.VerifierEgal(double.PositiveInfinity, RangeSliderExtrait.CoerceMinimum(double.PositiveInfinity),
            "CoerceMinimum(+Infini) : seul NaN est refusé");
    }

    public static void Test_RangeSlider_PasEtGeometrie()
    {
        Cadre.VerifierEgal(1.0, RangeSliderExtrait.CoerceSmallChange(double.NaN), "SmallChange NaN -> 1");
        Cadre.VerifierEgal(1.0, RangeSliderExtrait.CoerceSmallChange(double.PositiveInfinity), "SmallChange +Infini -> 1");
        Cadre.VerifierEgal(-5.0, RangeSliderExtrait.CoerceSmallChange(-5), "SmallChange négatif respecté (documenté)");
        Cadre.VerifierEgal(0.0, RangeSliderExtrait.CoerceSmallChange(0), "SmallChange 0 respecté");
        Cadre.VerifierEgal(10.0, RangeSliderExtrait.CoerceLargeChange(double.NegativeInfinity), "LargeChange -Infini -> 10");
        Cadre.VerifierEgal(-3.0, RangeSliderExtrait.CoerceLargeChange(-3), "LargeChange négatif respecté");
        Cadre.VerifierEgal(18.0, RangeSliderExtrait.CoerceThumbSize(double.NaN), "ThumbSize NaN -> 18");
        Cadre.VerifierEgal(0.0, RangeSliderExtrait.CoerceThumbSize(-2), "ThumbSize négatif -> 0");
    }

    public static void Test_RangeSlider_MinimumDepasseMaximum()
    {
        var e = new Etat();
        e.PoserLower(20);
        e.PoserUpper(80);
        e.PoserMinimum(150);
        Cadre.VerifierEgal(150.0, e.Max, "Minimum=150 remonte Maximum à 150");
        Cadre.VerifierEgal(150.0, e.Lo, "Lower suit à 150");
        Cadre.VerifierEgal(150.0, e.Up, "Upper suit à 150");

        var e2 = new Etat();
        e2.PoserLower(20);
        e2.PoserUpper(80);
        e2.PoserMaximum(10);
        Cadre.VerifierEgal(10.0, e2.Lo, "Maximum=10 : Lower bornée à 10");
        Cadre.VerifierEgal(10.0, e2.Up, "Maximum=10 : Upper bornée à 10");
    }
}
