using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Fuzz ciblé (re-vérification adverse 2026-12-06, équipe 4) :
/// filets hors ligne des gardes géométriques visées par le fuzz
/// de poses (scénarios FUZZ-01..05 du harnais Windows). L'invariant
/// central : la somme de deux côtés assainis reste FINIE — avant
/// correctif, CoteSur(1e308) + CoteSur(1e308) donnait +Infini,
/// que UIElement.Measure rejette (InvalidOperationException,
/// sources WPF UIElement.cs:671). Graines fixes journalisées
/// dans les messages d'échec (reproductible).
/// </summary>
public static class TestsFuzz
{
    private const int Graine = 20261206;

    public static void Test_Fuzz_CoteSur_PlafondEtSommesFinies()
    {
        Cadre.VerifierEgal(10000.0, FuzzExtrait.CoteSur(1e308),
            "CoteSur(1e308) -> plafond 10000 (avant : 1e308, somme des deux côtés = +Infini)");
        Cadre.VerifierEgal(10000.0, FuzzExtrait.CoteSur(double.MaxValue),
            "CoteSur(MaxValue) -> plafond 10000");
        Cadre.VerifierEgal(0.0, FuzzExtrait.CoteSur(double.NaN), "CoteSur(NaN) -> 0");
        Cadre.VerifierEgal(0.0, FuzzExtrait.CoteSur(double.PositiveInfinity), "CoteSur(+Infini) -> 0");
        Cadre.VerifierEgal(0.0, FuzzExtrait.CoteSur(-5), "CoteSur(-5) -> 0");
        Cadre.VerifierEgal(12.5, FuzzExtrait.CoteSur(12.5), "CoteSur(12.5) inchangé");
        Cadre.Verifier(double.IsFinite(FuzzExtrait.CoteSur(1e308) + FuzzExtrait.CoteSur(1e308)),
            "CoteSur(1e308) x2 : somme finie (le débordement Measure)");
        int i = 0;
        foreach (double v in Cadre.FuzzDoubles(Graine, 4000))
        {
            double c = FuzzExtrait.CoteSur(v);
            Cadre.Verifier(double.IsFinite(c) && c >= 0 && c <= 10000,
                $"CoteSur({v}) -> {c} (graine {Graine}, index {i}) : [0, 10000] fini attendu");
            i++;
        }
    }

    public static void Test_Fuzz_ComposanteMarge_PlafondEtSommesFinies()
    {
        Cadre.VerifierEgal(1000000.0, DividerExtrait.ComposanteMarge(1e308),
            "ComposanteMarge(1e308) -> plafond 1e6 (avant : 1e308, DesiredSize +Infini rejeté)");
        Cadre.VerifierEgal(-1000000.0, DividerExtrait.ComposanteMarge(-1e308),
            "ComposanteMarge(-1e308) -> -1e6");
        Cadre.VerifierEgal(8.0, DividerExtrait.ComposanteMarge(double.NaN), "ComposanteMarge(NaN) -> 8");
        Cadre.VerifierEgal(-4.0, DividerExtrait.ComposanteMarge(-4), "ComposanteMarge(-4) respectée");
        Cadre.Verifier(double.IsFinite(
                DividerExtrait.ComposanteMarge(1e308) + DividerExtrait.ComposanteMarge(1e308)),
            "ComposanteMarge(1e308) x2 : somme finie");
        int i = 0;
        foreach (double v in Cadre.FuzzDoubles(Graine + 1, 4000))
        {
            double c = DividerExtrait.ComposanteMarge(v);
            Cadre.Verifier(double.IsFinite(c) && c >= -1000000 && c <= 1000000,
                $"ComposanteMarge({v}) -> {c} (graine {Graine + 1}, index {i}) : ±1e6 fini attendu");
            i++;
        }
    }

    public static void Test_Fuzz_RayonSur_PlafondCentral()
    {
        Cadre.VerifierEgal(100000.0, FuzzExtrait.RayonSur(1e308), "RayonSur(1e308) -> TailleLayoutMax");
        Cadre.VerifierEgal(0.0, FuzzExtrait.RayonSur(double.NaN), "RayonSur(NaN) -> 0");
        Cadre.VerifierEgal(0.0, FuzzExtrait.RayonSur(-3), "RayonSur(-3) -> 0");
        Cadre.VerifierEgal(10.0, FuzzExtrait.RayonSur(10), "RayonSur(10) inchangé");
        int i = 0;
        foreach (double v in Cadre.FuzzDoubles(Graine + 2, 4000))
        {
            double r = FuzzExtrait.RayonSur(v);
            Cadre.Verifier(double.IsFinite(r) && r >= 0 && r <= 100000,
                $"RayonSur({v}) -> {r} (graine {Graine + 2}, index {i}) : [0, 100000] fini attendu");
            i++;
        }
    }

    public static void Test_Fuzz_MargeFinieEtTailleLayout_SommesFinies()
    {
        int i = 0;
        foreach (double v in Cadre.FuzzDoubles(Graine + 3, 4000))
        {
            double m = BornesExtrait.MargeFinie(v);
            double t = BornesExtrait.TailleLayout(v, 18.0);
            Cadre.Verifier(double.IsFinite(m) && Math.Abs(m) <= 1000000,
                $"MargeFinie({v}) -> {m} (graine {Graine + 3}, index {i})");
            Cadre.Verifier(double.IsFinite(t) && t >= 0 && t <= 100000,
                $"TailleLayout({v}) -> {t} (graine {Graine + 3}, index {i})");
            Cadre.Verifier(double.IsFinite(m + m) && double.IsFinite(t + t) && double.IsFinite(m + t),
                $"Sommes MargeFinie/TailleLayout({v}) finies (index {i})");
            i++;
        }
    }

    public static void Test_Fuzz_DimensionsDibPx_EnTetesHostiles()
    {
        static byte[] Dib40(int largeur, int hauteur)
        {
            byte[] b = new byte[40];
            BitConverter.TryWriteBytes(b.AsSpan(0), 40);
            BitConverter.TryWriteBytes(b.AsSpan(4), largeur);
            BitConverter.TryWriteBytes(b.AsSpan(8), hauteur);
            return b;
        }
        // Hauteur int.MinValue : l'ancien Math.Abs(int) levait
        // OverflowException ; l'arithmétique long donne la surface.
        Cadre.VerifierEgal(100L * 2147483648L, FuzzExtrait.DimensionsDibPx(Dib40(100, int.MinValue)),
            "DIB 100 x int.MinValue -> 100 x 2^31 (pas d'OverflowException)");
        Cadre.VerifierEgal(200L, FuzzExtrait.DimensionsDibPx(Dib40(10, -20)),
            "DIB top-down 10 x -20 -> 200");
        Cadre.VerifierEgal(-1L, FuzzExtrait.DimensionsDibPx(Dib40(-5, 20)), "DIB largeur négative -> -1");
        Cadre.VerifierEgal(-1L, FuzzExtrait.DimensionsDibPx(Dib40(10, 0)), "DIB hauteur 0 -> -1");
        Cadre.VerifierEgal(-1L, FuzzExtrait.DimensionsDibPx(new byte[5]), "DIB tronqué -> -1");
        Cadre.VerifierEgal(-1L, FuzzExtrait.DimensionsDibPx(Array.Empty<byte>()), "DIB vide -> -1");
        byte[] core = new byte[12];
        BitConverter.TryWriteBytes(core.AsSpan(0), 12);
        core[4] = 10; core[6] = 20;
        Cadre.VerifierEgal(200L, FuzzExtrait.DimensionsDibPx(core), "BITMAPCOREHEADER 10 x 20 -> 200");
        // Fuzz d'octets seedé : jamais de throw, résultat -1 ou > 0.
        var rnd = new Random(Graine + 4);
        for (int k = 0; k < 4000; k++)
        {
            byte[] b = new byte[rnd.Next(0, 64)];
            rnd.NextBytes(b);
            long px = FuzzExtrait.DimensionsDibPx(b);
            Cadre.Verifier(px == -1 || px > 0,
                $"DimensionsDibPx fuzz (graine {Graine + 4}, index {k}) -> {px} : -1 ou > 0 attendu");
        }
    }

    public static void Test_Fuzz_CheminValide_Bornes()
    {
        Cadre.Verifier(BornesExtrait.CheminValide(null), "CheminValide(null) = vrai (élément lui-même)");
        Cadre.Verifier(BornesExtrait.CheminValide(""), "CheminValide(\"\") = vrai");
        Cadre.Verifier(BornesExtrait.CheminValide("."), "CheminValide(\".\") = vrai");
        Cadre.Verifier(BornesExtrait.CheminValide("Nom.Sous"), "CheminValide(\"Nom.Sous\") = vrai");
        Cadre.Verifier(!BornesExtrait.CheminValide(new string('a', 513)), "Chemin 513 caractères -> invalide");
        Cadre.Verifier(!BornesExtrait.CheminValide(string.Join(".", Enumerable.Repeat("a", 33))),
            "Chemin 33 segments -> invalide");
        Cadre.Verifier(BornesExtrait.CheminValide(string.Join(".", Enumerable.Repeat("a", 32))),
            "Chemin 32 segments -> valide");
        int i = 0;
        foreach (string s in Cadre.FuzzChaines(Graine + 5, 2000, 600, "ab.[]\""))
        {
            bool valide = BornesExtrait.CheminValide(s);
            int segments = 1 + s.Count(c => c == '.');
            Cadre.Verifier(!valide || (s.Length <= 512 && segments <= 32),
                $"CheminValide fuzz (graine {Graine + 5}, index {i}) : valide implique bornes respectées");
            i++;
        }
    }

    public static void Test_Fuzz_NormaliserChiffresNatifs_EtCommit()
    {
        Cadre.VerifierEgal("1234", BornesExtrait.NormaliserChiffresNatifs("١٢٣٤", CultureInfo.InvariantCulture),
            "Chiffres arabo-indiens -> ASCII");
        Cadre.VerifierEgal("123", BornesExtrait.NormaliserChiffresNatifs("۱۲۳", CultureInfo.InvariantCulture),
            "Chiffres persans étendus -> ASCII");
        Cadre.VerifierEgal("", BornesExtrait.NormaliserChiffresNatifs(null, CultureInfo.InvariantCulture),
            "null -> chaîne vide");
        Cadre.VerifierEgal("abc", BornesExtrait.NormaliserChiffresNatifs("abc", CultureInfo.InvariantCulture),
            "Sans chiffre natif : inchangé");
        Cadre.Verifier(NumericExtrait.EssayerCommit("١٢٣", CultureInfo.InvariantCulture, out double v) && v == 123,
            "Commit « ١٢٣ » -> 123 (normalisation avant parse)");
        Cadre.Verifier(!NumericExtrait.EssayerCommit("1e999", CultureInfo.InvariantCulture, out _),
            "Commit « 1e999 » refusé (non fini)");
        int i = 0;
        foreach (string s in Cadre.FuzzChaines(Graine + 6, 2000, 30, "0123456789.,eE+-١٢٣۴۵"))
        {
            string n = BornesExtrait.NormaliserChiffresNatifs(s, CultureInfo.InvariantCulture);
            Cadre.Verifier(n.Length == s.Length && BornesExtrait.NormaliserChiffresNatifs(n, CultureInfo.InvariantCulture) == n,
                $"NormaliserChiffresNatifs fuzz (graine {Graine + 6}, index {i}) : longueur stable et idempotent");
            bool ok = NumericExtrait.EssayerCommit(s, CultureInfo.InvariantCulture, out double parsed);
            Cadre.Verifier(!ok || double.IsFinite(parsed),
                $"EssayerCommit fuzz (graine {Graine + 6}, index {i}, « {s} ») : succès implique fini");
            i++;
        }
    }
}
