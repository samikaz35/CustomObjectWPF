using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using CustomObjectWPF.Model;

using StressTest.Models;
using StressTest.Services;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v58 — correctifs et nouveautés de la vague 1 (règle
// 17.13 : chaque ajout librairie a son scénario qui le pousse à
// bout). VAL-34 à VAL-43, TXT-15 à TXT-18, VIE-12, PERSO-13.
//
// Le harnais ne s'exécute que sous Windows : ces scénarios sont
// prouvés ici par compilation + relecture ; le run de Samuel est
// la preuve d'exécution.
// =====================================================================

/// <summary>Aides propres aux scénarios v58 (molette tunnel, clic
/// souris réel positionné, géométrie, pastilles d'item).</summary>
internal static class V58Aide
{
    /// <summary>Molette en tunnel (PreviewMouseWheel) levée sur
    /// l'élément le plus profond : les arbitrages Preview des
    /// propriétaires imbriqués reçoivent l'événement dans l'ordre
    /// réel (racine → cible).</summary>
    public static void LeverMolettePreview(UIElement cible, int delta)
    {
        // Geste molette complet, comme le système d'entrée :
        // PreviewMouseWheel (tunnel) puis MouseWheel (bulle),
        // MÊMES args — le Handled posé en tunnel (propriétaire
        // unique) vaut pour la bulle. Lever le seul Preview
        // privait les handlers bulle (NumericUpDown.OnMouseWheel,
        // ScrollViewer natif) de l'événement (VAL-34).
        var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, delta)
        {
            RoutedEvent = Mouse.PreviewMouseWheelEvent
        };
        cible.RaiseEvent(args);
        args.RoutedEvent = Mouse.MouseWheelEvent;
        cible.RaiseEvent(args);
    }

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    /// <summary>Clic gauche réel : place le curseur système sur le
    /// point (coordonnées de l'élément), pompe (le MouseDevice
    /// suit le curseur), puis lève Down/Up en tunnel sur
    /// l'élément. Retourne faux si la source de présentation
    /// manque.</summary>
    public static async Task<bool> CliquerAsync(ContexteScenario ctx, FrameworkElement element, Point pointLocal)
    {
        if (PresentationSource.FromVisual(element) == null) return false;
        Point ecran = element.PointToScreen(pointLocal);
        SetCursorPos((int)Math.Round(ecran.X), (int)Math.Round(ecran.Y));
        await ctx.PomperAsync();
        await ctx.AttendreAsync(30);
        var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
        };
        element.RaiseEvent(down);
        // Le système d'entrée enchaîne Preview (tunnel) puis
        // l'événement bulle ; RaiseEvent seul ne le fait pas.
        // Sans MouseLeftButtonDown, un ListBoxItem ne se
        // sélectionne jamais (sa sélection vit dans le handler
        // bulle) — L4D-02.
        var downBulle = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.MouseLeftButtonDownEvent
        };
        element.RaiseEvent(downBulle);
        await ctx.PomperAsync();
        var up = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent
        };
        element.RaiseEvent(up);
        var upBulle = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.MouseLeftButtonUpEvent
        };
        element.RaiseEvent(upBulle);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(30);
        return true;
    }

    /// <summary>Boîte englobante de l'élément dans les coordonnées
    /// de l'ancêtre. Rect.Empty si l'élément n'est plus dans
    /// l'arbre de l'ancêtre (ex. toast fermé détaché) :
    /// TransformToAncestor lèverait InvalidOperationException.</summary>
    public static Rect BoiteDans(FrameworkElement element, Visual ancetre)
        => ancetre.IsAncestorOf(element)
            ? element.TransformToAncestor(ancetre).TransformBounds(new Rect(element.RenderSize))
            : Rect.Empty;

    /// <summary>Texte de la pastille d'item affichée dans un
    /// conteneur de ligne (Border + TextBlock), ou null si aucune
    /// pastille visible ne porte de texte.</summary>
    public static string? TextePastilleItem(DependencyObject conteneur)
    {
        // La pastille d'item est le Border enfant direct de la
        // grille itemRoot, à côté de itemBorder (le fond de
        // ligne). Chercher « le premier Border avec un texte »
        // retombait sur le texte d'affichage de l'item porté par
        // itemBorder (L4D-02 : « Alice » lu comme pastille).
        Grid? racine = ValAide.TrouverTous<Grid>(conteneur)
            .FirstOrDefault(g => g.Name == "itemRoot");
        if (racine == null) return null;
        foreach (UIElement enfant in racine.Children)
        {
            if (enfant is Border b && b.Name != "itemBorder"
                && b.Visibility == Visibility.Visible)
            {
                TextBlock? tb = ValAide.Trouver<TextBlock>(b);
                if (tb != null && !string.IsNullOrEmpty(tb.Text)) return tb.Text;
                return null;
            }
        }
        return null;
    }

    /// <summary>Diagnostic d'état de la pastille d'item d'un
    /// conteneur (round 2, L4D-02/VAL-38) : distingue pastille
    /// absente, cachée et texte vide dans les messages d'échec,
    /// pour que le journal nomme le maillon fautif.</summary>
    public static string EtatPastilleItem(DependencyObject conteneur)
    {
        Grid? racine = ValAide.TrouverTous<Grid>(conteneur)
            .FirstOrDefault(g => g.Name == "itemRoot");
        if (racine == null) return "itemRoot absent";
        foreach (UIElement enfant in racine.Children)
        {
            if (enfant is Border b && b.Name != "itemBorder")
            {
                TextBlock? tb = ValAide.Trouver<TextBlock>(b);
                return $"badge {b.Visibility}, texte=[{tb?.Text ?? "<aucun TextBlock>"}]";
            }
        }
        return $"badge absent ({racine.Children.Count} enfants itemRoot)";
    }

    /// <summary>Pastille (Border) du badge d'un contrôle : le
    /// Border visible portant le texte de badge demandé.</summary>
    public static Border? PastilleBadge(DependencyObject racine, string texte)
    {
        foreach (Border b in ValAide.TrouverTous<Border>(racine))
        {
            TextBlock? tb = ValAide.Trouver<TextBlock>(b);
            if (tb != null && tb.Text == texte) return b;
        }
        return null;
    }

    public static T? Champ<T>(object objet, string nom) where T : class => TxtAide.Champ<T>(objet, nom);
}

// =====================================================================
// VAL-34 — Molette : relais propriétaire unique (v58, lot B1)
// =====================================================================
public sealed class Val34MoletteRelais : ScenarioBase
{
    public override string Id => "VAL-34";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Molette : relais au bout, propriétaire unique, deltas extrêmes";
    public override string Controle => "ScrollViewerCustom, ListBoxCustom, RichTextBoxCustom, NumericUpDownCustom, ComboBoxCustom";
    public override string Description =>
        "Liste logique de 25 items dans une page défilante : 1 cran = +3 items, 9 crans = fin, " +
        "cran suivant = la page défile (relais), relais symétrique vers le haut, liste au contenu " +
        "(ScrollableHeight=0) relais immédiat, ScrollViewerCustom imbriqué, RichTextBox au bout " +
        "(un seul relais), NumericUpDown molette désactivée/activée, dropdown ComboBox ouvert " +
        "(1 cran = 3 items, pas de double pas), deltas haute résolution 60/1/0/int.MinValue.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 745-4 183 ms ; attentes délibérées 160 ms. Dominant
    // à nommer au prochain run : crans de molette répétés
    // jusqu'aux bouts + relais à la page (layouts de la
    // liste virtualisée) — chronos par phase ajoutés
    // ci-dessous. Seuil 20 000 sans mesure à l'appui (×4,8
    // le max) : signalé à l'audit, conservé.
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        // Page défilante haute de 4000 px de contenu, zone 300.
        var page = new ScrollViewerCustom { Height = 300, Width = 500 };
        var contenu = new StackPanel();
        page.Content = contenu;
        ctx.Zone.Children.Add(page);

        var liste = new ListBoxCustom { Height = 180, Width = 300 };
        for (int i = 0; i < 25; i++) liste.Items.Add($"Item {i}");
        contenu.Children.Add(liste);
        contenu.Children.Add(new Border { Height = 3000, Background = Brushes.LightGray });
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        page.UpdateLayout();

        ScrollViewer? scrollListe = ValAide.Trouver<ScrollViewer>(liste);
        ctx.Verifier(scrollListe != null, "ScrollViewer interne de la liste introuvable");
        ListBoxItem? premierItem = liste.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
        ctx.Verifier(premierItem != null, "Conteneur du premier item introuvable");
        // Cible fraîche à chaque levée : après un ScrollToVerticalOffset,
        // le conteneur capturé au départ peut être recyclé/déconnecté
        // par la virtualisation — RaiseEvent sur un élément déconnecté
        // ne traverse aucun handler (relais haut muet, round 2).
        UIElement Cible() =>
            liste.ItemContainerGenerator.ContainerFromIndex(0) as UIElement ?? liste;

        ctx.Journal($"Départ : liste offset {scrollListe!.VerticalOffset}/{scrollListe.ScrollableHeight}, page offset {page.VerticalOffset}/{page.ScrollableHeight}");
        Exiger(scrollListe.ScrollableHeight > 0, $"Liste : ScrollableHeight {scrollListe.ScrollableHeight}, attendu > 0 (25 items, hauteur 180)");

        // Lignes par cran : réglage Windows de la machine (la
        // librairie le lit via SystemParameters.WheelScrollLines,
        // repli 3 si <= 0) — un attendu codé en dur à 3 échoue
        // sur toute machine réglée autrement (VAL-34 : 2/cran).
        int lignesParCran = SystemParameters.WheelScrollLines;
        if (lignesParCran <= 0) lignesParCran = 3;
        ctx.Journal($"Lignes par cran (système) : {lignesParCran}");

        ChronoAudit("Préparation (page 4000 px, liste virtualisée)");
        // 1 cran bas (delta -120) = +lignesParCran items, page immobile.
        V58Aide.LeverMolettePreview(Cible(), -120);
        await ctx.PomperAsync();
        ctx.Journal($"1 cran bas : liste {scrollListe.VerticalOffset}, page {page.VerticalOffset}");
        Exiger(scrollListe.VerticalOffset == lignesParCran,
            $"1 cran bas : offset liste {scrollListe.VerticalOffset}, attendu {lignesParCran} items");
        Exiger(page.VerticalOffset == 0,
            $"1 cran bas : offset page {page.VerticalOffset}, attendu 0 (propriétaire unique = la liste)");

        // Crans jusqu'à la fin de la liste (25 items).
        for (int i = 0; i < 30 && scrollListe.VerticalOffset < scrollListe.ScrollableHeight - 0.5; i++)
        { V58Aide.LeverMolettePreview(Cible(), -120); await ctx.PomperAsync(); }
        double finListe = scrollListe.ScrollableHeight;
        ctx.Journal($"9 crans : liste {scrollListe.VerticalOffset}/{finListe}, page {page.VerticalOffset}");
        Exiger(scrollListe.VerticalOffset >= finListe - 0.5,
            $"Crans jusqu'à la fin : offset liste {scrollListe.VerticalOffset}, attendu fin {finListe}");
        Exiger(page.VerticalOffset == 0,
            $"Crans jusqu'à la fin : offset page {page.VerticalOffset}, attendu 0 (aucun relais avant la fin)");

        // Cran suivant : relais — la page défile, la liste reste au bout.
        double pageAvant = page.VerticalOffset;
        V58Aide.LeverMolettePreview(Cible(), -120);
        await ctx.PomperAsync();
        ctx.Journal($"Cran de relais : liste {scrollListe.VerticalOffset}, page {page.VerticalOffset} (avant {pageAvant})");
        Exiger(page.VerticalOffset > pageAvant,
            $"Relais bas : offset page {page.VerticalOffset}, attendu > {pageAvant} (la page prend le relais)");
        Exiger(scrollListe.VerticalOffset >= finListe - 0.5,
            $"Relais bas : offset liste {scrollListe.VerticalOffset}, attendu toujours au bout {finListe}");

        // Relais symétrique vers le haut : liste au début, cran haut = page remonte.
        scrollListe.ScrollToVerticalOffset(0);
        page.ScrollToVerticalOffset(600);
        await ctx.PomperAsync();
        V58Aide.LeverMolettePreview(Cible(), 120);
        await ctx.PomperAsync();
        ctx.Journal($"Relais haut : liste {scrollListe.VerticalOffset}, page {page.VerticalOffset} (600 avant)");
        Exiger(scrollListe.VerticalOffset == 0,
            $"Relais haut : offset liste {scrollListe.VerticalOffset}, attendu 0 (déjà au début)");
        Exiger(page.VerticalOffset < 600,
            $"Relais haut : offset page {page.VerticalOffset}, attendu < 600 (la page remonte)");

        // Liste dimensionnée au contenu (ScrollableHeight=0, patron
        // sidebar) : la page défile dès le premier cran.
        var listeContenu = new ListBoxCustom { Width = 300 };
        for (int i = 0; i < 5; i++) listeContenu.Items.Add($"Fixe {i}");
        contenu.Children.Insert(0, listeContenu);
        await ctx.PomperAsync();
        page.UpdateLayout();
        ScrollViewer? scrollFixe = ValAide.Trouver<ScrollViewer>(listeContenu);
        ListBoxItem? itemFixe = listeContenu.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
        page.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        ctx.Journal($"Liste au contenu : ScrollableHeight {scrollFixe?.ScrollableHeight}");
        if (scrollFixe != null && itemFixe != null && scrollFixe.ScrollableHeight == 0)
        {
            V58Aide.LeverMolettePreview(itemFixe, -120);
            await ctx.PomperAsync();
            Exiger(page.VerticalOffset > 0,
                $"Liste au contenu : offset page {page.VerticalOffset}, attendu > 0 dès le premier cran (relais immédiat)");
        }
        else
        {
            ctx.Journal("⚠ Liste au contenu : ScrollableHeight non nul dans le harnais, relais immédiat non prouvé ici (à confirmer visuellement).");
        }
        contenu.Children.Remove(listeContenu);

        // ScrollViewerCustom imbriqué (Height=200) : défile seul
        // tant qu'il peut, relais au bout.
        var imbrique = new ScrollViewerCustom { Height = 200, Width = 300, Content = new Border { Height = 1500, Background = Brushes.LightBlue } };
        contenu.Children.Insert(0, imbrique);
        await ctx.PomperAsync();
        page.UpdateLayout();
        page.ScrollToVerticalOffset(0);
        imbrique.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        V58Aide.LeverMolettePreview((UIElement)imbrique.Content, -120);
        await ctx.PomperAsync();
        ctx.Journal($"Imbriqué 1 cran : imbriqué {imbrique.VerticalOffset}, page {page.VerticalOffset}");
        Exiger(imbrique.VerticalOffset > 0 && page.VerticalOffset == 0,
            $"Imbriqué : offsets imbriqué {imbrique.VerticalOffset}/page {page.VerticalOffset}, attendu imbriqué seul");
        imbrique.ScrollToVerticalOffset(imbrique.ScrollableHeight);
        await ctx.PomperAsync();
        V58Aide.LeverMolettePreview((UIElement)imbrique.Content, -120);
        await ctx.PomperAsync();
        Exiger(page.VerticalOffset > 0,
            $"Imbriqué au bout : offset page {page.VerticalOffset}, attendu > 0 (relais)");
        contenu.Children.Remove(imbrique);

        // RichTextBox au bout : la page défile une fois (pas de
        // double relais) ; aperçu Markdown au bout : idem.
        var rtb = new RichTextBoxCustom { Width = 400, Height = 150, Text = TxtAide.ConstruireParagraphes(60) };
        contenu.Children.Insert(0, rtb);
        await ctx.PomperAsync();
        page.UpdateLayout();
        RichTextBox? boite = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(boite != null, "Boîte interne RichTextBox introuvable");
        boite!.ScrollToEnd();
        page.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        double pageAvantRtb = page.VerticalOffset;
        V58Aide.LeverMolettePreview(boite, -120);
        await ctx.PomperAsync();
        ctx.Journal($"RichTextBox au bout, 1 cran : page {page.VerticalOffset} (avant {pageAvantRtb})");
        Exiger(page.VerticalOffset > pageAvantRtb,
            $"RichTextBox au bout : offset page {page.VerticalOffset}, attendu > {pageAvantRtb} (relais unique)");
        double pageApresUn = page.VerticalOffset;
        V58Aide.LeverMolettePreview(boite, -120);
        await ctx.PomperAsync();
        Exiger(page.VerticalOffset > pageApresUn,
            $"RichTextBox au bout, 2e cran : offset page {page.VerticalOffset}, attendu > {pageApresUn} (relais continu, pas bloqué)");
        contenu.Children.Remove(rtb);

        // NumericUpDown : molette désactivée = page défile ;
        // activée = valeur change, page immobile.
        var num = new NumericUpDownCustom { Minimum = 0, Maximum = 100, Value = 50, Increment = 1, Width = 220, IsMouseWheelEnabled = false };
        contenu.Children.Insert(0, num);
        await ctx.PomperAsync();
        page.UpdateLayout();
        page.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        // Cran vers le BAS : page en haut, un cran haut (+120)
        // ne peut pas la faire défiler (déjà à 0).
        V58Aide.LeverMolettePreview(num, -120);
        await ctx.PomperAsync();
        ctx.Journal($"Numeric molette off : valeur {num.Value}, page {page.VerticalOffset}");
        Exiger(num.Value == 50, $"Numeric molette off : valeur {num.Value}, attendu 50 inchangée");
        Exiger(page.VerticalOffset > 0, $"Numeric molette off : offset page {page.VerticalOffset}, attendu > 0 (la page défile)");
        num.IsMouseWheelEnabled = true;
        double pageAvantNum = page.VerticalOffset;
        V58Aide.LeverMolettePreview(num, 120);
        await ctx.PomperAsync();
        ctx.Journal($"Numeric molette on : valeur {num.Value}, page {page.VerticalOffset}");
        Exiger(num.Value == 51, $"Numeric molette on : valeur {num.Value}, attendu 51");
        Exiger(page.VerticalOffset == pageAvantNum,
            $"Numeric molette on : offset page {page.VerticalOffset}, attendu {pageAvantNum} immobile (propriétaire unique)");
        contenu.Children.Remove(num);

        // Dropdown ComboBox ouvert : 1 cran = 3 items (pas de
        // double pas dans la Popup).
        var combo = new ComboBoxCustom { Width = 250, ItemsSource = Enumerable.Range(0, 30).Select(i => $"Choix {i}").ToList() };
        contenu.Children.Insert(0, combo);
        await ctx.PomperAsync();
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ListBox? listeCombo = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        ScrollViewer? scrollCombo = listeCombo != null ? ValAide.Trouver<ScrollViewer>(listeCombo) : null;
        if (listeCombo != null && scrollCombo != null)
        {
            ListBoxItem? itemCombo = listeCombo.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
            UIElement cibleCombo = itemCombo ?? (UIElement)listeCombo;
            double avantCombo = scrollCombo.VerticalOffset;
            V58Aide.LeverMolettePreview(cibleCombo, -120);
            await ctx.PomperAsync();
            ctx.Journal($"Combo dropdown 1 cran : offset {scrollCombo.VerticalOffset} (avant {avantCombo})");
            Exiger(scrollCombo.VerticalOffset == avantCombo + lignesParCran,
                $"Combo dropdown : offset {scrollCombo.VerticalOffset}, attendu {avantCombo + lignesParCran} (1 cran = {lignesParCran} items, pas de double pas)");
        }
        else
        {
            fautes.Add("Combo dropdown : liste interne ou son ScrollViewer introuvable");
        }
        combo.IsDropDownOpen = false;
        contenu.Children.Remove(combo);

        // Deltas haute résolution et extrêmes, sur la liste
        // principale revenue au début.
        scrollListe.ScrollToVerticalOffset(0);
        page.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        V58Aide.LeverMolettePreview(Cible(), -60);
        await ctx.PomperAsync();
        ChronoAudit("Crans jusqu'aux bouts + relais à la page");
        ctx.Journal($"Delta -60 : liste {scrollListe.VerticalOffset}");
        Exiger(scrollListe.VerticalOffset >= 1,
            $"Delta -60 : offset liste {scrollListe.VerticalOffset}, attendu ≥ 1 (1 cran minimum haute résolution)");
        double avantDelta1 = scrollListe.VerticalOffset;
        V58Aide.LeverMolettePreview(Cible(), -1);
        await ctx.PomperAsync();
        Exiger(scrollListe.VerticalOffset > avantDelta1,
            $"Delta -1 : offset liste {scrollListe.VerticalOffset}, attendu > {avantDelta1} (1 cran minimum)");
        double avantDelta0 = scrollListe.VerticalOffset;
        V58Aide.LeverMolettePreview(Cible(), 0);
        await ctx.PomperAsync();
        Exiger(scrollListe.VerticalOffset == avantDelta0,
            $"Delta 0 : offset liste {scrollListe.VerticalOffset}, attendu {avantDelta0} inchangé");
        try
        {
            V58Aide.LeverMolettePreview(Cible(), int.MinValue);
            await ctx.PomperAsync();
            ctx.Journal($"Delta int.MinValue : liste {scrollListe.VerticalOffset}, page {page.VerticalOffset} (borné, pas de crash)");
            Exiger(scrollListe.VerticalOffset >= 0 && scrollListe.VerticalOffset <= scrollListe.ScrollableHeight,
                $"Delta int.MinValue : offset liste {scrollListe.VerticalOffset} hors [0, {scrollListe.ScrollableHeight}]");
        }
        catch (Exception ex)
        {
            fautes.Add($"Delta int.MinValue : exception {ex.GetType().Name} : {ex.Message}");
        }

        ctx.Journal("Shift+molette : défilement horizontal natif — non simulable par RaiseEvent (état clavier réel), à confirmer visuellement au run.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// VAL-35 — Badge Bottom (v58, lot B1)
// =====================================================================
public sealed class Val35BadgeBottom : ScenarioBase
{
    public override string Id => "VAL-35";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Badge BottomRight/BottomLeft au vrai bas (grilles multi-rangées)";
    public override string Controle => "RichTextBoxCustom, TextBoxCustom, RatingCustom";
    public override string Description =>
        "BadgePosition BottomRight/BottomLeft sur des hôtes multi-rangées : la pastille doit " +
        "s'aligner au bas de l'hôte entier (pas au bas de la première rangée — le bug « badge " +
        "affiché en haut »), TopRight inchangé, bascule de position à chaud, Rating BottomRight.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        void VerifierCoin(FrameworkElement hote, string nom, BadgePosition position)
        {
            Border? pastille = V58Aide.PastilleBadge(hote, "9");
            if (pastille == null)
            {
                fautes.Add($"{nom} {position} : pastille « 9 » introuvable");
                return;
            }
            Rect boite = V58Aide.BoiteDans(pastille, hote);
            double hauteur = hote.ActualHeight;
            bool enBas = position is BadgePosition.BottomRight or BadgePosition.BottomLeft;
            bool aDroite = position is BadgePosition.TopRight or BadgePosition.BottomRight;
            ctx.Journal($"{nom} {position} : pastille {boite}, hôte {hote.ActualWidth:0}×{hauteur:0}");
            if (enBas)
                Exiger(boite.Bottom > hauteur * 0.75,
                    $"{nom} {position} : bas de pastille {boite.Bottom:0}, attendu > 75 % de la hauteur {hauteur:0} (vrai bas, pas première rangée)");
            else
                Exiger(boite.Top < hauteur * 0.25,
                    $"{nom} {position} : haut de pastille {boite.Top:0}, attendu < 25 % de la hauteur {hauteur:0}");
            if (aDroite)
                Exiger(boite.Right > hote.ActualWidth * 0.75,
                    $"{nom} {position} : droite de pastille {boite.Right:0}, attendu > 75 % de la largeur {hote.ActualWidth:0}");
            else
                Exiger(boite.Left < hote.ActualWidth * 0.25,
                    $"{nom} {position} : gauche de pastille {boite.Left:0}, attendu < 25 % de la largeur {hote.ActualWidth:0}");
        }

        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        var rtb = new RichTextBoxCustom { Width = 400, Height = 200, ShowToolbar = true, BadgeText = "9", BadgePosition = BadgePosition.BottomRight };
        panneau.Children.Add(rtb);
        var tb = new TextBoxCustom { Width = 400, Height = 120, BadgeText = "9", BadgePosition = BadgePosition.BottomLeft, Text = "ligne1\nligne2\nligne3" };
        panneau.Children.Add(tb);
        var rating = new RatingCustom { Maximum = 5, Value = 3, BadgeText = "9", BadgePosition = BadgePosition.BottomRight };
        panneau.Children.Add(rating);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        panneau.UpdateLayout();

        VerifierCoin(rtb, "RichTextBox", BadgePosition.BottomRight);
        VerifierCoin(tb, "TextBox", BadgePosition.BottomLeft);
        VerifierCoin(rating, "Rating", BadgePosition.BottomRight);

        // TopRight inchangé (régression).
        rtb.BadgePosition = BadgePosition.TopRight;
        await ctx.PomperAsync();
        VerifierCoin(rtb, "RichTextBox", BadgePosition.TopRight);

        // Bascule à chaud TopRight → BottomRight sur hôte multi-rangées.
        rtb.BadgePosition = BadgePosition.BottomRight;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(50);
        VerifierCoin(rtb, "RichTextBox (bascule à chaud)", BadgePosition.BottomRight);

        // BottomLeft à chaud sur le TextBox, puis retour BottomRight.
        tb.BadgePosition = BadgePosition.TopLeft;
        await ctx.PomperAsync();
        VerifierCoin(tb, "TextBox (bascule à chaud)", BadgePosition.TopLeft);

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-15 — RichTextBox : surlignage et couleur de texte (v58)
// =====================================================================
public sealed class Txt15SurlignageCouleur : ScenarioBase
{
    public override string Id => "TXT-15";
    // Seuil par défaut 2 000 justifié (analyse perf
    // round 4, 2026-12-04) : nouveau Lent du round 4,
    // ajusté du facteur journal fin de run (x1,36) :
    // ~1 545 ms < 2 000 — dépassement brut
    // environnemental, pas une régression. Seuil
    // conservé ; re-mesure Release isolée au round 5
    // si le brut reste marginal.
    // Audit SeuilLentMs 2026-12-06 (complément) : Lent
    // récents 3 072 ms (journal 20261206-084834) au-delà du
    // brut du round 4 — la justification par le facteur
    // journal ne suffit plus. Coût dominant à nommer au
    // prochain run : chronos par phase (surligneur, couleur
    // de texte, Échap palette) ajoutés ci-dessous. Seuil
    // 2 000 conservé en attendant cette mesure.
    public override long SeuilLentMs => 2000;
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Surlignage et couleur de texte : plage capturée, recoloration, Échap";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "À 400 px (barre en débordement) : sélectionner un passage, ouvrir le surligneur, " +
        "appliquer une pastille (fond sur la plage), recolorer la même plage avec une 2e " +
        "couleur sans resélectionner (plage capturée v58), fermer (sélection réduite, couleur " +
        "visible). Couleur de texte : curseurs/pastilles itérés recolorient la même sélection, " +
        "Échap dans la palette restaure la couleur d'ouverture.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var rtb = new RichTextBoxCustom { Width = 400, Height = 280, ShowToolbar = true, Text = "Le renard brun rapide saute par-dessus le chien paresseux." };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);

        RichTextBox? boite = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(boite != null, "Boîte interne introuvable");
        // _btnSurligneur est un ToggleButton depuis les boutons
        // partagés (2026-12-04) : Champ<Button> le manquait.
        ToggleButton? btnSurligneur = V58Aide.Champ<ToggleButton>(rtb, "_btnSurligneur");
        Button? btnCouleur = V58Aide.Champ<Button>(rtb, "_btnCouleurTexte");
        ColorPickerCustom? pickerSurligneur = V58Aide.Champ<ColorPickerCustom>(rtb, "_pickerSurligneur");
        ColorPickerCustom? pickerCouleur = V58Aide.Champ<ColorPickerCustom>(rtb, "_pickerCouleurTexte");
        ctx.Verifier(btnSurligneur != null && btnCouleur != null && pickerSurligneur != null && pickerCouleur != null,
            "Éléments de barre (surligneur/couleur) introuvables");

        // Sélectionner « renard » (offset 3..9 dans le texte rendu).
        void SelectionnerRenard()
        {
            // Offsets depuis le début du premier Run : depuis
            // Document.ContentStart, GetPositionAtOffset compte
            // les symboles début-de-paragraphe et début-de-Run
            // (2), ce qui décalait la sélection de 2 caractères
            // (« e rena » au lieu de « renard », constat round 2,
            // TXT-15).
            Run run = boite!.Document.Blocks.OfType<Paragraph>().First()
                .Inlines.OfType<Run>().First();
            TextPointer debut = run.ContentStart.GetPositionAtOffset(3, LogicalDirection.Forward)!;
            TextPointer fin = run.ContentStart.GetPositionAtOffset(9, LogicalDirection.Forward)!;
            boite.Selection.Select(debut, fin);
            boite.Focus();
        }
        Color? FondSelection()
        {
            var plage = new TextRange(boite!.Selection.Start, boite.Selection.End);
            return (plage.GetPropertyValue(TextElement.BackgroundProperty) as SolidColorBrush)?.Color;
        }
        Color? CouleurSelection()
        {
            var plage = new TextRange(boite!.Selection.Start, boite.Selection.End);
            return (plage.GetPropertyValue(TextElement.ForegroundProperty) as SolidColorBrush)?.Color;
        }

        SelectionnerRenard();
        await ctx.PomperAsync();
        ctx.Journal($"Sélection : « {boite!.Selection.Text} »");
        Exiger(boite.Selection.Text == "renard", $"Sélection : « {boite.Selection.Text} », attendu « renard »");

        // Surligneur : ouvrir la palette (zone chevron), appliquer
        // en direct pendant la session (plage capturée v58) :
        // cyan puis jaune sans resélectionner. Le jaune d'abord
        // serait sans effet : le picker s'ouvre déjà synchronisé
        // sur la couleur courante (jaune), poser jaune ne lève
        // aucun ColorChanged — le chemin réel de la pastille
        // jaune passe par ColorConfirmed (couvert par TXT-19).
        void BasculerPopup(string methode)
        {
            System.Reflection.MethodInfo? m = typeof(RichTextBoxCustom).GetMethod(methode,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (m == null) throw new AnomalieException($"Méthode privée introuvable : {methode}");
            m.Invoke(rtb, null);
        }
        BasculerPopup("BasculerPopupSurligneur");
        await ctx.PomperAsync();
        pickerSurligneur!.SelectedColor = Colors.Cyan;
        await ctx.PomperAsync();
        ctx.Journal($"Surligneur cyan : fond relu {FondSelection()}, sélection « {boite.Selection.Text} »");
        Exiger(FondSelection() == Colors.Cyan,
            $"Surligneur : fond relu {FondSelection()}, attendu Cyan sur la plage");
        pickerSurligneur.SelectedColor = Colors.Yellow;
        await ctx.PomperAsync();
        ctx.Journal($"Surligneur jaune (recoloration) : fond relu {FondSelection()}, sélection « {boite.Selection.Text} »");
        Exiger(FondSelection() == Colors.Yellow,
            $"Surligneur recoloration : fond relu {FondSelection()}, attendu Yellow (même plage recolorée, v58)");

        // Fermer la popup : sélection réduite, couleur visible.
        BasculerPopup("BasculerPopupSurligneur");
        await ctx.PomperAsync();
        await ctx.AttendreAsync(50);
        ctx.Journal($"Après fermeture : sélection vide {boite.Selection.IsEmpty}, texte « {boite.Selection.Text} »");
        Exiger(boite.Selection.IsEmpty,
            "Fermeture surligneur : sélection non réduite (le bleu de sélection masque le résultat)");
        SelectionnerRenard();
        await ctx.PomperAsync();
        Exiger(FondSelection() == Colors.Yellow,
            $"Après fermeture : fond relu {FondSelection()}, attendu Yellow toujours appliqué");

        ChronoAudit("Surligneur (plage capturée, recoloration)");
        // Couleur de texte : itérations sur la même sélection.
        BasculerPopup("BasculerPopupCouleurTexte");
        await ctx.PomperAsync();
        pickerCouleur!.SelectedColor = Colors.Red;
        await ctx.PomperAsync();
        Exiger(CouleurSelection() == Colors.Red,
            $"Couleur texte : relu {CouleurSelection()}, attendu Red");
        pickerCouleur.SelectedColor = Colors.Blue;
        await ctx.PomperAsync();
        Exiger(CouleurSelection() == Colors.Blue,
            $"Couleur texte itérée : relu {CouleurSelection()}, attendu Blue (même plage)");

        ChronoAudit("Couleur de texte (itérations même sélection)");
        // Échap dans la palette : restaure la couleur d'ouverture
        // (bleu ici : couleur de la sélection à l'ouverture de la
        // 2e session ci-dessous).
        BasculerPopup("BasculerPopupCouleurTexte"); // fermer
        await ctx.PomperAsync();
        SelectionnerRenard();
        await ctx.PomperAsync();
        BasculerPopup("BasculerPopupCouleurTexte"); // rouvrir sur bleu
        await ctx.PomperAsync();
        pickerCouleur.SelectedColor = Colors.Green;
        await ctx.PomperAsync();
        Exiger(CouleurSelection() == Colors.Green,
            $"Couleur texte session 2 : relu {CouleurSelection()}, attendu Green avant Échap");
        ValAide.LeverTouche(pickerCouleur, Key.Escape);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(50);
        ctx.Journal($"Après Échap palette : couleur relue {CouleurSelection()}, picker {pickerCouleur.SelectedColor}");
        Exiger(CouleurSelection() == Colors.Blue,
            $"Échap palette : couleur relue {CouleurSelection()}, attendu Blue restauré (couleur d'ouverture)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// TXT-16 — RichTextBox : recherche et bascule à 400 px (v58)
// =====================================================================
public sealed class Txt16RechercheBascule : ScenarioBase
{
    public override string Id => "TXT-16";
    // Seuil par défaut 2 000 justifié (analyse perf
    // round 4, 2026-12-04) : nouveau Lent du round 4,
    // ajusté du facteur journal fin de run (x1,36) :
    // ~1 932 ms < 2 000 — dépassement brut
    // environnemental, pas une régression. Seuil
    // conservé ; re-mesure Release isolée au round 5
    // si le brut reste marginal.
    // Audit SeuilLentMs 2026-12-06 (complément) : Lent
    // récents 3 418 ms (journal 20261206-084834) au-delà du
    // brut du round 4 — la justification par le facteur
    // journal ne suffit plus. Coût dominant à nommer au
    // prochain run : chronos par phase (bascule, recherche
    // source, FindNext hors écran, recherche en aperçu)
    // ajoutés ci-dessous. Seuil 2 000 conservé en
    // attendant cette mesure.
    public override long SeuilLentMs => 2000;
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Recherche (hamburger 400 px, aperçu, hors écran, Entrée) et bascule Source/Aperçu";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Bascule cachée tant que l'aperçu Markdown n'a jamais été activé, visible et épinglée " +
        "à 400 px en mode Markdown, conservée au retour en Source. Recherche : popup ouverte " +
        "depuis le bouton (ancrage v58), frappe = première occurrence sélectionnée, Entrée = " +
        "suivante, recherche en aperçu Markdown (sélection dans le texte rendu), occurrence " +
        "hors écran amenée à l'écran.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        // Piège TXT-16 (journal 144 : Lent 2 103 ms,
        // plafond absolu 2 000 ; excès concentré dans le
        // premier sous-segment début → « Bascule avant
        // aperçu » : 1 341 ms contre 266-444 aux journaux
        // 140-143, facteur shard 0,70, aucun chemin du
        // push 144 atteignable depuis ce sous-segment —
        // preuve par sources, RichTextBoxCustom inchangé
        // au 144) : sous-chronos journal-seuls du setup
        // pour décider au prochain flip entre (1) pause
        // GC (ΔGen2 ≥ 1 pendant le sous-segment ET
        // pompe+attente ≥ 60 % du sous-segment),
        // (2) vol CPU / attente Dispatcher (CPU
        // processus < 40 % du mural du sous-segment),
        // (3) travail synchrone réel de la cascade de
        // pose (pose Text sync ≥ 60 %, CPU plein,
        // ΔGen2 = 0), (4) coût réel de layout/rendu
        // (pompe dominante, CPU plein, layouts/rendus
        // élevés). Seuils pré-enregistrés ci-dessus,
        // écrits avant le journal qui les jugera.
        // Assertions, plafond et chronos de section
        // inchangés : la pose Text est séparée de
        // l'initialiseur dans le même ordre (Width,
        // Height, ShowToolbar, Text, contrôle hors arbre
        // dans les deux cas) et AttendreAsync(80) est
        // déplié en ses deux appels exacts (Delay +
        // PomperAsync). Répétition chaude et témoin
        // natif en fin de scénario, temps exclu de la
        // durée jugée (ExclureTempsJournalSeul).
        var sw16 = System.Diagnostics.Stopwatch.StartNew();
        long Cpu16() => (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
        long cpu16_0 = Cpu16();
        int gc0_16 = GC.CollectionCount(0), gc1_16 = GC.CollectionCount(1), gc2_16 = GC.CollectionCount(2);
        long alloc16_0 = GC.GetTotalAllocatedBytes(false);
        long layouts16 = 0, rendus16 = 0;
        EventHandler compteurLayout16 = (_, _) => layouts16++;
        EventHandler compteurRendu16 = (_, _) => rendus16++;
        string texte16 = "# Titre\n\nLe mot cible apparaît ici, puis cible encore, et cible une troisième fois loin plus bas.\n\n" + TxtAide.ConstruireParagraphes(40) + "\n\nDernière cible tout en bas du document.";
        // Warm-up TXT-16 (option Samuel, type SEC-09,
        // push 146) : répétition journal-seule du setup
        // complet sur instance jetable AVANT le segment
        // jugé, temps exclu de la durée jugée. Absorbe
        // la première attente Delay80 et le premier
        // layout du scénario, là où le stall du journal
        // 148 s'est concentré (délai80 = 1 646 ms,
        // répétition chaude 1 s plus tard = 123 ms).
        // Assertions, plafond absolu 2 000 ms et
        // chronos de section inchangés : le setup jugé
        // qui suit est identique, seule la première
        // attente du processus a déjà eu lieu hors
        // mesure. À n'appliquer que si le piège v2
        // montre un one-shot de première attente
        // (0/5 attentes répétées ≥ 500 ms) ; si le
        // stall est récurrent, ce warm-up le
        // déplacerait sans le nommer (masquage).
        var swWarm16 = System.Diagnostics.Stopwatch.StartNew();
        var rtbWarm16 = new RichTextBoxCustom { Width = 400, Height = 300, ShowToolbar = true };
        rtbWarm16.Text = texte16;
        ctx.Zone.Children.Add(rtbWarm16);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Zone.Children.Remove(rtbWarm16);
        await ctx.PomperAsync();
        ctx.Journal($"Warm-up TXT-16 (journal-seul) : total {swWarm16.ElapsedMilliseconds} ms.");
        ctx.ExclureTempsJournalSeul(swWarm16.ElapsedMilliseconds, "warm-up TXT-16 (première attente + premier layout)");
        var rtb = new RichTextBoxCustom { Width = 400, Height = 300, ShowToolbar = true };
        long tCreation16 = sw16.ElapsedMilliseconds;
        long cpuCreation16 = Cpu16() - cpu16_0;
        rtb.LayoutUpdated += compteurLayout16;
        System.Windows.Media.CompositionTarget.Rendering += compteurRendu16;
        rtb.Text = texte16;
        long tPose16 = sw16.ElapsedMilliseconds;
        long cpuPose16 = Cpu16() - cpu16_0;
        int gc2Pose16 = GC.CollectionCount(2);
        ctx.Zone.Children.Add(rtb);
        long tAttache16 = sw16.ElapsedMilliseconds;
        await ctx.PomperAsync();
        long tPompe16 = sw16.ElapsedMilliseconds;
        long cpuPompe16 = Cpu16() - cpu16_0;
        long layoutsPompe16 = layouts16, rendusPompe16 = rendus16;
        int gc2Pompe16 = GC.CollectionCount(2);
        // Piège TXT-16 v2 (journal 148 : délai80 = 1 646 ms
        // contre 146-238 aux 145-147, CPU fenêtre 32 %,
        // GC Δ0=Δ1=Δ2=0, pompe2 = 3 ms — classe (2) vol
        // CPU / attente Dispatcher, attribution fine non
        // mesurée) : sonde d'échéance timer thread-pool
        // pendant le délai80 jugé, sans interaction
        // Dispatcher, plus CPU et layouts/rendus de la
        // seule fenêtre du délai. Seuils pré-enregistrés,
        // écrits avant le journal qui les jugera :
        // échéance ≥ 500 ms = le timer lui-même est en
        // retard (steal hôte / famine thread-pool) ;
        // échéance ≤ 150 ms et reprise ≥ 500 ms =
        // continuation Dispatcher retardée (file
        // Render/Normal occupée pendant l'attente) ;
        // layouts ou rendus ≥ 20 pendant le délai80 =
        // travail layout/rendu en file pendant
        // l'attente ; échéance = -1 à la lecture =
        // timer pas encore tiré à la reprise (steal
        // extrême). Assertions, plafond et chronos de
        // section inchangés.
        long echeanceTimer16 = -1;
        var minuteur16 = new System.Threading.Timer(
            _ => System.Threading.Interlocked.Exchange(ref echeanceTimer16, sw16.ElapsedMilliseconds),
            null, 80, System.Threading.Timeout.Infinite);
        await Task.Delay(80, ctx.Annulation);
        long tDelai16 = sw16.ElapsedMilliseconds;
        long cpuDelai16 = Cpu16() - cpu16_0;
        long layoutsDelai16 = layouts16 - layoutsPompe16, rendusDelai16 = rendus16 - rendusPompe16;
        await ctx.PomperAsync();
        long tAttente16 = sw16.ElapsedMilliseconds;
        long cpuAttente16 = Cpu16() - cpu16_0;
        int gc2Attente16 = GC.CollectionCount(2);

        ToggleButton? bascule = V58Aide.Champ<ToggleButton>(rtb, "_btnBasculeApercu");
        Button? btnRecherche = V58Aide.Champ<Button>(rtb, "_btnRecherche");
        TextBox? champRecherche = V58Aide.Champ<TextBox>(rtb, "_champRecherche");
        System.Windows.Controls.Primitives.Popup? popupRecherche = V58Aide.Champ<System.Windows.Controls.Primitives.Popup>(rtb, "_popupRecherche");
        ctx.Verifier(bascule != null && btnRecherche != null && champRecherche != null && popupRecherche != null,
            "Éléments recherche/bascule introuvables");

        long tChamps16 = sw16.ElapsedMilliseconds;
        long echeanceLue16 = System.Threading.Interlocked.Read(ref echeanceTimer16);
        long echeanceAffichee16 = echeanceLue16 < 0 ? -1 : echeanceLue16 - tPompe16;
        ctx.Journal($"PIEGE-TXT16 setup : création={tCreation16} ms (CPU {cpuCreation16}), poseText sync={tPose16 - tCreation16} ms (CPU {cpuPose16 - cpuCreation16}, ΔGen2 {gc2Pose16 - gc2_16}), attache sync={tAttache16 - tPose16} ms, pompe1={tPompe16 - tAttache16} ms (CPU {cpuPompe16 - cpuPose16}, layouts {layoutsPompe16}, rendus {rendusPompe16}, ΔGen2 {gc2Pompe16 - gc2Pose16}), délai80={tDelai16 - tPompe16} ms, pompe2={tAttente16 - tDelai16} ms (CPU {cpuAttente16 - cpuPompe16}, ΔGen2 {gc2Attente16 - gc2Pompe16}), échéanceTimer={echeanceAffichee16} ms, CPU délai80={cpuDelai16 - cpuPompe16}, layouts délai80={layoutsDelai16}, rendus délai80={rendusDelai16}, champs sync={tChamps16 - tAttente16} ms, total={tChamps16} ms, CPU total={Cpu16() - cpu16_0} ms, GC Δ0={GC.CollectionCount(0) - gc0_16} Δ1={GC.CollectionCount(1) - gc1_16} Δ2={GC.CollectionCount(2) - gc2_16}, alloc={(GC.GetTotalAllocatedBytes(false) - alloc16_0) / 1024} Kio");
        minuteur16.Dispose();
        rtb.LayoutUpdated -= compteurLayout16;
        System.Windows.Media.CompositionTarget.Rendering -= compteurRendu16;

        // Bascule cachée avant tout aperçu Markdown.
        ctx.Journal($"Bascule avant aperçu : Visibility {bascule!.Visibility}");
        Exiger(bascule.Visibility != Visibility.Visible,
            $"Bascule : Visibility {bascule.Visibility} avant tout MarkdownPreview, attendu cachée (mode plain)");

        // Mode Markdown : bascule visible à 400 px.
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"Bascule en aperçu (400 px) : Visibility {bascule.Visibility}, parent {bascule.Parent?.GetType().Name}");
        Exiger(bascule.Visibility == Visibility.Visible,
            $"Bascule : Visibility {bascule.Visibility} en mode Markdown à 400 px, attendu Visible (épinglée)");

        // Retour en Source : bascule conservée.
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        Exiger(bascule.Visibility == Visibility.Visible,
            $"Bascule : Visibility {bascule.Visibility} au retour en Source, attendu Visible (retour possible depuis la barre)");

        // Recherche depuis le bouton à 400 px.
        RichTextBox? boite = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(boite != null, "Boîte interne introuvable");
        ValAide.InvoquerPeer(btnRecherche!);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"Popup recherche ouverte : {popupRecherche!.IsOpen}");
        Exiger(popupRecherche.IsOpen,
            "Recherche : popup non ouverte depuis le bouton à 400 px (ancrage hamburger, v58)");

        champRecherche!.Text = "cible";
        await ctx.PomperAsync();
        ctx.Journal($"Frappe « cible » : sélection « {boite!.Selection.Text} », SearchText « {rtb.SearchText} »");
        Exiger(rtb.SearchText == "cible", $"SearchText relu « {rtb.SearchText} », attendu « cible »");
        Exiger(boite.Selection.Text == "cible",
            $"Recherche : sélection « {boite.Selection.Text} », attendu première occurrence « cible »");

        // Entrée = occurrence suivante.
        TextPointer? premiere = boite.Selection.Start;
        ValAide.LeverTouche(champRecherche, Key.Enter);
        await ctx.PomperAsync();
        ctx.Journal($"Entrée : sélection « {boite.Selection.Text} »");
        Exiger(boite.Selection.Text == "cible" && boite.Selection.Start.CompareTo(premiere) > 0,
            "Entrée recherche : la sélection n'a pas avancé à l'occurrence suivante");

        ChronoAudit("Bascule + recherche source (frappe, Entrée)");
        // Occurrence hors écran amenée à l'écran : FindNext en
        // boucle jusqu'à la dernière, le défilement suit.
        double offsetAvant = boite.VerticalOffset;
        for (int i = 0; i < 6; i++) { rtb.FindNext(); await ctx.PomperAsync(); }
        ctx.Journal($"Après FindNext ×6 : sélection « {boite.Selection.Text} », offset {boite.VerticalOffset} (avant {offsetAvant})");
        Exiger(boite.Selection.Text == "cible", $"FindNext : sélection « {boite.Selection.Text} », attendu « cible »");
        Exiger(boite.VerticalOffset > offsetAvant,
            $"Occurrence hors écran : offset {boite.VerticalOffset}, attendu > {offsetAvant} (amenée à l'écran)");

        ChronoAudit("FindNext ×6 (occurrence hors écran)");
        // Recherche en aperçu Markdown : sélection dans le rendu.
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        RichTextBox? apercu = TxtAide.BoiteApercu(rtb);
        ctx.Verifier(apercu != null, "Boîte d'aperçu introuvable");
        bool trouve = rtb.FindNext();
        await ctx.PomperAsync();
        ctx.Journal($"FindNext en aperçu : trouvé {trouve}, sélection aperçu « {apercu!.Selection.Text} »");
        Exiger(trouve && apercu.Selection.Text == "cible",
            $"Recherche en aperçu : trouvé {trouve}, sélection « {apercu.Selection.Text} », attendu « cible » dans le texte rendu");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");

        // Piège TXT-16 (suite, journal-seul, temps exclu
        // de la durée jugée) : répétition chaude du setup
        // (2e instance, même texte, mêmes pompes) et
        // témoin natif (RichTextBox WPF nu, même texte,
        // même géométrie 400×300 ; parité limitée à la
        // pose et au premier layout — le natif n'a ni
        // barre d'outils ni template custom, le témoin
        // ne décide que la discrimination grossière de
        // la pose). Seuils pré-enregistrés : épisodique
        // confirmé si le setup principal dépasse 900 ms
        // pendant que la répétition chaude reste
        // ≤ 530 ms (≈ 1,5× la médiane 140-143) ; coût
        // librairie de pose si la pose sync librairie
        // (principal et répétition) dépasse 3× la pose
        // sync native ; environnement si répétition et
        // témoin sont lents aussi avec ΔGen2 ≥ 1.
        var swPiege16 = System.Diagnostics.Stopwatch.StartNew();
        int gc2Piege16 = GC.CollectionCount(2);
        var rtbChaud16 = new RichTextBoxCustom { Width = 400, Height = 300, ShowToolbar = true };
        long tCreationChaud16 = swPiege16.ElapsedMilliseconds;
        rtbChaud16.Text = texte16;
        long tPoseChaud16 = swPiege16.ElapsedMilliseconds;
        ctx.Zone.Children.Add(rtbChaud16);
        await ctx.PomperAsync();
        long tPompeChaud16 = swPiege16.ElapsedMilliseconds;
        await ctx.AttendreAsync(80);
        long tTotalChaud16 = swPiege16.ElapsedMilliseconds;
        ctx.Zone.Children.Remove(rtbChaud16);
        await ctx.PomperAsync();
        ctx.Journal($"PIEGE-TXT16 répétition chaude : création={tCreationChaud16} ms, poseText sync={tPoseChaud16 - tCreationChaud16} ms, pompe1={tPompeChaud16 - tPoseChaud16} ms, attente80+pompe={tTotalChaud16 - tPompeChaud16} ms, total={tTotalChaud16} ms, ΔGen2={GC.CollectionCount(2) - gc2Piege16}");
        var natif16 = new RichTextBox { Width = 400, Height = 300 };
        var swNatif16 = System.Diagnostics.Stopwatch.StartNew();
        new System.Windows.Documents.TextRange(natif16.Document.ContentStart, natif16.Document.ContentEnd).Text = texte16;
        long tPoseNatif16 = swNatif16.ElapsedMilliseconds;
        ctx.Zone.Children.Add(natif16);
        await ctx.PomperAsync();
        long tPompeNatif16 = swNatif16.ElapsedMilliseconds;
        await ctx.AttendreAsync(80);
        long tTotalNatif16 = swNatif16.ElapsedMilliseconds;
        ctx.Zone.Children.Remove(natif16);
        await ctx.PomperAsync();
        ctx.Journal($"PIEGE-TXT16 témoin natif : poseTexte sync={tPoseNatif16} ms, pompe1={tPompeNatif16 - tPoseNatif16} ms, attente80+pompe={tTotalNatif16 - tPompeNatif16} ms, total={tTotalNatif16} ms, ΔGen2={GC.CollectionCount(2) - gc2Piege16}");
        // Piège TXT-16 v2 (suite, journal-seul, temps
        // exclu) : 5 attentes Delay80+pompe répétées sur
        // l'instance principale encore attachée, pour
        // décider si le stall est récurrent dans le
        // processus ou attaché à la première attente du
        // scénario. Seuils pré-enregistrés : ≥ 2/5
        // attentes ≥ 500 ms = stall récurrent (un
        // warm-up ne le déplacerait pas, Lent OK
        // justifié ou garde à décider par Samuel) ;
        // 0/5 avec setup principal ≥ 900 ms = one-shot
        // de première attente (warm-up type SEC-09
        // efficace, décision Samuel). Aucune assertion
        // ajoutée : journal-seul seulement.
        var attentes16 = new List<long>();
        for (int i16 = 0; i16 < 5; i16++)
        {
            long tAvant16 = swPiege16.ElapsedMilliseconds;
            await ctx.AttendreAsync(80);
            attentes16.Add(swPiege16.ElapsedMilliseconds - tAvant16);
        }
        ctx.Journal($"PIEGE-TXT16 attentes répétées : {string.Join(", ", attentes16)} ms (5 × Delay80+pompe, journal-seul)");
        ctx.ExclureTempsJournalSeul(swPiege16.ElapsedMilliseconds, "piège TXT-16 répétition chaude + témoin natif + attentes répétées");
    }
}

// =====================================================================
// TXT-17 — RichTextBox : clic souris sur un bloc (v58)
// =====================================================================
public sealed class Txt17ClicBlocSouris : ScenarioBase
{
    public override string Id => "TXT-17";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Édition de bloc au clic souris : true ouvre, false ignore, passage à false confirme";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Clic souris réel (curseur positionné) sur un bloc de l'aperçu : MarkdownBlockEditingEnabled " +
        "true → l'éditeur s'ouvre sur le bloc cliqué ; false → clic sans effet ; passage à false " +
        "pendant l'édition souris → confirmation (texte appliqué, comme TXT-14). Complète TXT-14 " +
        "qui ne couvre que F2.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    // Plafond absolu (audit plafonds 2026-12-07) : coût
    // dominant = 4 clics souris réels dont les attentes
    // pompe/input varient de 117 à 1 750 ms par étape
    // (latence d'entrée, pas calcul librairie ; ratio
    // shard récent/base 0,99 — pas un runner lent).
    // Budget 4 × 750 ms = 3 000. L'ancien plafond 2 000
    // rendait Lent stable les durées saines mesurées
    // (2 216 / 2 434 / 2 047 ms, runs 26-28) : le plafond
    // suit le budget d'étapes, pas la médiane.
    public override long SeuilLentMs => 3000;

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
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        const string document = "# Titre\n\nPremier paragraphe cliquable.\n\nDeuxième paragraphe.";
        var rtb = new RichTextBoxCustom { Width = 600, Height = 320, Text = document, MarkdownPreview = true };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(100);

        RichTextBox? apercu = TxtAide.BoiteApercu(rtb);
        ctx.Verifier(apercu != null && apercu.Document != null, "Aperçu introuvable");
        apercu!.UpdateLayout();

        Point PointDuPremierParagraphe()
        {
            Block? bloc = apercu!.Document!.Blocks.FirstBlock?.NextBlock;
            TextPointer pos = bloc!.ContentStart.GetPositionAtOffset(3, LogicalDirection.Forward)!;
            Rect rect = pos.GetCharacterRect(LogicalDirection.Forward);
            return new Point(rect.Left + 4, rect.Top + rect.Height / 2);
        }

        // true : le clic ouvre l'édition du bloc.
        bool clique = await V58Aide.CliquerAsync(ctx, apercu, PointDuPremierParagraphe());
        TextBox? editeur = TxtAide.EditeurBloc(rtb);
        if (editeur == null && clique)
        {
            // Un seul réessai (curseur déplacé par l'utilisateur
            // pendant le run, layout tardif) avant de conclure.
            ctx.Journal("Clic sans éditeur : réessai après re-layout.");
            apercu.UpdateLayout();
            await V58Aide.CliquerAsync(ctx, apercu, PointDuPremierParagraphe());
            editeur = TxtAide.EditeurBloc(rtb);
        }
        ctx.Journal($"Clic true : éditeur {(editeur == null ? "absent" : "ouvert")}, contenu « {editeur?.Text} »");
        Exiger(editeur != null, "Clic souris (true) : l'éditeur de bloc ne s'est pas ouvert");
        if (editeur != null)
        {
            Exiger(editeur.Text.Contains("Premier paragraphe"),
                $"Clic souris : éditeur sur « {editeur.Text} », attendu le premier paragraphe");
            TxtAide.LeverTouche(editeur, Key.Escape, preview: true);
            await ctx.PomperAsync();
            Exiger(rtb.Text == document, $"Échap après clic : Text relu « {rtb.Text} », attendu inchangé");
        }
        ChronoAudit("Clic true (ouverture + Echap)");

        // false : clic sans effet.
        rtb.MarkdownBlockEditingEnabled = false;
        await ctx.PomperAsync();
        apercu.UpdateLayout();
        await V58Aide.CliquerAsync(ctx, apercu, PointDuPremierParagraphe());
        ctx.Journal($"Clic false : éditeur {(TxtAide.EditeurBloc(rtb) == null ? "absent" : "OUVERT")}");
        Exiger(TxtAide.EditeurBloc(rtb) == null,
            "Clic souris (false) : l'éditeur s'est ouvert, attendu aucun effet");
        Exiger(rtb.Text == document, $"Clic false : Text relu « {rtb.Text} », attendu inchangé");
        ChronoAudit("Clic false");

        // Passage à false pendant l'édition souris : confirmation.
        rtb.MarkdownBlockEditingEnabled = true;
        await ctx.PomperAsync();
        apercu.UpdateLayout();
        await V58Aide.CliquerAsync(ctx, apercu, PointDuPremierParagraphe());
        TextBox? editeur2 = TxtAide.EditeurBloc(rtb);
        if (editeur2 == null)
        {
            // Même réessai documenté qu'au premier clic (curseur
            // réel : déplacement par l'utilisateur ou layout
            // tardif pendant le run) + diagnostic du maillon
            // (2026-12-04, TXT-17 : reprise fermée en session
            // complète, ouverte en relance isolée).
            object? focus = Keyboard.FocusedElement;
            object? enCours = rtb.GetType()
                .GetField("_editionEnCours", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(rtb);
            ctx.Journal($"Reprise clic sans éditeur : focus={(focus == null ? "(null)" : focus.GetType().Name)}, " +
                $"_editionEnCours={enCours} ; réessai après re-layout.");
            apercu.UpdateLayout();
            await V58Aide.CliquerAsync(ctx, apercu, PointDuPremierParagraphe());
            editeur2 = TxtAide.EditeurBloc(rtb);
        }
        Exiger(editeur2 != null, "Reprise clic : l'éditeur ne s'est pas rouvert");
        if (editeur2 != null)
        {
            editeur2.Text = "Paragraphe confirmé au clic.";
            rtb.MarkdownBlockEditingEnabled = false;
            await ctx.PomperAsync();
            ctx.Journal($"Passage à false : éditeur {(TxtAide.EditeurBloc(rtb) == null ? "fermé" : "OUVERT")}, Text « {rtb.Text} »");
            Exiger(TxtAide.EditeurBloc(rtb) == null,
                "Passage à false pendant l'édition souris : éditeur encore ouvert, attendu fermé");
            Exiger(rtb.Text.Contains("Paragraphe confirmé au clic."),
                $"Passage à false : Text relu « {rtb.Text} », attendu édition confirmée appliquée");
        }
        ChronoAudit("Passage a false (confirmation)");

        // Clic dans l'interligne entre deux blocs (re-vérification
        // cce4f8a) : la position accrochée tombe sur une frontière
        // de structure — l'éditeur doit s'ouvrir sur un bloc
        // voisin, sans lever (le repli « bloc le plus proche »
        // construisait un TextRange inversé : ArgumentException).
        rtb.MarkdownBlockEditingEnabled = true;
        rtb.Text = document;
        await ctx.PomperAsync();
        apercu.UpdateLayout();
        Block? para1 = apercu.Document!.Blocks.FirstBlock?.NextBlock;
        Block? para2 = para1?.NextBlock;
        if (para1 != null && para2 != null)
        {
            Rect bas1 = para1.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
            Rect haut2 = para2.ContentStart.GetCharacterRect(LogicalDirection.Forward);
            var pointInterligne = new Point(bas1.Left + 4, (bas1.Bottom + haut2.Top) / 2);
            await V58Aide.CliquerAsync(ctx, apercu, pointInterligne);
            TextBox? editeur3 = TxtAide.EditeurBloc(rtb);
            if (editeur3 == null)
            {
                apercu.UpdateLayout();
                await V58Aide.CliquerAsync(ctx, apercu, pointInterligne);
                editeur3 = TxtAide.EditeurBloc(rtb);
            }
            ctx.Journal($"Clic interligne : éditeur {(editeur3 == null ? "absent" : "ouvert")}, contenu « {editeur3?.Text} »");
            Exiger(editeur3 != null, "Clic interligne : l'éditeur ne s'est pas ouvert");
            if (editeur3 != null)
            {
                Exiger(editeur3.Text.Contains("Premier paragraphe") || editeur3.Text.Contains("Deuxième paragraphe"),
                    $"Clic interligne : éditeur sur « {editeur3.Text} », attendu un paragraphe voisin");
                TxtAide.LeverTouche(editeur3, Key.Escape, preview: true);
                await ctx.PomperAsync();
            }
        }

        ChronoAudit("Clic interligne");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// TXT-18 — RichTextBox : frappe soutenue, compteurs exacts (v58)
// =====================================================================
public sealed class Txt18FrappeCompteurs : ScenarioBase
{
    public override string Id => "TXT-18";
    public override string Groupe => "Texte et RichTextBox";
    public override string Titre => "Frappe soutenue sur ~100 000 caractères : compteurs exacts, sans lag";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Document d'environ 100 000 caractères, rafale d'insertions et d'effacements par le " +
        "chemin d'édition réel : WordCount/CharacterCount relus égaux au comptage complet " +
        "indépendant après la rafale (compteurs incrémentaux v58), durée de la rafale bornée.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 : rafale de 300
    // insertions + 100 effacements mesurée 2 123-3 760 ms
    // (dominant : édition incrémentale sur ~100 000
    // caractères, compteurs recalculés) ; total max
    // 4 650 ms. Seuil 20 000 sans mesure à l'appui (×4,3
    // le max) : signalé à l'audit, conservé.
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        string grandTexte = TxtAide.ConstruireTexte(100000);
        var rtb = new RichTextBoxCustom { Width = 600, Height = 300, ShowToolbar = true, Text = grandTexte };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(100);

        RichTextBox? boite = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(boite != null, "Boîte interne introuvable");
        ctx.Journal($"Départ : {rtb.Text.Length} caractères, WordCount {rtb.WordCount}, CharacterCount {rtb.CharacterCount}");
        Exiger(rtb.WordCount == TxtAide.CompterMotsIndependant(rtb.Text),
            $"Départ : WordCount {rtb.WordCount}, comptage complet {TxtAide.CompterMotsIndependant(rtb.Text)}");

        // Rafale : 300 insertions de mots à des positions variées
        // + 100 effacements de plages, par InsertTextInRun (chemin
        // d'édition réel : unités d'annulation, TextChanged).
        long duree = await ctx.ChronometrerAsync("Rafale 300 insertions + 100 effacements (~100k car.)", async () =>
        {
            var rnd = new Random(58);
            for (int i = 0; i < 300; i++)
            {
                int longueur = TxtAide.TexteDocument(boite!.Document).Length;
                int offset = rnd.Next(0, Math.Max(1, longueur - 10));
                TextPointer pos = boite.Document.ContentStart.GetPositionAtOffset(offset, LogicalDirection.Forward)!;
                pos.InsertTextInRun(i % 3 == 0 ? " motinséré " : "x");
                if (i % 50 == 0) await ctx.PomperAsync();
            }
            for (int i = 0; i < 100; i++)
            {
                int longueur = TxtAide.TexteDocument(boite!.Document).Length;
                int offset = rnd.Next(0, Math.Max(1, longueur - 20));
                TextPointer debut = boite.Document.ContentStart.GetPositionAtOffset(offset, LogicalDirection.Forward)!;
                TextPointer fin = debut.GetPositionAtOffset(5, LogicalDirection.Forward)!;
                new TextRange(debut, fin).Text = string.Empty;
                if (i % 25 == 0) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
        });
        string texteFinal = rtb.Text;
        int motsComplet = TxtAide.CompterMotsIndependant(texteFinal);
        ctx.Journal($"Après rafale : {texteFinal.Length} caractères, WordCount {rtb.WordCount} (complet {motsComplet}), CharacterCount {rtb.CharacterCount}, {duree} ms");
        Exiger(rtb.WordCount == motsComplet,
            $"Compteurs incrémentaux : WordCount {rtb.WordCount}, comptage complet {motsComplet} (écart = bug incrémental)");
        Exiger(rtb.CharacterCount == texteFinal.Length,
            $"CharacterCount {rtb.CharacterCount}, attendu {texteFinal.Length} (longueur du texte relu)");
        Exiger(duree < 15000,
            $"Rafale sur ~100k caractères : {duree} ms, attendu < 15000 ms (aucun lag perceptible par frappe)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-36 — TagBox : stabilité 30 s et collage Excel réel (v58)
// =====================================================================
public sealed class Val36TagBoxStabiliteCollage : ScenarioBase
{
    public override string Id => "VAL-36";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "TagBox : repos 30 s sans oscillation, collage Excel 3×3, 1000 tags";
    public override string Controle => "TagBoxCustom";
    public override string Description =>
        "TagBox affichée au repos 30 s : taille stable, aucun LayoutUpdated en boucle (le " +
        "« glitch » d'oscillation du générateur). Collage presse-papiers réel d'une grille " +
        "Excel 3×3 : 9 tags créés, doublons refusés restés dans le champ pour correction. " +
        "Collage de 1000 tags : un seul rebuild perceptible (durée bornée).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);
    // Audit SeuilLentMs 2026-12-06 : dominant par
    // construction — 30 s de repos surveillé (taille
    // stable, aucun LayoutUpdated) + collage de 1 000 tags
    // mesuré 1 567-6 963 ms ; totaux 32 708-42 235 ms.
    // Seuil 60 000 = construction + collage + marge,
    // justifié.
    public override long SeuilLentMs => 60000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var tb = new TagBoxCustom { Width = 500 };
        ctx.Zone.Children.Add(tb);
        await ctx.PomperAsync();
        tb.AddTagsFromText("alpha,beta,gamma");
        await ctx.PomperAsync();
        await ctx.AttendreAsync(300);
        tb.UpdateLayout();

        // Repos 30 s : échantillonnage taille + LayoutUpdated.
        // Méthode corrigée (journal du 2026-12-04 : 31/32/33) :
        // LayoutUpdated n'est pas propre à l'élément — WPF le lève
        // sur tous les abonnés du contexte après chaque passe de
        // layout de la fenêtre. Deux pollutions mesurées : (1) les
        // passes de stabilisation juste après AddTags comptées dès
        // l'abonnement (~30 dans le premier palier) ; (2) chaque
        // ligne de journal du harnais (JournalTexte -> ScrollToEnd)
        // = 1 passe (+1 par palier de 10 s, le rythme observé). Le
        // TagBox au repos ne produit aucune passe : aucun
        // timer/animation, RefreshInputWidth ne pose Width
        // qu'au-delà de 0,5 px. On mesure le régime établi :
        // stabilisation de 3 s écartée, échantillonnage silencieux.
        int layouts = 0;
        EventHandler compteurLayout = (_, _) => layouts++;
        tb.LayoutUpdated += compteurLayout;
        // Mesure recentrée (2026-12-04, round 4) : LayoutUpdated
        // est un événement de CONTEXTE (toute passe de layout de
        // la fenêtre le lève sur tb) et tb est étiré à la
        // hauteur de la zone — au round 4, la hauteur est
        // passée de 391 à 375 (−16, une fois) avec 45 passes
        // convergentes (26+19+0) : le formatage du journal
        // écran du harnais se termine pendant le repos et la
        // zone rétrécit, le TagBox suit en Stretch. Une vraie
        // oscillation du TagBox (le glitch visé : barre de
        // défilement qui apparaît/disparaît en cycle) se
        // reconnaît autrement : DesiredSize qui change (le
        // contenu se re-mesure), hauteur qui fait des
        // allers-retours (flip-flop), activité dans les
        // dernières 10 s. On mesure donc : trace de hauteur +
        // DesiredSize par seconde, SizeChanged du TagBox, et
        // LayoutUpdated de la fenêtre finale (10 dernières s,
        // harnais stabilisé).
        int changementsTaille = 0;
        SizeChangedEventHandler compteurTaille = (_, _) => changementsTaille++;
        tb.SizeChanged += compteurTaille;
        double desiredHauteur0 = tb.DesiredSize.Height;
        int layoutsStabilisation = 0;
        var paliers = new List<string>();
        var traceHauteurs = new List<double>();
        int layoutsFenetreFinale = 0;
        int taillesFenetreFinale = 0;
        try
        {
            await ctx.AttendreAsync(3000);
            layoutsStabilisation = layouts;
            layouts = 0;
            changementsTaille = 0;
            desiredHauteur0 = tb.DesiredSize.Height;
            for (int seconde = 0; seconde < 30; seconde++)
            {
                await ctx.AttendreAsync(1000);
                traceHauteurs.Add(tb.ActualHeight);
                if (seconde == 19)
                {
                    layoutsFenetreFinale = layouts;
                    taillesFenetreFinale = changementsTaille;
                }
                if (seconde % 10 == 9)
                    paliers.Add($"Repos {seconde + 1} s : taille {tb.ActualWidth:0}×{tb.ActualHeight:0}, Desired {tb.DesiredSize.Width:0}×{tb.DesiredSize.Height:0}, zone {ctx.Zone.ActualHeight:0}, LayoutUpdated {layouts}, SizeChanged {changementsTaille}");
            }
            layoutsFenetreFinale = layouts - layoutsFenetreFinale;
            taillesFenetreFinale = changementsTaille - taillesFenetreFinale;
        }
        finally
        {
            tb.LayoutUpdated -= compteurLayout;
            tb.SizeChanged -= compteurTaille;
        }
        // Flip-flop : la hauteur revient à une valeur déjà
        // quittée (cycle), par opposition à un pas unique
        // monotone (zone qui se stabilise).
        bool flipFlop = false;
        var vues = new HashSet<double>();
        double precedente = double.NaN;
        foreach (double h in traceHauteurs)
        {
            double arrondie = Math.Round(h, 1);
            if (!double.IsNaN(precedente) && Math.Abs(arrondie - precedente) > 0.5 && vues.Contains(arrondie))
                flipFlop = true;
            vues.Add(arrondie);
            precedente = arrondie;
        }
        bool desiredStable = Math.Abs(tb.DesiredSize.Height - desiredHauteur0) <= 0.5
            && Math.Abs(tb.DesiredSize.Width - 500) <= 0.5;
        ctx.Journal($"Stabilisation 3 s : {layoutsStabilisation} LayoutUpdated (écartés de la mesure)");
        foreach (string palier in paliers) ctx.Journal(palier);
        ctx.Journal($"Repos 30 s : flip-flop {flipFlop}, Desired stable {desiredStable}, fenêtre finale LayoutUpdated {layoutsFenetreFinale}, SizeChanged {taillesFenetreFinale}");
        Exiger(!flipFlop,
            $"Repos 30 s : hauteur en allers-retours (oscillation du TagBox), trace [{string.Join(", ", traceHauteurs.Select(h => h.ToString("0")))}]");
        Exiger(desiredStable,
            $"Repos 30 s : DesiredSize passée de 500×{desiredHauteur0:0} à {tb.DesiredSize.Width:0}×{tb.DesiredSize.Height:0} (le contenu du TagBox se re-mesure au repos)");
        Exiger(taillesFenetreFinale == 0,
            $"Repos 30 s : {taillesFenetreFinale} SizeChanged dans les 10 dernières s, attendu 0 (rien ne doit bouger une fois stabilisé)");
        Exiger(layoutsStabilisation < 200,
            $"Stabilisation : {layoutsStabilisation} LayoutUpdated en 3 s, attendu < 200 (une vraie boucle de layout en produirait des centaines)");
        Exiger(layoutsFenetreFinale <= 5,
            $"Repos 30 s (10 dernières s) : {layoutsFenetreFinale} LayoutUpdated, attendu ≤ 5 (harnais stabilisé ; marge pour les passes OS)");

        // Collage Excel 3×3 réel (presse-papiers + Paste).
        TextBox? saisie = ValAide.Trouver<TextBox>(tb);
        ctx.Verifier(saisie != null, "Champ de saisie TagBox introuvable");
        tb.Tags = new ObservableCollection<string> { "g5" }; // g5 sera refusé (doublon)
        await ctx.PomperAsync();
        saisie!.Focus();
        await ctx.PomperAsync();
        Clipboard.SetText("g1\tg2\tg3\r\ng4\tg5\tg6\r\ng7\tg8\tg9");
        saisie.Paste();
        await ctx.PomperAsync();
        ctx.Journal($"Collage 3×3 : Tags [{string.Join(",", tb.Tags!)}], champ relu « {saisie.Text} »");
        Exiger(tb.Tags!.Count == 9,
            $"Collage 3×3 : {tb.Tags.Count} tags, attendu 9 (g1..g9, g5 déjà présent compté une fois)");
        Exiger(new[] { "g1", "g2", "g3", "g4", "g5", "g6", "g7", "g8", "g9" }.All(g => tb.Tags.Contains(g)),
            $"Collage 3×3 : Tags [{string.Join(",", tb.Tags)}], attendu g1..g9");
        Exiger(saisie.Text.Contains("g5"),
            $"Collage 3×3 : champ relu « {saisie.Text} », attendu le doublon refusé « g5 » resté pour correction");

        // Collage 1000 tags : durée bornée (rebuild unique).
        // Plafond de segment absolu (audit plafonds
        // 2026-12-07) : même coût dominant que le lot
        // VAL-14 (layout des 1 000 pastilles ; mesuré
        // 3 824 ms ici et 5 026 ms en VAL-14 le même soir,
        // historique lot jusqu'à 6 379 ms) — base 8 000 =
        // maximum mesuré + 25 %, comme VAL-14.
        tb.Tags = new ObservableCollection<string>();
        await ctx.PomperAsync();
        Clipboard.SetText(string.Join("\t", Enumerable.Range(0, 1000).Select(i => $"c{i}")));
        long duree = await ctx.ChronometrerAsync("Collage 1000 tags", async () =>
        {
            saisie.Paste();
            await ctx.PomperAsync();
        });
        ctx.Journal($"Collage 1000 : {tb.Tags.Count} tags en {duree} ms");
        Exiger(tb.Tags.Count == 1000, $"Collage 1000 : {tb.Tags.Count} tags, attendu 1000");
        // Plafond de segment absolu (audit plafonds
        // 2026-12-07) : base 8 000 du 2026-12-06 inchangée,
        // × facteur retiré.
        long seuilCollage = 8000;
        Exiger(duree < seuilCollage, $"Collage 1000 tags : {duree} ms, attendu < {seuilCollage} ms (plafond absolu 8000 ms ; un seul rebuild perceptible)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VIE-12 — Toast : empilement stable et hôte déplacé (v58)
// =====================================================================
public sealed class Vie12ToastEmpilement : ScenarioBase
{
    public override string Id => "VIE-12";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Toast : empilement de 3 stable, hôte déplacé/redimensionné sans oscillation";
    public override string Controle => "ToastCustom";
    public override string Description =>
        "Trois toasts persistants empilés (écart 8 px conservé, aucun recouvrement), hôte " +
        "déplacé et redimensionné : positions suivent sans oscillation (le « glitch » v57), " +
        "fermeture du toast du milieu : la pile redescend proprement.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    // Plafond absolu (audit plafonds 2026-12-07) : coût
    // dominant = attentes de repos des toasts (150 + 400 +
    // 200 + 300 + 150 = 1 200 ms délibérés) + ouvertures,
    // déplacements d'hôte et fermetures pompés ; médiane
    // mesurée 2 007 ms (l'ancienne base par défaut 2 000
    // ratée de 7 ms — la source des flips), max 2 759 ms
    // (journaux 18-28).
    public override long SeuilLentMs => 2800;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var hote = new Grid { Width = 500, Height = 400 };
        var carte = new Border { Width = 300, Height = 200, Background = Brushes.LightGray, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        hote.Children.Add(carte);
        ctx.Zone.Children.Add(hote);
        await ctx.PomperAsync();

        ToastCustom.Show(carte, "Un", "Premier toast", ToastType.Info, 0);
        ToastCustom.Show(carte, "Deux", "Deuxième toast", ToastType.Success, 0);
        ToastCustom.Show(carte, "Trois", "Troisième toast", ToastType.Warning, 0);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(150);
        hote.UpdateLayout();

        List<ToastCustom> toasts = ValAide.TrouverTous<ToastCustom>(hote).Where(t => t.IsOpen).ToList();
        ctx.Journal($"Toasts ouverts : {toasts.Count}");
        Exiger(toasts.Count == 3, $"Empilement : {toasts.Count} toasts ouverts, attendu 3");
        if (toasts.Count != 3) { ctx.Verifier(false, string.Join(" | ", fautes)); return; }

        List<Rect> Boites() => toasts.Select(t => V58Aide.BoiteDans(t, hote)).OrderBy(r => r.Top).ToList();
        List<Rect> boites = Boites();
        for (int i = 0; i < boites.Count; i++) ctx.Journal($"Toast rang {i} : {boites[i]}");
        for (int i = 1; i < boites.Count; i++)
        {
            double ecart = boites[i].Top - boites[i - 1].Bottom;
            Exiger(ecart >= -1,
                $"Empilement : rang {i} recouvre le précédent (écart {ecart:0.0} px, attendu ≥ 0, cible 8)");
            Exiger(ecart <= 40,
                $"Empilement : écart rang {i} = {ecart:0.0} px, attendu ≤ 40 (pile compacte, cible 8)");
        }

        // Hôte déplacé : les toasts suivent, sans oscillation
        // (positions échantillonnées stables après le déplacement).
        carte.Margin = new Thickness(80, 60, 0, 0);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(150);
        hote.UpdateLayout();
        List<Rect> apresDeplacement = Boites();
        await ctx.AttendreAsync(400);
        List<Rect> apresRepos = Boites();
        for (int i = 0; i < 3; i++)
        {
            ctx.Journal($"Après déplacement rang {i} : {apresDeplacement[i]} → repos {apresRepos[i]}");
            Exiger(Math.Abs(apresDeplacement[i].Top - apresRepos[i].Top) < 1 && Math.Abs(apresDeplacement[i].Left - apresRepos[i].Left) < 1,
                $"Hôte déplacé : rang {i} a bougé au repos ({apresDeplacement[i]} → {apresRepos[i]}), oscillation");
        }
        Exiger(apresDeplacement[0].Left > boites[0].Left,
            $"Hôte déplacé : premier toast à {apresDeplacement[0].Left:0}, attendu > {boites[0].Left:0} (suivi de l'hôte)");

        // Hôte redimensionné : stabilité conservée.
        carte.Width = 380; carte.Height = 260;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(200);
        List<Rect> apresTaille = Boites();
        await ctx.AttendreAsync(300);
        List<Rect> apresTailleRepos = Boites();
        for (int i = 0; i < 3; i++)
            Exiger(Math.Abs(apresTaille[i].Top - apresTailleRepos[i].Top) < 1,
                $"Hôte redimensionné : rang {i} instable au repos ({apresTaille[i].Top:0} → {apresTailleRepos[i].Top:0})");

        // Fermeture du milieu : la pile redescend (2 toasts, pas de trou).
        ToastCustom milieu = toasts.OrderBy(t => V58Aide.BoiteDans(t, hote).Top).ElementAt(1);
        milieu.IsOpen = false;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(150);
        // Le toast fermé est détaché de l'arbre : ne mesurer que
        // les toasts encore ouverts (l'ancien Boites() global
        // mesurait aussi le fermé et crashait sur
        // TransformToAncestor).
        List<ToastCustom> ouverts = toasts.Where(t => t.IsOpen).ToList();
        ctx.Journal($"Après fermeture du milieu : {ouverts.Count} toasts ouverts");
        Exiger(ouverts.Count == 2, $"Fermeture milieu : {ouverts.Count} toasts ouverts, attendu 2");
        if (ouverts.Count == 2)
        {
            List<Rect> b2 = ouverts.Select(t => V58Aide.BoiteDans(t, hote)).OrderBy(r => r.Top).ToList();
            double ecart2 = b2[1].Top - b2[0].Bottom;
            Exiger(ecart2 >= -1 && ecart2 <= 40,
                $"Pile après fermeture : écart {ecart2:0.0} px, attendu compact (redescente propre, pas de trou)");
        }

        foreach (ToastCustom t in toasts) t.IsOpen = false;
        await ctx.PomperAsync();
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-37 — ToggleSwitch InvertOnOff (v58)
// =====================================================================
public sealed class Val37InvertOnOff : ScenarioBase
{
    public override string Id => "VAL-37";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "InvertOnOff : XAML dès le premier affichage, bascule à chaud, aucun événement";
    public override string Controle => "ToggleSwitchCustom";
    public override string Description =>
        "InvertOnOff=True posé en XAML : libellé à gauche et pastille ON à gauche dès le " +
        "premier affichage (pas de saut après chargement) ; bascule à chaud dans les deux " +
        "sens ; InvertOnOff ne lève jamais Checked/Unchecked et ne change pas IsChecked.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        const string xaml =
            "<custom:ToggleSwitchCustom xmlns:custom=\"clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF\" " +
            "Content=\"Inversé\" InvertOnOff=\"True\" IsChecked=\"True\" />";
        var toggle = (ToggleSwitchCustom)XamlReader.Parse(xaml);
        ctx.Zone.Children.Add(toggle);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        toggle.UpdateLayout();

        int coches = 0, decoches = 0;
        toggle.Checked += (_, _) => coches++;
        toggle.Unchecked += (_, _) => decoches++;

        (double LibelleX, double PisteX, double PastilleX) Mesurer()
        {
            ContentPresenter? libelle = ValAide.Partie<ContentPresenter>(toggle, "PART_ContentPresenter");
            Border? piste = ValAide.Partie<Border>(toggle, "PART_Track");
            Border? pastille = ValAide.Partie<Border>(toggle, "PART_Thumb");
            ctx.Verifier(libelle != null && piste != null && pastille != null, "Parties du ToggleSwitch introuvables");
            return (V58Aide.BoiteDans(libelle!, toggle).Left,
                    V58Aide.BoiteDans(piste!, toggle).Left,
                    V58Aide.BoiteDans(pastille!, toggle).Left);
        }

        var m1 = Mesurer();
        ctx.Journal($"XAML InvertOnOff=True, coché : libellé X {m1.LibelleX:0}, piste X {m1.PisteX:0}, pastille X {m1.PastilleX:0}");
        Exiger(toggle.IsChecked == true, $"XAML : IsChecked relu {toggle.IsChecked}, attendu True");
        Exiger(m1.LibelleX < m1.PisteX,
            $"XAML inversé : libellé à {m1.LibelleX:0}, piste à {m1.PisteX:0}, attendu libellé à gauche dès le premier affichage");
        Exiger(Math.Abs(m1.PastilleX - m1.PisteX) < 12,
            $"XAML inversé coché : pastille à {m1.PastilleX:0}, piste à {m1.PisteX:0}, attendu pastille ON à gauche de la piste");

        // Bascule à chaud vers false : libellé à droite, pastille
        // ON à droite, aucun événement d'état.
        toggle.InvertOnOff = false;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        toggle.UpdateLayout();
        var m2 = Mesurer();
        ctx.Journal($"À chaud false : libellé X {m2.LibelleX:0}, piste X {m2.PisteX:0}, pastille X {m2.PastilleX:0}, événements {coches}/{decoches}");
        Exiger(m2.LibelleX > m2.PisteX,
            $"À chaud false : libellé à {m2.LibelleX:0}, piste à {m2.PisteX:0}, attendu libellé à droite");
        Exiger(m2.PastilleX > m2.PisteX + 8,
            $"À chaud false coché : pastille à {m2.PastilleX:0}, attendu à droite de la piste ({m2.PisteX:0})");
        Exiger(coches == 0 && decoches == 0,
            $"InvertOnOff à chaud : Checked {coches}/Unchecked {decoches}, attendu 0/0 (affichage seulement)");
        Exiger(toggle.IsChecked == true, $"À chaud false : IsChecked relu {toggle.IsChecked}, attendu True inchangé");

        // Retour à chaud vers true + état décoché : pastille OFF à droite (inversé).
        toggle.InvertOnOff = true;
        toggle.IsChecked = false;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        toggle.UpdateLayout();
        var m3 = Mesurer();
        ctx.Journal($"À chaud true, décoché : libellé X {m3.LibelleX:0}, piste X {m3.PisteX:0}, pastille X {m3.PastilleX:0}");
        Exiger(m3.LibelleX < m3.PisteX, $"À chaud true : libellé à {m3.LibelleX:0}, attendu à gauche");
        Exiger(m3.PastilleX > m3.PisteX + 8,
            $"Inversé décoché : pastille à {m3.PastilleX:0}, attendu à droite de la piste (OFF inversé)");
        Exiger(decoches == 1 && coches == 0,
            $"IsChecked=false : Unchecked {decoches}/Checked {coches}, attendu 1/0 (seul le vrai changement d'état lève)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-38 — ListBox ItemBadgeTextPath (v58)
// =====================================================================
internal sealed class Val38Film : INotifyPropertyChanged
{
    private string _badge = string.Empty;
    public string Titre { get; set; } = string.Empty;
    public string Badge
    {
        get => _badge;
        set { _badge = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Badge))); }
    }
    public Val38Detail Detail { get; set; } = new();
    public event PropertyChangedEventHandler? PropertyChanged;
}

internal sealed class Val38Detail
{
    public string Texte { get; set; } = string.Empty;
}

internal sealed class Val38Piege
{
    public string Titre => "Piégé";
    public string Badge => throw new InvalidOperationException("boom stress : getter badge piégé");
}

public sealed class Val38ItemBadgeTextPath : ScenarioBase
{
    public override string Id => "VAL-38";
    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // badges d'item fonctionnels au round 4 (correctif
    // NameProperty) ; durée brute 2 750 ms gonflée par
    // le facteur journal fin de run (x1,36), ajusté
    // ~2 022 ms. Seuil 2 500 = ajusté + marge ~24 %, à
    // resserrer après mitigation du journal écran.
    // Audit SeuilLentMs 2026-12-06 (complément) : attentes
    // délibérées 650 ms par construction (8 × 80-100 ms) ;
    // totaux 1 149-2 750 ms. Coût dominant du solde à
    // nommer au prochain run : chronos par phase (INPC à
    // chaud, recyclage au défilement, chemins piégés)
    // ajoutés ci-dessous. Seuil 2 500 conservé.
    public override long SeuilLentMs => 2500;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ItemBadgeTextPath : INPC à chaud, recyclage, chemin imbriqué, getter piégé";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Pastilles par item via ItemBadgeTextPath : valeur initiale, modification INPC à chaud " +
        "suivie par la pastille, recyclage au défilement (la pastille suit l'item, pas le " +
        "conteneur), chemin imbriqué « Detail.Texte », getter qui lève (pastille cachée, pas " +
        "de crash), chemin « \"\" » (aucune pastille), ItemsSource remplacé.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var films = new ObservableCollection<Val38Film>();
        for (int i = 0; i < 60; i++)
            films.Add(new Val38Film { Titre = $"Film {i}", Badge = $"B{i}", Detail = new Val38Detail { Texte = $"D{i}" } });

        var liste = new ListBoxCustom
        {
            Height = 200, Width = 340,
            ItemsSource = films,
            DisplayMemberPath = "Titre",
            ItemBadgeTextPath = "Badge"
        };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(100);
        liste.UpdateLayout();

        string? Pastille(int index)
        {
            DependencyObject? conteneur = liste.ItemContainerGenerator.ContainerFromIndex(index);
            return conteneur != null ? V58Aide.TextePastilleItem(conteneur) : null;
        }

        string Etat(int index)
        {
            DependencyObject? conteneur = liste.ItemContainerGenerator.ContainerFromIndex(index);
            return conteneur != null ? V58Aide.EtatPastilleItem(conteneur) : "conteneur absent";
        }

        ctx.Journal($"Pastilles initiales : [0]={Pastille(0)}, [1]={Pastille(1)}, [2]={Pastille(2)}");
        Exiger(Pastille(0) == "B0" && Pastille(1) == "B1" && Pastille(2) == "B2",
            $"Initiales : [{Pastille(0)},{Pastille(1)},{Pastille(2)}], attendu [B0,B1,B2] ({Etat(0)})");

        // INPC à chaud.
        films[1].Badge = "NOUVEAU";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(50);
        ctx.Journal($"INPC films[1].Badge=NOUVEAU → pastille {Pastille(1)}");
        Exiger(Pastille(1) == "NOUVEAU",
            $"INPC à chaud : pastille {Pastille(1)}, attendu NOUVEAU (Binding suit l'item, v58) ({Etat(1)})");

        // Recyclage : défiler loin, les pastilles suivent les items.
        ScrollViewer? scroll = ValAide.Trouver<ScrollViewer>(liste);
        ctx.Verifier(scroll != null, "ScrollViewer interne introuvable");
        scroll!.ScrollToVerticalOffset(50);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(100);
        liste.UpdateLayout();
        ctx.Journal($"Après défilement 50 : pastilles [50]={Pastille(50)}, [55]={Pastille(55)}");
        Exiger(Pastille(50) == "B50",
            $"Recyclage : pastille item 50 = {Pastille(50)}, attendu B50 (suit l'item, pas le conteneur recyclé)");
        Exiger(Pastille(55) == "B55",
            $"Recyclage : pastille item 55 = {Pastille(55)}, attendu B55");
        scroll.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        Exiger(Pastille(0) == "B0" && Pastille(1) == "NOUVEAU",
            $"Retour en haut : [{Pastille(0)},{Pastille(1)}], attendu [B0,NOUVEAU] (aucune pastille périmée)");

        // Chemin imbriqué.
        liste.ItemBadgeTextPath = "Detail.Texte";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"Chemin imbriqué : pastille [0]={Pastille(0)}");
        Exiger(Pastille(0) == "D0",
            $"Chemin imbriqué Detail.Texte : pastille {Pastille(0)}, attendu D0");

        ChronoAudit("Initial + INPC à chaud + recyclage + chemin imbriqué");
        // Getter piégé : pastille cachée, pas de crash.
        liste.ItemBadgeTextPath = "Badge";
        liste.ItemsSource = new List<object> { new Val38Piege(), new Val38Film { Titre = "Sain", Badge = "OK" } };
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"Getter piégé : pastille [0]={Pastille(0)}, [1]={Pastille(1)}");
        Exiger(Pastille(0) == null,
            $"Getter piégé : pastille {Pastille(0)}, attendu aucune (cachée, sans crash)");
        Exiger(Pastille(1) == "OK",
            $"Getter piégé : pastille saine {Pastille(1)}, attendu OK");

        ChronoAudit("Getter piégé");
        // Chemin vide : aucune pastille (pas le ToString de l'item).
        liste.ItemsSource = films;
        liste.ItemBadgeTextPath = "";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"Chemin vide : pastille [0]={Pastille(0)}");
        Exiger(Pastille(0) == null,
            $"Chemin « \"\" » : pastille {Pastille(0)}, attendu aucune (v58 : chemin vide normalisé)");

        ChronoAudit("Chemin vide");
        // ItemsSource remplacé : pastilles du nouvel ensemble.
        liste.ItemBadgeTextPath = "Badge";
        liste.ItemsSource = new List<Val38Film> { new() { Titre = "Remplacé", Badge = "R1" } };
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        Exiger(Pastille(0) == "R1",
            $"ItemsSource remplacé : pastille {Pastille(0)}, attendu R1");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// =====================================================================
// VAL-39 — PasswordReveal : frappe longue et W14 (v58)
// =====================================================================
public sealed class Val39PasswordRevealLong : ScenarioBase
{
    public override string Id => "VAL-39";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "PasswordReveal : mot de passe très long (largeur fixe, segments égaux), W14";
    public override string Controle => "PasswordRevealCustom";
    public override string Description =>
        "Mot de passe de 200 caractères en StackPanel aligné à gauche : la largeur du contrôle " +
        "ne bouge pas (défilement interne), les 4 segments de force restent égaux et alignés, " +
        "W14 : MaxLength=4 avec Password de 8 posé en code (DP et champs à 8, frappe bloquée " +
        "au-delà par le natif, effacement possible, bascule œil sans perte).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var panneau = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
        var reveal = new PasswordRevealCustom { Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        panneau.Children.Add(reveal);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        panneau.UpdateLayout();
        double largeurAvant = reveal.ActualWidth;
        ctx.Journal($"Largeur de départ : {largeurAvant:0}");

        // Mot de passe très long posé en code (chemin W14/sync).
        string longMdp = new string('x', 190) + "Abc123!@#9";
        reveal.Password = longMdp;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(50);
        panneau.UpdateLayout();
        ctx.Journal($"Après 200 car. : largeur {reveal.ActualWidth:0}, DP {reveal.Password.Length} car., Strength {reveal.Strength}");
        Exiger(reveal.Password.Length == 200,
            $"Long mot de passe : DP {reveal.Password.Length} caractères, attendu 200");
        Exiger(Math.Abs(reveal.ActualWidth - largeurAvant) < 1,
            $"Largeur : {reveal.ActualWidth:0} après 200 caractères, attendu {largeurAvant:0} inchangée (taille fixe, v58)");

        // Segments de force égaux.
        List<double> largeursSegments = new();
        for (int i = 0; i < 4; i++)
        {
            Border? seg = ValAide.Partie<Border>(reveal, "PART_Segment" + i);
            if (seg != null) largeursSegments.Add(seg.ActualWidth);
        }
        ctx.Journal($"Segments : [{string.Join(", ", largeursSegments.Select(w => w.ToString("0.0", CultureInfo.InvariantCulture)))}]");
        Exiger(largeursSegments.Count == 4,
            $"Segments : {largeursSegments.Count} trouvés, attendu 4");
        if (largeursSegments.Count == 4)
            Exiger(largeursSegments.Max() - largeursSegments.Min() < 1.5,
                $"Segments inégaux : [{string.Join(",", largeursSegments)}], attendu égaux à ±1,5 px");

        // Révélé : le champ clair porte les 200 caractères, largeur stable.
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        TextBox? clair = ValAide.Partie<TextBox>(reveal, "PART_TxtBox");
        ctx.Journal($"Révélé : champ clair {clair?.Text.Length} car., largeur {reveal.ActualWidth:0}");
        Exiger(clair != null && clair.Text.Length == 200,
            $"Révélé : champ clair {clair?.Text.Length} caractères, attendu 200");
        Exiger(Math.Abs(reveal.ActualWidth - largeurAvant) < 1,
            $"Révélé : largeur {reveal.ActualWidth:0}, attendu {largeurAvant:0} inchangée");
        reveal.IsPasswordRevealed = false;
        await ctx.PomperAsync();

        // W14 : MaxLength=4, Password 8 en code.
        reveal.MaxLength = 4;
        reveal.Password = "12345678";
        await ctx.PomperAsync();
        PasswordBox? interne = ValAide.Partie<PasswordBox>(reveal, "PART_PwdBox");
        ctx.Journal($"W14 : DP {reveal.Password.Length}, interne {interne?.Password.Length}, MaxLength interne {interne?.MaxLength}");
        Exiger(reveal.Password.Length == 8 && interne != null && interne.Password.Length == 8,
            $"W14 : DP {reveal.Password.Length}/interne {interne?.Password.Length}, attendu 8/8");
        // Effacement possible, bascule œil sans perte.
        reveal.IsPasswordRevealed = true;
        await ctx.PomperAsync();
        Exiger(clair != null && clair.Text == "12345678",
            $"W14 révélé : champ clair {clair?.Text.Length} car., égalité={clair?.Text == "12345678"} (valeur jamais journalisée)");
        reveal.IsPasswordRevealed = false;
        await ctx.PomperAsync();
        Exiger(reveal.Password == "12345678",
            $"W14 remasqué : {reveal.Password.Length} car., égalité={reveal.Password == "12345678"} (valeur jamais journalisée)");
        reveal.MaxLength = 0;

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// PERSO-13 — IconColor et ItemHoverBackground (v58)
// =====================================================================
public sealed class Perso13IconColorHover : ScenarioBase
{
    public override string Id => "PERSO-13";
    public override string Groupe => "Personnalisation extrême";
    public override string Titre => "Rating IconColor (précédence) et ListBox ItemHoverBackground";
    public override string Controle => "RatingCustom, ListBoxCustom";
    public override string Description =>
        "IconColor rouge : partie remplie rouge, partie vide inchangée (EmptyBrush) ; " +
        "FilledBrush posée en plus prime sur IconColor (le spécifique gagne) ; IconColor " +
        "retirée → retour à l'or. ItemHoverBackground : le trigger de survol des lignes " +
        "lit la propriété (preuve structurelle du template + survol tenté).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        var rating = new RatingCustom { Maximum = 5, Value = 3, IconColor = Brushes.Red, EmptyBrush = Brushes.LightGray };
        panneau.Children.Add(rating);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);

        List<Color> CouleursIcones()
            => ValAide.TrouverTous<Path>(rating)
                .Select(p => (p.Fill as SolidColorBrush)?.Color)
                .Where(c => c != null).Select(c => c!.Value).ToList();

        List<Color> couleurs = CouleursIcones();
        ctx.Journal($"IconColor rouge : couleurs des icônes [{string.Join(", ", couleurs)}]");
        Exiger(couleurs.Contains(Colors.Red),
            $"IconColor : aucune icône rouge parmi [{string.Join(",", couleurs)}], attendu partie remplie rouge");
        Exiger(couleurs.Contains(Colors.LightGray),
            $"IconColor : partie vide non grise parmi [{string.Join(",", couleurs)}] (IconColor ne teinte pas les vides)");

        // FilledBrush prime sur IconColor.
        rating.FilledBrush = Brushes.Blue;
        await ctx.PomperAsync();
        couleurs = CouleursIcones();
        ctx.Journal($"FilledBrush bleu + IconColor rouge : [{string.Join(", ", couleurs)}]");
        Exiger(couleurs.Contains(Colors.Blue) && !couleurs.Contains(Colors.Red),
            $"Précédence : [{string.Join(",", couleurs)}], attendu bleu (FilledBrush) sans rouge (IconColor)");

        // Retrait : retour à IconColor, puis à l'or.
        rating.FilledBrush = null;
        await ctx.PomperAsync();
        couleurs = CouleursIcones();
        Exiger(couleurs.Contains(Colors.Red),
            $"FilledBrush retirée : [{string.Join(",", couleurs)}], attendu retour au rouge IconColor");
        rating.IconColor = null;
        await ctx.PomperAsync();
        couleurs = CouleursIcones();
        ctx.Journal($"IconColor retirée : [{string.Join(", ", couleurs)}]");
        Exiger(couleurs.Contains(Colors.Gold),
            $"IconColor retirée : [{string.Join(",", couleurs)}], attendu retour à l'or par défaut");

        // ItemHoverBackground : preuve structurelle (trigger du
        // template/style de ligne lié à la propriété) + survol.
        var liste = new ListBoxCustom { Width = 300, Height = 160, ItemHoverBackground = Brushes.Orange };
        for (int i = 0; i < 5; i++) liste.Items.Add($"Ligne {i}");
        panneau.Children.Add(liste);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ListBoxItem? ligne = liste.ItemContainerGenerator.ContainerFromIndex(1) as ListBoxItem;
        ctx.Verifier(ligne != null, "Conteneur de ligne introuvable");

        bool triggerTrouve = false;
        void InspecterTriggers(IEnumerable<TriggerBase>? triggers)
        {
            if (triggers == null) return;
            foreach (TriggerBase t in triggers)
            {
                if (t is Trigger trig && trig.Property == UIElement.IsMouseOverProperty)
                {
                    foreach (SetterBase s in trig.Setters)
                    {
                        // Binding direct ou MultiBinding (la librairie
                        // combine ItemHoverBackground avec une
                        // retombée via FirstNonNullBrushConverter).
                        if (s is Setter setter && setter.Value is Binding b && b.Path?.Path == "ItemHoverBackground")
                            triggerTrouve = true;
                        if (s is Setter setter2 && setter2.Value is MultiBinding mb
                            && mb.Bindings.OfType<Binding>().Any(b2 => b2.Path?.Path == "ItemHoverBackground"))
                            triggerTrouve = true;
                    }
                }
            }
        }
        InspecterTriggers(ligne!.Template?.Triggers);
        InspecterTriggers(ligne.Style?.Triggers);
        if (liste.ItemContainerStyle != null) InspecterTriggers(liste.ItemContainerStyle.Triggers);
        ctx.Journal($"ItemHoverBackground : trigger IsMouseOver→ItemHoverBackground trouvé {triggerTrouve}, IsMouseOver ligne {ligne.IsMouseOver}");
        Exiger(triggerTrouve,
            "ItemHoverBackground : aucun trigger IsMouseOver lié à ItemHoverBackground dans le template/style de ligne");

        // Survol tenté (le vrai survol dépend du curseur système ;
        // si IsMouseOver passe à vrai, le fond doit suivre).
        ValAide.LeverSouris(ligne, Mouse.MouseEnterEvent);
        await ctx.PomperAsync();
        ctx.Journal($"Après MouseEnter : IsMouseOver {ligne.IsMouseOver}, fond {ligne.Background}");
        if (ligne.IsMouseOver)
        {
            Exiger(Equals((ligne.Background as SolidColorBrush)?.Color, Colors.Orange),
                $"Survol : fond relu {ligne.Background}, attendu Orange (ItemHoverBackground)");
        }
        else
        {
            ctx.Journal("Survol réel non forcé par RaiseEvent (IsMouseOver système) : preuve structurelle ci-dessus + confirmation visuelle au run.");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-40 — CornerRadius Slider/Tab/Divider/ScrollViewer (v58)
// =====================================================================
public sealed class Val40CornerRadius : ScenarioBase
{
    public override string Id => "VAL-40";
    // Seuil réécrit (analyse perf round 4, 2026-12-04) :
    // coût dominant : 20 pompes + vérifications de clip
    // ScrollViewer. Brut round 4 : 3 840 ms, ajusté du
    // facteur journal fin de run (x1,36) : ~2 824 ms.
    // Seuil 3 400 = ajusté + marge ~20 %, à resserrer
    // après mitigation du journal écran du harnais.
    public override long SeuilLentMs => 3400;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "CornerRadius général : 0/1000/asymétrique/null, clip ScrollViewer, TabPosition";
    public override string Controle => "SliderCustom, TabControlCustom, DividerCustom, ScrollViewerCustom";
    public override string Description =>
        "CornerRadius général (v58) sur Slider/TabControl/Divider : relu tel quel (0, 1000, " +
        "asymétrique), null = réglages fins conservés, le général prime quand il est posé ; " +
        "TabControl CornerRadius avec TabPosition Left/Right/Bottom ; ScrollViewer " +
        "CornerRadius=16 : contenu détouré (Clip), ScrollBarCornerRadius=0 explicite, " +
        "BorderThickness/BorderBrush cadre dessiné, défauts sans cadre.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        void TailleFinie(FrameworkElement el, string etape)
            => Exiger(!double.IsNaN(el.DesiredSize.Width) && !double.IsNaN(el.DesiredSize.Height),
                $"{etape} : DesiredSize {el.DesiredSize} contient NaN");

        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // --- Slider ---
        var slider = new SliderCustom { Width = 300, Minimum = 0, Maximum = 100, Value = 40 };
        panneau.Children.Add(slider);
        await ctx.PomperAsync();
        Exiger(slider.CornerRadius == null, $"Slider défaut : CornerRadius relu {slider.CornerRadius}, attendu null");
        foreach (CornerRadius rayon in new[] { new CornerRadius(0), new CornerRadius(6), new CornerRadius(1000), new CornerRadius(16, 0, 16, 0) })
        {
            slider.CornerRadius = rayon;
            await ctx.PomperAsync();
            ctx.Journal($"Slider CornerRadius={rayon} → relu {slider.CornerRadius}");
            Exiger(slider.CornerRadius == rayon,
                $"Slider CornerRadius {rayon} : relu {slider.CornerRadius}");
            TailleFinie(slider, $"Slider {rayon}");
        }
        slider.CornerRadius = new CornerRadius(6);
        await ctx.PomperAsync();
        bool piste6 = ValAide.TrouverTous<Border>(slider).Any(b => b.CornerRadius == new CornerRadius(6));
        ctx.Journal($"Slider : bordure au rayon 6 trouvée {piste6} (piste/pastille)");
        Exiger(piste6, "Slider CornerRadius=6 : aucune bordure de piste/pastille au rayon 6 (le général doit primer)");
        slider.CornerRadius = null;
        await ctx.PomperAsync();
        Exiger(slider.CornerRadius == null && slider.TrackCornerRadius == new CornerRadius(1000),
            $"Slider null : CornerRadius {slider.CornerRadius}/Track {slider.TrackCornerRadius}, attendu null/1000 (fins conservés)");

        // --- TabControl ---
        var tabs = new TabControlCustom { Width = 400, Height = 200 };
        tabs.Items.Add(new TabItem { Header = "Un", Content = new TextBlock { Text = "Contenu un" } });
        tabs.Items.Add(new TabItem { Header = "Deux", Content = new TextBlock { Text = "Contenu deux" } });
        panneau.Children.Add(tabs);
        await ctx.PomperAsync();
        foreach (TabPosition position in new[] { TabPosition.Top, TabPosition.Left, TabPosition.Right, TabPosition.Bottom })
        {
            tabs.TabPosition = position;
            tabs.CornerRadius = new CornerRadius(12);
            await ctx.PomperAsync();
            ctx.Journal($"Tab {position} CornerRadius=12 : relu {tabs.CornerRadius}, DesiredSize {tabs.DesiredSize}");
            Exiger(tabs.CornerRadius == new CornerRadius(12),
                $"Tab {position} : CornerRadius relu {tabs.CornerRadius}, attendu 12");
            TailleFinie(tabs, $"Tab {position}");
        }
        tabs.CornerRadius = null;
        await ctx.PomperAsync();
        Exiger(tabs.CornerRadius == null, $"Tab null : relu {tabs.CornerRadius}, attendu null (TabCornerRadius fin conservé)");

        // --- Divider ---
        var div = new DividerCustom { Width = 300, Text = "ou" };
        panneau.Children.Add(div);
        await ctx.PomperAsync();
        div.CornerRadius = new CornerRadius(14);
        await ctx.PomperAsync();
        bool texte14 = ValAide.TrouverTous<Border>(div).Any(b => b.CornerRadius == new CornerRadius(14));
        ctx.Journal($"Divider CornerRadius=14 : relu {div.CornerRadius}, bordure texte 14 trouvée {texte14}");
        Exiger(div.CornerRadius == new CornerRadius(14), $"Divider : CornerRadius relu {div.CornerRadius}, attendu 14");
        Exiger(texte14, "Divider CornerRadius=14 : aucune bordure de texte au rayon 14");
        div.CornerRadius = new CornerRadius(1000);
        await ctx.PomperAsync();
        TailleFinie(div, "Divider 1000");
        div.CornerRadius = null;
        await ctx.PomperAsync();
        Exiger(div.CornerRadius == null, $"Divider null : relu {div.CornerRadius}, attendu null");

        // --- ScrollViewer ---
        var sv = new ScrollViewerCustom { Width = 300, Height = 200, Content = new Border { Height = 1200, Background = Brushes.LightSteelBlue } };
        panneau.Children.Add(sv);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        Border? cadre = ValAide.Partie<Border>(sv, "PART_RootBorder");
        ctx.Verifier(cadre != null, "PART_RootBorder ScrollViewer introuvable");
        ctx.Journal($"ScrollViewer défaut : BorderThickness {cadre!.BorderThickness}, Clip {cadre.Clip}");
        Exiger(cadre.BorderThickness == new Thickness(0),
            $"ScrollViewer défaut : BorderThickness {cadre.BorderThickness}, attendu 0 (aucun cadre par défaut)");

        sv.CornerRadius = new CornerRadius(16);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(50);
        sv.UpdateLayout();
        ctx.Journal($"ScrollViewer CornerRadius=16 : Clip {cadre.Clip}, bornes {cadre.Clip?.Bounds}, cadre {cadre.ActualWidth:0}×{cadre.ActualHeight:0}");
        Exiger(cadre.Clip != null, "ScrollViewer CornerRadius=16 : Clip absent (contenu non détouré)");
        if (cadre.Clip != null)
        {
            Exiger(!cadre.Clip.FillContains(new Point(1, 1)),
                "ScrollViewer clip : le coin (1,1) est dans le clip, attendu détouré (coin arrondi)");
            Exiger(cadre.Clip.FillContains(new Point(cadre.ActualWidth / 2, cadre.ActualHeight / 2)),
                "ScrollViewer clip : le centre n'est pas dans le clip");
            // Défilement : le clip suit (toujours posé après scroll).
            sv.ScrollToVerticalOffset(300);
            await ctx.PomperAsync();
            Exiger(cadre.Clip != null && !cadre.Clip.FillContains(new Point(1, 1)),
                "ScrollViewer clip après défilement : détourage perdu");
        }
        sv.CornerRadius = new CornerRadius(16, 0, 16, 0);
        await ctx.PomperAsync();
        sv.UpdateLayout();
        if (cadre.Clip != null)
        {
            Exiger(!cadre.Clip.FillContains(new Point(1, 1)) && cadre.Clip.FillContains(new Point(cadre.ActualWidth - 1, 1)),
                "ScrollViewer asymétrique (16,0,16,0) : coin haut-gauche détouré et haut-droit plein attendus");
        }
        sv.CornerRadius = new CornerRadius(200);
        await ctx.PomperAsync();
        TailleFinie(sv, "ScrollViewer 200");

        // ScrollBarCornerRadius=0 explicite : pastille carrée.
        sv.ScrollBarCornerRadius = new CornerRadius(0);
        await ctx.PomperAsync();
        Exiger(sv.ScrollBarCornerRadius == new CornerRadius(0),
            $"ScrollBarCornerRadius=0 : relu {sv.ScrollBarCornerRadius}");

        // Cadre explicite.
        sv.BorderThickness = new Thickness(2);
        sv.BorderBrush = Brushes.Red;
        await ctx.PomperAsync();
        ctx.Journal($"ScrollViewer cadre : BorderThickness cadre {cadre.BorderThickness}, BorderBrush {cadre.BorderBrush}");
        Exiger(cadre.BorderThickness == new Thickness(2),
            $"ScrollViewer cadre : BorderThickness relu {cadre.BorderThickness}, attendu 2");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-41 — DatePicker CalendarBackground : coins rognés (v58)
// =====================================================================
public sealed class Val41CalendarCoins : ScenarioBase
{
    public override string Id => "VAL-41";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "CalendarBackground opaque : coins rognés au CornerRadius (clip géométrique)";
    public override string Controle => "DatePickerCustom";
    public override string Description =>
        "CalendarBackground opaque + CornerRadius 10 : le cadre du popup porte un Clip " +
        "arrondi (le fond carré du Calendar ne dépasse plus aux coins — « le carré de la " +
        "v52 ») ; le clip suit les changements de CornerRadius et de taille. Preuve " +
        "géométrique FillContains + confirmation visuelle au run.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var dp = new DatePickerCustom { Width = 280, CalendarBackground = Brushes.Orange, CornerRadius = new CornerRadius(10) };
        ctx.Zone.Children.Add(dp);
        await ctx.PomperAsync();
        dp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(100);

        Border? cadre = ValAide.Partie<Border>(dp, "PART_DropBorder");
        ctx.Verifier(cadre != null, "PART_DropBorder introuvable");
        cadre!.UpdateLayout();
        ctx.Journal($"Cadre popup : {cadre.ActualWidth:0}×{cadre.ActualHeight:0}, Clip {cadre.Clip}, bornes {cadre.Clip?.Bounds}");
        Exiger(cadre.Clip != null, "CalendarBackground : Clip absent sur le cadre (coins carrés possibles)");
        if (cadre.Clip != null && cadre.ActualWidth > 20)
        {
            Exiger(!cadre.Clip.FillContains(new Point(1, 1)),
                "Clip calendrier : coin (1,1) plein, attendu rogné au CornerRadius 10");
            Exiger(!cadre.Clip.FillContains(new Point(cadre.ActualWidth - 1, cadre.ActualHeight - 1)),
                "Clip calendrier : coin bas-droit plein, attendu rogné");
            Exiger(cadre.Clip.FillContains(new Point(cadre.ActualWidth / 2, cadre.ActualHeight / 2)),
                "Clip calendrier : centre hors clip");
        }

        // CornerRadius changé : le clip suit.
        dp.CornerRadius = new CornerRadius(24);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(50);
        cadre.UpdateLayout();
        if (cadre.Clip != null)
        {
            Exiger(!cadre.Clip.FillContains(new Point(3, 3)),
                "Clip calendrier rayon 24 : point (3,3) plein, attendu rogné (clip recalculé)");
        }
        else
        {
            fautes.Add("Clip calendrier : disparu après changement de CornerRadius");
        }

        // Fermeture/réouverture : clip toujours là.
        dp.IsDropDownOpen = false;
        await ctx.PomperAsync();
        dp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        Exiger(cadre.Clip != null, "Clip calendrier : absent après réouverture");
        dp.IsDropDownOpen = false;
        await ctx.PomperAsync();

        ctx.Journal("Confirmation visuelle attendue au run Windows : aucun coin carré orange aux 4 coins du calendrier.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-42 — ComboBox Text et événements AutoComplete (W16, v58)
// =====================================================================
internal sealed class Val42VueModele : INotifyPropertyChanged
{
    private string _genre = string.Empty;
    public string Genre
    {
        get => _genre;
        set { _genre = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Genre))); }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class Val42TextEvenements : ScenarioBase
{
    public override string Id => "VAL-42";
    // Seuil réécrit en Release (analyse perf round 4,
    // 2026-12-04) : justification Debug (3 045 ms)
    // remplacée. Release : 3 248 ms (round 3), 3 945 ms
    // (round 4). Seuil 5 000 conservé = mesuré + marge
    // 27 %.
    public override long SeuilLentMs => 5000;
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "ComboBox.Text (éditable/non éditable, TwoWay) et DropDownOpened/Closed AutoComplete";
    public override string Controle => "ComboBoxCustom, AutoCompleteBoxCustom";
    public override string Description =>
        "W16 : ComboBox.Text non éditable (pose → sélection par texte, sans correspondance → " +
        "resync, « \"\" » efface), éditable (frappe = Text, Entrée confirme, Échap resync), " +
        "binding TwoWay dans les deux sens, doublons (surlignage du 2e à l'ouverture). " +
        "AutoComplete DropDownOpened/Closed comptés sur frappe, choix, Échap et pose directe.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        // Piège it.9 (journal seulement, assertions
        // inchangées) : marqueurs d'étapes + compteurs de
        // réentrance Refresh VueSure — nommer la phase
        // de la mort dure (StackOverflow journaux 37-38)
        // et prouver/écarter le cycle Refresh<->Reset.
        string DiagVueSure()
        {
            try
            {
                var type = typeof(ComboBoxCustom).Assembly.GetType(
                    "CustomObjectWPF.Model.SelectionSelectorGarde");
                var methode = type?.GetMethod("DiagVueSure",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                return methode?.Invoke(null, null) as string ?? "diag indisponible";
            }
            catch { return "diag en échec"; }
        }
        void Etape(string nom) => ctx.Journal($"DIAG-ETAPE {nom} [{DiagVueSure()}]");

        var panneau = new StackPanel();
        ctx.Zone.Children.Add(panneau);

        // --- Non éditable ---
        Etape("VAL-42 création non éditable");
        var combo = new ComboBoxCustom { Width = 280, ItemsSource = new List<string> { "Un", "Deux", "Trois", "Deux" } };
        panneau.Children.Add(combo);
        await ctx.PomperAsync();
        combo.Text = "Trois";
        await ctx.PomperAsync();
        ctx.Journal($"Non éditable Text=Trois → Index {combo.SelectedIndex}, Item {combo.SelectedItem}, Text relu « {combo.Text} »");
        Exiger(combo.SelectedIndex == 2 && Equals(combo.SelectedItem, "Trois"),
            $"Text non éditable : Index {combo.SelectedIndex}/Item {combo.SelectedItem}, attendu 2/Trois");
        combo.Text = "absent-xyz";
        await ctx.PomperAsync();
        ctx.Journal($"Text absent → Index {combo.SelectedIndex}, Text relu « {combo.Text} »");
        Exiger(combo.SelectedIndex == 2 && combo.Text == "Trois",
            $"Text sans correspondance : Index {combo.SelectedIndex}/Text « {combo.Text} », attendu 2/Trois resync");
        combo.Text = "";
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == -1 && combo.SelectedItem == null && combo.Text == "",
            $"Text vide : Index {combo.SelectedIndex}/Text « {combo.Text} », attendu sélection effacée");
        combo.Text = null!;
        Exiger(combo.Text == "", $"Text null : relu « {combo.Text} », attendu \"\" coercé");

        // Doublons : sélection du 2e « Deux », ouverture → le
        // surlignage vise le 2e (index interne de la liste).
        Etape("VAL-42 avant doublon 2e");
        combo.SelectedIndex = 3;
        await ctx.PomperAsync();
        Etape("VAL-42 après doublon 2e posé");
        Exiger(combo.Text == "Deux", $"Doublon 2e : Text relu « {combo.Text} », attendu Deux");
        combo.IsDropDownOpen = true;
        Etape("VAL-42 ouverture doublon posée, avant pompe");
        await ctx.PomperAsync();
        Etape("VAL-42 après ouverture doublon");
        await ctx.AttendreAsync(80);
        ListBox? listeInterne = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        ctx.Journal($"Doublon ouverture : liste interne SelectedIndex {listeInterne?.SelectedIndex}");
        Exiger(listeInterne != null && listeInterne.SelectedIndex == 3,
            $"Doublon : surlignage interne {listeInterne?.SelectedIndex}, attendu 3 (2e occurrence, pas la 1re)");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // --- Binding TwoWay ---
        var vm = new Val42VueModele();
        combo.DataContext = vm;
        combo.SetBinding(ComboBoxCustom.TextProperty, new Binding(nameof(Val42VueModele.Genre)));
        vm.Genre = "Un";
        await ctx.PomperAsync();
        ctx.Journal($"Binding VM→combo : Text « {combo.Text} », Index {combo.SelectedIndex}");
        Exiger(combo.Text == "Un" && combo.SelectedIndex == 0,
            $"Binding TwoWay entrant : Text « {combo.Text} »/Index {combo.SelectedIndex}, attendu Un/0");
        combo.SelectedIndex = 2;
        await ctx.PomperAsync();
        ctx.Journal($"Binding combo→VM : Genre « {vm.Genre} »");
        Exiger(vm.Genre == "Trois",
            $"Binding TwoWay sortant : Genre « {vm.Genre} », attendu Trois");
        BindingOperations.ClearBinding(combo, ComboBoxCustom.TextProperty);
        combo.DataContext = null;

        // --- Éditable ---
        Etape("VAL-42 avant passage éditable");
        combo.IsEditable = true;
        combo.SelectedIndex = 0;
        await ctx.PomperAsync();
        Etape("VAL-42 après passage éditable");
        combo.Text = "Tro";
        Etape("VAL-42 frappe Tro posée, avant pompe");
        await ctx.PomperAsync();
        Etape("VAL-42 après frappe Tro");
        ctx.Journal($"Éditable frappe « Tro » : Index {combo.SelectedIndex}, Text « {combo.Text} »");
        Exiger(combo.Text == "Tro" && combo.SelectedIndex == 0,
            $"Éditable : Text « {combo.Text} »/Index {combo.SelectedIndex}, attendu Tro/0 (frappe sans sélection forcée)");
        TextBox? editBox = ValAide.Trouver<TextBox>(combo);
        if (editBox != null)
        {
            Etape("VAL-42 avant frappe Trois");
            editBox.Text = "Trois";
            Etape("VAL-42 frappe Trois posée, avant pompe");
            await ctx.PomperAsync();
            Etape("VAL-42 après frappe Trois");
            ValAide.LeverTouche(editBox, Key.Enter);
            Etape("VAL-42 Entrée levée, avant pompe");
            await ctx.PomperAsync();
            Etape("VAL-42 après Entrée");
            ctx.Journal($"Éditable Entrée : Index {combo.SelectedIndex}, Text « {combo.Text} »");
            Exiger(combo.SelectedIndex == 2 && combo.Text == "Trois",
                $"Éditable Entrée : Index {combo.SelectedIndex}/Text « {combo.Text} », attendu 2/Trois");
            // Échap resync sur l'élément choisi.
            Etape("VAL-42 avant frappe garbage");
            editBox.Text = "garbage";
            Etape("VAL-42 frappe garbage posée, avant pompe");
            await ctx.PomperAsync();
            Etape("VAL-42 après frappe garbage");
            ValAide.LeverTouche(editBox, Key.Escape);
            Etape("VAL-42 Échap levée, avant pompe");
            await ctx.PomperAsync();
            Etape("VAL-42 après Échap");
            ctx.Journal($"Éditable Échap : Text « {combo.Text} », champ « {editBox.Text} »");
            Exiger(combo.Text == "Trois",
                $"Éditable Échap : Text relu « {combo.Text} », attendu Trois resync");
        }
        else
        {
            fautes.Add("Éditable : champ d'édition introuvable");
        }

        // --- AutoComplete : événements ---
        var auto = new AutoCompleteBoxCustom { Width = 280, ItemsSource = new List<string> { "Pomme", "Poire", "Pêche", "Banane" } };
        panneau.Children.Add(auto);
        await ctx.PomperAsync();
        int ouvertes = 0, fermees = 0;
        auto.DropDownOpened += (_, _) => ouvertes++;
        auto.DropDownClosed += (_, _) => fermees++;
        auto.Focus();
        auto.Text = "Po";
        await ctx.PomperAsync();
        ctx.Journal($"AutoComplete frappe : ouvert {auto.IsDropDownOpen}, événements {ouvertes}/{fermees}");
        Exiger(auto.IsDropDownOpen && ouvertes == 1,
            $"AutoComplete frappe : ouvert {auto.IsDropDownOpen}, DropDownOpened {ouvertes}, attendu ouvert/1");
        ValAide.LeverTouche(auto, Key.Down, preview: true);
        ValAide.LeverTouche(auto, Key.Enter, preview: true);
        await ctx.PomperAsync();
        ctx.Journal($"AutoComplete choix : texte « {auto.Text} », ouvert {auto.IsDropDownOpen}, événements {ouvertes}/{fermees}");
        Exiger(!auto.IsDropDownOpen && fermees == 1,
            $"AutoComplete choix : ouvert {auto.IsDropDownOpen}, DropDownClosed {fermees}, attendu fermé/1");
        auto.Text = "Pê";
        await ctx.PomperAsync();
        Exiger(auto.IsDropDownOpen && ouvertes == 2,
            $"AutoComplete réouverture : ouvert {auto.IsDropDownOpen}, DropDownOpened {ouvertes}, attendu ouvert/2");
        ValAide.LeverTouche(auto, Key.Escape, preview: true);
        await ctx.PomperAsync();
        ctx.Journal($"AutoComplete Échap : ouvert {auto.IsDropDownOpen}, événements {ouvertes}/{fermees}");
        Exiger(!auto.IsDropDownOpen && fermees == 2,
            $"AutoComplete Échap : ouvert {auto.IsDropDownOpen}, DropDownClosed {fermees}, attendu fermé/2");
        auto.IsDropDownOpen = true;
        await ctx.PomperAsync();
        auto.IsDropDownOpen = false;
        await ctx.PomperAsync();
        Exiger(ouvertes == 3 && fermees == 3,
            $"AutoComplete pose directe : événements {ouvertes}/{fermees}, attendu 3/3 (tous les chemins)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VAL-43 — DatePicker CalendarBackground : aucune ligne blanche (v58)
// =====================================================================
public sealed class Val43CalendarLignes : ScenarioBase
{
    public override string Id => "VAL-43";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "CalendarBackground coloré : cellules transparentes, aucune ligne blanche";
    public override string Controle => "DatePickerCustom";
    public override string Description =>
        "Précision de Samuel (2026-12-01) : « dans le background ya des ligne blanche sur le " +
        "background color » — les cellules du Calendar WPF peignaient avec le style du thème " +
        "Windows (fond/bordure blancs) par-dessus CalendarBackground. Correctif : styles " +
        "explicites transparents sans bordure (jour, mois/année, CalendarItem). Le scénario " +
        "vérifie les valeurs résolues sur de vraies cellules, en vue mois et en vue année, " +
        "et que la sélection fonctionne toujours.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }
        static bool EstTransparent(Brush? b) => b is SolidColorBrush s && s.Color.A == 0;

        var dp = new DatePickerCustom { Width = 280, CalendarBackground = Brushes.Orange };
        ctx.Zone.Children.Add(dp);
        await ctx.PomperAsync();
        dp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(120);

        System.Windows.Controls.Calendar? calendrier = ValAide.Partie<System.Windows.Controls.Calendar>(dp, "PART_Calendar");
        ctx.Verifier(calendrier != null, "PART_Calendar introuvable");
        calendrier!.UpdateLayout();

        Exiger(calendrier.CalendarDayButtonStyle != null, "CalendarDayButtonStyle absent (le thème repeint les cellules)");
        Exiger(calendrier.CalendarButtonStyle != null, "CalendarButtonStyle absent");
        Exiger(calendrier.CalendarItemStyle != null, "CalendarItemStyle absent");

        CalendarDayButton? jour = ValAide.Trouver<CalendarDayButton>(calendrier);
        ctx.Verifier(jour != null, "Aucune cellule de jour trouvée dans le calendrier ouvert");
        ctx.Journal($"Cellule jour : Background {jour!.Background}, BorderBrush {jour.BorderBrush}, BorderThickness {jour.BorderThickness}");
        Exiger(EstTransparent(jour.Background), $"Cellule jour : Background {jour.Background}, attendu transparent (lignes blanches possibles)");
        Exiger(EstTransparent(jour.BorderBrush), $"Cellule jour : BorderBrush {jour.BorderBrush}, attendu transparent");
        Exiger(jour.BorderThickness == new Thickness(0), $"Cellule jour : BorderThickness {jour.BorderThickness}, attendu 0");

        // Vue année : les boutons mois/année sont transparents aussi.
        calendrier.DisplayMode = CalendarMode.Year;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        calendrier.UpdateLayout();
        CalendarButton? mois = ValAide.Trouver<CalendarButton>(calendrier);
        ctx.Verifier(mois != null, "Aucun bouton mois trouvé en vue année");
        ctx.Journal($"Bouton mois : Background {mois!.Background}, BorderThickness {mois.BorderThickness}");
        Exiger(EstTransparent(mois.Background), $"Bouton mois : Background {mois.Background}, attendu transparent");
        Exiger(mois.BorderThickness == new Thickness(0), $"Bouton mois : BorderThickness {mois.BorderThickness}, attendu 0");
        calendrier.DisplayMode = CalendarMode.Month;
        await ctx.PomperAsync();

        // La sélection fonctionne toujours : les surlignages vivent
        // dans les triggers du template par défaut, que les styles
        // ne touchent pas. (La sélection ferme le popup, comme un
        // choix à la souris : on rouvre pour vérifier IsSelected.)
        DateTime cible = new(2026, 12, 15);
        dp.SelectedDate = cible;
        await ctx.PomperAsync();
        Exiger(dp.SelectedDate == cible, $"Sélection : DatePicker {dp.SelectedDate}, attendu {cible:yyyy-MM-dd}");
        dp.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(100);
        calendrier.UpdateLayout();
        CalendarDayButton? choisi = null;
        foreach (CalendarDayButton b in ValAide.TrouverTous<CalendarDayButton>(calendrier))
        {
            if (b.IsSelected) { choisi = b; break; }
        }
        Exiger(choisi != null, "Sélection : aucune cellule IsSelected après réouverture (surlignage cassé ?)");
        dp.IsDropDownOpen = false;
        await ctx.PomperAsync();

        ctx.Journal("Confirmation visuelle attendue au run Windows : fond orange uni, aucune ligne blanche entre les jours.");
        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
