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
                // Dégradation D2 (lot correctif STY-15,
                // journal 263 ; texte seul strict au journal
                // 266) : StyledText n'a aucune balise tableau
                // — le tableau lu depuis un document se
                // dégrade en texte seul : cellules d'une
                // rangée jointes par un espace, rangées par
                // un saut de ligne, styles des cellules
                // perdus (perte documentée D2 : aucun tag de
                // style, de lien ni de code n'est émis, le
                // texte des runs part échappé comme partout,
                // un saut de ligne interne à une cellule
                // devient un espace). Rangées vides omises
                // (une ligne vide relirait un nouveau bloc).
                // Sans ce cas, le tableau disparaissait de la
                // lecture StyledText (chaîne vide au 263).
                {
                    var sb = new StringBuilder();
                    EcrireRangeeTableau(sb, tableau.Entete);
                    foreach (List<List<StyledInline>> rangee in tableau.Rangees)
                        EcrireRangeeTableau(sb, rangee);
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

    // Rangée dégradée D2 : texte seul des cellules. Les
    // styles, liens et codes des runs ne sont pas émis
    // (perte documentée) ; le texte part échappé selon les
    // règles du sérialiseur (\\ et \[ doublés/échappés par
    // Echapper), et un saut de ligne interne à une cellule
    // devient un espace — sinon il se confondrait avec le
    // saut qui sépare les rangées. Passer par EcrireInlines
    // émettait les tags de style ([bold], [link=...]...) :
    // la relecture rendait un paragraphe stylé, pas le
    // texte seul promis par D2 (journal 266).
    private static void EcrireRangeeTableau(
        StringBuilder sb, List<List<StyledInline>> cellules)
    {
        var ligne = new StringBuilder();
        foreach (List<StyledInline> cellule in cellules)
        {
            var texteCellule = new StringBuilder();
            foreach (StyledInline inline in cellule)
            {
                if (inline is StyledRun run)
                {
                    string texteRun = run.Texte
                        .Replace("\r\n", " ")
                        .Replace('\n', ' ')
                        .Replace('\r', ' ');
                    Echapper(texteCellule, texteRun);
                }
                else
                {
                    texteCellule.Append(' ');
                }
            }
            string texte = texteCellule.ToString().Trim();
            if (texte.Length == 0) continue;
            if (ligne.Length > 0) ligne.Append(' ');
            ligne.Append(texte);
        }
        if (ligne.Length == 0) return;
        if (sb.Length > 0) sb.Append('\n');
        sb.Append(ligne);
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

    private static void EcrireInlines(StringBuilder sb, List<StyledInline> inlines)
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
                Echapper(sb, run.Texte);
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
    // Rien d'autre. Vaut aussi dans [codeblock].
    private static void Echapper(StringBuilder sb, string texte)
    {
        foreach (char c in texte)
        {
            if (c == '\\') sb.Append("\\\\");
            else if (c == '[') sb.Append("\\[");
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
