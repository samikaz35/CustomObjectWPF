// CustomObjectWPF — StyledTextFlowDocument (v60, étape 3)
//
// Conversion FlowDocument <-> modèle StyledText pur
// (StyledTextParser/StyledTextSerializer, étapes 1-2) : le
// document est le moyeu des trois vues chaîne (Text,
// MarkdownText, StyledText), aucune conversion directe
// chaîne -> chaîne. La construction applique les mêmes
// conventions visuelles que MarkdownRenderer (titres gras
// 24/20/16, citation bordure gauche + italique, code Consolas
// sur fond, règle = Border de 1 px, lien bleu #0066CC) pour
// que les conversions croisées par le document restent
// cohérentes (étape 6) ; les titres 4-6 prolongent l'échelle
// (14/13/12). La lecture compare chaque run aux valeurs
// effectives de son paragraphe (GetValue sur le document
// attaché) : une balise n'est émise que pour un écart, les
// défauts ne produisent rien (spec §4).
//
// Dégradations documentées (jamais d'exception, le texte
// survit toujours) : tableau -> StyledTableau (en-tête,
// rangées, alignements ; StyledText et MarkdownText
// ré-émettent un tableau GFM) ;
// InlineUIContainer / BlockUIContainer / AnchoredBlock ->
// leur texte ; pinceau non solide -> couleur perdue ; les
// styles LOCAUX du paragraphe entier (barre d'outils sur tout
// le paragraphe : taille, police, couleur, surlignage, gras,
// italique, décorations) sont récupérés en balises sur chaque
// run (rapport v0.1.84 : « StyledText ne récupère pas les
// styles »), sauf les conventions de construction — gras+
// taille d'un titre, italique d'une citation Markdown, gras de
// l'en-tête de tableau — qui restent implicites ; une Section
// du document se lit comme une citation ;
// [code] impose police et fond de code (un [font=] ou
// [highlight=] explicite dans un [code] est ignoré à la
// construction) ; le bleu et le souligné par défaut d'un lien
// ne sont pas émis (seul un souligné local l'est).
//
// Bornes : lecture bornée à 100 000 inlines (même budget que
// le parseur) et profondeur 64 ; au-delà, le contenu restant
// est lu en texte brut. Chaque bloc est lu sous garde : un
// élément hostile ou exotique dégrade en texte au lieu de
// faire échouer la lecture entière.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;

namespace CustomObjectWPF.Model;

/// <summary>
/// Pont entre le modèle StyledText pur et le
/// <see cref="FlowDocument"/> WPF (v60, étape 3).
/// </summary>
internal static class StyledTextFlowDocument
{
    // Échelle des titres : H1-H3 = défauts MarkdownRenderer
    // (24/20/16), H4-H6 prolongent l'échelle. La lecture
    // reconnaît un titre à cette échelle + gras.
    private static readonly double[] TaillesTitres = { 24, 20, 16, 14, 13, 12 };

    private const string NomPoliceCode = "Consolas";
    private const string HexFondCodeInline = "#F0F0F0";
    private const string HexFondBlocCode = "#F5F5F5";
    private const string HexLien = "#0066CC";

    private static readonly Brush FondCodeInline = PinceauHelper.Gele(Color.FromRgb(0xF0, 0xF0, 0xF0));
    private static readonly Brush FondBlocCode = PinceauHelper.Gele(Color.FromRgb(0xF5, 0xF5, 0xF5));
    private static readonly Brush BordureCitation = PinceauHelper.Gele(Color.FromRgb(0xCC, 0xCC, 0xCC));
    private static readonly Brush FondRegle = PinceauHelper.Gele(Color.FromRgb(0xCC, 0xCC, 0xCC));
    private static readonly Brush PinceauLien = PinceauHelper.Gele(Color.FromRgb(0x00, 0x66, 0xCC));
    private static readonly FontFamily PoliceCode = new(NomPoliceCode);

    private const int ProfondeurMax = 64;
    private const int MaxInlines = 100_000;

    // ---------------------------------------------------------
    // Construction : modèle -> blocs WPF
    // ---------------------------------------------------------

    /// <summary>
    /// Construit les blocs WPF du modèle (nouveaux éléments,
    /// non attachés). Ne lève jamais : une valeur invalide
    /// (police, couleur, lien) est simplement ignorée.
    /// </summary>
    internal static List<Block> ConstruireBlocs(StyledDocument? modele)
    {
        var blocs = new List<Block>();
        if (modele == null) return blocs;
        foreach (StyledBlock bloc in modele.Blocs)
            AjouterBlocConstruit(bloc, 0, blocs);
        return blocs;
    }

    // Ajoute le(s) bloc(s) WPF d'un bloc du modèle : un seul,
    // sauf grand tableau découpé en morceaux consécutifs
    // (lot 274, même plan que MarkdownRenderer — sans quoi la
    // normalisation et les reposes reconstruiraient la table
    // géante unique que le découpage vient d'éviter).
    private static void AjouterBlocConstruit(StyledBlock bloc, int profondeur,
        List<Block> sortie)
    {
        switch (bloc)
        {
            case StyledParagraphe p:
                sortie.Add(ConstruireParagraphe(p));
                break;
            case StyledCitation citation:
            {
                var section = new Section
                {
                    FontStyle = FontStyles.Italic,
                    Margin = new Thickness(12, 0, 0, 8),
                    Padding = new Thickness(8, 0, 0, 0),
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    BorderBrush = BordureCitation
                };
                if (profondeur < ProfondeurMax)
                {
                    var internes = new List<Block>();
                    foreach (StyledBlock interne in citation.Blocs)
                        AjouterBlocConstruit(interne, profondeur + 1, internes);
                    foreach (Block interne in internes)
                        section.Blocks.Add(interne);
                }
                if (section.Blocks.Count == 0)
                    section.Blocks.Add(new Paragraph());
                sortie.Add(section);
                break;
            }
            case StyledListe liste:
                sortie.Add(ConstruireListe(liste, profondeur));
                break;
            case StyledCodeBlock code:
            {
                var para = new Paragraph
                {
                    FontFamily = PoliceCode,
                    Background = FondBlocCode,
                    Margin = new Thickness(0, 0, 0, 8),
                    Padding = new Thickness(8)
                };
                para.Inlines.Add(new Run(code.Texte ?? string.Empty));
                sortie.Add(para);
                break;
            }
            case StyledRegle:
                sortie.Add(new BlockUIContainer(new Border
                {
                    Height = 1,
                    Background = FondRegle,
                    Margin = new Thickness(0, 8, 0, 8)
                }));
                break;
            case StyledTableau tableau:
                foreach (Table morceau in ConstruireTableaux(tableau))
                    sortie.Add(morceau);
                break;
            default:
                break;
        }
    }

    // Tableau du modèle -> vrai Table WPF, mêmes conventions
    // que MarkdownRenderer (colonnes étoile égales, en-tête
    // gras sur fond de code, alignement par colonne). Sert
    // les modèles lus depuis un document et ceux parsés
    // depuis le GFM du StyledText.
    // Grand tableau : découpé en morceaux d'au plus 2 000
    // cellules, même plan et même marque de suite que
    // MarkdownRenderer (lot 274) — la relecture refusionne,
    // le modèle relu est identique au modèle construit.
    private static List<Table> ConstruireTableaux(StyledTableau tableau)
    {
        int colonnes = tableau.Entete.Count;
        int rangees = 1 + tableau.Rangees.Count;
        List<int> plan = PlanDecoupageTableau.RangeesParMorceau(colonnes, rangees);
        var morceaux = new List<Table>(plan.Count);
        int indexRangee = 0;
        for (int m = 0; m < plan.Count; m++)
        {
            bool premier = m == 0;
            bool dernier = m == plan.Count - 1;
            var wpf = new Table
            {
                CellSpacing = 0,
                // Grille continue entre morceaux, comme
                // MarkdownRenderer : bordure haute seulement
                // sur le premier, marge basse seulement sur
                // le dernier ; morceau unique = valeurs
                // d'origine exactes.
                BorderThickness = new Thickness(1, premier ? 1 : 0, 0, 0),
                BorderBrush = BordureCitation,
                Margin = new Thickness(0, 0, 0, dernier ? 8 : 0),
                // Épinglage d'héritage (push 236, levier build
                // STY-15) : même convention que
                // MarkdownRenderer — Left posé une fois sur le
                // Table, les paragraphes de cellule Gauche ne
                // portent plus de local ; la lecture lit la
                // valeur effective.
                TextAlignment = TextAlignment.Left
            };
            for (int c = 0; c < colonnes; c++)
                wpf.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
            // Groupe construit détaché, ajouté en dernier
            // (push 237, même levier build STY-15 que
            // MarkdownRenderer) : structure identique, une
            // seule notification Table au lieu d'une par
            // rangée.
            var groupe = new TableRowGroup();
            for (int r = 0; r < plan[m]; r++, indexRangee++)
            {
                groupe.Rows.Add(indexRangee == 0
                    ? ConstruireRangee(tableau.Entete, tableau, entete: true)
                    : ConstruireRangee(tableau.Rangees[indexRangee - 1], tableau, entete: false));
            }
            wpf.RowGroups.Add(groupe);
            if (!premier) MarkdownRenderer.MarquerSuiteTableau(wpf);
            morceaux.Add(wpf);
        }
        return morceaux;
    }

    private static TableRow ConstruireRangee(
        List<List<StyledInline>> cellules, StyledTableau tableau, bool entete)
    {
        var rangee = new TableRow();
        int colonnes = tableau.Entete.Count;
        for (int c = 0; c < colonnes; c++)
        {
            // Push 236 (levier build STY-15) : Margin = 0
            // est le défaut de Paragraph et Left arrive
            // par l'épinglage du Table — aucun local posé
            // pour ces valeurs effectives identiques.
            var para = new Paragraph();
            if (entete) para.FontWeight = FontWeights.Bold;
            StyledAlignement alignement =
                c < tableau.Alignements.Count ? tableau.Alignements[c] : StyledAlignement.Gauche;
            if (alignement != StyledAlignement.Gauche)
                para.TextAlignment = VersAlignement(alignement);
            if (c < cellules.Count) AjouterInlines(para.Inlines, cellules[c]);
            var cellule = new TableCell(para)
            {
                Padding = new Thickness(6, 3, 6, 3),
                BorderThickness = new Thickness(0, 0, 1, 1),
                BorderBrush = BordureCitation
            };
            if (entete) cellule.Background = FondBlocCode;
            rangee.Cells.Add(cellule);
        }
        return rangee;
    }

    private static Paragraph ConstruireParagraphe(StyledParagraphe p)
    {
        var para = new Paragraph { TextAlignment = VersAlignement(p.Alignement) };
        if (p.NiveauTitre >= 1 && p.NiveauTitre <= 6)
        {
            para.FontWeight = FontWeights.Bold;
            para.FontSize = TaillesTitres[p.NiveauTitre - 1];
            para.Margin = new Thickness(0, p.NiveauTitre == 1 ? 12 : 10, 0, 4);
        }
        else
        {
            para.Margin = new Thickness(0, 0, 0, 8);
        }
        AjouterInlines(para.Inlines, p.Inlines);
        return para;
    }

    private static List ConstruireListe(StyledListe liste, int profondeur)
    {
        var wpf = new List
        {
            MarkerStyle = liste.Ordonnee ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc
        };
        foreach (StyledItem item in liste.Items)
        {
            var para = new Paragraph();
            AjouterInlines(para.Inlines, item.Inlines);
            var element = new ListItem(para);
            if (profondeur < ProfondeurMax)
            {
                foreach (StyledListe sous in item.SousListes)
                    element.Blocks.Add(ConstruireListe(sous, profondeur + 1));
            }
            wpf.ListItems.Add(element);
        }
        return wpf;
    }

    private static void AjouterInlines(InlineCollection cible, List<StyledInline> inlines)
    {
        foreach (StyledInline inline in inlines)
        {
            if (inline is StyledRun run)
            {
                if (run.Texte.Length == 0) continue;
                cible.Add(ConstruireRun(run));
            }
            else
            {
                cible.Add(new LineBreak());
            }
        }
    }

    private static Inline ConstruireRun(StyledRun run)
    {
        StyledStyle s = run.Style;
        var wpf = new Run(run.Texte);
        if (s.Gras) wpf.FontWeight = FontWeights.Bold;
        if (s.Italique) wpf.FontStyle = FontStyles.Italic;
        if (s.Souligne || s.Barre)
        {
            var decorations = new TextDecorationCollection();
            if (s.Souligne) decorations.Add(TextDecorations.Underline[0]);
            if (s.Barre) decorations.Add(TextDecorations.Strikethrough[0]);
            wpf.TextDecorations = decorations;
        }
        if (s.Position == StyledPosition.Exposant)
            wpf.BaselineAlignment = BaselineAlignment.Superscript;
        else if (s.Position == StyledPosition.Indice)
            wpf.BaselineAlignment = BaselineAlignment.Subscript;
        if (s.Code)
        {
            // [code] impose police et fond de code : un
            // [font=]/[highlight=] explicite dans le même run
            // est ignoré (documenté), la forme canonique relue
            // ne porte que [code].
            wpf.FontFamily = PoliceCode;
            wpf.Background = FondCodeInline;
        }
        else
        {
            // F06 : même validation qu'au parseur — un modèle
            // construit autrement ne doit pas non plus faire
            // charger une police par URI au rendu.
            if (s.Police != null && BornesSecurite.NomPoliceSur(s.Police))
            {
                try { wpf.FontFamily = new FontFamily(s.Police.Trim()); }
                catch (Exception) { /* nom invalide : police par défaut */ }
            }
            if (s.Surlignage != null && EssayerPinceau(s.Surlignage, out Brush? fond))
                wpf.Background = fond;
        }
        if (s.Taille.HasValue && Compat.EstFini(s.Taille.Value))
            wpf.FontSize = Compat.Borner(s.Taille.Value, 0.1, 100_000);
        Brush? couleur = null;
        if (s.Couleur != null && EssayerPinceau(s.Couleur, out Brush? pinceau))
            couleur = pinceau;
        if (s.Lien != null
            && Uri.TryCreate(s.Lien, UriKind.Absolute, out Uri? uri)
            && EstSchemaAutorise(uri))
        {
            var lien = new Hyperlink(wpf)
            {
                NavigateUri = uri,
                Foreground = couleur ?? PinceauLien,
                ToolTip = uri.AbsoluteUri
            };
            // Aucun handler par lien : ce document ne vit que
            // dans la surface de RichTextBoxCustom, dont
            // l'entonnoir unique traite le clic (validation au
            // clic -> LinkClicked -> ouverture si non annulée).
            // Un handler par lien poserait Handled avant le
            // contrôle et LinkClicked ne partirait jamais.
            return lien;
        }
        if (couleur != null) wpf.Foreground = couleur;
        return wpf;
    }

    private static TextAlignment VersAlignement(StyledAlignement alignement) => alignement switch
    {
        StyledAlignement.Centre => TextAlignment.Center,
        StyledAlignement.Droite => TextAlignment.Right,
        StyledAlignement.Justifie => TextAlignment.Justify,
        _ => TextAlignment.Left,
    };

    private static bool EstSchemaAutorise(Uri uri)
        => uri.Scheme is "http" or "https" or "mailto";

    private static bool EssayerPinceau(string hex, out Brush? pinceau)
    {
        pinceau = null;
        if (!EssayerCouleur(hex, out Color couleur)) return false;
        pinceau = PinceauHelper.Gele(couleur);
        return true;
    }

    // Hex canonique du modèle : #RRGGBB ou #AARRGGBB.
    private static bool EssayerCouleur(string? hex, out Color couleur)
    {
        couleur = default;
        if (hex == null || hex.Length < 2 || hex[0] != '#') return false;
        string chiffres = hex.Substring(1);
        try
        {
            if (chiffres.Length == 6)
            {
                couleur = Color.FromRgb(
                    Convert.ToByte(chiffres.Substring(0, 2), 16),
                    Convert.ToByte(chiffres.Substring(2, 2), 16),
                    Convert.ToByte(chiffres.Substring(4, 2), 16));
                return true;
            }
            if (chiffres.Length == 8)
            {
                couleur = Color.FromArgb(
                    Convert.ToByte(chiffres.Substring(0, 2), 16),
                    Convert.ToByte(chiffres.Substring(2, 2), 16),
                    Convert.ToByte(chiffres.Substring(4, 2), 16),
                    Convert.ToByte(chiffres.Substring(6, 2), 16));
                return true;
            }
        }
        catch (Exception)
        {
            return false;
        }
        return false;
    }

    // ---------------------------------------------------------
    // Lecture : document -> modèle
    // ---------------------------------------------------------

    private sealed class EtatLecture
    {
        internal int InlinesRestants = MaxInlines;
        internal bool BudgetEpuise => InlinesRestants <= 0;
    }

    // Valeurs effectives du paragraphe : la référence des
    // écarts émis en balises.
    private sealed class DefautsParagraphe
    {
        internal bool Gras;
        internal bool Italique;
        internal string? Police;
        internal double Taille;
        internal string? Couleur;
        internal string? Surlignage;
        internal bool Souligne;
        internal bool Barre;
        // Valeurs LOCALES du paragraphe (rapport v0.1.84) :
        // appliquer la barre d'outils à tout un paragraphe pose
        // la propriété sur le Paragraph, pas sur les runs — sans
        // ces lectures, l'écart run/paragraphe valait zéro et
        // StyledText/MarkdownText perdaient le style entier.
        // Null = aucun local (héritage seul, rien à émettre).
        internal bool? GrasLocal;
        internal bool? ItaliqueLocal;
        internal string? PoliceLocale;
        internal double? TailleLocale;
        internal string? CouleurLocale;
        internal string? SurlignageLocal;
        internal bool? SouligneLocal;
        internal bool? BarreLocal;
    }

    /// <summary>
    /// Lit le modèle du document (attaché de préférence : les
    /// valeurs héritées se résolvent par GetValue). Ne lève
    /// jamais : un bloc illisible dégrade en texte.
    /// </summary>
    internal static StyledDocument LireModele(FlowDocument? document)
    {
        var modele = new StyledDocument();
        if (document == null) return modele;
        var etat = new EtatLecture();
        try
        {
            LireBlocs(document.Blocks, modele.Blocs, 0, etat);
        }
        catch (Exception)
        {
            // Repli : le texte entier en un paragraphe — la
            // lecture d'une vue ne doit jamais planter.
            modele.Blocs.Clear();
            string texte = TexteDegrade(document);
            if (texte.Trim().Length > 0)
                modele.Blocs.Add(ParagrapheTexte(texte));
        }
        return modele;
    }

    /// <summary>
    /// Égalité structurelle de deux modèles (push 234,
    /// STY-08) : les sérialisations StyledText et MarkdownText
    /// sont perteuses (dégradation code→texte échappé en
    /// cellule, styles non exprimables), donc
    /// deux documents différents peuvent partager la même
    /// chaîne canonique. Le court-circuit « même contenu :
    /// aucun remplacement » des poses chaîne ne peut pas
    /// conclure sur la seule chaîne : il exige aussi des
    /// modèles égaux, comparés ici bloc par bloc (type,
    /// titre, alignement, texte et style de chaque run —
    /// Style.Equals inclut Code, la face qui distinguait
    /// les deux documents du journal 268).
    /// </summary>
    internal static bool ModelesEgaux(StyledDocument? a, StyledDocument? b)
    {
        if (a == null || b == null) return a == b;
        return BlocsEgaux(a.Blocs, b.Blocs);
    }

    /// <summary>
    /// Égalité de modèles après normalisation symétrique
    /// (push 235, STY-10) : le modèle du document vivant est
    /// relu sur un document hébergé (valeurs effectives
    /// résolues par l'arbre du contrôle, valeurs locales
    /// restaurées par les Undo/Redo natifs), celui de la
    /// pose sur un document détaché construit par le
    /// renderer — les deux lectures ne normalisent pas
    /// pareil et une pose équivalente pouvait être jugée
    /// différente (unité Undo fantôme au journal 269). Les
    /// deux modèles repassent donc par le même pipeline
    /// détaché (ConstruireBlocs puis LireModele) avant
    /// comparaison : même construction, mêmes défauts, même
    /// lecture. Le code survit à la normalisation
    /// (ConstruireRun pose Consolas + fond de code,
    /// LireStyleRun relit Code) : la dégradation
    /// code→texte de STY-08 reste détectée et le code+pipe
    /// GFM du push 233 garde des modèles égaux. Un échec de
    /// normalisation retombe sur la comparaison directe du
    /// push 234.
    /// </summary>
    internal static bool ModelesEgauxNormalises(StyledDocument? a, StyledDocument? b)
    {
        // Chemin direct d'abord (push 236, STY-11) :
        // NormaliserModele est une fonction déterministe du
        // modèle (même construction, même lecture) — des
        // modèles directement égaux donnent des modèles
        // normalisés égaux, donc le verdict est identique
        // sans payer les deux constructions détachées.
        // C'est le cas des reposes canoniques (géant et
        // budget de STY-11 : la normalisation des deux
        // modèles de 120 000 inlines coûtait ~5 s et
        // ~260 Mio au journal 270). Modèles directs
        // différents : la normalisation décide, comme au
        // push 235 (asymétrie de lecture STY-10,
        // dégradation STY-08 préservée par la
        // normalisation).
        if (ModelesEgaux(a, b)) return true;
        try
        {
            if (ModelesEgaux(NormaliserModele(a), NormaliserModele(b)))
                return true;
            // Égalité modulo dégradation D2 (STY-25, journal
            // 273) : StyledText ne représente pas les
            // tableaux — reposer la vue StyledText d'un
            // document tableau opposait le StyledTableau relu
            // aux paragraphes dégradés parsés, la porte
            // jugeait « différent » et le remplacement
            // détruisait le tableau (zoom et aperçu fautifs
            // en aval). Les portes d'appel exigent déjà
            // l'égalité des chaînes canoniques : deux
            // modèles qui ne diffèrent que par un tableau
            // contre sa dégradation texte-seul sont le même
            // contenu pour la vue posée, le document riche
            // survit à la repose de sa propre vue.
            // Push 240 (STY-08, journal 274) : la
            // dégradation ne ponte qu'un tableau contre sa
            // forme texte-seul — exactement un des deux
            // modèles porte un StyledTableau. Dégrader les
            // deux côtés quand les deux portent un tableau
            // effaçait les différences internes aux
            // cellules (TexteCelluleDegradee perd tous les
            // styles) : la repose MarkdownText de la
            // canonique dégradée « | x\`y\|z | » jugeait le
            // modèle vivant (cellule code, Run Consolas)
            // égal au modèle parsé (cellule texte échappé)
            // et le code survivait à tort. Deux tableaux se
            // comparent cellule à cellule (comparaison
            // normalisée ci-dessus) ; aucun tableau des
            // deux côtés, DegraderTableaux serait
            // l'identité et le verdict est déjà rendu.
            // Depuis le rapport v0.1.84, StyledText émet et
            // relit le tableau en GFM : la repose de sa
            // propre vue oppose tableau à tableau (égalité
            // directe/normalisée). Le pont « exactement un
            // côté » ne sert plus qu'aux anciennes chaînes
            // dégradées D2 reposées telles quelles.
            if (ContientTableau(a) == ContientTableau(b))
                return false;
            return ModelesEgaux(
                NormaliserModele(DegraderTableaux(a)),
                NormaliserModele(DegraderTableaux(b)));
        }
        catch (Exception)
        {
            return ModelesEgaux(a, b);
        }
    }

    // Un StyledTableau quelque part dans le modèle,
    // citations dépliées (même récursion que
    // DegraderBloc : un tableau en citation dégrade
    // aussi en paragraphe texte-seul).
    private static bool ContientTableau(StyledDocument? modele)
    {
        if (modele == null) return false;
        foreach (StyledBlock bloc in modele.Blocs)
            if (BlocContientTableau(bloc)) return true;
        return false;
    }

    private static bool BlocContientTableau(StyledBlock bloc)
    {
        switch (bloc)
        {
            case StyledTableau:
                return true;
            case StyledCitation citation:
                foreach (StyledBlock interne in citation.Blocs)
                    if (BlocContientTableau(interne)) return true;
                return false;
            default:
                return false;
        }
    }

    // Dégrade chaque StyledTableau en le paragraphe que
    // produisait l'ancienne forme dégradée D2
    // (cellules jointes par un espace, rangées par un saut
    // de ligne, styles perdus, rangées vides omises — même
    // texte que EcrireRangeeTableau du sérialiseur, relu
    // sans échappement). Récursif dans les citations.
    private static StyledDocument? DegraderTableaux(StyledDocument? modele)
    {
        if (modele == null) return null;
        var copie = new StyledDocument();
        foreach (StyledBlock bloc in modele.Blocs)
            copie.Blocs.Add(DegraderBloc(bloc));
        return copie;
    }

    private static StyledBlock DegraderBloc(StyledBlock bloc)
    {
        switch (bloc)
        {
            case StyledTableau tableau:
            {
                var paragraphe = new StyledParagraphe();
                bool premiere = true;
                void Rangee(List<List<StyledInline>> cellules)
                {
                    var sb = new StringBuilder();
                    foreach (List<StyledInline> cellule in cellules)
                    {
                        string texte = TexteCelluleDegradee(cellule);
                        if (texte.Length == 0) continue;
                        if (sb.Length > 0) sb.Append(' ');
                        sb.Append(texte);
                    }
                    if (sb.Length == 0) return;
                    if (!premiere)
                        paragraphe.Inlines.Add(StyledInline.SautDeLigne);
                    paragraphe.Inlines.Add(
                        new StyledRun(sb.ToString(), new StyledStyle()));
                    premiere = false;
                }
                Rangee(tableau.Entete);
                foreach (List<List<StyledInline>> rangee in tableau.Rangees)
                    Rangee(rangee);
                return paragraphe;
            }
            case StyledCitation citation:
            {
                var copie = new StyledCitation();
                foreach (StyledBlock interne in citation.Blocs)
                    copie.Blocs.Add(DegraderBloc(interne));
                return copie;
            }
            default:
                return bloc;
        }
    }

    private static string TexteCelluleDegradee(List<StyledInline> cellule)
    {
        var sb = new StringBuilder();
        foreach (StyledInline inline in cellule)
        {
            if (inline is StyledRun run)
            {
                sb.Append(run.Texte
                    .Replace("\r\n", " ")
                    .Replace('\n', ' ')
                    .Replace('\r', ' '));
            }
            else
            {
                sb.Append(' ');
            }
        }
        return sb.ToString().Trim();
    }

    // Repasse un modèle par le pipeline détaché
    // construction → lecture : le modèle rendu est celui
    // que LireModele produit pour un document construit
    // par ConstruireBlocs, jamais hébergé.
    private static StyledDocument? NormaliserModele(StyledDocument? modele)
    {
        if (modele == null) return null;
        var document = new FlowDocument();
        foreach (Block bloc in ConstruireBlocs(modele))
            document.Blocks.Add(bloc);
        if (document.Blocks.Count == 0)
            document.Blocks.Add(new Paragraph());
        return LireModele(document);
    }

    private static bool BlocsEgaux(List<StyledBlock> a, List<StyledBlock> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (!BlocEgal(a[i], b[i])) return false;
        return true;
    }

    private static bool BlocEgal(StyledBlock a, StyledBlock b)
    {
        switch (a)
        {
            case StyledParagraphe pa:
                return b is StyledParagraphe pb
                    && pa.NiveauTitre == pb.NiveauTitre
                    && pa.Alignement == pb.Alignement
                    && InlinesEgales(pa.Inlines, pb.Inlines);
            case StyledCitation ca:
                return b is StyledCitation cb && BlocsEgaux(ca.Blocs, cb.Blocs);
            case StyledListe la:
            {
                if (b is not StyledListe lb || la.Ordonnee != lb.Ordonnee
                    || la.Items.Count != lb.Items.Count) return false;
                for (int i = 0; i < la.Items.Count; i++)
                {
                    StyledItem ia = la.Items[i], ib = lb.Items[i];
                    if (!InlinesEgales(ia.Inlines, ib.Inlines)
                        || ia.SousListes.Count != ib.SousListes.Count) return false;
                    for (int j = 0; j < ia.SousListes.Count; j++)
                        if (!BlocEgal(ia.SousListes[j], ib.SousListes[j])) return false;
                }
                return true;
            }
            case StyledCodeBlock ka:
                return b is StyledCodeBlock kb
                    && string.Equals(ka.Texte, kb.Texte, StringComparison.Ordinal);
            case StyledRegle:
                return b is StyledRegle;
            case StyledTableau ta:
            {
                if (b is not StyledTableau tb) return false;
                if (ta.Alignements.Count != tb.Alignements.Count) return false;
                for (int i = 0; i < ta.Alignements.Count; i++)
                    if (ta.Alignements[i] != tb.Alignements[i]) return false;
                if (!CellulesEgales(ta.Entete, tb.Entete)) return false;
                if (ta.Rangees.Count != tb.Rangees.Count) return false;
                for (int i = 0; i < ta.Rangees.Count; i++)
                    if (!CellulesEgales(ta.Rangees[i], tb.Rangees[i])) return false;
                return true;
            }
            default:
                return a.GetType() == b.GetType();
        }
    }

    private static bool CellulesEgales(
        List<List<StyledInline>> a, List<List<StyledInline>> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (!InlinesEgales(a[i], b[i])) return false;
        return true;
    }

    private static bool InlinesEgales(List<StyledInline> a, List<StyledInline> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] is StyledRun ra)
            {
                if (b[i] is not StyledRun rb) return false;
                if (!string.Equals(ra.Texte, rb.Texte, StringComparison.Ordinal)
                    || !ra.Style.Equals(rb.Style)) return false;
            }
            else if (b[i] is StyledRun) return false;
        }
        return true;
    }

    private static void LireBlocs(
        BlockCollection blocs, List<StyledBlock> sortie, int profondeur, EtatLecture etat)
    {
        StyledCitation? citationSignature = null;
        foreach (Block bloc in blocs)
        {
            try
            {
                if (etat.BudgetEpuise)
                {
                    string texte = TexteDegrade(bloc);
                    if (texte.Trim().Length > 0)
                        sortie.Add(ParagrapheTexte(texte));
                    citationSignature = null;
                    continue;
                }
                switch (bloc)
                {
                    case Paragraph p:
                    {
                        List<StyledBlock> lus = LireParagraphe(p, etat, out bool signatureCitation);
                        if (lus.Count == 0) { citationSignature = null; break; }
                        if (signatureCitation && lus.TrueForAll(b => b is StyledParagraphe))
                        {
                            // Paragraphes de citation consécutifs
                            // (rendu Markdown) : une seule citation.
                            if (citationSignature == null)
                            {
                                citationSignature = new StyledCitation();
                                sortie.Add(citationSignature);
                            }
                            foreach (StyledBlock interne in lus)
                                citationSignature.Blocs.Add(interne);
                        }
                        else
                        {
                            foreach (StyledBlock lu in lus) sortie.Add(lu);
                            citationSignature = null;
                        }
                        break;
                    }
                    case List liste:
                        sortie.Add(LireListe(liste, profondeur, etat));
                        citationSignature = null;
                        break;
                    case Section section:
                    {
                        var citation = new StyledCitation();
                        if (profondeur < ProfondeurMax)
                            LireBlocs(section.Blocks, citation.Blocs, profondeur + 1, etat);
                        if (citation.Blocs.Count == 0)
                        {
                            string texte = TexteDegrade(section);
                            if (texte.Trim().Length > 0)
                                citation.Blocs.Add(ParagrapheTexte(texte));
                        }
                        if (citation.Blocs.Count > 0) sortie.Add(citation);
                        citationSignature = null;
                        break;
                    }
                    case Table table:
                    {
                        // Morceau de suite d'un grand tableau
                        // découpé (lot 274) : ses rangées
                        // rejoignent le tableau qui le précède
                        // immédiatement, sans en-tête propre —
                        // le modèle relu est le tableau entier,
                        // l'aller-retour MarkdownText réémet un
                        // seul tableau GFM. Sans tableau
                        // précédent (morceau déplacé par une
                        // édition), lecture ordinaire : contenu
                        // intact, première rangée en en-tête.
                        if (MarkdownRenderer.EstSuiteTableau(table)
                            && sortie.Count > 0
                            && sortie[sortie.Count - 1] is StyledTableau precedent)
                        {
                            LireTableau(table, etat, precedent);
                        }
                        else
                        {
                            StyledTableau? lu = LireTableau(table, etat);
                            if (lu != null) sortie.Add(lu);
                        }
                        citationSignature = null;
                        break;
                    }
                    case BlockUIContainer conteneur:
                        if (conteneur.Child is Border)
                        {
                            sortie.Add(new StyledRegle());
                        }
                        else
                        {
                            string texte = TexteDegrade(conteneur);
                            if (texte.Trim().Length > 0)
                                sortie.Add(ParagrapheTexte(texte));
                        }
                        citationSignature = null;
                        break;
                    default:
                    {
                        string texte = TexteDegrade(bloc);
                        if (texte.Trim().Length > 0)
                            sortie.Add(ParagrapheTexte(texte));
                        citationSignature = null;
                        break;
                    }
                }
            }
            catch (Exception)
            {
                // Bloc hostile/illisible : son texte seul.
                try
                {
                    string texte = TexteDegrade(bloc);
                    if (texte.Trim().Length > 0)
                        sortie.Add(ParagrapheTexte(texte));
                }
                catch (Exception)
                {
                    // Même le texte est illisible : bloc abandonné,
                    // le reste du document se lit.
                }
                citationSignature = null;
            }
        }
    }

    // Rend 0..n blocs : un paragraphe du document peut se
    // découper en plusieurs paragraphes du modèle (sauts
    // consécutifs, voir plus bas).
    private static List<StyledBlock> LireParagraphe(
        Paragraph p, EtatLecture etat, out bool signatureCitation)
    {
        signatureCitation = EstSignatureCitation(p);
        DefautsParagraphe defauts = LireDefauts(p);
        if (EstBlocCode(p, defauts))
        {
            string texte = LireTexteCode(p);
            return new List<StyledBlock> { new StyledCodeBlock { Texte = texte } };
        }
        int niveauTitre = DetecterTitre(defauts);
        // Conventions de construction, pas des styles à émettre :
        // gras + taille d'échelle d'un titre, italique d'une
        // citation Markdown (bordure gauche + FontStyle local).
        if (niveauTitre > 0)
        {
            defauts.GrasLocal = null;
            defauts.TailleLocale = null;
        }
        if (signatureCitation) defauts.ItaliqueLocal = null;
        var paragraphe = new StyledParagraphe
        {
            NiveauTitre = niveauTitre,
            Alignement = DepuisAlignement(p.TextAlignment)
        };
        LireInlines(p.Inlines, defauts, lien: null, profondeur: 0, etat,
            paragraphe.Inlines, titre: niveauTitre > 0);
        ElaguerSauts(paragraphe.Inlines);
        if (paragraphe.Inlines.Count == 0) return new List<StyledBlock>();
        bool queDuBlanc = true;
        foreach (StyledInline inline in paragraphe.Inlines)
        {
            if (inline is StyledRun r && r.Texte.Trim().Length > 0)
            {
                queDuBlanc = false;
                break;
            }
        }
        if (queDuBlanc) return new List<StyledBlock>();
        // Sauts consécutifs (double Shift+Entrée, \n\n dans
        // un Run) : le modèle ne les porte pas — la forme
        // canonique les émettrait en \n\n, relu comme une
        // séparation de paragraphes, et le document relu
        // changerait de structure. Decoupage en paragraphes
        // de mêmes propriétés, comme le parseur StyledText
        // (fuzz v60, vérification exhaustive 2026-12-11).
        var morceaux = new List<StyledBlock>();
        foreach (StyledParagraphe morceau in DecouperSautsConsecutifs(paragraphe))
            morceaux.Add(morceau);
        return morceaux;
    }

    // Découpe un paragraphe du modèle à chaque suite de
    // sauts consécutifs (>= 2) : chaque morceau garde le
    // niveau de titre et l'alignement, les sauts de tête et
    // de queue de chaque morceau sont élagués, un morceau
    // sans texte visible est abandonné.
    private static List<StyledParagraphe> DecouperSautsConsecutifs(StyledParagraphe source)
    {
        var morceaux = new List<StyledParagraphe>();
        var courant = new List<StyledInline>();
        void Fermer()
        {
            ElaguerSauts(courant);
            ElaguerEspacesDeBord(courant);
            bool visible = false;
            foreach (StyledInline inline in courant)
            {
                if (inline is StyledRun r && r.Texte.Trim().Length > 0) { visible = true; break; }
            }
            if (visible)
            {
                morceaux.Add(new StyledParagraphe
                {
                    NiveauTitre = source.NiveauTitre,
                    Alignement = source.Alignement,
                    Inlines = new List<StyledInline>(courant)
                });
            }
            courant.Clear();
        }
        int sauts = 0;
        foreach (StyledInline inline in source.Inlines)
        {
            if (ReferenceEquals(inline, StyledInline.SautDeLigne))
            {
                sauts++;
                if (sauts >= 2) { Fermer(); sauts = 0; continue; }
                courant.Add(inline);
                continue;
            }
            sauts = 0;
            courant.Add(inline);
        }
        Fermer();
        return morceaux;
    }

    // Miroir de l'élagage du parseur StyledText : les
    // espaces de bord d'un paragraphe sont irreprésentables
    // en forme canonique (consommés par la séparation de
    // blocs à la relecture) — le modèle lu du document les
    // élague aussi, sinon document -> chaîne -> document
    // changerait le texte (fuzz v60, vérification
    // exhaustive 2026-12-11).
    private static void ElaguerEspacesDeBord(List<StyledInline> inlines)
    {
        while (inlines.Count > 0 && inlines[0] is StyledRun premier)
        {
            string elague = premier.Texte.TrimStart(' ', '\t');
            if (elague.Length == premier.Texte.Length) break;
            if (elague.Length == 0) { inlines.RemoveAt(0); ElaguerSauts(inlines); continue; }
            inlines[0] = new StyledRun(elague, premier.Style);
            break;
        }
        while (inlines.Count > 0 && inlines[inlines.Count - 1] is StyledRun dernier)
        {
            string elague = dernier.Texte.TrimEnd(' ', '\t');
            if (elague.Length == dernier.Texte.Length) break;
            if (elague.Length == 0)
            {
                inlines.RemoveAt(inlines.Count - 1);
                ElaguerSauts(inlines);
                continue;
            }
            inlines[inlines.Count - 1] = new StyledRun(elague, dernier.Style);
            break;
        }
    }

    private static StyledListe LireListe(List liste, int profondeur, EtatLecture etat)
    {
        var modele = new StyledListe
        {
            Ordonnee = liste.MarkerStyle == TextMarkerStyle.Decimal
        };
        foreach (ListItem element in liste.ListItems)
        {
            var item = new StyledItem();
            bool premierParagraphe = true;
            foreach (Block bloc in element.Blocks)
            {
                try
                {
                    switch (bloc)
                    {
                        case Paragraph p:
                        {
                            DefautsParagraphe defauts = LireDefauts(p);
                            var inlines = new List<StyledInline>();
                            LireInlines(p.Inlines, defauts, lien: null, 0, etat, inlines);
                            ElaguerSauts(inlines);
                            if (inlines.Count == 0) break;
                            if (!premierParagraphe)
                                item.Inlines.Add(StyledInline.SautDeLigne);
                            item.Inlines.AddRange(inlines);
                            premierParagraphe = false;
                            break;
                        }
                        case List sous when profondeur < ProfondeurMax:
                            item.SousListes.Add(LireListe(sous, profondeur + 1, etat));
                            break;
                        default:
                        {
                            string texte = TexteDegrade(bloc).Trim();
                            if (texte.Length > 0)
                            {
                                if (!premierParagraphe)
                                    item.Inlines.Add(StyledInline.SautDeLigne);
                                item.Inlines.Add(new StyledRun(texte, new StyledStyle()));
                                premierParagraphe = false;
                            }
                            break;
                        }
                    }
                }
                catch (Exception)
                {
                    // Bloc d'item illisible : abandonné, l'item survit.
                }
            }
            ElaguerSauts(item.Inlines);
            modele.Items.Add(item);
        }
        return modele;
    }

    // Tableau -> StyledTableau : première rangée = en-tête,
    // alignements lus sur ses paragraphes, cellules lues en
    // inlines stylés (gras/liens/code survivent pour
    // MarkdownText et pour le GFM du StyledText).
    // Rangées ramenées au nombre de colonnes de l'en-tête
    // (complétées/tronquées) ; cellules bornées à 20 000
    // comme le rendu. Un tableau sans rangée ne produit rien.
    private const int CellulesMaxLecture = 20_000;

    // suiteDe non nul : lecture d'un morceau de suite
    // (lot 274) — toutes les rangées sont des rangées de
    // corps du tableau précédent, le plafond de cellules
    // compte le tableau entier déjà lu, aucun en-tête relu.
    private static StyledTableau? LireTableau(Table table, EtatLecture etat,
        StyledTableau? suiteDe = null)
    {
        var modele = suiteDe ?? new StyledTableau();
        int cellulesLues = suiteDe == null
            ? 0
            : modele.Entete.Count * (1 + modele.Rangees.Count);
        bool premiere = suiteDe == null;
        foreach (TableRowGroup groupe in table.RowGroups)
        {
            foreach (TableRow rangee in groupe.Rows)
            {
                var cellules = new List<List<StyledInline>>();
                foreach (TableCell cellule in rangee.Cells)
                {
                    cellules.Add(LireCellule(cellule, etat, entete: premiere));
                    cellulesLues++;
                }
                if (premiere)
                {
                    if (cellules.Count == 0) return null;
                    modele.Entete = cellules;
                    foreach (TableCell cellule in rangee.Cells)
                        modele.Alignements.Add(LireAlignementCellule(cellule));
                    premiere = false;
                }
                else
                {
                    while (cellules.Count < modele.Entete.Count)
                        cellules.Add(new List<StyledInline>());
                    if (cellules.Count > modele.Entete.Count)
                        cellules.RemoveRange(modele.Entete.Count,
                            cellules.Count - modele.Entete.Count);
                    modele.Rangees.Add(cellules);
                }
                if (cellulesLues >= CellulesMaxLecture || etat.BudgetEpuise) break;
            }
            if (cellulesLues >= CellulesMaxLecture || etat.BudgetEpuise) break;
        }
        return premiere ? null : modele;
    }

    private static StyledAlignement LireAlignementCellule(TableCell cellule)
    {
        foreach (Block bloc in cellule.Blocks)
        {
            if (bloc is Paragraph p) return DepuisAlignement(p.TextAlignment);
        }
        return StyledAlignement.Gauche;
    }

    // Inlines d'une cellule : paragraphes lus avec leurs
    // défauts (l'en-tête gras devient le défaut, aucun gras
    // émis), paragraphes multiples joints par un saut de
    // ligne, blocs exotiques dégradés en texte.
    private static List<StyledInline> LireCellule(TableCell cellule, EtatLecture etat, bool entete = false)
    {
        var inlines = new List<StyledInline>();
        bool premier = true;
        foreach (Block bloc in cellule.Blocks)
        {
            try
            {
                if (bloc is Paragraph p)
                {
                    DefautsParagraphe defauts = LireDefauts(p, enteteTableau: entete);
                    var lus = new List<StyledInline>();
                    LireInlines(p.Inlines, defauts, lien: null, 0, etat, lus);
                    ElaguerSauts(lus);
                    if (lus.Count == 0) continue;
                    if (!premier) inlines.Add(StyledInline.SautDeLigne);
                    inlines.AddRange(lus);
                    premier = false;
                }
                else
                {
                    string texte = TexteDegrade(bloc).Trim();
                    if (texte.Length == 0) continue;
                    if (!premier) inlines.Add(StyledInline.SautDeLigne);
                    AjouterTexteAvecSauts(inlines, texte, new StyledStyle());
                    premier = false;
                }
            }
            catch (Exception)
            {
                // Bloc de cellule illisible : abandonné, la
                // cellule survit.
            }
        }
        ElaguerSauts(inlines);
        return inlines;
    }

    private static void LireInlines(
        InlineCollection inlines,
        DefautsParagraphe defauts,
        string? lien,
        int profondeur,
        EtatLecture etat,
        List<StyledInline> sortie,
        bool titre = false)
    {
        foreach (Inline inline in inlines)
        {
            if (etat.BudgetEpuise)
            {
                string texte = TexteDegrade(inline).Trim();
                if (texte.Length > 0)
                    AjouterRunModele(sortie, texte, new StyledStyle { Lien = lien });
                continue;
            }
            try
            {
                switch (inline)
                {
                    case Run run:
                    {
                        etat.InlinesRestants--;
                        StyledStyle style = LireStyleRun(run, defauts, lien, titre);
                        AjouterTexteAvecSauts(sortie, run.Text ?? string.Empty, style);
                        break;
                    }
                    case LineBreak:
                        etat.InlinesRestants--;
                        sortie.Add(StyledInline.SautDeLigne);
                        break;
                    case Hyperlink hyperlien:
                    {
                        string? lienInterne = LienAutorise(hyperlien.NavigateUri);
                        if (profondeur < ProfondeurMax)
                            LireInlines(hyperlien.Inlines, defauts, lienInterne,
                                profondeur + 1, etat, sortie, titre);
                        else
                            AjouterTexteDegrade(sortie, hyperlien, lienInterne);
                        break;
                    }
                    case Span span:
                        if (profondeur < ProfondeurMax)
                            LireInlines(span.Inlines, defauts, lien,
                                profondeur + 1, etat, sortie, titre);
                        else
                            AjouterTexteDegrade(sortie, span, lien);
                        break;
                    default:
                        // InlineUIContainer, AnchoredBlock, exotique :
                        // leur texte seul.
                        AjouterTexteDegrade(sortie, inline, lien);
                        break;
                }
            }
            catch (Exception)
            {
                // Inline illisible : son texte seul si possible.
                try { AjouterTexteDegrade(sortie, inline, lien); }
                catch (Exception) { /* abandonné */ }
            }
        }
    }

    private static void AjouterTexteDegrade(
        List<StyledInline> sortie, Inline inline, string? lien)
    {
        string texte = TexteDegrade(inline);
        if (texte.Length == 0) return;
        AjouterTexteAvecSauts(sortie, texte, new StyledStyle { Lien = lien });
    }

    // Découpe le texte d'un run sur ses retours de ligne : un
    // \n dans un Run vaut un LineBreak du modèle (même
    // restitution à la relecture).
    private static void AjouterTexteAvecSauts(
        List<StyledInline> sortie, string texte, StyledStyle style)
    {
        if (texte.Length == 0) return;
        string normalise = texte.Replace("\r\n", "\n").Replace('\r', '\n');
        int debut = 0;
        for (int i = 0; i < normalise.Length; i++)
        {
            if (normalise[i] != '\n') continue;
            if (i > debut)
                AjouterRunModele(sortie, normalise.Substring(debut, i - debut), style);
            sortie.Add(StyledInline.SautDeLigne);
            debut = i + 1;
        }
        if (debut < normalise.Length)
            AjouterRunModele(sortie, normalise.Substring(debut), style);
    }

    private static void AjouterRunModele(
        List<StyledInline> sortie, string texte, StyledStyle style)
    {
        if (texte.Length == 0) return;
        if (sortie.Count > 0 && sortie[sortie.Count - 1] is StyledRun precedent
            && precedent.Style.Equals(style))
        {
            sortie[sortie.Count - 1] =
                new StyledRun(precedent.Texte + texte, precedent.Style);
            return;
        }
        sortie.Add(new StyledRun(texte, style.Clone()));
    }

    private static StyledStyle LireStyleRun(
        Run run, DefautsParagraphe defauts, string? lien, bool titre)
    {
        var style = new StyledStyle { Lien = lien };
        // Gras et italique explicites : la valeur locale (run
        // ou Inline ancêtre) fait foi avant l'écart au
        // paragraphe. Un titre pose Bold sur le paragraphe
        // (ConstruireParagraphe) et une citation pose Italic
        // sur la Section : l'écart seul effaçait un [bold]
        // explicite en titre (STY-21, journal 273) et un
        // [italic] explicite en citation, alors que le
        // document distingue encore l'explicite (local) de
        // l'imposé (hérité). Sans local, l'écart historique
        // s'applique (dégradations documentées inchangées).
        // Local du paragraphe (style posé sur tout le
        // paragraphe, rapport v0.1.84) entre le local du run
        // et l'écart : c'est un choix explicite, il s'émet.
        bool gras = EstGras(run.GetValue(TextElement.FontWeightProperty));
        style.Gras = GrasLocal(run) ?? defauts.GrasLocal ?? (gras && !defauts.Gras);
        bool italique = EstItalique(run.GetValue(TextElement.FontStyleProperty));
        style.Italique = ItaliqueLocal(run) ?? defauts.ItaliqueLocal ?? (italique && !defauts.Italique);

        string? police = NomPolice(run.GetValue(TextElement.FontFamilyProperty));
        double taille = LireTaille(run.GetValue(TextElement.FontSizeProperty));
        string? couleur = HexPinceau(run.GetValue(TextElement.ForegroundProperty));
        string? surlignage = HexPinceau(run.GetValue(TextElement.BackgroundProperty));

        // Code inline : police code + fond code (convention
        // MarkdownRenderer) ; les deux valeurs sont alors
        // implicites et ne sont pas émises.
        if (string.Equals(police, NomPoliceCode, StringComparison.OrdinalIgnoreCase)
            && string.Equals(surlignage, HexFondCodeInline, StringComparison.Ordinal))
        {
            style.Code = true;
        }
        else
        {
            if (!string.Equals(police, defauts.Police, StringComparison.OrdinalIgnoreCase))
                style.Police = police;
            else
                style.Police = defauts.PoliceLocale;
            if (!string.Equals(surlignage, defauts.Surlignage, StringComparison.Ordinal))
                style.Surlignage = surlignage;
            else
                style.Surlignage = defauts.SurlignageLocal;
        }
        // Taille explicite : le local (run, puis paragraphe
        // entier) la distingue de l'héritage — même égale à
        // l'échelle du titre (STY-21) ou au défaut du document
        // (barre d'outils sur tout le paragraphe, rapport
        // v0.1.84 : la taille choisie doit se récupérer).
        double? tailleLocale = TailleLocale(run) ?? defauts.TailleLocale;
        if (tailleLocale.HasValue)
            style.Taille = tailleLocale.Value;
        else if (Math.Abs(taille - defauts.Taille) > 0.001)
            style.Taille = taille;
        // Le bleu par défaut d'un lien n'est pas une couleur
        // explicite (convention MarkdownRenderer).
        if (!string.Equals(couleur, defauts.Couleur, StringComparison.Ordinal)
            && !(lien != null && string.Equals(couleur, HexLien, StringComparison.Ordinal)))
            style.Couleur = couleur;
        else if (defauts.CouleurLocale != null
            && !(lien != null && string.Equals(defauts.CouleurLocale, HexLien, StringComparison.Ordinal)))
            style.Couleur = defauts.CouleurLocale;

        LireDecorationsRun(run, out bool souligne, out bool barre);
        bool? souligneLocal = DecorationLocale(run, TextDecorationLocation.Underline);
        bool? barreLocale = DecorationLocale(run, TextDecorationLocation.Strikethrough);
        if (lien != null)
        {
            // Le souligné du thème sur un lien est le défaut :
            // seul un souligné local (run ou paragraphe entier,
            // barre d'outils) est émis.
            style.Souligne = souligneLocal ?? defauts.SouligneLocal ?? false;
            style.Barre = barreLocale ?? defauts.BarreLocal ?? (barre && !defauts.Barre);
        }
        else
        {
            style.Souligne = souligneLocal ?? defauts.SouligneLocal ?? (souligne && !defauts.Souligne);
            style.Barre = barreLocale ?? defauts.BarreLocal ?? (barre && !defauts.Barre);
        }

        BaselineAlignment position = LirePosition(run);
        if (position == BaselineAlignment.Superscript)
            style.Position = StyledPosition.Exposant;
        else if (position == BaselineAlignment.Subscript)
            style.Position = StyledPosition.Indice;
        return style;
    }

    private static DefautsParagraphe LireDefauts(Paragraph p, bool enteteTableau = false)
    {
        var defauts = new DefautsParagraphe
        {
            Gras = EstGras(p.GetValue(TextElement.FontWeightProperty)),
            Italique = EstItalique(p.GetValue(TextElement.FontStyleProperty)),
            Police = NomPolice(p.GetValue(TextElement.FontFamilyProperty)),
            Taille = LireTaille(p.GetValue(TextElement.FontSizeProperty)),
            Couleur = HexPinceau(p.GetValue(TextElement.ForegroundProperty)),
            Surlignage = HexPinceau(p.GetValue(TextElement.BackgroundProperty))
        };
        LireDecorations(p, out bool souligne, out bool barre);
        defauts.Souligne = souligne;
        defauts.Barre = barre;
        // Locaux du paragraphe : la signature d'un style posé
        // sur tout le paragraphe (barre d'outils, Document
        // consommateur). L'en-tête de tableau est gras par
        // convention de construction : son gras local reste
        // implicite, sinon chaque cellule d'en-tête ressortait
        // en [bold]/**…** et la forme canonique cassait.
        if (!enteteTableau
            && p.ReadLocalValue(TextElement.FontWeightProperty) is FontWeight poidsLocal)
            defauts.GrasLocal = EstGras(poidsLocal);
        if (p.ReadLocalValue(TextElement.FontStyleProperty) is FontStyle styleLocal)
            defauts.ItaliqueLocal = EstItalique(styleLocal);
        defauts.PoliceLocale = NomPolice(p.ReadLocalValue(TextElement.FontFamilyProperty));
        if (p.ReadLocalValue(TextElement.FontSizeProperty) is double tailleLocale
            && Compat.EstFini(tailleLocale) && tailleLocale > 0)
            defauts.TailleLocale = tailleLocale;
        defauts.CouleurLocale = HexPinceau(p.ReadLocalValue(TextElement.ForegroundProperty));
        defauts.SurlignageLocal = HexPinceau(p.ReadLocalValue(TextElement.BackgroundProperty));
        if (p.ReadLocalValue(Inline.TextDecorationsProperty)
                is TextDecorationCollection decorationsLocales)
        {
            defauts.SouligneLocal = false;
            defauts.BarreLocal = false;
            foreach (TextDecoration decoration in decorationsLocales)
            {
                if (decoration.Location == TextDecorationLocation.Underline)
                    defauts.SouligneLocal = true;
                else if (decoration.Location == TextDecorationLocation.Strikethrough)
                    defauts.BarreLocal = true;
            }
        }
        return defauts;
    }

    private static int DetecterTitre(DefautsParagraphe defauts)
    {
        if (!defauts.Gras) return 0;
        for (int niveau = 1; niveau <= 6; niveau++)
        {
            if (Math.Abs(defauts.Taille - TaillesTitres[niveau - 1]) < 0.01)
                return niveau;
        }
        return 0;
    }

    private static bool EstBlocCode(Paragraph p, DefautsParagraphe defauts)
        => string.Equals(defauts.Police, NomPoliceCode, StringComparison.OrdinalIgnoreCase)
           && string.Equals(defauts.Surlignage, HexFondBlocCode, StringComparison.Ordinal);

    // Signature de citation du rendu Markdown : bordure
    // gauche posée sur le paragraphe.
    private static bool EstSignatureCitation(Paragraph p)
    {
        try { return p.BorderThickness.Left > 0; }
        catch (Exception) { return false; }
    }

    private static string LireTexteCode(Paragraph p)
    {
        var sb = new StringBuilder();
        foreach (Inline inline in p.Inlines)
        {
            if (inline is LineBreak) sb.Append('\n');
            else sb.Append(TexteDegrade(inline).Replace("\r\n", "\n").Replace('\r', '\n'));
        }
        string texte = sb.ToString();
        // Le \n final d'un bloc de code est le séparateur de
        // fermeture, pas du contenu (forme canonique §4).
        if (texte.EndsWith("\n", StringComparison.Ordinal))
            texte = texte.Substring(0, texte.Length - 1);
        return texte;
    }

    private static bool EstGras(object? valeur)
        => valeur is FontWeight poids && poids.ToOpenTypeWeight() >= 700;

    private static bool EstItalique(object? valeur)
        => valeur is FontStyle style
           && (style == FontStyles.Italic || style == FontStyles.Oblique);

    private static double LireTaille(object? valeur)
        => valeur is double taille && Compat.EstFini(taille) && taille > 0 ? taille : 12;

    private static string? NomPolice(object? valeur)
    {
        if (valeur is not FontFamily famille) return null;
        string source = famille.Source ?? string.Empty;
        int virgule = source.IndexOf(',');
        if (virgule >= 0) source = source.Substring(0, virgule);
        source = source.Trim();
        return source.Length == 0 ? null : source;
    }

    private static string? HexPinceau(object? valeur)
    {
        if (valeur is not SolidColorBrush pinceau) return null;
        Color c = pinceau.Color;
        return c.A == 0xFF
            ? $"#{c.R:X2}{c.G:X2}{c.B:X2}"
            : $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";
    }

    private static void LireDecorations(
        TextElement element, out bool souligne, out bool barre)
    {
        souligne = false;
        barre = false;
        if (element.GetValue(Inline.TextDecorationsProperty)
                is TextDecorationCollection decorations)
        {
            foreach (TextDecoration decoration in decorations)
            {
                if (decoration.Location == TextDecorationLocation.Underline)
                    souligne = true;
                else if (decoration.Location == TextDecorationLocation.Strikethrough)
                    barre = true;
            }
        }
    }

    // Décorations d'un run : union des décorations locales du
    // run et de ses Span ancêtres (le barré Markdown vit sur
    // un Span) ; sans aucune locale, la valeur effective
    // (thème, héritage) tranche, comme avant.
    private static void LireDecorationsRun(Run run, out bool souligne, out bool barre)
    {
        souligne = false;
        barre = false;
        bool localeVue = false;
        DependencyObject? courant = run;
        while (courant is Inline element)
        {
            if (element.ReadLocalValue(Inline.TextDecorationsProperty)
                    is TextDecorationCollection locales)
            {
                localeVue = true;
                foreach (TextDecoration decoration in locales)
                {
                    if (decoration.Location == TextDecorationLocation.Underline)
                        souligne = true;
                    else if (decoration.Location == TextDecorationLocation.Strikethrough)
                        barre = true;
                }
            }
            courant = element.Parent;
        }
        if (!localeVue) LireDecorations(run, out souligne, out barre);
    }

    // Gras posé localement (run ou Inline ancêtre : Span
    // gras du rendu Markdown, Hyperlink) : null si aucun
    // local, l'écart au paragraphe décide alors. Même
    // patron que SouligneLocal et LirePosition.
    private static bool? GrasLocal(Inline inline)
    {
        DependencyObject? courant = inline;
        while (courant is Inline element)
        {
            object? locale = element.ReadLocalValue(TextElement.FontWeightProperty);
            if (locale is FontWeight) return EstGras(locale);
            courant = element.Parent;
        }
        return null;
    }

    private static bool? ItaliqueLocal(Inline inline)
    {
        DependencyObject? courant = inline;
        while (courant is Inline element)
        {
            object? locale = element.ReadLocalValue(TextElement.FontStyleProperty);
            if (locale is FontStyle) return EstItalique(locale);
            courant = element.Parent;
        }
        return null;
    }

    private static double? TailleLocale(Inline inline)
    {
        DependencyObject? courant = inline;
        while (courant is Inline element)
        {
            object? locale = element.ReadLocalValue(TextElement.FontSizeProperty);
            if (locale is double taille) return taille;
            courant = element.Parent;
        }
        return null;
    }

    // Décoration posée localement (run ou Span ancêtre) : le
    // souligné hérité du style de thème d'un Hyperlink n'en
    // est pas un. Null = aucun local sur la chaîne.
    private static bool? DecorationLocale(Inline inline, TextDecorationLocation emplacement)
    {
        DependencyObject? courant = inline;
        while (courant is Inline element)
        {
            if (element.ReadLocalValue(Inline.TextDecorationsProperty)
                    is TextDecorationCollection locales)
            {
                foreach (TextDecoration decoration in locales)
                {
                    if (decoration.Location == emplacement)
                        return true;
                }
                return false;
            }
            courant = element.Parent;
        }
        return null;
    }

    private static BaselineAlignment LirePosition(Inline inline)
    {
        DependencyObject? courant = inline;
        while (courant is Inline element)
        {
            object? locale = element.ReadLocalValue(Inline.BaselineAlignmentProperty);
            if (locale is BaselineAlignment position)
                return position;
            courant = element.Parent;
        }
        object? effective = inline.GetValue(Inline.BaselineAlignmentProperty);
        return effective is BaselineAlignment valeur ? valeur : BaselineAlignment.Baseline;
    }

    private static string? LienAutorise(Uri? uri)
    {
        if (uri == null || !uri.IsAbsoluteUri || !EstSchemaAutorise(uri)) return null;
        // Chaîne d'origine validée, sans normalisation (lot
        // correctif STY-01, journal 262) : AbsoluteUri ajoute
        // un « / » final aux liens sans chemin
        // (https://exemple.com → https://exemple.com/), ce qui
        // cassait la forme canonique posée. La validation du
        // schéma (http/https/mailto) reste inchangée : un
        // schéma refusé rend toujours null (STY-05).
        return uri.OriginalString;
    }

    private static StyledAlignement DepuisAlignement(TextAlignment alignement) => alignement switch
    {
        TextAlignment.Center => StyledAlignement.Centre,
        TextAlignment.Right => StyledAlignement.Droite,
        TextAlignment.Justify => StyledAlignement.Justifie,
        _ => StyledAlignement.Gauche,
    };

    private static void ElaguerSauts(List<StyledInline> inlines)
    {
        while (inlines.Count > 0 && inlines[0] is not StyledRun)
            inlines.RemoveAt(0);
        while (inlines.Count > 0 && inlines[inlines.Count - 1] is not StyledRun)
            inlines.RemoveAt(inlines.Count - 1);
    }

    private static StyledParagraphe ParagrapheTexte(string texte)
    {
        var paragraphe = new StyledParagraphe();
        AjouterTexteAvecSauts(paragraphe.Inlines,
            texte.Replace("\r\n", "\n").Replace('\r', '\n'), new StyledStyle());
        ElaguerSauts(paragraphe.Inlines);
        return paragraphe;
    }

    // Texte brut d'un élément (dégradation) : même lecture que
    // LireTexteDocument, retour final retiré.
    private static string TexteDegrade(FlowDocument document)
    {
        string texte = new TextRange(document.ContentStart, document.ContentEnd).Text;
        if (texte.EndsWith("\r\n", StringComparison.Ordinal)) return texte.Substring(0, texte.Length - 2);
        if (texte.EndsWith("\n", StringComparison.Ordinal)) return texte.Substring(0, texte.Length - 1);
        return texte;
    }

    private static string TexteDegrade(TextElement element)
    {
        string texte = new TextRange(element.ContentStart, element.ContentEnd).Text;
        if (texte.EndsWith("\r\n", StringComparison.Ordinal)) return texte.Substring(0, texte.Length - 2);
        if (texte.EndsWith("\n", StringComparison.Ordinal)) return texte.Substring(0, texte.Length - 1);
        return texte;
    }
}
