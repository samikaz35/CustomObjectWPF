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
// Depuis le lot 5F (v59), les boutons, combos, séparateurs et
// icônes de la barre sont déclarés dans le template XAML
// (parties PART_*, restylables et réordonnables par un template
// consommateur) ; le code câble les parties du template courant
// (handlers, états actifs, infobulles localisées, ItemsSource des
// combos, débordement hamburger). Les trois popups de la barre
// (couleur du texte, surligneur, recherche) restent construites
// en code et ancrées sur les parties. La couleur des icônes suit
// le Foreground du bouton (liaisons AncestorType ButtonBase).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;
using System.ComponentModel;

namespace CustomObjectWPF.Model;

/// <summary>
/// Zone de texte riche avec barre d'outils « Word » (ShowToolbar) et
/// lecture Markdown (MarkdownPreview). Le texte brut (ou la source
/// Markdown) passe par Text ; le document mis en forme par Document.
/// Ses propres textes (infobulles, statut, correcteur) suivent
/// UiLanguage (ou la Language héritée), textes FR/EN/DE/ES embarqués.
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Controls.Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_ToolbarBorder", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_ToolbarPanel", Type = typeof(Controls.StackPanel))]
[TemplatePart(Name = "PART_HamburgerBtn", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_EditorGrid", Type = typeof(Controls.Grid))]
[TemplatePart(Name = "PART_InnerBox", Type = typeof(Controls.RichTextBox))]
[TemplatePart(Name = "PART_PreviewBox", Type = typeof(Controls.RichTextBox))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(Controls.TextBlock))]
[TemplatePart(Name = "PART_StatusBorder", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_StatusText", Type = typeof(Controls.TextBlock))]
[TemplatePart(Name = "PART_OverflowPopup", Type = typeof(Controls.Primitives.Popup))]
[TemplatePart(Name = "PART_OverflowPanel", Type = typeof(Controls.StackPanel))]
// Barre d'outils (lot 5F) : parties déclarées dans
// PART_ToolbarPanel, dans l'ordre d'affichage. Toutes sont
// optionnelles : une partie absente du template consommateur
// est simplement absente de la barre (le code garde le null).
[TemplatePart(Name = "PART_ComboPolice", Type = typeof(Controls.ComboBox))]
[TemplatePart(Name = "PART_ComboTaille", Type = typeof(Controls.ComboBox))]
[TemplatePart(Name = "PART_BtnGras", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnItalique", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnSouligne", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnBarre", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnCouleurTexte", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_BtnSurligneur", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnAlignGauche", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnAlignCentre", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnAlignDroite", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnAlignJustifie", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnPuces", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnNumeros", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnAnnuler", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_BtnRetablir", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_BtnEffacer", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_BtnRecherche", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_BtnBasculeApercu", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_TexteBasculeApercu", Type = typeof(Controls.TextBlock))]
[TemplatePart(Name = "PART_BarreCouleurTexte", Type = typeof(System.Windows.Shapes.Rectangle))]
[TemplatePart(Name = "PART_BarreSurligneur", Type = typeof(System.Windows.Shapes.Rectangle))]
[TemplatePart(Name = "PART_Separateur1", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur2", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur3", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur4", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur5", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur6", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur7", Type = typeof(Controls.Border))]
public class RichTextBoxCustom : Control
{
    static RichTextBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RichTextBoxCustom),
            new FrameworkPropertyMetadata(typeof(RichTextBoxCustom)));
    }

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

    /// <summary>Identifie la propriété de dépendance WordCount.</summary>
    public static readonly DependencyProperty WordCountProperty =
        WordCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CharacterCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(CharacterCount),
            typeof(int),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(0));

    /// <summary>Identifie la propriété de dépendance CharacterCount.</summary>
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
    /// Autorise le collage et le dépôt des formats XAML
    /// (Xaml / XamlPackage) du presse-papiers. Faux par défaut :
    /// ces formats sont refusés, car le lecteur XAML de WPF
    /// instancie les types nommés dans le markup collé (éléments
    /// d'interface, ObjectDataProvider — famille CVE-2026-50646) ;
    /// un presse-papiers piégé pourrait faire exécuter du code
    /// dans l'application hôte. Le texte, le RTF et les images
    /// continuent de coller, bornés en taille (texte :
    /// 10 000 000 caractères ; RTF : 20 000 000 ; image :
    /// 16 000 000 pixels ; au-delà, le format est refusé, avec
    /// repli du RTF vers le texte brut). Vrai restaure le
    /// comportement du RichTextBox de base (collage XAML accepté,
    /// mise en forme WPF parfaite entre RichTextBox), plafonds de
    /// taille toujours appliqués : à n'activer que si la source
    /// du presse-papiers est de confiance. Ne concerne pas la
    /// propriété Document, qui reste du contenu de confiance
    /// construit par l'hôte.
    /// </summary>
    public static readonly DependencyProperty AllowXamlPasteProperty =
        DependencyProperty.Register(
            nameof(AllowXamlPaste),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false));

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
    /// Texte d'aide affiché quand le document est vide (ex. « Écris ici… »). « Écris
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

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Scrollbar (nouveau v59) : mêmes noms, mêmes types, mêmes
    // défauts que ScrollViewerCustom et ListBoxCustom (un seul
    // design de scrollbar, RA5.8). Appliquées aux deux champs
    // internes (éditeur et aperçu Markdown) par le style
    // RichTextBoxScrollBarStyle du template.

    /// <summary>
    /// Couleur de la pastille de la scrollbar. Défaut : gris clair
    /// #FFC8C8C8 (voir ScrollViewerCustom.DefaultScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarThumbBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush));

    /// <summary>
    /// Couleur de la piste de la scrollbar. Défaut : gris très clair
    /// #FFF0F0F0 (voir ScrollViewerCustom.DefaultScrollBarTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar au survol. Défaut :
    /// gris moyen #FFA8A8A8 (voir ScrollViewerCustom.DefaultScrollBarHoverBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush));

    /// <summary>
    /// Couleur de la pastille de la scrollbar pendant le drag.
    /// Défaut : gris foncé #FF808080 (voir
    /// ScrollViewerCustom.DefaultScrollBarPressedBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarPressedBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarPressedBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarPressedBrush));

    /// <summary>
    /// Largeur de la scrollbar, en px. Défaut : 12 (voir
    /// ScrollViewerCustom.DefaultScrollBarWidth). Non finie =
    /// ramenée à 12, négative = 0 (même coercition que
    /// ScrollViewerCustom).
    /// </summary>
    public static readonly DependencyProperty ScrollBarWidthProperty =
        DependencyProperty.Register(
            nameof(ScrollBarWidth),
            typeof(double),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth, null, CoerceScrollBarWidth));

    private static object CoerceScrollBarWidth(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsFinite(v) ? Math.Max(0, v) : ScrollViewerCustom.DefaultScrollBarWidth;
    }

    /// <summary>
    /// Coins arrondis de la pastille de la scrollbar. Défaut : 6
    /// (voir ScrollViewerCustom.DefaultScrollBarCornerRadius).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Opacité de la scrollbar (0 = invisible, 1 = opaque).
    /// Défaut : 1 (voir ScrollViewerCustom.DefaultScrollBarOpacity).
    /// </summary>
    public static readonly DependencyProperty ScrollBarOpacityProperty =
        DependencyProperty.Register(
            nameof(ScrollBarOpacity),
            typeof(double),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity, null, CoerceScrollBarOpacity));

    private static object CoerceScrollBarOpacity(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsNaN(v) ? ScrollViewerCustom.DefaultScrollBarOpacity : Math.Clamp(v, 0.0, 1.0);
    }

    /// <summary>
    /// Affiche des flèches aux deux bouts de la scrollbar (haut /
    /// bas) pour défiler ligne par ligne. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty ShowArrowButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowArrowButtons),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Coins arrondis de la PISTE de la scrollbar (la barre
    /// extérieure, pas la pastille). Défaut : 6, comme la pastille
    /// (voir ScrollViewerCustom.DefaultScrollBarCornerRadius) :
    /// la barre forme une pilule.
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackCornerRadius),
            typeof(CornerRadius),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius));

    /// <summary>
    /// Fond des flèches de la scrollbar (quand ShowArrowButtons
    /// est vrai). null (défaut) = transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond des flèches de la scrollbar quand la souris est
    /// dessus. null (défaut) = garde ScrollBarArrowBackground.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowHoverBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur des triangles des flèches de la scrollbar (quand
    /// ShowArrowButtons est vrai). null (défaut) = la couleur de
    /// la pastille (ScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowForegroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowForeground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null));

    // Badge (pastille sur un coin, comme le Néon) : les 6 DPs sont
    // déclarés ici, le rendu est factorisé dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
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
    /// Fond d'un bouton de la barre quand il est actif (ex. fond violet). : gras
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

    /// <summary>Texte brut du contrôle (ou source Markdown quand MarkdownPreview est vrai).</summary>
    [Category("Données")]
    [Description("Texte brut du contrôle (ou source Markdown quand MarkdownPreview est vrai).")]
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>Document mis en forme (FlowDocument du RichTextBox interne).</summary>
    [Category("Données")]
    [Description("Document mis en forme (FlowDocument du RichTextBox interne).")]
    public FlowDocument? Document
    {
        get => (FlowDocument?)GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    /// <summary>Affiche la barre d'outils de mise en forme au-dessus du texte.</summary>
    [Category("Comportement")]
    [Description("Affiche la barre d'outils de mise en forme au-dessus du texte.")]
    public bool ShowToolbar
    {
        get => (bool)GetValue(ShowToolbarProperty);
        set => SetValue(ShowToolbarProperty, value);
    }

    /// <summary>Mode lecture Markdown (comme Obsidian) : le texte s'affiche mis en forme au lieu de la zone d'édition.</summary>
    [Category("Comportement")]
    [Description("Mode lecture Markdown (comme Obsidian) : le texte s'affiche mis en forme au lieu de la zone d'édition.")]
    public bool MarkdownPreview
    {
        get => (bool)GetValue(MarkdownPreviewProperty);
        set => SetValue(MarkdownPreviewProperty, value);
    }

    /// <summary>Édition de bloc dans l'aperçu Markdown (nouveau v57) : vrai (défaut) = un clic (ou Entrée / F2) sur un bloc rendu révèle sa source pour l'éditer sur place, comme depuis la v54, et un clic dans le vide sous le document commence un nouveau bloc.</summary>
    [Category("Comportement")]
    [Description("Édition de bloc dans l'aperçu Markdown (nouveau v57) : vrai (défaut) = un clic (ou Entrée / F2) sur un bloc rendu révèle sa source pour l'éditer sur place, comme depuis la v54, et un clic dans le vide sous le document commence un nouveau bloc.")]
    public bool MarkdownBlockEditingEnabled
    {
        get => (bool)GetValue(MarkdownBlockEditingEnabledProperty);
        set => SetValue(MarkdownBlockEditingEnabledProperty, value);
    }

    /// <summary>Zoom de la zone d'édition (éditeur + aperçu).</summary>
    [Category("Comportement")]
    [Description("Zoom de la zone d'édition (éditeur + aperçu).")]
    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <summary>Texte recherché par FindNext / FindPrevious (recherche insensible à la casse, avec retour au début en fin de document).</summary>
    [Category("Comportement")]
    [Description("Texte recherché par FindNext / FindPrevious (recherche insensible à la casse, avec retour au début en fin de document).")]
    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value ?? string.Empty);
    }

    /// <summary>Nombre de mots du texte (lecture seule, recalculé à chaque frappe, en direct aussi pendant l'édition d'un bloc de l'aperçu).</summary>
    [Category("Comportement")]
    [Description("Nombre de mots du texte (lecture seule, recalculé à chaque frappe, en direct aussi pendant l'édition d'un bloc de l'aperçu).")]
    public int WordCount
    {
        get => (int)GetValue(WordCountProperty);
        private set => SetValue(WordCountPropertyKey, value);
    }

    /// <summary>Nombre de caractères du texte (lecture seule, recalculé à chaque frappe, en direct aussi pendant l'édition d'un bloc de l'aperçu).</summary>
    [Category("Comportement")]
    [Description("Nombre de caractères du texte (lecture seule, recalculé à chaque frappe, en direct aussi pendant l'édition d'un bloc de l'aperçu).")]
    public int CharacterCount
    {
        get => (int)GetValue(CharacterCountProperty);
        private set => SetValue(CharacterCountPropertyKey, value);
    }

    /// <summary>Lecture seule (le texte ne s'édite plus, la sélection reste possible).</summary>
    [Category("Comportement")]
    [Description("Lecture seule (le texte ne s'édite plus, la sélection reste possible).")]
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>Correcteur orthographique du RichTextBox interne (soulignés rouges).</summary>
    [Category("Comportement")]
    [Description("Correcteur orthographique du RichTextBox interne (soulignés rouges).")]
    public bool SpellCheckEnabled
    {
        get => (bool)GetValue(SpellCheckEnabledProperty);
        set => SetValue(SpellCheckEnabledProperty, value);
    }

    /// <summary>
    /// Autorise le collage/dépôt XAML (faux par défaut : le XAML
    /// collé instancierait des types arbitraires, voir
    /// AllowXamlPasteProperty).
    /// </summary>
    [Category("Comportement")]
    [Description("Autorise le collage/dépôt XAML (faux par défaut : le XAML collé instancierait des types arbitraires, voir AllowXamlPasteProperty).")]
    public bool AllowXamlPaste
    {
        get => (bool)GetValue(AllowXamlPasteProperty);
        set => SetValue(AllowXamlPasteProperty, value);
    }

    /// <summary>Langue des textes du contrôle (infobulles de la barre d'outils, barre de statut, correcteur orthographique) : une étiquette BCP 47 ("fr-FR", "en-US", "de-DE", "es-ES"...).</summary>
    [Category("Comportement")]
    [Description("Langue des textes du contrôle (infobulles de la barre d'outils, barre de statut, correcteur orthographique) : une étiquette BCP 47 (\"fr-FR\", \"en-US\", \"de-DE\", \"es-ES\"...).")]
    public string UiLanguage
    {
        get => (string)GetValue(UiLanguageProperty);
        set => SetValue(UiLanguageProperty, value);
    }

    /// <summary>Coins arrondis du champ.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du champ.")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Couleur de la bordure quand le champ a le focus (clavier).</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure quand le champ a le focus (clavier).")]
    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Texte d'aide affiché quand le document est vide (ex. « Écris ici… »).</summary>
    [Category("Texte")]
    [Description("Texte d'aide affiché quand le document est vide (ex. « Écris ici… »).")]
    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    /// <summary>Couleur du texte d'aide.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte d'aide.")]
    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
    }

    /// <summary>Neon.</summary>
    [Category("Néon")]
    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    /// <summary>NeonColor.</summary>
    [Category("Néon")]
    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    /// <summary>NeonRadius.</summary>
    [Category("Néon")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar.")]
    public Brush ScrollBarThumbBrush
    {
        get => (Brush)GetValue(ScrollBarThumbBrushProperty);
        set => SetValue(ScrollBarThumbBrushProperty, value);
    }

    /// <summary>Couleur de la piste de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste de la scrollbar.")]
    public Brush ScrollBarTrackBrush
    {
        get => (Brush)GetValue(ScrollBarTrackBrushProperty);
        set => SetValue(ScrollBarTrackBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar au survol.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar au survol.")]
    public Brush ScrollBarHoverBrush
    {
        get => (Brush)GetValue(ScrollBarHoverBrushProperty);
        set => SetValue(ScrollBarHoverBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar pendant le drag.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar pendant le drag.")]
    public Brush ScrollBarPressedBrush
    {
        get => (Brush)GetValue(ScrollBarPressedBrushProperty);
        set => SetValue(ScrollBarPressedBrushProperty, value);
    }

    /// <summary>Largeur de la scrollbar, en px.</summary>
    [Category("Apparence")]
    [Description("Largeur de la scrollbar, en px.")]
    public double ScrollBarWidth
    {
        get => (double)GetValue(ScrollBarWidthProperty);
        set => SetValue(ScrollBarWidthProperty, value);
    }

    /// <summary>Coins arrondis de la pastille de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la pastille de la scrollbar.")]
    public CornerRadius ScrollBarCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarCornerRadiusProperty);
        set => SetValue(ScrollBarCornerRadiusProperty, value);
    }

    /// <summary>Opacité de la scrollbar (0 = invisible, 1 = opaque).</summary>
    [Category("Apparence")]
    [Description("Opacité de la scrollbar (0 = invisible, 1 = opaque).")]
    public double ScrollBarOpacity
    {
        get => (double)GetValue(ScrollBarOpacityProperty);
        set => SetValue(ScrollBarOpacityProperty, value);
    }

    /// <summary>Affiche des flèches aux deux bouts de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Affiche des flèches aux deux bouts de la scrollbar.")]
    public bool ShowArrowButtons
    {
        get => (bool)GetValue(ShowArrowButtonsProperty);
        set => SetValue(ShowArrowButtonsProperty, value);
    }

    /// <summary>Coins arrondis de la piste de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la piste de la scrollbar.")]
    public CornerRadius ScrollBarTrackCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarTrackCornerRadiusProperty);
        set => SetValue(ScrollBarTrackCornerRadiusProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar.")]
    public Brush ScrollBarArrowBackground
    {
        get => (Brush)GetValue(ScrollBarArrowBackgroundProperty);
        set => SetValue(ScrollBarArrowBackgroundProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar au survol.</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar au survol.")]
    public Brush ScrollBarArrowHoverBackground
    {
        get => (Brush)GetValue(ScrollBarArrowHoverBackgroundProperty);
        set => SetValue(ScrollBarArrowHoverBackgroundProperty, value);
    }

    /// <summary>Couleur des triangles des flèches de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Couleur des triangles des flèches de la scrollbar.")]
    public Brush ScrollBarArrowForeground
    {
        get => (Brush)GetValue(ScrollBarArrowForegroundProperty);
        set => SetValue(ScrollBarArrowForegroundProperty, value);
    }

    /// <summary>
    /// Texte de la pastille de badge (ex. « 3 »). : "3"). null par défaut
    /// (pas de pastille) ; chaîne vide = pastille sans texte (point).
    /// </summary>
    [Category("Badge")]
    [Description("Texte de la pastille de badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Coin où se pose la pastille. Défaut : TopRight.</summary>
    [Category("Badge")]
    [Description("Coin où se pose la pastille.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>Fond de la pastille. null par défaut = rouge vif #FFE53935.</summary>
    [Category("Badge")]
    [Description("Fond de la pastille.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la pastille. null par défaut = blanc.</summary>
    [Category("Badge")]
    [Description("Couleur du texte de la pastille.")]
    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>Couleur de la bordure de la pastille. null par défaut = blanc.</summary>
    [Category("Badge")]
    [Description("Couleur de la bordure de la pastille.")]
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>Épaisseur de la bordure de la pastille. Défaut : 2.</summary>
    [Category("Badge")]
    [Description("Épaisseur de la bordure de la pastille.")]
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    /// <summary>Fond de la barre d'outils.</summary>
    [Category("Apparence")]
    [Description("Fond de la barre d'outils.")]
    public Brush? ToolbarBackground
    {
        get => (Brush?)GetValue(ToolbarBackgroundProperty);
        set => SetValue(ToolbarBackgroundProperty, value);
    }

    /// <summary>Fond de chaque bouton de la barre.</summary>
    [Category("Apparence")]
    [Description("Fond de chaque bouton de la barre.")]
    public Brush? ToolbarButtonBackground
    {
        get => (Brush?)GetValue(ToolbarButtonBackgroundProperty);
        set => SetValue(ToolbarButtonBackgroundProperty, value);
    }

    /// <summary>Fond d'un bouton de la barre au survol.</summary>
    [Category("Apparence")]
    [Description("Fond d'un bouton de la barre au survol.")]
    public Brush? ToolbarButtonHoverBackground
    {
        get => (Brush?)GetValue(ToolbarButtonHoverBackgroundProperty);
        set => SetValue(ToolbarButtonHoverBackgroundProperty, value);
    }

    /// <summary>Fond d'un bouton de la barre quand on appuie dessus.</summary>
    [Category("Apparence")]
    [Description("Fond d'un bouton de la barre quand on appuie dessus.")]
    public Brush? ToolbarButtonPressedBackground
    {
        get => (Brush?)GetValue(ToolbarButtonPressedBackgroundProperty);
        set => SetValue(ToolbarButtonPressedBackgroundProperty, value);
    }

    /// <summary>Fond d'un bouton de la barre quand il est actif (ex. fond violet).</summary>
    [Category("Apparence")]
    [Description("Fond d'un bouton de la barre quand il est actif (ex. fond violet).")]
    public Brush? ToolbarButtonActiveBackground
    {
        get => (Brush?)GetValue(ToolbarButtonActiveBackgroundProperty);
        set => SetValue(ToolbarButtonActiveBackgroundProperty, value);
    }

    /// <summary>Couleur des icônes et du texte des boutons de la barre.</summary>
    [Category("Apparence")]
    [Description("Couleur des icônes et du texte des boutons de la barre.")]
    public Brush? ToolbarButtonForeground
    {
        get => (Brush?)GetValue(ToolbarButtonForegroundProperty);
        set => SetValue(ToolbarButtonForegroundProperty, value);
    }

    /// <summary>Coins arrondis des boutons de la barre.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis des boutons de la barre.")]
    public CornerRadius ToolbarButtonCornerRadius
    {
        get => (CornerRadius)GetValue(ToolbarButtonCornerRadiusProperty);
        set => SetValue(ToolbarButtonCornerRadiusProperty, value);
    }

    /// <summary>
    /// Affiche la barre de statut en bas du controle (WordCount /
    /// CharacterCount, comme dans Word). Vrai par defaut.
    /// </summary>
    [Category("Comportement")]
    [Description("Affiche la barre de statut en bas du controle (WordCount / CharacterCount, comme dans Word).")]
    public bool ShowStatusBar
    {
        get => (bool)GetValue(ShowStatusBarProperty);
        set => SetValue(ShowStatusBarProperty, value);
    }

    /// <summary>Fond de la liste deroulante police/taille. null (defaut) = fond systeme.</summary>
    [Category("Apparence")]
    [Description("Fond de la liste deroulante police/taille.")]
    public Brush? ToolbarDropDownBackground
    {
        get => (Brush?)GetValue(ToolbarDropDownBackgroundProperty);
        set => SetValue(ToolbarDropDownBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la liste deroulante police/taille. null (defaut) = couleur systeme.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte de la liste deroulante police/taille.")]
    public Brush? ToolbarDropDownForeground
    {
        get => (Brush?)GetValue(ToolbarDropDownForegroundProperty);
        set => SetValue(ToolbarDropDownForegroundProperty, value);
    }

    /// <summary>Couleur de la bordure de la liste deroulante police/taille. null (defaut) = bordure systeme.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure de la liste deroulante police/taille.")]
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

    // Cache de décision de dépôt (v59, Lot 2E) : PreviewDragOver
    // se répète à chaque mouvement de souris ; la décision est
    // calculée une fois par objet de données glissé (voir
    // DecisionDepot).
    private IDataObject? _depotObjetCache;
    private PasteDecision _depotDecisionCache;
    private bool _depotAutoriseCache;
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
    // Le document interne est le « texte brut » posé par
    // SyncTextToInner (1 paragraphe, 1 Run) et n'a subi
    // aucune édition ni mise en forme depuis : une pose
    // externe qui ne fait qu'ajouter à la fin peut alors
    // étendre le Run au lieu de reconstruire le document
    // (2026-12-04, round 3). Retombé à toute édition
    // interne et à toute pose de Document étranger.
    private bool _documentTexteBrut;

    // Cache du texte brut du champ interne (2026-12-04,
    // round 4, TXT-08/TXT-07) : LireTexteInner relisait tout
    // le document (TextRange.Text, marche de l'arbre des
    // symboles) à chaque frappe et à chaque pose externe —
    // O(n) par frappe, O(n²) sur une rafale, et le coût par
    // symbole grimpe avec le nombre de Run (document collé
    // ou fragmenté : 4 000 Run ≈ 4 ms/frappe mesurés).
    // Invariant : quand _texteCache est non-null, il vaut
    // LireTexteDocument(_innerBox.Document) au dernier point
    // de synchronisation. Alimenté par lecture complète
    // (LireTexteInner), par les poses (SyncTextToInner,
    // AppliquerTexteDepuisDocument) et par le splice
    // vérifié de InnerBox_TextChanged (changement unique) ;
    // invalidé (null) à la réapplication du template et
    // dès qu'un chemin de mutation n'est pas couvert par
    // le splice (repli = lecture complète, toujours juste).
    private string? _texteCache;

    // --- Barre d'outils (lot 2) ---
    private bool _barreBranchee; // parties de la barre du template courant câblées (lot 5F)
    private bool _popupsBarreCreees; // popups de la barre construites (une fois ; elles survivent aux réapplications du template)
    private bool _majBarre; // garde : RefreshBarreOutils ne doit pas redéclencher les handlers des combos
    private bool _syncPicker; // garde : ne pas appliquer la couleur quand on synchronise le picker en code
    private readonly List<FrameworkElement> _barreItems = new();
    // Ordre déclaré du panneau à l'application du template
    // (éléments gérés ET étrangers d'un template consommateur) :
    // le débordement réordonne les panneaux selon cet ordre au
    // lieu de ré-ajouter les éléments gérés en fin de panneau
    // (correctif 2026-12-04, L5F-05 : un élément étranger resté
    // en place se retrouvait en tête de barre).
    private readonly List<UIElement> _ordrePanneau = new();
    private readonly List<FrameworkElement> _separateurs = new();

    private Controls.ComboBox? _comboPolice;
    private Controls.ComboBox? _comboTaille;
    private Controls.Primitives.ToggleButton? _btnGras;
    private Controls.Primitives.ToggleButton? _btnItalique;
    private Controls.Primitives.ToggleButton? _btnSouligne;
    private Controls.Primitives.ToggleButton? _btnBarre;
    private Controls.Button? _btnCouleurTexte;
    private Controls.Primitives.ToggleButton? _btnSurligneur;
    // Zone chevron des boutons couleur uniques (2026-12-04) :
    // le bouton pressé est noté au PreviewMouseLeftButtonDown,
    // la zone est tranchée à la position du relâchement
    // (PreviewMouseLeftButtonUp, capture du bouton : un
    // glisser-dehors annule la zone), consommée au Click. Un
    // clic clavier ne passe pas par la souris : zone
    // principale, donc application directe.
    private bool _clicZoneChevron;
    private FrameworkElement? _boutonCouleurPresse;
    // Fenêtre surveillée pour fermer les popups de couleur au
    // clic extérieur (2026-12-04) ; null quand aucune popup
    // de couleur n'est ouverte.
    private Window? _fenetreSuiviPopups;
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


    // Position (en caracteres de texte brut) du debut de la
    // derniere occurrence trouvee par FindNext / FindPrevious (-1 =
    // aucune). Sert de point de depart a la recherche suivante.
    private int _positionRecherche = -1;

    // Cache de cartographie de recherche (optimisation
    // 2026-12-04, TXT-05) : FindNext/FindPrevious reconstruisaient
    // le texte brut complet à chaque appel (5000 FindNext =
    // 5000 balayages du document). La carte est réutilisée tant
    // que le texte ne change pas (version incrémentée à chaque
    // LeverTextChanged) et que la boîte visée est la même
    // (éditeur vs aperçu).
    private int _carteVersion;
    private Controls.RichTextBox? _carteBoite;
    private int _carteVersionCache = -1;
    private string _carteTexteCache = string.Empty;
    private List<SegmentTexte> _carteSegmentsCache = new();

    // ScrollViewer interne de chaque zone (editeur / apercu), trouve
    // paresseusement pour la molette (v53, C3).
    private ScrollViewer? _scrollEditeur;
    private ScrollViewer? _scrollApercu;

    // ScrollViewers des listes deroulantes police/taille deja
    // branches sur la molette (v53, P10) : une seule fois chacun.
    private readonly HashSet<ScrollViewer> _moletteListesAttachee = new();

    // --- Aperçu Markdown éditable (v54) ---
    // Correspondance bloc rendu ↔ source du dernier rendu de
    // l'aperçu (remplie par RendreApercu via MarkdownParser/MarkdownRenderer).
    private List<BlocSource> _blocsApercu = new();

    // État de l'édition d'un bloc de l'aperçu : un seul bloc à la
    // fois. _editionDebut / _editionLongueur = bornes du bloc dans
    // Text au moment du rendu ; _editionSourceOriginale sert à
    // annuler (Échap) et à détecter un changement externe de Text
    // pendant l'édition ; _editionPrefixe = retours à la ligne à
    // insérer avant un nouveau bloc ajouté en fin de document.
    private bool _editionEnCours;
    // Établissement de l'ouverture (audit 2026-12-05, TXT-14/17) :
    // vrai seulement après un cycle Dispatcher complet à priorité
    // Background suivant la focalisation différée de l'éditeur.
    // Avant l'établissement, une perte de focus clavier ne
    // confirme pas : en session complète, la réévaluation de
    // focus WPF (ReevaluateFocusCallback, priorité Input) et les
    // re-layouts du document d'aperçu pendant l'ouverture
    // déplaçaient le focus (vers l'aperçu, la racine ou null)
    // avant que l'éditeur soit stable, et l'édition rouverte se
    // confirmait toute seule avant d'être lue (journal round 4 :
    // reprise F2/clic fermée en session, ouverte en relance
    // isolée). Après l'établissement, la sémantique habituelle
    // s'applique (NewFocus non-null confirme).
    private bool _editionEtablie;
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

    // Retombées neutres des boutons de la barre (DPs
    // ToolbarButton* null) : ressources XAML du template
    // (RichTextBoxToolbar*FallbackBrush, mêmes valeurs que
    // les anciens pinceaux en code, lot 5F).

    #endregion

    #region Constructeur

    /// <summary>RichTextBoxCustom().</summary>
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

        // Template par défaut en XAML (Themes/Generic.xaml ->
        // Model/RichTextBoxCustom.xaml, v59) : plus de
        // Template = BuildTemplate() en code.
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

        // Garde des liens (v59, durcissement) : les liens créés par
        // le rendu Markdown portent déjà leur handler (allowlist
        // http/https/mailto, Handled = true). Ce handler-ci reçoit
        // les RequestNavigate des liens venus d'un Document externe
        // (posé par l'app hôte) : même allowlist, sinon le clic ne
        // lance rien. Sans lui, un hôte Frame/NavigationWindow ou un
        // pattern « RequestNavigate -> Process.Start » contournerait
        // la garde du rendu Markdown.
        AddHandler(Hyperlink.RequestNavigateEvent,
            new RequestNavigateEventHandler(LienExterne_RequestNavigate));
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
        // Document étranger posé de l'extérieur : plus le
        // texte brut de SyncTextToInner (2026-12-04).
        _documentTexteBrut = false;
        if (_editionEnCours)
        {
            _editionEnCours = false;
            _editeurBloc = null;
        }
        _positionRecherche = -1;
        string nouveauTexte = LireTexteDocument(doc);
        _texteCache = doc != null ? nouveauTexte : null;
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
    private string LireTexteInner()
    {
        if (_texteCache != null) return _texteCache;
        string lu = LireTexteDocument(_innerBox?.Document);
        if (_innerBox != null) _texteCache = lu;
        return lu;
    }

    // Retours de ligne ramenes a \n (v57, W10) : sert a comparer
    // Text et le texte du champ sans qu'un simple \r\n <-> \n
    // passe pour un changement de contenu.
    private static string NormaliserRetoursLigne(string texte)
        => texte.Replace("\r\n", "\n").Replace("\r", "\n");

    // Comparaison sans allocation, insensible aux retours de
    // ligne (2026-12-04, round 3) : même sémantique que
    // NormaliserRetoursLigne des deux côtés (\r\n, \n et \r
    // comptent pour un retour), sans créer les deux copies
    // normalisées — 200 Ko chacune sur un journal affiché,
    // à chaque pose de Text.
    private static bool TextesEgauxARetoursPres(string a, string b)
    {
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            char ca = a[i], cb = b[j];
            bool retourA = ca == '\r' || ca == '\n';
            bool retourB = cb == '\r' || cb == '\n';
            if (retourA && retourB)
            {
                i += ca == '\r' && i + 1 < a.Length && a[i + 1] == '\n' ? 2 : 1;
                j += cb == '\r' && j + 1 < b.Length && b[j + 1] == '\n' ? 2 : 1;
                continue;
            }
            if (ca != cb) return false;
            i++; j++;
        }
        return i == a.Length && j == b.Length;
    }

    // Suffixe d'ajout (2026-12-04, round 3) : si « nouveau »
    // prolonge « ancien » (à retours de ligne près), rend le
    // suffixe brut de « nouveau » après le préfixe commun.
    // Sert au chemin d'ajout incrémental de SyncTextToInner.
    private static bool EssayerSuffixeAjout(string ancien, string nouveau, out string suffixe)
    {
        suffixe = string.Empty;
        if (ancien.Length == 0) return false;
        int i = 0, j = 0;
        while (i < ancien.Length && j < nouveau.Length)
        {
            char ca = ancien[i], cb = nouveau[j];
            bool retourA = ca == '\r' || ca == '\n';
            bool retourB = cb == '\r' || cb == '\n';
            if (retourA && retourB)
            {
                i += ca == '\r' && i + 1 < ancien.Length && ancien[i + 1] == '\n' ? 2 : 1;
                j += cb == '\r' && j + 1 < nouveau.Length && nouveau[j + 1] == '\n' ? 2 : 1;
                continue;
            }
            if (ca != cb) return false;
            i++; j++;
        }
        if (i != ancien.Length || j >= nouveau.Length) return false;
        suffixe = nouveau[j..];
        return suffixe.Length > 0;
    }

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

    // Splice vérifié du cache de texte (2026-12-04, round 4) :
    // après un changement unique du champ interne, le nouveau
    // texte = préfixe du cache + segment ajouté relu dans
    // l'arbre + suffixe du cache. Les offsets de TextChange
    // sont en symboles (les bords d'éléments comptent) : on
    // les convertit en caractères par une marche des
    // contextes (aucune allocation de chaîne), avec les mêmes
    // règles que TextRange.Text (retour de paragraphe et
    // LineBreak = 2 caractères, autres bords = 0). Deux
    // fenêtres de contrôle relues dans l'arbre (64 caractères
    // avant et après le changement) épinglent l'offset : si
    // une règle de conversion était fausse, une fenêtre
    // divergerait du cache et on retombe sur la lecture
    // complète. Tout échec (changement multiple, cache
    // invalide, fenêtre divergente) rend false.
    private bool EssayerSpliceTexte(
        ICollection<TextChange> changements,
        out string texte, out int offsetChars,
        out int supprimesChars, out int ajoutesChars)
    {
        texte = string.Empty;
        offsetChars = -1;
        supprimesChars = 0;
        ajoutesChars = 0;
        if (_texteCache == null || _innerBox == null) return false;
        if (changements.Count != 1) return false;
        TextChange changement = null!;
        foreach (TextChange c in changements) changement = c;
        FlowDocument doc = _innerBox.Document;
        string ancien = _texteCache;

        // Début du changement : symboles -> caractères.
        TextPointer? debut = AvancerSymboles(
            doc.ContentStart, changement.Offset, out int debutChars);
        if (debut == null) return false;
        TextPointer? fin = debut.GetPositionAtOffset(
            changement.AddedLength, LogicalDirection.Forward);
        if (fin == null) return false;
        string ajoute = new TextRange(debut, fin).Text;

        // Longueur caractères totale (même élagage du retour
        // final que LireTexteDocument).
        if (!CompterCharsRestants(fin, out int suffixeBrut)) return false;
        int totalChars = debutChars + ajoute.Length + suffixeBrut;
        if (doc.Blocks.Count > 0) totalChars -= 2;
        int suffixeChars = totalChars - debutChars - ajoute.Length;
        int supprimes = ancien.Length - debutChars - suffixeChars;
        if (suffixeChars < 0 || supprimes < 0) return false;

        // Fenêtre avant : le texte de l'arbre juste avant le
        // changement égale le cache au même endroit.
        int kAvant = Math.Min(64, debutChars);
        if (kAvant > 0)
        {
            TextPointer? debutFenetre = ReculerChars(debut, kAvant, out int recule);
            if (debutFenetre == null || recule != kAvant) return false;
            string fenetre = new TextRange(debutFenetre, debut).Text;
            if (!ancien.AsSpan(debutChars - kAvant, kAvant).SequenceEqual(fenetre))
                return false;
        }
        // Fenêtre après : idem juste après le segment ajouté
        // (élagage du retour final si la fenêtre touche la fin
        // du document, comme LireTexteDocument).
        TextPointer? finFenetre = AvancerChars(fin, 64, out int avance);
        if (finFenetre == null) return false;
        if (avance > 0)
        {
            string fenetre = new TextRange(fin, finFenetre).Text;
            if (finFenetre.GetPointerContext(LogicalDirection.Forward)
                    == TextPointerContext.None
                && fenetre.EndsWith("\r\n", StringComparison.Ordinal))
            {
                fenetre = fenetre[..^2];
            }
            if (fenetre.Length != avance) return false;
            if (debutChars + supprimes + avance > ancien.Length) return false;
            if (!ancien.AsSpan(debutChars + supprimes, avance).SequenceEqual(fenetre))
                return false;
        }

        texte = string.Concat(
            ancien.AsSpan(0, debutChars), ajoute,
            ancien.AsSpan(debutChars + supprimes));
        if (texte.Length != totalChars) return false;
        _texteCache = texte;
        offsetChars = debutChars;
        supprimesChars = supprimes;
        ajoutesChars = ajoute.Length;
        return true;
    }

    // Caractères d'un contexte non-texte en marche avant :
    // fin de paragraphe et LineBreak valent 2 (\r\n dans
    // TextRange.Text), tout autre bord vaut 0.
    private static int CharsContexteAvant(TextPointer pointeur, TextPointerContext contexte)
    {
        if (contexte == TextPointerContext.ElementEnd
            && pointeur.Parent is Paragraph) return 2;
        if (contexte == TextPointerContext.ElementStart
            && pointeur.GetAdjacentElement(LogicalDirection.Forward) is LineBreak) return 2;
        return 0;
    }

    // Idem en marche arrière (miroir : début de paragraphe
    // franchi en arrière = le retour qui le précède).
    private static int CharsContexteArriere(TextPointer pointeur, TextPointerContext contexte)
    {
        if (contexte == TextPointerContext.ElementStart
            && pointeur.Parent is Paragraph) return 2;
        if (contexte == TextPointerContext.ElementEnd
            && pointeur.GetAdjacentElement(LogicalDirection.Backward) is LineBreak) return 2;
        return 0;
    }

    // Avance de « symboles » symboles depuis le pointeur en
    // comptant les caractères traversés. Null si la marche
    // sort du document.
    private static TextPointer? AvancerSymboles(
        TextPointer depart, int symboles, out int chars)
    {
        chars = 0;
        TextPointer pointeur = depart;
        int restants = symboles;
        while (restants > 0)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None) return null;
            if (contexte == TextPointerContext.Text)
            {
                int run = pointeur.GetTextRunLength(LogicalDirection.Forward);
                if (run <= restants)
                {
                    chars += run;
                    restants -= run;
                    TextPointer? suivant =
                        pointeur.GetNextContextPosition(LogicalDirection.Forward);
                    if (suivant == null) return null;
                    pointeur = suivant;
                }
                else
                {
                    chars += restants;
                    TextPointer? suivant = pointeur.GetPositionAtOffset(
                        restants, LogicalDirection.Forward);
                    if (suivant == null) return null;
                    pointeur = suivant;
                    restants = 0;
                }
            }
            else
            {
                chars += CharsContexteAvant(pointeur, contexte);
                restants--;
                TextPointer? suivant =
                    pointeur.GetNextContextPosition(LogicalDirection.Forward);
                if (suivant == null) return null;
                pointeur = suivant;
            }
        }
        return pointeur;
    }

    // Caractères du pointeur jusqu'à la fin du document
    // (retour final de paragraphe inclus, élagué par
    // l'appelant comme LireTexteDocument).
    private static bool CompterCharsRestants(TextPointer depart, out int chars)
    {
        chars = 0;
        TextPointer pointeur = depart;
        while (true)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None) return true;
            if (contexte == TextPointerContext.Text)
            {
                chars += pointeur.GetTextRunLength(LogicalDirection.Forward);
            }
            else
            {
                chars += CharsContexteAvant(pointeur, contexte);
            }
            TextPointer? suivant =
                pointeur.GetNextContextPosition(LogicalDirection.Forward);
            if (suivant == null) return false;
            pointeur = suivant;
        }
    }

    // Avance d'au plus « maxChars » caractères (fenêtre de
    // contrôle) ; rend le nombre de caractères réellement
    // traversés (moins à la fin du document).
    private static TextPointer? AvancerChars(
        TextPointer depart, int maxChars, out int chars)
    {
        chars = 0;
        TextPointer pointeur = depart;
        while (chars < maxChars)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None) break;
            if (contexte == TextPointerContext.Text)
            {
                int run = pointeur.GetTextRunLength(LogicalDirection.Forward);
                int prendre = Math.Min(run, maxChars - chars);
                TextPointer? suivant = prendre == run
                    ? pointeur.GetNextContextPosition(LogicalDirection.Forward)
                    : pointeur.GetPositionAtOffset(prendre, LogicalDirection.Forward);
                if (suivant == null) return null;
                pointeur = suivant;
                chars += prendre;
            }
            else
            {
                int bord = CharsContexteAvant(pointeur, contexte);
                if (chars + bord > maxChars) break;
                TextPointer? suivant =
                    pointeur.GetNextContextPosition(LogicalDirection.Forward);
                if (suivant == null) return null;
                pointeur = suivant;
                chars += bord;
            }
        }
        return pointeur;
    }

    // Recule d'au plus « maxChars » caractères (fenêtre de
    // contrôle avant le changement).
    private static TextPointer? ReculerChars(
        TextPointer depart, int maxChars, out int chars)
    {
        chars = 0;
        TextPointer pointeur = depart;
        while (chars < maxChars)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Backward);
            if (contexte == TextPointerContext.None) break;
            if (contexte == TextPointerContext.Text)
            {
                int run = pointeur.GetTextRunLength(LogicalDirection.Backward);
                int prendre = Math.Min(run, maxChars - chars);
                TextPointer? suivant = prendre == run
                    ? pointeur.GetNextContextPosition(LogicalDirection.Backward)
                    : pointeur.GetPositionAtOffset(-prendre, LogicalDirection.Backward);
                if (suivant == null) return null;
                pointeur = suivant;
                chars += prendre;
            }
            else
            {
                int bord = CharsContexteArriere(pointeur, contexte);
                if (chars + bord > maxChars) break;
                TextPointer? suivant =
                    pointeur.GetNextContextPosition(LogicalDirection.Backward);
                if (suivant == null) return null;
                pointeur = suivant;
                chars += bord;
            }
        }
        return pointeur;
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
            || TextesEgauxARetoursPres(actuel, texte))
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
        // Ajout incrémental (2026-12-04, round 3) : si le
        // nouveau texte prolonge l'ancien et que le document
        // interne est encore le texte brut posé ici, on
        // étend le Run existant au lieu de remplacer le
        // document. Remplacer reformatait tout le texte à
        // chaque pose (journal de 200 Ko : ~180 ms par ligne
        // au round 3, cause dominante des Lent VAL-*) ;
        // étendre le Run ne reformate que la queue ajoutée.
        // Changements assumés sur ce chemin : l'instance
        // Document est conservée et le curseur n'est plus
        // réinitialisé par une pose qui ne fait qu'ajouter
        // à la fin. Dès qu'il existe un historique Undo/Redo
        // ou une mise en forme, le remplacement complet
        // ci-dessous s'applique comme avant.
        if (EssayerAjoutIncremental(texte))
        {
            RefreshWatermark();
            if (MarkdownPreview) RendreApercu();
            return;
        }
        _isSyncing = true;
        try
        {
            _innerBox.Document = new FlowDocument(new Paragraph(new Run(texte)));
            _documentTexteBrut = true;
            _texteCache = texte;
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

    // Ajout incrémental (2026-12-04, round 3) : étend le Run
    // du document texte brut quand le nouveau Text prolonge
    // l'ancien. Conditions strictes : document posé par
    // SyncTextToInner et intact (_documentTexteBrut), forme
    // 1 paragraphe / 1 Run, aucun historique Undo/Redo
    // (sinon le contrat « pose externe différente = Undo
    // perdu » passe par le remplacement complet). L'ajout
    // se fait IsUndoEnabled=false : il ne crée pas d'unité
    // Undo, l'historique reste vide comme après un
    // remplacement de document.
    private bool EssayerAjoutIncremental(string texte)
    {
        if (_innerBox == null || !_documentTexteBrut) return false;
        if (_innerBox.CanUndo || _innerBox.CanRedo) return false;
        FlowDocument doc = _innerBox.Document;
        if (doc.Blocks.Count != 1) return false;
        if (doc.Blocks.FirstBlock is not Paragraph paragraphe) return false;
        if (paragraphe.Inlines.Count != 1) return false;
        if (paragraphe.Inlines.FirstInline is not Run run) return false;
        // Le texte courant vient du cache quand il est valide
        // (même contenu que run.Text sur ce chemin : document
        // texte brut intact) — run.Text reconstruisait la
        // chaîne complète à chaque pose.
        if (!EssayerSuffixeAjout(_texteCache ?? run.Text, texte, out string suffixe)) return false;
        _isSyncing = true;
        bool undoActif = _innerBox.IsUndoEnabled;
        try
        {
            _innerBox.IsUndoEnabled = false;
            run.Text += suffixe;
        }
        finally
        {
            _innerBox.IsUndoEnabled = undoActif;
            _isSyncing = false;
        }
        _texteCache = texte;
        // Même instance : OnDocumentChanged ne fait rien, mais
        // la pose garde le même contrat que le remplacement.
        SetCurrentValue(DocumentProperty, _innerBox.Document);
        RefreshCounts();
        return true;
    }

    private void InnerBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // Le document a changé : l'ancienne position de recherche ne
        // veut plus rien dire (v53, P9).
        _positionRecherche = -1;
        if (_isSyncing) return;
        // Édition ou mise en forme par l'utilisateur : le
        // document n'est plus le texte brut intact (2026-12-04).
        _documentTexteBrut = false;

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
        // Texte après changement (2026-12-04, round 4) : splice
        // vérifié sur le cache quand le changement est unique
        // (frappe, collage simple, Undo/Redo simple) — on ne
        // relit que le segment ajouté et deux fenêtres de
        // contrôle, au lieu de marcher tout l'arbre des
        // symboles (TextRange.Text complet). Repli : lecture
        // complète, toujours juste. Les offsets caractères du
        // splice alimentent aussi les compteurs incrémentaux
        // (les offsets de TextChange sont en symboles, pas en
        // caractères : l'ancien appel les passait tels quels
        // et le comptage incrémental retombait toujours sur
        // le comptage complet).
        string t;
        int offsetChars = -1, supprimesChars = 0, ajoutesChars = 0;
        if (EssayerSpliceTexte(e.Changes, out string splice,
                out offsetChars, out supprimesChars, out ajoutesChars))
        {
            t = splice;
        }
        else
        {
            _texteCache = null;
            t = LireTexteInner();
            offsetChars = -1;
        }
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
            || TextesEgauxARetoursPres(texteActuel, t))
        {
            AppliquerCompteursIncremental(ancienTexte, t, anciensMots,
                offsetChars, supprimesChars, ajoutesChars);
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
        int offsetChars, int supprimesChars, int ajoutesChars)
    {
        // offsetChars < 0 : pas de splice vérifié (changement
        // multiple ou repli) — comptage complet.
        int mots = offsetChars >= 0
            ? CompterMotsIncremental(
                ancienTexte, nouveauTexte, anciensMots,
                offsetChars, supprimesChars, ajoutesChars)
            : -1;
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
        _carteVersion++; // invalide la cartographie de recherche (optimisation 2026-12-04)
        if (!SilentUpdate.IsSilent) TextChanged?.Invoke(this, EventArgs.Empty);
        // Accessibilité (UIA) : le texte du document a changé.
        if (AutomationPeer.ListenerExists(AutomationEvents.TextPatternOnTextChanged))
            UIElementAutomationPeer.CreatePeerForElement(this)?.RaiseAutomationEvent(AutomationEvents.TextPatternOnTextChanged);
    }

    private void LeverSelectionChanged()
    {
        if (!SilentUpdate.IsSilent) SelectionChanged?.Invoke(this, EventArgs.Empty);
        // Accessibilité (UIA) : la sélection du document a changé.
        if (AutomationPeer.ListenerExists(AutomationEvents.TextPatternOnTextSelectionChanged))
            UIElementAutomationPeer.CreatePeerForElement(this)?.RaiseAutomationEvent(AutomationEvents.TextPatternOnTextSelectionChanged);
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
    // Clic sur un lien d'un Document externe : même politique que
    // le rendu Markdown (http/https/mailto seulement, AbsoluteUri
    // échappée, aucun Arguments, échec absorbé). Handled = true
    // toujours : la librairie possède la politique de liens dans
    // sa surface.
    private static void LienExterne_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            if (e.Uri != null && e.Uri.Scheme is "http" or "https" or "mailto")
                Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
        }
        e.Handled = true;
    }

    // Cache du dernier rendu d'aperçu (optimisation 2026-12-04,
    // TXT-03) : basculer Source/Aperçu sans changement de texte
    // re-parsait et re-rendait tout le document (10 000 blocs :
    // le parse + la création du FlowDocument dominent). Le
    // cache est clé sur la source EXACTE (égalité ordinale) et
    // sur l'instance du document encore en place ; toute
    // édition de bloc l'invalide (le document d'aperçu est
    // muté par le conteneur d'édition), donc aucun rendu
    // périmé ne peut être servi après une édition.
    private string? _apercuSourceCache;
    private FlowDocument? _apercuDocCache;
    private bool _apercuEditionTouchee;

    private void RendreApercu()
    {
        if (_previewBox == null || !MarkdownPreview) return;
        ScrollViewer? scroll = ObtenirScrollViewerInterne(_previewBox, ref _scrollApercu);
        double offset = scroll?.VerticalOffset ?? 0;
        string sourceActuelle = Text ?? string.Empty;
        if (!_editionEnCours && !_apercuEditionTouchee
            && _apercuDocCache != null
            && ReferenceEquals(_previewBox.Document, _apercuDocCache)
            && string.Equals(sourceActuelle, _apercuSourceCache, StringComparison.Ordinal))
        {
            if (scroll != null && offset > 0)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                    () => scroll.ScrollToVerticalOffset(offset));
            }
            return;
        }
        // Rendu via les pièces publiques (v59) : le même parseur et
        // le même renderer que les consommateurs de la librairie.
        // La correspondance bloc rendu ↔ source se reconstruit en
        // zippant les blocs du modèle et ceux du document rendu
        // (un Block WPF par bloc du modèle, dans l'ordre).
        string source = Text ?? string.Empty;
        MarkdownDocument modele = MarkdownParser.Parse(source);
        FlowDocument rendu = MarkdownRenderer.Render(modele);
        _blocsApercu = new List<BlocSource>(modele.Blocks.Count);
        int indexBloc = 0;
        foreach (Block blocRendu in rendu.Blocks)
        {
            MarkdownBlock blocModele = modele.Blocks[indexBloc++];
            _blocsApercu.Add(new BlocSource(
                blocRendu,
                blocModele.SourceStart,
                blocModele.SourceLength,
                source.Substring(blocModele.SourceStart, blocModele.SourceLength)));
        }
        _previewBox.Document = rendu;
        _apercuSourceCache = source;
        _apercuDocCache = rendu;
        _apercuEditionTouchee = false;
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

        BlocSource? bloc = BlocAuPoint(point, out int offsetRendu);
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
        foreach (BlocSource bloc in _blocsApercu)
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
    private BlocSource? BlocAuPoint(Point point, out int offsetRendu)
    {
        offsetRendu = 0;
        if (_previewBox == null) return null;
        TextPointer? position = _previewBox.GetPositionFromPoint(point, true);
        if (position == null) return null;
        foreach (BlocSource bloc in _blocsApercu)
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
    private void CommencerEditionBloc(BlocSource bloc, int offsetRendu)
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
        _editionEtablie = false;
        _apercuEditionTouchee = true; // le document d'aperçu va être muté (cache TXT-03)

        int caret = Math.Clamp(offsetRendu, 0, editeur.Text.Length);
        FocaliserEditeurBloc(editeur, conteneur, caret);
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
        _editionEtablie = false;
        _apercuEditionTouchee = true; // le document d'aperçu va être muté (cache TXT-03)

        FocaliserEditeurBloc(editeur, conteneur, 0);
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
        // Collage/dépôt bornés (v59, Lot 2E) : le TextBox ne lit
        // que du texte, mais un collage géant gèlerait l'aperçu.
        DataObject.AddPastingHandler(editeur, EditeurBloc_Pasting);
        editeur.PreviewDragOver += EditeurBloc_PreviewDragOver;
        editeur.PreviewDrop += EditeurBloc_PreviewDrop;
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
    // Perte de focus TRANSITOIRE (NewFocus null : fermeture d'une
    // popup ailleurs, désactivation de la fenêtre, retrait du
    // champ par un re-rendu externe) : l'utilisateur n'a pas
    // quitté l'édition, on ne confirme pas (2026-12-04, TXT-14 :
    // en session complète, l'éditeur rouvert se confirmait tout
    // seul avant d'être lu — le focus clavier avait été effacé
    // par l'environnement, pas déplacé par l'utilisateur). Un
    // clic vers un élément focalisable donne toujours un
    // NewFocus non-null et confirme comme avant ; les chemins
    // qui retirent le champ (pose externe, re-rendu) remettent
    // _editionEnCours à false eux-mêmes.
    // Focalisation différée de l'éditeur de bloc (audit
    // 2026-12-05, TXT-14/17) : Focus() à priorité Input (après le
    // layout qui connecte le champ dans l'arbre), réessai unique
    // à priorité Loaded si le premier Focus() échoue (champ pas
    // encore focalisable), puis établissement à priorité
    // Background : passé ce cycle complet, les réévaluations de
    // focus (Input) et re-layouts (Render/Loaded) de l'ouverture
    // sont derrière nous et une perte de focus redevient un
    // geste utilisateur. Toutes les étapes sont gardées par
    // l'identité de l'éditeur : une édition terminée ou
    // remplacée entre-temps rend les callbacks inertes.
    private void FocaliserEditeurBloc(Controls.TextBox editeur, BlockUIContainer conteneur, int caret)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (!_editionEnCours || _editeurBloc != editeur) return;
            if (!editeur.Focus())
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
                {
                    if (!_editionEnCours || _editeurBloc != editeur) return;
                    editeur.Focus();
                    editeur.CaretIndex = Math.Clamp(caret, 0, editeur.Text.Length);
                    conteneur.BringIntoView();
                });
            }
            else
            {
                editeur.CaretIndex = Math.Clamp(caret, 0, editeur.Text.Length);
                conteneur.BringIntoView();
            }
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                if (_editionEnCours && _editeurBloc == editeur)
                    _editionEtablie = true;
            });
        });
    }

    private void EditeurBloc_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!_editionEnCours || sender != _editeurBloc) return;
        if (!_editionEtablie)
        {
            // Perte de focus pendant l'établissement de
            // l'ouverture : pas un geste utilisateur (voir
            // _editionEtablie). On refocalise l'éditeur au lieu
            // de confirmer ; si le geste était un clic dans
            // l'aperçu, le gestionnaire de clic confirme et
            // rouvre le bloc cliqué, et ce refocus gardé par
            // l'identité de l'éditeur devient inerte.
            Controls.TextBox editeur = _editeurBloc;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                if (_editionEnCours && _editeurBloc == editeur && !editeur.IsKeyboardFocused)
                    editeur.Focus();
            });
            return;
        }
        if (e.NewFocus != null)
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
        _editionEtablie = false;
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
            DataObject.RemovePastingHandler(editeur, EditeurBloc_Pasting);
            editeur.PreviewDragOver -= EditeurBloc_PreviewDragOver;
            editeur.PreviewDrop -= EditeurBloc_PreviewDrop;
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

    /// <summary>Undo().</summary>
    public void Undo()
    {
        _innerBox?.Undo();
    }

    /// <summary>Redo().</summary>
    public void Redo()
    {
        _innerBox?.Redo();
    }

    /// <summary>SelectAll().</summary>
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
        // plus bas dans le document). Défilement calculé depuis le
        // rectangle du caractère (correctif 2026-12-04) :
        // Paragraph.BringIntoView ne défilait pas de façon fiable
        // dans le ScrollViewer interne (offset resté à 0, TXT-16).
        AmenerOccurrenceEnVue(boite, debut);
        if (focus && !boite.IsKeyboardFocusWithin) boite.Focus();
        return true;
    }

    // Dernier paragraphe amené en vue et état associé
    // (optimisation 2026-12-04, TXT-05) : en rafale FindNext
    // dans un même paragraphe entièrement visible, le
    // GetCharacterRect par occurrence est du travail répété —
    // si le paragraphe, la version du texte et l'offset de
    // défilement n'ont pas changé, l'occurrence est encore
    // visible. Toute édition (_carteVersion), tout défilement
    // manuel (offset différent) ou tout changement de
    // paragraphe repasse par le calcul complet.
    private Paragraph? _ameneParagraphe;
    private long _ameneVersion = -1;
    private double _ameneOffset;
    private bool _ameneParagrapheVisible;

    // Fait défiler le ScrollViewer interne pour amener le
    // caractère visé dans le tiers supérieur de la vue. Repli
    // sur BringIntoView si la géométrie n'est pas encore prête.
    private void AmenerOccurrenceEnVue(Controls.RichTextBox boite, TextPointer debut)
    {
        try
        {
            // ScrollViewer en cache (ObtenirScrollViewerInterne) :
            // TrouverScrollViewerInterne refaisait un parcours
            // d'arbre visuel à chaque FindNext (TXT-05).
            ScrollViewer? scroll = boite == _previewBox
                ? ObtenirScrollViewerInterne(boite, ref _scrollApercu)
                : ObtenirScrollViewerInterne(boite, ref _scrollEditeur);
            Paragraph? paragraphe = debut.Paragraph;
            if (scroll != null && paragraphe != null && _ameneParagrapheVisible
                && ReferenceEquals(paragraphe, _ameneParagraphe)
                && _ameneVersion == _carteVersion
                && scroll.VerticalOffset == _ameneOffset)
            {
                return;
            }
            Rect rect = debut.GetCharacterRect(LogicalDirection.Forward);
            if (scroll == null || rect.IsEmpty
                || double.IsNaN(rect.Top) || double.IsInfinity(rect.Top))
            {
                debut.Paragraph?.BringIntoView();
                return;
            }
            double viewport = scroll.ViewportHeight > 0 ? scroll.ViewportHeight : boite.ActualHeight;
            // Déjà entièrement visible : aucun défilement (évite un
            // ScrollToVerticalOffset + relayout par FindNext en
            // rafale, optimisation 2026-12-04 TXT-05).
            if (rect.Top >= 0 && rect.Bottom <= viewport)
            {
                MemoriserParagrapheVisible(paragraphe, scroll, viewport);
                return;
            }
            double cible = scroll.VerticalOffset + rect.Top
                - Math.Max(0, (viewport - rect.Height) / 3);
            if (cible < 0) cible = 0;
            if (Math.Abs(cible - scroll.VerticalOffset) > 0.5)
                scroll.ScrollToVerticalOffset(cible);
            // Après défilement, la visibilité du paragraphe entier
            // n'est pas prouvée : le prochain FindNext recalcule
            // une fois, puis le cache prend le relais si le
            // paragraphe tient dans la vue.
            _ameneParagraphe = paragraphe;
            _ameneVersion = _carteVersion;
            _ameneOffset = scroll.VerticalOffset;
            _ameneParagrapheVisible = false;
        }
        catch (Exception)
        {
            debut.Paragraph?.BringIntoView();
        }
    }

    // Mémorise qu'un paragraphe tient entièrement dans la vue
    // (bornes ContentStart/ContentEnd dans le viewport) : les
    // FindNext suivants dans ce paragraphe, sans édition ni
    // défilement, n'ont aucun calcul de géométrie à refaire.
    private void MemoriserParagrapheVisible(Paragraph? paragraphe, ScrollViewer scroll, double viewport)
    {
        _ameneParagraphe = paragraphe;
        _ameneVersion = _carteVersion;
        _ameneOffset = scroll.VerticalOffset;
        _ameneParagrapheVisible = false;
        if (paragraphe == null) return;
        Rect haut = paragraphe.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        Rect bas = paragraphe.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
        if (!haut.IsEmpty && !bas.IsEmpty
            && haut.Top >= 0 && bas.Bottom <= viewport)
        {
            _ameneParagrapheVisible = true;
        }
    }

    // Un segment de texte brut : un Run du document et l'index de
    // son premier caractère dans le texte brut reconstruit.
    private sealed record SegmentTexte(TextPointer Debut, int IndexDebut, string Texte);

    /// <summary>
    /// Un bloc rendu de l'aperçu et sa source : bornes dans Text
    /// (début, longueur, texte source). C'est la correspondance qui
    /// permet d'éditer un bloc de l'aperçu en révélant sa source
    /// (v54) ; reconstruite à chaque rendu depuis le modèle public
    /// (v59).
    /// </summary>
    private sealed class BlocSource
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

    /// <summary>
    /// Reconstruit le texte brut du document, Run par Run, dans
    /// l'ordre, avec "\r\n" entre les blocs (comme TextRange.Text).
    /// Chaque Run est repéré par son TextPointer de début : on peut
    /// ensuite retrouver la position exacte d'un index de caractère.
    /// </summary>
    private (string Texte, List<SegmentTexte> Segments) CartographierTexte(Controls.RichTextBox boite)
    {
        if (ReferenceEquals(_carteBoite, boite) && _carteVersionCache == _carteVersion)
            return (_carteTexteCache, _carteSegmentsCache);
        var segments = new List<SegmentTexte>();
        var texte = new StringBuilder();
        bool dejaEcrit = false;

        // Parcours itératif (v59, durcissement) : l'ancienne version
        // était récursive sur la profondeur du document — un
        // Document externe profondément imbriqué (Sections/Spans
        // construits depuis des données) partait en
        // StackOverflowException, non rattrapable, à la première
        // recherche. Ici la pile est explicite (tas), l'ordre reste
        // l'ordre du document (pré-ordre, enfants empilés à
        // l'envers), et un plafond d'éléments borne le coût : au-delà,
        // la cartographie couvre le préfixe mappé.
        const int PlafondElements = 1_000_000;
        int elements = 0;
        var pile = new Stack<object>();
        var tampon = new List<object>();
        pile.Push(boite.Document.Blocks);
        while (pile.Count > 0)
        {
            if (++elements > PlafondElements) break;
            object courant = pile.Pop();
            switch (courant)
            {
                case BlockCollection blocs:
                    // Les collections WPF n'ont pas d'indexeur :
                    // tampon puis empilement à l'envers.
                    tampon.Clear();
                    foreach (Block b in blocs) tampon.Add(b);
                    for (int i = tampon.Count - 1; i >= 0; i--) pile.Push(tampon[i]);
                    break;
                case InlineCollection inlines:
                    tampon.Clear();
                    foreach (Inline il in inlines) tampon.Add(il);
                    for (int i = tampon.Count - 1; i >= 0; i--) pile.Push(tampon[i]);
                    break;
                case Paragraph para:
                    if (dejaEcrit) texte.Append("\r\n");
                    dejaEcrit = true;
                    pile.Push(para.Inlines);
                    break;
                case List liste:
                    tampon.Clear();
                    foreach (ListItem item in liste.ListItems) tampon.Add(item.Blocks);
                    for (int i = tampon.Count - 1; i >= 0; i--) pile.Push(tampon[i]);
                    break;
                case Section section:
                    pile.Push(section.Blocks);
                    break;
                case Run run:
                    if (run.Text.Length > 0)
                    {
                        segments.Add(new SegmentTexte(run.ContentStart, texte.Length, run.Text));
                        texte.Append(run.Text);
                    }
                    break;
                case Span span:
                    pile.Push(span.Inlines);
                    break;
                default:
                    break; // Table, BlockUIContainer, InlineUIContainer : pas de texte brut ici
            }
        }
        _carteBoite = boite;
        _carteVersionCache = _carteVersion;
        _carteTexteCache = texte.ToString();
        _carteSegmentsCache = segments;
        return (_carteTexteCache, segments);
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
        // Recherche binaire (optimisation 2026-12-04, TXT-05) :
        // les segments sont triés par IndexDebut ; l'ancien
        // balayage linéaire coûtait O(segments) par FindNext.
        int bas = 0, haut = segments.Count - 1, candidat = -1;
        while (bas <= haut)
        {
            int milieu = bas + (haut - bas) / 2;
            if (segments[milieu].IndexDebut <= index)
            {
                candidat = milieu;
                bas = milieu + 1;
            }
            else haut = milieu - 1;
        }
        if (candidat >= 0)
        {
            SegmentTexte segment = segments[candidat];
            int fin = segment.IndexDebut + segment.Texte.Length;
            if (index <= fin)
                return segment.Debut.GetPositionAtOffset(index - segment.IndexDebut);
            // Index dans un séparateur "\r\n" : début du Run suivant.
            if (candidat + 1 < segments.Count) return segments[candidat + 1].Debut;
        }
        else if (segments.Count > 0)
        {
            return segments[0].Debut;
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
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == LanguageProperty) RefreshLangueUi();
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RichTextBoxCustomAutomationPeer(this);

    // Accessibilité (UIA) : boîte interne exposée au peer pour
    // déléguer le motif Text au peer du RichTextBox d'origine.
    internal Controls.RichTextBox? BoiteInterneUIA => _innerBox;

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // Réapplication du template : l'ancien champ interne
        // détient encore le Document (un FlowDocument ne peut
        // appartenir qu'à un seul RichTextBox) ; on le libère
        // avant de le poser sur le nouveau champ, sinon
        // ArgumentException « Le document appartient déjà à un
        // autre RichTextBox » (constat test v59).
        Controls.RichTextBox? ancienInner = _innerBox;

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_innerBox != null)
        {
            _innerBox.TextChanged -= InnerBox_TextChanged;
            _innerBox.SelectionChanged -= InnerBox_SelectionChanged;
            _innerBox.PreviewMouseWheel -= Editeur_PreviewMouseWheel;
            _innerBox.PreviewMouseLeftButtonDown -= Editeur_PreviewMouseLeftButtonDown;
            DataObject.RemovePastingHandler(_innerBox, InnerBox_Pasting);
            _innerBox.PreviewDragOver -= Editeur_PreviewDragOver;
            _innerBox.PreviewDrop -= Editeur_PreviewDrop;
            _innerBox.PreviewDragLeave -= Editeur_PreviewDragLeave;
            _depotObjetCache = null;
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
            DataObject.RemovePastingHandler(_previewBox, Apercu_Pasting);
            _previewBox.PreviewDragOver -= Apercu_PreviewDragOver;
            _previewBox.PreviewDrop -= Apercu_PreviewDrop;
        }
        if (_hamburgerBtn != null) _hamburgerBtn.Click -= HamburgerBtn_Click;
        // Parties de la barre du template précédent : décâblées
        // avant remplacement (lot 5F). _barreBranchee retombe
        // jusqu'au branchement des nouvelles parties : les
        // rafraîchissements intermédiaires (RefreshModeAffichage)
        // ne touchent pas les anciennes instances abandonnées.
        DesabonnerBarreOutils();
        _barreBranchee = false;

        _innerBox = GetTemplateChild("PART_InnerBox") as Controls.RichTextBox;
        _previewBox = GetTemplateChild("PART_PreviewBox") as Controls.RichTextBox;
        _editorGrid = GetTemplateChild("PART_EditorGrid") as Controls.Grid;
        _toolbarBorder = GetTemplateChild("PART_ToolbarBorder") as Controls.Border;
        if (_toolbarBorder != null)
        {
            _toolbarBorder.IsVisibleChanged -= ToolbarBorder_IsVisibleChanged;
            _toolbarBorder.IsVisibleChanged += ToolbarBorder_IsVisibleChanged;
        }
        _toolbarPanel = GetTemplateChild("PART_ToolbarPanel") as Controls.StackPanel;
        _hamburgerBtn = GetTemplateChild("PART_HamburgerBtn") as Controls.Button;
        if (_overflowPopup != null) _overflowPopup.Closed -= OverflowPopup_Closed;
        _overflowPopup = GetTemplateChild("PART_OverflowPopup") as Controls.Primitives.Popup;
        if (_overflowPopup != null) _overflowPopup.Closed += OverflowPopup_Closed;
        _overflowPanel = GetTemplateChild("PART_OverflowPanel") as Controls.StackPanel;
        _watermark = GetTemplateChild("PART_Watermark") as Controls.TextBlock;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _statusText = GetTemplateChild("PART_StatusText") as Controls.TextBlock;
        _comboPolice = GetTemplateChild("PART_ComboPolice") as Controls.ComboBox;
        _comboTaille = GetTemplateChild("PART_ComboTaille") as Controls.ComboBox;
        _btnGras = GetTemplateChild("PART_BtnGras") as Controls.Primitives.ToggleButton;
        _btnItalique = GetTemplateChild("PART_BtnItalique") as Controls.Primitives.ToggleButton;
        _btnSouligne = GetTemplateChild("PART_BtnSouligne") as Controls.Primitives.ToggleButton;
        _btnBarre = GetTemplateChild("PART_BtnBarre") as Controls.Primitives.ToggleButton;
        _btnCouleurTexte = GetTemplateChild("PART_BtnCouleurTexte") as Controls.Button;
        _btnSurligneur = GetTemplateChild("PART_BtnSurligneur") as Controls.Primitives.ToggleButton;
        _btnAlignGauche = GetTemplateChild("PART_BtnAlignGauche") as Controls.Primitives.ToggleButton;
        _btnAlignCentre = GetTemplateChild("PART_BtnAlignCentre") as Controls.Primitives.ToggleButton;
        _btnAlignDroite = GetTemplateChild("PART_BtnAlignDroite") as Controls.Primitives.ToggleButton;
        _btnAlignJustifie = GetTemplateChild("PART_BtnAlignJustifie") as Controls.Primitives.ToggleButton;
        _btnPuces = GetTemplateChild("PART_BtnPuces") as Controls.Primitives.ToggleButton;
        _btnNumeros = GetTemplateChild("PART_BtnNumeros") as Controls.Primitives.ToggleButton;
        _btnAnnuler = GetTemplateChild("PART_BtnAnnuler") as Controls.Button;
        _btnRetablir = GetTemplateChild("PART_BtnRetablir") as Controls.Button;
        _btnEffacer = GetTemplateChild("PART_BtnEffacer") as Controls.Button;
        _btnRecherche = GetTemplateChild("PART_BtnRecherche") as Controls.Button;
        _btnBasculeApercu = GetTemplateChild("PART_BtnBasculeApercu") as Controls.Primitives.ToggleButton;
        _texteBasculeApercu = GetTemplateChild("PART_TexteBasculeApercu") as TextBlock;
        _barreCouleurTexte = GetTemplateChild("PART_BarreCouleurTexte") as Rectangle;
        _barreSurligneur = GetTemplateChild("PART_BarreSurligneur") as Rectangle;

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
            // Collage sécurisé (v59, Lot 2E) : Pasting assainit
            // collage et dépôt (le TextEditor lève Pasting pour les
            // deux) ; PreviewDragOver/PreviewDrop refusent tôt ce
            // que la politique rejette (voir la région Collage
            // sécurisé).
            // Historique d'annulation relevé (2026-12-04) : le
            // défaut WPF (100) tronquait l'Undo d'une longue
            // session d'édition (500 frappes + 500 Undo laissaient
            // 401 caractères, TXT-07). 1000 entrées bornent la
            // mémoire (deltas de texte seulement).
            _innerBox.UndoLimit = 1000;
            DataObject.AddPastingHandler(_innerBox, InnerBox_Pasting);
            _innerBox.PreviewDragOver += Editeur_PreviewDragOver;
            _innerBox.PreviewDrop += Editeur_PreviewDrop;
            _innerBox.PreviewDragLeave += Editeur_PreviewDragLeave;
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
            // Aperçu en lecture seule (v59, Lot 2E) : garde
            // explicite contre tout collage/dépôt, même si un
            // consommateur restyle la partie ; seul le champ
            // d'édition de bloc reçoit du texte (borné).
            DataObject.AddPastingHandler(_previewBox, Apercu_Pasting);
            _previewBox.PreviewDragOver += Apercu_PreviewDragOver;
            _previewBox.PreviewDrop += Apercu_PreviewDrop;
            _previewBox.Language = LangueCorrecteur();
        }
        // Template (ré)appliqué : aucun bloc en édition, la
        // correspondance bloc ↔ source sera reconstruite au rendu.
        _editionEnCours = false;
        _editeurBloc = null;
        _sourisApercuEnfoncee = false;
        _blocsApercu = new List<BlocSource>();
        _scrollEditeur = null;
        _scrollApercu = null;
        if (_hamburgerBtn != null) _hamburgerBtn.Click += HamburgerBtn_Click;
        if (_overflowPopup != null && _hamburgerBtn != null)
        {
            _overflowPopup.PlacementTarget = _hamburgerBtn;
            _overflowPopup.Placement = PlacementMode.Bottom;
            _overflowPopup.StaysOpen = false;
        }

        // Nouvelle boîte interne possible : le cache de texte
        // repart de zéro (SyncTextToInner le réalimente).
        _texteCache = null;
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
                if (ancienInner != null
                    && !ReferenceEquals(ancienInner, _innerBox)
                    && ReferenceEquals(ancienInner.Document, Document))
                {
                    ancienInner.Document = new FlowDocument();
                }
                _innerBox.Document = Document;
            }
        }
        SyncTextToInner();
        RefreshNeon();
        AttachBadge(GetTemplateChild("PART_FieldGrid") as Controls.Grid);
        RefreshWatermark();
        RefreshCounts();
        RefreshZoom();
        RefreshModeAffichage();
        BrancherBarreOutils();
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


    #endregion

    #region Collage sécurisé (v59, Lot 2E)

    // -----------------------------------------------------------------
    // Politique de collage / dépôt (sécurité, v59 Lot 2E).
    //
    // Le RichTextBox de base accepte les formats presse-papiers Xaml
    // et XamlPackage : son TextEditor charge le fragment avec le
    // lecteur XAML de WPF, qui instancie les types nommés dans le
    // markup (éléments d'interface, ObjectDataProvider -> invocation
    // de méthode ; chemins presse-papiers et annulation visés par
    // CVE-2026-50646 sur les runtimes non corrigés). Une librairie
    // publique ne contrôle pas le runtime de ses consommateurs :
    // AllowXamlPaste vaut faux par défaut et les formats XAML sont
    // retirés avant tout collage ou dépôt. Le chemin Annuler est
    // fermé par construction : aucun XAML n'entre dans le document,
    // donc aucune unité d'annulation ne peut le re-désérialiser.
    //
    // Le dépôt passe par le même point d'entrée : le TextEditor
    // appelle _DoPaste(isDragDrop: true) au Drop, qui lève
    // DataObject.Pasting comme un collage clavier. Un seul handler
    // (InnerBox_Pasting) assainit donc les deux chemins, avec la
    // sémantique de déplacement et les unités d'annulation du
    // TextEditor. PreviewDragOver/PreviewDrop ne servent qu'à
    // refuser tôt (curseur honnête) et à protéger la sélection
    // source d'un déplacement interne refusé : le TextEditor
    // efface la source avant _DoPaste, donc un refus décidé
    // seulement au Pasting perdrait le texte déplacé.
    //
    // Plafonds par format source, appliqués aussi quand
    // AllowXamlPaste est vrai :
    // - texte : 10 000 000 caractères (~20 Mo en UTF-16, environ
    //   2 000 pages) — borne l'insertion et l'historique Undo ;
    // - RTF : 20 000 000 caractères source (le balisage RTF gonfle
    //   le texte de 2 à 5 fois) — borne le travail du parseur ;
    //   au-delà, repli sur le texte brut s'il est présent ;
    // - image : 16 000 000 pixels (4 000 x 4 000, ~64 Mo décodés
    //   en BGRA) — au-delà, l'image est refusée, le texte reste ;
    // - XAML (seulement si AllowXamlPaste) : 20 000 000
    //   caractères/octets — borne le lecteur XAML même en mode
    //   relâché.
    // Une taille inconnue (lecture impossible) vaut refus du
    // format (échec fermé), jamais acceptation aveugle. La frappe
    // au clavier n'est pas plafonnée (pas de MaxLength : la parité
    // API du Lot 2E n'ajoute que AllowXamlPaste) ; seuls le
    // collage et le dépôt, entrées non fiables, sont bornés.
    // -----------------------------------------------------------------

    /// <summary>Action décidée par PastePolicy pour un collage ou un dépôt.</summary>
    internal enum PasteAction
    {
        /// <summary>Coller l'objet d'origine tel quel (comportement de base).</summary>
        PasteAsIs,

        /// <summary>Coller un objet reconstruit ne contenant que les formats retenus.</summary>
        PasteSanitized,

        /// <summary>Refuser le collage (CancelCommand) : rien de sûr ne reste.</summary>
        Reject
    }

    /// <summary>
    /// Entrée pure de la politique de collage : formats présents et
    /// tailles estimées (-1 = taille inconnue). Aucun type WPF :
    /// la politique se teste en console (TestsPastePolicy).
    /// </summary>
    internal readonly struct PasteInput
    {
        public PasteInput(
            bool hasUnicodeText, long unicodeTextChars,
            bool hasText, long textChars,
            bool hasRtf, long rtfChars,
            bool hasBitmap, long bitmapPixels,
            bool hasXaml, long xamlChars,
            bool hasXamlPackage, long xamlPackageBytes,
            bool hasOtherFormats)
        {
            HasUnicodeText = hasUnicodeText;
            UnicodeTextChars = unicodeTextChars;
            HasText = hasText;
            TextChars = textChars;
            HasRtf = hasRtf;
            RtfChars = rtfChars;
            HasBitmap = hasBitmap;
            BitmapPixels = bitmapPixels;
            HasXaml = hasXaml;
            XamlChars = xamlChars;
            HasXamlPackage = hasXamlPackage;
            XamlPackageBytes = xamlPackageBytes;
            HasOtherFormats = hasOtherFormats;
        }

        public bool HasUnicodeText { get; }
        public long UnicodeTextChars { get; }
        public bool HasText { get; }
        public long TextChars { get; }
        public bool HasRtf { get; }
        public long RtfChars { get; }
        public bool HasBitmap { get; }
        public long BitmapPixels { get; }
        public bool HasXaml { get; }
        public long XamlChars { get; }
        public bool HasXamlPackage { get; }
        public long XamlPackageBytes { get; }

        /// <summary>Formats présents hors de l'ensemble connu (HTML, FileDrop, formats applicatifs...).</summary>
        public bool HasOtherFormats { get; }
    }

    /// <summary>Décision pure : action, formats retenus et raisons de refus.</summary>
    internal readonly struct PasteDecision
    {
        public PasteDecision(
            PasteAction action,
            bool keepUnicodeText, bool keepText, bool keepRtf,
            bool keepBitmap, bool keepXaml, bool keepXamlPackage,
            bool xamlRefused, bool textRefusedTooLarge,
            bool rtfRefusedTooLarge, bool bitmapRefused)
        {
            Action = action;
            KeepUnicodeText = keepUnicodeText;
            KeepText = keepText;
            KeepRtf = keepRtf;
            KeepBitmap = keepBitmap;
            KeepXaml = keepXaml;
            KeepXamlPackage = keepXamlPackage;
            XamlRefused = xamlRefused;
            TextRefusedTooLarge = textRefusedTooLarge;
            RtfRefusedTooLarge = rtfRefusedTooLarge;
            BitmapRefused = bitmapRefused;
        }

        public PasteAction Action { get; }
        public bool KeepUnicodeText { get; }
        public bool KeepText { get; }
        public bool KeepRtf { get; }
        public bool KeepBitmap { get; }
        public bool KeepXaml { get; }
        public bool KeepXamlPackage { get; }

        /// <summary>Un format XAML présent n'est pas retenu (interdit ou trop gros).</summary>
        public bool XamlRefused { get; }

        /// <summary>Texte présent mais au-delà du plafond (ou taille inconnue).</summary>
        public bool TextRefusedTooLarge { get; }

        /// <summary>RTF présent mais au-delà du plafond (ou taille inconnue).</summary>
        public bool RtfRefusedTooLarge { get; }

        /// <summary>Image présente mais au-delà du plafond ou de taille inconnue.</summary>
        public bool BitmapRefused { get; }
    }

    /// <summary>
    /// Politique pure de collage/dépôt : décide quels formats
    /// survivent. Sans AllowXamlPaste, Xaml/XamlPackage ne sont
    /// jamais retenus et tout format inconnu force une
    /// reconstruction (l'objet assaini ne contient que des formats
    /// explicitement copiés : aucun alias XAML ne peut passer).
    /// Avec AllowXamlPaste, le comportement de base revient, mais
    /// les plafonds de taille restent appliqués.
    /// </summary>
    internal static class PastePolicy
    {
        internal const int MaxTextChars = 10_000_000;
        internal const int MaxRtfChars = 20_000_000;
        internal const long MaxImagePixels = 16_000_000;
        internal const int MaxXamlChars = 20_000_000;

        internal static PasteDecision Decide(PasteInput input, bool allowXamlPaste)
        {
            // Texte : UnicodeText prime sur Text quand les deux
            // sont présents (même contenu, encodage le plus riche).
            bool textPresent = input.HasUnicodeText || input.HasText;
            long textChars = input.HasUnicodeText
                ? input.UnicodeTextChars
                : input.TextChars;
            bool textRefused = textPresent
                && (textChars < 0 || textChars > MaxTextChars);
            bool keepUnicode = input.HasUnicodeText && !textRefused;
            bool keepText = input.HasText && !textRefused;

            bool rtfRefused = input.HasRtf
                && (input.RtfChars < 0 || input.RtfChars > MaxRtfChars);
            bool keepRtf = input.HasRtf && !rtfRefused;

            bool bitmapRefused = input.HasBitmap
                && (input.BitmapPixels < 0 || input.BitmapPixels > MaxImagePixels);
            bool keepBitmap = input.HasBitmap && !bitmapRefused;

            bool keepXaml = allowXamlPaste && input.HasXaml
                && input.XamlChars >= 0 && input.XamlChars <= MaxXamlChars;
            bool keepXamlPackage = allowXamlPaste && input.HasXamlPackage
                && input.XamlPackageBytes >= 0
                && input.XamlPackageBytes <= MaxXamlChars;
            bool xamlRefused = (input.HasXaml && !keepXaml)
                || (input.HasXamlPackage && !keepXamlPackage);

            bool anyKept = keepUnicode || keepText || keepRtf
                || keepBitmap || keepXaml || keepXamlPackage;
            if (!anyKept)
            {
                return new PasteDecision(
                    PasteAction.Reject,
                    false, false, false, false, false, false,
                    xamlRefused, textRefused, rtfRefused, bitmapRefused);
            }

            // Reconstruction dès qu'un format présent est écarté.
            // Sans AllowXamlPaste, un format inconnu force aussi la
            // reconstruction : l'objet d'origine ne passe jamais
            // tel quel avec un format non examiné. Avec
            // AllowXamlPaste et aucun dépassement, l'objet passe
            // tel quel (comportement de base restauré).
            bool dropped = textRefused || rtfRefused || bitmapRefused
                || xamlRefused
                || (input.HasOtherFormats && !allowXamlPaste);
            return new PasteDecision(
                dropped ? PasteAction.PasteSanitized : PasteAction.PasteAsIs,
                keepUnicode, keepText, keepRtf,
                keepBitmap, keepXaml, keepXamlPackage,
                xamlRefused, textRefused, rtfRefused, bitmapRefused);
        }

        /// <summary>
        /// Format à appliquer dans l'objet assaini, dans l'ordre de
        /// préférence du TextEditor de base (XamlPackage, Xaml,
        /// RTF, image, texte Unicode, texte). Les littéraux
        /// miroirent DataFormats (mêmes chaînes) pour garder la
        /// politique sans dépendance WPF.
        /// </summary>
        internal static string PreferredFormat(PasteDecision decision)
        {
            if (decision.KeepXamlPackage) return "XamlPackage";
            if (decision.KeepXaml) return "Xaml";
            if (decision.KeepRtf) return "Rich Text Format";
            if (decision.KeepBitmap) return "Bitmap";
            if (decision.KeepUnicodeText) return "UnicodeText";
            return "Text";
        }
    }

    // Contenu lu d'un objet de collage/dépôt : les valeurs sont
    // réutilisées pour reconstruire l'objet assaini sans relire
    // la source (un presse-papiers géant n'est matérialisé qu'une
    // fois, et le XAML refusé n'est jamais matérialisé).
    private sealed class PastePayload
    {
        public string? UnicodeText;
        public string? Text;
        public string? Rtf;
        public BitmapSource? Bitmap;
        public string? Xaml;
        public byte[]? XamlPackage;
    }

    // Point d'assainissement unique : collage clavier/menu et
    // dépôt (le TextEditor lève Pasting pour les deux, avec
    // IsDragDrop pour le dépôt). Le Pasting est un événement
    // routé bouillonnant : un collage dans un TextBoxBase
    // imbriqué d'un Document externe le traverse aussi, et
    // l'objet assaini contient le texte qu'il attend.
    private void InnerBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        // Pasting bouillonne : un collage dans un TextBoxBase
        // imbriqué (contrôle d'un Document externe) traverse ce
        // handler. Son TextEditor ne lit que du texte (aucun
        // XAML instanciable) : on n'y applique que le plafond de
        // texte, sans toucher à son objet ni à son format.
        if (e.Source is TextBoxBase boite && boite != _innerBox)
        {
            string? texte = LireTexteBrut(e.DataObject);
            if (texte == null || texte.Length > PastePolicy.MaxTextChars)
            {
                e.CancelCommand();
            }
            return;
        }
        try
        {
            PasteInput input = LireCollage(
                e.DataObject, AllowXamlPaste, out PastePayload payload);
            PasteDecision decision = PastePolicy.Decide(input, AllowXamlPaste);
            if (decision.Action == PasteAction.Reject)
            {
                e.CancelCommand();
            }
            else if (decision.KeepBitmap && payload.Bitmap != null
                && PastePolicy.PreferredFormat(decision) == DataFormats.Bitmap)
            {
                // Image seule retenue : insertion directe plutôt
                // que le chemin natif Bitmap -> XamlPackage ->
                // LoadElement, qui échoue en silence sur le
                // presse-papiers natif (SEC-23, rounds 1-3 :
                // image lisible, aucun conteneur inséré, aucune
                // erreur). Même résultat que le natif (un
                // InlineUIContainer/Image à la taille DIP de
                // l'image), un seul bloc d'annulation, politique
                // inchangée.
                e.CancelCommand();
                InsererImageCollee(payload.Bitmap);
            }
            else if (decision.Action == PasteAction.PasteSanitized)
            {
                e.DataObject = ConstruireAssaini(payload, decision);
                e.FormatToApply = PastePolicy.PreferredFormat(decision);
            }
            // PasteAsIs : objet et format d'origine inchangés
            // (comportement de base, aucun XAML présent ou
            // AllowXamlPaste sans dépassement).
        }
        catch (Exception)
        {
            // Échec fermé : un collage qui n'a pas pu être examiné
            // ne passe jamais (le document reste inchangé).
            e.CancelCommand();
        }
    }

    private void Editeur_PreviewDragOver(object sender, DragEventArgs e)
    {
        if (_innerBox == null || sender != _innerBox) return;
        if (CibleTexteImbriquee(e.OriginalSource, _innerBox)) return;
        if (_innerBox.IsReadOnly
            || DecisionDepot(e.Data).Action == PasteAction.Reject)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        }
        // Sinon, le TextEditor pose Copy/Move et le dépôt est
        // assaini par InnerBox_Pasting (même politique) : la mise
        // en forme RTF et le déplacement interne survivent, seul
        // le XAML est retiré.
    }

    private void Editeur_PreviewDrop(object sender, DragEventArgs e)
    {
        if (_innerBox == null || sender != _innerBox) return;
        if (CibleTexteImbriquee(e.OriginalSource, _innerBox)) return;
        if (_innerBox.IsReadOnly
            || DecisionDepot(e.Data).Action == PasteAction.Reject)
        {
            // Refus avant le Drop du TextEditor : il efface la
            // sélection source d'un déplacement interne avant
            // _DoPaste, donc un refus décidé seulement au Pasting
            // perdrait le texte déplacé.
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        }
        _depotObjetCache = null;
    }

    private void Editeur_PreviewDragLeave(object sender, DragEventArgs e)
        => _depotObjetCache = null;

    // Décision de dépôt mise en cache par objet glissé :
    // PreviewDragOver se répète à chaque mouvement de souris et
    // relire les données (rendu différé OLE) à chaque fois
    // coûterait cher sur un contenu géant.
    private PasteDecision DecisionDepot(IDataObject? donnees)
    {
        if (donnees == null)
        {
            return PastePolicy.Decide(default, AllowXamlPaste);
        }
        if (ReferenceEquals(donnees, _depotObjetCache)
            && _depotAutoriseCache == AllowXamlPaste)
        {
            return _depotDecisionCache;
        }
        PasteDecision decision;
        try
        {
            PasteInput input = LireCollage(donnees, AllowXamlPaste, out _);
            decision = PastePolicy.Decide(input, AllowXamlPaste);
        }
        catch (Exception)
        {
            // Échec fermé : dépôt refusé (curseur « interdit »).
            decision = PastePolicy.Decide(default, AllowXamlPaste);
        }
        _depotObjetCache = donnees;
        _depotAutoriseCache = AllowXamlPaste;
        _depotDecisionCache = decision;
        return decision;
    }

    // Aperçu Markdown : lecture seule (IsReadOnly dans le
    // template), le TextEditor y refuse déjà collage et dépôt.
    // Garde explicite en défense en profondeur : même restylé par
    // un consommateur, l'aperçu ne colle jamais ; seul le champ
    // d'édition de bloc (TextBox) reçoit du texte, borné par
    // EditeurBloc_Pasting.
    private void Apercu_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        // Pasting bouillonne depuis le champ d'édition de bloc
        // (TextBox imbriqué) : son propre handler
        // (EditeurBloc_Pasting) borne le texte, on ne l'annule
        // pas ici.
        if (e.Source is TextBoxBase boite && boite != _previewBox) return;
        e.CancelCommand();
    }

    private void Apercu_PreviewDragOver(object sender, DragEventArgs e)
    {
        if (_previewBox == null || sender != _previewBox) return;
        if (CibleTexteImbriquee(e.OriginalSource, _previewBox)) return;
        e.Effects = DragDropEffects.None;
        e.Handled = true;
    }

    private void Apercu_PreviewDrop(object sender, DragEventArgs e)
    {
        if (_previewBox == null || sender != _previewBox) return;
        if (CibleTexteImbriquee(e.OriginalSource, _previewBox)) return;
        e.Effects = DragDropEffects.None;
        e.Handled = true;
    }

    // Champ d'édition de bloc (TextBox) : il ne lit que les
    // formats texte (aucun XAML ne peut y être instancié), mais un
    // collage ou un dépôt géant y gèlerait l'aperçu : même
    // plafond de texte que l'éditeur principal.
    private void EditeurBloc_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        string? texte = LireTexteBrut(e.DataObject);
        if (texte == null || texte.Length > PastePolicy.MaxTextChars)
        {
            e.CancelCommand();
        }
    }

    private void EditeurBloc_PreviewDragOver(object sender, DragEventArgs e)
    {
        string? texte = LireTexteBrut(e.Data);
        if (texte == null || texte.Length > PastePolicy.MaxTextChars)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        }
    }

    private void EditeurBloc_PreviewDrop(object sender, DragEventArgs e)
    {
        string? texte = LireTexteBrut(e.Data);
        if (texte == null || texte.Length > PastePolicy.MaxTextChars)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        }
    }

    private static string? LireTexteBrut(IDataObject? source)
    {
        if (source == null) return null;
        try
        {
            if (source.GetDataPresent(DataFormats.UnicodeText)
                && source.GetData(DataFormats.UnicodeText) is string unicode)
            {
                return unicode;
            }
            if (source.GetDataPresent(DataFormats.Text)
                && source.GetData(DataFormats.Text) is string texte)
            {
                return texte;
            }
        }
        catch (Exception)
        {
            return null;
        }
        return null;
    }

    // Vrai si le dépôt vise un TextBoxBase imbriqué (champ
    // d'édition de bloc dans l'aperçu, contrôle d'un Document
    // externe) : son propre TextEditor gère le dépôt, nos gardes
    // Preview ne doivent pas le court-circuiter.
    private static bool CibleTexteImbriquee(object? source, TextBoxBase editeur)
    {
        DependencyObject? courant = source as DependencyObject;
        while (courant != null)
        {
            if (courant is TextBoxBase boite) return boite != editeur;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    // Lit un objet de collage/dépôt : présence des formats, puis
    // valeurs (une seule matérialisation par format, réutilisée
    // par ConstruireAssaini). Le XAML n'est lu que si l'hôte
    // l'autorise : refusé par défaut, son contenu n'est même pas
    // matérialisé. Toute lecture en échec laisse la taille à -1,
    // que la politique traite en refus du format.
    private static PasteInput LireCollage(
        IDataObject source, bool allowXamlPaste, out PastePayload payload)
    {
        payload = new PastePayload();

        bool hasUnicode = EstPresent(source, DataFormats.UnicodeText);
        bool hasText = EstPresent(source, DataFormats.Text);
        bool hasRtf = EstPresent(source, DataFormats.Rtf);
        bool hasBitmap = EstPresent(source, DataFormats.Bitmap)
            || EstPresent(source, "DeviceIndependentBitmap")
            || EstPresent(source, "System.Drawing.Bitmap");
        bool hasXaml = EstPresent(source, DataFormats.Xaml);
        bool hasXamlPackage = EstPresent(source, DataFormats.XamlPackage);
        bool hasOther = AFormatsInconnus(source);

        long unicodeChars = -1;
        if (hasUnicode)
        {
            payload.UnicodeText = LireDonnee(source, DataFormats.UnicodeText) as string;
            if (payload.UnicodeText != null) unicodeChars = payload.UnicodeText.Length;
        }
        long textChars = -1;
        if (hasText)
        {
            payload.Text = LireDonnee(source, DataFormats.Text) as string;
            if (payload.Text != null) textChars = payload.Text.Length;
        }
        long rtfChars = -1;
        if (hasRtf)
        {
            payload.Rtf = LireRtf(LireDonnee(source, DataFormats.Rtf));
            if (payload.Rtf != null) rtfChars = payload.Rtf.Length;
        }
        long bitmapPixels = -1;
        if (hasBitmap)
        {
            // Lecture robuste : selon la source, le
            // presse-papiers livre l'image en BitmapSource, en
            // DIB, ou en System.Drawing.Bitmap (presse-papiers
            // natif : formats [Bitmap, System.Drawing.Bitmap] au
            // journal SEC-23 — GetData("Bitmap") non générique
            // rend alors un Bitmap GDI, pas un BitmapSource, et
            // DataObject.GetImage fait le même cast : les deux
            // rendaient null et l'image légitime était refusée).
            // On convertit donc aussi le Bitmap GDI (par
            // réflexion, sans référence compile-time à
            // System.Drawing : encodage PNG en mémoire, plafond
            // de pixels vérifié AVANT conversion).
            payload.Bitmap = ConvertirEnBitmapSource(LireDonnee(source, DataFormats.Bitmap))
                ?? ConvertirEnBitmapSource(LireDonnee(source, "DeviceIndependentBitmap"))
                ?? ConvertirEnBitmapSource(LireDonnee(source, "System.Drawing.Bitmap"));
            if (payload.Bitmap == null && source is DataObject objetImage)
            {
                try { payload.Bitmap = objetImage.GetImage(); }
                catch (Exception) { payload.Bitmap = null; }
            }
            if (payload.Bitmap != null)
            {
                // Garde : une BitmapSource illisible (InteropBitmap
                // dont le HBITMAP a disparu) ne doit pas faire
                // échouer tout le collage — taille inconnue (-1),
                // la politique refuse le format (échec fermé par
                // format, comme les autres lectures).
                try
                {
                    bitmapPixels = (long)payload.Bitmap.PixelWidth
                        * payload.Bitmap.PixelHeight;
                }
                catch (Exception)
                {
                    payload.Bitmap = null;
                    bitmapPixels = -1;
                }
            }
        }
        long xamlChars = -1;
        if (hasXaml && allowXamlPaste)
        {
            payload.Xaml = LireDonnee(source, DataFormats.Xaml) as string;
            if (payload.Xaml != null) xamlChars = payload.Xaml.Length;
        }
        long xamlPackageBytes = -1;
        if (hasXamlPackage && allowXamlPaste)
        {
            payload.XamlPackage = LireXamlPackage(
                LireDonnee(source, DataFormats.XamlPackage), out xamlPackageBytes);
        }

        return new PasteInput(
            hasUnicode, unicodeChars,
            hasText, textChars,
            hasRtf, rtfChars,
            hasBitmap, bitmapPixels,
            hasXaml, xamlChars,
            hasXamlPackage, xamlPackageBytes,
            hasOther);
    }

    private static bool EstPresent(IDataObject source, string format)
    {
        try
        {
            return source.GetDataPresent(format);
        }
        catch (Exception)
        {
            // Échec fermé : format supposé présent, sa taille
            // restera inconnue et la politique le refusera.
            return true;
        }
    }

    private static object? LireDonnee(IDataObject source, string format)
    {
        try
        {
            return source.GetData(format);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool AFormatsInconnus(IDataObject source)
    {
        try
        {
            foreach (string format in source.GetFormats(false))
            {
                if (!EstFormatConnu(format)) return true;
            }
            return false;
        }
        catch (Exception)
        {
            // Échec fermé : reconstruction forcée.
            return true;
        }
    }

    // Convertit une donnée image du presse-papiers en
    // BitmapSource : BitmapSource tel quel ; System.Drawing
    // .Bitmap/.Image par réflexion (Save PNG en mémoire puis
    // BitmapImage OnLoad gelée). Le plafond de pixels est
    // vérifié sur Width/Height avant toute conversion (une
    // image géante ne doit pas coûter un encodage). Échec
    // fermé : null, la politique refusera le format.
    private static BitmapSource? ConvertirEnBitmapSource(object? donnee)
    {
        if (donnee is BitmapSource source) return source;
        if (donnee == null) return null;
        Type type = donnee.GetType();
        if (type.FullName != "System.Drawing.Bitmap"
            && type.FullName != "System.Drawing.Image")
            return null;
        try
        {
            int largeur = (int)(type.GetProperty("Width")?.GetValue(donnee) ?? 0);
            int hauteur = (int)(type.GetProperty("Height")?.GetValue(donnee) ?? 0);
            if (largeur <= 0 || hauteur <= 0
                || (long)largeur * hauteur > PastePolicy.MaxImagePixels)
                return null;
            Type? typeFormat = type.Assembly.GetType("System.Drawing.Imaging.ImageFormat");
            object? png = typeFormat?.GetProperty("Png")?.GetValue(null);
            var sauver = type.GetMethod("Save",
                new[] { typeof(System.IO.Stream), typeFormat! });
            if (png == null || sauver == null) return null;
            using var flux = new System.IO.MemoryStream();
            sauver.Invoke(donnee, new[] { flux, png });
            flux.Position = 0;
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = flux;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool EstFormatConnu(string format)
        => string.Equals(format, DataFormats.UnicodeText, StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, DataFormats.Text, StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, DataFormats.Rtf, StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, DataFormats.Bitmap, StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, "DeviceIndependentBitmap", StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, "System.Drawing.Bitmap", StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, DataFormats.Xaml, StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, DataFormats.XamlPackage, StringComparison.OrdinalIgnoreCase);

    // RTF lu en chaîne : le presse-papiers WPF le livre en
    // chaîne ; un flux ou des octets sont décodés en Latin1
    // (bijection octet <-> caractère : le RTF échappe tout
    // non-ASCII en \'xx ou \u, aucun octet ne se perd).
    private static string? LireRtf(object? donnee)
    {
        if (donnee is string texte) return texte;
        if (donnee is byte[] octets) return Encoding.Latin1.GetString(octets);
        if (donnee is System.IO.Stream flux)
        {
            byte[]? lu = LireFluxBorne(flux, PastePolicy.MaxRtfChars + 1);
            return lu == null ? null : Encoding.Latin1.GetString(lu);
        }
        return null;
    }

    private static byte[]? LireXamlPackage(object? donnee, out long octets)
    {
        octets = -1;
        if (donnee is byte[] tableau)
        {
            octets = tableau.Length;
            return tableau.Length <= PastePolicy.MaxXamlChars ? tableau : null;
        }
        if (donnee is System.IO.Stream flux)
        {
            if (flux.CanSeek && flux.Length > PastePolicy.MaxXamlChars)
            {
                octets = flux.Length;
                return null;
            }
            byte[]? lu = LireFluxBorne(flux, PastePolicy.MaxXamlChars + 1);
            if (lu == null) return null;
            octets = lu.Length;
            return lu.Length <= PastePolicy.MaxXamlChars ? lu : null;
        }
        return null;
    }

    // Lit au plus maxOctets d'un flux (plafond + 1 suffit à
    // prouver le dépassement sans matérialiser un flux géant).
    private static byte[]? LireFluxBorne(System.IO.Stream flux, int maxOctets)
    {
        try
        {
            using var memoire = new System.IO.MemoryStream();
            byte[] tampon = new byte[81920];
            int lu;
            while (memoire.Length < maxOctets
                && (lu = flux.Read(
                    tampon, 0,
                    (int)Math.Min(tampon.Length, maxOctets - memoire.Length))) > 0)
            {
                memoire.Write(tampon, 0, lu);
            }
            return memoire.ToArray();
        }
        catch (Exception)
        {
            return null;
        }
    }

    // Objet assaini : seuls les formats retenus sont copiés, rien
    // d'autre ne transite (c'est ce qui ferme les alias XAML et
    // les formats applicatifs inconnus).
    // Insère l'image collée à la place de la sélection, comme
    // le ferait le TextEditor de base (InlineUIContainer avec
    // une Image à la taille DIP naturelle), dans un seul bloc
    // d'annulation. Le curseur finit après l'image.
    private void InsererImageCollee(BitmapSource bitmap)
    {
        if (_innerBox == null) return;
        var image = new Controls.Image
        {
            Source = bitmap,
            Width = bitmap.Width,
            Height = bitmap.Height
        };
        _innerBox.BeginChange();
        try
        {
            if (!_innerBox.Selection.IsEmpty)
                _innerBox.Selection.Text = string.Empty;
            var conteneur = new InlineUIContainer(image, _innerBox.CaretPosition);
            _innerBox.CaretPosition = conteneur.ElementEnd;
        }
        finally
        {
            _innerBox.EndChange();
        }
    }

    private static DataObject ConstruireAssaini(PastePayload payload, PasteDecision decision)
    {
        var data = new DataObject();
        if (decision.KeepXamlPackage && payload.XamlPackage != null)
        {
            data.SetData(DataFormats.XamlPackage, new System.IO.MemoryStream(payload.XamlPackage));
        }
        if (decision.KeepXaml && payload.Xaml != null)
        {
            data.SetData(DataFormats.Xaml, payload.Xaml);
        }
        if (decision.KeepRtf && payload.Rtf != null)
        {
            data.SetData(DataFormats.Rtf, payload.Rtf);
        }
        if (decision.KeepBitmap && payload.Bitmap != null)
        {
            data.SetData(DataFormats.Bitmap, payload.Bitmap);
        }
        if (decision.KeepUnicodeText && payload.UnicodeText != null)
        {
            data.SetData(DataFormats.UnicodeText, payload.UnicodeText);
        }
        if (decision.KeepText && payload.Text != null)
        {
            data.SetData(DataFormats.Text, payload.Text);
        }
        return data;
    }

    #endregion

    #region Barre d'outils (parties du template, commandes, hamburger)

    private static readonly double[] TaillesPolice =
        { 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 32, 36, 48, 72 };

    // Câble les parties de la barre du template courant (v59,
    // lot 5F) : boutons, combos, séparateurs et icônes sont
    // déclarés dans RichTextBoxCustom.xaml (PART_*) ; ici on
    // pose ce qui reste dynamique — ItemsSource des combos
    // (polices du système), handlers, popups (construites une
    // fois, voir CreerPopupsBarre), placement initial et
    // rafraîchissements d'état. Appelé dans OnApplyTemplate, à
    // l'endroit exact où l'ancienne construction en code était
    // appelée (document synchronisé, avant RefreshStatusBar),
    // avec les mêmes rafraîchissements dans le même ordre.
    // Une partie absente du template consommateur donne un
    // champ null : tous les usages gardent le null (états,
    // infobulles, débordement), le bouton manquant est
    // simplement absent de la barre.
    private void BrancherBarreOutils()
    {
        // Bascule Source/Aperçu : visible dès que l'aperçu est
        // actif (posé en XAML avant le chargement) et ensuite
        // pour toujours (voir _basculeMarkdownVisible).
        if (MarkdownPreview) _basculeMarkdownVisible = true;

        CollecterItemsBarre();

        // Police : toutes les polices du système, triées par nom.
        // MaxDropDownHeight (v53, P10) : la liste est bornée, avec
        // sa propre barre de défilement (déclaré en XAML).
        // ItemsSource posé avant le branchement des handlers
        // (même ordre que l'ancienne construction : poser
        // ItemsSource ne doit pas déclencher SelectionChanged).
        if (_comboPolice != null)
        {
            _comboPolice.ItemsSource =
                Fonts.SystemFontFamilies.OrderBy(f => f.Source).ToList();
            _comboPolice.SelectionChanged += ComboPolice_SelectionChanged;
            _comboPolice.DropDownOpened += Combo_DropDownOpened;
        }

        // Taille : liste + saisie libre (IsEditable déclaré en XAML).
        if (_comboTaille != null)
        {
            _comboTaille.ItemsSource = TaillesPolice.ToList();
            _comboTaille.SelectionChanged += ComboTaille_SelectionChanged;
            _comboTaille.LostFocus += ComboTaille_LostFocus;
            _comboTaille.DropDownOpened += Combo_DropDownOpened;
        }

        if (_btnGras != null) _btnGras.Click += BtnGras_Click;
        if (_btnItalique != null) _btnItalique.Click += BtnItalique_Click;
        if (_btnSouligne != null) _btnSouligne.Click += BtnSouligne_Click;
        if (_btnBarre != null) _btnBarre.Click += BtnBarre_Click;
        if (_btnCouleurTexte != null)
        {
            _btnCouleurTexte.Click += BtnCouleurTexte_Click;
            _btnCouleurTexte.PreviewMouseLeftButtonDown += BoutonCouleur_PreviewMouseLeftButtonDown;
            _btnCouleurTexte.PreviewMouseLeftButtonUp += BoutonCouleur_PreviewMouseLeftButtonUp;
        }
        if (_btnSurligneur != null)
        {
            _btnSurligneur.Click += BtnSurligneur_Click;
            _btnSurligneur.PreviewMouseLeftButtonDown += BoutonCouleur_PreviewMouseLeftButtonDown;
            _btnSurligneur.PreviewMouseLeftButtonUp += BoutonCouleur_PreviewMouseLeftButtonUp;
        }
        if (_btnAlignGauche != null) _btnAlignGauche.Click += BtnAlignGauche_Click;
        if (_btnAlignCentre != null) _btnAlignCentre.Click += BtnAlignCentre_Click;
        if (_btnAlignDroite != null) _btnAlignDroite.Click += BtnAlignDroite_Click;
        if (_btnAlignJustifie != null) _btnAlignJustifie.Click += BtnAlignJustifie_Click;
        if (_btnPuces != null) _btnPuces.Click += BtnPuces_Click;
        if (_btnNumeros != null) _btnNumeros.Click += BtnNumeros_Click;
        if (_btnAnnuler != null) _btnAnnuler.Click += BtnAnnuler_Click;
        if (_btnRetablir != null) _btnRetablir.Click += BtnRetablir_Click;
        if (_btnEffacer != null) _btnEffacer.Click += BtnEffacer_Click;
        if (_btnRecherche != null) _btnRecherche.Click += BtnRecherche_Click;
        if (_btnBasculeApercu != null) _btnBasculeApercu.Click += BtnBasculeApercu_Click;

        // Bascules via UIA (correctif 2026-12-04) : le Toggle()
        // d'automatisation appelle OnToggle (Checked/Unchecked)
        // sans lever Click — les lecteurs d'écran basculaient
        // l'état sans appliquer le formatage. Checked/Unchecked
        // planifient l'action en différé ; le Click souris/clavier
        // marque son passage et annule le différé (pas de double
        // application). PoserCoche passe sous _majBarre : ignoré.
        BrancherBasculeUIA(_btnGras);
        BrancherBasculeUIA(_btnItalique);
        BrancherBasculeUIA(_btnSouligne);
        BrancherBasculeUIA(_btnBarre);
        BrancherBasculeUIA(_btnSurligneur);
        BrancherBasculeUIA(_btnAlignGauche);
        BrancherBasculeUIA(_btnAlignCentre);
        BrancherBasculeUIA(_btnAlignDroite);
        BrancherBasculeUIA(_btnAlignJustifie);
        BrancherBasculeUIA(_btnPuces);
        BrancherBasculeUIA(_btnNumeros);
        BrancherBasculeUIA(_btnBasculeApercu);

        CreerPopupsBarre();

        // Placement initial : les parties sont déjà enfants du
        // panneau (template frais), dans l'ordre déclaré ; on
        // pose l'alignement et la visibilité comme l'ancienne
        // construction, puis le débordement remesurera au Loaded.
        // Bascule Source/Aperçu (v58) : hors mode Markdown, elle
        // reste cachée et hors des panneaux (RefreshDebordement
        // la ré-épingle dès que le mode Markdown est actif).
        foreach (FrameworkElement item in _barreItems)
        {
            item.HorizontalAlignment = HorizontalAlignment.Left;
            if (item == _btnBasculeApercu && !_basculeMarkdownVisible)
            {
                _toolbarPanel?.Children.Remove(item);
                item.Visibility = Visibility.Collapsed;
                continue;
            }
            item.Visibility = Visibility.Visible;
        }
        if (_toolbarPanel != null) _toolbarPanel.SizeChanged += PanneauBarre_SizeChanged;

        _barreBranchee = true;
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

    // Décâble les parties du template précédent avant de les
    // remplacer (réapplication du template) : les anciennes
    // instances sont abandonnées avec l'ancien arbre, mais on
    // se désabonne explicitement, comme pour _innerBox et
    // _hamburgerBtn, pour qu'aucun handler ne survive à son
    // instance. Les popups, elles, survivent (voir
    // CreerPopupsBarre) : leurs handlers restent branchés.
    private void DesabonnerBarreOutils()
    {
        if (_toolbarPanel != null) _toolbarPanel.SizeChanged -= PanneauBarre_SizeChanged;
        if (_comboPolice != null)
        {
            _comboPolice.SelectionChanged -= ComboPolice_SelectionChanged;
            _comboPolice.DropDownOpened -= Combo_DropDownOpened;
        }
        if (_comboTaille != null)
        {
            _comboTaille.SelectionChanged -= ComboTaille_SelectionChanged;
            _comboTaille.LostFocus -= ComboTaille_LostFocus;
            _comboTaille.DropDownOpened -= Combo_DropDownOpened;
        }
        if (_btnGras != null) _btnGras.Click -= BtnGras_Click;
        if (_btnItalique != null) _btnItalique.Click -= BtnItalique_Click;
        if (_btnSouligne != null) _btnSouligne.Click -= BtnSouligne_Click;
        if (_btnBarre != null) _btnBarre.Click -= BtnBarre_Click;
        if (_btnCouleurTexte != null)
        {
            _btnCouleurTexte.Click -= BtnCouleurTexte_Click;
            _btnCouleurTexte.PreviewMouseLeftButtonDown -= BoutonCouleur_PreviewMouseLeftButtonDown;
            _btnCouleurTexte.PreviewMouseLeftButtonUp -= BoutonCouleur_PreviewMouseLeftButtonUp;
        }
        if (_btnSurligneur != null)
        {
            _btnSurligneur.Click -= BtnSurligneur_Click;
            _btnSurligneur.PreviewMouseLeftButtonDown -= BoutonCouleur_PreviewMouseLeftButtonDown;
            _btnSurligneur.PreviewMouseLeftButtonUp -= BoutonCouleur_PreviewMouseLeftButtonUp;
        }
        if (_btnAlignGauche != null) _btnAlignGauche.Click -= BtnAlignGauche_Click;
        if (_btnAlignCentre != null) _btnAlignCentre.Click -= BtnAlignCentre_Click;
        if (_btnAlignDroite != null) _btnAlignDroite.Click -= BtnAlignDroite_Click;
        if (_btnAlignJustifie != null) _btnAlignJustifie.Click -= BtnAlignJustifie_Click;
        if (_btnPuces != null) _btnPuces.Click -= BtnPuces_Click;
        if (_btnNumeros != null) _btnNumeros.Click -= BtnNumeros_Click;
        if (_btnAnnuler != null) _btnAnnuler.Click -= BtnAnnuler_Click;
        if (_btnRetablir != null) _btnRetablir.Click -= BtnRetablir_Click;
        if (_btnEffacer != null) _btnEffacer.Click -= BtnEffacer_Click;
        if (_btnRecherche != null) _btnRecherche.Click -= BtnRecherche_Click;
        if (_btnBasculeApercu != null) _btnBasculeApercu.Click -= BtnBasculeApercu_Click;
        DecablerBasculeUIA(_btnGras);
        DecablerBasculeUIA(_btnItalique);
        DecablerBasculeUIA(_btnSouligne);
        DecablerBasculeUIA(_btnBarre);
        DecablerBasculeUIA(_btnSurligneur);
        DecablerBasculeUIA(_btnAlignGauche);
        DecablerBasculeUIA(_btnAlignCentre);
        DecablerBasculeUIA(_btnAlignDroite);
        DecablerBasculeUIA(_btnAlignJustifie);
        DecablerBasculeUIA(_btnPuces);
        DecablerBasculeUIA(_btnNumeros);
        DecablerBasculeUIA(_btnBasculeApercu);
    }

    // Les 19 parties interactives de la barre (2 combos +
    // 17 boutons), nullables : une partie absente du template
    // consommateur vaut null.
    private FrameworkElement?[] PartiesBarre() => new FrameworkElement?[]
    {
        _comboPolice, _comboTaille,
        _btnGras, _btnItalique, _btnSouligne, _btnBarre,
        _btnCouleurTexte, _btnSurligneur,
        _btnAlignGauche, _btnAlignCentre, _btnAlignDroite, _btnAlignJustifie,
        _btnPuces, _btnNumeros,
        _btnAnnuler, _btnRetablir, _btnEffacer,
        _btnRecherche, _btnBasculeApercu
    };

    // Collecte les éléments gérés de la barre : les parties
    // PART_* reconnues qui sont enfants directs de
    // PART_ToolbarPanel, dans l'ordre déclaré du template
    // (l'ordre du panneau à l'application du template). Le
    // débordement déplace ces éléments, et eux seuls, entre le
    // panneau et le menu hamburger ; un élément étranger
    // déclaré dans le panneau par un template consommateur
    // n'est ni déplacé ni retiré (sa largeur n'est pas mesurée
    // par le débordement : elle reste à la charge du
    // consommateur). Une partie déclarée hors du panneau est
    // câblée (handlers, états, infobulles) mais hors
    // débordement et hors activation par mode d'affichage.
    private void CollecterItemsBarre()
    {
        _barreItems.Clear();
        _ordrePanneau.Clear();
        _separateurs.Clear();
        var separateurs = new HashSet<FrameworkElement>();
        for (int i = 1; i <= 7; i++)
        {
            if (GetTemplateChild($"PART_Separateur{i}") is Border separateur)
                separateurs.Add(separateur);
        }
        if (_toolbarPanel == null) return;
        var reconnus = new HashSet<FrameworkElement>(separateurs);
        foreach (FrameworkElement? partie in PartiesBarre())
        {
            if (partie != null) reconnus.Add(partie);
        }
        foreach (UIElement enfant in _toolbarPanel.Children)
        {
            _ordrePanneau.Add(enfant);
            if (enfant is FrameworkElement element && reconnus.Contains(element))
            {
                _barreItems.Add(element);
                if (separateurs.Contains(element)) _separateurs.Add(element);
            }
        }
    }

    // Popups de la barre (recherche, couleur du texte,
    // surligneur) : construites en code, une seule fois, et
    // conservées d'une réapplication du template à l'autre
    // (état du picker, texte de recherche). Frontière du lot
    // 5F : leur contenu (ColorPickerCustom, champ de
    // recherche) et leurs règles d'ouverture/fermeture
    // (StaysOpen, focus différé, finalisation à la fermeture)
    // restent en code ; seul leur ancrage suit les parties
    // (CiblePopup repose la cible à chaque ouverture, comme
    // avant). À la réapplication, on repose la cible initiale
    // sur la nouvelle instance du bouton.
    private void CreerPopupsBarre()
    {
        if (!_popupsBarreCreees)
        {
            // Popup de recherche (v53, P9).
            CreerPopupRecherche();

            // Popups de couleur (ColorPickerCustom de la librairie, règle 8 de Samuel).
            _popupCouleurTexte = CreerPopupCouleur(
                _btnCouleurTexte, Media.Colors.Black,
                c => AppliquerCouleurTexte(c), out _pickerCouleurTexte);
            _popupSurligneur = CreerPopupCouleur(
                _btnSurligneur, Media.Colors.Yellow,
                c => AppliquerSurligneur(c), out _pickerSurligneur);
            _popupsBarreCreees = true;
            return;
        }
        if (_popupRecherche != null) _popupRecherche.PlacementTarget = _btnRecherche;
        if (_popupCouleurTexte != null) _popupCouleurTexte.PlacementTarget = _btnCouleurTexte;
        if (_popupSurligneur != null) _popupSurligneur.PlacementTarget = _btnSurligneur;
    }

    // Handlers des boutons de la barre : mêmes corps que les
    // anciennes lambdas de construction, en méthodes nommées
    // pour pouvoir se désabonner à la réapplication du template.
    // Dernier bouton bascule ayant reçu un vrai Click (souris ou
    // clavier) : son Checked/Unchecked différé est annulé.
    private Controls.Primitives.ToggleButton? _basculeClicRecu;

    private void BrancherBasculeUIA(Controls.Primitives.ToggleButton? bouton)
    {
        if (bouton == null) return;
        bouton.Checked += Bascule_CheckedUnchecked;
        bouton.Unchecked += Bascule_CheckedUnchecked;
        bouton.Click += Bascule_ClickMarqueur;
    }

    private void DecablerBasculeUIA(Controls.Primitives.ToggleButton? bouton)
    {
        if (bouton == null) return;
        bouton.Checked -= Bascule_CheckedUnchecked;
        bouton.Unchecked -= Bascule_CheckedUnchecked;
        bouton.Click -= Bascule_ClickMarqueur;
    }

    private void Bascule_ClickMarqueur(object sender, RoutedEventArgs e)
    {
        if (sender is Controls.Primitives.ToggleButton bouton) _basculeClicRecu = bouton;
    }

    // Bascules UIA en attente par bouton (coalescence,
    // optimisation 2026-12-04, TXT-10) : chaque Checked/Unchecked
    // planifiait son propre callback Render — 1 800 callbacks
    // pour 200 rondes de martelage, chacun appliquant la mise
    // en forme et levant TextChanged. On compte les bascules en
    // attente par bouton et on n'exécute que la parité (les
    // bascules sont des inversions : deux = retour à l'état
    // initial, aucun rendu intermédiaire n'a lieu entre elles
    // puisque tout se joue avant le prochain Render). Les
    // alignements, idempotents, s'appliquent une fois. Le
    // marqueur de clic réel annule toujours le différé (le
    // Click a déjà appliqué l'action en synchrone).
    private readonly Dictionary<Controls.Primitives.ToggleButton, int> _basculesEnAttente = new();

    private void Bascule_CheckedUnchecked(object sender, RoutedEventArgs e)
    {
        if (_majBarre || sender is not Controls.Primitives.ToggleButton bouton) return;
        int enAttente = _basculesEnAttente.TryGetValue(bouton, out int n) ? n + 1 : 1;
        _basculesEnAttente[bouton] = enAttente;
        if (enAttente > 1) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
        {
            int compte = _basculesEnAttente.TryGetValue(bouton, out int c) ? c : 0;
            _basculesEnAttente.Remove(bouton);
            if (ReferenceEquals(_basculeClicRecu, bouton))
            {
                _basculeClicRecu = null;
                return;
            }
            bool impair = compte % 2 == 1;
            if (bouton == _btnGras) { if (impair) BasculerGras(); }
            else if (bouton == _btnItalique) { if (impair) BasculerItalique(); }
            else if (bouton == _btnSouligne) { if (impair) BasculerSouligne(); }
            else if (bouton == _btnBarre) { if (impair) BasculerBarre(); }
            else if (bouton == _btnSurligneur) { if (impair) BasculerSurligneur(); }
            else if (bouton == _btnAlignGauche) AppliquerAlignement(TextAlignment.Left);
            else if (bouton == _btnAlignCentre) AppliquerAlignement(TextAlignment.Center);
            else if (bouton == _btnAlignDroite) AppliquerAlignement(TextAlignment.Right);
            else if (bouton == _btnAlignJustifie) AppliquerAlignement(TextAlignment.Justify);
            else if (bouton == _btnPuces) { if (impair) BasculerPuces(); }
            else if (bouton == _btnNumeros) { if (impair) BasculerNumeros(); }
            else if (bouton == _btnBasculeApercu) { if (impair) MarkdownPreview = !MarkdownPreview; }
        }));
    }

    private void BtnGras_Click(object sender, RoutedEventArgs e) => BasculerGras();

    private void BtnItalique_Click(object sender, RoutedEventArgs e) => BasculerItalique();

    private void BtnSouligne_Click(object sender, RoutedEventArgs e) => BasculerSouligne();

    private void BtnBarre_Click(object sender, RoutedEventArgs e) => BasculerBarre();

    // Boutons couleur uniques (2026-12-04, demandes de Samuel) :
    // un seul bouton par couleur, deux zones — la principale
    // applique la couleur courante d'un clic (surligneur en
    // bascule, comme gras/italique : réappliquer la même couleur
    // la retire), la zone chevron (15 derniers pixels) ouvre la
    // palette. La zone est tranchée à la position du
    // relâchement et consommée au Click ; au clavier, pas de
    // souris donc zone principale.
    private static bool ZoneChevron(Point position, double largeur)
        => position.X >= largeur - 13;

    private void BoutonCouleur_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _boutonCouleurPresse = sender as FrameworkElement;
        _clicZoneChevron = false;
    }

    private void BoutonCouleur_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement bouton
            || !ReferenceEquals(bouton, _boutonCouleurPresse)) return;
        _boutonCouleurPresse = null;
        Point position = Mouse.GetPosition(bouton);
        bool dedans = position.X >= 0 && position.X <= bouton.ActualWidth
            && position.Y >= 0 && position.Y <= bouton.ActualHeight;
        _clicZoneChevron = dedans && ZoneChevron(position, bouton.ActualWidth);
    }

    private bool ConsommerZoneChevron()
    {
        bool chevron = _clicZoneChevron;
        _clicZoneChevron = false;
        return chevron;
    }

    private void BtnCouleurTexte_Click(object sender, RoutedEventArgs e)
    {
        if (ConsommerZoneChevron()) BasculerPopupCouleurTexte();
        else AppliquerCouleurTexteDirecte();
    }

    private void BtnSurligneur_Click(object sender, RoutedEventArgs e)
    {
        if (ConsommerZoneChevron()) BasculerPopupSurligneur();
        else BasculerSurligneur();
    }

    // Surligneur en bascule : sélection déjà surlignée
    // uniformément de la couleur courante -> fond retiré ;
    // sinon (aucun fond, autre couleur, mixte) -> couleur
    // courante appliquée. Curseur seul : la bascule règle la
    // mise en forme du prochain texte tapé.
    private void BasculerSurligneur()
    {
        if (_innerBox == null) return;
        FermerPopupsCouleur();
        object actuel = _innerBox.Selection.GetPropertyValue(TextElement.BackgroundProperty);
        bool deja = actuel is SolidColorBrush pinceau && pinceau.Color == _dernierSurligneur;
        _innerBox.Selection.ApplyPropertyValue(
            TextElement.BackgroundProperty,
            deja ? null : PinceauHelper.Gele(_dernierSurligneur));
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    // Couleur de texte directe : applique la dernière couleur
    // choisie sans ouvrir la palette (pas de bascule : retirer
    // une couleur de texte n'a pas d'équivalent Word).
    private void AppliquerCouleurTexteDirecte()
    {
        if (_innerBox == null) return;
        FermerPopupsCouleur();
        _innerBox.Selection.ApplyPropertyValue(
            TextElement.ForegroundProperty, PinceauHelper.Gele(_derniereCouleurTexte));
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    private void BtnAlignGauche_Click(object sender, RoutedEventArgs e) => AppliquerAlignement(TextAlignment.Left);

    private void BtnAlignCentre_Click(object sender, RoutedEventArgs e) => AppliquerAlignement(TextAlignment.Center);

    private void BtnAlignDroite_Click(object sender, RoutedEventArgs e) => AppliquerAlignement(TextAlignment.Right);

    private void BtnAlignJustifie_Click(object sender, RoutedEventArgs e) => AppliquerAlignement(TextAlignment.Justify);

    private void BtnPuces_Click(object sender, RoutedEventArgs e) => BasculerPuces();

    private void BtnNumeros_Click(object sender, RoutedEventArgs e) => BasculerNumeros();

    private void BtnAnnuler_Click(object sender, RoutedEventArgs e)
    {
        _innerBox?.Undo();
        RefreshBarreOutils();
    }

    private void BtnRetablir_Click(object sender, RoutedEventArgs e)
    {
        _innerBox?.Redo();
        RefreshBarreOutils();
    }

    private void BtnEffacer_Click(object sender, RoutedEventArgs e)
    {
        ClearFormatting();
        RefreshBarreOutils();
    }

    private void BtnRecherche_Click(object sender, RoutedEventArgs e) => BasculerPopupRecherche();

    // Bascule Markdown (v53, P8) : le clic inverse
    // MarkdownPreview ; l'état coché suit la propriété
    // (RefreshBarreOutils).
    private void BtnBasculeApercu_Click(object sender, RoutedEventArgs e)
    {
        MarkdownPreview = !MarkdownPreview;
    }

    // Popup de couleur : un ColorPickerCustom dans un cadre arrondi.
    // Le picker applique la couleur dès qu'elle change (clic sur une
    // pastille, curseur, champ Hex) ; la Popup se ferme au clic dehors.
    private Controls.Primitives.Popup CreerPopupCouleur(
        FrameworkElement? cible, Media.Color initiale,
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
        // Choix explicite de la couleur déjà courante (correctif
        // 2026-12-04) : cliquer la pastille jaune quand le
        // surligneur est déjà jaune ne change pas SelectedColor,
        // donc ColorChanged ne se déclenche pas et rien ne
        // s'appliquait (« je veux surligner, ça fonctionne pas »).
        // ColorConfirmed couvre le choix explicite (pastille,
        // Hex) même sans changement de valeur ; l'application
        // est idempotente, le doublon avec ColorChanged est sans
        // effet visible.
        picker.ColorConfirmed += (s, e) =>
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
        popup.Opened += PopupCouleur_Opened;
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
    // Ancrage partagé (v59, Lot 2A) : PopupAnchorHelper
    // (Common.cs) généralise l'ancienne CiblePopup — bouton
    // préféré seulement s'il vit encore dans le panneau de la
    // barre, sinon le hamburger, sinon le cadre, sinon ce
    // contrôle. Même décision, un seul endroit.
    private FrameworkElement CiblePopup(FrameworkElement? bouton)
    {
        return PopupAnchorHelper.ChoisirCible(
            bouton, _toolbarPanel, _hamburgerBtn, _toolbarBorder) ?? this;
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
    // Fermeture des popups de couleur au clic extérieur
    // (2026-12-04, demande de Samuel) : les popups restent
    // StaysOpen=true (v53, P10 : à false, la popup parente
    // avalait les clics sur les pastilles du ColorPicker), donc
    // la fermeture extérieure est manuelle — surveillance des
    // PreviewMouseDown de la fenêtre pendant qu'une popup de
    // couleur est ouverte, test par bornes écran (popup, palette
    // interne du picker, boutons couleur exclus pour laisser la
    // bascule au Click). Échap ferme aussi.
    private void PopupCouleur_Opened(object? sender, EventArgs e)
    {
        if (_fenetreSuiviPopups != null) return;
        _fenetreSuiviPopups = Window.GetWindow(this);
        if (_fenetreSuiviPopups == null) return;
        _fenetreSuiviPopups.AddHandler(UIElement.PreviewMouseDownEvent,
            new MouseButtonEventHandler(Fenetre_PreviewMouseDownPopups), true);
        _fenetreSuiviPopups.AddHandler(UIElement.PreviewKeyDownEvent,
            new KeyEventHandler(Fenetre_PreviewKeyDownPopups), true);
    }

    private void DetacherSuiviPopups()
    {
        if (_fenetreSuiviPopups == null) return;
        _fenetreSuiviPopups.RemoveHandler(UIElement.PreviewMouseDownEvent,
            new MouseButtonEventHandler(Fenetre_PreviewMouseDownPopups));
        _fenetreSuiviPopups.RemoveHandler(UIElement.PreviewKeyDownEvent,
            new KeyEventHandler(Fenetre_PreviewKeyDownPopups));
        _fenetreSuiviPopups = null;
    }

    private void Fenetre_PreviewMouseDownPopups(object sender, MouseButtonEventArgs e)
    {
        if (_fenetreSuiviPopups == null) return;
        Point point = _fenetreSuiviPopups.PointToScreen(e.GetPosition(_fenetreSuiviPopups));
        FermerPopupsSiClicExterieur(point);
    }

    private void Fenetre_PreviewKeyDownPopups(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        // Échap = annuler, comme dans le ColorPicker : si une
        // palette interne est ouverte, on annule son choix
        // (restaure la couleur d'ouverture) avant de fermer —
        // fermer directement confirmerait les changements faits
        // aux curseurs. Focus dans la palette : son propre Échap
        // (fenêtre séparée) a déjà annulé, ce handler ne reçoit
        // que les Échap de la fenêtre principale.
        AnnulerPaletteInterne(_popupCouleurTexte);
        AnnulerPaletteInterne(_popupSurligneur);
        FermerPopupsCouleur();
    }

    private static void AnnulerPaletteInterne(Controls.Primitives.Popup? popup)
    {
        if (popup?.IsOpen == true
            && popup.Child is Border cadre && cadre.Child is ColorPickerCustom picker
            && picker.IsDropDownOpen)
            picker.AnnulerChoix();
    }

    // Ferme chaque popup de couleur ouverte dont les bornes (et
    // celles de la palette interne de son picker) ne contiennent
    // pas le point écran. Les boutons couleur sont exclus : leur
    // Click bascule la popup lui-même.
    private void FermerPopupsSiClicExterieur(Point pointEcran)
    {
        if (PointDansBoutonCouleur(pointEcran)) return;
        FermerPopupSiExterieur(_popupCouleurTexte, pointEcran);
        FermerPopupSiExterieur(_popupSurligneur, pointEcran);
    }

    private bool PointDansBoutonCouleur(Point pointEcran)
    {
        return (BornesEcran(_btnCouleurTexte)?.Contains(pointEcran) ?? false)
            || (BornesEcran(_btnSurligneur)?.Contains(pointEcran) ?? false);
    }

    private void FermerPopupSiExterieur(Controls.Primitives.Popup? popup, Point pointEcran)
    {
        if (popup?.IsOpen != true) return;
        if (BornesEcran(popup.Child as FrameworkElement)?.Contains(pointEcran) == true) return;
        // Palette interne du ColorPicker (sa propre Popup) : un
        // clic sur une pastille est intérieur.
        if (popup.Child is Border cadre && cadre.Child is ColorPickerCustom picker
            && picker.IsDropDownOpen)
        {
            Controls.Primitives.Popup? palette = TrouverPopupDescendante(picker);
            if (BornesEcran(palette?.Child as FrameworkElement)?.Contains(pointEcran) == true) return;
        }
        popup.IsOpen = false;
    }

    private static Controls.Primitives.Popup? TrouverPopupDescendante(DependencyObject racine)
    {
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is Controls.Primitives.Popup popup) return popup;
            Controls.Primitives.Popup? trouvee = TrouverPopupDescendante(enfant);
            if (trouvee != null) return trouvee;
        }
        return null;
    }

    // Bornes écran d'un élément, null s'il n'est pas connecté à
    // l'écran (garde VIE-02 : jamais de PointToScreen sur un
    // visuel déconnecté).
    private static Rect? BornesEcran(FrameworkElement? element)
    {
        if (element == null || !element.IsVisible) return null;
        if (PresentationSource.FromVisual(element) == null) return null;
        Point coin = element.PointToScreen(new Point(0, 0));
        return new Rect(coin, new Size(element.ActualWidth, element.ActualHeight));
    }

    private void PopupCouleur_Closed(object? sender, EventArgs e)
    {
        if ((_popupCouleurTexte?.IsOpen ?? false) == false
            && (_popupSurligneur?.IsOpen ?? false) == false)
            DetacherSuiviPopups();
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

    // Icônes de la barre : déclarées en XAML dans le template
    // (lot 5F) — formes géométriques et lettres, Fill / Stroke
    // liés au Foreground du bouton englobant (AncestorType
    // ButtonBase), barres de couleur PART_BarreCouleurTexte /
    // PART_BarreSurligneur repeintes par RefreshBarreOutils et
    // AppliquerCouleurTexte / AppliquerSurligneur.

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
    // le branchement de la barre et au changement d'un DP Toolbar*,
    // plus à chaque frappe (avant, chaque touche refaisait des
    // ClearValue et des retraits de ressources sur tous les
    // boutons — invalidations en cascade, lag à la frappe).
    private void AppliquerStylesBarre()
    {
        if (!_barreBranchee) return;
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
    // Rafraîchissement de la barre coalescé (optimisation
    // 2026-12-04, TXT-08/10) : RefreshBarreOutils est appelée à
    // chaque frappe (TextChanged + SelectionChanged, soit ~2×
    // par caractère) et relit ~9 propriétés de sélection. On la
    // planifie une seule fois par cycle de Dispatcher, à
    // priorité Render : une rafale de frappes sans pompe ne
    // paie qu'un seul rafraîchissement, et l'état affiché reste
    // juste avant le prochain rendu (les lectures après
    // PomperAsync, priorité Background, voient l'état à jour).
    private bool _barreRafraichissementPlanifie;
    // États de barre périmés pendant qu'elle était masquée
    // (ShowToolbar=false) : recalculés à sa réapparition
    // (2026-12-04, round 3).
    private bool _barreSale;

    private void ToolbarBorder_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_barreSale && _toolbarBorder?.Visibility == Visibility.Visible)
        {
            _barreSale = false;
            RefreshBarreOutils();
        }
    }

    private void RefreshBarreOutils()
    {
        if (!_barreBranchee || _innerBox == null) return;
        if (_barreRafraichissementPlanifie) return;
        _barreRafraichissementPlanifie = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, () =>
        {
            _barreRafraichissementPlanifie = false;
            RefreshBarreOutilsImmediate();
        });
    }

    private void RefreshBarreOutilsImmediate()
    {
        if (!_barreBranchee || _innerBox == null) return;
        // Barre masquée (ShowToolbar=false) : les états sont
        // recalculés à sa réapparition (IsVisibleChanged) ;
        // les recalculer à chaque frappe d'un champ sans
        // barre visible est du travail perdu (2026-12-04).
        if (_toolbarBorder != null && _toolbarBorder.Visibility != Visibility.Visible)
        {
            _barreSale = true;
            return;
        }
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
            // Surligneur coché quand la sélection porte déjà la
            // couleur courante (même règle que la bascule).
            PoserCoche(_btnSurligneur, sel.GetPropertyValue(TextElement.BackgroundProperty)
                is SolidColorBrush fond && fond.Color == _dernierSurligneur);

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
    // leurs propres textes ; les textes vivent dans la table
    // partagée StringTable (Common.cs, v59, Lot 2A).
    // Hors des 4 langues, les textes retombent en anglais et le
    // correcteur garde la Language héritée telle quelle
    // (Samuel, 2026-12-01).





    // Texte d'interface dans la langue effective : table
    // embarquée choisie par LanguageResolver (UiLanguage, sinon
    // Language héritée ; hors fr/de/es -> anglais), sinon le
    // repli anglais du site d'appel si la clé est absente.
    private string TexteLangue(string cle, string repliAnglais)
    {
        // Table partagée (v59, Lot 2A) : StringTable (Common.cs)
        // porte les textes FR/EN/DE/ES des trois contrôles à
        // textes embarqués ; résolution et replis inchangés.
        return StringTable.Get(cle, repliAnglais, UiLanguage, Language.IetfLanguageTag);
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
    // titres de la popup de recherche. Appelé au branchement de la
    // barre et à chaque changement de langue (RefreshLangueUi).
    private void RefreshTextesBarreOutils()
    {
        if (_comboPolice != null) _comboPolice.ToolTip = TexteLangue("RichTextBox_Toolbar_Font", "Font");
        if (_comboTaille != null) _comboTaille.ToolTip = TexteLangue("RichTextBox_Toolbar_Size", "Size");
        if (_btnGras != null) _btnGras.ToolTip = TexteLangue("RichTextBox_Toolbar_Bold", "Bold");
        if (_btnItalique != null) _btnItalique.ToolTip = TexteLangue("RichTextBox_Toolbar_Italic", "Italic");
        if (_btnSouligne != null) _btnSouligne.ToolTip = TexteLangue("RichTextBox_Toolbar_Underline", "Underline");
        if (_btnBarre != null) _btnBarre.ToolTip = TexteLangue("RichTextBox_Toolbar_Strikethrough", "Strikethrough");
        if (_btnCouleurTexte != null) _btnCouleurTexte.ToolTip = TexteLangue("RichTextBox_Toolbar_TextColor", "Text color (chevron: choose color)");
        if (_btnSurligneur != null) _btnSurligneur.ToolTip = TexteLangue("RichTextBox_Toolbar_Highlight", "Highlight (chevron: choose color)");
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
        if (!_barreBranchee) return;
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
        // (voir le template XAML) — elle ne depend que de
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
        // Cible directe (2026-12-04, VAL-34) : l'ancienne boucle
        // LineUp/LineDown lisait VerticalOffset après chaque pas
        // — en défilement physique, l'offset ne reflète le pas
        // qu'à la passe de layout suivante : la boucle cassait
        // après un pas, l'appelant relayait à la page, et les
        // deux défilaient (double défilement). Même calcul que
        // WheelScrollHelper.ScrollInnerList (RA5.8) : cible
        // bornée en une fois, Handled seulement si on a bougé.
        double pasLigne = scroll.CanContentScroll ? 1.0 : 16.0;
        double cible = WheelScrollHelper.OffsetCible(
            scroll.VerticalOffset, scroll.ScrollableHeight, e.Delta,
            SystemParameters.WheelScrollLines, pasLigne);
        if (cible == scroll.VerticalOffset) return false;
        scroll.ScrollToVerticalOffset(cible);
        e.Handled = true;
        return true;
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

    // Focus orphelin (audit 2026-12-05, famille VAL-25) : les
    // boutons relégués au menu hamburger tiennent le focus
    // clavier pendant l'ouverture ; fermé avec le focus dedans
    // (bascule hamburger, fermeture programmatique avant
    // l'ouverture d'une autre popup), il retombe à null. On
    // rend le focus à la boîte active dans ce seul cas ; les
    // chemins qui focalisent ensuite (recherche, couleurs)
    // posent leur propre focus après.
    private void OverflowPopup_Closed(object? sender, EventArgs e)
    {
        if (Keyboard.FocusedElement == null && IsEnabled)
        {
            if (MarkdownPreview) _previewBox?.Focus();
            else _innerBox?.Focus();
        }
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
        // Focus orphelin (audit 2026-12-05, famille VAL-25) : le
        // champ de recherche tient le focus clavier pendant
        // l'ouverture ; à la fermeture (Échap, clic extérieur,
        // bascule), l'élément focalisé est déconnecté et le
        // focus retombe à null — l'utilisateur ne peut plus
        // taper dans l'éditeur sans cliquer. On rend le focus à
        // la boîte active dans ce seul cas.
        _popupRecherche.Closed += (s, e) =>
        {
            if (Keyboard.FocusedElement == null && IsEnabled)
            {
                if (MarkdownPreview) _previewBox?.Focus();
                else _innerBox?.Focus();
            }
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
        if (!_barreBranchee) return;

        bool basculeEpinglee = _basculeMarkdownVisible && _btnBasculeApercu != null;

        // Tout remettre dans la barre, on remesure depuis zéro
        // (sauf la bascule hors mode Markdown : cachée, exclue).
        // Retrait ciblé (lot 5F) : on retire les éléments gérés
        // des deux panneaux, sans toucher à un élément étranger
        // qu'un template consommateur aurait déclaré dans le
        // panneau. Avec le template par défaut, les panneaux ne
        // contiennent que les éléments gérés : même résultat que
        // les anciens Children.Clear().
        foreach (FrameworkElement item in _barreItems)
        {
            _toolbarPanel.Children.Remove(item);
            _overflowPanel.Children.Remove(item);
        }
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

        // Mesure unique de chaque élément (hors bascule).
        var largeurs = new Dictionary<FrameworkElement, double>();
        double totalAutres = 0;
        foreach (FrameworkElement item in _barreItems)
        {
            if (item == _btnBasculeApercu) continue;
            item.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double largeur = item.DesiredSize.Width + item.Margin.Left + item.Margin.Right;
            largeurs[item] = largeur;
            totalAutres += largeur;
        }

        // Deux passes (correctif 2026-12-04) : si tout tient dans
        // la barre sans hamburger, aucune réserve n'est soustraite
        // (avant, les 44 px réservés en permanence faisaient
        // déborder le dernier séparateur à 900 px et le hamburger
        // apparaissait pour un séparateur masqué). Sinon, la
        // réserve hamburger (28 + marges) stabilise la mesure.
        double dispoAutres;
        if (totalAutres + reserveBascule <= _toolbarBorder.ActualWidth - 8)
        {
            dispoAutres = totalAutres;
        }
        else
        {
            double dispo = _toolbarBorder.ActualWidth - 44;
            if (dispo < 40) dispo = 40;
            dispoAutres = dispo - reserveBascule;
            if (dispoAutres < 0) dispoAutres = 0;
        }

        double cumule = 0;
        bool deborde = false;
        foreach (FrameworkElement item in _barreItems)
        {
            if (item == _btnBasculeApercu) continue; // épinglée ou exclue, déjà placée
            double largeur = largeurs[item];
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

        // Un débordement composé uniquement de séparateurs ne
        // justifie pas le hamburger : ils reviennent dans la
        // barre (suffixe de _barreItems, l'ordre est gardé).
        bool resteReel = _overflowPanel.Children
            .OfType<FrameworkElement>().Any(i => !_separateurs.Contains(i));
        if (!resteReel)
        {
            foreach (FrameworkElement item in _overflowPanel.Children
                .OfType<FrameworkElement>().ToList())
            {
                _overflowPanel.Children.Remove(item);
                item.Visibility = Visibility.Visible;
                item.HorizontalAlignment = HorizontalAlignment.Left;
                _toolbarPanel.Children.Add(item);
            }
        }
        _hamburgerBtn.Visibility = resteReel
            ? Visibility.Visible
            : Visibility.Collapsed;

        // Ordre déclaré (correctif 2026-12-04, L5F-05) : les
        // retraits/ré-ajouts ci-dessus remettent les éléments
        // gérés en fin de panneau ; un élément étranger déclaré
        // par un template consommateur (jamais retiré) se
        // retrouvait donc en tête au lieu de sa place déclarée.
        // On réordonne chaque panneau selon l'ordre déclaré à
        // l'application du template ; la bascule épinglée reste
        // en fin de barre (contrat visuel v58), les éléments
        // ajoutés après coup (hors ordre déclaré) gardent leur
        // ordre relatif après les éléments déclarés.
        ReordonnerPanneau(_toolbarPanel, basculeEnFin: true);
        ReordonnerPanneau(_overflowPanel, basculeEnFin: false);
    }

    // Réordonne les enfants d'un panneau de barre selon
    // _ordrePanneau (ordre déclaré au template), sans changer
    // leur panneau : seuls les déplacements internes sont
    // faits. basculeEnFin : la bascule Source/Aperçu épinglée
    // est forcée en dernière position de la barre.
    private void ReordonnerPanneau(Panel panneau, bool basculeEnFin)
    {
        var presents = new HashSet<UIElement>();
        foreach (UIElement enfant in panneau.Children) presents.Add(enfant);
        var souhaite = new List<UIElement>(panneau.Children.Count);
        foreach (UIElement declare in _ordrePanneau)
        {
            if (presents.Contains(declare) && declare != _btnBasculeApercu)
                souhaite.Add(declare);
        }
        foreach (UIElement enfant in panneau.Children)
        {
            if (!souhaite.Contains(enfant) && enfant != _btnBasculeApercu)
                souhaite.Add(enfant);
        }
        if (_btnBasculeApercu != null && presents.Contains(_btnBasculeApercu))
        {
            if (basculeEnFin)
            {
                souhaite.Add(_btnBasculeApercu);
            }
            else
            {
                int rang = _ordrePanneau.IndexOf(_btnBasculeApercu);
                int position = souhaite.Count;
                for (int i = 0; i < souhaite.Count; i++)
                {
                    int rangI = _ordrePanneau.IndexOf(souhaite[i]);
                    if (rangI >= 0 && rang >= 0 && rangI > rang) { position = i; break; }
                }
                souhaite.Insert(position, _btnBasculeApercu);
            }
        }
        for (int i = 0; i < souhaite.Count; i++)
        {
            if (panneau.Children[i] != souhaite[i])
            {
                panneau.Children.Remove(souhaite[i]);
                panneau.Children.Insert(i, souhaite[i]);
            }
        }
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

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="RichTextBoxCustom"/> :
/// type Document, motif Text délégué au peer du RichTextBox
/// interne (le vrai document, sa sélection et ses plages). Avant
/// l'application du template, le peer force l'application (style
/// implicite résolu à la demande) ; DocumentRange ne lève que si
/// aucun style n'est résoluble.
/// </summary>
public class RichTextBoxCustomAutomationPeer : FrameworkElementAutomationPeer, ITextProvider
{
    /// <summary>Crée le peer pour le RichTextBox donné.</summary>
    public RichTextBoxCustomAutomationPeer(RichTextBoxCustom owner) : base(owner) { }

    private RichTextBoxCustom Controle => (RichTextBoxCustom)Owner;

    private ITextProvider? FournisseurInterne
    {
        get
        {
            // Un client UIA peut interroger le peer avant le premier
            // layout (template pas encore appliqué) : on applique le
            // template à la demande plutôt que de lever (crash
            // UIA-08). ApplyTemplate seul ne suffit pas sur un
            // contrôle détaché : FrameworkElement.ApplyTemplate ne
            // fait rien tant que TemplateInternal est null, et le
            // style de thème (qui pose Template) n'est appliqué qu'à
            // la connexion à l'arbre. On résout donc le style
            // implicite (celui que WPF appliquerait : ressources de
            // l'app, sinon Generic.xaml via DefaultStyleKey) et on
            // le pose comme Style seulement si aucun Style local
            // n'existe — un Style explicite du consommateur, posé
            // avant ou après, garde toujours la main.
            // Toute la résolution est gardée (audit 2026-12-05) :
            // un template consommateur brisé (StaticResource
            // manquante, élément qui lève à la construction) ne
            // doit pas faire lever le peer avec l'exception brute ;
            // l'échec est conservé et DocumentRange lève avec le
            // diagnostic complet de chaque maillon.
            try
            {
                if (Controle.BoiteInterneUIA == null)
                {
                    if (Controle.ReadLocalValue(FrameworkElement.StyleProperty)
                            == DependencyProperty.UnsetValue)
                    {
                        // Résolution du style (sources WPF relues au
                        // round 5) : TryFindResource(type) explicite
                        // descend jusqu'à SystemResources, qui sert le
                        // dictionnaire générique de l'assembly
                        // (SystemResources.FindDictionaryResource →
                        // LoadGenericDictionary) — seul le lookup de
                        // style IMPLICITE (FindImplicitStyleResource)
                        // s'arrête à l'app. Le style de thème est donc
                        // normalement trouvé dès la première branche ;
                        // le chargement pack URI reste un repli
                        // déterministe si le ThemeInfo de l'assembly
                        // hôte empêchait la résolution système.
                        Style? styleImplicite =
                            Controle.TryFindResource(typeof(RichTextBoxCustom)) as Style
                            ?? StyleThemeLibrairie();
                        if (styleImplicite != null)
                        {
                            Controle.Style = styleImplicite;
                            // Filet déterministe (UIA-08, round 4 encore
                            // en crash) : si le cache de style n'a pas
                            // alimenté TemplateInternal au moment de
                            // l'appel, ApplyTemplate reste un no-op.
                            // On pose alors le Template du style
                            // directement (valeur du setter Template) :
                            // TemplateInternal devient non-null à coup
                            // sûr et ApplyTemplate construit l'arbre.
                            // Le Style posé ci-dessus continue de
                            // fournir les autres setters.
                            if (Controle.BoiteInterneUIA == null
                                && Controle.ReadLocalValue(Control.TemplateProperty)
                                    == DependencyProperty.UnsetValue)
                            {
                                foreach (SetterBase sb in styleImplicite.Setters)
                                {
                                    if (sb is Setter setter
                                        && setter.Property == Control.TemplateProperty
                                        && setter.Value is ControlTemplate modele)
                                    {
                                        Controle.Template = modele;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                    _dernierApplyTemplate = Controle.ApplyTemplate();
                }
            }
            catch (Exception ex)
            {
                _erreurApplication = $"{ex.GetType().Name} : {ex.Message}";
                _dernierApplyTemplate = false;
            }
            if (Controle.BoiteInterneUIA is not { } boite)
                return null;
            RafraichirAdaptateurSiDocumentChange(boite);
            // Le fournisseur s'obtient par GetPattern(Text) sur
            // le peer natif, JAMAIS par cast du peer (round 5,
            // cause racine UIA-08 des rounds 1-4) :
            // RichTextBoxAutomationPeer (sources WPF) étend
            // TextAutomationPeer, qui n'implémente pas
            // ITextProvider — GetPattern(PatternInterface.Text)
            // rend un TextAdaptor séparé. Le cast direct
            // « peer as ITextProvider » rendait toujours null,
            // quel que soit l'état du template : les correctifs
            // template des rounds précédents traitaient un
            // maillon réel mais pas celui qui levait.
            return UIElementAutomationPeer.CreatePeerForElement(boite)?.GetPattern(PatternInterface.Text) as ITextProvider;
        }
    }

    // Adaptateur texte périmé après remplacement du Document
    // (audit 2026-12-05, maillon UIA-08 restant) : le setter
    // RichTextBox.Document de WPF remplace le TextContainer
    // (InitializeTextContainer), mais le peer natif met en cache
    // son TextAdaptor lié au conteneur de sa création et ne le
    // recrée que s'il est null — après un remplacement de
    // Document (pose externe de Text ou de Document, réapplication
    // du template), l'adaptateur lit l'ancien conteneur et rend
    // un texte périmé. Le RichTextBox de base a le même défaut ;
    // la librairie remplace le Document plus souvent (chaque pose
    // externe de Text différente), donc on force la recréation :
    // quand le Document observé change, on remet le champ privé
    // _textPattern du peer natif à null (GetPattern recrée
    // l'adaptateur sur le conteneur courant). Réflexion gardée :
    // si le champ est absent (autre version de WPF), on garde
    // l'adaptateur périmé, parité avec le RichTextBox de base.
    private FlowDocument? _documentVu;
    private static FieldInfo? _champTextPattern;
    private static bool _champTextPatternCherche;

    private void RafraichirAdaptateurSiDocumentChange(RichTextBox boite)
    {
        FlowDocument document = boite.Document;
        if (_documentVu == null)
        {
            _documentVu = document;
            return;
        }
        if (ReferenceEquals(_documentVu, document))
            return;
        _documentVu = document;
        try
        {
            AutomationPeer? peerInterne = UIElementAutomationPeer.CreatePeerForElement(boite);
            if (peerInterne == null)
                return;
            if (!_champTextPatternCherche)
            {
                _champTextPatternCherche = true;
                _champTextPattern = peerInterne.GetType().GetField(
                    "_textPattern", BindingFlags.Instance | BindingFlags.NonPublic);
            }
            if (_champTextPattern == null)
                return;
            object? ancien = _champTextPattern.GetValue(peerInterne);
            _champTextPattern.SetValue(peerInterne, null);
            (ancien as IDisposable)?.Dispose();
        }
        catch
        {
            // Repli : adaptateur périmé conservé (parité base).
        }
    }

    // Dictionnaire de thème de la librairie, chargé une seule
    // fois (repli UIA pré-connexion ci-dessus). Le style pris
    // dans cette copie est celui de Generic.xaml ; ses
    // StaticResource internes se résolvent dans la copie.
    private static ResourceDictionary? _dictionnaireTheme;

    // Diagnostics des derniers échecs (UIA-08) : le message
    // d'exception nomme chaque maillon au lieu d'avaler
    // l'erreur en silence.
    private static string? _erreurStyleTheme;
    private string? _erreurApplication;
    private bool? _dernierApplyTemplate;

    private string DiagnosticFournisseur() =>
        "Le fournisseur texte du RichTextBoxCustom est indisponible "
        + $"(Style local : {Controle.ReadLocalValue(FrameworkElement.StyleProperty) != DependencyProperty.UnsetValue}, "
        + $"Template local : {Controle.ReadLocalValue(Control.TemplateProperty) != DependencyProperty.UnsetValue}, "
        + $"ApplyTemplate : {(_dernierApplyTemplate?.ToString() ?? "non appelé")}, "
        + $"boîte interne : {Controle.BoiteInterneUIA != null}, "
        + $"erreur d'application : {_erreurApplication ?? "aucune"}, "
        + $"erreur style de thème : {_erreurStyleTheme ?? "aucune"}).";

    private static Style? StyleThemeLibrairie()
    {
        try
        {
            _dictionnaireTheme ??= new ResourceDictionary
            {
                Source = new Uri(
                    "pack://application:,,,/CustomObjectWPF;component/Themes/Generic.xaml",
                    UriKind.Absolute)
            };
            Style? style = _dictionnaireTheme[typeof(RichTextBoxCustom)] as Style;
            if (style == null)
                _erreurStyleTheme = "style RichTextBoxCustom absent du dictionnaire chargé";
            return style;
        }
        catch (Exception ex)
        {
            // Échec fermé mais jamais silencieux : l'erreur est
            // conservée pour le diagnostic de DocumentRange.
            _erreurStyleTheme = $"{ex.GetType().Name} : {ex.Message}";
            return null;
        }
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(RichTextBoxCustom);

    // GetPattern est le chemin des vrais clients UIA
    // (GetPatternProvider → GetWrappedPattern → GetPattern) :
    // sans cette surcharge, le GetPattern de base rend null
    // et le motif implémenté par ce peer est invisible aux
    // lecteurs d'écran (audit 2026-12-05 — les scénarios
    // testaient par cast direct, ce qui masquait le trou).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Text ? this : base.GetPattern(patternInterface);

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetNameCore de base passe par
    // LabeledBy (GetName du peer étiquette) et GetPlainText
    // (Content.ToString d'un ContentControl), le GetHelpTextCore
    // de base par le ToolTip FrameworkElement et son
    // GetPlainText. Repli gardé : les valeurs posées par
    // AutomationProperties, lues directement.
    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    public ITextRangeProvider DocumentRange => FournisseurInterne?.DocumentRange
        ?? throw new InvalidOperationException(DiagnosticFournisseur());

    /// <inheritdoc/>
    public SupportedTextSelection SupportedTextSelection =>
        FournisseurInterne?.SupportedTextSelection ?? SupportedTextSelection.None;

    /// <inheritdoc/>
    public ITextRangeProvider[] GetSelection() =>
        FournisseurInterne?.GetSelection() ?? Array.Empty<ITextRangeProvider>();

    /// <inheritdoc/>
    public ITextRangeProvider[] GetVisibleRanges() =>
        FournisseurInterne?.GetVisibleRanges() ?? Array.Empty<ITextRangeProvider>();

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement) =>
        FournisseurInterne?.RangeFromChild(childElement)
        ?? throw new InvalidOperationException(DiagnosticFournisseur());

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromPoint(Point point) =>
        FournisseurInterne?.RangeFromPoint(point)
        ?? throw new InvalidOperationException(DiagnosticFournisseur());
}
