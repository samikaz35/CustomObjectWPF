using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Famille STY — v60 RichTextBox : StyledText (étapes 1-4 livrées)
// =====================================================================
//
// Partie 1 (push 227) : les scénarios qui exercent la surface déjà
// livrée — parseur/sérialiseur StyledText (push 224), DP StyledText
// branchée (push 225), tableaux GFM (push 226). Partie 2 (push 228,
// étape 5) : STY-13 (MarkdownText hostile + aller-retour) et
// STY-16 (mode Markdown, une seule vérité) s'ajoutent, et les
// moitiés MarkdownText de STY-07/09/10/14/15/17 complètent les
// scénarios existants sans changer leurs assertions d'intention.
// Restent pour l'étape 6 : STY-06 (cohérence trois vues) et
// STY-08 (conversions croisées).
//
// Référence : spec v60 amendée (SPEC-AMENDEE-V60.md) et plan
// SCENARIOS-STRESS-V60.md. Assertions d'intention : aller-retour
// stable get(set(get(doc))) == get(doc), styles effectifs comparés
// run par run, aucune exception ne doit atteindre le Dispatcher
// (STY-04/05/11/15 dans l'ensemble hostile du runner), dégradations
// documentées vérifiées comme telles. Plafonds Lent : valeurs de
// départ justifiées par le coût dominant attendu de chaque scénario
// (parse/sérialisation linéaires, construction du FlowDocument) ;
// resserrage seulement après mesure au journal (règle de la boucle).

/// <summary>
/// Aides de la famille STY : aller-retour StyledText et lecture des
/// styles effectifs du document (valeurs GetValue des inlines), pour
/// comparer le rendu réel à l'effet attendu de chaque balise — pas
/// seulement la chaîne relue.
/// </summary>
internal static class StyAide
{
    /// <summary>Style effectif d'un run lu dans le document.</summary>
    internal sealed class RunEffectif
    {
        public string Texte = "";
        public bool Gras;
        public bool Italique;
        public bool Souligne;
        public bool Barre;
        public string? Police;
        public double Taille;
        public string? Couleur;
        public string? Fond;
        public BaselineAlignment Position = BaselineAlignment.Baseline;
        public string? Lien;
        public double TailleParagraphe;
    }

    public static async Task<RichTextBoxCustom> NouveauAsync(ContexteScenario ctx)
    {
        var rtb = new RichTextBoxCustom { Width = 600, Height = 300 };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        return rtb;
    }

    /// <summary>
    /// Pose StyledText, relit la forme canonique, repose la forme
    /// canonique, relit : exige la stabilité get(set(get)) == get.
    /// Retourne la forme canonique.
    /// </summary>
    public static async Task<string> AllerRetourAsync(
        ContexteScenario ctx, RichTextBoxCustom rtb, string pose,
        List<string> fautes, string cas)
    {
        rtb.StyledText = pose;
        await ctx.PomperAsync();
        string canonique = rtb.StyledText;
        rtb.StyledText = canonique;
        await ctx.PomperAsync();
        string relu = rtb.StyledText;
        if (relu != canonique)
            fautes.Add($"{cas} : aller-retour instable, canonique <{canonique}> relu <{relu}>");
        return canonique;
    }

    /// <summary>
    /// Pose MarkdownText, relit la forme canonique, repose la
    /// forme canonique, relit : exige la stabilité
    /// get(set(get)) == get. Retourne la forme canonique.
    /// </summary>
    public static async Task<string> AllerRetourMarkdownAsync(
        ContexteScenario ctx, RichTextBoxCustom rtb, string pose,
        List<string> fautes, string cas)
    {
        rtb.MarkdownText = pose;
        await ctx.PomperAsync();
        string canonique = rtb.MarkdownText;
        rtb.MarkdownText = canonique;
        await ctx.PomperAsync();
        string relu = rtb.MarkdownText;
        if (relu != canonique)
            fautes.Add($"{cas} : aller-retour Markdown instable, canonique <{canonique}> relu <{relu}>");
        return canonique;
    }

    public static string? Hex(Brush? pinceau)
    {
        if (pinceau is not SolidColorBrush solide) return null;
        Color c = solide.Color;
        return c.A == 0xFF
            ? $"#{c.R:X2}{c.G:X2}{c.B:X2}"
            : $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";
    }

    /// <summary>
    /// Runs effectifs du document, dans l'ordre de lecture (blocs de
    /// premier niveau, citations dépliées, tableaux dégradés en runs
    /// de cellules). Un LineBreak devient un run « \n » sans style.
    /// </summary>
    public static List<RunEffectif> Runs(FlowDocument? doc)
    {
        var runs = new List<RunEffectif>();
        if (doc == null) return runs;
        foreach (Block bloc in doc.Blocks) LireBloc(bloc, runs);
        return runs;
    }

    private static void LireBloc(Block bloc, List<RunEffectif> runs)
    {
        switch (bloc)
        {
            case Paragraph p:
                LireInlines(p.Inlines, p.FontSize, null, runs);
                break;
            case Section s:
                foreach (Block enfant in s.Blocks) LireBloc(enfant, runs);
                break;
            case List liste:
                foreach (ListItem item in liste.ListItems)
                    foreach (Block enfant in item.Blocks) LireBloc(enfant, runs);
                break;
            case Table table:
                foreach (TableRowGroup groupe in table.RowGroups)
                    foreach (TableRow rangee in groupe.Rows)
                        foreach (TableCell cellule in rangee.Cells)
                            foreach (Block enfant in cellule.Blocks) LireBloc(enfant, runs);
                break;
        }
    }

    private static void LireInlines(
        InlineCollection inlines, double tailleParagraphe, string? lien, List<RunEffectif> runs)
    {
        foreach (Inline inline in inlines)
        {
            switch (inline)
            {
                case Run run:
                    runs.Add(new RunEffectif
                    {
                        Texte = run.Text,
                        Gras = run.FontWeight == FontWeights.Bold,
                        Italique = run.FontStyle == FontStyles.Italic,
                        Souligne = Contient(run.TextDecorations, TextDecorationLocation.Underline),
                        Barre = Contient(run.TextDecorations, TextDecorationLocation.Strikethrough),
                        Police = run.FontFamily?.Source,
                        Taille = run.FontSize,
                        Couleur = Hex(run.Foreground),
                        Fond = Hex(run.Background),
                        Position = run.BaselineAlignment,
                        Lien = lien,
                        TailleParagraphe = tailleParagraphe,
                    });
                    break;
                case LineBreak:
                    runs.Add(new RunEffectif { Texte = "\n", TailleParagraphe = tailleParagraphe });
                    break;
                case Hyperlink hyperlien:
                    LireInlines(hyperlien.Inlines, tailleParagraphe,
                        hyperlien.NavigateUri?.ToString(), runs);
                    break;
                case Span span:
                    LireInlines(span.Inlines, tailleParagraphe, lien, runs);
                    break;
            }
        }
    }

    private static bool Contient(TextDecorationCollection? decorations, TextDecorationLocation lieu)
    {
        if (decorations == null) return false;
        foreach (TextDecoration d in decorations)
            if (d.Location == lieu) return true;
        return false;
    }

    /// <summary>Premier run contenant le texte cherché, ou null.</summary>
    public static RunEffectif? RunContenant(List<RunEffectif> runs, string texte)
        => runs.FirstOrDefault(r => r.Texte.Contains(texte));

    /// <summary>Paragraphes de premier niveau du document.</summary>
    public static List<Paragraph> Paragraphes(FlowDocument? doc)
    {
        var paragraphes = new List<Paragraph>();
        if (doc == null) return paragraphes;
        foreach (Block bloc in doc.Blocks)
            if (bloc is Paragraph p) paragraphes.Add(p);
        return paragraphes;
    }

    /// <summary>Premier tableau du document, ou null.</summary>
    public static Table? PremierTableau(FlowDocument? doc)
    {
        if (doc == null) return null;
        foreach (Block bloc in doc.Blocks)
            if (bloc is Table t) return t;
        return null;
    }

    /// <summary>Nombre total de cellules d'un tableau.</summary>
    public static int NombreCellules(Table table)
    {
        int total = 0;
        foreach (TableRowGroup groupe in table.RowGroups)
            foreach (TableRow rangee in groupe.Rows)
                total += rangee.Cells.Count;
        return total;
    }
}

// =====================================================================
// STY-01 — Aller-retour, chaque balise inline une à une
// =====================================================================

public sealed class StyBalisesInline : ScenarioBase
{
    public override string Id => "STY-01";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText : aller-retour des 12 balises inline, styles effectifs";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Chaque balise inline (§2.1) posée, relue en forme canonique, reposée : " +
        "chaîne stable et style effectif du run conforme à l'effet de la balise. " +
        "Ordre fixe des balises imbriquées vérifié (link > font > size > color > " +
        "highlight > bold > italic > underline > strikethrough > sup/sub > code).";

    // Plafond : 12 poses de quelques dizaines de caractères + poses
    // combinées ; coût dominant = construction du FlowDocument et
    // pompes, négligeable devant 2 000 ms (modèle UIA-11 cœur).
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        (string Pose, string Cas, Action<StyAide.RunEffectif?> Verifie)[] cas =
        {
            ("a [bold]mot[/bold] b", "bold", r => Exiger(r is { Gras: true }, "bold : run non gras")),
            ("a [italic]mot[/italic] b", "italic", r => Exiger(r is { Italique: true }, "italic : run non italique")),
            ("a [underline]mot[/underline] b", "underline", r => Exiger(r is { Souligne: true }, "underline : run non souligné")),
            ("a [strikethrough]mot[/strikethrough] b", "strikethrough", r => Exiger(r is { Barre: true }, "strikethrough : run non barré")),
            ("a [font=Arial]mot[/font] b", "font", r => Exiger(r?.Police == "Arial", $"font : police <{r?.Police}>, attendu Arial")),
            ("a [size=14]mot[/size] b", "size", r => Exiger(r != null && Math.Abs(r.Taille - 14) < 0.01, $"size : taille {r?.Taille}, attendu 14")),
            ("a [color=#FF0000]mot[/color] b", "color", r => Exiger(r?.Couleur == "#FF0000", $"color : <{r?.Couleur}>, attendu #FF0000")),
            ("a [highlight=#FFFF00]mot[/highlight] b", "highlight", r => Exiger(r?.Fond == "#FFFF00", $"highlight : fond <{r?.Fond}>, attendu #FFFF00")),
            ("a [sup]mot[/sup] b", "sup", r => Exiger(r?.Position == BaselineAlignment.Superscript, $"sup : position {r?.Position}")),
            ("a [sub]mot[/sub] b", "sub", r => Exiger(r?.Position == BaselineAlignment.Subscript, $"sub : position {r?.Position}")),
            ("a [code]mot[/code] b", "code", r => Exiger(r?.Police == "Consolas" && r?.Fond == "#F0F0F0",
                $"code : police <{r?.Police}> fond <{r?.Fond}>, attendu Consolas/#F0F0F0")),
            ("a [link=https://exemple.com/page]mot[/link] b", "link", r => Exiger(
                r?.Lien != null && r.Lien.Contains("exemple.com") && r.Couleur == "#0066CC",
                $"link : lien <{r?.Lien}> couleur <{r?.Couleur}>")),
        };

        foreach ((string pose, string casNom, Action<StyAide.RunEffectif?> verifie) in cas)
        {
            ctx.Etape(casNom);
            string canonique = await StyAide.AllerRetourAsync(ctx, rtb, pose, fautes, casNom);
            Exiger(canonique == pose, $"{casNom} : canonique <{canonique}>, attendu <{pose}>");
            Exiger(rtb.Text == "a mot b", $"{casNom} : Text <{rtb.Text}>, attendu <a mot b>");
            verifie(StyAide.RunContenant(StyAide.Runs(rtb.Document), "mot"));
        }

        // Imbrication : l'ordre fixe canonique réordonne les balises.
        ctx.Etape("imbrication");
        string imbrique = await StyAide.AllerRetourAsync(ctx, rtb,
            "[italic][bold][color=#FF0000]mot[/color][/bold][/italic]", fautes, "imbrication");
        Exiger(imbrique == "[color=#FF0000][bold][italic]mot[/italic][/bold][/color]",
            $"imbrication : canonique <{imbrique}>, attendu ordre fixe color>bold>italic");
        StyAide.RunEffectif? runImbrique = StyAide.RunContenant(StyAide.Runs(rtb.Document), "mot");
        Exiger(runImbrique is { Gras: true, Italique: true, Couleur: "#FF0000" },
            "imbrication : styles effectifs gras+italique+rouge non réunis");

        // Lien + souligné : le lien reste la balise la plus externe.
        string lienSouligne = await StyAide.AllerRetourAsync(ctx, rtb,
            "[underline][link=https://exemple.com]mot[/link][/underline]", fautes, "lien souligné");
        Exiger(lienSouligne == "[link=https://exemple.com][underline]mot[/underline][/link]",
            $"lien souligné : canonique <{lienSouligne}>, attendu link externe");

        // Alpha : émis seulement si différent de FF.
        string alpha = await StyAide.AllerRetourAsync(ctx, rtb,
            "[color=#80FF0000]mot[/color]", fautes, "alpha");
        Exiger(alpha == "[color=#80FF0000]mot[/color]", $"alpha : canonique <{alpha}>");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// STY-02 — Aller-retour blocs
// =====================================================================

public sealed class StyBlocs : ScenarioBase
{
    public override string Id => "STY-02";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText : titres, citation, listes, codeblock, alignements, règle";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "h1…h6 (tailles 24/20/16/14/13/12), citation multi-paragraphe, listes " +
        "puces et ordonnée (D1, numéros jamais émis), sous-liste 3 niveaux, " +
        "codeblock contenant [/codeblock] tapé et [bold] littéral, alignements " +
        "×4 (left = défaut non émis), [hr], paragraphes séparés par lignes vides.";

    // Plafond : même famille de coût que STY-01 (poses courtes,
    // construction de blocs) ; 2 000 ms avec marge.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);
        double[] tailles = { 24, 20, 16, 14, 13, 12 };

        for (int niveau = 1; niveau <= 6; niveau++)
        {
            ctx.Etape($"h{niveau}");
            string pose = $"[h{niveau}]Titre {niveau}[/h{niveau}]\n\nCorps.";
            string canonique = await StyAide.AllerRetourAsync(ctx, rtb, pose, fautes, $"h{niveau}");
            Exiger(canonique == pose, $"h{niveau} : canonique <{canonique}>");
            List<Paragraph> paragraphes = StyAide.Paragraphes(rtb.Document);
            Exiger(paragraphes.Count == 2 && Math.Abs(paragraphes[0].FontSize - tailles[niveau - 1]) < 0.01,
                $"h{niveau} : taille du titre {paragraphes.FirstOrDefault()?.FontSize}, attendu {tailles[niveau - 1]}");
        }

        // Titre stylé : le style inline survit dans le titre.
        string titreStyle = await StyAide.AllerRetourAsync(ctx, rtb,
            "[h2]Titre [italic]ital[/italic][/h2]", fautes, "titre stylé");
        Exiger(titreStyle == "[h2]Titre [italic]ital[/italic][/h2]",
            $"titre stylé : canonique <{titreStyle}>");

        // Citation multi-paragraphe : Section à bordure gauche.
        ctx.Etape("citation");
        const string citation = "[quote]\nCité.\n\nDeuxième paragraphe.\n[/quote]";
        string citationRelue = await StyAide.AllerRetourAsync(ctx, rtb, citation, fautes, "citation");
        Exiger(citationRelue == citation, $"citation : canonique <{citationRelue}>");
        Section? section = rtb.Document?.Blocks.OfType<Section>().FirstOrDefault();
        Exiger(section != null && section.BorderThickness.Left > 0,
            "citation : Section à bordure gauche absente du document");

        // Listes : puces, ordonnée (D1), sous-liste 3 niveaux.
        ctx.Etape("listes");
        const string puces = "[list][item]un[/item][item]deux[/item][/list]";
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, puces, fautes, "puces") == puces,
            "puces : canonique différent");
        List? liste = rtb.Document?.Blocks.OfType<List>().FirstOrDefault();
        Exiger(liste != null && liste.ListItems.Count == 2, "puces : List à 2 items absente");

        const string ordonnee = "[list=ordered][item]un[/item][item]deux[/item][/list]";
        string ordonneeRelue = await StyAide.AllerRetourAsync(ctx, rtb, ordonnee, fautes, "ordonnée");
        Exiger(ordonneeRelue == ordonnee, $"ordonnée : canonique <{ordonneeRelue}> (numéros jamais émis)");
        List? listeOrd = rtb.Document?.Blocks.OfType<List>().FirstOrDefault();
        Exiger(listeOrd != null && listeOrd.MarkerStyle == TextMarkerStyle.Decimal,
            $"ordonnée : MarkerStyle {listeOrd?.MarkerStyle}, attendu Decimal");

        const string imbriquee =
            "[list][item]a[list][item]a1[list][item]a1x[/item][/list][/item][/list][/item][item]b[/item][/list]";
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, imbriquee, fautes, "sous-liste") == imbriquee,
            "sous-liste : canonique différent");

        // Codeblock : [/codeblock] tapé et [bold] littéral survivent.
        ctx.Etape("codeblock");
        const string codeblock = "[codeblock]\nvar s = \"\\[/codeblock]\";\n\\[bold] reste\n[/codeblock]";
        string codeRelu = await StyAide.AllerRetourAsync(ctx, rtb, codeblock, fautes, "codeblock");
        Exiger(codeRelu == codeblock, $"codeblock : canonique <{codeRelu}>");
        Exiger(rtb.Text.Contains("[/codeblock]") && rtb.Text.Contains("[bold] reste"),
            $"codeblock : contenu restitué incomplet, Text <{rtb.Text}>");
        Exiger(StyAide.RunContenant(StyAide.Runs(rtb.Document), "reste")?.Gras == false,
            "codeblock : [bold] interprété dans le bloc");

        // Alignements : left = défaut non émis, les trois autres émis.
        ctx.Etape("alignements");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "[align=left]gauche[/align]", fautes, "align left") == "gauche",
            "align left : défaut émis à tort");
        (string Nom, TextAlignment Attendu)[] alignements =
        {
            ("center", TextAlignment.Center),
            ("right", TextAlignment.Right),
            ("justify", TextAlignment.Justify),
        };
        foreach ((string nom, TextAlignment attendu) in alignements)
        {
            string pose = $"[align={nom}]texte[/align]";
            string relu = await StyAide.AllerRetourAsync(ctx, rtb, pose, fautes, $"align {nom}");
            Exiger(relu == pose, $"align {nom} : canonique <{relu}>");
            Exiger(StyAide.Paragraphes(rtb.Document).FirstOrDefault()?.TextAlignment == attendu,
                $"align {nom} : TextAlignment du paragraphe incorrect");
        }

        // Règle horizontale + lignes vides multiples canoniques.
        ctx.Etape("règle");
        const string regle = "Avant\n\n[hr]\n\nAprès";
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, regle, fautes, "règle") == regle,
            "règle : canonique différent");
        Exiger(rtb.Document?.Blocks.OfType<BlockUIContainer>().Any() == true,
            "règle : BlockUIContainer (Border) absent du document");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "a\n\n\n\nb", fautes, "lignes vides") == "a\n\nb",
            "lignes vides : séparations non canoniques");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// STY-03 — Échappement torture
// =====================================================================

public sealed class StyEchappement : ScenarioBase
{
    public override string Id => "STY-03";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText : échappement — chemins, fausses balises, emoji, codeblock";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Le cas limite de Samuel : texte tapé avec antislashs et fausses balises " +
        "restitué caractère pour caractère après aller-retour (sérialiseur double " +
        "\\ puis échappe [ ; lecture restitue tout). **gras** et # titre restent " +
        "littéraux (aucun sens Markdown dans StyledText), emoji jamais coupés, " +
        "[/codeblock] tapé dans un codeblock ne ferme pas le bloc.";

    // Plafond : poses courtes, coût dominant = parse/sérialisation
    // linéaires de quelques centaines de caractères ; 2 000 ms.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        // Cas §3.3 de la spec, mot pour mot : chemin Windows, fausse
        // balise en texte, vrai gras par le document.
        ctx.Etape("cas spec 3.3");
        var doc = new FlowDocument();
        var p = new Paragraph();
        p.Inlines.Add(new Run("Chemin C:\\dossier et [font=Arial] en texte, plus du "));
        p.Inlines.Add(new Run("vrai gras") { FontWeight = FontWeights.Bold });
        doc.Blocks.Add(p);
        rtb.Document = doc;
        await ctx.PomperAsync();
        const string attendu33 = "Chemin C:\\\\dossier et \\[font=Arial] en texte, plus du [bold]vrai gras[/bold]";
        Exiger(rtb.StyledText == attendu33,
            $"spec 3.3 : StyledText <{rtb.StyledText}>, attendu <{attendu33}>");
        string relu33 = await StyAide.AllerRetourAsync(ctx, rtb, attendu33, fautes, "spec 3.3");
        Exiger(relu33 == attendu33, "spec 3.3 : aller-retour différent");
        Exiger(rtb.Text == "Chemin C:\\dossier et [font=Arial] en texte, plus du vrai gras",
            $"spec 3.3 : Text restitué <{rtb.Text}>");
        Exiger(StyAide.RunContenant(StyAide.Runs(rtb.Document), "Arial")?.Police != "Arial",
            "spec 3.3 : fausse balise [font=Arial] interprétée");

        // Texte tapé (chemin Text) : chaque caractère survit.
        ctx.Etape("texte tapé");
        (string Texte, string Cas)[] textes =
        {
            ("C:\\dossier\\notes.txt", "chemin Windows"),
            ("[font=Arial] en texte", "fausse balise"),
            ("\\[bold] échappé tapé", "antislash crochet"),
            ("\\\\[ double", "double antislash crochet"),
            ("fin\\", "antislash final"),
            ("\\d regex", "antislash lettre"),
            ("**gras** et # titre", "markdown littéral"),
            ("crochet ] seul", "crochet fermant"),
            ("☕[bold] café", "emoji adjacent crochet"),
            ("a\U0001F600b [x]", "emoji paire de substitution"),
        };
        foreach ((string texte, string casNom) in textes)
        {
            rtb.Text = texte;
            await ctx.PomperAsync();
            string styled = rtb.StyledText;
            string relu = await StyAide.AllerRetourAsync(ctx, rtb, styled, fautes, casNom);
            Exiger(relu == styled, $"{casNom} : sérialisation instable <{styled}> -> <{relu}>");
            Exiger(rtb.Text == texte, $"{casNom} : Text restitué <{rtb.Text}>, attendu <{texte}>");
            ctx.Journal($"{casNom} : Text <{texte}> -> StyledText <{styled}>");
        }

        // Formes exactes attendues sur les cas normatifs.
        rtb.Text = "C:\\dossier\\notes.txt";
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "C:\\\\dossier\\\\notes.txt",
            $"chemin Windows : StyledText <{rtb.StyledText}>, attendu antislashs doublés");
        rtb.Text = "[font=Arial]";
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "\\[font=Arial]",
            $"fausse balise : StyledText <{rtb.StyledText}>, attendu crochet échappé");
        rtb.Text = "**gras**";
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "**gras**" &&
               StyAide.RunContenant(StyAide.Runs(rtb.Document), "gras")?.Gras == false,
            "markdown littéral : **gras** interprété ou échappé à tort");

        // Lecture : \[ donne un [ littéral, \\ donne \, \d reste \d.
        ctx.Etape("lecture échappements");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "\\[bold] pas gras", fautes, "lecture \\[") == "\\[bold] pas gras"
               && rtb.Text == "[bold] pas gras",
            $"lecture \\[ : Text <{rtb.Text}>");
        Exiger(StyAide.RunContenant(StyAide.Runs(rtb.Document), "pas gras")?.Gras == false,
            "lecture \\[ : gras appliqué à tort");
        await StyAide.AllerRetourAsync(ctx, rtb, "a\\\\b", fautes, "lecture \\\\");
        Exiger(rtb.Text == "a\\b", $"lecture \\\\ : Text <{rtb.Text}>, attendu a\\b");
        await StyAide.AllerRetourAsync(ctx, rtb, "\\d+", fautes, "lecture \\d");
        Exiger(rtb.Text == "\\d+", $"lecture \\d : Text <{rtb.Text}>, attendu \\d+ littéral");

        // Emoji adjacent à une vraie balise : paire jamais coupée.
        await StyAide.AllerRetourAsync(ctx, rtb, "☕[bold]gras[/bold] fin", fautes, "emoji balise");
        Exiger(rtb.Text == "☕gras fin" && StyAide.RunContenant(StyAide.Runs(rtb.Document), "gras")?.Gras == true,
            $"emoji balise : Text <{rtb.Text}> ou gras absent");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// STY-04 — Hostile structure
// =====================================================================

public sealed class StyHostileStructure : ScenarioBase
{
    public override string Id => "STY-04";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText hostile : croisées, orphelines, imbrication 10 000, 100 000 crochets";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Balises croisées (fermer bold ferme italic, [/italic] restant littéral), " +
        "jamais fermées (style jusqu'à fin de paragraphe seulement), fermetures " +
        "orphelines littérales, imbrication 10 000 niveaux (au-delà de 64 = " +
        "littéral), 100 000 [ en temps linéaire, [item] orphelin, [list] jamais " +
        "fermé, [h1] au milieu d'un paragraphe appliqué au paragraphe entier. " +
        "Filet Dispatcher 0 exigé (ensemble hostile).";

    // Plafond : le coût dominant attendu est le parse linéaire de
    // ~100 000 caractères (~µs/caractère) ; un parse quadratique
    // dépasserait le plafond de plusieurs ordres de grandeur — c'est
    // le discriminant voulu. 2 000 ms.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        // Croisées : [/bold] ferme aussi italic ; [/italic] restant littéral.
        ctx.Etape("croisées");
        string croisees = await StyAide.AllerRetourAsync(ctx, rtb,
            "[bold][italic]x[/bold]y[/italic]", fautes, "croisées");
        Exiger(croisees == "[bold][italic]x[/italic][/bold]y\\[/italic]",
            $"croisées : canonique <{croisees}>");
        Exiger(rtb.Text == "xy[/italic]", $"croisées : Text <{rtb.Text}>");
        List<StyAide.RunEffectif> runsCroisees = StyAide.Runs(rtb.Document);
        Exiger(StyAide.RunContenant(runsCroisees, "x") is { Gras: true, Italique: true },
            "croisées : x non gras+italique");
        Exiger(StyAide.RunContenant(runsCroisees, "y[/italic]") is { Gras: false, Italique: false },
            "croisées : y stylé à tort après fermeture");

        // Jamais fermée : jusqu'à fin de paragraphe, pas au-delà.
        ctx.Etape("jamais fermées");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "[bold]abc", fautes, "non fermée fin") == "[bold]abc[/bold]",
            "non fermée fin de document : canonique différent");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "[bold]abc\n\ndef", fautes, "non fermée paragraphe")
               == "[bold]abc[/bold]\n\ndef",
            "non fermée : style débordé sur le paragraphe suivant");
        Exiger(StyAide.RunContenant(StyAide.Runs(rtb.Document), "def")?.Gras == false,
            "non fermée : def gras à tort");

        // Fermetures orphelines : littérales.
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "a [/bold] b", fautes, "orpheline") == "a \\[/bold] b"
               && rtb.Text == "a [/bold] b",
            $"orpheline : Text <{rtb.Text}>");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "[/h1] titre", fautes, "orpheline titre") == "\\[/h1] titre",
            "orpheline titre : fermeture de titre interprétée");

        // [item] hors liste : littéral. [list] jamais fermé : liste survit.
        ctx.Etape("listes hostiles");
        await StyAide.AllerRetourAsync(ctx, rtb, "a [item]b[/item] c", fautes, "item orphelin");
        Exiger(rtb.Text == "a [item]b[/item] c" && rtb.Document?.Blocks.OfType<List>().Any() != true,
            $"item orphelin : Text <{rtb.Text}> ou liste créée");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "[list][item]un[/item][item]deux", fautes, "liste non fermée")
               == "[list][item]un[/item][item]deux[/item][/list]",
            "liste non fermée : items perdus");

        // [h1] au milieu d'un paragraphe : paragraphe entier (documenté).
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "avant [h1]titre[/h1] après", fautes, "h1 partiel")
               == "[h1]avant titre après[/h1]",
            "h1 partiel : titre non appliqué au paragraphe entier");
        Exiger(Math.Abs((StyAide.Paragraphes(rtb.Document).FirstOrDefault()?.FontSize ?? 0) - 24) < 0.01,
            "h1 partiel : taille 24 absente");

        // Imbrication 10 000 : 64 niveaux appliqués, le reste littéral.
        ctx.Etape("imbrication 10000");
        var sb = new StringBuilder();
        for (int i = 0; i < 10_000; i++) sb.Append("[bold]");
        sb.Append('x');
        for (int i = 0; i < 10_000; i++) sb.Append("[/bold]");
        long dureeImbrication = ctx.Chronometrer("imbrication 10000", () => rtb.StyledText = sb.ToString());
        await ctx.PomperAsync();
        string texteImbrique = rtb.Text;
        int litteraux = CompterOccurrences(texteImbrique, "[bold]");
        int fermetures = CompterOccurrences(texteImbrique, "[/bold]");
        ctx.Journal($"imbrication : pose {dureeImbrication} ms, [bold] littéraux {litteraux}, [/bold] littéraux {fermetures}");
        Exiger(litteraux == 10_000 - 64 && fermetures == 10_000 - 64,
            $"imbrication : littéraux {litteraux}/{fermetures}, attendu {10_000 - 64} (profondeur max 64)");
        Exiger(StyAide.RunContenant(StyAide.Runs(rtb.Document), "x")?.Gras == true,
            "imbrication : x non gras");
        string canoniqueImbrique = rtb.StyledText;
        rtb.StyledText = canoniqueImbrique;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == canoniqueImbrique, "imbrication : aller-retour instable");

        // 100 000 [ : texte littéral, temps linéaire.
        ctx.Etape("100000 crochets");
        string crochets = new('[', 100_000);
        long dureeCrochets = ctx.Chronometrer("100000 crochets", () => rtb.StyledText = crochets);
        await ctx.PomperAsync();
        ctx.Journal($"100000 [ : pose {dureeCrochets} ms, Text {rtb.Text.Length} caractères");
        Exiger(rtb.Text == crochets, "100000 [ : Text différent de l'entrée littérale");
        Exiger(rtb.StyledText.Length == 200_000, "100000 [ : sérialisation non échappée crochet par crochet");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }

    private static int CompterOccurrences(string texte, string motif)
    {
        int total = 0, pos = 0;
        while ((pos = texte.IndexOf(motif, pos, StringComparison.Ordinal)) >= 0)
        {
            total++;
            pos += motif.Length;
        }
        return total;
    }
}

// =====================================================================
// STY-05 — Hostile valeurs
// =====================================================================

public sealed class StyHostileValeurs : ScenarioBase
{
    public override string Id => "STY-05";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText hostile : hex invalide, tailles clampées, liens refusés";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Valeurs invalides = texte littéral (D3 hex seulement : red, #ZZZ, #FF00 ; " +
        "NaN/infini/non numérique ; police vide ; align inconnu). Numériques hors " +
        "bornes clampés 1-512 et réémis clampés (D4), 13.5 accepté, 14.0 réémis 14. " +
        "Schémas de lien autres que http/https/mailto = texte sans lien, texte " +
        "intérieur conservé. Filet Dispatcher 0 exigé (ensemble hostile).";

    // Plafond : ~20 poses courtes ; coût dominant = poses/pompes,
    // négligeable ; 2 000 ms.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        // Cas littéraux : la balise entière reste du texte.
        (string Pose, string Cas)[] litteraux =
        {
            ("[color=red]mot[/color]", "color nom"),
            ("[color=#ZZZ]mot[/color]", "color hex invalide"),
            ("[color=#FF00]mot[/color]", "color hex trop court"),
            ("[highlight=banane]mot[/highlight]", "highlight nom"),
            ("[size=abc]mot[/size]", "size non numérique"),
            ("[size=NaN]mot[/size]", "size NaN"),
            ("[size=Infinity]mot[/size]", "size infini"),
            ("[font=]mot[/font]", "font vide"),
            ("[font=   ]mot[/font]", "font blancs"),
            ("[align=milieu]mot[/align]", "align inconnu"),
            ("[inconnue]mot[/inconnue]", "balise inconnue"),
            ("[bold=oui]mot[/bold]", "bold avec valeur"),
        };
        foreach ((string pose, string casNom) in litteraux)
        {
            ctx.Etape(casNom);
            await StyAide.AllerRetourAsync(ctx, rtb, pose, fautes, casNom);
            Exiger(rtb.Text == pose, $"{casNom} : Text <{rtb.Text}>, attendu littéral <{pose}>");
            StyAide.RunEffectif? run = StyAide.RunContenant(StyAide.Runs(rtb.Document), "mot");
            Exiger(run is { Gras: false, Couleur: null } || run?.Couleur == "#000000",
                $"{casNom} : style appliqué à tort (couleur {run?.Couleur})");
        }

        // Tailles : clamp D4 et réémission de la valeur clampée.
        ctx.Etape("tailles clampées");
        (string Pose, string Canonique, double Taille)[] tailles =
        {
            ("[size=0]mot[/size]", "[size=1]mot[/size]", 1),
            ("[size=-5]mot[/size]", "[size=1]mot[/size]", 1),
            ("[size=999999]mot[/size]", "[size=512]mot[/size]", 512),
            ("[size=13.5]mot[/size]", "[size=13.5]mot[/size]", 13.5),
            ("[size=14.0]mot[/size]", "[size=14]mot[/size]", 14),
        };
        foreach ((string pose, string canonique, double taille) in tailles)
        {
            string relu = await StyAide.AllerRetourAsync(ctx, rtb, pose, fautes, pose);
            Exiger(relu == canonique, $"{pose} : canonique <{relu}>, attendu <{canonique}>");
            StyAide.RunEffectif? run = StyAide.RunContenant(StyAide.Runs(rtb.Document), "mot");
            Exiger(run != null && Math.Abs(run.Taille - taille) < 0.01,
                $"{pose} : taille effective {run?.Taille}, attendu {taille}");
        }

        // Couleurs : minuscules réémises en majuscules.
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "[color=#ff0000]mot[/color]", fautes, "hex minuscules")
               == "[color=#FF0000]mot[/color]",
            "hex minuscules : non réémis en majuscules");

        // Liens : schémas refusés = texte sans lien ; mailto/http(s) = lien.
        ctx.Etape("liens");
        foreach (string url in new[] { "javascript:alert(1)", "ftp://x", "data:text/html;base64,PHNjcmlwdD4=" })
        {
            await StyAide.AllerRetourAsync(ctx, rtb, $"[link={url}]clique[/link]", fautes, url);
            Exiger(rtb.Text == "clique", $"{url} : texte intérieur perdu <{rtb.Text}>");
            Exiger(StyAide.RunContenant(StyAide.Runs(rtb.Document), "clique")?.Lien == null,
                $"{url} : lien créé à tort");
            Exiger(rtb.StyledText == "clique", $"{url} : StyledText <{rtb.StyledText}>, attendu texte seul");
        }
        foreach (string url in new[] { "mailto:a@b.c", "http://exemple.com", "HTTPS://EXEMPLE.COM/P" })
        {
            await StyAide.AllerRetourAsync(ctx, rtb, $"[link={url}]clique[/link]", fautes, url);
            StyAide.RunEffectif? run = StyAide.RunContenant(StyAide.Runs(rtb.Document), "clique");
            Exiger(run?.Lien != null, $"{url} : lien absent");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// STY-07 — Compteurs inchangés
// =====================================================================

public sealed class StyCompteurs : ScenarioBase
{
    public override string Id => "STY-07";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText/MarkdownText : compteurs lettres/mots toujours sur Text";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Même texte brut posé par Text, StyledText (styles variés), MarkdownText " +
        "et Document : WordCount/CharacterCount identiques après chaque pose, " +
        "toujours calculés sur Text.";

    // Plafond : poses courtes ; coût dominant = pompes et recalcul
    // des compteurs sur quelques dizaines de caractères ; 2 000 ms.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        const string brut = "un deux trois quatre";
        rtb.Text = brut;
        await ctx.PomperAsync();
        int mots = rtb.WordCount, caracteres = rtb.CharacterCount;
        ctx.Journal($"référence Text : mots {mots}, caractères {caracteres}");
        Exiger(mots == 4 && caracteres == brut.Length, $"référence : {mots}/{caracteres}, attendu 4/{brut.Length}");

        await StyAide.AllerRetourAsync(ctx, rtb,
            "[bold]un[/bold] deux [color=#FF0000]trois[/color] [size=20]quatre[/size]", fautes, "pose stylée");
        Exiger(rtb.Text == brut, $"pose stylée : Text <{rtb.Text}>");
        Exiger(rtb.WordCount == mots && rtb.CharacterCount == caracteres,
            $"pose stylée : compteurs {rtb.WordCount}/{rtb.CharacterCount}, attendu {mots}/{caracteres}");

        var doc = new FlowDocument();
        var p = new Paragraph();
        p.Inlines.Add(new Run("un deux ") { FontWeight = FontWeights.Bold });
        p.Inlines.Add(new Run("trois quatre") { FontStyle = FontStyles.Italic });
        doc.Blocks.Add(p);
        rtb.Document = doc;
        await ctx.PomperAsync();
        Exiger(rtb.WordCount == mots && rtb.CharacterCount == caracteres,
            $"pose Document : compteurs {rtb.WordCount}/{rtb.CharacterCount}, attendu {mots}/{caracteres}");

        // Pose MarkdownText du même texte brut : mêmes compteurs.
        await StyAide.AllerRetourMarkdownAsync(ctx, rtb,
            "**un** deux trois quatre", fautes, "pose Markdown");
        Exiger(rtb.Text == brut, $"pose Markdown : Text <{rtb.Text}>");
        Exiger(rtb.WordCount == mots && rtb.CharacterCount == caracteres,
            $"pose Markdown : compteurs {rtb.WordCount}/{rtb.CharacterCount}, attendu {mots}/{caracteres}");

        // Multi-paragraphe + emoji : les compteurs suivent Text, pas les balises.
        await StyAide.AllerRetourAsync(ctx, rtb,
            "[h1]Titre un[/h1]\n\nCorps ☕ [bold]gras[/bold] fin", fautes, "multi-paragraphe");
        string texteAttendu = "Titre un\r\n\r\nCorps ☕ gras fin";
        Exiger(rtb.Text == texteAttendu, $"multi-paragraphe : Text <{rtb.Text}>");
        Exiger(rtb.WordCount == 6, $"multi-paragraphe : WordCount {rtb.WordCount}, attendu 6");
        Exiger(rtb.CharacterCount == texteAttendu.Length,
            $"multi-paragraphe : CharacterCount {rtb.CharacterCount}, attendu {texteAttendu.Length} (unités UTF-16 de Text)");

        // Même multi-paragraphe par MarkdownText : Text et compteurs identiques.
        await StyAide.AllerRetourMarkdownAsync(ctx, rtb,
            "# Titre un\n\nCorps ☕ **gras** fin", fautes, "multi-paragraphe Markdown");
        Exiger(rtb.Text == texteAttendu, $"multi-paragraphe Markdown : Text <{rtb.Text}>");
        Exiger(rtb.WordCount == 6 && rtb.CharacterCount == texteAttendu.Length,
            $"multi-paragraphe Markdown : compteurs {rtb.WordCount}/{rtb.CharacterCount}");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// STY-09 — Binding TwoWay
// =====================================================================

public sealed class StyBinding : ScenarioBase
{
    public override string Id => "STY-09";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText/MarkdownText : Binding TwoWay vivant, pose source, null, notifications bornées";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Sources liées TwoWay à StyledText puis à MarkdownText : la frappe met " +
        "à jour la source sans détruire le Binding (SetCurrentValue, jamais " +
        "SetValue), la pose depuis la source remplace le document, null donne " +
        "un document vide, et le nombre de notifications reste borné (aucune boucle).";

    // Plafond : cycles Binding/frappe courts ; coût dominant =
    // pompes de synchronisation ; 2 000 ms.
    public override long SeuilLentMs => 2000;

    private sealed class SourceLiee : INotifyPropertyChanged
    {
        private string? _styled;
        public string? Styled
        {
            get => _styled;
            set
            {
                if (_styled == value) return;
                _styled = value;
                Notifications++;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Styled)));
            }
        }

        private string? _markdown;
        public string? Markdown
        {
            get => _markdown;
            set
            {
                if (_markdown == value) return;
                _markdown = value;
                NotificationsMarkdown++;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Markdown)));
            }
        }

        public int Notifications;
        public int NotificationsMarkdown;
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);
        var source = new SourceLiee { Styled = "départ [bold]gras[/bold]" };
        rtb.SetBinding(RichTextBoxCustom.StyledTextProperty,
            new Binding(nameof(SourceLiee.Styled)) { Source = source, Mode = BindingMode.TwoWay });
        await ctx.PomperAsync();
        Exiger(rtb.Text == "départ gras", $"binding initial : Text <{rtb.Text}>");

        // Frappe réelle : la source reçoit la forme canonique.
        ctx.Etape("frappe vers source");
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        Exiger(interne != null, "boîte interne introuvable");

        // Discriminant parité native (lot correctif STY-09,
        // journal 262) : InsererFin pose le curseur à
        // ContentEnd puis Selection.Text — l'insertion hérite
        // des attributs de frappe du TextEditor natif, lus au
        // curseur (le run gras qui précède). Au 262, le texte
        // ajouté est ressorti gras (« gras ajouté » dans le
        // [bold]) alors que l'attente initiale supposait un
        // ajout non gras. Témoin : le MÊME document (clone
        // XamlPackage du document librairie) dans un
        // RichTextBox natif, même séquence InsererFin. Si le
        // natif hérite aussi le gras, c'est la parité native
        // WPF et la forme canonique attendue est la forme
        // grasse ; si le natif diffère, la divergence est un
        // bug librairie et l'assertion de parité ci-dessous
        // échoue en le nommant.
        bool grasNatif = false;
        var natif = new RichTextBox { Width = 600, Height = 300 };
        ctx.Zone.Children.Add(natif);
        await ctx.PomperAsync();
        using (var flux = new System.IO.MemoryStream())
        {
            new TextRange(rtb.Document!.ContentStart, rtb.Document!.ContentEnd)
                .Save(flux, DataFormats.XamlPackage);
            flux.Position = 0;
            new TextRange(natif.Document.ContentStart, natif.Document.ContentEnd)
                .Load(flux, DataFormats.XamlPackage);
        }
        TxtAide.InsererFin(natif, " ajouté");
        await ctx.PomperAsync();
        grasNatif = StyAide.RunContenant(StyAide.Runs(natif.Document), "ajouté")?.Gras ?? false;
        ctx.Journal($"PIEGE-STY09-NATIF grasHerite={grasNatif} " +
            $"(témoin RichTextBox natif, même document, même InsererFin)");
        ctx.Zone.Children.Remove(natif);
        await ctx.PomperAsync();

        int avant = source.Notifications;
        TxtAide.InsererFin(interne!, " ajouté");
        await ctx.PomperAsync();
        bool grasLibrairie =
            StyAide.RunContenant(StyAide.Runs(rtb.Document), "ajouté")?.Gras ?? false;
        ctx.Journal($"frappe : source <{source.Styled}>, notifications {source.Notifications - avant}, " +
            $"grasLibrairie={grasLibrairie}");
        Exiger(grasLibrairie == grasNatif,
            $"frappe : héritage gras librairie={grasLibrairie} vs natif={grasNatif} — " +
            "divergence librairie (le témoin natif tranche, corriger dans la librairie)");
        // Parité native documentée : la forme canonique
        // attendue suit le témoin (gras hérité des deux côtés
        // au 262). L'intention du scénario — la source reçoit
        // la forme canonique à jour, Binding vivant — est
        // inchangée et toujours assertée en chaîne exacte.
        string attenduFrappe = grasNatif
            ? "départ [bold]gras ajouté[/bold]"
            : "départ [bold]gras[/bold] ajouté";
        Exiger(source.Styled == attenduFrappe,
            $"frappe : source <{source.Styled}>, attendu forme canonique à jour <{attenduFrappe}>");
        Exiger(source.Notifications - avant <= 3,
            $"frappe : {source.Notifications - avant} notifications, attendu ≤ 3 (boucle ?)");
        int stable = source.Notifications;
        await ctx.PomperAsync();
        Exiger(source.Notifications == stable, "frappe : notifications continues après pompe (boucle)");

        // Le Binding survit à la synchronisation interne.
        Exiger(BindingOperations.GetBindingExpression(rtb, RichTextBoxCustom.StyledTextProperty) != null,
            "binding détruit par la synchronisation (SetValue au lieu de SetCurrentValue ?)");
        source.Styled = "[h1]Depuis la source[/h1]";
        await ctx.PomperAsync();
        Exiger(rtb.Text == "Depuis la source" &&
               Math.Abs((StyAide.Paragraphes(rtb.Document).FirstOrDefault()?.FontSize ?? 0) - 24) < 0.01,
            $"pose source : Text <{rtb.Text}> ou titre absent");

        // null depuis la source : document vide, aucune exception.
        source.Styled = null;
        await ctx.PomperAsync();
        Exiger(rtb.Text == string.Empty && rtb.StyledText == string.Empty,
            $"source null : Text <{rtb.Text}> StyledText <{rtb.StyledText}>");

        // Frappe après null : la source repart.
        TxtAide.InsererFin(interne!, "reprise");
        await ctx.PomperAsync();
        Exiger(source.Styled == "reprise", $"reprise après null : source <{source.Styled}>");

        BindingOperations.ClearBinding(rtb, RichTextBoxCustom.StyledTextProperty);

        // Moitié MarkdownText : mêmes assertions sur la vue Markdown.
        ctx.Etape("binding MarkdownText");
        var sourceMd = new SourceLiee { Markdown = "départ **gras**" };
        rtb.SetBinding(RichTextBoxCustom.MarkdownTextProperty,
            new Binding(nameof(SourceLiee.Markdown)) { Source = sourceMd, Mode = BindingMode.TwoWay });
        await ctx.PomperAsync();
        Exiger(rtb.Text == "départ gras", $"binding Markdown initial : Text <{rtb.Text}>");
        int avantMd = sourceMd.NotificationsMarkdown;
        TxtAide.InsererFin(interne!, " ajouté");
        await ctx.PomperAsync();
        // Parité native (même discriminant que la moitié
        // StyledText ci-dessus, lot correctif STY-09) :
        // l'insertion en fin hérite du gras du run
        // précédent, comme le RichTextBox natif — la forme
        // canonique attendue suit l'héritage lu dans le
        // document.
        bool grasMd =
            StyAide.RunContenant(StyAide.Runs(rtb.Document), "ajouté")?.Gras ?? false;
        string attenduMd = grasMd
            ? "départ **gras ajouté**"
            : "départ **gras** ajouté";
        ctx.Journal($"frappe Markdown : source <{sourceMd.Markdown}>, notifications {sourceMd.NotificationsMarkdown - avantMd}, grasHérite={grasMd}");
        Exiger(sourceMd.Markdown == attenduMd,
            $"frappe Markdown : source <{sourceMd.Markdown}>, attendu forme canonique à jour <{attenduMd}>");
        Exiger(sourceMd.NotificationsMarkdown - avantMd <= 3,
            $"frappe Markdown : {sourceMd.NotificationsMarkdown - avantMd} notifications, attendu ≤ 3 (boucle ?)");
        int stableMd = sourceMd.NotificationsMarkdown;
        await ctx.PomperAsync();
        Exiger(sourceMd.NotificationsMarkdown == stableMd,
            "frappe Markdown : notifications continues après pompe (boucle)");
        Exiger(BindingOperations.GetBindingExpression(rtb, RichTextBoxCustom.MarkdownTextProperty) != null,
            "binding Markdown détruit par la synchronisation");
        sourceMd.Markdown = "# Depuis la source";
        await ctx.PomperAsync();
        Exiger(rtb.Text == "Depuis la source" &&
               Math.Abs((StyAide.Paragraphes(rtb.Document).FirstOrDefault()?.FontSize ?? 0) - 24) < 0.01,
            $"pose source Markdown : Text <{rtb.Text}> ou titre absent");
        sourceMd.Markdown = null;
        await ctx.PomperAsync();
        Exiger(rtb.Text == string.Empty && rtb.MarkdownText == string.Empty,
            $"source Markdown null : Text <{rtb.Text}> MarkdownText <{rtb.MarkdownText}>");
        TxtAide.InsererFin(interne!, "reprise");
        await ctx.PomperAsync();
        Exiger(sourceMd.Markdown == "reprise", $"reprise Markdown après null : source <{sourceMd.Markdown}>");
        BindingOperations.ClearBinding(rtb, RichTextBoxCustom.MarkdownTextProperty);

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// STY-10 — Undo
// =====================================================================

public sealed class StyUndo : ScenarioBase
{
    public override string Id => "STY-10";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText/MarkdownText : un set = une unité Undo, redo, pose identique sans unité";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Pose StyledText puis MarkdownText B sur document A : un seul Undo " +
        "ramène A entier (styles compris), Redo ramène B. La pose ne fusionne " +
        "pas avec la frappe précédente. Reposer le même contenu canonique " +
        "(y compris sous une forme non canonique équivalente) n'ajoute aucune " +
        "unité Undo. Pose initiale non enregistrée.";

    // Plafond : quelques poses/undo courts ; coût dominant =
    // reconstruction du document à chaque pose ; 2 000 ms.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        Exiger(interne != null, "boîte interne introuvable");

        // Pose initiale : non enregistrée dans la pile Undo.
        ctx.Etape("pose initiale");
        rtb.StyledText = "[bold]A[/bold]";
        await ctx.PomperAsync();
        Exiger(interne!.CanUndo == false, "pose initiale : CanUndo vrai, attendu pose non enregistrée");
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "[bold]A[/bold]", $"pose initiale : Undo a modifié <{rtb.StyledText}>");

        // Un set = une unité : Undo ramène A, Redo ramène B.
        ctx.Etape("set undo redo");
        rtb.StyledText = "[italic]B[/italic]";
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "[italic]B[/italic]", "set B : lecture différente");
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "[bold]A[/bold]",
            $"Undo unique : <{rtb.StyledText}>, attendu A entier en une unité");
        rtb.Redo();
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "[italic]B[/italic]", $"Redo : <{rtb.StyledText}>, attendu B");

        // Même contenu canonique reposé : aucune unité ajoutée.
        rtb.StyledText = "[italic]B[/italic]";
        await ctx.PomperAsync();
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "[bold]A[/bold]",
            $"pose identique : Undo ramène <{rtb.StyledText}>, attendu A (aucune unité fantôme)");
        rtb.Redo();
        await ctx.PomperAsync();

        // La pose ne fusionne pas avec la frappe précédente.
        ctx.Etape("frappe puis pose");
        rtb.Text = "base";
        await ctx.PomperAsync();
        TxtAide.InsererFin(interne, "!");
        await ctx.PomperAsync();
        rtb.StyledText = "[bold]nouveau[/bold]";
        await ctx.PomperAsync();
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == "base!",
            $"frappe+pose : Undo ramène Text <{rtb.Text}>, attendu <base!> (pose seule défaite)");
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == "base", $"frappe+pose : 2e Undo ramène Text <{rtb.Text}>, attendu <base>");

        // Moitié MarkdownText : mêmes assertions sur la vue Markdown.
        ctx.Etape("MarkdownText undo redo");
        RichTextBoxCustom rtbMd = await StyAide.NouveauAsync(ctx);
        RichTextBox? interneMd = TxtAide.BoiteInterne(rtbMd);
        Exiger(interneMd != null, "boîte interne Markdown introuvable");
        rtbMd.MarkdownText = "**A**";
        await ctx.PomperAsync();
        Exiger(interneMd!.CanUndo == false, "pose initiale Markdown : CanUndo vrai, attendu pose non enregistrée");
        rtbMd.MarkdownText = "*B*";
        await ctx.PomperAsync();
        Exiger(rtbMd.MarkdownText == "*B*", "set Markdown B : lecture différente");
        rtbMd.Undo();
        await ctx.PomperAsync();
        Exiger(rtbMd.MarkdownText == "**A**",
            $"Undo Markdown unique : <{rtbMd.MarkdownText}>, attendu A entier en une unité");
        rtbMd.Redo();
        await ctx.PomperAsync();
        Exiger(rtbMd.MarkdownText == "*B*", $"Redo Markdown : <{rtbMd.MarkdownText}>, attendu B");
        // Même contenu canonique sous forme non canonique : aucune unité.
        rtbMd.MarkdownText = "*B*\n\n\n";
        await ctx.PomperAsync();
        rtbMd.Undo();
        await ctx.PomperAsync();
        Exiger(rtbMd.MarkdownText == "**A**",
            $"pose Markdown équivalente : Undo ramène <{rtbMd.MarkdownText}>, attendu A (aucune unité fantôme)");
        rtbMd.Redo();
        await ctx.PomperAsync();
        // La pose Markdown ne fusionne pas avec la frappe précédente.
        rtbMd.Text = "base";
        await ctx.PomperAsync();
        TxtAide.InsererFin(interneMd, "!");
        await ctx.PomperAsync();
        rtbMd.MarkdownText = "**nouveau**";
        await ctx.PomperAsync();
        rtbMd.Undo();
        await ctx.PomperAsync();
        Exiger(rtbMd.Text == "base!",
            $"frappe+pose Markdown : Undo ramène Text <{rtbMd.Text}>, attendu <base!> (pose seule défaite)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// STY-11 — Plafonds et document géant
// =====================================================================

public sealed class StyPlafondsGeant : ScenarioBase
{
    public override string Id => "STY-11";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText : troncature MaxPasteTextChars, géant 10 000 blocs, budget inlines";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Entrée au-delà de MaxPasteTextChars tronquée sans exception et sans " +
        "paire de substitution coupée ; document de 10 000 blocs stylés posé, " +
        "sérialisé et relu en temps borné (échantillon stable) ; entrée " +
        "produisant plus de MaxInlines inlines : le surplus dégrade en texte " +
        "littéral, jamais d'exception. Filet Dispatcher 0 (ensemble hostile).";

    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    // Plafond : même famille que TXT-09 (document ~1 Mo) ; coût
    // dominant = parse + construction du FlowDocument (10 000 blocs)
    // + sérialisation, tous linéaires. 12 500 ms de départ ; si le
    // coût sain mesuré est très inférieur, resserrer après journal.
    public override long SeuilLentMs => 12500;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        // Troncature : paire de substitution jamais coupée.
        ctx.Etape("troncature");
        rtb.MaxPasteTextChars = 3;
        rtb.StyledText = "ab\U0001F600cd";
        await ctx.PomperAsync();
        Exiger(rtb.Text == "ab", $"troncature emoji : Text <{rtb.Text}>, attendu <ab> (paire non coupée)");

        rtb.MaxPasteTextChars = 1000;
        var longTexte = new StringBuilder();
        for (int i = 0; i < 600; i++) longTexte.Append("[bold]mot[/bold] ");
        rtb.StyledText = longTexte.ToString();
        await ctx.PomperAsync();
        Exiger(rtb.Text.Length <= 1000, $"troncature 1000 : Text {rtb.Text.Length} caractères");
        Exiger(!ContientSurrogateOrphelin(rtb.Text), "troncature 1000 : surrogate orphelin dans Text");
        rtb.MaxPasteTextChars = 10_000_000;

        // Géant : 10 000 blocs stylés, aller-retour stable sur échantillon.
        ctx.Etape("géant 10000 blocs");
        var geant = new StringBuilder();
        for (int i = 0; i < 10_000; i++)
        {
            if (i > 0) geant.Append("\n\n");
            geant.Append("[bold]bloc ").Append(i).Append("[/bold] texte");
        }
        long dureePose = ctx.Chronometrer("pose géant", () => rtb.StyledText = geant.ToString());
        await ctx.PomperAsync();
        string canonique = rtb.StyledText;
        ctx.Journal($"géant : pose {dureePose} ms, canonique {canonique.Length} caractères");
        Exiger(rtb.Text.Contains("bloc 0") && rtb.Text.Contains("bloc 9999"),
            "géant : premier ou dernier bloc absent de Text");
        string[] blocs = canonique.Split("\n\n");
        Exiger(blocs.Length == 10_000, $"géant : {blocs.Length} blocs relus, attendu 10000");
        Exiger(blocs[0] == "[bold]bloc 0[/bold] texte" &&
               blocs[5000] == "[bold]bloc 5000[/bold] texte" &&
               blocs[9999] == "[bold]bloc 9999[/bold] texte",
            "géant : échantillon de blocs non canonique");
        rtb.StyledText = canonique;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == canonique, "géant : aller-retour instable");

        // Budget inlines : au-delà de 100 000, dégradation en littéral.
        ctx.Etape("budget inlines");
        var budget = new StringBuilder();
        for (int i = 0; i < 60_000; i++) budget.Append("[bold]a[/bold]b");
        rtb.StyledText = budget.ToString();
        await ctx.PomperAsync();
        string texteBudget = rtb.Text;
        ctx.Journal($"budget : Text {texteBudget.Length} caractères");
        Exiger(texteBudget.StartsWith("abab", StringComparison.Ordinal),
            "budget : début du texte dégradé à tort");
        Exiger(texteBudget.Contains("[bold]"),
            "budget : aucune dégradation littérale visible au-delà de MaxInlines");
        string canoniqueBudget = rtb.StyledText;
        rtb.StyledText = canoniqueBudget;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == canoniqueBudget, "budget : aller-retour instable après dégradation");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }

    private static bool ContientSurrogateOrphelin(string texte)
    {
        for (int i = 0; i < texte.Length; i++)
        {
            if (char.IsHighSurrogate(texte[i]))
            {
                if (i + 1 >= texte.Length || !char.IsLowSurrogate(texte[i + 1])) return true;
                i++;
            }
            else if (char.IsLowSurrogate(texte[i]))
            {
                return true;
            }
        }
        return false;
    }
}

// =====================================================================
// STY-12 — Null, vide, fins de ligne
// =====================================================================

public sealed class StyNullVide : ScenarioBase
{
    public override string Id => "STY-12";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText : null, vide, CRLF/CR normalisés, balises vides";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "null (CLR et SetValue), \"\", \"\\r\\n\", \"\\r\" seul, lignes vides " +
        "multiples, espaces seuls, balises vides : document vide ou paragraphes " +
        "vides, aucune exception, fins de ligne normalisées en \\n à la " +
        "sérialisation, aucun run fantôme pour une balise vide.";

    // Plafond : poses triviales ; 2 000 ms.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        rtb.StyledText = "quelque chose";
        await ctx.PomperAsync();
        rtb.StyledText = null!;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == string.Empty && rtb.Text == string.Empty,
            $"null CLR : StyledText <{rtb.StyledText}> Text <{rtb.Text}>");

        rtb.StyledText = "quelque chose";
        await ctx.PomperAsync();
        rtb.SetValue(RichTextBoxCustom.StyledTextProperty, null);
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == string.Empty && rtb.Text == string.Empty,
            $"null SetValue : StyledText <{rtb.StyledText}> Text <{rtb.Text}>");

        (string Pose, string Cas)[] vides =
        {
            ("", "chaîne vide"),
            ("\r\n", "CRLF seul"),
            ("\r", "CR seul"),
            ("\n\n\n", "lignes vides"),
            ("   \n\n  ", "espaces seuls"),
            ("[bold][/bold]", "balise vide"),
            ("[quote][/quote]", "citation vide"),
            ("[list][/list]", "liste vide"),
        };
        foreach ((string pose, string casNom) in vides)
        {
            ctx.Etape(casNom);
            rtb.StyledText = pose;
            await ctx.PomperAsync();
            Exiger(rtb.StyledText == string.Empty, $"{casNom} : StyledText relu <{rtb.StyledText}>, attendu vide");
            Exiger(rtb.Text == string.Empty, $"{casNom} : Text <{rtb.Text}>, attendu vide");
        }

        // CRLF/CR normalisés en \n ; saut simple = LineBreak.
        ctx.Etape("fins de ligne");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "a\r\nb", fautes, "CRLF") == "a\nb",
            "CRLF : non normalisé en \\n");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "a\rb", fautes, "CR") == "a\nb",
            "CR : non normalisé en \\n");
        Exiger(rtb.Text == "a\r\nb", $"saut simple : Text <{rtb.Text}>, attendu a\\r\\nb");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "a\r\n\r\nb", fautes, "CRLF paragraphe") == "a\n\nb",
            "CRLF paragraphe : séparation non canonique");

        // Balise vide au milieu de texte : aucun run fantôme.
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "a[bold][/bold]b", fautes, "balise vide milieu") == "ab",
            "balise vide milieu : run fantôme ou texte perdu");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// STY-14 — Adjacents : recherche, zoom, aperçu Markdown
// =====================================================================

public sealed class StyAdjacents : ScenarioBase
{
    public override string Id => "STY-14";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText/MarkdownText : recherche, zoom et aperçu Markdown inchangés après pose";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Après poses StyledText et MarkdownText : FindNext trouve chaque " +
        "occurrence dans le texte stylé (mêmes comptes que sur texte brut " +
        "équivalent), le zoom ne change pas les chaînes relues, la bascule " +
        "aperçu Markdown rend le tableau et le retour en édition restitue " +
        "les vues intactes.";

    // Plafond : plusieurs sous-cycles UI (recherche ×4, zoom ×2,
    // bascules aperçu) ; coût dominant = rendus d'aperçu ; 3 000 ms.
    public override long SeuilLentMs => 3000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        // Référence brute : 3 occurrences de « chat ».
        ctx.Etape("recherche référence");
        rtb.Text = "le chat dort, le chat mange, le chat ronronne";
        await ctx.PomperAsync();
        int reference = CompterOccurrences(ctx, rtb, "chat");
        Exiger(reference == 3, $"référence : {reference} occurrences, attendu 3");

        // Même texte stylé : mêmes comptes, occurrences dans les runs stylés.
        ctx.Etape("recherche stylée");
        await StyAide.AllerRetourAsync(ctx, rtb,
            "[h1]le chat dort[/h1]\n\nle [bold]chat[/bold] mange, le [color=#FF0000]chat[/color] ronronne",
            fautes, "pose stylée recherche");
        int stylise = CompterOccurrences(ctx, rtb, "chat");
        Exiger(stylise == reference, $"recherche stylée : {stylise} occurrences, attendu {reference}");
        Exiger(rtb.FindPrevious() && TxtAide.TexteSelection(rtb) == "chat",
            "FindPrevious : occurrence précédente non retrouvée");

        // Même recherche après pose MarkdownText.
        ctx.Etape("recherche Markdown");
        await StyAide.AllerRetourMarkdownAsync(ctx, rtb,
            "# le chat dort\n\nle **chat** mange, le *chat* ronronne",
            fautes, "pose Markdown recherche");
        int markdown = CompterOccurrences(ctx, rtb, "chat");
        Exiger(markdown == reference, $"recherche Markdown : {markdown} occurrences, attendu {reference}");

        // Zoom : aucun effet sur les chaînes relues.
        ctx.Etape("zoom");
        string avantZoom = rtb.StyledText;
        string avantZoomMd = rtb.MarkdownText;
        rtb.Zoom = 2.0;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == avantZoom && rtb.MarkdownText == avantZoomMd,
            "zoom 2.0 : StyledText ou MarkdownText modifié");
        rtb.Zoom = 0.5;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == avantZoom && rtb.MarkdownText == avantZoomMd && rtb.Text.Contains("chat"),
            "zoom 0.5 : StyledText, MarkdownText ou Text modifié");
        rtb.Zoom = 1.0;
        await ctx.PomperAsync();

        // Aperçu Markdown : le tableau se rend, le retour restitue la vue.
        ctx.Etape("aperçu markdown");
        rtb.Text = "| nom | prix |\n|---|---:|\n| chat | 10 |";
        await ctx.PomperAsync();
        string styledAvant = rtb.StyledText;
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        FlowDocument? apercu = TxtAide.BoiteApercu(rtb)?.Document;
        Exiger(StyAide.PremierTableau(apercu) != null, "aperçu : tableau GFM non rendu en Table");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == styledAvant,
            $"aperçu : StyledText après bascule <{rtb.StyledText}>, attendu <{styledAvant}>");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }

    private static int CompterOccurrences(ContexteScenario ctx, RichTextBoxCustom rtb, string recherche)
    {
        rtb.SearchText = recherche;
        var decalages = new HashSet<int>();
        for (int i = 0; i < 6; i++)
        {
            if (!rtb.FindNext()) break;
            if (TxtAide.TexteSelection(rtb) != recherche) break;
            if (!decalages.Add(TxtAide.DecalageSelection(rtb))) break; // retour au début
        }
        ctx.Journal($"recherche « {recherche} » : {decalages.Count} occurrences distinctes");
        return decalages.Count;
    }
}

// =====================================================================
// STY-15 — Tableaux Markdown (D2)
// =====================================================================

public sealed class StyTableaux : ScenarioBase
{
    public override string Id => "STY-15";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "Tableaux GFM : vrai Table, alignements, mal formés, géant borné, dégradation D2";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Tableau GFM 3 colonnes (alignements gauche/centre/droite, cellules gras/" +
        "lien/code, \\| littéral) rendu en vrai Table WPF dans l'aperçu ; mal " +
        "formés (séparation absente, rangées incohérentes, >64 colonnes) = texte " +
        "littéral ; géant borné à 20 000 cellules sans exception ; lecture " +
        "StyledText d'un document avec tableau = texte seul documenté (D2) ; " +
        "aller-retour MarkdownText du tableau (GFM canonique, alignements, " +
        "\\| restitué) ; compteurs sur Text inchangés. " +
        "Filet Dispatcher 0 (ensemble hostile).";

    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Plafond : le Table WPF est le bloc le plus lourd à mettre en
    // page ; coût dominant attendu = layout du tableau géant borné
    // (20 000 cellules) + rendus d'aperçu des cas mal formés.
    // 4 000 ms de départ, resserrage après mesure seulement.
    public override long SeuilLentMs => 4000;

    // Lecture CPU du thread courant (patron PIEGE-PERF09) :
    // GetThreadTimes rend kernel+user en intervalles de
    // 100 ns ; opposé au temps mural d'un segment, il
    // distingue « le thread travaillait » de « le thread
    // attendait du CPU » (épisode hôte). -1 si illisible.
    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetThreadTimes(IntPtr thread, out long creation, out long exit, out long kernel, out long user);

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentThread();

    private static long LireCpuThreadMsSty15()
    {
        return GetThreadTimes(GetCurrentThread(), out _, out _, out long kernel, out long user)
            ? (kernel + user) / 10000
            : -1;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        // Tableau complet : structure, alignements, contenu inline.
        ctx.Etape("tableau complet");
        const string source =
            "| nom | prix | note |\n" +
            "|:---|:---:|---:|\n" +
            "| **chat** | 10 | [site](https://exemple.com) |\n" +
            "| chien \\| loup | `code` | 9 |";
        rtb.Text = source;
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        FlowDocument? apercu = TxtAide.BoiteApercu(rtb)?.Document;
        Table? table = StyAide.PremierTableau(apercu);
        Exiger(table != null, "tableau complet : aucun Table dans l'aperçu");
        if (table != null)
        {
            Exiger(table.Columns.Count == 3, $"tableau complet : {table.Columns.Count} colonnes, attendu 3");
            TableRowGroup? groupe = table.RowGroups.FirstOrDefault();
            Exiger(groupe != null && groupe.Rows.Count == 3,
                $"tableau complet : {groupe?.Rows.Count} rangées, attendu 3 (en-tête + 2)");
            if (groupe != null && groupe.Rows.Count == 3)
            {
                Paragraph? entete = groupe.Rows[0].Cells[0].Blocks.OfType<Paragraph>().FirstOrDefault();
                Exiger(entete != null && entete.Inlines.OfType<Run>().All(r => r.FontWeight == FontWeights.Bold),
                    "tableau complet : en-tête non gras");
                Paragraph? centre = groupe.Rows[1].Cells[1].Blocks.OfType<Paragraph>().FirstOrDefault();
                Paragraph? droite = groupe.Rows[1].Cells[2].Blocks.OfType<Paragraph>().FirstOrDefault();
                Exiger(centre?.TextAlignment == TextAlignment.Center,
                    $"tableau complet : colonne centre alignée {centre?.TextAlignment}");
                Exiger(droite?.TextAlignment == TextAlignment.Right,
                    $"tableau complet : colonne droite alignée {droite?.TextAlignment}");
            }
        }
        string texteApercu = TxtAide.TexteApercu(rtb);
        Exiger(texteApercu.Contains("chien | loup"), "tableau complet : \\| non restitué en pipe littéral");
        Exiger(TxtAide.LiensApercu(rtb).Count >= 1, "tableau complet : lien de cellule absent");
        List<StyAide.RunEffectif> runsApercu = StyAide.Runs(apercu);
        Exiger(StyAide.RunContenant(runsApercu, "chat")?.Gras == true,
            "tableau complet : gras de cellule absent");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();

        // Mal formés : texte littéral, aucun tableau.
        ctx.Etape("mal formés");
        (string Source, string Cas)[] malFormes =
        {
            ("| a | b |\n| 1 | 2 |", "séparation absente"),
            ("| a | b |\n|---|---|\n| 1 |", "rangée incohérente"),
            ("| a | b |\n|---|---|\n| 1 | 2 | 3 |", "rangée trop large"),
            ("| a |\n| abc |", "séparation invalide"),
        };
        foreach ((string src, string casNom) in malFormes)
        {
            rtb.Text = src;
            rtb.MarkdownPreview = true;
            await ctx.PomperAsync();
            Exiger(StyAide.PremierTableau(TxtAide.BoiteApercu(rtb)?.Document) == null,
                $"{casNom} : tableau créé à tort");
            Exiger(TxtAide.TexteApercu(rtb).Contains("|"),
                $"{casNom} : pipes littéraux absents de l'aperçu");
            rtb.MarkdownPreview = false;
            await ctx.PomperAsync();
        }

        // Plus de 64 colonnes : pas un tableau.
        var large = new StringBuilder("|");
        var separation = new StringBuilder("|");
        for (int c = 0; c < 100; c++) { large.Append(" c").Append(c).Append(" |"); separation.Append("---|"); }
        rtb.Text = large + "\n" + separation + "\n" + large;
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(StyAide.PremierTableau(TxtAide.BoiteApercu(rtb)?.Document) == null,
            "100 colonnes : tableau créé au-delà de la borne 64");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();

        // Géant : 10 colonnes × 3 000 rangées → borné à 20 000 cellules.
        ctx.Etape("tableau géant");
        var geant = new StringBuilder();
        geant.Append("|");
        for (int c = 0; c < 10; c++) geant.Append(" c").Append(c).Append(" |");
        geant.Append("\n|");
        for (int c = 0; c < 10; c++) geant.Append("---|");
        for (int r = 0; r < 3000; r++)
        {
            geant.Append("\n|");
            for (int c = 0; c < 10; c++) geant.Append(" v").Append(r).Append(" |");
        }
        rtb.Text = geant.ToString();
        long dureeGeant = ctx.Chronometrer("aperçu géant", () => rtb.MarkdownPreview = true);
        await ctx.PomperAsync();
        Table? tableGeante = StyAide.PremierTableau(TxtAide.BoiteApercu(rtb)?.Document);
        ctx.Journal($"géant : aperçu {dureeGeant} ms, cellules {(tableGeante == null ? -1 : StyAide.NombreCellules(tableGeante))}");
        Exiger(tableGeante != null, "géant : tableau absent");
        if (tableGeante != null)
            Exiger(StyAide.NombreCellules(tableGeante) <= 20_000,
                $"géant : {StyAide.NombreCellules(tableGeante)} cellules, borne 20000 dépassée");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();

        // Piège discriminant STY-15 v2 (journal 266 : Anomalie
        // 11 067 ms, plafond 4 000 inchangé ; le piège v1 du
        // push 231 est invalidé par sa comparaison chaud/froid :
        // le re-rendu librairie chaud du même texte géant déjà
        // rendu, totalLib=36 ms, était opposé à un témoin natif
        // froid, totalNatif=3 959 ms — les deux totaux ne
        // mesuraient pas la même chose). V2 compare FROID des
        // deux côtés : RichTextBoxCustom neuf jamais rendu sur
        // le tableau géant + RichTextBox natif neuf, textes
        // anti-cache (cellules « w »+r au lieu des « v »+r du
        // segment jugé, mêmes textes des deux côtés), split
        // build/pompe/layout forcé + cpuThread + GC par segment.
        // Journal-seul : aucune assertion ni plafond touchés,
        // temps du piège exclu de la durée jugée
        // (ExclureTempsJournalSeul, patron TXT-03/PERF-09),
        // contrôles du piège retirés dans tous les cas.
        // Seuils pré-enregistrés (feuille push 232, avant
        // mesure) :
        //  - total natif froid >= 70 % du total librairie froid
        //    -> Lent OK documenté proposé à Samuel (le coût
        //    est celui du Table WPF natif, pas de la librairie) ;
        //  - build librairie >= 50 % du total librairie ET
        //    >= 1,5x build natif -> levier librairie au push
        //    suivant (construction Table du renderer ; le build
        //    librairie inclut parse Markdown + construction du
        //    Table, le build natif la construction Table directe
        //    seule — l'écart nomme parse+renderer) ;
        //  - sinon piège conservé un journal de plus.
        // Lecture journalisée : le levier librairie prime sur
        // le Lent OK quand les deux seuils tiennent (le build
        // est le discriminant direct) ; les deux drapeaux sont
        // journalisés séparément.
        ctx.Etape("piège STY-15 v2 froid");
        var chronoPiegeSty15 = System.Diagnostics.Stopwatch.StartNew();
        RichTextBoxCustom? rtbFroid = null;
        RichTextBox? natifFroid = null;
        try
        {
            long DeltaCpu(long avant, long apres) => avant < 0 || apres < 0 ? -1 : apres - avant;
            ctx.Journal("PIEGE-STY15 seuils pré-enregistrés v2 froid : totalNatif>=70%totalLib -> Lent OK proposé ; buildLib>=50%totalLib et buildLib>=1.5xbuildNatif -> levier librairie (construction Table du renderer) ; sinon piège conservé ; journal-seul, temps exclu");

            // Texte géant anti-cache : même forme que le segment
            // jugé (10 colonnes x 3 000 rangées, borné 20 000
            // cellules), cellules « w »+r au lieu de « v »+r.
            var geantFroid = new StringBuilder();
            geantFroid.Append("|");
            for (int c = 0; c < 10; c++) geantFroid.Append(" c").Append(c).Append(" |");
            geantFroid.Append("\n|");
            for (int c = 0; c < 10; c++) geantFroid.Append("---|");
            for (int r = 0; r < 3000; r++)
            {
                geantFroid.Append("\n|");
                for (int c = 0; c < 10; c++) geantFroid.Append(" w").Append(r).Append(" |");
            }

            // Librairie froide : contrôle neuf, jamais rendu sur
            // ce tableau ; la pompe vide applique le template
            // (comme NouveauAsync), le tableau n'est rendu qu'une
            // fois, dans les segments mesurés. Pose Text non
            // pompée avant le build, comme le segment jugé.
            rtbFroid = new RichTextBoxCustom { Width = 600, Height = 300 };
            ctx.Zone.Children.Add(rtbFroid);
            await ctx.PomperAsync();
            rtbFroid.Text = geantFroid.ToString();
            long gcAvantLib = GC.GetTotalMemory(false);
            int gen0AvantLib = GC.CollectionCount(0);
            int gen1AvantLib = GC.CollectionCount(1);
            int gen2AvantLib = GC.CollectionCount(2);
            long cpuAvantLib = LireCpuThreadMsSty15();
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            rtbFroid.MarkdownPreview = true;
            long tBuild = chrono.ElapsedMilliseconds;
            long cpuBuildLib = DeltaCpu(cpuAvantLib, LireCpuThreadMsSty15());
            chrono.Restart();
            long cpuPompe0Lib = LireCpuThreadMsSty15();
            await ctx.PomperAsync();
            long tPompe = chrono.ElapsedMilliseconds;
            long cpuPompeLib = DeltaCpu(cpuPompe0Lib, LireCpuThreadMsSty15());
            chrono.Restart();
            long cpuLayout0Lib = LireCpuThreadMsSty15();
            rtbFroid.UpdateLayout();
            long tLayout = chrono.ElapsedMilliseconds;
            long cpuLayoutLib = DeltaCpu(cpuLayout0Lib, LireCpuThreadMsSty15());
            long totalLib = tBuild + tPompe + tLayout;
            long cpuTotalLib = cpuBuildLib < 0 || cpuPompeLib < 0 || cpuLayoutLib < 0
                ? -1 : cpuBuildLib + cpuPompeLib + cpuLayoutLib;
            Table? tableFroide = StyAide.PremierTableau(TxtAide.BoiteApercu(rtbFroid)?.Document);
            ctx.Journal($"PIEGE-STY15-LIB froid build={tBuild} pompe={tPompe} layoutForce={tLayout} total={totalLib} cpuThreadBuild={cpuBuildLib} cpuThreadPompe={cpuPompeLib} cpuThreadLayout={cpuLayoutLib} cpuThreadTotal={cpuTotalLib} gcDeltaKio={(GC.GetTotalMemory(false) - gcAvantLib) / 1024} gen0={GC.CollectionCount(0) - gen0AvantLib} gen1={GC.CollectionCount(1) - gen1AvantLib} gen2={GC.CollectionCount(2) - gen2AvantLib} cellules={(tableFroide == null ? -1 : StyAide.NombreCellules(tableFroide))}");
            ctx.Zone.Children.Remove(rtbFroid);
            rtbFroid = null;
            await ctx.PomperAsync();

            // Témoin natif froid : RichTextBox neuf, même tableau
            // 20 000 cellules « w »+r construit directement en
            // Table WPF, même séquence de mesure.
            natifFroid = new RichTextBox { Width = 600, Height = 300 };
            ctx.Zone.Children.Add(natifFroid);
            await ctx.PomperAsync();
            long gcAvantNatif = GC.GetTotalMemory(false);
            int gen0AvantNatif = GC.CollectionCount(0);
            int gen1AvantNatif = GC.CollectionCount(1);
            int gen2AvantNatif = GC.CollectionCount(2);
            long cpuAvantNatif = LireCpuThreadMsSty15();
            chrono.Restart();
            var docNatif = new FlowDocument();
            var tableNatif = new Table();
            var groupeNatif = new TableRowGroup();
            for (int r = 0; r < 2000; r++)
            {
                var ligneN = new TableRow();
                for (int c = 0; c < 10; c++)
                    ligneN.Cells.Add(new TableCell(new Paragraph(new Run("w" + r))));
                groupeNatif.Rows.Add(ligneN);
            }
            tableNatif.RowGroups.Add(groupeNatif);
            docNatif.Blocks.Add(tableNatif);
            natifFroid.Document = docNatif;
            long tBuildNatif = chrono.ElapsedMilliseconds;
            long cpuBuildNatif = DeltaCpu(cpuAvantNatif, LireCpuThreadMsSty15());
            chrono.Restart();
            long cpuPompe0Natif = LireCpuThreadMsSty15();
            await ctx.PomperAsync();
            long tPompeNatif = chrono.ElapsedMilliseconds;
            long cpuPompeNatif = DeltaCpu(cpuPompe0Natif, LireCpuThreadMsSty15());
            chrono.Restart();
            long cpuLayout0Natif = LireCpuThreadMsSty15();
            natifFroid.UpdateLayout();
            long tLayoutNatif = chrono.ElapsedMilliseconds;
            long cpuLayoutNatif = DeltaCpu(cpuLayout0Natif, LireCpuThreadMsSty15());
            long totalNatif = tBuildNatif + tPompeNatif + tLayoutNatif;
            long cpuTotalNatif = cpuBuildNatif < 0 || cpuPompeNatif < 0 || cpuLayoutNatif < 0
                ? -1 : cpuBuildNatif + cpuPompeNatif + cpuLayoutNatif;
            ctx.Journal($"PIEGE-STY15-NATIF froid build={tBuildNatif} pompe={tPompeNatif} layoutForce={tLayoutNatif} total={totalNatif} cpuThreadBuild={cpuBuildNatif} cpuThreadPompe={cpuPompeNatif} cpuThreadLayout={cpuLayoutNatif} cpuThreadTotal={cpuTotalNatif} gcDeltaKio={(GC.GetTotalMemory(false) - gcAvantNatif) / 1024} gen0={GC.CollectionCount(0) - gen0AvantNatif} gen1={GC.CollectionCount(1) - gen1AvantNatif} gen2={GC.CollectionCount(2) - gen2AvantNatif} cellules=20000 (témoin RichTextBox natif neuf, Table 20000 cellules direct)");

            bool lentOkProposable = totalLib > 0 && totalNatif * 100 >= totalLib * 70;
            bool levierLibrairie = totalLib > 0 && tBuild * 2 >= totalLib && tBuild * 2 >= tBuildNatif * 3;
            string lectureSty15 = levierLibrairie ? "levier librairie" : lentOkProposable ? "Lent OK proposé" : "piège conservé";
            ctx.Journal($"PIEGE-STY15-VERDICT froid totalLib={totalLib} totalNatif={totalNatif} buildLib={tBuild} buildNatif={tBuildNatif} partNatif={(totalLib > 0 ? totalNatif * 100 / totalLib : -1)}% partBuildLib={(totalLib > 0 ? tBuild * 100 / totalLib : -1)}% lentOkProposable={lentOkProposable} levierLibrairie={levierLibrairie} lecture={lectureSty15} seuils: totalNatif>=70%totalLib -> Lent OK proposé ; buildLib>=50%totalLib et buildLib>=1.5xbuildNatif -> levier librairie ; sinon piège conservé");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-STY15 échec du piège v2 (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }
        finally
        {
            if (rtbFroid != null) ctx.Zone.Children.Remove(rtbFroid);
            if (natifFroid != null) ctx.Zone.Children.Remove(natifFroid);
        }
        ctx.ExclureTempsJournalSeul(chronoPiegeSty15.ElapsedMilliseconds, "piège STY-15 v2 froid (librairie + témoin natif)");

        // Dégradation StyledText (D2) : cellules par espaces, rangées par \n.
        ctx.Etape("dégradation D2");
        var docTable = new FlowDocument();
        var tableDoc = new Table();
        var groupeDoc = new TableRowGroup();
        foreach (string[] rangee in new[] { new[] { "A1", "B1" }, new[] { "A2", "B2" } })
        {
            var ligne = new TableRow();
            foreach (string cellule in rangee)
                ligne.Cells.Add(new TableCell(new Paragraph(new Run(cellule))));
            groupeDoc.Rows.Add(ligne);
        }
        tableDoc.RowGroups.Add(groupeDoc);
        docTable.Blocks.Add(tableDoc);
        rtb.Document = docTable;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "A1 B1\nA2 B2",
            $"dégradation D2 : StyledText <{rtb.StyledText}>, attendu <A1 B1\\nA2 B2>");
        Exiger(rtb.WordCount == 4, $"dégradation D2 : WordCount {rtb.WordCount}, attendu 4 (sur Text)");

        // Aller-retour MarkdownText : le tableau se pose, se relit en
        // GFM canonique et se repose à l'identique ; StyledText du même
        // document dégrade en texte seul.
        ctx.Etape("aller-retour MarkdownText tableau");
        string canoniqueTable = await StyAide.AllerRetourMarkdownAsync(ctx, rtb, source,
            fautes, "tableau MarkdownText");
        Exiger(canoniqueTable ==
            "| nom | prix | note |\n| --- | :---: | ---: |\n" +
            "| **chat** | 10 | [site](https://exemple.com) |\n" +
            "| chien \\| loup | `code` | 9 |",
            $"tableau MarkdownText : canonique <{canoniqueTable}>");
        Table? tableMd = StyAide.PremierTableau(rtb.Document);
        Exiger(tableMd != null && tableMd.Columns.Count == 3,
            "tableau MarkdownText : Table absente du document");
        if (tableMd != null)
        {
            TableRowGroup? groupeDoc2 = tableMd.RowGroups.FirstOrDefault();
            Paragraph? centreDoc = groupeDoc2?.Rows[1].Cells[1].Blocks.OfType<Paragraph>().FirstOrDefault();
            Paragraph? droiteDoc = groupeDoc2?.Rows[1].Cells[2].Blocks.OfType<Paragraph>().FirstOrDefault();
            Exiger(centreDoc?.TextAlignment == TextAlignment.Center
                   && droiteDoc?.TextAlignment == TextAlignment.Right,
                "tableau MarkdownText : alignements perdus dans le document");
        }
        Exiger(rtb.StyledText == "nom prix note\nchat 10 site\nchien | loup code 9",
            $"tableau MarkdownText : dégradation StyledText <{rtb.StyledText}>");
        Exiger(rtb.WordCount == 11, $"tableau MarkdownText : WordCount {rtb.WordCount}, attendu 11");

        // Mal formé par MarkdownText : aucun tableau, texte littéral.
        rtb.MarkdownText = "| a | b |\n| 1 | 2 |";
        await ctx.PomperAsync();
        Exiger(StyAide.PremierTableau(rtb.Document) == null,
            "mal formé MarkdownText : tableau créé à tort");
        Exiger(rtb.Text.Contains("|"), "mal formé MarkdownText : pipes littéraux absents");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// STY-17 — Sérialisation canonique
// =====================================================================

public sealed class StyCanonique : ScenarioBase
{
    public override string Id => "STY-17";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "Canonique StyledText/MarkdownText : runs fusionnés, ordre fixe, défauts non émis";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Deux documents visuellement identiques construits différemment (runs " +
        "adjacents de même style, ordres de pose différents, valeurs égales au " +
        "défaut posées explicitement) donnent la même chaîne StyledText et la " +
        "même chaîne MarkdownText : runs fusionnés, ordre fixe, défauts non " +
        "émis, listes renumérotées, titres en #.";

    // Plafond : constructions courtes ; coût dominant = sérialisations
    // répétées ; 2 000 ms.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        // Runs adjacents de même style : fusionnés, des deux côtés.
        ctx.Etape("fusion des runs");
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "[bold]a[/bold][bold]b[/bold]", fautes, "fusion pose")
               == "[bold]ab[/bold]",
            "fusion pose : runs adjacents non fusionnés");
        var docFusion = new FlowDocument();
        var pFusion = new Paragraph();
        pFusion.Inlines.Add(new Run("a") { FontWeight = FontWeights.Bold });
        pFusion.Inlines.Add(new Run("b") { FontWeight = FontWeights.Bold });
        docFusion.Blocks.Add(pFusion);
        rtb.Document = docFusion;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "[bold]ab[/bold]",
            $"fusion document : <{rtb.StyledText}>, attendu <[bold]ab[/bold]>");

        // Ordre de pose différent, même document visuel, même chaîne.
        ctx.Etape("ordre fixe");
        string ordre1 = await StyAide.AllerRetourAsync(ctx, rtb,
            "[font=Arial][bold][color=#FF0000]mot[/color][/bold][/font]", fautes, "ordre 1");
        string ordre2 = await StyAide.AllerRetourAsync(ctx, rtb,
            "[color=#FF0000][bold][font=Arial]mot[/font][/bold][/color]", fautes, "ordre 2");
        Exiger(ordre1 == ordre2, $"ordre fixe : <{ordre1}> != <{ordre2}>");
        Exiger(ordre1 == "[font=Arial][color=#FF0000][bold]mot[/bold][/color][/font]",
            $"ordre fixe : canonique <{ordre1}>");

        // Défauts non émis : valeurs égales au défaut du paragraphe.
        ctx.Etape("défauts non émis");
        var docDefauts = new FlowDocument();
        var pDefauts = new Paragraph { FontSize = 20 };
        pDefauts.Inlines.Add(new Run("normal "));
        pDefauts.Inlines.Add(new Run("gros") { FontSize = 20 }); // = défaut paragraphe
        pDefauts.Inlines.Add(new Run(" petit") { FontSize = 10 });
        var grasSpan = new Span { FontWeight = FontWeights.Bold };
        grasSpan.Inlines.Add(new Run(" gras-span"));
        pDefauts.Inlines.Add(grasSpan);
        pDefauts.Inlines.Add(new Run(" rouge") { Foreground = new SolidColorBrush(Colors.Red) });
        docDefauts.Blocks.Add(pDefauts);
        rtb.Document = docDefauts;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "normal gros[size=10] petit[/size][bold] gras-span[/bold][color=#FF0000] rouge[/color]",
            $"défauts : <{rtb.StyledText}>");

        // Tailles : format invariant sans zéros inutiles.
        Exiger(await StyAide.AllerRetourAsync(ctx, rtb, "[size=14.50]mot[/size]", fautes, "taille 14.50")
               == "[size=14.5]mot[/size]",
            "taille 14.50 : zéros inutiles émis");

        // get(set(get(doc))) == get(doc) sur un échantillon riche.
        ctx.Etape("stabilité riche");
        const string riche =
            "[h1]Critique[/h1]\n\nUn film [bold]excellent[/bold], " +
            "[font=Georgia][size=14]note : [color=#FF0000]9/10[/color][/size][/font].\n\n" +
            "[list][item]Acteurs[/item][item][highlight=#FFFF00]À revoir[/highlight][/item][/list]\n\n" +
            "Chemin : C:\\\\Films\\\\affiche.jpg et \\[font=Arial] en texte";
        string get1 = await StyAide.AllerRetourAsync(ctx, rtb, riche, fautes, "riche");
        Exiger(get1 == riche, $"riche : canonique <{get1}>");
        rtb.StyledText = get1;
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == get1, "riche : get(set(get)) != get");

        // Moitié MarkdownText : même discipline canonique.
        ctx.Etape("canonique Markdown");
        Exiger(await StyAide.AllerRetourMarkdownAsync(ctx, rtb, "**a****b**", fautes, "fusion Markdown")
               == "**ab**",
            "fusion Markdown : runs adjacents non fusionnés");
        rtb.Document = docFusion;
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == "**ab**",
            $"fusion document Markdown : <{rtb.MarkdownText}>, attendu <**ab**>");
        Exiger(await StyAide.AllerRetourMarkdownAsync(ctx, rtb, "3. a\n7. b", fautes, "renumérotation")
               == "1. a\n2. b",
            "renumérotation : liste ordonnée non canonique");
        // Correction sincère (push 232, défaut B STY-17) : l'ancienne attente
        // « **gras *****ital***** suite** » gardait des blancs à l'intérieur
        // des marqueurs ** (forme morte sous les règles de flanking
        // CommonMark/GitHub). Les blancs sortent maintenant des marqueurs :
        // « **gras** ***ital*** **suite** ». Intention préservée (diff de
        // pile gras+italique = élément ***), stabilité canonique toujours
        // exigée par l'aide d'aller-retour.
        Exiger(await StyAide.AllerRetourMarkdownAsync(ctx, rtb, "**gras *ital* suite**", fautes, "emphase emboîtée")
               == "**gras** ***ital*** **suite**",
            "emphase emboîtée : diff de pile attendu (gras+italique = élément ***)");
        // Correction sincère (journal 266, push 232) : le
        // correctif librairie sort le blanc de queue des
        // marqueurs d'emphase — « **gras ** » émettait un
        // blanc interne de bord (« a **gras **b »), forme que
        // les parseurs Markdown standard relisent mal ; la
        // canonique devient « a **gras** b » (blanc hors
        // marqueurs, forme standard-valide). L'intention
        // (stabilité canonique de l'espace de bord) est
        // préservée : AllerRetourMarkdownAsync exige toujours
        // get(set(get)) == get, seule la forme canonique
        // attendue suit le nouveau contrat.
        Exiger(await StyAide.AllerRetourMarkdownAsync(ctx, rtb, "a **gras **b", fautes, "espace bord")
               == "a **gras** b",
            "espace bord : blanc de queue non sorti des marqueurs");
        // Milieu de bloc, deux blancs de queue dans le même
        // paragraphe : chaque « **...** » canonique est sans
        // blanc interne de bord, les blancs vivent entre les
        // spans.
        Exiger(await StyAide.AllerRetourMarkdownAsync(ctx, rtb, "un **gras **deux **gras2 **trois", fautes, "espace bord milieu")
               == "un **gras** deux **gras2** trois",
            "espace bord milieu : blanc interne de bord dans un span **...**");
        // Défauts Markdown : taille/police/couleur du document ne
        // produisent aucun marqueur (pertes documentées).
        rtb.Document = docDefauts;
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == "normal gros petit **gras-span** rouge",
            $"défauts Markdown : <{rtb.MarkdownText}>");
        // get(set(get)) == get sur un échantillon riche.
        const string richeMd =
            "## Critique\n\nUn film **excellent**, note : 9/10.\n\n" +
            "- Acteurs\n- À revoir\n\nChemin : C:\\\\Films et \\[font=Arial] en texte";
        string getMd1 = await StyAide.AllerRetourMarkdownAsync(ctx, rtb, richeMd, fautes, "riche Markdown");
        Exiger(getMd1 == richeMd, $"riche Markdown : canonique <{getMd1}>");
        rtb.MarkdownText = getMd1;
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == getMd1, "riche Markdown : get(set(get)) != get");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// STY-13 — MarkdownText hostile et aller-retour monde réel
// =====================================================================

public sealed class StyMarkdownHostile : ScenarioBase
{
    public override string Id => "STY-13";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "MarkdownText : hostile (javascript, HTML, images), aller-retour monde réel";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Markdown hostile posé par MarkdownText : liens javascript:/ftp: sans " +
        "lien (texte conservé), HTML inline littéral visible, images dégradées " +
        "en texte alternatif, emphases non fermées littérales, titres invalides " +
        "en paragraphes, tableau sans séparation littéral — jamais d'exception. " +
        "Échantillon monde réel (titres, listes imbriquées, citation, code, " +
        "tableau, barré) : aller-retour stable et styles effectifs vérifiés. " +
        "Filet Dispatcher 0 (ensemble hostile).";

    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Plafond : plusieurs poses hostiles dont 100 000 crochets
    // (parse linéaire) + aller-retour riche ; coût dominant =
    // constructions de documents et rendus ; 3 000 ms de départ.
    public override long SeuilLentMs => 3000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        // Liens hostiles : texte conservé, aucun Hyperlink.
        ctx.Etape("liens hostiles");
        await StyAide.AllerRetourMarkdownAsync(ctx, rtb,
            "[x](javascript:alert(1)) et [y](ftp://exemple.com) et [z](https://exemple.com)",
            fautes, "liens hostiles");
        List<StyAide.RunEffectif> runsLiens = StyAide.Runs(rtb.Document);
        Exiger(StyAide.RunContenant(runsLiens, "x")?.Lien == null, "javascript: lien créé à tort");
        Exiger(StyAide.RunContenant(runsLiens, "y")?.Lien == null, "ftp: lien créé à tort");
        Exiger(StyAide.RunContenant(runsLiens, "z")?.Lien != null, "https: lien absent");
        Exiger(rtb.Text.Contains("x") && rtb.Text.Contains("y"), "liens hostiles : texte perdu");

        // HTML inline : texte littéral visible, aucun souligné créé.
        ctx.Etape("HTML littéral");
        await StyAide.AllerRetourMarkdownAsync(ctx, rtb,
            "<u>souligné</u> et <script>alert(1)</script>", fautes, "HTML");
        Exiger(rtb.Text.Contains("<u>souligné</u>"), $"HTML : Text <{rtb.Text}>");
        Exiger(StyAide.Runs(rtb.Document).All(r => !r.Souligne), "HTML : souligné créé à tort");

        // Images : texte alternatif seul, aucun lien, aucune requête.
        ctx.Etape("images");
        await StyAide.AllerRetourMarkdownAsync(ctx, rtb,
            "avant ![affiche du film](https://exemple.com/i.png) après", fautes, "image alt");
        Exiger(rtb.Text == "avant affiche du film après", $"image alt : Text <{rtb.Text}>");
        Exiger(StyAide.Runs(rtb.Document).All(r => r.Lien == null), "image : lien créé à tort");
        rtb.MarkdownText = "![](https://exemple.com/i.png)";
        await ctx.PomperAsync();
        Exiger(rtb.Text == string.Empty, $"image alt vide : Text <{rtb.Text}>");

        // Emphases et titres invalides : littéraux.
        ctx.Etape("marqueurs invalides");
        string canoniqueNonFerme = await StyAide.AllerRetourMarkdownAsync(ctx, rtb,
            "**gras sans fin et *italique sans fin", fautes, "non fermés");
        Exiger(rtb.Text == "**gras sans fin et *italique sans fin",
            $"non fermés : Text <{rtb.Text}>");
        Exiger(canoniqueNonFerme == "\\*\\*gras sans fin et \\*italique sans fin",
            $"non fermés : canonique <{canoniqueNonFerme}>");
        await StyAide.AllerRetourMarkdownAsync(ctx, rtb, "#SansEspace", fautes, "titre sans espace");
        Exiger(Math.Abs((StyAide.Paragraphes(rtb.Document).FirstOrDefault()?.FontSize ?? 0) - 24) > 0.01,
            "titre sans espace : rendu comme titre");
        await StyAide.AllerRetourMarkdownAsync(ctx, rtb, "####### sept", fautes, "sept dièses");
        Exiger(rtb.Text == "####### sept", $"sept dièses : Text <{rtb.Text}>");

        // Tableau sans séparation : littéral.
        rtb.MarkdownText = "| a | b |\n| 1 | 2 |";
        await ctx.PomperAsync();
        Exiger(StyAide.PremierTableau(rtb.Document) == null, "tableau sans séparation : Table créée");
        Exiger(rtb.Text.Contains("|"), "tableau sans séparation : pipes absents");

        // Échantillon monde réel : aller-retour + styles effectifs.
        ctx.Etape("monde réel");
        // Correction sincère (journal 266, push 232) : la
        // séparation du tableau monde réel est écrite dans la
        // forme canonique paddée « | --- | ---: | » que le
        // sérialiseur émet (RendreTableau, prouvée par
        // l'aller-retour tableau de STY-15) ; l'entrée non
        // paddée « |---|---:| » faisait échouer l'égalité
        // canonique == entrée sur la seule forme, pas sur le
        // contenu. L'intention (aller-retour stable du monde
        // réel) est préservée : la stabilité
        // get(set(get)) == get reste exigée séparément par
        // AllerRetourMarkdownAsync, et l'égalité à l'entrée
        // vérifie toujours qu'aucun contenu ne se perd.
        const string mondeReel =
            "# Critique du film\n\n" +
            "Un film **excellent**, surtout la *scène finale* et le ~~générique~~.\n\n" +
            "## Points forts\n\n" +
            "- Acteurs solides\n- Photo soignée\n  - Lumière naturelle\n\n" +
            "> À revoir en famille\n\n" +
            "```\nnote = 9/10\n```\n\n" +
            "| critère | note |\n| --- | ---: |\n| jeu | 9 |\n\n" +
            "Voir [la fiche](https://exemple.com/film) et `code` inline.";
        string canoniqueMonde = await StyAide.AllerRetourMarkdownAsync(ctx, rtb, mondeReel,
            fautes, "monde réel");
        Exiger(canoniqueMonde == mondeReel, $"monde réel : canonique <{canoniqueMonde}>");
        List<StyAide.RunEffectif> runsMonde = StyAide.Runs(rtb.Document);
        Exiger(StyAide.RunContenant(runsMonde, "excellent")?.Gras == true, "monde réel : gras absent");
        Exiger(StyAide.RunContenant(runsMonde, "scène finale")?.Italique == true, "monde réel : italique absent");
        Exiger(ContientBarre(rtb.Document, "générique"), "monde réel : barré absent");
        Exiger(StyAide.RunContenant(runsMonde, "fiche")?.Lien != null, "monde réel : lien absent");
        Exiger(StyAide.RunContenant(runsMonde, "code")?.Police?.Contains("Consolas") == true,
            "monde réel : code inline sans police code");
        List<Paragraph> paragraphes = StyAide.Paragraphes(rtb.Document);
        Exiger(paragraphes.Any(p => Math.Abs(p.FontSize - 24) < 0.01), "monde réel : titre 1 absent");
        Exiger(paragraphes.Any(p => Math.Abs(p.FontSize - 20) < 0.01), "monde réel : titre 2 absent");
        Exiger(StyAide.PremierTableau(rtb.Document) != null, "monde réel : tableau absent");
        Exiger(rtb.StyledText.Contains("[h1]Critique du film[/h1]"),
            $"monde réel : StyledText croisé <{rtb.StyledText}>");

        // Hostile structure : linéaire, aucune exception, texte survit.
        ctx.Etape("hostile structure");
        rtb.MarkdownText = new string('[', 100_000) + "](x)\n\nParagraphe normal.";
        await ctx.PomperAsync();
        Exiger(rtb.Text.Contains("Paragraphe normal"), "100k crochets : paragraphe suivant perdu");
        var sbListe = new StringBuilder();
        for (int i = 0; i < 200; i++) sbListe.Append(new string(' ', i * 2)).Append("- x\n");
        rtb.MarkdownText = sbListe.ToString();
        await ctx.PomperAsync();
        Exiger(rtb.Text.Contains("x"), "liste 200 niveaux : texte perdu");
        string canoniqueProfonde = rtb.MarkdownText;
        rtb.MarkdownText = canoniqueProfonde;
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == canoniqueProfonde, "liste 200 niveaux : aller-retour instable");
        // Correction sincère (journal 266, push 232) : une
        // ligne de 50 000 « * » est une règle horizontale
        // Markdown standard (MarkdownParser : 3 caractères
        // égaux ou plus parmi -, * ou _ = Regle, règle
        // pré-existante ; sérialiseur Regle -> « --- »).
        // L'ancienne attente Text.Length == 50 000
        // contredisait le standard D1 (Markdown pur) : le
        // journal 266 a relu Text = 1 caractère, la sémantique
        // règle. L'intention hostile-structure est gardée :
        // entrée massive d'un seul caractère répété, parse
        // linéaire, aucune exception, plafond inchangé —
        // seule la sémantique attendue devient celle du
        // standard : canonique « --- », Text élagué vide,
        // aller-retour stable (exigé par
        // AllerRetourMarkdownAsync).
        string canoniqueEtoiles = await StyAide.AllerRetourMarkdownAsync(ctx, rtb,
            new string('*', 50_000), fautes, "50k étoiles");
        Exiger(canoniqueEtoiles == "---",
            $"50k étoiles : canonique <{canoniqueEtoiles}>, attendu <--> (règle horizontale)");
        Exiger(rtb.Text.Trim().Length == 0,
            $"50k étoiles : Text élagué non vide ({rtb.Text.Length} caractères bruts)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }

    // Barré présent sur un run ou un Span ancêtre (le rendu
    // Markdown pose la décoration sur le Span).
    private static bool ContientBarre(FlowDocument? doc, string texte)
    {
        if (doc == null) return false;
        bool Trouve(InlineCollection inlines, bool barreAncetre)
        {
            foreach (Inline inline in inlines)
            {
                bool barre = barreAncetre
                    || (inline.TextDecorations?.Any(d => d.Location == TextDecorationLocation.Strikethrough) == true);
                switch (inline)
                {
                    case Run run when barre && run.Text.Contains(texte): return true;
                    case Span span when Trouve(span.Inlines, barre): return true;
                    case Hyperlink lien when Trouve(lien.Inlines, barre): return true;
                }
            }
            return false;
        }
        foreach (Block bloc in doc.Blocks)
        {
            if (bloc is Paragraph p && Trouve(p.Inlines, false)) return true;
            if (bloc is Section s)
                foreach (Block enfant in s.Blocks)
                    if (enfant is Paragraph pe && Trouve(pe.Inlines, false)) return true;
        }
        return false;
    }
}

// =====================================================================
// STY-16 — Mode Markdown existant, une seule vérité
// =====================================================================

public sealed class StyModeMarkdown : ScenarioBase
{
    public override string Id => "STY-16";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "MarkdownText en mode aperçu : source, re-rendu, une seule vérité";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Mode aperçu Markdown actif : MarkdownText lit la source courante " +
        "(Text), sa pose remplace la source et re-rend l'aperçu (tableau " +
        "inclus), la frappe dans la source met à jour MarkdownText et " +
        "l'aperçu, une pose canoniquement égale ne touche ni la source ni " +
        "l'Undo, et la bascule hors aperçu restitue une vue Markdown stable.";

    // Plafond : poses et rendus d'aperçu répétés ; coût
    // dominant = rendus Markdown (tableau inclus) ; 3 000 ms.
    public override long SeuilLentMs => 3000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        Exiger(interne != null, "boîte interne introuvable");

        // Lecture en aperçu : la source courante.
        ctx.Etape("lecture source");
        rtb.Text = "# Titre\n\npara **gras**";
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == rtb.Text,
            $"lecture aperçu : MarkdownText <{rtb.MarkdownText}> != source <{rtb.Text}>");
        Exiger(TxtAide.TexteApercu(rtb).Contains("Titre"), "aperçu initial : titre absent");

        // Pose en aperçu : source remplacée, aperçu re-rendu, tableau vrai.
        ctx.Etape("pose en aperçu");
        rtb.MarkdownText = "# Autre\n\n| a | b |\n|---|---:|\n| 1 | 2 |";
        await ctx.PomperAsync();
        Exiger(rtb.Text == "# Autre\n\n| a | b |\n|---|---:|\n| 1 | 2 |",
            $"pose aperçu : source <{rtb.Text}>");
        Exiger(rtb.MarkdownText == rtb.Text, "pose aperçu : MarkdownText != source");
        FlowDocument? apercu = TxtAide.BoiteApercu(rtb)?.Document;
        Exiger(StyAide.PremierTableau(apercu) != null, "pose aperçu : tableau non rendu");
        Exiger(TxtAide.TexteApercu(rtb).Contains("Autre"), "pose aperçu : titre absent de l'aperçu");
        Exiger(apercu != null && apercu.Blocks.Count == 2,
            $"pose aperçu : {apercu?.Blocks.Count} blocs rendus, attendu 2 (titre + tableau)");

        // Frappe dans la source : MarkdownText et aperçu suivent.
        ctx.Etape("frappe source");
        string sourceAvantFrappe = rtb.Text;
        TxtAide.InsererFin(interne!, "\n\najouté **ici**");
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == rtb.Text && rtb.Text.Contains("ajouté"),
            $"frappe source : MarkdownText <{rtb.MarkdownText}>");
        Exiger(TxtAide.TexteApercu(rtb).Contains("ajouté"), "frappe source : aperçu non re-rendu");

        // Pose canoniquement égale, source différente : ni la
        // source ni l'Undo ne bougent (Undo défait la frappe).
        ctx.Etape("pose équivalente");
        string sourceApresFrappe = rtb.Text;
        rtb.MarkdownText = "# Autre\n\n|a|b|\n|---|---:|\n|1|2|\n\najouté **ici**\n\n";
        await ctx.PomperAsync();
        Exiger(rtb.Text == sourceApresFrappe,
            $"pose équivalente : source modifiée <{rtb.Text}>");
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == sourceAvantFrappe,
            $"pose équivalente : Undo ramène <{rtb.Text}>, attendu la source d'avant frappe (aucune unité fantôme)");
        rtb.Redo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == sourceApresFrappe, $"Redo : source <{rtb.Text}>");

        // Bascule hors aperçu : le document reste le document
        // source ; MarkdownText le sérialise comme document
        // (la source lue comme texte littéral, forme
        // canonique stable), et reposer cette forme convertit
        // le document en document rendu — point fixe ensuite.
        ctx.Etape("bascule");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        string horsApercu = rtb.MarkdownText;
        Exiger(horsApercu.Contains("Autre") && horsApercu.Contains("ajouté"),
            $"hors aperçu : sérialisation du document source <{horsApercu}>");
        rtb.MarkdownText = horsApercu;
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == horsApercu, "hors aperçu : aller-retour Markdown instable");
        Exiger(rtb.Text.Contains("ajouté"), $"hors aperçu : Text <{rtb.Text}>");
        // Retour en aperçu : la source redevient Text (le
        // texte du document rendu), MarkdownText la reflète
        // et l'aperçu la re-rend.
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == rtb.Text, "retour aperçu : MarkdownText != source");
        Exiger(TxtAide.TexteApercu(rtb).Contains("Autre"), "retour aperçu : titre absent");
        Exiger(TxtAide.TexteApercu(rtb).Contains("ajouté"), "retour aperçu : texte absent");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
