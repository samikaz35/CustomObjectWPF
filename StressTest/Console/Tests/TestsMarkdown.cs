using System.Globalization;
using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// RichTextBoxCustom : Segmenter (segmentation pure), correspondance
/// bloc&lt;-&gt;source de ParseAvecCorrespondance, scanner inline
/// AjouterInline (extrait en morceaux aplatis).
/// </summary>
public static class TestsMarkdown
{
    private static List<MarkdownExtrait.MorceauInline> Inline(string texte)
    {
        var l = new List<MarkdownExtrait.MorceauInline>();
        MarkdownExtrait.AjouterInline(l, texte);
        return l;
    }

    public static void Test_Markdown_SegmentsBase()
    {
        string md = "# Titre\n\nPara *x*\n\n- a\n- b\n\n```\ncode\n```\n\n> cit\n\n---";
        var segs = MarkdownExtrait.Segmenter(md);
        Cadre.VerifierEgal("Titre,Paragraphe,Liste,BlocCode,Citation,Regle",
            string.Join(",", segs.Select(s => s.Genre)), "Genres des 6 blocs");
        Cadre.VerifierEgal("Titre", segs[0].Texte, "Texte du titre");
        Cadre.VerifierEgal(1, segs[0].NiveauTitre, "Niveau du titre");
        Cadre.VerifierEgal("Para *x*", segs[1].Texte, "Texte du paragraphe");
        Cadre.VerifierEgal("a|b", string.Join("|", segs[2].Lignes), "Éléments de la liste");
        Cadre.VerifierEgal("code", string.Join("|", segs[3].Lignes), "Lignes du bloc code");
        Cadre.VerifierEgal("cit", segs[4].Texte, "Texte de la citation");
        var corr = MarkdownExtrait.Correspondance(md);
        Cadre.VerifierEgal(segs.Count, corr.Count, "Correspondance : un bloc par segment");
        Cadre.VerifierEgal("# Titre", corr[0].Source, "Source du titre");
        Cadre.VerifierEgal("- a\n- b", corr[2].Source, "Source de la liste (2 lignes)");
        Cadre.VerifierEgal("```\ncode\n```", corr[3].Source, "Source du bloc code (clôtures incluses)");
    }

    public static void Test_Markdown_FuzzInvariants()
    {
        foreach (string s in Cadre.FuzzChaines(13, 3000, 120, "*#[]()>`- \nabc123."))
        {
            var segs = MarkdownExtrait.Segmenter(s);
            var corr = MarkdownExtrait.Correspondance(s);
            Cadre.VerifierEgal(segs.Count, corr.Count, $"Correspondance=segments pour s=[{s.Replace("\n", "\\n")}]");
            int pos = 0;
            for (int i = 0; i < segs.Count; i++)
            {
                var seg = segs[i];
                Cadre.Verifier(seg.Debut >= pos && seg.Longueur >= 0 && seg.Debut + seg.Longueur <= s.Length,
                    $"Positions croissantes et dans la source : s=[{s.Replace("\n", "\\n")}] seg#{i}={seg.Genre}@{seg.Debut}+{seg.Longueur} pos={pos}");
                string gap = s[pos..seg.Debut];
                Cadre.Verifier(gap.All(char.IsWhiteSpace),
                    $"Entre les segments, seulement du blanc (lignes vides/retours) : s=[{s.Replace("\n", "\\n")}] gap=[{gap}] avant seg#{i}");
                Cadre.VerifierEgal(s.Substring(seg.Debut, seg.Longueur), corr[i].Source,
                    $"Source du bloc #{i} = Substring(Debut, Longueur) : s=[{s.Replace("\n", "\\n")}]");
                pos = seg.Debut + seg.Longueur;
            }
            string queue = s[pos..];
            Cadre.Verifier(queue.All(char.IsWhiteSpace),
                $"Après le dernier segment, seulement du blanc : s=[{s.Replace("\n", "\\n")}] queue=[{queue}]");
        }
    }

    public static void Test_Markdown_ListeNumeroteeNegative()
    {
        string Genre(string s) => MarkdownExtrait.Segmenter(s)[0].Genre.ToString();
        string obs = $"-1. x->{Genre("-1. x")}, +1. x->{Genre("+1. x")}, \" 1. x\"->{Genre(" 1. x")}, \"1 . x\"->{Genre("1 . x")}";
        Cadre.Verifier(Genre("-1. x") == "Paragraphe" && Genre("+1. x") == "Paragraphe" &&
                       Genre(" 1. x") == "Paragraphe" && Genre("1 . x") == "Paragraphe",
            $"Marqueur de liste numérotée : attendu Paragraphe pour les marqueurs non-Markdown " +
            $"(chiffres seulement), obtenu {obs} — int.TryParse accepte signe et espaces");
    }

    public static void Test_Markdown_LongueursFinales()
    {
        var code = MarkdownExtrait.Segmenter("```\ncode\n")[0];
        var cr = MarkdownExtrait.Segmenter("a\r")[0];
        Cadre.Verifier(code.Longueur == 8 && cr.Longueur == 1,
            $"Longueur « sans le retour de ligne final » (doc du champ) : bloc code non fermé \"```\\ncode\\n\" " +
            $"attendu 8, obtenu {code.Longueur} (inclut le \\n final) ; \"a\\r\" en fin de source attendu 1, obtenu {cr.Longueur} (inclut le \\r)");
    }

    public static void Test_Markdown_InlineBase()
    {
        var m = Inline("**gras *it* fin** et `code` [lien](https://exemple.fr)");
        Cadre.VerifierEgal("gras |it| fin| et |code| |lien",
            string.Join("|", m.Select(x => x.Texte)), "Textes des morceaux");
        Cadre.Verifier(m[0].Gras && !m[0].Italique, "\"gras \" en gras");
        Cadre.Verifier(m[1].Gras && m[1].Italique, "\"it\" gras+italique (récursion dans le gras)");
        Cadre.Verifier(m[4].Code, "\"code\" en code");
        Cadre.VerifierEgal("https://exemple.fr/", m[6].Url, "Lien https reconnu");
        var nonFerme = Inline("*abc");
        Cadre.VerifierEgal("*abc", string.Concat(nonFerme.Select(x => x.Texte)),
            "Marqueur sans fermeture : texte brut conservé");
        var brut = Inline("texte simple sans marqueur");
        Cadre.VerifierEgal("texte simple sans marqueur", string.Concat(brut.Select(x => x.Texte)),
            "Texte sans marqueur : concaténation = source");
        var codeSpan = Inline("a `*pas italique*` b");
        Cadre.Verifier(codeSpan.Any(x => x.Code && x.Texte == "*pas italique*"),
            "Code inline littéral : les * dedans ne formatent pas");
    }

    public static void Test_Markdown_LienSchemaNonRestreint()
    {
        var js = Inline("[clic](javascript:alert(1))");
        var rel = Inline("[rel](/page)");
        string? urlJs = js.FirstOrDefault(x => x.Url != null)?.Url;
        string? urlRel = rel.FirstOrDefault(x => x.Url != null)?.Url;
        Cadre.Verifier(urlJs == null,
            $"Lien [clic](javascript:alert(1)) : attendu pas de lien cliquable (schémas http/https seulement), " +
            $"obtenu Url=[{urlJs}] ; [rel](/page) donne Url=[{urlRel}] " +
            "(Uri.TryCreate Absolute sans liste blanche de schémas ; au clic, OuvrirLien lance l'URI via ShellExecute)");
    }

    public static void Test_Markdown_SchemasAutorises()
    {
        // Liste blanche v57 (C3) : http, https, mailto seulement.
        Cadre.Verifier(MarkdownExtrait.EstSchemaAutorise(new Uri("https://exemple.com/x")), "https autorisé");
        Cadre.Verifier(MarkdownExtrait.EstSchemaAutorise(new Uri("http://exemple.com")), "http autorisé");
        Cadre.Verifier(MarkdownExtrait.EstSchemaAutorise(new Uri("mailto:a@b.ca")), "mailto autorisé");
        Cadre.Verifier(!MarkdownExtrait.EstSchemaAutorise(new Uri("javascript:alert(1)")), "javascript: refusé");
        Cadre.Verifier(!MarkdownExtrait.EstSchemaAutorise(new Uri("file:///C:/secret.txt")), "file: refusé");
        Cadre.Verifier(!MarkdownExtrait.EstSchemaAutorise(new Uri("data:text/html;base64,SGVsbG8=")), "data: refusé");
        Cadre.Verifier(!MarkdownExtrait.EstSchemaAutorise(new Uri("ftp://exemple.com/x")), "ftp: refusé");
        // Par le scanner : mailto devient un lien, le relatif reste du texte.
        var mail = Inline("[courriel](mailto:a@b.ca)");
        Cadre.Verifier(mail.Any(x => x.Url != null && x.Url.StartsWith("mailto:")),
            "Lien mailto : Url présente dans les morceaux");
        var relatif = Inline("[notes](notes.md)");
        Cadre.Verifier(relatif.All(x => x.Url == null),
            "Lien relatif notes.md : aucun lien cliquable (texte brut)");
        Cadre.VerifierEgal("[notes](notes.md)", string.Concat(relatif.Select(x => x.Texte)),
            "Lien relatif : le texte source est préservé tel quel");
        var js = Inline("[clic](javascript:alert(1))");
        Cadre.VerifierEgal("[clic](javascript:alert(1))", string.Concat(js.Select(x => x.Texte)),
            "Lien javascript: : texte source préservé, rien n'est mangé");
    }

    public static void Test_Markdown_CompterMotsInsecables()
    {
        // v57 (W11) : U+00A0 et U+202F sont des séparateurs de mots
        // (typographie française : espace avant ! ? ; :).
        Cadre.VerifierEgal(2, MarkdownExtrait.CompterMots("a\u00A0b"), "« a\u00A0b » : 2 mots");
        Cadre.VerifierEgal(3, MarkdownExtrait.CompterMots("Bonjour\u202Fle\u202Fmonde"), "« Bonjour\u202Fle\u202Fmonde » : 3 mots");
        Cadre.VerifierEgal(5, MarkdownExtrait.CompterMots("Bonjour\u00A0! Ça\u00A0va\u00A0?"),
            "« Bonjour ! Ça va ? » insécables : 5 mots");
        Cadre.VerifierEgal(0, MarkdownExtrait.CompterMots(""), "Vide : 0 mot");
        Cadre.VerifierEgal(0, MarkdownExtrait.CompterMots("  \u00A0\u202F "), "Séparateurs seuls : 0 mot");
        Cadre.VerifierEgal(1, MarkdownExtrait.CompterMots("un"), "Un mot");
        Cadre.VerifierEgal(4, MarkdownExtrait.CompterMots("a b\tc\nd"), "Espace/tab/retour : 4 mots");
        Cadre.VerifierEgal(2, MarkdownExtrait.CompterMots("  a  b  "), "Bords rognés par le compteur : 2 mots");
    }

    public static void Test_Markdown_NormaliserRetoursLigne()
    {
        // v57 (W10) : la comparaison « pose externe identique » se
        // fait à retours de ligne près, pour préserver l'Undo.
        Cadre.VerifierEgal("a\nb", MarkdownExtrait.NormaliserRetoursLigne("a\r\nb"), "CRLF -> LF");
        Cadre.VerifierEgal("a\nb", MarkdownExtrait.NormaliserRetoursLigne("a\rb"), "CR seul -> LF");
        Cadre.VerifierEgal("a\nb", MarkdownExtrait.NormaliserRetoursLigne("a\nb"), "LF inchangé");
        Cadre.VerifierEgal(
            MarkdownExtrait.NormaliserRetoursLigne("un\r\ndeux\r\ntrois"),
            MarkdownExtrait.NormaliserRetoursLigne("un\ndeux\ntrois"),
            "Même texte, retours différents : normalisés égaux (Undo préservé)");
        Cadre.Verifier(
            MarkdownExtrait.NormaliserRetoursLigne("un\ndeux") != MarkdownExtrait.NormaliserRetoursLigne("un\ntrois"),
            "Texte différent : normalisés différents (document remplacé)");
        Cadre.VerifierEgal("", MarkdownExtrait.NormaliserRetoursLigne(""), "Vide inchangé");
    }

    public static void Test_Markdown_EstNombreAscii()
    {
        Cadre.Verifier(MarkdownExtrait.EstNombreAscii("1"), "« 1 » : marqueur valide");
        Cadre.Verifier(MarkdownExtrait.EstNombreAscii("123456789"), "9 chiffres : valide");
        Cadre.Verifier(!MarkdownExtrait.EstNombreAscii("1234567890"), "10 chiffres : refusé (borne 9)");
        Cadre.Verifier(!MarkdownExtrait.EstNombreAscii(""), "Vide : refusé");
        Cadre.Verifier(!MarkdownExtrait.EstNombreAscii("-1"), "« -1 » : signe refusé (C24)");
        Cadre.Verifier(!MarkdownExtrait.EstNombreAscii("+1"), "« +1 » : signe refusé");
        Cadre.Verifier(!MarkdownExtrait.EstNombreAscii(" 1"), "Espace refusé");
        Cadre.Verifier(!MarkdownExtrait.EstNombreAscii("١"), "Chiffre arabe-indic refusé (ASCII seulement)");
        Cadre.Verifier(!MarkdownExtrait.EstNombreAscii("1a"), "Lettre refusée");
    }

    public static void Test_Markdown_InlineQuadratiqueCrochets()
    {
        _ = Inline(new string('[', 100000));
        long Mesurer(int n)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            var (_, d) = Cadre.Chronometrer(() => Inline(new string('[', n)).Count);
            return d;
        }
        long t100 = long.MaxValue, t200 = long.MaxValue;
        for (int i = 0; i < 3; i++)
        {
            t100 = Math.Min(t100, Mesurer(100000));
            t200 = Math.Min(t200, Mesurer(200000));
        }
        double ratio = t200 / (double)Math.Max(1, t100);
        Cadre.Verifier(ratio <= 2.5,
            $"Complexité du scanner inline sur '[' répétés (min de 3 mesures entrelacées) : 100000 en {t100} ms, 200000 en {t200} ms, " +
            $"ratio {ratio.ToString("0.0", CultureInfo.InvariantCulture)} (attendu ~2 pour du linéaire, ~4 pour du quadratique : " +
            "chaque '[' relance IndexOf(']') jusqu'à la fin)");
    }

    public static void Test_Markdown_EmphaseImbriqueeProfondeur()
    {
        string texte = string.Concat(Enumerable.Repeat("**a *b* c** ", 10000)) +
                       string.Concat(Enumerable.Repeat("*x", 5000)) +
                       new string('*', 20000);
        var (morceaux, duree) = Cadre.Chronometrer(() => Inline(texte));
        Cadre.Verifier(morceaux.Count > 0, "Emphases répétées 10000× : morceaux produits sans crash");
        Cadre.Verifier(duree < 5000,
            $"10000 emphases imbriquées gras/italique : attendu < 5000 ms, obtenu {duree} ms " +
            "(la grammaire borne la profondeur : un gras contient des italiques, un italique ne contient pas de *)");
        string md = string.Concat(Enumerable.Repeat("**a *b* c**\n\n", 2000));
        var segs = MarkdownExtrait.Segmenter(md);
        Cadre.VerifierEgal(2000, segs.Count, "2000 paragraphes avec emphase : segmentation sans crash");
    }

    public static void Test_Markdown_Blocs10000Perf()
    {
        string md = string.Concat(Enumerable.Range(0, 10000).Select(i => $"paragraphe {i}\n\n"));
        var (segs, duree) = Cadre.Chronometrer(() => MarkdownExtrait.Segmenter(md));
        Cadre.VerifierEgal(10000, segs.Count, "10000 paragraphes segmentés");
        Cadre.Verifier(duree < 2000, $"Segmentation de 10000 blocs : attendu < 2000 ms, obtenu {duree} ms");
    }

    public static void Test_Markdown_CultureListeNumerotee()
    {
        var cultureAvant = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            string fr = MarkdownExtrait.Segmenter("١. x")[0].Genre.ToString();
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ar-EG");
            string ar = MarkdownExtrait.Segmenter("١. x")[0].Genre.ToString();
            Cadre.VerifierEgal(fr, ar,
                $"Segmentation de \"١. x\" (chiffre arabe-indic) : fr-FR->{fr}, ar-EG->{ar} " +
                "(int.TryParse sans culture explicite dans Segmenter : la segmentation dépend de la culture du thread)");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = cultureAvant;
        }
    }
}
