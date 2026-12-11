using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Lot 5B v59 — durcissements prouvés en console (extractions
/// scriptées des corps réels) :
/// - ColorPickerCustom.TryParseHex : borne d'entrée par span
///   (forme trimée > 9 rejetée sans copie), sémantique
///   inchangée (différentiel contre la logique d'avant borne) ;
/// - ColorPickerCustom.CanalSur : canal RGB sûr (non fini -> 0,
///   fini borné [0, 255] puis tronqué comme l'ancien cast) ;
/// - RangeSliderCustom.RayonSur : garde des rayons alignée sur
///   SliderCustom (W8, RA5.8) ;
/// - RangeSliderCustom.DeltaGlissement : delta NaN ignoré
///   (plage infinie × changement nul), delta infini conservé.
/// </summary>
public static class TestsLot5B
{
    // Réplique de la logique TryParseHex d'avant la borne span
    // (v58 W9) : sert d'oracle au différentiel — la borne ne
    // doit changer aucun résultat, seulement éviter la copie
    // d'une entrée géante.
    private static bool TryParseHexAvantBorne(string? texte, out uint argb)
    {
        argb = 0xFF000000u;
        if (string.IsNullOrWhiteSpace(texte)) return false;
        string hex = texte.Trim();
        if (hex.StartsWith("#", StringComparison.Ordinal))
            hex = hex[1..];
        if (hex.Length == 3)
        {
            hex = new string(new[] { hex[0], hex[0], hex[1], hex[1], hex[2], hex[2] });
        }
        else if (hex.Length == 4)
        {
            hex = new string(new[] { hex[0], hex[0], hex[1], hex[1], hex[2], hex[2], hex[3], hex[3] });
        }
        if (hex.Length == 6) hex = "FF" + hex;
        if (hex.Length != 8) return false;
        if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint valeur))
            return false;
        argb = valeur;
        return true;
    }

    public static void Test_Lot5B_HexBorneSemantiqueInchangee()
    {
        string[] cas =
        {
            "#FF00AA", "FF00AA", "#F0A", "#8F00", "#80FF0000", "80FF0000",
            "  #00ff00  ", "#000000", "#GGGGGG", "#12", "#12345", "#1234567",
            "#123456789", "rouge", "##FF0000", "#FF 00", "0xFF00", "", "   ",
            "#AARRGGBB", "#AARRGGBB0", "AARRGGBB0", "#12345678", "#1234567890",
        };
        foreach (string s in cas)
        {
            bool avant = TryParseHexAvantBorne(s, out uint argbAvant);
            bool apres = ColorPickerExtrait.TryParseHex(s, out uint argbApres);
            Cadre.Verifier(avant == apres && argbAvant == argbApres,
                $"Différentiel hex « {s} » : avant {avant}/0x{argbAvant:X8}, après {apres}/0x{argbApres:X8}");
        }

        // Espaces géants autour d'un code valide : toujours accepté
        // (la borne porte sur la forme trimée, pas sur la longueur brute).
        string espacesGeants = new string(' ', 100000) + "#FF00AA" + new string('\t', 100000);
        var (okEspaces, dureeEspaces) = Cadre.Chronometrer(
            () => ColorPickerExtrait.TryParseHex(espacesGeants, out uint a) && a == 0xFFFF00AAu);
        Cadre.Verifier(okEspaces, "Hex valide entouré de 200 000 espaces : refusé à tort");
        Cadre.Verifier(dureeEspaces < 100, $"Hex espaces géants : attendu < 100 ms, obtenu {dureeEspaces} ms");

        // Entrée géante non valide : rejetée vite, sans copie.
        var (okGeant, dureeGeant) = Cadre.Chronometrer(
            () => ColorPickerExtrait.TryParseHex(new string('F', 1000000), out _));
        Cadre.Verifier(!okGeant, "1 000 000 chiffres hex : accepté à tort");
        Cadre.Verifier(dureeGeant < 100, $"1 000 000 chiffres hex : attendu < 100 ms, obtenu {dureeGeant} ms");

        // Fuzz différentiel : la borne ne change aucun résultat.
        foreach (string s in Cadre.FuzzChaines(51, 3000, 14, "#0123456789abcdefABCDEF \txyz"))
        {
            bool avant = TryParseHexAvantBorne(s, out uint argbAvant);
            bool apres = ColorPickerExtrait.TryParseHex(s, out uint argbApres);
            Cadre.Verifier(avant == apres && argbAvant == argbApres,
                $"Fuzz différentiel hex « {s} » : avant {avant}/0x{argbAvant:X8}, après {apres}/0x{argbApres:X8}");
        }
    }

    public static void Test_Lot5B_CanalSur()
    {
        Cadre.VerifierEgal((byte)0, ColorPickerExtrait.CanalSur(0.0), "CanalSur(0)");
        Cadre.VerifierEgal((byte)255, ColorPickerExtrait.CanalSur(255.0), "CanalSur(255)");
        Cadre.VerifierEgal((byte)50, ColorPickerExtrait.CanalSur(50.9), "CanalSur(50.9) tronqué comme l'ancien cast");
        Cadre.VerifierEgal((byte)254, ColorPickerExtrait.CanalSur(254.999), "CanalSur(254.999)");
        Cadre.VerifierEgal((byte)0, ColorPickerExtrait.CanalSur(-3.0), "CanalSur(-3) borné");
        Cadre.VerifierEgal((byte)255, ColorPickerExtrait.CanalSur(300.0), "CanalSur(300) borné");
        Cadre.VerifierEgal((byte)0, ColorPickerExtrait.CanalSur(double.NaN), "CanalSur(NaN)");
        Cadre.VerifierEgal((byte)0, ColorPickerExtrait.CanalSur(double.PositiveInfinity), "CanalSur(+Infini)");
        Cadre.VerifierEgal((byte)0, ColorPickerExtrait.CanalSur(double.NegativeInfinity), "CanalSur(-Infini)");

        // Équivalence avec l'ancien cast sur toutes les valeurs que
        // le Slider 0-255 snap 1 peut produire (entiers 0..255).
        for (int i = 0; i <= 255; i++)
        {
            Cadre.VerifierEgal((byte)i, ColorPickerExtrait.CanalSur(i), $"CanalSur({i}) = ancien cast");
        }
    }

    public static void Test_Lot5B_RayonSurRangeSlider()
    {
        Cadre.VerifierEgal(0.0, RangeSliderExtrait.RayonSur(0.0), "RayonSur(0)");
        Cadre.VerifierEgal(12.0, RangeSliderExtrait.RayonSur(12.0), "RayonSur(12)");
        Cadre.VerifierEgal(1000.0, RangeSliderExtrait.RayonSur(1000.0), "RayonSur(1000) pilule par défaut");
        Cadre.VerifierEgal(0.0, RangeSliderExtrait.RayonSur(-5.0), "RayonSur(-5)");
        Cadre.VerifierEgal(0.0, RangeSliderExtrait.RayonSur(double.NaN), "RayonSur(NaN)");
        Cadre.VerifierEgal(0.0, RangeSliderExtrait.RayonSur(double.PositiveInfinity), "RayonSur(+Infini)");
        Cadre.VerifierEgal(0.0, RangeSliderExtrait.RayonSur(double.NegativeInfinity), "RayonSur(-Infini)");

        // RA5.8 : même garde que SliderCustom, valeur pour valeur.
        var rnd = new Random(52);
        for (int i = 0; i < 2000; i++)
        {
            double v = rnd.Next(4) switch
            {
                0 => (rnd.NextDouble() - 0.5) * 4000,
                1 => double.NaN,
                2 => double.PositiveInfinity,
                _ => -rnd.NextDouble() * 100,
            };
            Cadre.VerifierEgal(SliderExtrait.RayonSur(v), RangeSliderExtrait.RayonSur(v),
                $"RayonSur RangeSlider vs Slider pour {v}");
        }
    }

    public static void Test_Lot5B_DeltaGlissement()
    {
        // Cas fini horizontal : changement / course × plage.
        double? d1 = RangeSliderExtrait.DeltaGlissement(30, 262, 100, false);
        Cadre.Verifier(d1.HasValue, "Delta fini horizontal : null à tort");
        Cadre.VerifierPresque(30.0 / 262 * 100, d1!.Value, 1e-9, "Delta fini horizontal");

        // Vertical : vers le haut (changement négatif) = augmenter.
        double? d2 = RangeSliderExtrait.DeltaGlissement(-30, 262, 100, true);
        Cadre.Verifier(d2.HasValue && d2.Value > 0, $"Delta vertical vers le haut : {d2}, attendu positif");
        Cadre.VerifierPresque(30.0 / 262 * 100, d2!.Value, 1e-9, "Delta vertical vers le haut");

        // Changement nul, plage finie : delta 0 (pas null).
        double? d3 = RangeSliderExtrait.DeltaGlissement(0, 262, 100, false);
        Cadre.Verifier(d3.HasValue && d3.Value == 0.0, $"Delta nul fini : {d3}, attendu 0");

        // Le défaut corrigé : plage infinie × changement nul = NaN -> ignoré.
        Cadre.Verifier(RangeSliderExtrait.DeltaGlissement(0, 262, double.PositiveInfinity, false) == null,
            "Delta 0 × +Infini horizontal : attendu null (avant : NaN posé, saut à la borne)");
        Cadre.Verifier(RangeSliderExtrait.DeltaGlissement(0, 262, double.PositiveInfinity, true) == null,
            "Delta 0 × +Infini vertical : attendu null");
        Cadre.Verifier(RangeSliderExtrait.DeltaGlissement(10, 262, double.NaN, false) == null,
            "Delta plage NaN : attendu null");

        // Delta infini conservé : la coercition borne dans le bon sens.
        double? d4 = RangeSliderExtrait.DeltaGlissement(10, 262, double.PositiveInfinity, false);
        Cadre.Verifier(d4.HasValue && double.IsPositiveInfinity(d4.Value),
            $"Delta +10 plage infinie : {d4}, attendu +Infini");
        double? d5 = RangeSliderExtrait.DeltaGlissement(-10, 262, double.PositiveInfinity, false);
        Cadre.Verifier(d5.HasValue && double.IsNegativeInfinity(d5.Value),
            $"Delta -10 plage infinie : {d5}, attendu -Infini");
        double? d6 = RangeSliderExtrait.DeltaGlissement(-10, 262, double.PositiveInfinity, true);
        Cadre.Verifier(d6.HasValue && double.IsPositiveInfinity(d6.Value),
            $"Delta vertical -10 (vers le haut) plage infinie : {d6}, attendu +Infini");

        // Fuzz fini : identité exacte avec la formule d'origine.
        var rnd = new Random(53);
        for (int i = 0; i < 3000; i++)
        {
            double changement = (rnd.NextDouble() - 0.5) * 600;
            double course = 1 + rnd.NextDouble() * 500;
            double plage = (rnd.NextDouble() - 0.5) * 2e6;
            bool vertical = rnd.Next(2) == 0;
            double attendu = (vertical ? -changement : changement) / course * plage;
            double? obtenu = RangeSliderExtrait.DeltaGlissement(changement, course, plage, vertical);
            Cadre.Verifier(obtenu.HasValue && obtenu.Value == attendu,
                $"Fuzz delta #{i} : attendu {attendu}, obtenu {obtenu}");
        }
    }
}
