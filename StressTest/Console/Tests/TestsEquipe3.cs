using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Équipe 3 (2026-12-06) : familles non balayées — chiffres
/// natifs (ar-EG/fa-IR rejetés par les parseurs .NET),
/// comparaisons culture (parité TextSearch tr-TR), sonde DIB
/// (hauteur int.MinValue), écart popup en DIP (changement
/// d'échelle DPI). Chaque test échoue sur l'ancien code.
/// </summary>
public static class TestsEquipe3
{
    public static void Test_ChiffresArabesNormalises()
    {
        var ar = new CultureInfo("ar-EG");
        Cadre.VerifierEgal("1234.5",
            BornesExtrait.NormaliserChiffresNatifs("١٢٣٤.٥", ar).Replace("٫", "."),
            "ar-EG : chiffres arabo-indiens normalisés");
        Cadre.Verifier(double.TryParse(
            BornesExtrait.NormaliserChiffresNatifs("١٢٣٤٫٥", ar),
            NumberStyles.Float | NumberStyles.AllowThousands, ar, out double v)
            && v == 1234.5,
            "ar-EG : le nombre normalisé se parse dans sa culture");
    }

    public static void Test_ChiffresPersansNormalises()
    {
        var fa = new CultureInfo("fa-IR");
        Cadre.Verifier(double.TryParse(
            BornesExtrait.NormaliserChiffresNatifs("۱۲۳۴٫۵", fa),
            NumberStyles.Float | NumberStyles.AllowThousands, fa, out double v)
            && v == 1234.5,
            "fa-IR : chiffres persans normalisés puis parsés");
    }

    public static void Test_ChiffresAsciiInchanges()
    {
        var fr = new CultureInfo("fr-CA");
        string source = "1 234,5";
        Cadre.Verifier(ReferenceEquals(source,
            BornesExtrait.NormaliserChiffresNatifs(source, fr)),
            "ASCII : chaîne rendue telle quelle (aucune allocation)");
        Cadre.VerifierEgal("", BornesExtrait.NormaliserChiffresNatifs(null, fr),
            "null -> vide");
    }

    public static void Test_DateArabeNormalisee()
    {
        var ar = new CultureInfo("ar-EG");
        string normalisee = BornesExtrait.NormaliserChiffresNatifs("١٥/٠٦/٢٠٢٥", ar);
        Cadre.Verifier(DateTime.TryParseExact(normalisee, "dd/MM/yyyy",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)
            && d == new DateTime(2025, 6, 15),
            "ar-EG : date en chiffres arabes analysée après normalisation");
    }

    public static void Test_EgaliteCultureTurque()
    {
        var tr = new CultureInfo("tr-TR");
        Cadre.Verifier(BornesExtrait.EgauxCulture("I", "ı", tr),
            "tr-TR : I == ı (OrdinalIgnoreCase refusait)");
        Cadre.Verifier(!BornesExtrait.EgauxCulture("I", "ı", CultureInfo.InvariantCulture),
            "invariant : I != ı");
        Cadre.Verifier(BornesExtrait.EgauxCulture("Pomme", "pomme", tr),
            "casse simple toujours égale");
    }

    public static void Test_ContientCultureTurque()
    {
        var tr = new CultureInfo("tr-TR");
        Cadre.Verifier(BornesExtrait.ContientCulture("ıspanak", "I", tr),
            "tr-TR : « I » trouve « ıspanak »");
        Cadre.Verifier(BornesExtrait.CommenceParCulture("İstanbul", "i", tr),
            "tr-TR : « i » préfixe « İstanbul »");
        Cadre.Verifier(!BornesExtrait.ContientCulture("pomme", "xyz", tr),
            "aucun faux positif");
    }

    public static void Test_CorrespondCultureTurque()
    {
        CultureInfo avant = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
            Cadre.Verifier(SuggestionFilterHelper.Correspond(
                "ıspanak", "I", AutoCompleteFilterMode.Contains),
                "filtre tr-TR : I correspond à ıspanak");
            Cadre.Verifier(SuggestionFilterHelper.Correspond(
                "İstanbul", "i", AutoCompleteFilterMode.StartsWith),
                "filtre tr-TR : i préfixe İstanbul");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = avant;
        }
    }

    public static void Test_ProlongementMarqueCombinanteRefuse()
    {
        Cadre.Verifier(SuggestionFilterHelper.EstProlongement("po", "P"),
            "prolongement ordinaire");
        Cadre.Verifier(!SuggestionFilterHelper.EstProlongement("é", "e"),
            "marque combinante : pas un prolongement (équivalence canonique culture)");
        Cadre.Verifier(!SuggestionFilterHelper.EstProlongement("e", "é"),
            "marque combinante dans l'ancien : pas un prolongement");
    }

    public static void Test_DibHauteurIntMinValue()
    {
        // BITMAPINFOHEADER 40, largeur 10, hauteur int.MinValue
        // (top-down hostile) : l'ancien Math.Abs(int) levait
        // OverflowException ; la sonde rend les pixels en long.
        byte[] dib = new byte[40];
        BitConverter.TryWriteBytes(dib.AsSpan(0), 40);
        BitConverter.TryWriteBytes(dib.AsSpan(4), 10);
        BitConverter.TryWriteBytes(dib.AsSpan(8), int.MinValue);
        Cadre.VerifierEgal(10L * 2147483648L, BornesExtrait.DimensionsDibPx(dib),
            "hauteur int.MinValue : pixels calculés sans lever");
    }

    public static void Test_DibCasLimites()
    {
        byte[] core = new byte[12];
        BitConverter.TryWriteBytes(core.AsSpan(0), 12);
        BitConverter.TryWriteBytes(core.AsSpan(4), (ushort)3);
        BitConverter.TryWriteBytes(core.AsSpan(6), (ushort)2);
        Cadre.VerifierEgal(6L, BornesExtrait.DimensionsDibPx(core),
            "BITMAPCOREHEADER 3x2");
        Cadre.VerifierEgal(-1L, BornesExtrait.DimensionsDibPx(new byte[4]),
            "trop court : -1");
        byte[] zero = new byte[40];
        BitConverter.TryWriteBytes(zero.AsSpan(0), 40);
        Cadre.VerifierEgal(-1L, BornesExtrait.DimensionsDibPx(zero),
            "0x0 : -1 (refusé par la politique)");
        byte[] topDown = new byte[40];
        BitConverter.TryWriteBytes(topDown.AsSpan(0), 40);
        BitConverter.TryWriteBytes(topDown.AsSpan(4), 4);
        BitConverter.TryWriteBytes(topDown.AsSpan(8), -3);
        Cadre.VerifierEgal(12L, BornesExtrait.DimensionsDibPx(topDown),
            "top-down -3 : 4x3");
    }

    public static void Test_EcartPopupDpi()
    {
        // Capture à 100 % : écart physique 34 px (champ 32 + 2).
        double dip = BornesExtrait.EcartDip(34, 1.0);
        Cadre.VerifierEgal(34.0, dip, "100 % : 34 px = 34 DIP");
        // Fenêtre déplacée vers un écran 200 % : l'attendu
        // physique doit doubler (68), pas rester 34.
        Cadre.VerifierEgal(1068.0, BornesExtrait.AttenduPopupPx(1000, dip, 2.0),
            "200 % : attendu = propriétaire + 68 px");
        Cadre.VerifierEgal(1051.0, BornesExtrait.AttenduPopupPx(1000, dip, 1.5),
            "150 % : attendu = propriétaire + 51 px");
        // Échelle illisible : repli 1, jamais NaN.
        Cadre.VerifierEgal(34.0, BornesExtrait.EcartDip(34, double.NaN),
            "échelle NaN : repli 1");
        Cadre.VerifierEgal(1034.0, BornesExtrait.AttenduPopupPx(1000, dip, 0),
            "échelle 0 : repli 1");
    }
}
