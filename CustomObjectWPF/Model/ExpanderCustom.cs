// CustomObjectWPF — ExpanderCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Sens dans lequel le contenu de l'ExpanderCustom se déplie
/// (comme Visibility en WPF : des options prédéfinies).
/// Down = le contenu s'ouvre sous l'en-tête (défaut),
/// Up = le contenu s'ouvre au-dessus de l'en-tête.
/// </summary>
public enum ExpandDirection
{
    /// <summary>Down.</summary>
    Down,
    /// <summary>Up.</summary>
    Up
}

/// <summary>
/// Section repliable : un en-tête cliquable (titre + flèche ▸/▾) et un
/// contenu qui se déplie / se replie. Le contenu peut se déplier vers le
/// bas (défaut) ou vers le haut (ExpandDirection = Up).
/// <example>
/// <code>
/// &lt;custom:ExpanderCustom Header="Détails" IsExpanded="True"&gt;
///     &lt;TextBlock Text="Contenu de la section..." /&gt;
/// &lt;/custom:ExpanderCustom&gt;
/// </code>
/// </example>
/// Néon disponible comme sur les autres contrôles.
/// Clavier (nouveau v56) : l'en-tête est un vrai arrêt Tab —
/// Tab y amène le focus (bordure FocusedBorderBrush visible),
/// Entrée et Espace déplient / replient, comme l'Expander de WPF.
/// HeaderHoverBackground colore le bandeau au survol de la souris.
/// </summary>
/// <summary>
/// Panneau dépliant (en-tête cliquable + contenu repliable),
/// comme l'Expander de WPF : IsExpanded, Expanded/Collapsed,
/// ExpandDirection. L'état déplié, la flèche, la bordure de
/// focus clavier et les rangées (direction) sont pilotés en
/// code (RefreshExpanded / RefreshDirection).
/// Template en XAML (Model/ExpanderCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_...
/// sont le contrat du template (voir [TemplatePart]
/// ci-dessous). Le sous-template du bouton d'en-tête est une
/// ressource XAML du même dictionnaire : son voile de survol
/// est un MultiTrigger (survol + HeaderHoverBackground null),
/// qui remplace l'ancienne reconstruction conditionnelle en
/// code (BuildHeaderButtonTemplate, v56) — même résultat
/// observable, sans reconstruction.
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_HeaderBand", Type = typeof(Border))]
[TemplatePart(Name = "PART_HeaderButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_HeaderPresenter", Type = typeof(ContentPresenter))]
[TemplatePart(Name = "PART_ArrowText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_HeaderFocusBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_ContentHost", Type = typeof(Border))]
[TemplatePart(Name = "PART_ContentPresenter", Type = typeof(ContentPresenter))]
public class ExpanderCustom : ContentControl
{

    // v59 : le template vit en XAML (Model/ExpanderCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur ExpanderCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static ExpanderCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ExpanderCustom),
            new FrameworkPropertyMetadata(typeof(ExpanderCustom)));
    }
    #region Dependency Properties

    /// <summary>
    /// Titre de l'en-tête (texte ou contenu quelconque). null = pas de titre
    /// (la flèche reste cliquable).
    /// </summary>
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(
            nameof(Header),
            typeof(object),
            typeof(ExpanderCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur du bandeau derrière l'en-tête. null par défaut (pas de
    /// bandeau : le titre est sur le fond de l'expandeur).
    /// </summary>
    public static readonly DependencyProperty HeaderBackgroundProperty =
        DependencyProperty.Register(
            nameof(HeaderBackground),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur du bandeau de l'en-tête quand la souris est dessus
    /// (nouveau v56). null (défaut) = aucun changement demandé :
    /// le survol garde le léger voile gris d'avant (RA5.1 : défaut
    /// neutre, pas de changement de look par défaut). Dès qu'une
    /// couleur est posée, elle remplace le voile au survol (la
    /// couleur exacte, pas teintée).
    /// En XAML : HeaderHoverBackground="LightBlue".
    /// </summary>
    public static readonly DependencyProperty HeaderHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(HeaderHoverBackground),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur de la bordure de focus de l'en-tête (nouveau v56,
    /// RA4.5.a : les autres champs de la librairie l'avaient déjà,
    /// l'Expander ne l'avait pas — il n'avait pas de focus
    /// clavier). null (défaut) = retombée sur BorderBrush, puis
    /// sur HeaderForeground : le focus clavier reste toujours
    /// visible, même sans rien poser.
    /// En XAML : FocusedBorderBrush="DodgerBlue".
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null));

    /// <summary>Identifie la propriété de dépendance HeaderForeground.</summary>
    public static readonly DependencyProperty HeaderForegroundProperty =
        DependencyProperty.Register(
            nameof(HeaderForeground),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>Identifie la propriété de dépendance HeaderFontSize.</summary>
    public static readonly DependencyProperty HeaderFontSizeProperty =
        DependencyProperty.Register(
            nameof(HeaderFontSize),
            typeof(double),
            typeof(ExpanderCustom),
            new PropertyMetadata(14.0));

    /// <summary>
    /// Graisse du titre. Défaut : SemiBold.
    /// </summary>
    public static readonly DependencyProperty HeaderFontWeightProperty =
        DependencyProperty.Register(
            nameof(HeaderFontWeight),
            typeof(FontWeight),
            typeof(ExpanderCustom),
            new PropertyMetadata(FontWeights.SemiBold));

    /// <summary>
    /// Vrai = le contenu est déplié (visible). TwoWay par défaut : un
    /// Binding en XAML met à jour la propriété liée quand l'utilisateur
    /// clique sur l'en-tête.
    /// </summary>
    public static readonly DependencyProperty IsExpandedProperty =
        DependencyProperty.Register(
            nameof(IsExpanded),
            typeof(bool),
            typeof(ExpanderCustom),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsExpandedChanged));

    /// <summary>
    /// Sens du dépliage : Down (défaut, le contenu s'ouvre sous
    /// l'en-tête) ou Up (le contenu s'ouvre au-dessus).
    /// </summary>
    public static readonly DependencyProperty ExpandDirectionProperty =
        DependencyProperty.Register(
            nameof(ExpandDirection),
            typeof(ExpandDirection),
            typeof(ExpanderCustom),
            new PropertyMetadata(ExpandDirection.Down, OnExpandDirectionChanged));

    /// <summary>
    /// Couleur de la flèche (▸/▾/▴). Défaut : noir.
    /// </summary>
    public static readonly DependencyProperty ArrowColorProperty =
        DependencyProperty.Register(
            nameof(ArrowColor),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>
    /// Marge du contenu déplié (autour du contenu, dans l'expandeur).
    /// Défaut : "0,8,0,0" (8 px entre l'en-tête et le contenu).
    /// </summary>
    public static readonly DependencyProperty ContentPaddingProperty =
        DependencyProperty.Register(
            nameof(ContentPadding),
            typeof(Thickness),
            typeof(ExpanderCustom),
            new PropertyMetadata(new Thickness(0, 8, 0, 0)));

    /// <summary>Identifie la propriété de dépendance CornerRadius.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ExpanderCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Lueur autour de l'expandeur. Défaut : false (pas de lueur).
    /// </summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ExpanderCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>
    /// Portée de la lueur (flou, en px). Défaut : 12.
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ExpanderCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>
    /// Couleur de la lueur. Défaut : Cyan (#FF00D1FF, comme le reste
    /// de la librairie).
    /// </summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ExpanderCustom),
            new PropertyMetadata(Media.Color.FromRgb(0x00, 0xD1, 0xFF), OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). : "3", "Nouveau"). null
    /// (défaut) = pas de pastille. Vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ExpanderCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));


    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight (en haut
    /// à droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ExpanderCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ExpanderCustom expander)
        {
            expander.RefreshNeon();
        }
    }

    // HeaderHoverBackground (v56) : le voile gris de survol du
    // bouton d'en-tête ne doit exister que quand aucune couleur de
    // survol n'est demandée, sinon il teinterait la couleur posée.
    // Depuis la v59, c'est un MultiTrigger du sous-template XAML
    // (survol + HeaderHoverBackground null) qui porte cette
    // condition : plus de reconstruction en code, donc plus de
    // callback (même résultat observable, en direct).

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ExpanderCustom expander)
        {
            expander.RefreshBadge();
        }
    }

    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ExpanderCustom expander)
        {
            expander.RefreshExpanded();
            if (!SilentUpdate.IsSilent)
            {
                expander.RaiseEvent(new RoutedEventArgs(
                    (bool)e.NewValue ? ExpandedEvent : CollapsedEvent, expander));
            }
            expander.LeverChangementExpansionUIA((bool)e.OldValue, (bool)e.NewValue);
        }
    }

    private static void OnExpandDirectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ExpanderCustom expander)
        {
            expander.RefreshDirection();
        }
    }

    #endregion

    #region Événements Expanded / Collapsed

    /// <summary>
    /// Se déclenche quand le contenu se déplie (IsExpanded passe
    /// à vrai : clic sur l'en-tête, code ou Binding), comme
    /// l'Expander de WPF (nouveau v54).
    /// En XAML : Expanded="MonExpander_Expanded".
    /// </summary>
    public static readonly RoutedEvent ExpandedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Expanded),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ExpanderCustom));

    /// <summary>Expanded.</summary>
    public event RoutedEventHandler Expanded
    {
        add => AddHandler(ExpandedEvent, value);
        remove => RemoveHandler(ExpandedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand le contenu se replie (IsExpanded passe
    /// à faux : clic sur l'en-tête, code ou Binding), comme
    /// l'Expander de WPF (nouveau v54).
    /// En XAML : Collapsed="MonExpander_Collapsed".
    /// </summary>
    public static readonly RoutedEvent CollapsedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Collapsed),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ExpanderCustom));

    /// <summary>Collapsed.</summary>
    public event RoutedEventHandler Collapsed
    {
        add => AddHandler(CollapsedEvent, value);
        remove => RemoveHandler(CollapsedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>Titre de l'en-tête (texte ou contenu quelconque).</summary>
    [Category("Données")]
    [Description("Titre de l'en-tête (texte ou contenu quelconque).")]
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Couleur du bandeau derrière l'en-tête.</summary>
    [Category("Apparence")]
    [Description("Couleur du bandeau derrière l'en-tête.")]
    public Brush? HeaderBackground
    {
        get => (Brush?)GetValue(HeaderBackgroundProperty);
        set => SetValue(HeaderBackgroundProperty, value);
    }

    /// <summary>Couleur du bandeau de l'en-tête quand la souris est dessus (nouveau v56).</summary>
    [Category("Apparence")]
    [Description("Couleur du bandeau de l'en-tête quand la souris est dessus (nouveau v56).")]
    public Brush? HeaderHoverBackground
    {
        get => (Brush?)GetValue(HeaderHoverBackgroundProperty);
        set => SetValue(HeaderHoverBackgroundProperty, value);
    }

    /// <summary>Couleur de la bordure de focus de l'en-tête (nouveau v56, RA4.5.a : les autres champs de la librairie l'avaient déjà, l'Expander ne l'avait pas — il n'avait pas de focus clavier).</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure de focus de l'en-tête (nouveau v56, RA4.5.a : les autres champs de la librairie l'avaient déjà, l'Expander ne l'avait pas — il n'avait pas de focus clavier).")]
    public Brush? FocusedBorderBrush
    {
        get => (Brush?)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>HeaderForeground.</summary>
    [Category("Apparence")]
    public Brush HeaderForeground
    {
        get => (Brush)GetValue(HeaderForegroundProperty);
        set => SetValue(HeaderForegroundProperty, value);
    }

    /// <summary>HeaderFontSize.</summary>
    [Category("Disposition")]
    public double HeaderFontSize
    {
        get => (double)GetValue(HeaderFontSizeProperty);
        set => SetValue(HeaderFontSizeProperty, value);
    }

    /// <summary>Graisse du titre.</summary>
    [Category("Comportement")]
    [Description("Graisse du titre.")]
    public FontWeight HeaderFontWeight
    {
        get => (FontWeight)GetValue(HeaderFontWeightProperty);
        set => SetValue(HeaderFontWeightProperty, value);
    }

    /// <summary>Vrai = le contenu est déplié (visible).</summary>
    [Category("Comportement")]
    [Description("Vrai = le contenu est déplié (visible).")]
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <summary>Sens du dépliage : Down (défaut, le contenu s'ouvre sous l'en-tête) ou Up (le contenu s'ouvre au-dessus).</summary>
    [Category("Comportement")]
    [Description("Sens du dépliage : Down (défaut, le contenu s'ouvre sous l'en-tête) ou Up (le contenu s'ouvre au-dessus).")]
    public ExpandDirection ExpandDirection
    {
        get => (ExpandDirection)GetValue(ExpandDirectionProperty);
        set => SetValue(ExpandDirectionProperty, value);
    }

    /// <summary>Couleur de la flèche (▸/▾/▴).</summary>
    [Category("Apparence")]
    [Description("Couleur de la flèche (▸/▾/▴).")]
    public Brush ArrowColor
    {
        get => (Brush)GetValue(ArrowColorProperty);
        set => SetValue(ArrowColorProperty, value);
    }

    /// <summary>Marge du contenu déplié (autour du contenu, dans l'expandeur).</summary>
    [Category("Disposition")]
    [Description("Marge du contenu déplié (autour du contenu, dans l'expandeur).")]
    public Thickness ContentPadding
    {
        get => (Thickness)GetValue(ContentPaddingProperty);
        set => SetValue(ContentPaddingProperty, value);
    }

    /// <summary>CornerRadius.</summary>
    [Category("Apparence")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Lueur autour de l'expandeur.</summary>
    [Category("Néon")]
    [Description("Lueur autour de l'expandeur.")]
    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    /// <summary>Couleur de la lueur.</summary>
    [Category("Néon")]
    [Description("Couleur de la lueur.")]
    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    /// <summary>Portée de la lueur (flou, en px).</summary>
    [Category("Néon")]
    [Description("Portée de la lueur (flou, en px).")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>Texte de la pastille badge (ex. « 3 »).</summary>
    [Category("Badge")]
    [Description("Texte de la pastille badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Fond de la pastille badge.</summary>
    [Category("Badge")]
    [Description("Fond de la pastille badge.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la pastille badge.</summary>
    [Category("Badge")]
    [Description("Couleur du texte de la pastille badge.")]
    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>
    /// Couleur de la bordure de la pastille. null par defaut = blanc.
    /// </summary>
    [Category("Badge")]
    [Description("Couleur de la bordure de la pastille.")]
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>
    /// Épaisseur de la bordure de la pastille. Defaut : 2.
    /// </summary>
    [Category("Badge")]
    [Description("Épaisseur de la bordure de la pastille.")]
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    /// <summary>Coin où se pose la pastille badge.</summary>
    [Category("Badge")]
    [Description("Coin où se pose la pastille badge.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    #endregion

    #region Constructeur

    /// <summary>ExpanderCustom().</summary>
    public ExpanderCustom()
    {
        // Fond blanc + texte noir par défaut (comme CardCustom) : sans ça,
        // le contenu hériterait la couleur claire de la fenêtre — illisible
        // sur fond blanc. Background n'est pas hérité : SetCurrentValue
        // (RA5.3, un Style ou un attribut XAML reprend le dessus).
        // Foreground EST hérité : SetValue (RA5.4, un attribut XAML
        // reprend le dessus, un Setter de Style non — l'héritage du
        // Foreground clair de la fenêtre écraserait un SetCurrentValue).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        // Bordure par défaut (audit Bordure v58) : gris #FFABADB3,
        // épaisseur 1 (RA5.7, comme les autres contrôles). Avant,
        // aucun défaut n'était posé (BorderBrush null, épaisseur
        // 0) : aucune bordure visible tant que l'application n'en
        // posait pas une, alors que l'Expander de WPF montre sa
        // bordure par défaut. Posés en SetCurrentValue (RA5.3).
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele("#FFABADB3"));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        // L'arrêt Tab, c'est l'en-tête (le bouton interne), pas le
        // contrôle entier (nouveau v56, comme l'Expander de WPF :
        // son en-tête est un ToggleButton focusable). Assignation
        // directe : c'est un comportement, aucun Style n'est censé
        // le définir (RA5.5).
        Focusable = false;
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Néon (lueur derrière le contenu)

    // La lueur est appliquée sur le Border externe ("PART_GlowBorder"), PAS sur le
    // contrôle entier : le titre et le contenu restent nets (sinon ClearType
    // désactivé + flou).
    private Border? _glowBorder;
    private Controls.Border? _headerBand;
    private Controls.Border? _headerFocusBorder;
    private Controls.Button? _headerButton;
    private Controls.Border? _contentHost;
    private Controls.ContentPresenter? _contentPresenter;
    private Controls.TextBlock? _arrowText;

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ExpanderCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement d'état
    // ouvert/fermé pour les clients d'accessibilité.
    private void LeverChangementExpansionUIA(bool etaitOuvert, bool estOuvert)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        UIElementAutomationPeer.CreatePeerForElement(this)?.RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            etaitOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            estOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_headerButton != null)
        {
            _headerButton.Click -= OnHeaderClick;
            _headerButton.GotKeyboardFocus -= OnHeaderGotKeyboardFocus;
            _headerButton.LostKeyboardFocus -= OnHeaderLostKeyboardFocus;
        }

        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _headerBand = GetTemplateChild("PART_HeaderBand") as Controls.Border;
        _headerFocusBorder = GetTemplateChild("PART_HeaderFocusBorder") as Controls.Border;
        _headerButton = GetTemplateChild("PART_HeaderButton") as Controls.Button;
        _contentHost = GetTemplateChild("PART_ContentHost") as Controls.Border;
        _contentPresenter = GetTemplateChild("PART_ContentPresenter") as Controls.ContentPresenter;
        _arrowText = GetTemplateChild("PART_ArrowText") as Controls.TextBlock;
        Grid? rootGrid = GetTemplateChild("PART_RootGrid") as Grid;

        if (_headerButton != null)
        {
            _headerButton.Click += OnHeaderClick;
            _headerButton.GotKeyboardFocus += OnHeaderGotKeyboardFocus;
            _headerButton.LostKeyboardFocus += OnHeaderLostKeyboardFocus;
            // Le sous-template du bouton (voile de survol conditionnel)
            // vient du template XAML : rien à poser ici (v59).
        }

        RefreshNeon();
        RefreshExpanded();
        RefreshDirection();
        AttachBadge(rootGrid);
        RefreshBadge();
    }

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

    #region Badge (pastille en surimpression)

    // Pastille badge (v38), créée une seule fois (voir AttachBadge)
    // et ajoutée à la grille racine du template, au-dessus du reste
    // (en Z). Null tant que le template n'est pas appliqué (RA6.4).
    // Le rendu est factorisé dans BadgeHelper (Common.cs) : ici, on
    // ne fait que l'attacher et la rafraîchir.
    private Controls.Border? _badge;

    // Attache la pastille (créée une seule fois) à la grille racine
    // du template. Si le template est réappliqué, on la rattache à
    // la nouvelle grille : Children.Add la détache de l'ancienne.
    private void AttachBadge(Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        if (_badge.Parent == rootGrid) return;
        rootGrid.Children.Add(_badge);
        // La pastille couvre toute la grille (pas juste la cellule
        // 0,0) : son coin est celui du contrôle entier.
        Controls.Grid.SetRowSpan(_badge, Math.Max(1, rootGrid.RowDefinitions.Count));
        Controls.Grid.SetColumnSpan(_badge, Math.Max(1, rootGrid.ColumnDefinitions.Count));
    }

    // Texte, fond et coin pilotés par les DPs BadgeText /
    // BadgeBackground / BadgeForeground / BadgePosition. null =
    // pas de pastille (BadgeText null). Protégée (RA6.1) : les
    // callbacks des DPs peuvent arriver avant OnApplyTemplate.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template

    // Le template vit en XAML (Model/ExpanderCustom.xaml, v59) :
    // grille 2 rangées, fond PART_GlowBorder (RowSpan 2), bandeau
    // PART_HeaderBand (fond = HeaderHoverBrushConverter :
    // HeaderHoverBackground au survol du bouton, sinon
    // HeaderBackground — binding ElementName sur PART_HeaderButton),
    // bouton PART_HeaderButton (focusable, Cursor Hand, police du
    // titre ; sous-template ressource XAML avec voile de survol
    // conditionnel), titre PART_HeaderPresenter, flèche
    // PART_ArrowText, bordure de focus PART_HeaderFocusBorder
    // (FirstNonNullBrushConverter, montrée en code), contenu
    // PART_ContentHost / PART_ContentPresenter (marge ContentPadding).
    // Aucun trigger dans le template principal, comme avant.

    // Focus clavier sur l'en-tête (nouveau v56) : la bordure de
    // focus ne s'affiche que si le focus vient du clavier (Tab),
    // pas après un clic souris — même règle que le
    // FocusVisualStyle de WPF. IsKeyboardFocused seul ne suffit
    // pas : un clic donne aussi le focus clavier au bouton. On
    // regarde donc le dernier périphérique d'entrée utilisé.
    private void OnHeaderGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_headerFocusBorder == null) return;
        _headerFocusBorder.Visibility =
            InputManager.Current.MostRecentInputDevice is KeyboardDevice
                ? Visibility.Visible
                : Visibility.Collapsed;
    }

    private void OnHeaderLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_headerFocusBorder != null)
            _headerFocusBorder.Visibility = Visibility.Collapsed;
    }

    // Clic sur l'en-tête : on bascule l'état, RefreshExpanded (via le
    // callback du DP) met à jour le contenu et la flèche.
    private void OnHeaderClick(object sender, RoutedEventArgs e)
    {
        // SetCurrentValue : le clic met à jour la source du
        // Binding TwoWay au lieu de le détruire (RA2.5).
        SetCurrentValue(IsExpandedProperty, !IsExpanded);
    }

    private void RefreshExpanded()
    {
        if (_contentPresenter == null || _arrowText == null || _contentHost == null) return;

        // Le contenu apparaît / disparaît. On cache aussi l'hôte :
        // sans ça, sa marge (12 px en bas) laisserait du vide sous
        // l'en-tête quand c'est replié.
        _contentPresenter.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;
        _contentHost.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;

        // Flèche : ▸ replié, ▾ déplié vers le bas, ▴ déplié vers le haut.
        _arrowText.Text = IsExpanded
            ? (ExpandDirection == ExpandDirection.Up ? "▴" : "▾")
            : "▸";
    }

    private void RefreshDirection()
    {
        if (_headerBand == null || _contentHost == null) return;

        // Down (défaut) : l'en-tête en haut (rangée 0), le contenu en
        // dessous (rangée 1). Up : l'inverse, le contenu se déplie
        // vers le haut.
        int headerRow = ExpandDirection == ExpandDirection.Up ? 1 : 0;
        int contentRow = ExpandDirection == ExpandDirection.Up ? 0 : 1;
        _headerBand.SetValue(Controls.Grid.RowProperty, headerRow);
        _contentHost.SetValue(Controls.Grid.RowProperty, contentRow);

        // ContentPadding.Top (8 par défaut) est l'espace entre l'en-tête
        // et le contenu en mode Down, mais l'espace extérieur en mode Up :
        // on compense ici pour garder 12 px dehors et 8 px entre
        // l'en-tête et le contenu dans les deux sens.
        _contentHost.Margin = ExpandDirection == ExpandDirection.Up
            ? new Thickness(12, 4, 12, 8)
            : new Thickness(12, 0, 12, 12);

        RefreshExpanded(); // la flèche dépend de la direction
    }

    #endregion

}

/// <summary>
/// Convertisseur du fond du bandeau de l'ExpanderCustom (v56,
/// rendu public top-level en v59 pour être instanciable depuis le
/// template XAML — il était une classe privée imbriquée quand le
/// template était construit en code). Valeurs =
/// [HeaderHoverBackground, HeaderBackground, IsMouseOver du bouton
/// d'en-tête]. Au survol avec une couleur de survol posée, c'est
/// elle ; sinon HeaderBackground (null accepté : bandeau
/// transparent, comme avant). API additive (v59) : aucun membre
/// existant n'est modifié.
/// </summary>
public sealed class HeaderHoverBrushConverter : IMultiValueConverter
{
    /// <summary>Convert(object[], Type, object, CultureInfo).</summary>
    public object? Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        bool survol = values.Length > 2 && values[2] is true;
        if (survol && values.Length > 0 && values[0] is Brush survolBrush)
            return survolBrush;
        return values.Length > 1 && values[1] is Brush fond ? fond : null;
    }

    /// <summary>ConvertBack(object, Type[], object, CultureInfo).</summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="ExpanderCustom"/> :
/// motif ExpandCollapse sur IsExpanded, type Group comme
/// l'Expander de base. Les enfants ne sont pas filtrés : le
/// contenu déplié reste accessible dans l'arbre UIA.
/// </summary>
public class ExpanderCustomAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider
{
    /// <summary>Crée le peer pour l'Expander donné.</summary>
    public ExpanderCustomAutomationPeer(ExpanderCustom owner) : base(owner) { }

    private ExpanderCustom Controle => (ExpanderCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ExpanderCustom);

    // GetPattern est le chemin des vrais clients UIA
    // (GetPatternProvider → GetWrappedPattern → GetPattern) :
    // sans cette surcharge, le GetPattern de base rend null
    // et le motif implémenté par ce peer est invisible aux
    // lecteurs d'écran (audit 2026-12-05 — les scénarios
    // testaient par cast direct, ce qui masquait le trou).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.ExpandCollapse ? this : base.GetPattern(patternInterface);

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetNameCore de base passe par
    // GetPlainText, qui appelle Content.ToString() sans garde
    // (ExpanderCustom est un ContentControl). Repli gardé :
    // le texte du Header, résolu par la résolution gardée du
    // ComboBox (getter/ToString hostiles → chaîne vide) —
    // c'est aussi le nom qu'annonce le peer de l'Expander de
    // base (texte de l'en-tête).
    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try
        {
            string nom = base.GetNameCore();
            if (!string.IsNullOrEmpty(nom)) return nom;
        }
        catch
        {
            // Repli Header ci-dessous.
        }
        object? header = Controle.Header;
        if (header == null) return string.Empty;
        return header as string ?? ComboBoxCustom.ResoudreTexteAffiche(header, null);
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => Controle.IsExpanded
        ? ExpandCollapseState.Expanded
        : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public void Expand()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.IsExpanded = true;
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.IsExpanded = false;
    }
}
