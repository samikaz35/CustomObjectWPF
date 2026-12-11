// CustomObjectWPF — MarkdownSerializer (v60, étape 5)
//
// Sérialiseur canonique modèle -> Markdown standard pur :
// deux modèles visuellement identiques donnent la même
// chaîne, et serialize(parse(serialize(m))) == serialize(m)
// à travers MarkdownParser + MarkdownRenderer +
// StyledTextFlowDocument.LireModele. Aucune balise maison :
// le Markdown émis se relit dans GitHub/Obsidian tel quel.
//
// Pertes documentées (Markdown ne sait pas les dire) :
// police, couleur, taille, souligné, surlignage,
// exposant/indice et alignement de paragraphe sont perdus ;
// un saut de ligne dans un paragraphe devient un espace
// (saut doux Markdown) ; une citation ne garde que ses
// paragraphes (listes, code, tableaux et titres internes
// dégradent en lignes de texte citées) ; un élément de
// liste vide se sérialise en marqueur nu ; un code inline
// portant aussi un lien perd le code (le lien survit) ; un
// code de cellule contenant à la fois un accent grave et un
// pipe dégrade en texte échappé ; un accent grave littéral
// collé à un code inline fusionne dans le code (un \`
// devant la clôture raccourcirait la clôture relue). Les échappements sont
// propres à Markdown (\\, \`, \*, \[, \~ et \| en cellule) :
// ils ne partagent aucun code avec ceux de StyledText.

using System;
using System.Collections.Generic;
using System.Text;

namespace CustomObjectWPF.Model;

/// <summary>
/// Sérialiseur canonique modèle → Markdown (v60, étape 5).
/// Forme déterministe : titres ATX, listes renumérotées en
/// suite réelle, tableaux GFM avec alignements, emphases
/// *** / ** / * / ~~ emboîtées dans un ordre fixe, espaces
/// de bord sortis des marqueurs d'emphase.
/// </summary>
internal static class MarkdownSerializer
{
    internal static string Serialize(StyledDocument? document)
    {
        if (document == null || document.Blocs.Count == 0) return string.Empty;
        var sb = new StringBuilder();
        EcrireBlocs(sb, document.Blocs);
        return sb.ToString();
    }

    private static void EcrireBlocs(StringBuilder sb, List<StyledBlock> blocs)
    {
        bool premier = true;
        foreach (StyledBlock bloc in blocs)
        {
            string rendu = RendreBloc(bloc);
            if (rendu.Length == 0) continue;
            if (!premier) sb.Append("\n\n");
            sb.Append(rendu);
            premier = false;
        }
    }

    private static string RendreBloc(StyledBlock bloc)
    {
        switch (bloc)
        {
            case StyledRegle:
                return "---";
            case StyledCodeBlock code:
            {
                string texte = code.Texte ?? string.Empty;
                string cloture = ClotureCode(texte);
                return cloture + "\n" + texte + "\n" + cloture;
            }
            case StyledCitation citation:
                return RendreCitation(citation);
            case StyledListe liste:
            {
                var sb = new StringBuilder();
                EcrireListe(sb, liste, 0);
                return sb.ToString();
            }
            case StyledTableau tableau:
                return RendreTableau(tableau);
            case StyledParagraphe p:
            {
                string inlines = RendreInlines(p.Inlines, cellule: false).Trim();
                if (inlines.Length == 0) return string.Empty;
                if (p.NiveauTitre >= 1 && p.NiveauTitre <= 6)
                    return new string('#', p.NiveauTitre) + " " + inlines;
                return ProtegerDebutLigne(inlines);
            }
            default:
                return string.Empty;
        }
    }

    // Clôture d'un bloc de code : 3 accents graves, ou un de
    // plus que la plus longue suite d'accents graves en tête
    // de ligne du contenu (la fermeture du parseur exige au
    // moins autant d'accents graves que l'ouverture).
    private static string ClotureCode(string texte)
    {
        int max = 0;
        int debut = 0;
        while (debut <= texte.Length)
        {
            int fin = texte.IndexOf('\n', debut);
            if (fin < 0) fin = texte.Length;
            int i = debut;
            while (i < fin && (texte[i] == ' ' || texte[i] == '\t')) i++;
            int n = 0;
            while (i + n < fin && texte[i + n] == '`') n++;
            if (n > max) max = n;
            if (fin == texte.Length) break;
            debut = fin + 1;
        }
        return new string('`', Math.Max(3, max + 1));
    }

    // Citation : le parseur ne connaît que des citations d'un
    // paragraphe — chaque paragraphe interne devient donc un
    // bloc cité séparé (forme stable à la relecture). Les
    // blocs internes non-paragraphes dégradent en lignes de
    // texte citées, une par bloc cité aussi.
    private static string RendreCitation(StyledCitation citation)
    {
        var lignes = new List<string>();
        CollecterLignesCitation(citation.Blocs, lignes);
        var sb = new StringBuilder();
        bool premier = true;
        foreach (string ligne in lignes)
        {
            if (ligne.Length == 0) continue;
            if (!premier) sb.Append("\n\n");
            // La ligne citée est du texte : un début qui se
            // relirait comme un bloc (marqueur de liste
            // dégradé, --- d'une règle dégradée) part échappé,
            // sinon la relecture le rendrait en texte nu et
            // l'aller-retour oscillerait.
            sb.Append("> ").Append(ProtegerDebutLigne(ligne));
            premier = false;
        }
        return sb.ToString();
    }

    private static void CollecterLignesCitation(List<StyledBlock> blocs, List<string> lignes)
    {
        foreach (StyledBlock bloc in blocs)
        {
            switch (bloc)
            {
                case StyledParagraphe p:
                    lignes.Add(RendreInlines(p.Inlines, cellule: false).Trim());
                    break;
                case StyledCitation interne:
                    CollecterLignesCitation(interne.Blocs, lignes);
                    break;
                case StyledListe liste:
                    CollecterLignesListe(liste, 0, lignes);
                    break;
                case StyledCodeBlock code:
                    foreach (string ligne in (code.Texte ?? string.Empty).Split('\n'))
                        lignes.Add(EchapperTexte(ligne.TrimEnd()));
                    break;
                case StyledTableau tableau:
                    foreach (string ligne in LignesTableauDegrade(tableau))
                        lignes.Add(EchapperTexte(ligne));
                    break;
                case StyledRegle:
                    lignes.Add("---");
                    break;
            }
        }
    }

    // Liste dégradée en lignes de texte (citation) : le
    // marqueur devient du texte. L'indentation des niveaux
    // est abandonnée : la relecture d'une ligne citée élague
    // ses espaces de tête, une indentation émise ne
    // survivrait pas à l'aller-retour (fuzz v60,
    // vérification exhaustive 2026-12-11).
    private static void CollecterLignesListe(StyledListe liste, int niveau, List<string> lignes)
    {
        for (int i = 0; i < liste.Items.Count; i++)
        {
            StyledItem item = liste.Items[i];
            string marqueur = liste.Ordonnee ? $"{i + 1}. " : "- ";
            string texte = RendreInlines(item.Inlines, cellule: false).TrimEnd();
            lignes.Add(marqueur + texte);
            foreach (StyledListe sous in item.SousListes)
                CollecterLignesListe(sous, niveau + 1, lignes);
        }
    }

    private static IEnumerable<string> LignesTableauDegrade(StyledTableau tableau)
    {
        string Rangee(List<List<StyledInline>> cellules)
        {
            var textes = new List<string>();
            foreach (List<StyledInline> cellule in cellules)
                textes.Add(TexteBrut(cellule));
            return string.Join(" ", textes).Trim();
        }
        string entete = Rangee(tableau.Entete);
        if (entete.Length > 0) yield return entete;
        foreach (List<List<StyledInline>> rangee in tableau.Rangees)
        {
            string ligne = Rangee(rangee);
            if (ligne.Length > 0) yield return ligne;
        }
    }

    private static string TexteBrut(List<StyledInline> inlines)
    {
        var sb = new StringBuilder();
        foreach (StyledInline inline in inlines)
        {
            if (inline is StyledRun run) sb.Append(run.Texte);
            else sb.Append(' ');
        }
        return sb.ToString().Trim();
    }

    private static void EcrireListe(StringBuilder sb, StyledListe liste, int niveau)
    {
        for (int i = 0; i < liste.Items.Count; i++)
        {
            StyledItem item = liste.Items[i];
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(' ', niveau * 2);
            string texte = RendreInlines(item.Inlines, cellule: false).TrimEnd();
            if (texte.Length == 0)
            {
                // Élément vide : marqueur nu, relu comme élément
                // vide par le parseur.
                sb.Append(liste.Ordonnee ? $"{i + 1}." : "-");
            }
            else
            {
                sb.Append(liste.Ordonnee ? $"{i + 1}. " : "- ");
                sb.Append(texte);
            }
            foreach (StyledListe sous in item.SousListes)
                EcrireListe(sb, sous, niveau + 1);
        }
    }

    private static string RendreTableau(StyledTableau tableau)
    {
        int colonnes = tableau.Entete.Count;
        if (colonnes == 0) return string.Empty;
        var sb = new StringBuilder();
        EcrireRangee(sb, tableau.Entete, colonnes);
        sb.Append('\n').Append('|');
        for (int c = 0; c < colonnes; c++)
        {
            StyledAlignement alignement =
                c < tableau.Alignements.Count ? tableau.Alignements[c] : StyledAlignement.Gauche;
            sb.Append(alignement switch
            {
                StyledAlignement.Centre => " :---: |",
                StyledAlignement.Droite => " ---: |",
                _ => " --- |",
            });
        }
        foreach (List<List<StyledInline>> rangee in tableau.Rangees)
        {
            sb.Append('\n');
            EcrireRangee(sb, rangee, colonnes);
        }
        return sb.ToString();
    }

    private static void EcrireRangee(StringBuilder sb, List<List<StyledInline>> cellules, int colonnes)
    {
        sb.Append('|');
        for (int c = 0; c < colonnes; c++)
        {
            string texte = c < cellules.Count
                ? RendreInlines(cellules[c], cellule: true).Trim()
                : string.Empty;
            sb.Append(' ').Append(texte).Append(" |");
        }
    }

    // Style pertinent pour Markdown : police, taille, couleur,
    // surlignage, souligné et position sont perdus (documenté).
    private readonly struct StyleMarkdown : IEquatable<StyleMarkdown>
    {
        internal readonly bool Gras;
        internal readonly bool Italique;
        internal readonly bool Barre;
        internal readonly bool Code;
        internal readonly string? Lien;

        internal StyleMarkdown(StyledStyle s)
        {
            Gras = s.Gras;
            Italique = s.Italique;
            Barre = s.Barre;
            Lien = s.Lien;
            // Un code portant un lien perd le code (le lien
            // survit) : la clé de fusion doit porter la
            // valeur rendue, sinon deux segments lien ne
            // différant que par le code se rendent en deux
            // liens adjacents que la relecture fusionne —
            // aller-retour instable (fuzz v60, vérification
            // exhaustive 2026-12-11).
            Code = s.Code && s.Lien == null;
        }

        public bool Equals(StyleMarkdown autre)
            => Gras == autre.Gras && Italique == autre.Italique && Barre == autre.Barre
               && Code == autre.Code
               && string.Equals(Lien, autre.Lien, StringComparison.Ordinal);

        public override bool Equals(object? obj) => obj is StyleMarkdown autre && Equals(autre);
        public override int GetHashCode() => HashCode.Combine(Gras, Italique, Barre, Code, Lien);
    }

    // Rend les inlines : sauts de ligne en espaces (saut doux
    // Markdown), runs adjacents de même style Markdown
    // fusionnés, espaces de bord sortis des marqueurs
    // d'emphase (un « * x* » se lirait comme une liste).
    private static string RendreInlines(List<StyledInline> inlines, bool cellule)
    {
        var segments = new List<(string Texte, StyleMarkdown Style)>();
        foreach (StyledInline inline in inlines)
        {
            if (inline is StyledRun run)
            {
                if (run.Texte.Length == 0) continue;
                var style = new StyleMarkdown(run.Style);
                if (segments.Count > 0 && segments[segments.Count - 1].Style.Equals(style))
                    segments[segments.Count - 1] = (segments[segments.Count - 1].Texte + run.Texte, style);
                else
                    segments.Add((run.Texte, style));
            }
            else
            {
                // Saut de ligne : espace dans le style du segment
                // précédent (ou défaut) — la fusion ci-dessus le
                // rattache au run suivant de même style.
                StyleMarkdown style = segments.Count > 0
                    ? segments[segments.Count - 1].Style
                    : new StyleMarkdown(new StyledStyle());
                if (segments.Count > 0 && segments[segments.Count - 1].Style.Equals(style))
                    segments[segments.Count - 1] = (segments[segments.Count - 1].Texte + " ", style);
                else
                    segments.Add((" ", style));
            }
        }
        // Frontière texte/code : un accent grave littéral
        // collé à un code inline fusionne dans le code. Émis
        // en \` devant la cloture, le parseur consomme
        // l'antislash avec le premier accent de la clôture et
        // lit une clôture raccourcie — l'aller-retour oscille
        // (fuzz v60, vérification exhaustive 2026-12-11).
        // La fusion change le style de ces accents (texte ->
        // code), perte documentée dans l'en-tête du fichier.
        for (int i = 0; i + 1 < segments.Count; i++)
        {
            (string texte, StyleMarkdown style) = segments[i];
            (string texteSuiv, StyleMarkdown styleSuiv) = segments[i + 1];
            if (style.Code || style.Lien != null || !styleSuiv.Code || styleSuiv.Lien != null) continue;
            int accents = 0;
            while (accents < texte.Length && texte[texte.Length - 1 - accents] == '`') accents++;
            if (accents == 0) continue;
            segments[i] = (texte.Substring(0, texte.Length - accents), style);
            segments[i + 1] = (new string('`', accents) + texteSuiv, styleSuiv);
        }
        // L'absorption peut vider un segment texte entre deux
        // codes : sans re-fusion, leurs clôtures se collent en
        // une seule suite d'accents graves que la relecture
        // ne sait plus découper (fuzz v60 étendu,
        // vérification exhaustive 2026-12-11).
        segments.RemoveAll(s => s.Texte.Length == 0);
        for (int i = segments.Count - 2; i >= 0; i--)
        {
            if (segments[i].Style.Equals(segments[i + 1].Style))
            {
                segments[i] = (segments[i].Texte + segments[i + 1].Texte, segments[i].Style);
                segments.RemoveAt(i + 1);
            }
        }
        var sb = new StringBuilder();
        for (int i = 0; i < segments.Count; i++)
        {
            bool suivantEstLien = i + 1 < segments.Count && segments[i + 1].Style.Lien != null;
            EcrireSegment(sb, segments[i].Texte, segments[i].Style, cellule, suivantEstLien);
        }
        return sb.ToString();
    }

    private static void EcrireSegment(
        StringBuilder sb, string texte, StyleMarkdown style, bool cellule,
        bool suivantEstLien = false)
    {
        if (style.Code)
        {
            // L'emphase d'un code survit (**`x`**) : le
            // parseur la relit par récursion. Sans elle, deux
            // codes adjacents d'emphases différentes se
            // rendaient en clôtures collées que la relecture
            // fusionnait en un seul code (fuzz v60,
            // vérification exhaustive 2026-12-11).
            string code = RendreCode(texte, cellule);
            if (style.Barre) code = "~~" + code + "~~";
            if (style.Gras && style.Italique) code = "***" + code + "***";
            else if (style.Gras) code = "**" + code + "**";
            else if (style.Italique) code = "*" + code + "*";
            sb.Append(code);
            return;
        }
        // Espaces de bord hors marqueurs : « **x** » entouré
        // d'espaces, jamais « ** x ** » en tête de ligne.
        int debut = 0;
        while (debut < texte.Length && texte[debut] == ' ') debut++;
        int fin = texte.Length;
        while (fin > debut && texte[fin - 1] == ' ') fin--;
        if (debut == fin)
        {
            sb.Append(texte);
            return;
        }
        sb.Append(texte, 0, debut);
        string coeur = texte.Substring(debut, fin - debut);
        string rendu;
        if (style.Lien != null)
        {
            // Le libellé d'un lien est du texte brut : le code
            // éventuel du run est perdu, le lien survit.
            rendu = "[" + EchapperEtiquette(coeur, cellule) + "](" + EncoderUrl(style.Lien) + ")";
        }
        else
        {
            rendu = EchapperTexte(coeur, cellule);
        }
        if (style.Barre) rendu = "~~" + rendu + "~~";
        if (style.Gras && style.Italique) rendu = "***" + rendu + "***";
        else if (style.Gras) rendu = "**" + rendu + "**";
        else if (style.Italique) rendu = "*" + rendu + "*";
        // Un ! collé au lien suivant se relirait comme une
        // image (![alt](url) dégradée en alt) : il part
        // échappé (fuzz v60, vérification exhaustive
        // 2026-12-11). Le ! est le dernier caractère du
        // cœur ou des espaces de queue — sans espace entre
        // lui et le lien, sinon ce n'est pas une image.
        if (suivantEstLien && fin == texte.Length && rendu.EndsWith("!", StringComparison.Ordinal))
            rendu = rendu.Substring(0, rendu.Length - 1) + "\\!";
        sb.Append(rendu);
        sb.Append(texte, fin, texte.Length - fin);
    }

    // Code inline : clôture d'un accent grave de plus que la
    // plus longue suite du contenu ; bordé d'un espace quand
    // le contenu commence/finit par un accent grave ou par un
    // espace des deux côtés (le parseur retire alors un
    // espace de chaque bord).
    private static string RendreCode(string texte, bool cellule)
    {
        // En cellule, un code portant à la fois un accent grave
        // et un pipe dégrade en texte échappé : la découpe des
        // cellules ne suit pas les clôtures multiples.
        if (cellule && texte.IndexOf('|') >= 0 && texte.IndexOf('`') >= 0)
            return EchapperTexte(texte, cellule: true);
        int max = 0, suite = 0;
        foreach (char c in texte)
        {
            suite = c == '`' ? suite + 1 : 0;
            if (suite > max) max = suite;
        }
        string cloture = new string('`', max + 1);
        // Bordure d'espaces seulement si le parseur la retire
        // à la relecture (contenu non fait que d'espaces) :
        // un code tout-espaces bordé grossirait de deux
        // espaces à chaque aller-retour.
        bool border = texte.Trim().Length > 0
                      && (texte.StartsWith("`", StringComparison.Ordinal)
                          || texte.EndsWith("`", StringComparison.Ordinal)
                          || (texte.StartsWith(" ", StringComparison.Ordinal)
                              && texte.EndsWith(" ", StringComparison.Ordinal)));
        var sb = new StringBuilder();
        sb.Append(cloture);
        if (border) sb.Append(' ');
        sb.Append(texte);
        if (border) sb.Append(' ');
        sb.Append(cloture);
        return sb.ToString();
    }

    // Échappements Markdown du texte : antislash d'abord,
    // puis les marqueurs que le parseur reconnaît.
    private static string EchapperTexte(string texte, bool cellule = false)
    {
        var sb = new StringBuilder(texte.Length);
        foreach (char c in texte)
        {
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '`': sb.Append("\\`"); break;
                case '*': sb.Append("\\*"); break;
                case '[': sb.Append("\\["); break;
                case '~': sb.Append("\\~"); break;
                case '|': sb.Append(cellule ? "\\|" : "|"); break;
                default: sb.Append(c); break;
            }
        }
        return sb.ToString();
    }

    // Libellé de lien : mêmes échappements, plus le crochet
    // fermant (il fermerait le libellé à la relecture).
    private static string EchapperEtiquette(string texte, bool cellule)
    {
        var sb = new StringBuilder(texte.Length);
        foreach (char c in texte)
        {
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '`': sb.Append("\\`"); break;
                case '*': sb.Append("\\*"); break;
                case '[': sb.Append("\\["); break;
                case ']': sb.Append("\\]"); break;
                case '~': sb.Append("\\~"); break;
                case '|': sb.Append(cellule ? "\\|" : "|"); break;
                default: sb.Append(c); break;
            }
        }
        return sb.ToString();
    }

    // URL émise : parenthèses et espaces encodés (le parseur
    // ferme l'URL à la première parenthèse fermante).
    private static string EncoderUrl(string url)
        => url.Replace(" ", "%20").Replace("(", "%28").Replace(")", "%29");

    // Un paragraphe ne doit pas commencer par une forme que
    // le parseur lirait comme un autre bloc (titre, citation,
    // liste, règle, clôture de code) : le premier caractère
    // fautif est échappé.
    private static string ProtegerDebutLigne(string ligne)
    {
        if (ligne.Length == 0) return ligne;
        char premier = ligne[0];
        if (premier == '#' || premier == '>')
            return "\\" + ligne;
        // Pas de protection pour ``` : le parseur ne lit un
        // bloc de code que si la ligne d'ouverture ne porte
        // aucun accent grave après la clôture — un code
        // inline en tête de paragraphe (```x```) reste un
        // paragraphe. Échapper le premier accent
        // raccourcirait la clôture relue.
        if (premier == '-' || premier == '*')
        {
            if (ligne.Length > 1 && ligne[1] == ' ') return "\\" + ligne;
            if (ligne.Length >= 3 && TousEgaux(ligne, premier)) return "\\" + ligne;
        }
        if (premier == '_' && ligne.Length >= 3 && TousEgaux(ligne, '_'))
            return "\\" + ligne;
        // Numéro de liste : échapper le point.
        int i = 0;
        while (i < ligne.Length && ligne[i] >= '0' && ligne[i] <= '9') i++;
        if (i >= 1 && i <= 9 && i < ligne.Length && ligne[i] == '.'
            && (i + 1 == ligne.Length || ligne[i + 1] == ' '))
            return ligne.Substring(0, i) + "\\" + ligne.Substring(i);
        return ligne;
    }

    private static bool TousEgaux(string texte, char caractere)
    {
        foreach (char c in texte)
            if (c != caractere) return false;
        return true;
    }
}
