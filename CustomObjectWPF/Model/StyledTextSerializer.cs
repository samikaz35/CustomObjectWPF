using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CustomObjectWPF.Model;

/// <summary>
/// Sérialiseur canonique modèle → StyledText (v60, étape 2).
/// Forme déterministe (spec §4) : deux modèles visuellement
/// identiques donnent la même chaîne, et
/// serialize(parse(serialize(m))) == serialize(m).
/// Le modèle ne porte que des valeurs explicites : une balise
/// n'est émise que pour une valeur non-défaut. La comparaison
/// aux défauts du paragraphe/document se fera à la
/// construction du modèle depuis le FlowDocument (push).
/// </summary>
internal static class StyledTextSerializer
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
                return "[hr]";
            case StyledCodeBlock code:
                {
                    var sb = new StringBuilder();
                    sb.Append("[codeblock]\n");
                    Echapper(sb, code.Texte);
                    sb.Append("\n[/codeblock]");
                    return sb.ToString();
                }
            case StyledCitation citation:
                {
                    var sb = new StringBuilder();
                    sb.Append("[quote]\n");
                    EcrireBlocs(sb, citation.Blocs);
                    sb.Append("\n[/quote]");
                    return sb.ToString();
                }
            case StyledListe liste:
                {
                    var sb = new StringBuilder();
                    EcrireListe(sb, liste);
                    return sb.ToString();
                }
            case StyledTableau tableau:
                // Tableau en forme Markdown/GFM (rapport
                // v0.1.84 : « tableau pas sorti en Markdown »
                // dans le StyledText — l'ancienne dégradation
                // D2 en texte seul est retirée). Même forme que
                // MarkdownText, mais les styles des cellules
                // restent en balises StyledText ([bold],
                // [link=...], [size=...]) : le parseur StyledText
                // reconnaît ce bloc et reconstruit le tableau,
                // aller-retour stable. Pipe littéral échappé
                // \| dans les cellules, saut de ligne interne
                // à une cellule rendu en espace.
                {
                    int colonnes = tableau.Entete.Count;
                    if (colonnes == 0) return string.Empty;
                    var sb = new StringBuilder();
                    EcrireRangeeTableau(sb, tableau.Entete, colonnes);
                    sb.Append('\n').Append('|');
                    for (int c = 0; c < colonnes; c++)
                    {
                        StyledAlignement alignement =
                            c < tableau.Alignements.Count
                                ? tableau.Alignements[c]
                                : StyledAlignement.Gauche;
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
                        EcrireRangeeTableau(sb, rangee, colonnes);
                    }
                    return sb.ToString();
                }
            case StyledParagraphe p:
                {
                    var sb = new StringBuilder();
                    bool align = p.Alignement != StyledAlignement.Gauche;
                    if (align) sb.Append("[align=").Append(NomAlignement(p.Alignement)).Append(']');
                    if (p.NiveauTitre >= 1 && p.NiveauTitre <= 6)
                        sb.Append("[h").Append(p.NiveauTitre).Append(']');
                    EcrireInlines(sb, p.Inlines);
                    if (p.NiveauTitre >= 1 && p.NiveauTitre <= 6)
                        sb.Append("[/h").Append(p.NiveauTitre).Append(']');
                    if (align) sb.Append("[/align]");
                    return sb.ToString();
                }
            default:
                return string.Empty;
        }
    }

    // Rangée GFM : | cellule | cellule |, styles des
    // cellules en balises StyledText, pipe littéral échappé.
    private static void EcrireRangeeTableau(
        StringBuilder sb, List<List<StyledInline>> cellules, int colonnes)
    {
        sb.Append('|');
        for (int c = 0; c < colonnes; c++)
        {
            var texteCellule = new StringBuilder();
            if (c < cellules.Count)
                EcrireInlines(texteCellule, cellules[c], echapperPipe: true);
            string texte = texteCellule.ToString()
                .Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ')
                .Trim();
            sb.Append(' ').Append(texte).Append(" |");
        }
    }

    private static void EcrireListe(StringBuilder sb, StyledListe liste)
    {
        sb.Append(liste.Ordonnee ? "[list=ordered]" : "[list]");
        foreach (StyledItem item in liste.Items)
        {
            sb.Append("[item]");
            EcrireInlines(sb, item.Inlines);
            foreach (StyledListe sous in item.SousListes) EcrireListe(sb, sous);
            sb.Append("[/item]");
        }
        sb.Append("[/list]");
    }

    private static void EcrireInlines(StringBuilder sb, List<StyledInline> inlines,
        bool echapperPipe = false)
    {
        // Fusion des runs adjacents de même style (canonique) :
        // le parseur fusionne déjà, mais un modèle construit par
        // le FlowDocument peut arriver non fusionné.
        // Transitions par diff de pile (lot correctif STY-17,
        // journal 262) : seul le suffixe de style qui change est
        // fermé puis rouvert — le préfixe commun (ex. font+size
        // partagés quand seule la couleur s'ajoute) reste ouvert.
        // Fermer/rouvrir tout le style à chaque transition
        // produisait une forme non canonique dont la relecture
        // ne redonnait pas la même chaîne (aller-retour instable).
        var pileOuverte = new List<(string Cle, string Ouvrir, string Fermer)>();
        foreach (StyledInline inline in inlines)
        {
            if (inline is StyledRun run)
            {
                if (run.Texte.Length == 0) continue;
                List<(string Cle, string Ouvrir, string Fermer)> pileCible =
                    PileStyle(run.Style);
                int commun = 0;
                while (commun < pileOuverte.Count && commun < pileCible.Count
                    && pileOuverte[commun].Cle == pileCible[commun].Cle)
                    commun++;
                for (int i = pileOuverte.Count - 1; i >= commun; i--)
                    sb.Append(pileOuverte[i].Fermer);
                for (int i = commun; i < pileCible.Count; i++)
                    sb.Append(pileCible[i].Ouvrir);
                pileOuverte = pileCible;
                Echapper(sb, run.Texte, echapperPipe);
            }
            else
            {
                // Saut de ligne : émis hors balises pour que la
                // relecture le restitue comme LineBreak.
                for (int i = pileOuverte.Count - 1; i >= 0; i--)
                    sb.Append(pileOuverte[i].Fermer);
                pileOuverte.Clear();
                sb.Append('\n');
            }
        }
        for (int i = pileOuverte.Count - 1; i >= 0; i--)
            sb.Append(pileOuverte[i].Fermer);
    }

    // Pile des balises d'un style, extérieur → intérieur
    // (ordre fixe spec §4) : link, font, size, color,
    // highlight, bold, italic, underline, strikethrough,
    // sup/sub, code. La clé porte la valeur : deux entrées de
    // même clé sont la même balise ouverte (préfixe commun du
    // diff) ; sup et sub occupent le même rang avec des clés
    // différentes, donc un passage sup → sub ferme et rouvre
    // à partir de ce rang.
    private static List<(string Cle, string Ouvrir, string Fermer)> PileStyle(StyledStyle s)
    {
        var pile = new List<(string Cle, string Ouvrir, string Fermer)>();
        if (s.Lien != null)
            pile.Add(("link=" + s.Lien, "[link=" + s.Lien + "]", "[/link]"));
        if (s.Police != null)
            pile.Add(("font=" + s.Police, "[font=" + s.Police + "]", "[/font]"));
        if (s.Taille.HasValue)
        {
            string taille = FormaterTaille(s.Taille.Value);
            pile.Add(("size=" + taille, "[size=" + taille + "]", "[/size]"));
        }
        if (s.Couleur != null)
            pile.Add(("color=" + s.Couleur, "[color=" + s.Couleur + "]", "[/color]"));
        if (s.Surlignage != null)
            pile.Add(("highlight=" + s.Surlignage, "[highlight=" + s.Surlignage + "]", "[/highlight]"));
        if (s.Gras) pile.Add(("bold", "[bold]", "[/bold]"));
        if (s.Italique) pile.Add(("italic", "[italic]", "[/italic]"));
        if (s.Souligne) pile.Add(("underline", "[underline]", "[/underline]"));
        if (s.Barre) pile.Add(("strikethrough", "[strikethrough]", "[/strikethrough]"));
        if (s.Position == StyledPosition.Exposant) pile.Add(("sup", "[sup]", "[/sup]"));
        else if (s.Position == StyledPosition.Indice) pile.Add(("sub", "[sub]", "[/sub]"));
        if (s.Code) pile.Add(("code", "[code]", "[/code]"));
        return pile;
    }

    // Échappement §3.1 : doubler les \, échapper les [.
    // Dans une cellule de tableau, échapper aussi le pipe
    // littéral (\|) pour ne pas le confondre avec le
    // séparateur de colonnes. Vaut aussi dans [codeblock]
    // (sans le pipe).
    private static void Echapper(StringBuilder sb, string texte, bool echapperPipe = false)
    {
        foreach (char c in texte)
        {
            if (c == '\\') sb.Append("\\\\");
            else if (c == '[') sb.Append("\\[");
            else if (c == '|' && echapperPipe) sb.Append("\\|");
            else sb.Append(c);
        }
    }

    private static string NomAlignement(StyledAlignement alignement) => alignement switch
    {
        StyledAlignement.Centre => "center",
        StyledAlignement.Droite => "right",
        StyledAlignement.Justifie => "justify",
        _ => "left",
    };

    // Taille invariante sans zéros inutiles (14, pas 14.0).
    private static string FormaterTaille(double taille)
    {
        double bornee = taille < 1 ? 1 : taille > 512 ? 512 : taille;
        return bornee.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
