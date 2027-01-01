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
/// Clavier : l'en-tête est un vrai arrêt Tab —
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
[TemplatePart(Name = "PART_HeaderPresenter", Type = typeof(GuardedContentPresenter))]
[TemplatePart(Name = "PART_ArrowText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_HeaderFocusBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_ContentHost", Type = typeof(Border))]
[TemplatePart(Name = "PART_ContentPresenter", Type = typeof(GuardedContentPresenter))]
public class ExpanderCustom : ContentControl
{

    // Le template vit en XAML (Model/ExpanderCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur ExpanderCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static ExpanderCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ExpanderCustom),
            new FrameworkPropertyMetadata(typeof(ExpanderCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(ExpanderCustom));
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
            new PropertyMetadata(null, OnHeaderChanged, FreezableHelper.CoercerContenuPour(() => HeaderProperty)));

    // Le nom UIA du bouton d'en-tête suit le Header : sans ce
    // callback, un Header posé après OnApplyTemplate laissait le
    // bouton focalisé sans nom pour le lecteur d'écran.
    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ExpanderCustom expander) expander.NommerBoutonEnTete();
    }

    // E3 : trio d'affichage de l'en-tête,
    // parité HeaderedContentControl — avant, un Header non
    // textuel ne pouvait pas être mis en forme (pas de
    // template, pas de sélecteur, pas de format). AJOUT
    // d'API : 3 propriétés nouvelles, compteurs à mettre à
    // jour au rapport.
    /// <summary>
    /// Template d'affichage du Header (comme
    /// HeaderedContentControl.HeaderTemplate). null (défaut)
    /// = affichage standard du contenu.
    /// </summary>
    public static readonly DependencyProperty HeaderTemplateProperty =
        DependencyProperty.Register(
            nameof(HeaderTemplate),
            typeof(DataTemplate),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, OnHeaderTemplateChangedGarde, FreezableHelper.CoercerTemplatePour(() => HeaderTemplateProperty)));

    // Retrait préventif du sélecteur gardé du présentateur
    // d'en-tête avant l'arrivée d'un HeaderTemplate consommateur
    // : ce callback part avant la propagation du TemplateBinding
    // vers le présentateur — zéro Error 25 sur pose dynamique.
    private static void OnHeaderTemplateChangedGarde(
        DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ExpanderCustom expander && e.NewValue != null)
            TexteAfficheGarde.RetirerGardeAvantTemplate(
                expander.GetTemplateChild("PART_HeaderPresenter") as Controls.ContentPresenter);
    }

    /// <summary>
    /// Sélecteur de template du Header (comme
    /// HeaderedContentControl.HeaderTemplateSelector).
    /// null (défaut) = pas de sélecteur.
    /// </summary>
    public static readonly DependencyProperty HeaderTemplateSelectorProperty =
        DependencyProperty.Register(
            nameof(HeaderTemplateSelector),
            typeof(DataTemplateSelector),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerSelecteurPour(() => HeaderTemplateSelectorProperty)));

    /// <summary>
    /// Format d'affichage du Header quand c'est une valeur
    /// formatable (comme
    /// HeaderedContentControl.HeaderStringFormat). null
    /// (défaut) = pas de format. Plafond de sécurité : un
    /// format qui amplifierait la sortie (alignement ou
    /// précision géants, ex. « {0,-100000000} ») devient null
    /// en valeur effective (texte brut affiché, la source d'un
    /// Binding garde sa valeur) — voir
    /// BornesSecurite.FormatCompositeSur.
    /// </summary>
    public static readonly DependencyProperty HeaderStringFormatProperty =
        DependencyProperty.Register(
            nameof(HeaderStringFormat),
            typeof(string),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, null, BornesSecurite.CoercerFormatComposite));

    /// <summary>
    /// Couleur du bandeau derrière l'en-tête. null par défaut (pas de
    /// bandeau : le titre est sur le fond de l'expandeur).
    /// </summary>
    public static readonly DependencyProperty HeaderBackgroundProperty =
        DependencyProperty.Register(
            nameof(HeaderBackground),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HeaderBackgroundProperty)));

    /// <summary>
    /// Couleur du bandeau de l'en-tête quand la souris est dessus
    /// . null (défaut) = aucun changement demandé :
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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HeaderHoverBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Couleur du titre de l'en-tête. null (défaut, E9
    /// audit 2026-12-05) = Foreground de l'expandeur (le
    /// titre suit le thème) ; avant, le noir codé en dur
    /// restait noir sur fond sombre. Posée, elle prime
    /// (MultiBinding FirstNonNullBrush dans le template).
    /// </summary>
    public static readonly DependencyProperty HeaderForegroundProperty =
        DependencyProperty.Register(
            nameof(HeaderForeground),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HeaderForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance HeaderFontSize.</summary>
    public static readonly DependencyProperty HeaderFontSizeProperty =
        DependencyProperty.Register(
            nameof(HeaderFontSize),
            typeof(double),
            typeof(ExpanderCustom),
            new PropertyMetadata(14.0, null, CoerceHeaderFontSize));

    // Coercition (re-vérification cycle de vie/hostiles
    // 2026-12-06, harmonisation TabFontSize) : une taille de
    // police finie extrême (1e308) débordait la mesure du
    // texte en +Infini (Measure rejette) ; plafond 1024,
    // non fini ou <= 0 -> défaut 14.
    private static object CoerceHeaderFontSize(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return Compat.EstFini(v) && v > 0 ? Math.Min(v, 1024.0) : 14.0;
    }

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
    /// Couleur de la flèche (▸/▾/▴). null (défaut, E9 audit
    /// 2026-12-05) = HeaderForeground, sinon Foreground —
    /// la flèche suit le titre et le thème. Posée, elle
    /// prime (MultiBinding FirstNonNullBrush).
    /// </summary>
    public static readonly DependencyProperty ArrowColorProperty =
        DependencyProperty.Register(
            nameof(ArrowColor),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ArrowColorProperty)));

    /// <summary>
    /// Marge du contenu déplié (autour du contenu, dans l'expandeur).
    /// Défaut : "0,8,0,0" (8 px entre l'en-tête et le contenu).
    /// </summary>
    public static readonly DependencyProperty ContentPaddingProperty =
        DependencyProperty.Register(
            nameof(ContentPadding),
            typeof(Thickness),
            typeof(ExpanderCustom),
            new PropertyMetadata(new Thickness(0, 8, 0, 0), OnContentPaddingChanged));

    private static void OnContentPaddingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // E8 : la marge du présentateur est posée en code
        // (retournée en mode Up), donc un changement de
        // ContentPadding doit repasser par RefreshDirection.
        if (d is ExpanderCustom expander) expander.RefreshDirection();
    }

    /// <summary>Identifie la propriété de dépendance CornerRadius.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ExpanderCustom),
            new PropertyMetadata(new CornerRadius(10), OnCornerRadiusChanged, CoerceCornerRadius));

    // Garde géométrique des rayons (X3, audit 2026-12-05 —
    // même garde que DividerCustom.CoerceCornerRadius, RA5.8).
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon) =>
        Compat.EstFini(rayon) ? Compat.Borner(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;

    private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // E12 : les coins du bandeau sont posés en code
        // (haut seulement en Down déplié, bas seulement en
        // Up déplié, pleins replié).
        if (d is ExpanderCustom expander) expander.RefreshHeaderCorners();
    }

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
    /// Portée de la lueur (flou, en px). Défaut : 20.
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
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ExpanderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ExpanderCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;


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

    // HeaderHoverBackground : le voile gris de survol du bouton
    // d'en-tête ne doit exister que quand aucune couleur de
    // survol n'est demandée, sinon il teinterait la couleur
    // posée. Depuis la v59, c'est un MultiTrigger du
    // sous-template XAML (survol + HeaderHoverBackground null)
    // qui porte cette condition : plus de reconstruction en
    // code, donc plus de callback (même résultat observable, en
    // direct).

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ExpanderCustom expander)
        {
            expander.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(expander, e.OldValue as string, e.NewValue as string);
        }
    }

    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ExpanderCustom expander)
        {
            // E7 : ordre visuel -> UIA -> événement routé. Un client
            // d'accessibilité qui réagit au PropertyChanged UIA voit
            // déjà l'état visuel à jour, et un handler
            // Expanded/Collapsed qui interroge UIA voit l'état annoncé.
            expander.RefreshExpanded();
            expander.LeverChangementExpansionUIA((bool)e.OldValue, (bool)e.NewValue);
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
    /// l'Expander de WPF.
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
    /// l'Expander de WPF.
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

    /// <summary>Template d'affichage du Header. null (défaut) = affichage standard.</summary>
    [Category("Données")]
    [Description("Template d'affichage du Header. null (défaut) = affichage standard.")]
    public DataTemplate? HeaderTemplate
    {
        get => (DataTemplate?)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    /// <summary>Sélecteur de template du Header. null (défaut) = pas de sélecteur.</summary>
    [Category("Données")]
    [Description("Sélecteur de template du Header. null (défaut) = pas de sélecteur.")]
    public DataTemplateSelector? HeaderTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(HeaderTemplateSelectorProperty);
        set => SetValue(HeaderTemplateSelectorProperty, value);
    }

    /// <summary>Format d'affichage du Header. null (défaut) = pas de format.</summary>
    [Category("Données")]
    [Description("Format d'affichage du Header. null (défaut) = pas de format.")]
    public string? HeaderStringFormat
    {
        get => (string?)GetValue(HeaderStringFormatProperty);
        set => SetValue(HeaderStringFormatProperty, value);
    }

    /// <summary>Couleur du bandeau derrière l'en-tête.</summary>
    [Category("Apparence")]
    [Description("Couleur du bandeau derrière l'en-tête.")]
    public Brush? HeaderBackground
    {
        get => (Brush?)GetValue(HeaderBackgroundProperty);
        set => SetValue(HeaderBackgroundProperty, value);
    }

    /// <summary>Couleur du bandeau de l'en-tête quand la souris est dessus.</summary>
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

    /// <summary>Couleur du titre de l'en-tête. null (défaut) = Foreground.</summary>
    [Category("Apparence")]
    [Description("Couleur du titre de l'en-tête. null (défaut) = Foreground.")]
    public Brush? HeaderForeground
    {
        get => (Brush?)GetValue(HeaderForegroundProperty);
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

    /// <summary>Couleur de la flèche (▸/▾/▴). null (défaut) = HeaderForeground, sinon Foreground.</summary>
    [Category("Apparence")]
    [Description("Couleur de la flèche (▸/▾/▴). null (défaut) = HeaderForeground, sinon Foreground.")]
    public Brush? ArrowColor
    {
        get => (Brush?)GetValue(ArrowColorProperty);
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

    // Foreground noir par défaut, pas relié au thème
    // (rapport Samuel 2026-12-16, voir constructeur).

    // X4 : pinceau de bordure par défaut partagé et gelé, une
    // seule instance pour tous les expandeurs.
    private static readonly Brush BordureParDefaut = PinceauHelper.Gele("#FFABADB3");

    /// <summary>ExpanderCustom().</summary>
    public ExpanderCustom()
    {
        // Animations v0.2.0 : branchement du moteur partagé
        // (pilote) — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
        // Survol relie au theme par defaut (v0.2.6, remarque
        // Samuel : HoverBackground sans couleur / pas relie au
        // theme sur la majorite des controles). ThemeBorder
        // (Accent pour les bordures), retombee historique sans
        // theme ; valeur posee (XAML/code/Binding, Transparent
        // ou null explicite compris) toujours gagnante.
        _ = new ThemeBrushFallback(this, HeaderHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        // Fond blanc + texte noir par défaut (comme CardCustom) : sans ça,
        // le contenu hériterait la couleur claire de la fenêtre — illisible
        // sur fond blanc. Background n'est pas hérité : SetCurrentValue
        // (RA5.3, un Style ou un attribut XAML reprend le dessus).
        // Foreground EST hérité : SetValue (RA5.4, un attribut XAML
        // reprend le dessus, un Setter de Style non — l'héritage du
        // Foreground clair de la fenêtre écraserait un SetCurrentValue).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        // Foreground noir par défaut, PAS relié au thème
        // (rapport Samuel 2026-12-16 : fond blanc par défaut +
        // texte thème blanc en sombre = illisible). Un
        // Foreground posé par l'utilisateur gagne toujours.
        SetValue(ForegroundProperty, Media.Brushes.Black);
        // Bordure par défaut : gris #FFABADB3, épaisseur 1 (RA5.7,
        // comme les autres contrôles). Avant, aucun défaut n'était
        // posé (BorderBrush null, épaisseur 0) : aucune bordure
        // visible tant que l'application n'en posait pas une, alors
        // que l'Expander de WPF montre sa bordure par défaut. Posés
        // en SetCurrentValue (RA5.3).
        SetCurrentValue(BorderBrushProperty, BordureParDefaut);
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
    private Grid? _rootGrid;

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ExpanderCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement d'état
    // ouvert/fermé pour les clients d'accessibilité.
    // FromElement (pas CreatePeerForElement) : parité avec
    // Expander.OnIsExpandedChanged de base — créer le peer
    // ici le matérialisait à chaque bascule dès qu'un client
    // écoutait n'importe quel PropertyChanged, même sans
    // jamais interroger cet Expander.
    private void LeverChangementExpansionUIA(bool etaitOuvert, bool estOuvert)
    {
        UiaHelper.LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(this), 
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            etaitOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            estOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    // Nom UIA de l'en-tête, résolution unique partagée par le
    // peer (GetNameCore) et le nom du bouton focalisé :
    // AutomationProperties.Name, sinon le nom de
    // l'étiquette LabeledBy (gardé), sinon le texte du
    // Header résolu gardé (marqueurs d'accès retirés pour
    // une chaîne, comme les peers de base). Jamais le
    // Content : ExpanderCustom est un ContentControl, et le
    // GetPlainText de base nommait l'Expander par son
    // contenu (« Contenu » devenait le nom, Header ignoré).
    internal string NomEnTeteUIA()
    {
        string nom = AutomationProperties.GetName(this);
        if (!string.IsNullOrEmpty(nom)) return nom;
        try
        {
            AutomationPeer? etiquette = AutomationProperties.GetLabeledBy(this) is { } elementEtiquette
                ? UIElementAutomationPeer.CreatePeerForElement(elementEtiquette) : null;
            string nomEtiquette = etiquette?.GetName() ?? string.Empty;
            if (!string.IsNullOrEmpty(nomEtiquette)) return nomEtiquette;
        }
        catch
        {
            // Étiquette hostile : repli Header ci-dessous.
        }
        object? header = Header;
        if (header == null) return string.Empty;
        return RetirerMarqueursAcces(header is string texte
            ? texte
            : ComboBoxCustom.ResoudreTexteAffiche(header, null));
    }

    // Nomme le bouton d'en-tête focalisé : son Content est un
    // Grid (présentateur + flèche), donc son peer de base rend
    // un nom vide — au Tab, le lecteur d'écran annonçait «
    // bouton » sans libellé (TransmettreNomUia ne transmet que
    // le Name posé par l'app sur l'Expander, pas le Header).
    // SetCurrentValue par-dessus le Binding de TransmettreNomUia
    // : un AutomationProperties.Name posé ou retiré après coup
    // re-déclenche ce nommage via OnPropertyChanged, et le
    // Binding continue de transmettre HelpText/LabeledBy.
    private void NommerBoutonEnTete()
    {
        if (_headerButton == null) return;
        _headerButton.SetCurrentValue(
            AutomationProperties.NameProperty, NomEnTeteUIA());
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        if (e.Property == AutomationProperties.NameProperty
            || e.Property == AutomationProperties.LabeledByProperty)
            NommerBoutonEnTete();
        // E8 : la marge de l'hôte de contenu dérive de
        // Padding (héritée de Control, pas de callback à la
        // déclaration) — même patron que ButtonCustom.
        if (e.Property == PaddingProperty)
            RefreshDirection();
    }

    // Équivalent gardé de AccessText.RemoveAccessKeyMarker
    // (interne à WPF, sources relues) : seul le premier
    // marqueur d'accès simple est retiré, puis « __ »
    // devient un « _ » littéral.
    private static string RetirerMarqueursAcces(string texte)
        => UiaHelper.RetirerMarqueursAcces(texte);


    // Retrait préventif du sélecteur gardé avant
    // l'arrivée d'un ContentTemplate consommateur
    // ce
    // callback part avant la propagation du
    // TemplateBinding vers le présentateur — le
    // template arrive sans sélecteur coexistant, zéro
    // Error 25 (le descripteur de TexteAfficheGarde
    // repose le gardé au retrait du template).
    /// <inheritdoc/>
    protected override void OnContentTemplateChanged(
        DataTemplate oldContentTemplate, DataTemplate newContentTemplate)
    {
        if (newContentTemplate != null)
            TexteAfficheGarde.RetirerGardeAvantTemplate(_contentPresenter);
        base.OnContentTemplateChanged(oldContentTemplate, newContentTemplate);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // E10 : si l'ancien bouton d'en-tête avait le focus clavier,
        // le nouveau le reprend — sans ça, une réapplication de
        // template (changement de Style/Template) perdait le focus
        // dans le vide.
        bool enteteAvaitFocus = _headerButton?.IsKeyboardFocused == true;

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
        // Nom UIA du composite transmis au bouton d'en-tête
        // focalisé.
        UiaHelper.TransmettreNomUia(_headerButton);
        NommerBoutonEnTete();
        _contentHost = GetTemplateChild("PART_ContentHost") as Controls.Border;
        _contentPresenter = GetTemplateChild("PART_ContentPresenter") as Controls.ContentPresenter;
        // Contenu et en-tête hostiles gardés (TPL-05).
        TexteAfficheGarde.PoserSelecteurContenuGarde(_contentPresenter);
        TexteAfficheGarde.PoserSelecteurContenuGarde(
            GetTemplateChild("PART_HeaderPresenter") as Controls.ContentPresenter);
        _arrowText = GetTemplateChild("PART_ArrowText") as Controls.TextBlock;
        Grid? rootGrid = GetTemplateChild("PART_RootGrid") as Grid;
        _rootGrid = rootGrid;

        if (_headerButton != null)
        {
            _headerButton.Click += OnHeaderClick;
            _headerButton.GotKeyboardFocus += OnHeaderGotKeyboardFocus;
            _headerButton.LostKeyboardFocus += OnHeaderLostKeyboardFocus;
            // Le sous-template du bouton (voile de survol conditionnel)
            // vient du template XAML : rien à poser ici.
        }

        RefreshNeon();
        RefreshExpanded();
        RefreshDirection();
        AttachBadge(rootGrid);
        RefreshBadge();
        if (enteteAvaitFocus && _headerButton != null)
            Keyboard.Focus(_headerButton);
    }

    // Bouton d'en-tête pour le peer UIA (SetFocus /
    // HasKeyboardFocus, audit UIA 2026-12-05 équipe D).
    internal Controls.Button? BoutonEnteteUIA => _headerButton;

    // Vrai quand le fallback pré-template a posé l'effet
    // Néon sur le contrôle lui-même (harmonisation B11/C7,
    // audit 2026-12-05 : même défaut que Button/Card).
    private bool _effectFallbackPose;

    private void RefreshNeon()
    {
        if (_glowBorder != null)
        {
            NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
            // On ne retire l'effet du contrôle que si le
            // fallback l'y a posé (ClearValue restaure la
            // valeur de Style/défaut, un Effect consommateur
            // n'est plus effacé).
            if (_effectFallbackPose)
            {
                ClearValue(EffectProperty);
                _effectFallbackPose = false;
            }
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            _effectFallbackPose = Neon;
        }
    }

    #endregion

    #region Badge (pastille en surimpression)

    // Pastille badge, créée une seule fois (voir AttachBadge) et
    // ajoutée à la grille racine du template, au-dessus du reste
    // (en Z). Null tant que le template n'est pas appliqué
    // (RA6.4). Le rendu est factorisé dans BadgeHelper
    // (Common.cs) : ici, on ne fait que l'attacher et la
    // rafraîchir.
    private Controls.Border? _badge;

    // Attache la pastille à la grille racine du template. E1 :
    // Children.Add sur un élément déjà parenté à une AUTRE
    // grille lève InvalidOperationException (« already has a
    // parent ») — l'ancien code réutilisait la pastille et
    // crashait à la réapplication du template. Patron
    // Button/Card : pastille recréée quand la grille change
    // (l'ancienne part avec l'ancien arbre visuel).
    private void AttachBadge(Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null || _badge.Parent != rootGrid)
        {
            _badge = BadgeHelper.CreateBadge();
            rootGrid.Children.Add(_badge);
        }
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

    // Focus clavier sur l'en-tête : la bordure de focus ne
    // s'affiche que si le focus vient du clavier (Tab), pas
    // après un clic souris — même règle que le FocusVisualStyle
    // de WPF. IsKeyboardFocused seul ne suffit pas : un clic
    // donne aussi le focus clavier au bouton. On regarde donc le
    // dernier périphérique d'entrée utilisé.
    private void OnHeaderGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_headerFocusBorder == null) return;
        // E10 : GotKeyboardFocus bulle depuis les descendants
        // — un focus posé sur un élément interactif DANS le
        // Header (bouton imbriqué) ne doit pas allumer la
        // bordure de focus de l'en-tête.
        if (!ReferenceEquals(e.NewFocus, _headerButton)) return;
        _headerFocusBorder.Visibility =
            InputManager.Current.MostRecentInputDevice is KeyboardDevice
                ? Visibility.Visible
                : Visibility.Collapsed;
    }

    private void OnHeaderLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // E10 : symétrique — seuls les départs depuis le
        // bouton d'en-tête lui-même éteignent la bordure.
        if (!ReferenceEquals(e.OldFocus, _headerButton)) return;
        if (_headerFocusBorder != null)
            _headerFocusBorder.Visibility = Visibility.Collapsed;
    }

    // Clic sur l'en-tête : on bascule l'état, RefreshExpanded (via le
    // callback du DP) met à jour le contenu et la flèche.
    private void OnHeaderClick(object sender, RoutedEventArgs e)
    {
        // E2 : Click bulle — un bouton imbriqué dans le Header
        // voyait son clic basculer aussi l'expandeur. Seul le clic
        // du bouton d'en-tête lui-même bascule.
        if (!ReferenceEquals(e.Source, _headerButton)) return;
        // SetCurrentValue : le clic met à jour la source du
        // Binding TwoWay au lieu de le détruire (RA2.5).
        SetCurrentValue(IsExpandedProperty, !IsExpanded);
    }

    private void RefreshExpanded()
    {
        // E6 : gardes indépendantes par partie — un template sans
        // PART_ArrowText (ou sans hôte) bascule quand même le
        // contenu, au lieu de sortir avant tout rendu. E11 : avant
        // de replier, un focus clavier dans le contenu replié
        // partirait dans le vide (élément Collapsed focalisé) — il
        // revient sur l'en-tête.
        if (!IsExpanded && _contentHost != null && _headerButton != null
            && Keyboard.FocusedElement is DependencyObject focus
            && EstDescendant(_contentHost, focus))
        {
            Keyboard.Focus(_headerButton);
        }
        // Le contenu apparaît / disparaît. On cache aussi
        // l'hôte : sans ça, sa marge laisserait du vide sous
        // l'en-tête quand c'est replié.
        if (_contentPresenter != null)
            _contentPresenter.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;
        if (_contentHost != null)
            _contentHost.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;
        // Flèche : ▸ replié, ▾ déplié vers le bas, ▴ déplié vers le haut.
        if (_arrowText != null)
        {
            _arrowText.Text = IsExpanded
                ? (ExpandDirection == ExpandDirection.Up ? "▴" : "▾")
                : "▸";
        }
        RefreshHeaderCorners();
    }

    // Vrai si l'élément est le descendant (ou l'ancêtre
    // lui-même) dans l'arbre visuel/logique — gardé pour
    // les éléments de texte non visuels (leçon round 5).
    private static bool EstDescendant(DependencyObject ancetre, DependencyObject? element)
    {
        DependencyObject? courant = element;
        while (courant != null)
        {
            if (ReferenceEquals(courant, ancetre)) return true;
            courant = courant is Visual or Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    // E12 : coins du bandeau d'en-tête. Déplié Down : coins du
    // haut seulement (le bas du bandeau touche le contenu) ;
    // déplié Up : coins du bas seulement ; replié : les quatre
    // coins (le bandeau EST le contrôle). La bordure de focus
    // suit les mêmes coins. Posés en code (plus de
    // TemplateBinding dans le XAML pour ces deux parties).
    private void RefreshHeaderCorners()
    {
        CornerRadius cr = CornerRadius;
        CornerRadius coins;
        if (!IsExpanded)
            coins = cr;
        else if (ExpandDirection == ExpandDirection.Up)
            coins = new CornerRadius(0, 0, cr.BottomRight, cr.BottomLeft);
        else
            coins = new CornerRadius(cr.TopLeft, cr.TopRight, 0, 0);
        if (_headerBand != null) _headerBand.CornerRadius = coins;
        if (_headerFocusBorder != null) _headerFocusBorder.CornerRadius = coins;
    }

    private void RefreshDirection()
    {
        bool up = ExpandDirection == ExpandDirection.Up;
        // E6 : gardes indépendantes par partie.
        // Down (défaut) : l'en-tête en haut (rangée 0), le
        // contenu en dessous (rangée 1). Up : l'inverse.
        if (_headerBand != null)
            Controls.Grid.SetRow(_headerBand, up ? 1 : 0);
        // Hauteur explicite (Samuel 2026-12-21) : la rangée du
        // contenu absorbe le surplus (étoile), celle de
        // l'en-tête reste à sa taille naturelle (Auto). Sans
        // ça (Auto/Auto), Height grandissait le contrôle mais
        // le fond/contenu restaient figés en hauteur. Template
        // consommateur sans 2 rangées : rien à échanger.
        if (_rootGrid != null && _rootGrid.RowDefinitions.Count >= 2)
        {
            _rootGrid.RowDefinitions[up ? 0 : 1].Height =
                new GridLength(1, GridUnitType.Star);
            _rootGrid.RowDefinitions[up ? 1 : 0].Height =
                GridLength.Auto;
        }
        if (_contentHost != null)
        {
            Controls.Grid.SetRow(_contentHost, up ? 0 : 1);
            // E8 : marge de l'hôte dérivée de Padding (défaut du style :
            // 12 partout) au lieu des littéraux 12/4/8. Down : (L,0,R,B)
            // — le haut est l'espace d'entre-deux, porté par
            // ContentPadding. Up : (L,T,R,0). ComposanteSaine (fuzz
            // équipe 4) : Padding fini énorme (1e308) donnait une marge
            // dont la somme débordait Measure, comme ContentPadding déjà
            // borné ci-dessous.
            _contentHost.Margin = up
                ? new Thickness(ComposanteSaine(Padding.Left), ComposanteSaine(Padding.Top), ComposanteSaine(Padding.Right), 0)
                : new Thickness(ComposanteSaine(Padding.Left), 0, ComposanteSaine(Padding.Right), ComposanteSaine(Padding.Bottom));
        }
        if (_contentPresenter != null)
        {
            // ContentPadding est l'espace ENTRE l'en-tête et
            // le contenu : en Up, ses côtés haut/bas sont
            // retournés pour que le 8 px reste entre les deux
            // (avant, la compensation vivait dans les
            // littéraux de la marge de l'hôte : 4+8=12 dehors,
            // 8 entre). Composantes non finies = 0.
            Thickness cp = ContentPadding;
            _contentPresenter.Margin = up
                ? new Thickness(ComposanteSaine(cp.Left), ComposanteSaine(cp.Bottom),
                                ComposanteSaine(cp.Right), ComposanteSaine(cp.Top))
                : new Thickness(ComposanteSaine(cp.Left), ComposanteSaine(cp.Top),
                                ComposanteSaine(cp.Right), ComposanteSaine(cp.Bottom));
        }
        RefreshHeaderCorners();
        RefreshExpanded(); // la flèche dépend de la direction
    }

    // Composante de marge sûre : MargeFinie (non fini -> 0,
    // fini borné à ±1 000 000). Avant (re-vérification cycle
    // de vie/hostiles 2026-12-06), une composante finie
    // extrême (1e308) passait telle quelle en Margin et
    // donnait un DesiredSize +Infini rejeté par Measure.
    private static double ComposanteSaine(double valeur) =>
        BornesSecurite.MargeFinie(valeur);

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
/// transparent, comme avant). API additive : aucun membre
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

    // GetLabeledByCore de base crée le peer de l'élément
    // étiquette (CreatePeerForElement) : un
    // OnCreateAutomationPeer consommateur qui lève cassait
    // la lecture directe de LabeledBy (balayage anomalies
    // latentes 2026-12-05 — les replis NomEtiquette ne
    // gardaient que le chemin du nom). Repli : aucune
    // étiquette.
    /// <inheritdoc/>
    protected override AutomationPeer GetLabeledByCore()
        => UiaHelper.EtiquetteGardee(Owner)!;

    // Badge en ItemStatus :
    // la pastille reste Raw-only, son texte est annoncé
    // avec le contrôle — sémantique partagée
    // UiaHelper.StatutBadge (texte affiché, point =
    // « notification » localisé, null = aucun statut,
    // ItemStatus posé par l'app prioritaire).
    /// <inheritdoc/>
    protected override string GetItemStatusCore()
    {
        string? pose = null;
        string? texte = null;
        try { pose = base.GetItemStatusCore(); }
        catch { /* repli badge ci-dessous */ }
        // Lecture DP gardée : un peer ne lève jamais
        // (appel hors thread d'interface = repli, pas
        // de renvoi synchrone pendant une lecture UIA).
        try { texte = (Owner as ExpanderCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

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

    // Nom = NomEnTeteUIA du contrôle (Name posé, étiquette,
    // sinon texte du Header gardé). L'ordre précédent
    // essayait d'abord le GetNameCore de base : pour un
    // ContentControl, GetPlainText rend Content.ToString()
    // — un Content chaîne nommait l'Expander par son
    // contenu et le Header était ignoré (audit UIA, équipe
    // B ; TPL-05 ne couvrait que le Content hostile, qui
    // lève). Le peer de l'Expander de base nomme par
    // l'en-tête, jamais par le contenu.
    /// <inheritdoc/>
    protected override string GetNameCore() => Controle.NomEnTeteUIA();

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA — un handler qui lève
    // cassait la lecture de la propriété AccessKey. Repli :
    // la valeur AutomationProperties.AccessKey posée.
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch { return AutomationProperties.GetAccessKey(Owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        List<AutomationPeer> enfants;
        try { enfants = base.GetChildrenCore(); }
        catch { enfants = UiaHelper.CollecterPeersVisuels(Controle); }
        // Miroir de ExpanderAutomationPeer.GetChildrenCore de
        // base : les événements du bouton d'en-tête (focus,
        // Invoke) sont sourcés comme venant de l'Expander —
        // sans ça, l'événement de focus partait sur le bouton
        // seul et les clients qui suivent l'Expander ne
        // voyaient pas le focus arriver.
        if (Controle.BoutonEnteteUIA is { } bouton)
        {
            foreach (AutomationPeer enfant in enfants)
            {
                if (enfant is FrameworkElementAutomationPeer peerBouton
                    && ReferenceEquals(peerBouton.Owner, bouton))
                {
                    peerBouton.EventsSource = this;
                    break;
                }
            }
        }
        return UiaHelper.SansPastillesBadge(enfants);
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    // Focus composite :
    // l'Expander n'est pas focusable (Focusable = false,
    // l'arrêt Tab est le bouton d'en-tête) — le SetFocusCore
    // de base levait donc toujours « SetFocusFailed », et
    // IsKeyboardFocusable annonçait faux sur un groupe dont
    // l'en-tête se tabule. Miroir de
    // ExpanderAutomationPeer (sources WPF) : SetFocus va au
    // bouton d'en-tête, HasKeyboardFocus rapporte son focus.
    /// <inheritdoc/>
    protected override void SetFocusCore() => UiaHelper.FocaliserCible(Controle, Controle.BoutonEnteteUIA);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Controle.BoutonEnteteUIA?.IsKeyboardFocused == true;

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore() => UiaHelper.EstFocusableClavier(Controle.BoutonEnteteUIA);

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => Controle.IsExpanded
        ? ExpandCollapseState.Expanded
        : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public void Expand()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        // SetCurrentValue : un Binding TwoWay sur IsExpanded
        // survit à l'Expand UIA (RA2.5).
        Controle.SetCurrentValue(ExpanderCustom.IsExpandedProperty, true);
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.SetCurrentValue(ExpanderCustom.IsExpandedProperty, false);
    }
}
