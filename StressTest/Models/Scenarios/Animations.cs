using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios ANIM (v0.2.0 vague 1) — moteur d'animations partagé.
// Contrat prouvé : éteint = comportement actuel exact, interruption
// propre, désactivé pendant, thème pendant, 100 contrôles, délégué
// hostile contenu, reduced motion, niveaux d'intensité mesurables,
// signatures pilotes, exception par contrôle, valeurs hostiles.
// Chaque scénario restaure l'état global (EnableDefaults,
// IntensityLevel, ForceReducedMotion, thème) en finally : le
// moteur est statique, un scénario ne doit jamais contaminer le
// suivant. Les plafonds Lent > 3000 ms sont justifiés par les
// attentes d'animations réelles (durées posées par le scénario).
// =====================================================================

internal static class AnimAide
{
    public sealed class EtatGlobal : IDisposable
    {
        private readonly bool _defaults = AnimationManager.EnableDefaults;
        private readonly AnimationIntensityLevel _niveau = AnimationManager.IntensityLevel;
        private readonly bool? _reduit = AnimationManager.ForceReducedMotion;
        private readonly string? _theme = ThemeManager.CurrentName;
        private readonly ThemeTransitionMode _modeTransition = ThemeManager.TransitionMode;
        private readonly double _dureeTransition = ThemeManager.ThemeTransitionDuration;
        private readonly double _dureeVague = ThemeManager.ThemeWaveDuration;
        private readonly ThemeWaveOrigin _origineVague = ThemeManager.ThemeWaveOrigin;
        private readonly ThemeWaveDistortion _distorsionVague = ThemeManager.ThemeWaveDistortion;

        public EtatGlobal()
        {
            AnimationManager.EnableDefaults = false;
            AnimationManager.IntensityLevel = AnimationIntensityLevel.Normal;
            AnimationManager.ForceReducedMotion = false;
            // Transitions de thème (v0.2.0) : sec exact au départ,
            // aucun effet hérité du scénario précédent.
            ThemeManager.StopThemeTransition();
            ThemeManager.TransitionMode = ThemeTransitionMode.None;
            ThemeManager.ThemeTransitionDuration = 0;
            ThemeManager.ThemeWaveDuration = 500;
            ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.Center;
            ThemeManager.ThemeWaveDistortion = ThemeWaveDistortion.Subtle;
        }

        public void Dispose()
        {
            AnimationManager.EnableDefaults = false;
            AnimationManager.IntensityLevel = _niveau;
            AnimationManager.ForceReducedMotion = _reduit;
            AnimationManager.EnableDefaults = _defaults;
            ThemeManager.StopThemeTransition();
            ThemeManager.TransitionMode = ThemeTransitionMode.None;
            ThemeManager.ThemeTransitionDuration = 0;
            if (_theme != null && ThemeManager.CurrentName != _theme)
                ThemeManager.ApplyTheme(_theme);
            ThemeManager.TransitionMode = _modeTransition;
            ThemeManager.ThemeTransitionDuration = _dureeTransition;
            ThemeManager.ThemeWaveDuration = _dureeVague;
            ThemeManager.ThemeWaveOrigin = _origineVague;
            ThemeManager.ThemeWaveDistortion = _distorsionVague;
        }
    }

    public static double EchelleX(FrameworkElement e)
    {
        if (e.RenderTransform is TransformGroup g)
            return g.Children.OfType<ScaleTransform>().FirstOrDefault()?.ScaleX ?? 1;
        return 1;
    }

    public static int Adorners(FrameworkElement e)
    {
        AdornerLayer? couche = AdornerLayer.GetAdornerLayer(e);
        return couche?.GetAdorners(e)?.Length ?? 0;
    }

    // Partie de template par nom (recherche bornée, v0.2.2).
    public static FrameworkElement? Partie(FrameworkElement racine, string nom)
    {
        var pile = new Stack<DependencyObject>();
        pile.Push(racine);
        int budget = 600;
        while (pile.Count > 0 && budget-- > 0)
        {
            DependencyObject courant = pile.Pop();
            if (courant is FrameworkElement fe && fe.Name == nom
                && !ReferenceEquals(fe, racine))
                return fe;
            int enfants = VisualTreeHelper.GetChildrenCount(courant);
            for (int i = enfants - 1; i >= 0; i--)
                pile.Push(VisualTreeHelper.GetChild(courant, i));
        }
        return null;
    }

    public static List<Visual> DescendantsAdorners(FrameworkElement e)
    {
        var liste = new List<Visual>();
        Adorner[]? adorners = AdornerLayer.GetAdornerLayer(e)?.GetAdorners(e);
        if (adorners != null)
            foreach (Adorner a in adorners)
                AjouterDescendants(a, liste);
        return liste;
    }

    private static void AjouterDescendants(Visual racine, List<Visual> liste)
    {
        int n = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < n; i++)
        {
            var enfant = (Visual)VisualTreeHelper.GetChild(racine, i);
            liste.Add(enfant);
            AjouterDescendants(enfant, liste);
        }
    }

    // Rectangle de clip du premier adorner (Rect.Empty si aucun).
    // Centre d'une ellipse d'adorner positionnee par transform
    // (Canvas.GetLeft = NaN depuis le correctif layout CI 392).
    public static Point CentreEllipse(System.Windows.Shapes.Ellipse e)
    {
        double x = 0, y = 0;
        if (e.RenderTransform is TransformGroup g)
        {
            TranslateTransform? t = g.Children.OfType<TranslateTransform>().FirstOrDefault();
            if (t != null) { x = t.X; y = t.Y; }
        }
        double gauche = Canvas.GetLeft(e);
        double haut = Canvas.GetTop(e);
        if (!double.IsNaN(gauche)) x += gauche;
        if (!double.IsNaN(haut)) y += haut;
        return new Point(x + e.Width / 2, y + e.Height / 2);
    }

    public static Rect ClipAdorner(FrameworkElement e)
    {
        Adorner[]? adorners = AdornerLayer.GetAdornerLayer(e)?.GetAdorners(e);
        if (adorners == null || adorners.Length == 0) return Rect.Empty;
        return adorners[0].Clip is RectangleGeometry geo ? geo.Rect : Rect.Empty;
    }


    // ---- v0.2.4 : AnimatedText / AnimatedNumber / Magnetic /
    // CursorSpotlight. Helpers partages ANIM-49..54.
    public static Point Translation(FrameworkElement e)
    {
        if (e.RenderTransform is TransformGroup g)
        {
            TranslateTransform? t = g.Children.OfType<TranslateTransform>().FirstOrDefault();
            if (t != null) return new Point(t.X, t.Y);
        }
        if (e.RenderTransform is TranslateTransform direct)
            return new Point(direct.X, direct.Y);
        return new Point(0, 0);
    }

    // Nombre affiche par un TextBlock (AnimatedNumber) : parse
    // tolerant culture (espace milliers, virgule ou point).
    public static double? NombreAffiche(TextBlock t)
    {
        string texte = (t.Text ?? "")
            .Replace(" ", "").Replace("\u00A0", "").Replace("\u202F", "")
            .Replace(",", ".");
        return double.TryParse(texte,
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out double valeur) ? valeur : null;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointEcranV024 point);
    private struct PointEcranV024 { public int X; public int Y; }

    public static (int X, int Y) CurseurActuel()
    {
        GetCursorPos(out PointEcranV024 p);
        return (p.X, p.Y);
    }

    public static Point CurseurEcran()
    {
        GetCursorPos(out PointEcranV024 p);
        return new Point(p.X, p.Y);
    }

    // Curseur reel sur un point relatif de l'element (le moteur
    // lit Mouse.GetPosition : un evenement simule sans curseur
    // ne suffit pas, meme mecanisme qu'ANIM-42).
    public static void DeplacerCurseur(FrameworkElement e, double fractionX, double fractionY)
    {
        Point ecran = e.PointToScreen(
            new Point(e.ActualWidth * fractionX, e.ActualHeight * fractionY));
        SetCursorPos((int)Math.Round(ecran.X), (int)Math.Round(ecran.Y));
    }

    public static void RestaurerCurseur((int X, int Y) point)
        => SetCursorPos(point.X, point.Y);

    public static void Souris(FrameworkElement e, RoutedEvent evenement)
        => e.RaiseEvent(new System.Windows.Input.MouseEventArgs(
            System.Windows.Input.Mouse.PrimaryDevice, 0)
            { RoutedEvent = evenement });

    // Halo CursorSpotlight : couche de rendu interne
    // (CoucheSpotlight, fond + bordures) cherchee par nom de
    // type dans les descendants et adorners des hotes
    // candidats ; champs publics lus par reflexion (meme
    // principe que ThemeAide.Diagnostic).
    public sealed record HaloTrouve(
        FrameworkElement Hote, FrameworkElement Couche,
        Point Centre, double Rayon, Brush? Pinceau, int Traits);

    private static object? ChampHalo(object couche, string nom)
        => couche.GetType().GetField(nom)?.GetValue(couche);

    private static IEnumerable<FrameworkElement> DescendantsVisuels(
        DependencyObject racine)
    {
        var pile = new Stack<DependencyObject>();
        pile.Push(racine);
        int budget = 1200;
        while (pile.Count > 0 && budget-- > 0)
        {
            DependencyObject courant = pile.Pop();
            if (courant is FrameworkElement fe
                && !ReferenceEquals(fe, racine))
                yield return fe;
            int enfants;
            try { enfants = VisualTreeHelper.GetChildrenCount(courant); }
            catch { continue; }
            for (int i = enfants - 1; i >= 0; i--)
                pile.Push(VisualTreeHelper.GetChild(courant, i));
        }
    }

    private static HaloTrouve? ChercherCouche(
        bool modeBordures, FrameworkElement[] hotes)
    {
        foreach (FrameworkElement hote in hotes)
        {
            var candidats = new List<FrameworkElement>();
            candidats.AddRange(DescendantsVisuels(hote));
            Adorner[]? adorners =
                AdornerLayer.GetAdornerLayer(hote)?.GetAdorners(hote);
            if (adorners != null)
                foreach (Adorner adorner in adorners)
                    candidats.AddRange(DescendantsVisuels(adorner));
            foreach (FrameworkElement candidat in candidats)
            {
                if (candidat.GetType().Name != "CoucheSpotlight") continue;
                if (ChampHalo(candidat, "ModeBordures") is not bool mode
                    || mode != modeBordures) continue;
                Point centre = ChampHalo(candidat, "Centre") is Point p
                    ? p : new Point(double.NaN, double.NaN);
                double rayon = ChampHalo(candidat, "Rayon") is double r
                    ? r : double.NaN;
                Brush? pinceau = ChampHalo(candidat, "Pinceau") as Brush;
                int traits = ChampHalo(candidat, "Traits")
                    is System.Collections.ICollection liste
                    ? liste.Count : 0;
                return new HaloTrouve(
                    hote, candidat, centre, rayon, pinceau, traits);
            }
        }
        return null;
    }

    public static HaloTrouve? Halo(params FrameworkElement[] hotes)
        => ChercherCouche(modeBordures: false, hotes);

    // Nombre de bordures illuminees (couche bordures).
    public static int TraitsBordures(params FrameworkElement[] hotes)
    {
        HaloTrouve? bordures = ChercherCouche(modeBordures: true, hotes);
        return bordures != null && bordures.Couche.IsVisible
            ? bordures.Traits : 0;
    }

    // v0.2.5 : curseur a un decalage (px) de l'origine de
    // l'element, hors boite compris (approche Magnetic).
    public static void DeplacerCurseurDecale(
        FrameworkElement e, double x, double y)
    {
        Point ecran = e.PointToScreen(new Point(x, y));
        SetCursorPos((int)Math.Round(ecran.X), (int)Math.Round(ecran.Y));
    }

    // Traits bordures detailles (rect + coins) de la couche
    // bordures CursorSpotlight, par reflexion comme Halo :
    // prouve la forme (CornerRadius suivi) sans pixels.
    public static List<(Rect Rect, CornerRadius Coin)> TraitsDetails(
        params FrameworkElement[] hotes)
    {
        var details = new List<(Rect, CornerRadius)>();
        HaloTrouve? bordures = ChercherCouche(modeBordures: true, hotes);
        if (bordures == null || !bordures.Couche.IsVisible)
            return details;
        if (ChampHalo(bordures.Couche, "Traits")
            is System.Collections.IEnumerable traits)
            foreach (object trait in traits)
            {
                Type type = trait.GetType();
                if (type.GetField("Item1")?.GetValue(trait) is Rect rect
                    && type.GetField("Item2")?.GetValue(trait)
                        is CornerRadius coin)
                    details.Add((rect, coin));
            }
        return details;
    }

    // Premiere bordure d'adorner (halo/anneau) de l'element.
    public static Border? BordAdorner(FrameworkElement e)
        => DescendantsAdorners(e).OfType<Border>().FirstOrDefault();

    public static Color? CouleurUnie(Brush? pinceau)
        => pinceau is SolidColorBrush uni ? uni.Color : null;

    public static bool HaloVisible(params FrameworkElement[] hotes)
    {
        HaloTrouve? halo = Halo(hotes);
        return halo != null
            && halo.Couche.IsVisible
            && halo.Couche.Opacity > 0.01
            && halo.Rayon > 1;
    }

    // Texte de la surcouche de transition AnimatedText/
    // AnimatedNumber (adorner) : la valeur finale est deja
    // posee sur l'element, seule la surcouche transite.
    public static string? TexteSurcouche(FrameworkElement e)
    {
        foreach (Visual descendant in DescendantsAdorners(e))
            if (descendant is TextBlock bloc)
                return bloc.Text;
        return null;
    }

    // Plus grande translation (signe X conserve) parmi
    // l'element et ses descendants visuels : Magnetic deplace
    // les enfants sous une ancre fixe, pas l'element lui-meme.
    public static Point TranslationMax(FrameworkElement racine)
    {
        Point meilleur = Translation(racine);
        var pile = new Stack<DependencyObject>();
        pile.Push(racine);
        int budget = 600;
        while (pile.Count > 0 && budget-- > 0)
        {
            DependencyObject courant = pile.Pop();
            if (courant is FrameworkElement fe
                && !ReferenceEquals(fe, racine))
            {
                Point t = Translation(fe);
                if (Math.Abs(t.X) + Math.Abs(t.Y)
                    > Math.Abs(meilleur.X) + Math.Abs(meilleur.Y))
                    meilleur = t;
            }
            int enfants = VisualTreeHelper.GetChildrenCount(courant);
            for (int i = enfants - 1; i >= 0; i--)
                pile.Push(VisualTreeHelper.GetChild(courant, i));
        }
        return meilleur;
    }

    public static async Task<bool> AttendreCondition(ContexteScenario ctx,
        Func<bool> condition, int maxMs = 3000)
    {
        var chrono = Stopwatch.StartNew();
        while (chrono.ElapsedMilliseconds < maxMs)
        {
            if (condition()) return true;
            await ctx.AttendreAsync(25);
        }
        return condition();
    }
}

public sealed class Anim01EteintIdentique : ScenarioBase
{
    public override string Id => "ANIM-01";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Éteint (défaut) = comportement actuel exact, aucun transform touché";
    public override string Controle => "Button/CheckBox/ToggleSwitch/Expander/Card";
    public override string Description =>
        "EnableDefaults=false et aucune propriété posée : bascules et dépliage " +
        "fonctionnent comme avant, RenderTransform et Opacity intacts, " +
        "aucun adorner, IsAnimating faux partout.";
    public override long SeuilLentMs => 4000; // attentes de pompe du harnais

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "OK", Width = 160 };
        var coche = new CheckBoxCustom { Content = "Coche" };
        var bascule = new ToggleSwitchCustom { Content = "Bascule" };
        var expander = new ExpanderCustom { Header = "Détails", Content = "Contenu", Width = 240 };
        var carte = new CardCustom { Content = "Carte", Width = 240, Height = 90 };
        var panneau = new StackPanel();
        panneau.Children.Add(bouton); panneau.Children.Add(coche);
        panneau.Children.Add(bascule); panneau.Children.Add(expander);
        panneau.Children.Add(carte);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        Transform? avant = bouton.RenderTransform;
        coche.IsChecked = true;
        bascule.IsChecked = true;
        expander.IsExpanded = true;
        await ctx.AttendreAsync(350);
        ctx.Verifier(coche.IsChecked == true && bascule.IsChecked == true && expander.IsExpanded,
            "ANIM-01 : états fonctionnels cassés animations éteintes");
        foreach (FrameworkElement e in new FrameworkElement[] { bouton, coche, bascule, expander, carte })
        {
            ctx.Verifier(!AnimationManager.IsAnimating(e), $"ANIM-01 : {e.GetType().Name} animé alors que tout est éteint");
            ctx.Verifier(AnimAide.Adorners(e) == 0, $"ANIM-01 : adorner posé sur {e.GetType().Name} éteint");
            ctx.Verifier(Math.Abs(e.Opacity - 1) < 0.001, $"ANIM-01 : opacité modifiée sur {e.GetType().Name}");
        }
        ctx.Verifier(ReferenceEquals(avant, bouton.RenderTransform),
            "ANIM-01 : RenderTransform du bouton remplacé animations éteintes");
        ctx.Journal("ANIM-01 : éteint = identique (transform/opacité/adorner intacts)");
    }
}

public sealed class Anim02Catalogue : ScenarioBase
{
    public override string Id => "ANIM-02";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Catalogue complet jouable partout, noms invalides sans effet";
    public override string Controle => "AnimationManager";
    public override string Description =>
        "Les 38 noms du catalogue (21 génériques, Magnetic v0.2.4, + 17 signatures) jouent sur un " +
        "ButtonCustom et se terminent ; inconnu/None/vide retournent false.";
    public override long SeuilLentMs => 6000; // 23 animations réelles enchaînées

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Catalogue", Width = 200, Height = 44 };
        Animations.SetAnimationDuration(bouton, 50);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        ctx.Verifier(AnimationManager.Catalogue.Count == 38,
            $"ANIM-02 : catalogue {AnimationManager.Catalogue.Count} noms, 38 attendus (Magnetic v0.2.4)");
        foreach (string nom in AnimationManager.Catalogue)
        {
            bool joue = AnimationManager.Play(bouton, nom);
            ctx.Verifier(joue, $"ANIM-02 : Play({nom}) a retourné false");
            // Journal local 2026-12-18 : 36 x attente fixe
            // 140 ms = 5 040 ms structurels -> Lent 7 604/6 000
            // alors que la durée posée est 50 ms. Fin réelle
            // sondée et assertée : plus fort, plus court.
            for (int sondage = 0;
                 sondage < 50 && AnimationManager.IsAnimating(bouton);
                 sondage++)
                await ctx.AttendreAsync(10);
            ctx.Verifier(!AnimationManager.IsAnimating(bouton),
                $"ANIM-02 : Play({nom}) toujours en cours après 500 ms (durée posée 50 ms)");
            AnimationManager.Stop(bouton);
        }
        ctx.Verifier(!AnimationManager.Play(bouton, "Inexistante"), "ANIM-02 : nom inconnu joué");
        ctx.Verifier(!AnimationManager.Play(bouton, "None"), "ANIM-02 : None joué");
        ctx.Verifier(!AnimationManager.Play(bouton, ""), "ANIM-02 : nom vide joué");
        ctx.Verifier(!AnimationManager.Play(bouton, null), "ANIM-02 : nom null joué");
        ctx.Verifier(Math.Abs(bouton.Opacity - 1) < 0.001, "ANIM-02 : opacité non restaurée");
        ctx.Journal("ANIM-02 : 38/38 noms joués et terminés, invalides refusés");
    }
}

public sealed class Anim03Interruption : ScenarioBase
{
    public override string Id => "ANIM-03";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Interruption plein vol depuis la position actuelle";
    public override string Controle => "AnimationManager";
    public override string Description =>
        "Pulse long interrompu par Shake puis Stop : pas de saut d'exception, " +
        "transform d'origine et opacité de base restaurés.";
    public override long SeuilLentMs => 4000; // attentes d'animation réelle

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Interruption", Width = 200 };
        Animations.SetAnimationDuration(bouton, 2000);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        Transform? avant = bouton.RenderTransform;
        ctx.Verifier(AnimationManager.Play(bouton, "Pulse"), "ANIM-03 : Pulse refusé");
        bool bouge = await AnimAide.AttendreCondition(ctx,
            () => Math.Abs(AnimAide.EchelleX(bouton) - 1) > 0.005, 1500);
        ctx.Verifier(bouge, "ANIM-03 : Pulse ne bouge pas (échelle restée à 1)");
        ctx.Verifier(AnimationManager.Play(bouton, "Shake"), "ANIM-03 : Shake d'interruption refusé");
        await ctx.AttendreAsync(200);
        AnimationManager.Stop(bouton);
        await ctx.PomperAsync();
        ctx.Verifier(!AnimationManager.IsAnimating(bouton), "ANIM-03 : encore animé après Stop");
        ctx.Verifier(ReferenceEquals(avant, bouton.RenderTransform),
            "ANIM-03 : transform d'origine non restauré après Stop");
        ctx.Verifier(Math.Abs(bouton.Opacity - 1) < 0.001, "ANIM-03 : opacité non restaurée");
        ctx.Journal("ANIM-03 : interruption + Stop propres");
    }
}

public sealed class Anim04Desactive : ScenarioBase
{
    public override string Id => "ANIM-04";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Pas d'animation sur désactivé, désactivation en plein vol arrête tout";
    public override string Controle => "AnimationManager";
    public override string Description =>
        "Play sur contrôle désactivé = false ; désactiver pendant une " +
        "animation longue la termine et restaure l'état de base.";
    public override long SeuilLentMs => 4000; // attentes d'animation réelle

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Désactivé", Width = 200, IsEnabled = false };
        Animations.SetAnimationDuration(bouton, 2000);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        ctx.Verifier(!AnimationManager.Play(bouton, "Pulse"), "ANIM-04 : animation sur désactivé");
        bouton.IsEnabled = true;
        await ctx.PomperAsync();
        ctx.Verifier(AnimationManager.Play(bouton, "Pulse"), "ANIM-04 : Pulse refusé une fois activé");
        await ctx.AttendreAsync(200);
        ctx.Verifier(AnimationManager.IsAnimating(bouton), "ANIM-04 : pas d'animation en cours avant désactivation");
        bouton.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.Verifier(!AnimationManager.IsAnimating(bouton), "ANIM-04 : animation survit à la désactivation");
        ctx.Verifier(AnimAide.Adorners(bouton) == 0, "ANIM-04 : adorner survivant");
        ctx.Journal("ANIM-04 : désactivé respecté avant et pendant");
    }
}

public sealed class Anim05ThemePendant : ScenarioBase
{
    public override string Id => "ANIM-05";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Changement de thème pendant l'animation";
    public override string Controle => "AnimationManager + ThemeManager";
    public override string Description =>
        "Ripple + Pulse longs, bascule Dark puis retour pendant le vol : " +
        "aucun crash, animation terminable, état restauré.";
    public override long SeuilLentMs => 5000; // bascules de thème + attentes

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        string? themeAvant = ThemeManager.CurrentName;
        var bouton = new ButtonCustom { Content = "Thème", Width = 200, Height = 44 };
        Animations.SetAnimationDuration(bouton, 1500);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        ctx.Verifier(AnimationManager.Play(bouton, "Ripple", new Point(20, 20)), "ANIM-05 : Ripple refusé");
        ctx.Verifier(AnimationManager.Play(bouton, "Pulse"), "ANIM-05 : Pulse refusé");
        await ctx.AttendreAsync(150);
        ThemeManager.ApplyTheme("Dark");
        await ctx.AttendreAsync(200);
        if (themeAvant != null) ThemeManager.ApplyTheme(themeAvant);
        await ctx.AttendreAsync(200);
        AnimationManager.Stop(bouton);
        await ctx.PomperAsync();
        ctx.Verifier(!AnimationManager.IsAnimating(bouton), "ANIM-05 : animation non terminée après thème + Stop");
        ctx.Verifier(AnimAide.Adorners(bouton) == 0, "ANIM-05 : adorner survivant après thème");
        ctx.Journal($"ANIM-05 : thème basculé pendant, retour {themeAvant}");
    }
}

public sealed class Anim06CentControles : ScenarioBase
{
    public override string Id => "ANIM-06";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "100 contrôles animés : fluidité mesurée, aucun layout thrash";
    public override string Controle => "ButtonCustom x100";
    public override string Description =>
        "100 boutons en Pulse simultané : démarrage borné, images de rendu " +
        "comptées pendant 600 ms, LayoutUpdated de la zone quasi nul " +
        "(transform/opacité seulement).";
    public override long SeuilLentMs => 8000; // 100 contrôles + fenêtre de mesure 600 ms

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var panneau = new WrapPanel { Width = 900 };
        var boutons = new List<ButtonCustom>();
        for (int i = 0; i < 100; i++)
        {
            var b = new ButtonCustom { Content = $"B{i}", Width = 84, Height = 34 };
            Animations.SetAnimationDuration(b, 900);
            boutons.Add(b);
            panneau.Children.Add(b);
        }
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        long layouts = 0;
        EventHandler surLayout = (_, _) => layouts++;
        ctx.Zone.LayoutUpdated += surLayout;
        long images = 0;
        EventHandler surRendu = (_, _) => images++;
        var chrono = Stopwatch.StartNew();
        foreach (ButtonCustom b in boutons)
            AnimationManager.Play(b, "Pulse");
        long demarrage = chrono.ElapsedMilliseconds;
        CompositionTarget.Rendering += surRendu;
        await ctx.AttendreAsync(600);
        CompositionTarget.Rendering -= surRendu;
        ctx.Zone.LayoutUpdated -= surLayout;
        int enCours = boutons.Count(AnimationManager.IsAnimating);
        ctx.Journal($"ANIM-06 : démarrage 100 Pulse = {demarrage} ms, images/600 ms = {images}, " +
                    $"LayoutUpdated zone = {layouts}, en cours = {enCours}/100");
        ctx.Verifier(demarrage < 2000, $"ANIM-06 : démarrage 100 animations {demarrage} ms >= 2000");
        ctx.Verifier(enCours >= 90, $"ANIM-06 : seulement {enCours}/100 animations en cours");
        ctx.Verifier(layouts <= 3, $"ANIM-06 : layout thrash ({layouts} LayoutUpdated pendant Pulse)");
        foreach (ButtonCustom b in boutons) AnimationManager.Stop(b);
        await ctx.PomperAsync();
        ctx.Verifier(boutons.All(b => !AnimationManager.IsAnimating(b)), "ANIM-06 : animations survivantes après Stop x100");
    }
}

public sealed class Anim07DelegueHostile : ScenarioBase
{
    public override string Id => "ANIM-07";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Animation personnalisée hostile contenue, registre niveau 2";
    public override string Controle => "AnimationRegistry";
    public override string Description =>
        "Délégué enregistré qui lève, délégué libre qui retire l'élément de " +
        "l'arbre puis lève : rien ne se propage à l'hôte ; un délégué sain " +
        "enregistré se joue par son nom.";
    public override long SeuilLentMs => 4000; // pompes du harnais

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Hostile", Width = 200 };
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        try
        {
            AnimationRegistry.Register("AnimHostileTest",
                (_, _) => throw new InvalidOperationException("hostile"));
            ctx.Verifier(!AnimationManager.Play(bouton, "AnimHostileTest"),
                "ANIM-07 : délégué hostile rapporté comme joué");
            int appels = 0;
            AnimationRegistry.Register("AnimSaineTest", (_, _) => appels++);
            ctx.Verifier(AnimationManager.Play(bouton, "AnimSaineTest") && appels == 1,
                "ANIM-07 : délégué sain du registre non joué par son nom");
            bool libre = AnimationManager.PlayCustom(bouton, (e, _) =>
            {
                ctx.Zone.Children.Remove(e);
                throw new InvalidOperationException("hostile libre");
            });
            ctx.Verifier(!libre, "ANIM-07 : délégué libre hostile rapporté comme joué");
            ctx.Zone.Children.Add(bouton);
            await ctx.PomperAsync();
            int clics = 0;
            bouton.Click += (_, _) => clics++;
            bouton.RaiseEvent(new RoutedEventArgs(Controls.Primitives.ButtonBase.ClickEvent));
            ctx.Verifier(clics == 1, "ANIM-07 : bouton cassé après délégués hostiles");
        }
        finally
        {
            AnimationRegistry.Unregister("AnimHostileTest");
            AnimationRegistry.Unregister("AnimSaineTest");
        }
        ctx.Journal("ANIM-07 : hostiles contenus, registre sain joué, bouton fonctionnel");
    }
}

public sealed class Anim08ReducedMotion : ScenarioBase
{
    public override string Id => "ANIM-08";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Reduced motion : rien ne bouge, tout fonctionne";
    public override string Controle => "AnimationManager";
    public override string Description =>
        "ForceReducedMotion=true (même porte que le réglage Windows) : Play " +
        "refusé, signature CheckBox muette, état fonctionnel intact.";
    public override long SeuilLentMs => 4000; // attentes de pompe

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        AnimationManager.ForceReducedMotion = true;
        AnimationManager.EnableDefaults = true;
        var coche = new CheckBoxCustom { Content = "Réduit" };
        Animations.SetAnimationDuration(coche, 1000);
        ctx.Zone.Children.Add(coche);
        await ctx.PomperAsync();
        ctx.Verifier(AnimationManager.IsReducedMotion, "ANIM-08 : IsReducedMotion faux sous ForceReducedMotion");
        ctx.Verifier(!AnimationManager.Play(coche, "Pop"), "ANIM-08 : Play joué en reduced motion");
        coche.IsChecked = true;
        await ctx.AttendreAsync(250);
        ctx.Verifier(coche.IsChecked == true, "ANIM-08 : état fonctionnel cassé en reduced motion");
        ctx.Verifier(!AnimationManager.IsAnimating(coche), "ANIM-08 : signature jouée en reduced motion");
        ctx.Verifier(AnimAide.Adorners(coche) == 0, "ANIM-08 : adorner en reduced motion");
        ctx.Journal("ANIM-08 : reduced motion respecté, fonction intacte");
    }
}

public sealed class Anim09NiveauxIntensite : ScenarioBase
{
    public override string Id => "ANIM-09";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Niveaux Subtil/Normal/Marquant : amplitude mesurablement croissante";
    public override string Controle => "AnimationManager.IntensityLevel";
    public override string Description =>
        "Même Pop, même durée posée, pic d'échelle échantillonné aux trois " +
        "niveaux : Subtil < Normal < Marquant.";
    public override long SeuilLentMs => 9000; // 3 animations échantillonnées en réel

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Niveaux", Width = 200 };
        Animations.SetAnimationDuration(bouton, 500);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        var pics = new Dictionary<AnimationIntensityLevel, double>();
        foreach (AnimationIntensityLevel niveau in new[]
                 { AnimationIntensityLevel.Subtil, AnimationIntensityLevel.Normal, AnimationIntensityLevel.Marquant })
        {
            AnimationManager.IntensityLevel = niveau;
            AnimationManager.Stop(bouton);
            await ctx.PomperAsync();
            ctx.Verifier(AnimationManager.Play(bouton, "Pop"), $"ANIM-09 : Pop refusé au niveau {niveau}");
            double pic = 1;
            var chrono = Stopwatch.StartNew();
            while (chrono.ElapsedMilliseconds < 1600 && AnimationManager.IsAnimating(bouton))
            {
                pic = Math.Max(pic, AnimAide.EchelleX(bouton));
                await ctx.AttendreAsync(20);
            }
            pics[niveau] = pic;
            ctx.Journal($"ANIM-09 : pic {niveau} = {pic:F4}");
        }
        ctx.Verifier(pics[AnimationIntensityLevel.Subtil] > 1.005, "ANIM-09 : Subtil sans mouvement mesurable");
        ctx.Verifier(pics[AnimationIntensityLevel.Normal] > pics[AnimationIntensityLevel.Subtil] + 0.01,
            "ANIM-09 : Normal pas mesurablement au-dessus de Subtil");
        ctx.Verifier(pics[AnimationIntensityLevel.Marquant] > pics[AnimationIntensityLevel.Normal] + 0.01,
            "ANIM-09 : Marquant pas mesurablement au-dessus de Normal");
    }
}

public sealed class Anim10SignaturesPilotes : ScenarioBase
{
    public override string Id => "ANIM-10";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Signatures pilotes : Ripple, crochet, goutte, dépliage, tilt+reflet";
    public override string Controle => "Button/CheckBox/ToggleSwitch/Expander/Card";
    public override string Description =>
        "Marquage volontaire (AnimationEnabled=true) + EnableDefaults : " +
        "chaque pilote joue sa signature (adorner onde, " +
        "tracé crochet, pastille étirée, contenu déplié élastique, reflet carte).";
    public override long SeuilLentMs => 9000; // 5 signatures observées en réel

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        AnimationManager.EnableDefaults = true;
        var bouton = new ButtonCustom { Content = "Onde", Width = 200, Height = 44 };
        var coche = new CheckBoxCustom { Content = "Crochet" };
        var bascule = new ToggleSwitchCustom { Content = "Goutte" };
        var expander = new ExpanderCustom { Header = "Élastique", Content = "Contenu déplié", Width = 260 };
        var carte = new CardCustom { Content = "Tilt", Width = 260, Height = 100 };
        foreach (FrameworkElement e in new FrameworkElement[] { bouton, coche, bascule, expander, carte })
        {
            // Contrat corrigé 2026-12-18 : signature seulement sur
            // marquage volontaire, jamais par défaut.
            Animations.SetAnimationEnabled(e, true);
            Animations.SetAnimationDuration(e, 900);
        }
        var panneau = new StackPanel();
        panneau.Children.Add(bouton); panneau.Children.Add(coche);
        panneau.Children.Add(bascule); panneau.Children.Add(expander);
        panneau.Children.Add(carte);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        ctx.Verifier(AnimationManager.Play(bouton, "Ripple", new Point(30, 20)), "ANIM-10 : Ripple bouton refusé");
        ctx.Verifier(AnimAide.Adorners(bouton) > 0, "ANIM-10 : onde Ripple sans adorner");

        coche.IsChecked = true;
        bool crochet = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(coche) > 0 || AnimationManager.IsAnimating(coche), 1200);
        ctx.Verifier(crochet, "ANIM-10 : crochet CheckBox non dessiné (ni adorner ni animation)");

        bascule.IsChecked = true;
        bool goutte = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(bascule), 1200);
        ctx.Verifier(goutte, "ANIM-10 : goutte ToggleSwitch non jouée");

        expander.IsExpanded = true;
        bool depliage = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(expander), 1200);
        ctx.Verifier(depliage, "ANIM-10 : dépliage élastique Expander non joué");
        ctx.Verifier(expander.IsExpanded, "ANIM-10 : Expander non déplié fonctionnellement");

        ctx.Verifier(AnimationManager.Play(carte, "TiltShine"), "ANIM-10 : TiltShine carte refusé");
        ctx.Verifier(AnimAide.Adorners(carte) > 0, "ANIM-10 : reflet carte sans adorner");
        await ctx.AttendreAsync(400);
        foreach (FrameworkElement e in new FrameworkElement[] { bouton, coche, bascule, expander, carte })
            AnimationManager.Stop(e);
        ctx.Journal("ANIM-10 : 5 signatures pilotes observées");
    }
}

public sealed class Anim11ExceptionControle : ScenarioBase
{
    public override string Id => "ANIM-11";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Exception par contrôle gagne sur le global (None / AnimationEnabled)";
    public override string Controle => "Animations (attachées)";
    public override string Description =>
        "EnableDefaults=true mais StateChanged=None : muet. AnimationEnabled=" +
        "false : Play refusé. AnimationEnabled=true sans global : signature jouée.";
    public override long SeuilLentMs => 6000; // attentes d'animation réelle

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        AnimationManager.EnableDefaults = true;
        var muette = new CheckBoxCustom { Content = "None" };
        Animations.SetStateChangedAnimation(muette, "None");
        // Entrance=None aussi : sinon le FadeUp d'entrée (défaut
        // EnableDefaults, durée 900 posée) est encore en vol au
        // moment de la bascule et IsAnimating le voit — CI 369
        // ANIM-11 Anomalie, mécanisme nommé : ce n'était pas le
        // StateChanged qui jouait, c'était l'entrée. On isole le
        // moment jugé, assertion inchangée.
        Animations.SetEntranceAnimation(muette, "None");
        Animations.SetAnimationDuration(muette, 900);
        var bloquee = new ButtonCustom { Content = "Bloqué", Width = 180 };
        Animations.SetAnimationEnabled(bloquee, false);
        var panneau = new StackPanel();
        panneau.Children.Add(muette); panneau.Children.Add(bloquee);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        muette.IsChecked = true;
        await ctx.AttendreAsync(250);
        ctx.Verifier(!AnimationManager.IsAnimating(muette) && AnimAide.Adorners(muette) == 0,
            "ANIM-11 : StateChanged=None n'a pas gagné sur EnableDefaults");
        ctx.Verifier(!AnimationManager.Play(bloquee, "Pulse"),
            "ANIM-11 : AnimationEnabled=false n'a pas gagné sur Play");

        AnimationManager.EnableDefaults = false;
        var forcee = new CheckBoxCustom { Content = "Forcée" };
        Animations.SetAnimationEnabled(forcee, true);
        Animations.SetEntranceAnimation(forcee, "None"); // isoler la signature du FadeUp d'entrée
        Animations.SetAnimationDuration(forcee, 900);
        panneau.Children.Add(forcee);
        await ctx.PomperAsync();
        forcee.IsChecked = true;
        bool joue = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(forcee) || AnimAide.Adorners(forcee) > 0, 1200);
        ctx.Verifier(joue, "ANIM-11 : AnimationEnabled=true sans global n'a rien joué");
        AnimationManager.Stop(forcee);
        ctx.Journal("ANIM-11 : None/false gagnent, true force la signature");
    }
}

public sealed class Anim12ValeursHostiles : ScenarioBase
{
    public override string Id => "ANIM-12";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Valeurs hostiles bornées, contrôle fonctionnel après";
    public override string Controle => "Animations (attachées)";
    public override string Description =>
        "Durée/intensité NaN, négatives, 1e308, easing inconnu, nom de 500 " +
        "caractères : bornés ou refusés sans exception, clic intact après.";
    public override long SeuilLentMs => 6000; // animations bornées observées

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Hostile", Width = 200 };
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        foreach (double duree in new[] { double.NaN, -500, 0, 1e308, double.PositiveInfinity })
        {
            Animations.SetAnimationDuration(bouton, duree);
            Animations.SetAnimationIntensity(bouton, duree);
            Animations.SetAnimationEasing(bouton, "CourbeInexistante");
            bool joue = AnimationManager.Play(bouton, "Pop");
            ctx.Journal($"ANIM-12 : durée/intensité {duree} -> joué={joue}");
            await ctx.AttendreAsync(60);
            AnimationManager.Stop(bouton);
        }
        ctx.Verifier(!AnimationManager.Play(bouton, new string('X', 500)),
            "ANIM-12 : nom de 500 caractères joué");
        Animations.SetAnimationDuration(bouton, 150);
        Animations.SetAnimationIntensity(bouton, 1);
        int clics = 0;
        bouton.Click += (_, _) => clics++;
        bouton.RaiseEvent(new RoutedEventArgs(Controls.Primitives.ButtonBase.ClickEvent));
        ctx.Verifier(clics == 1, "ANIM-12 : bouton cassé après valeurs hostiles");
        ctx.Verifier(Math.Abs(bouton.Opacity - 1) < 0.001, "ANIM-12 : opacité non restaurée");
        ctx.Journal("ANIM-12 : valeurs hostiles bornées, fonction intacte");
    }
}


// =====================================================================
// Vague 2 (v0.2.0) — généralisation : signatures des autres
// contrôles, éteint identique famille complète, exception/réduit,
// interruption/désactivé/fluidité. Même contrat que la vague 1.
// =====================================================================

public sealed class Anim13RadioRating : ScenarioBase
{
    public override string Id => "ANIM-13";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Signatures RadioRing et StarCascade";
    public override string Controle => "RadioButton/Rating";
    public override string Description =>
        "EnableDefaults=true : cocher le radio dessine l'anneau qui s'éloigne " +
        "(adorner), changer la note lance la cascade d'étoiles + éclat.";
    public override long SeuilLentMs => 8000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        AnimationManager.EnableDefaults = true;
        var radio = new RadioButtonCustom { Content = "Choix A" };
        Animations.SetEntranceAnimation(radio, "None");
        Animations.SetAnimationDuration(radio, 900);
        var note = new RatingCustom { Maximum = 5, Value = 1, Width = 220 };
        Animations.SetEntranceAnimation(note, "None");
        Animations.SetAnimationDuration(note, 900);
        var panneau = new StackPanel();
        panneau.Children.Add(radio); panneau.Children.Add(note);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        radio.IsChecked = true;
        bool anneau = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(radio) > 0 || AnimationManager.IsAnimating(radio), 1500);
        ctx.Verifier(anneau && radio.IsChecked == true,
            "ANIM-13 : RadioRing non observé (ni adorner ni animation) ou état cassé");
        note.Value = 4;
        bool cascade = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(note) || AnimAide.Adorners(note) > 0, 1500);
        ctx.Verifier(cascade && Math.Abs(note.Value - 4) < 0.001,
            "ANIM-13 : StarCascade non observée ou valeur cassée");
        await ctx.AttendreAsync(300);
        AnimationManager.Stop(radio); AnimationManager.Stop(note);
        ctx.Journal("ANIM-13 : anneau radio + cascade étoiles observés");
    }
}

public sealed class Anim14ToastOnglets : ScenarioBase
{
    public override string Id => "ANIM-14";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Signatures ToastBounce et TabSlide (sens du changement)";
    public override string Controle => "Toast/TabControl";
    public override string Description =>
        "Toast marqué volontairement : ouvrir joue l'entrée rebond sans toucher " +
        "ZIndex ; changer d'onglet glisse le contenu, aller puis retour.";
    public override long SeuilLentMs => 9000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        AnimationManager.EnableDefaults = true;
        var toast = new ToastCustom { Title = "Info", Message = "Rebond", Duration = 0, Width = 300 };
        Animations.SetAnimationEnabled(toast, true); // marquage volontaire
        Animations.SetAnimationDuration(toast, 900);
        var onglets = new TabControlCustom { Width = 420, Height = 200 };
        onglets.Items.Add(new TabItem { Header = "Un", Content = new TextBlock { Text = "Page 1" } });
        onglets.Items.Add(new TabItem { Header = "Deux", Content = new TextBlock { Text = "Page 2" } });
        onglets.Items.Add(new TabItem { Header = "Trois", Content = new TextBlock { Text = "Page 3" } });
        Animations.SetEntranceAnimation(onglets, "None");
        Animations.SetAnimationDuration(onglets, 900);
        var panneau = new StackPanel();
        panneau.Children.Add(toast); panneau.Children.Add(onglets);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        int zAvant = Panel.GetZIndex(toast);
        toast.IsOpen = true;
        bool rebond = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(toast), 1500);
        ctx.Verifier(rebond && toast.IsOpen, "ANIM-14 : ToastBounce non observé ou toast fermé");
        ctx.Verifier(Panel.GetZIndex(toast) == zAvant, "ANIM-14 : ZIndex du toast modifié par l'animation");
        onglets.SelectedIndex = 2;
        bool glisse = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(onglets), 1500);
        ctx.Verifier(glisse && onglets.SelectedIndex == 2, "ANIM-14 : TabSlide aller non observé");
        await ctx.AttendreAsync(400);
        onglets.SelectedIndex = 0;
        bool retour = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(onglets), 1500);
        ctx.Verifier(retour && onglets.SelectedIndex == 0, "ANIM-14 : TabSlide retour non observé");
        toast.IsOpen = false;
        AnimationManager.Stop(toast); AnimationManager.Stop(onglets);
        ctx.Journal("ANIM-14 : rebond toast (ZIndex intact) + glissement onglets aller/retour");
    }
}

public sealed class Anim15Popups : ScenarioBase
{
    public override string Id => "ANIM-15";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "PopupUnfold : ComboBox, DatePicker, TimePicker, ColorPicker, AutoComplete";
    public override string Controle => "ComboBox/DatePicker/TimePicker/ColorPicker/AutoComplete";
    public override string Description =>
        "Dépliage depuis le bouton joué sur les 5 contrôles à popup ; ouverture " +
        "réelle du ComboBox (IsDropDownOpen) déclenche aussi la signature.";
    public override long SeuilLentMs => 9000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        AnimationManager.EnableDefaults = true;
        var combo = new ComboBoxCustom { Width = 260 };
        combo.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        var date = new DatePickerCustom { Width = 260 };
        var heure = new TimePickerCustom { Width = 260 };
        var couleur = new ColorPickerCustom { Width = 260 };
        var completion = new AutoCompleteBoxCustom { Width = 260 };
        var controles = new FrameworkElement[] { combo, date, heure, couleur, completion };
        var panneau = new StackPanel();
        foreach (FrameworkElement c in controles)
        {
            Animations.SetEntranceAnimation(c, "None");
            Animations.SetAnimationDuration(c, 900);
            panneau.Children.Add(c);
        }
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        foreach (FrameworkElement c in controles)
        {
            ctx.Verifier(AnimationManager.Play(c, "PopupUnfold"),
                $"ANIM-15 : PopupUnfold refusé sur {c.GetType().Name}");
            await ctx.AttendreAsync(120);
            AnimationManager.Stop(c);
        }
        combo.IsDropDownOpen = true;
        bool deplie = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(combo), 2000);
        ctx.Verifier(combo.IsDropDownOpen, "ANIM-15 : ComboBox non ouvert fonctionnellement");
        ctx.Verifier(deplie, "ANIM-15 : ouverture réelle sans PopupUnfold observé");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        AnimationManager.Stop(combo);
        ctx.Journal("ANIM-15 : dépliage des 5 popups + ouverture réelle ComboBox");
    }
}

public sealed class Anim16Progressions : ScenarioBase
{
    public override string Id => "ANIM-16";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "LiquidWave et CometTrail, indéterminé intact";
    public override string Controle => "ProgressBar/CircularProgressBar";
    public override string Description =>
        "EnableDefaults=true : changer la valeur joue rayures + tête liquide et " +
        "tête comète + traînée (adorner) ; IsIndeterminate circulaire tourne " +
        "toujours, aucun plafond d'images réintroduit par le moteur.";
    public override long SeuilLentMs => 9000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        AnimationManager.EnableDefaults = true;
        var barre = new ProgressBarCustom { Width = 320, Height = 22, Minimum = 0, Maximum = 100, Value = 20 };
        Animations.SetEntranceAnimation(barre, "None");
        Animations.SetAnimationDuration(barre, 900);
        var anneau = new CircularProgressBarCustom { Width = 130, Height = 130, Minimum = 0, Maximum = 100, Value = 20 };
        Animations.SetEntranceAnimation(anneau, "None");
        Animations.SetAnimationDuration(anneau, 900);
        var panneau = new StackPanel();
        panneau.Children.Add(barre); panneau.Children.Add(anneau);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        barre.Value = 65;
        bool vague = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(barre) > 0 || AnimationManager.IsAnimating(barre), 1500);
        ctx.Verifier(vague && Math.Abs(barre.Value - 65) < 0.001,
            "ANIM-16 : LiquidWave non observée ou valeur cassée");
        anneau.Value = 65;
        bool comete = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(anneau) > 0 || AnimationManager.IsAnimating(anneau), 1500);
        ctx.Verifier(comete && Math.Abs(anneau.Value - 65) < 0.001,
            "ANIM-16 : CometTrail non observée ou valeur cassée");
        await ctx.AttendreAsync(300);
        AnimationManager.Stop(barre); AnimationManager.Stop(anneau);
        anneau.IsIndeterminate = true;
        await ctx.AttendreAsync(500);
        ctx.Verifier(anneau.IsIndeterminate, "ANIM-16 : IsIndeterminate éteint par le moteur");
        anneau.IsIndeterminate = false;
        await ctx.PomperAsync();
        ctx.Journal("ANIM-16 : vague liquide + comète observées, indéterminé intact");
    }
}

public sealed class Anim17SegmentPageEtiquette : ScenarioBase
{
    public override string Id => "ANIM-17";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "PillSlide, PagePop et TagPop (entrée/sortie)";
    public override string Controle => "SegmentedControl/Pagination/TagBox";
    public override string Description =>
        "EnableDefaults=true : segment suivant = pastille qui glisse et s'étire ; " +
        "page suivante = numéro actif pop ; étiquette ajoutée pop, retirée = resserrement.";
    public override long SeuilLentMs => 9000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        AnimationManager.EnableDefaults = true;
        var segmente = new SegmentedControlCustom { Width = 360 };
        segmente.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        var pagination = new PaginationCustom { TotalPages = 10, CurrentPage = 3 };
        var etiquettes = new TagBoxCustom { Width = 420 };
        var controles = new FrameworkElement[] { segmente, pagination, etiquettes };
        var panneau = new StackPanel();
        foreach (FrameworkElement c in controles)
        {
            Animations.SetEntranceAnimation(c, "None");
            Animations.SetAnimationDuration(c, 900);
            panneau.Children.Add(c);
        }
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        segmente.SelectedIndex = 2;
        bool pastille = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(segmente), 1500);
        ctx.Verifier(pastille && segmente.SelectedIndex == 2,
            "ANIM-17 : PillSlide non observé ou sélection cassée");
        pagination.CurrentPage = 5;
        bool page = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(pagination), 1500);
        ctx.Verifier(page && pagination.CurrentPage == 5,
            "ANIM-17 : PagePop non observé ou page cassée");
        ctx.Verifier(etiquettes.TryAddTag("alpha"), "ANIM-17 : TryAddTag alpha refusé");
        bool entree = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(etiquettes), 1500);
        ctx.Verifier(entree, "ANIM-17 : TagPop entrée non observé");
        await ctx.AttendreAsync(300);
        AnimationManager.Stop(etiquettes);
        ctx.Verifier(etiquettes.TryAddTag("beta"), "ANIM-17 : TryAddTag beta refusé");
        await ctx.AttendreAsync(300);
        AnimationManager.Stop(etiquettes);
        etiquettes.Tags?.Remove("beta");
        bool sortie = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(etiquettes), 1500);
        ctx.Verifier(sortie, "ANIM-17 : TagPop sortie non observé");
        foreach (FrameworkElement c in controles) AnimationManager.Stop(c);
        ctx.Journal("ANIM-17 : pastille, page active, étiquettes entrée/sortie observées");
    }
}

public sealed class Anim18RecherchePoucesChamps : ScenarioBase
{
    public override string Id => "ANIM-18";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "SearchFocus, ThumbGrow et FieldFocus des champs";
    public override string Controle => "SearchBox/Slider/RangeSlider/TextBox/PasswordBox/NumericUpDown/FilePicker";
    public override string Description =>
        "Loupe + élargissement au focus (transform), pouces qui grossissent, " +
        "bordure focus fondu/Underline sur les champs — joués et mesurés.";
    public override long SeuilLentMs => 9000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        AnimationManager.EnableDefaults = true;
        var recherche = new SearchBoxCustom { Width = 320 };
        var curseur = new SliderCustom { Width = 320, Minimum = 0, Maximum = 100, Value = 40 };
        var plage = new RangeSliderCustom { Width = 320 };
        var champs = new FrameworkElement[]
        {
            new TextBoxCustom { Width = 300, Text = "Texte" },
            new PasswordBoxCustom { Width = 300 },
            new PasswordRevealCustom { Width = 300 },
            new NumericUpDownCustom { Width = 220 },
            new FilePickerCustom { Width = 340 }
        };
        var panneau = new StackPanel();
        foreach (FrameworkElement c in new FrameworkElement[] { recherche, curseur, plage }.Concat(champs))
        {
            Animations.SetEntranceAnimation(c, "None");
            Animations.SetAnimationDuration(c, 900);
            panneau.Children.Add(c);
        }
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        ctx.Verifier(AnimationManager.Play(recherche, "SearchFocus"), "ANIM-18 : SearchFocus refusé");
        bool loupe = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(recherche) || AnimAide.Adorners(recherche) > 0, 1500);
        ctx.Verifier(loupe, "ANIM-18 : SearchFocus non observé");
        ctx.Verifier(AnimationManager.Play(curseur, "ThumbGrow"), "ANIM-18 : ThumbGrow Slider refusé");
        ctx.Verifier(AnimationManager.Play(plage, "ThumbGrow"), "ANIM-18 : ThumbGrow RangeSlider refusé");
        bool pouces = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(curseur) && AnimationManager.IsAnimating(plage), 1500);
        ctx.Verifier(pouces, "ANIM-18 : pouces non observés en croissance");
        foreach (FrameworkElement champ in champs)
        {
            ctx.Verifier(AnimationManager.Play(champ, "FieldFocus"),
                $"ANIM-18 : FieldFocus refusé sur {champ.GetType().Name}");
            await ctx.AttendreAsync(100);
            ctx.Verifier(AnimAide.Adorners(champ) > 0 || AnimationManager.IsAnimating(champ),
                $"ANIM-18 : FieldFocus sans adorner sur {champ.GetType().Name}");
            AnimationManager.Stop(champ);
        }
        AnimationManager.Stop(recherche); AnimationManager.Stop(curseur); AnimationManager.Stop(plage);
        ctx.Journal("ANIM-18 : loupe, pouces et bordures focus observés");
    }
}

public sealed class Anim19EteintFamille : ScenarioBase
{
    public override string Id => "ANIM-19";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Éteint identique famille vague 2, exception et réduit gagnent";
    public override string Controle => "Radio/Rating/Tab/Segmented/Pagination/TagBox/Progress/ListBox/Divider";
    public override string Description =>
        "EnableDefaults=false : changements fonctionnels partout, aucun adorner, " +
        "aucune animation, transforms intacts. Puis global allumé mais " +
        "StateChanged=None / AnimationEnabled=false / reduced motion = muets.";
    public override long SeuilLentMs => 9000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var radio = new RadioButtonCustom { Content = "A" };
        var note = new RatingCustom { Maximum = 5, Value = 1, Width = 220 };
        var segmente = new SegmentedControlCustom { Width = 360 };
        segmente.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        var pagination = new PaginationCustom { TotalPages = 10, CurrentPage = 3 };
        var etiquettes = new TagBoxCustom { Width = 420 };
        var barre = new ProgressBarCustom { Width = 320, Height = 22, Value = 20 };
        var liste = new ListBoxCustom { Width = 260, Height = 110 };
        liste.ItemsSource = new List<string> { "Un", "Deux", "Trois" };
        var separateur = new DividerCustom { Width = 300 };
        var defilement = new ScrollViewerCustom { Width = 300, Height = 90, Content = new TextBlock { Text = "Contenu" } };
        var riche = new RichTextBoxCustom { Width = 360, Height = 120 };
        var controles = new FrameworkElement[]
            { radio, note, segmente, pagination, etiquettes, barre, liste, separateur, defilement, riche };
        var panneau = new StackPanel();
        foreach (FrameworkElement c in controles) panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        radio.IsChecked = true;
        note.Value = 4;
        segmente.SelectedIndex = 2;
        pagination.CurrentPage = 6;
        etiquettes.TryAddTag("alpha");
        barre.Value = 80;
        liste.SelectedIndex = 1;
        await ctx.AttendreAsync(400);
        ctx.Verifier(radio.IsChecked == true && Math.Abs(note.Value - 4) < 0.001
            && segmente.SelectedIndex == 2 && pagination.CurrentPage == 6
            && Math.Abs(barre.Value - 80) < 0.001 && liste.SelectedIndex == 1,
            "ANIM-19 : états fonctionnels cassés animations éteintes");
        foreach (FrameworkElement c in controles)
        {
            ctx.Verifier(!AnimationManager.IsAnimating(c),
                $"ANIM-19 : {c.GetType().Name} animé alors que tout est éteint");
            ctx.Verifier(AnimAide.Adorners(c) == 0,
                $"ANIM-19 : adorner posé sur {c.GetType().Name} éteint");
        }
        // Exception par contrôle gagne sur le global allumé.
        AnimationManager.EnableDefaults = true;
        var muet = new RadioButtonCustom { Content = "None" };
        Animations.SetStateChangedAnimation(muet, "None");
        Animations.SetEntranceAnimation(muet, "None");
        Animations.SetAnimationDuration(muet, 900);
        var bloque = new RatingCustom { Maximum = 5, Value = 1, Width = 220 };
        Animations.SetAnimationEnabled(bloque, false);
        Animations.SetEntranceAnimation(bloque, "None");
        Animations.SetAnimationDuration(bloque, 900);
        panneau.Children.Add(muet); panneau.Children.Add(bloque);
        await ctx.PomperAsync();
        muet.IsChecked = true;
        bloque.Value = 5;
        await ctx.AttendreAsync(350);
        ctx.Verifier(!AnimationManager.IsAnimating(muet) && AnimAide.Adorners(muet) == 0,
            "ANIM-19 : StateChanged=None n'a pas gagné sur EnableDefaults");
        ctx.Verifier(!AnimationManager.IsAnimating(bloque) && AnimAide.Adorners(bloque) == 0,
            "ANIM-19 : AnimationEnabled=false n'a pas gagné sur EnableDefaults");
        // Reduced motion : signature muette, fonction intacte.
        AnimationManager.ForceReducedMotion = true;
        var reduit = new RadioButtonCustom { Content = "Réduit" };
        Animations.SetAnimationDuration(reduit, 900);
        panneau.Children.Add(reduit);
        await ctx.PomperAsync();
        reduit.IsChecked = true;
        await ctx.AttendreAsync(300);
        ctx.Verifier(reduit.IsChecked == true && !AnimationManager.IsAnimating(reduit)
            && AnimAide.Adorners(reduit) == 0,
            "ANIM-19 : reduced motion non respecté sur RadioButton");
        ctx.Journal("ANIM-19 : éteint identique, None/false/réduit gagnent");
    }
}

public sealed class Anim20InterruptionFluidite : ScenarioBase
{
    public override string Id => "ANIM-20";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Interruption, désactivation en vol, 50 contrôles mixtes fluides";
    public override string Controle => "Famille vague 2";
    public override string Description =>
        "StarCascade interrompue par Shake puis Stop, ToastBounce coupé par " +
        "désactivation, 50 contrôles mixtes en signature simultanée sans " +
        "layout thrash, filet Dispatcher à 0 (harnais).";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var note = new RatingCustom { Maximum = 5, Value = 3, Width = 240 };
        Animations.SetAnimationDuration(note, 2000);
        var toast = new ToastCustom { Title = "Info", Message = "Vol", Duration = 0, Width = 300 };
        Animations.SetAnimationDuration(toast, 2000);
        var panneau = new StackPanel();
        panneau.Children.Add(note); panneau.Children.Add(toast);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        ctx.Verifier(AnimationManager.Play(note, "StarCascade"), "ANIM-20 : StarCascade refusée");
        await ctx.AttendreAsync(200);
        ctx.Verifier(AnimationManager.Play(note, "Shake"), "ANIM-20 : Shake d'interruption refusé");
        await ctx.AttendreAsync(150);
        AnimationManager.Stop(note);
        await ctx.PomperAsync();
        ctx.Verifier(!AnimationManager.IsAnimating(note), "ANIM-20 : encore animé après interruption + Stop");
        ctx.Verifier(AnimationManager.Play(toast, "ToastBounce"), "ANIM-20 : ToastBounce refusé");
        await ctx.AttendreAsync(200);
        ctx.Verifier(AnimationManager.IsAnimating(toast), "ANIM-20 : toast pas en vol avant désactivation");
        toast.IsEnabled = false;
        await ctx.PomperAsync();
        ctx.Verifier(!AnimationManager.IsAnimating(toast), "ANIM-20 : animation survit à la désactivation");
        ctx.Verifier(Math.Abs(toast.Opacity - 1) < 0.001, "ANIM-20 : opacité toast non restaurée");
        toast.IsEnabled = true;

        var melange = new WrapPanel { Width = 900 };
        var controles = new List<FrameworkElement>();
        for (int i = 0; i < 50; i++)
        {
            FrameworkElement c = (i % 5) switch
            {
                0 => new RadioButtonCustom { Content = $"R{i}" },
                1 => new RatingCustom { Maximum = 5, Value = 3, Width = 150 },
                2 => new ProgressBarCustom { Width = 160, Height = 18, Value = 50 },
                3 => new CircularProgressBarCustom { Width = 70, Height = 70, Value = 50 },
                _ => new SliderCustom { Width = 160, Minimum = 0, Maximum = 100, Value = 50 }
            };
            Animations.SetAnimationDuration(c, 1200);
            controles.Add(c);
            melange.Children.Add(c);
        }
        ctx.Zone.Children.Add(melange);
        await ctx.PomperAsync();
        melange.UpdateLayout();
        await ctx.PomperAsync();
        long layouts = 0;
        EventHandler surLayout = (_, _) => layouts++;
        ctx.Zone.LayoutUpdated += surLayout;
        string[] signatures = { "RadioRing", "StarCascade", "LiquidWave", "CometTrail", "ThumbGrow" };
        var chrono = Stopwatch.StartNew();
        for (int i = 0; i < controles.Count; i++)
            AnimationManager.Play(controles[i], signatures[i % 5]);
        long demarrage = chrono.ElapsedMilliseconds;
        await ctx.AttendreAsync(500);
        ctx.Zone.LayoutUpdated -= surLayout;
        int enCours = controles.Count(AnimationManager.IsAnimating);
        ctx.Journal($"ANIM-20 : démarrage 50 signatures = {demarrage} ms, en cours = {enCours}/50, LayoutUpdated zone = {layouts}");
        ctx.Verifier(demarrage < 2000, $"ANIM-20 : démarrage 50 signatures {demarrage} ms >= 2000");
        ctx.Verifier(enCours >= 40, $"ANIM-20 : seulement {enCours}/50 animations en cours");
        ctx.Verifier(layouts <= 3, $"ANIM-20 : layout thrash ({layouts} LayoutUpdated)");
        foreach (FrameworkElement c in controles) AnimationManager.Stop(c);
        await ctx.PomperAsync();
        ctx.Verifier(controles.All(c => !AnimationManager.IsAnimating(c)),
            "ANIM-20 : animations survivantes après Stop x50");
    }
}


// =====================================================================
// Vague 3 (v0.2.0) — ThemeManager : interpolation opt-in des
// pinceaux et vague goutte d'eau. Contrat : sec exact par défaut,
// veto = aucune animation, reduced motion = sec, état réel =
// nouveau thème pendant l'effet, replis nommés, couche retirée.
// =====================================================================

internal static class ThemeAide
{
    public static object? Ressource(string cle)
        => Application.Current?.Resources[cle];

    public static Color? Couleur(string cle)
        => Ressource(cle) is SolidColorBrush uni ? uni.Color : null;

    public static object? Diagnostic(string nom)
        => typeof(ThemeManager)
            .GetProperty(nom, System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Static)
            ?.GetValue(null);

    public static double DiagDouble(string nom)
        => Diagnostic(nom) is double d ? d : double.NaN;

    public static FrameworkElement? RacineFenetre(Window? fenetre)
        => fenetre?.Content as FrameworkElement;

    public static Adorner? AdornerVague(Window? fenetre)
    {
        FrameworkElement? racine = RacineFenetre(fenetre);
        if (racine == null) return null;
        Adorner[]? adorners = AdornerLayer.GetAdornerLayer(racine)
            ?.GetAdorners(racine);
        return adorners?.FirstOrDefault(
            a => a.GetType().Name.Contains("VagueAdorner"));
    }

    public static async Task<bool> AttendreFinTransition(ContexteScenario ctx,
        int maxMs = 6000)
        => await AnimAide.AttendreCondition(ctx,
            () => !ThemeManager.IsThemeTransitionInProgress, maxMs);
}

public sealed class Anim21SecExactDefaut : ScenarioBase
{
    public override string Id => "ANIM-21";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Transition éteinte (défaut) = changement sec exact";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "TransitionMode=None et ThemeTransitionDuration=0 : bascule " +
        "instantanée, pinceau ressource identique à celui du thème, " +
        "aucune transition, aucun adorner de vague.";
    public override long SeuilLentMs => 6000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ctx.Verifier(ThemeManager.TransitionMode == ThemeTransitionMode.None
            && ThemeManager.ThemeTransitionDuration == 0,
            "ANIM-21 : défauts transition non secs après reset");
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        ThemeManager.ApplyTheme("Dark");
        ctx.Verifier(ThemeManager.CurrentName == "Dark",
            "ANIM-21 : thème non appliqué sec");
        ctx.Verifier(ReferenceEquals(ThemeAide.Ressource(ThemeManager.BackgroundKey),
                ThemeManager.Dark.Background),
            "ANIM-21 : pinceau ressource != pinceau du thème en sec exact");
        ctx.Verifier(!ThemeManager.IsThemeTransitionInProgress
            && !ThemeManager.IsThemeWaveInProgress,
            "ANIM-21 : transition en cours alors que tout est éteint");
        Window? fenetre = Window.GetWindow(ctx.Zone);
        ctx.Verifier(ThemeAide.AdornerVague(fenetre) == null,
            "ANIM-21 : adorner de vague posé éteint");
        ctx.Journal("ANIM-21 : sec exact, identité pinceau préservée");
    }
}

public sealed class Anim22Interpolation : ScenarioBase
{
    public override string Id => "ANIM-22";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Interpolation des pinceaux, dégradé personnalisé sec";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Mode Interpolation 2400 ms Light->Dark : couleur de fond " +
        "intermédiaire mesurée en vol, pinceau exact réinstallé à la " +
        "fin. Thème à fond dégradé : ce pinceau change sec pendant " +
        "que l'accent uni glisse.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        ThemeManager.TransitionMode = ThemeTransitionMode.Interpolation;
        // Durée longue + sondage + un réessai discriminant :
        // CI 385, l'attente fixe 350 ms a duré ~1 007 ms (stall
        // hôte), interpolation finie à l'échantillon ; CI 389,
        // aucun échantillon intermédiaire en 2,5 s (stall UI
        // plus long que la durée, sondages exécutés en rafale
        // après déblocage). Un réessai frais prouve le mécanisme
        // sans juger la pompe ; deux échecs = vraie anomalie.
        // Enregistreur d'échantillons (CI 390 : deux tentatives
        // sondées par AttendreAsync sans aucun intermédiaire,
        // dernier = Dark exact — les sondages du scénario
        // perdent la course contre le cycle layout/rendu).
        // On enregistre à chaque image rendue ET par minuteur
        // 25 ms : toute couleur intermédiaire installée est vue.
        var echantillons = new List<Color>();
        void Enregistrer(object? s, EventArgs e)
        {
            if (ThemeAide.Couleur(ThemeManager.BackgroundKey) is Color c)
                echantillons.Add(c);
        }
        var minuteurEchantillon = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(25),
        };
        minuteurEchantillon.Tick += Enregistrer;
        System.Windows.Media.CompositionTarget.Rendering += Enregistrer;
        Color? milieu = null;
        try
        {
            for (int tentative = 1; tentative <= 2 && milieu == null; tentative++)
            {
                ThemeManager.TransitionMode = ThemeTransitionMode.None;
                ThemeManager.ApplyTheme("Light");
                await ctx.PomperAsync();
                echantillons.Clear();
                ThemeManager.TransitionMode = ThemeTransitionMode.Interpolation;
                ThemeManager.ThemeTransitionDuration = 2400;
                var chrono = System.Diagnostics.Stopwatch.StartNew();
                minuteurEchantillon.Start();
                ThemeManager.ApplyTheme("Dark");
                ctx.Verifier(ThemeManager.IsThemeTransitionInProgress,
                    "ANIM-22 : interpolation non démarrée");
                ctx.Verifier(ThemeManager.CurrentName == "Dark",
                    "ANIM-22 : état réel != nouveau thème pendant l'interpolation");
                ctx.Verifier(await ThemeAide.AttendreFinTransition(ctx),
                    "ANIM-22 : interpolation jamais terminée");
                minuteurEchantillon.Stop();
                Enregistrer(null, EventArgs.Empty);
                milieu = echantillons
                    .Where(c => c.R > 40 && c.R < 245)
                    .Select(c => (Color?)c).FirstOrDefault();
                ctx.Journal($"ANIM-22 : tentative {tentative}, fond en vol = {milieu}, " +
                    $"échantillons = {echantillons.Count}, distincts = {echantillons.Distinct().Count()}, " +
                    $"écoulé = {chrono.ElapsedMilliseconds} ms");
            }
        }
        finally
        {
            minuteurEchantillon.Stop();
            System.Windows.Media.CompositionTarget.Rendering -= Enregistrer;
        }
        ctx.Verifier(milieu is Color,
            "ANIM-22 : couleur de fond non intermédiaire en vol (2 tentatives, enregistreur)");
        ctx.Verifier(ReferenceEquals(ThemeAide.Ressource(ThemeManager.BackgroundKey),
                ThemeManager.Dark.Background),
            "ANIM-22 : pinceau exact non réinstallé en fin d'interpolation");
        // Invariant déterministe v0.2.2 (une vague par image) :
        // installations <= images + 1, vrai même sous stall hôte.
        int images = ThemeAide.Diagnostic("DiagnosticInterpolationFrames") is int fi ? fi : -1;
        int installations = ThemeAide.Diagnostic("DiagnosticInterpolationInstallations") is int ii ? ii : -1;
        double premiereImage = ThemeAide.DiagDouble("DiagnosticInterpolationFirstFrameMs");
        ctx.Journal($"ANIM-22 : interpolation images={images} installations={installations} " +
            $"première image={premiereImage:F0} ms");
        ctx.Verifier(images >= 0 && installations >= 0 && installations <= images + 1,
            $"ANIM-22 : {installations} installations pour {images} images (plus d'une vague par image)");

        Theme degrade = ThemeManager.CloneTheme("Green")!;
        degrade.Background = new LinearGradientBrush(
            Colors.White, Colors.Green, 45);
        ThemeManager.RegisterTheme("AnimDegrade", degrade);
        try
        {
            ThemeManager.ThemeTransitionDuration = 700;
            ThemeManager.ApplyTheme("AnimDegrade");
            ctx.Verifier(ThemeAide.Ressource(ThemeManager.BackgroundKey)
                    is LinearGradientBrush,
                "ANIM-22 : fond dégradé non installé sec");
            ctx.Verifier(ThemeManager.IsThemeTransitionInProgress,
                "ANIM-22 : accent uni non interpolé avec fond dégradé");
            ctx.Verifier(await ThemeAide.AttendreFinTransition(ctx),
                "ANIM-22 : interpolation dégradé jamais terminée");
        }
        finally
        {
            ThemeManager.ApplyTheme("Light");
            ThemeManager.UnregisterTheme("AnimDegrade");
        }
        ctx.Journal("ANIM-22 : interpolation mesurée, dégradé sec documenté");
    }
}

public sealed class Anim23InterruptionInterpolation : ScenarioBase
{
    public override string Id => "ANIM-23";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Interruption interpolation depuis la couleur affichée";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Light->Dark 2000 ms interrompu à mi-course par Green : la " +
        "nouvelle interpolation repart de la couleur affichée (pas " +
        "de saut), StopThemeTransition installe l'état final exact.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        ThemeManager.TransitionMode = ThemeTransitionMode.Interpolation;
        ThemeManager.ThemeTransitionDuration = 2000;
        ThemeManager.ApplyTheme("Dark");
        await ctx.AttendreAsync(450);
        Color avant = ThemeAide.Couleur(ThemeManager.BackgroundKey)!.Value;
        ThemeManager.ApplyTheme("Green");
        Color apres = ThemeAide.Couleur(ThemeManager.BackgroundKey)!.Value;
        ctx.Journal($"ANIM-23 : fond avant interruption {avant}, juste après {apres}");
        ctx.Verifier(Math.Abs(avant.R - apres.R) <= 14
            && Math.Abs(avant.G - apres.G) <= 14,
            "ANIM-23 : saut de couleur à l'interruption (pas reparti de l'affiché)");
        ctx.Verifier(ThemeManager.CurrentName == "Green"
            && ThemeManager.IsThemeTransitionInProgress,
            "ANIM-23 : nouvelle interpolation non en cours vers Green");
        ThemeManager.StopThemeTransition();
        await ctx.PomperAsync();
        ctx.Verifier(!ThemeManager.IsThemeTransitionInProgress,
            "ANIM-23 : transition survivante après StopThemeTransition");
        ctx.Verifier(ReferenceEquals(ThemeAide.Ressource(ThemeManager.BackgroundKey),
                ThemeManager.Green.Background),
            "ANIM-23 : état final exact non installé après Stop");
    }
}

public sealed class Anim24VetoSansAnimation : ScenarioBase
{
    public override string Id => "ANIM-24";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Veto ThemeChanging = aucune animation, rien ne change";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Vague + interpolation armées, handler ThemeChanging veto : " +
        "ApplyTheme retourne false, thème et ressources intacts, " +
        "aucune transition, aucun adorner, aucune capture.";
    public override long SeuilLentMs => 6000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
        ThemeManager.ThemeTransitionDuration = 500;
        ThemeManager.ThemeWaveDuration = 800;
        EventHandler<ThemeChangingEventArgs> veto = (_, e) =>
        {
            if (e.Name == "Dark") e.Cancel = true;
        };
        ThemeManager.ThemeChanging += veto;
        bool ok;
        try { ok = ThemeManager.ApplyTheme("Dark", new Point(50, 50)); }
        finally { ThemeManager.ThemeChanging -= veto; }
        ctx.Verifier(!ok, "ANIM-24 : ApplyTheme vetoé a retourné true");
        ctx.Verifier(ThemeManager.CurrentName == "Light",
            "ANIM-24 : thème changé malgré le veto");
        ctx.Verifier(!ThemeManager.IsThemeTransitionInProgress,
            "ANIM-24 : animation partie malgré le veto");
        ctx.Verifier(ReferenceEquals(ThemeAide.Ressource(ThemeManager.BackgroundKey),
                ThemeManager.Light.Background),
            "ANIM-24 : ressources touchées malgré le veto");
        ctx.Verifier(ThemeAide.AdornerVague(Window.GetWindow(ctx.Zone)) == null,
            "ANIM-24 : adorner de vague posé malgré le veto");
        ctx.Journal("ANIM-24 : veto = aucune animation");
    }
}

public sealed class Anim25ReducedMotionTheme : ScenarioBase
{
    public override string Id => "ANIM-25";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Reduced motion : vague et interpolation forcées sec";
    public override string Controle => "ThemeManager + AnimationManager";
    public override string Description =>
        "ForceReducedMotion=true (même porte que le réglage Windows) : " +
        "vague armée mais bascule sèche exacte ; réduit retiré, " +
        "l'interpolation repart (la porte est bien le réduit).";
    public override long SeuilLentMs => 8000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        AnimationManager.ForceReducedMotion = true;
        ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
        ThemeManager.ThemeWaveDuration = 800;
        ThemeManager.ApplyTheme("Dark");
        ctx.Verifier(ThemeManager.CurrentName == "Dark"
            && !ThemeManager.IsThemeTransitionInProgress,
            "ANIM-25 : transition jouée en reduced motion");
        ctx.Verifier(ReferenceEquals(ThemeAide.Ressource(ThemeManager.BackgroundKey),
                ThemeManager.Dark.Background),
            "ANIM-25 : bascule non sèche exacte en reduced motion");
        ctx.Verifier(ThemeAide.AdornerVague(Window.GetWindow(ctx.Zone)) == null,
            "ANIM-25 : adorner de vague en reduced motion");
        AnimationManager.ForceReducedMotion = false;
        ThemeManager.TransitionMode = ThemeTransitionMode.Interpolation;
        ThemeManager.ThemeTransitionDuration = 900;
        ThemeManager.ApplyTheme("Light");
        ctx.Verifier(ThemeManager.IsThemeTransitionInProgress,
            "ANIM-25 : interpolation non repartie après retrait du réduit");
        ThemeManager.StopThemeTransition();
        ctx.Journal("ANIM-25 : reduced motion = sec, porte prouvée");
    }
}

public sealed class Anim26VagueCentre : ScenarioBase
{
    public override string Id => "ANIM-26";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Vague goutte d'eau depuis le centre, rayon croissant";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Mode Wave 1400 ms origine centre : nouveau thème déjà réel " +
        "dessous, adorner non cliquable présent, origine au centre " +
        "mesurée, rayon croissant échantillonné, couche retirée à " +
        "la fin, capture plafonnée journalisée.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        Window? fenetre = Window.GetWindow(ctx.Zone);
        FrameworkElement? racine = ThemeAide.RacineFenetre(fenetre);
        ctx.Verifier(racine != null && racine.ActualWidth > 100,
            "ANIM-26 : fenêtre du harnais introuvable");
        ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
        ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.Center;
        ThemeManager.ThemeWaveDuration = 1400;
        ThemeManager.ApplyTheme("Dark");
        ctx.Verifier(ThemeManager.CurrentName == "Dark",
            "ANIM-26 : état réel != nouveau thème pendant la vague");
        ctx.Verifier(ReferenceEquals(ThemeAide.Ressource(ThemeManager.BackgroundKey),
                ThemeManager.Dark.Background),
            "ANIM-26 : nouveau thème non installé dessous pendant la vague");
        ctx.Verifier(ThemeManager.IsThemeWaveInProgress,
            "ANIM-26 : vague non démarrée");
        Adorner? adorner = ThemeAide.AdornerVague(fenetre);
        ctx.Verifier(adorner != null, "ANIM-26 : couche de vague absente");
        ctx.Verifier(adorner != null && !adorner.IsHitTestVisible,
            "ANIM-26 : couche de vague cliquable (les clics doivent traverser)");
        double ox = ThemeAide.DiagDouble("DiagnosticWaveOriginX");
        double oy = ThemeAide.DiagDouble("DiagnosticWaveOriginY");
        ctx.Journal($"ANIM-26 : origine ({ox:F0},{oy:F0}), racine " +
            $"{racine!.ActualWidth:F0}x{racine.ActualHeight:F0}, capture " +
            $"{ThemeAide.DiagDouble("DiagnosticCaptureMs"):F1} ms / " +
            $"{ThemeAide.Diagnostic("DiagnosticCapturePixels")} px");
        ctx.Verifier(Math.Abs(ox - racine.ActualWidth / 2) <= 2
            && Math.Abs(oy - racine.ActualHeight / 2) <= 2,
            "ANIM-26 : origine vague != centre de la fenêtre");
        await ctx.AttendreAsync(300);
        double r1 = ThemeAide.DiagDouble("DiagnosticWaveRadius");
        await ctx.AttendreAsync(400);
        double r2 = ThemeAide.DiagDouble("DiagnosticWaveRadius");
        ctx.Journal($"ANIM-26 : rayon {r1:F0} -> {r2:F0}");
        ctx.Verifier(r2 > r1 + 20, "ANIM-26 : rayon de vague non croissant");
        HitTestResult? touche = VisualTreeHelper.HitTest(racine, new Point(ox, oy));
        ctx.Verifier(touche == null
            || !touche.VisualHit.GetType().Name.Contains("VagueAdorner"),
            "ANIM-26 : hit-test arrêté par la couche de vague");
        ctx.Verifier(await ThemeAide.AttendreFinTransition(ctx),
            "ANIM-26 : vague jamais terminée");
        await ctx.PomperAsync();
        ctx.Verifier(ThemeAide.AdornerVague(fenetre) == null,
            "ANIM-26 : couche de vague survivante après la fin");
        long pixels = ThemeAide.Diagnostic("DiagnosticCapturePixels") is long p ? p : -1;
        ctx.Verifier(pixels > 0 && pixels <= 8388608,
            $"ANIM-26 : capture non plafonnée ({pixels} px)");
    }
}

public sealed class Anim27VaguePointClic : ScenarioBase
{
    public override string Id => "ANIM-27";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Vague depuis le point de clic fourni";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "ThemeWaveOrigin=ClickPoint + ApplyTheme(nom, point) : " +
        "origine mesurée au point fourni, rayon croissant, couche " +
        "retirée à la fin. Point NaN = repli centre.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        Window? fenetre = Window.GetWindow(ctx.Zone);
        ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
        ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.ClickPoint;
        ThemeManager.ThemeWaveDuration = 1300;
        ThemeManager.ApplyTheme("Dark", new Point(60, 50));
        ctx.Verifier(ThemeManager.IsThemeWaveInProgress,
            "ANIM-27 : vague point de clic non démarrée");
        double ox = ThemeAide.DiagDouble("DiagnosticWaveOriginX");
        double oy = ThemeAide.DiagDouble("DiagnosticWaveOriginY");
        ctx.Journal($"ANIM-27 : origine mesurée ({ox:F0},{oy:F0}), demandée (60,50)");
        ctx.Verifier(Math.Abs(ox - 60) <= 2 && Math.Abs(oy - 50) <= 2,
            "ANIM-27 : origine vague != point de clic fourni");
        await ctx.AttendreAsync(300);
        double r1 = ThemeAide.DiagDouble("DiagnosticWaveRadius");
        await ctx.AttendreAsync(350);
        double r2 = ThemeAide.DiagDouble("DiagnosticWaveRadius");
        ctx.Verifier(r2 > r1 + 20, "ANIM-27 : rayon non croissant depuis le clic");
        ctx.Verifier(await ThemeAide.AttendreFinTransition(ctx),
            "ANIM-27 : vague jamais terminée");
        ctx.Verifier(ThemeAide.AdornerVague(fenetre) == null,
            "ANIM-27 : couche survivante après la fin");
        // Point hostile : NaN retombe au centre, vague jouée.
        ThemeManager.ThemeWaveDuration = 900;
        ThemeManager.ApplyTheme("Light", new Point(double.NaN, double.NaN));
        ctx.Verifier(ThemeManager.IsThemeWaveInProgress,
            "ANIM-27 : point NaN a empêché la vague (repli centre attendu)");
        FrameworkElement racine = ThemeAide.RacineFenetre(fenetre)!;
        ctx.Verifier(Math.Abs(ThemeAide.DiagDouble("DiagnosticWaveOriginX")
                - racine.ActualWidth / 2) <= 2,
            "ANIM-27 : point NaN non replié au centre");
        ThemeManager.StopThemeTransition();
        await ctx.PomperAsync();
        ctx.Verifier(ThemeAide.AdornerVague(fenetre) == null,
            "ANIM-27 : couche survivante après Stop");
    }
}

public sealed class Anim28DistorsionAnneaux : ScenarioBase
{
    public override string Id => "ANIM-28";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Distorsion forte vs subtile mesurée, anneaux présents";
    public override string Controle => "ThemeManager.ThemeWaveDistortion";
    public override string Description =>
        "Même vague en Strong puis Subtle : écart géométrique du bord " +
        "mesurablement plus grand en Strong, anneaux secondaires " +
        "présents dans les deux cas (paramètre effectif, pas décoratif).";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
        ThemeManager.ThemeWaveDuration = 1600;
        ThemeManager.ThemeWaveDistortion = ThemeWaveDistortion.Strong;
        ThemeManager.ApplyTheme("Dark");
        ctx.Verifier(ThemeManager.IsThemeWaveInProgress,
            "ANIM-28 : vague Strong non démarrée");
        double forte = ThemeAide.DiagDouble("DiagnosticWaveAmplitude");
        int anneauxForte = ThemeAide.Diagnostic("DiagnosticWaveRingCount") is int a ? a : 0;
        await ctx.AttendreAsync(250);
        ThemeManager.StopThemeTransition();
        await ctx.PomperAsync();
        ThemeManager.ThemeWaveDistortion = ThemeWaveDistortion.Subtle;
        ThemeManager.ApplyTheme("Light");
        ctx.Verifier(ThemeManager.IsThemeWaveInProgress,
            "ANIM-28 : vague Subtle non démarrée");
        double subtile = ThemeAide.DiagDouble("DiagnosticWaveAmplitude");
        int anneauxSubtile = ThemeAide.Diagnostic("DiagnosticWaveRingCount") is int b ? b : 0;
        await ctx.AttendreAsync(250);
        ThemeManager.StopThemeTransition();
        ctx.Journal($"ANIM-28 : écart bord Strong={forte:F1} px anneaux={anneauxForte}, " +
            $"Subtle={subtile:F1} px anneaux={anneauxSubtile}");
        ctx.Verifier(forte > 12, "ANIM-28 : distorsion Strong trop faible");
        ctx.Verifier(subtile > 0 && subtile < 6,
            "ANIM-28 : distorsion Subtle hors plage subtile");
        ctx.Verifier(forte > subtile * 2,
            "ANIM-28 : Strong pas mesurablement au-dessus de Subtle");
        ctx.Verifier(anneauxForte >= 2 && anneauxSubtile >= 2,
            "ANIM-28 : anneaux secondaires absents");
    }
}

public sealed class Anim29RedimensionnementMultiFenetre : ScenarioBase
{
    public override string Id => "ANIM-29";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Redimensionnement annule la vague, autre fenêtre sec";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Deux fenêtres : vague sur l'active seulement, l'autre sans " +
        "couche (sec). Redimensionner pendant la vague retire la " +
        "couche proprement, nouveau thème déjà installé.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        var autre = new Window
        {
            Width = 420, Height = 300, Title = "ANIM-29 autre",
            Content = new Grid
            {
                Background = Brushes.White,
                Children = { new TextBlock { Text = "Autre fenêtre" } },
            },
        };
        var active = new Window
        {
            Width = 560, Height = 400, Title = "ANIM-29 active",
            Content = new Grid
            {
                Background = Brushes.White,
                Children = { new TextBlock { Text = "Fenêtre active" } },
            },
        };
        try
        {
            autre.Show();
            active.Show();
            active.Activate();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(200);
            ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
            ThemeManager.ThemeWaveDuration = 2600;
            ThemeManager.ApplyTheme("Dark");
            ctx.Verifier(ThemeManager.IsThemeWaveInProgress,
                "ANIM-29 : vague non démarrée sur la fenêtre active");
            ctx.Verifier(ThemeAide.AdornerVague(active) != null,
                "ANIM-29 : couche absente de la fenêtre active");
            ctx.Verifier(ThemeAide.AdornerVague(autre) == null,
                "ANIM-29 : couche posée sur la fenêtre inactive (sec attendu)");
            active.Width += 90;
            bool annulee = await AnimAide.AttendreCondition(ctx,
                () => !ThemeManager.IsThemeWaveInProgress, 3000);
            ctx.Verifier(annulee,
                "ANIM-29 : vague non annulée par le redimensionnement");
            await ctx.PomperAsync();
            ctx.Verifier(ThemeAide.AdornerVague(active) == null,
                "ANIM-29 : couche survivante après redimensionnement");
            ctx.Verifier(ThemeManager.CurrentName == "Dark",
                "ANIM-29 : thème perdu après annulation par redimensionnement");
            ctx.Journal("ANIM-29 : active seulement, resize annule proprement");
        }
        finally
        {
            ThemeManager.StopThemeTransition();
            active.Close();
            autre.Close();
            Window.GetWindow(ctx.Zone)?.Activate();
            await ctx.PomperAsync();
        }
    }
}

public sealed class Anim30ReplisCapture : ScenarioBase
{
    public override string Id => "ANIM-30";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Replis : durée vague 0, couche adorner absente, fenêtre énorme";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "ThemeWaveDuration=0 en mode Wave = changement classique sec " +
        "(le mode décide, aucune animation imposée) ; une fenêtre " +
        "sans couche adorner replie sans " +
        "empêcher le thème ; fenêtre énorme capturée sous le plafond.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        // a) Durée vague 0 en mode Wave : classique sec (contrat
        // v0.2.1, rapport Samuel : 0 ms = pas d'animation ; le
        // mode décide seul, une durée d'interpolation posée sans
        // mode Interpolation ne crée aucune animation).
        ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
        ThemeManager.ThemeWaveDuration = 0;
        ThemeManager.ThemeTransitionDuration = 700;
        ThemeManager.ApplyTheme("Dark");
        ctx.Verifier(!ThemeManager.IsThemeWaveInProgress
            && !ThemeManager.IsThemeTransitionInProgress
            && ThemeManager.CurrentName == "Dark",
            "ANIM-30 : durée vague 0 en mode Wave != changement classique sec");
        ctx.Verifier((ThemeAide.Diagnostic("DiagnosticLastFallback") as string ?? "")
                .Contains("ThemeWaveDuration=0"),
            "ANIM-30 : repli durée 0 non nommé");
        ThemeManager.StopThemeTransition();
        await ctx.PomperAsync();

        // b) Vague impossible : fenêtre sans AdornerDecorator
        // (template personnalisé) = aucune couche adorner, repli
        // nommé interpolation/sec. Note CI 373 : un OnRender qui
        // lève n'est PAS un échec de capture discriminant —
        // RenderTargetBitmap.Render avale l'exception et rend une
        // image partielle, la vague partait ; le repli prouvable
        // est la couche absente (même chemin de repli nommé).
        var gabarit = new ControlTemplate(typeof(Window));
        var presentateur = new FrameworkElementFactory(typeof(ContentPresenter));
        gabarit.VisualTree = presentateur;
        var fenetre = new Window
        {
            Width = 520, Height = 380, Title = "ANIM-30 sans adorner",
            Template = gabarit,
            Content = new Grid
            {
                Background = Brushes.White,
                Children = { new TextBlock { Text = "Sans décorateur" } },
            },
        };
        try
        {
            fenetre.Show();
            fenetre.Activate();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(200);
            ThemeManager.ThemeWaveDuration = 900;
            ThemeManager.ThemeTransitionDuration = 0;
            ThemeManager.ApplyTheme("Light");
            ctx.Journal("ANIM-30 : repli vague impossible = " +
                ThemeAide.Diagnostic("DiagnosticLastFallback"));
            ctx.Verifier(ThemeManager.CurrentName == "Light",
                "ANIM-30 : vague impossible a empêché le changement de thème");
            ctx.Verifier(!ThemeManager.IsThemeWaveInProgress,
                "ANIM-30 : vague en cours malgré la couche adorner absente");
            ctx.Verifier((ThemeAide.Diagnostic("DiagnosticLastFallback") as string ?? "")
                    .Contains("adorner"),
                "ANIM-30 : repli couche adorner absente non nommé");
            await ctx.PomperAsync();
        }
        finally
        {
            ThemeManager.StopThemeTransition();
            fenetre.Close();
            Window.GetWindow(ctx.Zone)?.Activate();
            await ctx.PomperAsync();
        }

        // c) Fenêtre énorme : capture plafonnée, thème appliqué.
        var enorme = new Window
        {
            Width = 4200, Height = 2600, Title = "ANIM-30 énorme",
            Content = new Grid
            {
                Background = Brushes.White,
                Children = { new TextBlock { Text = "Énorme" } },
            },
        };
        try
        {
            enorme.Show();
            enorme.Activate();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(200);
            ThemeManager.ThemeWaveDuration = 900;
            ThemeManager.ApplyTheme("Dark");
            long pixels = ThemeAide.Diagnostic("DiagnosticCapturePixels") is long p ? p : -1;
            ctx.Journal($"ANIM-30 : fenêtre {enorme.ActualWidth:F0}x{enorme.ActualHeight:F0}, " +
                $"capture {pixels} px en {ThemeAide.DiagDouble("DiagnosticCaptureMs"):F1} ms, " +
                $"vague={ThemeManager.IsThemeWaveInProgress}");
            ctx.Verifier(ThemeManager.CurrentName == "Dark",
                "ANIM-30 : thème non appliqué sur fenêtre énorme");
            ctx.Verifier(pixels > 0 && pixels <= 8388608,
                $"ANIM-30 : capture énorme non plafonnée ({pixels} px)");
            ThemeManager.StopThemeTransition();
        }
        finally
        {
            ThemeManager.StopThemeTransition();
            enorme.Close();
            Window.GetWindow(ctx.Zone)?.Activate();
            await ctx.PomperAsync();
        }
    }
}

public sealed class Anim31FluiditeValeursHostiles : ScenarioBase
{
    public override string Id => "ANIM-31";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Fluidité/coût de la vague, valeurs hostiles bornées";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Vague 600 ms : images de rendu comptées, capture mesurée, " +
        "aucun layout thrash. Durées NaN/énormes/négatives et enums " +
        "invalides sans exception ni plafond imposé, état final exact.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
        ThemeManager.ThemeWaveDuration = 600;
        long images = 0;
        EventHandler surRendu = (_, _) => images++;
        long layouts = 0;
        EventHandler surLayout = (_, _) => layouts++;
        ctx.Zone.LayoutUpdated += surLayout;
        CompositionTarget.Rendering += surRendu;
        ThemeManager.ApplyTheme("Dark");
        double captureMs = ThemeAide.DiagDouble("DiagnosticCaptureMs");
        ctx.Verifier(await ThemeAide.AttendreFinTransition(ctx),
            "ANIM-31 : vague fluidité jamais terminée");
        CompositionTarget.Rendering -= surRendu;
        ctx.Zone.LayoutUpdated -= surLayout;
        ctx.Journal($"ANIM-31 : capture {captureMs:F1} ms, images pendant " +
            $"vague 600 ms = {images}, LayoutUpdated zone = {layouts}");
        ctx.Verifier(captureMs < 2000,
            $"ANIM-31 : capture trop coûteuse ({captureMs:F0} ms)");
        ctx.Verifier(images >= 20,
            $"ANIM-31 : vague pas fluide ({images} images/600 ms)");
        // Mécanisme nommé (CI 373 : 51 LayoutUpdated = 51 images) :
        // le redessin de l'adorner par image déclenche une passe
        // LayoutUpdated par image, bornée par la cadence d'écran —
        // pas un thrash (aucune passe au-delà des images), coût
        // prouvé par la fluidité mesurée ci-dessus. La règle
        // transform/opacité sans layout vise les animations de
        // contrôles (ANIM-06/20), pas l'effet pleine fenêtre.
        ctx.Verifier(layouts <= images + 5,
            $"ANIM-31 : passes layout au-delà des images ({layouts} > {images}+5)");

        // Valeurs hostiles : bornées, jamais d'exception.
        ThemeManager.TransitionMode = (ThemeTransitionMode)99;
        ctx.Verifier(ThemeManager.TransitionMode == ThemeTransitionMode.None,
            "ANIM-31 : enum TransitionMode invalide non ramené à None");
        ThemeManager.ThemeWaveDistortion = (ThemeWaveDistortion)99;
        ctx.Verifier(ThemeManager.ThemeWaveDistortion == ThemeWaveDistortion.Subtle,
            "ANIM-31 : enum distorsion invalide non ramené à Subtle");
        ThemeManager.ThemeWaveOrigin = (ThemeWaveOrigin)99;
        ctx.Verifier(ThemeManager.ThemeWaveOrigin == ThemeWaveOrigin.Center,
            "ANIM-31 : enum origine invalide non ramené à Center");
        ThemeManager.TransitionMode = ThemeTransitionMode.Interpolation;
        ThemeManager.ThemeTransitionDuration = 1e308;
        ThemeManager.ApplyTheme("Light");
        ctx.Verifier(ThemeManager.IsThemeTransitionInProgress,
            "ANIM-31 : durée énorme non démarrée en interpolation (plafond 2 s, SEC XAML-07)");
        ThemeManager.StopThemeTransition();
        ThemeManager.ThemeTransitionDuration = double.NaN;
        ThemeManager.ApplyTheme("Dark");
        ctx.Verifier(!ThemeManager.IsThemeTransitionInProgress
            && ReferenceEquals(ThemeAide.Ressource(ThemeManager.BackgroundKey),
                ThemeManager.Dark.Background),
            "ANIM-31 : durée NaN en mode Interpolation != sec classique");
        ThemeManager.StopThemeTransition();
        ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
        ThemeManager.ThemeWaveDuration = -5;
        ThemeManager.ApplyTheme("Light");
        ctx.Verifier(ThemeManager.IsThemeWaveInProgress,
            "ANIM-31 : durée vague négative != défaut 500 ms");
        ThemeManager.StopThemeTransition();
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(ThemeAide.Ressource(ThemeManager.BackgroundKey),
                ThemeManager.Light.Background),
            "ANIM-31 : état final exact non installé après hostiles");
        ctx.Journal("ANIM-31 : fluidité mesurée, hostiles bornées");
    }
}

// =====================================================================
// Rapport v0.2.0 Samuel (2026-12-18) — corrections librairie :
// aucune animation par défaut/obligatoire, famille focus/glow
// tenue, catalogue visible, adorner borné, durées libres.
// =====================================================================

public sealed class Anim32AucuneParDefaut : ScenarioBase
{
    public override string Id => "ANIM-32";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Aucune animation par défaut : EnableDefaults ne touche que les marqués";
    public override string Controle => "CheckBox/Toggle/Rating/Segmented/Pagination/TagBox/Button";
    public override string Description =>
        "EnableDefaults=true mais aucune propriété d'animation posée : " +
        "bascules, note, segment, page, étiquette = fonctionnels, zéro " +
        "animation, zéro adorner. Un réglage seul (durée) ne marque pas. " +
        "Le contrôle marqué (AnimationEnabled=true) joue sa signature.";
    public override long SeuilLentMs => 9000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        AnimationManager.EnableDefaults = true;
        var coche = new CheckBoxCustom { Content = "Sans propriété" };
        var bascule = new ToggleSwitchCustom { Content = "Sans propriété" };
        var note = new RatingCustom { Maximum = 5, Value = 1, Width = 220 };
        var segmente = new SegmentedControlCustom { Width = 360 };
        segmente.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        var pagination = new PaginationCustom { TotalPages = 10, CurrentPage = 3 };
        var etiquettes = new TagBoxCustom { Width = 420 };
        var reglageSeul = new CheckBoxCustom { Content = "Durée seule" };
        Animations.SetAnimationDuration(reglageSeul, 900);
        var controles = new FrameworkElement[]
            { coche, bascule, note, segmente, pagination, etiquettes, reglageSeul };
        var panneau = new StackPanel();
        foreach (FrameworkElement c in controles) panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        coche.IsChecked = true;
        bascule.IsChecked = true;
        note.Value = 4;
        segmente.SelectedIndex = 2;
        pagination.CurrentPage = 6;
        etiquettes.TryAddTag("alpha");
        reglageSeul.IsChecked = true;
        await ctx.AttendreAsync(450);
        ctx.Verifier(coche.IsChecked == true && bascule.IsChecked == true
            && Math.Abs(note.Value - 4) < 0.001 && segmente.SelectedIndex == 2
            && pagination.CurrentPage == 6 && reglageSeul.IsChecked == true,
            "ANIM-32 : états fonctionnels cassés sans propriété");
        foreach (FrameworkElement c in controles)
        {
            ctx.Verifier(!AnimationManager.IsAnimating(c),
                $"ANIM-32 : {c.GetType().Name} animé sans propriété volontaire (EnableDefaults allumé)");
            ctx.Verifier(AnimAide.Adorners(c) == 0,
                $"ANIM-32 : adorner sur {c.GetType().Name} sans propriété volontaire");
        }
        // Marqué volontairement : la signature joue, global allumé.
        var marque = new CheckBoxCustom { Content = "Marqué" };
        Animations.SetAnimationEnabled(marque, true);
        Animations.SetEntranceAnimation(marque, "None");
        Animations.SetAnimationDuration(marque, 900);
        panneau.Children.Add(marque);
        await ctx.PomperAsync();
        marque.IsChecked = true;
        bool joue = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(marque) || AnimAide.Adorners(marque) > 0, 1500);
        ctx.Verifier(joue, "ANIM-32 : contrôle marqué sans signature sous EnableDefaults");
        AnimationManager.Stop(marque);
        ctx.Journal("ANIM-32 : sans propriété = rien, marqué = signature");
    }
}

public sealed class Anim33FocusTenuCatalogue : ScenarioBase
{
    public override string Id => "ANIM-33";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "FocusAnimation/FieldFocus/Glow/Ring/Underline/Brighten tenus, Droplet/Tilt/Flip visibles";
    public override string Controle => "TextBox/Button";
    public override string Description =>
        "Chaque effet focus posé volontairement reste visible (adorner " +
        "tenu) plus de 600 ms focus dedans, retiré à la perte de focus. " +
        "Droplet sur bouton joue son repli, Tilt ponctuel cisaille, " +
        "Flip tourne au-delà de 180 degrés en vol.";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var panneau = new StackPanel();
        var champs = new List<TextBoxCustom>();
        foreach (string nom in new[] { "Glow", "Ring", "Underline", "Brighten", "FieldFocus" })
        {
            var champ = new TextBoxCustom { Width = 320, Text = nom };
            Animations.SetFocusAnimation(champ, nom);
            Animations.SetAnimationDuration(champ, 300);
            champs.Add(champ);
            panneau.Children.Add(champ);
        }
        var bouton = new ButtonCustom { Content = "Catalogue", Width = 220, Height = 46 };
        Animations.SetAnimationDuration(bouton, 900);
        panneau.Children.Add(bouton);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        foreach (TextBoxCustom champ in champs)
        {
            champ.Focus();
            await ctx.PomperAsync();
            bool tenu = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.Adorners(champ) > 0, 1200);
            ctx.Verifier(tenu,
                $"ANIM-33 : {Animations.GetFocusAnimation(champ)} sans adorner au focus");
            await ctx.AttendreAsync(650);
            ctx.Verifier(AnimAide.Adorners(champ) > 0,
                $"ANIM-33 : {Animations.GetFocusAnimation(champ)} disparu focus encore dedans (éclair)");
        }
        bouton.Focus();
        await ctx.PomperAsync();
        foreach (TextBoxCustom champ in champs)
            ctx.Verifier(AnimAide.Adorners(champ) == 0,
                $"ANIM-33 : adorner {Animations.GetFocusAnimation(champ)} survivant après perte de focus");
        ctx.Verifier(AnimationManager.Play(bouton, "Droplet"), "ANIM-33 : Droplet refusé");
        bool goutte = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(bouton), 1000);
        ctx.Verifier(goutte, "ANIM-33 : Droplet sur bouton sans repli visible");
        AnimationManager.Stop(bouton);
        ctx.Verifier(AnimationManager.Play(bouton, "Tilt"), "ANIM-33 : Tilt refusé");
        await ctx.AttendreAsync(350);
        double cisaillement = bouton.RenderTransform is TransformGroup g
            ? g.Children.OfType<SkewTransform>().FirstOrDefault()?.AngleX ?? 0 : 0;
        ctx.Journal($"ANIM-33 : cisaillement Tilt en vol = {cisaillement:F2}");
        ctx.Verifier(Math.Abs(cisaillement) > 0.5, "ANIM-33 : Tilt ponctuel sans cisaillement mesurable");
        AnimationManager.Stop(bouton);
        ctx.Verifier(AnimationManager.Play(bouton, "Flip"), "ANIM-33 : Flip refusé");
        double angleMax = 0;
        for (int i = 0; i < 40 && AnimationManager.IsAnimating(bouton); i++)
        {
            await ctx.AttendreAsync(60);
            if (bouton.RenderTransform is TransformGroup groupe)
                angleMax = Math.Max(angleMax,
                    groupe.Children.OfType<RotateTransform>().FirstOrDefault()?.Angle ?? 0);
        }
        ctx.Journal($"ANIM-33 : angle Flip max échantillonné = {angleMax:F0}");
        ctx.Verifier(angleMax > 180, "ANIM-33 : Flip ne fait pas son tour complet 360");
        AnimationManager.Stop(bouton);
    }
}

public sealed class Anim34EasingTaillesCouleurs : ScenarioBase
{
    public override string Id => "ANIM-34";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "AnimationEasing visible, Ripple anneau, LiquidWave FillBrush, reflet étroit";
    public override string Controle => "Button/ProgressBar/Card";
    public override string Description =>
        "Même Pop en Linear vs EaseIn vs Bounce : échelles mesurées " +
        "différentes à mi-course. Ripple = remplissage teinté + anneau franc (v0.2.6), " +
        "rayon contenu. LiquidWave suit FillBrush rouge, rayures " +
        "bornées. Reflet TiltShine étroit et borné à la hauteur.";
    public override long SeuilLentMs => 12000;

    private static IEnumerable<Visual> Descendants(Visual racine)
    {
        int n = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < n; i++)
        {
            var enfant = (Visual)VisualTreeHelper.GetChild(racine, i);
            yield return enfant;
            foreach (Visual d in Descendants(enfant)) yield return d;
        }
    }

    private static List<Visual> VisuelsAdorners(FrameworkElement e)
    {
        var liste = new List<Visual>();
        Adorner[]? adorners = AdornerLayer.GetAdornerLayer(e)?.GetAdorners(e);
        if (adorners != null)
            foreach (Adorner a in adorners)
                liste.AddRange(Descendants(a));
        return liste;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Easing", Width = 220, Height = 46 };
        var barre = new ProgressBarCustom
        {
            Width = 320, Height = 22, Minimum = 0, Maximum = 100, Value = 60,
            FillBrush = new SolidColorBrush(Colors.Red)
        };
        var carte = new CardCustom { Content = "Reflet", Width = 280, Height = 110 };
        var panneau = new StackPanel();
        panneau.Children.Add(bouton); panneau.Children.Add(barre); panneau.Children.Add(carte);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        var echelles = new Dictionary<string, double>();
        foreach (string courbe in new[] { "Linear", "EaseIn", "Bounce" })
        {
            Animations.SetAnimationDuration(bouton, 1200);
            Animations.SetAnimationEasing(bouton, courbe);
            ctx.Verifier(AnimationManager.Play(bouton, "Pop"), $"ANIM-34 : Pop {courbe} refusé");
            await ctx.AttendreAsync(430);
            echelles[courbe] = AnimAide.EchelleX(bouton);
            AnimationManager.Stop(bouton);
            await ctx.PomperAsync();
        }
        ctx.Journal($"ANIM-34 : échelles Pop à ~430 ms Linear={echelles["Linear"]:F4} " +
            $"EaseIn={echelles["EaseIn"]:F4} Bounce={echelles["Bounce"]:F4}");
        ctx.Verifier(Math.Abs(echelles["Linear"] - echelles["EaseIn"]) > 0.01,
            "ANIM-34 : Linear et EaseIn indiscernables");
        ctx.Verifier(Math.Abs(echelles["Bounce"] - echelles["Linear"]) > 0.005
            || Math.Abs(echelles["Bounce"] - echelles["EaseIn"]) > 0.005,
            "ANIM-34 : Bounce indiscernable des autres courbes");

        Animations.SetAnimationDuration(bouton, 1200);
        Animations.SetAnimationEasing(bouton, "EaseOut");
        ctx.Verifier(AnimationManager.Play(bouton, "Ripple", new Point(110, 23)),
            "ANIM-34 : Ripple refusé");
        await ctx.PomperAsync();
        var anneaux = VisuelsAdorners(bouton).OfType<System.Windows.Shapes.Ellipse>().ToList();
        ctx.Verifier(anneaux.Count > 0, "ANIM-34 : Ripple sans anneau adorner");
        // v0.2.7 (rapport v0.2.6, Samuel) : Ripple contour par
        // défaut, fond transparent ; le fond coloré/opaque est
        // opt-in via AnimationFillBrush (ANIM-67). Trait franc.
        ctx.Verifier(anneaux.All(a => a.Fill == null && a.Stroke != null
                && a.StrokeThickness >= 3),
            "ANIM-34 : Ripple fond non transparent par défaut ou anneau non franc (rapport v0.2.6)");
        double diagonale = Math.Sqrt(220 * 220 + 46 * 46);
        ctx.Verifier(anneaux.All(a => a.Width < diagonale * 1.3),
            "ANIM-34 : anneau Ripple encore trop gros");
        AnimationManager.Stop(bouton);

        Animations.SetAnimationDuration(barre, 1200);
        ctx.Verifier(AnimationManager.Play(barre, "LiquidWave"), "ANIM-34 : LiquidWave refusé");
        await ctx.PomperAsync();
        var visuelsBarre = VisuelsAdorners(barre);
        var rayures = visuelsBarre.OfType<System.Windows.Shapes.Rectangle>().ToList();
        ctx.Verifier(rayures.Count > 0, "ANIM-34 : LiquidWave sans rayures");
        ctx.Verifier(rayures.All(r => r.Height <= barre.ActualHeight * 1.6),
            "ANIM-34 : rayures LiquidWave encore trop grosses");
        bool rouge = visuelsBarre.OfType<System.Windows.Shapes.Shape>().Any(f =>
            (f.Fill as SolidColorBrush)?.Color is Color c && c.R > 200 && c.G < 80 && c.B < 80);
        ctx.Verifier(rouge, "ANIM-34 : LiquidWave ne suit pas FillBrush (rouge absent)");
        AnimationManager.Stop(barre);

        Animations.SetAnimationDuration(carte, 1200);
        ctx.Verifier(AnimationManager.Play(carte, "TiltShine"), "ANIM-34 : TiltShine refusé");
        await ctx.PomperAsync();
        var reflets = VisuelsAdorners(carte).OfType<System.Windows.Shapes.Rectangle>().ToList();
        ctx.Verifier(reflets.Count > 0, "ANIM-34 : TiltShine sans reflet");
        ctx.Verifier(reflets.All(r => r.Width <= carte.ActualWidth * 0.3
            && r.Height <= carte.ActualHeight + 2),
            "ANIM-34 : reflet encore trop grand ou non borné en hauteur");
        AnimationManager.Stop(carte);
        ctx.Journal("ANIM-34 : easing visible, anneau, FillBrush, reflet bornés");
    }
}

public sealed class Anim35DureesThemeLibres : ScenarioBase
{
    public override string Id => "ANIM-35";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "ThemeTransitionDuration 0 = classique, durées plafonnées à 2 s (SEC XAML-07)";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Mode Interpolation + durée 0 : sec classique exact. Vague " +
        "5000 ms plafonnée à 2000 (en cours à 700 ms, finie avant " +
        "3000), vague 120 ms terminée vite, interpolation 6000 ms " +
        "plafonnée de même.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        ThemeManager.ApplyTheme("Light");
        await ctx.PomperAsync();
        ThemeManager.TransitionMode = ThemeTransitionMode.Interpolation;
        ThemeManager.ThemeTransitionDuration = 0;
        ThemeManager.ApplyTheme("Dark");
        ctx.Verifier(!ThemeManager.IsThemeTransitionInProgress,
            "ANIM-35 : durée 0 en mode Interpolation a animé (classique sec attendu)");
        ctx.Verifier(ReferenceEquals(ThemeAide.Ressource(ThemeManager.BackgroundKey),
                ThemeManager.Dark.Background),
            "ANIM-35 : durée 0 non sèche exacte");
        ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
        ThemeManager.ThemeWaveDuration = 5000;
        ThemeManager.ApplyTheme("Light");
        ctx.Verifier(ThemeManager.IsThemeWaveInProgress, "ANIM-35 : vague lente non démarrée");
        await ctx.AttendreAsync(700);
        ctx.Verifier(ThemeManager.IsThemeWaveInProgress,
            "ANIM-35 : vague plafonnée terminée avant 700 ms");
        bool plafonnee = await ThemeAide.AttendreFinTransition(ctx, 2500);
        ctx.Verifier(plafonnee,
            "ANIM-35 : vague 5000 ms non plafonnée à 2 s (capture survivante)");
        ThemeManager.StopThemeTransition();
        await ctx.PomperAsync();
        ThemeManager.ThemeWaveDuration = 120;
        ThemeManager.ApplyTheme("Dark");
        bool vite = await ThemeAide.AttendreFinTransition(ctx, 2500);
        ctx.Verifier(vite, "ANIM-35 : vague 120 ms non terminée vite (plancher imposé ?)");
        ThemeManager.TransitionMode = ThemeTransitionMode.Interpolation;
        ThemeManager.ThemeTransitionDuration = 6000;
        ThemeManager.ApplyTheme("Light");
        ctx.Journal($"ANIM-35 diag interpolation : enCours={ThemeManager.IsThemeTransitionInProgress} repli=[{ThemeAide.Diagnostic("DiagnosticLastFallback")}] images={ThemeAide.Diagnostic("DiagnosticInterpolationFrames")}");
        var chronoInterp = System.Diagnostics.Stopwatch.StartNew();
        await ctx.AttendreAsync(500);
        chronoInterp.Stop();
        ctx.Journal($"ANIM-35 diag +500 ms : ecoule={chronoInterp.ElapsedMilliseconds} ms enCours={ThemeManager.IsThemeTransitionInProgress} repli=[{ThemeAide.Diagnostic("DiagnosticLastFallback")}] images={ThemeAide.Diagnostic("DiagnosticInterpolationFrames")} installations={ThemeAide.Diagnostic("DiagnosticInterpolationInstallations")}");
        // Pompe Background affamée par les installations
        // d'images (CI 444 : 75 images) : l'attente réelle
        // peut dépasser le plafond 2 s, la transition est
        // alors finie légitimement. Le verdict prouve le
        // plafond, pas la ponctualité de l'hôte.
        ctx.Verifier(ThemeManager.IsThemeTransitionInProgress
                || chronoInterp.ElapsedMilliseconds >= 1800,
            "ANIM-35 : interpolation plafonnée terminée avant 500 ms");
        bool interpPlafonnee = await ThemeAide.AttendreFinTransition(ctx, 2500);
        ctx.Verifier(interpPlafonnee,
            "ANIM-35 : interpolation 6000 ms non plafonnée à 2 s");
        ThemeManager.StopThemeTransition();
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(ThemeAide.Ressource(ThemeManager.BackgroundKey),
                ThemeManager.Light.Background),
            "ANIM-35 : état final exact non installé");
        ctx.Journal("ANIM-35 : 0 = classique, plafond 2 s honoré");
    }
}

public sealed class Anim36AdornerBornePopup : ScenarioBase
{
    public override string Id => "ANIM-36";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Adorner borné au contrôle (pas de rectangle néon), PopupUnfold sans adorner";
    public override string Controle => "Button/ComboBox dans ScrollViewer";
    public override string Description =>
        "Glow tenu dans un ScrollViewer : l'adorner mesure la taille " +
        "du bouton, pas celle de l'écran. ComboBox marqué " +
        "StateChanged=PopupUnfold ouvert : dépliage sans aucun " +
        "adorner rectangle parasite.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Glow borné", Width = 220, Height = 46 };
        Animations.SetFocusAnimation(bouton, "Glow");
        Animations.SetAnimationDuration(bouton, 300);
        var combo = new ComboBoxCustom { Width = 280 };
        combo.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        Animations.SetStateChangedAnimation(combo, "PopupUnfold");
        Animations.SetAnimationDuration(combo, 900);
        var contenu = new StackPanel { Height = 1600 };
        contenu.Children.Add(bouton);
        contenu.Children.Add(combo);
        var defilement = new ScrollViewer { Height = 320, Content = contenu };
        ctx.Zone.Children.Add(defilement);
        await ctx.PomperAsync();
        defilement.UpdateLayout();
        await ctx.PomperAsync();
        bouton.Focus();
        bool tenu = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(bouton) > 0, 1200);
        ctx.Verifier(tenu, "ANIM-36 : Glow tenu absent");
        Adorner[]? adorners = AdornerLayer.GetAdornerLayer(bouton)?.GetAdorners(bouton);
        ctx.Verifier(adorners != null && adorners.Length > 0, "ANIM-36 : adorner Glow introuvable");
        foreach (Adorner adorner in adorners!)
        {
            ctx.Journal($"ANIM-36 : adorner {adorner.DesiredSize.Width:F0}x" +
                $"{adorner.DesiredSize.Height:F0}, bouton {bouton.ActualWidth:F0}x{bouton.ActualHeight:F0}");
            ctx.Verifier(adorner.DesiredSize.Width <= bouton.ActualWidth + 12
                && adorner.DesiredSize.Height <= bouton.ActualHeight + 12,
                "ANIM-36 : adorner plus grand que le contrôle (rectangle parasite)");
        }
        combo.IsDropDownOpen = true;
        bool deplie = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(combo), 2000);
        ctx.Verifier(combo.IsDropDownOpen, "ANIM-36 : ComboBox non ouvert");
        ctx.Verifier(deplie, "ANIM-36 : PopupUnfold non joué à l'ouverture");
        ctx.Verifier(AnimAide.Adorners(combo) == 0,
            "ANIM-36 : adorner rectangle parasite sur PopupUnfold");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        AnimationManager.Stop(combo);
        ctx.Journal("ANIM-36 : adorner borné, popup sans rectangle");
    }
}


// =====================================================================
// Scénarios ANIM-37..48 (v0.2.2, rapport v0.2.1 Samuel) — preuves
// des correctifs : halo dans la boîte, LiquidWave/CometTrail suivis,
// tenus survol+focus simultanés, ScrollViewer/Divider, Entrance
// visible, Tilt convergent, CheckDraw linéaire, PopupUnfold sans
// spawn, PillSlide borné + TagPop nouveau tag, Ripple/RippleOut,
// contrôles lot B (FilePicker/CheckBox/RadioButton/Expander/
// ListBox/TiltShine tenu). Assertions structurelles déterministes
// (géométrie d'adorner, clip, échelles) plutôt que pixels.
// =====================================================================

public sealed class Anim37HaloDansBoite : ScenarioBase
{
    public override string Id => "ANIM-37";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Ring/FieldFocus dans la boîte, Glow doux sans fond, RadioRing non coupé";
    public override string Controle => "TextBox/RadioButton";
    public override string Description =>
        "Focus Ring : bordure Margin=1 dans le contrôle (avant Margin=-4 " +
        "coupée par le clip). Glow : aucun fond, clip élargi fini de 16. " +
        "FieldFocus : anneau contour seul (v0.2.5, sans fond ni " +
        "soulignement). RadioRing : clip " +
        "élargi, anneau non coupé par la boîte de collision.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var panneau = new StackPanel();
        var champs = new Dictionary<string, TextBoxCustom>();
        foreach (string nom in new[] { "Ring", "Glow", "FieldFocus" })
        {
            var champ = new TextBoxCustom { Width = 320, Height = 42, Text = nom };
            Animations.SetFocusAnimation(champ, nom);
            Animations.SetAnimationDuration(champ, 300);
            champs[nom] = champ;
            panneau.Children.Add(champ);
        }
        var radio = new RadioButtonCustom { Content = "Radio" };
        Animations.SetStateChangedAnimation(radio, "RadioRing");
        Animations.SetAnimationDuration(radio, 1200);
        panneau.Children.Add(radio);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        champs["Ring"].Focus();
        await ctx.PomperAsync();
        var bordRing = AnimAide.DescendantsAdorners(champs["Ring"])
            .OfType<Border>().FirstOrDefault();
        ctx.Verifier(bordRing != null, "ANIM-37 : bordure Ring absente au focus");
        ctx.Verifier(bordRing!.Margin.Left >= 0 && bordRing.BorderThickness.Left >= 2,
            $"ANIM-37 : Ring hors boîte (Margin={bordRing.Margin.Left}) — coupé par le clip");

        champs["Glow"].Focus();
        await ctx.PomperAsync();
        var bordGlow = AnimAide.DescendantsAdorners(champs["Glow"])
            .OfType<Border>().FirstOrDefault();
        ctx.Verifier(bordGlow != null, "ANIM-37 : bordure Glow absente au focus");
        ctx.Verifier(bordGlow!.Background == null,
            "ANIM-37 : Glow avec fond plein (rectangle néon)");
        Rect clipGlow = AnimAide.ClipAdorner(champs["Glow"]);
        ctx.Journal($"ANIM-37 : clip Glow = {clipGlow}");
        ctx.Verifier(clipGlow.X <= -8 && clipGlow.Width <= champs["Glow"].ActualWidth + 40,
            "ANIM-37 : clip Glow non élargi ou non borné");

        champs["FieldFocus"].Focus();
        await ctx.PomperAsync();
        var barre = AnimAide.DescendantsAdorners(champs["FieldFocus"])
            .OfType<System.Windows.Shapes.Rectangle>().FirstOrDefault();
        ctx.Verifier(barre == null,
            "ANIM-37 : soulignement FieldFocus survivant (v0.2.5 : anneau seul)");
        var bordField = AnimAide.DescendantsAdorners(champs["FieldFocus"])
            .OfType<Border>().FirstOrDefault();
        ctx.Verifier(bordField != null && bordField.Margin.Left >= 0,
            "ANIM-37 : anneau FieldFocus hors boîte");

        radio.IsChecked = true;
        bool anneau = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(radio) > 0, 1500);
        ctx.Verifier(anneau, "ANIM-37 : RadioRing sans adorner");
        await ctx.PomperAsync(); // arrange adorner avant lecture du clip (CI 392)
        Rect clipRadio = AnimAide.ClipAdorner(radio);
        ctx.Journal($"ANIM-37 : clip RadioRing = {clipRadio}, radio {radio.ActualWidth:F0}x{radio.ActualHeight:F0}");
        ctx.Verifier(clipRadio.X < 0,
            "ANIM-37 : RadioRing coupé par la boîte (clip non élargi)");
        AnimationManager.Stop(radio);
        ctx.Journal("ANIM-37 : halo dans la boîte, Glow sans fond, RadioRing libre");
    }
}

public sealed class Anim38LiquidWaveSuivi : ScenarioBase
{
    public override string Id => "ANIM-38";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "LiquidWave : rayures sur la couleur seulement, tête suivie, adorner unique";
    public override string Controle => "ProgressBar";
    public override string Description =>
        "Valeur 35->80->20 pendant l'effet : un seul adorner réutilisé, " +
        "clip des rayures = partie couleur (hauteur BarHeight, largeur " +
        "du remplissage), tête collée au bout réel à chaque pas.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var barre = new ProgressBarCustom
        {
            Width = 420, Height = 24, Minimum = 0, Maximum = 100, Value = 35
        };
        Animations.SetStateChangedAnimation(barre, "LiquidWave");
        Animations.SetAnimationDuration(barre, 2000);
        ctx.Zone.Children.Add(barre);
        await ctx.PomperAsync();
        barre.UpdateLayout();
        await ctx.PomperAsync();

        Adorner? adornerInitial = null;
        foreach (double valeur in new[] { 50.0, 80.0, 20.0 })
        {
            barre.Value = valeur;
            await ctx.AttendreAsync(160);
            ctx.Verifier(AnimAide.Adorners(barre) == 1,
                $"ANIM-38 : {AnimAide.Adorners(barre)} adorners à Value={valeur} (unique attendu)");
            Adorner adorner = AdornerLayer.GetAdornerLayer(barre)!.GetAdorners(barre)![0];
            adornerInitial ??= adorner;
            ctx.Verifier(ReferenceEquals(adornerInitial, adorner),
                "ANIM-38 : adorner remplacé pendant le glissement (empilement)");
            FrameworkElement? remplissage = AnimAide.Partie(barre, "PART_FillBorder");
            FrameworkElement? piste = AnimAide.Partie(barre, "PART_TrackBorder");
            var groupe = AnimAide.DescendantsAdorners(barre)
                .OfType<Canvas>().FirstOrDefault(c => c.Clip is RectangleGeometry);
            ctx.Verifier(groupe?.Clip is RectangleGeometry,
                "ANIM-38 : rayures sans clip à la partie couleur");
            Rect clip = ((RectangleGeometry)groupe!.Clip!).Rect;
            double bout = remplissage?.ActualWidth ?? 0;
            double barH = piste?.ActualHeight ?? barre.BarHeight;
            ctx.Journal($"ANIM-38 : Value={valeur} clip={clip} bout={bout:F1} barH={barH:F1}");
            ctx.Verifier(Math.Abs(clip.Height - barH) <= 1.5,
                $"ANIM-38 : rayures hauteur {clip.Height:F1} != BarHeight {barH:F1} (dépassement)");
            ctx.Verifier(Math.Abs(clip.Width - bout) <= 3,
                $"ANIM-38 : rayures largeur {clip.Width:F1} != remplissage {bout:F1} (piste vide traversée)");
            var tete = AnimAide.DescendantsAdorners(barre)
                .OfType<System.Windows.Shapes.Ellipse>().FirstOrDefault();
            ctx.Verifier(tete != null, "ANIM-38 : tête liquide absente");
            double centreTete = AnimAide.CentreEllipse(tete!).X;
            ctx.Verifier(Math.Abs(centreTete - bout) <= 3,
                $"ANIM-38 : tête à {centreTete:F1}, bout réel {bout:F1} (ancienne position)");
        }
        AnimationManager.Stop(barre);
        ctx.Journal("ANIM-38 : LiquidWave borné à la couleur, tête suivie");
    }
}

public sealed class Anim39TenusSimultanes : ScenarioBase
{
    public override string Id => "ANIM-39";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Survol + focus tenus simultanés, focus composite FilePicker";
    public override string Controle => "TextBox/FilePicker";
    public override string Description =>
        "Défauts actifs (Brighten survol + FieldFocus focus) : deux " +
        "adorners tenus coexistent, le départ de la souris garde " +
        "FieldFocus. FilePicker : focus champ -> bouton interne garde " +
        "l'effet, sortie réelle le retire.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var champ = new TextBoxCustom { Width = 320, Height = 42, Text = "Champ" };
        Animations.SetAnimationEnabled(champ, true);
        Animations.SetEntranceAnimation(champ, "None");
        Animations.SetAnimationDuration(champ, 300);
        var picker = new FilePickerCustom { Width = 420 };
        Animations.SetFocusAnimation(picker, "FieldFocus");
        Animations.SetAnimationDuration(picker, 300);
        var panneau = new StackPanel();
        panneau.Children.Add(champ);
        panneau.Children.Add(picker);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        champ.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(AnimAide.Adorners(champ) >= 1,
            "ANIM-39 : FieldFocus absent au focus (défauts actifs)");
        champ.RaiseEvent(new System.Windows.Input.MouseEventArgs(
            System.Windows.Input.Mouse.PrimaryDevice, 0)
            { RoutedEvent = System.Windows.Input.Mouse.MouseEnterEvent });
        await ctx.PomperAsync();
        ctx.Journal($"ANIM-39 : adorners focus+survol = {AnimAide.Adorners(champ)}");
        ctx.Verifier(AnimAide.Adorners(champ) >= 2,
            "ANIM-39 : Brighten de survol a écrasé FieldFocus (un seul emplacement)");
        champ.RaiseEvent(new System.Windows.Input.MouseEventArgs(
            System.Windows.Input.Mouse.PrimaryDevice, 0)
            { RoutedEvent = System.Windows.Input.Mouse.MouseLeaveEvent });
        await ctx.PomperAsync();
        ctx.Verifier(AnimAide.Adorners(champ) >= 1,
            "ANIM-39 : FieldFocus perdu au départ de la souris, focus encore dedans");
        picker.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(AnimAide.Adorners(champ) == 0,
            "ANIM-39 : adorner champ survivant après perte de focus réelle");

        FrameworkElement? champPicker = AnimAide.Partie(picker, "PART_PathTextBox");
        FrameworkElement? boutonPicker = AnimAide.Partie(picker, "PART_BrowseButton");
        ctx.Verifier(champPicker != null && boutonPicker != null,
            "ANIM-39 : parties FilePicker introuvables");
        champPicker!.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(AnimAide.Adorners(picker) >= 1,
            "ANIM-39 : FieldFocus FilePicker absent (champ interne)");
        boutonPicker!.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(AnimAide.Adorners(picker) >= 1,
            "ANIM-39 : FieldFocus tué par le déplacement interne champ->bouton");
        champ.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(AnimAide.Adorners(picker) == 0,
            "ANIM-39 : adorner FilePicker survivant après sortie du focus");
        ctx.Journal("ANIM-39 : tenus simultanés + focus composite tenus");
    }
}

public sealed class Anim40ScrollDivider : ScenarioBase
{
    public override string Id => "ANIM-40";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "ScrollViewer ThumbGrow au défilement, Divider trait qui se dessine";
    public override string Controle => "ScrollViewer/Divider";
    public override string Description =>
        "Défilement réel : pouce vertical ScaleX > 1.05 en vol, retour " +
        "à 1. Divider SlideIn : ScaleX du trait échantillonné entre " +
        "0.05 et 0.95 en vol (le trait se dessine depuis le centre).";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var contenu = new StackPanel();
        for (int i = 0; i < 30; i++)
            contenu.Children.Add(new TextBlock { Text = $"Ligne {i}", Margin = new Thickness(8) });
        var defilement = new ScrollViewerCustom
        {
            Width = 420, Height = 160, Content = contenu,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Animations.SetStateChangedAnimation(defilement, "ThumbGrow");
        Animations.SetAnimationDuration(defilement, 1200);
        var separateur = new DividerCustom { Width = 420 };
        Animations.SetEntranceAnimation(separateur, "SlideIn");
        Animations.SetAnimationDuration(separateur, 1200);
        var panneau = new StackPanel();
        panneau.Children.Add(defilement);
        panneau.Children.Add(separateur);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        defilement.ScrollToVerticalOffset(200);
        double echelleMax = 1;
        for (int i = 0; i < 25; i++)
        {
            await ctx.AttendreAsync(40);
            FrameworkElement? barreV = AnimAide.Partie(defilement, "PART_VerticalScrollBar");
            FrameworkElement? pouce = barreV != null
                ? AnimAide.Partie(barreV, "thumbBorder") : null;
            if (pouce?.RenderTransform is TransformGroup g)
                echelleMax = Math.Max(echelleMax,
                    g.Children.OfType<ScaleTransform>().FirstOrDefault()?.ScaleX ?? 1);
        }
        ctx.Journal($"ANIM-40 : pouce vertical ScaleX max = {echelleMax:F3}");
        ctx.Verifier(echelleMax > 1.05,
            "ANIM-40 : ThumbGrow absent au défilement (ScrollViewer sec)");

        ctx.Verifier(AnimationManager.Play(separateur, "SlideIn"),
            "ANIM-40 : SlideIn Divider refusé");
        double echelleTrait = 1;
        bool enVol = false;
        for (int i = 0; i < 25 && !enVol; i++)
        {
            await ctx.AttendreAsync(40);
            FrameworkElement? trait = AnimAide.Partie(separateur, "PART_Line");
            if (trait?.RenderTransform is TransformGroup g)
            {
                echelleTrait = g.Children.OfType<ScaleTransform>()
                    .FirstOrDefault()?.ScaleX ?? 1;
                enVol = echelleTrait > 0.05 && echelleTrait < 0.95;
            }
        }
        ctx.Journal($"ANIM-40 : trait Divider ScaleX en vol = {echelleTrait:F3}");
        ctx.Verifier(enVol, "ANIM-40 : trait Divider ne se dessine pas (SlideIn générique)");
        AnimationManager.Stop(defilement);
        AnimationManager.Stop(separateur);
    }
}

public sealed class Anim41EntranceVisible : ScenarioBase
{
    public override string Id => "ANIM-41";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Entrance différée jusqu'à visible, aucun flash";
    public override string Controle => "Button dans panneau Collapsed";
    public override string Description =>
        "Entrance=FadeUp dans un panneau Collapsed : opacité 0 tant " +
        "que caché (masque posé à l'attachement), fondu à la première " +
        "visibilité, opacité finale restaurée à 1.";
    public override long SeuilLentMs => 8000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Entrée", Width = 220, Height = 44 };
        Animations.SetEntranceAnimation(bouton, "FadeUp");
        Animations.SetAnimationDuration(bouton, 1200);
        var panneau = new StackPanel { Visibility = Visibility.Collapsed };
        panneau.Children.Add(bouton);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(300);
        ctx.Verifier(bouton.Opacity < 0.05,
            $"ANIM-41 : flash avant visibilité (opacité {bouton.Opacity:F2} panneau caché)");
        panneau.Visibility = Visibility.Visible;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(120);
        ctx.Journal($"ANIM-41 : opacité après affichage = {bouton.Opacity:F2}");
        ctx.Verifier(bouton.Opacity < 0.9,
            "ANIM-41 : Entrance déjà finie à l'affichage (jouée hors écran)");
        bool fini = await AnimAide.AttendreCondition(ctx,
            () => Math.Abs(bouton.Opacity - 1) < 0.01, 3000);
        ctx.Verifier(fini, "ANIM-41 : opacité finale non restaurée à 1");
        ctx.Journal("ANIM-41 : Entrance à la visibilité, sans flash");
    }
}

public sealed class Anim42TiltConvergence : ScenarioBase
{
    public override string Id => "ANIM-42";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Tilt converge sans MouseMove, retour identité au départ";
    public override string Controle => "Card";
    public override string Description =>
        "Curseur au bord droit de la carte, un MouseMove, puis plus " +
        "aucun événement : le cisaillement converge vers la cible par " +
        "image (avant : figé à 45 % du premier pas). MouseLeave : " +
        "retour à l'identité.";
    public override long SeuilLentMs => 10000;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointEcran point);
    private struct PointEcran { public int X; public int Y; }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var carte = new CardCustom { Content = "Tilt", Width = 320, Height = 140 };
        Animations.SetHoverAnimation(carte, "Tilt");
        ctx.Zone.Children.Add(carte);
        await ctx.PomperAsync();
        carte.UpdateLayout();
        await ctx.PomperAsync();
        GetCursorPos(out PointEcran curseurInitial);
        try
        {
            Point ecran = carte.PointToScreen(
                new Point(carte.ActualWidth * 0.92, carte.ActualHeight / 2));
            SetCursorPos((int)Math.Round(ecran.X), (int)Math.Round(ecran.Y));
            await ctx.AttendreAsync(150);
            carte.RaiseEvent(new System.Windows.Input.MouseEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, 0)
                { RoutedEvent = System.Windows.Input.Mouse.MouseEnterEvent });
            carte.RaiseEvent(new System.Windows.Input.MouseEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, 0)
                { RoutedEvent = System.Windows.Input.Mouse.MouseMoveEvent });
            // Plus aucun événement : la convergence doit continuer
            // par image jusqu'à la cible (rx ~0.42, SkewX ~1.7).
            await ctx.AttendreAsync(600);
            double cisaillement = carte.RenderTransform is TransformGroup g
                ? g.Children.OfType<SkewTransform>().FirstOrDefault()?.AngleX ?? 0 : 0;
            double echelleX = AnimAide.EchelleX(carte);
            ctx.Journal($"ANIM-42 : SkewX convergé = {cisaillement:F2}, ScaleX = {echelleX:F3}");
            ctx.Verifier(cisaillement > 1.0,
                "ANIM-42 : Tilt figé avant la cible (lissage par MouseMove)");
            SetCursorPos(curseurInitial.X, curseurInitial.Y);
            carte.RaiseEvent(new System.Windows.Input.MouseEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, 0)
                { RoutedEvent = System.Windows.Input.Mouse.MouseLeaveEvent });
            bool retour = await AnimAide.AttendreCondition(ctx, () =>
            {
                double s = carte.RenderTransform is TransformGroup gg
                    ? gg.Children.OfType<SkewTransform>().FirstOrDefault()?.AngleX ?? 0 : 0;
                return Math.Abs(s) < 0.05;
            }, 2500);
            ctx.Verifier(retour, "ANIM-42 : pas de retour identité après MouseLeave");
        }
        finally
        {
            SetCursorPos(curseurInitial.X, curseurInitial.Y);
            AnimationManager.Stop(carte);
        }
        ctx.Journal("ANIM-42 : Tilt convergent par image");
    }
}

public sealed class Anim43CheckDrawLineaire : ScenarioBase
{
    public override string Id => "ANIM-43";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "CheckDraw linéaire, case immobile au décochage";
    public override string Controle => "CheckBox";
    public override string Description =>
        "Cochage : StrokeDashOffset à mi-durée ≈ dash/2 (linéaire, " +
        "avant ~87 % du tracé en moitié du temps). Décochage : " +
        "position X de la case constante, échelle de la case < 0.97 " +
        "en vol (avant : rebond de toute la ligne vers la droite).";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var coche = new CheckBoxCustom
        {
            Content = "Libellé volontairement long pour la ligne complète"
        };
        Animations.SetStateChangedAnimation(coche, "CheckDraw");
        Animations.SetAnimationDuration(coche, 1200);
        ctx.Zone.Children.Add(coche);
        await ctx.PomperAsync();
        coche.UpdateLayout();
        await ctx.PomperAsync();

        coche.IsChecked = true;
        await ctx.AttendreAsync(900); // ~mi-tracé (durée x1.6 = 1920 ms)
        var chemin = AnimAide.DescendantsAdorners(coche)
            .OfType<System.Windows.Shapes.Path>().FirstOrDefault();
        ctx.Verifier(chemin != null, "ANIM-43 : chemin CheckDraw absent en vol");
        double dash = chemin!.StrokeDashArray.Count > 0 ? chemin.StrokeDashArray[0] : 0;
        double ratio = dash > 0 ? chemin.StrokeDashOffset / dash : 0;
        ctx.Journal($"ANIM-43 : dash={dash:F2} offset={chemin.StrokeDashOffset:F2} ratio={ratio:F2}");
        ctx.Verifier(ratio > 0.3 && ratio < 0.75,
            $"ANIM-43 : tracé non linéaire (ratio {ratio:F2} à mi-durée)");
        await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(coche) == 0, 2500);

        FrameworkElement? boite = AnimAide.Partie(coche, "PART_CheckBoxBorder");
        ctx.Verifier(boite != null, "ANIM-43 : PART_CheckBoxBorder introuvable");
        // Centre de la case : l'echelle centree deplace le COIN
        // de (1-0,92)*cote/2 = 0,56, ce n'est pas un rebond.
        double xInitial = boite!.TranslatePoint(
            new Point(boite.ActualWidth / 2, 0), coche).X;
        coche.IsChecked = false;
        double ecartMax = 0;
        double echelleMin = 1;
        for (int i = 0; i < 20; i++)
        {
            await ctx.AttendreAsync(50);
            double x = boite.TranslatePoint(
                new Point(boite.ActualWidth / 2, 0), coche).X;
            ecartMax = Math.Max(ecartMax, Math.Abs(x - xInitial));
            if (boite.RenderTransform is TransformGroup g)
                echelleMin = Math.Min(echelleMin,
                    g.Children.OfType<ScaleTransform>().FirstOrDefault()?.ScaleX ?? 1);
        }
        ctx.Journal($"ANIM-43 : écart X case au décochage = {ecartMax:F2}, échelle min = {echelleMin:F3}");
        ctx.Verifier(ecartMax <= 0.5,
            "ANIM-43 : case déplacée au décochage (rebond droite)");
        ctx.Verifier(echelleMin < 0.97,
            "ANIM-43 : Pop de décochage absent sur la case");
        AnimationManager.Stop(coche);
    }
}

public sealed class Anim44PopupUnfoldSansSpawn : ScenarioBase
{
    public override string Id => "ANIM-44";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "PopupUnfold sans spawn, groupes de transform constants";
    public override string Controle => "ComboBox";
    public override string Description =>
        "Ouverture : opacité de l'enfant popup <= 0.35 dès le premier " +
        "échantillon (état initial synchrone), croissante ensuite. " +
        "5 ouvertures : profondeur du TransformGroup constante.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var combo = new ComboBoxCustom { Width = 300 };
        combo.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        Animations.SetStateChangedAnimation(combo, "PopupUnfold");
        Animations.SetAnimationDuration(combo, 900);
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        combo.UpdateLayout();
        await ctx.PomperAsync();

        int profondeurInitiale = -1;
        for (int cycle = 0; cycle < 5; cycle++)
        {
            combo.IsDropDownOpen = true;
            await ctx.PomperAsync();
            FrameworkElement? popup = AnimAide.Partie(combo, "PART_Popup");
            FrameworkElement? enfant =
                (popup as System.Windows.Controls.Primitives.Popup)?.Child as FrameworkElement;
            ctx.Verifier(enfant != null, "ANIM-44 : enfant popup introuvable");
            if (cycle == 0)
            {
                ctx.Journal($"ANIM-44 : opacité enfant à l'ouverture = {enfant!.Opacity:F2}");
                ctx.Verifier(enfant.Opacity <= 0.35,
                    "ANIM-44 : popup rendu plein avant l'animation (spawn)");
            }
            bool monte = await AnimAide.AttendreCondition(ctx,
                () => enfant!.Opacity > 0.9, 3000);
            ctx.Verifier(monte, "ANIM-44 : opacité popup jamais remontée");
            int profondeur = enfant!.RenderTransform is TransformGroup g
                ? g.Children.Count : 0;
            if (profondeurInitiale < 0) profondeurInitiale = profondeur;
            ctx.Verifier(profondeur == profondeurInitiale,
                $"ANIM-44 : TransformGroup empilé (cycle {cycle}, {profondeur} != {profondeurInitiale})");
            combo.IsDropDownOpen = false;
            await ctx.AttendreAsync(200);
        }
        AnimationManager.Stop(combo);
        ctx.Journal("ANIM-44 : PopupUnfold sans spawn, groupes constants");
    }
}

public sealed class Anim45CometTrailSuivi : ScenarioBase
{
    public override string Id => "ANIM-45";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "CometTrail centré sur le trait, tête suivie";
    public override string Controle => "CircularProgressBar";
    public override string Description =>
        "140x140 RingThickness=8 : centre de tête à rayon vrai 65 du " +
        "centre, angle suivi pendant Value 35->75, adorner unique.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var anneau = new CircularProgressBarCustom
        {
            Width = 140, Height = 140, Minimum = 0, Maximum = 100,
            Value = 35, RingThickness = 8
        };
        Animations.SetStateChangedAnimation(anneau, "CometTrail");
        Animations.SetAnimationDuration(anneau, 2000);
        ctx.Zone.Children.Add(anneau);
        await ctx.PomperAsync();
        anneau.UpdateLayout();
        await ctx.PomperAsync();

        Adorner? adornerInitial = null;
        foreach (double valeur in new[] { 55.0, 75.0 })
        {
            anneau.Value = valeur;
            await ctx.AttendreAsync(200);
            ctx.Verifier(AnimAide.Adorners(anneau) == 1,
                $"ANIM-45 : {AnimAide.Adorners(anneau)} adorners à Value={valeur}");
            Adorner adorner = AdornerLayer.GetAdornerLayer(anneau)!.GetAdorners(anneau)![0];
            adornerInitial ??= adorner;
            ctx.Verifier(ReferenceEquals(adornerInitial, adorner),
                "ANIM-45 : adorner remplacé pendant le glissement");
            var tete = AnimAide.DescendantsAdorners(anneau)
                .OfType<System.Windows.Shapes.Ellipse>().FirstOrDefault();
            ctx.Verifier(tete != null, "ANIM-45 : tête comète absente");
            Point centre = AnimAide.CentreEllipse(tete!);
            double cx = centre.X;
            double cy = centre.Y;
            double distance = Math.Sqrt((cx - 70) * (cx - 70) + (cy - 70) * (cy - 70));
            double angle = Math.Atan2(cy - 70, cx - 70) * 180 / Math.PI;
            double angleAttendu = -90 + valeur / 100 * 360;
            if (angleAttendu > 180) angleAttendu -= 360;
            ctx.Journal($"ANIM-45 : Value={valeur} distance={distance:F1} angle={angle:F0} attendu={angleAttendu:F0}");
            ctx.Verifier(Math.Abs(distance - 65) <= 1.5,
                $"ANIM-45 : tête hors trait (distance {distance:F1}, rayon vrai 65)");
            ctx.Verifier(Math.Abs(angle - angleAttendu) <= 4,
                $"ANIM-45 : tête à l'ancienne position (angle {angle:F0} != {angleAttendu:F0})");
        }
        AnimationManager.Stop(anneau);
        ctx.Journal("ANIM-45 : CometTrail centré et suivi");
    }
}

public sealed class Anim46PillSlideTagPop : ScenarioBase
{
    public override string Id => "ANIM-46";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "PillSlide borné aux extrémités, TagPop sur le nouveau tag";
    public override string Controle => "SegmentedControl/TagBox";
    public override string Description =>
        "Sélection dernier puis premier segment : bord translaté de " +
        "la pastille toujours dans [0, largeur]. TagBox : échelle " +
        "> 1.05 sur la pastille B ajoutée, A à 1.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var segmente = new SegmentedControlCustom { Width = 360 };
        segmente.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        Animations.SetStateChangedAnimation(segmente, "PillSlide");
        Animations.SetAnimationDuration(segmente, 1200);
        var etiquettes = new TagBoxCustom { Width = 420 };
        Animations.SetStateChangedAnimation(etiquettes, "TagPop");
        Animations.SetAnimationDuration(etiquettes, 1200);
        var panneau = new StackPanel();
        panneau.Children.Add(segmente);
        panneau.Children.Add(etiquettes);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        foreach (int index in new[] { 2, 0 })
        {
            segmente.SelectedIndex = index;
            for (int i = 0; i < 16; i++)
            {
                await ctx.AttendreAsync(50);
                FrameworkElement? panneauSegments =
                    AnimAide.Partie(segmente, "PART_SegmentsPanel");
                var segments = new List<FrameworkElement>();
                if (panneauSegments is Panel p)
                    foreach (UIElement enfant in p.Children)
                        if (enfant is FrameworkElement fe) segments.Add(fe);
                if (index >= segments.Count) break;
                FrameworkElement actif = segments[index];
                double decalage = actif.RenderTransform is TransformGroup g
                    ? g.Children.OfType<TranslateTransform>().FirstOrDefault()?.X ?? 0 : 0;
                Point coin;
                try { coin = actif.TranslatePoint(new Point(0, 0), segmente); }
                catch { continue; }
                // TranslatePoint inclut deja le RenderTransform :
                // ajouter decalage comptait double (CI 392, -179).
                ctx.Journal($"ANIM-46 : index {index} coin={coin.X:F0} decalage={decalage:F0}");
                double gauche = coin.X;
                double droite = gauche + actif.ActualWidth;
                ctx.Verifier(gauche >= -2 && droite <= segmente.ActualWidth + 2, // tolérance arrondi/bordure 1px (CI 444 : -1,4)
                    $"ANIM-46 : pastille hors contrôle (index {index}, [{gauche:F0},{droite:F0}] / {segmente.ActualWidth:F0})");
            }
            await AnimAide.AttendreCondition(ctx,
                () => !AnimationManager.IsAnimating(segmente), 2500);
        }

        ctx.Verifier(etiquettes.TryAddTag("A"), "ANIM-46 : TryAddTag A refusé");
        await AnimAide.AttendreCondition(ctx,
            () => !AnimationManager.IsAnimating(etiquettes), 3000);
        AnimationManager.Stop(etiquettes);
        ctx.Verifier(etiquettes.TryAddTag("B"), "ANIM-46 : TryAddTag B refusé");
        double echelleB = 1, echelleA = 1;
        for (int i = 0; i < 20; i++)
        {
            await ctx.AttendreAsync(50);
            FrameworkElement? panneauTags = AnimAide.Partie(etiquettes, "PART_TagsPanel");
            var pastilles = new List<FrameworkElement>();
            if (panneauTags is Panel p)
                foreach (UIElement enfant in p.Children)
                    if (enfant is FrameworkElement fe && fe is not TextBox)
                        pastilles.Add(fe);
            if (pastilles.Count >= 2)
            {
                echelleA = pastilles[0].RenderTransform is TransformGroup ga
                    ? ga.Children.OfType<ScaleTransform>().FirstOrDefault()?.ScaleX ?? 1 : 1;
                echelleB = pastilles[^1].RenderTransform is TransformGroup gb
                    ? gb.Children.OfType<ScaleTransform>().FirstOrDefault()?.ScaleX ?? 1 : 1;
                if (echelleB > 1.05) break;
            }
        }
        ctx.Journal($"ANIM-46 : échelles tags A={echelleA:F3} B={echelleB:F3}");
        ctx.Verifier(echelleB > 1.05, "ANIM-46 : TagPop absent sur le nouveau tag B");
        ctx.Verifier(Math.Abs(echelleA - 1) < 0.03,
            "ANIM-46 : TagPop sur le tag précédent A");
        AnimationManager.Stop(segmente);
        AnimationManager.Stop(etiquettes);
    }
}

public sealed class Anim47RippleOut : ScenarioBase
{
    public override string Id => "ANIM-47";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Ripple borné au bouton, RippleOut propagé borné à son rayon";
    public override string Controle => "Button dans ScrollViewer";
    public override string Description =>
        "Play Ripple : clip = bornes du bouton. Play RippleOut : clip " +
        "élargi hors du bouton mais fini (rayon calculé), même dans " +
        "un ScrollViewer — pas de rectangle plein écran. Adorner " +
        "retiré en fin d'effet.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Onde", Width = 260, Height = 52 };
        Animations.SetAnimationDuration(bouton, 1200);
        var contenu = new StackPanel { Height = 1200 };
        contenu.Children.Add(bouton);
        var defilement = new ScrollViewer { Height = 300, Content = contenu };
        ctx.Zone.Children.Add(defilement);
        await ctx.PomperAsync();
        defilement.UpdateLayout();
        await ctx.PomperAsync();

        ctx.Verifier(AnimationManager.Play(bouton, "Ripple"), "ANIM-47 : Ripple refusé");
        await ctx.PomperAsync();
        Rect clipBorne = AnimAide.ClipAdorner(bouton);
        ctx.Journal($"ANIM-47 : clip Ripple = {clipBorne}");
        ctx.Verifier(clipBorne.X >= -0.5 && clipBorne.Width <= bouton.ActualWidth + 1,
            "ANIM-47 : Ripple déborde du bouton");
        AnimationManager.Stop(bouton);
        await ctx.PomperAsync();

        ctx.Verifier(AnimationManager.Play(bouton, "RippleOut"), "ANIM-47 : RippleOut refusé");
        await ctx.PomperAsync();
        Rect clipPropage = AnimAide.ClipAdorner(bouton);
        ctx.Journal($"ANIM-47 : clip RippleOut = {clipPropage}");
        ctx.Verifier(clipPropage.X < -20 && clipPropage.Width > bouton.ActualWidth + 40,
            "ANIM-47 : RippleOut ne se propage pas hors du bouton");
        ctx.Verifier(clipPropage.Width < bouton.ActualWidth * 3,
            "ANIM-47 : RippleOut non borné (rectangle plein écran en ScrollViewer)");
        bool retire = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(bouton) == 0, 5000);
        ctx.Verifier(retire, "ANIM-47 : adorner RippleOut survivant après l'effet");
        ctx.Journal("ANIM-47 : Ripple borné, RippleOut propagé borné");
    }
}

public sealed class Anim48ControlesLotB : ScenarioBase
{
    public override string Id => "ANIM-48";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "FilePicker éditable, collision contenu, Expander multiligne, ListBox, TiltShine tenu";
    public override string Controle => "FilePicker/CheckBox/RadioButton/Expander/ListBox/Card";
    public override string Description =>
        "FilePicker défaut éditable, IsEditable=False verrouille. " +
        "CheckBox/RadioButton dans StackPanel : largeur = contenu, " +
        "pas la ligne. Expander chaînes longues : hauteur multiligne. " +
        "ListBox sélection = Pop joué. TiltShine : reflet présent " +
        "pendant tout le survol (> 600 ms).";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var picker = new FilePickerCustom { Width = 420 };
        var coche = new CheckBoxCustom { Content = "Case" };
        var radio = new RadioButtonCustom { Content = "Radio" };
        var expander = new ExpanderCustom
        {
            Width = 320, IsExpanded = true,
            Header = "Un en-tête volontairement très long pour vérifier le retour à la ligne",
            Content = "Un contenu en chaîne simple, lui aussi volontairement long : " +
                      "il doit passer à la ligne dans la largeur du contrôle."
        };
        var liste = new ListBoxCustom { Width = 320, Height = 140 };
        liste.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        Animations.SetStateChangedAnimation(liste, "Pop");
        Animations.SetAnimationDuration(liste, 900);
        var carte = new CardCustom { Content = "TiltShine", Width = 320, Height = 120 };
        Animations.SetHoverAnimation(carte, "TiltShine");
        var panneau = new StackPanel { Width = 600 };
        foreach (FrameworkElement c in new FrameworkElement[]
                 { picker, coche, radio, expander, liste, carte })
            panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        FrameworkElement? champPicker = AnimAide.Partie(picker, "PART_PathTextBox");
        ctx.Verifier(champPicker is TextBox, "ANIM-48 : champ FilePicker introuvable");
        ctx.Verifier(picker.IsEditable && !((TextBox)champPicker!).IsReadOnly,
            "ANIM-48 : FilePicker verrouillé par défaut (texte impossible)");
        picker.IsEditable = false;
        await ctx.PomperAsync();
        ctx.Verifier(((TextBox)champPicker!).IsReadOnly,
            "ANIM-48 : IsEditable=False ne verrouille pas");
        picker.IsEditable = true;

        ctx.Journal($"ANIM-48 : largeurs case={coche.ActualWidth:F0} radio={radio.ActualWidth:F0} panneau=600");
        ctx.Verifier(coche.ActualWidth < 300,
            "ANIM-48 : CheckBox pleine ligne (collision toute la largeur)");
        ctx.Verifier(radio.ActualWidth < 300,
            "ANIM-48 : RadioButton pleine ligne (collision toute la largeur)");

        FrameworkElement? contenuExpander = AnimAide.Partie(expander, "PART_ContentPresenter");
        ctx.Verifier(contenuExpander != null, "ANIM-48 : présentateur Expander introuvable");
        ctx.Journal($"ANIM-48 : hauteur contenu Expander = {contenuExpander!.ActualHeight:F0}");
        ctx.Verifier(contenuExpander.ActualHeight > 36,
            "ANIM-48 : contenu Expander chaîne longue sur une ligne (pas multiligne)");

        liste.SelectedIndex = 1;
        bool pop = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(liste), 1500);
        ctx.Verifier(pop, "ANIM-48 : ListBox sans animation à la sélection");
        AnimationManager.Stop(liste);

        carte.RaiseEvent(new System.Windows.Input.MouseEventArgs(
            System.Windows.Input.Mouse.PrimaryDevice, 0)
            { RoutedEvent = System.Windows.Input.Mouse.MouseEnterEvent });
        await ctx.AttendreAsync(800);
        ctx.Verifier(AnimAide.Adorners(carte) >= 1,
            "ANIM-48 : reflet TiltShine disparu pendant le survol (éclair unique)");
        carte.RaiseEvent(new System.Windows.Input.MouseEventArgs(
            System.Windows.Input.Mouse.PrimaryDevice, 0)
            { RoutedEvent = System.Windows.Input.Mouse.MouseLeaveEvent });
        await ctx.PomperAsync();
        ctx.Verifier(AnimAide.Adorners(carte) == 0,
            "ANIM-48 : reflet TiltShine survivant après MouseLeave");
        AnimationManager.Stop(carte);
        ctx.Journal("ANIM-48 : contrôles lot B conformes");
    }
}

public sealed class Anim49AnimatedText : ScenarioBase
{
    public override string Id => "ANIM-49";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "AnimatedText (v0.2.4) : nombre+texte, changement seulement";
    public override string Controle => "TextBlock";
    public override string Description =>
        "Pose de départ affichée sec (aucune animation à l'arrivée), " +
        "re-poser la même valeur ne bouge rien, un changement " +
        "(nombre dans le texte, puis texte seul) anime puis atterrit " +
        "exactement sur la nouvelle valeur. Vide puis retour aussi.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var texte = new TextBlock { FontSize = 28 };
        Animations.SetAnimatedTextDuration(texte, 900);
        // Pose de depart AVANT l'affichage : sec, pas d'entree.
        Animations.SetAnimatedText(texte, "128 films");
        ctx.Zone.Children.Add(texte);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(250);
        ctx.Verifier(texte.Text == "128 films",
            $"ANIM-49 : pose de départ non affichée (Text=\"{texte.Text}\")");
        ctx.Verifier(!AnimationManager.IsAnimating(texte),
            "ANIM-49 : animation à l'arrivée (changement seulement attendu)");

        // Meme valeur re-posee : rien ne bouge.
        Animations.SetAnimatedText(texte, "128 films");
        await ctx.AttendreAsync(250);
        ctx.Verifier(!AnimationManager.IsAnimating(texte)
                && texte.Text == "128 films",
            "ANIM-49 : même valeur re-posée a animé");

        // Changement nombre+texte : anime, puis exact.
        Animations.SetAnimatedText(texte, "256 films");
        ctx.Verifier(texte.Text == "256 films",
            "ANIM-49 : valeur finale non posée tout de suite (UIA)");
        bool anime = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(texte)
                && AnimAide.TexteSurcouche(texte) != null, 800);
        ctx.Verifier(anime,
            "ANIM-49 : changement 128 -> 256 films sans animation");
        bool atterri = await AnimAide.AttendreCondition(ctx,
            () => texte.Text == "256 films"
                && !AnimationManager.IsAnimating(texte), 5000);
        ctx.Verifier(atterri,
            $"ANIM-49 : texte final non exact (Text=\"{texte.Text}\")");

        // Texte seul, accents compris.
        Animations.SetAnimatedText(texte, "Prêt");
        atterri = await AnimAide.AttendreCondition(ctx,
            () => texte.Text == "Prêt"
                && !AnimationManager.IsAnimating(texte), 5000);
        ctx.Verifier(atterri,
            $"ANIM-49 : texte seul final non exact (Text=\"{texte.Text}\")");
        Animations.SetAnimatedText(texte, "Terminé");
        atterri = await AnimAide.AttendreCondition(ctx,
            () => texte.Text == "Terminé"
                && !AnimationManager.IsAnimating(texte), 5000);
        ctx.Verifier(atterri,
            $"ANIM-49 : second texte seul non exact (Text=\"{texte.Text}\")");

        // Vide puis retour : pas de blocage sur chaine vide.
        Animations.SetAnimatedText(texte, "");
        atterri = await AnimAide.AttendreCondition(ctx,
            () => texte.Text == "" && !AnimationManager.IsAnimating(texte),
            5000);
        ctx.Verifier(atterri, "ANIM-49 : passage au vide non atterri");
        Animations.SetAnimatedText(texte, "42 films");
        atterri = await AnimAide.AttendreCondition(ctx,
            () => texte.Text == "42 films"
                && !AnimationManager.IsAnimating(texte), 5000);
        ctx.Verifier(atterri,
            $"ANIM-49 : retour du vide non exact (Text=\"{texte.Text}\")");
        ctx.Journal("ANIM-49 : AnimatedText changement seulement, atterrissages exacts");
    }
}

public sealed class Anim50AnimatedNumber : ScenarioBase
{
    public override string Id => "ANIM-50";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "AnimatedNumber (v0.2.4) : comptage, interruption, même valeur";
    public override string Controle => "TextBlock";
    public override string Description =>
        "Pose de départ sèche, même valeur sans mouvement, comptage " +
        "0 -> 1000 avec valeurs intermédiaires, interruption en plein " +
        "vol repartie de la valeur affichée, négatif et décimal " +
        "atterrissent exacts.";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var nombre = new TextBlock { FontSize = 32 };
        Animations.SetAnimatedTextDuration(nombre, 900);
        Animations.SetAnimatedNumber(nombre, 0);
        ctx.Zone.Children.Add(nombre);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(250);
        ctx.Verifier(AnimAide.NombreAffiche(nombre) == 0,
            $"ANIM-50 : pose de départ non affichée (Text=\"{nombre.Text}\")");
        ctx.Verifier(!AnimationManager.IsAnimating(nombre),
            "ANIM-50 : animation à l'arrivée (changement seulement attendu)");

        Animations.SetAnimatedNumber(nombre, 0);
        await ctx.AttendreAsync(250);
        ctx.Verifier(!AnimationManager.IsAnimating(nombre),
            "ANIM-50 : même valeur re-posée a animé");

        // Comptage montant : animation vue + intermediaire strict.
        Animations.SetAnimatedNumber(nombre, 1000);
        ctx.Verifier(AnimAide.NombreAffiche(nombre) == 1000,
            "ANIM-50 : valeur finale non posée tout de suite (UIA)");
        bool anime = false;
        bool intermediaire = false;
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        while (chrono.ElapsedMilliseconds < 6000)
        {
            if (AnimationManager.IsAnimating(nombre)) anime = true;
            double? affiche = AnimAide.NombreAffiche(nombre);
            string? surcouche = AnimAide.TexteSurcouche(nombre);
            double? enCours = surcouche == null ? null
                : AnimAide.NombreAffiche(new TextBlock { Text = surcouche });
            if (enCours is > 0 and < 1000) intermediaire = true;
            if (affiche == 1000 && !AnimationManager.IsAnimating(nombre))
                break;
            await ctx.AttendreAsync(25);
        }
        ctx.Verifier(anime, "ANIM-50 : comptage 0 -> 1000 sans animation");
        ctx.Verifier(intermediaire,
            "ANIM-50 : aucune valeur intermédiaire pendant le comptage");
        ctx.Verifier(AnimAide.NombreAffiche(nombre) == 1000
                && !AnimationManager.IsAnimating(nombre),
            $"ANIM-50 : final non exact (Text=\"{nombre.Text}\")");

        // Interruption plein vol : nouvelle cible, atterrissage exact.
        Animations.SetAnimatedTextDuration(nombre, 1600);
        Animations.SetAnimatedNumber(nombre, -50);
        bool enVol = await AnimAide.AttendreCondition(ctx,
            () => AnimationManager.IsAnimating(nombre), 800);
        ctx.Verifier(enVol, "ANIM-50 : descente vers -50 sans animation");
        await ctx.AttendreAsync(250);
        Animations.SetAnimatedNumber(nombre, 42);
        bool atterri = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.NombreAffiche(nombre) == 42
                && !AnimationManager.IsAnimating(nombre), 6000);
        ctx.Verifier(atterri,
            $"ANIM-50 : interruption non atterrie à 42 (Text=\"{nombre.Text}\")");

        // Negatif puis decimal.
        Animations.SetAnimatedTextDuration(nombre, 600);
        Animations.SetAnimatedNumber(nombre, -50);
        atterri = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.NombreAffiche(nombre) == -50
                && !AnimationManager.IsAnimating(nombre), 5000);
        ctx.Verifier(atterri,
            $"ANIM-50 : négatif non exact (Text=\"{nombre.Text}\")");
        Animations.SetAnimatedNumber(nombre, 12.5);
        atterri = await AnimAide.AttendreCondition(ctx,
            () =>
            {
                double? affiche = AnimAide.NombreAffiche(nombre);
                return affiche != null && Math.Abs(affiche.Value - 12.5) < 0.01
                    && !AnimationManager.IsAnimating(nombre);
            }, 5000);
        ctx.Verifier(atterri,
            $"ANIM-50 : décimal 12.5 non exact (Text=\"{nombre.Text}\")");
        ctx.Journal("ANIM-50 : AnimatedNumber comptage/interruption exacts");
    }
}

public sealed class Anim51Magnetic : ScenarioBase
{
    public override string Id => "ANIM-51";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Magnetic (v0.2.4) : entier élastique, retour identité, clic intact";
    public override string Controle => "Button";
    public override string Description =>
        "HoverAnimation=Magnetic : le bouton entier est attiré vers " +
        "le curseur (droite puis gauche, déplacement borné, aucun " +
        "layout), le clic répond pendant l'attraction, MouseLeave " +
        "ramène à l'identité. Désactivé et reduced motion : immobile.";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
        {
            Content = "Magnetic", Width = 320, Height = 56,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Animations.SetHoverAnimation(bouton, "Magnetic");
        int clics = 0;
        bouton.Click += (_, _) => clics++;
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        bouton.UpdateLayout();
        await ctx.PomperAsync();
        double largeurAvant = bouton.ActualWidth;
        Window fenetre51 = Window.GetWindow(ctx.Zone)!;
        var curseurInitial = AnimAide.CurseurActuel();
        try
        {
            // Attraction a droite, bornee, sans layout.
            AnimAide.DeplacerCurseur(bouton, 0.92, 0.5);
            await ctx.AttendreAsync(120);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseMoveEvent);
            bool attireDroite = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.TranslationMax(bouton).X > 3, 3000);
            Point droite = AnimAide.TranslationMax(bouton);
            ctx.Journal($"ANIM-51 : translation droite = ({droite.X:F1}, {droite.Y:F1})");
            ctx.Verifier(attireDroite,
                "ANIM-51 : aucune attraction vers le curseur à droite");
            ctx.Verifier(Math.Abs(droite.X) < 40
                    && Math.Abs(droite.Y) < bouton.ActualHeight,
                $"ANIM-51 : déplacement non borné ({droite.X:F1}, {droite.Y:F1})");
            ctx.Verifier(Math.Abs(bouton.ActualWidth - largeurAvant) < 0.5,
                "ANIM-51 : layout modifié par Magnetic (transform seulement)");

            // Clic pendant l'attraction.
            bouton.RaiseEvent(new RoutedEventArgs(
                System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            ctx.Verifier(clics == 1,
                "ANIM-51 : clic perdu pendant l'attraction Magnetic");

            // Attraction a gauche.
            AnimAide.DeplacerCurseur(bouton, 0.08, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseMoveEvent);
            bool attireGauche = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.TranslationMax(bouton).X < -3, 3000);
            ctx.Journal($"ANIM-51 : translation gauche = {AnimAide.TranslationMax(bouton).X:F1}");
            ctx.Verifier(attireGauche,
                "ANIM-51 : aucune attraction vers le curseur à gauche");

            // Depart : retour elastique a l'identite. Curseur
            // LOIN d'abord (700 px sous le bouton) : restaurer le
            // curseur initial peut le laisser dans la zone
            // d'approche MagneticProximity (56 px), ou
            // l'attraction d'approche est legitime et le
            // MouseLeave synthetique est avale (CI417).
            AnimAide.DeplacerCurseurDecale(bouton,
                bouton.ActualWidth / 2, bouton.ActualHeight + 700);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(fenetre51,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseLeaveEvent);
            bool retour = await AnimAide.AttendreCondition(ctx,
                () =>
                {
                    Point t = AnimAide.TranslationMax(bouton);
                    return Math.Abs(t.X) < 0.5 && Math.Abs(t.Y) < 0.5;
                }, 4000);
            ctx.Verifier(retour,
                $"ANIM-51 : pas de retour identité après MouseLeave ({AnimAide.TranslationMax(bouton)})");

            // Desactive : immobile.
            bouton.IsEnabled = false;
            AnimAide.DeplacerCurseur(bouton, 0.92, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseMoveEvent);
            await ctx.AttendreAsync(500);
            ctx.Verifier(Math.Abs(AnimAide.TranslationMax(bouton).X) < 0.5,
                "ANIM-51 : Magnetic actif sur un contrôle désactivé");
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseLeaveEvent);
            bouton.IsEnabled = true;

            // Reduced motion : immobile.
            AnimationManager.ForceReducedMotion = true;
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseMoveEvent);
            await ctx.AttendreAsync(500);
            ctx.Verifier(Math.Abs(AnimAide.TranslationMax(bouton).X) < 0.5,
                "ANIM-51 : Magnetic actif en reduced motion");
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseLeaveEvent);
            AnimationManager.ForceReducedMotion = false;
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimationManager.Stop(bouton);
        }
        ctx.Journal("ANIM-51 : Magnetic élastique borné, retour identité");
    }
}

public sealed class Anim52CursorSpotlightZone : ScenarioBase
{
    public override string Id => "ANIM-52";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "CursorSpotlight zone (v0.2.4) : suit, bordures, clics traversent";
    public override string Controle => "Border";
    public override string Description =>
        "CursorSpotlight=True sur une zone : halo centré sur le " +
        "curseur, rayon/opacité/pinceau réglables, coupé aux " +
        "bordures de la zone (coin testé), adorner non cliquable, " +
        "bouton intérieur intact, départ et extinction sans survivant.";
    public override long SeuilLentMs => 16000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
        {
            Content = "Dans la zone", Width = 260, Height = 44,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
        };
        int clics = 0;
        bouton.Click += (_, _) => clics++;
        var zone = new Border
        {
            Width = 520, Height = 230,
            Background = Brushes.WhiteSmoke,
            BorderBrush = Brushes.Gray, BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = bouton,
        };
        Animations.SetSpotlightRadius(zone, 120);
        Animations.SetSpotlightOpacity(zone, 0.4);
        Animations.SetSpotlightBrush(zone, Brushes.Orange);
        Animations.SetCursorSpotlight(zone, true);
        ctx.Zone.Children.Add(zone);
        await ctx.PomperAsync();
        zone.UpdateLayout();
        await ctx.PomperAsync();
        var curseurInitial = AnimAide.CurseurActuel();
        try
        {
            // Halo visible, centre sur le curseur, rayon respecte.
            // Sur le bouton interieur : distance perimetre ~21 px,
            // dans le rayon bordures v0.2.5 (120*0,7=84, force
            // >= 0,015 jusqu'a ~62 px). A (0.3,0.4) les bordures
            // etaient a 92 et 78 px : traits=0 deterministe CI415.
            AnimAide.DeplacerCurseur(zone, 0.28, 0.83);
            await ctx.AttendreAsync(120);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            bool visible = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.HaloVisible(zone), 3000);
            ctx.Verifier(visible,
                "ANIM-52 : halo CursorSpotlight absent dans la zone");
            AnimAide.HaloTrouve? halo = AnimAide.Halo(zone);
            ctx.Verifier(halo != null, "ANIM-52 : couche du halo introuvable");
            Point centre = halo!.Centre;
            Point attendu = halo.Couche.PointFromScreen(AnimAide.CurseurEcran());
            int traits = AnimAide.TraitsBordures(zone);
            ctx.Journal($"ANIM-52 : centre=({centre.X:F0},{centre.Y:F0}) " +
                $"attendu=({attendu.X:F0},{attendu.Y:F0}) rayon={halo.Rayon:F0} " +
                $"opacite={halo.Couche.Opacity:F2} traits bordures={traits}");
            ctx.Verifier(Math.Abs(centre.X - attendu.X) < 35
                    && Math.Abs(centre.Y - attendu.Y) < 35,
                "ANIM-52 : halo non centré sur le curseur");
            ctx.Verifier(Math.Abs(halo.Rayon - 120) < 1
                    && Math.Abs(halo.Couche.Opacity - 0.4) < 0.01,
                $"ANIM-52 : SpotlightRadius/Opacity non respectés (rayon {halo.Rayon:F0}, opacité {halo.Couche.Opacity:F2})");
            ctx.Verifier(traits >= 1,
                "ANIM-52 : aucune bordure illuminée près du curseur");
            ctx.Verifier(!halo.Couche.IsHitTestVisible,
                "ANIM-52 : halo cliquable (doit laisser passer les clics)");

            // Clic du bouton interieur intact.
            bouton.RaiseEvent(new RoutedEventArgs(
                System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            ctx.Verifier(clics == 1,
                "ANIM-52 : clic intérieur perdu sous le halo");

            // Coin : halo coupe a la bordure de la zone.
            AnimAide.DeplacerCurseur(zone, 0.01, 0.02);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            await ctx.AttendreAsync(350);
            halo = AnimAide.Halo(zone);
            ctx.Verifier(halo != null && AnimAide.HaloVisible(zone),
                "ANIM-52 : halo disparu au coin de la zone");
            int traitsCoin = AnimAide.TraitsBordures(zone);
            ctx.Journal($"ANIM-52 : au coin centre=({halo!.Centre.X:F0},{halo.Centre.Y:F0}) " +
                $"clippee={halo.Couche.ClipToBounds} traits={traitsCoin}");
            ctx.Verifier(halo.Couche.ClipToBounds,
                "ANIM-52 : halo non coupé aux bordures de la zone");
            ctx.Verifier(traitsCoin >= 1,
                "ANIM-52 : bordure de la zone non illuminée au coin");

            // Rayon reduit a chaud.
            Animations.SetSpotlightRadius(zone, 55);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            bool reduit = await AnimAide.AttendreCondition(ctx,
                () =>
                {
                    AnimAide.HaloTrouve? h = AnimAide.Halo(zone);
                    return h != null && Math.Abs(h.Rayon - 55) < 1;
                }, 3000);
            ctx.Verifier(reduit,
                "ANIM-52 : SpotlightRadius réduit à chaud sans effet");

            // Opacite + pinceau a chaud (mesure journalisee).
            Animations.SetSpotlightOpacity(zone, 0.15);
            Animations.SetSpotlightBrush(zone, Brushes.Violet);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            await ctx.AttendreAsync(350);
            halo = AnimAide.Halo(zone);
            ctx.Verifier(halo != null, "ANIM-52 : halo perdu après réglages");
            ctx.Journal($"ANIM-52 : apres reglages opacite={halo!.Couche.Opacity:F2} " +
                $"pinceau={halo.Pinceau}");
            ctx.Verifier(Math.Abs(halo.Couche.Opacity - 0.15) < 0.01
                    && halo.Pinceau is SolidColorBrush violet
                    && violet.Color == Colors.Violet,
                "ANIM-52 : SpotlightOpacity/SpotlightBrush à chaud sans effet");

            // Depart de la souris : plus de halo visible.
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.MouseLeaveEvent);
            bool parti = await AnimAide.AttendreCondition(ctx,
                () => !AnimAide.HaloVisible(zone), 4000);
            ctx.Verifier(parti,
                "ANIM-52 : halo survivant après MouseLeave");

            // Extinction explicite pendant le survol.
            AnimAide.DeplacerCurseur(zone, 0.5, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            visible = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.HaloVisible(zone), 3000);
            ctx.Verifier(visible, "ANIM-52 : halo non revenu au second survol");
            Animations.SetCursorSpotlight(zone, false);
            bool eteint = await AnimAide.AttendreCondition(ctx,
                () => !AnimAide.HaloVisible(zone), 4000);
            ctx.Verifier(eteint,
                "ANIM-52 : halo survivant après CursorSpotlight=False");
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            Animations.SetCursorSpotlight(zone, false);
            AnimationManager.Stop(zone);
        }
        ctx.Journal("ANIM-52 : CursorSpotlight zone borné, clics intacts");
    }
}

public sealed class Anim53CursorSpotlightFenetre : ScenarioBase
{
    public override string Id => "ANIM-53";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "CursorSpotlight fenêtre (v0.2.4) : coins, bordures, extinction";
    public override string Controle => "Window";
    public override string Description =>
        "CursorSpotlight=True sur la fenêtre entière : halo aux deux " +
        "coins opposés, coupé aux bordures, bouton intérieur " +
        "cliquable, extinction sans survivant, fenêtre fermée proprement.";
    public override long SeuilLentMs => 16000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
        {
            Content = "Dans la fenêtre", Width = 260, Height = 44,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        int clics = 0;
        bouton.Click += (_, _) => clics++;
        var contenu = new Grid
        {
            Background = Brushes.WhiteSmoke,
            Children = { bouton },
        };
        var fenetre = new Window
        {
            Width = 640, Height = 420, Title = "ANIM-53 CursorSpotlight",
            Content = contenu,
        };
        Animations.SetSpotlightRadius(fenetre, 150);
        Animations.SetSpotlightOpacity(fenetre, 0.35);
        Animations.SetSpotlightBrush(fenetre, Brushes.Orange);
        Animations.SetCursorSpotlight(fenetre, true);
        var curseurInitial = AnimAide.CurseurActuel();
        try
        {
            fenetre.Show();
            fenetre.Activate();
            await ctx.PomperAsync();
            contenu.UpdateLayout();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(200);

            // Coin haut-gauche du contenu.
            AnimAide.DeplacerCurseur(contenu, 0.03, 0.05);
            await ctx.AttendreAsync(120);
            AnimAide.Souris(contenu, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(contenu, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            bool visible = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.HaloVisible(fenetre, contenu), 3000);
            ctx.Verifier(visible,
                "ANIM-53 : halo CursorSpotlight absent sur la fenêtre");
            AnimAide.HaloTrouve? halo = AnimAide.Halo(fenetre, contenu);
            ctx.Verifier(halo != null, "ANIM-53 : couche du halo introuvable");
            Point centre = halo!.Centre;
            Point attendu = halo.Couche.PointFromScreen(AnimAide.CurseurEcran());
            int traits = AnimAide.TraitsBordures(fenetre, contenu);
            ctx.Journal($"ANIM-53 : hote={halo.Hote.GetType().Name} " +
                $"centre=({centre.X:F0},{centre.Y:F0}) attendu=({attendu.X:F0},{attendu.Y:F0}) " +
                $"rayon={halo.Rayon:F0} traits bordures={traits}");
            ctx.Verifier(Math.Abs(centre.X - attendu.X) < 45
                    && Math.Abs(centre.Y - attendu.Y) < 45,
                "ANIM-53 : halo fenêtre non centré sur le curseur au coin");
            ctx.Verifier(halo.Couche.ClipToBounds
                    && Math.Abs(halo.Rayon - 150) < 1,
                "ANIM-53 : halo fenêtre non coupé aux bordures ou rayon faux");
            ctx.Verifier(!halo.Couche.IsHitTestVisible,
                "ANIM-53 : halo fenêtre cliquable (doit traverser)");

            // Coin oppose : le halo suit.
            AnimAide.DeplacerCurseur(contenu, 0.97, 0.95);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(contenu, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            bool suit = await AnimAide.AttendreCondition(ctx,
                () =>
                {
                    AnimAide.HaloTrouve? h = AnimAide.Halo(fenetre, contenu);
                    if (h == null) return false;
                    return h.Centre.X > contenu.ActualWidth * 0.7
                        && h.Centre.Y > contenu.ActualHeight * 0.65;
                }, 3000);
            ctx.Verifier(suit,
                "ANIM-53 : halo fenêtre ne suit pas au coin opposé");

            bouton.RaiseEvent(new RoutedEventArgs(
                System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            ctx.Verifier(clics == 1,
                "ANIM-53 : clic intérieur perdu sous le halo fenêtre");

            // Extinction sur la fenetre.
            Animations.SetCursorSpotlight(fenetre, false);
            bool eteint = await AnimAide.AttendreCondition(ctx,
                () => !AnimAide.HaloVisible(fenetre, contenu), 4000);
            ctx.Verifier(eteint,
                "ANIM-53 : halo survivant après CursorSpotlight=False sur la fenêtre");
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            Animations.SetCursorSpotlight(fenetre, false);
            fenetre.Close();
            Window.GetWindow(ctx.Zone)?.Activate();
            await ctx.PomperAsync();
        }
        ctx.Journal("ANIM-53 : CursorSpotlight fenêtre borné aux bordures");
    }
}

public sealed class Anim54NouveautesHostiles : ScenarioBase
{
    public override string Id => "ANIM-54";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "v0.2.4 éteint/hostile : AnimationEnabled, reduced, valeurs extrêmes";
    public override string Controle => "TextBlock/Border";
    public override string Description =>
        "AnimationEnabled=False et reduced motion : AnimatedText/" +
        "AnimatedNumber atterrissent sec, aucun halo. Valeurs " +
        "hostiles (NaN, infinis, rayon/opacité extrêmes, pinceau " +
        "null, texte null et 20 000 caractères) : aucun crash, " +
        "aucun blocage, retour au normal exact ensuite.";
    public override long SeuilLentMs => 18000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var texte = new TextBlock { FontSize = 24 };
        var nombre = new TextBlock { FontSize = 24 };
        var zone = new Border
        {
            Width = 420, Height = 180,
            Background = Brushes.WhiteSmoke,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var panneau = new StackPanel();
        panneau.Children.Add(texte);
        panneau.Children.Add(nombre);
        panneau.Children.Add(zone);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        var curseurInitial = AnimAide.CurseurActuel();
        try
        {
            // AnimationEnabled=False : sec exact, rien ne joue.
            Animations.SetAnimationEnabled(texte, false);
            Animations.SetAnimationEnabled(nombre, false);
            Animations.SetAnimatedText(texte, "128 films");
            Animations.SetAnimatedNumber(nombre, 128);
            await ctx.AttendreAsync(300);
            ctx.Verifier(texte.Text == "128 films"
                    && AnimAide.NombreAffiche(nombre) == 128
                    && !AnimationManager.IsAnimating(texte)
                    && !AnimationManager.IsAnimating(nombre),
                "ANIM-54 : AnimationEnabled=False n'a pas rendu sec exact");
            Animations.SetAnimationEnabled(texte, null);
            Animations.SetAnimationEnabled(nombre, null);

            // Reduced motion : sec exact + aucun halo.
            AnimationManager.ForceReducedMotion = true;
            Animations.SetAnimatedText(texte, "256 films");
            Animations.SetAnimatedNumber(nombre, 256);
            Animations.SetCursorSpotlight(zone, true);
            AnimAide.DeplacerCurseur(zone, 0.5, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            await ctx.AttendreAsync(400);
            ctx.Verifier(texte.Text == "256 films"
                    && AnimAide.NombreAffiche(nombre) == 256
                    && !AnimationManager.IsAnimating(texte)
                    && !AnimationManager.IsAnimating(nombre),
                "ANIM-54 : reduced motion n'a pas rendu sec exact");
            ctx.Verifier(!AnimAide.HaloVisible(zone),
                "ANIM-54 : halo CursorSpotlight visible en reduced motion");
            AnimAide.Souris(zone, System.Windows.Input.Mouse.MouseLeaveEvent);
            Animations.SetCursorSpotlight(zone, false);
            AnimationManager.ForceReducedMotion = false;

            // Hostiles nombre : aucun crash ni blocage, normal apres.
            Animations.SetAnimatedTextDuration(nombre, 300);
            foreach (double hostile in new[]
                     { double.NaN, double.PositiveInfinity,
                       double.NegativeInfinity, 1e308, -1e308 })
            {
                Animations.SetAnimatedNumber(nombre, hostile);
                bool fini = await AnimAide.AttendreCondition(ctx,
                    () => !AnimationManager.IsAnimating(nombre), 4000);
                ctx.Verifier(fini,
                    $"ANIM-54 : AnimatedNumber hostile {hostile} bloqué en animation");
                ctx.Journal($"ANIM-54 : hostile {hostile} -> Text=\"{nombre.Text}\"");
            }
            Animations.SetAnimatedNumber(nombre, 42);
            bool atterri = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.NombreAffiche(nombre) == 42
                    && !AnimationManager.IsAnimating(nombre), 5000);
            ctx.Verifier(atterri,
                $"ANIM-54 : retour au normal après hostiles (Text=\"{nombre.Text}\")");

            // Hostiles texte : null puis tres long, normal apres.
            Animations.SetAnimatedTextDuration(texte, 300);
            Animations.SetAnimatedText(texte, null);
            bool finiTexte = await AnimAide.AttendreCondition(ctx,
                () => !AnimationManager.IsAnimating(texte), 4000);
            ctx.Verifier(finiTexte, "ANIM-54 : AnimatedText null bloqué");
            Animations.SetAnimatedText(texte, new string('x', 20000));
            finiTexte = await AnimAide.AttendreCondition(ctx,
                () => !AnimationManager.IsAnimating(texte), 6000);
            ctx.Verifier(finiTexte,
                "ANIM-54 : AnimatedText 20 000 caractères bloqué");
            Animations.SetAnimatedText(texte, "42 films");
            atterri = await AnimAide.AttendreCondition(ctx,
                () => texte.Text == "42 films"
                    && !AnimationManager.IsAnimating(texte), 5000);
            ctx.Verifier(atterri,
                "ANIM-54 : retour au normal après texte hostile");

            // Hostiles spotlight : reglages extremes, puis sain.
            Animations.SetSpotlightRadius(zone, double.NaN);
            Animations.SetSpotlightOpacity(zone, double.NaN);
            Animations.SetSpotlightBrush(zone, null);
            Animations.SetCursorSpotlight(zone, true);
            AnimAide.DeplacerCurseur(zone, 0.5, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            await ctx.AttendreAsync(400);
            Animations.SetSpotlightRadius(zone, -50);
            Animations.SetSpotlightOpacity(zone, 5);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            await ctx.AttendreAsync(300);
            Animations.SetSpotlightRadius(zone, 1e9);
            Animations.SetSpotlightOpacity(zone, -1);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            await ctx.AttendreAsync(300);
            // Retour sain : halo visible, getters coherents.
            Animations.SetSpotlightRadius(zone, 120);
            Animations.SetSpotlightOpacity(zone, 0.4);
            Animations.SetSpotlightBrush(zone, Brushes.Orange);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            bool visible = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.HaloVisible(zone), 3000);
            ctx.Verifier(visible,
                "ANIM-54 : halo non revenu après réglages hostiles");
            ctx.Verifier(Animations.GetCursorSpotlight(zone)
                    && Math.Abs(Animations.GetSpotlightRadius(zone) - 120) < 0.001
                    && Math.Abs(Animations.GetSpotlightOpacity(zone) - 0.4) < 0.001
                    && Animations.GetSpotlightBrush(zone) != null,
                "ANIM-54 : getters CursorSpotlight incohérents après retour sain");
            Animations.SetCursorSpotlight(zone, false);
            bool eteint = await AnimAide.AttendreCondition(ctx,
                () => !AnimAide.HaloVisible(zone), 4000);
            ctx.Verifier(eteint,
                "ANIM-54 : halo survivant après extinction finale");
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            Animations.SetCursorSpotlight(zone, false);
            AnimationManager.Stop(texte);
            AnimationManager.Stop(nombre);
            AnimationManager.Stop(zone);
        }
        ctx.Journal("ANIM-54 : v0.2.4 éteint sec, hostiles contenus");
    }
}
// =====================================================================
// Scénarios ANIM v0.2.5 (rapport Samuel, passe v0.2.4) :
// AnimationBrush opt-in, Magnetic en approche
// (MagneticProximity défaut 56 / MagneticDistance absolue ou
// NaN automatique), CornerRadius suivi par halo/anneau et
// CursorSpotlight (Card + contrôles sans BorderBrush),
// PopupUnfold vertical seul, FieldFocus anneau contour seul,
// valeurs hostiles contenues. Assertions structurelles
// (géométrie d'adorner, traits spotlight, translations) plutôt
// que pixels : le rendu exact reste la passe visuelle.
// =====================================================================

public sealed class Anim55AnimationBrush : ScenarioBase
{
    public override string Id => "ANIM-55";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "AnimationBrush (v0.2.5) : posé gagne, défaut accent, opt-in";
    public override string Controle => "TextBox";
    public override string Description =>
        "AnimationBrush posé : l'anneau Ring prend sa couleur (pas " +
        "l'accent du thème), changement à chaud suivi au refocus. " +
        "Sans brush : accent du thème. Brush seul sans propriété " +
        "de moment : rien ne démarre (simple réglage, opt-in).";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var panneau = new StackPanel();
        var pose = new TextBoxCustom { Width = 320, Height = 42, Text = "Posé" };
        Animations.SetFocusAnimation(pose, "Ring");
        Animations.SetAnimationDuration(pose, 300);
        Animations.SetAnimationBrush(pose,
            new SolidColorBrush(Colors.OrangeRed));
        var defaut = new TextBoxCustom { Width = 320, Height = 42, Text = "Défaut" };
        Animations.SetFocusAnimation(defaut, "Ring");
        Animations.SetAnimationDuration(defaut, 300);
        var reglageSeul = new TextBoxCustom
            { Width = 320, Height = 42, Text = "Réglage seul" };
        Animations.SetAnimationBrush(reglageSeul,
            new SolidColorBrush(Colors.LimeGreen));
        panneau.Children.Add(pose);
        panneau.Children.Add(defaut);
        panneau.Children.Add(reglageSeul);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        Color? accent = AnimAide.CouleurUnie(
            pose.TryFindResource("ThemeAccent") as Brush);
        ctx.Journal($"ANIM-55 : accent thème = {accent}");
        ctx.Verifier(accent != null && accent != Colors.OrangeRed,
            "ANIM-55 : accent introuvable ou confondu avec la couleur posée");
        ctx.Verifier(Animations.GetAnimationBrush(defaut) == null,
            "ANIM-55 : AnimationBrush par défaut non null (opt-in attendu)");

        // Pose : gagne sur l'accent.
        pose.Focus();
        await ctx.PomperAsync();
        Border? bord = AnimAide.BordAdorner(pose);
        ctx.Verifier(bord != null, "ANIM-55 : anneau Ring absent au focus");
        ctx.Journal($"ANIM-55 : anneau posé = {AnimAide.CouleurUnie(bord!.BorderBrush)}");
        ctx.Verifier(AnimAide.CouleurUnie(bord.BorderBrush) == Colors.OrangeRed,
            "ANIM-55 : AnimationBrush posé ignoré (accent gardé)");

        // Defaut : accent du theme.
        defaut.Focus();
        await ctx.PomperAsync();
        bord = AnimAide.BordAdorner(defaut);
        ctx.Verifier(bord != null, "ANIM-55 : anneau Ring défaut absent");
        ctx.Journal($"ANIM-55 : anneau défaut = {AnimAide.CouleurUnie(bord!.BorderBrush)}");
        ctx.Verifier(AnimAide.CouleurUnie(bord.BorderBrush) == accent,
            "ANIM-55 : sans AnimationBrush, l'anneau n'est pas l'accent");

        // Reglage seul : aucun moment, rien ne demarre au focus.
        reglageSeul.Focus();
        await ctx.AttendreAsync(400);
        ctx.Verifier(AnimAide.Adorners(reglageSeul) == 0
                && !AnimationManager.IsAnimating(reglageSeul),
            "ANIM-55 : AnimationBrush seul a démarré une animation");

        // Changement a chaud : suivi au prochain focus.
        Animations.SetAnimationBrush(pose,
            new SolidColorBrush(Colors.LimeGreen));
        pose.Focus();
        await ctx.PomperAsync();
        bord = AnimAide.BordAdorner(pose);
        ctx.Verifier(bord != null
                && AnimAide.CouleurUnie(bord.BorderBrush) == Colors.LimeGreen,
            "ANIM-55 : AnimationBrush changé à chaud non suivi");
        ctx.Journal("ANIM-55 : AnimationBrush posé gagne, défaut accent, opt-in");
    }
}

public sealed class Anim56MagneticProximity : ScenarioBase
{
    public override string Id => "ANIM-56";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "MagneticProximity (v0.2.5) : approche avant survol, 0 = survol seul";
    public override string Controle => "Button";
    public override string Description =>
        "Défauts : MagneticProximity=56, MagneticDistance=NaN. " +
        "Curseur à 30 px hors boîte : attraction avant tout survol " +
        "(IsMouseOver faux), éloignement franc = retour identité. " +
        "Proximity=0 : l'approche ne bouge rien, le survol attire.";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
        {
            Content = "Approche", Width = 320, Height = 56,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        Animations.SetHoverAnimation(bouton, "Magnetic");
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        bouton.UpdateLayout();
        await ctx.PomperAsync();
        ctx.Verifier(Math.Abs(Animations.GetMagneticProximity(bouton) - 56) < 0.001,
            $"ANIM-56 : MagneticProximity par défaut != 56 ({Animations.GetMagneticProximity(bouton)})");
        ctx.Verifier(double.IsNaN(Animations.GetMagneticDistance(bouton)),
            "ANIM-56 : MagneticDistance par défaut non NaN (auto attendu)");
        Window fenetre = Window.GetWindow(ctx.Zone)!;
        var curseurInitial = AnimAide.CurseurActuel();
        try
        {
            // Approche : 30 px a droite de la boite, aucun survol.
            AnimAide.DeplacerCurseurDecale(bouton, bouton.ActualWidth + 30, 28);
            await ctx.AttendreAsync(120);
            AnimAide.Souris(fenetre,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            bool attire = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.TranslationMax(bouton).X > 3, 3000);
            ctx.Journal($"ANIM-56 : approche translation = " +
                $"{AnimAide.TranslationMax(bouton).X:F1}, IsMouseOver={bouton.IsMouseOver}");
            ctx.Verifier(attire,
                "ANIM-56 : aucune attraction en approche (30 px, défaut 56)");
            ctx.Verifier(!bouton.IsMouseOver,
                "ANIM-56 : attraction seulement au survol (approche non prouvée)");

            // Eloignement franc : retour elastique a l'identite.
            AnimAide.DeplacerCurseurDecale(bouton, bouton.ActualWidth + 320, 28);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(fenetre,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            bool retour = await AnimAide.AttendreCondition(ctx,
                () =>
                {
                    Point t = AnimAide.TranslationMax(bouton);
                    return Math.Abs(t.X) < 0.5 && Math.Abs(t.Y) < 0.5;
                }, 4000);
            ctx.Verifier(retour,
                $"ANIM-56 : pas de retour identité après éloignement ({AnimAide.TranslationMax(bouton)})");

            // Proximity = 0 : survol seul (ancien comportement).
            Animations.SetMagneticProximity(bouton, 0);
            AnimAide.DeplacerCurseurDecale(bouton, bouton.ActualWidth + 30, 28);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(fenetre,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            await ctx.AttendreAsync(600);
            ctx.Verifier(Math.Abs(AnimAide.TranslationMax(bouton).X) < 0.5,
                "ANIM-56 : MagneticProximity=0 attire encore en approche");
            AnimAide.DeplacerCurseur(bouton, 0.92, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseMoveEvent);
            attire = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.TranslationMax(bouton).X > 3, 3000);
            ctx.Verifier(attire,
                "ANIM-56 : MagneticProximity=0 a tué l'attraction au survol");
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseLeaveEvent);
            retour = await AnimAide.AttendreCondition(ctx,
                () => Math.Abs(AnimAide.TranslationMax(bouton).X) < 0.5, 4000);
            ctx.Verifier(retour, "ANIM-56 : retour identité final absent");
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimationManager.Stop(bouton);
        }
        ctx.Journal("ANIM-56 : approche avant survol, 0 = survol seul");
    }
}

public sealed class Anim57MagneticDistance : ScenarioBase
{
    public override string Id => "ANIM-57";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "MagneticDistance (v0.2.5) : absolue bornée 64, NaN automatique";
    public override string Controle => "Button";
    public override string Description =>
        "MagneticDistance=30 en niveau Subtil (auto vaudrait 8) : " +
        "attraction ~30, le niveau ne module plus. 200 : bornée " +
        "à 64. NaN en Normal : automatique ~14. Ressort élastique " +
        "inclus, dépassement borné à chaque phase.";
    public override long SeuilLentMs => 16000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
        {
            Content = "Distance", Width = 320, Height = 56,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        Animations.SetHoverAnimation(bouton, "Magnetic");
        Animations.SetMagneticProximity(bouton, 0);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        bouton.UpdateLayout();
        await ctx.PomperAsync();
        var curseurInitial = AnimAide.CurseurActuel();

        async Task<(double Max, double Repos)> SurvolerDroite()
        {
            AnimAide.DeplacerCurseur(bouton, 0.99, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseMoveEvent);
            double max = 0;
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            while (chrono.ElapsedMilliseconds < 3500)
            {
                max = Math.Max(max, AnimAide.TranslationMax(bouton).X);
                if (chrono.ElapsedMilliseconds > 1600) break;
                await ctx.AttendreAsync(25);
            }
            return (max, AnimAide.TranslationMax(bouton).X);
        }

        async Task Partir()
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseLeaveEvent);
            bool retour = await AnimAide.AttendreCondition(ctx,
                () => Math.Abs(AnimAide.TranslationMax(bouton).X) < 0.5, 4000);
            ctx.Verifier(retour, "ANIM-57 : retour identité entre phases absent");
        }

        try
        {
            // Absolue : 30 en Subtil (auto = 8 si le niveau modulait).
            AnimationManager.IntensityLevel = AnimationIntensityLevel.Subtil;
            Animations.SetMagneticDistance(bouton, 30);
            (double max, double repos) = await SurvolerDroite();
            ctx.Journal($"ANIM-57 : distance 30/Subtil max={max:F1} repos={repos:F1}");
            ctx.Verifier(repos > 22 && repos < 38 && max < 42,
                $"ANIM-57 : MagneticDistance=30 non absolue (repos {repos:F1}, max {max:F1})");
            await Partir();

            // Bornee : 200 -> 64 maximum.
            Animations.SetMagneticDistance(bouton, 200);
            (max, repos) = await SurvolerDroite();
            ctx.Journal($"ANIM-57 : distance 200 max={max:F1} repos={repos:F1}");
            ctx.Verifier(repos > 50 && repos < 74 && max < 82,
                $"ANIM-57 : MagneticDistance=200 non bornée à 64 (repos {repos:F1}, max {max:F1})");
            await Partir();

            // NaN : automatique Normal ~14.
            AnimationManager.IntensityLevel = AnimationIntensityLevel.Normal;
            Animations.SetMagneticDistance(bouton, double.NaN);
            (max, repos) = await SurvolerDroite();
            ctx.Journal($"ANIM-57 : distance NaN/Normal max={max:F1} repos={repos:F1}");
            ctx.Verifier(repos > 8 && repos < 20 && max < 24,
                $"ANIM-57 : MagneticDistance=NaN non automatique ~14 (repos {repos:F1}, max {max:F1})");
            await Partir();
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimationManager.Stop(bouton);
        }
        ctx.Journal("ANIM-57 : distance absolue bornée, NaN automatique");
    }
}

public sealed class Anim58CornerRadiusSuivi : ScenarioBase
{
    public override string Id => "ANIM-58";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "CornerRadius suivi (v0.2.5) : halo/anneau à la forme du contrôle";
    public override string Controle => "Border";
    public override string Description =>
        "Glow sur Border CornerRadius=18 : bordure d'adorner à 23 " +
        "(18 + expansion 5) ; sur 2 : à 7, pas une forme fixe. " +
        "Ring asymétrique (20,4,20,4) : (20,4,20,4) affleurant " +
        "exact (v0.2.7, plus de retrait 1). Géométrie lue.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        Border Creer(string effet, CornerRadius coins)
        {
            var bordure = new Border
            {
                Width = 320, Height = 80,
                Background = Brushes.WhiteSmoke,
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(1),
                CornerRadius = coins,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 12),
            };
            Animations.SetHoverAnimation(bordure, effet);
            Animations.SetAnimationDuration(bordure, 600);
            return bordure;
        }
        Border glow18 = Creer("Glow", new CornerRadius(18));
        Border glow2 = Creer("Glow", new CornerRadius(2));
        Border ringAsym = Creer("Ring", new CornerRadius(20, 4, 20, 4));
        var panneau = new StackPanel();
        panneau.Children.Add(glow18);
        panneau.Children.Add(glow2);
        panneau.Children.Add(ringAsym);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        async Task<CornerRadius> CoinsAuSurvol(Border bordure, string nom)
        {
            AnimAide.Souris(bordure, System.Windows.Input.Mouse.MouseEnterEvent);
            await ctx.PomperAsync();
            Border? bord = AnimAide.BordAdorner(bordure);
            ctx.Verifier(bord != null, $"ANIM-58 : adorner {nom} absent au survol");
            CornerRadius coins = bord!.CornerRadius;
            ctx.Journal($"ANIM-58 : {nom} coins adorner = {coins}");
            AnimAide.Souris(bordure, System.Windows.Input.Mouse.MouseLeaveEvent);
            await ctx.PomperAsync();
            return coins;
        }

        CornerRadius coins = await CoinsAuSurvol(glow18, "Glow 18");
        ctx.Verifier(Math.Abs(coins.TopLeft - 23) < 0.6
                && Math.Abs(coins.BottomRight - 23) < 0.6,
            $"ANIM-58 : halo Glow ne suit pas CornerRadius=18 (adorner {coins})");
        coins = await CoinsAuSurvol(glow2, "Glow 2");
        ctx.Verifier(Math.Abs(coins.TopLeft - 7) < 0.6,
            $"ANIM-58 : halo Glow forme fixe suspectée sur CornerRadius=2 (adorner {coins})");
        coins = await CoinsAuSurvol(ringAsym, "Ring asymétrique");
        ctx.Verifier(Math.Abs(coins.TopLeft - 20) < 0.6
                && Math.Abs(coins.TopRight - 4) < 0.6
                && Math.Abs(coins.BottomRight - 20) < 0.6
                && Math.Abs(coins.BottomLeft - 4) < 0.6,
            $"ANIM-58 : anneau Ring asymétrique non suivi par coin (adorner {coins})");
        ctx.Journal("ANIM-58 : halo/anneau suivent le CornerRadius réel");
    }
}

public sealed class Anim59SpotlightCardSansBordure : ScenarioBase
{
    public override string Id => "ANIM-59";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "CursorSpotlight (v0.2.5) : Card coins suivis, contrôle sans BorderBrush";
    public override string Controle => "Card/TextBox";
    public override string Description =>
        "Zone CursorSpotlight : trait illuminé sur la Card " +
        "(CornerRadius=24 suivi dans le trait, rect de la carte) " +
        "et sur un TextBoxCustom BorderBrush=null (reconnu comme " +
        "contrôle de la librairie). Traits lus par réflexion, " +
        "pixels non jugés ici. Extinction sans survivant.";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var carte = new CardCustom
        {
            Content = "Carte", Width = 300, Height = 130,
            CornerRadius = new CornerRadius(24),
            BorderBrush = null,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var champ = new TextBoxCustom
        {
            Width = 220, Height = 44, Text = "Sans BorderBrush",
            BorderBrush = null,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(16, 0, 0, 0),
        };
        var panneau = new StackPanel
            { Orientation = System.Windows.Controls.Orientation.Horizontal };
        panneau.Children.Add(carte);
        panneau.Children.Add(champ);
        var zone = new Border
        {
            Width = 600, Height = 230,
            Background = Brushes.WhiteSmoke,
            BorderBrush = Brushes.Gray, BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = panneau,
        };
        Animations.SetSpotlightRadius(zone, 170);
        Animations.SetSpotlightOpacity(zone, 0.45);
        Animations.SetSpotlightBrush(zone, Brushes.Orange);
        Animations.SetCursorSpotlight(zone, true);
        ctx.Zone.Children.Add(zone);
        await ctx.PomperAsync();
        zone.UpdateLayout();
        await ctx.PomperAsync();
        ctx.Verifier(carte.BorderBrush == null && champ.BorderBrush == null,
            "ANIM-59 : BorderBrush non null, prémisse du scénario fausse");
        Rect RectDansZone(FrameworkElement e) =>
            e.TransformToAncestor(zone).TransformBounds(
                new Rect(0, 0, e.ActualWidth, e.ActualHeight));
        bool TraitSur(Rect cible, out CornerRadius coin)
        {
            foreach ((Rect rect, CornerRadius c) in AnimAide.TraitsDetails(zone))
                if (Math.Abs(rect.X - cible.X) < 4
                    && Math.Abs(rect.Y - cible.Y) < 4
                    && Math.Abs(rect.Width - cible.Width) < 5
                    && Math.Abs(rect.Height - cible.Height) < 5)
                {
                    coin = c;
                    return true;
                }
            coin = new CornerRadius(0);
            return false;
        }
        var curseurInitial = AnimAide.CurseurActuel();
        try
        {
            // Card : trait sur son rect, coins ~24 suivis.
            AnimAide.DeplacerCurseur(carte, 0.5, 0.5);
            await ctx.AttendreAsync(120);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(zone,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            Rect rectCarte = RectDansZone(carte);
            CornerRadius coinCarte = new(0);
            bool traitCarte = await AnimAide.AttendreCondition(ctx,
                () => TraitSur(rectCarte, out coinCarte), 4000);
            ctx.Journal($"ANIM-59 : trait Card rect={rectCarte} coin={coinCarte} " +
                $"traits={AnimAide.TraitsBordures(zone)}");
            ctx.Verifier(traitCarte,
                "ANIM-59 : aucun trait CursorSpotlight sur la Card");
            ctx.Verifier(coinCarte.TopLeft >= 20 && coinCarte.TopLeft <= 25,
                $"ANIM-59 : coins Card non suivis dans le trait ({coinCarte})");

            // Controle sans BorderBrush : reconnu quand meme.
            AnimAide.DeplacerCurseur(champ, 0.5, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(zone,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            Rect rectChamp = RectDansZone(champ);
            CornerRadius coinChamp = new(0);
            bool traitChamp = await AnimAide.AttendreCondition(ctx,
                () => TraitSur(rectChamp, out coinChamp), 4000);
            ctx.Journal($"ANIM-59 : trait champ rect={rectChamp} coin={coinChamp}");
            ctx.Verifier(traitChamp,
                "ANIM-59 : contrôle sans BorderBrush non illuminé");

            Animations.SetCursorSpotlight(zone, false);
            bool eteint = await AnimAide.AttendreCondition(ctx,
                () => !AnimAide.HaloVisible(zone), 4000);
            ctx.Verifier(eteint, "ANIM-59 : halo survivant après extinction");
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            Animations.SetCursorSpotlight(zone, false);
            AnimationManager.Stop(zone);
        }
        ctx.Journal("ANIM-59 : Card coins suivis, sans BorderBrush reconnu");
    }
}

public sealed class Anim60PopupUnfoldVertical : ScenarioBase
{
    public override string Id => "ANIM-60";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "PopupUnfold (v0.2.5) : dépliage vertical seul, aucun écrasement latéral";
    public override string Controle => "ComboBox";
    public override string Description =>
        "Ouverture ComboBox : ScaleY part sous 0,92 et remonte à 1, " +
        "ScaleX reste 1 à chaque échantillon (pas d'écrasement " +
        "latéral), opacité 0,35 -> 1. Seconde ouverture après " +
        "ScaleX empoisonné à 0,6 : forcé à 1 dès le départ.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var combo = new ComboBoxCustom { Width = 300 };
        combo.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        Animations.SetStateChangedAnimation(combo, "PopupUnfold");
        Animations.SetAnimationDuration(combo, 900);
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        combo.UpdateLayout();
        await ctx.PomperAsync();

        ScaleTransform? EchellePopup(FrameworkElement e) =>
            e.RenderTransform is TransformGroup g
                ? g.Children.OfType<ScaleTransform>().FirstOrDefault()
                : e.RenderTransform as ScaleTransform;

        async Task<(double MinY, double MaxDevX, FrameworkElement Enfant)>
            OuvrirEtMesurer()
        {
            combo.IsDropDownOpen = true;
            await ctx.PomperAsync();
            FrameworkElement? popup = AnimAide.Partie(combo, "PART_Popup");
            FrameworkElement? enfant =
                (popup as System.Windows.Controls.Primitives.Popup)?.Child
                    as FrameworkElement;
            ctx.Verifier(enfant != null, "ANIM-60 : enfant popup introuvable");
            ScaleTransform? echelle = EchellePopup(enfant!);
            ctx.Verifier(echelle != null, "ANIM-60 : échelle popup introuvable");
            double minY = echelle!.ScaleY;
            double maxDevX = Math.Abs(echelle.ScaleX - 1);
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            while (chrono.ElapsedMilliseconds < 4000)
            {
                minY = Math.Min(minY, echelle.ScaleY);
                maxDevX = Math.Max(maxDevX, Math.Abs(echelle.ScaleX - 1));
                if (enfant!.Opacity > 0.99 && echelle.ScaleY > 0.99) break;
                await ctx.AttendreAsync(25);
            }
            ctx.Journal($"ANIM-60 : minScaleY={minY:F2} maxDevScaleX={maxDevX:F3} " +
                 $"opacité={enfant!.Opacity:F2} ScaleY={echelle.ScaleY:F2}");
            ctx.Verifier(enfant!.Opacity > 0.99 && echelle.ScaleY > 0.99,
                "ANIM-60 : popup jamais déplié complètement");
            return (minY, maxDevX, enfant!);
        }

        (double minY, double maxDevX, FrameworkElement enfant) =
            await OuvrirEtMesurer();
        ctx.Verifier(minY < 0.92,
            $"ANIM-60 : aucun dépliage vertical observé (min ScaleY {minY:F2})");
        ctx.Verifier(maxDevX < 0.001,
            $"ANIM-60 : écrasement latéral pendant l'ouverture (dev ScaleX {maxDevX:F3})");
        combo.IsDropDownOpen = false;
        await ctx.AttendreAsync(250);

        // Residu lateral empoisonne : la reouverture force ScaleX = 1.
        ScaleTransform echelle = EchellePopup(enfant)!;
        echelle.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        echelle.ScaleX = 0.6;
        (minY, maxDevX, _) = await OuvrirEtMesurer();
        ctx.Verifier(maxDevX < 0.001,
            $"ANIM-60 : ScaleX résiduel 0,6 non effacé à la réouverture (dev {maxDevX:F3})");
        ctx.Verifier(minY < 0.92,
            "ANIM-60 : second dépliage vertical absent");
        combo.IsDropDownOpen = false;
        await ctx.AttendreAsync(200);
        AnimationManager.Stop(combo);
        ctx.Journal("ANIM-60 : PopupUnfold vertical seul, ScaleX forcé 1");
    }
}

public sealed class Anim61FieldFocusAnneauSeul : ScenarioBase
{
    public override string Id => "ANIM-61";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "FieldFocus (v0.2.5) : anneau contour seul, ni fond ni soulignement";
    public override string Controle => "TextBox/RichTextBox";
    public override string Description =>
        "Focus FieldFocus (TextBox et RichTextBox) : anneau tenu " +
        "visible, Background null, aucun Rectangle de " +
        "soulignement, texte intact, retiré à la perte de focus. " +
        "Underline explicite garde sa barre (opt-in conservé).";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var champ = new TextBoxCustom
            { Width = 320, Height = 42, Text = "FieldFocus" };
        Animations.SetFocusAnimation(champ, "FieldFocus");
        Animations.SetAnimationDuration(champ, 300);
        var riche = new RichTextBoxCustom { Width = 320, Height = 90 };
        Animations.SetFocusAnimation(riche, "FieldFocus");
        Animations.SetAnimationDuration(riche, 300);
        var souligne = new TextBoxCustom
            { Width = 320, Height = 42, Text = "Underline" };
        Animations.SetFocusAnimation(souligne, "Underline");
        Animations.SetAnimationDuration(souligne, 300);
        var panneau = new StackPanel();
        panneau.Children.Add(champ);
        panneau.Children.Add(riche);
        panneau.Children.Add(souligne);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        void VerifierAnneauSeul(FrameworkElement e, string nom)
        {
            Border? bord = AnimAide.BordAdorner(e);
            ctx.Verifier(bord != null, $"ANIM-61 : anneau FieldFocus absent ({nom})");
            ctx.Journal($"ANIM-61 : {nom} fond={bord!.Background} " +
                $"trait={bord.BorderThickness.Left} opacité={bord.Opacity:F2}");
            ctx.Verifier(bord.Background == null,
                $"ANIM-61 : fond teinté FieldFocus survivant ({nom})");
            ctx.Verifier(bord.BorderThickness.Left >= 2,
                $"ANIM-61 : anneau FieldFocus trop fin ({nom})");
            ctx.Verifier(!AnimAide.DescendantsAdorners(e)
                    .OfType<System.Windows.Shapes.Rectangle>().Any(),
                $"ANIM-61 : soulignement FieldFocus survivant ({nom})");
        }

        champ.Focus();
        await ctx.PomperAsync();
        VerifierAnneauSeul(champ, "TextBox");
        Border bordChamp = AnimAide.BordAdorner(champ)!;
        bool tenu = await AnimAide.AttendreCondition(ctx,
            () => bordChamp.Opacity > 0.9, 2000);
        ctx.Verifier(tenu, "ANIM-61 : anneau FieldFocus non tenu visible");
        ctx.Verifier(champ.Text == "FieldFocus",
            "ANIM-61 : texte modifié par FieldFocus");

        riche.Focus();
        await ctx.PomperAsync();
        VerifierAnneauSeul(riche, "RichTextBox");
        bool retire = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(champ) == 0, 2000);
        ctx.Verifier(retire,
            "ANIM-61 : anneau FieldFocus survivant après perte de focus");

        // Underline explicite : la barre reste disponible.
        souligne.Focus();
        await ctx.PomperAsync();
        ctx.Verifier(AnimAide.DescendantsAdorners(souligne)
                .OfType<System.Windows.Shapes.Rectangle>().Any(),
            "ANIM-61 : Underline explicite a perdu sa barre");
        ctx.Journal("ANIM-61 : FieldFocus anneau seul, Underline opt-in intact");
    }
}

public sealed class Anim62V025Hostiles : ScenarioBase
{
    public override string Id => "ANIM-62";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "v0.2.5 hostile : brush null/hostile, Magnetic NaN/infini/négatif/huge";
    public override string Controle => "TextBox/Button";
    public override string Description =>
        "AnimationBrush null puis hostile (affinité de thread) : " +
        "repli accent, aucun crash. MagneticDistance -10 (immobile), " +
        "+infini (auto). MagneticProximity -5 (approche morte, " +
        "survol vivant), 1e9 borné 400 (500 px : rien, 300 px : " +
        "attire). Retour sain exact, filet Dispatcher du harnais.";
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var champ = new TextBoxCustom
            { Width = 320, Height = 42, Text = "Hostile" };
        Animations.SetFocusAnimation(champ, "Ring");
        Animations.SetAnimationDuration(champ, 300);
        var bouton = new ButtonCustom
        {
            Content = "Hostile", Width = 320, Height = 56,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Animations.SetHoverAnimation(bouton, "Magnetic");
        var panneau = new StackPanel();
        panneau.Children.Add(champ);
        panneau.Children.Add(bouton);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        Color? accent = AnimAide.CouleurUnie(
            champ.TryFindResource("ThemeAccent") as Brush);
        Window fenetre = Window.GetWindow(ctx.Zone)!;
        var curseurInitial = AnimAide.CurseurActuel();

        async Task<bool> Identite() =>
            await AnimAide.AttendreCondition(ctx,
                () => Math.Abs(AnimAide.TranslationMax(bouton).X) < 0.5
                   && Math.Abs(AnimAide.TranslationMax(bouton).Y) < 0.5, 4000);

        try
        {
            // Brush null : repli accent.
            Animations.SetAnimationBrush(champ, null);
            champ.Focus();
            await ctx.PomperAsync();
            Border? bord = AnimAide.BordAdorner(champ);
            ctx.Verifier(bord != null
                    && AnimAide.CouleurUnie(bord.BorderBrush) == accent,
                "ANIM-62 : AnimationBrush null sans repli accent");

            // Brush hostile (thread mort) : contenu, repli accent.
            bool poseOk = true;
            try { Animations.SetAnimationBrush(champ, PinceauHostile.Creer()); }
            catch { poseOk = false; }
            ctx.Verifier(poseOk,
                "ANIM-62 : pose d'un AnimationBrush hostile a levé");
            bouton.Focus();
            await ctx.PomperAsync();
            champ.Focus();
            await ctx.PomperAsync();
            bord = AnimAide.BordAdorner(champ);
            ctx.Journal($"ANIM-62 : anneau brush hostile = " +
                $"{AnimAide.CouleurUnie(bord?.BorderBrush)} (accent {accent})");
            ctx.Verifier(bord != null
                    && AnimAide.CouleurUnie(bord.BorderBrush) == accent
                    && AnimAide.CouleurUnie(bord.BorderBrush) != Colors.Magenta,
                "ANIM-62 : AnimationBrush hostile non contenu (repli accent attendu)");

            // Distance negative : bornee 0, immobile au survol.
            Animations.SetMagneticProximity(bouton, 0);
            Animations.SetMagneticDistance(bouton, -10);
            AnimAide.DeplacerCurseur(bouton, 0.99, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseMoveEvent);
            await ctx.AttendreAsync(600);
            ctx.Verifier(Math.Abs(AnimAide.TranslationMax(bouton).X) < 0.5,
                "ANIM-62 : MagneticDistance négative attire (bornée 0 attendue)");
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseLeaveEvent);

            // Distance infinie : automatique, attraction bornee.
            Animations.SetMagneticDistance(bouton, double.PositiveInfinity);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseMoveEvent);
            bool attire = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.TranslationMax(bouton).X > 5, 3000);
            ctx.Verifier(attire
                    && AnimAide.TranslationMax(bouton).X < 30,
                $"ANIM-62 : MagneticDistance infinie non automatique bornée ({AnimAide.TranslationMax(bouton).X:F1})");
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseLeaveEvent);
            ctx.Verifier(await Identite(), "ANIM-62 : identité après infini absente");

            // Proximity negative : approche morte, survol vivant.
            Animations.SetMagneticDistance(bouton, double.NaN);
            Animations.SetMagneticProximity(bouton, -5);
            AnimAide.DeplacerCurseurDecale(bouton, bouton.ActualWidth + 30, 28);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(fenetre,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            await ctx.AttendreAsync(600);
            ctx.Verifier(Math.Abs(AnimAide.TranslationMax(bouton).X) < 0.5,
                "ANIM-62 : MagneticProximity négative attire en approche");
            AnimAide.DeplacerCurseur(bouton, 0.92, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseMoveEvent);
            attire = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.TranslationMax(bouton).X > 3, 3000);
            ctx.Verifier(attire,
                "ANIM-62 : proximité négative a tué le survol");
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseLeaveEvent);
            ctx.Verifier(await Identite(), "ANIM-62 : identité après négatif absente");

            // Proximity huge : bornee 400. Vers le BAS : a droite,
            // la cible sort de l'ecran CI (1024x768 typique),
            // SetCursorPos clampe a ~280 px hors boite (< 400) et
            // l'attraction est legitime (CI415, borne saine).
            Animations.SetMagneticProximity(bouton, 1e9);
            AnimAide.DeplacerCurseurDecale(bouton,
                bouton.ActualWidth / 2, bouton.ActualHeight + 500);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(fenetre,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            await ctx.AttendreAsync(600);
            ctx.Journal("ANIM-62 : curseur reel relatif = " +
                $"{bouton.PointFromScreen(AnimAide.CurseurEcran())}");
            ctx.Verifier(Math.Abs(AnimAide.TranslationMax(bouton).Y) < 0.5,
                "ANIM-62 : MagneticProximity=1e9 non bornée (attire à 500 px)");
            AnimAide.DeplacerCurseurDecale(bouton,
                bouton.ActualWidth / 2, bouton.ActualHeight + 300);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(fenetre,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            attire = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.TranslationMax(bouton).Y > 3, 3000);
            ctx.Verifier(attire,
                "ANIM-62 : MagneticProximity bornée 400 n'attire pas à 300 px");
            AnimAide.DeplacerCurseurDecale(bouton,
                bouton.ActualWidth / 2, bouton.ActualHeight + 700);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(fenetre,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            ctx.Verifier(await Identite(), "ANIM-62 : identité finale absente");

            // Retour sain exact.
            Animations.SetMagneticProximity(bouton, 56);
            Animations.SetAnimationBrush(champ,
                new SolidColorBrush(Colors.OrangeRed));
            champ.Focus();
            await ctx.PomperAsync();
            bord = AnimAide.BordAdorner(champ);
            ctx.Verifier(bord != null
                    && AnimAide.CouleurUnie(bord.BorderBrush) == Colors.OrangeRed
                    && Math.Abs(Animations.GetMagneticProximity(bouton) - 56) < 0.001
                    && double.IsNaN(Animations.GetMagneticDistance(bouton)),
                "ANIM-62 : retour au sain inexact après hostiles");
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimationManager.Stop(champ);
            AnimationManager.Stop(bouton);
        }
        ctx.Journal("ANIM-62 : hostiles v0.2.5 contenus, retour sain");
    }
}

// =====================================================================
// v0.2.6 — corrections du rapport v0.2.5 de Samuel.
// ANIM-63 : Brighten/Ripple visibles + AnimationBrush catalogue.
// ANIM-64 : EnableDefaults B / Focus Glow-Ring tenus sans
//           clignotement, sortie = identité (Lift relâché).
// ANIM-65 : PopupUnfold réouvertures 2e/3e sans glitch.
// ANIM-66 : HoverBackground famille relié au thème + spotlight
//           clippé aux coins arrondis de la zone.
// =====================================================================

public sealed class Anim63BrightenRippleVisibles : ScenarioBase
{
    public override string Id => "ANIM-63";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Brighten/Ripple visibles (v0.2.6) : contraste fond clair, AnimationBrush gagne";
    public override string Controle => "Button";
    public override string Description =>
        "Rapport v0.2.5 Majeur catalogue : Brighten sur bouton " +
        "clair fonce (voile non blanc, opacité tenue mesurée), " +
        "Ripple/RippleOut ont remplissage + anneau épais tenus, " +
        "AnimationBrush posé colore les trois.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
        {
            Content = "Catalogue", Width = 300, Height = 52,
            Background = Brushes.White,
        };
        Animations.SetAnimationDuration(bouton, 900);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        bouton.UpdateLayout();
        await ctx.PomperAsync();

        // Brighten fond clair : voile contrasté (pas blanc).
        ctx.Verifier(AnimationManager.Play(bouton, "Brighten"),
            "ANIM-63 : Brighten refusé");
        await ctx.AttendreAsync(250);
        Border? voile = AnimAide.BordAdorner(bouton);
        ctx.Verifier(voile != null, "ANIM-63 : voile Brighten absent");
        Color? couleurVoile = AnimAide.CouleurUnie(voile!.Background);
        ctx.Journal($"ANIM-63 : Brighten clair voile={couleurVoile} opacité={voile.Opacity:F2}");
        ctx.Verifier(couleurVoile != null && couleurVoile != Colors.White,
            "ANIM-63 : Brighten blanc sur fond clair (invisible, rapport v0.2.5)");
        ctx.Verifier(voile.Opacity > 0.18,
            $"ANIM-63 : Brighten trop pâle (opacité {voile.Opacity:F2})");
        AnimationManager.Stop(bouton);
        await ctx.PomperAsync();

        // Ripple v0.2.7 : contour seul par défaut (fond
        // transparent, Samuel rapport v0.2.6), anneau épais,
        // opacité tenue. Fond opt-in : ANIM-67.
        ctx.Verifier(AnimationManager.Play(bouton, "Ripple"),
            "ANIM-63 : Ripple refusé");
        await ctx.AttendreAsync(250);
        var ellipse = AnimAide.DescendantsAdorners(bouton)
            .OfType<System.Windows.Shapes.Ellipse>().FirstOrDefault();
        ctx.Verifier(ellipse != null, "ANIM-63 : ellipse Ripple absente");
        ctx.Journal($"ANIM-63 : Ripple fill={ellipse!.Fill} trait={ellipse.StrokeThickness:F1} opacité={ellipse.Opacity:F2}");
        ctx.Verifier(ellipse.Fill == null,
            "ANIM-63 : Ripple fond non transparent par défaut (rapport v0.2.6)");
        ctx.Verifier(ellipse.StrokeThickness >= 3,
            "ANIM-63 : anneau Ripple trop fin");
        ctx.Verifier(ellipse.Opacity > 0.6,
            $"ANIM-63 : Ripple déjà éteint à 250 ms (opacité {ellipse.Opacity:F2})");
        AnimationManager.Stop(bouton);
        await ctx.PomperAsync();

        // AnimationBrush posé : gagne sur Brighten et RippleOut.
        Animations.SetAnimationBrush(bouton,
            new SolidColorBrush(Colors.DarkOrange));
        ctx.Verifier(AnimationManager.Play(bouton, "Brighten"),
            "ANIM-63 : Brighten avec brush refusé");
        await ctx.AttendreAsync(200);
        voile = AnimAide.BordAdorner(bouton);
        ctx.Verifier(voile != null
                && AnimAide.CouleurUnie(voile.Background) == Colors.DarkOrange,
            "ANIM-63 : AnimationBrush ignoré par Brighten");
        AnimationManager.Stop(bouton);
        await ctx.PomperAsync();
        ctx.Verifier(AnimationManager.Play(bouton, "RippleOut"),
            "ANIM-63 : RippleOut avec brush refusé");
        await ctx.AttendreAsync(200);
        ellipse = AnimAide.DescendantsAdorners(bouton)
            .OfType<System.Windows.Shapes.Ellipse>().FirstOrDefault();
        ctx.Verifier(ellipse != null
                && AnimAide.CouleurUnie(ellipse.Stroke) == Colors.DarkOrange
                && ellipse.Fill == null,
            "ANIM-63 : AnimationBrush ignoré par RippleOut ou fond non transparent par défaut");
        AnimationManager.Stop(bouton);
        ctx.Journal("ANIM-63 : Brighten/Ripple visibles, AnimationBrush gagne");
    }
}

public sealed class Anim64FocusTenuSansClignotement : ScenarioBase
{
    public override string Id => "ANIM-64";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Focus Glow/Ring tenus (v0.2.6) : repos visible, sortie Lift identité";
    public override string Controle => "Button/TextBox";
    public override string Description =>
        "Rapport v0.2.5 : EnableDefaults exemple B (glow qui " +
        "clignote puis reste comme hover) et FocusAnimation " +
        "(Glow/Ring qui disparaissent). Ici : repos visible " +
        "tenu > 1 s sans retomber à 0, sortie souris remet " +
        "Lift à l'identité même focus tenu.";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
            { Content = "Exemple B", Width = 300, Height = 52 };
        Animations.SetHoverAnimation(bouton, "Lift");
        Animations.SetFocusAnimation(bouton, "Glow");
        Animations.SetAnimationDuration(bouton, 400);
        var champ = new TextBoxCustom
            { Width = 300, Height = 44, Text = "Ring tenu" };
        Animations.SetFocusAnimation(champ, "Ring");
        Animations.SetAnimationDuration(champ, 400);
        var panneau = new StackPanel();
        panneau.Children.Add(bouton);
        panneau.Children.Add(champ);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        // Survol Lift + focus Glow, puis sortie : Lift identité,
        // Glow reste au repos visible (pas un hover constant).
        AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseEnterEvent);
        bool leve = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Translation(bouton).Y < -1, 3000);
        ctx.Verifier(leve, "ANIM-64 : Lift de survol absent");
        bouton.Focus();
        await ctx.PomperAsync();
        Border? glow = AnimAide.BordAdorner(bouton);
        ctx.Verifier(glow != null, "ANIM-64 : Glow de focus absent");
        AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseLeaveEvent);
        bool identite = await AnimAide.AttendreCondition(ctx,
            () => Math.Abs(AnimAide.Translation(bouton).Y) < 0.5, 3000);
        ctx.Journal($"ANIM-64 : après sortie translation={AnimAide.Translation(bouton)} glow opacité={glow!.Opacity:F2}");
        ctx.Verifier(identite,
            "ANIM-64 : Lift non relâché à la sortie (reste comme hover, rapport v0.2.5)");
        // Repos tenu : échantillonné 1,2 s, jamais retombé à ~0.
        double minOpacite = 1;
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        while (chrono.ElapsedMilliseconds < 1200)
        {
            minOpacite = Math.Min(minOpacite, glow.Opacity);
            await ctx.AttendreAsync(60);
        }
        ctx.Journal($"ANIM-64 : Glow repos min opacité={minOpacite:F2} fin={glow.Opacity:F2}");
        ctx.Verifier(minOpacite > 0.25 && glow.Opacity > 0.25,
            "ANIM-64 : Glow retombé invisible pendant le focus (clignotement/disparition)");

        // Ring champ : même repos visible tenu.
        champ.Focus();
        await ctx.PomperAsync();
        Border? anneau = AnimAide.BordAdorner(champ);
        ctx.Verifier(anneau != null, "ANIM-64 : Ring de focus absent");
        await ctx.AttendreAsync(1100);
        ctx.Journal($"ANIM-64 : Ring repos opacité={anneau!.Opacity:F2} trait={anneau.BorderThickness.Left:F1}");
        ctx.Verifier(anneau.Opacity > 0.4,
            "ANIM-64 : Ring invisible au repos (rapport v0.2.5)");
        ctx.Verifier(anneau.BorderThickness.Left >= 2.5,
            "ANIM-64 : Ring trop fin");
        bool retire = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(bouton) == 0, 3000);
        ctx.Verifier(retire,
            "ANIM-64 : Glow survivant après perte de focus");
        AnimationManager.Stop(bouton);
        AnimationManager.Stop(champ);
        ctx.Journal("ANIM-64 : Glow/Ring tenus visibles, Lift identité à la sortie");
    }
}

public sealed class Anim65PopupUnfoldReouvertures : ScenarioBase
{
    public override string Id => "ANIM-65";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "PopupUnfold réouvertures (v0.2.6) : 2e/3e sans glitch, identité à la fermeture";
    public override string Controle => "ComboBox/DatePicker";
    public override string Description =>
        "Rapport v0.2.5 (5 contrôles) : 1re ouverture déplie, " +
        "2e glitch entre 2-3 popups. Ici 3 cycles ComboBox + " +
        "2 cycles DatePicker : chaque ouverture déplie " +
        "(ScaleY < 0,92 puis 1), fermeture = identité propre " +
        "(aucune horloge survivante).";
    public override long SeuilLentMs => 16000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var combo = new ComboBoxCustom { Width = 300 };
        combo.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        Animations.SetStateChangedAnimation(combo, "PopupUnfold");
        Animations.SetAnimationDuration(combo, 700);
        var date = new DatePickerCustom { Width = 300 };
        Animations.SetStateChangedAnimation(date, "PopupUnfold");
        Animations.SetAnimationDuration(date, 700);
        var panneau = new StackPanel();
        panneau.Children.Add(combo);
        panneau.Children.Add(date);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        FrameworkElement EnfantPopup(FrameworkElement hote, string nom,
            string partie = "PART_Popup")
        {
            FrameworkElement? popup = AnimAide.Partie(hote, partie);
            FrameworkElement? enfant =
                (popup as System.Windows.Controls.Primitives.Popup)?.Child
                    as FrameworkElement;
            ctx.Verifier(enfant != null,
                $"ANIM-65 : enfant popup introuvable ({nom})");
            return enfant!;
        }
        ScaleTransform Echelle(FrameworkElement e) =>
            e.RenderTransform is TransformGroup g
                ? g.Children.OfType<ScaleTransform>().First()
                : (ScaleTransform)e.RenderTransform;

        async Task CycleCombo(int numero)
        {
            combo.IsDropDownOpen = true;
            await ctx.PomperAsync();
            FrameworkElement enfant = EnfantPopup(combo, "ComboBox");
            ScaleTransform echelle = Echelle(enfant);
            double minY = echelle.ScaleY;
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            while (chrono.ElapsedMilliseconds < 4000)
            {
                minY = Math.Min(minY, echelle.ScaleY);
                if (enfant.Opacity > 0.99 && echelle.ScaleY > 0.99) break;
                await ctx.AttendreAsync(25);
            }
            ctx.Journal($"ANIM-65 : Combo cycle {numero} minScaleY={minY:F2} opacité={enfant.Opacity:F2}");
            ctx.Verifier(minY < 0.92,
                $"ANIM-65 : Combo cycle {numero} sans dépliage (glitch réouverture)");
            ctx.Verifier(enfant.Opacity > 0.99 && echelle.ScaleY > 0.99,
                $"ANIM-65 : Combo cycle {numero} jamais déplié complètement");
            combo.IsDropDownOpen = false;
            await ctx.AttendreAsync(300);
            ctx.Verifier(Math.Abs(echelle.ScaleY - 1) < 0.001
                    && Math.Abs(echelle.ScaleX - 1) < 0.001
                    && enfant.Opacity > 0.99,
                $"ANIM-65 : Combo cycle {numero} fermeture non identité (horloge survivante)");
        }
        await CycleCombo(1);
        await CycleCombo(2);
        await CycleCombo(3);

        // DatePicker : même contrat, 2 cycles.
        for (int cycle = 1; cycle <= 2; cycle++)
        {
            date.IsDropDownOpen = true;
            await ctx.PomperAsync();
            FrameworkElement enfant = EnfantPopup(date, "DatePicker", "PART_CalendarPopup");
            ScaleTransform echelle = Echelle(enfant);
            double minY = echelle.ScaleY;
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            while (chrono.ElapsedMilliseconds < 4000)
            {
                minY = Math.Min(minY, echelle.ScaleY);
                if (enfant.Opacity > 0.99 && echelle.ScaleY > 0.99) break;
                await ctx.AttendreAsync(25);
            }
            ctx.Journal($"ANIM-65 : Date cycle {cycle} minScaleY={minY:F2} opacité={enfant.Opacity:F2}");
            ctx.Verifier(minY < 0.92,
                $"ANIM-65 : Date cycle {cycle} sans dépliage (glitch réouverture)");
            date.IsDropDownOpen = false;
            await ctx.AttendreAsync(300);
            ctx.Verifier(Math.Abs(echelle.ScaleY - 1) < 0.001
                    && enfant.Opacity > 0.99,
                $"ANIM-65 : Date cycle {cycle} fermeture non identité");
        }
        AnimationManager.Stop(combo);
        AnimationManager.Stop(date);
        ctx.Journal("ANIM-65 : PopupUnfold 3+2 cycles sans glitch");
    }
}

public sealed class Anim66HoverThemeSpotlightCoins : ScenarioBase
{
    public override string Id => "ANIM-66";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Hover thème + Spotlight coins (v0.2.6) : défaut relié, posé gagne, clip arrondi";
    public override string Controle => "Button/CheckBox/FilePicker/Segmented/TimePicker/Expander/ListBox";
    public override string Description =>
        "Rapport v0.2.5 remarque libre : HoverBackground non " +
        "relié au thème. Défaut = ThemeBorder (ThemeAccent " +
        "bordures), valeur posée gagne, Transparent explicite " +
        "éteint. CursorSpotlight zone CornerRadius=24 : clip " +
        "arrondi posé sur la couche (coins suivis).";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "B", Width = 220 };
        var coche = new CheckBoxCustom { Content = "C" };
        var fichier = new FilePickerCustom { Width = 320 };
        var segmente = new SegmentedControlCustom { Width = 320 };
        var heure = new TimePickerCustom { Width = 220 };
        var depliant = new ExpanderCustom
            { Header = "Titre", Content = "Contenu", Width = 320 };
        var liste = new ListBoxCustom { Width = 320, Height = 90 };
        liste.ItemsSource = new List<string> { "Un", "Deux" };
        var panneau = new StackPanel();
        panneau.Children.Add(bouton);
        panneau.Children.Add(coche);
        panneau.Children.Add(fichier);
        panneau.Children.Add(segmente);
        panneau.Children.Add(heure);
        panneau.Children.Add(depliant);
        panneau.Children.Add(liste);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        Color? themeBorder = AnimAide.CouleurUnie(
            bouton.TryFindResource("ThemeBorder") as Brush);
        Color? themeAccent = AnimAide.CouleurUnie(
            bouton.TryFindResource("ThemeAccent") as Brush);
        ctx.Journal($"ANIM-66 : ThemeBorder={themeBorder} ThemeAccent={themeAccent}");
        ctx.Verifier(themeBorder != null && themeAccent != null,
            "ANIM-66 : ressources thème introuvables");
        (string Nom, Brush? Valeur)[] fonds =
        {
            ("Button.HoverBackground", bouton.HoverBackground),
            ("CheckBox.HoverBackground", coche.HoverBackground),
            ("FilePicker.HoverBackground", fichier.HoverBackground),
            ("FilePicker.ButtonHoverBackground", fichier.ButtonHoverBackground),
            ("Segmented.HoverBackground", segmente.HoverBackground),
            ("TimePicker.HoverBackground", heure.HoverBackground),
            ("TimePicker.ClockButtonHoverBackground", heure.ClockButtonHoverBackground),
            ("Expander.HeaderHoverBackground", depliant.HeaderHoverBackground),
            ("ListBox.ItemHoverBackground", liste.ItemHoverBackground),
        };
        foreach ((string nom, Brush? valeur) in fonds)
        {
            ctx.Journal($"ANIM-66 : {nom} = {AnimAide.CouleurUnie(valeur)}");
            ctx.Verifier(AnimAide.CouleurUnie(valeur) == themeBorder,
                $"ANIM-66 : {nom} non relié au thème (défaut v0.2.6 attendu)");
        }
        ctx.Verifier(AnimAide.CouleurUnie(coche.BorderHover) == themeAccent
                && AnimAide.CouleurUnie(fichier.HoverBorderBrush) == themeAccent
                && AnimAide.CouleurUnie(heure.HoverBorderBrush) == themeAccent,
            "ANIM-66 : bordures hover non reliées à ThemeAccent");

        // Posé gagne, Transparent explicite éteint (design law).
        bouton.HoverBackground = Brushes.DarkOrange;
        ctx.Verifier(AnimAide.CouleurUnie(bouton.HoverBackground)
                == Colors.DarkOrange,
            "ANIM-66 : HoverBackground posé écrasé par le défaut thème");
        bouton.HoverBackground = Brushes.Transparent;
        ctx.Verifier(AnimAide.CouleurUnie(bouton.HoverBackground)
                == Colors.Transparent,
            "ANIM-66 : Transparent explicite non respecté");

        // Spotlight zone coins arrondis : clip de couche posé.
        var zone = new Border
        {
            Width = 520, Height = 200,
            Background = Brushes.WhiteSmoke,
            BorderBrush = Brushes.Gray, BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(24),
            Padding = new Thickness(14),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = "Zone coins 24" },
        };
        Animations.SetSpotlightRadius(zone, 180);
        Animations.SetCursorSpotlight(zone, true);
        ctx.Zone.Children.Add(zone);
        await ctx.PomperAsync();
        zone.UpdateLayout();
        await ctx.PomperAsync();
        var curseurInitial = AnimAide.CurseurActuel();
        try
        {
            AnimAide.DeplacerCurseur(zone, 0.5, 0.5);
            await ctx.AttendreAsync(120);
            AnimAide.Souris(zone, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(zone,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            bool halo = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.HaloVisible(zone), 4000);
            ctx.Verifier(halo, "ANIM-66 : halo spotlight absent");
            var couche = AnimAide.Halo(zone)!.Couche;
            object? clip = couche.GetType().GetField("ClipZone")
                ?.GetValue(couche);
            ctx.Journal($"ANIM-66 : ClipZone = {clip?.GetType().Name} bornes={(clip as Geometry)?.Bounds}");
            ctx.Verifier(clip is Geometry geo
                    && Math.Abs(geo.Bounds.Width - zone.ActualWidth) < 6
                    && Math.Abs(geo.Bounds.Height - zone.ActualHeight) < 6,
                "ANIM-66 : clip spotlight absent ou hors zone (coins non suivis)");
            // Coin arrondi : le point extrême du coin (2,2) est
            // hors géométrie si le rayon 24 est suivi.
            var geometrie = (Geometry)clip!;
            Point coin = geometrie.Bounds.TopLeft;
            ctx.Verifier(!geometrie.FillContains(
                    new Point(coin.X + 2, coin.Y + 2)),
                "ANIM-66 : clip spotlight carré (déborde le CornerRadius)");
            ctx.Verifier(geometrie.FillContains(
                    new Point(coin.X + zone.ActualWidth / 2,
                        coin.Y + zone.ActualHeight / 2)),
                "ANIM-66 : clip spotlight exclut le centre");
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            Animations.SetCursorSpotlight(zone, false);
            AnimationManager.Stop(zone);
        }
        ctx.Journal("ANIM-66 : Hover thème famille, posé gagne, spotlight coins suivis");
    }
}

// =====================================================================
// ANIM-67..71 (v0.2.7, rapport Samuel v0.2.6 + reponses) :
// Ripple/Ring contour defaut + AnimationFillBrush opt-in,
// geometrie transformee des adorners, Glow carre exemple C
// retire, Magnetic zone de clic suivant le visuel,
// LiquidWave clip fixe / TiltShine coins, symetrie pixel
// ProgressBar/Circular, AnimatedText TextBox aligne.
// Denominateur : 508 + 5 = 513.
// =====================================================================

public sealed class Anim67RippleRingFondGeometrie : ScenarioBase
{
    public override string Id => "ANIM-67";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Ripple/Ring (v0.2.7) : contour seul défaut, AnimationFillBrush opt-in, géométrie transformée";
    public override string Controle => "Button/TextBox";
    public override string Description =>
        "Decision Samuel : fond Ripple/Ring transparent par defaut, " +
        "contour visible couleur assortie ; AnimationFillBrush pose " +
        "(couleur + alpha) = fond. Adorner a la taille transformee " +
        "(echelle 1,2 posee : l'adorner suit, pas la boite de layout). " +
        "Ring affleurant a la bordure. AnimationFillBrush seul ne " +
        "demarre rien.";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
            { Content = "Onde", Width = 300, Height = 52 };
        Animations.SetAnimationDuration(bouton, 2000);
        var champ = new TextBoxCustom
            { Width = 320, Height = 44, Text = "Ring" };
        Animations.SetFocusAnimation(champ, "Ring");
        Animations.SetAnimationDuration(champ, 400);
        var reglageSeul = new TextBoxCustom
            { Width = 320, Height = 42, Text = "Fond seul" };
        Animations.SetAnimationFillBrush(reglageSeul,
            new SolidColorBrush(Color.FromArgb(0x66, 0xF9, 0x73, 0x16)));
        var panneau = new StackPanel();
        panneau.Children.Add(bouton);
        panneau.Children.Add(champ);
        panneau.Children.Add(reglageSeul);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        ctx.Verifier(Animations.GetAnimationFillBrush(bouton) == null,
            "ANIM-67 : AnimationFillBrush par defaut non null (opt-in attendu)");

        // Defaut : contour seul, fond transparent.
        ctx.Verifier(AnimationManager.Play(bouton, "Ripple"),
            "ANIM-67 : Ripple refuse");
        await ctx.PomperAsync();
        var ellipse = AnimAide.DescendantsAdorners(bouton)
            .OfType<System.Windows.Shapes.Ellipse>().FirstOrDefault();
        ctx.Verifier(ellipse != null, "ANIM-67 : ellipse Ripple absente");
        ctx.Journal($"ANIM-67 : Ripple defaut Fill={ellipse!.Fill} Stroke={AnimAide.CouleurUnie(ellipse.Stroke)}");
        ctx.Verifier(ellipse.Fill == null,
            "ANIM-67 : fond Ripple plein par defaut (contour seul attendu)");
        ctx.Verifier(ellipse.Stroke != null && ellipse.StrokeThickness >= 2.5,
            "ANIM-67 : contour Ripple invisible par defaut");
        AnimationManager.Stop(bouton);
        await ctx.PomperAsync();

        // Opt-in : fond = couleur + alpha poses, tels quels.
        var fondPose = Color.FromArgb(0x66, 0xF9, 0x73, 0x16);
        Animations.SetAnimationFillBrush(bouton,
            new SolidColorBrush(fondPose));
        ctx.Verifier(AnimationManager.Play(bouton, "Ripple"),
            "ANIM-67 : Ripple fond pose refuse");
        await ctx.PomperAsync();
        ellipse = AnimAide.DescendantsAdorners(bouton)
            .OfType<System.Windows.Shapes.Ellipse>().FirstOrDefault();
        ctx.Verifier(ellipse != null
                && AnimAide.CouleurUnie(ellipse.Fill) == fondPose,
            $"ANIM-67 : fond Ripple pose ignore ({AnimAide.CouleurUnie(ellipse?.Fill)}, attendu {fondPose})");
        AnimationManager.Stop(bouton);
        Animations.SetAnimationFillBrush(bouton, null);
        await ctx.PomperAsync();

        // Geometrie transformee : echelle posee 1,2 sur le
        // champ, Ring au focus suit l'echelle (adorner lie au
        // RenderTransform), pas la boite de layout.
        champ.RenderTransformOrigin = new Point(0.5, 0.5);
        champ.RenderTransform = new ScaleTransform(1.2, 1.2);
        champ.Focus();
        await ctx.PomperAsync();
        Adorner[]? adorners = AdornerLayer.GetAdornerLayer(champ)
            ?.GetAdorners(champ);
        ctx.Verifier(adorners != null && adorners.Length > 0,
            "ANIM-67 : adorner Ring absent au focus");
        double m11 = adorners![0].RenderTransform?.Value.M11 ?? 1;
        ctx.Journal($"ANIM-67 : adorner Ring M11={m11:F2} (echelle posee 1,2)");
        // Contrat reel (v0.2.8) : les BORNES de l'adorner
        // dans la couche epousent celles du champ transforme
        // (la matrice brute inclut la translation de couche,
        // son M11 seul ne prouve ni centre ni taille).
        AdornerLayer couche67 = AdornerLayer.GetAdornerLayer(champ)!;
        Rect bornesChamp = champ.TransformToVisual(couche67)
            .TransformBounds(new Rect(0, 0,
                champ.ActualWidth, champ.ActualHeight));
        Rect bornesAdorner = adorners[0].TransformToVisual(couche67)
            .TransformBounds(new Rect(0, 0,
                adorners[0].ActualWidth, adorners[0].ActualHeight));
        ctx.Journal($"ANIM-67 : bornes champ={bornesChamp} adorner={bornesAdorner}");
        ctx.Verifier(Math.Abs(bornesAdorner.X - bornesChamp.X) <= 1.5
                && Math.Abs(bornesAdorner.Y - bornesChamp.Y) <= 1.5
                && Math.Abs(bornesAdorner.Width - bornesChamp.Width) <= 2
                && Math.Abs(bornesAdorner.Height - bornesChamp.Height) <= 2,
            $"ANIM-67 : Ring pas centre/taille du champ transforme (adorner={bornesAdorner}, champ={bornesChamp})");
        Border? anneau = AnimAide.BordAdorner(champ);
        ctx.Verifier(anneau != null && anneau.Background == null,
            "ANIM-67 : fond Ring plein par defaut (transparent attendu)");
        ctx.Verifier(anneau != null && Math.Abs(anneau.Margin.Left) < 0.01
                && Math.Abs(anneau.Margin.Top) < 0.01,
            $"ANIM-67 : Ring non affleurant a la bordure (Margin={anneau?.Margin})");

        // Fond Ring opt-in, suivi a chaud au refocus.
        Animations.SetAnimationFillBrush(champ,
            new SolidColorBrush(fondPose));
        bouton.Focus();
        await ctx.PomperAsync();
        champ.Focus();
        await ctx.PomperAsync();
        anneau = AnimAide.BordAdorner(champ);
        ctx.Verifier(anneau != null
                && AnimAide.CouleurUnie(anneau.Background) == fondPose,
            "ANIM-67 : fond Ring pose ignore");
        champ.RenderTransform = null;

        // Reglage seul : aucun moment, rien ne demarre.
        reglageSeul.Focus();
        await ctx.AttendreAsync(400);
        ctx.Verifier(AnimAide.Adorners(reglageSeul) == 0
                && !AnimationManager.IsAnimating(reglageSeul),
            "ANIM-67 : AnimationFillBrush seul a demarre une animation");
        AnimationManager.Stop(bouton);
        AnimationManager.Stop(champ);
        ctx.Journal("ANIM-67 : contour defaut, fond opt-in, geometrie transformee");
    }
}

public sealed class Anim68GlowExempleC : ScenarioBase
{
    public override string Id => "ANIM-68";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Glow (v0.2.7) : carré exemple C CheckBox retiré, clip sans troncature carrée";
    public override string Controle => "CheckBox/TextBox";
    public override string Description =>
        "Decision Samuel : exemple C (CheckBox AnimationEnabled=True, " +
        "FocusAnimation=None) n'a aucun halo au focus. Glow explicite " +
        "ailleurs intact, sans fond, clip elargi au-dela du flou " +
        "(intensite 2 : aucun bord carre de troncature).";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var cocheC = new CheckBoxCustom
            { Content = "C · AnimationEnabled=True" };
        Animations.SetAnimationEnabled(cocheC, true);
        Animations.SetFocusAnimation(cocheC, "None");
        var champ = new TextBoxCustom
            { Width = 320, Height = 44, Text = "Glow" };
        Animations.SetFocusAnimation(champ, "Glow");
        Animations.SetAnimationIntensity(champ, 2);
        Animations.SetAnimationDuration(champ, 400);
        var panneau = new StackPanel();
        panneau.Children.Add(cocheC);
        panneau.Children.Add(champ);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        cocheC.Focus();
        await ctx.AttendreAsync(400);
        ctx.Verifier(AnimAide.Adorners(cocheC) == 0,
            $"ANIM-68 : halo survivant sur l'exemple C ({AnimAide.Adorners(cocheC)} adorner)");
        cocheC.IsChecked = true;
        await ctx.PomperAsync();
        ctx.Journal("ANIM-68 : exemple C sans halo au focus, coche fonctionnelle");
        ctx.Verifier(cocheC.IsChecked == true,
            "ANIM-68 : CheckBox exemple C cassee");

        champ.Focus();
        await ctx.PomperAsync();
        Border? glow = AnimAide.BordAdorner(champ);
        ctx.Verifier(glow != null, "ANIM-68 : Glow explicite absent");
        ctx.Verifier(glow!.Background == null,
            "ANIM-68 : Glow avec fond plein (rectangle neon)");
        Rect clip = AnimAide.ClipAdorner(champ);
        ctx.Journal($"ANIM-68 : clip Glow intensite 2 = {clip}");
        // Flou 9*2=18, expansion 5 : clip a -25 ou plus loin.
        ctx.Verifier(clip.X <= -24
                && clip.Width >= champ.ActualWidth + 48,
            $"ANIM-68 : clip Glow tronque le flou en carre ({clip})");
        AnimationManager.Stop(champ);
        AnimationManager.Stop(cocheC);
        ctx.Journal("ANIM-68 : Glow C retire, Glow explicite sans carre");
    }
}

public sealed class Anim69MagneticHitTestVisuel : ScenarioBase
{
    public override string Id => "ANIM-69";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Magnetic (v0.2.7) : zone de clic suit le visuel déplacé, sans élargissement";
    public override string Controle => "Button";
    public override string Description =>
        "Decision Samuel : attire a droite (distance 30), le point " +
        "libere a gauche ne clique plus le bouton, le point du " +
        "visuel deplace au-dela du bord d'origine le clique. " +
        "Retour identite : fond d'ancre et enfants de grille " +
        "restaures exactement.";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
        {
            Content = "Magnetic hit", Width = 320, Height = 56,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Animations.SetHoverAnimation(bouton, "Magnetic");
        Animations.SetMagneticProximity(bouton, 0);
        Animations.SetMagneticDistance(bouton, 30);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        bouton.UpdateLayout();
        await ctx.PomperAsync();
        FrameworkElement? racine = AnimAide.Partie(bouton, "PART_RootGrid");
        int enfantsAvant = racine is Panel p0 ? p0.Children.Count : -1;
        Window fenetre = Window.GetWindow(ctx.Zone)!;
        var curseurInitial = AnimAide.CurseurActuel();

        bool ToucheBouton(Point pointBouton)
        {
            Point pointFenetre = bouton.TranslatePoint(pointBouton, fenetre);
            HitTestResult? resultat =
                VisualTreeHelper.HitTest(fenetre, pointFenetre);
            DependencyObject? courant = resultat?.VisualHit;
            while (courant != null)
            {
                if (ReferenceEquals(courant, bouton)) return true;
                courant = VisualTreeHelper.GetParent(courant);
            }
            return false;
        }

        try
        {
            AnimAide.DeplacerCurseur(bouton, 0.95, 0.5);
            await ctx.AttendreAsync(120);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseMoveEvent);
            bool attire = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.TranslationMax(bouton).X > 12, 3000);
            Point deplacement = AnimAide.TranslationMax(bouton);
            ctx.Journal($"ANIM-69 : deplacement = ({deplacement.X:F1}, {deplacement.Y:F1})");
            ctx.Verifier(attire, "ANIM-69 : aucune attraction a droite");
            double milieuY = bouton.ActualHeight / 2;
            ctx.Verifier(!ToucheBouton(new Point(2, milieuY)),
                "ANIM-69 : l'ancien emplacement libere clique encore (zone fixe survivante)");
            ctx.Verifier(ToucheBouton(
                    new Point(bouton.ActualWidth + 4, milieuY)),
                "ANIM-69 : le visuel deplace au-dela du bord ne clique pas");
            ctx.Verifier(ToucheBouton(
                    new Point(bouton.ActualWidth / 2 + deplacement.X, milieuY)),
                "ANIM-69 : centre du visuel deplace non cliquable");

            AnimAide.DeplacerCurseurDecale(bouton,
                bouton.ActualWidth / 2, bouton.ActualHeight + 700);
            await ctx.AttendreAsync(80);
            // Meme depart que ANIM-51 : PreviewMouseMove racine
            // avant le Leave, sinon le curseur reel CI (clamp
            // dans la fenetre) re-attire en boucle et la
            // restauration n'arrive jamais (CI 425-427).
            AnimAide.Souris(fenetre,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            AnimAide.Souris(bouton, System.Windows.Input.Mouse.MouseLeaveEvent);
            bool retour = await AnimAide.AttendreCondition(ctx,
                () =>
                {
                    Point t = AnimAide.TranslationMax(bouton);
                    return Math.Abs(t.X) < 0.5 && Math.Abs(t.Y) < 0.5;
                }, 4000);
            ctx.Verifier(retour, "ANIM-69 : pas de retour identite");
            // La restauration (surface retiree) arrive a la
            // convergence du ressort ou a l'echeance dure
            // (900 ms), apres le passage sous 0,5 px : attendre
            // l'etat restaure, pas une seule pompe (CI 424 :
            // enfants 4 -> 5 lus trop tot).
            // CI 426 : enfants restaures mais fond encore
            // null a la lecture immediate (restauration en
            // cours ou re-attraction reelle du curseur CI) :
            // attendre l'etat complet, enfants ET fond.
            // CI 428 : apres attente enfants=4 fond=#00FFFFFF
            // (transparent restaure) mais condition fausse :
            // enfantsAvant varie selon le moment ou le badge
            // s'attache. Contrat reel : surface partie
            // (enfants <= avant) ET fond restaure.
            bool restaure = await AnimAide.AttendreCondition(ctx,
                () => racine is Panel pr
                    && pr.Children.Count <= enfantsAvant
                    && pr.Background != null, 4000);
            ctx.Journal($"ANIM-69 : apres attente enfants={(racine as Panel)?.Children.Count} avant={enfantsAvant} fond={(racine as Panel)?.Background} IsMouseOver={bouton.IsMouseOver}");
            ctx.Verifier(restaure,
                "ANIM-69 : restauration surface jamais arrivee");
            int enfantsApres = racine is Panel p1 ? p1.Children.Count : -2;
            ctx.Verifier(enfantsApres <= enfantsAvant,
                $"ANIM-69 : surface de hit-test survivante (enfants {enfantsAvant} -> {enfantsApres})");
            ctx.Verifier(racine is Panel panneauRacine
                    && panneauRacine.Background != null,
                "ANIM-69 : fond transparent d'ancre non restaure");
            ctx.Verifier(ToucheBouton(new Point(2, milieuY)),
                "ANIM-69 : bouton non cliquable a sa place apres retour");
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimationManager.Stop(bouton);
        }
        ctx.Journal("ANIM-69 : clic = visuel deplace, restauration exacte");
    }
}

public sealed class Anim70LiquidTiltClip : ScenarioBase
{
    public override string Id => "ANIM-70";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "LiquidWave/TiltShine (v0.2.7) : clip fixe, reflet aux coins de la carte";
    public override string Controle => "ProgressBar/Card";
    public override string Description =>
        "LiquidWave : le clip des rayures est sur un conteneur non " +
        "transforme (avant il defilait avec les rayures), rect " +
        "stable pendant le defilement, borne au remplissage. " +
        "TiltShine : clip du reflet = boite de la carte, adorner " +
        "lie au transform de la carte (coins suivis).";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var barre = new ProgressBarCustom
        {
            Width = 420, Height = 24, Minimum = 0, Maximum = 100,
            Value = 35, HorizontalAlignment = HorizontalAlignment.Left,
        };
        Animations.SetStateChangedAnimation(barre, "LiquidWave");
        Animations.SetAnimationDuration(barre, 2000);
        var carte = new CardCustom
        {
            Title = "TiltShine", Content = "Reflet aux coins",
            Width = 340, Height = 110,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Animations.SetHoverAnimation(carte, "TiltShine");
        var panneau = new StackPanel();
        panneau.Children.Add(barre);
        panneau.Children.Add(carte);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        var curseurInitial = AnimAide.CurseurActuel();
        try
        {
            barre.Value = 60;
            await ctx.AttendreAsync(160);
            var groupe = AnimAide.DescendantsAdorners(barre)
                .OfType<Canvas>().FirstOrDefault(c => c.Clip is RectangleGeometry);
            ctx.Verifier(groupe != null, "ANIM-70 : groupe rayures sans clip");
            ctx.Verifier(groupe!.RenderTransform == null
                    || groupe.RenderTransform == Transform.Identity,
                "ANIM-70 : clip LiquidWave sur element transforme (clip deplace)");
            Rect clip1 = ((RectangleGeometry)groupe.Clip!).Rect;
            FrameworkElement? remplissage =
                AnimAide.Partie(barre, "PART_FillBorder");
            ctx.Verifier(Math.Abs(clip1.Width
                    - (remplissage?.ActualWidth ?? 0)) <= 3,
                $"ANIM-70 : clip rayures {clip1.Width:F1} != remplissage {remplissage?.ActualWidth:F1}");
            await ctx.AttendreAsync(350);
            Rect clip2 = groupe.Clip is RectangleGeometry geo
                ? geo.Rect : Rect.Empty;
            ctx.Journal($"ANIM-70 : clip rayures {clip1} -> {clip2}");
            ctx.Verifier(Math.Abs(clip2.X - clip1.X) < 0.01
                    && Math.Abs(clip2.Width - clip1.Width) < 0.01,
                "ANIM-70 : clip LiquidWave bouge pendant le defilement");
            AnimationManager.Stop(barre);

            AnimAide.DeplacerCurseur(carte, 0.5, 0.5);
            await ctx.AttendreAsync(120);
            AnimAide.Souris(carte, System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(carte, System.Windows.Input.Mouse.MouseMoveEvent);
            bool reflet = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.Adorners(carte) > 0, 3000);
            ctx.Verifier(reflet, "ANIM-70 : reflet TiltShine absent");
            await ctx.PomperAsync();
            var grille = AnimAide.DescendantsAdorners(carte)
                .OfType<Grid>().FirstOrDefault(g => g.Clip != null);
            ctx.Verifier(grille?.Clip != null,
                "ANIM-70 : reflet sans clip aux coins");
            Rect bornes = grille!.Clip!.Bounds;
            ctx.Journal($"ANIM-70 : clip reflet {bornes}, carte {carte.ActualWidth:F0}x{carte.ActualHeight:F0}");
            ctx.Verifier(Math.Abs(bornes.Width - carte.ActualWidth) <= 1
                    && Math.Abs(bornes.Height - carte.ActualHeight) <= 1,
                "ANIM-70 : clip reflet hors boite de la carte");
            Adorner[]? adorners = AdornerLayer.GetAdornerLayer(carte)
                ?.GetAdorners(carte);
            // Contrat reel : la geometrie de l'adorner suit
            // celle de la carte (matrices egales). ReferenceEquals
            // est faux en CI 424 : la liaison WPF d'un Freezable
            // (Transform) livre un clone, pas l'objet source.
            Matrix matriceCarte = carte.RenderTransform.Value;
            Matrix matriceAdorner = adorners is { Length: > 0 }
                ? adorners[0].RenderTransform.Value : Matrix.Identity;
            ctx.Journal($"ANIM-70 : matrice carte {matriceCarte} adorner {matriceAdorner}");
            // Contrat reel (v0.2.8) : bornes de l'adorner
            // dans la couche = bornes de la carte inclinee
            // (centre + taille). La matrice brute inclut la
            // translation de couche (CI 425 : offset
            // 415,96/109,98) : comparer M11/M22 ne prouvait
            // ni le centre ni la taille a l'ecran.
            AdornerLayer couche70 = AdornerLayer.GetAdornerLayer(carte)!;
            Rect bornesCarte = carte.TransformToVisual(couche70)
                .TransformBounds(new Rect(0, 0,
                    carte.ActualWidth, carte.ActualHeight));
            Rect bornesReflet = adorners is { Length: > 0 }
                ? adorners[0].TransformToVisual(couche70)
                    .TransformBounds(new Rect(0, 0,
                        adorners[0].ActualWidth,
                        adorners[0].ActualHeight))
                : Rect.Empty;
            ctx.Journal($"ANIM-70 : bornes carte={bornesCarte} adorner={bornesReflet}");
            ctx.Verifier(adorners != null && adorners.Length > 0
                    && Math.Abs(bornesReflet.X - bornesCarte.X) <= 1.5
                    && Math.Abs(bornesReflet.Y - bornesCarte.Y) <= 1.5
                    && Math.Abs(bornesReflet.Width - bornesCarte.Width) <= 2
                    && Math.Abs(bornesReflet.Height - bornesCarte.Height) <= 2,
                $"ANIM-70 : adorner TiltShine ne suit pas la carte (adorner={bornesReflet}, carte={bornesCarte})");
            AnimAide.Souris(carte, System.Windows.Input.Mouse.MouseLeaveEvent);
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimationManager.Stop(barre);
            AnimationManager.Stop(carte);
        }
        ctx.Journal("ANIM-70 : clip LiquidWave fixe, reflet aux coins");
    }
}

public sealed class Anim71PixelTexteChamp : ScenarioBase
{
    public override string Id => "ANIM-71";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Pixel + texte champ (v0.2.7) : ProgressBar/Circular symétriques, AnimatedText aligné";
    public override string Controle => "ProgressBar/CircularProgressBar/TextBox";
    public override string Description =>
        "ProgressBar 301 px a 33 % : remplissage cale pixel " +
        "physique, coins droits plats (pas d'encoche de vide), " +
        "100 % exact. Circular 121 px : diametre cale, marges " +
        "gauche/droite egales, arc centre. AnimatedText sur " +
        "TextBox : surcouche centree verticalement comme le " +
        "texte reel, pas au coin superieur gauche.";
    public override long SeuilLentMs => 14000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var barre = new ProgressBarCustom
        {
            Width = 301, Height = 28, Minimum = 0, Maximum = 100,
            Value = 33, CornerRadius = new CornerRadius(9),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var anneau = new CircularProgressBarCustom
        {
            Width = 121, Height = 121, Minimum = 0, Maximum = 100,
            Value = 100, HorizontalAlignment = HorizontalAlignment.Left,
        };
        var champ = new TextBoxCustom
        {
            Width = 320, Height = 42, FontSize = 16,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Animations.SetAnimatedText(champ, "Champ : 128 films");
        var panneau = new StackPanel();
        panneau.Children.Add(barre);
        panneau.Children.Add(anneau);
        panneau.Children.Add(champ);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();

        double echelle = VisualTreeHelper.GetDpi(barre).DpiScaleX;
        Border? remplissage = AnimAide.Partie(barre, "PART_FillBorder") as Border;
        Border? piste = AnimAide.Partie(barre, "PART_TrackBorder") as Border;
        ctx.Verifier(remplissage != null && piste != null,
            "ANIM-71 : parties ProgressBar introuvables");
        double pixels = remplissage!.Width * echelle;
        ctx.Journal($"ANIM-71 : remplissage {remplissage.Width:F2} px logiques, {pixels:F2} physiques (DPI {echelle:F2})");
        ctx.Verifier(Math.Abs(pixels - Math.Round(pixels)) < 0.01,
            "ANIM-71 : remplissage non cale sur le pixel physique");
        ctx.Verifier(Math.Abs(remplissage.CornerRadius.TopLeft - 9) < 0.01
                && remplissage.CornerRadius.TopRight == 0
                && remplissage.CornerRadius.BottomRight == 0,
            $"ANIM-71 : coins du remplissage {remplissage.CornerRadius} (gauche piste, droite plats attendus)");
        barre.Value = 100;
        await ctx.PomperAsync();
        ctx.Verifier(Math.Abs(remplissage.Width - barre.ActualWidth) < 0.01
                && Math.Abs(remplissage.Width - piste!.ActualWidth) < 0.01,
            $"ANIM-71 : 100 % remplissage {remplissage.Width:F1} != piste {piste!.ActualWidth:F1} (zone vide survivante)");
        ctx.Verifier(Math.Abs(remplissage.CornerRadius.TopRight - 9) < 0.01,
            "ANIM-71 : coins droits non restaures a 100 %");

        var pisteAnneau = AnimAide.Partie(anneau, "PART_TrackEllipse")
            as System.Windows.Shapes.Ellipse;
        var arc = AnimAide.Partie(anneau, "PART_FillPath")
            as System.Windows.Shapes.Path;
        ctx.Verifier(pisteAnneau != null && arc?.Data != null,
            "ANIM-71 : parties Circular introuvables");
        double diametrePixels = pisteAnneau!.Width * echelle;
        ctx.Verifier(Math.Abs(diametrePixels - Math.Round(diametrePixels)) < 0.01,
            "ANIM-71 : diametre Circular non cale sur le pixel physique");
        Point coinPiste = pisteAnneau.TranslatePoint(new Point(0, 0), anneau);
        double margeGauche = coinPiste.X;
        double margeDroite = anneau.ActualWidth
            - (coinPiste.X + pisteAnneau.ActualWidth);
        ctx.Journal($"ANIM-71 : Circular marges G={margeGauche:F2} D={margeDroite:F2} diametre={pisteAnneau.Width:F2}");
        ctx.Verifier(Math.Abs(margeGauche - margeDroite) <= 0.51,
            $"ANIM-71 : marges Circular asymetriques G={margeGauche:F2} D={margeDroite:F2}");
        ctx.Verifier(Math.Abs(arc!.Data!.Bounds.X
                - (anneau.ActualWidth - arc.Data.Bounds.Width) / 2) < 0.01,
            "ANIM-71 : arc Circular non centre horizontalement");

        // AnimatedText champ : surcouche alignee sur le texte
        // reel (centre vertical), pas coin superieur gauche.
        Animations.SetAnimatedText(champ, "Champ : 256 films");
        await ctx.AttendreAsync(80);
        var surcouche = AnimAide.DescendantsAdorners(champ)
            .OfType<TextBlock>().FirstOrDefault();
        FrameworkElement? hote = AnimAide.Partie(champ, "PART_ContentHost");
        ctx.Verifier(surcouche != null && hote != null,
            "ANIM-71 : surcouche AnimatedText ou hote absent");
        Point coinHote = hote!.TranslatePoint(new Point(0, 0), champ);
        ctx.Journal($"ANIM-71 : surcouche Padding={surcouche!.Padding}, hote coin={coinHote} taille={hote.ActualWidth:F0}x{hote.ActualHeight:F0}");
        // Contrat v0.2.8 (rapport Samuel) : X = glyphe reel,
        // donc Padding.Left = coin hote + marge interne du
        // champ (CI 431 : 18,0 vs hote 8,0), jamais le bord
        // gauche de l'hote. ANIM-73 assert le rect glyphe exact.
        ctx.Verifier(surcouche.Padding.Left > coinHote.X + 2
                && surcouche.Padding.Left <= coinHote.X + 14,
            $"ANIM-71 : surcouche X hors glyphe reel ({surcouche.Padding.Left:F1} vs hote {coinHote.X:F1})");
        ctx.Verifier(surcouche.Padding.Top > coinHote.Y + 2,
            $"ANIM-71 : surcouche collee en haut (Padding.Top={surcouche.Padding.Top:F1}, hote Y={coinHote.Y:F1}) — saut coin superieur gauche");
        bool fini = await AnimAide.AttendreCondition(ctx,
            () => AnimAide.Adorners(champ) == 0, 3000);
        ctx.Verifier(fini && champ.Text == "Champ : 256 films",
            "ANIM-71 : transition AnimatedText non terminee proprement");
        ctx.Journal("ANIM-71 : pixel symetrique, texte champ aligne");
    }
}

// =====================================================================
// ANIM-72..76 (v0.2.8, rapport Samuel v0.2.7, equipe A) :
// Ring qui suit le bouton (survol Scale + echelle interne du
// clic), AnimatedText/Number X reel du champ, CursorSpotlight
// bordure reduite au clic, RippleOut centre/taille pendant le
// rebond, TiltShine shine qui suit la carte et la souris.
// Denominateur : 513 + 5 = 518 (avant integration equipe B).
// =====================================================================

public sealed class Anim72RingSuitBouton : ScenarioBase
{
    public override string Id => "ANIM-72";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Ring (v0.2.8) : suit le bouton au survol Scale et au clic tenu";
    public override string Controle => "Button";
    public override string Description =>
        "AnimationBrush exemples 1/3 : Ring de focus centre et a la " +
        "taille du bouton pendant le survol Scale (transform anime, " +
        "aucun layout) et pendant le clic tenu (echelle interne " +
        "0,97 de PART_RootGrid). Bornes adorner = bornes bouton / " +
        "bordure visuelle, pas l'instantane de layout.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
        {
            Content = "Ring suit", Width = 380, Height = 46,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Animations.SetFocusAnimation(bouton, "Ring");
        Animations.SetHoverAnimation(bouton, "Scale");
        Animations.SetPressAnimation(bouton, "None");
        Animations.SetAnimationBrush(bouton,
            new SolidColorBrush(Color.FromRgb(0xF9, 0x73, 0x16)));
        Animations.SetAnimationIntensity(bouton, 2);
        Animations.SetAnimationDuration(bouton, 300);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        bouton.UpdateLayout();
        await ctx.PomperAsync();
        try
        {
            bouton.Focus();
            await ctx.PomperAsync();
            ctx.Verifier(AnimAide.Adorners(bouton) >= 1,
                "ANIM-72 : adorner Ring absent au focus");
            AnimAide.Souris(bouton,
                System.Windows.Input.Mouse.MouseEnterEvent);
            bool agrandi = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.EchelleX(bouton) > 1.04, 3000);
            ctx.Verifier(agrandi,
                "ANIM-72 : Scale de survol jamais arrive (echelle <= 1,04)");
            await ctx.AttendreAsync(150);
            AdornerLayer couche = AdornerLayer.GetAdornerLayer(bouton)!;
            Adorner adorner = couche.GetAdorners(bouton)![0];
            Rect bornesBouton = bouton.TransformToVisual(couche)
                .TransformBounds(new Rect(0, 0,
                    bouton.ActualWidth, bouton.ActualHeight));
            Rect bornesRing = adorner.TransformToVisual(couche)
                .TransformBounds(new Rect(0, 0,
                    adorner.ActualWidth, adorner.ActualHeight));
            ctx.Journal($"ANIM-72 : survol echelle={AnimAide.EchelleX(bouton):F3} " +
                $"bouton={bornesBouton} ring={bornesRing}");
            ctx.Verifier(Math.Abs(bornesRing.X - bornesBouton.X) <= 1.5
                    && Math.Abs(bornesRing.Y - bornesBouton.Y) <= 1.5
                    && Math.Abs(bornesRing.Width - bornesBouton.Width) <= 2
                    && Math.Abs(bornesRing.Height - bornesBouton.Height) <= 2,
                $"ANIM-72 : Ring pas centre/taille pendant le survol (ring={bornesRing}, bouton={bornesBouton})");
            AnimAide.Souris(bouton,
                System.Windows.Input.Mouse.MouseLeaveEvent);
            bool revenu = await AnimAide.AttendreCondition(ctx,
                () => Math.Abs(AnimAide.EchelleX(bouton) - 1) < 0.005,
                3000);
            ctx.Verifier(revenu,
                "ANIM-72 : echelle de survol non revenue a 1");

            // Clic tenu : echelle interne 0,97 (PART_RootGrid),
            // le Ring epouse la bordure visuelle reduite.
            bouton.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, 0,
                System.Windows.Input.MouseButton.Left)
            {
                RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent,
                Source = bouton,
            });
            await ctx.AttendreAsync(200);
            Border? anneau = AnimAide.BordAdorner(bouton);
            FrameworkElement? bordure =
                AnimAide.Partie(bouton, "PART_GlowBorder");
            ctx.Verifier(anneau != null && bordure != null,
                "ANIM-72 : anneau ou PART_GlowBorder introuvable au clic");
            Rect rectAnneau = anneau!.TransformToVisual(bouton)
                .TransformBounds(new Rect(0, 0,
                    anneau.ActualWidth, anneau.ActualHeight));
            Rect rectBordure = bordure!.TransformToAncestor(bouton)
                .TransformBounds(new Rect(0, 0,
                    bordure.ActualWidth, bordure.ActualHeight));
            ctx.Journal($"ANIM-72 : clic tenu anneau={rectAnneau} bordure={rectBordure}");
            ctx.Verifier(rectBordure.Width < bouton.ActualWidth - 5,
                "ANIM-72 : echelle interne du clic absente (test non discriminant)");
            ctx.Verifier(Math.Abs(rectAnneau.X - rectBordure.X) <= 1.5
                    && Math.Abs(rectAnneau.Width - rectBordure.Width) <= 2,
                $"ANIM-72 : Ring en taille normale pendant le clic tenu (anneau={rectAnneau}, bordure={rectBordure})");
            bouton.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, 0,
                System.Windows.Input.MouseButton.Left)
            {
                RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent,
                Source = bouton,
            });
            await ctx.AttendreAsync(150);
        }
        finally
        {
            AnimationManager.Stop(bouton);
        }
        ctx.Journal("ANIM-72 : Ring centre/taille survol + clic tenu");
    }
}

public sealed class Anim73AnimatedTextXReel : ScenarioBase
{
    public override string Id => "ANIM-73";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "AnimatedText/Number (v0.2.8) : surcouche sur le X reel du champ";
    public override string Controle => "TextBox";
    public override string Description =>
        "Surcouche alignee sur le premier glyphe reel " +
        "(GetRectFromCharacterIndex, marge interne TextBoxView " +
        "comprise) en X et en Y, AnimatedText et AnimatedNumber. " +
        "Avant : coin de l'hote, texte sur le bord gauche.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var champ = new TextBoxCustom
        {
            Width = 320, Height = 42, FontSize = 16,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var champNombre = new TextBoxCustom
        {
            Width = 320, Height = 42, FontSize = 16,
            Margin = new Thickness(0, 10, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Animations.SetAnimatedText(champ, "Champ : 128 films");
        Animations.SetAnimatedNumber(champNombre, 128);
        var panneau = new StackPanel();
        panneau.Children.Add(champ);
        panneau.Children.Add(champNombre);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.PomperAsync();
        try
        {
            Animations.SetAnimatedText(champ, "Champ : 256 films");
            await ctx.AttendreAsync(80);
            var surcouche = AnimAide.DescendantsAdorners(champ)
                .OfType<TextBlock>().FirstOrDefault();
            ctx.Verifier(surcouche != null,
                "ANIM-73 : surcouche AnimatedText absente");
            Rect glyphe = champ.GetRectFromCharacterIndex(0);
            ctx.Journal($"ANIM-73 : texte Padding={surcouche!.Padding} glyphe={glyphe}");
            ctx.Verifier(Math.Abs(surcouche.Padding.Left - glyphe.X) <= 1
                    && Math.Abs(surcouche.Padding.Top - glyphe.Y) <= 1.5,
                $"ANIM-73 : surcouche AnimatedText hors glyphe reel (Padding={surcouche.Padding}, glyphe={glyphe})");
            bool fini = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.Adorners(champ) == 0, 3000);
            ctx.Verifier(fini && champ.Text == "Champ : 256 films",
                "ANIM-73 : transition AnimatedText non terminee");

            Animations.SetAnimatedNumber(champNombre, 256);
            await ctx.AttendreAsync(80);
            var surcoucheNombre = AnimAide.DescendantsAdorners(champNombre)
                .OfType<TextBlock>().FirstOrDefault();
            ctx.Verifier(surcoucheNombre != null,
                "ANIM-73 : surcouche AnimatedNumber absente");
            Rect glypheNombre = champNombre.GetRectFromCharacterIndex(0);
            ctx.Journal($"ANIM-73 : nombre Padding={surcoucheNombre!.Padding} glyphe={glypheNombre}");
            ctx.Verifier(Math.Abs(surcoucheNombre.Padding.Left - glypheNombre.X) <= 1
                    && Math.Abs(surcoucheNombre.Padding.Top - glypheNombre.Y) <= 1.5,
                $"ANIM-73 : surcouche AnimatedNumber hors glyphe reel (Padding={surcoucheNombre.Padding}, glyphe={glypheNombre})");
            fini = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.Adorners(champNombre) == 0, 3000);
            ctx.Verifier(fini,
                "ANIM-73 : transition AnimatedNumber non terminee");
        }
        finally
        {
            AnimationManager.Stop(champ);
            AnimationManager.Stop(champNombre);
        }
        ctx.Journal("ANIM-73 : surcouche sur le glyphe reel, texte + nombre");
    }
}

public sealed class Anim74SpotlightBordurePressee : ScenarioBase
{
    public override string Id => "ANIM-74";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "CursorSpotlight (v0.2.8) : bordure reduite au clic, pas la normale";
    public override string Controle => "Border/Button";
    public override string Description =>
        "Bouton appuye sans mouvement de souris : un seul trait, " +
        "a la taille visuelle reduite (echelle interne 0,97), " +
        "aucun trait en taille normale. Avant : rect du controle " +
        "+ bordure interne = deux traits, normale eclairee.";
    public override long SeuilLentMs => 16000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom
        {
            Content = "Presse-moi", Width = 320, Height = 52,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var zone = new Border
        {
            Width = 520, Height = 230,
            Background = Brushes.WhiteSmoke,
            BorderBrush = Brushes.Gray, BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = bouton,
        };
        Animations.SetSpotlightRadius(zone, 220);
        Animations.SetSpotlightOpacity(zone, 0.35);
        Animations.SetCursorSpotlight(zone, true);
        ctx.Zone.Children.Add(zone);
        await ctx.PomperAsync();
        zone.UpdateLayout();
        await ctx.PomperAsync();
        var curseurInitial = AnimAide.CurseurActuel();
        try
        {
            AnimAide.DeplacerCurseur(bouton, 0.5, 0.5);
            await ctx.AttendreAsync(120);
            AnimAide.Souris(zone,
                System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(zone,
                System.Windows.Input.Mouse.PreviewMouseMoveEvent);
            bool visible = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.TraitsBordures(zone) >= 1, 3000);
            ctx.Verifier(visible,
                "ANIM-74 : aucune bordure illuminee avant le clic");

            bouton.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, 0,
                System.Windows.Input.MouseButton.Left)
            {
                RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent,
                Source = bouton,
            });
            // Aucun mouvement de souris : le suivi par image
            // doit recaler le trait tout seul.
            await ctx.AttendreAsync(350);
            FrameworkElement? bordure =
                AnimAide.Partie(bouton, "PART_GlowBorder");
            ctx.Verifier(bordure != null,
                "ANIM-74 : PART_GlowBorder introuvable");
            Rect rectVisuel = bordure!.TransformToAncestor(zone)
                .TransformBounds(new Rect(0, 0,
                    bordure.ActualWidth, bordure.ActualHeight));
            var traitsBouton = AnimAide.TraitsDetails(zone)
                .Where(t => t.Rect.Width > 280 && t.Rect.Width < 360)
                .ToList();
            ctx.Journal($"ANIM-74 : visuel={rectVisuel} traits bouton=" +
                string.Join(" ; ", traitsBouton.Select(t => t.Rect.ToString())));
            ctx.Verifier(rectVisuel.Width < bouton.ActualWidth - 5,
                "ANIM-74 : echelle interne du clic absente (test non discriminant)");
            ctx.Verifier(traitsBouton.Count == 1,
                $"ANIM-74 : {traitsBouton.Count} traits sur le bouton presse (1 attendu, doublon normale+reduite ?)");
            ctx.Verifier(traitsBouton.Count == 1
                    && Math.Abs(traitsBouton[0].Rect.Width
                        - rectVisuel.Width) <= 3
                    && Math.Abs(traitsBouton[0].Rect.X
                        - rectVisuel.X) <= 3,
                $"ANIM-74 : trait en taille normale pendant le clic (trait={(traitsBouton.Count == 1 ? traitsBouton[0].Rect : Rect.Empty)}, visuel={rectVisuel})");
            bouton.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, 0,
                System.Windows.Input.MouseButton.Left)
            {
                RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent,
                Source = bouton,
            });
            await ctx.AttendreAsync(200);
            AnimAide.Souris(zone,
                System.Windows.Input.Mouse.MouseLeaveEvent);
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            Animations.SetCursorSpotlight(zone, false);
            AnimationManager.Stop(zone);
            AnimationManager.Stop(bouton);
        }
        ctx.Journal("ANIM-74 : spotlight suit la bordure reduite au clic");
    }
}

public sealed class Anim75RippleOutCentre : ScenarioBase
{
    public override string Id => "ANIM-75";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "RippleOut catalogue (v0.2.8) : centre et taille pendant le rebond";
    public override string Controle => "Button";
    public override string Description =>
        "Play RippleOut sur la cible catalogue (rebond d'echelle " +
        "ButtonCustom) : le centre de l'ellipse reste sur le " +
        "centre du bouton et son diametre suit l'echelle du " +
        "bouton en pleine action. Vrai bug librairie (adorner " +
        "instantane), pas l'exemple vitrine.";
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var cible = new ButtonCustom
        {
            Content = "Cible", Width = 260, Height = 52,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Animations.SetAnimationDuration(cible, 350);
        Animations.SetAnimationIntensity(cible, 2);
        ctx.Zone.Children.Add(cible);
        await ctx.PomperAsync();
        cible.UpdateLayout();
        await ctx.PomperAsync();
        try
        {
            ctx.Verifier(AnimationManager.Play(cible, "RippleOut"),
                "ANIM-75 : RippleOut refuse");
            // Creux du rebond : echelle ~0,91 a 35 % de 560 ms.
            bool creux = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.EchelleX(cible) < 0.95, 3000);
            ctx.Verifier(creux,
                "ANIM-75 : rebond RippleOut jamais arrive (echelle >= 0,95)");
            var ellipse = AnimAide.DescendantsAdorners(cible)
                .OfType<System.Windows.Shapes.Ellipse>().FirstOrDefault();
            ctx.Verifier(ellipse != null,
                "ANIM-75 : ellipse RippleOut absente en pleine action");
            AdornerLayer couche = AdornerLayer.GetAdornerLayer(cible)!;
            Rect bornesCible = cible.TransformToVisual(couche)
                .TransformBounds(new Rect(0, 0,
                    cible.ActualWidth, cible.ActualHeight));
            Rect bornesEllipse = ellipse!.TransformToVisual(couche)
                .TransformBounds(new Rect(0, 0,
                    ellipse.ActualWidth, ellipse.ActualHeight));
            Point centreCible = new(
                bornesCible.X + bornesCible.Width / 2,
                bornesCible.Y + bornesCible.Height / 2);
            Point centreEllipse = new(
                bornesEllipse.X + bornesEllipse.Width / 2,
                bornesEllipse.Y + bornesEllipse.Height / 2);
            double ratioAttendu = ellipse.Width / cible.ActualWidth;
            double ratioReel = bornesEllipse.Width / bornesCible.Width;
            ctx.Journal($"ANIM-75 : echelle={AnimAide.EchelleX(cible):F3} " +
                $"centre cible={centreCible} ellipse={centreEllipse} " +
                $"ratio={ratioReel:F3} attendu={ratioAttendu:F3}");
            ctx.Verifier(Math.Abs(centreEllipse.X - centreCible.X) <= 2
                    && Math.Abs(centreEllipse.Y - centreCible.Y) <= 2,
                $"ANIM-75 : RippleOut decentre en pleine action (ellipse={centreEllipse}, cible={centreCible})");
            // L'ellipse grandit aussi par sa propre echelle
            // locale : le ratio ne peut que croitre depuis
            // 0,12 x ratioAttendu ; borne haute = ratioAttendu
            // (echelle locale 1) + tolerance. Un adorner
            // instantane donne ratioAttendu / echelle bouton
            // (> borne au creux du rebond).
            ctx.Verifier(ratioReel <= ratioAttendu * 1.02 + 0.01,
                $"ANIM-75 : RippleOut ne suit pas l'echelle du bouton (ratio={ratioReel:F3}, attendu <= {ratioAttendu:F3})");
            bool retire = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.Adorners(cible) == 0, 5000);
            ctx.Verifier(retire,
                "ANIM-75 : adorner RippleOut survivant apres l'effet");
        }
        finally
        {
            AnimationManager.Stop(cible);
        }
        ctx.Journal("ANIM-75 : RippleOut centre et a l'echelle en pleine action");
    }
}

public sealed class Anim76TiltShineSuit : ScenarioBase
{
    public override string Id => "ANIM-76";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "TiltShine Card (v0.2.8) : shine suit la carte et la souris";
    public override string Controle => "Card";
    public override string Description =>
        "Survol TiltShine : le reflet traverse avec la souris " +
        "(gauche -> droite) et ses bornes epousent la carte " +
        "inclinee (cisaillement/echelle/translation), pas un " +
        "emplacement fixe axis-aligne.";
    public override long SeuilLentMs => 16000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var carte = new CardCustom
        {
            Title = "TiltShine", Content = "Reflet qui suit",
            Width = 360, Height = 110,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Animations.SetHoverAnimation(carte, "TiltShine");
        Animations.SetAnimationIntensity(carte, 2);
        Animations.SetAnimationDuration(carte, 300);
        ctx.Zone.Children.Add(carte);
        await ctx.PomperAsync();
        carte.UpdateLayout();
        await ctx.PomperAsync();
        var curseurInitial = AnimAide.CurseurActuel();
        try
        {
            AnimAide.DeplacerCurseur(carte, 0.15, 0.5);
            await ctx.AttendreAsync(120);
            AnimAide.Souris(carte,
                System.Windows.Input.Mouse.MouseEnterEvent);
            AnimAide.Souris(carte,
                System.Windows.Input.Mouse.MouseMoveEvent);
            bool reflet = await AnimAide.AttendreCondition(ctx,
                () => AnimAide.Adorners(carte) > 0, 3000);
            ctx.Verifier(reflet, "ANIM-76 : reflet TiltShine absent");
            await ctx.AttendreAsync(600);
            var voile = AnimAide.DescendantsAdorners(carte)
                .OfType<System.Windows.Shapes.Rectangle>()
                .FirstOrDefault();
            ctx.Verifier(voile != null,
                "ANIM-76 : voile du reflet introuvable");
            double xGauche = voile!.RenderTransform
                is TranslateTransform tGauche ? tGauche.X : double.NaN;
            ctx.Journal($"ANIM-76 : reflet a gauche X={xGauche:F1}");

            AnimAide.DeplacerCurseur(carte, 0.85, 0.5);
            await ctx.AttendreAsync(80);
            AnimAide.Souris(carte,
                System.Windows.Input.Mouse.MouseMoveEvent);
            bool traverse = await AnimAide.AttendreCondition(ctx,
                () => voile.RenderTransform is TranslateTransform t
                    && t.X > xGauche + 120, 3000);
            double xDroite = voile.RenderTransform
                is TranslateTransform tDroite ? tDroite.X : double.NaN;
            ctx.Journal($"ANIM-76 : reflet a droite X={xDroite:F1}");
            ctx.Verifier(traverse,
                $"ANIM-76 : shine fixe dans son emplacement (X {xGauche:F1} -> {xDroite:F1})");
            await ctx.AttendreAsync(400);
            AdornerLayer couche = AdornerLayer.GetAdornerLayer(carte)!;
            Adorner adorner = couche.GetAdorners(carte)![0];
            Rect bornesCarte = carte.TransformToVisual(couche)
                .TransformBounds(new Rect(0, 0,
                    carte.ActualWidth, carte.ActualHeight));
            Rect bornesAdorner = adorner.TransformToVisual(couche)
                .TransformBounds(new Rect(0, 0,
                    adorner.ActualWidth, adorner.ActualHeight));
            ctx.Journal($"ANIM-76 : bornes carte={bornesCarte} adorner={bornesAdorner}");
            ctx.Verifier(Math.Abs(bornesAdorner.X - bornesCarte.X) <= 1.5
                    && Math.Abs(bornesAdorner.Y - bornesCarte.Y) <= 1.5
                    && Math.Abs(bornesAdorner.Width - bornesCarte.Width) <= 2
                    && Math.Abs(bornesAdorner.Height - bornesCarte.Height) <= 2,
                $"ANIM-76 : shine pas incline avec la carte (adorner={bornesAdorner}, carte={bornesCarte})");
            AnimAide.Souris(carte,
                System.Windows.Input.Mouse.MouseLeaveEvent);
            await ctx.PomperAsync();
            ctx.Verifier(AnimAide.Adorners(carte) == 0,
                "ANIM-76 : reflet survivant apres MouseLeave");
        }
        finally
        {
            AnimAide.RestaurerCurseur(curseurInitial);
            AnimationManager.Stop(carte);
        }
        ctx.Journal("ANIM-76 : shine suit souris + inclinaison carte");
    }
}
// =====================================================================
// ANIM-77/73 (v0.2.8, rapport v0.2.7 Samuel, equipe B, renumerote integration) : FillBrush
// affleurant — ProgressBar (snapping rendu piste/remplissage/cadre,
// bords partages identiques, RTL, indetermine) et Circular
// (diametre exterieur = taille calee pixel, plus de rentree 1 px).
// =====================================================================

public sealed class Anim77ProgressBarAffleurant : ScenarioBase
{
    public override string Id => "ANIM-77";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "ProgressBar FillBrush affleurant (v0.2.8) : snapping, bords piste = remplissage, RTL";
    public override string Controle => "ProgressBarCustom";
    public override string Description =>
        "Hauteur impaire 25 / BarHeight 18 (centrage fractionnaire) : " +
        "piste, remplissage et cadre SnapsToDevicePixels (sans quoi les " +
        "bords anticreneles sur la piste se lisent comme 1 px manquant), " +
        "bords haut/bas/gauche du remplissage = ceux de la piste a 33 % " +
        "et a 100 % (droite affleurante, aucun debordement), RTL " +
        "affleurant a droite, bloc indetermine a hauteur BarHeight.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var barre = new ProgressBarCustom
        {
            Width = 301, Height = 25, Minimum = 0, Maximum = 100,
            Value = 33, HorizontalAlignment = HorizontalAlignment.Left,
        };
        ctx.Zone.Children.Add(barre);
        await ctx.PomperAsync();
        barre.UpdateLayout();
        await ctx.PomperAsync();

        Border? piste = AnimAide.Partie(barre, "PART_TrackBorder") as Border;
        Border? remplissage = AnimAide.Partie(barre, "PART_FillBorder") as Border;
        Border? cadre = AnimAide.Partie(barre, "PART_FrameBorder") as Border;
        ctx.Verifier(piste != null && remplissage != null && cadre != null,
            "ANIM-77 : parties ProgressBar introuvables");
        ctx.Verifier(piste!.SnapsToDevicePixels
                && remplissage!.SnapsToDevicePixels
                && cadre!.SnapsToDevicePixels,
            "ANIM-77 : piste/remplissage/cadre sans SnapsToDevicePixels " +
            "(bords anticreneles = 1 px pale de tous les bords)");

        // Rectangle visuel dans les coordonnees du controle :
        // TransformBounds suit le miroir RTL.
        Rect RectVisuel(FrameworkElement e) => e.TransformToAncestor(barre)
            .TransformBounds(new Rect(0, 0, e.ActualWidth, e.ActualHeight));
        Rect rectPiste = RectVisuel(piste!);
        Rect rectFill = RectVisuel(remplissage!);
        ctx.Journal($"ANIM-77 : piste={rectPiste}, remplissage={rectFill}");
        ctx.Verifier(Math.Abs(rectFill.Left - rectPiste.Left) < 0.01
                && Math.Abs(rectFill.Top - rectPiste.Top) < 0.01
                && Math.Abs(rectFill.Bottom - rectPiste.Bottom) < 0.01,
            "ANIM-77 : bords gauche/haut/bas du remplissage != piste (retrait)");
        ctx.Verifier(rectFill.Right <= rectPiste.Right + 0.01,
            "ANIM-77 : remplissage partiel deborde de la piste a droite");

        barre.Value = 100;
        await ctx.PomperAsync();
        barre.UpdateLayout();
        rectFill = RectVisuel(remplissage!);
        ctx.Verifier(Math.Abs(rectFill.Right - rectPiste.Right) < 0.01
                && Math.Abs(rectFill.Width - barre.ActualWidth) < 0.01,
            $"ANIM-77 : 100 % droite remplissage {rectFill.Right:F2} " +
            $"!= piste {rectPiste.Right:F2} (1 px manquant)");

        // RTL : le remplissage part de la droite, affleurant a droite.
        // Mesure en coordonnees zone (ecran) : TransformToAncestor(barre)
        // rend les coordonnees pre-miroir, le fill y reste a gauche.
        barre.FlowDirection = FlowDirection.RightToLeft;
        barre.Value = 25;
        await ctx.PomperAsync();
        barre.UpdateLayout();
        Rect RectZone(FrameworkElement e) => e.TransformToVisual(ctx.Zone)
            .TransformBounds(new Rect(0, 0, e.ActualWidth, e.ActualHeight));
        rectPiste = RectZone(piste!);
        rectFill = RectZone(remplissage!);
        ctx.Journal($"ANIM-77 : RTL piste={rectPiste}, remplissage={rectFill}");
        ctx.Verifier(Math.Abs(rectFill.Right - rectPiste.Right) < 0.01
                && rectFill.Left > rectPiste.Left + 0.01
                && Math.Abs(rectFill.Top - rectPiste.Top) < 0.01
                && Math.Abs(rectFill.Bottom - rectPiste.Bottom) < 0.01,
            "ANIM-77 : RTL remplissage non affleurant a droite");
        barre.FlowDirection = FlowDirection.LeftToRight;

        // Indetermine : bloc a hauteur BarHeight, clip visible.
        barre.IsIndeterminate = true;
        await ctx.PomperAsync();
        barre.UpdateLayout();
        Border? bloc = AnimAide.Partie(barre, "PART_IndeterminateBorder") as Border;
        ctx.Verifier(bloc != null
                && Math.Abs(bloc.ActualHeight - barre.BarHeight) < 0.01,
            $"ANIM-77 : bloc indetermine hauteur {bloc?.ActualHeight:F2} != BarHeight {barre.BarHeight:F2}");
        barre.IsIndeterminate = false;
        ctx.Journal("ANIM-77 : FillBrush affleurant, snapping piste/remplissage/cadre");
    }
}

public sealed class Anim78CircularAffleurant : ScenarioBase
{
    public override string Id => "ANIM-78";
    public override string Groupe => "Animations v0.2.0";
    public override string Titre => "Circular FillBrush affleurant (v0.2.8) : diametre exterieur = taille, marges < 1 px physique";
    public override string Controle => "CircularProgressBarCustom";
    public override string Description =>
        "Anneau 120, 121 et 160x120 a 100 %, 25 % et indetermine : " +
        "diametre exterieur piste = taille calee pixel physique (plancher), " +
        "sans la rentree de 1 px par cote (1 px manquant de tous les " +
        "bords), arc exterieur (bounds + epaisseur) = diametre piste, " +
        "centres confondus, aucun debordement.";
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        foreach ((double largeur, double hauteur) in
            new[] { (120.0, 120.0), (121.0, 121.0), (160.0, 120.0) })
        {
            var anneau = new CircularProgressBarCustom
            {
                Width = largeur, Height = hauteur,
                Minimum = 0, Maximum = 100, Value = 100,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            ctx.Zone.Children.Add(anneau);
            await ctx.PomperAsync();
            anneau.UpdateLayout();
            await ctx.PomperAsync();

            double echelle = VisualTreeHelper.GetDpi(anneau).DpiScaleX;
            double taille = Math.Min(anneau.ActualWidth, anneau.ActualHeight);
            double attendu = Math.Floor(taille * echelle) / echelle;
            var piste = AnimAide.Partie(anneau, "PART_TrackEllipse")
                as System.Windows.Shapes.Ellipse;
            var arc = AnimAide.Partie(anneau, "PART_FillPath")
                as System.Windows.Shapes.Path;
            ctx.Verifier(piste != null && arc?.Data != null,
                $"ANIM-78 : parties Circular introuvables a {largeur}x{hauteur}");
            ctx.Journal($"ANIM-78 : {largeur}x{hauteur} diametre={piste!.Width:F2} " +
                $"attendu={attendu:F2} (DPI {echelle:F2})");
            ctx.Verifier(Math.Abs(piste.Width - attendu) < 0.01
                    && Math.Abs(piste.Height - attendu) < 0.01,
                $"ANIM-78 : diametre {piste.Width:F2} != taille calee {attendu:F2} " +
                "a " + $"{largeur}x{hauteur} (rentree 1 px/cote survivante)");
            Point coin = piste.TranslatePoint(new Point(0, 0), anneau);
            double margeG = coin.X;
            double margeD = anneau.ActualWidth - (coin.X + piste.ActualWidth);
            double margeH = coin.Y;
            double margeB = anneau.ActualHeight - (coin.Y + piste.ActualHeight);
            ctx.Verifier(Math.Abs(margeG - margeD) < 0.01
                    && Math.Abs(margeH - margeB) < 0.01
                    && margeG >= -0.01 && margeH >= -0.01,
                $"ANIM-78 : marges asymetriques/debordement G={margeG:F2} D={margeD:F2} " +
                $"H={margeH:F2} B={margeB:F2}");
            // Cote court : marge totale < 1 px physique (affleurant).
            double margeCourt = largeur <= hauteur ? margeG + margeD : margeH + margeB;
            ctx.Verifier(margeCourt * echelle < 1.01,
                $"ANIM-78 : marge totale cote court {margeCourt:F2} >= 1 px physique");
            // Arc exterieur = bounds geometrie + epaisseur de trait.
            double arcExterieur = arc!.Data!.Bounds.Width + anneau.RingThickness;
            ctx.Verifier(Math.Abs(arcExterieur - piste.Width) < 0.01,
                $"ANIM-78 : arc exterieur {arcExterieur:F2} != piste {piste.Width:F2}");

            anneau.Value = 25;
            await ctx.PomperAsync();
            anneau.UpdateLayout();
            ctx.Verifier(Math.Abs(piste.Width - attendu) < 0.01,
                "ANIM-78 : diametre change a valeur partielle");
            anneau.IsIndeterminate = true;
            await ctx.PomperAsync();
            anneau.UpdateLayout();
            ctx.Verifier(Math.Abs(piste.Width - attendu) < 0.01,
                "ANIM-78 : diametre change en indetermine");
            anneau.IsIndeterminate = false;
            ctx.Zone.Children.Remove(anneau);
        }
        ctx.Journal("ANIM-78 : anneau affleurant aux bords, arc = piste");
    }
}
