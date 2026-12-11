// CustomObjectWPF — MarkdownParser
//
// Parseur Markdown PUBLIC de la librairie :
// extraction de l'ancien MarkdownHelper interne de
// RichTextBoxCustom en API publique réutilisable. Logique
// pure : aucun type WPF dans ce fichier, le modèle
// (MarkdownDocument, ses blocs et ses inlines) et l'analyse
// se testent en console hors Windows. Le rendu WPF
// (FlowDocument) vit dans MarkdownRenderer, qui consomme ce
// modèle avec MarkdownOptions.
//
// Sous-ensemble Markdown (le même que l'aperçu RichTextBox,
// style Obsidian) : titres #/##/###, gras **x**, italique
// *x*, code `x` et blocs ``` ```, listes - / 1., citations
// >, liens [texte](url), règles ---, tableaux GFM
// (| en-tête | + ligne de séparation |---|). La segmentation des
// blocs et le scanner inline reproduisent exactement
// l'ancien Segmenter / AjouterInline (même ordre de
// classification, mêmes Trim, mêmes bornes source C25,
// chiffres ASCII seulement C24, caches de positions C13,
// schémas de lien autorisés C3) : le rendu ne change pas.
// Les marqueurs sans fermeture restent du texte brut (jamais
// de plantage, jamais de texte mangé). Aucun HTML n'est
// interprété : <script> reste du texte. Parse ne lance
// jamais d'exception pour une entrée string ; les limites
// de MarkdownOptions (longueur, blocs, profondeur) bornent
// le travail sur les entrées hostiles ou démesurées.

using System;
using System.Collections.Generic;
using System.Text;

namespace CustomObjectWPF.Model;

/// <summary>
/// Résultat d'une analyse Markdown : la liste des blocs dans
/// l'ordre de la source et le témoin de troncature. Produit
/// par <see cref="MarkdownParser.Parse"/> ; se rend en WPF
/// avec MarkdownRenderer ou se parcourt directement.
/// </summary>
public sealed class MarkdownDocument
{
    /// <summary>
    /// Crée un document (usage interne : seul le parseur
    /// produit des documents).
    /// </summary>
    /// <param name="blocks">Blocs dans l'ordre de la
    /// source.</param>
    /// <param name="truncated">Vrai si une limite a tronqué
    /// l'analyse.</param>
    internal MarkdownDocument(IReadOnlyList<MarkdownBlock> blocks, bool truncated)
    {
        Blocks = blocks ?? new List<MarkdownBlock>().AsReadOnly();
        Truncated = truncated;
    }

    /// <summary>
    /// Blocs du document, dans l'ordre de la source. Vide
    /// pour une entrée nulle, vide ou faite seulement de
    /// lignes blanches. Lecture seule : la liste ne se
    /// modifie pas.
    /// </summary>
    public IReadOnlyList<MarkdownBlock> Blocks { get; }

    /// <summary>
    /// Vrai si l'analyse a été tronquée par une limite de
    /// <see cref="MarkdownOptions"/> (MaxInputLength : seuls
    /// les premiers caractères ont été analysés ; MaxBlocks :
    /// seuls les premiers blocs sont présents ; MaxInlines :
    /// le formatage inline ou les éléments de liste au-delà
    /// du budget sont abandonnés, le texte restant étant
    /// émis en texte brut). Faux sinon, y compris pour un
    /// document vide.
    /// </summary>
    public bool Truncated { get; }
}

/// <summary>
/// Un bloc Markdown (paragraphe, titre, citation, règle,
/// code, liste). Chaque bloc connaît ses bornes dans la
/// source : markdown.Substring(SourceStart, SourceLength)
/// redonne le texte source du bloc, sans son retour de ligne
/// final.
/// </summary>
public abstract class MarkdownBlock
{
    /// <summary>Crée un bloc avec ses bornes source.</summary>
    /// <param name="sourceStart">Offset du bloc dans la
    /// source.</param>
    /// <param name="sourceLength">Longueur de la source du
    /// bloc.</param>
    protected MarkdownBlock(int sourceStart, int sourceLength)
    {
        SourceStart = sourceStart;
        SourceLength = sourceLength;
    }

    /// <summary>
    /// Offset (en unités UTF-16, comme les indices de
    /// string) du premier caractère du bloc dans la source
    /// d'origine. Reste relatif au début de l'entrée même
    /// quand MaxInputLength tronque l'analyse.
    /// </summary>
    public int SourceStart { get; }

    /// <summary>
    /// Longueur (en unités UTF-16) de la source du bloc, sans
    /// le retour de ligne final (ni \n, ni \r\n, ni \r seul).
    /// Substring(SourceStart, SourceLength) redonne la source
    /// du bloc telle quelle, retours de ligne internes
    /// inclus.
    /// </summary>
    public int SourceLength { get; }
}

/// <summary>
/// Paragraphe : lignes de texte consécutives jointes par un
/// espace (chaque ligne élaguée), analysées en inlines.
/// </summary>
public sealed class ParagraphBlock : MarkdownBlock
{
    /// <summary>Crée un paragraphe (usage interne).</summary>
    /// <param name="sourceStart">Offset du bloc dans la
    /// source.</param>
    /// <param name="sourceLength">Longueur de la source du
    /// bloc.</param>
    /// <param name="inlines">Contenu inline du
    /// paragraphe.</param>
    internal ParagraphBlock(int sourceStart, int sourceLength, IReadOnlyList<MarkdownInline> inlines)
        : base(sourceStart, sourceLength)
    {
        Inlines = inlines ?? new List<MarkdownInline>().AsReadOnly();
    }

    /// <summary>Contenu inline du paragraphe (jamais vide :
    /// un paragraphe contient toujours du texte).</summary>
    public IReadOnlyList<MarkdownInline> Inlines { get; }
}

/// <summary>
/// Titre : ligne commençant par #, ## ou ### suivi d'un
/// espace obligatoire. Le texte après les # est élagué puis
/// analysé en inlines.
/// </summary>
public sealed class HeadingBlock : MarkdownBlock
{
    /// <summary>Crée un titre (usage interne).</summary>
    /// <param name="sourceStart">Offset du bloc dans la
    /// source.</param>
    /// <param name="sourceLength">Longueur de la source du
    /// bloc.</param>
    /// <param name="level">Niveau du titre (1 à 3).</param>
    /// <param name="inlines">Contenu inline du titre.</param>
    internal HeadingBlock(int sourceStart, int sourceLength, int level, IReadOnlyList<MarkdownInline> inlines)
        : base(sourceStart, sourceLength)
    {
        Level = level;
        Inlines = inlines ?? new List<MarkdownInline>().AsReadOnly();
    }

    /// <summary>Niveau du titre : 1 (#), 2 (##) ou 3
    /// (###).</summary>
    public int Level { get; }

    /// <summary>Contenu inline du titre (jamais vide : un
    /// titre sans texte n'est pas un titre).</summary>
    public IReadOnlyList<MarkdownInline> Inlines { get; }
}

/// <summary>
/// Citation : ligne commençant par « &gt; » (ou « &gt; »
/// seul). Le texte après le marqueur est analysé en inlines,
/// tel quel (espaces de tête conservés).
/// </summary>
public sealed class QuoteBlock : MarkdownBlock
{
    /// <summary>Crée une citation (usage interne).</summary>
    /// <param name="sourceStart">Offset du bloc dans la
    /// source.</param>
    /// <param name="sourceLength">Longueur de la source du
    /// bloc.</param>
    /// <param name="inlines">Contenu inline de la
    /// citation.</param>
    internal QuoteBlock(int sourceStart, int sourceLength, IReadOnlyList<MarkdownInline> inlines)
        : base(sourceStart, sourceLength)
    {
        Inlines = inlines ?? new List<MarkdownInline>().AsReadOnly();
    }

    /// <summary>Contenu inline de la citation. Peut être
    /// vide : une ligne « &gt; » seule donne une citation
    /// sans texte.</summary>
    public IReadOnlyList<MarkdownInline> Inlines { get; }
}

/// <summary>
/// Règle horizontale : ligne faite de 3 caractères identiques
/// ou plus (-, * ou _) et de rien d'autre, espaces de bord
/// ignorés. Aucun contenu.
/// </summary>
public sealed class RuleBlock : MarkdownBlock
{
    /// <summary>Crée une règle (usage interne).</summary>
    /// <param name="sourceStart">Offset du bloc dans la
    /// source.</param>
    /// <param name="sourceLength">Longueur de la source du
    /// bloc.</param>
    internal RuleBlock(int sourceStart, int sourceLength)
        : base(sourceStart, sourceLength)
    {
    }
}

/// <summary>
/// Bloc de code : lignes entre deux clôtures ``` (la clôture
/// peut porter un nom de langage, ignoré). Le contenu est
/// littéral : aucune analyse inline dedans. Un bloc jamais
/// refermé court jusqu'à la fin de l'entrée.
/// </summary>
public sealed class CodeBlock : MarkdownBlock
{
    /// <summary>Crée un bloc de code (usage interne).</summary>
    /// <param name="sourceStart">Offset du bloc dans la
    /// source.</param>
    /// <param name="sourceLength">Longueur de la source du
    /// bloc.</param>
    /// <param name="lines">Lignes de code, sans les
    /// clôtures.</param>
    internal CodeBlock(int sourceStart, int sourceLength, IReadOnlyList<string> lines)
        : base(sourceStart, sourceLength)
    {
        Lines = lines ?? new List<string>().AsReadOnly();
    }

    /// <summary>Lignes brutes entre les clôtures, sans les
    /// clôtures elles-mêmes et sans leur retour de ligne.
    /// Peut être vide (clôtures consécutives).</summary>
    public IReadOnlyList<string> Lines { get; }
}

/// <summary>
/// Liste : lignes consécutives de puces (- ou * suivi d'un
/// espace) ou de numéros (1 à 9 chiffres ASCII, un point, un
/// espace). Un changement entre puces et numéros commence une
/// nouvelle liste ; une ligne de texte ferme la liste.
/// </summary>
public sealed class ListBlock : MarkdownBlock
{
    /// <summary>Crée une liste (usage interne).</summary>
    /// <param name="sourceStart">Offset du bloc dans la
    /// source.</param>
    /// <param name="sourceLength">Longueur de la source du
    /// bloc.</param>
    /// <param name="ordered">Vrai si la liste est
    /// numérotée.</param>
    /// <param name="items">Inlines de chaque
    /// élément.</param>
    internal ListBlock(int sourceStart, int sourceLength, bool ordered, IReadOnlyList<IReadOnlyList<MarkdownInline>> items)
        : base(sourceStart, sourceLength)
    {
        Ordered = ordered;
        Items = items ?? new List<IReadOnlyList<MarkdownInline>>().AsReadOnly();
    }

    /// <summary>Vrai si la liste est numérotée (1. ...),
    /// faux si ce sont des puces (- ou *).</summary>
    public bool Ordered { get; }

    /// <summary>Un élément par ligne de liste, dans l'ordre :
    /// les inlines du texte après le marqueur, tel quel
    /// (espaces de tête conservés). Jamais vide : une liste
    /// contient au moins un élément.</summary>
    public IReadOnlyList<IReadOnlyList<MarkdownInline>> Items { get; }
}

// Alignement d'une colonne de tableau GFM, lu dans la ligne
// de séparation : :--- (gauche), :---: (centre), ---: (droite),
// --- (aucun, rendu à gauche). Interne : le modèle tableau
// reste interne à la librairie (voir TableBlock), l'API
// publique du parseur ne change pas à l'étape 4 v60.
internal enum AlignementColonne
{
    Aucun,
    Gauche,
    Centre,
    Droite
}

// Tableau GFM : ligne d'en-tête, ligne de séparation
// (|---|---|, alignements :---, :---:, ---:) et rangées de
// corps. Chaque cellule porte ses inlines Markdown (gras,
// liens, code...), analysées comme un paragraphe ; un pipe
// littéral dans une cellule s'écrit \| dans la source. Type
// interne : un consommateur public de MarkdownParser voit un
// MarkdownBlock de plus, rendu par MarkdownRenderer en vrai
// Table WPF ; il ne peut pas le décomposer par l'API publique
// (choix v60 étape 4 : API publique inchangée, le tableau se
// consomme par le rendu et, à l'étape 5, par la sérialisation
// Markdown interne). Un en-tête dont le nombre de cellules
// diffère de la séparation, ou une rangée de corps à nombre
// de cellules incohérent, n'est pas un tableau : ses lignes
// retombent en paragraphe littéral (spec v60 : mal formé =
// texte littéral ; aucune complétion ni troncature
// silencieuse des cellules).
internal sealed class TableBlock : MarkdownBlock
{
    internal TableBlock(
        int sourceStart,
        int sourceLength,
        IReadOnlyList<IReadOnlyList<MarkdownInline>> header,
        IReadOnlyList<IReadOnlyList<IReadOnlyList<MarkdownInline>>> rows,
        IReadOnlyList<AlignementColonne> alignments)
        : base(sourceStart, sourceLength)
    {
        Header = header ?? new List<IReadOnlyList<MarkdownInline>>().AsReadOnly();
        Rows = rows ?? new List<IReadOnlyList<IReadOnlyList<MarkdownInline>>>().AsReadOnly();
        Alignments = alignments ?? new List<AlignementColonne>().AsReadOnly();
    }

    // Cellules de l'en-tête, une liste d'inlines par colonne
    // (jamais vide : un tableau a au moins une colonne ; une
    // cellule vide donne une liste d'inlines vide).
    internal IReadOnlyList<IReadOnlyList<MarkdownInline>> Header { get; }

    // Rangées de corps : pour chaque rangée, une liste
    // d'inlines par colonne (même nombre de colonnes que
    // l'en-tête, complété/tronqué à l'analyse).
    internal IReadOnlyList<IReadOnlyList<IReadOnlyList<MarkdownInline>>> Rows { get; }

    // Alignement par colonne (même longueur que Header).
    internal IReadOnlyList<AlignementColonne> Alignments { get; }
}

/// <summary>
/// Un élément inline (texte, code, gras, italique, lien)
/// dans un bloc de texte. Les <see cref="TextInline"/>
/// adjacents sont fusionnés en un seul par le parseur.
/// </summary>
public abstract class MarkdownInline
{
    /// <summary>Crée un élément inline (base des types
    /// concrets).</summary>
    protected MarkdownInline()
    {
    }
}

/// <summary>
/// Texte brut : aucun formatage. Inclut les marqueurs sans
/// fermeture (ils restent visibles) et le HTML éventuel
/// (jamais interprété).
/// </summary>
public sealed class TextInline : MarkdownInline
{
    /// <summary>Crée un texte brut (usage interne).</summary>
    /// <param name="text">Texte brut.</param>
    internal TextInline(string text)
    {
        Text = text ?? string.Empty;
    }

    /// <summary>Texte brut, jamais vide.</summary>
    public string Text { get; }
}

/// <summary>
/// Code inline (`...`) : contenu littéral entre deux
/// accents graves, aucun formatage dedans.
/// </summary>
public sealed class CodeInline : MarkdownInline
{
    /// <summary>Crée un code inline (usage interne).</summary>
    /// <param name="text">Contenu littéral du code.</param>
    internal CodeInline(string text)
    {
        Text = text ?? string.Empty;
    }

    /// <summary>Contenu littéral entre les accents graves,
    /// jamais vide.</summary>
    public string Text { get; }
}

/// <summary>
/// Gras (**...**) : le contenu est re-parsé en inlines (un
/// italique, du code ou un lien peuvent vivre dedans).
/// </summary>
public sealed class BoldInline : MarkdownInline
{
    /// <summary>Crée un gras (usage interne).</summary>
    /// <param name="inlines">Contenu re-parsé du gras.</param>
    internal BoldInline(IReadOnlyList<MarkdownInline> inlines)
    {
        Inlines = inlines ?? new List<MarkdownInline>().AsReadOnly();
    }

    /// <summary>Contenu du gras, re-parsé en inlines (jamais
    /// vide).</summary>
    public IReadOnlyList<MarkdownInline> Inlines { get; }
}

/// <summary>
/// Italique (*...*) : le contenu est re-parsé en inlines.
/// </summary>
public sealed class ItalicInline : MarkdownInline
{
    /// <summary>Crée un italique (usage interne).</summary>
    /// <param name="inlines">Contenu re-parsé de
    /// l'italique.</param>
    internal ItalicInline(IReadOnlyList<MarkdownInline> inlines)
    {
        Inlines = inlines ?? new List<MarkdownInline>().AsReadOnly();
    }

    /// <summary>Contenu de l'italique, re-parsé en inlines
    /// (jamais vide).</summary>
    public IReadOnlyList<MarkdownInline> Inlines { get; }
}

/// <summary>
/// Lien ([texte](url)) : créé seulement si l'adresse est
/// absolue et de schéma http, https ou mailto — tout le
/// reste (javascript:, file:, liens relatifs...) reste du
/// texte brut. Le libellé est du texte brut, jamais re-parsé.
/// </summary>
public sealed class LinkInline : MarkdownInline
{
    /// <summary>Crée un lien (usage interne).</summary>
    /// <param name="text">Libellé brut du lien.</param>
    /// <param name="uri">Adresse absolue du lien.</param>
    internal LinkInline(string text, Uri uri)
    {
        Text = text ?? string.Empty;
        Uri = uri;
    }

    /// <summary>Libellé du lien, texte brut jamais vide
    /// (aucun formatage dedans : les marqueurs éventuels
    /// restent visibles).</summary>
    public string Text { get; }

    /// <summary>Adresse du lien : toujours absolue, de
    /// schéma http, https ou mailto (garanti par le
    /// parseur).</summary>
    public Uri Uri { get; }
}

/// <summary>
/// Analyse Markdown en modèle pur
/// (<see cref="MarkdownDocument"/>) : segmentation en blocs
/// avec bornes source, puis analyse inline de chaque bloc de
/// texte. Aucun type WPF : le rendu est l'affaire de
/// MarkdownRenderer. La sémantique reproduit exactement
/// l'ancien MarkdownHelper interne du RichTextBox (même
/// classification des lignes, mêmes bornes, même scanner
/// inline), bornée par les limites de
/// <see cref="MarkdownOptions"/>.
/// </summary>
public static class MarkdownParser
{
    /// <summary>
    /// Analyse une source Markdown et renvoie le modèle
    /// correspondant. Ne lance jamais d'exception pour une
    /// entrée string, quelle qu'elle soit : les marqueurs
    /// sans fermeture restent du texte brut et aucun HTML
    /// n'est interprété (&lt;script&gt; reste du texte).
    /// </summary>
    /// <param name="markdown">Source Markdown. Nulle ou vide
    /// = document vide (aucun bloc, Truncated faux).</param>
    /// <param name="options">Limites de ressources de
    /// l'analyse (les réglages visuels ne servent qu'au
    /// rendu). Nul = valeurs par défaut.</param>
    /// <returns>Le document analysé : blocs dans l'ordre de
    /// la source, chacun avec ses bornes
    /// (Substring(SourceStart, SourceLength) redonne sa
    /// source).</returns>
    /// <remarks>
    /// <para>
    /// Blocs reconnus, dans l'ordre de classification :
    /// clôture de code ```, ligne blanche (séparateur),
    /// règle horizontale (---, *** ou ___, 3 caractères
    /// identiques ou plus et rien d'autre), titre (#, ## ou
    /// ### suivi d'un espace obligatoire), citation
    /// (« &gt; » ou « &gt; » seul), puce (- ou * suivi d'un
    /// espace), numéro (1 à 9 chiffres ASCII, un point, un
    /// espace), sinon paragraphe (lignes consécutives jointes
    /// par un espace, chaque ligne élaguée).
    /// </para>
    /// <para>
    /// Tableau GFM : une ligne d'en-tête contenant au moins
    /// un « | », immédiatement suivie d'une ligne de
    /// séparation (|---|---|, alignements :---, :---:, ---:)
    /// du même nombre de cellules, ouvre un tableau ; les
    /// lignes suivantes contenant un séparateur « | » sont
    /// les rangées de corps, jusqu'à une ligne blanche, sans
    /// séparateur, ou commençant un autre bloc. Une rangée à
    /// nombre de cellules incohérent annule le tableau
    /// entier : ses lignes retombent en paragraphe littéral.
    /// Le contenu des cellules est
    /// analysé en inlines comme un paragraphe ; un pipe
    /// littéral s'écrit \| dans la source. Un en-tête sans
    /// séparation valide reste un paragraphe littéral, et un
    /// tableau ne naît ni dans une citation ni dans un
    /// élément de liste (ces classifications gagnent). Bornes :
    /// au plus 64 colonnes et 20 000 cellules par tableau
    /// (au-delà, les rangées excédentaires sont abandonnées et
    /// Truncated vaut vrai), en plus du budget MaxInlines
    /// (chaque cellule et chaque inline y consomment).
    /// </para>
    /// <para>
    /// Inlines reconnus dans les paragraphes, titres,
    /// citations, éléments de liste et cellules de tableau :
    /// code `...` littéral,
    /// gras **...**, italique *...* (contenus re-parsés) et
    /// liens [texte](url) de schéma http, https ou mailto
    /// seulement. La fermeture cherchée est toujours la
    /// première après le marqueur d'ouverture ; un marqueur
    /// sans fermeture (ou à contenu vide) reste du texte
    /// brut. Les <see cref="TextInline"/> adjacents sont
    /// fusionnés en un seul.
    /// </para>
    /// <para>
    /// Limites : au-delà de MaxInputLength, seuls les
    /// premiers caractères sont analysés ; au-delà de
    /// MaxBlocks, seuls les premiers blocs sont produits ;
    /// au-delà de MaxInlines (budget global d'inlines et
    /// d'éléments de liste), le formatage cesse et le texte
    /// restant part en texte brut (les éléments de liste
    /// excédentaires sont abandonnés) ; dans tous ces cas
    /// Truncated vaut vrai. La profondeur
    /// gras/italique est bornée par MaxInlineDepth (valeur
    /// effective entre 1 et 64) : à la profondeur maximale,
    /// ** et * sont émis comme texte littéral et le balayage
    /// continue à la même profondeur — le code et les liens,
    /// qui ne récursent pas, restent reconnus.
    /// </para>
    /// </remarks>
    public static MarkdownDocument Parse(string? markdown, MarkdownOptions? options = null)
    {
        if (string.IsNullOrEmpty(markdown))
        {
            return new MarkdownDocument(new List<MarkdownBlock>().AsReadOnly(), false);
        }

        MarkdownOptions opts = options ?? new MarkdownOptions();
        int profondeurMax = BornerProfondeur(opts.MaxInlineDepth);

        // MaxInputLength : on n'analyse que le préfixe. Les
        // offsets du préfixe sont ceux de l'entrée d'origine,
        // les bornes source restent donc relatives à son
        // début. La coupe est en unités UTF-16 (string.Length).
        string source = markdown;
        bool tronque = false;
        int maxLongueur = opts.MaxInputLength;
        if (maxLongueur > 0 && source.Length > maxLongueur)
        {
            // Ne pas couper une paire de substitution UTF-16 en
            // deux : un demi-caractère isolé en fin de préfixe
            // se rendrait en glyphe de remplacement.
            if (maxLongueur > 0 && char.IsHighSurrogate(source[maxLongueur - 1])) maxLongueur--;
            source = source.Substring(0, maxLongueur);
            tronque = true;
        }

        List<Segment> segments = Segmenter(source);

        // MaxBlocks : seuls les premiers blocs sont produits.
        // Les segments sont en ordre source et déjà fermés
        // (un segment liste ne grandit que jusqu'au segment
        // suivant), donc garder les premiers donne exactement
        // les blocs qu'un arrêt en cours d'analyse donnerait.
        int nombre = segments.Count;
        int maxBlocs = opts.MaxBlocks;
        if (maxBlocs > 0 && nombre > maxBlocs)
        {
            nombre = maxBlocs;
            tronque = true;
        }

        var budget = new BudgetInlines(opts.MaxInlines);
        List<MarkdownBlock> blocs = new List<MarkdownBlock>(nombre);
        for (int s = 0; s < nombre; s++)
        {
            blocs.Add(Convertir(segments[s], profondeurMax, budget));
        }
        if (budget.Coupe) tronque = true;
        return new MarkdownDocument(blocs.AsReadOnly(), tronque);
    }

    // Convertit un segment en bloc du modèle : les blocs de
    // texte passent leur Texte (ou chaque élément de liste)
    // au scanner inline, le code reste littéral.
    private static MarkdownBlock Convertir(Segment segment, int profondeurMax, BudgetInlines budget)
    {
        switch (segment.Genre)
        {
            case GenreBloc.Titre:
                return new HeadingBlock(
                    segment.Debut,
                    segment.Longueur,
                    segment.NiveauTitre,
                    AnalyserInline(segment.Texte, 0, profondeurMax, budget));
            case GenreBloc.Citation:
                return new QuoteBlock(
                    segment.Debut,
                    segment.Longueur,
                    AnalyserInline(segment.Texte, 0, profondeurMax, budget));
            case GenreBloc.Regle:
                return new RuleBlock(segment.Debut, segment.Longueur);
            case GenreBloc.BlocCode:
                return new CodeBlock(segment.Debut, segment.Longueur, segment.Lignes!.AsReadOnly());
            case GenreBloc.Liste:
                List<string> lignesListe = segment.Lignes!;
                List<IReadOnlyList<MarkdownInline>> elements =
                    new List<IReadOnlyList<MarkdownInline>>(lignesListe.Count);
                foreach (string element in lignesListe)
                {
                    // Chaque élément de liste consomme le budget
                    // (un ListItem + un Paragraph au rendu) : sans
                    // cela, un seul ListBlock porterait 250 000
                    // éléments sous le plafond MaxBlocks. Le
                    // premier élément est toujours produit (une
                    // liste n'est jamais vide) ; les suivants sont
                    // abandonnés quand le budget est épuisé.
                    if (elements.Count > 0 && !budget.EssayerConsommer())
                    {
                        budget.Coupe = true;
                        break;
                    }
                    if (elements.Count == 0) budget.Consommer();
                    elements.Add(AnalyserInline(element, 0, profondeurMax, budget));
                }
                return new ListBlock(segment.Debut, segment.Longueur, segment.ListeNumerotee, elements.AsReadOnly());
            case GenreBloc.Tableau:
                if (segment.TableauTronque) budget.Coupe = true;
                // En-tête toujours produite (un tableau a son
                // en-tête) : AnalyserInline dégrade en texte brut
                // si le budget est déjà épuisé. Chaque cellule
                // consomme le budget (un Paragraph + une
                // TableCell au rendu, comme un élément de liste
                // consomme un ListItem) ; les rangées de corps
                // sont abandonnées quand le budget est épuisé.
                List<IReadOnlyList<MarkdownInline>> entete =
                    new List<IReadOnlyList<MarkdownInline>>(segment.CellulesEntete!.Count);
                foreach (string cellule in segment.CellulesEntete!)
                {
                    budget.Consommer();
                    entete.Add(AnalyserInline(cellule, 0, profondeurMax, budget));
                }
                List<IReadOnlyList<IReadOnlyList<MarkdownInline>>> rangees =
                    new List<IReadOnlyList<IReadOnlyList<MarkdownInline>>>(segment.RangeesTableau!.Count);
                foreach (List<string> rangeeBrute in segment.RangeesTableau!)
                {
                    if (!budget.EssayerConsommer())
                    {
                        budget.Coupe = true;
                        break;
                    }
                    List<IReadOnlyList<MarkdownInline>> rangee =
                        new List<IReadOnlyList<MarkdownInline>>(rangeeBrute.Count);
                    foreach (string cellule in rangeeBrute)
                    {
                        budget.Consommer();
                        rangee.Add(AnalyserInline(cellule, 0, profondeurMax, budget));
                    }
                    rangees.Add(rangee.AsReadOnly());
                }
                return new TableBlock(
                    segment.Debut,
                    segment.Longueur,
                    entete.AsReadOnly(),
                    rangees.AsReadOnly(),
                    segment.AlignementsTableau!.AsReadOnly());
            default:
                return new ParagraphBlock(
                    segment.Debut,
                    segment.Longueur,
                    AnalyserInline(segment.Texte, 0, profondeurMax, budget));
        }
    }

    // Budget global d'inlines (MaxInlines) : borne le nombre
    // d'objets inline et d'éléments de liste produits par un
    // Parse, donc le travail du rendu (un Span/Run/ListItem
    // WPF par élément). MaxBlocks seul ne bornait pas ce
    // total : un paragraphe ou une liste unique de 1M de
    // caractères produisait ~300 000 inlines. Quand le budget
    // est épuisé, le texte restant est émis en texte brut
    // (aucun texte perdu dans les paragraphes, titres et
    // citations) et les éléments de liste excédentaires sont
    // abandonnés ; Coupe signale la troncature. Le dépassement
    // possible est borné : au plus un TextInline de repli par
    // bloc (et par niveau d'emphase déjà ouvert) après
    // épuisement.
    private sealed class BudgetInlines
    {
        private int _restant;
        private readonly bool _illimite;

        public BudgetInlines(int max)
        {
            _illimite = max <= 0;
            _restant = max;
        }

        public bool Coupe;

        public bool Epuise => !_illimite && _restant <= 0;

        public void Consommer()
        {
            if (!_illimite && _restant > 0) _restant--;
        }

        public bool EssayerConsommer()
        {
            if (_illimite) return true;
            if (_restant <= 0) return false;
            _restant--;
            return true;
        }
    }

    // Profondeur effective : bornée entre 1 et 64, quoi que
    // l'appelant demande. 1 autorise un niveau d'emphase ;
    // 64 borne la récursion très loin de tout risque de pile.
    private static int BornerProfondeur(int demandee)
    {
        if (demandee < 1) return 1;
        if (demandee > 64) return 64;
        return demandee;
    }

    // === SEGMENTATION (réplique de l'ancien Segmenter) ===
    // Découpe la source en segments (un par bloc) avec leurs
    // bornes dans la source. La classification des lignes
    // suit exactement l'ancien Parse : même ordre de
    // vérification, mêmes Trim, mêmes bornes (C25), chiffres
    // ASCII seulement pour les listes numérotées (C24).

    private enum GenreBloc
    {
        Paragraphe,
        Titre,
        Citation,
        Regle,
        BlocCode,
        Liste,
        Tableau
    }

    private sealed class Segment
    {
        public GenreBloc Genre;
        public int Debut;     // offset du bloc dans la source
        public int Longueur;  // longueur de la source du bloc (sans le retour de ligne final)
        public int NiveauTitre;      // Titre seulement (1 à 3)
        public bool ListeNumerotee;  // Liste seulement
        public string Texte = string.Empty; // Paragraphe / Titre / Citation : texte à analyser
        // BlocCode : lignes de code ; Liste : éléments. Créée à
        // la demande : paragraphes, titres, citations et règles
        // n'en ont pas — une liste par segment coûtait une
        // allocation par bloc (MAX-04, 2026-12-05).
        public List<string>? Lignes;
        // Tableau seulement : cellules brutes de l'en-tête
        // (\| déjà restitué en |), rangées de corps brutes
        // (vérifiées au même nombre de colonnes) et
        // alignements par colonne.
        public List<string>? CellulesEntete;
        public List<List<string>>? RangeesTableau;
        public List<AlignementColonne>? AlignementsTableau;
        // Vrai si le plafond de cellules du tableau a abandonné
        // des rangées (Truncated au modèle).
        public bool TableauTronque;
    }

    private static List<Segment> Segmenter(string markdown)
    {
        List<Segment> segments = new List<Segment>();
        if (string.IsNullOrEmpty(markdown)) return segments;

        // Lignes de la source avec leurs offsets. Le contenu
        // d'une ligne exclut son retour de ligne (\n, et le
        // \r d'un \r\n) : c'est la ligne que l'ancien Parse
        // voyait après son Replace("\r\n", "\n").Split('\n').
        // Travail sur spans (MAX-04, 2026-12-05) : l'ancienne
        // version matérialisait chaque ligne en string
        // (Substring) puis la TrimEnd/Trim-ait en nouvelles
        // chaînes — ~46 000 lignes et 7,6 Mo d'allocations sur
        // le document de MAX-04 pour des classifications qui
        // n'ont besoin que de lectures. Ici, seules les
        // chaînes qui survivent dans un segment sont
        // matérialisées (texte de titre/citation/élément,
        // lignes de code, texte de paragraphe joint) ; les
        // Trim/StartsWith/IndexOf sur span ont exactement la
        // sémantique des versions string (blancs =
        // char.IsWhiteSpace, recherches ordinales).
        List<int> debuts = new List<int>();
        List<int> fins = new List<int>();
        int debutLigne = 0;
        for (int i = 0; i <= markdown.Length; i++)
        {
            if (i == markdown.Length || markdown[i] == '\n')
            {
                int longueur = i - debutLigne;
                // Le \r d'un \r\n n'est pas du contenu — ni
                // celui d'un \r final sans \n (C25 : "a\r"
                // donnait une Longueur de 2, retour final
                // inclus).
                if (longueur > 0 && markdown[debutLigne + longueur - 1] == '\r')
                {
                    longueur--;
                }
                debuts.Add(debutLigne);
                fins.Add(debutLigne + longueur);
                debutLigne = i + 1;
            }
        }

        // Texte du paragraphe courant, joint par un espace au
        // fil des lignes (équivalent du string.Join de
        // l'ancienne liste de lignes élaguées, sans matérialiser
        // chaque ligne).
        StringBuilder paragrapheTexte = new StringBuilder();
        int paragrapheLignes = 0;
        int paragraphePremiereLigne = -1;
        int paragrapheDerniereLigne = -1;
        Segment? listeCourante = null;
        bool dansBlocCode = false;
        List<string> lignesCode = new List<string>();
        int codePremiereLigne = -1;

        void ViderParagraphe()
        {
            if (paragrapheLignes == 0) return;
            segments.Add(new Segment
            {
                Genre = GenreBloc.Paragraphe,
                Debut = debuts[paragraphePremiereLigne],
                Longueur = fins[paragrapheDerniereLigne] - debuts[paragraphePremiereLigne],
                Texte = paragrapheTexte.ToString()
            });
            paragrapheTexte.Length = 0;
            paragrapheLignes = 0;
            paragraphePremiereLigne = -1;
            paragrapheDerniereLigne = -1;
        }

        void FermerListe()
        {
            listeCourante = null;
        }

        void AjouterElementListe(string texte, bool numerotee, int ligne)
        {
            if (listeCourante == null || listeCourante.ListeNumerotee != numerotee)
            {
                listeCourante = new Segment
                {
                    Genre = GenreBloc.Liste,
                    ListeNumerotee = numerotee,
                    Debut = debuts[ligne],
                    Lignes = new List<string>()
                };
                segments.Add(listeCourante);
            }
            Segment liste = listeCourante!;
            liste.Lignes!.Add(texte);
            liste.Longueur = fins[ligne] - liste.Debut;
        }

        void FermerBlocCode(int derniereLigne)
        {
            // Longueur sans le retour de ligne final (C25) :
            // un bloc ``` jamais refermé se fermait sur la
            // ligne fantôme après le dernier \n, et fins
            // incluait ce retour ("```\ncode\n" : 9 au lieu
            // de 8). On retire un terminateur final (\n,
            // \r\n ou \r) s'il y en a un ; pour un bloc
            // refermé, fins finit sur les ```, rien n'est
            // retiré.
            int fin = fins[derniereLigne];
            if (fin > debuts[codePremiereLigne] && markdown[fin - 1] == '\n')
            {
                fin--;
                if (fin > debuts[codePremiereLigne] && markdown[fin - 1] == '\r') fin--;
            }
            else if (fin > debuts[codePremiereLigne] && markdown[fin - 1] == '\r')
            {
                fin--;
            }
            segments.Add(new Segment
            {
                Genre = GenreBloc.BlocCode,
                Debut = debuts[codePremiereLigne],
                Longueur = fin - debuts[codePremiereLigne],
                Lignes = new List<string>(lignesCode)
            });
            lignesCode.Clear();
        }

        for (int index = 0; index < debuts.Count; index++)
        {
            ReadOnlySpan<char> ligne = markdown.AsSpan(debuts[index], fins[index] - debuts[index]);

            // Bloc de code clôturé par ``` (littéral, pas de
            // formatage dedans).
            if (dansBlocCode)
            {
                if (ligne.TrimStart().StartsWith("```"))
                {
                    dansBlocCode = false;
                    FermerBlocCode(index);
                }
                else
                {
                    lignesCode.Add(ligne.ToString());
                }
                continue;
            }
            if (ligne.TrimStart().StartsWith("```"))
            {
                ViderParagraphe();
                FermerListe();
                dansBlocCode = true;
                codePremiereLigne = index;
                continue;
            }

            ReadOnlySpan<char> coupe = ligne.TrimEnd();
            if (coupe.IsWhiteSpace())
            {
                ViderParagraphe();
                FermerListe();
                continue;
            }

            // Règle horizontale : ---, *** ou ___ (3
            // caractères ou plus, rien d'autre).
            ReadOnlySpan<char> sansEspaces = coupe.Trim();
            if ((sansEspaces.Length >= 3 && TousEgaux(sansEspaces, '-'))
                || (sansEspaces.Length >= 3 && TousEgaux(sansEspaces, '*'))
                || (sansEspaces.Length >= 3 && TousEgaux(sansEspaces, '_')))
            {
                ViderParagraphe();
                FermerListe();
                segments.Add(new Segment
                {
                    Genre = GenreBloc.Regle,
                    Debut = debuts[index],
                    Longueur = fins[index] - debuts[index]
                });
                continue;
            }

            // Titres # / ## / ### (espace obligatoire après
            // les #).
            int niveau = 0;
            int i = 0;
            while (i < coupe.Length && coupe[i] == '#') { niveau++; i++; }
            if (niveau >= 1 && niveau <= 3 && i < coupe.Length && coupe[i] == ' ')
            {
                ViderParagraphe();
                FermerListe();
                segments.Add(new Segment
                {
                    Genre = GenreBloc.Titre,
                    NiveauTitre = niveau,
                    Debut = debuts[index],
                    Longueur = fins[index] - debuts[index],
                    Texte = coupe.Slice(i + 1).Trim().ToString()
                });
                continue;
            }

            // Citation > ...
            if (coupe.StartsWith("> ") || (coupe.Length == 1 && coupe[0] == '>'))
            {
                ViderParagraphe();
                FermerListe();
                segments.Add(new Segment
                {
                    Genre = GenreBloc.Citation,
                    Debut = debuts[index],
                    Longueur = fins[index] - debuts[index],
                    Texte = coupe.Length > 2 ? coupe.Slice(2).ToString() : string.Empty
                });
                continue;
            }

            // Puces : - ou * suivis d'un espace.
            if (coupe.StartsWith("- ")
                || coupe.StartsWith("* "))
            {
                ViderParagraphe();
                AjouterElementListe(coupe.Slice(2).ToString(), false, index);
                continue;
            }

            // Numéros : 1. , 2. ... (n'importe quel nombre,
            // comme en Markdown). Chiffres ASCII seulement
            // (C24) : int.TryParse acceptait signe et espaces
            // ("-1. x", "+1. x", " 1. x" lus comme des listes)
            // et dépendait de la culture du thread pour les
            // chiffres non ASCII.
            int point = coupe.IndexOf(". ");
            if (point > 0 && EstNombreAscii(coupe.Slice(0, point)))
            {
                ViderParagraphe();
                AjouterElementListe(coupe.Slice(point + 2).ToString(), true, index);
                continue;
            }

            // Tableau GFM : la ligne courante est un en-tête si
            // la ligne suivante est une séparation valide du
            // même nombre de cellules. Placé après toutes les
            // classifications de bloc (clôture, règle, titre,
            // citation, listes) : un « > | a | » reste une
            // citation et un « - a | b » un élément de liste —
            // le tableau ne naît qu'en texte libre, et il
            // interrompt le paragraphe courant (l'en-tête n'en
            // fait pas partie). Les rangées sont d'abord
            // recueillies et vérifiées : une rangée à nombre de
            // cellules incohérent annule le tableau entier
            // (spec v60 : mal formé = paragraphe littéral) —
            // l'en-tête retombe alors dans le paragraphe
            // ci-dessous, et ses lignes suivantes aussi.
            if (index + 1 < debuts.Count
                && EssayerOuvrirTableau(markdown, debuts, fins, index, coupe,
                    out List<string>? cellulesEntete, out List<AlignementColonne>? alignements))
            {
                int colonnes = cellulesEntete!.Count;
                var rangees = new List<List<string>>();
                bool tronque = false;
                bool coherent = true;
                int cellulesStockees = colonnes;
                int derniereLigne = index + 1;
                int j = index + 2;
                for (; j < debuts.Count; j++)
                {
                    ReadOnlySpan<char> rangeeCoupee =
                        markdown.AsSpan(debuts[j], fins[j] - debuts[j]).TrimEnd();
                    // Fin du tableau : ligne blanche, ligne sans
                    // séparateur | (un paragraphe qui recommence)
                    // ou ligne commençant un autre bloc (clôture,
                    // règle, titre, citation, liste — les
                    // classifications gagnent, comme pour
                    // l'en-tête).
                    if (rangeeCoupee.IsWhiteSpace() || CommenceAutreBloc(rangeeCoupee)) break;
                    List<string> cellules = DecouperCellules(rangeeCoupee, out bool aSeparateur);
                    if (!aSeparateur) break;
                    // Rangée incohérente : pas un tableau du
                    // tout (spec v60 : mal formé = texte
                    // littéral, jamais de complétion ni de
                    // troncature silencieuse des cellules).
                    if (cellules.Count != colonnes)
                    {
                        coherent = false;
                        break;
                    }
                    derniereLigne = j;
                    if (cellulesStockees + colonnes > CellulesMaxTableau)
                    {
                        // Rangée consommée (elle fait partie du
                        // bloc source) mais non stockée : le
                        // tableau géant dégrade proprement au
                        // lieu de produire un nombre d'objets
                        // WPF sans borne au rendu.
                        tronque = true;
                        continue;
                    }
                    rangees.Add(cellules);
                    cellulesStockees += colonnes;
                }
                if (coherent)
                {
                    ViderParagraphe();
                    FermerListe();
                    segments.Add(new Segment
                    {
                        Genre = GenreBloc.Tableau,
                        Debut = debuts[index],
                        Longueur = fins[derniereLigne] - debuts[index],
                        CellulesEntete = cellulesEntete,
                        AlignementsTableau = alignements,
                        RangeesTableau = rangees,
                        TableauTronque = tronque
                    });
                    index = j - 1;
                    continue;
                }
                // Incohérent : chute dans le paragraphe
                // ci-dessous (texte littéral).
            }

            // Ligne de texte : suite du paragraphe courant
            // (les lignes consécutives se collent avec un
            // espace, comme en Markdown).
            FermerListe();
            if (paragrapheLignes == 0) paragraphePremiereLigne = index;
            paragrapheDerniereLigne = index;
            if (paragrapheLignes > 0) paragrapheTexte.Append(' ');
            paragrapheTexte.Append(coupe.Trim());
            paragrapheLignes++;
        }

        ViderParagraphe();
        if (dansBlocCode)
        {
            // Bloc ``` jamais refermé : on l'affiche quand
            // même.
            FermerBlocCode(debuts.Count - 1);
        }
        return segments;
    }

    // Marqueur de liste numérotée : 1 à 9 chiffres ASCII
    // (C24) — ni signe, ni espace, ni chiffre d'une autre
    // culture.
    private static bool EstNombreAscii(ReadOnlySpan<char> texte)
    {
        if (texte.Length == 0 || texte.Length > 9) return false;
        foreach (char c in texte)
        {
            if (c < '0' || c > '9') return false;
        }
        return true;
    }

    // Vrai si tous les caractères valent caractere (règle
    // horizontale). Équivalent du All de l'ancien Segmenter,
    // sans LINQ.
    private static bool TousEgaux(ReadOnlySpan<char> texte, char caractere)
    {
        for (int k = 0; k < texte.Length; k++)
        {
            if (texte[k] != caractere) return false;
        }
        return true;
    }

    // === TABLEAUX GFM ===

    // Bornes propres aux tableaux, en plus des budgets
    // généraux (MaxInputLength, MaxBlocks, MaxInlines) : un
    // tableau est le bloc le plus lourd au rendu (une TableCell
    // + un Paragraph par cellule, layout WPF en O(cellules)).
    // 64 colonnes couvre tout tableau réel ; 20 000 cellules
    // bornent le layout très en dessous du budget MaxInlines
    // par défaut (100 000), qui reste la borne du nombre
    // d'inlines produits.
    private const int ColonnesMaxTableau = 64;
    private const int CellulesMaxTableau = 20_000;

    // Borne de la découpe d'une ligne en cellules : au-delà,
    // le compte est déjà incohérent avec tout en-tête
    // admissible (64) et la découpe s'arrête — une ligne de
    // 500 000 pipes ne matérialise pas 500 000 chaînes.
    private const int CellulesDecoupeMax = 512;

    // Vrai si la ligne commence un autre bloc (clôture de
    // code, règle, titre, citation, liste) : un tableau se
    // termine avant elle. Même classification que la boucle
    // de segmentation, dans le même ordre ; la ligne blanche
    // est testée par l'appelant.
    private static bool CommenceAutreBloc(ReadOnlySpan<char> coupe)
    {
        if (coupe.TrimStart().StartsWith("```")) return true;
        ReadOnlySpan<char> sansEspaces = coupe.Trim();
        if ((sansEspaces.Length >= 3 && TousEgaux(sansEspaces, '-'))
            || (sansEspaces.Length >= 3 && TousEgaux(sansEspaces, '*'))
            || (sansEspaces.Length >= 3 && TousEgaux(sansEspaces, '_'))) return true;
        int niveau = 0;
        int i = 0;
        while (i < coupe.Length && coupe[i] == '#') { niveau++; i++; }
        if (niveau >= 1 && niveau <= 3 && i < coupe.Length && coupe[i] == ' ') return true;
        if (coupe.StartsWith("> ") || (coupe.Length == 1 && coupe[0] == '>')) return true;
        if (coupe.StartsWith("- ") || coupe.StartsWith("* ")) return true;
        int point = coupe.IndexOf(". ");
        return point > 0 && EstNombreAscii(coupe.Slice(0, point));
    }

    // Vrai si la ligne index est un en-tête de tableau GFM :
    // la ligne suivante est une séparation valide (|---|,
    // :---, ---:, :---:) du même nombre de cellules, et
    // l'en-tête ou la séparation contient au moins un « | »
    // (sans pipe, « texte » suivi de « --- » reste le
    // paragraphe + règle d'avant les tableaux : aucun
    // comportement existant ne change). Rend les cellules
    // brutes de l'en-tête (\| restitué en |) et les
    // alignements par colonne.
    private static bool EssayerOuvrirTableau(
        string markdown,
        List<int> debuts,
        List<int> fins,
        int index,
        ReadOnlySpan<char> ligneEntete,
        out List<string>? cellulesEntete,
        out List<AlignementColonne>? alignements)
    {
        cellulesEntete = null;
        alignements = null;
        ReadOnlySpan<char> ligneSeparation =
            markdown.AsSpan(debuts[index + 1], fins[index + 1] - debuts[index + 1]).TrimEnd();
        if (!EssayerLireSeparation(ligneSeparation, out alignements)) return false;
        if (ligneEntete.IndexOf('|') < 0 && ligneSeparation.IndexOf('|') < 0) return false;
        List<string> cellules = DecouperCellules(ligneEntete, out _);
        if (cellules.Count == 0 || cellules.Count > ColonnesMaxTableau) return false;
        if (cellules.Count != alignements!.Count) return false;
        cellulesEntete = cellules;
        return true;
    }

    // Lit une ligne de séparation GFM : cellules séparées par
    // « | », chacune « :? -+ :? » (espaces de bord ignorés),
    // pipes de bord optionnels. Au moins un tiret par cellule
    // et au moins une cellule ; tout autre caractère refuse la
    // ligne entière (elle reste alors ce qu'elle était : une
    // règle si c'est « --- » seul, sinon du texte).
    private static bool EssayerLireSeparation(
        ReadOnlySpan<char> ligne,
        out List<AlignementColonne>? alignements)
    {
        alignements = null;
        ReadOnlySpan<char> texte = ligne.Trim();
        if (texte.Length == 0) return false;
        var lus = new List<AlignementColonne>();
        int debut = 0;
        while (true)
        {
            int pipe = texte.Slice(debut).IndexOf('|');
            ReadOnlySpan<char> cellule = pipe < 0
                ? texte.Slice(debut)
                : texte.Slice(debut, pipe);
            cellule = cellule.Trim();
            if (cellule.Length == 0)
            {
                // Cellule vide : seulement le pipe de bord
                // (début ou fin de ligne). Un « || » au milieu
                // refuse la ligne.
                if (debut != 0 && pipe >= 0) return false;
                if (debut == 0 && pipe < 0) return false;
            }
            else
            {
                bool gauche = cellule[0] == ':';
                bool droite = cellule[^1] == ':';
                int a = gauche ? 1 : 0;
                int b = droite ? cellule.Length - 1 : cellule.Length;
                if (b - a < 1) return false;
                for (int k = a; k < b; k++)
                {
                    if (cellule[k] != '-') return false;
                }
                lus.Add(gauche && droite ? AlignementColonne.Centre
                    : droite ? AlignementColonne.Droite
                    : gauche ? AlignementColonne.Gauche
                    : AlignementColonne.Aucun);
                if (lus.Count > ColonnesMaxTableau) return false;
            }
            if (pipe < 0) break;
            debut += pipe + 1;
            if (debut > texte.Length) break;
        }
        if (lus.Count == 0) return false;
        alignements = lus;
        return true;
    }

    // Découpe une ligne de tableau en cellules brutes : le
    // séparateur est « | » non échappé hors code inline ;
    // « \| » devient un pipe littéral dans la cellule,
    // « \\ » reste deux barres obliques (le pipe qui suit
    // sépare alors, comme en GFM), et un « | » entre accents
    // graves ne sépare pas (contenu littéral ; accent sans
    // fermeture : littéral, les « | » séparent). Les pipes de
    // bord optionnels ne produisent pas de cellule vide.
    // Chaque cellule est élaguée (Trim) : les espaces de
    // présentation autour des pipes ne font pas partie du
    // contenu. aSeparateur dit si au moins un séparateur a
    // été consommé (une ligne ne contenant que des « \| »
    // n'est pas une rangée).
    private static List<string> DecouperCellules(ReadOnlySpan<char> ligne, out bool aSeparateur)
    {
        aSeparateur = false;
        var cellules = new List<string>();
        var courant = new StringBuilder();
        bool premierCaractere = true;
        bool dernierEtaitPipe = false;
        for (int k = 0; k < ligne.Length; k++)
        {
            char c = ligne[k];
            if (c == '\\' && k + 1 < ligne.Length && ligne[k + 1] == '|')
            {
                courant.Append('|');
                k++;
                premierCaractere = false;
                dernierEtaitPipe = false;
                continue;
            }
            if (c == '\\' && k + 1 < ligne.Length && ligne[k + 1] == '\\')
            {
                courant.Append("\\\\");
                k++;
                premierCaractere = false;
                dernierEtaitPipe = false;
                continue;
            }
            if (c == '`')
            {
                int fermeture = ligne.Slice(k + 1).IndexOf('`');
                if (fermeture >= 0)
                {
                    courant.Append(ligne.Slice(k, fermeture + 2));
                    k += fermeture + 1;
                    premierCaractere = false;
                    dernierEtaitPipe = false;
                    continue;
                }
                courant.Append(c);
                premierCaractere = false;
                dernierEtaitPipe = false;
                continue;
            }
            if (c == '|')
            {
                aSeparateur = true;
                if (!premierCaractere)
                {
                    cellules.Add(courant.ToString().Trim());
                    courant.Length = 0;
                    // Compte déjà incohérent avec tout en-tête
                    // admissible : arrêter la découpe (le
                    // compte rejette la ligne partout où il
                    // est lu).
                    if (cellules.Count > CellulesDecoupeMax) return cellules;
                }
                premierCaractere = false;
                dernierEtaitPipe = true;
                continue;
            }
            if (!char.IsWhiteSpace(c)) premierCaractere = false;
            dernierEtaitPipe = false;
            courant.Append(c);
        }
        if (!dernierEtaitPipe || cellules.Count == 0)
        {
            cellules.Add(courant.ToString().Trim());
        }
        return cellules;
    }

    // === SCANNER INLINE (réplique de l'ancien AjouterInline) ===
    // Récursif : le contenu d'un gras/italique est re-parsé,
    // donc un italique dans un gras marche. Marqueurs :
    // `code`, **gras**, *italique*, [texte](url). La
    // fermeture cherchée est la première après l'ouverture ;
    // un marqueur sans fermeture (ou à contenu vide) reste du
    // texte brut. Le texte brut s'accumule dans un tampon et
    // les TextInline adjacents fusionnent en un seul (l'ancien
    // code émettait un Run par morceau, le modèle fusionne).
    // La récursion gras/italique est bornée par profondeurMax
    // (voir Parse) : à la profondeur maximale, ** et * partent
    // au tampon comme du texte littéral et le balayage
    // continue à la même profondeur.
    private static IReadOnlyList<MarkdownInline> AnalyserInline(string texte, int profondeur, int profondeurMax, BudgetInlines budget)
    {
        List<MarkdownInline> inlines = new List<MarkdownInline>();
        if (texte.Length == 0) return inlines.AsReadOnly();

        // Budget épuisé : le texte survit en brut, sans
        // formatage (et sans récursion).
        if (budget.Epuise)
        {
            if (ContientMarqueur(texte, 0)) budget.Coupe = true;
            inlines.Add(new TextInline(texte));
            return inlines.AsReadOnly();
        }

        // Chemin rapide sans marqueur (titres, éléments de
        // liste, paragraphes ordinaires : la majorité des
        // appels sur un document réaliste, MAX-04) : un seul
        // TextInline, aucune copie — le texte est déjà une
        // chaîne du segment. Même émission que le balayage
        // complet ci-dessous (un TextInline, un budget
        // consommé) ; le cas budget épuisé est déjà traité
        // plus haut.
        if (ProchainMarqueur(texte, 0) == texte.Length)
        {
            budget.Consommer();
            inlines.Add(new TextInline(texte));
            return inlines.AsReadOnly();
        }

        // Texte brut en attente d'émission. Cas courant : une
        // tranche contiguë de « texte » (sliceDebut..sliceFin),
        // émise en un seul Substring — l'ancien StringBuilder
        // copiait chaque run deux fois (Append puis ToString)
        // et s'allouait à chaque appel. Le StringBuilder ne
        // naît que si un marqueur littéral (` * [ sans
        // fermeture) s'intercale dans le texte en attente.
        StringBuilder? tampon = null;
        int sliceDebut = -1;
        int sliceFin = -1;
        void ViderTexte()
        {
            if (tampon != null)
            {
                if (tampon.Length == 0) return;
                inlines.Add(new TextInline(tampon.ToString()));
                budget.Consommer();
                tampon.Length = 0;
                return;
            }
            if (sliceDebut < 0) return;
            inlines.Add(new TextInline(texte.Substring(sliceDebut, sliceFin - sliceDebut)));
            budget.Consommer();
            sliceDebut = -1;
            sliceFin = -1;
        }
        void AjouterBrut(int debut, int fin)
        {
            if (fin <= debut) return;
            if (tampon != null) { tampon.Append(texte, debut, fin - debut); return; }
            if (sliceDebut < 0) { sliceDebut = debut; sliceFin = fin; return; }
            if (sliceFin == debut) { sliceFin = fin; return; }
            tampon = new StringBuilder();
            tampon.Append(texte, sliceDebut, sliceFin - sliceDebut);
            sliceDebut = -1;
            sliceFin = -1;
            tampon.Append(texte, debut, fin - debut);
        }
        void AjouterLitteral(string litteral)
        {
            if (tampon == null)
            {
                tampon = new StringBuilder();
                if (sliceDebut >= 0) tampon.Append(texte, sliceDebut, sliceFin - sliceDebut);
                sliceDebut = -1;
                sliceFin = -1;
            }
            tampon.Append(litteral);
        }

        int i = 0;
        // Positions mémorisées du prochain ']' et du prochain
        // ')' (C13) : sans elles, chaque '[' relançait un
        // IndexOf jusqu'à la fin du texte — 200 000 '['
        // prenaient ~1 s (quadratique). -2 = pas encore
        // cherché, -1 = absent (toute recherche ultérieure
        // donne aussi -1). Un ']' déjà trouvé après la
        // position courante est forcément le premier ']'
        // après elle : on le réutilise. Même logique pour ')'
        // (les débuts de recherche ne reculent jamais).
        int prochainFermant = -2;
        int prochainParen = -2;
        // Dernier couple (finTexte, finUrl) rejeté : les '['
        // imbriqués partagent le même couple et la même URL, la
        // revalider à chaque '[' coûtait un substring du
        // libellé (O(n)) et un TryCreate par crochet —
        // quadratique mesuré : 80 000 '[' + « a](javascript:…) »
        // prenaient ~90 s. Le couple rejeté est mémorisé, la
        // validation elle-même travaille sur un span (voir
        // EssayerUriAutorisee) et le libellé n'est matérialisé
        // qu'après acceptation.
        int rejetTexte = -1;
        int rejetUrl = -1;
        while (i < texte.Length)
        {
            if (budget.Epuise)
            {
                if (ContientMarqueur(texte, i)) budget.Coupe = true;
                AjouterBrut(i, texte.Length);
                break;
            }

            // Code `...` (littéral, pas de formatage dedans).
            if (texte[i] == '`')
            {
                int fin = texte.IndexOf('`', i + 1);
                if (fin > i + 1)
                {
                    ViderTexte();
                    inlines.Add(new CodeInline(texte.Substring(i + 1, fin - (i + 1))));
                    budget.Consommer();
                    i = fin + 1;
                    continue;
                }
                AjouterLitteral("`");
                i++;
                continue;
            }

            // Gras **...** (vérifié avant l'italique simple).
            if (i + 1 < texte.Length && texte[i] == '*' && texte[i + 1] == '*')
            {
                if (profondeur < profondeurMax)
                {
                    int fin = texte.IndexOf("**", i + 2, StringComparison.Ordinal);
                    if (fin > i + 2)
                    {
                        ViderTexte();
                        budget.Consommer();
                        inlines.Add(new BoldInline(
                            AnalyserInline(texte.Substring(i + 2, fin - (i + 2)), profondeur + 1, profondeurMax, budget)));
                        i = fin + 2;
                        continue;
                    }
                }
                AjouterLitteral("**");
                i += 2;
                continue;
            }

            // Italique *...*.
            if (texte[i] == '*')
            {
                if (profondeur < profondeurMax)
                {
                    int fin = texte.IndexOf('*', i + 1);
                    if (fin > i + 1)
                    {
                        ViderTexte();
                        budget.Consommer();
                        inlines.Add(new ItalicInline(
                            AnalyserInline(texte.Substring(i + 1, fin - (i + 1)), profondeur + 1, profondeurMax, budget)));
                        i = fin + 1;
                        continue;
                    }
                }
                AjouterLitteral("*");
                i++;
                continue;
            }

            // Lien [texte](url). Schémas autorisés seulement
            // (http, https, mailto — C3) : javascript:, file:
            // et les liens relatifs (/page, notes.md) restent
            // du texte brut, jamais un lien cliquable. Le
            // libellé est du texte brut (pas de re-parse).
            if (texte[i] == '[')
            {
                int finTexte;
                if (prochainFermant == -1) finTexte = -1;
                else if (prochainFermant > i) finTexte = prochainFermant;
                else
                {
                    finTexte = texte.IndexOf(']', i + 1);
                    prochainFermant = finTexte;
                }
                if (finTexte > i + 1 && finTexte + 1 < texte.Length && texte[finTexte + 1] == '(')
                {
                    int finUrl;
                    if (prochainParen == -1) finUrl = -1;
                    else if (prochainParen >= finTexte + 2) finUrl = prochainParen;
                    else
                    {
                        finUrl = texte.IndexOf(')', finTexte + 2);
                        prochainParen = finUrl;
                    }
                    if (finUrl > finTexte + 2 && !(finTexte == rejetTexte && finUrl == rejetUrl))
                    {
                        if (EssayerUriAutorisee(
                                texte.AsSpan(finTexte + 2, finUrl - (finTexte + 2)), out Uri? uri)
                            && uri != null)
                        {
                            ViderTexte();
                            budget.Consommer();
                            inlines.Add(new LinkInline(texte.Substring(i + 1, finTexte - (i + 1)), uri));
                            i = finUrl + 1;
                            continue;
                        }
                        rejetTexte = finTexte;
                        rejetUrl = finUrl;
                    }
                }
                AjouterLitteral("[");
                i++;
                continue;
            }

            // Texte brut jusqu'au prochain marqueur.
            int prochain = ProchainMarqueur(texte, i);
            if (prochain <= i)
            {
                // Inatteignable : les branches ci-dessus ont
                // déjà consommé `, * et [ à la position i, donc
                // ProchainMarqueur rend au moins i + 1. Garde
                // anti-boucle infinie, au cas où l'ordre des
                // branches changerait un jour.
                AjouterBrut(i, i + 1);
                i++;
                continue;
            }
            AjouterBrut(i, prochain);
            i = prochain;
        }
        ViderTexte();
        return inlines.AsReadOnly();
    }

    // Marqueurs inline cherchés par IndexOfAny (recherche
    // vectorisée de .NET) plutôt qu'une boucle caractère par
    // caractère : mêmes positions, moins de travail sur les
    // longs runs de texte brut (MAX-04).
    private static readonly char[] MarqueursInline = { '`', '*', '[' };

    private static int ProchainMarqueur(string texte, int depart)
    {
        int index = texte.IndexOfAny(MarqueursInline, depart);
        return index < 0 ? texte.Length : index;
    }

    // Schémas de lien autorisés (C3) : http, https et mailto
    // seulement. Tout le reste (javascript:, file:, data:,
    // schémas d'applications...) est refusé dès l'analyse :
    // le modèle ne contient jamais de lien hostile, et le
    // rendu revérifie au clic (défense en profondeur).
    // Longueur maximale d'une URL de lien : au-delà, le lien
    // reste du texte littéral. Borne le travail de TryCreate
    // et la longueur de la chaîne passée à ShellExecute au
    // clic ; les URL légitimes (même signées) tiennent très
    // en dessous.
    private const int LongueurUrlMax = 8192;

    // Validation d'une URL de lien, sur span (aucune
    // allocation avant l'acceptation presque certaine) :
    // élagage des espaces de bord (Uri.TryCreate les élague
    // aussi, comportement conservé), longueur bornée,
    // préfixe de schéma autorisé, aucun caractère de contrôle
    // brut (C0 ou DEL — TryCreate les échapperait, mais une
    // URL Markdown légitime n'en contient jamais), paramètre
    // mailto « attach » refusé (certains clients de courriel
    // l'interprètent comme une pièce jointe locale à
    // joindre au brouillon), puis TryCreate et revérification
    // du schéma parsé (le contrôle autoritaire).
    private static bool EssayerUriAutorisee(ReadOnlySpan<char> urlBrute, out Uri? uri)
    {
        uri = null;
        ReadOnlySpan<char> url = urlBrute.Trim();
        if (url.Length == 0 || url.Length > LongueurUrlMax) return false;
        bool mailto = url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase);
        if (!mailto
            && !url.StartsWith("http:", StringComparison.OrdinalIgnoreCase)
            && !url.StartsWith("https:", StringComparison.OrdinalIgnoreCase)) return false;
        foreach (char c in url)
        {
            if (c < 0x20 || c == 0x7F) return false;
        }
        if (mailto && ContientParametreAttach(url)) return false;
        if (!Uri.TryCreate(url.ToString(), UriKind.Absolute, out uri) || uri == null) return false;
        return EstSchemaAutorise(uri);
    }

    // Vrai si la requête mailto (après '?') contient un
    // paramètre nommé « attach » (séparateurs '&' et ';',
    // casse ignorée).
    private static bool ContientParametreAttach(ReadOnlySpan<char> url)
    {
        int question = url.IndexOf('?');
        if (question < 0) return false;
        ReadOnlySpan<char> requete = url.Slice(question + 1);
        while (true)
        {
            int separateur = requete.IndexOfAny('&', ';');
            ReadOnlySpan<char> parametre = separateur < 0 ? requete : requete.Slice(0, separateur);
            int egal = parametre.IndexOf('=');
            ReadOnlySpan<char> nom = egal < 0 ? parametre : parametre.Slice(0, egal);
            if (nom.Equals("attach", StringComparison.OrdinalIgnoreCase)) return true;
            if (separateur < 0) return false;
            requete = requete.Slice(separateur + 1);
        }
    }

    // Vrai si le texte contient un marqueur inline à partir
    // de depart (sert à signaler une coupe de budget quand du
    // formatage a réellement été supprimé).
    private static bool ContientMarqueur(string texte, int depart)
        => texte.IndexOfAny(MarqueursInline, depart) >= 0;

    private static bool EstSchemaAutorise(Uri uri)
    {
        string schema = uri.Scheme;
        return schema == "http" || schema == "https" || schema == "mailto";
    }
}
