using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Data;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// LOT 3 — Scénarios « Performance » (PERF-01 à PERF-14).
//
// Objectif : pousser les contrôles à bout côté charge (50 000
// éléments, 500 contrôles, tempêtes de bascules, bindings martelés)
// et mesurer : temps (ms), mémoire GC (Kio), compteurs d'événements.
// Les seuils de fuite sont mesurés en croissance nette après collecte
// forcée, avec des marges généreuses pour ne pas produire de faux
// positifs sur une machine lente ; les chiffres exacts sont toujours
// journalisés pour que le constat reste lisible même sous le seuil.
// Les fuites d'instances sont en plus vérifiées par WeakReference
// (signal précis, indépendant du bruit GC).
// =====================================================================

/// <summary>
/// Fabrique partagée des lots Performance / Cycle de vie : contrôles
/// mixtes en rotation, pose du Néon, restauration de thème, recherche
/// dans l'arbre visuel, vérification de croissance mémoire.
/// </summary>
internal static class FabriqueStress
{
    /// <summary>Seuil de croissance mémoire nette toléré (16 Mio) après GC forcé.</summary>
    public const long SeuilFuiteOctets = 16L * 1024 * 1024;

    /// <summary>Seuil plus strict pour les bascules (8 Mio) : rien ne doit s'accumuler.</summary>
    public const long SeuilBasculeOctets = 8L * 1024 * 1024;

    public static string Kio(long octets) => $"{octets / 1024} Kio";

    /// <summary>
    /// Journalise une croissance mémoire et la vérifie sous un seuil
    /// documenté (marge honnête : le journal du harnais lui-même
    /// grandit pendant le scénario).
    /// </summary>
    public static void VerifierCroissance(ContexteScenario ctx, long avant, long apres, long seuil, string quoi)
    {
        long delta = apres - avant;
        ctx.Journal($"Mémoire ({quoi}) : {Kio(avant)} → {Kio(apres)} (Δ {Kio(delta)}, seuil {Kio(seuil)})");
        ctx.Verifier(delta <= seuil,
            $"{quoi} : croissance nette de {Kio(delta)} après GC forcé, au-delà du seuil documenté de {Kio(seuil)} (fuite probable)");
    }

    /// <summary>Nom du thème actif à restaurer en fin de scénario.</summary>
    public static string? ThemeInitial() => ThemeManager.CurrentName;

    /// <summary>
    /// Restaure le thème de départ (les scénarios ne doivent pas
    /// laisser le harnais dans un autre thème). Si aucun thème
    /// n'était appliqué, on repose Light : mêmes pinceaux que les
    /// défauts App.xaml du harnais.
    /// </summary>
    public static void RestaurerTheme(string? nomInitial)
    {
        if (nomInitial != null) ThemeManager.ApplyTheme(nomInitial);
        else ThemeManager.ApplyTheme("Light");
    }

    /// <summary>
    /// Crée un contrôle mixte en rotation (28 types) : sert aux
    /// scénarios « 500 contrôles », « création/destruction » et aux
    /// pages de navigation. Aucun dialogue n'est ouvert.
    /// </summary>
    public static FrameworkElement CreerControleMixte(int i)
    {
        FrameworkElement controle = (i % 28) switch
        {
            0 => new ButtonCustom { Content = $"Bouton {i}", Width = 160 },
            1 => new TextBoxCustom { Text = $"Texte {i}", Width = 180 },
            2 => new CheckBoxCustom { Content = $"Case {i}", IsChecked = i % 2 == 0 },
            3 => new ToggleSwitchCustom { IsChecked = i % 2 == 0 },
            4 => new SliderCustom { Minimum = 0, Maximum = 100, Value = i % 101, Width = 180 },
            5 => new RatingCustom { Maximum = 5, Value = i % 6, Width = 160 },
            6 => new NumericUpDownCustom { Minimum = 0, Maximum = 1000, Value = i % 50, Width = 150 },
            7 => new ProgressBarCustom { Minimum = 0, Maximum = 100, Value = i % 101, Width = 180 },
            8 => new CircularProgressBarCustom { Value = i % 101, Width = 48, Height = 48 },
            9 => new ComboBoxCustom
            {
                Width = 170,
                ItemsSource = new List<string> { "Alpha", "Bêta", "Gamma", "Delta", "Epsilon" },
                SelectedIndex = 0
            },
            10 => new DatePickerCustom { Width = 190, SelectedDate = new DateTime(2026, 1, 1).AddDays(i % 28) },
            11 => new ColorPickerCustom { Width = 160, SelectedColor = Colors.SteelBlue },
            12 => new TimePickerCustom { Width = 170, SelectedTime = new TimeSpan(i % 24, i % 60, 0) },
            13 => new FilePickerCustom { Width = 230 },
            14 => new SearchBoxCustom { Width = 190, Text = $"recherche {i}" },
            15 => new PasswordBoxCustom { Width = 190, Password = "secret" },
            16 => new CardCustom { Width = 190, Height = 56, Content = new TextBlock { Text = $"Carte {i}" } },
            17 => new DividerCustom { Width = 190 },
            18 => new RadioButtonCustom { Content = $"Choix {i}", GroupName = $"groupe{i / 28}" },
            19 => new RangeSliderCustom { Width = 190, LowerValue = 20, UpperValue = 80 },
            20 => new PaginationCustom { CurrentPage = 1 + (i % 10), TotalPages = 10 },
            21 => new TagBoxCustom { Width = 210, Tags = new ObservableCollection<string> { "un", "deux" } },
            22 => new SegmentedControlCustom
            {
                Width = 230,
                ItemsSource = new List<string> { "Jour", "Semaine", "Mois" },
                SelectedIndex = 0
            },
            23 => new ExpanderCustom
            {
                Width = 230,
                Header = $"Section {i}",
                Content = new TextBlock { Text = $"Contenu {i}" }
            },
            24 => new ListBoxCustom
            {
                Width = 190,
                Height = 84,
                ItemsSource = new List<string> { "Ligne 1", "Ligne 2", "Ligne 3", "Ligne 4", "Ligne 5" }
            },
            25 => new ScrollViewerCustom
            {
                Width = 190,
                Height = 84,
                Content = new StackPanel
                {
                    Children =
                    {
                        new TextBlock { Text = "Défilement 1" },
                        new TextBlock { Text = "Défilement 2" },
                        new TextBlock { Text = "Défilement 3" },
                        new TextBlock { Text = "Défilement 4" },
                        new TextBlock { Text = "Défilement 5" },
                        new TextBlock { Text = "Défilement 6" }
                    }
                }
            },
            26 => new AutoCompleteBoxCustom
            {
                Width = 190,
                ItemsSource = new List<string> { "Pomme", "Poire", "Pêche", "Prune", "Pamplemousse" }
            },
            _ => new RichTextBoxCustom
            {
                Width = 250,
                Height = 72,
                ShowToolbar = i % 2 == 0,
                Text = $"Texte riche {i} avec du **gras**."
            }
        };
        controle.Margin = new Thickness(2);
        return controle;
    }

    /// <summary>
    /// Pose (ou retire) le Néon sur un contrôle qui l'expose.
    /// Retourne faux pour les contrôles sans Néon (ListBoxCustom et
    /// ScrollViewerCustom n'en ont pas, par conception RA4.5.a).
    /// </summary>
    public static bool PoserNeon(FrameworkElement controle, bool actif)
    {
        switch (controle)
        {
            case ButtonCustom c: c.Neon = actif; return true;
            case TextBoxCustom c: c.Neon = actif; return true;
            case CheckBoxCustom c: c.Neon = actif; return true;
            case ToggleSwitchCustom c: c.Neon = actif; return true;
            case SliderCustom c: c.Neon = actif; return true;
            case RatingCustom c: c.Neon = actif; return true;
            case NumericUpDownCustom c: c.Neon = actif; return true;
            case ProgressBarCustom c: c.Neon = actif; return true;
            case CircularProgressBarCustom c: c.Neon = actif; return true;
            case ComboBoxCustom c: c.Neon = actif; return true;
            case DatePickerCustom c: c.Neon = actif; return true;
            case ColorPickerCustom c: c.Neon = actif; return true;
            case TimePickerCustom c: c.Neon = actif; return true;
            case FilePickerCustom c: c.Neon = actif; return true;
            case SearchBoxCustom c: c.Neon = actif; return true;
            case PasswordBoxCustom c: c.Neon = actif; return true;
            case CardCustom c: c.Neon = actif; return true;
            case RadioButtonCustom c: c.Neon = actif; return true;
            case RangeSliderCustom c: c.Neon = actif; return true;
            case PaginationCustom c: c.Neon = actif; return true;
            case TagBoxCustom c: c.Neon = actif; return true;
            case SegmentedControlCustom c: c.Neon = actif; return true;
            case ExpanderCustom c: c.Neon = actif; return true;
            case AutoCompleteBoxCustom c: c.Neon = actif; return true;
            case RichTextBoxCustom c: c.Neon = actif; return true;
            default: return false;
        }
    }

    /// <summary>Panneau vertical de contrôles mixtes, prêt à poser dans la zone.</summary>
    public static StackPanel CreerPanneauMixte(int nombre, int depart = 0)
    {
        var panneau = new StackPanel();
        for (int i = 0; i < nombre; i++)
            panneau.Children.Add(CreerControleMixte(depart + i));
        return panneau;
    }

    /// <summary>Zone défilante contenant un panneau mixte (évite les débordements de la zone de test).</summary>
    public static ScrollViewerCustom CreerZoneMixte(int nombre, out StackPanel panneau, double hauteur = 430)
    {
        panneau = CreerPanneauMixte(nombre);
        return new ScrollViewerCustom { Height = hauteur, Content = panneau };
    }

    /// <summary>
    /// Cherche le premier descendant visuel du type demandé
    /// (ex. le TextBox interne du mode éditable du ComboBoxCustom).
    /// Remontée protégée contre les non-Visual (leçon v54).
    /// </summary>
    public static T? TrouverDescendant<T>(DependencyObject? racine) where T : DependencyObject
    {
        if (racine == null) return null;
        if (racine is T trouve) return trouve;
        if (racine is not Visual && racine is not System.Windows.Media.Media3D.Visual3D) return null;
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            T? resultat = TrouverDescendant<T>(VisualTreeHelper.GetChild(racine, i));
            if (resultat != null) return resultat;
        }
        return null;
    }

    /// <summary>Compte les WeakReference encore vivantes (fuite d'instances).</summary>
    public static int CompterVivantes(List<WeakReference<FrameworkElement>> references)
    {
        int vivantes = 0;
        foreach (var r in references)
            if (r.TryGetTarget(out _)) vivantes++;
        return vivantes;
    }
}

/// <summary>
/// Source de Binding de stress : INotifyPropertyChanged avec
/// compteurs de notifications (détection de boucles de coercition).
/// Le setter ignore les poses à valeur égale, comme un ViewModel
/// bien élevé : toute notification comptée est un vrai changement.
/// </summary>
internal sealed class SourceLieeStress : INotifyPropertyChanged
{
    private double _valeur;
    private string _texte = "";

    public int NotificationsValeur { get; private set; }
    public int NotificationsTexte { get; private set; }

    public double Valeur
    {
        get => _valeur;
        set
        {
            if (_valeur == value) return;
            _valeur = value;
            NotificationsValeur++;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Valeur)));
        }
    }

    public string Texte
    {
        get => _texte;
        set
        {
            if (_texte == value) return;
            _texte = value;
            NotificationsTexte++;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Texte)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

// ---------------------------------------------------------------------
// PERF-01 — ListBoxCustom 50 000 éléments
// ---------------------------------------------------------------------
public sealed class PerfListBox50000 : ScenarioBase
{
    public override string Id => "PERF-01";
    public override string Groupe => "Performance";
    public override string Titre => "ListBox 50 000 éléments : chargement, défilement, sélection ×1000";
    public override string Controle => "ListBoxCustom";
    public override string Description =>
        "Charge 50 000 éléments (virtualisation attendue), ScrollIntoView début/milieu/fin chronométrés, " +
        "puis 1000 sélections aléatoires (graine fixe) avec compteur SelectionChanged. " +
        "Seuil Lent généreux (20 s) : un chargement non virtualisé dépasserait largement.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 (complément à la
    // Description) : chronos mesurés — chargement 50 000
    // items 20-189 ms, ScrollIntoView 6-359 ms, 1 000
    // sélections aléatoires 142-1 127 ms (dominant). La
    // virtualisation est prouvée par ces chiffres ; total
    // max 2 982 ms. Seuil 20 000 sans mesure à l'appui
    // (×6,7 le max) : signalé, conservé comme garde contre
    // un chargement non virtualisé.
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var elements = Enumerable.Range(0, 50000).Select(i => $"Élément {i:00000}").ToList();
        var liste = new ListBoxCustom { Width = 430, Height = 370 };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();

        int selections = 0;
        liste.SelectionChanged += (_, _) => selections++;

        await ctx.ChronometrerAsync("Chargement ItemsSource (50 000)", async () =>
        {
            liste.ItemsSource = elements;
            await ctx.PomperAsync();
            liste.UpdateLayout();
        });
        ctx.VerifierEgal(50000, liste.Items.Count, "Nombre d'éléments chargés");

        foreach ((string nom, int index) in new[] { ("début", 0), ("milieu", 25000), ("fin", 49999), ("retour milieu", 25000) })
        {
            await ctx.ChronometrerAsync($"ScrollIntoView {nom} [{index}]", async () =>
            {
                liste.ScrollIntoView(elements[index]);
                await ctx.PomperAsync();
                liste.UpdateLayout();
            });
            var interieur = WheelScrollHelper.FindInnerScrollViewer(liste);
            ctx.Journal($"Offset après ScrollIntoView {nom} : {interieur?.VerticalOffset:0.0} / {interieur?.ScrollableHeight:0.0}");
            ctx.Verifier(interieur != null, "ScrollViewer interne introuvable après ScrollIntoView");
            ctx.Verifier(!double.IsNaN(interieur!.VerticalOffset), "VerticalOffset NaN après ScrollIntoView");
            ctx.Verifier(interieur.VerticalOffset >= 0 && interieur.VerticalOffset <= interieur.ScrollableHeight + 1,
                $"VerticalOffset {interieur.VerticalOffset} hors [0, {interieur.ScrollableHeight}]");
        }

        var hasard = new Random(20261201);
        int dernier = -1;
        selections = 0;
        await ctx.ChronometrerAsync("1000 sélections aléatoires", async () =>
        {
            for (int i = 0; i < 1000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                dernier = hasard.Next(0, 50000);
                liste.SelectedIndex = dernier;
                if (i % 100 == 99) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"SelectionChanged levés : {selections} / 1000 poses");
        ctx.VerifierEgal(dernier, liste.SelectedIndex, "SelectedIndex final après 1000 poses aléatoires");
        ctx.Verifier(selections >= 990 && selections <= 1000,
            $"SelectionChanged = {selections}, attendu entre 990 et 1000 (une pose = au plus un événement)");
    }
}

// ---------------------------------------------------------------------
// PERF-02 — ComboBoxCustom 50 000 éléments
// ---------------------------------------------------------------------
public sealed class PerfComboBox50000 : ScenarioBase
{
    public override string Id => "PERF-02";
    public override string Groupe => "Performance";
    public override string Titre => "ComboBox 50 000 éléments : ouverture, filtre, sélection lointaine";
    public override string Controle => "ComboBoxCustom";
    public override string Description =>
        "Ouvre le dropdown sur 50 000 éléments (chronométré), tape un filtre en mode éditable frappe par frappe " +
        "(chaque frappe refiltre la vue), puis sélectionne SelectedIndex = 49999 et rouvre. " +
        "Seuil Lent 20 s : le filtre O(n) par frappe est le coût cherché.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 (complément à la
    // Description) : frappes filtre mesurées 17-179 ms par
    // caractère, ouverture 60-270 ms, réouverture 41-169 ms
    // (journaux 2026-12-05/06). Lent du round 5 complet
    // (31 583 ms) : les chronos ne somment que ~650 ms, le
    // solde (~30,8 s) est dans la phase finale après la
    // réouverture, non chronométrée jusqu'ici. Coût dominant
    // de ce Lent à nommer au prochain run : chrono de phase
    // finale ajouté ci-dessous. Seuil 20 000 conservé.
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
        // État discriminant de la liste interne (pièges T1,
        // même lecture que VAL-08) : template/panneau/mesures
        // pour (a), peer/auditeurs pour (e), générateur et
        // conteneurs échantillonnés pour (a/d).
        void JournaliserEtatListePerf(ContexteScenario ctx2, ComboBoxCustom combo2, string etiquette)
        {
            ListBox? liste = combo2.Template?.FindName("PART_ListBox", combo2) as ListBox;
            VirtualizingStackPanel? panneau = null;
            if (liste != null)
            {
                void Visiter(DependencyObject noeud)
                {
                    if (panneau != null) return;
                    if (noeud is VirtualizingStackPanel vsp) { panneau = vsp; return; }
                    int enfants = VisualTreeHelper.GetChildrenCount(noeud);
                    for (int i = 0; i < enfants; i++) Visiter(VisualTreeHelper.GetChild(noeud, i));
                }
                Visiter(liste);
            }
            int compte = liste?.Items.Count ?? -1;
            string echantillon = "n/a";
            if (liste != null && compte > 0)
            {
                var gen = liste.ItemContainerGenerator;
                echantillon = $"[0]={(gen.ContainerFromIndex(0) != null)}, [{compte / 2}]={(gen.ContainerFromIndex(compte / 2) != null)}, [{compte - 1}]={(gen.ContainerFromIndex(compte - 1) != null)}";
            }
            bool peerPresent = System.Windows.Automation.Peers.FrameworkElementAutomationPeer.FromElement(combo2) != null;
            bool auditeurStructure = System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged);
            bool auditeurPropriete = System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged);
            ctx2.Journal($"État liste ({etiquette}) : liste={(liste == null ? "absente" : compte + " items")}, templateApplique={(liste != null && VisualTreeHelper.GetChildrenCount(liste) > 0)}, panneau={(panneau == null ? "absent" : VisualTreeHelper.GetChildrenCount(panneau) + " enfants")}, generateur={liste?.ItemContainerGenerator.Status}, conteneursEchantillon={echantillon}, listeMesureValide={liste?.IsMeasureValid}, listeDesired={liste?.DesiredSize}, panneauMesureValide={panneau?.IsMeasureValid}, listeChargee={liste?.IsLoaded}, sourcePresentation={(liste != null && PresentationSource.FromVisual(liste) != null)}, peerCombo={peerPresent}, auditeurStructure={auditeurStructure}, auditeurPropriete={auditeurPropriete}, comboMesureValide={combo2.IsMeasureValid}");
        }
        var elements = Enumerable.Range(0, 50000).Select(i => $"Produit {i:00000}").ToList();
        var combo = new ComboBoxCustom { Width = 380, IsEditable = true, MaxDropDownHeight = 320 };
        System.Windows.Automation.AutomationProperties.SetAutomationId(combo, "PERF02-JUGE");
        ctx.Zone.Children.Add(combo);
        await ctx.PomperAsync();

        int ouvertures = 0, fermetures = 0, changements = 0;
        combo.DropDownOpened += (_, _) => ouvertures++;
        combo.DropDownClosed += (_, _) => fermetures++;
        combo.SelectionChanged += (_, _) => changements++;

        // Pièges PERF-02 (mandat maximal 2026-12-06, équipe
        // T1, famille VAL-08) : le chargement est décomposé
        // en pose synchrone + pompes DataBind / Render /
        // Background + UpdateLayout, avec état de la liste
        // interne journalisé à chaque étape. DataBind isole
        // le travail de liaison/vue (c), Render le layout et
        // fireAutomationEvents (a/b/e), Background le travail
        // différé (d). Le compteur LayoutUpdated distingue
        // une boucle de layout (b) d'une mesure unique (a).
        int layoutsCombo = 0;
        EventHandler surLayoutCombo = (_, _) => layoutsCombo++;
        combo.LayoutUpdated += surLayoutCombo;
        // Piège PASSES (2026-12-09, journal-seul, analyse
        // journal local 142637 §1.4 point 1) : compter les
        // passes UpdateSubtree du client UIA pendant le
        // chargement et la réouverture jugés, pour trancher
        // coalescence (passes nombreuses) vs coût de contrat
        // (une passe chère). Comptage harnais seul : aucun
        // crochet librairie (les entrées GetChildrenCore
        // directes exigeraient un compteur dans le peer —
        // signalé bloquant, non appliqué ; proxy retenu =
        // événements StructureChanged ChildrenInvalidated
        // du combo, croisé avec ops Render, LayoutUpdated
        // et passes estimées segment/cores). Les gestionnaires
        // d'événements UIA ne sont enregistrés que si un
        // auditeur préexiste (ListenerExists vrai avant le
        // segment) : en CI headless la porte reste fermée et
        // le compteur est inerte (aucun changement du chemin
        // jugé) ; localement la porte est déjà ouverte et le
        // gestionnaire ne fait que des incréments O(1) sur le
        // fil client, sans lecture de propriété. Le combo
        // jugé n'est jamais sondé par GetChildren avant ses
        // pompes jugées (règle F50000) : la résolution de
        // l'élément client descend la fenêtre sans jamais
        // énumérer les peers items d'un ComboBox.
        long passesChargementMs = -1, passesReouvertureMs = -1;
        long passesChargementInvalidees = -1, passesReouvertureInvalidees = -1;
        long passesChargementStructure = -1, passesReouvertureStructure = -1;
        long passesChargementPropriete = -1, passesReouverturePropriete = -1;
        long passesChargementOpsRender = -1, passesReouvertureOpsRender = -1;
        long passesChargementLayouts = -1, passesReouvertureLayouts = -1;
        bool passesEvenementsChargement = false, passesEvenementsReouverture = false;
        string passesIntervallesChargement = "n/a", passesIntervallesReouverture = "n/a";
        long compteurEvtStructure = 0, compteurEvtInvalidees = 0, compteurEvtPropriete = 0;
        long compteurOpsRender = 0, compteurLayouts = 0;
        long compteurDebutTimestamp = 0;
        bool compteurPassesActif = false, compteurEvenementsActifs = false;
        var compteurHorodatages = new System.Collections.Generic.List<long>();
        var compteurVerrou = new object();
        System.Windows.Automation.AutomationElement? compteurElement = null;
        System.Windows.Automation.StructureChangedEventHandler? compteurSurStructure = null;
        System.Windows.Automation.AutomationPropertyChangedEventHandler? compteurSurPropriete = null;
        System.Windows.Threading.DispatcherHookEventHandler? compteurSurDebutOp = null;
        EventHandler? compteurSurLayout = null;
        System.Windows.Automation.AutomationElement? ResoudreElementParIdDirect(string automationId, string etiquette, long plafondMs = 15000)
        {
            var swResolution = Stopwatch.StartNew();
            int visites = 0;
            try
            {
                var fenetreResolution = System.Windows.Window.GetWindow(ctx.Zone);
                if (fenetreResolution == null)
                {
                    ctx.Journal($"PASSES résolution {etiquette} : fenêtre introuvable, élément {automationId} non résolu — sonde n/a, verdict inchangé");
                    return null;
                }
                var handleResolution = new System.Windows.Interop.WindowInteropHelper(fenetreResolution).Handle;
                if (handleResolution == IntPtr.Zero)
                {
                    ctx.Journal($"PASSES résolution {etiquette} : handle fenêtre nul, élément {automationId} non résolu — sonde n/a, verdict inchangé");
                    return null;
                }
                var racineResolution = System.Windows.Automation.AutomationElement.FromHandle(handleResolution);
                var marcheurResolution = System.Windows.Automation.TreeWalker.RawViewWalker;
                var pileResolution = new System.Collections.Generic.Stack<System.Windows.Automation.AutomationElement>();
                pileResolution.Push(racineResolution);
                while (pileResolution.Count > 0)
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    if (swResolution.ElapsedMilliseconds > plafondMs)
                    {
                        ctx.Journal($"PASSES résolution {etiquette} : plafond {plafondMs} ms atteint après {visites} nœuds visités, élément {automationId} non résolu — sonde n/a, verdict inchangé");
                        return null;
                    }
                    var noeudResolution = pileResolution.Pop();
                    visites++;
                    if (visites % 50 == 0)
                        ctx.Journal($"PASSES résolution {etiquette} : {visites} nœuds visités, {swResolution.ElapsedMilliseconds} ms (plafond {plafondMs} ms)");
                    string? idNoeud = null;
                    try { idNoeud = noeudResolution.GetCurrentPropertyValue(System.Windows.Automation.AutomationElement.AutomationIdProperty) as string; } catch { }
                    if (idNoeud == automationId)
                    {
                        ctx.Journal($"PASSES résolution {etiquette} : élément {automationId} résolu par descente fenêtre élaguée en {swResolution.ElapsedMilliseconds} ms ({visites} nœuds, sans FindFirst global ni énumération de peers items)");
                        return noeudResolution;
                    }
                    bool descendreResolution = true;
                    try
                    {
                        var typeNoeud = noeudResolution.GetCurrentPropertyValue(System.Windows.Automation.AutomationElement.ControlTypeProperty) as System.Windows.Automation.ControlType;
                        if (typeNoeud == System.Windows.Automation.ControlType.ComboBox || typeNoeud == System.Windows.Automation.ControlType.List || typeNoeud == System.Windows.Automation.ControlType.DataGrid || typeNoeud == System.Windows.Automation.ControlType.Tree)
                            descendreResolution = false;
                    }
                    catch { }
                    if (!descendreResolution) continue;
                    var enfantsResolution = new System.Collections.Generic.List<System.Windows.Automation.AutomationElement>();
                    var enfantResolution = marcheurResolution.GetFirstChild(noeudResolution);
                    while (enfantResolution != null && enfantsResolution.Count < 5000)
                    {
                        enfantsResolution.Add(enfantResolution);
                        enfantResolution = marcheurResolution.GetNextSibling(enfantResolution);
                    }
                    for (int i = enfantsResolution.Count - 1; i >= 0; i--) pileResolution.Push(enfantsResolution[i]);
                }
                ctx.Journal($"PASSES résolution {etiquette} : élément {automationId} introuvable après {visites} nœuds en {swResolution.ElapsedMilliseconds} ms — sonde n/a, verdict inchangé");
                return null;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                ctx.Journal($"PASSES résolution {etiquette} : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — sonde n/a, verdict inchangé");
                return null;
            }
        }
        void DemarrerCompteurPasses(string segment)
        {
            try
            {
                compteurEvtStructure = 0; compteurEvtInvalidees = 0; compteurEvtPropriete = 0;
                compteurOpsRender = 0; compteurLayouts = 0;
                lock (compteurVerrou) compteurHorodatages.Clear();
                compteurElement = null; compteurEvenementsActifs = false;
                compteurDebutTimestamp = Stopwatch.GetTimestamp();
                compteurSurDebutOp = (_, e) =>
                {
                    try { if (e.Operation.Priority == System.Windows.Threading.DispatcherPriority.Render) System.Threading.Interlocked.Increment(ref compteurOpsRender); } catch { }
                };
                compteurSurLayout = (_, _) => { try { System.Threading.Interlocked.Increment(ref compteurLayouts); } catch { } };
                ctx.Zone.Dispatcher.Hooks.OperationStarted += compteurSurDebutOp;
                combo.LayoutUpdated += compteurSurLayout;
                bool auditeurStructurePreexistant = System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged);
                bool auditeurProprietePreexistant = System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged);
                if (auditeurStructurePreexistant && auditeurProprietePreexistant)
                {
                    compteurElement = ResoudreElementParIdDirect("PERF02-JUGE", $"compteur passes {segment}");
                    if (compteurElement != null)
                    {
                        compteurSurStructure = (_, e) =>
                        {
                            try
                            {
                                System.Threading.Interlocked.Increment(ref compteurEvtStructure);
                                if (e.StructureChangeType == System.Windows.Automation.StructureChangeType.ChildrenInvalidated)
                                {
                                    System.Threading.Interlocked.Increment(ref compteurEvtInvalidees);
                                    long msDepuisDebut = (Stopwatch.GetTimestamp() - compteurDebutTimestamp) * 1000 / Stopwatch.Frequency;
                                    lock (compteurVerrou) { if (compteurHorodatages.Count < 200) compteurHorodatages.Add(msDepuisDebut); }
                                }
                            }
                            catch { }
                        };
                        compteurSurPropriete = (_, _) => { try { System.Threading.Interlocked.Increment(ref compteurEvtPropriete); } catch { } };
                        System.Windows.Automation.Automation.AddStructureChangedEventHandler(compteurElement, System.Windows.Automation.TreeScope.Subtree, compteurSurStructure);
                        System.Windows.Automation.Automation.AddAutomationPropertyChangedEventHandler(compteurElement, System.Windows.Automation.TreeScope.Subtree, compteurSurPropriete,
                            System.Windows.Automation.AutomationElement.NameProperty,
                            System.Windows.Automation.AutomationElement.IsEnabledProperty,
                            System.Windows.Automation.AutomationElement.IsOffscreenProperty);
                        compteurEvenementsActifs = true;
                    }
                }
                compteurPassesActif = true;
                ctx.Journal($"PASSES compteur {segment} démarré : auditeurs préexistants structure={auditeurStructurePreexistant} propriété={auditeurProprietePreexistant}, comptage événements={(compteurEvenementsActifs ? "actif" : "inactif (porte fermée ou élément non résolu : aucun auditeur ajouté, chemin jugé inchangé)")}");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                compteurPassesActif = false;
                ctx.Journal($"PASSES compteur {segment} : échec de démarrage ({ex.GetType().Name} : {ex.Message}) — comptage n/a, verdict inchangé");
            }
        }
        void ArreterCompteurPasses(string segment, long segmentMs)
        {
            try
            {
                if (!compteurPassesActif)
                {
                    ctx.Journal($"PASSES {segment} : compteur inactif, passes n/a (segment {segmentMs} ms) — verdict inchangé");
                    return;
                }
                try { if (compteurSurDebutOp != null) ctx.Zone.Dispatcher.Hooks.OperationStarted -= compteurSurDebutOp; } catch { }
                try { if (compteurSurLayout != null) combo.LayoutUpdated -= compteurSurLayout; } catch { }
                try { if (compteurElement != null && compteurSurStructure != null) System.Windows.Automation.Automation.RemoveStructureChangedEventHandler(compteurElement, compteurSurStructure); } catch { }
                try { if (compteurElement != null && compteurSurPropriete != null) System.Windows.Automation.Automation.RemoveAutomationPropertyChangedEventHandler(compteurElement, compteurSurPropriete); } catch { }
                compteurPassesActif = false;
                long invalidees = System.Threading.Interlocked.Read(ref compteurEvtInvalidees);
                long structure = System.Threading.Interlocked.Read(ref compteurEvtStructure);
                long propriete = System.Threading.Interlocked.Read(ref compteurEvtPropriete);
                long opsRender = System.Threading.Interlocked.Read(ref compteurOpsRender);
                long layouts = System.Threading.Interlocked.Read(ref compteurLayouts);
                string intervalles = "n/a (<2 invalidations horodatées)";
                System.Collections.Generic.List<long> horodatagesCopie;
                lock (compteurVerrou) horodatagesCopie = new System.Collections.Generic.List<long>(compteurHorodatages);
                if (horodatagesCopie.Count >= 2)
                {
                    horodatagesCopie.Sort();
                    var ecarts = new System.Collections.Generic.List<long>();
                    for (int i = 1; i < horodatagesCopie.Count; i++) ecarts.Add(horodatagesCopie[i] - horodatagesCopie[i - 1]);
                    ecarts.Sort();
                    intervalles = $"min {ecarts[0]} ms, médiane {ecarts[ecarts.Count / 2]} ms, max {ecarts[ecarts.Count - 1]} ms ({ecarts.Count} intervalles, horodatages plafonnés à 200)";
                }
                if (segment == "chargement")
                {
                    passesChargementMs = segmentMs; passesChargementInvalidees = invalidees; passesChargementStructure = structure;
                    passesChargementPropriete = propriete; passesChargementOpsRender = opsRender; passesChargementLayouts = layouts;
                    passesEvenementsChargement = compteurEvenementsActifs; passesIntervallesChargement = intervalles;
                }
                else
                {
                    passesReouvertureMs = segmentMs; passesReouvertureInvalidees = invalidees; passesReouvertureStructure = structure;
                    passesReouverturePropriete = propriete; passesReouvertureOpsRender = opsRender; passesReouvertureLayouts = layouts;
                    passesEvenementsReouverture = compteurEvenementsActifs; passesIntervallesReouverture = intervalles;
                }
                ctx.Journal($"PASSES {segment} : segment={segmentMs} ms, passes (ChildrenInvalidated)={(compteurEvenementsActifs ? invalidees.ToString() : "n/a")}, StructureChanged total={(compteurEvenementsActifs ? structure.ToString() : "n/a")}, PropertyChanged (Name/IsEnabled/IsOffscreen)={(compteurEvenementsActifs ? propriete.ToString() : "n/a")}, ops Render={opsRender}, LayoutUpdated combo={layouts}, intervalles entre invalidations : {intervalles} ; entrées GetChildrenCore directes : n/a (crochet librairie requis, non appliqué — proxy ChildrenInvalidated)");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                ctx.Journal($"PASSES {segment} : échec d'arrêt du compteur ({ex.GetType().Name} : {ex.Message}) — comptage n/a, verdict inchangé");
            }
        }
        JournaliserEtatListePerf(ctx, combo, "avant chargement");
        ctx.Etape("Chargement ItemsSource (50 000)");
        // Piège PERF-02 (lot 263, journal-seul) : CPU processus
        // du segment chargement, à opposer au mural. Local
        // 2026-12-13 (auditeurs réels) : chargement 13 358 ms
        // dont une op Background de 13 311 ms et 150 000
        // PropertyChanged livrés, cores/passe 36 ms — sans
        // cpuProc impossible de séparer « le processus
        // travaillait » (marche UIA en processus) de « le
        // processus attendait le client auditeur ».
        long cpuProc0ChargementPerf02 = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
        DemarrerCompteurPasses("chargement");
        var swSegmentChargementPasses = Stopwatch.StartNew();
        await ctx.ChronometrerAsync("Chargement ItemsSource (50 000)", async () =>
        {
            ctx.Chronometrer("Pose synchrone 50000 (PERF-02)", () => { combo.ItemsSource = elements; });
            JournaliserEtatListePerf(ctx, combo, "après pose sync, avant pompes");
            await ctx.ChronometrerAsync("Pompe DataBind chargement (PERF-02)", async () =>
            {
                await ctx.Zone.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.DataBind);
            });
            ctx.Journal($"Compteurs layout (après DataBind) : LayoutUpdated combo={layoutsCombo}");
            layoutsCombo = 0;
            JournaliserEtatListePerf(ctx, combo, "après pompe DataBind");
            await ctx.ChronometrerAsync("Pompe Render chargement (PERF-02)", async () =>
            {
                await ctx.Zone.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render);
            });
            ctx.Journal($"Compteurs layout (après Render) : LayoutUpdated combo={layoutsCombo}");
            layoutsCombo = 0;
            JournaliserEtatListePerf(ctx, combo, "après pompe Render");
            await ctx.PomperAvecCompteursF50000Async("Pompe après chargement 50 000");
            ctx.Journal($"Compteurs layout (après Background) : LayoutUpdated combo={layoutsCombo}");
            layoutsCombo = 0;
            JournaliserEtatListePerf(ctx, combo, "après pompe Background");
            ctx.CompterConteneursF50000(combo, "PERF-02 après pompe Background");
            ctx.Chronometrer("UpdateLayout chargement (PERF-02)", () => combo.UpdateLayout());
            JournaliserEtatListePerf(ctx, combo, "après UpdateLayout");
        });
        swSegmentChargementPasses.Stop();
        ArreterCompteurPasses("chargement", swSegmentChargementPasses.ElapsedMilliseconds);
        ctx.Journal($"PIEGE-PERF02 chargement cpuProcMs={(long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds - cpuProc0ChargementPerf02} muralMs={swSegmentChargementPasses.ElapsedMilliseconds} (cpuProc << mural = attente client auditeur ; cpuProc ≈ mural = travail en processus)");
        combo.LayoutUpdated -= surLayoutCombo;

        ctx.Etape("Ouverture du dropdown");
        await ctx.ChronometrerAsync("Ouverture du dropdown", async () =>
        {
            combo.IsDropDownOpen = true;
            await ctx.PomperSurveilleAsync("Pompe après ouverture");
            combo.UpdateLayout();
        });
        ctx.Journal($"IsDropDownOpen après ouverture : {combo.IsDropDownOpen} (DropDownOpened ×{ouvertures})");
        ctx.Verifier(combo.IsDropDownOpen, "Le dropdown ne s'est pas ouvert par pose de IsDropDownOpen");

        // Frappe filtre : le champ éditable interne refiltre la vue à chaque caractère.
        var champ = FabriqueStress.TrouverDescendant<TextBox>(combo);
        if (champ == null)
        {
            ctx.Journal("⚠ Champ éditable interne introuvable dans l'arbre visuel : frappe filtre non simulable (constat potentiel).");
        }
        else
        {
            champ.Focus();
            await ctx.PomperAsync();
            const string cible = "Produit 4999";
            for (int n = 1; n <= cible.Length; n++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                string prefixe = cible[..n];
                await ctx.ChronometrerAsync($"Frappe filtre « {prefixe} »", async () =>
                {
                    champ.Text = prefixe;
                    await ctx.PomperAsync();
                });
            }
            ctx.Journal($"Après frappe : IsDropDownOpen={combo.IsDropDownOpen}, texte du champ=« {champ.Text} »");
            ctx.Verifier(combo.IsDropDownOpen, "Le dropdown s'est fermé pendant la frappe filtre");
        }

        await ctx.ChronometrerAsync("Fermeture du dropdown", async () =>
        {
            combo.IsDropDownOpen = false;
            await ctx.PomperAsync();
        });
        ctx.Verifier(!combo.IsDropDownOpen, "IsDropDownOpen encore vrai après fermeture");
        ctx.Verifier(fermetures >= 1, $"DropDownClosed jamais levé (fermetures={fermetures})");

        ctx.Etape("SelectedIndex = 49999");
        changements = 0;
        ctx.Chronometrer("SelectedIndex = 49999", () => combo.SelectedIndex = 49999);
        await ctx.PomperSurveilleAsync("Pompe après SelectedIndex 49999");
        ctx.Journal($"SelectedIndex relu : {combo.SelectedIndex}, SelectedItem : {combo.SelectedItem}, SelectionChanged ×{changements}");
        ctx.VerifierEgal(49999, combo.SelectedIndex, "SelectedIndex lointain");
        ctx.VerifierEgal<object?>(elements[49999], combo.SelectedItem, "SelectedItem lointain");

        DemarrerCompteurPasses("réouverture");
        var swSegmentReouverturePasses = Stopwatch.StartNew();
        await ctx.ChronometrerAsync("Réouverture sur la sélection lointaine", async () =>
        {
            combo.IsDropDownOpen = true;
            await ctx.PomperAsync();
            combo.UpdateLayout();
        });
        swSegmentReouverturePasses.Stop();
        ArreterCompteurPasses("réouverture", swSegmentReouverturePasses.ElapsedMilliseconds);
        ChronoAudit("Jusqu'à la réouverture (chronos fins ci-dessus)");
        ctx.Verifier(combo.IsDropDownOpen, "Réouverture impossible après sélection lointaine");

        combo.SelectedIndex = 0;
        await ctx.PomperAsync();
        ctx.VerifierEgal(0, combo.SelectedIndex, "SelectedIndex revenu à 0");
        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
        await ctx.CompteursFamille50000Async(elements, "PERF-02");

        // Piège famille « grosse source 50 000 » (2026-12-09,
        // journal-seul) : les 3 Gels locaux de Samuel
        // (PERF-02 314 s, SEC-39 168 s, L4B-04 67 s ; CI OK)
        // siègent dans la pompe Background après pose, avec
        // auditeurs UIA présents. Hypothèse : la marche
        // UpdateSubtree du client UIA descend dans les
        // 50 000 peers virtuels (VAL-65 B) et paie une
        // réalisation de conteneur par peer (budget UIA
        // reposé à 1 par lecture, EstSelectionnableUIA).
        // Phases : A chargement sans lecture client,
        // B marche client réelle (AutomationElement) n°1,
        // C marche n°2 (cache chaud), D témoin ComboBox
        // natif même protocole, E FindItemByProperty par
        // nom du dernier item. Temps du piège exclu de la
        // durée jugée ; aucune assertion, aucun verdict.
        {
            var chronoPiege = Stopwatch.StartNew();
            ctx.Journal("PIEGE-50000 seuils pré-enregistrés : réalisation prouvée si B >= 10×C et conteneurs réalisés après B >= 90 % de l'échantillon ; coût propre librairie si (B-D)/B >= 50 % ; parité native si (B-D)/B <= 20 % ; FindItemByProperty quadratique si E >= 5000 ms (linéaire attendu < 500 ms).");
            ctx.Journal("PASSES seuils pré-enregistrés : passes >= 20 et cores/passe ≈ 300 ms (bande 150-600 ms) => levier coalescence prouvé (regrouper les invalidations peer pendant chargement et sélection) ; passes <= 3 et coût/peer client ≈ 140 µs (bande 100-200 µs, coût brut segment/50 000) => coût de contrat dominant, dossier d'exposition pour Samuel, aucun correctif sans verdict ; passes = ChildrenInvalidated du combo jugé (proxy harnais des entrées GetChildrenCore, crochet librairie non appliqué) ; cores/passe = descente simulée journal-seul phase P ; comptage événements inactif si aucun auditeur préexistant (CI : NON JUGÉ par construction).");
            long aMs = -1, bMs = -1, cMs = -1, dMs = -1, eMs = -1, eNatifMs = -1;
            int realisesAvantB = -1, realisesApresB = -1, enfantsB = -1, enfantsD = -1;

            int CompterRealisesEchantillon(ComboBoxCustom c)
            {
                try
                {
                    ListBox? liste = c.Template?.FindName("PART_ListBox", c) as ListBox;
                    if (liste == null) return -1;
                    int realises = 0;
                    for (int i = 0; i < 50000; i += 5000)
                        if (liste.ItemContainerGenerator.ContainerFromIndex(i) != null) realises++;
                    return realises;
                }
                catch { return -1; }
            }

            (long DureeMs, int Enfants) MarcheClient(string automationId, string etiquette)
            {
                var sw = Stopwatch.StartNew();
                int enfants = 0;
                try
                {
                    ctx.Journal($"PIEGE-50000 {etiquette} : résolution directe de l'élément (fenêtre + DFS élagué, plafond 15 000 ms) en cours");
                    var racine = ResoudreElementParIdDirect(automationId, etiquette);
                    if (racine == null)
                    {
                        ctx.Journal($"PIEGE-50000 {etiquette} : élément introuvable ({automationId})");
                        return (-1, -1);
                    }
                    var marcheur = System.Windows.Automation.TreeWalker.RawViewWalker;
                    long dernierBloc = 0;
                    ctx.Journal($"PIEGE-50000 {etiquette} : premier enfant (GetFirstChild) en cours");
                    var enfant = marcheur.GetFirstChild(racine);
                    while (enfant != null)
                    {
                        ctx.Annulation.ThrowIfCancellationRequested();
                        _ = enfant.GetCurrentPropertyValue(System.Windows.Automation.AutomationElement.NameProperty);
                        _ = enfant.GetCurrentPropertyValue(System.Windows.Automation.AutomationElement.IsEnabledProperty);
                        _ = enfant.GetCurrentPropertyValue(System.Windows.Automation.AutomationElement.IsOffscreenProperty);
                        enfants++;
                        if (enfants % 1000 == 0)
                        {
                            long t = sw.ElapsedMilliseconds;
                            ctx.Journal($"PIEGE-50000 {etiquette} : {enfants} enfants lus, bloc {t - dernierBloc} ms");
                            dernierBloc = t;
                        }
                        enfant = marcheur.GetNextSibling(enfant);
                    }
                }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-50000 {etiquette} : échec de marche après {enfants} enfants ({ex.GetType().Name} : {ex.Message})");
                    return (-1, enfants);
                }
                sw.Stop();
                return (sw.ElapsedMilliseconds, enfants);
            }

            try
            {
                var comboPiege = new ComboBoxCustom { Width = 380, IsEditable = true, MaxDropDownHeight = 320 };
                System.Windows.Automation.AutomationProperties.SetAutomationId(comboPiege, "PERF02-PIEGE50000");
                ctx.Zone.Children.Add(comboPiege);
                await ctx.PomperAsync();

                var swA = Stopwatch.StartNew();
                comboPiege.ItemsSource = elements;
                await ctx.PomperAvecCompteursF50000Async("PIEGE-50000 A pompe après chargement");
                swA.Stop();
                aMs = swA.ElapsedMilliseconds;
                realisesAvantB = CompterRealisesEchantillon(comboPiege);
                ctx.Journal($"PIEGE-50000 A chargement sans client : {aMs} ms ; conteneurs réalisés (échantillon /10) avant marche : {realisesAvantB}");

                (bMs, enfantsB) = MarcheClient("PERF02-PIEGE50000", "B marche client n°1");
                realisesApresB = CompterRealisesEchantillon(comboPiege);
                ctx.Journal($"PIEGE-50000 B marche client n°1 : {bMs} ms, {enfantsB} enfants ; conteneurs réalisés (échantillon /10) après marche : {realisesApresB}");

                (cMs, _) = MarcheClient("PERF02-PIEGE50000", "C marche client n°2");
                ctx.Journal($"PIEGE-50000 C marche client n°2 (cache chaud) : {cMs} ms");

                var comboNatif = new System.Windows.Controls.ComboBox { Width = 380, IsEditable = true, MaxDropDownHeight = 320 };
                System.Windows.Automation.AutomationProperties.SetAutomationId(comboNatif, "PERF02-PIEGE50000-NATIF");
                ctx.Zone.Children.Add(comboNatif);
                await ctx.PomperAsync();
                var swD = Stopwatch.StartNew();
                comboNatif.ItemsSource = elements;
                await ctx.PomperAvecCompteursF50000Async("PIEGE-50000 D pompe témoin natif");
                swD.Stop();
                long dChargementMs = swD.ElapsedMilliseconds;
                (dMs, enfantsD) = MarcheClient("PERF02-PIEGE50000-NATIF", "D marche témoin natif");
                ctx.Journal($"PIEGE-50000 D témoin natif : chargement {dChargementMs} ms, marche {dMs} ms, {enfantsD} enfants");

                try
                {
                    var swE = Stopwatch.StartNew();
                    var peerPiege = System.Windows.Automation.Peers.FrameworkElementAutomationPeer.FromElement(comboPiege)
                        as System.Windows.Automation.Provider.IItemContainerProvider;
                    var trouve = peerPiege?.FindItemByProperty(null,
                        System.Windows.Automation.AutomationElementIdentifiers.NameProperty.Id, "Produit 49999");
                    swE.Stop();
                    eMs = swE.ElapsedMilliseconds;
                    ctx.Journal($"PIEGE-50000 E FindItemByProperty (Produit 49999) : {eMs} ms, trouvé={(trouve != null)}");
                }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-50000 E FindItemByProperty : échec ({ex.GetType().Name} : {ex.Message})");
                }
                try
                {
                    var swEN = Stopwatch.StartNew();
                    var peerNatif = System.Windows.Automation.Peers.FrameworkElementAutomationPeer.FromElement(comboNatif)
                        as System.Windows.Automation.Provider.IItemContainerProvider;
                    var trouveNatif = peerNatif?.FindItemByProperty(null,
                        System.Windows.Automation.AutomationElementIdentifiers.NameProperty.Id, "Produit 49999");
                    swEN.Stop();
                    eNatifMs = swEN.ElapsedMilliseconds;
                    ctx.Journal($"PIEGE-50000 E témoin natif FindItemByProperty : {eNatifMs} ms, trouvé={(trouveNatif != null)}");
                }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-50000 E témoin natif : échec ({ex.GetType().Name} : {ex.Message})");
                }

                // Piège M1a itération 2 — combo RENDU
                // (2026-12-09, journal-seul) : au journal
                // 133 les combos du piège n'étaient pas
                // rendus (templateApplique=False, panneau
                // absent, générateur NotStarted) : dans cet
                // état RealiserConteneur décrémente le
                // budget puis GenerateNext rend null sans
                // panneau, et SondeStyleConteneur rend
                // null budget consommé — IsEnabled coûtait
                // 7-31 µs et M1a restait NON JUGÉ. Ici le
                // combo est rendu de force (ouverture +
                // fermeture) avant les lectures : le même
                // appel peut alors générer pour vrai ou
                // tomber dans la sonde _hoteSonde (Measure
                // d'un ListBox hôte, ~ms/item). Le
                // quadratique FindItemByProperty corrigé
                // au push 134 est mesuré à part (E-rendu)
                // pour ne pas le confondre avec le budget
                // de réalisation. Aucune assertion : les
                // seuils ci-dessous décident la lecture du
                // journal, pas le verdict du scénario.
                // Chaque phase R a son propre filet : un
                // échec d'instrument est journalisé et la
                // phase suivante continue ; seule
                // l'annulation du runner remonte. Le
                // retrait des combos plus bas reste donc
                // exécuté même si une phase R échoue.
                ctx.Journal("PIEGE-50000-R seuils pré-enregistrés : M1a CONFIRMÉ si conteneurs réalisés croissent par bloc pendant la marche fermée rendue ET IsEnabled 1re lecture >= 1000 µs sur indices non réalisés ; RÉFUTÉ si conteneurs stables ET IsEnabled < 100 µs ; coût par lecture sans croissance liste = sonde _hoteSonde suspectée (budget borne les deux) ; état non rendu (template/panneau/générateur) = NON JUGÉ (validité de sonde), jamais une réfutation.");
                bool validiteRenduR = false;
                ListBox? listeR = null;
                long isEnabledMaxNonRealiseR = -1;
                int realisesEchantillonAvantR = -1, realisesEchantillonApresR = -1;
                long marcheRMs = -1, marcheRExtrapoleeMs = -1;
                int marcheREnfants = -1, croissanceMarcheR = -1;
                long eRenduMs = -1, eRenduNatifMs = -1;
                long marcheNativeRMs = -1;
                int marcheNativeREnfants = -1;

                // Marche client rendue fermée, par blocs de
                // 500 enfants : le temps de marche du bloc
                // exclut le comptage des conteneurs
                // (ContainerFromIndex ne réalise rien, il
                // lit le générateur ; compté à part et
                // soustrait). La croissance par bloc
                // (réalisés après bloc − avant bloc, sur
                // les indices du bloc) est le discriminant
                // M1a : une réalisation par lecture fait
                // croître les conteneurs pendant la
                // marche ; la sonde _hoteSonde, elle, coûte
                // sans rien réaliser dans la liste. Plafond
                // pré-enregistré : 20 000 ms de marche
                // cumulée ou 10 000 enfants (une marche M1a
                // pleine ferait ~300 s, le Timeout du
                // scénario est 90 s) ; l'extrapolation
                // ms/enfant × 50 000 remplace la marche
                // complète. La marche ne passe pas par
                // FindItemByProperty (TreeWalker + lectures
                // de propriétés seulement) : le coût
                // E-rendu mesuré à part ne la contamine
                // pas. Les indices de bloc sont les
                // ordinaux des enfants lus : en liste
                // fermée les enfants exposés sont les
                // peers items (VAL-65 B) ; un enfant
                // non-item décalerait les plages, la
                // croissance resterait mesurée sur des
                // plages fixes marchées dans l'ordre.
                (long MarcheMs, int Enfants, int Croissance, long ExtrapoleeMs) MarcheRendeeR(string automationId, string etiquette, ListBox? listeComptage, long plafondMs = 20000)
                {
                    long marcheCumuleeMs = 0;
                    int enfants = 0, croissanceTotale = 0;
                    bool comptagePossible = listeComptage != null;
                    try
                    {
                        ctx.Journal($"PIEGE-50000-R {etiquette} : résolution directe de l'élément (fenêtre + DFS élagué, plafond {plafondMs} ms) en cours");
                        var racine = ResoudreElementParIdDirect(automationId, etiquette, plafondMs);
                        if (racine == null)
                        {
                            ctx.Journal($"PIEGE-50000-R {etiquette} : élément introuvable ({automationId}) — validité de sonde à re-prouver");
                            return (-1, -1, -1, -1);
                        }
                        var marcheur = System.Windows.Automation.TreeWalker.RawViewWalker;
                        ctx.Journal($"PIEGE-50000-R {etiquette} : premier enfant (GetFirstChild) en cours");
                        var enfant = marcheur.GetFirstChild(racine);
                        int bloc = 0;
                        bool plafondAtteint = false;
                        while (enfant != null && !plafondAtteint)
                        {
                            ctx.Annulation.ThrowIfCancellationRequested();
                            int debutBloc = bloc * 500;
                            int finBloc = Math.Min(debutBloc + 500, 50000);
                            int realisesAvantBloc = -1;
                            long comptageMs = 0;
                            if (comptagePossible)
                            {
                                var swComptageAvant = Stopwatch.StartNew();
                                realisesAvantBloc = 0;
                                for (int i = debutBloc; i < finBloc; i++)
                                    if (listeComptage!.ItemContainerGenerator.ContainerFromIndex(i) != null) realisesAvantBloc++;
                                swComptageAvant.Stop();
                                comptageMs += swComptageAvant.ElapsedMilliseconds;
                            }
                            long debutSegment = Stopwatch.GetTimestamp();
                            int enfantsBloc = 0;
                            while (enfant != null && enfantsBloc < 500)
                            {
                                ctx.Annulation.ThrowIfCancellationRequested();
                                _ = enfant.GetCurrentPropertyValue(System.Windows.Automation.AutomationElement.NameProperty);
                                _ = enfant.GetCurrentPropertyValue(System.Windows.Automation.AutomationElement.IsEnabledProperty);
                                _ = enfant.GetCurrentPropertyValue(System.Windows.Automation.AutomationElement.IsOffscreenProperty);
                                enfants++;
                                enfantsBloc++;
                                enfant = marcheur.GetNextSibling(enfant);
                                long segmentMs = (Stopwatch.GetTimestamp() - debutSegment) * 1000 / Stopwatch.Frequency;
                                if (marcheCumuleeMs + segmentMs >= plafondMs || enfants >= 10000)
                                {
                                    plafondAtteint = true;
                                    break;
                                }
                            }
                            long blocMs = (Stopwatch.GetTimestamp() - debutSegment) * 1000 / Stopwatch.Frequency;
                            marcheCumuleeMs += blocMs;
                            int realisesApresBloc = -1, croissanceBloc = 0;
                            if (comptagePossible)
                            {
                                var swComptageApres = Stopwatch.StartNew();
                                realisesApresBloc = 0;
                                for (int i = debutBloc; i < finBloc; i++)
                                    if (listeComptage!.ItemContainerGenerator.ContainerFromIndex(i) != null) realisesApresBloc++;
                                swComptageApres.Stop();
                                comptageMs += swComptageApres.ElapsedMilliseconds;
                                croissanceBloc = realisesApresBloc - realisesAvantBloc;
                                croissanceTotale += croissanceBloc;
                            }
                            ctx.Journal($"PIEGE-50000-R {etiquette} bloc {bloc} indices [{debutBloc}..{finBloc - 1}] : marche {blocMs} ms (comptage {comptageMs} ms exclu), réalisés bloc {(comptagePossible ? $"{realisesAvantBloc} -> {realisesApresBloc} (croissance {croissanceBloc})" : "n/a (liste de comptage absente)")}, cumul marche {marcheCumuleeMs} ms, enfants {enfants}");
                            bloc++;
                        }
                        long extrapolee = enfants > 0 ? marcheCumuleeMs * 50000L / enfants : -1;
                        ctx.Journal($"PIEGE-50000-R {etiquette} : {(plafondAtteint ? $"arrêt au plafond pré-enregistré ({plafondMs} ms de marche cumulée ou 10 000 enfants)" : "marche complète")} ; {marcheCumuleeMs} ms pour {enfants} enfants, extrapolée {extrapolee} ms pour 50 000 ; croissance conteneurs pendant la marche : {(comptagePossible ? croissanceTotale.ToString() : "n/a")}");
                        return (marcheCumuleeMs, enfants, comptagePossible ? croissanceTotale : -1, extrapolee);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        ctx.Journal($"PIEGE-50000-R {etiquette} : échec de marche après {enfants} enfants ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
                        return (-1, enfants, -1, -1);
                    }
                }

                // R1 — Rendu forcé du combo librairie :
                // ouverture + fermeture complètes pour que
                // template, panneau virtualisant et
                // générateur existent avant les lectures.
                // Sans ce rendu, le journal 133 a montré
                // que la sonde ne peut pas observer M1a
                // (GenerateNext rend null sans panneau) :
                // la validité est donc journalisée
                // composante par composante, et un état
                // non rendu vaudra NON JUGÉ, jamais une
                // réfutation.
                try
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    comboPiege.ApplyTemplate();
                    comboPiege.UpdateLayout();
                    comboPiege.IsDropDownOpen = true;
                    await ctx.PomperAsync();
                    comboPiege.UpdateLayout();
                    comboPiege.IsDropDownOpen = false;
                    await ctx.PomperAsync();
                    comboPiege.UpdateLayout();
                    JournaliserEtatListePerf(ctx, comboPiege, "PIEGE-R après rendu forcé");
                    listeR = comboPiege.Template?.FindName("PART_ListBox", comboPiege) as ListBox;
                    bool listePresente = listeR != null;
                    bool enfantsListe = listeR != null && VisualTreeHelper.GetChildrenCount(listeR) > 0;
                    VirtualizingStackPanel? panneauR = listeR != null ? FabriqueStress.TrouverDescendant<VirtualizingStackPanel>(listeR) : null;
                    System.Windows.Controls.Primitives.GeneratorStatus? statutGenerateur = listeR?.ItemContainerGenerator.Status;
                    bool generateurDemarre = statutGenerateur != null && statutGenerateur != System.Windows.Controls.Primitives.GeneratorStatus.NotStarted;
                    validiteRenduR = listePresente && enfantsListe && panneauR != null && generateurDemarre;
                    ctx.Journal($"PIEGE-50000-R validité rendu : liste PART_ListBox={(listePresente ? "présente" : "absente")}, enfants visuels liste={(enfantsListe ? VisualTreeHelper.GetChildrenCount(listeR!).ToString() : "0")}, panneau VirtualizingStackPanel={(panneauR == null ? "absent" : "présent")}, générateur={statutGenerateur} ; validiteRendu={validiteRenduR}{(validiteRenduR ? "" : " — état non rendu : M1a NON JUGÉ (validité de sonde), jamais une réfutation")}");
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-50000-R rendu forcé : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
                }

                // R2 — IsEnabled par index, cores directs
                // sur les peers items du combo rendu,
                // AVANT la marche : la 1re lecture porte
                // le coût de réalisation (ou de sonde),
                // la 2e lit le cache de verdicts. Lecture
                // unique chronométrée en ticks, jamais
                // une moyenne ×5 : moyenner effacerait
                // exactement le signal M1a. Le conteneur
                // avant/après sépare la génération réelle
                // (conteneur apparu) du coût sans
                // génération (sonde _hoteSonde suspectée).
                try
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    var swEnfantsR = Stopwatch.StartNew();
                    var enfantsPeersR = System.Windows.Automation.Peers.FrameworkElementAutomationPeer.FromElement(comboPiege)?.GetChildren();
                    swEnfantsR.Stop();
                    var peersItemsR = enfantsPeersR?.OfType<ComboBoxItemCustomAutomationPeer>().ToList();
                    ctx.Journal($"PIEGE-50000-R peers : GetChildren={(enfantsPeersR == null ? "null (peer absent ou aucun enfant exposé)" : enfantsPeersR.Count + " enfants")} en {swEnfantsR.ElapsedMilliseconds} ms, peers items={(peersItemsR == null ? "n/a" : peersItemsR.Count.ToString())}");
                    if (peersItemsR == null || peersItemsR.Count == 0 || listeR == null)
                    {
                        ctx.Journal("PIEGE-50000-R IsEnabled par index : sonde impossible (peers items ou liste absents) — validité de sonde à re-prouver, M1a NON JUGÉ sur cette phase");
                    }
                    else
                    {
                        foreach (int idx in new[] { 0, 999, 4999, 12499, 24999, 37499, 49999 })
                        {
                            ctx.Annulation.ThrowIfCancellationRequested();
                            if (idx >= peersItemsR.Count)
                            {
                                ctx.Journal($"PIEGE-50000-R index {idx} : peer absent (peers items={peersItemsR.Count})");
                                continue;
                            }
                            try
                            {
                                ComboBoxItemCustomAutomationPeer peerR = peersItemsR[idx];
                                bool conteneurAvant = listeR.ItemContainerGenerator.ContainerFromIndex(idx) != null;
                                long t0 = Stopwatch.GetTimestamp();
                                bool actif1 = peerR.IsEnabled();
                                long us1 = (Stopwatch.GetTimestamp() - t0) * 1000000 / Stopwatch.Frequency;
                                long t1 = Stopwatch.GetTimestamp();
                                bool actif2 = peerR.IsEnabled();
                                long us2 = (Stopwatch.GetTimestamp() - t1) * 1000000 / Stopwatch.Frequency;
                                bool conteneurApres = listeR.ItemContainerGenerator.ContainerFromIndex(idx) != null;
                                if (!conteneurAvant && us1 > isEnabledMaxNonRealiseR) isEnabledMaxNonRealiseR = us1;
                                ctx.Journal($"PIEGE-50000-R index {idx} : IsEnabled 1re lecture={us1} µs (valeur={actif1}), 2e lecture={us2} µs (valeur={actif2}), conteneur avant={conteneurAvant} après={conteneurApres}");
                            }
                            catch (OperationCanceledException) { throw; }
                            catch (Exception ex)
                            {
                                ctx.Journal($"PIEGE-50000-R index {idx} : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
                            }
                        }
                    }
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-50000-R IsEnabled par index : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
                }

                // R3 — Marche client rendue fermée : c'est
                // le geste du client UIA local (descente
                // RawView + lectures par enfant) rejoué
                // sur le combo rendu. L'échantillon de
                // conteneurs avant/après encadre la
                // marche ; la croissance par bloc, elle,
                // attribue chaque réalisation au bloc
                // qui l'a déclenchée.
                try
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    realisesEchantillonAvantR = CompterRealisesEchantillon(comboPiege);
                    ctx.Journal($"PIEGE-50000-R marche rendue : conteneurs réalisés (échantillon /10) avant marche : {realisesEchantillonAvantR} ; la marche ne passe pas par FindItemByProperty (TreeWalker + lectures Name/IsEnabled/IsOffscreen seulement)");
                    (marcheRMs, marcheREnfants, croissanceMarcheR, marcheRExtrapoleeMs) = MarcheRendeeR("PERF02-PIEGE50000", "marche rendue librairie", listeR);
                    realisesEchantillonApresR = CompterRealisesEchantillon(comboPiege);
                    ctx.Journal($"PIEGE-50000-R marche rendue : conteneurs réalisés (échantillon /10) après marche : {realisesEchantillonApresR}");
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-50000-R marche rendue : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
                }

                // R4 — FindItemByProperty sur le combo
                // rendu, mesuré séparément : son coût
                // (O(n) depuis le push 134) ne doit pas
                // être confondu avec le budget de
                // réalisation, et la marche R3 ne passe
                // pas par ce chemin.
                try
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    var swER = Stopwatch.StartNew();
                    var peerER = System.Windows.Automation.Peers.FrameworkElementAutomationPeer.FromElement(comboPiege)
                        as System.Windows.Automation.Provider.IItemContainerProvider;
                    var trouveR = peerER?.FindItemByProperty(null,
                        System.Windows.Automation.AutomationElementIdentifiers.NameProperty.Id, "Produit 49999");
                    swER.Stop();
                    eRenduMs = swER.ElapsedMilliseconds;
                    ctx.Journal($"PIEGE-50000-R E-rendu FindItemByProperty (Produit 49999, combo rendu) : {eRenduMs} ms, trouvé={(trouveR != null)} ; coût désormais O(n) après le push 134, distinct du budget de réalisation");
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-50000-R E-rendu : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
                }

                // R5 — Témoin natif rendu apparié : même
                // forçage de rendu, même marche plafonnée,
                // même E-rendu. La ListBox native vit
                // dans le popup (arbre visuel séparé) : la
                // recherche descendante depuis le combo
                // peut la manquer même rendue, on cherche
                // donc aussi via PART_Popup.Child et les
                // deux voies sont journalisées telles
                // quelles. Le ComboBox natif fermé
                // n'expose pas ses items : une marche
                // native d'~1 enfant est le discriminant
                // d'exposition, pas un coût par item.
                try
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    ctx.Etape("PIEGE-R natif");
                    var swR5Natif = Stopwatch.StartNew();
                    ctx.Journal("PIEGE-R natif : sous-phase témoin natif rendu, plafond propre 15 000 ms, progression journalisée à chaque sous-étape — réparation du Gel artefact du journal local 142637 (50 s de silence dans cette sous-phase)");
                    comboNatif.ApplyTemplate();
                    comboNatif.UpdateLayout();
                    comboNatif.IsDropDownOpen = true;
                    ctx.Journal("PIEGE-R natif : pompe après ouverture (rendu forcé) en cours");
                    await ctx.PomperAsync();
                    ctx.Journal($"PIEGE-R natif : pompe après ouverture terminée ({swR5Natif.ElapsedMilliseconds} ms cumulées)");
                    comboNatif.UpdateLayout();
                    comboNatif.IsDropDownOpen = false;
                    ctx.Journal("PIEGE-R natif : pompe après fermeture (rendu forcé) en cours");
                    await ctx.PomperAsync();
                    ctx.Journal($"PIEGE-R natif : pompe après fermeture terminée ({swR5Natif.ElapsedMilliseconds} ms cumulées)");
                    comboNatif.UpdateLayout();
                    ListBox? listeNatifR = FabriqueStress.TrouverDescendant<ListBox>(comboNatif);
                    string voieListeNatif = "descendante directe";
                    if (listeNatifR == null && comboNatif.Template?.FindName("PART_Popup", comboNatif) is System.Windows.Controls.Primitives.Popup popupNatif && popupNatif.Child != null)
                    {
                        listeNatifR = FabriqueStress.TrouverDescendant<ListBox>(popupNatif.Child);
                        voieListeNatif = "via PART_Popup.Child";
                    }
                    ctx.Journal("PIEGE-R natif : lecture GetChildren du peer natif rendu en cours (50 001 enfants attendus)");
                    var enfantsNatifR = System.Windows.Automation.Peers.FrameworkElementAutomationPeer.FromElement(comboNatif)?.GetChildren();
                    ctx.Journal($"PIEGE-50000-R témoin natif rendu : liste={(listeNatifR == null ? "introuvable" : listeNatifR.Items.Count + " items")} ({voieListeNatif}), générateur={listeNatifR?.ItemContainerGenerator.Status}, enfants exposés par le peer fermé rendu={(enfantsNatifR == null ? "null (0 enfant exposé)" : enfantsNatifR.Count.ToString())}");
                    if (swR5Natif.ElapsedMilliseconds > 15000)
                    {
                        ctx.Journal($"PIEGE-R natif : plafond propre 15 000 ms atteint ({swR5Natif.ElapsedMilliseconds} ms) avant la marche — marche et E-rendu-natif sautés (journal-seul, verdict inchangé)");
                    }
                    else
                    {
                        (marcheNativeRMs, marcheNativeREnfants, _, _) = MarcheRendeeR("PERF02-PIEGE50000-NATIF", "marche rendue native", listeNatifR, 15000);
                        ctx.Journal($"PIEGE-50000-R témoin natif rendu : marche {marcheNativeRMs} ms pour {marcheNativeREnfants} enfants — un compte d'enfants ~1 est le discriminant d'exposition natif (le ComboBox natif fermé n'expose pas ses items), pas un coût par item");
                        if (swR5Natif.ElapsedMilliseconds > 15000)
                        {
                            ctx.Journal($"PIEGE-R natif : plafond propre 15 000 ms atteint ({swR5Natif.ElapsedMilliseconds} ms) avant E-rendu-natif — E-rendu-natif sauté (journal-seul, verdict inchangé)");
                        }
                        else
                        {
                            ctx.Journal("PIEGE-R natif : E-rendu-natif FindItemByProperty en cours");
                            var swENR = Stopwatch.StartNew();
                            var peerENR = System.Windows.Automation.Peers.FrameworkElementAutomationPeer.FromElement(comboNatif)
                                as System.Windows.Automation.Provider.IItemContainerProvider;
                            var trouveNR = peerENR?.FindItemByProperty(null,
                                System.Windows.Automation.AutomationElementIdentifiers.NameProperty.Id, "Produit 49999");
                            swENR.Stop();
                            eRenduNatifMs = swENR.ElapsedMilliseconds;
                            ctx.Journal($"PIEGE-50000-R E-rendu-natif FindItemByProperty (Produit 49999, natif rendu) : {eRenduNatifMs} ms, trouvé={(trouveNR != null)} ; coût O(n) distinct du budget de réalisation");
                        }
                    }
                    ctx.Journal($"PIEGE-R natif : sous-phase terminée en {swR5Natif.ElapsedMilliseconds} ms (plafond propre 15 000 ms, étape distincte « PIEGE-R natif »)");
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-50000-R témoin natif rendu : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
                }

                // R6 — Ligne discriminante finale, verdict
                // M1a calculé selon les seuils
                // pré-enregistrés en tête des phases R.
                // Une sonde qui n'a rien pu observer
                // (rendu invalide, marche sans enfant,
                // aucune lecture sur non-réalisé) vaut
                // NON JUGÉ : un instrument muet ne réfute
                // jamais un mécanisme.
                try
                {
                    string verdictM1aR;
                    if (!validiteRenduR || marcheREnfants <= 0 || isEnabledMaxNonRealiseR < 0)
                        verdictM1aR = "NON JUGÉ (validité)";
                    else if (croissanceMarcheR > 0 && isEnabledMaxNonRealiseR >= 1000)
                        verdictM1aR = "CONFIRMÉ";
                    else if (croissanceMarcheR == 0 && isEnabledMaxNonRealiseR < 100)
                        verdictM1aR = "RÉFUTÉ";
                    else if (croissanceMarcheR == 0 && isEnabledMaxNonRealiseR >= 1000)
                        verdictM1aR = "COÛT PAR LECTURE (sonde suspectée)";
                    else
                        verdictM1aR = "ZONE GRISE";
                    ctx.Journal($"PIEGE-50000-R discriminants : validiteRendu={validiteRenduR}, realises avant->apres marche (échantillon /10) {realisesEchantillonAvantR}->{realisesEchantillonApresR}, croissance par bloc (somme)={croissanceMarcheR}, IsEnabled 1re lecture max sur non-réalisés={isEnabledMaxNonRealiseR} µs, E-rendu={eRenduMs} ms, E-rendu-natif={eRenduNatifMs} ms, marche rendue={marcheRMs} ms pour {marcheREnfants} enfants (extrapolée {marcheRExtrapoleeMs} ms), marche native rendue={marcheNativeRMs} ms pour {marcheNativeREnfants} enfants ; verdict M1a : {verdictM1aR}");
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-50000-R discriminants : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
                }

                // Phase P — verdict passes (2026-12-09,
                // journal-seul) : cores/passe par descente
                // simulée sur les peers du combo piège
                // (cache chaud après B/C/R), puis verdict
                // par segment selon les seuils PASSES
                // pré-enregistrés en tête du piège. Temps
                // couvert par l'exclusion chronoPiege.
                try
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    double coresParPasseMs = -1;
                    var enfantsCoresP = System.Windows.Automation.Peers.FrameworkElementAutomationPeer.FromElement(comboPiege)?.GetChildren();
                    var peersCoresP = enfantsCoresP?.OfType<ComboBoxItemCustomAutomationPeer>().ToList();
                    if (peersCoresP == null || peersCoresP.Count == 0)
                    {
                        ctx.Journal("PASSES phase P : peers items du combo piège absents, cores/passe n/a — verdict passes NON JUGÉ (validité de sonde), verdict du scénario inchangé");
                    }
                    else
                    {
                        var swCoresP = Stopwatch.StartNew();
                        int traitesCoresP = 0;
                        foreach (ComboBoxItemCustomAutomationPeer peerP in peersCoresP)
                        {
                            ctx.Annulation.ThrowIfCancellationRequested();
                            try { _ = peerP.GetName(); _ = peerP.IsEnabled(); _ = peerP.IsOffscreen(); _ = peerP.GetItemStatus(); } catch { }
                            traitesCoresP++;
                            if (traitesCoresP % 5000 == 0)
                                ctx.Journal($"PASSES phase P descente cores : {traitesCoresP}/{peersCoresP.Count} peers, {swCoresP.ElapsedMilliseconds} ms");
                            if (traitesCoresP % 500 == 0 && swCoresP.ElapsedMilliseconds > 20000) break;
                        }
                        swCoresP.Stop();
                        coresParPasseMs = traitesCoresP > 0 ? (double)swCoresP.ElapsedMilliseconds * peersCoresP.Count / traitesCoresP : -1;
                        ctx.Journal($"PASSES phase P cores/passe : {traitesCoresP}/{peersCoresP.Count} peers en {swCoresP.ElapsedMilliseconds} ms (GetName+IsEnabled+IsOffscreen+GetItemStatus par peer, cache chaud après B/C/R), cores/passe extrapolée {coresParPasseMs:F0} ms");
                    }
                    if (bMs > 0 && enfantsB > 0)
                        ctx.Journal($"PASSES phase P coût client explicite (marche B) : {bMs * 1000.0 / enfantsB:F1} µs/enfant (COM incluse, {bMs} ms pour {enfantsB} enfants)");
                    void JournaliserVerdictPasses(string segment, long segmentMs, long invalidees, bool evenementsActifs, long opsRender, long layouts, string intervalles)
                    {
                        try
                        {
                            if (segmentMs < 0) { ctx.Journal($"PASSES verdict {segment} : segment n/a — NON JUGÉ, verdict du scénario inchangé"); return; }
                            double coutBrutParPeerUs = segmentMs * 1000.0 / 50000.0;
                            double passesEstimees = coresParPasseMs > 0 ? segmentMs / coresParPasseMs : -1;
                            double coutClientParPeerUs = invalidees > 0 && coresParPasseMs > 0 ? (segmentMs - invalidees * coresParPasseMs) * 1000.0 / (invalidees * 50000.0) : -1;
                            string verdictPasses;
                            if (!evenementsActifs) verdictPasses = "NON JUGÉ (aucun auditeur préexistant : comptage événements inactif par construction, porte fermée — aucun auditeur ajouté)";
                            else if (invalidees >= 20 && coresParPasseMs >= 150 && coresParPasseMs <= 600) verdictPasses = "levier coalescence PROUVÉ (passes >= 20 et cores/passe ≈ 300 ms)";
                            else if (invalidees <= 3 && coutBrutParPeerUs >= 100 && coutBrutParPeerUs <= 200) verdictPasses = "coût de contrat dominant (passes <= 3 et coût/peer client ≈ 140 µs) — aucun correctif sans verdict Samuel";
                            else verdictPasses = "ZONE GRISE (hors seuils pré-enregistrés ou proxies divergents — lire passes estimées et intervalles)";
                            ctx.Journal($"PASSES verdict {segment} : segment={segmentMs} ms, passes (ChildrenInvalidated)={(evenementsActifs ? invalidees.ToString() : "n/a")}, passes estimées (segment/cores)={(passesEstimees < 0 ? "n/a" : passesEstimees.ToString("F1"))}, cores/passe={(coresParPasseMs < 0 ? "n/a" : coresParPasseMs.ToString("F0") + " ms")}, coût brut/peer (1 passe)={coutBrutParPeerUs:F1} µs, coût client/peer net cores={(coutClientParPeerUs < 0 ? "n/a" : coutClientParPeerUs.ToString("F1") + " µs")}, ops Render={opsRender}, LayoutUpdated={layouts}, intervalles : {intervalles} ; {verdictPasses}");
                        }
                        catch (OperationCanceledException) { throw; }
                        catch (Exception ex) { ctx.Journal($"PASSES verdict {segment} : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé"); }
                    }
                    JournaliserVerdictPasses("chargement", passesChargementMs, passesChargementInvalidees, passesEvenementsChargement, passesChargementOpsRender, passesChargementLayouts, passesIntervallesChargement);
                    JournaliserVerdictPasses("réouverture", passesReouvertureMs, passesReouvertureInvalidees, passesEvenementsReouverture, passesReouvertureOpsRender, passesReouvertureLayouts, passesIntervallesReouverture);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    ctx.Journal($"PASSES phase P : échec d'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
                }

                ctx.Zone.Children.Remove(comboPiege);
                ctx.Zone.Children.Remove(comboNatif);
            }
            catch (Exception ex)
            {
                ctx.Journal($"PIEGE-50000 : échec global du piège ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
            }

            if (bMs > 0 && cMs > 0 && dMs >= 0)
            {
                double ratioBC = (double)bMs / Math.Max(1, cMs);
                double partLibrairie = (double)(bMs - dMs) / bMs * 100.0;
                ctx.Journal($"PIEGE-50000 discriminants : A={aMs} ms, B={bMs} ms, C={cMs} ms, D={dMs} ms, E={eMs} ms, E-natif={eNatifMs} ms ; B/C={ratioBC:F2}×, (B-D)/B={partLibrairie:F1} %, réalisés échantillon {realisesAvantB} -> {realisesApresB} /10, enfants B={enfantsB}, D={enfantsD}");
            }
            chronoPiege.Stop();
            ctx.ExclureTempsJournalSeul(chronoPiege.ElapsedMilliseconds, "piège famille 50000 PERF-02");
        }
    }
}

// ---------------------------------------------------------------------
// PERF-03 — AutoCompleteBoxCustom 50 000 suggestions
// ---------------------------------------------------------------------
public sealed class PerfAutoComplete50000 : ScenarioBase
{
    public override string Id => "PERF-03";
    public override string Groupe => "Performance";
    public override string Titre => "AutoComplete 50 000 suggestions : filtrage frappe par frappe";
    public override string Controle => "AutoCompleteBoxCustom";
    public override string Description =>
        "Tape « Suggestion 49999 » caractère par caractère sur 50 000 suggestions : chaque frappe est chronométrée " +
        "(le filtrage Contains parcourt toute la source). Inclut une frappe sans résultat (« zzz ») et l'effacement.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 : frappes mesurées
    // 1-49 ms par caractère en régime établi (première
    // frappe 441 ms au round 5 complet : échauffement du
    // filtre) ; total max 2 346 ms. Dominant : le filtrage
    // Contains O(n) par frappe sur 50 000 suggestions,
    // mesuré linéaire et faible. Seuil 20 000 sans mesure
    // à l'appui (×8,5 le max) : signalé, conservé comme
    // garde contre un filtre quadratique.
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var suggestions = Enumerable.Range(0, 50000).Select(i => $"Suggestion {i:00000}").ToList();
        var boite = new AutoCompleteBoxCustom { Width = 380 };
        ctx.Zone.Children.Add(boite);
        await ctx.PomperAsync();
        ctx.Journal($"MaxSuggestions (défaut) : {boite.MaxSuggestions}, FilterMode : {boite.FilterMode}");

        await ctx.ChronometrerAsync("Chargement ItemsSource (50 000)", async () =>
        {
            boite.ItemsSource = suggestions;
            await ctx.PomperAsync();
        });

        boite.Focus();
        await ctx.PomperAsync();
        ctx.Journal($"Focus obtenu : {boite.IsKeyboardFocused}");

        long totalFrappes = 0;
        const string cible = "Suggestion 49999";
        for (int n = 1; n <= cible.Length; n++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            string prefixe = cible[..n];
            totalFrappes += await ctx.ChronometrerAsync($"Frappe « {prefixe} »", async () =>
            {
                boite.Text = prefixe;
                await ctx.PomperAsync();
            });
            ctx.Journal($"  IsDropDownOpen={boite.IsDropDownOpen} après « {prefixe} »");
        }
        ctx.Journal($"Total des {cible.Length} frappes : {totalFrappes} ms");
        ctx.VerifierEgal(cible, boite.Text, "Texte final après frappe complète");
        if (!boite.IsDropDownOpen)
            ctx.Journal("⚠ Le dropdown ne s'est jamais ouvert pendant la frappe (focus ou filtrage : constat potentiel à vérifier visuellement).");

        await ctx.ChronometrerAsync("Frappe sans résultat « zzz »", async () =>
        {
            boite.Text = "zzz";
            await ctx.PomperAsync();
        });
        ctx.Journal($"Après « zzz » : IsDropDownOpen={boite.IsDropDownOpen}");

        await ctx.ChronometrerAsync("Effacement complet", async () =>
        {
            boite.Text = "";
            await ctx.PomperAsync();
        });
        ctx.VerifierEgal("", boite.Text, "Texte après effacement");
    }
}

// ---------------------------------------------------------------------
// PERF-04 — 500 contrôles mixtes : création, layout, thème, langue
// ---------------------------------------------------------------------
public sealed class Perf500Controles : ScenarioBase
{
    public override string Id => "PERF-04";
    public override string Groupe => "Performance";
    public override string Titre => "500 contrôles mixtes : création, layout, thème, langue";
    public override string Controle => "Tous (28 types en rotation)";
    public override string Description =>
        "Crée 500 contrôles de tous les types, mesure création + layout, puis une bascule de thème et une bascule " +
        "UiLanguage des RichTextBox présents. Dangereux : le premier layout de 500 contrôles peut figer l'interface " +
        "quelques secondes sur une machine lente (c'est le constat cherché).";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 : layout + rendu des
    // 500 contrôles mesurés 2 912-12 663 ms (dominant,
    // journaux 2026-12-05/06) ; création 9-36 ms, bascules
    // de thème 69-1 867 ms. Total max 14 769 ms. Seuil
    // 30 000 = max mesuré ×2, conservé : le premier layout
    // de 500 templates est le coût cherché.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? themeInitial = FabriqueStress.ThemeInitial();
        var defilement = new ScrollViewerCustom { Height = 430 };
        var panneau = new StackPanel();
        defilement.Content = panneau;
        ctx.Zone.Children.Add(defilement);
        await ctx.PomperAsync();

        try
        {
            long avant = ctx.Memoire();
            ctx.Chronometrer("Création de 500 contrôles mixtes", () =>
            {
                for (int i = 0; i < 500; i++)
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    panneau.Children.Add(FabriqueStress.CreerControleMixte(i));
                }
            });
            await ctx.ChronometrerAsync("Layout + rendu (500 contrôles)", async () =>
            {
                await ctx.PomperAsync();
                defilement.UpdateLayout();
            });
            ctx.VerifierEgal(500, panneau.Children.Count, "Nombre de contrôles créés");
            ctx.Journal($"Mémoire GC : {FabriqueStress.Kio(avant)} → {FabriqueStress.Kio(ctx.Memoire())}");

            await ctx.ChronometrerAsync("Bascule de thème Light → Dark (500 contrôles)", async () =>
            {
                ThemeManager.ApplyTheme("Dark");
                await ctx.PomperAsync();
                defilement.UpdateLayout();
            });
            ctx.VerifierEgal<string?>("Dark", ThemeManager.CurrentName, "Thème après bascule");

            await ctx.ChronometrerAsync("Bascule de thème Dark → Light", async () =>
            {
                ThemeManager.ApplyTheme("Light");
                await ctx.PomperAsync();
                defilement.UpdateLayout();
            });

            var riches = panneau.Children.OfType<RichTextBoxCustom>().ToList();
            ctx.Journal($"RichTextBoxCustom présents : {riches.Count}");
            ctx.Verifier(riches.Count > 0, "Aucun RichTextBoxCustom dans les 500 contrôles (rotation cassée ?)");
            await ctx.ChronometrerAsync($"Bascule UiLanguage fr → de ({riches.Count} RichTextBox)", async () =>
            {
                foreach (var r in riches) r.UiLanguage = "de";
                await ctx.PomperAsync();
                defilement.UpdateLayout();
            });
            ctx.Verifier(riches.All(r => r.UiLanguage == "de"), "UiLanguage non appliquée à tous les RichTextBox");
            await ctx.ChronometrerAsync("Bascule UiLanguage de → fr", async () =>
            {
                foreach (var r in riches) r.UiLanguage = "fr";
                await ctx.PomperAsync();
            });
        }
        finally
        {
            FabriqueStress.RestaurerTheme(themeInitial);
        }
    }
}

// ---------------------------------------------------------------------
// PERF-05 — Bascules ThemeManager ×100
// ---------------------------------------------------------------------
public sealed class PerfBasculesTheme : ScenarioBase
{
    public override string Id => "PERF-05";
    public override string Groupe => "Performance";
    public override string Titre => "Bascules de thème ×100 (Light/Dark/Green/Sunset) + mémoire";
    public override string Controle => "ThemeManager";
    public override string Description =>
        "100 bascules de thème en rotation sur 100 contrôles mixtes, pompage à chaque bascule : temps total, " +
        "compteur ThemeChanged exact (100), croissance mémoire nette après GC forcé (seuil 8 Mio).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 : 100 bascules de thème
    // mesurées 2 636-7 736 ms (chrono du scénario, dominant) ;
    // total max 11 757 ms. Coût : ré-évaluation des
    // ressources DynamicResource de 100 contrôles par
    // bascule + pompes. Seuil 20 000 = max mesuré + marge
    // ~70 %, conservé.
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? themeInitial = FabriqueStress.ThemeInitial();
        var defilement = FabriqueStress.CreerZoneMixte(100, out _);
        ctx.Zone.Children.Add(defilement);
        await ctx.PomperAsync();
        defilement.UpdateLayout();

        int evenements = 0;
        EventHandler<ThemeChangedEventArgs> compteur = (_, _) => evenements++;
        ThemeManager.ThemeChanged += compteur;
        try
        {
            long avant = ctx.MemoireApresCollecte();
            string[] noms = { "Light", "Dark", "Green", "Sunset" };
            await ctx.ChronometrerAsync("100 bascules de thème (avec pompage)", async () =>
            {
                for (int i = 0; i < 100; i++)
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    ThemeManager.ApplyTheme(noms[i % 4]);
                    await ctx.PomperAsync();
                }
            });
            ctx.Journal($"ThemeChanged levés : {evenements} / 100, thème final : {ThemeManager.CurrentName}");
            ctx.VerifierEgal(100, evenements, "Nombre d'événements ThemeChanged");
            ctx.VerifierEgal<string?>("Sunset", ThemeManager.CurrentName, "Thème final (rotation de 100)");

            long apres = ctx.MemoireApresCollecte();
            FabriqueStress.VerifierCroissance(ctx, avant, apres, FabriqueStress.SeuilBasculeOctets, "100 bascules de thème");
        }
        finally
        {
            ThemeManager.ThemeChanged -= compteur;
            FabriqueStress.RestaurerTheme(themeInitial);
        }
    }
}

// ---------------------------------------------------------------------
// PERF-06 — Bascules de langue ×100
// ---------------------------------------------------------------------
public sealed class PerfBasculesLangue : ScenarioBase
{
    public override string Id => "PERF-06";
    public override string Groupe => "Performance";
    public override string Titre => "Bascules de langue ×100 (RichTextBox + FilePicker) + mémoire";
    public override string Controle => "RichTextBoxCustom, FilePickerCustom";
    public override string Description =>
        "100 bascules UiLanguage (fr/en/de/es + langue inconnue « xx » → repli anglais) sur 10 RichTextBoxCustom " +
        "et 10 FilePickerCustom : chaque bascule reconstruit les textes d'interface. Temps + mémoire (seuil 8 Mio).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 : 100 bascules UiLanguage
    // mesurées 1 072-2 264 ms (chrono du scénario) ; total
    // max 5 587 ms, le solde étant les vérifications relues
    // entre bascules — nommé par le chrono de reste
    // ci-dessous. Seuil 20 000 sans mesure à l'appui
    // (×3,6 le max) : signalé à l'audit, conservé.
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
        var panneau = new StackPanel();
        var defilement = new ScrollViewerCustom { Height = 430, Content = panneau };
        ctx.Zone.Children.Add(defilement);

        var riches = new List<RichTextBoxCustom>();
        var fichiers = new List<FilePickerCustom>();
        for (int i = 0; i < 10; i++)
        {
            var r = new RichTextBoxCustom { Width = 420, Height = 90, ShowToolbar = true, Text = $"Document {i}" };
            riches.Add(r);
            panneau.Children.Add(r);
            var f = new FilePickerCustom { Width = 420 };
            fichiers.Add(f);
            panneau.Children.Add(f);
        }
        await ctx.PomperAsync();
        defilement.UpdateLayout();

        long avant = ctx.MemoireApresCollecte();
        string[] langues = { "fr", "en", "de", "es", "xx" };
        await ctx.ChronometrerAsync("100 bascules de langue (20 contrôles)", async () =>
        {
            for (int i = 0; i < 100; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                string langue = langues[i % langues.Length];
                foreach (var r in riches) r.UiLanguage = langue;
                foreach (var f in fichiers) f.UiLanguage = langue;
                await ctx.PomperAsync();
            }
        });
        ChronoAudit("100 bascules de langue (chrono fin ci-dessus)");
        ctx.Journal($"UiLanguage finale (RichTextBox[0]) : {riches[0].UiLanguage}, (FilePicker[0]) : {fichiers[0].UiLanguage}");
        ctx.VerifierEgal("xx", riches[0].UiLanguage, "UiLanguage relue après la 100e bascule");

        foreach (var r in riches) r.UiLanguage = "fr";
        foreach (var f in fichiers) f.UiLanguage = "fr";
        await ctx.PomperAsync();
        ctx.Verifier(riches.All(r => r.UiLanguage == "fr"), "Retour au français non appliqué partout");

        long apres = ctx.MemoireApresCollecte();
        FabriqueStress.VerifierCroissance(ctx, avant, apres, FabriqueStress.SeuilBasculeOctets, "100 bascules de langue");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// PERF-07 — Néon sur 200 contrôles
// ---------------------------------------------------------------------
public sealed class PerfNeon200 : ScenarioBase
{
    public override string Id => "PERF-07";
    public override string Groupe => "Performance";
    public override string Titre => "Néon sur 200 contrôles : création, layout, bascule on/off";
    public override string Controle => "Tous les contrôles à Néon";
    public override string Description =>
        "200 contrôles mixtes : bascule Neon=true partout (un DropShadowEffect par contrôle), layout, puis Neon=false. " +
        "Mesure le coût des effets et vérifie que la mémoire redescend (seuil 8 Mio après extinction + GC).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 : Néon ON mesuré
    // 26-299 ms, OFF 2-24 ms (200 contrôles) ; total
    // 1 359-5 279 ms. Le dominant n'est donc pas le Néon :
    // création + premier layout des 200 contrôles et
    // vérifications — nommés par les chronos ci-dessous.
    // Seuil 20 000 sans mesure à l'appui (×3,8 le max) :
    // signalé à l'audit, conservé.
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
        var defilement = FabriqueStress.CreerZoneMixte(200, out var panneau);
        ctx.Zone.Children.Add(defilement);
        await ctx.PomperAsync();
        defilement.UpdateLayout();
        long avant = ctx.MemoireApresCollecte();

        int appliques = 0;
        ChronoAudit("Création + premier layout des 200 contrôles");
        await ctx.ChronometrerAsync("Néon ON sur 200 contrôles + layout", async () =>
        {
            foreach (FrameworkElement c in panneau.Children)
                if (FabriqueStress.PoserNeon(c, true)) appliques++;
            await ctx.PomperAsync();
            defilement.UpdateLayout();
        });
        ctx.Journal($"Contrôles avec Néon appliqué : {appliques} / 200 (les autres n'exposent pas Neon)");
        ctx.Verifier(appliques >= 170, $"Néon appliqué à seulement {appliques} contrôles sur 200 (rotation ou API cassée ?)");
        long allume = ctx.Memoire();
        ctx.Journal($"Mémoire Néon allumé : {FabriqueStress.Kio(allume)} (Δ {FabriqueStress.Kio(allume - avant)})");

        await ctx.ChronometrerAsync("Néon OFF sur 200 contrôles + layout", async () =>
        {
            foreach (FrameworkElement c in panneau.Children)
                FabriqueStress.PoserNeon(c, false);
            await ctx.PomperAsync();
            defilement.UpdateLayout();
        });

        ChronoAudit("Néon ON/OFF (chronos fins ci-dessus)");
        long apres = ctx.MemoireApresCollecte();
        FabriqueStress.VerifierCroissance(ctx, avant, apres, FabriqueStress.SeuilBasculeOctets, "Néon allumé puis éteint (200 contrôles)");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// PERF-08 — Tempête de redimensionnement
// ---------------------------------------------------------------------
public sealed class PerfRedimensionnement : ScenarioBase
{
    public override string Id => "PERF-08";
    public override string Groupe => "Performance";
    public override string Titre => "Tempête de redimensionnement ×200 (200×150 ↔ 1600×1200, 100 contrôles)";
    public override string Controle => "Fenêtre + 100 contrôles mixtes";
    public override string Description =>
        "Fenêtre secondaire de 100 contrôles redimensionnée 200 fois entre 200×150 et 1600×1200 : chaque taille " +
        "force un layout complet. Dangereux : la fenêtre clignote et le layout peut prendre quelques secondes au total.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 : 200 redimensionnements
    // mesurés 2 102-8 304 ms (chrono du scénario, dominant :
    // re-layout complet de 100 contrôles par taille) ; total
    // max 13 532 ms. Seuil 30 000 = max mesuré ×2,2,
    // conservé.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = FabriqueStress.CreerPanneauMixte(100);
        var fenetre = new Window
        {
            Title = "Stress — redimensionnement",
            Width = 800,
            Height = 600,
            Left = 40,
            Top = 40,
            ShowActivated = false,
            Content = new ScrollViewerCustom { Content = panneau }
        };
        try
        {
            fenetre.Show();
            await ctx.PomperAsync();
            fenetre.UpdateLayout();
            ctx.Verifier(fenetre.IsVisible, "La fenêtre de test ne s'est pas affichée");
            ctx.Journal($"Taille initiale réelle : {fenetre.ActualWidth:0}×{fenetre.ActualHeight:0}");

            // Référence auto-calibrée (2026-12-04, round 3) :
            // la taille réelle obtenue pour 1600×1200 dépend
            // du plafond que Windows applique (round 3 :
            // 1100 réels alors que WorkArea donnait 992 — la
            // formule WorkArea ne prédit pas le plafond
            // réel). On mesure donc le plafond une fois, avant
            // la tempête : la même demande doit redonner la
            // même taille réelle à la fin, ce qui prouve que
            // le dernier layout a suivi, sans prédire l'OS.
            fenetre.Width = 1600;
            fenetre.Height = 1200;
            await ctx.PomperAsync();
            fenetre.UpdateLayout();
            double largeurReference = fenetre.ActualWidth;
            double hauteurReference = fenetre.ActualHeight;
            ctx.Journal($"Plafond OS mesuré pour 1600×1200 : {largeurReference:0}×{hauteurReference:0}");

            await ctx.ChronometrerAsync("200 redimensionnements", async () =>
            {
                for (int i = 0; i < 200; i++)
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    if (i % 2 == 0) { fenetre.Width = 200; fenetre.Height = 150; }
                    else { fenetre.Width = 1600; fenetre.Height = 1200; }
                    if (i % 10 == 9)
                    {
                        await ctx.PomperAsync();
                        fenetre.UpdateLayout();
                    }
                }
                await ctx.PomperAsync();
                fenetre.UpdateLayout();
            });

            ctx.Journal($"Taille finale réelle : {fenetre.ActualWidth:0}×{fenetre.ActualHeight:0} (demandé 1600×1200, plafond OS mesuré {largeurReference:0}×{hauteurReference:0})");
            ctx.Verifier(Math.Abs(fenetre.ActualWidth - largeurReference) <= 8,
                $"ActualWidth final {fenetre.ActualWidth:0} ≠ plafond mesuré {largeurReference:0} (±8) : le dernier layout n'a pas suivi");
            ctx.Verifier(Math.Abs(fenetre.ActualHeight - hauteurReference) <= 8,
                $"ActualHeight final {fenetre.ActualHeight:0} ≠ plafond mesuré {hauteurReference:0} (±8) : le dernier layout n'a pas suivi");
            ctx.Verifier(fenetre.ActualHeight > 600,
                $"ActualHeight final {fenetre.ActualHeight:0} : la fenêtre est restée sur la petite taille (150) au lieu de la grande");
            ctx.VerifierEgal(100, panneau.Children.Count, "Contrôles survivants après la tempête");
        }
        finally
        {
            fenetre.Close();
        }
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// PERF-09 — Bindings TwoWay martelés ×10 000
// ---------------------------------------------------------------------
public sealed class PerfBindings10000 : ScenarioBase
{
    public override string Id => "PERF-09";
    // Seuil réécrit (phase Lents, 2026-12-05) : coût dominant
    // mesuré = les 10 000 poses source → contrôles (13 984 ms
    // sur 18 867 ms au run 507d5b1 ; texte 3 355 ms, inverse
    // 1 004 ms) — machinerie bindings/DP + placement pastille
    // Slider + découpes Rating + synchronisation texte
    // Numeric, inhérente à 3 bindings TwoWay par pose. Base
    // saine : 3 079 ms (0,31 ms/pose, round 5 complet) ; le
    // run 507d5b1 mesurait 1,4 ms/pose sous charge machine
    // ×4-5 en début de run (témoins PERF-00 layout ×5,7 et
    // PERF-10 cycles décroissants, même fenêtre 23:02-23:04).
    // Optimisations 2026-12-05 : placement de la pastille
    // Slider et rafraîchissement des icônes Rating coalescés
    // à priorité Render (travail visuel seulement ; événements
    // et UIA synchrones inchangés). Seuil 21 000 = mesuré
    // 507d5b1 + marge 11 % ; la régression fine se lit sur le
    // chrono interne des poses comparé aux témoins du run.
    public override long SeuilLentMs => 21000;
    // Gardes de segment (audit plafonds 2026-12-07) :
    // régime sain ≈ 5,9 s (poses 4 157 + texte 1 617 au
    // journal 28) ; régime B (runs 26-27) : poses 11 348,
    // texte 19 435 (× 12 sur le segment texte seul — pas
    // un runner uniformément lent, à investiguer à
    // l'item Lents). Le plafond total 21 000 attrape déjà
    // le régime B ; les gardes nomment le segment
    // coupable et attrapent une dérive d'un segment sous
    // le total. Plafond 21 000 inchangé.
    public override IReadOnlyList<(string Etape, long PlafondMs)> GardesSegments =>
        new (string, long)[]
        {
            ("10 000 poses source → contrôles", 8000),
            ("10 000 poses texte source → TextBox", 4000),
        };
    public override string Groupe => "Performance";
    public override string Titre => "Bindings TwoWay ×10 000 : Slider, Rating, NumericUpDown, TextBox";
    public override string Controle => "SliderCustom, RatingCustom, NumericUpDownCustom, TextBoxCustom";
    public override string Description =>
        "10 000 mises à jour d'une source INotifyPropertyChanged liée en TwoWay à quatre contrôles : valeurs finales " +
        "exactes, compteurs d'événements bornés (une pose = un événement par contrôle, pas de boucle de coercition), " +
        "puis sens inverse (le Slider écrit dans la source ×1000) et boucle texte ×10 000.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);

    // Piège v2 (push 220) : lecture du temps CPU du thread courant
    // (kernel+user) via kernel32. GetThreadTimes rend des FILETIME
    // (intervalles de 100 ns) ; la somme kernel+user convertie en
    // ms donne le CPU réellement consommé par CE thread, à opposer
    // au temps mural (wall) du bloc : c'est le discriminant entre
    // « le thread travaillait » et « le thread attendait du CPU ».
    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetThreadTimes(IntPtr thread, out long creation, out long exit, out long kernel, out long user);

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentThread();

    private static long LireCpuThreadMs()
    {
        return GetThreadTimes(GetCurrentThread(), out _, out _, out long kernel, out long user)
            ? (kernel + user) / 10000
            : -1;
    }

    // Piège v3 (push 222) : index et pauses du dernier GC via
    // GC.GetGCMemoryInfo() (cible net10.0-windows du
    // StressTest : Index + PauseDurations disponibles).
    // GetGCMemoryInfo ne décrit que le DERNIER GC terminé :
    // lu aux bornes d'un bloc, l'avancement de Index dit
    // combien de GC le bloc a vus, et PauseDurations donne
    // les pauses du dernier d'entre eux. Index inchangé =
    // aucune pause dans le bloc (0 journalisé) ; Index +1 =
    // mesure complète du bloc ; Index > +1 = seules les
    // pauses du dernier GC sont mesurables, la somme
    // journalisée est une borne inférieure et dGcIdx nomme
    // le nombre de GC du bloc (dGC0/1/2 déjà journalisés
    // sur les segments). Échec ou incohérence (Index en
    // recul) journalisés en -1, jamais d'exception vers le
    // Dispatcher : le chemin de mesure ne peut pas faire
    // échouer le scénario. Lectures aux bornes de bloc
    // seulement, aucune allocation dans la boucle de poses.
    private static long LireIndexGcPiege()
    {
        try { return GC.GetGCMemoryInfo().Index; }
        catch { return -1; }
    }

    private static (double SommeMs, double MaxMs, long DGcIdx) LireDeltaPausesGcPiege(long indexAvant)
    {
        try
        {
            var info = GC.GetGCMemoryInfo();
            if (indexAvant < 0 || info.Index < indexAvant) return (-1, -1, -1);
            long dGcIdx = info.Index - indexAvant;
            if (dGcIdx == 0) return (0, 0, 0);
            double sommeMs = 0, maxMs = 0;
            foreach (var pause in info.PauseDurations)
            {
                double ms = pause.TotalMilliseconds;
                if (ms > 0) { sommeMs += ms; if (ms > maxMs) maxMs = ms; }
            }
            return (sommeMs, maxMs, dGcIdx);
        }
        catch { return (-1, -1, -1); }
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var source = new SourceLieeStress();
        var slider = new SliderCustom { Minimum = 0, Maximum = 100, Width = 320 };
        var rating = new RatingCustom { Maximum = 100, AllowHalfIcons = false, Width = 320 };
        var numeric = new NumericUpDownCustom { Minimum = 0, Maximum = 1000, Increment = 1, Width = 220 };
        var texte = new TextBoxCustom { Width = 320 };

        var panneau = new StackPanel();
        panneau.Children.Add(slider);
        panneau.Children.Add(rating);
        panneau.Children.Add(numeric);
        panneau.Children.Add(texte);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        BindingOperations.SetBinding(slider, SliderCustom.ValueProperty,
            new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        BindingOperations.SetBinding(rating, RatingCustom.ValueProperty,
            new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        BindingOperations.SetBinding(numeric, NumericUpDownCustom.ValueProperty,
            new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        BindingOperations.SetBinding(texte, TextBox.TextProperty,
            new Binding(nameof(SourceLieeStress.Texte)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        await ctx.PomperAsync();

        // Valeur initiale 50 : la première pose de la boucle (0) est alors un vrai changement.
        source.Valeur = 50;
        await ctx.PomperAsync();
        int notificationsBase = source.NotificationsValeur;

        int evSlider = 0, evRating = 0, evNumeric = 0, evTexte = 0;
        slider.ValueChanged += (_, _) => evSlider++;
        rating.ValueChanged += (_, _) => evRating++;
        numeric.ValueChanged += (_, _) => evNumeric++;
        texte.TextChanged += (_, _) => evTexte++;

        // Piège PERF-09 (journal-seulement, nuit 2026-12-08) :
        // les épisodes Lent des journaux 86/90 (segment source
        // ×6-10, inverse rapide, voisins rapides) ne sont pas
        // attribuables depuis les journaux seuls. Compteurs par
        // bloc : temps synchrone des poses vs temps de pompe,
        // collectes GC, layouts, rendus, événements — poses,
        // pompes et assertions inchangées. Lecture : sync ×10
        // uniforme = chemin de transfert source→cible ; blocs
        // catastrophiques isolés = rafales CPU ; pompe ×10 =
        // layout/rendu. Les sondes d'isolation en fin de
        // scénario nomment le contrôle dominant.
        // Piège v2 (push 220, journal-seul, harnais seul) : aux
        // journaux 220/221/223/225, les stalls du seg1 tombent sur
        // les mêmes blocs 8/13/18 (sync 1 651 à 14 565 ms, blocs
        // voisins 8-24 ms) avec un travail compté identique
        // (événements, layouts, rendus) et des pompes de 1-16 ms :
        // les indices de stalls sont devenus fixes, la règle A de
        // Samuel (2026-12-09) rouvre PERF-09. Le journal v1 ne dit
        // pas QUI consomme le temps des blocs en stall. La v2
        // oppose, par bloc : temps mural sync, CPU du thread
        // (GetThreadTimes), CPU du processus, pose la plus lente
        // (maxPose + indice), allocations et tas GC. Seuils
        // d'interprétation pré-enregistrés (bloc wall > 1 000 ms) :
        // R1 déscheduling hôte : cpuThread < 25 % du wall et
        //    cpuProc < 50 % du wall → thread privé de CPU, aucun
        //    maillon librairie.
        // R2 threads arrière-plan : cpuProc − cpuThread > 50 % du
        //    wall → GC/finalizer/rendu dominant ; croiser allocKo
        //    et les compteurs GC du bloc.
        // R3 pose unique bloquante : cpuThread ≥ 75 % du wall et
        //    maxPose ≥ 75 % du wall → une pose bloque ; la sonde
        //    du contrôle concerné nomme le chemin.
        // R4 travail distribué : cpuThread ≥ 75 % du wall et
        //    maxPose < 25 % du wall → coût par pose ; les sondes
        //    nomment le contrôle dominant (ms/pose sync).
        // R5 parité : le témoin natif (Slider + TextBox WPF liés
        //    à la même source) reproduit des stalls > 1 000 ms
        //    avec la même signature R1-R4 → parité native/harnais ;
        //    sinon chemin librairie.
        // Piège v3 (push 222, journal-seul, harnais seul) : au
        // journal 227 (push 221), lecture R1+R5 — stalls seg1
        // blocs 8/13/18 sync 14 259/13 602/10 673 ms,
        // cpuThread 47/16/32 ms (0,12-0,33 % du wall), cpuProc
        // 4 594/31/62 ms (blocs 13/18 : processus entier en
        // attente), témoin natif texte bloc 1 sync 21 471 ms
        // même signature, sonde texte-seul bloc 1 sync
        // 19 073 ms ; heap ~44 Mo → ~31 Mo à chaque stall
        // (dGC0=1, dGC1=1 aux blocs 13/18) : le seuil GC
        // (~14 Mo à ~2,16 Mo/bloc) explique les indices fixes.
        // Au 226 la lecture était R2 (cpuProc ~100 %). Reste
        // NON nommé : le waiter exact — (a) pause GC dont le
        // thread est affamé par l'hôte, ou (b) déscheduling
        // hôte du fil UI hors GC. La v3 ajoute par bloc
        // pauseGcMs (somme des pauses du dernier GC du bloc),
        // pauseGcMaxMs et dGcIdx ; si dGcIdx > 1, pauseGcMs
        // est une borne inférieure (pauses des GC intermédiaires
        // non mesurables). Seuils pré-enregistrés (bloc en
        // stall, wall = sync du bloc) :
        // R6 waiter GC : pauseGcMs ≥ 75 % du wall → l'attente
        //    du bloc est la pause GC elle-même ; vaut aussi en
        //    borne inférieure (dGcIdx > 1).
        // R7 déscheduling hôte hors GC : pauseGcMs < 25 % du
        //    wall avec mesure complète (dGcIdx ≤ 1) ET
        //    signature R1 (cpuThread < 25 %, cpuProc < 50 %) →
        //    le fil attendait hors pause GC.
        // Entre les deux (25-75 %, ou dGcIdx > 1 sans R6, ou
        // lecture en échec -1) : lecture mixte nommée, aucune
        // conclusion forcée. Aucun maillon librairie dans les
        // deux branches : la v3 nomme le waiter pour la
        // décision règle A révisée de Samuel.
        // Poses, pompes, assertions et seuils inchangés.
        // Piège v4 (push 235, journal-seul, harnais seul) : au
        // journal 269, PERF-09 Lent par la garde de segment
        // (seg1 18 092 > 8 000, total 20 299 < 21 000) avec la
        // signature hôte complète SAUF le témoin : stalls seg1
        // blocs 8 et 15 (sync 8 202/9 376 ms, cpuThread
        // 78/141 ms, pauses GC 7,3/19,7 ms réfutées, chutes de
        // heap aux seuils d'allocation, stall aussi en sonde
        // numeric-seul 1 592 ms cpuThread 15, sondes librairie
        // 0,003-0,019 ms/pose), mais le témoin natif
        // (temoin-natif-valeur/texte) n'a été mesuré qu'APRÈS
        // l'épisode, rapide : en ×5 ce journal ne serait pas
        // continuité (règle A révisée, signature incomplète).
        // La v4 entrelace un témoin natif VALEUR (Slider WPF
        // natif TwoWay, 1 000 poses en 2 blocs de 500, mêmes
        // métriques de bloc que les sondes) AVANT seg1 et
        // APRÈS seg1, hors des ChronometrerAsync jugés : la
        // fenêtre témoin encadre seg1 à quelques secondes, un
        // épisode hôte qui couvre seg1 doit staller un bloc
        // témoin avant ou après. Le témoin pose sur une source
        // SÉPARÉE (SourceLieeStress neuve) : notifications et
        // compteurs d'événements jugés intouchés, contrôles
        // librairie et leurs bindings intouchés ; le Slider
        // natif est ajouté au panneau puis retiré, binding
        // nettoyé, pompes de restauration, et ResetBlocPiege(0)
        // réarme les bases juste avant seg1. Risques nommés :
        // (a) les ~4,6 Mo alloués par le témoin avant avancent
        // la phase du cycle d'allocation GC d'environ 2 blocs
        // seg1 (~2,13 Mo/bloc) — les indices de stalls peuvent
        // glisser vs la référence 8/13/18, donc C1 juge la
        // signature au seuil (dGcIdx ≥ 1 + chute de heap),
        // indices journalisés ; (b) le témoin avant réchauffe
        // la machinerie de binding partagée (JIT) — effet borné
        // au bloc 0 de seg1, déjà le bloc le plus coûteux en
        // régime sain. Temps des deux témoins exclu de la durée
        // jugée par ExclureTempsJournalSeul (mécanisme existant) ;
        // sondes de fin de scénario inchangées. Seuils règle A
        // révisée pré-enregistrés journalisés AVANT toute mesure
        // v4, lecture automatique C1..C5 en fin de scénario.
        // Poses jugées, pompes, assertions, plafonds (segment
        // 8 000, total 21 000) et ordre des segments inchangés.
        // Piège v5 (push 238, journal-seul, harnais seul) : au
        // journal 272, PERF-09 Lent 4e consécutif (jugée
        // 76 182, garde seg1 34 295 > 8 000), lecture règle A
        // révisée : signature NON, seul C4 manquant — C1/C2/C3
        // OUI (stalls seg1 blocs 3/8/11/13/18 sync 3 211 à
        // 9 653 ms, cpuThread 0-156 ms, pauses GC 1,3-18,8 ms
        // dGcIdx=1, chutes de heap aux seuils d'allocation,
        // seg3 0 stall), C5 OUI (sondes 0,002-0,015 ms/pose),
        // mais les témoins valeur avant/après seg1 n'ont pas
        // stallé (sync 1-2 ms). Fait qui fonde la v5 : les
        // blocs témoin valeur allouent ~208 Kio/bloc contre
        // ~2 130 Kio/bloc en seg1 — le témoin ne traverse pas
        // le seuil du cycle d'allocation pendant sa fenêtre,
        // alors que le témoin texte de fin de scénario
        // (allocKo 2 442 Kio/bloc, comparable à seg1) a stallé
        // 32 341 ms cpuThread 78 ms dGcIdx=1 au même journal,
        // hors fenêtre C4. Les blocs sonde/témoin ne
        // journalisaient pas heapKo (seuls les segments le
        // faisaient) : la chute de heap, moitié de la
        // signature C1, était illisible sur témoin. La v5
        // ajoute heapKo à chaque ligne de bloc sonde/témoin
        // (même lecture GC.GetTotalMemory(false) que
        // PompeBlocPiege, aux bornes de bloc, aucune
        // allocation dans la boucle de poses), retient
        // AllocKo/HeapKo dans les stockages témoin (et
        // AllocKo dans les stockages seg1/seg3, déjà calculé
        // par PompeBlocPiege, pour le rapport d'allocation
        // témoin/librairie), capture le heap d'entrée de
        // chaque témoin entrelacé (chute du bloc 0 lisible),
        // et détaille le texte C4 de la lecture automatique :
        // par bloc témoin allocKo, heapKo, dGcIdx et chute de
        // heap lue comme C1 (dGcIdx >= 1 + chute vs bloc
        // témoin précédent, heap d'entrée pour le bloc 0),
        // plus l'allocation moyenne par bloc témoin vs seg1.
        // Critères C1..C5, plafonds (segment 8 000, total
        // 21 000), poses, pompes et assertions inchangés : la
        // v5 ne change ni le critère C4 (stall témoin
        // bloc > 1 000 ms cpuThread < 25 % dans la fenêtre
        // avant/après seg1) ni aucun seuil — elle rend la
        // lecture C1 applicable aux blocs témoin pour que la
        // décision d'amender C4 (témoin à allocation
        // comparable), qui appartient à Samuel, se prenne sur
        // la trajectoire de heap du témoin et pas seulement
        // sur son absence de stall.
        var swScenarioPiege = Stopwatch.StartNew();
        // Piège v7 (v0.1.90, journal-seul) : au CI 365,
        // PERF-09 Lent 69 383 ms / plafond 21 000 — 98,1 %
        // de la jugée en 6 blocs stallés à cpuThread
        // 0-0,87 % et pauses GC 0-3,7 ms, contrefactuel
        // sain ~1,4 s : attente externe en substance, mais
        // signature formelle indéterminée (C1 seg3 stallé,
        // C4 témoin manqué, C4v2 témoin apparié sauté car
        // scénario > 60 000 ms, C5 numeric/texte au-dessus
        // de 0,022). Aucune optimisation librairie au nom
        // de ce journal ; critères C1..C5, seuils et
        // plafonds inchangés (amendements = décision de
        // Samuel, jamais rétroactifs). La v7 ajoute
        // seulement des lectures : (1) heartbeat fil
        // indépendant 250 ms pendant tout le scénario —
        // troué en phase avec les stalls = déscheduling
        // processus/hôte ; régulier pendant un stall UI =
        // attente propre au fil UI ; (2) témoin apparié
        // C4v2 déplacé AVANT seg1, joué avant tout stall
        // possible, donc plus jamais sauté par la borne
        // 60 s ; (3) histogramme par pose >1/>10/>40 ms
        // par bloc (voir CompterPosePiege). Coût aux
        // segments jugés : heartbeat hors fil UI (Timer
        // threadpool, un réveil / 250 ms, aucune lecture
        // UI, journal en fin de scénario seulement),
        // histogramme = comparaisons sur timestamps déjà
        // pris, témoin apparié hors ChronometrerAsync et
        // temps exclu comme le témoin natif avant.
        var verrouHeartbeatPiege = new object();
        var ecartsHeartbeatPiege = new List<(long DebutMs, long EcartMs, long CpuProcMs)>();
        long dernierBattementTicksPiege = Stopwatch.GetTimestamp();
        long battementsHeartbeatPiege = 0;
        long ecartMaxHeartbeatPiege = 0;
        bool arretHeartbeatPiege = false;
        System.Threading.Timer? heartbeatPiege = null;
        heartbeatPiege = new System.Threading.Timer(_ =>
        {
            try
            {
                long maintenant = Stopwatch.GetTimestamp();
                long precedent = System.Threading.Interlocked.Exchange(
                    ref dernierBattementTicksPiege, maintenant);
                long ecartMs = (maintenant - precedent) * 1000 / Stopwatch.Frequency;
                System.Threading.Interlocked.Increment(ref battementsHeartbeatPiege);
                lock (verrouHeartbeatPiege)
                {
                    if (arretHeartbeatPiege) return;
                    if (ecartMs > ecartMaxHeartbeatPiege) ecartMaxHeartbeatPiege = ecartMs;
                    if (ecartMs > 1000)
                    {
                        long cpuProc = (long)Process.GetCurrentProcess()
                            .TotalProcessorTime.TotalMilliseconds;
                        ecartsHeartbeatPiege.Add((
                            Math.Max(0, swScenarioPiege.ElapsedMilliseconds - ecartMs),
                            ecartMs, cpuProc));
                    }
                }
                // Filet anti-fuite : si le scénario meurt sur
                // une assertion avant l'arrêt normal, le
                // heartbeat s'arrête seul (Timeout 90 s).
                if (swScenarioPiege.ElapsedMilliseconds > 150000)
                {
                    lock (verrouHeartbeatPiege) arretHeartbeatPiege = true;
                    heartbeatPiege?.Dispose();
                }
            }
            catch { /* le heartbeat ne doit jamais faire échouer le scénario */ }
        }, null, 250, 250);
        ctx.Annulation.Register(() =>
        {
            lock (verrouHeartbeatPiege) arretHeartbeatPiege = true;
            heartbeatPiege?.Dispose();
        });
        long layoutsPiege = 0, rendusPiege = 0;
        panneau.LayoutUpdated += (_, _) => layoutsPiege++;
        EventHandler renduPiege = (_, _) => rendusPiege++;
        CompositionTarget.Rendering += renduPiege;
        ctx.Journal($"PIEGE-PERF09 etat initial : auditeurPropriete={System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.PropertyChanged)}, auditeurStructure={System.Windows.Automation.Peers.AutomationPeer.ListenerExists(System.Windows.Automation.Peers.AutomationEvents.StructureChanged)}, GC0={GC.CollectionCount(0)}, GC1={GC.CollectionCount(1)}, GC2={GC.CollectionCount(2)}, panneau={panneau.ActualWidth:0}x{panneau.ActualHeight:0}, charge={panneau.IsLoaded}");
        long gc0Piege = GC.CollectionCount(0), gc1Piege = GC.CollectionCount(1), gc2Piege = GC.CollectionCount(2);
        long lay0Piege = layoutsPiege, ren0Piege = rendusPiege;
        int ev0Piege = 0;
        // État v2 par bloc (remis à zéro à chaque bloc) : bases CPU
        // thread/processus et allocations, pose synchrone la plus
        // lente du bloc et son indice. GetTimestamp ne lève pas et
        // n'alloue pas : le timing ne peut pas fausser les poses.
        long cpuThread0Piege = LireCpuThreadMs();
        long cpuProc0Piege = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
        long alloc0Piege = GC.GetTotalAllocatedBytes(false);
        long gcIdx0Piege = LireIndexGcPiege();
        long maxPoseTicksPiege = 0;
        int maxPoseIdxPiege = -1;
        // Histogramme par pose v7 (journal-seul) : compteurs
        // par bloc des poses > 1 / > 10 / > 40 ms, à partir
        // des timestamps déjà pris (aucune allocation, trois
        // comparaisons d'entiers par pose). Prouve l'attente
        // distribuée d'un bloc stallé sans borne
        // arithmétique : au CI 365, maxPose ~48-62 ms pour
        // une moyenne de 21-38 ms/pose impliquait des
        // centaines de poses lentes, pas une pose bloquante.
        long seuilPose1MsPiege = Stopwatch.Frequency / 1000;
        long seuilPose10MsPiege = Stopwatch.Frequency / 100;
        long seuilPose40MsPiege = Stopwatch.Frequency * 40 / 1000;
        int posesPlus1MsPiege = 0, posesPlus10MsPiege = 0, posesPlus40MsPiege = 0;
        void CompterPosePiege(long dtPose, int idx)
        {
            if (dtPose > maxPoseTicksPiege) { maxPoseTicksPiege = dtPose; maxPoseIdxPiege = idx; }
            if (dtPose > seuilPose1MsPiege) posesPlus1MsPiege++;
            if (dtPose > seuilPose10MsPiege) posesPlus10MsPiege++;
            if (dtPose > seuilPose40MsPiege) posesPlus40MsPiege++;
        }
        var swBlocPiege = Stopwatch.StartNew();
        // Stockages v4 (journal-seul) pour la lecture automatique
        // règle A révisée en fin de scénario : métriques de bloc
        // déjà journalisées par PompeBlocPiege et les sondes,
        // conservées en mémoire du scénario seulement.
        var seg1BlocsPiege = new List<(int Bloc, long SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long HeapKo, long AllocKo)>();
        var seg3BlocsPiege = new List<(int Bloc, long SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long HeapKo, long AllocKo)>();
        // Stockages témoin v5 : AllocKo/HeapKo retenus par bloc
        // (lecture C1 applicable aux blocs témoin) et heap
        // d'entrée du témoin (chute du bloc 0 lisible ; -1 =
        // témoin sauté ou heap d'entrée non capturé).
        var temoinAvantBlocsPiege = new List<(int Bloc, long SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long AllocKo, long HeapKo)>();
        var temoinApresBlocsPiege = new List<(int Bloc, long SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long AllocKo, long HeapKo)>();
        long temoinAvantHeap0Piege = -1, temoinApresHeap0Piege = -1;
        var sondesMsParPosePiege = new Dictionary<string, (double TotalMsParPose, double MinBlocMsParPose)>();

        void ResetBlocPiege(int evenements)
        {
            gc0Piege = GC.CollectionCount(0); gc1Piege = GC.CollectionCount(1); gc2Piege = GC.CollectionCount(2);
            lay0Piege = layoutsPiege; ren0Piege = rendusPiege; ev0Piege = evenements;
            cpuThread0Piege = LireCpuThreadMs();
            cpuProc0Piege = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
            alloc0Piege = GC.GetTotalAllocatedBytes(false);
            gcIdx0Piege = LireIndexGcPiege();
            maxPoseTicksPiege = 0; maxPoseIdxPiege = -1;
            posesPlus1MsPiege = 0; posesPlus10MsPiege = 0; posesPlus40MsPiege = 0;
            swBlocPiege.Restart();
        }

        async Task PompeBlocPiege(string segment, int bloc, int evenements)
        {
            long syncMs = swBlocPiege.ElapsedMilliseconds;
            // Pauses GC v3 lues en premier, avant les lectures
            // CPU qui allouent (GetCurrentProcess) : l'intervalle
            // mesuré colle au plus près au bloc de poses, même
            // fenêtre que sync, avant la pompe.
            var (pauseGcMs, pauseGcMaxMs, dGcIdx) = LireDeltaPausesGcPiege(gcIdx0Piege);
            // Métriques v2 lues ici, à la fin du bloc de poses et
            // avant la pompe : cpuThread/cpuProc/alloc couvrent le
            // même intervalle que sync, heap est le tas en fin de
            // bloc. Lecture CPU thread en échec (-1) journalisée
            // telle quelle : le delta négatif nomme l'échec.
            long cpuThreadMs = LireCpuThreadMs() - cpuThread0Piege;
            long cpuProcMs = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds - cpuProc0Piege;
            double maxPoseMs = maxPoseTicksPiege * 1000.0 / Stopwatch.Frequency;
            long allocKo = (GC.GetTotalAllocatedBytes(false) - alloc0Piege) / 1024;
            long heapKo = GC.GetTotalMemory(false) / 1024;
            var swPompe = Stopwatch.StartNew();
            await ctx.PomperAsync();
            swPompe.Stop();
            ctx.Journal($"PIEGE-PERF09 {segment} bloc {bloc} : sync={syncMs} ms, pompe={swPompe.ElapsedMilliseconds} ms, dGC0={GC.CollectionCount(0) - gc0Piege}, dGC1={GC.CollectionCount(1) - gc1Piege}, dGC2={GC.CollectionCount(2) - gc2Piege}, layouts={layoutsPiege - lay0Piege}, rendus={rendusPiege - ren0Piege}, evenements={evenements - ev0Piege}, cpuThreadMs={cpuThreadMs}, cpuProcMs={cpuProcMs}, maxPoseMs={maxPoseMs:0.0}, maxPoseIdx={maxPoseIdxPiege}, allocKo={allocKo}, heapKo={heapKo}, pauseGcMs={pauseGcMs:0.0}, pauseGcMaxMs={pauseGcMaxMs:0.0}, dGcIdx={dGcIdx}, posesPlus1ms={posesPlus1MsPiege}, posesPlus10ms={posesPlus10MsPiege}, posesPlus40ms={posesPlus40MsPiege}");
            if (segment == "seg1") seg1BlocsPiege.Add((bloc, syncMs, cpuThreadMs, pauseGcMs, dGcIdx, heapKo, allocKo));
            else if (segment == "seg3") seg3BlocsPiege.Add((bloc, syncMs, cpuThreadMs, pauseGcMs, dGcIdx, heapKo, allocKo));
            ResetBlocPiege(evenements);
        }

        // Ligne de bloc v2 partagée par les sondes, le témoin
        // natif de fin de scénario et les témoins entrelacés v4 :
        // mêmes métriques que les blocs des segments, pour
        // appliquer R1-R7 et C1..C5 à l'identique partout. Le
        // tuple retourné alimente la lecture automatique v4 ;
        // les appels historiques ignorent le retour. V5 (push
        // 238) : heapKo ajouté à la ligne et au tuple retourné
        // (même lecture GC.GetTotalMemory(false) que
        // PompeBlocPiege, après allocKo, aux bornes de bloc) —
        // la chute de heap devient lisible sur les blocs
        // sonde/témoin comme sur les segments.
        (double SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long AllocKo, long HeapKo) JournalBlocSondePiege(string nom, int bloc, long syncTicksBloc, long cpuThread0, long cpuProc0, long alloc0, long gcIdx0, long maxTicks, int maxIdx)
        {
            double syncMsBloc = syncTicksBloc * 1000.0 / Stopwatch.Frequency;
            var (pauseGcMs, pauseGcMaxMs, dGcIdx) = LireDeltaPausesGcPiege(gcIdx0);
            long cpuThreadMs = LireCpuThreadMs() - cpuThread0;
            long cpuProcMs = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds - cpuProc0;
            double maxPoseMs = maxTicks * 1000.0 / Stopwatch.Frequency;
            long allocKo = (GC.GetTotalAllocatedBytes(false) - alloc0) / 1024;
            long heapKo = GC.GetTotalMemory(false) / 1024;
            ctx.Journal($"PIEGE-PERF09 sonde {nom} bloc {bloc} : sync={syncMsBloc:0} ms, cpuThreadMs={cpuThreadMs}, cpuProcMs={cpuProcMs}, maxPoseMs={maxPoseMs:0.0}, maxPoseIdx={maxIdx}, allocKo={allocKo}, heapKo={heapKo}, pauseGcMs={pauseGcMs:0.0}, pauseGcMaxMs={pauseGcMaxMs:0.0}, dGcIdx={dGcIdx}");
            return (syncMsBloc, cpuThreadMs, pauseGcMs, dGcIdx, allocKo, heapKo);
        }

        // Témoin natif valeur entrelacé v4 (journal-seul) : Slider
        // WPF natif TwoWay sur une source séparée, 1 000 poses
        // i % 101 en 2 blocs de 500 (même charge que seg1 et que
        // le témoin de fin de scénario). Aucune assertion, aucun
        // compteur jugé touché ; contrôle retiré, binding
        // nettoyé et panneau pompé en fin de témoin. Le temps du
        // témoin est exclu de la durée jugée (mécanisme
        // ExclureTempsJournalSeul existant) ; il ne traverse
        // aucun ChronometrerAsync, donc aucune garde de segment.
        async Task<long> TemoinNatifValeurPiege(string nom, List<(int Bloc, long SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long AllocKo, long HeapKo)> stockage)
        {
            var swTemoin = Stopwatch.StartNew();
            var sourceTemoin = new SourceLieeStress();
            var sliderNatif = new System.Windows.Controls.Slider { Minimum = 0, Maximum = 100, Width = 320 };
            panneau.Children.Add(sliderNatif);
            BindingOperations.SetBinding(sliderNatif, System.Windows.Controls.Slider.ValueProperty,
                new Binding(nameof(SourceLieeStress.Valeur)) { Source = sourceTemoin, Mode = BindingMode.TwoWay });
            await ctx.PomperAsync();
            // Valeur initiale 50 : la première pose (0) est un vrai
            // changement, comme à l'entrée de seg1.
            sourceTemoin.Valeur = 50;
            await ctx.PomperAsync();
            long syncTicksBloc = 0, maxTicksBloc = 0;
            int maxIdxBloc = -1;
            long cpuThread0 = LireCpuThreadMs();
            long cpuProc0 = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
            long alloc0 = GC.GetTotalAllocatedBytes(false);
            long gcIdx0 = LireIndexGcPiege();
            // Heap d'entrée du témoin (v5) : capturé à l'entrée
            // de la boucle de poses, après les pompes de pose
            // initiale — la chute de heap du bloc 0 se lit
            // contre lui, comme les blocs suivants contre le
            // bloc témoin précédent (lecture C1 sur témoin).
            long heap0Temoin = GC.GetTotalMemory(false) / 1024;
            ctx.Journal($"PIEGE-PERF09 sonde {nom} : heapEntree={heap0Temoin} Ko (v5, chute du bloc 0 lue contre ce heap)");
            for (int i = 0; i < 1000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                long t0Pose = Stopwatch.GetTimestamp();
                sourceTemoin.Valeur = i % 101;
                long dtPose = Stopwatch.GetTimestamp() - t0Pose;
                syncTicksBloc += dtPose;
                if (dtPose > maxTicksBloc) { maxTicksBloc = dtPose; maxIdxBloc = i; }
                if (i % 500 == 499)
                {
                    var metriques = JournalBlocSondePiege(nom, i / 500, syncTicksBloc, cpuThread0, cpuProc0, alloc0, gcIdx0, maxTicksBloc, maxIdxBloc);
                    stockage.Add((i / 500, (long)metriques.SyncMs, metriques.CpuThreadMs, metriques.PauseGcMs, metriques.DGcIdx, metriques.AllocKo, metriques.HeapKo));
                    await ctx.PomperAsync();
                    syncTicksBloc = 0; maxTicksBloc = 0; maxIdxBloc = -1;
                    cpuThread0 = LireCpuThreadMs();
                    cpuProc0 = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
                    alloc0 = GC.GetTotalAllocatedBytes(false);
                    gcIdx0 = LireIndexGcPiege();
                }
            }
            await ctx.PomperAsync();
            BindingOperations.ClearBinding(sliderNatif, System.Windows.Controls.Slider.ValueProperty);
            panneau.Children.Remove(sliderNatif);
            await ctx.PomperAsync();
            swTemoin.Stop();
            ctx.ExclureTempsJournalSeul(swTemoin.ElapsedMilliseconds, $"PIEGE-PERF09 {nom}");
            return heap0Temoin;
        }

        // Témoin apparié C4v2 (v6, déplacé avant seg1 en
        // v7) : Slider WPF natif TwoWay, 6 blocs de 500
        // poses + ~2 130 Ko retenus par bloc (tampons
        // tournants), mêmes métriques et même critère
        // qu'en v6 (bloc > 1 000 ms, cpuThread < 25 %,
        // chute heap >= 4 000 Ko, dGcIdx >= 1). Joué avant
        // seg1 : il ne peut plus être sauté par la borne
        // 60 s qui l'a fait manquer au CI 365, exactement
        // quand l'épisode avait eu lieu. Risque nommé,
        // déjà celui du témoin natif avant : ses
        // allocations avancent la phase du cycle GC
        // d'environ 6 blocs seg1 — la signature se juge au
        // seuil d'allocation, pas aux indices de blocs.
        // Temps exclu de la durée jugée, aucune assertion,
        // critère C4v2 inchangé ; le résultat est conservé
        // pour la lecture v6 de fin de scénario.
        bool c4v2Piege = false;
        string c4v2TxtPiege = "temoin apparie non joue";
        async Task TemoinAppariePiege()
        {
            var swTemoinV5 = Stopwatch.StartNew();
            var sourceV5 = new SourceLieeStress();
            var sliderV5 = new System.Windows.Controls.Slider { Minimum = 0, Maximum = 100, Width = 320 };
            panneau.Children.Add(sliderV5);
            BindingOperations.SetBinding(sliderV5, System.Windows.Controls.Slider.ValueProperty,
                new Binding(nameof(SourceLieeStress.Valeur)) { Source = sourceV5, Mode = BindingMode.TwoWay });
            await ctx.PomperAsync();
            sourceV5.Valeur = 50;
            await ctx.PomperAsync();
            // Tampons tournants : 266 x 8 Ko ≈ 2 130 Ko
            // retenus par bloc, libérés bloc suivant —
            // croissance de tas comparable à seg1 sans
            // rétention cumulative.
            var tamponsV5 = new List<byte[]>();
            long heapAvantV5 = GC.GetTotalMemory(false) / 1024;
            var blocsV5 = new List<(int Bloc, long WallMs, long CpuThreadMs, long ChuteKo, long DGcIdx)>();
            for (int bloc = 0; bloc < 6; bloc++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                long cpu0V5 = LireCpuThreadMs();
                long gcIdx0V5 = LireIndexGcPiege();
                var swBlocV5 = Stopwatch.StartNew();
                for (int i = 0; i < 500; i++) sourceV5.Valeur = i % 101;
                tamponsV5.Clear();
                for (int k = 0; k < 266; k++) tamponsV5.Add(new byte[8192]);
                swBlocV5.Stop();
                var (pauseV5, _, dGcIdxV5) = LireDeltaPausesGcPiege(gcIdx0V5);
                long cpuV5 = LireCpuThreadMs() - cpu0V5;
                long heapV5 = GC.GetTotalMemory(false) / 1024;
                long chuteV5 = heapAvantV5 - heapV5;
                blocsV5.Add((bloc, swBlocV5.ElapsedMilliseconds, cpuV5, chuteV5, dGcIdxV5));
                ctx.Journal($"PIEGE-PERF09 temoin-apparie bloc {bloc} : wall={swBlocV5.ElapsedMilliseconds} ms, cpuThreadMs={cpuV5}, heapKo={heapV5}, chuteKo={chuteV5}, pauseGcMs={pauseV5:0.0}, dGcIdx={dGcIdxV5}");
                heapAvantV5 = heapV5;
                await ctx.PomperAsync();
            }
            tamponsV5.Clear();
            BindingOperations.ClearBinding(sliderV5, System.Windows.Controls.Slider.ValueProperty);
            panneau.Children.Remove(sliderV5);
            await ctx.PomperAsync();
            swTemoinV5.Stop();
            ctx.ExclureTempsJournalSeul(swTemoinV5.ElapsedMilliseconds, "PIEGE-PERF09 temoin-apparie v6 avant seg1 (v7)");
            c4v2Piege = blocsV5.Exists(x => x.WallMs > 1000 && x.CpuThreadMs >= 0 && x.CpuThreadMs * 4 < x.WallMs && x.ChuteKo >= 4000 && x.DGcIdx >= 1);
            c4v2TxtPiege = string.Join(", ", blocsV5.ConvertAll(x => $"bloc{x.Bloc} wall={x.WallMs} cpu={x.CpuThreadMs} chute={x.ChuteKo} dGcIdx={x.DGcIdx}"));
        }

        // Seuils règle A révisée pré-enregistrés (push 235),
        // journalisés AVANT toute mesure v4 : la lecture
        // automatique de fin de scénario applique exactement
        // ces critères, aucun seuil n'est ajusté après mesure.
        ctx.Journal("PIEGE-PERF09 seuils pre-enregistres regle A revisee (push 235) : stall=bloc sync>1000 ms ; C1 stalls seg1 aux seuils du cycle d'allocation (reference indices 8/13/18 : dGcIdx>=1 et chute heapKo au bloc stalle) et seg3 0 stall ; C2 cpuThreadMs<25% du wall a chaque stall seg1 ; C3 pauseGcMs<25% du wall avec dGcIdx<=1 (pauses GC quelques ms refutees) ; C4 temoin natif valeur stalle (bloc>1000 ms, cpuThread<25%) dans la fenetre avant/apres seg1 ; v5 (push 238) : heapKo journalise sur chaque bloc sonde/temoin et AllocKo/HeapKo retenus dans les stockages temoin, texte C4 detaille par bloc temoin (allocKo, heapKo, chute heap + dGcIdx lus comme C1 : dGcIdx>=1 et chute vs bloc temoin precedent, heap d'entree pour le bloc 0) et allocKo moyen par bloc temoin vs seg1 — lecture seulement, critere C4 inchange, decision d'amender C4 a Samuel ; C5 sondes librairie : au moins un bloc propre <=0.022 ms/pose par sonde (slider-seul, rating-seul, numeric-seul, texte-seul) ; signature complete=OUI si stall seg1 present et C1..C5 vrais, sinon NON avec critere manquant nomme");
        // Seuils v6/v7 pré-enregistrés journalisés AVANT
        // toute mesure du témoin apparié (déplacé avant
        // seg1 en v7) : critères et seuils identiques à
        // la v6, aucune lecture nouvelle ne change le
        // verdict formel C1..C5.
        ctx.Journal("PIEGE-PERF09 seuils v6 pre-enregistres (push 239) : C1v2 = chaque stall seg1 (sync>1000 ms) a dGcIdx>=1 et chute heapKo>=4000 Ko vs bloc precedent, seg3 0 stall ; C4v2 = temoin natif a allocation appariee (Slider natif, 6 blocs de 500 poses + ~2130 Ko retenus par bloc) stalle au seuil GC (bloc>1000 ms, cpuThread<25% du bloc, chute heap>=4000 Ko) ; signature v6=OUI si stalls seg1 presents et C1v2 et C2 et C3 et C5 et (C4 ou C4v2), sinon NON avec critere manquant nomme ; journal-seul, aucune assertion, temps exclu de la duree jugee");
        ctx.Journal("PIEGE-PERF09 piege v7 (v0.1.90, journal-seul) : heartbeat fil independant 250 ms pendant tout le scenario (ecarts >1000 ms + CPU processus journalises en fin de scenario ; trou en phase avec un stall = descheduling processus/hote, regulier pendant un stall UI = attente propre au fil UI), temoin apparie C4v2 joue avant seg1 (plus de saut borne 60000 ms), histogramme par pose posesPlus1ms/10ms/40ms par bloc seg1/inverse/seg3 ; criteres C1..C5, seuils et plafonds inchanges, verdict formel inchange");
        await TemoinAppariePiege();
        temoinAvantHeap0Piege = await TemoinNatifValeurPiege("temoin-natif-valeur-avant", temoinAvantBlocsPiege);
        // État restauré avant la mesure jugée : bases de bloc
        // réarmées après le témoin (layouts/rendus/GC du témoin
        // hors des deltas de seg1 bloc 0).
        ResetBlocPiege(0);
        await ctx.ChronometrerAsync("10 000 poses source → contrôles", async () =>
        {
            for (int i = 0; i < 10000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                long t0Pose = Stopwatch.GetTimestamp();
                source.Valeur = i % 101;
                long dtPose = Stopwatch.GetTimestamp() - t0Pose;
                CompterPosePiege(dtPose, i);
                if (i % 500 == 499) await PompeBlocPiege("seg1", i / 500, evSlider + evRating + evNumeric);
            }
            await ctx.PomperAsync();
        });

        // Témoin natif valeur APRÈS seg1 (v4) : même fenêtre que
        // le témoin avant, de l'autre côté de seg1. Sauté si le
        // scénario a déjà dépassé 80 s (Timeout 90 s), comme les
        // sondes de fin de scénario ; le saut est journalisé et
        // C4 lit alors le seul témoin avant.
        if (swScenarioPiege.ElapsedMilliseconds > 80000)
        {
            ctx.Journal($"PIEGE-PERF09 sonde temoin-natif-valeur-apres : sautee (scenario a {swScenarioPiege.ElapsedMilliseconds} ms)");
        }
        else
        {
            temoinApresHeap0Piege = await TemoinNatifValeurPiege("temoin-natif-valeur-apres", temoinApresBlocsPiege);
        }

        double attendu = 9999 % 101;
        ctx.Journal($"Source={source.Valeur}, Slider={slider.Value}, Rating={rating.Value}, Numeric={numeric.Value}");
        ctx.Journal($"Événements : source ×{source.NotificationsValeur - notificationsBase}, Slider ×{evSlider}, Rating ×{evRating}, Numeric ×{evNumeric}");
        ctx.VerifierEgal(10000, source.NotificationsValeur - notificationsBase, "Notifications source (chaque pose change la valeur)");
        ctx.VerifierEgal(attendu, slider.Value, "Valeur finale Slider");
        ctx.VerifierEgal(attendu, rating.Value, "Valeur finale Rating");
        ctx.VerifierEgal(attendu, numeric.Value, "Valeur finale NumericUpDown");
        int totalNumerique = evSlider + evRating + evNumeric;
        ctx.Verifier(totalNumerique <= 10000 * 3 + 1000,
            $"Boucle de coercition suspectée : {totalNumerique} événements pour 10 000 poses (borne 31 000)");
        ctx.Verifier(totalNumerique >= 10000,
            $"Propagation incomplète : seulement {totalNumerique} événements pour 10 000 poses");

        int notificationsAvant = source.NotificationsValeur;
        ResetBlocPiege(evSlider + evRating + evNumeric);
        await ctx.ChronometrerAsync("1000 poses Slider → source (sens inverse)", async () =>
        {
            for (int i = 0; i < 1000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                long t0Pose = Stopwatch.GetTimestamp();
                slider.Value = (i * 7 + 1) % 101;
                long dtPose = Stopwatch.GetTimestamp() - t0Pose;
                CompterPosePiege(dtPose, i);
                if (i % 200 == 199) await PompeBlocPiege("inverse", i / 200, evSlider + evRating + evNumeric);
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"Notifications source (sens inverse) : +{source.NotificationsValeur - notificationsAvant} / 1000 poses");
        ctx.VerifierEgal(1000, source.NotificationsValeur - notificationsAvant,
            "Notifications source en sens inverse (une pose Slider = une écriture source)");
        ctx.VerifierEgal(slider.Value, source.Valeur, "Source synchronisée après le sens inverse");
        ctx.VerifierEgal(slider.Value, rating.Value, "Rating synchronisé après le sens inverse");
        ctx.VerifierEgal(slider.Value, numeric.Value, "NumericUpDown synchronisé après le sens inverse");

        evTexte = 0;
        ResetBlocPiege(0);
        await ctx.ChronometrerAsync("10 000 poses texte source → TextBox", async () =>
        {
            for (int i = 0; i < 10000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                long t0Pose = Stopwatch.GetTimestamp();
                source.Texte = $"v{i}";
                long dtPose = Stopwatch.GetTimestamp() - t0Pose;
                CompterPosePiege(dtPose, i);
                if (i % 500 == 499) await PompeBlocPiege("seg3", i / 500, evTexte);
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"TextChanged levés : {evTexte} / 10 000 poses, texte final : « {texte.Text} »");
        ctx.VerifierEgal("v9999", texte.Text, "Texte final du TextBox");
        ctx.Verifier(evTexte >= 9900 && evTexte <= 10010,
            $"TextChanged = {evTexte}, attendu ≈10 000 (borne anti-boucle 10 010)");

        // Sondes d'isolation PIEGE-PERF09 (journal-seulement,
        // après toutes les assertions du scénario) : coût
        // synchrone par pose avec un seul binding actif à la
        // fois, pour nommer le contrôle dominant si l'épisode
        // se reproduit. Budget v2 : chaque sonde est sautée si le
        // scénario a déjà dépassé 80 s (Timeout 90 s) — relevé de
        // 40 s pour que les sondes tournent même quand le scénario
        // est Lent (au journal 225, 50 s, elles étaient toutes
        // sautées, exactement quand il les fallait).
        CompositionTarget.Rendering -= renduPiege;

        void LierSlider() => BindingOperations.SetBinding(slider, SliderCustom.ValueProperty,
            new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        void LierRating() => BindingOperations.SetBinding(rating, RatingCustom.ValueProperty,
            new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        void LierNumeric() => BindingOperations.SetBinding(numeric, NumericUpDownCustom.ValueProperty,
            new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        void LierTexte() => BindingOperations.SetBinding(texte, TextBox.TextProperty,
            new Binding(nameof(SourceLieeStress.Texte)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        void DelierSlider() => BindingOperations.ClearBinding(slider, SliderCustom.ValueProperty);
        void DelierRating() => BindingOperations.ClearBinding(rating, RatingCustom.ValueProperty);
        void DelierNumeric() => BindingOperations.ClearBinding(numeric, NumericUpDownCustom.ValueProperty);
        void DelierTexte() => BindingOperations.ClearBinding(texte, TextBox.TextProperty);

        // JournalBlocSondePiege est défini avant seg1 (v4) et
        // partagé par les sondes ci-dessous, le témoin natif de
        // fin de scénario et les témoins entrelacés.

        async Task SondePiege(string nom, Action detacher, Action rattacher, Action<int> poser)
        {
            if (swScenarioPiege.ElapsedMilliseconds > 80000)
            {
                ctx.Journal($"PIEGE-PERF09 sonde {nom} : sautee (scenario a {swScenarioPiege.ElapsedMilliseconds} ms)");
                return;
            }
            detacher();
            await ctx.PomperAsync();
            var sw = Stopwatch.StartNew();
            long syncTicks = 0;
            double minBlocMsParPose = double.MaxValue;
            long syncTicksBloc = 0, maxTicksBloc = 0;
            int maxIdxBloc = -1;
            long cpuThread0 = LireCpuThreadMs();
            long cpuProc0 = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
            long alloc0 = GC.GetTotalAllocatedBytes(false);
            long gcIdx0 = LireIndexGcPiege();
            for (int i = 0; i < 1000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                long t0Pose = Stopwatch.GetTimestamp();
                poser(i);
                long dtPose = Stopwatch.GetTimestamp() - t0Pose;
                syncTicks += dtPose;
                syncTicksBloc += dtPose;
                if (dtPose > maxTicksBloc) { maxTicksBloc = dtPose; maxIdxBloc = i; }
                if (i % 500 == 499)
                {
                    var metriques = JournalBlocSondePiege(nom, i / 500, syncTicksBloc, cpuThread0, cpuProc0, alloc0, gcIdx0, maxTicksBloc, maxIdxBloc);
                    double blocMsParPose = metriques.SyncMs / 500.0;
                    if (blocMsParPose < minBlocMsParPose) minBlocMsParPose = blocMsParPose;
                    await ctx.PomperAsync();
                    syncTicksBloc = 0; maxTicksBloc = 0; maxIdxBloc = -1;
                    cpuThread0 = LireCpuThreadMs();
                    cpuProc0 = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
                    alloc0 = GC.GetTotalAllocatedBytes(false);
                    gcIdx0 = LireIndexGcPiege();
                }
            }
            await ctx.PomperAsync();
            sw.Stop();
            double syncMs = syncTicks * 1000.0 / Stopwatch.Frequency;
            ctx.Journal($"PIEGE-PERF09 sonde {nom} : total={sw.ElapsedMilliseconds} ms, sync={syncMs:0} ms / 1000 poses ({syncMs / 1000.0:0.000} ms/pose sync)");
            sondesMsParPosePiege[nom] = (syncMs / 1000.0, minBlocMsParPose);
            rattacher();
            await ctx.PomperAsync();
        }

        // Témoin natif v2 (R5, journal-seul, après toutes les
        // assertions) : Slider et TextBox WPF natifs liés en
        // TwoWay à la même source, mêmes poses et mêmes métriques
        // par bloc de 500 que les sondes. Si le témoin reproduit
        // des stalls > 1 000 ms avec la même signature R1-R4, le
        // mécanisme est natif/harnais, pas librairie. Aucune
        // assertion sur le témoin ; contrôles retirés et bindings
        // nettoyés en fin de sonde, panneau restauré.
        async Task SondeTemoinNatifPiege()
        {
            if (swScenarioPiege.ElapsedMilliseconds > 80000)
            {
                ctx.Journal($"PIEGE-PERF09 sonde temoin-natif : sautee (scenario a {swScenarioPiege.ElapsedMilliseconds} ms)");
                return;
            }
            var sliderNatif = new System.Windows.Controls.Slider { Minimum = 0, Maximum = 100, Width = 320 };
            var texteNatif = new System.Windows.Controls.TextBox { Width = 320 };
            panneau.Children.Add(sliderNatif);
            panneau.Children.Add(texteNatif);
            BindingOperations.SetBinding(sliderNatif, System.Windows.Controls.Slider.ValueProperty,
                new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
            BindingOperations.SetBinding(texteNatif, System.Windows.Controls.TextBox.TextProperty,
                new Binding(nameof(SourceLieeStress.Texte)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            await ctx.PomperAsync();

            async Task PosesTemoin(string nom, Action<int> poser)
            {
                long syncTicksBloc = 0, maxTicksBloc = 0;
                int maxIdxBloc = -1;
                long cpuThread0 = LireCpuThreadMs();
                long cpuProc0 = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
                long alloc0 = GC.GetTotalAllocatedBytes(false);
                long gcIdx0 = LireIndexGcPiege();
                for (int i = 0; i < 1000; i++)
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    long t0Pose = Stopwatch.GetTimestamp();
                    poser(i);
                    long dtPose = Stopwatch.GetTimestamp() - t0Pose;
                    syncTicksBloc += dtPose;
                    if (dtPose > maxTicksBloc) { maxTicksBloc = dtPose; maxIdxBloc = i; }
                    if (i % 500 == 499)
                    {
                        JournalBlocSondePiege(nom, i / 500, syncTicksBloc, cpuThread0, cpuProc0, alloc0, gcIdx0, maxTicksBloc, maxIdxBloc);
                        await ctx.PomperAsync();
                        syncTicksBloc = 0; maxTicksBloc = 0; maxIdxBloc = -1;
                        cpuThread0 = LireCpuThreadMs();
                        cpuProc0 = (long)Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
                        alloc0 = GC.GetTotalAllocatedBytes(false);
                        gcIdx0 = LireIndexGcPiege();
                    }
                }
            }

            await PosesTemoin("temoin-natif-valeur", i => source.Valeur = i % 101);
            await PosesTemoin("temoin-natif-texte", i => source.Texte = $"n{i}");
            await ctx.PomperAsync();
            BindingOperations.ClearBinding(sliderNatif, System.Windows.Controls.Slider.ValueProperty);
            BindingOperations.ClearBinding(texteNatif, System.Windows.Controls.TextBox.TextProperty);
            panneau.Children.Remove(sliderNatif);
            panneau.Children.Remove(texteNatif);
            await ctx.PomperAsync();
        }

        await SondePiege("aucun-binding",
            () => { DelierSlider(); DelierRating(); DelierNumeric(); DelierTexte(); },
            () => { LierSlider(); LierRating(); LierNumeric(); LierTexte(); },
            i => source.Valeur = i % 101);
        await SondePiege("slider-seul",
            () => { DelierRating(); DelierNumeric(); },
            () => { LierRating(); LierNumeric(); },
            i => source.Valeur = i % 101);
        await SondePiege("rating-seul",
            () => { DelierSlider(); DelierNumeric(); },
            () => { LierSlider(); LierNumeric(); },
            i => source.Valeur = i % 101);
        await SondePiege("numeric-seul",
            () => { DelierSlider(); DelierRating(); },
            () => { LierSlider(); LierRating(); },
            i => source.Valeur = i % 101);
        await SondePiege("texte-seul",
            () => { DelierSlider(); DelierRating(); DelierNumeric(); },
            () => { LierSlider(); LierRating(); LierNumeric(); },
            i => source.Texte = $"s{i}");
        await SondeTemoinNatifPiege();

        // Lecture automatique règle A révisée (v4, journal-seul) :
        // applique les seuils pré-enregistrés journalisés avant
        // le témoin avant, sans aucun ajustement après mesure.
        // Une seule ligne : signature complète OUI/NON, chaque
        // critère chiffré (témoin avant/après, stalls présents
        // ou non dans la fenêtre témoin). Aucune assertion : la
        // ligne nomme, Samuel tranche la continuité ×5.
        {
            var stallsSeg1 = seg1BlocsPiege.FindAll(b => b.SyncMs > 1000);
            int stallsSeg3 = seg3BlocsPiege.FindAll(b => b.SyncMs > 1000).Count;
            bool c1 = stallsSeg1.Count > 0 && stallsSeg3 == 0 && stallsSeg1.TrueForAll(b =>
            {
                int idx = seg1BlocsPiege.IndexOf(b);
                long heapAvant = idx > 0 ? seg1BlocsPiege[idx - 1].HeapKo : long.MaxValue;
                return b.DGcIdx >= 1 && b.HeapKo < heapAvant;
            });
            bool c2 = stallsSeg1.Count > 0 && stallsSeg1.TrueForAll(b => b.CpuThreadMs >= 0 && b.CpuThreadMs * 4 < b.SyncMs);
            bool c3 = stallsSeg1.Count > 0 && stallsSeg1.TrueForAll(b => b.PauseGcMs >= 0 && b.DGcIdx <= 1 && b.PauseGcMs * 4 < b.SyncMs);
            bool temoinStalle(List<(int Bloc, long SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long AllocKo, long HeapKo)> blocs) =>
                blocs.Exists(b => b.SyncMs > 1000 && b.CpuThreadMs >= 0 && b.CpuThreadMs * 4 < b.SyncMs);
            long temoinMax(List<(int Bloc, long SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long AllocKo, long HeapKo)> blocs) =>
                blocs.Count == 0 ? -1 : blocs.Max(b => b.SyncMs);
            // Lecture C1 applicable aux blocs témoin (v5,
            // journal-seul) : un bloc témoin est « au seuil
            // d'allocation » si dGcIdx >= 1 et heapKo en chute
            // vs le bloc témoin précédent (heap d'entrée du
            // témoin pour le bloc 0 ; heap d'entrée inconnu
            // (-1) = chute du bloc 0 non lisible, jamais
            // supposée). Le critère C4 ne change pas : cette
            // lecture dit seulement si un stall témoin porte
            // la signature C1 des stalls seg1, et, sans stall,
            // si la trajectoire de heap du témoin a seulement
            // approché le seuil du cycle d'allocation.
            bool AuSeuilAllocationTemoin(List<(int Bloc, long SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long AllocKo, long HeapKo)> blocs, int idx, long heapEntree)
            {
                var b = blocs[idx];
                long heapAvant = idx > 0 ? blocs[idx - 1].HeapKo : heapEntree;
                return b.DGcIdx >= 1 && heapAvant >= 0 && b.HeapKo < heapAvant;
            }
            string DetailTemoin(List<(int Bloc, long SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long AllocKo, long HeapKo)> blocs, long heapEntree)
            {
                if (blocs.Count == 0) return "saute";
                var morceaux = new List<string>();
                for (int i = 0; i < blocs.Count; i++)
                {
                    var b = blocs[i];
                    morceaux.Add($"bloc{b.Bloc} sync={b.SyncMs} allocKo={b.AllocKo} heapKo={b.HeapKo} dGcIdx={b.DGcIdx} seuilAllocation={OuiNon(AuSeuilAllocationTemoin(blocs, i, heapEntree))}");
                }
                return $"heapEntree={heapEntree} Ko, " + string.Join(", ", morceaux);
            }
            string LectureC1Temoin(List<(int Bloc, long SyncMs, long CpuThreadMs, double PauseGcMs, long DGcIdx, long AllocKo, long HeapKo)> blocs, long heapEntree)
            {
                if (blocs.Count == 0) return "temoin saute, lecture C1 temoin impossible";
                for (int i = 0; i < blocs.Count; i++)
                {
                    var b = blocs[i];
                    if (b.SyncMs > 1000 && b.CpuThreadMs >= 0 && b.CpuThreadMs * 4 < b.SyncMs)
                        return AuSeuilAllocationTemoin(blocs, i, heapEntree)
                            ? $"stall temoin bloc{b.Bloc} au seuil d'allocation (lecture C1 temoin : dGcIdx>=1 + chute heap, signature hote comme seg1)"
                            : $"stall temoin bloc{b.Bloc} hors seuil d'allocation (lecture C1 temoin : chute heap/dGcIdx absents, stall temoin de nature differente des stalls seg1)";
                }
                bool seuilApproche = false;
                for (int i = 0; i < blocs.Count; i++) seuilApproche |= AuSeuilAllocationTemoin(blocs, i, heapEntree);
                return seuilApproche
                    ? "aucun stall temoin, mais un bloc temoin au seuil d'allocation (dGcIdx>=1 + chute heap sans stall : le temoin a traverse le seuil sans attente hote)"
                    : "aucun stall temoin et aucun bloc temoin au seuil d'allocation (le temoin n'a pas traverse le seuil du cycle d'allocation dans sa fenetre)";
            }
            long allocMoyenSeg1 = seg1BlocsPiege.Count == 0 ? -1 : seg1BlocsPiege.Sum(b => b.AllocKo) / seg1BlocsPiege.Count;
            long allocMoyenTemoinAvant = temoinAvantBlocsPiege.Count == 0 ? -1 : temoinAvantBlocsPiege.Sum(b => b.AllocKo) / temoinAvantBlocsPiege.Count;
            long allocMoyenTemoinApres = temoinApresBlocsPiege.Count == 0 ? -1 : temoinApresBlocsPiege.Sum(b => b.AllocKo) / temoinApresBlocsPiege.Count;
            bool c4 = temoinStalle(temoinAvantBlocsPiege) || temoinStalle(temoinApresBlocsPiege);
            string[] sondesC5 = { "slider-seul", "rating-seul", "numeric-seul", "texte-seul" };
            bool c5 = Array.TrueForAll(sondesC5, n => sondesMsParPosePiege.TryGetValue(n, out var v) && v.MinBlocMsParPose <= 0.022);
            bool signature = stallsSeg1.Count > 0 && c1 && c2 && c3 && c4 && c5;
            string raison = signature ? "episode hote signe complet"
                : stallsSeg1.Count == 0 ? "aucun stall seg1"
                : !c1 ? "C1 manquant (stall hors seuil d'allocation ou seg3 stalle)"
                : !c2 ? "C2 manquant (cpuThread non negligeable pendant stall)"
                : !c3 ? "C3 manquant (pause GC non refutee ou mesure incomplete)"
                : !c4 ? "C4 manquant (temoin natif non stalle dans la fenetre)"
                : "C5 manquant (sonde librairie sans bloc propre <=0.022 ms/pose)";
            string OuiNon(bool v) => v ? "OUI" : "NON";
            string stallsTxt = stallsSeg1.Count == 0 ? "aucun" : string.Join(",", stallsSeg1.ConvertAll(b => b.Bloc.ToString()));
            string c2Txt = stallsSeg1.Count == 0 ? "-" : string.Join(", ", stallsSeg1.ConvertAll(b => $"bloc{b.Bloc} cpuThread={b.CpuThreadMs}/{b.SyncMs}"));
            string c3Txt = stallsSeg1.Count == 0 ? "-" : string.Join(", ", stallsSeg1.ConvertAll(b => $"bloc{b.Bloc} pauseGc={b.PauseGcMs:0.0} ms dGcIdx={b.DGcIdx}"));
            string c5Txt = string.Join(", ", Array.ConvertAll(sondesC5, n => sondesMsParPosePiege.TryGetValue(n, out var v) ? $"{n} total={v.TotalMsParPose:0.000} minBloc={v.MinBlocMsParPose:0.000}" : $"{n} sautee"));
            ctx.Journal($"PIEGE-PERF09 lecture regle A revisee : signature complete={OuiNon(signature)} ({raison}) ; stalls seg1=[{stallsTxt}] seg3={stallsSeg3} ; C1={OuiNon(c1)} ; C2={OuiNon(c2)} ({c2Txt}) ; C3={OuiNon(c3)} ({c3Txt}) ; C4={OuiNon(c4)} (temoin avant max={temoinMax(temoinAvantBlocsPiege)} ms, apres max={temoinMax(temoinApresBlocsPiege)} ms, stall temoin avant={OuiNon(temoinStalle(temoinAvantBlocsPiege))} apres={OuiNon(temoinStalle(temoinApresBlocsPiege))} ; v5 detail temoin avant : {DetailTemoin(temoinAvantBlocsPiege, temoinAvantHeap0Piege)} ; detail temoin apres : {DetailTemoin(temoinApresBlocsPiege, temoinApresHeap0Piege)} ; allocKo moyen par bloc : seg1={allocMoyenSeg1} Ko, temoin avant={allocMoyenTemoinAvant} Ko, temoin apres={allocMoyenTemoinApres} Ko ; lecture C1 temoin avant : {LectureC1Temoin(temoinAvantBlocsPiege, temoinAvantHeap0Piege)} ; lecture C1 temoin apres : {LectureC1Temoin(temoinApresBlocsPiege, temoinApresHeap0Piege)} ; critere C4 inchange) ; C5={OuiNon(c5)} ({c5Txt} ms/pose)");
        }
        // Piège v6 (push 239, journal-seul) : complète C1/C4,
        // incomplets au journal 272 (stalls seg1 blocs
        // 3/8/11/13/18, tous dGcIdx=1 avec chute de heap
        // 5 728-15 356 Ko, cpuThread ≤ 47 ms, pauses GC
        // ≤ 18,8 ms ; témoin natif v4 jamais stallé : il
        // n'alloue que ~208 Ko/bloc contre ~2 130 Ko/bloc
        // pour seg1, il ne traverse donc jamais le seuil
        // GC dans la fenêtre — C4 v4 est structurellement
        // incapable de trancher, pas une preuve contre
        // l'épisode hôte).
        // C1v2 quantifie la chute : stall au seuil GC =
        // dGcIdx ≥ 1 ET chute heapKo ≥ 4 000 Ko vs bloc
        // précédent (272 : 14 760 / 13 082 / 15 356 /
        // 5 728 / 13 166 — tous ≥ 4 000) ; seg3 zéro stall.
        // C4v2 : témoin natif à allocation appariée —
        // Slider WPF natif TwoWay, 6 blocs de 500 poses,
        // chaque bloc alloue en plus ~2 130 Ko retenus en
        // tampons tournants (même croissance de tas que
        // seg1), heapKo journalisé par bloc ; stall témoin
        // = bloc (poses + allocation) > 1 000 ms avec
        // cpuThread < 25 % du bloc et chute heap ≥ 4 000
        // Ko au bloc stallé. Seuils pré-enregistrés
        // journalisés avant la mesure v6 ; lecture v6 =
        // stalls seg1 présents ET C1v2 ET C2 ET C3 ET C5
        // ET (C4 OU C4v2). Aucune assertion, aucun plafond
        // touché ; exceptions absorbées et journalisées ;
        // témoin déplacé avant seg1 en v7 (plus de saut
        // borne 60 s) ; temps exclu de la durée jugée.
        try
        {
            var stallsV5 = seg1BlocsPiege.FindAll(x => x.SyncMs > 1000);
            int stallsSeg3V5 = seg3BlocsPiege.FindAll(x => x.SyncMs > 1000).Count;
            string ChuteTxt(int idx) => idx > 0 ? (seg1BlocsPiege[idx - 1].HeapKo - seg1BlocsPiege[idx].HeapKo).ToString() : "-";
            bool c1v2 = stallsV5.Count > 0 && stallsSeg3V5 == 0 && stallsV5.TrueForAll(x =>
            {
                int idx = seg1BlocsPiege.IndexOf(x);
                return idx > 0 && x.DGcIdx >= 1 && seg1BlocsPiege[idx - 1].HeapKo - x.HeapKo >= 4000;
            });
            bool c2v5 = stallsV5.Count > 0 && stallsV5.TrueForAll(x => x.CpuThreadMs >= 0 && x.CpuThreadMs * 4 < x.SyncMs);
            bool c3v5 = stallsV5.Count > 0 && stallsV5.TrueForAll(x => x.PauseGcMs >= 0 && x.DGcIdx <= 1 && x.PauseGcMs * 4 < x.SyncMs);
            bool c4v5 = temoinAvantBlocsPiege.Exists(x => x.SyncMs > 1000 && x.CpuThreadMs >= 0 && x.CpuThreadMs * 4 < x.SyncMs)
                || temoinApresBlocsPiege.Exists(x => x.SyncMs > 1000 && x.CpuThreadMs >= 0 && x.CpuThreadMs * 4 < x.SyncMs);
            string[] sondesC5V5 = { "slider-seul", "rating-seul", "numeric-seul", "texte-seul" };
            bool c5v5 = Array.TrueForAll(sondesC5V5, n => sondesMsParPosePiege.TryGetValue(n, out var v) && v.MinBlocMsParPose <= 0.022);

            // C4v2 lu avant seg1 depuis la v7 (voir
            // TemoinAppariePiege) : plus de saut borne 60 s.
            bool c4v2 = c4v2Piege;
            string c4v2Txt = c4v2TxtPiege;

            bool signatureV5 = stallsV5.Count > 0 && c1v2 && c2v5 && c3v5 && c5v5 && (c4v5 || c4v2);
            string raisonV5 = signatureV5 ? "episode hote signe complet (v5)"
                : stallsV5.Count == 0 ? "aucun stall seg1"
                : !c1v2 ? "C1v2 manquant (stall sans chute heap>=4000 Ko au seuil GC, ou seg3 stalle)"
                : !c2v5 ? "C2 manquant (cpuThread non negligeable pendant stall)"
                : !c3v5 ? "C3 manquant (pause GC non refutee ou mesure incomplete)"
                : !c5v5 ? "C5 manquant (sonde librairie sans bloc propre <=0.022 ms/pose)"
                : "C4/C4v2 manquants (aucun temoin natif stalle, apparie inclus)";
            string OuiNonV5(bool v) => v ? "OUI" : "NON";
            string stallsTxtV5 = stallsV5.Count == 0 ? "aucun" : string.Join(", ", stallsV5.ConvertAll(x => $"bloc{x.Bloc} chute={ChuteTxt(seg1BlocsPiege.IndexOf(x))} Ko dGcIdx={x.DGcIdx}"));
            ctx.Journal($"PIEGE-PERF09 lecture v6 : signature v6={OuiNonV5(signatureV5)} ({raisonV5}) ; stalls seg1=[{stallsTxtV5}] seg3={stallsSeg3V5} ; C1v2={OuiNonV5(c1v2)} ; C2={OuiNonV5(c2v5)} ; C3={OuiNonV5(c3v5)} ; C4={OuiNonV5(c4v5)} ; C4v2={OuiNonV5(c4v2)} ({c4v2Txt}) ; C5={OuiNonV5(c5v5)}");
            // Compteur journal-seul (lot 263) : attente nette
            // par bloc stallé = sync - cpuThread - pauseGc.
            // Local 2026-12-13 : jugée 24 007 > plafond 21 000,
            // signature hôte incomplète (C1/C1v2 manquants :
            // seg3 stallé aussi, chutes heap < 4 000 Ko) alors
            // que chaque stall est une attente quasi pure
            // (cpuThread 79-203 ms et pauseGc 6-18 ms sur
            // 954-1 733 ms muraux). L'attente nette en un
            // nombre par stall rend cette part lisible sans
            // recalcul ; aucun seuil ni verdict touché.
            string attenteNetteTxt = string.Join(", ", seg1BlocsPiege
                .Where(b => b.SyncMs > 1000)
                .Select(b => $"bloc{b.Bloc}={b.SyncMs - b.CpuThreadMs - (long)b.PauseGcMs}/{b.SyncMs} ms"));
            string attenteNetteSeg3Txt = string.Join(", ", seg3BlocsPiege
                .Where(b => b.SyncMs > 1000)
                .Select(b => $"bloc{b.Bloc}={b.SyncMs - b.CpuThreadMs - (long)b.PauseGcMs}/{b.SyncMs} ms"));
            ctx.Journal($"PIEGE-PERF09 attente-nette stalls (sync-cpuThread-pauseGc / sync) : seg1=[{attenteNetteTxt}] seg3=[{attenteNetteSeg3Txt}]");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-PERF09 v6 : exception absorbee ({ex.GetType().Name} : {ex.Message}) — lecture v6 indisponible, verdict inchange");
        }
        // Arrêt du heartbeat v7 et lecture (après tous les
        // segments jugés : aucune lecture ne coûte aux
        // segments). Écart > 1 000 ms = le fil threadpool
        // lui-même n'a pas été schedulé : en phase avec
        // un stall UI, c'est le déscheduling
        // processus/hôte ; aucun écart pendant un stall
        // UI = attente propre au fil UI. Lecture
        // seulement, verdict formel inchangé.
        lock (verrouHeartbeatPiege) arretHeartbeatPiege = true;
        heartbeatPiege?.Dispose();
        string ecartsHeartbeatTxt;
        long ecartMaxHeartbeatLu;
        lock (verrouHeartbeatPiege)
        {
            ecartMaxHeartbeatLu = ecartMaxHeartbeatPiege;
            ecartsHeartbeatTxt = ecartsHeartbeatPiege.Count == 0
                ? "aucun"
                : string.Join(", ", ecartsHeartbeatPiege.ConvertAll(e =>
                    $"debut~{e.DebutMs} ms ecart={e.EcartMs} ms cpuProc={e.CpuProcMs} ms"));
        }
        ctx.Journal($"PIEGE-PERF09 heartbeat v7 : battements={System.Threading.Interlocked.Read(ref battementsHeartbeatPiege)} (Timer threadpool 250 ms), ecartMax={ecartMaxHeartbeatLu} ms, ecarts>1000ms=[{ecartsHeartbeatTxt}]");
        ctx.Journal($"PIEGE-PERF09 fin : scenario={swScenarioPiege.ElapsedMilliseconds} ms, GC0={GC.CollectionCount(0)}, GC1={GC.CollectionCount(1)}, GC2={GC.CollectionCount(2)}");
    }
}

// ---------------------------------------------------------------------
// PERF-10 — Création / destruction ×1000, 3 cycles (fuites)
// ---------------------------------------------------------------------
public sealed class PerfCreationDestruction : ScenarioBase
{
    public override string Id => "PERF-10";
    public override string Groupe => "Performance";
    public override string Titre => "Création/destruction de 1000 contrôles ×3 cycles (fuites)";
    public override string Controle => "Tous (28 types en rotation)";
    public override string Description =>
        "Trois cycles de 1000 contrôles créés, affichés puis détruits. Après chaque cycle : collecte forcée, " +
        "comptage des instances encore vivantes par WeakReference (0 attendu) et croissance mémoire nette " +
        "(cycle 3 − cycle 1 ≤ 16 Mio). Un échauffement de 100 contrôles charge les templates avant la mesure.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Seuil réécrit (phase Lents, 2026-12-05) : coût dominant
    // mesuré = création + layout + destruction des 3 cycles
    // (53 280 ms sur 67 686 ms au run 507d5b1 ; le reste =
    // collectes forcées inter-cycles et échauffement) —
    // instanciation des templates des 28 types + mesure/
    // arrange WPF, inhérente. Cycles décroissants au run
    // 507d5b1 (23 238 → 17 018 → 13 024 ms) : charge machine
    // décroissante en début de run + coûts one-time du
    // cycle 1 (JIT des chemins OnApplyTemplate, fontes) ; en
    // régime établi (cycle 3) : 13,0 ms/contrôle, contre
    // ~5,3 ms/contrôle au round 5 complet. Seuil 60 000 =
    // régime établi mesuré ×3 cycles + collectes, avec marge ;
    // le filet fuite (0 instance vivante, croissance mémoire)
    // reste l'assertion du scénario, le seuil ne fait que
    // signaler une régression d'instanciation par contrôle.
    public override long SeuilLentMs => 60000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var defilement = new ScrollViewerCustom { Height = 430 };
        var panneau = new StackPanel();
        defilement.Content = panneau;
        ctx.Zone.Children.Add(defilement);
        await ctx.PomperAsync();

        // Échauffement : templates, styles et caches statiques se chargent ici,
        // pas pendant les cycles mesurés.
        await CreerEtDetruireAsync(ctx, panneau, 100);
        long base0 = ctx.MemoireApresCollecte();
        ctx.Journal($"Base après échauffement : {FabriqueStress.Kio(base0)}");

        long memoireCycle1 = 0, memoireCycle3 = 0;
        for (int cycle = 1; cycle <= 3; cycle++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            var references = new List<WeakReference<FrameworkElement>>();
            await ctx.ChronometrerAsync($"Cycle {cycle} : création + layout + destruction de 1000 contrôles",
                async () => references = await CreerEtDetruireAsync(ctx, panneau, 1000, cycle * 1000));
            // Diagnostic + libération souris (round 5, même
            // traitement que VIE-01) : nomme l'élément survolé,
            // retire le panneau du hit-test le temps d'un
            // layout (réévaluation MouseOver, sources WPF),
            // puis restaure avant comptage.
            ctx.Journal($"Diagnostic souris cycle {cycle} : DirectlyOver = {Mouse.PrimaryDevice.DirectlyOver?.GetType().Name ?? "null"}");
            defilement.Visibility = Visibility.Collapsed;
            defilement.UpdateLayout();
            await ctx.PomperAsync();
            defilement.Visibility = Visibility.Visible;
            await ctx.PomperAsync();
            await ctx.AttendreAsync(300); // laisse les minuteurs one-shot se terminer
            long memoire = ctx.MemoireApresCollecte();
            int vivantes = FabriqueStress.CompterVivantes(references);
            ctx.Journal($"Cycle {cycle} : mémoire {FabriqueStress.Kio(memoire)} (Δ base {FabriqueStress.Kio(memoire - base0)}), instances vivantes {vivantes} / 1000");
            ctx.Verifier(vivantes == 0,
                $"Cycle {cycle} : {vivantes} instance(s) encore vivante(s) après destruction + GC forcé (fuite d'abonnement ou de référence)");
            if (cycle == 1) memoireCycle1 = memoire;
            if (cycle == 3) memoireCycle3 = memoire;
        }

        FabriqueStress.VerifierCroissance(ctx, memoireCycle1, memoireCycle3, FabriqueStress.SeuilFuiteOctets,
            "cycles 1 → 3 (1000 contrôles détruits par cycle)");
    }

    /// <summary>
    /// Crée <paramref name="nombre"/> contrôles, les affiche, puis les
    /// retire et ne conserve que des WeakReference : aucune référence
    /// forte ne survit à l'appel (les locales meurent ici).
    /// </summary>
    private static async Task<List<WeakReference<FrameworkElement>>> CreerEtDetruireAsync(
        ContexteScenario ctx, StackPanel panneau, int nombre, int depart = 0)
    {
        var references = new List<WeakReference<FrameworkElement>>(nombre);
        var crees = new List<FrameworkElement>(nombre);
        // « controle » déclaré hors boucle (round 5, même cause
        // que VIE-01/MAX-07) : variable de boucle d'une méthode
        // async = champ de la machine à états, retenue par la
        // chaîne d'awaiters du scénario ; elle retenait le
        // dernier contrôle créé (round 4 : 1 instance vivante
        // sur 1000, exactement celle-là).
        FrameworkElement? controle = null;
        for (int i = 0; i < nombre; i++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            controle = FabriqueStress.CreerControleMixte(depart + i);
            crees.Add(controle);
            references.Add(new WeakReference<FrameworkElement>(controle));
            panneau.Children.Add(controle);
        }
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        panneau.Children.Clear();
        crees.Clear();
        controle = null;
        await ctx.PomperAsync();
        return references;
    }
}

// ---------------------------------------------------------------------
// PERF-11 — Toast ×100 en rafale
// ---------------------------------------------------------------------
public sealed class PerfToast100 : ScenarioBase
{
    public override string Id => "PERF-11";
    public override string Groupe => "Performance";
    public override string Titre => "Toast ×100 en rafale : affichage, fermeture, mémoire";
    public override string Controle => "ToastCustom";
    public override string Description =>
        "100 ToastCustom.Show en rafale (durée 0,3 s, 4 types en rotation) : la pile est plafonnée à " +
        "10 toasts simultanés (v59, Lot 2A), puis tous disparaissent et sont retirés de l'arbre visuel. " +
        "Deuxième rafale persistante de 20 Show (durée 0) : 10 présents (plafond), les plus récents, " +
        "fermés à la main. Mémoire vérifiée (8 Mio).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : dominant par
    // construction — l'attente d'expiration délibérée de
    // 2 500 ms (+ 200 ms finale) sur un total mesuré de
    // 3 305-3 847 ms ; les 100 Show ne coûtent que
    // 145-269 ms (chrono du scénario). Seuil 15 000 sans
    // mesure à l'appui (×3,9 le max) : signalé à l'audit,
    // conservé comme garde.
    public override long SeuilLentMs => 15000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var hote = new Grid();
        ctx.Zone.Children.Add(hote);
        await ctx.PomperAsync();
        long avant = ctx.MemoireApresCollecte();

        var types = new[] { ToastType.Info, ToastType.Success, ToastType.Warning, ToastType.Error };
        ctx.Chronometrer("100 × ToastCustom.Show (durée 0,3 s)", () =>
        {
            for (int i = 0; i < 100; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                ToastCustom.Show(hote, $"Toast {i}", $"Message de stress n°{i}", types[i % 4], 0.3);
            }
        });
        await ctx.PomperAsync();
        ctx.Journal($"Toasts présents juste après la rafale : {hote.Children.Count} / 100");
        // Plafond de pile (v59, Lot 2A — BornesSecurite.MaxToastsParPile = 10,
        // Securite.cs ; expulsion des plus anciens prouvée par L2A-03) :
        // après 100 Show, au plus 10 toasts simultanés (moins si des
        // durées de 0,3 s ont déjà expiré pendant le pompage).
        ctx.Verifier(hote.Children.Count <= 10,
            $"Plafond de pile dépassé : {hote.Children.Count} toasts présents après 100 Show, attendu au plus 10 (Lot 2A)");

        await ctx.AttendreAsync(2500);
        ctx.Journal($"Toasts restants après 2,5 s : {hote.Children.Count}");
        ctx.VerifierEgal(0, hote.Children.Count, "Toasts non retirés de l'arbre visuel après leur durée");

        ctx.Chronometrer("20 × ToastCustom.Show persistants (durée 0)", () =>
        {
            for (int i = 0; i < 20; i++)
                ToastCustom.Show(hote, $"Persistant {i}", "Fermeture manuelle", ToastType.Warning, 0);
        });
        await ctx.PomperAsync();
        // Aligné sur le plafond documenté (correctif PERF-11) :
        // 10 toasts simultanés par pile (v59, Lot 2A —
        // BornesSecurite.MaxToastsParPile, Securite.cs ; les
        // plus anciens sont fermés à l'arrivée des nouveaux,
        // prouvé par L2A-03). 20 Show persistants -> 10
        // présents, les plus récents (Persistant 10 à 19).
        ctx.VerifierEgal(10, hote.Children.Count, "Toasts persistants présents (plafond 10/pile, Lot 2A)");
        string[] titresRestants = hote.Children.OfType<ToastCustom>().Select(t => t.Title).OrderBy(t => t).ToArray();
        string[] titresAttendus = Enumerable.Range(10, 10).Select(i => $"Persistant {i}").OrderBy(t => t).ToArray();
        ctx.Journal($"Persistants restants : [{string.Join(", ", titresRestants)}]");
        ctx.Verifier(titresRestants.SequenceEqual(titresAttendus),
            $"Persistants restants [{string.Join(", ", titresRestants)}], attendu les 10 plus récents [Persistant 10..19] (plafond Lot 2A)");

        foreach (var toast in hote.Children.OfType<ToastCustom>().ToList())
            toast.IsOpen = false;
        await ctx.PomperAsync();
        await ctx.AttendreAsync(200);
        ctx.VerifierEgal(0, hote.Children.Count, "Toasts persistants non retirés après IsOpen=false");

        long apres = ctx.MemoireApresCollecte();
        FabriqueStress.VerifierCroissance(ctx, avant, apres, FabriqueStress.SeuilBasculeOctets, "120 Show (plafond 10/pile) affichés puis fermés");
    }
}

// ---------------------------------------------------------------------
// PERF-12 — ProgressBar IsIndeterminate ×50 retirées
// ---------------------------------------------------------------------
public sealed class PerfProgressIndetermine : ScenarioBase
{
    public override string Id => "PERF-12";
    public override string Groupe => "Performance";
    public override string Titre => "ProgressBar indéterminées ×75 : animation puis retrait";
    public override string Controle => "ProgressBarCustom, CircularProgressBarCustom";
    public override string Description =>
        "50 ProgressBarCustom + 25 CircularProgressBarCustom en mode indéterminé (animations en cours), puis retrait " +
        "complet : les horloges d'animation doivent s'arrêter au déchargement (0 instance vivante après GC). " +
        "Seconde phase : retrait/ré-ajout des mêmes instances, l'animation doit repartir sans crash.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 1 917-2 501 ms. Dominant par construction : 1 500 ms
    // d'attentes délibérées (500 ms d'animation + 400 ms
    // avant collecte + 300 + 300 ms de ré-ajout) ; le solde
    // (création des 75 barres + collectes GC) est nommé par
    // les chronos ci-dessous. Seuil 15 000 sans mesure à
    // l'appui (×6 le max) : signalé, conservé.
    public override long SeuilLentMs => 15000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var defilement = new ScrollViewerCustom { Height = 430, Content = panneau };
        ctx.Zone.Children.Add(defilement);
        await ctx.PomperAsync();
        long avant = ctx.MemoireApresCollecte();

        var references = await CreerAnimerRetirerAsync(ctx, panneau);
        await ctx.AttendreAsync(400);
        long apres = ctx.MemoireApresCollecte();
        int vivantes = FabriqueStress.CompterVivantes(references);
        ctx.Journal($"Instances vivantes après retrait + GC : {vivantes} / 75");
        ctx.Verifier(vivantes == 0,
            $"{vivantes} barre(s) indéterminée(s) encore vivante(s) après retrait : une horloge d'animation ou un abonnement retient l'instance");
        FabriqueStress.VerifierCroissance(ctx, avant, apres, FabriqueStress.SeuilBasculeOctets, "75 barres indéterminées retirées");

        // Phase 2 : mêmes instances retirées puis ré-ajoutées.
        var barres = new List<ProgressBarCustom>();
        for (int i = 0; i < 10; i++)
        {
            var b = new ProgressBarCustom { Width = 300, IsIndeterminate = true };
            barres.Add(b);
            panneau.Children.Add(b);
        }
        await ctx.PomperAsync();
        await ctx.AttendreAsync(300);
        panneau.Children.Clear();
        await ctx.PomperAsync();
        foreach (var b in barres) panneau.Children.Add(b);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(300);
        ctx.Verifier(barres.All(b => b.IsIndeterminate && b.IsLoaded),
            "Après ré-ajout, une barre n'est plus indéterminée ou n'est plus chargée");
        ctx.Journal("Ré-ajout des mêmes instances : animations reparties sans crash.");
        panneau.Children.Clear();
        await ctx.PomperAsync();
    }

    private static async Task<List<WeakReference<FrameworkElement>>> CreerAnimerRetirerAsync(
        ContexteScenario ctx, StackPanel panneau)
    {
        var references = new List<WeakReference<FrameworkElement>>();
        var crees = new List<FrameworkElement>();
        // Variables de boucle hors boucle (audit round 5,
        // famille PERF-10) : nullées avant la dernière pompe.
        ProgressBarCustom? b = null;
        for (int i = 0; i < 50; i++)
        {
            b = new ProgressBarCustom { Width = 300, IsIndeterminate = true };
            crees.Add(b);
            references.Add(new WeakReference<FrameworkElement>(b));
            panneau.Children.Add(b);
        }
        b = null;
        CircularProgressBarCustom? c = null;
        for (int i = 0; i < 25; i++)
        {
            c = new CircularProgressBarCustom { Width = 48, Height = 48, IsIndeterminate = true };
            crees.Add(c);
            references.Add(new WeakReference<FrameworkElement>(c));
            panneau.Children.Add(c);
        }
        c = null;
        await ctx.PomperAsync();
        panneau.UpdateLayout();
        await ctx.AttendreAsync(500); // laisser les animations tourner
        panneau.Children.Clear();
        crees.Clear();
        await ctx.PomperAsync();
        return references;
    }
}

// ---------------------------------------------------------------------
// PERF-13 — ScrollViewerCustom imbriqués ×10 niveaux
// ---------------------------------------------------------------------
public sealed class PerfScrollImbriques : ScenarioBase
{
    public override string Id => "PERF-13";
    public override string Groupe => "Performance";
    public override string Titre => "ScrollViewer imbriqués ×10 niveaux : défilement programmatique";
    public override string Controle => "ScrollViewerCustom";
    public override string Description =>
        "10 ScrollViewerCustom imbriqués les uns dans les autres, contenu long à chaque niveau : défilement " +
        "programmatique (milieu, fin, retour) chronométré niveau par niveau, offsets vérifiés dans [0, ScrollableHeight].";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : défilements par niveau
    // mesurés 1-44 ms (10 niveaux) ; total max 1 789 ms. Le
    // dominant est donc la construction des 10 ScrollViewer
    // imbriqués + pompes, nommée par le chrono ci-dessous.
    // Seuil 15 000 sans mesure à l'appui (×8,4 le max) :
    // signalé à l'audit, conservé comme garde.
    public override long SeuilLentMs => 15000;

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
        var niveaux = new List<ScrollViewerCustom>();
        ScrollViewerCustom externe = ConstruireNiveau(0, niveaux);
        ctx.Zone.Children.Add(externe);
        await ctx.PomperAsync();
        externe.UpdateLayout();
        ctx.Journal($"Niveaux construits : {niveaux.Count}");
        ChronoAudit("Construction des 10 ScrollViewer imbriqués");

        long total = 0;
        for (int n = 0; n < niveaux.Count; n++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            var sv = niveaux[n];
            ctx.Journal($"Niveau {n} : ScrollableHeight={sv.ScrollableHeight:0.0}, ViewportHeight={sv.ViewportHeight:0.0}");
            ctx.Verifier(sv.ScrollableHeight > 0, $"Niveau {n} : contenu non défilable (ScrollableHeight=0), le test serait vide");

            total += await ctx.ChronometrerAsync($"Niveau {n} : milieu → fin → retour", async () =>
            {
                sv.ScrollToVerticalOffset(sv.ScrollableHeight / 2);
                await ctx.PomperAsync();
                ctx.Verifier(Math.Abs(sv.VerticalOffset - sv.ScrollableHeight / 2) <= 2,
                    $"Niveau {n} : offset milieu {sv.VerticalOffset:0.0} ≠ {sv.ScrollableHeight / 2:0.0} (±2)");
                sv.ScrollToEnd();
                await ctx.PomperAsync();
                ctx.Verifier(Math.Abs(sv.VerticalOffset - sv.ScrollableHeight) <= 2,
                    $"Niveau {n} : offset fin {sv.VerticalOffset:0.0} ≠ {sv.ScrollableHeight:0.0} (±2)");
                sv.ScrollToHome();
                await ctx.PomperAsync();
                ctx.Verifier(Math.Abs(sv.VerticalOffset) <= 1,
                    $"Niveau {n} : offset retour {sv.VerticalOffset:0.0} ≠ 0 (±1)");
                ctx.Verifier(!double.IsNaN(sv.VerticalOffset), $"Niveau {n} : VerticalOffset NaN");
            });
        }
        ctx.Journal($"Total des défilements (10 niveaux × 3) : {total} ms");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }

    private static ScrollViewerCustom ConstruireNiveau(int niveau, List<ScrollViewerCustom> niveaux)
    {
        var panneau = new StackPanel();
        panneau.Children.Add(new TextBlock { Text = $"Niveau {niveau} — début", FontWeight = FontWeights.Bold });
        if (niveau < 9)
            panneau.Children.Add(ConstruireNiveau(niveau + 1, niveaux));
        for (int i = 0; i < 30; i++)
            panneau.Children.Add(new TextBlock { Text = $"Niveau {niveau} — remplissage {i}", Height = 24 });
        var sv = new ScrollViewerCustom
        {
            Width = 440,
            Height = 340 - niveau * 18,
            Content = panneau
        };
        niveaux.Insert(0, sv); // ordre externe → interne à la fin de la construction récursive
        return sv;
    }
}

// ---------------------------------------------------------------------
// PERF-14 — RichTextBoxCustom 10 000 blocs, bascules Source/Aperçu
// ---------------------------------------------------------------------
public sealed class PerfRichText10000 : ScenarioBase
{
    public override string Id => "PERF-14";
    public override string Groupe => "Performance";
    public override string Titre => "RichTextBox 10 000 blocs : pose + bascules Source/Aperçu ×20";
    public override string Controle => "RichTextBoxCustom";
    public override string Description =>
        "Document Markdown de 10 000 paragraphes : pose du texte chronométrée, puis 20 bascules Source ⇄ Aperçu " +
        "chronométrées une à une (chaque aperçu re-rend le document). Dangereux : le rendu de 10 000 blocs peut " +
        "figer l'interface quelques secondes par bascule sur une machine lente.";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 : bascule 1 vers Aperçu
    // mesurée 3 864-6 366 ms (rendu froid de 10 000 blocs,
    // dominant), bascules suivantes 16-972 ms (cache) ;
    // pose du texte 267-616 ms ; totaux récents
    // 10 401-14 238 ms. Seuil 30 000 conservé : il borne
    // le rendu froid + 20 re-rendus.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < 10000; i++)
            sb.Append($"Paragraphe {i} : texte de remplissage avec du **gras** et de l'*italique*.\n\n");
        string document = sb.ToString();
        ctx.Journal($"Document généré : {document.Length} caractères, 10 000 paragraphes");

        var riche = new RichTextBoxCustom { Width = 560, Height = 420, ShowToolbar = true };
        ctx.Zone.Children.Add(riche);
        await ctx.PomperAsync();

        await ctx.ChronometrerAsync("Pose du texte (10 000 blocs)", async () =>
        {
            riche.Text = document;
            await ctx.PomperAsync();
            riche.UpdateLayout();
        });
        ctx.Journal($"WordCount={riche.WordCount}, CharacterCount={riche.CharacterCount}");
        ctx.Verifier(riche.WordCount > 50000, $"WordCount={riche.WordCount}, attendu > 50 000 pour 10 000 paragraphes");
        ctx.Verifier(riche.Text.Contains("Paragraphe 9999"), "Le dernier paragraphe (9999) est absent du texte relu");

        var durees = new List<long>();
        for (int i = 0; i < 20; i++)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            bool apercu = i % 2 == 0;
            long ms = await ctx.ChronometrerAsync($"Bascule {i + 1}/20 → {(apercu ? "Aperçu" : "Source")}", async () =>
            {
                riche.MarkdownPreview = apercu;
                await ctx.PomperAsync();
                riche.UpdateLayout();
            });
            durees.Add(ms);
        }
        ctx.Journal($"Bascules : min {durees.Min()} ms, max {durees.Max()} ms, moyenne {durees.Average():0} ms, total {durees.Sum()} ms");

        riche.MarkdownPreview = true;
        await ctx.PomperAsync();
        ctx.Verifier(riche.MarkdownPreview, "MarkdownPreview n'est pas resté actif après la dernière bascule");
        ctx.Verifier(riche.Text.Contains("Paragraphe 9999"), "Texte altéré après 20 bascules Source/Aperçu");
    }
}
