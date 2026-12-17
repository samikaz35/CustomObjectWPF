using CustomObjectWPF.Model;

namespace StressConsole.Tests;

/// <summary>
/// Tableau dans StyledText (rapport v0.1.84 : « tableau pas
/// sorti en Markdown ») : le sérialiseur émet le tableau en
/// GFM, styles des cellules en balises StyledText, et le
/// parseur le relit comme tableau — aller-retour stable.
/// Fichiers purs liés au projet console (aucun WPF).
/// </summary>
public static class TestsStyledTextTableau
{
    private static StyledDocument ModeleTableau()
    {
        var tableau = new StyledTableau
        {
            Alignements =
            {
                StyledAlignement.Gauche,
                StyledAlignement.Centre,
                StyledAlignement.Droite,
            },
            Entete =
            {
                new() { new StyledRun("nom", new StyledStyle()) },
                new() { new StyledRun("prix", new StyledStyle()) },
                new() { new StyledRun("note", new StyledStyle()) },
            },
            Rangees =
            {
                new()
                {
                    new() { new StyledRun("chat", new StyledStyle { Gras = true }) },
                    new() { new StyledRun("10", new StyledStyle()) },
                    new()
                    {
                        new StyledRun("site", new StyledStyle
                        {
                            Lien = "https://exemple.com",
                        }),
                    },
                },
                new()
                {
                    new() { new StyledRun("chien | loup", new StyledStyle()) },
                    new() { new StyledRun("a|b", new StyledStyle { Code = true }) },
                    new() { new StyledRun("9", new StyledStyle { Taille = 20 }) },
                },
            },
        };
        var doc = new StyledDocument();
        doc.Blocs.Add(tableau);
        return doc;
    }

    public static void Test_StyledText_TableauGfmAllerRetour()
    {
        string styled = StyledTextSerializer.Serialize(ModeleTableau());
        Cadre.VerifierEgal(
            "| nom | prix | note |\n" +
            "| --- | :---: | ---: |\n" +
            "| [bold]chat[/bold] | 10 | [link=https://exemple.com]site[/link] |\n" +
            "| chien \\| loup | [code]a\\|b[/code] | [size=20]9[/size] |",
            styled, "StyledText : tableau sorti en Markdown GFM");

        StyledDocument relu = StyledTextParser.Parse(styled);
        Cadre.Verifier(relu.Blocs.Count == 1 && relu.Blocs[0] is StyledTableau,
            "StyledText GFM relu comme tableau, pas comme paragraphe de pipes");
        Cadre.VerifierEgal(styled, StyledTextSerializer.Serialize(relu),
            "aller-retour StyledText tableau stable");

        var tableau = (StyledTableau)relu.Blocs[0];
        Cadre.Verifier(tableau.Alignements[1] == StyledAlignement.Centre
            && tableau.Alignements[2] == StyledAlignement.Droite,
            "alignements centre/droite conservés");
        var cellulePipe = (StyledRun)tableau.Rangees[1][0][0];
        Cadre.VerifierEgal("chien | loup", cellulePipe.Texte,
            "pipe littéral de cellule restitué");
    }

    public static void Test_StyledText_TableauMarkdownMemeModele()
    {
        string markdown = MarkdownSerializer.Serialize(ModeleTableau());
        Cadre.VerifierEgal(
            "| nom | prix | note |\n" +
            "| --- | :---: | ---: |\n" +
            "| **chat** | 10 | [site](https://exemple.com) |\n" +
            "| chien \\| loup | `a\\|b` | 9 |",
            markdown, "MarkdownText du même modèle : GFM canonique");
    }

    // CI 358 / STY-17 : la canonique des spans [size] issue
    // d'un style local de paragraphe entier (20, avec un run
    // à 10 et gras/couleur sous le 20) est un point fixe
    // parse -> serialize, caractère pour caractère.
    public static void Test_StyledText_SizeSpansCanoniquePointFixe()
    {
        const string canonique =
            "[size=20]normal gros[/size][size=10] petit[/size]" +
            "[size=20][bold] gras-span[/bold][color=#FF0000] rouge[/color][/size]";
        StyledDocument relu = StyledTextParser.Parse(canonique);
        Cadre.VerifierEgal(canonique, StyledTextSerializer.Serialize(relu),
            "spans [size] canoniques : point fixe");
        // Moitié Markdown : aucun marqueur de taille/couleur
        // (perte documentée), gras conservé.
        Cadre.VerifierEgal("normal gros petit **gras-span** rouge",
            MarkdownSerializer.Serialize(relu),
            "spans [size] en Markdown : défauts non émis");
    }

    public static void Test_StyledText_PipeSansSeparatriceResteTexte()
    {
        StyledDocument doc = StyledTextParser.Parse("| pas | un tableau |");
        Cadre.Verifier(doc.Blocs.Count == 1 && doc.Blocs[0] is StyledParagraphe,
            "pipe sans ligne séparatrice : paragraphe, pas tableau");
        StyledDocument citation = StyledTextParser.Parse(
            "[quote]\n| a |\n| --- |\n| 1 |\n[/quote]");
        Cadre.Verifier(citation.Blocs.Count == 1
            && citation.Blocs[0] is StyledCitation cit
            && cit.Blocs.Count == 1 && cit.Blocs[0] is StyledTableau,
            "tableau GFM dans une citation relu comme tableau");
    }
}
