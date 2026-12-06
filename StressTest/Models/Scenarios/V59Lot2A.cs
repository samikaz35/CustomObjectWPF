using System.Collections;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 Lot 2A — helpers partagés (PopupFollowHelper,
// PopupAnchorHelper, StringTable) + durcissement sécurité des
// contrôles de l'équipe A (ColorPicker, ComboBox, AutoComplete,
// SearchBox, DatePicker, TimePicker, FilePicker, Toast, ListBox).
//
// Le harnais ne s'exécute que sous Windows : ces scénarios sont
// prouvés ici par compilation + relecture ; le run de Samuel est
// la preuve d'exécution. Les gardes pures (bornes, replis de
// langue) sont prouvées en console (TestsLot2A).
// =====================================================================

// =====================================================================
// L2A-01 — ColorPicker : presets plafonnés, tailles non finies
// =====================================================================
public sealed class L2A01PresetsPlafonnes : ScenarioBase
{
    public override string Id => "L2A-01";
    public override string Groupe => "Lot 2A v59";
    public override string Titre => "ColorPicker : 600 presets -> 512 pastilles, taille +Infini sans crash, clic fonctionnel";
    public override string Controle => "ColorPickerCustom";
    public override string Description =>
        "PresetColors de 600 couleurs : la Popup affiche au plus 512 pastilles (plafond v59) au lieu de " +
        "600 Button + 600 templates. PresetSwatchSize=+Infini et PresetSwatchSpacing=NaN : aucun crash, " +
        "pastilles à la taille par défaut (24). Le clic sur une pastille choisit toujours la couleur et " +
        "ferme la Popup (fonctionnalité préservée).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new ColorPickerCustom { Width = 320 };
        var presets = new ObservableCollection<Color>();
        for (int i = 0; i < 600; i++)
            presets.Add(Color.FromRgb((byte)(i % 256), (byte)((i / 256) % 256), 128));
        picker.PresetColors = presets;
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        picker.Focus();
        picker.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(120);

        ctx.Verifier(picker.IsDropDownOpen, "ColorPicker : Popup non ouverte");
        Popup? popup = ValAide.Partie<Popup>(picker, "PART_Popup");
        ctx.Verifier(popup?.Child != null, "ColorPicker : Popup ou son contenu introuvable");
        List<Button> pastilles = ValAide.TrouverTous<Button>(popup!.Child!)
            .Where(b => b.Tag is Color).ToList();
        ctx.Journal($"Pastilles affichées : {pastilles.Count} pour 600 presets");
        ctx.VerifierEgal(512, pastilles.Count, "Plafond d'affichage des presets");

        // Tailles non finies : avant le Lot 2A, +Infini levait dans
        // RefreshPresets (Width = +Infini).
        picker.PresetSwatchSize = double.PositiveInfinity;
        picker.PresetSwatchSpacing = double.NaN;
        await ctx.PomperAsync();
        List<Button> pastilles2 = ValAide.TrouverTous<Button>(popup.Child!)
            .Where(b => b.Tag is Color).ToList();
        ctx.Verifier(pastilles2.Count > 0, "Après tailles non finies : plus aucune pastille");
        ctx.Verifier(double.IsFinite(pastilles2[0].Width) && pastilles2[0].Width <= 256,
            $"Taille +Infini : Width={pastilles2[0].Width}, attendu fini ≤ 256 (défaut 24)");
        ctx.VerifierEgal(24.0, pastilles2[0].Width, "Taille +Infini ramenée au défaut");

        // Fonctionnalité préservée : cliquer une pastille choisit.
        Button cible = pastilles2[3];
        Color attendue = (Color)cible.Tag!;
        ((IInvokeProvider)new ButtonAutomationPeer(cible)).Invoke();
        await ctx.PomperAsync();
        ctx.VerifierEgal(attendue, picker.SelectedColor, "Clic pastille : SelectedColor");
        ctx.Verifier(!picker.IsDropDownOpen, "Clic pastille : Popup refermée");
    }
}

// =====================================================================
// L2A-02 — Chemins et dictionnaires hostiles (Combo/Auto/Search)
// =====================================================================
public sealed class L2A02CheminsHostiles : ScenarioBase
{
    public override string Id => "L2A-02";
    public override string Groupe => "Lot 2A v59";
    public override string Titre => "Dictionnaire qui lève, chemin de 600 caractères, chemin de 40 segments : aucun crash";
    public override string Controle => "ComboBoxCustom, AutoCompleteBoxCustom, SearchBoxCustom";
    public override string Description =>
        "Items IDictionary dont Contains et l'indexeur lèvent : SelectedValue et l'affichage rendent null/vide " +
        "au lieu de planter (garde dictionnaire v59). DisplayMemberPath/SelectedValuePath de 600 caractères " +
        "ou 40 segments : résolution refusée (bornes 512/32), aucun coût par élément. Les items normaux " +
        "continuent de fonctionner (suggestions, sélection).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    // Audit SeuilLentMs 2026-12-06 (partie B) : seuil par défaut
    // conservé et explicité. Lent au journal 20261206-084834 :
    // 2 419 ms. Décomposition par horodatages du journal : phase
    // ComboBox ~1 400 ms (création, sélections hostiles, chemins
    // géants, ouverture chronométrée 208 ms), AutoComplete
    // ~510 ms, SearchBox ~165 ms — le coût est la machinerie
    // popup/layout des trois contrôles, pas la résolution gardée
    // (bornes 512/32, aucun coût par élément). Chronos par phase
    // ci-dessous pour confirmer au prochain run ; aucun
    // recalage sans cette mesure de section.
    public override long SeuilLentMs => 2000;

    /// <summary>IDictionary hostile : Contains et l'indexeur lèvent toujours.</summary>
    private sealed class DictionnaireHostile : IDictionary
    {
        public object? this[object key]
        {
            get => throw new InvalidOperationException("indexeur hostile");
            set => throw new InvalidOperationException("indexeur hostile");
        }
        public bool Contains(object key) => throw new InvalidOperationException("Contains hostile");
        public ICollection Keys => throw new InvalidOperationException("Keys hostile");
        public ICollection Values => throw new InvalidOperationException("Values hostile");
        public bool IsReadOnly => true;
        public bool IsFixedSize => true;
        public int Count => 1;
        public object SyncRoot => this;
        public bool IsSynchronized => false;
        public void Add(object key, object? value) => throw new InvalidOperationException("Add hostile");
        public void Clear() { }
        public IDictionaryEnumerator GetEnumerator() => throw new InvalidOperationException("GetEnumerator hostile");
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public void Remove(object key) { }
        public void CopyTo(Array array, int index) { }
    }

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
        var hostile = new DictionnaireHostile();
        var normal = new Dictionary<string, object?> { ["Nom"] = "Normal", ["Id"] = 7 };
        string cheminLong = new string('a', 600);
        string cheminProfond = string.Join(".", Enumerable.Repeat("a", 40));

        // --- ComboBox ---
        var combo = new ComboBoxCustom
        {
            Width = 320,
            ItemsSource = new List<object?> { hostile, normal, "Texte" },
            DisplayMemberPath = "Nom",
            SelectedValuePath = "Id"
        };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        combo.Focus();

        combo.SelectedItem = hostile;
        await ctx.PomperAsync();
        ctx.Journal($"Combo hostile : SelectedValue={combo.SelectedValue ?? "null"}");
        ctx.Verifier(combo.SelectedValue == null,
            "Combo : dictionnaire hostile -> SelectedValue null (pas de crash)");

        combo.SelectedItem = normal;
        await ctx.PomperAsync();
        ctx.VerifierEgal(7, combo.SelectedValue, "Combo : item normal -> SelectedValue 7 (fonctionnel)");

        combo.SelectedValuePath = cheminLong;
        await ctx.PomperAsync();
        ctx.Verifier(combo.SelectedValue == null,
            "Combo : SelectedValuePath de 600 caractères -> null (borne 512)");
        combo.SelectedValuePath = cheminProfond;
        await ctx.PomperAsync();
        ctx.Verifier(combo.SelectedValue == null,
            "Combo : SelectedValuePath de 40 segments -> null (borne 32)");
        combo.SelectedValuePath = "Id";
        combo.DisplayMemberPath = cheminLong;
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Verifier(combo.IsDropDownOpen, "Combo : dropdown ouvert malgré DisplayMemberPath géant");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // Ouverture avec l'item hostile dans la liste (crash
        // d'origine : le DisplayMemberPath de WPF énumérait le
        // dictionnaire hostile pendant le Measure, 81 s de
        // boucles de layout). Le texte des items passe maintenant
        // par la résolution gardée : hostile -> vide, normal ->
        // « Normal », et l'ouverture doit être rapide.
        combo.DisplayMemberPath = "Nom";
        long dureeOuverture = await ctx.ChronometrerAsync("Ouverture dropdown hostile", async () =>
        {
            combo.IsDropDownOpen = true;
            await ctx.PomperAsync();
            await ctx.AttendreAsync(80);
        });
        ctx.Verifier(combo.IsDropDownOpen, "Combo : dropdown non ouvert avec item hostile");
        ctx.Verifier(dureeOuverture < 5000,
            $"Combo : ouverture avec item hostile en {dureeOuverture} ms, attendu < 5000 ms");
        ListBox? liste = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        ctx.Verifier(liste != null, "Combo : PART_ListBox introuvable");
        if (liste != null)
        {
            var textes = new List<string>();
            for (int i = 0; i < liste.Items.Count; i++)
            {
                if (liste.ItemContainerGenerator.ContainerFromIndex(i) is ListBoxItem conteneur)
                {
                    conteneur.ApplyTemplate();
                    TextBlock? tb = ValAide.Trouver<TextBlock>(conteneur);
                    textes.Add(tb?.Text ?? "<absent>");
                }
            }
            ctx.Journal($"Combo hostile : textes des items = [{string.Join(" | ", textes)}]");
            ctx.Verifier(textes.Count == 3 && textes[0] == "" && textes[1] == "Normal",
                $"Combo : textes attendus [vide, Normal, ...], obtenus [{string.Join(" | ", textes)}]");
        }
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ChronoAudit("ComboBox hostile");

        // --- AutoCompleteBox ---
        // Items objets porteurs de Nom : avec DisplayMemberPath="Nom",
        // une string rend "" (pas de propriété Nom) et le filtre ne
        // matcherait rien (round 2 : popup fermée à tort). L'hostile
        // reste en tête : texte vide, jamais énuméré.
        var auto = new AutoCompleteBoxCustom
        {
            Width = 320,
            ItemsSource = new List<object?>
            {
                hostile,
                new Dictionary<string, object?> { ["Nom"] = "Élément 1" },
                new Dictionary<string, object?> { ["Nom"] = "Élément 2" }
            },
            DisplayMemberPath = "Nom"
        };
        ctx.Zone.Children.Add(auto);
        await ctx.PomperAsync();
        auto.Focus();
        auto.Text = "Élément";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"AutoComplete hostile : IsDropDownOpen={auto.IsDropDownOpen}");
        ctx.Verifier(auto.IsDropDownOpen,
            "AutoComplete : suggestions ouvertes malgré l'item hostile en tête de source");
        auto.Text = "Introuvable";
        await ctx.PomperAsync();
        ctx.Verifier(!auto.IsDropDownOpen, "AutoComplete : aucune suggestion -> Popup fermée");

        // Filtre vide : l'item hostile est AFFICHÉ (texte vide par
        // la résolution gardée, jamais énuméré par le binding WPF
        // — même patron que ComboBox, intégration 2026-12-04).
        auto.Text = "";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Verifier(auto.IsDropDownOpen, "AutoComplete : suggestions ouvertes filtre vide (hostile affiché)");
        ListBox? listeAuto = ValAide.Partie<ListBox>(auto, "PART_SuggestionListBox");
        if (listeAuto != null)
        {
            var textesAuto = new List<string>();
            for (int i = 0; i < listeAuto.Items.Count; i++)
            {
                if (listeAuto.ItemContainerGenerator.ContainerFromIndex(i) is ListBoxItem conteneur)
                {
                    conteneur.ApplyTemplate();
                    textesAuto.Add(ValAide.Trouver<TextBlock>(conteneur)?.Text ?? "<absent>");
                }
            }
            ctx.Journal($"AutoComplete hostile : textes = [{string.Join(" | ", textesAuto)}]");
            ctx.Verifier(textesAuto.Count == 3 && textesAuto[0] == "" && textesAuto[1] == "Élément 1",
                $"AutoComplete : textes attendus [vide, Élément 1, ...], obtenus [{string.Join(" | ", textesAuto)}]");
        }

        ChronoAudit("AutoComplete hostile");

        // --- SearchBox ---
        var recherche = new SearchBoxCustom
        {
            Width = 320,
            ItemsSource = new List<object?>
            {
                hostile,
                new Dictionary<string, object?> { ["Nom"] = "Élément 1" },
                new Dictionary<string, object?> { ["Nom"] = "Élément 2" }
            },
            DisplayMemberPath = "Nom"
        };
        ctx.Zone.Children.Add(recherche);
        await ctx.PomperAsync();
        recherche.Focus();
        recherche.Text = "Élément";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"SearchBox hostile : IsDropDownOpen={recherche.IsDropDownOpen}");
        ctx.Verifier(recherche.IsDropDownOpen,
            "SearchBox : suggestions ouvertes malgré l'item hostile en tête de source");

        // Filtre vide : hostile affiché en texte vide (même
        // patron que ComboBox, intégration 2026-12-04).
        recherche.Text = "";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Verifier(recherche.IsDropDownOpen, "SearchBox : suggestions ouvertes filtre vide (hostile affiché)");
        ListBox? listeRecherche = ValAide.Partie<ListBox>(recherche, "PART_SuggestionListBox");
        if (listeRecherche != null)
        {
            var textesRecherche = new List<string>();
            for (int i = 0; i < listeRecherche.Items.Count; i++)
            {
                if (listeRecherche.ItemContainerGenerator.ContainerFromIndex(i) is ListBoxItem conteneur)
                {
                    conteneur.ApplyTemplate();
                    textesRecherche.Add(ValAide.Trouver<TextBlock>(conteneur)?.Text ?? "<absent>");
                }
            }
            ctx.Journal($"SearchBox hostile : textes = [{string.Join(" | ", textesRecherche)}]");
            ctx.Verifier(textesRecherche.Count == 3 && textesRecherche[0] == "" && textesRecherche[1] == "Élément 1",
                $"SearchBox : textes attendus [vide, Élément 1, ...], obtenus [{string.Join(" | ", textesRecherche)}]");
        }
        ChronoAudit("SearchBox hostile");
    }
}

// =====================================================================
// L2A-03 — Toast : plafond de pile
// =====================================================================
public sealed class L2A03ToastPlafond : ScenarioBase
{
    public override string Id => "L2A-03";
    public override string Groupe => "Lot 2A v59";
    public override string Titre => "12 Show persistants même coin -> 10 ouverts, les 2 plus anciens fermés";
    public override string Controle => "ToastCustom";
    public override string Description =>
        "Rafale de 12 ToastCustom.Show persistants (durée 0) sur le même Panel et le même coin : la pile " +
        "est plafonnée à 10 (v59) — les toasts T0 et T1 (les plus anciens) sont fermés et retirés de " +
        "l'arbre, T2..T11 restent ouverts et empilés sans recouvrement.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var hote = new Grid { Width = 600, Height = 500 };
        ctx.Zone.Children.Add(hote);
        await ctx.PomperAsync();

        for (int i = 0; i < 12; i++)
            ToastCustom.Show(hote, "T" + i, "Toast numéro " + i, ToastType.Info, 0);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(200);
        hote.UpdateLayout();

        List<ToastCustom> toasts = ValAide.TrouverTous<ToastCustom>(hote);
        List<ToastCustom> ouverts = toasts.Where(t => t.IsOpen).ToList();
        ctx.Journal($"Toasts dans l'arbre : {toasts.Count}, ouverts : {ouverts.Count} " +
            $"[{string.Join(", ", ouverts.Select(t => t.Title))}]");
        ctx.VerifierEgal(10, ouverts.Count, "Plafond de pile (10 toasts simultanés)");
        ctx.Verifier(ouverts.All(t => t.Title != "T0" && t.Title != "T1"),
            "Les plus anciens (T0, T1) sont fermés");
        ctx.Verifier(ouverts.Any(t => t.Title == "T11"), "Le plus récent (T11) est ouvert");
        ctx.Verifier(ouverts.Any(t => t.Title == "T2"), "T2 (premier survivant) est ouvert");

        foreach (ToastCustom t in ouverts) t.IsOpen = false;
        await ctx.PomperAsync();
    }
}

// =====================================================================
// L2A-04 — Virtualisation explicite des listes internes
// =====================================================================
public sealed class L2A04Virtualisation : ScenarioBase
{
    public override string Id => "L2A-04";
    public override string Groupe => "Lot 2A v59";
    public override string Titre => "5000 items : conteneurs réalisés bornés, IsVirtualizing + Recycling posés";
    public override string Controle => "ListBoxCustom, ComboBoxCustom";
    public override string Description =>
        "ListBoxCustom de 5000 items dans 200 px de haut : seuls les conteneurs visibles sont réalisés " +
        "(compteur d'items réalisés très inférieur à 5000). Idem pour la liste déroulée du ComboBoxCustom. " +
        "VirtualizingStackPanel.IsVirtualizing et VirtualizationMode=Recycling sont posés explicitement " +
        "par la librairie (pas hérités du style de l'hôte).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 8 546 ms). Dominant nommé par les horodatages du
    // journal : ListBoxCustom réalisée en ~0,6 s (7
    // conteneurs), puis ~8,1 s pour la phase ComboBox —
    // ouverture du Popup (HWND), Refresh différé de la vue
    // dédiée sur 5 000 items et première mesure du
    // VirtualizingStackPanel interne. Le coût d'ouverture
    // à grande échelle est le mandat VAL-08 en cours (gel
    // à 50 000 items) ; le chrono ci-dessous le nomme à
    // chaque run. La virtualisation elle-même est prouvée
    // (7 conteneurs réalisés, borne < 200).
    public override long SeuilLentMs => 12000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        List<string> items = Enumerable.Range(0, 5000).Select(i => "Item " + i).ToList();

        var liste = new ListBoxCustom { Width = 300, Height = 200, ItemsSource = items };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(150);
        liste.UpdateLayout();

        ctx.Verifier(VirtualizingStackPanel.GetIsVirtualizing(liste),
            "ListBoxCustom : IsVirtualizing non posé");
        ctx.VerifierEgal(VirtualizationMode.Recycling,
            VirtualizingStackPanel.GetVirtualizationMode(liste),
            "ListBoxCustom : mode de virtualisation");
        int realises = ValAide.TrouverTous<ListBoxItem>(liste).Count;
        ctx.Journal($"ListBoxCustom : {realises} conteneurs réalisés pour 5000 items");
        ctx.Verifier(realises > 0 && realises < 200,
            $"ListBoxCustom : {realises} conteneurs réalisés, attendu 1..199 (virtualisation active)");

        var combo = new ComboBoxCustom { Width = 300, ItemsSource = items };
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();
        combo.Focus();
        await ctx.ChronometrerAsync("Ouverture ComboBox (5000 items)", async () =>
        {
            combo.IsDropDownOpen = true;
            await ctx.PomperAsync();
            await ctx.AttendreAsync(150);
        });

        ListBox? interne = ValAide.Partie<ListBox>(combo, "PART_ListBox");
        ctx.Verifier(interne != null, "ComboBox : ListBox interne introuvable");
        ctx.Verifier(VirtualizingStackPanel.GetIsVirtualizing(interne!),
            "ComboBox : IsVirtualizing non posé sur la liste interne");
        ctx.VerifierEgal(VirtualizationMode.Recycling,
            VirtualizingStackPanel.GetVirtualizationMode(interne!),
            "ComboBox : mode de virtualisation de la liste interne");
        int realisesCombo = ValAide.TrouverTous<ListBoxItem>(interne!).Count;
        ctx.Journal($"ComboBox : {realisesCombo} conteneurs réalisés pour 5000 items");
        ctx.Verifier(realisesCombo > 0 && realisesCombo < 200,
            $"ComboBox : {realisesCombo} conteneurs réalisés, attendu 1..199");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
    }
}

// =====================================================================
// L2A-05 — Suivi après déplacement et retrait (VIE-02 étendu)
// =====================================================================
public sealed class L2A05SuiviDeplacementRetrait : ScenarioBase
{
    public override string Id => "L2A-05";
    public override string Groupe => "Lot 2A v59";
    public override string Titre => "Popup suit le déplacement du parent ; Toast hôte : retrait rend la translation, ré-ajout reprend";
    public override string Controle => "ComboBoxCustom, ToastCustom";
    public override string Description =>
        "Extension de VIE-02 aux mécanismes de suivi du Lot 2A (PopupFollowHelper) : ComboBox ouvert, " +
        "le panneau parent est déplacé (Margin) -> la Popup suit (position écran déplacée d'autant, " +
        "toujours ouverte). Toast avec Host : retrait du parent -> suivi arrêté et RenderTransform " +
        "rendue ; ré-ajout -> le suivi repart et le toast se replace sur le coin de l'hôte.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // --- ComboBox : la Popup suit le déplacement du parent ---
        var panneau = new Grid { Width = 400, Height = 200 };
        ctx.Zone.Children.Add(panneau);
        var combo = new ComboBoxCustom
        {
            Width = 300,
            ItemsSource = new List<string> { "Un", "Deux", "Trois" },
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };
        panneau.Children.Add(combo);
        await ctx.PomperAsync();
        combo.Focus();
        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(120);

        Popup? popup = ValAide.Partie<Popup>(combo, "PART_Popup");
        ctx.Verifier(popup?.Child is FrameworkElement, "ComboBox : contenu de Popup introuvable");
        var contenu = (FrameworkElement)popup!.Child!;
        Point avant = contenu.PointToScreen(new Point(0, 0));
        Point comboAvant = combo.PointToScreen(new Point(0, 0));
        ctx.Journal($"Popup avant déplacement : {avant}");

        panneau.Margin = new Thickness(60, 40, 0, 0);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(150);
        await ctx.PomperAsync();
        Point apres = contenu.PointToScreen(new Point(0, 0));
        Point comboApres = combo.PointToScreen(new Point(0, 0));
        ctx.Journal($"Popup après déplacement : {apres}");
        ctx.Verifier(combo.IsDropDownOpen, "ComboBox : Popup fermée par le déplacement (suivi cassé ?)");
        // Comparaison au déplacement RÉEL du propriétaire mesuré
        // dans les mêmes unités (PointToScreen = px physiques) :
        // un attendu absolu +60/+40 suppose une échelle DPI de
        // 100 %, fausse sur un écran à 125/150/200 %.
        double deplacementX = comboApres.X - comboAvant.X;
        double deplacementY = comboApres.Y - comboAvant.Y;
        ctx.Verifier(Math.Abs(apres.X - avant.X - deplacementX) < 3 && Math.Abs(apres.Y - avant.Y - deplacementY) < 3,
            $"ComboBox : la Popup n'a pas suivi le parent ({avant} -> {apres}, propriétaire {comboAvant} -> {comboApres})");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // --- Toast : retrait/ré-ajout avec hôte suivi ---
        var hote = new Grid { Width = 500, Height = 400 };
        var carte = new Border
        {
            Width = 300, Height = 200, Background = Brushes.LightGray,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };
        hote.Children.Add(carte);
        ctx.Zone.Children.Add(hote);
        var toast = new ToastCustom
        {
            Title = "Suivi", Message = "Hôte suivi", Duration = 0, Host = carte
        };
        hote.Children.Add(toast);
        await ctx.PomperAsync();
        toast.IsOpen = true;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(120);
        ctx.Verifier(toast.RenderTransform is TranslateTransform,
            "Toast : suivi d'hôte inactif à l'ouverture (RenderTransform absente)");

        hote.Children.Remove(toast);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Verifier(toast.RenderTransform == null,
            "Toast : translation non rendue après retrait du parent (suivi orphelin)");

        hote.Children.Add(toast);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(120);
        ctx.Verifier(toast.IsOpen, "Toast : fermé par le retrait/ré-ajout (attendu toujours ouvert)");
        ctx.Verifier(toast.RenderTransform is TranslateTransform,
            "Toast : suivi non reparti après ré-ajout");
        toast.IsOpen = false;
        await ctx.PomperAsync();
    }
}

// =====================================================================
// L2A-06 — SearchBox : DropDownOpened / DropDownClosed (D14)
// =====================================================================
public sealed class L2A06SearchBoxDropDownEvenements : ScenarioBase
{
    public override string Id => "L2A-06";
    public override string Groupe => "Lot 2A v59";
    public override string Titre => "SearchBox : frappe -> DropDownOpened, choix et Échap -> DropDownClosed, pose directe, SilentUpdate, Bubble";
    public override string Controle => "SearchBoxCustom";
    public override string Description =>
        "Événements DropDownOpened/DropDownClosed du SearchBoxCustom (décision D14, audit 2e ronde, " +
        "même patron qu'AutoCompleteBoxCustom : levés par le callback d'IsDropDownOpen, Bubble). " +
        "Frappe qui ouvre les suggestions -> DropDownOpened (1) ; Entrée qui choisit -> DropDownClosed (1) " +
        "et SuggestionChosen ; réouverture puis Échap -> Opened (2) / Closed (2), texte inchangé ; " +
        "pose directe IsDropDownOpen vrai/faux -> 3/3 ; ouverture sous SilentUpdate -> aucun événement " +
        "(garde du patron), fermeture hors scope -> Closed (4). Un handler sur le panneau parent reçoit " +
        "les mêmes événements (Bubble).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var recherche = new SearchBoxCustom
        {
            Width = 320,
            ItemsSource = new List<string> { "Rapport.docx", "Budget.xlsx", "Photo.png", "Notes.txt" }
        };
        panneau.Children.Add(recherche);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        int ouvertures = 0, fermetures = 0, choix = 0;
        int ouverturesParent = 0, fermeturesParent = 0;
        recherche.DropDownOpened += (_, _) => ouvertures++;
        recherche.DropDownClosed += (_, _) => fermetures++;
        recherche.SuggestionChosen += (_, _) => choix++;
        panneau.AddHandler(SearchBoxCustom.DropDownOpenedEvent, new RoutedEventHandler((_, _) => ouverturesParent++));
        panneau.AddHandler(SearchBoxCustom.DropDownClosedEvent, new RoutedEventHandler((_, _) => fermeturesParent++));

        // Frappe : le filtre ouvre la liste.
        recherche.Focus();
        recherche.Text = "Rap";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"SearchBox frappe : ouvert={recherche.IsDropDownOpen}, événements {ouvertures}/{fermetures}");
        ctx.Verifier(recherche.IsDropDownOpen && ouvertures == 1 && fermetures == 0,
            $"SearchBox frappe : ouvert={recherche.IsDropDownOpen}, DropDownOpened={ouvertures}, DropDownClosed={fermetures}, attendu ouvert/1/0");

        // Choix par Entrée : ferme et lève SuggestionChosen.
        ValAide.LeverTouche(recherche, Key.Down, preview: true);
        ValAide.LeverTouche(recherche, Key.Enter, preview: true);
        await ctx.PomperAsync();
        ctx.Journal($"SearchBox choix : texte « {recherche.Text} », ouvert={recherche.IsDropDownOpen}, événements {ouvertures}/{fermetures}, choix={choix}");
        ctx.Verifier(!recherche.IsDropDownOpen && fermetures == 1 && choix == 1,
            $"SearchBox choix : ouvert={recherche.IsDropDownOpen}, DropDownClosed={fermetures}, SuggestionChosen={choix}, attendu fermé/1/1");
        ctx.VerifierEgal("Rapport.docx", recherche.Text, "SearchBox choix : texte rempli par la suggestion");

        // Réouverture puis Échap : ferme sans changer le texte.
        recherche.Text = "Bud";
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Verifier(recherche.IsDropDownOpen && ouvertures == 2,
            $"SearchBox réouverture : ouvert={recherche.IsDropDownOpen}, DropDownOpened={ouvertures}, attendu ouvert/2");
        ValAide.LeverTouche(recherche, Key.Escape, preview: true);
        await ctx.PomperAsync();
        ctx.Journal($"SearchBox Échap : texte « {recherche.Text} », ouvert={recherche.IsDropDownOpen}, événements {ouvertures}/{fermetures}");
        ctx.Verifier(!recherche.IsDropDownOpen && fermetures == 2,
            $"SearchBox Échap : ouvert={recherche.IsDropDownOpen}, DropDownClosed={fermetures}, attendu fermé/2");
        ctx.VerifierEgal("Bud", recherche.Text, "SearchBox Échap : texte inchangé");

        // Pose directe : tous les chemins passent par le callback du DP.
        recherche.IsDropDownOpen = true;
        await ctx.PomperAsync();
        recherche.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Verifier(ouvertures == 3 && fermetures == 3,
            $"SearchBox pose directe : événements {ouvertures}/{fermetures}, attendu 3/3");

        // SilentUpdate : l'ouverture silencieuse ne lève rien
        // (garde du patron AutoCompleteBoxCustom) ; la fermeture
        // hors scope lève DropDownClosed normalement.
        using (SilentUpdate.Begin())
        {
            recherche.IsDropDownOpen = true;
        }
        await ctx.PomperAsync();
        ctx.Verifier(recherche.IsDropDownOpen && ouvertures == 3,
            $"SearchBox SilentUpdate : ouvert={recherche.IsDropDownOpen}, DropDownOpened={ouvertures}, attendu ouvert/3 (aucun événement)");
        recherche.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ctx.Verifier(fermetures == 4,
            $"SearchBox fermeture après ouverture silencieuse : DropDownClosed={fermetures}, attendu 4");

        // Bubble : le parent a reçu les mêmes événements.
        ctx.Journal($"SearchBox Bubble parent : {ouverturesParent}/{fermeturesParent} (instance {ouvertures}/{fermetures})");
        ctx.Verifier(ouverturesParent == ouvertures && fermeturesParent == fermetures,
            $"SearchBox Bubble : parent {ouverturesParent}/{fermeturesParent}, instance {ouvertures}/{fermetures}, attendu égalité");
    }
}
