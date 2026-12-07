// CustomObjectWPF — SliderCustom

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
/// Slider custom : glisser de la pastille, clic sur la piste
/// (saut au point si IsMoveToPointEnabled, sinon pas de
/// LargeChange vers le point, comme le Slider de base),
/// flèches du clavier. Une pose hors bornes renvoie la
/// valeur coercée à la source TwoWay (décision 2026-12-05,
/// aligné sur les autres contrôles de plage). CornerRadius (v58) pilote piste + pastille
/// d'un coup (null = TrackCornerRadius / ThumbCornerRadius) ;
/// BorderBrush / BorderThickness héritées encadrent piste et
/// pastille. Value/Minimum/Maximum/Ticks hérités de Slider
/// (Value est donc déjà bindable dans les deux sens par défaut,
/// comme tout RangeBase). DragCompleted (nouveau v56) signale le
/// relâchement de la pastille, une seule fois à la fin du geste.
/// Template en XAML (Model/SliderCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : l'orientation est gérée par un
/// trigger du template (avant la v59, le template était
/// reconstruit en code quand Orientation changeait). Les parties
/// nommées PART_... sont le contrat du template (voir
/// [TemplatePart] ci-dessous). Pas de PART_Track au sens du
/// Slider de base : la pastille est un Thumb maison glissé en code.
/// </summary>
[TemplatePart(Name = "PART_SliderGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_Track", Type = typeof(Border))]
[TemplatePart(Name = "PART_Thumb", Type = typeof(Thumb))]
public class SliderCustom : Slider
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new SliderCustomAutomationPeer(this);
    // v59 : le template vit en XAML (Model/SliderCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur SliderCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static SliderCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SliderCustom),
            new FrameworkPropertyMetadata(typeof(SliderCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(SliderCustom));

        // TwoWay aligné (décision Samuel, 2026-12-05) : la
        // coercition RangeBase borne sans réécrire la source —
        // poser 150 quand la valeur effective est déjà 100 ne
        // déclenche aucun callback et la source TwoWay garde
        // 150 (le trou prouvé par l'audit 2.33, parité native
        // RangeBase). On remplace la coercition de Value par
        // la nôtre : même bornage que ConstrainToRange
        // (RangeBase.cs, sources WPF : v < Minimum -> Minimum,
        // v > Maximum -> Maximum, sinon v ; Maximum effectif
        // >= Minimum par CoerceMaximum, donc Minimum >
        // Maximum borne à Minimum), plus la réécriture
        // différée de la source quand la valeur coercée
        // diffère de la valeur posée — même patron que
        // ProgressBarCustom et les 5 autres contrôles alignés
        // au round 5. Le callback de changement de base est
        // conservé (null = fusion sans remplacement) :
        // ValueChanged ne porte que des valeurs effectives,
        // comme avant. Le snap reste dans les chemins
        // d'interaction (drag, clic, clavier via ApplySnap),
        // comme le Slider de base (SnapToTick n'est pas dans
        // la coercition native non plus).
        ValueProperty.OverrideMetadata(
            typeof(SliderCustom),
            new FrameworkPropertyMetadata(
                0d,
                FrameworkPropertyMetadataOptions.AffectsMeasure
                    | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault
                    | FrameworkPropertyMetadataOptions.Journal,
                null,
                CoerceValueSlider));
    }

    // Bornage de Value, reproduction exacte de
    // RangeBase.ConstrainToRange (sources WPF, RangeBase.cs)
    // + planification de la réécriture TwoWay différée.
    private static object CoerceValueSlider(DependencyObject d, object baseValue)
    {
        if (d is not SliderCustom slider) return baseValue;
        double v = (double)baseValue;
        double min = slider.Minimum;
        double coerced;
        if (v < min)
        {
            coerced = min;
        }
        else
        {
            double max = slider.Maximum;
            coerced = v > max ? max : v;
        }
        if (!coerced.Equals(v)) slider.PlanifierCorrectionValeur();
        return coerced;
    }

    private bool _correctionValeurPlanifiee;

    // Réécriture différée de la source TwoWay (même patron
    // que ProgressBarCustom, round 5) : jamais SetValue dans
    // la coercition ; SetCurrentValue à priorité DataBind
    // renvoie la valeur effective à la source sans détruire
    // le Binding. Pendant une animation de Value, on
    // réessaie en Background jusqu'à la fin de l'animation
    // (la réécriture figerait sinon la valeur au tick animé).
    private void PlanifierCorrectionValeur()
    {
        if (_correctionValeurPlanifiee) return;
        _correctionValeurPlanifiee = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.DataBind, CorrigerValeur);
    }

    private void CorrigerValeur()
    {
        if (DependencyPropertyHelper.GetValueSource(this, ValueProperty).IsAnimated)
        {
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, CorrigerValeur);
            return;
        }
        _correctionValeurPlanifiee = false;
        SetCurrentValue(ValueProperty, Value);
    }

    #region Dependency Properties

    /// <summary>
    /// Couleur de la piste.
    /// </summary>
    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(
            nameof(TrackBrush),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF555555")), null, FreezableHelper.CoercerPour(() => TrackBrushProperty)));

    /// <summary>
    /// Couleur de la pastille.
    /// </summary>
    public static readonly DependencyProperty ThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ThumbBrush),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), null, FreezableHelper.CoercerPour(() => ThumbBrushProperty)));

    /// <summary>
    /// Diamètre (en px) de la pastille.
    /// </summary>
    public static readonly DependencyProperty ThumbSizeProperty =
        DependencyProperty.Register(
            nameof(ThumbSize),
            typeof(double),
            typeof(SliderCustom),
            new PropertyMetadata(18.0, null, CoerceThumbSize));

    /// <summary>
    /// Épaisseur (en px) de la piste.
    /// </summary>
    public static readonly DependencyProperty TrackHeightProperty =
        DependencyProperty.Register(
            nameof(TrackHeight),
            typeof(double),
            typeof(SliderCustom),
            new PropertyMetadata(6.0, null, CoerceTrackHeight));

    /// <summary>
    /// Forme de la piste : 0 = rectangle aux coins vifs,
    /// petite valeur = coins légèrement arrondis,
    /// grande valeur = pilule (défaut). Si CornerRadius (v58) est
    /// posée, c'est elle qui pilote la piste (voir CornerRadius).
    /// </summary>
    public static readonly DependencyProperty TrackCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(TrackCornerRadius),
            typeof(CornerRadius),
            typeof(SliderCustom),
            new PropertyMetadata(new CornerRadius(1000), null, CoerceCornerRadius));

    /// <summary>
    /// Forme de la pastille : 0 = carré, grande valeur = rond (défaut).
    /// Si CornerRadius (v58) est posée, c'est elle qui pilote la
    /// pastille (voir CornerRadius).
    /// </summary>
    public static readonly DependencyProperty ThumbCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ThumbCornerRadius),
            typeof(CornerRadius),
            typeof(SliderCustom),
            new PropertyMetadata(new CornerRadius(1000), null, CoerceCornerRadius));

    /// <summary>
    /// Coins arrondis du slider entier (nouveau v58) : pilote la
    /// piste ET la pastille d'un coup, comme le CornerRadius des
    /// autres contrôles (et comme RangeSliderCustom.CornerRadius,
    /// RA5.8). Null par défaut (RA5.1, défaut neutre) = les
    /// réglages fins TrackCornerRadius / ThumbCornerRadius
    /// pilotent, comportement d'avant la v58 inchangé. Posée, elle
    /// PRIME sur les deux réglages fins (même précédent que
    /// DividerCustom.LinePattern sur LineStyle) : remets-la à
    /// null pour revenir aux réglages fins. Ex. : CornerRadius="0"
    /// = piste et pastille carrées ; CornerRadius="6" = coins
    /// légèrement arrondis partout.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius?),
            typeof(SliderCustom),
            new PropertyMetadata(null, null, CoerceCornerRadius));

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(SliderCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(SliderCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(SliderCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(SliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(SliderCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(SliderCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));


    /// <summary>
    /// Affiche une bulle avec la valeur pendant qu'on glisse la
    /// pastille. Faux par défaut (pas de bulle).
    /// </summary>
    public static readonly DependencyProperty ValueTooltipProperty =
        DependencyProperty.Register(
            nameof(ValueTooltip),
            typeof(bool),
            typeof(SliderCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Format de la valeur dans la bulle (ex. « 0.0 »). : "0.0", "0 %").
    /// « 0.## » par défaut : 2 décimales max (ex. : « 42,5 »),
    /// pour ne pas afficher un méga-float quand on glisse le
    /// curseur. Null = la valeur telle quelle. Un format invalide
    /// est ignoré (la valeur telle quelle est affichée).
    /// </summary>
    public static readonly DependencyProperty ValueTooltipFormatProperty =
        DependencyProperty.Register(
            nameof(ValueTooltipFormat),
            typeof(string),
            typeof(SliderCustom),
            new PropertyMetadata("0.##"));

    /// <summary>
    /// Fond de la bulle de valeur. Défaut : gris très sombre #FF333333.
    /// </summary>
    public static readonly DependencyProperty ValueTooltipBackgroundProperty =
        DependencyProperty.Register(
            nameof(ValueTooltipBackground),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF333333")), null, FreezableHelper.CoercerPour(() => ValueTooltipBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la bulle de valeur. Défaut : blanc.
    /// </summary>
    public static readonly DependencyProperty ValueTooltipForegroundProperty =
        DependencyProperty.Register(
            nameof(ValueTooltipForeground),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(Media.Brushes.White, null, FreezableHelper.CoercerPour(() => ValueTooltipForegroundProperty)));

    #endregion

    #region Événement DragCompleted

    /// <summary>
    /// Se déclenche quand on RELÂCHE la pastille après un glissement
    /// (nouveau v56) : une seule fois, à la fin du geste — pas à
    /// chaque pas comme ValueChanged. C'est l'événement à écouter
    /// pour sauvegarder ou filtrer une seule fois, au relâchement,
    /// au lieu de réagir à chaque valeur intermédiaire du drag.
    /// La valeur finale est dans Value (déjà bornée et snappée).
    /// Les arguments sont ceux du Thumb de WPF
    /// (DragCompletedEventArgs) : e.Canceled dit si le glissement
    /// a été annulé (ex. : Échap), e.HorizontalChange /
    /// e.VerticalChange donnent le déplacement total du geste.
    /// Un simple clic sur la pastille sans bouger lève aussi
    /// l'événement (déplacement 0), comme le Thumb de WPF.
    /// Un clic sur la piste et les flèches du clavier ne le lèvent
    /// PAS (ce ne sont pas des glissements) : pour eux, écouter
    /// ValueChanged. Événement de geste : il part seulement sur un
    /// vrai relâchement, jamais sur une pose en code ou un Binding.
    /// En XAML : DragCompleted="MonSlider_DragCompleted".
    /// En code : monSlider.DragCompleted += (s, e) => { double n = monSlider.Value; };
    /// </summary>
    public static readonly RoutedEvent DragCompletedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DragCompleted),
            RoutingStrategy.Bubble,
            typeof(DragCompletedEventHandler),
            typeof(SliderCustom));

    /// <summary>DragCompleted.</summary>
    public event DragCompletedEventHandler DragCompleted
    {
        add => AddHandler(DragCompletedEvent, value);
        remove => RemoveHandler(DragCompletedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>Couleur de la piste.</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste.")]
    public Brush TrackBrush
    {
        get => (Brush)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    /// <summary>Couleur de la pastille.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille.")]
    public Brush ThumbBrush
    {
        get => (Brush)GetValue(ThumbBrushProperty);
        set => SetValue(ThumbBrushProperty, value);
    }

    /// <summary>Diamètre (en px) de la pastille.</summary>
    [Category("Disposition")]
    [Description("Diamètre (en px) de la pastille.")]
    public double ThumbSize
    {
        get => (double)GetValue(ThumbSizeProperty);
        set => SetValue(ThumbSizeProperty, value);
    }

    /// <summary>Épaisseur (en px) de la piste.</summary>
    [Category("Disposition")]
    [Description("Épaisseur (en px) de la piste.")]
    public double TrackHeight
    {
        get => (double)GetValue(TrackHeightProperty);
        set => SetValue(TrackHeightProperty, value);
    }

    /// <summary>Forme de la piste : 0 = rectangle aux coins vifs, petite valeur = coins légèrement arrondis, grande valeur = pilule (défaut).</summary>
    [Category("Apparence")]
    [Description("Forme de la piste : 0 = rectangle aux coins vifs, petite valeur = coins légèrement arrondis, grande valeur = pilule (défaut).")]
    public CornerRadius TrackCornerRadius
    {
        get => (CornerRadius)GetValue(TrackCornerRadiusProperty);
        set => SetValue(TrackCornerRadiusProperty, value);
    }

    /// <summary>Forme de la pastille : 0 = carré, grande valeur = rond (défaut).</summary>
    [Category("Apparence")]
    [Description("Forme de la pastille : 0 = carré, grande valeur = rond (défaut).")]
    public CornerRadius ThumbCornerRadius
    {
        get => (CornerRadius)GetValue(ThumbCornerRadiusProperty);
        set => SetValue(ThumbCornerRadiusProperty, value);
    }

    /// <summary>
    /// Coins du slider entier (piste + pastille). Null (défaut) =
    /// TrackCornerRadius / ThumbCornerRadius pilotent. Voir la DP.
    /// </summary>
    [Category("Apparence")]
    [Description("Coins du slider entier (piste + pastille).")]
    public CornerRadius? CornerRadius
    {
        get => (CornerRadius?)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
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

    /// <summary>Affiche une bulle avec la valeur pendant qu'on glisse la pastille.</summary>
    [Category("Comportement")]
    [Description("Affiche une bulle avec la valeur pendant qu'on glisse la pastille.")]
    public bool ValueTooltip
    {
        get => (bool)GetValue(ValueTooltipProperty);
        set => SetValue(ValueTooltipProperty, value);
    }

    /// <summary>Format de la valeur dans la bulle (ex. « 0.0 »).</summary>
    [Category("Comportement")]
    [Description("Format de la valeur dans la bulle (ex. « 0.0 »).")]
    public string? ValueTooltipFormat
    {
        get => (string?)GetValue(ValueTooltipFormatProperty);
        set => SetValue(ValueTooltipFormatProperty, value);
    }

    /// <summary>Fond de la bulle de valeur.</summary>
    [Category("Apparence")]
    [Description("Fond de la bulle de valeur.")]
    public Brush ValueTooltipBackground
    {
        get => (Brush)GetValue(ValueTooltipBackgroundProperty);
        set => SetValue(ValueTooltipBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la bulle de valeur.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte de la bulle de valeur.")]
    public Brush ValueTooltipForeground
    {
        get => (Brush)GetValue(ValueTooltipForegroundProperty);
        set => SetValue(ValueTooltipForegroundProperty, value);
    }

    #endregion

    #region Champs

    private Border? _track;
    private Thumb? _thumb;
    private Grid? _grid;

    #endregion

    #region Constructeur

    /// <summary>SliderCustom().</summary>
    public SliderCustom()
    {
        // Texte noir par défaut (cohérence avec les autres contrôles :
        // SetValue, pas SetCurrentValue — l'héritage l'écrase).
        SetValue(ForegroundProperty, Media.Brushes.Black);
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SliderCustom slider) slider.RefreshNeon();
    }

    #region Néon (lueur sur la piste, pas de texte à flouter)

    // La lueur est appliquée sur la piste ("PART_Track"), PAS sur
    // le contrôle entier (RA8.1 / RA8.2 : un effet sur le contrôle
    // entier désactive ClearType — ici il n'y a pas de texte dans
    // le template (la bulle de valeur est une Popup à part), mais
    // la règle reste la même et ça évite une double lueur).
    // Avant la v53 (audit RA8.1), l'effet était posé sur le
    // contrôle lui-même, dans le constructeur et dans le callback
    // Neon, sans jamais être ré-appliqué sur une couche interne.
    // Même patron que RangeSliderCustom.
    private void RefreshNeon()
    {
        if (_track != null)
        {
            NeonHelper.ApplyEffect(_track, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SliderCustom slider)
        {
            slider.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(slider, e.OldValue as string, e.NewValue as string);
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

    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);

        // Le layout dépend de l'orientation : le trigger du
        // template XAML échange les alignements et les liaisons
        // (v59 ; avant, le template était reconstruit en code).
        // La pastille se replace tout de suite ; le SizeChanged
        // de la piste la recale après le layout si la taille de
        // la piste a changé dans l'échange.
        if (e.Property == OrientationProperty)
        {
            AppliquerDimensionsPiste();
            PositionThumb();
        }

        // ThumbSize influence la course de la pastille : on la repositionne
        // (sinon elle reste décalée jusqu'au prochain changement de valeur).
        // TrackHeight/ThumbSize pilotent aussi les dimensions de
        // la piste et les minima de la grille (TPL-02, voir
        // AppliquerDimensionsPiste).
        if (e.Property == ThumbSizeProperty || e.Property == TrackHeightProperty)
        {
            AppliquerDimensionsPiste();
            PositionThumb();
        }

        // VAL-53 (round 5) : IsDirectionReversed inverse le
        // ratio sans changer ni la valeur ni la taille — sans
        // repositionnement ici, la pastille restait à l'ancienne
        // marge (70,5 des deux côtés). Minimum/Maximum changent
        // le ratio à valeur égale : même repositionnement
        // (garde d'égalité dans PositionThumb, coût nul si la
        // marge ne bouge pas).
        if (e.Property == IsDirectionReversedProperty
            || e.Property == MinimumProperty
            || e.Property == MaximumProperty)
        {
            PositionThumb();
        }
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (RA6.3 : sécurité si le template
        // est réappliqué — le DragCompleted de la pastille, relayé
        // comme événement DragCompleted du SliderCustom, suit le
        // même branchement que DragDelta / DragStarted).
        if (_thumb != null)
        {
            _thumb.DragDelta -= Thumb_DragDelta;
            _thumb.DragStarted -= Thumb_DragStarted;
            _thumb.DragCompleted -= Thumb_DragCompleted;
        }
        if (_grid != null) _grid.MouseLeftButtonDown -= Track_MouseDown;
        if (_track != null) _track.SizeChanged -= Track_SizeChanged;

        _track = GetTemplateChild("PART_Track") as Border;
        _thumb = GetTemplateChild("PART_Thumb") as Thumb;
        // (Repli : si GetTemplateChild ne retrouvait pas la grille
        // racine, on la prend comme premier enfant visuel — c'est elle.)
        _grid = GetTemplateChild("PART_SliderGrid") as Grid
            ?? (VisualTreeHelper.GetChildrenCount(this) > 0
                ? VisualTreeHelper.GetChild(this, 0) as Grid
                : null);

        if (_thumb != null)
        {
            _thumb.DragDelta += Thumb_DragDelta;
            _thumb.DragStarted += Thumb_DragStarted;
            _thumb.DragCompleted += Thumb_DragCompleted;
        }
        // FIX (2026-11-05) : le clic est écouté sur la grille entière,
        // pas juste sur la piste de 6 px (voir Track_MouseDown).
        if (_grid != null) _grid.MouseLeftButtonDown += Track_MouseDown;
        // La piste a changé de taille (layout, bascule
        // d'orientation par trigger) : la course de la pastille
        // change, on la replace sur la taille réelle.
        if (_track != null) _track.SizeChanged += Track_SizeChanged;
        AttachBadge(_grid);

        RefreshNeon();
        AppliquerDimensionsPiste();
        PositionThumb();
    }

    // Dimensions de la piste et minima de la grille selon
    // l'orientation (TPL-02, round 5). Posées en code : un
    // Binding AncestorType dans un Setter.Value de trigger
    // de template ne se rattache pas de façon fiable
    // (l'expression est créée avant que la partie soit
    // connectée à l'arbre, l'ancêtre n'est pas trouvé et
    // Width reste NaN — constaté aux rounds 3-5 ; Self et
    // TemplatedParent échouent aussi dans ce chemin, voir
    // le commentaire du trigger dans SliderCustom.xaml).
    // Le trigger ne garde que les alignements. Horizontal :
    // Height = TrackHeight, Width libre (Stretch) ;
    // vertical : Width = TrackHeight, Height libre
    // (Stretch). Minima de grille : la dimension
    // transversale réserve la place de la pastille
    // (ThumbSize), l'autre repart à 0. Le corps du template
    // ne porte AUCUN TemplateBinding sur ces dimensions
    // (re-vérification 2026-12-06) : les dépendants sont
    // notifiés après le callback d'instance, donc un
    // TrackHeight posé à l'exécution en vertical
    // repoussait Height=TrackHeight par-dessus le NaN posé
    // ici — piste effondrée, course à 0. Le code est seul
    // maître, appelé à l'application du template et à
    // chaque changement de TrackHeight/ThumbSize/
    // Orientation.
    private void AppliquerDimensionsPiste()
    {
        if (_track == null || _grid == null) return;
        // SetCurrentValue (TPL-02, triage round 5) : les
        // setters CLR posaient en SetValue et détruisaient un
        // Binding consommateur sur Width/Height de PART_Track
        // (template restylé) dès OnApplyTemplate. La valeur
        // courante suffit : TrackHeight/ThumbSize/Orientation
        // re-déclenchent cette méthode à chaque changement.
        if (Orientation == Orientation.Vertical)
        {
            _track.SetCurrentValue(WidthProperty, TrackHeight);
            _track.SetCurrentValue(HeightProperty, double.NaN);
            _grid.SetCurrentValue(MinWidthProperty, ThumbSize);
            _grid.SetCurrentValue(MinHeightProperty, 0.0);
        }
        else
        {
            _track.SetCurrentValue(WidthProperty, double.NaN);
            _track.SetCurrentValue(HeightProperty, TrackHeight);
            _grid.SetCurrentValue(MinWidthProperty, 0.0);
            _grid.SetCurrentValue(MinHeightProperty, ThumbSize);
        }
    }

    /// <summary>OnValueChanged(double, double).</summary>
    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        // Bulle ouverte (pendant un drag) : son texte suit la valeur.
        if (_valuePopup != null && _valuePopup.IsOpen && _valuePopupText != null)
        {
            // Drag en cours : la pastille se place tout de suite
            // (la bulle se repositionne sur sa position arrangée
            // dans le même geste, voir Thumb_DragDelta).
            PositionThumb();
            _valuePopupText.Text = FormatTooltipValue();
        }
        else
        {
            // Hors drag (PERF-09, 2026-12-05) : poser la marge de
            // la pastille à chaque pose (10 000 en rafale de
            // bindings) ne sert qu'à invalider l'arrange — seul
            // l'état final de la trame compte, comme le Slider
            // natif qui place sa pastille dans l'arrange. Le
            // placement est coalescé à priorité Render ; les
            // chemins géométriques (taille, template, piste)
            // gardent le placement immédiat.
            PlanifierPositionThumb();
        }
    }

    private bool _positionThumbPlanifiee;

    private void PlanifierPositionThumb()
    {
        if (_positionThumbPlanifiee) return;
        _positionThumbPlanifiee = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Render, () =>
        {
            _positionThumbPlanifiee = false;
            PositionThumb();
        });
    }

    /// <summary>OnRenderSizeChanged(SizeChangedInfo).</summary>
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        PositionThumb();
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
    // applique, ex. : BadgeText pose avant le chargement ; la pose
    // est rattrapee par AttachBadge dans OnApplyTemplate).
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Positionnement

    private double TrackLength()
    {
        if (_track == null) return 0;
        return Orientation == Orientation.Horizontal ? _track.ActualWidth : _track.ActualHeight;
    }

    // Gardes géométriques (audit v54, lot G) : une taille NaN
    // donnait une course NaN, donc une marge NaN (Thickness refuse
    // NaN : plantage au premier ValueChanged). NaN retombe sur le
    // défaut, négatif sur 0. La coercition borne la valeur
    // effective sans détruire un Binding.
    private static object CoerceThumbSize(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 18.0);
    }

    private static object CoerceTrackHeight(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 6.0);
    }

    // Coin effectif (v58) : CornerRadius (général, nullable) prime
    // sur le réglage fin quand il est posé. Entrées :
    // [0] CornerRadius (CornerRadius?), [1] TrackCornerRadius ou
    // ThumbCornerRadius (CornerRadius). Un CornerRadius ne peut
    // pas contenir de NaN (son constructeur le refuse) : rien à
    // assainir ici.
    // Garde géométrique des rayons (v58, W8 — même garde que
    // ScrollViewerCustom.CoerceCornerRadius, RA5.8) : chaque coin
    // non fini ou négatif devient 0, pour que la Border ne
    // reçoive jamais un rayon illisible (NaN = géométrie NaN).
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
    {
        return double.IsFinite(rayon) ? Math.Clamp(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;
    }

    // EffectiveCornerRadiusConverter : déplacé dans Common.cs en
    // v59 (le template XAML le référence en ressource).

    private void Track_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        PositionThumb();
    }

    /// <summary>
    /// Place la pastille selon Value. Appelé à chaque changement de
    /// valeur, de taille ou de template.
    /// </summary>
    private void PositionThumb()
    {
        if (_track == null || _thumb == null) return;

        double range = Maximum - Minimum;
        double ratio = range <= 0 ? 0 : (Value - Minimum) / range;
        // Ratio NaN (audit exhaustif 2026-12-05) : RangeBase
        // refuse les bornes infinies, mais Minimum = -1e308 et
        // Maximum = 1e308 donnent range = +Infini (débordement)
        // et (Maximum - Minimum) / range = NaN — Math.Min(1, NaN)
        // rend NaN et Thickness(NaN) levait ArgumentException
        // dans OnValueChanged. Même repli que
        // RangeSliderCustom.RatioOf : à Maximum -> 1, sinon 0.
        if (double.IsNaN(ratio)) ratio = Value >= Maximum ? 1 : 0;
        ratio = Math.Max(0, Math.Min(1, ratio)); // clamp 0..1
        // IsDirectionReversed (audit exhaustif 2026-12-05) : la
        // propriété héritée du Slider de base inverse le rendu
        // (Minimum à droite / en haut) ET le clavier (commandes
        // de la base) — le rendu maison l'ignorait : clavier et
        // pastille partaient en sens contraires. Le miroir RTL
        // reste celui du layout (PERSO-06), l'inversion ici est
        // orthogonale, comme IsInverted du natif (XOR RTL géré
        // par le layout, pas par le ratio).
        if (IsDirectionReversed) ratio = 1 - ratio;

        // La pastille voyage sur (piste - sa propre taille)
        double pos = ratio * Math.Max(0, TrackLength() - ThumbSize);

        // Garde d'égalité (optimisation 2026-12-04, PERF-09) :
        // les cycles d'écho TwoWay reposent souvent la même
        // position ; éviter le set (et l'invalidation d'arrange
        // qu'il déclenche) quand la marge ne change pas.
        Thickness marge = Orientation == Orientation.Horizontal
            ? new Thickness(pos, 0, 0, 0)
            : new Thickness(0, 0, 0, pos);
        if (_thumb.Margin != marge) _thumb.Margin = marge;
    }

    private void Thumb_DragDelta(object sender, DragDeltaEventArgs e)
    {
        double travel = Math.Max(0, TrackLength() - ThumbSize);
        if (travel <= 0) return;

        double range = Maximum - Minimum;
        double newValue;

        if (Orientation == Orientation.Horizontal)
        {
            // RTL : la piste est miroir (minimum à droite) —
            // tirer vers la droite diminue (PERSO-06, vrai bug
            // RTL : la position de la pastille se miroir toute
            // seule via l'alignement, pas le drag ni le clic).
            // IsDirectionReversed inverse aussi le sens du drag
            // (audit exhaustif 2026-12-05, parité Slider natif).
            double sens = FlowDirection == FlowDirection.RightToLeft ? -1 : 1;
            if (IsDirectionReversed) sens = -sens;
            newValue = Value + sens * e.HorizontalChange / travel * range;
        }
        else
        {
            // Vers le haut (VerticalChange négatif) = augmenter ;
            // IsDirectionReversed met Minimum en haut : le sens
            // s'inverse (audit exhaustif 2026-12-05).
            newValue = IsDirectionReversed
                ? Value + e.VerticalChange / travel * range
                : Value - e.VerticalChange / travel * range;
        }

        // SetCurrentValue : le drag met à jour la source d'un
        // Binding TwoWay au lieu de le détruire (SetValue le
        // remplacerait par une valeur locale, RA2.5).
        SetCurrentValue(ValueProperty, ApplySnap(newValue));

        // Bulle ouverte : elle suit la souris (repositionnée à
        // chaque mouvement, pas seulement à l'ouverture).
        PositionValuePopup();
    }

    private void Track_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_track == null) return;

        // FIX (2026-11-05) : le handler est sur la grille entière, donc
        // un clic sur la pastille arrive aussi ici — on l'ignore, sinon
        // la valeur sauterait avant même que le drag commence.
        if (_thumb != null && _thumb.IsMouseOver) return;

        // Le clic donne le focus au slider : les flèches ← → marchent
        // juste après, sans avoir à faire Tab d'abord.
        Focus();

        double travel = Math.Max(0, TrackLength() - ThumbSize);
        if (travel <= 0) return;

        Point p = e.GetPosition(_track);
        double ratio;

        if (Orientation == Orientation.Horizontal)
        {
            ratio = (p.X - ThumbSize / 2) / travel;
            // RTL : p.X est physique (depuis la gauche) mais le
            // minimum est à droite — le ratio s'inverse.
            if (FlowDirection == FlowDirection.RightToLeft) ratio = 1 - ratio;
        }
        else
        {
            ratio = 1 - (p.Y - ThumbSize / 2) / travel;
        }

        ratio = Math.Max(0, Math.Min(1, ratio));
        // IsDirectionReversed : le ratio visuel s'inverse
        // (audit exhaustif 2026-12-05, parité Slider natif).
        if (IsDirectionReversed) ratio = 1 - ratio;
        AppliquerClicPiste(Minimum + ratio * (Maximum - Minimum));
    }

    // Clic sur la piste (décision Samuel, 2026-12-05) :
    // IsMoveToPointEnabled honoré, comme le Slider de base
    // (sources WPF, Slider.OnPreviewMouseLeftButtonDown +
    // Track) — vrai : saut au point cliqué (snappé) ; faux
    // (défaut) : un pas de LargeChange vers le point, sens
    // selon la position relative à la valeur (les
    // RepeatButtons DecreaseLarge / IncreaseLarge du natif
    // déclenchent MoveToNextTick(±LargeChange)). La valeur
    // cliquée est déjà en espace valeur (ratio corrigé RTL
    // et IsDirectionReversed par l'appelant) : le sens du
    // pas respecte donc les deux inversions.
    private void AppliquerClicPiste(double valeurCliquee)
    {
        if (IsMoveToPointEnabled)
        {
            SetCurrentValue(ValueProperty, ApplySnap(valeurCliquee));
            return;
        }
        if (valeurCliquee > Value) DeplacerParGrandPas(LargeChange);
        else if (valeurCliquee < Value) DeplacerParGrandPas(-LargeChange);
    }

    // MoveToNextTick du Slider de base (sources WPF,
    // Slider.cs) : snappe Value + direction borné, et si le
    // snap ramène à Value, cherche le tick suivant dans le
    // sens du pas (collection Ticks, sinon TickFrequency) —
    // sans cette recherche, un LargeChange plus petit que
    // le pas de tick laisserait la valeur immobile.
    private void DeplacerParGrandPas(double direction)
    {
        if (direction == 0.0) return;
        double value = Value;
        double next = ApplySnap(Math.Max(Minimum, Math.Min(Maximum, value + direction)));
        bool greaterThan = direction > 0;
        if (next == value
            && !(greaterThan && value == Maximum)
            && !(!greaterThan && value == Minimum))
        {
            DoubleCollection ticks = Ticks;
            if (ticks != null && ticks.Count > 0)
            {
                for (int i = 0; i < ticks.Count; i++)
                {
                    double tick = ticks[i];
                    if (double.IsNaN(tick)) continue;
                    if ((greaterThan && tick > value && (tick < next || next == value))
                        || (!greaterThan && tick < value && (tick > next || next == value)))
                    {
                        next = tick;
                    }
                }
            }
            else if (IsSnapToTickEnabled && double.IsFinite(TickFrequency) && TickFrequency > 0)
            {
                double tickNumber = Math.Round((value - Minimum) / TickFrequency);
                tickNumber += greaterThan ? 1.0 : -1.0;
                next = Minimum + tickNumber * TickFrequency;
            }
        }
        if (next != value) SetCurrentValue(ValueProperty, next);
    }

    /// <summary>
    /// Applique le snap sur les ticks quand IsSnapToTickEnabled.
    /// Fait explicitement ici car la valeur est posée par code (drag, clic,
    /// clavier) et on ne peut pas compter sur la coercition de la base.
    /// Idempotent : snapper une valeur déjà snappée ne change rien, donc
    /// aucun risque si la base le fait aussi.
    /// Gardes v57 (C23) : une valeur NaN retombe sur Minimum (le
    /// même repli que la coercition RangeBase de Value) et un
    /// TickFrequency non fini ou nul désactive le snap au lieu de
    /// produire NaN (avant : TickFrequency = +∞ donnait
    /// 0 * ∞ = NaN, et ApplySnap(NaN) donnait NaN).
    /// </summary>
    private double ApplySnap(double value)
    {
        // NaN en entrée : RangeBase borne un Value NaN à Minimum ;
        // on fait pareil ici pour ne jamais poser NaN en retour.
        // Minimum NaN (ne devrait pas arriver via RangeBase)
        // retombe sur le défaut 0.
        if (double.IsNaN(value)) return double.IsNaN(Minimum) ? 0.0 : Minimum;

        if (!IsSnapToTickEnabled) return value;

        // Ticks explicites (audit exhaustif 2026-12-05) : le
        // Slider de base snappe sur la collection Ticks quand
        // elle est non vide et IGNORE alors TickFrequency
        // (Slider.SnapToTick, sources WPF) — le drag maison ne
        // connaissait que TickFrequency : avec des Ticks posés,
        // le clavier snappait juste et le drag faux. Même
        // algorithme que la base : tick précédent / suivant,
        // égalité -> suivant.
        DoubleCollection ticks = Ticks;
        if (ticks != null && ticks.Count > 0)
        {
            double precedent = Minimum;
            double suivant = Maximum;
            for (int i = 0; i < ticks.Count; i++)
            {
                double tick = ticks[i];
                if (double.IsNaN(tick)) continue;
                if (tick < value && tick > precedent) precedent = tick;
                else if (tick > value && tick < suivant) suivant = tick;
                else if (tick == value) return value;
            }
            return value >= (precedent + suivant) * 0.5 ? suivant : precedent;
        }

        double freq = TickFrequency;
        // Fréquence non finie (+∞ / NaN) ou nulle / négative : pas
        // de snap possible, la valeur repart telle quelle et
        // RangeBase la borne au SetCurrentValue des appelants.
        // Avant, +∞ passait le test « freq > 0 » et produisait NaN.
        if (!double.IsFinite(freq) || freq <= 0) return value;

        double snapped = Math.Round((value - Minimum) / freq, MidpointRounding.AwayFromZero) * freq + Minimum;
        // Filet de sécurité : des bornes infinies peuvent encore
        // donner un snap NaN (∞ - ∞) ; la valeur non snappée vaut
        // mieux qu'un NaN posé dans Value.
        if (double.IsNaN(snapped)) return value;
        double borne = Math.Max(Minimum, Math.Min(Maximum, snapped));
        return double.IsNaN(borne) ? value : borne;
    }

    #endregion

    #region Bulle de valeur (ValueTooltip)

    // Bulle qui montre la valeur pendant qu'on glisse la pastille.
    // C'est une Popup à part (pas dans le template), placée en
    // coordonnées écran (PlacementMode.Absolute) et repositionnée à
    // chaque DragDelta (PositionValuePopup) : elle suit la pastille,
    // centrée au-dessus (horizontal) ou à gauche (vertical). Créée
    // une seule fois, à la première utilisation. Montrée seulement
    // pendant le drag (DragStarted -> DragCompleted) ; un clic sur
    // la piste ou les flèches du clavier ne l'ouvrent pas.
    private Popup? _valuePopup;
    private TextBlock? _valuePopupText;

    private void EnsureValuePopup()
    {
        if (_valuePopup != null) return;

        _valuePopupText = new TextBlock
        {
            FontSize = 12,
            Margin = new Thickness(6, 3, 6, 3)
        };
        _valuePopupText.SetBinding(
            TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(ValueTooltipForeground)) { Source = this });

        Border bulle = new()
        {
            CornerRadius = new CornerRadius(4),
            Child = _valuePopupText
        };
        bulle.SetBinding(
            Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(ValueTooltipBackground)) { Source = this });

        _valuePopup = new Popup
        {
            Child = bulle,
            AllowsTransparency = true,
            StaysOpen = false
        };
    }

    private string FormatTooltipValue()
    {
        if (!string.IsNullOrEmpty(ValueTooltipFormat))
        {
            try
            {
                return Value.ToString(ValueTooltipFormat, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                // Format invalide : on affiche la valeur telle quelle.
            }
        }
        return Value.ToString(CultureInfo.InvariantCulture);
    }

    private void ShowValuePopup()
    {
        if (!ValueTooltip) return;
        EnsureValuePopup();
        if (_valuePopup == null || _valuePopupText == null || _thumb == null) return;

        _valuePopupText.Text = FormatTooltipValue();
        // Placement ABSOLU (coordonnées écran) : la position est
        // calculée par PositionValuePopup, juste après l'ouverture.
        // (PlacementTarget + PlacementMode.Top ne suivaient pas la
        // pastille : une Popup WPF ne se repositionne pas quand sa
        // cible bouge — la bulle restait là où le drag avait commencé.)
        _valuePopup.Placement = PlacementMode.Absolute;
        _valuePopup.IsOpen = true;
        PositionValuePopup();
    }

    // Repositionne la bulle sur la pastille (coordonnées écran),
    // centrée au-dessus (horizontal) ou à gauche (vertical).
    // Appelée à l'ouverture et à chaque DragDelta : la bulle suit
    // la pastille, pas la souris — quand on attrape la pastille par
    // le bord, la souris est décalée du centre, et la bulle
    // au-dessus de la souris paraissait de travers. Le texte suit
    // la valeur.
    private void PositionValuePopup()
    {
        if (_valuePopup == null || _valuePopupText == null) return;
        if (!_valuePopup.IsOpen || !IsLoaded) return;
        if (_valuePopup.Child == null || _thumb == null) return;

        _valuePopupText.Text = FormatTooltipValue();

        // Centre de la pastille, en coordonnées écran.
        Point centre = _thumb.TranslatePoint(
            new Point(_thumb.ActualWidth / 2, _thumb.ActualHeight / 2), this);
        Point ecran = PointToScreen(centre);
        // Taille réelle de la bulle (mesurée à la volée, sinon
        // DesiredSize serait 0 avant le premier affichage).
        _valuePopup.Child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Size taille = _valuePopup.Child.DesiredSize;

        if (Orientation == Orientation.Vertical)
        {
            // À gauche de la pastille, centrée verticalement sur elle.
            double gauche = ecran.X - _thumb.ActualWidth / 2;
            _valuePopup.HorizontalOffset = gauche - taille.Width - 10;
            _valuePopup.VerticalOffset = ecran.Y - taille.Height / 2;
        }
        else
        {
            // Au-dessus de la pastille, centrée horizontalement sur elle.
            double haut = ecran.Y - _thumb.ActualHeight / 2;
            _valuePopup.HorizontalOffset = ecran.X - taille.Width / 2;
            _valuePopup.VerticalOffset = haut - taille.Height - 10;
        }
    }

    private void HideValuePopup()
    {
        if (_valuePopup != null) _valuePopup.IsOpen = false;
    }

    private void Thumb_DragStarted(object sender, DragStartedEventArgs e)
    {
        ShowValuePopup();
    }

    private void Thumb_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        HideValuePopup();

        // On relaye la fin du glissement comme événement du
        // SliderCustom (nouveau v56) : la classe de base Slider
        // n'expose pas de DragCompleted (RA4.1 — c'est le Thumb
        // qui le lève, et notre template n'a pas de PART_Track au
        // sens de la base : la pastille est « PART_Thumb », branchée dans
        // OnApplyTemplate avec désabonnement préalable, RA6.3).
        // Nouveaux arguments (on ne mute pas ceux du Thumb) :
        // même déplacement total et même Canceled, mais
        // l'événement levé est DragCompletedEvent et la source
        // est le SliderCustom — en XAML, DragCompleted="..."
        // marche directement sur le contrôle.
        var args = new DragCompletedEventArgs(
            e.HorizontalChange, e.VerticalChange, e.Canceled)
        {
            RoutedEvent = DragCompletedEvent
        };
        RaiseEvent(args);
    }

    #endregion

}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="SliderCustom"/> :
/// même contrat que le peer de base (motif RangeValue), nom et
/// texte d'aide gardés — un peer ne doit jamais lever sur
/// un objet consommateur hostile (TPL-05) : le GetNameCore
/// de base passe par GetPlainText (Content.ToString() sans
/// garde d'un ContentControl) et LabeledBy (GetName du peer
/// étiquette), le GetHelpTextCore de base par le ToolTip
/// FrameworkElement et son GetPlainText. Repli gardé : les
/// valeurs posées par AutomationProperties, lues
/// directement.
/// </summary>
public class SliderCustomAutomationPeer : SliderAutomationPeer
{
    /// <summary>Crée le peer pour le contrôle donné.</summary>
    public SliderCustomAutomationPeer(SliderCustom owner) : base(owner)
    {
        // Harmonisation librairie (audit 2026-12-05) :
        // les autres peers de plage annoncent le
        // changement IsReadOnly quand IsEnabled bascule
        // (le peer RangeBase de base ne le fait pas —
        // seul IsEnabled est annoncé par UpdatePeer).
        // Même patron que RangeSliderCustom.
        owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA (audit UIA, équipe B) — un handler qui lève
    // cassait la lecture de la propriété AccessKey. Repli :
    // la valeur AutomationProperties.AccessKey posée.
    // (Balayage anomalies latentes 2026-12-05 : garde
    // étendue aux peers que l'audit n'avait pas couverts.)
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch { return AutomationProperties.GetAccessKey(Owner) ?? string.Empty; }
    }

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
        try { texte = (Owner as SliderCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private void OnOwnerIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        bool ancienReadOnly = !(bool)e.OldValue;
        bool readOnly = !IsEnabled();
        if (ancienReadOnly == readOnly) return;
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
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

    // Motif RangeValue gardé (balayage anomalies latentes
    // 2026-12-05) : le SetValueCore de RangeBase pose par
    // le setter CLR Value et détruit un Binding sur Value
    // (SliderAutomationPeer ne le remplace pas) — voir
    // FournisseurPlageGarde.
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.RangeValue)
        {
            return base.GetPattern(patternInterface) is IRangeValueProvider interne
                ? new FournisseurPlageGarde((SliderCustom)Owner, interne)
                : null;
        }
        return base.GetPattern(patternInterface);
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // La marche visuelle de base crée le peer de chaque
        // enfant visuel sans garde : un enfant d'un
        // template consommateur dont OnCreateAutomationPeer
        // lève faisait échouer GetChildrenCore, donc
        // UpdateSubtree à chaque layout (balayage anomalies
        // latentes 2026-12-05 — même garde que les autres
        // peers à marche de base). Repli gardé enfant par
        // enfant.
        // Pastille Badge strictement Raw-only (UIA-12, run
        // 97c6278) : la marche de base la promeut en enfant
        // direct (les Grid/Border du template n'ont aucun
        // peer) — écartée des enfants, ItemStatus la porte.
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch { return UiaHelper.CollecterPeersVisuels(Owner); }
    }
}
