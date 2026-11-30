// CustomObjectWPF — RichTextBoxCustom (nouveau v51)
//
// Réinvention du RichTextBox, mode « Word » : une barre d'outils de mise
// en forme (police, taille, gras/italique/souligné/barré, couleurs,
// alignement, puces, numéros, annuler/rétablir, effacer la mise en forme)
// au-dessus de la zone de texte, affichée par ShowToolbar, qui se
// replie dans un menu hamburger (≡) quand le contrôle est trop étroit
// (comme le collapse d'une navbar Bootstrap). Mode lecture Markdown
// (MarkdownPreview, comme Obsidian) : le texte source s'affiche mis en
// forme, en lecture seule.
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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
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
[System.Drawing.ToolboxBitmap(typeof(RichTextBoxCustom))]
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
    /// en forme, en lecture seule, au lieu de la zone d'édition. La
    /// barre d'outils est désactivée dans ce mode. Faux par défaut.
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
            new PropertyMetadata(string.Empty));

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
        if (_innerBox == null) return;
        TextSelection sel = _innerBox.Selection;
        sel.ApplyPropertyValue(TextElement.FontWeightProperty, DependencyProperty.UnsetValue);
        sel.ApplyPropertyValue(TextElement.FontStyleProperty, DependencyProperty.UnsetValue);
        sel.ApplyPropertyValue(TextElement.FontFamilyProperty, DependencyProperty.UnsetValue);
        sel.ApplyPropertyValue(TextElement.FontSizeProperty, DependencyProperty.UnsetValue);
        sel.ApplyPropertyValue(TextElement.ForegroundProperty, DependencyProperty.UnsetValue);
        sel.ApplyPropertyValue(TextElement.BackgroundProperty, DependencyProperty.UnsetValue);
        sel.ApplyPropertyValue(Inline.TextDecorationsProperty, DependencyProperty.UnsetValue);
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
        if (_innerBox == null || string.IsNullOrEmpty(SearchText)) return false;
        string text = Text ?? string.Empty;
        int depart = 0;
        TextSelection sel = _innerBox.Selection;
        if (sel != null)
        {
            depart = GetOffset(sel.IsEmpty ? sel.Start : sel.End);
        }
        int index = depart < text.Length
            ? text.IndexOf(SearchText, depart, StringComparison.OrdinalIgnoreCase)
            : -1;
        if (index < 0)
        {
            index = text.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase);
        }
        if (index < 0) return false;
        return SelectionnerOccurrence(index);
    }

    /// <summary>
    /// Sélectionne l'occurrence précédente de SearchText avant le
    /// curseur (retour à la fin en début de document). Insensible
    /// à la casse. Faux si SearchText est vide ou introuvable.
    /// </summary>
    public bool FindPrevious()
    {
        if (_innerBox == null || string.IsNullOrEmpty(SearchText)) return false;
        string text = Text ?? string.Empty;
        int curseur = _innerBox.Selection != null
            ? GetOffset(_innerBox.Selection.Start)
            : 0;
        int index = curseur > 0
            ? text.LastIndexOf(SearchText, curseur - 1, StringComparison.OrdinalIgnoreCase)
            : -1;
        if (index < 0)
        {
            index = text.LastIndexOf(SearchText, StringComparison.OrdinalIgnoreCase);
        }
        if (index < 0) return false;
        return SelectionnerOccurrence(index);
    }

    private bool SelectionnerOccurrence(int index)
    {
        if (_innerBox == null) return false;
        TextPointer? debut = PointerAt(index);
        TextPointer? fin = debut?.GetPositionAtOffset(SearchText.Length);
        if (debut == null || fin == null) return false;
        _innerBox.Selection.Select(debut, fin);
        _innerBox.Focus();
        return true;
    }

    private int GetOffset(TextPointer pointeur)
    {
        if (_innerBox == null) return 0;
        return _innerBox.Document.ContentStart.GetOffsetToPosition(pointeur);
    }

    private TextPointer? PointerAt(int offset)
    {
        if (_innerBox == null) return null;
        return _innerBox.Document.ContentStart.GetPositionAtOffset(offset);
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

        if (_innerBox != null)
        {
            _innerBox.TextChanged += InnerBox_TextChanged;
            _innerBox.SelectionChanged += InnerBox_SelectionChanged;
            _innerBox.IsReadOnly = IsReadOnly;
            SpellCheck.SetIsEnabled(_innerBox, SpellCheckEnabled);
        }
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
        grid.AppendChild(row0);
        grid.AppendChild(row1);

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "glowBorder";
        border.SetValue(Controls.Grid.RowSpanProperty, 2);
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

        // Aperçu Markdown : l'éditeur disparaît, l'aperçu apparaît,
        // la barre est désactivée (texte en lecture seule).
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
        previewTrigger.Setters.Add(new Setter
        {
            Property = UIElement.IsEnabledProperty,
            TargetName = "toolbarBorder",
            Value = false
        });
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
        _comboPolice = new Controls.ComboBox
        {
            Width = 130,
            ToolTip = "Font",
            ItemsSource = Fonts.SystemFontFamilies.OrderBy(f => f.Source).ToList(),
            Margin = new Thickness(1)
        };
        _comboPolice.SelectionChanged += ComboPolice_SelectionChanged;

        // Taille : liste + saisie libre (comme dans Word).
        _comboTaille = new Controls.ComboBox
        {
            Width = 64,
            ToolTip = "Size",
            ItemsSource = TaillesPolice.ToList(),
            IsEditable = true,
            Margin = new Thickness(1)
        };
        _comboTaille.SelectionChanged += ComboTaille_SelectionChanged;
        _comboTaille.LostFocus += ComboTaille_LostFocus;

        _btnGras = CreerToggle("Bold", IconeLettre("B", FontWeights.Bold, null),
            (s, e) => BasculerGras());
        _btnItalique = CreerToggle("Italic", IconeLettre("I", FontWeights.Normal, FontStyles.Italic),
            (s, e) => BasculerItalique());
        _btnSouligne = CreerToggle("Underline", IconeLettre("U", FontWeights.Normal, null, TextDecorations.Underline),
            (s, e) => BasculerSouligne());
        _btnBarre = CreerToggle("Strikethrough", IconeLettre("S", FontWeights.Normal, null, TextDecorations.Strikethrough),
            (s, e) => BasculerBarre());

        _btnCouleurTexte = CreerBoutonAction("Text color", CreerIconeCouleurTexte(),
            (s, e) => BasculerPopupCouleurTexte());
        _btnSurligneur = CreerBoutonAction("Highlight", CreerIconeSurligneur(),
            (s, e) => BasculerPopupSurligneur());

        _btnAlignGauche = CreerToggle("Align left", CreerIconeAlignement(TextAlignment.Left),
            (s, e) => AppliquerAlignement(TextAlignment.Left));
        _btnAlignCentre = CreerToggle("Align center", CreerIconeAlignement(TextAlignment.Center),
            (s, e) => AppliquerAlignement(TextAlignment.Center));
        _btnAlignDroite = CreerToggle("Align right", CreerIconeAlignement(TextAlignment.Right),
            (s, e) => AppliquerAlignement(TextAlignment.Right));
        _btnAlignJustifie = CreerToggle("Justify", CreerIconeAlignement(TextAlignment.Justify),
            (s, e) => AppliquerAlignement(TextAlignment.Justify));

        _btnPuces = CreerToggle("Bullets", CreerIconePuces(),
            (s, e) => BasculerPuces());
        _btnNumeros = CreerToggle("Numbering", CreerIconeNumeros(),
            (s, e) => BasculerNumeros());

        _btnAnnuler = CreerBoutonAction("Undo", IconeFleche(retour: true),
            (s, e) => { _innerBox?.Undo(); RefreshBarreOutils(); });
        _btnRetablir = CreerBoutonAction("Redo", IconeFleche(retour: false),
            (s, e) => { _innerBox?.Redo(); RefreshBarreOutils(); });
        _btnEffacer = CreerBoutonAction("Clear formatting", CreerIconeEffacer(),
            (s, e) => { ClearFormatting(); RefreshBarreOutils(); });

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
            StaysOpen = false,
            AllowsTransparency = true,
            Child = cadre
        };
    }

    private void BasculerPopupCouleurTexte()
    {
        if (_popupCouleurTexte == null) return;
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
    }

    private void AppliquerSurligneur(Media.Color couleur)
    {
        _dernierSurligneur = couleur;
        if (_barreSurligneur != null)
        {
            _barreSurligneur.Fill = new SolidColorBrush(couleur);
        }
        AppliquerProprieteCaractere(TextElement.BackgroundProperty, new SolidColorBrush(couleur));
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
            _btnPuces, _btnNumeros, _btnAnnuler, _btnRetablir, _btnEffacer
        };
        foreach (Control? bouton in boutons)
        {
            if (bouton != null) yield return bouton;
        }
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
