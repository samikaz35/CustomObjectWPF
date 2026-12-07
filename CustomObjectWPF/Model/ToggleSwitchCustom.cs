// CustomObjectWPF — ToggleSwitchCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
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
/// Interrupteur on/off style mobile.
/// Hérite de CheckBox : IsChecked, Checked/Unchecked, bindings TwoWay
/// et clavier (Espace) fonctionnent sans aucun code supplémentaire.
/// InvertOnOff (v53, sémantique revue v58) retourne l'affichage
/// comme une rotation de 180 degrés sans changer IsChecked : le
/// libellé passe à gauche de la piste et le côté ON de la pastille
/// devient la gauche, sans texte à l'envers (les couleurs et les
/// contenus restent liés à l'état réel).
/// Template en XAML (Model/ToggleSwitchCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_... sont
/// le contrat du template (voir [TemplatePart] ci-dessous).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_ContentPanel", Type = typeof(StackPanel))]
[TemplatePart(Name = "PART_Track", Type = typeof(Border))]
[TemplatePart(Name = "PART_Thumb", Type = typeof(Border))]
[TemplatePart(Name = "PART_ContentPresenter", Type = typeof(PresentateurContenuGarde))]
public class ToggleSwitchCustom : Controls.CheckBox
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ToggleSwitchCustomAutomationPeer(this);
    // v59 : le template vit en XAML (Model/ToggleSwitchCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur ToggleSwitchCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static ToggleSwitchCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ToggleSwitchCustom),
            new FrameworkPropertyMetadata(typeof(ToggleSwitchCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(ToggleSwitchCustom));
    }

    #region Dependency Properties

    /// <summary>
    /// Couleur de la piste quand l'interrupteur est ON.
    /// </summary>
    public static readonly DependencyProperty OnBrushProperty =
        DependencyProperty.Register(
            nameof(OnBrush),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), OnVisualChanged, FreezableHelper.CoercerPour(() => OnBrushProperty)));

    /// <summary>
    /// Couleur de la piste quand l'interrupteur est OFF.
    /// </summary>
    public static readonly DependencyProperty OffBrushProperty =
        DependencyProperty.Register(
            nameof(OffBrush),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF555555")), OnVisualChanged, FreezableHelper.CoercerPour(() => OffBrushProperty)));

    /// <summary>
    /// Couleur de la pastille mobile.
    /// </summary>
    public static readonly DependencyProperty ThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ThumbBrush),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(Media.Brushes.White, OnVisualChanged, FreezableHelper.CoercerPour(() => ThumbBrushProperty)));

    /// <summary>
    /// Image de la piste quand l'interrupteur est ON (ex. piste verte). : ciel de
    /// nuit). null (défaut) = la couleur OnBrush. Une image remplace
    /// la couleur pour cet état (découpée par la forme pilule).
    /// </summary>
    public static readonly DependencyProperty OnTrackImageProperty =
        DependencyProperty.Register(
            nameof(OnTrackImage),
            typeof(Media.ImageSource),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnVisualChanged, FreezableHelper.CoercerPour(() => OnTrackImageProperty)));

    /// <summary>Image de la piste quand l'interrupteur est ON (ex. piste verte).</summary>
    [Category("Comportement")]
    [Description("Image de la piste quand l'interrupteur est ON (ex. piste verte).")]
    public Media.ImageSource? OnTrackImage
    {
        get => (Media.ImageSource?)GetValue(OnTrackImageProperty);
        set => SetValue(OnTrackImageProperty, value);
    }

    /// <summary>
    /// Image de la piste quand l'interrupteur est OFF (ex. piste grise). : ciel de
    /// jour). null (défaut) = la couleur OffBrush.
    /// </summary>
    public static readonly DependencyProperty OffTrackImageProperty =
        DependencyProperty.Register(
            nameof(OffTrackImage),
            typeof(Media.ImageSource),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnVisualChanged, FreezableHelper.CoercerPour(() => OffTrackImageProperty)));

    /// <summary>Image de la piste quand l'interrupteur est OFF (ex. piste grise).</summary>
    [Category("Comportement")]
    [Description("Image de la piste quand l'interrupteur est OFF (ex. piste grise).")]
    public Media.ImageSource? OffTrackImage
    {
        get => (Media.ImageSource?)GetValue(OffTrackImageProperty);
        set => SetValue(OffTrackImageProperty, value);
    }

    /// <summary>
    /// Image de la pastille quand l'interrupteur est ON (ex. pastille blanche). : lune).
    /// null (défaut) = la couleur ThumbBrush. Une image remplace la
    /// couleur pour cet état (découpée en cercle par la pastille).
    /// </summary>
    public static readonly DependencyProperty OnThumbImageProperty =
        DependencyProperty.Register(
            nameof(OnThumbImage),
            typeof(Media.ImageSource),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnVisualChanged, FreezableHelper.CoercerPour(() => OnThumbImageProperty)));

    /// <summary>Image de la pastille quand l'interrupteur est ON (ex. pastille blanche).</summary>
    [Category("Comportement")]
    [Description("Image de la pastille quand l'interrupteur est ON (ex. pastille blanche).")]
    public Media.ImageSource? OnThumbImage
    {
        get => (Media.ImageSource?)GetValue(OnThumbImageProperty);
        set => SetValue(OnThumbImageProperty, value);
    }

    /// <summary>
    /// Image de la pastille quand l'interrupteur est OFF (ex. pastille grise). : soleil).
    /// null (défaut) = la couleur ThumbBrush.
    /// </summary>
    public static readonly DependencyProperty OffThumbImageProperty =
        DependencyProperty.Register(
            nameof(OffThumbImage),
            typeof(Media.ImageSource),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnVisualChanged, FreezableHelper.CoercerPour(() => OffThumbImageProperty)));

    /// <summary>Image de la pastille quand l'interrupteur est OFF (ex. pastille grise).</summary>
    [Category("Comportement")]
    [Description("Image de la pastille quand l'interrupteur est OFF (ex. pastille grise).")]
    public Media.ImageSource? OffThumbImage
    {
        get => (Media.ImageSource?)GetValue(OffThumbImageProperty);
        set => SetValue(OffThumbImageProperty, value);
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleSwitchCustom control) control.RefreshTrackAndThumb();
    }

    /// <summary>
    /// Texte affiché à droite de l'interrupteur quand il est ON (ex. « Activé »). :
    /// "Oui", "Activé"). null (défaut) = pas de texte : c'est Content
    /// qui s'affiche (comportement actuel).
    /// </summary>
    public static readonly DependencyProperty OnContentProperty =
        DependencyProperty.Register(
            nameof(OnContent),
            typeof(object),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnContentChanged, FreezableHelper.CoercerContenuPour(() => OnContentProperty)));

    /// <summary>Texte affiché à droite de l'interrupteur quand il est ON (ex. « Activé »).</summary>
    [Category("Comportement")]
    [Description("Texte affiché à droite de l'interrupteur quand il est ON (ex. « Activé »).")]
    public object? OnContent
    {
        get => GetValue(OnContentProperty);
        set => SetValue(OnContentProperty, value);
    }

    /// <summary>
    /// Texte affiché à droite de l'interrupteur quand il est OFF (ex. « Désactivé »). :
    /// "Non", "Désactivé"). null (défaut) = pas de texte : c'est Content
    /// qui s'affiche.
    /// </summary>
    public static readonly DependencyProperty OffContentProperty =
        DependencyProperty.Register(
            nameof(OffContent),
            typeof(object),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnContentChanged, FreezableHelper.CoercerContenuPour(() => OffContentProperty)));

    /// <summary>Texte affiché à droite de l'interrupteur quand il est OFF (ex. « Désactivé »).</summary>
    [Category("Comportement")]
    [Description("Texte affiché à droite de l'interrupteur quand il est OFF (ex. « Désactivé »).")]
    public object? OffContent
    {
        get => GetValue(OffContentProperty);
        set => SetValue(OffContentProperty, value);
    }

    /// <summary>
    /// Retourne l'affichage comme une rotation de 180 degrés, sans
    /// changer IsChecked (v58). Faux par défaut (libellé à droite,
    /// pastille à droite quand c'est ON).
    /// </summary>
    [Category("Comportement")]
    [Description("Retourne l'affichage comme une rotation de 180 degrés, sans changer IsChecked (v58).")]
    public bool InvertOnOff
    {
        get => (bool)GetValue(InvertOnOffProperty);
        set => SetValue(InvertOnOffProperty, value);
    }

    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleSwitchCustom control) control.RefreshContent();
    }

    /// <summary>
    /// Retourne l'affichage comme une rotation de 180 degrés (v53,
    /// rapport v52 ; sémantique revue en v58, rapport v57 : Samuel
    /// voulait « l'équivalent d'une rotation de 180 deg
    /// (visuellement) »). Vrai : le libellé passe à GAUCHE de la
    /// piste, le côté ON de la pastille devient la GAUCHE (coché =
    /// pastille à gauche), et le badge inline suit le libellé de
    /// l'autre côté. Le texte reste à l'endroit (aucune rotation
    /// du texte : ce sont les positions qui échangent, pas les
    /// rôles). Les couleurs, les images et les contenus restent
    /// liés à l'état RÉEL : coché = OnBrush / OnTrackImage /
    /// OnThumbImage / OnContent, décoché = OffBrush /
    /// OffTrackImage / OffThumbImage / OffContent — une rotation
    /// ne change pas ce que ON veut dire, seulement de quel bord
    /// il se montre. IsChecked ne change pas et aucun événement
    /// Checked/Unchecked n'est levé. Faux par défaut (affichage
    /// normal : piste à gauche, libellé à droite, pastille à
    /// droite quand c'est ON).
    /// CHANGEMENT DE COMPORTEMENT (v58) : avant, InvertOnOff
    /// échangeait les rôles (coché avait l'air éteint : piste
    /// OffBrush et OffContent). Depuis la v58, coché garde son
    /// air ON, montré de l'autre bord.
    /// </summary>
    public static readonly DependencyProperty InvertOnOffProperty =
        DependencyProperty.Register(
            nameof(InvertOnOff),
            typeof(bool),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(false, OnInvertOnOffChanged));

    private static void OnInvertOnOffChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleSwitchCustom control)
        {
            control.RefreshInvertLayout();
            control.RefreshTrackAndThumb();
            control.RefreshContent();
        }
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));


    #endregion

    #region Propriétés

    /// <summary>Couleur de la piste quand l'interrupteur est ON.</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste quand l'interrupteur est ON.")]
    public Brush OnBrush
    {
        get => (Brush)GetValue(OnBrushProperty);
        set => SetValue(OnBrushProperty, value);
    }

    /// <summary>Couleur de la piste quand l'interrupteur est OFF.</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste quand l'interrupteur est OFF.")]
    public Brush OffBrush
    {
        get => (Brush)GetValue(OffBrushProperty);
        set => SetValue(OffBrushProperty, value);
    }

    /// <summary>Couleur de la pastille mobile.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille mobile.")]
    public Brush ThumbBrush
    {
        get => (Brush)GetValue(ThumbBrushProperty);
        set => SetValue(ThumbBrushProperty, value);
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

    /// <summary>
    /// Texte de la pastille de badge (ex. « 3 »). : "3"). null par defaut
    /// (pas de pastille) ; chaine vide = pastille sans texte (point).
    /// </summary>
    [Category("Badge")]
    [Description("Texte de la pastille de badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>
    /// Coin ou se pose la pastille. Defaut : TopRight.
    /// </summary>
    [Category("Badge")]
    [Description("Coin ou se pose la pastille.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>
    /// Fond de la pastille. null par defaut = rouge vif #FFE53935
    /// (le look attendu d'un badge de notification).
    /// </summary>
    [Category("Badge")]
    [Description("Fond de la pastille.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>
    /// Couleur du texte de la pastille. null par defaut = blanc.
    /// </summary>
    [Category("Badge")]
    [Description("Couleur du texte de la pastille.")]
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

    /// <summary>NeonRadius.</summary>
    [Category("Néon")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    #endregion

    #region Constructeur

    // Foreground suit le thème, avec retombée lisible sans thème
    // (v54, lot G : ThemeForegroundFallback, Common.cs).
    private readonly ThemeForegroundFallback _themeForeground;

    /// <summary>ToggleSwitchCustom().</summary>
    public ToggleSwitchCustom()
    {
        // Le libellé à côté de la piste suit le thème, comme
        // CheckBoxCustom (v54, lot G). L'ancien commentaire disait
        // « le contrôle hérite celui de son parent » : c'est faux
        // pour un dérivé de CheckBox — le style implicite WPF du
        // CheckBox pose Foreground = ControlTextBrush (noir) par un
        // Setter, et un Setter de Style bat l'héritage (constat V1
        // de la v53 sur CheckBoxCustom). Le libellé restait donc
        // noir sur fond sombre, avec ou sans ThemeManager.
        // ThemeForegroundFallback pose la référence DynamicResource
        // au thème (elle bat le Setter) ou, sans thème, un Binding
        // sur le Foreground de l'ancêtre Control le plus proche.
        _themeForeground = new ThemeForegroundFallback(this);
        RefreshNeon();
    }

    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleSwitchCustom toggle)
        {
            toggle.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleSwitchCustom toggle)
        {
            toggle.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(toggle, e.OldValue as string, e.NewValue as string);
        }
    }

    // Garde géométrique (audit exhaustif 2026-12-05, même garde
    // que ListBoxCustom, RA5.8) : Border.BorderThickness refuse
    // les composantes négatives, NaN et infinies ; la valeur
    // effective est bornée par côté (non fini -> 0, sinon
    // [0, 10000]) au lieu de laisser un NaN relisible par l'app.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
    {
        Thickness t = (Thickness)baseValue;
        return new Thickness(
            CoteBordureSur(t.Left), CoteBordureSur(t.Top),
            CoteBordureSur(t.Right), CoteBordureSur(t.Bottom));
    }

    private static double CoteBordureSur(double valeur)
        => double.IsFinite(valeur) ? Math.Clamp(valeur, 0.0, 10000.0) : 0.0;

    #endregion

    #region Néon (lueur sur la piste, libellé net)

    // La lueur est appliquée sur la piste ("PART_Track"), pas sur le contrôle
    // entier : le libellé à côté reste net et lisible.
    private Border? _glowTrack;
    private Border? _thumb;
    private ContentPresenter? _contentPresenter;
    private Controls.StackPanel? _contentPanel;


    // Retrait préventif du sélecteur gardé avant
    // l'arrivée d'un ContentTemplate consommateur
    // (re-vérification 2026-12-06, VAL-62) : ce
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
        _themeForeground.Refresh(); // thème ou retombée ancêtre (lot G)
        _glowTrack = GetTemplateChild("PART_Track") as Border;
        _thumb = GetTemplateChild("PART_Thumb") as Border;
        _contentPresenter = GetTemplateChild("PART_ContentPresenter") as ContentPresenter;
        TexteAfficheGarde.PoserSelecteurContenuGarde(_contentPresenter);
        RefreshNeon();
        _contentPanel = GetTemplateChild("PART_ContentPanel") as Controls.StackPanel;
        AttachBadge(_contentPanel);
        // État initial de l'inversion (RA6.2) : l'ordre piste /
        // libellé / badge est posé ici, pas seulement quand
        // InvertOnOff change après le chargement — un
        // InvertOnOff="True" en XAML doit déjà montrer le libellé
        // à gauche au premier affichage.
        RefreshInvertLayout();
        RefreshContent();

        // FIX (2026-11-05) : position initiale de la pastille.
        // Au chargement, quand IsChecked vaut déjà True, aucune transition
        // n'a lieu : on place donc la pastille ici, sans animation
        // (c'est l'état initial, pas un mouvement) ; sinon, dans la
        // Vitrine, les toggles avec IsChecked="True" affichent une piste
        // cyan avec la pastille restée à gauche — incohérent, et ça ne
        // se répare qu'au premier clic. Les clics suivants passent par
        // l'animation en code de RefreshTrackAndThumb (v53 : plus de
        // trigger de glisse, voir le template XAML).
        // Nouvelle pastille (template réappliqué) : la cible
        // suivie repart de zéro, sinon PoserPastille croirait la
        // pastille déjà en place.
        _margeCiblePastille = null;
        PoserPastille(MargePastille(PastilleAGauche(EstOn(), InvertOnOff)), animer: false);
        RefreshTrackAndThumb();
    }

    private void RefreshNeon()
    {
        if (_glowTrack != null)
        {
            NeonHelper.ApplyEffect(_glowTrack, Neon, NeonColor, NeonRadius);
            Effect = null;
        }
        else
        {
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    // État réel (v58) : ON = coché. IsChecked indéterminé (null,
    // IsThreeState) compte comme OFF pour l'affichage, comme avant.
    // InvertOnOff ne change pas cet état : il change seulement de
    // quel bord il se montre (voir PastilleAGauche et
    // RefreshInvertLayout).
    private bool EstOn() => EstOnDepuis(IsChecked);

    internal static bool EstOnDepuis(bool? isChecked)
    {
        return isChecked == true;
    }

    // Côté de la pastille : normal = ON à droite, OFF à gauche ;
    // inversé (rotation 180) = ON à gauche, OFF à droite.
    internal static bool PastilleAGauche(bool estOn, bool invertOnOff)
    {
        return estOn == invertOnOff;
    }

    // Marge gauche de la pastille selon le bord visé, bordure de
    // piste comprise (v58) : la piste fait 46 px de large au
    // total, bordure incluse, donc sa zone de contenu vaut
    // 46 - Left - Right. À gauche : 3 px d'air après la bordure.
    // À droite : zone - pastille (20) - 3 px d'air, soit
    // 23 - Left - Right (23 sans bordure, comme avant). Bornée
    // à [0, 23] : une épaisseur extrême ne pousse jamais la
    // pastille hors de la piste du côté opposé.
    private Thickness MargePastille(bool aGauche)
    {
        return aGauche
            ? new Thickness(3, 0, 0, 0)
            : new Thickness(MargeDroitePastille(BorderThickness.Left, BorderThickness.Right), 0, 0, 0);
    }

    // Marge droite (pastille à droite) : 23 - bordures, bornée à
    // [0, 23] ; bordures non finies -> 23 (comme sans bordure).
    internal static double MargeDroitePastille(double epaisseurGauche, double epaisseurDroite)
    {
        double bords = epaisseurGauche + epaisseurDroite;
        return double.IsFinite(bords) ? Math.Clamp(23 - bords, 0, 23) : 23;
    }

    // Cible de la glisse en cours (ou dernière cible atteinte).
    // Correctif VAL-37 (journal StressTest du 2026-12-04) : le
    // code comparait _thumb.Margin à la cible pour décider de
    // lancer la glisse — mais Margin relue pendant une animation
    // vaut la valeur ANIMÉE, pas la cible. InvertOnOff=true puis
    // IsChecked=false dans le même tick : la première pose lance
    // la glisse vers la gauche (départ = marge droite), la
    // seconde vise la droite, égale à la valeur animée de départ
    // : rien ne relançait, et la glisse vers la gauche allait au
    // bout (pastille à gauche alors que OFF inversé va à droite).
    // On compare donc à la CIBLE suivie ici, jamais à la valeur
    // animée : une cible différente relance toujours la glisse,
    // qui repart de la position animée courante.
    private Thickness? _margeCiblePastille;

    private void PoserPastille(Thickness cible, bool animer)
    {
        if (_thumb == null) return;
        if (_margeCiblePastille == cible) return;
        _margeCiblePastille = cible;
        if (animer && IsLoaded)
        {
            var glisse = new ThicknessAnimation
            {
                To = cible,
                Duration = new Duration(TimeSpan.FromMilliseconds(150))
            };
            _thumb.BeginAnimation(FrameworkElement.MarginProperty, glisse);
        }
        else
        {
            // Pose directe : on retire d'abord l'animation, sinon
            // sa valeur animée continuerait d'écraser la marge
            // locale posée ici.
            _thumb.BeginAnimation(FrameworkElement.MarginProperty, null);
            _thumb.Margin = cible;
        }
    }

    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);

        // Bordure de piste changée : la zone de contenu change,
        // la pastille se replace tout de suite, sans glisse (ce
        // n'est pas un changement d'état). Null-guarded (RA6.1) :
        // le template n'est peut-être pas encore appliqué.
        if (e.Property == BorderThicknessProperty)
            PoserPastille(MargePastille(PastilleAGauche(EstOn(), InvertOnOff)), animer: false);
    }

    // Ordre horizontal (v58, rotation 180 sans texte à l'envers) :
    // normal = piste, libellé, badge ; inversé = badge, libellé,
    // piste (le badge reste collé au libellé, du côté extérieur).
    // Les marges d'écart suivent : libellé 8 px du côté de la
    // piste, badge 6 px du côté du libellé. Appelé dans
    // OnApplyTemplate (état initial, RA6.2) et quand InvertOnOff
    // change. Ne réordonne que si l'ordre actuel diffère.
    private void RefreshInvertLayout()
    {
        if (_contentPanel == null || _glowTrack == null || _contentPresenter == null) return;
        _contentPresenter.Margin = InvertOnOff
            ? new Thickness(0, 0, 8, 0)
            : new Thickness(8, 0, 0, 0);

        var enfants = _contentPanel.Children;
        // Positions relatives des trois éléments connus : elles
        // doivent suivre l'ordre voulu (le badge peut être absent
        // du panneau si AttachBadge n'a pas encore eu lieu).
        int iPiste = enfants.IndexOf(_glowTrack);
        int iLibelle = enfants.IndexOf(_contentPresenter);
        int iBadge = _badge != null ? enfants.IndexOf(_badge) : -1;
        if (iPiste < 0 || iLibelle < 0) return;
        bool dejaBon = InvertOnOff
            ? iLibelle < iPiste && (iBadge < 0 || iBadge < iLibelle)
            : iPiste < iLibelle && (iBadge < 0 || iLibelle < iBadge);
        if (!dejaBon)
        {
            enfants.Remove(_glowTrack);
            enfants.Remove(_contentPresenter);
            if (_badge != null) enfants.Remove(_badge);
            if (InvertOnOff)
            {
                if (_badge != null) enfants.Add(_badge);
                enfants.Add(_contentPresenter);
                enfants.Add(_glowTrack);
            }
            else
            {
                enfants.Add(_glowTrack);
                enfants.Add(_contentPresenter);
                if (_badge != null) enfants.Add(_badge);
            }
        }
        // La marge du badge dépend du côté (voir RefreshBadge).
        RefreshBadge();
    }

    // Piste + pastille : l'image (si elle est définie pour cet état)
    // remplace la couleur ; sinon c'est la couleur. L'ImageBrush est
    // en UniformToFill (remplit, rogne ce qui dépasse) et le
    // CornerRadius de la piste / pastille découpe l'image à la forme
    // (pilule / cercle). Appelé au chargement, à chaque changement
    // d'état et quand une couleur, une image ou InvertOnOff change.
    // La glisse de la pastille est animée ici (150 ms, comme l'ancien
    // trigger) : le trigger ne pouvait pas inverser son sens, alors
    // que le code connaît l'état réel et le bord voulu (v53, bord
    // revu en v58). Pas d'animation quand la pastille est déjà au
    // bon endroit, ni avant le chargement (IsLoaded faux : pose
    // directe, comme au départ).
    private void RefreshTrackAndThumb()
    {
        bool on = EstOn();
        if (_glowTrack != null)
        {
            if (on)
            {
                _glowTrack.Background = OnTrackImage != null
                    ? new ImageBrush(OnTrackImage) { Stretch = Stretch.UniformToFill }
                    : OnBrush;
            }
            else
            {
                _glowTrack.Background = OffTrackImage != null
                    ? new ImageBrush(OffTrackImage) { Stretch = Stretch.UniformToFill }
                    : OffBrush;
            }
        }
        if (_thumb != null)
        {
            if (on)
            {
                _thumb.Background = OnThumbImage != null
                    ? new ImageBrush(OnThumbImage) { Stretch = Stretch.UniformToFill }
                    : ThumbBrush;
            }
            else
            {
                _thumb.Background = OffThumbImage != null
                    ? new ImageBrush(OffThumbImage) { Stretch = Stretch.UniformToFill }
                    : ThumbBrush;
            }
            // Glisse vers le bord voulu (MargePastille tient compte
            // de la bordure de piste). Le bord ON est la droite en
            // normal, la gauche en inversé. PoserPastille compare
            // à la cible suivie, pas à la marge animée (VAL-37) ;
            // avant le chargement, pose directe (état initial, pas
            // un mouvement).
            PoserPastille(MargePastille(PastilleAGauche(on, InvertOnOff)), animer: true);
        }
    }

    /// <summary>OnChecked(RoutedEventArgs).</summary>
    protected override void OnChecked(RoutedEventArgs e)
    {
        base.OnChecked(e);
        RefreshTrackAndThumb();
        RefreshContent();
    }

    /// <summary>OnUnchecked(RoutedEventArgs).</summary>
    protected override void OnUnchecked(RoutedEventArgs e)
    {
        base.OnUnchecked(e);
        RefreshTrackAndThumb();
        RefreshContent();
    }

    /// <summary>OnIndeterminate(RoutedEventArgs).</summary>
    protected override void OnIndeterminate(RoutedEventArgs e)
    {
        base.OnIndeterminate(e);
        // Indéterminé (null) s'affiche comme OFF (EstOn) : sans ce
        // rafraîchissement, passer de coché à null en trois états
        // gardait la piste et la pastille en position ON.
        RefreshTrackAndThumb();
        RefreshContent();
    }

    // Bascule (clic, Espace, pair d'automatisation : les trois
    // passent par OnToggle). Correctif VAL-23 (journal StressTest
    // du 2026-12-04) : le OnToggle de base WPF envoie null vers
    // false dans TOUS les cas (IsChecked.HasValue). En deux états,
    // un IsChecked null posé par code basculait donc vers false —
    // un clic « éteignait » un interrupteur déjà éteint. Contrat
    // de la librairie : en deux états, null -> true ; en trois
    // états, le cycle WPF établi est préservé tel quel
    // (false -> true -> null -> false, donc null -> false).
    // SetCurrentValue comme la base : un Binding TwoWay survit.
    /// <summary>OnToggle().</summary>
    protected override void OnToggle()
    {
        bool? suivant = IsChecked == true
            ? IsThreeState ? (bool?)null : false
            : IsChecked == false
                ? true
                : IsThreeState ? (bool?)false : true;
        SetCurrentValue(IsCheckedProperty, suivant);
    }

    // Libellé (à droite en normal, à gauche en inversé) :
    // OnContent quand c'est ON, OffContent quand c'est OFF, et
    // Content quand le texte de l'état est null. Le contenu suit
    // l'état RÉEL dans les deux orientations (v58 : une rotation
    // ne change pas ce que ON veut dire). Posé en code (pas de
    // binding) pour pouvoir basculer selon l'état.
    private void RefreshContent()
    {
        if (_contentPresenter == null) return;
        _contentPresenter.Content = EstOn()
            ? (OnContent ?? Content)
            : (OffContent ?? Content);
    }

    // Content changé par le consommateur (TPL-07, round 5) :
    // le libellé est posé en code, donc sans ce relais le
    // présentateur gardait l'ancien contenu (un Content=42
    // après un objet laissait l'objet affiché, StringFormat
    // jamais lu). OnContent/OffContent passent déjà par
    // leur callback DP (OnContentChanged statique).
    /// <summary>OnContentChanged(object, object).</summary>
    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        RefreshContent();
    }

    // ContentStringFormat changé après l'expansion
    // (TPL-07, round 5) : le ContentPresenter ne ré-expanse
    // pas son contenu sur un changement de format seul
    // (le format n'est lu qu'à l'expansion) — un format
    // posé ou lié après l'affichage restait sans effet.
    // Rebond du contenu du présentateur : null puis la
    // même instance force une ré-expansion au prochain
    // passage de mesure, avec le format courant.
    /// <summary>OnContentStringFormatChanged(string, string).</summary>
    protected override void OnContentStringFormatChanged(string oldStringFormat, string newStringFormat)
    {
        base.OnContentStringFormatChanged(oldStringFormat, newStringFormat);
        if (_contentPresenter == null) return;
        object? contenu = _contentPresenter.Content;
        if (contenu == null) return;
        _contentPresenter.Content = null;
        _contentPresenter.Content = contenu;
    }

    #endregion

    #region Badge (pastille sur un coin)

    // Pastille du badge : creee une seule fois par grille racine et
    // reutilisee tant que le template ne change pas. Si le template
    // est reapplique, la grille est une nouvelle instance : on recree
    // la pastille pour la nouvelle grille (l'ancienne part avec
    // l'ancien arbre visuel). IsHitTestVisible = false (pose par
    // BadgeHelper.CreateBadge) : la pastille ne bloque jamais les clics.
    private Border? _badge;

    // La pastille se range dans le panneau horizontal, après le
    // libellé (elle est à côté du texte, pas à l'autre bout du
    // contrôle — voir PositionBadgeInline).
    private void AttachBadge(Controls.StackPanel? panel)
    {
        if (panel == null) return;
        if (_badge == null || _badge.Parent != panel)
        {
            _badge = BadgeHelper.CreateBadge();
            panel.Children.Add(_badge);
        }
        RefreshBadge();
    }

    // Applique le texte, les couleurs et la position (RA6.1 : rien
    // si la pastille n'existe pas encore — le template n'est pas
    // applique, ex. : BadgeText pose avant le chargement ; la pose
    // est rattrapee par AttachBadge dans OnApplyTemplate).
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadgeInline(_badge);
        // Inversé (v58) : le badge est à gauche du libellé, son
        // écart de 6 px va donc à droite (PositionBadgeInline le
        // pose à gauche, pour l'ordre normal piste-libellé-badge).
        if (InvertOnOff)
            _badge.Margin = new Thickness(0, 0, 6, 0);
    }

    #endregion

}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="ToggleSwitchCustom"/> :
/// même contrat que le peer de base (motif Toggle, comme le CheckBox de base), nom et
/// texte d'aide gardés — un peer ne doit jamais lever sur
/// un objet consommateur hostile (TPL-05) : le GetNameCore
/// de base passe par GetPlainText (Content.ToString() sans
/// garde d'un ContentControl) et LabeledBy (GetName du peer
/// étiquette), le GetHelpTextCore de base par le ToolTip
/// FrameworkElement et son GetPlainText. Repli gardé : les
/// valeurs posées par AutomationProperties, lues
/// directement.
/// </summary>
public class ToggleSwitchCustomAutomationPeer : CheckBoxAutomationPeer
{
    /// <summary>Crée le peer pour le contrôle donné.</summary>
    public ToggleSwitchCustomAutomationPeer(ToggleSwitchCustom owner) : base(owner) { }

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

    // Badge en ItemStatus (décision 19, Samuel 2026-12-06) :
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
        try { texte = (Owner as ToggleSwitchCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Owner) ?? string.Empty; }
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA (audit UIA, équipe B) — un handler qui lève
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
        // La marche visuelle de base
        // (UIElementAutomationPeer.iterate) crée le peer de
        // chaque enfant visuel sans garde : un enfant du
        // contenu consommateur dont OnCreateAutomationPeer
        // lève faisait échouer GetChildrenCore, donc
        // UpdateSubtree à chaque layout. Repli gardé enfant
        // par enfant (audit UIA, équipe B).
        // Pastille Badge strictement Raw-only (UIA-12, run
        // 97c6278) : la marche de base la promeut en enfant
        // direct (les Grid/Border du template n'ont aucun
        // peer) — écartée des enfants, ItemStatus la porte.
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch { return UiaHelper.CollecterPeersVisuels(Owner); }
    }
}
