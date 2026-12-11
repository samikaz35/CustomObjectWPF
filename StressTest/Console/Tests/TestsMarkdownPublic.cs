// =====================================================================
// Tests du Markdown PUBLIC (v59, Lot 1B) : MarkdownParser.Parse ->
// modèle de blocs/inlines, via l'extraction MarkdownPublicExtrait.
//
// EXTRACTION REQUISE (à générer par l'intégrateur dans
// Extractions/MarkdownPublic.g.cs, par extraire.py, depuis
// CustomObjectWPF/Model/MarkdownParser.cs + MarkdownOptions.cs) :
// namespace StressConsole.Extractions, aucun type WPF (Uri est System).
// MarkdownParser.cs est déjà pur (modèle + parseur, aucun type WPF) :
// l'extraction est sa copie avec namespace StressConsole.Extractions,
// classe MarkdownParser renommée MarkdownPublicExtrait, et
// MarkdownOptions réduit aux 3 limites ci-dessous.
//
// Types du modèle (miroir exact de CustomObjectWPF.Model) :
//   MarkdownDocument { IReadOnlyList<MarkdownBlock> Blocks; bool Truncated }
//   abstract MarkdownBlock { int SourceStart; int SourceLength }
//   ParagraphBlock : MarkdownBlock { IReadOnlyList<MarkdownInline> Inlines }
//   HeadingBlock : MarkdownBlock { int Level; IReadOnlyList<MarkdownInline> Inlines }
//   QuoteBlock : MarkdownBlock { IReadOnlyList<MarkdownInline> Inlines }
//   RuleBlock : MarkdownBlock { }
//   CodeBlock : MarkdownBlock { IReadOnlyList<string> Lines }
//   ListBlock : MarkdownBlock { bool Ordered; IReadOnlyList<IReadOnlyList<MarkdownInline>> Items }
//   abstract MarkdownInline
//   TextInline : MarkdownInline { string Text }
//   CodeInline : MarkdownInline { string Text }
//   BoldInline : MarkdownInline { IReadOnlyList<MarkdownInline> Inlines }
//   ItalicInline : MarkdownInline { IReadOnlyList<MarkdownInline> Inlines }
//   LinkInline : MarkdownInline { string Text; Uri Uri }
//
// Options minimales (les options d'affichage WPF — pinceaux, polices —
// restent dans la librairie ; la console n'a pas WPF) :
//   MarkdownOptions { int MaxInputLength = 1_000_000; int MaxBlocks = 10_000;
//                     int MaxInlineDepth = 16; int MaxInlines = 100_000 }
//
// Point d'entrée :
//   public static class MarkdownPublicExtrait
//   { public static MarkdownDocument Parse(string? markdown, MarkdownOptions? options = null); }
//
// Sémantique attendue de l'extraction (celle de la librairie) :
//   - réplique Segmenter/AjouterInline de RichTextBoxCustom (genres de
//     blocs, bornes source Substring(SourceStart, SourceLength), C24
//     chiffres ASCII, C25 longueurs finales, schémas http/https/mailto,
//     libellé de lien littéral, marqueurs non fermés littéraux) ;
//   - MaxInputLength <= 0 : illimité ; sinon seul le préfixe est parsé
//     et Truncated = vrai si l'entrée dépassait la limite ;
//   - MaxBlocks <= 0 : illimité ; sinon au plus MaxBlocks blocs (les
//     premiers), Truncated = vrai si des blocs ont été abandonnés ;
//   - MaxInlines <= 0 : illimité ; sinon budget global d'inlines et
//     d'éléments de liste (texte préservé en brut au-delà, éléments
//     de liste excédentaires abandonnés, Truncated = vrai) ;
//   - MaxInlineDepth borné [1, 64] : borne l'imbrication gras/italique
//     (à la profondeur maximale, ** et * restent du texte littéral) ;
//     le code et les liens, qui ne récursent pas, restent reconnus à
//     toute profondeur ;
//   - URL contenant un caractère de contrôle brut (c < 0x20 ou
//     c == 0x7F) : pas de lien (rejet avant Uri.TryCreate, qui les
//     échapperait dans AbsoluteUri en les gardant bruts dans
//     OriginalString) ;
//   - Parse(null) = document vide, Truncated faux ; les options ne sont
//     jamais modifiées par Parse.
// =====================================================================

using System.Text;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Markdown public (parseur) : aller-retour des bornes source, modèle
/// inline imbriqué, liens hostiles, HTML injecté, limites (longueur,
/// blocs, profondeur), Unicode limite, options, null/vide.
/// </summary>
public static class TestsMarkdownPublic
{
    // -----------------------------------------------------------------
    // Aides
    // -----------------------------------------------------------------

    private static MarkdownDocument P(string? md, MarkdownOptions? options = null)
        => MarkdownPublicExtrait.Parse(md, options);

    /// <summary>Texte aplati d'une liste d'inlines (récursif).</summary>
    private static string Plat(IReadOnlyList<MarkdownInline> inlines)
    {
        var sb = new StringBuilder();
        PlatDans(inlines, sb);
        return sb.ToString();
    }

    private static void PlatDans(IReadOnlyList<MarkdownInline> inlines, StringBuilder sb)
    {
        foreach (MarkdownInline inline in inlines)
        {
            switch (inline)
            {
                case TextInline t: sb.Append(t.Text); break;
                case CodeInline c: sb.Append(c.Text); break;
                case LinkInline l: sb.Append(l.Text); break;
                case BoldInline b: PlatDans(b.Inlines, sb); break;
                case ItalicInline i: PlatDans(i.Inlines, sb); break;
                default: throw new TestEchecException($"Type inline inconnu : {inline.GetType().Name}");
            }
        }
    }

    /// <summary>Texte aplati d'un bloc (code = lignes jointes, liste = éléments joints).</summary>
    private static string PlatBloc(MarkdownBlock bloc) => bloc switch
    {
        ParagraphBlock p => Plat(p.Inlines),
        HeadingBlock h => Plat(h.Inlines),
        QuoteBlock q => Plat(q.Inlines),
        CodeBlock c => string.Join("\n", c.Lines),
        ListBlock l => string.Join("\n", l.Items.Select(Plat)),
        RuleBlock => string.Empty,
        _ => throw new TestEchecException($"Type de bloc inconnu : {bloc.GetType().Name}")
    };

    private static IEnumerable<MarkdownInline> TousInlines(IReadOnlyList<MarkdownInline> inlines)
    {
        foreach (MarkdownInline inline in inlines)
        {
            yield return inline;
            if (inline is BoldInline b)
                foreach (MarkdownInline enfant in TousInlines(b.Inlines)) yield return enfant;
            else if (inline is ItalicInline i)
                foreach (MarkdownInline enfant in TousInlines(i.Inlines)) yield return enfant;
        }
    }

    private static List<MarkdownInline> TousInlines(MarkdownDocument doc)
    {
        var tous = new List<MarkdownInline>();
        foreach (MarkdownBlock bloc in doc.Blocks)
        {
            switch (bloc)
            {
                case ParagraphBlock p: tous.AddRange(TousInlines(p.Inlines)); break;
                case HeadingBlock h: tous.AddRange(TousInlines(h.Inlines)); break;
                case QuoteBlock q: tous.AddRange(TousInlines(q.Inlines)); break;
                case ListBlock l:
                    foreach (IReadOnlyList<MarkdownInline> item in l.Items)
                        tous.AddRange(TousInlines(item));
                    break;
            }
        }
        return tous;
    }

    private static int Compter<T>(IReadOnlyList<MarkdownInline> inlines) where T : MarkdownInline
        => TousInlines(inlines).OfType<T>().Count();

    /// <summary>Profondeur d'imbrication (feuille = 1, conteneur = 1 + enfants).</summary>
    private static int Profondeur(IReadOnlyList<MarkdownInline> inlines)
    {
        int max = 0;
        foreach (MarkdownInline inline in inlines)
        {
            int d = inline switch
            {
                BoldInline b => 1 + Profondeur(b.Inlines),
                ItalicInline i => 1 + Profondeur(i.Inlines),
                _ => 1
            };
            if (d > max) max = d;
        }
        return max;
    }

    /// <summary>Inlines du premier bloc, qui doit être un paragraphe unique.</summary>
    private static IReadOnlyList<MarkdownInline> InlinesPara(string md, MarkdownOptions? options = null)
    {
        MarkdownDocument doc = P(md, options);
        Cadre.VerifierEgal(1, doc.Blocks.Count, $"« {md} » : un seul bloc attendu");
        Cadre.Verifier(doc.Blocks[0] is ParagraphBlock,
            $"« {md} » : ParagraphBlock attendu, obtenu {doc.Blocks[0].GetType().Name}");
        return ((ParagraphBlock)doc.Blocks[0]).Inlines;
    }

    /// <summary>
    /// Invariants des bornes source : blocs ordonnés, sans chevauchement,
    /// dans la source, et entre les blocs seulement du blanc.
    /// </summary>
    private static void VerifierBornes(string md, MarkdownDocument doc)
    {
        int pos = 0;
        for (int i = 0; i < doc.Blocks.Count; i++)
        {
            MarkdownBlock bloc = doc.Blocks[i];
            Cadre.Verifier(bloc.SourceStart >= pos && bloc.SourceLength >= 0
                && bloc.SourceStart + bloc.SourceLength <= md.Length,
                $"Bornes du bloc #{i} ({bloc.GetType().Name}@{bloc.SourceStart}+{bloc.SourceLength}) : " +
                $"ordonnées et dans la source (pos={pos}, longueur source={md.Length})");
            string gap = md[pos..bloc.SourceStart];
            Cadre.Verifier(gap.All(char.IsWhiteSpace),
                $"Entre les blocs, seulement du blanc : gap=[{gap.Replace("\n", "\\n").Replace("\r", "\\r")}] avant bloc #{i}");
            pos = bloc.SourceStart + bloc.SourceLength;
        }
        string queue = md[pos..];
        Cadre.Verifier(queue.All(char.IsWhiteSpace),
            $"Après le dernier bloc, seulement du blanc : queue=[{queue.Replace("\n", "\\n").Replace("\r", "\\r")}]");
    }

    private static string Source(MarkdownBlock bloc, string md)
        => md.Substring(bloc.SourceStart, bloc.SourceLength);

    // -----------------------------------------------------------------
    // 1. Aller-retour des bornes source
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_AllerRetourBornes()
    {
        string md = "# Titre\n\nPara *x* et **gras**\n\n- a\n- b\n\n1. un\n2. deux\n\n> cit\n\n```\ncode\n```\n\n---";
        MarkdownDocument doc = P(md);
        Cadre.Verifier(!doc.Truncated, "Document riche court : pas de troncature");
        Cadre.VerifierEgal(
            "HeadingBlock,ParagraphBlock,ListBlock,ListBlock,QuoteBlock,CodeBlock,RuleBlock",
            string.Join(",", doc.Blocks.Select(b => b.GetType().Name)), "Types des 7 blocs");
        string[] sourcesAttendues =
        {
            "# Titre", "Para *x* et **gras**", "- a\n- b", "1. un\n2. deux",
            "> cit", "```\ncode\n```", "---"
        };
        for (int i = 0; i < sourcesAttendues.Length; i++)
        {
            Cadre.Verifier(doc.Blocks[i].SourceLength > 0, $"Bloc #{i} : SourceLength > 0");
            Cadre.VerifierEgal(sourcesAttendues[i], Source(doc.Blocks[i], md),
                $"Source du bloc #{i} = Substring(SourceStart, SourceLength)");
        }
        VerifierBornes(md, doc);
        Cadre.VerifierEgal(1, ((HeadingBlock)doc.Blocks[0]).Level, "Niveau du titre");
        Cadre.VerifierEgal("Para x et gras", PlatBloc(doc.Blocks[1]), "Paragraphe aplati");
        Cadre.VerifierEgal("a\nb", PlatBloc(doc.Blocks[2]), "Liste à puces aplatie");
        Cadre.Verifier(!((ListBlock)doc.Blocks[2]).Ordered, "Première liste : puces");
        Cadre.Verifier(((ListBlock)doc.Blocks[3]).Ordered, "Deuxième liste : numérotée");
        Cadre.VerifierEgal("code", PlatBloc(doc.Blocks[5]), "Bloc code aplati");

        // Paragraphe multi-lignes : la source garde les retours, le texte joint par espace.
        string md2 = "ligne un\nligne deux\n\nAutre";
        MarkdownDocument doc2 = P(md2);
        Cadre.VerifierEgal(2, doc2.Blocks.Count, "Deux paragraphes");
        Cadre.VerifierEgal("ligne un\nligne deux", Source(doc2.Blocks[0], md2), "Source du paragraphe multi-lignes");
        Cadre.VerifierEgal("ligne un ligne deux", PlatBloc(doc2.Blocks[0]), "Lignes jointes par un espace");
        Cadre.VerifierEgal("Autre", Source(doc2.Blocks[1], md2), "Source du 2e paragraphe");

        // CRLF : le \r final de chaque ligne n'est pas dans la source du bloc (C25).
        string md3 = "# Titre\r\n\r\nun\r\ndeux\r\n\r\n- a\r\n- b";
        MarkdownDocument doc3 = P(md3);
        Cadre.VerifierEgal(3, doc3.Blocks.Count, "CRLF : 3 blocs");
        Cadre.VerifierEgal("# Titre", Source(doc3.Blocks[0], md3), "CRLF : source du titre sans \\r");
        Cadre.VerifierEgal("un\r\ndeux", Source(doc3.Blocks[1], md3), "CRLF : source du paragraphe (\\r\\n interne conservé)");
        Cadre.VerifierEgal("un deux", PlatBloc(doc3.Blocks[1]), "CRLF : paragraphe aplati");
        Cadre.VerifierEgal("- a\r\n- b", Source(doc3.Blocks[2], md3), "CRLF : source de la liste");
        VerifierBornes(md3, doc3);

        // C25 : longueurs finales (bloc code non fermé, \r final).
        MarkdownDocument codeNonFerme = P("```\ncode\n");
        Cadre.VerifierEgal(8, codeNonFerme.Blocks[0].SourceLength,
            "Bloc code non fermé \"```\\ncode\\n\" : longueur 8 (sans le \\n final)");
        MarkdownDocument crFinal = P("a\r");
        Cadre.VerifierEgal(1, crFinal.Blocks[0].SourceLength, "\"a\\r\" : longueur 1 (sans le \\r final)");
        Cadre.VerifierEgal("a", PlatBloc(crFinal.Blocks[0]), "\"a\\r\" : texte « a »");
    }

    public static void Test_MarkdownPublic_FuzzBornes()
    {
        foreach (string s in Cadre.FuzzChaines(59, 3000, 160, "*#[]()>`- \nabc123.\r\t"))
        {
            MarkdownDocument doc = P(s);
            Cadre.Verifier(!doc.Truncated, $"Entrée courte fuzz : pas de troncature (s=[{s.Replace("\n", "\\n")}])");
            VerifierBornes(s, doc);
        }
    }

    // -----------------------------------------------------------------
    // Blocs : genres, listes, titres, règles, code
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_BlocsBase()
    {
        // Titres : niveaux 1-3, espace obligatoire, 4 # = paragraphe.
        MarkdownDocument titres = P("# Un\n\n## Deux\n\n### Trois\n\n#### Quatre");
        Cadre.VerifierEgal("HeadingBlock,HeadingBlock,HeadingBlock,ParagraphBlock",
            string.Join(",", titres.Blocks.Select(b => b.GetType().Name)), "Titres 1-3 puis paragraphe");
        Cadre.VerifierEgal(1, ((HeadingBlock)titres.Blocks[0]).Level, "Niveau 1");
        Cadre.VerifierEgal(2, ((HeadingBlock)titres.Blocks[1]).Level, "Niveau 2");
        Cadre.VerifierEgal(3, ((HeadingBlock)titres.Blocks[2]).Level, "Niveau 3");
        Cadre.VerifierEgal("#### Quatre", PlatBloc(titres.Blocks[3]), "4 # : texte littéral");
        Cadre.VerifierEgal("#x", PlatBloc(P("#x").Blocks[0]), "#x sans espace : paragraphe");
        Cadre.Verifier(P("#x").Blocks[0] is ParagraphBlock, "#x : ParagraphBlock");
        Cadre.VerifierEgal("Double", PlatBloc(P("##  Double").Blocks[0]), "## + 2 espaces : texte rogné");
        IReadOnlyList<MarkdownInline> titreGras = ((HeadingBlock)P("# Titre **gras**").Blocks[0]).Inlines;
        Cadre.VerifierEgal(1, Compter<BoldInline>(titreGras), "Titre : gras inline reconnu");

        // Listes : fusion par genre, changement de genre = nouveau bloc.
        MarkdownDocument listes = P("- a\n* b\n1. c\n5. d\n- e");
        Cadre.VerifierEgal(3, listes.Blocks.Count, "Puces, numérotée, puces : 3 blocs");
        Cadre.VerifierEgal(2, ((ListBlock)listes.Blocks[0]).Items.Count, "- et * fusionnent (2 éléments)");
        Cadre.VerifierEgal(2, ((ListBlock)listes.Blocks[1]).Items.Count, "Numéros ignorés (1. puis 5. : 2 éléments)");
        Cadre.Verifier(((ListBlock)listes.Blocks[1]).Ordered, "Liste du milieu numérotée");
        Cadre.VerifierEgal(1, ((ListBlock)listes.Blocks[2]).Items.Count, "Retour aux puces : nouveau bloc");
        Cadre.Verifier(P("0. zéro").Blocks[0] is ListBlock, "0. : marqueur numéroté valide");
        Cadre.Verifier(P("123456789. x").Blocks[0] is ListBlock, "9 chiffres : marqueur valide (C24)");
        Cadre.Verifier(P("1234567890. x").Blocks[0] is ParagraphBlock, "10 chiffres : paragraphe (C24)");
        Cadre.Verifier(P("-1. x").Blocks[0] is ParagraphBlock, "-1. : signe refusé (C24)");
        Cadre.Verifier(P("١. x").Blocks[0] is ParagraphBlock, "Chiffre arabe-indic : paragraphe (ASCII seulement)");
        ListBlock itemRiche = (ListBlock)P("- **gras** et `code`").Blocks[0];
        Cadre.VerifierEgal(1, Compter<BoldInline>(itemRiche.Items[0]), "Élément de liste : gras");
        Cadre.VerifierEgal(1, Compter<CodeInline>(itemRiche.Items[0]), "Élément de liste : code");

        // Citations : un bloc par ligne > (réplique du Segmenter).
        MarkdownDocument citations = P("> a\n> b");
        Cadre.VerifierEgal(2, citations.Blocks.Count, "Deux lignes > : deux QuoteBlock");
        Cadre.Verifier(citations.Blocks.All(b => b is QuoteBlock), "Que des citations");
        IReadOnlyList<MarkdownInline> citationIt = ((QuoteBlock)P("> *it*").Blocks[0]).Inlines;
        Cadre.VerifierEgal(1, Compter<ItalicInline>(citationIt), "Citation : italique inline");

        // Règles : --- *** ___ (3+), -- = paragraphe, - - - = liste (réplique).
        MarkdownDocument regles = P("---\n\n***\n\n___\n\n-----");
        Cadre.VerifierEgal(4, regles.Blocks.Count, "4 règles");
        Cadre.Verifier(regles.Blocks.All(b => b is RuleBlock), "Que des RuleBlock");
        Cadre.Verifier(P("--").Blocks[0] is ParagraphBlock, "-- : paragraphe (moins de 3)");
        MarkdownDocument tirets = P("- - -");
        Cadre.Verifier(tirets.Blocks[0] is ListBlock, "- - - : liste (la règle exige un seul caractère répété)");
        Cadre.VerifierEgal("- -", PlatBloc(tirets.Blocks[0]), "- - - : élément « - - »");

        // Code clôturé : littéral, langue ignorée, non fermé accepté.
        CodeBlock code = (CodeBlock)P("```csharp\nvar x = 1;\n```").Blocks[0];
        Cadre.VerifierEgal("var x = 1;", string.Join("|", code.Lines), "Clôture avec langue : ligne de code");
        CodeBlock codeBrut = (CodeBlock)P("```\n**brut** [x](https://exemple.com)\n```").Blocks[0];
        Cadre.VerifierEgal("**brut** [x](https://exemple.com)", codeBrut.Lines[0],
            "Bloc code : aucun formatage inline dedans");
        CodeBlock codeOuvert = (CodeBlock)P("```\njamais fermé").Blocks[0];
        Cadre.VerifierEgal("jamais fermé", string.Join("|", codeOuvert.Lines), "Clôture non fermée : bloc quand même");

        // Paragraphes : lignes rognées et jointes, inline à cheval sur la jointure.
        Cadre.VerifierEgal("espacé lignes", PlatBloc(P("  espacé  \n  lignes  ").Blocks[0]),
            "Lignes de paragraphe rognées puis jointes");
        IReadOnlyList<MarkdownInline> aCheval = InlinesPara("**gras\nsuite**");
        Cadre.VerifierEgal(1, Compter<BoldInline>(aCheval), "Gras à cheval sur deux lignes jointes");
        Cadre.VerifierEgal("gras suite", Plat(aCheval), "Gras joint aplati");
    }

    // -----------------------------------------------------------------
    // 2. Modèle inline
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_InlineImbrication()
    {
        // **a *b* c** : Bold[Text, Italic[Text], Text].
        IReadOnlyList<MarkdownInline> inlines = InlinesPara("**a *b* c**");
        Cadre.VerifierEgal(1, inlines.Count, "**a *b* c** : un seul inline racine");
        Cadre.Verifier(inlines[0] is BoldInline, "**a *b* c** : BoldInline");
        var gras = (BoldInline)inlines[0];
        Cadre.VerifierEgal(3, gras.Inlines.Count, "Bold : 3 enfants");
        Cadre.Verifier(gras.Inlines[0] is TextInline t0 && t0.Text == "a ", "Bold[0] = Text « a »");
        Cadre.Verifier(gras.Inlines[1] is ItalicInline, "Bold[1] = ItalicInline");
        Cadre.VerifierEgal("b", Plat(((ItalicInline)gras.Inlines[1]).Inlines), "Italic = « b »");
        Cadre.Verifier(gras.Inlines[2] is TextInline t2 && t2.Text == " c", "Bold[2] = Text «  c »");
        Cadre.VerifierEgal("a b c", Plat(inlines), "Aplati de **a *b* c**");

        // Code littéral : les marqueurs dedans ne formatent pas.
        IReadOnlyList<MarkdownInline> code = InlinesPara("`**pas gras**`");
        Cadre.VerifierEgal(1, code.Count, "`**pas gras**` : un inline");
        Cadre.Verifier(code[0] is CodeInline ci && ci.Text == "**pas gras**",
            "`**pas gras**` : CodeInline littéral");
        Cadre.VerifierEgal(0, Compter<BoldInline>(code), "Aucun gras dans le code");
        IReadOnlyList<MarkdownInline> codeMixte = InlinesPara("a `*pas italique*` b");
        Cadre.Verifier(codeMixte.Any(x => x is CodeInline c && c.Text == "*pas italique*"),
            "Code inline au milieu du texte");
        Cadre.VerifierEgal(0, Compter<ItalicInline>(codeMixte), "Aucun italique dans le code");

        // Marqueurs non fermés ou vides : littéraux, rien n'est mangé.
        Cadre.VerifierEgal("*abc", Plat(InlinesPara("*abc")), "*abc : littéral");
        Cadre.VerifierEgal(0, Compter<ItalicInline>(InlinesPara("*abc")), "*abc : pas d'italique");
        Cadre.VerifierEgal("**abc", Plat(InlinesPara("**abc")), "**abc : littéral");
        Cadre.VerifierEgal(0, Compter<BoldInline>(InlinesPara("**abc")), "**abc : pas de gras");
        Cadre.VerifierEgal("a **** b", Plat(InlinesPara("a **** b")), "**** : gras vide non reconnu");
        Cadre.VerifierEgal(0, Compter<BoldInline>(InlinesPara("a **** b")), "**** : pas de gras");
        Cadre.Verifier(P("****").Blocks[0] is RuleBlock, "**** seul sur une ligne : règle (réplique du Segmenter)");
        Cadre.VerifierEgal("``", Plat(InlinesPara("``")), "`` : code vide non reconnu");
        Cadre.VerifierEgal(0, Compter<CodeInline>(InlinesPara("``")), "`` : pas de code");
        Cadre.VerifierEgal("a ** b", Plat(InlinesPara("a ** b")), "a ** b : littéral");

        // ***a*** : le scanner trouve le premier ** fermant (réplique) :
        // Bold[« *a »] puis « * » littéral, aucun italique.
        IReadOnlyList<MarkdownInline> triple = InlinesPara("***a***");
        Cadre.VerifierEgal(1, Compter<BoldInline>(triple), "***a*** : un gras");
        Cadre.VerifierEgal(0, Compter<ItalicInline>(triple), "***a*** : pas d'italique");
        Cadre.VerifierEgal("*a*", Plat(triple), "***a*** aplati = « *a* »");

        // Gras/italique/code/lien imbriqués dans les conteneurs.
        IReadOnlyList<MarkdownInline> grasCode = InlinesPara("**a `c` b**");
        Cadre.VerifierEgal(1, Compter<CodeInline>(grasCode), "Code dans le gras");
        IReadOnlyList<MarkdownInline> grasLien = InlinesPara("**[x](https://exemple.com)**");
        Cadre.Verifier(grasLien[0] is BoldInline, "Lien dans le gras : racine Bold");
        Cadre.VerifierEgal(1, Compter<LinkInline>(grasLien), "Lien dans le gras");
        IReadOnlyList<MarkdownInline> itLien = InlinesPara("*[x](https://exemple.com)*");
        Cadre.Verifier(itLien[0] is ItalicInline, "Lien dans l'italique : racine Italic");
        Cadre.VerifierEgal(1, Compter<LinkInline>(itLien), "Lien dans l'italique");

        // Libellé de lien littéral : pas de re-parse inline dedans.
        IReadOnlyList<MarkdownInline> libelle = InlinesPara("[**x**](https://exemple.com)");
        LinkInline lien = TousInlines(libelle).OfType<LinkInline>().Single();
        Cadre.VerifierEgal("**x**", lien.Text, "Libellé [**x**] : littéral, pas de gras dedans");

        // Pas d'échappement (réplique) : \* ne protège pas l'italique.
        IReadOnlyList<MarkdownInline> echappe = InlinesPara("\\*pas italique\\*");
        Cadre.VerifierEgal(1, Compter<ItalicInline>(echappe), "\\*...\\* : italique quand même (pas d'échappement)");
        Cadre.VerifierEgal("\\pas italique\\", Plat(echappe), "\\*...\\* aplati");

        // Texte simple : que du TextInline, concaténation = source.
        IReadOnlyList<MarkdownInline> simple = InlinesPara("texte simple sans marqueur");
        Cadre.Verifier(simple.All(x => x is TextInline), "Texte simple : que des TextInline");
        Cadre.VerifierEgal("texte simple sans marqueur", Plat(simple), "Texte simple aplati = source");
    }

    // -----------------------------------------------------------------
    // 3. Liens hostiles
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_LiensHostiles()
    {
        void AucunLien(string md, string quoi)
        {
            IReadOnlyList<MarkdownInline> inlines = InlinesPara(md);
            Cadre.VerifierEgal(0, Compter<LinkInline>(inlines), $"{quoi} : aucun LinkInline");
            Cadre.VerifierEgal(md, Plat(inlines), $"{quoi} : texte source préservé tel quel");
        }

        // Schémas refusés : jamais un lien cliquable, texte littéral.
        AucunLien("[x](javascript:alert(1))", "javascript:");
        AucunLien("[x](JaVaScRiPt:alert(1))", "JaVaScRiPt: (casse)");
        AucunLien("[x](java\tscript:alert(1))", "java<TAB>script: (contrebande par tabulation)");
        AucunLien("[x]( javascript:alert(1))", "espace avant javascript:");
        AucunLien("[x](file:///etc/passwd)", "file:");
        AucunLien("[x](data:text/html;base64,SGVsbG8=)", "data:");
        AucunLien("[x](ftp://exemple.com/x)", "ftp:");
        AucunLien("[x](/page)", "relatif /page");
        AucunLien("[x](notes.md)", "relatif notes.md");
        AucunLien("[x](//exemple.com)", "protocole-relatif //");
        // Contrôles bruts dans l'URL : refusés. Uri.TryCreate les
        // échapperait en %XX dans AbsoluteUri mais les garde bruts
        // dans OriginalString (différentiels de parseurs, injection
        // de journaux) : un parseur public durci les rejette avant
        // TryCreate (c < 0x20 ou c == 0x7F).
        AucunLien("[x](https://exemple.com/\u0001)", "contrôle U+0001 dans l'URL");
        AucunLien("[x](https://exemple.com/\u007F)", "contrôle U+007F dans l'URL");
        AucunLien("[x](https://exemple.com/a\u0000b)", "NUL dans l'URL");
        AucunLien("[x](https://exemple.com/a\tb)", "tabulation dans l'URL");

        // Formes malformées : littérales aussi.
        AucunLien("[](https://exemple.com)", "libellé vide");
        AucunLien("[x]()", "URL vide");
        AucunLien("[x](https://exemple.com", "parenthèse non fermée");
        AucunLien("[a [b]](https://exemple.com)", "crochets imbriqués");
        AucunLien("[x] (https://exemple.com)", "espace entre ] et (");

        // Schémas autorisés : http, https, mailto seulement.
        LinkInline https = TousInlines(InlinesPara("[x](https://exemple.com)")).OfType<LinkInline>().Single();
        Cadre.VerifierEgal("x", https.Text, "Lien https : libellé");
        Cadre.Verifier(https.Uri.IsAbsoluteUri, "Lien https : Uri absolue");
        Cadre.VerifierEgal("https://exemple.com/", https.Uri.AbsoluteUri, "Lien https : AbsoluteUri");
        LinkInline http = TousInlines(InlinesPara("[x](http://exemple.com/a?b=1#c)")).OfType<LinkInline>().Single();
        Cadre.VerifierEgal("http", http.Uri.Scheme, "Lien http : schéma");
        LinkInline mail = TousInlines(InlinesPara("[courriel](mailto:a@b.ca)")).OfType<LinkInline>().Single();
        Cadre.VerifierEgal("mailto", mail.Uri.Scheme, "Lien mailto : schéma");
        LinkInline majuscules = TousInlines(InlinesPara("[x](HTTPS://EXEMPLE.COM)")).OfType<LinkInline>().Single();
        Cadre.VerifierEgal("https", majuscules.Uri.Scheme, "HTTPS majuscules : normalisé en https");

        // Espace ou guillemet dans une URL https : soit pas de lien, soit
        // un lien dont l'URI absolue est propre (encodée, sans caractère
        // brut dangereux) — jamais un URI sale cliquable.
        foreach (string mdSale in new[]
        {
            "[x](https://exemple.com/a b)",
            "[x](https://exemple.com/\"onmouseover=\"alert(1))"
        })
        {
            IReadOnlyList<MarkdownInline> inlines = InlinesPara(mdSale);
            foreach (LinkInline lien in TousInlines(inlines).OfType<LinkInline>())
            {
                Cadre.VerifierEgal("https", lien.Uri.Scheme, $"URL sale {mdSale} : schéma https seulement");
                Cadre.Verifier(!lien.Uri.AbsoluteUri.Any(c => char.IsControl(c) || c == ' ' || c == '"' || c == '\t'),
                    $"URL sale {mdSale} : AbsoluteUri propre, obtenu [{lien.Uri.AbsoluteUri}]");
            }
            if (Compter<LinkInline>(inlines) == 0)
                Cadre.VerifierEgal(mdSale, Plat(inlines), $"URL sale {mdSale} refusée : texte préservé");
        }

        // Parenthèse dans l'URL : la première ) ferme (réplique).
        IReadOnlyList<MarkdownInline> paren = InlinesPara("[x](https://exemple.com/a_(b))");
        LinkInline lienParen = TousInlines(paren).OfType<LinkInline>().Single();
        Cadre.Verifier(lienParen.Uri.AbsoluteUri.Contains("a_(b"),
            $"URL avec parenthèse : coupée à la première ), obtenu [{lienParen.Uri.AbsoluteUri}]");
        Cadre.VerifierEgal("x)", Plat(paren), "URL avec parenthèse : « ) » restant littéral");

        // Lien au milieu du texte.
        IReadOnlyList<MarkdownInline> milieu = InlinesPara("avant [lien](https://exemple.com) après");
        Cadre.VerifierEgal("avant lien après", Plat(milieu), "Lien au milieu : aplati");
        Cadre.VerifierEgal(1, Compter<LinkInline>(milieu), "Lien au milieu : un lien");
    }

    // -----------------------------------------------------------------
    // 4. HTML injecté
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_HtmlInjecte()
    {
        IReadOnlyList<MarkdownInline> script = InlinesPara("<script>alert(1)</script>");
        Cadre.Verifier(script.All(x => x is TextInline), "<script> : que du TextInline");
        Cadre.VerifierEgal("<script>alert(1)</script>", Plat(script), "<script> : littéral");

        IReadOnlyList<MarkdownInline> grasHtml = InlinesPara("<b>gras</b>");
        Cadre.Verifier(grasHtml.All(x => x is TextInline), "<b> : que du TextInline");
        Cadre.VerifierEgal(0, Compter<BoldInline>(grasHtml), "<b> : pas un gras Markdown");
        Cadre.VerifierEgal("<b>gras</b>", Plat(grasHtml), "<b> : littéral");

        IReadOnlyList<MarkdownInline> ancre = InlinesPara("<a href=\"https://exemple.com\">x</a>");
        Cadre.VerifierEgal(0, Compter<LinkInline>(ancre), "<a href> : pas un lien Markdown");
        Cadre.VerifierEgal("<a href=\"https://exemple.com\">x</a>", Plat(ancre), "<a href> : littéral");

        // HTML dans un gras Markdown : le gras existe, le HTML reste du texte.
        IReadOnlyList<MarkdownInline> grasHtml2 = InlinesPara("**<b>x</b>**");
        Cadre.VerifierEgal(1, Compter<BoldInline>(grasHtml2), "**<b>x</b>** : gras Markdown");
        Cadre.VerifierEgal("<b>x</b>", Plat(grasHtml2), "**<b>x</b>** : HTML littéral dedans");

        // HTML dans un titre et un bloc code : littéral partout.
        MarkdownDocument doc = P("# <script>x</script>\n\n```\n<script>y</script>\n```");
        Cadre.VerifierEgal("<script>x</script>", PlatBloc(doc.Blocks[0]), "Titre : HTML littéral");
        Cadre.VerifierEgal("<script>y</script>", PlatBloc(doc.Blocks[1]), "Bloc code : HTML littéral");
        Cadre.Verifier(TousInlines(doc).All(x => x is TextInline), "Document HTML : aucun type spécial");
    }

    // -----------------------------------------------------------------
    // 5. Limites : longueur, blocs, imbrication hostile
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_Limites()
    {
        // Entrée de 5M caractères : préfixe parsé, Truncated, sans gel.
        string gros = string.Concat(Enumerable.Repeat("mot ", 1_250_000));
        Cadre.VerifierEgal(5_000_000, gros.Length, "Entrée de test : 5M caractères");
        Cadre.ResultatTimeout r5m = Cadre.ExecuterAvecTimeout(() => P(gros), 15000);
        Cadre.Verifier(r5m.Termine, "5M caractères : le parseur ne termine pas en 15 s (gel)");
        Cadre.Verifier(r5m.Erreur == null, $"5M caractères : exception {r5m.Erreur?.GetType().Name} — {r5m.Erreur?.Message}");
        Cadre.Verifier(r5m.DureeMs < 5000, $"5M caractères : attendu < 5000 ms, obtenu {r5m.DureeMs} ms");
        var doc5m = (MarkdownDocument)r5m.Valeur!;
        Cadre.Verifier(doc5m.Truncated, "5M caractères : Truncated vrai (MaxInputLength défaut 1M)");
        Cadre.VerifierEgal(1, doc5m.Blocks.Count, "5M caractères sur une ligne : 1 paragraphe");
        Cadre.Verifier(doc5m.Blocks[0].SourceStart + doc5m.Blocks[0].SourceLength <= 1_000_000,
            "5M caractères : bornes dans le préfixe de 1M");
        Cadre.Verifier(PlatBloc(doc5m.Blocks[0]).Length > 900_000, "5M caractères : le préfixe est bien parsé");

        // 20 000 paragraphes : MaxBlocks défaut (10 000) respecté.
        string paras = string.Concat(Enumerable.Range(0, 20000).Select(i => $"p{i}\n\n"));
        Cadre.ResultatTimeout rParas = Cadre.ExecuterAvecTimeout(() => P(paras), 15000);
        Cadre.Verifier(rParas.Termine && rParas.Erreur == null,
            $"20000 paragraphes : gel ou exception ({rParas.Erreur?.Message})");
        var docParas = (MarkdownDocument)rParas.Valeur!;
        Cadre.VerifierEgal(10_000, docParas.Blocks.Count, "20000 paragraphes : MaxBlocks = 10000");
        Cadre.Verifier(docParas.Truncated, "20000 paragraphes : Truncated vrai");
        Cadre.VerifierEgal("p0", PlatBloc(docParas.Blocks[0]), "Premier bloc conservé : p0");
        Cadre.VerifierEgal("p9999", PlatBloc(docParas.Blocks[9999]), "Dernier bloc conservé : p9999 (les premiers)");

        // « ** » x 5000 : pas de crash, profondeur bornée, texte présent.
        // (Entouré de texte : seul sur une ligne, ce serait une règle ***.)
        string etoiles = "début " + string.Concat(Enumerable.Repeat("**", 5000)) + " fin";
        Cadre.ResultatTimeout rEtoiles = Cadre.ExecuterAvecTimeout(() => P(etoiles), 15000);
        Cadre.Verifier(rEtoiles.Termine && rEtoiles.Erreur == null,
            $"** x5000 : gel ou exception ({rEtoiles.Erreur?.Message})");
        var docEtoiles = (MarkdownDocument)rEtoiles.Valeur!;
        IReadOnlyList<MarkdownInline> inlinesEtoiles = ((ParagraphBlock)docEtoiles.Blocks[0]).Inlines;
        Cadre.VerifierEgal(etoiles, Plat(inlinesEtoiles), "** x5000 : texte entièrement présent");
        Cadre.VerifierEgal(0, Compter<BoldInline>(inlinesEtoiles), "** x5000 : aucun gras (paires vides)");
        Cadre.Verifier(Profondeur(inlinesEtoiles) <= 16, "** x5000 : profondeur bornée par défaut");

        // Emphases imbriquées massives : 5000 gras contenant un italique.
        string emphases = string.Concat(Enumerable.Repeat("**a *b* c** ", 5000));
        Cadre.ResultatTimeout rEmph = Cadre.ExecuterAvecTimeout(() => P(emphases), 15000);
        Cadre.Verifier(rEmph.Termine && rEmph.Erreur == null && rEmph.DureeMs < 5000,
            $"5000 emphases imbriquées : {rEmph.DureeMs} ms, exception {rEmph.Erreur?.Message}");
        var docEmph = (MarkdownDocument)rEmph.Valeur!;
        IReadOnlyList<MarkdownInline> inlinesEmph = ((ParagraphBlock)docEmph.Blocks[0]).Inlines;
        Cadre.VerifierEgal(5000, Compter<BoldInline>(inlinesEmph), "5000 gras");
        Cadre.VerifierEgal(5000, Compter<ItalicInline>(inlinesEmph), "5000 italiques dans les gras");
        Cadre.Verifier(Profondeur(inlinesEmph) <= 16, "Profondeur bornée (défaut 16)");

        // Crochets ouverts massifs : scan linéaire (C13), texte intact.
        string crochets = new string('[', 200000);
        Cadre.ResultatTimeout rCrochets = Cadre.ExecuterAvecTimeout(() => P(crochets), 15000);
        Cadre.Verifier(rCrochets.Termine && rCrochets.Erreur == null && rCrochets.DureeMs < 5000,
            $"200000 '[' : {rCrochets.DureeMs} ms (attendu < 5000, scan linéaire), exception {rCrochets.Erreur?.Message}");
        var docCrochets = (MarkdownDocument)rCrochets.Valeur!;
        Cadre.VerifierEgal(crochets, PlatBloc(docCrochets.Blocks[0]), "200000 '[' : texte intact");
        Cadre.VerifierEgal(0, Compter<LinkInline>(((ParagraphBlock)docCrochets.Blocks[0]).Inlines),
            "200000 '[' : aucun lien");

        // Étoiles massives et italiques non fermés en chaîne.
        string etoilesSeules = "a " + new string('*', 100000);
        Cadre.VerifierEgal(etoilesSeules, Plat(InlinesPara(etoilesSeules)), "100000 '*' : texte intact");
        Cadre.Verifier(P(new string('*', 100000)).Blocks[0] is RuleBlock,
            "100000 '*' seuls sur une ligne : règle (réplique)");
        string italiques = string.Concat(Enumerable.Repeat("*a", 50000));
        Cadre.ResultatTimeout rIt = Cadre.ExecuterAvecTimeout(() => P(italiques), 15000);
        Cadre.Verifier(rIt.Termine && rIt.Erreur == null && rIt.DureeMs < 5000,
            $"*a x50000 : {rIt.DureeMs} ms, exception {rIt.Erreur?.Message}");
        Cadre.Verifier(PlatBloc(((MarkdownDocument)rIt.Valeur!).Blocks[0]).Contains("a"),
            "*a x50000 : texte présent");
    }

    public static void Test_MarkdownPublic_ProfondeurInline()
    {
        // Défaut (16) : gras > italique > code, 3 niveaux, tout parse.
        IReadOnlyList<MarkdownInline> defaut = InlinesPara("**a *b `c` d* e**");
        Cadre.VerifierEgal(1, Compter<BoldInline>(defaut), "Défaut : gras");
        Cadre.VerifierEgal(1, Compter<ItalicInline>(defaut), "Défaut : italique dans le gras");
        Cadre.VerifierEgal(1, Compter<CodeInline>(defaut), "Défaut : code dans l'italique (3e niveau)");
        Cadre.VerifierEgal(3, Profondeur(defaut), "Défaut : profondeur 3");

        // MaxInlineDepth = 2 : gras (niveau 1) et italique dedans
        // (niveau 2) parsent. Le code au 3e niveau d'arbre parse
        // aussi : la limite borne l'imbrication gras/italique (la
        // récursion), le code et les liens ne récursent pas et
        // restent reconnus à toute profondeur (sémantique documentée
        // de MarkdownOptions.MaxInlineDepth).
        var prof2 = new MarkdownOptions { MaxInlineDepth = 2 };
        IReadOnlyList<MarkdownInline> p2 = InlinesPara("**a *b `c` d* e**", prof2);
        Cadre.VerifierEgal(1, Compter<BoldInline>(p2), "Profondeur 2 : gras (niveau 1)");
        Cadre.VerifierEgal(1, Compter<ItalicInline>(p2), "Profondeur 2 : italique (niveau 2)");
        Cadre.VerifierEgal(1, Compter<CodeInline>(p2), "Profondeur 2 : code reconnu (ne récurse pas)");
        Cadre.VerifierEgal("a b c d e", Plat(p2), "Profondeur 2 : aplati sans marqueurs");

        // MaxInlineDepth = 1 : seul le gras parse, l'italique (2e
        // niveau d'emphase) reste littéral ; le code reste reconnu.
        var prof1 = new MarkdownOptions { MaxInlineDepth = 1 };
        IReadOnlyList<MarkdownInline> p1 = InlinesPara("**a *b* c**", prof1);
        Cadre.VerifierEgal(1, Compter<BoldInline>(p1), "Profondeur 1 : gras");
        Cadre.VerifierEgal(0, Compter<ItalicInline>(p1), "Profondeur 1 : italique refusé (2e niveau)");
        Cadre.VerifierEgal("a *b* c", Plat(p1), "Profondeur 1 : « *b* » littéral");
        IReadOnlyList<MarkdownInline> p1Code = InlinesPara("`c` et **g `x`**", prof1);
        Cadre.VerifierEgal(2, Compter<CodeInline>(p1Code), "Profondeur 1 : code reconnu (racine et dans le gras)");
        IReadOnlyList<MarkdownInline> p1Lien = InlinesPara("**[x](https://exemple.com)**", prof1);
        Cadre.VerifierEgal(1, Compter<LinkInline>(p1Lien), "Profondeur 1 : lien dans le gras reconnu");

        // Bornage [1, 64] : 0 se comporte comme 1, 1000 comme 64.
        var prof0 = new MarkdownOptions { MaxInlineDepth = 0 };
        IReadOnlyList<MarkdownInline> p0 = InlinesPara("**a *b* c**", prof0);
        Cadre.VerifierEgal(1, Compter<BoldInline>(p0), "Profondeur 0 bornée à 1 : gras parse");
        Cadre.VerifierEgal(0, Compter<ItalicInline>(p0), "Profondeur 0 bornée à 1 : italique refusé");
        var prof1000 = new MarkdownOptions { MaxInlineDepth = 1000 };
        IReadOnlyList<MarkdownInline> p1000 = InlinesPara("**a *b `c` d* e**", prof1000);
        Cadre.VerifierEgal(1, Compter<CodeInline>(p1000), "Profondeur 1000 bornée à 64 : code parse");
    }

    // -----------------------------------------------------------------
    // 7. Options
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_OptionsLimites()
    {
        // Défauts du contrat.
        var defauts = new MarkdownOptions();
        Cadre.VerifierEgal(1_000_000, defauts.MaxInputLength, "Défaut MaxInputLength");
        Cadre.VerifierEgal(10_000, defauts.MaxBlocks, "Défaut MaxBlocks");
        Cadre.VerifierEgal(16, defauts.MaxInlineDepth, "Défaut MaxInlineDepth");

        // MaxInputLength petit : seuls les blocs du préfixe.
        string md = "# Titre\n\nParagraphe long ici\n\nAutre";
        MarkdownDocument prefixe = P(md, new MarkdownOptions { MaxInputLength = 10 });
        Cadre.Verifier(prefixe.Truncated, "MaxInputLength=10 : Truncated");
        Cadre.VerifierEgal(2, prefixe.Blocks.Count, "MaxInputLength=10 : titre + début du paragraphe");
        Cadre.Verifier(prefixe.Blocks[0] is HeadingBlock, "MaxInputLength=10 : titre conservé");
        Cadre.VerifierEgal("P", PlatBloc(prefixe.Blocks[1]), "MaxInputLength=10 : paragraphe coupé à « P »");
        Cadre.Verifier(prefixe.Blocks.All(b => b.SourceStart + b.SourceLength <= 10),
            "MaxInputLength=10 : bornes dans le préfixe");

        // Ajustement exact : pas de troncature.
        Cadre.Verifier(!P("abc", new MarkdownOptions { MaxInputLength = 3 }).Truncated,
            "MaxInputLength = longueur exacte : pas de troncature");
        MarkdownDocument coupe = P("abc", new MarkdownOptions { MaxInputLength = 2 });
        Cadre.Verifier(coupe.Truncated && PlatBloc(coupe.Blocks[0]) == "ab",
            "MaxInputLength=2 sur « abc » : Truncated et « ab »");

        // MaxBlocks : plafond exact, ajustement exact sans troncature.
        string cinq = string.Concat(Enumerable.Range(0, 5).Select(i => $"p{i}\n\n"));
        MarkdownDocument trois = P(cinq, new MarkdownOptions { MaxBlocks = 3 });
        Cadre.VerifierEgal(3, trois.Blocks.Count, "MaxBlocks=3 : 3 blocs");
        Cadre.Verifier(trois.Truncated, "MaxBlocks=3 : Truncated");
        Cadre.VerifierEgal("p2", PlatBloc(trois.Blocks[2]), "MaxBlocks=3 : les premiers blocs");
        MarkdownDocument cinqExact = P(cinq, new MarkdownOptions { MaxBlocks = 5 });
        Cadre.VerifierEgal(5, cinqExact.Blocks.Count, "MaxBlocks=5 : 5 blocs");
        Cadre.Verifier(!cinqExact.Truncated, "MaxBlocks=5 sur 5 blocs : pas de troncature");

        // Limites <= 0 : illimité.
        string paras = string.Concat(Enumerable.Range(0, 20000).Select(i => $"p{i}\n\n"));
        MarkdownDocument illimite = P(paras, new MarkdownOptions { MaxBlocks = 0 });
        Cadre.VerifierEgal(20000, illimite.Blocks.Count, "MaxBlocks=0 : 20000 blocs (illimité)");
        Cadre.Verifier(!illimite.Truncated, "MaxBlocks=0 : pas de troncature");
        Cadre.VerifierEgal("p19999", PlatBloc(illimite.Blocks[19999]), "MaxBlocks=0 : dernier bloc présent");
        MarkdownDocument negatif = P(cinq, new MarkdownOptions { MaxBlocks = -5, MaxInputLength = -1 });
        Cadre.VerifierEgal(5, negatif.Blocks.Count, "Limites négatives : illimité");
        Cadre.Verifier(!negatif.Truncated, "Limites négatives : pas de troncature");
        string deuxM = new string('a', 2_000_000);
        Cadre.ResultatTimeout r2m = Cadre.ExecuterAvecTimeout(
            () => P(deuxM, new MarkdownOptions { MaxInputLength = 0 }), 15000);
        Cadre.Verifier(r2m.Termine && r2m.Erreur == null && r2m.DureeMs < 5000,
            $"MaxInputLength=0 sur 2M : {r2m.DureeMs} ms, exception {r2m.Erreur?.Message}");
        var doc2m = (MarkdownDocument)r2m.Valeur!;
        Cadre.Verifier(!doc2m.Truncated, "MaxInputLength=0 : pas de troncature sur 2M");
        Cadre.VerifierEgal(2_000_000, PlatBloc(doc2m.Blocks[0]).Length, "MaxInputLength=0 : texte entier parsé");

        // Les options ne sont pas modifiées et sont réutilisables.
        var options = new MarkdownOptions { MaxBlocks = 2, MaxInputLength = 500, MaxInlineDepth = 4 };
        MarkdownDocument premier = P(cinq, options);
        MarkdownDocument second = P(cinq, options);
        Cadre.VerifierEgal(2, premier.Blocks.Count, "Options réutilisées : 1er parse");
        Cadre.VerifierEgal(2, second.Blocks.Count, "Options réutilisées : 2e parse");
        Cadre.Verifier(options.MaxBlocks == 2 && options.MaxInputLength == 500 && options.MaxInlineDepth == 4,
            "Parse ne modifie pas les options");

        // Options null = défauts ; déterminisme.
        string riche = "# T\n\nPara **g** [x](https://exemple.com)\n\n- a\n- b";
        MarkdownDocument d1 = P(riche, null);
        MarkdownDocument d2 = P(riche);
        Cadre.VerifierEgal(string.Join(",", d1.Blocks.Select(b => b.GetType().Name)),
            string.Join(",", d2.Blocks.Select(b => b.GetType().Name)), "options null = défauts (types)");
        Cadre.VerifierEgal(string.Join("|", d1.Blocks.Select(PlatBloc)),
            string.Join("|", d2.Blocks.Select(PlatBloc)), "Déterminisme : même texte aplati");
    }

    // -----------------------------------------------------------------
    // 6. Unicode limite
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_UnicodeLimites()
    {
        // Paires de substitution (emoji) : bornes en unités UTF-16 cohérentes.
        string emoji = "😀 **gras 😀** fin";
        MarkdownDocument docEmoji = P(emoji);
        Cadre.VerifierEgal(emoji.Length, docEmoji.Blocks[0].SourceLength,
            "Emoji : SourceLength = longueur UTF-16 de la source");
        Cadre.VerifierEgal("😀 gras 😀 fin", PlatBloc(docEmoji.Blocks[0]), "Emoji : aplati");
        Cadre.VerifierEgal(1, Compter<BoldInline>(((ParagraphBlock)docEmoji.Blocks[0]).Inlines), "Emoji : gras");

        // RTL et caractères combinants.
        Cadre.VerifierEgal("مرحبا بالعالم", Plat(InlinesPara("مرحبا **بالعالم**")), "RTL : aplati");
        Cadre.VerifierEgal("e\u0301 x", Plat(InlinesPara("e\u0301 **x**")), "Combinants : aplati");

        // NUL dans le texte : pas de crash, caractère préservé.
        Cadre.VerifierEgal("a\u0000b", Plat(InlinesPara("a\u0000b")), "NUL au milieu : préservé");
        MarkdownDocument docNul = P("\u0000");
        Cadre.VerifierEgal(1, docNul.Blocks.Count, "NUL seul : un paragraphe");
        Cadre.VerifierEgal("\u0000", PlatBloc(docNul.Blocks[0]), "NUL seul : texte");

        // Substitution isolée (surrogate orphelin) : pas de crash, texte intact.
        string orphelin = "a\uD800b **c**";
        MarkdownDocument docOrphelin = P(orphelin);
        Cadre.VerifierEgal("a\uD800b c", PlatBloc(docOrphelin.Blocks[0]), "Surrogate orphelin : aplati intact");
        VerifierBornes(orphelin, docOrphelin);

        // \r seuls : aucun crash, bornes cohérentes (le découpage exact
        // des \r isolés suit le Segmenter ; seule la cohérence est exigée).
        foreach (string mdCr in new[] { "a\rb\rc", "# T\r\rpara\rmixte\n\nfin", "\r\r\r", "a\r\rb" })
        {
            MarkdownDocument docCr = P(mdCr);
            VerifierBornes(mdCr, docCr);
        }
        MarkdownDocument docCrTexte = P("a\rb");
        Cadre.Verifier(docCrTexte.Blocks.Count >= 1, "\"a\\rb\" : au moins un bloc");
        string aplatiCr = string.Join("", docCrTexte.Blocks.Select(PlatBloc));
        Cadre.Verifier(aplatiCr.Contains("a") && aplatiCr.Contains("b"), "\"a\\rb\" : a et b présents");

        // Mot géant sans espace.
        string motGeant = new string('a', 100000);
        MarkdownDocument docMot = P(motGeant);
        Cadre.VerifierEgal(1, docMot.Blocks.Count, "Mot de 100000 : un paragraphe");
        Cadre.VerifierEgal(100000, PlatBloc(docMot.Blocks[0]).Length, "Mot de 100000 : longueur intacte");

        // Accents et ponctuation française dans les marqueurs.
        Cadre.VerifierEgal("déjà vu — ça va ?", Plat(InlinesPara("déjà **vu** — ça *va* ?")),
            "Accents : aplati");
    }

    // -----------------------------------------------------------------
    // 8. null / vide / espaces
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_NullVide()
    {
        foreach (string? entree in new string?[] { null, "", "   ", "\n\n\n", " \t \r\n \r \n " })
        {
            MarkdownDocument doc = P(entree);
            Cadre.VerifierEgal(0, doc.Blocks.Count,
                $"Entrée {(entree == null ? "null" : $"[{entree.Replace("\n", "\\n").Replace("\r", "\\r")}]")} : 0 bloc");
            Cadre.Verifier(!doc.Truncated, "Entrée vide/blanche : Truncated faux");
        }

        // Blocs vides mais réels : code sans lignes, citation sans texte.
        MarkdownDocument codeVide = P("```\n```");
        Cadre.VerifierEgal(1, codeVide.Blocks.Count, "```\\n``` : un bloc");
        Cadre.Verifier(codeVide.Blocks[0] is CodeBlock, "```\\n``` : CodeBlock");
        Cadre.VerifierEgal(0, ((CodeBlock)codeVide.Blocks[0]).Lines.Count, "Code vide : 0 ligne");
        MarkdownDocument citationVide = P(">");
        Cadre.Verifier(citationVide.Blocks[0] is QuoteBlock, "> : QuoteBlock");
        Cadre.VerifierEgal("", PlatBloc(citationVide.Blocks[0]), "> : texte vide");
        MarkdownDocument titreVide = P("#");
        Cadre.Verifier(titreVide.Blocks[0] is ParagraphBlock, "# seul : paragraphe (espace obligatoire)");
        Cadre.VerifierEgal("#", PlatBloc(titreVide.Blocks[0]), "# seul : texte « # »");
    }

    // -----------------------------------------------------------------
    // 9. Budget d'inlines et liens durcis (audit v59, équipe A)
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_BudgetInlinesEtLiensDurcis()
    {
        // Crochets imbriqués + URL rejetée : linéaire (avant
        // correctif, le libellé était matérialisé à chaque '[' —
        // 80 000 '[' prenaient ~90 s).
        string crochetsRejetes = new string('[', 100000) + "a](javascript:alert(1))";
        Cadre.ResultatTimeout rCrochets = Cadre.ExecuterAvecTimeout(() => P(crochetsRejetes), 15000);
        Cadre.Verifier(rCrochets.Termine && rCrochets.Erreur == null && rCrochets.DureeMs < 5000,
            $"100000 '[' + URL rejetée : {rCrochets.DureeMs} ms (attendu < 5000, linéaire), exception {rCrochets.Erreur?.Message}");
        Cadre.VerifierEgal(crochetsRejetes, PlatBloc(((MarkdownDocument)rCrochets.Valeur!).Blocks[0]),
            "100000 '[' + URL rejetée : texte intact");

        // Budget d'inlines : 100 000 italiques bornés, texte préservé.
        string italiques = string.Concat(Enumerable.Repeat("*a* ", 100000));
        MarkdownDocument docIt = P(italiques);
        Cadre.Verifier(docIt.Truncated, "Budget inlines : Truncated vrai");
        Cadre.Verifier(TousInlines(docIt).Count() <= 100_000 + 1000,
            $"Budget inlines : inlines bornés (obtenu {TousInlines(docIt).Count()})");
        // Texte préservé : chaque « a » survit ; au-delà du
        // budget, les marqueurs * restent visibles (texte brut,
        // comme à la profondeur maximale d'emphase).
        string platIt = PlatBloc(docIt.Blocks[0]);
        Cadre.VerifierEgal(100000, platIt.Count(c => c == 'a'),
            "Budget inlines : les 100000 « a » sont présents");
        Cadre.Verifier(platIt.Length >= 200000 && platIt.Length <= 400000,
            $"Budget inlines : longueur aplatie entre formaté et brut (obtenu {platIt.Length})");

        // Budget d'inlines : une liste unique ne contourne plus
        // MaxBlocks (250 000 éléments -> bornés par MaxInlines).
        string liste = string.Concat(Enumerable.Repeat("- a\n", 250000));
        MarkdownDocument docListe = P(liste);
        Cadre.VerifierEgal(1, docListe.Blocks.Count, "Liste géante : un seul bloc");
        Cadre.Verifier(((ListBlock)docListe.Blocks[0]).Items.Count <= 100_000,
            $"Liste géante : éléments bornés (obtenu {((ListBlock)docListe.Blocks[0]).Items.Count})");
        Cadre.Verifier(docListe.Truncated, "Liste géante : Truncated vrai");

        // MaxInlines = 0 : illimité, comme les autres limites.
        MarkdownDocument illimite = P(italiques, new MarkdownOptions { MaxInlines = 0 });
        Cadre.Verifier(!illimite.Truncated, "MaxInlines=0 : pas de troncature");
        Cadre.VerifierEgal(299999, TousInlines(illimite).Count(), "MaxInlines=0 : 299999 inlines");

        // mailto « attach » : jamais un lien (pièce jointe locale).
        Cadre.VerifierEgal(0, Compter<LinkInline>(InlinesPara("[x](mailto:a@b.ca?attach=C:\\secret.txt)")),
            "mailto attach : aucun lien");
        Cadre.VerifierEgal(0, Compter<LinkInline>(InlinesPara("[x](mailto:a@b.ca?subject=x&ATTACH=y)")),
            "mailto ATTACH (casse) : aucun lien");
        Cadre.VerifierEgal(1, Compter<LinkInline>(InlinesPara("[x](mailto:a@b.ca?subject=Salut)")),
            "mailto subject : lien conservé");

        // URL trop longue : littérale (borne TryCreate/ShellExecute).
        Cadre.VerifierEgal(0, Compter<LinkInline>(InlinesPara("[x](https://exemple.com/" + new string('a', 9000) + ")")),
            "URL > 8192 : aucun lien");
        Cadre.VerifierEgal(1, Compter<LinkInline>(InlinesPara("[x](https://exemple.com/" + new string('a', 8000) + ")")),
            "URL < 8192 : lien");

        // Coupe MaxInputLength : une paire de substitution UTF-16
        // n'est jamais coupée en deux.
        MarkdownDocument coupeSurr = P("a\U0001F600b", new MarkdownOptions { MaxInputLength = 2 });
        Cadre.VerifierEgal("a", PlatBloc(coupeSurr.Blocks[0]), "Coupe surrogates : « a » sans demi-caractère");
        Cadre.Verifier(coupeSurr.Truncated, "Coupe surrogates : Truncated vrai");
    }
    // -----------------------------------------------------------------
    // Différentiel contre une référence naïve (re-vérification
    // 2026-12-05, MAX-04) : le parseur optimisé (spans,
    // mémoïsation des fermants, chemin rapide sans marqueur)
    // est comparé, bloc par bloc et inline par inline
    // (types, bornes source, textes, URI), à une
    // réimplémentation directe de la spécification documentée
    // dans MarkdownParser.Parse (classification des lignes,
    // première fermeture, marqueur sans fermeture ou à
    // contenu vide littéral, schémas http/https/mailto).
    // Corpus : les charges pathologiques de HORM-14
    // (citations et listes emboîtées, emphases croisées,
    // liens malformés), les crochets massifs, les tableaux
    // (aucun bloc tableau : des paragraphes à pipes
    // littéraux), les cas limites de blocs/liens, et deux
    // fuzz seedés (jetons et caractères). Budget illimité :
    // la référence ne modélise pas MaxInlines (couvert par
    // Test_MarkdownPublic_Limites et BudgetInlinesEtLiensDurcis).
    // -----------------------------------------------------------------

    public static void Test_MarkdownPublic_DifferentielReference()
    {
        int comparaisons = 0;
        void Comparer(string md, int profondeurMax = 16)
        {
            comparaisons++;
            var options = new MarkdownOptions
            {
                MaxInputLength = 0,
                MaxBlocks = 0,
                MaxInlines = 0,
                MaxInlineDepth = profondeurMax
            };
            string reel = SerDoc(P(md, options));
            string reference = RefDoc(md, Math.Clamp(profondeurMax, 1, 64));
            string apercu = md.Length <= 120 ? md : md[..120] + "…";
            Cadre.VerifierEgal(reference, reel,
                $"Différentiel Markdown (profondeur {profondeurMax}) : md=[{apercu.Replace("\n", "\\n").Replace("\r", "\\r")}]");
        }

        // Charges HORM-14 (mêmes formes que le scénario).
        Comparer(string.Concat(Enumerable.Repeat("> ", 500)) + "fond de la citation");
        Comparer(string.Join("\n", Enumerable.Range(0, 200).Select(i => new string(' ', i * 2) + $"- niveau {i}")));
        Comparer(string.Concat(Enumerable.Repeat("*a **b *c** d* ", 200)));
        Comparer(string.Concat(Enumerable.Repeat("[x](javascript:alert(1)) [y](http:// [z]( ", 250)));
        Comparer(string.Concat(Enumerable.Repeat("# Titre\n\n```\ncode <b>gras</b>\n```\n\n", 50)));
        Comparer("> a\n> b\n\n- x\n- y\n\n1. un\n- mixte\n2. deux");

        // Tableaux : pas de bloc tableau dans le modèle, des
        // paragraphes dont les pipes restent littéraux (le
        // séparateur |---|---| n'est pas une règle : il
        // contient des pipes).
        Comparer("| Nom | Valeur |\n| --- | --- |\n| a | **b** |\n| [x](https://exemple.com) | `c` |");
        Comparer("|---|---|---|\n|1|2|3|");
        Comparer("a | b\n--- | ---\n1 | 2");
        Comparer("`a|b` et a \\| b");
        Comparer("| *a* | [b](mailto:x@y.ca) |\n| --- | --- |");

        // Crochets massifs et liens malformés.
        Comparer(new string('[', 5000));
        Comparer(new string(']', 5000));
        Comparer(string.Concat(Enumerable.Repeat("[a](", 1000)));
        Comparer(string.Concat(Enumerable.Repeat("[]()", 500)));
        Comparer("[[[[a](https://exemple.com)");
        Comparer("[a](https://exemple.com/(x))");
        Comparer("[a](https://exemple.com) ](javascript:x)");
        Comparer("[[a]](https://exemple.com)");
        Comparer("[a[b](https://exemple.com)");
        Comparer("[a](https://exemple.com \"titre\")");
        Comparer("[a]( https://exemple.com )");
        Comparer("[a](HTTPS://EXEMPLE.COM/Chemin)");
        Comparer("[a](https://exemple.com/\u0001)");
        Comparer("[a](https://exemple.com/\u007f)");
        Comparer("[a](/page) [b](notes.md) [c](file:///etc/passwd)");
        Comparer("[](https://exemple.com) [a]()");
        Comparer("[**gras**](https://exemple.com) **[a](https://exemple.com)** `[a](https://exemple.com)`");
        Comparer("[a](mailto:x@y.ca?attach=C:\\secret.txt) [b](mailto:x@y.ca?subject=Salut&attach=1) [c](mailto:x@y.ca?subject=Salut)");
        Comparer("[a](https://exemple.com/" + new string('a', 8000) + ")");
        Comparer("[a](https://exemple.com/" + new string('a', 8200) + ")");

        // Emphases croisées, imbriquées, vides, profondeurs.
        foreach (string cas in new[]
        {
            "***a***", "**a*b**", "*a**b*", "****", "** **", "* *", "**a", "a**",
            "*a*b*c*", "**a **b** c**", "`*a*`", "**`x`**", "*`x`*", "a*b", "**a*b*c**"
        })
            Comparer(cas);
        string profond = string.Concat(Enumerable.Repeat("**", 40)) + "a" + string.Concat(Enumerable.Repeat("**", 40));
        Comparer(profond);
        Comparer(profond, 3);
        Comparer(profond, 1);
        Comparer(string.Concat(Enumerable.Repeat("*a **b *c** d* ", 100)), 2);

        // Cas limites de blocs.
        foreach (string cas in new[]
        {
            "#### x", "#x", " # x", "##  double espace", ">> x", ">", "> ", "-a", "*a",
            "1. x\n2. y\n- z\n3. w", "1234567890. x", "01. x", "1 . x", "-1. x",
            "```csharp\ncode\n```", "```\ncode", "  ```\ncode\n  ```", "````\ncode\n````",
            "----", " *** ", "***x", "___", "--", "para\n# titre\nsuite",
            "para\n- item\nsuite", "para\n> cit\nsuite", "\t- x", "  \n\na",
            "# Titre\r\n\r\nun\r\ndeux\r\n\r\n- a\r\n- b", "a\rb", "```\ncode\n```\ntexte",
            "- a\n\n- b", "1. a\n\n2. b", "> a\n\n> b", "para\n\n\n\npara2"
        })
            Comparer(cas);

        // Fuzz jetons : soupe de marqueurs seedée.
        string[] jetons =
        {
            "*", "**", "`", "[", "]", "(", ")", "a", " ", "\n", "# ", "- ", "> ",
            "```", "https://exemple.com", "javascript:x", "|", "---", "1. ", "\r\n", "\t", "b"
        };
        var rnd = new Random(20261205);
        for (int cas = 0; cas < 4000; cas++)
        {
            int nombre = rnd.Next(1, 41);
            var sb = new StringBuilder();
            for (int j = 0; j < nombre; j++) sb.Append(jetons[rnd.Next(jetons.Length)]);
            Comparer(sb.ToString(), cas % 8 == 0 ? 2 : 16);
        }

        // Fuzz caractères (même alphabet que FuzzBornes + pipes).
        foreach (string s in Cadre.FuzzChaines(77, 2000, 160, "*#[]()>`- \nabc123.\r\t|"))
            Comparer(s);

        Cadre.Verifier(comparaisons >= 6000,
            $"Différentiel Markdown : {comparaisons} comparaisons (attendu >= 6000)");
    }

    // Sérialisation du modèle réel (types + bornes + contenu).
    private static string SerDoc(MarkdownDocument doc)
        => string.Join("\u0003", doc.Blocks.Select(SerBloc));

    private static string SerBloc(MarkdownBlock bloc) => bloc switch
    {
        ParagraphBlock p => $"P@{p.SourceStart}+{p.SourceLength}:{SerInlines(p.Inlines)}",
        HeadingBlock h => $"H{h.Level}@{h.SourceStart}+{h.SourceLength}:{SerInlines(h.Inlines)}",
        QuoteBlock q => $"Q@{q.SourceStart}+{q.SourceLength}:{SerInlines(q.Inlines)}",
        RuleBlock r => $"R@{r.SourceStart}+{r.SourceLength}",
        CodeBlock c => $"K@{c.SourceStart}+{c.SourceLength}:{string.Join("\u0001", c.Lines)}",
        ListBlock l => $"L{(l.Ordered ? "o" : "u")}@{l.SourceStart}+{l.SourceLength}:{string.Join("\u0002", l.Items.Select(SerInlines))}",
        _ => throw new TestEchecException($"Type de bloc inconnu : {bloc.GetType().Name}")
    };

    private static string SerInlines(IReadOnlyList<MarkdownInline> inlines)
        => string.Concat(inlines.Select(SerInline));

    private static string SerInline(MarkdownInline inline) => inline switch
    {
        TextInline t => $"T[{t.Text}]",
        CodeInline c => $"C[{c.Text}]",
        BoldInline b => $"B[{SerInlines(b.Inlines)}]",
        ItalicInline i => $"I[{SerInlines(i.Inlines)}]",
        LinkInline l => $"L[{l.Text}|{l.Uri.AbsoluteUri}]",
        _ => throw new TestEchecException($"Type inline inconnu : {inline.GetType().Name}")
    };

    // Référence naïve : segmentation selon la spécification
    // documentée (ordre de classification, Trim, bornes C25).
    private static string RefDoc(string md, int profondeurMax)
    {
        var blocs = new List<string>();
        var debuts = new List<int>();
        var fins = new List<int>();
        int debutLigne = 0;
        for (int i = 0; i <= md.Length; i++)
        {
            if (i == md.Length || md[i] == '\n')
            {
                int longueur = i - debutLigne;
                if (longueur > 0 && md[debutLigne + longueur - 1] == '\r') longueur--;
                debuts.Add(debutLigne);
                fins.Add(debutLigne + longueur);
                debutLigne = i + 1;
            }
        }
        string Ligne(int idx) => md.Substring(debuts[idx], fins[idx] - debuts[idx]);

        var paragraphe = new List<string>();
        int paragraphePremiere = -1, paragrapheDerniere = -1;
        List<string>? liste = null;
        bool listeNumerotee = false;
        int listePremiere = -1, listeDerniere = -1;
        bool dansCode = false;
        var lignesCode = new List<string>();
        int codePremiere = -1;

        void ViderParagraphe()
        {
            if (paragraphe.Count == 0) return;
            blocs.Add($"P@{debuts[paragraphePremiere]}+{fins[paragrapheDerniere] - debuts[paragraphePremiere]}:{RefInlines(string.Join(" ", paragraphe), 0, profondeurMax)}");
            paragraphe.Clear();
            paragraphePremiere = -1;
        }
        void FermerListe()
        {
            if (liste == null) return;
            blocs.Add($"L{(listeNumerotee ? "o" : "u")}@{debuts[listePremiere]}+{fins[listeDerniere] - debuts[listePremiere]}:{string.Join("\u0002", liste.Select(t => RefInlines(t, 0, profondeurMax)))}");
            liste = null;
        }
        void AjouterListe(string texte, bool numerotee, int ligne)
        {
            if (liste == null || listeNumerotee != numerotee)
            {
                FermerListe();
                liste = new List<string>();
                listeNumerotee = numerotee;
                listePremiere = ligne;
            }
            liste.Add(texte);
            listeDerniere = ligne;
        }
        void FermerCode(int derniere)
        {
            int fin = fins[derniere];
            if (fin > debuts[codePremiere] && md[fin - 1] == '\n')
            {
                fin--;
                if (fin > debuts[codePremiere] && md[fin - 1] == '\r') fin--;
            }
            else if (fin > debuts[codePremiere] && md[fin - 1] == '\r')
            {
                fin--;
            }
            blocs.Add($"K@{debuts[codePremiere]}+{fin - debuts[codePremiere]}:{string.Join("\u0001", lignesCode)}");
            lignesCode.Clear();
        }

        for (int index = 0; index < debuts.Count; index++)
        {
            string ligne = Ligne(index);
            if (dansCode)
            {
                if (ligne.TrimStart().StartsWith("```")) { dansCode = false; FermerCode(index); }
                else lignesCode.Add(ligne);
                continue;
            }
            if (ligne.TrimStart().StartsWith("```"))
            {
                ViderParagraphe();
                FermerListe();
                dansCode = true;
                codePremiere = index;
                continue;
            }
            string coupe = ligne.TrimEnd();
            if (coupe.All(char.IsWhiteSpace))
            {
                ViderParagraphe();
                FermerListe();
                continue;
            }
            string sansEspaces = coupe.Trim();
            if (sansEspaces.Length >= 3
                && (sansEspaces.All(c => c == '-') || sansEspaces.All(c => c == '*') || sansEspaces.All(c => c == '_')))
            {
                ViderParagraphe();
                FermerListe();
                blocs.Add($"R@{debuts[index]}+{fins[index] - debuts[index]}");
                continue;
            }
            int niveau = 0;
            while (niveau < coupe.Length && coupe[niveau] == '#') niveau++;
            if (niveau >= 1 && niveau <= 3 && niveau < coupe.Length && coupe[niveau] == ' ')
            {
                ViderParagraphe();
                FermerListe();
                blocs.Add($"H{niveau}@{debuts[index]}+{fins[index] - debuts[index]}:{RefInlines(coupe.Substring(niveau + 1).Trim(), 0, profondeurMax)}");
                continue;
            }
            if (coupe.StartsWith("> ") || coupe == ">")
            {
                ViderParagraphe();
                FermerListe();
                blocs.Add($"Q@{debuts[index]}+{fins[index] - debuts[index]}:{RefInlines(coupe.Length > 2 ? coupe.Substring(2) : string.Empty, 0, profondeurMax)}");
                continue;
            }
            if (coupe.StartsWith("- ") || coupe.StartsWith("* "))
            {
                ViderParagraphe();
                AjouterListe(coupe.Substring(2), false, index);
                continue;
            }
            int point = coupe.IndexOf(". ");
            if (point > 0 && RefNombreAscii(coupe.Substring(0, point)))
            {
                ViderParagraphe();
                AjouterListe(coupe.Substring(point + 2), true, index);
                continue;
            }
            FermerListe();
            if (paragraphe.Count == 0) paragraphePremiere = index;
            paragrapheDerniere = index;
            paragraphe.Add(coupe.Trim());
        }
        ViderParagraphe();
        FermerListe();
        if (dansCode) FermerCode(debuts.Count - 1);
        return string.Join("\u0003", blocs);
    }

    private static bool RefNombreAscii(string texte)
    {
        if (texte.Length == 0 || texte.Length > 9) return false;
        foreach (char c in texte)
            if (c < '0' || c > '9') return false;
        return true;
    }

    // Référence naïve inline : première fermeture après
    // l'ouverture, contenu vide ou sans fermeture littéral,
    // gras avant italique, libellé de lien brut.
    private static string RefInlines(string texte, int profondeur, int profondeurMax)
    {
        var sb = new StringBuilder();
        var tampon = new StringBuilder();
        void Vider()
        {
            if (tampon.Length == 0) return;
            sb.Append("T[").Append(tampon).Append(']');
            tampon.Clear();
        }
        int i = 0;
        while (i < texte.Length)
        {
            char c = texte[i];
            if (c == '`')
            {
                int fin = texte.IndexOf('`', i + 1);
                if (fin > i + 1)
                {
                    Vider();
                    sb.Append("C[").Append(texte, i + 1, fin - (i + 1)).Append(']');
                    i = fin + 1;
                    continue;
                }
                tampon.Append('`');
                i++;
                continue;
            }
            if (c == '*' && i + 1 < texte.Length && texte[i + 1] == '*')
            {
                if (profondeur < profondeurMax)
                {
                    int fin = texte.IndexOf("**", i + 2, StringComparison.Ordinal);
                    if (fin > i + 2)
                    {
                        Vider();
                        sb.Append("B[").Append(RefInlines(texte.Substring(i + 2, fin - (i + 2)), profondeur + 1, profondeurMax)).Append(']');
                        i = fin + 2;
                        continue;
                    }
                }
                tampon.Append("**");
                i += 2;
                continue;
            }
            if (c == '*')
            {
                if (profondeur < profondeurMax)
                {
                    int fin = texte.IndexOf('*', i + 1);
                    if (fin > i + 1)
                    {
                        Vider();
                        sb.Append("I[").Append(RefInlines(texte.Substring(i + 1, fin - (i + 1)), profondeur + 1, profondeurMax)).Append(']');
                        i = fin + 1;
                        continue;
                    }
                }
                tampon.Append('*');
                i++;
                continue;
            }
            if (c == '[')
            {
                int finTexte = texte.IndexOf(']', i + 1);
                if (finTexte > i + 1 && finTexte + 1 < texte.Length && texte[finTexte + 1] == '(')
                {
                    int finUrl = texte.IndexOf(')', finTexte + 2);
                    if (finUrl > finTexte + 2
                        && RefUri(texte.Substring(finTexte + 2, finUrl - (finTexte + 2)), out Uri? uri)
                        && uri != null)
                    {
                        Vider();
                        sb.Append("L[").Append(texte, i + 1, finTexte - (i + 1)).Append('|').Append(uri.AbsoluteUri).Append(']');
                        i = finUrl + 1;
                        continue;
                    }
                }
                tampon.Append('[');
                i++;
                continue;
            }
            tampon.Append(c);
            i++;
        }
        Vider();
        return sb.ToString();
    }

    private static bool RefUri(string urlBrute, out Uri? uri)
    {
        uri = null;
        string url = urlBrute.Trim();
        if (url.Length == 0 || url.Length > 8192) return false;
        bool mailto = url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase);
        if (!mailto
            && !url.StartsWith("http:", StringComparison.OrdinalIgnoreCase)
            && !url.StartsWith("https:", StringComparison.OrdinalIgnoreCase)) return false;
        foreach (char c in url)
            if (c < 0x20 || c == 0x7F) return false;
        if (mailto)
        {
            int question = url.IndexOf('?');
            if (question >= 0)
            {
                foreach (string parametre in url.Substring(question + 1).Split('&', ';'))
                {
                    int egal = parametre.IndexOf('=');
                    string nom = egal < 0 ? parametre : parametre.Substring(0, egal);
                    if (nom.Equals("attach", StringComparison.OrdinalIgnoreCase)) return false;
                }
            }
        }
        if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || uri == null) return false;
        return uri.Scheme == "http" || uri.Scheme == "https" || uri.Scheme == "mailto";
    }

}
