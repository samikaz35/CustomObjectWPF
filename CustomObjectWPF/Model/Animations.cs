// CustomObjectWPF — Animations (moteur partagé, v0.2.0 vague 1 +
// v0.2.1 vague 2 : généralisation à tous les contrôles)
//
// Design (fiche animations 0.2.0, décisions Samuel 2026-12-13) :
// un seul moteur, un vocabulaire commun, des propriétés attachées
// par moment (Entrance / Hover / Press / Focus / StateChanged)
// disponibles sur TOUT élément, défaut null = rien. On n'impose
// rien : animations éteintes (défaut) = comportement actuel exact,
// le moteur ne touche ni transform, ni opacité, ni adorner tant
// qu'aucune animation n'est demandée (propriété posée ou
// AnimationManager.EnableDefaults = true).
//
// Règles du moteur :
// - opacité et transformations seulement (Ripple / Glow / Ring /
//   Underline / Brighten passent par un adorner) : aucun layout.
// - interruption propre : chaque nouvelle animation repart de la
//   valeur affichée (HandoffBehavior.SnapshotAndReplace).
// - respect du réglage Windows « réduire les animations »
//   (SystemParameters.ClientAreaAnimation) : rien ne bouge.
// - pas d'animation sur un contrôle désactivé ; désactiver en
//   plein vol arrête tout et restaure l'état de base.
// - une animation personnalisée hostile (délégué qui lève, qui
//   modifie l'arbre) est contenue : jamais propagée à l'hôte.
//
// Trois niveaux de personnalisation :
// 1. Régler une préfaite : AnimationDuration / AnimationIntensity
//    / AnimationEasing, zéro code.
// 2. AnimationRegistry.Register("MonNom", délégué) puis
//    HoverAnimation="MonNom" partout, comme une préfaite.
// 3. Délégué libre par contrôle (Animations.CustomAnimation ou
//    AnimationManager.PlayCustom) ; les Storyboard WPF habituels
//    restent possibles, on ne bloque rien.

using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace CustomObjectWPF.Model;

/// <summary>
/// Niveau d'intensité global des animations (v0.2.0) : module
/// l'amplitude ET la durée de façon mesurable. Subtil = amplitude
/// x0,5 et durée x0,8 ; Normal = x1 / x1 ; Marquant = amplitude
/// x1,6 et durée x1,25.
/// </summary>
public enum AnimationIntensityLevel
{
    /// <summary>Subtil.</summary>
    Subtil,
    /// <summary>Normal (défaut).</summary>
    Normal,
    /// <summary>Marquant.</summary>
    Marquant
}

/// <summary>
/// Interrupteur global et réglages partagés des animations
/// (v0.2.0). Défaut : tout éteint, comportement actuel exact.
/// <c>AnimationManager.EnableDefaults = true</c> au démarrage
/// active des défauts sensés (et les animations signature des
/// contrôles pilotes Button / CheckBox / ToggleSwitch / Expander /
/// Card) sans écrire les effets contrôle par contrôle. Une
/// exception posée sur un contrôle précis gagne toujours sur le
/// global : <c>Animations.AnimationEnabled="False"</c> ou un nom
/// explicite <c>"None"</c> sur le moment visé.
/// </summary>
public static class AnimationManager
{
    private static bool _enableDefaults;
    private static AnimationIntensityLevel _intensityLevel = AnimationIntensityLevel.Normal;

    /// <summary>
    /// Active les animations par défaut partout (opt-in, défaut
    /// false). Le passer à false arrête immédiatement les
    /// animations en cours et restaure l'état de base.
    /// </summary>
    public static bool EnableDefaults
    {
        get => _enableDefaults;
        set
        {
            if (_enableDefaults == value) return;
            _enableDefaults = value;
            if (!value) Animations.StopAll();
        }
    }

    /// <summary>Niveau d'intensité global (défaut Normal).</summary>
    public static AnimationIntensityLevel IntensityLevel
    {
        get => _intensityLevel;
        set => _intensityLevel = Enum.IsDefined(value) ? value : AnimationIntensityLevel.Normal;
    }

    /// <summary>
    /// Force le mode « animations réduites » : null (défaut) =
    /// suivre le réglage Windows, true = jamais d'animation,
    /// false = animer même si Windows demande de réduire (à
    /// réserver aux tests et aux choix explicites de l'hôte).
    /// </summary>
    public static bool? ForceReducedMotion { get; set; }

    /// <summary>
    /// Vrai quand les animations sont réduites : réglage Windows
    /// « réduire les animations » (SystemParameters.
    /// ClientAreaAnimation = false) ou ForceReducedMotion = true.
    /// </summary>
    public static bool IsReducedMotion =>
        ForceReducedMotion ?? !SystemParameters.ClientAreaAnimation;

    /// <summary>
    /// Catalogue des animations prédéfinies (vocabulaire commun,
    /// disponible partout) + les signatures CheckDraw / Droplet /
    /// ElasticExpand / TiltShine (v0.2.0) et RadioRing /
    /// StarCascade / ToastBounce / TabSlide / PopupUnfold /
    /// LiquidWave / CometTrail / PillSlide / PagePop / TagPop /
    /// SearchFocus / ThumbGrow / FieldFocus (v0.2.1).
    /// </summary>
    public static IReadOnlyList<string> Catalogue => Animations.Names;

    /// <summary>
    /// Branche le moteur sur un élément qui n'est pas un contrôle
    /// de la librairie (pour qu'EnableDefaults s'y applique). Tous
    /// les contrôles Custom se branchent tout seuls (v0.2.1) ;
    /// poser une propriété attachée
    /// branche aussi automatiquement. Sans effet visuel tant que
    /// les animations sont éteintes.
    /// </summary>
    public static void Attach(FrameworkElement element) => Animations.Attach(element);

    /// <summary>
    /// Joue une animation nommée (préfaite ou enregistrée) sur un
    /// élément, tout de suite. Retourne false sans rien faire si :
    /// nom inconnu ou "None", élément désactivé, animations
    /// réduites, ou AnimationEnabled = false sur l'élément.
    /// Une exception d'un délégué personnalisé est contenue.
    /// </summary>
    public static bool Play(FrameworkElement element, string? name, Point? origin = null)
        => Animations.Play(element, name, origin);

    /// <summary>
    /// Joue un délégué libre (niveau 3) sous les protections du
    /// moteur : désactivé / réduit / exception contenue.
    /// </summary>
    public static bool PlayCustom(FrameworkElement element, Action<FrameworkElement, TimeSpan>? animation)
        => Animations.PlayCustom(element, animation);

    /// <summary>Arrête les animations d'un élément et restaure son état de base.</summary>
    public static void Stop(FrameworkElement element) => Animations.Stop(element);

    /// <summary>Vrai si une animation du moteur est en cours sur l'élément.</summary>
    public static bool IsAnimating(FrameworkElement element) => Animations.IsAnimating(element);
}

/// <summary>
/// Registre d'animations nommées réutilisables (niveau 2,
/// v0.2.0) : définir une fois, utiliser comme une préfaite
/// partout (<c>HoverAnimation="MonNom"</c>). Un nom enregistré
/// qui masque une préfaite (ex. "Lift") la remplace. Le délégué
/// reçoit l'élément et la durée effective ; ses exceptions sont
/// contenues par le moteur, jamais propagées à l'hôte.
/// </summary>
public static class AnimationRegistry
{
    private static readonly object Verrou = new();
    private static readonly Dictionary<string, Action<FrameworkElement, TimeSpan>> Registre =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Enregistre (ou remplace) une animation nommée.</summary>
    public static void Register(string name, Action<FrameworkElement, TimeSpan> animation)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 64)
            throw new ArgumentException("Nom d'animation invalide (1 à 64 caractères).", "name");
        ArgumentNullException.ThrowIfNull(animation);
        lock (Verrou) Registre[name.Trim()] = animation;
    }

    /// <summary>Retire une animation nommée. Retourne vrai si elle existait.</summary>
    public static bool Unregister(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        lock (Verrou) return Registre.Remove(name.Trim());
    }

    /// <summary>Vrai si le nom est enregistré.</summary>
    public static bool Contains(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        lock (Verrou) return Registre.ContainsKey(name.Trim());
    }

    internal static bool TryGet(string name, out Action<FrameworkElement, TimeSpan>? animation)
    {
        lock (Verrou) return Registre.TryGetValue(name, out animation);
    }
}

/// <summary>
/// Propriétés attachées d'animation (v0.2.0), disponibles sur
/// tout FrameworkElement, ex. :
/// <c>&lt;ButtonCustom custom:Animations.HoverAnimation="Lift"
/// custom:Animations.PressAnimation="Ripple" /&gt;</c>.
/// Défaut null partout = aucune animation (sauf défauts globaux
/// si AnimationManager.EnableDefaults). La valeur explicite
/// "None" bloque le défaut global pour ce moment ; la propriété
/// AnimationEnabled = false bloque tout sur l'élément, = true
/// force les défauts/signature même sans EnableDefaults.
/// </summary>
public static class Animations
{
    internal static readonly string[] Names =
    {
        "Fade", "FadeUp", "SlideIn", "ZoomIn", "DropIn",
        "Lift", "Scale", "Glow", "Brighten", "Tilt",
        "Press", "Ripple", "Pulse", "Bounce",
        "Ring", "Underline", "Shake", "Pop", "Flip",
        "CheckDraw", "Droplet", "ElasticExpand", "TiltShine",
        "RadioRing", "StarCascade", "ToastBounce", "TabSlide",
        "PopupUnfold", "LiquidWave", "CometTrail", "PillSlide",
        "PagePop", "TagPop", "SearchFocus", "ThumbGrow", "FieldFocus"
    };

    private static DependencyProperty Moment(string name) =>
        DependencyProperty.RegisterAttached(name, typeof(string), typeof(Animations),
            new PropertyMetadata(null, OnAttachedChanged));

    /// <summary>Animation à l'arrivée à l'écran (Loaded, une fois). Défaut null.</summary>
    public static readonly DependencyProperty EntranceAnimationProperty = Moment("EntranceAnimation");
    /// <summary>Animation au survol de la souris. Défaut null.</summary>
    public static readonly DependencyProperty HoverAnimationProperty = Moment("HoverAnimation");
    /// <summary>Animation au clic / à la pression. Défaut null.</summary>
    public static readonly DependencyProperty PressAnimationProperty = Moment("PressAnimation");
    /// <summary>Animation au focus clavier. Défaut null.</summary>
    public static readonly DependencyProperty FocusAnimationProperty = Moment("FocusAnimation");
    /// <summary>Animation au changement d'état (coché, déplié…). Défaut null.</summary>
    public static readonly DependencyProperty StateChangedAnimationProperty = Moment("StateChangedAnimation");

    /// <summary>Durée en millisecondes (défaut 150, bornée 0 à 5000).</summary>
    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.RegisterAttached("AnimationDuration", typeof(double), typeof(Animations),
            new PropertyMetadata(150.0, OnAttachedChanged));

    /// <summary>Force de l'effet (défaut 1.0, bornée 0 à 4).</summary>
    public static readonly DependencyProperty AnimationIntensityProperty =
        DependencyProperty.RegisterAttached("AnimationIntensity", typeof(double), typeof(Animations),
            new PropertyMetadata(1.0, OnAttachedChanged));

    /// <summary>
    /// Courbe d'accélération : EaseOut (défaut), EaseIn,
    /// EaseInOut, Linear, Bounce, Elastic. Inconnue = EaseOut.
    /// </summary>
    public static readonly DependencyProperty AnimationEasingProperty =
        DependencyProperty.RegisterAttached("AnimationEasing", typeof(string), typeof(Animations),
            new PropertyMetadata(null, OnAttachedChanged));

    /// <summary>
    /// Exception par contrôle : null (défaut) = suivre le global,
    /// false = jamais d'animation sur cet élément (gagne sur
    /// tout), true = défauts/signature même sans EnableDefaults.
    /// </summary>
    public static readonly DependencyProperty AnimationEnabledProperty =
        DependencyProperty.RegisterAttached("AnimationEnabled", typeof(bool?), typeof(Animations),
            new PropertyMetadata(null, OnAttachedChanged));

    /// <summary>
    /// Délégué libre (niveau 3) joué au changement d'état, sous
    /// les protections du moteur. Défaut null.
    /// </summary>
    public static readonly DependencyProperty CustomAnimationProperty =
        DependencyProperty.RegisterAttached("CustomAnimation",
            typeof(Action<FrameworkElement, TimeSpan>), typeof(Animations),
            new PropertyMetadata(null, OnAttachedChanged));

    /// <summary>EntranceAnimation.</summary>
    public static string? GetEntranceAnimation(FrameworkElement e) => (string?)e.GetValue(EntranceAnimationProperty);
    /// <summary>EntranceAnimation.</summary>
    public static void SetEntranceAnimation(FrameworkElement e, string? v) => e.SetValue(EntranceAnimationProperty, v);
    /// <summary>HoverAnimation.</summary>
    public static string? GetHoverAnimation(FrameworkElement e) => (string?)e.GetValue(HoverAnimationProperty);
    /// <summary>HoverAnimation.</summary>
    public static void SetHoverAnimation(FrameworkElement e, string? v) => e.SetValue(HoverAnimationProperty, v);
    /// <summary>PressAnimation.</summary>
    public static string? GetPressAnimation(FrameworkElement e) => (string?)e.GetValue(PressAnimationProperty);
    /// <summary>PressAnimation.</summary>
    public static void SetPressAnimation(FrameworkElement e, string? v) => e.SetValue(PressAnimationProperty, v);
    /// <summary>FocusAnimation.</summary>
    public static string? GetFocusAnimation(FrameworkElement e) => (string?)e.GetValue(FocusAnimationProperty);
    /// <summary>FocusAnimation.</summary>
    public static void SetFocusAnimation(FrameworkElement e, string? v) => e.SetValue(FocusAnimationProperty, v);
    /// <summary>StateChangedAnimation.</summary>
    public static string? GetStateChangedAnimation(FrameworkElement e) => (string?)e.GetValue(StateChangedAnimationProperty);
    /// <summary>StateChangedAnimation.</summary>
    public static void SetStateChangedAnimation(FrameworkElement e, string? v) => e.SetValue(StateChangedAnimationProperty, v);
    /// <summary>AnimationDuration (ms).</summary>
    public static double GetAnimationDuration(FrameworkElement e) => (double)e.GetValue(AnimationDurationProperty);
    /// <summary>AnimationDuration (ms).</summary>
    public static void SetAnimationDuration(FrameworkElement e, double v) => e.SetValue(AnimationDurationProperty, v);
    /// <summary>AnimationIntensity.</summary>
    public static double GetAnimationIntensity(FrameworkElement e) => (double)e.GetValue(AnimationIntensityProperty);
    /// <summary>AnimationIntensity.</summary>
    public static void SetAnimationIntensity(FrameworkElement e, double v) => e.SetValue(AnimationIntensityProperty, v);
    /// <summary>AnimationEasing.</summary>
    public static string? GetAnimationEasing(FrameworkElement e) => (string?)e.GetValue(AnimationEasingProperty);
    /// <summary>AnimationEasing.</summary>
    public static void SetAnimationEasing(FrameworkElement e, string? v) => e.SetValue(AnimationEasingProperty, v);
    /// <summary>AnimationEnabled.</summary>
    public static bool? GetAnimationEnabled(FrameworkElement e) => (bool?)e.GetValue(AnimationEnabledProperty);
    /// <summary>AnimationEnabled.</summary>
    public static void SetAnimationEnabled(FrameworkElement e, bool? v) => e.SetValue(AnimationEnabledProperty, v);
    /// <summary>CustomAnimation.</summary>
    public static Action<FrameworkElement, TimeSpan>? GetCustomAnimation(FrameworkElement e) =>
        (Action<FrameworkElement, TimeSpan>?)e.GetValue(CustomAnimationProperty);
    /// <summary>CustomAnimation.</summary>
    public static void SetCustomAnimation(FrameworkElement e, Action<FrameworkElement, TimeSpan>? v) =>
        e.SetValue(CustomAnimationProperty, v);

    // -----------------------------------------------------------------
    // État par élément (références faibles : aucun élément retenu)
    // -----------------------------------------------------------------
    private sealed class Etat
    {
        public bool Branche;
        public bool EntreeJouee;
        public int Actives;
        public ScaleTransform? Echelle;
        public TranslateTransform? Translation;
        public RotateTransform? Rotation;
        public SkewTransform? Cisaillement;
        public TransformGroup? Groupe;
        public Transform? TransformAvant;
        public Point OrigineAvant;
        public bool OriginePosee;
        public double? OpaciteBase;
        public string? SurvolActif;
        public string? FocusActif;
        public int Sens = 1;
        public int DernierIndex = -1;
        public readonly List<Adorner> Adorners = new();
        public AdornerLayer? Couche;
    }

    private static readonly ConditionalWeakTable<FrameworkElement, Etat> Etats = new();
    private static readonly List<WeakReference<FrameworkElement>> Connus = new();
    private static readonly object VerrouConnus = new();

    private static Etat EtatDe(FrameworkElement e) => Etats.GetOrCreateValue(e);

    private static void OnAttachedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element) Attach(element);
    }

    internal static void Attach(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        Etat etat = EtatDe(element);
        if (etat.Branche) return;
        etat.Branche = true;
        lock (VerrouConnus)
        {
            Connus.RemoveAll(r => !r.TryGetTarget(out _));
            Connus.Add(new WeakReference<FrameworkElement>(element));
        }
        // Branchement seulement : aucun effet visuel tant qu'aucune
        // animation n'est demandée (défaut = comportement actuel).
        element.MouseEnter += (_, _) => Survol(element, true);
        element.MouseLeave += (_, _) => Survol(element, false);
        element.MouseMove += (_, e) => Mouvement(element, e);
        element.PreviewMouseLeftButtonDown += (_, e) =>
            MomentJoue(element, PressAnimationProperty, "Press", e.GetPosition(element));
        element.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is Key.Space or Key.Enter)
                MomentJoue(element, PressAnimationProperty, "Press", null);
        };
        element.GotKeyboardFocus += (_, _) => Focus(element, true);
        element.LostKeyboardFocus += (_, _) => Focus(element, false);
        element.Loaded += (_, _) =>
        {
            Etat et = EtatDe(element);
            if (et.EntreeJouee) return;
            if (MomentJoue(element, EntranceAnimationProperty, "Entrance", null))
                et.EntreeJouee = true;
        };
        element.IsEnabledChanged += (_, e) =>
        {
            if (e.NewValue is false) Stop(element);
        };
        if (element is ToggleButton bascule)
        {
            bascule.Checked += (_, _) => EtatChange(element);
            bascule.Unchecked += (_, _) => EtatChange(element);
            bascule.Indeterminate += (_, _) => EtatChange(element);
        }
        if (element is ExpanderCustom expander)
        {
            expander.Expanded += (_, _) => EtatChange(element);
            expander.Collapsed += (_, _) => EtatChange(element);
        }
        // Vague 2 (v0.2.1) : changements d'état des autres contrôles.
        // Chaque crochet ne fait que demander le moment StateChanged
        // au moteur : éteint / None / désactivé / réduit = rien.
        switch (element)
        {
            case RatingCustom notation:
                notation.ValueChanged += (_, _) => EtatChange(element);
                break;
            case ToastCustom toast:
                // Ouverture = entrée rebond (StateChanged par défaut
                // ToastBounce). ZIndex/span/clics inchangés : le
                // moteur ne touche que transform/opacité du toast.
                toast.Opened += (_, _) => EtatChange(element);
                break;
            case TabControlCustom onglets:
                onglets.SelectionChanged += (_, e) =>
                {
                    if (!ReferenceEquals(e.OriginalSource, element)) return;
                    Etat et = EtatDe(element);
                    int index = onglets.SelectedIndex;
                    et.Sens = et.DernierIndex < 0 || index >= et.DernierIndex ? 1 : -1;
                    et.DernierIndex = index;
                    EtatChange(element);
                };
                break;
            case SegmentedControlCustom segmente:
                segmente.SelectionChanged += (_, e) =>
                {
                    if (!ReferenceEquals(e.OriginalSource, element)) return;
                    Etat et = EtatDe(element);
                    int index = segmente.SelectedIndex;
                    et.Sens = et.DernierIndex < 0 || index >= et.DernierIndex ? 1 : -1;
                    et.DernierIndex = index;
                    EtatChange(element);
                };
                break;
            case PaginationCustom pagination:
                pagination.PageChanged += (_, e) =>
                {
                    Etat et = EtatDe(element);
                    et.Sens = e.NewValue >= e.OldValue ? 1 : -1;
                    EtatChange(element);
                };
                break;
            case TagBoxCustom etiquettes:
                etiquettes.TagAdded += (_, _) => { EtatDe(element).Sens = 1; EtatChange(element); };
                etiquettes.TagRemoved += (_, _) => { EtatDe(element).Sens = -1; EtatChange(element); };
                break;
            case RangeSliderCustom plage:
                plage.LowerValueChanged += (_, _) => { if (!IsAnimating(element)) EtatChange(element); };
                plage.UpperValueChanged += (_, _) => { if (!IsAnimating(element)) EtatChange(element); };
                break;
            case ComboBoxCustom combo:
                SurOuverture(element, ComboBoxCustom.IsDropDownOpenProperty);
                break;
            case DatePickerCustom date:
                SurOuverture(element, DatePickerCustom.IsDropDownOpenProperty);
                break;
            case TimePickerCustom heure:
                SurOuverture(element, TimePickerCustom.IsDropDownOpenProperty);
                break;
            case ColorPickerCustom couleur:
                SurOuverture(element, ColorPickerCustom.IsDropDownOpenProperty);
                break;
            case AutoCompleteBoxCustom completion:
                SurOuverture(element, AutoCompleteBoxCustom.IsDropDownOpenProperty);
                break;
            case ProgressBarCustom barre:
                SurValeur(element, ProgressBarCustom.ValueProperty);
                break;
            case CircularProgressBarCustom circulaire:
                SurValeur(element, CircularProgressBarCustom.ValueProperty);
                break;
        }
    }

    // Ouverture d'un popup (ComboBox/DatePicker/TimePicker/
    // ColorPicker/AutoComplete) : dépliage depuis le bouton.
    private static void SurOuverture(FrameworkElement element, DependencyProperty propriete)
    {
        var descripteur = System.ComponentModel.DependencyPropertyDescriptor
            .FromProperty(propriete, element.GetType());
        descripteur?.AddValueChanged(element, (_, _) =>
        {
            try
            {
                if (element.GetValue(propriete) is true)
                    // Le popup se pose après le changement : un tour
                    // de Dispatcher pour que son enfant existe.
                    element.Dispatcher.BeginInvoke(
                        System.Windows.Threading.DispatcherPriority.Loaded,
                        () => EtatChange(element));
            }
            catch { /* élément détaché : rien */ }
        });
    }

    // Progression : vague/comète seulement si rien ne joue déjà
    // (les valeurs arrivent en rafale, aucun empilement).
    private static void SurValeur(FrameworkElement element, DependencyProperty propriete)
    {
        var descripteur = System.ComponentModel.DependencyPropertyDescriptor
            .FromProperty(propriete, element.GetType());
        descripteur?.AddValueChanged(element, (_, _) =>
        {
            if (!IsAnimating(element)) EtatChange(element);
        });
    }

    // -----------------------------------------------------------------
    // Résolution : explicite > défaut global/signature > rien.
    // "None" explicite et AnimationEnabled=false gagnent sur tout.
    // -----------------------------------------------------------------
    private static bool Autorise(FrameworkElement element)
    {
        try
        {
            return element.IsEnabled
                && GetAnimationEnabled(element) != false
                && !AnimationManager.IsReducedMotion;
        }
        catch { return false; }
    }

    private static string? Resoudre(FrameworkElement element, DependencyProperty moment, string cle)
    {
        if (!Autorise(element)) return null;
        string? explicite = element.GetValue(moment) as string;
        if (explicite != null)
        {
            string nom = explicite.Trim();
            return nom.Length == 0 || nom.Equals("None", StringComparison.OrdinalIgnoreCase)
                ? null : nom;
        }
        bool defauts = AnimationManager.EnableDefaults || GetAnimationEnabled(element) == true;
        if (!defauts) return null;
        return DefautPour(element, cle);
    }

    // Défauts EnableDefaults par contrôle (v0.2.1 : tous les
    // contrôles). null = aucun défaut sensé pour ce moment (ex.
    // Press sur une barre de progression) : rien ne bouge.
    private static string? DefautPour(FrameworkElement element, string cle) => element switch
    {
        ButtonCustom => cle switch
        {
            "Hover" => "Lift", "Press" => "Ripple", "Focus" => "Glow",
            "Entrance" => "FadeUp", _ => "Pop"
        },
        CheckBoxCustom => cle switch
        {
            "Hover" => "Scale", "Press" => "Press", "Focus" => "Ring",
            "Entrance" => "FadeUp", _ => "CheckDraw"
        },
        ToggleSwitchCustom => cle switch
        {
            "Hover" => "Scale", "Press" => "Press", "Focus" => "Glow",
            "Entrance" => "FadeUp", _ => "Droplet"
        },
        ExpanderCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => "Press", "Focus" => "Glow",
            "Entrance" => "FadeUp", _ => "ElasticExpand"
        },
        CardCustom => cle switch
        {
            "Hover" => "TiltShine", "Press" => "Press", "Focus" => "Glow",
            "Entrance" => "FadeUp", _ => "Pop"
        },
        RadioButtonCustom => cle switch
        {
            "Hover" => "Scale", "Press" => "Press", "Focus" => "Ring",
            "Entrance" => "FadeUp", _ => "RadioRing"
        },
        RatingCustom => cle switch
        {
            "Hover" => "Scale", "Press" => "Press", "Focus" => "Ring",
            "Entrance" => "FadeUp", _ => "StarCascade"
        },
        ToastCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => "Press", "Focus" => "Glow",
            "Entrance" => "ToastBounce", _ => "ToastBounce"
        },
        TabControlCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => "Press", "Focus" => "Glow",
            "Entrance" => "FadeUp", _ => "TabSlide"
        },
        ComboBoxCustom or DatePickerCustom or TimePickerCustom
            or ColorPickerCustom or AutoCompleteBoxCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => "Press", "Focus" => "FieldFocus",
            "Entrance" => "FadeUp", _ => "PopupUnfold"
        },
        ProgressBarCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => null, "Focus" => "Glow",
            "Entrance" => "FadeUp", _ => "LiquidWave"
        },
        CircularProgressBarCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => null, "Focus" => "Glow",
            "Entrance" => "FadeUp", _ => "CometTrail"
        },
        SegmentedControlCustom => cle switch
        {
            "Hover" => "Scale", "Press" => "Press", "Focus" => "Ring",
            "Entrance" => "FadeUp", _ => "PillSlide"
        },
        PaginationCustom => cle switch
        {
            "Hover" => "Scale", "Press" => "Press", "Focus" => "Ring",
            "Entrance" => "FadeUp", _ => "PagePop"
        },
        TagBoxCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => "Press", "Focus" => "FieldFocus",
            "Entrance" => "FadeUp", _ => "TagPop"
        },
        SearchBoxCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => "Press", "Focus" => "SearchFocus",
            "Entrance" => "FadeUp", _ => "Pop"
        },
        SliderCustom or RangeSliderCustom => cle switch
        {
            "Hover" => "ThumbGrow", "Press" => "ThumbGrow", "Focus" => "Ring",
            "Entrance" => "FadeUp", _ => "ThumbGrow"
        },
        TextBoxCustom or PasswordBoxCustom or PasswordRevealCustom
            or NumericUpDownCustom or FilePickerCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => "Press", "Focus" => "FieldFocus",
            "Entrance" => "FadeUp", _ => "Pop"
        },
        ListBoxCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => "Press", "Focus" => "Glow",
            "Entrance" => "FadeUp", _ => null
        },
        ScrollViewerCustom => cle switch
        {
            "Hover" => null, "Press" => null, "Focus" => "Glow",
            "Entrance" => "Fade", _ => null
        },
        DividerCustom => cle switch
        {
            "Entrance" => "SlideIn", _ => null
        },
        RichTextBoxCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => null, "Focus" => "FieldFocus",
            "Entrance" => "FadeUp", _ => null
        },
        _ => cle switch
        {
            "Hover" => "Lift", "Press" => "Press", "Focus" => "Glow",
            "Entrance" => "FadeUp", _ => "Pop"
        }
    };

    private static bool MomentJoue(FrameworkElement element, DependencyProperty moment, string cle, Point? origine)
    {
        string? nom = Resoudre(element, moment, cle);
        return nom != null && Play(element, nom, origine, tenir: false);
    }

    private static void Survol(FrameworkElement element, bool entre)
    {
        Etat etat = EtatDe(element);
        if (entre)
        {
            string? nom = Resoudre(element, HoverAnimationProperty, "Hover");
            if (nom != null && Play(element, nom, null, tenir: true))
                etat.SurvolActif = nom;
        }
        else if (etat.SurvolActif != null)
        {
            string nom = etat.SurvolActif;
            etat.SurvolActif = null;
            Relacher(element, nom);
        }
    }

    private static void Focus(FrameworkElement element, bool gagne)
    {
        Etat etat = EtatDe(element);
        if (gagne)
        {
            string? nom = Resoudre(element, FocusAnimationProperty, "Focus");
            if (nom != null && Play(element, nom, null, tenir: true))
                etat.FocusActif = nom;
        }
        else if (etat.FocusActif != null)
        {
            string nom = etat.FocusActif;
            etat.FocusActif = null;
            Relacher(element, nom);
        }
    }

    private static void EtatChange(FrameworkElement element)
    {
        // Délégué libre d'abord s'il est posé (niveau 3), sinon le
        // nom résolu du moment StateChanged.
        var libre = GetCustomAnimation(element);
        if (libre != null && Autorise(element))
        {
            PlayCustom(element, libre);
            return;
        }
        MomentJoue(element, StateChangedAnimationProperty, "StateChanged", null);
    }

    private static void Mouvement(FrameworkElement element, MouseEventArgs e)
    {
        Etat etat = EtatDe(element);
        if (etat.SurvolActif is not ("Tilt" or "TiltShine")) return;
        if (!Autorise(element) || element.ActualWidth <= 0 || element.ActualHeight <= 0) return;
        Point p = e.GetPosition(element);
        double rx = Math.Clamp(p.X / element.ActualWidth, 0, 1) - 0.5;
        double ry = Math.Clamp(p.Y / element.ActualHeight, 0, 1) - 0.5;
        double force = Force(element);
        AssurerTransform(element, etat);
        Animer(etat.Cisaillement!, SkewTransform.AngleXProperty, rx * 6 * force, 90, element);
        Animer(etat.Cisaillement!, SkewTransform.AngleYProperty, -ry * 6 * force, 90, element);
        Animer(etat.Echelle!, ScaleTransform.ScaleXProperty, 1 + 0.02 * force, 90, element);
        Animer(etat.Echelle!, ScaleTransform.ScaleYProperty, 1 + 0.02 * force, 90, element);
    }

    // -----------------------------------------------------------------
    // Réglages effectifs
    // -----------------------------------------------------------------
    private static double DureeMs(FrameworkElement element)
    {
        double brut = GetAnimationDuration(element);
        if (!double.IsFinite(brut)) brut = 150;
        double facteurNiveau = AnimationManager.IntensityLevel switch
        {
            AnimationIntensityLevel.Subtil => 0.8,
            AnimationIntensityLevel.Marquant => 1.25,
            _ => 1.0
        };
        return Math.Clamp(brut * facteurNiveau, 0, 5000);
    }

    private static double Force(FrameworkElement element)
    {
        double brut = GetAnimationIntensity(element);
        if (!double.IsFinite(brut)) brut = 1;
        double niveau = AnimationManager.IntensityLevel switch
        {
            AnimationIntensityLevel.Subtil => 0.5,
            AnimationIntensityLevel.Marquant => 1.6,
            _ => 1.0
        };
        return Math.Clamp(brut, 0, 4) * niveau;
    }

    private static IEasingFunction? Easing(FrameworkElement element) =>
        (GetAnimationEasing(element)?.Trim()) switch
        {
            "Linear" => null,
            "EaseIn" => new CubicEase { EasingMode = EasingMode.EaseIn },
            "EaseInOut" => new CubicEase { EasingMode = EasingMode.EaseInOut },
            "Bounce" => new BounceEase { EasingMode = EasingMode.EaseOut, Bounces = 3, Bounciness = 2 },
            "Elastic" => new ElasticEase { EasingMode = EasingMode.EaseOut, Oscillations = 2, Springiness = 4 },
            _ => new CubicEase { EasingMode = EasingMode.EaseOut }
        };

    // -----------------------------------------------------------------
    // Transform partagé : le transform du consommateur est conservé
    // en tête de groupe, les nôtres suivent ; origine 0.5,0.5
    // pendant l'animation, restaurée à l'arrêt.
    // -----------------------------------------------------------------
    private static void AssurerTransform(FrameworkElement element, Etat etat)
    {
        if (etat.Groupe != null && ReferenceEquals(element.RenderTransform, etat.Groupe)) return;
        etat.Echelle = new ScaleTransform(1, 1);
        etat.Translation = new TranslateTransform(0, 0);
        etat.Rotation = new RotateTransform(0);
        etat.Cisaillement = new SkewTransform(0, 0);
        etat.TransformAvant = element.RenderTransform;
        var groupe = new TransformGroup();
        if (etat.TransformAvant != null && etat.TransformAvant != Transform.Identity)
            groupe.Children.Add(etat.TransformAvant);
        groupe.Children.Add(etat.Echelle);
        groupe.Children.Add(etat.Rotation);
        groupe.Children.Add(etat.Cisaillement);
        groupe.Children.Add(etat.Translation);
        etat.Groupe = groupe;
        if (!etat.OriginePosee)
        {
            etat.OrigineAvant = element.RenderTransformOrigin;
            etat.OriginePosee = true;
        }
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        element.RenderTransform = groupe;
    }

    private static double OpaciteBase(FrameworkElement element, Etat etat)
    {
        etat.OpaciteBase ??= element.Opacity;
        return etat.OpaciteBase.Value;
    }

    private static void Animer(DependencyObject cible, DependencyProperty propriete,
        double vers, double dureeMs, FrameworkElement element, IEasingFunction? easing = null,
        bool nettoyerFin = false)
    {
        Etat etat = EtatDe(element);
        var anim = new DoubleAnimation
        {
            To = vers,
            Duration = new Duration(TimeSpan.FromMilliseconds(Math.Max(1, dureeMs))),
            EasingFunction = easing ?? Easing(element),
            FillBehavior = FillBehavior.HoldEnd
        };
        etat.Actives++;
        anim.Completed += (_, _) =>
        {
            etat.Actives = Math.Max(0, etat.Actives - 1);
            if (nettoyerFin && cible is UIElement ui)
                ui.BeginAnimation(propriete, null);
        };
        if (cible is UIElement uiElement)
            uiElement.BeginAnimation(propriete, anim, HandoffBehavior.SnapshotAndReplace);
        else if (cible is Animatable animatable)
            animatable.BeginAnimation(propriete, anim, HandoffBehavior.SnapshotAndReplace);
    }

    private static void Cles(DependencyObject cible, DependencyProperty propriete,
        FrameworkElement element, double dureeMs, params (double Temps, double Valeur)[] cles)
        => ClesDelai(cible, propriete, element, dureeMs, 0, cles);

    private static void ClesDelai(DependencyObject cible, DependencyProperty propriete,
        FrameworkElement element, double dureeMs, double delaiMs,
        params (double Temps, double Valeur)[] cles)
    {
        Etat etat = EtatDe(element);
        var anim = new DoubleAnimationUsingKeyFrames
        {
            Duration = new Duration(TimeSpan.FromMilliseconds(Math.Max(1, dureeMs))),
            BeginTime = TimeSpan.FromMilliseconds(Math.Max(0, delaiMs)),
            FillBehavior = FillBehavior.HoldEnd
        };
        foreach ((double temps, double valeur) in cles)
            anim.KeyFrames.Add(new EasingDoubleKeyFrame(valeur,
                KeyTime.FromPercent(Math.Clamp(temps, 0, 1)),
                new CubicEase { EasingMode = EasingMode.EaseOut }));
        etat.Actives++;
        anim.Completed += (_, _) => etat.Actives = Math.Max(0, etat.Actives - 1);
        if (cible is UIElement ui)
            ui.BeginAnimation(propriete, anim, HandoffBehavior.SnapshotAndReplace);
        else if (cible is Animatable a)
            a.BeginAnimation(propriete, anim, HandoffBehavior.SnapshotAndReplace);
    }

    // -----------------------------------------------------------------
    // Adorners (Ripple / Glow / Ring / Underline / Brighten / reflet)
    // -----------------------------------------------------------------
    private sealed class AdornerAnimation : Adorner
    {
        private readonly UIElement _enfant;
        public AdornerAnimation(UIElement adorned, UIElement enfant) : base(adorned)
        {
            _enfant = enfant;
            IsHitTestVisible = false;
            Clip = new RectangleGeometry(new Rect(0, 0,
                Math.Max(1, (adorned as FrameworkElement)?.ActualWidth ?? 1),
                Math.Max(1, (adorned as FrameworkElement)?.ActualHeight ?? 1)));
        }
        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => _enfant;
        protected override Size MeasureOverride(Size constraint)
        {
            _enfant.Measure(constraint);
            return constraint;
        }
        protected override Size ArrangeOverride(Size finalSize)
        {
            _enfant.Arrange(new Rect(finalSize));
            return finalSize;
        }
    }

    private static Brush PinceauAccent(FrameworkElement element)
    {
        try
        {
            if (element.TryFindResource("ThemeAccent") is Brush accent) return accent;
        }
        catch { /* ressource hostile : repli ci-dessous */ }
        return element is Control c && c.Foreground != null ? c.Foreground : Brushes.DodgerBlue;
    }

    private static AdornerAnimation? PoserAdorner(FrameworkElement element, UIElement enfant)
    {
        try
        {
            AdornerLayer? couche = AdornerLayer.GetAdornerLayer(element);
            if (couche == null) return null;
            var adorner = new AdornerAnimation(element, enfant);
            couche.Add(adorner);
            Etat etat = EtatDe(element);
            etat.Couche = couche;
            etat.Adorners.Add(adorner);
            return adorner;
        }
        catch { return null; }
    }

    private static void RetirerAdorner(FrameworkElement element, Adorner adorner)
    {
        Etat etat = EtatDe(element);
        try { etat.Couche?.Remove(adorner); } catch { /* déjà retiré */ }
        etat.Adorners.Remove(adorner);
    }

    private static void AdornerEphemere(FrameworkElement element, UIElement enfant,
        Action<UIElement> animer, double dureeMs)
    {
        AdornerAnimation? adorner = PoserAdorner(element, enfant);
        if (adorner == null) return;
        Etat etat = EtatDe(element);
        etat.Actives++;
        var minuteur = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(Math.Max(1, dureeMs) + 30)
        };
        minuteur.Tick += (_, _) =>
        {
            minuteur.Stop();
            etat.Actives = Math.Max(0, etat.Actives - 1);
            RetirerAdorner(element, adorner);
        };
        animer(enfant);
        minuteur.Start();
    }

    private static void Ripple(FrameworkElement element, Point? origine, double duree, double force)
    {
        double w = Math.Max(1, element.ActualWidth), h = Math.Max(1, element.ActualHeight);
        Point centre = origine ?? new Point(w / 2, h / 2);
        double rayon = Math.Sqrt(w * w + h * h) * (0.75 + 0.25 * Math.Min(force, 2));
        var pinceau = PinceauAccent(element).CloneCurrentValue();
        pinceau.Opacity = 0.35;
        var echelle = new ScaleTransform(0, 0);
        var ellipse = new Ellipse
        {
            Width = rayon * 2, Height = rayon * 2, Fill = pinceau,
            RenderTransform = echelle, RenderTransformOrigin = new Point(0.5, 0.5),
            IsHitTestVisible = false
        };
        var toile = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        System.Windows.Controls.Canvas.SetLeft(ellipse, centre.X - rayon);
        System.Windows.Controls.Canvas.SetTop(ellipse, centre.Y - rayon);
        toile.Children.Add(ellipse);
        AdornerEphemere(element, toile, _ =>
        {
            Animer(echelle, ScaleTransform.ScaleXProperty, 1, duree * 1.8, element);
            Animer(echelle, ScaleTransform.ScaleYProperty, 1, duree * 1.8, element);
            Animer(ellipse, UIElement.OpacityProperty, 0, duree * 1.8, element);
        }, duree * 1.8);
    }

    private static void Halo(FrameworkElement element, double duree, double force, bool anneau)
    {
        var pinceau = PinceauAccent(element).CloneCurrentValue();
        var bord = new System.Windows.Controls.Border
        {
            BorderBrush = pinceau,
            BorderThickness = new Thickness(anneau ? 2 : 3),
            CornerRadius = new CornerRadius(6),
            Margin = new Thickness(anneau ? -3 : -2),
            Opacity = 0,
            IsHitTestVisible = false,
            Effect = anneau ? null : new System.Windows.Media.Effects.BlurEffect { Radius = 6 * force }
        };
        AdornerEphemere(element, bord, _ =>
        {
            Cles(bord, UIElement.OpacityProperty, element, duree * 2,
                (0, 0), (0.35, Math.Min(1, 0.85 * force)), (1, 0));
        }, duree * 2);
    }

    private static void Souligner(FrameworkElement element, double duree, double force)
    {
        var barre = new Rectangle
        {
            Height = 2 + force, Fill = PinceauAccent(element),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Width = Math.Max(1, element.ActualWidth),
            RenderTransform = new ScaleTransform(0, 1),
            RenderTransformOrigin = new Point(0, 0.5),
            IsHitTestVisible = false
        };
        var grille = new System.Windows.Controls.Grid { IsHitTestVisible = false };
        grille.Children.Add(barre);
        AdornerEphemere(element, grille, _ =>
        {
            Animer((ScaleTransform)barre.RenderTransform, ScaleTransform.ScaleXProperty, 1, duree, element);
            Cles(barre, UIElement.OpacityProperty, element, duree * 2.2,
                (0, 1), (0.6, 1), (1, 0));
        }, duree * 2.2);
    }

    private static void Eclaircir(FrameworkElement element, double duree, double force)
    {
        var voile = new Rectangle
        {
            Fill = Brushes.White, Opacity = 0, IsHitTestVisible = false
        };
        AdornerEphemere(element, voile, _ =>
        {
            Cles(voile, UIElement.OpacityProperty, element, duree * 2,
                (0, 0), (0.4, Math.Min(0.5, 0.22 * force)), (1, 0));
        }, duree * 2);
    }

    private static void Reflet(FrameworkElement element, double duree, double force)
    {
        var degrade = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0), EndPoint = new Point(1, 0)
        };
        degrade.GradientStops.Add(new GradientStop(Colors.Transparent, 0));
        degrade.GradientStops.Add(new GradientStop(
            Color.FromArgb((byte)Math.Clamp(90 * force, 0, 200), 255, 255, 255), 0.5));
        degrade.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
        double w = Math.Max(1, element.ActualWidth);
        var voile = new Rectangle
        {
            Fill = degrade, Width = w * 0.6,
            HorizontalAlignment = HorizontalAlignment.Left,
            RenderTransform = new TranslateTransform(-w * 0.7, 0),
            IsHitTestVisible = false
        };
        var grille = new System.Windows.Controls.Grid { IsHitTestVisible = false };
        grille.Children.Add(voile);
        AdornerEphemere(element, grille, _ =>
        {
            Animer((TranslateTransform)voile.RenderTransform,
                TranslateTransform.XProperty, w * 1.1, duree * 2.4, element);
        }, duree * 2.4);
    }

    // -----------------------------------------------------------------
    // Parties de template des signatures (recherche bornée, gardée)
    // -----------------------------------------------------------------
    private static FrameworkElement? Partie(FrameworkElement racine, string nom)
    {
        try
        {
            var pile = new Stack<DependencyObject>();
            pile.Push(racine);
            int budget = 400;
            while (pile.Count > 0 && budget-- > 0)
            {
                DependencyObject courant = pile.Pop();
                if (courant is FrameworkElement fe && fe.Name == nom && !ReferenceEquals(fe, racine))
                    return fe;
                int enfants = VisualTreeHelper.GetChildrenCount(courant);
                for (int i = enfants - 1; i >= 0; i--)
                    pile.Push(VisualTreeHelper.GetChild(courant, i));
            }
        }
        catch { /* arbre hostile ou détaché : pas de signature */ }
        return null;
    }

    private static (ScaleTransform, TranslateTransform) TransformPartie(FrameworkElement partie, Point origine)
    {
        if (partie.RenderTransform is TransformGroup groupe
            && groupe.Children.OfType<ScaleTransform>().FirstOrDefault() is { } e0
            && groupe.Children.OfType<TranslateTransform>().FirstOrDefault() is { } t0
            && groupe.Children.Count == 2)
            return (e0, t0);
        var echelle = new ScaleTransform(1, 1);
        var translation = new TranslateTransform(0, 0);
        var nouveau = new TransformGroup();
        if (partie.RenderTransform != null && partie.RenderTransform != Transform.Identity)
            nouveau.Children.Add(partie.RenderTransform);
        nouveau.Children.Add(echelle);
        nouveau.Children.Add(translation);
        partie.RenderTransformOrigin = origine;
        partie.RenderTransform = nouveau;
        return (echelle, translation);
    }

    // Signature CheckBox : crochet dessiné progressivement
    // (trait en adorner, dash animé) + rebond de la case + mini onde.
    private static void Crochet(FrameworkElement element, double duree, double force)
    {
        FrameworkElement? boite = Partie(element, "PART_CheckBoxBorder");
        FrameworkElement? marque = Partie(element, "PART_OptionMark");
        bool coche = element is ToggleButton b && b.IsChecked == true;
        if (boite == null || !coche)
        {
            // Décoché / indéterminé / template étranger : petit Pop.
            AssurerTransform(element, EtatDe(element));
            Etat et = EtatDe(element);
            Cles(et.Echelle!, ScaleTransform.ScaleXProperty, element, duree,
                (0, 1), (0.4, 1 - 0.04 * force), (1, 1));
            Cles(et.Echelle!, ScaleTransform.ScaleYProperty, element, duree,
                (0, 1), (0.4, 1 - 0.04 * force), (1, 1));
            return;
        }
        Point coin;
        try { coin = boite.TranslatePoint(new Point(0, 0), element); }
        catch { coin = new Point(0, 0); }
        double cote = Math.Max(8, boite.ActualWidth);
        double epaisseur = Math.Max(2, cote * 0.16);
        var p1 = new Point(coin.X + cote * 0.22, coin.Y + cote * 0.55);
        var p2 = new Point(coin.X + cote * 0.43, coin.Y + cote * 0.76);
        var p3 = new Point(coin.X + cote * 0.80, coin.Y + cote * 0.26);
        double longueur = (p2 - p1).Length + (p3 - p2).Length;
        double dash = Math.Max(1, longueur / epaisseur);
        Brush trait = element is CheckBoxCustom cb ? cb.CheckColor : PinceauAccent(element);
        var chemin = new Path
        {
            Data = new PathGeometry(new[]
            {
                new PathFigure(p1, new PathSegment[]
                {
                    new LineSegment(p2, true), new LineSegment(p3, true)
                }, false)
            }),
            Stroke = trait, StrokeThickness = epaisseur,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeDashArray = new DoubleCollection { dash, dash },
            StrokeDashOffset = dash,
            IsHitTestVisible = false
        };
        var toile = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        toile.Children.Add(chemin);
        if (marque != null)
            Animer(marque, UIElement.OpacityProperty, 0, 1, element);
        AdornerEphemere(element, toile, _ =>
        {
            Animer(chemin, Shape.StrokeDashOffsetProperty, 0, duree * 1.4, element);
        }, duree * 1.4);
        // La marque du template réapparaît à la fin du tracé.
        var minuteur = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(duree * 1.4 + 20)
        };
        minuteur.Tick += (_, _) =>
        {
            minuteur.Stop();
            if (marque != null) marque.BeginAnimation(UIElement.OpacityProperty, null);
        };
        minuteur.Start();
        (ScaleTransform echelleBoite, _) = TransformPartie(boite, new Point(0.5, 0.5));
        Cles(echelleBoite, ScaleTransform.ScaleXProperty, element, duree * 1.6,
            (0, 1), (0.45, 1 + 0.14 * force), (0.75, 1 - 0.05 * force), (1, 1));
        Cles(echelleBoite, ScaleTransform.ScaleYProperty, element, duree * 1.6,
            (0, 1), (0.45, 1 + 0.14 * force), (0.75, 1 - 0.05 * force), (1, 1));
        Ripple(element, new Point(coin.X + cote / 2, coin.Y + cote / 2), duree * 0.8, force * 0.6);
    }

    // Signature ToggleSwitch : la pastille s'étire comme une
    // goutte pendant le glissement (marge animée par le contrôle,
    // 150 ms) puis se reforme.
    private static void Goutte(FrameworkElement element, double duree, double force)
    {
        FrameworkElement? pastille = Partie(element, "PART_Thumb");
        if (pastille == null) return;
        (ScaleTransform echelle, _) = TransformPartie(pastille, new Point(0.5, 0.5));
        Cles(echelle, ScaleTransform.ScaleXProperty, element, duree,
            (0, 1), (0.45, 1 + 0.38 * force), (1, 1));
        Cles(echelle, ScaleTransform.ScaleYProperty, element, duree,
            (0, 1), (0.45, Math.Max(0.5, 1 - 0.20 * force)), (1, 1));
    }

    // Signature Expander : dépliage élastique (échelle Y +
    // translation + opacité du contenu, léger dépassement),
    // aucun layout. Repli : petit rebond de l'en-tête.
    private static void Depliage(FrameworkElement element, double duree, double force)
    {
        bool deplie = element is ExpanderCustom ex && ex.IsExpanded;
        FrameworkElement? contenu = Partie(element, "PART_ContentHost");
        if (!deplie || contenu == null)
        {
            AssurerTransform(element, EtatDe(element));
            Etat et = EtatDe(element);
            Cles(et.Echelle!, ScaleTransform.ScaleYProperty, element, duree,
                (0, 1), (0.4, 1 - 0.03 * force), (1, 1));
            return;
        }
        bool versHaut = element is ExpanderCustom e2 && e2.ExpandDirection == ExpandDirection.Up;
        (ScaleTransform echelle, TranslateTransform translation) =
            TransformPartie(contenu, new Point(0.5, versHaut ? 1 : 0));
        double signe = versHaut ? 1 : -1;
        Cles(echelle, ScaleTransform.ScaleYProperty, element, duree * 1.8,
            (0, Math.Max(0.6, 1 - 0.10 * force)), (0.65, 1 + 0.025 * force), (1, 1));
        Cles(translation, TranslateTransform.YProperty, element, duree * 1.8,
            (0, signe * 8 * force), (0.65, -signe * 2 * force), (1, 0));
        Cles(contenu, UIElement.OpacityProperty, element, duree * 1.8,
            (0, 0.25), (1, 1));
    }


    // -----------------------------------------------------------------
    // Signatures vague 2 (v0.2.1) — transform/opacité/adorner
    // seulement, aucun layout, repli Pop si le template est étranger.
    // -----------------------------------------------------------------
    private static List<FrameworkElement> Enfants(FrameworkElement? panneau)
    {
        var liste = new List<FrameworkElement>();
        try
        {
            if (panneau is Panel p)
                foreach (UIElement enfant in p.Children)
                    if (enfant is FrameworkElement fe) liste.Add(fe);
            else if (panneau != null)
            {
                int n = VisualTreeHelper.GetChildrenCount(panneau);
                for (int i = 0; i < n; i++)
                    if (VisualTreeHelper.GetChild(panneau, i) is FrameworkElement enfantVisuel)
                        liste.Add(enfantVisuel);
            }
        }
        catch { /* arbre hostile : liste partielle */ }
        return liste;
    }

    private static void PopPartie(FrameworkElement element, FrameworkElement partie,
        double duree, double force, double delai = 0, double amplitude = 0.16)
    {
        (ScaleTransform echelle, _) = TransformPartie(partie, new Point(0.5, 0.5));
        ClesDelai(echelle, ScaleTransform.ScaleXProperty, element, duree, delai,
            (0, 1), (0.45, 1 + amplitude * force), (1, 1));
        ClesDelai(echelle, ScaleTransform.ScaleYProperty, element, duree, delai,
            (0, 1), (0.45, 1 + amplitude * force), (1, 1));
    }

    private static void PopRepli(FrameworkElement element, double duree, double force)
    {
        AssurerTransform(element, EtatDe(element));
        Etat et = EtatDe(element);
        Cles(et.Echelle!, ScaleTransform.ScaleXProperty, element, duree,
            (0, 1), (0.45, 1 + 0.07 * force), (1, 1));
        Cles(et.Echelle!, ScaleTransform.ScaleYProperty, element, duree,
            (0, 1), (0.45, 1 + 0.07 * force), (1, 1));
    }

    // RadioButton : le point grandit avec dépassement + anneau qui
    // s'éloigne de la pastille. Décoché : petit rétrécissement.
    private static void AnneauRadio(FrameworkElement element, double duree, double force)
    {
        FrameworkElement? bord = Partie(element, "PART_RadioBorder");
        FrameworkElement? point = Partie(element, "PART_OptionDot");
        bool coche = element is ToggleButton b && b.IsChecked == true;
        if (bord == null) { PopRepli(element, duree, force); return; }
        if (point != null)
        {
            (ScaleTransform echelle, _) = TransformPartie(point, new Point(0.5, 0.5));
            if (coche)
            {
                Cles(echelle, ScaleTransform.ScaleXProperty, element, duree * 1.5,
                    (0, 0.1), (0.6, 1 + 0.35 * force), (1, 1));
                Cles(echelle, ScaleTransform.ScaleYProperty, element, duree * 1.5,
                    (0, 0.1), (0.6, 1 + 0.35 * force), (1, 1));
            }
            else
            {
                Cles(echelle, ScaleTransform.ScaleXProperty, element, duree,
                    (0, 1), (0.5, Math.Max(0.6, 1 - 0.18 * force)), (1, 1));
                Cles(echelle, ScaleTransform.ScaleYProperty, element, duree,
                    (0, 1), (0.5, Math.Max(0.6, 1 - 0.18 * force)), (1, 1));
            }
        }
        if (!coche) return;
        Point coin;
        try { coin = bord.TranslatePoint(new Point(0, 0), element); }
        catch { coin = new Point(0, 0); }
        double cote = Math.Max(10, bord.ActualWidth);
        var anneau = new Ellipse
        {
            Width = cote, Height = cote,
            Stroke = PinceauAccent(element), StrokeThickness = 2,
            RenderTransform = new ScaleTransform(1, 1),
            RenderTransformOrigin = new Point(0.5, 0.5),
            IsHitTestVisible = false
        };
        var toile = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        System.Windows.Controls.Canvas.SetLeft(anneau, coin.X);
        System.Windows.Controls.Canvas.SetTop(anneau, coin.Y);
        toile.Children.Add(anneau);
        AdornerEphemere(element, toile, _ =>
        {
            double cible = 1 + 0.9 * force;
            Animer((ScaleTransform)anneau.RenderTransform, ScaleTransform.ScaleXProperty, cible, duree * 1.8, element);
            Animer((ScaleTransform)anneau.RenderTransform, ScaleTransform.ScaleYProperty, cible, duree * 1.8, element);
            Animer(anneau, UIElement.OpacityProperty, 0, duree * 1.8, element);
        }, duree * 1.8);
    }

    // Rating : étoiles en cascade une par une + éclat (mini onde).
    private static void CascadeEtoiles(FrameworkElement element, double duree, double force)
    {
        List<FrameworkElement> etoiles = Enfants(Partie(element, "PART_StarsPanel"));
        if (etoiles.Count == 0) { PopRepli(element, duree, force); return; }
        double pas = duree * 0.45;
        for (int i = 0; i < etoiles.Count; i++)
            PopPartie(element, etoiles[i], duree * 1.3, force, i * pas, 0.30);
        Ripple(element, null, duree * 0.9, force * 0.7);
    }

    // Toast : entrée rebond + titre/icône qui pop. Ne touche ni
    // ZIndex, ni span, ni hit-test (transform/opacité seulement).
    private static void RebondToast(FrameworkElement element, double duree, double force)
    {
        AssurerTransform(element, EtatDe(element));
        Etat et = EtatDe(element);
        Cles(et.Translation!, TranslateTransform.YProperty, element, duree * 2.2,
            (0, 26 * force), (0.55, -6 * force), (0.78, 3 * force), (1, 0));
        Cles(et.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 2.2,
            (0, Math.Max(0.7, 1 - 0.06 * force)), (0.6, 1 + 0.025 * force), (1, 1));
        Cles(et.Echelle!, ScaleTransform.ScaleYProperty, element, duree * 2.2,
            (0, Math.Max(0.7, 1 - 0.06 * force)), (0.6, 1 + 0.025 * force), (1, 1));
        Cles(element, UIElement.OpacityProperty, element, duree * 1.2,
            (0, 0), (1, OpaciteBase(element, et)));
        FrameworkElement? titre = Partie(element, "PART_TitleText");
        if (titre != null) PopPartie(element, titre, duree * 1.4, force, duree * 0.35, 0.22);
    }

    // TabControl : contenu glisse latéralement dans le sens du
    // changement + en-tête sélectionné qui pop (indicateur).
    private static void GlisseOnglet(FrameworkElement element, double duree, double force)
    {
        int sens = EtatDe(element).Sens >= 0 ? 1 : -1;
        FrameworkElement? contenu = Partie(element, "PART_SelectedContentHost");
        if (contenu == null) { PopRepli(element, duree, force); return; }
        (_, TranslateTransform translation) = TransformPartie(contenu, new Point(0.5, 0.5));
        Cles(translation, TranslateTransform.XProperty, element, duree * 1.6,
            (0, sens * 38 * force), (1, 0));
        Cles(contenu, UIElement.OpacityProperty, element, duree * 1.6,
            (0, 0.15), (1, 1));
        if (element is TabControlCustom onglets)
        {
            List<FrameworkElement> entetes = Enfants(Partie(element, "PART_TabPanel"));
            int index = onglets.SelectedIndex;
            if (index >= 0 && index < entetes.Count)
                PopPartie(element, entetes[index], duree * 1.3, force, 0, 0.10);
        }
    }

    // Popups : dépliage depuis le bouton (échelle Y origine haut +
    // translation + opacité sur l'enfant du Popup, aucun layout).
    private static void DepliePopup(FrameworkElement element, double duree, double force)
    {
        FrameworkElement? enfant = null;
        foreach (string nom in new[] { "PART_Popup", "PART_CalendarPopup", "PART_TimePopup", "PART_SuggestionPopup" })
        {
            if (Partie(element, nom) is System.Windows.Controls.Primitives.Popup popup
                && popup.Child is FrameworkElement fe)
            { enfant = fe; break; }
        }
        if (enfant == null) { PopRepli(element, duree, force); return; }
        (ScaleTransform echelle, TranslateTransform translation) =
            TransformPartie(enfant, new Point(0.5, 0));
        Cles(echelle, ScaleTransform.ScaleYProperty, element, duree * 1.6,
            (0, Math.Max(0.55, 1 - 0.28 * force)), (0.7, 1 + 0.02 * force), (1, 1));
        Cles(echelle, ScaleTransform.ScaleXProperty, element, duree * 1.6,
            (0, Math.Max(0.8, 1 - 0.08 * force)), (1, 1));
        Cles(translation, TranslateTransform.YProperty, element, duree * 1.6,
            (0, -8 * force), (1, 0));
        Cles(enfant, UIElement.OpacityProperty, element, duree * 1.6,
            (0, 0.2), (1, 1));
    }

    // ProgressBar : choix documenté = rayures défilantes dans le
    // remplissage (adorner clippé à la barre) + tête liquide qui
    // pulse au bout. Aucun layout, aucun plafond d'images.
    private static void VagueLiquide(FrameworkElement element, double duree, double force)
    {
        double w = Math.Max(1, element.ActualWidth), h = Math.Max(1, element.ActualHeight);
        var toile = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        var pinceau = PinceauAccent(element).CloneCurrentValue();
        pinceau.Opacity = 0.45;
        double pas = Math.Max(14, h * 1.6);
        var groupe = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        for (double x = -pas * 2; x < w + pas * 2; x += pas)
        {
            var rayure = new Rectangle
            {
                Width = pas * 0.45, Height = h * 2.2, Fill = pinceau,
                RenderTransform = new RotateTransform(24),
                IsHitTestVisible = false
            };
            System.Windows.Controls.Canvas.SetLeft(rayure, x);
            System.Windows.Controls.Canvas.SetTop(rayure, -h * 0.6);
            groupe.Children.Add(rayure);
        }
        groupe.RenderTransform = new TranslateTransform(-pas, 0);
        toile.Children.Add(groupe);
        FrameworkElement? remplissage = Partie(element, "PART_FillBorder");
        double bout = remplissage != null && remplissage.ActualWidth > 0
            ? Math.Min(w, remplissage.ActualWidth) : w * 0.5;
        var tete = new Ellipse
        {
            Width = h * 1.15, Height = h * 1.15, Fill = PinceauAccent(element),
            RenderTransform = new ScaleTransform(1, 1),
            RenderTransformOrigin = new Point(0.5, 0.5),
            IsHitTestVisible = false
        };
        System.Windows.Controls.Canvas.SetLeft(tete, bout - h * 0.57);
        System.Windows.Controls.Canvas.SetTop(tete, (h - h * 1.15) / 2);
        toile.Children.Add(tete);
        AdornerEphemere(element, toile, _ =>
        {
            Animer((TranslateTransform)groupe.RenderTransform,
                TranslateTransform.XProperty, pas, duree * 2.4, element,
                new SineEase { EasingMode = EasingMode.EaseInOut });
            Cles((ScaleTransform)tete.RenderTransform, ScaleTransform.ScaleXProperty, element, duree * 2.4,
                (0, 1), (0.5, 1 + 0.35 * force), (1, 1));
            Cles((ScaleTransform)tete.RenderTransform, ScaleTransform.ScaleYProperty, element, duree * 2.4,
                (0, 1), (0.5, 1 + 0.35 * force), (1, 1));
            Cles(toile, UIElement.OpacityProperty, element, duree * 2.4,
                (0, 1), (0.75, 1), (1, 0));
        }, duree * 2.4);
    }

    // CircularProgressBar : tête lumineuse + traînée en adorner.
    // Géométrie/alignement v0.1.89 intouchés, aucun plafond
    // d'images (leçon v0.1.90 : pas de DesiredFrameRate).
    private static void Comete(FrameworkElement element, double duree, double force)
    {
        double w = Math.Max(1, element.ActualWidth), h = Math.Max(1, element.ActualHeight);
        double centreX = w / 2, centreY = h / 2;
        double rayon = Math.Min(w, h) / 2 - 4;
        double fraction = 0.5, depart = -90;
        if (element is CircularProgressBarCustom circulaire)
        {
            double plage = circulaire.Maximum - circulaire.Minimum;
            if (double.IsFinite(plage) && plage > 0 && double.IsFinite(circulaire.Value))
                fraction = Math.Clamp((circulaire.Value - circulaire.Minimum) / plage, 0, 1);
            if (double.IsFinite(circulaire.StartAngle)) depart = circulaire.StartAngle;
        }
        double angleTete = (depart + fraction * 360) * Math.PI / 180;
        var toile = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        // Traînée : arc derrière la tête, fondu.
        double balayage = 55 * Math.Min(force, 2);
        double a0 = angleTete - balayage * Math.PI / 180;
        var p0 = new Point(centreX + rayon * Math.Cos(a0), centreY + rayon * Math.Sin(a0));
        var p1 = new Point(centreX + rayon * Math.Cos(angleTete), centreY + rayon * Math.Sin(angleTete));
        var trainee = new Path
        {
            Data = new PathGeometry(new[]
            {
                new PathFigure(p0, new PathSegment[]
                {
                    new ArcSegment(p1, new Size(rayon, rayon), 0, false,
                        SweepDirection.Clockwise, true)
                }, false)
            }),
            Stroke = PinceauAccent(element), StrokeThickness = 5,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Opacity = 0.55, IsHitTestVisible = false
        };
        toile.Children.Add(trainee);
        double diametre = Math.Max(8, Math.Min(w, h) * 0.14);
        var tete = new Ellipse
        {
            Width = diametre, Height = diametre, Fill = PinceauAccent(element),
            RenderTransform = new ScaleTransform(1, 1),
            RenderTransformOrigin = new Point(0.5, 0.5),
            Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 3 * force },
            IsHitTestVisible = false
        };
        System.Windows.Controls.Canvas.SetLeft(tete, p1.X - diametre / 2);
        System.Windows.Controls.Canvas.SetTop(tete, p1.Y - diametre / 2);
        toile.Children.Add(tete);
        AdornerEphemere(element, toile, _ =>
        {
            Cles((ScaleTransform)tete.RenderTransform, ScaleTransform.ScaleXProperty, element, duree * 2,
                (0, 0.6), (0.45, 1 + 0.45 * force), (1, 1));
            Cles((ScaleTransform)tete.RenderTransform, ScaleTransform.ScaleYProperty, element, duree * 2,
                (0, 0.6), (0.45, 1 + 0.45 * force), (1, 1));
            Cles(toile, UIElement.OpacityProperty, element, duree * 2,
                (0, 1), (0.7, 1), (1, 0));
        }, duree * 2);
    }

    // SegmentedControl : la pastille sélectionnée glisse depuis
    // l'ancien segment et s'étire, puis se reforme.
    private static void Pastille(FrameworkElement element, double duree, double force)
    {
        List<FrameworkElement> segments = Enfants(Partie(element, "PART_SegmentsPanel"));
        int index = element is SegmentedControlCustom seg ? seg.SelectedIndex : -1;
        if (segments.Count == 0 || index < 0 || index >= segments.Count)
        { PopRepli(element, duree, force); return; }
        int sens = EtatDe(element).Sens >= 0 ? 1 : -1;
        FrameworkElement actif = segments[index];
        (ScaleTransform echelle, TranslateTransform translation) =
            TransformPartie(actif, new Point(0.5, 0.5));
        Cles(translation, TranslateTransform.XProperty, element, duree * 1.6,
            (0, -sens * Math.Max(10, actif.ActualWidth * 0.45) * Math.Min(force, 1.6)), (1, 0));
        Cles(echelle, ScaleTransform.ScaleXProperty, element, duree * 1.6,
            (0, 1), (0.45, 1 + 0.16 * force), (1, 1));
        Cles(echelle, ScaleTransform.ScaleYProperty, element, duree * 1.6,
            (0, 1), (0.45, Math.Max(0.7, 1 - 0.08 * force)), (1, 1));
    }

    // Pagination : numéro actif pop, les autres glissent en cascade.
    private static void PageActive(FrameworkElement element, double duree, double force)
    {
        List<FrameworkElement> boutons = Enfants(Partie(element, "PART_ButtonsPanel"));
        if (boutons.Count == 0) { PopRepli(element, duree, force); return; }
        int sens = EtatDe(element).Sens >= 0 ? 1 : -1;
        string? actif = element is PaginationCustom pg
            ? pg.CurrentPage.ToString(System.Globalization.CultureInfo.InvariantCulture) : null;
        for (int i = 0; i < boutons.Count; i++)
        {
            string? texte = (boutons[i] as System.Windows.Controls.ContentControl)?.Content?.ToString();
            if (actif != null && texte == actif)
                PopPartie(element, boutons[i], duree * 1.5, force, 0, 0.24);
            else
            {
                (_, TranslateTransform translation) = TransformPartie(boutons[i], new Point(0.5, 0.5));
                ClesDelai(translation, TranslateTransform.XProperty, element, duree * 1.4,
                    i * duree * 0.12, (0, sens * 10 * force), (1, 0));
            }
        }
    }

    // TagBox : étiquette entrée pop ; sortie = les restantes se
    // resserrent (l'élément retiré n'existe déjà plus).
    private static void Etiquette(FrameworkElement element, double duree, double force)
    {
        List<FrameworkElement> enfants = Enfants(Partie(element, "PART_TagsPanel"));
        var etiquettes = enfants.Where(e => e is not System.Windows.Controls.TextBox).ToList();
        if (etiquettes.Count == 0) { PopRepli(element, duree, force); return; }
        if (EtatDe(element).Sens >= 0)
            PopPartie(element, etiquettes[^1], duree * 1.5, force, 0, 0.28);
        else
            for (int i = 0; i < etiquettes.Count; i++)
                PopPartie(element, etiquettes[i], duree, force, i * duree * 0.1, -0.12);
    }

    // SearchBox : loupe pivote + barre s'élargit au focus
    // (transform seulement, aucun layout). Tenue au focus.
    private static void Loupe(FrameworkElement element, double duree, double force, bool tenir)
    {
        FrameworkElement? image = Partie(element, "PART_SearchImage")
            ?? Partie(element, "PART_SearchButton");
        AssurerTransform(element, EtatDe(element));
        Etat et = EtatDe(element);
        if (tenir)
        {
            Animer(et.Echelle!, ScaleTransform.ScaleXProperty, 1 + 0.03 * force, duree, element);
            if (image != null)
            {
                (ScaleTransform echelle, _) = TransformPartie(image, new Point(0.5, 0.5));
                Animer(echelle, ScaleTransform.ScaleXProperty, 1 + 0.18 * force, duree, element);
                Animer(echelle, ScaleTransform.ScaleYProperty, 1 + 0.18 * force, duree, element);
            }
        }
        else
        {
            Cles(et.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 1.8,
                (0, 1), (0.5, 1 + 0.03 * force), (1, 1));
            if (image != null) PopPartie(element, image, duree * 1.8, force, 0, 0.22);
        }
        if (image != null)
        {
            // Rotation de la loupe via le groupe de la partie.
            if (image.RenderTransform is TransformGroup groupe)
            {
                var rotation = groupe.Children.OfType<RotateTransform>().FirstOrDefault();
                if (rotation == null)
                {
                    rotation = new RotateTransform(0);
                    groupe.Children.Add(rotation);
                }
                Cles(rotation, RotateTransform.AngleProperty, element, duree * 1.8,
                    (0, -22 * force), (0.6, 8 * force), (1, 0));
            }
        }
        Souligner(element, duree, force);
    }

    // Slider / RangeSlider : pouce(s) grossissent (survol tenu,
    // glisser, ou pop ponctuel).
    private static void Pouce(FrameworkElement element, double duree, double force, bool tenir)
    {
        var pouces = new List<FrameworkElement>();
        foreach (string nom in new[] { "PART_Thumb", "PART_LowerThumb", "PART_UpperThumb" })
            if (Partie(element, nom) is { } pouce) pouces.Add(pouce);
        if (pouces.Count == 0) { PopRepli(element, duree, force); return; }
        foreach (FrameworkElement pouce in pouces)
        {
            (ScaleTransform echelle, _) = TransformPartie(pouce, new Point(0.5, 0.5));
            if (tenir)
            {
                Animer(echelle, ScaleTransform.ScaleXProperty, 1 + 0.28 * force, duree, element);
                Animer(echelle, ScaleTransform.ScaleYProperty, 1 + 0.28 * force, duree, element);
            }
            else
            {
                Cles(echelle, ScaleTransform.ScaleXProperty, element, duree * 1.5,
                    (0, 1), (0.45, 1 + 0.28 * force), (1, 1));
                Cles(echelle, ScaleTransform.ScaleYProperty, element, duree * 1.5,
                    (0, 1), (0.45, 1 + 0.28 * force), (1, 1));
            }
        }
    }

    // -----------------------------------------------------------------
    // Lecture
    // -----------------------------------------------------------------
    internal static bool Play(FrameworkElement element, string? name, Point? origine, bool tenir = false)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(name)) return false;
        string nom = name.Trim();
        if (nom.Length > 64 || nom.Equals("None", StringComparison.OrdinalIgnoreCase)) return false;
        Attach(element);
        if (!Autorise(element)) return false;
        // Niveau 2 : un nom enregistré remplace la préfaite.
        if (AnimationRegistry.TryGet(nom, out var personnalisee) && personnalisee != null)
            return PlayCustom(element, personnalisee);
        string? canonique = Names.FirstOrDefault(
            n => n.Equals(nom, StringComparison.OrdinalIgnoreCase));
        if (canonique == null) return false;
        try
        {
            Jouer(element, canonique, origine, tenir);
            return true;
        }
        catch
        {
            // Le moteur ne laisse jamais une animation tuer l'hôte.
            return false;
        }
    }

    internal static bool PlayCustom(FrameworkElement element, Action<FrameworkElement, TimeSpan>? animation)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (animation == null) return false;
        Attach(element);
        if (!Autorise(element)) return false;
        Etat etat = EtatDe(element);
        etat.Actives++;
        try
        {
            animation(element, TimeSpan.FromMilliseconds(DureeMs(element)));
            return true;
        }
        catch
        {
            // Délégué hostile contenu : jamais propagé à l'hôte.
            return false;
        }
        finally
        {
            etat.Actives = Math.Max(0, etat.Actives - 1);
        }
    }

    private static void Jouer(FrameworkElement element, string nom, Point? origine, bool tenir)
    {
        Etat etat = EtatDe(element);
        double duree = DureeMs(element);
        double force = Force(element);
        double baseOpacite = OpaciteBase(element, etat);
        switch (nom)
        {
            case "Ripple":
                Ripple(element, origine, duree, force);
                if (element is ButtonCustom)
                {
                    // Signature Button : onde + enfoncement élastique.
                    AssurerTransform(element, etat);
                    Cles(etat.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 1.6,
                        (0, 1), (0.35, 1 - 0.045 * force), (0.7, 1 + 0.02 * force), (1, 1));
                    Cles(etat.Echelle!, ScaleTransform.ScaleYProperty, element, duree * 1.6,
                        (0, 1), (0.35, 1 - 0.045 * force), (0.7, 1 + 0.02 * force), (1, 1));
                }
                break;
            case "Glow": Halo(element, duree, force, anneau: false); break;
            case "Ring": Halo(element, duree, force, anneau: true); break;
            case "Underline": Souligner(element, duree, force); break;
            case "Brighten": Eclaircir(element, duree, force); break;
            case "CheckDraw": Crochet(element, duree, force); break;
            case "RadioRing": AnneauRadio(element, duree, force); break;
            case "StarCascade": CascadeEtoiles(element, duree, force); break;
            case "ToastBounce": RebondToast(element, duree, force); break;
            case "TabSlide": GlisseOnglet(element, duree, force); break;
            case "PopupUnfold": DepliePopup(element, duree, force); break;
            case "LiquidWave": VagueLiquide(element, duree, force); break;
            case "CometTrail": Comete(element, duree, force); break;
            case "PillSlide": Pastille(element, duree, force); break;
            case "PagePop": PageActive(element, duree, force); break;
            case "TagPop": Etiquette(element, duree, force); break;
            case "SearchFocus": Loupe(element, duree, force, tenir); break;
            case "ThumbGrow": Pouce(element, duree, force, tenir); break;
            case "FieldFocus":
                Souligner(element, duree, force);
                Halo(element, duree, force, anneau: false);
                break;
            case "Droplet": Goutte(element, duree, force); break;
            case "ElasticExpand": Depliage(element, duree, force); break;
            case "Tilt":
            case "TiltShine":
                AssurerTransform(element, etat);
                Animer(etat.Echelle!, ScaleTransform.ScaleXProperty, 1 + 0.02 * force, duree, element);
                Animer(etat.Echelle!, ScaleTransform.ScaleYProperty, 1 + 0.02 * force, duree, element);
                if (nom == "TiltShine") Reflet(element, duree, force);
                break;
            case "Fade":
                Cles(element, UIElement.OpacityProperty, element, duree,
                    (0, 0), (1, baseOpacite));
                break;
            case "FadeUp":
                AssurerTransform(element, etat);
                Cles(element, UIElement.OpacityProperty, element, duree,
                    (0, 0), (1, baseOpacite));
                Cles(etat.Translation!, TranslateTransform.YProperty, element, duree,
                    (0, 12 * force), (1, 0));
                break;
            case "SlideIn":
                AssurerTransform(element, etat);
                Cles(element, UIElement.OpacityProperty, element, duree,
                    (0, 0), (1, baseOpacite));
                Cles(etat.Translation!, TranslateTransform.XProperty, element, duree,
                    (0, -28 * force), (1, 0));
                break;
            case "ZoomIn":
                AssurerTransform(element, etat);
                Cles(element, UIElement.OpacityProperty, element, duree,
                    (0, 0), (1, baseOpacite));
                Cles(etat.Echelle!, ScaleTransform.ScaleXProperty, element, duree,
                    (0, Math.Max(0.5, 1 - 0.08 * force)), (1, 1));
                Cles(etat.Echelle!, ScaleTransform.ScaleYProperty, element, duree,
                    (0, Math.Max(0.5, 1 - 0.08 * force)), (1, 1));
                break;
            case "DropIn":
                AssurerTransform(element, etat);
                Cles(element, UIElement.OpacityProperty, element, duree,
                    (0, 0), (1, baseOpacite));
                Cles(etat.Translation!, TranslateTransform.YProperty, element, duree * 1.4,
                    (0, -22 * force), (0.7, 3 * force), (1, 0));
                break;
            case "Lift":
                AssurerTransform(element, etat);
                if (tenir)
                {
                    Animer(etat.Translation!, TranslateTransform.YProperty, -4 * force, duree, element);
                    Animer(etat.Echelle!, ScaleTransform.ScaleXProperty, 1 + 0.015 * force, duree, element);
                    Animer(etat.Echelle!, ScaleTransform.ScaleYProperty, 1 + 0.015 * force, duree, element);
                }
                else
                {
                    Cles(etat.Translation!, TranslateTransform.YProperty, element, duree * 2,
                        (0, 0), (0.5, -4 * force), (1, 0));
                }
                break;
            case "Scale":
                AssurerTransform(element, etat);
                if (tenir)
                {
                    Animer(etat.Echelle!, ScaleTransform.ScaleXProperty, 1 + 0.03 * force, duree, element);
                    Animer(etat.Echelle!, ScaleTransform.ScaleYProperty, 1 + 0.03 * force, duree, element);
                }
                else
                {
                    Cles(etat.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 2,
                        (0, 1), (0.5, 1 + 0.03 * force), (1, 1));
                    Cles(etat.Echelle!, ScaleTransform.ScaleYProperty, element, duree * 2,
                        (0, 1), (0.5, 1 + 0.03 * force), (1, 1));
                }
                break;
            case "Press":
                AssurerTransform(element, etat);
                Cles(etat.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 1.4,
                    (0, 1), (0.4, 1 - 0.035 * force), (1, 1));
                Cles(etat.Echelle!, ScaleTransform.ScaleYProperty, element, duree * 1.4,
                    (0, 1), (0.4, 1 - 0.035 * force), (1, 1));
                break;
            case "Pulse":
                AssurerTransform(element, etat);
                Cles(etat.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 2,
                    (0, 1), (0.35, 1 + 0.06 * force), (0.7, 1 - 0.02 * force), (1, 1));
                Cles(etat.Echelle!, ScaleTransform.ScaleYProperty, element, duree * 2,
                    (0, 1), (0.35, 1 + 0.06 * force), (0.7, 1 - 0.02 * force), (1, 1));
                break;
            case "Bounce":
                AssurerTransform(element, etat);
                Cles(etat.Translation!, TranslateTransform.YProperty, element, duree * 2.2,
                    (0, 0), (0.35, -10 * force), (0.6, 0), (0.8, -4 * force), (1, 0));
                break;
            case "Shake":
                AssurerTransform(element, etat);
                Cles(etat.Translation!, TranslateTransform.XProperty, element, duree * 2,
                    (0, 0), (0.2, -7 * force), (0.4, 7 * force),
                    (0.6, -5 * force), (0.8, 5 * force), (1, 0));
                break;
            case "Pop":
                AssurerTransform(element, etat);
                Cles(etat.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 1.6,
                    (0, 1), (0.45, 1 + 0.09 * force), (1, 1));
                Cles(etat.Echelle!, ScaleTransform.ScaleYProperty, element, duree * 1.6,
                    (0, 1), (0.45, 1 + 0.09 * force), (1, 1));
                break;
            case "Flip":
                AssurerTransform(element, etat);
                Cles(etat.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 2,
                    (0, 1), (0.5, 0.02), (1, 1));
                Cles(etat.Rotation!, RotateTransform.AngleProperty, element, duree * 2,
                    (0, 0), (0.5, 4 * force), (1, 0));
                break;
        }
    }

    // Fin de survol/focus : retour doux à l'identité depuis la
    // position actuelle (interruption propre).
    private static void Relacher(FrameworkElement element, string nom)
    {
        Etat etat = EtatDe(element);
        double duree = DureeMs(element);
        try
        {
            if (etat.Echelle != null)
            {
                Animer(etat.Echelle, ScaleTransform.ScaleXProperty, 1, duree, element);
                Animer(etat.Echelle, ScaleTransform.ScaleYProperty, 1, duree, element);
            }
            if (etat.Translation != null)
            {
                Animer(etat.Translation, TranslateTransform.XProperty, 0, duree, element);
                Animer(etat.Translation, TranslateTransform.YProperty, 0, duree, element);
            }
            if (etat.Cisaillement != null)
            {
                Animer(etat.Cisaillement, SkewTransform.AngleXProperty, 0, duree, element);
                Animer(etat.Cisaillement, SkewTransform.AngleYProperty, 0, duree, element);
            }
            if (etat.Rotation != null)
                Animer(etat.Rotation, RotateTransform.AngleProperty, 0, duree, element);
            // Parties tenues (ThumbGrow / SearchFocus) : retour doux.
            foreach (string nomPartie in new[]
                     { "PART_Thumb", "PART_LowerThumb", "PART_UpperThumb",
                       "PART_SearchImage", "PART_SearchButton" })
            {
                FrameworkElement? partie = Partie(element, nomPartie);
                if (partie?.RenderTransform is TransformGroup groupePartie)
                    foreach (Transform transform in groupePartie.Children)
                    {
                        if (transform is ScaleTransform echellePartie)
                        {
                            Animer(echellePartie, ScaleTransform.ScaleXProperty, 1, duree, element);
                            Animer(echellePartie, ScaleTransform.ScaleYProperty, 1, duree, element);
                        }
                        else if (transform is RotateTransform rotationPartie)
                            Animer(rotationPartie, RotateTransform.AngleProperty, 0, duree, element);
                    }
            }
        }
        catch { /* élément détaché : rien à relâcher */ }
    }

    internal static void Stop(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!Etats.TryGetValue(element, out Etat? etat)) return;
        try
        {
            etat.Echelle?.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            etat.Echelle?.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            etat.Translation?.BeginAnimation(TranslateTransform.XProperty, null);
            etat.Translation?.BeginAnimation(TranslateTransform.YProperty, null);
            etat.Rotation?.BeginAnimation(RotateTransform.AngleProperty, null);
            etat.Cisaillement?.BeginAnimation(SkewTransform.AngleXProperty, null);
            etat.Cisaillement?.BeginAnimation(SkewTransform.AngleYProperty, null);
            element.BeginAnimation(UIElement.OpacityProperty, null);
            if (etat.OpaciteBase != null && element.Opacity != etat.OpaciteBase.Value)
                element.Opacity = etat.OpaciteBase.Value;
            foreach (Adorner adorner in etat.Adorners.ToArray())
                RetirerAdorner(element, adorner);
            if (etat.Groupe != null && ReferenceEquals(element.RenderTransform, etat.Groupe))
            {
                element.RenderTransform = etat.TransformAvant ?? Transform.Identity;
                if (etat.OriginePosee) element.RenderTransformOrigin = etat.OrigineAvant;
                etat.Groupe = null;
                etat.OriginePosee = false;
            }
            etat.SurvolActif = null;
            etat.FocusActif = null;
            etat.Actives = 0;
        }
        catch { /* arrêt best-effort, jamais propagé */ }
    }

    internal static void StopAll()
    {
        List<WeakReference<FrameworkElement>> copie;
        lock (VerrouConnus) copie = Connus.ToList();
        foreach (WeakReference<FrameworkElement> r in copie)
            if (r.TryGetTarget(out FrameworkElement? e))
            {
                try { e.Dispatcher.Invoke(() => Stop(e)); } catch { /* fil mort */ }
            }
    }

    internal static bool IsAnimating(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return Etats.TryGetValue(element, out Etat? etat) && etat.Actives > 0;
    }
}
