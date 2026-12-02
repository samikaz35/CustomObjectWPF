// CustomObjectWPF — ExpanderCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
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
    Down,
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
public class ExpanderCustom : ContentControl
{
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
            new PropertyMetadata(null, OnHeaderHoverBackgroundChanged));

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

    public static readonly DependencyProperty HeaderForegroundProperty =
        DependencyProperty.Register(
            nameof(HeaderForeground),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(Media.Brushes.Black));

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
    /// Texte de la pastille badge (ex. : "3", "Nouveau"). null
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

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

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

    // HeaderHoverBackground posé / retiré (nouveau v56) : le
    // voile gris de survol du bouton d'en-tête ne doit exister que
    // quand aucune couleur de survol n'est demandée, sinon il
    // teinterait la couleur posée. On reconstruit le template du
    // bouton avec ou sans voile (même principe que le template
    // reconstruit du TimePickerCustom quand TimeFormat change).
    private static void OnHeaderHoverBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ExpanderCustom expander && expander._headerButton != null)
        {
            expander._headerButton.Template =
                BuildHeaderButtonTemplate(expander.HeaderHoverBackground == null);
        }
    }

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

    public event RoutedEventHandler Collapsed
    {
        add => AddHandler(CollapsedEvent, value);
        remove => RemoveHandler(CollapsedEvent, value);
    }

    #endregion

    #region Propriétés

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public Brush? HeaderBackground
    {
        get => (Brush?)GetValue(HeaderBackgroundProperty);
        set => SetValue(HeaderBackgroundProperty, value);
    }

    public Brush? HeaderHoverBackground
    {
        get => (Brush?)GetValue(HeaderHoverBackgroundProperty);
        set => SetValue(HeaderHoverBackgroundProperty, value);
    }

    public Brush? FocusedBorderBrush
    {
        get => (Brush?)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    public Brush HeaderForeground
    {
        get => (Brush)GetValue(HeaderForegroundProperty);
        set => SetValue(HeaderForegroundProperty, value);
    }

    public double HeaderFontSize
    {
        get => (double)GetValue(HeaderFontSizeProperty);
        set => SetValue(HeaderFontSizeProperty, value);
    }

    public FontWeight HeaderFontWeight
    {
        get => (FontWeight)GetValue(HeaderFontWeightProperty);
        set => SetValue(HeaderFontWeightProperty, value);
    }

    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public ExpandDirection ExpandDirection
    {
        get => (ExpandDirection)GetValue(ExpandDirectionProperty);
        set => SetValue(ExpandDirectionProperty, value);
    }

    public Brush ArrowColor
    {
        get => (Brush)GetValue(ArrowColorProperty);
        set => SetValue(ArrowColorProperty, value);
    }

    public Thickness ContentPadding
    {
        get => (Thickness)GetValue(ContentPaddingProperty);
        set => SetValue(ContentPaddingProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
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

    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>
    /// Couleur de la bordure de la pastille. null par defaut = blanc.
    /// </summary>
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>
    /// Épaisseur de la bordure de la pastille. Defaut : 2.
    /// </summary>
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    #endregion

    #region Constructeur

    public ExpanderCustom()
    {
        Template = BuildTemplate();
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

    // La lueur est appliquée sur le Border externe ("glowBorder"), PAS sur le
    // contrôle entier : le titre et le contenu restent nets (sinon ClearType
    // désactivé + flou).
    private Border? _glowBorder;
    private Controls.Border? _headerBand;
    private Controls.Border? _headerFocusBorder;
    private Controls.Button? _headerButton;
    private Controls.Border? _contentHost;
    private Controls.ContentPresenter? _contentPresenter;
    private Controls.TextBlock? _arrowText;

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

        _glowBorder = Template.FindName("glowBorder", this) as Border;
        _headerBand = Template.FindName("headerBand", this) as Controls.Border;
        _headerFocusBorder = Template.FindName("headerFocusBorder", this) as Controls.Border;
        _headerButton = Template.FindName("headerButton", this) as Controls.Button;
        _contentHost = Template.FindName("contentHost", this) as Controls.Border;
        _contentPresenter = Template.FindName("contentPresenter", this) as Controls.ContentPresenter;
        _arrowText = Template.FindName("arrowText", this) as Controls.TextBlock;
        Grid? rootGrid = Template.FindName("rootGrid", this) as Grid;

        if (_headerButton != null)
        {
            _headerButton.Click += OnHeaderClick;
            _headerButton.GotKeyboardFocus += OnHeaderGotKeyboardFocus;
            _headerButton.LostKeyboardFocus += OnHeaderLostKeyboardFocus;
            // Voile de survol seulement si aucune couleur de survol
            // n'est posée (voir OnHeaderHoverBackgroundChanged).
            _headerButton.Template = BuildHeaderButtonTemplate(HeaderHoverBackground == null);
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

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : DEUX couches superposées.
        // - "glowBorder" : le fond + la bordure (c'est elle qui porte la
        //   lueur néon, sur les 2 rangées).
        // - le reste : l'en-tête + le contenu, SANS effet -> reste net
        //   et lisible.
        FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
        rootGrid.Name = "rootGrid";

        FrameworkElementFactory row0 = new(typeof(RowDefinition));
        row0.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        FrameworkElementFactory row1 = new(typeof(RowDefinition));
        row1.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        rootGrid.AppendChild(row0);
        rootGrid.AppendChild(row1);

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

        // Bandeau de l'en-tête : sa couleur est HeaderBackground (null =
        // transparent, invisible). Il suit les coins arrondis du contrôle
        // (comme CardCustom).
        FrameworkElementFactory headerBand = new(typeof(Controls.Border));
        headerBand.Name = "headerBand";
        headerBand.SetValue(Controls.Grid.RowProperty, 0);
        // Fond du bandeau (nouveau v56) : HeaderHoverBackground au
        // survol du bouton d'en-tête, sinon HeaderBackground. Le
        // convertisseur retombe sur HeaderBackground quand
        // HeaderHoverBackground est null : aucun changement par
        // défaut (le voile gris du bouton reste le survol d'avant).
        MultiBinding headerBackgroundBinding = new() { Converter = new HeaderHoverBrushConverter() };
        headerBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(HeaderHoverBackground)) { RelativeSource = templatedParent });
        headerBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(HeaderBackground)) { RelativeSource = templatedParent });
        headerBackgroundBinding.Bindings.Add(new WPF.Data.Binding("IsMouseOver") { ElementName = "headerButton" });
        headerBand.SetBinding(
            Controls.Border.BackgroundProperty, headerBackgroundBinding);
        headerBand.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

        // Le bouton de l'en-tête : transparent, il couvre tout le bandeau
        // et c'est lui qui capte le clic (toute la largeur, pas juste le
        // titre). Focusable au clavier (nouveau v56) : c'est l'arrêt
        // Tab de l'en-tête, et la classe de base Button gère déjà
        // Entrée / Espace -> Click (RA4.3 : on ne répète pas le
        // clavier de la base, sinon double bascule). Le visuel de
        // focus est notre bordure (headerFocusBorder), donc on
        // éteint celui du thème (FocusVisualStyle = null, comme les
        // pastilles du ColorPickerCustom).
        FrameworkElementFactory headerButton = new(typeof(Controls.Button));
        headerButton.Name = "headerButton";
        headerButton.SetValue(FrameworkElement.FocusableProperty, true);
        headerButton.SetValue(Controls.Control.IsTabStopProperty, true);
        headerButton.SetValue(Controls.Control.FocusVisualStyleProperty, null);
        headerButton.SetValue(FrameworkElement.CursorProperty, System.Windows.Input.Cursors.Hand);
        headerButton.SetValue(Controls.Control.TemplateProperty, BuildHeaderButtonTemplate(true));
        // La police du titre est posée sur le bouton : elle est héritée
        // par le TextBlock généré pour un Header en texte (un
        // ContentPresenter n'a pas de propriétés de police).
        headerButton.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(HeaderFontSize)) { RelativeSource = templatedParent });
        headerButton.SetBinding(
            Controls.Control.FontWeightProperty,
            new WPF.Data.Binding(nameof(HeaderFontWeight)) { RelativeSource = templatedParent });
        headerButton.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(HeaderForeground)) { RelativeSource = templatedParent });

        // Grille de l'en-tête : [titre | flèche]. Marge 12 px sur les
        // côtés (comme le contenu, pour aligner titre et contenu).
        FrameworkElementFactory headerGrid = new(typeof(Controls.Grid));
        headerGrid.SetValue(FrameworkElement.MarginProperty, new Thickness(12, 8, 12, 8));
        FrameworkElementFactory colTitle = new(typeof(ColumnDefinition));
        colTitle.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colArrow = new(typeof(ColumnDefinition));
        colArrow.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        headerGrid.AppendChild(colTitle);
        headerGrid.AppendChild(colArrow);

        FrameworkElementFactory headerPresenter = new(typeof(Controls.ContentPresenter));
        headerPresenter.Name = "headerPresenter";
        headerPresenter.SetValue(Controls.Grid.ColumnProperty, 0);
        headerPresenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        headerPresenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding(nameof(Header)) { RelativeSource = templatedParent });

        FrameworkElementFactory arrowText = new(typeof(Controls.TextBlock));
        arrowText.Name = "arrowText";
        arrowText.SetValue(Controls.Grid.ColumnProperty, 1);
        arrowText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrowText.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
        arrowText.SetValue(Controls.TextBlock.TextProperty, "▸"); // état initial : replié (RefreshExpanded corrige au chargement)
        arrowText.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(HeaderFontSize)) { RelativeSource = templatedParent });
        arrowText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(ArrowColor)) { RelativeSource = templatedParent });

        headerGrid.AppendChild(headerPresenter);
        headerGrid.AppendChild(arrowText);
        headerButton.AppendChild(headerGrid);

        // Bordure de focus clavier (nouveau v56) : par-dessus
        // l'en-tête, invisible tant que le bouton d'en-tête n'a
        // pas le focus clavier (voir OnHeaderGotKeyboardFocus).
        // Elle ne capte
        // pas les clics. Couleur : FocusedBorderBrush, sinon
        // BorderBrush, sinon HeaderForeground (toujours visible).
        FrameworkElementFactory headerFocusBorder = new(typeof(Controls.Border));
        headerFocusBorder.Name = "headerFocusBorder";
        headerFocusBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(2));
        headerFocusBorder.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        headerFocusBorder.SetValue(UIElement.IsHitTestVisibleProperty, false);
        headerFocusBorder.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        headerFocusBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
        MultiBinding focusBorderBrushBinding = new() { Converter = new FirstNonNullBrushConverter() };
        focusBorderBrushBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
        focusBorderBrushBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        focusBorderBrushBinding.Bindings.Add(new WPF.Data.Binding(nameof(HeaderForeground)) { RelativeSource = templatedParent });
        headerFocusBorder.SetBinding(
            Controls.Border.BorderBrushProperty, focusBorderBrushBinding);

        FrameworkElementFactory headerHost = new(typeof(Controls.Grid));
        headerHost.AppendChild(headerButton);
        headerHost.AppendChild(headerFocusBorder);
        headerBand.AppendChild(headerHost);

        // Hôte du contenu : il porte les marges latérales (12 px, pour
        // aligner le contenu avec le titre) et l'espace extérieur du côté
        // opposé à l'en-tête ; le presenter porte ContentPadding. Ses
        // marges verticales sont ajustées en code par RefreshDirection
        // (le sens change quel côté est dehors).
        FrameworkElementFactory contentHost = new(typeof(Controls.Border));
        contentHost.Name = "contentHost";
        contentHost.SetValue(Controls.Grid.RowProperty, 1);
        contentHost.SetValue(FrameworkElement.MarginProperty, new Thickness(12, 0, 12, 12));

        FrameworkElementFactory contentPresenter = new(typeof(Controls.ContentPresenter));
        contentPresenter.Name = "contentPresenter";
        contentPresenter.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed); // état initial : replié (RefreshExpanded corrige au chargement)
        contentPresenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding(nameof(Content)) { RelativeSource = templatedParent });
        contentPresenter.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(ContentPadding)) { RelativeSource = templatedParent });

        contentHost.AppendChild(contentPresenter);

        rootGrid.AppendChild(border);
        rootGrid.AppendChild(headerBand);
        rootGrid.AppendChild(contentHost);

        Controls.ControlTemplate template = new(typeof(ExpanderCustom));
        template.VisualTree = rootGrid;

        // La bordure de focus clavier (headerFocusBorder) est
        // montrée / cachée en code (OnHeaderGotKeyboardFocus) :
        // un trigger sur IsKeyboardFocused l'afficherait aussi
        // après un clic souris, ce que le FocusVisualStyle de WPF
        // ne fait pas.

        return template;
    }

    // Bouton transparent de l'en-tête (comme le bouton du champ du
    // ComboBox) : un Border transparent + le contenu étiré, avec un
    // léger voile gris au survol (l'en-tête est cliquable).
    // avecVoile : vrai = le léger voile gris de survol d'avant
    // (HeaderHoverBackground null) ; faux = pas de voile, la
    // couleur de survol posée s'affiche telle quelle sur le
    // bandeau (nouveau v56).
    private static Controls.ControlTemplate BuildHeaderButtonTemplate(bool avecVoile)
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "headerButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

        // NOTE : "Content" en chaîne, pas nameof(Content) : le
        // TemplatedParent de ce template est le Button (headerButton),
        // pas l'ExpanderCustom.
        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content")
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);

        border.AppendChild(presenter);

        Controls.ControlTemplate template = new(typeof(Controls.Button));
        template.VisualTree = border;

        // Survol : léger voile gris (visible sur fond clair : l'en-tête
        // est blanc par défaut, et sur un HeaderBackground coloré).
        // Seulement quand aucune HeaderHoverBackground n'est posée :
        // sinon le bandeau porte déjà la couleur de survol exacte.
        if (avecVoile)
        {
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "headerButtonBorder",
                Value = PinceauHelper.Gele(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
            });
            template.Triggers.Add(hoverTrigger);
        }

        return template;
    }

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

    // Convertisseur du fond du bandeau (nouveau v56) : valeurs =
    // [HeaderHoverBackground, HeaderBackground, IsMouseOver du
    // bouton d'en-tête]. Au survol avec une couleur de survol
    // posée, c'est elle ; sinon HeaderBackground (null accepté :
    // bandeau transparent, comme avant).
    private sealed class HeaderHoverBrushConverter : IMultiValueConverter
    {
        public object? Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            bool survol = values.Length > 2 && values[2] is true;
            if (survol && values.Length > 0 && values[0] is Brush survolBrush)
                return survolBrush;
            return values.Length > 1 && values[1] is Brush fond ? fond : null;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
