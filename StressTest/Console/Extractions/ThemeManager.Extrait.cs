// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ThemeManager.cs:167 le 2027-01-01 — adaptations : verbatim (arguments de l'événement, aucun type WPF).
// Extrait de ThemeManager.cs:198 le 2027-01-01 — adaptations : verbatim (arguments ThemeChanging, aucun type WPF).
// Extrait de ThemeManager.cs:520 le 2027-01-01 — adaptations : verbatim (verrou du registre).
// Extrait de ThemeManager.cs:522 le 2027-01-01 — adaptations : verbatim ; point-virgule final rajouté (l'extraction s'arrête à l'accolade fermante de l'initialiseur).
// Extrait de ThemeManager.cs:816 le 2027-01-01 — adaptations : RenvoiUI retiré : la console n'a pas de Dispatcher, la librairie exécute alors directement (branche Dispatcher null de RenvoiUI) ; ThemesCore (bloc texte) reproduit le lambda renvoyé mot pour mot (copie du registre sous verrou).
// Extrait de ThemeManager.cs:823 le 2027-01-01 — adaptations : verbatim.
// Extrait de ThemeManager.cs:826 le 2027-01-01 — adaptations : verbatim.
// Extrait de ThemeManager.cs:829 le 2027-01-01 — adaptations : verbatim.
// Extrait de ThemeManager.cs:832 le 2027-01-01 — adaptations : verbatim.
// Extrait de ThemeManager.cs:944 le 2027-01-01 — adaptations : verbatim sauf scellage pinceaux WPF retiré en console.
// Extrait de ThemeManager.cs:998 le 2027-01-01 — adaptations : verbatim.
// Extrait de ThemeManager.cs:1095 le 2027-01-01 — adaptations : verbatim.
// Extrait de ThemeManager.cs:1127 le 2027-01-01 — adaptations : verbatim sauf origine de vague WPF (Point) retirée en console.
// Extrait de ThemeManager.cs:1175 le 2027-01-01 — adaptations : verbatim sauf Point/scellage pinceaux WPF retirés en console.
// Extrait de ThemeManager.cs:1142 le 2027-01-01 — adaptations : verbatim (casse canonique du registre).
// Extrait de ThemeManager.cs:1230 le 2027-01-01 — adaptations : verbatim (verrou de sérialisation des Apply).
// Extrait de ThemeManager.cs:1231 le 2027-01-01 — adaptations : verbatim.
// Extrait de ThemeManager.cs:1240 le 2027-01-01 — adaptations : verbatim (bascule en cours THC-04).
// Extrait de ThemeManager.cs:1241 le 2027-01-01 — adaptations : verbatim sauf origine Point WPF retirée (file de réentrance).
// Extrait de ThemeManager.cs:1242 le 2027-01-01 — adaptations : verbatim (borne anti ping-pong).
// Extrait de ThemeManager.cs:1386 le 2027-01-01 — adaptations : verbatim (émission isolée par handler).
// Extrait de ThemeManager.cs:1364 le 2027-01-01 — adaptations : verbatim (émission isolée ThemeChanging).
// Extrait de ThemeManager.cs:1257 le 2027-01-01 — adaptations : branche sans Application de la librairie : l'appel d'installation du dictionnaire fusionné (WPF, InstallerRessources/PlanifierReessaiInstallation) est retiré, le reste (file de réentrance bornée, Current, CurrentName, émission isolée) est verbatim.
// Extrait de ThemeManager.cs:1803 le 2027-01-01 — adaptations : canal RGB linéaire v0.2.2 (demande Samuel : répartition équitable) ; verbatim sauf visibilité, aucun type WPF.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;

namespace StressConsole.Extractions;

public class Theme
{
    public string Name { get; set; } = string.Empty;
    public string Background { get; set; } = "White";
    public string Surface { get; set; } = "#FFF2F2F2";
    public string Foreground { get; set; } = "Black";
    public string ForegroundSecondary { get; set; } = "#FF666666";
    public string Accent { get; set; } = "#FF007A99";
    public string AccentForeground { get; set; } = "White";
    public string Border { get; set; } = "#FFCCCCCC";
    public string Error { get; set; } = "#FFE53935";
    public string Success { get; set; } = "#FF43A047";
    public string Warning { get; set; } = "#FFFB8C00";
    public Theme Clone() => new Theme
    {
        Name = Name, Background = Background, Surface = Surface,
        Foreground = Foreground, ForegroundSecondary = ForegroundSecondary,
        Accent = Accent, AccentForeground = AccentForeground,
        Border = Border, Error = Error, Success = Success, Warning = Warning,
    };
}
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

public static class ThemeManagerExtrait
{
    public static Theme Light { get; } = new Theme { Name = "Light" };
    public static Theme DefaultTheme => Light;
    public static Theme Dark { get; } = new Theme { Name = "Dark", Background = "#FF212121", Accent = "#FF00D1FF" };
    public static Theme Green { get; } = new Theme { Name = "Green", Background = "#FFE3F2E3", Accent = "#FF42A227" };
    public static Theme Sunset { get; } = new Theme { Name = "Sunset", Background = "#FF2E1B12", Accent = "#FFFF8C42" };
    public static Theme Ocean { get; } = new Theme { Name = "Ocean", Background = "#FF0B1D2A", Accent = "#FF2FA8C9" };
    public static Theme Violet { get; } = new Theme { Name = "Violet", Background = "#FF1D1430", Accent = "#FF9B6DFF" };
    public static Theme Sakura { get; } = new Theme { Name = "Sakura", Background = "#FFFFF2F5", Accent = "#FFC2184F" };
    public static Theme Crimson { get; } = new Theme { Name = "Crimson", Background = "#FF2A0E12", Accent = "#FFD81F3E" };
    public static Theme Neon { get; } = new Theme { Name = "Neon", Background = "#FF07090D", Accent = "#FF00E5B8" };
    public static void RegisterTheme(string name, Theme theme) => RegisterThemeCore(name, theme);
    public static bool UnregisterTheme(string name) => UnregisterThemeCore(name);
    public static Theme? CloneTheme(string name) => CloneThemeCore(name);
    public static bool ApplyTheme(string name) => ApplyThemeCore(name);
    public static void ApplyTheme(Theme theme) => ApplyThemeCore(theme);
    private static IReadOnlyDictionary<string, Theme> ThemesCore()
    {
        lock (_verrouThemes) return new Dictionary<string, Theme>(_themes, StringComparer.OrdinalIgnoreCase);
    }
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
    public static IReadOnlyDictionary<string, Theme> Themes
        => ThemesCore();
    public static Theme? Current { get; private set; }
    public static string? CurrentName { get; private set; }
    public static event EventHandler<ThemeChangedEventArgs>? ThemeChanged;
    public static event EventHandler<ThemeChangingEventArgs>? ThemeChanging;
    private static void RegisterThemeCore(string name, Theme theme)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Le nom du thème ne peut pas être vide.", nameof(name));
        Compat.ThrowIfNull(theme);
        // XAML-01/02 : copie assainie+scellée, jamais la
        // référence de l'appelant.
        Theme scelle = theme; // console : scellage pinceaux WPF hors extraction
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
    private static Theme? CloneThemeCore(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        Theme? theme;
        lock (_verrouThemes) { _themes.TryGetValue(name, out theme); }
        return theme?.Clone();
    }
    private static bool ApplyThemeCore(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        Theme? theme;
        lock (_verrouThemes) { _themes.TryGetValue(name, out theme); }
        if (theme == null) return false;
        // Faux aussi sur veto ThemeChanging (décision 7.3 :
        // même signal que « nom inconnu »).
        return Apply(theme, NomCanonique(name), vetoable: true);
    }
    private static void ApplyThemeCore(Theme theme)
    {
        Compat.ThrowIfNull(theme);
        // XAML-01/02 : copie assainie+scellée (identité si déjà
        // scellé : intégré/registre/Current gardent la leur).
        Theme scelle = theme; // console : Theme chaînes, scellage pinceaux WPF hors extraction
        string? name = null;
        lock (_verrouThemes)
        {
            foreach (KeyValuePair<string, Theme> paire in _themes)
            {
                if (ReferenceEquals(paire.Value, scelle)) { name = paire.Key; break; }
            }
        }
        Apply(scelle, name ?? scelle.Name, vetoable: true);
    }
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
    private static readonly object _verrouApply = new();
    private static bool _emissionEnCours;
    private static (Theme Theme, string? Nom)? _basculeEnCours;
    private static readonly Queue<(Theme Theme, string? Nom, bool Vetoable)> _fileReentrance = new();
    private const int BorneReentrance = 100;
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
    private static bool Apply(Theme theme, string? name, bool vetoable)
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
                _fileReentrance.Enqueue((theme, name, vetoable));
                return true;
            }
            _emissionEnCours = true;
        }
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? erreurHandler = null;
        bool resultatInitial = false;
        bool premier = true;
        try
        {
            (Theme Theme, string? Nom, bool Vetoable) courant = (theme, name, vetoable);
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
                        (Theme Theme, string? Nom, bool Vetoable) prochain = _fileReentrance.Dequeue();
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
    public static byte CanalInterpole(byte depart, int delta, double progression)
    {
        if (double.IsNaN(progression) || progression <= 0) return depart;
        if (progression >= 1) return (byte)(depart + delta);
        return (byte)Math.Round(depart + delta * progression);
    }
}
