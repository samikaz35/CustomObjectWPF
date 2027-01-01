using System;
using System.Diagnostics;
using System.Text;
using CustomObjectWPF.Model;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Audit sécurité 2027-01-01, lot B (DoS entrées hostiles) :
/// formats amplificateurs (F01), pile RTF (F02), Markdown
/// StyledText quadratique + police URI (F05/F06), MinWidth
/// extrême (F07). DragOver (F03) et Markdown quadratique (F04)
/// sont prouvés côté WPF (SEC-53/SEC-54) : l'extraction console
/// MarkdownPublic est un instantané 2026-12-08 périmé par rapport
/// au parseur courant, sa régénération casse 5 tests d'attentes
/// anciennes (titres 4, listes indentées/imbriquées, ***a***,
/// différentiel référence) — à resynchroniser à l'intégration.
/// </summary>
public static class TestsLotBDoS
{
    public static void Test_FormatNumerique()
    {
        Cadre.Verifier(!BornesExtrait.FormatNumeriqueSur("F100000000"),
            "F100000000 refusé (amplificateur)");
        Cadre.Verifier(BornesExtrait.FormatNumeriqueSur("F1000"),
            "F1000 accepté (plafond)");
        Cadre.Verifier(!BornesExtrait.FormatNumeriqueSur("F1001"),
            "F1001 refusé");
        Cadre.Verifier(BornesExtrait.FormatNumeriqueSur("0.00"),
            "0.00 accepté");
        Cadre.Verifier(BornesExtrait.FormatNumeriqueSur("#,##0.00"),
            "#,##0.00 accepté");
        Cadre.Verifier(BornesExtrait.FormatNumeriqueSur(null),
            "null sûr");
        Cadre.Verifier(!BornesExtrait.FormatNumeriqueSur(new string('0', 300)),
            "format personnalisé géant refusé");
        Cadre.VerifierEgal(BornesExtrait.MaxLongueurSortieFormat,
            BornesExtrait.TronquerSortieFormat(new string('x', 100000)).Length,
            "sortie tronquée au plafond");
        Cadre.VerifierEgal("abc", BornesExtrait.TronquerSortieFormat("abc"),
            "sortie courte inchangée");
    }

    public static void Test_FormatComposite()
    {
        Cadre.Verifier(!BornesExtrait.FormatCompositeSur("{0,-100000000}"),
            "{0,-100000000} refusé");
        Cadre.Verifier(!BornesExtrait.FormatCompositeSur("{0:F100000000}"),
            "{0:F100000000} refusé");
        Cadre.Verifier(BornesExtrait.FormatCompositeSur("{0,-10}"),
            "{0,-10} accepté");
        Cadre.Verifier(BornesExtrait.FormatCompositeSur("{0:0.00}"),
            "{0:0.00} accepté");
        Cadre.Verifier(BornesExtrait.FormatCompositeSur("{{0}}"),
            "{{0}} littéral accepté");
        Cadre.Verifier(BornesExtrait.FormatCompositeSur("Total : {0:C2} ({1} items)"),
            "composite légitime accepté");
        // Amplification cumulée : 5 × F1000 dépasse le plafond de sortie.
        Cadre.Verifier(!BornesExtrait.FormatCompositeSur(
            "{0:F1000}{0:F1000}{0:F1000}{0:F1000}{0:F1000}"),
            "amplification cumulée refusée");
        Cadre.Verifier(!BornesExtrait.FormatCompositeSur("{0"),
            "format mal formé refusé (repli brut)");
        Cadre.Verifier(!BornesExtrait.FormatCompositeSur(new string('x', 5000)),
            "format composite géant refusé");
        Cadre.Verifier(BornesExtrait.FormatCompositeSur(null),
            "null sûr");
    }

    public static void Test_LargeurPlafonnee()
    {
        Cadre.VerifierEgal(200.0,
            BornesExtrait.LargeurDesireeFixe(double.NaN, double.NaN, 200.0),
            "MinWidth NaN -> base");
        Cadre.VerifierEgal(200.0,
            BornesExtrait.LargeurDesireeFixe(double.NaN, double.PositiveInfinity, 200.0),
            "MinWidth +infini -> base");
        Cadre.VerifierEgal(BornesExtrait.TailleLayoutMax,
            BornesExtrait.LargeurDesireeFixe(double.NaN, 1e308, 200.0),
            "MinWidth 1e308 plafonné");
        Cadre.VerifierEgal(2000.0,
            BornesExtrait.LargeurDesireeFixe(double.NaN, 2000.0, 200.0),
            "MinWidth 2000 inchangé");
        Cadre.VerifierEgal(200.0,
            BornesExtrait.LargeurDesireeFixe(150.0, 1e308, 200.0),
            "Width posé -> base (le MinWidth natif plafonné borne)");
        Cadre.VerifierEgal(BornesExtrait.TailleLayoutMax,
            LargeurFixeExtrait.TextBoxLargeurDesireeFixe(double.NaN, 1e308, 200.0),
            "copie TextBox plafonnée (factorisée)");
    }

    public static void Test_RtfProfondeur()
    {
        // 1 000 000 d'accolades : refusé par la borne de profondeur,
        // sans pile proportionnelle à l'entrée.
        string profond = @"{\rtf1" + new string('{', 1000000) + new string('}', 1000000) + "}";
        var chrono = Stopwatch.StartNew();
        bool ok = PastePolicy.RtfImagesDansPlafond(profond);
        chrono.Stop();
        Cadre.Verifier(!ok, "RTF profondeur 1M refusé");
        Cadre.Verifier(chrono.ElapsedMilliseconds < 5000,
            $"RTF profond borné ({chrono.ElapsedMilliseconds} ms)");

        // Groupes peu profonds répétés : acceptés, recyclage borné.
        var sb = new StringBuilder(@"{\rtf1\ansi ");
        for (int i = 0; i < 200000; i++) sb.Append(@"{\b x}");
        sb.Append('}');
        Cadre.Verifier(PastePolicy.RtfImagesDansPlafond(sb.ToString()),
            "200k groupes peu profonds acceptés");

        // Estimateur sur RTF profond : échec fermé (plafond + 1).
        var (reel, _) = PastePolicy.EstimerTexteRtfBornes(profond, 1000);
        Cadre.Verifier(reel > 1000, "estimateur RTF profond échec fermé");

        // Estimateur XAML profond : échec fermé.
        var xaml = new StringBuilder("<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">");
        for (int i = 0; i < 5000; i++) xaml.Append("<Paragraph>");
        for (int i = 0; i < 5000; i++) xaml.Append("</Paragraph>");
        xaml.Append("</Section>");
        var (_, estimeXaml) = PastePolicy.EstimerTexteXamlBornes(xaml.ToString(), 10000000);
        Cadre.Verifier(estimeXaml == long.MaxValue,
            "estimateur XAML profond échec fermé");
    }

    public static void Test_StyledTextLineaireEtPolice()
    {
        // Fusion de runs adjacents : linéaire, forme canonique.
        var sb = new StringBuilder();
        for (int i = 0; i < 100000; i++) sb.Append("[font=Consolas]a[/font]");
        var chrono = Stopwatch.StartNew();
        var doc = StyledTextParser.Parse(sb.ToString());
        chrono.Stop();
        Cadre.Verifier(chrono.ElapsedMilliseconds < 5000,
            $"StyledText 100k runs borné ({chrono.ElapsedMilliseconds} ms)");
        string texte = TextePlat(doc);
        Cadre.VerifierEgal(100000, texte.Length, "texte fusionné complet");

        // Police URI : refusée, texte conservé, aucun run http.
        var docUri = StyledTextParser.Parse(
            "[font=http://127.0.0.1:9/police.ttf#X]texte[/font]");
        Cadre.Verifier(!ContientPolice(docUri, "http"),
            "police URI refusée");
        Cadre.Verifier(TextePlat(docUri).Contains("texte"),
            "texte conservé malgré police refusée");

        // Police légitime acceptée.
        var docOk = StyledTextParser.Parse("[font=Consolas]code[/font]");
        Cadre.Verifier(ContientPolice(docOk, "Consolas"),
            "police légitime acceptée");

        // Validation pure.
        Cadre.Verifier(StyledTextParser.NomPoliceSur("Consolas"), "Consolas sûr");
        Cadre.Verifier(StyledTextParser.NomPoliceSur("Arial, Consolas"), "liste sûre");
        Cadre.Verifier(!StyledTextParser.NomPoliceSur("http://x/y.ttf#Z"), "http refusé");
        Cadre.Verifier(!StyledTextParser.NomPoliceSur("pack://application:,,,/x.ttf#Z"), "pack refusé");
        Cadre.Verifier(!StyledTextParser.NomPoliceSur(@"C:\polices\x.ttf"), "chemin refusé");
        Cadre.Verifier(!StyledTextParser.NomPoliceSur(""), "vide refusé");
        Cadre.Verifier(!StyledTextParser.NomPoliceSur(new string('a', 300)), "géant refusé");
    }

    private static string TextePlat(StyledDocument doc)
    {
        var sb = new StringBuilder();
        foreach (var bloc in doc.Blocs)
        {
            if (bloc is StyledParagraphe p)
                foreach (var inline in p.Inlines)
                    if (inline is StyledRun r) sb.Append(r.Texte);
        }
        return sb.ToString();
    }

    private static bool ContientPolice(StyledDocument doc, string fragment)
    {
        foreach (var bloc in doc.Blocs)
        {
            if (bloc is StyledParagraphe p)
                foreach (var inline in p.Inlines)
                    if (inline is StyledRun r && r.Style.Police != null &&
                        r.Style.Police.Contains(fragment))
                        return true;
        }
        return false;
    }
}
