// CustomObjectWPF — ThemeManager

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace CustomObjectWPF.Model;

/// <summary>
/// Un thème : les couleurs nommées d'une apparence (fond, surface,
/// texte, accent, bordures, états). On définit un thème en code — pas
/// besoin de ResourceDictionary — et ThemeManager l'applique en une
/// ligne. Les couleurs sont des Brush (on peut mettre un dégradé).
/// Les valeurs par défaut sont celles du thème Clair : un thème créé
/// avec juste un nom et un accent, c'est un thème clair avec cet accent.
/// Clone() donne une copie indépendante à personnaliser (la copie
/// garde le Name d'origine — voir ThemeManager.CloneTheme).
/// </summary>
public class Theme
{
    // SEC lot C+D (XAML-01) : une instance SCELLÉE est la copie
    // validée/gelée que ThemeManager garde (registre, Current,
    // thèmes intégrés, EventArgs). Ses setters lèvent : muter
    // ThemeManager.Dark.Foreground ou le thème reçu en
    // ThemeChanging ne change plus l'UI sans événement/veto.
    // Un Theme construit par le consommateur reste mutable ;
    // Clone() rend toujours une copie mutable non scellée.
    private bool _scelle;
    internal bool EstScelle => _scelle;
    internal void Sceller() => _scelle = true;
    private void VerifierNonScelle()
    {
        if (_scelle)
            throw new InvalidOperationException(
                "Thème scellé par ThemeManager (intégré, enregistré ou actif) : " +
                "personnaliser via CloneTheme/Clone() puis RegisterTheme.");
    }

    private string _name = string.Empty;
    private Brush _background = Brushes.White;
    private Brush _surface = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFF2F2F2"));
    private Brush _foreground = Brushes.Black;
    private Brush _foregroundSecondary = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FF666666"));
    private Brush _accent = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FF007A99"));
    private Brush _accentForeground = Brushes.White;
    private Brush _border = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFCCCCCC"));
    private Brush _error = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFE53935"));
    private Brush _success = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FF43A047"));
    private Brush _warning = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFFB8C00"));

    /// <summary>Nom du thème (ex. : "Dark", "Green"). Scellé (intégré/enregistré/actif) : lecture seule, setter lève.</summary>
    public string Name { get => _name; set { VerifierNonScelle(); _name = value; } }

    /// <summary>Fond de fenêtre. Défaut : blanc.</summary>
    public Brush Background { get => _background; set { VerifierNonScelle(); _background = value; } }

    /// <summary>Fond des cartes / panneaux. Défaut : gris très clair #FFF2F2F2.</summary>
    public Brush Surface { get => _surface; set { VerifierNonScelle(); _surface = value; } }

    /// <summary>Texte principal. Défaut : noir.</summary>
    public Brush Foreground { get => _foreground; set { VerifierNonScelle(); _foreground = value; } }

    /// <summary>Texte secondaire (aide, détails). Défaut : gris #FF666666.</summary>
    public Brush ForegroundSecondary { get => _foregroundSecondary; set { VerifierNonScelle(); _foregroundSecondary = value; } }

    /// <summary>Couleur d'accent (sélection, survol, liens). Défaut : cyan sombre #FF007A99 (lisible sur blanc).</summary>
    public Brush Accent { get => _accent; set { VerifierNonScelle(); _accent = value; } }

    /// <summary>Texte sur l'accent (ex. : texte blanc sur un bouton accent). Défaut : blanc.</summary>
    public Brush AccentForeground { get => _accentForeground; set { VerifierNonScelle(); _accentForeground = value; } }

    /// <summary>Bordures. Défaut : gris clair #FFCCCCCC.</summary>
    public Brush Border { get => _border; set { VerifierNonScelle(); _border = value; } }

    /// <summary>Couleur d'erreur. Défaut : rouge #FFE53935.</summary>
    public Brush Error { get => _error; set { VerifierNonScelle(); _error = value; } }

    /// <summary>Couleur de succès. Défaut : vert #FF43A047.</summary>
    public Brush Success { get => _success; set { VerifierNonScelle(); _success = value; } }

    /// <summary>Couleur d'avertissement. Défaut : orange #FFFB8C00.</summary>
    public Brush Warning { get => _warning; set { VerifierNonScelle(); _warning = value; } }

    /// <summary>
    /// Copie indépendante de ce thème : le Name et les
    /// 10 pinceaux. La copie garde le Name d'origine (décision
    /// 5.12) : Clone ne renomme rien — pour enregistrer la copie
    /// sous un autre nom, c'est RegisterTheme(nom, copie) qui la
    /// nomme dans le registre (voir ThemeManager.CloneTheme).
    /// Sert à partir d'un thème existant et à changer
    /// juste ce qu'on veut (ex. : base sombre + mon accent) sans
    /// toucher à l'original :
    ///   var t = ThemeManager.CloneTheme("Dark");
    ///   t.Accent = monPinceau;
    ///   ThemeManager.RegisterTheme("Perso", t);
    ///   ThemeManager.ApplyTheme("Perso");
    /// Les pinceaux sont des Freezable : un pinceau gelé (Brushes.*)
    /// est partagé tel quel — il est immuable, donc sans danger ;
    /// un pinceau non gelé est cloné (Brush.Clone), donc même
    /// changer sa couleur en place sur la copie ne touche jamais
    /// au thème d'origine. Threads (TPL-10) : Clone clone les
    /// pinceaux (Freezable) — un pinceau non gelé appartient à
    /// son thread créateur, donc appeler Clone sur le thread
    /// d'interface quand les pinceaux y vivent (le chemin
    /// ordinaire ThemeManager.CloneTheme est, lui, renvoyé en
    /// synchrone sur le Dispatcher).
    /// </summary>
    public Theme Clone()
    {
        return new Theme
        {
            Name = Name,
            Background = CopierPinceau(Background),
            Surface = CopierPinceau(Surface),
            Foreground = CopierPinceau(Foreground),
            ForegroundSecondary = CopierPinceau(ForegroundSecondary),
            Accent = CopierPinceau(Accent),
            AccentForeground = CopierPinceau(AccentForeground),
            Border = CopierPinceau(Border),
            Error = CopierPinceau(Error),
            Success = CopierPinceau(Success),
            Warning = CopierPinceau(Warning),
        };
    }

    // Copie d'un pinceau pour Clone() : toujours cloné (copie
    // profonde du Freezable : dégradés et transformations suivent),
    // pour que la copie ne partage jamais un pinceau avec
    // l'original. Un pinceau gelé partagé resterait immuable :
    // personnaliser le clone en place (clone.Accent.Color = ...)
    // lèverait InvalidOperationException (crash PERSO-11) —
    // Clone() d'un Freezable gelé retourne une copie modifiable.
    // null reste null (un pinceau posé à null en code est recopié
    // tel quel).
    private static Brush CopierPinceau(Brush? pinceau)
    {
        if (pinceau == null) return pinceau!;
        // Pinceau inter-thread (FUZZ-01) : Clone() direct
        // levait ReadPreamble/VerifyAccess sur un thème
        // bâti en arrière-plan. Transfert d'abord (copie
        // gelée), Clone de la copie = copie modifiable du
        // thread courant ; refus -> Transparent.
        Brush? transfere = PinceauHelper.Transfere(pinceau);
        if (transfere == null) return System.Windows.Media.Brushes.Transparent;
        return (Brush)transfere.Clone();
    }
}

/// <summary>
/// Arguments de l'événement ThemeChanged : l'ancien thème, le nouveau,
/// et le nom sous lequel il est enregistré (null si le thème appliqué
/// n'est pas dans le registre).
/// </summary>
public class ThemeChangedEventArgs : EventArgs
{
    /// <summary>ThemeChangedEventArgs(Theme?, Theme, string?).</summary>
    public ThemeChangedEventArgs(Theme? oldTheme, Theme newTheme, string? name)
    {
        OldTheme = oldTheme;
        NewTheme = newTheme;
        Name = name;
    }

    /// <summary>OldTheme.</summary>
    public Theme? OldTheme { get; }
    /// <summary>NewTheme.</summary>
    public Theme NewTheme { get; }
    /// <summary>Name.</summary>
    public string? Name { get; }
}

/// <summary>
/// Arguments de l'événement ThemeChanging (nouveau v61) : levé
/// AVANT l'installation des ressources d'une bascule demandée
/// par un ApplyTheme public. Cancel = true veto la bascule :
/// ressources, Current et CurrentName restent intacts et
/// ThemeChanged n'est pas levé. Pendant l'émission, Current
/// vaut encore l'ancien thème. Les bascules internes de
/// cohérence (UnregisterTheme du thème actif, RegisterTheme
/// qui remplace l'actif) ne lèvent jamais ThemeChanging :
/// elles ne sont pas vetoables, sinon un veto créerait un
/// état orphelin (Current pointant sur un thème absent du
/// registre).
/// </summary>
public class ThemeChangingEventArgs : CancelEventArgs
{
    /// <summary>ThemeChangingEventArgs(Theme?, Theme, string?).</summary>
    public ThemeChangingEventArgs(Theme? oldTheme, Theme newTheme, string? name)
    {
        OldTheme = oldTheme;
        NewTheme = newTheme;
        Name = name;
    }

    /// <summary>Thème actif avant la bascule (null si aucun).</summary>
    public Theme? OldTheme { get; }
    /// <summary>Thème demandé.</summary>
    public Theme NewTheme { get; }
    /// <summary>Nom canonique du registre, ou le Name du thème non enregistré.</summary>
    public string? Name { get; }
}


/// <summary>
/// Mode de transition au changement de thème (nouveau v0.2.0,
/// vague 3 animations). Défaut <c>None</c> = changement sec,
/// comportement actuel exact : rien n'est imposé. <c>Interpolation</c>
/// glisse les 10 pinceaux d'une couleur à l'autre (voir
/// ThemeManager.ThemeTransitionDuration). <c>Wave</c> = goutte
/// d'eau : un cercle grandit depuis l'origine choisie, l'intérieur
/// montre le nouveau thème, l'extérieur encore l'ancien, avec un
/// bord ondulé et des anneaux secondaires (voir
/// ThemeManager.ThemeWaveDuration). Reduced motion (réglage
/// Windows ou AnimationManager.ForceReducedMotion) force le
/// changement sec dans tous les modes.
/// </summary>
public enum ThemeTransitionMode
{
    /// <summary>Aucune transition : changement sec (défaut).</summary>
    None,
    /// <summary>Interpolation des couleurs des pinceaux.</summary>
    Interpolation,
    /// <summary>Vague goutte d'eau depuis un point.</summary>
    Wave
}

/// <summary>
/// Origine de la vague goutte d'eau (nouveau v0.2.0) quand aucun
/// point explicite n'est fourni à ApplyTheme(nom, point).
/// <c>Center</c> (défaut) = centre de la fenêtre active.
/// <c>ClickPoint</c> = le point fourni par l'appelant (typiquement
/// le bouton cliqué, converti en coordonnées du contenu de la
/// fenêtre) ; sans point fourni, repli sur le centre.
/// </summary>
public enum ThemeWaveOrigin
{
    /// <summary>Centre de la fenêtre active (défaut).</summary>
    Center,
    /// <summary>Point fourni à ApplyTheme(nom, point).</summary>
    ClickPoint
}

/// <summary>
/// Force de l'ondulation du bord de la vague (nouveau v0.2.0).
/// La distorsion est géométrique : le bord du cercle qui révèle
/// le nouveau thème ondule (rayon modulé en sinusoïde) et les
/// anneaux secondaires suivent la même ondulation — ce n'est pas
/// un shader de réfraction, l'image de l'ancien thème n'est pas
/// déformée pixel par pixel. <c>Subtle</c> (défaut, écart ~4 px)
/// et <c>Strong</c> (écart ~19 px) sont tous les deux offerts :
/// le défaut définitif se choisit à l'œil dans la vitrine.
/// </summary>
public enum ThemeWaveDistortion
{
    /// <summary>Ondulation subtile (défaut).</summary>
    Subtle,
    /// <summary>Ondulation forte, bien visible.</summary>
    Strong
}

/// <summary>
/// Système de thèmes : on définit des thèmes nommés
/// (Theme) et on bascule de l'un à l'autre en une ligne, sans
/// écrire de ResourceDictionary. Les pinceaux du thème actif
/// vivent dans un dictionnaire fusionné de
/// Application.Current.Resources, remplacé en bloc à chaque
/// bascule (une seule invalidation des ressources, HORM-08),
/// sous des clés fixes (ThemeBackground, ThemeSurface,
/// ThemeForeground, ThemeForegroundSecondary, ThemeAccent,
/// ThemeAccentForeground, ThemeBorder, ThemeError, ThemeSuccess,
/// ThemeWarning) : tout ce qui les utilise en DynamicResource
/// suit le changement (en StaticResource, la valeur est figée
/// à la résolution unique du chargement XAML — elle ne suit
/// pas les bascules). Les 10 clés appartiennent à
/// ThemeManager : une entrée Theme* posée directement dans
/// Application.Current.Resources est écrasée à la bascule
/// suivante (personnaliser = CloneTheme + RegisterTheme). Ex. :
///   ThemeManager.ApplyTheme("Dark");
///   ThemeManager.ApplyTheme(new Theme { Name = "Green", Accent = ... });
///   ThemeManager.RegisterTheme("Green", monTheme);
///   ThemeManager.ApplyTheme("Green");
/// var t = ThemeManager.CloneTheme("Dark"); // copie indépendante à personnaliser
/// Neuf thèmes sont fournis : Light, Dark, Green, Sunset, Ocean,
/// Violet, Sakura, Crimson et Neon. Les contrôles de la
/// librairie gardent leurs propres défauts (le thème fournit les
/// pinceaux, il ne force rien) : on les utilise en liant Background /
/// Foreground aux ressources du thème. THREADS (TPL-10) :
/// RegisterTheme / UnregisterTheme / ApplyTheme /
/// CloneTheme sont appelables depuis un thread
/// d'arrière-plan — le travail (registre, ressources,
/// ThemeChanged) est renvoyé en synchrone sur le Dispatcher
/// de l'application et les retours sont ceux du vrai
/// travail ; sans Application (test console), l'exécution
/// est directe. Dispatcher en arrêt : repli (faux / null /
/// aucun effet) + TraceWarning. RÉENTRANCE
/// ApplyTheme appelé
/// depuis un handler ThemeChanged ne part plus en récursion —
/// redemander le thème en cours d'annonce est un no-op,
/// demander un autre thème le met en file (appliqué après
/// l'émission, annoncé à son tour) ; la file est bornée à
/// 100 bascules par appel externe (un handler ping-pong est
/// coupé avec TraceWarning au lieu de geler le processus).
/// Un handler ThemeChanged qui lève n'empêche plus les
/// autres handlers de recevoir l'événement : la première
/// exception est relancée à l'appelant après l'émission,
/// l'état étant déjà cohérent. CurrentName rend la casse du
/// registre (ApplyTheme("dark") -> "Dark"). ApplyTheme
/// depuis un handler de layout (SizeChanged) est sûr :
/// l'invalidation des ressources met le layout en file sans
/// le forcer, et la repose du même thème ne produit aucune
/// vague — ne pas basculer en boucle depuis Measure/Arrange.
/// ApplyTheme avant la création de l'Application pose
/// Current et planifie un réessai d'installation unique
/// (priorité Background) : les ressources suivent dès que
/// l'Application pompe. Renvoi synchrone : ne
/// jamais attendre ce travail en blocage synchrone
/// (Wait/Result) depuis le thread d'interface —
/// deadlock ; attendre en await. Les lectures Themes /
/// Current / CurrentName restent des lectures directes :
/// énumérer Themes pendant un RegisterTheme concurrent
/// garde le contrat ordinaire (thread d'interface).
/// </summary>
public static class ThemeManager
{
    /// <summary>Clé de ressource du fond de fenêtre.</summary>
    public const string BackgroundKey = "ThemeBackground";
    /// <summary>Clé de ressource du fond des cartes / panneaux.</summary>
    public const string SurfaceKey = "ThemeSurface";
    /// <summary>Clé de ressource du texte principal.</summary>
    public const string ForegroundKey = "ThemeForeground";
    /// <summary>Clé de ressource du texte secondaire.</summary>
    public const string ForegroundSecondaryKey = "ThemeForegroundSecondary";
    /// <summary>Clé de ressource de la couleur d'accent.</summary>
    public const string AccentKey = "ThemeAccent";
    /// <summary>Clé de ressource du texte sur l'accent.</summary>
    public const string AccentForegroundKey = "ThemeAccentForeground";
    /// <summary>Clé de ressource des bordures.</summary>
    public const string BorderKey = "ThemeBorder";
    /// <summary>Clé de ressource de la couleur d'erreur.</summary>
    public const string ErrorKey = "ThemeError";
    /// <summary>Clé de ressource de la couleur de succès.</summary>
    public const string SuccessKey = "ThemeSuccess";
    /// <summary>Clé de ressource de la couleur d'avertissement.</summary>
    public const string WarningKey = "ThemeWarning";

    /// <summary>Thème clair fourni (les défauts de Theme).</summary>
    public static Theme Light { get; } = new Theme { Name = "Light" };

    /// <summary>
    /// Thème par défaut : Light. C'est la
    /// retombée quand le thème actif est retiré du registre
    /// (UnregisterTheme) — l'application ne reste jamais sur les
    /// ressources d'un thème qui n'existe plus.
    /// </summary>
    public static Theme DefaultTheme => Light;

    /// <summary>Thème sombre fourni (fond #FF212121, accent cyan #FF00D1FF).</summary>
    public static Theme Dark { get; } = new Theme
    {
        Name = "Dark",
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF212121")),
        Surface = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2D2D2D")),
        Foreground = Brushes.White,
        ForegroundSecondary = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFB0B0B0")),
        Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF00D1FF")),
        AccentForeground = Brushes.Black,
        Border = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF555555")),
    };

    /// <summary>
    /// Thème vert fourni : pas juste l'accent — tout est teinté
    /// vert (fond #FFE3F2E3, surface #FFCDE8CD, texte #FF0B3D0B),
    /// avec l'accent vert FitTracker #FF42A227.
    /// </summary>
    public static Theme Green { get; } = new Theme
    {
        Name = "Green",
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE3F2E3")),
        Surface = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFCDE8CD")),
        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF0B3D0B")),
        ForegroundSecondary = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2E6B2E")),
        Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF42A227")),
        AccentForeground = Brushes.White,
        Border = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF7FBF7F")),
        Success = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2E7D32")),
    };

    /// <summary>
    /// Thème « Coucher de soleil » fourni : un thème sombre et
    /// chaud pour montrer ce qu'on peut faire avec le système — fond
    /// brun #FF2E1B12, surface #FF3E2718, texte crème #FFFFF3E0,
    /// accent orange #FFFF8C42, avertissement #FFFFB74D.
    /// </summary>
    public static Theme Sunset { get; } = new Theme
    {
        Name = "Sunset",
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2E1B12")),
        Surface = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF3E2718")),
        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFF3E0")),
        ForegroundSecondary = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD7B89A")),
        Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFF8C42")),
        AccentForeground = Brushes.Black,
        Border = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF6B4226")),
        Warning = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFB74D")),
    };

    /// <summary>
    /// Thème océan fourni (v0.1.87) : sombre bleu profond —
    /// fond #FF0B1D2A, surface #FF123044, accent cyan #FF2FA8C9.
    /// </summary>
    public static Theme Ocean { get; } = new Theme
    {
        Name = "Ocean",
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF0B1D2A")),
        Surface = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF123044")),
        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE6F2F8")),
        ForegroundSecondary = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9FC3D8")),
        Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2FA8C9")),
        AccentForeground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF06202B")),
        Border = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2A5A74")),
        Error = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFF8A8A")),
        Success = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF4ADE80")),
        Warning = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFBBF24")),
    };

    /// <summary>
    /// Thème violet fourni (v0.1.87) : sombre violet —
    /// fond #FF1D1430, surface #FF2B1E47, accent #FF9B6DFF.
    /// </summary>
    public static Theme Violet { get; } = new Theme
    {
        Name = "Violet",
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF1D1430")),
        Surface = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2B1E47")),
        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF0EAFE")),
        ForegroundSecondary = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFC4B2E8")),
        Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9B6DFF")),
        AccentForeground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF1D0F38")),
        Border = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF4B3573")),
        Error = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFF8FA3")),
        Success = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF5EEAD4")),
        Warning = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFCD34D")),
    };

    /// <summary>
    /// Thème sakura fourni (v0.1.87) : clair rose —
    /// fond #FFFFF2F5, surface blanche, accent #FFC2184F.
    /// </summary>
    public static Theme Sakura { get; } = new Theme
    {
        Name = "Sakura",
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFF2F5")),
        Surface = Brushes.White,
        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF3A1F28")),
        ForegroundSecondary = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF7A4A5A")),
        Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFC2184F")),
        AccentForeground = Brushes.White,
        Border = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE8A9BC")),
        Error = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFB71C1C")),
        Success = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF1B5E20")),
        Warning = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFBF360C")),
    };

    /// <summary>
    /// Thème crimson fourni (v0.1.87) : sombre rouge —
    /// fond #FF2A0E12, surface #FF42161E, accent #FFD81F3E.
    /// </summary>
    public static Theme Crimson { get; } = new Theme
    {
        Name = "Crimson",
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF2A0E12")),
        Surface = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF42161E")),
        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFBE9EC")),
        ForegroundSecondary = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE3B3BC")),
        Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD81F3E")),
        AccentForeground = Brushes.White,
        Border = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF6E2432")),
        Error = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFF9E9E")),
        Success = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF69F0AE")),
        Warning = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFD54F")),
    };

    /// <summary>
    /// Thème néon fourni (v0.1.87) : fond noir bleuté #FF07090D,
    /// surface #FF12161F, accent cyan #FF00E5B8, magenta
    /// #FFFF5FA8 en accent seulement (pinceau Error).
    /// </summary>
    public static Theme Neon { get; } = new Theme
    {
        Name = "Neon",
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF07090D")),
        Surface = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF12161F")),
        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFEDFDF8")),
        ForegroundSecondary = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFA8C7BE")),
        Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF00E5B8")),
        AccentForeground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF00352A")),
        Border = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF243044")),
        Error = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFF5FA8")),
        Success = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF4ADE80")),
        Warning = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFACC15")),
    };

    // Verrou du registre : sans Application (Dispatcher null),
    // RenvoiUI exécute sur le thread appelant — deux
    // RegisterTheme d'arrière-plan concurrents couraient sur le
    // Dictionary sans verrou.
    private static readonly object _verrouThemes = new();

    private static readonly Dictionary<string, Theme> _themes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Light"] = Light,
        ["Dark"] = Dark,
        ["Green"] = Green,
        ["Sunset"] = Sunset,
        ["Ocean"] = Ocean,
        ["Violet"] = Violet,
        ["Sakura"] = Sakura,
        ["Crimson"] = Crimson,
        ["Neon"] = Neon,
    };

    // Constructeur statique : les pinceaux des thèmes intégrés
    // sont gelés (THM-01). Les thèmes intégrés sont des
    // constantes immuables ; gelés, ils traversent les threads
    // sans VerifyAccess, quel que soit le thread qui a
    // initialisé le type (un premier ApplyTheme depuis un
    // thread d'arrière-plan créait les pinceaux sur ce
    // thread, et le rendu sur le thread d'interface levait
    // VerifyAccess — les pinceaux non gelés appartiennent à
    // leur thread créateur). Clone() rend des copies non
    // gelées pour la personnalisation : geler l'original ne
    // change rien au chemin CloneTheme + RegisterTheme.
    static ThemeManager()
    {
        GelerPinceaux(Light);
        GelerPinceaux(Dark);
        GelerPinceaux(Green);
        GelerPinceaux(Sunset);
        GelerPinceaux(Ocean);
        GelerPinceaux(Violet);
        GelerPinceaux(Sakura);
        GelerPinceaux(Crimson);
        GelerPinceaux(Neon);
        // XAML-01 : les intégrés sont scellés (setters levants),
        // pas seulement leurs pinceaux gelés.
        foreach (Theme integre in new[]
                 { Light, Dark, Green, Sunset, Ocean, Violet, Sakura, Crimson, Neon })
            integre.Sceller();
    }

    private static void GelerPinceaux(Theme theme)
    {
        Geler(theme.Background);
        Geler(theme.Surface);
        Geler(theme.Foreground);
        Geler(theme.ForegroundSecondary);
        Geler(theme.Accent);
        Geler(theme.AccentForeground);
        Geler(theme.Border);
        Geler(theme.Error);
        Geler(theme.Success);
        Geler(theme.Warning);
    }

    private static void Geler(Brush? pinceau)
    {
        if (pinceau is { CanFreeze: true })
            pinceau.Freeze();
    }


    // ===== SEC lot C+D (XAML-01/02) : assainissement + scellement =====
    // RegisterTheme/ApplyTheme ne gardent JAMAIS la référence de
    // l'appelant : copie validée, pinceaux clonés+gelés, thème
    // scellé. Liste blanche dure : SolidColorBrush,
    // LinearGradientBrush, RadialGradientBrush (<= 32 stops).
    // ImageBrush (URI réseau/intranet au rendu), VisualBrush
    // (contenu vivant reflété), DrawingBrush, tuilages et tout
    // autre Brush sont remplacés par le repli lisible du slot
    // (jamais Transparent pour texte/erreur) + TraceWarning.
    // Expressions (Binding/Animation sur le pinceau ou un stop)
    // refusées de même : un getter hostile ne tourne pas au
    // rendu. Transformations retirées, opacité des slots
    // texte/état forcée à 1, alpha des slots critiques relevé,
    // contraste minimal Foreground/Background et
    // AccentForeground/Accent (solides) : sous le seuil, texte
    // noir ou blanc, le plus contrasté. CASSE DE CONTRAT
    // nommée : muter le Theme ou le pinceau fourni après
    // Register/Apply ne change plus rien (re-Register pour
    // changer), Current/Themes rendent la copie scellée (pas
    // l'instance fournie), un fond ImageBrush/VisualBrush ou
    // un texte invisible n'est plus honoré.
    private sealed class BoiteThemeScelle
    {
        internal Theme Scelle = null!;
        internal string? Nom;
        internal Brush?[] Pinceaux = new Brush?[10];
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Theme, BoiteThemeScelle>
        _copiesScellees = new();

    private static Brush?[] PinceauxDe(Theme t) => new Brush?[]
    {
        t.Background, t.Surface, t.Foreground, t.ForegroundSecondary,
        t.Accent, t.AccentForeground, t.Border, t.Error, t.Success, t.Warning,
    };

    private static Theme AssainirEtSceller(Theme source)
    {
        if (source.EstScelle) return source;
        Brush?[] actuels = PinceauxDe(source);
        // Même instance source inchangée ré-enregistrée sous un
        // autre nom : même copie scellée (le « même thème sous
        // deux noms » W15 garde son identité). Source mutée
        // entre-temps (références de pinceaux différentes) :
        // nouvelle copie.
        if (_copiesScellees.TryGetValue(source, out BoiteThemeScelle? boite)
            && boite.Nom == source.Name)
        {
            bool identique = true;
            for (int i = 0; i < 10; i++)
                if (!ReferenceEquals(boite.Pinceaux[i], actuels[i])) { identique = false; break; }
            if (identique) return boite.Scelle;
        }
        var copie = new Theme
        {
            Name = source.Name ?? string.Empty,
            Background = ValiderPinceauTheme(source.Background, "Background", Colors.White, critique: false),
            Surface = ValiderPinceauTheme(source.Surface, "Surface", (Color)ColorConverter.ConvertFromString("#FFF2F2F2"), critique: false),
            Foreground = ValiderPinceauTheme(source.Foreground, "Foreground", Colors.Black, critique: true),
            ForegroundSecondary = ValiderPinceauTheme(source.ForegroundSecondary, "ForegroundSecondary", (Color)ColorConverter.ConvertFromString("#FF666666"), critique: true),
            Accent = ValiderPinceauTheme(source.Accent, "Accent", (Color)ColorConverter.ConvertFromString("#FF007A99"), critique: true),
            AccentForeground = ValiderPinceauTheme(source.AccentForeground, "AccentForeground", Colors.White, critique: true),
            Border = ValiderPinceauTheme(source.Border, "Border", (Color)ColorConverter.ConvertFromString("#FFCCCCCC"), critique: false),
            Error = ValiderPinceauTheme(source.Error, "Error", (Color)ColorConverter.ConvertFromString("#FFE53935"), critique: true),
            Success = ValiderPinceauTheme(source.Success, "Success", (Color)ColorConverter.ConvertFromString("#FF43A047"), critique: true),
            Warning = ValiderPinceauTheme(source.Warning, "Warning", (Color)ColorConverter.ConvertFromString("#FFFB8C00"), critique: true),
        };
        // Contraste minimal (solides seulement ; un dégradé a
        // déjà l'alpha relevé stop par stop).
        copie.Foreground = ContrasteMinimal(copie.Foreground, copie.Background, 3.0, "Foreground");
        copie.AccentForeground = ContrasteMinimal(copie.AccentForeground, copie.Accent, 3.0, "AccentForeground");
        copie.Error = ContrasteMinimal(copie.Error, copie.Background, 2.0, "Error");
        copie.Success = ContrasteMinimal(copie.Success, copie.Background, 2.0, "Success");
        copie.Warning = ContrasteMinimal(copie.Warning, copie.Background, 1.8, "Warning");
        copie.Sceller();
        _copiesScellees.AddOrUpdate(source, new BoiteThemeScelle
        {
            Scelle = copie, Nom = source.Name, Pinceaux = actuels,
        });
        return copie;
    }

    private static Brush RepliPinceau(string slot, Color couleur, string raison)
    {
        Trace.TraceWarning(
            "ThemeManager : pinceau de thème {0} refusé ({1}), repli lisible installé.",
            slot, raison);
        return PinceauHelper.Gele(couleur);
    }

    private static bool PorteExpression(DependencyObject objet)
    {
        try
        {
            LocalValueEnumerator e = objet.GetLocalValueEnumerator();
            while (e.MoveNext())
                if (e.Current.Value is Expression) return true;
        }
        catch { return true; }
        return false;
    }

    private static Brush ValiderPinceauTheme(Brush? pinceau, string slot, Color repli, bool critique)
    {
        if (pinceau == null) return RepliPinceau(slot, repli, "null");
        // Type d'abord, sans toucher aux propriétés (un pinceau
        // étranger lève à la lecture) : hors liste blanche =
        // refus sec, aucune URI/contenu vivant n'est lu.
        if (pinceau is not (SolidColorBrush or LinearGradientBrush or RadialGradientBrush))
            return RepliPinceau(slot, repli, pinceau.GetType().Name + " hors liste blanche");
        Brush? transfere = PinceauHelper.Transfere(pinceau);
        if (transfere == null) return RepliPinceau(slot, repli, "transfert inter-thread impossible");
        try
        {
            if (PorteExpression(transfere))
                return RepliPinceau(slot, repli, "expression/binding dans le pinceau");
            Brush copie = (Brush)transfere.Clone();
            if (copie.HasAnimatedProperties)
                return RepliPinceau(slot, repli, "propriétés animées");
            copie.Transform = null;
            copie.RelativeTransform = null;
            double opacite = copie.Opacity;
            if (double.IsNaN(opacite) || double.IsInfinity(opacite))
                return RepliPinceau(slot, repli, "opacité non finie");
            copie.Opacity = critique ? 1.0 : Math.Max(0.0, Math.Min(1.0, opacite));
            switch (copie)
            {
                case SolidColorBrush uni:
                    if (critique && uni.Color.A < 128)
                        uni.Color = Color.FromArgb(255, uni.Color.R, uni.Color.G, uni.Color.B);
                    break;
                case GradientBrush degrade:
                    if (!ValiderDegrade(degrade, critique))
                        return RepliPinceau(slot, repli, "dégradé hors bornes");
                    break;
            }
            if (!copie.CanFreeze)
                return RepliPinceau(slot, repli, "non gelable (expression/animation résiduelle)");
            copie.Freeze();
            return copie;
        }
        catch (Exception ex)
        {
            return RepliPinceau(slot, repli, ex.GetType().Name);
        }
    }

    private static bool ValiderDegrade(GradientBrush degrade, bool critique)
    {
        GradientStopCollection stops = degrade.GradientStops;
        if (stops == null || stops.Count == 0 || stops.Count > 32) return false;
        if (!Compat.EnumDefini(degrade.SpreadMethod)
            || !Compat.EnumDefini(degrade.MappingMode)
            || !Compat.EnumDefini(degrade.ColorInterpolationMode)) return false;
        foreach (GradientStop stop in stops)
        {
            if (PorteExpression(stop) || stop.HasAnimatedProperties) return false;
            if (double.IsNaN(stop.Offset) || double.IsInfinity(stop.Offset)) return false;
            stop.Offset = Math.Max(0.0, Math.Min(1.0, stop.Offset));
            if (critique && stop.Color.A < 128)
                stop.Color = Color.FromArgb(255, stop.Color.R, stop.Color.G, stop.Color.B);
        }
        static bool PointBorne(Point p) =>
            Compat.EstFini(p.X) && Compat.EstFini(p.Y)
            && Math.Abs(p.X) <= 4 && Math.Abs(p.Y) <= 4;
        switch (degrade)
        {
            case LinearGradientBrush lineaire:
                return PointBorne(lineaire.StartPoint) && PointBorne(lineaire.EndPoint);
            case RadialGradientBrush radial:
                return PointBorne(radial.Center) && PointBorne(radial.GradientOrigin)
                    && Compat.EstFini(radial.RadiusX) && Compat.EstFini(radial.RadiusY)
                    && radial.RadiusX > 0 && radial.RadiusX <= 4
                    && radial.RadiusY > 0 && radial.RadiusY <= 4;
            default:
                return false;
        }
    }

    private static double Luminance(Color c)
    {
        static double Canal(byte v)
        {
            double x = v / 255.0;
            return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Canal(c.R) + 0.7152 * Canal(c.G) + 0.0722 * Canal(c.B);
    }

    private static double Contraste(Color a, Color b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static Brush ContrasteMinimal(Brush texte, Brush fond, double seuil, string slot)
    {
        if (fond is not SolidColorBrush uniFond) return texte;
        // Dégradé texte : chaque stop doit rester lisible sur
        // le fond uni (un dégradé blanc->blanc sur blanc ne
        // passe plus sous prétexte de ne pas être uni).
        if (texte is GradientBrush degrade)
        {
            foreach (GradientStop stop in degrade.GradientStops)
                if (Contraste(stop.Color, uniFond.Color) < seuil)
                    goto illisible;
            return texte;
        }
        if (texte is not SolidColorBrush uniTexte) return texte;
        if (Contraste(uniTexte.Color, uniFond.Color) >= seuil) return texte;
        illisible:
        Color choix = Contraste(Colors.Black, uniFond.Color)
            >= Contraste(Colors.White, uniFond.Color) ? Colors.Black : Colors.White;
        Trace.TraceWarning(
            "ThemeManager : {0} illisible sur son fond (contraste sous {1}), texte forcé {2}.",
            slot, seuil, choix == Colors.Black ? "noir" : "blanc");
        return PinceauHelper.Gele(choix);
    }

    /// <summary>
    /// Thèmes enregistrés, par nom (Light, Dark, Green, Sunset,
    /// Ocean, Violet, Sakura, Crimson et Neon fournis). Instantané : chaque
    /// lecture rend une copie du registre — énumérer le
    /// dictionnaire vivant depuis un thread d'arrière-plan
    /// pendant un RegisterTheme levait « collection
    /// modifiée », et le cast en Dictionary permettait de
    /// muter le registre en contournant RegisterTheme
    /// (thème actif orphelin, W15). Relire la propriété
    /// pour voir les enregistrements récents.
    /// </summary>
    public static IReadOnlyDictionary<string, Theme> Themes
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => { lock (_verrouThemes) return (IReadOnlyDictionary<string, Theme>)new Dictionary<string, Theme>(_themes, StringComparer.OrdinalIgnoreCase); },
            new Dictionary<string, Theme>(StringComparer.OrdinalIgnoreCase),
            "ThemeManager.Themes");

    /// <summary>Thème actif (null tant qu'aucun thème n'a été appliqué).</summary>
    public static Theme? Current { get; private set; }

    /// <summary>Nom du thème actif : casse du registre si le thème y est enregistré, sinon le Name du thème appliqué.</summary>
    public static string? CurrentName { get; private set; }

    /// <summary>Déclenché après chaque changement de thème (aussi à la repose du même thème). Réentrance : ApplyTheme depuis un handler est mis en file, pas récursif (voir ThemeManager). Un handler qui lève n'empêche pas les suivants ; sa première exception remonte à l'appelant après l'émission.</summary>
    public static event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

    /// <summary>Déclenché AVANT l'installation des ressources, seulement sur les ApplyTheme publics (nouveau v61). Un handler peut préparer la bascule ou la vetoer (Cancel = true : rien ne change, ThemeChanged n'est pas levé, ApplyTheme(string) retourne false). Émission isolée : tous les handlers sont appelés même après un veto ; un handler qui lève annule la bascule (échec fermé) et sa première exception remonte à l'appelant. Les bascules internes (retrait du thème actif, remplacement de l'actif) ne lèvent pas cet événement. Levée aussi à la repose du même thème. Réentrance : ApplyTheme depuis un handler entre dans la même file bornée à 100 que depuis ThemeChanged, et chaque bascule en file reçoit son propre ThemeChanging.</summary>
    public static event EventHandler<ThemeChangingEventArgs>? ThemeChanging;

    private static ThemeTransitionMode _transitionMode = ThemeTransitionMode.None;
    private static global::CustomObjectWPF.Model.ThemeWaveOrigin _themeWaveOrigin =
        global::CustomObjectWPF.Model.ThemeWaveOrigin.Center;
    private static global::CustomObjectWPF.Model.ThemeWaveDistortion _themeWaveDistortion =
        global::CustomObjectWPF.Model.ThemeWaveDistortion.Subtle;

    /// <summary>
    /// Mode de transition au changement de thème (nouveau v0.2.0,
    /// opt-in). Défaut <c>None</c> : changement sec, comportement
    /// actuel exact, aucune capture, aucun adorner. Poser
    /// <c>Interpolation</c> ou <c>Wave</c> active l'effet sur les
    /// ApplyTheme publics seulement (les bascules internes —
    /// retrait du thème actif, remplacement de l'actif — restent
    /// sèches). Un veto ThemeChanging annule aussi l'animation :
    /// elle ne part que si la bascule est acceptée. Reduced
    /// motion force le sec. Valeur d'enum invalide = None.
    /// </summary>
    public static ThemeTransitionMode TransitionMode
    {
        get => _transitionMode;
        set => _transitionMode = Compat.EnumDefini(value) ? value : ThemeTransitionMode.None;
    }

    /// <summary>
    /// Durée de l'interpolation des pinceaux, en millisecondes
    /// (nouveau v0.2.0, corrigé rapport Samuel 2026-12-18).
    /// Défaut 250. <b>0 = changement de thème classique, sec,
    /// sans animation</b>, même en mode Interpolation. Le mode
    /// décide (TransitionMode), la durée ne fait que régler la
    /// vitesse : plafond effectif dur 2 000 ms (SEC XAML-07) ; NaN, infini ou négatif = sec (0).
    /// Interruption : un nouveau
    /// ApplyTheme repart des couleurs affichées à cet instant,
    /// sans saut. Un pinceau non uni (dégradé personnalisé,
    /// opacité ou transformation) change sec pendant que les
    /// pinceaux unis glissent — documenté, pas un bloqueur. À la
    /// fin, les pinceaux exacts du thème sont réinstallés
    /// (identité ressource == pinceau du thème restaurée).
    /// </summary>
    public static double ThemeTransitionDuration { get; set; } = 250;

    /// <summary>
    /// Durée de la vague goutte d'eau, en millisecondes (nouveau
    /// v0.2.0). Défaut 500 ; plafond effectif dur 2 000 ms
    /// (SEC XAML-07 : la capture de l'ancien affichage ne
    /// survit pas au-delà). 0 = pas de vague : repli sur l'interpolation si
    /// mode Interpolation et ThemeTransitionDuration &gt; 0, sinon
    /// sec. NaN, infini ou négatif retombent sur le défaut 500.
    /// </summary>
    public static double ThemeWaveDuration { get; set; } = 500;

    /// <summary>
    /// Origine de la vague sans point explicite (nouveau v0.2.0).
    /// Défaut Center. ClickPoint demande le point à l'appelant :
    /// ApplyTheme(nom, point), point en coordonnées du contenu de
    /// la fenêtre active (ex. bouton.TranslatePoint(centre,
    /// contenuFenetre)). Un point explicite gagne toujours sur
    /// cette propriété. Valeur d'enum invalide = Center.
    /// </summary>
    public static global::CustomObjectWPF.Model.ThemeWaveOrigin ThemeWaveOrigin
    {
        get => _themeWaveOrigin;
        set => _themeWaveOrigin = Compat.EnumDefini(value)
            ? value : global::CustomObjectWPF.Model.ThemeWaveOrigin.Center;
    }

    /// <summary>
    /// Force de l'ondulation du bord de la vague (nouveau v0.2.0).
    /// Défaut Subtle (écart géométrique ~4 px) ; Strong ~19 px,
    /// anneaux secondaires plus marqués. Les deux sont à comparer
    /// à l'œil dans la vitrine avant de figer le défaut. Valeur
    /// d'enum invalide = Subtle.
    /// </summary>
    public static global::CustomObjectWPF.Model.ThemeWaveDistortion ThemeWaveDistortion
    {
        get => _themeWaveDistortion;
        set => _themeWaveDistortion = Compat.EnumDefini(value)
            ? value : global::CustomObjectWPF.Model.ThemeWaveDistortion.Subtle;
    }

    /// <summary>Vrai pendant une transition de thème animée (interpolation ou vague), nouveau v0.2.0.</summary>
    public static bool IsThemeTransitionInProgress => _transition != null;

    /// <summary>Vrai pendant la vague goutte d'eau seulement, nouveau v0.2.0.</summary>
    public static bool IsThemeWaveInProgress => _transition?.Adorner != null;

    /// <summary>
    /// Termine immédiatement la transition en cours et installe
    /// l'état final exact du thème courant (nouveau v0.2.0).
    /// Sans transition en cours : réinstalle les ressources du
    /// thème courant (no-op si déjà exactes). Appelable depuis
    /// n'importe quel thread (renvoi synchrone, voir
    /// RegisterTheme).
    /// </summary>
    public static void StopThemeTransition()
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => TerminerTransition(finaliser: true), "ThemeManager.StopThemeTransition");

    /// <summary>
    /// Enregistre un thème sous un nom (remplace celui qui portait ce
    /// nom, s'il y en avait un). Le nom ne peut pas être vide.
    /// Appelable depuis n'importe quel thread : renvoyé en
    /// synchrone sur le thread d'interface (contrat RenvoiUI :
    /// ne jamais attendre ce travail en blocage synchrone
    /// depuis le thread d'interface — await, pas Wait/Result ;
    /// Dispatcher en arrêt = aucun effet, TraceWarning).
    /// </summary>
    public static void RegisterTheme(string name, Theme theme)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => RegisterThemeCore(name, theme), "ThemeManager.RegisterTheme");

    private static void RegisterThemeCore(string name, Theme theme)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Le nom du thème ne peut pas être vide.", nameof(name));
        Compat.ThrowIfNull(theme);
        // XAML-01/02 : copie assainie+scellée, jamais la
        // référence de l'appelant.
        Theme scelle = AssainirEtSceller(theme);
        bool remplaceActif;
        lock (_verrouThemes)
        {
            remplaceActif = CurrentName != null
                && string.Equals(CurrentName, name, StringComparison.OrdinalIgnoreCase);
        }
        if (remplaceActif)
        {
            // XAML-06 (SEC lot C+D) : remplacer le thème ACTIF
            // passe par le même veto ThemeChanging qu'un
            // ApplyTheme public — avant, RegisterTheme(nomActif)
            // contournait le veto (verrouillage d'apparence
            // défait par n'importe quel composant). Veto =
            // enregistrement refusé en entier, registre et
            // ressources intacts. CASSE nommée : un handler
            // veto permanent bloque aussi ce remplacement.
            if (!Apply(scelle, NomCanonique(name), vetoable: true))
            {
                Trace.TraceWarning(
                    "ThemeManager : RegisterTheme({0}) sur le thème actif vetoé, enregistrement refusé.", name);
                return;
            }
        }
        lock (_verrouThemes) { _themes[name] = scelle; }
    }

    /// <summary>
    /// Retire un thème du registre. Faux si le nom n'existe pas ou si
    /// c'est un thème fourni (les 9 thèmes fournis ne se retirent pas).
    /// Retirer le thème ACTIF : le thème par défaut
    /// (Light, voir DefaultTheme) est appliqué immédiatement —
    /// Current, CurrentName et les ressources suivent, et
    /// ThemeChanged est levé. Avant, le retrait réussissait mais
    /// Current et les ressources restaient sur le thème retiré
    /// jusqu'au prochain ApplyTheme (état orphelin). Si le même
    /// thème reste enregistré sous un autre nom, il reste actif
    /// et CurrentName prend ce nom (aucun événement : le thème
    /// n'a pas changé, seul son nom d'enregistrement a bougé).
    /// Appelable depuis n'importe quel thread (renvoi
    /// synchrone, voir RegisterTheme) ; Dispatcher en arrêt
    /// = faux.
    /// </summary>
    public static bool UnregisterTheme(string name)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => UnregisterThemeCore(name), false, "ThemeManager.UnregisterTheme");

    private static bool UnregisterThemeCore(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        // Lecture sous verrou (re-vérification adverse
        // 2026-12-06) : sans Application, l'exécution est
        // directe multi-thread — le TryGetValue hors verrou
        // courait contre un RegisterTheme concurrent.
        Theme? theme;
        lock (_verrouThemes) { _themes.TryGetValue(name, out theme); }
        if (theme == null) return false;
        if (ReferenceEquals(theme, Light) || ReferenceEquals(theme, Dark)
            || ReferenceEquals(theme, Green) || ReferenceEquals(theme, Sunset)
            || ReferenceEquals(theme, Ocean) || ReferenceEquals(theme, Violet)
            || ReferenceEquals(theme, Sakura) || ReferenceEquals(theme, Crimson)
            || ReferenceEquals(theme, Neon)) return false;
        // Audit profond 2026-12-05 : la protection par référence
        // seule était contournable — RegisterTheme("Light", autre)
        // remplace l'instance, puis UnregisterTheme("Light")
        // retirait la clé intégrée du registre. Les 9 noms
        // intégrés sont protégés par nom (insensible à la casse) :
        // la clé reste toujours présente (le thème enregistré
        // sous ce nom peut être remplacé, jamais retiré).
        if (string.Equals(name, "Light", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Dark", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Green", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Sunset", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Ocean", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Violet", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Sakura", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Crimson", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Neon", StringComparison.OrdinalIgnoreCase)) return false;
        // etaitActif par référence seulement (re-vérification
        // adverse 2026-12-06) : l'ancien test incluait
        // CurrentName == name — retirer un nom éjectait un
        // clone actif portant ce Name mais absent du registre
        // (ApplyTheme(CloneTheme(...)) puis UnregisterTheme
        // retombait sur Light en perdant le thème appliqué,
        // alors que ses ressources sont installées et valides).
        bool etaitActif = ReferenceEquals(Current, theme);
        string? autreNom = null;
        if (etaitActif && Current != null)
        {
            lock (_verrouThemes)
            {
                foreach (KeyValuePair<string, Theme> paire in _themes)
                {
                    if (!string.Equals(paire.Key, name, StringComparison.OrdinalIgnoreCase)
                        && ReferenceEquals(paire.Value, Current)) { autreNom = paire.Key; break; }
                }
            }
        }
        if (etaitActif && autreNom == null)
        {
            // XAML-06, même garde que RegisterTheme : la
            // retombée Light d'un retrait de l'actif est
            // vetoable ; veto = retrait refusé (faux), thème
            // toujours enregistré et actif, aucun orphelin.
            if (!Apply(DefaultTheme, "Light", vetoable: true))
            {
                Trace.TraceWarning(
                    "ThemeManager : UnregisterTheme({0}) de l'actif vetoé, retrait refusé.", name);
                return false;
            }
        }
        lock (_verrouThemes)
        {
            if (!_themes.Remove(name)) return false;
        }
        if (etaitActif && autreNom != null)
            CurrentName = autreNom;
        return true;
    }

    /// <summary>
    /// Retourne une copie indépendante du thème enregistré sous ce
    /// nom (voir Theme.Clone), ou null si le nom n'existe pas.
    /// Insensible à la casse, comme ApplyTheme. Sert à partir d'un
    /// thème fourni et à le personnaliser sans toucher à l'original
    /// 
    ///   var t = ThemeManager.CloneTheme("Dark");
    ///   t.Accent = monPinceau;
    ///   ThemeManager.RegisterTheme("Perso", t);
    ///   ThemeManager.ApplyTheme("Perso");
    /// CloneTheme n'ajoute rien au registre et ne renomme pas la
    /// copie : son Name reste celui du thème d'origine (ex. :
    /// "Dark"). C'est RegisterTheme("Perso", t) qui nomme la
    /// copie dans le registre, sous le nom choisi (décision
    /// 5.12) ; on peut aussi changer t.Name avant de
    /// l'enregistrer.
    /// Appelable depuis n'importe quel thread (renvoi
    /// synchrone, voir RegisterTheme) ; Dispatcher en arrêt
    /// = null.
    /// </summary>
    public static Theme? CloneTheme(string name)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => CloneThemeCore(name), null, "ThemeManager.CloneTheme");

    private static Theme? CloneThemeCore(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        Theme? theme;
        lock (_verrouThemes) { _themes.TryGetValue(name, out theme); }
        return theme?.Clone();
    }

    /// <summary>
    /// Applique le thème enregistré sous ce nom. Faux si le nom
    /// n'existe pas ou si un handler ThemeChanging veto la
    /// bascule (rien ne change dans les deux cas). Insensible à la casse.
    /// Appelable depuis n'importe quel thread (renvoi
    /// synchrone, voir RegisterTheme) ; Dispatcher en arrêt
    /// = faux. ThemeChanged part sur le thread d'interface.
    /// </summary>
    public static bool ApplyTheme(string name)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => ApplyThemeCore(name), false, "ThemeManager.ApplyTheme");

    /// <summary>
    /// Comme ApplyTheme(string), avec l'origine de la vague
    /// goutte d'eau au point fourni (nouveau v0.2.0) : point en
    /// coordonnées du contenu de la fenêtre active, typiquement
    /// le centre du bouton cliqué converti par TranslatePoint.
    /// Le point explicite gagne sur ThemeWaveOrigin ; hors mode
    /// Wave il est ignoré. Point NaN ou infini = centre.
    /// </summary>
    public static bool ApplyTheme(string name, Point waveOrigin)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => ApplyThemeCore(name, waveOrigin), false, "ThemeManager.ApplyTheme");

    private static bool ApplyThemeCore(string name, Point? waveOrigin = null)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        Theme? theme;
        lock (_verrouThemes) { _themes.TryGetValue(name, out theme); }
        if (theme == null) return false;
        // Faux aussi sur veto ThemeChanging (décision 7.3 :
        // même signal que « nom inconnu »).
        return Apply(theme, NomCanonique(name), vetoable: true, waveOrigin);
    }

    // Nom canonique : CurrentName gardait la casse de l'appelant
    // (ApplyTheme("dArK") -> CurrentName "dArK"), donc une
    // comparaison == "Dark" côté consommateur échouait.
    // CurrentName rend la casse de la clé du registre.
    private static string NomCanonique(string name)
    {
        lock (_verrouThemes)
        {
            foreach (string cle in _themes.Keys)
            {
                if (string.Equals(cle, name, StringComparison.OrdinalIgnoreCase))
                    return cle;
            }
        }
        return name;
    }

    /// <summary>
    /// Applique un thème (enregistré ou non). CurrentName devient le
    /// nom sous lequel il est enregistré, ou son Name s'il ne l'est pas.
    /// Appelable depuis n'importe quel thread (renvoi
    /// synchrone, voir RegisterTheme) ; Dispatcher en arrêt
    /// = aucun effet, TraceWarning.
    /// </summary>
    public static void ApplyTheme(Theme theme)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => ApplyThemeCore(theme), "ThemeManager.ApplyTheme");

    /// <summary>
    /// Comme ApplyTheme(Theme), avec l'origine de la vague au
    /// point fourni (nouveau v0.2.0, voir ApplyTheme(string,
    /// Point)).
    /// </summary>
    public static void ApplyTheme(Theme theme, Point waveOrigin)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => ApplyThemeCore(theme, waveOrigin), "ThemeManager.ApplyTheme");

    private static void ApplyThemeCore(Theme theme, Point? waveOrigin = null)
    {
        Compat.ThrowIfNull(theme);
        // XAML-01/02 : copie assainie+scellée (identité si déjà
        // scellé : intégré/registre/Current gardent la leur).
        Theme scelle = AssainirEtSceller(theme);
        string? name = null;
        lock (_verrouThemes)
        {
            foreach (KeyValuePair<string, Theme> paire in _themes)
            {
                if (ReferenceEquals(paire.Value, scelle)) { name = paire.Key; break; }
            }
        }
        Apply(scelle, name ?? scelle.Name, vetoable: true, waveOrigin);
    }

    // Les 10 clés du thème, dans l'ordre historique de pose.
    private static readonly string[] ClesTheme =
    {
        BackgroundKey, SurfaceKey, ForegroundKey, ForegroundSecondaryKey,
        AccentKey, AccentForegroundKey, BorderKey, ErrorKey, SuccessKey, WarningKey,
    };

    private static readonly HashSet<string> ClesThemeEnsemble = new(ClesTheme);

    // Dictionnaire fusionné du thème actif (HORM-08) : il vit en
    // DERNIER dans Application.Current.Resources.MergedDictionaries
    // (priorité maximale parmi les fusionnés, sous les entrées
    // directes de la racine — la priorité que les poses directes
    // avaient avant). Remplacé en bloc à chaque bascule : une
    // seule notification de collection, donc une seule vague
    // d'invalidation des références de ressources, contre 10
    // poses séparées avant. null tant qu'aucun thème n'a été
    // appliqué avec une Application.
    private static ResourceDictionary? _dictionnaireTheme;

    // Réentrance de ThemeChanged (re-vérification adverse
    // 2026-12-06) : un handler qui rebascule partait en
    // récursion — le handler idempotent « s'assurer que Dark
    // est actif » relançait ThemeChanged à l'infini (la repose
    // V15 coupe la vague de ressources, pas l'événement)
    // jusqu'au StackOverflow, crash non rattrapable prouvé en
    // console. Pendant l'émission, une demande imbriquée du
    // thème en cours d'annonce (même instance, même nom) est
    // un no-op ; une autre demande est mise en file et
    // appliquée après l'émission complète, puis annoncée à
    // son tour — tous les handlers voient l'événement courant
    // avant la bascule suivante. La file est bornée à
    // BorneReentrance bascules par appel externe : un handler
    // ping-pong Dark<->Light est coupé avec TraceWarning au
    // lieu de geler le processus (zéro gel). _verrouApply
    // sérialise aussi les Apply concurrents sans Application
    // (exécution directe multi-thread : Current/CurrentName
    // déchirés entre deux bascules).
    private static readonly object _verrouApply = new();
    private static bool _emissionEnCours;
    // Journal 282 (THC-04) : bascule en cours d'émission
    // (Changing puis Changed). La déduplication réentrante
    // compare à CETTE bascule, pas à Current : pendant
    // ThemeChanging, Current vaut encore l'ancien thème, donc
    // comparer à Current avalait exactement la demande
    // ping-pong de retour à l'ancien thème (2 événements au
    // lieu de la borne 100). Pendant ThemeChanged, la bascule
    // en cours == Current : comportement inchangé.
    private static (Theme Theme, string? Nom)? _basculeEnCours;
    private static readonly Queue<(Theme Theme, string? Nom, bool Vetoable, Point? Origine)> _fileReentrance = new();
    private const int BorneReentrance = 100;

    // Pose le thème : dictionnaire fusionné d'abord (si
    // l'installation levait, Current resterait l'ancien thème,
    // cohérent avec les ressources), puis Current /
    // CurrentName, puis l'événement isolé. Les contrôles qui
    // utilisent les clés en DynamicResource suivent le
    // changement tout seuls.
    // Retourne vrai si la bascule initiale a été appliquée,
    // faux si elle a été vetoée (ThemeChanging) ou annulée
    // par un handler qui lève (l'exception est alors relancée
    // après le drainage de la file). Une demande réentrante
    // mise en file retourne vrai (acceptée ; son veto éventuel
    // se joue quand son tour vient, sans retour synchrone
    // possible vers le handler qui l'a demandée).
    private static bool Apply(Theme theme, string? name, bool vetoable, Point? waveOrigin = null)
    {
        lock (_verrouApply)
        {
            if (_emissionEnCours)
            {
                Theme? themeEnCours = _basculeEnCours?.Theme ?? Current;
                string? nomEnCours = _basculeEnCours?.Nom ?? CurrentName;
                if (ReferenceEquals(themeEnCours, theme)
                    && string.Equals(name, nomEnCours, StringComparison.OrdinalIgnoreCase))
                    return true;
                _fileReentrance.Enqueue((theme, name, vetoable, waveOrigin));
                return true;
            }
            _emissionEnCours = true;
        }
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? erreurHandler = null;
        bool resultatInitial = false;
        bool premier = true;
        try
        {
            (Theme Theme, string? Nom, bool Vetoable, Point? Origine) courant = (theme, name, vetoable, waveOrigin);
            int bascules = 0;
            while (true)
            {
                lock (_verrouApply) { _basculeEnCours = (courant.Theme, courant.Nom); }
                // ThemeChanging (nouveau v61) : avant
                // l'installation, seulement sur les bascules
                // vetoables (ApplyTheme publics). Veto ou
                // handler qui lève = bascule annulée, état
                // intact, ThemeChanged jamais levé pour cette
                // bascule ; la file continue (chaque bascule
                // en file reçoit son propre ThemeChanging).
                bool veto = false;
                if (courant.Vetoable)
                {
                    Theme? avant;
                    lock (_verrouApply) { avant = Current; }
                    (bool annule, System.Runtime.ExceptionServices.ExceptionDispatchInfo? erreurChanging)
                        = EmettreThemeChanging(avant, courant.Theme, courant.Nom);
                    if (erreurChanging != null)
                    {
                        // Échec fermé (décision 7.4) : avant
                        // l'installation, annuler ne laisse
                        // aucun état à moitié fait.
                        erreurHandler ??= erreurChanging;
                        annule = true;
                    }
                    veto = annule;
                }
                if (!veto)
                {
                    Theme? ancien;
                    lock (_verrouApply)
                    {
                        ancien = Current;
                        InstallerAvecTransition(courant.Theme, courant.Vetoable, courant.Origine, premier);
                        Current = courant.Theme;
                        CurrentName = courant.Nom;
                    }
                    erreurHandler ??= EmettreThemeChanged(ancien, courant.Theme, courant.Nom);
                    if (premier) resultatInitial = true;
                }
                premier = false;
                bascules++;
                lock (_verrouApply)
                {
                    bool suivant = false;
                    while (_fileReentrance.Count > 0)
                    {
                        (Theme Theme, string? Nom, bool Vetoable, Point? Origine) prochain = _fileReentrance.Dequeue();
                        if (ReferenceEquals(prochain.Theme, Current)
                            && string.Equals(prochain.Nom, CurrentName, StringComparison.OrdinalIgnoreCase))
                            continue;
                        courant = prochain;
                        suivant = true;
                        break;
                    }
                    if (!suivant) break;
                    if (bascules >= BorneReentrance)
                    {
                        Trace.TraceWarning("ThemeManager : boucle de réentrance ThemeChanged coupée après {0} bascules (handler qui rebascule en boucle ?).", BorneReentrance);
                        break;
                    }
                }
            }
        }
        finally
        {
            lock (_verrouApply)
            {
                _emissionEnCours = false;
                _basculeEnCours = null;
                _fileReentrance.Clear();
            }
        }
        erreurHandler?.Throw();
        return resultatInitial;
    }

    // Émission isolée de ThemeChanging : même patron que
    // EmettreThemeChanged (liste d'invocation figée, chaque
    // handler appelé même après un veto ou une exception —
    // un veto n'empêche pas les autres handlers de préparer
    // ou de nettoyer). Rend le veto final et la première
    // exception éventuelle ; l'appelant annule la bascule
    // dans les deux cas.
    private static (bool Annule, System.Runtime.ExceptionServices.ExceptionDispatchInfo? Erreur) EmettreThemeChanging(Theme? ancien, Theme theme, string? name)
    {
        EventHandler<ThemeChangingEventArgs>? handlers = ThemeChanging;
        if (handlers == null) return (false, null);
        var args = new ThemeChangingEventArgs(ancien, theme, name);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? erreur = null;
        foreach (Delegate handler in handlers.GetInvocationList())
        {
            try { ((EventHandler<ThemeChangingEventArgs>)handler)(null, args); }
            catch (Exception ex) { erreur ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex); }
        }
        return (args.Cancel, erreur);
    }

    // Émission isolée : ThemeChanged?.Invoke (multicast)
    // laissait un handler qui lève priver les handlers suivants
    // de l'événement (prouvé en console : second handler jamais
    // appelé). Chaque handler est maintenant appelé ; la
    // première exception est relancée à l'appelant après
    // l'émission complète et le drainage de la file — l'état est
    // déjà cohérent et le bug du handler reste visible au lieu
    // d'être avalé.
    private static System.Runtime.ExceptionServices.ExceptionDispatchInfo? EmettreThemeChanged(Theme? ancien, Theme theme, string? name)
    {
        EventHandler<ThemeChangedEventArgs>? handlers = ThemeChanged;
        if (handlers == null) return null;
        var args = new ThemeChangedEventArgs(ancien, theme, name);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? erreur = null;
        foreach (Delegate handler in handlers.GetInvocationList())
        {
            try { ((EventHandler<ThemeChangedEventArgs>)handler)(null, args); }
            catch (Exception ex) { erreur ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex); }
        }
        return erreur;
    }

    private static void InstallerRessources(Theme theme, bool forcer = false)
    {
        Application? app = Application.Current;
        if (app != null)
        {
            InstallerDictionnaireTheme(app.Resources, theme, forcer: forcer);
            return;
        }
        PlanifierReessaiInstallation();
    }

    // ApplyTheme avant la création de l'Application (appel
    // depuis Main avant new App(), constructeur statique) :
    // Current était posé mais aucune ressource n'existait —
    // les clés Theme* restaient absentes jusqu'au prochain
    // ApplyTheme. Réessai unique en priorité Background :
    // quand le Dispatcher pompe (App.Run), si l'Application
    // existe et qu'aucun dictionnaire n'est installé, le
    // thème courant est installé sans relancer ThemeChanged
    // (déjà émis). Sans Application du tout (console), le
    // réessai ne fait rien et le prochain Apply le replanifie.
    private static bool _reessaiPlanifie;

    private static void PlanifierReessaiInstallation()
    {
        lock (_verrouApply)
        {
            if (_reessaiPlanifie) return;
            _reessaiPlanifie = true;
        }
        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Background,
            new Action(() =>
            {
                lock (_verrouApply) { _reessaiPlanifie = false; }
                Application? app = Application.Current;
                Theme? courant = Current;
                if (app != null && courant != null && _dictionnaireTheme == null)
                    InstallerDictionnaireTheme(app.Resources, courant);
            }));
    }

    // Construit le dictionnaire du thème hors arbre : poser ses
    // 10 entrées ne notifie personne (aucun hôte), le coût est
    // celui de 10 insertions dans un dictionnaire ordinaire.
    // Transfert inter-thread : un pinceau non gelé construit en
    // arrière-plan lève dès la lecture de Color — copie gelée
    // pour les ressources ; le pinceau du thème (thread UI)
    // reste tel quel.
    private static ResourceDictionary ConstruireDictionnaireTheme(Theme theme)
    {
        var dictionnaire = new ResourceDictionary();
        dictionnaire[BackgroundKey] = PinceauHelper.Transfere(theme.Background) ?? System.Windows.Media.Brushes.Transparent;
        dictionnaire[SurfaceKey] = PinceauHelper.Transfere(theme.Surface) ?? System.Windows.Media.Brushes.Transparent;
        dictionnaire[ForegroundKey] = PinceauHelper.Transfere(theme.Foreground) ?? System.Windows.Media.Brushes.Transparent;
        dictionnaire[ForegroundSecondaryKey] = PinceauHelper.Transfere(theme.ForegroundSecondary) ?? System.Windows.Media.Brushes.Transparent;
        dictionnaire[AccentKey] = PinceauHelper.Transfere(theme.Accent) ?? System.Windows.Media.Brushes.Transparent;
        dictionnaire[AccentForegroundKey] = PinceauHelper.Transfere(theme.AccentForeground) ?? System.Windows.Media.Brushes.Transparent;
        dictionnaire[BorderKey] = PinceauHelper.Transfere(theme.Border) ?? System.Windows.Media.Brushes.Transparent;
        dictionnaire[ErrorKey] = PinceauHelper.Transfere(theme.Error) ?? System.Windows.Media.Brushes.Transparent;
        dictionnaire[SuccessKey] = PinceauHelper.Transfere(theme.Success) ?? System.Windows.Media.Brushes.Transparent;
        dictionnaire[WarningKey] = PinceauHelper.Transfere(theme.Warning) ?? System.Windows.Media.Brushes.Transparent;
        return dictionnaire;
    }

    // HORM-08 — remplacement en bloc du dictionnaire de thème.
    // Avant : 10 poses `ressources[cle] = pinceau`, chacune
    // notifiait le dictionnaire et déclenchait une vague
    // d'invalidation parcourant tout l'arbre visuel (ré-évaluation
    // des DynamicResource abonnés à la clé, propagation des
    // propriétés héritées, invalidation measure/render). Sur
    // 5 000 contrôles, 9 des 10 vagues ne trouvaient aucun abonné
    // (seul ThemeForeground est référencé par les contrôles de
    // la librairie) mais payaient le parcours complet : phase
    // thème mesurée à 102 s contre 23 s de layout initial.
    // Maintenant : le nouveau dictionnaire remplace l'ancien en
    // une seule mutation de MergedDictionaries — une vague.
    //
    // Contrat (variante A) : les 10 clés Theme* appartiennent à
    // ThemeManager. Une entrée Theme* posée directement dans
    // Application.Current.Resources (App.xaml du designer, pose
    // en code) est retirée à la bascule — c'est déjà le
    // comportement historique (ApplyTheme écrasait ces clés).
    // Les clés étrangères survivent : celles de la racine ne
    // sont jamais touchées, et celles qu'un consommateur aurait
    // mises dans le dictionnaire de thème sont recopiées dans le
    // nouveau. Un dictionnaire fusionné du consommateur est
    // préservé ; le dictionnaire de thème, posé en dernier,
    // garde la priorité sur les clés Theme* (comme les entrées
    // directes la gardaient avant). Personnaliser une couleur =
    // CloneTheme + RegisterTheme.
    private static void InstallerDictionnaireTheme(ResourceDictionary ressources, Theme theme,
        ResourceDictionary? candidatPreconstruit = null, bool forcer = false)
    {
        ResourceDictionary candidat = candidatPreconstruit ?? ConstruireDictionnaireTheme(theme);
        var fusionnes = ressources.MergedDictionaries;
        int index = _dictionnaireTheme != null ? fusionnes.IndexOf(_dictionnaireTheme) : -1;
        bool enPlace = index >= 0 && index == fusionnes.Count - 1;

        // Ombres : une valeur Theme* effective qui n'est pas
        // celle du dictionnaire de thème (entrée directe posée
        // par le consommateur dans la racine — elle bat le
        // fusionné et figerait la clé). Détection par valeur
        // effective, sans dépendre de la sémantique de Keys.
        bool ombre = false;
        if (_dictionnaireTheme != null)
        {
            foreach (string cle in ClesTheme)
            {
                object? effectif = ressources.Contains(cle) ? ressources[cle] : null;
                object? duTheme = _dictionnaireTheme.Contains(cle) ? _dictionnaireTheme[cle] : null;
                if (!ReferenceEquals(effectif, duTheme)) { ombre = true; break; }
            }
        }

        // Repose du même thème : rien à invalider. SAUF dictionnaire
        // préconstruit (interpolation v0.2.0) : ses pinceaux
        // temporaires démarrent aux couleurs affichées, donc
        // « équivalents » à l'installé par couleur — le raccourci
        // les jetait et l'interpolation animait des pinceaux hors
        // ressources (fond resté blanc, CI 373/375/376 ANIM-22 ;
        // les horloges WPF n'étaient pas le mécanisme). Forcer
        // l'installation du préconstruit.
        if (!forcer && candidatPreconstruit == null
            && enPlace && !ombre && DictionnairesEquivalents(_dictionnaireTheme!, candidat))
            return;

        // BeginInit imbriqué : le consommateur peut déjà être dans
        // une transaction de ressources (chargement XAML de
        // App.xaml, édition groupée) — ResourceDictionary. BeginInit
        // lève alors InvalidOperationException (source WPF :
        // NestedBeginInitNotSupported). On s'insère dans sa
        // transaction : ses notifications sont déjà différées et son
        // EndInit tirera la vague collective (NotifyOwners à
        // EndInit, source WPF).
        bool initPropre = false;
        try { ressources.BeginInit(); initPropre = true; }
        catch (InvalidOperationException) { /* transaction du consommateur en cours */ }
        try
        {
            // Clés étrangères de l'ancien dictionnaire de thème :
            // recopiées, tout type de clé. Le consommateur ne perd que
            // les 10 clés Theme*.
            if (_dictionnaireTheme != null)
            {
                foreach (System.Collections.DictionaryEntry entree in _dictionnaireTheme)
                {
                    if (entree.Key is string cle && ClesThemeEnsemble.Contains(cle)) continue;
                    candidat[entree.Key] = entree.Value;
                }
            }
            // Pointer sur le candidat avant de muter les
            // fusionnés : si une mutation levait, le prochain
            // Apply répare (IndexOf = -1, reposé en dernier)
            // au lieu de recopier les clés étrangères d'un
            // dictionnaire périmé.
            _dictionnaireTheme = candidat;
            if (enPlace)
                fusionnes[index] = candidat;
            else
            {
                if (index >= 0) fusionnes.RemoveAt(index);
                fusionnes.Add(candidat);
            }
            // Retirer les ombres (faux = rien à retirer, aucune
            // notification). Au premier Apply, ce sont les clés
            // App.xaml du designer : migration en une fois.
            foreach (string cle in ClesTheme)
                ressources.Remove(cle);
        }
        finally
        {
            if (initPropre) ressources.EndInit();
        }
    }

    // V54, remonté au niveau dictionnaire : le candidat rend
    // exactement comme l'installé → aucun remplacement, aucune
    // invalidation. L'événement ThemeChanged part quand même,
    // comme avant.
    private static bool DictionnairesEquivalents(ResourceDictionary installe, ResourceDictionary candidat)
    {
        foreach (string cle in ClesTheme)
        {
            object? actuel = installe.Contains(cle) ? installe[cle] : null;
            object? nouveau = candidat.Contains(cle) ? candidat[cle] : null;
            if (!PinceauxEquivalents(actuel, nouveau)) return false;
        }
        return true;
    }

    private static bool PinceauxEquivalents(object? actuel, object? nouveau)
    {
        if (ReferenceEquals(actuel, nouveau)) return true;
        // Audit profond 2026-12-05 (repris de PoserPinceau) :
        // l'égalité visuelle ne vaut que si l'actuel est GELÉ
        // (immuable, donc interchangeable). Un actuel modifiable
        // gardé casserait l'identité « ressource == pinceau du
        // thème actif » : modifier ensuite le pinceau du nouveau
        // thème en place ne mettrait pas l'UI à jour, et modifier
        // l'ancien la changerait sans ApplyTheme.
        return actuel is SolidColorBrush actuelUni && nouveau is SolidColorBrush nouveauUni
            && actuelUni.IsFrozen
            && actuelUni.Color == nouveauUni.Color
            && actuelUni.Opacity == nouveauUni.Opacity
            && SansTransformation(actuelUni.Transform) && SansTransformation(nouveauUni.Transform)
            && SansTransformation(actuelUni.RelativeTransform) && SansTransformation(nouveauUni.RelativeTransform);
    }

    private static bool SansTransformation(Transform? transformation) =>
        transformation == null || transformation.Value.IsIdentity;

    // =================================================================
    // Transitions de thème animées (v0.2.0, vague 3) — opt-in.
    // Deux effets, un seul état réel : le nouveau thème est installé
    // pour vrai dès le départ (Current + ressources), l'effet ne fait
    // que révéler. Interruption, redimensionnement ou échec de
    // capture retombent donc toujours sur un état déjà correct —
    // l'effet ne peut jamais empêcher le changement de thème.
    // - Interpolation : entrée du dictionnaire de thème remplacée
    //   par image par un pinceau gelé à la couleur interpolée
    //   (un pinceau en ressources est gelé, CI 377) ;
    //   à la fin les pinceaux exacts du thème sont réinstallés.
    // - Vague : redessin adorner par image (une passe LayoutUpdated
    //   par image pendant ~500 ms, bornée par la cadence d'écran,
    //   mesurée ANIM-31 : 51 images/600 ms au CI 373) ; capture
    //   bitmap de l'ancien affichage posée en
    //   adorner non cliquable par-dessus le nouveau thème installé
    //   dessous, masque circulaire ondulé qui grandit, anneaux
    //   secondaires, couche retirée à la fin. Fenêtre active
    //   seulement ; les autres fenêtres changent sec (ressources
    //   app-wide). Popups et menus ouverts ne sont pas capturés
    //   (visuels séparés) : ils montrent le nouveau thème tout de
    //   suite, documenté.
    // =================================================================

    private sealed class TransitionEnCours
    {
        public int Jeton;
        public Theme Theme = null!;
        public List<(string Cle, Color Depart, Color Arrivee)>? PinceauxAnimes;
        public VagueAdorner? Adorner;
        public AdornerLayer? Couche;
        public FrameworkElement? Racine;
        public SizeChangedEventHandler? SurTaille;
        public EventHandler? SurRendu;
        public System.Windows.Threading.DispatcherTimer? Minuteur;
        public long DernierRendu;
        public bool ParFilet;
    }

    private static TransitionEnCours? _transition;
    private static int _jetonTransition;

    // Diagnostics internes (scénarios ANIM-21..31 par réflexion,
    // précédent SelectionSelectorGarde) : dernières valeurs
    // mesurées de la vague/capture, jamais une API publique.
    internal static double DiagnosticWaveRadius { get; private set; }
    internal static double DiagnosticWaveOriginX { get; private set; }
    internal static double DiagnosticWaveOriginY { get; private set; }
    internal static double DiagnosticWaveAmplitude { get; private set; }
    internal static int DiagnosticWaveRingCount { get; private set; }
    internal static double DiagnosticCaptureMs { get; private set; }
    internal static long DiagnosticCapturePixels { get; private set; }
    internal static string DiagnosticLastFallback { get; private set; } = string.Empty;
    // Diagnostics interpolation (v0.2.2, rapport Samuel :
    // saccade + latence) : images rendues, installations de
    // dictionnaire (initiale + images, hors réinstallation
    // finale exacte), attente avant la première image. Jamais
    // une API publique ; lus par ANIM-22.
    internal static int DiagnosticInterpolationFrames { get; private set; }
    internal static int DiagnosticInterpolationInstallations { get; private set; }
    internal static double DiagnosticInterpolationFirstFrameMs { get; private set; }

    // SEC lot C+D (XAML-07) : plafond dur 2 000 ms sur les
    // deux durées effectives. La capture d'écran de la vague
    // (contenu possiblement sensible) ne reste plus affichée
    // ni retenue au-delà, et une interpolation énorme ne
    // laisse plus les couleurs d'erreur/succès indiscernables
    // indéfiniment. CASSE nommée : les durées > 2 s
    // précédemment honorées telles quelles (choix Samuel
    // 2026-12-18) sont ramenées à 2 s effectives ; la valeur
    // posée reste relisible telle quelle.
    internal const double PlafondDureeTransitionMs = 2000;

    private static double DureeInterpolationEffective()
    {
        double d = ThemeTransitionDuration;
        if (double.IsNaN(d) || double.IsInfinity(d) || d <= 0) return 0;
        return Math.Min(d, PlafondDureeTransitionMs);
    }

    private static double DureeVagueEffective()
    {
        double d = ThemeWaveDuration;
        if (double.IsNaN(d) || double.IsInfinity(d) || d < 0) d = 500;
        return Math.Min(d, PlafondDureeTransitionMs);
    }

    // Installe le thème demandé, avec l'effet opt-in si applicable.
    // Appelé depuis Apply APRÈS le veto ThemeChanging (veto = rien
    // ne part, aucune capture) et AVANT Current = nouveau thème :
    // ici Current vaut encore l'ancien thème, les couleurs
    // affichées sont celles du dictionnaire installé (valeurs
    // animées comprises si une interpolation est en vol).
    private static void InstallerAvecTransition(Theme theme, bool vetoable,
        Point? waveOrigin, bool premier)
    {
        // Repose du thème déjà visé par la transition en cours :
        // laisser l'effet finir, ne rien réinstaller (sinon la
        // repose couperait l'animation qu'elle redemande).
        if (_transition != null && ReferenceEquals(_transition.Theme, theme)
            && ReferenceEquals(Current, theme))
            return;

        bool anime = vetoable && Application.Current != null && Current != null
            && !AnimationManager.IsReducedMotion;
        ThemeTransitionMode mode = _transitionMode;
        double dureeInterpolation = DureeInterpolationEffective();
        // Le mode décide seul : une durée posée sans mode ne crée
        // plus d'animation (design law, rien d'imposé), et
        // durée 0 en mode Interpolation = sec classique.
        if (mode == ThemeTransitionMode.Interpolation && dureeInterpolation <= 0)
            mode = ThemeTransitionMode.None;
        // Bascule en file de réentrance : pas de capture par
        // bascule (un handler ping-pong capturerait 100 fois la
        // fenêtre) — interpolation ou sec, nommé ici.
        if (mode == ThemeTransitionMode.Wave && !premier)
            mode = dureeInterpolation > 0
                ? ThemeTransitionMode.Interpolation : ThemeTransitionMode.None;

        if (!anime || mode == ThemeTransitionMode.None)
        {
            TerminerTransition(finaliser: false);
            InstallerRessources(theme);
            return;
        }

        if (mode == ThemeTransitionMode.Wave)
        {
            double dureeVague = DureeVagueEffective();
            if (dureeVague > 0 && EssayerDemarrerVague(theme, waveOrigin, dureeVague))
                return;
            if (dureeVague == 0)
                DiagnosticLastFallback = "ThemeWaveDuration=0";
            // Repli : interpolation seulement si le mode l'a
            // demandée et durée > 0, sinon sec. Le
            // thème n'est pas encore installé à ce stade (la
            // capture précède l'installation), le repli est donc
            // sans flash.
            if (_transitionMode != ThemeTransitionMode.Interpolation
                || dureeInterpolation <= 0)
            {
                TerminerTransition(finaliser: false);
                InstallerRessources(theme);
                return;
            }
            mode = ThemeTransitionMode.Interpolation;
        }

        DemarrerInterpolation(theme, dureeInterpolation);
    }

    // Couleurs affichées par clé : le pinceau installé s'il est uni
    // sans transformation ni opacité partielle (valeur animée en
    // vol comprise), sinon null = cette clé changera sec.
    private static Dictionary<string, Color?> CouleursAffichees()
    {
        var couleurs = new Dictionary<string, Color?>();
        foreach (string cle in ClesTheme)
        {
            Color? couleur = null;
            if (_dictionnaireTheme != null && _dictionnaireTheme.Contains(cle)
                && _dictionnaireTheme[cle] is SolidColorBrush uni
                && uni.Opacity == 1
                && SansTransformation(uni.Transform)
                && SansTransformation(uni.RelativeTransform))
                couleur = uni.Color;
            couleurs[cle] = couleur;
        }
        return couleurs;
    }

    private static Brush PinceauTheme(Theme theme, string cle) => cle switch
    {
        BackgroundKey => theme.Background,
        SurfaceKey => theme.Surface,
        ForegroundKey => theme.Foreground,
        ForegroundSecondaryKey => theme.ForegroundSecondary,
        AccentKey => theme.Accent,
        AccentForegroundKey => theme.AccentForeground,
        BorderKey => theme.Border,
        ErrorKey => theme.Error,
        SuccessKey => theme.Success,
        _ => theme.Warning,
    };

    // Canal RGB interpolé linéairement (demande Samuel,
    // rapport v0.2.1 : « calcul RGB réparti équitablement sur
    // la durée ») : pas constant par unité de temps, contre
    // l'ancien ease cosinus (pas 2 -> 21 -> 2 sur un delta de
    // 200 en 15 images : immobile aux bouts, saut au milieu).
    // Fonction pure sans type WPF, extractible en console.
    internal static byte CanalInterpole(byte depart, int delta, double progression)
    {
        if (double.IsNaN(progression) || progression <= 0) return depart;
        if (progression >= 1) return (byte)(depart + delta);
        return (byte)Math.Round(depart + delta * progression);
    }

    private static void DemarrerInterpolation(Theme theme, double dureeMs)
    {
        Dictionary<string, Color?> affichees = CouleursAffichees();
        var pinceauxAnimes =
            new List<(string Cle, Color Depart, Color Arrivee)>();
        var pinceauxFixes = new List<(string Cle, Brush Pinceau)>();
        foreach (string cle in ClesTheme)
        {
            Brush final = PinceauHelper.Transfere(PinceauTheme(theme, cle))
                ?? Brushes.Transparent;
            if (affichees[cle] is Color depart
                && final is SolidColorBrush uniFinal
                && uniFinal.Opacity == 1
                && SansTransformation(uniFinal.Transform)
                && SansTransformation(uniFinal.RelativeTransform))
            {
                pinceauxAnimes.Add((cle, depart, uniFinal.Color));
            }
            else
            {
                // Dégradé personnalisé / opacité / transformation /
                // ancien affichage non uni : sec pour cette clé.
                pinceauxFixes.Add((cle, final));
            }
        }
        TerminerTransition(finaliser: false);
        if (pinceauxAnimes.Count == 0)
        {
            DiagnosticLastFallback = "aucun pinceau interpolable";
            InstallerRessources(theme);
            return;
        }
        Application app = Application.Current!;
        DiagnosticInterpolationFrames = 0;
        DiagnosticInterpolationInstallations = 0;
        DiagnosticInterpolationFirstFrameMs = -1;
        // Installation initiale seulement si une clé change sec
        // (dégradé etc., ANIM-22 l'exige synchrone). Toutes clés
        // animées : le dictionnaire temporaire porterait les
        // couleurs de départ déjà affichées — une vague
        // d'invalidation complète pour zéro changement visible,
        // payée avant la première image (latence d'activation,
        // rapport Samuel v0.2.1). La première image installe
        // en bloc.
        if (pinceauxFixes.Count > 0)
        {
            var initial = new ResourceDictionary();
            foreach ((string cle, Color depart, _) in pinceauxAnimes)
            {
                var temporaire = new SolidColorBrush(depart);
                temporaire.Freeze();
                initial[cle] = temporaire;
            }
            foreach ((string cle, Brush pinceau) in pinceauxFixes)
                initial[cle] = pinceau;
            InstallerDictionnaireTheme(app.Resources, theme, initial);
            DiagnosticInterpolationInstallations++;
        }
        var transition = new TransitionEnCours
        {
            Jeton = ++_jetonTransition,
            Theme = theme,
            PinceauxAnimes = pinceauxAnimes,
        };
        _transition = transition;
        // Une seule vague d'invalidation par image (HORM-08,
        // rapport Samuel v0.2.1 : saccade) : le candidat est
        // construit hors arbre (poses sans notification) puis
        // remplace le dictionnaire fusionné en bloc via
        // InstallerDictionnaireTheme (BeginInit/EndInit = une
        // notification). Avant : jusqu'à 10 poses
        // _dictionnaireTheme[cle] par image, chacune notifiant
        // et parcourant l'arbre. RGB linéaire (CanalInterpole).
        // Une image dont aucune couleur arrondie n'a changé
        // n'installe rien.
        var chrono = Stopwatch.StartNew();
        bool premiereImage = true;
        double creditMs = 0;
        var dernieres = new Color?[pinceauxAnimes.Count];
        transition.SurRendu = (_, _) =>
        {
            if (_transition?.Jeton != transition.Jeton) return;
            if (!transition.ParFilet) transition.DernierRendu = Compat.TickCount64;
            DiagnosticInterpolationFrames++;
            if (premiereImage)
            {
                // Ancrage à la première image : le travail
                // synchrone du clic (handlers, layout) ne doit
                // pas se convertir en saut de couleur. Crédit
                // plafonné à ~une image : un blocage plus long
                // allonge la transition au lieu de sauter.
                premiereImage = false;
                double attenteMs = chrono.Elapsed.TotalMilliseconds;
                DiagnosticInterpolationFirstFrameMs = attenteMs;
                creditMs = Math.Min(attenteMs, 20);
                chrono.Restart();
            }
            double progression = Math.Min(1,
                (creditMs + chrono.Elapsed.TotalMilliseconds) / dureeMs);
            if (progression >= 1)
            {
                // Pas d'image aux couleurs d'arrivée avant la
                // réinstallation exacte : une seule vague finale
                // (contrat d'identité ANIM-22 préservé).
                TerminerTransition(finaliser: true);
                return;
            }
            ResourceDictionary? candidat = null;
            for (int i = 0; i < pinceauxAnimes.Count; i++)
            {
                (string cle, Color depart, Color arrivee) = pinceauxAnimes[i];
                var couleur = Color.FromArgb(
                    CanalInterpole(depart.A, arrivee.A - depart.A, progression),
                    CanalInterpole(depart.R, arrivee.R - depart.R, progression),
                    CanalInterpole(depart.G, arrivee.G - depart.G, progression),
                    CanalInterpole(depart.B, arrivee.B - depart.B, progression));
                if (dernieres[i] == couleur) continue;
                dernieres[i] = couleur;
                candidat ??= ConstruireCandidatInterpolation(pinceauxFixes);
                var pinceau = new SolidColorBrush(couleur);
                pinceau.Freeze();
                candidat[cle] = pinceau;
            }
            if (candidat == null) return;
            // Clés animées inchangées à cette image : leur
            // couleur affichée doit rester dans le candidat,
            // sinon la clé disparaîtrait du dictionnaire.
            for (int i = 0; i < pinceauxAnimes.Count; i++)
            {
                string cle = pinceauxAnimes[i].Cle;
                if (candidat.Contains(cle)) continue;
                var pinceau = new SolidColorBrush(
                    dernieres[i] ?? pinceauxAnimes[i].Depart);
                pinceau.Freeze();
                candidat[cle] = pinceau;
            }
            InstallerDictionnaireTheme(app.Resources, theme, candidat);
            DiagnosticInterpolationInstallations++;
        };
        CompositionTarget.Rendering += transition.SurRendu;
        DemarrerFiletProgression(transition);
    }

    private static ResourceDictionary ConstruireCandidatInterpolation(
        List<(string Cle, Brush Pinceau)> pinceauxFixes)
    {
        var candidat = new ResourceDictionary();
        foreach ((string cle, Brush pinceau) in pinceauxFixes)
            candidat[cle] = pinceau;
        return candidat;
    }

    // Vague goutte d'eau : capture AVANT installation (ancien
    // affichage), nouveau thème installé dessous, capture en
    // adorner non cliquable révélée par masque ondulé croissant.
    // Retourne faux sans rien installer si la capture est
    // impossible : l'appelant replie (interpolation ou sec).
    private static bool EssayerDemarrerVague(Theme theme, Point? waveOrigin,
        double dureeMs)
    {
        try
        {
            Application app = Application.Current!;
            Window? fenetre = null;
            foreach (Window candidate in app.Windows)
            {
                if (candidate.IsActive && candidate.IsVisible)
                {
                    fenetre = candidate;
                    break;
                }
            }
            fenetre ??= app.MainWindow is { IsVisible: true } principale
                ? principale : null;
            if (fenetre == null)
            {
                foreach (Window candidate in app.Windows)
                {
                    if (candidate.IsVisible) { fenetre = candidate; break; }
                }
            }
            if (fenetre?.Content is not FrameworkElement racine
                || racine.ActualWidth < 10 || racine.ActualHeight < 10)
            {
                DiagnosticLastFallback = "aucune fenêtre visible capturable";
                return false;
            }
            AdornerLayer? couche = AdornerLayer.GetAdornerLayer(racine);
            if (couche == null)
            {
                DiagnosticLastFallback = "couche adorner absente";
                return false;
            }

            double largeur = racine.ActualWidth;
            double hauteur = racine.ActualHeight;
            // Capture plafonnée : 8,4 Mpx max, résolution réduite
            // au-delà (pendant ~500 ms de mouvement, le léger flou
            // passe ; la mémoire et le coût restent bornés).
            const double plafondPixels = 4194304;
            double echelle = VisualTreeHelper.GetDpi(racine).DpiScaleX;
            if (double.IsNaN(echelle) || echelle <= 0) echelle = 1;
            echelle = Math.Min(echelle,
                Math.Sqrt(plafondPixels / (largeur * hauteur)));
            int pixelsX = Math.Max(1, (int)Math.Round(largeur * echelle));
            int pixelsY = Math.Max(1, (int)Math.Round(hauteur * echelle));

            Dictionary<string, Color?> affichees = CouleursAffichees();
            var chrono = Stopwatch.StartNew();
            var bitmap = new RenderTargetBitmap(pixelsX, pixelsY,
                96 * echelle, 96 * echelle, PixelFormats.Pbgra32);
            bitmap.Render(racine);
            chrono.Stop();
            DiagnosticCaptureMs = chrono.Elapsed.TotalMilliseconds;
            DiagnosticCapturePixels = (long)pixelsX * pixelsY;
            try { bitmap.Freeze(); } catch (InvalidOperationException) { }

            Point origine;
            if (waveOrigin is Point point
                && !double.IsNaN(point.X) && !double.IsInfinity(point.X)
                && !double.IsNaN(point.Y) && !double.IsInfinity(point.Y))
            {
                origine = new Point(
                    Compat.Borner(point.X, -50, largeur + 50),
                    Compat.Borner(point.Y, -50, hauteur + 50));
            }
            else
            {
                // Center, ou ClickPoint sans point fourni : centre.
                origine = new Point(largeur / 2, hauteur / 2);
            }
            double amplitude = _themeWaveDistortion
                == global::CustomObjectWPF.Model.ThemeWaveDistortion.Strong
                ? 14 : 3;
            double rayonMax = 0;
            foreach (Point coin in new[]
                     {
                         new Point(0, 0), new Point(largeur, 0),
                         new Point(0, hauteur), new Point(largeur, hauteur),
                     })
            {
                double dx = coin.X - origine.X;
                double dy = coin.Y - origine.Y;
                rayonMax = Math.Max(rayonMax, Math.Sqrt(dx * dx + dy * dy));
            }
            rayonMax += amplitude * 2 + 60;

            Brush fondAncien = affichees[BackgroundKey] is Color fond
                ? PinceauHelper.Gele(fond) : Brushes.Transparent;
            Color accent = PinceauTheme(theme, AccentKey) is SolidColorBrush accentUni
                ? accentUni.Color : Colors.Gray;

            // État réel d'abord : nouveau thème installé dessous,
            // capture par-dessus. Toute interruption laisse donc
            // le nouveau thème, déjà correct.
            TerminerTransition(finaliser: false);
            InstallerRessources(theme);

            var adorner = new VagueAdorner(racine, bitmap, fondAncien,
                origine, amplitude, accent);
            var transition = new TransitionEnCours
            {
                Jeton = ++_jetonTransition,
                Theme = theme,
                Adorner = adorner,
                Couche = couche,
                Racine = racine,
            };
            _transition = transition;
            DiagnosticWaveOriginX = origine.X;
            DiagnosticWaveOriginY = origine.Y;
            DiagnosticWaveAmplitude = adorner.EcartMax;
            DiagnosticWaveRingCount = adorner.Anneaux;
            DiagnosticWaveRadius = 0;
            DiagnosticLastFallback = string.Empty;

            // Redimensionnement pendant la vague : la capture ne
            // correspond plus, on retire la couche et le nouveau
            // thème (déjà installé) s'affiche sec.
            transition.SurTaille = (_, _) =>
            {
                if (_transition?.Jeton == transition.Jeton)
                    TerminerTransition(finaliser: true);
            };
            racine.SizeChanged += transition.SurTaille;

            var depart = Stopwatch.StartNew();
            transition.SurRendu = (_, _) =>
            {
                if (_transition?.Jeton != transition.Jeton) return;
                if (!transition.ParFilet) transition.DernierRendu = Compat.TickCount64;
                double progression = Math.Min(1,
                    depart.Elapsed.TotalMilliseconds / dureeMs);
                // Mouvement légèrement fluidifié (Samuel, distorsion
                // « géniale » à fluidifier un peu) : départ moins
                // brutal, ondulation plus lente.
                double ease = 1 - Math.Pow(1 - progression, 2.2);
                adorner.Rayon = rayonMax * ease;
                adorner.Phase = depart.Elapsed.TotalMilliseconds * 0.007;
                DiagnosticWaveRadius = adorner.Rayon;
                adorner.InvalidateVisual();
                if (progression >= 1)
                    TerminerTransition(finaliser: true);
            };
            CompositionTarget.Rendering += transition.SurRendu;
            DemarrerFiletProgression(transition);
            couche.Add(adorner);
            return true;
        }
        catch (Exception ex)
        {
            // Capture impossible (contenu non capturable, mémoire) :
            // repli nommé, le changement de thème n'est jamais
            // empêché par l'effet.
            DiagnosticLastFallback = "capture: " + ex.GetType().Name;
            Trace.TraceWarning(
                "ThemeManager : vague abandonnée ({0}), repli interpolation/sec.",
                ex.GetType().Name);
            return false;
        }
    }

    // Filet de progression (CI 386 ANIM-22) : CompositionTarget
    // .Rendering peut ne jamais tirer (fenêtre occluse/minimisée,
    // hôte sans rendu) — l'interpolation restait en cours sans
    // aucune couleur intermédiaire, indéfiniment. Un minuteur
    // 50 ms partage le même gestionnaire (idempotent, basé sur
    // le chrono, couleurs inchangées non réinstallées) : le
    // rendu donne la fluidité vsync quand il tire, le filet
    // garantit progression et fin exacte sinon.
    private static void DemarrerFiletProgression(TransitionEnCours transition)
    {
        var minuteur = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(50),
        };
        transition.Minuteur = minuteur;
        transition.DernierRendu = Compat.TickCount64;
        minuteur.Tick += (_, _) =>
        {
            // CI 387 ANIM-31 : le filet ne doit pas doubler les
            // images quand le rendu tire (LayoutUpdated 66 >
            // images 57+5). Il n'agit que si aucun rendu réel
            // depuis 120 ms.
            if (Compat.TickCount64 - transition.DernierRendu < 120)
                return;
            transition.ParFilet = true;
            try { transition.SurRendu?.Invoke(null, EventArgs.Empty); }
            finally { transition.ParFilet = false; }
        };
        minuteur.Start();
    }

    private static void TerminerTransition(bool finaliser)
    {
        TransitionEnCours? transition = _transition;
        if (transition != null)
        {
            _transition = null;
            if (transition.SurRendu != null)
                CompositionTarget.Rendering -= transition.SurRendu;
            transition.Minuteur?.Stop();
            if (transition.Racine != null && transition.SurTaille != null)
                transition.Racine.SizeChanged -= transition.SurTaille;
            if (transition.Adorner != null && transition.Couche != null)
            {
                try { transition.Couche.Remove(transition.Adorner); }
                catch (InvalidOperationException) { }
            }
            // XAML-07 : la capture de l'ancien affichage est
            // lâchée explicitement dès la fin (pas seulement
            // dé-référencée avec l'adorner).
            transition.Adorner?.LibererCapture();
            // Pinceaux temporaires : le minuteur arrêté suffit,
            // la réinstallation finale les remplace en bloc.
        }
        // État final exact : pinceaux du thème courant réinstallés
        // en FORÇANT (CI 378 ANIM-22 : la dernière image posée
        // arrondissait déjà aux couleurs d'arrivée, l'équivalence
        // jugeait le dictionnaire temporaire identique et les
        // pinceaux exacts n'étaient jamais réinstallés).
        if (finaliser && Current != null && Application.Current != null)
            InstallerRessources(Current, forcer: true);
    }

    // Couche de la vague : image de l'ancien affichage, masque
    // circulaire ondulé qui révèle le nouveau thème dessous,
    // anneaux secondaires ondulés. Non cliquable : les clics
    // traversent vers l'application réelle. La distorsion est
    // géométrique (bord + anneaux), pas un shader : l'image
    // capturée n'est pas déformée pixel par pixel.
    private sealed class VagueAdorner : Adorner
    {
        private BitmapSource? _image;

        internal void LibererCapture() => _image = null;
        private readonly Brush _fondAncien;
        private readonly Color _accent;

        public VagueAdorner(UIElement element, BitmapSource image,
            Brush fondAncien, Point origine, double amplitude, Color accent)
            : base(element)
        {
            _image = image;
            _fondAncien = fondAncien;
            _accent = accent;
            Origine = origine;
            Amplitude = amplitude;
            IsHitTestVisible = false;
            // Intégration v0.2.1 : stylos des anneaux créés une
            // fois et gelés (équipe stress, ANIM-31) + masque
            // pair-impair 56 segments (équipe librairie) —
            // meilleur des deux mécanismes, même rendu.
            _stylosAnneaux = new Pen[Anneaux];
            for (int i = 0; i < Anneaux; i++)
            {
                byte alpha = (byte)Math.Max(30, 175 - i * 50);
                var pinceau = new SolidColorBrush(
                    Color.FromArgb(alpha, _accent.R, _accent.G, _accent.B));
                pinceau.Freeze();
                double epaisseur = i == 0 ? 2.5 + Amplitude * 0.12 : 1.8;
                _stylosAnneaux[i] = new Pen(pinceau, epaisseur);
                _stylosAnneaux[i].Freeze();
            }
        }

        public Point Origine { get; }
        public double Amplitude { get; }
        public double Rayon { get; set; }
        public double Phase { get; set; }
        public int Anneaux => 3;
        private readonly Pen[] _stylosAnneaux;
        // Écart radial maximal du bord ondulé (mesurable).
        public double EcartMax => Amplitude * 1.35;

        protected override void OnRender(DrawingContext dc)
        {
            Size taille = AdornedElement.RenderSize;
            if (taille.Width <= 0 || taille.Height <= 0) return;
            var rect = new Rect(0, 0, taille.Width, taille.Height);
            if (Rayon > 0)
            {
                // Masque pair-impair (rect + bord ondulé) : bien
                // moins cher que CombinedGeometry Exclude à chaque
                // image (fluidité ANIM-31, 8 images/600 ms en local).
                var masque = new StreamGeometry { FillRule = FillRule.EvenOdd };
                using (StreamGeometryContext contexte = masque.Open())
                {
                    contexte.BeginFigure(new Point(rect.Left, rect.Top), true, true);
                    contexte.LineTo(new Point(rect.Right, rect.Top), true, false);
                    contexte.LineTo(new Point(rect.Right, rect.Bottom), true, false);
                    contexte.LineTo(new Point(rect.Left, rect.Bottom), true, false);
                    FigureOndulee(contexte, Origine, Rayon, Amplitude, Phase);
                }
                masque.Freeze();
                dc.PushClip(masque);
                dc.DrawRectangle(_fondAncien, null, rect);
                if (_image != null) dc.DrawImage(_image, rect);
                dc.Pop();
            }
            else
            {
                dc.DrawRectangle(_fondAncien, null, rect);
                if (_image != null) dc.DrawImage(_image, rect);
            }
            for (int i = 0; i < Anneaux; i++)
            {
                double rayon = Rayon - i * 22;
                if (rayon <= 4) continue;
                dc.DrawGeometry(null, _stylosAnneaux[i],
                    GeometrieOndulee(Origine, rayon,
                        Amplitude * (1 - i * 0.25), Phase - i * 0.7));
            }
        }

        private static void FigureOndulee(StreamGeometryContext contexte,
            Point centre, double rayon, double amplitude, double phase)
        {
            const int segments = 56;
            for (int i = 0; i <= segments; i++)
            {
                double angle = i * 2 * Math.PI / segments;
                double r = rayon
                    + amplitude * Math.Sin(9 * angle + phase)
                    + amplitude * 0.35 * Math.Sin(17 * angle - phase * 1.3);
                var point = new Point(
                    centre.X + r * Math.Cos(angle),
                    centre.Y + r * Math.Sin(angle));
                if (i == 0) contexte.BeginFigure(point, true, true);
                else contexte.LineTo(point, true, false);
            }
        }

        private static Geometry GeometrieOndulee(Point centre, double rayon,
            double amplitude, double phase)
        {
            var geometrie = new StreamGeometry();
            using (StreamGeometryContext contexte = geometrie.Open())
                FigureOndulee(contexte, centre, rayon, amplitude, phase);
            geometrie.Freeze();
            return geometrie;
        }
    }
}

