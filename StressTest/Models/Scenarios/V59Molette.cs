using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 — décisions 17 et 18 (approuvées Samuel 2026-12-06).
// VAL-63 : molette ComboBox fermé + focusé = parité native, prouvée
//          contre un ComboBox WPF témoin côte à côte (mêmes gestes
//          synthétiques, mêmes sélections résultantes).
// VAL-64 : WheelScrollEnabled (nouvelle DP, défaut vrai) — faux =
//          notre interception tunnel ne fait rien, le comportement
//          natif de base s'applique en bulle ; vrai = arbitrage
//          actuel. Discrimination tunnel/bulle par levées séparées
//          (Preview seul puis bulle seule), bascule runtime,
//          Delta = 0, Shift+molette réel (SendInput).
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + relecture ; le run de Samuel est la preuve
// d'exécution.
// =====================================================================

/// <summary>Aides molette des scénarios décisions 17/18 : gestes
/// complets ou séparés (tunnel seul / bulle seule), focus ComboBox,
/// item hostile.</summary>
internal static class MoletteAide
{
    /// <summary>Geste complet Preview -> bulle, mêmes args (patron
    /// V58Aide.LeverMolettePreview) ; retourne les args pour lire
    /// Handled après le geste.</summary>
    public static MouseWheelEventArgs LeverGeste(UIElement cible, int delta)
    {
        var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, delta)
        {
            RoutedEvent = Mouse.PreviewMouseWheelEvent
        };
        cible.RaiseEvent(args);
        args.RoutedEvent = Mouse.MouseWheelEvent;
        cible.RaiseEvent(args);
        return args;
    }

    /// <summary>Tunnel seul (PreviewMouseWheel, args frais) : prouve
    /// si notre arbitrage tunnel défile sans la bulle.</summary>
    public static MouseWheelEventArgs LeverPreviewSeul(UIElement cible, int delta)
    {
        var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, delta)
        {
            RoutedEvent = Mouse.PreviewMouseWheelEvent
        };
        cible.RaiseEvent(args);
        return args;
    }

    /// <summary>Bulle seule (MouseWheel, args frais) : prouve le
    /// comportement natif de base sans notre tunnel.</summary>
    public static MouseWheelEventArgs LeverBulleSeule(UIElement cible, int delta)
    {
        var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, delta)
        {
            RoutedEvent = Mouse.MouseWheelEvent
        };
        cible.RaiseEvent(args);
        return args;
    }

    /// <summary>Focus clavier dans un ComboBoxCustom : bouton du
    /// champ d'abord (arrêt Tab réel), repli Focus() du contrôle.</summary>
    public static bool FocaliserCombo(ComboBoxCustom combo)
    {
        Button? bouton = ValAide.Partie<Button>(combo, "PART_FieldButton");
        bouton?.Focus();
        if (!combo.IsKeyboardFocusWithin) combo.Focus();
        return combo.IsKeyboardFocusWithin;
    }

    /// <summary>Item hostile : Equals/GetHashCode/ToString lèvent —
    /// la sélection par index ne doit jamais les appeler.</summary>
    public sealed class ObjetHostileMolette
    {
        public override int GetHashCode() => throw new InvalidOperationException("GetHashCode hostile");
        public override bool Equals(object? obj) => throw new InvalidOperationException("Equals hostile");
        public override string ToString() => throw new InvalidOperationException("ToString hostile");
    }
}

// =====================================================================
// VAL-63 — Molette ComboBox fermé + focusé : parité témoin natif
// (décision 17)
// =====================================================================
public sealed class Val63ComboMoletteParite : ScenarioBase
{
    public override string Id => "VAL-63";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "Molette ComboBox fermé + focusé : parité avec le ComboBox WPF témoin";
    public override string Controle => "ComboBoxCustom, ScrollViewerCustom";
    public override string Description =>
        "Décision 17 : un ComboBoxCustom et un ComboBox WPF natif côte à côte dans une page " +
        "défilante reçoivent les mêmes gestes molette synthétiques et doivent produire les mêmes " +
        "sélections : fermé + focusé (bas = suivant, haut = précédent, borné sans rebouclage, " +
        "page immobile bornes incluses), sans sélection (bas = premier, haut = rien), non focusé " +
        "(sélection inchangée, page défile), ouvert (sélection inchangée, liste défile, page " +
        "immobile), éditable focusé dans le champ, désactivé, source vide, items hostiles " +
        "(sélection par index). Delta = 0 : déviation documentée — le natif choisit le précédent " +
        "(branche « sinon » de ComboBox.OnMouseWheel), la librairie ne change rien (VAL-34) ; " +
        "le témoin le journalise sans faire échouer le scénario.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Nouveau scénario : seuil sans mesure. Coût dominant attendu
    // au premier run : ouvertures de popups + layouts des listes
    // virtualisées répétées sur deux combos — chronos par phase
    // journalisés ci-dessous pour le nommer.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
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

        var page = new ScrollViewerCustom { Height = 320, Width = 560 };
        var contenu = new StackPanel();
        page.Content = contenu;
        ctx.Zone.Children.Add(page);

        string[] choix = Enumerable.Range(0, 30).Select(i => $"Choix {i}").ToArray();
        var combo = new ComboBoxCustom { Width = 250, ItemsSource = choix };
        var natif = new ComboBox { Width = 250, ItemsSource = choix };
        var boutonNeutre = new ButtonCustom { Content = "Focus neutre", Width = 160 };
        contenu.Children.Add(combo);
        contenu.Children.Add(natif);
        contenu.Children.Add(boutonNeutre);
        contenu.Children.Add(new Border { Height = 3000, Background = Brushes.LightGray });
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        page.UpdateLayout();

        async Task PoserEtFocaliserAsync(int index)
        {
            combo.SelectedIndex = index;
            natif.SelectedIndex = index;
            page.ScrollToVerticalOffset(0);
            await ctx.PomperAsync();
        }

        async Task ComparerFermeFocusAsync(int indexDepart, int delta, string cas)
        {
            await PoserEtFocaliserAsync(indexDepart);
            Exiger(MoletteAide.FocaliserCombo(combo), $"{cas} : focus ComboBoxCustom impossible");
            await ctx.PomperAsync();
            var argsCustom = MoletteAide.LeverGeste(combo, delta);
            await ctx.PomperAsync();
            int indexCustom = combo.SelectedIndex;
            double pageCustom = page.VerticalOffset;

            await PoserEtFocaliserAsync(indexDepart);
            natif.Focus();
            await ctx.PomperAsync();
            Exiger(natif.IsKeyboardFocusWithin, $"{cas} : focus ComboBox natif impossible");
            var argsNatif = MoletteAide.LeverGeste(natif, delta);
            await ctx.PomperAsync();

            ctx.Journal($"{cas} : custom index {indexCustom} (page {pageCustom:0.0}, handled {argsCustom.Handled}) ; natif index {natif.SelectedIndex} (page {page.VerticalOffset:0.0}, handled {argsNatif.Handled})");
            Exiger(indexCustom == natif.SelectedIndex,
                $"{cas} : index custom {indexCustom}, attendu parité natif {natif.SelectedIndex}");
            Exiger(pageCustom == 0 && page.VerticalOffset == 0,
                $"{cas} : la page a défilé (custom {pageCustom:0.0}, natif {page.VerticalOffset:0.0}), attendu immobile (le natif avale, bornes incluses)");
            Exiger(argsCustom.Handled && argsNatif.Handled,
                $"{cas} : Handled custom {argsCustom.Handled} / natif {argsNatif.Handled}, attendu vrai des deux côtés");
        }

        ChronoAudit("Préparation (page + 2 combos)");
        await ComparerFermeFocusAsync(5, -120, "Fermé+focusé bas (5 -> 6)");
        await ComparerFermeFocusAsync(5, 120, "Fermé+focusé haut (5 -> 4)");
        await ComparerFermeFocusAsync(0, 120, "Borne haute (0, haut)");
        await ComparerFermeFocusAsync(29, -120, "Borne basse (29, bas)");
        await ComparerFermeFocusAsync(-1, -120, "Sans sélection, bas (-1 -> 0)");
        await ComparerFermeFocusAsync(-1, 120, "Sans sélection, haut (-1 -> -1)");
        await ComparerFermeFocusAsync(5, -1, "Delta fin -1 (haute résolution)");
        ChronoAudit("Fermé+focusé : sens, bornes, sans sélection");

        // Non focusé : sélection inchangée, la page défile (les deux).
        await PoserEtFocaliserAsync(5);
        boutonNeutre.Focus();
        await ctx.PomperAsync();
        Exiger(!combo.IsKeyboardFocusWithin && !natif.IsKeyboardFocusWithin,
            "Non focusé : un combo garde le focus, préparation fautive");
        MoletteAide.LeverGeste(combo, -120);
        await ctx.PomperAsync();
        ctx.Journal($"Non focusé custom : index {combo.SelectedIndex}, page {page.VerticalOffset:0.0}");
        Exiger(combo.SelectedIndex == 5, $"Non focusé custom : index {combo.SelectedIndex}, attendu 5 inchangé");
        Exiger(page.VerticalOffset > 0, $"Non focusé custom : page {page.VerticalOffset:0.0}, attendu > 0 (la page défile)");
        page.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        MoletteAide.LeverGeste(natif, -120);
        await ctx.PomperAsync();
        ctx.Journal($"Non focusé natif : index {natif.SelectedIndex}, page {page.VerticalOffset:0.0}");
        Exiger(natif.SelectedIndex == 5, $"Non focusé natif : index {natif.SelectedIndex}, attendu 5 inchangé");
        Exiger(page.VerticalOffset > 0, $"Non focusé natif : page {page.VerticalOffset:0.0}, attendu > 0 (la page défile)");
        ChronoAudit("Non focusé");

        // Delta = 0 : déviation documentée (voir Description).
        await PoserEtFocaliserAsync(5);
        Exiger(MoletteAide.FocaliserCombo(combo), "Delta=0 : focus ComboBoxCustom impossible");
        await ctx.PomperAsync();
        var argsZero = MoletteAide.LeverGeste(combo, 0);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 5, $"Delta=0 custom : index {combo.SelectedIndex}, attendu 5 (Delta 0 ne change rien, VAL-34)");
        Exiger(argsZero.Handled, "Delta=0 custom : Handled faux, attendu vrai (focus dans le contrôle, parité natif)");
        Exiger(page.VerticalOffset == 0, $"Delta=0 custom : page {page.VerticalOffset:0.0}, attendu 0");
        await PoserEtFocaliserAsync(5);
        natif.Focus();
        await ctx.PomperAsync();
        MoletteAide.LeverGeste(natif, 0);
        await ctx.PomperAsync();
        ctx.Journal($"Delta=0 témoin natif : index {natif.SelectedIndex} (déviation documentée : le natif choisit le précédent, la librairie ne change rien)");
        ChronoAudit("Delta=0");

        // Ouvert : sélection inchangée, la liste défile, page immobile.
        int lignesParCran = SystemParameters.WheelScrollLines;
        if (lignesParCran <= 0) lignesParCran = 3;
        await PoserEtFocaliserAsync(5);
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ListBox? listeCombo = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        ScrollViewer? scrollCombo = listeCombo != null ? ValAide.Trouver<ScrollViewer>(listeCombo) : null;
        if (listeCombo != null && scrollCombo != null)
        {
            ListBoxItem? itemCombo = listeCombo.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
            MoletteAide.LeverGeste(itemCombo ?? (UIElement)listeCombo, -120);
            await ctx.PomperAsync();
            ctx.Journal($"Ouvert custom : liste offset {scrollCombo.VerticalOffset:0.0}, index {combo.SelectedIndex}, page {page.VerticalOffset:0.0}");
            Exiger(scrollCombo.VerticalOffset > 0, $"Ouvert custom : offset liste {scrollCombo.VerticalOffset:0.0}, attendu > 0");
            Exiger(combo.SelectedIndex == 5, $"Ouvert custom : index {combo.SelectedIndex}, attendu 5 inchangé");
            Exiger(page.VerticalOffset == 0, $"Ouvert custom : page {page.VerticalOffset:0.0}, attendu 0");
        }
        else fautes.Add("Ouvert custom : liste interne ou son ScrollViewer introuvable");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();

        natif.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        var popupNatif = natif.Template?.FindName("PART_Popup", natif) as Popup;
        ScrollViewer? scrollNatif = popupNatif?.Child != null ? ValAide.Trouver<ScrollViewer>(popupNatif.Child) : null;
        if (scrollNatif != null)
        {
            var itemNatif = natif.ItemContainerGenerator.ContainerFromIndex(0) as UIElement;
            MoletteAide.LeverGeste(itemNatif ?? (UIElement)scrollNatif, -120);
            await ctx.PomperAsync();
            ctx.Journal($"Ouvert natif : liste offset {scrollNatif.VerticalOffset:0.0}, index {natif.SelectedIndex}, page {page.VerticalOffset:0.0}");
            Exiger(scrollNatif.VerticalOffset > 0, $"Ouvert natif : offset liste {scrollNatif.VerticalOffset:0.0}, attendu > 0");
            Exiger(natif.SelectedIndex == 5, $"Ouvert natif : index {natif.SelectedIndex}, attendu 5 inchangé");
            Exiger(page.VerticalOffset == 0, $"Ouvert natif : page {page.VerticalOffset:0.0}, attendu 0");
        }
        else fautes.Add("Ouvert natif : ScrollViewer de la popup introuvable");
        natif.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ChronoAudit("Ouvert");

        // Éditable : focus dans le champ de texte, la sélection change.
        combo.IsEditable = true;
        natif.IsEditable = true;
        await PoserEtFocaliserAsync(5);
        TextBox? editBox = ValAide.Partie<TextBox>(combo, "PART_EditBox");
        editBox?.Focus();
        await ctx.PomperAsync();
        Exiger(combo.IsKeyboardFocusWithin, "Éditable custom : focus dans le champ impossible");
        MoletteAide.LeverGeste(editBox ?? (UIElement)combo, -120);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 6, $"Éditable custom : index {combo.SelectedIndex}, attendu 6");
        var editNatif = natif.Template?.FindName("PART_EditableTextBox", natif) as TextBox;
        editNatif?.Focus();
        await ctx.PomperAsync();
        MoletteAide.LeverGeste(editNatif ?? (UIElement)natif, -120);
        await ctx.PomperAsync();
        Exiger(natif.SelectedIndex == 6, $"Éditable natif : index {natif.SelectedIndex}, attendu 6 (parité)");
        combo.IsEditable = false;
        natif.IsEditable = false;
        ChronoAudit("Éditable");

        // Désactivé : aucune sélection, la page défile.
        await PoserEtFocaliserAsync(5);
        combo.IsEnabled = false;
        natif.IsEnabled = false;
        boutonNeutre.Focus();
        await ctx.PomperAsync();
        MoletteAide.LeverGeste(combo, -120);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 5 && page.VerticalOffset > 0,
            $"Désactivé custom : index {combo.SelectedIndex} / page {page.VerticalOffset:0.0}, attendu 5 et page > 0");
        page.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        MoletteAide.LeverGeste(natif, -120);
        await ctx.PomperAsync();
        Exiger(natif.SelectedIndex == 5 && page.VerticalOffset > 0,
            $"Désactivé natif : index {natif.SelectedIndex} / page {page.VerticalOffset:0.0}, attendu 5 et page > 0");
        combo.IsEnabled = true;
        natif.IsEnabled = true;
        ChronoAudit("Désactivé");

        // Source vide : aucun plantage, Handled (focus), page immobile.
        combo.ItemsSource = Array.Empty<string>();
        await ctx.PomperAsync();
        Exiger(MoletteAide.FocaliserCombo(combo), "Source vide : focus impossible");
        page.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        var argsVide = MoletteAide.LeverGeste(combo, -120);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == -1 && argsVide.Handled && page.VerticalOffset == 0,
            $"Source vide : index {combo.SelectedIndex} / handled {argsVide.Handled} / page {page.VerticalOffset:0.0}, attendu -1 / vrai / 0");

        // Items hostiles : sélection par index seulement.
        combo.ItemsSource = new[]
        {
            new MoletteAide.ObjetHostileMolette(),
            new MoletteAide.ObjetHostileMolette(),
            new MoletteAide.ObjetHostileMolette()
        };
        await ctx.PomperAsync();
        Exiger(MoletteAide.FocaliserCombo(combo), "Hostiles : focus impossible");
        MoletteAide.LeverGeste(combo, -120);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 0, $"Hostiles : index {combo.SelectedIndex}, attendu 0 (premier, par index)");
        MoletteAide.LeverGeste(combo, -120);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 1, $"Hostiles : index {combo.SelectedIndex}, attendu 1");
        MoletteAide.LeverGeste(combo, 120);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 0, $"Hostiles : index {combo.SelectedIndex}, attendu 0 (retour)");
        ChronoAudit("Source vide + hostiles");

        ctx.Verifier(fautes.Count == 0, string.Join(" ; ", fautes));
    }
}

// =====================================================================
// VAL-64 — WheelScrollEnabled : opt-out de l'arbitrage tunnel
// (décision 18)
// =====================================================================
public sealed class Val64WheelScrollEnabled : ScenarioBase
{
    public override string Id => "VAL-64";
    public override string Groupe => "Valeurs extrêmes";
    public override string Titre => "WheelScrollEnabled : faux = tunnel maison éteint, natif de base en bulle";
    public override string Controle => "ScrollViewerCustom, ListBoxCustom, ComboBoxCustom, RichTextBoxCustom, SearchBoxCustom, AutoCompleteBoxCustom, TagBoxCustom";
    public override string Description =>
        "Décision 18 : pour chaque contrôle qui intercepte la molette en tunnel, faux doit " +
        "éteindre notre interception (levée Preview seule : aucun défilement) pendant que le " +
        "natif de base défile en bulle (levée bulle seule : défilement), vrai doit garder " +
        "l'arbitrage actuel (Preview seule défile déjà) ; bascule runtime dans les deux sens, " +
        "relais à la page aux bouts, Delta = 0 (vrai : avalé sans bouger ; faux sur " +
        "ScrollViewerCustom : cran haut natif), ComboBox fermé + focusé inchangé par faux " +
        "(la sélection reste native), Shift+molette réel SendInput (vrai : horizontal ; faux : " +
        "rien, le natif ignore Shift).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(180);
    // Nouveau scénario : seuil sans mesure. Coût dominant attendu
    // au premier run : ouvertures de popups (suggestions, listes
    // barre d'outils) + fenêtre SendInput — chronos par phase
    // journalisés ci-dessous pour le nommer.
    public override long SeuilLentMs => 45000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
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

        var page = new ScrollViewerCustom { Height = 340, Width = 860 };
        var contenu = new StackPanel();
        page.Content = contenu;
        ctx.Zone.Children.Add(page);
        contenu.Children.Add(new Border { Height = 3000, Background = Brushes.LightGray });
        await ctx.PomperAsync();

        async Task ReinitialiserPageAsync()
        {
            page.ScrollToVerticalOffset(0);
            await ctx.PomperAsync();
        }

        // ---- A. ScrollViewerCustom imbriqué ----
        var contenuInterne = new StackPanel();
        for (int i = 0; i < 40; i++) contenuInterne.Children.Add(new TextBlock { Text = $"Interne {i}", Height = 24 });
        var interne = new ScrollViewerCustom { Width = 320, Height = 150, Content = contenuInterne };
        contenu.Children.Insert(0, interne);
        await ctx.PomperAsync();
        page.UpdateLayout();
        Exiger(interne.ScrollableHeight > 0, "A : viewer interne non défilable, préparation fautive");

        MoletteAide.LeverPreviewSeul(contenuInterne, -120);
        await ctx.PomperAsync();
        Exiger(interne.VerticalOffset > 0, $"A vrai : Preview seul, offset {interne.VerticalOffset:0.0}, attendu > 0 (tunnel actif)");
        interne.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();

        interne.WheelScrollEnabled = false;
        MoletteAide.LeverPreviewSeul(contenuInterne, -120);
        await ctx.PomperAsync();
        Exiger(interne.VerticalOffset == 0, $"A faux : Preview seul, offset {interne.VerticalOffset:0.0}, attendu 0 (tunnel éteint)");
        MoletteAide.LeverBulleSeule(contenuInterne, -120);
        await ctx.PomperAsync();
        Exiger(interne.VerticalOffset > 0, $"A faux : bulle seule, offset {interne.VerticalOffset:0.0}, attendu > 0 (natif de base)");
        Exiger(page.VerticalOffset == 0, $"A faux : page {page.VerticalOffset:0.0}, attendu 0 (le natif consomme)");

        // Delta = 0 : faux = cran haut natif ; vrai = avalé sans bouger.
        double avantZero = interne.VerticalOffset;
        MoletteAide.LeverBulleSeule(contenuInterne, 0);
        await ctx.PomperAsync();
        Exiger(interne.VerticalOffset < avantZero,
            $"A faux Delta=0 : offset {interne.VerticalOffset:0.0}, attendu < {avantZero:0.0} (cran haut natif, parité assumée)");
        interne.WheelScrollEnabled = true;
        interne.ScrollToVerticalOffset(200);
        await ctx.PomperAsync();
        double avantZeroVrai = interne.VerticalOffset;
        var argsZero = MoletteAide.LeverGeste(contenuInterne, 0);
        await ctx.PomperAsync();
        Exiger(interne.VerticalOffset == avantZeroVrai && argsZero.Handled,
            $"A vrai Delta=0 : offset {interne.VerticalOffset:0.0} / handled {argsZero.Handled}, attendu {avantZeroVrai:0.0} / vrai");

        // Relais aux bouts (faux) : la page relaie par son arbitrage.
        interne.WheelScrollEnabled = false;
        interne.ScrollToVerticalOffset(interne.ScrollableHeight);
        await ReinitialiserPageAsync();
        MoletteAide.LeverGeste(contenuInterne, -120);
        await ctx.PomperAsync();
        Exiger(page.VerticalOffset > 0, $"A faux au bout : page {page.VerticalOffset:0.0}, attendu > 0 (relais de la page)");
        // Bascule runtime retour à vrai : le tunnel redéfile.
        interne.WheelScrollEnabled = true;
        interne.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        MoletteAide.LeverPreviewSeul(contenuInterne, -120);
        await ctx.PomperAsync();
        Exiger(interne.VerticalOffset > 0, $"A rebascule vrai : Preview seul, offset {interne.VerticalOffset:0.0}, attendu > 0");
        contenu.Children.Remove(interne);
        ChronoAudit("A ScrollViewerCustom");

        // ---- B. ListBoxCustom ----
        var liste = new ListBoxCustom { Height = 180, Width = 300 };
        for (int i = 0; i < 25; i++) liste.Items.Add($"Item {i}");
        contenu.Children.Insert(0, liste);
        await ctx.PomperAsync();
        page.UpdateLayout();
        ScrollViewer? scrollListe = ValAide.Trouver<ScrollViewer>(liste);
        ctx.Verifier(scrollListe != null, "B : ScrollViewer interne de la liste introuvable");
        UIElement CibleListe() => liste.ItemContainerGenerator.ContainerFromIndex(0) as UIElement ?? liste;
        int lignesParCran = SystemParameters.WheelScrollLines;
        if (lignesParCran <= 0) lignesParCran = 3;

        MoletteAide.LeverPreviewSeul(CibleListe(), -120);
        await ctx.PomperAsync();
        Exiger(scrollListe!.VerticalOffset == lignesParCran,
            $"B vrai : Preview seul, offset {scrollListe.VerticalOffset:0.0}, attendu {lignesParCran} (tunnel)");
        scrollListe.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        liste.WheelScrollEnabled = false;
        MoletteAide.LeverPreviewSeul(CibleListe(), -120);
        await ctx.PomperAsync();
        Exiger(scrollListe.VerticalOffset == 0, $"B faux : Preview seul, offset {scrollListe.VerticalOffset:0.0}, attendu 0 (tunnel éteint)");
        MoletteAide.LeverBulleSeule(CibleListe(), -120);
        await ctx.PomperAsync();
        Exiger(scrollListe.VerticalOffset > 0, $"B faux : bulle seule, offset {scrollListe.VerticalOffset:0.0}, attendu > 0 (natif)");
        scrollListe.ScrollToVerticalOffset(scrollListe.ScrollableHeight);
        await ReinitialiserPageAsync();
        MoletteAide.LeverGeste(CibleListe(), -120);
        await ctx.PomperAsync();
        Exiger(page.VerticalOffset > 0, $"B faux au bout : page {page.VerticalOffset:0.0}, attendu > 0 (relais)");
        contenu.Children.Remove(liste);
        ChronoAudit("B ListBoxCustom");

        // ---- C. ComboBoxCustom : liste ouverte + sélection fermée ----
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
            UIElement CibleCombo() => listeCombo.ItemContainerGenerator.ContainerFromIndex(0) as UIElement ?? listeCombo;
            MoletteAide.LeverPreviewSeul(CibleCombo(), -120);
            await ctx.PomperAsync();
            Exiger(scrollCombo.VerticalOffset == lignesParCran,
                $"C vrai : Preview seul, offset {scrollCombo.VerticalOffset:0.0}, attendu {lignesParCran}");
            scrollCombo.ScrollToVerticalOffset(0);
            await ctx.PomperAsync();
            combo.WheelScrollEnabled = false;
            MoletteAide.LeverPreviewSeul(CibleCombo(), -120);
            await ctx.PomperAsync();
            Exiger(scrollCombo.VerticalOffset == 0, $"C faux : Preview seul, offset {scrollCombo.VerticalOffset:0.0}, attendu 0 (tunnel éteint)");
            MoletteAide.LeverBulleSeule(CibleCombo(), -120);
            await ctx.PomperAsync();
            Exiger(scrollCombo.VerticalOffset > 0, $"C faux : bulle seule, offset {scrollCombo.VerticalOffset:0.0}, attendu > 0 (natif)");
        }
        else fautes.Add("C : liste interne ou son ScrollViewer introuvable");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        // Fermé + focusé avec faux : la sélection reste native.
        combo.SelectedIndex = 5;
        await ctx.PomperAsync();
        Exiger(MoletteAide.FocaliserCombo(combo), "C fermé : focus impossible");
        MoletteAide.LeverGeste(combo, -120);
        await ctx.PomperAsync();
        Exiger(combo.SelectedIndex == 6,
            $"C faux fermé+focusé : index {combo.SelectedIndex}, attendu 6 (WheelScrollEnabled ne gate pas la sélection native)");
        contenu.Children.Remove(combo);
        ChronoAudit("C ComboBoxCustom");

        // ---- D. RichTextBoxCustom : éditeur, aperçu, liste barre d'outils ----
        var rtb = new RichTextBoxCustom { Width = 820, Height = 180, ShowToolbar = true, MarkdownPreview = true, Text = TxtAide.ConstruireParagraphes(60) };
        contenu.Children.Insert(0, rtb);
        await ctx.PomperAsync();
        page.UpdateLayout();
        RichTextBox? boite = TxtAide.BoiteInterne(rtb);
        ctx.Verifier(boite != null, "D : boîte interne RichTextBox introuvable");
        ScrollViewer? scrollEditeur = ValAide.Trouver<ScrollViewer>(boite!);
        ctx.Verifier(scrollEditeur != null, "D : ScrollViewer de l'éditeur introuvable");
        // Vue Source pour exercer l'éditeur (l'aperçu est la vue de départ).
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        MoletteAide.LeverPreviewSeul(boite!, -120);
        await ctx.PomperAsync();
        Exiger(scrollEditeur!.VerticalOffset > 0, $"D vrai éditeur : Preview seul, offset {scrollEditeur.VerticalOffset:0.0}, attendu > 0");
        scrollEditeur.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        rtb.WheelScrollEnabled = false;
        MoletteAide.LeverPreviewSeul(boite!, -120);
        await ctx.PomperAsync();
        Exiger(scrollEditeur.VerticalOffset == 0, $"D faux éditeur : Preview seul, offset {scrollEditeur.VerticalOffset:0.0}, attendu 0 (tunnel éteint)");
        MoletteAide.LeverBulleSeule(boite!, -120);
        await ctx.PomperAsync();
        Exiger(scrollEditeur.VerticalOffset > 0, $"D faux éditeur : bulle seule, offset {scrollEditeur.VerticalOffset:0.0}, attendu > 0 (natif)");
        scrollEditeur.ScrollToVerticalOffset(scrollEditeur.ScrollableHeight);
        await ReinitialiserPageAsync();
        MoletteAide.LeverGeste(boite!, -120);
        await ctx.PomperAsync();
        Exiger(page.VerticalOffset > 0, $"D faux éditeur au bout : page {page.VerticalOffset:0.0}, attendu > 0 (relais de la page)");
        // Aperçu Markdown (faux toujours actif) : même discrimination.
        rtb.MarkdownPreview = true;
        await ctx.PomperAsync();
        RichTextBox? apercu = TxtAide.Champ<RichTextBox>(rtb, "_previewBox");
        ScrollViewer? scrollApercu = apercu != null ? ValAide.Trouver<ScrollViewer>(apercu) : null;
        if (apercu != null && scrollApercu != null)
        {
            scrollApercu.ScrollToVerticalOffset(0);
            await ctx.PomperAsync();
            MoletteAide.LeverPreviewSeul(apercu, -120);
            await ctx.PomperAsync();
            Exiger(scrollApercu.VerticalOffset == 0, $"D faux aperçu : Preview seul, offset {scrollApercu.VerticalOffset:0.0}, attendu 0 (tunnel éteint)");
            MoletteAide.LeverBulleSeule(apercu, -120);
            await ctx.PomperAsync();
            Exiger(scrollApercu.VerticalOffset > 0, $"D faux aperçu : bulle seule, offset {scrollApercu.VerticalOffset:0.0}, attendu > 0 (natif)");
        }
        else fautes.Add("D aperçu : boîte ou ScrollViewer d'aperçu introuvable");
        // Liste police de la barre d'outils (faux toujours actif).
        ComboBox? comboPolice = TxtAide.Champ<ComboBox>(rtb, "_comboPolice");
        if (comboPolice != null && !comboPolice.IsVisible)
        {
            ctx.Journal("⚠ D liste police : combo police hors barre visible (débordement hamburger malgré 820 px), phase sautée — le handler est le même que l'éditeur (ListeDeroulante_PreviewMouseWheel), prouvé par relecture.");
            comboPolice = null;
        }
        if (comboPolice != null)
        {
            comboPolice.IsDropDownOpen = true;
            await ctx.PomperAsync();
            await ctx.AttendreAsync(80);
            var popupPolice = comboPolice.Template?.FindName("PART_Popup", comboPolice) as Popup;
            ScrollViewer? scrollPolice = popupPolice?.Child != null ? ValAide.Trouver<ScrollViewer>(popupPolice.Child) : null;
            if (scrollPolice != null)
            {
                scrollPolice.ScrollToVerticalOffset(0);
                await ctx.PomperAsync();
                MoletteAide.LeverPreviewSeul(scrollPolice, -120);
                await ctx.PomperAsync();
                Exiger(scrollPolice.VerticalOffset == 0, $"D faux liste police : Preview seul, offset {scrollPolice.VerticalOffset:0.0}, attendu 0 (tunnel éteint)");
                MoletteAide.LeverBulleSeule(scrollPolice, -120);
                await ctx.PomperAsync();
                Exiger(scrollPolice.VerticalOffset > 0, $"D faux liste police : bulle seule, offset {scrollPolice.VerticalOffset:0.0}, attendu > 0 (natif)");
            }
            else fautes.Add("D liste police : ScrollViewer de la popup introuvable");
            comboPolice.IsDropDownOpen = false;
            await ctx.PomperAsync();
        }
        else if (TxtAide.Champ<ComboBox>(rtb, "_comboPolice") == null) fautes.Add("D : combo police de la barre d'outils introuvable");
        contenu.Children.Remove(rtb);
        ChronoAudit("D RichTextBoxCustom");

        // ---- E/F. Suggestions SearchBox / AutoComplete ----
        string[] villes = Enumerable.Range(0, 30).Select(i => $"Ville {i}").ToArray();
        var search = new SearchBoxCustom { Width = 300, ItemsSource = villes, MaxDropDownHeight = 90 };
        contenu.Children.Insert(0, search);
        await ctx.PomperAsync();
        search.Text = "Ville";
        await ctx.PomperAsync();
        search.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        var popupSearch = ValAide.Partie<Popup>(search, "PART_SuggestionPopup");
        ScrollViewer? scrollSearch = popupSearch?.Child != null ? ValAide.Trouver<ScrollViewer>(popupSearch.Child) : null;
        if (scrollSearch != null)
        {
            Exiger(scrollSearch.ScrollableHeight > 0, $"E : suggestions non défilables (ScrollableHeight {scrollSearch.ScrollableHeight:0.0}), préparation fautive");
            MoletteAide.LeverPreviewSeul(scrollSearch, -120);
            await ctx.PomperAsync();
            Exiger(scrollSearch.VerticalOffset > 0, $"E vrai : Preview seul, offset {scrollSearch.VerticalOffset:0.0}, attendu > 0 (tunnel transmis)");
            scrollSearch.ScrollToVerticalOffset(0);
            await ctx.PomperAsync();
            search.WheelScrollEnabled = false;
            MoletteAide.LeverPreviewSeul(scrollSearch, -120);
            await ctx.PomperAsync();
            Exiger(scrollSearch.VerticalOffset == 0, $"E faux : Preview seul, offset {scrollSearch.VerticalOffset:0.0}, attendu 0 (tunnel éteint)");
            MoletteAide.LeverBulleSeule(scrollSearch, -120);
            await ctx.PomperAsync();
            Exiger(scrollSearch.VerticalOffset > 0, $"E faux : bulle seule, offset {scrollSearch.VerticalOffset:0.0}, attendu > 0 (natif)");
        }
        else fautes.Add("E : ScrollViewer des suggestions SearchBox introuvable");
        search.IsDropDownOpen = false;
        await ctx.PomperAsync();
        contenu.Children.Remove(search);

        var auto = new AutoCompleteBoxCustom { Width = 300, ItemsSource = villes, MaxDropDownHeight = 90 };
        contenu.Children.Insert(0, auto);
        await ctx.PomperAsync();
        auto.Text = "Ville";
        await ctx.PomperAsync();
        auto.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        var popupAuto = ValAide.Partie<Popup>(auto, "PART_Popup");
        ScrollViewer? scrollAuto = popupAuto?.Child != null ? ValAide.Trouver<ScrollViewer>(popupAuto.Child) : null;
        if (scrollAuto != null)
        {
            Exiger(scrollAuto.ScrollableHeight > 0, $"F : suggestions non défilables (ScrollableHeight {scrollAuto.ScrollableHeight:0.0}), préparation fautive");
            MoletteAide.LeverPreviewSeul(scrollAuto, -120);
            await ctx.PomperAsync();
            Exiger(scrollAuto.VerticalOffset > 0, $"F vrai : Preview seul, offset {scrollAuto.VerticalOffset:0.0}, attendu > 0 (tunnel transmis)");
            scrollAuto.ScrollToVerticalOffset(0);
            await ctx.PomperAsync();
            auto.WheelScrollEnabled = false;
            MoletteAide.LeverPreviewSeul(scrollAuto, -120);
            await ctx.PomperAsync();
            Exiger(scrollAuto.VerticalOffset == 0, $"F faux : Preview seul, offset {scrollAuto.VerticalOffset:0.0}, attendu 0 (tunnel éteint)");
            MoletteAide.LeverBulleSeule(scrollAuto, -120);
            await ctx.PomperAsync();
            Exiger(scrollAuto.VerticalOffset > 0, $"F faux : bulle seule, offset {scrollAuto.VerticalOffset:0.0}, attendu > 0 (natif)");
        }
        else fautes.Add("F : ScrollViewer des suggestions AutoComplete introuvable");
        auto.IsDropDownOpen = false;
        await ctx.PomperAsync();
        contenu.Children.Remove(auto);
        ChronoAudit("E/F suggestions");

        // ---- G. TagBoxCustom ----
        var tags = new TagBoxCustom { Width = 380, Height = 90 };
        for (int i = 0; i < 30; i++) tags.TryAddTag($"pastille {i}");
        contenu.Children.Insert(0, tags);
        await ctx.PomperAsync();
        page.UpdateLayout();
        ScrollViewerCustom? scrollTags = ValAide.Partie<ScrollViewerCustom>(tags, "PART_TagsScroll");
        ctx.Verifier(scrollTags != null, "G : PART_TagsScroll introuvable");
        Exiger(scrollTags!.ScrollableHeight > 0, $"G : zone des pastilles non défilable (ScrollableHeight {scrollTags.ScrollableHeight:0.0}), préparation fautive");
        UIElement cibleTags = scrollTags.Content as UIElement ?? scrollTags;
        MoletteAide.LeverPreviewSeul(cibleTags, -120);
        await ctx.PomperAsync();
        Exiger(scrollTags.VerticalOffset > 0, $"G vrai : Preview seul, offset {scrollTags.VerticalOffset:0.0}, attendu > 0 (tunnel transmis)");
        scrollTags.ScrollToVerticalOffset(0);
        await ctx.PomperAsync();
        tags.WheelScrollEnabled = false;
        MoletteAide.LeverPreviewSeul(cibleTags, -120);
        await ctx.PomperAsync();
        Exiger(scrollTags.VerticalOffset == 0, $"G faux : Preview seul, offset {scrollTags.VerticalOffset:0.0}, attendu 0 (tunnel éteint)");
        MoletteAide.LeverBulleSeule(cibleTags, -120);
        await ctx.PomperAsync();
        Exiger(scrollTags.VerticalOffset > 0, $"G faux : bulle seule, offset {scrollTags.VerticalOffset:0.0}, attendu > 0 (natif)");
        contenu.Children.Remove(tags);
        ChronoAudit("G TagBoxCustom");

        // ---- H. Shift+molette réel (SendInput, fenêtre dédiée) ----
        await ShiftMoletteReelleAsync(ctx, Exiger);
        ChronoAudit("H Shift+molette réel");

        ctx.Verifier(fautes.Count == 0, string.Join(" ; ", fautes));
    }

    // Shift+molette n'est pas simulable par RaiseEvent
    // (Keyboard.Modifiers vient de l'état réel du clavier,
    // précédent VAL-47) : entrée OS réelle sur une fenêtre du
    // harnais (patron HORM-04). Fenêtre non active = constat
    // journalisé et phase sautée (la branche Shift reste prouvée
    // par les tests console PeutDefilerHorizontal).
    private static async Task ShiftMoletteReelleAsync(ContexteScenario ctx, Action<bool, string> exiger)
    {
        GetCursorPos(out PointEcran curseurInitial);
        var contenuLarge = new Border { Width = 2000, Height = 80, Background = Brushes.LightBlue };
        var horizontal = new ScrollViewerCustom
        {
            Width = 320, Height = 120, Content = contenuLarge,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden
        };
        var fenetre = new Window
        {
            Title = "VAL-64 Shift+molette", Width = 440, Height = 240, Left = 60, Top = 60,
            ShowActivated = true, Content = horizontal
        };
        try
        {
            fenetre.Show();
            fenetre.Activate();
            var handle = new System.Windows.Interop.WindowInteropHelper(fenetre).Handle;
            SetForegroundWindow(handle);
            await ctx.AttendreAsync(300);
            if (!fenetre.IsActive)
            {
                ctx.Journal("⚠ H : fenêtre VAL-64 non active, Shift+molette réel sauté (branche prouvée en console, PeutDefilerHorizontal).");
                return;
            }
            exiger(horizontal.ScrollableWidth > 0, "H : viewer horizontal non défilable, préparation fautive");
            Point centre = horizontal.PointToScreen(new Point(horizontal.ActualWidth / 2, horizontal.ActualHeight / 2));
            SetCursorPos((int)centre.X, (int)centre.Y);
            await ctx.AttendreAsync(80);

            // Vrai : Shift+molette bas défile en horizontal.
            Envoyer(Touche(VkShift, false), Souris(MouseWheel, data: unchecked((uint)-120)), Touche(VkShift, true));
            await ctx.AttendreAsync(200);
            exiger(horizontal.HorizontalOffset > 0,
                $"H vrai : Shift+molette, offset horizontal {horizontal.HorizontalOffset:0.0}, attendu > 0");

            // Faux : le natif ignore Shift, rien ne bouge.
            horizontal.WheelScrollEnabled = false;
            horizontal.ScrollToHorizontalOffset(0);
            await ctx.PomperAsync();
            Envoyer(Touche(VkShift, false), Souris(MouseWheel, data: unchecked((uint)-120)), Touche(VkShift, true));
            await ctx.AttendreAsync(200);
            exiger(horizontal.HorizontalOffset == 0,
                $"H faux : Shift+molette, offset horizontal {horizontal.HorizontalOffset:0.0}, attendu 0 (natif : Shift ignoré)");
        }
        finally
        {
            SetCursorPos(curseurInitial.X, curseurInitial.Y);
            fenetre.Close();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input { public uint type; public InputUnion union; }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeybdInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr extra; }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeybdInput { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr extra; }

    [StructLayout(LayoutKind.Sequential)]
    private struct PointEcran { public int X, Y; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, Input[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointEcran point);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    private const uint InputMouse = 0, InputKeyboard = 1;
    private const uint MouseWheel = 0x0800;
    private const uint KeyUp = 0x0002;
    private const ushort VkShift = 0x10;

    private static void Envoyer(params Input[] entrees) =>
        SendInput((uint)entrees.Length, entrees, Marshal.SizeOf<Input>());

    private static Input Souris(uint flags, uint data = 0) => new()
    {
        type = InputMouse,
        union = new InputUnion { Mouse = new MouseInput { mouseData = data, dwFlags = flags } }
    };

    private static Input Touche(ushort vk, bool relache) => new()
    {
        type = InputKeyboard,
        union = new InputUnion { Keyboard = new KeybdInput { wVk = vk, dwFlags = relache ? KeyUp : 0 } }
    };
}
