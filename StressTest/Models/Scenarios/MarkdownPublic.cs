using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 — Markdown public (Lot 1B) : MarkdownParser.Parse ->
// modèle, MarkdownRenderer.Render -> FlowDocument, parité avec
// l'aperçu Markdown de RichTextBoxCustom.
//
// Le harnais ne s'exécute que sous Windows : ces scénarios sont
// prouvés ici par compilation + relecture ; le run de Samuel est la
// preuve d'exécution.
//
// Compatibilité (Samuel, 2026-12-02) : ce fichier compile sur
// net6.0-windows comme sur net8/net10 — C# 10 maximum (pas
// d'expressions de collection, pas de chaînes brutes), aucune API
// postérieure à .NET 6.
// =====================================================================

/// <summary>
/// Aides d'inspection des FlowDocument rendus : structure (types de
/// blocs + textes des Run concaténés), liens, inlines aplatis.
/// </summary>
internal static class MdAide
{
    /// <summary>Texte concaténé des Run d'une collection d'inlines (récursif).</summary>
    public static string TexteInlines(InlineCollection inlines)
    {
        var sb = new System.Text.StringBuilder();
        TexteInlinesDans(inlines, sb);
        return sb.ToString();
    }

    private static void TexteInlinesDans(InlineCollection inlines, System.Text.StringBuilder sb)
    {
        foreach (Inline inline in inlines)
        {
            if (inline is Run run) sb.Append(run.Text);
            else if (inline is Span span) TexteInlinesDans(span.Inlines, sb);
            else if (inline is LineBreak) sb.Append("\n");
        }
    }

    /// <summary>Texte concaténé des Run d'un bloc (listes et sections récursives).</summary>
    public static string TexteBloc(Block bloc)
    {
        if (bloc is Paragraph paragraphe) return TexteInlines(paragraphe.Inlines);
        if (bloc is List liste)
        {
            var textes = new List<string>();
            foreach (ListItem item in liste.ListItems)
            {
                var morceaux = new List<string>();
                foreach (Block sousBloc in item.Blocks) morceaux.Add(TexteBloc(sousBloc));
                textes.Add(string.Join("\n", morceaux));
            }
            return string.Join("\n", textes);
        }
        if (bloc is Section section)
        {
            var morceaux = new List<string>();
            foreach (Block sousBloc in section.Blocks) morceaux.Add(TexteBloc(sousBloc));
            return string.Join("\n", morceaux);
        }
        if (bloc is BlockUIContainer conteneur)
            return "<UI:" + (conteneur.Child == null ? "null" : conteneur.Child.GetType().Name) + ">";
        return string.Empty;
    }

    /// <summary>
    /// Structure comparable d'un document : une ligne par bloc de
    /// premier niveau « Type|texte » (listes : style de marqueur et
    /// nombre d'éléments inclus).
    /// </summary>
    public static List<string> Structure(FlowDocument doc)
    {
        var lignes = new List<string>();
        foreach (Block bloc in doc.Blocks)
        {
            string prefixe = bloc.GetType().Name;
            if (bloc is List liste)
                prefixe += "(" + liste.MarkerStyle + "," + liste.ListItems.Count + ")";
            lignes.Add(prefixe + "|" + TexteBloc(bloc));
        }
        return lignes;
    }

    /// <summary>Tous les inlines du document, aplatis (conteneurs inclus).</summary>
    public static List<Inline> TousInlines(FlowDocument doc)
    {
        var tous = new List<Inline>();
        foreach (Block bloc in doc.Blocks) TousInlinesBloc(bloc, tous);
        return tous;
    }

    private static void TousInlinesBloc(Block bloc, List<Inline> tous)
    {
        if (bloc is Paragraph paragraphe) TousInlinesDans(paragraphe.Inlines, tous);
        else if (bloc is List liste)
        {
            foreach (ListItem item in liste.ListItems)
                foreach (Block sousBloc in item.Blocks) TousInlinesBloc(sousBloc, tous);
        }
        else if (bloc is Section section)
        {
            foreach (Block sousBloc in section.Blocks) TousInlinesBloc(sousBloc, tous);
        }
    }

    private static void TousInlinesDans(InlineCollection inlines, List<Inline> tous)
    {
        foreach (Inline inline in inlines)
        {
            tous.Add(inline);
            if (inline is Span span) TousInlinesDans(span.Inlines, tous);
        }
    }

    /// <summary>Tous les Hyperlink du document.</summary>
    public static List<Hyperlink> TousLiens(FlowDocument doc)
    {
        var liens = new List<Hyperlink>();
        foreach (Inline inline in TousInlines(doc))
        {
            if (inline is Hyperlink lien) liens.Add(lien);
        }
        return liens;
    }

    /// <summary>Couleur d'un pinceau uni, ou null (comparaisons robustes au gel/clonage).</summary>
    public static Color? CouleurDe(Brush? pinceau)
    {
        if (pinceau is SolidColorBrush uni) return uni.Color;
        return null;
    }

    /// <summary>Document riche partagé par MD-01 et MD-03.</summary>
    public const string DocumentRiche =
        "# Titre 1\n\n## Titre 2\n\n### Titre 3\n\n" +
        "Para **gras** et *it* et `code` et [lien](https://exemple.com).\n\n" +
        "- un\n- deux\n\n1. premier\n2. second\n\n> citation\n\n" +
        "```\ncode ligne\n```\n\n---";
}

// =====================================================================
// MD-01 — Rendu de base
// =====================================================================
public sealed class Md01RenduBase : ScenarioBase
{
    public override string Id => "MD-01";
    public override string Groupe => "Markdown public";
    public override string Titre => "Rendu de base : blocs, titres 24/20/16, marges, citation";
    public override string Controle => "MarkdownParser, MarkdownRenderer";
    public override string Description =>
        "Render d'un document riche : 9 blocs WPF (Paragraph/List/BlockUIContainer), " +
        "titres gras 24/20/16, marge basse de paragraphe 8, citation italique à bordure " +
        "gauche 3, listes Disc/Decimal, code littéral, règle en BlockUIContainer, " +
        "inlines gras/italique/code/lien. Parse puis Render(document) = Render(texte).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        FlowDocument doc = MarkdownRenderer.Render(MdAide.DocumentRiche);
        ctx.VerifierEgal(9, doc.Blocks.Count, "Document riche : nombre de blocs WPF");
        var types = new List<string>();
        foreach (Block bloc in doc.Blocks) types.Add(bloc.GetType().Name);
        ctx.VerifierEgal(
            "Paragraph,Paragraph,Paragraph,Paragraph,List,List,Paragraph,Paragraph,BlockUIContainer",
            string.Join(",", types), "Types des blocs WPF");

        // Titres : gras, tailles 24/20/16 par défaut.
        var h1 = (Paragraph)doc.Blocks.FirstBlock!;
        Block curseur = h1;
        var h2 = (Paragraph)curseur.NextBlock!;
        curseur = h2;
        var h3 = (Paragraph)curseur.NextBlock!;
        curseur = h3;
        var para = (Paragraph)curseur.NextBlock!;
        curseur = para;
        var listePuces = (List)curseur.NextBlock!;
        curseur = listePuces;
        var listeNumeros = (List)curseur.NextBlock!;
        curseur = listeNumeros;
        var citation = (Paragraph)curseur.NextBlock!;
        curseur = citation;
        var code = (Paragraph)curseur.NextBlock!;
        curseur = code;
        var regle = (BlockUIContainer)curseur.NextBlock!;

        ctx.VerifierEgal(24.0, h1.FontSize, "Titre 1 : taille 24");
        ctx.VerifierEgal(20.0, h2.FontSize, "Titre 2 : taille 20");
        ctx.VerifierEgal(16.0, h3.FontSize, "Titre 3 : taille 16");
        ctx.Verifier(h1.FontWeight == FontWeights.Bold && h2.FontWeight == FontWeights.Bold
            && h3.FontWeight == FontWeights.Bold, "Titres : gras");
        ctx.VerifierEgal("Titre 1", MdAide.TexteBloc(h1), "Titre 1 : texte");

        // Paragraphe : marge basse 8 (ParagraphSpacing défaut), inlines.
        ctx.VerifierEgal(8.0, para.Margin.Bottom, "Paragraphe : marge basse 8");
        ctx.VerifierEgal("Para gras et it et code et lien.", MdAide.TexteBloc(para), "Paragraphe : texte");
        List<Inline> inlines = MdAide.TousInlines(doc);
        bool grasTrouve = false, italiqueTrouve = false, codeTrouve = false;
        foreach (Inline inline in inlines)
        {
            if (inline is Span span && span.FontWeight == FontWeights.Bold
                && MdAide.TexteInlines(span.Inlines) == "gras") grasTrouve = true;
            if (inline is Span spanIt && spanIt.FontStyle == FontStyles.Italic
                && MdAide.TexteInlines(spanIt.Inlines) == "it") italiqueTrouve = true;
            if (inline is Run run && run.Text == "code"
                && run.FontFamily != null && run.FontFamily.Source.IndexOf("Consolas", StringComparison.Ordinal) >= 0)
                codeTrouve = true;
        }
        ctx.Verifier(grasTrouve, "Inline **gras** : Span gras « gras » introuvable");
        ctx.Verifier(italiqueTrouve, "Inline *it* : Span italique « it » introuvable");
        ctx.Verifier(codeTrouve, "Inline `code` : Run Consolas « code » introuvable");
        List<Hyperlink> liens = MdAide.TousLiens(doc);
        ctx.VerifierEgal(1, liens.Count, "Un seul lien dans le document riche");
        ctx.VerifierEgal("https://exemple.com/", liens[0].NavigateUri?.AbsoluteUri, "Lien : NavigateUri");
        ctx.VerifierEgal("lien", MdAide.TexteInlines(liens[0].Inlines), "Lien : libellé");

        // Listes : marqueurs et éléments.
        ctx.VerifierEgal(TextMarkerStyle.Disc, listePuces.MarkerStyle, "Liste à puces : Disc");
        ctx.VerifierEgal(2, listePuces.ListItems.Count, "Liste à puces : 2 éléments");
        ctx.VerifierEgal("un\ndeux", MdAide.TexteBloc(listePuces), "Liste à puces : textes");
        ctx.VerifierEgal(TextMarkerStyle.Decimal, listeNumeros.MarkerStyle, "Liste numérotée : Decimal");
        ctx.VerifierEgal("premier\nsecond", MdAide.TexteBloc(listeNumeros), "Liste numérotée : textes");

        // Citation : italique, bordure gauche 3.
        ctx.VerifierEgal(FontStyles.Italic, citation.FontStyle, "Citation : italique");
        ctx.VerifierEgal(3.0, citation.BorderThickness.Left, "Citation : bordure gauche 3");
        ctx.VerifierEgal("citation", MdAide.TexteBloc(citation), "Citation : texte");

        // Code : paragraphe littéral ; règle : BlockUIContainer + Border de hauteur 1.
        ctx.VerifierEgal("code ligne", MdAide.TexteBloc(code), "Bloc code : texte");
        ctx.Verifier(regle.Child is Border, "Règle : enfant Border attendu");
        ctx.VerifierEgal(1.0, ((Border)regle.Child!).Height, "Règle : hauteur 1");

        // Parse -> Render(document) donne la même structure que Render(texte).
        FlowDocument viaParse = MarkdownRenderer.Render(MarkdownParser.Parse(MdAide.DocumentRiche));
        ctx.VerifierEgal(string.Join("\n", MdAide.Structure(doc)), string.Join("\n", MdAide.Structure(viaParse)),
            "Render(Parse(md)) vs Render(md) : structures identiques");

        // Affichage pour le contrôle visuel de Samuel pendant le run.
        var lecteur = new FlowDocumentScrollViewer { Document = doc, Height = 320 };
        ctx.Zone.Children.Add(lecteur);
        await ctx.PomperAsync();
        ctx.Journal("MD-01 terminé : structure, titres, marges, citation, listes, code et règle conformes.");
    }
}

// =====================================================================
// MD-02 — Liens
// =====================================================================
public sealed class Md02Liens : ScenarioBase
{
    public override string Id => "MD-02";
    public override string Groupe => "Markdown public";
    public override string Titre => "Liens : https/mailto cliquables, javascript/file/relatif littéraux";
    public override string Controle => "MarkdownRenderer";
    public override string Description =>
        "https et mailto deviennent des Hyperlink avec NavigateUri ; javascript:, file: " +
        "et les liens relatifs restent du texte (aucun Hyperlink). Le handler " +
        "RequestNavigate est prouvé sans navigation réelle : levé avec un URI " +
        "javascript:, il doit marquer l'événement Handled (schéma bloqué, aucun " +
        "Process.Start).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string md = "[ok](https://exemple.com) [js](javascript:alert(1)) " +
                    "[fichier](file:///etc/passwd) [rel](/page) [mail](mailto:a@b.ca)";
        FlowDocument doc = MarkdownRenderer.Render(md);
        await ctx.PomperAsync();

        List<Hyperlink> liens = MdAide.TousLiens(doc);
        ctx.VerifierEgal(2, liens.Count, "Exactement 2 Hyperlink (https + mailto)");
        var uris = new List<string>();
        foreach (Hyperlink lien in liens) uris.Add(lien.NavigateUri?.AbsoluteUri ?? "<null>");
        ctx.Verifier(uris.Contains("https://exemple.com/"), "Lien https présent : " + string.Join(", ", uris));
        ctx.Verifier(uris.Contains("mailto:a@b.ca"), "Lien mailto présent : " + string.Join(", ", uris));
        foreach (Hyperlink lien in liens)
        {
            string schema = lien.NavigateUri?.Scheme ?? string.Empty;
            ctx.Verifier(schema == "https" || schema == "http" || schema == "mailto",
                "Schéma de lien inattendu : " + schema);
        }

        // Les liens refusés restent du texte littéral dans le rendu.
        string texte = MdAide.TexteBloc(doc.Blocks.FirstBlock!);
        ctx.Verifier(texte.IndexOf("[js](javascript:alert(1))", StringComparison.Ordinal) >= 0,
            "javascript: littéral dans le texte rendu : " + texte);
        ctx.Verifier(texte.IndexOf("[rel](/page)", StringComparison.Ordinal) >= 0,
            "Relatif littéral dans le texte rendu : " + texte);
        ctx.VerifierEgal("ok", MdAide.TexteInlines(liens[0].Inlines), "Libellé du lien https");

        // Handler RequestNavigate : levé avec un URI javascript:, il doit
        // intercepter (Handled) sans lancer de navigation ni de programme.
        var args = new RequestNavigateEventArgs(new Uri("javascript:alert(1)"), string.Empty);
        args.RoutedEvent = Hyperlink.RequestNavigateEvent;
        liens[0].RaiseEvent(args);
        await ctx.PomperAsync();
        ctx.Verifier(args.Handled,
            "RequestNavigate javascript: : Handled attendu (handler présent et schéma bloqué) ; " +
            "aucune navigation réelle n'a été déclenchée");
        ctx.Journal("MD-02 terminé : 2 liens autorisés, schémas hostiles littéraux, handler prouvé sans navigation.");
    }
}

// =====================================================================
// MD-03 — Parité RichTextBox
// =====================================================================
public sealed class Md03PariteRichTextBox : ScenarioBase
{
    public override string Id => "MD-03";
    public override string Groupe => "Markdown public";
    public override string Titre => "Parité : MarkdownRenderer vs aperçu RichTextBoxCustom";
    public override string Controle => "MarkdownRenderer, RichTextBoxCustom";
    public override string Description =>
        "Le FlowDocument de MarkdownRenderer.Render(md) a la même structure (types de " +
        "blocs, textes des Run concaténés, liens) que l'aperçu d'un RichTextBoxCustom " +
        "avec MarkdownPreview sur le même texte : l'extraction publique ne change pas " +
        "le rendu établi.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string md = MdAide.DocumentRiche + "\n\nTexte [js](javascript:alert(1)) et **gras *it* fin**.";

        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, Text = md, MarkdownPreview = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();

        FlowDocument? apercu = TxtAide.BoiteApercu(rtb)?.Document;
        ctx.Verifier(apercu != null, "Aperçu RichTextBoxCustom : document introuvable (_previewBox)");
        FlowDocument rendu = MarkdownRenderer.Render(md);

        List<string> structureApercu = MdAide.Structure(apercu!);
        List<string> structureRendu = MdAide.Structure(rendu);
        ctx.VerifierEgal(structureApercu.Count, structureRendu.Count,
            "Parité : nombre de blocs (aperçu " + structureApercu.Count + ", rendu " + structureRendu.Count + ")");
        ctx.VerifierEgal(string.Join("\n", structureApercu), string.Join("\n", structureRendu),
            "Parité : types de blocs et textes des Run identiques");

        List<Hyperlink> liensApercu = MdAide.TousLiens(apercu!);
        List<Hyperlink> liensRendu = MdAide.TousLiens(rendu);
        ctx.VerifierEgal(liensApercu.Count, liensRendu.Count, "Parité : nombre de liens");
        for (int i = 0; i < liensApercu.Count; i++)
        {
            ctx.VerifierEgal(liensApercu[i].NavigateUri?.AbsoluteUri, liensRendu[i].NavigateUri?.AbsoluteUri,
                "Parité : NavigateUri du lien #" + i);
            ctx.VerifierEgal(MdAide.TexteInlines(liensApercu[i].Inlines), MdAide.TexteInlines(liensRendu[i].Inlines),
                "Parité : libellé du lien #" + i);
        }
        ctx.Journal("MD-03 terminé : " + structureRendu.Count + " blocs identiques entre aperçu et renderer public.");
    }
}

// =====================================================================
// MD-04 — Options
// =====================================================================
public sealed class Md04Options : ScenarioBase
{
    public override string Id => "MD-04";
    public override string Groupe => "Markdown public";
    public override string Titre => "Options : pinceaux, tailles de titres, espacement, limites";
    public override string Controle => "MarkdownRenderer, MarkdownOptions";
    public override string Description =>
        "MarkdownOptions personnalisées appliquées au rendu : LinkBrush sur les " +
        "Hyperlink, Heading1/2/3FontSize, ParagraphSpacing (marges basses), " +
        "CodeBlockBackground, InlineCodeBackground, QuoteBorderBrush, RuleBrush, " +
        "CodeFontFamily ; MaxBlocks borne aussi Render(texte, options).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var options = new MarkdownOptions
        {
            LinkBrush = Brushes.Red,
            Heading1FontSize = 30,
            Heading2FontSize = 26,
            Heading3FontSize = 22,
            ParagraphSpacing = 20,
            CodeBlockBackground = Brushes.LightBlue,
            InlineCodeBackground = Brushes.Yellow,
            QuoteBorderBrush = Brushes.Purple,
            RuleBrush = Brushes.Orange,
            CodeFontFamily = new FontFamily("Courier New")
        };
        string md = "# H1\n\n## H2\n\n### H3\n\nPara `code` [lien](https://exemple.com)\n\n" +
                    "> citation\n\n```\ncode\n```\n\n---";
        FlowDocument doc = MarkdownRenderer.Render(md, options);
        await ctx.PomperAsync();
        ctx.VerifierEgal(7, doc.Blocks.Count, "Options : 7 blocs");

        var h1 = (Paragraph)doc.Blocks.FirstBlock!;
        Block curseur = h1;
        var h2 = (Paragraph)curseur.NextBlock!;
        curseur = h2;
        var h3 = (Paragraph)curseur.NextBlock!;
        curseur = h3;
        var para = (Paragraph)curseur.NextBlock!;
        curseur = para;
        var citation = (Paragraph)curseur.NextBlock!;
        curseur = citation;
        var code = (Paragraph)curseur.NextBlock!;
        curseur = code;
        var regle = (BlockUIContainer)curseur.NextBlock!;

        ctx.VerifierEgal(30.0, h1.FontSize, "Heading1FontSize=30 appliqué");
        ctx.VerifierEgal(26.0, h2.FontSize, "Heading2FontSize=26 appliqué");
        ctx.VerifierEgal(22.0, h3.FontSize, "Heading3FontSize=22 appliqué");
        ctx.VerifierEgal(20.0, para.Margin.Bottom, "ParagraphSpacing=20 : marge basse du paragraphe");
        ctx.VerifierEgal(20.0, code.Margin.Bottom, "ParagraphSpacing=20 : marge basse du bloc code");
        // ParagraphSpacing ne vise que paragraphes et blocs de code
        // (doc de l'option) : la citation garde sa marge basse 8 de
        // l'ancien rendu.
        ctx.VerifierEgal(8.0, citation.Margin.Bottom, "Citation : marge basse 8 (ParagraphSpacing non appliqué)");

        List<Hyperlink> liens = MdAide.TousLiens(doc);
        ctx.VerifierEgal(1, liens.Count, "Options : un lien");
        ctx.VerifierEgal(Colors.Red, MdAide.CouleurDe(liens[0].Foreground), "LinkBrush=Red appliqué au Hyperlink");

        // Deux Run « code » existent (inline et bloc) : on distingue
        // l'inline par son fond InlineCodeBackground.
        bool fondInlineTrouve = false, policeInlineTrouve = false;
        foreach (Inline inline in MdAide.TousInlines(doc))
        {
            if (inline is Run run && run.Text == "code")
            {
                if (MdAide.CouleurDe(run.Background) == Colors.Yellow) fondInlineTrouve = true;
                if (run.FontFamily != null && run.FontFamily.Source.IndexOf("Courier New", StringComparison.Ordinal) >= 0)
                    policeInlineTrouve = true;
            }
        }
        ctx.Verifier(fondInlineTrouve, "InlineCodeBackground=Yellow appliqué au code inline");
        ctx.Verifier(policeInlineTrouve, "CodeFontFamily=Courier New appliqué (inline ou bloc)");

        ctx.VerifierEgal(Colors.LightBlue, MdAide.CouleurDe(code.Background), "CodeBlockBackground=LightBlue appliqué");
        ctx.Verifier(code.FontFamily != null && code.FontFamily.Source.IndexOf("Courier New", StringComparison.Ordinal) >= 0,
            "CodeFontFamily=Courier New appliqué au bloc code");
        ctx.VerifierEgal(Colors.Purple, MdAide.CouleurDe(citation.BorderBrush), "QuoteBorderBrush=Purple appliqué");
        ctx.Verifier(regle.Child is Border, "Règle : Border attendu");
        ctx.VerifierEgal(Colors.Orange, MdAide.CouleurDe(((Border)regle.Child!).Background), "RuleBrush=Orange appliqué");

        // MaxBlocks borne aussi le rendu depuis le texte.
        string cinq = "p0\n\np1\n\np2\n\np3\n\np4";
        FlowDocument borne = MarkdownRenderer.Render(cinq, new MarkdownOptions { MaxBlocks = 2 });
        ctx.VerifierEgal(2, borne.Blocks.Count, "MaxBlocks=2 via Render(texte, options)");
        ctx.VerifierEgal("p1", MdAide.TexteBloc(borne.Blocks.LastBlock!), "MaxBlocks=2 : derniers blocs abandonnés");
        ctx.Journal("MD-04 terminé : toutes les options d'affichage et MaxBlocks appliquées.");
    }
}

// =====================================================================
// MD-05 — Hostile rendu
// =====================================================================
public sealed class Md05HostileRendu : ScenarioBase
{
    public override string Id => "MD-05";
    public override string Groupe => "Markdown public";
    public override string Titre => "Hostile : entrées géantes et imbriquées sans gel ni crash";
    public override string Controle => "MarkdownParser, MarkdownRenderer";
    public override string Description =>
        "200 000 '[' rendus sans gel (scan linéaire), 5000 emphases imbriquées rendues " +
        "sans crash, « ** » x5000 littéral, 2M caractères bornés au préfixe de 1M, " +
        "20 000 paragraphes bornés à 10 000 blocs. Render(null texte) = document vide ; " +
        "Render(document null) = ArgumentNullException.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 : rendus mesurés
    // (journal 20261206-084834) : 200 000 '[' 36 ms, 5 000
    // emphases 452 ms, 2 M 'a' 19 ms, 20 000 paragraphes
    // 252 ms ; total max 1 312 ms. Dominant : les emphases
    // (scan linéaire prouvé, aucun quadratique). Seuil
    // 20 000 sans mesure à l'appui (×15 le max) : signalé,
    // conservé comme garde anti-quadratique.
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // 200 000 crochets ouverts : linéaire, texte intact.
        FlowDocument? docCrochets = null;
        long dureeCrochets = ctx.Chronometrer("Render 200000 '['",
            () => docCrochets = MarkdownRenderer.Render(new string('[', 200000)));
        ctx.Verifier(dureeCrochets < 5000, "200000 '[' : " + dureeCrochets + " ms, attendu < 5000 (scan linéaire)");
        ctx.VerifierEgal(1, docCrochets!.Blocks.Count, "200000 '[' : un paragraphe");
        ctx.VerifierEgal(200000, MdAide.TexteBloc(docCrochets.Blocks.FirstBlock!).Length,
            "200000 '[' : texte intact");
        ctx.VerifierEgal(0, MdAide.TousLiens(docCrochets).Count, "200000 '[' : aucun lien");

        // 5000 emphases imbriquées gras>italique.
        string emphases = string.Concat(System.Linq.Enumerable.Repeat("**a *b* c** ", 5000));
        FlowDocument? docEmph = null;
        long dureeEmph = ctx.Chronometrer("Render 5000 emphases",
            () => docEmph = MarkdownRenderer.Render(emphases));
        ctx.Verifier(dureeEmph < 5000, "5000 emphases : " + dureeEmph + " ms, attendu < 5000");
        // Valeur LOCALE seulement : FontWeight hérite du Span
        // parent, l'italique imbriqué lisait Bold par héritage
        // et doublait le compte (10000 au lieu de 5000).
        int gras = 0;
        int italique = 0;
        foreach (Inline inline in MdAide.TousInlines(docEmph!))
        {
            if (inline is Span span
                && span.ReadLocalValue(TextElement.FontWeightProperty) is FontWeight poids
                && poids == FontWeights.Bold) gras++;
            if (inline is Span spanI
                && spanI.ReadLocalValue(TextElement.FontStyleProperty) is FontStyle style
                && style == FontStyles.Italic) italique++;
        }
        ctx.VerifierEgal(5000, gras, "5000 emphases : 5000 Span gras rendus");
        ctx.VerifierEgal(5000, italique, "5000 emphases : 5000 Span italiques imbriqués rendus");

        // « ** » x5000 : littéral, aucun Span gras. (Entouré de texte :
        // seul sur une ligne, ce serait une règle ***.)
        string mdEtoiles = "début " + string.Concat(System.Linq.Enumerable.Repeat("**", 5000)) + " fin";
        FlowDocument docEtoiles = MarkdownRenderer.Render(mdEtoiles);
        int grasEtoiles = 0;
        foreach (Inline inline in MdAide.TousInlines(docEtoiles))
        {
            if (inline is Span span
                && span.ReadLocalValue(TextElement.FontWeightProperty) is FontWeight poidsE
                && poidsE == FontWeights.Bold) grasEtoiles++;
        }
        ctx.VerifierEgal(0, grasEtoiles, "** x5000 : aucun gras (paires vides littérales)");
        ctx.VerifierEgal(mdEtoiles.Length, MdAide.TexteBloc(docEtoiles.Blocks.FirstBlock!).Length,
            "** x5000 : texte intact");

        // 2M caractères : préfixe de 1M parsé (MaxInputLength défaut).
        FlowDocument? doc2m = null;
        long duree2m = ctx.Chronometrer("Render 2M 'a'",
            () => doc2m = MarkdownRenderer.Render(new string('a', 2_000_000)));
        ctx.Verifier(duree2m < 5000, "2M 'a' : " + duree2m + " ms, attendu < 5000");
        ctx.VerifierEgal(1, doc2m!.Blocks.Count, "2M 'a' : un paragraphe");
        ctx.VerifierEgal(1_000_000, MdAide.TexteBloc(doc2m.Blocks.FirstBlock!).Length,
            "2M 'a' : texte borné au préfixe de 1M");

        // 20 000 paragraphes : bornés à 10 000 blocs rendus.
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 20000; i++) sb.Append("p").Append(i).Append("\n\n");
        FlowDocument? docParas = null;
        long dureeParas = ctx.Chronometrer("Render 20000 paragraphes",
            () => docParas = MarkdownRenderer.Render(sb.ToString()));
        ctx.Verifier(dureeParas < 10000, "20000 paragraphes : " + dureeParas + " ms, attendu < 10000");
        ctx.VerifierEgal(10_000, docParas!.Blocks.Count, "20000 paragraphes : 10000 blocs rendus (MaxBlocks)");

        // Null / vide.
        FlowDocument docNull = MarkdownRenderer.Render((string?)null);
        ctx.VerifierEgal(0, docNull.Blocks.Count, "Render(null texte) : document vide");
        ctx.VerifierEgal(0, MarkdownRenderer.Render(string.Empty).Blocks.Count, "Render(\"\") : document vide");
        ctx.VerifierEgal(0, MarkdownRenderer.Render("   \n\n  ").Blocks.Count, "Render(blancs) : document vide");
        MarkdownDocument docParseNull = MarkdownParser.Parse(null);
        ctx.VerifierEgal(0, docParseNull.Blocks.Count, "Parse(null) : 0 bloc");
        ctx.Verifier(!docParseNull.Truncated, "Parse(null) : Truncated faux");

        bool argumentNullLevee = false;
        try
        {
            MarkdownRenderer.Render((MarkdownDocument)null!);
        }
        catch (ArgumentNullException)
        {
            argumentNullLevee = true;
        }
        ctx.Verifier(argumentNullLevee, "Render((MarkdownDocument)null) : ArgumentNullException attendue");

        await ctx.PomperAsync();
        ctx.Journal("MD-05 terminé : hostile rendu sans gel ni crash, nulls conformes au contrat.");
    }
}
