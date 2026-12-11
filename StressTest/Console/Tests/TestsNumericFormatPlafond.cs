using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// NumericUpDownCustom.Format — plafond de 256 caractères en
/// coercition (v59, lot 2C) : les formats légitimes sont
/// inchangés, un format géant est tronqué en valeur effective et
/// une troncature qui casse le format retombe sur le nombre brut.
/// </summary>
public static class TestsNumericFormatPlafond
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public static void Test_Numeric_PlafonnerFormat()
    {
        Cadre.VerifierEgal(null, NumericExtrait.PlafonnerFormat(null), "null -> null");
        Cadre.VerifierEgal("", NumericExtrait.PlafonnerFormat(""), "Vide -> vide");
        Cadre.VerifierEgal("0.00", NumericExtrait.PlafonnerFormat("0.00"), "Format légitime inchangé");
        string exact = new string('0', 256);
        Cadre.VerifierEgal(exact, NumericExtrait.PlafonnerFormat(exact), "256 caractères : inchangé (frontière)");
        string tronque = NumericExtrait.PlafonnerFormat(new string('0', 257))!;
        Cadre.VerifierEgal(256, tronque.Length, "257 caractères : tronqué à 256");
        Cadre.VerifierEgal(exact, tronque, "La troncature garde le début du format");
        Cadre.VerifierEgal(256, NumericExtrait.PlafonnerFormat(new string('x', 10000))!.Length,
            "10000 caractères : tronqué à 256");
    }

    public static void Test_Numeric_FormatGeantBorne()
    {
        string geant = NumericExtrait.Formater(1.5, new string('0', 300), Fr);
        string attendu = NumericExtrait.Formater(1.5, new string('0', 256), Fr);
        Cadre.VerifierEgal(attendu, geant,
            "Format de 300 zéros : même affichage qu'avec 256 (troncature effective)");
        Cadre.Verifier(geant.Length < 300, $"Affichage borné : {geant.Length} caractères");

        Cadre.VerifierEgal("9,99", NumericExtrait.Formater(9.99, "0.00", Fr),
            "Format légitime 0.00 inchangé par le plafond");
        string litteral = "0'" + new string('x', 250) + "'";
        Cadre.VerifierEgal(253, litteral.Length, "Littéral de test : 253 caractères (sous le plafond)");
        Cadre.Verifier(NumericExtrait.Formater(7, litteral, Fr).Contains(new string('x', 250)),
            "Format légitime long (253 caractères) : littéral conservé en entier");

        // Littéral coupé par la troncature : guillemet non fermé.
        // VAL-03 (journal 2026-12-04) : FormatValide rejette un
        // format au guillemet non fermé et retombe sur le nombre
        // brut (avant : .NET émettait le littéral tronqué tel
        // quel, 255 'a'). Affichage borné, aucun crash, et plus
        // de texte parasite issu d'un format cassé.
        string coupe = NumericExtrait.Formater(1.5, "'" + new string('a', 300), Fr);
        Cadre.VerifierEgal(1.5.ToString(Fr), coupe,
            "Littéral coupé à 256 : guillemet non fermé -> repli nombre brut (VAL-03)");
        Cadre.VerifierEgal(1.5.ToString(Fr), NumericExtrait.Formater(1.5, "x", Fr),
            "Format invalide « x » : repli sur le nombre brut (v57, C5)");
    }
}
