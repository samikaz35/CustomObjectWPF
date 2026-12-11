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
/// scénarios dangereux sans confirmation. --scenarios-fichier=chemin
/// (shard CI) restreint le run aux IDs du fichier (un par ligne,
/// # = commentaire) ; voir MainViewModel. Sans --auto, le harnais se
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
    public static string? CheminScenarios { get; private set; }
    public static string? CheminExclusions { get; private set; }

    /// <summary>
    /// Journal durable du harnais, créé avant la fenêtre principale
    /// (les filets ci-dessous écrivent dedans dès le démarrage).
    /// </summary>
    public static JournalService Journal { get; } = new();

    private const int MaxExceptionsNonGerees = 5;
    private int _exceptionsNonGerees;
    private readonly Dictionary<string, int> _exceptionsParScenario = new();
    private bool _arretDemande;
    private string? _signatureDerniereException;
    private int _repetitionsDerniereException;

    // Fenêtre principale chargée (Loaded reçu) : frontière entre
    // échec de démarrage et crash de run. Leçon du 2026-12-06 : une
    // exception pendant la première mesure de Window.Show était
    // avalée par le filet (Handled=true) et le processus restait
    // vivant sans fenêtre — invisible et indiagnosticable de
    // l'extérieur. Avant Loaded, une exception Dispatcher est un
    // échec de démarrage : journalisée, affichée, terminaison
    // propre. Après Loaded, le comportement de run (compter,
    // coalescer, arrêter après 5) est inchangé.
    private bool _fenetrePrincipaleChargee;
    private bool _echecDemarrageTraite;

    /// <summary>
    /// Décision pure : une exception Dispatcher doit-elle terminer le
    /// processus comme échec de démarrage ? Oui si la fenêtre
    /// principale n'a pas encore reçu Loaded et que l'échec n'a pas
    /// déjà été traité (garde anti-récursion : la boîte d'erreur ou
    /// l'écriture du fichier ne doit pas relancer le traitement).
    /// </summary>
    internal static bool DoitTerminerAuDemarrage(bool fenetreChargee, bool dejaTraite)
        => !fenetreChargee && !dejaTraite;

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
            else if (arg.StartsWith("--scenarios-fichier=", StringComparison.OrdinalIgnoreCase))
                CheminScenarios = arg["--scenarios-fichier=".Length..];
            else if (arg.StartsWith("--exclusions-fichier=", StringComparison.OrdinalIgnoreCase))
                CheminExclusions = arg["--exclusions-fichier=".Length..];
        }

        // Journal durable d'abord : les filets ci-dessous écrivent
        // dedans, et la fenêtre principale n'existe pas encore.
        Journal.Initialiser(CheminJournal);
        BrancherFilets();
        if (ModeAuto)
            DemarrerFilDeGardeBudget();

        ThemeManager.ApplyTheme("Light");
    }

    /// <summary>
    /// Fil de garde de budget du run automatique (push 160,
    /// journal 159 : shard-1 tué par le timeout job de 90 min,
    /// journal du shard perdu dans l'upload en OOM, point de
    /// blocage jamais nommé). Un fil d'arrière-plan — jamais le
    /// thread UI, qu'un blocage synchrone peut retenir —
    /// borne le run entier : 25 min en mode shardé (seuil
    /// suspect ; normale shard 5,5 à 8,1 min aux journaux
    /// 153-158), 80 min en mode complet automatique (normale
    /// 40-55 min). À budget dépassé, le fil écrit la ligne
    /// BUDGET HARNAIS DEPASSE dans le journal durable
    /// (Ecrire : verrouillé, flush immédiat, sûr depuis
    /// n'importe quel thread), flush, puis tue le processus :
    /// l'étape workflow reprend la main, imprime le journal
    /// partiel et l'upload survit ; le dernier scénario
    /// commencé (flèche sans verdict) et ScenarioEnCours
    /// nomment le point de blocage. Aucun plafond, seuil ou
    /// assertion de scénario n'est touché : les timeouts de
    /// scénario (Gel) restent les premiers à couper, ce
    /// budget n'est que le filet qui garantit la preuve.
    /// Mode interactif : aucun fil (les runs locaux de Samuel
    /// ne sont jamais tués par ce budget).
    /// </summary>
    private static void DemarrerFilDeGardeBudget()
    {
        int budgetMin = CheminScenarios != null ? 25 : 80;
        string mode = CheminScenarios != null ? "shardé" : "complet";
        Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] Budget harnais (push 160) : {budgetMin} min en mode {mode} ; à budget dépassé, le fil de garde journalise puis tue le processus pour conserver le journal partiel.");
        var fil = new System.Threading.Thread(() =>
        {
            System.Threading.Thread.Sleep(budgetMin * 60 * 1000);
            try
            {
                Journal.Ecrire($"=== BUDGET HARNAIS DEPASSE ({budgetMin} min, mode {mode}) : processus tue par le fil de garde ; scénario en cours : {Journal.ScenarioEnCours ?? "(aucun scénario en cours)"} ; le dernier scénario commence (fleche sans verdict) nomme le point de blocage ===");
                Journal.Flush();
            }
            catch { /* le journal ne doit pas empêcher la terminaison */ }
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        })
        { IsBackground = true, Name = "BudgetHarnais160" };
        fil.Start();
    }

    private void BrancherFilets()
    {
        // Frontière démarrage/run : le Loaded de la fenêtre
        // principale. Un handler de classe (la fenêtre StartupUri
        // n'existe pas encore dans OnStartup) ; Loaded ne part
        // qu'après la première mesure/arrange réussie — une
        // exception pendant Window.Show le précède toujours.
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((sender, _) =>
            {
                if (ReferenceEquals(sender, Current.MainWindow))
                    _fenetrePrincipaleChargee = true;
            }));

        DispatcherUnhandledException += SurExceptionDispatcher;
        AppDomain.CurrentDomain.UnhandledException += SurExceptionAppDomain;
        TaskScheduler.UnobservedTaskException += SurExceptionTacheNonObservee;
    }

    private void SurExceptionDispatcher(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Échec de démarrage : avant le Loaded de la fenêtre
        // principale, avaler l'exception laisserait un processus
        // vivant sans fenêtre (2026-12-06). On journalise, on
        // affiche, on termine proprement — jamais en silence.
        if (DoitTerminerAuDemarrage(_fenetrePrincipaleChargee, _echecDemarrageTraite))
        {
            _echecDemarrageTraite = true;
            e.Handled = true;
            GererEchecDemarrage(e.Exception);
            return;
        }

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
            vm?.NotifierExceptionDispatcherRepetee();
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
            Journal.Journaliser(JournalService.FormaterChaineException(e.Exception));
            vm.MarquerScenarioCourantCrash(e.Exception);
        }
        else
        {
            Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] 💥 Exception non gérée (Dispatcher) pendant {scenario} : {e.Exception.GetType().FullName} — {e.Exception.Message}");
            Journal.Ecrire(JournalService.FormaterChaineException(e.Exception));
        }

        // Le harnais survit pour recueillir les autres problèmes en un
        // seul run ; le crash est le constat, jamais avalé en silence.
        e.Handled = true;

        DemanderArretSiTropDeCrashs(vm);
    }

    /// <summary>
    /// Échec de démarrage : pile complète au journal, résumé visible
    /// (boîte de message en interactif, fichier ERREUR-DEMARRAGE.txt
    /// à côté de l'exécutable en mode auto ou si la boîte lève),
    /// puis terminaison propre code 1. Chaque étape est gardée :
    /// rien ici ne doit lever ni relancer le filet.
    /// </summary>
    private void GererEchecDemarrage(Exception exception)
    {
        string horodatage = DateTime.Now.ToString("HH:mm:ss.fff");
        Exception causeInterne = JournalService.ExceptionLaPlusInterne(exception);
        try
        {
            Journal.Ecrire($"[{horodatage}] ⛔ DÉMARRAGE ÉCHOUÉ : exception Dispatcher avant l'affichage de la fenêtre principale : {exception.GetType().FullName} — {exception.Message}");
            Journal.Ecrire($"[{horodatage}] ⛔ Cause interne : {causeInterne.GetType().FullName} — {causeInterne.Message}");
            Journal.Ecrire(JournalService.FormaterChaineException(exception));
            Journal.Ecrire($"[{horodatage}] ⛔ Terminaison propre (code 1) : le harnais ne reste pas vivant sans fenêtre.");
        }
        catch
        {
            // Journal inaccessible : le fichier d'erreur ci-dessous
            // porte le résumé.
        }

        string resume =
            $"StressTest n'a pas pu démarrer :\n\nCause interne : {causeInterne.GetType().FullName} — {causeInterne.Message}\n\n" +
            $"Exception externe : {exception.GetType().FullName} — {exception.Message}\n\n" +
            $"Journal : {Journal.Chemin ?? "(inconnu)"}\n" +
            "Le processus se termine proprement (code 1).";

        bool affiche = false;
        if (!ModeAuto)
        {
            try
            {
                MessageBox.Show(resume, "StressTest — échec de démarrage",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                affiche = true;
            }
            catch
            {
                affiche = false;
            }
        }

        if (!affiche)
        {
            try
            {
                string chemin = System.IO.Path.Combine(AppContext.BaseDirectory, "ERREUR-DEMARRAGE.txt");
                System.IO.File.WriteAllText(chemin,
                    resume + "\n\n" + JournalService.FormaterChaineException(exception));
            }
            catch
            {
                // Dernier recours impossible : la terminaison suit.
            }
        }

        Shutdown(1);
    }

    private void DemanderArretSiTropDeCrashs(StressTest.ViewModels.MainViewModel? vm)
    {
        // Phase 1 complétion (mission Samuel 2026-12-07
        // 10:32) : en mode auto, plus d'arrêt global
        // après 5 exceptions — le run 10 est mort à
        // FUZZ-01 (scénario ~50) par cette sortie, bilan
        // jamais atteint. Le compteur devient par
        // scénario (le verdict Crash du scénario porte
        // le constat, le filet hostile du runner exige
        // 0) et le run continue jusqu'au bilan ; la
        // sortie dure n'intervient qu'après le bilan
        // (MainViewModel). La coalescence des
        // répétitions borne déjà le coût des tempêtes.
        // En interactif, l'arrêt après 5 reste (protéger
        // la machine de Samuel d'une tempête).
        if (ModeAuto)
        {
            string scenario = Journal.ScenarioEnCours ?? "(aucun scénario en cours)";
            _exceptionsParScenario.TryGetValue(scenario, out int compte);
            compte++;
            _exceptionsParScenario[scenario] = compte;
            if (compte == MaxExceptionsNonGerees + 1)
                Journal.Journaliser($"⚠ {scenario} : {compte} exceptions Dispatcher (compteur par scénario, Phase 1 : le run continue jusqu'au bilan).");
            return;
        }
        if (_exceptionsNonGerees > MaxExceptionsNonGerees && !_arretDemande)
        {
            _arretDemande = true;
            if (_repetitionsDerniereException > 0)
                Journal.Journaliser($"… {_repetitionsDerniereException} répétition(s) de la même exception Dispatcher (comptées, piles non réécrites).");
            Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] ⛔ Plus de {MaxExceptionsNonGerees} exceptions non gérées : arrêt propre du run (le journal fichier contient tout).");
            if (ModeAuto)
            {
                // Sortie dure (run CI 3, 2026-12-07) :
                // Shutdown(1) ne terminait pas le processus.
                // Mécanisme prouvé : Shutdown arrête le
                // Dispatcher UI (la tâche du scénario reste
                // suspendue sur sa pompe, le nettoyage du
                // filet — arreterHostile — n'est jamais
                // atteint), mais le thread STA vivant créé
                // par le scénario (PinceauHostile.CreerVivant,
                // Dispatcher.Run, foreground par défaut)
                // retient le processus indéfiniment : le
                // runtime ne sort que lorsque tous les
                // threads foreground sont terminés. Le
                // journal ne montre aucune ligne après
                // l'arrêt (pas de boucle de layout : les
                // répétitions auraient été journalisées par
                // paquets de 50) — processus vivant mais
                // inerte, 60 min jusqu'à annulation manuelle.
                // Le journal est déjà flushé ligne par ligne
                // (AutoFlush) ; flush explicite puis sortie
                // dure code 2 (arrêt forcé >5 exceptions,
                // distinct du 1 des constats ordinaires) :
                // aucun repassage par Shutdown/layout/rendu,
                // aucun thread foreground ne peut retenir.
                Journal.Flush();
                Environment.Exit(2);
            }
            else
                vm?.ArreterApresTropDeCrashs();
        }
    }

    private void SurExceptionAppDomain(object sender, UnhandledExceptionEventArgs e)
    {
        // Le processus est en train de mourir : on écrit au mieux, sans
        // toucher à l'interface. Tout ce qui précède est déjà sur disque.
        string scenario = Journal.ScenarioEnCours ?? "(aucun scénario en cours)";
        string detailAppDomain = e.ExceptionObject is Exception exceptionAppDomain
            ? JournalService.FormaterChaineException(exceptionAppDomain)
            : e.ExceptionObject?.ToString() ?? "(objet d'exception inconnu)";
        Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] 💥 Exception AppDomain non gérée pendant {scenario} (terminaison : {e.IsTerminating}) : {detailAppDomain}");

        // Même leçon côté AppDomain : une mort avant la fenêtre
        // principale laisse un fichier visible à côté de l'exe.
        if (!_fenetrePrincipaleChargee)
        {
            try
            {
                string chemin = System.IO.Path.Combine(AppContext.BaseDirectory, "ERREUR-DEMARRAGE.txt");
                string causeAppDomain = e.ExceptionObject is Exception exAppDomain
                    ? $"{JournalService.ExceptionLaPlusInterne(exAppDomain).GetType().FullName} — {JournalService.ExceptionLaPlusInterne(exAppDomain).Message}"
                    : e.ExceptionObject?.ToString() ?? "(inconnue)";
                System.IO.File.WriteAllText(chemin,
                    $"StressTest n'a pas pu démarrer (exception AppDomain) :\n\nCause interne : {causeAppDomain}\n\n{detailAppDomain}\n\nJournal : {Journal.Chemin ?? "(inconnu)"}");
            }
            catch
            {
                // Le processus meurt : rien de plus à tenter.
            }
        }
    }

    private void SurExceptionTacheNonObservee(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        string scenario = Journal.ScenarioEnCours ?? "(aucun scénario en cours)";
        Journal.Ecrire($"[{DateTime.Now:HH:mm:ss.fff}] 💥 Exception de tâche non observée pendant {scenario} : {JournalService.FormaterChaineException(e.Exception)}");
        e.SetObserved();
    }
}
