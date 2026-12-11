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
        StyledStyle? styleOuvert = null;
        foreach (StyledInline inline in inlines)
        {
            if (inline is StyledRun run)
            {
                if (run.Texte.Length == 0) continue;
                if (styleOuvert == null || !styleOuvert.Equals(run.Style))
                {
                    if (styleOuvert != null) FermerStyle(sb, styleOuvert);
                    OuvrirStyle(sb, run.Style);
                    styleOuvert = run.Style;
                }
                Echapper(sb, run.Texte);
            }
            else
            {
                // Saut de ligne : émis hors balises pour que la
                // relecture le restitue comme LineBreak.
                if (styleOuvert != null) { FermerStyle(sb, styleOuvert); styleOuvert = null; }
                sb.Append('\n');
            }
        }
        if (styleOuvert != null) FermerStyle(sb, styleOuvert);
    }

    // Ordre fixe des balises, extérieur → intérieur (spec §4) :
    // link, font, size, color, highlight, bold, italic,
    // underline, strikethrough, sup/sub, code.
    private static void OuvrirStyle(StringBuilder sb, StyledStyle s)
    {
        if (s.Lien != null) sb.Append("[link=").Append(s.Lien).Append(']');
        if (s.Police != null) sb.Append("[font=").Append(s.Police).Append(']');
        if (s.Taille.HasValue) sb.Append("[size=").Append(FormaterTaille(s.Taille.Value)).Append(']');
        if (s.Couleur != null) sb.Append("[color=").Append(s.Couleur).Append(']');
        if (s.Surlignage != null) sb.Append("[highlight=").Append(s.Surlignage).Append(']');
        if (s.Gras) sb.Append("[bold]");
        if (s.Italique) sb.Append("[italic]");
        if (s.Souligne) sb.Append("[underline]");
        if (s.Barre) sb.Append("[strikethrough]");
        if (s.Position == StyledPosition.Exposant) sb.Append("[sup]");
        else if (s.Position == StyledPosition.Indice) sb.Append("[sub]");
        if (s.Code) sb.Append("[code]");
    }

    private static void FermerStyle(StringBuilder sb, StyledStyle s)
    {
        if (s.Code) sb.Append("[/code]");
        if (s.Position == StyledPosition.Exposant) sb.Append("[/sup]");
        else if (s.Position == StyledPosition.Indice) sb.Append("[/sub]");
        if (s.Barre) sb.Append("[/strikethrough]");
        if (s.Souligne) sb.Append("[/underline]");
        if (s.Italique) sb.Append("[/italic]");
        if (s.Gras) sb.Append("[/bold]");
        if (s.Surlignage != null) sb.Append("[/highlight]");
        if (s.Couleur != null) sb.Append("[/color]");
        if (s.Taille.HasValue) sb.Append("[/size]");
        if (s.Police != null) sb.Append("[/font]");
        if (s.Lien != null) sb.Append("[/link]");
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
