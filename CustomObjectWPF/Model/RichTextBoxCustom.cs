// CustomObjectWPF — RichTextBoxCustom (nouveau v51)
//
// Réinvention du RichTextBox, mode « Word » : une barre d'outils de mise
// en forme (police, taille, gras/italique/souligné/barré, couleurs,
// alignement, puces, numéros, annuler/rétablir, effacer la mise en forme)
// au-dessus de la zone de texte, affichée par ShowToolbar, qui se
// replie dans un menu hamburger (≡) quand le contrôle est trop étroit
// (comme le collapse d'une navbar Bootstrap). Mode lecture Markdown
// (MarkdownPreview, comme Obsidian) : le texte source s'affiche mis en
// forme, avec un bouton de bascule visible « Source ⇄ Aperçu » dans
// la barre (v53). En aperçu, un clic sur un bloc rendu révèle sa
// source Markdown pour l'éditer sur place (v54) : en sortant du bloc,
// il se re-rend et Text est mis à jour. Une barre de statut en bas
// affiche les compteurs (ShowStatusBar, vrai par défaut, v53) :
// elle reste visible avec la barre d'outils, dans tous les modes
// (source, aperçu, édition de bloc), et les compteurs suivent la
// frappe en direct, y compris pendant l'édition d'un bloc (v54).
// Les textes du contrôle (infobulles, barre de statut,
// correcteur) sont embarqués en FR/EN/DE/ES (v55) : la langue
// suit UiLanguage (ou la Language héritée), repli anglais hors
// des 4 langues. La résolution de langue vit dans
// LanguageResolver (Common.cs, v56) ; Text est lié TwoWay par
// défaut et les poses silencieuses passent par SilentUpdate
// (Common.cs, v56).
// Wrapper Control (comme PasswordBoxCustom) autour d'un vrai RichTextBox :
// la barre d'outils et l'aperçu imposent un conteneur, et on garde le
// Document / la sélection du RichTextBox d'origine.
// UNE seule série de propriétés pour TOUS les boutons de la barre
// (ToolbarButtonBackground / Hover / Pressed / Active / Foreground /
// CornerRadius) : le même réglage pour chaque bouton, pas 60 propriétés.
// Chaque bouton a sa propre icône dessinée en code (formes géométriques),
// dont la couleur suit le Foreground (icônes non changeables).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Zone de texte riche avec barre d'outils « Word » (ShowToolbar) et
/// lecture Markdown (MarkdownPreview). Le texte brut (ou la source
/// Markdown) passe par Text ; le document mis en forme par Document.
/// Ses propres textes (infobulles, statut, correcteur) suivent
/// UiLanguage (ou la Language héritée), textes FR/EN/DE/ES embarqués.
/// </summary>
public class RichTextBoxCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// Texte brut du contrôle (ou source Markdown quand MarkdownPreview
    /// est vrai). Lecture/écriture dans les deux sens avec la zone
    /// interne. Poser Text remplace le document (mise en forme
    /// perdue) — sauf si le texte posé est le même que le texte
    /// actuel à retours de ligne près : le document, et son
    /// historique Undo/Redo, sont alors conservés (v57, W10).
    /// Lié TwoWay par défaut (BindsTwoWayByDefault, v56) : un Binding
    /// sans Mode explicite remonte la frappe dans la source, comme
    /// le TextBox de WPF — avant, il fallait écrire Mode=TwoWay ou
    /// relire Text en code (constat MesFilms). La remontée se fait
    /// à chaque changement (UpdateSourceTrigger PropertyChanged,
    /// le défaut de la métadonnée), pas seulement à la perte de
    /// focus comme le TextBox de WPF : les compteurs et les
    /// aperçus liés suivent la frappe en direct.
    ///   &lt;custom:RichTextBoxCustom Text="{Binding Critique}" /&gt;
    /// Pour charger un texte sans lever TextChanged, poser dans
    /// un scope SilentUpdate (Common.cs) : la valeur et le Binding
    /// circulent, l'événement est retenu. null est ramené à ""
    /// (coercition, comme le TextBox de WPF : un Binding peut
    /// pousser null, Text ne vaut jamais null).
    /// </summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(RichTextBoxCustom),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnTextChanged,
                CoerceTextValue));

    /// <summary>
    /// Document mis en forme (FlowDocument du RichTextBox interne).
    /// null (défaut) = un document vide tout neuf, créé au chargement.
    /// Lié TwoWay par défaut (BindsTwoWayByDefault, v57,
    /// décision 5.3) : un Binding sans Mode explicite reçoit le
    /// document courant quand il change (frappe, pose de Text),
    /// comme Text. SearchText, lui, reste non-TwoWay (état
    /// d'interface transitoire).
    /// </summary>
    public static readonly DependencyProperty DocumentProperty =
        DependencyProperty.Register(
            nameof(Document),
            typeof(FlowDocument),
            typeof(RichTextBoxCustom),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnDocumentChanged));

    /// <summary>
    /// Affiche la barre d'outils de mise en forme au-dessus du texte.
    /// Faux par défaut : le contrôle ressemble à un RichTextBox normal.
    /// </summary>
    public static readonly DependencyProperty ShowToolbarProperty =
        DependencyProperty.Register(
            nameof(ShowToolbar),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Mode lecture Markdown (comme Obsidian) : le texte s'affiche mis
    /// en forme au lieu de la zone d'édition. Les boutons de mise en
    /// forme sont désactivés dans ce mode, sauf le bouton de bascule
    /// « Source ⇄ Aperçu » (v53, P8) qui permet de revenir à l'édition
    /// et le bouton de recherche (v58 : la recherche agit alors sur
    /// le texte rendu de l'aperçu). La bascule n'apparaît qu'en mode
    /// Markdown (demande Samuel v58) : cachée tant que l'aperçu n'a
    /// jamais été activé (contrôle texte riche ordinaire), visible
    /// dès la première activation de l'aperçu et ensuite aussi en
    /// vue Source (pour pouvoir retourner à l'aperçu), épinglée dans
    /// la barre (jamais reléguée au menu hamburger).
    /// En aperçu, chaque bloc rendu (paragraphe, titre, liste,
    /// citation, bloc de code, règle) est éditable par révélation de
    /// sa source (v54) : un clic sur le bloc affiche sa source
    /// Markdown dans un champ d'édition, et en sortant du bloc (clic
    /// ailleurs, Tab, Ctrl+Entrée) le bloc se re-rend et Text est mis
    /// à jour (TextChanged est levé). Échap annule l'édition du bloc.
    /// Un clic sous le dernier bloc ajoute un nouveau bloc à la fin.
    /// Honnêteté : ce n'est PAS du WYSIWYG caractère par caractère
    /// dans le rendu — on édite la source du bloc, pas le texte mis
    /// en forme. IsReadOnly = true désactive aussi l'édition de bloc
    /// (l'aperçu redevient une lecture seule, sélection et copie
    /// restent possibles) ; MarkdownBlockEditingEnabled = false
    /// (v57) la désactive aussi, sans rendre le mode source en
    /// lecture seule. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty MarkdownPreviewProperty =
        DependencyProperty.Register(
            nameof(MarkdownPreview),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false, OnMarkdownPreviewChanged));

    /// <summary>
    /// Édition de bloc dans l'aperçu Markdown (nouveau v57) :
    /// vrai (défaut) = un clic (ou Entrée / F2) sur un bloc rendu
    /// révèle sa source pour l'éditer sur place, comme depuis la
    /// v54, et un clic dans le vide sous le document commence un
    /// nouveau bloc. Faux = l'aperçu reste en lecture : les blocs
    /// ne passent plus en édition (ni au clic, ni au clavier),
    /// mais la sélection et la copie du texte rendu restent
    /// possibles. Contrairement à IsReadOnly, le mode source
    /// reste éditable : seul le geste d'édition dans l'aperçu est
    /// coupé. Passer à faux pendant une édition de bloc la
    /// confirme (le travail tapé n'est pas perdu), comme
    /// IsReadOnly. En XAML : MarkdownBlockEditingEnabled="False".
    /// </summary>
    public static readonly DependencyProperty MarkdownBlockEditingEnabledProperty =
        DependencyProperty.Register(
            nameof(MarkdownBlockEditingEnabled),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(true, OnMarkdownBlockEditingEnabledChanged));

    /// <summary>
    /// Zoom de la zone d'édition (éditeur + aperçu). 1,0 par défaut,
    /// borné entre 0,5 et 3,0.
    /// </summary>
    public static readonly DependencyProperty ZoomProperty =
        DependencyProperty.Register(
            nameof(Zoom),
            typeof(double),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(1.0, OnZoomChanged));

    /// <summary>
    /// Texte recherché par FindNext / FindPrevious (recherche
    /// insensible à la casse, avec retour au début en fin de document).
    /// Vide par défaut : FindNext / FindPrevious ne font rien.
    /// </summary>
    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(
            nameof(SearchText),
            typeof(string),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(string.Empty, OnSearchTextChanged));

    private static readonly DependencyPropertyKey WordCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(WordCount),
            typeof(int),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(0));

    public static readonly DependencyProperty WordCountProperty =
        WordCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CharacterCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(CharacterCount),
            typeof(int),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(0));

    public static readonly DependencyProperty CharacterCountProperty =
        CharacterCountPropertyKey.DependencyProperty;

    /// <summary>
    /// Lecture seule (le texte ne s'édite plus, la sélection reste
    /// possible). Relayé au RichTextBox interne. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty IsReadOnlyProperty =
        DependencyProperty.Register(
            nameof(IsReadOnly),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false, OnIsReadOnlyChanged));

    /// <summary>
    /// Correcteur orthographique du RichTextBox interne (soulignés
    /// rouges). Relayé via SpellCheck.SetIsEnabled. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty SpellCheckEnabledProperty =
        DependencyProperty.Register(
            nameof(SpellCheckEnabled),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false, OnSpellCheckChanged));

    /// <summary>
    /// Langue des textes du contrôle (infobulles de la barre
    /// d'outils, barre de statut, correcteur orthographique) :
    /// une étiquette BCP 47 ("fr-FR", "en-US", "de-DE",
    /// "es-ES"...). Vide (défaut) = suit la Language héritée
    /// (celle de la fenêtre). Textes embarqués FR/EN/DE/ES ;
    /// une autre langue retombe en anglais pour les textes, et
    /// le correcteur suit UiLanguage (v57, C12 ; sans
    /// UiLanguage, il garde la Language héritée telle quelle).
    /// La résolution (langue effective, table, correcteur) est
    /// partagée : LanguageResolver (Common.cs, v56).
    /// </summary>
    public static readonly DependencyProperty UiLanguageProperty =
        DependencyProperty.Register(
            nameof(UiLanguage),
            typeof(string),
            typeof(RichTextBoxCustom),
            new PropertyMetadata("", OnUiLanguageChanged));

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif. Défaut : 10.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Texte d'aide affiché quand le document est vide (ex. « Écris
    /// ton texte... »). Vide (défaut) = pas de texte d'aide.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(string.Empty));

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Néon) : les 6 DPs sont
    // déclarés ici, le rendu est factorisé dans BadgeHelper (Common.cs).
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    // --- Barre d'outils : UNE seule série pour TOUS les boutons ---
    // (demande de Samuel : le même réglage pour chaque bouton, pour
    // éviter 60 propriétés). null = retombée neutre (voir
    // RefreshBarreOutils : transparent / survol et appuyé semi-
    // transparents / actif bleu pâle).

    /// <summary>
    /// Fond de la barre d'outils. null (défaut) = transparent (le fond
    /// du contrôle passe à travers).
    /// </summary>
    public static readonly DependencyProperty ToolbarBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged));

    /// <summary>
    /// Fond de chaque bouton de la barre. null (défaut) = transparent
    /// (boutons plats, comme dans Word).
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged));

    /// <summary>
    /// Fond d'un bouton de la barre au survol. null (défaut) = noir à
    /// 8 % (visible sur fond clair comme sur fond sombre).
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonHoverBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged));

    /// <summary>
    /// Fond d'un bouton de la barre quand on appuie dessus. null
    /// (défaut) = noir à 16 %.
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonPressedBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonPressedBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged));

    /// <summary>
    /// Fond d'un bouton de la barre quand il est actif (ex. : gras
    /// activé sur la sélection). null (défaut) = bleu pâle #FFC7E8F3.
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonActiveBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonActiveBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged));

    /// <summary>
    /// Couleur des icônes et du texte des boutons de la barre. null
    /// (défaut) = hérite du Foreground du contrôle.
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonForegroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonForeground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged));

    /// <summary>
    /// Coins arrondis des boutons de la barre. Défaut : 4.
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonCornerRadius),
            typeof(CornerRadius),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(new CornerRadius(4)));

    /// <summary>
    /// Affiche la barre de statut en bas du controle (nombre de mots
    /// et de caracteres, comme dans Word). Les compteurs restent
    /// lisibles par les proprietes WordCount / CharacterCount, meme
    /// quand la barre est cachee. Vrai par defaut (v53, P12).
    /// Visible dans tous les modes (barre d'outils affichee ou
    /// non, apercu Markdown, edition de bloc) : seul
    /// ShowStatusBar = faux la cache (v54, lot J).
    /// </summary>
    public static readonly DependencyProperty ShowStatusBarProperty =
        DependencyProperty.Register(
            nameof(ShowStatusBar),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(true, OnShowStatusBarChanged));

    /// <summary>
    /// Fond de la liste deroulante de la police et de la taille
    /// (barre d'outils). null (defaut) = fond systeme de la liste.
    /// </summary>
    public static readonly DependencyProperty ToolbarDropDownBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarDropDownBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged));

    /// <summary>
    /// Couleur du texte de la liste deroulante de la police et de la
    /// taille (barre d'outils). null (defaut) = couleur systeme.
    /// </summary>
    public static readonly DependencyProperty ToolbarDropDownForegroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarDropDownForeground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged));

    /// <summary>
    /// Couleur de la bordure de la liste deroulante de la police et
    /// de la taille (barre d'outils). null (defaut) = bordure systeme.
    /// (Pose aussi la bordure du champ ferme de la liste.)
    /// </summary>
    public static readonly DependencyProperty ToolbarDropDownBorderBrushProperty =
        DependencyProperty.Register(
            nameof(ToolbarDropDownBorderBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged));

    #endregion

    #region Propriétés

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    public FlowDocument? Document
    {
        get => (FlowDocument?)GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public bool ShowToolbar
    {
        get => (bool)GetValue(ShowToolbarProperty);
        set => SetValue(ShowToolbarProperty, value);
    }

    public bool MarkdownPreview
    {
        get => (bool)GetValue(MarkdownPreviewProperty);
        set => SetValue(MarkdownPreviewProperty, value);
    }

    public bool MarkdownBlockEditingEnabled
    {
        get => (bool)GetValue(MarkdownBlockEditingEnabledProperty);
        set => SetValue(MarkdownBlockEditingEnabledProperty, value);
    }

    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value ?? string.Empty);
    }

    /// <summary>Nombre de mots du texte (lecture seule, recalculé à chaque frappe, en direct aussi pendant l'édition d'un bloc de l'aperçu).</summary>
    public int WordCount
    {
        get => (int)GetValue(WordCountProperty);
        private set => SetValue(WordCountPropertyKey, value);
    }

    /// <summary>Nombre de caractères du texte (lecture seule, recalculé à chaque frappe, en direct aussi pendant l'édition d'un bloc de l'aperçu).</summary>
    public int CharacterCount
    {
        get => (int)GetValue(CharacterCountProperty);
        private set => SetValue(CharacterCountPropertyKey, value);
    }

    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public bool SpellCheckEnabled
    {
        get => (bool)GetValue(SpellCheckEnabledProperty);
        set => SetValue(SpellCheckEnabledProperty, value);
    }

    public string UiLanguage
    {
        get => (string)GetValue(UiLanguageProperty);
        set => SetValue(UiLanguageProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
    }

    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>
    /// Texte de la pastille de badge (ex. : "3"). null par défaut
    /// (pas de pastille) ; chaîne vide = pastille sans texte (point).
    /// </summary>
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Coin où se pose la pastille. Défaut : TopRight.</summary>
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>Fond de la pastille. null par défaut = rouge vif #FFE53935.</summary>
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la pastille. null par défaut = blanc.</summary>
    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>Couleur de la bordure de la pastille. null par défaut = blanc.</summary>
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>Épaisseur de la bordure de la pastille. Défaut : 2.</summary>
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    public Brush? ToolbarBackground
    {
        get => (Brush?)GetValue(ToolbarBackgroundProperty);
        set => SetValue(ToolbarBackgroundProperty, value);
    }

    public Brush? ToolbarButtonBackground
    {
        get => (Brush?)GetValue(ToolbarButtonBackgroundProperty);
        set => SetValue(ToolbarButtonBackgroundProperty, value);
    }

    public Brush? ToolbarButtonHoverBackground
    {
        get => (Brush?)GetValue(ToolbarButtonHoverBackgroundProperty);
        set => SetValue(ToolbarButtonHoverBackgroundProperty, value);
    }

    public Brush? ToolbarButtonPressedBackground
    {
        get => (Brush?)GetValue(ToolbarButtonPressedBackgroundProperty);
        set => SetValue(ToolbarButtonPressedBackgroundProperty, value);
    }

    public Brush? ToolbarButtonActiveBackground
    {
        get => (Brush?)GetValue(ToolbarButtonActiveBackgroundProperty);
        set => SetValue(ToolbarButtonActiveBackgroundProperty, value);
    }

    public Brush? ToolbarButtonForeground
    {
        get => (Brush?)GetValue(ToolbarButtonForegroundProperty);
        set => SetValue(ToolbarButtonForegroundProperty, value);
    }

    public CornerRadius ToolbarButtonCornerRadius
    {
        get => (CornerRadius)GetValue(ToolbarButtonCornerRadiusProperty);
        set => SetValue(ToolbarButtonCornerRadiusProperty, value);
    }

    /// <summary>
    /// Affiche la barre de statut en bas du controle (WordCount /
    /// CharacterCount, comme dans Word). Vrai par defaut.
    /// </summary>
    public bool ShowStatusBar
    {
        get => (bool)GetValue(ShowStatusBarProperty);
        set => SetValue(ShowStatusBarProperty, value);
    }

    /// <summary>Fond de la liste deroulante police/taille. null (defaut) = fond systeme.</summary>
    public Brush? ToolbarDropDownBackground
    {
        get => (Brush?)GetValue(ToolbarDropDownBackgroundProperty);
        set => SetValue(ToolbarDropDownBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la liste deroulante police/taille. null (defaut) = couleur systeme.</summary>
    public Brush? ToolbarDropDownForeground
    {
        get => (Brush?)GetValue(ToolbarDropDownForegroundProperty);
        set => SetValue(ToolbarDropDownForegroundProperty, value);
    }

    /// <summary>Couleur de la bordure de la liste deroulante police/taille. null (defaut) = bordure systeme.</summary>
    public Brush? ToolbarDropDownBorderBrush
    {
        get => (Brush?)GetValue(ToolbarDropDownBorderBrushProperty);
        set => SetValue(ToolbarDropDownBorderBrushProperty, value);
    }

    /// <summary>Sélection courante (lecture seule, relayée du RichTextBox interne).</summary>
    public TextSelection? Selection => _innerBox?.Selection;

    /// <summary>Position du curseur (lecture seule, relayée du RichTextBox interne).</summary>
    public TextPointer? CaretPosition => _innerBox?.CaretPosition;

    #endregion

    #region Événements

    /// <summary>
    /// Levé quand le texte change : frappe ou collage dans la
    /// zone interne, confirmation d'un bloc de l'aperçu, et pose
    /// externe de Text ou de Document (code, XAML, Binding —
    /// v56 : avant, poser Text en code ne levait rien, un projet
    /// externe ne pouvait pas observer le changement). Retenu
    /// pendant un scope SilentUpdate (Common.cs) : charger un
    /// texte silencieusement ne déclenche pas les handlers.
    /// Au chargement XAML, il peut partir pendant
    /// InitializeComponent, avant que les contrôles suivants
    /// existent : garder les champs null dans le handler (RA6.1).
    /// </summary>
    public event EventHandler? TextChanged;

    /// <summary>
    /// Levé quand la sélection change (re-levé du RichTextBox
    /// interne : geste de l'utilisateur ou resynchronisation
    /// après une pose de Text / Document). Retenu pendant un
    /// scope SilentUpdate (Common.cs).
    /// </summary>
    public event EventHandler? SelectionChanged;

    #endregion

    #region Champs

    private Controls.RichTextBox? _innerBox;
    private Controls.RichTextBox? _previewBox;
    private Controls.Grid? _editorGrid;
    private Controls.Border? _toolbarBorder;
    private Controls.StackPanel? _toolbarPanel;
    private Controls.Button? _hamburgerBtn;
    private Controls.Primitives.Popup? _overflowPopup;
    private Controls.StackPanel? _overflowPanel;
    private Controls.TextBlock? _watermark;
    private Controls.TextBlock? _statusText;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Pastille du badge (voir AttachBadge).
    private Border? _badge;

    // Garde anti-boucle : quand on copie Text dans le champ interne,
    // TextChanged se redéclenche — sans ce flag, ça se recopierait
    // en boucle (voir PasswordBoxCustom).
    private bool _isSyncing;

    // --- Barre d'outils (lot 2) ---
    private bool _barreCreee;
    private bool _majBarre; // garde : RefreshBarreOutils ne doit pas redéclencher les handlers des combos
    private bool _syncPicker; // garde : ne pas appliquer la couleur quand on synchronise le picker en code
    private readonly List<FrameworkElement> _barreItems = new();
    private readonly List<FrameworkElement> _separateurs = new();

    private Controls.ComboBox? _comboPolice;
    private Controls.ComboBox? _comboTaille;
    private Controls.Primitives.ToggleButton? _btnGras;
    private Controls.Primitives.ToggleButton? _btnItalique;
    private Controls.Primitives.ToggleButton? _btnSouligne;
    private Controls.Primitives.ToggleButton? _btnBarre;
    private Controls.Button? _btnCouleurTexte;
    private Controls.Button? _btnSurligneur;
    private Controls.Primitives.ToggleButton? _btnAlignGauche;
    private Controls.Primitives.ToggleButton? _btnAlignCentre;
    private Controls.Primitives.ToggleButton? _btnAlignDroite;
    private Controls.Primitives.ToggleButton? _btnAlignJustifie;
    private Controls.Primitives.ToggleButton? _btnPuces;
    private Controls.Primitives.ToggleButton? _btnNumeros;
    private Controls.Button? _btnAnnuler;
    private Controls.Button? _btnRetablir;
    private Controls.Button? _btnEffacer;
    private Controls.Button? _btnRecherche;
    private Controls.Primitives.ToggleButton? _btnBasculeApercu;
    private TextBlock? _texteBasculeApercu;
    private Controls.Primitives.Popup? _popupRecherche;
    private Controls.TextBox? _champRecherche;
    private TextBlock? _texteTitreRecherche;
    private Controls.Button? _btnRechercheSuivant;
    private Controls.Button? _btnRecherchePrecedent;
    private TextBlock? _texteResultatRecherche;

    private Controls.Primitives.Popup? _popupCouleurTexte;
    private Controls.Primitives.Popup? _popupSurligneur;
    private ColorPickerCustom? _pickerCouleurTexte;
    private ColorPickerCustom? _pickerSurligneur;
    private Rectangle? _barreCouleurTexte; // petite barre sous le A (couleur courante)
    private Rectangle? _barreSurligneur;   // petite barre sous le A (surligneur courant)
    private Media.Color _derniereCouleurTexte = Media.Colors.Black;
    private Media.Color _dernierSurligneur = Media.Colors.Yellow;

    private Style? _styleBoutonBarre;
    private Style? _styleToggleBarre;

    // Position (en caracteres de texte brut) du debut de la
    // derniere occurrence trouvee par FindNext / FindPrevious (-1 =
    // aucune). Sert de point de depart a la recherche suivante.
    private int _positionRecherche = -1;

    // ScrollViewer interne de chaque zone (editeur / apercu), trouve
    // paresseusement pour la molette (v53, C3).
    private ScrollViewer? _scrollEditeur;
    private ScrollViewer? _scrollApercu;

    // ScrollViewers des listes deroulantes police/taille deja
    // branches sur la molette (v53, P10) : une seule fois chacun.
    private readonly HashSet<ScrollViewer> _moletteListesAttachee = new();

    // --- Aperçu Markdown éditable (v54) ---
    // Correspondance bloc rendu ↔ source du dernier rendu de
    // l'aperçu (remplie par MarkdownHelper.ParseAvecCorrespondance).
    private List<MarkdownHelper.BlocSource> _blocsApercu = new();

    // État de l'édition d'un bloc de l'aperçu : un seul bloc à la
    // fois. _editionDebut / _editionLongueur = bornes du bloc dans
    // Text au moment du rendu ; _editionSourceOriginale sert à
    // annuler (Échap) et à détecter un changement externe de Text
    // pendant l'édition ; _editionPrefixe = retours à la ligne à
    // insérer avant un nouveau bloc ajouté en fin de document.
    private bool _editionEnCours;
    private Controls.TextBox? _editeurBloc;
    private int _editionDebut;
    private int _editionLongueur;
    private int _editionIndexBloc = -1;
    private string _editionSourceOriginale = string.Empty;
    private string _editionPrefixe = string.Empty;

    // Point du bouton gauche enfoncé dans l'aperçu : l'édition d'un
    // bloc part au relâchement seulement si le pointeur n'a pas
    // glissé (sinon l'utilisateur sélectionne du texte pour le
    // copier, on ne le dérange pas).
    private Point _pointSourisApercu;
    private bool _sourisApercuEnfoncee;

    // Bascule Source/Aperçu (demande Samuel v58) : visible
    // seulement en mode Markdown. « Mode Markdown » = l'aperçu a
    // été activé au moins une fois (_basculeMarkdownVisible passe
    // à vrai dès que MarkdownPreview devient vrai et le reste) :
    // un contrôle texte riche ordinaire (MarkdownPreview jamais
    // vrai) ne montre jamais la bascule, et un contrôle Markdown
    // revenu en vue Source garde sa bascule pour retourner à
    // l'aperçu (sinon le retour serait impossible depuis la
    // barre). En mode Markdown, la bascule est épinglée dans la
    // barre (jamais dans le menu hamburger, voir
    // RefreshDebordement).
    private bool _basculeMarkdownVisible;

    // Plage de sélection capturée à l'ouverture d'une popup de
    // couleur (v58) : les couleurs s'appliquent à cette plage
    // pendant tout le choix (curseurs, pastilles répétées), sans
    // réduire la sélection à chaque application — avant, la
    // première application réduisait la sélection au curseur et
    // les choix suivants ne recoloriaient plus le texte. La
    // réduction (pour voir le résultat sans le bleu de sélection)
    // se fait à la fermeture finale des popups de couleur.
    private TextPointer? _plageCouleurDebut;
    private TextPointer? _plageCouleurFin;
    private FlowDocument? _plageCouleurDoc;
    private bool _changementPopupCouleur; // bascule d'une popup de couleur à l'autre : pas de finalisation entre les deux
    private bool _couleurAppliqueeSession; // au moins une couleur appliquée depuis l'ouverture : la fermeture réduit alors la sélection pour voir le résultat

    // Compteurs de base (ceux de Text) capturés au début de
    // l'édition d'un bloc (v58) : pendant la frappe dans le bloc,
    // les compteurs provisoires se calculent par delta sur la
    // fenêtre du bloc (CompteursEditionBloc) au lieu de recopier
    // et recompter tout le document à chaque touche.
    private int _compteursBaseMots;
    private int _compteursBaseCaracteres;

    // Format de la barre de statut mis en cache (v58) : la
    // résolution de langue (TexteLangue) ne se refait qu'au
    // changement de langue, pas à chaque frappe.
    private string? _formatStatutCache;

    // Retombées neutres des boutons de la barre (quand les DPs
    // ToolbarButton* sont null) : survol et appuyé semi-transparents
    // (visibles sur fond clair comme sur fond sombre), actif bleu pâle.
    private static readonly Brush FallbackHoverBrush =
        PinceauHelper.Gele(Color.FromArgb(0x14, 0x00, 0x00, 0x00));
    private static readonly Brush FallbackPressedBrush =
        PinceauHelper.Gele(Color.FromArgb(0x29, 0x00, 0x00, 0x00));
    private static readonly Brush FallbackActiveBrush =
        PinceauHelper.Gele(Color.FromRgb(0xC7, 0xE8, 0xF3));

    #endregion

    #region Constructeur

    public RichTextBoxCustom()
    {
        // Le champ interne est l'arrêt Tab (pas le wrapper) : une
        // seule tabulation pour entrer dans le champ, comme un
        // RichTextBox normal. (Affectation directe : c'est du
        // comportement, pas une valeur qu'un Style devrait poser.)
        Focusable = false;

        // Taille de base + bordure + fond comme les autres champs de
        // la librairie (Control n'a pas de BorderBrush/BorderThickness/
        // Background par défaut). Une zone de texte riche est plus
        // large et plus haute qu'un champ d'une ligne : 300 x 150.
        // Posés avec SetCurrentValue : un Style ou une valeur en XAML
        // reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 300.0);
        SetCurrentValue(MinHeightProperty, 150.0);

        // Mêmes défauts neutres que TextBoxCustom / PasswordBoxCustom.
        SetCurrentValue(PaddingProperty, new Thickness(8, 6, 8, 6));
        // Texte noir par défaut : le fond du champ est blanc par défaut,
        // donc le texte doit être sombre, sinon il est invisible dans
        // une fenêtre sombre (Foreground clair hérité sur fond blanc).
        // Posé avec SetValue (valeur locale) : SetCurrentValue perd
        // contre l'héritage. Un attribut en XAML reprend le dessus
        // (posé après le constructeur) ; un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        Template = BuildTemplate();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué

        // Langue (v55) : les infobulles, la barre de statut et le
        // correcteur suivent UiLanguage (ou la Language héritée).
        // Au Loaded, l'héritage de Language est résolu : on
        // rafraîchit une fois ; ensuite OnPropertyChanged
        // (LanguageProperty) et le callback de UiLanguage gardent
        // tout à jour. Aucun abonnement statique : le contrôle se
        // suffit à lui-même : le gestionnaire de langue reste à
        // la vitrine.
        Loaded += (_, _) => RefreshLangueUi();
    }

    #endregion

    #region Callbacks

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            // Pose externe (code, XAML, Binding) : _isSyncing est
            // faux, et c'est ici que TextChanged part (v56 —
            // avant, poser Text en code ne levait rien). Pose
            // interne (frappe recopiée dans Text, Document relu,
            // bloc d'aperçu confirmé) : _isSyncing est vrai et
            // l'appelant lève TextChanged lui-même, une seule
            // fois — sans cette garde, chaque frappe lèverait
            // deux fois (ici pendant le SetCurrentValue, puis
            // dans InnerBox_TextChanged).
            bool poseExterne = !c._isSyncing;
            c.SyncTextToInner();
            // Les compteurs viennent de Text : on les recalcule
            // meme si le template n'est pas encore applique (Text
            // pose en XAML/code avant le chargement) — sinon
            // WordCount / CharacterCount resteraient a 0 jusqu'a
            // OnApplyTemplate (v54, lot J). Pose interne (v58) :
            // l'appelant recalcule lui-meme (incremental a la
            // frappe, complet a la confirmation d'un bloc et a la
            // pose de Document) — recalculer ici aussi comptait
            // les mots deux fois par touche.
            if (poseExterne) c.RefreshCounts();
            if (poseExterne) c.LeverTextChanged();
        }
    }

    // Coercition de Text (v56) : null -> "". Le setter CLR
    // faisait déjà ce ménage, mais un Binding pose la valeur
    // sans passer par le setter : sans coercition, Text pouvait
    // valoir null pendant que le champ affichait "".
    private static object CoerceTextValue(DependencyObject d, object baseValue)
        => baseValue as string ?? string.Empty;

    private static void OnSearchTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Le texte recherché a changé : la prochaine recherche repart
        // du début (l'ancienne position ne veut plus rien dire).
        if (d is RichTextBoxCustom c)
        {
            c._positionRecherche = -1;
        }
    }

    private static void OnShowStatusBarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.RefreshStatusBar();
        }
    }

    private static void OnDocumentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not RichTextBoxCustom c) return;
        if (e.NewValue is not FlowDocument doc)
        {
            // Document mis a null : on repart d'un document vide
            // (le SetCurrentValue redeclenche ce callback avec le
            // nouveau document, sans detruire un Binding sur
            // Document — v56). Avant le template, Text suit le vide.
            if (c._innerBox != null)
            {
                c.SetCurrentValue(DocumentProperty, new FlowDocument(new Paragraph()));
            }
            else
            {
                c.AppliquerTexteDepuisDocument(null);
            }
            return;
        }
        // Meme instance que celle deja dans le champ interne (ex.
        // OnApplyTemplate pose Document = _innerBox.Document) :
        // rien a synchroniser, Text garde sa valeur.
        if (c._innerBox != null && ReferenceEquals(c._innerBox.Document, doc)) return;
        c.AppliquerTexteDepuisDocument(doc);
    }

    /// <summary>
    /// Document pose de l'exterieur (code, Binding, XAML) : le champ
    /// interne prend le document et Text est relu depuis lui.
    /// Remplacer RichTextBox.Document ne leve pas TextChanged du
    /// champ interne : sans cette relecture, Text, WordCount /
    /// CharacterCount et l'apercu Markdown resteraient sur
    /// l'ancien texte (v54, lot J). Une edition de bloc en cours
    /// est abandonnee (ses bornes ne correspondent plus).
    /// </summary>
    private void AppliquerTexteDepuisDocument(FlowDocument? doc)
    {
        if (_editionEnCours)
        {
            _editionEnCours = false;
            _editeurBloc = null;
        }
        _positionRecherche = -1;
        string nouveauTexte = LireTexteDocument(doc);
        bool texteChange = Text != nouveauTexte;
        _isSyncing = true;
        try
        {
            if (_innerBox != null && doc != null
                && !ReferenceEquals(_innerBox.Document, doc))
            {
                _innerBox.Document = doc;
            }
            // SetCurrentValue (v56) : Text est TwoWay par défaut,
            // un SetValue détruirait le Binding de l'app dès le
            // premier Document posé. La valeur effective change
            // et la source liée reçoit le nouveau texte.
            if (texteChange) SetCurrentValue(TextProperty, nouveauTexte);
        }
        finally
        {
            _isSyncing = false;
        }
        RefreshCounts();
        RefreshWatermark();
        if (MarkdownPreview) RendreApercu();
        if (texteChange) LeverTextChanged();
    }

    private static void OnMarkdownPreviewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.RefreshModeAffichage();
        }
    }

    private static void OnMarkdownBlockEditingEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Édition de bloc coupée pendant une édition en cours
        // (v57) : on confirme l'édition (le travail tapé n'est
        // pas perdu), comme IsReadOnly, puis l'aperçu redevient
        // une lecture (sélection et copie restent possibles).
        if (d is RichTextBoxCustom c && !c.MarkdownBlockEditingEnabled)
            c.TerminerEditionBloc(annuler: false);
    }

    private static void OnZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            // Borné 0,5 - 3,0 : une valeur hors bornes est ramenée
            // (le SetCurrentValue redéclenche ce callback avec la
            // valeur bornée, sans détruire un Binding sur Zoom —
            // v56 ; avant, un SetValue tuait le Binding dès la
            // première valeur hors bornes).
            // NaN (binding erroné) : ramené à 1,0 (Math.Clamp(NaN) = NaN).
            double z = c.Zoom;
            if (double.IsNaN(z))
            {
                c.SetCurrentValue(ZoomProperty, 1.0);
                return;
            }
            double borne = Math.Clamp(z, 0.5, 3.0);
            if (borne != z)
            {
                c.SetCurrentValue(ZoomProperty, borne);
                return;
            }
            c.RefreshZoom();
        }
    }

    private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            if (c._innerBox != null) c._innerBox.IsReadOnly = c.IsReadOnly;
            // Lecture seule activée pendant l'édition d'un bloc de
            // l'aperçu (v54) : on confirme l'édition en cours (le
            // travail tapé n'est pas perdu), puis l'aperçu redevient
            // une lecture seule.
            if (c.IsReadOnly) c.TerminerEditionBloc(annuler: false);
        }
    }

    private static void OnSpellCheckChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c && c._innerBox != null)
        {
            SpellCheck.SetIsEnabled(c._innerBox, c.SpellCheckEnabled);
        }
    }

    private static void OnUiLanguageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c) c.RefreshLangueUi();
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.RefreshBadge();
        }
    }

    private static void OnToolbarPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            // Les DPs ToolbarButton*/ToolbarDropDown* pilotent les
            // styles (couleurs des boutons, listes déroulantes) :
            // c'est le seul chemin qui les réapplique (v58, voir
            // AppliquerStylesBarre) ; RefreshBarreOutils ne pose
            // plus que les états de sélection, à chaque frappe.
            c.AppliquerStylesBarre();
            c.RefreshBarreOutils();
        }
    }

    #endregion

    #region Synchronisation texte / document

    /// <summary>
    /// Lit le texte brut du champ interne. Le RichTextBox ajoute
    /// toujours un retour à la ligne final (\r\n) : on l'enlève,
    /// sinon Text se terminerait par une ligne vide.
    /// </summary>
    private string LireTexteInner() => LireTexteDocument(_innerBox?.Document);

    // Retours de ligne ramenes a \n (v57, W10) : sert a comparer
    // Text et le texte du champ sans qu'un simple \r\n <-> \n
    // passe pour un changement de contenu.
    private static string NormaliserRetoursLigne(string texte)
        => texte.Replace("\r\n", "\n").Replace("\r", "\n");

    // Texte brut d'un document (meme lecture que LireTexteInner,
    // pour un document pas encore pose dans le champ interne).
    private static string LireTexteDocument(FlowDocument? doc)
    {
        if (doc == null) return string.Empty;
        string t = new TextRange(doc.ContentStart, doc.ContentEnd).Text;
        if (t.EndsWith("\r\n", StringComparison.Ordinal)) return t[..^2];
        if (t.EndsWith("\n", StringComparison.Ordinal)) return t[..^1];
        return t;
    }

    /// <summary>
    /// Copie Text dans le champ interne (si différent). Appelé quand
    /// Text change en code et au chargement du template. Remplace le
    /// document : la mise en forme est perdue (c'est le contrat de
    /// Text, comme sur un TextBox) — mais seulement si le texte
    /// diffère vraiment (v57, W10) : poser le même texte, à
    /// retours de ligne près, conserve le document et son
    /// historique Undo/Redo.
    /// </summary>
    private void SyncTextToInner()
    {
        if (_isSyncing || _innerBox == null) return;
        string texte = Text ?? string.Empty;
        // Pose du même texte (à retours de ligne près) : on ne
        // remplace PAS le document (v57, W10) — le remplacer
        // détruirait l'historique Undo/Redo du champ pour rien.
        // Un Binding TwoWay qui re-pousse le texte avec d'autres
        // retours (\n au lieu de \r\n) ne coûte donc plus
        // l'annulation. TextChanged reste levé par OnTextChanged
        // (décision 5.2) : seule la destruction du document est
        // évitée. Les bornes de blocs de l'aperçu sont recalculées
        // sur le nouveau Text (RendreApercu), et une édition de
        // bloc en cours est abandonnée comme pour toute pose
        // externe (ses bornes ne correspondent plus).
        string actuel = LireTexteInner();
        // Comparaison ordinale d'abord (v58) : le cas courant (même
        // texte au caractère près) évite les deux normalisations
        // (allocations) ; la comparaison à retours près ne sert
        // qu'au re-push TwoWay en \n contre \r\n (W10).
        if (actuel == texte
            || NormaliserRetoursLigne(actuel) == NormaliserRetoursLigne(texte))
        {
            if (_editionEnCours)
            {
                _editionEnCours = false;
                _editeurBloc = null;
            }
            if (MarkdownPreview) RendreApercu();
            return;
        }
        // Text vient de changer de l'extérieur pendant l'édition
        // d'un bloc de l'aperçu (v54) : les bornes du bloc ne
        // correspondent plus au nouveau texte, l'édition en cours
        // est abandonnée (le changement externe gagne) et l'aperçu
        // est re-rendu plus bas.
        if (_editionEnCours)
        {
            _editionEnCours = false;
            _editeurBloc = null;
        }
        _isSyncing = true;
        try
        {
            _innerBox.Document = new FlowDocument(new Paragraph(new Run(texte)));
        }
        finally
        {
            _isSyncing = false;
        }
        // Le document interne vient d'etre remplace : Document suit
        // (sinon la propriete pointerait sur l'ancien document).
        // OnDocumentChanged voit la meme instance et ne fait rien.
        // SetCurrentValue (v56) : un Binding sur Document survit.
        SetCurrentValue(DocumentProperty, _innerBox.Document);
        RefreshCounts();
        RefreshWatermark();
        // En aperçu, le rendu suit Text (v54 : sans ça, la
        // correspondance bloc ↔ source serait périmée).
        if (MarkdownPreview) RendreApercu();
    }

    private void InnerBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // Le document a changé : l'ancienne position de recherche ne
        // veut plus rien dire (v53, P9).
        _positionRecherche = -1;
        if (_isSyncing) return;

        // Changement de mise en forme seulement (gras, couleur...) :
        // aucun caractère ajouté ni retiré, le texte est identique.
        // Avant (v58, lag) : chaque application de format relisait
        // tout le document (TextRange.Text), recomptait les mots et
        // renormalisait les retours de ligne, deux fois. Ici : seuls
        // les états de la barre suivent la mise en forme, et
        // TextChanged part comme avant (l'app observe le document).
        bool texteModifie = false;
        foreach (TextChange changement in e.Changes)
        {
            if (changement.AddedLength > 0 || changement.RemovedLength > 0)
            {
                texteModifie = true;
                break;
            }
        }
        if (!texteModifie)
        {
            RefreshBarreOutils();
            LeverTextChanged();
            return;
        }

        string ancienTexte = Text ?? string.Empty;
        int anciensMots = WordCount;
        // Une seule lecture du document par frappe (v58) : le texte
        // relu sert à la pose dans Text, aux compteurs incrémentaux
        // et à la réconciliation (avant : deux lectures complètes
        // plus quatre normalisations par touche).
        string t = LireTexteInner();
        _isSyncing = true;
        try
        {
            // Le texte vient du champ : on le recopie dans Text (la
            // garde empêche OnTextChanged de le recopier en retour).
            // SetCurrentValue (v56) : la frappe remonte dans la
            // source du Binding TwoWay sans détruire le Binding
            // (un SetValue le remplacerait par une valeur locale
            // dès la première lettre). OnTextChanged ne recompte
            // plus les mots sur cette pose interne (v58) : les
            // compteurs incrémentaux ci-dessous s'en chargent.
            if (ancienTexte != t) SetCurrentValue(TextProperty, t);
            RefreshWatermark();
        }
        finally
        {
            _isSyncing = false;
        }
        // Réconciliation (v56) : si la source du Binding TwoWay a
        // transformé la valeur pendant la remontée (setter qui
        // réécrit, ex. : tout en majuscules), Text diffère du
        // champ — la source gagne, le champ est resynchronisé.
        // Frappe normale : Text == champ (comparaison ordinale
        // d'abord, v58), aucun effet, le curseur ne bouge pas.
        // Comparaison à retours de ligne près (v57, W10) : une
        // source qui ne change que \r\n <-> \n ne resynchronise
        // pas et ne coûte pas l'Undo ; les mots sont les mêmes,
        // seul le nombre de caractères suit Text.
        string texteActuel = Text ?? string.Empty;
        if (texteActuel == t
            || NormaliserRetoursLigne(texteActuel) == NormaliserRetoursLigne(t))
        {
            AppliquerCompteursIncremental(ancienTexte, t, anciensMots, e.Changes);
        }
        else
        {
            SyncTextToInner();
        }
        RefreshBarreOutils();
        if (MarkdownPreview) RendreApercu();
        LeverTextChanged();
    }

    // Compteurs après une frappe (v58) : CharacterCount suit Text
    // (longueur, O(1)) ; WordCount se calcule par delta sur la
    // fenêtre du changement unique (CompterMotsIncremental) au lieu
    // de recompter tout le document. Changement multiple ou delta
    // inapplicable (offsets incohérents) : repli sur le comptage
    // complet, toujours juste.
    private void AppliquerCompteursIncremental(
        string ancienTexte, string nouveauTexte, int anciensMots,
        ICollection<TextChange> changements)
    {
        int mots = -1;
        if (changements.Count == 1)
        {
            foreach (TextChange changement in changements)
            {
                mots = CompterMotsIncremental(
                    ancienTexte, nouveauTexte, anciensMots,
                    changement.Offset, changement.RemovedLength, changement.AddedLength);
            }
        }
        CharacterCount = (Text ?? string.Empty).Length;
        WordCount = mots >= 0 ? mots : CompterMots(nouveauTexte);
        RefreshStatusBar();
    }

    // Nombre de mots après un changement unique (v58, logique pure
    // testable en console) : seuls les mots de la fenêtre touchée
    // sont recomptés. La fenêtre inclut un caractère de contexte de
    // chaque côté : un mot coupé par la fenêtre y compte pour un,
    // comme dans le texte complet, donc le delta est exact (les
    // fusions/séparations de mots aux bords sont couvertes).
    // Retourne -1 si le changement ne colle pas aux deux textes
    // (longueurs, préfixe/suffixe, caractères de contexte) :
    // l'appelant retombe alors sur le comptage complet.
    private static int CompterMotsIncremental(
        string ancien, string nouveau, int anciensMots,
        int offset, int supprimes, int ajoutes)
    {
        if (offset < 0 || supprimes < 0 || ajoutes < 0) return -1;
        if (offset + supprimes > ancien.Length) return -1;
        if (offset + ajoutes > nouveau.Length) return -1;
        if (ancien.Length - supprimes + ajoutes != nouveau.Length) return -1;
        // Préfixe et suffixe inchangés (comparaisons ordinales sans
        // allocation) : prouve que les offsets parlent bien des
        // mêmes caractères dans les deux textes.
        if (string.Compare(ancien, 0, nouveau, 0, offset, StringComparison.Ordinal) != 0)
            return -1;
        int suffixe = ancien.Length - (offset + supprimes);
        if (string.Compare(ancien, offset + supprimes, nouveau, offset + ajoutes,
                suffixe, StringComparison.Ordinal) != 0)
            return -1;
        int gauche = offset > 0 ? offset - 1 : offset;
        int ancienneFin = offset + supprimes;
        int nouvelleFin = offset + ajoutes;
        int ancienneFenetreFin = ancienneFin < ancien.Length ? ancienneFin + 1 : ancienneFin;
        int nouvelleFenetreFin = nouvelleFin < nouveau.Length ? nouvelleFin + 1 : nouvelleFin;
        string fenetreAncienne = ancien[gauche..ancienneFenetreFin];
        string fenetreNouvelle = nouveau[gauche..nouvelleFenetreFin];
        int mots = anciensMots
            - CompterMots(fenetreAncienne)
            + CompterMots(fenetreNouvelle);
        return mots >= 0 ? mots : -1;
    }

    private void InnerBox_SelectionChanged(object sender, RoutedEventArgs e)
    {
        RefreshBarreOutils();
        LeverSelectionChanged();
    }

    // Levées des événements CLR du contrôle (v56) : un seul
    // endroit par événement, gardé par SilentUpdate. Pendant un
    // scope silencieux (chargement d'une fiche, pose en code),
    // les valeurs et les Bindings circulent mais les handlers de
    // l'app ne sont pas déclenchés. Hors scope — frappe, clics,
    // poses normales — tout part comme avant. La
    // synchronisation interne (compteurs, aperçu, barre
    // d'outils) n'est jamais retenue : seul l'événement l'est.
    private void LeverTextChanged()
    {
        if (!SilentUpdate.IsSilent) TextChanged?.Invoke(this, EventArgs.Empty);
    }

    private void LeverSelectionChanged()
    {
        if (!SilentUpdate.IsSilent) SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Recalcule WordCount / CharacterCount depuis Text. Mots = blocs
    /// séparés par des espaces (tirets et apostrophes gardés dans le
    /// mot, comme dans Word) ; caractères = longueur du texte.
    /// </summary>
    private void RefreshCounts() => AppliquerCompteurs(Text ?? string.Empty);

    // Pose WordCount / CharacterCount depuis un texte donne et
    // rafraichit la barre de statut. RefreshCounts l'appelle avec
    // Text ; pendant l'edition d'un bloc de l'apercu, on l'appelle
    // avec le texte provisoire (bloc en cours de frappe splicé
    // dans Text) pour que les compteurs suivent en direct, sans
    // toucher Text avant la confirmation (v54, lot J).
    private void AppliquerCompteurs(string texte)
    {
        CharacterCount = texte.Length;
        WordCount = CompterMots(texte);
        RefreshStatusBar();
    }

    // Mots = blocs separes par espace, tabulation ou retour a la
    // ligne (meme decoupage que l'ancien Split, sans allouer le
    // tableau de mots a chaque frappe). Les espaces insecables
    // U+00A0 et U+202F (ponctuation francaise) separent aussi
    // (v57, W11 : avant, "mot\u00A0!" comptait pour un seul mot).
    private static int CompterMots(string texte)
    {
        int mots = 0;
        bool dansMot = false;
        foreach (char ch in texte)
        {
            bool separateur = ch is ' ' or '\t' or '\r' or '\n' or '\u00A0' or '\u202F';
            if (!separateur && !dansMot)
            {
                mots++;
                dansMot = true;
            }
            else if (separateur)
            {
                dansMot = false;
            }
        }
        return mots;
    }

    // Texte provisoire pendant l'edition d'un bloc : la source en
    // cours de frappe remplace l'ancienne aux bornes du bloc
    // (meme splice que TerminerEditionBloc a la confirmation, donc
    // les compteurs provisoires sont exactement ceux d'apres
    // confirmation). Bornes invalides (Text change de l'exterieur)
    // ou nouveau bloc laisse blanc : le texte actuel, tel quel.
    private static string TexteAvecEditionBloc(
        string texteActuel, int debut, int longueur, string prefixe, string texteEdite)
    {
        if (debut < 0 || longueur < 0 || debut + longueur > texteActuel.Length)
            return texteActuel;
        if (longueur == 0 && string.IsNullOrWhiteSpace(texteEdite))
            return texteActuel;
        return texteActuel[..debut] + prefixe + texteEdite
            + texteActuel[(debut + longueur)..];
    }

    // Compteurs provisoires pendant l'édition d'un bloc (v58,
    // logique pure testable en console) : même résultat que
    // AppliquerCompteurs(TexteAvecEditionBloc(...)), mais par delta
    // sur la fenêtre du bloc au lieu de recopier et recompter tout
    // le document à chaque touche. baseMots / baseCaracteres =
    // compteurs de texte au début de l'édition (Text ne change pas
    // pendant l'édition). Mêmes gardes que TexteAvecEditionBloc :
    // bornes invalides ou nouveau bloc laissé blanc = compteurs de
    // base, tels quels.
    private static (int Mots, int Caracteres) CompteursEditionBloc(
        string texte, int baseMots, int baseCaracteres,
        int debut, int longueur, string prefixe, string texteEdite)
    {
        if (debut < 0 || longueur < 0 || debut + longueur > texte.Length)
            return (baseMots, baseCaracteres);
        if (longueur == 0 && string.IsNullOrWhiteSpace(texteEdite))
            return (baseMots, baseCaracteres);
        int caracteres = baseCaracteres - longueur + prefixe.Length + texteEdite.Length;
        int gauche = debut > 0 ? debut - 1 : debut;
        int ancienneFin = debut + longueur;
        int ancienneFenetreFin = ancienneFin < texte.Length ? ancienneFin + 1 : ancienneFin;
        string fenetreAncienne = texte[gauche..ancienneFenetreFin];
        var fenetreNouvelle = new StringBuilder();
        if (debut > 0) fenetreNouvelle.Append(texte[debut - 1]);
        fenetreNouvelle.Append(prefixe);
        fenetreNouvelle.Append(texteEdite);
        if (ancienneFin < texte.Length) fenetreNouvelle.Append(texte[ancienneFin]);
        int mots = baseMots
            - CompterMots(fenetreAncienne)
            + CompterMots(fenetreNouvelle.ToString());
        return (mots >= 0 ? mots : baseMots, caracteres);
    }

    // Retours de ligne du texte édité dans un bloc ramenés au style
    // de la référence (v58, logique pure) : le champ d'édition
    // (TextBox) rend toujours \r\n, alors que la source du bloc
    // peut être en \n (texte posé en XAML/code). Sans ça, un bloc
    // multi-lignes confirmé sans changement paraissait modifié
    // (\r\n contre \n) : TextChanged partait pour rien et le bloc
    // était réécrit dans l'autre style. Référence en \r\n (ou
    // nouveau bloc dans un texte en \r\n) : le \r\n du champ est
    // gardé ; sinon \r\n et \r deviennent \n.
    private static string NormaliserRetoursEdition(string texteEdite, string reference)
    {
        if (reference.Contains("\r\n", StringComparison.Ordinal)) return texteEdite;
        return texteEdite.Replace("\r\n", "\n").Replace("\r", "\n");
    }

    /// <summary>
    /// Watermark visible seulement quand le document est vide ET qu'on
    /// n'est pas en aperçu Markdown (l'aperçu montre le document rendu,
    /// un texte d'aide par-dessus n'aurait pas de sens).
    /// </summary>
    private void RefreshWatermark()
    {
        if (_watermark == null) return;
        Visibility visibilite = (string.IsNullOrEmpty(Text) && !MarkdownPreview)
            ? Visibility.Visible
            : Visibility.Collapsed;
        // Pose seulement si ça change (v58) : RefreshWatermark part
        // à chaque frappe, une pose identique invalide pour rien.
        if (_watermark.Visibility != visibilite) _watermark.Visibility = visibilite;
    }

    /// <summary>
    /// Bascule édition / aperçu : en aperçu, on re-rend le document
    /// depuis le texte source (la visibilité des deux zones est gérée
    /// par un trigger du template sur MarkdownPreview).
    /// </summary>
    private void RefreshModeAffichage()
    {
        // Bascule pendant l'édition d'un bloc (v54) : on confirme
        // l'édition d'abord, le travail tapé n'est pas perdu.
        if (_editionEnCours) TerminerEditionBloc(annuler: false);
        // Source et aperçu ne partagent pas les mêmes offsets de
        // recherche (la source porte les marqueurs Markdown, le
        // rendu non) : la position mémorisée repart de zéro (v58).
        _positionRecherche = -1;
        RendreApercu();
        // Bascule Source <-> Apercu : compteurs et barre de statut
        // reposes (v54, lot J — visibles et justes dans les deux
        // modes, barre d'outils affichee ou non).
        RefreshCounts();
        RefreshWatermark();
        // Bascule Source ⇄ Aperçu (v53, P8) : on referme les popups
        // de la barre et on (dés)active les boutons de mise en forme
        // (seule la bascule reste active, voir RefreshEtatModeAffichage).
        FermerPopupsCouleur();
        if (_popupRecherche != null) _popupRecherche.IsOpen = false;
        RefreshEtatModeAffichage();
        RefreshBarreOutils();
    }

    /// <summary>Applique le zoom (ScaleTransform sur la zone d'édition : éditeur + aperçu).</summary>
    private void RefreshZoom()
    {
        if (_editorGrid == null) return;
        _editorGrid.LayoutTransform = Math.Abs(Zoom - 1.0) < 0.001
            ? null
            : new ScaleTransform(Zoom, Zoom);
    }

    #endregion

    #region Aperçu Markdown éditable (v54)

    /// <summary>
    /// Re-rend l'aperçu Markdown depuis Text et reconstruit la
    /// correspondance bloc rendu ↔ source (bornes de chaque bloc
    /// dans Text). La position de défilement de l'aperçu est
    /// conservée : après l'édition d'un bloc au milieu d'un long
    /// document, on ne repart pas en haut.
    /// </summary>
    private void RendreApercu()
    {
        if (_previewBox == null || !MarkdownPreview) return;
        ScrollViewer? scroll = ObtenirScrollViewerInterne(_previewBox, ref _scrollApercu);
        double offset = scroll?.VerticalOffset ?? 0;
        _previewBox.Document = MarkdownHelper.ParseAvecCorrespondance(
            Text ?? string.Empty, out _blocsApercu);
        if (scroll != null && offset > 0)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                () => scroll.ScrollToVerticalOffset(offset));
        }
    }

    // Bouton gauche enfoncé dans l'aperçu : on note le point. L'édition
    // d'un bloc part au relâchement (voir PreviewBox_PreviewMouseLeftButtonUp),
    // pour laisser la sélection de texte (glisser-copier) fonctionner.
    private void PreviewBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_previewBox == null || sender != _previewBox) return;
        _pointSourisApercu = e.GetPosition(_previewBox);
        _sourisApercuEnfoncee = true;
    }

    /// <summary>
    /// Relâchement du bouton gauche dans l'aperçu : un clic simple
    /// (sans glissement, sans sélection) sur un bloc rendu révèle sa
    /// source Markdown pour l'éditer. Un clic sous le dernier bloc
    /// (ou dans un aperçu vide) commence un nouveau bloc à la fin du
    /// document. Les liens restent des liens : un clic sur un lien
    /// navigue, il n'édite pas. IsReadOnly désactive tout ça.
    /// </summary>
    private void PreviewBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_previewBox == null || sender != _previewBox) return;
        // Down non vu (v58) : si le PreviewMouseLeftButtonDown a été
        // marqué traité avant notre handler malgré handledEventsToo
        // (capture prise par un autre élément), on traite quand même
        // le relâchement comme un clic (pas de test de glissement,
        // faute de point de départ) au lieu de ne rien faire.
        bool pointDepartConnu = _sourisApercuEnfoncee;
        _sourisApercuEnfoncee = false;
        if (!MarkdownPreview || IsReadOnly || !MarkdownBlockEditingEnabled) return;

        // Clic dans le champ d'édition du bloc : le TextBox gère
        // lui-même (curseur, sélection), on ne touche à rien.
        if (_editeurBloc != null
            && e.OriginalSource is DependencyObject source
            && EstDescendantDe(source, _editeurBloc)) return;

        // Clic sur la barre de défilement de l'aperçu : défilement
        // seulement, jamais d'édition de bloc.
        if (e.OriginalSource is DependencyObject sourceScroll
            && EstDansBarreDefilement(sourceScroll)) return;

        Point point = e.GetPosition(_previewBox);

        // Glissement : l'utilisateur sélectionne du texte rendu pour
        // le copier, pas d'édition. Même chose si une sélection
        // existe déjà (double-clic = mot sélectionné). Sans point de
        // départ connu (Down non vu), pas de test de glissement.
        if (pointDepartConnu
            && (Math.Abs(point.X - _pointSourisApercu.X) > 5
                || Math.Abs(point.Y - _pointSourisApercu.Y) > 5)) return;
        if (_previewBox.Selection != null && !_previewBox.Selection.IsEmpty) return;

        // Le clic hors du champ d'édition a normalement déjà confirmé
        // l'édition en cours (perte de focus clavier) et re-rendu
        // l'aperçu ; par sécurité, on confirme ici aussi, puis on
        // refait le test de position sur le nouveau rendu.
        if (_editionEnCours) TerminerEditionBloc(annuler: false);
        _previewBox.UpdateLayout();

        TextPointer? position = _previewBox.GetPositionFromPoint(point, true);
        if (position != null && EstDansLien(position)) return;

        MarkdownHelper.BlocSource? bloc = BlocAuPoint(point, out int offsetRendu);
        if (bloc != null)
        {
            CommencerEditionBloc(bloc, offsetRendu);
            e.Handled = true;
            return;
        }

        if (EstZoneAjout(point))
        {
            CommencerEditionNouveauBloc();
            e.Handled = true;
        }
    }

    /// <summary>
    /// Clavier dans l'aperçu : Entrée ou F2 sur le bloc du curseur
    /// révèle sa source (chemin clavier de l'édition de bloc, sans
    /// souris). Le reste du clavier garde le comportement normal du
    /// RichTextBox en lecture seule (flèches, sélection, copie).
    /// </summary>
    private void PreviewBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_previewBox == null || sender != _previewBox) return;
        if (!MarkdownPreview || IsReadOnly || !MarkdownBlockEditingEnabled || _editionEnCours) return;
        if (e.Key != Key.Enter && e.Key != Key.F2) return;
        TextPointer? curseur = _previewBox.CaretPosition;
        if (curseur == null) return;
        foreach (MarkdownHelper.BlocSource bloc in _blocsApercu)
        {
            if (curseur.CompareTo(bloc.Bloc.ContentStart) >= 0
                && curseur.CompareTo(bloc.Bloc.ContentEnd) <= 0)
            {
                int offset = new TextRange(bloc.Bloc.ContentStart, curseur).Text.Length;
                CommencerEditionBloc(bloc, offset);
                e.Handled = true;
                return;
            }
        }
    }

    // Retrouve le bloc rendu sous un point de l'aperçu. Le point doit
    // être dans la hauteur du bloc : un clic dans le vide sous le
    // document ne doit pas éditer le dernier bloc (c'est la zone
    // d'ajout, voir EstZoneAjout). offsetRendu = position du clic en
    // caractères de texte rendu dans le bloc (sert à placer le
    // curseur dans la source, approximativement : les marqueurs
    // Markdown **, #, - décalent le compte).
    private MarkdownHelper.BlocSource? BlocAuPoint(Point point, out int offsetRendu)
    {
        offsetRendu = 0;
        if (_previewBox == null) return null;
        TextPointer? position = _previewBox.GetPositionFromPoint(point, true);
        if (position == null) return null;
        foreach (MarkdownHelper.BlocSource bloc in _blocsApercu)
        {
            if (position.CompareTo(bloc.Bloc.ContentStart) < 0
                || position.CompareTo(bloc.Bloc.ContentEnd) > 0) continue;
            Rect haut = bloc.Bloc.ContentStart.GetCharacterRect(LogicalDirection.Forward);
            Rect bas = bloc.Bloc.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
            // Tolérance = marges du bloc (v58) : un clic dans la
            // marge du bloc (8 px sous un paragraphe, 12 px au-dessus
            // d'un titre) édite ce bloc au lieu de ne rien faire ;
            // seuls les clics franchement hors du bloc (et de ses
            // marges) sont refusés ici (zone d'ajout sous le dernier
            // bloc, voir EstZoneAjout).
            double toleranceHaut = 2 + bloc.Bloc.Margin.Top;
            double toleranceBas = 2 + bloc.Bloc.Margin.Bottom;
            if (!haut.IsEmpty && !bas.IsEmpty
                && (point.Y < haut.Top - toleranceHaut
                    || point.Y > bas.Bottom + toleranceBas)) return null;
            offsetRendu = new TextRange(bloc.Bloc.ContentStart, position).Text.Length;
            return bloc;
        }
        return null;
    }

    // Zone d'ajout : le vide sous le dernier bloc rendu (ou tout
    // l'aperçu quand le document est vide). Un clic là commence un
    // nouveau bloc à la fin du document, comme dans Obsidian.
    private bool EstZoneAjout(Point point)
    {
        if (_blocsApercu.Count == 0) return true;
        Rect bas = _blocsApercu[^1].Bloc.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
        if (bas.IsEmpty) return false;
        return point.Y > bas.Bottom + 2 + _blocsApercu[^1].Bloc.Margin.Bottom;
    }

    // Vrai si la position est dans un lien Markdown rendu : le clic
    // doit naviguer (comportement d'origine), pas éditer le bloc.
    private static bool EstDansLien(TextPointer position)
    {
        DependencyObject? courant = position.Parent;
        while (courant is Inline inline)
        {
            if (inline is Hyperlink) return true;
            courant = inline.Parent;
        }
        return false;
    }

    // Vrai si l'élément est dans une barre de défilement (piste,
    // flèches, curseur) : un clic là fait défiler, il n'édite pas.
    private static bool EstDansBarreDefilement(DependencyObject? element)
    {
        DependencyObject? courant = element;
        while (courant != null)
        {
            if (courant is Controls.Primitives.ScrollBar) return true;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    // Vrai si element est ancetre ou un de ses descendants visuels
    // (sert à reconnaître un clic dans le champ d'édition du bloc).
    private static bool EstDescendantDe(DependencyObject? element, DependencyObject ancetre)
    {
        DependencyObject? courant = element;
        while (courant != null)
        {
            if (courant == ancetre) return true;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    /// <summary>
    /// Révèle la source d'un bloc rendu : le bloc est remplacé, dans
    /// l'aperçu, par un champ d'édition (TextBox) pré-rempli avec la
    /// source Markdown du bloc. Un seul bloc en édition à la fois.
    /// Le curseur est placé près du point cliqué (exact pour un
    /// paragraphe simple, approximatif quand des marqueurs Markdown
    /// précèdent le clic dans le bloc).
    /// </summary>
    private void CommencerEditionBloc(MarkdownHelper.BlocSource bloc, int offsetRendu)
    {
        if (_previewBox == null || !MarkdownPreview || IsReadOnly || !MarkdownBlockEditingEnabled) return;
        if (_editionEnCours) TerminerEditionBloc(annuler: false);
        FlowDocument doc = _previewBox.Document;
        if (!doc.Blocks.Contains(bloc.Bloc)) return; // rendu périmé

        _editionIndexBloc = _blocsApercu.IndexOf(bloc);
        _editionDebut = bloc.Debut;
        _editionLongueur = bloc.Longueur;
        _editionSourceOriginale = bloc.Source;
        _editionPrefixe = string.Empty;
        _compteursBaseMots = CompterMots(Text ?? string.Empty);
        _compteursBaseCaracteres = (Text ?? string.Empty).Length;

        Controls.TextBox editeur = CreerEditeurBloc(bloc.Source);
        var conteneur = new BlockUIContainer(editeur) { Margin = bloc.Bloc.Margin };
        doc.Blocks.InsertBefore(bloc.Bloc, conteneur);
        doc.Blocks.Remove(bloc.Bloc);
        _editeurBloc = editeur;
        _editionEnCours = true;

        int caret = Math.Clamp(offsetRendu, 0, editeur.Text.Length);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            editeur.Focus();
            editeur.CaretIndex = caret;
            conteneur.BringIntoView();
        });
    }

    /// <summary>
    /// Commence un nouveau bloc à la fin du document (clic dans le
    /// vide sous le dernier bloc, ou aperçu vide) : un champ
    /// d'édition vide est ajouté à la fin de l'aperçu. À la
    /// confirmation, le texte tapé est ajouté à Text, précédé des
    /// retours à la ligne qu'il faut pour en faire un nouveau bloc
    /// Markdown. Un champ laissé vide (ou que des espaces) ne change
    /// rien.
    /// </summary>
    private void CommencerEditionNouveauBloc()
    {
        if (_previewBox == null || !MarkdownPreview || IsReadOnly || !MarkdownBlockEditingEnabled) return;
        if (_editionEnCours) TerminerEditionBloc(annuler: false);
        string texte = Text ?? string.Empty;
        _editionIndexBloc = _blocsApercu.Count;
        _editionDebut = texte.Length;
        _editionLongueur = 0;
        _editionSourceOriginale = string.Empty;
        _editionPrefixe =
            texte.Length == 0 || texte.EndsWith("\n\n", StringComparison.Ordinal)
                ? string.Empty
                : texte.EndsWith("\n", StringComparison.Ordinal) ? "\n" : "\n\n";
        _compteursBaseMots = CompterMots(texte);
        _compteursBaseCaracteres = texte.Length;

        Controls.TextBox editeur = CreerEditeurBloc(string.Empty);
        var conteneur = new BlockUIContainer(editeur) { Margin = new Thickness(0, 0, 0, 8) };
        _previewBox.Document.Blocks.Add(conteneur);
        _editeurBloc = editeur;
        _editionEnCours = true;

        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            editeur.Focus();
            conteneur.BringIntoView();
        });
    }

    // Champ d'édition de la source d'un bloc : texte brut en police
    // à chasse fixe (on voit qu'on édite de la source, pas du rendu),
    // couleurs du contrôle (fond et texte suivent le thème de la
    // fenêtre hôte, pas un blanc forcé). Entrée = nouvelle ligne
    // dans la source ; Ctrl+Entrée confirme ; Échap annule.
    private Controls.TextBox CreerEditeurBloc(string source)
    {
        var editeur = new Controls.TextBox
        {
            Text = source.Replace("\r\n", "\n").Replace("\n", "\r\n"),
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Consolas"),
            FontSize = FontSize,
            Foreground = Foreground,
            Background = Background,
            BorderBrush = FocusedBorderBrush ?? BorderBrush,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(4),
            ToolTip = TexteLangue("RichTextBox_BlockEdit_Tooltip",
                "Markdown source — Esc cancels, Ctrl+Enter confirms")
        };
        editeur.PreviewKeyDown += EditeurBloc_PreviewKeyDown;
        editeur.LostKeyboardFocus += EditeurBloc_LostKeyboardFocus;
        // Compteurs en direct pendant la frappe dans le bloc
        // (v54, lot J) : branche apres la pose du Text initial,
        // donc pas de recalcul parasite a la creation.
        editeur.TextChanged += EditeurBloc_TextChanged;
        return editeur;
    }

    // Frappe dans le champ d'edition d'un bloc (tape, colle,
    // efface, Ctrl+Z du TextBox...) : les compteurs suivent le
    // texte provisoire. Text ne change qu'a la confirmation ;
    // Echap / annulation repasse par RefreshCounts (voir
    // TerminerEditionBloc).
    private void EditeurBloc_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_editionEnCours || sender != _editeurBloc) return;
        // Compteurs provisoires par delta sur la fenêtre du bloc
        // (v58) : même résultat que le splice complet
        // (TexteAvecEditionBloc + comptage), sans recopier tout le
        // document à chaque touche. Le texte édité est d'abord
        // ramené au style de retours de la source (le champ rend
        // \r\n) pour que les compteurs provisoires soient
        // exactement ceux d'après confirmation.
        string texte = Text ?? string.Empty;
        string edite = NormaliserRetoursEdition(
            _editeurBloc.Text ?? string.Empty,
            _editionLongueur > 0 ? _editionSourceOriginale : texte);
        (int mots, int caracteres) = CompteursEditionBloc(
            texte, _compteursBaseMots, _compteursBaseCaracteres,
            _editionDebut, _editionLongueur, _editionPrefixe, edite);
        WordCount = mots;
        CharacterCount = caracteres;
        RefreshStatusBar();
    }

    private void EditeurBloc_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_editionEnCours || sender != _editeurBloc) return;
        if (e.Key == Key.Escape)
        {
            TerminerEditionBloc(annuler: true);
            RefocusApercu();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter
            && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            TerminerEditionBloc(annuler: false);
            RefocusApercu();
            e.Handled = true;
        }
    }

    // Sortie du champ d'édition (clic ailleurs, Tab, bouton de la
    // barre...) : l'édition est confirmée et le bloc se re-rend.
    private void EditeurBloc_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_editionEnCours && sender == _editeurBloc)
        {
            TerminerEditionBloc(annuler: false);
        }
    }

    // Après Échap / Ctrl+Entrée, le focus clavier revient à l'aperçu,
    // curseur au début du bloc qui vient d'être édité.
    private void RefocusApercu()
    {
        if (_previewBox == null) return;
        _previewBox.Focus();
        if (_editionIndexBloc >= 0 && _editionIndexBloc < _blocsApercu.Count)
        {
            _previewBox.CaretPosition = _blocsApercu[_editionIndexBloc].Bloc.ContentStart;
        }
    }

    /// <summary>
    /// Termine l'édition du bloc en cours. Confirmation (annuler =
    /// faux) : la source modifiée remplace l'ancienne aux bornes du
    /// bloc dans Text, le champ interne est resynchronisé, les
    /// compteurs sont recalculés, l'aperçu se re-rend et TextChanged
    /// est levé. Annulation (Échap) : Text ne change pas, l'aperçu
    /// se re-rend tel quel. Si Text a changé de l'extérieur pendant
    /// l'édition, les bornes ne correspondent plus : l'édition est
    /// abandonnée plutôt que d'écraser le nouveau texte.
    /// </summary>
    private void TerminerEditionBloc(bool annuler)
    {
        if (!_editionEnCours) return;
        _editionEnCours = false;
        Controls.TextBox? editeur = _editeurBloc;
        _editeurBloc = null;
        if (editeur != null)
        {
            // Le champ est jete avec le re-rendu : on se desabonne
            // quand meme (RA6.3), aucun handler orphelin ne peut
            // recalculer les compteurs apres coup.
            editeur.TextChanged -= EditeurBloc_TextChanged;
            editeur.PreviewKeyDown -= EditeurBloc_PreviewKeyDown;
            editeur.LostKeyboardFocus -= EditeurBloc_LostKeyboardFocus;
        }

        // Le champ rend \r\n ; la source confirmée reprend le style
        // de retours du bloc d'origine (v58, voir
        // NormaliserRetoursEdition) : un bloc multi-lignes confirmé
        // sans changement n'est plus réécrit pour rien.
        string texteEdite = NormaliserRetoursEdition(
            editeur?.Text ?? _editionSourceOriginale,
            _editionLongueur > 0 ? _editionSourceOriginale : (Text ?? string.Empty));
        bool sansChangement = annuler
            || (_editionLongueur == 0 && string.IsNullOrWhiteSpace(texteEdite));
        string nouvelleSource = _editionPrefixe + texteEdite;
        if (!sansChangement && nouvelleSource == _editionSourceOriginale)
        {
            sansChangement = true;
        }
        if (sansChangement)
        {
            // Annulation ou aucun changement : les compteurs
            // provisoires de la frappe sont remplaces par ceux de
            // Text, inchange (v54, lot J).
            RefreshCounts();
            RendreApercu();
            return;
        }

        string texteActuel = Text ?? string.Empty;
        if (_editionDebut < 0
            || _editionDebut + _editionLongueur > texteActuel.Length
            || texteActuel.Substring(_editionDebut, _editionLongueur) != _editionSourceOriginale)
        {
            RefreshCounts();
            RendreApercu();
            return;
        }

        string nouveauTexte = texteActuel[.._editionDebut]
            + nouvelleSource
            + texteActuel[(_editionDebut + _editionLongueur)..];
        _positionRecherche = -1;
        _isSyncing = true;
        try
        {
            // SetCurrentValue (v56) : le texte confirmé remonte
            // dans la source du Binding TwoWay, Binding intact.
            SetCurrentValue(TextProperty, nouveauTexte);
        }
        finally
        {
            _isSyncing = false;
        }
        SyncTextToInner();
        RefreshCounts();
        RefreshWatermark();
        RendreApercu();
        LeverTextChanged();
    }

    #endregion

    #region Méthodes publiques

    public void Undo()
    {
        _innerBox?.Undo();
    }

    public void Redo()
    {
        _innerBox?.Redo();
    }

    public void SelectAll()
    {
        _innerBox?.SelectAll();
    }

    /// <summary>
    /// Efface la mise en forme de la sélection (ou du point
    /// d'insertion) : police, taille, gras, italique, soulignés,
    /// couleurs, surligneur — puis remet l'alignement à gauche.
    /// Les listes ne sont pas touchées (désactiver puces/numéros
    /// se fait avec leurs boutons).
    /// </summary>
    public void ClearFormatting()
    {
        // C1 (v53) : ApplyPropertyValue(..., DependencyProperty.UnsetValue)
        // plantait (ArgumentException : le type 'NamedObject' n'est pas
        // valide pour FontWeight, voir image15 du rapport) — UnsetValue
        // n'est pas une valeur valide pour ApplyPropertyValue. La
        // méthode prévue pour ça est ClearAllProperties : elle efface
        // toutes les propriétés de mise en forme de la sélection
        // (police, taille, gras, italique, soulignés, couleurs,
        // surligneur), sans toucher aux listes ni au texte.
        if (_innerBox == null) return;
        TextSelection sel = _innerBox.Selection;
        sel.ClearAllProperties();
        Paragraph? para = sel.Start.Paragraph;
        if (para != null) para.TextAlignment = TextAlignment.Left;
        _innerBox.Focus();
    }

    /// <summary>
    /// Sélectionne la prochaine occurrence de SearchText après le
    /// curseur (retour au début en fin de document). Insensible à
    /// la casse. Faux si SearchText est vide ou introuvable. En
    /// aperçu Markdown, la recherche agit sur le texte rendu de
    /// l'aperçu (v58) ; sinon sur le texte de la zone d'édition.
    /// L'occurrence trouvée est ramenée dans la vue.
    /// </summary>
    public bool FindNext()
    {
        return FindNextCore(focus: true);
    }

    /// <summary>
    /// Sélectionne l'occurrence précédente de SearchText avant le
    /// curseur (retour à la fin en début de document). Insensible
    /// à la casse. Faux si SearchText est vide ou introuvable.
    /// </summary>
    public bool FindPrevious()
    {
        return FindPreviousCore(focus: true);
    }

    // Zone visée par la recherche (v58) : l'aperçu rendu en mode
    // Markdown (c'est le texte que l'utilisateur voit), sinon la
    // zone d'édition. Avant, la recherche en aperçu sélectionnait
    // dans le champ interne caché : résultat invisible, et le
    // bouton de recherche était désactivé en aperçu.
    private Controls.RichTextBox? BoiteRecherche()
        => MarkdownPreview && _previewBox != null ? _previewBox : _innerBox;

    private bool FindNextCore(bool focus)
    {
        Controls.RichTextBox? boite = BoiteRecherche();
        if (boite == null || string.IsNullOrEmpty(SearchText)) return false;
        (string texte, List<SegmentTexte> segments) = CartographierTexte(boite);
        int depart = _positionRecherche >= 0
            ? _positionRecherche + SearchText.Length
            : 0;
        int index = depart <= texte.Length
            ? texte.IndexOf(SearchText, depart, StringComparison.OrdinalIgnoreCase)
            : -1;
        if (index < 0)
        {
            index = texte.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase);
        }
        if (index < 0)
        {
            _positionRecherche = -1;
            return false;
        }
        return SelectionnerOccurrence(boite, segments, texte, index, focus);
    }

    private bool FindPreviousCore(bool focus)
    {
        Controls.RichTextBox? boite = BoiteRecherche();
        if (boite == null || string.IsNullOrEmpty(SearchText)) return false;
        (string texte, List<SegmentTexte> segments) = CartographierTexte(boite);
        int index;
        if (_positionRecherche > 0)
        {
            index = texte.LastIndexOf(SearchText, _positionRecherche - 1,
                StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            index = texte.LastIndexOf(SearchText, StringComparison.OrdinalIgnoreCase);
        }
        if (index < 0)
        {
            index = texte.LastIndexOf(SearchText, StringComparison.OrdinalIgnoreCase);
        }
        if (index < 0)
        {
            _positionRecherche = -1;
            return false;
        }
        return SelectionnerOccurrence(boite, segments, texte, index, focus);
    }

    private bool SelectionnerOccurrence(
        Controls.RichTextBox boite, List<SegmentTexte> segments, string texte, int index, bool focus)
    {
        TextPointer? debut = PointerVersIndex(boite, segments, index, texte);
        TextPointer? fin = PointerVersIndex(boite, segments, index + SearchText.Length, texte);
        if (debut == null || fin == null) return false;
        boite.Selection.Select(debut, fin);
        _positionRecherche = index;
        // Ramener l'occurrence dans la vue (v58) : sélectionner un
        // texte hors écran ne faisait rien voir (constat v57 : « le
        // bouton rechercher ne fait rien » quand le résultat était
        // plus bas dans le document).
        debut.Paragraph?.BringIntoView();
        if (focus) boite.Focus();
        return true;
    }

    // Un segment de texte brut : un Run du document et l'index de
    // son premier caractère dans le texte brut reconstruit.
    private sealed record SegmentTexte(TextPointer Debut, int IndexDebut, string Texte);

    /// <summary>
    /// Reconstruit le texte brut du document, Run par Run, dans
    /// l'ordre, avec "\r\n" entre les blocs (comme TextRange.Text).
    /// Chaque Run est repéré par son TextPointer de début : on peut
    /// ensuite retrouver la position exacte d'un index de caractère.
    /// </summary>
    private (string Texte, List<SegmentTexte> Segments) CartographierTexte(Controls.RichTextBox boite)
    {
        var segments = new List<SegmentTexte>();
        var texte = new StringBuilder();
        bool dejaEcrit = false;

        void Blocs(BlockCollection blocs)
        {
            foreach (Block bloc in blocs)
            {
                switch (bloc)
                {
                    case Paragraph para:
                        if (dejaEcrit) texte.Append("\r\n");
                        dejaEcrit = true;
                        Inlines(para.Inlines);
                        break;
                    case List liste:
                        foreach (ListItem item in liste.ListItems) Blocs(item.Blocks);
                        break;
                    case Section section:
                        Blocs(section.Blocks);
                        break;
                    default:
                        break; // Table, BlockUIContainer : pas de texte brut ici
                }
            }
        }

        void Inlines(InlineCollection inlines)
        {
            foreach (Inline inline in inlines)
            {
                switch (inline)
                {
                    case Run run:
                        if (run.Text.Length > 0)
                        {
                            segments.Add(new SegmentTexte(run.ContentStart, texte.Length, run.Text));
                            texte.Append(run.Text);
                        }
                        break;
                    case Span span:
                        Inlines(span.Inlines);
                        break;
                    default:
                        break; // InlineUIContainer, etc. : pas de texte
                }
            }
        }

        Blocs(boite.Document.Blocks);
        return (texte.ToString(), segments);
    }

    /// <summary>
    /// TextPointer du caractère d'index donné dans le texte brut.
    /// P9 (v53) : l'ancien code faisait
    /// Document.ContentStart.GetPositionAtOffset(index) — or un
    /// décalage de TextPointer compte aussi les balises (début de
    /// paragraphe, début de Run : 2 symboles avant le premier
    /// caractère), pas seulement les caractères. La sélection
    /// tombait 2 caractères trop tôt (« y d » au lieu de « dog »,
    /// image14 du rapport). Ici on ne déplace le pointeur qu'à
    /// l'intérieur d'un seul Run, où les décalages sont de purs
    /// caractères : la sélection tombe exactement sur l'occurrence.
    /// </summary>
    private TextPointer? PointerVersIndex(
        Controls.RichTextBox boite, List<SegmentTexte> segments, int index, string texte)
    {
        if (index >= texte.Length) return boite.Document.ContentEnd;
        if (index <= 0) return boite.Document.ContentStart;
        foreach (SegmentTexte segment in segments)
        {
            int fin = segment.IndexDebut + segment.Texte.Length;
            if (index >= segment.IndexDebut && index <= fin)
            {
                return segment.Debut.GetPositionAtOffset(index - segment.IndexDebut);
            }
            if (index < segment.IndexDebut)
            {
                // Index dans un séparateur "\r\n" : début du Run suivant.
                return segment.Debut;
            }
        }
        return boite.Document.ContentEnd;
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

    private void RefreshNeon()
    {
        if (_glowBorder != null)
        {
            NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Badge (pastille sur un coin)

    // Pastille du badge : créée une seule fois par grille racine et
    // réutilisée tant que le template ne change pas. Si le template
    // est réappliqué, la grille est une nouvelle instance : on recrée
    // la pastille pour la nouvelle grille (l'ancienne part avec
    // l'ancien arbre visuel). IsHitTestVisible = false (posé par
    // BadgeHelper.CreateBadge) : la pastille ne bloque jamais les clics.
    private void AttachBadge(Controls.Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null || _badge.Parent != rootGrid)
        {
            _badge = BadgeHelper.CreateBadge();
            rootGrid.Children.Add(_badge);
        }
        RefreshBadge();
    }

    // Applique le texte, les couleurs et la position (RA6.1 : rien
    // si la pastille n'existe pas encore — le template n'est pas
    // appliqué, ex. : BadgeText posé avant le chargement ; la pose
    // est rattrapée par AttachBadge dans OnApplyTemplate).
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template

    // La Language héritée change (xml:lang de la fenêtre, bascule
    // de langue de l'app hôte) : les textes du contrôle suivent,
    // comme au changement de UiLanguage (v55). Les méthodes de
    // rafraîchissement gardent leurs champs null (template pas
    // encore appliqué pendant le chargement : aucun plantage).
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == LanguageProperty) RefreshLangueUi();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_innerBox != null)
        {
            _innerBox.TextChanged -= InnerBox_TextChanged;
            _innerBox.SelectionChanged -= InnerBox_SelectionChanged;
            _innerBox.PreviewMouseWheel -= Editeur_PreviewMouseWheel;
            _innerBox.PreviewMouseLeftButtonDown -= Editeur_PreviewMouseLeftButtonDown;
        }
        if (_previewBox != null)
        {
            _previewBox.PreviewMouseWheel -= Editeur_PreviewMouseWheel;
            _previewBox.PreviewMouseLeftButtonDown -= Editeur_PreviewMouseLeftButtonDown;
            _previewBox.RemoveHandler(UIElement.PreviewMouseLeftButtonDownEvent,
                new MouseButtonEventHandler(PreviewBox_PreviewMouseLeftButtonDown));
            _previewBox.RemoveHandler(UIElement.PreviewMouseLeftButtonUpEvent,
                new MouseButtonEventHandler(PreviewBox_PreviewMouseLeftButtonUp));
            _previewBox.RemoveHandler(Keyboard.PreviewKeyDownEvent,
                new KeyEventHandler(PreviewBox_PreviewKeyDown));
        }
        if (_hamburgerBtn != null) _hamburgerBtn.Click -= HamburgerBtn_Click;

        _innerBox = Template.FindName("innerBox", this) as Controls.RichTextBox;
        _previewBox = Template.FindName("previewBox", this) as Controls.RichTextBox;
        _editorGrid = Template.FindName("editorGrid", this) as Controls.Grid;
        _toolbarBorder = Template.FindName("toolbarBorder", this) as Controls.Border;
        _toolbarPanel = Template.FindName("toolbarPanel", this) as Controls.StackPanel;
        _hamburgerBtn = Template.FindName("hamburgerBtn", this) as Controls.Button;
        _overflowPopup = Template.FindName("overflowPopup", this) as Controls.Primitives.Popup;
        _overflowPanel = Template.FindName("overflowPanel", this) as Controls.StackPanel;
        _watermark = Template.FindName("watermark", this) as Controls.TextBlock;
        _glowBorder = Template.FindName("glowBorder", this) as Border;
        _statusText = Template.FindName("statusText", this) as Controls.TextBlock;

        if (_innerBox != null)
        {
            _innerBox.TextChanged += InnerBox_TextChanged;
            _innerBox.SelectionChanged += InnerBox_SelectionChanged;
            // Molette (v53, C3) : l'éditeur fait défiler son propre
            // texte au lieu de la page derrière (voir
            // Editeur_PreviewMouseWheel). Clic : referme les popups
            // de couleur (v53, P10).
            _innerBox.PreviewMouseWheel += Editeur_PreviewMouseWheel;
            _innerBox.PreviewMouseLeftButtonDown += Editeur_PreviewMouseLeftButtonDown;
            _innerBox.IsReadOnly = IsReadOnly;
            _innerBox.Language = LangueCorrecteur();
            SpellCheck.SetIsEnabled(_innerBox, SpellCheckEnabled);
        }
        if (_previewBox != null)
        {
            _previewBox.PreviewMouseWheel += Editeur_PreviewMouseWheel;
            _previewBox.PreviewMouseLeftButtonDown += Editeur_PreviewMouseLeftButtonDown;
            // Édition de bloc (v54) : clic simple = révéler la source
            // du bloc ; Entrée / F2 = même chose au clavier.
            // handledEventsToo (v58) : le TextEditor du RichTextBox
            // peut marquer ces événements Preview comme traités
            // (capture de la souris, pose du curseur) avant que nos
            // handlers ne passent ; avec += ils seraient sautés et
            // le clic n'ouvrirait jamais l'édition (constat v57 :
            // « MarkdownBlockEditingEnabled fonctionne absolument
            // pas » au clic, alors que F2 marchait). AddHandler avec
            // handledEventsToo garantit notre passage ; nos handlers
            // ne marquent Handled que quand ils ouvrent l'édition.
            _previewBox.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent,
                new MouseButtonEventHandler(PreviewBox_PreviewMouseLeftButtonDown), true);
            _previewBox.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent,
                new MouseButtonEventHandler(PreviewBox_PreviewMouseLeftButtonUp), true);
            _previewBox.AddHandler(Keyboard.PreviewKeyDownEvent,
                new KeyEventHandler(PreviewBox_PreviewKeyDown), true);
            _previewBox.Language = LangueCorrecteur();
        }
        // Template (ré)appliqué : aucun bloc en édition, la
        // correspondance bloc ↔ source sera reconstruite au rendu.
        _editionEnCours = false;
        _editeurBloc = null;
        _sourisApercuEnfoncee = false;
        _blocsApercu = new List<MarkdownHelper.BlocSource>();
        _scrollEditeur = null;
        _scrollApercu = null;
        if (_hamburgerBtn != null) _hamburgerBtn.Click += HamburgerBtn_Click;
        if (_overflowPopup != null && _hamburgerBtn != null)
        {
            _overflowPopup.PlacementTarget = _hamburgerBtn;
            _overflowPopup.Placement = PlacementMode.Bottom;
            _overflowPopup.StaysOpen = false;
        }

        // État initial : le document et le texte posés en XAML/code
        // avant le chargement doivent remplir le champ interne.
        if (_innerBox != null)
        {
            if (Document == null)
            {
                // SetCurrentValue (v56) : adopter le document du
                // champ interne sans détruire un Binding.
                SetCurrentValue(DocumentProperty, _innerBox.Document);
            }
            else if (!ReferenceEquals(_innerBox.Document, Document))
            {
                _innerBox.Document = Document;
            }
        }
        SyncTextToInner();
        RefreshNeon();
        AttachBadge(Template.FindName("fieldGrid", this) as Controls.Grid);
        RefreshWatermark();
        RefreshCounts();
        RefreshZoom();
        RefreshModeAffichage();
        CreerBarreOutils();
        RefreshStatusBar();
    }

    private void HamburgerBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_overflowPopup != null)
        {
            _overflowPopup.IsOpen = !_overflowPopup.IsOpen;
        }
    }

    /// <summary>
    /// Largeur désirée : si le conteneur ne donne pas de largeur
    /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
    /// serait celle du texte et le champ grandirait à chaque lettre
    /// tapée. On plafonne à MinWidth (300 par défaut) : le champ
    /// garde sa taille et le texte défile dedans, comme un
    /// RichTextBox classique dans une grille.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);

        if (double.IsInfinity(availableSize.Width))
        {
            size.Width = MinWidth;
        }
        return size;
    }

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : 2 lignes (barre d'outils + zone d'édition).
        // "glowBorder" (fond + bordure, porte la lueur néon) derrière
        // tout le reste (texte net).
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "fieldGrid";
        var row0 = new FrameworkElementFactory(typeof(RowDefinition));
        row0.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        var row1 = new FrameworkElementFactory(typeof(RowDefinition));
        row1.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
        var row2 = new FrameworkElementFactory(typeof(RowDefinition));
        row2.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        grid.AppendChild(row0);
        grid.AppendChild(row1);
        grid.AppendChild(row2);

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "glowBorder";
        border.SetValue(Controls.Grid.RowSpanProperty, 3);
        border.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

        // --- Barre d'outils (ligne 0) ---
        FrameworkElementFactory toolbarBorder = new(typeof(Controls.Border));
        toolbarBorder.Name = "toolbarBorder";
        toolbarBorder.SetValue(Controls.Grid.RowProperty, 0);
        toolbarBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(ToolbarBackground)) { RelativeSource = templatedParent });
        toolbarBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(0, 0, 0, 1));
        toolbarBorder.SetValue(Controls.Border.BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFE0E0E0")));

        FrameworkElementFactory toolbarGrid = new(typeof(Controls.Grid));
        var col0 = new FrameworkElementFactory(typeof(ColumnDefinition));
        col0.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        var col1 = new FrameworkElementFactory(typeof(ColumnDefinition));
        col1.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        toolbarGrid.AppendChild(col0);
        toolbarGrid.AppendChild(col1);

        // Panneau des boutons : rempli en code par CreerBarreOutils (lot 2).
        FrameworkElementFactory toolbarPanel = new(typeof(Controls.StackPanel));
        toolbarPanel.Name = "toolbarPanel";
        toolbarPanel.SetValue(Controls.StackPanel.OrientationProperty, Orientation.Horizontal);
        toolbarPanel.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 2, 4, 2));
        toolbarPanel.SetValue(Controls.Grid.ColumnProperty, 0);

        // Bouton hamburger (≡) : masqué tant qu'aucun bouton ne déborde
        // (c'est RefreshDebordement, lot 2, qui l'affiche au besoin).
        FrameworkElementFactory hamburgerBtn = new(typeof(Controls.Button));
        hamburgerBtn.Name = "hamburgerBtn";
        hamburgerBtn.SetValue(Controls.Grid.ColumnProperty, 1);
        hamburgerBtn.SetValue(FrameworkElement.WidthProperty, 28.0);
        hamburgerBtn.SetValue(FrameworkElement.HeightProperty, 28.0);
        hamburgerBtn.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 2, 4, 2));
        hamburgerBtn.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        hamburgerBtn.SetValue(Controls.Control.ToolTipProperty, "More tools");
        FrameworkElementFactory hamburgerIcon = new(typeof(Controls.TextBlock));
        hamburgerIcon.SetValue(Controls.TextBlock.TextProperty, "≡");
        hamburgerIcon.SetValue(Controls.TextBlock.FontSizeProperty, 14.0);
        hamburgerIcon.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        hamburgerIcon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        hamburgerBtn.AppendChild(hamburgerIcon);

        toolbarGrid.AppendChild(toolbarPanel);
        toolbarGrid.AppendChild(hamburgerBtn);
        toolbarBorder.AppendChild(toolbarGrid);

        // --- Zone d'édition (ligne 1) ---
        FrameworkElementFactory editorGrid = new(typeof(Controls.Grid));
        editorGrid.Name = "editorGrid";
        editorGrid.SetValue(Controls.Grid.RowProperty, 1);

        FrameworkElementFactory innerBox = new(typeof(Controls.RichTextBox));
        innerBox.Name = "innerBox";
        innerBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        innerBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        innerBox.SetValue(Controls.RichTextBox.AcceptsReturnProperty, true);
        innerBox.SetValue(Controls.Primitives.TextBoxBase.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        innerBox.SetValue(Controls.Primitives.TextBoxBase.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        innerBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        innerBox.SetBinding(
            Controls.Control.FontFamilyProperty,
            new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
        innerBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        innerBox.SetBinding(
            Controls.Control.FontStyleProperty,
            new WPF.Data.Binding(nameof(FontStyle)) { RelativeSource = templatedParent });
        innerBox.SetBinding(
            Controls.Control.FontWeightProperty,
            new WPF.Data.Binding(nameof(FontWeight)) { RelativeSource = templatedParent });
        innerBox.SetBinding(
            Controls.Control.FontStretchProperty,
            new WPF.Data.Binding(nameof(FontStretch)) { RelativeSource = templatedParent });
        // Marge = le Padding du contrôle (le texte ne touche pas les
        // coins) ; Padding interne à 0 pour ne pas le compter 2 fois.
        innerBox.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });
        innerBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));

        // Aperçu Markdown (lecture seule, liens cliquables) : masqué
        // par défaut, affiché par le trigger sur MarkdownPreview.
        FrameworkElementFactory previewBox = new(typeof(Controls.RichTextBox));
        previewBox.Name = "previewBox";
        previewBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        previewBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        previewBox.SetValue(Controls.RichTextBox.IsReadOnlyProperty, true);
        previewBox.SetValue(Controls.RichTextBox.IsDocumentEnabledProperty, true);
        previewBox.SetValue(Controls.Primitives.TextBoxBase.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        previewBox.SetValue(Controls.Primitives.TextBoxBase.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        previewBox.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        previewBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        previewBox.SetBinding(
            Controls.Control.FontFamilyProperty,
            new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
        previewBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        previewBox.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });
        previewBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));

        // Texte d'aide : visible seulement quand le document est vide
        // (géré en code par RefreshWatermark, pas par trigger : il
        // doit aussi se masquer en aperçu Markdown). Ne capte pas les
        // clics : on peut cliquer "à travers" pour mettre le focus
        // dans le champ. Toujours un peu transparent (0,6).
        FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
        watermark.Name = "watermark";
        watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        watermark.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
        watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        watermark.SetValue(UIElement.OpacityProperty, 0.6);
        watermark.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });
        watermark.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(Watermark)) { RelativeSource = templatedParent });
        watermark.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
        watermark.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        editorGrid.AppendChild(innerBox);
        editorGrid.AppendChild(previewBox);
        editorGrid.AppendChild(watermark);

        // --- Barre de statut (ligne 2, v53, P12) : compteurs Word,
        // comme dans Word, sous la zone d'édition. Visible par défaut
        // (ShowStatusBar), texte posé en code (RefreshStatusBar).
        FrameworkElementFactory statusBorder = new(typeof(Controls.Border));
        statusBorder.Name = "statusBorder";
        statusBorder.SetValue(Controls.Grid.RowProperty, 2);
        statusBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(0, 1, 0, 0));
        statusBorder.SetValue(Controls.Border.BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFE0E0E0")));
        FrameworkElementFactory statusText = new(typeof(Controls.TextBlock));
        statusText.Name = "statusText";
        statusText.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 2, 8, 2));
        statusText.SetValue(Controls.TextBlock.FontSizeProperty, 11.0);
        statusText.SetValue(UIElement.OpacityProperty, 0.75);
        statusText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        statusBorder.AppendChild(statusText);

        // Popup du débordement (menu hamburger) : son contenu est
        // rempli en code par RefreshDebordement (lot 2).
        FrameworkElementFactory overflowPopup = new(typeof(Controls.Primitives.Popup));
        overflowPopup.Name = "overflowPopup";
        overflowPopup.SetValue(Controls.Primitives.Popup.AllowsTransparencyProperty, true);
        FrameworkElementFactory overflowBorder = new(typeof(Controls.Border));
        overflowBorder.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.White);
        overflowBorder.SetValue(Controls.Border.BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        overflowBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
        overflowBorder.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(6));
        overflowBorder.SetValue(FrameworkElement.MarginProperty, new Thickness(0));
        overflowBorder.SetValue(Controls.Border.PaddingProperty, new Thickness(4));
        FrameworkElementFactory overflowPanel = new(typeof(Controls.StackPanel));
        overflowPanel.Name = "overflowPanel";
        overflowPanel.SetValue(Controls.StackPanel.OrientationProperty, Orientation.Vertical);
        overflowBorder.AppendChild(overflowPanel);
        overflowPopup.AppendChild(overflowBorder);

        grid.AppendChild(border);
        grid.AppendChild(toolbarBorder);
        grid.AppendChild(editorGrid);
        grid.AppendChild(statusBorder);
        grid.AppendChild(overflowPopup);

        Controls.ControlTemplate template = new(typeof(RichTextBoxCustom));
        template.VisualTree = grid;

        // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
        Trigger focusTrigger = new()
        {
            Property = UIElement.IsKeyboardFocusWithinProperty,
            Value = true
        };
        MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
        focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
        focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        focusTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = focusBinding
        });
        template.Triggers.Add(focusTrigger);

        // Barre masquée quand ShowToolbar est faux.
        Trigger noToolbarTrigger = new()
        {
            Property = ShowToolbarProperty,
            Value = false
        };
        noToolbarTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "toolbarBorder",
            Value = Visibility.Collapsed
        });
        template.Triggers.Add(noToolbarTrigger);

        // Barre de statut masquee seulement quand ShowStatusBar est
        // faux (v54, lot J) : aucun autre mode ne la cache — ni la
        // barre d'outils affichee, ni l'apercu Markdown, ni
        // l'edition d'un bloc. La visibilite vient du trigger, pas
        // d'une valeur locale posee en code (RA6.5).
        Trigger noStatusTrigger = new()
        {
            Property = ShowStatusBarProperty,
            Value = false
        };
        noStatusTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "statusBorder",
            Value = Visibility.Collapsed
        });
        template.Triggers.Add(noStatusTrigger);

        // Aperçu Markdown : l'éditeur disparaît, l'aperçu apparaît
        // (texte en lecture seule, boutons désactivés sauf la bascule).
        Trigger previewTrigger = new()
        {
            Property = MarkdownPreviewProperty,
            Value = true
        };
        previewTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "previewBox",
            Value = Visibility.Visible
        });
        previewTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "innerBox",
            Value = Visibility.Collapsed
        });
        // (v53, P8) : la barre n'est plus désactivée en bloc — sinon
        // la bascule Source ⇄ Aperçu, qui est dans la barre, serait
        // désactivée elle aussi et on ne pourrait plus revenir à
        // l'édition. Ce sont les boutons de mise en forme qui sont
        // désactivés un par un (RefreshEtatModeAffichage).
        template.Triggers.Add(previewTrigger);

        // Désactivé : champ estompé.
        Trigger disabledTrigger = new()
        {
            Property = UIElement.IsEnabledProperty,
            Value = false
        };
        disabledTrigger.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            TargetName = "fieldGrid",
            Value = 0.5
        });
        template.Triggers.Add(disabledTrigger);

        return template;
    }

    #endregion

    #region Barre d'outils (boutons, icônes, commandes, hamburger)

    private static readonly double[] TaillesPolice =
        { 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 32, 36, 48, 72 };

    // Style partagé des boutons de la barre : plat (fond transparent),
    // coins ToolbarButtonCornerRadius, survol / appuyé / actif liés aux
    // DPs partagés (retombées neutres quand ils sont null). Le style
    // est créé une fois et partagé par tous les boutons (ToggleButton
    // et Button ont chacun le leur, le Toggle ajoute le trigger actif).
    private Style CreerStyleBoutonBarre(bool estToggle)
    {
        Type typeBouton = estToggle
            ? typeof(Controls.Primitives.ToggleButton)
            : typeof(Controls.Button);
        var style = new Style(typeBouton);
        var template = new ControlTemplate(typeBouton);

        WPF.Data.RelativeSource ancetre = new(
            WPF.Data.RelativeSourceMode.FindAncestor, typeof(RichTextBoxCustom), 1);

        var fond = new FrameworkElementFactory(typeof(Border));
        fond.Name = "fondBouton";
        fond.SetBinding(
            Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(ToolbarButtonBackground))
            {
                RelativeSource = ancetre,
                TargetNullValue = Media.Brushes.Transparent
            });
        fond.SetBinding(
            Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(ToolbarButtonCornerRadius))
            {
                RelativeSource = ancetre
            });
        var presenteur = new FrameworkElementFactory(typeof(ContentPresenter));
        presenteur.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenteur.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        fond.AppendChild(presenteur);
        template.VisualTree = fond;

        // Actif (toggle coché) : fond ToolbarButtonActiveBackground.
        if (estToggle)
        {
            var actif = new Trigger
            {
                Property = Controls.Primitives.ToggleButton.IsCheckedProperty,
                Value = true
            };
            actif.Setters.Add(new Setter
            {
                Property = Border.BackgroundProperty,
                TargetName = "fondBouton",
                Value = new WPF.Data.Binding(nameof(ToolbarButtonActiveBackground))
                {
                    RelativeSource = ancetre,
                    TargetNullValue = FallbackActiveBrush
                }
            });
            template.Triggers.Add(actif);
        }

        // Survol : fond ToolbarButtonHoverBackground.
        var survol = new Trigger
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        survol.Setters.Add(new Setter
        {
            Property = Border.BackgroundProperty,
            TargetName = "fondBouton",
            Value = new WPF.Data.Binding(nameof(ToolbarButtonHoverBackground))
            {
                RelativeSource = ancetre,
                TargetNullValue = FallbackHoverBrush
            }
        });
        template.Triggers.Add(survol);

        // Appuyé : fond ToolbarButtonPressedBackground (dernier = gagne sur le survol).
        var appuye = new Trigger
        {
            Property = Controls.Primitives.ButtonBase.IsPressedProperty,
            Value = true
        };
        appuye.Setters.Add(new Setter
        {
            Property = Border.BackgroundProperty,
            TargetName = "fondBouton",
            Value = new WPF.Data.Binding(nameof(ToolbarButtonPressedBackground))
            {
                RelativeSource = ancetre,
                TargetNullValue = FallbackPressedBrush
            }
        });
        template.Triggers.Add(appuye);

        // Désactivé : bouton estompé.
        var desactive = new Trigger
        {
            Property = UIElement.IsEnabledProperty,
            Value = false
        };
        desactive.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            Value = 0.5
        });
        template.Triggers.Add(desactive);

        style.Setters.Add(new Setter
        {
            Property = Control.TemplateProperty,
            Value = template
        });
        return style;
    }

    // Crée les 17 éléments de la barre (combos police/taille, B/I/U/S,
    // couleurs, alignements, puces/numéros, annuler/rétablir, effacer)
    // et les ajoute au panneau. Appelé dans OnApplyTemplate.
    private void CreerBarreOutils()
    {
        if (_toolbarPanel == null) return;
        if (!_barreCreee)
        {
            ConstruireElementsBarre();
            _barreCreee = true;
        }
        // (Ré)attacher les éléments au panneau courant (nouveau à chaque
        // application du template) : on vide les deux panneaux d'abord
        // (certains éléments peuvent être dans la Popup de débordement).
        _toolbarPanel.Children.Clear();
        _overflowPanel?.Children.Clear();
        foreach (FrameworkElement item in _barreItems)
        {
            item.HorizontalAlignment = HorizontalAlignment.Left;
            // Bascule Source/Aperçu (v58) : hors mode Markdown, elle
            // reste cachée et hors des panneaux (RefreshDebordement
            // la ré-épingle dès que le mode Markdown est actif).
            if (item == _btnBasculeApercu && !_basculeMarkdownVisible)
            {
                item.Visibility = Visibility.Collapsed;
                continue;
            }
            item.Visibility = Visibility.Visible;
            _toolbarPanel.Children.Add(item);
        }
        _toolbarPanel.SizeChanged += PanneauBarre_SizeChanged;
        AppliquerStylesBarre();
        RefreshBarreOutils();
        RefreshEtatModeAffichage();
        RefreshTextesBarreOutils();
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(RefreshDebordement));
    }

    private void PanneauBarre_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshDebordement();
    }

    private void ConstruireElementsBarre()
    {
        _styleBoutonBarre = CreerStyleBoutonBarre(estToggle: false);
        _styleToggleBarre = CreerStyleBoutonBarre(estToggle: true);

        // Police : toutes les polices du système, triées par nom.
        // MaxDropDownHeight (v53, P10) : la liste est bornée, avec
        // sa propre barre de défilement.
        _comboPolice = new Controls.ComboBox
        {
            Width = 130,
            ToolTip = TexteLangue("RichTextBox_Toolbar_Font", "Font"),
            ItemsSource = Fonts.SystemFontFamilies.OrderBy(f => f.Source).ToList(),
            MaxDropDownHeight = 200,
            Margin = new Thickness(1)
        };
        _comboPolice.SelectionChanged += ComboPolice_SelectionChanged;
        _comboPolice.DropDownOpened += Combo_DropDownOpened;

        // Taille : liste + saisie libre (comme dans Word).
        _comboTaille = new Controls.ComboBox
        {
            Width = 64,
            ToolTip = TexteLangue("RichTextBox_Toolbar_Size", "Size"),
            ItemsSource = TaillesPolice.ToList(),
            IsEditable = true,
            MaxDropDownHeight = 200,
            Margin = new Thickness(1)
        };
        _comboTaille.SelectionChanged += ComboTaille_SelectionChanged;
        _comboTaille.LostFocus += ComboTaille_LostFocus;
        _comboTaille.DropDownOpened += Combo_DropDownOpened;

        _btnGras = CreerToggle(TexteLangue("RichTextBox_Toolbar_Bold", "Bold"), IconeLettre("B", FontWeights.Bold, null),
            (s, e) => BasculerGras());
        _btnItalique = CreerToggle(TexteLangue("RichTextBox_Toolbar_Italic", "Italic"), IconeLettre("I", FontWeights.Normal, FontStyles.Italic),
            (s, e) => BasculerItalique());
        _btnSouligne = CreerToggle(TexteLangue("RichTextBox_Toolbar_Underline", "Underline"), IconeLettre("U", FontWeights.Normal, null, TextDecorations.Underline),
            (s, e) => BasculerSouligne());
        _btnBarre = CreerToggle(TexteLangue("RichTextBox_Toolbar_Strikethrough", "Strikethrough"), IconeLettre("S", FontWeights.Normal, null, TextDecorations.Strikethrough),
            (s, e) => BasculerBarre());

        _btnCouleurTexte = CreerBoutonAction(TexteLangue("RichTextBox_Toolbar_TextColor", "Text color"), CreerIconeCouleurTexte(),
            (s, e) => BasculerPopupCouleurTexte());
        _btnSurligneur = CreerBoutonAction(TexteLangue("RichTextBox_Toolbar_Highlight", "Highlight"), CreerIconeSurligneur(),
            (s, e) => BasculerPopupSurligneur());

        _btnAlignGauche = CreerToggle(TexteLangue("RichTextBox_Toolbar_AlignLeft", "Align left"), CreerIconeAlignement(TextAlignment.Left),
            (s, e) => AppliquerAlignement(TextAlignment.Left));
        _btnAlignCentre = CreerToggle(TexteLangue("RichTextBox_Toolbar_AlignCenter", "Align center"), CreerIconeAlignement(TextAlignment.Center),
            (s, e) => AppliquerAlignement(TextAlignment.Center));
        _btnAlignDroite = CreerToggle(TexteLangue("RichTextBox_Toolbar_AlignRight", "Align right"), CreerIconeAlignement(TextAlignment.Right),
            (s, e) => AppliquerAlignement(TextAlignment.Right));
        _btnAlignJustifie = CreerToggle(TexteLangue("RichTextBox_Toolbar_Justify", "Justify"), CreerIconeAlignement(TextAlignment.Justify),
            (s, e) => AppliquerAlignement(TextAlignment.Justify));

        _btnPuces = CreerToggle(TexteLangue("RichTextBox_Toolbar_Bullets", "Bullets"), CreerIconePuces(),
            (s, e) => BasculerPuces());
        _btnNumeros = CreerToggle(TexteLangue("RichTextBox_Toolbar_Numbering", "Numbering"), CreerIconeNumeros(),
            (s, e) => BasculerNumeros());

        _btnAnnuler = CreerBoutonAction(TexteLangue("RichTextBox_Toolbar_Undo", "Undo"), IconeFleche(retour: true),
            (s, e) => { _innerBox?.Undo(); RefreshBarreOutils(); });
        _btnRetablir = CreerBoutonAction(TexteLangue("RichTextBox_Toolbar_Redo", "Redo"), IconeFleche(retour: false),
            (s, e) => { _innerBox?.Redo(); RefreshBarreOutils(); });
        _btnEffacer = CreerBoutonAction(TexteLangue("RichTextBox_Toolbar_ClearFormatting", "Clear formatting"), CreerIconeEffacer(),
            (s, e) => { ClearFormatting(); RefreshBarreOutils(); });

        // Recherche (v53, P9) : ouvre la mini boîte de dialogue de
        // recherche (champ + Suivant/Précédent).
        _btnRecherche = CreerBoutonAction(
            TexteLangue("RichTextBox_Toolbar_Search", "Search"), CreerIconeLoupe(),
            (s, e) => BasculerPopupRecherche());

        // Bascule Markdown (v53, P8) : bouton VISIBLE avec libellé
        // explicite (pas juste une icône) — Samuel n'avait pas vu
        // qu'on pouvait basculer. Le clic inverse MarkdownPreview ;
        // l'état coché suit la propriété (RefreshBarreOutils).
        _btnBasculeApercu = new Controls.Primitives.ToggleButton
        {
            Height = 28,
            MinWidth = 110,
            Margin = new Thickness(1),
            ToolTip = TexteLangue("RichTextBox_Toolbar_MarkdownTooltip",
                "Switch between source and preview"),
            Style = _styleToggleBarre
        };
        _texteBasculeApercu = new TextBlock
        {
            Text = TexteLangue("RichTextBox_Toolbar_Markdown", "Source ⇄ Preview"),
            FontSize = 12,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 6, 0)
        };
        _btnBasculeApercu.Content = _texteBasculeApercu;
        _btnBasculeApercu.Click += (s, e) => { MarkdownPreview = !MarkdownPreview; };
        // Visible seulement en mode Markdown (v58) : dès la création
        // si l'aperçu est déjà actif (posé en XAML), sinon cachée
        // jusqu'à la première activation de l'aperçu.
        if (MarkdownPreview) _basculeMarkdownVisible = true;
        _btnBasculeApercu.Visibility = _basculeMarkdownVisible
            ? Visibility.Visible
            : Visibility.Collapsed;

        // Popup de recherche (v53, P9).
        CreerPopupRecherche();

        // Popups de couleur (ColorPickerCustom de la librairie, règle 8 de Samuel).
        _popupCouleurTexte = CreerPopupCouleur(
            _btnCouleurTexte, Media.Colors.Black,
            c => AppliquerCouleurTexte(c), out _pickerCouleurTexte);
        _popupSurligneur = CreerPopupCouleur(
            _btnSurligneur, Media.Colors.Yellow,
            c => AppliquerSurligneur(c), out _pickerSurligneur);

        _barreItems.Add(_comboPolice);
        _barreItems.Add(_comboTaille);
        _barreItems.Add(CreerSeparateur());
        _barreItems.Add(_btnGras);
        _barreItems.Add(_btnItalique);
        _barreItems.Add(_btnSouligne);
        _barreItems.Add(_btnBarre);
        _barreItems.Add(CreerSeparateur());
        _barreItems.Add(_btnCouleurTexte);
        _barreItems.Add(_btnSurligneur);
        _barreItems.Add(CreerSeparateur());
        _barreItems.Add(_btnAlignGauche);
        _barreItems.Add(_btnAlignCentre);
        _barreItems.Add(_btnAlignDroite);
        _barreItems.Add(_btnAlignJustifie);
        _barreItems.Add(CreerSeparateur());
        _barreItems.Add(_btnPuces);
        _barreItems.Add(_btnNumeros);
        _barreItems.Add(CreerSeparateur());
        _barreItems.Add(_btnAnnuler);
        _barreItems.Add(_btnRetablir);
        _barreItems.Add(_btnEffacer);
        _barreItems.Add(CreerSeparateur());
        _barreItems.Add(_btnRecherche);
        _barreItems.Add(CreerSeparateur());
        _barreItems.Add(_btnBasculeApercu);
    }

    private Controls.Primitives.ToggleButton CreerToggle(
        string infoBulle, UIElement icone, RoutedEventHandler clic)
    {
        var bouton = new Controls.Primitives.ToggleButton
        {
            Width = 28,
            Height = 28,
            Margin = new Thickness(1),
            ToolTip = infoBulle,
            Style = _styleToggleBarre,
            Content = icone
        };
        bouton.Click += clic;
        return bouton;
    }

    private Controls.Button CreerBoutonAction(
        string infoBulle, UIElement icone, RoutedEventHandler clic)
    {
        var bouton = new Controls.Button
        {
            Width = 28,
            Height = 28,
            Margin = new Thickness(1),
            ToolTip = infoBulle,
            Style = _styleBoutonBarre,
            Content = icone
        };
        bouton.Click += clic;
        return bouton;
    }

    private Border CreerSeparateur()
    {
        var separateur = new Border
        {
            Width = 1,
            Height = 20,
            Margin = new Thickness(4, 4, 4, 4),
            VerticalAlignment = VerticalAlignment.Center,
            Background = PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FFE0E0E0"))
        };
        _separateurs.Add(separateur);
        return separateur;
    }

    // Popup de couleur : un ColorPickerCustom dans un cadre arrondi.
    // Le picker applique la couleur dès qu'elle change (clic sur une
    // pastille, curseur, champ Hex) ; la Popup se ferme au clic dehors.
    private Controls.Primitives.Popup CreerPopupCouleur(
        Controls.Button cible, Media.Color initiale,
        Action<Media.Color> appliquer, out ColorPickerCustom picker)
    {
        // Poser SelectedColor lève ColorChanged (noir -> initiale) :
        // sans la garde, la création de la Popup appliquerait la
        // couleur à la sélection sans que l'utilisateur ait rien choisi.
        _syncPicker = true;
        ColorPickerCustom nouveauPicker;
        try
        {
            nouveauPicker = new ColorPickerCustom
            {
                Width = 260,
                SelectedColor = initiale
            };
        }
        finally
        {
            _syncPicker = false;
        }
        picker = nouveauPicker;
        picker.ColorChanged += (s, e) =>
        {
            if (_syncPicker) return;
            appliquer(e.NewColor);
        };
        var cadre = new Border
        {
            Background = Media.Brushes.White,
            BorderBrush = PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(6),
            Child = picker
        };
        var popup = new Controls.Primitives.Popup
        {
            PlacementTarget = cible,
            Placement = PlacementMode.Bottom,
            // StaysOpen = true (v53, P10) : à false, la Popup capte
            // la souris et avale les clics sur la Popup du
            // ColorPicker (ses pastilles sont dans leur propre
            // Popup) — on ne pouvait jamais choisir de couleur, le
            // surligneur (et la couleur de texte) semblaient ne pas
            // marcher. Fermeture : bouton de la barre (bascule),
            // clic dans l'éditeur, ou ouverture de l'autre popup.
            StaysOpen = true,
            AllowsTransparency = true,
            Child = cadre
        };
        // Fermeture finale (v58) : focus rendu à l'éditeur et
        // sélection réduite pour voir la couleur appliquée (voir
        // PopupCouleur_Closed). La cible d'ancrage est reposée à
        // chaque ouverture (CiblePopup) : ancrer sur un bouton
        // relégué au menu hamburger fermé perdait la popup.
        popup.Closed += PopupCouleur_Closed;
        return popup;
    }

    // Cible d'ancrage d'une popup de la barre (v58) : le bouton
    // lui-même s'il est dans la barre visible, sinon le bouton
    // hamburger. Cause racine v57 (surligneur, couleur de texte et
    // recherche « ne font rien ») : à 400 px de large, les boutons
    // couleur/surligneur/recherche débordent dans le menu hamburger ;
    // les handlers refermaient le hamburger puis ouvraient leur
    // popup ancrée sur le bouton, devenu invisible dans une popup
    // fermée (sans source de présentation) — la popup s'ouvrait
    // hors de portée (coin de l'écran) ou pas du tout. Ancrée sur
    // le hamburger (toujours dans l'arbre principal quand un
    // débordement existe), la popup s'ouvre sous la barre, visible.
    private FrameworkElement CiblePopup(FrameworkElement? bouton)
    {
        if (bouton != null && _toolbarPanel != null
            && _toolbarPanel.Children.Contains(bouton))
            return bouton;
        return _hamburgerBtn ?? (FrameworkElement?)_toolbarBorder ?? this;
    }

    // Capture la sélection à colorier (v58) : appelée à l'ouverture
    // d'une popup de couleur quand aucune plage n'est active. En
    // bascule d'une popup de couleur à l'autre, la plage capturée
    // est gardée (le texte choisi reste le même).
    private void CapturerPlageCouleur()
    {
        if (_innerBox == null) return;
        if (_plageCouleurDoc != null
            && ReferenceEquals(_plageCouleurDoc, _innerBox.Document)
            && _plageCouleurDebut != null && _plageCouleurFin != null)
            return;
        _plageCouleurDebut = _innerBox.Selection.Start
            .GetInsertionPosition(LogicalDirection.Forward);
        _plageCouleurFin = _innerBox.Selection.End
            .GetInsertionPosition(LogicalDirection.Backward);
        _plageCouleurDoc = _innerBox.Document;
    }

    // Fermeture d'une popup de couleur (v58) : si c'est la
    // fermeture finale (pas une bascule vers l'autre popup, et
    // l'autre popup est fermée), le focus revient à l'éditeur et
    // la sélection est réduite à son extrémité pour voir la
    // couleur appliquée sans le bleu de sélection (intention v53
    // P10, déplacée de chaque application vers la fermeture :
    // pendant le choix, la plage reste sélectionnée et chaque
    // curseur/pastille recolore le même texte).
    private void PopupCouleur_Closed(object? sender, EventArgs e)
    {
        if (_changementPopupCouleur) return;
        if ((_popupCouleurTexte?.IsOpen ?? false)
            || (_popupSurligneur?.IsOpen ?? false)) return;
        bool plageValide = _plageCouleurDoc != null
            && _innerBox != null
            && ReferenceEquals(_plageCouleurDoc, _innerBox.Document)
            && _plageCouleurDebut != null && _plageCouleurFin != null;
        bool appliquee = _couleurAppliqueeSession;
        _plageCouleurDebut = null;
        _plageCouleurFin = null;
        _plageCouleurDoc = null;
        _couleurAppliqueeSession = false;
        if (_innerBox == null || MarkdownPreview) return;
        _innerBox.Focus();
        // Réduction seulement si une couleur a été appliquée :
        // ouvrir puis refermer sans choisir garde la sélection.
        if (plageValide && appliquee) ReduireSelectionPourVoirResultat();
    }

    // Ouvre la palette du picker dès l'ouverture de la popup de
    // couleur (v58) : avant, il fallait cliquer le A, puis le champ
    // du ColorPicker, puis une pastille — le premier clic semblait
    // ne rien faire. Le dropdown du picker s'ouvre en différé
    // (la popup parente doit exister à l'écran d'abord).
    private void OuvrirPalettePicker(ColorPickerCustom? picker, Controls.Primitives.Popup popup)
    {
        if (picker == null) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (popup.IsOpen) picker.IsDropDownOpen = true;
        });
    }

    private void BasculerPopupCouleurTexte()
    {
        if (_popupCouleurTexte == null) return;
        bool ouverture = !_popupCouleurTexte.IsOpen;
        // Le menu hamburger (StaysOpen=false) capte la souris : on
        // le referme avant d'ouvrir la popup de couleur (v53, P10).
        FermerPopupDebordement();
        _changementPopupCouleur = true;
        try
        {
            if (_popupSurligneur != null) _popupSurligneur.IsOpen = false;
        }
        finally
        {
            _changementPopupCouleur = false;
        }
        if (ouverture && _pickerCouleurTexte != null)
        {
            CapturerPlageCouleur();
            // Le picker s'ouvre sur la couleur de la sélection (ou la dernière).
            // Garde : poser SelectedColor ne doit pas appliquer la couleur.
            _syncPicker = true;
            try
            {
                _pickerCouleurTexte.SelectedColor =
                    CouleurSelection(TextElement.ForegroundProperty, _derniereCouleurTexte);
            }
            finally
            {
                _syncPicker = false;
            }
            _popupCouleurTexte.PlacementTarget = CiblePopup(_btnCouleurTexte);
        }
        _popupCouleurTexte.IsOpen = ouverture;
        if (ouverture) OuvrirPalettePicker(_pickerCouleurTexte, _popupCouleurTexte);
    }

    private void BasculerPopupSurligneur()
    {
        if (_popupSurligneur == null) return;
        bool ouverture = !_popupSurligneur.IsOpen;
        // Le menu hamburger (StaysOpen=false) capte la souris : on
        // le referme avant d'ouvrir la popup de couleur (v53, P10).
        FermerPopupDebordement();
        _changementPopupCouleur = true;
        try
        {
            if (_popupCouleurTexte != null) _popupCouleurTexte.IsOpen = false;
        }
        finally
        {
            _changementPopupCouleur = false;
        }
        if (ouverture && _pickerSurligneur != null)
        {
            CapturerPlageCouleur();
            // Garde : poser SelectedColor ne doit pas appliquer la couleur.
            _syncPicker = true;
            try
            {
                _pickerSurligneur.SelectedColor =
                    CouleurSelection(TextElement.BackgroundProperty, _dernierSurligneur);
            }
            finally
            {
                _syncPicker = false;
            }
            _popupSurligneur.PlacementTarget = CiblePopup(_btnSurligneur);
        }
        _popupSurligneur.IsOpen = ouverture;
        if (ouverture) OuvrirPalettePicker(_pickerSurligneur, _popupSurligneur);
    }

    #region Icônes (dessinées en code, formes géométriques)

    // Les icônes TextBlock héritent du Foreground du bouton
    // automatiquement ; les formes (Rectangle, Path, Ellipse) lient
    // leur Fill / Stroke au Foreground du bouton englobant.
    private static WPF.Data.Binding LierForegroundBouton()
    {
        return new WPF.Data.Binding(nameof(Control.Foreground))
        {
            RelativeSource = new WPF.Data.RelativeSource(
                WPF.Data.RelativeSourceMode.FindAncestor,
                typeof(Controls.Primitives.ButtonBase), 1)
        };
    }

    private static TextBlock IconeLettre(
        string lettre, FontWeight graisse, FontStyle? style,
        TextDecorationCollection? soulignement = null)
    {
        var texte = new TextBlock
        {
            Text = lettre,
            FontSize = 13,
            FontWeight = graisse,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (style.HasValue) texte.FontStyle = style.Value;
        if (soulignement != null) texte.TextDecorations = soulignement;
        return texte;
    }

    // « A » gras + petite barre de couleur en dessous (couleur courante).
    private Grid CreerIconeCouleurTexte()
    {
        var grille = new Grid { Width = 16, Height = 16 };
        var a = new TextBlock
        {
            Text = "A",
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top
        };
        _barreCouleurTexte = new Rectangle
        {
            Width = 12,
            Height = 3,
            Fill = PinceauHelper.Gele(_derniereCouleurTexte),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 1)
        };
        grille.Children.Add(a);
        grille.Children.Add(_barreCouleurTexte);
        return grille;
    }

    // « A » gras + petite barre de couleur en dessous (surligneur courant).
    private Grid CreerIconeSurligneur()
    {
        var grille = new Grid { Width = 16, Height = 16 };
        var a = new TextBlock
        {
            Text = "A",
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top
        };
        _barreSurligneur = new Rectangle
        {
            Width = 12,
            Height = 3,
            Fill = PinceauHelper.Gele(_dernierSurligneur),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 1)
        };
        grille.Children.Add(a);
        grille.Children.Add(_barreSurligneur);
        return grille;
    }

    // 4 lignes : longueurs selon l'alignement.
    private static UIElement CreerIconeAlignement(TextAlignment alignement)
    {
        double[] longueurs = alignement switch
        {
            TextAlignment.Center => new[] { 10.0, 14.0, 10.0, 14.0 },
            TextAlignment.Right => new[] { 10.0, 14.0, 10.0, 14.0 },
            TextAlignment.Justify => new[] { 14.0, 14.0, 14.0, 14.0 },
            _ => new[] { 14.0, 10.0, 14.0, 10.0 },
        };
        HorizontalAlignment align = alignement switch
        {
            TextAlignment.Center => HorizontalAlignment.Center,
            TextAlignment.Right => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Left,
        };
        var pile = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        foreach (double longueur in longueurs)
        {
            var ligne = new Rectangle
            {
                Width = longueur,
                Height = 2,
                Margin = new Thickness(0, 1, 0, 1),
                HorizontalAlignment = align
            };
            ligne.SetBinding(Shape.FillProperty, LierForegroundBouton());
            pile.Children.Add(ligne);
        }
        return pile;
    }

    // 3 points + 3 lignes.
    private static UIElement CreerIconePuces()
    {
        var toile = new Canvas { Width = 16, Height = 16 };
        double[] y = { 1, 6, 11 };
        foreach (double haut in y)
        {
            var point = new Ellipse { Width = 3, Height = 3 };
            Canvas.SetLeft(point, 1);
            Canvas.SetTop(point, haut);
            point.SetBinding(Shape.FillProperty, LierForegroundBouton());
            toile.Children.Add(point);
            var ligne = new Rectangle { Width = 9, Height = 2 };
            Canvas.SetLeft(ligne, 6);
            Canvas.SetTop(ligne, haut + 0.5);
            ligne.SetBinding(Shape.FillProperty, LierForegroundBouton());
            toile.Children.Add(ligne);
        }
        return toile;
    }

    // Chiffres 1/2/3 + 3 lignes.
    private static UIElement CreerIconeNumeros()
    {
        var toile = new Canvas { Width = 16, Height = 16 };
        string[] chiffres = { "1", "2", "3" };
        double[] y = { 0, 5, 10 };
        for (int i = 0; i < 3; i++)
        {
            var chiffre = new TextBlock { Text = chiffres[i], FontSize = 7 };
            Canvas.SetLeft(chiffre, 0);
            Canvas.SetTop(chiffre, y[i]);
            toile.Children.Add(chiffre);
            var ligne = new Rectangle { Width = 8, Height = 2 };
            Canvas.SetLeft(ligne, 7);
            Canvas.SetTop(ligne, y[i] + 1.5);
            ligne.SetBinding(Shape.FillProperty, LierForegroundBouton());
            toile.Children.Add(ligne);
        }
        return toile;
    }

    // Flèches d'annulation / rétablissement (glyphes ↶ ↷, police de symboles).
    private static TextBlock IconeFleche(bool retour)
    {
        return new TextBlock
        {
            Text = retour ? "↶" : "↷",
            FontSize = 15,
            FontFamily = new FontFamily("Segoe UI Symbol"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    // « A » gras + petite croix en bas à droite.
    private static UIElement CreerIconeEffacer()
    {
        var grille = new Grid { Width = 16, Height = 16 };
        var a = new TextBlock
        {
            Text = "A",
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var croix = new Path
        {
            Data = Geometry.Parse("M 0,0 L 7,7 M 7,0 L 0,7"),
            StrokeThickness = 1.6,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom
        };
        croix.SetBinding(Shape.StrokeProperty, LierForegroundBouton());
        grille.Children.Add(a);
        grille.Children.Add(croix);
        return grille;
    }

    #endregion

    #region Commandes de mise en forme

    private void AppliquerProprieteCaractere(DependencyProperty propriete, object valeur)
    {
        if (_innerBox == null) return;
        _innerBox.Selection.ApplyPropertyValue(propriete, valeur);
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    private void BasculerGras()
    {
        if (_innerBox == null) return;
        object actuel = _innerBox.Selection.GetPropertyValue(TextElement.FontWeightProperty);
        FontWeight nouveau = actuel is FontWeight poids && poids == FontWeights.Bold
            ? FontWeights.Normal
            : FontWeights.Bold;
        AppliquerProprieteCaractere(TextElement.FontWeightProperty, nouveau);
    }

    private void BasculerItalique()
    {
        if (_innerBox == null) return;
        object actuel = _innerBox.Selection.GetPropertyValue(TextElement.FontStyleProperty);
        FontStyle nouveau = actuel is FontStyle style && style == FontStyles.Italic
            ? FontStyles.Normal
            : FontStyles.Italic;
        AppliquerProprieteCaractere(TextElement.FontStyleProperty, nouveau);
    }

    private void BasculerSouligne() => BasculerSoulignement(TextDecorationLocation.Underline);

    private void BasculerBarre() => BasculerSoulignement(TextDecorationLocation.Strikethrough);

    // Bascule un soulignement (souligné ou barré) : on reconstruit la
    // collection sans la décoration visée (si elle y était) ou avec
    // (si elle n'y était pas). Une sélection mixte repart de zéro.
    private void BasculerSoulignement(TextDecorationLocation emplacement)
    {
        if (_innerBox == null) return;
        var actuelle = _innerBox.Selection.GetPropertyValue(
            Inline.TextDecorationsProperty) as TextDecorationCollection;
        var nouvelle = new TextDecorationCollection();
        bool present = false;
        if (actuelle != null)
        {
            foreach (TextDecoration deco in actuelle)
            {
                if (deco.Location == emplacement) present = true;
                else nouvelle.Add(deco);
            }
        }
        if (!present)
        {
            nouvelle.Add(emplacement == TextDecorationLocation.Underline
                ? TextDecorations.Underline[0]
                : TextDecorations.Strikethrough[0]);
        }
        AppliquerProprieteCaractere(Inline.TextDecorationsProperty, nouvelle);
    }

    // Application d'une couleur pendant le choix (v58) : la plage
    // capturée à l'ouverture est recoloriée à chaque curseur et
    // chaque pastille, sans prendre le focus (le focus reste au
    // picker : curseurs et champ Hex gardent la main) et sans
    // réduire la sélection (la réduction se fait à la fermeture,
    // PopupCouleur_Closed). Avant : AppliquerProprieteCaractere
    // prenait le focus puis ReduireSelectionPourVoirResultat
    // réduisait la sélection au curseur — le premier choix
    // marchait, tous les suivants ne recoloriaient plus le texte
    // (« je ne peux plus changer la couleur »). Plage vide
    // (curseur seul) : la sélection courante reçoit la couleur,
    // qui devient la mise en forme du prochain texte tapé.
    private void AppliquerCouleurPlage(DependencyProperty propriete, Media.Color couleur)
    {
        if (_innerBox == null) return;
        var pinceau = PinceauHelper.Gele(couleur);
        if (_plageCouleurDoc != null
            && ReferenceEquals(_plageCouleurDoc, _innerBox.Document)
            && _plageCouleurDebut != null && _plageCouleurFin != null
            && _plageCouleurDebut.CompareTo(_plageCouleurFin) < 0)
        {
            new TextRange(_plageCouleurDebut, _plageCouleurFin)
                .ApplyPropertyValue(propriete, pinceau);
            _innerBox.Selection.Select(_plageCouleurDebut, _plageCouleurFin);
        }
        else
        {
            _innerBox.Selection.ApplyPropertyValue(propriete, pinceau);
        }
        _couleurAppliqueeSession = true;
        RefreshBarreOutils();
    }

    private void AppliquerCouleurTexte(Media.Color couleur)
    {
        _derniereCouleurTexte = couleur;
        if (_barreCouleurTexte != null)
        {
            _barreCouleurTexte.Fill = PinceauHelper.Gele(couleur);
        }
        AppliquerCouleurPlage(TextElement.ForegroundProperty, couleur);
    }

    private void AppliquerSurligneur(Media.Color couleur)
    {
        _dernierSurligneur = couleur;
        if (_barreSurligneur != null)
        {
            _barreSurligneur.Fill = PinceauHelper.Gele(couleur);
        }
        AppliquerCouleurPlage(TextElement.BackgroundProperty, couleur);
    }

    private void AppliquerAlignement(TextAlignment alignement)
    {
        if (_innerBox == null) return;
        switch (alignement)
        {
            case TextAlignment.Center:
                EditingCommands.AlignCenter.Execute(null, _innerBox);
                break;
            case TextAlignment.Right:
                EditingCommands.AlignRight.Execute(null, _innerBox);
                break;
            case TextAlignment.Justify:
                EditingCommands.AlignJustify.Execute(null, _innerBox);
                break;
            default:
                EditingCommands.AlignLeft.Execute(null, _innerBox);
                break;
        }
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    private void BasculerPuces()
    {
        if (_innerBox == null) return;
        EditingCommands.ToggleBullets.Execute(null, _innerBox);
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    private void BasculerNumeros()
    {
        if (_innerBox == null) return;
        EditingCommands.ToggleNumbering.Execute(null, _innerBox);
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    private void ComboPolice_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_majBarre || _comboPolice == null) return;
        if (_comboPolice.SelectedItem is FontFamily police)
        {
            AppliquerProprieteCaractere(TextElement.FontFamilyProperty, police);
        }
    }

    private void ComboTaille_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_majBarre || _comboTaille == null) return;
        if (_comboTaille.SelectedItem is double taille)
        {
            AppliquerProprieteCaractere(TextElement.FontSizeProperty, taille);
        }
    }

    private void ComboTaille_LostFocus(object sender, RoutedEventArgs e)
    {
        // Taille tapée à la main (la combo est éditable) : on l'applique
        // à la perte de focus. Bornée 6 à 200.
        if (_majBarre || _comboTaille == null) return;
        if (double.TryParse(_comboTaille.Text, NumberStyles.Float,
                CultureInfo.InvariantCulture, out double taille)
            && taille >= 6 && taille <= 200)
        {
            AppliquerProprieteCaractere(TextElement.FontSizeProperty, taille);
        }
    }

    #endregion

    #region États actifs de la barre

    // Styles partagés de la barre (v58) : couleurs des boutons et
    // des combos (DP ToolbarButtonForeground), style des listes
    // déroulantes. Ne dépendent que des DPs Toolbar* : appliqués à
    // la création de la barre et au changement d'un DP Toolbar*,
    // plus à chaque frappe (avant, chaque touche refaisait des
    // ClearValue et des retraits de ressources sur tous les
    // boutons — invalidations en cascade, lag à la frappe).
    private void AppliquerStylesBarre()
    {
        if (!_barreCreee) return;
        foreach (Control bouton in TousLesBoutonsBarre())
        {
            if (ToolbarButtonForeground != null) bouton.Foreground = ToolbarButtonForeground;
            else bouton.ClearValue(Control.ForegroundProperty);
        }
        if (_comboPolice != null)
        {
            if (ToolbarButtonForeground != null) _comboPolice.Foreground = ToolbarButtonForeground;
            else _comboPolice.ClearValue(Control.ForegroundProperty);
        }
        if (_comboTaille != null)
        {
            if (ToolbarButtonForeground != null) _comboTaille.Foreground = ToolbarButtonForeground;
            else _comboTaille.ClearValue(Control.ForegroundProperty);
        }
        AppliquerStyleListesDeroulantes();
    }

    // Pose un état coché seulement s'il change (v58) : poser la
    // même valeur à chaque frappe invalide le bouton pour rien.
    private static void PoserCoche(Controls.Primitives.ToggleButton? bouton, bool valeur)
    {
        if (bouton != null && bouton.IsChecked != valeur) bouton.IsChecked = valeur;
    }

    // Met à jour les états actifs de la barre (gras, alignement...)
    // depuis la sélection courante. Appelé quand le texte change et
    // quand la sélection change (donc à chaque frappe) : chaque pose
    // est gardée par un test d'égalité (v58) pour ne pas invalider
    // boutons et combos quand rien n'a changé. La garde _majBarre
    // empêche les handlers des combos de se redéclencher pendant la
    // mise à jour. Les styles (couleurs partagées) vivent dans
    // AppliquerStylesBarre ; l'activation selon le mode d'affichage
    // dans RefreshEtatModeAffichage.
    private void RefreshBarreOutils()
    {
        if (!_barreCreee || _innerBox == null) return;
        _majBarre = true;
        try
        {
            TextSelection sel = _innerBox.Selection;

            // États actifs (valeur mixte = UnsetValue -> décoché).
            PoserCoche(_btnGras, sel.GetPropertyValue(TextElement.FontWeightProperty)
                is FontWeight poidsG && poidsG == FontWeights.Bold);
            PoserCoche(_btnItalique, sel.GetPropertyValue(TextElement.FontStyleProperty)
                is FontStyle styleI && styleI == FontStyles.Italic);
            PoserCoche(_btnSouligne, DecorationPresente(sel, TextDecorationLocation.Underline));
            PoserCoche(_btnBarre, DecorationPresente(sel, TextDecorationLocation.Strikethrough));

            // Alignement du paragraphe sous le curseur.
            Paragraph? para = sel.Start.Paragraph;
            TextAlignment alignement = para?.TextAlignment ?? TextAlignment.Left;
            PoserCoche(_btnAlignGauche, alignement == TextAlignment.Left);
            PoserCoche(_btnAlignCentre, alignement == TextAlignment.Center);
            PoserCoche(_btnAlignDroite, alignement == TextAlignment.Right);
            PoserCoche(_btnAlignJustifie, alignement == TextAlignment.Justify);

            // Puces / numéros : le paragraphe est-il dans une liste ?
            // (Paragraphe -> ListItem -> List : on remonte les parents.)
            List? liste = ListeParente(para);
            PoserCoche(_btnPuces, liste != null && liste.MarkerStyle == TextMarkerStyle.Disc);
            PoserCoche(_btnNumeros, liste != null && liste.MarkerStyle == TextMarkerStyle.Decimal);

            // Annuler / rétablir.
            if (_btnAnnuler != null && _btnAnnuler.IsEnabled != _innerBox.CanUndo)
                _btnAnnuler.IsEnabled = _innerBox.CanUndo;
            if (_btnRetablir != null && _btnRetablir.IsEnabled != _innerBox.CanRedo)
                _btnRetablir.IsEnabled = _innerBox.CanRedo;

            // Police / taille de la sélection (posées seulement si
            // elles changent : poser SelectedItem/Text à chaque
            // frappe relançait la machinerie des combos).
            if (_comboPolice != null)
            {
                FontFamily? police = sel.GetPropertyValue(TextElement.FontFamilyProperty) as FontFamily;
                if (!Equals(_comboPolice.SelectedItem, police))
                    _comboPolice.SelectedItem = police;
            }
            if (_comboTaille != null)
            {
                object taille = sel.GetPropertyValue(TextElement.FontSizeProperty);
                string texteTaille = taille is double tt
                    ? tt.ToString("0.#", CultureInfo.InvariantCulture)
                    : string.Empty;
                if (_comboTaille.Text != texteTaille) _comboTaille.Text = texteTaille;
            }

            // Barres de couleur (couleur de la sélection, sinon
            // dernière couleur) : nouveau pinceau seulement si la
            // couleur affichée change.
            if (_barreCouleurTexte != null)
            {
                Media.Color couleur = CouleurSelection(
                    TextElement.ForegroundProperty, _derniereCouleurTexte);
                if ((_barreCouleurTexte.Fill as SolidColorBrush)?.Color != couleur)
                    _barreCouleurTexte.Fill = PinceauHelper.Gele(couleur);
            }
            if (_barreSurligneur != null)
            {
                Media.Color couleur = CouleurSelection(
                    TextElement.BackgroundProperty, _dernierSurligneur);
                if ((_barreSurligneur.Fill as SolidColorBrush)?.Color != couleur)
                    _barreSurligneur.Fill = PinceauHelper.Gele(couleur);
            }

            // Bascule Markdown (v53, P8) : l'état coché suit la propriété.
            PoserCoche(_btnBasculeApercu, MarkdownPreview);
        }
        finally
        {
            _majBarre = false;
        }
    }

    private static bool DecorationPresente(TextSelection sel, TextDecorationLocation emplacement)
    {
        if (sel.GetPropertyValue(Inline.TextDecorationsProperty) is TextDecorationCollection decos)
        {
            foreach (TextDecoration deco in decos)
            {
                if (deco.Location == emplacement) return true;
            }
        }
        return false;
    }

    private static List? ListeParente(Paragraph? para)
    {
        DependencyObject? parent = para?.Parent;
        while (parent != null)
        {
            if (parent is List liste) return liste;
            parent = parent switch
            {
                TextElement element => element.Parent,
                FrameworkContentElement element => element.Parent,
                _ => null
            };
        }
        return null;
    }

    private Media.Color CouleurSelection(DependencyProperty propriete, Media.Color defaut)
    {
        if (_innerBox == null) return defaut;
        if (_innerBox.Selection.GetPropertyValue(propriete) is SolidColorBrush pinceau)
        {
            return pinceau.Color;
        }
        return defaut;
    }

    private IEnumerable<Control> TousLesBoutonsBarre()
    {
        Control?[] boutons =
        {
            _btnGras, _btnItalique, _btnSouligne, _btnBarre,
            _btnCouleurTexte, _btnSurligneur,
            _btnAlignGauche, _btnAlignCentre, _btnAlignDroite, _btnAlignJustifie,
            _btnPuces, _btnNumeros, _btnAnnuler, _btnRetablir, _btnEffacer,
            _btnRecherche, _btnBasculeApercu
        };
        foreach (Control? bouton in boutons)
        {
            if (bouton != null) yield return bouton;
        }
    }

    #endregion

    #region Barre d'outils (langue embarquée v55, bascule, recherche, statut, molette)

    // --- Langue de l'interface du contrôle (v55, résolveur v56) ---
    // Textes embarqués (FR/EN/DE/ES) : le contrôle se suffit à
    // lui-même, sans le gestionnaire de langue (fonctionnalité
    // de la vitrine, déménagée en v55). La résolution — langue
    // effective (UiLanguage, sinon Language héritée), clé de
    // table, langue du correcteur — vit dans LanguageResolver
    // (Common.cs, v56), partagée avec les contrôles qui auront
    // leurs propres textes ; les tables ci-dessous restent ici.
    // Hors des 4 langues, les textes retombent en anglais et le
    // correcteur garde la Language héritée telle quelle
    // (Samuel, 2026-12-01).

    private static readonly Dictionary<string, string> TextesFr = new()
    {
        { "RichTextBox_Toolbar_Font", "Police" },
        { "RichTextBox_Toolbar_Size", "Taille" },
        { "RichTextBox_Toolbar_Bold", "Gras" },
        { "RichTextBox_Toolbar_Italic", "Italique" },
        { "RichTextBox_Toolbar_Underline", "Souligné" },
        { "RichTextBox_Toolbar_Strikethrough", "Barré" },
        { "RichTextBox_Toolbar_TextColor", "Couleur du texte" },
        { "RichTextBox_Toolbar_Highlight", "Surligneur" },
        { "RichTextBox_Toolbar_AlignLeft", "Aligner à gauche" },
        { "RichTextBox_Toolbar_AlignCenter", "Centrer" },
        { "RichTextBox_Toolbar_AlignRight", "Aligner à droite" },
        { "RichTextBox_Toolbar_Justify", "Justifier" },
        { "RichTextBox_Toolbar_Bullets", "Puces" },
        { "RichTextBox_Toolbar_Numbering", "Numérotation" },
        { "RichTextBox_Toolbar_Undo", "Annuler" },
        { "RichTextBox_Toolbar_Redo", "Rétablir" },
        { "RichTextBox_Toolbar_ClearFormatting", "Effacer la mise en forme" },
        { "RichTextBox_Toolbar_MoreTools", "Plus d'outils" },
        { "RichTextBox_Toolbar_Search", "Rechercher" },
        { "RichTextBox_Toolbar_Markdown", "Source ⇄ Aperçu" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Basculer entre la source et l'aperçu" },
        { "RichTextBox_Search_Title", "Rechercher dans le texte" },
        { "RichTextBox_Search_Next", "Suivant" },
        { "RichTextBox_Search_Previous", "Précédent" },
        { "RichTextBox_Search_NotFound", "Introuvable" },
        { "RichTextBox_StatusBar", "{0} mots · {1} caractères" },
        { "RichTextBox_BlockEdit_Tooltip", "Source Markdown — Échap annule, Ctrl+Entrée confirme" },
    };

    private static readonly Dictionary<string, string> TextesEn = new()
    {
        { "RichTextBox_Toolbar_Font", "Font" },
        { "RichTextBox_Toolbar_Size", "Size" },
        { "RichTextBox_Toolbar_Bold", "Bold" },
        { "RichTextBox_Toolbar_Italic", "Italic" },
        { "RichTextBox_Toolbar_Underline", "Underline" },
        { "RichTextBox_Toolbar_Strikethrough", "Strikethrough" },
        { "RichTextBox_Toolbar_TextColor", "Text color" },
        { "RichTextBox_Toolbar_Highlight", "Highlight" },
        { "RichTextBox_Toolbar_AlignLeft", "Align left" },
        { "RichTextBox_Toolbar_AlignCenter", "Align center" },
        { "RichTextBox_Toolbar_AlignRight", "Align right" },
        { "RichTextBox_Toolbar_Justify", "Justify" },
        { "RichTextBox_Toolbar_Bullets", "Bullets" },
        { "RichTextBox_Toolbar_Numbering", "Numbering" },
        { "RichTextBox_Toolbar_Undo", "Undo" },
        { "RichTextBox_Toolbar_Redo", "Redo" },
        { "RichTextBox_Toolbar_ClearFormatting", "Clear formatting" },
        { "RichTextBox_Toolbar_MoreTools", "More tools" },
        { "RichTextBox_Toolbar_Search", "Search" },
        { "RichTextBox_Toolbar_Markdown", "Source ⇄ Preview" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Switch between source and preview" },
        { "RichTextBox_Search_Title", "Search in the text" },
        { "RichTextBox_Search_Next", "Next" },
        { "RichTextBox_Search_Previous", "Previous" },
        { "RichTextBox_Search_NotFound", "Not found" },
        { "RichTextBox_StatusBar", "{0} words · {1} characters" },
        { "RichTextBox_BlockEdit_Tooltip", "Markdown source — Esc cancels, Ctrl+Enter confirms" },
    };

    private static readonly Dictionary<string, string> TextesDe = new()
    {
        { "RichTextBox_Toolbar_Font", "Schriftart" },
        { "RichTextBox_Toolbar_Size", "Größe" },
        { "RichTextBox_Toolbar_Bold", "Fett" },
        { "RichTextBox_Toolbar_Italic", "Kursiv" },
        { "RichTextBox_Toolbar_Underline", "Unterstrichen" },
        { "RichTextBox_Toolbar_Strikethrough", "Durchgestrichen" },
        { "RichTextBox_Toolbar_TextColor", "Textfarbe" },
        { "RichTextBox_Toolbar_Highlight", "Hervorheben" },
        { "RichTextBox_Toolbar_AlignLeft", "Linksbündig" },
        { "RichTextBox_Toolbar_AlignCenter", "Zentriert" },
        { "RichTextBox_Toolbar_AlignRight", "Rechtsbündig" },
        { "RichTextBox_Toolbar_Justify", "Blocksatz" },
        { "RichTextBox_Toolbar_Bullets", "Aufzählungszeichen" },
        { "RichTextBox_Toolbar_Numbering", "Nummerierung" },
        { "RichTextBox_Toolbar_Undo", "Rückgängig" },
        { "RichTextBox_Toolbar_Redo", "Wiederholen" },
        { "RichTextBox_Toolbar_ClearFormatting", "Formatierung löschen" },
        { "RichTextBox_Toolbar_MoreTools", "Weitere Werkzeuge" },
        { "RichTextBox_Toolbar_Search", "Suchen" },
        { "RichTextBox_Toolbar_Markdown", "Quelle ⇄ Vorschau" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Zwischen Quelle und Vorschau wechseln" },
        { "RichTextBox_Search_Title", "Im Text suchen" },
        { "RichTextBox_Search_Next", "Weiter" },
        { "RichTextBox_Search_Previous", "Zurück" },
        { "RichTextBox_Search_NotFound", "Nicht gefunden" },
        { "RichTextBox_StatusBar", "{0} Wörter · {1} Zeichen" },
        { "RichTextBox_BlockEdit_Tooltip", "Markdown-Quelle — Esc bricht ab, Strg+Eingabe bestätigt" },
    };

    private static readonly Dictionary<string, string> TextesEs = new()
    {
        { "RichTextBox_Toolbar_Font", "Fuente" },
        { "RichTextBox_Toolbar_Size", "Tamaño" },
        { "RichTextBox_Toolbar_Bold", "Negrita" },
        { "RichTextBox_Toolbar_Italic", "Cursiva" },
        { "RichTextBox_Toolbar_Underline", "Subrayado" },
        { "RichTextBox_Toolbar_Strikethrough", "Tachado" },
        { "RichTextBox_Toolbar_TextColor", "Color del texto" },
        { "RichTextBox_Toolbar_Highlight", "Resaltar" },
        { "RichTextBox_Toolbar_AlignLeft", "Alinear a la izquierda" },
        { "RichTextBox_Toolbar_AlignCenter", "Centrar" },
        { "RichTextBox_Toolbar_AlignRight", "Alinear a la derecha" },
        { "RichTextBox_Toolbar_Justify", "Justificar" },
        { "RichTextBox_Toolbar_Bullets", "Viñetas" },
        { "RichTextBox_Toolbar_Numbering", "Numeración" },
        { "RichTextBox_Toolbar_Undo", "Deshacer" },
        { "RichTextBox_Toolbar_Redo", "Rehacer" },
        { "RichTextBox_Toolbar_ClearFormatting", "Borrar formato" },
        { "RichTextBox_Toolbar_MoreTools", "Más herramientas" },
        { "RichTextBox_Toolbar_Search", "Buscar" },
        { "RichTextBox_Toolbar_Markdown", "Fuente ⇄ Vista previa" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Cambiar entre fuente y vista previa" },
        { "RichTextBox_Search_Title", "Buscar en el texto" },
        { "RichTextBox_Search_Next", "Siguiente" },
        { "RichTextBox_Search_Previous", "Anterior" },
        { "RichTextBox_Search_NotFound", "No encontrado" },
        { "RichTextBox_StatusBar", "{0} palabras · {1} caracteres" },
        { "RichTextBox_BlockEdit_Tooltip", "Fuente Markdown — Esc cancela, Ctrl+Enter confirma" },
    };

    // Texte d'interface dans la langue effective : table
    // embarquée choisie par LanguageResolver (UiLanguage, sinon
    // Language héritée ; hors fr/de/es -> anglais), sinon le
    // repli anglais du site d'appel si la clé est absente.
    private string TexteLangue(string cle, string repliAnglais)
    {
        Dictionary<string, string> table =
            LanguageResolver.ResolveTableKey(UiLanguage, Language.IetfLanguageTag) switch
            {
                "fr" => TextesFr,
                "de" => TextesDe,
                "es" => TextesEs,
                _ => TextesEn,
            };
        return table.TryGetValue(cle, out string? valeur) ? valeur : repliAnglais;
    }

    // Rafraîchit tout ce qui dépend de la langue : infobulles,
    // barre de statut, correcteur. Appelé au changement de
    // UiLanguage, au changement de la Language héritée et au
    // Loaded. Chaque méthode appelée garde ses champs null.
    private void RefreshLangueUi()
    {
        _formatStatutCache = null; // la langue a pu changer (v58)
        RefreshTextesBarreOutils();
        RefreshStatusBar();
        RefreshLangueCorrecteur();
    }

    // (Ré)applique les textes de la barre dans la langue active :
    // infobulles des boutons et des combos, libellé de la bascule,
    // titres de la popup de recherche. Appelé à la création de la
    // barre et à chaque changement de langue (RefreshLangueUi).
    private void RefreshTextesBarreOutils()
    {
        if (_comboPolice != null) _comboPolice.ToolTip = TexteLangue("RichTextBox_Toolbar_Font", "Font");
        if (_comboTaille != null) _comboTaille.ToolTip = TexteLangue("RichTextBox_Toolbar_Size", "Size");
        if (_btnGras != null) _btnGras.ToolTip = TexteLangue("RichTextBox_Toolbar_Bold", "Bold");
        if (_btnItalique != null) _btnItalique.ToolTip = TexteLangue("RichTextBox_Toolbar_Italic", "Italic");
        if (_btnSouligne != null) _btnSouligne.ToolTip = TexteLangue("RichTextBox_Toolbar_Underline", "Underline");
        if (_btnBarre != null) _btnBarre.ToolTip = TexteLangue("RichTextBox_Toolbar_Strikethrough", "Strikethrough");
        if (_btnCouleurTexte != null) _btnCouleurTexte.ToolTip = TexteLangue("RichTextBox_Toolbar_TextColor", "Text color");
        if (_btnSurligneur != null) _btnSurligneur.ToolTip = TexteLangue("RichTextBox_Toolbar_Highlight", "Highlight");
        if (_btnAlignGauche != null) _btnAlignGauche.ToolTip = TexteLangue("RichTextBox_Toolbar_AlignLeft", "Align left");
        if (_btnAlignCentre != null) _btnAlignCentre.ToolTip = TexteLangue("RichTextBox_Toolbar_AlignCenter", "Align center");
        if (_btnAlignDroite != null) _btnAlignDroite.ToolTip = TexteLangue("RichTextBox_Toolbar_AlignRight", "Align right");
        if (_btnAlignJustifie != null) _btnAlignJustifie.ToolTip = TexteLangue("RichTextBox_Toolbar_Justify", "Justify");
        if (_btnPuces != null) _btnPuces.ToolTip = TexteLangue("RichTextBox_Toolbar_Bullets", "Bullets");
        if (_btnNumeros != null) _btnNumeros.ToolTip = TexteLangue("RichTextBox_Toolbar_Numbering", "Numbering");
        if (_btnAnnuler != null) _btnAnnuler.ToolTip = TexteLangue("RichTextBox_Toolbar_Undo", "Undo");
        if (_btnRetablir != null) _btnRetablir.ToolTip = TexteLangue("RichTextBox_Toolbar_Redo", "Redo");
        if (_btnEffacer != null) _btnEffacer.ToolTip = TexteLangue("RichTextBox_Toolbar_ClearFormatting", "Clear formatting");
        if (_btnRecherche != null) _btnRecherche.ToolTip = TexteLangue("RichTextBox_Toolbar_Search", "Search");
        if (_btnBasculeApercu != null) _btnBasculeApercu.ToolTip = TexteLangue("RichTextBox_Toolbar_MarkdownTooltip", "Switch between source and preview");
        if (_texteBasculeApercu != null) _texteBasculeApercu.Text = TexteLangue("RichTextBox_Toolbar_Markdown", "Source ⇄ Preview");
        if (_hamburgerBtn != null) _hamburgerBtn.ToolTip = TexteLangue("RichTextBox_Toolbar_MoreTools", "More tools");
        if (_texteTitreRecherche != null) _texteTitreRecherche.Text = TexteLangue("RichTextBox_Search_Title", "Search in the text");
        if (_btnRechercheSuivant != null) _btnRechercheSuivant.Content = TexteLangue("RichTextBox_Search_Next", "Next");
        if (_btnRecherchePrecedent != null) _btnRecherchePrecedent.Content = TexteLangue("RichTextBox_Search_Previous", "Previous");
    }

    /// <summary>
    /// En aperçu Markdown (v53, P8), les boutons de mise en forme
    /// sont désactivés — sauf la bascule Source ⇄ Aperçu, qui doit
    /// rester cliquable pour revenir à l'édition (l'ancien trigger
    /// désactivait toute la barre, bascule comprise), et le bouton
    /// de recherche (v58 : la recherche agit sur le texte rendu).
    /// La bascule n'est visible qu'en mode Markdown (v58, demande
    /// Samuel) : cachée tant que l'aperçu n'a jamais été activé,
    /// visible et épinglée ensuite (vue Source comprise, pour
    /// pouvoir retourner à l'aperçu).
    /// </summary>
    private void RefreshEtatModeAffichage()
    {
        if (!_barreCreee) return;
        if (MarkdownPreview) _basculeMarkdownVisible = true;
        bool basculeVisibleAvant = _btnBasculeApercu?.Visibility == Visibility.Visible;
        if (_btnBasculeApercu != null)
        {
            _btnBasculeApercu.Visibility = _basculeMarkdownVisible
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
        foreach (FrameworkElement item in _barreItems)
        {
            bool actif = item == _btnBasculeApercu
                || item == _btnRecherche
                || !MarkdownPreview;
            if (item.IsEnabled != actif) item.IsEnabled = actif;
        }
        if (_hamburgerBtn != null) _hamburgerBtn.IsEnabled = true;
        // La bascule vient d'apparaître (première activation de
        // l'aperçu) : la remesurer épinglée dans la barre.
        if (!basculeVisibleAvant && _basculeMarkdownVisible) RefreshDebordement();
    }

    /// <summary>
    /// Barre de statut (v53, P12) : visibilité (ShowStatusBar) et
    /// texte des compteurs dans la langue effective (UiLanguage ou Language héritée).
    /// </summary>
    private void RefreshStatusBar()
    {
        // Visibilite : le trigger du template sur ShowStatusBar
        // (voir BuildTemplate) — elle ne depend que de
        // ShowStatusBar, jamais de ShowToolbar ni de
        // MarkdownPreview : barre d'outils et compteurs restent
        // visibles ensemble, dans tous les modes (v54, lot J).
        // Ici on ne pose que le texte.
        if (_statusText == null) return;
        // Format mis en cache (v58) : RefreshStatusBar part à
        // chaque frappe, la résolution de langue ne se refait
        // qu'au changement de langue (RefreshLangueUi).
        string format = _formatStatutCache ??=
            TexteLangue("RichTextBox_StatusBar", "{0} words · {1} characters");
        try
        {
            _statusText.Text = string.Format(CultureInfo.CurrentCulture, format, WordCount, CharacterCount);
        }
        catch (FormatException)
        {
            // Format cassé (accolade orpheline...) : repli anglais,
            // jamais de plantage pour un compteur.
            _statusText.Text = string.Format(CultureInfo.CurrentCulture,
                "{0} words · {1} characters", WordCount, CharacterCount);
        }
    }

    /// <summary>
    /// Repose la langue du correcteur sur la langue effective
    /// (v55) et force le rechargement du dictionnaire.
    /// </summary>
    private void RefreshLangueCorrecteur()
    {
        XmlLanguage langue = LangueCorrecteur();
        if (_innerBox != null) _innerBox.Language = langue;
        if (_previewBox != null) _previewBox.Language = langue;
        if (_innerBox != null && SpellCheckEnabled)
        {
            // Le dictionnaire se choisit à l'activation : on
            // réactive pour qu'il recharge dans la nouvelle langue.
            SpellCheck.SetIsEnabled(_innerBox, false);
            SpellCheck.SetIsEnabled(_innerBox, true);
        }
    }

    /// <summary>
    /// Langue du correcteur : culture canonique de la langue
    /// effective pour les 4 langues du correcteur WPF (fr-FR /
    /// en-US / de-DE / es-ES). Hors des 4, une UiLanguage posée
    /// gagne (v57, C12) : UiLanguage="it-IT" donne un correcteur
    /// italien même si la Language héritée est fr-FR — avant, la
    /// branche « hors des 4 » du résolveur retournait l'héritée
    /// en ignorant UiLanguage. Sans UiLanguage, l'héritée est
    /// gardée telle quelle (pas de forçage en anglais : un
    /// correcteur italien hérité reste italien). Une étiquette
    /// UiLanguage illisible retombe sur l'héritée, jamais de
    /// plantage. Les textes, eux, restent en anglais hors des
    /// 4 langues (règle v55). Résolution partagée :
    /// LanguageResolver (Common.cs, v56) pour les 4 langues.
    /// </summary>
    private XmlLanguage LangueCorrecteur()
    {
        string ui = (UiLanguage ?? string.Empty).Trim();
        string primaire = LanguageResolver.PrimarySubtag(
            LanguageResolver.EffectiveTag(UiLanguage, Language.IetfLanguageTag));
        if (ui.Length == 0 || primaire is "fr" or "de" or "es" or "en")
            return LanguageResolver.SpellCheckLanguage(UiLanguage, Language);
        try
        {
            return XmlLanguage.GetLanguage(ui);
        }
        catch (ArgumentException)
        {
            return Language;
        }
    }

    /// <summary>
    /// Molette sur l'éditeur ou l'aperçu (v53, C3) : elle fait
    /// défiler le texte, pas la page derrière — le contrôle se
    /// suffit à lui-même, sans code dans la fenêtre hôte (A1). Quand
    /// l'éditeur est déjà en haut / en bas, la molette est relayée
    /// à la page (un seul défilement, jamais les deux — v54, lot J).
    /// Même motif que ComboBoxCustom (v38).
    /// </summary>
    private void Editeur_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not Controls.RichTextBox boite) return;
        ScrollViewer? scroll;
        if (boite == _innerBox)
        {
            scroll = ObtenirScrollViewerInterne(boite, ref _scrollEditeur);
        }
        else if (boite == _previewBox)
        {
            scroll = ObtenirScrollViewerInterne(boite, ref _scrollApercu);
        }
        else return;
        // Template interne pas encore applique (aucun ScrollViewer
        // dans l'arbre) : on laisse la molette suivre son chemin
        // normal, aucun plantage.
        if (scroll == null) return;
        // Molette sur le champ d'edition d'un bloc (v54) : le
        // tunnel passe par previewBox avant d'atteindre le TextBox
        // du bloc, donc c'est l'apercu qui defile (et e.Handled
        // empeche le ScrollViewer interne du TextBox de defiler
        // aussi). Aux bouts, on relaie a la page (voir ci-dessous).
        if (!DefilerMolette(scroll, e)) RelayerMoletteAuParent(e);
    }

    // ScrollViewer interne trouve paresseusement, revalide a
    // chaque usage : si le template du RichTextBox interne a ete
    // reapplique (theme/style), l'ancien ScrollViewer n'est plus
    // dans l'arbre de boite — defiler dedans ne ferait rien en
    // avalant la molette. On le re-cherche (v54, lot J).
    private static ScrollViewer? ObtenirScrollViewerInterne(
        Controls.RichTextBox boite, ref ScrollViewer? cache)
    {
        if (cache != null && !EstDescendantDe(cache, boite)) cache = null;
        return cache ??= TrouverScrollViewerInterne(boite);
    }

    // Editeur deja en haut / en bas (ou texte trop court pour
    // defiler) : le ScrollViewer interne de WPF avalerait quand
    // meme la molette (il marque l'evenement traite meme sans
    // bouger), la page derriere ne defilerait jamais quand le
    // curseur est sur le controle. On relaie un nouvel evenement
    // MouseWheel depuis le controle : il remonte aux ancetres (le
    // ScrollViewer de la page) sans repasser par l'editeur — un
    // seul defilement, pas de double. Pas de boucle : le nouvel
    // evenement est un MouseWheel (bulle), pas un
    // PreviewMouseWheel, notre handler ne se redeclenche pas.
    private void RelayerMoletteAuParent(MouseWheelEventArgs e)
    {
        if (e.Delta == 0) return;
        var relaye = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = Mouse.MouseWheelEvent,
            Source = this
        };
        RaiseEvent(relaye);
        e.Handled = true;
    }

    private void Editeur_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Clic dans le texte : on referme les popups de couleur
        // (StaysOpen=true depuis la v53, P10).
        FermerPopupsCouleur();
    }

    // Fait défiler le ScrollViewer interne de 3 lignes par cran de
    // molette (le pas standard de WPF, WheelScrollLines), sans
    // dépasser les bouts. Vrai (et e.Handled = true) quand on a
    // défilé ; faux quand on est déjà au bout dans le sens de la
    // molette — l'appelant décide alors du relais au parent.
    // Garde v57 (W2) : la boucle s'arrête dès que l'offset ne
    // bouge plus (même arrêt que WheelScrollHelper.ScrollInnerList,
    // RA5.8) — un Delta énorme ne lance plus des centaines de
    // milliers de LineDown() à vide.
    private static bool DefilerMolette(ScrollViewer scroll, MouseWheelEventArgs e)
    {
        if (e.Delta == 0) return false;
        if (e.Delta > 0 && scroll.VerticalOffset <= 0) return false;
        if (e.Delta < 0 && scroll.VerticalOffset >= scroll.ScrollableHeight) return false;
        int lignes = LignesPourMolette(e.Delta, SystemParameters.WheelScrollLines);
        double offsetInitial = scroll.VerticalOffset;
        for (int i = 0; i < lignes; i++)
        {
            double avant = scroll.VerticalOffset;
            if (e.Delta > 0) scroll.LineUp();
            else scroll.LineDown();
            // Bout atteint : l'offset ne bouge plus, on arrête au
            // lieu d'itérer à vide jusqu'à lignes (v57, W2).
            // VerticalOffset est à jour dès LineUp/LineDown
            // retourne (défilement physique et logique).
            if (scroll.VerticalOffset == avant) break;
        }
        // Rien n'a bougé : faux, l'appelant relaie au parent
        // (même règle que ScrollInnerList : Handled seulement si
        // le défilement a vraiment bougé).
        if (scroll.VerticalOffset == offsetInitial) return false;
        e.Handled = true;
        return true;
    }

    // Lignes a defiler pour un Delta de molette : un cran = 120,
    // molette haute resolution = un cran minimum, WheelScrollLines
    // <= 0 (reglage Windows « une page a la fois », -1) = 3 lignes.
    private static int LignesPourMolette(int delta, int lignesParCran)
    {
        int abs = delta == int.MinValue ? int.MaxValue : Math.Abs(delta);
        int crans = abs / 120;
        if (crans == 0) crans = 1;
        int lignes = crans * lignesParCran;
        return lignes <= 0 ? 3 : lignes;
    }

    // Cherche le ScrollViewer interne dans l'arbre visuel (il n'a pas
    // de nom : on descend depuis la racine). Même helper que dans
    // ComboBoxCustom / ListBoxCustom. Gardes Visual / Visual3D : un
    // FlowDocument (ni l'un ni l'autre) ferait planter
    // VisualTreeHelper.GetChildrenCount (v53, C3).
    private static ScrollViewer? TrouverScrollViewerInterne(DependencyObject? racine)
    {
        if (racine is not Visual && racine is not Media.Media3D.Visual3D) return null;
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is ScrollViewer scroll) return scroll;
            if (enfant is Visual || enfant is Media.Media3D.Visual3D)
            {
                ScrollViewer? trouve = TrouverScrollViewerInterne(enfant);
                if (trouve != null) return trouve;
            }
        }
        return null;
    }

    /// <summary>
    /// Une liste déroulante police/taille vient de s'ouvrir (v53,
    /// P10) : on referme le menu hamburger (sa Popup StaysOpen=false
    /// capte la souris et avalerait clics et molette dans la liste)
    /// et on branche la molette sur le ScrollViewer de la liste.
    /// </summary>
    private void Combo_DropDownOpened(object? sender, EventArgs e)
    {
        FermerPopupDebordement();
        if (sender is Controls.ComboBox combo) AttacherMoletteListeDeroulante(combo);
    }

    private void AttacherMoletteListeDeroulante(Controls.ComboBox combo)
    {
        // La liste est dans la Popup PART_Popup du template : on
        // cherche son ScrollViewer (pas de nom, on descend depuis
        // l'enfant de la Popup) et on branche la molette, une seule
        // fois par ScrollViewer (même motif que ComboBoxCustom, v38).
        if (combo.Template?.FindName("PART_Popup", combo) is not Controls.Primitives.Popup popup) return;
        ScrollViewer? scroll = TrouverScrollViewerInterne(popup.Child);
        if (scroll == null || !_moletteListesAttachee.Add(scroll)) return;
        scroll.PreviewMouseWheel += ListeDeroulante_PreviewMouseWheel;
    }

    private void ListeDeroulante_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Liste deroulante ouverte : pas de relais a la page (la
        // Popup est ouverte, la page derriere ne doit pas defiler).
        // Aux bouts, le ScrollViewer de la liste avale la molette,
        // c'est le comportement voulu ici.
        if (sender is ScrollViewer scroll) DefilerMolette(scroll, e);
    }

    /// <summary>
    /// Style des listes déroulantes police/taille (v53, P32) : fond
    /// et texte via les pinceaux système de la liste (la Popup du
    /// template les lit en DynamicResource), bordure posée sur la
    /// combo (elle sert aussi au champ fermé — voir le doc de la DP).
    /// </summary>
    private void AppliquerStyleListesDeroulantes()
    {
        foreach (Controls.ComboBox? combo in new[] { _comboPolice, _comboTaille })
        {
            if (combo == null) continue;
            if (ToolbarDropDownBackground != null)
                combo.Resources[SystemColors.WindowBrushKey] = ToolbarDropDownBackground;
            else
                combo.Resources.Remove(SystemColors.WindowBrushKey);
            if (ToolbarDropDownForeground != null)
                combo.Resources[SystemColors.WindowTextBrushKey] = ToolbarDropDownForeground;
            else
                combo.Resources.Remove(SystemColors.WindowTextBrushKey);
            if (ToolbarDropDownBorderBrush != null)
                combo.BorderBrush = ToolbarDropDownBorderBrush;
            else
                combo.ClearValue(Control.BorderBrushProperty);
        }
    }

    private void FermerPopupsCouleur()
    {
        if (_popupCouleurTexte != null) _popupCouleurTexte.IsOpen = false;
        if (_popupSurligneur != null) _popupSurligneur.IsOpen = false;
    }

    private void FermerPopupDebordement()
    {
        if (_overflowPopup != null) _overflowPopup.IsOpen = false;
    }

    // Mini boîte de dialogue de recherche (v53, P9) : un champ, deux
    // boutons Suivant / Précédent (FindNext / FindPrevious) et un
    // message « Introuvable » quand il n'y a pas de match. La
    // recherche est en direct : chaque frappe sélectionne la première
    // occurrence (sans prendre le focus, on tape dans la popup).
    private void CreerPopupRecherche()
    {
        _texteTitreRecherche = new TextBlock
        {
            Text = TexteLangue("RichTextBox_Search_Title", "Search in the text"),
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 6)
        };
        _champRecherche = new Controls.TextBox
        {
            Width = 230,
            Margin = new Thickness(0, 0, 0, 6)
        };
        _champRecherche.TextChanged += Recherche_TextChanged;
        _champRecherche.KeyDown += Recherche_KeyDown;

        _btnRechercheSuivant = new Controls.Button
        {
            Content = TexteLangue("RichTextBox_Search_Next", "Next"),
            Width = 105,
            Height = 28,
            Margin = new Thickness(0, 0, 6, 0)
        };
        _btnRechercheSuivant.Click += (s, e) =>
            MettreAJourResultatRecherche(FindNextCore(focus: false));

        _btnRecherchePrecedent = new Controls.Button
        {
            Content = TexteLangue("RichTextBox_Search_Previous", "Previous"),
            Width = 105,
            Height = 28
        };
        _btnRecherchePrecedent.Click += (s, e) =>
            MettreAJourResultatRecherche(FindPreviousCore(focus: false));

        _texteResultatRecherche = new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            Foreground = PinceauHelper.Gele(Media.Colors.Red)
        };

        var rangee = new StackPanel { Orientation = Orientation.Horizontal };
        rangee.Children.Add(_btnRechercheSuivant);
        rangee.Children.Add(_btnRecherchePrecedent);

        var panneau = new StackPanel();
        panneau.Children.Add(_texteTitreRecherche);
        panneau.Children.Add(_champRecherche);
        panneau.Children.Add(rangee);
        panneau.Children.Add(_texteResultatRecherche);

        var cadre = new Border
        {
            Background = Media.Brushes.White,
            BorderBrush = PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8),
            Child = panneau
        };

        _popupRecherche = new Controls.Primitives.Popup
        {
            PlacementTarget = _btnRecherche,
            Placement = PlacementMode.Bottom,
            StaysOpen = false,
            AllowsTransparency = true,
            Child = cadre
        };
    }

    private void BasculerPopupRecherche()
    {
        if (_popupRecherche == null) return;
        if (!_popupRecherche.IsOpen)
        {
            // Le menu hamburger (StaysOpen=false) capte la souris :
            // on le referme avant d'ouvrir la popup (v53, P10).
            FermerPopupDebordement();
            FermerPopupsCouleur();
            if (_champRecherche != null)
            {
                _champRecherche.Text = SearchText ?? string.Empty;
            }
            // Ancrage reposé à chaque ouverture (v58) : le bouton
            // de recherche déborde dans le hamburger aux largeurs
            // courantes (400 px) ; ancrée sur le bouton invisible
            // d'une popup fermée, la recherche ne s'ouvrait pas
            // (« le bouton rechercher ne fait rien », v57). Voir
            // CiblePopup.
            _popupRecherche.PlacementTarget = CiblePopup(_btnRecherche);
            _popupRecherche.IsOpen = true;
            if (_champRecherche != null)
            {
                // Focus différé (v58) : la fenêtre de la popup doit
                // exister avant de recevoir le focus clavier.
                Controls.TextBox champ = _champRecherche;
                Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
                {
                    if (_popupRecherche?.IsOpen == true)
                    {
                        champ.Focus();
                        champ.SelectAll();
                    }
                });
            }
        }
        else
        {
            _popupRecherche.IsOpen = false;
        }
    }

    private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_champRecherche == null) return;
        // SetCurrentValue (v56) : la frappe dans le champ de
        // recherche recopie SearchText sans détruire un Binding
        // posé dessus par l'app (le setter CLR ferait un SetValue).
        SetCurrentValue(SearchTextProperty, _champRecherche.Text ?? string.Empty);
        if (string.IsNullOrEmpty(SearchText))
        {
            if (_texteResultatRecherche != null) _texteResultatRecherche.Text = string.Empty;
            return;
        }
        MettreAJourResultatRecherche(FindNextCore(focus: false));
    }

    private void Recherche_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            bool trouve = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift
                ? FindPreviousCore(focus: false)
                : FindNextCore(focus: false);
            MettreAJourResultatRecherche(trouve);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (_popupRecherche != null) _popupRecherche.IsOpen = false;
            e.Handled = true;
        }
    }

    private void MettreAJourResultatRecherche(bool trouve)
    {
        if (_texteResultatRecherche == null) return;
        _texteResultatRecherche.Text = trouve
            ? string.Empty
            : TexteLangue("RichTextBox_Search_NotFound", "Not found");
    }

    // Loupe (recherche) : cercle + manche, comme les autres icônes.
    private static UIElement CreerIconeLoupe()
    {
        var toile = new Canvas { Width = 16, Height = 16 };
        var cercle = new Ellipse { Width = 10, Height = 10, StrokeThickness = 1.8 };
        Canvas.SetLeft(cercle, 1);
        Canvas.SetTop(cercle, 1);
        cercle.SetBinding(Shape.StrokeProperty, LierForegroundBouton());
        var manche = new Line { X1 = 8.5, Y1 = 8.5, X2 = 14, Y2 = 14, StrokeThickness = 1.8 };
        manche.SetBinding(Shape.StrokeProperty, LierForegroundBouton());
        toile.Children.Add(cercle);
        toile.Children.Add(manche);
        return toile;
    }

    // À la fermeture finale des popups de couleur (v58, avant :
    // après chaque application), on réduit la sélection à son
    // extrémité : tant que le texte est sélectionné, WPF le rend en
    // bleu (couleur de sélection) et la couleur appliquée est
    // masquée — l'utilisateur croit que ça n'a pas marché (v53,
    // P10). Pendant le choix, la sélection reste entière pour que
    // curseurs et pastilles recolorient le même texte.
    private void ReduireSelectionPourVoirResultat()
    {
        if (_innerBox == null) return;
        TextPointer fin = _innerBox.Selection.End;
        _innerBox.Selection.Select(fin, fin);
    }

    #endregion

    #region Débordement (hamburger)

    // Mesure la barre et déplace les boutons qui dépassent dans la
    // Popup du hamburger (mêmes instances, ordre gardé ; les
    // séparateurs sont masqués dans le menu). Appelé sur SizeChanged
    // de la barre et après le premier layout.
    // Bascule Source/Aperçu (v58) : hors mode Markdown, elle est
    // exclue (cachée, ni barre ni menu) ; en mode Markdown, elle
    // est épinglée — sa largeur est réservée avant de remplir la
    // barre avec les autres éléments, donc elle reste visible en
    // fin de barre même à 400 px (avant, dernière de la barre,
    // elle partait la première dans le hamburger).
    private void RefreshDebordement()
    {
        if (_toolbarPanel == null || _overflowPanel == null
            || _hamburgerBtn == null || _toolbarBorder == null) return;
        if (!_barreCreee) return;

        bool basculeEpinglee = _basculeMarkdownVisible && _btnBasculeApercu != null;

        // Tout remettre dans la barre, on remesure depuis zéro
        // (sauf la bascule hors mode Markdown : cachée, exclue).
        _toolbarPanel.Children.Clear();
        _overflowPanel.Children.Clear();
        foreach (FrameworkElement item in _barreItems)
        {
            item.HorizontalAlignment = HorizontalAlignment.Left;
            if (item == _btnBasculeApercu && !basculeEpinglee)
            {
                item.Visibility = Visibility.Collapsed;
                continue;
            }
            item.Visibility = Visibility.Visible;
            _toolbarPanel.Children.Add(item);
        }

        // Largeur dispo = largeur de la barre moins la place réservée
        // au hamburger (28 + marges) : on la réserve toujours, pour
        // que la mesure soit stable (sinon l'apparition du hamburger
        // réduit la place et fait déborder un élément de plus).
        double dispo = _toolbarBorder.ActualWidth - 44;
        if (dispo < 40) dispo = 40;

        // Réserve de la bascule épinglée : les autres éléments se
        // partagent le reste, la bascule garde sa place en fin de
        // barre (ordre visuel inchangé).
        double reserveBascule = 0;
        if (basculeEpinglee)
        {
            _btnBasculeApercu!.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            reserveBascule = _btnBasculeApercu.DesiredSize.Width
                + _btnBasculeApercu.Margin.Left + _btnBasculeApercu.Margin.Right;
        }
        double dispoAutres = dispo - reserveBascule;
        if (dispoAutres < 0) dispoAutres = 0;

        double cumule = 0;
        bool deborde = false;
        foreach (FrameworkElement item in _barreItems)
        {
            if (item == _btnBasculeApercu) continue; // épinglée ou exclue, déjà placée
            item.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double largeur = item.DesiredSize.Width + item.Margin.Left + item.Margin.Right;
            if (!deborde && cumule + largeur <= dispoAutres)
            {
                cumule += largeur;
            }
            else
            {
                deborde = true;
                _toolbarPanel.Children.Remove(item);
                if (_separateurs.Contains(item))
                {
                    item.Visibility = Visibility.Collapsed;
                }
                else
                {
                    item.HorizontalAlignment = HorizontalAlignment.Stretch;
                }
                _overflowPanel.Children.Add(item);
            }
        }
        _hamburgerBtn.Visibility = _overflowPanel.Children.Count > 0
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    #endregion

    #endregion
}

/// <summary>
/// Rendu Markdown (sous-ensemble, style Obsidian) : titres #/##/###,
/// gras **x**, italique *x*, code `x` et blocs ``` ```, listes - / 1.,
/// citations &gt;, liens [texte](url), règles ---. Les marqueurs sans
/// fermeture restent du texte brut (jamais de plantage, jamais de texte
/// mangé). Pas d'imbrication gras+italique, pas d'échappements : ce
/// n'est pas un parseur Markdown complet, c'est le sous-ensemble utile
/// pour une lecture rapide. Parse le texte source et renvoie un
/// FlowDocument prêt à afficher dans l'aperçu.
/// </summary>
internal static class MarkdownHelper
{
    public static FlowDocument Parse(string markdown)
    {
        return ParseAvecCorrespondance(markdown, out _);
    }

    /// <summary>
    /// Comme Parse, mais renvoie aussi, pour chaque bloc rendu, ses
    /// bornes dans la source (début, longueur, texte source) : c'est
    /// la correspondance qui permet d'éditer un bloc de l'aperçu en
    /// révélant sa source (v54). Le rendu est identique à Parse.
    /// </summary>
    public static FlowDocument ParseAvecCorrespondance(string markdown, out List<BlocSource> blocs)
    {
        var doc = new FlowDocument();
        blocs = new List<BlocSource>();
        if (string.IsNullOrEmpty(markdown)) return doc;
        foreach (SegmentMarkdown segment in Segmenter(markdown))
        {
            Block bloc = segment.Genre switch
            {
                GenreBlocMarkdown.Titre => CreerTitre(segment.NiveauTitre, segment.Texte),
                GenreBlocMarkdown.Citation => CreerCitation(segment.Texte),
                GenreBlocMarkdown.Regle => CreerRegle(),
                GenreBlocMarkdown.BlocCode => CreerBlocCode(segment.Lignes),
                GenreBlocMarkdown.Liste => CreerListe(segment),
                _ => CreerParagraphe(segment.Texte)
            };
            doc.Blocks.Add(bloc);
            blocs.Add(new BlocSource(
                bloc,
                segment.Debut,
                segment.Longueur,
                markdown.Substring(segment.Debut, segment.Longueur)));
        }
        return doc;
    }

    /// <summary>Un bloc rendu et sa source : bornes dans le texte source d'origine.</summary>
    internal sealed class BlocSource
    {
        public BlocSource(Block bloc, int debut, int longueur, string source)
        {
            Bloc = bloc;
            Debut = debut;
            Longueur = longueur;
            Source = source;
        }

        public Block Bloc { get; }
        public int Debut { get; }
        public int Longueur { get; }
        public string Source { get; }
    }

    private static List CreerListe(SegmentMarkdown segment)
    {
        var liste = new List
        {
            MarkerStyle = segment.ListeNumerotee
                ? TextMarkerStyle.Decimal
                : TextMarkerStyle.Disc
        };
        foreach (string element in segment.Lignes)
        {
            var item = new ListItem(new Paragraph());
            AjouterInline(((Paragraph)item.Blocks.FirstBlock).Inlines, element);
            liste.ListItems.Add(item);
        }
        return liste;
    }

    // === DEBUT SEGMENTATION PURE (testable sans WPF) ===
    // Découpe la source Markdown en segments (un par bloc rendu) avec
    // leurs bornes dans la source. Aucun type WPF ici : cette partie
    // se teste en console hors Windows. La classification des lignes
    // suit exactement l'ancien Parse (même ordre de vérification,
    // mêmes Trim) pour que le rendu ne change pas.

    internal enum GenreBlocMarkdown
    {
        Paragraphe,
        Titre,
        Citation,
        Regle,
        BlocCode,
        Liste
    }

    internal sealed class SegmentMarkdown
    {
        public GenreBlocMarkdown Genre;
        public int Debut;     // offset du bloc dans la source
        public int Longueur;  // longueur de la source du bloc (sans le retour de ligne final)
        public int NiveauTitre;      // Titre seulement (1 à 3)
        public bool ListeNumerotee;  // Liste seulement
        public string Texte = string.Empty; // Paragraphe / Titre / Citation : texte à rendre
        public List<string> Lignes = new(); // BlocCode : lignes de code ; Liste : éléments
    }

    internal static List<SegmentMarkdown> Segmenter(string markdown)
    {
        var segments = new List<SegmentMarkdown>();
        if (string.IsNullOrEmpty(markdown)) return segments;

        // Lignes de la source avec leurs offsets. Le contenu d'une
        // ligne exclut son retour de ligne (\n, et le \r d'un \r\n) :
        // c'est la ligne que l'ancien Parse voyait après son
        // Replace("\r\n", "\n").Split('\n').
        var debuts = new List<int>();
        var fins = new List<int>();
        var contenus = new List<string>();
        int debutLigne = 0;
        for (int i = 0; i <= markdown.Length; i++)
        {
            if (i == markdown.Length || markdown[i] == '\n')
            {
                string contenu = markdown[debutLigne..i];
                // Le \r d'un \r\n n'est pas du contenu — ni celui
                // d'un \r final sans \n (v57, C25 : "a\r" donnait
                // une Longueur de 2, retour final inclus).
                if (contenu.EndsWith("\r", StringComparison.Ordinal))
                {
                    contenu = contenu[..^1];
                }
                debuts.Add(debutLigne);
                fins.Add(debutLigne + contenu.Length);
                contenus.Add(contenu);
                debutLigne = i + 1;
            }
        }

        var lignesParagraphe = new List<string>();
        int paragraphePremiereLigne = -1;
        int paragrapheDerniereLigne = -1;
        SegmentMarkdown? listeCourante = null;
        bool dansBlocCode = false;
        var lignesCode = new List<string>();
        int codePremiereLigne = -1;

        void ViderParagraphe()
        {
            if (lignesParagraphe.Count == 0) return;
            segments.Add(new SegmentMarkdown
            {
                Genre = GenreBlocMarkdown.Paragraphe,
                Debut = debuts[paragraphePremiereLigne],
                Longueur = fins[paragrapheDerniereLigne] - debuts[paragraphePremiereLigne],
                Texte = string.Join(" ", lignesParagraphe)
            });
            lignesParagraphe.Clear();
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
                listeCourante = new SegmentMarkdown
                {
                    Genre = GenreBlocMarkdown.Liste,
                    ListeNumerotee = numerotee,
                    Debut = debuts[ligne]
                };
                segments.Add(listeCourante);
            }
            SegmentMarkdown liste = listeCourante!;
            liste.Lignes.Add(texte);
            liste.Longueur = fins[ligne] - liste.Debut;
        }

        void FermerBlocCode(int derniereLigne)
        {
            // Longueur sans le retour de ligne final (v57, C25) :
            // un bloc ``` jamais refermé se fermait sur la ligne
            // fantôme après le dernier \n, et fins incluait ce
            // retour ("```\ncode\n" : 9 au lieu de 8). On retire
            // un terminateur final (\n, \r\n ou \r) s'il y en a
            // un ; pour un bloc refermé, fins finit sur les ```,
            // rien n'est retiré.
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
            segments.Add(new SegmentMarkdown
            {
                Genre = GenreBlocMarkdown.BlocCode,
                Debut = debuts[codePremiereLigne],
                Longueur = fin - debuts[codePremiereLigne],
                Lignes = new List<string>(lignesCode)
            });
            lignesCode.Clear();
        }

        for (int index = 0; index < contenus.Count; index++)
        {
            string ligne = contenus[index];

            // Bloc de code clôturé par ``` (littéral, pas de formatage dedans).
            if (dansBlocCode)
            {
                if (ligne.TrimStart().StartsWith("```", StringComparison.Ordinal))
                {
                    dansBlocCode = false;
                    FermerBlocCode(index);
                }
                else
                {
                    lignesCode.Add(ligne);
                }
                continue;
            }
            if (ligne.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                ViderParagraphe();
                FermerListe();
                dansBlocCode = true;
                codePremiereLigne = index;
                continue;
            }

            string coupe = ligne.TrimEnd();
            if (string.IsNullOrWhiteSpace(coupe))
            {
                ViderParagraphe();
                FermerListe();
                continue;
            }

            // Règle horizontale : ---, *** ou ___ (3 caractères ou plus, rien d'autre).
            string sansEspaces = coupe.Trim();
            if ((sansEspaces.Length >= 3 && sansEspaces.All(c => c == '-'))
                || (sansEspaces.Length >= 3 && sansEspaces.All(c => c == '*'))
                || (sansEspaces.Length >= 3 && sansEspaces.All(c => c == '_')))
            {
                ViderParagraphe();
                FermerListe();
                segments.Add(new SegmentMarkdown
                {
                    Genre = GenreBlocMarkdown.Regle,
                    Debut = debuts[index],
                    Longueur = fins[index] - debuts[index]
                });
                continue;
            }

            // Titres # / ## / ### (espace obligatoire après les #).
            int niveau = 0;
            int i = 0;
            while (i < coupe.Length && coupe[i] == '#') { niveau++; i++; }
            if (niveau >= 1 && niveau <= 3 && i < coupe.Length && coupe[i] == ' ')
            {
                ViderParagraphe();
                FermerListe();
                segments.Add(new SegmentMarkdown
                {
                    Genre = GenreBlocMarkdown.Titre,
                    NiveauTitre = niveau,
                    Debut = debuts[index],
                    Longueur = fins[index] - debuts[index],
                    Texte = coupe[(i + 1)..].Trim()
                });
                continue;
            }

            // Citation > ...
            if (coupe.StartsWith("> ", StringComparison.Ordinal) || coupe == ">")
            {
                ViderParagraphe();
                FermerListe();
                segments.Add(new SegmentMarkdown
                {
                    Genre = GenreBlocMarkdown.Citation,
                    Debut = debuts[index],
                    Longueur = fins[index] - debuts[index],
                    Texte = coupe.Length > 2 ? coupe[2..] : string.Empty
                });
                continue;
            }

            // Puces : - ou * suivis d'un espace.
            if (coupe.StartsWith("- ", StringComparison.Ordinal)
                || coupe.StartsWith("* ", StringComparison.Ordinal))
            {
                ViderParagraphe();
                AjouterElementListe(coupe[2..], false, index);
                continue;
            }

            // Numéros : 1. , 2. ... (n'importe quel nombre, comme en Markdown).
            // Chiffres ASCII seulement (v57, C24) : int.TryParse
            // acceptait signe et espaces ("-1. x", "+1. x", " 1. x"
            // lus comme des listes) et dépendait de la culture du
            // thread pour les chiffres non ASCII.
            int point = coupe.IndexOf(". ", StringComparison.Ordinal);
            if (point > 0 && EstNombreAscii(coupe[..point]))
            {
                ViderParagraphe();
                AjouterElementListe(coupe[(point + 2)..], true, index);
                continue;
            }

            // Ligne de texte : suite du paragraphe courant (les lignes
            // consécutives se collent avec un espace, comme en Markdown).
            FermerListe();
            if (lignesParagraphe.Count == 0) paragraphePremiereLigne = index;
            paragrapheDerniereLigne = index;
            lignesParagraphe.Add(coupe.Trim());
        }

        ViderParagraphe();
        if (dansBlocCode)
        {
            // Bloc ``` jamais refermé : on l'affiche quand même.
            FermerBlocCode(contenus.Count - 1);
        }
        return segments;
    }

    // Marqueur de liste numérotée : 1 à 9 chiffres ASCII (v57,
    // C24) — ni signe, ni espace, ni chiffre d'une autre culture.
    private static bool EstNombreAscii(string texte)
    {
        if (texte.Length == 0 || texte.Length > 9) return false;
        foreach (char c in texte)
        {
            if (c < '0' || c > '9') return false;
        }
        return true;
    }

    // === FIN SEGMENTATION PURE ===

    private static Paragraph CreerParagraphe(string texte)
    {
        var para = new Paragraph { Margin = new Thickness(0, 0, 0, 8) };
        AjouterInline(para.Inlines, texte);
        return para;
    }

    private static Paragraph CreerTitre(int niveau, string texte)
    {
        double taille = niveau switch { 1 => 24, 2 => 20, _ => 16 };
        var para = new Paragraph
        {
            FontWeight = FontWeights.Bold,
            FontSize = taille,
            Margin = new Thickness(0, niveau == 1 ? 12 : 10, 0, 4)
        };
        AjouterInline(para.Inlines, texte);
        return para;
    }

    private static Paragraph CreerCitation(string texte)
    {
        var para = new Paragraph
        {
            FontStyle = FontStyles.Italic,
            Margin = new Thickness(12, 0, 0, 8),
            Padding = new Thickness(8, 0, 0, 0),
            BorderThickness = new Thickness(3, 0, 0, 0),
            BorderBrush = PinceauHelper.Gele(Color.FromRgb(0xCC, 0xCC, 0xCC))
        };
        AjouterInline(para.Inlines, texte);
        return para;
    }

    private static BlockUIContainer CreerRegle()
    {
        return new BlockUIContainer(new Border
        {
            Height = 1,
            Background = PinceauHelper.Gele(Color.FromRgb(0xCC, 0xCC, 0xCC)),
            Margin = new Thickness(0, 8, 0, 8)
        });
    }

    private static Paragraph CreerBlocCode(List<string> lignes)
    {
        var para = new Paragraph
        {
            FontFamily = new FontFamily("Consolas"),
            Background = PinceauHelper.Gele(Color.FromRgb(0xF5, 0xF5, 0xF5)),
            Margin = new Thickness(0, 0, 0, 8),
            Padding = new Thickness(8)
        };
        para.Inlines.Add(new Run(string.Join("\n", lignes)));
        return para;
    }

    // Scanner inline (récursif : le contenu d'un gras/italique est
    // re-parsé, donc *dans* un gras marche). Marqueurs : `code`,
    // **gras**, *italique*, [texte](url). Un marqueur sans fermeture
    // reste du texte brut.
    private static void AjouterInline(InlineCollection inlines, string texte)
    {
        int i = 0;
        // Positions mémorisées du prochain ']' et du prochain ')'
        // (v57, C13) : sans elles, chaque '[' relançait un
        // IndexOf jusqu'à la fin du texte — 200 000 '[' prenaient
        // ~1 s (quadratique). -2 = pas encore cherché, -1 = absent
        // (toute recherche ultérieure donne aussi -1). Un ']' déjà
        // trouvé après la position courante est forcément le
        // premier ']' après elle : on le réutilise. Même logique
        // pour ')' (les débuts de recherche ne reculent jamais).
        int prochainFermant = -2;
        int prochainParen = -2;
        while (i < texte.Length)
        {
            // Code `...` (littéral, pas de formatage dedans).
            if (texte[i] == '`')
            {
                int fin = texte.IndexOf('`', i + 1);
                if (fin > i + 1)
                {
                    inlines.Add(new Run(texte[(i + 1)..fin])
                    {
                        FontFamily = new FontFamily("Consolas"),
                        Background = PinceauHelper.Gele(Color.FromRgb(0xF0, 0xF0, 0xF0))
                    });
                    i = fin + 1;
                    continue;
                }
                inlines.Add(new Run("`"));
                i++;
                continue;
            }

            // Gras **...** (vérifié avant l'italique simple).
            if (i + 1 < texte.Length && texte[i] == '*' && texte[i + 1] == '*')
            {
                int fin = texte.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (fin > i + 2)
                {
                    var gras = new Span { FontWeight = FontWeights.Bold };
                    AjouterInline(gras.Inlines, texte[(i + 2)..fin]);
                    inlines.Add(gras);
                    i = fin + 2;
                    continue;
                }
                inlines.Add(new Run("**"));
                i += 2;
                continue;
            }

            // Italique *...*.
            if (texte[i] == '*')
            {
                int fin = texte.IndexOf('*', i + 1);
                if (fin > i + 1)
                {
                    var italique = new Span { FontStyle = FontStyles.Italic };
                    AjouterInline(italique.Inlines, texte[(i + 1)..fin]);
                    inlines.Add(italique);
                    i = fin + 1;
                    continue;
                }
                inlines.Add(new Run("*"));
                i++;
                continue;
            }

            // Lien [texte](url). Schémas autorisés seulement
            // (http, https, mailto — v57, C3) : javascript:, file:
            // et les liens relatifs (/page, notes.md) restent du
            // texte brut, jamais un lien cliquable.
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
                    if (finUrl > finTexte + 2)
                    {
                        string libelle = texte[(i + 1)..finTexte];
                        string url = texte[(finTexte + 2)..finUrl];
                        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
                            && EstSchemaAutorise(uri))
                        {
                            var lien = new Hyperlink(new Run(libelle))
                            {
                                NavigateUri = uri,
                                Foreground = PinceauHelper.Gele(Color.FromRgb(0x00, 0x66, 0xCC))
                            };
                            lien.RequestNavigate += OuvrirLien;
                            inlines.Add(lien);
                            i = finUrl + 1;
                            continue;
                        }
                    }
                }
                inlines.Add(new Run("["));
                i++;
                continue;
            }

            // Texte brut jusqu'au prochain marqueur.
            int prochain = ProchainMarqueur(texte, i);
            inlines.Add(new Run(texte[i..prochain]));
            i = prochain;
        }
    }

    private static int ProchainMarqueur(string texte, int depart)
    {
        for (int i = depart; i < texte.Length; i++)
        {
            char c = texte[i];
            if (c == '`' || c == '*' || c == '[') return i;
        }
        return texte.Length;
    }

    // Schémas de lien autorisés (v57, C3) : http, https et
    // mailto seulement. Tout le reste (javascript:, file:,
    // data:, schémas d'applications...) est refusé — à la
    // création du lien et de nouveau au clic (défense en
    // profondeur : un lien déjà présent dans un Document chargé
    // d'ailleurs ne doit pas lancer de programme).
    private static bool EstSchemaAutorise(Uri uri)
        => uri.Scheme is "http" or "https" or "mailto";

    // Clic sur un lien Markdown : ouvre l'URL dans le navigateur par défaut.
    // Une URL invalide ou un navigateur indisponible ne plante pas l'app.
    // Un schéma non autorisé (lien venu d'un Document externe) est
    // bloqué ici aussi (v57, C3) : Process.Start ne part jamais.
    private static void OuvrirLien(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            if (e.Uri != null && EstSchemaAutorise(e.Uri))
                Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
        }
        e.Handled = true;
    }
}
