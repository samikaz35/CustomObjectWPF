// CustomObjectWPF — ThemeManager

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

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
    /// <summary>Nom du thème (ex. : "Dark", "Green").</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Fond de fenêtre. Défaut : blanc.</summary>
    public Brush Background { get; set; } = Brushes.White;

    /// <summary>Fond des cartes / panneaux. Défaut : gris très clair #FFF2F2F2.</summary>
    public Brush Surface { get; set; } = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFF2F2F2"));

    /// <summary>Texte principal. Défaut : noir.</summary>
    public Brush Foreground { get; set; } = Brushes.Black;

    /// <summary>Texte secondaire (aide, détails). Défaut : gris #FF666666.</summary>
    public Brush ForegroundSecondary { get; set; } = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FF666666"));

    /// <summary>Couleur d'accent (sélection, survol, liens). Défaut : cyan sombre #FF007A99 (lisible sur blanc).</summary>
    public Brush Accent { get; set; } = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FF007A99"));

    /// <summary>Texte sur l'accent (ex. : texte blanc sur un bouton accent). Défaut : blanc.</summary>
    public Brush AccentForeground { get; set; } = Brushes.White;

    /// <summary>Bordures. Défaut : gris clair #FFCCCCCC.</summary>
    public Brush Border { get; set; } = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFCCCCCC"));

    /// <summary>Couleur d'erreur. Défaut : rouge #FFE53935.</summary>
    public Brush Error { get; set; } = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFE53935"));

    /// <summary>Couleur de succès. Défaut : vert #FF43A047.</summary>
    public Brush Success { get; set; } = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FF43A047"));

    /// <summary>Couleur d'avertissement. Défaut : orange #FFFB8C00.</summary>
    public Brush Warning { get; set; } = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString("#FFFB8C00"));

    /// <summary>
    /// Copie indépendante de ce thème (nouveau v56) : le Name et les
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
        return (Brush)pinceau.Clone();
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
/// Système de thèmes (nouveau v46) : on définit des thèmes nommés
/// (Theme) et on bascule de l'un à l'autre en une ligne, sans
/// ResourceDictionary. Les pinceaux du thème actif sont posés dans
/// Application.Current.Resources sous des clés fixes (ThemeBackground,
/// ThemeSurface, ThemeForeground, ThemeForegroundSecondary,
/// ThemeAccent, ThemeAccentForeground, ThemeBorder, ThemeError,
/// ThemeSuccess, ThemeWarning) : tout ce qui les utilise en
/// DynamicResource suit le changement. Ex. :
///   ThemeManager.ApplyTheme("Dark");
///   ThemeManager.ApplyTheme(new Theme { Name = "Green", Accent = ... });
///   ThemeManager.RegisterTheme("Green", monTheme);
///   ThemeManager.ApplyTheme("Green");
///   var t = ThemeManager.CloneTheme("Dark"); // copie indépendante à personnaliser (nouveau v56)
/// Quatre thèmes sont fournis : Clair, Sombre, Vert et Coucher de soleil. Les contrôles de la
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
/// aucun effet) + TraceWarning. Les lectures Themes /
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
    /// Thème par défaut (nouveau v58, W15) : Light. C'est la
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
    /// Thème vert fourni (v53) : pas juste l'accent — tout est teinté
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
    /// Thème « Coucher de soleil » fourni (v53) : un thème sombre et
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

    private static readonly Dictionary<string, Theme> _themes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Light"] = Light,
        ["Dark"] = Dark,
        ["Green"] = Green,
        ["Sunset"] = Sunset,
    };

    /// <summary>Thèmes enregistrés, par nom (Clair, Sombre, Vert et Coucher de soleil fournis).</summary>
    public static IReadOnlyDictionary<string, Theme> Themes => _themes;

    /// <summary>Thème actif (null tant qu'aucun thème n'a été appliqué).</summary>
    public static Theme? Current { get; private set; }

    /// <summary>Nom du thème actif (null si le thème appliqué n'est pas dans le registre).</summary>
    public static string? CurrentName { get; private set; }

    /// <summary>Déclenché après chaque changement de thème.</summary>
    public static event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

    /// <summary>
    /// Enregistre un thème sous un nom (remplace celui qui portait ce
    /// nom, s'il y en avait un). Le nom ne peut pas être vide.
    /// </summary>
    public static void RegisterTheme(string name, Theme theme)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => RegisterThemeCore(name, theme), "ThemeManager.RegisterTheme");

    private static void RegisterThemeCore(string name, Theme theme)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Le nom du thème ne peut pas être vide.", nameof(name));
        ArgumentNullException.ThrowIfNull(theme);
        // Remplacer le thème actif (v58, W15) : le nouveau thème
        // est appliqué tout de suite — sinon Current pointerait
        // sur l'ancienne instance, absente du registre, avec ses
        // ressources encore en place (état orphelin).
        bool remplaceActif = CurrentName != null
            && string.Equals(CurrentName, name, StringComparison.OrdinalIgnoreCase);
        _themes[name] = theme;
        if (remplaceActif) Apply(theme, name);
    }

    /// <summary>
    /// Retire un thème du registre. Faux si le nom n'existe pas ou si
    /// c'est un thème fourni (les 4 thèmes fournis ne se retirent pas).
    /// Retirer le thème ACTIF (v58, W15) : le thème par défaut
    /// (Light, voir DefaultTheme) est appliqué immédiatement —
    /// Current, CurrentName et les ressources suivent, et
    /// ThemeChanged est levé. Avant, le retrait réussissait mais
    /// Current et les ressources restaient sur le thème retiré
    /// jusqu'au prochain ApplyTheme (état orphelin). Si le même
    /// thème reste enregistré sous un autre nom, il reste actif
    /// et CurrentName prend ce nom (aucun événement : le thème
    /// n'a pas changé, seul son nom d'enregistrement a bougé).
    /// </summary>
    public static bool UnregisterTheme(string name)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => UnregisterThemeCore(name), false, "ThemeManager.UnregisterTheme");

    private static bool UnregisterThemeCore(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        if (!_themes.TryGetValue(name, out Theme? theme)) return false;
        if (ReferenceEquals(theme, Light) || ReferenceEquals(theme, Dark)
            || ReferenceEquals(theme, Green) || ReferenceEquals(theme, Sunset)) return false;
        // Audit profond 2026-12-05 : la protection par référence
        // seule était contournable — RegisterTheme("Light", autre)
        // remplace l'instance, puis UnregisterTheme("Light")
        // retirait la clé intégrée du registre. Les 4 noms
        // intégrés sont protégés par nom (insensible à la casse) :
        // la clé reste toujours présente (le thème enregistré
        // sous ce nom peut être remplacé, jamais retiré).
        if (string.Equals(name, "Light", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Dark", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Green", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Sunset", StringComparison.OrdinalIgnoreCase)) return false;
        bool etaitActif = ReferenceEquals(Current, theme)
            || string.Equals(CurrentName, name, StringComparison.OrdinalIgnoreCase);
        if (!_themes.Remove(name)) return false;
        if (etaitActif)
        {
            string? autreNom = null;
            if (Current != null)
            {
                foreach (KeyValuePair<string, Theme> paire in _themes)
                {
                    if (ReferenceEquals(paire.Value, Current)) { autreNom = paire.Key; break; }
                }
            }
            if (autreNom != null)
                CurrentName = autreNom;
            else
                Apply(DefaultTheme, "Light");
        }
        return true;
    }

    /// <summary>
    /// Retourne une copie indépendante du thème enregistré sous ce
    /// nom (voir Theme.Clone), ou null si le nom n'existe pas.
    /// Insensible à la casse, comme ApplyTheme. Sert à partir d'un
    /// thème fourni et à le personnaliser sans toucher à l'original
    /// (nouveau v56) :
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
    /// </summary>
    public static Theme? CloneTheme(string name)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => CloneThemeCore(name), null, "ThemeManager.CloneTheme");

    private static Theme? CloneThemeCore(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        return _themes.TryGetValue(name, out Theme? theme) ? theme.Clone() : null;
    }

    /// <summary>
    /// Applique le thème enregistré sous ce nom. Faux si le nom
    /// n'existe pas (rien ne change). Insensible à la casse.
    /// </summary>
    public static bool ApplyTheme(string name)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => ApplyThemeCore(name), false, "ThemeManager.ApplyTheme");

    private static bool ApplyThemeCore(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        if (!_themes.TryGetValue(name, out Theme? theme)) return false;
        Apply(theme, name);
        return true;
    }

    /// <summary>
    /// Applique un thème (enregistré ou non). CurrentName devient le
    /// nom sous lequel il est enregistré, ou son Name s'il ne l'est pas.
    /// </summary>
    public static void ApplyTheme(Theme theme)
        => RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => ApplyThemeCore(theme), "ThemeManager.ApplyTheme");

    private static void ApplyThemeCore(Theme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        string? name = null;
        foreach (KeyValuePair<string, Theme> paire in _themes)
        {
            if (ReferenceEquals(paire.Value, theme)) { name = paire.Key; break; }
        }
        Apply(theme, name ?? theme.Name);
    }

    // Pose le thème : Current / CurrentName, les 10 pinceaux dans les
    // ressources de l'appli (rien si pas d'Application, ex. en test),
    // puis l'événement. Les contrôles qui utilisent les clés en
    // DynamicResource suivent le changement tout seuls.
    private static void Apply(Theme theme, string? name)
    {
        Theme? ancien = Current;
        Current = theme;
        CurrentName = name;
        Application? app = Application.Current;
        if (app != null)
        {
            PoserPinceau(app.Resources, BackgroundKey, theme.Background);
            PoserPinceau(app.Resources, SurfaceKey, theme.Surface);
            PoserPinceau(app.Resources, ForegroundKey, theme.Foreground);
            PoserPinceau(app.Resources, ForegroundSecondaryKey, theme.ForegroundSecondary);
            PoserPinceau(app.Resources, AccentKey, theme.Accent);
            PoserPinceau(app.Resources, AccentForegroundKey, theme.AccentForeground);
            PoserPinceau(app.Resources, BorderKey, theme.Border);
            PoserPinceau(app.Resources, ErrorKey, theme.Error);
            PoserPinceau(app.Resources, SuccessKey, theme.Success);
            PoserPinceau(app.Resources, WarningKey, theme.Warning);
        }
        ThemeChanged?.Invoke(null, new ThemeChangedEventArgs(ancien, theme, name));
    }

    // v54 (V15) : pose un pinceau seulement s'il change vraiment.
    // Réécrire la même ressource invalide tous les {DynamicResource}
    // abonnés à la clé. Un SolidColorBrush de même couleur et même
    // opacité, sans transformation, rend exactement pareil : on garde
    // alors celui déjà en place. L'événement ThemeChanged part quand
    // même, comme avant.
    private static void PoserPinceau(ResourceDictionary ressources, string cle, Brush pinceau)
    {
        if (ressources.Contains(cle))
        {
            object? actuel = ressources[cle];
            if (ReferenceEquals(actuel, pinceau)) return;
            // Audit profond 2026-12-05 : l'égalité visuelle ne
            // garde le pinceau actuel que s'il est GELÉ (immuable,
            // donc interchangeable). Un pinceau actuel modifiable
            // gardé casserait l'identité « ressource == pinceau du
            // thème actif » : modifier ensuite le pinceau du
            // nouveau thème en place ne mettrait pas l'UI à jour,
            // et modifier l'ancien la changerait sans ApplyTheme.
            if (actuel is SolidColorBrush actuelUni && pinceau is SolidColorBrush nouveauUni
                && actuelUni.IsFrozen
                && actuelUni.Color == nouveauUni.Color
                && actuelUni.Opacity == nouveauUni.Opacity
                && SansTransformation(actuelUni.Transform) && SansTransformation(nouveauUni.Transform)
                && SansTransformation(actuelUni.RelativeTransform) && SansTransformation(nouveauUni.RelativeTransform))
                return;
        }
        ressources[cle] = pinceau;
    }

    private static bool SansTransformation(Transform? transformation) =>
        transformation == null || transformation.Value.IsIdentity;
}
