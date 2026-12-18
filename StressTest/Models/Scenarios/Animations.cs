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

        public EtatGlobal()
        {
            AnimationManager.EnableDefaults = false;
            AnimationManager.IntensityLevel = AnimationIntensityLevel.Normal;
            AnimationManager.ForceReducedMotion = false;
        }

        public void Dispose()
        {
            AnimationManager.EnableDefaults = false;
            AnimationManager.IntensityLevel = _niveau;
            AnimationManager.ForceReducedMotion = _reduit;
            AnimationManager.EnableDefaults = _defaults;
            if (_theme != null && ThemeManager.CurrentName != _theme)
                ThemeManager.ApplyTheme(_theme);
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
        "Les 23 noms du catalogue (19 génériques + 4 signatures) jouent sur un " +
        "ButtonCustom et se terminent ; inconnu/None/vide retournent false.";
    public override long SeuilLentMs => 6000; // 23 animations réelles enchaînées

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        using var etat = new AnimAide.EtatGlobal();
        var bouton = new ButtonCustom { Content = "Catalogue", Width = 200, Height = 44 };
        Animations.SetAnimationDuration(bouton, 50);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        ctx.Verifier(AnimationManager.Catalogue.Count == 23,
            $"ANIM-02 : catalogue {AnimationManager.Catalogue.Count} noms, 23 attendus");
        foreach (string nom in AnimationManager.Catalogue)
        {
            bool joue = AnimationManager.Play(bouton, nom);
            ctx.Verifier(joue, $"ANIM-02 : Play({nom}) a retourné false");
            await ctx.AttendreAsync(140);
            AnimationManager.Stop(bouton);
        }
        ctx.Verifier(!AnimationManager.Play(bouton, "Inexistante"), "ANIM-02 : nom inconnu joué");
        ctx.Verifier(!AnimationManager.Play(bouton, "None"), "ANIM-02 : None joué");
        ctx.Verifier(!AnimationManager.Play(bouton, ""), "ANIM-02 : nom vide joué");
        ctx.Verifier(!AnimationManager.Play(bouton, null), "ANIM-02 : nom null joué");
        ctx.Verifier(Math.Abs(bouton.Opacity - 1) < 0.001, "ANIM-02 : opacité non restaurée");
        ctx.Journal("ANIM-02 : 23/23 noms joués et terminés, invalides refusés");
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
        "EnableDefaults=true : chaque pilote joue sa signature (adorner onde, " +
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
            Animations.SetAnimationDuration(e, 900);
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
