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

        // Les filets globaux (Dispatcher, AppDomain, tâches) sont branchés
        // dans App, avant la création de cette fenêtre ; ici on affiche
        // seulement où vit le fichier journal durable.
        txtCheminJournal.Text = JournalFichier.Chemin != null
            ? $"Fichier journal : {JournalFichier.Chemin}"
            : "Fichier journal : indisponible (écriture impossible) — journal à l'écran seulement.";
        txtCheminJournal.ToolTip = JournalFichier.Chemin;
        btnOuvrirDossierJournal.IsEnabled = JournalFichier.Chemin != null;

        Journaliser($"StressTest prêt : {RegistreScenarios.Tous.Count} scénario(s) au registre.");
        Journaliser(JournalFichier.Chemin != null
            ? $"Journal fichier : {JournalFichier.Chemin} — écrit ligne par ligne, il survit aux plantages."
            : "Journal fichier indisponible : seul le journal à l'écran est conservé.");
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

        if (JournalFichier.Chemin != null)
        {
            Journaliser($"Journal automatique : {JournalFichier.Chemin} — écrit ligne par ligne, déjà complet sur disque.");
        }
        else
        {
            // Repli : le fichier incrémental n'a pas pu être créé, on
            // tente l'ancienne écriture finale pour ne pas tout perdre.
            Journaliser("Journal automatique : fichier incrémental indisponible, écriture finale tentée.");
            string chemin = App.CheminJournal
                ?? Path.Combine(AppContext.BaseDirectory, "stress-journal-auto.txt");
            try { File.WriteAllText(chemin, _journalTexte.ToString(), Encoding.UTF8); }
            catch { /* rien de plus à faire : le journal écran part avec le processus */ }
        }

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
                try
                {
                    await ExecuterUnAsync(s, _cts.Token);
                }
                catch (Exception ex)
                {
                    // Filet du runner : un crash hors du corps du scénario
                    // (préparation, nettoyage…) classe le scénario Crash
                    // et le run continue — recueillir tous les problèmes.
                    // Un arrêt demandé par l'utilisateur reste un Ignoré.
                    if (_cts.IsCancellationRequested)
                    {
                        s.Statut = StatutScenario.Ignore;
                        s.Detail = "Arrêté par l'utilisateur";
                    }
                    else
                    {
                        s.Statut = StatutScenario.Crash;
                        s.Detail = $"Harnais : {ex.GetType().Name} : {ex.Message}";
                        Journaliser($"💥 {s.Id} CRASH (hors scénario) : {ex.GetType().FullName} — {ex.Message}");
                        Journaliser(ex.StackTrace ?? "(pas de pile)");
                    }
                    s.Notifier();
                    _scenarioEnCours = null;
                    JournalFichier.ScenarioEnCours = null;
                }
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
        JournalFichier.ScenarioEnCours = $"{s.Id} — {s.Titre}";
        s.Statut = StatutScenario.EnCours;
        s.Detail = "";
        s.Notifier();
        txtScenarioActuel.Text = $"{s.Id} — {s.Titre}  [{s.Controle}]";
        // Marqueur flushé avant l'exécution : si le processus meurt,
        // le fichier montre exactement quel scénario l'a tué.
        Journaliser($"▶ {s.Id} — {s.Titre} [{s.Controle}] : en cours…");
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
        JournalFichier.ScenarioEnCours = null;
        await PomperAsync();
    }

    /// <summary>
    /// Appelé par le filet Dispatcher de App : le scénario en cours est
    /// marqué Crash (le crash est le constat) ; l'exécution continue
    /// pour recueillir les autres problèmes du run.
    /// </summary>
    internal void MarquerScenarioCourantCrash(Exception ex)
    {
        if (_scenarioEnCours == null) return;
        _scenarioEnCours.Statut = StatutScenario.Crash;
        _scenarioEnCours.Detail = $"Non gérée : {ex.GetType().Name} : {ex.Message}";
        _scenarioEnCours.Notifier();
    }

    /// <summary>
    /// Garde anti-boucle du filet Dispatcher : trop d'exceptions non
    /// gérées, on arrête le run proprement (la fenêtre reste ouverte
    /// pour lire le journal).
    /// </summary>
    internal void ArreterApresTropDeCrashs()
    {
        _cts?.Cancel();
        Journaliser("⛔ Run arrêté : trop d'exceptions non gérées (voir ci-dessus). Le journal fichier contient tout.");
    }

    private async Task PomperAsync()
    {
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
        await Task.Yield();
    }

    // ----- Journal -----

    internal void Journaliser(string message)
    {
        string ligne = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
        // Disque d'abord (flush immédiat) : même si l'affichage ou le
        // processus meurt juste après, la ligne est déjà sauvée.
        JournalFichier.Ecrire(ligne);
        if (Dispatcher.CheckAccess())
        {
            AjouterAuJournalEcran(ligne);
        }
        else if (!Dispatcher.HasShutdownStarted)
        {
            Dispatcher.BeginInvoke(() => AjouterAuJournalEcran(ligne));
        }
    }

    private void AjouterAuJournalEcran(string ligne)
    {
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
        // Le journal vit déjà dans un fichier écrit en continu : ce
        // bouton en fait une copie horodatée (photo du moment, à
        // envoyer sans fermer le harnais).
        string copie = Path.Combine(Path.GetTempPath(), $"stress-journal-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
        try
        {
            if (JournalFichier.Chemin != null && File.Exists(JournalFichier.Chemin))
            {
                File.Copy(JournalFichier.Chemin, copie, overwrite: true);
            }
            else
            {
                File.WriteAllText(copie, _journalTexte.ToString(), Encoding.UTF8);
            }
            Journaliser($"Journal enregistré (copie) : {copie}");
        }
        catch (Exception ex)
        {
            Journaliser($"💥 Enregistrement du journal impossible : {ex.Message}");
        }
    }

    private void BtnOuvrirDossierJournal_Click(object sender, RoutedEventArgs e)
    {
        string? chemin = JournalFichier.Chemin;
        if (chemin == null) return;
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{chemin}\"")
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Journaliser($"💥 Ouverture du dossier du journal impossible : {ex.Message}");
        }
    }

    private void BtnEffacerJournal_Click(object sender, RoutedEventArgs e)
    {
        _journalTexte.Clear();
        journal.Text = "";
        Journaliser("Journal à l'écran effacé ; le fichier journal conserve l'historique complet.");
    }
}
