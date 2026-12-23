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
/// NOTE : l'anneau reste un cercle même si Width != Height
/// (la piste est rendue carrée sur le plus petit côté, centrée) —
/// sinon la piste s'étirait en ellipse et le néon suivait.
/// NOTE : le % suit le thème (PercentageForeground null =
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

    // Le template vit en XAML
    // (Model/CircularProgressBarCustom.xaml, fusionné par
    // Themes/Generic.xaml). DefaultStyleKey pointe sur
    // CircularProgressBarCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static CircularProgressBarCustom()
    {
        // Audit 2026-12-05 : pas d'interaction clavier (comme le
        // ProgressBar de base) — pas d'arrêt de tabulation invisible.
        FocusableProperty.OverrideMetadata(typeof(CircularProgressBarCustom),
            new FrameworkPropertyMetadata(false));
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CircularProgressBarCustom),
            new FrameworkPropertyMetadata(typeof(CircularProgressBarCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(CircularProgressBarCustom));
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
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.Journal,
                OnValueChanged,
                CoerceProgressValue));

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Animations v0.2.0 : signature d'état (muette éteinte).
        Animations.SurValeurInterne(d as FrameworkElement);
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
            // Audit 2026-12-05 : pendant une animation de Value,
            // ne pas persister (voir ProgressBarCustom).
            if (!control.ValeurAnimee)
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
            // Accessibilité (UIA, audit 2026-12-05) : borne
            // EFFECTIVE annoncée avant la re-coercition de
            // Value (précédent RangeBase) — le peer expose
            // les bornes effectives (NaN / inversion
            // assainis comme CoerceProgressValue), donc
            // l'événement porte ces mêmes valeurs, et le
            // nom par défaut (« % ») est annoncé une fois
            // avec les anciennes bornes.
            double ancienneValeur = control.Value;
            (double ancienLo, double ancienHi) = BornesEffectivesPour(
                e.Property == MinimumProperty ? (double)e.OldValue : control.Minimum,
                e.Property == MaximumProperty ? (double)e.OldValue : control.Maximum);
            (double nouveauLo, double nouveauHi) = control.BornesEffectivesUIA();
            control.LeverEvenementBorneUia(
                e.Property == MinimumProperty
                    ? RangeValuePatternIdentifiers.MinimumProperty
                    : RangeValuePatternIdentifiers.MaximumProperty,
                e.Property == MinimumProperty ? ancienLo : ancienHi,
                e.Property == MinimumProperty ? nouveauLo : nouveauHi);
            // Bornes changées : Value est re-coercée dans le nouvel
            // intervalle — CoerceValue lève OnValueChanged si la valeur
            // effective bouge.
            control._suspensionNomUia = true;
            try
            {
                control.CoerceValue(ValueProperty);
                // Re-coercition propagée : la base suit la valeur effective
                // re-bornée (VAL-24). Pendant une animation, la correction
                // différée s'en charge à la fin.
                if (!control.ValeurAnimee)
                    control.SetCurrentValue(ValueProperty, control.Value);
                else
                    control.PlanifierCorrectionValeur();
            }
            finally { control._suspensionNomUia = false; }
            control.RefreshRing();
            control.LeverChangementNomBornesUia(ancienneValeur, ancienLo, ancienHi, nouveauLo, nouveauHi);
        }
    }

    // Bornes effectives UIA : même
    // assainissement que CoerceProgressValue (Minimum
    // NaN -> 0, Maximum NaN -> Minimum, inversion
    // ramenée) — le peer RangeValue expose ces bornes,
    // jamais un NaN ni une inversion qui casseraient
    // l'invariant Minimum <= Value <= Maximum.
    internal (double Lo, double Hi) BornesEffectivesUIA() => BornesUiaFinies();

    private static (double Lo, double Hi) BornesEffectivesPour(double minimum, double maximum)
    {
        // VAL-05 (round 5) : une borne infinie « ouverte »
        // (Maximum=+Infini, Minimum=-Infini) ne borne pas de
        // son côté — l'ancien assainissement ramenait
        // Maximum=+Infini à Minimum et écrasait Value à 0.
        // NaN reste assaini (Minimum -> 0, Maximum -> lo) et
        // l'inversion est ramenée ; la Value effective reste
        // finie par CoerceProgressValue (pose non finie =
        // valeur précédente gardée).
        double lo = double.IsNaN(minimum) ? 0.0 : minimum;
        double hi = double.IsNaN(maximum) ? lo : maximum;
        if (hi < lo) hi = lo;
        return (lo, hi);
    }

    // Bornes UIA toujours finies : une borne infinie ouverte
    // est présentée au client RangeValue comme la valeur
    // courante du côté ouvert (invariant Lo <= Value <= Hi
    // préservé, jamais d'infini exposé).
    private (double Lo, double Hi) BornesUiaFinies()
    {
        (double lo, double hi) = BornesEffectivesPour(Minimum, Maximum);
        double v = Value;
        if (!Compat.EstFini(lo)) lo = Math.Min(0.0, v);
        if (!Compat.EstFini(hi)) hi = Math.Max(lo, v);
        return (lo, hi);
    }

    // Ratio 0..1 insensible au débordement : normalisation par
    // la plus grande magnitude ; plage nulle = anneau plein
    // (parité ProgressBar de base).
    internal static double RatioProgression(double valeur, double lo, double hi)
    {
        if (hi <= lo) return 1.0;
        double m = Math.Max(Math.Abs(lo), Math.Max(Math.Abs(hi), Math.Abs(valeur)));
        if (m <= 0 || !Compat.EstFini(m)) return 0.0;
        double ratio = (valeur / m - lo / m) / (hi / m - lo / m);
        if (!Compat.EstFini(ratio)) return 0.0;
        return Math.Max(0, Math.Min(1, ratio));
    }

    private bool ValeurAnimee =>
        DependencyPropertyHelper.GetValueSource(this, ValueProperty).IsAnimated;

    // Texte « % » du nom par défaut UIA : même ratio
    // que l'affichage (plage <= 0 -> 0 %, borné 0..100).
    internal static string TextePourcentageUIA(double valeur, double lo, double hi)
    {
        double pourcentage = RatioProgression(valeur, lo, hi) * 100.0;
        return Math.Round(pourcentage, MidpointRounding.AwayFromZero)
            .ToString("0", CultureInfo.InvariantCulture) + "%";
    }

    // Coercition de Value, façon RangeBase : bornée à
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
        (double lo, double hi) = BornesEffectivesPour(control.Minimum, control.Maximum);
        double v = (double)baseValue;
        double coerced = double.IsNaN(v) ? (Compat.EstFini(lo) ? lo : 0.0)
            : v < lo ? lo : v > hi ? hi : v;
        // Pose non finie contre borne ouverte (Value=+Infini,
        // Maximum=+Infini) : la valeur effective précédente
        // est gardée — jamais de Value infinie relisible.
        if (!Compat.EstFini(coerced))
        {
            double precedente = control.Value;
            coerced = Compat.EstFini(precedente) ? precedente
                : Compat.EstFini(lo) ? lo : 0.0;
        }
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
        Dispatcher.BeginInvoke(WPF.Threading.DispatcherPriority.DataBind, CorrigerValeur);
    }

    private void CorrigerValeur()
    {
        // Audit 2026-12-05 : pendant une animation de Value, la
        // réécriture figerait la valeur de contrôle au tick
        // animé ; réessai en Background jusqu'à la fin.
        if (ValeurAnimee)
        {
            Dispatcher.BeginInvoke(WPF.Threading.DispatcherPriority.Background, CorrigerValeur);
            return;
        }
        _correctionValeurPlanifiee = false;
        SetCurrentValue(ValueProperty, Value);
    }

    /// <summary>
    /// Couleur de la piste (l'anneau de fond, cercle complet).
    /// Défaut : gris #FF555555 visible (rapport Samuel
    /// 2026-12-16 : défaut null = anneau invisible par défaut,
    /// juste le %). Null posé par l'utilisateur = même gris
    /// de retombée dans RefreshRing.
    /// </summary>
    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(
            nameof(TrackBrush),
            typeof(Brush),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF555555")), OnBrushChanged, FreezableHelper.CoercerPour(() => TrackBrushProperty)));

    /// <summary>
    /// Couleur de l'arc de remplissage.
    /// Défaut : cyan #FF00D1FF visible (rapport Samuel
    /// 2026-12-16). Null posé par l'utilisateur = même cyan
    /// de retombée dans RefreshRing.
    /// </summary>
    public static readonly DependencyProperty FillBrushProperty =
        DependencyProperty.Register(
            nameof(FillBrush),
            typeof(Brush),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")), OnBrushChanged, FreezableHelper.CoercerPour(() => FillBrushProperty)));

    private static void OnBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control) control.RefreshRing();
    }

    // Audit 2026-12-05 : épaisseur toujours finie bornée —
    // le TemplateBinding pousse la valeur coercée à
    // StrokeThickness (avant : négatif rendu en valeur absolue
    // avec un rayon calculé pour 0, +Infini pathologique).
    private static object CoerceRingThickness(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return Compat.EstFini(v) ? Math.Min(1024, Math.Max(0, v)) : 8.0;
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
            new PropertyMetadata(8.0, OnRingGeometryChanged, CoerceRingThickness));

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
            // Accessibilité (UIA, audit 2026-12-05) :
            // invalider le peer comme le ProgressBar de
            // base — le motif RangeValue disparaît en
            // indéterminé et le nom par défaut change.
            if (FrameworkElementAutomationPeer.FromElement(control) is CircularProgressBarCustomAutomationPeer peer)
                peer.InvalidatePeer();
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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => PercentageForegroundProperty)));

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
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(CircularProgressBarCustom),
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
            typeof(CircularProgressBarCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control) control.RefreshNeon();
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CircularProgressBarCustom control)
        {
            control.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(control, e.OldValue as string, e.NewValue as string);
        }
    }

    #endregion

    #region Événement ValueChanged

    /// <summary>
    /// Se déclenche quand Value change (code ou Binding), avec
    /// l'ancienne et la nouvelle valeur — comme le ProgressBar
    /// de WPF (RangeBase.ValueChanged).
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
        // Animations v0.2.0 (vague 2) : branchement du moteur
        // partagé — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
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
        // V2 : Foreground suit le thème (blanc en sombre, noir en
        // clair) via la clé ThemeForeground — c'est lui que le %
        // reprend quand PercentageForeground est null. Même
        // mécanisme et même compromis RA5.4 que le CheckBoxCustom :
        // un attribut Foreground en XAML reprend le dessus, un
        // Setter de Style non ; sans ThemeManager, le Setter du
        // style implicite (noir) reprend.
        SetResourceReference(ForegroundProperty, ThemeManager.ForegroundKey);
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }
    /// <summary>Transfert inter-thread des DP héritées (FUZZ-01 itération 7b).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        FreezableHelper.TransfertHeriteSurChangement(this, e);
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

    // Lève l'événement de changement de valeur UIA (RangeValue).
    // Gardé par ListenerExists : sans client UIA, aucun coût et
    // aucun peer créé. Les événements UIA se lèvent même sous
    // SilentUpdate (ils décrivent l'état, pas l'interaction).
    // Suspension de l'événement Name pendant un changement de
    // bornes : le nom par défaut (« % ») est alors annoncé une
    // fois par OnRangeChanged, avec les anciennes bornes.
    private bool _suspensionNomUia;

    private void LeverEvenementValeurUia(double oldValue, double newValue)
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is CircularProgressBarCustomAutomationPeer peer)
        {
            UiaHelper.LeverProprieteConnecteeUia(peer, RangeValuePatternIdentifiers.ValueProperty, oldValue, newValue);
            if (!_suspensionNomUia)
            {
                (double lo, double hi) = BornesEffectivesUIA();
                peer.LeverChangementNomParDefautUia(oldValue, lo, hi, newValue, lo, hi);
            }
        }
    }

    private void LeverChangementNomBornesUia(double ancienneValeur, double ancienLo, double ancienHi, double nouveauLo, double nouveauHi)
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is CircularProgressBarCustomAutomationPeer peer)
            peer.LeverChangementNomParDefautUia(ancienneValeur, ancienLo, ancienHi, Value, nouveauLo, nouveauHi);
    }

    private void LeverEvenementBorneUia(AutomationProperty propriete, double oldValue, double newValue)
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is CircularProgressBarCustomAutomationPeer peer)
            UiaHelper.LeverProprieteConnecteeUia(peer, propriete, oldValue, newValue);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // Audit 2026-12-05 : arrêter l'horloge de l'ancien
        // template avant d'écraser les champs.
        StopSpin();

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
        IsVisibleChanged -= OnIsVisibleChanged;
        IsVisibleChanged += OnIsVisibleChanged;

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

    // Pastille badge, créée une seule fois (voir AttachBadge) et
    // ajoutée à la grille racine du template, au-dessus du reste
    // (en Z). Null tant que le template n'est pas appliqué
    // (RA6.4). Le rendu est factorisé dans BadgeHelper
    // (Common.cs) : ici, on ne fait que l'attacher et la
    // rafraîchir.
    private Controls.Border? _badge;

    // Attache la pastille (créée une seule fois) à la grille racine
    // du template. Si le template est réappliqué, on la détache de
    // l'ancienne grille puis on la rattache à la nouvelle.
    private void AttachBadge(Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        if (_badge.Parent == rootGrid) return;
        // Audit 2026-12-05 (CRASH) : VisualCollection.Add lève
        // ArgumentException si le visuel a déjà un parent — la
        // pastille garde l'ancienne grille comme parent après un
        // changement de template. Retrait explicite d'abord
        // (miroir ProgressBarCustom).
        if (_badge.Parent is Panel ancienParent)
            ancienParent.Children.Remove(_badge);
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

    // Rechargé dans l'arbre visuel : le spinner repart (il
    // avait été arrêté au déchargement, aucune horloge ne
    // survit hors arbre).
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RefreshSpin();
    }

    // Déchargé (retiré de la fenêtre, onglet fermé...) : on
    // arrête l'horloge Forever. IsIndeterminate reste vrai :
    // au rechargement, RefreshSpin la relance.
    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopSpin();
    }

    // Ancêtre Collapsed (onglet masqué) : pas d'horloge
    // invisible (parité ProgressBarCustom).
    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        RefreshSpin();
    }

    // Animation du mode indéterminé : l'arc d'un quart de
    // tour (ratio 0,25 dans RefreshRing) tourne en boucle
    // (1 s, linéaire). Même pattern que
    // ButtonCustom.RefreshLoading : DoubleAnimation lancée
    // directement sur un RotateTransform créé en code (un
    // Freezable de template est gelé et ne peut pas être
    // animé), RenderTransformOrigin au centre. Appelée par
    // le callback IsIndeterminate, OnApplyTemplate, Loaded
    // et IsVisibleChanged ; arrêt propre par StopSpin —
    // aucune horloge ne survit à la sortie du mode, au
    // déchargement ou au masquage.
    private bool _spinActif;
    // Transform effectivement animé : StopSpin arrête l'horloge
    // sur CELUI-CI, pas sur le RenderTransform courant — si le
    // consommateur remplace le RenderTransform pendant le spin,
    // l'ancienne horloge Forever restait orpheline (elle retient
    // son transform pour toujours).
    private RotateTransform? _spinRotate;
    // Transform consommateur remplacé par le nôtre (gelé ou
    // non-rotation) : restauré à l'arrêt au lieu d'être
    // perdu (avant : RenderTransform = null écrasait un
    // RotateTransform gelé de template et son angle de base).
    private Transform? _spinTransformRemplace;
    private bool _spinTransformRemplacePose;
    private Point _spinOrigineRemplacee;

    private void RefreshSpin()
    {
        if (_fillPath == null) return;
        if (!IsIndeterminate || !IsVisible || !IsLoaded)
        {
            StopSpin();
            return;
        }
        if (_spinActif && ReferenceEquals(_fillPath.RenderTransform, _spinRotate)) return;
        // Transform échangé pendant le spin : arrêter
        // l'ancienne horloge avant d'en lancer une autre.
        if (_spinActif) StopSpin();

        RotateTransform rotate;
        if (_fillPath.RenderTransform is RotateTransform existante && !existante.IsFrozen)
        {
            rotate = existante;
            _spinTransformRemplace = null;
            _spinTransformRemplacePose = false;
        }
        else
        {
            _spinTransformRemplace = _fillPath.RenderTransform;
            _spinTransformRemplacePose = true;
            _spinOrigineRemplacee = _fillPath.RenderTransformOrigin;
            rotate = new RotateTransform();
            _fillPath.RenderTransform = rotate;
            _fillPath.RenderTransformOrigin = new Point(0.5, 0.5);
        }
        var anim = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1))
        {
            RepeatBehavior = RepeatBehavior.Forever
        };
        // Aucun plafond de cadence : DesiredFrameRate est une
        // limite, pas un plancher — à 60 ips, un écran plus
        // rapide voyait ce spinner seul bridé (judder quand
        // 60 ne divise pas le rafraîchissement, rapport
        // v0.1.89 « un peu laggy »). Même pleine cadence que
        // ButtonCustom IsLoading et ProgressBarCustom.
        rotate.BeginAnimation(RotateTransform.AngleProperty, anim);
        _spinRotate = rotate;
        _spinActif = true;
    }

    // Arrête le spinner (arrêt propre, round 5 TPL-04) :
    // l'horloge est retirée et le transform créé en code est
    // retiré aussi — même arrêt que
    // ProgressBarCustom.StopIndeterminateAnimation (RA5.8).
    // Avant, le RotateTransform résiduel (angle retombé à 0)
    // restait posé : visuellement arrêté, mais pas un arrêt
    // propre (et TPL-04 le constatait). Un transform posé par
    // un template consommateur n'est pas retiré : son angle
    // retombe à sa valeur de base. L'arc déterminé repart de
    // StartAngle (RefreshRing).
    private void StopSpin()
    {
        _spinActif = false;
        // Horloge arrêtée sur le transform animé suivi, même
        // si le RenderTransform courant a été échangé depuis.
        if (_spinRotate != null && !_spinRotate.IsFrozen)
            _spinRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        if (_fillPath != null && ReferenceEquals(_fillPath.RenderTransform, _spinRotate))
        {
            if (_spinTransformRemplacePose)
            {
                // Restaurer le transform consommateur remplacé
                // (Identity par défaut = aucun transform posé :
                // on repose null, l'arrêt propre de TPL-04).
                _fillPath.RenderTransform =
                    _spinTransformRemplace != null
                    && !ReferenceEquals(_spinTransformRemplace, Transform.Identity)
                        ? _spinTransformRemplace
                        : null;
                _fillPath.RenderTransformOrigin = _spinOrigineRemplacee;
            }
            // Sinon : transform consommateur réutilisé —
            // l'horloge retirée, son angle de base demeure.
        }
        _spinRotate = null;
        _spinTransformRemplace = null;
        _spinTransformRemplacePose = false;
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

    // Audit 2026-12-05 : résolution directe (premier non nul)
    // sans allocation de tableau ni appel convertisseur à
    // chaque tick — même règle que FirstNonNullBrushConverter.
    private static Brush ResolveBrush(Brush? value, Brush fallback) => value ?? fallback;

    // Point sur le cercle pour un angle en degrés, sens horaire,
    // 0 = à droite, -90 = en haut. En WPF, Y grandit vers le bas :
    // x = cx + r * cos(a), y = cy + r * sin(a).
    private static Point PointOnCircle(double centreX, double centreY, double rayon, double angleDegres)
    {
        double angle = angleDegres * Math.PI / 180.0;
        return new Point(
            // Convention StartAngle : -90 = en haut,
            // 0 = à droite, 90 = en bas (sens horaire).
            // L'ancienne formule (Sin/-Cos) décalait tout
            // l'arc de -90 degrés : départ à gauche au
            // défaut au lieu d'en haut (revérifié
            // 2026-12-18, TPL-04 points exacts).
            centreX + rayon * Math.Cos(angle),
            centreY + rayon * Math.Sin(angle));
    }

    // Calcule l'arc de remplissage + le texte du pourcentage.
    // Appelée par les callbacks Value / Minimum / Maximum /
    // FillBrush / TrackBrush / RingThickness / StartAngle /
    // ShowPercentage, par le SizeChanged et au OnApplyTemplate.
    // Géométrie réutilisée : une seule PathGeometry/PathFigure
    // mutée par tick au lieu d'allocations
    // PathFigure+ArcSegment+PathGeometry à chaque RefreshRing.
    private PathGeometry? _geometrieArc;
    private PathFigure? _figureArc;
    private ArcSegment? _segmentArc1;
    private ArcSegment? _segmentArc2;
    private double _centreAnneauX;
    private double _centreAnneauY;
    private int _dernierPourcentage = -1;
    private Brush? _pinceauPisteCache;
    private Brush? _pinceauArcCache;
    private Brush? _sourcePisteCache;
    private Brush? _sourceArcCache;

    // Angle de départ normalisé dans [0,360) : StartAngle=1e308
    // donnait angle*π/180=+Infini puis des points NaN malgré la
    // garde IsFinite.
    private static double AngleNormalise(double angle)
    {
        if (!Compat.EstFini(angle)) return -90;
        double normalise = angle % 360.0;
        return normalise < 0 ? normalise + 360.0 : normalise;
    }

    private void RefreshRing()
    {
        // Audit 2026-12-05 : gardes par partie — un template
        // minimal arc+texte sans piste dessine quand même.
        if (_trackEllipse == null && _fillPath == null && _percentageText == null) return;

        if (_trackEllipse != null)
        {
            if (!ReferenceEquals(_sourcePisteCache, TrackBrush))
            {
                _sourcePisteCache = TrackBrush;
                _pinceauPisteCache = ResolveBrush(TrackBrush, DefaultTrackBrush);
            }
            if (!ReferenceEquals(_trackEllipse.Stroke, _pinceauPisteCache))
                _trackEllipse.Stroke = _pinceauPisteCache;
        }
        if (_fillPath != null)
        {
            if (!ReferenceEquals(_sourceArcCache, FillBrush))
            {
                _sourceArcCache = FillBrush;
                _pinceauArcCache = ResolveBrush(FillBrush, DefaultFillBrush);
            }
            if (!ReferenceEquals(_fillPath.Stroke, _pinceauArcCache))
                _fillPath.Stroke = _pinceauArcCache;
        }

        double ratio;
        if (IsIndeterminate)
        {
            ratio = 0.25;
        }
        else
        {
            (double lo, double hi) = BornesEffectivesPour(Minimum, Maximum);
            ratio = RatioProgression(Value, lo, hi);
        }

        double epaisseur = RingThickness; // coercée finie [0,1024]
        double taille = Math.Min(ActualWidth, ActualHeight);
        // Rapport v0.1.87, revérifié 2026-12-18 (Samuel :
        // pas aligné dans les deux dernières mises à jour) :
        // cercle bleu (arc) et cercle vide (piste)
        // EXACTEMENT de la même taille et superposés, centres
        // identiques, y compris tailles impaires/non carrées
        // (arrondi de layout désactivé dans le template,
        // sinon ellipse décalée d'un demi-pixel).
        // Piège WPF : Width/Height d'une Ellipse INCLUENT le
        // trait (ArrangeOverride construit la géométrie dans
        // Width - StrokeThickness, centrée), alors que le
        // Path de l'arc dessine son trait centré sur les
        // points de sa géométrie, moitié dehors. Poser le
        // même « diamètre » des deux côtés donnait donc un
        // arc plus grand que la piste de toute l'épaisseur
        // (8 px au défaut). On raisonne en diamètre
        // EXTÉRIEUR commun : piste Width = diamètre
        // extérieur, arc rayon = (diamètre extérieur -
        // épaisseur) / 2.
        // Affleurement (v0.2.8, rapport v0.2.7 Samuel :
        // « il manque 1 px de tous les bords ») : l'ancien
        // diametre etait rentre de 1 px de chaque cote
        // (taille - 2), l'anneau entier flottait donc a
        // 1 px des bords du controle. Le diametre exterieur
        // vaut maintenant la taille, calee sur le pixel
        // physique (plancher : jamais de debordement, les
        // marges restantes sont egales des deux cotes par
        // construction, centre commun piste/arc inchange).
        // Ex. 120 px, epaisseur 8, DPI 1 : exterieur 120,
        // centre de trait 112, interieur 104 des deux
        // cotes, meme centre, bord exterieur affleurant.
        double echelleDpi = 1;
        try
        {
            double dpi = System.Windows.Media.VisualTreeHelper
                .GetDpi(this).DpiScaleX;
            if (Compat.EstFini(dpi) && dpi > 0) echelleDpi = dpi;
        }
        catch { /* DPI illisible : pixel logique */ }
        double diametreExterieur = Math.Max(0,
            Math.Floor(Math.Max(0, taille) * echelleDpi) / echelleDpi);
        double diametreCentreTrait = Math.Max(0, diametreExterieur - epaisseur);
        if (_trackEllipse != null && Compat.EstFini(taille) && taille > 0)
        {
            _trackEllipse.Width = diametreExterieur;
            _trackEllipse.Height = diametreExterieur;
            _trackEllipse.StrokeThickness = epaisseur;
        }
        if (_fillPath != null && Compat.EstFini(ActualWidth) && Compat.EstFini(ActualHeight)
            && ActualWidth > 0 && ActualHeight > 0)
        {
            // Taille pleine explicite : l'origine de rotation
            // (0.5, 0.5) est le centre du contrôle, donc le
            // centre de l'anneau — rotation IsIndeterminate
            // sans orbite/saccade.
            _fillPath.Width = ActualWidth;
            _fillPath.Height = ActualHeight;
            _fillPath.StrokeThickness = epaisseur;
        }
        double rayon = diametreCentreTrait / 2;
        _centreAnneauX = ActualWidth / 2;
        _centreAnneauY = ActualHeight / 2;

        if (_fillPath != null)
        {
            if (ratio <= 0 || rayon <= 0 || !Compat.EstFini(rayon)
                || !Compat.EstFini(_centreAnneauX) || !Compat.EstFini(_centreAnneauY))
            {
                _fillPath.Data = null;
            }
            else
            {
                double depart = AngleNormalise(StartAngle);
                Point pointDepart = PointOnCircle(_centreAnneauX, _centreAnneauY, rayon, depart);
                // Garde finale : aucun point non fini ne part dans la
                // géométrie (une mesure NaN lève dans le layout).
                if (!Compat.EstFini(pointDepart.X) || !Compat.EstFini(pointDepart.Y))
                {
                    _fillPath.Data = null;
                }
                else
                {
                    if (_geometrieArc == null)
                    {
                        _segmentArc1 = new ArcSegment { SweepDirection = SweepDirection.Clockwise, IsStroked = true };
                        _segmentArc2 = new ArcSegment { SweepDirection = SweepDirection.Clockwise, IsStroked = true };
                        _figureArc = new PathFigure { IsFilled = false };
                        _figureArc.Segments.Add(_segmentArc1);
                        _figureArc.Segments.Add(_segmentArc2);
                        _geometrieArc = new PathGeometry();
                        _geometrieArc.Figures.Add(_figureArc);
                    }
                    _figureArc!.StartPoint = pointDepart;
                    var tailleArc = new Size(rayon, rayon);
                    if (ratio >= 1)
                    {
                        // Cercle plein en deux demi-arcs.
                        Point pointMilieu = PointOnCircle(_centreAnneauX, _centreAnneauY, rayon, depart + 180);
                        _segmentArc1!.Point = pointMilieu;
                        _segmentArc1.Size = tailleArc;
                        _segmentArc1.IsLargeArc = false;
                        _segmentArc2!.Point = pointDepart;
                        _segmentArc2.Size = tailleArc;
                        _segmentArc2.IsLargeArc = false;
                        if (_figureArc.Segments.Count < 2) _figureArc.Segments.Add(_segmentArc2);
                    }
                    else
                    {
                        Point pointArrivee = PointOnCircle(_centreAnneauX, _centreAnneauY, rayon, depart + 360 * ratio);
                        if (!Compat.EstFini(pointArrivee.X) || !Compat.EstFini(pointArrivee.Y))
                        {
                            _fillPath.Data = null;
                            goto TextePourcentage;
                        }
                        _segmentArc1!.Point = pointArrivee;
                        _segmentArc1.Size = tailleArc;
                        _segmentArc1.IsLargeArc = ratio > 0.5;
                        if (_figureArc.Segments.Count > 1) _figureArc.Segments.RemoveAt(1);
                    }
                    if (!ReferenceEquals(_fillPath.Data, _geometrieArc))
                        _fillPath.Data = _geometrieArc;
                }
            }
        }

    TextePourcentage:
        if (_percentageText != null)
        {
            int pourcentage = (int)Math.Round(ratio * 100, MidpointRounding.AwayFromZero);
            if (pourcentage != _dernierPourcentage)
            {
                _dernierPourcentage = pourcentage;
                _percentageText.Text = pourcentage.ToString(CultureInfo.InvariantCulture) + " %";
            }
            _percentageText.Visibility = (!IsIndeterminate && ShowPercentage)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    #endregion
}

/// <summary>
/// Peer UIA de <see cref="CircularProgressBarCustom"/> :
/// RangeValue en lecture seule, comme le ProgressBar de
/// base. IsReadOnly vaut toujours true et SetValue lève
/// InvalidOperationException (contrat UIA d'une plage en
/// lecture seule). SmallChange / LargeChange valent
/// NaN : une progression n'a pas de pas (comme le peer
/// du ProgressBar de base — l'ancien 0 prétendait un
/// pas nul réglable, audit 2026-12-05). Minimum /
/// Maximum exposés sont les bornes effectives (même
/// assainissement que la coercition de Value : jamais
/// de NaN ni d'inversion par UIA). En mode
/// indéterminé, le motif RangeValue n'est pas offert
/// (comme le peer de base : une progression
/// indéterminée n'a pas de valeur à rapporter) et le
/// nom par défaut devient « Indeterminate » (libellé
/// technique simple, documenté ici ; un
/// AutomationProperties.Name posé par l'app a toujours
/// priorité). Hors indéterminé, le nom par défaut est
/// le pourcentage entier invariant (ex. « 42% »).
/// </summary>
public class CircularProgressBarCustomAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
{
    private readonly CircularProgressBarCustom _owner;

    /// <summary>Crée le peer UIA du contrôle.</summary>
    public CircularProgressBarCustomAutomationPeer(CircularProgressBarCustom owner) : base(owner)
    {
        _owner = owner;
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA — un handler qui lève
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
        try { texte = (Owner as CircularProgressBarCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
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
        // Chaîne de nom de la base : Name, puis étiquette LabeledBy
        // gardée, puis repli pourcentage / « Indeterminate ».
        string name = AutomationProperties.GetName(_owner);
        if (!string.IsNullOrEmpty(name)) return name;
        string etiquette = NomEtiquette();
        if (!string.IsNullOrEmpty(etiquette)) return etiquette;
        // Nom indéterminé localisé : « Indeterminate » anglais codé
        // en dur partait tel quel chez un lecteur francophone.
        if (_owner.IsIndeterminate)
            return StringTable.Get("Progress_Indeterminate", "Indeterminate", null, _owner.Language.IetfLanguageTag);
        (double lo, double hi) = _owner.BornesEffectivesUIA();
        return CircularProgressBarCustom.TextePourcentageUIA(_owner.Value, lo, hi);
    }

    private string NomEtiquette()
    {
        try { return GetLabeledByCore()?.GetName() ?? string.Empty; }
        catch { return string.Empty; }
    }

    private bool NomParDefautActif()
        => string.IsNullOrEmpty(AutomationProperties.GetName(_owner))
           && string.IsNullOrEmpty(NomEtiquette());

    internal void LeverChangementNomParDefautUia(double ancienneValeur, double ancienLo, double ancienHi, double nouvelleValeur, double nouveauLo, double nouveauHi)
    {
        if (_owner.IsIndeterminate || !NomParDefautActif()) return;
        string ancienNom = CircularProgressBarCustom.TextePourcentageUIA(ancienneValeur, ancienLo, ancienHi);
        string nouveauNom = CircularProgressBarCustom.TextePourcentageUIA(nouvelleValeur, nouveauLo, nouveauHi);
        if (ancienNom == nouveauNom) return;
        UiaHelper.LeverProprieteConnecteeUia(this, AutomationElementIdentifiers.NameProperty, ancienNom, nouveauNom);
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
        // Feuille UIA : sans cette surcharge, la marche visuelle de
        // la base expose les Border et le TextBlock du pourcentage
        // comme éléments Custom/Texte en double du nom.
        => new List<AutomationPeer>();

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        // Indéterminé : pas de motif RangeValue (peer du
        // ProgressBar de base, audit 2026-12-05) — une
        // valeur périmée rapportée comme progression
        // réelle trompe les clients ; le contrôle
        // invalide le peer au basculement pour que les
        // clients relisent les motifs.
        if (patternInterface == PatternInterface.RangeValue && !_owner.IsIndeterminate)
            return this;
        return base.GetPattern(patternInterface);
    }

    // IRangeValueProvider (lecture seule)
    /// <summary>Borne minimale effective de la plage (RangeValue).</summary>
    public double Minimum => _owner.BornesEffectivesUIA().Lo;
    /// <summary>Borne maximale effective de la plage (RangeValue).</summary>
    public double Maximum => _owner.BornesEffectivesUIA().Hi;
    /// <summary>Valeur courante de la plage (RangeValue).</summary>
    public double Value => _owner.Value;
    /// <summary>Petit pas de la plage (RangeValue) : NaN, lecture seule.</summary>
    public double SmallChange => double.NaN;
    /// <summary>Grand pas de la plage (RangeValue) : NaN, lecture seule.</summary>
    public double LargeChange => double.NaN;
    /// <summary>Vrai si la valeur ne peut pas être réglée par UIA (RangeValue / Value).</summary>
    public bool IsReadOnly => true;

    /// <summary>Règle la valeur par UIA (bornée par la coercition du contrôle).</summary>
    public void SetValue(double value) =>
        throw new InvalidOperationException("CircularProgressBarCustom is read-only.");
}
