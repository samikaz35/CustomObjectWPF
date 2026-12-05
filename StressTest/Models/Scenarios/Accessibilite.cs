using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Controls;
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
        expansionCombo.Expand();
        await ctx.PomperAsync();
        ctx.Verifier(combo.IsDropDownOpen, "ComboBox : menu non ouvert après Expand()");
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
        ctx.Verifier(enfantsRtb != null
            && enfantsRtb.All(e => e.GetClassName() != "RichTextBox"),
            "RichTextBox : un RichTextBox interne paraît comme enfant UIA (Document imbriqué)");
        ctx.Verifier(enfantsRtb!.Any(e => e.GetAutomationControlType() == AutomationControlType.Hyperlink),
            "RichTextBox : lien du document absent des enfants UIA promus");
        var enfantsPlage = texte.DocumentRange!.GetChildren();
        ctx.Verifier(enfantsPlage != null && enfantsPlage.Length > 0,
            "RichTextBox : DocumentRange.GetChildren vide malgré un lien");
        var fournisseurLien = enfantsPlage!.First(f =>
            (int)f.GetPropertyValue(AutomationElementIdentifiers.ControlTypeProperty.Id)
                == ControlType.Hyperlink.Id);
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
        var fournisseurEtranger = texteAutre.DocumentRange!.GetChildren()!.First(f =>
            (int)f.GetPropertyValue(AutomationElementIdentifiers.ControlTypeProperty.Id)
                == ControlType.Hyperlink.Id);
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
        ctx.Verifier(enfantsApercu != null && enfantsApercu.Any(f =>
            (int)f.GetPropertyValue(AutomationElementIdentifiers.ControlTypeProperty.Id)
                == ControlType.Hyperlink.Id),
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
            rtb.MarkdownPreview = false;
            await ctx.PomperAsync();
        }
        finally
        {
            Automation.RemoveAutomationEventHandler(
                TextPattern.TextChangedEvent, elementUia!, gestionnaireTexte);
        }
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
        int evValeur = 0, evNom = 0, evLectureSeule = 0;
        AutomationPropertyChangedEventHandler gestionnaire = (s, e) =>
        {
            if (e.Property == ValuePattern.ValueProperty) evValeur++;
            else if (e.Property == AutomationElement.NameProperty) evNom++;
            else if (e.Property == RangeValuePattern.IsReadOnlyProperty) evLectureSeule++;
        };
        Automation.AddAutomationPropertyChangedEventHandler(elementNumerique!, TreeScope.Element,
            gestionnaire, ValuePattern.ValueProperty, AutomationElement.NameProperty,
            RangeValuePattern.IsReadOnlyProperty);
        try
        {
            numerique.Value = 33;
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            ctx.Journal($"NumericUpDown : événements Value={evValeur}, Name={evNom} après Value = 33");
            ctx.Verifier(evValeur >= 1, "NumericUpDown : aucun événement Value UIA après changement en code");
            ctx.Verifier(evNom >= 1, "NumericUpDown : aucun événement Name UIA (le nom par défaut porte la valeur)");
            numerique.IsEnabled = false;
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            ctx.Verifier(evLectureSeule >= 1, "NumericUpDown : aucun événement IsReadOnly UIA après désactivation");
            numerique.IsEnabled = true;
        }
        finally
        {
            Automation.RemoveAutomationPropertyChangedEventHandler(elementNumerique!, gestionnaire);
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
        int evTags = 0;
        AutomationPropertyChangedEventHandler gestionnaireTags = (s, e) =>
        {
            if (e.Property == ValuePattern.ValueProperty) evTags++;
        };
        Automation.AddAutomationPropertyChangedEventHandler(elementTags!, TreeScope.Element,
            gestionnaireTags, ValuePattern.ValueProperty);
        try
        {
            valeurTags.SetValue("alpha, beta, gamma");
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            ctx.Journal($"TagBox : événements Value après SetValue de 3 tags : {evTags}");
            ctx.VerifierEgal(1, evTags, "TagBox : SetValue devrait lever exactement un événement Value");
            ctx.Verifier(valeurTags.Value.Contains("beta"), $"TagBox Value après SetValue : [{valeurTags.Value}]");
        }
        finally
        {
            Automation.RemoveAutomationPropertyChangedEventHandler(elementTags!, gestionnaireTags);
        }

        // --- ComboBox : la liste ouverte expose un enfant
        // Selection ; Expand UIA préserve un Binding TwoWay.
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
        foreach (AutomationPeer enfant in peerCombo.GetChildren())
            if (enfant.GetPattern(PatternInterface.Selection) != null) enfantSelection = true;
        ctx.Verifier(enfantSelection, "ComboBox ouvert : aucun enfant UIA avec le motif Selection");
        source.Ouvert = false;
        await ctx.PomperAsync();
        ctx.Verifier(!combo.IsDropDownOpen, "ComboBox : le Binding IsDropDownOpen est mort après Expand UIA");
        var valeurCombo = UiaAide.MotifClient<IValueProvider>(peerCombo, PatternInterface.Value, "ComboBox");
        valeurCombo.SetValue("poire");
        await ctx.PomperAsync();
        ctx.VerifierEgal("Poire", combo.SelectedItem as string, "ComboBox SetValue insensible à la casse");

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
        "GetSelection, FindItemByProperty et les lectures de propriétés ne lèvent pas.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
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
        foreach (AutomationPeer enfant in peerListe.GetChildren())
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

        // --- DisplayMemberPath : le nom UIA est le texte affiché.
        var listeObjets = new ListBoxCustom { Width = 260, Height = 120, DisplayMemberPath = nameof(ObjetNomme.Nom) };
        listeObjets.Items.Add(new ObjetNomme { Nom = "Zulu" });
        ctx.Zone.Children.Add(listeObjets);
        await ctx.PomperAsync();
        AutomationPeer? peerObjet = null;
        foreach (AutomationPeer enfant in UiaAide.PeerDe(listeObjets).GetChildren())
            if (enfant.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider) peerObjet = enfant;
        ctx.Verifier(peerObjet != null, "ListBox DisplayMemberPath : peer d'item absent");
        ctx.VerifierEgal("Zulu", peerObjet!.GetName(),
            "ListBox DisplayMemberPath : nom UIA != texte affiché (nom de type annoncé)");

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
        foreach (AutomationPeer enfant in peerOnglets.GetChildren())
            if (enfant.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider) peersOnglets.Add(enfant);
        ctx.VerifierEgal(2, peersOnglets.Count, "TabControl : peers d'onglets");
        ctx.VerifierEgal("Fichier", peersOnglets[0].GetName(), "TabControl : nom d'onglet sans marqueur d'accès");
        var ongletDeux = UiaAide.MotifClient<ISelectionItemProvider>(peersOnglets[1], PatternInterface.SelectionItem, "Onglet Deux");
        ongletDeux.Select();
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, onglets.SelectedIndex, "TabControl : SelectedIndex après Select UIA");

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
        foreach (AutomationPeer enfant in peerHostile.GetChildren())
            if (enfant.GetName() == "Beta") peerBetaHostile = enfant;
        ctx.Verifier(peerBetaHostile != null, "ListBox hostile : peer Beta absent des enfants");
        ctx.VerifierEgal(1, peerBetaHostile!.GetPositionInSet(), "ListBox hostile : PositionInSet de Beta");
        ctx.VerifierEgal(2, peerBetaHostile.GetSizeOfSet(), "ListBox hostile : SizeOfSet");
        ctx.Zone.Children.Remove(listeHostile);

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
        int ongletsExposes = 0;
        foreach (AutomationPeer enfant in peerOngletsHostiles.GetChildren())
            if (enfant.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider) ongletsExposes++;
        ctx.VerifierEgal(2, ongletsExposes,
            "TabControl hostile : GetChildren doit exposer l'onglet sain et l'hostile sans lever");
        ctx.Zone.Children.Remove(ongletsHostiles);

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
        foreach (AutomationPeer enfant in peerSuggestions.GetChildren())
            if (enfant.GetName() == "Beta") peerBetaSuggestion = enfant;
        ctx.Verifier(peerBetaSuggestion != null,
            "Suggestions hostiles : GetChildren doit exposer Beta sans lever");
        expansionHostile.Collapse();
        ctx.Zone.Children.Remove(rechercheHostile);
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
}

// =====================================================================
// UIA-12 — Expander / Card / Divider / ScrollViewer / Toast /
// Segmented : noms, focus, défilement, péremption (équipe B)
// =====================================================================
public sealed class UiaStructurels : ScenarioBase
{
    public override string Id => "UIA-12";
    public override string Groupe => "Accessibilité";
    public override string Titre => "Expander, Card, Divider, ScrollViewer, Toast, Segmented : structure UIA";
    public override string Controle => "ExpanderCustom, CardCustom, DividerCustom, ScrollViewerCustom, ToastCustom, SegmentedControlCustom";
    public override string Description =>
        "Expander nommé par son Header (pas son Content), bouton d'en-tête nommé et focalisable par SetFocus, " +
        "Binding OneWay sur IsExpanded survivant à Expand UIA, direction Up ; Card nommée par Title ; Divider " +
        "nommé par Text avec Orientation ; ScrollViewer SetScrollPercent bornes/NaN et Scroll ; Toast fermé " +
        "hors vue Control, LiveSetting Off/Assertive respectés, X nommé ; Segmented PositionInSet, enfants " +
        "sans badge, peer périmé ElementNotAvailable après reconstruction.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // --- Expander : nom Header, bouton nommé, focus, Binding OneWay.
        var expander = new ExpanderCustom { Header = "Détails", Content = new TextBlock { Text = "Contenu" } };
        ctx.Zone.Children.Add(expander);
        await ctx.PomperAsync();
        AutomationPeer peerExpander = UiaAide.PeerDe(expander);
        ctx.VerifierEgal("Détails", peerExpander.GetName(),
            "Expander : nom UIA != Header (nommé par le Content ?)");
        AutomationPeer? peerBoutonEnTete = null;
        foreach (AutomationPeer enfant in peerExpander.GetChildren())
            if (enfant.GetAutomationControlType() == AutomationControlType.Button) peerBoutonEnTete = enfant;
        ctx.Verifier(peerBoutonEnTete != null, "Expander : bouton d'en-tête absent des enfants UIA");
        ctx.VerifierEgal("Détails", peerBoutonEnTete!.GetName(), "Expander : bouton d'en-tête sans nom UIA");
        peerExpander.SetFocus();
        await ctx.PomperAsync();
        ctx.Verifier(peerExpander.HasKeyboardFocus(), "Expander : HasKeyboardFocus faux après SetFocus UIA");

        var source = new SourceOuverture();
        BindingOperations.SetBinding(expander, ExpanderCustom.IsExpandedProperty,
            new Binding(nameof(SourceOuverture.Ouvert)) { Source = source, Mode = BindingMode.OneWay });
        await ctx.PomperAsync();
        var expansion = UiaAide.MotifClient<IExpandCollapseProvider>(peerExpander, PatternInterface.ExpandCollapse, "Expander");
        expansion.Expand();
        await ctx.PomperAsync();
        ctx.Verifier(expander.IsExpanded, "Expander : IsExpanded faux après Expand UIA");
        // La source vaut déjà false : la reposer à false ne
        // lève aucun PropertyChanged, donc aucun push — le
        // scénario d'origine exigeait l'impossible (round 5,
        // UIA-12 ; la librairie pose en SetCurrentValue, le
        // Binding est intact). On bascule la source pour
        // prouver que le Binding pilote toujours.
        source.Ouvert = true;
        await ctx.PomperAsync();
        source.Ouvert = false;
        await ctx.PomperAsync();
        ctx.Verifier(!expander.IsExpanded,
            "Expander : le Binding OneWay ne pilote plus IsExpanded (Expand UIA l'a détruit)");
        expander.ExpandDirection = CustomObjectWPF.Model.ExpandDirection.Up;
        expansion.Expand();
        await ctx.PomperAsync();
        ctx.VerifierEgal(ExpandCollapseState.Expanded, expansion.ExpandCollapseState,
            "Expander Up : état Expanded après Expand UIA");
        expansion.Collapse();
        await ctx.PomperAsync();

        // --- Card : nom = Title, pas Content.
        var carte = new CardCustom { Title = "Options", Content = "Contenu carte" };
        ctx.Zone.Children.Add(carte);
        await ctx.PomperAsync();
        ctx.VerifierEgal("Options", UiaAide.PeerDe(carte).GetName(),
            "Card : nom UIA != Title (nommée par le Content ?)");

        // --- Divider : nom Text + Orientation.
        var separateur = new DividerCustom { Text = "OU", Orientation = Orientation.Vertical };
        ctx.Zone.Children.Add(separateur);
        await ctx.PomperAsync();
        AutomationPeer peerSeparateur = UiaAide.PeerDe(separateur);
        ctx.VerifierEgal(AutomationControlType.Separator, peerSeparateur.GetAutomationControlType(),
            "Divider : type UIA != Separator");
        ctx.VerifierEgal("OU", peerSeparateur.GetName(), "Divider : nom UIA != Text");
        ctx.VerifierEgal(AutomationOrientation.Vertical, peerSeparateur.GetOrientation(),
            "Divider : Orientation UIA != Vertical");

        // --- ScrollViewer : Scroll + SetScrollPercent bornes/NaN.
        var panneau = new StackPanel();
        for (int i = 0; i < 20; i++) panneau.Children.Add(new TextBlock { Text = $"Ligne {i}", Height = 30 });
        var defileur = new ScrollViewerCustom { Width = 260, Height = 100, Content = panneau };
        ctx.Zone.Children.Add(defileur);
        await ctx.PomperAsync();
        var defilement = UiaAide.MotifClient<IScrollProvider>(UiaAide.PeerDe(defileur), PatternInterface.Scroll, "ScrollViewer");
        ctx.Verifier(defilement.VerticallyScrollable, "ScrollViewer : VerticallyScrollable faux");
        defilement.SetScrollPercent(ScrollPatternIdentifiers.NoScroll, 50);
        await ctx.PomperAsync();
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
        await ctx.PomperAsync();
        ctx.Verifier(defileur.VerticalOffset > avantScroll, "ScrollViewer : Scroll(LargeIncrement) sans effet");
        defileur.IsEnabled = false;
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotEnabledException>(
            () => defilement.SetScrollPercent(ScrollPatternIdentifiers.NoScroll, 10),
            "ScrollViewer désactivé : SetScrollPercent doit lever ElementNotEnabled");
        defileur.IsEnabled = true;

        // --- Toast : fermé hors vue Control, LiveSetting, X nommé.
        var toast = new ToastCustom { Title = "Info", Message = "Message" };
        ctx.Zone.Children.Add(toast);
        await ctx.PomperAsync();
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
        await ctx.PomperAsync();
        ctx.Verifier(peerToast.IsControlElement(), "Toast ouvert : pas élément de contrôle UIA");
        AutomationPeer? peerX = null;
        foreach (AutomationPeer enfant in peerToast.GetChildren())
            if (enfant.GetPattern(PatternInterface.Invoke) is IInvokeProvider) peerX = enfant;
        ctx.Verifier(peerX != null, "Toast : bouton X absent des enfants UIA");
        ctx.Verifier(!string.IsNullOrEmpty(peerX!.GetName()) && peerX.GetName() != "✕",
            $"Toast : bouton X nommé par son glyphe [{peerX.GetName()}]");
        toast.IsOpen = false;
        await ctx.PomperAsync();

        // --- Segmented : positions, enfants sans badge, péremption.
        var segmente = new SegmentedControlCustom { Width = 320, BadgeText = "3" };
        segmente.ItemsSource = new List<string> { "Alpha", "Beta", "Gamma" };
        ctx.Zone.Children.Add(segmente);
        await ctx.PomperAsync();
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
        await ctx.PomperAsync();
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => itemBeta.Select(),
            "Segmented : Select sur peer périmé doit lever ElementNotAvailable");
        UiaAide.ExigerLeve<ElementNotAvailableException>(() => { _ = itemBeta.IsSelected; },
            "Segmented : IsSelected sur peer périmé doit lever ElementNotAvailable");
        ctx.VerifierEgal(2, peerSegmente.GetChildren().Count, "Segmented : enfants après reconstruction");
        ctx.Journal("Expander/Card/Divider/ScrollViewer/Toast/Segmented : structure UIA OK");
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
    public override string Description =>
        "LabeledBy prime sur le nom par défaut (NumericUpDown) ; SetFocus UIA aboutit sans lever " +
        "sur NumericUpDown, TagBox, FilePicker, RichTextBox et un segment (HasKeyboardFocus vrai) ; " +
        "ComboBox fermé : Selection par le chemin client, peers d'items par index (doublons " +
        "distingués), Select/Invoke/ScrollIntoView ; FilePicker expose son bouton Parcourir " +
        "(Invoke présent, non invoqué : dialogue modal), TagBox son champ et ses boutons × nommés ; " +
        "RichTextBox n'expose pas un second Document enfant ; ProgressBar/Circular non focalisables.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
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
        var elementTags = AutomationElement.RootElement.FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty, "UIA13-TAGS"));
        ctx.Verifier(elementTags != null, "TagBox : élément UIA introuvable par AutomationId");
        int evenementsValeur = 0;
        AutomationPropertyChangedEventHandler gestionnaireValeur = (s, e) =>
        {
            if (e.Property.Id == ValuePattern.ValueProperty.Id) evenementsValeur++;
        };
        Automation.AddAutomationPropertyChangedEventHandler(
            elementTags!, TreeScope.Element, gestionnaireValeur, ValuePattern.ValueProperty);
        try
        {
            var invocationAlpha = UiaAide.MotifClient<IInvokeProvider>(
                boutonAlpha!, PatternInterface.Invoke, "TagBox bouton × alpha");
            invocationAlpha.Invoke();
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            ctx.Verifier(tags.Tags != null && !tags.Tags.Contains("alpha") && tags.Tags.Contains("beta"),
                "TagBox : Invoke du × alpha n'a pas retiré alpha seul");
            ctx.VerifierEgal(1, evenementsValeur,
                "TagBox : événement Value UIA en double ou absent après retrait d'un tag");
        }
        finally
        {
            Automation.RemoveAutomationPropertyChangedEventHandler(elementTags!, gestionnaireValeur);
        }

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

        ctx.Journal("Transverses équipe D : LabeledBy, SetFocus façades, Selection ComboBox, enfants composites OK");
    }
}
