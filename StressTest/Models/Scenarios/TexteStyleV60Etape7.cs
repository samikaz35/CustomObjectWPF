using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Famille STY — étape 7, vérification exhaustive v60 (STY-18 à STY-26)
// =====================================================================
//
// Push 238 (étape 7 du plan v60). Demande Samuel (2026-12-11) :
// « Rajoute en plus faut vraiment tout vérifier que tout
// fonctionne ». Au-delà des 17 STY des étapes 3-6 (cas écrits à
// la main), cette famille attrape ce que les cas manuels
// manquent : fuzz seedé borné des deux vues et des conversions
// croisées, matrice des paires de balises et des blocs combinés,
// chaque dégradation documentée exercée comme perte (jamais
// comme échec), chaque façon de casser un tableau GFM,
// couverture des exemples de vitrine (1-13 + ajouts du plan :
// ex.15 tableau, ex.16-17 blocs, bornes D3/D4, balises
// croisées), interactions avec l'existant (recherche, compteurs,
// zoom, aperçu, collage) et poses croisées des trois vues.
//
// Le générateur et les invariants du fuzz sont ceux du fuzz
// console de préparation, re-prouvés sur le code du push 237
// (flux RNG exacts des scénarios rejoués au niveau modèle pur :
// STY-18 et STY-20 sans échec ; STY-19 idempotent, le texte ne
// variant que par les espaces de bord de paragraphe, perte
// documentée B9 — l'assertion texte de STY-19 compare donc les
// suites de mots, pas les espaces de bord). Seeds fixes
// journalisées ; un échec nomme la seed, l'index et l'entrée
// fautive (échappée, tronquée).
//
// Bug librairie trouvé par cette préparation et corrigé dans le
// même push : un paragraphe vide fait de balises de bloc
// ([h1][/h1], [align=center][/align], [bold][/bold]) suivi
// d'exactement une ligne vide faisait manger le premier
// caractère du paragraphe suivant (« [h1][/h1]\n\nCorps » relu
// « orps ») — la sécurité anti-boucle de LireBlocs avançait
// d'un caractère alors que LireParagraphe avait déjà consommé
// la séparation. Correctif : n'avancer que si la lecture n'a
// pas progressé. Cas de régression dans STY-21 (matrice blocs).
//
// STY-18, STY-19, STY-20 et STY-23 manipulent des entrées
// hostiles : ensemble hostile du runner (filet Dispatcher 0).
// Plafonds Lent absolus avec marge sur le coût dominant nommé
// par scénario ; resserrage seulement après mesure au journal
// (leçon TXT-05/TXT-07).

/// <summary>
/// Générateur seedé et invariants du fuzz v60, partagés par
/// STY-18/19/20. Miroir du fuzz console de préparation.
/// </summary>
internal static class StyEtape7Aide
{
    internal static readonly string[] JetonsStyled =
    {
        "mot", " ", "café", "😀", "é", "x", "42", "\n", "\n\n", "\r\n",
        "[bold]", "[/bold]", "[italic]", "[/italic]", "[underline]", "[/underline]",
        "[strikethrough]", "[/strikethrough]", "[sup]", "[/sup]", "[sub]", "[/sub]",
        "[code]", "[/code]", "[font=Arial]", "[font=]", "[/font]",
        "[size=14]", "[size=0]", "[size=999999]", "[size=13.5]", "[size=abc]", "[/size]",
        "[color=#FF0000]", "[color=#80FF0000]", "[color=red]", "[color=#ZZZ]", "[/color]",
        "[highlight=#FFFF00]", "[/highlight]",
        "[link=https://exemple.com/a?b=1]", "[link=javascript:alert(1)]", "[link=mailto:a@b.c]", "[/link]",
        "[h1]", "[/h1]", "[h6]", "[/h6]", "[h7]", "[/h7]",
        "[quote]", "[/quote]", "[list]", "[list=ordered]", "[item]", "[/item]", "[/list]",
        "[align=center]", "[align=milieu]", "[/align]", "[hr]",
        "[codeblock]", "[/codeblock]", "[gras]", "[/gras]", "[", "]", "[]", "[/]",
        "\\", "\\\\", "\\[", "\\]", "\\d", "C:\\dossier\\notes.txt",
        "**gras**", "# titre", "| a | b |", "---", "*", "_", "`code`", "<b>html</b>",
        "\uD83D\uDE00", "\uD800", "\uDC00", "\t", "  ", "[bold", "bold]", "[/bold",
        "[size=NaN]", "[size=Infinity]", "[color=#FF00]", "[link=ftp://x]",
    };

    internal static readonly string[] JetonsMarkdown =
    {
        "mot", " ", "café", "😀", "\n", "\n\n", "\r\n",
        "# ", "## ", "###### ", "####### ", "#", "> ", ">", "- ", "* ", "1. ", "2. ", "  - ", "    - ",
        "**", "*", "***", "__", "_", "~~", "`", "``", "```", "\\*", "\\#", "\\|", "\\\\",
        "[lien](https://exemple.com)", "[x](javascript:alert(1))", "[x](mailto:a@b.c)",
        "![alt](https://exemple.com/i.png)", "![](x)", "[cassé](", "[]()",
        "| a | b |", "|---|---|", "|:---:|---:|", "| a |", "|", "---", "***", "___",
        "<u>souligné</u>", "<script>alert(1)</script>", "&amp;", "&lt;",
        "    code indenté", "texte | avec pipe", "`a|b`", "\\", "\uD800", "\t",
        "1) ", "- [ ] tâche", "===", "titre\n===", "a_b", "a*b", "**non fermé",
    };

    internal static string Generer(Random rng, string[] jetons, int maxJetons)
    {
        int n = rng.Next(1, maxJetons);
        var sb = new StringBuilder();
        for (int i = 0; i < n; i++)
            sb.Append(jetons[rng.Next(jetons.Length)]);
        return sb.ToString();
    }

    /// <summary>Document StyledText structuré, fautes injectées.</summary>
    internal static string GenererStyledStructure(Random rng)
    {
        var sb = new StringBuilder();
        string[] inlines = { "bold", "italic", "underline", "strikethrough", "sup", "sub", "code" };
        int blocs = rng.Next(1, 5);
        for (int b = 0; b < blocs; b++)
        {
            int choix = rng.Next(6);
            if (choix == 0) sb.Append($"[h{rng.Next(1, 7)}]Titre {b}[/h{rng.Next(1, 7)}]\n");
            else if (choix == 1)
            {
                sb.Append(rng.Next(2) == 0 ? "[list]" : "[list=ordered]");
                int items = rng.Next(1, 4);
                for (int i = 0; i < items; i++) sb.Append($"[item]élément {i}[/item]");
                sb.Append("[/list]\n");
            }
            else if (choix == 2) sb.Append($"[quote]citation {b}[/quote]\n");
            else if (choix == 3) sb.Append("[hr]\n");
            else if (choix == 4) sb.Append($"[codeblock]code [bold] {b} \\\\[/codeblock]\n");
            else
            {
                int profondeur = rng.Next(0, 4);
                var ouvertes = new List<string>();
                for (int d = 0; d < profondeur; d++)
                {
                    string t = inlines[rng.Next(inlines.Length)];
                    sb.Append($"[{t}]"); ouvertes.Add(t);
                }
                sb.Append($"texte {b} café 😀");
                for (int d = ouvertes.Count - 1; d >= 0; d--)
                    sb.Append($"[/{ouvertes[d]}]");
                if (rng.Next(4) == 0) sb.Append("[/bold]");
                sb.Append("\n");
            }
        }
        return sb.ToString();
    }

    internal static string Echapper(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s)
        {
            if (c == '\n') sb.Append("\\n");
            else if (c == '\r') sb.Append("\\r");
            else if (c == '\t') sb.Append("\\t");
            else if (c < 32 || (c >= 0xD800 && c <= 0xDFFF)) sb.Append($"\\u{(int)c:X4}");
            else sb.Append(c);
        }
        return sb.Length > 300 ? sb.ToString(0, 300) + "…" : sb.ToString();
    }

    internal static string[] Mots(string texte)
        => texte.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    /// Vrai si chaque mot d'origine survit, dans l'ordre, dans
    /// le résultat. Les dégradations documentées peuvent
    /// ajouter des mots (marqueurs devenus texte) ; en perdre
    /// est une faute.
    /// </summary>
    internal static bool EstSousSuite(string origine, string resultat)
    {
        string[] a = Mots(origine);
        string[] b = Mots(resultat);
        int j = 0;
        foreach (string mot in b)
            if (j < a.Length && a[j] == mot) j++;
        return j == a.Length;
    }

    /// <summary>
    /// Profondeur maximale d'imbrication des balises connues
    /// d'une forme canonique StyledText (invariant fuzz : ≤ 64).
    /// </summary>
    internal static int ProfondeurCanonique(string canonique)
    {
        int profondeur = 0, max = 0;
        for (int i = 0; i < canonique.Length; i++)
        {
            if (canonique[i] == '\\') { i++; continue; }
            if (canonique[i] != '[') continue;
            int fin = canonique.IndexOf(']', i);
            if (fin < 0) break;
            string balise = canonique.Substring(i + 1, fin - i - 1);
            if (balise.StartsWith("/")) profondeur = Math.Max(0, profondeur - 1);
            else if (balise != "hr") { profondeur++; if (profondeur > max) max = profondeur; }
            i = fin;
        }
        return max;
    }

    /// <summary>
    /// Aller-retour StyledText sans pompe par cas (application
    /// synchrone de la DP) : pose, relecture canonique, repose,
    /// relecture identique, Text strictement stable (le parseur
    /// élague les espaces de bord, B9). Retourne la forme
    /// canonique ou null si une faute a été consignée.
    /// </summary>
    internal static string? AllerRetourStyled(
        RichTextBoxCustom rtb, string pose, List<string> fautes, string cas)
    {
        rtb.StyledText = pose;
        string canonique = rtb.StyledText;
        string texte1 = rtb.Text;
        rtb.StyledText = canonique;
        string relu = rtb.StyledText;
        if (relu != canonique)
        {
            fautes.Add($"{cas} : aller-retour instable, canonique <{Echapper(canonique)}> relu <{Echapper(relu)}>");
            return null;
        }
        if (rtb.Text != texte1)
        {
            fautes.Add($"{cas} : Text instable après normalisation");
            return null;
        }
        return canonique;
    }

    /// <summary>
    /// Aller-retour MarkdownText : forme canonique stable, et
    /// texte stable à la suite de mots près — les espaces de
    /// bord de paragraphe sont irreprésentables en Markdown
    /// canonique (perte documentée B9, élagués à la relecture) ;
    /// perdre ou changer un mot reste une faute.
    /// </summary>
    internal static string? AllerRetourMarkdown(
        RichTextBoxCustom rtb, string pose, List<string> fautes, string cas)
    {
        rtb.MarkdownText = pose;
        string canonique = rtb.MarkdownText;
        string mots1 = string.Join(" ", Mots(rtb.Text));
        rtb.MarkdownText = canonique;
        string relu = rtb.MarkdownText;
        if (relu != canonique)
        {
            fautes.Add($"{cas} : aller-retour Markdown instable, canonique <{Echapper(canonique)}> relu <{Echapper(relu)}>");
            return null;
        }
        string mots2 = string.Join(" ", Mots(rtb.Text));
        if (mots2 != mots1)
        {
            fautes.Add($"{cas} : mots instables après normalisation Markdown, avant <{Echapper(mots1)}> après <{Echapper(mots2)}>");
            return null;
        }
        return canonique;
    }
}

// =====================================================================
// STY-18 — Fuzz aller-retour StyledText
// =====================================================================

public sealed class StyFuzzStyled : ScenarioBase
{
    public override string Id => "STY-18";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText : fuzz seedé, aller-retour stable sur 1 500 cas";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Génération pseudo-aléatoire seedée (soupe de jetons + documents structurés " +
        "à fautes injectées) : jamais d'exception, set→get→set stable, Text stable " +
        "après normalisation, profondeur canonique ≤ 64, temps borné par cas. " +
        "Seeds fixes journalisées ; un échec nomme seed, index et entrée. Même " +
        "générateur que le fuzz console de préparation, flux exacts re-prouvés " +
        "au niveau modèle sur le code du push 237.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);

    // Plafond : 3 000 poses de petits documents ; coût dominant =
    // construction du FlowDocument par pose (parse + build +
    // relecture du modèle). Le fuzz pur coûte ~1 ms/cas en
    // console ; la DP ajoute la construction du document.
    // 20 000 ms avec marge (leçon TXT-05 : ne pas serrer avant
    // mesure), resserrage après journal seulement.
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);
        int[] seeds = { 20261211, 42, 7 };
        const int casParSeed = 250;
        int cas = 0;
        long maxMs = 0;
        string maxCas = "";
        foreach (int seed in seeds)
        {
            var rng = new Random(seed);
            ctx.Etape($"seed {seed}");
            for (int i = 0; i < casParSeed; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                foreach ((string entree, int index) in new[]
                {
                    (StyEtape7Aide.Generer(rng, StyEtape7Aide.JetonsStyled, 60), i),
                    (StyEtape7Aide.GenererStyledStructure(rng), 100000 + i),
                })
                {
                    cas++;
                    var chrono = Stopwatch.StartNew();
                    try
                    {
                        StyEtape7Aide.AllerRetourStyled(rtb, entree, fautes,
                            $"seed={seed} cas={index} entrée <{StyEtape7Aide.Echapper(entree)}>");
                    }
                    catch (Exception ex)
                    {
                        fautes.Add($"seed={seed} cas={index} : exception {ex.GetType().Name} {ex.Message} | entrée <{StyEtape7Aide.Echapper(entree)}>");
                    }
                    chrono.Stop();
                    if (chrono.ElapsedMilliseconds > maxMs)
                    {
                        maxMs = chrono.ElapsedMilliseconds;
                        maxCas = $"seed={seed} cas={index}";
                    }
                    if (chrono.ElapsedMilliseconds > 1000)
                        fautes.Add($"seed={seed} cas={index} : temps {chrono.ElapsedMilliseconds} ms > 1000");
                    if (fautes.Count > 20) break;
                }
                if (fautes.Count > 20) break;
                if (i % 25 == 24) await ctx.PomperAsync();
            }
            ctx.Journal($"STY-18 seed {seed} : {casParSeed * 2} cas, fautes cumulées {fautes.Count}");
            if (fautes.Count > 20) break;
        }
        // Géants seedés : bornes et linéarité à la surface DP.
        ctx.Etape("géants");
        foreach ((string entree, string nom) in new[]
        {
            (new string('[', 100000), "100000 ["),
            (string.Concat(Enumerable.Repeat("[bold]", 10000)) + "x", "imbrication 10000"),
            (string.Concat(Enumerable.Repeat("[bold]mot[/bold] ", 5000)), "5000 blocs stylés"),
        })
        {
            cas++;
            var chrono = Stopwatch.StartNew();
            string? canonique = StyEtape7Aide.AllerRetourStyled(rtb, entree, fautes, $"géant {nom}");
            chrono.Stop();
            ctx.Journal($"STY-18 géant {nom} : {chrono.ElapsedMilliseconds} ms");
            if (chrono.ElapsedMilliseconds > 5000)
                fautes.Add($"géant {nom} : temps {chrono.ElapsedMilliseconds} ms > 5000");
            if (canonique != null && StyEtape7Aide.ProfondeurCanonique(canonique) > 64)
                fautes.Add($"géant {nom} : profondeur canonique {StyEtape7Aide.ProfondeurCanonique(canonique)} > 64");
        }
        ctx.Journal($"STY-18 : {cas} cas, max {maxMs} ms ({maxCas}), seeds {string.Join(", ", seeds)}");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes.Take(8)));
    }
}

// =====================================================================
// STY-19 — Fuzz aller-retour MarkdownText
// =====================================================================

public sealed class StyFuzzMarkdown : ScenarioBase
{
    public override string Id => "STY-19";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "MarkdownText : fuzz seedé, aller-retour stable sur 750 cas";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Même patron que STY-18 sur la surface Markdown : soupe de jetons Markdown " +
        "(emphases, liens hostiles, tableaux, HTML, clôtures), jamais d'exception, " +
        "set→get→set stable, suite de mots stable (espaces de bord de paragraphe " +
        "irreprésentables : perte documentée B9). Seeds fixes journalisées.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);

    // Plafond : 1 500 poses de petits documents ; coût dominant =
    // parse Markdown + rendu FlowDocument par pose. 20 000 ms
    // avec marge, resserrage après mesure seulement.
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);
        int[] seeds = { 20261211, 42, 7 };
        const int casParSeed = 250;
        int cas = 0;
        long maxMs = 0;
        string maxCas = "";
        foreach (int seed in seeds)
        {
            var rng = new Random(seed);
            ctx.Etape($"seed {seed}");
            for (int i = 0; i < casParSeed; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                cas++;
                string entree = StyEtape7Aide.Generer(rng, StyEtape7Aide.JetonsMarkdown, 60);
                var chrono = Stopwatch.StartNew();
                try
                {
                    StyEtape7Aide.AllerRetourMarkdown(rtb, entree, fautes,
                        $"seed={seed} cas={i} entrée <{StyEtape7Aide.Echapper(entree)}>");
                }
                catch (Exception ex)
                {
                    fautes.Add($"seed={seed} cas={i} : exception {ex.GetType().Name} {ex.Message} | entrée <{StyEtape7Aide.Echapper(entree)}>");
                }
                chrono.Stop();
                if (chrono.ElapsedMilliseconds > maxMs)
                {
                    maxMs = chrono.ElapsedMilliseconds;
                    maxCas = $"seed={seed} cas={i}";
                }
                if (chrono.ElapsedMilliseconds > 1000)
                    fautes.Add($"seed={seed} cas={i} : temps {chrono.ElapsedMilliseconds} ms > 1000");
                if (fautes.Count > 20) break;
                if (i % 25 == 24) await ctx.PomperAsync();
            }
            ctx.Journal($"STY-19 seed {seed} : {casParSeed} cas, fautes cumulées {fautes.Count}");
            if (fautes.Count > 20) break;
        }
        ctx.Etape("géants");
        foreach ((string entree, string nom) in new[]
        {
            (string.Concat(Enumerable.Repeat("| a | b |\n", 3000)), "3000 lignes pipe"),
            (string.Concat(Enumerable.Repeat("**gras** et *ital* ", 3000)), "3000 emphases"),
        })
        {
            cas++;
            var chrono = Stopwatch.StartNew();
            StyEtape7Aide.AllerRetourMarkdown(rtb, entree, fautes, $"géant {nom}");
            chrono.Stop();
            ctx.Journal($"STY-19 géant {nom} : {chrono.ElapsedMilliseconds} ms");
            if (chrono.ElapsedMilliseconds > 5000)
                fautes.Add($"géant {nom} : temps {chrono.ElapsedMilliseconds} ms > 5000");
        }
        ctx.Journal($"STY-19 : {cas} cas, max {maxMs} ms ({maxCas}), seeds {string.Join(", ", seeds)}");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes.Take(8)));
    }
}

// =====================================================================
// STY-20 — Conversions croisées fuzz
// =====================================================================

public sealed class StyFuzzCroise : ScenarioBase
{
    public override string Id => "STY-20";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "Conversions croisées : Styled→Md→Styled→Md stable après 1re conversion (fuzz)";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Documents StyledText seedés convertis par le moyeu : Styled→Markdown→" +
        "Styled→Markdown stable après la première conversion (point fixe des " +
        "trois vues), aucun mot d'origine perdu (les dégradations documentées " +
        "peuvent ajouter des mots, jamais en perdre), jamais d'exception. " +
        "Complète STY-08 (cas écrits à la main).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);

    // Plafond : 1 200 cas × 3 poses/conversions ; coût dominant =
    // reconstructions du document par conversion. 20 000 ms avec
    // marge, resserrage après mesure seulement.
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);
        int[] seeds = { 20261211, 42, 7 };
        const int casParSeed = 200;
        int cas = 0;
        foreach (int seed in seeds)
        {
            var rng = new Random(seed);
            ctx.Etape($"seed {seed}");
            for (int i = 0; i < casParSeed; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                foreach ((string entree, int index) in new[]
                {
                    (StyEtape7Aide.GenererStyledStructure(rng), i),
                    (StyEtape7Aide.Generer(rng, StyEtape7Aide.JetonsStyled, 40), 200000 + i),
                })
                {
                    cas++;
                    string nom = $"seed={seed} cas={index} entrée <{StyEtape7Aide.Echapper(entree)}>";
                    try
                    {
                        rtb.StyledText = entree;
                        string mots0 = rtb.Text;
                        string md1 = rtb.MarkdownText;
                        rtb.MarkdownText = md1;
                        string sty1 = rtb.StyledText;
                        rtb.StyledText = sty1;
                        string md2 = rtb.MarkdownText;
                        if (md1 != md2)
                            fautes.Add($"{nom} : Md instable après conversion, md1 <{StyEtape7Aide.Echapper(md1)}> md2 <{StyEtape7Aide.Echapper(md2)}>");
                        string sty2 = rtb.StyledText;
                        rtb.StyledText = sty2;
                        if (rtb.StyledText != sty2)
                            fautes.Add($"{nom} : Styled instable après conversion");
                        if (!StyEtape7Aide.EstSousSuite(mots0, rtb.Text))
                            fautes.Add($"{nom} : mots perdus, avant <{StyEtape7Aide.Echapper(mots0)}> après <{StyEtape7Aide.Echapper(rtb.Text)}> (md1 <{StyEtape7Aide.Echapper(md1)}>)");
                    }
                    catch (Exception ex)
                    {
                        fautes.Add($"{nom} : exception {ex.GetType().Name} {ex.Message}");
                    }
                    if (fautes.Count > 20) break;
                }
                if (fautes.Count > 20) break;
                if (i % 25 == 24) await ctx.PomperAsync();
            }
            ctx.Journal($"STY-20 seed {seed} : {casParSeed * 2} cas, fautes cumulées {fautes.Count}");
            if (fautes.Count > 20) break;
        }
        ctx.Journal($"STY-20 : {cas} cas, seeds {string.Join(", ", seeds)}");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes.Take(8)));
    }
}

// =====================================================================
// STY-21 — Matrice exhaustive des paires de balises et des blocs
// =====================================================================

public sealed class StyMatricePaires : ScenarioBase
{
    public override string Id => "STY-21";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "StyledText : 12×12 paires imbriquées et matrice des blocs combinés";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Chaque paire ordonnée de balises inline (132) posée dans les deux ordres " +
        "d'imbrication : la forme canonique relue est la même (ordre fixe " +
        "link>font>size>color>highlight>bold>italic>underline>strikethrough>" +
        "sup/sub>code) et les deux styles sont effectifs. Conflits documentés " +
        "assertés comme pertes : sup/sub (l'intérieur gagne), code impose " +
        "police et fond (font/highlight du même run perdus, canonique [code] " +
        "seul). Triples nommés et échantillonnés. Matrice des blocs combinés : " +
        "titres stylés, citation (multi-paragraphe, liste, titre, règle), " +
        "alignements ×4, codeblock (fermeture tapée, non fermé), listes " +
        "imbriquées et items stylés/vides, balise de bloc inconnue littérale, " +
        "et régression du bug « paragraphe vide mange un caractère » " +
        "(corrigé au push 238).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    // Plafond : ~600 poses minuscules (paires ×2 ordres, triples,
    // blocs) ; coût dominant = construction du FlowDocument par
    // pose. 8 000 ms avec marge sur ce coût (STY-01 : ~15 poses
    // pompées en 2 000 ms de plafond ; ici poses synchrones sans
    // pompe par cas), resserrage après mesure seulement.
    public override long SeuilLentMs => 8000;

    // (ouverture, fermeture, nom court) — l'ordre du tableau est
    // l'ordre canonique fixe (extérieur → intérieur).
    private static readonly (string Ouv, string Ferm, string Nom)[] Balises =
    {
        ("[link=https://exemple.com]", "[/link]", "link"),
        ("[font=Arial]", "[/font]", "font"),
        ("[size=14]", "[/size]", "size"),
        ("[color=#FF0000]", "[/color]", "color"),
        ("[highlight=#FFFF00]", "[/highlight]", "highlight"),
        ("[bold]", "[/bold]", "bold"),
        ("[italic]", "[/italic]", "italic"),
        ("[underline]", "[/underline]", "underline"),
        ("[strikethrough]", "[/strikethrough]", "strikethrough"),
        ("[sup]", "[/sup]", "sup"),
        ("[sub]", "[/sub]", "sub"),
        ("[code]", "[/code]", "code"),
    };

    private static bool StylePresent(StyAide.RunEffectif? r, string nom) => nom switch
    {
        "link" => r?.Lien != null && r.Lien.Contains("exemple.com"),
        "font" => r?.Police == "Arial",
        "size" => r != null && Math.Abs(r.Taille - 14) < 0.01,
        "color" => r?.Couleur == "#FF0000",
        "highlight" => r?.Fond == "#FFFF00",
        "bold" => r is { Gras: true },
        "italic" => r is { Italique: true },
        "underline" => r is { Souligne: true },
        "strikethrough" => r is { Barre: true },
        "sup" => r?.Position == BaselineAlignment.Superscript,
        "sub" => r?.Position == BaselineAlignment.Subscript,
        "code" => r?.Police == "Consolas" && r?.Fond == "#F0F0F0",
        _ => false,
    };

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        ctx.Etape("paires ordonnées");
        int paires = 0;
        for (int a = 0; a < Balises.Length; a++)
        {
            for (int b = 0; b < Balises.Length; b++)
            {
                if (a == b) continue;
                paires++;
                var (ouvA, fermA, nomA) = Balises[a];
                var (ouvB, fermB, nomB) = Balises[b];
                bool conflitPosition =
                    (nomA is "sup" or "sub") && (nomB is "sup" or "sub");
                // Code impose police et fond de code : font et
                // highlight du même run sont ignorés (documenté
                // dans ConstruireRun), la canonique ne porte
                // que [code] — perte assertée comme telle.
                bool conflitCode =
                    (nomA == "code" && nomB is "font" or "highlight")
                    || (nomB == "code" && nomA is "font" or "highlight");
                string? c1 = StyEtape7Aide.AllerRetourStyled(rtb,
                    $"{ouvA}{ouvB}mot{fermB}{fermA}", fautes, $"paire {nomA}>{nomB}");
                string? c2 = StyEtape7Aide.AllerRetourStyled(rtb,
                    $"{ouvB}{ouvA}mot{fermA}{fermB}", fautes, $"paire {nomB}>{nomA}");
                if (c1 == null || c2 == null) continue;
                if (conflitPosition)
                {
                    // Une seule position survit : l'intérieur de
                    // chaque pose. Les deux poses donnent donc
                    // des formes différentes, chacune stable.
                    Exiger(c1 == $"{ouvB}mot{fermB}",
                        $"conflit {nomA}>{nomB} : canonique <{c1}>, attendu intérieur seul");
                    Exiger(c2 == $"{ouvA}mot{fermA}",
                        $"conflit {nomB}>{nomA} : canonique <{c2}>, attendu intérieur seul");
                    continue;
                }
                if (conflitCode)
                {
                    Exiger(c1 == "[code]mot[/code]" && c2 == "[code]mot[/code]",
                        $"conflit code {nomA}/{nomB} : canoniques <{c1}>/<{c2}>, attendu [code] seul (perte documentée)");
                    var runCode = StyAide.RunContenant(StyAide.Runs(rtb.Document), "mot");
                    Exiger(StylePresent(runCode, "code"),
                        $"conflit code {nomA}/{nomB} : style code non effectif");
                    continue;
                }
                Exiger(c1 == c2,
                    $"paire {nomA}/{nomB} : ordres donnent <{c1}> et <{c2}>, attendu même canonique");
                // Forme canonique attendue : extérieur = premier
                // dans l'ordre fixe (indices croissants du tableau).
                int ext = Math.Min(a, b), inter = Math.Max(a, b);
                string attendu =
                    $"{Balises[ext].Ouv}{Balises[inter].Ouv}mot{Balises[inter].Ferm}{Balises[ext].Ferm}";
                Exiger(c1 == attendu,
                    $"paire {nomA}/{nomB} : canonique <{c1}>, attendu <{attendu}>");
                var run = StyAide.RunContenant(StyAide.Runs(rtb.Document), "mot");
                Exiger(StylePresent(run, nomA), $"paire {nomA}/{nomB} : style {nomA} non effectif");
                Exiger(StylePresent(run, nomB), $"paire {nomA}/{nomB} : style {nomB} non effectif");
                if (fautes.Count > 20) break;
            }
            if (fautes.Count > 20) break;
            await ctx.PomperAsync();
        }
        ctx.Journal($"STY-21 : {paires} paires ordonnées exercées");

        ctx.Etape("triples");
        // Triples nommés : ordre canonique exact attendu.
        (string Pose, string Attendu, string Cas)[] triples =
        {
            ("[code][bold][link=https://exemple.com]mot[/link][/bold][/code]",
             "[link=https://exemple.com][bold][code]mot[/code][/bold][/link]", "link/bold/code"),
            ("[highlight=#FFFF00][font=Arial][size=14]mot[/size][/font][/highlight]",
             "[font=Arial][size=14][highlight=#FFFF00]mot[/highlight][/size][/font]", "font/size/highlight"),
            ("[sub][underline][italic]mot[/italic][/underline][/sub]",
             "[italic][underline][sub]mot[/sub][/underline][/italic]", "italic/underline/sub"),
            ("[color=#FF0000][strikethrough][bold]mot[/bold][/strikethrough][/color]",
             "[color=#FF0000][bold][strikethrough]mot[/strikethrough][/bold][/color]", "color/bold/strike"),
        };
        foreach ((string pose, string attendu, string cas) in triples)
        {
            string? c = StyEtape7Aide.AllerRetourStyled(rtb, pose, fautes, $"triple {cas}");
            Exiger(c == attendu, $"triple {cas} : canonique <{c}>, attendu <{attendu}>");
        }
        // Tous les triples de {bold, italic, underline,
        // strikethrough, code, sup} : stabilité + 3 styles.
        string[] sous = { "bold", "italic", "underline", "strikethrough", "code", "sup" };
        int triplesExerces = 0;
        for (int a = 0; a < sous.Length; a++)
        for (int b = a + 1; b < sous.Length; b++)
        for (int c = b + 1; c < sous.Length; c++)
        {
            triplesExerces++;
            string pose = $"[{sous[c]}][{sous[b]}][{sous[a]}]mot[/{sous[a]}][/{sous[b]}][/{sous[c]}]";
            string? canonique = StyEtape7Aide.AllerRetourStyled(rtb, pose, fautes,
                $"triple {sous[a]}/{sous[b]}/{sous[c]}");
            if (canonique == null) continue;
            var run = StyAide.RunContenant(StyAide.Runs(rtb.Document), "mot");
            foreach (string nom in new[] { sous[a], sous[b], sous[c] })
                Exiger(StylePresent(run, nom),
                    $"triple {sous[a]}/{sous[b]}/{sous[c]} : style {nom} non effectif");
            if (fautes.Count > 20) break;
        }
        ctx.Journal($"STY-21 : {triplesExerces} triples exercés");

        ctx.Etape("matrice blocs combinés");
        void BlocExact(string pose, string attendu, string cas)
        {
            string? c = StyEtape7Aide.AllerRetourStyled(rtb, pose, fautes, cas);
            Exiger(c == attendu, $"{cas} : canonique <{StyEtape7Aide.Echapper(c ?? "")}>, attendu <{StyEtape7Aide.Echapper(attendu)}>");
        }

        BlocExact("[h3]Titre [bold]gras[/bold] et [color=#FF0000]rouge[/color][/h3]",
            "[h3]Titre [bold]gras[/bold] et [color=#FF0000]rouge[/color][/h3]", "h3 stylé");
        Exiger(Math.Abs((StyAide.Paragraphes(rtb.Document).FirstOrDefault()?.FontSize ?? 0) - 16) < 0.01,
            "h3 stylé : taille de titre ≠ 16");

        BlocExact("[quote]Un.\n\nDeux.[/quote]",
            "[quote]\nUn.\n\nDeux.\n[/quote]", "citation multi-paragraphe");
        BlocExact("[quote][list][item]a[/item][item]b[/item][/list][/quote]",
            "[quote]\n[list][item]a[/item][item]b[/item][/list]\n[/quote]", "citation liste");
        BlocExact("[quote][hr][/quote]", "[quote]\n[hr]\n[/quote]", "citation règle");
        StyEtape7Aide.AllerRetourStyled(rtb, "[quote][h2]Dans[/h2]\n\nTexte.[/quote]", fautes, "citation titre");
        Exiger(rtb.Text.Contains("Dans") && rtb.Text.Contains("Texte."),
            $"citation titre : texte perdu <{rtb.Text}>");
        var runDans = StyAide.RunContenant(StyAide.Runs(rtb.Document), "Dans");
        Exiger(runDans != null && Math.Abs(runDans.TailleParagraphe - 20) < 0.01,
            $"citation titre : taille du titre en citation {runDans?.TailleParagraphe}, attendu 20");

        BlocExact("[align=right][bold]droite[/bold][/align]",
            "[align=right][bold]droite[/bold][/align]", "align right stylé");
        Exiger(StyAide.Paragraphes(rtb.Document).FirstOrDefault()?.TextAlignment == TextAlignment.Right,
            "align right stylé : TextAlignment ≠ Right");
        BlocExact("[align=justify]justifié[/align]", "[align=justify]justifié[/align]", "align justify");
        BlocExact("[align=left]gauche[/align]", "gauche", "align left défaut non émis");

        BlocExact("[hr]", "[hr]", "règle seule");
        Exiger(rtb.Document?.Blocks.OfType<BlockUIContainer>().Any() == true,
            "règle seule : BlockUIContainer absent");
        BlocExact("Avant\n\n[hr]\n\nAprès", "Avant\n\n[hr]\n\nAprès", "règle entre paragraphes");

        BlocExact("[codeblock]var x = 1;[/codeblock]",
            "[codeblock]\nvar x = 1;\n[/codeblock]", "codeblock simple");
        BlocExact("[codeblock]jamais fermé",
            "[codeblock]\njamais fermé\n[/codeblock]", "codeblock non fermé");
        BlocExact("[codeblock]\nvar s = \"\\[/codeblock]\";\n\\[bold] reste\n[/codeblock]",
            "[codeblock]\nvar s = \"\\[/codeblock]\";\n\\[bold] reste\n[/codeblock]", "codeblock fermeture tapée");
        Exiger(rtb.Text.Contains("[/codeblock]") && rtb.Text.Contains("[bold] reste"),
            $"codeblock fermeture tapée : contenu incomplet <{rtb.Text}>");

        BlocExact("[list=ordered][item]a[list=ordered][item]a1[/item][item]a2[/item][/list][/item][item]b[/item][/list]",
            "[list=ordered][item]a[list=ordered][item]a1[/item][item]a2[/item][/list][/item][item]b[/item][/list]",
            "sous-liste ordonnée");
        BlocExact("[list][item]a[list=ordered][item]1[/item][/list][/item][/list]",
            "[list][item]a[list=ordered][item]1[/item][/list][/item][/list]", "liste mixte");
        BlocExact("[list][item][bold]gras[/bold] et [link=https://exemple.com]lien[/link][/item][/list]",
            "[list][item][bold]gras[/bold] et [link=https://exemple.com]lien[/link][/item][/list]", "item stylé");
        StyEtape7Aide.AllerRetourStyled(rtb, "[list][item][/item][item]x[/item][/list]", fautes, "item vide");
        List? listeVide = rtb.Document?.Blocks.OfType<List>().FirstOrDefault();
        Exiger(listeVide != null && listeVide.ListItems.Count == 2,
            $"item vide : {listeVide?.ListItems.Count} items, attendu 2 (l'item vide survit)");
        Exiger(rtb.Text.Contains("x"), "item vide : texte perdu");

        BlocExact("[h7]pas un titre[/h7]", "\\[h7]pas un titre\\[/h7]", "h7 inconnu littéral");
        Exiger(rtb.Text == "[h7]pas un titre[/h7]", $"h7 inconnu : Text <{rtb.Text}>");

        // Régression push 238 : un paragraphe vide fait de
        // balises suivi d'exactement une ligne vide mangeait le
        // premier caractère du paragraphe suivant (sécurité
        // anti-boucle de LireBlocs). Le texte entier survit.
        ctx.Etape("régression paragraphe vide");
        BlocExact("[h1][/h1]\n\nCorps", "Corps", "titre vide puis paragraphe");
        BlocExact("[align=center][/align]\n\nCorps", "Corps", "align vide puis paragraphe");
        BlocExact("[bold][/bold]\n\nCorps", "Corps", "inline vide puis paragraphe");
        BlocExact("a\n\n[h1][/h1]\n\nCorps", "a\n\nCorps", "titre vide entre paragraphes");
        BlocExact("[h1] [/h1]\n\nCorps", "Corps", "titre blanc puis paragraphe");
        BlocExact("[h1][/h1]Corps", "[h1]Corps[/h1]", "titre vide sans séparation");
        BlocExact("[quote][/quote]\n\nCorps", "Corps", "citation vide puis paragraphe");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes.Take(8)));
    }
}

// =====================================================================
// STY-22 — Matrice des dégradations documentées
// =====================================================================

public sealed class StyMatriceDegradations : ScenarioBase
{
    public override string Id => "STY-22";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "Dégradations documentées : chacune exercée et vérifiée comme telle";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Chaque dégradation de la spec exercée une à une et assertée comme perte " +
        "documentée, jamais comme échec : hex invalide et noms de couleur " +
        "littéraux (D3), tailles clampées 1-512 (D4, bornes incluses), schémas " +
        "de lien refusés (javascript/ftp/file/data/relatif/sans hôte), police " +
        "vide, align inconnu, balises croisées (fermeture nommée dépile, " +
        "orpheline littérale), tableau→texte StyledText strict (D2, styles de " +
        "cellules perdus), pinceau non solide→couleur perdue, image→alt, HTML " +
        "littéral, code+lien→lien seul en Markdown, emphase sur code préservée, " +
        "citation dégradée stable, accent grave collé au code, ! collé à un " +
        "lien. Aucune ne doit lever ni corrompre le texte.";

    // Plafond : ~60 poses courtes ; coût dominant = constructions
    // de documents par pose ; 5 000 ms avec marge.
    public override long SeuilLentMs => 5000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        ctx.Etape("couleurs et tailles");
        foreach (string pose in new[]
        {
            "[color=red]x[/color]", "[color=#FF00]x[/color]",
            "[color=#ZZZZZZ]x[/color]", "[highlight=banane]x[/highlight]",
            "[size=NaN]x[/size]", "[size=Infinity]x[/size]", "[size=abc]x[/size]",
            "[font=]x[/font]", "[font=   ]x[/font]", "[align=milieu]x[/align]",
        })
        {
            string? c = StyEtape7Aide.AllerRetourStyled(rtb, pose, fautes, $"littéral {pose}");
            Exiger(rtb.Text == pose, $"littéral {pose} : Text <{rtb.Text}>, attendu la pose entière en texte");
            Exiger(c != null && c.Contains("\\["),
                $"littéral {pose} : canonique <{c}> sans échappement, la balise a été interprétée");
        }
        foreach ((string pose, string attendu) in new[]
        {
            ("[size=0]x[/size]", "[size=1]x[/size]"),
            ("[size=-5]x[/size]", "[size=1]x[/size]"),
            ("[size=999999]x[/size]", "[size=512]x[/size]"),
            ("[size=13.5]x[/size]", "[size=13.5]x[/size]"),
            ("[size=512]x[/size]", "[size=512]x[/size]"),
            ("[size=1]x[/size]", "[size=1]x[/size]"),
        })
        {
            string? c = StyEtape7Aide.AllerRetourStyled(rtb, pose, fautes, $"clamp {pose}");
            Exiger(c == attendu, $"clamp {pose} : canonique <{c}>, attendu <{attendu}>");
        }

        ctx.Etape("schémas de lien");
        foreach (string url in new[]
        {
            "javascript:alert(1)", "ftp://x", "file:///etc/passwd",
            "data:text/html,x", "/relatif", "notes.md", "http://", "https://",
        })
        {
            StyEtape7Aide.AllerRetourStyled(rtb, $"[link={url}]mot[/link]", fautes, $"lien refusé {url}");
            var run = StyAide.RunContenant(StyAide.Runs(rtb.Document), "mot");
            Exiger(run?.Lien == null, $"lien refusé {url} : lien présent <{run?.Lien}>");
            Exiger(rtb.Text == "mot", $"lien refusé {url} : Text <{rtb.Text}>, attendu le texte intérieur");
        }
        foreach (string url in new[] { "https://exemple.com", "http://exemple.com/a?b=1", "mailto:a@b.c" })
        {
            string? c = StyEtape7Aide.AllerRetourStyled(rtb, $"[link={url}]mot[/link]", fautes, $"lien permis {url}");
            Exiger(c == $"[link={url}]mot[/link]", $"lien permis {url} : canonique <{c}>");
            var run = StyAide.RunContenant(StyAide.Runs(rtb.Document), "mot");
            Exiger(run?.Lien != null, $"lien permis {url} : lien absent du document");
        }

        ctx.Etape("balises croisées");
        // Fermeture nommée : ferme la balise nommée et tout ce
        // qui a été ouvert dedans ; la fermeture restante devient
        // orpheline, donc littérale (spec §5).
        string? croise = StyEtape7Aide.AllerRetourStyled(rtb,
            "[bold][italic]x[/bold]y[/italic]", fautes, "croisées bold/italic");
        Exiger(croise == "[bold][italic]x[/italic][/bold]y\\[/italic]",
            $"croisées : canonique <{croise}>, attendu x gras+italique, y nu, [/italic] littéral");
        Exiger(rtb.Text == "xy[/italic]", $"croisées : Text <{rtb.Text}>");
        var runX = StyAide.RunContenant(StyAide.Runs(rtb.Document), "x");
        Exiger(runX is { Gras: true, Italique: true }, "croisées : x non gras+italique");
        var runY = StyAide.RunContenant(StyAide.Runs(rtb.Document), "y[/italic]");
        Exiger(runY is { Gras: false, Italique: false }, "croisées : y stylé à tort");
        string? croiseLien = StyEtape7Aide.AllerRetourStyled(rtb,
            "[link=https://exemple.com][bold]x[/link]y[/bold]", fautes, "croisées lien/bold");
        Exiger(croiseLien == "[link=https://exemple.com][bold]x[/bold][/link]y\\[/bold]",
            $"croisées lien : canonique <{croiseLien}>");

        ctx.Etape("tableau vers StyledText (D2)");
        StyEtape7Aide.AllerRetourMarkdown(rtb,
            "| a | b |\n| --- | ---: |\n| **1** | 2 |", fautes, "tableau D2");
        Exiger(StyAide.PremierTableau(rtb.Document) != null, "D2 : Table absente après pose MarkdownText");
        Exiger(rtb.StyledText == "a b\n1 2",
            $"D2 : StyledText <{StyEtape7Aide.Echapper(rtb.StyledText)}>, attendu texte seul strict « a b / 1 2 » (styles de cellules perdus, D2)");

        ctx.Etape("pinceau non solide");
        var docDegrade = new FlowDocument();
        var paragraphe = new Paragraph();
        paragraphe.Inlines.Add(new Run("avant "));
        paragraphe.Inlines.Add(new Run("degrade")
        {
            Foreground = new LinearGradientBrush(Colors.Red, Colors.Blue, 0),
            FontWeight = FontWeights.Bold,
        });
        paragraphe.Inlines.Add(new Run(" apres"));
        docDegrade.Blocks.Add(paragraphe);
        rtb.Document = docDegrade;
        await ctx.PomperAsync();
        string styledDegrade = rtb.StyledText;
        Exiger(!styledDegrade.Contains("[color="),
            $"pinceau non solide : couleur émise <{styledDegrade}>, attendu couleur perdue");
        Exiger(styledDegrade.Contains("[bold]degrade[/bold]"),
            $"pinceau non solide : gras perdu <{styledDegrade}>");
        Exiger(rtb.Text.Contains("degrade"), "pinceau non solide : texte perdu");

        ctx.Etape("image et HTML Markdown");
        StyEtape7Aide.AllerRetourMarkdown(rtb,
            "avant ![alt texte](https://exemple.com/i.png) après", fautes, "image alt");
        Exiger(rtb.Text == "avant alt texte après", $"image : Text <{rtb.Text}>, attendu le texte alternatif seul");
        StyEtape7Aide.AllerRetourMarkdown(rtb, "x ![](https://exemple.com/i.png) y", fautes, "image alt vide");
        Exiger(rtb.Text == "x  y", $"image alt vide : Text <{rtb.Text}>, attendu <x  y>");
        StyEtape7Aide.AllerRetourMarkdown(rtb,
            "<u>souligné</u> et <script>alert(1)</script>", fautes, "HTML littéral");
        Exiger(rtb.Text.Contains("<u>souligné</u>"),
            $"HTML : Text <{rtb.Text}>, attendu le HTML en texte littéral");
        var runHtml = StyAide.RunContenant(StyAide.Runs(rtb.Document), "souligné");
        Exiger(runHtml is { Souligne: false }, "HTML : <u> interprété comme souligné");

        ctx.Etape("code, lien, emphase");
        StyEtape7Aide.AllerRetourStyled(rtb,
            "[link=https://exemple.com][code]x[/code][/link]", fautes, "code+lien");
        Exiger(rtb.MarkdownText == "[x](https://exemple.com)",
            $"code+lien : MarkdownText <{rtb.MarkdownText}>, attendu le lien seul (code perdu avec un lien)");
        StyEtape7Aide.AllerRetourMarkdown(rtb, "**`x`** et *`y`* et ~~`z`~~", fautes, "emphase sur code");
        Exiger(rtb.StyledText.Contains("[bold][code]x[/code][/bold]"),
            $"emphase sur code : StyledText <{rtb.StyledText}>, gras du code perdu");
        Exiger(rtb.StyledText.Contains("[italic][code]y[/code][/italic]"),
            $"emphase sur code : StyledText <{rtb.StyledText}>, italique du code perdu");
        Exiger(rtb.StyledText.Contains("[strikethrough][code]z[/code][/strikethrough]"),
            $"emphase sur code : StyledText <{rtb.StyledText}>, barré du code perdu");

        ctx.Etape("citation dégradée, accents collés");
        StyEtape7Aide.AllerRetourStyled(rtb,
            "[quote][list][item]a[/item][item]b[/item][/list][/quote]", fautes, "citation liste");
        string mdCitation = rtb.MarkdownText;
        rtb.MarkdownText = mdCitation;
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == mdCitation,
            $"citation dégradée : Md instable <{StyEtape7Aide.Echapper(mdCitation)}> puis <{StyEtape7Aide.Echapper(rtb.MarkdownText)}>");
        Exiger(rtb.Text.Contains("a") && rtb.Text.Contains("b"), "citation dégradée : texte perdu");

        StyEtape7Aide.AllerRetourStyled(rtb, "`[code]x[/code]", fautes, "accent collé au code");
        string mdAccent = rtb.MarkdownText;
        rtb.MarkdownText = mdAccent;
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == mdAccent,
            $"accent collé : Md instable <{StyEtape7Aide.Echapper(mdAccent)}> puis <{StyEtape7Aide.Echapper(rtb.MarkdownText)}>");
        Exiger(rtb.Text == "`x", $"accent collé : Text <{rtb.Text}>, attendu <`x>");

        StyEtape7Aide.AllerRetourStyled(rtb, "![link=https://exemple.com]n[/link]", fautes, "! collé au lien");
        string mdBang = rtb.MarkdownText;
        rtb.MarkdownText = mdBang;
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == mdBang,
            $"! collé : Md instable <{StyEtape7Aide.Echapper(mdBang)}> puis <{StyEtape7Aide.Echapper(rtb.MarkdownText)}>");
        Exiger(rtb.Text == "!n", $"! collé : Text <{rtb.Text}>, attendu <!n> (pas une image)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes.Take(8)));
    }
}

// =====================================================================
// STY-23 — Matrice des tableaux mal formés
// =====================================================================

public sealed class StyMatriceTableaux : ScenarioBase
{
    public override string Id => "STY-23";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "Tableaux GFM : chaque façon de casser l'en-tête ou la séparation";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Matrice des tableaux : valide (alignements ×4 — gauche = défaut non " +
        "émis, cellules vides, pipes échappés ou en code, sans pipes de bord, " +
        "séparation à 1 tiret, en-tête seul suivi de texte libre) rendu en " +
        "vrai Table et aller-retour stable ; mal formé (sans séparation, " +
        "colonnes incohérentes, rangée courte/longue, séparation ===, " +
        "65 colonnes) = paragraphe littéral entier, jamais de complétion " +
        "silencieuse ; tableau en citation dégradé proprement, géant borné.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Plafond : ~25 poses dont un géant de 2 010 cellules ; coût
    // dominant = layout des Table (bloc le plus lourd, cf.
    // STY-15 : géant borné 20 000 cellules en 4 000 ms). Ici le
    // géant fait le dixième de cette borne ; 8 000 ms avec marge
    // sur le layout répété des poses valides.
    public override long SeuilLentMs => 8000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);

        void CasValide(string pose, string cas, int cellulesAttendues)
        {
            StyEtape7Aide.AllerRetourMarkdown(rtb, pose, fautes, cas);
            Table? table = StyAide.PremierTableau(rtb.Document);
            Exiger(table != null, $"{cas} : Table absente, attendu un vrai tableau");
            if (table != null)
                Exiger(StyAide.NombreCellules(table) == cellulesAttendues,
                    $"{cas} : {StyAide.NombreCellules(table)} cellules, attendu {cellulesAttendues}");
        }

        void CasLitteral(string pose, string cas)
        {
            StyEtape7Aide.AllerRetourMarkdown(rtb, pose, fautes, cas);
            Exiger(StyAide.PremierTableau(rtb.Document) == null,
                $"{cas} : Table présente, attendu paragraphe littéral");
            Exiger(rtb.Text.Contains("|"), $"{cas} : pipes perdus de Text <{rtb.Text}>");
        }

        ctx.Etape("valides");
        CasValide("| a | b | c | d |\n| --- | :--- | ---: | :---: |\n| 1 | 2 | 3 | 4 |",
            "alignements x4", 8);
        // Gauche = défaut : émis « --- » comme Aucun (même
        // principe que [align=left] non émis, STY-02) ; droite
        // et centre survivent tels quels.
        Exiger(rtb.MarkdownText ==
            "| a | b | c | d |\n| --- | --- | ---: | :---: |\n| 1 | 2 | 3 | 4 |",
            $"alignements x4 : MarkdownText <{StyEtape7Aide.Echapper(rtb.MarkdownText)}>, attendu la forme canonique paddée");
        CasValide("| a | b |\n|-|-|\n| 1 | 2 |", "séparation 1 tiret", 4);
        CasValide("a | b\n--- | ---\n1 | 2", "sans pipes de bord", 4);
        CasValide("| a |  |\n| --- | --- |\n|  | 2 |", "cellules vides", 4);
        CasValide("| a \\| b | c |\n| --- | --- |\n| `x|y` | **gras** |", "pipe échappé et en code", 4);
        Exiger(rtb.Text.Contains("a | b"), $"pipe échappé : Text <{rtb.Text}> sans le pipe littéral");
        Exiger(rtb.Text.Contains("x|y"), $"pipe en code : Text <{rtb.Text}> sans x|y");
        CasValide("| a |\n| --- |\n| 1 |\n\n# Titre après", "tableau puis titre", 2);
        Exiger(rtb.Text.Contains("Titre après"), "tableau puis titre : titre perdu");
        // En-tête + séparation sans rangée : tableau valide à
        // en-tête seul (GFM) ; la ligne non-tableau qui suit le
        // termine sans l'invalider.
        CasValide("| a | b |\n| --- | --- |\ntexte libre", "en-tête seul puis texte libre", 2);
        Exiger(rtb.Text.Contains("texte libre"), "en-tête seul : texte libre perdu");

        ctx.Etape("mal formés");
        CasLitteral("| a | b |\n| 1 | 2 |", "sans séparation");
        CasLitteral("| a | b | c |\n| --- | --- |\n| 1 | 2 | 3 |", "séparation 2 pour en-tête 3");
        CasLitteral("| a | b |\n| --- | --- | --- |\n| 1 | 2 |", "séparation 3 pour en-tête 2");
        CasLitteral("| a | b |\n| --- | --- |\n| 1 |", "rangée trop courte");
        CasLitteral("| a | b |\n| --- | --- |\n| 1 | 2 | 3 |", "rangée trop longue");
        CasLitteral("| a | b |\n| === | === |\n| 1 | 2 |", "séparation === invalide");
        var sb65 = new StringBuilder();
        sb65.Append('|');
        for (int i = 0; i < 65; i++) sb65.Append(" c").Append(i).Append(" |");
        sb65.Append("\n|");
        for (int i = 0; i < 65; i++) sb65.Append(" --- |");
        sb65.Append("\n|");
        for (int i = 0; i < 65; i++) sb65.Append(" x |");
        CasLitteral(sb65.ToString(), "65 colonnes (borne 64)");

        ctx.Etape("citation et géant");
        StyEtape7Aide.AllerRetourMarkdown(rtb,
            "> | a | b |\n> | --- | --- |\n> | 1 | 2 |", fautes, "tableau en citation");
        Exiger(rtb.Text.Contains("a") && rtb.Text.Contains("2"),
            $"tableau en citation : texte perdu <{rtb.Text}>");

        var geant = new StringBuilder("| a | b | c | d | e | f | g | h | i | j |\n|---|---|---|---|---|---|---|---|---|---|\n");
        for (int i = 0; i < 200; i++)
            geant.Append($"| r{i} | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |\n");
        var chrono = Stopwatch.StartNew();
        StyEtape7Aide.AllerRetourMarkdown(rtb, geant.ToString(), fautes, "géant 200x10");
        chrono.Stop();
        Table? tableGeante = StyAide.PremierTableau(rtb.Document);
        Exiger(tableGeante != null && StyAide.NombreCellules(tableGeante) == 2010,
            $"géant : {(tableGeante == null ? 0 : StyAide.NombreCellules(tableGeante))} cellules, attendu 2010");
        ctx.Journal($"STY-23 géant 200x10 : {chrono.ElapsedMilliseconds} ms");
        Exiger(chrono.ElapsedMilliseconds <= 5000,
            $"géant : {chrono.ElapsedMilliseconds} ms > 5000");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes.Take(8)));
    }
}

// =====================================================================
// STY-24 — Couverture des exemples de vitrine
// =====================================================================

public sealed class StyCouvertureExemples : ScenarioBase
{
    public override string Id => "STY-24";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "Exemples v60 : chaque exemple de vitrine exercé tel quel";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Les exemples aller-retour de la vitrine v60 (EXEMPLES-STYLEDTEXT-V60) " +
        "exercés verbatim : « tu mets » posé, « tu récupères » vérifié en forme " +
        "canonique exacte, rendu vérifié par les styles effectifs, re-pose au " +
        "point fixe. Exemples 8-9 par la frappe réelle, exemple 13 par " +
        "sauvegarde JSON et rechargement. Ajouts du plan d'implémentation " +
        "(étape 7) : ex.3 bornes [size=0]→1 et [color=red] littéral, ex.10 " +
        "balises croisées, ex.11 forme canonique en paragraphes séparés, " +
        "ex.15 tableau GFM (vrai tableau, alignements, dégradation D2 lue en " +
        "StyledText), ex.16 codeblock avec [/codeblock] tapé, ex.17 citation " +
        "multi-paragraphe, sous-liste et règle. Aucun exemple de vitrine " +
        "sans scénario (COUVERTURE-EXEMPLES).";

    // Plafond : ~25 poses courtes + 2 frappes + JSON ; coût
    // dominant = constructions de documents et pompes des
    // exemples frappés ; 6 000 ms avec marge.
    public override long SeuilLentMs => 6000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        Exiger(interne != null, "boîte interne introuvable");

        void Exemple(string pose, string attendu, string cas)
        {
            string? c = StyEtape7Aide.AllerRetourStyled(rtb, pose, fautes, cas);
            Exiger(c == attendu, $"{cas} : récupéré <{c}>, attendu <{attendu}>");
        }

        ctx.Etape("exemples 1-7");
        Exemple(
            "[bold]important[/bold], [italic]doux[/italic], [underline]souligné[/underline], [strikethrough]rayé[/strikethrough]",
            "[bold]important[/bold], [italic]doux[/italic], [underline]souligné[/underline], [strikethrough]rayé[/strikethrough]",
            "ex1 styles de base");
        var runs1 = StyAide.Runs(rtb.Document);
        Exiger(StyAide.RunContenant(runs1, "important") is { Gras: true }, "ex1 : important non gras");
        Exiger(StyAide.RunContenant(runs1, "rayé") is { Barre: true }, "ex1 : rayé non barré");

        Exemple("[bold][italic]gras et italique[/italic][/bold]",
            "[bold][italic]gras et italique[/italic][/bold]", "ex2 combinés");
        var run2 = StyAide.RunContenant(StyAide.Runs(rtb.Document), "gras et italique");
        Exiger(run2 is { Gras: true, Italique: true }, "ex2 : gras+italique non effectifs");

        Exemple(
            "[font=Arial][size=14][color=#FF0000]rouge Arial 14[/color][/size][/font] et [highlight=#FFFF00]surligné[/highlight]",
            "[font=Arial][size=14][color=#FF0000]rouge Arial 14[/color][/size][/font] et [highlight=#FFFF00]surligné[/highlight]",
            "ex3 police/taille/couleur");
        Exemple("[size=9999]grand[/size]", "[size=512]grand[/size]", "ex3 clamp haut D4");
        Exemple("[size=0]petit[/size]", "[size=1]petit[/size]", "ex3 clamp bas D4");
        Exemple("[color=red]rouge[/color]", "\\[color=red]rouge\\[/color]", "ex3 hex seulement D3");

        Exemple("[h1]Rapport annuel[/h1]\n\n[h2]Résultats[/h2]\n\nTexte normal.",
            "[h1]Rapport annuel[/h1]\n\n[h2]Résultats[/h2]\n\nTexte normal.", "ex4 titres");

        Exemple(
            "[list][item]pommes[/item][item]poires[/item][/list]\n\n[list=ordered][item]premier[/item][item]deuxième[/item][/list]",
            "[list][item]pommes[/item][item]poires[/item][/list]\n\n[list=ordered][item]premier[/item][item]deuxième[/item][/list]",
            "ex5 listes");

        Exemple("[align=center]Centré[/align]\n\n[quote]Une citation en retrait.[/quote]",
            "[align=center]Centré[/align]\n\n[quote]\nUne citation en retrait.\n[/quote]",
            "ex6 alignement et citation");
        var paragraphes6 = StyAide.Paragraphes(rtb.Document);
        Exiger(paragraphes6.Count > 0 && paragraphes6[0].TextAlignment == TextAlignment.Center,
            "ex6 : paragraphe non centré");

        Exemple(
            "Voir [link=https://example.com]le site[/link], taper [code]dotnet build[/code], H[sub]2[/sub]O et x[sup]2[/sup].",
            "Voir [link=https://example.com]le site[/link], taper [code]dotnet build[/code], H[sub]2[/sub]O et x[sup]2[/sup].",
            "ex7 lien/code/sup/sub");

        ctx.Etape("exemples 8-10 pièges");
        rtb.Text = "";
        await ctx.PomperAsync();
        TxtAide.InsererFin(interne!, "[bold]");
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "\\[bold]",
            $"ex8 : StyledText <{rtb.StyledText}>, attendu <\\[bold]>");
        rtb.StyledText = "\\[bold]";
        await ctx.PomperAsync();
        Exiger(rtb.Text == "[bold]", $"ex8 : Text <{rtb.Text}>, attendu <[bold]> littéral");
        var run8 = StyAide.RunContenant(StyAide.Runs(rtb.Document), "[bold]");
        Exiger(run8 is { Gras: false }, "ex8 : [bold] tapé rendu en gras");

        rtb.Text = "";
        await ctx.PomperAsync();
        TxtAide.InsererFin(interne!, "C:\\Users\\sam\\notes.txt");
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "C:\\\\Users\\\\sam\\\\notes.txt",
            $"ex9 : StyledText <{rtb.StyledText}>, attendu le chemin doublé");
        rtb.StyledText = rtb.StyledText;
        await ctx.PomperAsync();
        Exiger(rtb.Text == "C:\\Users\\sam\\notes.txt",
            $"ex9 : Text <{rtb.Text}>, attendu le chemin exact");

        StyEtape7Aide.AllerRetourStyled(rtb,
            "[gras]salut[/gras] et [bold]sans fermeture", fautes, "ex10 balise inconnue");
        Exiger(rtb.Text == "[gras]salut[/gras] et sans fermeture",
            $"ex10 : Text <{rtb.Text}> inattendu");
        var run10 = StyAide.RunContenant(StyAide.Runs(rtb.Document), "sans fermeture");
        Exiger(run10 is { Gras: true }, "ex10 : sans fermeture non gras jusqu'à la fin");
        Exemple("[bold][italic]x[/bold]y[/italic]",
            "[bold][italic]x[/italic][/bold]y\\[/italic]", "ex10 balises croisées");

        ctx.Etape("exemples 11-13 conversions et usage réel");
        StyEtape7Aide.AllerRetourMarkdown(rtb,
            "# Titre\n\nDu **gras**, de l'*italique* et un [lien](https://example.com).\n\n- pomme\n- poire",
            fautes, "ex11 Markdown vers Styled");
        Exiger(rtb.StyledText ==
            "[h1]Titre[/h1]\n\nDu [bold]gras[/bold], de l'[italic]italique[/italic] et un [link=https://example.com]lien[/link].\n\n[list][item]pomme[/item][item]poire[/item][/list]",
            $"ex11 : StyledText <{StyEtape7Aide.Echapper(rtb.StyledText)}> inattendu");

        StyEtape7Aide.AllerRetourStyled(rtb,
            "[font=Arial][size=14][color=#FF0000]rouge[/color][/size][/font] et [underline]souligné[/underline]",
            fautes, "ex12 Styled vers Markdown");
        Exiger(rtb.MarkdownText == "rouge et souligné",
            $"ex12 : MarkdownText <{rtb.MarkdownText}>, attendu <rouge et souligné> (pertes documentées)");
        Exiger(rtb.StyledText.Contains("[color=#FF0000]"),
            "ex12 : StyledText a perdu la couleur (elle ne se perd qu'en Markdown)");

        // Exemple 13 : sauvegarde JSON et rechargement (usage MesFilms).
        StyEtape7Aide.AllerRetourStyled(rtb,
            "[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]", fautes, "ex13 note");
        string champJson = System.Text.Json.JsonSerializer.Serialize(
            new Dictionary<string, string> { ["note"] = rtb.StyledText });
        var relu = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(champJson);
        RichTextBoxCustom rtb2 = await StyAide.NouveauAsync(ctx);
        rtb2.StyledText = relu!["note"];
        await ctx.PomperAsync();
        Exiger(rtb2.StyledText == "[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]",
            $"ex13 : rechargé <{rtb2.StyledText}>, attendu la note intacte");
        var run13 = StyAide.RunContenant(StyAide.Runs(rtb2.Document), "10 décembre");
        Exiger(run13?.Couleur == "#FF0000", "ex13 : couleur perdue au rechargement");
        Exiger(rtb2.Text == "Vu le 10 décembre", $"ex13 : Text <{rtb2.Text}> inattendu");

        ctx.Etape("exemples 15-17 ajouts du plan");
        // Ex.15 : tableau GFM posé en MarkdownText → vrai tableau
        // à l'écran → Markdown canonique récupéré (alignements
        // inclus) → même document lu en StyledText = texte seul
        // (perte D2 montrée honnêtement).
        string? md15 = StyEtape7Aide.AllerRetourMarkdown(rtb,
            "| Fruit | Quantité |\n| :--- | ---: |\n| pommes | 3 |\n| poires | 5 |",
            fautes, "ex15 tableau GFM");
        Exiger(md15 == "| Fruit | Quantité |\n| --- | ---: |\n| pommes | 3 |\n| poires | 5 |",
            $"ex15 : MarkdownText <{StyEtape7Aide.Echapper(md15 ?? "")}>, attendu la forme canonique paddée");
        Table? table15 = StyAide.PremierTableau(rtb.Document);
        Exiger(table15 != null && StyAide.NombreCellules(table15) == 6,
            "ex15 : vrai tableau absent ou cellules ≠ 6");
        if (table15 != null)
        {
            TableRowGroup? groupe15 = table15.RowGroups.FirstOrDefault();
            Paragraph? droite15 = groupe15?.Rows[1].Cells[1].Blocks.OfType<Paragraph>().FirstOrDefault();
            Exiger(droite15?.TextAlignment == TextAlignment.Right,
                $"ex15 : colonne Quantité alignée {droite15?.TextAlignment}, attendu Right");
        }
        Exiger(rtb.StyledText == "Fruit Quantité\npommes 3\npoires 5",
            $"ex15 : StyledText <{StyEtape7Aide.Echapper(rtb.StyledText)}>, attendu la dégradation D2 en texte seul");

        Exemple("[codeblock]\nvar s = \"\\[/codeblock]\";\n[/codeblock]",
            "[codeblock]\nvar s = \"\\[/codeblock]\";\n[/codeblock]", "ex16 codeblock");
        Exiger(rtb.Text.Contains("[/codeblock]"),
            $"ex16 : [/codeblock] tapé absent de Text <{rtb.Text}>");

        Exemple("[quote]\nCité.\n\nDeuxième paragraphe.\n[/quote]\n\n[list][item]a[list][item]a1[/item][/list][/item][item]b[/item][/list]\n\n[hr]",
            "[quote]\nCité.\n\nDeuxième paragraphe.\n[/quote]\n\n[list][item]a[list][item]a1[/item][/list][/item][item]b[/item][/list]\n\n[hr]",
            "ex17 citation, sous-liste, règle");
        Exiger(rtb.Document?.Blocks.OfType<Section>().Any() == true,
            "ex17 : Section de citation absente");
        Exiger(rtb.Document?.Blocks.OfType<BlockUIContainer>().Any() == true,
            "ex17 : règle horizontale absente");

        ctx.Journal("STY-24 : exemples 1-13 + ajouts 15-17 exercés (ex14 = liste de vitrine, couverte par les autres)");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes.Take(8)));
    }
}

// =====================================================================
// STY-25 — Interactions avec l'existant
// =====================================================================

public sealed class StyInteractions : ScenarioBase
{
    public override string Id => "STY-25";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "Interactions : recherche en tableau, compteurs mixtes, zoom, aperçu, collage";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Recherche dans les cellules d'un tableau stylé (mêmes comptes que le " +
        "texte équivalent), compteurs sur document mixte (titre+liste+citation+" +
        "tableau) égaux au compte indépendant sur Text (WordCount sur les mots, " +
        "CharacterCount = longueur UTF-16 de Text, patron STY-07), zoom extrême " +
        "sans effet sur les trois vues, bascule aperçu Markdown aller-retour " +
        "vues intactes, collage XAML hostile refusé dans un document stylé " +
        "(AllowXamlPaste=false) et collage texte « [bold]x[/bold] » resté " +
        "littéral puis échappé à la relecture StyledText.";

    // Plafond : collages presse-papiers + bascules aperçu ; coût
    // dominant = rendus d'aperçu et collages ; 6 000 ms avec
    // marge.
    public override long SeuilLentMs => 6000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        var sauvegarde = SecEAide.SauvegarderPressePapiers();
        try
        {
            var (rtb, interne) = await SecEAide.CreerAsync(ctx, "base");

            ctx.Etape("recherche en tableau");
            StyEtape7Aide.AllerRetourMarkdown(rtb,
                "| fruit | note |\n| --- | --- |\n| chat | le chat dort |\n| chien | chat chat |",
                fautes, "tableau recherche");
            int occurrences = CompterOccurrences(ctx, rtb, "chat");
            Exiger(occurrences == 4,
                $"recherche tableau : {occurrences} occurrences, attendu 4 (cellules incluses)");
            Exiger(rtb.FindPrevious() && TxtAide.TexteSelection(rtb) == "chat",
                "recherche tableau : FindPrevious échoue");

            ctx.Etape("compteurs document mixte");
            StyEtape7Aide.AllerRetourMarkdown(rtb,
                "# Titre deux mots\n\n- un\n- deux trois\n\n> citation quatre\n\n| a b | c |\n| --- | --- |\n| d | e f |",
                fautes, "document mixte");
            int motsAttendus = StyEtape7Aide.Mots(rtb.Text).Length;
            Exiger(rtb.WordCount == motsAttendus,
                $"compteurs : WordCount {rtb.WordCount}, attendu {motsAttendus} (compte sur Text)");
            Exiger(rtb.CharacterCount == rtb.Text.Length,
                $"compteurs : CharacterCount {rtb.CharacterCount}, attendu {rtb.Text.Length} (longueur UTF-16 de Text)");
            string styledMixte = rtb.StyledText;
            string mdMixte = rtb.MarkdownText;
            rtb.StyledText = styledMixte;
            await ctx.PomperAsync();
            Exiger(rtb.WordCount == motsAttendus && rtb.CharacterCount == rtb.Text.Length,
                $"compteurs : après repose Styled {rtb.WordCount}/{rtb.CharacterCount}, attendu {motsAttendus}/{rtb.Text.Length}");

            ctx.Etape("zoom extrême");
            rtb.Zoom = 3.0;
            await ctx.PomperAsync();
            Exiger(rtb.StyledText == styledMixte && rtb.MarkdownText == mdMixte,
                "zoom 3.0 : une vue a changé");
            rtb.Zoom = 0.5;
            await ctx.PomperAsync();
            Exiger(rtb.StyledText == styledMixte && rtb.MarkdownText == mdMixte,
                "zoom 0.5 : une vue a changé");
            rtb.Zoom = 1.0;
            await ctx.PomperAsync();

            ctx.Etape("aperçu aller-retour");
            rtb.MarkdownPreview = true;
            await ctx.PomperAsync();
            Exiger(StyAide.PremierTableau(TxtAide.BoiteApercu(rtb)?.Document) != null,
                "aperçu : tableau du document mixte non rendu");
            rtb.MarkdownPreview = false;
            await ctx.PomperAsync();
            Exiger(rtb.StyledText == styledMixte && rtb.MarkdownText == mdMixte,
                "aperçu : vues modifiées après bascule aller-retour");

            ctx.Etape("collage XAML refusé dans du stylé");
            StyEtape7Aide.AllerRetourStyled(rtb, "[bold]protégé[/bold]", fautes, "base collage");
            Exiger(!rtb.AllowXamlPaste, "AllowXamlPaste devrait être faux par défaut");
            var xaml = new DataObject();
            xaml.SetData(DataFormats.Xaml, SecEAide.XamlHostile);
            xaml.SetData(DataFormats.UnicodeText, "TEXTE-SUR-STY25");
            await SecEAide.PoserPressePapiersAsync(ctx, xaml);
            interne.CaretPosition = interne.Document.ContentEnd;
            interne.Paste();
            await ctx.PomperAsync();
            Exiger(!rtb.Text.Contains("XAML-SECRET"),
                $"collage XAML : marqueur présent dans Text <{rtb.Text}>");
            Exiger(rtb.Text.Contains("protégé"),
                $"collage XAML : contenu stylé d'origine perdu <{rtb.Text}>");
            Exiger(rtb.StyledText.Contains("[bold]protégé[/bold]"),
                $"collage XAML : StyledText <{rtb.StyledText}> sans le gras d'origine");

            ctx.Etape("collage texte balisé littéral");
            rtb.Text = "";
            await ctx.PomperAsync();
            var texte = new DataObject();
            texte.SetData(DataFormats.UnicodeText, "[bold]x[/bold]");
            await SecEAide.PoserPressePapiersAsync(ctx, texte);
            interne.CaretPosition = interne.Document.ContentEnd;
            interne.Paste();
            await ctx.PomperAsync();
            Exiger(rtb.Text == "[bold]x[/bold]",
                $"collage texte : Text <{rtb.Text}>, attendu le texte collé littéral");
            Exiger(rtb.StyledText == "\\[bold]x\\[/bold]",
                $"collage texte : StyledText <{rtb.StyledText}>, attendu les balises échappées");
            var runColle = StyAide.RunContenant(StyAide.Runs(rtb.Document), "x");
            Exiger(runColle is { Gras: false }, "collage texte : le texte collé a été interprété en gras");
        }
        finally
        {
            SecEAide.RestaurerPressePapiers(sauvegarde);
        }
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes.Take(8)));
    }

    private static int CompterOccurrences(ContexteScenario ctx, RichTextBoxCustom rtb, string recherche)
    {
        rtb.SearchText = recherche;
        var decalages = new HashSet<int>();

        // Piège discriminant journal-seul (push 241, STY-25) :
        // aux journaux 273/274/275, la recherche en tableau
        // compte 1 occurrence distincte au lieu de 4, et le
        // correctif du push 240 (symboles de structure de
        // tableau rendus "" dans MarqueurSymbole + garde
        // CompareTo du cache PointerVersIndex) n'a pas
        // changé le compte. Branches pré-enregistrées :
        // B1 (mesure harnais) : offsets symboles et cellules
        //   avancent sur 4 occurrences distinctes,
        //   Selection.Text = recherche à chaque fois, mais
        //   DecalageSelection (longueur du TextRange
        //   ContentStart → Selection.Start) se répète : la
        //   normalisation TextRange sur tableau fausse la
        //   mesure ; correction sincère du harnais (compter
        //   par offset symboles), librairie intacte.
        // B2 (FindNext librairie) : les offsets symboles
        //   répètent la même occurrence : mécanisme dans
        //   OccurrenceReconnue / IndexDepuisPointer /
        //   PointerVersIndex sur structure tableau.
        // B3 (bornes librairie) : Selection.Text !=
        //   recherche dès l'itération 2 : bornes
        //   PointerVersIndex / SelectionnerOccurrence en
        //   tableau.
        // B4 (document/carte) : le compte de recherche dans
        //   le texte du document entier != 4 : construction
        //   du document tableau ou marche de carte.
        // Journal-seul : verdict, assertions et logique de
        // comptage inchangés ; temps du piège exclu.
        var chronoPiegeSty25 = System.Diagnostics.Stopwatch.StartNew();
        RichTextBox? internePiege = TxtAide.BoiteInterne(rtb);
        TextPointer? debutPrecedent = null;
        try
        {
            ctx.Journal("PIEGE-STY25 seuils pré-enregistrés : B1 offsets symboles+cellules avancent sur 4 occurrences et Selection.Text=recherche mais DecalageSelection se répète -> mesure harnais faussée par normalisation TextRange, correction sincère par offset symboles ; B2 offsets symboles répètent la même occurrence -> FindNext librairie ; B3 Selection.Text!=recherche dès i=2 -> bornes librairie ; B4 compte document entier != 4 -> document/carte ; journal-seul, temps exclu");
            if (internePiege?.Document != null)
            {
                string texteEntier = new TextRange(
                    internePiege.Document.ContentStart,
                    internePiege.Document.ContentEnd).Text;
                int compteEntier = 0;
                for (int pos = texteEntier.IndexOf(recherche, StringComparison.OrdinalIgnoreCase);
                     pos >= 0;
                     pos = texteEntier.IndexOf(recherche, pos + 1, StringComparison.OrdinalIgnoreCase))
                    compteEntier++;
                ctx.Journal($"PIEGE-STY25 document entier : longueur={texteEntier.Length} occurrences « {recherche} »={compteEntier} texte=<{texteEntier.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t")}>");
            }
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-STY25 échec du piège (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }

        for (int i = 0; i < 8; i++)
        {
            bool trouve = rtb.FindNext();
            string texteSelection = TxtAide.TexteSelection(rtb);
            int decalage = TxtAide.DecalageSelection(rtb);
            try
            {
                if (internePiege?.Document != null)
                {
                    TextPointer debut = internePiege.Selection.Start;
                    TextPointer fin = internePiege.Selection.End;
                    int offsetSymboles = internePiege.Document.ContentStart.GetOffsetToPosition(debut);
                    int offsetSymbolesFin = internePiege.Document.ContentStart.GetOffsetToPosition(fin);
                    string comparePrecedent = debutPrecedent == null
                        ? "n/a"
                        : debut.CompareTo(debutPrecedent).ToString();
                    (int ligne, int colonne) = CelluleDe(debut);
                    ctx.Journal($"PIEGE-STY25 i={i} FindNext={trouve} Selection.Text=<{texteSelection.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t")}> DecalageSelection={decalage} offsetSymboles={offsetSymboles} offsetSymbolesFin={offsetSymbolesFin} cellule=(ligne {ligne}, colonne {colonne}) CompareToPrecedent={comparePrecedent} selectionVide={internePiege.Selection.IsEmpty}");
                    debutPrecedent = debut;
                }
            }
            catch (Exception ex)
            {
                ctx.Journal($"PIEGE-STY25 échec du piège à i={i} (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
            }
            if (!trouve) break;
            if (texteSelection != recherche) break;
            if (!decalages.Add(decalage)) break;
        }
        chronoPiegeSty25.Stop();
        ctx.ExclureTempsJournalSeul(chronoPiegeSty25.ElapsedMilliseconds, "piège STY-25 discriminant recherche tableau (push 241)");
        ctx.Journal($"recherche « {recherche} » : {decalages.Count} occurrences distinctes");
        return decalages.Count;
    }

    // Cellule (ligne, colonne) contenant un pointeur, par
    // remontée des ancêtres TableCell/TableRow (piège
    // STY-25, journal-seul) ; (-1, -1) hors tableau.
    private static (int Ligne, int Colonne) CelluleDe(TextPointer pointeur)
    {
        DependencyObject? courant = pointeur.Parent;
        TableCell? cellule = null;
        TableRow? rangee = null;
        while (courant != null)
        {
            if (cellule == null && courant is TableCell c) cellule = c;
            if (rangee == null && courant is TableRow r) rangee = r;
            courant = courant is FrameworkContentElement fce
                ? fce.Parent
                : courant is FrameworkElement fe ? fe.Parent : null;
        }
        if (cellule == null || rangee == null) return (-1, -1);
        int colonne = rangee.Cells.IndexOf(cellule);
        int ligne = -1;
        if (rangee.Parent is TableRowGroup groupe)
            ligne = groupe.Rows.IndexOf(rangee);
        return (ligne, colonne);
    }
}

// =====================================================================
// STY-26 — Poses croisées et Undo des trois vues
// =====================================================================

public sealed class StyPosesCroisees : ScenarioBase
{
    public override string Id => "STY-26";
    public override string Groupe => "Texte stylé v60";
    public override string Titre => "Poses croisées : dernière pose gagne, Undo traverse les trois vues";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Poses Text→StyledText→MarkdownText enchaînées : chaque relecture reflète " +
        "la dernière pose ; Undo recule pose par pose à travers les vues, Redo " +
        "avance ; pose canonique identique sans unité Undo ; 50 poses alternées " +
        "rapides, état final = dernière pose ; poses avant template (contrôle " +
        "hors arbre) appliquées dans l'ordre au premier OnApplyTemplate, dernière " +
        "pose gagnante.";

    // Plafond : ~70 poses et une dizaine d'Undo/Redo courts ; coût
    // dominant = reconstructions du document ; 4 000 ms avec
    // marge.
    public override long SeuilLentMs => 4000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        RichTextBoxCustom rtb = await StyAide.NouveauAsync(ctx);
        RichTextBox? interne = TxtAide.BoiteInterne(rtb);
        Exiger(interne != null, "boîte interne introuvable");

        ctx.Etape("chaîne de poses");
        rtb.Text = "alpha";
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "alpha" && rtb.MarkdownText == "alpha",
            $"pose Text : vues <{rtb.StyledText}>/<{rtb.MarkdownText}>");
        rtb.StyledText = "[bold]bravo[/bold]";
        await ctx.PomperAsync();
        Exiger(rtb.Text == "bravo" && rtb.MarkdownText == "**bravo**",
            $"pose Styled : Text <{rtb.Text}> Md <{rtb.MarkdownText}>");
        rtb.MarkdownText = "# charlie";
        await ctx.PomperAsync();
        Exiger(rtb.Text == "charlie" && rtb.StyledText == "[h1]charlie[/h1]",
            $"pose Md : Text <{rtb.Text}> Styled <{rtb.StyledText}>");

        ctx.Etape("undo à travers les vues");
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "[bold]bravo[/bold]",
            $"Undo 1 : Styled <{rtb.StyledText}>, attendu bravo (pose Md défaite)");
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.Text == "alpha" && rtb.StyledText == "alpha",
            $"Undo 2 : Text <{rtb.Text}>, attendu alpha (pose Styled défaite)");
        rtb.Redo();
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "[bold]bravo[/bold]",
            $"Redo 1 : Styled <{rtb.StyledText}>, attendu bravo");
        rtb.Redo();
        await ctx.PomperAsync();
        Exiger(rtb.MarkdownText == "# charlie",
            $"Redo 2 : Md <{rtb.MarkdownText}>, attendu charlie");

        ctx.Etape("pose identique sans unité");
        rtb.MarkdownText = "# charlie";
        await ctx.PomperAsync();
        rtb.Undo();
        await ctx.PomperAsync();
        Exiger(rtb.StyledText == "[bold]bravo[/bold]",
            $"pose identique : Undo ramène <{rtb.StyledText}>, attendu bravo (aucune unité fantôme)");
        rtb.Redo();
        await ctx.PomperAsync();

        ctx.Etape("poses alternées rapides");
        for (int i = 0; i < 50; i++)
        {
            if (i % 3 == 0) rtb.Text = $"t{i}";
            else if (i % 3 == 1) rtb.StyledText = $"[italic]s{i}[/italic]";
            else rtb.MarkdownText = $"**m{i}**";
        }
        await ctx.PomperAsync();
        // i=49 : 49 % 3 == 1 -> Styled [italic]s49[/italic].
        Exiger(rtb.StyledText == "[italic]s49[/italic]" && rtb.Text == "s49"
            && rtb.MarkdownText == "*s49*",
            $"poses rapides : état final Styled <{rtb.StyledText}> Text <{rtb.Text}> Md <{rtb.MarkdownText}>");

        ctx.Etape("poses avant template");
        var horsArbre = new RichTextBoxCustom { Width = 600, Height = 300 };
        horsArbre.StyledText = "[bold]premier[/bold]";
        horsArbre.MarkdownText = "# deuxième";
        horsArbre.Text = "troisième";
        ctx.Zone.Children.Add(horsArbre);
        await ctx.PomperAsync();
        Exiger(horsArbre.Text == "troisième" && horsArbre.StyledText == "troisième",
            $"avant template : Text <{horsArbre.Text}> Styled <{horsArbre.StyledText}>, attendu la dernière pose");
        var horsArbre2 = new RichTextBoxCustom { Width = 600, Height = 300 };
        horsArbre2.Text = "premier";
        horsArbre2.StyledText = "[italic]deuxième[/italic]";
        ctx.Zone.Children.Add(horsArbre2);
        await ctx.PomperAsync();
        Exiger(horsArbre2.StyledText == "[italic]deuxième[/italic]",
            $"avant template 2 : Styled <{horsArbre2.StyledText}>, attendu la pose StyledText");
        Exiger(interne != null, "boîte interne perdue");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes.Take(8)));
    }
}
