// CustomObjectWPF — Animations (moteur partagé, v0.2.0 vague 1)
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
    /// disponible partout) + les signatures pilotes CheckDraw /
    /// Droplet / ElasticExpand / TiltShine.
    /// </summary>
    public static IReadOnlyList<string> Catalogue => Animations.Names;

    /// <summary>
    /// Branche le moteur sur un élément qui n'est pas un contrôle
    /// pilote (pour qu'EnableDefaults s'y applique). Les 5 pilotes
    /// se branchent tout seuls ; poser une propriété attachée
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
        "CheckDraw", "Droplet", "ElasticExpand", "TiltShine"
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

    private static string DefautPour(FrameworkElement element, string cle) => element switch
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
    {
        Etat etat = EtatDe(element);
        var anim = new DoubleAnimationUsingKeyFrames
        {
            Duration = new Duration(TimeSpan.FromMilliseconds(Math.Max(1, dureeMs))),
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
