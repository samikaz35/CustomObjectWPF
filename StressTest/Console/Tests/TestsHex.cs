using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// ColorPickerCustom.TryParseHex / ToHex (extraits en uint ARGB).
/// Formats documentés : "#RRGGBB", "RRGGBB", "#RGB" (chiffre doublé),
/// "#AARRGGBB" et "#ARGB" (alpha explicite, nouveau v58 W9 :
/// l'alpha survit à l'aller-retour hex).
/// </summary>
public static class TestsHex
{
    public static void Test_Hex_Valides()
    {
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("#FF00AA", out uint a) && a == 0xFFFF00AAu,
            $"\"#FF00AA\" : attendu 0xFFFF00AA, obtenu 0x{a:X8}");
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("FF00AA", out uint b) && b == 0xFFFF00AAu,
            "Sans « # » : \"FF00AA\"");
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("#F0A", out uint c) && c == 0xFFFF00AAu,
            $"Forme courte \"#F0A\" : attendu 0xFFFF00AA (chiffres doublés), obtenu 0x{c:X8}");
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("f0a", out uint d) && d == 0xFFFF00AAu,
            "Forme courte minuscules \"f0a\"");
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("  #00ff00  ", out uint e) && e == 0xFF00FF00u,
            "Espaces autour tolérés");
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("#000000", out uint f) && f == 0xFF000000u,
            "\"#000000\" -> noir opaque");
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("#80FF0000", out uint g) && g == 0x80FF0000u,
            $"\"#80FF0000\" (AARRGGBB) : attendu 0x80FF0000, obtenu 0x{g:X8}");
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("80FF0000", out uint h) && h == 0x80FF0000u,
            "AARRGGBB sans « # » : \"80FF0000\"");
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("#8F00", out uint i) && i == 0x88FF0000u,
            $"Forme courte ARGB \"#8F00\" : attendu 0x88FF0000 (chiffres doublés), obtenu 0x{i:X8}");
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("#00FF0000", out uint j) && j == 0x00FF0000u,
            "Alpha 00 (transparent) accepté");
    }

    public static void Test_Hex_Invalides()
    {
        string?[] invalides =
        {
            null, "", "   ", "#GG0000", "#12", "#12345", "#1234567", "#123456789",
            "#GGGGGGGG", "rouge", "##FF0000", "#FF 00", "0xFF00", "#FF00A\u00A0",
        };
        foreach (string? s in invalides)
        {
            bool ok = ColorPickerExtrait.TryParseHex(s, out uint argb);
            Cadre.Verifier(!ok, $"TryParseHex({(s == null ? "null" : "\"" + s + "\"")}) : attendu refusé, obtenu 0x{argb:X8}");
            Cadre.VerifierEgal(0xFF000000u, argb, $"Valeur out en cas d'échec pour \"{s}\" (noir par défaut)");
        }
        var (okGeant, duree) = Cadre.Chronometrer(
            () => ColorPickerExtrait.TryParseHex(new string('F', 10000), out _));
        Cadre.Verifier(!okGeant, "10000 chiffres hex : refusé (longueur)");
        Cadre.Verifier(duree < 100, $"10000 chiffres hex : attendu < 100 ms, obtenu {duree} ms");
    }

    public static void Test_Hex_AlphaSupporte()
    {
        // v58 W9 : avant, "#80FF0000" était refusé et ToHex perdait
        // l'alpha (FromRgb). Maintenant l'alpha est lu, écrit et
        // préservé à l'aller-retour.
        Cadre.Verifier(ColorPickerExtrait.TryParseHex("#80FF0000", out uint relu) && relu == 0x80FF0000u,
            $"\"#80FF0000\" (AARRGGBB) : attendu accepté 0x80FF0000, obtenu 0x{relu:X8}");
        Cadre.VerifierEgal("#80FF0000", ColorPickerExtrait.ToHex(0x80FF0000u),
            "ToHex d'une couleur translucide : forme #AARRGGBB");
        Cadre.VerifierEgal("#FF0000", ColorPickerExtrait.ToHex(0xFFFF0000u),
            "ToHex d'une couleur opaque : forme courte #RRGGBB (compatibilité)");
        Cadre.VerifierEgal("#00FF0000", ColorPickerExtrait.ToHex(0x00FF0000u),
            "ToHex alpha 00 : #00FF0000, pas la forme courte");
        Cadre.Verifier(ColorPickerExtrait.TryParseHex(ColorPickerExtrait.ToHex(0x12345678u), out uint allerRetour)
            && allerRetour == 0x12345678u,
            $"Aller-retour alpha quelconque 0x12345678 : relu 0x{allerRetour:X8}");
    }

    public static void Test_Hex_AllerRetourFuzz()
    {
        var rnd = new Random(43);
        for (int i = 0; i < 10000; i++)
        {
            uint rgb = (uint)rnd.Next(0, 0x1000000);
            uint argb = 0xFF000000u | rgb;
            string hex = ColorPickerExtrait.ToHex(argb);
            Cadre.Verifier(ColorPickerExtrait.TryParseHex(hex, out uint relu) && relu == argb,
                $"Aller-retour ToHex->TryParseHex pour 0x{argb:X8} via \"{hex}\" : relu 0x{relu:X8}");
        }
        // v58 W9 : alpha quelconque (32 bits complets) sans perte.
        for (int i = 0; i < 10000; i++)
        {
            #if NET5_0_OR_GREATER
            uint argb = (uint)rnd.NextInt64(0, 0x100000000L);
#else
            uint argb = (uint)(rnd.NextDouble() * 4294967296.0);
#endif
            string hex = ColorPickerExtrait.ToHex(argb);
            Cadre.Verifier(ColorPickerExtrait.TryParseHex(hex, out uint relu) && relu == argb,
                $"Aller-retour alpha ToHex->TryParseHex pour 0x{argb:X8} via \"{hex}\" : relu 0x{relu:X8}");
        }
        foreach (string s in Cadre.FuzzChaines(47, 10000, 12, "#0123456789ABCDEFabcdefxyz "))
        {
            bool ok = ColorPickerExtrait.TryParseHex(s, out uint argb);
            if (ok)
            {
                Cadre.Verifier(ColorPickerExtrait.TryParseHex(ColorPickerExtrait.ToHex(argb), out uint relu) && relu == argb,
                    $"TryParseHex(\"{s}\")=0x{argb:X8} : aller-retour ToHex incohérent (relu 0x{relu:X8})");
            }
        }
    }
}
