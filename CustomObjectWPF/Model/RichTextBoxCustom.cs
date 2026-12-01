// CustomObjectWPF — RichTextBoxCustom (nouveau v51)
//
// Réinvention du RichTextBox, mode « Word » : une barre d'outils de mise
// en forme (police, taille, gras/italique/souligné/barré, couleurs,
// alignement, puces, numéros, annuler/rétablir, effacer la mise en forme)
// au-dessus de la zone de texte, affichée par ShowToolbar, qui se
// replie dans un menu hamburger (≡) quand le contrôle est trop étroit
// (comme le collapse d'une navbar Bootstrap). Mode lecture Markdown
// (MarkdownPreview, comme Obsidian) : le texte source s'affiche mis en
// forme, en lecture seule, avec un bouton de bascule visible
// « Source ⇄ Aperçu » dans la barre (v53). Une barre de statut en bas
// affiche les compteurs (ShowStatusBar, vrai par défaut, v53).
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
/// </summary>
public class RichTextBoxCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// Texte brut du contrôle (ou source Markdown quand MarkdownPreview
    /// est vrai). Lecture/écriture dans les deux sens avec la zone
    /// interne. Poser Text remplace le document (mise en forme perdue).
    /// </summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(string.Empty, OnTextChanged));

    /// <summary>
    /// Document mis en forme (FlowDocument du RichTextBox interne).
    /// null (défaut) = un document vide tout neuf, créé au chargement.
    /// </summary>
    public static readonly DependencyProperty DocumentProperty =
        DependencyProperty.Register(
            nameof(Document),
            typeof(FlowDocument),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnDocumentChanged));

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
    /// en forme, en lecture seule, au lieu de la zone d'édition. Les
    /// boutons de mise en forme sont désactivés dans ce mode, sauf le
    /// bouton de bascule « Source ⇄ Aperçu » (v53, P8) qui permet de
    /// revenir à l'édition. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty MarkdownPreviewProperty =
        DependencyProperty.Register(
            nameof(MarkdownPreview),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false, OnMarkdownPreviewChanged));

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
            new PropertyMetadata(new SolidColorBrush(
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

    /// <summary>Nombre de mots du texte (lecture seule, recalculé à chaque frappe).</summary>
    public int WordCount
    {
        get => (int)GetValue(WordCountProperty);
        private set => SetValue(WordCountPropertyKey, value);
    }

    /// <summary>Nombre de caractères du texte (lecture seule, recalculé à chaque frappe).</summary>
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

    /// <summary>Levé quand le texte change (re-levé du RichTextBox interne).</summary>
    public event EventHandler? TextChanged;

    /// <summary>Levé quand la sélection change (re-levé du RichTextBox interne).</summary>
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
    private Controls.Border? _statusBorder;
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

    // Retombées neutres des boutons de la barre (quand les DPs
    // ToolbarButton* sont null) : survol et appuyé semi-transparents
    // (visibles sur fond clair comme sur fond sombre), actif bleu pâle.
    private static readonly Brush FallbackHoverBrush =
        new SolidColorBrush(Color.FromArgb(0x14, 0x00, 0x00, 0x00));
    private static readonly Brush FallbackPressedBrush =
        new SolidColorBrush(Color.FromArgb(0x29, 0x00, 0x00, 0x00));
    private static readonly Brush FallbackActiveBrush =
        new SolidColorBrush(Color.FromRgb(0xC7, 0xE8, 0xF3));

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
        SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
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

        // Langue (v53, P1/E3) : les infobulles de la barre, le texte
        // de la barre de statut et la langue du correcteur suivent
        // la bascule FR/EN de LanguageManager. (Dés)abonnement sur
        // Loaded/Unloaded : LanguageChanged est un événement statique,
        // on ne garde pas de référence sur un contrôle jeté.
        Loaded += (_, _) =>
        {
            LanguageManager.LanguageChanged -= SurLangueChangee;
            LanguageManager.LanguageChanged += SurLangueChangee;
            RefreshTextesBarreOutils();
            RefreshLangueCorrecteur();
        };
        Unloaded += (_, _) => LanguageManager.LanguageChanged -= SurLangueChangee;
    }

    #endregion

    #region Callbacks

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.SyncTextToInner();
        }
    }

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
        if (d is RichTextBoxCustom c && c._innerBox != null
            && e.NewValue is FlowDocument doc
            && !ReferenceEquals(c._innerBox.Document, doc))
        {
            c._innerBox.Document = doc;
        }
    }

    private static void OnMarkdownPreviewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.RefreshModeAffichage();
        }
    }

    private static void OnZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            // Borné 0,5 - 3,0 : une valeur hors bornes est ramenée
            // (le SetValue redéclenche ce callback avec la valeur bornée).
            // NaN (binding erroné) : ramené à 1,0 (Math.Clamp(NaN) = NaN).
            double z = c.Zoom;
            if (double.IsNaN(z))
            {
                c.SetValue(ZoomProperty, 1.0);
                return;
            }
            double borne = Math.Clamp(z, 0.5, 3.0);
            if (borne != z)
            {
                c.SetValue(ZoomProperty, borne);
                return;
            }
            c.RefreshZoom();
        }
    }

    private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c && c._innerBox != null)
        {
            c._innerBox.IsReadOnly = c.IsReadOnly;
        }
    }

    private static void OnSpellCheckChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c && c._innerBox != null)
        {
            SpellCheck.SetIsEnabled(c._innerBox, c.SpellCheckEnabled);
        }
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
        if (_innerBox == null) return string.Empty;
        string t = new TextRange(
            _innerBox.Document.ContentStart,
            _innerBox.Document.ContentEnd).Text;
        if (t.EndsWith("\r\n", StringComparison.Ordinal)) return t[..^2];
        if (t.EndsWith("\n", StringComparison.Ordinal)) return t[..^1];
        return t;
    }

    /// <summary>
    /// Copie Text dans le champ interne (si différent). Appelé quand
    /// Text change en code et au chargement du template. Remplace le
    /// document : la mise en forme est perdue (c'est le contrat de
    /// Text, comme sur un TextBox).
    /// </summary>
    private void SyncTextToInner()
    {
        if (_isSyncing || _innerBox == null) return;
        string texte = Text ?? string.Empty;
        if (LireTexteInner() == texte) return;
        _isSyncing = true;
        try
        {
            _innerBox.Document = new FlowDocument(new Paragraph(new Run(texte)));
        }
        finally
        {
            _isSyncing = false;
        }
        RefreshCounts();
        RefreshWatermark();
    }

    private void InnerBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // Le document a changé : l'ancienne position de recherche ne
        // veut plus rien dire (v53, P9).
        _positionRecherche = -1;
        if (_isSyncing) return;
        _isSyncing = true;
        try
        {
            // Le texte vient du champ : on le recopie dans Text (la
            // garde empêche OnTextChanged de le recopier en retour).
            string t = LireTexteInner();
            if (Text != t) SetValue(TextProperty, t);
            RefreshCounts();
            RefreshWatermark();
        }
        finally
        {
            _isSyncing = false;
        }
        RefreshBarreOutils();
        TextChanged?.Invoke(this, EventArgs.Empty);
    }

    private void InnerBox_SelectionChanged(object sender, RoutedEventArgs e)
    {
        RefreshBarreOutils();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Recalcule WordCount / CharacterCount depuis Text. Mots = blocs
    /// séparés par des espaces (tirets et apostrophes gardés dans le
    /// mot, comme dans Word) ; caractères = longueur du texte.
    /// </summary>
    private void RefreshCounts()
    {
        string t = Text ?? string.Empty;
        CharacterCount = t.Length;
        WordCount = t.Split(
            new[] { ' ', '\t', '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries).Length;
        RefreshStatusBar();
    }

    /// <summary>
    /// Watermark visible seulement quand le document est vide ET qu'on
    /// n'est pas en aperçu Markdown (l'aperçu montre le document rendu,
    /// un texte d'aide par-dessus n'aurait pas de sens).
    /// </summary>
    private void RefreshWatermark()
    {
        if (_watermark == null) return;
        _watermark.Visibility = (string.IsNullOrEmpty(Text) && !MarkdownPreview)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    /// <summary>
    /// Bascule édition / aperçu : en aperçu, on re-rend le document
    /// depuis le texte source (la visibilité des deux zones est gérée
    /// par un trigger du template sur MarkdownPreview).
    /// </summary>
    private void RefreshModeAffichage()
    {
        if (_previewBox != null && MarkdownPreview)
        {
            _previewBox.Document = MarkdownHelper.Parse(Text ?? string.Empty);
        }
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
    /// la casse. Faux si SearchText est vide ou introuvable.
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

    private bool FindNextCore(bool focus)
    {
        if (_innerBox == null || string.IsNullOrEmpty(SearchText)) return false;
        (string texte, List<SegmentTexte> segments) = CartographierTexte();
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
        return SelectionnerOccurrence(segments, texte, index, focus);
    }

    private bool FindPreviousCore(bool focus)
    {
        if (_innerBox == null || string.IsNullOrEmpty(SearchText)) return false;
        (string texte, List<SegmentTexte> segments) = CartographierTexte();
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
        return SelectionnerOccurrence(segments, texte, index, focus);
    }

    private bool SelectionnerOccurrence(List<SegmentTexte> segments, string texte, int index, bool focus)
    {
        if (_innerBox == null) return false;
        TextPointer? debut = PointerVersIndex(segments, index, texte);
        TextPointer? fin = PointerVersIndex(segments, index + SearchText.Length, texte);
        if (debut == null || fin == null) return false;
        _innerBox.Selection.Select(debut, fin);
        _positionRecherche = index;
        if (focus) _innerBox.Focus();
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
    private (string Texte, List<SegmentTexte> Segments) CartographierTexte()
    {
        var segments = new List<SegmentTexte>();
        var texte = new StringBuilder();
        bool dejaEcrit = false;
        if (_innerBox == null) return (string.Empty, segments);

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

        Blocs(_innerBox.Document.Blocks);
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
    private TextPointer? PointerVersIndex(List<SegmentTexte> segments, int index, string texte)
    {
        if (_innerBox == null) return null;
        if (index >= texte.Length) return _innerBox.Document.ContentEnd;
        if (index <= 0) return _innerBox.Document.ContentStart;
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
        return _innerBox.Document.ContentEnd;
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
        _statusBorder = Template.FindName("statusBorder", this) as Border;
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
            _previewBox.Language = LangueCorrecteur();
        }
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
                SetValue(DocumentProperty, _innerBox.Document);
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
        toolbarBorder.SetValue(Controls.Border.BorderBrushProperty, new SolidColorBrush(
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
        statusBorder.SetValue(Controls.Border.BorderBrushProperty, new SolidColorBrush(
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
        overflowBorder.SetValue(Controls.Border.BorderBrushProperty, new SolidColorBrush(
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
            item.Visibility = Visibility.Visible;
            _toolbarPanel.Children.Add(item);
        }
        _toolbarPanel.SizeChanged += PanneauBarre_SizeChanged;
        RefreshBarreOutils();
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
            Text = TexteLangue("RichTextBox_Toolbar_Markdown", "Source ⇄ Aperçu"),
            FontSize = 12,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 6, 0)
        };
        _btnBasculeApercu.Content = _texteBasculeApercu;
        _btnBasculeApercu.Click += (s, e) => { MarkdownPreview = !MarkdownPreview; };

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
            Background = new SolidColorBrush(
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
            BorderBrush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(6),
            Child = picker
        };
        return new Controls.Primitives.Popup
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
    }

    private void BasculerPopupCouleurTexte()
    {
        if (_popupCouleurTexte == null) return;
        // Le menu hamburger (StaysOpen=false) capte la souris : on
        // le referme avant d'ouvrir la popup de couleur (v53, P10).
        FermerPopupDebordement();
        if (_popupSurligneur != null) _popupSurligneur.IsOpen = false;
        if (!_popupCouleurTexte.IsOpen && _pickerCouleurTexte != null)
        {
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
        }
        _popupCouleurTexte.IsOpen = !_popupCouleurTexte.IsOpen;
    }

    private void BasculerPopupSurligneur()
    {
        if (_popupSurligneur == null) return;
        // Le menu hamburger (StaysOpen=false) capte la souris : on
        // le referme avant d'ouvrir la popup de couleur (v53, P10).
        FermerPopupDebordement();
        if (_popupCouleurTexte != null) _popupCouleurTexte.IsOpen = false;
        if (!_popupSurligneur.IsOpen && _pickerSurligneur != null)
        {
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
        }
        _popupSurligneur.IsOpen = !_popupSurligneur.IsOpen;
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
            Fill = new SolidColorBrush(_derniereCouleurTexte),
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
            Fill = new SolidColorBrush(_dernierSurligneur),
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

    private void AppliquerCouleurTexte(Media.Color couleur)
    {
        _derniereCouleurTexte = couleur;
        if (_barreCouleurTexte != null)
        {
            _barreCouleurTexte.Fill = new SolidColorBrush(couleur);
        }
        AppliquerProprieteCaractere(TextElement.ForegroundProperty, new SolidColorBrush(couleur));
        ReduireSelectionPourVoirResultat();
    }

    private void AppliquerSurligneur(Media.Color couleur)
    {
        _dernierSurligneur = couleur;
        if (_barreSurligneur != null)
        {
            _barreSurligneur.Fill = new SolidColorBrush(couleur);
        }
        AppliquerProprieteCaractere(TextElement.BackgroundProperty, new SolidColorBrush(couleur));
        ReduireSelectionPourVoirResultat();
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

    // Met à jour le style des boutons (couleur partagée) et leurs états
    // actifs (gras, alignement...) depuis la sélection courante.
    // Appelé quand un DP ToolbarButton* change, quand le texte change
    // et quand la sélection change. La garde _majBarre empêche les
    // handlers des combos de se redéclencher pendant la mise à jour.
    private void RefreshBarreOutils()
    {
        if (!_barreCreee || _innerBox == null) return;
        _majBarre = true;
        try
        {
            TextSelection sel = _innerBox.Selection;

            // Couleur des boutons et des combos (DP partagé, sinon héritage).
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

            // États actifs (valeur mixte = UnsetValue -> décoché).
            if (_btnGras != null)
            {
                _btnGras.IsChecked = sel.GetPropertyValue(TextElement.FontWeightProperty)
                    is FontWeight poidsG && poidsG == FontWeights.Bold;
            }
            if (_btnItalique != null)
            {
                _btnItalique.IsChecked = sel.GetPropertyValue(TextElement.FontStyleProperty)
                    is FontStyle styleI && styleI == FontStyles.Italic;
            }
            if (_btnSouligne != null)
            {
                _btnSouligne.IsChecked = DecorationPresente(sel, TextDecorationLocation.Underline);
            }
            if (_btnBarre != null)
            {
                _btnBarre.IsChecked = DecorationPresente(sel, TextDecorationLocation.Strikethrough);
            }

            // Alignement du paragraphe sous le curseur.
            Paragraph? para = sel.Start.Paragraph;
            TextAlignment alignement = para?.TextAlignment ?? TextAlignment.Left;
            if (_btnAlignGauche != null) _btnAlignGauche.IsChecked = alignement == TextAlignment.Left;
            if (_btnAlignCentre != null) _btnAlignCentre.IsChecked = alignement == TextAlignment.Center;
            if (_btnAlignDroite != null) _btnAlignDroite.IsChecked = alignement == TextAlignment.Right;
            if (_btnAlignJustifie != null) _btnAlignJustifie.IsChecked = alignement == TextAlignment.Justify;

            // Puces / numéros : le paragraphe est-il dans une liste ?
            // (Paragraphe -> ListItem -> List : on remonte les parents.)
            List? liste = ListeParente(para);
            if (_btnPuces != null) _btnPuces.IsChecked = liste != null && liste.MarkerStyle == TextMarkerStyle.Disc;
            if (_btnNumeros != null) _btnNumeros.IsChecked = liste != null && liste.MarkerStyle == TextMarkerStyle.Decimal;

            // Annuler / rétablir.
            if (_btnAnnuler != null) _btnAnnuler.IsEnabled = _innerBox.CanUndo;
            if (_btnRetablir != null) _btnRetablir.IsEnabled = _innerBox.CanRedo;

            // Police / taille de la sélection.
            if (_comboPolice != null)
            {
                _comboPolice.SelectedItem = sel.GetPropertyValue(TextElement.FontFamilyProperty) as FontFamily;
            }
            if (_comboTaille != null)
            {
                object taille = sel.GetPropertyValue(TextElement.FontSizeProperty);
                _comboTaille.Text = taille is double t
                    ? t.ToString("0.#", CultureInfo.InvariantCulture)
                    : string.Empty;
            }

            // Barres de couleur (couleur de la sélection, sinon dernière couleur).
            if (_barreCouleurTexte != null)
            {
                _barreCouleurTexte.Fill = new SolidColorBrush(
                    CouleurSelection(TextElement.ForegroundProperty, _derniereCouleurTexte));
            }
            if (_barreSurligneur != null)
            {
                _barreSurligneur.Fill = new SolidColorBrush(
                    CouleurSelection(TextElement.BackgroundProperty, _dernierSurligneur));
            }

            // Bascule Markdown (v53, P8) : l'état coché suit la propriété.
            if (_btnBasculeApercu != null) _btnBasculeApercu.IsChecked = MarkdownPreview;

            // Listes déroulantes police/taille (v53, P32).
            AppliquerStyleListesDeroulantes();

            // Mode aperçu (v53, P8) : seule la bascule reste active.
            RefreshEtatModeAffichage();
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

    #region Barre d'outils v53 (langue, bascule, recherche, statut, molette)

    // Texte d'interface dans la langue active (P1) : vient de la
    // table de langue ; tant que la clé n'y est pas (v53), on garde
    // le texte anglais d'origine (aucune régression en attendant).
    private static string TexteLangue(string cle, string repliAnglais)
    {
        string valeur = LanguageManager.Get(cle);
        return valeur == cle ? repliAnglais : valeur;
    }

    // (Ré)applique les textes de la barre dans la langue active :
    // infobulles des boutons et des combos, libellé de la bascule,
    // titres de la popup de recherche. Appelé à la création de la
    // barre et à chaque changement de langue (SurLangueChangee).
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
        if (_texteBasculeApercu != null) _texteBasculeApercu.Text = TexteLangue("RichTextBox_Toolbar_Markdown", "Source ⇄ Aperçu");
        if (_hamburgerBtn != null) _hamburgerBtn.ToolTip = TexteLangue("RichTextBox_Toolbar_MoreTools", "More tools");
        if (_texteTitreRecherche != null) _texteTitreRecherche.Text = TexteLangue("RichTextBox_Search_Title", "Search in the text");
        if (_btnRechercheSuivant != null) _btnRechercheSuivant.Content = TexteLangue("RichTextBox_Search_Next", "Next");
        if (_btnRecherchePrecedent != null) _btnRecherchePrecedent.Content = TexteLangue("RichTextBox_Search_Previous", "Previous");
    }

    // Changement de langue (bascule FR/EN de LanguageManager) : les
    // textes de la barre, la barre de statut et la langue du
    // correcteur suivent (P1, P12, E3).
    private void SurLangueChangee(object? sender, LanguageChangedEventArgs e)
    {
        RefreshTextesBarreOutils();
        RefreshStatusBar();
        RefreshLangueCorrecteur();
    }

    /// <summary>
    /// En aperçu Markdown (v53, P8), les boutons de mise en forme
    /// sont désactivés — sauf la bascule Source ⇄ Aperçu, qui doit
    /// rester cliquable pour revenir à l'édition (l'ancien trigger
    /// désactivait toute la barre, bascule comprise).
    /// </summary>
    private void RefreshEtatModeAffichage()
    {
        if (!_barreCreee) return;
        foreach (FrameworkElement item in _barreItems)
        {
            item.IsEnabled = item == _btnBasculeApercu || !MarkdownPreview;
        }
        if (_hamburgerBtn != null) _hamburgerBtn.IsEnabled = true;
    }

    /// <summary>
    /// Barre de statut (v53, P12) : visibilité (ShowStatusBar) et
    /// texte « X mots · Y caractères » dans la langue active.
    /// </summary>
    private void RefreshStatusBar()
    {
        if (_statusBorder != null)
        {
            _statusBorder.Visibility = ShowStatusBar ? Visibility.Visible : Visibility.Collapsed;
        }
        if (_statusText == null) return;
        string format = LanguageManager.Get("RichTextBox_StatusBar");
        if (format == "RichTextBox_StatusBar")
        {
            // Clé pas encore dans la table (v53) : repli selon la langue active.
            format = LanguageManager.Current == "Français"
                ? "{0} mots · {1} caractères"
                : "{0} words · {1} characters";
        }
        _statusText.Text = string.Format(CultureInfo.CurrentCulture, format, WordCount, CharacterCount);
    }

    /// <summary>
    /// Repose la langue du correcteur sur la langue de l'appli
    /// (v53, E3) et force le rechargement du dictionnaire.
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
    /// Langue du correcteur : celle de la bascule FR/EN de
    /// LanguageManager (fr-FR / en-US ; de-DE et es-ES aussi, les 4
    /// langues du correcteur WPF). Sans table enregistrée, l'appli
    /// n'utilise pas LanguageManager : on garde la langue héritée
    /// du contrôle (xml:lang de la fenêtre hôte).
    /// </summary>
    private XmlLanguage LangueCorrecteur()
    {
        if (!LanguageManager.Available.Contains(LanguageManager.Current)) return Language;
        return LanguageManager.Current switch
        {
            "Français" => XmlLanguage.GetLanguage("fr-FR"),
            "English" => XmlLanguage.GetLanguage("en-US"),
            "Deutsch" => XmlLanguage.GetLanguage("de-DE"),
            "Español" => XmlLanguage.GetLanguage("es-ES"),
            _ => Language,
        };
    }

    /// <summary>
    /// Molette sur l'éditeur ou l'aperçu (v53, C3) : elle fait
    /// défiler le texte, pas la page derrière — le contrôle se
    /// suffit à lui-même, sans code dans la fenêtre hôte (A1). Quand
    /// l'éditeur est déjà en haut / en bas, on laisse filer (la
    /// page défile). Même motif que ComboBoxCustom (v38).
    /// </summary>
    private void Editeur_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not Controls.RichTextBox boite) return;
        ScrollViewer? scroll;
        if (boite == _innerBox)
        {
            scroll = _scrollEditeur ??= TrouverScrollViewerInterne(boite);
        }
        else if (boite == _previewBox)
        {
            scroll = _scrollApercu ??= TrouverScrollViewerInterne(boite);
        }
        else return;
        if (scroll == null) return;
        DefilerMolette(scroll, e);
    }

    private void Editeur_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Clic dans le texte : on referme les popups de couleur
        // (StaysOpen=true depuis la v53, P10).
        FermerPopupsCouleur();
    }

    // Fait défiler le ScrollViewer interne de 3 lignes par cran de
    // molette (le pas standard de WPF, WheelScrollLines), sans
    // dépasser les bouts. Met e.Handled = true quand on a défilé.
    private static void DefilerMolette(ScrollViewer scroll, MouseWheelEventArgs e)
    {
        if (e.Delta == 0) return;
        if (e.Delta > 0 && scroll.VerticalOffset <= 0) return;
        if (e.Delta < 0 && scroll.VerticalOffset >= scroll.ScrollableHeight) return;
        int crans = Math.Abs(e.Delta) / 120;
        if (crans == 0) crans = 1; // molette haute résolution : un cran minimum
        int lignes = crans * SystemParameters.WheelScrollLines;
        if (lignes <= 0) lignes = 3;
        for (int i = 0; i < lignes; i++)
        {
            if (e.Delta > 0) scroll.LineUp();
            else scroll.LineDown();
        }
        e.Handled = true;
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
            Text = "Search in the text",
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
            Content = "Next",
            Width = 105,
            Height = 28,
            Margin = new Thickness(0, 0, 6, 0)
        };
        _btnRechercheSuivant.Click += (s, e) =>
            MettreAJourResultatRecherche(FindNextCore(focus: false));

        _btnRecherchePrecedent = new Controls.Button
        {
            Content = "Previous",
            Width = 105,
            Height = 28
        };
        _btnRecherchePrecedent.Click += (s, e) =>
            MettreAJourResultatRecherche(FindPreviousCore(focus: false));

        _texteResultatRecherche = new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            Foreground = new SolidColorBrush(Media.Colors.Red)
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
            BorderBrush = new SolidColorBrush(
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
            _popupRecherche.IsOpen = true;
            if (_champRecherche != null)
            {
                _champRecherche.Focus();
                _champRecherche.SelectAll();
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
        SearchText = _champRecherche.Text ?? string.Empty;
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

    // Après une couleur, on réduit la sélection à son extrémité :
    // tant que le texte est sélectionné, WPF le rend en bleu (couleur
    // de sélection) et la couleur appliquée est masquée — l'utilisateur
    // croit que ça n'a pas marché (v53, P10).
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
    private void RefreshDebordement()
    {
        if (_toolbarPanel == null || _overflowPanel == null
            || _hamburgerBtn == null || _toolbarBorder == null) return;
        if (!_barreCreee) return;

        // Tout remettre dans la barre, on remesure depuis zéro.
        _toolbarPanel.Children.Clear();
        _overflowPanel.Children.Clear();
        foreach (FrameworkElement item in _barreItems)
        {
            item.HorizontalAlignment = HorizontalAlignment.Left;
            item.Visibility = Visibility.Visible;
            _toolbarPanel.Children.Add(item);
        }

        // Largeur dispo = largeur de la barre moins la place réservée
        // au hamburger (28 + marges) : on la réserve toujours, pour
        // que la mesure soit stable (sinon l'apparition du hamburger
        // réduit la place et fait déborder un élément de plus).
        double dispo = _toolbarBorder.ActualWidth - 44;
        if (dispo < 40) dispo = 40;

        double cumule = 0;
        bool deborde = false;
        foreach (FrameworkElement item in _barreItems)
        {
            item.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double largeur = item.DesiredSize.Width + item.Margin.Left + item.Margin.Right;
            if (!deborde && cumule + largeur <= dispo)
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
        var doc = new FlowDocument();
        if (string.IsNullOrEmpty(markdown)) return doc;
        string[] lignes = markdown.Replace("\r\n", "\n").Split('\n');

        var lignesParagraphe = new List<string>();
        List? listeCourante = null;
        TextMarkerStyle styleListe = TextMarkerStyle.Disc;
        bool dansBlocCode = false;
        var lignesCode = new List<string>();

        void ViderParagraphe()
        {
            if (lignesParagraphe.Count == 0) return;
            doc.Blocks.Add(CreerParagraphe(string.Join(" ", lignesParagraphe)));
            lignesParagraphe.Clear();
        }

        void FermerListe()
        {
            listeCourante = null;
        }

        void AjouterElementListe(string texte, TextMarkerStyle style)
        {
            if (listeCourante == null || styleListe != style)
            {
                listeCourante = new List { MarkerStyle = style };
                styleListe = style;
                doc.Blocks.Add(listeCourante);
            }
            var item = new ListItem(new Paragraph());
            AjouterInline(((Paragraph)item.Blocks.FirstBlock).Inlines, texte);
            listeCourante.ListItems.Add(item);
        }

        foreach (string ligneBrute in lignes)
        {
            string ligne = ligneBrute;

            // Bloc de code clôturé par ``` (littéral, pas de formatage dedans).
            if (dansBlocCode)
            {
                if (ligne.TrimStart().StartsWith("```", StringComparison.Ordinal))
                {
                    dansBlocCode = false;
                    doc.Blocks.Add(CreerBlocCode(lignesCode));
                    lignesCode.Clear();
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
                doc.Blocks.Add(CreerRegle());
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
                doc.Blocks.Add(CreerTitre(niveau, coupe[(i + 1)..].Trim()));
                continue;
            }

            // Citation > ...
            if (coupe.StartsWith("> ", StringComparison.Ordinal) || coupe == ">")
            {
                ViderParagraphe();
                FermerListe();
                doc.Blocks.Add(CreerCitation(coupe.Length > 2 ? coupe[2..] : string.Empty));
                continue;
            }

            // Puces : - ou * suivis d'un espace.
            if (coupe.StartsWith("- ", StringComparison.Ordinal)
                || coupe.StartsWith("* ", StringComparison.Ordinal))
            {
                ViderParagraphe();
                AjouterElementListe(coupe[2..], TextMarkerStyle.Disc);
                continue;
            }

            // Numéros : 1. , 2. ... (n'importe quel nombre, comme en Markdown).
            int point = coupe.IndexOf(". ", StringComparison.Ordinal);
            if (point > 0 && int.TryParse(coupe[..point], out _))
            {
                ViderParagraphe();
                AjouterElementListe(coupe[(point + 2)..], TextMarkerStyle.Decimal);
                continue;
            }

            // Ligne de texte : suite du paragraphe courant (les lignes
            // consécutives se collent avec un espace, comme en Markdown).
            FermerListe();
            lignesParagraphe.Add(coupe.Trim());
        }

        ViderParagraphe();
        if (dansBlocCode)
        {
            // Bloc ``` jamais refermé : on l'affiche quand même.
            doc.Blocks.Add(CreerBlocCode(lignesCode));
        }
        return doc;
    }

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
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC))
        };
        AjouterInline(para.Inlines, texte);
        return para;
    }

    private static BlockUIContainer CreerRegle()
    {
        return new BlockUIContainer(new Border
        {
            Height = 1,
            Background = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)),
            Margin = new Thickness(0, 8, 0, 8)
        });
    }

    private static Paragraph CreerBlocCode(List<string> lignes)
    {
        var para = new Paragraph
        {
            FontFamily = new FontFamily("Consolas"),
            Background = new SolidColorBrush(Color.FromRgb(0xF5, 0xF5, 0xF5)),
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
                        Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xF0, 0xF0))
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

            // Lien [texte](url).
            if (texte[i] == '[')
            {
                int finTexte = texte.IndexOf(']', i + 1);
                if (finTexte > i + 1 && finTexte + 1 < texte.Length && texte[finTexte + 1] == '(')
                {
                    int finUrl = texte.IndexOf(')', finTexte + 2);
                    if (finUrl > finTexte + 2)
                    {
                        string libelle = texte[(i + 1)..finTexte];
                        string url = texte[(finTexte + 2)..finUrl];
                        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
                        {
                            var lien = new Hyperlink(new Run(libelle))
                            {
                                NavigateUri = uri,
                                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x66, 0xCC))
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

    // Clic sur un lien Markdown : ouvre l'URL dans le navigateur par défaut.
    // Une URL invalide ou un navigateur indisponible ne plante pas l'app.
    private static void OuvrirLien(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
        }
        e.Handled = true;
    }
}
