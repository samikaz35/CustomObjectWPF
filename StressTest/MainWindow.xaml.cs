using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using StressTest.Scenarios;

namespace StressTest;

/// <summary>
/// Harnais de stress : registre de scénarios groupés, exécution un
/// par un ou en rafale, journal horodaté (RichTextBoxCustom, dogfood),
/// statut par scénario (OK / Crash / Gel / Lent / Anomalie), mesures
/// de durée et de mémoire GC. Un scénario qui casse ne tue pas le
/// harnais : exceptions attrapées, timeouts classés Gel.
/// </summary>
public partial class MainWindow : Window
{
    private readonly CollectionViewSource _vue = new();
    private readonly StringBuilder _journalTexte = new();
    private CancellationTokenSource? _cts;
    private ScenarioBase? _scenarioEnCours;
    private bool _executionEnCours;

    public MainWindow()
    {
        InitializeComponent();

        Loaded += async (_, _) => await LancerModeAutoSiDemandeAsync();

        _vue.Source = RegistreScenarios.Tous;
        _vue.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ScenarioBase.Groupe)));
        _vue.Filter += FiltrerScenario;
        listeScenarios.ItemsSource = _vue.View;

        var groupes = new List<string> { "Tous les groupes" };
        groupes.AddRange(RegistreScenarios.Tous.Select(s => s.Groupe).Distinct().OrderBy(g => g));
        comboGroupe.ItemsSource = groupes;
        comboGroupe.SelectedIndex = 0;
        comboGroupe.SelectionChanged += (_, _) => _vue.View.Refresh();
        recherche.TextChanged += (_, _) => _vue.View.Refresh();

        foreach (var s in RegistreScenarios.Tous)
            s.EtatChange += () => Dispatcher.BeginInvoke(() => _vue.View.Refresh());

        Dispatcher.UnhandledException += SurExceptionDispatcher;
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Journaliser($"💥 Exception AppDomain non gérée : {e.ExceptionObject}");

        Journaliser($"StressTest prêt : {RegistreScenarios.Tous.Count} scénario(s) au registre.");
        Journaliser("Les scénarios « dangereux » peuvent geler l'interface quelques secondes (c'est le constat cherché).");
    }

    // ----- Filtre -----

    private void FiltrerScenario(object sender, FilterEventArgs e)
    {
        if (e.Item is not ScenarioBase s) { e.Accepted = false; return; }
        string groupe = comboGroupe.SelectedItem as string ?? "Tous les groupes";
        if (groupe != "Tous les groupes" && s.Groupe != groupe) { e.Accepted = false; return; }
        string texte = recherche.Text?.Trim() ?? "";
        if (texte.Length == 0) { e.Accepted = true; return; }
        e.Accepted = s.Id.Contains(texte, StringComparison.OrdinalIgnoreCase)
            || s.Titre.Contains(texte, StringComparison.OrdinalIgnoreCase)
            || s.Controle.Contains(texte, StringComparison.OrdinalIgnoreCase);
    }

    private void ListeScenarios_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (listeScenarios.SelectedItem is ScenarioBase s)
        {
            txtScenarioActuel.Text = $"{s.Id} — {s.Titre}  [{s.Controle}]"
                + (s.Dangereux ? "  ⚠ DANGEREUX" : "")
                + (s.Description.Length > 0 ? $"\n{s.Description}" : "");
        }
    }

    // ----- Exécution -----

    private async void BtnLancerUn_Click(object sender, RoutedEventArgs e)
    {
        if (_executionEnCours) return;
        if (listeScenarios.SelectedItem is not ScenarioBase s)
        {
            Journaliser("Aucun scénario sélectionné.");
            return;
        }
        if (s.Dangereux && !ConfirmerDangereux(new[] { s })) return;
        await ExecuterListeAsync(new[] { s });
    }

    private async void BtnToutLancer_Click(object sender, RoutedEventArgs e)
    {
        if (_executionEnCours) return;
        var liste = _vue.View.Cast<ScenarioBase>().ToList();
        var dangereux = liste.Where(s => s.Dangereux).ToList();
        if (chkDangereux.IsChecked != true)
        {
            foreach (var d in dangereux)
            {
                d.Statut = StatutScenario.Ignore;
                d.Detail = "Dangereux non inclus (case décochée)";
                d.Notifier();
            }
            liste = liste.Where(s => !s.Dangereux).ToList();
        }
        else if (dangereux.Count > 0 && !ConfirmerDangereux(dangereux))
        {
            return;
        }
        await ExecuterListeAsync(liste);
    }

    /// <summary>
    /// Mode automatique (CI Windows, porte pré-push) : lance tout sans
    /// confirmation, écrit le journal dans le fichier demandé, puis
    /// ferme l'application avec un code de sortie : 0 si aucun constat
    /// (Crash/Gel/Anomalie), 1 sinon. Les « Lent » sont journalisés
    /// mais ne font pas échouer la porte (avertissement performance).
    /// </summary>
    private async Task LancerModeAutoSiDemandeAsync()
    {
        if (!App.ModeAuto || _executionEnCours) return;

        var liste = RegistreScenarios.Tous.ToList();
        if (!App.InclureDangereux)
        {
            foreach (var d in liste.Where(s => s.Dangereux))
            {
                d.Statut = StatutScenario.Ignore;
                d.Detail = "Dangereux non inclus (mode auto sans --dangereux)";
                d.Notifier();
            }
            liste = liste.Where(s => !s.Dangereux).ToList();
        }

        Journaliser($"Mode automatique : {liste.Count} scénario(s), dangereux inclus : {App.InclureDangereux}.");
        bool echecHarnais = false;
        try
        {
            await ExecuterListeAsync(liste);
        }
        catch (Exception ex)
        {
            echecHarnais = true;
            Journaliser($"💥 Échec du harnais en mode automatique : {ex.GetType().FullName} — {ex.Message}");
            Journaliser(ex.StackTrace ?? "(pas de pile)");
        }

        int constats = liste.Count(s => s.Statut is StatutScenario.Crash
            or StatutScenario.Gel or StatutScenario.Anomalie);
        int lents = liste.Count(s => s.Statut == StatutScenario.Lent);
        Journaliser($"Mode automatique terminé : {constats} constat(s) (Crash/Gel/Anomalie), {lents} lent(s).");

        string chemin = App.CheminJournal
            ?? Path.Combine(AppContext.BaseDirectory, "stress-journal-auto.txt");
        Journaliser($"Journal automatique : écriture dans {chemin}");
        File.WriteAllText(chemin, _journalTexte.ToString(), Encoding.UTF8);

        Application.Current.Shutdown(echecHarnais || constats > 0 ? 1 : 0);
    }

    private void BtnArreter_Click(object sender, RoutedEventArgs e)
    {
        _cts?.Cancel();
        Journaliser("⏹ Arrêt demandé.");
    }

    private bool ConfirmerDangereux(IReadOnlyCollection<ScenarioBase> dangereux)
    {
        var reponse = MessageBox.Show(
            $"{dangereux.Count} scénario(s) dangereux vont être lancés. " +
            "Ils peuvent geler l'interface quelques secondes (regex catastrophiques calibrées, " +
            "tempêtes d'événements). Continuer ?",
            "Scénarios dangereux", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        return reponse == MessageBoxResult.Yes;
    }

    private async Task ExecuterListeAsync(IReadOnlyList<ScenarioBase> liste)
    {
        _executionEnCours = true;
        btnLancerUn.IsEnabled = false;
        btnToutLancer.IsEnabled = false;
        btnArreter.IsEnabled = true;
        _cts = new CancellationTokenSource();
        progression.Minimum = 0;
        progression.Maximum = Math.Max(1, liste.Count);
        progression.Value = 0;

        int faits = 0;
        try
        {
            foreach (var s in liste)
            {
                if (_cts.IsCancellationRequested)
                {
                    Journaliser("⏹ Exécution arrêtée par l'utilisateur.");
                    break;
                }
                listeScenarios.SelectedItem = s;
                listeScenarios.ScrollIntoView(s);
                await ExecuterUnAsync(s, _cts.Token);
                faits++;
                progression.Value = faits;
                txtStatut.Text = $"{faits}/{liste.Count} — {s.Id} : {s.StatutTexte}";
            }
        }
        finally
        {
            _executionEnCours = false;
            btnLancerUn.IsEnabled = true;
            btnToutLancer.IsEnabled = true;
            btnArreter.IsEnabled = false;
            _cts.Dispose();
            _cts = null;
        }

        var bilan = liste.GroupBy(s => s.Statut)
            .OrderBy(g => g.Key)
            .Select(g => $"{g.Key} : {g.Count()}");
        Journaliser($"=== Bilan ({liste.Count} scénario(s)) : {string.Join(" · ", bilan)} ===");
        txtStatut.Text = $"Terminé — {string.Join(" · ", bilan)}";
    }

    private async Task ExecuterUnAsync(ScenarioBase s, CancellationToken annulationGlobale)
    {
        _scenarioEnCours = s;
        s.Statut = StatutScenario.EnCours;
        s.Detail = "";
        s.Notifier();
        txtScenarioActuel.Text = $"{s.Id} — {s.Titre}  [{s.Controle}]";
        Journaliser($"=== {s.Id} {s.Titre} [{s.Controle}] ===");
        if (s.Description.Length > 0) Journaliser($"    {s.Description}");

        zoneTest.Children.Clear();
        await PomperAsync();

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(annulationGlobale);
        var ctx = new ContexteScenario(zoneTest, Journaliser, cts.Token);
        long memoireAvant = ctx.Memoire();
        var sw = Stopwatch.StartNew();
        string detail = "";

        Task tache = s.ExecuterAsync(ctx);
        Task delai = Task.Delay(s.Timeout);
        Task terminee = await Task.WhenAny(tache, delai);
        sw.Stop();
        s.DureeMs = sw.ElapsedMilliseconds;

        if (terminee == delai && !tache.IsCompleted)
        {
            // Timeout : on annule et on abandonne la tâche (le gel est le constat).
            cts.Cancel();
            s.Statut = StatutScenario.Gel;
            detail = $"Timeout {s.Timeout.TotalSeconds:0} s dépassé, tâche abandonnée";
            Journaliser($"✗ {s.Id} : GEL — {detail}");
            _ = tache.ContinueWith(t =>
            {
                if (t.IsFaulted) Journaliser($"    (tâche abandonnée terminée en erreur : {t.Exception?.GetBaseException().Message})");
            }, TaskScheduler.Default);
        }
        else
        {
            try
            {
                await tache;
                if (s.DureeMs > s.Timeout.TotalMilliseconds)
                {
                    s.Statut = StatutScenario.Gel;
                    detail = $"Terminé après {s.DureeMs} ms (timeout {s.Timeout.TotalMilliseconds:0} ms) — gel synchrone probable";
                }
                else if (s.DureeMs > s.SeuilLentMs)
                {
                    s.Statut = StatutScenario.Lent;
                    detail = $"{s.DureeMs} ms (seuil {s.SeuilLentMs} ms)";
                }
                else
                {
                    s.Statut = StatutScenario.OK;
                    detail = $"{s.DureeMs} ms";
                }
            }
            catch (AnomalieException ex)
            {
                s.Statut = StatutScenario.Anomalie;
                detail = ex.Message;
            }
            catch (OperationCanceledException) when (annulationGlobale.IsCancellationRequested)
            {
                s.Statut = StatutScenario.Ignore;
                detail = "Arrêté par l'utilisateur";
            }
            catch (Exception ex)
            {
                s.Statut = StatutScenario.Crash;
                detail = $"{ex.GetType().Name} : {ex.Message}";
                Journaliser($"💥 {s.Id} CRASH : {ex.GetType().FullName} — {ex.Message}");
                Journaliser(ex.StackTrace ?? "(pas de pile)");
            }
        }

        long memoireApres = ctx.Memoire();
        Journaliser($"    Mémoire GC : {memoireAvant / 1024} Kio → {memoireApres / 1024} Kio (Δ {(memoireApres - memoireAvant) / 1024} Kio)");
        s.Detail = detail;
        s.Notifier();
        Journaliser($"--- {s.Id} : {s.StatutTexte} ({s.DureeMs} ms) {detail} ---");

        ctx.Nettoyer();
        zoneTest.Children.Clear();
        _scenarioEnCours = null;
        await PomperAsync();
    }

    private void SurExceptionDispatcher(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Journaliser($"💥 Exception Dispatcher non gérée : {e.Exception.GetType().FullName} — {e.Exception.Message}");
        Journaliser(e.Exception.StackTrace ?? "(pas de pile)");
        if (_scenarioEnCours != null)
        {
            _scenarioEnCours.Statut = StatutScenario.Crash;
            _scenarioEnCours.Detail = $"Dispatcher : {e.Exception.GetType().Name} : {e.Exception.Message}";
            _scenarioEnCours.Notifier();
        }
        // Le harnais survit pour journaliser la suite ; le crash est le constat.
        e.Handled = true;
    }

    private async Task PomperAsync()
    {
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
        await Task.Yield();
    }

    // ----- Journal -----

    private void Journaliser(string message)
    {
        string ligne = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
        _journalTexte.AppendLine(ligne);
        journal.Text = _journalTexte.ToString();
        DefilerJournal();
    }

    private void DefilerJournal()
    {
        var scroll = TrouverScrollViewer(journal);
        scroll?.ScrollToEnd();
    }

    private static ScrollViewer? TrouverScrollViewer(DependencyObject racine)
    {
        if (racine is ScrollViewer sv) return sv;
        int n = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < n; i++)
        {
            var trouve = TrouverScrollViewer(VisualTreeHelper.GetChild(racine, i));
            if (trouve != null) return trouve;
        }
        return null;
    }

    private void BtnCopierJournal_Click(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(_journalTexte.ToString());
        txtStatut.Text = "Journal copié dans le presse-papiers.";
    }

    private void BtnEnregistrerJournal_Click(object sender, RoutedEventArgs e)
    {
        string chemin = Path.Combine(Path.GetTempPath(), $"stress-journal-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
        File.WriteAllText(chemin, _journalTexte.ToString());
        Journaliser($"Journal enregistré : {chemin}");
    }

    private void BtnEffacerJournal_Click(object sender, RoutedEventArgs e)
    {
        _journalTexte.Clear();
        journal.Text = "";
    }
}
