// CustomObjectWPF — ProgressBarCustom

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
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Barre de progression custom : une piste + un remplissage + un
/// pourcentage optionnel centré. Tout est fait en code (pas de
/// ProgressBar WPF dessous : on contrôle le style à 100 %).
///
/// Utilisation de base (XAML) :
///   &lt;custom:ProgressBarCustom Value="42" Maximum="100"
///                            ShowPercentage="True" />
///   — Value : la progression (0 par défaut, entre Minimum et Maximum).
///   — Maximum : la valeur qui correspond à une barre pleine (100 par
///     défaut). Ex. : pour un téléchargement, Maximum = taille totale
///     en octets, Value = octets déjà reçus.
///   — ShowPercentage : True pour afficher "42 %" centré sur la barre
///     (faux par défaut : juste la barre, sans texte).
/// — IsIndeterminate : True = mode indéterminé : un
///     bloc animé glisse en boucle, sans %, Value ignorée — pour les
///     attentes dont on ne connaît pas la durée (comme le
///     CircularProgressBarCustom).
/// En code : maBarre.Value = 75; — le remplissage suit tout seul.
/// Le remplissage est recalculé à chaque changement de Value /
/// Minimum / Maximum et à chaque redimensionnement (SizeChanged).
/// </summary>
/// <summary>
/// Barre de progression horizontale (piste, remplissage,
/// pourcentage, mode indéterminé animé). La largeur du
/// remplissage et l'animation indéterminée sont calculées en
/// code (RefreshFill / RefreshIndeterminateAnimation) : elles
/// dépendent de ActualWidth, connu seulement après le layout.
/// Template en XAML (Model/ProgressBarCustom.xaml, fusionné
/// par Themes/Generic.xaml, v59) : les parties nommées
/// PART_... sont le contrat du template (voir [TemplatePart]
/// ci-dessous).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_TrackBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_FillBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_IndeterminateClip", Type = typeof(Border))]
[TemplatePart(Name = "PART_IndeterminateBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_FrameBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_PercentageText", Type = typeof(TextBlock))]
public class ProgressBarCustom : Control
{

    // Le template vit en XAML (Model/ProgressBarCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur ProgressBarCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static ProgressBarCustom()
    {
        // Audit 2026-12-05 : pas d'interaction clavier (comme le
        // ProgressBar de base) — sans cela, chaque barre est un
        // arrêt de tabulation invisible.
        FocusableProperty.OverrideMetadata(typeof(ProgressBarCustom),
            new FrameworkPropertyMetadata(false));
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ProgressBarCustom),
            new FrameworkPropertyMetadata(typeof(ProgressBarCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(ProgressBarCustom));
    }
    #region Dependency Properties

    /// <summary>
    /// Valeur courante (la progression). Entre Minimum et Maximum :
    /// 0 = barre vide, Maximum = barre pleine. Le remplissage suit
    /// tout seul quand elle change (callback -> RefreshFill). Une
    /// valeur hors bornes est coercée entre Minimum et Maximum
    /// (v57, W3, façon RangeBase) : Value relue vaut toujours
    /// une valeur dans l'intervalle — NaN donne Minimum, +∞
    /// donne Maximum, −∞ donne Minimum. La coercition préserve
    /// les Bindings TwoWay (la source reçoit la valeur coercée,
    /// comme avec RangeBase). Bindable dans les deux sens
    /// (TwoWay par défaut, comme RangeBase.Value du ProgressBar WPF
    /// et comme CircularProgressBarCustom — v56 : la classe de base
    /// est Control, pas RangeBase, le TwoWay n'était donc pas natif).
    /// </summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(double),
            typeof(ProgressBarCustom),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.Journal,
                OnValueChanged,
                CoerceProgressValue));

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Animations v0.2.0 : signature d'état (muette éteinte).
        Animations.SurValeurInterne(d as FrameworkElement);
        if (d is ProgressBarCustom control)
        {
            // Persistance de la valeur effective (VAL-24) : la
            // coercition seule laisse la valeur de base hors
            // bornes (150) — un Binding TwoWay la repoussait
            // telle quelle au modèle, et un Maximum remonté la
            // ressuscitait. Réécrire la base à la valeur
            // effective fait remonter la valeur bornée au modèle
            // (SetCurrentValue à effective inchangée ne relance
            // pas ce callback).
            // Audit 2026-12-05 : pendant une animation de Value
            // (DoubleAnimation consommateur), ne pas persister :
            // SetCurrentValue figerait la valeur de contrôle au
            // dernier tick animé et le retrait de l'animation
            // laisserait la barre désynchronisée de la source.
            // La persistance reprend au retour d'animation
            // (OnValueChanged part alors avec la valeur finale).
            if (!control.ValeurAnimee)
                control.SetCurrentValue(ValueProperty, (double)e.NewValue);
            control.RefreshFill();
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
            typeof(ProgressBarCustom),
            new PropertyMetadata(0.0, OnRangeChanged));

    /// <summary>
    /// Valeur maximale : la valeur qui correspond à une barre pleine.
    /// Défaut : 100.
    /// </summary>
    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            nameof(Maximum),
            typeof(double),
            typeof(ProgressBarCustom),
            new PropertyMetadata(100.0, OnRangeChanged));

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control)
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
            control.RefreshFill();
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

    // Ratio de progression 0..1 insensible au débordement :
    // Minimum=-1e308, Maximum=1e308 donnait range=+Infini puis
    // NaN (texte « -2147483648 % »). Normalisation par la plus
    // grande magnitude. Plage nulle (Maximum == Minimum) : barre
    // pleine, parité ProgressBar de base (percent = 1.0).
    internal static double RatioProgression(double valeur, double lo, double hi)
    {
        if (hi <= lo) return 1.0;
        double m = Math.Max(Math.Abs(lo), Math.Max(Math.Abs(hi), Math.Abs(valeur)));
        if (m <= 0 || !Compat.EstFini(m)) return 0.0;
        double ratio = (valeur / m - lo / m) / (hi / m - lo / m);
        if (!Compat.EstFini(ratio)) return 0.0;
        return Math.Max(0, Math.Min(1, ratio));
    }

    // Vrai si Value est portée par une animation : la
    // persistance VAL-24 doit alors attendre la fin de
    // l'animation.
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
    // −∞ -> Minimum. Avant, l'affichage bornait mais Value
    // relue restait NaN / infinie / 150. Une borne NaN est
    // traitée comme 0 (Minimum) ou comme Minimum (Maximum), et
    // Maximum < Minimum est ramené à Minimum pour la coercition
    // (les propriétés Minimum / Maximum elles-mêmes ne sont pas
    // réécrites). CoerceValueCallback : les Bindings TwoWay
    // survivent (jamais de SetValue dans un callback). Le mode
    // indéterminé anime le bloc glissant, pas Value : la
    // coercition ne le touche pas.
    private static object CoerceProgressValue(DependencyObject d, object baseValue)
    {
        var control = (ProgressBarCustom)d;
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
        // animé ; on réessaie en Background jusqu'à la fin de
        // l'animation (le retour d'animation lève OnValueChanged,
        // qui persiste alors proprement ; ce réessai couvre le
        // cas où la valeur effective ne bouge pas au retour).
        if (ValeurAnimee)
        {
            Dispatcher.BeginInvoke(WPF.Threading.DispatcherPriority.Background, CorrigerValeur);
            return;
        }
        _correctionValeurPlanifiee = false;
        SetCurrentValue(ValueProperty, Value);
    }

    /// <summary>
    /// Couleur de la piste (le fond de la barre).
    /// Défaut : gris #FF555555.
    /// </summary>
    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(
            nameof(TrackBrush),
            typeof(Brush),
            typeof(ProgressBarCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF555555")), null, FreezableHelper.CoercerPour(() => TrackBrushProperty)));

    /// <summary>
    /// Couleur du remplissage. Défaut : cyan #FF00D1FF.
    /// </summary>
    public static readonly DependencyProperty FillBrushProperty =
        DependencyProperty.Register(
            nameof(FillBrush),
            typeof(Brush),
            typeof(ProgressBarCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), null, FreezableHelper.CoercerPour(() => FillBrushProperty)));

    /// <summary>
    /// Coins arrondis de la piste et du remplissage (les deux ont les
    /// mêmes coins, sinon le remplissage dépasserait de la piste).
    /// 0 = rectangle aux coins vifs, petite valeur = coins légèrement
    /// arrondis (défaut : 6), grande valeur = pilule (1000).
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ProgressBarCustom),
            new PropertyMetadata(new CornerRadius(6), OnGeometrieChanged, CoerceCornerRadius));
    // Coercition des coins (re-vérification cycle de
    // vie/hostiles 2026-12-06, harmonisation RA5.8 avec les
    // contrôles déjà coercés) : rayons NaN/infinis/négatifs
    // assainis par BornesSecurite.CoinsSurs.
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        return baseValue is CornerRadius coins ? BornesSecurite.CoinsSurs(coins) : baseValue;
    }


    /// <summary>
    /// Affiche le pourcentage centré sur la barre (ex. « 50 % »). : "42 %").
    /// Faux par défaut (juste la barre, sans texte).
    /// </summary>
    public static readonly DependencyProperty ShowPercentageProperty =
        DependencyProperty.Register(
            nameof(ShowPercentage),
            typeof(bool),
            typeof(ProgressBarCustom),
            new PropertyMetadata(false, OnShowPercentageChanged));

    // Audit 2026-12-05 : BarHeight/CornerRadius changent la
    // géométrie du clip indéterminé sans changer la taille du
    // contrôle (hauteur fixée par le parent) — sans ce callback,
    // le clip gardait l'ancienne géométrie.
    private static void OnGeometrieChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control) control.RefreshFill();
    }

    private static void OnShowPercentageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control) control.RefreshFill();
    }

    /// <summary>
    /// Vrai = mode indéterminé : un bloc animé glisse
    /// en boucle le long de la piste (comme un gif de chargement),
    /// sans %. La Value est ignorée visuellement. Défaut : faux.
    /// Même nom et même comportement que
    /// CircularProgressBarCustom.IsIndeterminate (RA5.8) et que le
    /// ProgressBar de WPF.
    /// </summary>
    public static readonly DependencyProperty IsIndeterminateProperty =
        DependencyProperty.Register(
            nameof(IsIndeterminate),
            typeof(bool),
            typeof(ProgressBarCustom),
            new PropertyMetadata(false, OnIsIndeterminateChanged));

    private static void OnIsIndeterminateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control)
        {
            // Accessibilité (UIA, audit 2026-12-05) :
            // invalider le peer comme le ProgressBar de
            // base (ProgressBar.OnIsIndeterminateChanged) —
            // le motif RangeValue disparaît en indéterminé
            // et le nom par défaut change ; sans
            // invalidation, les clients gardent l'ancien
            // motif et l'ancien pourcentage.
            if (FrameworkElementAutomationPeer.FromElement(control) is ProgressBarCustomAutomationPeer peer)
                peer.InvalidatePeer();
            control.RefreshFill();
            control.RefreshIndeterminateAnimation();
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
            typeof(ProgressBarCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => PercentageForegroundProperty)));

    /// <summary>
    /// Hauteur (en px) de la barre. Défaut : 18.
    /// </summary>
    public static readonly DependencyProperty BarHeightProperty =
        DependencyProperty.Register(
            nameof(BarHeight),
            typeof(double),
            typeof(ProgressBarCustom),
            new PropertyMetadata(18.0, OnGeometrieChanged, CoerceBarHeight));

    /// <summary>
    /// Texte du badge (pastille en surimpression sur un coin de la
    /// barre, ex. : "3", "Nouveau"). null par défaut = pas de badge.
    /// Chaîne vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(ProgressBarCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Coin où se pose le badge. Défaut : TopRight (en haut à droite,
    /// le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ProgressBarCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>
    /// Fond du badge. Défaut : null = rouge vif #FFE53935 (le look
    /// attendu d'un badge de notification, lisible sur fond clair
    /// comme sur fond sombre).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ProgressBarCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte du badge. Défaut : null = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ProgressBarCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ProgressBarCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ProgressBarCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;


    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control)
        {
            control.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(control, e.OldValue as string, e.NewValue as string);
        }
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ProgressBarCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ProgressBarCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ProgressBarCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control) control.RefreshNeon();
    }

    #endregion

    #region Événement ValueChanged

    /// <summary>
    /// Se déclenche quand Value change (code ou Binding), avec
    /// l'ancienne et la nouvelle valeur — comme le ProgressBar
    /// de WPF (RangeBase.ValueChanged).
    /// En XAML : ValueChanged="MaBarre_ValueChanged".
    /// En code : maBarre.ValueChanged += (s, e) => { double n = e.NewValue; };
    /// </summary>
    public static readonly RoutedEvent ValueChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ValueChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<double>),
            typeof(ProgressBarCustom));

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

    /// <summary>Valeur maximale : la valeur qui correspond à une barre pleine.</summary>
    [Category("Données")]
    [Description("Valeur maximale : la valeur qui correspond à une barre pleine.")]
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Couleur de la piste (le fond de la barre).</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste (le fond de la barre).")]
    public Brush TrackBrush
    {
        get => (Brush)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    /// <summary>Couleur du remplissage.</summary>
    [Category("Apparence")]
    [Description("Couleur du remplissage.")]
    public Brush FillBrush
    {
        get => (Brush)GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    /// <summary>Coins arrondis de la piste et du remplissage (les deux ont les mêmes coins, sinon le remplissage dépasserait de la piste).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la piste et du remplissage (les deux ont les mêmes coins, sinon le remplissage dépasserait de la piste).")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Affiche le pourcentage centré sur la barre (ex. « 50 % »).</summary>
    [Category("Comportement")]
    [Description("Affiche le pourcentage centré sur la barre (ex. « 50 % »).")]
    public bool ShowPercentage
    {
        get => (bool)GetValue(ShowPercentageProperty);
        set => SetValue(ShowPercentageProperty, value);
    }

    /// <summary>
    /// Mode indéterminé : bloc animé qui glisse, sans %. Défaut : faux.
    /// </summary>
    [Category("Comportement")]
    [Description("Mode indéterminé : bloc animé qui glisse, sans %.")]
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

    /// <summary>Hauteur (en px) de la barre.</summary>
    [Category("Disposition")]
    [Description("Hauteur (en px) de la barre.")]
    public double BarHeight
    {
        get => (double)GetValue(BarHeightProperty);
        set => SetValue(BarHeightProperty, value);
    }

    /// <summary>Texte du badge (pastille en surimpression sur un coin de la barre, ex.</summary>
    [Category("Badge")]
    [Description("Texte du badge (pastille en surimpression sur un coin de la barre, ex.")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Coin où se pose le badge.</summary>
    [Category("Badge")]
    [Description("Coin où se pose le badge.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>Fond du badge.</summary>
    [Category("Badge")]
    [Description("Fond du badge.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>Couleur du texte du badge.</summary>
    [Category("Badge")]
    [Description("Couleur du texte du badge.")]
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

    #endregion

    #region Constructeur

    /// <summary>ProgressBarCustom().</summary>
    public ProgressBarCustom()
    {
        // Animations v0.2.0 (vague 2) : branchement du moteur
        // partagé — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
        // Fond blanc par défaut (cohérence avec les autres contrôles).
        // Le fond n'est pas visible (la piste le recouvre), mais il
        // garde le contrôle cohérent dans un Style sombre.
        // SetCurrentValue (RA5.3) : Background n'est pas hérité,
        // un Style ou un attribut XAML reprend le dessus (avant :
        // SetValue, valeur locale qui battait un Style).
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

    // La lueur est appliquée sur le Border de la piste ("PART_TrackBorder"),
    // PAS sur le contrôle entier : le texte du pourcentage reste net
    // (sinon ClearType désactivé + flou). Le remplissage et le texte
    // sont des frères de la piste (rendus par-dessus) : la lueur ne
    // se voit qu'en halo autour de la barre, c'est ce qu'on veut.
    // Les parties nommées du template (retrouvées au OnApplyTemplate).
    private Border? _trackBorder;
    private Border? _fillBorder;
    private Border? _indeterminateClip;
    private Border? _indeterminateBorder;
    private TextBlock? _percentageText;

    // Découpe arrondie du bloc indéterminé (créée en code, jamais
    // gelée : son Rect suit la taille dans RefreshFill).
    private Media.RectangleGeometry? _indeterminateClipGeometry;

    // --- Accessibilité (UIA, v59 durcissement) ---
    // Peer dédié : le contrôle dérive de Control, sans peer
    // propre — sans cette surcharge, les lecteurs d'écran voient
    // un élément muet. Voir ProgressBarCustomAutomationPeer en fin de
    // fichier.
    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ProgressBarCustomAutomationPeer(this);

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
        if (FrameworkElementAutomationPeer.FromElement(this) is ProgressBarCustomAutomationPeer peer)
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
        if (FrameworkElementAutomationPeer.FromElement(this) is ProgressBarCustomAutomationPeer peer)
            peer.LeverChangementNomParDefautUia(ancienneValeur, ancienLo, ancienHi, Value, nouveauLo, nouveauHi);
    }

    private void LeverEvenementBorneUia(AutomationProperty propriete, double oldValue, double newValue)
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is ProgressBarCustomAutomationPeer peer)
            UiaHelper.LeverProprieteConnecteeUia(peer, propriete, oldValue, newValue);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // Audit 2026-12-05 : arrêter l'horloge de l'ancien
        // template avant d'écraser les champs (sinon l'ancienne
        // horloge Forever ticke jusqu'au GC de l'ancien
        // transform).
        StopIndeterminateAnimation();
        if (_indeterminateClip != null)
            _indeterminateClip.SizeChanged -= OnClipSizeChanged;

        _trackBorder = GetTemplateChild("PART_TrackBorder") as Border;
        _fillBorder = GetTemplateChild("PART_FillBorder") as Border;
        _indeterminateClip = GetTemplateChild("PART_IndeterminateClip") as Border;
        _indeterminateBorder = GetTemplateChild("PART_IndeterminateBorder") as Border;
        _percentageText = GetTemplateChild("PART_PercentageText") as TextBlock;
        if (_indeterminateClip != null)
        {
            _indeterminateClipGeometry = new Media.RectangleGeometry();
            _indeterminateClip.Clip = _indeterminateClipGeometry;
            // Audit 2026-12-05 : la géométrie du clip suit la
            // taille du clip lui-même — à la réapplication à
            // taille égale, le SizeChanged du contrôle ne part
            // pas et le bloc restait invisible (Rect vide).
            _indeterminateClip.SizeChanged += OnClipSizeChanged;
        }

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
        // Premier calcul du remplissage (ActualWidth est connu ici,
        // et SizeChanged recalculera à chaque redimensionnement).
        // État initial posé ici, pas par un trigger (RA6.2).
        RefreshFill();
        RefreshIndeterminateAnimation();
        // Badge : créée une seule fois, ajoutée à la grille racine
        // (par-dessus la barre). Si le template est réappliqué, on
        // garde la même pastille et on la rattache à la nouvelle
        // grille (un Border ne peut pas avoir deux parents).
        if (_badge == null)
            _badge = BadgeHelper.CreateBadge();
        Grid? rootGrid = GetTemplateChild("PART_RootGrid") as Grid;
        if (rootGrid != null && _badge.Parent != rootGrid)
        {
            if (_badge.Parent is Panel oldParent)
                oldParent.Children.Remove(_badge);
            rootGrid.Children.Add(_badge);
        }
        RefreshBadge();
    }

    private void RefreshNeon()
    {
        if (_trackBorder != null)
        {
            NeonHelper.ApplyEffect(_trackBorder, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Badge (pastille en surimpression, comme le Néon)

    // La pastille est créée en code (BadgeHelper, Common.cs) et
    // ajoutée à la grille racine du template, par-dessus la barre.
    // Elle ne capte pas les clics (IsHitTestVisible = false, posé
    // par CreateBadge) : un clic sur son coin clique la barre.
    // BadgeText null (défaut) = pas de badge ; chaîne vide = simple
    // point, sans texte. BadgeBackground null = rouge vif #FFE53935,
    // BadgeForeground null = blanc (retombées appliquées par
    // BadgeHelper.UpdateBadge).
    private Border? _badge;

    // Met à jour le contenu et la position de la pastille à partir
    // des valeurs actuelles des 4 DPs Badge*. Null-guarded (RA6.1) :
    // les callbacks peuvent se déclencher pendant le parsing XAML,
    // avant que le template soit appliqué.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template

    // Le template vit en XAML (Model/ProgressBarCustom.xaml, v59) :
    // piste PART_TrackBorder, remplissage PART_FillBorder (largeur
    // calculée en code), bloc indéterminé PART_IndeterminateClip /
    // PART_IndeterminateBorder (Clip et animation en code), cadre
    // PART_FrameBorder, pourcentage PART_PercentageText
    // (FirstNonNullBrushConverter : PercentageForeground sinon
    // Foreground). Aucun trigger : les états sont posés en code
    // (RefreshFill), comme avant.

    // Garde géométrique : hauteur NaN -> défaut 18, négative -> 0
    // (une Height négative est refusée par WPF ; le Binding de
    // template échouait en silence).
    private static object CoerceBarHeight(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        // Plafond 1024 : une hauteur finie énorme (données hostiles)
        // forçait un layout démesuré.
        return Compat.EstFini(v) ? Math.Min(1024, Math.Max(0, v)) : 18.0;
    }

    // La largeur a changé : le remplissage (en px) doit suivre.
    // En mode indéterminé, l'animation repart avec la nouvelle
    // largeur (sa course va de -bloc à ActualWidth).
    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshFill();
        // Audit 2026-12-05 : ne relancer l'animation que si la
        // largeur a changé (la course dépend d'elle) ; la phase
        // est préservée dans RefreshIndeterminateAnimation.
        if (IsIndeterminate && e.WidthChanged) RefreshIndeterminateAnimation();
    }

    private void OnClipSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshIndeterminateGeometry();
    }

    // Audit 2026-12-05 : ancêtre Collapsed (onglet masqué) —
    // l'horloge Forever ne doit pas tourner invisible (parité
    // ProgressBar de base, IsVisibleChanged).
    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        RefreshIndeterminateAnimation();
    }

    // Rechargé dans l'arbre visuel : l'animation indéterminée repart
    // (elle avait été arrêtée au déchargement, pas de fuite).
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RefreshIndeterminateAnimation();
    }

    // Déchargé (retiré de la fenêtre, onglet fermé...) : on arrête
    // l'animation pour ne pas faire tourner une horloge pour rien.
    // IsIndeterminate reste vrai : au rechargement, elle repart.
    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopIndeterminateAnimation();
    }

    // Calcule la largeur du remplissage + le texte du pourcentage.
    // Appelée par les callbacks Value / Minimum / Maximum /
    // ShowPercentage / IsIndeterminate, par le SizeChanged et au
    // OnApplyTemplate. En mode indéterminé : le remplissage est
    // caché, le bloc glissant est montré (géométrie ici, animation
    // dans RefreshIndeterminateAnimation) et le % disparaît —
    // même comportement que CircularProgressBarCustom (RA5.8).
    private int _dernierPourcentage = -1;

    private void RefreshFill()
    {
        // Audit 2026-12-05 : gardes par partie — un template sans
        // PART_FillBorder ne doit pas bloquer le pourcentage ni
        // la géométrie indéterminée.
        if (_fillBorder != null)
            _fillBorder.Visibility = IsIndeterminate
                ? Visibility.Collapsed
                : Visibility.Visible;
        if (_indeterminateClip != null)
            _indeterminateClip.Visibility = IsIndeterminate
                ? Visibility.Visible
                : Visibility.Collapsed;
        if (IsIndeterminate)
        {
            RefreshIndeterminateGeometry();
            if (_percentageText != null)
                _percentageText.Visibility = Visibility.Collapsed;
            return;
        }

        (double lo, double hi) = BornesEffectivesPour(Minimum, Maximum);
        double ratio = RatioProgression(Value, lo, hi);

        if (_fillBorder != null)
        {
            // Symetrie pixel (v0.2.7, rapport Samuel : zone
            // vide ~1 px plus grande que la partie remplie,
            // gauche/droite) : largeur du remplissage calee
            // sur le pixel physique (une largeur fractionnaire
            // rendait une colonne anticrenelee pale lue comme
            // du vide), 0 et 100 % exacts aux bornes. Coins :
            // seuls les coins gauches suivent la piste tant
            // que la barre n'est pas pleine — les coins droits
            // arrondis creusaient des encoches de vide en
            // haut/bas du bout rempli.
            double largeur = Compat.EstFini(ActualWidth)
                ? Math.Max(0, ActualWidth) : 0;
            double remplie;
            if (ratio <= 0) remplie = 0;
            else if (ratio >= 1) remplie = largeur;
            else
            {
                double echelle = 1;
                try
                {
                    double dpi = System.Windows.Media.VisualTreeHelper
                        .GetDpi(this).DpiScaleX;
                    if (Compat.EstFini(dpi) && dpi > 0) echelle = dpi;
                }
                catch { /* DPI illisible : pixel logique */ }
                remplie = Math.Min(largeur,
                    Math.Round(largeur * ratio * echelle) / echelle);
            }
            _fillBorder.Width = remplie;
            CornerRadius coins = CornerRadius;
            _fillBorder.CornerRadius = ratio >= 1
                ? coins
                : new CornerRadius(coins.TopLeft, 0, 0, coins.BottomLeft);
        }

        if (_percentageText != null)
        {
            // Arrondi à l'entier le plus proche ("42 %", pas "42,3 %").
            // Cache du dernier entier : pas d'allocation de chaîne à
            // chaque tick si le % ne change pas.
            int pourcentage = (int)Math.Round(ratio * 100, MidpointRounding.AwayFromZero);
            if (pourcentage != _dernierPourcentage)
            {
                _dernierPourcentage = pourcentage;
                _percentageText.Text = pourcentage.ToString(CultureInfo.InvariantCulture) + " %";
            }
            _percentageText.Visibility = ShowPercentage
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    // Géométrie du mode indéterminé : bloc de 30 % de la largeur et
    // découpe aux coins arrondis de la piste. Appelée par
    // RefreshFill (donc au SizeChanged aussi) ; l'animation, elle,
    // n'est relancée qu'aux points de redémarrage (voir
    // RefreshIndeterminateAnimation) pour ne pas saccader à chaque
    // changement de Value.
    private void RefreshIndeterminateGeometry()
    {
        if (_indeterminateBorder == null) return;

        double width = Compat.EstFini(ActualWidth) ? Math.Max(0, ActualWidth) : 0;
        _indeterminateBorder.Width = width * 0.3;
        // Bloc a coins plats (v0.2.7) : le clip arrondi de la
        // piste forme les extremites, les coins propres du
        // bloc creusaient des encoches de vide en glissant.
        _indeterminateBorder.CornerRadius = new CornerRadius(0);

        if (_indeterminateClipGeometry != null && _indeterminateClip != null)
        {
            // Repli BarHeight avant le premier arrangement : le Rect ne
            // reste jamais vide sur une réapplication à taille égale ;
            // le SizeChanged du clip corrige ensuite au pixel.
            double height = _indeterminateClip.ActualHeight;
            if (!Compat.EstFini(height) || height <= 0) height = BarHeight;
            if (Compat.EstFini(height) && height > 0 && width > 0)
            {
                // Rayon = coin haut-gauche, borné à la moitié de la
                // hauteur et de la largeur (1000 = pilule). Garde
                // fini (re-vérification cycle de vie/hostiles
                // 2026-12-06) : Math.Max(0, NaN) rend NaN et
                // RadiusX NaN partait dans la géométrie de
                // découpe ; la coercition des coins assainit la
                // DP, la consommation reste gardée en ceinture.
                double rayonCoin = Compat.EstFini(CornerRadius.TopLeft)
                    ? Math.Max(0, CornerRadius.TopLeft) : 0;
                double radius = Math.Min(
                    rayonCoin,
                    Math.Min(height, width) / 2);
                _indeterminateClipGeometry.Rect = new Rect(0, 0, width, height);
                _indeterminateClipGeometry.RadiusX = radius;
                _indeterminateClipGeometry.RadiusY = radius;
            }
        }
    }

    // Animation du mode indéterminé : fait glisser le bloc de
    // -largeur-du-bloc à ActualWidth, en boucle (1,2 s,
    // linéaire). Même pattern que
    // CircularProgressBarCustom.RefreshSpin et
    // ButtonCustom.RefreshLoading : une DoubleAnimation lancée
    // directement sur le transform (BeginAnimation), pas de
    // Storyboard. Le TranslateTransform est créé en code : un
    // Freezable de template est gelé et ne peut pas être animé
    // (RA6.6). Appelée par le callback IsIndeterminate, par
    // OnApplyTemplate, par Loaded et par le SizeChanged
    // (nouvelle course). Arrêt propre : IsIndeterminate = faux
    // ou déchargé (StopIndeterminateAnimation) — aucune horloge
    // ne survit.
    private double _courseDebut;
    private double _courseFin;
    private bool _animationIndeterminateActive;
    // Transform effectivement animé + transform consommateur
    // remplacé (re-vérification 2026-12-05, TPL-04/RA5.8) :
    // l'arrêt vise le transform suivi (un échange de
    // RenderTransform pendant l'animation laissait
    // l'horloge Forever orpheline) et restaure le transform
    // remplacé au lieu de le perdre.
    private Media.TranslateTransform? _translateAnime;
    private Media.Transform? _transformRemplace;
    private bool _transformRemplacePose;

    private void RefreshIndeterminateAnimation()
    {
        if (_indeterminateBorder == null) return;
        // Audit 2026-12-05 : pas d'horloge invisible ou détachée
        // (ancêtre Collapsed, pose avant connexion).
        if (!IsIndeterminate || !IsVisible || !IsLoaded)
        {
            StopIndeterminateAnimation();
            return;
        }

        Media.TranslateTransform translate;
        if (_indeterminateBorder.RenderTransform is Media.TranslateTransform tr && !tr.IsFrozen)
        {
            translate = tr;
            if (!ReferenceEquals(_translateAnime, translate))
            {
                _transformRemplace = null;
                _transformRemplacePose = false;
            }
        }
        else
        {
            _transformRemplace = _indeterminateBorder.RenderTransform;
            _transformRemplacePose = true;
            translate = new Media.TranslateTransform();
            _indeterminateBorder.RenderTransform = translate;
        }
        // Transform échangé depuis le dernier lancement :
        // arrêter l'ancienne horloge avant d'en lancer une
        // autre (elle retiendrait son transform pour toujours).
        if (_translateAnime != null && !ReferenceEquals(_translateAnime, translate)
            && !_translateAnime.IsFrozen)
            _translateAnime.BeginAnimation(Media.TranslateTransform.XProperty, null);
        double blockWidth = Compat.EstFini(_indeterminateBorder.Width)
            ? _indeterminateBorder.Width : 0;
        double width = Compat.EstFini(ActualWidth) ? Math.Max(0, ActualWidth) : 0;
        // Phase préservée : fraction courante de la course
        // précédente -> BeginTime négatif, comme le ProgressBar de
        // base ; sans cela, chaque redimensionnement épingle le bloc
        // au départ.
        double fraction = 0;
        double coursePrecedente = _courseFin - _courseDebut;
        if (_animationIndeterminateActive && coursePrecedente > 0)
            fraction = Math.Max(0, Math.Min(1, (translate.X - _courseDebut) / coursePrecedente));
        // Garde (fuzz équipe 4, 2026-12-06) : un TranslateTransform
        // consommateur préservé avec X = NaN propage NaN dans
        // Math.Min/Max, et TimeSpan.FromSeconds(NaN) lève
        // ArgumentException (prouvé BCL) dans ce callback.
        if (!Compat.EstFini(fraction)) fraction = 0;
        _courseDebut = -blockWidth;
        _courseFin = width;
        var anim = new Media.Animation.DoubleAnimation(-blockWidth, width, TimeSpan.FromSeconds(1.2))
        {
            RepeatBehavior = Media.Animation.RepeatBehavior.Forever,
            BeginTime = TimeSpan.FromSeconds(-fraction * 1.2)
        };
        translate.BeginAnimation(Media.TranslateTransform.XProperty, anim);
        _translateAnime = translate;
        _animationIndeterminateActive = true;
    }

    // Arrête l'animation indéterminée et retire le transform : le
    // bloc redevient statique (il est de toute façon caché quand
    // IsIndeterminate est faux, ou hors arbre quand déchargé).
    private void StopIndeterminateAnimation()
    {
        _animationIndeterminateActive = false;
        if (_translateAnime != null && !_translateAnime.IsFrozen)
            _translateAnime.BeginAnimation(Media.TranslateTransform.XProperty, null);
        if (_indeterminateBorder != null
            && ReferenceEquals(_indeterminateBorder.RenderTransform, _translateAnime))
        {
            _indeterminateBorder.RenderTransform =
                _transformRemplacePose
                && _transformRemplace != null
                && !ReferenceEquals(_transformRemplace, Media.Transform.Identity)
                    ? _transformRemplace
                    : null;
        }
        _translateAnime = null;
        _transformRemplace = null;
        _transformRemplacePose = false;
    }

    #endregion

}

/// <summary>
/// Peer UIA de <see cref="ProgressBarCustom"/> :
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
public class ProgressBarCustomAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
{
    private readonly ProgressBarCustom _owner;

    /// <summary>Crée le peer UIA du contrôle.</summary>
    public ProgressBarCustomAutomationPeer(ProgressBarCustom owner) : base(owner)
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
        try { texte = (Owner as ProgressBarCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ProgressBarCustom);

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
        return ProgressBarCustom.TextePourcentageUIA(_owner.Value, lo, hi);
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
        string ancienNom = ProgressBarCustom.TextePourcentageUIA(ancienneValeur, ancienLo, ancienHi);
        string nouveauNom = ProgressBarCustom.TextePourcentageUIA(nouvelleValeur, nouveauLo, nouveauHi);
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
        throw new InvalidOperationException("ProgressBarCustom is read-only.");
}
