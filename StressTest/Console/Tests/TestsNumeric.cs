using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// NumericUpDownCustom : Clamp (coercition), CommitText (parse
/// NumberStyles.Float + refus des non-finis), format d'affichage,
/// pas Increment.
/// </summary>
public static class TestsNumeric
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");
    private static string N(double v) => v.ToString("R", CultureInfo.InvariantCulture);

    public static void Test_Numeric_ClampFuzz()
    {
        var rnd = new Random(31);
        foreach (double v in Cadre.FuzzDoubles(31, 10000))
        {
            double min = (rnd.NextDouble() - 0.5) * 200;
            double max = min + rnd.NextDouble() * 200;
            double r = NumericExtrait.Clamp(v, min, max);
            Cadre.Verifier(!double.IsNaN(r) && r >= min && r <= max,
                $"Clamp({N(v)}, [{N(min)},{N(max)}]) : attendu dans les bornes, obtenu {N(r)}");
        }
        Cadre.VerifierEgal(0.0, NumericExtrait.Clamp(double.NaN, 0, 100), "Clamp(NaN, [0,100]) -> 0");
        Cadre.VerifierEgal(10.0, NumericExtrait.Clamp(double.NaN, 10, 20), "Clamp(NaN, [10,20]) -> borne proche 10");
        Cadre.VerifierEgal(50.0, NumericExtrait.Clamp(50, 100, 0),
            "Bornes inversées [100,0] : valeur inchangée (documenté : la librairie ne corrige pas les bornes)");
        Cadre.VerifierEgal(0.0, NumericExtrait.Clamp(double.NaN, 100, 0), "NaN bornes inversées -> 0");
        Cadre.VerifierEgal(100.0, NumericExtrait.Clamp(double.PositiveInfinity, 0, 100), "Clamp(+Infini) -> Maximum");
    }

    public static void Test_Numeric_CommitCultures()
    {
        Cadre.Verifier(NumericExtrait.EssayerCommit("9,99", Fr, out double v1) && v1 == 9.99,
            $"Commit fr-FR \"9,99\" : attendu 9.99, obtenu {(v1 == 0 ? "refusé" : N(v1))}");
        Cadre.Verifier(NumericExtrait.EssayerCommit("9.99", En, out double v2) && v2 == 9.99,
            "Commit en-US \"9.99\" : attendu 9.99");
        Cadre.Verifier(!NumericExtrait.EssayerCommit("9.99", Fr, out _),
            "Commit fr-FR \"9.99\" : attendu refusé (séparateur décimal = virgule)");
        // v57 (C17) : AllowThousands est ajouté au parse. En en-US,
        // la virgule est le séparateur de milliers : « 9,99 » se lit
        // donc 999 (conséquence assumée du correctif — avant, les
        // milliers étaient refusés partout). Assertion mise à jour
        // pour décrire le comportement décidé, pas pour affaiblir.
        Cadre.Verifier(NumericExtrait.EssayerCommit("9,99", En, out double v999) && v999 == 999,
            $"Commit en-US \"9,99\" : attendu 999 (virgule = milliers, v57 C17), obtenu {(v999 == 0 ? "refusé" : N(v999))}");
        Cadre.Verifier(NumericExtrait.EssayerCommit("1e3", Fr, out double v3) && v3 == 1000,
            "Commit \"1e3\" : attendu 1000 (NumberStyles.Float inclut l'exposant)");
        Cadre.Verifier(NumericExtrait.EssayerCommit(" 42 ", Fr, out double v4) && v4 == 42,
            "Commit \" 42 \" : espaces tolérés");
        Cadre.Verifier(NumericExtrait.EssayerCommit("+7", En, out double v5) && v5 == 7,
            "Commit \"+7\" : attendu 7");
    }

    public static void Test_Numeric_CommitRefuseNaNEtInfinis()
    {
        foreach (string s in new[] { "NaN", "∞", "Infinity", "-Infinity", "", "abc", "12a", "1e999999" })
        {
            Cadre.Verifier(!NumericExtrait.EssayerCommit(s, Fr, out _),
                $"Commit fr-FR \"{s}\" : attendu refusé (non fini ou non numérique)");
            Cadre.Verifier(!NumericExtrait.EssayerCommit(s, En, out _),
                $"Commit en-US \"{s}\" : attendu refusé");
        }
    }

    public static void Test_Numeric_CommitMilliersAcceptes()
    {
        bool okEn = NumericExtrait.EssayerCommit("1,000", En, out double vEn);
        bool okFr = NumericExtrait.EssayerCommit("1\u202F000", Fr, out double vFr);
        Cadre.Verifier(okEn && vEn == 1000 && okFr && vFr == 1000,
            $"Séparateurs de milliers : en-US \"1,000\" attendu 1000, obtenu {(okEn ? N(vEn) : "refusé")} ; " +
            $"fr-FR \"1\\u202F000\" attendu 1000, obtenu {(okFr ? N(vFr) : "refusé")} " +
            "(v57, C17 : AllowThousands ajouté au parse)");
        Cadre.Verifier(NumericExtrait.EssayerCommit("1\u202F000\u202F000", Fr, out double vFr2) && vFr2 == 1000000,
            "Milliers fr-FR répétés (espaces fines) -> 1000000");
        Cadre.Verifier(NumericExtrait.EssayerCommit("1,234.5", En, out double vEn2) && vEn2 == 1234.5,
            "Milliers + décimale en-US « 1,234.5 » -> 1234.5");
    }

    public static void Test_Numeric_FormatAllerRetour()
    {
        Cadre.VerifierEgal("9,99", NumericExtrait.Formater(9.99, "0.00", Fr), "Formater 9.99 fr-FR 0.00");
        Cadre.Verifier(NumericExtrait.EssayerCommit(
                NumericExtrait.Formater(9.99, "0.00", Fr), Fr, out double v) && v == 9.99,
            "Aller-retour format 0.00 fr-FR : 9.99 -> \"9,99\" -> 9.99");
        Cadre.VerifierEgal("10,00", NumericExtrait.Formater(9.999, "0.00", Fr),
            "Formater 9.999 -> \"10,00\" (arrondi d'affichage)");
        Cadre.VerifierEgal("42", NumericExtrait.Formater(42, null, Fr), "Format null : nombre brut");
        string prix = NumericExtrait.Formater(9.99, "C2", Fr);
        Cadre.Verifier(!NumericExtrait.EssayerCommit(prix, Fr, out _),
            $"Format C2 \"{prix}\" : le commit refuse le texte formaté (documenté : on tape le nombre brut)");
    }

    public static void Test_Numeric_FormatInvalidePlante()
    {
        string obtenu;
        try
        {
            obtenu = "\"" + NumericExtrait.Formater(1.5, "x", Fr) + "\"";
        }
        catch (FormatException)
        {
            obtenu = "FormatException";
        }
        Cadre.Verifier(obtenu != "FormatException",
            $"Formater(1.5, Format=\"x\") : attendu un repli sans exception (comme TimePicker.SyncText), obtenu {obtenu}");
    }

    public static void Test_Numeric_Increment()
    {
        Cadre.VerifierEgal(100.0, NumericExtrait.Incrementer(99.5, 1, 0, 100), "99.5 + 1 borné à 100");
        Cadre.VerifierEgal(0.0, NumericExtrait.Incrementer(0, -1, 0, 100), "0 - 1 borné à 0");
        Cadre.VerifierEgal(0.0, NumericExtrait.Incrementer(50, double.NaN, 0, 100),
            "50 + Increment NaN -> 0 (Clamp ramène NaN à 0 borné, choix documenté dans le code)");
        Cadre.VerifierEgal(100.0, NumericExtrait.Incrementer(50, double.PositiveInfinity, 0, 100),
            "50 + Increment +Infini -> 100");
        double x = 0;
        for (int i = 0; i < 3; i++) x = NumericExtrait.Incrementer(x, 0.1, 0, 100);
        Cadre.VerifierPresque(0.3, x, 1e-9, "3 pas de 0.1 depuis 0");
        Cadre.VerifierEgal("0,30", NumericExtrait.Formater(x, "0.00", Fr),
            "Affichage 0.00 après 3 pas de 0.1 (l'erreur binaire est masquée par le format)");
    }

    public static void Test_Numeric_CommitTexteGeant()
    {
        string geant = new string('9', 100000);
        var (ok, duree) = Cadre.Chronometrer(() => NumericExtrait.EssayerCommit(geant, Fr, out _));
        Cadre.Verifier(!ok, "Commit de 100000 chiffres '9' : attendu refusé (dépassement -> non fini)");
        Cadre.Verifier(duree < 2000, $"Commit de 100000 chiffres : attendu < 2000 ms, obtenu {duree} ms");
    }
}
