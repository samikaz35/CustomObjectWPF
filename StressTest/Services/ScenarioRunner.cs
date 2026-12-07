using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using StressTest.Models;

namespace StressTest.Services;

/// <summary>
/// Runner des scénarios de stress : exécution séquentielle, timeouts,
/// classification des verdicts (OK / Lent / Anomalie / Crash / Gel),
/// mesures de durée et de mémoire GC. Un scénario qui casse ne tue
/// pas le harnais : exceptions attrapées, timeouts classés Gel.
/// La zone de test visuelle est fournie par la vue (AttacherZone) ;
/// tout le reste passe par le JournalService et les événements
/// ci-dessous, consommés par le ViewModel.
/// </summary>
public sealed class ScenarioRunner
{
    private readonly JournalService _journal;
    private Grid? _zoneTest;
    private CancellationTokenSource? _cts;
    private ScenarioBase? _scenarioEnCours;

    public ScenarioRunner(JournalService journal)
    {
        _journal = journal;
    }

    /// <summary>Vrai pendant l'exécution d'une liste de scénarios.</summary>
    public bool ExecutionEnCours { get; private set; }

    /// <summary>Levé avant chaque scénario (sélection et défilement côté vue).</summary>
    public event Action<ScenarioBase>? ScenarioDemarre;

    /// <summary>Levé après chaque scénario : (faits, total, scénario terminé).</summary>
    public event Action<int, int, ScenarioBase>? Progression;

    /// <summary>
    /// Levé quand le scénario en cours signale une progression
    /// (ContexteScenario.Progression) : (scénario, message). Sert au
    /// titre de fenêtre vivant — un long scénario montre qu'il
    /// travaille au lieu d'avoir l'air gelé.
    /// </summary>
    public event Action<ScenarioBase, string>? ProgressionScenario;

    /// <summary>Levé à la fin d'une liste, avec le bilan (« OK : 90 · Crash : 2 »).</summary>
    public event Action<string>? ExecutionTerminee;

    /// <summary>
    /// Reçoit la zone visuelle où les scénarios posent leurs
    /// contrôles (la vue l'appelle une fois, après InitializeComponent).
    /// </summary>
    public void AttacherZone(Grid zone) => _zoneTest = zone;

    /// <summary>Demande l'arrêt de l'exécution en cours (bouton Arrêter).</summary>
    public void Arreter()
    {
        _cts?.Cancel();
        _journal.Journaliser("⏹ Arrêt demandé.");
    }

    public async Task ExecuterListeAsync(IReadOnlyList<ScenarioBase> liste)
    {
        ExecutionEnCours = true;
        _cts = new CancellationTokenSource();

        int faits = 0;
        try
        {
            foreach (var s in liste)
            {
                if (_cts.IsCancellationRequested)
                {
                    _journal.Journaliser("⏹ Exécution arrêtée par l'utilisateur.");
                    break;
                }
                ScenarioDemarre?.Invoke(s);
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
                        _journal.Journaliser($"💥 {s.Id} CRASH (hors scénario) : {ex.GetType().FullName} — {ex.Message}");
                        _journal.Journaliser(ex.StackTrace ?? "(pas de pile)");
                    }
                    s.Notifier();
                    _scenarioEnCours = null;
                    _journal.ScenarioEnCours = null;
                }
                faits++;
                Progression?.Invoke(faits, liste.Count, s);
            }
        }
        finally
        {
            ExecutionEnCours = false;
            _cts.Dispose();
            _cts = null;
        }

        var bilan = liste.GroupBy(s => s.Statut)
            .OrderBy(g => g.Key)
            .Select(g => $"{g.Key} : {g.Count()}");
        string bilanTexte = string.Join(" · ", bilan);
        _journal.Journaliser($"=== Bilan ({liste.Count} scénario(s)) : {bilanTexte} ===");
        ExecutionTerminee?.Invoke(bilanTexte);
    }

    private async Task ExecuterUnAsync(ScenarioBase s, CancellationToken annulationGlobale)
    {
        _scenarioEnCours = s;
        _journal.ScenarioEnCours = $"{s.Id} — {s.Titre}";
        s.Statut = StatutScenario.EnCours;
        s.Detail = "";
        s.Notifier();
        // Marqueur flushé avant l'exécution : si le processus meurt,
        // le fichier montre exactement quel scénario l'a tué.
        _journal.Journaliser($"▶ {s.Id} — {s.Titre} [{s.Controle}] : en cours…");
        if (s.Description.Length > 0) _journal.Journaliser($"    {s.Description}");

        var zone = _zoneTest!;
        zone.Children.Clear();
        // Fenêtre au premier plan avant chaque scénario
        // (renfort round 5, PERSO-01/08/09 + HORM-09) : un
        // scénario précédent qui laisse une Popup ouverte
        // (PERF-02) fait perdre l'activation à la fenêtre
        // principale quand la Zone est vidée ; ensuite
        // Keyboard.Focus échoue en silence (AcquireFocus
        // refusé) et les Popup StaysOpen=false se referment
        // aussitôt ouvertes — des échecs d'environnement,
        // pas de la librairie. Activate() ne vole rien si
        // la fenêtre est déjà active.
        if (Window.GetWindow(zone) is Window fenetre && !fenetre.IsActive)
            fenetre.Activate();
        await PomperAsync();

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(annulationGlobale);
        var ctx = new ContexteScenario(zone, _journal.Journaliser, cts.Token,
            message => ProgressionScenario?.Invoke(s, message));
        long memoireAvant = ctx.Memoire();
        var sw = Stopwatch.StartNew();
        string detail = "";

        Task tache = CapturerTache(() => s.ExecuterAsync(ctx));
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
            _journal.Journaliser($"✗ {s.Id} : GEL — {detail}");
            _ = tache.ContinueWith(t =>
            {
                if (t.IsFaulted) _journal.Journaliser($"    (tâche abandonnée terminée en erreur : {t.Exception?.GetBaseException().Message})");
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
                _journal.Journaliser($"💥 {s.Id} CRASH : {ex.GetType().FullName} — {ex.Message}");
                _journal.Journaliser(ex.StackTrace ?? "(pas de pile)");
            }
        }

        long memoireApres = ctx.Memoire();
        _journal.Journaliser($"    Mémoire GC : {memoireAvant / 1024} Kio → {memoireApres / 1024} Kio (Δ {(memoireApres - memoireAvant) / 1024} Kio)");
        s.Detail = detail;
        s.Notifier();
        _journal.Journaliser($"--- {s.Id} : {s.StatutTexte} ({s.DureeMs} ms) {detail} ---");

        ctx.Nettoyer();
        zone.Children.Clear();
        _scenarioEnCours = null;
        _journal.ScenarioEnCours = null;
        await PomperAsync();
    }

    /// <summary>
    /// Appelé par le filet Dispatcher de App : le scénario en cours est
    /// marqué Crash (le crash est le constat) ; l'exécution continue
    /// pour recueillir les autres problèmes du run.
    /// </summary>
    public void MarquerScenarioCourantCrash(Exception ex)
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
    public void ArreterApresTropDeCrashs()
    {
        _cts?.Cancel();
        _journal.Journaliser("⛔ Run arrêté : trop d'exceptions non gérées (voir ci-dessus). Le journal fichier contient tout.");
    }

    /// <summary>
    /// Capture l'exécution d'un scénario en Task, y compris
    /// quand ExecuterAsync lève SYNCHRONEMENT (méthode non
    /// async : ScenarioTypeCasse lève AnomalieException avant
    /// de rendre sa Task). Sans cette capture, le throw
    /// synchrone échappait à ExecuterUnAsync avant le
    /// try/catch de classification et le filet extérieur le
    /// classait « CRASH (hors scénario) » au lieu d'Anomalie
    /// (triage run 97c6278, REG-01/02). La Task fautée rend
    /// l'exception d'origine à l'await : la classification
    /// Anomalie/Crash ci-dessus décide, comme pour un throw
    /// asynchrone. Exercé par DEM-03.
    /// </summary>
    internal static Task CapturerTache(Func<Task> corps)
    {
        try
        {
            return corps() ?? Task.CompletedTask;
        }
        catch (Exception ex)
        {
            return Task.FromException(ex);
        }
    }

    private async Task PomperAsync()
    {
        var dispatcher = _zoneTest?.Dispatcher ?? Application.Current.Dispatcher;
        await dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
        await Task.Yield();
    }
}
