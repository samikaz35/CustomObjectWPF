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
// Partie 3 (push 233, étape 6) : STY-06 (synchro barre ↔
// propriétés, cohérence des trois vues par chaque chemin de
// mutation) et STY-08 (conversions croisées Markdown ↔
// StyledText, pertes exactement documentées) ferment la famille
// à 17 scénarios (dénominateur 321).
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

    /// <summary>
    /// Dump journal-seul d'un document pour les pièges
    /// STY-08/STY-10 (push 235) : par paragraphe et par
    /// run, texte, valeurs effectives (police, taille,
    /// gras, italique, couleurs) et valeurs locales
    /// présentes — la face qui distingue un document
    /// vivant hébergé (valeurs locales restaurées par
    /// Undo/Redo natifs) d'un document frais construit par
    /// le renderer. Lecture seule, aucun effet sur le
    /// document.
    /// </summary>
    public static string DumpDocument(FlowDocument? doc)
    {
        var sb = new StringBuilder();
        if (doc == null) return "(document null)";
        foreach (Block bloc in doc.Blocks) DumpBloc(bloc, sb, 0);
        return sb.ToString();
    }

    private static void DumpBloc(Block bloc, StringBuilder sb, int profondeur)
    {
        string retrait = new string(' ', profondeur * 2);
        switch (bloc)
        {
            case Paragraph p:
                sb.Append(retrait).Append("P locals[").Append(Locaux(p))
                  .Append("] eff[").Append(Effectifs(p))
                  .Append("] align=").Append(p.TextAlignment).Append('\n');
                DumpInlines(p.Inlines, sb, profondeur + 1);
                break;
            case Section s:
                sb.Append(retrait).Append("Section locals[").Append(Locaux(s)).Append("]\n");
                foreach (Block enfant in s.Blocks) DumpBloc(enfant, sb, profondeur + 1);
                break;
            case List liste:
                sb.Append(retrait).Append("List ").Append(liste.MarkerStyle).Append('\n');
                foreach (ListItem item in liste.ListItems)
                    foreach (Block enfant in item.Blocks) DumpBloc(enfant, sb, profondeur + 1);
                break;
            case Table table:
                sb.Append(retrait).Append("Table\n");
                foreach (TableRowGroup groupe in table.RowGroups)
                    foreach (TableRow rangee in groupe.Rows)
                        foreach (TableCell cellule in rangee.Cells)
                        {
                            sb.Append(retrait).Append(" Cellule locals[")
                              .Append(Locaux(cellule)).Append("]\n");
                            foreach (Block enfant in cellule.Blocks)
                                DumpBloc(enfant, sb, profondeur + 2);
                        }
                break;
            default:
                sb.Append(retrait).Append(bloc.GetType().Name).Append('\n');
                break;
        }
    }

    private static void DumpInlines(InlineCollection inlines, StringBuilder sb, int profondeur)
    {
        string retrait = new string(' ', profondeur * 2);
        foreach (Inline inline in inlines)
        {
            switch (inline)
            {
                case Run run:
                    sb.Append(retrait).Append("Run <").Append(run.Text)
                      .Append("> locals[").Append(Locaux(run))
                      .Append("] eff[").Append(Effectifs(run)).Append("]\n");
                    break;
                case LineBreak:
                    sb.Append(retrait).Append("LineBreak\n");
                    break;
                case Hyperlink lien:
                    sb.Append(retrait).Append("Hyperlink <").Append(lien.NavigateUri)
                      .Append("> locals[").Append(Locaux(lien)).Append("]\n");
                    DumpInlines(lien.Inlines, sb, profondeur + 1);
                    break;
                case Span span:
                    sb.Append(retrait).Append("Span locals[").Append(Locaux(span)).Append("]\n");
                    DumpInlines(span.Inlines, sb, profondeur + 1);
                    break;
                default:
                    sb.Append(retrait).Append(inline.GetType().Name).Append('\n');
                    break;
            }
        }
    }

    // Valeurs locales présentes sur un TextElement (face
    // Undo/Redo : les valeurs restaurées par le
    // TextEditor natif arrivent en locales).
    private static string Locaux(TextElement element)
    {
        var parties = new List<string>();
        void Ajouter(string nom, DependencyProperty propriete)
        {
            object? valeur = element.ReadLocalValue(propriete);
            if (valeur == DependencyProperty.UnsetValue) return;
            parties.Add(nom + "=" + ((valeur is Brush pinceau ? Hex(pinceau) : valeur?.ToString()) ?? "(null)"));
        }
        Ajouter("police", TextElement.FontFamilyProperty);
        Ajouter("taille", TextElement.FontSizeProperty);
        Ajouter("gras", TextElement.FontWeightProperty);
        Ajouter("ital", TextElement.FontStyleProperty);
        Ajouter("couleur", TextElement.ForegroundProperty);
        Ajouter("fond", TextElement.BackgroundProperty);
        Ajouter("decor", Inline.TextDecorationsProperty);
        return string.Join(" ", parties);
    }

    private static string Effectifs(TextElement element)
    {
        string? police = (element.GetValue(TextElement.FontFamilyProperty) as FontFamily)?.Source;
        double taille = element.GetValue(TextElement.FontSizeProperty) is double t ? t : -1;
        bool gras = element.GetValue(TextElement.FontWeightProperty) is FontWeight poids
            && poids.ToOpenTypeWeight() >= 700;
        bool ital = element.GetValue(TextElement.FontStyleProperty) is FontStyle style
            && style == FontStyles.Italic;
        string? couleur = Hex(element.GetValue(TextElement.ForegroundProperty) as Brush);
        string? fond = Hex(element.GetValue(TextElement.BackgroundProperty) as Brush);
        return $"police={police} taille={taille} gras={gras} ital={ital} couleur={couleur} fond={fond}";
    }

    // ---- Piège STY-10 v2 (push 236) : dump du modèle
    // interne champ par champ. Le dump documentaire du
    // push 235 (locaux/eff d'une liste fermée de
    // propriétés) montrait des documents identiques alors
    // que ModelesEgauxNormalises concluait différent :
    // le champ divergent est hors de cette couverture.
    // Ici : le modèle lu par la librairie elle-même
    // (LireModele, NormaliserModele par réflexion —
    // journal-seul, aucun effet sur le document) est
    // dumpé champ par champ, et les locaux complets de
    // chaque élément (GetLocalValueEnumerator) sont
    // énumérés sans liste fermée.

    private static System.Reflection.MethodInfo? MethodeInterne(string nom)
        => typeof(RichTextBoxCustom).Assembly
            .GetType("CustomObjectWPF.Model.StyledTextFlowDocument")
            ?.GetMethod(nom,
                System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Static);

    public static object? LireModeleInterne(FlowDocument? doc)
        => MethodeInterne("LireModele")?.Invoke(null, new object?[] { doc });

    public static object? NormaliserModeleInterne(object? modele)
        => MethodeInterne("NormaliserModele")?.Invoke(null, new object?[] { modele });

    public static bool? ModelesEgauxInterne(object? a, object? b, bool normalises)
        => MethodeInterne(normalises ? "ModelesEgauxNormalises" : "ModelesEgaux")
            ?.Invoke(null, new object?[] { a, b }) is bool verdict ? verdict : null;

    public static string DumpModele(object? modele)
    {
        var sb = new StringBuilder();
        DumpObjetModele(modele, sb, 0);
        return sb.ToString();
    }

    private static void DumpObjetModele(object? valeur, StringBuilder sb, int profondeur)
    {
        string retrait = new string(' ', profondeur * 2);
        if (valeur == null) { sb.Append(retrait).Append("(null)\n"); return; }
        Type type = valeur.GetType();
        if (valeur is string texte) { sb.Append(retrait).Append('<').Append(texte).Append(">\n"); return; }
        if (type.IsPrimitive || type.IsEnum || valeur is double or float or decimal)
        {
            sb.Append(retrait).Append(valeur).Append('\n');
            return;
        }
        if (profondeur >= 8) { sb.Append(retrait).Append(type.Name).Append(" (profondeur)\n"); return; }
        if (valeur is System.Collections.IEnumerable enumerable)
        {
            sb.Append(retrait).Append(type.Name).Append(" [\n");
            foreach (object? element in enumerable)
                DumpObjetModele(element, sb, profondeur + 1);
            sb.Append(retrait).Append("]\n");
            return;
        }
        sb.Append(retrait).Append(type.Name).Append('\n');
        foreach (System.Reflection.FieldInfo champ in type.GetFields(
            System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.NonPublic))
        {
            sb.Append(retrait).Append(" .").Append(champ.Name).Append(" = ");
            object? valeurChamp;
            try { valeurChamp = champ.GetValue(valeur); }
            catch (Exception ex) { sb.Append("(illisible ").Append(ex.GetType().Name).Append(")\n"); continue; }
            if (valeurChamp == null || valeurChamp is string
                || valeurChamp.GetType().IsPrimitive || valeurChamp.GetType().IsEnum
                || valeurChamp is double or float or decimal)
            {
                sb.Append(valeurChamp is string s ? "<" + s + ">" : valeurChamp?.ToString() ?? "(null)").Append('\n');
            }
            else
            {
                sb.Append('\n');
                DumpObjetModele(valeurChamp, sb, profondeur + 1);
            }
        }
        foreach (System.Reflection.PropertyInfo propriete in type.GetProperties(
            System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.NonPublic))
        {
            if (propriete.GetIndexParameters().Length > 0) continue;
            sb.Append(retrait).Append(" .").Append(propriete.Name).Append(" = ");
            object? valeurPropriete;
            try { valeurPropriete = propriete.GetValue(valeur); }
            catch (Exception ex) { sb.Append("(illisible ").Append(ex.GetType().Name).Append(")\n"); continue; }
            if (valeurPropriete == null || valeurPropriete is string
                || valeurPropriete.GetType().IsPrimitive || valeurPropriete.GetType().IsEnum
                || valeurPropriete is double or float or decimal)
            {
                sb.Append(valeurPropriete is string s ? "<" + s + ">" : valeurPropriete?.ToString() ?? "(null)").Append('\n');
            }
            else
            {
                sb.Append('\n');
                DumpObjetModele(valeurPropriete, sb, profondeur + 1);
            }
        }
    }

    // Locaux complets : énumération GetLocalValueEnumerator
    // de chaque élément du document, sans liste fermée —
    // la face que le dump du push 235 ne couvrait pas
    // (BaselineAlignment, décorations effectives, locaux
    // hors liste).
    public static string DumpLocauxComplets(FlowDocument? doc)
    {
        var sb = new StringBuilder();
        if (doc == null) return "(document null)";
        foreach (Block bloc in doc.Blocks) DumpLocauxBloc(bloc, sb, 0);
        return sb.ToString();
    }

    private static string LocauxEnumeres(DependencyObject element)
    {
        var parties = new List<string>();
        LocalValueEnumerator enumerateur = element.GetLocalValueEnumerator();
        while (enumerateur.MoveNext())
        {
            LocalValueEntry entree = enumerateur.Current;
            object? valeur = entree.Value;
            parties.Add(entree.Property.Name + "="
                + (valeur is Brush pinceau ? Hex(pinceau) : valeur?.ToString() ?? "(null)"));
        }
        return string.Join(" ", parties);
    }

    private static void DumpLocauxBloc(Block bloc, StringBuilder sb, int profondeur)
    {
        string retrait = new string(' ', profondeur * 2);
        sb.Append(retrait).Append(bloc.GetType().Name)
          .Append(" locaux[").Append(LocauxEnumeres(bloc)).Append("]\n");
        switch (bloc)
        {
            case Paragraph p:
                DumpLocauxInlines(p.Inlines, sb, profondeur + 1);
                break;
            case Section s:
                foreach (Block enfant in s.Blocks) DumpLocauxBloc(enfant, sb, profondeur + 1);
                break;
            case List liste:
                foreach (ListItem item in liste.ListItems)
                {
                    sb.Append(retrait).Append(" ListItem locaux[")
                      .Append(LocauxEnumeres(item)).Append("]\n");
                    foreach (Block enfant in item.Blocks) DumpLocauxBloc(enfant, sb, profondeur + 1);
                }
                break;
            case Table table:
                foreach (TableRowGroup groupe in table.RowGroups)
                    foreach (TableRow rangee in groupe.Rows)
                        foreach (TableCell cellule in rangee.Cells)
                        {
                            sb.Append(retrait).Append(" TableCell locaux[")
                              .Append(LocauxEnumeres(cellule)).Append("]\n");
                            foreach (Block enfant in cellule.Blocks)
                                DumpLocauxBloc(enfant, sb, profondeur + 2);
                        }
                break;
        }
    }

    private static void DumpLocauxInlines(InlineCollection inlines, StringBuilder sb, int profondeur)
    {
        string retrait = new string(' ', profondeur * 2);
        foreach (Inline inline in inlines)
        {
            sb.Append(retrait).Append(inline.GetType().Name);
            if (inline is Run run) sb.Append(" <").Append(run.Text).Append('>');
            sb.Append(" locaux[").Append(LocauxEnumeres(inline)).Append("] eff[")
              .Append(Effectifs(inline)).Append("] baseline=")
              .Append(inline.GetValue(Inline.BaselineAlignmentProperty))
              .Append(" decorEff=").Append(inline.GetValue(Inline.TextDecorationsProperty)).Append('\n');
            if (inline is Span span) DumpLocauxInlines(span.Inlines, sb, profondeur + 1);
        }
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
// STY-06 — Synchro barre d'outils ↔ propriétés, trois vues cohérentes
// =====================================================================

public sealed class StySynchroTroisVues : ScenarioBase
{
    public override string Id => "STY-06";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "Synchro barre ↔ propriétés : chaque mutation reflétée dans Text, StyledText, MarkdownText";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Mutations par chaque chemin (pose Text, frappe, barre gras/police/couleur " +
        "sur sélection, pose Document, pose StyledText, pose MarkdownText, " +
        "Undo/Redo, édition de bloc en aperçu) : après chacune, les sources " +
        "TwoWay liées reçoivent les vues à jour sans lecture CLR (aucune vue " +
        "périmée servie aux consommateurs liés), les trois vues relues sont " +
        "exactes, reposer StyledText ou MarkdownText relu dans un autre " +
        "contrôle redonne les mêmes vues (pertes Markdown documentées près), " +
        "l'état de la barre correspond au style effectif, et les " +
        "notifications restent bornées et comptées (aucune boucle).";

    // Plafond : une dizaine de cycles UI complets (mutations +
    // reposes croisées + édition de bloc) ; coût dominant = pompes
    // de synchronisation et rendus d'aperçu ; 3 000 ms (modèle des
    // scénarios de synchro STY-14/STY-16).
    public override long SeuilLentMs => 3000;

    private sealed class SourceLiee : INotifyPropertyChanged
    {
        private string? _valeur;
        public string? Valeur
        {
            get => _valeur;
            set
            {
                if (_valeur == value) return;
                _valeur = value;
                Notifications++;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Valeur)));
            }
        }

        public int Notifications;
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    private static void Invoquer(object objet, string methode, params object[] args)
    {
        System.Reflection.MethodInfo? m = objet.GetType().GetMethod(methode,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (m == null) throw new AnomalieException($"Méthode privée introuvable : {methode}");
        m.Invoke(objet, args);
    }

    private static void CliquerPastille(ColorPickerCustom picker, Color couleur)
    {
        var pastille = new Button { Tag = couleur };
        Invoquer(picker, "PresetButton_Click", pastille, new RoutedEventArgs());
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 900, Height = 300, ShowToolbar = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        rtb.UpdateLayout();
        await ctx.PomperAsync();
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        var btnGras = Lot5FAide.Partie<System.Windows.Controls.Primitives.ToggleButton>(rtb, "PART_BtnGras");
        ComboBox? comboPolice = Lot5FAide.Partie<ComboBox>(rtb, "PART_ComboPolice");
        var barreCouleur = Lot5FAide.Partie<System.Windows.Shapes.Rectangle>(rtb, "PART_BarreCouleurTexte");
        Exiger(interne != null && btnGras != null && comboPolice != null && barreCouleur != null,
            "parties de barre introuvables (boîte interne, gras, combo police, barre couleur)");
        if (interne == null || btnGras == null || comboPolice == null || barreCouleur == null)
        {
            ctx.Verifier(false, string.Join(" | ", fautes));
            return;
        }

        int changementsTexte = 0;
        rtb.TextChanged += (_, _) => changementsTexte++;
        var sourceStyled = new SourceLiee { Valeur = "départ" };
        var sourceMd = new SourceLiee { Valeur = "départ" };
        rtb.SetBinding(RichTextBoxCustom.StyledTextProperty,
            new Binding(nameof(SourceLiee.Valeur)) { Source = sourceStyled, Mode = BindingMode.TwoWay });
        rtb.SetBinding(RichTextBoxCustom.MarkdownTextProperty,
            new Binding(nameof(SourceLiee.Valeur)) { Source = sourceMd, Mode = BindingMode.TwoWay });
        await ctx.PomperAsync();

        // Contrôles de repose croisée, réutilisés : poser une vue
        // remplace tout le document, la repose vaut contrôle neuf.
        RichTextBoxCustom reposeStyled = await StyAide.NouveauAsync(ctx);
        RichTextBoxCustom reposeMd = await StyAide.NouveauAsync(ctx);

        void Selectionner(string mot)
        {
            rtb.SearchText = string.Empty;
            rtb.SearchText = mot;
            Exiger(rtb.FindNext(), $"sélection : « {mot} » introuvable");
            Exiger(TxtAide.TexteSelection(rtb) == mot,
                $"sélection : <{TxtAide.TexteSelection(rtb)}>, attendu <{mot}>");
        }

        // Après chaque mutation : sources liées lues AVANT les
        // getters CLR (une lecture CLR réaligne la DP et masquerait
        // une remontée manquante), triple exact, notifications
        // bornées, repose croisée des deux vues chaîne.
        async Task VerifierVues(string cas, string texte, string styled, string markdown,
            int avantTexte, int avantStyled, int avantMd, string? styledApresMarkdown = null)
        {
            Exiger(sourceStyled.Valeur == styled,
                $"{cas} : source StyledText liée <{sourceStyled.Valeur}>, attendu <{styled}> (vue périmée servie aux liés ?)");
            Exiger(sourceMd.Valeur == markdown,
                $"{cas} : source MarkdownText liée <{sourceMd.Valeur}>, attendu <{markdown}> (vue périmée servie aux liés ?)");
            int dTexte = changementsTexte - avantTexte;
            int dStyled = sourceStyled.Notifications - avantStyled;
            int dMd = sourceMd.Notifications - avantMd;
            ctx.Journal($"{cas} : notifications TextChanged {dTexte}, StyledText {dStyled}, MarkdownText {dMd}");
            Exiger(dTexte <= 3 && dStyled <= 3 && dMd <= 3,
                $"{cas} : notifications non bornées ({dTexte}/{dStyled}/{dMd}, attendu ≤ 3 chacune)");
            int stableS = sourceStyled.Notifications, stableM = sourceMd.Notifications, stableT = changementsTexte;
            await ctx.PomperAsync();
            Exiger(sourceStyled.Notifications == stableS && sourceMd.Notifications == stableM
                   && changementsTexte == stableT,
                $"{cas} : notifications continues après pompe (boucle)");
            Exiger(rtb.Text == texte, $"{cas} : Text <{rtb.Text}>, attendu <{texte}>");
            Exiger(rtb.StyledText == styled, $"{cas} : StyledText <{rtb.StyledText}>, attendu <{styled}>");
            Exiger(rtb.MarkdownText == markdown, $"{cas} : MarkdownText <{rtb.MarkdownText}>, attendu <{markdown}>");

            reposeStyled.StyledText = styled;
            await ctx.PomperAsync();
            Exiger(reposeStyled.Text == texte && reposeStyled.StyledText == styled
                   && reposeStyled.MarkdownText == markdown,
                $"{cas} : repose StyledText donne <{reposeStyled.Text}>/<{reposeStyled.StyledText}>/<{reposeStyled.MarkdownText}>");
            reposeMd.MarkdownText = markdown;
            await ctx.PomperAsync();
            string styledAttendu = styledApresMarkdown ?? styled;
            Exiger(reposeMd.Text == texte && reposeMd.MarkdownText == markdown
                   && reposeMd.StyledText == styledAttendu,
                $"{cas} : repose MarkdownText donne <{reposeMd.Text}>/<{reposeMd.StyledText}>/<{reposeMd.MarkdownText}>, attendu StyledText <{styledAttendu}>");
        }

        (int, int, int) Compteurs() => (changementsTexte, sourceStyled.Notifications, sourceMd.Notifications);

        // 1) Pose Text.
        ctx.Etape("pose Text");
        (int aT, int aS, int aM) = Compteurs();
        rtb.Text = "alpha beta gamma";
        await ctx.PomperAsync();
        await VerifierVues("pose Text", "alpha beta gamma", "alpha beta gamma", "alpha beta gamma", aT, aS, aM);

        // 2) Frappe.
        ctx.Etape("frappe");
        (aT, aS, aM) = Compteurs();
        TxtAide.InsererFin(interne, " delta");
        await ctx.PomperAsync();
        await VerifierVues("frappe", "alpha beta gamma delta", "alpha beta gamma delta",
            "alpha beta gamma delta", aT, aS, aM);

        // 3) Barre : gras sur la sélection « beta ».
        ctx.Etape("barre gras");
        Selectionner("beta");
        (aT, aS, aM) = Compteurs();
        Exiger(Lot5FAide.Basculer(btnGras), "barre gras : bascule UIA impossible");
        await ctx.PomperAsync();
        Exiger(btnGras.IsChecked == true, $"barre gras : IsChecked {btnGras.IsChecked}, attendu vrai");
        await VerifierVues("barre gras", "alpha beta gamma delta",
            "alpha [bold]beta[/bold] gamma delta", "alpha **beta** gamma delta", aT, aS, aM);

        // 4) Barre : police Arial sur la même sélection.
        ctx.Etape("barre police");
        Selectionner("beta");
        FontFamily? arial = Fonts.SystemFontFamilies.FirstOrDefault(f => f.Source == "Arial");
        Exiger(arial != null, "barre police : Arial absente des polices système");
        (aT, aS, aM) = Compteurs();
        if (arial != null) comboPolice.SelectedItem = arial;
        await ctx.PomperAsync();
        Exiger((comboPolice.SelectedItem as FontFamily)?.Source == "Arial",
            $"barre police : combo sur <{(comboPolice.SelectedItem as FontFamily)?.Source}>, attendu Arial (barre ≠ style effectif)");
        await VerifierVues("barre police", "alpha beta gamma delta",
            "alpha [font=Arial][bold]beta[/bold][/font] gamma delta", "alpha **beta** gamma delta",
            aT, aS, aM, styledApresMarkdown: "alpha [bold]beta[/bold] gamma delta");

        // 5) Barre : couleur rouge par la palette (pastille).
        ctx.Etape("barre couleur");
        Selectionner("beta");
        (aT, aS, aM) = Compteurs();
        var popupCouleur = TxtAide.Champ<System.Windows.Controls.Primitives.Popup>(rtb, "_popupCouleurTexte");
        if (popupCouleur?.IsOpen != true) Invoquer(rtb, "BasculerPopupCouleurTexte");
        await ctx.PomperAsync();
        ColorPickerCustom? picker = TxtAide.Champ<ColorPickerCustom>(rtb, "_pickerCouleurTexte");
        Exiger(picker != null, "barre couleur : picker introuvable");
        if (picker != null) CliquerPastille(picker, Colors.Red);
        await ctx.PomperAsync();
        if (popupCouleur?.IsOpen == true) Invoquer(rtb, "BasculerPopupCouleurTexte");
        await ctx.PomperAsync();
        Exiger((barreCouleur.Fill as SolidColorBrush)?.Color == Colors.Red,
            $"barre couleur : barre sur {(barreCouleur.Fill as SolidColorBrush)?.Color}, attendu rouge (barre ≠ style effectif)");
        await VerifierVues("barre couleur", "alpha beta gamma delta",
            "alpha [font=Arial][color=#FF0000][bold]beta[/bold][/color][/font] gamma delta",
            "alpha **beta** gamma delta", aT, aS, aM,
            styledApresMarkdown: "alpha [bold]beta[/bold] gamma delta");

        // 6) Pose Document construit par code.
        ctx.Etape("pose Document");
        var doc = new FlowDocument();
        // Signature titre du renderer (gras + échelle des
        // titres, StyledTextFlowDocument.DetecterTitre) :
        // un paragraphe à 20 pt sans gras est un grand
        // texte, pas un titre (correction sincère push 234,
        // journal 268 : la construction d'origine posait la
        // taille seule, hors contrat de titre).
        var pTitre = new Paragraph { FontSize = 20, FontWeight = FontWeights.Bold };
        pTitre.Inlines.Add(new Run("Titre"));
        doc.Blocks.Add(pTitre);
        var pCorps = new Paragraph();
        pCorps.Inlines.Add(new Run("mot") { FontStyle = FontStyles.Italic });
        pCorps.Inlines.Add(new Run(" suite"));
        doc.Blocks.Add(pCorps);
        (aT, aS, aM) = Compteurs();
        rtb.Document = doc;
        await ctx.PomperAsync();
        await VerifierVues("pose Document", "Titre\r\n\r\nmot suite",
            "[h2]Titre[/h2]\n\n[italic]mot[/italic] suite", "## Titre\n\n*mot* suite", aT, aS, aM);

        // 7) Pose StyledText : la source Markdown liée doit suivre
        // sans lecture CLR (discriminant de la remontée croisée).
        ctx.Etape("pose StyledText");
        (aT, aS, aM) = Compteurs();
        rtb.StyledText = "[h1]Grand[/h1]\n\nTexte [color=#0000FF]bleu[/color] et [bold]gras[/bold]";
        await ctx.PomperAsync();
        await VerifierVues("pose StyledText", "Grand\r\n\r\nTexte bleu et gras",
            "[h1]Grand[/h1]\n\nTexte [color=#0000FF]bleu[/color] et [bold]gras[/bold]",
            "# Grand\n\nTexte bleu et **gras**", aT, aS, aM,
            styledApresMarkdown: "[h1]Grand[/h1]\n\nTexte bleu et [bold]gras[/bold]");

        // État de la barre après pose StyledText : la sélection
        // pilote les coches et la barre couleur.
        ctx.Etape("barre après pose");
        Selectionner("gras");
        await ctx.PomperAsync();
        Exiger(btnGras.IsChecked == true,
            $"barre après pose : gras coché {btnGras.IsChecked} sur « gras », attendu vrai");
        Selectionner("bleu");
        await ctx.PomperAsync();
        Exiger(btnGras.IsChecked == false,
            $"barre après pose : gras coché {btnGras.IsChecked} sur « bleu », attendu faux");
        Exiger((barreCouleur.Fill as SolidColorBrush)?.Color == Colors.Blue,
            $"barre après pose : barre sur {(barreCouleur.Fill as SolidColorBrush)?.Color}, attendu bleu");

        // 8) Pose MarkdownText.
        ctx.Etape("pose MarkdownText");
        (aT, aS, aM) = Compteurs();
        rtb.MarkdownText = "## Petit\n\nTexte *ital* et **gras**";
        await ctx.PomperAsync();
        await VerifierVues("pose MarkdownText", "Petit\r\n\r\nTexte ital et gras",
            "[h2]Petit[/h2]\n\nTexte [italic]ital[/italic] et [bold]gras[/bold]",
            "## Petit\n\nTexte *ital* et **gras**", aT, aS, aM);

        // 9) Undo/Redo : les trois vues suivent l'historique.
        ctx.Etape("undo redo");
        (aT, aS, aM) = Compteurs();
        rtb.Undo();
        await ctx.PomperAsync();
        await VerifierVues("undo", "Grand\r\n\r\nTexte bleu et gras",
            "[h1]Grand[/h1]\n\nTexte [color=#0000FF]bleu[/color] et [bold]gras[/bold]",
            "# Grand\n\nTexte bleu et **gras**", aT, aS, aM,
            styledApresMarkdown: "[h1]Grand[/h1]\n\nTexte bleu et [bold]gras[/bold]");
        (aT, aS, aM) = Compteurs();
        rtb.Redo();
        await ctx.PomperAsync();
        await VerifierVues("redo", "Petit\r\n\r\nTexte ital et gras",
            "[h2]Petit[/h2]\n\nTexte [italic]ital[/italic] et [bold]gras[/bold]",
            "## Petit\n\nTexte *ital* et **gras**", aT, aS, aM);

        // 10) Édition de bloc en aperçu : la confirmation par
        // plage remonte les deux vues liées (discriminant de la
        // remontée de TerminerEditionBloc).
        ctx.Etape("édition de bloc");
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        rtb.MarkdownText = "# Source\n\npara **gras**";
        await ctx.PomperAsync();
        Exiger(sourceMd.Valeur == rtb.Text, "édition de bloc : source Markdown ≠ Text en aperçu");
        var champExterne = new TextBox { Width = 200 };
        ctx.Zone.Children.Add(champExterne);
        TextBox? editeur = await TxtAide.CommencerEditionAsync(rtb, ctx);
        Exiger(editeur != null, "édition de bloc : aucun champ d'édition apparu (F2)");
        if (editeur != null)
        {
            editeur.Text = "# Source éditée";
            await ctx.PomperAsync();
            bool etablie = false;
            for (int essai = 0; essai < 100 && !etablie; essai++)
            {
                etablie = rtb.GetType().GetField("_editionEtablie",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.GetValue(rtb) is true;
                if (!etablie) await ctx.AttendreAsync(20);
            }
            Exiger(etablie, "édition de bloc : _editionEtablie faux après 2 s");
            (aT, aS, aM) = Compteurs();
            champExterne.Focus();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(30);
            Exiger(TxtAide.EditeurBloc(rtb) == null, "édition de bloc : éditeur encore ouvert après confirmation");
            Exiger(sourceMd.Valeur == "# Source éditée\n\npara **gras**",
                $"édition de bloc : source Markdown liée <{sourceMd.Valeur}> (vue périmée ?)");
            Exiger(sourceStyled.Valeur == "# Source éditée\n\npara **gras**",
                $"édition de bloc : source StyledText liée <{sourceStyled.Valeur}> (vue périmée servie aux liés ?)");
            int dTexteBloc = changementsTexte - aT;
            ctx.Journal($"édition de bloc : notifications TextChanged {dTexteBloc}, " +
                $"StyledText {sourceStyled.Notifications - aS}, MarkdownText {sourceMd.Notifications - aM}");
            Exiger(dTexteBloc <= 3 && sourceStyled.Notifications - aS <= 3 && sourceMd.Notifications - aM <= 3,
                "édition de bloc : notifications non bornées");
            Exiger(rtb.Text == "# Source éditée\n\npara **gras**", $"édition de bloc : Text <{rtb.Text}>");
            Exiger(rtb.StyledText == "# Source éditée\n\npara **gras**",
                $"édition de bloc : StyledText <{rtb.StyledText}>");
            Exiger(TxtAide.TexteApercu(rtb).Contains("Source éditée"),
                "édition de bloc : aperçu non re-rendu sur le titre édité");
        }
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        Exiger(sourceMd.Valeur == "\\# Source éditée\n\npara \\*\\*gras\\*\\*",
            $"bascule hors aperçu : source Markdown liée <{sourceMd.Valeur}> (vue périmée ?)");
        Exiger(rtb.MarkdownText == "\\# Source éditée\n\npara \\*\\*gras\\*\\*",
            $"bascule hors aperçu : MarkdownText <{rtb.MarkdownText}>");
        Exiger(sourceStyled.Valeur == "# Source éditée\n\npara **gras**",
            $"bascule hors aperçu : source StyledText liée <{sourceStyled.Valeur}>");

        // Piège journal-seul push 237 (STY-06) : au journal
        // 271, barre police 1 231 ms et barre couleur 960 ms
        // (39/59 au 270) sans maillon librairie nommé. Le
        // piège rejoue les deux gestes sur un témoin séparé,
        // phases séparées (énumération des polices système,
        // application combo, ouverture popup, clic pastille,
        // fermetures, pompes), cpu processus et GC par
        // phase, deuxième passage chaud des deux gestes, et
        // témoins natifs (énumération seule = coût natif des
        // polices ; popup natif simple). Seuils
        // pré-enregistrés : chaud < 20 % du froid par geste
        // -> one-shot premier accès (candidat warm-up
        // harnais type TXT-09/SEC-23, décision Samuel) ;
        // phase application >= 50 % du geste froid ET chaud
        // >= 50 % du froid -> levier librairie sur la phase
        // nommée ; cpu < 25 % du wall sur les phases
        // dominantes -> attente hôte ; énumération >= 50 %
        // du geste police froid -> coût natif des polices.
        // Journal-seul, temps exclu, aucune assertion,
        // verdict inchangé.
        var chronoPiegeSty06 = System.Diagnostics.Stopwatch.StartNew();
        RichTextBoxCustom? temoinSty06 = null;
        try
        {
            ctx.Journal("PIEGE-STY06 seuils pré-enregistrés (push 237) : chaud<20%froid par geste -> one-shot premier accès ; application>=50%froid et chaud>=50%froid -> levier librairie phase nommée ; cpu<25%wall phases dominantes -> attente hôte ; énumération>=50%police froid -> coût natif polices ; journal-seul, temps exclu");
            long CpuProcMs() => (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
            async Task<(long Wall, long Cpu, long Gc0, long Gc1, long Gc2)> PhaseSty06(Func<Task> action)
            {
                long cpu0 = CpuProcMs();
                int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                await action();
                sw.Stop();
                return (sw.ElapsedMilliseconds, CpuProcMs() - cpu0,
                    GC.CollectionCount(0) - g0, GC.CollectionCount(1) - g1, GC.CollectionCount(2) - g2);
            }
            string FmtSty06((long Wall, long Cpu, long Gc0, long Gc1, long Gc2) m) =>
                $"wall={m.Wall} cpu={m.Cpu} gc={m.Gc0}/{m.Gc1}/{m.Gc2}";

            temoinSty06 = new RichTextBoxCustom { Width = 900, Height = 300, ShowToolbar = true };
            ctx.Zone.Children.Add(temoinSty06);
            await ctx.PomperAsync();
            temoinSty06.Text = "alpha beta gamma delta";
            await ctx.PomperAsync();
            ComboBox? comboT = Lot5FAide.Partie<ComboBox>(temoinSty06, "PART_ComboPolice");
            var popupT = TxtAide.Champ<System.Windows.Controls.Primitives.Popup>(temoinSty06, "_popupCouleurTexte");
            void SelectionnerT()
            {
                temoinSty06!.SearchText = string.Empty;
                temoinSty06.SearchText = "beta";
                temoinSty06.FindNext();
            }

            // Témoin natif énumération (coût système des
            // polices, hors librairie) : première énumération
            // du piège puis seconde immédiate.
            FontFamily? arialT = null;
            var enum1 = await PhaseSty06(() =>
            {
                int nb = 0;
                foreach (FontFamily f in Fonts.SystemFontFamilies)
                {
                    nb++;
                    if (f.Source == "Arial") arialT = f;
                }
                ctx.Journal($"PIEGE-STY06 enum polices n={nb}");
                return Task.CompletedTask;
            });
            var enum2 = await PhaseSty06(() =>
            {
                int nb = 0;
                foreach (FontFamily f in Fonts.SystemFontFamilies) nb++;
                return Task.CompletedTask;
            });
            ctx.Journal($"PIEGE-STY06-ENUM 1re {FmtSty06(enum1)} ; 2e {FmtSty06(enum2)}");

            // Geste police froid : application combo sur
            // sélection + pompe, puis layout forcé.
            SelectionnerT();
            await ctx.PomperAsync();
            var policeFroid = await PhaseSty06(async () =>
            {
                if (comboT != null && arialT != null) comboT.SelectedItem = arialT;
                await ctx.PomperAsync();
            });
            var policeFroidLayout = await PhaseSty06(() => { temoinSty06!.UpdateLayout(); return Task.CompletedTask; });
            ctx.Journal($"PIEGE-STY06-POLICE-FROID application {FmtSty06(policeFroid)} ; layout {FmtSty06(policeFroidLayout)}");

            // Geste police chaud : autre police système.
            FontFamily? autreT = Fonts.SystemFontFamilies.FirstOrDefault(f => f.Source == "Georgia")
                ?? Fonts.SystemFontFamilies.FirstOrDefault(f => f.Source == "Verdana");
            SelectionnerT();
            await ctx.PomperAsync();
            var policeChaud = await PhaseSty06(async () =>
            {
                if (comboT != null && autreT != null) comboT.SelectedItem = autreT;
                await ctx.PomperAsync();
            });
            var policeChaudLayout = await PhaseSty06(() => { temoinSty06!.UpdateLayout(); return Task.CompletedTask; });
            ctx.Journal($"PIEGE-STY06-POLICE-CHAUD application {FmtSty06(policeChaud)} ; layout {FmtSty06(policeChaudLayout)}");

            // Geste couleur froid : ouverture popup, clic
            // pastille, fermeture.
            SelectionnerT();
            await ctx.PomperAsync();
            var couleurOuvrir = await PhaseSty06(async () =>
            {
                if (popupT?.IsOpen != true) Invoquer(temoinSty06!, "BasculerPopupCouleurTexte");
                await ctx.PomperAsync();
                temoinSty06!.UpdateLayout();
            });
            ColorPickerCustom? pickerT = TxtAide.Champ<ColorPickerCustom>(temoinSty06, "_pickerCouleurTexte");
            var couleurClic = await PhaseSty06(async () =>
            {
                if (pickerT != null) CliquerPastille(pickerT, Colors.Red);
                await ctx.PomperAsync();
            });
            var couleurFermer = await PhaseSty06(async () =>
            {
                if (popupT?.IsOpen == true) Invoquer(temoinSty06!, "BasculerPopupCouleurTexte");
                await ctx.PomperAsync();
            });
            ctx.Journal($"PIEGE-STY06-COULEUR-FROID ouvrir {FmtSty06(couleurOuvrir)} ; clic {FmtSty06(couleurClic)} ; fermer {FmtSty06(couleurFermer)}");

            // Geste couleur chaud : réouverture + autre couleur.
            SelectionnerT();
            await ctx.PomperAsync();
            var couleurOuvrir2 = await PhaseSty06(async () =>
            {
                if (popupT?.IsOpen != true) Invoquer(temoinSty06!, "BasculerPopupCouleurTexte");
                await ctx.PomperAsync();
                temoinSty06!.UpdateLayout();
            });
            var couleurClic2 = await PhaseSty06(async () =>
            {
                if (pickerT != null) CliquerPastille(pickerT, Colors.Blue);
                await ctx.PomperAsync();
            });
            var couleurFermer2 = await PhaseSty06(async () =>
            {
                if (popupT?.IsOpen == true) Invoquer(temoinSty06!, "BasculerPopupCouleurTexte");
                await ctx.PomperAsync();
            });
            ctx.Journal($"PIEGE-STY06-COULEUR-CHAUD ouvrir {FmtSty06(couleurOuvrir2)} ; clic {FmtSty06(couleurClic2)} ; fermer {FmtSty06(couleurFermer2)}");

            // Témoin natif popup simple : ouverture/fermeture
            // d'un Popup WPF sans contenu librairie.
            var popupNatif = new System.Windows.Controls.Primitives.Popup
            {
                PlacementTarget = temoinSty06,
                Child = new Border { Width = 120, Height = 80, Background = Brushes.White }
            };
            var natifOuvrir = await PhaseSty06(async () => { popupNatif.IsOpen = true; await ctx.PomperAsync(); });
            var natifFermer = await PhaseSty06(async () => { popupNatif.IsOpen = false; await ctx.PomperAsync(); });
            ctx.Journal($"PIEGE-STY06-NATIF popup ouvrir {FmtSty06(natifOuvrir)} ; fermer {FmtSty06(natifFermer)}");

            long policeFroidTotal = policeFroid.Wall + policeFroidLayout.Wall;
            long policeChaudTotal = policeChaud.Wall + policeChaudLayout.Wall;
            long couleurFroidTotal = couleurOuvrir.Wall + couleurClic.Wall + couleurFermer.Wall;
            long couleurChaudTotal = couleurOuvrir2.Wall + couleurClic2.Wall + couleurFermer2.Wall;
            bool policeOneShot = policeFroidTotal > 0 && policeChaudTotal < policeFroidTotal / 5;
            bool couleurOneShot = couleurFroidTotal > 0 && couleurChaudTotal < couleurFroidTotal / 5;
            bool policeLevier = policeFroidTotal > 0 && policeFroid.Wall * 2 >= policeFroidTotal && policeChaudTotal * 2 >= policeFroidTotal;
            bool couleurLevier = couleurFroidTotal > 0 && couleurClic.Wall * 2 >= couleurFroidTotal && couleurChaudTotal * 2 >= couleurFroidTotal;
            bool enumDominante = policeFroidTotal + enum1.Wall > 0 && enum1.Wall * 2 >= policeFroidTotal + enum1.Wall;
            ctx.Journal($"PIEGE-STY06-LECTURE police froid={policeFroidTotal} chaud={policeChaudTotal} oneShot={policeOneShot} levierApplication={policeLevier} ; couleur froid={couleurFroidTotal} chaud={couleurChaudTotal} oneShot={couleurOneShot} levierClic={couleurLevier} ; enumDominante={enumDominante} ; seuils : chaud<20%froid -> one-shot ; application>=50%froid et chaud>=50%froid -> levier librairie ; enum>=50% -> coût natif polices");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-STY06 échec du piège (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }
        finally
        {
            if (temoinSty06 != null) ctx.Zone.Children.Remove(temoinSty06);
        }
        ctx.ExclureTempsJournalSeul(chronoPiegeSty06.ElapsedMilliseconds, "piège STY-06 discriminant barre police/couleur (push 237)");

        ctx.Zone.Children.Remove(reposeStyled);
        ctx.Zone.Children.Remove(reposeMd);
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
// STY-08 — Conversions croisées Markdown ↔ StyledText
// =====================================================================

public sealed class StyConversionsCroisees : ScenarioBase
{
    public override string Id => "STY-08";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "Conversions croisées : Markdown→Styled→document et Styled→Markdown→document, pertes exactes";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Markdown monde réel (titres, emphases, liens, listes imbriquées puces " +
        "et ordonnées, code inline et bloc, citation, tableau GFM aligné avec " +
        "\\| et code+pipe) → StyledText → contrôle neuf : styles " +
        "Markdown-exprimables identiques, texte brut identique, tableau " +
        "dégradé en texte seul D2 caractère pour caractère. StyledText " +
        "complet (12 balises + blocs) → MarkdownText → contrôle neuf : " +
        "pertes exactement documentées (police, couleur, taille, souligné, " +
        "surlignage, sup/sub, alignement) et rien d'autre. Échappements " +
        "croisés (*, #, [, | littéraux) survivant aux deux allers-retours. " +
        "Instabilités fuzz préexistantes testées nommément : tabulation " +
        "dans un lien, code+pipe en cellule de tableau.";

    // Plafond : deux conversions complètes + reposes en contrôles
    // neufs + comparaisons de styles run par run ; coût dominant =
    // constructions de documents et pompes ; 3 000 ms.
    public override long SeuilLentMs => 3000;

    // Texte brut normalisé pour comparer deux documents dont les
    // séparateurs de blocs/cellules diffèrent (tableau vs texte
    // dégradé) : blancs réduits à un espace.
    private static string BrutNormalise(string texte)
    {
        var sb = new StringBuilder();
        bool blanc = false;
        foreach (char c in texte)
        {
            if (char.IsWhiteSpace(c)) { blanc = sb.Length > 0; continue; }
            if (blanc) { sb.Append(' '); blanc = false; }
            sb.Append(c);
        }
        return sb.ToString();
    }

    // Signature Markdown-exprimable d'un run : ce que la
    // conversion croisée doit préserver.
    // Le barré n'entre pas dans la signature : le rendu Markdown
    // pose sa décoration sur le Span ancêtre (StyAide.Runs lit
    // celle du run) — il est prouvé par l'égalité des chaînes
    // StyledText, plus forte qu'une signature de run.
    private static string Signature(StyAide.RunEffectif r)
        => $"{r.Texte}|gras={r.Gras}|ital={r.Italique}|lien={r.Lien}|code={r.Police == "Consolas"}|taillePara={r.TailleParagraphe}";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        // ---------- (a) Markdown monde réel → Styled → document ----------
        ctx.Etape("monde réel vers Styled");
        const string mondeReel =
            "# Critique du film\n\n" +
            "Un film **excellent**, surtout la *scène finale* et le ~~générique~~.\n\n" +
            "## Points forts\n\n" +
            "- Acteurs solides\n- Photo soignée\n  - Lumière naturelle\n- Étapes\n  1. Premier pas\n  2. Deuxième pas\n\n" +
            "> À revoir en famille\n\n" +
            "```\nnote = 9/10\n```\n\n" +
            "| critère | note | avis |\n| --- | ---: | :---: |\n" +
            "| jeu \\| scène | `9/10` | **fort** |\n" +
            "| `a|b` | 8 | [fiche](https://exemple.com) |\n\n" +
            "Voir [la fiche](https://exemple.com/film) et `code` inline.";
        // Canonique attendue : le pipe du code de cellule part en
        // \| (forme GFM, STY-08 push 233), le reste est la forme
        // déjà prouvée par STY-13/STY-15.
        const string mondeCanonique =
            "# Critique du film\n\n" +
            "Un film **excellent**, surtout la *scène finale* et le ~~générique~~.\n\n" +
            "## Points forts\n\n" +
            "- Acteurs solides\n- Photo soignée\n  - Lumière naturelle\n- Étapes\n  1. Premier pas\n  2. Deuxième pas\n\n" +
            "> À revoir en famille\n\n" +
            "```\nnote = 9/10\n```\n\n" +
            "| critère | note | avis |\n| --- | ---: | :---: |\n" +
            "| jeu \\| scène | `9/10` | **fort** |\n" +
            "| `a\\|b` | 8 | [fiche](https://exemple.com) |\n\n" +
            "Voir [la fiche](https://exemple.com/film) et `code` inline.";
        string md1 = await StyAide.AllerRetourMarkdownAsync(ctx, rtb, mondeReel, fautes, "monde réel");
        Exiger(md1 == mondeCanonique, $"monde réel : canonique <{md1}>");
        string texte1 = rtb.Text;
        string styled1 = rtb.StyledText;
        ctx.Journal($"monde réel : StyledText croisé <{styled1}>");
        Exiger(styled1.Contains("[h1]Critique du film[/h1]"), "monde réel : [h1] absent du StyledText croisé");
        Exiger(styled1.Contains("[bold]excellent[/bold]"), "monde réel : gras absent du StyledText croisé");
        Exiger(styled1.Contains("[italic]scène finale[/italic]"), "monde réel : italique absent du StyledText croisé");
        Exiger(styled1.Contains("[strikethrough]générique[/strikethrough]"), "monde réel : barré absent du StyledText croisé");
        Exiger(styled1.Contains("[h2]Points forts[/h2]"), "monde réel : [h2] absent du StyledText croisé");
        Exiger(styled1.Contains("[list=ordered]"), $"monde réel : sous-liste ordonnée absente <{styled1}>");
        Exiger(styled1.Contains("[quote]\nÀ revoir en famille\n[/quote]"), "monde réel : citation absente du StyledText croisé");
        Exiger(styled1.Contains("[codeblock]\nnote = 9/10\n[/codeblock]"), "monde réel : codeblock absent du StyledText croisé");
        Exiger(styled1.Contains("[link=https://exemple.com/film]la fiche[/link]"), "monde réel : lien absent du StyledText croisé");
        Exiger(styled1.Contains("[code]code[/code]"), "monde réel : code inline absent du StyledText croisé");
        // Tableau → texte seul D2, caractère pour caractère.
        Exiger(styled1.Contains("critère note avis\njeu | scène 9/10 fort\na|b 8 fiche"),
            $"monde réel : dégradation D2 du tableau <{styled1}>");
        List<StyAide.RunEffectif> runs1 = StyAide.Runs(rtb.Document);
        Exiger(StyAide.RunContenant(runs1, "a|b")?.Police == "Consolas",
            "monde réel : code de cellule a|b sans police code (pipe du code perdu ?)");
        Table? table1 = StyAide.PremierTableau(rtb.Document);
        Exiger(table1 != null && table1.Columns.Count == 3, "monde réel : tableau 3 colonnes absent");

        // Repose StyledText dans un contrôle neuf : mêmes vues,
        // tableau dégradé en texte (D2) dans la vue Markdown.
        ctx.Etape("repose Styled monde réel");
        RichTextBoxCustom neufStyled = await StyAide.NouveauAsync(ctx);
        neufStyled.StyledText = styled1;
        await ctx.PomperAsync();
        Exiger(neufStyled.StyledText == styled1,
            $"repose Styled : <{neufStyled.StyledText}>, attendu <{styled1}>");
        Exiger(BrutNormalise(neufStyled.Text) == BrutNormalise(texte1),
            $"repose Styled : texte brut <{neufStyled.Text}> != <{texte1}>");
        Exiger(StyAide.PremierTableau(neufStyled.Document) == null,
            "repose Styled : un tableau est réapparu (D2 violée)");
        string mdDegrade = neufStyled.MarkdownText;
        Exiger(mdDegrade.Contains("critère note avis jeu | scène 9/10 fort a|b 8 fiche"),
            $"repose Styled : tableau non dégradé en texte dans Markdown <{mdDegrade}>");
        Exiger(!mdDegrade.Contains("| ---"), "repose Styled : séparation de tableau réémise (D2 violée)");
        // Styles Markdown-exprimables identiques, run par run,
        // hors cellules du tableau (dégradées D2 des deux côtés :
        // les runs de cellules de l'original portent gras/lien/code
        // que la dégradation perd, perte documentée).
        string[] cellules = { "critère", "note", "avis", "jeu | scène", "9/10", "fort", "a|b", "8", "fiche" };
        var signatures1 = runs1
            .Where(r => !cellules.Contains(r.Texte) && r.Texte != "\n")
            .Select(Signature).ToList();
        // Côté repose, le tableau dégradé est un paragraphe à
        // sauts de ligne : ses trois rangées et ses sauts sont
        // exclus comme les cellules de l'original.
        var signaturesNeuf = StyAide.Runs(neufStyled.Document)
            .Where(r => !cellules.Contains(r.Texte) && r.Texte != "\n"
                        && !r.Texte.Contains("critère note avis")
                        && !r.Texte.Contains("9/10 fort") && !r.Texte.Contains("a|b 8"))
            .Select(Signature).ToList();
        Exiger(signaturesNeuf.SequenceEqual(signatures1),
            $"repose Styled : signatures Markdown-exprimables divergentes\n  original : {string.Join(" ; ", signatures1)}\n  repose : {string.Join(" ; ", signaturesNeuf)}");

        // Repose MarkdownText canonique dans un contrôle neuf :
        // le tableau revient pour vrai, StyledText identique.
        ctx.Etape("repose Markdown monde réel");
        RichTextBoxCustom neufMd = await StyAide.NouveauAsync(ctx);
        neufMd.MarkdownText = md1;
        await ctx.PomperAsync();
        Exiger(neufMd.StyledText == styled1,
            $"repose Markdown : StyledText <{neufMd.StyledText}>, attendu <{styled1}>");
        Exiger(BrutNormalise(neufMd.Text) == BrutNormalise(texte1),
            "repose Markdown : texte brut divergent");
        Table? tableNeuf = StyAide.PremierTableau(neufMd.Document);
        Exiger(tableNeuf != null && tableNeuf.Columns.Count == 3,
            "repose Markdown : tableau absent après repose");
        if (tableNeuf != null)
        {
            TableRowGroup? groupe = tableNeuf.RowGroups.FirstOrDefault();
            Paragraph? droite = groupe?.Rows[1].Cells[1].Blocks.OfType<Paragraph>().FirstOrDefault();
            Paragraph? centre = groupe?.Rows[1].Cells[2].Blocks.OfType<Paragraph>().FirstOrDefault();
            Exiger(droite?.TextAlignment == TextAlignment.Right && centre?.TextAlignment == TextAlignment.Center,
                $"repose Markdown : alignements droite={droite?.TextAlignment} centre={centre?.TextAlignment}");
        }

        // ---------- (b) Styled complet → Markdown → document ----------
        ctx.Etape("Styled complet vers Markdown");
        const string styledComplet =
            "[h1]Titre un[/h1]\n\n[h3]Sous-titre[/h3]\n\n" +
            "Para [bold]gras[/bold] [italic]ital[/italic] [underline]soul[/underline] " +
            "[strikethrough]barré[/strikethrough] [font=Georgia]police[/font] [size=20]taille[/size] " +
            "[color=#FF0000]rouge[/color] [highlight=#FFFF00]surligné[/highlight] [sup]sup[/sup] " +
            "[sub]sub[/sub] [code]code[/code] [link=https://exemple.com]lien[/link].\n\n" +
            "[align=center]Centré[/align]\n\n" +
            "[quote]\nCitation [bold]forte[/bold]\n[/quote]\n\n" +
            "[list][item]puce[/item][item]deux[/item][/list]\n\n" +
            "[list=ordered][item]un[/item][item]deux[/item][/list]\n\n" +
            "[codeblock]\nvar x = 1;\n[/codeblock]\n\n[hr]";
        const string markdownAttendu =
            "# Titre un\n\n### Sous-titre\n\n" +
            "Para **gras** *ital* soul ~~barré~~ police taille rouge surligné sup sub " +
            "`code` [lien](https://exemple.com).\n\n" +
            "Centré\n\n> Citation **forte**\n\n" +
            "- puce\n- deux\n\n1. un\n2. deux\n\n```\nvar x = 1;\n```\n\n---";
        string styledB = await StyAide.AllerRetourAsync(ctx, rtb, styledComplet, fautes, "Styled complet");
        Exiger(styledB == styledComplet, $"Styled complet : canonique <{styledB}>");
        string texteB = rtb.Text;
        string mdB = rtb.MarkdownText;
        Exiger(mdB == markdownAttendu, $"Styled complet : MarkdownText <{mdB}>, attendu <{markdownAttendu}>");

        ctx.Etape("repose Markdown Styled complet");
        RichTextBoxCustom neufB = await StyAide.NouveauAsync(ctx);
        neufB.MarkdownText = mdB;
        await ctx.PomperAsync();
        const string styledDegrade =
            "[h1]Titre un[/h1]\n\n[h3]Sous-titre[/h3]\n\n" +
            "Para [bold]gras[/bold] [italic]ital[/italic] soul " +
            "[strikethrough]barré[/strikethrough] police taille rouge surligné sup sub " +
            "[code]code[/code] [link=https://exemple.com]lien[/link].\n\n" +
            "Centré\n\n[quote]\nCitation [bold]forte[/bold]\n[/quote]\n\n" +
            "[list][item]puce[/item][item]deux[/item][/list]\n\n" +
            "[list=ordered][item]un[/item][item]deux[/item][/list]\n\n" +
            "[codeblock]\nvar x = 1;\n[/codeblock]\n\n[hr]";
        Exiger(neufB.StyledText == styledDegrade,
            $"repose Markdown : StyledText <{neufB.StyledText}>, attendu pertes exactes <{styledDegrade}>");
        Exiger(neufB.MarkdownText == mdB, "repose Markdown : MarkdownText non stable (point fixe manqué)");
        Exiger(neufB.Text == texteB,
            $"repose Markdown : Text <{neufB.Text}> != <{texteB}> (texte brut non identique)");
        // Pertes exactement documentées, rien d'autre : les
        // balises perdues sont absentes, les conservées présentes.
        foreach (string perdue in new[] { "[font=", "[size=", "[color=", "[highlight=", "[underline]", "[sup]", "[sub]", "[align=" })
            Exiger(!neufB.StyledText.Contains(perdue), $"pertes : {perdue} survit à tort dans <{neufB.StyledText}>");
        foreach (string conservee in new[] { "[bold]", "[italic]", "[strikethrough]", "[code]", "[link=", "[h1]", "[h3]", "[quote]", "[list]", "[list=ordered]", "[codeblock]", "[hr]" })
            Exiger(neufB.StyledText.Contains(conservee), $"pertes : {conservee} perdu à tort dans <{neufB.StyledText}>");
        List<StyAide.RunEffectif> runsB = StyAide.Runs(neufB.Document);
        Exiger(StyAide.RunContenant(runsB, "soul")?.Souligne == false, "pertes : souligné survit dans le document reconstruit");
        Exiger(StyAide.RunContenant(runsB, "rouge")?.Couleur != "#FF0000", "pertes : couleur survit dans le document reconstruit");
        Exiger(StyAide.RunContenant(runsB, "surligné")?.Fond != "#FFFF00", "pertes : surlignage survit dans le document reconstruit");
        Exiger(StyAide.RunContenant(runsB, "police")?.Police != "Georgia", "pertes : police survit dans le document reconstruit");
        StyAide.RunEffectif? runTaille = StyAide.RunContenant(runsB, "taille");
        Exiger(runTaille != null && Math.Abs(runTaille.Taille - runTaille.TailleParagraphe) < 0.01,
            $"pertes : taille {runTaille?.Taille} != défaut paragraphe {runTaille?.TailleParagraphe}");
        Exiger(StyAide.RunContenant(runsB, "sup")?.Position == BaselineAlignment.Baseline, "pertes : exposant survit");
        Exiger(StyAide.RunContenant(runsB, "sub")?.Position == BaselineAlignment.Baseline, "pertes : indice survit");
        Paragraph? paraCentre = StyAide.Paragraphes(neufB.Document)
            .FirstOrDefault(p => new TextRange(p.ContentStart, p.ContentEnd).Text.Contains("Centré"));
        Exiger(paraCentre?.TextAlignment == TextAlignment.Left,
            $"pertes : alignement centre survit ({paraCentre?.TextAlignment})");
        Exiger(StyAide.RunContenant(runsB, "gras")?.Gras == true, "conservés : gras perdu");
        Exiger(StyAide.RunContenant(runsB, "lien")?.Lien != null, "conservés : lien perdu");
        Exiger(StyAide.RunContenant(runsB, "code")?.Police == "Consolas", "conservés : code perdu");

        // ---------- (c) Échappements croisés ----------
        ctx.Etape("échappements croisés");
        const string brutEchappe = "Étoile * dièse # crochet [ pipe | backslash \\ fin";
        string styledEchappe = await StyAide.AllerRetourAsync(ctx, rtb,
            "Étoile * dièse # crochet \\[ pipe | backslash \\\\ fin", fautes, "échappés Styled");
        Exiger(rtb.Text == brutEchappe, $"échappés : Text <{rtb.Text}>, attendu <{brutEchappe}>");
        string mdEchappe = rtb.MarkdownText;
        Exiger(mdEchappe == "Étoile \\* dièse # crochet \\[ pipe | backslash \\\\ fin",
            $"échappés : MarkdownText <{mdEchappe}> (attendu \\* et \\[, # et | littéraux hors début de ligne)");
        Exiger(styledEchappe.Contains("*") && !styledEchappe.Contains("\\*"),
            $"échappés : StyledText <{styledEchappe}> (* doit rester littéral, sans échappement Markdown)");
        RichTextBoxCustom neufEchappe = await StyAide.NouveauAsync(ctx);
        neufEchappe.MarkdownText = mdEchappe;
        await ctx.PomperAsync();
        Exiger(neufEchappe.Text == brutEchappe, $"échappés repose Markdown : Text <{neufEchappe.Text}>");
        Exiger(neufEchappe.StyledText == styledEchappe,
            $"échappés repose Markdown : StyledText <{neufEchappe.StyledText}> != <{styledEchappe}>");
        neufEchappe.StyledText = styledEchappe;
        await ctx.PomperAsync();
        Exiger(neufEchappe.MarkdownText == mdEchappe,
            $"échappés repose Styled : MarkdownText <{neufEchappe.MarkdownText}> != <{mdEchappe}>");
        // Débuts de ligne : # et * littéraux en tête de paragraphe.
        string styledDebuts = await StyAide.AllerRetourAsync(ctx, rtb,
            "# titre\n\n* étoile\n\n| pipe", fautes, "débuts de ligne");
        string mdDebuts = rtb.MarkdownText;
        Exiger(mdDebuts == "\\# titre\n\n\\* étoile\n\n| pipe",
            $"débuts de ligne : MarkdownText <{mdDebuts}> (attendu \\# et \\* en tête)");
        neufEchappe.MarkdownText = mdDebuts;
        await ctx.PomperAsync();
        Exiger(neufEchappe.Text == "# titre\r\n\r\n* étoile\r\n\r\n| pipe",
            $"débuts de ligne repose : Text <{neufEchappe.Text}>");
        Exiger(neufEchappe.StyledText == styledDebuts,
            $"débuts de ligne repose : StyledText <{neufEchappe.StyledText}> != <{styledDebuts}>");
        Exiger(StyAide.Paragraphes(neufEchappe.Document).All(p => Math.Abs(p.FontSize - 24) > 0.01),
            "débuts de ligne : # littéral relu comme titre");

        // ---------- (d) Instabilités fuzz préexistantes ----------
        // Tabulation dans un lien : chaque forme doit tenir les
        // deux allers-retours et la conversion croisée, tabulation
        // et lien préservés.
        ctx.Etape("fuzz tabulation lien");
        string[] casTab =
        {
            "[link=https://exemple.com]a\tb[/link]",
            "x [link=https://exemple.com]\tmot[/link] y",
            "x [link=https://exemple.com]mot\t[/link] y",
            "[link=https://exemple.com][bold]a\tb[/bold][/link]",
            "[list][item][link=https://exemple.com]a\tb[/link][/item][/list]",
        };
        foreach (string cas in casTab)
        {
            string canonique = await StyAide.AllerRetourAsync(ctx, rtb, cas, fautes, $"tab lien <{cas}>");
            Exiger(rtb.Text.Contains("\t"), $"tab lien <{cas}> : tabulation perdue, Text <{rtb.Text}>");
            Exiger(StyAide.Runs(rtb.Document).Any(r => r.Lien != null && r.Texte.Contains("\t")),
                $"tab lien <{cas}> : aucun run lien portant la tabulation");
            string mdTab = await StyAide.AllerRetourMarkdownAsync(ctx, rtb, rtb.MarkdownText, fautes, $"tab lien Markdown <{cas}>");
            Exiger(mdTab.Contains("\t"), $"tab lien <{cas}> : tabulation perdue en Markdown <{mdTab}>");
            neufEchappe.MarkdownText = mdTab;
            await ctx.PomperAsync();
            Exiger(neufEchappe.StyledText == canonique,
                $"tab lien <{cas}> : croisé Markdown→Styled <{neufEchappe.StyledText}> != <{canonique}>");
        }
        // Sens Markdown d'abord : libellé avec tabulation.
        string mdTabDirect = await StyAide.AllerRetourMarkdownAsync(ctx, rtb,
            "[a\tb](https://exemple.com)", fautes, "tab lien Markdown direct");
        Exiger(rtb.StyledText.Contains("a\tb") && rtb.StyledText.Contains("[link=https://exemple.com]"),
            $"tab lien Markdown direct : StyledText <{rtb.StyledText}>");
        Exiger(mdTabDirect.Contains("\t"), $"tab lien Markdown direct : canonique <{mdTabDirect}>");

        // Code+pipe en cellule : formes nue, échappée GFM et à
        // clôture multiple donnent la même canonique \| ; le
        // code portant aussi un accent grave dégrade en texte
        // échappé (perte documentée du sérialiseur), stable.
        ctx.Etape("fuzz code pipe cellule");
        const string canoniqueCellule = "| a |\n| --- |\n| `x\\|y` |";
        foreach ((string pose, string casNom) in new[]
        {
            ("| a |\n| --- |\n| `x|y` |", "pipe nu"),
            ("| a |\n| --- |\n| `x\\|y` |", "pipe échappé GFM"),
            ("| a |\n| --- |\n| ``x|y`` |", "clôture double"),
        })
        {
            string canonique = await StyAide.AllerRetourMarkdownAsync(ctx, rtb, pose, fautes, $"cellule {casNom}");
            Exiger(canonique == canoniqueCellule,
                $"cellule {casNom} : canonique <{canonique}>, attendu <{canoniqueCellule}>");
            Exiger(rtb.Text.Contains("x|y"), $"cellule {casNom} : Text <{rtb.Text}>");
            Exiger(StyAide.RunContenant(StyAide.Runs(rtb.Document), "x|y")?.Police == "Consolas",
                $"cellule {casNom} : code x|y sans police code");
            Exiger(rtb.StyledText.Contains("x|y"), $"cellule {casNom} : StyledText <{rtb.StyledText}>");
        }
        string degrade = await StyAide.AllerRetourMarkdownAsync(ctx, rtb,
            "| a |\n| --- |\n| ``x`y|z`` |", fautes, "cellule code accent+pipe");
        ctx.Journal($"cellule code accent+pipe : canonique dégradée <{degrade}> (perte documentée : code → texte échappé)");
        Exiger(rtb.Text.Contains("x`y|z"), $"cellule dégradée : Text <{rtb.Text}>");
        Exiger(StyAide.RunContenant(StyAide.Runs(rtb.Document), "x`y|z")?.Police != "Consolas",
            "cellule dégradée : code survit à tort (dégradation documentée attendue)");

        // Piège journal-seul push 235 (STY-08) : tranche au
        // journal 270 si le correctif échoue —
        // contournement DP (repose égale à la DP alignée,
        // aucun callback) contre modèles jugés égaux à
        // tort. Seuils pré-enregistrés : témoin A (pose
        // code, lecture canonique, repose exacte) code
        // survit ET témoin B (même séquence, repose
        // dégradée + saut, DP différente donc callback)
        // code remplacé -> contournement DP confirmé ;
        // code survit aux deux -> court-circuit atteint
        // mais modèles égaux à tort (les dumps nomment le
        // champ) ; code remplacé aux deux -> correctif
        // prouvé. Journal-seul, temps exclu, verdict
        // inchangé (assertions déjà enregistrées ci-dessus,
        // témoins séparés du document jugé).
        var chronoPiegeSty08 = System.Diagnostics.Stopwatch.StartNew();
        var temoinsSty08 = new List<RichTextBoxCustom>();
        try
        {
            ctx.Journal("PIEGE-STY08 seuils pré-enregistrés : A code survit + B code remplacé -> contournement DP ; A+B code survit -> modèles égaux à tort ; A+B code remplacé -> correctif prouvé ; journal-seul, temps exclu");
            async Task<(bool CodeSurvit, string Dump, string DpAvantRepose, bool CanUndoAvant, bool CanUndoApres)> TemoinSty08(bool reposeExacte)
            {
                RichTextBoxCustom temoin = await StyAide.NouveauAsync(ctx);
                temoinsSty08.Add(temoin);
                RichTextBox? interneTemoin = TxtAide.BoiteInterne(temoin);
                temoin.MarkdownText = "| a |\n| --- |\n| ``x`y|z`` |";
                await ctx.PomperAsync();
                string canoniqueTemoin = temoin.MarkdownText;
                string dpAvant = temoin.GetValue(RichTextBoxCustom.MarkdownTextProperty) as string ?? "(null)";
                bool canUndoAvant = interneTemoin?.CanUndo ?? false;
                temoin.MarkdownText = reposeExacte ? canoniqueTemoin : canoniqueTemoin + "\n";
                await ctx.PomperAsync();
                bool survit = StyAide.RunContenant(StyAide.Runs(temoin.Document), "x`y|z")?.Police == "Consolas";
                return (survit, StyAide.DumpDocument(temoin.Document), dpAvant,
                    canUndoAvant, interneTemoin?.CanUndo ?? false);
            }
            var temoinA08 = await TemoinSty08(reposeExacte: true);
            ctx.Journal($"PIEGE-STY08-A repose exacte : codeSurvit={temoinA08.CodeSurvit} dpAvantRepose=<{temoinA08.DpAvantRepose}> canUndo {temoinA08.CanUndoAvant}->{temoinA08.CanUndoApres}\n{temoinA08.Dump}");
            var temoinB08 = await TemoinSty08(reposeExacte: false);
            ctx.Journal($"PIEGE-STY08-B repose dégradée+saut : codeSurvit={temoinB08.CodeSurvit} dpAvantRepose=<{temoinB08.DpAvantRepose}> canUndo {temoinB08.CanUndoAvant}->{temoinB08.CanUndoApres}\n{temoinB08.Dump}");
            string lectureSty08 = temoinA08.CodeSurvit && !temoinB08.CodeSurvit ? "contournement DP confirmé"
                : temoinA08.CodeSurvit && temoinB08.CodeSurvit ? "modèles égaux à tort (court-circuit atteint)"
                : !temoinA08.CodeSurvit && !temoinB08.CodeSurvit ? "correctif prouvé"
                : "lecture inversée (A remplacé, B survit) — mécanisme à re-nommer";
            ctx.Journal($"PIEGE-STY08-LECTURE {lectureSty08}");
            ctx.Journal($"PIEGE-STY08-VIVANT dump du document jugé :\n{StyAide.DumpDocument(rtb.Document)}");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-STY08 échec du piège (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }
        finally
        {
            foreach (RichTextBoxCustom temoin in temoinsSty08) ctx.Zone.Children.Remove(temoin);
        }
        ctx.ExclureTempsJournalSeul(chronoPiegeSty08.ElapsedMilliseconds, "piège STY-08 discriminant DP/modèles (push 235)");

        ctx.Zone.Children.Remove(neufStyled);
        ctx.Zone.Children.Remove(neufMd);
        ctx.Zone.Children.Remove(neufEchappe);
        ctx.Zone.Children.Remove(neufB);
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

        // Piège journal-seul push 235 (STY-10) : nomme le
        // champ qui rendait les modèles différents à tort
        // (document vivant après Undo/Redo natifs contre
        // document frais du renderer) et tranche au
        // journal 270 si la normalisation symétrique
        // échoue. Seuils pré-enregistrés : témoin A
        // (séquence jugée **A** -> *B* -> Undo -> Redo ->
        // repose équivalente -> Undo) Undo ramène **A** ->
        // aucune unité fantôme, correctif prouvé ; Undo
        // ramène *B* -> fantôme persistante, le champ
        // divergent est celui qui diffère entre les dumps
        // A-après-Redo et B-direct (locaux restaurés par
        // Undo/Redo contre locaux du renderer).
        // Journal-seul, temps exclu, verdict inchangé
        // (témoins séparés du document jugé).
        var chronoPiegeSty10 = System.Diagnostics.Stopwatch.StartNew();
        var temoinsSty10 = new List<RichTextBoxCustom>();
        try
        {
            ctx.Journal("PIEGE-STY10 seuils pré-enregistrés : Undo témoin A ramène **A** -> correctif prouvé ; ramène *B* -> fantôme, champ divergent = écart dump A-après-Redo vs B-direct ; journal-seul, temps exclu");
            ctx.Journal("PIEGE-STY10-V2 seuils pré-enregistrés (push 236) : champ divergent = premier champ différent entre MODELE-A-NORM et MODELE-NOUVEAU-NORM ; modèles normalisés identiques mais verdict Normalises=False -> repli exception ou comparaison hors modèle ; directs différents mais normalisés égaux -> normalisation saine, fantôme hors comparaison (chaînes ou unité) ; journal-seul, temps exclu");
            RichTextBoxCustom temoinA10 = await StyAide.NouveauAsync(ctx);
            temoinsSty10.Add(temoinA10);
            RichTextBox? interneA10 = TxtAide.BoiteInterne(temoinA10);
            temoinA10.MarkdownText = "**A**";
            await ctx.PomperAsync();
            temoinA10.MarkdownText = "*B*";
            await ctx.PomperAsync();
            temoinA10.Undo();
            await ctx.PomperAsync();
            temoinA10.Redo();
            await ctx.PomperAsync();
            ctx.Journal($"PIEGE-STY10-A après Redo : dp=<{temoinA10.GetValue(RichTextBoxCustom.MarkdownTextProperty)}> canUndo={interneA10?.CanUndo} canRedo={interneA10?.CanRedo}\n{StyAide.DumpDocument(temoinA10.Document)}");
            object? modeleA10 = StyAide.LireModeleInterne(temoinA10.Document);
            ctx.Journal($"PIEGE-STY10-V2-MODELE-A direct (après Redo) : styled=<{temoinA10.StyledText}> markdown=<{temoinA10.MarkdownText}>\n{StyAide.DumpModele(modeleA10)}");
            ctx.Journal($"PIEGE-STY10-V2-MODELE-A-NORM :\n{StyAide.DumpModele(StyAide.NormaliserModeleInterne(modeleA10))}");
            ctx.Journal($"PIEGE-STY10-V2-LOCAUX-A complets :\n{StyAide.DumpLocauxComplets(temoinA10.Document)}");
            RichTextBoxCustom temoinB10 = await StyAide.NouveauAsync(ctx);
            temoinsSty10.Add(temoinB10);
            temoinB10.MarkdownText = "*B*";
            await ctx.PomperAsync();
            ctx.Journal($"PIEGE-STY10-B direct :\n{StyAide.DumpDocument(temoinB10.Document)}");
            object? modeleB10 = StyAide.LireModeleInterne(temoinB10.Document);
            ctx.Journal($"PIEGE-STY10-V2-MODELE-B direct :\n{StyAide.DumpModele(modeleB10)}");
            ctx.Journal($"PIEGE-STY10-V2-MODELE-B-NORM :\n{StyAide.DumpModele(StyAide.NormaliserModeleInterne(modeleB10))}");
            ctx.Journal($"PIEGE-STY10-V2-LOCAUX-B complets :\n{StyAide.DumpLocauxComplets(temoinB10.Document)}");
            FlowDocument nouveauDoc10 = MarkdownRenderer.Render(MarkdownParser.Parse("*B*\n\n\n"));
            object? modeleNouveau10 = StyAide.LireModeleInterne(nouveauDoc10);
            ctx.Journal($"PIEGE-STY10-V2-MODELE-NOUVEAU direct (détaché, repose équivalente) :\n{StyAide.DumpModele(modeleNouveau10)}");
            ctx.Journal($"PIEGE-STY10-V2-MODELE-NOUVEAU-NORM :\n{StyAide.DumpModele(StyAide.NormaliserModeleInterne(modeleNouveau10))}");
            ctx.Journal($"PIEGE-STY10-V2-LOCAUX-NOUVEAU complets :\n{StyAide.DumpLocauxComplets(nouveauDoc10)}");
            ctx.Journal($"PIEGE-STY10-V2-VERDICTS : Egaux(A,Nouveau)={StyAide.ModelesEgauxInterne(modeleA10, modeleNouveau10, normalises: false)} EgauxNormalises(A,Nouveau)={StyAide.ModelesEgauxInterne(modeleA10, modeleNouveau10, normalises: true)} Egaux(A,B)={StyAide.ModelesEgauxInterne(modeleA10, modeleB10, normalises: false)} EgauxNormalises(A,B)={StyAide.ModelesEgauxInterne(modeleA10, modeleB10, normalises: true)}");
            temoinA10.MarkdownText = "*B*\n\n\n";
            await ctx.PomperAsync();
            ctx.Journal($"PIEGE-STY10-A après repose équivalente : canUndo={interneA10?.CanUndo}\n{StyAide.DumpDocument(temoinA10.Document)}");
            temoinA10.Undo();
            await ctx.PomperAsync();
            string apresUndo10 = temoinA10.MarkdownText;
            ctx.Journal($"PIEGE-STY10-LECTURE Undo après repose équivalente ramène <{apresUndo10}> : {(apresUndo10 == "**A**" ? "aucune unité fantôme, correctif prouvé" : "unité fantôme persistante — champ divergent à lire dans les dumps A/B ci-dessus")}");
            ctx.Journal($"PIEGE-STY10-VIVANT dump du document jugé :\n{StyAide.DumpDocument(rtbMd.Document)}");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-STY10 échec du piège (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }
        finally
        {
            foreach (RichTextBoxCustom temoin in temoinsSty10) ctx.Zone.Children.Remove(temoin);
        }
        ctx.ExclureTempsJournalSeul(chronoPiegeSty10.ElapsedMilliseconds, "piège STY-10 discriminant modèles Undo/Redo (push 235)");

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

        // Piège journal-seul push 236 (STY-11) : mesure le
        // coût de comparaison des poses géant et budget sur
        // un témoin séparé — pose initiale (chaînes
        // différentes : la porte chaîne canonique saute
        // les constructions normalisées) contre repose
        // canonique (chaînes égales : le chemin direct de
        // ModelesEgauxNormalises doit conclure sans les
        // deux constructions détachées). Seuils
        // pré-enregistrés : repose budget témoin < 1 500 ms
        // -> porte + chemin direct prouvés ; >= 1 500 ms
        // -> la normalisation détachée reste dominante
        // (modèles directs différents). Au journal 270, la
        // repose budget du scénario jugé coûtait ~5,3 s
        // (normalisation des deux modèles de 120 000
        // inlines). Journal-seul, temps exclu, verdict
        // inchangé (témoin séparé du document jugé).
        var chronoPiegeSty11 = System.Diagnostics.Stopwatch.StartNew();
        var temoinsSty11 = new List<RichTextBoxCustom>();
        try
        {
            ctx.Journal("PIEGE-STY11 seuils pré-enregistrés : repose budget témoin < 1500 ms -> porte chaîne + chemin direct prouvés ; >= 1500 ms -> normalisation détachée encore dominante ; journal-seul, temps exclu");
            RichTextBoxCustom temoin11 = await StyAide.NouveauAsync(ctx);
            temoinsSty11.Add(temoin11);
            long poseGeant11 = ctx.Chronometrer("piège pose géant", () => temoin11.StyledText = geant.ToString());
            await ctx.PomperAsync();
            string canoniqueGeant11 = temoin11.StyledText;
            long reposeGeant11 = ctx.Chronometrer("piège repose géant", () => temoin11.StyledText = canoniqueGeant11);
            await ctx.PomperAsync();
            long poseBudget11 = ctx.Chronometrer("piège pose budget", () => temoin11.StyledText = budget.ToString());
            await ctx.PomperAsync();
            string canoniqueBudget11 = temoin11.StyledText;
            long memoireAvant11 = GC.GetTotalMemory(false);
            long reposeBudget11 = ctx.Chronometrer("piège repose budget", () => temoin11.StyledText = canoniqueBudget11);
            await ctx.PomperAsync();
            long memoireApres11 = GC.GetTotalMemory(false);
            ctx.Journal($"PIEGE-STY11 géant : pose {poseGeant11} ms, repose canonique {reposeGeant11} ms ; budget : pose {poseBudget11} ms, repose canonique {reposeBudget11} ms, mémoire Δ repose {(memoireApres11 - memoireAvant11) / 1024} Kio");
            ctx.Journal($"PIEGE-STY11-LECTURE {(reposeBudget11 < 1500 ? "porte chaîne + chemin direct prouvés (repose budget < 1500 ms)" : "normalisation détachée encore dominante (repose budget >= 1500 ms) — modèles directs différents, champ à nommer")}");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-STY11 échec du piège (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }
        finally
        {
            foreach (RichTextBoxCustom temoin in temoinsSty11) ctx.Zone.Children.Remove(temoin);
        }
        ctx.ExclureTempsJournalSeul(chronoPiegeSty11.ElapsedMilliseconds, "piège STY-11 coût de comparaison géant/budget (push 236)");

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

        // Piège discriminant STY-15 v3 (push 233, journal 267 : Lent 7 033, plafond 4 000 inchangé).
        // POURQUOI v3 : le témoin v2 ne construisait PAS la même structure
        // que le renderer (0 colonne étoile, 0 bordure/padding par cellule,
        // 0 alignement/marge locaux, pas d'en-tête stylée) : partNatif=53 %
        // au journal 267 ne sépare ni le coût du Table WPF à structure
        // égale, ni l'étoile, ni les bordures, ni l'hôte RichTextBoxCustom,
        // ni le parse. Comptes (mission B, push 233) : éléments à parité
        // (20 000 cellules/paragraphes/runs des deux côtés ; librairie +10
        // TableColumn étoile et ~100 034 poses de propriétés locales contre
        // 0 côté témoin v2) ; excès journal 267 = build +932 ms (parse +
        // modèle + poses) et pompe +2 232 ms (71 % de l'excès, ratio pompe
        // 2,05×). Suspects pompe nommés : (1) colonnes étoile re-mesurées
        // quand la barre de défilement apparaît (PreparerBarrePourGrosDocument
        // n'est pas engagée pour un document d'UN bloc : condition
        // Blocks.Count > 200 dans RendreApercuInterne) — prédit un ratio
        // ~2× ; (2) bordures+padding par cellule (mesure + rendu de 20 000
        // bordures) ; (3) hôte (chrome, police, compteurs).
        //
        // VARIANTES (toutes froides : contrôle neuf jamais rendu sur le
        // tableau, même texte géant « w »+r, 10 colonnes × 3 000 rangées
        // source, borné 20 000 cellules ; échauffement petit tableau avant
        // les variantes pour payer JIT/polices hors mesure) :
        //  - LIBCUSTOM : RichTextBoxCustom neuf, chemin jugé (Text posé,
        //    build = MarkdownPreview=true : parse + rendu + assignation +
        //    rafraîchissements hôte), pompe, layout forcé, relayout.
        //  - LIBDIRECT : MarkdownParser.Parse puis MarkdownRenderer.Render
        //    chronométrés séparément, document posé dans un RichTextBox
        //    NATIF neuf (hôte bare) : sépare parse/rendu de l'hôte custom.
        //  - EGAL : témoin natif STRUCTURE ÉGALE — réplique exacte de
        //    MarkdownRenderer.CreerTableau/CreerRangee aux options par
        //    défaut (10 colonnes étoile, CellSpacing 0, bordure de table
        //    1,1,0,0 pinceau #CCCCCC, marge basse 8 ; par cellule :
        //    Paragraph Margin 0 + TextAlignment Left, TableCell Padding
        //    6,3,6,3 + BorderThickness 0,0,1,1 + BorderBrush #CCCCCC ;
        //    en-tête Paragraph gras + fond #F5F5F5 ; mêmes textes c0..c9 /
        //    w0..w1998), RichTextBox natif neuf.
        //  - SANSETOILE : EGAL sans les TableColumn (largeurs de contenu).
        //  - SANSBORDURES : EGAL sans Padding/BorderThickness/BorderBrush
        //    par cellule, sans bordure de table ni fond d'en-tête (étoile,
        //    marges/alignements locaux et gras d'en-tête conservés).
        //  - V2 : témoin bare du journal 267 (continuité de lecture).
        // Segments par variante : construction (parse/rendu séparés côté
        // LIBDIRECT), assignation du document, pompe (PomperAsync),
        // layout forcé (UpdateLayout), relayout (largeur 600 -> 560 +
        // UpdateLayout : coût de re-mesure à largeur changée, discriminant
        // étoile/barre). cpuThread + GC par segment. Comptes d'éléments et
        // census des valeurs locales par parcours du FlowDocument construit.
        // total = construction + assignation + pompe + layoutForce
        // (relayout exclu du total, rapporté comme discriminant).
        //
        // SEUILS PRÉ-ENREGISTRÉS (avant tout journal, feuille push 233) :
        //  - structureEgale : comptes EGAL vs LIBDIRECT égaux à ±5 %
        //    (cellules, paragraphes, runs) — attendu exact.
        //  - Lent OK proposable à Samuel SEULEMENT si structureEgale ET
        //    totalEgal >= 70 % totalLibDirect ET excès hôte
        //    (totalLibCustom - totalLibDirect) < 10 % de totalLibDirect :
        //    le coût est alors celui du Table WPF à structure égale.
        //  - levierEtoile : pompeEgal >= 1,5× pompeSansEtoile OU
        //    relayoutEgal >= 30 % pompeEgal -> levier hôte/renderer au
        //    push suivant (engager la préparation de barre pour les gros
        //    documents d'un bloc, ou revoir l'étoile — décision Samuel,
        //    spec D2).
        //  - levierHote : totalLibCustom >= 1,3× totalLibDirect -> le
        //    chemin RichTextBoxCustom (pas le renderer) porte l'excès.
        //  - levierBordures : pompeEgal >= 1,3× pompeSansBordures ->
        //    arbitrage visuel grille (décision Samuel, rendu D2).
        //  - levierBuild : parse >= 25 % du build LIBDIRECT (parse+rendu+
        //    assignation) OU rendu >= 1,5× constructionEgal -> levier
        //    parseur/renderer (découpe au-delà du plafond, poses locales
        //    redondantes — candidats nommés au rapport B).
        //  - sinon piège conservé, mécanisme re-nommé au journal suivant.
        // Priorité de lecture : levierEtoile/levierHote > levierBordures >
        // levierBuild > Lent OK proposé > piège conservé. Tous les
        // drapeaux sont journalisés séparément.
        // =====================================================================

        ctx.Etape("piège STY-15 v3 discriminant");
        var chronoPiegeSty15V3 = System.Diagnostics.Stopwatch.StartNew();
        var controlesV3 = new List<FrameworkElement>();
        try
        {
            long DeltaCpuV3(long avant, long apres) => avant < 0 || apres < 0 ? -1 : apres - avant;
            ctx.Journal("PIEGE-STY15-V3 seuils pré-enregistrés : structureEgale(±5%) et totalEgal>=70%totalLibDirect et excèsHôte<10% -> Lent OK proposé ; pompeEgal>=1.5xPompeSansEtoile ou relayoutEgal>=30%pompeEgal -> levier étoile/barre ; totalLibCustom>=1.3xtotalLibDirect -> levier hôte ; pompeEgal>=1.3xPompeSansBordures -> arbitrage bordures ; parse>=25%buildLibDirect ou rendu>=1.5xConstructionEgal -> levier build ; sinon piège conservé ; journal-seul, temps exclu");

            // Texte géant anti-cache : même forme que le segment
            // jugé (10 colonnes x 3 000 rangées, borné 20 000
            // cellules), cellules « w »+r.
            string SourceGeanteV3()
            {
                var sb = new StringBuilder();
                sb.Append("|");
                for (int c = 0; c < 10; c++) sb.Append(" c").Append(c).Append(" |");
                sb.Append("\n|");
                for (int c = 0; c < 10; c++) sb.Append("---|");
                for (int r = 0; r < 3000; r++)
                {
                    sb.Append("\n|");
                    for (int c = 0; c < 10; c++) sb.Append(" w").Append(r).Append(" |");
                }
                return sb.ToString();
            }
            string sourceV3 = SourceGeanteV3();

            // Comptes d'éléments + census des valeurs locales du
            // premier tableau du document (parcours du
            // FlowDocument construit, jamais le modèle).
            (int Colonnes, int Rangees, int Cellules, int Paragraphes, int Runs, int Spans, int Liens, int PadLocal, int BordLocal, int MargeLocal, int AlignLocal) CompterV3(FlowDocument? doc)
            {
                int colonnes = 0, rangees = 0, cellules = 0, paragraphes = 0, runs = 0, spans = 0, liens = 0;
                int padLocal = 0, bordLocal = 0, margeLocal = 0, alignLocal = 0;
                Table? table = StyAide.PremierTableau(doc);
                if (table == null) return (0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
                colonnes = table.Columns.Count;
                void CompterInlinesV3(InlineCollection inlines)
                {
                    foreach (Inline inline in inlines)
                    {
                        if (inline is Run) runs++;
                        else if (inline is Hyperlink lien) { liens++; CompterInlinesV3(lien.Inlines); }
                        else if (inline is Span span) { spans++; CompterInlinesV3(span.Inlines); }
                    }
                }
                foreach (TableRowGroup groupe in table.RowGroups)
                {
                    foreach (TableRow rangee in groupe.Rows)
                    {
                        rangees++;
                        foreach (TableCell cellule in rangee.Cells)
                        {
                            cellules++;
                            if (DependencyPropertyHelper.GetValueSource(cellule, TableCell.PaddingProperty).BaseValueSource == BaseValueSource.Local) padLocal++;
                            if (DependencyPropertyHelper.GetValueSource(cellule, TableCell.BorderThicknessProperty).BaseValueSource == BaseValueSource.Local) bordLocal++;
                            foreach (Block blocCellule in cellule.Blocks)
                            {
                                if (blocCellule is Paragraph para)
                                {
                                    paragraphes++;
                                    if (DependencyPropertyHelper.GetValueSource(para, Block.MarginProperty).BaseValueSource == BaseValueSource.Local) margeLocal++;
                                    if (DependencyPropertyHelper.GetValueSource(para, Paragraph.TextAlignmentProperty).BaseValueSource == BaseValueSource.Local) alignLocal++;
                                    CompterInlinesV3(para.Inlines);
                                }
                            }
                        }
                    }
                }
                return (colonnes, rangees, cellules, paragraphes, runs, spans, liens, padLocal, bordLocal, margeLocal, alignLocal);
            }

            (int Colonnes, int Rangees, int Cellules, int Paragraphes, int Runs, int Spans, int Liens, int PadLocal, int BordLocal, int MargeLocal, int AlignLocal) JournalComptesV3(string etiquette, FlowDocument? doc)
            {
                var c = CompterV3(doc);
                ctx.Journal($"PIEGE-STY15-V3-COMPTES {etiquette} colonnes={c.Colonnes} rangees={c.Rangees} cellules={c.Cellules} paragraphes={c.Paragraphes} runs={c.Runs} spans={c.Spans} liens={c.Liens} padLocal={c.PadLocal} bordLocal={c.BordLocal} margeLocal={c.MargeLocal} alignLocal={c.AlignLocal}");
                return c;
            }

            // Construction native paramétrée : egal=true réplique
            // MarkdownRenderer.CreerTableau/CreerRangee (options
            // par défaut) ; etoile=false retire les TableColumn ;
            // bordures=false retire padding/bordures/fond en-tête ;
            // bare=true = témoin v2 du journal 267 (aucune pose).
            FlowDocument ConstruireNatifV3(bool egal, bool etoile, bool bordures, bool bare)
            {
                var pinceauRegle = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC));
                pinceauRegle.Freeze();
                var pinceauFond = new SolidColorBrush(Color.FromRgb(0xF5, 0xF5, 0xF5));
                pinceauFond.Freeze();
                var doc = new FlowDocument();
                var table = new Table();
                if (egal)
                {
                    table.CellSpacing = 0;
                    if (bordures)
                    {
                        table.BorderThickness = new Thickness(1, 1, 0, 0);
                        table.BorderBrush = pinceauRegle;
                    }
                    table.Margin = new Thickness(0, 0, 0, 8);
                    if (etoile)
                        for (int c = 0; c < 10; c++)
                            table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
                }
                var groupe = new TableRowGroup();
                int rangeesData = bare ? 2000 : 1999;
                if (!bare)
                {
                    var entete = new TableRow();
                    for (int c = 0; c < 10; c++)
                    {
                        var para = new Paragraph { Margin = new Thickness(0), FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Left };
                        para.Inlines.Add(new Run("c" + c));
                        var cellule = new TableCell(para);
                        if (bordures)
                        {
                            cellule.Padding = new Thickness(6, 3, 6, 3);
                            cellule.BorderThickness = new Thickness(0, 0, 1, 1);
                            cellule.BorderBrush = pinceauRegle;
                            cellule.Background = pinceauFond;
                        }
                        entete.Cells.Add(cellule);
                    }
                    groupe.Rows.Add(entete);
                }
                for (int r = 0; r < rangeesData; r++)
                {
                    var ligne = new TableRow();
                    for (int c = 0; c < 10; c++)
                    {
                        if (bare)
                        {
                            ligne.Cells.Add(new TableCell(new Paragraph(new Run("w" + r))));
                        }
                        else
                        {
                            var para = new Paragraph { Margin = new Thickness(0), TextAlignment = TextAlignment.Left };
                            para.Inlines.Add(new Run("w" + r));
                            var cellule = new TableCell(para);
                            if (bordures)
                            {
                                cellule.Padding = new Thickness(6, 3, 6, 3);
                                cellule.BorderThickness = new Thickness(0, 0, 1, 1);
                                cellule.BorderBrush = pinceauRegle;
                            }
                            ligne.Cells.Add(cellule);
                        }
                    }
                    groupe.Rows.Add(ligne);
                }
                table.RowGroups.Add(groupe);
                doc.Blocks.Add(table);
                return doc;
            }

            // Échauffement hors mesure : petit tableau rendu et
            // mis en page des deux hôtes (JIT, polices, caches
            // texte) pour que la première variante ne paie pas
            // l'initialisation.
            {
                var chaudCustom = new RichTextBoxCustom { Width = 600, Height = 300 };
                controlesV3.Add(chaudCustom);
                ctx.Zone.Children.Add(chaudCustom);
                await ctx.PomperAsync();
                chaudCustom.Text = "| a | b |\n|---|---|\n| 1 | 2 |\n| 3 | 4 |";
                chaudCustom.MarkdownPreview = true;
                await ctx.PomperAsync();
                chaudCustom.UpdateLayout();
                ctx.Zone.Children.Remove(chaudCustom);
                controlesV3.Remove(chaudCustom);
                var chaudNatif = new RichTextBox { Width = 600, Height = 300 };
                controlesV3.Add(chaudNatif);
                ctx.Zone.Children.Add(chaudNatif);
                await ctx.PomperAsync();
                var docChaud = new FlowDocument();
                var tableChaude = new Table();
                var groupeChaud = new TableRowGroup();
                var ligneChaude = new TableRow();
                ligneChaude.Cells.Add(new TableCell(new Paragraph(new Run("x"))));
                groupeChaud.Rows.Add(ligneChaude);
                tableChaude.RowGroups.Add(groupeChaud);
                docChaud.Blocks.Add(tableChaude);
                chaudNatif.Document = docChaud;
                await ctx.PomperAsync();
                chaudNatif.UpdateLayout();
                ctx.Zone.Children.Remove(chaudNatif);
                controlesV3.Remove(chaudNatif);
                await ctx.PomperAsync();
                ctx.Journal("PIEGE-STY15-V3 échauffement petit tableau des deux hôtes terminé (hors mesure)");
            }

            // Variante native complète : construction, assignation,
            // pompe, layout forcé, relayout (largeur 600 -> 560).
            async Task<(long Construction, long Pompe, long Relayout, long Total, int Cellules, int Paragraphes, int Runs)> MesurerNatifV3(
                string etiquette, bool egal, bool etoile, bool bordures, bool bare)
            {
                var boite = new RichTextBox { Width = 600, Height = 300 };
                controlesV3.Add(boite);
                ctx.Zone.Children.Add(boite);
                await ctx.PomperAsync();
                var chrono = System.Diagnostics.Stopwatch.StartNew();
                long cpu0 = LireCpuThreadMsSty15();
                long gc0 = GC.GetTotalMemory(false);
                FlowDocument doc = ConstruireNatifV3(egal, etoile, bordures, bare);
                long tConstruction = chrono.ElapsedMilliseconds;
                long cpuConstruction = DeltaCpuV3(cpu0, LireCpuThreadMsSty15());
                long gcConstruction = (GC.GetTotalMemory(false) - gc0) / 1024;
                chrono.Restart();
                boite.Document = doc;
                long tAssignation = chrono.ElapsedMilliseconds;
                chrono.Restart();
                cpu0 = LireCpuThreadMsSty15();
                gc0 = GC.GetTotalMemory(false);
                await ctx.PomperAsync();
                long tPompe = chrono.ElapsedMilliseconds;
                long cpuPompe = DeltaCpuV3(cpu0, LireCpuThreadMsSty15());
                long gcPompe = (GC.GetTotalMemory(false) - gc0) / 1024;
                chrono.Restart();
                boite.UpdateLayout();
                long tLayout = chrono.ElapsedMilliseconds;
                chrono.Restart();
                cpu0 = LireCpuThreadMsSty15();
                gc0 = GC.GetTotalMemory(false);
                boite.Width = 560;
                boite.UpdateLayout();
                long tRelayout = chrono.ElapsedMilliseconds;
                long cpuRelayout = DeltaCpuV3(cpu0, LireCpuThreadMsSty15());
                long gcRelayout = (GC.GetTotalMemory(false) - gc0) / 1024;
                long total = tConstruction + tAssignation + tPompe + tLayout;
                var comptes = JournalComptesV3(etiquette, doc);
                ctx.Journal($"PIEGE-STY15-V3-{etiquette} construction={tConstruction} assignation={tAssignation} pompe={tPompe} layoutForce={tLayout} relayout={tRelayout} total={total} cpuConstruction={cpuConstruction} cpuPompe={cpuPompe} cpuRelayout={cpuRelayout} gcConstructionKio={gcConstruction} gcPompeKio={gcPompe} gcRelayoutKio={gcRelayout}");
                ctx.Zone.Children.Remove(boite);
                controlesV3.Remove(boite);
                await ctx.PomperAsync();
                return (tConstruction, tPompe, tRelayout, total, comptes.Cellules, comptes.Paragraphes, comptes.Runs);
            }

            // LIBCUSTOM : chemin jugé froid (réplique v2 + relayout).
            long totalLibCustom = 0, pompeLibCustom = 0;
            {
                var rtbFroid = new RichTextBoxCustom { Width = 600, Height = 300 };
                controlesV3.Add(rtbFroid);
                ctx.Zone.Children.Add(rtbFroid);
                await ctx.PomperAsync();
                rtbFroid.Text = sourceV3;
                var chrono = System.Diagnostics.Stopwatch.StartNew();
                long cpu0 = LireCpuThreadMsSty15();
                long gc0 = GC.GetTotalMemory(false);
                rtbFroid.MarkdownPreview = true;
                long tBuild = chrono.ElapsedMilliseconds;
                long cpuBuild = DeltaCpuV3(cpu0, LireCpuThreadMsSty15());
                long gcBuild = (GC.GetTotalMemory(false) - gc0) / 1024;
                chrono.Restart();
                cpu0 = LireCpuThreadMsSty15();
                gc0 = GC.GetTotalMemory(false);
                await ctx.PomperAsync();
                long tPompe = chrono.ElapsedMilliseconds;
                long cpuPompe = DeltaCpuV3(cpu0, LireCpuThreadMsSty15());
                long gcPompe = (GC.GetTotalMemory(false) - gc0) / 1024;
                chrono.Restart();
                rtbFroid.UpdateLayout();
                long tLayout = chrono.ElapsedMilliseconds;
                chrono.Restart();
                cpu0 = LireCpuThreadMsSty15();
                rtbFroid.Width = 560;
                rtbFroid.UpdateLayout();
                long tRelayout = chrono.ElapsedMilliseconds;
                long cpuRelayout = DeltaCpuV3(cpu0, LireCpuThreadMsSty15());
                totalLibCustom = tBuild + tPompe + tLayout;
                pompeLibCustom = tPompe;
                JournalComptesV3("LIBCUSTOM", TxtAide.BoiteApercu(rtbFroid)?.Document);
                ctx.Journal($"PIEGE-STY15-V3-LIBCUSTOM build={tBuild} pompe={tPompe} layoutForce={tLayout} relayout={tRelayout} total={totalLibCustom} cpuBuild={cpuBuild} cpuPompe={cpuPompe} cpuRelayout={cpuRelayout} gcBuildKio={gcBuild} gcPompeKio={gcPompe}");
                ctx.Zone.Children.Remove(rtbFroid);
                controlesV3.Remove(rtbFroid);
                await ctx.PomperAsync();
            }

            // LIBDIRECT : parse et rendu séparés, hôte natif bare.
            long tParse = 0, tRendu = 0, totalLibDirect = 0;
            int cellulesLibDirect = 0, paragraphesLibDirect = 0, runsLibDirect = 0;
            {
                var boite = new RichTextBox { Width = 600, Height = 300 };
                controlesV3.Add(boite);
                ctx.Zone.Children.Add(boite);
                await ctx.PomperAsync();
                var chrono = System.Diagnostics.Stopwatch.StartNew();
                long cpu0 = LireCpuThreadMsSty15();
                long gc0 = GC.GetTotalMemory(false);
                MarkdownDocument modele = MarkdownParser.Parse(sourceV3);
                tParse = chrono.ElapsedMilliseconds;
                long cpuParse = DeltaCpuV3(cpu0, LireCpuThreadMsSty15());
                long gcParse = (GC.GetTotalMemory(false) - gc0) / 1024;
                chrono.Restart();
                cpu0 = LireCpuThreadMsSty15();
                gc0 = GC.GetTotalMemory(false);
                FlowDocument doc = MarkdownRenderer.Render(modele);
                tRendu = chrono.ElapsedMilliseconds;
                long cpuRendu = DeltaCpuV3(cpu0, LireCpuThreadMsSty15());
                long gcRendu = (GC.GetTotalMemory(false) - gc0) / 1024;
                chrono.Restart();
                boite.Document = doc;
                long tAssignation = chrono.ElapsedMilliseconds;
                chrono.Restart();
                cpu0 = LireCpuThreadMsSty15();
                gc0 = GC.GetTotalMemory(false);
                await ctx.PomperAsync();
                long tPompe = chrono.ElapsedMilliseconds;
                long cpuPompe = DeltaCpuV3(cpu0, LireCpuThreadMsSty15());
                long gcPompe = (GC.GetTotalMemory(false) - gc0) / 1024;
                chrono.Restart();
                boite.UpdateLayout();
                long tLayout = chrono.ElapsedMilliseconds;
                chrono.Restart();
                cpu0 = LireCpuThreadMsSty15();
                boite.Width = 560;
                boite.UpdateLayout();
                long tRelayout = chrono.ElapsedMilliseconds;
                long cpuRelayout = DeltaCpuV3(cpu0, LireCpuThreadMsSty15());
                totalLibDirect = tParse + tRendu + tAssignation + tPompe + tLayout;
                var comptesLibDirect = JournalComptesV3("LIBDIRECT", doc);
                cellulesLibDirect = comptesLibDirect.Cellules;
                paragraphesLibDirect = comptesLibDirect.Paragraphes;
                runsLibDirect = comptesLibDirect.Runs;
                ctx.Journal($"PIEGE-STY15-V3-LIBDIRECT parse={tParse} rendu={tRendu} assignation={tAssignation} pompe={tPompe} layoutForce={tLayout} relayout={tRelayout} total={totalLibDirect} cpuParse={cpuParse} cpuRendu={cpuRendu} cpuPompe={cpuPompe} cpuRelayout={cpuRelayout} gcParseKio={gcParse} gcRenduKio={gcRendu} gcPompeKio={gcPompe}");
                ctx.Zone.Children.Remove(boite);
                controlesV3.Remove(boite);
                await ctx.PomperAsync();
            }

            var egalV3 = await MesurerNatifV3("EGAL", egal: true, etoile: true, bordures: true, bare: false);
            var sansEtoileV3 = await MesurerNatifV3("SANSETOILE", egal: true, etoile: false, bordures: true, bare: false);
            var sansBorduresV3 = await MesurerNatifV3("SANSBORDURES", egal: true, etoile: true, bordures: false, bare: false);
            var v2V3 = await MesurerNatifV3("V2", egal: false, etoile: false, bordures: false, bare: true);

            // Verdicts aux seuils pré-enregistrés (arithmétique
            // entière, gardes division par zéro).
            bool EgalA5PourCent(int a, int b) => b > 0 && Math.Abs(a - b) * 100 <= b * 5;
            bool structureEgale = EgalA5PourCent(egalV3.Cellules, cellulesLibDirect)
                && EgalA5PourCent(egalV3.Paragraphes, paragraphesLibDirect)
                && EgalA5PourCent(egalV3.Runs, runsLibDirect);
            ctx.Journal($"PIEGE-STY15-V3-VERDICT totaux libCustom={totalLibCustom} libDirect={totalLibDirect} egal={egalV3.Total} sansEtoile={sansEtoileV3.Total} sansBordures={sansBorduresV3.Total} v2={v2V3.Total} pompes libCustom={pompeLibCustom} egal={egalV3.Pompe} sansEtoile={sansEtoileV3.Pompe} sansBordures={sansBorduresV3.Pompe} relayoutEgal={egalV3.Relayout} parse={tParse} rendu={tRendu} constructionEgal={egalV3.Construction} structureEgale={structureEgale}");
            bool levierEtoile = (sansEtoileV3.Pompe > 0 && egalV3.Pompe * 2 >= sansEtoileV3.Pompe * 3)
                || (egalV3.Pompe > 0 && egalV3.Relayout * 100 >= egalV3.Pompe * 30);
            bool levierHote = totalLibDirect > 0 && totalLibCustom * 10 >= totalLibDirect * 13;
            bool levierBordures = sansBorduresV3.Pompe > 0 && egalV3.Pompe * 10 >= sansBorduresV3.Pompe * 13;
            long buildLibDirect = tParse + tRendu;
            bool levierBuild = (buildLibDirect > 0 && tParse * 4 >= buildLibDirect)
                || (egalV3.Construction > 0 && tRendu * 2 >= egalV3.Construction * 3);
            bool lentOkProposable = structureEgale && totalLibDirect > 0
                && egalV3.Total * 100 >= totalLibDirect * 70
                && (totalLibCustom - totalLibDirect) * 100 < totalLibDirect * 10;
            string lectureV3 = levierEtoile ? "levier étoile/barre"
                : levierHote ? "levier hôte"
                : levierBordures ? "arbitrage bordures"
                : levierBuild ? "levier build"
                : lentOkProposable ? "Lent OK proposé"
                : "piège conservé";
            ctx.Journal($"PIEGE-STY15-V3-LECTURE structureEgale={structureEgale} levierEtoile={levierEtoile} levierHote={levierHote} levierBordures={levierBordures} levierBuild={levierBuild} lentOkProposable={lentOkProposable} lecture={lectureV3} partEgalSurLibDirect={(totalLibDirect > 0 ? egalV3.Total * 100 / totalLibDirect : -1)}% partParseSurBuild={(buildLibDirect > 0 ? tParse * 100 / buildLibDirect : -1)}% seuils: structureEgale et egal>=70%libDirect et hôte<10% -> Lent OK proposé ; pompeEgal>=1.5xsansEtoile ou relayoutEgal>=30%pompeEgal -> étoile/barre ; libCustom>=1.3xlibDirect -> hôte ; pompeEgal>=1.3xsansBordures -> bordures ; parse>=25%build ou rendu>=1.5xconstructionEgal -> build");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-STY15-V3 échec du piège (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }
        finally
        {
            foreach (FrameworkElement controle in controlesV3) ctx.Zone.Children.Remove(controle);
        }
        ctx.ExclureTempsJournalSeul(chronoPiegeSty15V3.ElapsedMilliseconds, "piège STY-15 v3 discriminant (librairie custom/directe + témoins structure égale)");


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
