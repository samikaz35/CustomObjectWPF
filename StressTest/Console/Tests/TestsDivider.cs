using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// DividerCustom (v58, W8) : LinePattern non fini, TextSpacing non
/// fini, composantes de marge non finies.
/// </summary>
public static class TestsDivider
{
    private static string Motif(List<double>? m) => m == null ? "null" : string.Join(",", m.Select(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture)));

    public static void Test_Divider_LinePatternNonFini()
    {
        Cadre.VerifierEgal("4,2", Motif(DividerExtrait.TryParseLinePattern("4,2")), "Motif 4,2");
        Cadre.VerifierEgal("null", Motif(DividerExtrait.TryParseLinePattern("1e999")),
            "LinePattern 1e999 (+infini) -> null, LineStyle s'applique (v58 W8 : plus de DashArray infini)");
        Cadre.VerifierEgal("2", Motif(DividerExtrait.TryParseLinePattern("1e999,2")),
            "Motif 1e999,2 : le non-fini est ignoré, 2 reste");
        Cadre.VerifierEgal("2", Motif(DividerExtrait.TryParseLinePattern("NaN,2")),
            "Motif NaN,2 : NaN ignoré");
        Cadre.VerifierEgal("null", Motif(DividerExtrait.TryParseLinePattern("-1e999")),
            "Motif -1e999 (-infini) -> null");
        Cadre.VerifierEgal("0,2", Motif(DividerExtrait.TryParseLinePattern("-3,2")),
            "Motif -3,2 : négatif ramené à 0");
        Cadre.VerifierEgal("null", Motif(DividerExtrait.TryParseLinePattern("abc")), "Motif illisible -> null");
        Cadre.VerifierEgal("null", Motif(DividerExtrait.TryParseLinePattern(null)), "Motif null -> null");
        Cadre.VerifierEgal("null", Motif(DividerExtrait.TryParseLinePattern("  ")), "Motif vide -> null");
        Cadre.VerifierEgal("4.5,2", Motif(DividerExtrait.TryParseLinePattern("4.5,2")), "Motif décimal 4.5,2");
        foreach (string s in Cadre.FuzzChaines(58, 2000, 20, "0123456789.,;eE+-NaNInfinity "))
        {
            List<double>? m = DividerExtrait.TryParseLinePattern(s);
            Cadre.Verifier(m == null || m.All(v => double.IsFinite(v) && v >= 0),
                $"Motif fuzz \"{s}\" -> [{Motif(m)}] : valeurs finies >= 0 attendues");
        }
    }

    public static void Test_Divider_TextSpacingNonFini()
    {
        Cadre.VerifierEgal((8.0, 2.0, 8.0, 2.0), DividerExtrait.EffectiveTextPadding(double.NaN, true),
            "TextSpacing NaN horizontal -> automatique (8,2,8,2)");
        Cadre.VerifierEgal((8.0, 2.0, 8.0, 2.0), DividerExtrait.EffectiveTextPadding(double.PositiveInfinity, true),
            "TextSpacing +Infini -> automatique (v58 W8 : plus de Padding infini)");
        Cadre.VerifierEgal((2.0, 8.0, 2.0, 8.0), DividerExtrait.EffectiveTextPadding(double.NegativeInfinity, false),
            "TextSpacing -Infini vertical -> automatique (2,8,2,8)");
        Cadre.VerifierEgal((24.0, 2.0, 24.0, 2.0), DividerExtrait.EffectiveTextPadding(24, true),
            "TextSpacing 24 horizontal");
        Cadre.VerifierEgal((2.0, 24.0, 2.0, 24.0), DividerExtrait.EffectiveTextPadding(24, false),
            "TextSpacing 24 vertical");
        Cadre.VerifierEgal((0.0, 2.0, 0.0, 2.0), DividerExtrait.EffectiveTextPadding(-5, true),
            "TextSpacing -5 -> 0 dans le sens du trait");
        Cadre.VerifierEgal((0.0, 2.0, 0.0, 2.0), DividerExtrait.EffectiveTextPadding(0, true),
            "TextSpacing 0 respecté");
        foreach (double v in Cadre.FuzzDoubles(58, 2000))
        {
            foreach (bool h in new[] { true, false })
            {
                var pad = DividerExtrait.EffectiveTextPadding(v, h);
                Cadre.Verifier(
                    double.IsFinite(pad.Left) && double.IsFinite(pad.Top)
                    && double.IsFinite(pad.Right) && double.IsFinite(pad.Bottom)
                    && pad.Left >= 0 && pad.Top >= 0 && pad.Right >= 0 && pad.Bottom >= 0,
                    $"EffectiveTextPadding({v}, horizontal={h}) -> {pad} : fini >= 0 attendu");
            }
        }
    }

    public static void Test_Divider_ComposanteMarge()
    {
        Cadre.VerifierEgal(8.0, DividerExtrait.ComposanteMarge(double.NaN), "Marge NaN -> 8 (défaut Spacing)");
        Cadre.VerifierEgal(8.0, DividerExtrait.ComposanteMarge(double.PositiveInfinity), "Marge +Infini -> 8");
        Cadre.VerifierEgal(8.0, DividerExtrait.ComposanteMarge(double.NegativeInfinity), "Marge -Infini -> 8");
        Cadre.VerifierEgal(-4.0, DividerExtrait.ComposanteMarge(-4), "Marge négative finie respectée (WPF)");
        Cadre.VerifierEgal(0.0, DividerExtrait.ComposanteMarge(0), "Marge 0 respectée");
        Cadre.VerifierEgal(12.5, DividerExtrait.ComposanteMarge(12.5), "Marge 12.5 respectée");
    }
}
