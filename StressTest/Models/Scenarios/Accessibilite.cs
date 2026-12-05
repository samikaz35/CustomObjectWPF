using System.Windows;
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
        var plage = UiaAide.Motif<IRangeValueProvider>(peer, "NumericUpDown");
        ctx.VerifierEgal(0.0, plage.Minimum, "NumericUpDown Minimum");
        ctx.VerifierEgal(100.0, plage.Maximum, "NumericUpDown Maximum");
        ctx.VerifierEgal(10.0, plage.Value, "NumericUpDown Value initiale");
        ctx.Verifier(!plage.IsReadOnly, "NumericUpDown : IsReadOnly devrait être faux");

        plage.SetValue(42);
        await ctx.PomperAsync();
        ctx.VerifierEgal(42.0, controle.Value, "NumericUpDown après RangeValue.SetValue(42)");

        var valeur = UiaAide.Motif<IValueProvider>(peer, "NumericUpDown");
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
        var plage = UiaAide.Motif<IRangeValueProvider>(peer, "Rating");
        ctx.VerifierEgal(0.0, plage.Minimum, "Rating Minimum");
        ctx.VerifierEgal(5.0, plage.Maximum, "Rating Maximum");
        ctx.VerifierEgal(2.0, plage.Value, "Rating Value initiale");

        plage.SetValue(4);
        await ctx.PomperAsync();
        ctx.VerifierEgal(4.0, controle.Value, "Rating après RangeValue.SetValue(4)");

        var valeur = UiaAide.Motif<IValueProvider>(peer, "Rating");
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

        var plageBarre = UiaAide.Motif<IRangeValueProvider>(UiaAide.PeerDe(barre), "ProgressBar");
        ctx.VerifierEgal(200.0, plageBarre.Maximum, "ProgressBar Maximum");
        ctx.VerifierEgal(50.0, plageBarre.Value, "ProgressBar Value");
        ctx.Verifier(plageBarre.IsReadOnly, "ProgressBar : IsReadOnly devrait être vrai");
        UiaAide.ExigerLeve<InvalidOperationException>(() => plageBarre.SetValue(80),
            "ProgressBar SetValue en lecture seule");
        ctx.VerifierEgal(50.0, barre.Value, "ProgressBar inchangée après SetValue refusé");

        var plageCirculaire = UiaAide.Motif<IRangeValueProvider>(UiaAide.PeerDe(circulaire), "CircularProgressBar");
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
        var plage = UiaAide.Motif<IRangeValueProvider>(peer, "RangeSlider");
        ctx.VerifierEgal(20.0, plage.Value, "RangeSlider RangeValue = borne basse");
        plage.SetValue(30);
        await ctx.PomperAsync();
        ctx.VerifierEgal(30.0, controle.LowerValue, "RangeSlider après RangeValue.SetValue(30)");

        var valeur = UiaAide.Motif<IValueProvider>(peer, "RangeSlider");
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
        var plage = UiaAide.Motif<IRangeValueProvider>(peer, "Pagination");
        ctx.VerifierEgal(1.0, plage.Minimum, "Pagination Minimum");
        ctx.VerifierEgal(10.0, plage.Maximum, "Pagination Maximum");
        ctx.VerifierEgal(3.0, plage.Value, "Pagination page courante");

        plage.SetValue(5);
        await ctx.PomperAsync();
        ctx.VerifierEgal(5, controle.CurrentPage, "Pagination après RangeValue.SetValue(5)");

        var valeur = UiaAide.Motif<IValueProvider>(peer, "Pagination");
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
        "Value sur chemin et tags ; champs mot de passe IsPassword avec valeur toujours vide ; Expander Expand/Collapse ; RichTextBox Document avec motif Text.";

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
    }
}
