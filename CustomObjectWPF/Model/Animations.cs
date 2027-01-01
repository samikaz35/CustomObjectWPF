// CustomObjectWPF — Animations (moteur partagé, v0.2.0 vague 1 +
// v0.2.0 vague 2 : généralisation à tous les contrôles)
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
// Corrections v0.2.5 (rapport Samuel, passe v0.2.4) : halo /
// anneau / voile / reflet suivent le CornerRadius reel du
// controle, focus immediat et sans halo persistant au clic,
// Brighten discret, couleur d'animation choisissable
// (AnimationBrush, opt-in), Droplet plus mou et ample,
// TiltShine borne a la boite, PopupUnfold sans ecrasement
// lateral, LiquidWave / CometTrail contrastees derivees de la
// couleur de remplissage, PillSlide coins pleins pendant le
// glissement, FieldFocus = anneau contour seul.
//
// Ajouts v0.2.4 (AnimationsAjouts.cs, classe partielle) :
// AnimatedText / AnimatedNumber (texte et chiffres, premiere
// pose directe, valeur finale posee tout de suite pour UIA),
// Magnetic (38e prefaite : bouton entier elastique, zone de
// clic qui suit le visuel deplace sans s'elargir, v0.2.7) et
// CursorSpotlight (halo sous le contenu +
// bordures illuminees, traverse les controles). Memes regles :
// opt-in seulement, animations reduites respectees, aucune
// exception exotique propagee a l'hote.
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
/// (v0.2.0, contrat corrigé rapport Samuel 2026-12-18). AUCUNE
/// animation n'est obligatoire ni par défaut : une signature ne
/// joue jamais sur un contrôle qui n'a reçu aucune propriété
/// d'animation volontaire. <c>EnableDefaults = true</c> ne fait
/// que compléter les moments non posés des contrôles que
/// l'utilisateur a déjà marqués (une propriété de moment,
/// CustomAnimation, ou AnimationEnabled = true) ; un contrôle
/// sans propriété ne bouge jamais, global allumé ou non. Une
/// exception posée sur un contrôle précis gagne toujours :
/// <c>Animations.AnimationEnabled="False"</c> ou un nom explicite
/// <c>"None"</c> sur le moment visé.
/// </summary>
public static class AnimationManager
{
    private static bool _enableDefaults;
    private static AnimationIntensityLevel _intensityLevel = AnimationIntensityLevel.Normal;

    /// <summary>
    /// Complète les moments non posés des seuls contrôles déjà
    /// marqués par une propriété d'animation volontaire (défaut
    /// false ; sans propriété posée, aucun effet, jamais). Le
    /// passer à false arrête immédiatement les animations en
    /// cours et restaure l'état de base.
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
        set => _intensityLevel = Compat.EnumDefini(value) ? value : AnimationIntensityLevel.Normal;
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
    /// SearchFocus / ThumbGrow / FieldFocus (v0.2.0) et
    /// RippleOut (v0.2.2 : variante de Ripple qui se propage
    /// hors du controle, bornee a son propre rayon ; nom a
    /// valider par Samuel) et Magnetic (v0.2.4, 38e prefaite :
    /// l'element entier suit le curseur en elastique au survol,
    /// zone de clic suivant le visuel (v0.2.7, decision
    /// Samuel : jamais elargie au-dela) ; distances 8 / 14 / 22 selon
    /// Subtil / Normal / Marquant, a intensite 1).
    /// </summary>
    public static IReadOnlyList<string> Catalogue => Animations.Names;

    /// <summary>
    /// Branche le moteur sur un élément qui n'est pas un contrôle
    /// de la librairie. Le branchement seul n'active rien : sans
    /// propriété d'animation volontaire, aucune animation. Tous
    /// les contrôles Custom se branchent tout seuls (v0.2.0) ;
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
        Compat.ThrowIfNull(animation);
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
/// Défaut null partout = aucune animation. Les défauts ne
/// complètent que les contrôles déjà marqués par une propriété
/// volontaire (moment posé, CustomAnimation ou
/// AnimationEnabled = true), et seulement si
/// AnimationManager.EnableDefaults est allumé — jamais un
/// contrôle sans propriété. La valeur explicite
/// "None" bloque le défaut global pour ce moment ; la propriété
/// AnimationEnabled = false bloque tout sur l'élément, = true
/// force les défauts/signature même sans EnableDefaults.
/// </summary>
public static partial class Animations
{
    internal static readonly string[] Names =
    {
        "Fade", "FadeUp", "SlideIn", "ZoomIn", "DropIn",
        "Lift", "Scale", "Glow", "Brighten", "Tilt",
        "Press", "Ripple", "RippleOut", "Pulse", "Bounce",
        "Ring", "Underline", "Shake", "Pop", "Flip",
        "CheckDraw", "Droplet", "ElasticExpand", "TiltShine",
        "RadioRing", "StarCascade", "ToastBounce", "TabSlide",
        "PopupUnfold", "LiquidWave", "CometTrail", "PillSlide",
        "PagePop", "TagPop", "SearchFocus", "ThumbGrow", "FieldFocus", "Magnetic"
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
    /// Pinceau des effets dessines (v0.2.5, opt-in) : Ripple,
    /// RippleOut, Glow, Ring, FieldFocus et soulignement.
    /// Defaut null = accent du theme courant. Poser un pinceau
    /// ne marque pas le controle (simple reglage, comme la
    /// duree) : aucune animation ne demarre sans propriete de
    /// moment volontaire. Un pinceau hostile est contenu
    /// (repli accent).
    /// </summary>
    public static readonly DependencyProperty AnimationBrushProperty =
        DependencyProperty.RegisterAttached("AnimationBrush", typeof(Brush),
            typeof(Animations), new PropertyMetadata(null, OnAttachedChanged));

    /// <summary>
    /// Fond des effets dessines (v0.2.7, opt-in, decision
    /// Samuel rapport v0.2.6) : Ripple, RippleOut et Ring
    /// sont un CONTOUR seul par defaut, fond transparent.
    /// Poser ce pinceau ajoute le fond ; sa couleur ET son
    /// alpha sont le reglage (alpha = opacite du fond,
    /// ex. #6600D1FF = fond cyan a 40 %). Defaut null =
    /// aucun fond. Simple reglage comme AnimationBrush :
    /// poser le pinceau ne marque pas le controle et ne
    /// demarre aucune animation. Pinceau hostile contenu
    /// (repli transparent).
    /// </summary>
    public static readonly DependencyProperty AnimationFillBrushProperty =
        DependencyProperty.RegisterAttached("AnimationFillBrush", typeof(Brush),
            typeof(Animations), new PropertyMetadata(null, OnAttachedChanged));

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
    /// <summary>AnimationBrush.</summary>
    public static Brush? GetAnimationBrush(FrameworkElement e) => (Brush?)e.GetValue(AnimationBrushProperty);
    /// <summary>AnimationBrush.</summary>
    public static void SetAnimationBrush(FrameworkElement e, Brush? v) => e.SetValue(AnimationBrushProperty, v);
    /// <summary>AnimationFillBrush (fond opt-in Ripple/Ring, null = transparent).</summary>
    public static Brush? GetAnimationFillBrush(FrameworkElement e) => (Brush?)e.GetValue(AnimationFillBrushProperty);
    /// <summary>AnimationFillBrush (fond opt-in Ripple/Ring, null = transparent).</summary>
    public static void SetAnimationFillBrush(FrameworkElement e, Brush? v) => e.SetValue(AnimationFillBrushProperty, v);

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
        // Focus obtenu a la souris (clic) ou au clavier (Tab) :
        // au clic le halo pulse puis s'efface, au clavier il
        // reste lisible (halo bleu persistant, rapport Samuel).
        public bool FocusParSouris;
        // Deux emplacements tenus (v0.2.2) : avant, un seul
        // adorner partage survol/focus, Brighten de survol
        // ecrasait FieldFocus des que les defauts etaient actifs.
        public Adorner? AdornerSurvol;
        public Adorner? AdornerFocus;
        public string? MomentEnCours;
        public int Sens = 1;
        public int DernierIndex = -1;
        public int IndexPrecedent = -1;
        // Suivis par image LiquidWave/CometTrail (v0.2.2) :
        // adorner unique reutilise, tete collee a la valeur.
        public double DerniereValeur = double.NaN;
        public Adorner? AdornerVague;
        public Action? SuiviVague;
        public Adorner? AdornerComete;
        public Action? SuiviComete;
        public long DernierPopupMs;
        // Generation PopupUnfold (v0.2.6) : chaque ouverture/
        // fermeture l'incremente, un BeginInvoke perime d'une
        // ouverture precedente ne rejoue plus sur la suivante
        // (glitch 2-3 popups, rapport Samuel v0.2.5).
        public int GenerationPopup;
        public int GenerationFocus;
        // Tilt/TiltShine (v0.2.2) : cible souris + reflet tenu
        // pilote par le meme lissage par image.
        public double CibleRx;
        public double CibleRy;
        public bool SuiviTilt;
        public TranslateTransform? RefletTenu;
        public double RefletLargeur;
        // Grille + voile du reflet TiltShine tenu (v0.2.7) :
        // clip arrondi et hauteur recales si la carte change
        // de taille pendant le survol (coins qui ne suivaient
        // plus la bordure, rapport Samuel v0.2.6).
        public System.Windows.Controls.Grid? RefletGrille;
        public Rectangle? RefletVoile;
        // Entrance differee jusqu'a visible (v0.2.2).
        public bool EntreeMasquee;
        public bool AttenteVisible;
        public readonly List<Adorner> Adorners = new();
        public AdornerLayer? Couche;
    }

    private static readonly ConditionalWeakTable<FrameworkElement, Etat> Etats = new();
    private static readonly List<WeakReference<FrameworkElement>> Connus = new();
    private static readonly object VerrouConnus = new();

    private static Etat EtatDe(FrameworkElement e) => Etats.GetOrCreateValue(e);

    private static void OnAttachedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;
        Attach(element);
        // Propriété posée pendant que la souris est déjà dessus ou
        // que le focus est déjà dedans (catalogue vitrine : Tilt
        // « 1 fois sur 10 », FocusAnimation « mort ») : MouseEnter /
        // GotKeyboardFocus ne se redéclenchent pas, on joue le
        // moment tout de suite si l'état est déjà là.
        try
        {
            if (e.Property == AnimationBrushProperty
                || e.Property == AnimationFillBrushProperty)
            {
                // Pinceau change pendant qu'un effet de focus est
                // tenu (anneau/halo affiche) : sans rejeu, l'ancien
                // pinceau reste a l'ecran jusqu'au prochain focus
                // (CI416 ANIM-62, retour au sain inexact).
                Etat etatBrush = EtatDe(element);
                if (etatBrush.FocusActif != null)
                {
                    string nomBrush = etatBrush.FocusActif;
                    etatBrush.FocusActif = null;
                    Relacher(element, nomBrush, focus: true);
                    Focus(element, true);
                }
            }
            if (e.Property == HoverAnimationProperty)
                BrancherProximite(element);
            if (e.Property == HoverAnimationProperty && element.IsMouseOver)
                Survol(element, true);
            else if (e.Property == FocusAnimationProperty && element.IsKeyboardFocusWithin)
                Focus(element, true);
            else if (e.Property == EntranceAnimationProperty)
            {
                // Etat initial pose des l'attachement (v0.2.2) :
                // sans lui, le controle flashait plein avant le
                // fondu d'entree. Seulement si autorise et nom
                // reel ; la base est capturee AVANT de masquer.
                Etat etat = EtatDe(element);
                string? nom = (e.NewValue as string)?.Trim();
                bool valide = nom != null && nom.Length > 0
                    && !nom.Equals("None", StringComparison.OrdinalIgnoreCase)
                    && (Names.Any(n => n.Equals(nom, StringComparison.OrdinalIgnoreCase))
                        || AnimationRegistry.Contains(nom));
                if (valide && !element.IsLoaded && Autorise(element))
                {
                    etat.OpaciteBase ??= element.Opacity;
                    element.Opacity = 0;
                    etat.EntreeMasquee = true;
                }
                else if (!valide)
                    RestaurerMasque(element, etat);
            }
            else if (e.Property == AnimationEnabledProperty
                     && e.NewValue is false)
            {
                RestaurerMasque(element, EtatDe(element));
                // Ajouts v0.2.4 : exception par element = texte
                // final pose, Magnetic restaure, spotlight cache.
                ArreterAjouts(element);
            }
        }
        catch { /* élément détaché : rien */ }
    }

    internal static void Attach(FrameworkElement element)
    {
        Compat.ThrowIfNull(element);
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
        // Preview (tunnel) en plus du Got : le halo de focus
        // part des le debut du geste, sans attendre la remontee
        // de l'evenement (retard Glow/Ring, rapport Samuel).
        // Focus() dedupe via FocusActif.
        element.PreviewGotKeyboardFocus += (_, _) => Focus(element, true);
        element.GotKeyboardFocus += (_, _) => Focus(element, true);
        element.LostKeyboardFocus += (_, _) => Focus(element, false);
        // Focus logique en plus du clavier (CI414, FieldFocus
        // mort quand seul le focus logique bouge : champ
        // interne / Focus() sans focus clavier). Dedup dans
        // Focus() via FocusActif (GotFocus + GotKeyboardFocus
        // pour le meme geste = un seul depart) et garde
        // IsKeyboardFocusWithin a la perte (deplacement
        // interne au composite = pas de relachement).
        element.GotFocus += (_, _) => Focus(element, true);
        element.LostFocus += (_, _) => Focus(element, false);
        element.Loaded += (_, _) =>
        {
            Etat et = EtatDe(element);
            if (et.EntreeJouee) return;
            // Page cachee au demarrage (vitrine) : l'entree
            // jouait hors ecran. On attend la premiere
            // visibilite reelle (v0.2.2).
            if (!element.IsVisible)
            {
                if (et.AttenteVisible) return;
                et.AttenteVisible = true;
                DependencyPropertyChangedEventHandler? surVisible = null;
                surVisible = (_, _) =>
                {
                    if (!element.IsVisible || et.EntreeJouee) return;
                    element.IsVisibleChanged -= surVisible;
                    et.AttenteVisible = false;
                    if (MomentJoue(element, EntranceAnimationProperty, "Entrance", null))
                        et.EntreeJouee = true;
                    else
                        RestaurerMasque(element, et);
                };
                element.IsVisibleChanged += surVisible;
                return;
            }
            if (MomentJoue(element, EntranceAnimationProperty, "Entrance", null))
                et.EntreeJouee = true;
            else
                RestaurerMasque(element, et);
        };
        element.IsEnabledChanged += (_, e) =>
        {
            if (e.NewValue is false) Stop(element);
        };
        // SEC lot C+D (F-02) : retrait de l'arbre = arrêt
        // complet. Sans ce crochet, un adorner tenu
        // (Glow/Ring survol/focus) restait dans la couche de
        // l'ancêtre vivant, retenait l'élément détaché et son
        // handler Rendering tournait à chaque image à vie
        // (MouseLeave/LostFocus ne tirent pas toujours au
        // détachement : onglet, navigation, virtualisation).
        // Stop retire adorners, animations et transforms ;
        // la ré-entrée repart propre (survol/focus re-déclenche).
        element.Unloaded += (_, _) => Stop(element);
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
        // Vague 2 (v0.2.0) : changements d'état des autres contrôles.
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
                    et.IndexPrecedent = et.DernierIndex;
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
                // Differe d'un tour (v0.2.2) : TagAdded part avant
                // la synchronisation des pastilles, TagPop visait
                // le tag PRECEDENT (rapport Samuel).
                etiquettes.TagAdded += (_, _) =>
                {
                    EtatDe(element).Sens = 1;
                    element.Dispatcher.BeginInvoke(
                        System.Windows.Threading.DispatcherPriority.Loaded,
                        () => EtatChange(element));
                };
                etiquettes.TagRemoved += (_, _) =>
                {
                    EtatDe(element).Sens = -1;
                    element.Dispatcher.BeginInvoke(
                        System.Windows.Threading.DispatcherPriority.Loaded,
                        () => EtatChange(element));
                };
                break;
            case ListBoxCustom liste:
                // Interaction = selection (v0.2.2, rapport Samuel :
                // aucune animation a l'interaction, meme explicite).
                liste.SelectionChanged += (_, e) =>
                {
                    if (!ReferenceEquals(e.OriginalSource, element)) return;
                    EtatChange(element);
                };
                break;
            case ScrollViewerCustom defilement:
                // Defiler joue le moment StateChanged (v0.2.2 :
                // ThumbGrow par defaut sur les pouces de barres).
                defilement.ScrollChanged += (_, _) =>
                {
                    if (!IsAnimating(element)) EtatChange(element);
                };
                break;
            case RangeSliderCustom plage:
                plage.LowerValueChanged += (_, _) => { if (!IsAnimating(element)) EtatChange(element); };
                plage.UpperValueChanged += (_, _) => { if (!IsAnimating(element)) EtatChange(element); };
                break;
        }
    }

    // Ouverture d'un popup / progression : crochets appelés par les
    // callbacks DP des contrôles concernés (ComboBox, DatePicker,
    // TimePicker, ColorPicker, AutoComplete, ProgressBar,
    // CircularProgressBar). Pas de DependencyPropertyDescriptor :
    // AddValueChanged retient le composant en référence forte
    // (fuite prouvée CI 371 : VIE-01/04/11/16, PERF-10/12,
    // FUZZ-03, HORM-01, MAX-07 — instances vivantes après GC).
    internal static void SurOuvertureInterne(FrameworkElement? element, bool ouvert)
    {
        if (element == null) return;
        try
        {
            Etat etat = EtatDe(element);
            // Fermeture (v0.2.6) : les horloges HoldEnd de
            // l'ouverture precedente ecrasaient l'etat synchrone
            // pose a la 2e ouverture (valeur locale < horloge),
            // d'ou plein -> restart -> glitch entre 2-3 popups.
            // On efface les horloges et on remet l'identite a la
            // fermeture, et a l'ouverture avant de poser l'etat.
            etat.GenerationPopup++;
            int generation = etat.GenerationPopup;
            if (!ouvert)
            {
                NettoyerPopup(element);
                return;
            }
            long maintenant = Compat.TickCount64;
            if (maintenant - etat.DernierPopupMs < 120) return; // dedup
            etat.DernierPopupMs = maintenant;
            NettoyerPopup(element);
            // Etat initial SYNCHRONE (v0.2.2) : avant, le popup
            // etait rendu plein un tour de Dispatcher, puis
            // ramene a 0.2/0.72 (spawn-disparait-reapparait).
            if (Resoudre(element, StateChangedAnimationProperty, "StateChanged")
                    == "PopupUnfold"
                && EnfantPopup(element) is { } enfant)
            {
                (ScaleTransform echelle, TranslateTransform translation) =
                    TransformPartie(enfant, new Point(0.5, 0));
                double force = Force(element);
                // Aucun ecrasement lateral (v0.2.5) : ScaleX < 1
                // avec une largeur de popup encore en mesure
                // (1re ouverture, MinWidth lie a l'ActualWidth
                // du champ) donnait un popup decale de cote
                // puis recale, et rognait le contenu (RGB du
                // ColorPicker). Depliage vertical doux seul.
                echelle.ScaleY = Math.Max(0.82, 1 - 0.18 * force);
                echelle.ScaleX = 1;
                translation.Y = -4 * force;
                enfant.Opacity = 0.20;
            }
            // Le popup se pose après le changement : un tour de
            // Dispatcher pour que son enfant existe.
            element.Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Loaded,
                () =>
                {
                    // Perime si ferme/rouvert entre-temps, ou si
                    // le popup n'est plus ouvert : ne rien rejouer.
                    if (EtatDe(element).GenerationPopup != generation)
                        return;
                    if (EnfantPopup(element) == null) return;
                    EtatChange(element);
                });
        }
        catch { /* élément détaché : rien */ }
    }

    internal static void SurValeurInterne(FrameworkElement? element)
    {
        if (element == null) return;
        // Barres : la signature suit la valeur en continu (tete
        // LiquidWave/CometTrail), elle se reutilise au lieu de
        // s'empiler ; les autres gardent la garde anti-empilement.
        if (element is ProgressBarCustom or CircularProgressBarCustom
            || !IsAnimating(element))
            EtatChange(element);
    }

    private static void RestaurerMasque(FrameworkElement element, Etat etat)
    {
        if (!etat.EntreeMasquee) return;
        etat.EntreeMasquee = false;
        element.Opacity = etat.OpaciteBase ?? 1;
    }

    // -----------------------------------------------------------------
    // Résolution : explicite > défaut global/signature > rien.
    // "None" explicite et AnimationEnabled=false gagnent sur tout.
    // -----------------------------------------------------------------
    private static bool Autorise(FrameworkElement element)
    {
        try
        {
            // DividerCustom derive de Separator : WPF force
            // IsEnabled=false, ce n'est pas un etat desactive
            // utilisateur — sans cette exception Entrance/Play
            // etaient morts sur Divider (CI 392 ANIM-40).
            return (element.IsEnabled || element is DividerCustom)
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
        // Aucune animation par défaut/obligatoire (Samuel,
        // 2026-12-18) : les défauts/signature ne complètent que
        // les contrôles marqués volontairement par l'utilisateur.
        // AnimationEnabled = true est ce marquage explicite (vaut
        // même sans global) ; EnableDefaults seul ne touche jamais
        // un contrôle sans propriété d'animation posée. Un simple
        // réglage (durée/intensité/easing) ne marque pas.
        bool marque = GetAnimationEnabled(element) == true
            || (AnimationManager.EnableDefaults && AProprieteVolontaire(element));
        if (!marque) return null;
        return DefautPour(element, cle);
    }

    // Vrai si l'utilisateur a posé volontairement une propriété
    // d'animation sur l'élément (valeur locale d'un moment ou du
    // délégué libre). ReadLocalValue distingue « posé » de
    // « défaut du moteur » : c'est la frontière du contrat.
    private static bool AProprieteVolontaire(FrameworkElement element)
    {
        foreach (DependencyProperty propriete in new[]
                 {
                     EntranceAnimationProperty, HoverAnimationProperty,
                     PressAnimationProperty, FocusAnimationProperty,
                     StateChangedAnimationProperty, CustomAnimationProperty
                 })
            if (element.ReadLocalValue(propriete) != DependencyProperty.UnsetValue)
                return true;
        return false;
    }

    // Défauts par contrôle marqué volontairement (v0.2.0 : tous les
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
            "Entrance" => "FadeUp", _ => "Pop"
        },
        ScrollViewerCustom => cle switch
        {
            "Hover" => "Brighten", "Press" => null, "Focus" => "Ring",
            "Entrance" => "FadeUp", _ => "ThumbGrow"
        },
        DividerCustom => cle switch
        {
            "Hover" => "Underline", "Press" => null, "Focus" => null,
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
            // Re-entree reelle : leve le verrou de sortie
            // Magnetic (voir sortie ci-dessous).
            if (EtatsMagnet.TryGetValue(element, out MagnetEtat? magnetEntre))
                magnetEntre.Sorti = false;
            string? nom = Resoudre(element, HoverAnimationProperty, "Hover");
            if (nom == null)
            {
                if (string.Equals(etat.SurvolActif, "Magnetic", StringComparison.OrdinalIgnoreCase))
                {
                    etat.SurvolActif = null;
                    MagnetiqueRelacher(element, elastique: true);
                }
                return;
            }
            // HoverAnimation change pendant le survol : Magnetic
            // actif cede la place proprement avant le nouvel effet.
            if (string.Equals(etat.SurvolActif, "Magnetic", StringComparison.OrdinalIgnoreCase) && !string.Equals(nom, "Magnetic", StringComparison.OrdinalIgnoreCase))
            {
                etat.SurvolActif = null;
                MagnetiqueRelacher(element, elastique: true);
            }
            etat.MomentEnCours = "Hover";
            try
            {
                if (Play(element, nom, null, tenir: true))
                    etat.SurvolActif = nom;
            }
            finally { etat.MomentEnCours = null; }
        }
        else
        {
            // Magnetic (v0.2.7) : la zone de clic suit le
            // visuel deplace, le MouseLeave de l'element est
            // donc la vraie sortie du visuel.
            // Proximite Magnetic (v0.2.5) : sortie de la boite
            // mais curseur encore dans la zone d'approche, on
            // garde l'attraction (le suivi racine relachera
            // quand le curseur s'eloignera vraiment).
            if (MagnetiqueDansProximite(element)) return;
            // MouseLeave est un evenement direct : il ne part
            // qu'a la vraie sortie du sous-arbre (les transitions
            // entre enfants ne le declenchent pas), donc aucun
            // garde IsMouseOver ici — il bloquait le relachement
            // quand le curseur physique etait encore dedans au
            // moment du Leave (CI405 ANIM-51 : pas de retour
            // identite). Verrou de sortie Magnetic : le vrai
            // MouseMove qui suit un Leave ne doit pas relancer
            // l'attraction via la branche re-entree de
            // Mouvement ; seul un MouseEnter (ou un Play
            // explicite) leve le verrou.
            if (EtatsMagnet.TryGetValue(element, out MagnetEtat? magnetSorti))
                magnetSorti.Sorti = true;
            else if (element.ReadLocalValue(HoverAnimationProperty) is string survolLocal
                     && survolLocal.Trim().Equals(
                         "Magnetic", StringComparison.OrdinalIgnoreCase))
                MagnetDe(element).Sorti = true;
            if (etat.SurvolActif == null) return;
            string nom = etat.SurvolActif;
            etat.SurvolActif = null;
            Relacher(element, nom, focus: false);
        }
    }

    private static void Focus(FrameworkElement element, bool gagne)
    {
        Etat etat = EtatDe(element);
        if (gagne)
        {
            etat.GenerationFocus++;
            if (etat.FocusActif != null) return; // dedup : deplacement interne / GotFocus+clavier
            etat.FocusParSouris = Mouse.LeftButton == MouseButtonState.Pressed
                || (element.IsMouseOver && !Keyboard.IsKeyDown(Key.Tab));
            string? nom = Resoudre(element, FocusAnimationProperty, "Focus");
            if (nom == null) return;
            etat.MomentEnCours = "Focus";
            try
            {
                if (Play(element, nom, null, tenir: true))
                    etat.FocusActif = nom;
            }
            finally { etat.MomentEnCours = null; }
        }
        else
        {
            // Focus toujours dans le controle composite (champ
            // interne, bouton, toolbar) : ne rien relacher
            // (v0.2.2, FieldFocus tue par le Lost interne ;
            // garde vaut pour LostFocus logique comme pour
            // LostKeyboardFocus, CI414).
            if (element.IsKeyboardFocusWithin) return;
            if (etat.FocusActif == null) return;
            // Perte transitoire (v0.2.6) : au clic, le focus
            // traverse les parties internes (champ, bouton) et
            // IsKeyboardFocusWithin peut tomber un tour, puis
            // revenir : relacher/rejouer donnait Glow/Ring qui
            // apparait-disparait plusieurs fois. On re-verifie
            // un tour plus tard ; un regain entre-temps
            // (GenerationFocus) annule la perte.
            int generation = ++etat.GenerationFocus;
            string nomPerdu = etat.FocusActif;
            element.Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Input,
                () =>
                {
                    Etat et = EtatDe(element);
                    if (et.GenerationFocus != generation) return;
                    if (element.IsKeyboardFocusWithin) return;
                    if (et.FocusActif != nomPerdu) return;
                    et.FocusActif = null;
                    Relacher(element, nomPerdu, focus: true);
                });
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
        // Magnetic (v0.2.4) : cible souris, zone de clic = visuel deplace (v0.2.7).
        if (string.Equals(etat.SurvolActif, "Magnetic", StringComparison.OrdinalIgnoreCase) || string.Equals(etat.FocusActif, "Magnetic", StringComparison.OrdinalIgnoreCase))
        {
            MagnetiqueMouvement(element, e.GetPosition(element));
            return;
        }
        // Re-entree dans la boite apres une sortie par le
        // visuel deplace (Magnetic jamais par defaut : explicite
        // seulement, lecture locale directe).
        if (element.ReadLocalValue(HoverAnimationProperty) is string survolBrut
            && survolBrut.Trim().Equals("Magnetic", StringComparison.OrdinalIgnoreCase)
            && element.IsMouseOver
            // Apres un MouseLeave explicite, un MouseMove seul
            // ne relance pas Magnetic (CI405 ANIM-51) : la
            // re-entree reelle passe par MouseEnter/Survol.
            && !(EtatsMagnet.TryGetValue(element, out MagnetEtat? magnetVerrou)
                 && magnetVerrou.Sorti))
        {
            Point position = e.GetPosition(element);
            if (position.X >= 0 && position.Y >= 0
                && position.X <= element.ActualWidth
                && position.Y <= element.ActualHeight
                && string.Equals(Resoudre(element, HoverAnimationProperty, "Hover"), "Magnetic", StringComparison.OrdinalIgnoreCase))
            {
                etat.MomentEnCours = "Hover";
                try
                {
                    if (Play(element, "Magnetic", null, tenir: true))
                        etat.SurvolActif = "Magnetic";
                }
                finally { etat.MomentEnCours = null; }
            }
            return;
        }
        if (etat.SurvolActif is not ("Tilt" or "TiltShine")) return;
        if (!Autorise(element) || element.ActualWidth <= 0 || element.ActualHeight <= 0) return;
        Point p = e.GetPosition(element);
        // On ne stocke que la cible (v0.2.2) : le lissage tourne
        // par image, pas par MouseMove — avant, souris arretee =
        // cible jamais atteinte, vitesse dependante de la
        // cadence souris, reflet desynchronise.
        etat.CibleRx = Compat.Borner(p.X / element.ActualWidth, 0, 1) - 0.5;
        etat.CibleRy = Compat.Borner(p.Y / element.ActualHeight, 0, 1) - 0.5;
        AssurerTransform(element, etat);
        if (etat.SuiviTilt) return;
        etat.SuiviTilt = true;
        long dernier = Compat.TickCount64;
        EventHandler? parImage = null;
        parImage = (_, _) =>
        {
            if (!etat.SuiviTilt
                || etat.SurvolActif is not ("Tilt" or "TiltShine")
                || etat.Cisaillement == null)
            {
                System.Windows.Media.CompositionTarget.Rendering -= parImage;
                etat.SuiviTilt = false;
                return;
            }
            long maintenant = Compat.TickCount64;
            double dt = Compat.Borner(maintenant - dernier, 1, 100);
            dernier = maintenant;
            // Lissage plus vif (v0.2.5, fluidite) : constante
            // 45 ms au lieu de 70, toujours independant de la
            // cadence souris et des images.
            double facteur = 1 - Math.Exp(-dt / 45.0);
            double rx = etat.CibleRx, ry = etat.CibleRy;
            double force = Force(element);
            // Pseudo-perspective : cisaillement reduit, l'axe
            // penche raccourcit, le controle regarde le curseur.
            double ecart = 0;
            ecart = Math.Max(ecart, Approcher(etat.Cisaillement!,
                SkewTransform.AngleXProperty, rx * 3 * force, facteur));
            ecart = Math.Max(ecart, Approcher(etat.Cisaillement!,
                SkewTransform.AngleYProperty, -ry * 3 * force, facteur));
            ecart = Math.Max(ecart, Approcher(etat.Echelle!,
                ScaleTransform.ScaleXProperty,
                1 + 0.02 * force - Math.Abs(rx) * 0.05 * force, facteur));
            ecart = Math.Max(ecart, Approcher(etat.Echelle!,
                ScaleTransform.ScaleYProperty,
                1 + 0.02 * force - Math.Abs(ry) * 0.05 * force, facteur));
            ecart = Math.Max(ecart, Approcher(etat.Translation!,
                TranslateTransform.XProperty, rx * 2.5 * force, facteur));
            ecart = Math.Max(ecart, Approcher(etat.Translation!,
                TranslateTransform.YProperty, ry * 2.5 * force, facteur));
            // Reflet TiltShine tenu, meme horloge : centre sur
            // la souris, synchrone par construction.
            if (etat.SurvolActif == "TiltShine" && etat.RefletGrille != null
                && etat.RefletVoile != null)
            {
                // Carte redimensionnee pendant le survol
                // (v0.2.7) : le clip arrondi et la hauteur du
                // reflet suivent la bordure reelle, sinon les
                // coins du reflet ne collent plus a la carte.
                double lw = Math.Max(1, element.ActualWidth);
                double lh = Math.Max(1, element.ActualHeight);
                if (etat.RefletGrille.Clip is not RectangleGeometry clipReflet
                    || Math.Abs(clipReflet.Rect.Width - lw) > 0.5
                    || Math.Abs(clipReflet.Rect.Height - lh) > 0.5)
                {
                    etat.RefletGrille.Clip = GeometrieArrondie(
                        new Rect(0, 0, lw, lh), CoinElement(element));
                    etat.RefletVoile.Height = lh;
                    etat.RefletVoile.Width = Math.Max(8, lw * 0.16);
                    etat.RefletLargeur = etat.RefletVoile.Width;
                }
            }
            if (etat.SurvolActif == "TiltShine" && etat.RefletTenu != null)
                // Reflet toujours DANS la boite (v0.2.5 :
                // depassement TiltShine) : centre souris borne
                // aux bords, en plus du clip arrondi du voile.
                // L'ecart du reflet compte dans la convergence
                // (v0.2.8, shine « fixe dans son emplacement »,
                // rapport Samuel) : avant, la boucle par image
                // s'arretait des que cisaillement/echelle/
                // translation avaient converge, reflet encore
                // loin de la souris apres un saut — il restait
                // fige a mi-course tant que la souris ne
                // rebougeait pas. Ecart normalise par la
                // largeur pour le comparer aux autres canaux.
                ecart = Math.Max(ecart, Approcher(etat.RefletTenu,
                    TranslateTransform.XProperty,
                    Compat.Borner(
                        (rx + 0.5) * Math.Max(1, element.ActualWidth)
                            - etat.RefletLargeur / 2,
                        0, Math.Max(0, element.ActualWidth - etat.RefletLargeur)),
                    facteur) / Math.Max(1, element.ActualWidth));
            if (ecart < 0.001)
            {
                System.Windows.Media.CompositionTarget.Rendering -= parImage;
                etat.SuiviTilt = false;
            }
        };
        System.Windows.Media.CompositionTarget.Rendering += parImage;
    }

    // Pose directe lisseee vers la cible ; retourne l'ecart
    // restant (convergence Tilt).
    private static double Approcher(DependencyObject cible,
        DependencyProperty propriete, double cibleValeur, double facteur)
    {
        double actuel = cible.GetValue(propriete) is double d && Compat.EstFini(d) ? d : 0;
        if (cible is Animatable animatable)
            animatable.BeginAnimation(propriete, null);
        double nouveau = actuel + (cibleValeur - actuel) * facteur;
        cible.SetValue(propriete, nouveau);
        return Math.Abs(cibleValeur - nouveau);
    }

    // -----------------------------------------------------------------
    // Réglages effectifs
    // -----------------------------------------------------------------
    private static double DureeMs(FrameworkElement element)
    {
        double brut = GetAnimationDuration(element);
        if (!Compat.EstFini(brut)) brut = 150;
        double facteurNiveau = AnimationManager.IntensityLevel switch
        {
            AnimationIntensityLevel.Subtil => 0.8,
            AnimationIntensityLevel.Marquant => 1.25,
            _ => 1.0
        };
        return Compat.Borner(brut * facteurNiveau, 0, 5000);
    }

    private static double Force(FrameworkElement element)
    {
        double brut = GetAnimationIntensity(element);
        if (!Compat.EstFini(brut)) brut = 1;
        double niveau = AnimationManager.IntensityLevel switch
        {
            AnimationIntensityLevel.Subtil => 0.5,
            AnimationIntensityLevel.Marquant => 1.6,
            _ => 1.0
        };
        return Compat.Borner(brut, 0, 4) * niveau;
    }

    // Courbes volontairement très différentes (rapport Samuel :
    // « j'ai du mal a voir la différence ») : Quartic franche,
    // Bounce/Elastic marqués, Linear = aucune courbe. Insensible
    // à la casse ; inconnue = EaseOut.
    private static IEasingFunction? Easing(FrameworkElement element) =>
        (GetAnimationEasing(element)?.Trim().ToLowerInvariant()) switch
        {
            "linear" => null,
            "easein" => new QuarticEase { EasingMode = EasingMode.EaseIn },
            "easeinout" => new QuarticEase { EasingMode = EasingMode.EaseInOut },
            "bounce" => new BounceEase { EasingMode = EasingMode.EaseOut, Bounces = 4, Bounciness = 2.5 },
            "elastic" => new ElasticEase { EasingMode = EasingMode.EaseOut, Oscillations = 3, Springiness = 3 },
            _ => new QuarticEase { EasingMode = EasingMode.EaseOut }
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
        // La courbe choisie (AnimationEasing) s'applique aussi aux
        // images-clés : avant, CubicEaseOut codé en dur rendait
        // AnimationEasing invisible sur la plupart des effets.
        IEasingFunction? courbe = Easing(element);
        foreach ((double temps, double valeur) in cles)
            anim.KeyFrames.Add(new EasingDoubleKeyFrame(valeur,
                KeyTime.FromPercent(Compat.Borner(temps, 0, 1)), courbe));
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
        private readonly double _debord;
        // Suivi par image de la geometrie reelle (v0.2.8) :
        // derniere matrice element -> couche appliquee, partie
        // visuelle pleine boite (PART_GlowBorder...) et son
        // dernier rect, transform d'enfant pose par nous.
        private Rect _dernieresBornes = Rect.Empty;
        private bool _matricePosee;
        private FrameworkElement? _partieVisuelle;
        private bool _partieCherchee;
        private Rect _dernierRectVisuel = Rect.Empty;
        private bool _transformEnfantPose;
        private EventHandler? _parImage;
        public AdornerAnimation(UIElement adorned, UIElement enfant, double debord = 0)
            : base(adorned)
        {
            _enfant = enfant;
            // Parent visuel REEL de l'enfant : GetVisualChild
            // seul suffit au rendu, mais sans AddVisualChild
            // l'enfant n'a aucun parent visuel, donc son
            // IsVisible reste faux et l'heritage (contexte,
            // ressources) ne descend pas. Halo CursorSpotlight
            // en mode adorner (zone Border, ANIM-52/54) :
            // couche rendue mais IsVisible faux, « halo absent »
            // en CI407 alors que le mode panneau (fenetre,
            // ANIM-53) passait. Meme contrat que le glyphe de
            // Common.cs. Enfants toujours frais et internes.
            AddVisualChild(_enfant);
            _debord = Math.Max(0, debord);
            IsHitTestVisible = false;
            // Geometrie transformee (v0.2.8, rapport Samuel
            // v0.2.7 : Ring pas centre / pas bonne taille
            // pendant le survol, correct a la sortie ;
            // RippleOut qui se repositionne en pleine action ;
            // shine TiltShine fixe pendant que la carte
            // s'incline). Mecanisme prouve : AdornerLayer
            // positionne l'adorner en ECRIVANT son
            // RenderTransform (AdornerTransform interne =
            // RenderTransform, matrice element -> couche,
            // origine deja cuite dedans), mais seulement aux
            // passes de layout. Une animation de
            // RenderTransform (Lift/Scale/Tilt/rebond Ripple)
            // ne declenche aucun layout : la matrice reste
            // l'instantane d'avant l'animation. La liaison
            // v0.2.7 sur RenderTransform/RenderTransformOrigin
            // se battait avec cette ecriture de la couche
            // (ecrasee a la passe suivante, origine 0,5,0,5
            // en plus de la matrice = decalage). Correctif :
            // aucune liaison, origine (0,0), et par image on
            // demande a la couche de recalculer SA matrice
            // (AdornerLayer.Update) seulement quand la
            // matrice element -> couche a change. L'effet
            // suit alors le visuel exactement une fois.
            RenderTransformOrigin = new Point(0, 0);
            _parImage = (_, _) => SynchroniserGeometrie();
            System.Windows.Media.CompositionTarget.Rendering += _parImage;
            // Clip pose des la construction (taille actuelle) :
            // avant le premier arrange il etait null, donc aucun
            // clip du tout pendant une image (CI 392 ANIM-37).
            var fe = adorned as FrameworkElement;
            double w0 = Math.Max(1, fe?.ActualWidth ?? 1);
            double h0 = Math.Max(1, fe?.ActualHeight ?? 1);
            Clip = new RectangleGeometry(new Rect(
                -_debord, -_debord, w0 + 2 * _debord, h0 + 2 * _debord));
        }
        internal UIElement Child => _enfant;
        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => _enfant;
        // Par image, tant que l'adorner est dans sa couche :
        // 1) matrice element -> couche changee (transform
        //    anime de l'element ou d'un ancetre) =
        //    AdornerLayer.Update recalcule le
        //    RenderTransform de l'adorner ; inchangee =
        //    aucun appel (aucun churn layout/rendu, le halo
        //    CursorSpotlight long-lived reste au repos).
        // 2) boite visuelle interne changee (echelle du
        //    clic 0,97 sur PART_RootGrid de ButtonCustom :
        //    le visuel retrecit DANS la boite de layout,
        //    aucun transform d'element ne le dit) = l'enfant
        //    pleine boite est recale sur le rect reel de la
        //    partie visuelle (PART_GlowBorder...) par un
        //    transform d'enfant, retire au retour a la
        //    boite. Parties non pleine boite (case
        //    CheckBox, champ + message de validation) :
        //    aucun recalage, comportement inchange.
        // Adorner retire de sa couche = desabonnement a
        // l'image suivante, aucune retention.
        private void SynchroniserGeometrie()
        {
            try
            {
                if (VisualTreeHelper.GetParent(this)
                        is not AdornerLayer couche
                    || PresentationSource.FromVisual(AdornedElement) == null)
                {
                    // F-02 : élément orné détaché (plus de
                    // PresentationSource) même si la couche le
                    // retient encore : désabonnement, pas de
                    // handler Rendering à vie sur arbre mort.
                    if (_parImage != null)
                        System.Windows.Media.CompositionTarget
                            .Rendering -= _parImage;
                    _parImage = null;
                    return;
                }
                if (AdornedElement is not FrameworkElement orne)
                    return;
                Rect bornes = orne.TransformToVisual(couche) // couche non ancetre : TransformToAncestor levait, avale par le catch, synchro morte (CI 432)
                    .TransformBounds(new Rect(0, 0,
                        Math.Max(1, orne.ActualWidth),
                        Math.Max(1, orne.ActualHeight)));
                if (!_matricePosee || bornes != _dernieresBornes)
                {
                    _dernieresBornes = bornes;
                    _matricePosee = true;
                    couche.Update(orne);
                }
                SynchroniserBoiteVisuelle(orne);
            }
            catch { /* arbre detache/hostile : image sautee */ }
        }

        private void SynchroniserBoiteVisuelle(FrameworkElement orne)
        {
            // Couche CursorSpotlight : ses traits sont deja
            // calcules en coordonnees element (rects de
            // parties visuelles), la recaler la doublerait.
            if (_enfant is CoucheSpotlight) return;
            double w = Math.Max(1, orne.ActualWidth);
            double h = Math.Max(1, orne.ActualHeight);
            if (!_partieCherchee)
            {
                // Template pas encore applique : reessayer a
                // l'image suivante plutot que conclure absent.
                if (VisualTreeHelper.GetChildrenCount(orne) == 0)
                    return;
                _partieCherchee = true;
                foreach (string nom in new[]
                         { "PART_GlowBorder", "PART_RootBorder",
                           "PART_GroupBorder", "PART_FrameBorder",
                           "PART_Border", "PART_TrackBorder" })
                {
                    FrameworkElement? partie = Partie(orne, nom);
                    if (partie != null
                        && partie.ActualWidth >= w * 0.9
                        && partie.ActualHeight >= h * 0.9)
                    {
                        _partieVisuelle = partie;
                        break;
                    }
                }
            }
            if (_partieVisuelle == null) return;
            Rect rect = _partieVisuelle.TransformToAncestor(orne)
                .TransformBounds(new Rect(0, 0,
                    Math.Max(1, _partieVisuelle.ActualWidth),
                    Math.Max(1, _partieVisuelle.ActualHeight)));
            if (!Compat.EstFini(rect.X) || !Compat.EstFini(rect.Y)
                || !Compat.EstFini(rect.Width)
                || !Compat.EstFini(rect.Height)
                || rect.Width <= 1 || rect.Height <= 1)
                return;
            if (rect == _dernierRectVisuel) return;
            _dernierRectVisuel = rect;
            bool pleineBoite = Math.Abs(rect.X) <= 0.01
                && Math.Abs(rect.Y) <= 0.01
                && Math.Abs(rect.Width - w) <= 0.01
                && Math.Abs(rect.Height - h) <= 0.01;
            if (pleineBoite)
            {
                if (_transformEnfantPose)
                {
                    _enfant.RenderTransform = Transform.Identity;
                    _transformEnfantPose = false;
                }
                return;
            }
            // Jamais ecraser un transform d'enfant qui n'est
            // pas le notre (enfants internes actuels : aucun).
            if (!_transformEnfantPose
                && _enfant.RenderTransform != null
                && _enfant.RenderTransform != Transform.Identity)
                return;
            _enfant.RenderTransformOrigin = new Point(0, 0);
            _enfant.RenderTransform = new MatrixTransform(new Matrix(
                rect.Width / w, 0, 0, rect.Height / h,
                rect.X, rect.Y));
            _transformEnfantPose = true;
        }

        // Borné à la taille de l'élément orné, JAMAIS à la
        // contrainte reçue : dans un ScrollViewer elle est infinie
        // et l'enfant (bordure Glow/Ring, voile Brighten, reflet)
        // était arrangé à la taille de l'écran — le « gros
        // rectangle néon au centre en bas / blanc en scroll » du
        // rapport Samuel, et le reflet TiltShine « trop bas ».
        private Size TailleOrnee()
        {
            var fe = AdornedElement as FrameworkElement;
            return new Size(Math.Max(1, fe?.ActualWidth ?? 1),
                            Math.Max(1, fe?.ActualHeight ?? 1));
        }
        protected override Size MeasureOverride(Size constraint)
        {
            Size taille = TailleOrnee();
            _enfant.Measure(taille);
            return taille;
        }
        protected override Size ArrangeOverride(Size finalSize)
        {
            Size taille = TailleOrnee();
            // Debord explicite par effet (halo flou, anneau
            // radio, RippleOut) ; 0 = borne strict au controle
            // (defaut, lecon rectangle neon : jamais la
            // contrainte, le debord est un nombre fini calcule).
            var rectClip = new Rect(
                -_debord, -_debord,
                taille.Width + 2 * _debord, taille.Height + 2 * _debord);
            if (Clip is not RectangleGeometry geo || geo.Rect != rectClip)
                Clip = new RectangleGeometry(rectClip);
            _enfant.Arrange(new Rect(taille));
            return taille;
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

    // Pinceau des effets dessines (v0.2.5) : AnimationBrush
    // pose par l'utilisateur (opt-in, design law), sinon
    // accent du theme. Clone borne : un pinceau hostile qui
    // leve au clonage retombe sur l'accent, jamais propage.
    private static Brush PinceauAnimation(FrameworkElement element)
    {
        try
        {
            Brush? pose = GetAnimationBrush(element);
            // Pinceau hostile (thread proprietaire mort, non
            // gele, CI414 ANIM-62) : CloneCurrentValue le
            // ressuscitait cross-thread (anneau Magenta au
            // lieu du repli accent). CheckAccess faux = pas
            // notre thread et pas gele : repli accent. Un
            // pinceau gele legitime passe de partout.
            if (pose != null && pose.CheckAccess())
                return pose.CloneCurrentValue();
        }
        catch { /* pinceau hostile : repli accent */ }
        return PinceauAccent(element);
    }

    // Fond opt-in des effets dessines (v0.2.7, decision
    // Samuel) : AnimationFillBrush pose = fond tel quel
    // (couleur + alpha = fond/opacite, aucune opacite forcee
    // par-dessus), absent = null (transparent, contour seul
    // pour Ripple/Ring). Meme garde hostile que
    // PinceauAnimation : repli transparent, jamais propage.
    private static Brush? PinceauFond(FrameworkElement element)
    {
        try
        {
            Brush? pose = GetAnimationFillBrush(element);
            if (pose != null && pose.CheckAccess())
                return pose.CloneCurrentValue();
        }
        catch { /* pinceau hostile : fond transparent */ }
        return null;
    }

    // Coins bornes : chaque rayon + delta (expansion du halo,
    // retrait de l'anneau), jamais negatif, jamais plus que la
    // moitie du petit cote, jamais non fini.
    private static CornerRadius CoinsBornes(CornerRadius coins,
        double largeur, double hauteur, double delta = 0)
    {
        double max = Math.Max(0, Math.Min(largeur, hauteur) / 2);
        double BornerCoin(double v) =>
            Compat.Borner((Compat.EstFini(v) ? v : 0) + delta, 0, max);
        return new CornerRadius(BornerCoin(coins.TopLeft),
            BornerCoin(coins.TopRight), BornerCoin(coins.BottomRight),
            BornerCoin(coins.BottomLeft));
    }

    // CornerRadius REEL de l'element (v0.2.5, forme du halo) :
    // 1) propriete CornerRadius du controle (champ DP statique,
    //    lecture bornee et gardee, aucun code consommateur
    //    execute), 2) Border direct, 3) bordure de template
    //    nommee couvrant la boite, 4) plus grande bordure du
    //    template couvrant la boite (parcours borne 300).
    // Repli 6 (ancien defaut) seulement si rien ne se lit.
    private static readonly Dictionary<Type, DependencyProperty?> ProprietesCoins = new();
    private static readonly object VerrouCoins = new();

    private static CornerRadius CoinElement(FrameworkElement element)
    {
        double w = Math.Max(1, element.ActualWidth);
        double h = Math.Max(1, element.ActualHeight);
        try
        {
            if (element is Border bordureDirecte)
                return CoinsBornes(bordureDirecte.CornerRadius, w, h);
            // Lookup DP cache par type (spotlight l'appelle par
            // candidat et par image) ; types bornes par l'app.
            DependencyProperty? propriete;
            lock (VerrouCoins)
            {
                if (!ProprietesCoins.TryGetValue(element.GetType(), out propriete))
                {
                    try
                    {
                        propriete = element.GetType()
                            .GetField("CornerRadiusProperty",
                                System.Reflection.BindingFlags.Public
                                | System.Reflection.BindingFlags.Static
                                | System.Reflection.BindingFlags.FlattenHierarchy)
                            ?.GetValue(null) as DependencyProperty;
                    }
                    catch { propriete = null; }
                    if (ProprietesCoins.Count < 512)
                        ProprietesCoins[element.GetType()] = propriete;
                }
            }
            if (propriete != null && propriete.PropertyType == typeof(CornerRadius)
                && element.GetValue(propriete) is CornerRadius coins)
                return CoinsBornes(coins, w, h);
            foreach (string nom in new[]
                     { "PART_GlowBorder", "PART_RootBorder", "PART_GroupBorder",
                       "PART_FrameBorder", "PART_Border", "PART_TrackBorder" })
                if (Partie(element, nom) is Border nommee
                    && nommee.ActualWidth >= w * 0.8
                    && nommee.ActualHeight >= h * 0.5)
                    return CoinsBornes(nommee.CornerRadius, w, h);
            Border? meilleure = null;
            double meilleureSurface = 0;
            var pile = new Stack<DependencyObject>();
            pile.Push(element);
            int budget = 150;
            while (pile.Count > 0 && budget-- > 0)
            {
                DependencyObject courant = pile.Pop();
                if (courant is Border b && !ReferenceEquals(b, element)
                    && b.ActualWidth >= w * 0.85 && b.ActualHeight >= h * 0.85)
                {
                    double surface = b.ActualWidth * b.ActualHeight;
                    if (surface > meilleureSurface)
                    {
                        meilleureSurface = surface;
                        meilleure = b;
                    }
                }
                int enfants = VisualTreeHelper.GetChildrenCount(courant);
                for (int i = enfants - 1; i >= 0; i--)
                    pile.Push(VisualTreeHelper.GetChild(courant, i));
            }
            if (meilleure != null)
                return CoinsBornes(meilleure.CornerRadius, w, h);
        }
        catch { /* arbre hostile : repli ci-dessous */ }
        return CoinsBornes(new CornerRadius(6), w, h);
    }

    // Geometrie rectangle a coins par coin (clips Ripple /
    // TiltShine) : arcs quarts de cercle, rayons deja bornes.
    private static Geometry GeometrieArrondie(Rect rect, CornerRadius coins)
    {
        double x = rect.X, y = rect.Y, w = rect.Width, h = rect.Height;
        double tl = Math.Min(coins.TopLeft, Math.Min(w, h) / 2);
        double tr = Math.Min(coins.TopRight, Math.Min(w, h) / 2);
        double br = Math.Min(coins.BottomRight, Math.Min(w, h) / 2);
        double bl = Math.Min(coins.BottomLeft, Math.Min(w, h) / 2);
        // Coins egaux (cas courant) : RectangleGeometry
        // canonique, RadiusX = RadiusY = coin borne, plutot
        // que quatre arcs PathGeometry equivalents (CI414).
        if (tl == tr && tr == br && br == bl)
        {
            var rectangle = new RectangleGeometry(rect, tl, tl);
            rectangle.Freeze();
            return rectangle;
        }
        var figure = new PathFigure
        {
            StartPoint = new Point(x + tl, y), IsClosed = true
        };
        void Ligne(double px, double py) =>
            figure.Segments.Add(new LineSegment(new Point(px, py), true));
        void Arc(double px, double py, double r)
        {
            if (r > 0.01)
                figure.Segments.Add(new ArcSegment(new Point(px, py),
                    new Size(r, r), 0, false, SweepDirection.Clockwise, true));
            else Ligne(px, py);
        }
        Ligne(x + w - tr, y); Arc(x + w, y + tr, tr);
        Ligne(x + w, y + h - br); Arc(x + w - br, y + h, br);
        Ligne(x + bl, y + h); Arc(x, y + h - bl, bl);
        Ligne(x, y + tl); Arc(x + tl, y, tl);
        var geometrie = new PathGeometry(new[] { figure });
        geometrie.Freeze();
        return geometrie;
    }

    // Couleur contrastee derivee d'un pinceau de remplissage
    // (v0.2.5, LiquidWave / CometTrail invisibles car de la
    // meme couleur que le fond) : couleur unie sombre ->
    // eclaircie vers le blanc, claire -> foncee vers le noir,
    // alpha conserve. Pinceau non uni / hostile : blanc.
    // Fond effectif lisible de l'element (v0.2.6) : Background
    // du controle, sinon Surface/Background du theme, sinon
    // blanc. Sert a contraster Brighten/Ripple : un voile
    // blanc sur un bouton clair etait invisible (catalogue,
    // Majeur rapport Samuel v0.2.5).
    private static Brush FondEffectif(FrameworkElement element)
    {
        try
        {
            if (element is Control controle && controle.Background != null)
                return controle.Background;
            if (element is Border bordure && bordure.Background != null)
                return bordure.Background;
            if (element.TryFindResource("ThemeSurface") is Brush surface)
                return surface;
            if (element.TryFindResource("ThemeBackground") is Brush fond)
                return fond;
        }
        catch { /* ressource hostile : repli blanc */ }
        return Brushes.White;
    }

    private static bool AnimationBrushPose(FrameworkElement element)
    {
        try { return GetAnimationBrush(element) != null; }
        catch { return false; }
    }

    private static double Luminance(Brush pinceau)
    {
        try
        {
            if (pinceau is SolidColorBrush uni)
                return (0.2126 * uni.Color.R + 0.7152 * uni.Color.G
                    + 0.0722 * uni.Color.B) / 255;
        }
        catch { /* pinceau hostile */ }
        return 0.5;
    }

    // Couleur d'effet VISIBLE sur le fond effectif (v0.2.6) :
    // AnimationBrush pose gagne toujours ; sinon accent du
    // theme s'il contraste deja avec le fond, sinon couleur
    // contrastee derivee du fond (accent pale sur fond pale
    // = Ripple invisible, Majeur catalogue Samuel).
    private static Brush PinceauVisible(FrameworkElement element)
    {
        if (AnimationBrushPose(element)) return PinceauAnimation(element);
        Brush accent = PinceauAccent(element);
        Brush fond = FondEffectif(element);
        if (Math.Abs(Luminance(accent) - Luminance(fond)) >= 0.22)
            return accent;
        return CouleurContrastee(fond, 1,
            melangeSombre: 0.85, melangeClair: 0.75);
    }

    private static Brush CouleurContrastee(Brush source, double opacite,
        double melangeSombre = 0.75, double melangeClair = 0.55)
    {
        try
        {
            if (source is SolidColorBrush uni)
            {
                Color c = uni.Color;
                double luminance = (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255;
                Color cible = luminance < 0.55 ? Colors.White : Colors.Black;
                double melange = luminance < 0.55 ? melangeSombre : melangeClair;
                byte Canal(byte a, byte b) =>
                    (byte)Math.Round(a + (b - a) * melange);
                return new SolidColorBrush(Color.FromArgb(c.A,
                    Canal(c.R, cible.R), Canal(c.G, cible.G),
                    Canal(c.B, cible.B))) { Opacity = opacite };
            }
        }
        catch { /* pinceau hostile : repli blanc */ }
        return new SolidColorBrush(Colors.White) { Opacity = opacite };
    }

    // Cible du halo quand la boite utile est une partie du
    // controle (case CheckBox, pastille Radio) : l'anneau
    // epouse la case, pas toute la ligne libelle comprise
    // (halo bleu persistant sur la ligne, rapport Samuel).
    private static FrameworkElement? CibleHalo(FrameworkElement element)
        => element switch
        {
            CheckBoxCustom => Partie(element, "PART_CheckBoxBorder"),
            RadioButtonCustom => Partie(element, "PART_RadioBorder"),
            _ => null
        };

    private static AdornerAnimation? PoserAdorner(FrameworkElement element,
        UIElement enfant, double debord = 0)
    {
        try
        {
            AdornerLayer? couche = AdornerLayer.GetAdornerLayer(element);
            if (couche == null) return null;
            var adorner = new AdornerAnimation(element, enfant, debord);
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
        try
        {
            // Retirer de la couche parente REELLE de l'adorner :
            // etat.Couche est la derniere couche utilisee pour
            // l'element, pas forcement celle-ci (reparentage,
            // couche remplacee) — retirer de la mauvaise couche
            // laissait un adorner fantome dans l'arbre, trouve
            // avant le vivant par les recherches visuelles
            // (CI406 ANIM-52/54, halo spotlight).
            if (VisualTreeHelper.GetParent(adorner) is AdornerLayer coucheReelle)
                coucheReelle.Remove(adorner);
            else
                etat.Couche?.Remove(adorner);
        }
        catch { /* déjà retiré */ }
        etat.Adorners.Remove(adorner);
    }

    private static void AdornerEphemere(FrameworkElement element, UIElement enfant,
        Action<UIElement> animer, double dureeMs, double debord = 0)
    {
        AdornerAnimation? adorner = PoserAdorner(element, enfant, debord);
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

    private static void Ripple(FrameworkElement element, Point? origine,
        double duree, double force, bool propage = false)
    {
        double w = Math.Max(1, element.ActualWidth), h = Math.Max(1, element.ActualHeight);
        Point centre = origine ?? new Point(w / 2, h / 2);
        // Anneau transparent, moins gros et moins bleu (Samuel :
        // « cercle trop bleu, trop gros, plus transparent, voir
        // même être un anneau ») : trait seul, aucun remplissage.
        // Ripple reste borne au controle ; RippleOut (v0.2.2,
        // demande Samuel : garder le borne, dupliquer une
        // propagation corrigee) couvre jusqu'au coin le plus
        // loin et deborde hors du controle, borne a son propre
        // rayon fini — jamais l'ecran.
        double rayon = propage
            ? Math.Max(
                Math.Max((centre - new Point(0, 0)).Length,
                         (centre - new Point(w, 0)).Length),
                Math.Max((centre - new Point(0, h)).Length,
                         (centre - new Point(w, h)).Length))
            : Math.Sqrt(w * w + h * h) * (0.42 + 0.13 * Math.Min(force, 2));
        double dureeEffet = duree * (propage ? 2.6 : 1.8);
        // Contour visible, fond transparent par defaut
        // (v0.2.7, decision Samuel rapport v0.2.6 : le cercle
        // plein v0.2.6 est retire). Le trait garde la
        // visibilite v0.2.6 (franc, opacite tenue puis chute
        // tardive) et la couleur assortie : AnimationBrush si
        // pose, sinon accent contraste contre le fond
        // effectif (catalogue : couleur defaut assortie).
        // Le fond n'existe que si AnimationFillBrush est pose
        // (opt-in, couleur + alpha tels quels).
        Brush basePinceau = PinceauVisible(element);
        var pinceau = basePinceau.CloneCurrentValue();
        pinceau.Opacity = 0.95;
        Brush? remplissage = PinceauFond(element);
        var echelle = new ScaleTransform(0.12, 0.12);
        var ellipse = new Ellipse
        {
            Width = rayon * 2, Height = rayon * 2, Fill = remplissage,
            Stroke = pinceau, StrokeThickness = propage ? 4 : 3.5,
            RenderTransform = echelle, RenderTransformOrigin = new Point(0.5, 0.5),
            IsHitTestVisible = false
        };
        var toile = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        // Ripple borne suit les coins du controle (v0.2.5) ;
        // RippleOut propage hors boite, pas de clip.
        if (!propage)
            toile.Clip = GeometrieArrondie(new Rect(0, 0, w, h),
                CoinElement(element));
        System.Windows.Controls.Canvas.SetLeft(ellipse, centre.X - rayon);
        System.Windows.Controls.Canvas.SetTop(ellipse, centre.Y - rayon);
        toile.Children.Add(ellipse);
        AdornerEphemere(element, toile, _ =>
        {
            Animer(echelle, ScaleTransform.ScaleXProperty, 1, dureeEffet, element);
            Animer(echelle, ScaleTransform.ScaleYProperty, 1, dureeEffet, element);
            Cles(ellipse, UIElement.OpacityProperty, element, dureeEffet,
                (0, 1), (0.55, 0.9), (1, 0));
            if (propage)
                Animer(ellipse, Shape.StrokeThicknessProperty, 1.5, dureeEffet, element);
        }, dureeEffet, debord: propage ? rayon : 0);
    }

    private static System.Windows.Controls.Border BordHalo(FrameworkElement element,
        double force, bool anneau, bool fond = true)
    {
        var pinceau = PinceauVisible(element).CloneCurrentValue();
        // Boite visee : partie (case / pastille) ou element
        // entier ; forme = CornerRadius reel, ajuste de
        // l'expansion (halo flou +5) ou du retrait (anneau -1).
        FrameworkElement? cible = CibleHalo(element);
        double w = Math.Max(1, element.ActualWidth);
        double h = Math.Max(1, element.ActualHeight);
        double coinX = 0, coinY = 0, cibleW = w, cibleH = h;
        CornerRadius coins = CoinElement(element);
        if (cible != null && cible.ActualWidth > 0 && cible.ActualHeight > 0)
        {
            try { Point p = cible.TranslatePoint(new Point(0, 0), element); coinX = p.X; coinY = p.Y; }
            catch { coinX = 0; coinY = 0; }
            cibleW = cible.ActualWidth;
            cibleH = cible.ActualHeight;
            coins = cible is Border bordCible
                ? bordCible.CornerRadius : CoinElement(cible);
        }
        // Anneau affleurant (v0.2.7) : expansion 0, le bord
        // exterieur de l'anneau epouse exactement la bordure
        // du controle (avant rentre de 1 px : « Ring trop
        // petit, pixels qui depassent », rapport Samuel).
        // Le trait se dessine vers l'interieur, le clip
        // adorner (boite exacte) ne coupe rien.
        double expansion = anneau ? 0 : 5;
        var marge = new Thickness(
            coinX - expansion, coinY - expansion,
            w - (coinX + cibleW) - expansion,
            h - (coinY + cibleH) - expansion);
        CornerRadius forme = CoinsBornes(coins, cibleW, cibleH, expansion);
        if (anneau)
        {
            // Anneau affleurant a la bordure (v0.2.7).
            // Fond transparent par defaut, comme Ripple
            // (decision Samuel) : fond seulement si
            // AnimationFillBrush pose (opt-in) et si l'effet
            // accepte un fond (FieldFocus = contour seul
            // toujours, aucun voile sur les caracteres).
            Brush? fondPinceau = fond ? PinceauFond(element) : null;
            return new System.Windows.Controls.Border
            {
                Background = fondPinceau,
                BorderBrush = pinceau,
                BorderThickness = new Thickness(3),
                CornerRadius = forme,
                Margin = marge,
                Opacity = 0,
                IsHitTestVisible = false
            };
        }
        // Glow : aucun fond (le fond teinte + flou tronque =
        // le rectangle neon dur), bord hors boite floute, clip
        // elargi par l'appelant (debord 16) : halo doux dont la
        // forme suit les coins du controle (v0.2.5).
        pinceau.Opacity = 0.55;
        return new System.Windows.Controls.Border
        {
            Background = null,
            BorderBrush = pinceau,
            BorderThickness = new Thickness(5),
            CornerRadius = forme,
            Margin = marge,
            Opacity = 0,
            IsHitTestVisible = false,
            Effect = new System.Windows.Media.Effects.BlurEffect
                { Radius = 9 * Math.Max(0.4, force) }
        };
    }

    // Debord de clip Glow (v0.2.7) : expansion 5 + rayon de
    // flou entier + marge, pour que le flou soit eteint
    // AVANT le bord carre du clip (a forte intensite le
    // debord fixe 16 tronquait le flou en carre parasite).
    // Force 1 : 5 + 9 + 2 = 16, inchange.
    private static double DebordGlow(double force)
        => 7 + 9 * Math.Max(0.4, force);

    private static void Halo(FrameworkElement element, double duree, double force,
        bool anneau, bool fond = true)
    {
        var bord = BordHalo(element, force, anneau, fond);
        AdornerEphemere(element, bord, _ =>
        {
            Cles(bord, UIElement.OpacityProperty, element, duree * 2.4,
                (0, 0), (0.3, Math.Min(1, force)), (0.7, Math.Min(1, force)), (1, 0));
        }, duree * 2.4, debord: anneau ? 0 : DebordGlow(force));
    }

    // Version tenue (focus/survol) : l'effet reste visible tant
    // que l'état dure, retiré par Relacher. Avant, Glow/Ring/
    // Underline/Brighten/FieldFocus jouaient un éclair de ~300 ms
    // puis disparaissaient focus encore dedans : « ne fonctionne
    // absolument pas » (Samuel).
    private static void AdornerTenu(FrameworkElement element, UIElement enfant,
        double duree, double debord = 0, double opaciteRepos = 1,
        double opaciteInitiale = 0.35)
    {
        Etat etat = EtatDe(element);
        // Emplacement selon le moment (v0.2.2) : survol et focus
        // coexistent, l'un n'ecrase plus l'autre.
        bool focus = etat.MomentEnCours == "Focus";
        Adorner? ancien = focus ? etat.AdornerFocus : etat.AdornerSurvol;
        if (ancien != null)
        {
            RetirerAdorner(element, ancien);
            if (focus) etat.AdornerFocus = null; else etat.AdornerSurvol = null;
        }
        AdornerAnimation? adorner = PoserAdorner(element, enfant, debord);
        if (adorner == null) return;
        if (focus) etat.AdornerFocus = adorner; else etat.AdornerSurvol = adorner;
        etat.Actives++;
        // Visible des la premiere image et montee courte
        // (v0.2.5, retard Glow/Ring au focus) : depart a
        // opaciteInitiale au lieu de 0, duree bornee 50-120 ms
        // quelle que soit la duree posee.
        if (enfant.Opacity < opaciteInitiale)
            enfant.Opacity = opaciteInitiale;
        // Une seule horloge (v0.2.6) : avant, montee Animer +
        // retombee ClesDelai a BeginTime futur se disputaient
        // l'opacite (SnapshotAndReplace) et Glow clignotait
        // 2-3 fois au clic. Ici : montee franche, puis repos
        // VISIBLE tant que l'etat dure (Glow 0,45 / Ring 0,65,
        // souris comme clavier : un focus clique reste un
        // focus, l'effacer rendait Ring invisible, rapport
        // Samuel v0.2.5). FieldFocus repos 1 inchange.
        if (opaciteRepos < 1)
            Cles(enfant, UIElement.OpacityProperty, element,
                Math.Max(320, duree * 2.2),
                (0, opaciteInitiale), (0.25, 1), (1, opaciteRepos));
        else
            Animer(enfant, UIElement.OpacityProperty, 1,
                Compat.Borner(duree * 0.6, 50, 120), element);
    }

    // Barre de soulignement rentree, bouts arrondis (v0.2.2) :
    // avant, pleine largeur collee au bord bas exterieur, lue
    // « sous le controle » (Underline/FieldFocus/SearchFocus).
    private static Rectangle BarreSoulignement(FrameworkElement element, double force)
    {
        double h = 3 + Math.Min(force, 2);
        return new Rectangle
        {
            Height = h,
            RadiusX = h / 2, RadiusY = h / 2,
            Fill = PinceauAnimation(element),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(10, 0, 10, 3),
            Width = Math.Max(1, element.ActualWidth - 20),
            RenderTransform = new ScaleTransform(0, 1),
            RenderTransformOrigin = new Point(0, 0.5),
            IsHitTestVisible = false
        };
    }

    private static void Souligner(FrameworkElement element, double duree, double force)
    {
        var barre = BarreSoulignement(element, force);
        var grille = new System.Windows.Controls.Grid { IsHitTestVisible = false };
        grille.Children.Add(barre);
        AdornerEphemere(element, grille, _ =>
        {
            Animer((ScaleTransform)barre.RenderTransform, ScaleTransform.ScaleXProperty, 1, duree, element);
            Cles(barre, UIElement.OpacityProperty, element, duree * 2.2,
                (0, 1), (0.6, 1), (1, 0));
        }, duree * 2.2);
    }

    // Voile d'eclaircissement discret (v0.2.5 : « tout
    // blanc » a 0,5 d'opacite) et a la forme du controle
    // (Border CornerRadius reel, plus de rectangle a coins
    // carres sur un bouton arrondi).
    private static System.Windows.Controls.Border VoileEclaircir(FrameworkElement element)
        => new()
        {
            // Contraste reel (v0.2.6) : AnimationBrush si pose,
            // sinon eclaircir un fond sombre et FONCER un fond
            // clair. Le voile blanc fixe sur bouton clair ne
            // se voyait pas du tout (catalogue, Majeur Samuel).
            Background = AnimationBrushPose(element)
                ? PinceauAnimation(element)
                : CouleurContrastee(FondEffectif(element), 1,
                    melangeSombre: 0.85, melangeClair: 0.70),
            CornerRadius = CoinElement(element),
            Opacity = 0,
            IsHitTestVisible = false
        };

    private static void Eclaircir(FrameworkElement element, double duree, double force)
    {
        var voile = VoileEclaircir(element);
        AdornerEphemere(element, voile, _ =>
        {
            Cles(voile, UIElement.OpacityProperty, element, duree * 2.4,
                (0, 0), (0.3, Math.Min(0.42, 0.34 * force)),
                (0.75, Math.Min(0.42, 0.34 * force)), (1, 0));
        }, duree * 2.4);
    }

    private static void Reflet(FrameworkElement element, double duree, double force,
        bool tenir = false)
    {
        var degrade = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0), EndPoint = new Point(1, 0)
        };
        degrade.GradientStops.Add(new GradientStop(Colors.Transparent, 0));
        degrade.GradientStops.Add(new GradientStop(
            Color.FromArgb((byte)Compat.Borner(70 * force, 0, 160), 255, 255, 255), 0.5));
        degrade.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
        // Reflet étroit et borné à la hauteur du contrôle (Samuel :
        // « trop bas », « probable 5x trop grand »).
        double w = Math.Max(1, element.ActualWidth);
        double h = Math.Max(1, element.ActualHeight);
        var voile = new Rectangle
        {
            Fill = degrade, Width = Math.Max(8, w * 0.16), Height = h,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            RenderTransform = new TranslateTransform(-w * 0.25, 0),
            IsHitTestVisible = false
        };
        var grille = new System.Windows.Controls.Grid { IsHitTestVisible = false };
        // Clip a la forme du controle (v0.2.5) : le reflet ne
        // depasse plus les coins arrondis, tenu ou balayant.
        grille.Clip = GeometrieArrondie(new Rect(0, 0, w, h),
            CoinElement(element));
        grille.Children.Add(voile);
        if (tenir)
        {
            // Survol TiltShine (v0.2.2) : reflet tenu tant que
            // la souris est la, position pilotee par Mouvement
            // avec le meme lissage que l'inclinaison — avant,
            // eclair unique de 360 ms, desynchronise ensuite.
            var deplacement = (TranslateTransform)voile.RenderTransform;
            deplacement.X = w / 2 - voile.Width / 2;
            Etat etat = EtatDe(element);
            etat.RefletTenu = deplacement;
            etat.RefletLargeur = voile.Width;
            etat.RefletGrille = grille;
            etat.RefletVoile = voile;
            AdornerTenu(element, grille, duree);
            return;
        }
        AdornerEphemere(element, grille, _ =>
        {
            Animer((TranslateTransform)voile.RenderTransform,
                TranslateTransform.XProperty,
                Math.Max(0, w - voile.Width), duree * 2.4, element);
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
        // Notre groupe = echelle puis translation en DERNIERES
        // positions, meme si un transform consommateur precede
        // (v0.2.2 : avant, Count == 2 empilait un nouveau groupe
        // a chaque ouverture de popup).
        if (partie.RenderTransform is TransformGroup groupe
            && groupe.Children.Count >= 2
            && groupe.Children[^1] is TranslateTransform t0
            && groupe.Children[^2] is ScaleTransform e0)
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
            // Decoche / indetermine : Pop sur la CASE seule
            // (v0.2.2) — avant, echelle sur toute la ligne,
            // origine centre : la case partait a droite
            // (« rebond droite », rapport Samuel). Repli element
            // entier seulement si template etranger.
            if (boite != null)
            {
                (ScaleTransform echelleCase, _) =
                    TransformPartie(boite, new Point(0.5, 0.5));
                Cles(echelleCase, ScaleTransform.ScaleXProperty, element, duree,
                    (0, 1), (0.4, 0.92), (1, 1));
                Cles(echelleCase, ScaleTransform.ScaleYProperty, element, duree,
                    (0, 1), (0.4, 0.92), (1, 1));
                return;
            }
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
            StrokeDashArray = new DoubleCollection { dash + 0.5, dash + 0.5 },
            StrokeDashOffset = dash + 0.5,
            Opacity = 0,
            IsHitTestVisible = false
        };
        var toile = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        toile.Children.Add(chemin);
        if (marque != null)
            Animer(marque, UIElement.OpacityProperty, 0, 1, element);
        AdornerEphemere(element, toile, _ =>
        {
            // Trace LINEAIRE (v0.2.2) : l'easing Quartic faisait
            // 87 % du trace en moitie du temps (« pointes puis
            // tout ») ; Power = 1 est l'identite. Opacite :
            // masque le point du cap rond au depart.
            Animer(chemin, Shape.StrokeDashOffsetProperty, 0, duree * 1.6, element,
                new PowerEase { Power = 1, EasingMode = EasingMode.EaseOut });
            Cles(chemin, UIElement.OpacityProperty, element, duree * 1.6,
                (0, 0), (0.08, 1), (1, 1));
        }, duree * 1.6);
        // La marque du template réapparaît à la fin du tracé.
        var minuteur = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(duree * 1.6 + 20)
        };
        minuteur.Tick += (_, _) =>
        {
            minuteur.Stop();
            if (marque != null) marque.BeginAnimation(UIElement.OpacityProperty, null);
        };
        minuteur.Start();
        // Rebond discret, aucune onde pleine largeur : Samuel,
        // « beaucoup trop prononcé, part trop à gauche, glitch de
        // Collision » — le Ripple centré case mais rayonné à tout
        // le contrôle (libellé compris) était le coupable.
        (ScaleTransform echelleBoite, _) = TransformPartie(boite, new Point(0.5, 0.5));
        Cles(echelleBoite, ScaleTransform.ScaleXProperty, element, duree * 1.6,
            (0, 1), (0.45, 1 + 0.06 * force), (0.75, 1 - 0.02 * force), (1, 1));
        Cles(echelleBoite, ScaleTransform.ScaleYProperty, element, duree * 1.6,
            (0, 1), (0.45, 1 + 0.06 * force), (0.75, 1 - 0.02 * force), (1, 1));
    }

    // Signature ToggleSwitch : la pastille s'étire comme une
    // goutte pendant le glissement (marge animée par le contrôle,
    // 150 ms) puis se reforme.
    private static void Goutte(FrameworkElement element, double duree, double force)
    {
        FrameworkElement? pastille = Partie(element, "PART_Thumb");
        // Plus moue et plus ample (v0.2.5, demande Samuel) :
        // etirement franc, contre-ecrasement, rebond residuel,
        // duree allongee — une goutte qui se reforme en
        // oscillant, pas un simple scale aller-retour. Le sens
        // suit l'etat (coche = vers la droite en LTR).
        double sens = element is ToggleButton bascule && bascule.IsChecked == true
            ? 1 : -1;
        if (element.FlowDirection == FlowDirection.RightToLeft) sens = -sens;
        if (pastille == null)
        {
            // Repli catalogue (bouton cible) : etirement goutte
            // de l'element entier, visible — avant, rien du tout.
            AssurerTransform(element, EtatDe(element));
            Etat et = EtatDe(element);
            Cles(et.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 2,
                (0, 1), (0.35, 1 + 0.16 * force), (0.62, 1 - 0.05 * force),
                (0.85, 1 + 0.02 * force), (1, 1));
            Cles(et.Echelle!, ScaleTransform.ScaleYProperty, element, duree * 2,
                (0, 1), (0.35, Math.Max(0.72, 1 - 0.14 * force)),
                (0.62, 1 + 0.05 * force), (1, 1));
            Cles(et.Translation!, TranslateTransform.XProperty, element, duree * 2,
                (0, -sens * 3 * force), (0.5, sens * 2 * force), (1, 0));
            return;
        }
        (ScaleTransform echelle, TranslateTransform translation) =
            TransformPartie(pastille, new Point(0.5, 0.5));
        Cles(echelle, ScaleTransform.ScaleXProperty, element, duree * 1.9,
            (0, 1), (0.35, 1 + 0.30 * force), (0.62, 1 - 0.07 * force),
            (0.85, 1 + 0.03 * force), (1, 1));
        Cles(echelle, ScaleTransform.ScaleYProperty, element, duree * 1.9,
            (0, 1), (0.35, Math.Max(0.62, 1 - 0.20 * force)),
            (0.62, 1 + 0.08 * force), (0.85, 1 - 0.02 * force), (1, 1));
        Cles(translation, TranslateTransform.XProperty, element, duree * 1.9,
            (0, -sens * 2.5 * force), (0.5, sens * 1.5 * force), (1, 0));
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
            Cles(et.Echelle!, ScaleTransform.ScaleYProperty, element, duree * 1.6,
                (0, Math.Max(0.6, 1 - 0.16 * force)), (0.6, 1 + 0.05 * force), (1, 1));
            return;
        }
        bool versHaut = element is ExpanderCustom e2 && e2.ExpandDirection == ExpandDirection.Up;
        (ScaleTransform echelle, TranslateTransform translation) =
            TransformPartie(contenu, new Point(0.5, versHaut ? 1 : 0));
        double signe = versHaut ? 1 : -1;
        // Plus prononcé (Samuel : « l'effet n'est pas assez
        // prononcé ») : départ compressé, dépassement net.
        Cles(echelle, ScaleTransform.ScaleYProperty, element, duree * 1.8,
            (0, Math.Max(0.45, 1 - 0.24 * force)), (0.6, 1 + 0.06 * force),
            (0.82, 1 - 0.02 * force), (1, 1));
        Cles(translation, TranslateTransform.YProperty, element, duree * 1.8,
            (0, signe * 16 * force), (0.6, -signe * 4 * force), (1, 0));
        Cles(contenu, UIElement.OpacityProperty, element, duree * 1.8,
            (0, 0.1), (1, 1));
    }


    // -----------------------------------------------------------------
    // Signatures vague 2 (v0.2.0) — transform/opacité/adorner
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
                    (0, 0.1), (0.6, 1 + 0.16 * force), (1, 1));
                Cles(echelle, ScaleTransform.ScaleYProperty, element, duree * 1.5,
                    (0, 0.1), (0.6, 1 + 0.16 * force), (1, 1));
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
            // Anneau contenu (Samuel : « il s'éloigne trop d'un
            // coup ») mais plus coupe par la boite (v0.2.2 :
            // debord fini cote * 0.35, cible bornee).
            double cible = 1 + 0.45 * Math.Min(force, 1.6);
            Animer((ScaleTransform)anneau.RenderTransform, ScaleTransform.ScaleXProperty, cible, duree * 1.8, element);
            Animer((ScaleTransform)anneau.RenderTransform, ScaleTransform.ScaleYProperty, cible, duree * 1.8, element);
            Animer(anneau, UIElement.OpacityProperty, 0, duree * 1.8, element);
        }, duree * 1.8, debord: cote * 0.35);
    }

    // Rating : étoiles en cascade une par une + éclat (mini onde).
    private static void CascadeEtoiles(FrameworkElement element, double duree, double force)
    {
        List<FrameworkElement> etoiles = Enfants(Partie(element, "PART_StarsPanel"));
        if (etoiles.Count == 0) { PopRepli(element, duree, force); return; }
        double pas = duree * 0.45;
        for (int i = 0; i < etoiles.Count; i++)
            PopPartie(element, etoiles[i], duree * 1.3, force, i * pas, 0.30);
        // Aucun Ripple (Samuel : « retirer le ripple »).
    }

    // Toast : entrée rebond + titre/icône qui pop. Ne touche ni
    // ZIndex, ni span, ni hit-test (transform/opacité seulement).
    private static void RebondToast(FrameworkElement element, double duree, double force)
    {
        AssurerTransform(element, EtatDe(element));
        Etat et = EtatDe(element);
        Cles(et.Translation!, TranslateTransform.YProperty, element, duree * 2.2,
            (0, 14 * force), (0.55, -4 * force), (0.78, 2 * force), (1, 0));
        Cles(et.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 2.2,
            (0, Math.Max(0.7, 1 - 0.06 * force)), (0.6, 1 + 0.025 * force), (1, 1));
        Cles(et.Echelle!, ScaleTransform.ScaleYProperty, element, duree * 2.2,
            (0, Math.Max(0.7, 1 - 0.06 * force)), (0.6, 1 + 0.025 * force), (1, 1));
        Cles(element, UIElement.OpacityProperty, element, duree * 1.2,
            (0, 0), (1, OpaciteBase(element, et)));
        FrameworkElement? titre = Partie(element, "PART_TitleText");
        if (titre != null)
        {
            // Titre ancré à gauche et pop discret : avant, échelle
            // 1,22 centrée, le titre sortait de la boîte (Samuel).
            (ScaleTransform echelleTitre, _) = TransformPartie(titre, new Point(0, 0.5));
            ClesDelai(echelleTitre, ScaleTransform.ScaleXProperty, element, duree * 1.4,
                duree * 0.35, (0, 1), (0.45, 1 + 0.06 * force), (1, 1));
            ClesDelai(echelleTitre, ScaleTransform.ScaleYProperty, element, duree * 1.4,
                duree * 0.35, (0, 1), (0.45, 1 + 0.06 * force), (1, 1));
        }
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

    // Efface les horloges PopupUnfold et remet l'enfant du
    // popup a l'identite (v0.2.6, voir SurOuvertureInterne).
    private static void NettoyerPopup(FrameworkElement element)
    {
        FrameworkElement? enfant = EnfantPopup(element);
        if (enfant == null) return;
        (ScaleTransform echelle, TranslateTransform translation) =
            TransformPartie(enfant, new Point(0.5, 0));
        echelle.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        echelle.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        translation.BeginAnimation(TranslateTransform.YProperty, null);
        enfant.BeginAnimation(UIElement.OpacityProperty, null);
        echelle.ScaleX = 1;
        echelle.ScaleY = 1;
        translation.Y = 0;
        enfant.Opacity = 1;
    }

    private static FrameworkElement? EnfantPopup(FrameworkElement element)
    {
        foreach (string nom in new[] { "PART_Popup", "PART_CalendarPopup", "PART_TimePopup", "PART_SuggestionPopup" })
        {
            if (Partie(element, nom) is System.Windows.Controls.Primitives.Popup popup
                && popup.Child is FrameworkElement fe)
                return fe;
        }
        return null;
    }

    // Popups : dépliage depuis le bouton (échelle Y origine haut +
    // translation + opacité sur l'enfant du Popup, aucun layout).
    // L'état initial est posé en synchrone par SurOuvertureInterne
    // (v0.2.2) : ces keyframes repartent des mêmes valeurs.
    private static void DepliePopup(FrameworkElement element, double duree, double force)
    {
        FrameworkElement? enfant = EnfantPopup(element);
        if (enfant == null) { PopRepli(element, duree, force); return; }
        (ScaleTransform echelle, TranslateTransform translation) =
            TransformPartie(enfant, new Point(0.5, 0));
        // Vertical doux seul (v0.2.5) : ScaleX force a 1 (efface
        // tout ecrasement lateral residuel d'une ouverture
        // precedente), depart deja lisible (opacite 0,20,
        // echelle 0,82) pour ne pas donner l'impression d'un
        // popup qui apparait de cote puis se recale pendant
        // que sa largeur se mesure (1re ouverture Combo /
        // Date / Time / Color / AutoComplete). Opacite de
        // depart 0,20 (CI414), alignee sur l'etat synchrone
        // pose par SurOuvertureInterne.
        Cles(echelle, ScaleTransform.ScaleYProperty, element, duree * 1.6,
            (0, Math.Max(0.82, 1 - 0.18 * force)), (0.7, 1 + 0.01 * force), (1, 1));
        Cles(echelle, ScaleTransform.ScaleXProperty, element, duree * 1.6,
            (0, 1), (1, 1));
        Cles(translation, TranslateTransform.YProperty, element, duree * 1.6,
            (0, -4 * force), (1, 0));
        Cles(enfant, UIElement.OpacityProperty, element, duree * 1.6,
            (0, 0.20), (1, 1));
    }

    // ProgressBar : rayures défilantes SEULEMENT sur la partie
    // couleur + tête liquide collée au bout réel, suivie par
    // image (v0.2.2, rapport Samuel : rayures dépassaient de
    // ~5 px haut/bas et traversaient la piste vide, tête figée
    // à l'ancienne valeur, recul à l'envers). Adorner unique
    // réutilisé pendant le glissement. Aucun layout, aucun
    // plafond d'images.
    private static void VagueLiquide(FrameworkElement element, double duree, double force)
    {
        Etat etat = EtatDe(element);
        FrameworkElement? remplissage = Partie(element, "PART_FillBorder");
        FrameworkElement? piste = Partie(element, "PART_TrackBorder");
        double w = Math.Max(1, element.ActualWidth);
        double h = Math.Max(1, element.ActualHeight);
        double barH = piste?.ActualHeight > 0 ? piste.ActualHeight
            : element is ProgressBarCustom pb ? pb.BarHeight : h;
        barH = Math.Max(1, barH);
        double haut = (h - barH) / 2;
        double valeur = element is ProgressBarCustom barre2 ? barre2.Value : 0;
        int sens = double.IsNaN(etat.DerniereValeur) || valeur >= etat.DerniereValeur ? 1 : -1;
        etat.DerniereValeur = valeur;
        etat.Sens = sens;

        // Déjà en vol : on met à jour sens + clip + tête, pas de
        // second adorner (avant : garde IsAnimating = tête figée
        // 360 ms puis saut).
        if (etat.AdornerVague != null)
        {
            etat.SuiviVague?.Invoke();
            return;
        }

        Brush source = element is ProgressBarCustom barre && barre.FillBrush != null
            ? barre.FillBrush : PinceauAccent(element);
        // Vagues contrastees derivees de la couleur de
        // remplissage (v0.2.5) : avant, meme couleur a 0,40
        // sur le remplissage = invisible. Melange adouci
        // (CI414 : 0,75/0,55 delavait la barre) : sombre
        // 0,30, clair 0,45, opacite rayures 0,70.
        Brush pinceau = CouleurContrastee(source, 0.70,
            melangeSombre: 0.30, melangeClair: 0.45);
        double pas = Math.Max(9, barH * 0.85);
        // Clip fixe, defilement interne (v0.2.7, rapport
        // Samuel : lignes LiquidWave replacees/decalees) :
        // avant, le meme Canvas portait le Clip ET le
        // RenderTransform de defilement — le clip bougeait
        // avec les rayures (+/- pas/2), depassant le
        // remplissage d'un cote et laissant un trou de
        // l'autre. Ici le groupe exterieur porte le clip
        // (jamais transforme), la toile interne defile.
        var groupe = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        var rayures = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        groupe.Children.Add(rayures);
        for (double x = -pas * 2; x < w + pas * 2; x += pas)
        {
            var rayure = new Rectangle
            {
                Width = pas * 0.42,
                // Assez haute pour couvrir la barre une fois
                // inclinée, mais le clip la borne à la barre
                // couleur : plus aucun dépassement visible.
                Height = barH * 1.8,
                Fill = pinceau,
                RenderTransform = new RotateTransform(24),
                RenderTransformOrigin = new Point(0.5, 0.5),
                IsHitTestVisible = false
            };
            System.Windows.Controls.Canvas.SetLeft(rayure, x);
            System.Windows.Controls.Canvas.SetTop(rayure, haut - barH * 0.4);
            rayures.Children.Add(rayure);
        }
        var echelleTete = new ScaleTransform(1, 1);
        var positionTete = new TranslateTransform(0, 0);
        var groupeTete = new TransformGroup();
        groupeTete.Children.Add(echelleTete);
        groupeTete.Children.Add(positionTete);
        // Boule plus grosse (v0.2.5) : diametre ~barre entiere,
        // coeur contraste cerne de la couleur source.
        var tete = new Ellipse
        {
            Width = barH * 0.95, Height = barH * 0.95,
            Fill = CouleurContrastee(source, 0.95,
                melangeSombre: 0.30, melangeClair: 0.45),
            Stroke = source.CloneCurrentValue(),
            StrokeThickness = 2,
            RenderTransform = groupeTete,
            RenderTransformOrigin = new Point(0.5, 0.5),
            IsHitTestVisible = false
        };
        var toile = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        toile.Children.Add(groupe);
        toile.Children.Add(tete);
        var defilementRayures = new TranslateTransform(0, 0);
        rayures.RenderTransform = defilementRayures;
        // Coin reel du remplissage (v0.2.5) : le bout est
        // coin + largeur, pas la seule largeur — un remplissage
        // decale (marge, cadre) mettait la boule en recul.
        double coinX = 0, coinY = haut;
        if (remplissage != null)
        {
            try
            {
                Point coin = remplissage.TranslatePoint(new Point(0, 0), element);
                coinX = coin.X;
                if (remplissage.ActualHeight > 0) coinY = coin.Y;
            }
            catch { /* garde le calcul centre */ }
        }
        CornerRadius coinsBarre = piste is Border bordPiste
            ? bordPiste.CornerRadius : CoinElement(element);
        double dernierBout = double.NaN;
        void Suivre()
        {
            // Coin recalcule (v0.2.7) : un deplacement de
            // layout pendant l'effet (marge, cadre) laissait
            // clip et tete a l'ancien coin.
            if (remplissage != null)
            {
                try
                {
                    Point coin = remplissage.TranslatePoint(new Point(0, 0), element);
                    coinX = coin.X;
                    if (remplissage.ActualHeight > 0) coinY = coin.Y;
                }
                catch { /* garde le dernier coin connu */ }
            }
            double bout = remplissage != null && remplissage.ActualWidth > 0
                ? Math.Min(Math.Max(1, element.ActualWidth),
                    coinX + remplissage.ActualWidth)
                : Math.Max(1, element.ActualWidth) * 0.5;
            if (Math.Abs(bout - dernierBout) < 0.01) return;
            dernierBout = bout;
            // Rayures SEULEMENT sur la partie couleur (Samuel),
            // clip a la forme arrondie de la barre (v0.2.5).
            // Position par transform, clip seulement si le bout
            // bouge : Canvas.SetLeft par image = layout thrash
            // (CI 392 ANIM-20, 19 LayoutUpdated).
            groupe.Clip = GeometrieArrondie(
                new Rect(coinX, coinY, Math.Max(0, bout - coinX), barH),
                CoinsBornes(coinsBarre, Math.Max(1, bout - coinX), barH));
            positionTete.X = bout - barH * 0.475;
            positionTete.Y = coinY + (barH - barH * 0.95) / 2;
        }
        etat.SuiviVague = Suivre;
        Suivre();

        AdornerAnimation? adorner = PoserAdorner(element, toile);
        if (adorner == null) { etat.SuiviVague = null; return; }
        etat.AdornerVague = adorner;
        etat.Actives++;
        var debut = DateTime.UtcNow;
        bool termine = false;
        EventHandler? parImage = null;
        parImage = (_, _) =>
        {
            if (termine) return;
            double ecoule = (DateTime.UtcNow - debut).TotalMilliseconds;
            if (etat.AdornerVague == null || ecoule > duree * 2.4)
            {
                termine = true;
                System.Windows.Media.CompositionTarget.Rendering -= parImage;
                if (etat.AdornerVague != null)
                {
                    etat.Actives = Math.Max(0, etat.Actives - 1);
                    etat.AdornerVague = null;
                    etat.SuiviVague = null;
                    RetirerAdorner(element, adorner);
                }
                return;
            }
            Suivre(); // tête collée au bout réel, chaque image
            double phase = (ecoule / Math.Max(60, duree * 2.4)) % 1.0;
            // Muter le transform existant : un nouvel objet par
            // image re-arrangeait l'adorner (layout thrash
            // CI 392/393 ANIM-20, 19 LayoutUpdated).
            defilementRayures.X = etat.Sens * (phase * pas - pas / 2);
        };
        System.Windows.Media.CompositionTarget.Rendering += parImage;
        // Boule qui grossit franchement (v0.2.5).
        Cles(echelleTete, ScaleTransform.ScaleXProperty,
            element, duree * 2.4, (0, 1), (0.45, 1 + 0.70 * force),
            (0.75, 1 + 0.25 * force), (1, 1));
        Cles(echelleTete, ScaleTransform.ScaleYProperty,
            element, duree * 2.4, (0, 1), (0.45, 1 + 0.70 * force),
            (0.75, 1 + 0.25 * force), (1, 1));
        Cles(toile, UIElement.OpacityProperty, element, duree * 2.4,
            (0, 1), (0.8, 1), (1, 0));
    }

    // CircularProgressBar : tête lumineuse + traînée en adorner,
    // centrées sur le vrai trait (rayon = (min - 2 -
    // RingThickness) / 2, épaisseur = RingThickness, couleur =
    // FillBrush) et suivies par image pendant le glissement
    // (v0.2.2, rapport Samuel : pas centré, tête à l'ancienne
    // position). Géométrie/alignement v0.1.89 intouchés, aucun
    // plafond d'images (leçon v0.1.90 : pas de DesiredFrameRate).
    private static void Comete(FrameworkElement element, double duree, double force)
    {
        Etat etat = EtatDe(element);
        double w = Math.Max(1, element.ActualWidth), h = Math.Max(1, element.ActualHeight);
        double centreX = w / 2, centreY = h / 2;
        bool circulaireVrai = element is CircularProgressBarCustom;
        var circulaire = element as CircularProgressBarCustom;
        double epaisseur = circulaireVrai
            ? Compat.Borner(circulaire!.RingThickness, 1, Math.Min(w, h) / 2) : 5;
        double rayonX = circulaireVrai
            ? Math.Max(1, (Math.Min(w, h) - 2 - circulaire!.RingThickness) / 2)
            : Math.Max(6, w / 2 - 6);
        double rayonY = circulaireVrai ? rayonX : Math.Max(4, h / 2 - 4);
        double valeur = circulaire?.Value ?? 0;
        int sens = double.IsNaN(etat.DerniereValeur) || valeur >= etat.DerniereValeur ? 1 : -1;
        etat.DerniereValeur = valeur;
        etat.Sens = sens;

        if (etat.AdornerComete != null)
        {
            etat.SuiviComete?.Invoke();
            return;
        }

        Brush source = circulaire?.FillBrush ?? PinceauAccent(element);
        // Trainee et tete contrastees derivees (v0.2.5) : meme
        // couleur que l'arc a 0,55 = invisible sur l'arc.
        Brush contraste = CouleurContrastee(source, 0.95);
        var trainee = new Path
        {
            Stroke = contraste, StrokeThickness = Math.Max(2, epaisseur * 0.75),
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Opacity = 0.95, IsHitTestVisible = false
        };
        double diametre = Math.Max(10, Math.Min(w, h) * 0.18);
        var echelleTete = new ScaleTransform(1, 1);
        var positionTete = new TranslateTransform(0, 0);
        var groupeTete = new TransformGroup();
        groupeTete.Children.Add(echelleTete);
        groupeTete.Children.Add(positionTete);
        var tete = new Ellipse
        {
            Width = diametre, Height = diametre, Fill = contraste,
            Stroke = source.CloneCurrentValue(), StrokeThickness = 1.5,
            RenderTransform = groupeTete,
            RenderTransformOrigin = new Point(0.5, 0.5),
            // Flou leger seulement : a 3*force la tete paraissait
            // en recul / diffuse derriere le bout de l'arc.
            Effect = new System.Windows.Media.Effects.BlurEffect
                { Radius = 1.2 * Math.Max(0.4, force) },
            IsHitTestVisible = false
        };
        var toile = new System.Windows.Controls.Canvas { IsHitTestVisible = false };
        toile.Children.Add(trainee);
        toile.Children.Add(tete);
        double dernierAngle = double.NaN;

        // Centre reel de la piste (v0.2.5) : PART_TrackEllipse
        // si present, sinon centre de la boite.
        if (Partie(element, "PART_TrackEllipse") is { } pisteEllipse
            && pisteEllipse.ActualWidth > 0)
        {
            try
            {
                Point coinPiste = pisteEllipse.TranslatePoint(new Point(0, 0), element);
                centreX = coinPiste.X + pisteEllipse.ActualWidth / 2;
                centreY = coinPiste.Y + pisteEllipse.ActualHeight / 2;
            }
            catch { /* garde le centre de boite */ }
        }
        void Suivre()
        {
            double fraction = 0.5, depart = -90;
            if (circulaire != null)
            {
                double plage = circulaire.Maximum - circulaire.Minimum;
                if (Compat.EstFini(plage) && plage > 0 && Compat.EstFini(circulaire.Value))
                    fraction = Compat.Borner((circulaire.Value - circulaire.Minimum) / plage, 0, 1);
                if (Compat.EstFini(circulaire.StartAngle)) depart = circulaire.StartAngle;
            }
            // Tete exactement AU bout de l'arc (CI414 :
            // avance d'angle retiree, elle decollait la tete
            // de l'extremite reelle de l'arc).
            double angleTete = (depart + fraction * 360) * Math.PI / 180;
            // Geometrie/position seulement si l'angle bouge :
            // Path.Data + Canvas.SetLeft par image = layout
            // thrash (CI 392 ANIM-20).
            if (Math.Abs(angleTete - dernierAngle) < 0.0001) return;
            dernierAngle = angleTete;
            double balayage = 55 * Math.Min(force, 2) * Math.PI / 180;
            // Traînée derrière la tête, du côté d'où elle vient :
            // valeur qui recule = traînée de l'autre côté.
            double a0 = angleTete - etat.Sens * balayage;
            var p0 = new Point(centreX + rayonX * Math.Cos(a0), centreY + rayonY * Math.Sin(a0));
            var p1 = new Point(centreX + rayonX * Math.Cos(angleTete), centreY + rayonY * Math.Sin(angleTete));
            trainee.Data = new PathGeometry(new[]
            {
                new PathFigure(p0, new PathSegment[]
                {
                    new ArcSegment(p1, new Size(rayonX, rayonY), 0, false,
                        etat.Sens >= 0 ? SweepDirection.Clockwise
                                       : SweepDirection.Counterclockwise, true)
                }, false)
            });
            positionTete.X = p1.X - diametre / 2;
            positionTete.Y = p1.Y - diametre / 2;
        }
        etat.SuiviComete = Suivre;
        Suivre();

        AdornerAnimation? adorner = PoserAdorner(element, toile);
        if (adorner == null) { etat.SuiviComete = null; return; }
        etat.AdornerComete = adorner;
        etat.Actives++;
        var debut = DateTime.UtcNow;
        bool termine = false;
        EventHandler? parImage = null;
        parImage = (_, _) =>
        {
            if (termine) return;
            double ecoule = (DateTime.UtcNow - debut).TotalMilliseconds;
            if (etat.AdornerComete == null || ecoule > duree * 2.6)
            {
                termine = true;
                System.Windows.Media.CompositionTarget.Rendering -= parImage;
                if (etat.AdornerComete != null)
                {
                    etat.Actives = Math.Max(0, etat.Actives - 1);
                    etat.AdornerComete = null;
                    etat.SuiviComete = null;
                    RetirerAdorner(element, adorner);
                }
                return;
            }
            Suivre();
        };
        System.Windows.Media.CompositionTarget.Rendering += parImage;
        Cles(echelleTete, ScaleTransform.ScaleXProperty,
            element, duree * 2.6, (0, 0.8), (0.45, 1 + 0.55 * force), (1, 1));
        Cles(echelleTete, ScaleTransform.ScaleYProperty,
            element, duree * 2.6, (0, 0.8), (0.45, 1 + 0.55 * force), (1, 1));
        Cles(toile, UIElement.OpacityProperty, element, duree * 2.6,
            (0, 1), (0.75, 1), (1, 0));
    }

    // SegmentedControl : la pastille sélectionnée glisse depuis
    // l'ancien segment (vrai trajet entre centres, v0.2.2) et
    // s'étire, bornée aux extrémités du contrôle (avant, trajet
    // fixe + dépassement sortaient du contrôle au premier/
    // dernier segment, rapport Samuel).
    private static void Pastille(FrameworkElement element, double duree, double force)
    {
        List<FrameworkElement> segments = Enfants(Partie(element, "PART_SegmentsPanel"));
        int index = element is SegmentedControlCustom seg ? seg.SelectedIndex : -1;
        if (segments.Count == 0 || index < 0 || index >= segments.Count)
        { PopRepli(element, duree, force); return; }
        Etat etat = EtatDe(element);
        int sens = etat.Sens >= 0 ? 1 : -1;
        FrameworkElement actif = segments[index];
        (ScaleTransform echelle, TranslateTransform translation) =
            TransformPartie(actif, new Point(0.5, 0.5));
        Point coinActif;
        try { coinActif = actif.TranslatePoint(new Point(0, 0), element); }
        catch { coinActif = new Point(0, 0); }
        double largeur = Math.Max(1, element.ActualWidth);
        double decalageMin = -coinActif.X;
        double decalageMax = largeur - (coinActif.X + actif.ActualWidth);
        double depart;
        int ancien = etat.IndexPrecedent;
        if (ancien >= 0 && ancien < segments.Count && ancien != index)
        {
            // Vrai glissement depuis l'ancien segment.
            Point coinAncien;
            try { coinAncien = segments[ancien].TranslatePoint(new Point(0, 0), element); }
            catch { coinAncien = coinActif; }
            double centreActif = coinActif.X + actif.ActualWidth / 2;
            double centreAncien = coinAncien.X + segments[ancien].ActualWidth / 2;
            depart = centreAncien - centreActif;
        }
        else
        {
            double trajet = Math.Min(
                Math.Max(10, actif.ActualWidth * 0.45) * Math.Min(force, 1.6),
                sens > 0 ? coinActif.X : Math.Max(0, decalageMax));
            depart = -sens * Math.Max(0, trajet);
        }
        depart = Compat.Borner(depart, decalageMin, Math.Max(decalageMin, decalageMax));
        // Coins pleins pendant le glissement (v0.2.5, « corner
        // milieu ») : un segment du milieu a des coins carres
        // (segments colles) et un segment d'extremite des coins
        // d'un seul cote ; en glissant au milieu, la pastille
        // paraissait carree / de travers. On lui donne le
        // CornerRadius complet du controle le temps du trajet,
        // restaure a la fin si personne ne l'a retouche.
        if (actif is Border bordActif)
        {
            CornerRadius coinsAvant = bordActif.CornerRadius;
            CornerRadius coinsPleins = CoinsBornes(CoinElement(element),
                Math.Max(1, actif.ActualWidth), Math.Max(1, actif.ActualHeight));
            if (coinsPleins != coinsAvant)
            {
                bordActif.CornerRadius = coinsPleins;
                var minuteurCoins = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(duree * 1.6 + 30)
                };
                minuteurCoins.Tick += (_, _) =>
                {
                    minuteurCoins.Stop();
                    try
                    {
                        if (bordActif.CornerRadius == coinsPleins)
                            bordActif.CornerRadius = coinsAvant;
                    }
                    catch { /* segment reconstruit / detache */ }
                };
                minuteurCoins.Start();
            }
        }
        double depassement = Compat.Borner(sens * 3 * force,
            decalageMin, Math.Max(decalageMin, decalageMax));
        bool extremite = index == 0 || index == segments.Count - 1;
        Cles(translation, TranslateTransform.XProperty, element, duree * 1.6,
            (0, depart), (0.72, depassement), (1, 0));
        Cles(echelle, ScaleTransform.ScaleXProperty, element, duree * 1.6,
            (0, 1), (0.45, extremite ? 1.10 : 1 + 0.16 * force), (1, 1));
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
                    // En tete : TransformPartie reconnait notre
                    // echelle/translation en dernieres positions.
                    groupe.Children.Insert(0, rotation);
                }
                Cles(rotation, RotateTransform.AngleProperty, element, duree * 1.8,
                    (0, -22 * force), (0.6, 8 * force), (1, 0));
            }
        }
        // Pas de soulignement (v0.2.2) : parasite au focus
        // (rapport Samuel) ; Underline/FieldFocus restent
        // disponibles en posant FocusAnimation explicitement.
    }

    // Slider / RangeSlider : pouce(s) grossissent (survol tenu,
    // glisser, ou pop ponctuel). ScrollViewer (v0.2.2) : pouces
    // des barres, échelle sur l'axe transversal seulement pour
    // ne pas déformer la longueur.
    private static void Pouce(FrameworkElement element, double duree, double force, bool tenir)
    {
        var pouces = new List<(FrameworkElement Pouce, bool? Vertical)>();
        foreach (string nom in new[] { "PART_Thumb", "PART_LowerThumb", "PART_UpperThumb" })
            if (Partie(element, nom) is { } pouce) pouces.Add((pouce, null));
        if (pouces.Count == 0)
        {
            foreach ((string nom, bool vertical) in new[]
                     { ("PART_VerticalScrollBar", true), ("PART_HorizontalScrollBar", false) })
            {
                FrameworkElement? barre = Partie(element, nom);
                if (barre != null && Partie(barre, "thumbBorder") is { } pouceBarre)
                    pouces.Add((pouceBarre, vertical));
            }
        }
        if (pouces.Count == 0) { PopRepli(element, duree, force); return; }
        foreach ((FrameworkElement pouce, bool? vertical) in pouces)
        {
            (ScaleTransform echelle, _) = TransformPartie(pouce, new Point(0.5, 0.5));
            bool axeX = vertical != false;
            bool axeY = vertical != true;
            if (tenir)
            {
                if (axeX) Animer(echelle, ScaleTransform.ScaleXProperty, 1 + 0.28 * force, duree, element);
                if (axeY) Animer(echelle, ScaleTransform.ScaleYProperty, 1 + 0.28 * force, duree, element);
            }
            else
            {
                if (axeX) Cles(echelle, ScaleTransform.ScaleXProperty, element, duree * 1.5,
                    (0, 1), (0.45, 1 + 0.28 * force), (1, 1));
                if (axeY) Cles(echelle, ScaleTransform.ScaleYProperty, element, duree * 1.5,
                    (0, 1), (0.45, 1 + 0.28 * force), (1, 1));
            }
        }
    }

    // -----------------------------------------------------------------
    // Lecture
    // -----------------------------------------------------------------
    internal static bool Play(FrameworkElement element, string? name, Point? origine, bool tenir = false)
    {
        Compat.ThrowIfNull(element);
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
        Compat.ThrowIfNull(element);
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
            case "Magnetic":
                MagnetiqueDemarrer(element, origine, tenir);
                break;
            case "Ripple":
            case "RippleOut":
                Ripple(element, origine, duree, force,
                    propage: nom == "RippleOut");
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
            case "Glow":
                // Repos selon l'origine du focus (v0.2.5) : clic
                // souris = pulse puis effacement complet (plus
                // de halo persistant), clavier = reste lisible.
                if (tenir) AdornerTenu(element, BordHalo(element, force, anneau: false),
                    duree, debord: DebordGlow(force),
                    opaciteRepos: 0.45);
                else Halo(element, duree, force, anneau: false);
                break;
            case "Ring":
                if (tenir) AdornerTenu(element, BordHalo(element, force, anneau: true),
                    duree,
                    opaciteRepos: 0.65);
                else Halo(element, duree, force, anneau: true);
                break;
            case "Underline":
                if (tenir)
                {
                    var barreTenue = BarreSoulignement(element, force);
                    var grilleTenue = new System.Windows.Controls.Grid { IsHitTestVisible = false };
                    grilleTenue.Children.Add(barreTenue);
                    AdornerTenu(element, grilleTenue, duree);
                    // La ligne se dessine a la pose (avant : barre
                    // pleine d'un coup, seul le conteneur fondait).
                    Animer((ScaleTransform)barreTenue.RenderTransform,
                        ScaleTransform.ScaleXProperty, 1, duree, element);
                }
                else Souligner(element, duree, force);
                break;
            case "Brighten":
                if (tenir)
                {
                    var voileTenu = VoileEclaircir(element);
                    AdornerTenu(element, voileTenu, duree,
                        opaciteInitiale: 0.05);
                    // Opacite cible discrete (v0.2.5, « tout
                    // blanc »), pas 1 : AdornerTenu vise 1, cette
                    // animation-ci reprend la main sur le voile.
                    Animer(voileTenu, UIElement.OpacityProperty,
                        Math.Min(0.36, 0.26 * force), duree, element);
                }
                else Eclaircir(element, duree, force);
                break;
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
                // Anneau contour SEUL (v0.2.5) : plus de
                // soulignement ni de fond teinte — le fond et la
                // barre passaient sur les caracteres (RichTextBox
                // « parasite »). Underline reste disponible en
                // posant FocusAnimation="Underline" explicitement.
                if (tenir)
                    AdornerTenu(element,
                        BordHalo(element, force, anneau: true, fond: false),
                        duree);
                else
                    Halo(element, duree, force, anneau: true, fond: false);
                break;
            case "Droplet": Goutte(element, duree, force); break;
            case "ElasticExpand": Depliage(element, duree, force); break;
            case "Tilt":
            case "TiltShine":
                AssurerTransform(element, etat);
                if (tenir)
                {
                    Animer(etat.Echelle!, ScaleTransform.ScaleXProperty, 1 + 0.02 * force, duree, element);
                    Animer(etat.Echelle!, ScaleTransform.ScaleYProperty, 1 + 0.02 * force, duree, element);
                }
                else
                {
                    // Play ponctuel (catalogue) : balayage visible,
                    // pas seulement une échelle de 2 %.
                    Cles(etat.Cisaillement!, SkewTransform.AngleXProperty, element, duree * 2.2,
                        (0, 0), (0.3, 4 * force), (0.65, -4 * force), (1, 0));
                    Cles(etat.Cisaillement!, SkewTransform.AngleYProperty, element, duree * 2.2,
                        (0, 0), (0.3, -2.4 * force), (0.65, 2.4 * force), (1, 0));
                    Cles(etat.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 2.2,
                        (0, 1), (0.5, 1 + 0.03 * force), (1, 1));
                    Cles(etat.Echelle!, ScaleTransform.ScaleYProperty, element, duree * 2.2,
                        (0, 1), (0.5, 1 + 0.03 * force), (1, 1));
                }
                if (nom == "TiltShine") Reflet(element, duree, force, tenir);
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
                if (element is DividerCustom separateur
                    && Partie(element, "PART_Line") is { } ligne)
                {
                    // Le trait se dessine depuis le centre, texte
                    // en fondu (v0.2.2 : Divider « pas
                    // d'animation », rapport Samuel).
                    bool vertical = separateur.Orientation
                        == System.Windows.Controls.Orientation.Vertical;
                    foreach (string nomLigne in new[] { "PART_Line", "PART_Line2" })
                    {
                        FrameworkElement? trait = Partie(element, nomLigne);
                        if (trait == null || trait.Visibility != Visibility.Visible)
                            continue;
                        (ScaleTransform echelleTrait, _) =
                            TransformPartie(trait, new Point(0.5, 0.5));
                        Cles(echelleTrait,
                            vertical ? ScaleTransform.ScaleYProperty
                                     : ScaleTransform.ScaleXProperty,
                            element, duree * 1.8, (0, 0), (1, 1));
                    }
                    FrameworkElement? texte = Partie(element, "PART_TextBorder");
                    if (texte != null)
                        Cles(texte, UIElement.OpacityProperty, element,
                            duree * 1.8, (0, 0), (1, 1));
                    Cles(element, UIElement.OpacityProperty, element, duree,
                        (0, 0), (1, baseOpacite));
                    break;
                }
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
                // Tour complet 360° (Samuel), compression aux
                // quarts de tour pour l'illusion de tranche.
                AssurerTransform(element, etat);
                Cles(etat.Rotation!, RotateTransform.AngleProperty, element, duree * 2.6,
                    (0, 0), (1, 360));
                Cles(etat.Echelle!, ScaleTransform.ScaleXProperty, element, duree * 2.6,
                    (0, 1), (0.25, 0.15), (0.5, 1), (0.75, 0.15), (1, 1));
                break;
        }
    }

    // Fin de survol/focus : retour doux à l'identité depuis la
    // position actuelle (interruption propre).
    private static void Relacher(FrameworkElement element, string nom, bool focus)
    {
        Etat etat = EtatDe(element);
        double duree = DureeMs(element);
        try
        {
            // Magnetic (v0.2.4) : retour elastique a l'identite,
            // surface de hit-test retiree a la fin du ressort ; les autres
            // moments tenus (focus) ne sont pas touches.
            if (string.Equals(nom, "Magnetic", StringComparison.OrdinalIgnoreCase))
            {
                MagnetiqueRelacher(element, elastique: true);
                return;
            }
            // Emplacement du moment seulement (v0.2.2) : relacher
            // le survol ne tue plus FieldFocus et inversement.
            Adorner? tenu = focus ? etat.AdornerFocus : etat.AdornerSurvol;
            if (tenu != null)
            {
                if (focus) etat.AdornerFocus = null; else etat.AdornerSurvol = null;
                etat.Actives = Math.Max(0, etat.Actives - 1);
                RetirerAdorner(element, tenu);
            }
            if (!focus)
            {
                etat.RefletTenu = null;
                etat.RefletGrille = null;
                etat.RefletVoile = null;
                etat.SuiviTilt = false;
            }
            // Canaux separes (v0.2.6) : relacher le SURVOL remet
            // toujours ses transforms a l'identite, meme si le
            // focus tient encore son Glow. Avant, retour tot si
            // FocusActif : Lift restait leve apres la sortie du
            // bouton clique, « reste en vol comme en hover »
            // (EnableDefaults exemple B, rapport Samuel v0.2.5).
            // Relacher le FOCUS pendant un survol actif, lui, ne
            // touche pas aux transforms du survol.
            if (focus && etat.SurvolActif != null)
                return;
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
            var partiesTenues = new List<FrameworkElement?>();
            foreach (string nomPartie in new[]
                     { "PART_Thumb", "PART_LowerThumb", "PART_UpperThumb",
                       "PART_SearchImage", "PART_SearchButton" })
                partiesTenues.Add(Partie(element, nomPartie));
            foreach (string nomBarre in new[]
                     { "PART_VerticalScrollBar", "PART_HorizontalScrollBar" })
            {
                FrameworkElement? barre = Partie(element, nomBarre);
                if (barre != null) partiesTenues.Add(Partie(barre, "thumbBorder"));
            }
            foreach (FrameworkElement? partie in partiesTenues)
            {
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
        Compat.ThrowIfNull(element);
        if (!Etats.TryGetValue(element, out Etat? etat))
        {
            ArreterAjouts(element);
            return;
        }
        try
        {
            // Ajouts v0.2.4 : texte final, Magnetic restaure,
            // spotlight cache (revisible au prochain mouvement
            // si CursorSpotlight reste pose).
            ArreterAjouts(element);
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
            etat.AdornerSurvol = null;
            etat.AdornerFocus = null;
            etat.RefletTenu = null;
            etat.RefletGrille = null;
            etat.RefletVoile = null;
            etat.SuiviTilt = false;
            etat.AdornerVague = null;
            etat.SuiviVague = null;
            etat.AdornerComete = null;
            etat.SuiviComete = null;
            etat.EntreeMasquee = false;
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
        // SEC lot C+D (THR-03) : un seul renvoi groupé par
        // Dispatcher, jamais un Invoke synchrone par élément
        // (deadlock non borné depuis l'arrière-plan, réentrance
        // en série depuis le thread UI). Sur le thread du
        // Dispatcher : arrêt direct. Depuis l'arrière-plan :
        // BeginInvoke groupé, l'appelant ne bloque pas.
        // CASSE nommée : EnableDefaults=false depuis
        // l'arrière-plan restaure maintenant de façon
        // asynchrone (au prochain passage de la pompe), pas
        // avant le retour du setter.
        List<WeakReference<FrameworkElement>> copie;
        lock (VerrouConnus) copie = Connus.ToList();
        var parDispatcher = new Dictionary<System.Windows.Threading.Dispatcher, List<FrameworkElement>>();
        foreach (WeakReference<FrameworkElement> r in copie)
        {
            if (!r.TryGetTarget(out FrameworkElement? e)) continue;
            System.Windows.Threading.Dispatcher d = e.Dispatcher;
            if (!parDispatcher.TryGetValue(d, out List<FrameworkElement>? liste))
                parDispatcher[d] = liste = new List<FrameworkElement>();
            liste.Add(e);
        }
        foreach (KeyValuePair<System.Windows.Threading.Dispatcher, List<FrameworkElement>> paire in parDispatcher)
        {
            List<FrameworkElement> elements = paire.Value;
            void ArreterTous()
            {
                foreach (FrameworkElement e in elements)
                {
                    try { Stop(e); }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.TraceWarning(
                            "Animations.StopAll : arrêt en échec ({0}).", ex.GetType().Name);
                    }
                }
            }
            try
            {
                if (paire.Key.CheckAccess()) ArreterTous();
                else if (!paire.Key.HasShutdownStarted)
                    paire.Key.BeginInvoke(new Action(ArreterTous));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning(
                    "Animations.StopAll : renvoi impossible ({0}).", ex.GetType().Name);
            }
        }
    }

    internal static bool IsAnimating(FrameworkElement element)
    {
        Compat.ThrowIfNull(element);
        return Etats.TryGetValue(element, out Etat? etat) && etat.Actives > 0;
    }
}
