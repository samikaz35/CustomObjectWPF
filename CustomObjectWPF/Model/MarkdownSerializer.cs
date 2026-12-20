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
// pipe dégrade en texte échappé ; un pipe dans un code de
// cellule part échappé en \| (forme GFM : relu tel quel
// dehors, restitué en pipe par la découpe des cellules) ;
// un accent grave littéral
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
/// suite réelle, tableaux GFM avec alignements, marqueurs
/// d'emphase émis par diff de pile (barré, gras, italique,
/// lien, code — seuls les marqueurs qui changent entre deux
/// segments se ferment/s'ouvrent, même principe que le
/// sérialiseur StyledText corrigé au lot STY-17).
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
                        // Espaces de tête élagués aussi (push 237,
                        // fuzz CROISE étendu) : la relecture d'une
                        // ligne citée élague ses blancs de tête, une
                        // tabulation émise ne survivrait pas à
                        // l'aller-retour.
                        lignes.Add(EchapperTexte(ligne.Trim()));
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
    private static void CollecterLignesListe(StyledListe liste, int niveau, List<string> lignes, int decalage = 0)
    {
        for (int i = 0; i < liste.Items.Count; i++)
        {
            StyledItem item = liste.Items[i];
            string texte = RendreInlines(item.Inlines, cellule: false).TrimEnd();
            // Élément vide : marqueur nu sans espace final
            // (push 237, fuzz CROISE étendu) — l'espace
            // après le marqueur serait élagué à la relecture.
            string marqueur = texte.Length == 0
                ? (liste.Ordonnee ? $"{decalage + i + 1}." : "-")
                : (liste.Ordonnee ? $"{decalage + i + 1}. " : "- ");
            lignes.Add(marqueur + texte);
            // Sous-listes ordonnées adjacentes : la suite de
            // numérotation continue d'une sous-liste à
            // l'autre (push 237, fuzz CROISE seed 7) — émises
            // sans ligne vide entre elles, la relecture les
            // fusionne en une seule liste ; renuméroter
            // chaque sous-liste à 1 rendait la forme
            // instable (1., 1. relu 1., 2.).
            int decalageSous = 0;
            foreach (StyledListe sous in item.SousListes)
            {
                CollecterLignesListe(sous, niveau + 1, lignes, sous.Ordonnee ? decalageSous : 0);
                decalageSous = sous.Ordonnee ? decalageSous + sous.Items.Count : 0;
            }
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

    private static void EcrireListe(StringBuilder sb, StyledListe liste, int niveau, int decalage = 0)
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
                sb.Append(liste.Ordonnee ? $"{decalage + i + 1}." : "-");
            }
            else
            {
                sb.Append(liste.Ordonnee ? $"{decalage + i + 1}. " : "- ");
                sb.Append(texte);
            }
            // Sous-listes ordonnées adjacentes : numérotation
            // continue (push 237, fuzz CROISE seed 7 cas
            // 200433) — sans ligne vide entre elles, la
            // relecture Markdown les fusionne en une seule
            // liste renumérotée en suite réelle ; émettre
            // 1., 1. rendait la forme canonique instable.
            int decalageSous = 0;
            foreach (StyledListe sous in item.SousListes)
            {
                EcrireListe(sb, sous, niveau + 1, sous.Ordonnee ? decalageSous : 0);
                decalageSous = sous.Ordonnee ? decalageSous + sous.Items.Count : 0;
            }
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
        public override int GetHashCode() => Compat.HashCombine(Gras, Italique, Barre, Code, Lien);
    }

    // Rend les inlines par diff de pile : sauts de ligne en
    // espaces (saut doux Markdown), runs adjacents de même
    // style Markdown fusionnés, espaces de bord du bloc
    // élagués (hors segments de code), puis émission par
    // pile de marqueurs — seuls les marqueurs qui changent
    // entre deux segments se ferment/s'ouvrent (« ~~a **b**
    // c~~ », jamais « ~~a~~ **~~b~~** »).
    private static string RendreInlines(List<StyledInline> inlines, bool cellule)
    {
        // Fusion en StringBuilder (v0.1.84, TXT-01 journal
        // 355) : concaténer la chaîne croissante à chaque
        // segment de même style était quadratique — un
        // paragraphe de 5 Mo découpé en ~16 667 segments
        // par les sauts de ligne copiait ~41 G caractères
        // (68 742 ms de layout contre 207 ms au journal
        // 354, avant la poussée des vues au Render). Le
        // modèle fusionné est identique, seul
        // l'accumulateur change ; les chaînes ne sont
        // matérialisées qu'une fois, après la fusion.
        var accumules = new List<(StringBuilder Texte, StyleMarkdown Style)>();
        void Accumuler(string texte, StyleMarkdown style)
        {
            if (accumules.Count > 0 && accumules[accumules.Count - 1].Style.Equals(style))
                accumules[accumules.Count - 1].Texte.Append(texte);
            else
                accumules.Add((new StringBuilder(texte), style));
        }
        foreach (StyledInline inline in inlines)
        {
            if (inline is StyledRun run)
            {
                if (run.Texte.Length == 0) continue;
                Accumuler(run.Texte, new StyleMarkdown(run.Style));
            }
            else
            {
                // Saut de ligne : espace dans le style du segment
                // précédent (ou défaut) — la fusion ci-dessus le
                // rattache au run suivant de même style.
                StyleMarkdown style = accumules.Count > 0
                    ? accumules[accumules.Count - 1].Style
                    : new StyleMarkdown(new StyledStyle());
                Accumuler(" ", style);
            }
        }
        var segments = new List<(string Texte, StyleMarkdown Style)>(accumules.Count);
        foreach ((StringBuilder texteAccumule, StyleMarkdown styleAccumule) in accumules)
            segments.Add((texteAccumule.ToString(), styleAccumule));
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
        // Re-fusion linéaire (même quadratique que ci-dessus
        // si beaucoup de segments de même style se suivent
        // après l'absorption des accents graves).
        var refusionnes = new List<(StringBuilder Texte, StyleMarkdown Style)>();
        foreach ((string texteSeg, StyleMarkdown styleSeg) in segments)
        {
            if (refusionnes.Count > 0 && refusionnes[refusionnes.Count - 1].Style.Equals(styleSeg))
                refusionnes[refusionnes.Count - 1].Texte.Append(texteSeg);
            else
                refusionnes.Add((new StringBuilder(texteSeg), styleSeg));
        }
        segments = new List<(string Texte, StyleMarkdown Style)>(refusionnes.Count);
        foreach ((StringBuilder texteRefusionne, StyleMarkdown styleRefusionne) in refusionnes)
            segments.Add((texteRefusionne.ToString(), styleRefusionne));
        // Blancs de bord d'emphase (défaut B, journal 266) :
        // un marqueur d'emphase collé à un blanc intérieur
        // (« petit** gras** », « **gras **suite ») n'est pas
        // relu comme emphase par CommonMark/GitHub —
        // l'ouvreur suivi d'un blanc n'est pas « left-
        // flanking », le fermeur précédé d'un blanc n'est
        // pas « right-flanking ». Le parseur maison, lui,
        // refermait la paire telle quelle : la forme était
        // stable chez nous mais morte dehors. Les blancs de
        // tête ET de queue de tout segment d'emphase (gras,
        // italique, barré — hors code, dont les blancs sont
        // du contenu, et hors lien, dont le libellé garde
        // ses blancs) sortent donc des marqueurs vers des
        // segments plain adjacents, partout dans le bloc,
        // pas seulement en début de bloc (le cas de début
        // de bloc du push 231 est un cas particulier : le
        // blanc plain de tête est ensuite élagué par
        // ElaguerBords). Un segment d'emphase tout-blanc
        // devient plain. La forme émise (« petit **gras**
        // suite ») est standard-valide et canonique : la
        // relecture rend les blancs en segments plain, donc
        // la re-sérialisation redonne la même chaîne.
        {
            bool EstBlanc(char c) => char.IsWhiteSpace(c);
            var normalisesAccumules = new List<(StringBuilder Texte, StyleMarkdown Style)>();
            var stylePlain = new StyleMarkdown(new StyledStyle());
            void AjouterNormalise(string texteSeg, StyleMarkdown styleSeg)
            {
                if (texteSeg.Length == 0) return;
                if (normalisesAccumules.Count > 0
                    && normalisesAccumules[normalisesAccumules.Count - 1].Style.Equals(styleSeg))
                    normalisesAccumules[normalisesAccumules.Count - 1].Texte.Append(texteSeg);
                else
                    normalisesAccumules.Add((new StringBuilder(texteSeg), styleSeg));
            }
            foreach ((string texte, StyleMarkdown style) in segments)
            {
                bool emphase = !style.Code && style.Lien == null
                    && (style.Gras || style.Italique || style.Barre);
                if (!emphase)
                {
                    AjouterNormalise(texte, style);
                    continue;
                }
                int debut = 0;
                while (debut < texte.Length && EstBlanc(texte[debut])) debut++;
                if (debut == texte.Length)
                {
                    AjouterNormalise(texte, stylePlain);
                    continue;
                }
                int fin = texte.Length;
                while (fin > debut && EstBlanc(texte[fin - 1])) fin--;
                if (debut > 0) AjouterNormalise(texte.Substring(0, debut), stylePlain);
                AjouterNormalise(texte.Substring(debut, fin - debut), style);
                if (fin < texte.Length) AjouterNormalise(texte.Substring(fin), stylePlain);
            }
            segments = new List<(string Texte, StyleMarkdown Style)>(normalisesAccumules.Count);
            foreach ((StringBuilder texteNormalise, StyleMarkdown styleNormalise) in normalisesAccumules)
                segments.Add((texteNormalise.ToString(), styleNormalise));
        }
        ElaguerBords(segments);
        var sb = new StringBuilder();
        var pile = new List<Marqueur>();
        for (int i = 0; i < segments.Count; i++)
        {
            (string texte, StyleMarkdown style) = segments[i];
            List<Marqueur> cible = PileCible(style, texte, cellule);
            int commun = 0;
            while (commun < pile.Count && commun < cible.Count
                   && pile[commun].Equals(cible[commun]))
                commun++;
            for (int j = pile.Count - 1; j >= commun; j--)
                sb.Append(pile[j].Fermeture);
            for (int j = commun; j < cible.Count; j++)
                sb.Append(cible[j].Ouverture);
            pile = cible;
            string rendu;
            if (style.Code && !CodeDegrade(texte, cellule))
                // En cellule, un pipe du code part en \| :
                // émis nu, il était stable chez nous (la
                // découpe suit les accents graves) mais mort
                // dehors — GFM coupe la cellule sur un pipe
                // de code non échappé. La découpe restitue
                // \| en pipe du contenu, donc l'aller-retour
                // reste stable (STY-08, push 233).
                rendu = cellule ? texte.Replace("|", "\\|") : texte;
            else if (style.Lien != null)
                rendu = EchapperEtiquette(texte, cellule);
            else
                rendu = EchapperTexte(texte, cellule);
            // Un ! collé au lien suivant se relirait comme une
            // image (![alt](url) dégradée en alt) : il part
            // échappé (fuzz v60, vérification exhaustive
            // 2026-12-11). Collé = aucune fermeture ne
            // s'interpose et le premier marqueur ouvert par
            // le segment suivant est le lien.
            if (rendu.EndsWith("!", StringComparison.Ordinal) && i + 1 < segments.Count)
            {
                List<Marqueur> suivante = PileCible(
                    segments[i + 1].Style, segments[i + 1].Texte, cellule);
                int communSuiv = 0;
                while (communSuiv < pile.Count && communSuiv < suivante.Count
                       && pile[communSuiv].Equals(suivante[communSuiv]))
                    communSuiv++;
                if (communSuiv == pile.Count && suivante.Count > communSuiv
                    && suivante[communSuiv].Ouverture == "[")
                    rendu = rendu.Substring(0, rendu.Length - 1) + "\\!";
            }
            sb.Append(rendu);
        }
        for (int j = pile.Count - 1; j >= 0; j--)
            sb.Append(pile[j].Fermeture);
        return sb.ToString();
    }

    // Élagage des espaces de bord du bloc : le parseur élague
    // les paragraphes, titres et cellules — les émettre
    // casserait la stabilité. Les segments de code gardent
    // leur contenu verbatim (leurs espaces de bord sont du
    // contenu) : l'élagage s'arrête devant eux.
    private static void ElaguerBords(List<(string Texte, StyleMarkdown Style)> segments)
    {
        while (segments.Count > 0)
        {
            (string texte, StyleMarkdown style) = segments[0];
            if (style.Code) break;
            string elague = texte.TrimStart(' ');
            if (elague.Length == 0) { segments.RemoveAt(0); continue; }
            segments[0] = (elague, style);
            break;
        }
        while (segments.Count > 0)
        {
            (string texte, StyleMarkdown style) = segments[segments.Count - 1];
            if (style.Code) break;
            string elague = texte.TrimEnd(' ');
            if (elague.Length == 0) { segments.RemoveAt(segments.Count - 1); continue; }
            segments[segments.Count - 1] = (elague, style);
            break;
        }
    }

    // Un marqueur de la pile : jetons d'ouverture et de
    // fermeture. L'identité (Equals) dit si le marqueur reste
    // ouvert entre deux segments — pour un lien, l'URL fait
    // partie de l'identité ; pour le code, la clôture
    // calculée sur le contenu du segment.
    private readonly struct Marqueur : IEquatable<Marqueur>
    {
        internal readonly string Ouverture;
        internal readonly string Fermeture;

        internal Marqueur(string ouverture, string fermeture)
        {
            Ouverture = ouverture;
            Fermeture = fermeture;
        }

        public bool Equals(Marqueur autre)
            => Ouverture == autre.Ouverture && Fermeture == autre.Fermeture;

        public override bool Equals(object? obj) => obj is Marqueur autre && Equals(autre);
        public override int GetHashCode() => Compat.HashCombine(Ouverture, Fermeture);
    }

    // Pile cible d'un segment, extérieur -> intérieur : barré,
    // emphase, lien, code. Gras+italique est UN élément de
    // pile (« *** ») : émis en « ** » puis « * », la
    // fermeture « *** » serait volée par la recherche de
    // fermeture du gras (première « ** » rencontrée =
    // fermeture italique + premier astérisque du gras) et
    // l'italique intérieur se relirait en texte littéral —
    // aller-retour instable (fuzz v60, étape 5). Le barré
    // extérieur garde « ~~a **b**~~ » stable ; l'emphase
    // d'un code survit (**`x`**) — sans elle, deux codes
    // adjacents d'emphases différentes se rendaient en
    // clôtures collées que la relecture fusionnait en un
    // seul code (fuzz v60, vérification exhaustive
    // 2026-12-11).
    private static List<Marqueur> PileCible(StyleMarkdown style, string texte, bool cellule)
    {
        var pile = new List<Marqueur>();
        if (style.Barre) pile.Add(new Marqueur("~~", "~~"));
        if (style.Gras && style.Italique) pile.Add(new Marqueur("***", "***"));
        else if (style.Gras) pile.Add(new Marqueur("**", "**"));
        else if (style.Italique) pile.Add(new Marqueur("*", "*"));
        if (style.Lien != null)
            pile.Add(new Marqueur("[", "](" + EncoderUrl(style.Lien) + ")"));
        else if (style.Code && !CodeDegrade(texte, cellule))
        {
            (string ouverture, string fermeture) = ClotureCodeInline(texte);
            pile.Add(new Marqueur(ouverture, fermeture));
        }
        return pile;
    }

    // En cellule, un code portant à la fois un accent grave
    // et un pipe dégrade en texte échappé : la découpe des
    // cellules ne suit pas les clôtures multiples.
    private static bool CodeDegrade(string texte, bool cellule)
        => cellule && texte.IndexOf('|') >= 0 && texte.IndexOf('`') >= 0;

    // Clôture d'un code inline : un accent grave de plus que
    // la plus longue suite du contenu ; bordé d'un espace
    // quand le contenu commence/finit par un accent grave ou
    // par un espace des deux côtés (le parseur retire alors
    // un espace de chaque bord). Bordure seulement si le
    // parseur la retire à la relecture (contenu non fait que
    // d'espaces) : un code tout-espaces bordé grossirait de
    // deux espaces à chaque aller-retour (fuzz v60,
    // vérification exhaustive 2026-12-11).
    private static (string Ouverture, string Fermeture) ClotureCodeInline(string texte)
    {
        int max = 0, suite = 0;
        foreach (char c in texte)
        {
            suite = c == '`' ? suite + 1 : 0;
            if (suite > max) max = suite;
        }
        string cloture = new string('`', max + 1);
        bool border = texte.Trim().Length > 0
                      && (texte.StartsWith("`", StringComparison.Ordinal)
                          || texte.EndsWith("`", StringComparison.Ordinal)
                          || (texte.StartsWith(" ", StringComparison.Ordinal)
                              && texte.EndsWith(" ", StringComparison.Ordinal)));
        return border ? (cloture + " ", " " + cloture) : (cloture, cloture);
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

    // URL émise : forme canonique — une URL racine
    // http/https sans requête ni fragment perd son slash
    // final (AbsoluteUri l'ajoute : « https://e.ca » ne doit
    // pas devenir « https://e.ca/ », même règle que le
    // correctif STY-01) ; parenthèses et espaces encodés
    // (le parseur ferme l'URL à la première parenthèse
    // fermante).
    private static string EncoderUrl(string url)
    {
        string canonique = url;
        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == "http" || uri.Scheme == "https")
            && uri.AbsolutePath == "/" && uri.Query.Length == 0 && uri.Fragment.Length == 0)
            canonique = uri.GetLeftPart(UriPartial.Authority);
        return canonique.Replace(" ", "%20").Replace("(", "%28").Replace(")", "%29");
    }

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
