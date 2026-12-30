using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;
using StressTest.Models;

namespace StressTest.Models.Scenarios;

// v0.2.10 — patch suite au rapport v0.2.9 de Samuel
// (2026-12-30) : Pagination OK, page SearchBox scroll mort
// nulle part une fois la page ouverte. VIE-18 ouvrait par
// code sans focus : trou de couverture de la reouverture
// fantome a la restauration de focus. VIE-19 prouve le
// chemin reel (focus, masquage, reaffichage, molette,
// geste), VIE-20 la famille dropdown entiere.

public sealed class Vie19SearchBoxFocusMasquage : ScenarioBase
{
    public override string Id => "VIE-19";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "SearchBox (v0.2.10) : focus reel, masquage, pas de reouverture fantome, molette jamais morte";
    public override string Controle => "SearchBoxCustom, ScrollViewerCustom";
    public override string Description =>
        "Focus reel ouvre les suggestions ; conteneur Collapsed ferme et libere la capture souris ; " +
        "reaffichage + restauration de focus + Text pose en code ne rouvrent pas (suppression apres " +
        "masquage) ; la molette page defile ; fleche Bas (geste reel) rouvre ; molette sur le champ " +
        "et sur la liste laisse la liste ouverte, molette capturee curseur hors Popup+champ ferme " +
        "et relaie a la page (filet anti-piege).";

    [StructLayout(LayoutKind.Sequential)]
    private struct PointEcran { public int X; public int Y; }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointEcran point);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        (int X, int Y)? curseurInitial =
            GetCursorPos(out PointEcran initial) ? (initial.X, initial.Y) : null;
        try
        {
            var contenu = new StackPanel();
            var recherche = new SearchBoxCustom
            {
                Width = 320, Height = 42,
                HorizontalAlignment = HorizontalAlignment.Left,
                ItemsSource = new[] { "Alpha", "Alpine", "Beta" },
            };
            var espaceur = new Border { Height = 900, Background = Brushes.Transparent };
            contenu.Children.Add(recherche);
            contenu.Children.Add(espaceur);
            var page = new ScrollViewerCustom
            {
                Width = 520, Height = 320,
                Content = contenu,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            };
            ctx.Zone.Children.Add(page);
            await ctx.PomperAsync();
            page.UpdateLayout();
            await ctx.PomperAsync();
            ctx.Verifier(page.ScrollableHeight > 0,
                $"VIE-19 : page non defilable (ScrollableHeight {page.ScrollableHeight:0.0}), preparation fautive");

            // Focus reel : la liste s'ouvre par OnGotFocus.
            recherche.Focus();
            Keyboard.Focus(recherche);
            await ctx.PomperAsync();
            await ctx.AttendreAsync(50);
            ctx.Journal($"VIE-19 : focus reel ouvert={recherche.IsDropDownOpen} " +
                $"focusClavier={recherche.IsKeyboardFocusWithin} focus={recherche.IsFocused} " +
                $"capture={Mouse.Captured?.GetType().Name ?? "null"}");
            ctx.Verifier(recherche.IsDropDownOpen,
                "VIE-19 : focus reel n'a pas ouvert les suggestions (preparation fautive)");

            // Masquage page : fermeture + capture liberee.
            page.Visibility = Visibility.Collapsed;
            await ctx.PomperAsync();
            await ctx.AttendreAsync(50);
            ctx.Verifier(!recherche.IsDropDownOpen,
                "VIE-19 : liste survivante page cachee");
            ctx.Verifier(Mouse.Captured == null,
                $"VIE-19 : capture souris survivante apres masquage ({Mouse.Captured?.GetType().Name})");

            // Reaffichage + restauration de focus + Text en
            // code : aucune reouverture fantome.
            page.Visibility = Visibility.Visible;
            await ctx.PomperAsync();
            page.UpdateLayout();
            recherche.Focus();
            Keyboard.Focus(recherche);
            recherche.Text = "Al";
            await ctx.PomperAsync();
            await ctx.AttendreAsync(50);
            ctx.Journal($"VIE-19 : reaffichage ouvert={recherche.IsDropDownOpen} " +
                $"focusClavier={recherche.IsKeyboardFocusWithin} capture={Mouse.Captured?.GetType().Name ?? "null"}");
            ctx.Verifier(!recherche.IsDropDownOpen,
                "VIE-19 : reouverture fantome au reaffichage/restauration de focus");
            ctx.Verifier(Mouse.Captured == null,
                $"VIE-19 : capture fantome au reaffichage ({Mouse.Captured?.GetType().Name})");

            // Molette page : elle defile (scroll jamais mort).
            page.ScrollToVerticalOffset(0);
            await ctx.PomperAsync();
            LeverMolette(espaceur, -120);
            await ctx.PomperAsync();
            ctx.Verifier(page.VerticalOffset > 0,
                $"VIE-19 : molette page morte apres reaffichage (offset {page.VerticalOffset:0.0})");
            page.ScrollToVerticalOffset(0);
            await ctx.PomperAsync();
            page.UpdateLayout();

            // Geste reel : fleche Bas rouvre.
            var bas = new KeyEventArgs(Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(recherche), 0, Key.Down)
            {
                RoutedEvent = Keyboard.PreviewKeyDownEvent,
            };
            recherche.RaiseEvent(bas);
            await ctx.PomperAsync();
            await ctx.AttendreAsync(50);
            ctx.Verifier(recherche.IsDropDownOpen,
                "VIE-19 : fleche Bas (geste reel) n'a pas rouvert apres suppression");

            Popup? popup = ValAide.Partie<Popup>(recherche, "PART_SuggestionPopup");
            ctx.Verifier(popup?.Child is FrameworkElement,
                "VIE-19 : PART_SuggestionPopup sans enfant, preparation fautive");
            var contenuPopup = (FrameworkElement)popup!.Child!;
            // Racine visuelle du contenu = PopupRoot, la vraie
            // source capturee (Parent logique = Popup, dans
            // l'arbre du champ : CI 437).
            UIElement racineCapture =
                VisualTreeHelper.GetParent(contenuPopup) as UIElement ?? popup;
            double offsetAvant = page.VerticalOffset;

            // Molette capturee curseur sur le champ : liste
            // ouverte, page immobile (comportement actuel).
            DeplacerCurseur(recherche.PointToScreen(
                new Point(recherche.ActualWidth / 2, recherche.ActualHeight / 2)));
            await ctx.PomperAsync();
            LeverMolette(racineCapture, -120);
            await ctx.PomperAsync();
            ctx.Verifier(recherche.IsDropDownOpen && page.VerticalOffset == offsetAvant,
                $"VIE-19 : molette sur champ a ferme/defile (ouvert={recherche.IsDropDownOpen} offset {page.VerticalOffset:0.0})");

            // Molette sur la liste : liste ouverte, page immobile.
            DeplacerCurseur(contenuPopup.PointToScreen(
                new Point(contenuPopup.ActualWidth / 2, contenuPopup.ActualHeight / 2)));
            await ctx.PomperAsync();
            LeverMolette(contenuPopup, -120);
            await ctx.PomperAsync();
            ctx.Verifier(recherche.IsDropDownOpen && page.VerticalOffset == offsetAvant,
                $"VIE-19 : molette sur liste a ferme/defile la page (ouvert={recherche.IsDropDownOpen} offset {page.VerticalOffset:0.0})");

            // Filet anti-piege : molette capturee curseur hors
            // Popup + champ = fermer + relayer a la page.
            // Point a DROITE du champ/popup (CI 436 : point
            // sous le champ possiblement clampe au bord bas
            // de l'ecran, encore dans le popup — positions
            // journalisees pour trancher).
            Point cibleHors = recherche.PointToScreen(
                new Point(recherche.ActualWidth + 150, recherche.ActualHeight / 2));
            DeplacerCurseur(cibleHors);
            await ctx.PomperAsync();
            Point champEcran = recherche.PointToScreen(new Point(0, 0));
            Point popupEcran = contenuPopup.PointToScreen(new Point(0, 0));
            string curseurReel = GetCursorPos(out PointEcran reel)
                ? $"({reel.X},{reel.Y})" : "inconnu";
            ctx.Journal($"VIE-19 : filet cible=({cibleHors.X:0},{cibleHors.Y:0}) curseur={curseurReel} " +
                $"champ=({champEcran.X:0},{champEcran.Y:0},{recherche.ActualWidth:0}x{recherche.ActualHeight:0}) " +
                $"popup=({popupEcran.X:0},{popupEcran.Y:0},{contenuPopup.ActualWidth:0}x{contenuPopup.ActualHeight:0})");
            LeverMolette(racineCapture, -120);
            await ctx.PomperAsync();
            await ctx.AttendreAsync(50);
            ctx.Journal($"VIE-19 : filet molette hors popup ouvert={recherche.IsDropDownOpen} " +
                $"offset {offsetAvant:0.0} -> {page.VerticalOffset:0.0} capture={Mouse.Captured?.GetType().Name ?? "null"}");
            ctx.Verifier(!recherche.IsDropDownOpen,
                "VIE-19 : molette hors Popup+champ n'a pas ferme la liste (piege)");
            ctx.Verifier(page.VerticalOffset > offsetAvant,
                $"VIE-19 : molette hors Popup+champ n'a pas defile la page (offset {page.VerticalOffset:0.0})");
            ctx.Verifier(Mouse.Captured == null,
                $"VIE-19 : capture survivante apres filet molette ({Mouse.Captured?.GetType().Name})");
        }
        finally
        {
            if (curseurInitial is { } position)
            {
                try { SetCursorPos(position.X, position.Y); }
                catch { /* restauration au mieux */ }
            }
        }
    }

    private static void LeverMolette(UIElement cible, int delta)
    {
        var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, delta)
        {
            RoutedEvent = Mouse.PreviewMouseWheelEvent,
        };
        cible.RaiseEvent(args);
    }

    private static void DeplacerCurseur(Point ecran)
    {
        SetCursorPos((int)Math.Round(ecran.X), (int)Math.Round(ecran.Y));
        Mouse.PrimaryDevice.Synchronize();
    }
}

public sealed class Vie20FamilleDropdownMasquage : ScenarioBase
{
    public override string Id => "VIE-20";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Famille dropdown (v0.2.10) : masquage ferme, capture liberee, reaffichage sans reouverture";
    public override string Controle =>
        "SearchBoxCustom, AutoCompleteBoxCustom, ComboBoxCustom, DatePickerCustom, TimePickerCustom, ColorPickerCustom";
    public override string Description =>
        "Chaque dropdown de la famille (Search/AutoComplete StaysOpen=False a reouverture automatique, " +
        "Combo/Date/Time/Color StaysOpen=True capture SubTree) ouvert puis conteneur Collapsed : " +
        "IsDropDownOpen retombe, Mouse.Captured est null, reaffichage sans reouverture ; " +
        "IsDropDownOpen=true explicite rouvre SearchBox/AutoComplete apres suppression.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string[] items = { "Alpha", "Alpine", "Beta" };
        var recherche = new SearchBoxCustom { Width = 320, Height = 42, ItemsSource = items };
        var auto = new AutoCompleteBoxCustom { Width = 320, Height = 42, ItemsSource = items };
        var combo = new ComboBoxCustom { Width = 320, Height = 42, ItemsSource = items, SelectedIndex = 0 };
        var date = new DatePickerCustom { Width = 320, Height = 42 };
        var heure = new TimePickerCustom { Width = 320, Height = 42 };
        var couleur = new ColorPickerCustom { Width = 320, Height = 42 };
        var page = new StackPanel();
        page.Children.Add(recherche);
        page.Children.Add(auto);
        page.Children.Add(combo);
        page.Children.Add(date);
        page.Children.Add(heure);
        page.Children.Add(couleur);
        ctx.Zone.Children.Add(page);
        await ctx.PomperAsync();
        page.UpdateLayout();
        await ctx.PomperAsync();

        var famille = new (string Nom, Func<bool> EstOuvert, Action<bool> Poser)[]
        {
            ("SearchBoxCustom", () => recherche.IsDropDownOpen, v => recherche.IsDropDownOpen = v),
            ("AutoCompleteBoxCustom", () => auto.IsDropDownOpen, v => auto.IsDropDownOpen = v),
            ("ComboBoxCustom", () => combo.IsDropDownOpen, v => combo.IsDropDownOpen = v),
            ("DatePickerCustom", () => date.IsDropDownOpen, v => date.IsDropDownOpen = v),
            ("TimePickerCustom", () => heure.IsDropDownOpen, v => heure.IsDropDownOpen = v),
            ("ColorPickerCustom", () => couleur.IsDropDownOpen, v => couleur.IsDropDownOpen = v),
        };

        foreach ((string nom, Func<bool> estOuvert, Action<bool> poser) in famille)
        {
            page.Visibility = Visibility.Visible;
            await ctx.PomperAsync();
            page.UpdateLayout();
            poser(true);
            await ctx.PomperAsync();
            await ctx.AttendreAsync(50);
            ctx.Verifier(estOuvert(),
                $"VIE-20 : {nom} ouverture explicite refusee (preparation fautive)");
            ctx.Journal($"VIE-20 : {nom} ouvert capture={Mouse.Captured?.GetType().Name ?? "null"}");

            page.Visibility = Visibility.Collapsed;
            await ctx.PomperAsync();
            await ctx.AttendreAsync(50);
            ctx.Verifier(!estOuvert(),
                $"VIE-20 : {nom} liste survivante page cachee");
            ctx.Verifier(Mouse.Captured == null,
                $"VIE-20 : {nom} capture survivante apres masquage ({Mouse.Captured?.GetType().Name})");

            page.Visibility = Visibility.Visible;
            await ctx.PomperAsync();
            page.UpdateLayout();
            await ctx.AttendreAsync(50);
            ctx.Verifier(!estOuvert(),
                $"VIE-20 : {nom} reouverture au reaffichage sans geste");
            ctx.Verifier(Mouse.Captured == null,
                $"VIE-20 : {nom} capture fantome au reaffichage ({Mouse.Captured?.GetType().Name})");
        }

        // Ouverture explicite du consommateur apres
        // suppression (Search/AutoComplete) : elle gagne.
        recherche.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Verifier(recherche.IsDropDownOpen,
            "VIE-20 : SearchBox IsDropDownOpen=true explicite bloque par la suppression");
        recherche.IsDropDownOpen = false;
        auto.IsDropDownOpen = true;
        await ctx.PomperAsync();
        ctx.Verifier(auto.IsDropDownOpen,
            "VIE-20 : AutoComplete IsDropDownOpen=true explicite bloque par la suppression");
        auto.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Journal("VIE-20 : famille dropdown fermee au masquage, capture liberee, reaffichage sans reouverture");
    }
}
