using System.Windows;
using System.Windows.Threading;
using CustomObjectWPF.Model;
using StressTest.Services;
using StressTest.Views;

namespace StressTest;

/// <summary>
/// Harnais de stress CustomObjectWPF : pousse les contrôles à bout
/// (valeurs extrêmes, sécurité, performance, personnalisation,
/// cycle de vie) et journalise ce qui casse. Aucun correctif ici :
/// les constats vont dans RAPPORT-STRESS.md.
///
/// Structure MVVM : Models (scénarios, registre), Services
/// (JournalService, ScenarioRunner, DialogueService), ViewModels
/// (MainViewModel), Views (MainWindow). App ne fait que parser les
/// arguments, créer le JournalService et brancher les filets
/// globaux.
///
/// Mode automatique (CI Windows, porte pré-push) : --auto lance tous
/// les scénarios sans confirmation, écrit le journal dans le fichier
/// demandé (--journal=chemin, défaut : journaux/journal-*.txt à côté
/// de l'exécutable) et se ferme avec un code de sortie 0 si aucun
/// constat (Crash/Gel/Anomalie), 1 sinon. --dangereux inclut les
/// scénarios dangereux sans confirmation. Sans --auto, le harnais se
/// comporte exactement comme avant (interactif).
///
/// Journalisation anti-crash : chaque ligne du journal est écrite et
/// flushée immédiatement dans un fichier (JournalService), et des
/// filets globaux attrapent les exceptions non gérées aux frontières
/// du harnais pour les journaliser et classer le scénario fautif
/// Crash — jamais avalées en silence. Un crash inattrapable (stack
/// overflow, AccessViolation) tue le processus, mais le fichier
/// contient déjà tout jusqu'au scénario fautif (marqueur « ▶ … :
/// en cours… » écrit avant chaque scénario).
/// </summary>
public partial class App : Application
{
    public static bool ModeAuto { get; private set; }
    public static bool InclureDangereux { get; private set; }
    public static string? CheminJournal { get; private set; }

    /// <summary>
    /// Journal durable du harnais, créé avant la fenêtre principale
    /// (les filets ci-dessous écrivent dedans dès le démarrage).
    /// </summary>
    public static JournalService Journal { get; } = new();

    private const int MaxExceptionsNonGerees = 5;
    private int _exceptionsNonGerees;
    private bool _arretDemande;
    private string? _signatureDerniereException;
    private int _repetitionsDerniereException;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        foreach (string arg in e.Args)
        {
            if (arg.Equals("--auto", StringComparison.OrdinalIgnoreCase))
                ModeAuto = true;
            else if (arg.Equals("--dangereux", StringComparison.OrdinalIgnoreCase))
                InclureDangereux = true;
            else if (arg.StartsWith("--journal=", StringComparison.OrdinalIgnoreCase))
                CheminJournal = arg["--journal=".Length..];
        }

        // Journal durable d'abord : les filets ci-dessous écrivent
        // dedans, et la fenêtre principale n'existe pas encore.
        Journal.Initialiser(CheminJournal);
        BrancherFilets();

        ThemeManager.ApplyTheme("Light");
    }

    private void BrancherFilets()
    {
        DispatcherUnhandledException += SurExceptionDispatcher;
        AppDomain.CurrentDomain.UnhandledException += SurExceptionAppDomain;
        TaskScheduler.UnobservedTaskException += SurExceptionTacheNonObservee;
    }

    private void SurExceptionDispatcher(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _exceptionsNonGerees++;
        string scenario = Journal.ScenarioEnCours ?? "(aucun scénario en cours)";
        var vm = (Current.MainWindow as MainWindow)?.ViewModel;

        // Tempête d'exceptions identiques (gel L5F-04 : la même
        // InvalidOperationException Dispatcher toutes les ~110 ms) :
        // journaliser la pile complète et re-notifier le scénario à
        // chaque occurrence fait travailler le harnais (écriture
        // fichier, miroir écran, Refresh de la liste) pendant que le
        // Dispatcher est suspendu, ce qui nourrit la boucle de
        // layout. La première occurrence est journalisée en entier ;
        // les répétitions sont comptées et résumées périodiquement
        // (fichier seul, sans toucher à l'écran).
        string signature = $"{e.Exception.GetType().FullName}|{e.Exception.Message}|{scenario}";
        if (signature == _signatureDerniereException)
        {
            _repetitionsDerniereException++;
            e.Handled = true;
            if (_repetitionsDerniereException % 50 == 0)
                Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] … {_repetitionsDerniereException} répétitions de la même exception Dispatcher pendant {scenario} (comptées, piles non réécrites).");
            DemanderArretSiTropDeCrashs(vm);
            return;
        }
        if (_repetitionsDerniereException > 0)
        {
            Journal.Journaliser($"… {_repetitionsDerniereException} répétition(s) de l'exception Dispatcher précédente (comptées, piles non réécrites).");
            _repetitionsDerniereException = 0;
        }
        _signatureDerniereException = signature;

        if (vm != null)
        {
            Journal.Journaliser($"💥 Exception non gérée (Dispatcher) pendant {scenario} : {e.Exception.GetType().FullName} — {e.Exception.Message}");
            Journal.Journaliser(e.Exception.StackTrace ?? "(pas de pile)");
            vm.MarquerScenarioCourantCrash(e.Exception);
        }
        else
        {
            Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] 💥 Exception non gérée (Dispatcher) pendant {scenario} : {e.Exception}");
        }

        // Le harnais survit pour recueillir les autres problèmes en un
        // seul run ; le crash est le constat, jamais avalé en silence.
        e.Handled = true;

        DemanderArretSiTropDeCrashs(vm);
    }

    private void DemanderArretSiTropDeCrashs(StressTest.ViewModels.MainViewModel? vm)
    {
        if (_exceptionsNonGerees > MaxExceptionsNonGerees && !_arretDemande)
        {
            _arretDemande = true;
            if (_repetitionsDerniereException > 0)
                Journal.Journaliser($"… {_repetitionsDerniereException} répétition(s) de la même exception Dispatcher (comptées, piles non réécrites).");
            Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] ⛔ Plus de {MaxExceptionsNonGerees} exceptions non gérées : arrêt propre du run (le journal fichier contient tout).");
            if (ModeAuto)
                Shutdown(1);
            else
                vm?.ArreterApresTropDeCrashs();
        }
    }

    private void SurExceptionAppDomain(object sender, UnhandledExceptionEventArgs e)
    {
        // Le processus est en train de mourir : on écrit au mieux, sans
        // toucher à l'interface. Tout ce qui précède est déjà sur disque.
        string scenario = Journal.ScenarioEnCours ?? "(aucun scénario en cours)";
        Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] 💥 Exception AppDomain non gérée pendant {scenario} (terminaison : {e.IsTerminating}) : {e.ExceptionObject}");
    }

    private void SurExceptionTacheNonObservee(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        string scenario = Journal.ScenarioEnCours ?? "(aucun scénario en cours)";
        Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] 💥 Exception de tâche non observée pendant {scenario} : {e.Exception.GetBaseException()}");
        e.SetObserved();
    }
}
