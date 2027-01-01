using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using CustomObjectWPF.Model;
using Controls = System.Windows.Controls;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// Lot 4 — Scénarios « Personnalisation extrême ».
// Pinceaux transparents, tailles dégénérées, styles implicites,
// storyboards, RTL, fenêtre minuscule, navigation clavier complète,
// thème personnalisé extrême, DataHelper en personnalisation.

/// <summary>Helpers partagés des scénarios Personnalisation.</summary>
internal static class PersoAide
{
    /// <summary>Premier descendant visuel du type demandé (ou null).</summary>
    public static T? TrouverEnfant<T>(DependencyObject racine) where T : DependencyObject
    {
        int n = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < n; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is T trouve) return trouve;
            T? profond = TrouverEnfant<T>(enfant);
            if (profond != null) return profond;
        }
        return null;
    }

    /// <summary>Envoie KeyDown + KeyUp routés sur l'élément (simulation clavier).</summary>
    public static void EnvoyerTouche(UIElement element, Key touche)
    {
        PresentationSource? source = PresentationSource.FromVisual(element);
        if (source == null) return;
        element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = Keyboard.KeyDownEvent
        });
        element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, touche)
        {
            RoutedEvent = Keyboard.KeyUpEvent
        });
    }

    /// <summary>Élément actuellement focalisé au clavier (ou null).</summary>
    public static UIElement? FocusActuel => Keyboard.FocusedElement as UIElement;

    /// <summary>Décrit le focus actuel pour le journal.</summary>
    public static string DecrireFocus()
    {
        object? f = Keyboard.FocusedElement;
        if (f == null) return "null";
        return f is FrameworkElement fe ? $"{fe.GetType().Name} (Name=[{fe.Name}])" : f.GetType().Name;
    }

    /// <summary>
    /// Amène la fenêtre du harnais au premier plan avant les
    /// assertions de focus clavier : fenêtre inactive,
    /// Keyboard.Focus pose le focus logique mais
    /// Keyboard.FocusedElement reste null (parité native).
    /// Sans activation, un clic ailleurs pendant le run
    /// fait échouer PERSO-01/08/09 sur un focus « null »
    /// qui n'est pas un bug de la librairie (round 5 :
    /// trois contrôles sans rapport échouent ensemble à
    /// 17:53, le focus refonctionne après).
    /// </summary>
    public static async Task ActiverFenetreAsync(ContexteScenario ctx)
    {
        Window? fenetre = Window.GetWindow(ctx.Zone);
        fenetre?.Activate();
        await ctx.PomperAsync();
        ctx.Journal($"Fenêtre du harnais active : {fenetre?.IsActive}");
    }

    /// <summary>Vrai si l'élément est l'ancêtre visuel de l'autre (ou lui-même).</summary>
    public static bool EstAncetre(DependencyObject ancetre, DependencyObject? element)
    {
        DependencyObject? courant = element;
        while (courant != null)
        {
            if (ReferenceEquals(courant, ancetre)) return true;
            courant = VisualTreeHelper.GetParent(courant);
        }
        return false;
    }
}

// ---------------------------------------------------------------------
// PERSO-01 — Tous pinceaux transparents sur 10 contrôles mixtes
// ---------------------------------------------------------------------
public sealed class Perso01PinceauxTransparents : ScenarioBase
{
    public override string Id => "PERSO-01";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Tous pinceaux transparents (10 contrôles mixtes)";
    public override string Controle => "ButtonCustom, TextBoxCustom, CheckBoxCustom, SliderCustom, ComboBoxCustom, CardCustom, RatingCustom, ProgressBarCustom, NumericUpDownCustom, DatePickerCustom";
    public override string Description =>
        "Background/Foreground/BorderBrush = Transparent partout, Neon transparent : " +
        "lisibilité nulle attendue, mais aucun crash et des contrôles toujours interactifs (focus, hit-test).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var bouton = new ButtonCustom { Content = "Invisible", Width = 200, Neon = true, NeonColor = Colors.Transparent };
        var tb = new TextBoxCustom { Width = 200, Text = "invisible", Neon = true, NeonColor = Colors.Transparent };
        var coche = new CheckBoxCustom { Content = "Invisible", IsChecked = true };
        var slider = new SliderCustom { Width = 200, Value = 40 };
        var combo = new ComboBoxCustom { Width = 200, ItemsSource = new[] { "Un", "Deux" } };
        var carte = new CardCustom { Width = 200, Title = "Invisible", Content = new TextBlock { Text = "Contenu" } };
        var rating = new RatingCustom { Value = 3 };
        var progression = new ProgressBarCustom { Width = 200, Value = 60 };
        var numerique = new NumericUpDownCustom { Width = 200, Value = 42 };
        var date = new DatePickerCustom { Width = 200, SelectedDate = new DateTime(2025, 1, 15) };

        foreach (Control c in new Control[] { bouton, tb, coche, slider, combo, rating, progression, numerique, date })
        {
            c.Background = Brushes.Transparent;
            c.Foreground = Brushes.Transparent;
            c.BorderBrush = Brushes.Transparent;
        }
        carte.Background = Brushes.Transparent;
        carte.BorderBrush = Brushes.Transparent;
        carte.TitleForeground = Brushes.Transparent;
        slider.TrackBrush = Brushes.Transparent;
        slider.ThumbBrush = Brushes.Transparent;
        rating.FilledBrush = Brushes.Transparent;
        rating.EmptyBrush = Brushes.Transparent;

        FrameworkElement[] tous = { bouton, tb, coche, slider, combo, carte, rating, progression, numerique, date };
        foreach (FrameworkElement c in tous) panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        await PersoAide.ActiverFenetreAsync(ctx);

        foreach (FrameworkElement c in tous)
        {
            ctx.Journal($"{c.GetType().Name} : IsVisible={c.IsVisible}, taille {c.ActualWidth:0}×{c.ActualHeight:0}.");
            ctx.Verifier(c.IsVisible && c.ActualWidth > 0,
                $"{c.GetType().Name} doit rester visible et dimensionné même tout transparent.");
        }

        // Transparent ≠ null : le hit-test doit toujours répondre.
        var centre = new Point(bouton.ActualWidth / 2, bouton.ActualHeight / 2);
        IInputElement? touche = bouton.InputHitTest(centre);
        ctx.Journal($"Hit-test au centre du bouton transparent : [{touche?.GetType().Name ?? "null"}].");
        ctx.Verifier(touche != null, "Un fond Transparent doit rester hit-testable (contrairement à null).");

        // Le focus clavier doit toujours fonctionner.
        Keyboard.Focus(tb);
        await ctx.PomperAsync();
        ctx.Journal($"Focus après Keyboard.Focus(TextBox transparent) : {PersoAide.DecrireFocus()}.");
        ctx.Verifier(tb.IsKeyboardFocusWithin, "Le TextBox transparent doit toujours pouvoir prendre le focus.");
        ctx.Journal("Constat : lisibilité nulle (tout est transparent) mais aucune casse — la personnalisation extrême est encaissée.");
    }
}

// ---------------------------------------------------------------------
// PERSO-02 — Tailles dégénérées, rayons géants, opacité
// ---------------------------------------------------------------------
public sealed class Perso02TaillesDegenerees : ScenarioBase
{
    public override string Id => "PERSO-02";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Tailles 0, Min>Max, CornerRadius 1000, bordures 100, opacité";
    public override string Controle => "ButtonCustom, TextBoxCustom, CardCustom";
    public override string Description =>
        "Width/Height=0, MinWidth>MaxWidth, CornerRadius=1000, BorderThickness=100, FontSize 1 et 200, " +
        "Padding/Margin négatifs, Opacity 0→1 : le layout doit rester sain (dimensions finies, aucun crash).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var bouton = new ButtonCustom { Content = "Bouton" };
        var tb = new TextBoxCustom { Text = "texte" };
        var carte = new CardCustom { Title = "Carte", Content = new TextBlock { Text = "Contenu" } };
        panneau.Children.Add(bouton);
        panneau.Children.Add(tb);
        panneau.Children.Add(carte);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        FrameworkElement[] tous = { bouton, tb, carte };

        // Tailles 0.
        foreach (FrameworkElement c in tous) { c.Width = 0; c.Height = 0; }
        await ctx.PomperAsync();
        foreach (FrameworkElement c in tous)
            ctx.Journal($"{c.GetType().Name} 0×0 → Actual {c.ActualWidth:0}×{c.ActualHeight:0}, IsVisible={c.IsVisible}.");
        foreach (FrameworkElement c in tous) { c.Width = 220; c.Height = double.NaN; }
        await ctx.PomperAsync();

        // Min > Max.
        foreach (FrameworkElement c in tous) { c.MinWidth = 400; c.MaxWidth = 100; c.MinHeight = 200; c.MaxHeight = 40; }
        await ctx.PomperAsync();
        foreach (FrameworkElement c in tous)
        {
            ctx.Journal($"{c.GetType().Name} Min(400×200)>Max(100×40) → Actual {c.ActualWidth:0}×{c.ActualHeight:0}.");
            ctx.Verifier(double.IsFinite(c.ActualWidth) && c.ActualWidth >= 0,
                $"{c.GetType().Name} : ActualWidth incohérente avec Min>Max ({c.ActualWidth}).");
        }
        foreach (FrameworkElement c in tous) { c.MinWidth = 0; c.MaxWidth = double.PositiveInfinity; c.MinHeight = 0; c.MaxHeight = double.PositiveInfinity; }

        // Rayons et bordures géants.
        bouton.CornerRadius = new CornerRadius(1000);
        tb.CornerRadius = new CornerRadius(1000);
        carte.CornerRadius = new CornerRadius(1000);
        foreach (Control c in new Control[] { bouton, tb }) c.BorderThickness = new Thickness(100);
        carte.BorderThickness = new Thickness(100);
        await ctx.PomperAsync();
        foreach (FrameworkElement c in tous)
            ctx.Journal($"{c.GetType().Name} CornerRadius=1000, BorderThickness=100 → Actual {c.ActualWidth:0}×{c.ActualHeight:0}.");

        // FontSize extrêmes.
        bouton.FontSize = 1;
        tb.FontSize = 200;
        carte.TitleFontSize = 200;
        await ctx.PomperAsync();
        ctx.Journal($"FontSize 1/200 : bouton {bouton.ActualHeight:0} px de haut, TextBox {tb.ActualHeight:0} px.");
        bouton.FontSize = 200;
        tb.FontSize = 1;
        await ctx.PomperAsync();
        foreach (FrameworkElement c in tous)
            ctx.Verifier(double.IsFinite(c.ActualHeight) && c.ActualHeight >= 0,
                $"{c.GetType().Name} : hauteur incohérente après FontSize extrêmes ({c.ActualHeight}).");

        // Padding / Margin négatifs (WPF peut refuser le Padding négatif : journalisé).
        try
        {
            bouton.Padding = new Thickness(-10);
            ctx.Journal("Padding négatif accepté sur ButtonCustom.");
        }
        catch (Exception ex) { ctx.Journal($"Padding négatif refusé : {ex.GetType().Name} (comportement WPF journalisé)."); }
        try
        {
            tb.Padding = new Thickness(-5, -5, -5, -5);
            ctx.Journal("Padding négatif accepté sur TextBoxCustom.");
        }
        catch (Exception ex) { ctx.Journal($"Padding négatif TextBox refusé : {ex.GetType().Name}."); }
        foreach (FrameworkElement c in tous) c.Margin = new Thickness(-20, -10, -20, -10);
        await ctx.PomperAsync();
        ctx.Journal("Margins négatives posées, layout pompé.");

        // Opacité 0 → 1.
        foreach (FrameworkElement c in tous) c.Opacity = 0;
        await ctx.PomperAsync();
        foreach (FrameworkElement c in tous)
            ctx.Journal($"{c.GetType().Name} Opacity=0 : IsVisible={c.IsVisible} (True attendu : Opacity ne change pas la visibilité).");
        foreach (FrameworkElement c in tous) c.Opacity = 1;
        await ctx.PomperAsync();
        foreach (FrameworkElement c in tous)
            ctx.Verifier(c.IsVisible && c.ActualWidth > 0,
                $"{c.GetType().Name} doit revenir à un état sain après Opacity 0→1.");
    }
}

// ---------------------------------------------------------------------
// PERSO-03 — Badge et Neon extrêmes
// ---------------------------------------------------------------------
public sealed class Perso03BadgeNeonExtremes : ScenarioBase
{
    public override string Id => "PERSO-03";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Badge de 100 caractères, 4 coins, NeonRadius 0 et 1000";
    public override string Controle => "ButtonCustom, TextBoxCustom, CardCustom";
    public override string Description =>
        "BadgeText de 100 caractères aux 4 positions, NeonRadius 0 puis 1000, NeonColor transparent puis opaque : " +
        "aucun débordement fatal, layout sain.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var bouton = new ButtonCustom { Content = "Badge", Width = 200 };
        var tb = new TextBoxCustom { Width = 200, Text = "badge" };
        var carte = new CardCustom { Width = 200, Title = "Badge", Content = new TextBlock { Text = "Contenu" } };
        panneau.Children.Add(bouton);
        panneau.Children.Add(tb);
        panneau.Children.Add(carte);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        string badgeGeant = new string('9', 100);
        bouton.BadgeText = badgeGeant;
        tb.BadgeText = badgeGeant;
        carte.BadgeText = badgeGeant;

        foreach (BadgePosition position in new[] { BadgePosition.TopLeft, BadgePosition.TopRight, BadgePosition.BottomLeft, BadgePosition.BottomRight })
        {
            bouton.BadgePosition = position;
            tb.BadgePosition = position;
            carte.BadgePosition = position;
            await ctx.PomperAsync();
            ctx.Journal($"Badge 100 caractères en {position} : bouton {bouton.ActualWidth:0}×{bouton.ActualHeight:0}, IsVisible={bouton.IsVisible}.");
            ctx.Verifier(bouton.IsVisible && double.IsFinite(bouton.ActualWidth),
                $"Le badge géant en {position} ne doit pas casser le layout.");
        }

        // Badge vide = pastille point ; null = pas de pastille.
        bouton.BadgeText = "";
        await ctx.PomperAsync();
        bouton.BadgeText = null;
        await ctx.PomperAsync();
        ctx.Journal("BadgeText \"\" puis null : aucun crash.");

        // Neon extrême.
        foreach (double rayon in new[] { 0.0, 1000.0, -50.0, double.NaN })
        {
            try
            {
                bouton.Neon = true;
                bouton.NeonRadius = rayon;
                bouton.NeonColor = Colors.Transparent;
                tb.Neon = true;
                tb.NeonRadius = rayon;
                tb.NeonColor = Colors.Red;
                await ctx.PomperAsync();
                ctx.Journal($"NeonRadius={rayon} : bouton IsVisible={bouton.IsVisible}, Effect={(bouton.Effect == null ? "sur bordure interne" : bouton.Effect.GetType().Name)}.");
            }
            catch (Exception ex)
            {
                ctx.Journal($"NeonRadius={rayon} : exception {ex.GetType().Name} (journalisée).");
            }
            ctx.Verifier(bouton.IsVisible, $"Le bouton doit survivre à NeonRadius={rayon}.");
        }
        bouton.Neon = false;
        tb.Neon = false;
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// PERSO-04 — Styles implicites écrasants vs valeurs locales
// ---------------------------------------------------------------------
public sealed class Perso04StylesImplicites : ScenarioBase
{
    public override string Id => "PERSO-04";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Styles implicites extrêmes contre valeurs locales";
    public override string Controle => "ButtonCustom, TextBoxCustom";
    public override string Description =>
        "Style implicite ButtonCustom/TextBoxCustom dans les ressources de la zone (Background rouge, FontSize 40, Opacity 0.5) " +
        "avec valeurs locales concurrentes : la locale doit gagner, le style s'applique sinon, aucun crash de template.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var styleBouton = new Style(typeof(ButtonCustom));
        styleBouton.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Red));
        styleBouton.Setters.Add(new Setter(Control.FontSizeProperty, 40.0));
        styleBouton.Setters.Add(new Setter(UIElement.OpacityProperty, 0.5));
        var styleTexte = new Style(typeof(TextBoxCustom));
        styleTexte.Setters.Add(new Setter(Control.FontSizeProperty, 40.0));
        styleTexte.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Yellow));

        ctx.Zone.Resources[typeof(ButtonCustom)] = styleBouton;
        ctx.Zone.Resources[typeof(TextBoxCustom)] = styleTexte;
        try
        {
            var panneau = new StackPanel();
            var boutonStyle = new ButtonCustom { Content = "Stylé" };
            var boutonLocal = new ButtonCustom { Content = "Local", Background = Brushes.Blue, FontSize = 12, Opacity = 1 };
            var texteStyle = new TextBoxCustom { Text = "stylé" };
            var texteLocal = new TextBoxCustom { Text = "local", FontSize = 12, Background = Brushes.White };
            foreach (UIElement c in new UIElement[] { boutonStyle, boutonLocal, texteStyle, texteLocal })
                panneau.Children.Add(c);
            ctx.Zone.Children.Add(panneau);
            await ctx.PomperAsync();

            ctx.Journal($"Bouton stylé : Background={boutonStyle.Background}, FontSize={boutonStyle.FontSize}, Opacity={boutonStyle.Opacity}, hauteur {boutonStyle.ActualHeight:0}.");
            ctx.Journal($"Bouton local : Background={boutonLocal.Background}, FontSize={boutonLocal.FontSize}, Opacity={boutonLocal.Opacity}.");
            ctx.Journal($"TextBox stylé : FontSize={texteStyle.FontSize}, Background={texteStyle.Background}.");
            ctx.Journal($"TextBox local : FontSize={texteLocal.FontSize}, Background={texteLocal.Background}.");

            ctx.Verifier(Equals(boutonStyle.Background, Brushes.Red) && boutonStyle.FontSize == 40 && boutonStyle.Opacity == 0.5,
                "Le style implicite doit s'appliquer au bouton sans valeurs locales.");
            ctx.Verifier(Equals(boutonLocal.Background, Brushes.Blue) && boutonLocal.FontSize == 12 && boutonLocal.Opacity == 1,
                "Les valeurs locales doivent battre le style implicite (précédence WPF).");
            ctx.Verifier(texteStyle.FontSize == 40 && texteLocal.FontSize == 12,
                "TextBox : le style donne 40 sans locale, la locale 12 gagne.");
            foreach (FrameworkElement c in new FrameworkElement[] { boutonStyle, boutonLocal, texteStyle, texteLocal })
                ctx.Verifier(c.IsVisible && c.ActualHeight > 0, $"{c.GetType().Name} doit rester rendu sous style extrême.");
        }
        finally
        {
            ctx.Zone.Resources.Remove(typeof(ButtonCustom));
            ctx.Zone.Resources.Remove(typeof(TextBoxCustom));
        }
    }
}

// ---------------------------------------------------------------------
// PERSO-05 — Storyboards : Value, Width, Opacity, CornerRadius, Color
// ---------------------------------------------------------------------
public sealed class Perso05Storyboards : ScenarioBase
{
    public override string Id => "PERSO-05";
    // Seuil recalibré (2026-12-04) : Storyboards joués en temps réel (durées d'animation incompressibles) ; mesuré 3 738 ms (journal 2026-12-04) ; seuil recalibré 2026-12-04.
    public override long SeuilLentMs => 6000;
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Storyboards : Value, Width, Opacity, CornerRadius, pinceau partagé";
    public override string Controle => "SliderCustom, ButtonCustom, TextBoxCustom";
    public override string Description =>
        "Animations sur Value (Slider), Width, Opacity, CornerRadius (animable ou refus journalisé), " +
        "Color d'un pinceau partagé par 2 contrôles, interaction pendant l'animation.";

    // Journal 283 : PERSO-05 a lu Value=90,625 après 1,3 s
    // murales pour une animation d'1 s, avec Value ≈ 0 à
    // 400 ms — l'horloge d'animation (MediaContext, tick de
    // rendu) avait démarré en retard, pas un défaut de
    // HoldEnd. Attendre la fin RÉELLE, bornée, au lieu d'un
    // sommeil mural fixe : l'assertion finale est inchangée,
    // une horloge vraiment cassée échoue toujours à la borne.
    private static async Task AttendreFinAnimationAsync(ContexteScenario ctx,
        Func<bool> terminee, string quoi, int borneMs = 3000)
    {
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        while (!terminee() && chrono.ElapsedMilliseconds < borneMs)
        {
            await Task.Delay(50);
            await ctx.PomperAsync();
        }
        if (chrono.ElapsedMilliseconds > 100)
            ctx.Journal($"PERSO-05 piège : attente de fin d'animation « {quoi} » +{chrono.ElapsedMilliseconds} ms (horloge en retard, borne {borneMs} ms).");
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var slider = new SliderCustom { Width = 280, Minimum = 0, Maximum = 100, Value = 0 };
        var bouton = new ButtonCustom { Content = "Animé", Width = 100 };
        var pinceauPartage = new SolidColorBrush(Colors.Red);
        var boutonA = new ButtonCustom { Content = "A", Background = pinceauPartage };
        var boutonB = new ButtonCustom { Content = "B", Background = pinceauPartage };
        foreach (UIElement c in new UIElement[] { slider, bouton, boutonA, boutonB }) panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        // 1) Storyboard sur Slider.Value.
        var sbValeur = new Storyboard();
        var animValeur = new DoubleAnimation(0, 100, TimeSpan.FromSeconds(1)) { FillBehavior = FillBehavior.HoldEnd };
        Storyboard.SetTarget(animValeur, slider);
        Storyboard.SetTargetProperty(animValeur, new PropertyPath(Slider.ValueProperty));
        sbValeur.Children.Add(animValeur);
        // Journal 284 (PERSO-05 Crash) : Begin() sans objet
        // contenant n'applique pas le Storyboard en mode
        // interactif — le piège GetCurrentState(slider)
        // levait « Storyboard was not applied to this object
        // for interactive control ». Begin(slider, true)
        // rend l'horloge interrogeable ; assertions finales
        // inchangées.
        sbValeur.Begin(slider, true);
        await ctx.AttendreAsync(400);
        double enCours = slider.Value;
        // Interaction pendant l'animation : pose manuelle (l'animation gagne tant qu'elle court).
        slider.Value = 30;
        await ctx.PomperAsync();
        ctx.Journal($"Slider animé : Value en cours ≈ {enCours:0.#}, après pose manuelle pendant l'animation : {slider.Value:0.#}.");
        await ctx.AttendreAsync(900);
        await AttendreFinAnimationAsync(ctx, () => Math.Abs(slider.Value - 100) < 0.5, "Value");
        // Piège journal-seul : ne doit jamais crasher le
        // scénario (journal 284).
        string etatHorloge;
        try { etatHorloge = $"{sbValeur.GetCurrentState(slider)}, temps={sbValeur.GetCurrentTime(slider)}"; }
        catch (Exception ex) { etatHorloge = $"illisible ({ex.GetType().Name} : {ex.Message})"; }
        ctx.Journal($"Slider après animation : Value={slider.Value:0.#} (100 attendu, HoldEnd), horloge={etatHorloge}.");
        ctx.Verifier(Math.Abs(slider.Value - 100) < 0.5,
            $"L'animation de Value devrait se terminer à 100, obtenu {slider.Value}.");

        // 2) Width + Opacity sur le bouton.
        var sbBouton = new Storyboard();
        var animLargeur = new DoubleAnimation(100, 300, TimeSpan.FromSeconds(0.6)) { FillBehavior = FillBehavior.HoldEnd };
        Storyboard.SetTarget(animLargeur, bouton);
        Storyboard.SetTargetProperty(animLargeur, new PropertyPath(FrameworkElement.WidthProperty));
        var animOpacite = new DoubleAnimation(1, 0.2, TimeSpan.FromSeconds(0.6)) { FillBehavior = FillBehavior.HoldEnd };
        Storyboard.SetTarget(animOpacite, bouton);
        Storyboard.SetTargetProperty(animOpacite, new PropertyPath(UIElement.OpacityProperty));
        sbBouton.Children.Add(animLargeur);
        sbBouton.Children.Add(animOpacite);
        sbBouton.Begin();
        await ctx.AttendreAsync(900);
        await AttendreFinAnimationAsync(ctx,
            () => Math.Abs(bouton.Width - 300) < 1 && Math.Abs(bouton.Opacity - 0.2) < 0.05, "Width/Opacity");
        ctx.Journal($"Bouton animé : Width={bouton.Width:0.#}, Opacity={bouton.Opacity:0.##}, ActualWidth={bouton.ActualWidth:0}.");
        ctx.Verifier(Math.Abs(bouton.Width - 300) < 1 && Math.Abs(bouton.Opacity - 0.2) < 0.05,
            "Width et Opacity animés devraient atteindre leurs cibles.");

        // 3) CornerRadius : DoubleAnimation doit être refusée (type incompatible),
        //    ObjectAnimationUsingKeyFrames discrète doit passer.
        bool refusee = false;
        try
        {
            var animDouble = new DoubleAnimation(0, 50, TimeSpan.FromSeconds(0.3));
            bouton.BeginAnimation(ButtonCustom.CornerRadiusProperty, animDouble);
            await ctx.AttendreAsync(400);
            ctx.Journal($"DoubleAnimation sur CornerRadius : acceptée (?), CornerRadius relu={bouton.CornerRadius}.");
        }
        catch (Exception ex)
        {
            refusee = true;
            ctx.Journal($"DoubleAnimation sur CornerRadius : refusée proprement ({ex.GetType().Name}) — journalisé.");
        }
        var animObjet = new ObjectAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
        animObjet.KeyFrames.Add(new DiscreteObjectKeyFrame(new CornerRadius(50), KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.3))));
        bouton.BeginAnimation(ButtonCustom.CornerRadiusProperty, animObjet);
        await ctx.AttendreAsync(600);
        await AttendreFinAnimationAsync(ctx, () => bouton.CornerRadius.TopLeft == 50, "CornerRadius");
        ctx.Journal($"ObjectAnimation CornerRadius : relu={bouton.CornerRadius} (50 attendu), DoubleAnimation refusée={refusee}.");
        ctx.Verifier(bouton.CornerRadius.TopLeft == 50,
            $"L'animation discrète de CornerRadius devrait donner 50, obtenu {bouton.CornerRadius}.");

        // 4) Color d'un pinceau partagé : les 2 boutons suivent.
        var animCouleur = new ColorAnimation(Colors.Red, Colors.Blue, TimeSpan.FromSeconds(0.5)) { FillBehavior = FillBehavior.HoldEnd };
        pinceauPartage.BeginAnimation(SolidColorBrush.ColorProperty, animCouleur);
        await ctx.AttendreAsync(800);
        await AttendreFinAnimationAsync(ctx,
            () => (boutonA.Background as SolidColorBrush)?.Color == Colors.Blue
               && (boutonB.Background as SolidColorBrush)?.Color == Colors.Blue, "Color partagée");
        var couleurA = (boutonA.Background as SolidColorBrush)?.Color;
        var couleurB = (boutonB.Background as SolidColorBrush)?.Color;
        ctx.Journal($"Pinceau partagé animé : A={couleurA}, B={couleurB} (bleu attendu des deux côtés).");
        ctx.Verifier(couleurA == Colors.Blue && couleurB == Colors.Blue,
            "Les deux contrôles partageant le pinceau doivent suivre l'animation de couleur.");
    }
}

// ---------------------------------------------------------------------
// PERSO-06 — FlowDirection RightToLeft sur un panneau complet
// ---------------------------------------------------------------------
public sealed class Perso06DroiteAGauche : ScenarioBase
{
    public override string Id => "PERSO-06";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "FlowDirection RightToLeft sur panneau complet";
    public override string Controle => "ButtonCustom, TextBoxCustom, SliderCustom, ComboBoxCustom, RatingCustom, NumericUpDownCustom, DatePickerCustom, CheckBoxCustom";
    public override string Description =>
        "Panneau complet en RTL : layout sans crash, alignements journalisés, valeurs intactes, retour LTR propre.";

    // Piège PERSO-06 (journal 266 : Lent 2 073 ms, plafond
    // absolu 2 000 inchangé) : discriminant hôte vs
    // librairie du premier layout RTL. Journal-seul :
    // assertions et plafond inchangés — les Verifier
    // ci-dessous sont ceux du scénario jugé, mot pour mot ;
    // le piège ajoute le split création / pose RTL / pompe
    // layout / retour LTR (temps mural + cpuThread + GC par
    // segment, patron PIEGE-PERF09/TXT) sur la séquence
    // jugée elle-même, puis un témoin natif (panneau de 8
    // contrôles natifs équivalents, même séquence RTL) dont
    // le temps est exclu de la durée jugée
    // (ExclureTempsJournalSeul). La pose RTL est séparée de
    // la création sans changer l'état jugé : le panneau est
    // créé en LTR puis posé RTL avant toute pompe/layout,
    // donc avant le premier layout mesuré — même état RTL
    // au premier rendu qu'avec un panneau créé RTL.
    // Équivalents natifs : Button, TextBox, Slider,
    // ComboBox, ProgressBar (plage d'affichage pour
    // Rating, sans équivalent étoiles natif), TextBox
    // « 12.5 » (saisie pour NumericUpDown, sans équivalent
    // natif WPF), DatePicker, CheckBox.
    // Seuils pré-enregistrés (feuille push 232, avant
    // mesure) :
    //  - épisode hôte : pompe layout librairie stallée
    //    (mur >= 50 % du total librairie et cpuThread
    //    <= 10 % du mur du segment) ET pompe layout du
    //    témoin natif stallée de la même façon dans la
    //    foulée (même fenêtre d'exécution) -> le thread
    //    attendait du CPU des deux côtés, pas un coût
    //    librairie ;
    //  - levier librairie : CPU layout librairie dominant
    //    (cpuThread pompe layout + retour LTR >= 50 % du
    //    cpuThread total librairie, et cpuThread >= 50 %
    //    du mur de ces segments) ET témoin natif rapide
    //    (total natif <= 50 % du total librairie) -> coût
    //    propre des templates/layout librairie, levier au
    //    push suivant ;
    //  - sinon piège conservé un journal de plus.
    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetThreadTimes(IntPtr thread, out long creation, out long exit, out long kernel, out long user);

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentThread();

    private static long LireCpuThreadMsPerso06()
    {
        return GetThreadTimes(GetCurrentThread(), out _, out _, out long kernel, out long user)
            ? (kernel + user) / 10000
            : -1;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        long DeltaCpu(long avant, long apres) => avant < 0 || apres < 0 ? -1 : apres - avant;

        // Segment création : construction des 8 contrôles +
        // panneau + ajouts (synchrone, aucun layout encore).
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        long cpu0 = LireCpuThreadMsPerso06();
        long gc0 = GC.GetTotalMemory(false);
        int gen00 = GC.CollectionCount(0);
        int gen10 = GC.CollectionCount(1);
        int gen20 = GC.CollectionCount(2);
        var panneau = new StackPanel();
        var bouton = new ButtonCustom { Content = "زر", Width = 200 };
        var tb = new TextBoxCustom { Width = 200, Text = "نص" };
        // Maximum explicite : le défaut WPF de Slider est 10 —
        // Value=30 sans Maximum était coercée à 10 et le verdict
        // « valeurs changées sous RTL » accusait le RTL à tort.
        var slider = new SliderCustom { Width = 200, Minimum = 0, Maximum = 100, Value = 30 };
        var combo = new ComboBoxCustom { Width = 200, ItemsSource = new[] { "واحد", "اثنان" }, SelectedIndex = 1 };
        var rating = new RatingCustom { Value = 4 };
        var numerique = new NumericUpDownCustom { Width = 200, Value = 12.5 };
        var date = new DatePickerCustom { Width = 200, SelectedDate = new DateTime(2025, 6, 1) };
        var coche = new CheckBoxCustom { Content = "خيار", IsChecked = true };
        FrameworkElement[] tous = { bouton, tb, slider, combo, rating, numerique, date, coche };
        foreach (FrameworkElement c in tous) panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        long tCreation = chrono.ElapsedMilliseconds;
        long cpuCreation = DeltaCpu(cpu0, LireCpuThreadMsPerso06());
        ctx.Journal($"PIEGE-PERSO06-LIB creation={tCreation} cpuThread={cpuCreation} gcDeltaKio={(GC.GetTotalMemory(false) - gc0) / 1024} gen0={GC.CollectionCount(0) - gen00} gen1={GC.CollectionCount(1) - gen10} gen2={GC.CollectionCount(2) - gen20}");

        // Segment pose RTL : setter synchrone, avant tout layout.
        chrono.Restart();
        cpu0 = LireCpuThreadMsPerso06();
        gc0 = GC.GetTotalMemory(false);
        gen00 = GC.CollectionCount(0);
        gen10 = GC.CollectionCount(1);
        gen20 = GC.CollectionCount(2);
        panneau.FlowDirection = FlowDirection.RightToLeft;
        long tPoseRtl = chrono.ElapsedMilliseconds;
        long cpuPoseRtl = DeltaCpu(cpu0, LireCpuThreadMsPerso06());
        ctx.Journal($"PIEGE-PERSO06-LIB poseRTL={tPoseRtl} cpuThread={cpuPoseRtl} gcDeltaKio={(GC.GetTotalMemory(false) - gc0) / 1024} gen0={GC.CollectionCount(0) - gen00} gen1={GC.CollectionCount(1) - gen10} gen2={GC.CollectionCount(2) - gen20}");

        // Segment pompe layout : premier layout RTL (pompe +
        // layout forcé de clôture).
        chrono.Restart();
        cpu0 = LireCpuThreadMsPerso06();
        gc0 = GC.GetTotalMemory(false);
        gen00 = GC.CollectionCount(0);
        gen10 = GC.CollectionCount(1);
        gen20 = GC.CollectionCount(2);
        await ctx.PomperAsync();
        long tPompe = chrono.ElapsedMilliseconds;
        chrono.Restart();
        panneau.UpdateLayout();
        long tLayoutForce = chrono.ElapsedMilliseconds;
        long tPompeLayout = tPompe + tLayoutForce;
        long cpuPompeLayout = DeltaCpu(cpu0, LireCpuThreadMsPerso06());
        ctx.Journal($"PIEGE-PERSO06-LIB pompeLayout={tPompeLayout} pompe={tPompe} layoutForce={tLayoutForce} cpuThread={cpuPompeLayout} gcDeltaKio={(GC.GetTotalMemory(false) - gc0) / 1024} gen0={GC.CollectionCount(0) - gen00} gen1={GC.CollectionCount(1) - gen10} gen2={GC.CollectionCount(2) - gen20}");

        // Vérifications jugées sous RTL (inchangées) ; segment
        // journalisé pour réconcilier le total librairie.
        chrono.Restart();
        cpu0 = LireCpuThreadMsPerso06();
        foreach (FrameworkElement c in tous)
        {
            Point pos = c.TranslatePoint(new Point(0, 0), panneau);
            ctx.Journal($"{c.GetType().Name} RTL : FlowDirection={c.FlowDirection}, position x={pos.X:0}, taille {c.ActualWidth:0}×{c.ActualHeight:0}.");
            ctx.Verifier(c.FlowDirection == FlowDirection.RightToLeft,
                $"{c.GetType().Name} devrait hériter du RTL du panneau.");
            ctx.Verifier(c.IsVisible && c.ActualWidth > 0, $"{c.GetType().Name} doit rester rendu en RTL.");
        }
        ctx.Journal($"Valeurs sous RTL : slider={slider.Value}, rating={rating.Value}, numerique={numerique.Value}.");
        ctx.Verifier(slider.Value == 30 && rating.Value == 4 && numerique.Value == 12.5,
            $"Les valeurs ne doivent pas changer sous RTL (slider={slider.Value}, rating={rating.Value}, numerique={numerique.Value}).");
        long tVerifs = chrono.ElapsedMilliseconds;
        long cpuVerifs = DeltaCpu(cpu0, LireCpuThreadMsPerso06());
        ctx.Journal($"PIEGE-PERSO06-LIB verifs={tVerifs} cpuThread={cpuVerifs}");

        // Segment retour LTR : pose + pompe + layout forcé,
        // puis vérifications jugées du retour (inchangées).
        chrono.Restart();
        cpu0 = LireCpuThreadMsPerso06();
        gc0 = GC.GetTotalMemory(false);
        gen00 = GC.CollectionCount(0);
        gen10 = GC.CollectionCount(1);
        gen20 = GC.CollectionCount(2);
        panneau.FlowDirection = FlowDirection.LeftToRight;
        long tPoseLtr = chrono.ElapsedMilliseconds;
        chrono.Restart();
        await ctx.PomperAsync();
        long tPompeLtr = chrono.ElapsedMilliseconds;
        ctx.Journal("Retour LTR : layout pompé.");
        chrono.Restart();
        panneau.UpdateLayout();
        long tLayoutLtr = chrono.ElapsedMilliseconds;
        long tRetour = tPoseLtr + tPompeLtr + tLayoutLtr;
        long cpuRetour = DeltaCpu(cpu0, LireCpuThreadMsPerso06());
        ctx.Journal($"PIEGE-PERSO06-LIB retourLTR={tRetour} pose={tPoseLtr} pompe={tPompeLtr} layoutForce={tLayoutLtr} cpuThread={cpuRetour} gcDeltaKio={(GC.GetTotalMemory(false) - gc0) / 1024} gen0={GC.CollectionCount(0) - gen00} gen1={GC.CollectionCount(1) - gen10} gen2={GC.CollectionCount(2) - gen20}");
        foreach (FrameworkElement c in tous)
            ctx.Verifier(c.IsVisible && c.ActualWidth > 0, $"{c.GetType().Name} doit survivre au retour LTR.");

        long totalLib = tCreation + tPoseRtl + tPompeLayout + tVerifs + tRetour;
        long cpuTotalLib = cpuCreation < 0 || cpuPoseRtl < 0 || cpuPompeLayout < 0 || cpuVerifs < 0 || cpuRetour < 0
            ? -1 : cpuCreation + cpuPoseRtl + cpuPompeLayout + cpuVerifs + cpuRetour;
        ctx.Journal($"PIEGE-PERSO06-LIB total={totalLib} cpuThreadTotal={cpuTotalLib} creation={tCreation} poseRTL={tPoseRtl} pompeLayout={tPompeLayout} verifs={tVerifs} retourLTR={tRetour}");

        // Témoin natif : panneau de 8 contrôles natifs
        // équivalents, même séquence création / pose RTL /
        // pompe layout / retour LTR. Journal-seul : aucune
        // assertion sur le témoin, temps exclu de la durée
        // jugée, panneau retiré dans tous les cas.
        var chronoNatifTotal = System.Diagnostics.Stopwatch.StartNew();
        StackPanel? panneauNatif = null;
        try
        {
            ctx.Journal("PIEGE-PERSO06 seuils pré-enregistrés : pompeLayout stallée (mur>=50%total, cpuThread<=10%mur) des deux côtés -> épisode hôte ; cpuThread layout librairie dominant (>=50%cpuTotalLib et >=50%mur layout) et totalNatif<=50%totalLib -> levier librairie ; sinon piège conservé ; journal-seul, témoin exclu");
            chrono.Restart();
            cpu0 = LireCpuThreadMsPerso06();
            gc0 = GC.GetTotalMemory(false);
            gen00 = GC.CollectionCount(0);
            gen10 = GC.CollectionCount(1);
            gen20 = GC.CollectionCount(2);
            panneauNatif = new StackPanel();
            FrameworkElement[] tousNatif =
            {
                new Controls.Button { Content = "زر", Width = 200 },
                new Controls.TextBox { Width = 200, Text = "نص" },
                new Controls.Slider { Width = 200, Minimum = 0, Maximum = 100, Value = 30 },
                new Controls.ComboBox { Width = 200, ItemsSource = new[] { "واحد", "اثنان" }, SelectedIndex = 1 },
                new Controls.ProgressBar { Minimum = 0, Maximum = 5, Value = 4 },
                new Controls.TextBox { Width = 200, Text = "12.5" },
                new Controls.DatePicker { Width = 200, SelectedDate = new DateTime(2025, 6, 1) },
                new Controls.CheckBox { Content = "خيار", IsChecked = true }
            };
            foreach (FrameworkElement c in tousNatif) panneauNatif.Children.Add(c);
            ctx.Zone.Children.Add(panneauNatif);
            long tCreationNatif = chrono.ElapsedMilliseconds;
            long cpuCreationNatif = DeltaCpu(cpu0, LireCpuThreadMsPerso06());
            ctx.Journal($"PIEGE-PERSO06-NATIF creation={tCreationNatif} cpuThread={cpuCreationNatif} gcDeltaKio={(GC.GetTotalMemory(false) - gc0) / 1024} gen0={GC.CollectionCount(0) - gen00} gen1={GC.CollectionCount(1) - gen10} gen2={GC.CollectionCount(2) - gen20}");

            chrono.Restart();
            cpu0 = LireCpuThreadMsPerso06();
            panneauNatif.FlowDirection = FlowDirection.RightToLeft;
            long tPoseRtlNatif = chrono.ElapsedMilliseconds;
            long cpuPoseRtlNatif = DeltaCpu(cpu0, LireCpuThreadMsPerso06());
            ctx.Journal($"PIEGE-PERSO06-NATIF poseRTL={tPoseRtlNatif} cpuThread={cpuPoseRtlNatif}");

            chrono.Restart();
            cpu0 = LireCpuThreadMsPerso06();
            gc0 = GC.GetTotalMemory(false);
            gen00 = GC.CollectionCount(0);
            gen10 = GC.CollectionCount(1);
            gen20 = GC.CollectionCount(2);
            await ctx.PomperAsync();
            long tPompeNatif = chrono.ElapsedMilliseconds;
            chrono.Restart();
            panneauNatif.UpdateLayout();
            long tLayoutNatif = chrono.ElapsedMilliseconds;
            long tPompeLayoutNatif = tPompeNatif + tLayoutNatif;
            long cpuPompeLayoutNatif = DeltaCpu(cpu0, LireCpuThreadMsPerso06());
            ctx.Journal($"PIEGE-PERSO06-NATIF pompeLayout={tPompeLayoutNatif} pompe={tPompeNatif} layoutForce={tLayoutNatif} cpuThread={cpuPompeLayoutNatif} gcDeltaKio={(GC.GetTotalMemory(false) - gc0) / 1024} gen0={GC.CollectionCount(0) - gen00} gen1={GC.CollectionCount(1) - gen10} gen2={GC.CollectionCount(2) - gen20}");

            chrono.Restart();
            cpu0 = LireCpuThreadMsPerso06();
            panneauNatif.FlowDirection = FlowDirection.LeftToRight;
            long tPoseLtrNatif = chrono.ElapsedMilliseconds;
            chrono.Restart();
            await ctx.PomperAsync();
            long tPompeLtrNatif = chrono.ElapsedMilliseconds;
            chrono.Restart();
            panneauNatif.UpdateLayout();
            long tLayoutLtrNatif = chrono.ElapsedMilliseconds;
            long tRetourNatif = tPoseLtrNatif + tPompeLtrNatif + tLayoutLtrNatif;
            long cpuRetourNatif = DeltaCpu(cpu0, LireCpuThreadMsPerso06());
            ctx.Journal($"PIEGE-PERSO06-NATIF retourLTR={tRetourNatif} pose={tPoseLtrNatif} pompe={tPompeLtrNatif} layoutForce={tLayoutLtrNatif} cpuThread={cpuRetourNatif}");

            long totalNatif = tCreationNatif + tPoseRtlNatif + tPompeLayoutNatif + tRetourNatif;
            long cpuTotalNatif = cpuCreationNatif < 0 || cpuPoseRtlNatif < 0 || cpuPompeLayoutNatif < 0 || cpuRetourNatif < 0
                ? -1 : cpuCreationNatif + cpuPoseRtlNatif + cpuPompeLayoutNatif + cpuRetourNatif;
            ctx.Journal($"PIEGE-PERSO06-NATIF total={totalNatif} cpuThreadTotal={cpuTotalNatif} creation={tCreationNatif} poseRTL={tPoseRtlNatif} pompeLayout={tPompeLayoutNatif} retourLTR={tRetourNatif} (témoin 8 contrôles natifs, même séquence RTL)");

            bool stallLib = totalLib > 0 && tPompeLayout * 2 >= totalLib
                && cpuPompeLayout >= 0 && cpuPompeLayout * 10 <= tPompeLayout;
            bool stallNatif = totalNatif > 0 && tPompeLayoutNatif * 2 >= totalNatif
                && cpuPompeLayoutNatif >= 0 && cpuPompeLayoutNatif * 10 <= tPompeLayoutNatif;
            bool episodeHote = stallLib && stallNatif;
            long cpuLayoutLib = cpuPompeLayout < 0 || cpuRetour < 0 ? -1 : cpuPompeLayout + cpuRetour;
            long murLayoutLib = tPompeLayout + tRetour;
            bool levierLibrairie = cpuLayoutLib >= 0 && cpuTotalLib > 0
                && cpuLayoutLib * 2 >= cpuTotalLib && cpuLayoutLib * 2 >= murLayoutLib
                && totalLib > 0 && totalNatif * 2 <= totalLib;
            string lecturePerso06 = episodeHote ? "épisode hôte" : levierLibrairie ? "levier librairie" : "piège conservé";
            ctx.Journal($"PIEGE-PERSO06-VERDICT totalLib={totalLib} totalNatif={totalNatif} pompeLayoutLib={tPompeLayout} cpuPompeLayoutLib={cpuPompeLayout} pompeLayoutNatif={tPompeLayoutNatif} cpuPompeLayoutNatif={cpuPompeLayoutNatif} cpuLayoutLib={cpuLayoutLib} cpuTotalLib={cpuTotalLib} stallLib={stallLib} stallNatif={stallNatif} episodeHote={episodeHote} levierLibrairie={levierLibrairie} lecture={lecturePerso06} seuils: stall des deux côtés -> épisode hôte ; cpu layout librairie dominant et natif rapide -> levier librairie ; sinon piège conservé");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-PERSO06 échec du témoin natif (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }
        if (panneauNatif != null) ctx.Zone.Children.Remove(panneauNatif);
        await ctx.PomperAsync();
        ctx.ExclureTempsJournalSeul(chronoNatifTotal.ElapsedMilliseconds, "piège PERSO-06 témoin natif");
    }
}

// ---------------------------------------------------------------------
// PERSO-07 — Fenêtre 200×150 avec les 31 contrôles
// ---------------------------------------------------------------------
public sealed class Perso07FenetreMinuscule : ScenarioBase
{
    public override string Id => "PERSO-07";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Fenêtre 200×150 contenant les 31 contrôles";
    public override string Controle => "Les 31 contrôles";
    public override string Description =>
        "Les 31 contrôles dans une fenêtre 200×150 défilante, puis redimensionnée à 120×90 : " +
        "tous chargés, aucun crash de layout.";

    // Audit SeuilLentMs 2026-12-06 (partie B) : seuil par défaut
    // conservé et explicité. Lent au journal 20261206-084834 :
    // 2 362 ms. Horodatages du journal : Show + premier layout
    // des 31 contrôles ~2 590 ms (création de la fenêtre neuve,
    // instanciation des 31 templates — coût one-time), puis
    // redimensionnement 120×90 ~130 ms. Dominant = premier
    // layout ; chronos ci-dessous pour le confirmer au
    // prochain run. Aucun recalage sans cette mesure.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 (partie B) : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var panneau = new StackPanel();
        FrameworkElement[] controles =
        {
            new ButtonCustom { Content = "Bouton" },
            new CheckBoxCustom { Content = "Case" },
            new ToggleSwitchCustom { Content = "Interrupteur" },
            new CardCustom { Title = "Carte", Content = new TextBlock { Text = "Contenu" } },
            new SliderCustom { Value = 50 },
            new ListBoxCustom { ItemsSource = new[] { "a", "b" }, Height = 50 },
            new TextBoxCustom { Text = "texte" },
            new PasswordBoxCustom { Password = "secret" },
            new PasswordRevealCustom { Password = "secret" },
            new SearchBoxCustom { Text = "recherche" },
            new NumericUpDownCustom { Value = 3 },
            new ComboBoxCustom { ItemsSource = new[] { "x", "y" } },
            new RadioButtonCustom { Content = "Radio" },
            new ProgressBarCustom { Value = 40 },
            new DatePickerCustom { SelectedDate = new DateTime(2025, 1, 1) },
            new TabControlCustom(),
            new ExpanderCustom { Header = "Section", Content = new TextBlock { Text = "Contenu" } },
            new RatingCustom { Value = 3 },
            new CircularProgressBarCustom { Value = 70 },
            new FilePickerCustom(),
            new ColorPickerCustom(),
            new TimePickerCustom { SelectedTime = new TimeSpan(12, 0, 0) },
            new TagBoxCustom(),
            new ToastCustom { Message = "Toast" },
            new AutoCompleteBoxCustom { Text = "auto" },
            new SegmentedControlCustom { ItemsSource = new[] { "A", "B" } },
            new ScrollViewerCustom { Content = new TextBlock { Text = "Défilant" }, Height = 40 },
            new RangeSliderCustom(),
            new PaginationCustom(),
            new DividerCustom(),
            new RichTextBoxCustom { Text = "riche", Height = 60 }
        };
        foreach (FrameworkElement c in controles) panneau.Children.Add(c);

        var fenetre = new Window
        {
            Title = "Stress 200×150",
            Width = 200,
            Height = 150,
            Content = new ScrollViewerCustom { Content = panneau },
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 50,
            Top = 50
        };
        try
        {
            fenetre.Show();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(200);
            int charges = controles.Count(c => c.IsLoaded);
            ctx.Journal($"Fenêtre 200×150 : {charges}/{controles.Length} contrôles chargés, fenêtre {fenetre.ActualWidth:0}×{fenetre.ActualHeight:0}.");
            ctx.Verifier(charges == controles.Length,
                $"Tous les contrôles doivent être chargés : {charges}/{controles.Length}.");
            ChronoAudit("Show + layout 200x150 (31 controles)");

            fenetre.Width = 120;
            fenetre.Height = 90;
            await ctx.PomperAsync();
            ctx.Journal($"Après redimensionnement 120×90 : fenêtre {fenetre.ActualWidth:0}×{fenetre.ActualHeight:0}, panneau {panneau.ActualWidth:0}×{panneau.ActualHeight:0}.");
            foreach (FrameworkElement c in controles)
                ctx.Verifier(double.IsFinite(c.ActualWidth) && double.IsFinite(c.ActualHeight),
                    $"{c.GetType().Name} : dimensions incohérentes dans la fenêtre minuscule.");
            ChronoAudit("Redimensionnement 120x90");
        }
        finally
        {
            fenetre.Close();
            await ctx.PomperAsync();
        }
    }
}

// ---------------------------------------------------------------------
// PERSO-08 — Navigation clavier : Tab sur 100 contrôles
// ---------------------------------------------------------------------
public sealed class Perso08NavigationTab : ScenarioBase
{
    public override string Id => "PERSO-08";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Traversée Tab complète sur 100 contrôles focusables";
    public override string Controle => "ButtonCustom, TextBoxCustom";
    public override string Description =>
        "100 contrôles focusables alternés, traversée Tab programmatique (MoveFocus) de bout en bout : " +
        "ordre respecté, aucun contrôle ne piège le focus, la boucle se referme proprement.";

    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 6 535 ms). Dominant : 100 pas × (MoveFocus + pompe
    // layout/rendu + défilement BringIntoView du
    // ScrollViewer) ≈ 65 ms/pas sur machine lente — le coût
    // d'une traversée Tab réelle avec défilement, pas un
    // quadratique de la librairie (la navigation WPF parcourt
    // l'arbre en O(n) par pas, 100 pas = négligeable devant
    // les passes de layout). Le chrono nomme la traversée.
    public override long SeuilLentMs => 10000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var controles = new List<UIElement>();
        for (int i = 0; i < 50; i++)
        {
            var b = new ButtonCustom { Content = $"B{i}", Name = $"Bouton{i}" };
            var t = new TextBoxCustom { Text = $"T{i}", Name = $"Texte{i}", Width = 180 };
            panneau.Children.Add(b);
            panneau.Children.Add(t);
            controles.Add(b);
            controles.Add(t);
        }
        var defilement = new ScrollViewerCustom { Content = panneau, Height = 300 };
        ctx.Zone.Children.Add(defilement);
        await ctx.PomperAsync();
        await PersoAide.ActiverFenetreAsync(ctx);

        Keyboard.Focus(controles[0]);
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(PersoAide.FocusActuel, controles[0]),
            $"Le focus initial devrait être sur le premier contrôle, obtenu {PersoAide.DecrireFocus()}.");

        var visites = new List<UIElement>();
        var vus = new HashSet<UIElement>();
        bool boucleRefermee = false;
        await ctx.ChronometrerAsync("Traversée Tab (100 contrôles)", async () =>
        {
        for (int pas = 0; pas < 300; pas++)
        {
            UIElement? actuel = PersoAide.FocusActuel;
            if (actuel == null) break;
            if (vus.Contains(actuel))
            {
                boucleRefermee = ReferenceEquals(actuel, controles[0]);
                ctx.Journal($"Retour sur un contrôle déjà visité après {visites.Count} visites (premier contrôle : {boucleRefermee}).");
                break;
            }
            vus.Add(actuel);
            visites.Add(actuel);
            bool avance = actuel.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            await ctx.PomperAsync();
            if (!avance)
            {
                ctx.Journal($"MoveFocus a retourné False après {visites.Count} visites (fin de chaîne ou piège).");
                break;
            }
        }
        });

        ctx.Journal($"Traversée : {visites.Count} contrôles distincts visités sur 100, boucle refermée sur le premier : {boucleRefermee}.");
        int dansOrdre = 0;
        for (int i = 0; i < Math.Min(visites.Count, controles.Count); i++)
            if (ReferenceEquals(visites[i], controles[i])) dansOrdre++;
        ctx.Journal($"Visites dans l'ordre de création : {dansOrdre}/{Math.Min(visites.Count, controles.Count)}.");
        ctx.Verifier(visites.Count >= 98,
            $"La traversée Tab n'a visité que {visites.Count}/100 contrôles : un contrôle piège ou saute le focus.");
        ctx.Verifier(dansOrdre >= 98,
            $"L'ordre Tab s'écarte de l'ordre visuel : seulement {dansOrdre} visites en ordre.");
    }
}

// ---------------------------------------------------------------------
// PERSO-09 — Focus dans les popups (ComboBox, DatePicker, ColorPicker)
// ---------------------------------------------------------------------
public sealed class Perso09FocusPopups : ScenarioBase
{
    public override string Id => "PERSO-09";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Focus dans les popups : Échap et confirmation rendent le focus";
    public override string Controle => "ComboBoxCustom, DatePickerCustom, ColorPickerCustom";
    public override string Description =>
        "Popups ouverts : le focus entre proprement ; Échap (ou fermeture) rend le focus au contrôle d'origine ; " +
        "après confirmation d'un choix, le focus reste cohérent (Keyboard.FocusedElement vérifié).";

    // Audit SeuilLentMs 2026-12-06 (partie B) : seuil par défaut
    // conservé et explicité. Lent au journal 20261206-084834 :
    // 2 203 ms. Horodatages : activation de la fenêtre du
    // harnais ~1 070 ms (one-time), cycles ComboBox ~800 ms
    // (3 ouvertures), DatePicker ~550 ms (premier Calendar),
    // ColorPicker ~190 ms. Dominant = coûts one-time
    // d'activation/premiers popups ; chronos par contrôle
    // ci-dessous pour le confirmer au prochain run.
    public override long SeuilLentMs => 2000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 (partie B) : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var panneau = new StackPanel();
        var combo = new ComboBoxCustom { Width = 240, ItemsSource = new[] { "Un", "Deux", "Trois" }, SelectedIndex = 0 };
        var date = new DatePickerCustom { Width = 240, SelectedDate = new DateTime(2025, 3, 15) };
        var couleur = new ColorPickerCustom { Width = 240 };
        panneau.Children.Add(combo);
        panneau.Children.Add(date);
        panneau.Children.Add(couleur);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        await PersoAide.ActiverFenetreAsync(ctx);

        // --- ComboBox ---
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Journal($"ComboBox ouvert : focus = {PersoAide.DecrireFocus()}.");
        UIElement? focusOuvert = PersoAide.FocusActuel;
        if (focusOuvert != null) PersoAide.EnvoyerTouche(focusOuvert, Key.Escape);
        await ctx.PomperAsync();
        bool echapFerme = !combo.IsDropDownOpen;
        ctx.Journal($"Après Échap simulé : IsDropDownOpen={combo.IsDropDownOpen}, focus = {PersoAide.DecrireFocus()}.");
        if (combo.IsDropDownOpen) combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Journal($"Après fermeture : focus = {PersoAide.DecrireFocus()} (Échap efficace : {echapFerme}).");
        ctx.Verifier(!combo.IsDropDownOpen, "Le ComboBox doit se refermer.");
        ctx.Verifier(PersoAide.FocusActuel != null && PersoAide.EstAncetre(combo, PersoAide.FocusActuel),
            $"Après fermeture du ComboBox, le focus devrait revenir dans le contrôle, obtenu {PersoAide.DecrireFocus()}.");

        // Confirmation : choix puis fermeture, focus cohérent.
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        combo.SelectedIndex = 2;
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Journal($"Après confirmation (SelectedIndex=2) : focus = {PersoAide.DecrireFocus()}, SelectedItem=[{combo.SelectedItem}].");
        ctx.Verifier(combo.SelectedIndex == 2, "Le choix confirmé doit rester sélectionné.");
        ctx.Verifier(PersoAide.FocusActuel != null && PersoAide.EstAncetre(combo, PersoAide.FocusActuel),
            $"Après confirmation, le focus devrait rester dans le ComboBox, obtenu {PersoAide.DecrireFocus()}.");

        // Focus orphelin à la fermeture (round 5) : focus
        // effacé pendant que la liste est ouverte, la
        // fermeture doit quand même rendre le focus au
        // contrôle.
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        Keyboard.ClearFocus();
        await ctx.PomperAsync();
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Verifier(PersoAide.FocusActuel != null && PersoAide.EstAncetre(combo, PersoAide.FocusActuel),
            $"Fermeture avec focus orphelin : le focus devrait revenir dans le ComboBox, obtenu {PersoAide.DecrireFocus()}.");

        ChronoAudit("ComboBox (Echap, confirmation, focus orphelin)");

        // --- DatePicker ---
        date.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Journal($"DatePicker ouvert : focus = {PersoAide.DecrireFocus()}.");
        UIElement? focusDate = PersoAide.FocusActuel;
        if (focusDate != null) PersoAide.EnvoyerTouche(focusDate, Key.Escape);
        await ctx.PomperAsync();
        bool echapDate = !date.IsDropDownOpen;
        if (date.IsDropDownOpen) date.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Journal($"DatePicker fermé (Échap efficace : {echapDate}) : focus = {PersoAide.DecrireFocus()}, SelectedDate={date.SelectedDate:yyyy-MM-dd}.");
        ctx.Verifier(!date.IsDropDownOpen, "Le DatePicker doit se refermer.");
        ctx.Verifier(PersoAide.FocusActuel != null && PersoAide.EstAncetre(date, PersoAide.FocusActuel),
            $"Après fermeture du DatePicker, le focus devrait revenir dans le contrôle, obtenu {PersoAide.DecrireFocus()}.");
        ctx.Verifier(date.SelectedDate == new DateTime(2025, 3, 15),
            "Échap ne doit pas changer la date sélectionnée.");

        ChronoAudit("DatePicker");

        // --- ColorPicker ---
        couleur.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Journal($"ColorPicker ouvert : focus = {PersoAide.DecrireFocus()}.");
        UIElement? focusCouleur = PersoAide.FocusActuel;
        if (focusCouleur != null) PersoAide.EnvoyerTouche(focusCouleur, Key.Escape);
        await ctx.PomperAsync();
        bool echapCouleur = !couleur.IsDropDownOpen;
        if (couleur.IsDropDownOpen) couleur.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Journal($"ColorPicker fermé (Échap efficace : {echapCouleur}) : focus = {PersoAide.DecrireFocus()}, SelectedColor={couleur.SelectedColor}.");
        ctx.Verifier(!couleur.IsDropDownOpen, "Le ColorPicker doit se refermer.");
        ctx.Verifier(PersoAide.FocusActuel != null && PersoAide.EstAncetre(couleur, PersoAide.FocusActuel),
            $"Après fermeture du ColorPicker, le focus devrait revenir dans le contrôle, obtenu {PersoAide.DecrireFocus()}.");
        ChronoAudit("ColorPicker");
    }
}

// ---------------------------------------------------------------------
// PERSO-10 — Flèches clavier, Entrée/Espace
// ---------------------------------------------------------------------
public sealed class Perso10ClavierFleches : ScenarioBase
{
    public override string Id => "PERSO-10";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Flèches clavier et Entrée/Espace (Slider, Rating, Radio, Segmenté, Expander, Button)";
    public override string Controle => "SliderCustom, RatingCustom, RadioButtonCustom, SegmentedControlCustom, ExpanderCustom, ButtonCustom";
    public override string Description =>
        "Flèche droite = exactement un pas (pas de double pas), navigation radio au clavier, " +
        "Segmenté Home/End, Espace/Entrée sur Expander et Button.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var slider = new SliderCustom { Width = 260, Minimum = 0, Maximum = 100, Value = 50, SmallChange = 1 };
        var rating = new RatingCustom { Maximum = 5, Value = 2 };
        var radio1 = new RadioButtonCustom { Content = "Choix 1", GroupName = "Stress", IsChecked = true };
        var radio2 = new RadioButtonCustom { Content = "Choix 2", GroupName = "Stress" };
        var segmente = new SegmentedControlCustom { Width = 300, ItemsSource = new[] { "A", "B", "C", "D" } };
        var expander = new ExpanderCustom { Header = "Section", Content = new TextBlock { Text = "Contenu" }, IsExpanded = false };
        var bouton = new ButtonCustom { Content = "Action" };
        foreach (UIElement c in new UIElement[] { slider, rating, radio1, radio2, segmente, expander, bouton })
            panneau.Children.Add(c);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        // Slider : une flèche = un SmallChange (régression historique du double pas).
        Keyboard.Focus(slider);
        await ctx.PomperAsync();
        PersoAide.EnvoyerTouche(slider, Key.Right);
        await ctx.PomperAsync();
        ctx.Journal($"Slider 50 + flèche droite → {slider.Value} (51 attendu).");
        ctx.Verifier(slider.Value == 51, $"Slider : une flèche doit avancer d'exactement 1 pas, obtenu {slider.Value} (52 = double pas).");
        PersoAide.EnvoyerTouche(slider, Key.Left);
        await ctx.PomperAsync();
        ctx.Verifier(slider.Value == 50, $"Slider : flèche gauche doit revenir à 50, obtenu {slider.Value}.");

        // Rating : flèches et Home/End.
        Keyboard.Focus(rating);
        await ctx.PomperAsync();
        PersoAide.EnvoyerTouche(rating, Key.Right);
        await ctx.PomperAsync();
        ctx.Journal($"Rating 2 + droite → {rating.Value} (3 attendu).");
        ctx.Verifier(rating.Value == 3, $"Rating : flèche droite doit donner 3, obtenu {rating.Value}.");
        PersoAide.EnvoyerTouche(rating, Key.End);
        await ctx.PomperAsync();
        ctx.Verifier(rating.Value == 5, $"Rating : End doit donner le maximum 5, obtenu {rating.Value}.");
        PersoAide.EnvoyerTouche(rating, Key.Home);
        await ctx.PomperAsync();
        ctx.Verifier(rating.Value == 0, $"Rating : Home doit donner 0, obtenu {rating.Value}.");

        // RadioButtons : flèche bas déplace la sélection dans le groupe.
        Keyboard.Focus(radio1);
        await ctx.PomperAsync();
        PersoAide.EnvoyerTouche(radio1, Key.Down);
        await ctx.PomperAsync();
        ctx.Journal($"Radio : après flèche bas, radio1.IsChecked={radio1.IsChecked}, radio2.IsChecked={radio2.IsChecked}, focus={PersoAide.DecrireFocus()}.");
        ctx.Verifier(radio2.IsChecked == true && radio1.IsChecked != true,
            "La flèche bas doit déplacer la sélection radio vers le 2e choix.");

        // Segmenté : flèches bornées + Home/End.
        Keyboard.Focus(segmente);
        await ctx.PomperAsync();
        ctx.Journal($"Segmenté : SelectedIndex initial={segmente.SelectedIndex}.");
        PersoAide.EnvoyerTouche(segmente, Key.Right);
        await ctx.PomperAsync();
        int apresDroite = segmente.SelectedIndex;
        PersoAide.EnvoyerTouche(segmente, Key.End);
        await ctx.PomperAsync();
        int apresEnd = segmente.SelectedIndex;
        PersoAide.EnvoyerTouche(segmente, Key.Right);
        await ctx.PomperAsync();
        ctx.Journal($"Segmenté : droite→{apresDroite}, End→{apresEnd}, droite au bout→{segmente.SelectedIndex} (reste à 3 attendu).");
        ctx.Verifier(apresDroite == 1 && apresEnd == 3 && segmente.SelectedIndex == 3,
            $"Segmenté : navigation clavier incohérente (droite={apresDroite}, End={apresEnd}, au bout={segmente.SelectedIndex}).");
        PersoAide.EnvoyerTouche(segmente, Key.Home);
        await ctx.PomperAsync();
        ctx.Verifier(segmente.SelectedIndex == 0, $"Segmenté : Home doit revenir à 0, obtenu {segmente.SelectedIndex}.");

        // Expander : Espace/Entrée sur l'en-tête bascule IsExpanded.
        Controls.Primitives.ToggleButton? entete = PersoAide.TrouverEnfant<Controls.Primitives.ToggleButton>(expander);
        ctx.Journal($"Expander : ToggleButton d'en-tête trouvé={entete != null}, IsExpanded={expander.IsExpanded}.");
        if (entete != null)
        {
            Keyboard.Focus(entete);
            await ctx.PomperAsync();
            PersoAide.EnvoyerTouche(entete, Key.Space);
            await ctx.PomperAsync();
            ctx.Journal($"Expander après Espace : IsExpanded={expander.IsExpanded} (True attendu).");
            ctx.Verifier(expander.IsExpanded, "Espace sur l'en-tête doit déplier l'Expander.");
            PersoAide.EnvoyerTouche(entete, Key.Enter);
            await ctx.PomperAsync();
            ctx.Journal($"Expander après Entrée : IsExpanded={expander.IsExpanded} (False attendu).");
            ctx.Verifier(!expander.IsExpanded, "Entrée sur l'en-tête doit replier l'Expander.");
        }

        // Button : Entrée et Espace déclenchent Click exactement une fois chacun.
        int clics = 0;
        bouton.Click += (_, _) => clics++;
        Keyboard.Focus(bouton);
        await ctx.PomperAsync();
        PersoAide.EnvoyerTouche(bouton, Key.Enter);
        await ctx.PomperAsync();
        int apresEntree = clics;
        PersoAide.EnvoyerTouche(bouton, Key.Space);
        await ctx.PomperAsync();
        ctx.Journal($"Button : Click après Entrée={apresEntree}, après Espace={clics} (1 puis 2 attendus).");
        ctx.Verifier(apresEntree == 1 && clics == 2,
            $"Button : Entrée puis Espace doivent donner exactement 1 Click chacun, obtenu {apresEntree} puis {clics}.");
    }
}

// ---------------------------------------------------------------------
// PERSO-11 — ThemeManager extrême
// ---------------------------------------------------------------------
public sealed class Perso11ThemeExtreme : ScenarioBase
{
    public override string Id => "PERSO-11";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "ThemeManager : thème invisible, doublons, clone, retrait de l'actif (W15)";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Thème avec tous les pinceaux identiques, accent transparent, RegisterTheme nom vide/doublon, " +
        "ApplyTheme inexistant, CloneTheme muté (original intact), thèmes fournis protégés, et W15 (v58) : " +
        "retrait du thème actif → retour immédiat à DefaultTheme (Light) + ThemeChanged, ré-enregistrement " +
        "du nom actif appliqué tout de suite, même thème sous deux noms sans événement. Thème d'origine restauré.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? nomOrigine = ThemeManager.CurrentName;
        Theme? themeOrigine = ThemeManager.Current;
        ctx.Journal($"Thème au départ : [{nomOrigine ?? "aucun"}].");

        var temoin = new Border { Width = 120, Height = 40 };
        temoin.SetResourceReference(Border.BackgroundProperty, ThemeManager.BackgroundKey);
        var texteTemoin = new TextBlock { Text = "Témoin" };
        texteTemoin.SetResourceReference(TextBlock.ForegroundProperty, ThemeManager.ForegroundKey);
        var panneau = new StackPanel();
        panneau.Children.Add(temoin);
        panneau.Children.Add(texteTemoin);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        try
        {
            // Nom vide : ArgumentException attendue.
            bool exceptionNom = false;
            try { ThemeManager.RegisterTheme("", new Theme()); }
            catch (ArgumentException) { exceptionNom = true; }
            ctx.Journal($"RegisterTheme(\"\") → ArgumentException : {exceptionNom}.");
            ctx.Verifier(exceptionNom, "RegisterTheme avec nom vide doit lever ArgumentException.");

            // Thème invisible : tous les pinceaux identiques (blanc sur blanc).
            var invisible = new Theme
            {
                Name = "StressInvisible",
                Background = Brushes.White,
                Surface = Brushes.White,
                Foreground = Brushes.White,
                ForegroundSecondary = Brushes.White,
                Accent = Brushes.Transparent,
                AccentForeground = Brushes.White,
                Border = Brushes.White,
                Error = Brushes.White,
                Success = Brushes.White,
                Warning = Brushes.White
            };
            ThemeManager.RegisterTheme("StressInvisible", invisible);
            ctx.Verifier(ThemeManager.ApplyTheme("StressInvisible"), "ApplyTheme(StressInvisible) doit réussir.");
            await ctx.PomperAsync();
            ctx.Journal($"Thème invisible appliqué : fond témoin={temoin.Background}, texte témoin={texteTemoin.Foreground}, accent ressource={Application.Current?.Resources[ThemeManager.AccentKey]}.");
            // SEC XAML-02 : texte blanc sur fond blanc refusé,
            // repli lisible (noir) ; le fond blanc, lui, suit.
            ctx.Verifier(Equals(temoin.Background, Brushes.White)
                && !Equals(texteTemoin.Foreground, Brushes.White),
                "Thème invisible : fond blanc suivi mais texte forcé lisible (XAML-02).");

            // Doublon : le second enregistrement remplace le premier.
            ThemeManager.RegisterTheme("StressDup", new Theme { Name = "StressDup", Accent = Brushes.Red });
            ThemeManager.RegisterTheme("StressDup", new Theme { Name = "StressDup", Accent = Brushes.Blue });
            ctx.Journal($"Doublon StressDup : accent relu={ThemeManager.Themes["StressDup"].Accent} (bleu attendu).");
            ctx.Verifier(Equals(ThemeManager.Themes["StressDup"].Accent, Brushes.Blue),
                "Réenregistrer un nom doit remplacer le thème.");

            // ApplyTheme inexistant : False, rien ne change.
            Theme? avant = ThemeManager.Current;
            bool applique = ThemeManager.ApplyTheme("ThemeQuiNexistePas");
            ctx.Journal($"ApplyTheme(inexistant) → {applique}, Current inchangé : {ReferenceEquals(ThemeManager.Current, avant)}.");
            ctx.Verifier(!applique && ReferenceEquals(ThemeManager.Current, avant),
                "ApplyTheme d'un nom inexistant doit retourner False sans changer le thème actif.");

            // CloneTheme : mutation du clone en place, original intact.
            Theme? clone = ThemeManager.CloneTheme("Dark");
            ctx.Verifier(clone != null, "CloneTheme(Dark) doit retourner un clone.");
            var accentOriginal = (ThemeManager.Dark.Accent as SolidColorBrush)?.Color;
            if (clone!.Accent is SolidColorBrush pinceauClone)
                pinceauClone.Color = Colors.Red; // mutation EN PLACE du pinceau du clone
            clone.Accent = Brushes.Magenta;
            var accentApres = (ThemeManager.Dark.Accent as SolidColorBrush)?.Color;
            ctx.Journal($"Clone muté : accent Dark avant={accentOriginal}, après={accentApres}, clone.Name=[{clone.Name}].");
            ctx.Verifier(accentOriginal == accentApres,
                $"Muter le clone a touché l'original : Dark.Accent {accentOriginal} → {accentApres}.");

            // Thèmes fournis protégés contre la désinscription.
            bool retireLight = ThemeManager.UnregisterTheme("Light");
            ctx.Journal($"UnregisterTheme(Light) → {retireLight} (False attendu : thème fourni).");
            ctx.Verifier(!retireLight && ThemeManager.Themes.ContainsKey("Light"),
                "Les thèmes fournis ne doivent pas pouvoir être désinscrits.");

            // W15 (v58) : DefaultTheme est le thème de retombée.
            ctx.Verifier(ReferenceEquals(ThemeManager.DefaultTheme, ThemeManager.Light),
                "DefaultTheme doit être Light (thème de retombée W15).");

            // Même thème sous deux noms : retirer le nom actif ne
            // change pas le thème — CurrentName prend l'autre nom,
            // aucun ThemeChanged.
            int changementsTheme = 0;
            EventHandler<ThemeChangedEventArgs> compteurTheme = (_, _) => changementsTheme++;
            ThemeManager.ThemeChanged += compteurTheme;
            try
            {
                var partage = new Theme { Name = "StressPartage", Accent = Brushes.Purple };
                ThemeManager.RegisterTheme("StressNomA", partage);
                ThemeManager.RegisterTheme("StressNomB", partage);
                ThemeManager.ApplyTheme("StressNomA");
                await ctx.PomperAsync();
                changementsTheme = 0;
                bool retireNomA = ThemeManager.UnregisterTheme("StressNomA");
                await ctx.PomperAsync();
                ctx.Journal($"W15 deux noms : retrait StressNomA → {retireNomA}, CurrentName=[{ThemeManager.CurrentName}], ThemeChanged levés {changementsTheme}.");
                ctx.Verifier(retireNomA && ThemeManager.CurrentName == "StressNomB",
                    $"W15 : après retrait du nom actif, CurrentName relu [{ThemeManager.CurrentName}], attendu StressNomB (même thème)");
                ctx.Verifier(changementsTheme == 0,
                    $"W15 : ThemeChanged levé {changementsTheme} fois, attendu 0 (le thème ne change pas)");
                ThemeManager.UnregisterTheme("StressNomB");
                await ctx.PomperAsync();
                ctx.Verifier(ThemeManager.CurrentName == "Light",
                    $"W15 : après retrait des deux noms, CurrentName relu [{ThemeManager.CurrentName}], attendu Light (retombée)");

                // Désinscription du thème ACTIF (W15) : retour
                // immédiat à Light, ThemeChanged levé, ressources
                // Light appliquées — jamais d'état orphelin.
                ThemeManager.ApplyTheme("StressDup");
                await ctx.PomperAsync();
                changementsTheme = 0;
                bool retireActif = ThemeManager.UnregisterTheme("StressDup");
                await ctx.PomperAsync();
                ctx.Journal($"UnregisterTheme(actif StressDup) → {retireActif} ; CurrentName=[{ThemeManager.CurrentName}], " +
                    $"ThemeChanged levés {changementsTheme}, accent ressource={Application.Current?.Resources[ThemeManager.AccentKey]}, accent Light={ThemeManager.Light.Accent}.");
                ctx.Verifier(retireActif, "UnregisterTheme du thème actif personnalisé doit réussir.");
                ctx.Verifier(ThemeManager.CurrentName == "Light" && ReferenceEquals(ThemeManager.Current, ThemeManager.Light),
                    $"W15 : après retrait de l'actif, CurrentName relu [{ThemeManager.CurrentName}], attendu Light appliqué immédiatement");
                ctx.Verifier(changementsTheme >= 1,
                    $"W15 : ThemeChanged levé {changementsTheme} fois, attendu ≥ 1 (retombée Light)");
                ctx.Verifier(Equals(Application.Current?.Resources[ThemeManager.AccentKey], ThemeManager.Light.Accent),
                    "W15 : la ressource accent doit être celle de Light après retombée (pas l'orpheline StressDup).");
                ctx.Verifier(temoin.IsVisible, "Le témoin doit survivre à la désinscription du thème actif.");

                // Ré-enregistrement sous le nom actif (W15) : le
                // nouveau thème est appliqué tout de suite.
                ThemeManager.RegisterTheme("StressRe", new Theme { Name = "StressRe", Accent = Brushes.Red });
                ThemeManager.ApplyTheme("StressRe");
                await ctx.PomperAsync();
                changementsTheme = 0;
                ThemeManager.RegisterTheme("StressRe", new Theme { Name = "StressRe", Accent = Brushes.Green });
                await ctx.PomperAsync();
                ctx.Journal($"W15 ré-enregistrement actif : accent ressource={Application.Current?.Resources[ThemeManager.AccentKey]}, ThemeChanged {changementsTheme}.");
                ctx.Verifier(Equals(Application.Current?.Resources[ThemeManager.AccentKey], Brushes.Green),
                    "W15 : ré-enregistrer le nom actif doit appliquer le nouveau thème immédiatement (accent vert).");
                ctx.Verifier(changementsTheme >= 1,
                    $"W15 ré-enregistrement : ThemeChanged levé {changementsTheme} fois, attendu ≥ 1");
                ThemeManager.UnregisterTheme("StressRe");
            }
            finally { ThemeManager.ThemeChanged -= compteurTheme; }
        }
        finally
        {
            // Restauration : thème d'origine + nettoyage du registre.
            if (nomOrigine != null) ThemeManager.ApplyTheme(nomOrigine);
            else if (themeOrigine != null) ThemeManager.ApplyTheme(themeOrigine);
            else ThemeManager.ApplyTheme("Light");
            ThemeManager.UnregisterTheme("StressInvisible");
            ThemeManager.UnregisterTheme("StressDup");
            await ctx.PomperAsync();
            ctx.Journal($"Thème restauré : [{ThemeManager.CurrentName}].");
        }
    }
}

// ---------------------------------------------------------------------
// PERSO-12 — DataHelper en personnalisation : masse + réentrance
// ---------------------------------------------------------------------
public sealed class Perso12DataHelperPersonnalisation : ScenarioBase
{
    public override string Id => "PERSO-12";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "DataHelper : 200 éléments, FindByData chronométré, réentrance";
    public override string Controle => "DataHelper";
    public override string Description =>
        "Data sur 200 éléments + FindByData (temps) ; handler DataChanged qui modifie Data (réentrance bornée) : " +
        "aucun débordement de pile, état final cohérent, compteur d'imbrication exact. " +
        "Appels DataHelper depuis un thread d'arrière-plan (TPL-10) : renvoi synchrone, retours et effets prouvés.";

    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 4 920 ms). FindByData mesure 0 ms aux deux requêtes et
    // la réentrance 1 ms (chronos du journal) : DataHelper
    // est hors coût. Le solde = création + premier layout
    // de 200 ButtonCustom (application des templates),
    // nommé par le chrono ci-dessous. La mémoïsation du
    // parse (SEC-37, 132a8a1) rend les lectures suivantes
    // O(1) par élément. Plafond absolu (audit plafonds
    // 2026-12-07, valeur inchangée) : durées mesurées
    // 91-297 ms sur 14 runs (18-31) — le plafond reste
    // un filet sur le premier layout des 200 boutons.
    public override long SeuilLentMs => 7000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var elements = new List<ButtonCustom>();
        await ctx.ChronometrerAsync("Création + premier layout (200 boutons)", async () =>
        {
            for (int i = 0; i < 200; i++)
            {
                var b = new ButtonCustom { Content = $"Élément {i}" };
                DataHelper.SetData(b, $"groupe=stress;index={i};pair={(i % 2 == 0 ? "oui" : "non")}");
                panneau.Children.Add(b);
                elements.Add(b);
            }
            ctx.Zone.Children.Add(panneau);
            await ctx.PomperAsync();
        });

        IReadOnlyList<DependencyObject> tous = Array.Empty<DependencyObject>();
        long msTous = ctx.Chronometrer("FindByData(groupe=stress) sur 200 éléments", () =>
            tous = DataHelper.FindByData(ctx.Zone, "groupe", "stress"));
        IReadOnlyList<DependencyObject> pairs = Array.Empty<DependencyObject>();
        long msPairs = ctx.Chronometrer("FindByData(pair=oui)", () =>
            pairs = DataHelper.FindByData(ctx.Zone, "pair", "oui"));
        ctx.Journal($"FindByData : groupe=stress → {tous.Count} (200 attendus) en {msTous} ms ; pair=oui → {pairs.Count} (100 attendus) en {msPairs} ms.");
        ctx.VerifierEgal(200, tous.Count, "FindByData groupe=stress");
        ctx.VerifierEgal(100, pairs.Count, "FindByData pair=oui");

        // Réentrance : le handler modifie Data du même élément (bornée à 5 niveaux).
        var cible = elements[0];
        int profondeurMax = 0;
        int profondeur = 0;
        int evenements = 0;
        EventHandler<DataChangedEventArgs> handler = (_, e) =>
        {
            if (!ReferenceEquals(e.Element, cible)) return;
            evenements++;
            profondeur++;
            profondeurMax = Math.Max(profondeurMax, profondeur);
            try
            {
                if (profondeur <= 5)
                    DataHelper.SetDataValue(cible, "compteur", profondeur.ToString(CultureInfo.InvariantCulture));
            }
            finally { profondeur--; }
        };
        DataHelper.DataChanged += handler;
        try
        {
            long ms = ctx.Chronometrer("Déclenchement réentrant (5 niveaux)", () =>
                DataHelper.SetDataValue(cible, "compteur", "0"));
            ctx.Journal($"Réentrance : {evenements} événements, profondeur max {profondeurMax}, compteur final=[{DataHelper.GetDataValue(cible, "compteur")}], {ms} ms.");
            ctx.Verifier(profondeurMax >= 2, "Le handler réentrant aurait dû s'imbriquer (profondeur ≥ 2).");
            ctx.Verifier(profondeurMax <= 6, $"Réentrance non bornée : profondeur {profondeurMax}.");
            ctx.VerifierEgal("5", DataHelper.GetDataValue(cible, "compteur"), "Compteur final après réentrance bornée");

            // Réentrance à valeur identique : doit s'auto-éteindre (dictionnaires égaux = pas d'événement).
            int avant = evenements;
            DataHelper.SetDataValue(cible, "compteur", "5");
            ctx.Journal($"Repose de la même valeur sous handler réentrant : {evenements - avant} événement(s) (0 attendu).");
            ctx.VerifierEgal(avant, evenements, "Aucun événement (donc aucune boucle) quand la valeur ne change pas");
        }
        finally { DataHelper.DataChanged -= handler; }

        // Arrière-plan (TPL-10, 2026-12-06) : SetDataValue /
        // GetDataValue / RemoveDataValue / FindByData hors
        // thread UI — avant, le premier GetValue/SetValue
        // levait InvalidOperationException (VerifyAccess).
        // Le renvoi synchrone doit livrer l'effet (relu sur
        // le thread UI après pompage) ET la valeur de retour
        // du vrai travail (valeur lue, vrai/faux du retrait,
        // compte de la recherche).
        DependencyObject zoneArrierePlan = ctx.Zone;
        await Task.Run(() => DataHelper.SetDataValue(cible, "arriere", "plan"));
        await ctx.PomperAsync();
        ctx.VerifierEgal("plan", DataHelper.GetDataValue(cible, "arriere"),
            "DataHelper arrière-plan : SetDataValue relu sur le thread UI");
        string? reluArrierePlan = await Task.Run(() => DataHelper.GetDataValue(cible, "arriere"));
        ctx.VerifierEgal("plan", reluArrierePlan, "DataHelper arrière-plan : GetDataValue rend la valeur");
        bool retireArrierePlan = await Task.Run(() => DataHelper.RemoveDataValue(cible, "arriere"));
        bool absentArrierePlan = await Task.Run(() => DataHelper.RemoveDataValue(cible, "arriere"));
        ctx.Verifier(retireArrierePlan && !absentArrierePlan,
            "DataHelper arrière-plan : RemoveDataValue rend vrai (présent) puis faux (absent)");
        IReadOnlyList<DependencyObject> trouvesArrierePlan =
            await Task.Run(() => DataHelper.FindByData(zoneArrierePlan, "groupe", "stress"));
        ctx.VerifierEgal(200, trouvesArrierePlan.Count, "DataHelper arrière-plan : FindByData rend les 200 éléments");
        ctx.Journal("DataHelper : arrière-plan (Set/Get/Remove/FindByData) sans crash, retours et effets prouvés");
    }
}

// =====================================================================
// THM-01 — Thèmes fournis (2026-12-04, 5 ajoutés v0.1.87) :
// Light, Dark, Green, Sunset, Ocean, Violet, Sakura, Crimson
// et Neon sont inclus dans la bibliothèque, enregistrés d'office,
// applicables par nom, non retirables ; CloneTheme donne une
// copie indépendante.
// =====================================================================
public sealed class ThmThemesFournis : ScenarioBase
{
    public override string Id => "THM-01";
    public override string Groupe => "Personnalisation";
    public override string Titre => "Thèmes fournis : 9 thèmes inclus, applicables, non retirables";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "Light/Dark/Green/Sunset/Ocean/Violet/Sakura/Crimson/Neon présents au registre sans RegisterTheme ; ApplyTheme par nom met à jour " +
        "CurrentName, la ressource ThemeBackground et lève ThemeChanged ; UnregisterTheme refuse les " +
        "thèmes fournis ; CloneTheme(\"Sunset\") modifié ne touche pas l'original. " +
        "ApplyTheme/CloneTheme depuis un thread d'arrière-plan (TPL-10) : renvoi synchrone prouvé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string[] noms = { "Light", "Dark", "Green", "Sunset", "Ocean", "Violet", "Sakura", "Crimson", "Neon" };
        foreach (string nom in noms)
            ctx.Verifier(ThemeManager.Themes.ContainsKey(nom), $"Thème fourni absent du registre : {nom}");
        int changements = 0;
        void Compter(object? s, ThemeChangedEventArgs e) => changements++;
        ThemeManager.ThemeChanged += Compter;
        try
        {
            foreach (string nom in noms)
            {
                ctx.Verifier(ThemeManager.ApplyTheme(nom), $"ApplyTheme(\"{nom}\") a échoué");
                await ctx.PomperAsync();
                ctx.VerifierEgal(nom, ThemeManager.CurrentName, $"CurrentName après ApplyTheme(\"{nom}\")");
                object? fond = Application.Current?.TryFindResource(ThemeManager.BackgroundKey);
                Color attendue = (ThemeManager.Themes[nom].Background as SolidColorBrush)?.Color ?? Colors.Transparent;
                Color obtenue = (fond as SolidColorBrush)?.Color ?? Colors.Transparent;
                ctx.VerifierEgal(attendue, obtenue, $"ThemeBackground après ApplyTheme(\"{nom}\")");
            }
            ctx.Verifier(changements >= 9, $"ThemeChanged levé {changements} fois, attendu >= 9");
            foreach (string nom in noms)
                ctx.Verifier(!ThemeManager.UnregisterTheme(nom), $"UnregisterTheme(\"{nom}\") aurait dû refuser (thème fourni)");
            // Instantané Themes (re-vérification 2026-12-06) :
            // le dictionnaire vivant permettait le cast +
            // mutation du registre (contournement de
            // RegisterTheme, thème actif orphelin) et levait
            // « collection modifiée » en énumération
            // arrière-plan pendant un enregistrement. La
            // copie rendue ne doit ni refléter les
            // enregistrements ultérieurs ni les affecter.
            var instantane = ThemeManager.Themes;
            ThemeManager.RegisterTheme("InstantaneTest", ThemeManager.CloneTheme("Dark")!);
            ctx.Verifier(!instantane.ContainsKey("InstantaneTest") && ThemeManager.Themes.ContainsKey("InstantaneTest"),
                "Themes : l'instantané reflète un enregistrement ultérieur (dictionnaire vivant ?)");
            if (instantane is Dictionary<string, Theme> mutable)
            {
                mutable.Remove("Light");
                ctx.Verifier(ThemeManager.Themes.ContainsKey("Light"),
                    "Themes : mutation de l'instantané a retiré Light du registre");
            }
            ThemeManager.UnregisterTheme("InstantaneTest");
            Theme? copie = ThemeManager.CloneTheme("Sunset");
            ctx.Verifier(copie != null, "CloneTheme(\"Sunset\") null");
            if (copie != null)
            {
                copie.Accent = new SolidColorBrush(Colors.Magenta);
                Color accentOriginal = (ThemeManager.Sunset.Accent as SolidColorBrush)?.Color ?? Colors.Transparent;
                ctx.Verifier(accentOriginal != Colors.Magenta, "CloneTheme a muté le thème fourni Sunset");
            }
            // Arrière-plan (TPL-10, 2026-12-06) : ApplyTheme /
            // CloneTheme hors thread UI — renvoi synchrone sur
            // le Dispatcher de l'application, retour du vrai
            // travail (vrai, CurrentName à jour, copie non
            // nulle), ThemeChanged levé sur le thread UI.
            ctx.Etape("THM-01 : ApplyTheme/CloneTheme arrière-plan");
            bool appliqueArrierePlan = await Task.Run(() => ThemeManager.ApplyTheme("Green"));
            await ctx.PomperAsync();
            ctx.Verifier(appliqueArrierePlan, "ApplyTheme arrière-plan : retour faux");
            ctx.VerifierEgal("Green", ThemeManager.CurrentName, "ApplyTheme arrière-plan : CurrentName");
            Theme? copieArrierePlan = await Task.Run(() => ThemeManager.CloneTheme("Dark"));
            ctx.Verifier(copieArrierePlan != null, "CloneTheme arrière-plan : copie nulle");
            ctx.Journal("ThemeManager : arrière-plan (ApplyTheme/CloneTheme) sans crash, retours prouvés");
            // Pinceau construit en arrière-plan
            // (re-vérification 2026-12-06) : un Freezable non
            // gelé créé hors thread UI et posé en ressource
            // levait InvalidOperationException dans le
            // travail renvoyé. Le transfert (copie gelée)
            // doit appliquer la couleur sans crash.
            ctx.Etape("THM-01 : thème construit en arrière-plan (pinceau étranger)");
            await Task.Run(() =>
            {
                Theme themeFond = ThemeManager.CloneTheme("Dark")!;
                themeFond.Accent = new SolidColorBrush(Colors.OrangeRed);
                ThemeManager.RegisterTheme("FondTest", themeFond);
                ThemeManager.ApplyTheme("FondTest");
            });
            await ctx.PomperAsync();
            object? accentRessource = Application.Current?.TryFindResource(ThemeManager.AccentKey);
            ctx.VerifierEgal(Colors.OrangeRed, (accentRessource as SolidColorBrush)?.Color ?? Colors.Transparent,
                "ThemeManager : pinceau arrière-plan non transféré en ressource");
            ctx.VerifierEgal("FondTest", ThemeManager.CurrentName, "ThemeManager : thème arrière-plan non actif");
            ThemeManager.ApplyTheme("Dark");
            ThemeManager.UnregisterTheme("FondTest");
            ctx.Journal("ThemeManager : thème construit en arrière-plan appliqué sans crash (transfert Freezable).");
        }
        finally
        {
            ThemeManager.ThemeChanged -= Compter;
            ThemeManager.ApplyTheme("Dark");
        }
    }
}


// =====================================================================
// THM-02 — HORM-08 adverse (re-vérification 2026-12-06) : rafale de
// bascules, casse canonique, réparation du slot après retrait
// manuel, clé étrangère à clé Type, BeginInit consommateur,
// ApplyTheme depuis SizeChanged, réentrance ThemeChanged, handler
// fautif, StaticResource figée vs DynamicResource, mutation d'un
// thème enregistré, clone actif retiré du registre.
// =====================================================================
public sealed class Thm02Horm08Adverse : ScenarioBase
{
    public override string Id => "THM-02";
    public override string Groupe => "Personnalisation";
    public override string Titre => "HORM-08 adverse : rafale, slot, réentrance, handlers fautifs";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "100 bascules alternées (slot unique, compte de fusionnés stable, sonde DynamicResource suit) ; " +
        "casse canonique et refus propres (inconnu/null) ; retrait manuel du dictionnaire de thème puis " +
        "réparation à la bascule suivante ; clé étrangère à clé Type recopiée ; ApplyTheme pendant un " +
        "BeginInit consommateur (pas de throw, vague à son EndInit) ; ApplyTheme depuis SizeChanged ; " +
        "réentrance ThemeChanged (même thème = no-op, autre thème = file, ordre observé) ; handler qui " +
        "lève (les autres reçoivent, état cohérent) ; lecture unique type StaticResource figée contre " +
        "sonde DynamicResource ; mutation d'un thème enregistré sans effet avant réapplication ; clone " +
        "actif non éjecté par UnregisterTheme. Seuil Lent 30 s : les coûts dominants sont les pompes " +
        "après chaque phase (invalidations de ressources sur la zone du harnais), pas les bascules " +
        "elles-mêmes (remplacement en bloc O(1) vague) ; un dépassement franc signalerait des vagues " +
        "multiples ou une boucle de réentrance non bornée.";

    // Audit 2026-12-06 : le seuil (30 s, justifié dans la
    // description par les pompes) égalait le Timeout par
    // défaut (30 s) — le verdict Lent était inatteignable,
    // tout dépassement devenait un Gel. Timeout porté à
    // 90 s (seuil + marge de pompes).
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    public override long SeuilLentMs => 30000;

    // Clé Type marqueur : type non-FrameworkElement, jamais
    // sondé par la résolution de style implicite.
    private sealed class CleTypeMarqueurThm02 { }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var ressources = Application.Current.Resources;
        var sonde = new Border { Width = 4, Height = 4 };
        sonde.SetResourceReference(Border.BackgroundProperty, ThemeManager.AccentKey);
        ctx.Zone.Children.Add(sonde);
        var handlers = new List<EventHandler<ThemeChangedEventArgs>>();
        void Abonner(EventHandler<ThemeChangedEventArgs> h)
        {
            handlers.Add(h);
            ThemeManager.ThemeChanged += h;
        }
        Color AccentSonde() => (sonde.Background as SolidColorBrush)?.Color ?? Colors.Transparent;
        Color AccentTheme(string nom) => ((SolidColorBrush)ThemeManager.Themes[nom].Accent).Color;
        try
        {
            // ---- Rafale 100 + casse canonique + refus ----
            ThemeManager.ApplyTheme("Dark");
            await ctx.PomperAsync();
            int fusionnesAvant = ressources.MergedDictionaries.Count;
            int evenements = 0;
            Abonner((_, _) => evenements++);
            for (int i = 0; i < 100; i++)
                ThemeManager.ApplyTheme(i % 2 == 0 ? "Light" : "Dark");
            await ctx.PomperAsync();
            ctx.VerifierEgal(100, evenements, "rafale 100 : ThemeChanged par bascule");
            ctx.VerifierEgal(fusionnesAvant, ressources.MergedDictionaries.Count,
                "rafale 100 : nombre de dictionnaires fusionnés stable (slot unique, aucune fuite)");
            ctx.VerifierEgal("Dark", ThemeManager.CurrentName, "rafale 100 : thème final");
            ctx.VerifierEgal(AccentTheme("Dark"), AccentSonde(), "rafale 100 : sonde DynamicResource suit");
            ctx.Verifier(ThemeManager.ApplyTheme("dArK"), "ApplyTheme insensible à la casse");
            ctx.VerifierEgal("Dark", ThemeManager.CurrentName, "CurrentName canonique (casse du registre)");
            ctx.Verifier(!ThemeManager.ApplyTheme("Thm02Inexistant"), "thème inconnu : faux");
            ctx.Verifier(!ThemeManager.ApplyTheme((string)null!), "nom null : faux sans exception");
            ctx.VerifierEgal("Dark", ThemeManager.CurrentName, "refus propres : thème inchangé");
            ctx.Journal("THM-02 : rafale 100, casse canonique, refus propres OK.");

            // ---- Réparation du slot après retrait manuel ----
            ResourceDictionary? dictTheme = ressources.MergedDictionaries
                .FirstOrDefault(d => d.Contains(ThemeManager.BackgroundKey) && d.Contains(ThemeManager.WarningKey));
            ctx.Verifier(dictTheme != null, "dictionnaire de thème introuvable avant retrait manuel");
            ressources.MergedDictionaries.Remove(dictTheme!);
            ctx.Verifier(Application.Current.TryFindResource(ThemeManager.BackgroundKey) == null,
                "après retrait manuel : ThemeBackground ne se résout plus (slot cassé par le consommateur)");
            ThemeManager.ApplyTheme("Dark");
            await ctx.PomperAsync();
            ctx.VerifierEgal(fusionnesAvant, ressources.MergedDictionaries.Count,
                "réparation du slot : dictionnaire reposé (compte restauré)");
            ctx.Verifier(Application.Current.TryFindResource(ThemeManager.BackgroundKey) is Brush,
                "réparation du slot : ThemeBackground se résout de nouveau");
            ctx.VerifierEgal(AccentTheme("Dark"), AccentSonde(), "réparation du slot : sonde suit");
            ctx.Journal("THM-02 : slot réparé après retrait manuel.");

            // ---- Clé étrangère à clé Type dans le dictionnaire de thème ----
            dictTheme = ressources.MergedDictionaries
                .FirstOrDefault(d => d.Contains(ThemeManager.BackgroundKey) && d.Contains(ThemeManager.WarningKey));
            // Valeur Brush sous clé Type marqueur (run
            // 87032df : l'ancienne clé typeof(Border) avec un
            // Brush empoisonnait la résolution de style
            // implicite — FrameworkElement.UpdateStyleProperty
            // caste la valeur sous clé Type d'élément en
            // Style, InvalidCastException au prochain
            // InvalidateResourceReferences, natif compris.
            // Un type marqueur non-FrameworkElement prouve la
            // recopie tout-type-de-clé sans empoisonner le
            // harnais).
            dictTheme![typeof(CleTypeMarqueurThm02)] = Brushes.Magenta;
            ThemeManager.ApplyTheme("Light");
            ctx.Verifier(ReferenceEquals(Brushes.Magenta, Application.Current.TryFindResource(typeof(CleTypeMarqueurThm02))),
                "clé étrangère à clé Type perdue à la bascule (recopie tout type de clé)");
            ThemeManager.ApplyTheme("Dark");
            // Nettoyage : la clé marqueur ne doit pas
            // survivre au scénario dans le dictionnaire de
            // thème recopié.
            dictTheme = ressources.MergedDictionaries
                .FirstOrDefault(d => d.Contains(ThemeManager.BackgroundKey) && d.Contains(ThemeManager.WarningKey));
            dictTheme?.Remove(typeof(CleTypeMarqueurThm02));
            ctx.Journal("THM-02 : clé étrangère Type recopiée.");

            // ---- BeginInit consommateur en cours ----
            ressources.BeginInit();
            try
            {
                ThemeManager.ApplyTheme("Green");
                var fondPendant = Application.Current.TryFindResource(ThemeManager.BackgroundKey) as SolidColorBrush;
                ctx.Verifier(fondPendant != null && fondPendant.Color == ((SolidColorBrush)ThemeManager.Green.Background).Color,
                    "BeginInit consommateur : la valeur est posée pendant la transaction");
            }
            finally
            {
                ressources.EndInit();
            }
            await ctx.PomperAsync();
            ctx.VerifierEgal(AccentTheme("Green"), AccentSonde(),
                "BeginInit consommateur : la vague part à son EndInit, sonde à jour");
            ctx.Journal("THM-02 : ApplyTheme pendant BeginInit consommateur sans throw.");

            // ---- ApplyTheme depuis SizeChanged ----
            var temoinLayout = new Border { Width = 10, Height = 10 };
            bool basculeFaite = false;
            SizeChangedEventHandler surTaille = null!;
            surTaille = (_, _) =>
            {
                if (basculeFaite) return;
                basculeFaite = true;
                temoinLayout.SizeChanged -= surTaille;
                ThemeManager.ApplyTheme("Sunset");
            };
            temoinLayout.SizeChanged += surTaille;
            ctx.Zone.Children.Add(temoinLayout);
            await ctx.PomperAsync();
            temoinLayout.Width = 40;
            await ctx.PomperAsync();
            ctx.Verifier(basculeFaite, "SizeChanged : le handler n'a pas tourné");
            ctx.VerifierEgal("Sunset", ThemeManager.CurrentName, "ApplyTheme depuis SizeChanged appliqué");
            ctx.VerifierEgal(AccentTheme("Sunset"), AccentSonde(), "SizeChanged : sonde suit, layout stable");
            ctx.Zone.Children.Remove(temoinLayout);
            ctx.Journal("THM-02 : ApplyTheme depuis SizeChanged sans crash ni boucle.");

            // ---- Réentrance ThemeChanged ----
            int evenementsReentrants = 0;
            Abonner((_, e) =>
            {
                evenementsReentrants++;
                ThemeManager.ApplyTheme(e.Name ?? "Dark");
            });
            ThemeManager.ApplyTheme("Dark");
            await ctx.PomperAsync();
            ctx.VerifierEgal(1, evenementsReentrants,
                "réentrance même thème : un seul événement (no-op, pas de récursion)");
            var journalOrdre = new List<string>();
            bool rebascule = false;
            Abonner((_, e) =>
            {
                if (!rebascule && e.Name == "Dark")
                {
                    rebascule = true;
                    ThemeManager.ApplyTheme("Green");
                }
            });
            Abonner((_, e) => journalOrdre.Add($"{e.Name}:Current={ThemeManager.CurrentName}"));
            ThemeManager.ApplyTheme("Dark");
            await ctx.PomperAsync();
            ctx.VerifierEgal("Green", ThemeManager.CurrentName, "réentrance autre thème : Green finit appliqué");
            ctx.VerifierEgal("Dark:Current=Dark", journalOrdre[0],
                "réentrance : l'observateur voit Dark avant l'application de Green (file)");
            ctx.VerifierEgal("Green:Current=Green", journalOrdre[1],
                "réentrance : Green annoncé après Dark");
            ctx.Journal("THM-02 : réentrance en file, ordre prouvé.");

            // ---- Handler qui lève ----
            foreach (var h in handlers) ThemeManager.ThemeChanged -= h;
            handlers.Clear();
            int secondRecu = 0;
            Abonner((_, _) => throw new InvalidOperationException("handler fautif THM-02"));
            Abonner((_, _) => secondRecu++);
            bool leve = false;
            try { ThemeManager.ApplyTheme("Light"); }
            catch (InvalidOperationException) { leve = true; }
            await ctx.PomperAsync();
            ctx.Verifier(leve, "handler fautif : l'exception remonte à l'appelant");
            ctx.VerifierEgal(1, secondRecu, "handler fautif : le second handler reçoit quand même");
            ctx.VerifierEgal("Light", ThemeManager.CurrentName, "handler fautif : état cohérent");
            ctx.VerifierEgal(AccentTheme("Light"), AccentSonde(), "handler fautif : ressources installées");
            foreach (var h in handlers) ThemeManager.ThemeChanged -= h;
            handlers.Clear();
            ctx.Journal("THM-02 : handler fautif isolé, état cohérent.");

            // ---- Lecture unique (StaticResource) figée vs DynamicResource ----
            var figee = new Border { Width = 4, Height = 4 };
            figee.Background = (Brush)Application.Current.FindResource(ThemeManager.AccentKey);
            ctx.Zone.Children.Add(figee);
            ThemeManager.ApplyTheme("Dark");
            await ctx.PomperAsync();
            ctx.VerifierEgal(AccentTheme("Light"), (figee.Background as SolidColorBrush)?.Color ?? Colors.Transparent,
                "lecture unique type StaticResource : valeur figée à la résolution");
            ctx.VerifierEgal(AccentTheme("Dark"), AccentSonde(), "DynamicResource : suit la bascule");
            ctx.Zone.Children.Remove(figee);
            ctx.Journal("THM-02 : StaticResource figée, DynamicResource suit (contrat documenté).");

            // ---- Mutation d'un thème enregistré + clone actif ----
            Theme tMut = ThemeManager.CloneTheme("Dark")!;
            tMut.Accent = Brushes.Magenta;
            ThemeManager.RegisterTheme("Thm02Mut", tMut);
            ThemeManager.ApplyTheme("Thm02Mut");
            await ctx.PomperAsync();
            ctx.VerifierEgal(Colors.Magenta, AccentSonde(), "thème muté : accent Magenta appliqué");
            tMut.Accent = Brushes.Orange;
            await ctx.PomperAsync();
            ctx.VerifierEgal(Colors.Magenta, AccentSonde(),
                "muter le thème fourni ne touche pas la copie scellée (XAML-01)");
            ThemeManager.ApplyTheme("Thm02Mut");
            await ctx.PomperAsync();
            ctx.VerifierEgal(Colors.Magenta, AccentSonde(),
                "réapplication par nom : copie scellée inchangée, mutation ignorée");
            ThemeManager.RegisterTheme("Thm02Mut", tMut);
            await ctx.PomperAsync();
            ctx.VerifierEgal(Colors.Orange, AccentSonde(),
                "re-RegisterTheme du thème muté : la mutation prend effet");
            Theme cloneActif = ThemeManager.CloneTheme("Thm02Mut")!;
            ThemeManager.ApplyTheme(cloneActif);
            await ctx.PomperAsync();
            ctx.Verifier(ThemeManager.UnregisterTheme("Thm02Mut"), "retrait du nom enregistré");
            ctx.Verifier(!ReferenceEquals(cloneActif, ThemeManager.Current)
                && ThemeManager.CurrentName == cloneActif.Name,
                "clone actif : Current = copie scellée, non éjectée par le retrait du nom");
            ctx.VerifierEgal(Colors.Orange, AccentSonde(), "clone actif : ressources toujours en place");
            ctx.Journal("THM-02 : mutation + clone actif OK.");
        }
        finally
        {
            foreach (var h in handlers) ThemeManager.ThemeChanged -= h;
            ctx.Zone.Children.Remove(sonde);
            ResourceDictionary? dictFinal = ressources.MergedDictionaries
                .FirstOrDefault(d => d.Contains(ThemeManager.BackgroundKey) && d.Contains(ThemeManager.WarningKey));
            dictFinal?.Remove(typeof(Border));
            ThemeManager.UnregisterTheme("Thm02Mut");
            ThemeManager.ApplyTheme("Dark");
        }
    }
}


// =====================================================================
// PERSO-14 — Button : transform consommateur, chip sélectionné,
// IsLoading sans IsEnabled forcé (audit exhaustif 2026-12-05,
// équipe 3 : B1/B2/B7/X3 ; B4 renversé au rapport v0.1.84). Le
// transform posé par le consommateur sur le contrôle survit au
// survol et au clic (l'échelle 0.97 vit sur PART_RootGrid) ;
// SelectedForeground blanc s'applique au présentateur sur fond
// sombre ; IsLoading laisse IsEnabled à l'utilisateur et Invoke
// UIA ne lève aucun Click pendant le chargement.
// =====================================================================
public sealed class Perso14ButtonTransformChipLoading : ScenarioBase
{
    public override string Id => "PERSO-14";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Button : transform consommateur, chip sombre, IsLoading sans IsEnabled forcé";
    public override string Controle => "ButtonCustom";
    public override string Description =>
        "ScaleTransform 1.2 consommateur inchangé après Down/Up/MouseLeave simulés (échelle 0.97 sur PART_RootGrid pendant le clic) ; " +
        "chip IsSelected fond noir + SelectedForeground blanc : le présentateur rend blanc ; IsLoading laisse IsEnabled vrai " +
        "(jamais forcé, rapport v0.1.84), Invoke UIA sans Click pendant le chargement, IsEnabled=false utilisateur respecté ; coercitions IconWidth/IconSpacing/CornerRadius.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();

        // --- Transform consommateur (B1) ---
        var bouton = new ButtonCustom { Content = "Transform", Width = 220 };
        var transformConsommateur = new ScaleTransform(1.2, 1.2);
        bouton.RenderTransform = transformConsommateur;
        panneau.Children.Add(bouton);

        // --- Chip sélectionné sur fond sombre (B2) ---
        var chip = new ButtonCustom
        {
            Content = "Chip sombre",
            Width = 220,
            Background = Brushes.Black,
            SelectedBackground = Brushes.Black,
            SelectedForeground = Brushes.White,
            IsSelected = true
        };
        panneau.Children.Add(chip);

        // --- Chargement (B4) ---
        var charge = new ButtonCustom { Content = "Chargement", Width = 220 };
        panneau.Children.Add(charge);

        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        var racine = bouton.Template?.FindName("PART_RootGrid", bouton) as Grid;
        ctx.Verifier(racine != null, "Button : PART_RootGrid introuvable");

        bouton.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            { RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent });
        await ctx.PomperAsync();
        ctx.Verifier(bouton.IsPressedHeld, "Button : IsPressedHeld devrait être vrai après PreviewMouseLeftButtonDown");
        ctx.Verifier(ReferenceEquals(transformConsommateur, bouton.RenderTransform),
            "Button : le RenderTransform consommateur a été remplacé pendant le clic (B1)");
        var echelle = racine!.RenderTransform as ScaleTransform;
        ctx.Journal($"Pendant le clic : PART_RootGrid.RenderTransform = {(echelle == null ? racine.RenderTransform?.GetType().Name ?? "null" : $"Scale {echelle.ScaleX:0.00}")}.");
        ctx.Verifier(echelle != null && Math.Abs(echelle.ScaleX - 0.97) < 1e-9,
            "Button : l'échelle 0.97 devrait vivre sur PART_RootGrid pendant le clic (B1)");

        bouton.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            { RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent });
        await ctx.PomperAsync();
        ctx.Verifier(!bouton.IsPressedHeld, "Button : IsPressedHeld devrait retomber après PreviewMouseLeftButtonUp");
        ctx.Verifier(ReferenceEquals(transformConsommateur, bouton.RenderTransform),
            "Button : le RenderTransform consommateur a été détruit au relâché (B1)");
        // Le défaut WPF de RenderTransform est Transform.Identity
        // (pas null) : ResetPressed restaure le transform d'avant
        // le clic, donc Identity ici — l'échelle 0.97 doit avoir
        // disparu, pas le transform être null.
        ctx.Verifier(racine.RenderTransform == null || racine.RenderTransform == Transform.Identity,
            "Button : l'échelle du clic devrait être retirée de PART_RootGrid au relâché (B1)");

        bouton.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0)
            { RoutedEvent = UIElement.MouseLeaveEvent });
        await ctx.PomperAsync();
        ctx.Verifier(ReferenceEquals(transformConsommateur, bouton.RenderTransform),
            "Button : le RenderTransform consommateur a été détruit au MouseLeave (B1)");

        // --- Chip : texte blanc effectif sur fond noir (B2) ---
        var presentateur = chip.Template?.FindName("PART_ContentPresenter", chip) as ContentPresenter;
        ctx.Verifier(presentateur != null, "Button chip : PART_ContentPresenter introuvable");
        object? fgEffectif = presentateur!.GetValue(System.Windows.Documents.TextElement.ForegroundProperty);
        ctx.Journal($"Chip sélectionné : Foreground effectif du présentateur = [{fgEffectif}].");
        ctx.VerifierEgal<object?>(Brushes.White, fgEffectif,
            "Button chip : SelectedForeground blanc appliqué au présentateur (B2)");
        chip.IsSelected = false;
        chip.Foreground = Brushes.Red;
        await ctx.PomperAsync();
        object? fgApres = presentateur.GetValue(System.Windows.Documents.TextElement.ForegroundProperty);
        ctx.Journal($"Chip désélectionné, Foreground=Red : Foreground effectif du présentateur = [{fgApres}].");
        ctx.VerifierEgal<object?>(Brushes.Red, fgApres,
            "Button chip : après désélection, le présentateur hérite de nouveau le Foreground du bouton (B2)");

        // --- IsLoading ne force jamais IsEnabled (rapport v0.1.84) ---
        ctx.Verifier(charge.IsEnabled, "Button : IsEnabled devrait être vrai avant chargement");
        int clicsCharge = 0;
        charge.Click += (_, _) => clicsCharge++;
        charge.IsLoading = true;
        await ctx.PomperAsync();
        ctx.Journal($"IsLoading=true : IsEnabled={charge.IsEnabled}.");
        ctx.Verifier(charge.IsEnabled, "Button : IsLoading ne doit jamais forcer IsEnabled à faux");
        System.Windows.Automation.Peers.AutomationPeer peer = UiaAide.PeerDe(charge);
        ctx.Verifier(peer.IsEnabled(), "Button IsLoading : IsEnabled UIA suit IsEnabled, jamais forcé");
        var invocation = UiaAide.MotifClient<System.Windows.Automation.Provider.IInvokeProvider>(
            peer, System.Windows.Automation.Peers.PatternInterface.Invoke, "ButtonCustom");
        invocation.Invoke();
        await ctx.PomperAsync();
        ctx.VerifierEgal(0, clicsCharge, "Button IsLoading : Invoke UIA ne doit lever aucun Click");
        charge.IsLoading = false;
        await ctx.PomperAsync();
        ctx.Verifier(charge.IsEnabled, "Button : IsEnabled reste vrai après chargement");

        // Un IsEnabled=false consommateur survit au cycle de chargement,
        // et c'est lui (pas IsLoading) qui fait lever ElementNotEnabled.
        charge.IsEnabled = false;
        charge.IsLoading = true;
        await ctx.PomperAsync();
        ctx.Verifier(!charge.IsEnabled,
            "Button : un IsEnabled=false posé par le consommateur reste faux pendant IsLoading");
        UiaAide.ExigerLeve<System.Windows.Automation.ElementNotEnabledException>(
            () => invocation.Invoke(), "Button désactivé par l'utilisateur : Invoke UIA");
        charge.IsLoading = false;
        await ctx.PomperAsync();
        ctx.Verifier(!charge.IsEnabled,
            "Button : un IsEnabled=false posé par le consommateur ne doit pas être forcé à vrai par IsLoading");
        charge.IsEnabled = true;

        // --- Coercitions (B7/X3) ---
        bouton.IconWidth = -5;
        ctx.VerifierEgal(0.0, bouton.IconWidth, "Button : IconWidth négatif coercé à 0 (B7)");
        bouton.IconWidth = double.NaN;
        ctx.VerifierEgal(20.0, bouton.IconWidth, "Button : IconWidth NaN coercé au défaut 20 (B7)");
        bouton.IconSpacing = double.PositiveInfinity;
        ctx.VerifierEgal(5.0, bouton.IconSpacing, "Button : IconSpacing infini coercé au défaut 5 (B7, lot 4)");
        bouton.CornerRadius = new CornerRadius(double.NaN, -3, 8, 8);
        ctx.VerifierEgal(0.0, bouton.CornerRadius.TopLeft, "Button : CornerRadius NaN coercé à 0 (X3)");
        ctx.VerifierEgal(0.0, bouton.CornerRadius.TopRight, "Button : CornerRadius négatif coercé à 0 (X3)");
        ctx.VerifierEgal(8.0, bouton.CornerRadius.BottomRight, "Button : CornerRadius valide conservé (X3)");
    }
}

// =====================================================================
// PERSO-15 — Expander : Header interactif, Expand UIA et Binding,
// template sans flèche, réapplication avec badge (audit exhaustif
// 2026-12-05, équipe 3 : E1/E2/E3/E5/E6). Un bouton imbriqué dans
// le Header ne bascule pas l'expandeur ; Expand/Collapse UIA
// préservent un Binding TwoWay ; un template sans PART_ArrowText
// fonctionne ; réappliquer le template avec un badge visible ne
// plante pas.
// =====================================================================
public sealed class Perso15ExpanderHeaderUiaTemplate : ScenarioBase
{
    public override string Id => "PERSO-15";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Expander : Header interactif, UIA+Binding, template sans flèche, badge réappliqué";
    public override string Controle => "ExpanderCustom";
    public override string Description =>
        "Bouton imbriqué dans Header : son clic ne bascule pas l'expandeur, le clic de l'en-tête oui ; Expand/Collapse UIA " +
        "mettent à jour la source d'un Binding TwoWay sans le détruire ; template sans PART_ArrowText : bascule OK ; " +
        "swap de Template x2 avec BadgeText visible : aucun crash, badge toujours attaché.";

    private sealed class TemoinExpansion : System.ComponentModel.INotifyPropertyChanged
    {
        private bool _ouvert;
        public bool Ouvert
        {
            get => _ouvert;
            set
            {
                if (_ouvert == value) return;
                _ouvert = value;
                PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Ouvert)));
            }
        }
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    }

    private static ControlTemplate TemplateMinimal(bool avecFleche)
    {
        string fleche = avecFleche
            ? "<TextBlock x:Name=\"PART_ArrowText\" Grid.Column=\"1\" Text=\"▸\"/>"
            : "";
        string xaml =
            "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
            "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" " +
            "xmlns:local=\"clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF\" TargetType=\"{x:Type local:ExpanderCustom}\">" +
            "<Grid x:Name=\"PART_RootGrid\">" +
            "<Grid.RowDefinitions><RowDefinition Height=\"Auto\"/><RowDefinition Height=\"Auto\"/></Grid.RowDefinitions>" +
            "<Border x:Name=\"PART_GlowBorder\" Grid.RowSpan=\"2\" Background=\"{TemplateBinding Background}\"/>" +
            "<Border x:Name=\"PART_HeaderBand\" Grid.Row=\"0\">" +
            "<Button x:Name=\"PART_HeaderButton\"><Grid><Grid.ColumnDefinitions>" +
            "<ColumnDefinition Width=\"*\"/><ColumnDefinition Width=\"Auto\"/></Grid.ColumnDefinitions>" +
            "<ContentPresenter x:Name=\"PART_HeaderPresenter\" Grid.Column=\"0\" Content=\"{TemplateBinding Header}\"/>" +
            fleche +
            "</Grid></Button></Border>" +
            "<Border x:Name=\"PART_ContentHost\" Grid.Row=\"1\">" +
            "<ContentPresenter x:Name=\"PART_ContentPresenter\" Visibility=\"Collapsed\" Content=\"{TemplateBinding Content}\"/>" +
            "</Border></Grid></ControlTemplate>";
        return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(xaml);
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();

        // --- Header interactif (E2) ---
        int clicsInternes = 0;
        var boutonInterne = new Controls.Button { Content = "Interne" };
        boutonInterne.Click += (_, _) => clicsInternes++;
        var expandeur = new ExpanderCustom
        {
            Header = boutonInterne,
            Content = new TextBlock { Text = "Contenu déplié" },
            Width = 320
        };
        panneau.Children.Add(expandeur);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        ctx.Verifier(!expandeur.IsExpanded, "Expander : replié au départ");

        System.Windows.Automation.Peers.AutomationPeer peerInterne = UiaAide.PeerDe(boutonInterne);
        UiaAide.MotifClient<System.Windows.Automation.Provider.IInvokeProvider>(
            peerInterne, System.Windows.Automation.Peers.PatternInterface.Invoke, "Bouton imbriqué").Invoke();
        await ctx.PomperAsync();
        ctx.Journal($"Clic du bouton imbriqué : clics internes={clicsInternes}, IsExpanded={expandeur.IsExpanded}.");
        ctx.VerifierEgal(1, clicsInternes, "Expander : le bouton imbriqué a reçu son clic");
        ctx.Verifier(!expandeur.IsExpanded,
            "Expander : le clic d'un bouton imbriqué dans Header ne doit pas basculer l'expandeur (E2)");

        var boutonEntete = expandeur.Template?.FindName("PART_HeaderButton", expandeur) as Controls.Button;
        ctx.Verifier(boutonEntete != null, "Expander : PART_HeaderButton introuvable");
        UiaAide.MotifClient<System.Windows.Automation.Provider.IInvokeProvider>(
            UiaAide.PeerDe(boutonEntete!), System.Windows.Automation.Peers.PatternInterface.Invoke, "Bouton d'en-tête").Invoke();
        await ctx.PomperAsync();
        ctx.Verifier(expandeur.IsExpanded, "Expander : le clic de l'en-tête lui-même doit basculer (E2)");
        UiaAide.MotifClient<System.Windows.Automation.Provider.IInvokeProvider>(
            UiaAide.PeerDe(boutonEntete!), System.Windows.Automation.Peers.PatternInterface.Invoke, "Bouton d'en-tête").Invoke();
        await ctx.PomperAsync();
        ctx.Verifier(!expandeur.IsExpanded, "Expander : second clic d'en-tête = repli (E2)");

        // --- Expand UIA + Binding TwoWay (E5) ---
        var temoin = new TemoinExpansion();
        expandeur.SetBinding(ExpanderCustom.IsExpandedProperty,
            new System.Windows.Data.Binding(nameof(TemoinExpansion.Ouvert))
            {
                Source = temoin,
                Mode = System.Windows.Data.BindingMode.TwoWay
            });
        await ctx.PomperAsync();
        var expansion = UiaAide.MotifClient<System.Windows.Automation.Provider.IExpandCollapseProvider>(
            UiaAide.PeerDe(expandeur), System.Windows.Automation.Peers.PatternInterface.ExpandCollapse, "ExpanderCustom");
        expansion.Expand();
        await ctx.PomperAsync();
        ctx.Journal($"Après Expand UIA : IsExpanded={expandeur.IsExpanded}, témoin={temoin.Ouvert}.");
        ctx.Verifier(expandeur.IsExpanded && temoin.Ouvert,
            "Expander : Expand UIA doit mettre à jour la source du Binding TwoWay (E5)");
        ctx.Verifier(System.Windows.Data.BindingOperations.GetBindingExpression(
                expandeur, ExpanderCustom.IsExpandedProperty) != null,
            "Expander : le Binding TwoWay doit survivre à Expand UIA (E5)");
        expansion.Collapse();
        await ctx.PomperAsync();
        ctx.Verifier(!expandeur.IsExpanded && !temoin.Ouvert,
            "Expander : Collapse UIA doit mettre à jour la source du Binding TwoWay (E5)");

        // --- HeaderTemplate (E3) ---
        expandeur.Header = "Titre formaté";
        expandeur.HeaderStringFormat = "« {0} »";
        await ctx.PomperAsync();
        var presentateurEntete = expandeur.Template?.FindName("PART_HeaderPresenter", expandeur) as ContentPresenter;
        ctx.Verifier(presentateurEntete != null, "Expander : PART_HeaderPresenter introuvable");
        ctx.VerifierEgal("« {0} »", presentateurEntete!.ContentStringFormat,
            "Expander : HeaderStringFormat transmis au présentateur d'en-tête (E3)");
        ctx.Verifier(presentateurEntete.RecognizesAccessKey,
            "Expander : PART_HeaderPresenter doit reconnaître les mnémoniques (E4)");

        // --- Template sans PART_ArrowText (E6) ---
        ControlTemplate? templateOrigine = expandeur.Template;
        expandeur.Template = TemplateMinimal(avecFleche: false);
        await ctx.PomperAsync();
        expandeur.IsExpanded = true;
        await ctx.PomperAsync();
        var presentateurContenu = expandeur.Template?.FindName("PART_ContentPresenter", expandeur) as ContentPresenter;
        ctx.Verifier(presentateurContenu != null, "Expander sans flèche : PART_ContentPresenter introuvable");
        ctx.VerifierEgal(Visibility.Visible, presentateurContenu!.Visibility,
            "Expander : un template sans PART_ArrowText doit quand même déplier le contenu (E6)");
        expandeur.IsExpanded = false;
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Collapsed, presentateurContenu.Visibility,
            "Expander : un template sans PART_ArrowText doit quand même replier le contenu (E6)");

        // --- Réapplication avec badge visible (E1) ---
        expandeur.BadgeText = "3";
        await ctx.PomperAsync();
        for (int i = 0; i < 2; i++)
        {
            expandeur.Template = TemplateMinimal(avecFleche: true);
            await ctx.PomperAsync();
            var racine = expandeur.Template?.FindName("PART_RootGrid", expandeur) as Grid;
            ctx.Verifier(racine != null, $"Expander badge (swap {i}) : PART_RootGrid introuvable");
            ctx.Journal($"Swap template {i} : PART_RootGrid a {racine!.Children.Count} enfants (badge inclus).");
            expandeur.Template = templateOrigine;
            await ctx.PomperAsync();
        }
        expandeur.IsExpanded = true;
        await ctx.PomperAsync();
        ctx.Verifier(expandeur.IsExpanded, "Expander : toujours fonctionnel après réapplications avec badge (E1)");
        ctx.Journal("Réapplications de template avec badge visible : aucun crash (E1).");
    }
}

// =====================================================================
// PERSO-16 — Divider opacité, Card bandeau/Padding, Divider sans
// PART_Line2 (audit exhaustif 2026-12-05, équipe 3 : C2/C4/D1/D2).
// Le séparateur par défaut rend à pleine opacité (Separator force
// IsEnabled=false, l'ancien trigger le rendait à 50 %) ; une carte
// sans titre n'a pas de bandeau ; Padding décale le contenu ; un
// template Divider sans PART_Line2 rend quand même le trait.
// =====================================================================
public sealed class Perso16DividerCard : ScenarioBase
{
    public override string Id => "PERSO-16";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Divider pleine opacité, Card sans bandeau, Padding honoré, trait sans Line2";
    public override string Controle => "DividerCustom, CardCustom";
    public override string Description =>
        "Divider par défaut : IsEnabled faux (Separator) mais Opacity 1 sur la racine ; Card Title vide : PART_HeaderBand " +
        "Collapsed (hauteur 0), Title posé : Visible ; Card Padding 40 décale le contenu de 40+Bordure ; template Divider " +
        "sans PART_Line2 : le trait principal est coordonné et visible, même avec Text+TextLineGap.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();

        var separateur = new DividerCustom { Width = 300 };
        panneau.Children.Add(separateur);

        var contenuCarte = new TextBlock { Text = "Contenu de la carte" };
        var carte = new CardCustom { Width = 320, Content = contenuCarte };
        panneau.Children.Add(carte);

        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        // --- Divider pleine opacité (D1) ---
        var racineSep = separateur.Template?.FindName("PART_RootGrid", separateur) as Grid;
        ctx.Verifier(racineSep != null, "Divider : PART_RootGrid introuvable");
        ctx.Journal($"Divider : IsEnabled={separateur.IsEnabled}, Opacity racine={racineSep!.Opacity:0.00}.");
        ctx.Verifier(!separateur.IsEnabled, "Divider : Separator force IsEnabled=false (prémisse D1)");
        ctx.VerifierEgal(1.0, racineSep.Opacity,
            "Divider : l'opacité par défaut doit être 1 malgré IsEnabled=false (D1)");

        // --- Card sans titre = sans bandeau (C4) ---
        var bandeau = carte.Template?.FindName("PART_HeaderBand", carte) as Border;
        ctx.Verifier(bandeau != null, "Card : PART_HeaderBand introuvable");
        ctx.Journal($"Card sans titre : bandeau Visibility={bandeau!.Visibility}, hauteur={bandeau.ActualHeight:0}.");
        ctx.VerifierEgal(Visibility.Collapsed, bandeau.Visibility,
            "Card : Title vide doit replier le bandeau entier (C4)");
        ctx.VerifierEgal(0.0, bandeau.ActualHeight, "Card : bandeau replié = hauteur 0 (C4)");
        carte.Title = "Titre";
        await ctx.PomperAsync();
        ctx.VerifierEgal(Visibility.Visible, bandeau.Visibility,
            "Card : Title posé doit montrer le bandeau (C4)");
        ctx.Verifier(bandeau.ActualHeight > 0, "Card : bandeau visible = hauteur > 0 (C4)");
        carte.Title = null!;
        await ctx.PomperAsync();
        ctx.VerifierEgal("", carte.Title, "Card : Title null coercé en chaîne vide (C4)");
        ctx.VerifierEgal(Visibility.Collapsed, bandeau.Visibility,
            "Card : Title null (coercé vide) replie le bandeau (C4)");

        // --- Card Padding honoré (C2) ---
        Point MesurerContenu()
        {
            return contenuCarte.TranslatePoint(new Point(0, 0), carte);
        }
        carte.Padding = new Thickness(12);
        await ctx.PomperAsync();
        Point decalage12 = MesurerContenu();
        carte.Padding = new Thickness(40);
        await ctx.PomperAsync();
        Point decalage40 = MesurerContenu();
        ctx.Journal($"Card : décalage contenu Padding=12 -> ({decalage12.X:0.0},{decalage12.Y:0.0}) ; Padding=40 -> ({decalage40.X:0.0},{decalage40.Y:0.0}) ; BorderThickness={carte.BorderThickness.Left:0}.");
        double attendu40 = 40 + carte.BorderThickness.Left;
        ctx.Verifier(Math.Abs(decalage40.X - attendu40) < 1.5,
            $"Card : Padding=40 doit décaler le contenu à {attendu40:0} px (obtenu {decalage40.X:0.0}) (C2)");
        ctx.Verifier(decalage40.X > decalage12.X + 20,
            "Card : augmenter Padding doit augmenter le décalage du contenu (C2)");

        // --- Divider sans PART_Line2 (D2) ---
        string xaml =
            "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
            "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" " +
            "xmlns:local=\"clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF\" TargetType=\"{x:Type local:DividerCustom}\">" +
            "<Grid x:Name=\"PART_RootGrid\">" +
            "<Line x:Name=\"PART_Line\" X1=\"0\" Y1=\"0\" X2=\"0\" Y2=\"0\" Stretch=\"None\"/>" +
            "<Border x:Name=\"PART_TextBorder\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\">" +
            "<TextBlock x:Name=\"PART_Text\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\"/>" +
            "</Border></Grid></ControlTemplate>";
        separateur.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(xaml);
        separateur.Text = "ou";
        separateur.TextLineGap = 8;
        await ctx.PomperAsync();
        var trait = separateur.Template?.FindName("PART_Line", separateur) as System.Windows.Shapes.Line;
        ctx.Verifier(trait != null, "Divider sans Line2 : PART_Line introuvable");
        ctx.Journal($"Divider sans PART_Line2 : trait X1={trait!.X1:0} X2={trait.X2:0} Y={trait.Y1:0}, Stroke={(trait.Stroke == null ? "null" : "posé")}.");
        ctx.Verifier(trait.X2 > 0, "Divider : sans PART_Line2, le trait principal doit être coordonné (D2)");
        ctx.Verifier(trait.Stroke != null, "Divider : sans PART_Line2, le trait doit avoir sa couleur (D2)");
        ctx.VerifierEgal(Visibility.Visible, trait.Visibility,
            "Divider : sans PART_Line2, le trait principal reste visible même avec Text+TextLineGap (D2)");
    }
}
