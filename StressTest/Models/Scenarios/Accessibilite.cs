using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

/// <summary>
/// Aides des scénarios « Accessibilité ». Les peers sont obtenus
/// par UIElementAutomationPeer.CreatePeerForElement et testés
/// uniquement via les interfaces UIA standard
/// (IRangeValueProvider, IValueProvider, ISelectionProvider,
/// IExpandCollapseProvider, ITextProvider) : aucun nom de classe
/// peer de la librairie n'est référencé, comme un vrai client
/// d'accessibilité.
/// </summary>
internal static class UiaAide
{
    public static AutomationPeer PeerDe(UIElement element)
        => UIElementAutomationPeer.CreatePeerForElement(element)
           ?? throw new AnomalieException($"Aucun peer UIA pour {element.GetType().Name}");

    public static T Motif<T>(AutomationPeer peer, string quoi) where T : class
        => peer as T ?? throw new AnomalieException(
            $"{quoi} : le peer {peer.GetClassName()} n'offre pas {typeof(T).Name}");

    // Chemin des vrais clients UIA : GetPatternProvider →
    // GetWrappedPattern → GetPattern. Un peer qui implémente
    // un motif sans le rendre par GetPattern est invisible
    // aux lecteurs d'écran (audit 2026-12-05) — Motif<T>
    // ci-dessus, par cast direct, ne le voyait pas.
    public static T MotifClient<T>(AutomationPeer peer, PatternInterface motif, string quoi) where T : class
        => peer.GetPattern(motif) as T ?? throw new AnomalieException(
            $"{quoi} : GetPattern({motif}) ne rend pas {typeof(T).Name} (motif invisible aux clients UIA)");

    public static void ExigerLeve<TException>(Action action, string quoi) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }
        throw new AnomalieException($"{quoi} : {typeof(TException).Name} attendue, aucune exception levée");
    }

    public static TException ExigerLeveRetour<TException>(Action action, string quoi) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException ex)
        {
            return ex;
        }
        throw new AnomalieException($"{quoi} : {typeof(TException).Name} attendue, aucune exception levée");
    }
}

// =====================================================================
// UIA-01 — NumericUpDownCustom : RangeValue + Value
// =====================================================================
public sealed class UiaNumericUpDown : ScenarioBase
{
    public override string Id => "UIA-01";
    public override string Groupe => "Accessibilité";
    public override string Titre => "NumericUpDown : RangeValue et Value";
    public override string Controle => "NumericUpDownCustom";
    public override string Description =>
        "Le peer offre IRangeValueProvider (bornes, SetValue) et IValueProvider (texte invariant).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var controle = new NumericUpDownCustom { Minimum = 0, Maximum = 100, Value = 10 };
        ctx.Zone.Children.Add(controle);
        await ctx.PomperAsync();

        AutomationPeer peer = UiaAide.PeerDe(controle);
        var plage = UiaAide.MotifClient<IRangeValueProvider>(peer, PatternInterface.RangeValue, "NumericUpDown");
        ctx.VerifierEgal(0.0, plage.Minimum, "NumericUpDown Minimum");
        ctx.VerifierEgal(100.0, plage.Maximum, "NumericUpDown Maximum");
        ctx.VerifierEgal(10.0, plage.Value, "NumericUpDown Value initiale");
        ctx.Verifier(!plage.IsReadOnly, "NumericUpDown : IsReadOnly devrait être faux");

        plage.SetValue(42);
        await ctx.PomperAsync();
        ctx.VerifierEgal(42.0, controle.Value, "NumericUpDown après RangeValue.SetValue(42)");

        var valeur = UiaAide.MotifClient<IValueProvider>(peer, PatternInterface.Value, "NumericUpDown");
        ctx.Verifier(valeur.Value.Contains("42"), $"NumericUpDown Value texte : [{valeur.Value}] sans 42");
        valeur.SetValue("7");
        await ctx.PomperAsync();
        ctx.VerifierEgal(7.0, controle.Value, "NumericUpDown après Value.SetValue(\"7\")");
    }
}

// =====================================================================
// UIA-02 — RatingCustom : RangeValue + Value
// =====================================================================
public sealed class UiaRating : ScenarioBase
{
    public override string Id => "UIA-02";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Rating : RangeValue et Value";
    public override string Controle => "RatingCustom";
    public override string Description =>
        "Le peer offre IRangeValueProvider (0..Maximum) et IValueProvider ; SetValue pose la note.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var controle = new RatingCustom { Maximum = 5, Value = 2 };
        ctx.Zone.Children.Add(controle);
        await ctx.PomperAsync();

        AutomationPeer peer = UiaAide.PeerDe(controle);
        var plage = UiaAide.MotifClient<IRangeValueProvider>(peer, PatternInterface.RangeValue, "Rating");
        ctx.VerifierEgal(0.0, plage.Minimum, "Rating Minimum");
        ctx.VerifierEgal(5.0, plage.Maximum, "Rating Maximum");
        ctx.VerifierEgal(2.0, plage.Value, "Rating Value initiale");

        plage.SetValue(4);
        await ctx.PomperAsync();
        ctx.VerifierEgal(4.0, controle.Value, "Rating après RangeValue.SetValue(4)");

        var valeur = UiaAide.MotifClient<IValueProvider>(peer, PatternInterface.Value, "Rating");
        ctx.Verifier(!string.IsNullOrEmpty(valeur.Value), "Rating Value texte vide");
        valeur.SetValue("3");
        await ctx.PomperAsync();
        ctx.VerifierEgal(3.0, controle.Value, "Rating après Value.SetValue(\"3\")");
    }
}

// =====================================================================
// UIA-03 — ProgressBarCustom + CircularProgressBarCustom : RangeValue
// en lecture seule
// =====================================================================
public sealed class UiaProgressBars : ScenarioBase
{
    public override string Id => "UIA-03";
    public override string Groupe => "Accessibilité";
    public override string Titre => "ProgressBar et CircularProgressBar : RangeValue lecture seule";
    public override string Controle => "ProgressBarCustom, CircularProgressBarCustom";
    public override string Description =>
        "Les peers offrent IRangeValueProvider en lecture seule : bornes et valeur suivent le contrôle, SetValue est refusé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var barre = new ProgressBarCustom { Minimum = 0, Maximum = 200, Value = 50 };
        var circulaire = new CircularProgressBarCustom { Minimum = 0, Maximum = 100, Value = 25 };
        ctx.Zone.Children.Add(barre);
        ctx.Zone.Children.Add(circulaire);
        await ctx.PomperAsync();

        var plageBarre = UiaAide.MotifClient<IRangeValueProvider>(UiaAide.PeerDe(barre), PatternInterface.RangeValue, "ProgressBar");
        ctx.VerifierEgal(200.0, plageBarre.Maximum, "ProgressBar Maximum");
        ctx.VerifierEgal(50.0, plageBarre.Value, "ProgressBar Value");
        ctx.Verifier(plageBarre.IsReadOnly, "ProgressBar : IsReadOnly devrait être vrai");
        UiaAide.ExigerLeve<InvalidOperationException>(() => plageBarre.SetValue(80),
            "ProgressBar SetValue en lecture seule");
        ctx.VerifierEgal(50.0, barre.Value, "ProgressBar inchangée après SetValue refusé");

        var plageCirculaire = UiaAide.MotifClient<IRangeValueProvider>(UiaAide.PeerDe(circulaire), PatternInterface.RangeValue, "CircularProgressBar");
        ctx.VerifierEgal(100.0, plageCirculaire.Maximum, "CircularProgressBar Maximum");
        ctx.VerifierEgal(25.0, plageCirculaire.Value, "CircularProgressBar Value");
        ctx.Verifier(plageCirculaire.IsReadOnly, "CircularProgressBar : IsReadOnly devrait être vrai");
        UiaAide.ExigerLeve<InvalidOperationException>(() => plageCirculaire.SetValue(60),
            "CircularProgressBar SetValue en lecture seule");
        ctx.VerifierEgal(25.0, circulaire.Value, "CircularProgressBar inchangée après SetValue refusé");
    }
}

// =====================================================================
// UIA-04 — RangeSliderCustom : RangeValue (borne basse) + Value plage
// =====================================================================
public sealed class UiaRangeSlider : ScenarioBase
{
    public override string Id => "UIA-04";
    public override string Groupe => "Accessibilité";
    public override string Titre => "RangeSlider : RangeValue basse et Value « bas - haut »";
    public override string Controle => "RangeSliderCustom";
    public override string Description =>
        "IRangeValueProvider pilote la borne basse ; IValueProvider lit et pose la plage « bas - haut ».";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var controle = new RangeSliderCustom { Minimum = 0, Maximum = 100, LowerValue = 20, UpperValue = 80 };
        ctx.Zone.Children.Add(controle);
        await ctx.PomperAsync();

        AutomationPeer peer = UiaAide.PeerDe(controle);
        var plage = UiaAide.MotifClient<IRangeValueProvider>(peer, PatternInterface.RangeValue, "RangeSlider");
        ctx.VerifierEgal(20.0, plage.Value, "RangeSlider RangeValue = borne basse");
        plage.SetValue(30);
        await ctx.PomperAsync();
        ctx.VerifierEgal(30.0, controle.LowerValue, "RangeSlider après RangeValue.SetValue(30)");

        var valeur = UiaAide.MotifClient<IValueProvider>(peer, PatternInterface.Value, "RangeSlider");
        ctx.Verifier(valeur.Value.Contains("30") && valeur.Value.Contains("80"),
            $"RangeSlider Value plage : [{valeur.Value}] sans 30/80");
        valeur.SetValue("10 - 90");
        await ctx.PomperAsync();
        ctx.VerifierEgal(10.0, controle.LowerValue, "RangeSlider borne basse après Value.SetValue");
        ctx.VerifierEgal(90.0, controle.UpperValue, "RangeSlider borne haute après Value.SetValue");
    }
}

// =====================================================================
// UIA-05 — PaginationCustom : RangeValue + Value sur la page courante
// =====================================================================
public sealed class UiaPagination : ScenarioBase
{
    public override string Id => "UIA-05";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Pagination : page courante en RangeValue";
    public override string Controle => "PaginationCustom";
    public override string Description =>
        "IRangeValueProvider expose la page courante (1..TotalPages) ; SetValue change de page.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var controle = new PaginationCustom { TotalPages = 10, CurrentPage = 3 };
        ctx.Zone.Children.Add(controle);
        await ctx.PomperAsync();

        AutomationPeer peer = UiaAide.PeerDe(controle);
        var plage = UiaAide.MotifClient<IRangeValueProvider>(peer, PatternInterface.RangeValue, "Pagination");
        ctx.VerifierEgal(1.0, plage.Minimum, "Pagination Minimum");
        ctx.VerifierEgal(10.0, plage.Maximum, "Pagination Maximum");
        ctx.VerifierEgal(3.0, plage.Value, "Pagination page courante");

        plage.SetValue(5);
        await ctx.PomperAsync();
        ctx.VerifierEgal(5, controle.CurrentPage, "Pagination après RangeValue.SetValue(5)");

        var valeur = UiaAide.MotifClient<IValueProvider>(peer, PatternInterface.Value, "Pagination");
        ctx.Verifier(valeur.Value.Contains("5"), $"Pagination Value texte : [{valeur.Value}] sans 5");
    }
}

// =====================================================================
// UIA-06 — SegmentedControlCustom : Selection + items SelectionItem
// =====================================================================
public sealed class UiaSegmentedControl : ScenarioBase
{
    public override string Id => "UIA-06";
    public override string Groupe => "Accessibilité";
    public override string Titre => "SegmentedControl : Selection et items sélectionnables";
    public override string Controle => "SegmentedControlCustom";
    public override string Description =>
        "ISelectionProvider sur le contrôle ; les peers d'items offrent ISelectionItemProvider et Select() change la sélection.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var controle = new SegmentedControlCustom
        {
            ItemsSource = new[] { "Alpha", "Beta", "Gamma" },
            SelectedIndex = 1
        };
        ctx.Zone.Children.Add(controle);
        await ctx.PomperAsync();

        AutomationPeer peer = UiaAide.PeerDe(controle);
        var selection = UiaAide.Motif<ISelectionProvider>(peer, "SegmentedControl");
        ctx.Verifier(!selection.CanSelectMultiple, "SegmentedControl : CanSelectMultiple devrait être faux");

        IRawElementProviderSimple[] choisis = selection.GetSelection();
        ctx.VerifierEgal(1, choisis.Length, "SegmentedControl nombre d'items choisis");
        // Chemin client UIA réel : GetSelection retourne des
        // providers (ProviderFromPeer), pas des peers — le motif
        // se demande au provider, comme Narrator/Inspect.
        var itemChoisi = choisis[0].GetPatternProvider(SelectionItemPatternIdentifiers.Pattern.Id) as ISelectionItemProvider
            ?? throw new AnomalieException("SegmentedControl : item choisi sans motif SelectionItem");
        ctx.Verifier(itemChoisi.IsSelected, "SegmentedControl : l'item choisi devrait être IsSelected");

        // Choisir le troisième item par son peer.
        List<AutomationPeer> enfants = peer.GetChildren();
        var items = enfants.OfType<ISelectionItemProvider>().ToList();
        ctx.VerifierEgal(3, items.Count, "SegmentedControl peers d'items");
        items[2].Select();
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, controle.SelectedIndex, "SegmentedControl après Select() du 3e item");
        ctx.Verifier(items[2].IsSelected, "SegmentedControl : 3e item IsSelected après Select()");
        ctx.Verifier(!items[1].IsSelected, "SegmentedControl : 2e item désélectionné après Select()");
        // Peers remis avant Select() toujours actuels
        // (UIA-06, run 97c6278) : une pose de sélection sur
        // source tableau reconstruisait tous les segments
        // (SourcePossiblementPerimee vrai pour toujours
        // hors observable) et les peers déjà remis au client
        // levaient ElementNotAvailable sur IsSelected alors
        // que mêmes items, même index, contrôle chargé —
        // péremption à tort. Lectures sur les anciens peers :
        ctx.Verifier(!items[0].IsSelected, "SegmentedControl : 1er item IsSelected après Select() (peer remis avant)");
        ctx.VerifierEgal("Gamma", enfants[2].GetName(), "SegmentedControl : nom du 3e item après Select() (peer remis avant)");
        IRawElementProviderSimple[] choisisApres = selection.GetSelection();
        ctx.VerifierEgal(1, choisisApres.Length, "SegmentedControl : GetSelection après Select()");
        int[] runtimeChoisi = choisisApres[0].GetPropertyValue(AutomationElementIdentifiers.RuntimeIdProperty.Id) as int[]
            ?? throw new AnomalieException("SegmentedControl : RuntimeId du choisi illisible");
        ctx.VerifierEgal("Gamma", choisisApres[0].GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id) as string ?? string.Empty,
            "SegmentedControl : GetSelection après Select() ne désigne pas Gamma");
        // Aller-retour de sélection : le même peer (même
        // RuntimeId) doit survivre — avant le correctif,
        // chaque pose reconstruisait les segments et le
        // RuntimeId changeait à chaque fois.
        items[0].Select();
        await ctx.PomperAsync();
        items[2].Select();
        await ctx.PomperAsync();
        IRawElementProviderSimple[] choisisRetour = selection.GetSelection();
        int[] runtimeRetour = choisisRetour[0].GetPropertyValue(AutomationElementIdentifiers.RuntimeIdProperty.Id) as int[]
            ?? throw new AnomalieException("SegmentedControl : RuntimeId du retour illisible");
        ctx.Verifier(runtimeChoisi.SequenceEqual(runtimeRetour),
            "SegmentedControl : RuntimeId du segment changé après aller-retour de sélection (reconstruction parasite ?)");
        // Reconstruction légitime (ItemsSource remplacée) :
        // le contrat ElementNotAvailable reste — les anciens
        // peers sont réellement déconnectés.
        controle.ItemsSource = new[] { "Un", "Deux" };
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => { _ = items[2].IsSelected; },
            "SegmentedControl : IsSelected sur peer d'une reconstruction légitime doit lever ElementNotAvailable");
        ctx.VerifierEgal(2, peer.GetChildren().Count, "SegmentedControl : enfants après remplacement d'ItemsSource");
    }
}

// =====================================================================
// UIA-07 — ComboBox / ColorPicker / DatePicker / TimePicker :
// ExpandCollapse + Value
// =====================================================================
public sealed class UiaPopupsValeur : ScenarioBase
{
    public override string Id => "UIA-07";
    public override string Groupe => "Accessibilité";
    public override string Titre => "ComboBox, ColorPicker, DatePicker, TimePicker : ExpandCollapse et Value";
    public override string Controle => "ComboBoxCustom, ColorPickerCustom, DatePickerCustom, TimePickerCustom";
    public override string Description =>
        "Chaque peer ouvre/ferme son menu (Expand/Collapse) et pose sa valeur par SetValue (texte d'élément, hex, date, heure).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // --- ComboBox ---
        var combo = new ComboBoxCustom { ItemsSource = new[] { "Rouge", "Vert", "Bleu" } };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        AutomationPeer peerCombo = UiaAide.PeerDe(combo);
        ctx.VerifierEgal(AutomationControlType.ComboBox, peerCombo.GetAutomationControlType(), "ComboBox type UIA");
        UiaAide.MotifClient<IExpandCollapseProvider>(peerCombo, PatternInterface.ExpandCollapse, "ComboBox");
        UiaAide.MotifClient<IValueProvider>(peerCombo, PatternInterface.Value, "ComboBox");
        var expansionCombo = UiaAide.Motif<IExpandCollapseProvider>(peerCombo, "ComboBox");
        int fermeturesCombo = 0;
        combo.DropDownClosed += (s, e) => fermeturesCombo++;
        expansionCombo.Expand();
        ctx.Journal($"UIA-07 ComboBox : synchrone après Expand() IsDropDownOpen={combo.IsDropDownOpen}");
        await ctx.PomperAsync();
        var popupCombo = combo.Template.FindName("PART_Popup", combo) as Popup;
        ctx.Journal($"UIA-07 ComboBox : après pompage IsDropDownOpen={combo.IsDropDownOpen}, "
            + $"Popup.IsOpen={popupCombo?.IsOpen.ToString() ?? "?"}, fermetures={fermeturesCombo}, "
            + $"Mouse.Captured={(Mouse.Captured as FrameworkElement)?.GetType().Name ?? "null"}, "
            + $"FocusedElement={(Keyboard.FocusedElement as FrameworkElement)?.GetType().Name ?? "null"}");
        ctx.Verifier(combo.IsDropDownOpen, "ComboBox : menu non ouvert après Expand()");
        // Filet capture (parité native, UIA-07) : menu
        // ouvert, la capture souris SubTree est tenue par
        // le ComboBox, pas par le PopupRoot.
        ctx.Verifier(ReferenceEquals(Mouse.Captured, combo),
            "ComboBox : capture souris non tenue par le ComboBox menu ouvert");
        ctx.VerifierEgal(ExpandCollapseState.Expanded, expansionCombo.ExpandCollapseState, "ComboBox état Expanded");
        expansionCombo.Collapse();
        await ctx.PomperAsync();
        ctx.Verifier(!combo.IsDropDownOpen, "ComboBox : menu encore ouvert après Collapse()");

        var valeurCombo = UiaAide.Motif<IValueProvider>(peerCombo, "ComboBox");
        valeurCombo.SetValue("Vert");
        await ctx.PomperAsync();
        ctx.VerifierEgal<object?>("Vert", combo.SelectedItem, "ComboBox SelectedItem après SetValue");
        ctx.VerifierEgal("Vert", valeurCombo.Value, "ComboBox Value après SetValue");
        UiaAide.ExigerLeve<ArgumentException>(() => valeurCombo.SetValue("Jaune"),
            "ComboBox SetValue sans élément correspondant");

        // --- ColorPicker ---
        var picker = new ColorPickerCustom();
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        AutomationPeer peerPicker = UiaAide.PeerDe(picker);
        UiaAide.MotifClient<IExpandCollapseProvider>(peerPicker, PatternInterface.ExpandCollapse, "ColorPicker");
        UiaAide.MotifClient<IValueProvider>(peerPicker, PatternInterface.Value, "ColorPicker");
        var expansionPicker = UiaAide.Motif<IExpandCollapseProvider>(peerPicker, "ColorPicker");
        expansionPicker.Expand();
        await ctx.PomperAsync();
        ctx.Verifier(picker.IsDropDownOpen, "ColorPicker : palette non ouverte après Expand()");
        expansionPicker.Collapse();
        await ctx.PomperAsync();
        ctx.Verifier(!picker.IsDropDownOpen, "ColorPicker : palette encore ouverte après Collapse()");

        var valeurPicker = UiaAide.Motif<IValueProvider>(peerPicker, "ColorPicker");
        valeurPicker.SetValue("#FF0000");
        await ctx.PomperAsync();
        ctx.VerifierEgal(Colors.Red, picker.SelectedColor, "ColorPicker SelectedColor après SetValue(#FF0000)");
        ctx.VerifierEgal(ColorPickerCustom.ToHex(Colors.Red), valeurPicker.Value, "ColorPicker Value hex");
        UiaAide.ExigerLeve<ArgumentException>(() => valeurPicker.SetValue("pas-une-couleur"),
            "ColorPicker SetValue invalide");

        // --- DatePicker ---
        var date = new DatePickerCustom();
        ctx.Zone.Children.Add(date);
        await ctx.PomperAsync();
        AutomationPeer peerDate = UiaAide.PeerDe(date);
        UiaAide.MotifClient<IExpandCollapseProvider>(peerDate, PatternInterface.ExpandCollapse, "DatePicker");
        UiaAide.MotifClient<IValueProvider>(peerDate, PatternInterface.Value, "DatePicker");
        var expansionDate = UiaAide.Motif<IExpandCollapseProvider>(peerDate, "DatePicker");
        expansionDate.Expand();
        await ctx.PomperAsync();
        ctx.Verifier(date.IsDropDownOpen, "DatePicker : calendrier non ouvert après Expand()");
        expansionDate.Collapse();
        await ctx.PomperAsync();
        ctx.Verifier(!date.IsDropDownOpen, "DatePicker : calendrier encore ouvert après Collapse()");

        var valeurDate = UiaAide.Motif<IValueProvider>(peerDate, "DatePicker");
        valeurDate.SetValue("25/12/2026");
        await ctx.PomperAsync();
        ctx.VerifierEgal<DateTime?>(new DateTime(2026, 12, 25), date.SelectedDate, "DatePicker SelectedDate après SetValue");
        ctx.VerifierEgal("25/12/2026", valeurDate.Value, "DatePicker Value après SetValue");
        valeurDate.SetValue(string.Empty);
        await ctx.PomperAsync();
        ctx.VerifierEgal<DateTime?>(null, date.SelectedDate, "DatePicker effacée par SetValue vide");

        // --- TimePicker ---
        var heure = new TimePickerCustom();
        ctx.Zone.Children.Add(heure);
        await ctx.PomperAsync();
        AutomationPeer peerHeure = UiaAide.PeerDe(heure);
        UiaAide.MotifClient<IExpandCollapseProvider>(peerHeure, PatternInterface.ExpandCollapse, "TimePicker");
        UiaAide.MotifClient<IValueProvider>(peerHeure, PatternInterface.Value, "TimePicker");
        var expansionHeure = UiaAide.Motif<IExpandCollapseProvider>(peerHeure, "TimePicker");
        expansionHeure.Expand();
        await ctx.PomperAsync();
        ctx.Verifier(heure.IsDropDownOpen, "TimePicker : sélecteur non ouvert après Expand()");
        expansionHeure.Collapse();
        await ctx.PomperAsync();
        ctx.Verifier(!heure.IsDropDownOpen, "TimePicker : sélecteur encore ouvert après Collapse()");

        var valeurHeure = UiaAide.Motif<IValueProvider>(peerHeure, "TimePicker");
        valeurHeure.SetValue("14:30");
        await ctx.PomperAsync();
        ctx.VerifierEgal<TimeSpan?>(new TimeSpan(14, 30, 0), heure.SelectedTime, "TimePicker SelectedTime après SetValue");
        ctx.VerifierEgal("14:30", valeurHeure.Value, "TimePicker Value après SetValue");
    }
}

// =====================================================================
// UIA-08 — FilePicker / TagBox / mots de passe / Expander / RichTextBox
// =====================================================================
public sealed class UiaValeursEtDocument : ScenarioBase
{
    public override string Id => "UIA-08";
    public override string Groupe => "Accessibilité";
    public override string Titre => "FilePicker, TagBox, mots de passe, Expander, RichTextBox";
    public override string Controle => "FilePickerCustom, TagBoxCustom, PasswordBoxCustom, PasswordRevealCustom, ExpanderCustom, RichTextBoxCustom";
    public override string Description =>
        "Value sur chemin et tags ; champs mot de passe IsPassword avec valeur toujours vide ; Expander Expand/Collapse ; RichTextBox Document avec motif Text (enfants promus, RangeFromChild, attributs, sélection, Scroll, SetFocus, aperçu Markdown, événement TextChanged unique).";

    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 4 755 ms). Dominant : la section RichTextBox (motif
    // Text par le chemin client réel : RangeFromChild,
    // attributs, Scroll, bascules d'aperçu Markdown avec
    // rendu, poses de Document comptées) + 35 pompes
    // layout/rendu sur 6 contrôles — nommé par le chrono
    // de section ci-dessous. Les opérations UIA elles-mêmes
    // sont O(1) à O(document) borné.
    public override long SeuilLentMs => 7000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // --- FilePicker ---
        var fichier = new FilePickerCustom();
        ctx.Zone.Children.Add(fichier);
        await ctx.PomperAsync();
        UiaAide.MotifClient<IValueProvider>(UiaAide.PeerDe(fichier), PatternInterface.Value, "FilePicker");
        var valeurFichier = UiaAide.Motif<IValueProvider>(UiaAide.PeerDe(fichier), "FilePicker");
        valeurFichier.SetValue(@"C:\temp\rapport.txt");
        await ctx.PomperAsync();
        ctx.VerifierEgal(@"C:\temp\rapport.txt", fichier.SelectedFilePath, "FilePicker SelectedFilePath après SetValue");
        ctx.VerifierEgal(@"C:\temp\rapport.txt", valeurFichier.Value, "FilePicker Value après SetValue");

        // --- TagBox ---
        var tags = new TagBoxCustom();
        ctx.Zone.Children.Add(tags);
        await ctx.PomperAsync();
        UiaAide.MotifClient<IValueProvider>(UiaAide.PeerDe(tags), PatternInterface.Value, "TagBox");
        var valeurTags = UiaAide.Motif<IValueProvider>(UiaAide.PeerDe(tags), "TagBox");
        valeurTags.SetValue("alpha, beta; gamma");
        await ctx.PomperAsync();
        ctx.VerifierEgal(3, tags.Tags?.Count ?? -1, "TagBox nombre de tags après SetValue");
        ctx.Verifier(valeurTags.Value.Contains("alpha") && valeurTags.Value.Contains("gamma"),
            $"TagBox Value : [{valeurTags.Value}] sans alpha/gamma");

        // --- PasswordBox : jamais de mot de passe exposé ---
        var mdp = new PasswordBoxCustom();
        ctx.Zone.Children.Add(mdp);
        await ctx.PomperAsync();
        AutomationPeer peerMdp = UiaAide.PeerDe(mdp);
        UiaAide.MotifClient<IValueProvider>(peerMdp, PatternInterface.Value, "PasswordBox");
        ctx.Verifier(peerMdp.IsPassword(), "PasswordBox : IsPassword devrait être vrai");
        var valeurMdp = UiaAide.Motif<IValueProvider>(peerMdp, "PasswordBox");
        ctx.VerifierEgal(string.Empty, valeurMdp.Value, "PasswordBox Value avant saisie");
        valeurMdp.SetValue("secret-123");
        await ctx.PomperAsync();
        ctx.VerifierEgal("secret-123", mdp.Password, "PasswordBox mot de passe posé par SetValue");
        ctx.VerifierEgal(string.Empty, valeurMdp.Value, "PasswordBox Value reste vide (mot de passe jamais exposé)");

        // --- PasswordReveal : même contrat ---
        var mdpRevele = new PasswordRevealCustom();
        ctx.Zone.Children.Add(mdpRevele);
        await ctx.PomperAsync();
        AutomationPeer peerRevele = UiaAide.PeerDe(mdpRevele);
        UiaAide.MotifClient<IValueProvider>(peerRevele, PatternInterface.Value, "PasswordReveal");
        ctx.Verifier(peerRevele.IsPassword(), "PasswordReveal : IsPassword devrait être vrai");
        var valeurRevele = UiaAide.Motif<IValueProvider>(peerRevele, "PasswordReveal");
        valeurRevele.SetValue("autre-secret");
        await ctx.PomperAsync();
        ctx.VerifierEgal("autre-secret", mdpRevele.Password, "PasswordReveal mot de passe posé par SetValue");
        ctx.VerifierEgal(string.Empty, valeurRevele.Value, "PasswordReveal Value reste vide (mot de passe jamais exposé)");

        // --- Expander ---
        var expander = new ExpanderCustom { Header = "Détails", Content = new TextBlock { Text = "Contenu" } };
        ctx.Zone.Children.Add(expander);
        await ctx.PomperAsync();
        UiaAide.MotifClient<IExpandCollapseProvider>(UiaAide.PeerDe(expander), PatternInterface.ExpandCollapse, "Expander");
        var expansion = UiaAide.Motif<IExpandCollapseProvider>(UiaAide.PeerDe(expander), "Expander");
        ctx.VerifierEgal(ExpandCollapseState.Collapsed, expansion.ExpandCollapseState, "Expander état initial");
        expansion.Expand();
        await ctx.PomperAsync();
        ctx.Verifier(expander.IsExpanded, "Expander : IsExpanded faux après Expand()");
        ctx.VerifierEgal(ExpandCollapseState.Expanded, expansion.ExpandCollapseState, "Expander état Expanded");
        expansion.Collapse();
        await ctx.PomperAsync();
        ctx.Verifier(!expander.IsExpanded, "Expander : IsExpanded vrai après Collapse()");

        // --- RichTextBox : Document + motif Text ---
        long debutSectionRtb = Environment.TickCount64;
        var rtb = new RichTextBoxCustom { Width = 600, Height = 200 };
        rtb.Text = "Bonjour accessibilité";
        // Peer interrogé avant tout layout et avant connexion à
        // l'arbre (crash d'origine : DocumentRange levait
        // « template pas encore appliqué » ; ApplyTemplate seul ne
        // suffit pas sur un contrôle détaché, TemplateInternal est
        // null tant que le style de thème n'est pas appliqué) :
        // le peer doit résoudre le style implicite, appliquer le
        // template à la demande, et exposer le texte déjà posé.
        UiaAide.MotifClient<ITextProvider>(UiaAide.PeerDe(rtb), PatternInterface.Text, "RichTextBox pré-layout");
        var texteTot = UiaAide.Motif<ITextProvider>(UiaAide.PeerDe(rtb), "RichTextBox pré-layout");
        // Maillons journalisés (UIA-08) : si DocumentRange lève
        // encore, le journal dira quel maillon a cédé (style
        // résolu, template posé, boîte interne créée) au lieu
        // d'un crash sans contexte.
        ctx.Journal($"RichTextBox pré-layout : Style={(rtb.Style != null ? "résolu" : "null")}, "
            + $"Template={(rtb.Template != null ? "posé" : "null")}, "
            + $"enfants visuels={System.Windows.Media.VisualTreeHelper.GetChildrenCount(rtb)}");
        ctx.Verifier(texteTot.DocumentRange != null, "RichTextBox pré-layout : DocumentRange null");
        string contenuTot = texteTot.DocumentRange!.GetText(-1);
        ctx.Verifier(contenuTot.Contains("Bonjour"),
            $"RichTextBox pré-layout : DocumentRange [{contenuTot}] sans « Bonjour »");
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        AutomationPeer peerRtb = UiaAide.PeerDe(rtb);
        ctx.VerifierEgal(AutomationControlType.Document, peerRtb.GetAutomationControlType(), "RichTextBox type UIA");
        var texte = UiaAide.Motif<ITextProvider>(peerRtb, "RichTextBox");
        string contenu = texte.DocumentRange!.GetText(-1);
        ctx.Verifier(contenu.Contains("Bonjour"), $"RichTextBox DocumentRange : [{contenu}] sans « Bonjour »");
        var texteClient = UiaAide.MotifClient<ITextProvider>(peerRtb, PatternInterface.Text, "RichTextBox");
        ctx.Verifier(texteClient.DocumentRange!.GetText(-1).Contains("Bonjour"),
            "RichTextBox : GetText par le fournisseur GetPattern(Text) sans « Bonjour »");
        ctx.Verifier(texte.GetSelection() != null, "RichTextBox GetSelection null");
        ctx.Verifier(texte.GetVisibleRanges() != null, "RichTextBox GetVisibleRanges null");

        // --- RichTextBox : RangeFromPoint pré-layout (audit
        // 2026-12-05) : sans TextView, le TextAdaptor de WPF
        // lève ArgumentException (point invalide) — c'est le
        // comportement du RichTextBox de base, acceptable. Ce
        // qui ne doit JAMAIS arriver : une
        // InvalidOperationException de template/fournisseur.
        // Toute autre exception que ArgumentException fait
        // échouer le scénario.
        try
        {
            var plagePoint = texteTot.RangeFromPoint(new System.Windows.Point(0, 0));
            ctx.Verifier(plagePoint != null, "RichTextBox pré-layout : RangeFromPoint null");
            ctx.Journal("RichTextBox pré-layout : RangeFromPoint a rendu une plage");
        }
        catch (ArgumentException)
        {
            ctx.Journal("RichTextBox pré-layout : RangeFromPoint ArgumentException (parité WPF de base, sans TextView)");
        }

        // --- RichTextBox : remplacement du Document après
        // création du peer (audit 2026-12-05, adaptateur
        // périmé) : le peer natif met en cache son TextAdaptor
        // lié au TextContainer de sa création ; poser un
        // nouveau Text (la librairie remplace le Document de
        // la boîte interne) puis un nouveau Document doit
        // relire le NOUVEAU texte, pas l'ancien.
        rtb.Text = "Texte remplacé";
        await ctx.PomperAsync();
        string contenuRemplace = texte.DocumentRange!.GetText(-1);
        ctx.Verifier(contenuRemplace.Contains("remplacé") && !contenuRemplace.Contains("Bonjour"),
            $"RichTextBox après remplacement de Text : DocumentRange [{contenuRemplace}] périmé (attendu « remplacé », sans « Bonjour »)");
        rtb.Document = new FlowDocument(new Paragraph(new Run("Document posé")));
        await ctx.PomperAsync();
        string contenuDocument = texte.DocumentRange!.GetText(-1);
        ctx.Verifier(contenuDocument.Contains("Document posé"),
            $"RichTextBox après pose de Document : DocumentRange [{contenuDocument}] sans « Document posé »");

        // --- RichTextBox : enfants UIA promus, RangeFromChild,
        // attributs, sélection (audit UIA 2026-12-05, équipe C) ---
        // Le peer externe est un Document : ses enfants UIA
        // doivent être la barre d'outils et les enfants texte
        // (lien), jamais un RichTextBox interne imbriqué.
        var docLien = new FlowDocument();
        var paraLien = new Paragraph();
        paraLien.Inlines.Add(new Run("avant "));
        paraLien.Inlines.Add(new Hyperlink(new Run("lien externe"))
            { NavigateUri = new System.Uri("https://example.com") });
        paraLien.Inlines.Add(new Run(" après "));
        paraLien.Inlines.Add(new Span(new Run("motgras")) { FontWeight = FontWeights.Bold });
        docLien.Blocks.Add(paraLien);
        rtb.Document = docLien;
        await ctx.PomperAsync();
        var enfantsRtb = peerRtb.GetChildren();
        // Diag UIA-08 (journal seulement, assertions
        // inchangées) : nommer les enfants promus, puis
        // distinguer cache périmé (le lien paraît après
        // ResetChildrenCache) de promotion vide (absent
        // même après reset). Témoin natif : même séquence
        // sur un RichTextBox de base, sans reset manuel.
        ctx.Journal("UIA-08 diag enfants promus : "
            + (enfantsRtb == null ? "null"
                : string.Join(", ", enfantsRtb.Select(e =>
                    $"{e.GetAutomationControlType()}/{e.GetClassName()}"))));
        peerRtb.ResetChildrenCache();
        var enfantsApresReset = peerRtb.GetChildren();
        ctx.Journal("UIA-08 diag après ResetChildrenCache : lien "
            + (enfantsApresReset != null
                && enfantsApresReset.Any(e => e.GetAutomationControlType() == AutomationControlType.Hyperlink)
                ? "présent" : "absent"));
        var natif = new System.Windows.Controls.RichTextBox { Width = 400, Height = 120 };
        natif.Document = new FlowDocument(new Paragraph(new Run("sans lien")));
        ctx.Zone.Children.Add(natif);
        await ctx.PomperAsync();
        var peerNatif = UiaAide.PeerDe(natif);
        var enfantsNatifAvant = peerNatif.GetChildren();
        var docNatif = new FlowDocument();
        var paraNatif = new Paragraph();
        paraNatif.Inlines.Add(new Hyperlink(new Run("lien natif"))
            { NavigateUri = new System.Uri("https://example.net") });
        docNatif.Blocks.Add(paraNatif);
        natif.Document = docNatif;
        await ctx.PomperAsync();
        var enfantsNatifApres = peerNatif.GetChildren();
        ctx.Journal("UIA-08 diag témoin natif : lien avant="
            + (enfantsNatifAvant != null && enfantsNatifAvant.Any(e => e.GetAutomationControlType() == AutomationControlType.Hyperlink))
            + " après=" + (enfantsNatifApres != null && enfantsNatifApres.Any(e => e.GetAutomationControlType() == AutomationControlType.Hyperlink)));
        // Fournisseurs de plage (UIA-08, journal 76) :
        // DocumentRange.GetChildren rend des fournisseurs
        // ElementProxy (ProviderFromPeer → StaticWrap) ; un
        // peer non connecté à une racine d'automatisation
        // donne un fournisseur null (ValidateConnected,
        // sources WPF AutomationPeer.cs) — le RichTextBox
        // natif rend le même null tant qu'aucun client UIA
        // n'a connecté l'arbre. Lire (int)GetPropertyValue
        // sans garde plantait donc le scénario (Crash
        // journal 76, ligne 684) alors que le comportement
        // librairie est conforme. On connecte d'abord
        // l'arbre par le chemin client réel (AutomationElement,
        // comme la section événements plus bas), puis les
        // lectures fournisseur sont gardées : un fournisseur
        // null ou un type illisible donne une Anomalie
        // nommée, jamais un Crash. Assertions inchangées.
        string DiagFournisseurs(IRawElementProviderSimple[]? fournisseurs)
        {
            if (fournisseurs == null) return "tableau null";
            var types = new List<string>();
            foreach (IRawElementProviderSimple? f in fournisseurs)
            {
                if (f == null) { types.Add("null"); continue; }
                try
                {
                    types.Add(f.GetPropertyValue(
                        AutomationElementIdentifiers.ControlTypeProperty.Id) is int id
                        ? ((ControlType)ControlType.LookupById(id)).ProgrammaticName
                        : "type illisible");
                }
                catch (Exception ex) { types.Add(ex.GetType().Name); }
            }
            return $"{fournisseurs.Length} fournisseur(s) [{string.Join(", ", types)}]";
        }
        bool EstLien(IRawElementProviderSimple? f)
        {
            try
            {
                return f != null
                    && f.GetPropertyValue(AutomationElementIdentifiers.ControlTypeProperty.Id) is int id
                    && id == ControlType.Hyperlink.Id;
            }
            catch { return false; }
        }
        IRawElementProviderSimple FournisseurLien(ITextRangeProvider plage, string quoi)
        {
            IRawElementProviderSimple[]? fournisseurs = plage.GetChildren();
            ctx.Journal($"UIA-08 diag fournisseurs {quoi} : {DiagFournisseurs(fournisseurs)}");
            IRawElementProviderSimple? lien = fournisseurs?.FirstOrDefault(EstLien);
            return lien ?? throw new AnomalieException(
                $"RichTextBox {quoi} : fournisseur Hyperlink absent de DocumentRange.GetChildren "
                + $"({DiagFournisseurs(fournisseurs)})");
        }
        // Parité native, journal seulement : mêmes lectures
        // sur le témoin natif avant connexion client.
        var texteNatifDiag = UiaAide.MotifClient<ITextProvider>(
            peerNatif, PatternInterface.Text, "RichTextBox natif diag");
        ctx.Journal("UIA-08 diag fournisseurs témoin natif avant connexion : "
            + DiagFournisseurs(texteNatifDiag.DocumentRange!.GetChildren()));
        ctx.Journal("UIA-08 diag fournisseurs avant connexion : "
            + DiagFournisseurs(texte.DocumentRange!.GetChildren()));
        ctx.Zone.Children.Remove(natif);
        await ctx.PomperAsync();
        // Connexion par le chemin client réel : crée la
        // racine d'automatisation, l'arbre se connecte
        // (parent + hwnd), les fournisseurs deviennent
        // valides comme chez un lecteur d'écran.
        AutomationProperties.SetAutomationId(rtb, "UIA08-RTB");
        await ctx.PomperAsync();
        var elementConnexion = AutomationElement.RootElement.FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA08-RTB"));
        ctx.Verifier(elementConnexion != null,
            "RichTextBox : élément UIA introuvable par AutomationId (connexion client)");
        await ctx.PomperAsync();
        ctx.Journal("UIA-08 diag fournisseurs après connexion : "
            + DiagFournisseurs(texte.DocumentRange!.GetChildren()));
        ctx.Verifier(enfantsRtb != null
            && enfantsRtb.All(e => e.GetClassName() != "RichTextBox"),
            "RichTextBox : un RichTextBox interne paraît comme enfant UIA (Document imbriqué)");
        ctx.Verifier(enfantsRtb!.Any(e => e.GetAutomationControlType() == AutomationControlType.Hyperlink),
            "RichTextBox : lien du document absent des enfants UIA promus");
        var enfantsPlage = texte.DocumentRange!.GetChildren();
        ctx.Verifier(enfantsPlage != null && enfantsPlage.Length > 0,
            "RichTextBox : DocumentRange.GetChildren vide malgré un lien");
        var fournisseurLien = FournisseurLien(texte.DocumentRange!, "lien");
        var plageLien = texte.RangeFromChild(fournisseurLien);
        ctx.Verifier(plageLien.GetText(-1).Contains("lien externe"),
            $"RichTextBox RangeFromChild(lien) : [{plageLien.GetText(-1)}] sans le texte du lien");

        // RangeFromChild avec un enfant d'un AUTRE document :
        // InvalidOperationException (enfant invalide), pas une
        // plage étrangère qui lèvera plus tard.
        var autreRtb = new RichTextBoxCustom { Width = 400, Height = 120 };
        var docAutre = new FlowDocument();
        var paraAutre = new Paragraph();
        paraAutre.Inlines.Add(new Hyperlink(new Run("lien étranger"))
            { NavigateUri = new System.Uri("https://example.org") });
        docAutre.Blocks.Add(paraAutre);
        autreRtb.Document = docAutre;
        ctx.Zone.Children.Add(autreRtb);
        await ctx.PomperAsync();
        var texteAutre = UiaAide.MotifClient<ITextProvider>(
            UiaAide.PeerDe(autreRtb), PatternInterface.Text, "RichTextBox étranger");
        var fournisseurEtranger = FournisseurLien(texteAutre.DocumentRange!, "lien étranger");
        UiaAide.ExigerLeve<InvalidOperationException>(
            () => texte.RangeFromChild(fournisseurEtranger),
            "RichTextBox RangeFromChild(lien d'un autre document)");
        ctx.Zone.Children.Remove(autreRtb);
        await ctx.PomperAsync();

        // Même FlowDocument posé sur deux contrôles : pas
        // d'exception, le second affiche un clone lisible par
        // UIA (document déjà hébergé, audit 2026-12-05).
        var partageRtb = new RichTextBoxCustom { Width = 400, Height = 120 };
        partageRtb.Document = docLien;
        ctx.Zone.Children.Add(partageRtb);
        await ctx.PomperAsync();
        var textePartage = UiaAide.MotifClient<ITextProvider>(
            UiaAide.PeerDe(partageRtb), PatternInterface.Text, "RichTextBox document partagé");
        ctx.Verifier(textePartage.DocumentRange!.GetText(-1).Contains("lien externe"),
            "RichTextBox document partagé : le clone n'est pas lisible par UIA");
        ctx.Verifier(!ReferenceEquals(partageRtb.Document, docLien),
            "RichTextBox document partagé : Document devrait être un clone, pas l'instance hébergée ailleurs");
        ctx.Zone.Children.Remove(partageRtb);
        await ctx.PomperAsync();

        // Attributs de texte par le chemin plage.
        var plageGras = texte.DocumentRange!.FindText("motgras", false, false);
        ctx.Verifier(plageGras != null, "RichTextBox FindText(motgras) null");
        ctx.VerifierEgal(700,
            (int)plageGras!.GetAttributeValue(TextPatternIdentifiers.FontWeightAttribute.Id),
            "RichTextBox attribut FontWeight du mot gras");
        ctx.VerifierEgal(false,
            (bool)plageGras.GetAttributeValue(TextPatternIdentifiers.IsReadOnlyAttribute.Id),
            "RichTextBox attribut IsReadOnly en édition");

        // Sélection posée par une plage, relue par GetSelection.
        var plageMot = texte.DocumentRange!.Clone();
        plageMot.ExpandToEnclosingUnit(System.Windows.Automation.Text.TextUnit.Word);
        plageMot.Select();
        await ctx.PomperAsync();
        var selectionLue = texte.GetSelection();
        ctx.Verifier(selectionLue.Length == 1 && selectionLue[0].GetText(-1).Contains("avant"),
            $"RichTextBox GetSelection après Select : [{string.Join("|", selectionLue.Select(r => r.GetText(-1)))}] sans « avant »");
        ctx.Verifier(texte.GetVisibleRanges().Any(r => r.GetText(-1).Contains("avant")),
            "RichTextBox GetVisibleRanges sans le texte visible");

        // RangeFromPoint après layout : une plage (dégénérée),
        // jamais une exception de fournisseur.
        var plagePointApres = texte.RangeFromPoint(new System.Windows.Point(10, 10));
        ctx.Verifier(plagePointApres != null, "RichTextBox RangeFromPoint après layout null");

        // Scroll par le chemin client + SetFocus UIA.
        UiaAide.MotifClient<IScrollProvider>(peerRtb, PatternInterface.Scroll, "RichTextBox Scroll");
        peerRtb.SetFocus();
        await ctx.PomperAsync();
        ctx.Verifier(rtb.IsKeyboardFocusWithin,
            "RichTextBox SetFocus UIA : le focus clavier n'est pas dans le contrôle");
        ctx.Verifier(peerRtb.HasKeyboardFocus(),
            "RichTextBox HasKeyboardFocus faux après SetFocus UIA");
        ctx.Verifier(peerRtb.IsKeyboardFocusable(),
            "RichTextBox IsKeyboardFocusable faux alors que la boîte active est focusable");

        // --- RichTextBox : adaptateur périmé à la première
        // observation (audit UIA 2026-12-05, équipe C) : le
        // peer interne (et son adaptateur) est créé par
        // GetChildren, le Document est remplacé, puis la
        // première lecture DocumentRange doit rendre le
        // NOUVEAU texte.
        var rtb2 = new RichTextBoxCustom { Width = 600, Height = 200 };
        rtb2.Text = "premier texte";
        ctx.Zone.Children.Add(rtb2);
        await ctx.PomperAsync();
        AutomationPeer peerRtb2 = UiaAide.PeerDe(rtb2);
        peerRtb2.GetChildren();
        rtb2.Text = "second texte";
        await ctx.PomperAsync();
        var texte2 = UiaAide.MotifClient<ITextProvider>(peerRtb2, PatternInterface.Text, "RichTextBox première observation");
        string contenu2 = texte2.DocumentRange!.GetText(-1);
        ctx.Verifier(contenu2.Contains("second") && !contenu2.Contains("premier"),
            $"RichTextBox première observation : DocumentRange [{contenu2}] périmé");
        ctx.Zone.Children.Remove(rtb2);
        await ctx.PomperAsync();

        // --- RichTextBox : aperçu Markdown servi par le motif
        // Text (audit UIA 2026-12-05, équipe C) : le lecteur
        // d'écran lit le rendu visible (sans marqueurs), en
        // lecture seule, avec le lien navigable.
        rtb.MarkdownPreview = true;
        rtb.Text = "# Titre UIA\n\nTexte **gras** et [lien aperçu](https://example.com).";
        await ctx.PomperAsync();
        string contenuRendu = texte.DocumentRange!.GetText(-1);
        ctx.Verifier(contenuRendu.Contains("Titre UIA") && contenuRendu.Contains("gras")
            && !contenuRendu.Contains("**") && !contenuRendu.Contains("#"),
            $"RichTextBox aperçu : DocumentRange [{contenuRendu}] devrait être le rendu sans marqueurs");
        ctx.VerifierEgal(true,
            (bool)texte.DocumentRange!.GetAttributeValue(TextPatternIdentifiers.IsReadOnlyAttribute.Id),
            "RichTextBox aperçu : attribut IsReadOnly");
        var enfantsApercu = texte.DocumentRange!.GetChildren();
        ctx.Journal("UIA-08 diag fournisseurs aperçu : " + DiagFournisseurs(enfantsApercu));
        ctx.Verifier(enfantsApercu != null && enfantsApercu.Any(EstLien),
            "RichTextBox aperçu : lien du rendu absent des enfants de la plage");
        rtb.MarkdownPreview = false;
        await ctx.PomperAsync();
        ctx.Verifier(texte.DocumentRange!.GetText(-1).Contains("**"),
            "RichTextBox retour source : marqueurs Markdown absents du DocumentRange");

        // --- RichTextBox : un seul TextChanged UIA par pose
        // de Text (audit UIA 2026-12-05, équipe C : l'adaptateur
        // natif et la levée du contrôle doublaient l'événement).
        AutomationProperties.SetAutomationId(rtb, "UIA08-RTB");
        await ctx.PomperAsync();
        var elementUia = AutomationElement.RootElement.FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA08-RTB"));
        ctx.Verifier(elementUia != null, "RichTextBox : élément UIA introuvable par AutomationId");
        int evenementsTexte = 0;
        AutomationEventHandler gestionnaireTexte = (s, e) =>
        {
            if (e.EventId == TextPattern.TextChangedEvent) evenementsTexte++;
        };
        Automation.AddAutomationEventHandler(
            TextPattern.TextChangedEvent, elementUia!, TreeScope.Element, gestionnaireTexte);
        try
        {
            async System.Threading.Tasks.Task PoserEtCompter(Action pose)
            {
                evenementsTexte = 0;
                pose();
                await ctx.PomperAsync();
                await System.Threading.Tasks.Task.Delay(250);
                await ctx.PomperAsync();
            }
            // Pose de Text en mode source : remplacement du
            // Document interne. Le setter WPF détache
            // l'ancien document de l'arbre logique — sans
            // détachement préalable de l'adaptateur, chaque
            // propriété héritée qui retombe levait un
            // TextChanged UIA natif (7 mesurés, round 5).
            await PoserEtCompter(() => rtb.Text = "événement unique");
            ctx.Journal($"RichTextBox : TextChanged UIA reçus après une pose de Text : {evenementsTexte}");
            ctx.VerifierEgal(1, evenementsTexte,
                "RichTextBox : TextChanged UIA en double ou absent après une pose de Text");

            // Frappe (mutation du conteneur sans remplacement
            // de Document) : l'adaptateur natif, recréé par la
            // lecture DocumentRange, lève seul — le contrôle
            // ne doit pas doubler.
            _ = texte.DocumentRange!.GetText(-1);
            await ctx.PomperAsync();
            await PoserEtCompter(() =>
            {
                var plageFrappe = new TextRange(rtb.Document!.ContentStart, rtb.Document.ContentStart);
                plageFrappe.Text = "frappe ";
            });
            ctx.Verifier((rtb.Text ?? string.Empty).Contains("frappe"),
                "RichTextBox : frappe simulée absente de Text");
            ctx.VerifierEgal(1, evenementsTexte,
                "RichTextBox : TextChanged UIA en double ou absent après une frappe");

            // Pose de Text en aperçu Markdown : éditeur et
            // aperçu remplacent chacun leur Document — une
            // seule levée pour le changement logique. La
            // bascule de mode lève son propre TextChanged
            // (document servi changé) : elle est absorbée
            // avant le comptage.
            rtb.MarkdownPreview = true;
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            await PoserEtCompter(() => rtb.Text = "aperçu événement");
            ctx.VerifierEgal(1, evenementsTexte,
                "RichTextBox : TextChanged UIA en double ou absent après une pose de Text en aperçu");

            // Pose de Document en aperçu : même contrat.
            await PoserEtCompter(() => rtb.Document = new FlowDocument(new Paragraph(new Run("document événement"))));
            ctx.VerifierEgal(1, evenementsTexte,
                "RichTextBox : TextChanged UIA en double ou absent après une pose de Document en aperçu");

            // Bascule pendant une édition de bloc modifiée
            // (re-vérification 2026-12-05, UIA-08) : la
            // confirmation planifie la levée coalescée et la
            // bascule levait en plus en direct — 2 événements
            // pour un seul changement logique. Une seule
            // levée attendue, et le texte confirmé conservé.
            TextBox? editeurUia = await TxtAide.CommencerEditionAsync(rtb, ctx);
            ctx.Verifier(editeurUia != null,
                "RichTextBox bascule-édition : F2 n'a pas ouvert l'éditeur de bloc");
            if (editeurUia != null)
            {
                editeurUia.Text = "bloc modifié bascule";
                await ctx.PomperAsync();
                await PoserEtCompter(() => rtb.MarkdownPreview = false);
                ctx.VerifierEgal(1, evenementsTexte,
                    "RichTextBox : TextChanged UIA en double ou absent après bascule pendant édition modifiée");
                ctx.Verifier((rtb.Text ?? string.Empty).Contains("bloc modifié bascule"),
                    "RichTextBox : confirmation pendant bascule perdue");
            }
            else
            {
                rtb.MarkdownPreview = false;
                await ctx.PomperAsync();
            }

            // Pose de Document en source : même contrat.
            await PoserEtCompter(() => rtb.Document = new FlowDocument(new Paragraph(new Run("document source"))));
            ctx.VerifierEgal(1, evenementsTexte,
                "RichTextBox : TextChanged UIA en double ou absent après une pose de Document en source");

            // Pose de Document au même texte, mise en forme
            // différente (re-vérification 2026-12-05) : le
            // remplacement d'instance lève une fois, comme
            // une frappe formatage-seul — avant, zéro levée.
            await PoserEtCompter(() => rtb.Document = new FlowDocument(
                new Paragraph(new Run("document source") { FontWeight = FontWeights.Bold })));
            ctx.VerifierEgal(1, evenementsTexte,
                "RichTextBox : TextChanged UIA absent après pose de Document même texte, gras différent");

            // Bascule seule : le document servi change de
            // boîte, une levée.
            await PoserEtCompter(() => rtb.MarkdownPreview = true);
            ctx.VerifierEgal(1, evenementsTexte,
                "RichTextBox : TextChanged UIA en double ou absent après bascule source vers aperçu");
            rtb.MarkdownPreview = false;
            await ctx.PomperAsync();
        }
        finally
        {
            Automation.RemoveAutomationEventHandler(
                TextPattern.TextChangedEvent, elementUia!, gestionnaireTexte);
        }
        ctx.Journal($"⏱ Section RichTextBox UIA-08 : {Environment.TickCount64 - debutSectionRtb} ms");
    }
}

// =====================================================================
// UIA-14 — Peers valeur/range : contrats fins (audit UIA 2026-12-05,
// équipe A). Exceptions du bon type, invariants de plage,
// événements PropertyChanged par le chemin client, enfants
// composites et préservation des Bindings.
// =====================================================================
public sealed class UiaContratsValeurRange : ScenarioBase
{
    public override string Id => "UIA-14";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Peers valeur/range : exceptions, invariants, événements, enfants";
    public override string Controle => "SliderCustom, NumericUpDownCustom, RatingCustom, ProgressBarCustom, PaginationCustom, RangeSliderCustom, ComboBoxCustom, DatePickerCustom, TagBoxCustom, PasswordBoxCustom";
    public override string Description =>
        "Chemin client complet : SetValue hors bornes/désactivé/NaN lève le bon type d'exception, les invariants RangeValue tiennent (Pagination sans pages, RangeSlider), les événements UIA partent une fois, les enfants composites sont dans l'arbre et un Binding TwoWay survit à Expand.";

    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 2 373 ms, 373 ms au-dessus du défaut). Dominant :
    // 29 pompes layout/rendu sur 10 contrôles (chaque pose
    // UIA est suivie d'une pompe pour laisser le layout se
    // stabiliser) — coût de harnais sur machine lente, les
    // opérations UIA sont O(1). Aucun coût structurel.
    // Lot 263 : plafond INCHANGÉ malgré le Lent local du
    // 2026-12-13 (jugée 5 367 / 4 000, événements reçus) :
    // le tronçon ComboBox/DatePicker/PasswordBox après
    // TagBox coûte ~4 263 ms sans ligne de journal, le
    // mécanisme n'est pas prouvé — chronos de segment
    // journal-seul ajoutés ci-dessous, décision
    // plafond/Lent OK après mesure (rapport lot 263).
    public override long SeuilLentMs => 4000;
    // Lot 263 : attente bornée sur compteur (15 s) +
    // bras D/N/S du piège contexte sur expiration ne
    // tiennent pas dans le Timeout défaut de 30 s — un
    // vrai échec deviendrait Gel au lieu d'Anomalie
    // (déjà vrai avant avec le fantôme F de 20 s).
    // 90 s = base + attente + piège, marge nommée ;
    // aucun seuil Lent touché.
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    private sealed class SourceOuverture : System.ComponentModel.INotifyPropertyChanged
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

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Budget d'attente bornée sur compteur partagé
        // par les phases événements (lot 263).
        var budgetAttente14 = new PiegePortesUia.BudgetAttenteUia();
        // Chronos de segments complets (lot 264, journal-seul) :
        // le journal local du 2026-12-13 (jugée 9 293/4 000,
        // événements <= 328 ms, combo 87/date 135 innocentés)
        // concentre ~8 276 ms en deux blocs sans ligne : début
        // -> seuils PIEGE-PORTES (4 195 ms, contient l'ajout du
        // handler client NUM) et exclusion portes TAGS -> ligne
        // combo (4 081 ms, contient le retrait du handler TAGS
        // + combo 87). Chaque segment ci-dessous est journalisé
        // immédiatement, INCLUS dans la durée jugée (aucune
        // exclusion, aucune assertion ni plafond touchés) : le
        // prochain journal nomme le bloc dominant avant toute
        // décision d'exclusion/plafond (Samuel).
        var chronoSegments14 = System.Diagnostics.Stopwatch.StartNew();
        void MarquerSegment14(string nom)
        {
            ctx.Journal($"PIEGE-UIA14-CHRONOS {nom}={chronoSegments14.ElapsedMilliseconds} ms (journal-seul, inclus dans la jugée)");
            chronoSegments14.Restart();
        }
        // --- SliderCustom (peer RangeBase de base) : hors bornes
        // = ArgumentOutOfRangeException (parité RangeBase),
        // désactivé = ElementNotEnabledException.
        var slider = new SliderCustom { Minimum = 0, Maximum = 100, Value = 10 };
        ctx.Zone.Children.Add(slider);
        await ctx.PomperAsync();
        var plageSlider = UiaAide.MotifClient<IRangeValueProvider>(
            UiaAide.PeerDe(slider), PatternInterface.RangeValue, "SliderCustom");
        UiaAide.ExigerLeve<ArgumentOutOfRangeException>(() => plageSlider.SetValue(150),
            "SliderCustom SetValue hors bornes");
        slider.IsEnabled = false;
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => plageSlider.SetValue(50),
            "SliderCustom SetValue désactivé");
        slider.IsEnabled = true;

        // --- NumericUpDown : exceptions et parsing culture.
        var numerique = new NumericUpDownCustom { Minimum = 0, Maximum = 100, Value = 10, Increment = 0 };
        ctx.Zone.Children.Add(numerique);
        await ctx.PomperAsync();
        AutomationPeer peerNumerique = UiaAide.PeerDe(numerique);
        var plageNumerique = UiaAide.MotifClient<IRangeValueProvider>(peerNumerique, PatternInterface.RangeValue, "NumericUpDown");
        var valeurNumerique = UiaAide.MotifClient<IValueProvider>(peerNumerique, PatternInterface.Value, "NumericUpDown");
        ctx.VerifierEgal(0.0, plageNumerique.SmallChange, "NumericUpDown SmallChange avec Increment = 0");
        UiaAide.ExigerLeve<ArgumentException>(() => valeurNumerique.SetValue("NaN"),
            "NumericUpDown SetValue NaN");
        UiaAide.ExigerLeve<ArgumentNullException>(() => valeurNumerique.SetValue(null!),
            "NumericUpDown SetValue null");
        var cultureAvant = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture =
                System.Globalization.CultureInfo.GetCultureInfo("fr-CA");
            valeurNumerique.SetValue("1,5");
            await ctx.PomperAsync();
            ctx.VerifierEgal(1.5, numerique.Value, "NumericUpDown SetValue fr-CA « 1,5 »");
        }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = cultureAvant; }
        numerique.IsEnabled = false;
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => plageNumerique.SetValue(5),
            "NumericUpDown RangeValue.SetValue désactivé");
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => valeurNumerique.SetValue("5"),
            "NumericUpDown Value.SetValue désactivé");
        numerique.IsEnabled = true;

        // --- Rating : lecture seule propre et demi-étoiles.
        var note = new RatingCustom { Maximum = 5, Value = 2, AllowHalfIcons = true };
        ctx.Zone.Children.Add(note);
        await ctx.PomperAsync();
        var plageNote = UiaAide.MotifClient<IRangeValueProvider>(
            UiaAide.PeerDe(note), PatternInterface.RangeValue, "Rating");
        ctx.VerifierEgal(0.5, plageNote.SmallChange, "Rating SmallChange demi-étoiles");
        note.IsReadOnly = true;
        await ctx.PomperAsync();
        ctx.Verifier(plageNote.IsReadOnly, "Rating : IsReadOnly UIA devrait suivre IsReadOnly");
        UiaAide.ExigerLeve<InvalidOperationException>(() => plageNote.SetValue(4),
            "Rating SetValue en lecture seule");
        note.IsReadOnly = false;

        // --- ProgressBar : indéterminé = pas de motif RangeValue
        // (parité ProgressBarAutomationPeer) ; pas = NaN.
        var barre = new ProgressBarCustom { Minimum = 0, Maximum = 100, Value = 40 };
        ctx.Zone.Children.Add(barre);
        await ctx.PomperAsync();
        AutomationPeer peerBarre = UiaAide.PeerDe(barre);
        var plageBarre = UiaAide.MotifClient<IRangeValueProvider>(peerBarre, PatternInterface.RangeValue, "ProgressBar");
        ctx.Verifier(double.IsNaN(plageBarre.SmallChange), "ProgressBar SmallChange devrait être NaN (parité base)");
        barre.IsIndeterminate = true;
        await ctx.PomperAsync();
        ctx.Verifier(peerBarre.GetPattern(PatternInterface.RangeValue) == null,
            "ProgressBar indéterminée : RangeValue devrait être absent");
        barre.IsIndeterminate = false;

        // --- Pagination sans pages : invariant [1,1], Value = 1.
        var pagination = new PaginationCustom { TotalPages = 0 };
        ctx.Zone.Children.Add(pagination);
        await ctx.PomperAsync();
        var plagePagination = UiaAide.MotifClient<IRangeValueProvider>(
            UiaAide.PeerDe(pagination), PatternInterface.RangeValue, "Pagination");
        ctx.VerifierEgal(1.0, plagePagination.Minimum, "Pagination TotalPages=0 Minimum");
        ctx.VerifierEgal(1.0, plagePagination.Maximum, "Pagination TotalPages=0 Maximum");
        ctx.Verifier(plagePagination.Value >= plagePagination.Minimum
                     && plagePagination.Value <= plagePagination.Maximum,
            "Pagination TotalPages=0 : Value hors de [Minimum, Maximum]");

        // --- RangeSlider : Maximum RangeValue = borne haute,
        // SetValue strict, paire inversée refusée.
        var plageDouble = new RangeSliderCustom { Minimum = 0, Maximum = 100, LowerValue = 20, UpperValue = 80 };
        ctx.Zone.Children.Add(plageDouble);
        await ctx.PomperAsync();
        AutomationPeer peerPlage = UiaAide.PeerDe(plageDouble);
        var rangePlage = UiaAide.MotifClient<IRangeValueProvider>(peerPlage, PatternInterface.RangeValue, "RangeSlider");
        var valeurPlage = UiaAide.MotifClient<IValueProvider>(peerPlage, PatternInterface.Value, "RangeSlider");
        ctx.VerifierEgal(80.0, rangePlage.Maximum, "RangeSlider RangeValue Maximum = borne haute");
        UiaAide.ExigerLeve<ArgumentOutOfRangeException>(() => rangePlage.SetValue(85),
            "RangeSlider SetValue au-dessus de la borne haute");
        UiaAide.ExigerLeve<ArgumentException>(() => valeurPlage.SetValue("90 - 10"),
            "RangeSlider paire inversée");

        MarquerSegment14("sliderNumericRatingProgressPaginationRange");
        // --- Événements UIA par le chemin client : Value et
        // Name partent quand la valeur change en code ;
        // IsReadOnly part quand IsEnabled bascule.
        numerique.Value = 10;
        AutomationProperties.SetAutomationId(numerique, "UIA14-NUM");
        await ctx.PomperAsync();
        var elementNumerique = AutomationElement.RootElement.FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA14-NUM"));
        ctx.Verifier(elementNumerique != null, "NumericUpDown : AutomationElement introuvable");
        MarquerSegment14("poseIdPompeFindFirstNum");
        int evValeur = 0, evNom = 0, evLectureSeule = 0;
        var enrContexteNum = new PiegePortesUia.EnregistreurContexteUia();
        AutomationPropertyChangedEventHandler gestionnaire = (s, e) =>
        {
            enrContexteNum.Noter(e);
            if (e.Property == ValuePattern.ValueProperty) evValeur++;
            else if (e.Property == AutomationElement.NameProperty) evNom++;
            else if (e.Property == RangeValuePattern.IsReadOnlyProperty) evLectureSeule++;
        };
        Automation.AddAutomationPropertyChangedEventHandler(elementNumerique!, TreeScope.Element,
            gestionnaire, ValuePattern.ValueProperty, AutomationElement.NameProperty,
            RangeValuePattern.IsReadOnlyProperty);
        MarquerSegment14("addHandlerNum");
        // Piège PIEGE-PORTES (journal-seul) : état des portes
        // aux instants abonnement / mutation / après pompes.
        PiegePortesUia.JournaliserSeuils(ctx, "UIA-14");
        var portesAbonnementNum = PiegePortesUia.Lire(ctx, "UIA14-NUM", "abonnement", numerique, elementNumerique);
        try
        {
            long mutationTickNum = Environment.TickCount64;
            numerique.Value = 33;
            var portesLeveeNum = PiegePortesUia.Lire(ctx, "UIA14-NUM", "apresMutation", numerique, elementNumerique);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            ctx.Journal($"NumericUpDown : événements Value={evValeur}, Name={evNom} après Value = 33");
            // Attente bornée sur compteur (lot 263) : la
            // fenêtre fixe ci-dessus est inchangée ; si
            // Value/Name ne sont pas encore livrés par le
            // cœur, attendre le compteur (borne 15 s
            // depuis la mutation, latence journalisée).
            await PiegePortesUia.AttendreCompteurUiaAsync(ctx, "UIA14-NUM",
                mutationTickNum, budgetAttente14,
                () => evValeur >= 1 && evNom >= 1,
                () => $"Value={evValeur} Name={evNom}",
                stabilisationExacte: false);
            // Piège PIEGE-CONTEXTE-UIA (lot 262, journal-seul) :
            // après la fenêtre jugée, avant les vérifications
            // qui lèvent ; compteur jugé restauré par le piège.
            int evValeurJugeContexteNum = evValeur, evNomJugeContexteNum = evNom;
            await PiegePortesUia.PiegeContexteUiaAsync(ctx, "UIA14-NUM",
                elementNumerique, numerique,
                ValuePattern.ValueProperty, "10", "33",
                enrContexteNum, mutationTickNum,
                evValeurJugeContexteNum + evNomJugeContexteNum,
                evValeurJugeContexteNum < 1 || evNomJugeContexteNum < 1,
                () => evValeur + evNom,
                () => { evValeur = evValeurJugeContexteNum; evNom = evNomJugeContexteNum; },
                gestionnaire,
                new[] { ValuePattern.ValueProperty, AutomationElement.NameProperty, RangeValuePattern.IsReadOnlyProperty },
                async () =>
                {
                    long tickAge = Environment.TickCount64;
                    numerique.Value = 34;
                    await ctx.PomperAsync();
                    await System.Threading.Tasks.Task.Delay(250);
                    await ctx.PomperAsync();
                    numerique.Value = 33;
                    await ctx.PomperAsync();
                    return tickAge;
                },
                retraitDefinitifSiDeficient: true);
            ctx.Verifier(evValeurJugeContexteNum >= 1, "NumericUpDown : aucun événement Value UIA après changement en code");
            ctx.Verifier(evNomJugeContexteNum >= 1, "NumericUpDown : aucun événement Name UIA (le nom par défaut porte la valeur)");
            MarquerSegment14("numMutationFenetreAttenteContexte");
            var portesPompesNum = PiegePortesUia.Lire(ctx, "UIA14-NUM", "apresPompes", numerique, elementNumerique);
            // Piège PIEGE-PORTES : InvalidatePeer harnais
            // (sondage Name) puis 2e mutation ; compteurs
            // jugés restaurés, temps exclu de la jugée.
            var chronoPortesNum = System.Diagnostics.Stopwatch.StartNew();
            int evValeurJugeNum = evValeur, evNomJugeNum = evNom;
            FrameworkElementAutomationPeer.FromElement(numerique)?.InvalidatePeer();
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int evInvalValeurNum = evValeur - evValeurJugeNum;
            int evInvalNomNum = evNom - evNomJugeNum;
            int avant2ValeurNum = evValeur, avant2NomNum = evNom;
            numerique.Value = 34;
            var portesLevee2Num = PiegePortesUia.Lire(ctx, "UIA14-NUM", "apresMutation2", numerique, elementNumerique);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int ev2ValeurNum = evValeur - avant2ValeurNum;
            int ev2NomNum = evNom - avant2NomNum;
            ctx.Journal($"PIEGE-PORTES UIA14-NUM Name : juge={evNomJugeNum} inval={evInvalNomNum} mutation2={ev2NomNum} (sondage couvre Name, pas Value)");
            PiegePortesUia.JournaliserVerdict(ctx, "UIA14-NUM", portesAbonnementNum.Listener, portesLeveeNum,
                evValeurJugeNum, evInvalValeurNum, ev2ValeurNum, "Name (Value non sondée)");
            numerique.Value = 33;
            await ctx.PomperAsync();
            evValeur = evValeurJugeNum;
            evNom = evNomJugeNum;
            chronoPortesNum.Stop();
            ctx.ExclureTempsJournalSeul(chronoPortesNum.ElapsedMilliseconds
                + portesAbonnementNum.DureeMs + portesLeveeNum.DureeMs
                + portesPompesNum.DureeMs + portesLevee2Num.DureeMs, "piège PIEGE-PORTES UIA14-NUM");
            long mutationTickLectureSeule = Environment.TickCount64;
            numerique.IsEnabled = false;
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            await PiegePortesUia.AttendreCompteurUiaAsync(ctx, "UIA14-LECTURESEULE",
                mutationTickLectureSeule, budgetAttente14,
                () => evLectureSeule >= 1,
                () => $"IsReadOnly={evLectureSeule}",
                stabilisationExacte: false);
            ctx.Verifier(evLectureSeule >= 1, "NumericUpDown : aucun événement IsReadOnly UIA après désactivation");
            numerique.IsEnabled = true;
            MarquerSegment14("numPortesExcluLectureSeule");
        }
        finally
        {
            Automation.RemoveAutomationPropertyChangedEventHandler(elementNumerique!, gestionnaire);
            MarquerSegment14("removeHandlerNum");
        }

        // --- TagBox : un remplacement UIA = un seul événement Value.
        var tags = new TagBoxCustom();
        ctx.Zone.Children.Add(tags);
        await ctx.PomperAsync();
        AutomationPeer peerTags = UiaAide.PeerDe(tags);
        var valeurTags = UiaAide.MotifClient<IValueProvider>(peerTags, PatternInterface.Value, "TagBox");
        AutomationProperties.SetAutomationId(tags, "UIA14-TAGS");
        await ctx.PomperAsync();
        var elementTags = AutomationElement.RootElement.FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA14-TAGS"));
        ctx.Verifier(elementTags != null, "TagBox : AutomationElement introuvable");
        MarquerSegment14("setupTagsPompeFindFirst");
        int evTags = 0;
        var enrContexteTags14 = new PiegePortesUia.EnregistreurContexteUia();
        AutomationPropertyChangedEventHandler gestionnaireTags = (s, e) =>
        {
            enrContexteTags14.Noter(e);
            if (e.Property == ValuePattern.ValueProperty) evTags++;
        };
        Automation.AddAutomationPropertyChangedEventHandler(elementTags!, TreeScope.Element,
            gestionnaireTags, ValuePattern.ValueProperty);
        MarquerSegment14("addHandlerTags");
        var portesAbonnementTags14 = PiegePortesUia.Lire(ctx, "UIA14-TAGS", "abonnement", tags, elementTags);
        try
        {
            long mutationTickTags14 = Environment.TickCount64;
            valeurTags.SetValue("alpha, beta, gamma");
            var portesLeveeTags14 = PiegePortesUia.Lire(ctx, "UIA14-TAGS", "apresMutation", tags, elementTags);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            ctx.Journal($"TagBox : événements Value après SetValue de 3 tags : {evTags}");
            // Attente bornée (lot 263), compte exact :
            // stabilisation 250 ms si atteint en extension.
            await PiegePortesUia.AttendreCompteurUiaAsync(ctx, "UIA14-TAGS",
                mutationTickTags14, budgetAttente14,
                () => evTags >= 1,
                () => $"Value={evTags}",
                stabilisationExacte: true);
            // Piège PIEGE-CONTEXTE-UIA (lot 262, journal-seul).
            int evTagsJugeContexte14 = evTags;
            await PiegePortesUia.PiegeContexteUiaAsync(ctx, "UIA14-TAGS",
                elementTags, tags,
                ValuePattern.ValueProperty, "", "alpha, beta, gamma",
                enrContexteTags14, mutationTickTags14,
                evTagsJugeContexte14, evTagsJugeContexte14 != 1,
                () => evTags,
                () => { evTags = evTagsJugeContexte14; },
                gestionnaireTags,
                new[] { ValuePattern.ValueProperty },
                async () =>
                {
                    long tickAge = Environment.TickCount64;
                    valeurTags.SetValue("alpha, beta");
                    await ctx.PomperAsync();
                    await System.Threading.Tasks.Task.Delay(250);
                    await ctx.PomperAsync();
                    valeurTags.SetValue("alpha, beta, gamma");
                    await ctx.PomperAsync();
                    return tickAge;
                },
                retraitDefinitifSiDeficient: true);
            ctx.VerifierEgal(1, evTagsJugeContexte14, "TagBox : SetValue devrait lever exactement un événement Value");
            ctx.Verifier(valeurTags.Value.Contains("beta"), $"TagBox Value après SetValue : [{valeurTags.Value}]");
            MarquerSegment14("tagsMutationFenetreAttenteContexte");
            var portesPompesTags14 = PiegePortesUia.Lire(ctx, "UIA14-TAGS", "apresPompes", tags, elementTags);
            // Piège PIEGE-PORTES : sondage (Value non sondée :
            // delta attendu 0) puis 2e SetValue.
            var chronoPortesTags14 = System.Diagnostics.Stopwatch.StartNew();
            int evTagsJuge14 = evTags;
            FrameworkElementAutomationPeer.FromElement(tags)?.InvalidatePeer();
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int evInvalTags14 = evTags - evTagsJuge14;
            int avant2Tags14 = evTags;
            valeurTags.SetValue("alpha, beta");
            var portesLevee2Tags14 = PiegePortesUia.Lire(ctx, "UIA14-TAGS", "apresMutation2", tags, elementTags);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int ev2Tags14 = evTags - avant2Tags14;
            PiegePortesUia.JournaliserVerdict(ctx, "UIA14-TAGS", portesAbonnementTags14.Listener, portesLeveeTags14,
                evTagsJuge14, evInvalTags14, ev2Tags14, "aucune (Value)");
            valeurTags.SetValue("alpha, beta, gamma");
            await ctx.PomperAsync();
            evTags = evTagsJuge14;
            chronoPortesTags14.Stop();
            ctx.ExclureTempsJournalSeul(chronoPortesTags14.ElapsedMilliseconds
                + portesAbonnementTags14.DureeMs + portesLeveeTags14.DureeMs
                + portesPompesTags14.DureeMs + portesLevee2Tags14.DureeMs, "piège PIEGE-PORTES UIA14-TAGS");
            MarquerSegment14("tagsPortesExclu");
        }
        finally
        {
            Automation.RemoveAutomationPropertyChangedEventHandler(elementTags!, gestionnaireTags);
            MarquerSegment14("removeHandlerTags");
        }

        // Chronos de segment journal-seul (lot 263) :
        // le Lent local du 2026-12-13 (jugée 5 367/4 000)
        // concentre ~4 263 ms dans ce tronçon sans ligne
        // de journal ; mêmes opérations, aucune assertion
        // ni plafond touchés, le prochain journal nomme
        // le bloc dominant avant toute décision plafond.
        var chronoSegment14 = System.Diagnostics.Stopwatch.StartNew();
        // --- ComboBox : liste ouverte, items directs sous
        // le peer ComboBox (VAL-65, option B : un seul
        // fournisseur Selection, le ComboBox lui-même, comme
        // le ComboBox natif — aucun nœud List enfant) ;
        // Expand UIA préserve un Binding TwoWay.
        var source = new SourceOuverture();
        var combo = new ComboBoxCustom { ItemsSource = new[] { "Pomme", "Poire", "Pomme" } };
        combo.SetBinding(ComboBoxCustom.IsDropDownOpenProperty,
            new System.Windows.Data.Binding(nameof(SourceOuverture.Ouvert))
            { Source = source, Mode = System.Windows.Data.BindingMode.TwoWay });
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        AutomationPeer peerCombo = UiaAide.PeerDe(combo);
        var expansionCombo = UiaAide.MotifClient<IExpandCollapseProvider>(
            peerCombo, PatternInterface.ExpandCollapse, "ComboBox");
        expansionCombo.Expand();
        await ctx.PomperAsync();
        ctx.Verifier(source.Ouvert, "ComboBox : Expand UIA n'a pas poussé la source du Binding");
        bool enfantSelection = false;
        var itemsOuverts = new List<AutomationPeer>();
        foreach (AutomationPeer enfant in peerCombo.GetChildren())
        {
            if (enfant.GetPattern(PatternInterface.Selection) != null) enfantSelection = true;
            if (enfant.GetPattern(PatternInterface.SelectionItem) != null) itemsOuverts.Add(enfant);
        }
        ctx.Verifier(!enfantSelection,
            "ComboBox ouvert : un enfant porte Selection (second fournisseur, forme List rejetée VAL-65 B)");
        ctx.VerifierEgal(3, itemsOuverts.Count,
            "ComboBox ouvert : peers d'items directs absents (un lecteur d'écran ne voit aucun choix)");
        ctx.VerifierEgal("Pomme", itemsOuverts[0].GetName(), "ComboBox ouvert : nom du 1er item direct");
        ctx.VerifierEgal(3, itemsOuverts[2].GetPositionInSet(), "ComboBox ouvert : PositionInSet du 3e item direct");
        var selectionOuverte = UiaAide.MotifClient<ISelectionProvider>(
            peerCombo, PatternInterface.Selection, "ComboBox ouvert");
        ctx.VerifierEgal(0, selectionOuverte.GetSelection().Length,
            "ComboBox ouvert : GetSelection non vide sans sélection");
        var itemOuvert = UiaAide.MotifClient<ISelectionItemProvider>(
            itemsOuverts[2], PatternInterface.SelectionItem, "ComboBox ouvert item 3");
        itemOuvert.Select();
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, combo.SelectedIndex,
            "ComboBox ouvert : Select du 2e « Pomme » direct n'a pas choisi l'index 2 (doublon confondu)");
        ctx.VerifierEgal(1, selectionOuverte.GetSelection().Length,
            "ComboBox ouvert : GetSelection après Select direct");
        ctx.Verifier(itemsOuverts[2].GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider siOuvert && siOuvert.IsSelected,
            "ComboBox ouvert : IsSelected faux sur le peer direct du 3e item après Select");
        ctx.Verifier(combo.IsDropDownOpen, "ComboBox ouvert : Select direct a fermé la liste");
        source.Ouvert = false;
        await ctx.PomperAsync();
        ctx.Verifier(!combo.IsDropDownOpen, "ComboBox : le Binding IsDropDownOpen est mort après Expand UIA");
        var valeurCombo = UiaAide.MotifClient<IValueProvider>(peerCombo, PatternInterface.Value, "ComboBox");
        valeurCombo.SetValue("poire");
        await ctx.PomperAsync();
        ctx.VerifierEgal("Poire", combo.SelectedItem as string, "ComboBox SetValue insensible à la casse");

        ctx.Journal($"PIEGE-UIA14-SEGMENTS combo={chronoSegment14.ElapsedMilliseconds} ms");
        chronoSegment14.Restart();
        // --- DatePicker ouvert : le calendrier est un enfant UIA.
        var date = new DatePickerCustom();
        ctx.Zone.Children.Add(date);
        await ctx.PomperAsync();
        AutomationPeer peerDate = UiaAide.PeerDe(date);
        var expansionDate = UiaAide.MotifClient<IExpandCollapseProvider>(
            peerDate, PatternInterface.ExpandCollapse, "DatePicker");
        expansionDate.Expand();
        await ctx.PomperAsync();
        bool enfantCalendrier = false;
        foreach (AutomationPeer enfant in peerDate.GetChildren())
            if (enfant.GetAutomationControlType() == AutomationControlType.Calendar) enfantCalendrier = true;
        ctx.Verifier(enfantCalendrier, "DatePicker ouvert : aucun enfant UIA de type Calendar");
        expansionDate.Collapse();
        await ctx.PomperAsync();

        ctx.Journal($"PIEGE-UIA14-SEGMENTS date={chronoSegment14.ElapsedMilliseconds} ms");
        chronoSegment14.Restart();
        // --- PasswordBox : Text/Scroll délégués, SetFocus réel.
        var motDePasse = new PasswordBoxCustom();
        ctx.Zone.Children.Add(motDePasse);
        await ctx.PomperAsync();
        AutomationPeer peerMdp = UiaAide.PeerDe(motDePasse);
        ctx.Verifier(peerMdp.GetPattern(PatternInterface.Text) != null,
            "PasswordBox : motif Text absent (délégation au champ interne)");
        ctx.Verifier(peerMdp.GetPattern(PatternInterface.Scroll) != null,
            "PasswordBox : motif Scroll absent (délégation au champ interne)");
        peerMdp.SetFocus();
        await ctx.PomperAsync();
        ctx.Verifier(peerMdp.HasKeyboardFocus(), "PasswordBox : HasKeyboardFocus faux après SetFocus UIA");
        ctx.Verifier(peerMdp.IsKeyboardFocusable(), "PasswordBox : IsKeyboardFocusable faux (composite)");
        ctx.Journal($"PIEGE-UIA14-SEGMENTS password={chronoSegment14.ElapsedMilliseconds} ms");
        MarquerSegment14("comboDatePassword");

        // Discriminant PIEGE-QUANTUM-UIA (lot 266,
        // journal-seul, après toutes les phases jugées,
        // temps exclu, aucune assertion) : les quanta
        // Add/Remove client ~4 000 ms (UIA-13 add 4 002
        // + remove 3 995, jugée 11 146/3 700 ; UIA-14
        // add Num 4 001 + remove Tags 3 994, jugée
        // 9 236/4 000 ; parité native handler 3 985)
        // sont payés par le client harnais sur le thread
        // UI, qui est aussi le thread fournisseur dans
        // ce processus. Hypothèse à discriminer : le
        // cœur attend la réponse du fournisseur, bloqué
        // par l'appel synchrone du client sur le même
        // thread, jusqu'à un quantum ~4 s ; un client
        // réel (lecteur d'écran) s'abonne depuis un
        // autre thread/processus pendant que le thread
        // UI pompe. Bras FOND : Add/Remove
        // PropertyChanged Value sur le même élément
        // TagBox depuis un thread de fond, thread UI en
        // pompe pendant l'appel, mutation + fenêtre
        // jugée entre les deux, événements comptés.
        // Bras SYNC témoin ensuite, même élément, même
        // mutation aller-retour, appels sur le thread
        // UI comme les phases jugées (contrôle d'ordre :
        // si FOND rapide puis SYNC lent, l'effet n'est
        // pas un réchauffement d'avis). Lectures
        // pré-enregistrées : addFond+removeFond
        // <= 500 ms avec evenementsFond >= 1 et
        // addSync ou removeSync >= 3 000 ms => blocage
        // thread UI confirmé, levier sincère candidat
        // au lot suivant (abonnement client depuis un
        // thread de fond, await avant la mutation,
        // temps jugé incluant l'attente réelle, aucune
        // exclusion, assertions inchangées ; gain
        // attendu ~7 997 ms UIA-13 -> jugée ~3 149 et
        // ~7 995 ms UIA-14 -> jugée ~1 241, sous les
        // plafonds) ; fond et sync tous deux ~4 000 ms
        // => quantum cœur indépendant du thread, aucun
        // levier sincère connu (pré-abonnement hors
        // jugée = exclusion déguisée, non appliqué),
        // décision Samuel chiffrée ; fond rapide mais
        // sync rapide aussi => quantum absent ce run
        // (avis chaud / environnement), indécis,
        // rejouer ; un seul des deux appels fond rapide
        // => levier partiel insuffisant seul (UIA-13
        // jugée ~7 150, UIA-14 ~5 240, toujours Lent).
        // État TagBox restauré, handlers toujours
        // retirés, exception = ligne nommée, verdict
        // inchangé.
        var chronoQuantum14 = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            ctx.Journal("PIEGE-QUANTUM-UIA lectures pré-enregistrées (lot 266) : fond (Add/Remove thread de fond, UI en pompe) <= 500 ms au total, événements >= 1, et sync témoin >= 3 000 ms sur au moins un appel => blocage thread UI/fournisseur même processus confirmé, abonnement client thread de fond = levier sincère candidat (await avant mutation, aucune exclusion) ; fond et sync ~4 000 ms => quantum cœur indépendant du thread, aucun levier sincère, décision Samuel ; fond et sync rapides => quantum absent ce run, indécis ; un seul appel fond rapide => levier partiel insuffisant seul ; journal-seul, temps exclu, aucune assertion, verdict UIA-14 inchangé");
            int evQuantumFond = 0, evQuantumSync = 0;
            AutomationPropertyChangedEventHandler gestionnaireQuantumFond = (_, e) =>
            {
                if (e.Property == ValuePattern.ValueProperty)
                    System.Threading.Interlocked.Increment(ref evQuantumFond);
            };
            AutomationPropertyChangedEventHandler gestionnaireQuantumSync = (_, e) =>
            {
                if (e.Property == ValuePattern.ValueProperty)
                    System.Threading.Interlocked.Increment(ref evQuantumSync);
            };
            async System.Threading.Tasks.Task<long> MesurerFondQuantumAsync(System.Action action)
            {
                var tache = System.Threading.Tasks.Task.Run(action);
                long debut = Environment.TickCount64;
                while (!tache.IsCompleted
                    && Environment.TickCount64 - debut < 10000
                    && !ctx.Annulation.IsCancellationRequested)
                {
                    await ctx.PomperAsync();
                    await System.Threading.Tasks.Task.Delay(25);
                }
                await tache;
                return Environment.TickCount64 - debut;
            }
            long addFond = -1, removeFond = -1, addSync = -1, removeSync = -1;
            try
            {
                addFond = await MesurerFondQuantumAsync(() =>
                    Automation.AddAutomationPropertyChangedEventHandler(elementTags!,
                        TreeScope.Element, gestionnaireQuantumFond, ValuePattern.ValueProperty));
                valeurTags.SetValue("alpha, beta");
                await ctx.PomperAsync();
                await System.Threading.Tasks.Task.Delay(250);
                await ctx.PomperAsync();
                long debutSondageFond = Environment.TickCount64;
                while (System.Threading.Volatile.Read(ref evQuantumFond) < 1
                    && Environment.TickCount64 - debutSondageFond < 5000
                    && !ctx.Annulation.IsCancellationRequested)
                    await System.Threading.Tasks.Task.Delay(50);
            }
            finally
            {
                removeFond = await MesurerFondQuantumAsync(() =>
                    Automation.RemoveAutomationPropertyChangedEventHandler(elementTags!,
                        gestionnaireQuantumFond));
            }
            try
            {
                var chronoSyncQuantum = System.Diagnostics.Stopwatch.StartNew();
                Automation.AddAutomationPropertyChangedEventHandler(elementTags!,
                    TreeScope.Element, gestionnaireQuantumSync, ValuePattern.ValueProperty);
                addSync = chronoSyncQuantum.ElapsedMilliseconds;
                valeurTags.SetValue("alpha, beta, gamma");
                await ctx.PomperAsync();
                await System.Threading.Tasks.Task.Delay(250);
                await ctx.PomperAsync();
                long debutSondageSync = Environment.TickCount64;
                while (System.Threading.Volatile.Read(ref evQuantumSync) < 1
                    && Environment.TickCount64 - debutSondageSync < 5000
                    && !ctx.Annulation.IsCancellationRequested)
                    await System.Threading.Tasks.Task.Delay(50);
            }
            finally
            {
                var chronoSyncQuantum = System.Diagnostics.Stopwatch.StartNew();
                Automation.RemoveAutomationPropertyChangedEventHandler(elementTags!,
                    gestionnaireQuantumSync);
                removeSync = chronoSyncQuantum.ElapsedMilliseconds;
            }
            ctx.Journal($"PIEGE-QUANTUM-UIA UIA14-TAGS addFond={addFond} removeFond={removeFond} evenementsFond={evQuantumFond} addSync={addSync} removeSync={removeSync} evenementsSync={evQuantumSync} (journal-seul, temps exclu)");
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-QUANTUM-UIA UIA14-TAGS abandonné : {ex.GetType().Name} {ex.Message.Replace("\r", " ").Replace("\n", " ")} (journal-seul, verdict inchangé)");
        }
        finally
        {
            ctx.ExclureTempsJournalSeul(chronoQuantum14.ElapsedMilliseconds,
                "discriminant PIEGE-QUANTUM-UIA UIA14-TAGS (lot 266)");
        }
    }
}

// =====================================================================
// UIA-09 — Button / CheckBox / RadioButton / ToggleSwitch :
// motifs hérités par le chemin client, désactivés, 3 états,
// IsLoading (audit UIA, équipe B)
// =====================================================================
public sealed class UiaBoutonsEtBascules : ScenarioBase
{
    public override string Id => "UIA-09";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Button, CheckBox, RadioButton, ToggleSwitch : motifs hérités et états";
    public override string Controle => "ButtonCustom, CheckBoxCustom, RadioButtonCustom, ToggleSwitchCustom";
    public override string Description =>
        "Invoke/Toggle/SelectionItem par GetPattern (chemin client) : Invoke désactivé lève ElementNotEnabled, " +
        "Invoke pendant IsLoading lève ElementNotEnabled au lieu de réussir en silence, Toggle 3 états cycle " +
        "true→null→false, Radio sans motif Toggle (parité base, SelectionItem est le contrat), Select radio " +
        "désactivé lève ElementNotEnabled, marqueur d'accès retiré du nom.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // --- Button : Invoke, nom sans marqueur, désactivé, IsLoading.
        var bouton = new ButtonCustom { Content = "_Enregistrer" };
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        AutomationPeer peerBouton = UiaAide.PeerDe(bouton);
        ctx.VerifierEgal("Enregistrer", peerBouton.GetName(), "Button : nom sans marqueur d'accès");
        var invoke = UiaAide.MotifClient<IInvokeProvider>(peerBouton, PatternInterface.Invoke, "Button");
        int clics = 0;
        bouton.Click += (_, _) => clics++;
        invoke.Invoke();
        await ctx.PomperAsync(); // Invoke de base est asynchrone (BeginInvoke Input)
        ctx.VerifierEgal(1, clics, "Button : Click après Invoke UIA");

        bouton.IsLoading = true;
        await ctx.PomperAsync();
        ctx.Verifier(!peerBouton.IsEnabled(), "Button IsLoading : IsEnabled UIA devrait être faux");
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => invoke.Invoke(),
            "Button IsLoading : Invoke doit lever ElementNotEnabled");
        bouton.IsLoading = false;
        bouton.IsEnabled = false;
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => invoke.Invoke(),
            "Button désactivé : Invoke doit lever ElementNotEnabled");
        bouton.IsEnabled = true;

        // --- CheckBox 3 états : cycle Toggle complet.
        var caseTrois = new CheckBoxCustom { Content = "Trois états", IsThreeState = true, IsChecked = true };
        ctx.Zone.Children.Add(caseTrois);
        await ctx.PomperAsync();
        var toggleCase = UiaAide.MotifClient<IToggleProvider>(UiaAide.PeerDe(caseTrois), PatternInterface.Toggle, "CheckBox");
        ctx.VerifierEgal(ToggleState.On, toggleCase.ToggleState, "CheckBox ToggleState initial");
        toggleCase.Toggle();
        await ctx.PomperAsync();
        ctx.Verifier(caseTrois.IsChecked == null, "CheckBox : IsChecked null après Toggle (3 états)");
        ctx.VerifierEgal(ToggleState.Indeterminate, toggleCase.ToggleState, "CheckBox ToggleState Indeterminate");
        toggleCase.Toggle();
        await ctx.PomperAsync();
        ctx.Verifier(caseTrois.IsChecked == false, "CheckBox : IsChecked false après 2e Toggle");
        toggleCase.Toggle();
        await ctx.PomperAsync();
        ctx.Verifier(caseTrois.IsChecked == true, "CheckBox : IsChecked true après 3e Toggle");

        // --- RadioButton : SelectionItem, pas de Toggle (parité base).
        var radio1 = new RadioButtonCustom { Content = "Un", GroupName = "UIA09", IsChecked = true };
        var radio2 = new RadioButtonCustom { Content = "Deux", GroupName = "UIA09" };
        ctx.Zone.Children.Add(radio1);
        ctx.Zone.Children.Add(radio2);
        await ctx.PomperAsync();
        AutomationPeer peerRadio2 = UiaAide.PeerDe(radio2);
        ctx.Verifier(peerRadio2.GetPattern(PatternInterface.Toggle) == null,
            "RadioButton : motif Toggle présent (le peer de base le bloque, SelectionItem est le contrat)");
        var selectionRadio = UiaAide.MotifClient<ISelectionItemProvider>(peerRadio2, PatternInterface.SelectionItem, "RadioButton");
        ctx.Verifier(!selectionRadio.IsSelected, "RadioButton : IsSelected faux avant Select");
        selectionRadio.Select();
        await ctx.PomperAsync();
        ctx.Verifier(radio2.IsChecked == true && radio1.IsChecked == false,
            "RadioButton : Select UIA n'a pas coché le 2e radio");
        ctx.Verifier(selectionRadio.IsSelected, "RadioButton : IsSelected vrai après Select");
        radio2.IsEnabled = false;
        await ctx.PomperAsync();
        var selectionRadio1 = UiaAide.MotifClient<ISelectionItemProvider>(UiaAide.PeerDe(radio1), PatternInterface.SelectionItem, "RadioButton 1");
        selectionRadio1.Select();
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => selectionRadio.Select(),
            "RadioButton désactivé : Select doit lever ElementNotEnabled");
        radio2.IsEnabled = true;

        // --- ToggleSwitch : Toggle + 3 états.
        var bascule = new ToggleSwitchCustom { IsThreeState = true, IsChecked = true };
        ctx.Zone.Children.Add(bascule);
        await ctx.PomperAsync();
        var toggleBascule = UiaAide.MotifClient<IToggleProvider>(UiaAide.PeerDe(bascule), PatternInterface.Toggle, "ToggleSwitch");
        toggleBascule.Toggle();
        await ctx.PomperAsync();
        ctx.Verifier(bascule.IsChecked == null, "ToggleSwitch : IsChecked null après Toggle (3 états)");
        ctx.VerifierEgal(ToggleState.Indeterminate, toggleBascule.ToggleState, "ToggleSwitch ToggleState Indeterminate");
        toggleBascule.Toggle();
        await ctx.PomperAsync();
        ctx.Verifier(bascule.IsChecked == false, "ToggleSwitch : IsChecked false après 2e Toggle");
        ctx.Journal("Button/CheckBox/Radio/ToggleSwitch : motifs hérités, désactivés, 3 états, IsLoading OK");
    }
}

// =====================================================================
// UIA-10 — TextBox / SearchBox / AutoCompleteBox : Value, Text,
// Scroll gardé, ExpandCollapse, noms des boutons de template
// (audit UIA, équipe B)
// =====================================================================
public sealed class UiaChampsTexte : ScenarioBase
{
    public override string Id => "UIA-10";
    public override string Groupe => "Accessibilité";
    public override string Titre => "TextBox, SearchBox, AutoCompleteBox : Value/Text/Scroll/ExpandCollapse";
    public override string Controle => "TextBoxCustom, SearchBoxCustom, AutoCompleteBoxCustom";
    public override string Description =>
        "Value.SetValue (null et lecture seule lèvent comme la base), motif Text lisible, SetScrollPercent " +
        "NaN rejeté avec le bon paramètre, bouton X du TextBox nommé et fonctionnel par Invoke, ExpandCollapse " +
        "Search/AutoComplete par le chemin client, boutons loupe/X nommés.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // --- TextBox : Value + Text + Scroll.
        var champ = new TextBoxCustom { Width = 260, ShowClearButton = true };
        ctx.Zone.Children.Add(champ);
        await ctx.PomperAsync();
        AutomationPeer peerChamp = UiaAide.PeerDe(champ);
        var valeur = UiaAide.MotifClient<IValueProvider>(peerChamp, PatternInterface.Value, "TextBox");
        valeur.SetValue("bonjour");
        await ctx.PomperAsync();
        ctx.VerifierEgal("bonjour", champ.Text, "TextBox Text après Value.SetValue");
        var texte = UiaAide.MotifClient<ITextProvider>(peerChamp, PatternInterface.Text, "TextBox");
        ctx.Verifier(texte.DocumentRange!.GetText(-1).Contains("bonjour"),
            "TextBox : DocumentRange sans le texte posé par SetValue");
        UiaAide.ExigerLeve<ArgumentNullException>(() => valeur.SetValue(null!),
            "TextBox : SetValue(null) doit lever ArgumentNullException (parité base)");
        champ.IsReadOnly = true;
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => valeur.SetValue("autre"),
            "TextBox lecture seule : SetValue doit lever ElementNotEnabled");
        champ.IsReadOnly = false;

        var defilement = UiaAide.MotifClient<IScrollProvider>(peerChamp, PatternInterface.Scroll, "TextBox");
        var erreurNaN = UiaAide.ExigerLeveRetour<ArgumentOutOfRangeException>(
            () => defilement.SetScrollPercent(double.NaN, ScrollPatternIdentifiers.NoScroll),
            "TextBox Scroll : SetScrollPercent(NaN) doit lever ArgumentOutOfRange");
        ctx.VerifierEgal("horizontalPercent", erreurNaN.ParamName,
            "TextBox Scroll : ParamName de l'erreur NaN (contrat du motif, pas « offset »)");

        // --- Bouton X du TextBox : nommé, Invoke efface.
        AutomationPeer? peerX = null;
        foreach (AutomationPeer enfant in peerChamp.GetChildren())
        {
            if (enfant.GetAutomationControlType() == AutomationControlType.Button
                && enfant.GetPattern(PatternInterface.Invoke) is IInvokeProvider)
                peerX = enfant;
        }
        ctx.Verifier(peerX != null, "TextBox : bouton X absent des enfants UIA");
        ctx.Verifier(!string.IsNullOrEmpty(peerX!.GetName()),
            "TextBox : bouton X sans nom UIA (contenu Image seule)");
        ((IInvokeProvider)peerX.GetPattern(PatternInterface.Invoke)!).Invoke();
        await ctx.PomperAsync();
        ctx.VerifierEgal(string.Empty, champ.Text, "TextBox : Invoke du X n'a pas effacé le texte");

        // --- SearchBox : ExpandCollapse + boutons nommés.
        var recherche = new SearchBoxCustom { Width = 260, ItemsSource = new List<string> { "Alpha", "Beta" } };
        ctx.Zone.Children.Add(recherche);
        await ctx.PomperAsync();
        AutomationPeer peerRecherche = UiaAide.PeerDe(recherche);
        var expansionRecherche = UiaAide.MotifClient<IExpandCollapseProvider>(
            peerRecherche, PatternInterface.ExpandCollapse, "SearchBox");
        expansionRecherche.Expand();
        await ctx.PomperAsync();
        ctx.VerifierEgal(ExpandCollapseState.Expanded, expansionRecherche.ExpandCollapseState,
            "SearchBox : état Expanded après Expand UIA");
        expansionRecherche.Collapse();
        await ctx.PomperAsync();
        ctx.VerifierEgal(ExpandCollapseState.Collapsed, expansionRecherche.ExpandCollapseState,
            "SearchBox : état Collapsed après Collapse UIA");
        int boutonsNommes = 0;
        foreach (AutomationPeer enfant in peerRecherche.GetChildren())
        {
            if (enfant.GetAutomationControlType() == AutomationControlType.Button
                && !string.IsNullOrEmpty(enfant.GetName()))
                boutonsNommes++;
        }
        ctx.Verifier(boutonsNommes >= 1,
            $"SearchBox : aucun bouton de template nommé (obtenu {boutonsNommes})");

        // --- AutoCompleteBox : ExpandCollapse par le chemin client.
        var completion = new AutoCompleteBoxCustom { Width = 260 };
        ctx.Zone.Children.Add(completion);
        await ctx.PomperAsync();
        var expansionCompletion = UiaAide.MotifClient<IExpandCollapseProvider>(
            UiaAide.PeerDe(completion), PatternInterface.ExpandCollapse, "AutoCompleteBox");
        expansionCompletion.Expand();
        await ctx.PomperAsync();
        ctx.VerifierEgal(ExpandCollapseState.Expanded, expansionCompletion.ExpandCollapseState,
            "AutoCompleteBox : état Expanded après Expand UIA");
        expansionCompletion.Collapse();
        await ctx.PomperAsync();
        ctx.VerifierEgal(ExpandCollapseState.Collapsed, expansionCompletion.ExpandCollapseState,
            "AutoCompleteBox : état Collapsed après Collapse UIA");
        ctx.Journal("TextBox/Search/AutoComplete : Value/Text/Scroll gardé/ExpandCollapse/noms de boutons OK");
    }
}

// =====================================================================
// UIA-11 — ListBox / TabControl : Selection, ItemContainer,
// PositionInSet, DisplayMemberPath, item hostile (équipe B)
// =====================================================================
public sealed class UiaListesEtOnglets : ScenarioBase
{
    public override string Id => "UIA-11";
    public override string Groupe => "Accessibilité";
    public override string Titre => "ListBox, TabControl : Selection/ItemContainer/positions, item hostile";
    public override string Controle => "ListBoxCustom, TabControlCustom";
    public override string Description =>
        "Selection par le chemin client (IsSelectionRequired vrai pour TabControl comme la base), " +
        "Select/Add/Remove, FindItemByProperty (nom, IsSelected, propriété non supportée), PositionInSet/" +
        "SizeOfSet, nom d'item par DisplayMemberPath, et item GetHashCode/Equals/ToString hostile : " +
        "GetSelection, FindItemByProperty et les lectures de propriétés ne lèvent pas ; le stockage " +
        "natif de peers (hachage d'item par StaticWrap) est neutralisé en identité (2e recherche, " +
        "RuntimeId, pagination et sélection de l'hostile sans exception).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Piège UIA-11 crash local (journal-seul, 2026-12-09 ;
        // dossier uia11-crash-local-2026-12-09) : Samuel rapporte
        // un crash local sur UIA-11 alors que le CI shardé le
        // passe (journaux 120-125). Le piège ne change AUCUNE
        // opération, assertion ou pompe du scénario : il écrit
        // seulement des lignes PIEGE-UIA11 (contexte d'exécution,
        // marqueur par bloc, voisinage de réalisation autour du
        // Realize de l'item 36) pour que le prochain journal —
        // local ou CI — nomme le bloc et les conditions exactes
        // au lieu d'inviter une devinette. Aucun nouvel Etape
        // (la décomposition jugée reste octet pour octet la
        // même), aucun GetChildren ajouté (aucun peer créé par
        // le piège), lectures par index seulement
        // (ContainerFromIndex n'exécute ni Equals ni GetHashCode
        // d'item), tout bloc compteur sous try/catch, temps des
        // lectures exclu de la durée jugée.
        var chronoPiegeUia11 = System.Diagnostics.Stopwatch.StartNew();
        string ContextePiegeUia11()
        {
            try
            {
                var dpiPiege = VisualTreeHelper.GetDpi(ctx.Zone);
#if DEBUG
                string configPiege = "Debug";
#else
                string configPiege = "Release";
#endif
                bool ecouteSelectionPiege = AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected);
                bool ecouteStructurePiege = AutomationPeer.ListenerExists(AutomationEvents.StructureChanged);
                return $"PIEGE-UIA11 contexte : config={configPiege} debogueur={System.Diagnostics.Debugger.IsAttached} dpi={dpiPiege.DpiScaleX:0.00}x{dpiPiege.DpiScaleY:0.00} ecouteSelection={ecouteSelectionPiege} ecouteStructure={ecouteStructurePiege} policeMessage={SystemFonts.MessageFontSize:0.0} runtime={System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}";
            }
            catch (Exception exPiege) { return $"PIEGE-UIA11 contexte illisible : {exPiege.GetType().Name}"; }
        }
        // Piège décomposition 152 (journal-seul) : les
        // temps de blocs sont aussi capturés pour la
        // synthèse de fin de scénario ; la ligne
        // journalisée est inchangée.
        var tempsBlocsPiege152 = new Dictionary<string, long>();
        void BlocPiegeUia11(string blocPiege)
        {
            long tBloc152 = chronoPiegeUia11.ElapsedMilliseconds;
            tempsBlocsPiege152[blocPiege] = tBloc152;
            ctx.Journal($"PIEGE-UIA11 bloc={blocPiege} t={tBloc152} ms");
        }
        // Piège décomposition 152 (journal-seul) :
        // sous-chronos GetChildrenCore autour des appels
        // GetChildren DÉJÀ présents dans le scénario
        // (chemin réalisation des conteneurs/peers et
        // cache de peers). Aucun appel ajouté, aucune
        // assertion changée : le même GetChildren est
        // chronométré puis rendu tel quel ; seuls des
        // accumulateurs en mémoire sont tenus (aucune
        // lecture de compteur), journalisés dans la
        // synthèse exclue de fin de scénario.
        var getChildrenTotaux152 = new Dictionary<string, long>();
        var getChildrenComptes152 = new Dictionary<string, int>();
        var getChildrenMax152 = new Dictionary<string, long>();
        List<AutomationPeer> ChronoGetChildren152(AutomationPeer peerGc152, string siteGc152)
        {
            var chronoGc152 = System.Diagnostics.Stopwatch.StartNew();
            List<AutomationPeer> enfantsGc152 = peerGc152.GetChildren();
            chronoGc152.Stop();
            long msGc152 = chronoGc152.ElapsedMilliseconds;
            getChildrenTotaux152[siteGc152] = (getChildrenTotaux152.TryGetValue(siteGc152, out long tGc152) ? tGc152 : 0) + msGc152;
            getChildrenComptes152[siteGc152] = (getChildrenComptes152.TryGetValue(siteGc152, out int nGc152) ? nGc152 : 0) + 1;
            getChildrenMax152[siteGc152] = Math.Max(getChildrenMax152.TryGetValue(siteGc152, out long mGc152) ? mGc152 : 0, msGc152);
            return enfantsGc152;
        }
        long msRealizeTotal152 = -1;
        string VoisinagePiegeUia11(ListBox listePiege, string quandPiege)
        {
            var chronoVoisinage = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                var generateurPiege = listePiege.ItemContainerGenerator;
                var realisesPiege = new List<int>();
                for (int iPiege = 0; iPiege < listePiege.Items.Count; iPiege++)
                    if (generateurPiege.ContainerFromIndex(iPiege) != null) realisesPiege.Add(iPiege);
                double hauteurPiege = -1;
                if (realisesPiege.Count > 0 && generateurPiege.ContainerFromIndex(realisesPiege[0]) is FrameworkElement premierPiege)
                    hauteurPiege = premierPiege.ActualHeight;
                double offsetPiege = -1, extentPiege = -1, viewportPiege = -1;
                var pilePiege = new Stack<DependencyObject>();
                pilePiege.Push(listePiege);
                while (pilePiege.Count > 0)
                {
                    DependencyObject noeudPiege = pilePiege.Pop();
                    if (noeudPiege is ScrollViewer defilementPiege)
                    {
                        offsetPiege = defilementPiege.VerticalOffset;
                        extentPiege = defilementPiege.ExtentHeight;
                        viewportPiege = defilementPiege.ViewportHeight;
                        break;
                    }
                    int enfantsPiege = VisualTreeHelper.GetChildrenCount(noeudPiege);
                    for (int iPiege = enfantsPiege - 1; iPiege >= 0; iPiege--)
                        pilePiege.Push(VisualTreeHelper.GetChild(noeudPiege, iPiege));
                }
                string lignePiege = $"PIEGE-UIA11 voisinage {quandPiege} : realises=[{string.Join(",", realisesPiege)}] statut={generateurPiege.Status} hauteurItem={hauteurPiege:0.0} offset={offsetPiege:0.0} extent={extentPiege:0.0} viewport={viewportPiege:0.0}";
                chronoVoisinage.Stop();
                ctx.ExclureTempsJournalSeul(chronoVoisinage.ElapsedMilliseconds, "piège UIA-11 voisinage");
                return lignePiege;
            }
            catch (Exception exPiege) { return $"PIEGE-UIA11 voisinage {quandPiege} illisible : {exPiege.GetType().Name}"; }
        }
        ctx.Journal(ContextePiegeUia11());
        BlocPiegeUia11("simple");

        // --- ListBox simple.
        var liste = new ListBoxCustom { Width = 260, Height = 160 };
        liste.Items.Add("Alpha");
        liste.Items.Add("Beta");
        liste.Items.Add("Gamma");
        liste.SelectedIndex = 0;
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        AutomationPeer peerListe = UiaAide.PeerDe(liste);
        var selection = UiaAide.MotifClient<ISelectionProvider>(peerListe, PatternInterface.Selection, "ListBox");
        ctx.Verifier(!selection.CanSelectMultiple, "ListBox : CanSelectMultiple vrai en mode Single");
        ctx.Verifier(!selection.IsSelectionRequired, "ListBox : IsSelectionRequired vrai (la base rend faux)");
        ctx.VerifierEgal(1, selection.GetSelection().Length, "ListBox : GetSelection initial");

        var items = new List<AutomationPeer>();
        foreach (AutomationPeer enfant in ChronoGetChildren152(peerListe, "simple-liste"))
            if (enfant.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider) items.Add(enfant);
        ctx.VerifierEgal(3, items.Count, "ListBox : peers d'items");
        ctx.VerifierEgal(2, items[1].GetPositionInSet(), "ListBox : PositionInSet du 2e item");
        ctx.VerifierEgal(3, items[1].GetSizeOfSet(), "ListBox : SizeOfSet");
        ctx.VerifierEgal("Beta", items[1].GetName(), "ListBox : nom du 2e item");

        var itemBeta = UiaAide.MotifClient<ISelectionItemProvider>(items[1], PatternInterface.SelectionItem, "ListBox item Beta");
        itemBeta.Select();
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, liste.SelectedIndex, "ListBox : SelectedIndex après Select UIA");
        ctx.Verifier(itemBeta.IsSelected, "ListBox : IsSelected faux après Select");

        BlocPiegeUia11("finditem");
        // --- FindItemByProperty par le chemin client.
        var conteneur = UiaAide.MotifClient<IItemContainerProvider>(peerListe, PatternInterface.ItemContainer, "ListBox");
        IRawElementProviderSimple? trouve = conteneur.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, "Gamma");
        ctx.Verifier(trouve != null, "ListBox : FindItemByProperty(Name=Gamma) sans résultat");
        ctx.VerifierEgal("Gamma", trouve!.GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id) as string,
            "ListBox : FindItemByProperty(Name) rend le mauvais item");
        IRawElementProviderSimple? trouveChoisi = conteneur.FindItemByProperty(
            null, SelectionItemPatternIdentifiers.IsSelectedProperty.Id, true);
        ctx.Verifier(trouveChoisi != null, "ListBox : FindItemByProperty(IsSelected=true) sans résultat");
        UiaAide.ExigerLeve<ArgumentException>(
            () => conteneur.FindItemByProperty(null, 999999, null),
            "ListBox : FindItemByProperty(propriété inconnue) doit lever ArgumentException");

        BlocPiegeUia11("doublons");
        // Pagination avec doublons égaux (re-vérification
        // 2026-12-06) : le saut par référence rendait le
        // même fournisseur en boucle (IndexOf = première
        // occurrence égale) — le saut par égalité avance.
        var listeDoublons = new ListBoxCustom { Width = 260, Height = 120 };
        listeDoublons.Items.Add(new string('x', 1));
        listeDoublons.Items.Add(new string('x', 1));
        listeDoublons.Items.Add("y");
        ctx.Zone.Children.Add(listeDoublons);
        await ctx.PomperAsync();
        var conteneurDoublons = UiaAide.MotifClient<IItemContainerProvider>(
            UiaAide.PeerDe(listeDoublons), PatternInterface.ItemContainer, "ListBox doublons");
        IRawElementProviderSimple? premierX = conteneurDoublons.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, "x");
        ctx.Verifier(premierX != null, "ListBox doublons : FindItemByProperty(Name=x) sans résultat");
        IRawElementProviderSimple? xSuivant = conteneurDoublons.FindItemByProperty(
            premierX, AutomationElementIdentifiers.NameProperty.Id, "x");
        ctx.Verifier(xSuivant == null,
            "ListBox doublons : pagination rend encore un « x » (boucle sur la première occurrence)");
        IRawElementProviderSimple? apresX = conteneurDoublons.FindItemByProperty(premierX, 0, null);
        ctx.VerifierEgal("y", apresX?.GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id) as string,
            "ListBox doublons : l'item après le groupe « x » devrait être « y »");

        BlocPiegeUia11("acces");
        // Marqueur d'accès dans un item texte : le nom UIA
        // le retire (parité GetPlainText natif).
        var listeAcces = new ListBoxCustom { Width = 260, Height = 80 };
        listeAcces.Items.Add("_Fichier");
        ctx.Zone.Children.Add(listeAcces);
        await ctx.PomperAsync();
        AutomationPeer? peerAcces = null;
        foreach (AutomationPeer enfant in ChronoGetChildren152(UiaAide.PeerDe(listeAcces), "acces"))
            if (enfant.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider) peerAcces = enfant;
        ctx.VerifierEgal("Fichier", peerAcces?.GetName(),
            "ListBox : nom d'item « _Fichier » devrait perdre son marqueur d'accès");

        BlocPiegeUia11("etiquette");
        // LabeledBy d'un conteneur d'item : le nom UIA est
        // l'étiquette, et FindItemByProperty la retrouve.
        var etiquette = new TextBlock { Text = "Étiquette" };
        ctx.Zone.Children.Add(etiquette);
        var listeEtiquette = new ListBoxCustom
        {
            Width = 260,
            Height = 100,
        };
        listeEtiquette.Items.Add("Alpha");
        listeEtiquette.Items.Add("Beta");
        ctx.Zone.Children.Add(listeEtiquette);
        await ctx.PomperAsync();
        for (int i = 0; i < 2; i++)
        {
            if (listeEtiquette.ItemContainerGenerator.ContainerFromIndex(i) is ListBoxItem ligneEtiquette)
                AutomationProperties.SetLabeledBy(ligneEtiquette, etiquette);
        }
        await ctx.PomperAsync();
        var conteneurEtiquette = UiaAide.MotifClient<IItemContainerProvider>(
            UiaAide.PeerDe(listeEtiquette), PatternInterface.ItemContainer, "ListBox LabeledBy");
        IRawElementProviderSimple? trouveEtiquette = conteneurEtiquette.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, "Étiquette");
        ctx.Verifier(trouveEtiquette != null,
            "ListBox LabeledBy : FindItemByProperty(Name=Étiquette) sans résultat (étiquette ignorée)");

        BlocPiegeUia11("combo");
        // ComboBox fermé : motif ItemContainer offert
        // (re-vérification 2026-12-06) — avant, aucun motif
        // et FindItemByProperty inaccessible liste fermée.
        var comboUia = new ComboBoxCustom
        {
            Width = 220,
            ItemsSource = new List<object> { "Rouge", "Vert", "Vert" },
        };
        ctx.Zone.Children.Add(comboUia);
        await ctx.PomperAsync();
        var conteneurCombo = UiaAide.MotifClient<IItemContainerProvider>(
            UiaAide.PeerDe(comboUia), PatternInterface.ItemContainer, "ComboBox fermé");
        IRawElementProviderSimple? vert = conteneurCombo.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, "Vert");
        ctx.Verifier(vert != null, "ComboBox fermé : FindItemByProperty(Name=Vert) sans résultat");
        IRawElementProviderSimple? vertSuivant = conteneurCombo.FindItemByProperty(
            vert, AutomationElementIdentifiers.NameProperty.Id, "Vert");
        ctx.Verifier(vertSuivant == null,
            "ComboBox fermé : pagination rend encore un « Vert » (boucle sur la première occurrence)");
        IRawElementProviderSimple? premierCombo = conteneurCombo.FindItemByProperty(null, 0, null);
        ctx.VerifierEgal("Rouge", premierCombo?.GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id) as string,
            "ComboBox fermé : premier item attendu « Rouge »");

        BlocPiegeUia11("multiple");
        // --- Sélection multiple : Add/Remove.
        liste.SelectionMode = SelectionMode.Multiple;
        await ctx.PomperAsync();
        ctx.Verifier(selection.CanSelectMultiple, "ListBox Multiple : CanSelectMultiple faux");
        var itemGamma = UiaAide.MotifClient<ISelectionItemProvider>(items[2], PatternInterface.SelectionItem, "ListBox item Gamma");
        itemGamma.AddToSelection();
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, liste.SelectedItems.Count, "ListBox : SelectedItems après AddToSelection");
        itemBeta.RemoveFromSelection();
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, liste.SelectedItems.Count, "ListBox : SelectedItems après RemoveFromSelection");
        liste.IsEnabled = false;
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => itemBeta.Select(),
            "ListBox désactivée : Select doit lever ElementNotEnabled");
        liste.IsEnabled = true;
        liste.SelectionMode = SelectionMode.Single;

        BlocPiegeUia11("displaymemberpath");
        // --- DisplayMemberPath : le nom UIA est le texte affiché.
        var listeObjets = new ListBoxCustom { Width = 260, Height = 120, DisplayMemberPath = nameof(ObjetNomme.Nom) };
        listeObjets.Items.Add(new ObjetNomme { Nom = "Zulu" });
        ctx.Zone.Children.Add(listeObjets);
        await ctx.PomperAsync();
        AutomationPeer? peerObjet = null;
        foreach (AutomationPeer enfant in ChronoGetChildren152(UiaAide.PeerDe(listeObjets), "displaymemberpath"))
            if (enfant.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider) peerObjet = enfant;
        ctx.Verifier(peerObjet != null, "ListBox DisplayMemberPath : peer d'item absent");
        ctx.VerifierEgal("Zulu", peerObjet!.GetName(),
            "ListBox DisplayMemberPath : nom UIA != texte affiché (nom de type annoncé)");

        BlocPiegeUia11("tabcontrol");
        // --- TabControl : IsSelectionRequired vrai, Select, nom sans marqueur.
        var onglets = new TabControlCustom { Width = 320, Height = 180 };
        onglets.Items.Add(new TabItem { Header = "_Fichier", Content = new TextBlock { Text = "Page 1" } });
        onglets.Items.Add(new TabItem { Header = "Deux", Content = new TextBlock { Text = "Page 2" } });
        ctx.Zone.Children.Add(onglets);
        await ctx.PomperAsync();
        AutomationPeer peerOnglets = UiaAide.PeerDe(onglets);
        var selectionOnglets = UiaAide.MotifClient<ISelectionProvider>(peerOnglets, PatternInterface.Selection, "TabControl");
        ctx.Verifier(selectionOnglets.IsSelectionRequired,
            "TabControl : IsSelectionRequired faux (TabControlAutomationPeer de base rend vrai)");
        ctx.VerifierEgal(1, selectionOnglets.GetSelection().Length, "TabControl : GetSelection initial");
        var peersOnglets = new List<AutomationPeer>();
        foreach (AutomationPeer enfant in ChronoGetChildren152(peerOnglets, "tabcontrol"))
            if (enfant.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider) peersOnglets.Add(enfant);
        ctx.VerifierEgal(2, peersOnglets.Count, "TabControl : peers d'onglets");
        ctx.VerifierEgal("Fichier", peersOnglets[0].GetName(), "TabControl : nom d'onglet sans marqueur d'accès");
        var ongletDeux = UiaAide.MotifClient<ISelectionItemProvider>(peersOnglets[1], PatternInterface.SelectionItem, "Onglet Deux");
        ongletDeux.Select();
        await ctx.PomperAsync();
        // Piège journal-seulement (push 57) : état brut
        // après Select UIA (SelectedIndex -1 obtenu).
        try
        {
            var c0 = onglets.ItemContainerGenerator.ContainerFromIndex(0) as TabItem;
            var c1 = onglets.ItemContainerGenerator.ContainerFromIndex(1) as TabItem;
            object? localTab = onglets.ReadLocalValue(System.Windows.Controls.Primitives.Selector.SelectedIndexProperty);
            object? interneTab = typeof(System.Windows.Controls.Primitives.Selector).GetProperty("InternalSelectedIndex",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(onglets);
            string ecritureTab = "ecriture[absente]";
            try
            {
                var typeGarde = typeof(CustomObjectWPF.Model.ListBoxCustom).Assembly
                    .GetType("CustomObjectWPF.Model.SelectionSelectorGarde");
                var methodeEcriture = typeGarde?.GetMethod("DiagEcritureIndex",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                ecritureTab = methodeEcriture?.Invoke(null, new object[] { onglets }) as string ?? ecritureTab;
            }
            catch { ecritureTab = "ecriture[illisible]"; }
            ctx.Journal($"DIAG-UIA11 Tab : SelectedIndex={onglets.SelectedIndex} interne={interneTab} local={localTab?.GetType().Name}:{localTab} "
                + $"SelectedItem={(onglets.SelectedItem as TabItem)?.Header} "
                + $"c0.IsSelected={c0?.IsSelected} c1.IsSelected={c1?.IsSelected} "
                + $"devisePos={onglets.Items.CurrentPosition} syncDP={onglets.IsSynchronizedWithCurrentItem} {ecritureTab}");
        }
        catch (Exception ex) { ctx.Journal($"DIAG-UIA11 illisible: {ex.GetType().Name}"); }
        ctx.VerifierEgal(1, onglets.SelectedIndex, "TabControl : SelectedIndex après Select UIA");

        BlocPiegeUia11("hostile-court");
        // --- Item hostile : lectures peer sans exception (patron TPL-05 :
        // ajouté sans pomper, liste retirée avant tout pompage).
        var listeHostile = new ListBoxCustom { Width = 260, Height = 120 };
        listeHostile.Items.Add("Beta");
        ctx.Zone.Children.Add(listeHostile);
        await ctx.PomperAsync();
        listeHostile.SelectedIndex = 0;
        listeHostile.Items.Add(new ObjetHashHostile());
        AutomationPeer peerHostile = UiaAide.PeerDe(listeHostile);
        var selectionHostile = UiaAide.MotifClient<ISelectionProvider>(peerHostile, PatternInterface.Selection, "ListBox hostile");
        ctx.VerifierEgal(1, selectionHostile.GetSelection().Length,
            "ListBox hostile : GetSelection doit rendre Beta sans lever");
        var conteneurHostile = UiaAide.MotifClient<IItemContainerProvider>(peerHostile, PatternInterface.ItemContainer, "ListBox hostile");
        IRawElementProviderSimple? betaTrouve = conteneurHostile.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, "Beta");
        ctx.Verifier(betaTrouve != null, "ListBox hostile : FindItemByProperty(Beta) sans résultat");
        IRawElementProviderSimple? hostileTrouve = conteneurHostile.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, string.Empty);
        ctx.Verifier(hostileTrouve != null,
            "ListBox hostile : FindItemByProperty(nom vide) doit trouver l'item hostile sans lever");
        object? idHostile = hostileTrouve!.GetPropertyValue(AutomationElementIdentifiers.AutomationIdProperty.Id);
        ctx.Verifier(idHostile == null || idHostile as string == string.Empty,
            $"ListBox hostile : AutomationId de l'item hostile inattendu [{idHostile}]");
        // Peer par référence (round 5) : le nom gardé de
        // l'item hostile est vide, la recherche par
        // AutomationId vide ne lève pas, et startAfter sur
        // l'item hostile (dernier) rend null sans lever.
        ctx.VerifierEgal(string.Empty,
            hostileTrouve.GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id) as string,
            "ListBox hostile : nom UIA de l'item hostile (peer par référence, nom gardé vide)");
        IRawElementProviderSimple? hostileParId = conteneurHostile.FindItemByProperty(
            null, AutomationElementIdentifiers.AutomationIdProperty.Id, string.Empty);
        ctx.Verifier(hostileParId != null,
            "ListBox hostile : FindItemByProperty(AutomationId vide) sans résultat");
        IRawElementProviderSimple? apresHostile = conteneurHostile.FindItemByProperty(
            hostileTrouve, AutomationElementIdentifiers.NameProperty.Id, "Beta");
        ctx.Verifier(apresHostile == null,
            "ListBox hostile : FindItemByProperty après l'item hostile doit rendre null sans lever");
        AutomationPeer? peerBetaHostile = null;
        foreach (AutomationPeer enfant in ChronoGetChildren152(peerHostile, "hostile-court"))
            if (enfant.GetName() == "Beta") peerBetaHostile = enfant;
        ctx.Verifier(peerBetaHostile != null, "ListBox hostile : peer Beta absent des enfants");
        ctx.VerifierEgal(1, peerBetaHostile!.GetPositionInSet(), "ListBox hostile : PositionInSet de Beta");
        ctx.VerifierEgal(2, peerBetaHostile.GetSizeOfSet(), "ListBox hostile : SizeOfSet");

        // Facteur commun UIA-11/15 (run 7d037b0) : hostile
        // NON réalisé (hors viewport) cherché par nom vide.
        // La base connecte le peer à la création
        // (TrySetParentInfo) et FindItemByProperty commence
        // par ResetChildrenCache ; sans les deux, le cache
        // d'enfants calculé avant la création du peer
        // hostile restait valide et ValidateConnected
        // rendait null (provider introuvable). Ici : hostile
        // à l'index 35 d'une liste de 40, jamais réalisé,
        // aucune lecture d'enfants avant la recherche.
        BlocPiegeUia11("longue35");
        var sourceLongue = new List<object>();
        for (int i = 0; i < 40; i++) sourceLongue.Add($"Item {i}");
        sourceLongue[35] = new ObjetHashHostile();
        var listeLongue = new ListBoxCustom { Width = 260, Height = 100, ItemsSource = sourceLongue };
        ctx.Zone.Children.Add(listeLongue);
        await ctx.PomperAsync();
        ctx.Verifier(listeLongue.ItemContainerGenerator.ContainerFromIndex(35) == null,
            "ListBox longue hostile : le conteneur 35 devrait être non réalisé (filet hors viewport)");
        var conteneurLong = UiaAide.MotifClient<IItemContainerProvider>(
            UiaAide.PeerDe(listeLongue), PatternInterface.ItemContainer, "ListBox longue hostile");
        IRawElementProviderSimple? hostileLoin = conteneurLong.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, string.Empty);
        ctx.Verifier(hostileLoin != null,
            "ListBox longue hostile : FindItemByProperty(nom vide) ne trouve pas l'hostile hors viewport");
        ctx.VerifierEgal(string.Empty,
            hostileLoin!.GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id) as string,
            "ListBox longue hostile : nom UIA de l'hostile hors viewport");
        IRawElementProviderSimple? apresLoin = conteneurLong.FindItemByProperty(
            hostileLoin, AutomationElementIdentifiers.NameProperty.Id, string.Empty);
        ctx.Verifier(apresLoin == null,
            "ListBox longue hostile : pagination après l'hostile hors viewport doit rendre null");
        ctx.Zone.Children.Remove(listeLongue);

        // Stockage natif haché (UIA-11/15 round 2, run
        // 0f2d321) : StaticWrap ajoute le proxy au stockage
        // natif en hachant l'item (WeakObjectHashtable ->
        // GetHashCode) — InvalidOperationException vers le
        // client. Filet : 2e FindItemByProperty identique,
        // RuntimeId lu par le fournisseur (chemin client
        // GetHashCode du peer), pagination complète après
        // l'hostile (startAfter hostile -> Item 36), et
        // sélection programmatique de l'hostile
        // (RaiseSelectionEvents de base -> StaticWrap
        // interne) sans exception Dispatcher.
        BlocPiegeUia11("stockage");
        var listeStockage = new ListBoxCustom { Width = 260, Height = 100, ItemsSource = sourceLongue };
        ctx.Zone.Children.Add(listeStockage);
        await ctx.PomperAsync();
        var conteneurStockage = UiaAide.MotifClient<IItemContainerProvider>(
            UiaAide.PeerDe(listeStockage), PatternInterface.ItemContainer, "ListBox stockage hostile");
        IRawElementProviderSimple? hostileStockage1 = conteneurStockage.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, string.Empty);
        ctx.Verifier(hostileStockage1 != null,
            "ListBox stockage hostile : 1er FindItemByProperty(nom vide) sans résultat");
        IRawElementProviderSimple? hostileStockage2 = conteneurStockage.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, string.Empty);
        ctx.Verifier(hostileStockage2 != null,
            "ListBox stockage hostile : 2e FindItemByProperty(nom vide) sans résultat");
        object? runtimeId = hostileStockage2!.GetPropertyValue(AutomationElementIdentifiers.RuntimeIdProperty.Id);
        ctx.Verifier(runtimeId is int[] { Length: > 0 },
            "ListBox stockage hostile : RuntimeId de l'hostile illisible");
        IRawElementProviderSimple? apresStockage = conteneurStockage.FindItemByProperty(
            hostileStockage2, AutomationElementIdentifiers.NameProperty.Id, "Item 36");
        ctx.Verifier(apresStockage != null,
            "ListBox stockage hostile : pagination après l'hostile ne rend pas Item 36");
        // Cores wrapper restants (re-vérification peers
        // 2026-12-06) : GetItemStatusCore,
        // IsRequiredForFormCore, IsPasswordCore,
        // IsContentElementCore et IsControlElementCore
        // d'ItemAutomationPeer passent par GetWrapper,
        // donc ContainerFromItem (Equals linéaire) — lire
        // ces propriétés sur l'item sain APRÈS l'hostile
        // levait « Equals hostile » vers le client. Les
        // getters publics AutomationPeer appellent les
        // cores directement (chemin discriminant).
        var methodePeerItem = UiaAide.PeerDe(listeStockage).GetType().GetMethod(
            "FindOrCreateItemAutomationPeer",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        ctx.Verifier(methodePeerItem != null,
            "ListBox stockage hostile : FindOrCreateItemAutomationPeer introuvable (filet cores wrapper)");
        var peerApresHostile = (AutomationPeer)methodePeerItem!.Invoke(
            UiaAide.PeerDe(listeStockage), new object[] { sourceLongue[36] })!;
        // Parité native (UIA-11, run 87032df) : l'item 36
        // est virtualisé (hors viewport) — les lectures
        // wrapper rendent ElementNotAvailable tant que le
        // conteneur n'est pas réalisé
        // (ItemAutomationPeer.ThrowElementNotAvailable-
        // Exception, IsItemInAutomationTree faux hors
        // enfants, sources WPF). L'ancien filet lisait ces
        // propriétés directement et crashait. Après
        // Realize gardé par index, les cinq lectures
        // répondent sans exécuter l'Equals hostile voisin.
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => peerApresHostile.GetItemStatus(),
            "ListBox stockage hostile : ItemStatus virtualisé doit rendre ElementNotAvailable");
        var realiseApres = (IVirtualizedItemProvider?)peerApresHostile.GetPattern(
            PatternInterface.VirtualizedItem);
        ctx.Verifier(realiseApres != null,
            "ListBox stockage hostile : motif VirtualizedItem absent (item après l'hostile)");
        // DIAG journal 71 (journal-seulement) : tous les
        // ContentPresenter de la liste stockage avant
        // Realize — le DefaultTemplate construit malgré
        // des compteurs présentateur gardé à zéro défaut.
        try
        {
            var presentateurs = new List<string>();
            var pileP = new Stack<DependencyObject>();
            pileP.Push(listeStockage);
            while (pileP.Count > 0 && presentateurs.Count < 24)
            {
                DependencyObject noeudP = pileP.Pop();
                if (noeudP is ContentPresenter presP)
                {
                    object? templateP = presP.GetType().GetProperty("Template",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(presP);
                    string chaineP = presP.GetType().Name;
                    DependencyObject? ancetreP = VisualTreeHelper.GetParent(presP);
                    for (int niveauP = 0; niveauP < 5 && ancetreP != null; niveauP++)
                    {
                        chaineP += "<" + ancetreP.GetType().Name;
                        ancetreP = VisualTreeHelper.GetParent(ancetreP);
                    }
                    presentateurs.Add($"{chaineP}[contenu={presP.Content?.GetType().Name ?? "null"},template={templateP?.GetType().Name ?? "null"},selecteur={presP.ContentTemplateSelector?.GetType().Name ?? "null"}]");
                }
                int nbP = VisualTreeHelper.GetChildrenCount(noeudP);
                for (int iP = nbP - 1; iP >= 0; iP--) pileP.Push(VisualTreeHelper.GetChild(noeudP, iP));
            }
            ctx.Journal($"DIAG-UIA11 presentateurs avant Realize : {string.Join(" ", presentateurs)}");
        }
        catch (Exception exP) { ctx.Journal($"DIAG-UIA11 presentateurs illisible : {exP.GetType().Name}"); }
        ctx.Journal(VoisinagePiegeUia11(listeStockage, "avant-realize"));
        ctx.Etape("UIA-11 : Realize de l'item 36 après l'hostile");
        // Piège décomposition 152 (journal-seul) : le
        // segment Etape « Realize » court jusqu'à la fin
        // du scénario ; ce sous-chrono nomme le Realize
        // réel (sync + pompe) dans la durée jugée, sans
        // changer ni Etape ni pompe.
        var chronoRealize152 = System.Diagnostics.Stopwatch.StartNew();
        realiseApres!.Realize();
        long msRealizeSync152 = chronoRealize152.ElapsedMilliseconds;
        await ctx.PomperAsync();
        msRealizeTotal152 = chronoRealize152.ElapsedMilliseconds;
        ctx.Journal($"PIEGE-UIA11 realize36 sync={msRealizeSync152} pompe={msRealizeTotal152 - msRealizeSync152} total={msRealizeTotal152}");
        ctx.Journal(VoisinagePiegeUia11(listeStockage, "apres-realize"));
        // DIAG journal 73 (journal-seulement) : même
        // marche après Realize — le conteneur fautif naît
        // pendant le Realize, la marche d'avant ne le voit
        // pas ; la chaîne d'ancêtres nomme son template.
        try
        {
            var presentateursApres = new List<string>();
            var pileA = new Stack<DependencyObject>();
            pileA.Push(listeStockage);
            while (pileA.Count > 0 && presentateursApres.Count < 24)
            {
                DependencyObject noeudA = pileA.Pop();
                if (noeudA is ContentPresenter presA)
                {
                    object? templateA = presA.GetType().GetProperty("Template",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(presA);
                    string chaineA = presA.GetType().Name;
                    DependencyObject? ancetreA = VisualTreeHelper.GetParent(presA);
                    for (int niveauA = 0; niveauA < 5 && ancetreA != null; niveauA++)
                    {
                        chaineA += "<" + ancetreA.GetType().Name;
                        ancetreA = VisualTreeHelper.GetParent(ancetreA);
                    }
                    presentateursApres.Add($"{chaineA}[contenu={presA.Content?.GetType().Name ?? "null"},template={templateA?.GetType().Name ?? "null"},selecteur={presA.ContentTemplateSelector?.GetType().Name ?? "null"}]");
                }
                int nbA = VisualTreeHelper.GetChildrenCount(noeudA);
                for (int iA = nbA - 1; iA >= 0; iA--) pileA.Push(VisualTreeHelper.GetChild(noeudA, iA));
            }
            ctx.Journal($"DIAG-UIA11 presentateurs après Realize : {string.Join(" ", presentateursApres)}");
        }
        catch (Exception exA) { ctx.Journal($"DIAG-UIA11 presentateurs après Realize illisible : {exA.GetType().Name}"); }
        ctx.VerifierEgal(string.Empty, peerApresHostile.GetItemStatus(),
            "ListBox stockage hostile : ItemStatus de l'item après l'hostile");
        ctx.Verifier(!peerApresHostile.IsRequiredForForm(),
            "ListBox stockage hostile : IsRequiredForForm de l'item après l'hostile");
        ctx.Verifier(!peerApresHostile.IsPassword(),
            "ListBox stockage hostile : IsPassword de l'item après l'hostile");
        ctx.Verifier(peerApresHostile.IsContentElement(),
            "ListBox stockage hostile : IsContentElement de l'item après l'hostile");
        ctx.Verifier(peerApresHostile.IsControlElement(),
            "ListBox stockage hostile : IsControlElement de l'item après l'hostile");
        // Témoin natif (parité AncestorsInvalid) : le
        // chemin cadre GetWrapper -> ContainerFromItem
        // exécute l'Equals consommateur sur un item
        // hostile RÉALISÉ, ListBox natif compris
        // (DoLinearSearch : EqualsEx(itemRéalisé, cherché),
        // sources WPF). GetWrapperPeer est internal
        // virtual : aucun code librairie ne peut
        // l'intercepter — l'exception Dispatcher Equals
        // sur item hostile réalisé est une parité cadre
        // documentée, prouvée ici sans Dispatcher.
        BlocPiegeUia11("temoin-natif");
        var listeNative = new System.Windows.Controls.ListBox { Width = 260, Height = 120 };
        // Gabarit texte fixe (journal 73, verdict Samuel
        // 2026-12-08) : sans lui, le présentateur natif
        // construit son DefaultTemplate sur l'item hostile
        // pendant le PomperAsync et appelle ToString —
        // crash de parité cadre compté par le filet
        // librairie, qu'aucun code librairie ne peut
        // intercepter. Le témoin prouve l'Equals de
        // ContainerFromItem, pas l'expansion ToString :
        // assertions inchangées.
        var gabaritTemoin = new DataTemplate();
        var texteTemoin = new FrameworkElementFactory(typeof(TextBlock));
        texteTemoin.SetValue(TextBlock.TextProperty, "temoin");
        gabaritTemoin.VisualTree = texteTemoin;
        listeNative.ItemTemplate = gabaritTemoin;
        var hostileNatif = new ObjetHostile();
        listeNative.Items.Add("Beta");
        listeNative.Items.Add(hostileNatif);
        ctx.Zone.Children.Add(listeNative);
        await ctx.PomperAsync();
        ctx.Journal(VoisinagePiegeUia11(listeNative, "temoin-natif"));
        var generateurNatif = listeNative.ItemContainerGenerator;
        ctx.Verifier(generateurNatif.ContainerFromItem(hostileNatif) != null,
            "Témoin natif : conteneur de l'hostile introuvable (le filet ne prouve rien)");
        bool equalsNatifLeve = false;
        try { generateurNatif.ContainerFromItem("Beta"); }
        catch (InvalidOperationException) { equalsNatifLeve = true; }
        ctx.Verifier(equalsNatifLeve,
            "Témoin natif : ContainerFromItem natif n'exécute pas l'Equals hostile (parité à revoir)");
        ctx.Zone.Children.Remove(listeNative);
        await ctx.PomperAsync();
        // Piège journal-seulement (UIA-11, journal 65) :
        // dernier invariant présentateur rompu vu par la
        // librairie pendant Realize (assertions inchangées).
        try
        {
            var champDiag = typeof(ListBoxCustom).Assembly.GetType("CustomObjectWPF.Model.PresentateurContenuGarde")
                ?.GetField("DiagDernierInvariant", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            ctx.Journal($"DIAG-UIA11 invariant : {champDiag?.GetValue(null) ?? "aucun"}");
        // DIAG journal 68 (journal-seulement) : compteurs
        // ChooseTemplate/OnPreApplyTemplate du présentateur
        // gardé — le DefaultTemplate a construit malgré
        // l'override au journal 68, nommer le chemin.
        try
        {
            var typePresentateur = typeof(CustomObjectWPF.Model.ListBoxCustom).Assembly
                .GetType("CustomObjectWPF.Model.PresentateurContenuGarde");
            object? LireChamp(string nom) => typePresentateur?
                .GetField(nom, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                ?.GetValue(null);
            ctx.Journal($"DIAG-UIA11 choix : total={LireChamp("DiagChoixTotal")} baseDefaut={LireChamp("DiagChoixBaseDefaut")} substitue={LireChamp("DiagChoixSubstitue")} preApplyDefaut={LireChamp("DiagPreApplyDefaut")} dernier=[{LireChamp("DiagDernierChoix")}]");
            ctx.Journal($"DIAG-UIA11 hostile : choix=[{LireChamp("DiagChoixHostile")}] mesure=[{LireChamp("DiagMesureHostile")}]");
            ctx.Journal($"DIAG-UIA11 defaut : ceinture=[{LireChamp("DiagCeintureDernier")}] mesureDefaut={LireChamp("DiagMesureDefaut")} dernier=[{LireChamp("DiagMesureDefautDernier")}]");
            ctx.Journal($"DIAG-UIA11 preparation : [{LireChamp("DiagPreparationHostile")}]");
        }
        catch (Exception exChoix) { ctx.Journal($"DIAG-UIA11 choix illisible : {exChoix.GetType().Name}"); }
        }
        catch (Exception ex) { ctx.Journal($"DIAG-UIA11 illisible: {ex.GetType().Name}"); }
        listeStockage.SelectedIndex = 35;
        await ctx.PomperAsync();
        var selectionStockage = UiaAide.MotifClient<ISelectionProvider>(
            UiaAide.PeerDe(listeStockage), PatternInterface.Selection, "ListBox stockage hostile");
        ctx.VerifierEgal(1, selectionStockage.GetSelection().Length,
            "ListBox stockage hostile : GetSelection après sélection de l'hostile");
        ctx.Zone.Children.Remove(listeStockage);
        await ctx.PomperAsync();

        BlocPiegeUia11("churn");
        // Cache de peers par référence borné sous churn
        // (re-vérification 2026-12-05, UIA-11) : la valeur du
        // cache était forte et ItemAutomationPeer retient
        // son item — chaque item hostile vu restait retenu
        // pour la vie du peer. 150 items hostiles créent
        // leurs peers (recherche sans résultat = balayage
        // complet), puis sont retirés : après le déclenchement
        // suivant, le cache ne doit garder que l'item vivant.
        var champCache = peerHostile.GetType().GetField("_peersParReference",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        ctx.Verifier(champCache != null, "ListBox hostile : champ _peersParReference introuvable");
        int CompterCache() => ((System.Collections.ICollection)champCache!.GetValue(peerHostile)!).Count;
        for (int i = 0; i < 150; i++) listeHostile.Items.Add(new ObjetHashHostile());
        await ctx.PomperAsync();
        conteneurHostile.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, "introuvable-churn");
        ctx.Journal($"Cache peers par référence après 150 hostiles : {CompterCache()} entrées");
        ctx.Verifier(CompterCache() > 64,
            $"ListBox hostile : cache non alimenté par le churn ({CompterCache()} entrées, le filet ne prouve rien)");
        listeHostile.Items.Clear();
        listeHostile.Items.Add("Beta");
        listeHostile.Items.Add(new ObjetHashHostile());
        await ctx.PomperAsync();
        conteneurHostile.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, string.Empty);
        await ctx.PomperAsync();
        ctx.Journal($"Cache peers par référence après retrait des hostiles : {CompterCache()} entrées");
        ctx.Verifier(CompterCache() <= 2,
            $"ListBox hostile : cache de peers non borné après churn ({CompterCache()} entrées, attendu <= 2)");
        ctx.Zone.Children.Remove(listeHostile);

        // Push 153 (split approuve Samuel 2026-12-09
        // 21:33 EST, journal 152 : coeur=808 ms,
        // coeurNormalise ~777 <= 1 400) : le filet
        // cache-churn (997 ms, 55,2 % du total 1 805)
        // est juge dans le scenario propre UIA-20, avec
        // les memes assertions et seuils FILET-CACHE.
        // UIA-11 garde le coeur, plafond 2 000 inchange.

        BlocPiegeUia11("tab-hostile");
        // --- Harmonisation RA5.8 (triage round 5) : même trou
        // peer par référence sur TabControl et sur la liste de
        // suggestions SearchBox/AutoComplete. TabControl :
        // item brut hash-hostile via ItemsSource + onglet sain.
        var ongletsHostiles = new TabControlCustom
        {
            Width = 320, Height = 180, DisplayMemberPath = nameof(ObjetNomme.Nom),
            ItemsSource = new List<object> { new ObjetNomme { Nom = "Beta" }, new ObjetHashHostile() }
        };
        ctx.Zone.Children.Add(ongletsHostiles);
        await ctx.PomperAsync();
        AutomationPeer peerOngletsHostiles = UiaAide.PeerDe(ongletsHostiles);
        var conteneurOnglets = UiaAide.MotifClient<IItemContainerProvider>(
            peerOngletsHostiles, PatternInterface.ItemContainer, "TabControl hostile");
        IRawElementProviderSimple? ongletHostileTrouve = conteneurOnglets.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, string.Empty);
        ctx.Verifier(ongletHostileTrouve != null,
            "TabControl hostile : FindItemByProperty(nom vide) doit trouver l'item hostile sans lever");
        ctx.VerifierEgal(string.Empty,
            ongletHostileTrouve!.GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id) as string,
            "TabControl hostile : nom UIA de l'item hostile (peer par référence, nom gardé vide)");
        // Même filet cores wrapper que ListBox (re-vérif.
        // peers 2026-12-06), onglet sain APRÈS l'hostile :
        // ContainerFromItem compare l'hostile d'abord.
        var betaApresHostile = new ObjetNomme { Nom = "Beta" };
        var ongletsApres = new TabControlCustom
        {
            Width = 320, Height = 180, DisplayMemberPath = nameof(ObjetNomme.Nom),
            ItemsSource = new List<object> { new ObjetHashHostile(), betaApresHostile }
        };
        ctx.Zone.Children.Add(ongletsApres);
        await ctx.PomperAsync();
        AutomationPeer peerOngletsApres = UiaAide.PeerDe(ongletsApres);
        var methodePeerOnglet = peerOngletsApres.GetType().GetMethod(
            "FindOrCreateItemAutomationPeer",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        ctx.Verifier(methodePeerOnglet != null,
            "TabControl hostile : FindOrCreateItemAutomationPeer introuvable (filet cores wrapper)");
        var peerBetaApres = (AutomationPeer)methodePeerOnglet!.Invoke(
            peerOngletsApres, new object[] { betaApresHostile })!;
        ctx.VerifierEgal(string.Empty, peerBetaApres.GetItemStatus(),
            "TabControl hostile : ItemStatus de l'onglet après l'hostile");
        ctx.Verifier(!peerBetaApres.IsRequiredForForm(),
            "TabControl hostile : IsRequiredForForm de l'onglet après l'hostile");
        ctx.Verifier(!peerBetaApres.IsPassword(),
            "TabControl hostile : IsPassword de l'onglet après l'hostile");
        ctx.Verifier(peerBetaApres.IsContentElement(),
            "TabControl hostile : IsContentElement de l'onglet après l'hostile");
        ctx.Verifier(peerBetaApres.IsControlElement(),
            "TabControl hostile : IsControlElement de l'onglet après l'hostile");
        ctx.Zone.Children.Remove(ongletsApres);
        await ctx.PomperAsync();
        int ongletsExposes = 0;
        foreach (AutomationPeer enfant in ChronoGetChildren152(peerOngletsHostiles, "tab-hostile"))
            if (enfant.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider) ongletsExposes++;
        ctx.VerifierEgal(2, ongletsExposes,
            "TabControl hostile : GetChildren doit exposer l'onglet sain et l'hostile sans lever");
        ctx.Zone.Children.Remove(ongletsHostiles);

        BlocPiegeUia11("searchbox");
        // --- Suggestions SearchBox : item hash-hostile dans la
        // liste de suggestions (peer ListeSuggestions).
        var rechercheHostile = new SearchBoxCustom
        {
            Width = 260, ItemsSource = new List<object> { "Beta", new ObjetHashHostile() }
        };
        ctx.Zone.Children.Add(rechercheHostile);
        await ctx.PomperAsync();
        var expansionHostile = UiaAide.MotifClient<IExpandCollapseProvider>(
            UiaAide.PeerDe(rechercheHostile), PatternInterface.ExpandCollapse, "SearchBox hostile");
        expansionHostile.Expand();
        await ctx.PomperAsync();
        var listeSuggestions = rechercheHostile.Template.FindName(
            "PART_SuggestionListBox", rechercheHostile) as ListBox;
        ctx.Verifier(listeSuggestions != null, "SearchBox hostile : PART_SuggestionListBox introuvable");
        AutomationPeer peerSuggestions = UiaAide.PeerDe(listeSuggestions!);
        var conteneurSuggestions = UiaAide.MotifClient<IItemContainerProvider>(
            peerSuggestions, PatternInterface.ItemContainer, "Suggestions hostiles");
        IRawElementProviderSimple? suggestionHostile = conteneurSuggestions.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, string.Empty);
        ctx.Verifier(suggestionHostile != null,
            "Suggestions hostiles : FindItemByProperty(nom vide) doit trouver l'item hostile sans lever");
        AutomationPeer? peerBetaSuggestion = null;
        foreach (AutomationPeer enfant in ChronoGetChildren152(peerSuggestions, "searchbox-suggestions"))
            if (enfant.GetName() == "Beta") peerBetaSuggestion = enfant;
        ctx.Verifier(peerBetaSuggestion != null,
            "Suggestions hostiles : GetChildren doit exposer Beta sans lever");
        expansionHostile.Collapse();
        ctx.Zone.Children.Remove(rechercheHostile);

        BlocPiegeUia11("groupe");
        // --- Groupement + item hostile (audit rétrospectif
        // 0f2d321, durci au triage 97c6278) :
        // EnfantsItemsGardes rend null sous
        // GroupDescriptions et GetChildrenCore retombe sur la
        // base sous try/catch. Contrairement à ce que ce
        // filet supposait, le GetChildrenCore natif de
        // GroupItemAutomationPeer hache les items (stockage
        // local addedChildren + ItemPeers[item] = peer) :
        // la librairie substitue un peer de groupe gardé
        // qui reconstruit par conteneur sans hachage. Le
        // filet prouve par le chemin client que les groupes
        // et l'item hostile restent exposés sans exception —
        // un repli vide (catch) échouerait ici.
        var sourceGroupee = new List<object>
        {
            new ObjetNomme { Nom = "Alpha" },
            new ObjetNomme { Nom = "Beta" },
            new ObjetHashHostile()
        };
        // Groupement par la vue de la librairie (UIA-11,
        // journal 67) : poser la PropertyGroupDescription
        // sur la vue par défaut native levait dans
        // ListCollectionView.PrepareGroups ->
        // TypeDescriptor.NodeFor (hachage de l'instance
        // hostile) avant même que la librairie reçoive la
        // vue — un ListBox natif lève à la même ligne
        // (parité cadre, aucun code librairie ne peut
        // intercepter une vue qu'on ne lui a pas encore
        // donnée). Le chemin client réel d'un hôte qui
        // groupe sur le contrôle pose la description sur
        // liste.Items.GroupDescriptions : VueSure groupe
        // sans hacher l'instance. Assertions inchangées.
        var listeGroupee = new ListBoxCustom
        {
            Width = 260, Height = 160, ItemsSource = sourceGroupee, DisplayMemberPath = "Nom"
        };
        listeGroupee.Items.GroupDescriptions.Add(new PropertyGroupDescription("Nom"));
        listeGroupee.GroupStyle.Add(new GroupStyle());
        ctx.Zone.Children.Add(listeGroupee);
        await ctx.PomperAsync();
        ctx.Verifier(listeGroupee.Items.GroupDescriptions.Count > 0,
            "ListBox groupée hostile : GroupDescriptions absent (filet groupement invalide)");
        AutomationPeer peerGroupe = UiaAide.PeerDe(listeGroupee);
        List<AutomationPeer> enfantsGroupes = ChronoGetChildren152(peerGroupe, "groupe-1");
        // DIAG journal 68 (journal-seulement) : état de la
        // branche groupement du peer (base/exception).
        try
        {
            var typePeer = typeof(CustomObjectWPF.Model.ListBoxCustom).Assembly
                .GetType("CustomObjectWPF.Model.ListBoxCustomAutomationPeer");
            object? etatGroupe = typePeer?
                .GetField("DiagGroupeEnfants", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                ?.GetValue(null);
            ctx.Journal($"DIAG-UIA11-G : enfants={enfantsGroupes.Count} etat=[{etatGroupe}] conteneurs={listeGroupee.ItemContainerGenerator.Status}");
            int groupesVisuels = 0;
            var pileG = new Stack<DependencyObject>();
            pileG.Push(listeGroupee);
            while (pileG.Count > 0)
            {
                DependencyObject noeudG = pileG.Pop();
                if (noeudG is GroupItem) groupesVisuels++;
                int nbG = VisualTreeHelper.GetChildrenCount(noeudG);
                for (int iG = nbG - 1; iG >= 0; iG--) pileG.Push(VisualTreeHelper.GetChild(noeudG, iG));
            }
            ctx.Journal($"DIAG-UIA11-G2 : groupesVisuels={groupesVisuels} groupesVue={listeGroupee.Items.Groups?.Count} descriptions={listeGroupee.Items.GroupDescriptions?.Count}");
            var typeVue = typeof(CustomObjectWPF.Model.ListBoxCustom).Assembly
                .GetType("CustomObjectWPF.Model.SelectionSelectorGarde+VueSure");
            object? etatGroupes = typeVue?
                .GetField("DiagGroupes", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                ?.GetValue(null);
            ctx.Journal($"DIAG-UIA11-G3 : etat=[{etatGroupes}]");
        }
        catch (Exception exG) { ctx.Journal($"DIAG-UIA11-G illisible : {exG.GetType().Name}"); }
        ctx.Verifier(enfantsGroupes.Count >= 2,
            $"ListBox groupée hostile : GetChildren rend {enfantsGroupes.Count} enfant(s), attendu les peers de groupe (repli vide = trou)");
        AutomationPeer? peerBetaGroupe = null;
        AutomationPeer? peerHostileGroupe = null;
        foreach (AutomationPeer groupe in enfantsGroupes)
        {
            foreach (AutomationPeer enfant in ChronoGetChildren152(groupe, "groupe-enfants-1"))
            {
                if (enfant.GetName() == "Beta") peerBetaGroupe = enfant;
                if (enfant.GetName() == string.Empty) peerHostileGroupe = enfant;
            }
        }
        ctx.Verifier(peerBetaGroupe != null,
            "ListBox groupée hostile : peer Beta absent des enfants de groupe");
        ctx.Verifier(peerHostileGroupe != null,
            "ListBox groupée hostile : peer hostile (nom gardé vide) absent des enfants de groupe");
        var conteneurGroupe = UiaAide.MotifClient<IItemContainerProvider>(
            peerGroupe, PatternInterface.ItemContainer, "ListBox groupée hostile");
        IRawElementProviderSimple? hostileGroupeTrouve = conteneurGroupe.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, string.Empty);
        ctx.Verifier(hostileGroupeTrouve != null,
            "ListBox groupée hostile : FindItemByProperty(nom vide) doit trouver l'item hostile sans lever");
        IRawElementProviderSimple? betaGroupeTrouve = conteneurGroupe.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, "Beta");
        ctx.Verifier(betaGroupeTrouve != null,
            "ListBox groupée hostile : FindItemByProperty(Beta) sans résultat");
        // 2e descente + sélection de l'hostile groupé
        // (UIA-11/15, run 97c6278) : le GetChildrenCore
        // natif de GroupItemAutomationPeer posait chaque
        // item dans un ItemPeersStorage LOCAL
        // (addedChildren[item] = peer, ItemPeers[item] =
        // peer) — SetWeak hachait l'item hostile dès la
        // descente client dans le groupe, hors de nos
        // stockages neutralisés. Peer de groupe gardé
        // substitué : descente répétée et sélection sans
        // exception, RuntimeId lisible par le provider.
        foreach (AutomationPeer groupe in ChronoGetChildren152(peerGroupe, "groupe-2"))
        {
            foreach (AutomationPeer enfant in ChronoGetChildren152(groupe, "groupe-enfants-2"))
                _ = enfant.GetName();
        }
        var selectionHostileGroupe = hostileGroupeTrouve!
            .GetPatternProvider(SelectionItemPatternIdentifiers.Pattern.Id) as ISelectionItemProvider
            ?? throw new AnomalieException("ListBox groupée hostile : hostile sans motif SelectionItem");
        selectionHostileGroupe.Select();
        await ctx.PomperAsync();
        ctx.Verifier(selectionHostileGroupe.IsSelected,
            "ListBox groupée hostile : hostile non sélectionné après Select() en groupe");
        _ = hostileGroupeTrouve.GetPropertyValue(AutomationElementIdentifiers.RuntimeIdProperty.Id);
        ctx.Zone.Children.Remove(listeGroupee);

        BlocPiegeUia11("R-deux-hostiles");
        // R (re-vérification adverse 2026-12-07) : deux
        // hostiles distincts = deux peers distincts (le
        // peer inerte partagé ne sert que de stub de
        // wrapper, jamais d'identité), parent réel
        // conservé, Realize après retrait de la source =
        // ElementNotAvailable propre.
        var sourceDeuxHostiles = new System.Collections.ObjectModel.ObservableCollection<object>
        {
            new ObjetHashHostile(),
            new ObjetHashHostile(),
            new ObjetNomme { Nom = "sain" },
        };
        var listeDeux = new ListBoxCustom { Width = 300, Height = 140, ItemsSource = sourceDeuxHostiles };
        ctx.Zone.Children.Add(listeDeux);
        await ctx.PomperAsync();
        AutomationPeer peerDeux = UiaAide.PeerDe(listeDeux);
        List<AutomationPeer> enfantsDeux = ChronoGetChildren152(peerDeux, "R-deux-hostiles");
        ctx.Verifier(enfantsDeux.Count == 3, $"R UIA-11 : enfants {enfantsDeux.Count}, attendu 3");
        ctx.Verifier(!ReferenceEquals(enfantsDeux[0], enfantsDeux[1]),
            "R UIA-11 : les deux hostiles partagent le même peer");
        ctx.Verifier(ReferenceEquals(enfantsDeux[0].GetParent(), peerDeux)
            && ReferenceEquals(enfantsDeux[1].GetParent(), peerDeux),
            "R UIA-11 : parent des hostiles != peer de la liste");
        var selectionDeux = UiaAide.MotifClient<ISelectionProvider>(peerDeux, PatternInterface.Selection, "R UIA-11");
        listeDeux.SelectedIndex = 0;
        await ctx.PomperAsync();
        IRawElementProviderSimple[] choixH0 = selectionDeux.GetSelection();
        ctx.Verifier(choixH0.Length == 1, $"R UIA-11 : GetSelection hostile 0 = {choixH0.Length}, attendu 1");
        listeDeux.SelectedIndex = 1;
        await ctx.PomperAsync();
        IRawElementProviderSimple[] choixH1 = selectionDeux.GetSelection();
        ctx.Verifier(choixH1.Length == 1, $"R UIA-11 : GetSelection hostile 1 = {choixH1.Length}, attendu 1");
        ctx.Verifier(!ReferenceEquals(choixH0[0], choixH1[0]), "R UIA-11 : fournisseurs hostiles identiques");
        int[] runtimeH0 = choixH0[0].GetPropertyValue(AutomationElementIdentifiers.RuntimeIdProperty.Id) as int[]
            ?? throw new AnomalieException("R UIA-11 : RuntimeId hostile 0 illisible");
        int[] runtimeH1 = choixH1[0].GetPropertyValue(AutomationElementIdentifiers.RuntimeIdProperty.Id) as int[]
            ?? throw new AnomalieException("R UIA-11 : RuntimeId hostile 1 illisible");
        ctx.Verifier(!runtimeH0.SequenceEqual(runtimeH1), "R UIA-11 : RuntimeId hostiles identiques");
        var virtualiseH1 = UiaAide.MotifClient<IVirtualizedItemProvider>(enfantsDeux[1], PatternInterface.VirtualizedItem, "R UIA-11");
        sourceDeuxHostiles.RemoveAt(1);
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => virtualiseH1.Realize(),
            "R UIA-11 : Realize après retrait de la source doit lever ElementNotAvailable");
        ctx.Zone.Children.Remove(listeDeux);

        BlocPiegeUia11("fin");
        // Push 153 (split approuve Samuel 2026-12-09) :
        // le filet cache-churn vit maintenant dans UIA-20 ;
        // UIA-11 ne juge que le coeur (plafond 2 000
        // inchange). Synthese journal-seul du coeur :
        // temps mural total et sites GetChildren, pour
        // suivre le coeur apres le split (reference 152 :
        // coeur=808 ms a facteur shard 1,04, coeurNormalise
        // ~777 <= 1 400, split viable par seuil
        // pre-enregistre). Aucune assertion touchee.
        {
            var chronoCoeur153 = System.Diagnostics.Stopwatch.StartNew();
            long totalGetChildren153 = 0;
            foreach (long vGc153 in getChildrenTotaux152.Values) totalGetChildren153 += vGc153;
            ctx.Journal($"PIEGE-UIA11-COEUR153 total={tempsBlocsPiege152.GetValueOrDefault("fin", -1)} coeurGetChildren={totalGetChildren153} coeurRealize36={msRealizeTotal152} (filet cache-churn juge dans UIA-20 depuis le push 153 ; reference 152 coeur=808 filet=997)");
            foreach (var siteGc153 in getChildrenTotaux152)
                ctx.Journal($"PIEGE-UIA11-COEUR153 getchildren site={siteGc153.Key} total={siteGc153.Value} appels={getChildrenComptes152[siteGc153.Key]} max={getChildrenMax152[siteGc153.Key]}");
            chronoCoeur153.Stop();
            ctx.ExclureTempsJournalSeul(chronoCoeur153.ElapsedMilliseconds, "synthese coeur UIA-11 push 153");
        }

        ctx.Journal(ContextePiegeUia11());
        ctx.Journal("ListBox/TabControl : Selection, ItemContainer, positions, DisplayMemberPath, hostile OK");
    }

    private sealed class ObjetNomme
    {
        public string Nom { get; set; } = string.Empty;
    }

    private sealed class ObjetHashHostile
    {
        public override int GetHashCode() => throw new InvalidOperationException("GetHashCode hostile");
        public override bool Equals(object? obj) => throw new InvalidOperationException("Equals hostile");
        public override string ToString() => throw new InvalidOperationException("ToString hostile");
    }

    // ObjetHashHostileCompteur : deplace dans UIA-20 au push 153 (split du filet cache-churn).
}

// =====================================================================
// UIA-12 — Expander / Card / Divider / ScrollViewer / Toast /
// Segmented : noms, focus, défilement, péremption (équipe B)

// =====================================================================
// UIA-20 — Filet cache de peers sous churn par lots (split UIA-11,
// push 153, decision Samuel 2026-12-09 21:33 EST)
// =====================================================================
// Le filet cache-churn vivait dans UIA-11 : au journal 152 il
// pesait 997 ms sur un total de 1 805 (55,2 %), pendant que le
// coeur (realisation, GetChildren, Realize 36, recherches et
// selections) mesurait 808 ms, soit coeurNormalise ~777 a
// facteur shard 1,04 — sous le seuil pre-enregistre de 1 400,
// split viable. Le filet est donc juge ici, en scenario
// propre, avec EXACTEMENT les memes assertions et seuils
// FILET-CACHE que dans UIA-11 (permanents=10, lots 10x50,
// cacheAlimente>50, borne apres retrait sans UIA <=10,
// identite ReferenceEquals+RuntimeId, collectable
// WeakReferenceMorte, hash/Equals/ToString non gardes = 0,
// sondes gardees > 0). Le total de scenarios passe de 303 a
// 304.
//
// Plafond (SeuilLentMs) mesure sur le cout du filet au
// journal 152 : filetCacheChurn=997 ms (filetLots=822 +
// reste post-lots 175), facteur shard 1,04 -> normalise
// ~959 ; setup du scenario (creation liste, premiere pompe,
// PeerDe, selection initiale, ~97 ms mesures au bloc
// « churn » du 152, normalise ~93) -> cout sain normalise
// ~1 052. Plafond absolu 1 800 = cout sain x 1,71 : marge
// nommee +71 %, flip a facteur 1,71 (facteurs shard
// observes jusqu'a 1,54 au journal 151) ; une regression du
// filet de +71 % ou plus reste Lent a facteur 1,0 — la
// detection est preservee des deux cotes du split (coeur
// UIA-11 : plafond 2 000 inchange, flip 2,57 sur coeur
// normalise 777).
public sealed class UiaCacheChurnFilet : ScenarioBase
{
    public override string Id => "UIA-20";
    public override long SeuilLentMs => 1800;
    public override string Groupe => "Accessibilité";
    public override string Titre => "Cache de peers sous churn par lots : borne, identité, collectable";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Filet du cache de peers par référence sous churn par lots (10 permanents dont 1 hostile compteur, " +
        "10 lots de 50 hostiles ajoutés puis retirés) : le cache doit être alimenté par le balayage (> 50), " +
        "puis borné (<= 10) après retrait SANS aucun appel UIA (la purge vient du changement de collection), " +
        "l'item retiré doit être collectable (WeakReference morte après GC), l'identité du peer permanent " +
        "survit au churn (ReferenceEquals + RuntimeId), RaiseSelectionEvents sur item retiré retrouve le peer " +
        "d'origine avant purge puis le recrée proprement, et aucun code consommateur hostile " +
        "(GetHashCode/Equals/ToString) n'est appelé hors helpers gardés (compteurs non gardés = 0, sondes > 0). " +
        "Scénario créé au push 153 par split de UIA-11 (journal 152 : filet 997 ms, coeur 808 ms).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Filet cache de peers sous churn par lots (UIA-11,
        // réserve 2026-12-09) : la purge doit venir du
        // changement de collection, sans appel UIA après le
        // dernier retrait (seul PomperAsync, qui draine le
        // Dispatcher, sépare le retrait de la lecture du
        // compteur par réflexion). Ancien code : purge par
        // présence seulement dans PeerParReference passé 64
        // entrées sur appel UIA — ici 60 entrées après
        // balayage (10 permanents + lot de 50), seuil jamais
        // franchi après retrait : compteur figé à 60 > borne
        // 10, le filet échoue sur l'ancien code par
        // construction chiffrée. Filet Dispatcher : celui du
        // runner (0 exigé sur UIA-11, ScenarioRunner).
        ObjetHashHostileCompteur.ReinitialiserCompteurs();
        ctx.Journal("FILET-CACHE seuils pré-enregistrés : permanents=10 lots=10x50 cacheAlimenté>50 borneAprèsRetraitSansUia<=10 identitéPermanente=ReferenceEquals+RuntimeId collectable=WeakReferenceMorte hashEqualsToStringNonGardés=0 sondesGardées>0");
        var sourceChurn = new System.Collections.ObjectModel.ObservableCollection<object>();
        for (int pChurn = 0; pChurn < 9; pChurn++) sourceChurn.Add("Perma" + pChurn);
        var hostilePermanent = new ObjetHashHostileCompteur();
        sourceChurn.Add(hostilePermanent);
        var listeChurn = new ListBoxCustom { Width = 260, Height = 160, ItemsSource = sourceChurn };
        ctx.Zone.Children.Add(listeChurn);
        await ctx.PomperAsync();
        AutomationPeer peerChurn = UiaAide.PeerDe(listeChurn);
        var conteneurChurn = UiaAide.MotifClient<IItemContainerProvider>(peerChurn, PatternInterface.ItemContainer, "ListBox cache churn");
        var champCacheChurn = peerChurn.GetType().GetField("_peersParReference",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        ctx.Verifier(champCacheChurn != null, "Cache churn : champ _peersParReference introuvable");
        int CompterCacheChurn() => ((System.Collections.ICollection)champCacheChurn!.GetValue(peerChurn)!).Count;
        var methodePeerChurn = peerChurn.GetType().GetMethod("FindOrCreateItemAutomationPeer",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        ctx.Verifier(methodePeerChurn != null, "Cache churn : FindOrCreateItemAutomationPeer introuvable");
        AutomationPeer PeerChurnDe(object itemChurn) => (AutomationPeer)methodePeerChurn!.Invoke(peerChurn, new object[] { itemChurn })!;
        AutomationPeer peerPermanentAvant = PeerChurnDe(hostilePermanent);
        listeChurn.SelectedIndex = 9;
        await ctx.PomperAsync();
        var selectionChurn = UiaAide.MotifClient<ISelectionProvider>(peerChurn, PatternInterface.Selection, "ListBox cache churn");
        int[] runtimePermanentAvant = selectionChurn.GetSelection()[0].GetPropertyValue(AutomationElementIdentifiers.RuntimeIdProperty.Id) as int[]
            ?? throw new AnomalieException("Cache churn : RuntimeId du permanent illisible avant churn");
        // Piège PIEGE-CACHE (Lent 146, journal-seul) :
        // sous-chronos par phase du lot + deltas des
        // compteurs hostiles et des compteurs diag librairie
        // (UiaHelper/BornesSecurite, lus par réflexion).
        // Aucune opération, assertion ou pompe du filet
        // n'est changée ; le temps des lectures et de la
        // ligne journal est exclu de la durée jugée (patron
        // piège voisinage ci-dessus). Seuils pré-enregistrés
        // (dossier uia11-uia13-lent146) : balayages inertes
        // et entrées balayées nomment la part des stockages ;
        // dEquals sépare PremieresOccurrences (balayage) des
        // sondes de garde (ajouts/retraits).
        long LireDiagCache(string nomDiag)
        {
            try
            {
                var typeDiag = nomDiag.StartsWith("DiagEgalSur", StringComparison.Ordinal)
                    ? typeof(CustomObjectWPF.Model.ListBoxCustom).Assembly.GetType("CustomObjectWPF.Model.BornesSecurite")
                    : typeof(CustomObjectWPF.Model.ListBoxCustom).Assembly.GetType("CustomObjectWPF.Model.UiaHelper");
                return typeDiag?.GetField(nomDiag,
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                    ?.GetValue(null) is long valeurDiag ? valeurDiag : -1;
            }
            catch { return -1; }
        }
        // Piège décomposition 152 : 9e compteur, les
        // appels EgalSur (BornesSecurite), pour isoler
        // les sondes du FindItem pur ci-dessous.
        (long, long, long, long, long, long, long, long, long) InstantaneCache() => (
            ObjetHashHostileCompteur.EqualsGarde, ObjetHashHostileCompteur.HashGarde,
            ObjetHashHostileCompteur.ToStringGarde, LireDiagCache("DiagInerteBalayages"),
            LireDiagCache("DiagInerteEntreesBalayees"), LireDiagCache("DiagRetirerEntreesBalayees"),
            LireDiagCache("DiagSondesEqualsHostile"), LireDiagCache("DiagEgalSurLeves"),
            LireDiagCache("DiagEgalSurAppels"));
        WeakReference<object>? faibleTemoin = null;
        // Piège décomposition 152 (journal-seul) :
        // sommes des lots pour la synthèse de fin.
        long totalLots152 = 0, totalFindItem152 = 0, totalAjouts152 = 0, totalRetraits152 = 0, totalPompes152 = 0;
        long totalFindItemAppels152 = 0, totalFindItemLeves152 = 0, totalFindItemSondes152 = 0, totalFindItemPeers152 = 0;
        // Piège UIA-20 (lot 263, journal-seul) : présence
        // d'auditeurs et CPU processus des lots. Lent local
        // 2026-12-13 (jugée 2 054, plafond 1 800 ; CI
        // 487-793) : coût uniforme par lot (~174 ms, aucun
        // stall), mais la synthèse ne disait ni si un
        // auditeur réel écoutait, ni si le processus
        // travaillait ou attendait le client.
        bool auditeurStructureUia20 = AutomationPeer.ListenerExists(AutomationEvents.StructureChanged);
        bool auditeurSelectionUia20 = AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected);
        long cpuProc0LotsUia20 = (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
        for (int lot = 0; lot < 10; lot++)
        {
            var chronoLectureCache = System.Diagnostics.Stopwatch.StartNew();
            var instantaneDebut = InstantaneCache();
            chronoLectureCache.Stop();
            ctx.ExclureTempsJournalSeul(chronoLectureCache.ElapsedMilliseconds, "piège PIEGE-CACHE lecture compteurs");
            var chronoLotCache = System.Diagnostics.Stopwatch.StartNew();
            for (int iLot = 0; iLot < 50; iLot++)
            {
                var hostileLot = new ObjetHashHostileCompteur();
                if (lot == 0 && iLot == 30) faibleTemoin = new WeakReference<object>(hostileLot);
                sourceChurn.Add(hostileLot);
            }
            long msAjouts = chronoLotCache.ElapsedMilliseconds;
            chronoLotCache.Restart();
            await ctx.PomperAsync();
            long msPompeAjouts = chronoLotCache.ElapsedMilliseconds;
            chronoLotCache.Restart();
            // Piège décomposition 152 : instantanés avant
            // et après le FindItem seul (la fenêtre
            // « balayage » historique inclut la pompe des
            // ajouts) ; lectures exclues de la jugée.
            chronoLectureCache.Restart();
            var instantaneFindItemAvant = InstantaneCache();
            int cacheAvantFindItem152 = CompterCacheChurn();
            chronoLectureCache.Stop();
            ctx.ExclureTempsJournalSeul(chronoLectureCache.ElapsedMilliseconds, "piège PIEGE-CACHE lecture compteurs");
            conteneurChurn.FindItemByProperty(
                null, AutomationElementIdentifiers.NameProperty.Id, "introuvable-cache-churn");
            long msFindItem = chronoLotCache.ElapsedMilliseconds;
            chronoLectureCache.Restart();
            var instantaneFindItemApres = InstantaneCache();
            int cacheApresFindItem152 = CompterCacheChurn();
            chronoLectureCache.Stop();
            ctx.ExclureTempsJournalSeul(chronoLectureCache.ElapsedMilliseconds, "piège PIEGE-CACHE lecture compteurs");
            ctx.Journal($"PIEGE-CACHE-FINDITEM lot {lot} ms={msFindItem} dAppelsEgalSur={instantaneFindItemApres.Item9 - instantaneFindItemAvant.Item9} dLeves={instantaneFindItemApres.Item8 - instantaneFindItemAvant.Item8} dSondes={instantaneFindItemApres.Item7 - instantaneFindItemAvant.Item7} dEquals={instantaneFindItemApres.Item1 - instantaneFindItemAvant.Item1} dHash={instantaneFindItemApres.Item2 - instantaneFindItemAvant.Item2} dToString={instantaneFindItemApres.Item3 - instantaneFindItemAvant.Item3} peersCrees={cacheApresFindItem152 - cacheAvantFindItem152}");
            totalFindItem152 += msFindItem;
            totalFindItemAppels152 += instantaneFindItemApres.Item9 - instantaneFindItemAvant.Item9;
            totalFindItemLeves152 += instantaneFindItemApres.Item8 - instantaneFindItemAvant.Item8;
            totalFindItemSondes152 += instantaneFindItemApres.Item7 - instantaneFindItemAvant.Item7;
            totalFindItemPeers152 += cacheApresFindItem152 - cacheAvantFindItem152;
            chronoLotCache.Restart();
            chronoLectureCache.Restart();
            var instantaneBalayage = InstantaneCache();
            chronoLectureCache.Stop();
            ctx.ExclureTempsJournalSeul(chronoLectureCache.ElapsedMilliseconds, "piège PIEGE-CACHE lecture compteurs");
            ctx.Journal($"FILET-CACHE lot {lot} après balayage : cache={CompterCacheChurn()} entrées");
            ctx.Verifier(CompterCacheChurn() > 50,
                $"Cache churn lot {lot} : cache non alimenté par le balayage ({CompterCacheChurn()} entrées, le filet ne prouve rien)");
            for (int iRetrait = 0; iRetrait < 50; iRetrait++) sourceChurn.RemoveAt(10);
            long msRetraits = chronoLotCache.ElapsedMilliseconds;
            chronoLotCache.Restart();
            await ctx.PomperAsync();
            long msPompeRetraits = chronoLotCache.ElapsedMilliseconds;
            int cacheApresRetrait = CompterCacheChurn();
            ctx.Journal($"FILET-CACHE lot {lot} après retrait sans appel UIA : cache={cacheApresRetrait} entrées");
            ctx.Verifier(cacheApresRetrait <= 10,
                $"Cache churn lot {lot} : cache non borné après retrait sans appel UIA ({cacheApresRetrait} entrées, attendu <= 10)");
            chronoLectureCache.Restart();
            var instantaneFin = InstantaneCache();
            ctx.Journal($"PIEGE-CACHE lot {lot} ajouts={msAjouts} pompeAjouts={msPompeAjouts} finditem={msFindItem} retraits={msRetraits} pompeRetraits={msPompeRetraits} dEqualsBalayage={instantaneBalayage.Item1 - instantaneDebut.Item1} dEqualsRetrait={instantaneFin.Item1 - instantaneBalayage.Item1} dHash={instantaneFin.Item2 - instantaneDebut.Item2} dToString={instantaneFin.Item3 - instantaneDebut.Item3} dInerteBalayages={instantaneFin.Item4 - instantaneDebut.Item4} dInerteEntrees={instantaneFin.Item5 - instantaneDebut.Item5} dRetirerEntrees={instantaneFin.Item6 - instantaneDebut.Item6} dSondes={instantaneFin.Item7 - instantaneDebut.Item7} dEgalSurLeves={instantaneFin.Item8 - instantaneDebut.Item8} dAppelsEgalSur={instantaneFin.Item9 - instantaneDebut.Item9}");
            totalAjouts152 += msAjouts;
            totalRetraits152 += msRetraits;
            totalPompes152 += msPompeAjouts + msPompeRetraits;
            totalLots152 += msAjouts + msPompeAjouts + msFindItem + msRetraits + msPompeRetraits;
            chronoLectureCache.Stop();
            ctx.ExclureTempsJournalSeul(chronoLectureCache.ElapsedMilliseconds, "piège PIEGE-CACHE lecture compteurs");
        }
        // Item retiré collectable : GC forcé SANS aucune
        // relecture UIA préalable — la purge seule (cache,
        // enfants natifs reconstruits, stockages natifs
        // évincés) doit avoir libéré le témoin (lot 0,
        // index 40, jamais réalisé).
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        ctx.Verifier(faibleTemoin != null && !faibleTemoin.TryGetTarget(out _),
            "Cache churn : item hostile retiré encore retenu après purge et GC (WeakReference vivante)");
        // Identité du peer permanent à travers le churn.
        AutomationPeer peerPermanentApres = PeerChurnDe(hostilePermanent);
        ctx.Verifier(ReferenceEquals(peerPermanentAvant, peerPermanentApres),
            "Cache churn : identité du peer permanent rompue à travers le churn");
        int[] runtimePermanentApres = selectionChurn.GetSelection()[0].GetPropertyValue(AutomationElementIdentifiers.RuntimeIdProperty.Id) as int[]
            ?? throw new AnomalieException("Cache churn : RuntimeId du permanent illisible après churn");
        ctx.Verifier(runtimePermanentAvant.SequenceEqual(runtimePermanentApres),
            "Cache churn : RuntimeId du peer permanent changé à travers le churn");
        // RaiseSelectionEvents sur item retiré : le peer
        // d'origine est retrouvé avant la purge différée
        // (aucune pompe entre le retrait et la lecture),
        // puis recréé proprement après purge.
        var hostileSelection = new ObjetHashHostileCompteur();
        sourceChurn.Add(hostileSelection);
        await ctx.PomperAsync();
        listeChurn.SelectedIndex = 10;
        await ctx.PomperAsync();
        AutomationPeer peerSelectionAvant = PeerChurnDe(hostileSelection);
        sourceChurn.RemoveAt(10);
        AutomationPeer peerSelectionRetire = PeerChurnDe(hostileSelection);
        ctx.Verifier(ReferenceEquals(peerSelectionAvant, peerSelectionRetire),
            "Cache churn : RaiseSelectionEvents sur item retiré ne retrouve pas le peer d'origine avant purge");
        await ctx.PomperAsync();
        int cacheApresSelection = CompterCacheChurn();
        ctx.Journal($"FILET-CACHE après retrait de l'item sélectionné : cache={cacheApresSelection} entrées");
        ctx.Verifier(cacheApresSelection <= 10,
            $"Cache churn : cache non borné après retrait de l'item sélectionné ({cacheApresSelection} entrées, attendu <= 10)");
        AutomationPeer peerSelectionRecree = PeerChurnDe(hostileSelection);
        ctx.Verifier(peerSelectionRecree != null,
            "Cache churn : peer d'item retiré non recréé après purge");
        ctx.Journal($"FILET-CACHE après recréation demandée d'un item retiré : cache={CompterCacheChurn()} entrées (entrée d'item absent explicitement demandé, parité ItemPeers natif)");
        // Aucun code consommateur hors helpers gardés
        // préexistants (sondes d'hostilité, égalité gardée,
        // résolution de nom gardée — tous sous try/catch et
        // inchangés par le correctif du cache ; discrimination
        // par premier cadre librairie, voir la classe).
        ctx.Journal($"FILET-CACHE compteurs hostiles : hashNonGardé={ObjetHashHostileCompteur.HashNonGarde} equalsNonGardé={ObjetHashHostileCompteur.EqualsNonGarde} toStringNonGardé={ObjetHashHostileCompteur.ToStringNonGarde} hashGardé={ObjetHashHostileCompteur.HashGarde} equalsGardé={ObjetHashHostileCompteur.EqualsGarde} toStringGardé={ObjetHashHostileCompteur.ToStringGarde}");
        for (int iPile = 0; iPile < ObjetHashHostileCompteur.PilesEqualsNonGarde.Count; iPile++)
            ctx.Journal($"PIEGE-EQUALS-142 pile {iPile + 1} : {ObjetHashHostileCompteur.PilesEqualsNonGarde[iPile]}");
        ctx.Verifier(ObjetHashHostileCompteur.HashGarde > 0 && ObjetHashHostileCompteur.EqualsGarde > 0,
            "Cache churn : sondes gardées jamais exercées (filet compteurs sans valeur)");
        ctx.VerifierEgal(0, ObjetHashHostileCompteur.HashNonGarde,
            "Cache churn : GetHashCode consommateur appelé hors helper gardé");
        ctx.VerifierEgal(0, ObjetHashHostileCompteur.EqualsNonGarde,
            "Cache churn : Equals consommateur appelé hors helper gardé");
        ctx.VerifierEgal(0, ObjetHashHostileCompteur.ToStringNonGarde,
            "Cache churn : ToString consommateur appelé hors helper gardé");
        ctx.Zone.Children.Remove(listeChurn);
        await ctx.PomperAsync();

        // Push 153 : synthese journal-seul du filet
        // (totaux des lots, pour suivre le cout du filet
        // contre son plafond mesure ; reference 152 :
        // filetLots=822, filetCacheChurn=997).
        {
            var chronoSynth153 = System.Diagnostics.Stopwatch.StartNew();
            ctx.Journal($"PIEGE-UIA20 synthese filetLots={totalLots152} filetFinditem={totalFindItem152} filetAjouts={totalAjouts152} filetRetraits={totalRetraits152} filetPompes={totalPompes152} finditemAppelsEgalSur={totalFindItemAppels152} finditemLeves={totalFindItemLeves152} finditemSondes={totalFindItemSondes152} finditemPeersCrees={totalFindItemPeers152} auditeurStructure={auditeurStructureUia20} auditeurSelection={auditeurSelectionUia20} cpuProcLotsMs={(long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds - cpuProc0LotsUia20} (plafond 1 800, cout sain normalise ~1 052 au journal 152 ; cpuProc << filetLots = attente client auditeur)");
            chronoSynth153.Stop();
            ctx.ExclureTempsJournalSeul(chronoSynth153.ElapsedMilliseconds, "synthese filet UIA-20 push 153");
        }
        // Témoins journal-seuls 152 : même recherche
        // introuvable sur 60 chaînes (aucun hostile),
        // librairie et natif, pour séparer le coût du
        // balayage et de la création de peers du coût
        // des sondes hostiles. Trois tirs par liste,
        // médiane journalisée (le 1er tir crée les
        // peers, les suivants lisent le cache chaud :
        // les trois tirs sont journalisés pour que la
        // médiane reste lisible). Budget borné : 3 tirs
        // x 2 listes x 60 chaînes, dans le même bloc
        // exclu. Temps exclu, aucun verdict porté
        // (patron témoins TXT-07/08).
        {
            var chronoTemoin152 = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                var listeTemoin152 = new ListBoxCustom { Width = 260, Height = 160 };
                for (int iT152 = 0; iT152 < 60; iT152++) listeTemoin152.Items.Add("Temoin" + iT152);
                ctx.Zone.Children.Add(listeTemoin152);
                await ctx.PomperAsync();
                var conteneurTemoin152 = UiaAide.MotifClient<IItemContainerProvider>(UiaAide.PeerDe(listeTemoin152), PatternInterface.ItemContainer, "témoin décomposition librairie");
                var tirsLib152 = new List<long>();
                for (int tir152 = 0; tir152 < 3; tir152++)
                {
                    var chronoFind152 = System.Diagnostics.Stopwatch.StartNew();
                    conteneurTemoin152.FindItemByProperty(null, AutomationElementIdentifiers.NameProperty.Id, "introuvable-decomp");
                    tirsLib152.Add(chronoFind152.ElapsedMilliseconds);
                }
                ctx.Zone.Children.Remove(listeTemoin152);
                var listeNative152 = new System.Windows.Controls.ListBox { Width = 260, Height = 160 };
                for (int iT152 = 0; iT152 < 60; iT152++) listeNative152.Items.Add("Temoin" + iT152);
                ctx.Zone.Children.Add(listeNative152);
                await ctx.PomperAsync();
                var conteneurNative152 = UiaAide.MotifClient<IItemContainerProvider>(UiaAide.PeerDe(listeNative152), PatternInterface.ItemContainer, "témoin décomposition natif");
                var tirsNat152 = new List<long>();
                for (int tir152 = 0; tir152 < 3; tir152++)
                {
                    var chronoFind152 = System.Diagnostics.Stopwatch.StartNew();
                    conteneurNative152.FindItemByProperty(null, AutomationElementIdentifiers.NameProperty.Id, "introuvable-decomp");
                    tirsNat152.Add(chronoFind152.ElapsedMilliseconds);
                }
                ctx.Zone.Children.Remove(listeNative152);
                var tirsLibTrie152 = new List<long>(tirsLib152);
                tirsLibTrie152.Sort();
                var tirsNatTrie152 = new List<long>(tirsNat152);
                tirsNatTrie152.Sort();
                ctx.Journal($"PIEGE-UIA11-DECOMP temoins chaines60 tirs=3 librairieTirs=[{string.Join(",", tirsLib152)}] librairieMediane={tirsLibTrie152[1]} natifTirs=[{string.Join(",", tirsNat152)}] natifMediane={tirsNatTrie152[1]}");
            }
            catch (Exception exT152) { ctx.Journal($"PIEGE-UIA11-DECOMP temoins illisibles : {exT152.GetType().Name}"); }
            chronoTemoin152.Stop();
            ctx.ExclureTempsJournalSeul(chronoTemoin152.ElapsedMilliseconds, "piège décomposition UIA-11 témoins");
        }
        ctx.Journal("Cache churn : borne, identité, collectable, compteurs hostiles OK");
    }

    // Hostile compteur du filet cache-churn : compte les
    // appels GetHashCode/Equals/ToString en distinguant,
    // par le premier cadre librairie au-dessus de l'appel,
    // les helpers gardés préexistants (UiaHelper :
    // sondes d'hostilité, égalité gardée, résolution de
    // nom gardée ; BornesSecurite.EgalSur ;
    // TexteAfficheGarde — tous sous try/catch) des appels
    // non gardés (cache par référence, peers, cadre WPF
    // natif) : un cache en dictionnaire à comparateur par
    // défaut compterait ici. Les sondes gardées exécutent
    // le code consommateur par conception (détection
    // d'hostilité) ; le filet exige 0 hors helpers gardés.
    private sealed class ObjetHashHostileCompteur
    {
        public static int HashNonGarde;
        public static int EqualsNonGarde;
        public static int ToStringNonGarde;
        public static int HashGarde;
        public static int EqualsGarde;
        public static int ToStringGarde;

        public static void ReinitialiserCompteurs()
        {
            HashNonGarde = 0;
            EqualsNonGarde = 0;
            ToStringNonGarde = 0;
            HashGarde = 0;
            EqualsGarde = 0;
            ToStringGarde = 0;
            PilesEqualsNonGarde.Clear();
        }

        // Piège discriminant journal 142 (push 143,
        // journal-seul) : le journal 142 a compté 45 Equals
        // non gardés pendant le churn sans aucune pile —
        // mécanisme non prouvé (appelant librairie hors
        // helper gardé, ou machinerie native WPF classée
        // non gardée par le premier cadre librairie). On
        // capture la pile des 6 premiers appels Equals non
        // gardés (cadre direct + chaîne), journalisée par
        // le bloc cache-churn. Aucun verdict changé :
        // Equals lève toujours, compteurs et assertion
        // inchangés.
        public static readonly System.Collections.Generic.List<string> PilesEqualsNonGarde = new();

        private static void CapturerPileEqualsNonGarde()
        {
            if (PilesEqualsNonGarde.Count >= 6) return;
            System.Diagnostics.StackFrame[]? cadres = new System.Diagnostics.StackTrace().GetFrames();
            if (cadres == null) { PilesEqualsNonGarde.Add("(pile illisible)"); return; }
            var morceaux = new System.Collections.Generic.List<string>();
            foreach (System.Diagnostics.StackFrame cadre in cadres)
            {
                System.Reflection.MethodBase? methode = cadre.GetMethod();
                if (methode == null) continue;
                string nom = (methode.DeclaringType?.FullName ?? "?") + "." + methode.Name;
                if (nom.Contains("ObjetHashHostileCompteur")) continue;
                morceaux.Add(nom);
                if (morceaux.Count >= 14) break;
            }
            PilesEqualsNonGarde.Add(string.Join(" <- ", morceaux));
        }

        private static bool DepuisHelperGarde()
        {
            System.Diagnostics.StackFrame[]? cadres = new System.Diagnostics.StackTrace().GetFrames();
            if (cadres == null) return false;
            foreach (System.Diagnostics.StackFrame cadre in cadres)
            {
                System.Reflection.MethodBase? methode = cadre.GetMethod();
                Type? type = methode?.DeclaringType;
                if (type?.Namespace != "CustomObjectWPF.Model") continue;
                return type.Name == "UiaHelper"
                    || type.Name == "BornesSecurite"
                    || type.Name == "TexteAfficheGarde";
            }
            return false;
        }

        public override int GetHashCode()
        {
            if (DepuisHelperGarde()) HashGarde++; else HashNonGarde++;
            throw new InvalidOperationException("GetHashCode hostile compteur");
        }

        public override bool Equals(object? obj)
        {
            if (DepuisHelperGarde()) EqualsGarde++;
            else { EqualsNonGarde++; CapturerPileEqualsNonGarde(); }
            throw new InvalidOperationException("Equals hostile compteur");
        }

        public override string ToString()
        {
            if (DepuisHelperGarde()) ToStringGarde++; else ToStringNonGarde++;
            throw new InvalidOperationException("ToString hostile compteur");
        }
    }
}


// =====================================================================
public sealed class UiaStructurels : ScenarioBase
{
    public override string Id => "UIA-12";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Expander, Card, Divider, ScrollViewer, Toast, Segmented : structure UIA";
    public override string Controle => "ExpanderCustom, CardCustom, DividerCustom, ScrollViewerCustom, ToastCustom, SegmentedControlCustom, ButtonCustom, ListBoxCustom";
    public override string Description =>
        "Expander nommé par son Header (pas son Content), bouton d'en-tête nommé et focalisable par SetFocus, " +
        "Binding OneWay sur IsExpanded survivant à Expand UIA, direction Up ; Card nommée par Title ; Divider " +
        "nommé par Text avec Orientation ; ScrollViewer SetScrollPercent bornes/NaN et Scroll ; Toast fermé " +
        "hors vue Control, LiveSetting Off/Assertive respectés, X nommé ; Segmented PositionInSet, enfants " +
        "sans badge, peer périmé ElementNotAvailable après reconstruction ; badge Raw-only " +
        "(décision 19) : pastille et texte du badge hors vues Control/Content, aucun enfant orphelin, " +
        "et texte du badge annoncé en ItemStatus par le chemin client (Button, Card, ListBox + items : " +
        "texte, point localisé, null, plafond 256, ItemStatus posé prioritaire, événement de changement).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Piège PIEGE179-UIA12 (push 179, journal-seul) :
        // UIA-12 Lent nouveau au journal 178 (2 230 ms,
        // plafond 2 000 ; base 169-177 : 759-1 246 ms) ;
        // le segment début -> ligne « Badge ItemStatus »
        // passe de 986 ms (177) à 1 958 ms (178) sans
        // décomposition des phases avant cette ligne, et
        // le mécanisme du premier flip en 10 journaux est
        // inconnu. Le piège chronomètre chaque phase
        // jugée (Expander, Card, Divider, ScrollViewer,
        // Toast, Segmented, Badge/ItemStatus décomposée
        // en préparation / événement / lectures client) :
        // durée mur, pompes (nombre et durée cumulée, via
        // un wrapper qui appelle exactement la pompe du
        // contexte), CPU processus et GC par phase, délai
        // d'attente de l'événement ItemStatus mesuré entre
        // la pose BadgeText=7 et le premier événement
        // client. Aucune assertion, aucun ordre
        // fonctionnel, aucun plafond touchés ; les
        // lectures d'horloge restent dans la durée jugée.
        // Après la dernière assertion, un témoin chaud
        // journal-seul (temps exclu) répète la séquence
        // Badge sur instances jetables. Seuils
        // pré-enregistrés journalisés ci-dessous AVANT
        // les mesures.
        var chronoTotal179 = System.Diagnostics.Stopwatch.StartNew();
        var chronoPhase179 = System.Diagnostics.Stopwatch.StartNew();
        var chronoEvenement179 = new System.Diagnostics.Stopwatch();
        var phases179 = new Dictionary<string, long>();
        int pompesPhase179 = 0;
        long msPompesPhase179 = 0;
        double cpuPhase179 = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
        int gc0Phase179 = GC.CollectionCount(0), gc1Phase179 = GC.CollectionCount(1), gc2Phase179 = GC.CollectionCount(2);
        long msPosePompe1_179 = -1, msDelay179 = -1, msPompe2_179 = -1, msPremierEvenement179 = -1;
        async Task PomperPiege179Async()
        {
            var chronoPompe179 = System.Diagnostics.Stopwatch.StartNew();
            await ctx.PomperAsync();
            chronoPompe179.Stop();
            pompesPhase179++;
            msPompesPhase179 += chronoPompe179.ElapsedMilliseconds;
        }
        void FermerPhase179(string nomPhase179)
        {
            long msPhase179 = chronoPhase179.ElapsedMilliseconds;
            double cpu179 = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
            phases179[nomPhase179] = msPhase179;
            ctx.Journal($"PIEGE179-UIA12 phase={nomPhase179} ms={msPhase179} pompes={pompesPhase179} msPompes={msPompesPhase179} cpuMs={(long)(cpu179 - cpuPhase179)} gc0={GC.CollectionCount(0) - gc0Phase179} gc1={GC.CollectionCount(1) - gc1Phase179} gc2={GC.CollectionCount(2) - gc2Phase179} t={chronoTotal179.ElapsedMilliseconds}");
            pompesPhase179 = 0;
            msPompesPhase179 = 0;
            cpuPhase179 = cpu179;
            gc0Phase179 = GC.CollectionCount(0); gc1Phase179 = GC.CollectionCount(1); gc2Phase179 = GC.CollectionCount(2);
            chronoPhase179.Restart();
        }
        ctx.Journal("PIEGE179-UIA12 seuils : base=950 plafond=2000 exces=juge-950 ; attenteEvenementVariable=Badge-evenement-250 (Delay fixe) ; stall pompe/evenement UIA-client isole si attenteEvenementVariable>=50% exces ET repetitionEvenementChaude<=200 ; maillon librairie nomme si une phase>=50% exces (Badge-evenement compte en variable) ET repetitionChaude>=50% phase jugee ; cout machine si exces diffuse (aucune phase>=50% exces) ET juge>=1710 (1.8x base) ; juge<=2000 = lecture informative, base par phase posee pour le 180 ; aucun seuil touche sans Samuel");
        // --- Expander : nom Header, bouton nommé, focus, Binding OneWay.
        var expander = new ExpanderCustom { Header = "Détails", Content = new TextBlock { Text = "Contenu" } };
        ctx.Zone.Children.Add(expander);
        await PomperPiege179Async();
        AutomationPeer peerExpander = UiaAide.PeerDe(expander);
        ctx.VerifierEgal("Détails", peerExpander.GetName(),
            "Expander : nom UIA != Header (nommé par le Content ?)");
        AutomationPeer? peerBoutonEnTete = null;
        foreach (AutomationPeer enfant in peerExpander.GetChildren())
            if (enfant.GetAutomationControlType() == AutomationControlType.Button) peerBoutonEnTete = enfant;
        ctx.Verifier(peerBoutonEnTete != null, "Expander : bouton d'en-tête absent des enfants UIA");
        ctx.VerifierEgal("Détails", peerBoutonEnTete!.GetName(), "Expander : bouton d'en-tête sans nom UIA");
        peerExpander.SetFocus();
        await PomperPiege179Async();
        ctx.Verifier(peerExpander.HasKeyboardFocus(), "Expander : HasKeyboardFocus faux après SetFocus UIA");

        var source = new SourceOuverture();
        BindingOperations.SetBinding(expander, ExpanderCustom.IsExpandedProperty,
            new Binding(nameof(SourceOuverture.Ouvert)) { Source = source, Mode = BindingMode.OneWay });
        await PomperPiege179Async();
        var expansion = UiaAide.MotifClient<IExpandCollapseProvider>(peerExpander, PatternInterface.ExpandCollapse, "Expander");
        expansion.Expand();
        await PomperPiege179Async();
        ctx.Verifier(expander.IsExpanded, "Expander : IsExpanded faux après Expand UIA");
        // La source vaut déjà false : la reposer à false ne
        // lève aucun PropertyChanged, donc aucun push — le
        // scénario d'origine exigeait l'impossible (round 5,
        // UIA-12 ; la librairie pose en SetCurrentValue, le
        // Binding est intact). On bascule la source pour
        // prouver que le Binding pilote toujours.
        source.Ouvert = true;
        await PomperPiege179Async();
        source.Ouvert = false;
        await PomperPiege179Async();
        ctx.Verifier(!expander.IsExpanded,
            "Expander : le Binding OneWay ne pilote plus IsExpanded (Expand UIA l'a détruit)");
        expander.ExpandDirection = CustomObjectWPF.Model.ExpandDirection.Up;
        expansion.Expand();
        await PomperPiege179Async();
        ctx.VerifierEgal(ExpandCollapseState.Expanded, expansion.ExpandCollapseState,
            "Expander Up : état Expanded après Expand UIA");
        expansion.Collapse();
        await PomperPiege179Async();

        FermerPhase179("Expander");
        // --- Card : nom = Title, pas Content.
        var carte = new CardCustom { Title = "Options", Content = "Contenu carte" };
        ctx.Zone.Children.Add(carte);
        await PomperPiege179Async();
        ctx.VerifierEgal("Options", UiaAide.PeerDe(carte).GetName(),
            "Card : nom UIA != Title (nommée par le Content ?)");

        FermerPhase179("Card");
        // --- Divider : nom Text + Orientation.
        var separateur = new DividerCustom { Text = "OU", Orientation = Orientation.Vertical };
        ctx.Zone.Children.Add(separateur);
        await PomperPiege179Async();
        AutomationPeer peerSeparateur = UiaAide.PeerDe(separateur);
        ctx.VerifierEgal(AutomationControlType.Separator, peerSeparateur.GetAutomationControlType(),
            "Divider : type UIA != Separator");
        ctx.VerifierEgal("OU", peerSeparateur.GetName(), "Divider : nom UIA != Text");
        ctx.VerifierEgal(AutomationOrientation.Vertical, peerSeparateur.GetOrientation(),
            "Divider : Orientation UIA != Vertical");

        FermerPhase179("Divider");
        // --- ScrollViewer : Scroll + SetScrollPercent bornes/NaN.
        var panneau = new StackPanel();
        for (int i = 0; i < 20; i++) panneau.Children.Add(new TextBlock { Text = $"Ligne {i}", Height = 30 });
        var defileur = new ScrollViewerCustom { Width = 260, Height = 100, Content = panneau };
        ctx.Zone.Children.Add(defileur);
        await PomperPiege179Async();
        var defilement = UiaAide.MotifClient<IScrollProvider>(UiaAide.PeerDe(defileur), PatternInterface.Scroll, "ScrollViewer");
        ctx.Verifier(defilement.VerticallyScrollable, "ScrollViewer : VerticallyScrollable faux");
        defilement.SetScrollPercent(ScrollPatternIdentifiers.NoScroll, 50);
        await PomperPiege179Async();
        ctx.Verifier(defileur.VerticalOffset > 0, "ScrollViewer : VerticalOffset inchangé après SetScrollPercent(50)");
        var erreurNaN = UiaAide.ExigerLeveRetour<ArgumentOutOfRangeException>(
            () => defilement.SetScrollPercent(double.NaN, ScrollPatternIdentifiers.NoScroll),
            "ScrollViewer : SetScrollPercent(NaN) doit lever ArgumentOutOfRange");
        ctx.VerifierEgal("horizontalPercent", erreurNaN.ParamName,
            "ScrollViewer : ParamName de l'erreur NaN");
        UiaAide.ExigerLeve<ArgumentOutOfRangeException>(
            () => defilement.SetScrollPercent(150, ScrollPatternIdentifiers.NoScroll),
            "ScrollViewer : SetScrollPercent(150) doit lever ArgumentOutOfRange");
        // Combinaisons restantes (vérification crashs 2026-12-05) :
        // NaN sur l'axe vertical (ParamName verticalPercent) et
        // pourcentage valide sur l'axe horizontal non défilable
        // (InvalidOperation, pas ArgumentOutOfRange : la
        // validation passe, c'est le test défilable qui lève).
        var erreurNaNVertical = UiaAide.ExigerLeveRetour<ArgumentOutOfRangeException>(
            () => defilement.SetScrollPercent(ScrollPatternIdentifiers.NoScroll, double.NaN),
            "ScrollViewer : SetScrollPercent(NaN vertical) doit lever ArgumentOutOfRange");
        ctx.VerifierEgal("verticalPercent", erreurNaNVertical.ParamName,
            "ScrollViewer : ParamName de l'erreur NaN vertical");
        ctx.Verifier(!defilement.HorizontallyScrollable,
            "ScrollViewer : HorizontallyScrollable vrai alors que le panneau tient en largeur (prémisse du cas suivant)");
        UiaAide.ExigerLeve<InvalidOperationException>(
            () => defilement.SetScrollPercent(50, ScrollPatternIdentifiers.NoScroll),
            "ScrollViewer : SetScrollPercent(50) sur axe horizontal non défilable doit lever InvalidOperation");
        double avantScroll = defileur.VerticalOffset;
        defilement.Scroll(ScrollAmount.NoAmount, ScrollAmount.LargeIncrement);
        await PomperPiege179Async();
        ctx.Verifier(defileur.VerticalOffset > avantScroll, "ScrollViewer : Scroll(LargeIncrement) sans effet");
        defileur.IsEnabled = false;
        await PomperPiege179Async();
        UiaAide.ExigerLeve<ElementNotEnabledException>(
            () => defilement.SetScrollPercent(ScrollPatternIdentifiers.NoScroll, 10),
            "ScrollViewer désactivé : SetScrollPercent doit lever ElementNotEnabled");
        defileur.IsEnabled = true;

        FermerPhase179("ScrollViewer");
        // --- Toast : fermé hors vue Control, LiveSetting, X nommé.
        var toast = new ToastCustom { Title = "Info", Message = "Message" };
        ctx.Zone.Children.Add(toast);
        await PomperPiege179Async();
        AutomationPeer peerToast = UiaAide.PeerDe(toast);
        ctx.Verifier(!peerToast.IsControlElement(), "Toast fermé : encore élément de contrôle UIA");
        ctx.Verifier(peerToast.IsOffscreen(), "Toast fermé : IsOffscreen faux");
        ctx.VerifierEgal(AutomationLiveSetting.Polite, peerToast.GetLiveSetting(),
            "Toast : LiveSetting par défaut != Polite");
        AutomationProperties.SetLiveSetting(toast, AutomationLiveSetting.Off);
        ctx.VerifierEgal(AutomationLiveSetting.Off, peerToast.GetLiveSetting(),
            "Toast : LiveSetting Off posé par l'app non respecté");
        AutomationProperties.SetLiveSetting(toast, AutomationLiveSetting.Assertive);
        ctx.VerifierEgal(AutomationLiveSetting.Assertive, peerToast.GetLiveSetting(),
            "Toast : LiveSetting Assertive posé par l'app non respecté");
        toast.IsOpen = true;
        await PomperPiege179Async();
        ctx.Verifier(peerToast.IsControlElement(), "Toast ouvert : pas élément de contrôle UIA");
        AutomationPeer? peerX = null;
        foreach (AutomationPeer enfant in peerToast.GetChildren())
            if (enfant.GetPattern(PatternInterface.Invoke) is IInvokeProvider) peerX = enfant;
        ctx.Verifier(peerX != null, "Toast : bouton X absent des enfants UIA");
        ctx.Verifier(!string.IsNullOrEmpty(peerX!.GetName()) && peerX.GetName() != "✕",
            $"Toast : bouton X nommé par son glyphe [{peerX.GetName()}]");
        toast.IsOpen = false;
        await PomperPiege179Async();

        FermerPhase179("Toast");
        // --- Segmented : positions, enfants sans badge, péremption.
        var segmente = new SegmentedControlCustom { Width = 320, BadgeText = "3" };
        segmente.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        ctx.Zone.Children.Add(segmente);
        await PomperPiege179Async();
        AutomationPeer peerSegmente = UiaAide.PeerDe(segmente);
        ctx.VerifierEgal(AutomationOrientation.Horizontal, peerSegmente.GetOrientation(),
            "Segmented : Orientation UIA != Horizontal");
        var segments = peerSegmente.GetChildren();
        ctx.VerifierEgal(3, segments.Count,
            "Segmented : enfants UIA != 3 segments (badge exposé ?)");
        ctx.VerifierEgal(2, segments[1].GetPositionInSet(), "Segmented : PositionInSet du 2e segment");
        ctx.VerifierEgal(3, segments[1].GetSizeOfSet(), "Segmented : SizeOfSet");
        AutomationPeer segmentBetaPerime = segments[1];
        var itemBeta = UiaAide.MotifClient<ISelectionItemProvider>(segmentBetaPerime, PatternInterface.SelectionItem, "Segment Beta");
        UiaAide.ExigerLeve<InvalidOperationException>(() => itemBeta.RemoveFromSelection(),
            "Segmented : RemoveFromSelection doit lever InvalidOperation");
        segmente.ItemsSource = new List<string> { "Un", "Deux" };
        await PomperPiege179Async();
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => itemBeta.Select(),
            "Segmented : Select sur peer périmé doit lever ElementNotAvailable");
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => { _ = itemBeta.IsSelected; },
            "Segmented : IsSelected sur peer périmé doit lever ElementNotAvailable");
        // Peer périmé, état et géométrie (re-vérification
        // peers 2026-12-06) : IsEnabled, IsKeyboardFocusable,
        // BoundingRectangle, IsOffscreen, ClickablePoint et
        // Orientation hérités de FrameworkElementAutomationPeer
        // lisaient la Border détachée sans ElementNotAvailable.
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => segmentBetaPerime.IsEnabled(),
            "Segmented : IsEnabled sur peer périmé doit lever ElementNotAvailable");
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => segmentBetaPerime.IsKeyboardFocusable(),
            "Segmented : IsKeyboardFocusable sur peer périmé doit lever ElementNotAvailable");
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => segmentBetaPerime.GetBoundingRectangle(),
            "Segmented : BoundingRectangle sur peer périmé doit lever ElementNotAvailable");
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => segmentBetaPerime.IsOffscreen(),
            "Segmented : IsOffscreen sur peer périmé doit lever ElementNotAvailable");
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => segmentBetaPerime.GetClickablePoint(),
            "Segmented : ClickablePoint sur peer périmé doit lever ElementNotAvailable");
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => segmentBetaPerime.GetOrientation(),
            "Segmented : Orientation sur peer périmé doit lever ElementNotAvailable");
        ctx.VerifierEgal(2, peerSegmente.GetChildren().Count, "Segmented : enfants après reconstruction");
        FermerPhase179("Segmented");
        // --- Badge Raw-only (décision 19, défaut) : la pastille
        // et son texte sont hors vues Control/Content sur un
        // contrôle à marche visuelle de base (Button), pas
        // seulement chez Segmented qui exclut à la main.
        var boutonBadge = new ButtonCustom { Content = "Valider", BadgeText = "3", Width = 200 };
        ctx.Zone.Children.Add(boutonBadge);
        await PomperPiege179Async();
        AutomationPeer peerBoutonBadge = UiaAide.PeerDe(boutonBadge);
        Border? pastilleBadge = null;
        TextBlock? texteBadge = null;
        void ChercherBadge(DependencyObject noeud)
        {
            int nombre = VisualTreeHelper.GetChildrenCount(noeud);
            for (int i = 0; i < nombre; i++)
            {
                DependencyObject enfant = VisualTreeHelper.GetChild(noeud, i);
                if (enfant is Border b && b.Child is TextBlock tb && tb.Text == "3")
                { pastilleBadge = b; texteBadge = tb; }
                ChercherBadge(enfant);
            }
        }
        ChercherBadge(boutonBadge);
        ctx.Verifier(pastilleBadge != null && texteBadge != null, "Badge : pastille « 3 » introuvable");
        AutomationPeer peerPastille = UiaAide.PeerDe(pastilleBadge!);
        ctx.Verifier(!peerPastille.IsControlElement() && !peerPastille.IsContentElement(),
            "Badge : peer de la pastille en vue Control/Content (Raw-only violé)");
        AutomationPeer peerTexteBadge = UiaAide.PeerDe(texteBadge!);
        ctx.Verifier(!peerTexteBadge.IsControlElement() && !peerTexteBadge.IsContentElement(),
            "Badge : peer du texte en vue Control/Content (Raw-only violé)");
        foreach (AutomationPeer enfant in peerBoutonBadge.GetChildren())
        {
            ctx.Verifier(enfant.GetName() != "3",
                "Badge : enfant UIA orphelin « 3 » sous le bouton (Raw-only violé)");
            ctx.Verifier(!ReferenceEquals(enfant, peerPastille) && !ReferenceEquals(enfant, peerTexteBadge),
                "Badge : peer de pastille/texte dans les enfants du bouton (Raw-only violé)");
        }
        // --- Badge en ItemStatus (décision 19, Samuel
        // 2026-12-06) : le texte de la pastille est annoncé
        // avec son propriétaire, prouvé par le chemin client
        // réel (AutomationElement + GetCurrentPropertyValue),
        // pas par cast du peer. Trois familles : Button,
        // Card, ListBox (badge du contrôle + pastilles
        // d'item). La pastille elle-même reste Raw-only
        // (assertions ci-dessus) : aucun doublon d'annonce.
        AutomationProperties.SetAutomationId(boutonBadge, "UIA12-BADGE-BTN");
        var carteBadge = new CardCustom { Title = "Alertes", Content = "Contenu", BadgeText = "Nouveau", Width = 240 };
        AutomationProperties.SetAutomationId(carteBadge, "UIA12-BADGE-CARD");
        ctx.Zone.Children.Add(carteBadge);
        var listeBadge = new ListBoxCustom
        {
            Width = 260, Height = 140, BadgeText = "2",
            DisplayMemberPath = "Nom", ItemBadgeTextPath = "Badge"
        };
        AutomationProperties.SetAutomationId(listeBadge, "UIA12-BADGE-LIST");
        var conversations = new List<ConversationBadge>
        {
            new("Alice", "3"), new("Bob", null), new("Chloé", "0")
        };
        listeBadge.ItemsSource = conversations;
        ctx.Zone.Children.Add(listeBadge);
        await PomperPiege179Async();

        AutomationElement ElementClient(string automationId)
        {
            var el = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, automationId));
            ctx.Verifier(el != null, $"Badge ItemStatus : AutomationElement {automationId} introuvable");
            return el!;
        }
        static string StatutClient(AutomationElement el)
            => el.GetCurrentPropertyValue(AutomationElement.ItemStatusProperty) as string ?? string.Empty;

        var elementBoutonBadge = ElementClient("UIA12-BADGE-BTN");
        ctx.VerifierEgal("3", StatutClient(elementBoutonBadge),
            "Badge ItemStatus : Button BadgeText=\"3\" non annoncé en ItemStatus");
        // Aucun enfant orphelin dans l'arbre client : le « 3 »
        // ne doit exister que comme ItemStatus du bouton.
        ctx.Verifier(elementBoutonBadge.FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.NameProperty, "3")) == null,
            "Badge ItemStatus : descendant client nommé « 3 » (doublon d'annonce)");
        // Vues Control et Content (UIA-12, run 97c6278) :
        // marche TreeWalker réelle — aucun élément de
        // pastille ni de texte de pastille, sous le bouton
        // comme sous la Card et l'item de liste. Le maillon
        // fautif était la marche de base
        // (UIElementAutomationPeer.iterate) qui promeut le
        // peer de pastille en enfant direct du peer hôte
        // (les Grid/Border du template n'ont aucun peer).
        List<string> NomsVue(AutomationElement racine, TreeWalker marcheur)
        {
            var noms = new List<string>();
            void Descendre(AutomationElement parent, int profondeur)
            {
                if (profondeur > 12 || noms.Count > 500) return;
                AutomationElement? enfant = marcheur.GetFirstChild(parent);
                while (enfant != null)
                {
                    noms.Add(enfant.Current.Name ?? string.Empty);
                    Descendre(enfant, profondeur + 1);
                    enfant = marcheur.GetNextSibling(enfant);
                }
            }
            Descendre(racine, 0);
            return noms;
        }
        foreach ((string vue, TreeWalker marcheur) in new[]
        {
            ("Control", TreeWalker.ControlViewWalker),
            ("Content", TreeWalker.ContentViewWalker),
        })
        {
            ctx.Verifier(!NomsVue(elementBoutonBadge, marcheur).Contains("3"),
                $"Badge : texte de pastille en vue {vue} sous le bouton (Raw-only violé)");
            ctx.Verifier(!NomsVue(ElementClient("UIA12-BADGE-CARD"), marcheur).Contains("Nouveau"),
                $"Badge : texte de pastille en vue {vue} sous la Card (Raw-only violé)");
        }

        // Événement de changement : BadgeText 3 -> 7 lève le
        // PropertyChanged ItemStatus chez le client attaché.
        FermerPhase179("Badge-preparation");
        int evStatutBadge = 0;
        string? dernierStatutBadge = null;
        AutomationPropertyChangedEventHandler gestionnaireStatut = (s, e) =>
        {
            if (e.Property == AutomationElement.ItemStatusProperty)
            {
                evStatutBadge++;
                dernierStatutBadge = e.NewValue as string;
                if (msPremierEvenement179 < 0) msPremierEvenement179 = chronoEvenement179.ElapsedMilliseconds;
            }
        };
        Automation.AddAutomationPropertyChangedEventHandler(elementBoutonBadge, TreeScope.Element,
            gestionnaireStatut, AutomationElement.ItemStatusProperty);
        // Piège PIEGE-PORTES : témoin positif (le chemin
        // Badge livre localement) — mêmes lectures que les
        // phases fautives.
        PiegePortesUia.JournaliserSeuils(ctx, "UIA-12");
        var portesAbonnementBadge = PiegePortesUia.Lire(ctx, "UIA12-BADGE", "abonnement", boutonBadge, elementBoutonBadge);
        try
        {
            chronoEvenement179.Restart();
            boutonBadge.BadgeText = "7";
            var portesLeveeBadge = PiegePortesUia.Lire(ctx, "UIA12-BADGE", "apresMutation", boutonBadge, elementBoutonBadge);
            await PomperPiege179Async();
            msPosePompe1_179 = chronoEvenement179.ElapsedMilliseconds;
            await System.Threading.Tasks.Task.Delay(250);
            msDelay179 = chronoEvenement179.ElapsedMilliseconds - msPosePompe1_179;
            await PomperPiege179Async();
            msPompe2_179 = chronoEvenement179.ElapsedMilliseconds - msPosePompe1_179 - msDelay179;
            ctx.Journal($"Badge ItemStatus : événements ItemStatus après BadgeText=7 : {evStatutBadge}, dernier=[{dernierStatutBadge}]");
            ctx.Verifier(evStatutBadge >= 1, "Badge ItemStatus : aucun événement ItemStatus après changement de BadgeText");
            ctx.VerifierEgal("7", dernierStatutBadge ?? string.Empty,
                "Badge ItemStatus : NewValue de l'événement != nouveau badge");
            ctx.VerifierEgal("7", StatutClient(elementBoutonBadge),
                "Badge ItemStatus : ItemStatus ne suit pas BadgeText=7");
            var portesPompesBadge = PiegePortesUia.Lire(ctx, "UIA12-BADGE", "apresPompes", boutonBadge, elementBoutonBadge);
            // Piège PIEGE-PORTES : sondage puis 2e mutation ;
            // compteurs jugés restaurés (la ligne PIEGE179
            // ci-dessous garde ses valeurs jugées).
            var chronoPortesBadge = System.Diagnostics.Stopwatch.StartNew();
            int evBadgeJuge = evStatutBadge;
            string? dernierBadgeJuge = dernierStatutBadge;
            FrameworkElementAutomationPeer.FromElement(boutonBadge)?.InvalidatePeer();
            await PomperPiege179Async();
            await System.Threading.Tasks.Task.Delay(250);
            await PomperPiege179Async();
            int evInvalBadge = evStatutBadge - evBadgeJuge;
            int avant2Badge = evStatutBadge;
            boutonBadge.BadgeText = "8";
            var portesLevee2Badge = PiegePortesUia.Lire(ctx, "UIA12-BADGE", "apresMutation2", boutonBadge, elementBoutonBadge);
            await PomperPiege179Async();
            await System.Threading.Tasks.Task.Delay(250);
            await PomperPiege179Async();
            int ev2Badge = evStatutBadge - avant2Badge;
            PiegePortesUia.JournaliserVerdict(ctx, "UIA12-BADGE", portesAbonnementBadge.Listener, portesLeveeBadge,
                evBadgeJuge, evInvalBadge, ev2Badge, "ItemStatus");
            boutonBadge.BadgeText = "7";
            await PomperPiege179Async();
            evStatutBadge = evBadgeJuge;
            dernierStatutBadge = dernierBadgeJuge;
            chronoPortesBadge.Stop();
            ctx.ExclureTempsJournalSeul(chronoPortesBadge.ElapsedMilliseconds
                + portesAbonnementBadge.DureeMs + portesLeveeBadge.DureeMs
                + portesPompesBadge.DureeMs + portesLevee2Badge.DureeMs, "piège PIEGE-PORTES UIA12-BADGE");
        }
        finally
        {
            Automation.RemoveAutomationPropertyChangedEventHandler(elementBoutonBadge, gestionnaireStatut);
        }
        long attenteEvenementVariable179 = (msPosePompe1_179 >= 0 && msPompe2_179 >= 0) ? msPosePompe1_179 + msPompe2_179 : -1;
        ctx.Journal($"PIEGE179-UIA12 evenement : posePompe1={msPosePompe1_179} delay={msDelay179} pompe2={msPompe2_179} attenteVariable={attenteEvenementVariable179} premierEvenement={msPremierEvenement179} evenements={evStatutBadge} tours=n/a (attente fixe Pomper+Delay250+Pomper, aucune boucle)");
        FermerPhase179("Badge-evenement");

        // Mode point : marqueur neutre localisé, jamais un glyphe.
        boutonBadge.BadgeText = "";
        await PomperPiege179Async();
        ctx.VerifierEgal("notification", StatutClient(elementBoutonBadge),
            "Badge ItemStatus : point non annoncé « notification »");
        boutonBadge.Language = System.Windows.Markup.XmlLanguage.GetLanguage("de-DE");
        await PomperPiege179Async();
        ctx.VerifierEgal("Benachrichtigung", StatutClient(elementBoutonBadge),
            "Badge ItemStatus : point non localisé (de-DE attendu « Benachrichtigung »)");
        boutonBadge.Language = System.Windows.Markup.XmlLanguage.GetLanguage("fr-FR");

        // Badge masqué : aucun statut.
        boutonBadge.BadgeText = null;
        await PomperPiege179Async();
        ctx.VerifierEgal(string.Empty, StatutClient(elementBoutonBadge),
            "Badge ItemStatus : BadgeText null laisse un ItemStatus");

        // Plafond d'affichage 256, partagé avec le rendu,
        // paire de substitution jamais cassée.
        boutonBadge.BadgeText = new string('x', 300);
        await PomperPiege179Async();
        ctx.VerifierEgal(256, StatutClient(elementBoutonBadge).Length,
            "Badge ItemStatus : plafond 256 non appliqué à l'annonce");
        boutonBadge.BadgeText = new string('x', 255) + "\U0001F600";
        await PomperPiege179Async();
        ctx.VerifierEgal(255, StatutClient(elementBoutonBadge).Length,
            "Badge ItemStatus : paire de substitution cassée au plafond");

        // ItemStatus posé par l'app : prioritaire sur le badge
        // (l'app donne le sens), badge repris quand il est retiré.
        boutonBadge.BadgeText = "3";
        AutomationProperties.SetItemStatus(boutonBadge, "3 non lus");
        await PomperPiege179Async();
        ctx.VerifierEgal("3 non lus", StatutClient(elementBoutonBadge),
            "Badge ItemStatus : ItemStatus posé par l'app non prioritaire");
        AutomationProperties.SetItemStatus(boutonBadge, string.Empty);
        await PomperPiege179Async();
        ctx.VerifierEgal("3", StatutClient(elementBoutonBadge),
            "Badge ItemStatus : badge non repris après retrait de l'ItemStatus posé");

        // Card : même sémantique, famille groupe.
        // Enfants bruts du peer Card : aucune pastille
        // (discriminant avant/après : la marche de base la
        // promouvait en enfant direct, UIA-12).
        foreach (AutomationPeer enfantCarte in UiaAide.PeerDe(carteBadge).GetChildren())
            ctx.Verifier(enfantCarte.GetName() != "Nouveau",
                "Badge : peer de pastille dans les enfants bruts de la Card (Raw-only violé)");
        var elementCarteBadge = ElementClient("UIA12-BADGE-CARD");
        ctx.VerifierEgal("Nouveau", StatutClient(elementCarteBadge),
            "Badge ItemStatus : Card BadgeText non annoncé");
        carteBadge.BadgeText = null;
        await PomperPiege179Async();
        ctx.VerifierEgal(string.Empty, StatutClient(elementCarteBadge),
            "Badge ItemStatus : Card BadgeText null laisse un ItemStatus");

        // ListBox : badge du contrôle, puis pastilles d'item.
        var elementListeBadge = ElementClient("UIA12-BADGE-LIST");
        ctx.VerifierEgal("2", StatutClient(elementListeBadge),
            "Badge ItemStatus : ListBox BadgeText non annoncé");
        AutomationElement ElementItemClient(string nom)
        {
            // ListItem + nom : le TextBlock de contenu porte le
            // même nom, seul l'item porte l'ItemStatus du badge.
            var el = elementListeBadge.FindFirst(TreeScope.Descendants,
                new AndCondition(
                    new PropertyCondition(AutomationElement.NameProperty, nom),
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem)));
            ctx.Verifier(el != null, $"Badge ItemStatus : item client « {nom} » introuvable");
            return el!;
        }
        ctx.VerifierEgal("3", StatutClient(ElementItemClient("Alice")),
            "Badge ItemStatus : pastille d'item Alice non annoncée");
        // Enfants bruts du peer d'item Alice : aucune
        // pastille d'item (ItemBadgeTextPath, UIA-12).
        AutomationPeer? peerAlice = null;
        foreach (AutomationPeer enfantListe in UiaAide.PeerDe(listeBadge).GetChildren())
            if (enfantListe.GetName() == "Alice") peerAlice = enfantListe;
        ctx.Verifier(peerAlice != null, "Badge : peer d'item Alice absent des enfants de la liste");
        foreach (AutomationPeer enfantAlice in peerAlice!.GetChildren())
            ctx.Verifier(enfantAlice.GetName() != "3",
                "Badge : pastille d'item dans les enfants bruts de l'item Alice (Raw-only violé)");
        // Pastille d'item absente des vues Control/Content
        // sous l'item (UIA-12) : seul son ItemStatus parle.
        foreach ((string vue, TreeWalker marcheur) in new[]
        {
            ("Control", TreeWalker.ControlViewWalker),
            ("Content", TreeWalker.ContentViewWalker),
        })
        {
            ctx.Verifier(!NomsVue(ElementItemClient("Alice"), marcheur).Contains("3"),
                $"Badge : pastille d'item en vue {vue} sous l'item Alice (Raw-only violé)");
        }
        ctx.VerifierEgal(string.Empty, StatutClient(ElementItemClient("Bob")),
            "Badge ItemStatus : item sans pastille (null) annonce un statut");
        ctx.VerifierEgal("0", StatutClient(ElementItemClient("Chloé")),
            "Badge ItemStatus : pastille d'item « 0 » non annoncée");
        conversations[0].Badge = "5";
        await PomperPiege179Async();
        ctx.VerifierEgal("5", StatutClient(ElementItemClient("Alice")),
            "Badge ItemStatus : pastille d'item ne suit pas INPC (3 -> 5)");
        conversations[0].Badge = "";
        await PomperPiege179Async();
        ctx.VerifierEgal("notification", StatutClient(ElementItemClient("Alice")),
            "Badge ItemStatus : point d'item non annoncé « notification »");
        conversations[0].Badge = null;
        await PomperPiege179Async();
        ctx.VerifierEgal(string.Empty, StatutClient(ElementItemClient("Alice")),
            "Badge ItemStatus : pastille d'item retirée laisse un statut");

        FermerPhase179("Badge-lectures");
        string resumePhases179 = "";
        foreach (var phaseResume179 in phases179) resumePhases179 += (resumePhases179.Length > 0 ? "," : "") + $"{phaseResume179.Key}={phaseResume179.Value}";
        ctx.Journal($"PIEGE179-UIA12 juge : total={chronoTotal179.ElapsedMilliseconds} exces={chronoTotal179.ElapsedMilliseconds - 950} phases=[{resumePhases179}]");
        ctx.Journal("Expander/Card/Divider/ScrollViewer/Toast/Segmented/Badge : structure UIA OK");
        // Témoin chaud PIEGE179-UIA12 (journal-seul, temps
        // exclu) : répétition de la séquence Badge/ItemStatus
        // jugée sur instances jetables (Button : pose
        // BadgeText=7 -> attente événement -> lectures
        // client ; Card et ListBox : pose -> lectures),
        // chronométrée par sous-phase, mêmes bornes
        // d'attente que le chemin jugé (pompe + Delay 250,
        // aucune attente non bornée nouvelle), budget
        // piège < 15 s. Aucune assertion : journal
        // seulement ; toute exception est journalisée sans
        // faire échouer le scénario ; les instances sont
        // retirées de la zone dans tous les cas.
        long juge179 = chronoTotal179.ElapsedMilliseconds;
        long repetitionEvenement179 = -1, repetitionBadge179 = -1, msLecturesTemoin179 = -1, msPoseTemoin179 = -1;
        var chronoTemoin179 = System.Diagnostics.Stopwatch.StartNew();
        ButtonCustom? boutonTemoin179 = null;
        CardCustom? carteTemoin179 = null;
        ListBoxCustom? listeTemoin179 = null;
        AutomationElement? elementTemoin179 = null;
        AutomationPropertyChangedEventHandler? gestionnaireTemoin179 = null;
        int pompesTemoin179 = 0;
        long msPompesTemoin179 = 0;
        async Task PomperTemoin179Async()
        {
            var chronoPompeTemoin179 = System.Diagnostics.Stopwatch.StartNew();
            await ctx.PomperAsync();
            chronoPompeTemoin179.Stop();
            pompesTemoin179++;
            msPompesTemoin179 += chronoPompeTemoin179.ElapsedMilliseconds;
        }
        AutomationElement? ElementTemoin179(string automationId179)
        {
            try
            {
                return AutomationElement.RootElement.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty, automationId179));
            }
            catch (Exception ex179)
            {
                ctx.Journal($"PIEGE179-UIA12 temoin recherche {automationId179} illisible : {ex179.GetType().Name}");
                return null;
            }
        }
        string StatutTemoin179(AutomationElement? element179)
        {
            try { return element179?.GetCurrentPropertyValue(AutomationElement.ItemStatusProperty) as string ?? string.Empty; }
            catch (Exception ex179) { return $"<illisible:{ex179.GetType().Name}>"; }
        }
        try
        {
            // Sous-phase pose : Button BadgeText=3, ajout,
            // pompe, recherche client, lecture ItemStatus.
            var chronoSous179 = System.Diagnostics.Stopwatch.StartNew();
            boutonTemoin179 = new ButtonCustom { Content = "Valider", BadgeText = "3", Width = 200 };
            AutomationProperties.SetAutomationId(boutonTemoin179, "UIA12-BADGE-TEMOIN179");
            ctx.Zone.Children.Add(boutonTemoin179);
            await PomperTemoin179Async();
            elementTemoin179 = ElementTemoin179("UIA12-BADGE-TEMOIN179");
            string statutPose179 = StatutTemoin179(elementTemoin179);
            msPoseTemoin179 = chronoSous179.ElapsedMilliseconds;
            ctx.Journal($"PIEGE179-UIA12 temoin pose : ms={msPoseTemoin179} element={(elementTemoin179 != null ? 1 : 0)} statut=[{statutPose179}]");
            // Sous-phase événement : même séquence que le
            // chemin jugé (handler, pose 7, pompe, Delay
            // 250, pompe, lectures), premier événement
            // horodaté depuis la pose.
            int evTemoin179 = 0;
            string? dernierTemoin179 = null;
            long msPremierTemoin179 = -1;
            var chronoEvTemoin179 = new System.Diagnostics.Stopwatch();
            gestionnaireTemoin179 = (s, e) =>
            {
                if (e.Property == AutomationElement.ItemStatusProperty)
                {
                    evTemoin179++;
                    dernierTemoin179 = e.NewValue as string;
                    if (msPremierTemoin179 < 0) msPremierTemoin179 = chronoEvTemoin179.ElapsedMilliseconds;
                }
            };
            if (elementTemoin179 != null)
                Automation.AddAutomationPropertyChangedEventHandler(elementTemoin179, TreeScope.Element, gestionnaireTemoin179, AutomationElement.ItemStatusProperty);
            chronoEvTemoin179.Restart();
            boutonTemoin179.BadgeText = "7";
            await PomperTemoin179Async();
            long msPosePompe1Temoin179 = chronoEvTemoin179.ElapsedMilliseconds;
            await System.Threading.Tasks.Task.Delay(250);
            long msDelayTemoin179 = chronoEvTemoin179.ElapsedMilliseconds - msPosePompe1Temoin179;
            await PomperTemoin179Async();
            long msPompe2Temoin179 = chronoEvTemoin179.ElapsedMilliseconds - msPosePompe1Temoin179 - msDelayTemoin179;
            string statut7Temoin179 = StatutTemoin179(elementTemoin179);
            repetitionEvenement179 = msPosePompe1Temoin179 + msPompe2Temoin179;
            ctx.Journal($"PIEGE179-UIA12 temoin evenement : posePompe1={msPosePompe1Temoin179} delay={msDelayTemoin179} pompe2={msPompe2Temoin179} attenteVariable={repetitionEvenement179} premierEvenement={msPremierTemoin179} evenements={evTemoin179} dernier=[{dernierTemoin179}] statut=[{statut7Temoin179}]");
            if (chronoTemoin179.ElapsedMilliseconds > 14000)
            {
                ctx.Journal("PIEGE179-UIA12 temoin : budget 14 s atteint, lectures sautees");
            }
            else
            {
                // Sous-phase lectures : point, null, plafond
                // 256, ItemStatus prioritaire puis repris,
                // Card et ListBox jetables (pose -> lectures
                // client), comme les familles jugées.
                chronoSous179.Restart();
                boutonTemoin179.BadgeText = "";
                await PomperTemoin179Async();
                string statutPoint179 = StatutTemoin179(elementTemoin179);
                boutonTemoin179.BadgeText = null;
                await PomperTemoin179Async();
                string statutNull179 = StatutTemoin179(elementTemoin179);
                boutonTemoin179.BadgeText = new string('x', 300);
                await PomperTemoin179Async();
                int longueurPlafond179 = StatutTemoin179(elementTemoin179).Length;
                boutonTemoin179.BadgeText = "3";
                AutomationProperties.SetItemStatus(boutonTemoin179, "3 non lus");
                await PomperTemoin179Async();
                string statutPrioritaire179 = StatutTemoin179(elementTemoin179);
                AutomationProperties.SetItemStatus(boutonTemoin179, string.Empty);
                await PomperTemoin179Async();
                string statutRepris179 = StatutTemoin179(elementTemoin179);
                carteTemoin179 = new CardCustom { Title = "Alertes", Content = "Contenu", BadgeText = "Nouveau", Width = 240 };
                AutomationProperties.SetAutomationId(carteTemoin179, "UIA12-BADGE-TEMOIN179-CARD");
                ctx.Zone.Children.Add(carteTemoin179);
                listeTemoin179 = new ListBoxCustom { Width = 260, Height = 140, BadgeText = "2", DisplayMemberPath = "Nom", ItemBadgeTextPath = "Badge" };
                AutomationProperties.SetAutomationId(listeTemoin179, "UIA12-BADGE-TEMOIN179-LIST");
                listeTemoin179.ItemsSource = new List<ConversationBadge> { new("Alice", "3"), new("Bob", null), new("Chloé", "0") };
                ctx.Zone.Children.Add(listeTemoin179);
                await PomperTemoin179Async();
                string statutCarte179 = StatutTemoin179(ElementTemoin179("UIA12-BADGE-TEMOIN179-CARD"));
                AutomationElement? elementListeTemoin179 = ElementTemoin179("UIA12-BADGE-TEMOIN179-LIST");
                string statutListe179 = StatutTemoin179(elementListeTemoin179);
                string statutAlice179 = "<sans liste>";
                if (elementListeTemoin179 != null)
                {
                    AutomationElement? elementAlice179 = null;
                    try
                    {
                        elementAlice179 = elementListeTemoin179.FindFirst(TreeScope.Descendants,
                            new AndCondition(
                                new PropertyCondition(AutomationElement.NameProperty, "Alice"),
                                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem)));
                    }
                    catch (Exception ex179) { ctx.Journal($"PIEGE179-UIA12 temoin item Alice illisible : {ex179.GetType().Name}"); }
                    statutAlice179 = StatutTemoin179(elementAlice179);
                }
                msLecturesTemoin179 = chronoSous179.ElapsedMilliseconds;
                ctx.Journal($"PIEGE179-UIA12 temoin lectures : ms={msLecturesTemoin179} point=[{statutPoint179}] null=[{statutNull179}] plafond={longueurPlafond179} prioritaire=[{statutPrioritaire179}] repris=[{statutRepris179}] carte=[{statutCarte179}] liste=[{statutListe179}] alice=[{statutAlice179}]");
            }
            repetitionBadge179 = (msPoseTemoin179 >= 0 ? msPoseTemoin179 : 0) + (repetitionEvenement179 >= 0 ? repetitionEvenement179 : 0) + (msLecturesTemoin179 >= 0 ? msLecturesTemoin179 : 0);
            ctx.Journal($"PIEGE179-UIA12 temoin total : ms={chronoTemoin179.ElapsedMilliseconds} pompes={pompesTemoin179} msPompes={msPompesTemoin179} repetitionEvenement={repetitionEvenement179} repetitionBadge(hors delay)={repetitionBadge179}");
        }
        catch (Exception ex179)
        {
            ctx.Journal($"PIEGE179-UIA12 temoin EXCEPTION {ex179.GetType().Name} : {ex179.Message.Replace("\r", " ").Replace("\n", " ")} (témoin interrompu, verdict UIA-12 inchangé)");
        }
        finally
        {
            try
            {
                if (elementTemoin179 != null && gestionnaireTemoin179 != null)
                    Automation.RemoveAutomationPropertyChangedEventHandler(elementTemoin179, gestionnaireTemoin179);
            }
            catch (Exception ex179) { ctx.Journal($"PIEGE179-UIA12 temoin retrait handler illisible : {ex179.GetType().Name}"); }
            try
            {
                if (boutonTemoin179 != null) ctx.Zone.Children.Remove(boutonTemoin179);
                if (carteTemoin179 != null) ctx.Zone.Children.Remove(carteTemoin179);
                if (listeTemoin179 != null) ctx.Zone.Children.Remove(listeTemoin179);
            }
            catch (Exception ex179) { ctx.Journal($"PIEGE179-UIA12 temoin nettoyage illisible : {ex179.GetType().Name}"); }
        }
        // Lecture PIEGE179-UIA12 : application des seuils
        // pré-enregistrés aux mesures (journal-seul).
        long exces179 = juge179 - 950;
        string dominante179 = "aucune";
        long valeurDominante179 = -1;
        foreach (var phase179 in phases179)
        {
            long valeur179 = phase179.Key == "Badge-evenement" ? attenteEvenementVariable179 : phase179.Value;
            if (valeur179 > valeurDominante179) { valeurDominante179 = valeur179; dominante179 = phase179.Key; }
        }
        long partDominante179 = exces179 > 0 && valeurDominante179 >= 0 ? valeurDominante179 * 100 / exces179 : 0;
        string verdict179;
        if (juge179 <= 2000)
        {
            verdict179 = "informatif (juge non-Lent) ; base par phase posee pour le 180";
        }
        else if (attenteEvenementVariable179 >= 0 && exces179 > 0 && attenteEvenementVariable179 * 2 >= exces179 && repetitionEvenement179 >= 0 && repetitionEvenement179 <= 200)
        {
            verdict179 = "stall pompe/evenement UIA-client isole (episode, tranche au 180)";
        }
        else if (exces179 > 0 && valeurDominante179 * 2 >= exces179)
        {
            long repetitionDominante179 = dominante179 == "Badge-evenement" ? repetitionEvenement179
                : dominante179 == "Badge-lectures" ? msLecturesTemoin179
                : dominante179 == "Badge-preparation" ? msPoseTemoin179 : -1;
            long phaseJugeDominante179 = dominante179 == "Badge-evenement" ? attenteEvenementVariable179
                : phases179.TryGetValue(dominante179, out long msDom179) ? msDom179 : -1;
            if (repetitionDominante179 >= 0 && phaseJugeDominante179 > 0 && repetitionDominante179 * 2 >= phaseJugeDominante179)
                verdict179 = $"maillon librairie nomme : {dominante179} (repetition chaude {repetitionDominante179} >= 50% de la phase jugee {phaseJugeDominante179})";
            else if (repetitionDominante179 >= 0)
                verdict179 = $"phase dominante {dominante179} non repetee chaude (repetition {repetitionDominante179} < 50% de {phaseJugeDominante179}) : episode localise, tranche au 180";
            else
                verdict179 = $"maillon candidat nomme : {dominante179} (repetition chaude hors temoin Badge, a trancher au 180 avec la base par phase)";
        }
        else if (juge179 >= 1710)
        {
            verdict179 = "cout machine probable (exces diffuse, juge>=1.8x base) ; aucun seuil touche sans Samuel";
        }
        else
        {
            verdict179 = "indetermine (exces sans phase dominante ni signature machine) ; base par phase posee pour le 180";
        }
        ctx.Journal($"PIEGE179-UIA12 lecture : juge={juge179} exces={exces179} dominante={dominante179} valeur={valeurDominante179} partExces={partDominante179}% attenteEvenementVariable={attenteEvenementVariable179} premierEvenement={msPremierEvenement179} repetitionEvenement={repetitionEvenement179} repetitionBadge={repetitionBadge179} verdict={verdict179}");
        chronoTemoin179.Stop();
        ctx.ExclureTempsJournalSeul(chronoTemoin179.ElapsedMilliseconds, "témoin chaud PIEGE179-UIA12");
    }

    // Item de la ListBox du bloc Badge ItemStatus : Badge
    // suit INPC comme la pastille (null = rien, "" = point).
    private sealed class ConversationBadge : INotifyPropertyChanged
    {
        private string? _badge;
        public ConversationBadge(string nom, string? badge) { Nom = nom; _badge = badge; }
        public string Nom { get; }
        public string? Badge
        {
            get => _badge;
            set
            {
                if (_badge == value) return;
                _badge = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Badge)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    private sealed class SourceOuverture : INotifyPropertyChanged
    {
        private bool _ouvert;
        public bool Ouvert
        {
            get => _ouvert;
            set
            {
                if (_ouvert == value) return;
                _ouvert = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Ouvert)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}

/// <summary>
/// UIA-13 (audit UIA 2026-12-05, équipe D — mécanismes
/// transverses) : chaîne de nom LabeledBy, SetFocus des
/// façades composites (le SetFocus de base levait après un
/// transfert de focus réussi, ou toujours sur les façades
/// Focusable=false), Selection du ComboBox fermé (peers
/// d'items virtuels, doublons par index, Invoke ferme,
/// ScrollIntoView ouvre), enfants FilePicker/TagBox
/// (bouton Parcourir et boutons × atteignables), focus
/// virtuel des segments, RichTextBox sans double Document,
/// barres de progression non focalisables au clavier.
/// </summary>
public sealed class UiaTransversesEquipeD : ScenarioBase
{
    public override string Id => "UIA-13";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Transverses : LabeledBy, SetFocus façades, Selection ComboBox, enfants composites";
    public override string Controle => "NumericUpDownCustom, ComboBoxCustom, FilePickerCustom, TagBoxCustom, SegmentedControlCustom, RichTextBoxCustom, ProgressBarCustom, CircularProgressBarCustom";
    // Plafond A2 (lot 125, 2026-12-09 ; option A approuvée
    // par Samuel 07:35 : témoin natif + 3 400, A1 prouvé au
    // journal 124). La durée jugée exclut le temps du
    // témoin natif embarqué (mesuré, journalisé, soustrait
    // par le runner — voir ExclureTempsJournalSeul) : le
    // plafond compare le coût librairie comparable.
    // Calcul (plafond absolu réaliste, modèle 18:47) :
    // trio COM (FindFirst froid + chaud + Invoke/Delay,
    // coût cœur UIA/COM natif traversant les 5 000 peers
    // virtuels) mesuré aux journaux 116-124 : 1 443 à
    // 2 698 ms, médian 1 905, max 2 698 (journaux 122-123)
    // — le plafond absorbe le max observé, sinon il
    // flippe à comportement égal ; resteLibrairie (phases
    // hors trio) 580 ms au journal 124, ~933 ms aux
    // journaux 122-123 (durée jugée 3 628/3 633 − trio
    // 2 695/2 698) ; marge nommée 422 ms = variance du
    // reste + surcoût hors phases. Plafond =
    // max(3 400 ; 2 698 + 580 + 422) = 3 700 ms. Une
    // régression librairie réelle de +2 000 ms sur la
    // durée jugée du journal 124 (≈2 500 ms) donne
    // ≈4 500 ms > 3 700 : elle échoue encore.
    public override long SeuilLentMs => 3700;
    // Garde G1 (décision Samuel 2026-12-09 15:37 EST,
    // dossier UIA-13 §4.3 option 1) : Lent seulement si
    // jugée > 3 700 ET normalisée (jugée / facteur) >
    // 3 300. Justification par coût dominant mesuré :
    // le trio COM de traversée des 5 000 peers virtuels
    // (prix du cœur UIA/COM par nœud, part librairie
    // inférieure à 0,1 %) suit le facteur machine — le
    // plafond absolu seul flippe sur épisode machine
    // (journal 138 : jugée 4 495 à facteur 1,49,
    // normalisée 3 017, coût central de la série).
    // Rejeu des journaux 125-139 : seuls les épisodes
    // machine changent (138 et 139, normalisées 3 017
    // et 3 105) ; une régression réelle de +800 ms
    // reste Lent à facteur 1,0 comme à 1,49 (preuves :
    // CAL-01, console, rapport push 140). Plafond
    // 3 700 inchangé et affiché ; l'épisode machine est
    // nommé au journal (plafond, jugée, normalisée,
    // facteur), jamais caché. Seuil normalisé 3 300 =
    // coût central normalisé (≈ 3 000) + marge nommée
    // 300 ms, sous la détection +800.
    // Push 157 : flip G1 au journal 156 (jugée 4 253 >
    // 3 700 ET normalisée 4 238 > 3 300, facteur 1,00 ;
    // 0 flip sur les 9 journaux précédents de la garde).
    // Excès concentré dans deux segments de marches du
    // coeur UIA sur les 5 000 peers exposés :
    // filetIdentite 1 429 (lectures RuntimeId client
    // 699 + 647) et invokeDelay 1 558 (pompe1 1 292),
    // contre 878-1 045 et 994-1 105 aux journaux
    // 153-155 ; trio natif stable (316, le témoin
    // n'expose aucun peer, travail non comparable) ;
    // part librairie des lectures < 0,1 % (analyse du
    // journal 146 : lectures O(1), aucun surcoût
    // librairie dominant prouvé). Branche conditionnelle
    // approuvée par Samuel le 2026-12-09 21:33 EST
    // (flip G1 pendant la nuit du 9 au 10 : seuil
    // normalisé 3 300 -> 4 300, plafond jugée 3 700
    // inchangé) : appliquée ici. Marge honnête : la
    // normalisée du flip (4 238) ne laisse que 62 ms
    // sous le nouveau seuil ; un second flip
    // (normalisée > 4 300) ne relèvera aucun seuil sans
    // Samuel — les segments filetIdentite/invokeDelay
    // devront alors être optimisés ou re-mesurés. La
    // détection d'une régression librairie réelle reste
    // portée par les compteurs PIEGE-UIA13 journalisés
    // à chaque run (trioLibrairie, resteLibrairie,
    // écarts au témoin natif) et par le plafond 3 700
    // dès que la normalisée dépasse 4 300.
    public override long? SeuilNormaliseG1Ms => 4300;
    // Lot 263 : attente bornée sur compteur (15 s) +
    // bras D/N/S du piège contexte sur expiration ne
    // tiennent pas dans le Timeout défaut de 30 s — un
    // vrai échec deviendrait Gel au lieu d'Anomalie
    // (déjà vrai avant avec le fantôme F de 20 s).
    // 90 s = base + attente + piège, marge nommée ;
    // plafond et garde G1 inchangés.
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    public override string Description =>
        "LabeledBy prime sur le nom par défaut (NumericUpDown) ; SetFocus UIA aboutit sans lever " +
        "sur NumericUpDown, TagBox, FilePicker, RichTextBox et un segment (HasKeyboardFocus vrai) ; " +
        "ComboBox fermé : Selection par le chemin client, peers d'items par index (doublons " +
        "distingués), Select/Invoke/ScrollIntoView ; FilePicker expose son bouton Parcourir " +
        "(Invoke présent, non invoqué : dialogue modal), TagBox son champ et ses boutons × nommés ; " +
        "RichTextBox n'expose pas un second Document enfant ; ProgressBar/Circular non focalisables.";

    // Item noms (UIA-13) : deux propriétés d'affichage.
    private sealed class ItemNomsCombo
    {
        public ItemNomsCombo(string nom, string code) { Nom = nom; Code = code; }
        public string Nom { get; }
        public string Code { get; }
    }

    // Hostile compteur du filet cache ComboBox (réserve
    // 2026-12-09) : même discrimination par premier
    // cadre librairie que le filet cache-churn UIA-11
    // (helpers gardés UiaHelper/BornesSecurite/
    // TexteAfficheGarde contre appels non gardés) —
    // copie locale, la classe UIA-11 est privée à son
    // scénario.
    private sealed class ObjetHashHostileCompteur
    {
        public static int HashNonGarde;
        public static int EqualsNonGarde;
        public static int ToStringNonGarde;
        public static int HashGarde;
        public static int EqualsGarde;
        public static int ToStringGarde;

        public static void ReinitialiserCompteurs()
        {
            HashNonGarde = 0;
            EqualsNonGarde = 0;
            ToStringNonGarde = 0;
            HashGarde = 0;
            EqualsGarde = 0;
            ToStringGarde = 0;
        }

        private static bool DepuisHelperGarde()
        {
            System.Diagnostics.StackFrame[]? cadres = new System.Diagnostics.StackTrace().GetFrames();
            if (cadres == null) return false;
            foreach (System.Diagnostics.StackFrame cadre in cadres)
            {
                System.Reflection.MethodBase? methode = cadre.GetMethod();
                Type? type = methode?.DeclaringType;
                if (type?.Namespace != "CustomObjectWPF.Model") continue;
                return type.Name == "UiaHelper"
                    || type.Name == "BornesSecurite"
                    || type.Name == "TexteAfficheGarde";
            }
            return false;
        }

        public override int GetHashCode()
        {
            if (DepuisHelperGarde()) HashGarde++; else HashNonGarde++;
            throw new InvalidOperationException("GetHashCode hostile compteur");
        }

        public override bool Equals(object? obj)
        {
            if (DepuisHelperGarde()) EqualsGarde++; else EqualsNonGarde++;
            throw new InvalidOperationException("Equals hostile compteur");
        }

        public override string ToString()
        {
            if (DepuisHelperGarde()) ToStringGarde++; else ToStringNonGarde++;
            throw new InvalidOperationException("ToString hostile compteur");
        }
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Piège PIEGE-UIA13 (2026-12-09, journal-seul) :
        // durées par phase après la ligne « ComboBox
        // 5000 : énumération » — le Lent persistant
        // (2 662 ms au journal 111, plafond 2 000) se
        // joue après cette ligne (~2,34 s) et le code
        // seul ne départage pas FindFirst client
        // (traverse les 5 000 peers virtuels), diffs
        // UpdateSubtree des mutations, pompes/layout
        // des composites et Delay fixe. Chronomètres
        // + Journal seulement : aucune assertion,
        // aucun seuil, aucune mesure de segment
        // touchés ; le second FindFirst et la marche
        // peers sont des lectures sans état.
        var chronoPiege = System.Diagnostics.Stopwatch.StartNew();
        var phasesPiege = new List<string>();
        // Valeurs numériques des mêmes phases (A1 témoin
        // natif ci-dessous : sommes trio/reste pour A2,
        // journal-seul, aucun seuil touché).
        var valeursPiege = new Dictionary<string, long>();
        void MarquerPiege(string nom)
        {
            valeursPiege[nom] = chronoPiege.ElapsedMilliseconds;
            phasesPiege.Add($"{nom}={chronoPiege.ElapsedMilliseconds}");
            chronoPiege.Restart();
        }

        // --- LabeledBy + SetFocus NumericUpDown.
        var etiquette = new TextBlock { Text = "Quantité" };
        var numerique = new NumericUpDownCustom { Value = 7 };
        AutomationProperties.SetLabeledBy(numerique, etiquette);
        ctx.Zone.Children.Add(etiquette);
        ctx.Zone.Children.Add(numerique);
        await ctx.PomperAsync();
        AutomationPeer peerNumerique = UiaAide.PeerDe(numerique);
        ctx.VerifierEgal("Quantité", peerNumerique.GetName(),
            "NumericUpDown : LabeledBy ignoré (le nom par défaut porte la valeur)");
        peerNumerique.SetFocus();
        await ctx.PomperAsync();
        ctx.Verifier(peerNumerique.HasKeyboardFocus(),
            "NumericUpDown : HasKeyboardFocus faux après SetFocus UIA");
        ctx.Verifier(numerique.IsKeyboardFocusWithin,
            "NumericUpDown : le focus clavier n'est pas dans le champ après SetFocus UIA");

        // --- ComboBox : Selection fermée, doublons par index.
        var combo = new ComboBoxCustom();
        combo.ItemsSource = new List<string> { "Rouge", "Vert", "Vert" };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        AutomationPeer peerCombo = UiaAide.PeerDe(combo);
        var selectionCombo = UiaAide.MotifClient<ISelectionProvider>(
            peerCombo, PatternInterface.Selection, "ComboBox");
        ctx.Verifier(!selectionCombo.CanSelectMultiple, "ComboBox : CanSelectMultiple vrai");
        ctx.Verifier(!selectionCombo.IsSelectionRequired,
            "ComboBox : IsSelectionRequired vrai (la base rend faux)");
        var itemsCombo = new List<AutomationPeer>();
        foreach (AutomationPeer enfant in peerCombo.GetChildren())
            if (enfant.GetPattern(PatternInterface.SelectionItem) != null) itemsCombo.Add(enfant);
        ctx.VerifierEgal(3, itemsCombo.Count,
            "ComboBox fermé : peers d'items absents (un lecteur d'écran ne voit aucun choix)");
        ctx.VerifierEgal("Rouge", itemsCombo[0].GetName(), "ComboBox : nom du 1er item");
        ctx.VerifierEgal(3, itemsCombo[2].GetPositionInSet(), "ComboBox : PositionInSet du 3e item");
        var itemTrois = UiaAide.MotifClient<ISelectionItemProvider>(
            itemsCombo[2], PatternInterface.SelectionItem, "ComboBox item 3");
        itemTrois.Select();
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, combo.SelectedIndex,
            "ComboBox : Select du 2e « Vert » n'a pas choisi l'index 2 (doublon confondu)");
        ctx.VerifierEgal(1, selectionCombo.GetSelection().Length, "ComboBox : GetSelection après Select");
        ctx.Verifier(itemsCombo[2].GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider si && si.IsSelected,
            "ComboBox : IsSelected faux sur le peer du 3e item après Select");
        ctx.Verifier(!combo.IsDropDownOpen, "ComboBox : Select a ouvert la liste");
        // ScrollIntoView ouvre ; Invoke ferme.
        var defilementItem = UiaAide.MotifClient<IScrollItemProvider>(
            itemsCombo[1], PatternInterface.ScrollItem, "ComboBox item 2");
        defilementItem.ScrollIntoView();
        await ctx.PomperAsync();
        ctx.Verifier(combo.IsDropDownOpen, "ComboBox : ScrollIntoView n'a pas ouvert la liste");
        var invocationItem = UiaAide.MotifClient<IInvokeProvider>(
            itemsCombo[0], PatternInterface.Invoke, "ComboBox item 1");
        invocationItem.Invoke();
        await ctx.PomperAsync();
        ctx.VerifierEgal(0, combo.SelectedIndex, "ComboBox : Invoke du 1er item n'a pas sélectionné");
        ctx.Verifier(!combo.IsDropDownOpen, "ComboBox : Invoke n'a pas fermé la liste");
        // Gros ComboBox fermé (résiduels 2026-12-06) :
        // énumération des peers virtuels + positions en
        // O(1) (tableau de positions caché, plus de copie
        // ni d'IndexOf par item lu). Exactitude prouvée
        // aux bornes et après mutation (invalidation du
        // cache de positions) ; durée journalisée.
        var comboGros = new ComboBoxCustom();
        var itemsGros = new System.Collections.ObjectModel.ObservableCollection<string>();
        for (int i = 0; i < 5000; i++) itemsGros.Add($"item-{i}");
        comboGros.ItemsSource = itemsGros;
        ctx.Zone.Children.Add(comboGros);
        await ctx.PomperAsync();
        AutomationPeer peerGros = UiaAide.PeerDe(comboGros);
        long dureeEnumeration = await ctx.ChronometrerAsync("ComboBox 5000 fermé : énumération + positions", async () =>
        {
            var enfantsGros = peerGros.GetChildren()
                .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
            ctx.VerifierEgal(5000, enfantsGros.Count, "ComboBox 5000 fermé : peers virtuels énumérés");
            ctx.VerifierEgal(1, enfantsGros[0].GetPositionInSet(), "ComboBox 5000 : PositionInSet du 1er");
            ctx.VerifierEgal(5000, enfantsGros[4999].GetPositionInSet(), "ComboBox 5000 : PositionInSet du dernier");
            ctx.VerifierEgal(5000, enfantsGros[4999].GetSizeOfSet(), "ComboBox 5000 : SizeOfSet");
            ctx.VerifierEgal("item-4999", enfantsGros[4999].GetName(), "ComboBox 5000 : nom du dernier item");
            await ctx.PomperAsync();
        });
        ctx.Journal($"ComboBox 5000 fermé : énumération + positions {dureeEnumeration} ms");
        MarquerPiege("jusqua5000");
        ctx.Verifier(dureeEnumeration < 10000,
            $"ComboBox 5000 fermé : énumération {dureeEnumeration} ms, attendu < 10000 (quadratique suspect)");
        itemsGros.RemoveAt(0);
        await ctx.PomperAsync();
        var enfantsApresRetrait = peerGros.GetChildren()
            .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
        ctx.VerifierEgal(4999, enfantsApresRetrait.Count, "ComboBox 5000 après retrait : peers énumérés");
        ctx.VerifierEgal("item-1", enfantsApresRetrait[0].GetName(), "ComboBox 5000 après retrait : 1er item décalé");
        ctx.VerifierEgal(1, enfantsApresRetrait[0].GetPositionInSet(), "ComboBox 5000 après retrait : PositionInSet recalculée (cache de positions périmé ?)");
        ctx.VerifierEgal(4999, enfantsApresRetrait[4998].GetSizeOfSet(), "ComboBox 5000 après retrait : SizeOfSet recalculée");
        MarquerPiege("retrait");
        // Ajout après retrait (UIA-13, run 97c6278) : le
        // cache d'enfants du peer n'était jamais invalidé
        // sur changement de collection liste fermée — le
        // compte restait périmé dans les deux sens.
        itemsGros.Add("item-5000");
        await ctx.PomperAsync();
        var enfantsApresAjout = peerGros.GetChildren()
            .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
        ctx.VerifierEgal(5000, enfantsApresAjout.Count, "ComboBox 5000 après ré-ajout : peers énumérés");
        ctx.VerifierEgal("item-5000", enfantsApresAjout[4999].GetName(), "ComboBox 5000 après ré-ajout : nom du dernier");
        ctx.VerifierEgal(5000, enfantsApresAjout[4999].GetPositionInSet(), "ComboBox 5000 après ré-ajout : PositionInSet du dernier");
        MarquerPiege("reajout");
        // Noms après DisplayMemberPath / ItemStringFormat :
        // les peers d'items sont recréés (le client relit
        // les noms par l'événement de structure), pas
        // seulement relus en direct sur les anciens peers.
        var comboNoms = new ComboBoxCustom { DisplayMemberPath = "Nom" };
        comboNoms.ItemsSource = new List<ItemNomsCombo> { new("Alice", "A1"), new("Bob", "B2") };
        ctx.Zone.Children.Add(comboNoms);
        await ctx.PomperAsync();
        AutomationPeer peerNoms = UiaAide.PeerDe(comboNoms);
        var enfantsNoms = peerNoms.GetChildren()
            .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
        ctx.VerifierEgal("Alice", enfantsNoms[0].GetName(), "ComboBox noms : DisplayMemberPath=Nom");
        comboNoms.DisplayMemberPath = "Code";
        await ctx.PomperAsync();
        var enfantsCodes = peerNoms.GetChildren()
            .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
        ctx.VerifierEgal("A1", enfantsCodes[0].GetName(), "ComboBox noms : DisplayMemberPath=Code non relu");
        ctx.Verifier(!ReferenceEquals(enfantsNoms[0], enfantsCodes[0]),
            "ComboBox noms : peer d'item non recréé après DisplayMemberPath (client non notifié)");
        // Retour à Nom : noms relus dans l'autre sens.
        comboNoms.DisplayMemberPath = "Nom";
        await ctx.PomperAsync();
        var enfantsNoms2 = peerNoms.GetChildren()
            .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
        ctx.VerifierEgal("Alice", enfantsNoms2[0].GetName(), "ComboBox noms : retour à DisplayMemberPath=Nom non relu");
        MarquerPiege("noms");

        // --- Filet identité de peers (push 140, item A) :
        // l'identité d'un peer d'item doit survivre à un
        // retrait qui décale son index — un lecteur
        // d'écran tient le fournisseur, pas le slot
        // d'index (stockage natif par item). Le cache par
        // index créait un nouveau peer à chaque index
        // décalé (4 999 créations après RemoveAt(0) sur
        // 5 000) : ce filet ÉCHOUE sur ce code et passe
        // avec le cache par (item, occurrence). Combo
        // dédié de 5 items distincts ; aucun verdict du
        // gros combo ni du bloc noms n'est touché
        // (DisplayMemberPath recrée toujours ses peers :
        // assertion !ReferenceEquals ci-dessus inchangée).
        var comboIdentite = new ComboBoxCustom();
        AutomationProperties.SetAutomationId(comboIdentite, "UIA13-IDENTITE");
        var itemsIdentite = new System.Collections.ObjectModel.ObservableCollection<string>();
        for (int i = 0; i < 5; i++) itemsIdentite.Add($"identite-{i}");
        comboIdentite.ItemsSource = itemsIdentite;
        ctx.Zone.Children.Add(comboIdentite);
        await ctx.PomperAsync();
        AutomationPeer peerIdentite = UiaAide.PeerDe(comboIdentite);
        List<AutomationPeer> PeersIdentite() => peerIdentite.GetChildren()
            .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
        // RuntimeId par le chemin client (AutomationElement) :
        // combo trouvé par AutomationId, item par nom +
        // ListItem dans son sous-arbre. Élément introuvable
        // = chemin client indisponible, journalisé, repli
        // sur le RuntimeId du fournisseur connecté (jamais
        // un OK silencieux).
        int[]? RuntimeClientIdentite(string nom)
        {
            AutomationElement? elementCombo = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA13-IDENTITE"));
            if (elementCombo == null) return null;
            AutomationElement? elementItem = elementCombo.FindFirst(
                TreeScope.Descendants,
                new AndCondition(
                    new PropertyCondition(AutomationElement.NameProperty, nom),
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem)));
            return elementItem?.GetRuntimeId();
        }
        // RuntimeId par le fournisseur connecté (push 141) :
        // AutomationPeer n'implémente pas
        // IRawElementProviderSimple (DispatcherObject seul,
        // sources WPF) — le cast direct du push 140 levait
        // InvalidCastException avant RemoveAt(0). Le chemin
        // client réel : ISelectionProvider.GetSelection()
        // sur le peer du combo rend le fournisseur connecté
        // de l'item sélectionné (FournisseurItemUIA ->
        // UiaHelper.FournisseurConnecte -> ProviderFromPeer,
        // ComboBoxCustom.cs), l'item suivi des deux côtés du
        // retrait. Stabilité prouvée par sources : le
        // RuntimeId du fournisseur délègue au peer
        // (ElementProxy.GetPropertyValue -> GetRuntimeId du
        // peer = {7, pid, peer.GetHashCode()}), donc même
        // peer = même RuntimeId et peer recréé = RuntimeId
        // différent — le filet (b) discrimine toujours.
        // Fournisseur absent ou multiple = null (illisible,
        // jamais un OK silencieux).
        int[]? RuntimeFournisseurIdentite()
        {
            var selection = UiaAide.MotifClient<ISelectionProvider>(
                peerIdentite, PatternInterface.Selection, "Filet identité sélection");
            IRawElementProviderSimple[] choisis = selection.GetSelection();
            if (choisis.Length != 1)
            {
                ctx.Journal($"FILET-IDENTITE (b) GetSelection rend {choisis.Length} fournisseur(s), 1 attendu : RuntimeId fournisseur illisible");
                return null;
            }
            string nomChoisi = choisis[0].GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id) as string ?? string.Empty;
            if (nomChoisi != "identite-2")
            {
                ctx.Journal($"FILET-IDENTITE (b) GetSelection désigne « {nomChoisi} », pas l'item suivi identite-2 : RuntimeId fournisseur illisible");
                return null;
            }
            return choisis[0].GetPropertyValue(AutomationElementIdentifiers.RuntimeIdProperty.Id) as int[];
        }
        // Piège PIEGE-UIA13-FILETIDENTITE (Lent 146,
        // journal-seul) : sous-chronos du filet identité —
        // traversées client FindFirst (×2) contre lectures
        // fournisseur et pompes. Aucune opération changée.
        var chronoFiletIdentite = System.Diagnostics.Stopwatch.StartNew();
        var peersAvant = PeersIdentite();
        long msPeersAvant = chronoFiletIdentite.ElapsedMilliseconds;
        chronoFiletIdentite.Restart();
        ctx.VerifierEgal(5, peersAvant.Count, "Filet identité : peers d'items avant retrait");
        AutomationPeer peerAvant = peersAvant[2];
        ctx.VerifierEgal("identite-2", peerAvant.GetName(), "Filet identité : item suivi (index 2 avant retrait)");
        string itemSuivi = itemsIdentite[2];
        var selectionAvant = UiaAide.MotifClient<ISelectionItemProvider>(
            peerAvant, PatternInterface.SelectionItem, "Filet identité item suivi");
        selectionAvant.Select();
        await ctx.PomperAsync();
        long msSelectPompe = chronoFiletIdentite.ElapsedMilliseconds;
        chronoFiletIdentite.Restart();
        ctx.VerifierEgal(2, comboIdentite.SelectedIndex, "Filet identité : Select de l'item suivi avant retrait");
        int[]? runtimeClientAvant = RuntimeClientIdentite("identite-2");
        long msRuntimeClientAvant = chronoFiletIdentite.ElapsedMilliseconds;
        chronoFiletIdentite.Restart();
        int[]? runtimeFournisseurAvant = RuntimeFournisseurIdentite();
        long msRuntimeFournisseurAvant = chronoFiletIdentite.ElapsedMilliseconds;
        chronoFiletIdentite.Restart();
        itemsIdentite.RemoveAt(0);
        await ctx.PomperAsync();
        long msRetraitPompe = chronoFiletIdentite.ElapsedMilliseconds;
        chronoFiletIdentite.Restart();
        var peersApres = PeersIdentite();
        long msPeersApres = chronoFiletIdentite.ElapsedMilliseconds;
        chronoFiletIdentite.Restart();
        ctx.VerifierEgal(4, peersApres.Count, "Filet identité : peers d'items après RemoveAt(0)");
        AutomationPeer peerApres = peersApres[1];
        ctx.VerifierEgal("identite-2", peerApres.GetName(), "Filet identité : item suivi décalé à l'index 1");
        ctx.VerifierEgal(2, peerApres.GetPositionInSet(), "Filet identité : PositionInSet de l'item décalé");
        // (a) Même objet peer avant/après décalage.
        bool identitePeer = ReferenceEquals(peerAvant, peerApres);
        // (b) RuntimeId stable : client si disponible,
        // fournisseur connecté en corroboration (repli si
        // client absent).
        int[]? runtimeClientApres = RuntimeClientIdentite("identite-2");
        long msRuntimeClientApres = chronoFiletIdentite.ElapsedMilliseconds;
        chronoFiletIdentite.Restart();
        int[]? runtimeFournisseurApres = RuntimeFournisseurIdentite();
        long msRuntimeFournisseurApres = chronoFiletIdentite.ElapsedMilliseconds;
        ctx.Journal($"PIEGE-UIA13-FILETIDENTITE peersAvant={msPeersAvant} selectPompe={msSelectPompe} runtimeClientAvant={msRuntimeClientAvant} runtimeFournisseurAvant={msRuntimeFournisseurAvant} retraitPompe={msRetraitPompe} peersApres={msPeersApres} runtimeClientApres={msRuntimeClientApres} runtimeFournisseurApres={msRuntimeFournisseurApres}");
        bool clientDisponible = runtimeClientAvant != null && runtimeClientApres != null;
        bool runtimeClientStable = clientDisponible && runtimeClientAvant!.SequenceEqual(runtimeClientApres!);
        bool runtimeFournisseurLisible = runtimeFournisseurAvant != null && runtimeFournisseurApres != null;
        bool runtimeFournisseurStable = runtimeFournisseurLisible && runtimeFournisseurAvant!.SequenceEqual(runtimeFournisseurApres!);
        bool runtimeStable = clientDisponible ? runtimeClientStable && runtimeFournisseurStable : runtimeFournisseurStable;
        // (c) Sélection préservée sur l'item suivi.
        var selectionApres = UiaAide.MotifClient<ISelectionItemProvider>(
            peerApres, PatternInterface.SelectionItem, "Filet identité item décalé");
        bool selectionPreservee = comboIdentite.SelectedIndex == 1
            && ReferenceEquals(comboIdentite.SelectedItem, itemSuivi)
            && selectionApres.IsSelected;
        // Résultats nommés AVANT les assertions : un échec
        // (a) ne doit pas cacher l'état de (b) et (c).
        ctx.Journal($"FILET-IDENTITE (a) ReferenceEquals(peerAvant, peerApres)={identitePeer} (item identite-2, index 2 -> 1 après RemoveAt(0))");
        ctx.Journal(clientDisponible
            ? $"FILET-IDENTITE (b) RuntimeId client stable={runtimeClientStable} (avant=[{string.Join(",", runtimeClientAvant!)}] après=[{string.Join(",", runtimeClientApres!)}]), RuntimeId fournisseur stable={runtimeFournisseurStable}"
            : $"FILET-IDENTITE (b) chemin client indisponible (élément AutomationElement introuvable) : repli RuntimeId fournisseur stable={runtimeFournisseurStable} lisible={runtimeFournisseurLisible}");
        ctx.Journal($"FILET-IDENTITE (c) sélection préservée={selectionPreservee} (SelectedIndex={comboIdentite.SelectedIndex}, SelectedItem={(comboIdentite.SelectedItem as string) ?? "null"}, IsSelected={selectionApres.IsSelected})");
        ctx.Verifier(identitePeer,
            "Filet identité (a) : peer recréé après RemoveAt(0) — l'identité suit l'index, pas l'item (cache par index)");
        ctx.Verifier(runtimeFournisseurLisible,
            "Filet identité (b) : RuntimeId du fournisseur illisible avant ou après retrait");
        ctx.Verifier(runtimeStable,
            "Filet identité (b) : RuntimeId changé après RemoveAt(0) — le client UIA perd l'élément tenu");
        ctx.Verifier(selectionPreservee,
            "Filet identité (c) : sélection perdue ou déplacée après retrait d'un voisin");
        MarquerPiege("filetIdentite");

        // --- Filet cache ComboBox sous churn (réserve
        // ComboBox 2026-12-09, mission B) : l'élagage
        // des peers d'items retirés doit venir du
        // changement de collection (tick Background),
        // sans demande UIA après le retrait — seul
        // PomperAsync sépare le retrait de la lecture
        // du compteur par réflexion. Ancien code :
        // élagage seulement au premier PeerItemUIA
        // après bump de version, clé forte — compteur
        // figé à 51 après retrait et témoin retenu :
        // le filet échoue sur l'ancien code par
        // construction. Matérialisation des lots par
        // PeerItemUIA (réflexion) : aucun enfant
        // matérialisé, donc aucune reconstruction
        // d'enfants ne peut masquer l'absence
        // d'élagage proactif ; un lot GetChildren
        // couvre le chemin réaliste (enfants cachés
        // lâchés par l'élagage proactif). Identité par
        // occurrence : doublon même référence x2 +
        // égal distinct, sélection du 2e doublon par
        // occurrence (VAL-65), identité et RuntimeId
        // stables à travers le churn. Filet Dispatcher :
        // celui du runner (0 exigé, ScenarioRunner).
        ObjetHashHostileCompteur.ReinitialiserCompteurs();
        ctx.Journal("FILET-CACHE-COMBO seuils pré-enregistrés : permanents=11 slots (8 + doublonRef x2 + égalDistinct) lots=3x40 hostiles + 1x20 GetChildren borneAprèsRetraitSansUia<=11 identitéOccurrence=ReferenceEquals+RuntimeId collectable=WeakReferenceMorte hashEqualsNonGardés=0");
        var comboCache = new ComboBoxCustom();
        AutomationProperties.SetAutomationId(comboCache, "UIA13-CACHE-COMBO");
        var sourceCacheCombo = new System.Collections.ObjectModel.ObservableCollection<object>();
        for (int pCombo = 0; pCombo < 8; pCombo++) sourceCacheCombo.Add("combo-perma-" + pCombo);
        string doublonRefCombo = string.Concat("doublon", "-ref");
        string doublonEgalCombo = string.Concat("doublon", "-ref");
        sourceCacheCombo.Add(doublonRefCombo);
        sourceCacheCombo.Add(doublonRefCombo);
        sourceCacheCombo.Add(doublonEgalCombo);
        comboCache.ItemsSource = sourceCacheCombo;
        ctx.Zone.Children.Add(comboCache);
        await ctx.PomperAsync();
        AutomationPeer peerCacheCombo = UiaAide.PeerDe(comboCache);
        var methodePeerCombo = peerCacheCombo.GetType().GetMethod("PeerItemUIA",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        ctx.Verifier(methodePeerCombo != null, "Cache ComboBox : PeerItemUIA introuvable");
        AutomationPeer PeerComboDe(int indexCombo) => (AutomationPeer)methodePeerCombo!.Invoke(peerCacheCombo, new object[] { indexCombo })!;
        var champPeersCombo = peerCacheCombo.GetType().GetField("_peersParItem",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var champNulsCombo = peerCacheCombo.GetType().GetField("_peersItemsNuls",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var champHorsCombo = peerCacheCombo.GetType().GetField("_peersHorsPlage",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        ctx.Verifier(champPeersCombo != null && champNulsCombo != null && champHorsCombo != null,
            "Cache ComboBox : champs du cache de peers introuvables");
        // Slots de peers vivants, par réflexion seule
        // (aucune demande UIA) : dictionnaire ancien ou
        // épheméron nouveau, même lecture — entrées
        // énumérées, slots non nuls des tableaux
        // d'occurrences, plus nuls et hors-plage.
        int CompterSlotsCombo()
        {
            int totalSlots = 0;
            object tableCombo = champPeersCombo!.GetValue(peerCacheCombo)!;
            foreach (object entreeCombo in (System.Collections.IEnumerable)tableCombo)
            {
                object? valeurCombo = entreeCombo.GetType().GetProperty("Value")!.GetValue(entreeCombo);
                if (valeurCombo is System.Collections.IEnumerable slotsCombo)
                    foreach (object? slotCombo in slotsCombo)
                        if (slotCombo != null) totalSlots++;
            }
            totalSlots += ((System.Collections.ICollection)champNulsCombo!.GetValue(peerCacheCombo)!).Count;
            totalSlots += ((System.Collections.ICollection)champHorsCombo!.GetValue(peerCacheCombo)!).Count;
            return totalSlots;
        }
        for (int iPerma = 0; iPerma < 11; iPerma++) PeerComboDe(iPerma);
        ctx.VerifierEgal(11, CompterSlotsCombo(), "Cache ComboBox : slots permanents matérialisés");
        AutomationPeer peerOcc0 = PeerComboDe(8);
        AutomationPeer peerOcc1 = PeerComboDe(9);
        AutomationPeer peerEgal = PeerComboDe(10);
        ctx.Verifier(!ReferenceEquals(peerOcc0, peerOcc1),
            "Cache ComboBox : occurrences 0 et 1 du même item confondues (un seul peer)");
        ctx.Verifier(!ReferenceEquals(peerOcc0, peerEgal) && !ReferenceEquals(peerOcc1, peerEgal),
            "Cache ComboBox : doublon égal distinct confondu avec les occurrences de référence");
        var selectionOcc1 = UiaAide.MotifClient<ISelectionItemProvider>(
            peerOcc1, PatternInterface.SelectionItem, "Cache ComboBox occurrence 1");
        selectionOcc1.Select();
        await ctx.PomperAsync();
        ctx.VerifierEgal(9, comboCache.SelectedIndex,
            "Cache ComboBox : Select de l'occurrence 1 ne sélectionne pas le 2e doublon (VAL-65)");
        var selectionEgal = UiaAide.MotifClient<ISelectionItemProvider>(
            peerEgal, PatternInterface.SelectionItem, "Cache ComboBox égal distinct");
        selectionEgal.Select();
        await ctx.PomperAsync();
        ctx.VerifierEgal(10, comboCache.SelectedIndex,
            "Cache ComboBox : Select de l'égal distinct ne sélectionne pas son index");
        ctx.Verifier(ReferenceEquals(comboCache.SelectedItem, doublonEgalCombo),
            "Cache ComboBox : SelectedItem n'est pas l'instance égale distincte sélectionnée");
        // RuntimeId par le fournisseur connecté (même
        // chemin que le filet identité du push 141) : un
        // AutomationPeer n'implémente pas
        // IRawElementProviderSimple — le cast direct
        // levait InvalidCastException (run local Samuel
        // 143, 2026-12-09). Lecture quand l'occurrence 1
        // est la sélection : GetSelection rend son
        // fournisseur connecté.
        int[] RuntimeOcc1Selectionne()
        {
            var selectionCombo = UiaAide.MotifClient<ISelectionProvider>(
                peerCacheCombo, PatternInterface.Selection, "Cache ComboBox sélection");
            IRawElementProviderSimple[] choisisCombo = selectionCombo.GetSelection();
            if (choisisCombo.Length != 1)
                throw new AnomalieException($"Cache ComboBox : GetSelection rend {choisisCombo.Length} fournisseur(s), 1 attendu");
            string nomChoisiCombo = choisisCombo[0].GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id) as string ?? string.Empty;
            if (nomChoisiCombo != doublonRefCombo)
                throw new AnomalieException($"Cache ComboBox : GetSelection désigne « {nomChoisiCombo} », pas l'occurrence suivie");
            return choisisCombo[0].GetPropertyValue(AutomationElementIdentifiers.RuntimeIdProperty.Id) as int[]
                ?? throw new AnomalieException("Cache ComboBox : RuntimeId occurrence 1 illisible");
        }
        selectionOcc1.Select();
        await ctx.PomperAsync();
        int[] runtimeOcc1Avant = RuntimeOcc1Selectionne();
        selectionEgal.Select();
        await ctx.PomperAsync();
        WeakReference<object>? faibleTemoinCombo = null;
        // Piège PIEGE-UIA13-CACHECOMBO (Lent 146,
        // journal-seul) : sous-chronos par lot, aucune
        // opération changée.
        for (int lotCombo = 0; lotCombo < 3; lotCombo++)
        {
            var chronoLotCombo = System.Diagnostics.Stopwatch.StartNew();
            for (int iLotCombo = 0; iLotCombo < 40; iLotCombo++)
            {
                var hostileLotCombo = new ObjetHashHostileCompteur();
                if (lotCombo == 0 && iLotCombo == 7) faibleTemoinCombo = new WeakReference<object>(hostileLotCombo);
                sourceCacheCombo.Add(hostileLotCombo);
            }
            long msAjoutsCombo = chronoLotCombo.ElapsedMilliseconds;
            chronoLotCombo.Restart();
            await ctx.PomperAsync();
            long msPompeAjoutsCombo = chronoLotCombo.ElapsedMilliseconds;
            chronoLotCombo.Restart();
            for (int iMatCombo = 11; iMatCombo < 51; iMatCombo++) PeerComboDe(iMatCombo);
            long msMaterialisationCombo = chronoLotCombo.ElapsedMilliseconds;
            chronoLotCombo.Restart();
            ctx.Journal($"FILET-CACHE-COMBO lot {lotCombo} après matérialisation : slots={CompterSlotsCombo()}");
            ctx.VerifierEgal(51, CompterSlotsCombo(),
                $"Cache ComboBox lot {lotCombo} : cache non alimenté (le filet ne prouve rien)");
            for (int iRetraitCombo = 0; iRetraitCombo < 40; iRetraitCombo++) sourceCacheCombo.RemoveAt(11);
            long msRetraitsCombo = chronoLotCombo.ElapsedMilliseconds;
            chronoLotCombo.Restart();
            await ctx.PomperAsync();
            ctx.Journal($"PIEGE-UIA13-CACHECOMBO lot {lotCombo} ajouts={msAjoutsCombo} pompeAjouts={msPompeAjoutsCombo} materialisation={msMaterialisationCombo} retraits={msRetraitsCombo} pompeRetraits={chronoLotCombo.ElapsedMilliseconds}");
            int slotsApresRetrait = CompterSlotsCombo();
            ctx.Journal($"FILET-CACHE-COMBO lot {lotCombo} après retrait sans demande UIA : slots={slotsApresRetrait}");
            ctx.Verifier(slotsApresRetrait <= 11,
                $"Cache ComboBox lot {lotCombo} : cache non borné après retrait sans demande UIA ({slotsApresRetrait} slots, attendu <= 11)");
        }
        // Lot réaliste GetChildren : enfants matérialisés
        // puis retirés — l'élagage proactif doit aussi
        // lâcher la liste d'enfants cachée.
        for (int iEnfant = 0; iEnfant < 20; iEnfant++) sourceCacheCombo.Add(new object());
        await ctx.PomperAsync();
        var enfantsCacheCombo = peerCacheCombo.GetChildren()
            .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
        ctx.VerifierEgal(31, enfantsCacheCombo.Count, "Cache ComboBox : enfants matérialisés du lot GetChildren");
        ctx.VerifierEgal(31, CompterSlotsCombo(), "Cache ComboBox : slots du lot GetChildren");
        for (int iRetraitEnfant = 0; iRetraitEnfant < 20; iRetraitEnfant++) sourceCacheCombo.RemoveAt(11);
        await ctx.PomperAsync();
        int slotsApresEnfants = CompterSlotsCombo();
        ctx.Journal($"FILET-CACHE-COMBO lot GetChildren après retrait sans demande UIA : slots={slotsApresEnfants}");
        ctx.Verifier(slotsApresEnfants <= 11,
            $"Cache ComboBox lot GetChildren : cache non borné après retrait ({slotsApresEnfants} slots, attendu <= 11)");
        // Item retiré collectable : GC forcé sans aucune
        // relecture UIA préalable.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        ctx.Verifier(faibleTemoinCombo != null && !faibleTemoinCombo.TryGetTarget(out _),
            "Cache ComboBox : item hostile retiré encore retenu après élagage et GC (WeakReference vivante)");
        // Identité par occurrence et sélection à travers
        // le churn.
        AutomationPeer peerOcc1Apres = PeerComboDe(9);
        ctx.Verifier(ReferenceEquals(peerOcc1, peerOcc1Apres),
            "Cache ComboBox : identité du peer d'occurrence 1 rompue à travers le churn");
        var selectionOcc1Apres = UiaAide.MotifClient<ISelectionItemProvider>(
            peerOcc1Apres, PatternInterface.SelectionItem, "Cache ComboBox occurrence 1 après churn");
        selectionOcc1Apres.Select();
        await ctx.PomperAsync();
        ctx.VerifierEgal(9, comboCache.SelectedIndex,
            "Cache ComboBox : re-sélection de l'occurrence 1 après churn ne sélectionne pas le 2e doublon");
        int[] runtimeOcc1Apres = RuntimeOcc1Selectionne();
        selectionEgal.Select();
        await ctx.PomperAsync();
        ctx.Verifier(runtimeOcc1Avant.SequenceEqual(runtimeOcc1Apres),
            "Cache ComboBox : RuntimeId du peer d'occurrence 1 changé à travers le churn");
        ctx.VerifierEgal(10, comboCache.SelectedIndex,
            "Cache ComboBox : sélection déplacée par le churn après les permanents");
        ctx.Verifier(ReferenceEquals(comboCache.SelectedItem, doublonEgalCombo),
            "Cache ComboBox : SelectedItem changé par le churn");
        ctx.Journal($"FILET-CACHE-COMBO compteurs hostiles : hashNonGardé={ObjetHashHostileCompteur.HashNonGarde} equalsNonGardé={ObjetHashHostileCompteur.EqualsNonGarde} hashGardé={ObjetHashHostileCompteur.HashGarde} equalsGardé={ObjetHashHostileCompteur.EqualsGarde}");
        ctx.VerifierEgal(0, ObjetHashHostileCompteur.HashNonGarde,
            "Cache ComboBox : GetHashCode consommateur appelé hors helper gardé (FUZZ-03)");
        ctx.VerifierEgal(0, ObjetHashHostileCompteur.EqualsNonGarde,
            "Cache ComboBox : Equals consommateur appelé hors helper gardé (FUZZ-03)");
        ctx.Zone.Children.Remove(comboCache);
        await ctx.PomperAsync();
        MarquerPiege("filetCacheCombo");

        // --- FilePicker : bouton Parcourir atteignable (non invoqué).
        var fichier = new FilePickerCustom();
        ctx.Zone.Children.Add(fichier);
        await ctx.PomperAsync();
        AutomationPeer peerFichier = UiaAide.PeerDe(fichier);
        bool boutonParcourir = false;
        foreach (AutomationPeer enfant in peerFichier.GetChildren())
            if (enfant.GetAutomationControlType() == AutomationControlType.Button
                && enfant.GetPattern(PatternInterface.Invoke) != null) boutonParcourir = true;
        ctx.Verifier(boutonParcourir,
            "FilePicker : aucun bouton Invoke enfant (le dialogue est inatteignable en UIA)");
        peerFichier.SetFocus();
        await ctx.PomperAsync();
        ctx.Verifier(peerFichier.HasKeyboardFocus(),
            "FilePicker : HasKeyboardFocus faux après SetFocus UIA");
        MarquerPiege("filepicker");

        // --- TagBox : champ + boutons × nommés, SetFocus.
        var tags = new TagBoxCustom();
        tags.Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "alpha", "beta" };
        ctx.Zone.Children.Add(tags);
        await ctx.PomperAsync();
        AutomationPeer peerTags = UiaAide.PeerDe(tags);
        AutomationPeer? champTags = null;
        AutomationPeer? boutonAlpha = null;
        int champsSaisie = 0;
        int boutonsRetirer = 0;
        foreach (AutomationPeer enfant in peerTags.GetChildren())
        {
            if (enfant.GetAutomationControlType() == AutomationControlType.Edit)
            {
                champsSaisie++;
                champTags = enfant;
            }
            if (enfant.GetAutomationControlType() == AutomationControlType.Button
                && enfant.GetName().Contains("alpha"))
            {
                boutonsRetirer++;
                boutonAlpha = enfant;
            }
        }
        ctx.Verifier(champTags != null, "TagBox : champ de saisie absent des enfants UIA");
        ctx.VerifierEgal(1, champsSaisie,
            "TagBox : champ de saisie en double dans les enfants UIA (promotion du ScrollViewer)");
        ctx.VerifierEgal(1, boutonsRetirer,
            "TagBox : bouton × du tag « alpha » absent, en double ou sans nom portant le tag");
        // Nom du champ : transmis du composite par
        // TransmettreNomUia (Binding TemplatedParent) — le
        // champ est reparenté dans le WrapPanel à chaque
        // reconstruction des pastilles, le filet prouve que
        // la transmission survit (re-vérification 2026-12-05).
        AutomationProperties.SetName(tags, "Étiquettes du document");
        await ctx.PomperAsync();
        ctx.VerifierEgal("Étiquettes du document", champTags!.GetName(),
            "TagBox : nom UIA du champ de saisie (transmis du composite)");
        champTags!.SetFocus();
        await ctx.PomperAsync();
        ctx.Verifier(champTags.HasKeyboardFocus(),
            "TagBox : HasKeyboardFocus faux sur le champ après SetFocus UIA du champ");
        peerTags.SetFocus();
        await ctx.PomperAsync();
        ctx.Verifier(peerTags.HasKeyboardFocus(), "TagBox : HasKeyboardFocus faux après SetFocus UIA");

        // Invoke du × alpha par le chemin client : retire
        // alpha seul, un seul événement Value (contrat
        // audit : pas d'annonces intermédiaires).
        AutomationProperties.SetAutomationId(tags, "UIA13-TAGS");
        await ctx.PomperAsync();
        MarquerPiege("tagboxAvantFindFirst");
        var elementTags = AutomationElement.RootElement.FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA13-TAGS"));
        MarquerPiege("findFirst");
        ctx.Verifier(elementTags != null, "TagBox : élément UIA introuvable par AutomationId");
        // Contre-épreuves PIEGE-UIA13 (lectures sans
        // état) : second FindFirst à chaud (fournisseurs
        // déjà créés) et marche peers directe du gros
        // ComboBox — le contraste nomme le coût cœur
        // UIA/COM par nœud contre le coût librairie.
        var elementTags2 = AutomationElement.RootElement.FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA13-TAGS"));
        MarquerPiege("findFirstChaud");
        int enfantsMarchePeers = peerGros.GetChildren().Count;
        MarquerPiege("marchePeers");
        phasesPiege.Add($"findFirst2Trouve={(elementTags2 != null ? 1 : 0)}");
        phasesPiege.Add($"marchePeersN={enfantsMarchePeers}");
        int evenementsValeur = 0;
        var budgetAttente13 = new PiegePortesUia.BudgetAttenteUia();
        var enrContexte13 = new PiegePortesUia.EnregistreurContexteUia();
        AutomationPropertyChangedEventHandler gestionnaireValeur = (s, e) =>
        {
            enrContexte13.Noter(e);
            if (e.Property.Id == ValuePattern.ValueProperty.Id) evenementsValeur++;
        };
        // Piège PIEGE-UIA13-INVOKE (Lent 146, journal-seul) :
        // invokeDelay décomposé (handler client / Invoke
        // synchrone / pompe 1 / Delay fixe / pompe 2 /
        // vérifications) — le témoin natif mesure un Button
        // sans mutation, l'écart brut ne nomme aucun
        // mécanisme. Aucune opération changée.
        var chronoInvoke = System.Diagnostics.Stopwatch.StartNew();
        // Chronos Add/Remove purs (lot 264, journal-seul, inclus
        // dans la jugée) : journal local 2026-12-13, handler=
        // 4 002 (Add + seuils + lecture portes) et reste
        // invokeDelay non nommé 4 003 (9 447 - sous-chronos
        // 4 307 - exclus 1 137), entre l'exclusion portes et la
        // ligne INVOKE : seul le Remove du finally y vit. Le
        // témoin natif paie handler=3 984 pour son Add pur.
        // Aucune exclusion ni assertion touchée : mesure seule,
        // décision d'exclusion/plafond réservée à Samuel.
        var chronoAddHandler13 = System.Diagnostics.Stopwatch.StartNew();
        Automation.AddAutomationPropertyChangedEventHandler(
            elementTags!, TreeScope.Element, gestionnaireValeur, ValuePattern.ValueProperty);
        long msAddHandler13 = chronoAddHandler13.ElapsedMilliseconds;
        long msRemoveHandler13 = -1;
        // Piège PIEGE-PORTES (journal-seul) : la levée Value
        // part au tick L1 de la pompe 1 — lectures avant
        // Invoke, après Invoke (avant le tick), après
        // pompe 1 (après la levée), après pompes.
        PiegePortesUia.JournaliserSeuils(ctx, "UIA-13");
        var portesAbonnement13 = PiegePortesUia.Lire(ctx, "UIA13-TAGS", "abonnement", tags, elementTags);
        long msHandlerInvoke = chronoInvoke.ElapsedMilliseconds;
        chronoInvoke.Restart();
        long msInvokeSync = -1, msPompe1Invoke = -1, msDelayInvoke = -1, msPompe2Invoke = -1, msVerifsInvoke = -1;
        try
        {
            var invocationAlpha = UiaAide.MotifClient<IInvokeProvider>(
                boutonAlpha!, PatternInterface.Invoke, "TagBox bouton × alpha");
            long mutationTick13 = Environment.TickCount64;
            invocationAlpha.Invoke();
            msInvokeSync = chronoInvoke.ElapsedMilliseconds;
            var portesAvantTick13 = PiegePortesUia.Lire(ctx, "UIA13-TAGS", "apresInvokeAvantTick", tags, elementTags);
            chronoInvoke.Restart();
            await ctx.PomperAsync();
            msPompe1Invoke = chronoInvoke.ElapsedMilliseconds;
            var portesLevee13 = PiegePortesUia.Lire(ctx, "UIA13-TAGS", "apresPompe1", tags, elementTags);
            chronoInvoke.Restart();
            await System.Threading.Tasks.Task.Delay(250);
            msDelayInvoke = chronoInvoke.ElapsedMilliseconds;
            chronoInvoke.Restart();
            await ctx.PomperAsync();
            msPompe2Invoke = chronoInvoke.ElapsedMilliseconds;
            chronoInvoke.Restart();
            ctx.Verifier(tags.Tags != null && !tags.Tags.Contains("alpha") && tags.Tags.Contains("beta"),
                "TagBox : Invoke du × alpha n'a pas retiré alpha seul");
            msVerifsInvoke = chronoInvoke.ElapsedMilliseconds;
            // Attente bornée sur compteur (lot 263), hors
            // chronoInvoke comme le piège : fenêtre fixe
            // inchangée, compte exact stabilisé 250 ms si
            // atteint en extension, latence journalisée.
            await PiegePortesUia.AttendreCompteurUiaAsync(ctx, "UIA13-TAGS",
                mutationTick13, budgetAttente13,
                () => evenementsValeur >= 1,
                () => $"Value={evenementsValeur}",
                stabilisationExacte: true);
            // Piège PIEGE-CONTEXTE-UIA (lot 262, journal-seul) :
            // après la fenêtre jugée, avant la vérification
            // qui lève ; compteur jugé restauré par le piège.
            // Hors chronoInvoke : la ligne PIEGE-UIA13-INVOKE
            // garde sa sémantique (verifs jugées seules).
            int evJugeContexte13 = evenementsValeur;
            await PiegePortesUia.PiegeContexteUiaAsync(ctx, "UIA13-TAGS",
                elementTags, tags,
                ValuePattern.ValueProperty, "alpha, beta", "beta",
                enrContexte13, mutationTick13,
                evJugeContexte13, evJugeContexte13 != 1,
                () => evenementsValeur,
                () => { evenementsValeur = evJugeContexte13; },
                gestionnaireValeur,
                new[] { ValuePattern.ValueProperty },
                async () =>
                {
                    long tickAge = Environment.TickCount64;
                    AutomationPeer? boutonBetaAge = null;
                    foreach (AutomationPeer enfantAge in peerTags.GetChildren())
                    {
                        if (enfantAge.GetAutomationControlType() == AutomationControlType.Button
                            && enfantAge.GetName().Contains("beta")) boutonBetaAge = enfantAge;
                    }
                    if (boutonBetaAge != null)
                        UiaAide.MotifClient<IInvokeProvider>(boutonBetaAge, PatternInterface.Invoke, "TagBox bouton × beta (piège contexte)").Invoke();
                    await ctx.PomperAsync();
                    await System.Threading.Tasks.Task.Delay(250);
                    await ctx.PomperAsync();
                    if (tags.Tags != null && !tags.Tags.Contains("beta")) tags.Tags.Add("beta");
                    await ctx.PomperAsync();
                    return tickAge;
                },
                retraitDefinitifSiDeficient: true);
            chronoInvoke.Restart();
            ctx.VerifierEgal(1, evJugeContexte13,
                "TagBox : événement Value UIA en double ou absent après retrait d'un tag");
            msVerifsInvoke += chronoInvoke.ElapsedMilliseconds;
            var portesPompes13 = PiegePortesUia.Lire(ctx, "UIA13-TAGS", "apresPompes", tags, elementTags);
            // Piège PIEGE-PORTES : sondage (Value non sondée)
            // puis retrait du 2e tag (beta) par Invoke ;
            // compteur jugé restauré (ligne PIEGE-UIA13-
            // INVOKE inchangée), état restauré (beta rajouté).
            var chronoPortes13 = System.Diagnostics.Stopwatch.StartNew();
            int evJuge13 = evenementsValeur;
            FrameworkElementAutomationPeer.FromElement(tags)?.InvalidatePeer();
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int evInval13 = evenementsValeur - evJuge13;
            int avant2_13 = evenementsValeur;
            AutomationPeer? boutonBeta13 = null;
            foreach (AutomationPeer enfant13 in peerTags.GetChildren())
            {
                if (enfant13.GetAutomationControlType() == AutomationControlType.Button
                    && enfant13.GetName().Contains("beta")) boutonBeta13 = enfant13;
            }
            int ev2_13 = -1;
            if (boutonBeta13 != null)
            {
                UiaAide.MotifClient<IInvokeProvider>(boutonBeta13, PatternInterface.Invoke, "TagBox bouton × beta (piège)").Invoke();
                var portesLevee2_13 = PiegePortesUia.Lire(ctx, "UIA13-TAGS", "apresInvoke2AvantTick", tags, elementTags);
                await ctx.PomperAsync();
                await System.Threading.Tasks.Task.Delay(250);
                await ctx.PomperAsync();
                ev2_13 = evenementsValeur - avant2_13;
                ctx.Journal($"PIEGE-PORTES UIA13-TAGS mutation2 listenerAvantTick={portesLevee2_13.Listener} fournisseurApresInvoke={portesLevee2_13.FournisseurPresent}");
            }
            else
            {
                ctx.Journal("PIEGE-PORTES UIA13-TAGS mutation2 : bouton beta introuvable (2e mutation sautée, verdict sur 1re + sondage)");
            }
            PiegePortesUia.JournaliserVerdict(ctx, "UIA13-TAGS", portesAvantTick13.Listener, portesLevee13,
                evJuge13, evInval13, Math.Max(ev2_13, 0), "aucune (Value)");
            if (tags.Tags != null && !tags.Tags.Contains("beta")) tags.Tags.Add("beta");
            await ctx.PomperAsync();
            evenementsValeur = evJuge13;
            chronoPortes13.Stop();
            ctx.ExclureTempsJournalSeul(chronoPortes13.ElapsedMilliseconds
                + portesAbonnement13.DureeMs + portesAvantTick13.DureeMs
                + portesLevee13.DureeMs + portesPompes13.DureeMs, "piège PIEGE-PORTES UIA13-TAGS");
        }
        finally
        {
            var chronoRemoveHandler13 = System.Diagnostics.Stopwatch.StartNew();
            Automation.RemoveAutomationPropertyChangedEventHandler(elementTags!, gestionnaireValeur);
            msRemoveHandler13 = chronoRemoveHandler13.ElapsedMilliseconds;
        }
        ctx.Journal($"PIEGE-UIA13-INVOKE handler={msHandlerInvoke} addHandler={msAddHandler13} removeHandler={msRemoveHandler13} invoke={msInvokeSync} pompe1={msPompe1Invoke} delay={msDelayInvoke} pompe2={msPompe2Invoke} verifs={msVerifsInvoke} evenements={evenementsValeur}");
        MarquerPiege("invokeDelay");

        // --- SegmentedControl : focus virtuel du segment.
        var segmente = new SegmentedControlCustom();
        segmente.ItemsSource = new List<string> { "Un", "Deux", "Trois" };
        ctx.Zone.Children.Add(segmente);
        await ctx.PomperAsync();
        AutomationPeer peerSegmente = UiaAide.PeerDe(segmente);
        var itemsSegmente = new List<AutomationPeer>();
        foreach (AutomationPeer enfant in peerSegmente.GetChildren())
            if (enfant.GetPattern(PatternInterface.SelectionItem) != null) itemsSegmente.Add(enfant);
        ctx.VerifierEgal(3, itemsSegmente.Count, "SegmentedControl : peers de segments");
        itemsSegmente[1].SetFocus();
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, segmente.SelectedIndex,
            "SegmentedControl : SetFocus du segment 2 n'a pas sélectionné");
        ctx.Verifier(itemsSegmente[1].HasKeyboardFocus(),
            "SegmentedControl : HasKeyboardFocus faux sur le segment choisi après SetFocus");
        ctx.Verifier(itemsSegmente[1].IsKeyboardFocusable(),
            "SegmentedControl : segment annoncé non focalisable au clavier");
        MarquerPiege("segmented");

        // --- RichTextBox : SetFocus réel, pas de double Document.
        var rtb = new RichTextBoxCustom { Text = "Bonjour le monde" };
        ctx.Zone.Children.Add(rtb);
        await ctx.PomperAsync();
        AutomationPeer peerRtb = UiaAide.PeerDe(rtb);
        peerRtb.SetFocus();
        await ctx.PomperAsync();
        ctx.Verifier(peerRtb.HasKeyboardFocus(), "RichTextBox : HasKeyboardFocus faux après SetFocus UIA");
        foreach (AutomationPeer enfant in peerRtb.GetChildren())
            ctx.Verifier(enfant.GetAutomationControlType() != AutomationControlType.Document,
                "RichTextBox : un second Document enfant est exposé (double annonce du texte)");
        MarquerPiege("richtextbox");

        // --- Barres de progression : pas d'arrêt Tab parasite.
        var barre = new ProgressBarCustom { Value = 40 };
        var circulaire = new CircularProgressBarCustom { Value = 40 };
        ctx.Zone.Children.Add(barre);
        ctx.Zone.Children.Add(circulaire);
        await ctx.PomperAsync();
        ctx.Verifier(!UiaAide.PeerDe(barre).IsKeyboardFocusable(),
            "ProgressBar : IsKeyboardFocusable vrai (arrêt Tab sans action)");
        ctx.Verifier(!UiaAide.PeerDe(circulaire).IsKeyboardFocusable(),
            "CircularProgressBar : IsKeyboardFocusable vrai (arrêt Tab sans action)");

        MarquerPiege("barres");

        // Témoin natif A2 (PIEGE-UIA13-NATIF, 2026-12-09 ;
        // dossier plafond UIA-13, option A approuvée par
        // Samuel : A1 témoin prouvé au journal 124, A2
        // plafond 3 700 appliqué — voir SeuilLentMs) :
        // mêmes opérations UIA que
        // les phases librairie ci-dessus, sur ComboBox WPF
        // natif fermé (5 000 items item-0…item-4999, même
        // collection observable) dans sa propre fenêtre —
        // énumération/peers, retrait/ré-ajout, SetFocus,
        // FindFirst froid puis chaud (RootElement,
        // AutomationId), marche peers directe, Invoke +
        // Delay(250) avec événement client. Placé après
        // « barres » pour ne pas chauffer les fournisseurs
        // ni déplacer les phases librairie (comparables
        // aux journaux 116-123). Aucune assertion du
        // scénario n'est touchée ; le temps du témoin
        // (fenêtre + phases + nettoyage) est mesuré et
        // exclu de la durée jugée (ExclureTempsJournalSeul,
        // journalisé) : le plafond A2 de 3 700 ms compare
        // le coût librairie comparable. Si le témoin
        // lève, la ligne EXCEPTION le nomme et le verdict
        // ne change pas.
        var chronoTemoinTotal = System.Diagnostics.Stopwatch.StartNew();
        var chronoNatif = System.Diagnostics.Stopwatch.StartNew();
        var phasesNatif = new List<string>();
        var valeursNatif = new Dictionary<string, long>();
        void MarquerNatif(string nom)
        {
            valeursNatif[nom] = chronoNatif.ElapsedMilliseconds;
            phasesNatif.Add($"{nom}={chronoNatif.ElapsedMilliseconds}");
            chronoNatif.Restart();
        }
        Window? fenetreNatif = null;
        AutomationElement? elementNatif = null;
        AutomationEventHandler? gestionnaireInvokeNatif = null;
        try
        {
            ctx.Journal("PIEGE-UIA13-NATIF debut (témoin ComboBox natif 5000, journal-seul)");
            var itemsNatif = new System.Collections.ObjectModel.ObservableCollection<string>();
            for (int i = 0; i < 5000; i++) itemsNatif.Add($"item-{i}");
            var comboNatif = new ComboBox { ItemsSource = itemsNatif };
            AutomationProperties.SetAutomationId(comboNatif, "UIA13-NATIF-COMBO");
            var boutonNatif = new Button { Content = "Témoin" };
            boutonNatif.Click += (_, _) => comboNatif.SelectedIndex = 1;
            AutomationProperties.SetAutomationId(boutonNatif, "UIA13-NATIF");
            AutomationProperties.SetName(boutonNatif, "Étiquettes du document");
            var panneauNatif = new StackPanel();
            panneauNatif.Children.Add(comboNatif);
            panneauNatif.Children.Add(boutonNatif);
            fenetreNatif = new Window
            {
                Title = "Stress — témoin natif UIA-13 A1",
                Width = 420,
                Height = 240,
                Left = 60,
                Top = 60,
                ShowActivated = false,
                Content = panneauNatif
            };
            fenetreNatif.Show();
            await ctx.PomperAsync();
            comboNatif.SelectedIndex = 0;
            await ctx.PomperAsync();
            AutomationPeer peerNatif = UiaAide.PeerDe(comboNatif);
            // Correction A2 (journal 124 : « EXCEPTION
            // ArgumentNullException : Value cannot be null.
            // (Parameter 'source') » juste après classePeer) :
            // le peer du ComboBox WPF natif fermé rend
            // GetChildren() = null (aucun enfant exposé
            // liste fermée — le natif n'a pas de peers
            // d'items virtuels), et Enumerable.Where(null)
            // lève ArgumentNullException('source'). Le piège
            // A1 supposait une liste non null, comme le peer
            // librairie. EnfantsNatif() normalise null en
            // liste vide : le témoin journalise alors
            // peersItems=absents et poursuit ses phases
            // (retrait/ré-ajout/FindFirst/Invoke) au lieu
            // d'être interrompu à la première énumération.
            List<AutomationPeer> EnfantsNatif() => peerNatif.GetChildren() ?? new List<AutomationPeer>();
            ctx.Journal($"PIEGE-UIA13-NATIF classePeer={peerNatif.GetClassName()} controle={comboNatif.GetType().FullName}");
            MarquerNatif("setupNatif");
            // Énumération équivalente (miroir du bloc
            // ChronometrerAsync comboGros, lectures
            // journalisées au lieu d'assertions : le natif
            // fermé peut n'exposer aucun peer d'item).
            var enfantsNatif = EnfantsNatif()
                .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
            ctx.Journal($"PIEGE-UIA13-NATIF enumerationNatifN={enfantsNatif.Count}"
                + (enfantsNatif.Count > 0
                    ? $" posPremier={enfantsNatif[0].GetPositionInSet()} posDernier={enfantsNatif[enfantsNatif.Count - 1].GetPositionInSet()} tailleEnsemble={enfantsNatif[enfantsNatif.Count - 1].GetSizeOfSet()} nomDernier={enfantsNatif[enfantsNatif.Count - 1].GetName()}"
                    : " peersItems=absents"));
            await ctx.PomperAsync();
            MarquerNatif("enumerationNatif");
            // Retrait puis ré-ajout (miroir retrait/reajout).
            itemsNatif.RemoveAt(0);
            await ctx.PomperAsync();
            var enfantsNatifRetrait = EnfantsNatif()
                .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
            ctx.Journal($"PIEGE-UIA13-NATIF retraitNatifN={enfantsNatifRetrait.Count}"
                + (enfantsNatifRetrait.Count > 0
                    ? $" nomPremier={enfantsNatifRetrait[0].GetName()} posPremier={enfantsNatifRetrait[0].GetPositionInSet()}"
                    : " peersItems=absents"));
            MarquerNatif("retraitNatif");
            itemsNatif.Add("item-5000");
            await ctx.PomperAsync();
            var enfantsNatifAjout = EnfantsNatif()
                .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
            ctx.Journal($"PIEGE-UIA13-NATIF reajoutNatifN={enfantsNatifAjout.Count}"
                + (enfantsNatifAjout.Count > 0
                    ? $" nomDernier={enfantsNatifAjout[enfantsNatifAjout.Count - 1].GetName()} posDernier={enfantsNatifAjout[enfantsNatifAjout.Count - 1].GetPositionInSet()}"
                    : " peersItems=absents"));
            MarquerNatif("reajoutNatif");
            // SetFocus avant FindFirst (miroir TagBox).
            peerNatif.SetFocus();
            await ctx.PomperAsync();
            ctx.Journal($"PIEGE-UIA13-NATIF setFocusNatifFocus={(peerNatif.HasKeyboardFocus() ? 1 : 0)}");
            MarquerNatif("setFocusNatif");
            // FindFirst froid puis chaud : même appel client
            // que findFirst/findFirstChaud, cible bouton
            // témoin après le ComboBox natif dans l'arbre.
            elementNatif = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA13-NATIF"));
            MarquerNatif("findFirstNatif");
            var elementNatif2 = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA13-NATIF"));
            MarquerNatif("findFirstChaudNatif");
            int enfantsMarcheNatif = EnfantsNatif().Count;
            MarquerNatif("marchePeersNatif");
            ctx.Journal($"PIEGE-UIA13-NATIF findFirstNatifTrouve={(elementNatif != null ? 1 : 0)} findFirstChaudNatifTrouve={(elementNatif2 != null ? 1 : 0)} marchePeersNatifN={enfantsMarcheNatif}");
            // Invoke + Delay(250) équivalents (miroir
            // invokeDelay : abonnement événement client,
            // Invoke par le peer, pompe, Delay fixe,
            // pompe, désabonnement).
            if (elementNatif != null)
            {
                int evenementsInvokeNatif = 0;
                gestionnaireInvokeNatif = (s, e) => evenementsInvokeNatif++;
                var chronoInvokeNatif = System.Diagnostics.Stopwatch.StartNew();
                Automation.AddAutomationEventHandler(
                    InvokePattern.InvokedEvent, elementNatif, TreeScope.Element, gestionnaireInvokeNatif);
                long msHandlerNatif = chronoInvokeNatif.ElapsedMilliseconds;
                chronoInvokeNatif.Restart();
                try
                {
                    var invocationNatif = UiaAide.MotifClient<IInvokeProvider>(
                        UiaAide.PeerDe(boutonNatif), PatternInterface.Invoke, "Témoin natif bouton");
                    invocationNatif.Invoke();
                    long msInvokeNatifSync = chronoInvokeNatif.ElapsedMilliseconds;
                    chronoInvokeNatif.Restart();
                    await ctx.PomperAsync();
                    long msPompe1Natif = chronoInvokeNatif.ElapsedMilliseconds;
                    chronoInvokeNatif.Restart();
                    await System.Threading.Tasks.Task.Delay(250);
                    long msDelayNatif = chronoInvokeNatif.ElapsedMilliseconds;
                    chronoInvokeNatif.Restart();
                    await ctx.PomperAsync();
                    ctx.Journal($"PIEGE-UIA13-NATIF-INVOKE handler={msHandlerNatif} invoke={msInvokeNatifSync} pompe1={msPompe1Natif} delay={msDelayNatif} pompe2={chronoInvokeNatif.ElapsedMilliseconds}");
                }
                finally
                {
                    Automation.RemoveAutomationEventHandler(
                        InvokePattern.InvokedEvent, elementNatif!, gestionnaireInvokeNatif);
                    gestionnaireInvokeNatif = null;
                }
                MarquerNatif("invokeDelayNatif");
                ctx.Journal($"PIEGE-UIA13-NATIF evenementsInvokeNatif={evenementsInvokeNatif} selectedIndexNatif={comboNatif.SelectedIndex}");
            }
            else
            {
                ctx.Journal("PIEGE-UIA13-NATIF invokeDelayNatif=saute (élément témoin introuvable par AutomationId)");
            }
        }
        catch (Exception ex)
        {
            // Témoin interrompu : nommé, jamais masqué ;
            // aucune assertion librairie n'est touchée et
            // le verdict UIA-13 ne change pas.
            ctx.Journal($"PIEGE-UIA13-NATIF EXCEPTION {ex.GetType().Name} : {ex.Message.Replace("\r", " ").Replace("\n", " ")} (témoin interrompu, verdict UIA-13 inchangé)");
        }
        // Nettoyage fenêtre témoin (toujours, même après
        // exception du témoin ; gardé pour ne jamais
        // changer le verdict).
        try
        {
            if (gestionnaireInvokeNatif != null && elementNatif != null)
            {
                Automation.RemoveAutomationEventHandler(
                    InvokePattern.InvokedEvent, elementNatif, gestionnaireInvokeNatif);
                gestionnaireInvokeNatif = null;
            }
            if (fenetreNatif != null)
            {
                fenetreNatif.Close();
                fenetreNatif = null;
                await ctx.PomperAsync();
            }
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-UIA13-NATIF EXCEPTION nettoyage {ex.GetType().Name} : {ex.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        foreach (string phaseNatif in phasesNatif) ctx.Journal($"PIEGE-UIA13-NATIF {phaseNatif}");
        // Sommes pour A2 (journal-seul, aucun seuil
        // appliqué) : trio = FindFirst froid + chaud +
        // Invoke/Delay des deux côtés ; resteLibrairie =
        // total librairie hors trio ; candidats A2
        // journalisés pour le verdict, pas appliqués.
        try
        {
            long totalLibrairie = 0;
            foreach (long v in valeursPiege.Values) totalLibrairie += v;
            long trioLibrairie = valeursPiege["findFirst"] + valeursPiege["findFirstChaud"] + valeursPiege["invokeDelay"];
            long resteLibrairie = totalLibrairie - trioLibrairie;
            long totalNatif = 0;
            foreach (long v in valeursNatif.Values) totalNatif += v;
            if (valeursNatif.TryGetValue("enumerationNatif", out long enumN)
                && valeursNatif.TryGetValue("marchePeersNatif", out long marcheN))
            {
                ctx.Journal($"PIEGE-UIA13-NATIF enumerationLibrairie={dureeEnumeration} enumerationNatif={enumN} ecartEnumeration={dureeEnumeration - enumN} marchePeersLibrairie={valeursPiege["marchePeers"]} marchePeersNatif={marcheN}");
            }
            if (valeursNatif.TryGetValue("findFirstNatif", out long ffN)
                && valeursNatif.TryGetValue("findFirstChaudNatif", out long ffcN)
                && valeursNatif.TryGetValue("invokeDelayNatif", out long invN))
            {
                long trioNatif = ffN + ffcN + invN;
                ctx.Journal($"PIEGE-UIA13-NATIF trioNatif={trioNatif} trioLibrairie={trioLibrairie} ecartTrio={trioLibrairie - trioNatif} ecartFindFirst={valeursPiege["findFirst"] - ffN} ecartFindFirstChaud={valeursPiege["findFirstChaud"] - ffcN} ecartInvokeDelay={valeursPiege["invokeDelay"] - invN}");
                ctx.Journal($"PIEGE-UIA13-NATIF totalLibrairie={totalLibrairie} resteLibrairie={resteLibrairie} totalNatif={totalNatif} plafondA2Parite={trioNatif + resteLibrairie} plafondA2Applique=3700 (SeuilLentMs, calcul au commentaire du plafond)");
            }
            else
            {
                ctx.Journal($"PIEGE-UIA13-NATIF trioNatif=incomplet totalLibrairie={totalLibrairie} resteLibrairie={resteLibrairie} totalNatif={totalNatif} (phases témoin manquantes : voir EXCEPTION ci-dessus)");
            }
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-UIA13-NATIF EXCEPTION sommes {ex.GetType().Name} : {ex.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        // Compteurs librairie UIA-13 (push 194, journal-seul) :
        // lecture par réflexion des compteurs statiques
        // ComboBoxCustom (appels EstSelectionnableUIA,
        // tentatives StartAt/GenerateNext, réalisations
        // nouvelles, sondes de style, verdicts fast-path).
        // Les deltas autour des segments bornent la part
        // IsEnabled des marches UIA ; aucun seuil touché.
        (long appels, long tentatives, long nouvelles, long sondes, long fastpath) LireCompteursUia13()
        {
            try
            {
                var typeCombo194 = comboGros.GetType();
                long Lire194(string nom194) => typeCombo194.GetField(nom194,
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.GetValue(null) is long valeur194 ? valeur194 : -1;
                return (Lire194("DiagAppelsEstSelectionnableUIA"), Lire194("DiagTentativesRealisation"),
                    Lire194("DiagRealisationsNouvelles"), Lire194("DiagSondesStyle"), Lire194("DiagFastPathStyleLibrairie"));
            }
            catch { return (-1, -1, -1, -1, -1); }
        }
        // Piège PIEGE-UIA13-ISENABLED (Lent 146, journal-seul,
        // temps exclu avec le témoin) : lectures IsEnabled en
        // masse sur les 5 000 peers de comboGros, deux passes,
        // + compte de verdicts de conteneur par réflexion.
        // Mécanisme visé (sources ComboBoxCustom) :
        // EstSelectionnableUIA repose le budget de réalisation
        // à 1 par lecture, RealiserConteneur le consomme sur
        // une tentative vouée à null liste fermée (générateur
        // sans panneau), SondeStyleConteneur rend null budget
        // épuisé, aucun verdict n'est enregistré — la tentative
        // repart à chaque lecture. Seuils pré-enregistrés :
        // passe froide ≈ passe chaude et verdicts inchangés
        // = tentative répétée prouvée ; coût unitaire =
        // passe / 5 000. Aucune assertion touchée.
        try
        {
            int CompterVerdictsIsEnabled()
            {
                var champVerdicts = comboGros.GetType().GetField("_verdictsConteneur",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (champVerdicts?.GetValue(comboGros) is not System.Collections.IEnumerable verdicts) return -1;
                int compteVerdicts = 0;
                foreach (object? verdict in verdicts) if (verdict != null) compteVerdicts++;
                return compteVerdicts;
            }
            var peersIsEnabled = peerGros.GetChildren()
                .Where(e => e.GetPattern(PatternInterface.SelectionItem) != null).ToList();
            int verdictsAvant = CompterVerdictsIsEnabled();
            var compteursAvantFroid194 = LireCompteursUia13();
            var chronoIsEnabled = System.Diagnostics.Stopwatch.StartNew();
            int activesFroid = 0;
            foreach (AutomationPeer peerIsEnabled in peersIsEnabled)
                if (peerIsEnabled.IsEnabled()) activesFroid++;
            long msFroid = chronoIsEnabled.ElapsedMilliseconds;
            var compteursApresFroid194 = LireCompteursUia13();
            chronoIsEnabled.Restart();
            int activesChaud = 0;
            foreach (AutomationPeer peerIsEnabled in peersIsEnabled)
                if (peerIsEnabled.IsEnabled()) activesChaud++;
            ctx.Journal($"PIEGE-UIA13-ISENABLED peers={peersIsEnabled.Count} froid={msFroid} chaud={chronoIsEnabled.ElapsedMilliseconds} activesFroid={activesFroid} activesChaud={activesChaud} verdictsAvant={verdictsAvant} verdictsApres={CompterVerdictsIsEnabled()}");
            var compteursApresChaud194 = LireCompteursUia13();
            ctx.Journal($"PIEGE-UIA13-COMPTEURS isenabled froid appels={compteursApresFroid194.appels - compteursAvantFroid194.appels} tentatives={compteursApresFroid194.tentatives - compteursAvantFroid194.tentatives} nouvelles={compteursApresFroid194.nouvelles - compteursAvantFroid194.nouvelles} sondes={compteursApresFroid194.sondes - compteursAvantFroid194.sondes} fastpath={compteursApresFroid194.fastpath - compteursAvantFroid194.fastpath} ; chaud appels={compteursApresChaud194.appels - compteursApresFroid194.appels} tentatives={compteursApresChaud194.tentatives - compteursApresFroid194.tentatives} nouvelles={compteursApresChaud194.nouvelles - compteursApresFroid194.nouvelles} sondes={compteursApresChaud194.sondes - compteursApresFroid194.sondes} fastpath={compteursApresChaud194.fastpath - compteursApresFroid194.fastpath}");
        }
        catch (Exception exIsEnabled)
        {
            ctx.Journal($"PIEGE-UIA13-ISENABLED EXCEPTION {exIsEnabled.GetType().Name} : {exIsEnabled.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        // Piège PIEGE-UIA13-POMPE1 (push 193, journal-seul,
        // temps exclu avec le témoin : posé avant
        // chronoTemoinTotal.Stop, donc soustrait par le
        // même ExclureTempsJournalSeul que PIEGE-UIA13-NATIF ;
        // aucune assertion, aucun plafond, aucun seuil du
        // scénario jugé touché — lectures Journal seulement,
        // verdict UIA-13 inchangé même si un sous-test lève).
        // Branche pré-enregistrée (LENTS-JUSTIFIES journal
        // 191) : le journal 192 a flippé G1 de nouveau
        // (jugée 4 022 > 3 700, normalisée 4 485 > 4 300,
        // pompe1 1 119 contre 63 natif) ; plus de relance
        // règle A, ce piège discrimine pompe1 au niveau bloc
        // avant toute décision de seuil (rapport UIA-13
        // 2026-12-10 §4 option 1). Trois contre-épreuves sur
        // TagBox frais {alpha, beta}, chacune = 1 retrait +
        // 1 PomperAsync chronométrée (même définition que
        // pompe1 jugée : le travail différé payé pendant la
        // pompe Background), bornées, sans boucle :
        // (a) retrait par code (Tags.Remove) sans Invoke UIA,
        //     handler Value abonné comme au segment jugé,
        //     dans la fenêtre du scénario (gros ComboBox
        //     5 000 présent) ;
        // (b) même Invoke du × alpha, handler abonné, dans
        //     une fenêtre SANS le gros ComboBox 5 000 ;
        // (c) même Invoke du × alpha dans la fenêtre du
        //     scénario, SANS handler client abonné.
        // Seuils pré-enregistrés (journalisés ci-dessous
        // avant les mesures) : (a) pompe1a à ±20 % de
        // pompe1 jugée = l'Invoke n'ajoute rien, coût =
        // layout + événement ; écart Invoke-spécifique
        // (pompe1 jugée − pompe1a) > 300 ms = seul cas où
        // un correctif librairie devient discutable ;
        // (b) pompe1b < 150 ms pendant que pompe1 jugée
        // > 600 ms = coût = marche d'arbre déclenchée par
        // l'événement (client/core), pas le calcul
        // librairie ; pompe1b ≥ 600 ms = coût présent sans
        // les 5 000, marche 5 000 réfutée ; (c) chute
        // (pompe1 jugée − pompe1c) > 50 % de pompe1 jugée
        // = la livraison au handler client domine. Tout
        // autre cas = indécis, aucune décision de seuil ni
        // de correctif ne s'appuie dessus.
        ctx.Journal($"PIEGE-UIA13-POMPE1 seuils pre-enregistres : pompe1Jugee={msPompe1Invoke} ; (a) |pompe1Jugee-pompe1a| <= 20% pompe1Jugee = Invoke sans surcout (layout+evenement), ecart > 300 = Invoke-specifique discutable ; (b) pompe1b < 150 et pompe1Jugee > 600 = marche arbre evenement (client/core), pompe1b >= 600 = marche 5000 refutee ; (c) chute > 50% pompe1Jugee = livraison handler client dominante ; sinon indecis");
        long pompe1a = -1, pompe1b = -1, pompe1c = -1;
        AutomationPeer? BoutonRetirerAlphaPompe1(AutomationPeer peerTagsX)
        {
            foreach (AutomationPeer enfantX in peerTagsX.GetChildren())
                if (enfantX.GetAutomationControlType() == AutomationControlType.Button
                    && enfantX.GetName().Contains("alpha")) return enfantX;
            return null;
        }
        // (a) Retrait par code, handler abonné, fenêtre du
        // scénario (5 000 présents).
        TagBoxCustom? tagsPompe1a = null;
        AutomationElement? elementPompe1a = null;
        AutomationPropertyChangedEventHandler? gestionnairePompe1a = null;
        try
        {
            tagsPompe1a = new TagBoxCustom();
            tagsPompe1a.Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "alpha", "beta" };
            AutomationProperties.SetAutomationId(tagsPompe1a, "UIA13-POMPE1-A");
            ctx.Zone.Children.Add(tagsPompe1a);
            await ctx.PomperAsync();
            elementPompe1a = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA13-POMPE1-A"));
            int evenementsPompe1a = 0;
            gestionnairePompe1a = (s, e) =>
            {
                if (e.Property.Id == ValuePattern.ValueProperty.Id) evenementsPompe1a++;
            };
            if (elementPompe1a != null)
                Automation.AddAutomationPropertyChangedEventHandler(
                    elementPompe1a, TreeScope.Element, gestionnairePompe1a, ValuePattern.ValueProperty);
            var chronoPompe1a = System.Diagnostics.Stopwatch.StartNew();
            bool retraitPompe1a = tagsPompe1a.Tags != null && tagsPompe1a.Tags.Remove("alpha");
            long msRemoveSyncPompe1a = chronoPompe1a.ElapsedMilliseconds;
            chronoPompe1a.Restart();
            await ctx.PomperAsync();
            pompe1a = chronoPompe1a.ElapsedMilliseconds;
            ctx.Journal($"PIEGE-UIA13-POMPE1 a retraitCode removeSync={msRemoveSyncPompe1a} pompe1a={pompe1a} retraitOk={(retraitPompe1a ? 1 : 0)} evenements={evenementsPompe1a} elementTrouve={(elementPompe1a != null ? 1 : 0)}");
        }
        catch (Exception exPompe1a)
        {
            ctx.Journal($"PIEGE-UIA13-POMPE1 a EXCEPTION {exPompe1a.GetType().Name} : {exPompe1a.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        try
        {
            if (gestionnairePompe1a != null && elementPompe1a != null)
                Automation.RemoveAutomationPropertyChangedEventHandler(elementPompe1a, gestionnairePompe1a);
            if (tagsPompe1a != null) ctx.Zone.Children.Remove(tagsPompe1a);
            await ctx.PomperAsync();
        }
        catch (Exception exPompe1aNettoyage)
        {
            ctx.Journal($"PIEGE-UIA13-POMPE1 a EXCEPTION nettoyage {exPompe1aNettoyage.GetType().Name} : {exPompe1aNettoyage.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        // (b) Invoke du × alpha, handler abonné, fenêtre
        // sans le gros ComboBox 5 000.
        Window? fenetrePompe1b = null;
        AutomationElement? elementPompe1b = null;
        AutomationPropertyChangedEventHandler? gestionnairePompe1b = null;
        try
        {
            var tagsPompe1b = new TagBoxCustom();
            tagsPompe1b.Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "alpha", "beta" };
            AutomationProperties.SetAutomationId(tagsPompe1b, "UIA13-POMPE1-B");
            fenetrePompe1b = new Window
            {
                Title = "Stress — piège UIA-13 pompe1 sans 5000",
                Width = 420,
                Height = 240,
                Left = 80,
                Top = 80,
                ShowActivated = false,
                Content = tagsPompe1b
            };
            fenetrePompe1b.Show();
            await ctx.PomperAsync();
            AutomationPeer? boutonPompe1b = BoutonRetirerAlphaPompe1(UiaAide.PeerDe(tagsPompe1b));
            elementPompe1b = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA13-POMPE1-B"));
            int evenementsPompe1b = 0;
            gestionnairePompe1b = (s, e) =>
            {
                if (e.Property.Id == ValuePattern.ValueProperty.Id) evenementsPompe1b++;
            };
            if (elementPompe1b != null)
                Automation.AddAutomationPropertyChangedEventHandler(
                    elementPompe1b, TreeScope.Element, gestionnairePompe1b, ValuePattern.ValueProperty);
            if (boutonPompe1b != null)
            {
                var chronoPompe1b = System.Diagnostics.Stopwatch.StartNew();
                var invocationPompe1b = UiaAide.MotifClient<IInvokeProvider>(
                    boutonPompe1b, PatternInterface.Invoke, "Piège pompe1 (b) bouton × alpha sans 5000");
                invocationPompe1b.Invoke();
                long msInvokeSyncPompe1b = chronoPompe1b.ElapsedMilliseconds;
                chronoPompe1b.Restart();
                await ctx.PomperAsync();
                pompe1b = chronoPompe1b.ElapsedMilliseconds;
                bool retraitPompe1b = tagsPompe1b.Tags != null && !tagsPompe1b.Tags.Contains("alpha") && tagsPompe1b.Tags.Contains("beta");
                ctx.Journal($"PIEGE-UIA13-POMPE1 b invokeSans5000 invoke={msInvokeSyncPompe1b} pompe1b={pompe1b} retraitOk={(retraitPompe1b ? 1 : 0)} evenements={evenementsPompe1b} elementTrouve={(elementPompe1b != null ? 1 : 0)}");
            }
            else
            {
                ctx.Journal("PIEGE-UIA13-POMPE1 b invokeSans5000=saute (bouton × alpha introuvable sans 5000)");
            }
        }
        catch (Exception exPompe1b)
        {
            ctx.Journal($"PIEGE-UIA13-POMPE1 b EXCEPTION {exPompe1b.GetType().Name} : {exPompe1b.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        try
        {
            if (gestionnairePompe1b != null && elementPompe1b != null)
                Automation.RemoveAutomationPropertyChangedEventHandler(elementPompe1b, gestionnairePompe1b);
            if (fenetrePompe1b != null) fenetrePompe1b.Close();
            await ctx.PomperAsync();
        }
        catch (Exception exPompe1bNettoyage)
        {
            ctx.Journal($"PIEGE-UIA13-POMPE1 b EXCEPTION nettoyage {exPompe1bNettoyage.GetType().Name} : {exPompe1bNettoyage.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        // (c) Invoke du × alpha, aucun handler client
        // abonné, fenêtre du scénario (5 000 présents).
        TagBoxCustom? tagsPompe1c = null;
        try
        {
            tagsPompe1c = new TagBoxCustom();
            tagsPompe1c.Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "alpha", "beta" };
            AutomationProperties.SetAutomationId(tagsPompe1c, "UIA13-POMPE1-C");
            ctx.Zone.Children.Add(tagsPompe1c);
            await ctx.PomperAsync();
            AutomationPeer? boutonPompe1c = BoutonRetirerAlphaPompe1(UiaAide.PeerDe(tagsPompe1c));
            if (boutonPompe1c != null)
            {
                var chronoPompe1c = System.Diagnostics.Stopwatch.StartNew();
                var invocationPompe1c = UiaAide.MotifClient<IInvokeProvider>(
                    boutonPompe1c, PatternInterface.Invoke, "Piège pompe1 (c) bouton × alpha sans handler");
                invocationPompe1c.Invoke();
                long msInvokeSyncPompe1c = chronoPompe1c.ElapsedMilliseconds;
                chronoPompe1c.Restart();
                await ctx.PomperAsync();
                pompe1c = chronoPompe1c.ElapsedMilliseconds;
                bool retraitPompe1c = tagsPompe1c.Tags != null && !tagsPompe1c.Tags.Contains("alpha") && tagsPompe1c.Tags.Contains("beta");
                ctx.Journal($"PIEGE-UIA13-POMPE1 c invokeSansHandler invoke={msInvokeSyncPompe1c} pompe1c={pompe1c} retraitOk={(retraitPompe1c ? 1 : 0)}");
            }
            else
            {
                ctx.Journal("PIEGE-UIA13-POMPE1 c invokeSansHandler=saute (bouton × alpha introuvable)");
            }
        }
        catch (Exception exPompe1c)
        {
            ctx.Journal($"PIEGE-UIA13-POMPE1 c EXCEPTION {exPompe1c.GetType().Name} : {exPompe1c.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        try
        {
            if (tagsPompe1c != null) ctx.Zone.Children.Remove(tagsPompe1c);
            await ctx.PomperAsync();
        }
        catch (Exception exPompe1cNettoyage)
        {
            ctx.Journal($"PIEGE-UIA13-POMPE1 c EXCEPTION nettoyage {exPompe1cNettoyage.GetType().Name} : {exPompe1cNettoyage.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        // Compteurs d'événements client par type (push 194,
        // journal-seul) : Invoked, StructureChanged (total,
        // ChildRemoved, ChildrenInvalidated), FocusChanged,
        // PropertyChanged Value et IsEnabled — branchés sur
        // les chemins (d) et (e) pour attribuer les 659 ms
        // Invoke-spécifiques du journal 193.
        int evInvoked194 = 0, evStruct194 = 0, evStructRetrait194 = 0, evStructInvalide194 = 0, evFocus194 = 0, evValeur194 = 0, evIsEnabled194 = 0;
        AutomationEventHandler? hInvoked194 = null;
        StructureChangedEventHandler? hStruct194 = null;
        AutomationFocusChangedEventHandler? hFocus194 = null;
        AutomationPropertyChangedEventHandler? hProp194 = null;
        AutomationElement? elementCompteurs194 = null;
        void BrancherCompteurs194(AutomationElement element194)
        {
            evInvoked194 = 0; evStruct194 = 0; evStructRetrait194 = 0; evStructInvalide194 = 0; evFocus194 = 0; evValeur194 = 0; evIsEnabled194 = 0;
            elementCompteurs194 = element194;
            hInvoked194 = (s, e) => { if (e.EventId.Id == InvokePattern.InvokedEvent.Id) evInvoked194++; };
            Automation.AddAutomationEventHandler(InvokePattern.InvokedEvent, element194, TreeScope.Subtree, hInvoked194);
            hStruct194 = (s, e) =>
            {
                evStruct194++;
                if (e.StructureChangeType == StructureChangeType.ChildRemoved) evStructRetrait194++;
                if (e.StructureChangeType == StructureChangeType.ChildrenInvalidated) evStructInvalide194++;
            };
            Automation.AddStructureChangedEventHandler(element194, TreeScope.Subtree, hStruct194);
            hFocus194 = (s, e) => { evFocus194++; };
            Automation.AddAutomationFocusChangedEventHandler(hFocus194);
            hProp194 = (s, e) =>
            {
                if (e.Property.Id == ValuePattern.ValueProperty.Id) evValeur194++;
                if (e.Property.Id == AutomationElement.IsEnabledProperty.Id) evIsEnabled194++;
            };
            Automation.AddAutomationPropertyChangedEventHandler(element194, TreeScope.Subtree, hProp194,
                ValuePattern.ValueProperty, AutomationElement.IsEnabledProperty);
        }
        void DebrancherCompteurs194()
        {
            try { if (hInvoked194 != null && elementCompteurs194 != null) Automation.RemoveAutomationEventHandler(InvokePattern.InvokedEvent, elementCompteurs194, hInvoked194); } catch { }
            try { if (hStruct194 != null && elementCompteurs194 != null) Automation.RemoveStructureChangedEventHandler(elementCompteurs194, hStruct194); } catch { }
            try { if (hFocus194 != null) Automation.RemoveAutomationFocusChangedEventHandler(hFocus194); } catch { }
            try { if (hProp194 != null && elementCompteurs194 != null) Automation.RemoveAutomationPropertyChangedEventHandler(elementCompteurs194, hProp194); } catch { }
            hInvoked194 = null; hStruct194 = null; hFocus194 = null; hProp194 = null; elementCompteurs194 = null;
        }
        string Compteurs194() => $"invoked={evInvoked194} struct={evStruct194} structRetrait={evStructRetrait194} structInvalide={evStructInvalide194} focus={evFocus194} valeur={evValeur194} isEnabled={evIsEnabled194}";
        // (d) Invoke du × alpha, handler abonné, TagBox
        // frais NON focalisé (push 194) : discrimine les
        // 659 ms Invoke-spécifiques (pompe1 jugée 1 077 −
        // pompe1a 418 au journal 193). Hypothèse principale
        // (investigation sources 2026-12-10) : l'événement
        // Invoked du peer Button natif, levé après la
        // disparition du bouton, force le core UIA à
        // re-marcher l'arbre des providers pour situer un
        // provider déconnecté. Alternative : StructureChanged
        // dans le sous-arbre contenant l'élément focalisé
        // (le chemin jugé est focalisé — SetFocus du champ
        // avant l'Invoke —, (d) ne l'est pas ; (a) retrait
        // code non focalisé = 418). L2 (push 194) abaisse
        // pompe1 jugée et pompe1a du même ~150 ms : les
        // seuils relatifs restent discriminants.
        // Seuils pré-enregistrés (journalisés ci-dessous
        // avant les mesures) : (d) pompe1d à moins de
        // 300 ms sous pompe1 jugée = Invoke-spécifique ;
        // pompe1d à moins de 150 ms au-dessus de pompe1a =
        // sous-arbre focalisé. (e) retrait code sur le
        // TagBox jugé focalisé : pompe1e à moins de 300 ms
        // sous pompe1 jugée = sous-arbre focalisé confirmé ;
        // pompe1e à moins de 150 ms au-dessus de pompe1a =
        // Invoke-spécifique confirmé. Sinon indécis.
        ctx.Journal($"PIEGE-UIA13-POMPE1 seuils d/e pre-enregistres : (d) pompe1d >= pompe1Jugee-300 = invoke-specifique (Invoked provider deconnecte) ; pompe1d <= pompe1a+150 = sous-arbre focalise ; (e) pompe1e >= pompe1Jugee-300 = sous-arbre focalise confirme ; pompe1e <= pompe1a+150 = invoke-specifique confirme ; sinon indecis (pompe1Jugee={msPompe1Invoke} pompe1a={pompe1a})");
        long pompe1d = -1, pompe1e = -1;
        var compteursAvantD194 = LireCompteursUia13();
        TagBoxCustom? tagsPompe1d = null;
        try
        {
            tagsPompe1d = new TagBoxCustom();
            tagsPompe1d.Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "alpha", "beta" };
            AutomationProperties.SetAutomationId(tagsPompe1d, "UIA13-POMPE1-D");
            ctx.Zone.Children.Add(tagsPompe1d);
            await ctx.PomperAsync();
            AutomationPeer? boutonPompe1d = BoutonRetirerAlphaPompe1(UiaAide.PeerDe(tagsPompe1d));
            AutomationElement? elementPompe1d = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA13-POMPE1-D"));
            if (boutonPompe1d != null && elementPompe1d != null)
            {
                BrancherCompteurs194(elementPompe1d);
                var chronoPompe1d = System.Diagnostics.Stopwatch.StartNew();
                var invocationPompe1d = UiaAide.MotifClient<IInvokeProvider>(
                    boutonPompe1d, PatternInterface.Invoke, "Piège pompe1 (d) bouton × alpha non focalisé");
                invocationPompe1d.Invoke();
                long msInvokeSyncPompe1d = chronoPompe1d.ElapsedMilliseconds;
                chronoPompe1d.Restart();
                await ctx.PomperAsync();
                pompe1d = chronoPompe1d.ElapsedMilliseconds;
                DebrancherCompteurs194();
                bool retraitPompe1d = tagsPompe1d.Tags != null && !tagsPompe1d.Tags.Contains("alpha") && tagsPompe1d.Tags.Contains("beta");
                ctx.Journal($"PIEGE-UIA13-POMPE1 d invokeNonFocalise invoke={msInvokeSyncPompe1d} pompe1d={pompe1d} retraitOk={(retraitPompe1d ? 1 : 0)} {Compteurs194()}");
            }
            else
            {
                ctx.Journal("PIEGE-UIA13-POMPE1 d invokeNonFocalise=saute (bouton × alpha ou élément introuvable)");
            }
        }
        catch (Exception exPompe1d)
        {
            DebrancherCompteurs194();
            ctx.Journal($"PIEGE-UIA13-POMPE1 d EXCEPTION {exPompe1d.GetType().Name} : {exPompe1d.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        try
        {
            if (tagsPompe1d != null) ctx.Zone.Children.Remove(tagsPompe1d);
            await ctx.PomperAsync();
        }
        catch (Exception exPompe1dNettoyage)
        {
            ctx.Journal($"PIEGE-UIA13-POMPE1 d EXCEPTION nettoyage {exPompe1dNettoyage.GetType().Name} : {exPompe1dNettoyage.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        var compteursApresD194 = LireCompteursUia13();
        ctx.Journal($"PIEGE-UIA13-COMPTEURS d appels={compteursApresD194.appels - compteursAvantD194.appels} tentatives={compteursApresD194.tentatives - compteursAvantD194.tentatives} nouvelles={compteursApresD194.nouvelles - compteursAvantD194.nouvelles} sondes={compteursApresD194.sondes - compteursAvantD194.sondes} fastpath={compteursApresD194.fastpath - compteursAvantD194.fastpath}");
        // (e) Retrait par code sur le TagBox JUGÉ focalisé
        // (push 194) : même état de focus que le chemin
        // jugé (champ focalisé), aucun Invoke. gamma est
        // ajouté puis retiré : l'état jugé {beta} est
        // restauré, aucune assertion du segment jugé n'est
        // rejouée ni touchée.
        var compteursAvantE194 = LireCompteursUia13();
        try
        {
            tags.Tags?.Add("gamma");
            await ctx.PomperAsync();
            peerTags.SetFocus();
            await ctx.PomperAsync();
            if (elementTags != null)
            {
                BrancherCompteurs194(elementTags);
                var chronoPompe1e = System.Diagnostics.Stopwatch.StartNew();
                bool retraitPompe1e = tags.Tags != null && tags.Tags.Remove("gamma");
                long msRemoveSyncPompe1e = chronoPompe1e.ElapsedMilliseconds;
                chronoPompe1e.Restart();
                await ctx.PomperAsync();
                pompe1e = chronoPompe1e.ElapsedMilliseconds;
                DebrancherCompteurs194();
                ctx.Journal($"PIEGE-UIA13-POMPE1 e retraitCodeFocalise removeSync={msRemoveSyncPompe1e} pompe1e={pompe1e} retraitOk={(retraitPompe1e ? 1 : 0)} {Compteurs194()}");
            }
            else
            {
                ctx.Journal("PIEGE-UIA13-POMPE1 e retraitCodeFocalise=saute (élément jugé introuvable)");
            }
        }
        catch (Exception exPompe1e)
        {
            DebrancherCompteurs194();
            ctx.Journal($"PIEGE-UIA13-POMPE1 e EXCEPTION {exPompe1e.GetType().Name} : {exPompe1e.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        var compteursApresE194 = LireCompteursUia13();
        ctx.Journal($"PIEGE-UIA13-COMPTEURS e appels={compteursApresE194.appels - compteursAvantE194.appels} tentatives={compteursApresE194.tentatives - compteursAvantE194.tentatives} nouvelles={compteursApresE194.nouvelles - compteursAvantE194.nouvelles} sondes={compteursApresE194.sondes - compteursAvantE194.sondes} fastpath={compteursApresE194.fastpath - compteursAvantE194.fastpath}");
        // Réplica traversée client (push 194) : borne les
        // appels EstSelectionnableUIA pendant une traversée
        // FindFirst client complète (part runtimeClient de
        // L2 : si le core lit IsEnabled par nœud pendant
        // ses traversées, le delta appels le montre).
        try
        {
            var compteursAvantClient194 = LireCompteursUia13();
            var chronoClient194 = System.Diagnostics.Stopwatch.StartNew();
            int[]? ridClient194 = RuntimeClientIdentite("identite-2");
            long msClient194 = chronoClient194.ElapsedMilliseconds;
            var compteursApresClient194 = LireCompteursUia13();
            ctx.Journal($"PIEGE-UIA13-COMPTEURS client ms={msClient194} trouve={(ridClient194 != null ? 1 : 0)} appels={compteursApresClient194.appels - compteursAvantClient194.appels} tentatives={compteursApresClient194.tentatives - compteursAvantClient194.tentatives} nouvelles={compteursApresClient194.nouvelles - compteursAvantClient194.nouvelles} sondes={compteursApresClient194.sondes - compteursAvantClient194.sondes} fastpath={compteursApresClient194.fastpath - compteursAvantClient194.fastpath}");
        }
        catch (Exception exClient194)
        {
            ctx.Journal($"PIEGE-UIA13-COMPTEURS client EXCEPTION {exClient194.GetType().Name} : {exClient194.Message.Replace("\r", " ").Replace("\n", " ")} (verdict UIA-13 inchangé)");
        }
        // Lecture discriminante calculée (seuils ci-dessus,
        // aucun seuil appliqué au verdict).
        string lecturePompe1a = "indecis";
        string lecturePompe1b = "indecis";
        string lecturePompe1c = "indecis";
        long ecartPompe1a = pompe1a >= 0 ? msPompe1Invoke - pompe1a : -1;
        long chutePompe1c = pompe1c >= 0 ? msPompe1Invoke - pompe1c : -1;
        if (pompe1a >= 0 && msPompe1Invoke > 0)
        {
            if (ecartPompe1a > 300) lecturePompe1a = "invoke-specifique";
            else if (System.Math.Abs(ecartPompe1a) * 5 <= msPompe1Invoke) lecturePompe1a = "layout-evenement";
        }
        if (pompe1b >= 0)
        {
            if (pompe1b < 150 && msPompe1Invoke > 600) lecturePompe1b = "marche-arbre-evenement";
            else if (pompe1b >= 600) lecturePompe1b = "marche-5000-refutee";
        }
        if (pompe1c >= 0 && msPompe1Invoke > 0 && chutePompe1c * 2 > msPompe1Invoke)
            lecturePompe1c = "livraison-handler-dominante";
        else if (pompe1c >= 0)
            lecturePompe1c = "handler-non-dominant";
        ctx.Journal($"PIEGE-UIA13-POMPE1 lecture pompe1Jugee={msPompe1Invoke} pompe1a={pompe1a} ecartA={ecartPompe1a} lectureA={lecturePompe1a} pompe1b={pompe1b} lectureB={lecturePompe1b} pompe1c={pompe1c} chuteC={chutePompe1c} lectureC={lecturePompe1c}");
        string lecturePompe1d = "indecis";
        string lecturePompe1e = "indecis";
        if (pompe1d >= 0 && msPompe1Invoke > 0)
        {
            if (pompe1d >= msPompe1Invoke - 300) lecturePompe1d = "invoke-specifique";
            else if (pompe1a >= 0 && pompe1d <= pompe1a + 150) lecturePompe1d = "sous-arbre-focalise";
        }
        if (pompe1e >= 0 && msPompe1Invoke > 0)
        {
            if (pompe1e >= msPompe1Invoke - 300) lecturePompe1e = "sous-arbre-focalise";
            else if (pompe1a >= 0 && pompe1e <= pompe1a + 150) lecturePompe1e = "invoke-specifique";
        }
        ctx.Journal($"PIEGE-UIA13-POMPE1 lectureDE pompe1d={pompe1d} lectureD={lecturePompe1d} pompe1e={pompe1e} lectureE={lecturePompe1e}");
        chronoTemoinTotal.Stop();
        ctx.ExclureTempsJournalSeul(chronoTemoinTotal.ElapsedMilliseconds, "témoin natif UIA-13 A2");
        ctx.Journal($"PIEGE-UIA13-NATIF fin (fenêtre témoin fermée ; temps témoin {chronoTemoinTotal.ElapsedMilliseconds} ms exclu de la durée jugée ; plafond A2 3700 ms sur la durée jugée)");
        foreach (string phasePiege in phasesPiege) ctx.Journal($"PIEGE-UIA13 {phasePiege}");
        // Synthèse comptable UIA-13 (lot 265, journal-seul,
        // aucun verdict touché) : journal local Samuel
        // 2026-12-13 18 h 17, jugée 16 168 ms vs somme des
        // phases 12 307 ms. Les phases ci-dessus sont des
        // segments muraux du chronoPiege (elles incluent le
        // temps journal-seul exclu interne à invokeDelay :
        // pièges portes/contexte, et excluent le témoin
        // natif) ; la jugée du runner = murale totale du
        // scénario moins tout le temps exclu. Les quanta
        // Add/Remove du handler client (4 001 + 3 993 ms à
        // 18 h 17) sont DÉJÀ dans invokeDelay (handler
        // 4 003 ≈ addHandler, removeHandler dans le finally
        // avant MarquerPiege) : ne pas les additionner une
        // seconde fois à la somme des phases. Exclusion
        // Add/Remove non approuvée par Samuel : mesure et
        // lecture seulement, aucune exclusion ajoutée.
        long sommePhases13 = 0;
        foreach (long valeurPhase13 in valeursPiege.Values) sommePhases13 += valeurPhase13;
        long invokeDelay13 = valeursPiege.TryGetValue("invokeDelay", out long vInvokeDelay13) ? vInvokeDelay13 : -1;
        ctx.Journal($"PIEGE-UIA13-COMPTABILITE sommePhases={sommePhases13} invokeDelay={invokeDelay13} addHandler={msAddHandler13} removeHandler={msRemoveHandler13} quantaAddRemove={msAddHandler13 + Math.Max(msRemoveHandler13, 0)} invokeDelayHorsQuanta={(invokeDelay13 >= 0 ? invokeDelay13 - msAddHandler13 - Math.Max(msRemoveHandler13, 0) : -1)} (phases murales incluant exclus internes invokeDelay, témoin natif exclu des phases ; jugée runner = murale totale - exclu total ; quanta déjà dans invokeDelay, ne pas ré-additionner ; aucune exclusion Add/Remove appliquée)");
        ctx.Journal("Transverses équipe D : LabeledBy, SetFocus façades, Selection ComboBox, enfants composites OK");
    }
}

// =====================================================================
// UIA-15 — Balayage anomalies latentes (famille 1) : peers qui
// lèvent sur objet hostile, cousins non couverts par l'audit
// UIA (LabeledBy direct, AccessKey des peers restants, Cores
// d'items hérités, ScrollItem, Scroll NaN délégués, Expand
// désactivé, défilement ComboBox par item).
// =====================================================================
public sealed class UiaPeersHostilesCousins : ScenarioBase
{
    public override string Id => "UIA-15";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Peers hostiles (cousins) : LabeledBy, AccessKey, Cores d'items, ScrollItem, Scroll NaN";
    public override string Controle => "TextBoxCustom, NumericUpDownCustom, SliderCustom, ComboBoxCustom, ButtonCustom, ListBoxCustom, RichTextBoxCustom, PasswordBoxCustom, SearchBoxCustom, AutoCompleteBoxCustom";
    public override string Description =>
        "Une étiquette LabeledBy dont OnCreateAutomationPeer lève ne casse ni GetLabeledBy ni GetName ; " +
        "un handler AccessKeyPressed hostile ne casse pas GetAccessKey ; sur un item hostile, ScrollItem, " +
        "VirtualizedItem, les Cores hérités (bornes, point cliquable, focus, état) et SetFocus ne rendent " +
        "que des réponses UIA légitimes ; SetScrollPercent(NaN) lève ArgumentOutOfRange avec le bon " +
        "ParamName sur RichTextBox, ListBox et PasswordBox ; Expand sur champ désactivé lève " +
        "ElementNotEnabled ; ScrollIntoView d'un item ComboBox hostile ouvre sans exception Dispatcher.";

    // Élément étiquette hostile : son OnCreateAutomationPeer
    // lève — le GetLabeledByCore de base (CreatePeerForElement
    // sans garde) cassait la lecture directe de LabeledBy.
    private sealed class ElementEtiquetteHostile : FrameworkElement
    {
        protected override AutomationPeer OnCreateAutomationPeer()
            => throw new NotSupportedException("OnCreateAutomationPeer hostile");
    }

    // Item hostile : NotSupportedException (distincte des
    // InvalidOperationException UIA légitimes que les
    // gardes laissent passer) pour distinguer une fuite
    // hostile d'une réponse UIA normale.
    private sealed class ObjetHostileCousins
    {
        public override int GetHashCode() => throw new NotSupportedException("GetHashCode hostile");
        public override bool Equals(object? obj) => throw new NotSupportedException("Equals hostile");
        public override string ToString() => throw new NotSupportedException("ToString hostile");
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Lecture UIA qui ne doit jamais laisser passer
        // l'exception de l'objet hostile ; ElementNotAvailable
        // est une réponse légitime.
        void LireSansHostile(Func<object?> lecture, string quoi)
        {
            try { lecture(); }
            catch (NotSupportedException)
            {
                throw new AnomalieException($"{quoi} : exception de l'objet hostile vers le client UIA");
            }
            catch (ElementNotAvailableException)
            {
                // Réponse UIA légitime.
            }
        }

        // --- LabeledBy hostile : lecture directe + nom.
        var etiquette = new ElementEtiquetteHostile();
        var champTexte = new TextBoxCustom();
        var numerique = new NumericUpDownCustom { Value = 3 };
        var curseur = new SliderCustom { Minimum = 0, Maximum = 100, Value = 10 };
        var combo = new ComboBoxCustom { ItemsSource = new[] { "Rouge", "Vert" } };
        var bouton = new ButtonCustom { Content = "Valider" };
        foreach (FrameworkElement controle in new FrameworkElement[] { champTexte, numerique, curseur, combo, bouton })
        {
            AutomationProperties.SetLabeledBy(controle, etiquette);
            ctx.Zone.Children.Add(controle);
        }
        // Étiquette DÉTACHÉE (réalignement scénario) : dans
        // l'arbre vivant, la marche d'arbre du cadre
        // (UIElementAutomationPeer.iterate, fireAutomation-
        // Events) appelle OnCreateAutomationPeer de
        // l'étiquette sans garde — exception Dispatcher
        // qu'aucun code librairie ne peut empêcher (parité
        // native : tout contrôle natif étiqueté ainsi lève
        // pareil). Détachée, GetLabeledBy/GetName restent
        // exercés via EtiquetteGardee.
        await ctx.PomperAsync();
        foreach (FrameworkElement controle in new FrameworkElement[] { champTexte, numerique, curseur, combo, bouton })
        {
            AutomationPeer peer = UiaAide.PeerDe(controle);
            string nomControle = controle.GetType().Name;
            LireSansHostile(() => peer.GetLabeledBy(), $"{nomControle} : GetLabeledBy sur étiquette hostile");
            ctx.Verifier(peer.GetLabeledBy() == null,
                $"{nomControle} : GetLabeledBy devrait rendre null sur étiquette hostile");
            LireSansHostile(() => peer.GetName(), $"{nomControle} : GetName sur étiquette hostile");
        }

        // --- AccessKey hostile : handler AccessKeyPressed qui lève.
        foreach (FrameworkElement controle in new FrameworkElement[] { numerique, curseur })
        {
            string nomControle = controle.GetType().Name;
            System.Windows.Input.AccessKeyManager.Register("N", controle);
            System.Windows.Input.AccessKeyPressedEventHandler gestionnaireHostile =
                (s, e) => throw new NotSupportedException("AccessKeyPressed hostile");
            System.Windows.Input.AccessKeyManager.AddAccessKeyPressedHandler(controle, gestionnaireHostile);
            try
            {
                AutomationPeer peer = UiaAide.PeerDe(controle);
                LireSansHostile(() => peer.GetAccessKey(), $"{nomControle} : GetAccessKey sur handler hostile");
                ctx.VerifierEgal(string.Empty, peer.GetAccessKey(),
                    $"{nomControle} : GetAccessKey devrait retomber sur la valeur posée (vide)");
            }
            finally
            {
                System.Windows.Input.AccessKeyManager.RemoveAccessKeyPressedHandler(controle, gestionnaireHostile);
                System.Windows.Input.AccessKeyManager.Unregister("N", controle);
            }
        }

        // --- Item hostile : Cores hérités, ScrollItem, VirtualizedItem, SetFocus.
        var liste = new ListBoxCustom { Width = 260, Height = 120 };
        liste.Items.Add("Beta");
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.Items.Add(new ObjetHostileCousins());
        AutomationPeer peerListe = UiaAide.PeerDe(liste);
        // L'item hostile n'est pas réalisé (ajouté sans
        // pompage, virtualisation) : la voie UIA d'un item
        // virtualisé est ItemContainer.FindItemByProperty,
        // qui crée son peer virtuel ; GetChildren l'expose
        // ensuite (peer déjà créé par référence, renfort
        // round 5).
        var fournisseurHostile = UiaAide.MotifClient<IItemContainerProvider>(
                peerListe, PatternInterface.ItemContainer, "ListBox hostile ItemContainer")
            .FindItemByProperty(null, AutomationElementIdentifiers.NameProperty.Id, "");
        ctx.Verifier(fournisseurHostile != null,
            "ListBox hostile : FindItemByProperty (nom vide) ne trouve pas l'item hostile");
        // Stockage natif haché (round 2, run 0f2d321) :
        // le fournisseur rendu passe par StaticWrap ->
        // AddProxyToWeakRefStorage (hachage d'item). Le
        // RuntimeId et une 2e recherche exercent le même
        // chemin sans laisser passer l'exception hostile.
        LireSansHostile(() => fournisseurHostile!.GetPropertyValue(
            AutomationElementIdentifiers.RuntimeIdProperty.Id),
            "ListBox hostile : RuntimeId de l'item hostile");
        var conteneurCousins = UiaAide.MotifClient<IItemContainerProvider>(
            peerListe, PatternInterface.ItemContainer, "ListBox hostile ItemContainer (2e)");
        IRawElementProviderSimple? hostileBis = null;
        LireSansHostile(() => hostileBis = conteneurCousins.FindItemByProperty(
            null, AutomationElementIdentifiers.NameProperty.Id, ""),
            "ListBox hostile : 2e FindItemByProperty (nom vide)");
        ctx.Verifier(hostileBis != null,
            "ListBox hostile : 2e FindItemByProperty (nom vide) sans résultat");
        IRawElementProviderSimple? apresBis = null;
        LireSansHostile(() => apresBis = conteneurCousins.FindItemByProperty(
            hostileBis, AutomationElementIdentifiers.NameProperty.Id, "Beta"),
            "ListBox hostile : pagination après l'hostile");
        ctx.Verifier(apresBis == null,
            "ListBox hostile : pagination après l'hostile doit rendre null");
        // Parité native (UIA-11/15, run 87032df) : un item
        // virtualisé n'entre pas dans GetChildren tant que
        // son conteneur n'est pas réalisé
        // (ItemsControlAutomationPeer.GetChildrenCore itère
        // les conteneurs réalisés, sources WPF) — l'ancien
        // filet exigeait l'inclusion dès la création du
        // peer, qui rendait IsItemInAutomationTree faux
        // (cache calculé avant création) et faisait marcher
        // UpdateSubtree sur le peer hostile (Equals vers le
        // Dispatcher). La voie UIA d'un item virtualisé :
        // FindItemByProperty (ci-dessus), puis Realize.
        AutomationPeer? peerHostile = null;
        foreach (AutomationPeer enfant in peerListe.GetChildren())
        {
            LireSansHostile(() => enfant.GetName(), "ListBox hostile : GetName d'enfant");
            if (enfant.GetPattern(PatternInterface.SelectionItem) != null
                && enfant.GetPositionInSet() == 2)
                peerHostile = enfant;
        }
        ctx.Verifier(peerHostile == null,
            "ListBox hostile : peer virtualisé présent dans les enfants (parité native violée)");
        // Réalisation gardée par index : aucun Equals/
        // GetHashCode consommateur, l'item hostile se
        // réalise comme un item sain (le natif lève ici :
        // Realize de base passe par ContainerFromItem).
        var virtualise = (IVirtualizedItemProvider?)fournisseurHostile!.GetPatternProvider(
            VirtualizedItemPatternIdentifiers.Pattern.Id);
        ctx.Verifier(virtualise != null, "Item hostile : motif VirtualizedItem absent du fournisseur");
        ctx.Etape("UIA-15 : Realize de l'item hostile");
        LireSansHostile(() => { virtualise!.Realize(); return null; },
            "Item hostile : Realize gardé par index");
        await ctx.PomperAsync();
        foreach (AutomationPeer enfant in peerListe.GetChildren())
        {
            if (enfant.GetPattern(PatternInterface.SelectionItem) != null
                && enfant.GetPositionInSet() == 2)
                peerHostile = enfant;
        }
        ctx.Verifier(peerHostile != null,
            "ListBox hostile : peer de l'item hostile absent des enfants après Realize");
        LireSansHostile(() => peerHostile!.GetBoundingRectangle(), "Item hostile : GetBoundingRectangle");
        LireSansHostile(() => peerHostile!.GetClickablePoint(), "Item hostile : GetClickablePoint");
        LireSansHostile(() => peerHostile!.IsOffscreen(), "Item hostile : IsOffscreen");
        LireSansHostile(() => peerHostile!.HasKeyboardFocus(), "Item hostile : HasKeyboardFocus");
        LireSansHostile(() => peerHostile!.IsKeyboardFocusable(), "Item hostile : IsKeyboardFocusable");
        LireSansHostile(() => peerHostile!.IsEnabled(), "Item hostile : IsEnabled");
        LireSansHostile(() => peerHostile!.GetAcceleratorKey(), "Item hostile : GetAcceleratorKey");
        LireSansHostile(() => peerHostile!.GetOrientation(), "Item hostile : GetOrientation");
        LireSansHostile(() => peerHostile!.GetPattern(PatternInterface.SynchronizedInput),
            "Item hostile : GetPattern(SynchronizedInput)");
        var defilement = UiaAide.MotifClient<IScrollItemProvider>(
            peerHostile!, PatternInterface.ScrollItem, "Item hostile ScrollItem");
        LireSansHostile(() => { defilement.ScrollIntoView(); return null; },
            "Item hostile : ScrollIntoView gardé par index");
        try { peerHostile!.SetFocus(); }
        catch (InvalidOperationException) { /* légitime : SetFocus failed */ }
        catch (NotSupportedException)
        {
            throw new AnomalieException("Item hostile : SetFocus laisse passer l'exception hostile");
        }
        catch (ElementNotAvailableException)
        {
            throw new AnomalieException("Item hostile : SetFocus ElementNotAvailable après Realize");
        }
        ctx.Zone.Children.Remove(liste);
        await ctx.PomperAsync();

        // --- ComboBox : ScrollIntoView d'un item hostile (défilement par index).
        var comboHostile = new ComboBoxCustom
        {
            Width = 260,
            ItemsSource = new List<object> { "Beta", new ObjetHostileCousins() }
        };
        ctx.Zone.Children.Add(comboHostile);
        await ctx.PomperAsync();
        AutomationPeer peerComboHostile = UiaAide.PeerDe(comboHostile);
        AutomationPeer? itemComboHostile = null;
        foreach (AutomationPeer enfant in peerComboHostile.GetChildren())
            if (enfant.GetPattern(PatternInterface.SelectionItem) != null
                && enfant.GetPositionInSet() == 2)
                itemComboHostile = enfant;
        ctx.Verifier(itemComboHostile != null, "ComboBox hostile : peer virtuel de l'item hostile absent");
        var defilementCombo = UiaAide.MotifClient<IScrollItemProvider>(
            itemComboHostile!, PatternInterface.ScrollItem, "ComboBox item hostile ScrollItem");
        defilementCombo.ScrollIntoView();
        await ctx.PomperAsync();
        ctx.Verifier(comboHostile.IsDropDownOpen,
            "ComboBox hostile : ScrollIntoView n'a pas ouvert la liste");
        ctx.Zone.Children.Remove(comboHostile);
        await ctx.PomperAsync();

        // --- Scroll NaN : ParamName du contrat sur les Scroll délégués.
        var rtb = new RichTextBoxCustom
        {
            Width = 320, Height = 80,
            Text = string.Join(" ", Enumerable.Repeat("ligne de texte défilante", 60))
        };
        ctx.Zone.Children.Add(rtb);
        var listeLongue = new ListBoxCustom { Width = 260, Height = 100 };
        for (int i = 0; i < 30; i++) listeLongue.Items.Add($"Item {i}");
        ctx.Zone.Children.Add(listeLongue);
        var motDePasse = new PasswordBoxCustom { Width = 260 };
        ctx.Zone.Children.Add(motDePasse);
        await ctx.PomperAsync();
        foreach ((FrameworkElement controle, string nomControle) in new (FrameworkElement, string)[]
            { (rtb, "RichTextBox"), (listeLongue, "ListBox"), (motDePasse, "PasswordBox") })
        {
            var scroll = UiaAide.MotifClient<IScrollProvider>(
                UiaAide.PeerDe(controle), PatternInterface.Scroll, $"{nomControle} Scroll");
            var exH = UiaAide.ExigerLeveRetour<ArgumentOutOfRangeException>(
                () => scroll.SetScrollPercent(double.NaN, 0), $"{nomControle} : SetScrollPercent(NaN, 0)");
            ctx.VerifierEgal("horizontalPercent", exH.ParamName,
                $"{nomControle} : ParamName de SetScrollPercent(NaN, 0)");
            var exV = UiaAide.ExigerLeveRetour<ArgumentOutOfRangeException>(
                () => scroll.SetScrollPercent(0, double.NaN), $"{nomControle} : SetScrollPercent(0, NaN)");
            ctx.VerifierEgal("verticalPercent", exV.ParamName,
                $"{nomControle} : ParamName de SetScrollPercent(0, NaN)");
        }

        // --- Expand désactivé : ElementNotEnabled, liste fermée.
        var recherche = new SearchBoxCustom { IsEnabled = false, ItemsSource = new[] { "Alpha" } };
        var completion = new AutoCompleteBoxCustom { IsEnabled = false, ItemsSource = new[] { "Alpha" } };
        ctx.Zone.Children.Add(recherche);
        ctx.Zone.Children.Add(completion);
        await ctx.PomperAsync();
        var expansionRecherche = UiaAide.MotifClient<IExpandCollapseProvider>(
            UiaAide.PeerDe(recherche), PatternInterface.ExpandCollapse, "SearchBox désactivée");
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => expansionRecherche.Expand(),
            "SearchBox désactivée : Expand doit lever ElementNotEnabled");
        ctx.Verifier(!recherche.IsDropDownOpen, "SearchBox désactivée : la liste s'est ouverte");
        var expansionCompletion = UiaAide.MotifClient<IExpandCollapseProvider>(
            UiaAide.PeerDe(completion), PatternInterface.ExpandCollapse, "AutoCompleteBox désactivée");
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => expansionCompletion.Expand(),
            "AutoCompleteBox désactivée : Expand doit lever ElementNotEnabled");
        ctx.Verifier(!completion.IsDropDownOpen, "AutoCompleteBox désactivée : la liste s'est ouverte");

        ctx.Journal("Peers hostiles cousins : LabeledBy, AccessKey, Cores d'items, ScrollItem, Scroll NaN, Expand désactivé OK");
    }
}

// =====================================================================
// UIA-16 — Balayage anomalies latentes (famille 2) : SetValue UIA
// qui détruit un binding. Les peers de base TextBox/Slider
// posent par le setter CLR (SetValue) : un Binding TwoWay sur
// Text/Value mourait au premier SetValue d'un lecteur d'écran.
// =====================================================================
public sealed class UiaBindingsPreserves : ScenarioBase
{
    public override string Id => "UIA-16";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Bindings préservés : Value/RangeValue SetValue en SetCurrentValue";
    public override string Controle => "TextBoxCustom, SearchBoxCustom, AutoCompleteBoxCustom, SliderCustom";
    public override string Description =>
        "Un Binding TwoWay sur Text (TextBox, SearchBox, AutoCompleteBox) et sur Value (Slider) survit à " +
        "Value.SetValue / RangeValue.SetValue UIA : la source est mise à jour, puis un changement de source " +
        "se reflète encore dans le contrôle. Contrats de base conservés : null = ArgumentNullException, " +
        "désactivé = ElementNotEnabledException, hors bornes = ArgumentOutOfRangeException.";

    private sealed class SourceLiee : INotifyPropertyChanged
    {
        private string _texte = string.Empty;
        private double _valeur;

        public string Texte
        {
            get => _texte;
            set { _texte = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Texte))); }
        }

        public double Valeur
        {
            get => _valeur;
            set { _valeur = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Valeur))); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // --- Champs texte : TextBox, SearchBox, AutoCompleteBox.
        foreach (string nomControle in new[] { "TextBox", "SearchBox", "AutoCompleteBox" })
        {
            var source = new SourceLiee { Texte = "avant" };
            TextBox champ = nomControle switch
            {
                "SearchBox" => new SearchBoxCustom(),
                "AutoCompleteBox" => new AutoCompleteBoxCustom(),
                _ => new TextBoxCustom(),
            };
            BindingOperations.SetBinding(champ, TextBox.TextProperty, new Binding(nameof(SourceLiee.Texte))
            {
                Source = source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            });
            ctx.Zone.Children.Add(champ);
            await ctx.PomperAsync();
            ctx.VerifierEgal("avant", champ.Text, $"{nomControle} : texte initial du binding");
            var valeur = UiaAide.MotifClient<IValueProvider>(
                UiaAide.PeerDe(champ), PatternInterface.Value, $"{nomControle} Value");
            valeur.SetValue("apres");
            await ctx.PomperAsync();
            ctx.VerifierEgal("apres", source.Texte,
                $"{nomControle} : la source n'a pas reçu la valeur UIA (binding détruit par SetValue ?)");
            source.Texte = "encore";
            await ctx.PomperAsync();
            ctx.VerifierEgal("encore", champ.Text,
                $"{nomControle} : le binding ne reflète plus la source après SetValue UIA");
            ctx.Verifier(BindingOperations.GetBinding(champ, TextBox.TextProperty) != null,
                $"{nomControle} : le Binding sur Text a disparu après SetValue UIA");
            // Cast direct du peer (chemin des harnais) : la
            // ré-implémentation explicite d'IValueProvider
            // doit aussi poser en SetCurrentValue.
            var valeurCast = UiaAide.PeerDe(champ) as IValueProvider
                ?? throw new AnomalieException($"{nomControle} : peer sans IValueProvider en cast direct");
            valeurCast.SetValue("cast");
            await ctx.PomperAsync();
            ctx.VerifierEgal("cast", source.Texte,
                $"{nomControle} : SetValue en cast direct a détruit le binding");
            ctx.Zone.Children.Remove(champ);
            await ctx.PomperAsync();
        }

        // --- Contrats Value de base (TextBox).
        var champContrat = new TextBoxCustom { Text = "x" };
        ctx.Zone.Children.Add(champContrat);
        await ctx.PomperAsync();
        var valeurContrat = UiaAide.MotifClient<IValueProvider>(
            UiaAide.PeerDe(champContrat), PatternInterface.Value, "TextBox Value (contrats)");
        UiaAide.ExigerLeve<ArgumentNullException>(() => valeurContrat.SetValue(null!),
            "TextBox : SetValue(null) doit lever ArgumentNullException");
        champContrat.IsEnabled = false;
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => valeurContrat.SetValue("y"),
            "TextBox désactivé : SetValue doit lever ElementNotEnabled");
        champContrat.IsEnabled = true;
        champContrat.IsReadOnly = true;
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => valeurContrat.SetValue("y"),
            "TextBox lecture seule : SetValue doit lever ElementNotEnabled");
        ctx.Zone.Children.Remove(champContrat);

        // --- Slider : RangeValue TwoWay.
        var sourcePlage = new SourceLiee { Valeur = 10 };
        var curseur = new SliderCustom { Minimum = 0, Maximum = 100 };
        BindingOperations.SetBinding(curseur, Slider.ValueProperty, new Binding(nameof(SourceLiee.Valeur))
        {
            Source = sourcePlage,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });
        ctx.Zone.Children.Add(curseur);
        await ctx.PomperAsync();
        ctx.VerifierEgal(10.0, curseur.Value, "Slider : valeur initiale du binding");
        var plage = UiaAide.MotifClient<IRangeValueProvider>(
            UiaAide.PeerDe(curseur), PatternInterface.RangeValue, "Slider RangeValue");
        plage.SetValue(42);
        await ctx.PomperAsync();
        ctx.VerifierEgal(42.0, sourcePlage.Valeur,
            "Slider : la source n'a pas reçu la valeur UIA (binding détruit par SetValue ?)");
        sourcePlage.Valeur = 7;
        await ctx.PomperAsync();
        ctx.VerifierEgal(7.0, curseur.Value,
            "Slider : le binding ne reflète plus la source après SetValue UIA");
        ctx.Verifier(BindingOperations.GetBinding(curseur, Slider.ValueProperty) != null,
            "Slider : le Binding sur Value a disparu après SetValue UIA");
        UiaAide.ExigerLeve<ArgumentOutOfRangeException>(() => plage.SetValue(101),
            "Slider : SetValue hors bornes doit lever ArgumentOutOfRange");
        curseur.IsEnabled = false;
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotEnabledException>(() => plage.SetValue(50),
            "Slider désactivé : SetValue doit lever ElementNotEnabled");

        ctx.Journal("Bindings préservés : Value/RangeValue UIA en SetCurrentValue, contrats de base OK");
    }
}

// =====================================================================
// UIA-17 — Balayage anomalies latentes (famille 3) : enfants UIA
// manquants. La liste de suggestions SearchBox/AutoComplete
// (Popup) devient enfant du peer quand elle est ouverte ; les
// enfants internes de NumericUpDown/Pagination existent par la
// marche gardée ; le bouton du champ ComboBox rattache ses
// événements de focus au peer du ComboBox (EventsSource).
// =====================================================================
public sealed class UiaEnfantsComposites : ScenarioBase
{
    public override string Id => "UIA-17";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Enfants UIA : suggestions SearchBox/AutoComplete, Numeric/Pagination, EventsSource ComboBox";
    public override string Controle => "SearchBoxCustom, AutoCompleteBoxCustom, NumericUpDownCustom, PaginationCustom, ComboBoxCustom";
    public override string Description =>
        "Liste de suggestions ouverte = enfant List du peer avec ses items nommés (SearchBox, " +
        "AutoCompleteBox) ; NumericUpDown expose son champ Edit et ses deux boutons ± ; Pagination " +
        "expose ses boutons de page ; le peer du bouton du champ ComboBox porte EventsSource = peer " +
        "du ComboBox (focus annoncé avec nom et valeur).";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // --- SearchBox : suggestions ouvertes en enfants.
        var recherche = new SearchBoxCustom
        {
            Width = 300,
            ItemsSource = new[] { "Alpha", "Alpine", "Beta" },
        };
        ctx.Zone.Children.Add(recherche);
        await ctx.PomperAsync();
        recherche.Text = "Alp";
        await ctx.PomperAsync();
        var expansionRecherche = UiaAide.MotifClient<IExpandCollapseProvider>(
            UiaAide.PeerDe(recherche), PatternInterface.ExpandCollapse, "SearchBox");
        expansionRecherche.Expand();
        await ctx.PomperAsync();
        ctx.Verifier(recherche.IsDropDownOpen, "SearchBox : liste non ouverte après Expand");
        AutomationPeer? listeRecherche = null;
        foreach (AutomationPeer enfant in UiaAide.PeerDe(recherche).GetChildren())
            if (enfant.GetAutomationControlType() == AutomationControlType.List) listeRecherche = enfant;
        ctx.Verifier(listeRecherche != null,
            "SearchBox : la liste de suggestions ouverte n'est pas un enfant UIA du champ");
        var nomsRecherche = new List<string>();
        foreach (AutomationPeer item in listeRecherche!.GetChildren())
            nomsRecherche.Add(item.GetName());
        ctx.Verifier(nomsRecherche.Contains("Alpha") && nomsRecherche.Contains("Alpine"),
            $"SearchBox : items de suggestion absents ou sans nom [{string.Join(", ", nomsRecherche)}]");
        ctx.Verifier(!nomsRecherche.Contains("Beta"),
            "SearchBox : Beta (filtré) présent dans les suggestions");
        expansionRecherche.Collapse();
        await ctx.PomperAsync();

        // --- AutoCompleteBox : même filet.
        var completion = new AutoCompleteBoxCustom
        {
            Width = 300,
            ItemsSource = new[] { "Alpha", "Alpine", "Beta" },
        };
        ctx.Zone.Children.Add(completion);
        await ctx.PomperAsync();
        completion.Text = "Alp";
        await ctx.PomperAsync();
        var expansionCompletion = UiaAide.MotifClient<IExpandCollapseProvider>(
            UiaAide.PeerDe(completion), PatternInterface.ExpandCollapse, "AutoCompleteBox");
        expansionCompletion.Expand();
        await ctx.PomperAsync();
        ctx.Verifier(completion.IsDropDownOpen, "AutoCompleteBox : liste non ouverte après Expand");
        AutomationPeer? listeCompletion = null;
        foreach (AutomationPeer enfant in UiaAide.PeerDe(completion).GetChildren())
            if (enfant.GetAutomationControlType() == AutomationControlType.List) listeCompletion = enfant;
        ctx.Verifier(listeCompletion != null,
            "AutoCompleteBox : la liste de suggestions ouverte n'est pas un enfant UIA du champ");
        var nomsCompletion = new List<string>();
        foreach (AutomationPeer item in listeCompletion!.GetChildren())
            nomsCompletion.Add(item.GetName());
        ctx.Verifier(nomsCompletion.Contains("Alpha") && nomsCompletion.Contains("Alpine"),
            $"AutoCompleteBox : items de suggestion absents ou sans nom [{string.Join(", ", nomsCompletion)}]");
        expansionCompletion.Collapse();
        await ctx.PomperAsync();

        // --- NumericUpDown : champ + boutons ± en enfants.
        var numerique = new NumericUpDownCustom { Value = 5 };
        ctx.Zone.Children.Add(numerique);
        await ctx.PomperAsync();
        int champsNumerique = 0;
        int boutonsNumerique = 0;
        foreach (AutomationPeer enfant in UiaAide.PeerDe(numerique).GetChildren())
        {
            if (enfant.GetAutomationControlType() == AutomationControlType.Edit) champsNumerique++;
            if (enfant.GetAutomationControlType() == AutomationControlType.Button
                && enfant.GetPattern(PatternInterface.Invoke) != null) boutonsNumerique++;
        }
        ctx.VerifierEgal(1, champsNumerique, "NumericUpDown : champ Edit absent des enfants UIA");
        ctx.VerifierEgal(2, boutonsNumerique, "NumericUpDown : boutons ± absents des enfants UIA");

        // --- Pagination : boutons de page en enfants.
        var pagination = new PaginationCustom { TotalPages = 10, CurrentPage = 3 };
        ctx.Zone.Children.Add(pagination);
        await ctx.PomperAsync();
        int boutonsPagination = 0;
        foreach (AutomationPeer enfant in UiaAide.PeerDe(pagination).GetChildren())
            if (enfant.GetAutomationControlType() == AutomationControlType.Button) boutonsPagination++;
        ctx.Verifier(boutonsPagination >= 3,
            $"Pagination : boutons de page absents des enfants UIA ({boutonsPagination})");

        // --- ComboBox : EventsSource du bouton du champ.
        var combo = new ComboBoxCustom { ItemsSource = new[] { "Rouge", "Vert" }, SelectedIndex = 1 };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        combo.ApplyTemplate();
        AutomationPeer peerCombo = UiaAide.PeerDe(combo);
        _ = peerCombo.GetChildren(); // le branchement EventsSource se fait dans GetChildrenCore
        var boutonChamp = combo.Template.FindName("PART_FieldButton", combo) as Button;
        ctx.Verifier(boutonChamp != null, "ComboBox : PART_FieldButton introuvable");
        AutomationPeer peerBouton = UiaAide.PeerDe(boutonChamp!);
        ctx.Verifier(ReferenceEquals(peerBouton.EventsSource, peerCombo),
            "ComboBox : le bouton du champ ne rattache pas ses événements au peer du ComboBox");

        ctx.Journal("Enfants composites : suggestions, Numeric/Pagination, EventsSource ComboBox OK");
    }
}

// =====================================================================
// UIA-18 — Balayage anomalies latentes (famille 4) : noms UIA
// vides des boutons internes (Numeric ±, curseurs ColorPicker,
// pastilles RangeSlider, bouton Parcourir à contenu image,
// bouton du champ ComboBox, X TextBox et × TagBox rafraîchis
// au changement de langue).
// =====================================================================
public sealed class UiaNomsBoutonsInternes : ScenarioBase
{
    public override string Id => "UIA-18";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Noms UIA des boutons internes : ±, curseurs, pastilles, Parcourir, champs";
    public override string Controle => "NumericUpDownCustom, ColorPickerCustom, RangeSliderCustom, FilePickerCustom, ComboBoxCustom, TextBoxCustom, TagBoxCustom";
    public override string Description =>
        "Boutons ± nommés en français puis en anglais après bascule de Language ; curseurs R/V/B du " +
        "ColorPicker nommés par canal et bouton du champ nommé « Choisir une couleur » puis par le Name " +
        "posé ; pastilles RangeSlider nommées dans la langue courante ; bouton Parcourir à contenu Image " +
        "nommé, contenu texte nommé par son contenu ; bouton du champ ComboBox nommé par la sélection " +
        "puis par le Name posé ; X TextBox et × TagBox suivent la langue.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        static System.Windows.Markup.XmlLanguage Langue(string etiquette)
            => System.Windows.Markup.XmlLanguage.GetLanguage(etiquette);

        List<string> NomsEnfants(AutomationPeer peer, AutomationControlType type)
        {
            var noms = new List<string>();
            foreach (AutomationPeer enfant in peer.GetChildren())
                if (enfant.GetAutomationControlType() == type) noms.Add(enfant.GetName());
            return noms;
        }

        // --- NumericUpDown : ± FR puis EN.
        var numerique = new NumericUpDownCustom { Value = 5, Language = Langue("fr-FR") };
        ctx.Zone.Children.Add(numerique);
        await ctx.PomperAsync();
        var nomsFr = NomsEnfants(UiaAide.PeerDe(numerique), AutomationControlType.Button);
        ctx.Verifier(nomsFr.Contains("Augmenter la valeur") && nomsFr.Contains("Diminuer la valeur"),
            $"NumericUpDown : boutons ± sans nom français [{string.Join(", ", nomsFr)}]");
        numerique.Language = Langue("en-US");
        await ctx.PomperAsync();
        var nomsEn = NomsEnfants(UiaAide.PeerDe(numerique), AutomationControlType.Button);
        ctx.Verifier(nomsEn.Contains("Increase value") && nomsEn.Contains("Decrease value"),
            $"NumericUpDown : boutons ± non renommés en anglais [{string.Join(", ", nomsEn)}]");

        // --- ColorPicker : curseurs par canal + bouton du champ.
        var picker = new ColorPickerCustom { Language = Langue("fr-FR") };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        var expansionPicker = UiaAide.MotifClient<IExpandCollapseProvider>(
            UiaAide.PeerDe(picker), PatternInterface.ExpandCollapse, "ColorPicker");
        expansionPicker.Expand();
        await ctx.PomperAsync();
        var nomsCurseurs = NomsEnfants(UiaAide.PeerDe(picker), AutomationControlType.Slider);
        ctx.VerifierEgal(3, nomsCurseurs.Count, "ColorPicker : curseurs de canal absents des enfants");
        ctx.Verifier(nomsCurseurs.Contains("Canal rouge") && nomsCurseurs.Contains("Canal vert")
                && nomsCurseurs.Contains("Canal bleu"),
            $"ColorPicker : curseurs sans nom de canal [{string.Join(", ", nomsCurseurs)}]");
        var nomsBoutonsPicker = NomsEnfants(UiaAide.PeerDe(picker), AutomationControlType.Button);
        ctx.Verifier(nomsBoutonsPicker.Contains("Choisir une couleur"),
            $"ColorPicker : bouton du champ sans nom de repli [{string.Join(", ", nomsBoutonsPicker)}]");
        AutomationProperties.SetName(picker, "Couleur du fond");
        await ctx.PomperAsync();
        nomsBoutonsPicker = NomsEnfants(UiaAide.PeerDe(picker), AutomationControlType.Button);
        ctx.Verifier(nomsBoutonsPicker.Contains("Couleur du fond"),
            $"ColorPicker : le Name posé ne remplace pas le repli du bouton du champ [{string.Join(", ", nomsBoutonsPicker)}]");
        expansionPicker.Collapse();
        await ctx.PomperAsync();

        // --- RangeSlider : pastilles FR puis EN.
        var plage = new RangeSliderCustom
        {
            Minimum = 0, Maximum = 100, LowerValue = 20, UpperValue = 80, Language = Langue("fr-FR"),
        };
        ctx.Zone.Children.Add(plage);
        await ctx.PomperAsync();
        plage.ApplyTemplate();
        var pouceBas = plage.Template.FindName("PART_LowerThumb", plage) as FrameworkElement;
        var pouceHaut = plage.Template.FindName("PART_UpperThumb", plage) as FrameworkElement;
        ctx.Verifier(pouceBas != null && pouceHaut != null, "RangeSlider : pastilles introuvables");
        ctx.VerifierEgal("Borne basse", UiaAide.PeerDe(pouceBas!).GetName(), "RangeSlider : nom pastille basse (fr)");
        ctx.VerifierEgal("Borne haute", UiaAide.PeerDe(pouceHaut!).GetName(), "RangeSlider : nom pastille haute (fr)");
        plage.Language = Langue("en-US");
        await ctx.PomperAsync();
        ctx.VerifierEgal("Lower bound", UiaAide.PeerDe(pouceBas!).GetName(), "RangeSlider : nom pastille basse (en)");
        ctx.VerifierEgal("Upper bound", UiaAide.PeerDe(pouceHaut!).GetName(), "RangeSlider : nom pastille haute (en)");

        // --- FilePicker : contenu Image nommé, contenu texte par son contenu.
        var fichier = new FilePickerCustom { Language = Langue("fr-FR"), ButtonContent = new Image() };
        ctx.Zone.Children.Add(fichier);
        await ctx.PomperAsync();
        var nomsFichier = NomsEnfants(UiaAide.PeerDe(fichier), AutomationControlType.Button);
        ctx.Verifier(nomsFichier.Contains("Parcourir…"),
            $"FilePicker : bouton Parcourir (contenu Image) sans nom [{string.Join(", ", nomsFichier)}]");
        fichier.ButtonContent = "Ouvrir le fichier";
        await ctx.PomperAsync();
        nomsFichier = NomsEnfants(UiaAide.PeerDe(fichier), AutomationControlType.Button);
        ctx.Verifier(nomsFichier.Contains("Ouvrir le fichier"),
            $"FilePicker : bouton à contenu texte non nommé par son contenu [{string.Join(", ", nomsFichier)}]");

        // --- ComboBox : bouton du champ nommé par la sélection, puis par le Name.
        var combo = new ComboBoxCustom { ItemsSource = new[] { "Rouge", "Vert" }, SelectedIndex = 1 };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        combo.ApplyTemplate();
        var boutonChamp = combo.Template.FindName("PART_FieldButton", combo) as Button;
        ctx.Verifier(boutonChamp != null, "ComboBox : PART_FieldButton introuvable");
        ctx.VerifierEgal("Vert", UiaAide.PeerDe(boutonChamp!).GetName(),
            "ComboBox : bouton du champ sans nom de repli (sélection)");
        AutomationProperties.SetName(combo, "Choix de couleur");
        await ctx.PomperAsync();
        ctx.VerifierEgal("Choix de couleur", UiaAide.PeerDe(boutonChamp!).GetName(),
            "ComboBox : le Name posé ne remplace pas le repli du bouton du champ");

        // --- TextBox : X suit la langue.
        var champ = new TextBoxCustom { Text = "abc", Language = Langue("fr-FR") };
        ctx.Zone.Children.Add(champ);
        await ctx.PomperAsync();
        var nomsChamp = NomsEnfants(UiaAide.PeerDe(champ), AutomationControlType.Button);
        ctx.Verifier(nomsChamp.Contains("Effacer le texte"),
            $"TextBox : bouton X sans nom français [{string.Join(", ", nomsChamp)}]");
        champ.Language = Langue("en-US");
        await ctx.PomperAsync();
        nomsChamp = NomsEnfants(UiaAide.PeerDe(champ), AutomationControlType.Button);
        ctx.Verifier(nomsChamp.Contains("Clear text"),
            $"TextBox : bouton X non renommé en anglais [{string.Join(", ", nomsChamp)}]");

        // --- TagBox : × suit la langue.
        var tags = new TagBoxCustom { Language = Langue("fr-FR") };
        tags.Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "alpha" };
        ctx.Zone.Children.Add(tags);
        await ctx.PomperAsync();
        var nomsTags = NomsEnfants(UiaAide.PeerDe(tags), AutomationControlType.Button);
        ctx.Verifier(nomsTags.Exists(n => n.Contains("alpha") && n.StartsWith("Retirer")),
            $"TagBox : bouton × sans libellé français [{string.Join(", ", nomsTags)}]");
        tags.Language = Langue("en-US");
        await ctx.PomperAsync();
        nomsTags = NomsEnfants(UiaAide.PeerDe(tags), AutomationControlType.Button);
        ctx.Verifier(nomsTags.Exists(n => n.Contains("alpha") && n.StartsWith("Remove")),
            $"TagBox : bouton × non renommé en anglais [{string.Join(", ", nomsTags)}]");

        ctx.Journal("Noms boutons internes : ±, curseurs, pastilles, Parcourir, champs, X/× bilingues OK");
    }
}

// =====================================================================
// UIA-19 — Badge point : événement ItemStatus au changement de langue
// (re-vérification adverse 2026-12-06)
// =====================================================================
public sealed class UiaBadgeLangue : ScenarioBase
{
    public override string Id => "UIA-19";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Badge point : événement ItemStatus quand la langue change";
    public override string Controle => "RichTextBoxCustom, ColorPickerCustom, FilePickerCustom";
    public override string Description =>
        "Re-vérification adverse 2026-12-06 (décision 19). Le mot annoncé du badge point dépend de la " +
        "langue (Badge_Dot) : changer UiLanguage (RichTextBox, ColorPicker, FilePicker) ou la Language " +
        "héritée (RichTextBox) doit lever l'événement UIA ItemStatus chez le client attaché, sinon un " +
        "lecteur d'écran garde l'ancien mot en cache. Badge texte (non point) : aucun événement au " +
        "changement de langue (le mot annoncé ne change pas). Chemin client réel (AutomationElement + " +
        "AddAutomationPropertyChangedEventHandler).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Plafond absolu documenté (audit plafonds
    // 2026-12-07) : coût dominant mesuré = chemin client
    // UIA réel (AutomationElement + événements ItemStatus
    // sur 3 contrôles, bascules de langue) ; durées OK
    // 2 237-2 836 ms (3 runs OK sur 18-31, les autres
    // Gel de la famille famine). Plafond 30 000 = filet
    // anti-gel du chemin client externe (latence hors
    // processus), pas un coût librairie ; resserrement à
    // décider sur runs OK répétés.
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
        // Budget d'attente bornée sur compteur partagé
        // par les phases ItemStatus (lot 263).
        var budgetAttente19 = new PiegePortesUia.BudgetAttenteUia();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        async Task<AutomationElement?> ElementAsync(string automationId)
        {
            await ctx.PomperAsync();
            return AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, automationId));
        }
        static string StatutActuel(AutomationElement element)
            => element.GetCurrentPropertyValue(AutomationElement.ItemStatusProperty) as string ?? "";

        // --- RichTextBox : UiLanguage fr -> de, badge point.
        var rtb = new RichTextBoxCustom { Width = 420, Height = 140, UiLanguage = "fr", BadgeText = "" };
        AutomationProperties.SetAutomationId(rtb, "UIA19-RTB");
        ctx.Zone.Children.Add(rtb);
        AutomationElement? elementRtb = await ElementAsync("UIA19-RTB");
        ctx.Verifier(elementRtb != null, "RichTextBox : AutomationElement introuvable");
        Exiger(StatutActuel(elementRtb!) == "notification",
            $"RichTextBox fr : ItemStatus « {StatutActuel(elementRtb!)} », attendu « notification »");
        int evRtb = 0;
        var enrContexteRtb = new PiegePortesUia.EnregistreurContexteUia();
        AutomationPropertyChangedEventHandler gestionnaireRtb = (s, e) =>
        {
            enrContexteRtb.Noter(e);
            if (e.Property == AutomationElement.ItemStatusProperty) evRtb++;
        };
        Automation.AddAutomationPropertyChangedEventHandler(elementRtb!, TreeScope.Element,
            gestionnaireRtb, AutomationElement.ItemStatusProperty);
        // Piège PIEGE-PORTES (journal-seul) par contrôle.
        PiegePortesUia.JournaliserSeuils(ctx, "UIA-19");
        var portesAbonnementRtb = PiegePortesUia.Lire(ctx, "UIA19-RTB", "abonnement", rtb, elementRtb);
        try
        {
            long mutationTickRtb = Environment.TickCount64;
            rtb.UiLanguage = "de";
            var portesLeveeRtb = PiegePortesUia.Lire(ctx, "UIA19-RTB", "apresMutation", rtb, elementRtb);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            // Attente bornée sur compteur (lot 263) :
            // fenêtre fixe inchangée, borne 15 s depuis
            // la mutation, latence journalisée.
            await PiegePortesUia.AttendreCompteurUiaAsync(ctx, "UIA19-RTB",
                mutationTickRtb, budgetAttente19,
                () => evRtb >= 1,
                () => $"ItemStatus={evRtb}",
                stabilisationExacte: false);
            Exiger(evRtb >= 1,
                $"RichTextBox fr->de : {evRtb} événement(s) ItemStatus, attendu >= 1 (client attaché garde l'ancien mot)");
            // Piège PIEGE-CONTEXTE-UIA (lot 262, journal-seul) :
            // handler gardé pour les phases jugées suivantes
            // (badge texte, Language), compteur jugé restauré.
            int evRtbJugeContexte = evRtb;
            await PiegePortesUia.PiegeContexteUiaAsync(ctx, "UIA19-RTB",
                elementRtb, rtb,
                AutomationElement.ItemStatusProperty, "notification", "Benachrichtigung",
                enrContexteRtb, mutationTickRtb,
                evRtbJugeContexte, evRtbJugeContexte < 1,
                () => evRtb,
                () => { evRtb = evRtbJugeContexte; },
                gestionnaireRtb,
                new[] { AutomationElement.ItemStatusProperty },
                async () =>
                {
                    long tickAge = Environment.TickCount64;
                    rtb.UiLanguage = "fr";
                    await ctx.PomperAsync();
                    await System.Threading.Tasks.Task.Delay(250);
                    await ctx.PomperAsync();
                    rtb.UiLanguage = "de";
                    await ctx.PomperAsync();
                    return tickAge;
                },
                retraitDefinitifSiDeficient: false);
            Exiger(StatutActuel(elementRtb!) == "Benachrichtigung",
                $"RichTextBox de : ItemStatus « {StatutActuel(elementRtb!)} », attendu « Benachrichtigung »");
            var portesPompesRtb = PiegePortesUia.Lire(ctx, "UIA19-RTB", "apresPompes", rtb, elementRtb);
            var chronoPortesRtb = System.Diagnostics.Stopwatch.StartNew();
            int evRtbJuge = evRtb;
            FrameworkElementAutomationPeer.FromElement(rtb)?.InvalidatePeer();
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int evInvalRtb = evRtb - evRtbJuge;
            int avant2Rtb = evRtb;
            rtb.UiLanguage = "fr";
            var portesLevee2Rtb = PiegePortesUia.Lire(ctx, "UIA19-RTB", "apresMutation2", rtb, elementRtb);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int ev2Rtb = evRtb - avant2Rtb;
            int avant3Rtb = evRtb;
            rtb.UiLanguage = "de";
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int ev3Rtb = evRtb - avant3Rtb;
            ctx.Journal($"PIEGE-PORTES UIA19-RTB mutation2 de->fr={ev2Rtb} mutation3 fr->de={ev3Rtb}");
            PiegePortesUia.JournaliserVerdict(ctx, "UIA19-RTB", portesAbonnementRtb.Listener, portesLeveeRtb,
                evRtbJuge, evInvalRtb, ev2Rtb + ev3Rtb, "ItemStatus");
            evRtb = evRtbJuge;
            chronoPortesRtb.Stop();
            ctx.ExclureTempsJournalSeul(chronoPortesRtb.ElapsedMilliseconds
                + portesAbonnementRtb.DureeMs + portesLeveeRtb.DureeMs
                + portesPompesRtb.DureeMs + portesLevee2Rtb.DureeMs, "piège PIEGE-PORTES UIA19-RTB");

            // Badge texte : la langue ne change pas le mot annoncé.
            rtb.BadgeText = "3";
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int avantTexte = evRtb;
            rtb.UiLanguage = "fr";
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            Exiger(evRtb == avantTexte,
                $"RichTextBox badge texte de->fr : {evRtb - avantTexte} événement(s) ItemStatus, attendu 0 (le mot « 3 » ne dépend pas de la langue)");

            // Language héritée (UiLanguage vide = suit Language).
            rtb.BadgeText = "";
            rtb.UiLanguage = "";
            rtb.Language = System.Windows.Markup.XmlLanguage.GetLanguage("fr");
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int avantLangue = evRtb;
            var portesAbonnementLangue = PiegePortesUia.Lire(ctx, "UIA19-RTB-LANGUE", "abonnement", rtb, elementRtb);
            long mutationTickLangue = Environment.TickCount64;
            rtb.Language = System.Windows.Markup.XmlLanguage.GetLanguage("es");
            var portesLeveeLangue = PiegePortesUia.Lire(ctx, "UIA19-RTB-LANGUE", "apresMutation", rtb, elementRtb);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            await PiegePortesUia.AttendreCompteurUiaAsync(ctx, "UIA19-RTB-LANGUE",
                mutationTickLangue, budgetAttente19,
                () => evRtb > avantLangue,
                () => $"deltaItemStatus={evRtb - avantLangue}",
                stabilisationExacte: false);
            Exiger(evRtb > avantLangue,
                $"RichTextBox Language fr->es : {evRtb - avantLangue} événement(s) ItemStatus, attendu >= 1");
            Exiger(StatutActuel(elementRtb!) == "notificación",
                $"RichTextBox es : ItemStatus « {StatutActuel(elementRtb!)} », attendu « notificación »");
            var portesPompesLangue = PiegePortesUia.Lire(ctx, "UIA19-RTB-LANGUE", "apresPompes", rtb, elementRtb);
            var chronoPortesLangue = System.Diagnostics.Stopwatch.StartNew();
            int evLangueJuge = evRtb - avantLangue;
            int evRtbAvantPiegeLangue = evRtb;
            FrameworkElementAutomationPeer.FromElement(rtb)?.InvalidatePeer();
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int evInvalLangue = evRtb - evRtbAvantPiegeLangue;
            int avant2Langue = evRtb;
            rtb.Language = System.Windows.Markup.XmlLanguage.GetLanguage("fr");
            var portesLevee2Langue = PiegePortesUia.Lire(ctx, "UIA19-RTB-LANGUE", "apresMutation2", rtb, elementRtb);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int ev2Langue = evRtb - avant2Langue;
            int avant3Langue = evRtb;
            rtb.Language = System.Windows.Markup.XmlLanguage.GetLanguage("es");
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int ev3Langue = evRtb - avant3Langue;
            ctx.Journal($"PIEGE-PORTES UIA19-RTB-LANGUE mutation2 es->fr={ev2Langue} mutation3 fr->es={ev3Langue}");
            PiegePortesUia.JournaliserVerdict(ctx, "UIA19-RTB-LANGUE", portesAbonnementLangue.Listener, portesLeveeLangue,
                evLangueJuge, evInvalLangue, ev2Langue + ev3Langue, "ItemStatus");
            evRtb = evRtbAvantPiegeLangue;
            chronoPortesLangue.Stop();
            ctx.ExclureTempsJournalSeul(chronoPortesLangue.ElapsedMilliseconds
                + portesAbonnementLangue.DureeMs + portesLeveeLangue.DureeMs
                + portesPompesLangue.DureeMs + portesLevee2Langue.DureeMs, "piège PIEGE-PORTES UIA19-RTB-LANGUE");
        }
        finally
        {
            Automation.RemoveAutomationPropertyChangedEventHandler(elementRtb!, gestionnaireRtb);
        }
        ctx.Zone.Children.Remove(rtb);
        ChronoAudit("RichTextBox langue badge");
        // Piège PIEGE-LIVRAISON-UIA (push 259, journal-seul,
        // temps exclu) : 4 bras de livraison ItemStatus sur
        // un contrôle dédié, après les mutations jugées de
        // la phase RTB — aucun compteur jugé touché.
        await PiegePortesUia.PiegeLivraisonUiaAsync(ctx);

        // --- ColorPicker : UiLanguage fr -> de, badge point.
        var couleur = new ColorPickerCustom { UiLanguage = "fr", BadgeText = "" };
        AutomationProperties.SetAutomationId(couleur, "UIA19-COULEUR");
        ctx.Zone.Children.Add(couleur);
        AutomationElement? elementCouleur = await ElementAsync("UIA19-COULEUR");
        ctx.Verifier(elementCouleur != null, "ColorPicker : AutomationElement introuvable");
        int evCouleur = 0;
        AutomationPropertyChangedEventHandler gestionnaireCouleur = (s, e) =>
        {
            if (e.Property == AutomationElement.ItemStatusProperty) evCouleur++;
        };
        Automation.AddAutomationPropertyChangedEventHandler(elementCouleur!, TreeScope.Element,
            gestionnaireCouleur, AutomationElement.ItemStatusProperty);
        var portesAbonnementCouleur = PiegePortesUia.Lire(ctx, "UIA19-COULEUR", "abonnement", couleur, elementCouleur);
        try
        {
            long mutationTickCouleur = Environment.TickCount64;
            couleur.UiLanguage = "de";
            var portesLeveeCouleur = PiegePortesUia.Lire(ctx, "UIA19-COULEUR", "apresMutation", couleur, elementCouleur);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            await PiegePortesUia.AttendreCompteurUiaAsync(ctx, "UIA19-COULEUR",
                mutationTickCouleur, budgetAttente19,
                () => evCouleur >= 1,
                () => $"ItemStatus={evCouleur}",
                stabilisationExacte: false);
            Exiger(evCouleur >= 1,
                $"ColorPicker fr->de : {evCouleur} événement(s) ItemStatus, attendu >= 1");
            Exiger(StatutActuel(elementCouleur!) == "Benachrichtigung",
                $"ColorPicker de : ItemStatus « {StatutActuel(elementCouleur!)} », attendu « Benachrichtigung »");
            var portesPompesCouleur = PiegePortesUia.Lire(ctx, "UIA19-COULEUR", "apresPompes", couleur, elementCouleur);
            var chronoPortesCouleur = System.Diagnostics.Stopwatch.StartNew();
            int evCouleurJuge = evCouleur;
            FrameworkElementAutomationPeer.FromElement(couleur)?.InvalidatePeer();
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int evInvalCouleur = evCouleur - evCouleurJuge;
            int avant2Couleur = evCouleur;
            couleur.UiLanguage = "fr";
            var portesLevee2Couleur = PiegePortesUia.Lire(ctx, "UIA19-COULEUR", "apresMutation2", couleur, elementCouleur);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int ev2Couleur = evCouleur - avant2Couleur;
            int avant3Couleur = evCouleur;
            couleur.UiLanguage = "de";
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int ev3Couleur = evCouleur - avant3Couleur;
            ctx.Journal($"PIEGE-PORTES UIA19-COULEUR mutation2 de->fr={ev2Couleur} mutation3 fr->de={ev3Couleur}");
            PiegePortesUia.JournaliserVerdict(ctx, "UIA19-COULEUR", portesAbonnementCouleur.Listener, portesLeveeCouleur,
                evCouleurJuge, evInvalCouleur, ev2Couleur + ev3Couleur, "ItemStatus");
            evCouleur = evCouleurJuge;
            chronoPortesCouleur.Stop();
            ctx.ExclureTempsJournalSeul(chronoPortesCouleur.ElapsedMilliseconds
                + portesAbonnementCouleur.DureeMs + portesLeveeCouleur.DureeMs
                + portesPompesCouleur.DureeMs + portesLevee2Couleur.DureeMs, "piège PIEGE-PORTES UIA19-COULEUR");
        }
        finally
        {
            Automation.RemoveAutomationPropertyChangedEventHandler(elementCouleur!, gestionnaireCouleur);
        }
        ctx.Zone.Children.Remove(couleur);
        ChronoAudit("ColorPicker langue badge");

        // --- FilePicker : UiLanguage fr -> de, badge point.
        var fichier = new FilePickerCustom { UiLanguage = "fr", BadgeText = "" };
        AutomationProperties.SetAutomationId(fichier, "UIA19-FICHIER");
        ctx.Zone.Children.Add(fichier);
        AutomationElement? elementFichier = await ElementAsync("UIA19-FICHIER");
        ctx.Verifier(elementFichier != null, "FilePicker : AutomationElement introuvable");
        int evFichier = 0;
        AutomationPropertyChangedEventHandler gestionnaireFichier = (s, e) =>
        {
            if (e.Property == AutomationElement.ItemStatusProperty) evFichier++;
        };
        Automation.AddAutomationPropertyChangedEventHandler(elementFichier!, TreeScope.Element,
            gestionnaireFichier, AutomationElement.ItemStatusProperty);
        var portesAbonnementFichier = PiegePortesUia.Lire(ctx, "UIA19-FICHIER", "abonnement", fichier, elementFichier);
        try
        {
            long mutationTickFichier = Environment.TickCount64;
            fichier.UiLanguage = "de";
            var portesLeveeFichier = PiegePortesUia.Lire(ctx, "UIA19-FICHIER", "apresMutation", fichier, elementFichier);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            await PiegePortesUia.AttendreCompteurUiaAsync(ctx, "UIA19-FICHIER",
                mutationTickFichier, budgetAttente19,
                () => evFichier >= 1,
                () => $"ItemStatus={evFichier}",
                stabilisationExacte: false);
            Exiger(evFichier >= 1,
                $"FilePicker fr->de : {evFichier} événement(s) ItemStatus, attendu >= 1");
            Exiger(StatutActuel(elementFichier!) == "Benachrichtigung",
                $"FilePicker de : ItemStatus « {StatutActuel(elementFichier!)} », attendu « Benachrichtigung »");
            var portesPompesFichier = PiegePortesUia.Lire(ctx, "UIA19-FICHIER", "apresPompes", fichier, elementFichier);
            var chronoPortesFichier = System.Diagnostics.Stopwatch.StartNew();
            int evFichierJuge = evFichier;
            FrameworkElementAutomationPeer.FromElement(fichier)?.InvalidatePeer();
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int evInvalFichier = evFichier - evFichierJuge;
            int avant2Fichier = evFichier;
            fichier.UiLanguage = "fr";
            var portesLevee2Fichier = PiegePortesUia.Lire(ctx, "UIA19-FICHIER", "apresMutation2", fichier, elementFichier);
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int ev2Fichier = evFichier - avant2Fichier;
            int avant3Fichier = evFichier;
            fichier.UiLanguage = "de";
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int ev3Fichier = evFichier - avant3Fichier;
            ctx.Journal($"PIEGE-PORTES UIA19-FICHIER mutation2 de->fr={ev2Fichier} mutation3 fr->de={ev3Fichier}");
            PiegePortesUia.JournaliserVerdict(ctx, "UIA19-FICHIER", portesAbonnementFichier.Listener, portesLeveeFichier,
                evFichierJuge, evInvalFichier, ev2Fichier + ev3Fichier, "ItemStatus");
            evFichier = evFichierJuge;
            chronoPortesFichier.Stop();
            ctx.ExclureTempsJournalSeul(chronoPortesFichier.ElapsedMilliseconds
                + portesAbonnementFichier.DureeMs + portesLeveeFichier.DureeMs
                + portesPompesFichier.DureeMs + portesLevee2Fichier.DureeMs, "piège PIEGE-PORTES UIA19-FICHIER");
        }
        finally
        {
            Automation.RemoveAutomationPropertyChangedEventHandler(elementFichier!, gestionnaireFichier);
        }
        ctx.Zone.Children.Remove(fichier);
        ChronoAudit("FilePicker langue badge");

        ctx.Verifier(fautes.Count == 0, string.Join(" ; ", fautes));
    }
}
