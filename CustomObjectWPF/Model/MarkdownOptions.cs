// CustomObjectWPF — MarkdownOptions (nouveau v59)
//
// Options du parseur et du rendu Markdown publics (Lot 1B
// v59) : limites de ressources pour MarkdownParser.Parse et
// réglages visuels pour MarkdownRenderer. Les valeurs par
// défaut reproduisent exactement le rendu actuel de l'aperçu
// Markdown de RichTextBoxCustom (mêmes couleurs, même police
// de code, mêmes tailles de titres, même espacement). Les
// pinceaux par défaut sont gelés (PinceauHelper) : ils se
// partagent sans risque entre threads et ne se modifient pas
// en place — on remplace le pinceau entier.

using System.Windows.Media;

namespace CustomObjectWPF.Model;

/// <summary>
/// Options d'analyse et de rendu Markdown : limites de
/// ressources (longueur d'entrée, nombre de blocs, profondeur
/// d'imbrication) lues par <see cref="MarkdownParser"/>, et
/// réglages visuels (pinceaux, police de code, tailles de
/// titres, espacement) lus par le rendu. Toutes les valeurs
/// par défaut reproduisent le rendu actuel de l'aperçu
/// Markdown du RichTextBox. Une instance se modifie librement
/// avant usage ; les valeurs dangereuses sont bornées à
/// l'usage (voir chaque limite).
/// </summary>
public sealed class MarkdownOptions
{
    /// <summary>
    /// Nombre maximal de caractères analysés (unités UTF-16,
    /// comme string.Length). Une entrée plus longue n'est
    /// analysée que sur ses premiers MaxInputLength caractères
    /// et <see cref="MarkdownDocument.Truncated"/> vaut vrai ;
    /// les bornes source des blocs restent relatives au début
    /// de l'entrée d'origine. Zéro ou négatif = illimité (à
    /// réserver aux entrées de confiance). Défaut : 1 000 000.
    /// </summary>
    public int MaxInputLength { get; set; } = 1_000_000;

    /// <summary>
    /// Nombre maximal de blocs produits. Au-delà, les blocs
    /// suivants ne sont pas ajoutés et
    /// <see cref="MarkdownDocument.Truncated"/> vaut vrai.
    /// Zéro ou négatif = illimité. Défaut : 10 000.
    /// </summary>
    public int MaxBlocks { get; set; } = 10_000;

    /// <summary>
    /// Nombre maximal d'éléments inline (textes, codes, gras,
    /// italiques, liens) et d'éléments de liste produits dans
    /// tout le document. MaxBlocks borne les blocs, pas leur
    /// contenu : sans ce budget, un paragraphe ou une liste
    /// unique produirait des centaines de milliers d'inlines
    /// (autant d'objets WPF au rendu). Au-delà du budget, le
    /// texte restant est émis en texte brut sans formatage,
    /// les éléments de liste excédentaires sont abandonnés,
    /// et <see cref="MarkdownDocument.Truncated"/> vaut vrai.
    /// Zéro ou négatif = illimité (à réserver aux entrées de
    /// confiance). Défaut : 100 000.
    /// </summary>
    public int MaxInlines { get; set; } = 100_000;

    /// <summary>
    /// Profondeur maximale d'imbrication gras/italique : 1
    /// autorise un niveau d'emphase, 2 autorise par exemple un
    /// italique dans un gras. À la profondeur maximale, les
    /// marqueurs ** et * sont émis comme texte littéral (ils
    /// restent visibles) au lieu de récursier, ce qui protège
    /// la pile contre les imbrications hostiles. La valeur
    /// effective est bornée entre 1 et 64 à l'usage. Défaut :
    /// 16.
    /// </summary>
    public int MaxInlineDepth { get; set; } = 16;

    /// <summary>
    /// Pinceau du texte des liens. Défaut : #FF0066CC, gelé.
    /// </summary>
    public Brush LinkBrush { get; set; } = PinceauHelper.Gele(Color.FromRgb(0x00, 0x66, 0xCC));

    /// <summary>
    /// Fond des blocs de code (```). Défaut : #FFF5F5F5, gelé.
    /// </summary>
    public Brush CodeBlockBackground { get; set; } = PinceauHelper.Gele(Color.FromRgb(0xF5, 0xF5, 0xF5));

    /// <summary>
    /// Fond du code inline (`...`). Défaut : #FFF0F0F0, gelé.
    /// </summary>
    public Brush InlineCodeBackground { get; set; } = PinceauHelper.Gele(Color.FromRgb(0xF0, 0xF0, 0xF0));

    /// <summary>
    /// Pinceau de la bordure gauche des citations (&gt;).
    /// Défaut : #FFCCCCCC, gelé.
    /// </summary>
    public Brush QuoteBorderBrush { get; set; } = PinceauHelper.Gele(Color.FromRgb(0xCC, 0xCC, 0xCC));

    /// <summary>
    /// Pinceau du trait des règles horizontales (---).
    /// Défaut : #FFCCCCCC, gelé.
    /// </summary>
    public Brush RuleBrush { get; set; } = PinceauHelper.Gele(Color.FromRgb(0xCC, 0xCC, 0xCC));

    /// <summary>
    /// Police du code, blocs et inline. Défaut : Consolas.
    /// </summary>
    public FontFamily CodeFontFamily { get; set; } = new FontFamily("Consolas");

    /// <summary>
    /// Taille de police des titres de niveau 1 (#). Défaut :
    /// 24.
    /// </summary>
    public double Heading1FontSize { get; set; } = 24;

    /// <summary>
    /// Taille de police des titres de niveau 2 (##). Défaut :
    /// 20.
    /// </summary>
    public double Heading2FontSize { get; set; } = 20;

    /// <summary>
    /// Taille de police des titres de niveau 3 (###). Défaut :
    /// 16.
    /// </summary>
    public double Heading3FontSize { get; set; } = 16;

    /// <summary>
    /// Espacement vertical sous les paragraphes et les blocs
    /// de code (marge basse, en unités WPF). Défaut : 8.
    /// </summary>
    public double ParagraphSpacing { get; set; } = 8;
}
