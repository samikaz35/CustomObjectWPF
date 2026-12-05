// CustomObjectWPF — CircularProgressBarCustom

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
/// Anneau de progression custom : une piste circulaire + un arc de
/// remplissage + un pourcentage optionnel centré. Tout est fait en
/// code (pas de ProgressBar WPF dessous : on contrôle le style à
/// 100 %, comme ProgressBarCustom, le modèle direct de ce contrôle).
///
/// Utilisation de base (XAML) :
///   &lt;custom:CircularProgressBarCustom Value="42" Maximum="100"
///                                  ShowPercentage="True" />
///   — Value : la progression (0 par défaut, entre Minimum et Maximum).
///   — Maximum : la valeur qui correspond à un anneau plein (100 par
///     défaut). Ex. : pour un téléchargement, Maximum = taille totale
///     en octets, Value = octets déjà reçus.
///   — ShowPercentage : True pour afficher "42 %" au centre de
///     l'anneau (vrai par défaut : l'anneau sans texte, c'est juste
///     un cercle — le texte est l'intérêt du contrôle).
///   — StartAngle : l'angle de départ de l'arc, en degrés, sens
///     horaire, -90 = en haut (défaut). 0 = à droite, 90 = en bas.
/// En code : monAnneau.Value = 75; — l'arc suit tout seul.
/// L'arc est recalculé à chaque changement de Value / Minimum /
/// Maximum / RingThickness / StartAngle et à chaque redimensionnement
/// (SizeChanged). L'anneau s'adapte à la taille du contrôle (120x120
/// par défaut, mais Width / Height en XAML reprennent le dessus).
///
/// NOTE — pas de CornerRadius (RA4.5.a) : un anneau n'a pas de coins,
/// la propriété n'aurait aucun sens ici. C'est volontaire, pas un oubli.
/// NOTE (v53) : l'anneau reste un cercle même si Width != Height
/// (la piste est rendue carrée sur le plus petit côté, centrée) —
/// sinon la piste s'étirait en ellipse et le néon suivait.
/// NOTE (v53, V2) : le % suit le thème (PercentageForeground null =
/// Foreground, qui suit ThemeForeground).
/// NOTE — pas de Watermark (RA4.5) : un texte d'aide n'a pas de sens
/// sur un indicateur de progression (ce n'est pas un champ de saisie).
/// </summary>
/// <summary>
/// Barre de progression circulaire (anneau, arc, pourcentage,
/// mode indéterminé en rotation). La géométrie de l'arc et la
/// rotation sont calculées en code (RefreshRing / RefreshSpin) :
/// elles dépendent de ActualWidth / ActualHeight.
/// Template en XAML (Model/CircularProgressBarCustom.xaml,
/// fusionné par Themes/Generic.xaml, v59) : les parties
/// nommées PART_... sont le contrat du template (voir
/// [TemplatePart] ci-dessous).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_FrameBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_TrackEllipse", Type = typeof(Ellipse))]
[TemplatePart(Name = "PART_FillPath", Type = typeof(Path))]
[TemplatePart(Name = "PART_PercentageText", Type = typeof(TextBlock))]
public class CircularProgressBarCustom : Control
{

    // v59 : le template vit en XAML (Model/CircularProgressBarCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur CircularProgressBarCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static CircularProgressBarCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CircularProgressBarCustom),
            new FrameworkPropertyMetadata(typeof(CircularProgressBarCustom)));
    }
    #region Dependency Properties

    /// <summary>
    /// Valeur courante (la progression). Entre Minimum et Maximum :
    /// 0 = anneau vide, Maximum = anneau plein. L'arc suit tout seul
    /// quand elle change (callback -> RefreshRing). Une valeur hors
    /// bornes est coercée entre Minimum et Maximum (v57, W3,
    /// façon RangeBase, comme ProgressBarCustom — RA5.8) : Value
    /// relue vaut toujours une valeur dans l'intervalle — NaN
    /// donne Minimum, +∞ donne Maximum, −∞ donne Minimum. La
    /// coercition préserve les Bindings TwoWay. Bindable dans
    /// les deux sens (TwoWay par
    /// défaut, comme RangeBase.Value — vérifié en v56, déjà en
    /// place ; ProgressBarCustom a reçu le même réglage en v56).
    /// </summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(double),
            typeof(CircularProgressBarCustom),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnValueChanged,
                CoerceProgressValue));

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control)
        {
            // Persistance de la valeur effective (VAL-24) : la
            // coercition seule laisse la valeur de base hors
            // bornes (150) — un Binding TwoWay la repoussait
            // telle quelle au modèle, et un Maximum remonté la
            // ressuscitait. Réécrire la base à la valeur
            // effective fait remonter la valeur bornée au modèle
            // (SetCurrentValue à effective inchangée ne relance
            // pas ce callback).
            control.SetCurrentValue(ValueProperty, (double)e.NewValue);
            control.RefreshRing();
            control.LeverEvenementValeurUia((double)e.OldValue, (double)e.NewValue);
            if (!SilentUpdate.IsSilent)
            {
                control.RaiseEvent(new RoutedPropertyChangedEventArgs<double>(
                    (double)e.OldValue, (double)e.NewValue, ValueChangedEvent));
            }
        }
    }

    /// <summary>
    /// Valeur minimale. Défaut : 0.
    /// </summary>
    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(
            nameof(Minimum),
            typeof(double),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(0.0, OnRangeChanged));

    /// <summary>
    /// Valeur maximale : la valeur qui correspond à un anneau plein.
    /// Défaut : 100.
    /// </summary>
    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            nameof(Maximum),
            typeof(double),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(100.0, OnRangeChanged));

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control)
        {
            // Bornes changées : Value est re-coercée dans le
            // nouvel intervalle (v57, W3) — CoerceValue lève
            // OnValueChanged si la valeur effective bouge.
            control.CoerceValue(ValueProperty);
            // Re-coercition propagée : la base suit la valeur
            // effective re-bornée (VAL-24).
            control.SetCurrentValue(ValueProperty, control.Value);
            control.RefreshRing();
            control.LeverEvenementBorneUia(
                e.Property == MinimumProperty
                    ? RangeValuePatternIdentifiers.MinimumProperty
                    : RangeValuePatternIdentifiers.MaximumProperty,
                (double)e.OldValue, (double)e.NewValue);
        }
    }

    // Coercition de Value (v57, W3), façon RangeBase : bornée à
    // [Minimum, Maximum], NaN -> Minimum, +∞ -> Maximum,
    // −∞ -> Minimum. Même logique que ProgressBarCustom
    // (RA5.8). Avant, l'affichage bornait mais Value relue
    // restait NaN / infinie / 150. Une borne NaN est traitée
    // comme 0 (Minimum) ou comme Minimum (Maximum), et
    // Maximum < Minimum est ramené à Minimum pour la coercition
    // (les propriétés Minimum / Maximum elles-mêmes ne sont pas
    // réécrites). CoerceValueCallback : les Bindings TwoWay
    // survivent (jamais de SetValue dans un callback). Le mode
    // indéterminé anime la rotation de l'arc, pas Value : la
    // coercition ne le touche pas.
    private static object CoerceProgressValue(DependencyObject d, object baseValue)
    {
        var control = (CircularProgressBarCustom)d;
        double lo = double.IsNaN(control.Minimum) ? 0.0 : control.Minimum;
        double hi = double.IsNaN(control.Maximum) ? lo : control.Maximum;
        if (hi < lo) hi = lo;
        double v = (double)baseValue;
        double coerced = double.IsNaN(v) || v < lo ? lo : v > hi ? hi : v;
        // Correction différée (round 2, VAL-24) : quand la
        // coercition change la valeur (150 -> 100) mais que la
        // valeur effective ne bouge pas (100 -> 100, pose
        // SetCurrentValue(150) sur une barre déjà à 100), aucun
        // callback ne part : la persistance d'OnValueChanged ne
        // tourne pas et le Binding TwoWay pousse la valeur brute
        // 150 au modèle. On planifie donc, hors du callback de
        // coercition (jamais de SetValue dedans), une réécriture
        // de la base à la valeur effective : le modèle reçoit
        // 100 (contrat W3). Fusionnée par drapeau : une seule
        // correction en attente à la fois.
        if (!coerced.Equals(v)) control.PlanifierCorrectionValeur();
        return coerced;
    }

    private bool _correctionValeurPlanifiee;

    private void PlanifierCorrectionValeur()
    {
        if (_correctionValeurPlanifiee) return;
        _correctionValeurPlanifiee = true;
        Dispatcher.BeginInvoke(WPF.Threading.DispatcherPriority.DataBind, () =>
        {
            _correctionValeurPlanifiee = false;
            SetCurrentValue(ValueProperty, Value);
        });
    }

    /// <summary>
    /// Couleur de la piste (l'anneau de fond, cercle complet).
    /// Défaut : null = retombée sur le gris #FF555555 (la même que
    /// ProgressBarCustom, via FirstNonNullBrushConverter, RA5.1).
    /// </summary>
    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(
            nameof(TrackBrush),
            typeof(Brush),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(null, OnBrushChanged));

    /// <summary>
    /// Couleur de l'arc de remplissage.
    /// Défaut : null = retombée sur le cyan #FF00D1FF (la même que
    /// ProgressBarCustom, via FirstNonNullBrushConverter, RA5.1).
    /// </summary>
    public static readonly DependencyProperty FillBrushProperty =
        DependencyProperty.Register(
            nameof(FillBrush),
            typeof(Brush),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(null, OnBrushChanged));

    private static void OnBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control) control.RefreshRing();
    }

    /// <summary>
    /// Épaisseur de l'anneau (piste + arc), en px. Défaut : 8.
    /// Une valeur négative est ramenée à 0 (anneau invisible).
    /// </summary>
    public static readonly DependencyProperty RingThicknessProperty =
        DependencyProperty.Register(
            nameof(RingThickness),
            typeof(double),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(8.0, OnRingGeometryChanged));

    /// <summary>
    /// Angle de départ de l'arc, en degrés, sens horaire.
    /// Défaut : -90 = en haut (comme une horloge à midi). 0 = à
    /// droite, 90 = en bas, 180 / -180 = à gauche.
    /// </summary>
    public static readonly DependencyProperty StartAngleProperty =
        DependencyProperty.Register(
            nameof(StartAngle),
            typeof(double),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(-90.0, OnRingGeometryChanged));

    private static void OnRingGeometryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control) control.RefreshRing();
    }

    /// <summary>
    /// Affiche le pourcentage centré dans l'anneau (ex. « 50 % »). : "42 %").
    /// Vrai par défaut (contrairement à ProgressBarCustom, où il est
    /// faux par défaut : une barre sans texte reste une barre, un
    /// anneau sans texte reste un cercle — le texte est l'intérêt du
    /// contrôle).
    /// </summary>
    public static readonly DependencyProperty ShowPercentageProperty =
        DependencyProperty.Register(
            nameof(ShowPercentage),
            typeof(bool),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(true, OnShowPercentageChanged));

    private static void OnShowPercentageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control) control.RefreshRing();
    }

    /// <summary>
    /// Vrai = mode indéterminé : un arc animé qui tourne en boucle
    /// (comme un gif de chargement), sans %. La Value est ignorée.
    /// Défaut : faux.
    /// </summary>
    public static readonly DependencyProperty IsIndeterminateProperty =
        DependencyProperty.Register(
            nameof(IsIndeterminate),
            typeof(bool),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(false, OnIsIndeterminateChanged));

    private static void OnIsIndeterminateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control)
        {
            control.RefreshRing();
            control.RefreshSpin();
        }
    }

    /// <summary>
    /// Couleur du texte du pourcentage. Défaut : null = retombée sur
    /// Foreground (v53, rapport v52 : le % restait noir en thème
    /// sombre), via FirstNonNullBrushConverter (RA5.1). Foreground
    /// suit le thème (SetResourceReference dans le constructeur).
    /// </summary>
    public static readonly DependencyProperty PercentageForegroundProperty =
        DependencyProperty.Register(
            nameof(PercentageForeground),
            typeof(Brush),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(null));

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    /// <summary>
    /// Rayon de flou de la lueur néon. Défaut : 20 (RA5.8.1,
    /// harmonisé avec tous les autres contrôles — jamais 12).
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). : "3", "Nouveau"). null
    /// (défaut) = pas de pastille. Vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight (en haut
    /// à droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control) control.RefreshNeon();
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control) control.RefreshBadge();
    }

    #endregion

    #region Événement ValueChanged

    /// <summary>
    /// Se déclenche quand Value change (code ou Binding), avec
    /// l'ancienne et la nouvelle valeur — comme le ProgressBar
    /// de WPF (RangeBase.ValueChanged) (nouveau v54).
    /// En XAML : ValueChanged="MonAnneau_ValueChanged".
    /// En code : monAnneau.ValueChanged += (s, e) => { double n = e.NewValue; };
    /// </summary>
    public static readonly RoutedEvent ValueChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ValueChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<double>),
            typeof(CircularProgressBarCustom));

    /// <summary>ValueChanged.</summary>
    public event RoutedPropertyChangedEventHandler<double> ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>Valeur courante (la progression).</summary>
    [Category("Données")]
    [Description("Valeur courante (la progression).")]
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Valeur minimale.</summary>
    [Category("Données")]
    [Description("Valeur minimale.")]
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>Valeur maximale : la valeur qui correspond à un anneau plein.</summary>
    [Category("Données")]
    [Description("Valeur maximale : la valeur qui correspond à un anneau plein.")]
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Couleur de la piste (l'anneau de fond, cercle complet).</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste (l'anneau de fond, cercle complet).")]
    public Brush? TrackBrush
    {
        get => (Brush?)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    /// <summary>Couleur de l'arc de remplissage.</summary>
    [Category("Apparence")]
    [Description("Couleur de l'arc de remplissage.")]
    public Brush? FillBrush
    {
        get => (Brush?)GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    /// <summary>Épaisseur de l'anneau (piste + arc), en px.</summary>
    [Category("Disposition")]
    [Description("Épaisseur de l'anneau (piste + arc), en px.")]
    public double RingThickness
    {
        get => (double)GetValue(RingThicknessProperty);
        set => SetValue(RingThicknessProperty, value);
    }

    /// <summary>Angle de départ de l'arc, en degrés, sens horaire.</summary>
    [Category("Comportement")]
    [Description("Angle de départ de l'arc, en degrés, sens horaire.")]
    public double StartAngle
    {
        get => (double)GetValue(StartAngleProperty);
        set => SetValue(StartAngleProperty, value);
    }

    /// <summary>Affiche le pourcentage centré dans l'anneau (ex. « 50 % »).</summary>
    [Category("Comportement")]
    [Description("Affiche le pourcentage centré dans l'anneau (ex. « 50 % »).")]
    public bool ShowPercentage
    {
        get => (bool)GetValue(ShowPercentageProperty);
        set => SetValue(ShowPercentageProperty, value);
    }

    /// <summary>
    /// Mode indéterminé : arc animé qui tourne, sans %. Défaut : faux.
    /// </summary>
    [Category("Comportement")]
    [Description("Mode indéterminé : arc animé qui tourne, sans %.")]
    public bool IsIndeterminate
    {
        get => (bool)GetValue(IsIndeterminateProperty);
        set => SetValue(IsIndeterminateProperty, value);
    }

    /// <summary>Couleur du texte du pourcentage.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte du pourcentage.")]
    public Brush? PercentageForeground
    {
        get => (Brush?)GetValue(PercentageForegroundProperty);
        set => SetValue(PercentageForegroundProperty, value);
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

    /// <summary>Rayon de flou de la lueur néon.</summary>
    [Category("Néon")]
    [Description("Rayon de flou de la lueur néon.")]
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

    /// <summary>CircularProgressBarCustom().</summary>
    public CircularProgressBarCustom()
    {
        // Taille par défaut 120x120, en SetCurrentValue (RA5.3) : un
        // attribut Width / Height en XAML ou un Setter de Style
        // reprend le dessus (une assignation directe créerait une
        // valeur locale qui battrait le Style).
        SetCurrentValue(WidthProperty, 120.0);
        SetCurrentValue(HeightProperty, 120.0);
        // Fond blanc + texte noir par défaut (cohérence avec les autres
        // contrôles). Le fond n'est pas visible (le template ne lie pas
        // Background : seul l'anneau est dessiné), mais il garde le
        // contrôle cohérent dans un Style sombre. Background n'est pas
        // hérité : SetCurrentValue marche (RA5.3). Foreground EST
        // hérité : SetValue, comme ProgressBarCustom (RA5.4) — un
        // attribut en XAML reprend le dessus, un Setter de Style non.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        // V2 (v53) : Foreground suit le thème (blanc en sombre, noir en
        // clair) via la clé ThemeForeground — c'est lui que le % reprend
        // quand PercentageForeground est null. Même mécanisme et même
        // compromis RA5.4 que le CheckBoxCustom (v53) : un attribut
        // Foreground en XAML reprend le dessus, un Setter de Style non ;
        // sans ThemeManager, le Setter du style implicite (noir) reprend.
        SetResourceReference(ForegroundProperty, ThemeManager.ForegroundKey);
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Néon (lueur sur la piste, texte net)

    // La lueur est appliquée sur l'Ellipse de la piste ("PART_TrackEllipse"),
    // PAS sur le contrôle entier : le texte du pourcentage reste net
    // (sinon ClearType désactivé + flou). L'arc et le texte sont des
    // frères de la piste (rendus par-dessus) : la lueur ne se voit
    // qu'en halo autour de l'anneau, c'est ce qu'on veut.
    // Les parties nommées du template (retrouvées au OnApplyTemplate).
    private Ellipse? _trackEllipse;
    private Path? _fillPath;
    private TextBlock? _percentageText;

    // Animation du mode indéterminé (spinner) : voir RefreshSpin
    // (même pattern que ButtonCustom.IsLoading : BeginAnimation
    // direct sur le RotateTransform, pas de Storyboard — la v33
    // avec Storyboard ne tournait pas). Pas de champ : la rotation
    // est créée en code dans RefreshSpin.

    // --- Accessibilité (UIA, v59 durcissement) ---
    // Peer dédié : le contrôle dérive de Control, sans peer
    // propre — sans cette surcharge, les lecteurs d'écran voient
    // un élément muet. Voir CircularProgressBarCustomAutomationPeer en fin de
    // fichier.
    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new CircularProgressBarCustomAutomationPeer(this);

    // Lève l'événement de changement de valeur UIA
    // (RangeValue). Gardé par ListenerExists : sans client
    // UIA, aucun coût et aucun peer créé. Les événements UIA
    // se lèvent même sous SilentUpdate (ils décrivent l'état,
    // pas l'interaction).
    private void LeverEvenementValeurUia(double oldValue, double newValue)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is CircularProgressBarCustomAutomationPeer peer)
            peer.RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, oldValue, newValue);
    }

    private void LeverEvenementBorneUia(AutomationProperty propriete, double oldValue, double newValue)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is CircularProgressBarCustomAutomationPeer peer)
            peer.RaisePropertyChangedEvent(propriete, oldValue, newValue);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _trackEllipse = GetTemplateChild("PART_TrackEllipse") as Ellipse;
        _fillPath = GetTemplateChild("PART_FillPath") as Path;
        _percentageText = GetTemplateChild("PART_PercentageText") as TextBlock;
        Grid? rootGrid = GetTemplateChild("PART_RootGrid") as Grid;

        // On se désabonne d'abord (sécurité si le template est réappliqué, RA6.3).
        SizeChanged -= OnSizeChanged;
        SizeChanged += OnSizeChanged;
        Loaded -= OnLoaded;
        Loaded += OnLoaded;
        Unloaded -= OnUnloaded;
        Unloaded += OnUnloaded;

        RefreshNeon();
        // Premier calcul de l'arc (ActualWidth / ActualHeight sont
        // connus ici, et SizeChanged recalculera à chaque
        // redimensionnement). État initial posé ici, pas par un
        // trigger (RA6.2).
        RefreshRing();
        RefreshSpin();
        AttachBadge(rootGrid);
        RefreshBadge();
    }

    private void RefreshNeon()
    {
        if (_trackEllipse != null)
        {
            NeonHelper.ApplyEffect(_trackEllipse, Neon, NeonColor, NeonRadius);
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

    // Le template vit en XAML (Model/CircularProgressBarCustom.xaml,
    // v59) : cadre PART_FrameBorder (derrière l'anneau, ne capte
    // pas les clics), piste PART_TrackEllipse (Stroke posé en code
    // par RefreshRing, taille carrée en code), arc PART_FillPath
    // (géométrie en code), pourcentage PART_PercentageText
    // (FirstNonNullBrushConverter). Aucun trigger, comme avant.

    // La taille a changé : l'arc (en px) doit suivre. La rotation,
    // elle, ne dépend pas de la taille (RenderTransformOrigin 0,5) :
    // pas besoin de la relancer, elle continue.
    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshRing();
    }

    #endregion

    #region Arc (géométrie + texte)

    // Pinceaux de retombée quand FillBrush / TrackBrush sont null
    // (défaut neutre, RA5.1) : les mêmes que les défauts concrets de
    // ProgressBarCustom (cyan pour le remplissage, gris pour la piste).
    private static readonly Brush DefaultFillBrush = PinceauHelper.Gele(
        (Color)ColorConverter.ConvertFromString("#FF00D1FF"));
    private static readonly Brush DefaultTrackBrush = PinceauHelper.Gele(
        (Color)ColorConverter.ConvertFromString("#FF555555"));

    // Le converter de la librairie : "premier Brush non nul gagne".
    // Il est fait pour les MultiBinding XAML, mais ici la géométrie
    // est calculée en code (RefreshRing) : on l'appelle en code avec
    // (valeur, repli) — même règle, même résultat.
    private static readonly FirstNonNullBrushConverter FirstNonNullConverter = new();

    private static Brush ResolveBrush(Brush? value, Brush fallback)
    {
        object[] values = new object[2];
        values[0] = value!;
        values[1] = fallback;
        object result = FirstNonNullConverter.Convert(
            values, typeof(Brush), null!, CultureInfo.InvariantCulture);
        return result is Brush brush ? brush : fallback;
    }

    // Point sur le cercle pour un angle en degrés, sens horaire,
    // 0 = à droite, -90 = en haut. En WPF, Y grandit vers le bas :
    // x = cx + r * sin(a), y = cy - r * cos(a).
    private static Point PointOnCircle(double centreX, double centreY, double rayon, double angleDegres)
    {
        double angle = angleDegres * Math.PI / 180.0;
        return new Point(
            centreX + rayon * Math.Sin(angle),
            centreY - rayon * Math.Cos(angle));
    }

    // Calcule l'arc de remplissage + le texte du pourcentage.
    // Appelée par les callbacks Value / Minimum / Maximum /
    // FillBrush / TrackBrush / RingThickness / StartAngle /
    // ShowPercentage, par le SizeChanged et au OnApplyTemplate.
    private void RefreshRing()
    {
        if (_trackEllipse == null || _fillPath == null) return;

        // Couleurs effectives (retombée si null).
        _trackEllipse.Stroke = ResolveBrush(TrackBrush, DefaultTrackBrush);
        _fillPath.Stroke = ResolveBrush(FillBrush, DefaultFillBrush);

        // Ratio de progression entre 0 et 1. Maximum == Minimum (ou
        // Maximum < Minimum) : division par 0 impossible -> anneau
        // vide (RA7.4). NaN / Infini : anneau vide aussi (Math.Clamp
        // ne borne pas NaN — même piège que NumericUpDown en v31).
        // Indéterminé : arc fixe de 90° (ratio 0,25) — c'est la rotation
        // (RefreshSpin) qui donne l'impression de chargement, pas la valeur.
        double ratio;
        if (IsIndeterminate)
        {
            ratio = 0.25;
        }
        else if (!double.IsFinite(Value) || !double.IsFinite(Minimum) || !double.IsFinite(Maximum))
        {
            ratio = 0;
        }
        else
        {
            double range = Maximum - Minimum;
            ratio = range <= 0 ? 0 : (Value - Minimum) / range;
        }
        // Une valeur hors bornes (ex. : Value > Maximum) ne doit pas
        // faire déborder l'arc de la piste.
        ratio = Math.Max(0, Math.Min(1, ratio));

        // Géométrie : l'anneau s'adapte à la taille du contrôle (le
        // plus petit côté gagne, pour rester un cercle). Le rayon est
        // mesuré au CENTRE du trait : (taille - épaisseur) / 2.
        // V9 (v53) : la piste ELLE-MÊME est rendue carrée ici (plus
        // petit côté, centrée) — avant, l'Ellipse s'étirait sur toute
        // la grille : avec Width=240 et Height=120 (playground Néon,
        // qui force Width=240), la piste devenait une ellipse large
        // et le néon (posé sur la piste) dessinait un gros cercle
        // parasite autour. L'arc, lui, était déjà calculé en cercle.
        double epaisseur = double.IsFinite(RingThickness) ? Math.Max(0, RingThickness) : 0;
        double taille = Math.Min(ActualWidth, ActualHeight);
        if (double.IsFinite(taille) && taille > 0)
        {
            _trackEllipse.Width = taille;
            _trackEllipse.Height = taille;
        }
        double rayon = (taille - epaisseur) / 2;

        if (ratio <= 0 || rayon <= 0 || !double.IsFinite(rayon))
        {
            // Anneau vide (ou contrôle trop petit / pas encore mesuré) :
            // pas d'arc du tout, juste la piste.
            _fillPath.Data = null;
        }
        else if (ratio >= 1)
        {
            // Anneau plein : un seul ArcSegment dont départ = arrivée
            // ne dessine rien de fiable en WPF — on fait le cercle en
            // deux demi-arcs (180° + 180°).
            double centreX = ActualWidth / 2;
            double centreY = ActualHeight / 2;
            double depart = double.IsFinite(StartAngle) ? StartAngle : -90;
            Point pointDepart = PointOnCircle(centreX, centreY, rayon, depart);
            Point pointMilieu = PointOnCircle(centreX, centreY, rayon, depart + 180);
            PathFigure figure = new()
            {
                StartPoint = pointDepart,
                IsFilled = false
            };
            figure.Segments.Add(new ArcSegment(
                pointMilieu, new Size(rayon, rayon), 0, false,
                SweepDirection.Clockwise, true));
            figure.Segments.Add(new ArcSegment(
                pointDepart, new Size(rayon, rayon), 0, false,
                SweepDirection.Clockwise, true));
            PathGeometry geometrie = new();
            geometrie.Figures.Add(figure);
            _fillPath.Data = geometrie;
        }
        else
        {
            // Arc partiel : un seul segment, de StartAngle à
            // StartAngle + 360 * ratio (sens horaire).
            double centreX = ActualWidth / 2;
            double centreY = ActualHeight / 2;
            double depart = double.IsFinite(StartAngle) ? StartAngle : -90;
            Point pointDepart = PointOnCircle(centreX, centreY, rayon, depart);
            Point pointArrivee = PointOnCircle(centreX, centreY, rayon, depart + 360 * ratio);
            PathFigure figure = new()
            {
                StartPoint = pointDepart,
                IsFilled = false
            };
            figure.Segments.Add(new ArcSegment(
                pointArrivee, new Size(rayon, rayon), 0, ratio > 0.5,
                SweepDirection.Clockwise, true));
            PathGeometry geometrie = new();
            geometrie.Figures.Add(figure);
            _fillPath.Data = geometrie;
        }

        if (_percentageText != null)
        {
            // Arrondi à l'entier le plus proche ("42 %", pas "42,3 %").
            // Indéterminé : pas de % du tout (juste l'arc qui tourne).
            _percentageText.Text = ((int)Math.Round(ratio * 100)).ToString(CultureInfo.InvariantCulture) + " %";
            _percentageText.Visibility = (!IsIndeterminate && ShowPercentage)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    // Animation du mode indéterminé : fait tourner l'arc (un quart de
    // cercle) autour du centre, en boucle. Même pattern que
    // ButtonCustom.IsLoading (RefreshLoading) : une DoubleAnimation
    // lancée directement sur le RotateTransform (BeginAnimation).
    // La v33 utilisait un Storyboard : aucune animation visible,
    // donc on reprend le pattern du bouton, qui lui marche.
    // Appelée par le callback IsIndeterminate, par OnApplyTemplate
    // et par Loaded (reprise après déchargement, v56).
    // RenderTransformOrigin (0,5, 0,5) = centre du contrôle : pas
    // besoin de ActualWidth, ça marche même avant le layout et ça
    // survit aux redimensionnements sans relancer l'animation.
    // Arrêt propre (v56) : IsIndeterminate = faux ou déchargé
    // (StopSpin) — aucune horloge ne survit, pas de fuite.

    // Rechargé dans l'arbre visuel : la rotation repart si le mode
    // indéterminé est toujours actif (elle avait été arrêtée au
    // déchargement).
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RefreshSpin();
    }

    // Déchargé (retiré de la fenêtre, onglet fermé...) : on arrête
    // la rotation pour ne pas faire tourner une horloge pour rien.
    // IsIndeterminate reste vrai : au rechargement, elle repart.
    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopSpin();
    }

    private void RefreshSpin()
    {
        if (_fillPath == null) return;
        if (IsIndeterminate)
        {
            // La rotation est créée en code (pas dans le template, un
            // RotateTransform de template est gelé et ne peut pas être
            // animé — même raison que dans RefreshLoading du bouton).
            Media.RotateTransform rotate;
            if (_fillPath.RenderTransform is Media.RotateTransform r && !r.IsFrozen)
            {
                rotate = r;
            }
            else
            {
                rotate = new Media.RotateTransform();
                _fillPath.RenderTransform = rotate;
                _fillPath.RenderTransformOrigin = new Point(0.5, 0.5);
            }
            var anim = new Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(1))
            {
                RepeatBehavior = Media.Animation.RepeatBehavior.Forever
            };
            rotate.BeginAnimation(Media.RotateTransform.AngleProperty, anim);
        }
        else
        {
            StopSpin();
        }
    }

    // Arrête la rotation indéterminée et retire le transform :
    // l'arc redevient statique (il est de toute façon recalculé
    // par RefreshRing quand IsIndeterminate est faux, ou hors
    // arbre quand déchargé).
    private void StopSpin()
    {
        if (_fillPath == null) return;
        if (_fillPath.RenderTransform is Media.RotateTransform rotate && !rotate.IsFrozen)
            rotate.BeginAnimation(Media.RotateTransform.AngleProperty, null);
        _fillPath.RenderTransform = null;
    }

    #endregion
}

/// <summary>
/// Peer UIA de <see cref="CircularProgressBarCustom"/> (v59, durcissement) :
/// RangeValue en lecture seule, comme le ProgressBar de
/// base. IsReadOnly vaut toujours true et SetValue lève
/// InvalidOperationException (contrat UIA d'une plage en
/// lecture seule). SmallChange / LargeChange valent 0 :
/// une progression n'a pas de pas (même choix que le peer
/// du ProgressBar de base). En mode indéterminé, UIA n'a
/// pas de propriété dédiée : Value continue de rapporter
/// la valeur courante et le nom par défaut devient
/// « Indeterminate » (libellé technique simple, documenté
/// ici ; un AutomationProperties.Name posé par l'app a
/// toujours priorité). Hors indéterminé, le nom par défaut
/// est le pourcentage entier invariant (ex. « 42% »).
/// </summary>
public class CircularProgressBarCustomAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
{
    private readonly CircularProgressBarCustom _owner;

    /// <summary>Crée le peer UIA du contrôle.</summary>
    public CircularProgressBarCustomAutomationPeer(CircularProgressBarCustom owner) : base(owner)
    {
        _owner = owner;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(CircularProgressBarCustom);

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetHelpTextCore de base passe par
    // le ToolTip FrameworkElement et son GetPlainText
    // (Content.ToString d'un ContentControl). Repli gardé :
    // la valeur posée par AutomationProperties, lue
    // directement. (GetNameCore ci-dessus ne touche aucun
    // objet consommateur : nom posé ou valeur numérique.)
    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(_owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        string name = AutomationProperties.GetName(_owner);
        if (!string.IsNullOrEmpty(name)) return name;
        if (_owner.IsIndeterminate) return "Indeterminate";
        double plage = _owner.Maximum - _owner.Minimum;
        double pourcentage = plage > 0 ? (_owner.Value - _owner.Minimum) / plage * 100.0 : 0.0;
        return pourcentage.ToString("0", CultureInfo.InvariantCulture) + "%";
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.RangeValue)
            return this;
        return base.GetPattern(patternInterface);
    }

    // IRangeValueProvider (lecture seule)
    /// <summary>Borne minimale de la plage (RangeValue).</summary>
    public double Minimum => _owner.Minimum;
    /// <summary>Borne maximale de la plage (RangeValue).</summary>
    public double Maximum => _owner.Maximum;
    /// <summary>Valeur courante de la plage (RangeValue).</summary>
    public double Value => _owner.Value;
    /// <summary>Petit pas de la plage (RangeValue).</summary>
    public double SmallChange => 0.0;
    /// <summary>Grand pas de la plage (RangeValue).</summary>
    public double LargeChange => 0.0;
    /// <summary>Vrai si la valeur ne peut pas être réglée par UIA (RangeValue / Value).</summary>
    public bool IsReadOnly => true;

    /// <summary>Règle la valeur par UIA (bornée par la coercition du contrôle).</summary>
    public void SetValue(double value) =>
        throw new InvalidOperationException("CircularProgressBarCustom is read-only.");
}
