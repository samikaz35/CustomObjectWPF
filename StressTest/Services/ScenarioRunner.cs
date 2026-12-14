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

    // Filet Dispatcher (T2, critère Samuel 2026-12-06
    // 22:57) : compteur d'exceptions Dispatcher du
    // scénario en cours, alimenté par le filet de App
    // (première occurrence et répétitions). Un scénario
    // hostile qui laisse fuiter une exception Dispatcher
    // échoue (Crash) même si son verdict propre passe —
    // avant, ExecuterUnAsync écrasait le Crash posé par
    // MarquerScenarioCourantCrash avec le verdict de la
    // tâche. Hors ensemble hostile : avertissement au
    // journal, verdict inchangé.
    private int _exceptionsScenario;
    private Exception? _premiereExceptionScenario;

    // Attribution parité native UIA-11 (décision Samuel
    // 2026-12-09 13:59, option A) : compteur séparé des
    // exceptions Dispatcher attribuées au peer natif
    // témoin par AttributionPariteNative — comptées et
    // journalisées, jamais au filet, jamais Crash.
    // _derniereAttributionPariteNative route les
    // répétitions coalescées : App ne coalesce que des
    // signatures identiques CONSÉCUTIVES (type|message|
    // scénario), et pose la signature juste avant
    // d'appeler MarquerScenarioCourantCrash — la
    // répétition qui suit appartient donc à la dernière
    // attribution posée ici, et à elle seule.
    private int _pariteNativeScenario;
    private bool _derniereAttributionPariteNative;

    private static readonly HashSet<string> ScenariosHostiles = new()
    {
        "DEM-03", "DRG-01", "FUZZ-01", "FUZZ-02", "FUZZ-03", "FUZZ-04", "FUZZ-05",
        "HORM-14", "HORM-16", "HORM-17", "L2A-01", "L2A-02", "MAX-08", "MAX-09",
        "MD-02", "MD-04", "MD-05", "MD-06", "SEC-14", "SEC-17", "SEC-18",
        "SEC-19", "SEC-22", "SEC-25", "SEC-26", "SEC-27", "SEC-35", "SEC-37",
        "SEC-38", "SEC-39", "SEC-40", "THM-02", "TPL-05", "TPL-08", "TPL-09",
        "UIA-10", "UIA-11", "UIA-13", "UIA-15", "UIA-20", "VAL-08", "VAL-13", "VAL-21",
        "VAL-25", "VAL-37", "VAL-55", "VAL-56", "VAL-57", "VAL-58", "VAL-60",
        "VAL-61", "VAL-62", "VAL-63", "VIE-15", "VIE-16",
        // v60 STY partie 1 (push 227) : entrées hostiles StyledText/
        // tableaux — filet Dispatcher 0 exigé (spec v60 §7).
        "STY-04", "STY-05", "STY-11", "STY-13", "STY-15",
        // v60 STY étape 7 (push 238) : fuzz des deux vues et
        // conversions croisées, matrice des tableaux mal formés
        // — filet Dispatcher 0 exigé, même contrat.
        "STY-18", "STY-19", "STY-20", "STY-23",
        // v61 propriétés (équipe SMALL) : dépôts hostiles,
        // handlers qui lèvent/reposent, pas extrêmes, contenus
        // vides hostiles — filet Dispatcher 0 exigé.
        "DRP-03", "DRP-04", "DRP-10", "DLY-07", "DLY-08",
        "STP-04", "EMP-02", "EMP-03", "EMP-04", "EMP-10",
        // v61 MSGTHEME : arguments/configure hostiles et
        // handler ThemeChanging qui lève — filet 0 exigé.
        "MSG-11", "THC-03",
        // v61 RTB : liens hostiles (schémas, handlers qui
        // lèvent, URI piégées) — filet Dispatcher 0 exigé.
        "LNK-03", "LNK-04", "LNK-06", "LNK-07", "LNK-09",
        "LNK-10", "LNK-15", "LNK-18",
        // v61 VALIDATION : messages/valeurs hostiles,
        // bascules en masse — filet Dispatcher 0 exigé.
        "VALSTATE-02", "VALSTATE-03", "VALSTATE-14"
    };

    public ScenarioRunner(JournalService journal)
    {
        _journal = journal;
    }

    /// <summary>Vrai pendant l'exécution d'une liste de scénarios.</summary>
    public bool ExecutionEnCours { get; private set; }

    /// <summary>
    /// Mode « À regarder » (run partiel essentiels, posé par le
    /// ViewModel avant le run) : force la phase HelpText tôt du
    /// discriminant VALSTATE-03 dès qu'il est dans la liste, et
    /// journalise que le tard/accumulation n'est pas reproduit.
    /// </summary>
    public bool ModeARegarder { get; set; }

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
        // PIEGE-AUDITEURS-UIA (lot 263, journal-seul) :
        // compteurs EventMap horodates aux points fixes du
        // run (debut, apres UIA/VALSTATE, fin) et a tout
        // changement attribue a un scenario ; hors duree
        // jugee, aucune assertion, ne leve jamais.
        StressTest.Models.Scenarios.PiegePortesUia
            .JournaliserAuditeursRun(_journal.Journaliser, "debut-run", true);
        // PIEGE-POSITION-UIA (lot 264, journal-seul) : la
        // phase HelpText de VALSTATE-03 rejouée tôt, avant
        // tout scénario, seulement quand VALSTATE-03 est
        // réellement tard dans la liste (position >= 50 :
        // run complet) — en shard ou en sélection courte,
        // la phase jugée est déjà tôt et le discriminant
        // n'apprend rien. Aucune assertion, aucun
        // dénominateur touché ; la phase ne lève jamais.
        int indexValState03 = -1;
        for (int i = 0; i < liste.Count; i++)
            if (liste[i].Id == "VALSTATE-03") { indexValState03 = i; break; }
        // Mode « À regarder » : la liste partielle est courte, le
        // discriminant de position ne se déclencherait jamais —
        // on force la phase tôt dès que VALSTATE-03 est présent
        // (journal-seul). Le tard/accumulation d'auditeurs du run
        // complet n'est PAS reproduit en partiel : un « essentiels
        // OK » ne ferme donc aucun item positionnel.
        if (ModeARegarder)
            _journal.Journaliser("À regarder (partiel) : le tard/accumulation d'auditeurs du run complet n'est pas reproduit ; un « essentiels OK » partiel ne ferme aucun item positionnel (VALSTATE-03 inclus).");
        if ((indexValState03 >= 50 || (ModeARegarder && indexValState03 >= 0)) && _zoneTest != null)
        {
            await StressTest.Models.Scenarios.PiegePortesUia
                .PhaseHelpTextTotAsync(_zoneTest, _journal.Journaliser, _cts.Token);
        }
        else
        {
            _journal.Journaliser($"PIEGE-POSITION-UIA VALSTATE03-TOT sauté : index VALSTATE-03={indexValState03} dans une liste de {liste.Count} (discriminant seulement si position >= 50, ou mode À regarder avec VALSTATE-03 présent, et zone attachée, journal-seul)");
        }
        try
        {
            foreach (var s in liste)
            {
                if (_cts.IsCancellationRequested)
                {
                    _journal.Journaliser("⏹ Exécution arrêtée par l'utilisateur.");
                    break;
                }
                try { ScenarioDemarre?.Invoke(s); } catch { }
                // PIEGE-SAUTS-UIA (lot 264, journal-seul) :
                // points avant- appariés des quatre
                // scénarios à saut d'auditeurs du journal
                // local 2026-12-13, pour un delta attribué
                // au seul scénario (lecture réflexion
                // seule, hors durée jugée, aucune
                // perturbation du scénario).
                if (s.Id is "HORM-01" or "HORM-09" or "HORM-19" or "MAX-03")
                    StressTest.Models.Scenarios.PiegePortesUia
                        .JournaliserAuditeursRun(_journal.Journaliser,
                            "avant-" + s.Id, true);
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
                StressTest.Models.Scenarios.PiegePortesUia
                    .JournaliserAuditeursRun(_journal.Journaliser,
                        "apres-" + s.Id,
                        s.Id.StartsWith("UIA", System.StringComparison.Ordinal)
                        || s.Id.StartsWith("VALSTATE", System.StringComparison.Ordinal)
                        || s.Id is "HORM-01" or "HORM-09" or "HORM-19" or "MAX-03");
                try { Progression?.Invoke(faits, liste.Count, s); } catch { }
            }
        }
        finally
        {
            ExecutionEnCours = false;
            _cts.Dispose();
            _cts = null;
        }

        StressTest.Models.Scenarios.PiegePortesUia
            .JournaliserAuditeursRun(_journal.Journaliser, "fin-run", true);

        // Bilan garanti (Phase 1, bloqueur B4) : écrit
        // même si un événement de vue a levé pendant la
        // boucle — l'écriture du bilan est gardée et
        // l'événement de fin ne peut pas la précéder.
        string bilanTexte;
        try
        {
            var bilan = liste.GroupBy(s => s.Statut)
                .OrderBy(g => g.Key)
                .Select(g => $"{g.Key} : {g.Count()}");
            bilanTexte = string.Join(" · ", bilan);
            _journal.Journaliser($"=== Bilan ({liste.Count} scénario(s)) : {bilanTexte} ===");
        }
        catch (Exception ex)
        {
            bilanTexte = $"bilan illisible ({ex.GetType().Name})";
            try { _journal.Journaliser($"=== Bilan ({liste.Count} scénario(s)) : {bilanTexte} ==="); } catch { }
        }
        try { ExecutionTerminee?.Invoke(bilanTexte); } catch { }
    }

    private async Task ExecuterUnAsync(ScenarioBase s, CancellationToken annulationGlobale)
    {
        // Journal 284 : sérialisation inter-processus des
        // scénarios presse-papiers / premier plan / dépôt
        // (ressource globale à la machine, 4 shards
        // parallèles) — voir RessourceGlobaleMachine.
        // Acquisition avant tout chrono : l'attente n'entre
        // pas dans la durée jugée. Libération sur le même
        // thread (interface) après le verdict complet.
        IDisposable? ressourceGlobale = RessourceGlobaleMachine.Concerne(s.Id)
            ? await RessourceGlobaleMachine.AcquerirAsync(s.Id, _journal.Journaliser)
            : null;
        try
        {
            await ExecuterUnInterneAsync(s, annulationGlobale);
        }
        finally
        {
            ressourceGlobale?.Dispose();
        }
    }

    private async Task ExecuterUnInterneAsync(ScenarioBase s, CancellationToken annulationGlobale)
    {
        _scenarioEnCours = s;
        _exceptionsScenario = 0;
        _premiereExceptionScenario = null;
        _pariteNativeScenario = 0;
        _derniereAttributionPariteNative = false;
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
        // Pré-pompe bornée (Phase 1, bloqueur B2) : la
        // pompe Background avant scénario pouvait
        // affamer sans borne ni journal.
        if (!await PomperBorneeAsync(10000))
            _journal.Journaliser($"    Pré-pompe {s.Id} : BORNÉE DÉPASSÉE (10 s) — scénario lancé sans attendre la famine");

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(annulationGlobale);
        var ctx = new ContexteScenario(zone, _journal.Journaliser, cts.Token,
            message => ProgressionScenario?.Invoke(s, message));
        long memoireAvant = ctx.Memoire();
        var sw = Stopwatch.StartNew();
        string detail = "";

        Task tache = CapturerTache(() => s.ExecuterAsync(ctx));

        // Gel fondé sur la progression (étalonnage +
        // étapes, demandes de Samuel 2026-12-06 ; modèle
        // plafonds absolus, audit corrigé 2026-12-07) : le
        // Timeout du scénario est absolu (valeur auditée
        // du code, sans × facteur), mais un gel ne se
        // conclut que si le scénario ne progresse plus
        // (heartbeat : étape, journal ou progression)
        // depuis la fenêtre sans progression (45 s ×
        // facteur borné [1,0 ; 1,5]) — un scénario qui
        // avance lentement sur machine lente n'est pas un
        // gel. Plafond dur : 4× le timeout absolu
        // (progression perpétuelle = boucle qui
        // journalise, gel quand même).
        double facteur = EtalonnageMachine.Facteur;
        long timeoutMs = (long)s.Timeout.TotalMilliseconds;
        long fenetreMs = EtalonnageMachine.FenetreSansProgressionMs(facteur);
        bool gel = false;
        while (!tache.IsCompleted)
        {
            Task tick = Task.Delay(1000);
            if (await Task.WhenAny(tache, tick) == tache) break;
            long ecoule = sw.ElapsedMilliseconds;
            long sansProgression = ctx.MsDepuisDerniereProgression;
            if (ecoule > timeoutMs && sansProgression > fenetreMs)
            {
                gel = true;
                break;
            }
            if (ecoule > timeoutMs * 4)
            {
                gel = true;
                break;
            }
        }
        sw.Stop();
        s.DureeMs = sw.ElapsedMilliseconds;
        ctx.CloreEtapes();

        if (gel && !tache.IsCompleted)
        {
            // Gel : on annule et on abandonne la tâche (le gel est le constat).
            // Famine harnais (runs CI 8/9) : contexte marqué
            // zombie (ses lignes suivantes portent 🧟) et
            // tâche suivie — le compte des abandonnées en
            // vie est journalisé à chaque verdict.
            ctx.MarquerAbandonne();
            _tachesAbandonnees.Add(tache);
            cts.Cancel();
            s.Statut = StatutScenario.Gel;
            detail = $"Gel à l'étape « {ctx.DerniereEtape} » : {ctx.MsDepuisDerniereProgression} ms sans progression (timeout absolu {timeoutMs} ms, fenêtre {fenetreMs} ms = 45 s × facteur borné [1,0 ; 1,5], facteur {facteur:0.00} diagnostic), tâche abandonnée";
            _journal.Journaliser($"✗ {s.Id} : GEL — {detail}");
            JournaliserEtapes(ctx);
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
                // Plafonds absolus (audit corrigé 2026-12-07) :
                // le verdict Lent compare la durée au plafond
                // audité du scénario, sans facteur — aucun
                // verdict ne flippe à durée égale d'un run à
                // l'autre. Les gardes de segment nomment le
                // segment coupable (PERF-09 régime B) et
                // attrapent un segment librairie au-delà de
                // son plafond sous un total sain (VAL-57).
                // La durée normalisée (÷ facteur) est
                // journalisée comme diagnostic du comparatif.
                // Lot 125 : la durée jugée exclut le temps
                // journal-seul mesuré (témoin/piège embarqué,
                // voir ContexteScenario.ExclureTempsJournalSeul)
                // — le plafond absolu compare le coût du
                // scénario, pas celui de son témoin. Le
                // plafond dur (timeout × 4) reste sur la
                // durée brute. Les deux durées sont
                // journalisées quand une exclusion existe.
                long dureeJugeeMs = Math.Max(0, s.DureeMs - ctx.TempsExcluMs);
                string mentionExclu = ctx.TempsExcluMs > 0
                    ? $" ; jugée {dureeJugeeMs} ms hors {ctx.TempsExcluMs} ms journal-seul exclu"
                    : "";
                long normaliseeMs = EtalonnageMachine.DureeNormaliseeMs(dureeJugeeMs, facteur);
                var mesuresSegments = ctx.Mesures
                    .Concat(ctx.Etapes.Select(e => (e.Nom, e.DureeMs))).ToList();
                var gardeDepassee = EtalonnageMachine.EvaluerGardesSegments(mesuresSegments, s.GardesSegments);
                // Garde G1 (décision Samuel 2026-12-09
                // 15:37 EST, dossier UIA-13 §4.3 option 1) :
                // opt-in par scénario
                // (SeuilNormaliseG1Ms, null par défaut =
                // plafond absolu seul, verdict inchangé
                // pour les autres scénarios). Sous G1,
                // Lent exige jugée > plafond ET normalisée
                // > seuil normalisé ; jugée > plafond avec
                // normalisée sous le seuil = épisode
                // machine, journalisé nommément avec
                // plafond, jugée, normalisée et facteur.
                // Les gardes de segment gardent leur effet
                // propre (Lent nommé par segment) dans
                // tous les cas.
                bool lentTotal = s.SeuilNormaliseG1Ms is { } seuilNormaliseG1
                    ? EtalonnageMachine.EstLentG1(dureeJugeeMs, s.SeuilLentMs, normaliseeMs, seuilNormaliseG1)
                    : EtalonnageMachine.EstLent(dureeJugeeMs, s.SeuilLentMs);
                bool episodeMachineG1 = s.SeuilNormaliseG1Ms is { } seuilEpisodeG1
                    && EtalonnageMachine.EstEpisodeMachineG1(dureeJugeeMs, s.SeuilLentMs, normaliseeMs, seuilEpisodeG1);
                string mentionG1 = s.SeuilNormaliseG1Ms is { } seuilMentionG1
                    ? $" ; garde G1 : jugée {dureeJugeeMs} ms vs plafond {s.SeuilLentMs} ms, normalisée {normaliseeMs} ms vs seuil normalisé {seuilMentionG1} ms, facteur {facteur:0.00}"
                        + (episodeMachineG1 ? " — épisode machine (plafond dépassé, normalisée sous le seuil : coût machine, pas une régression du scénario)" : "")
                    : "";
                if (s.DureeMs > timeoutMs * 4)
                {
                    s.Statut = StatutScenario.Gel;
                    detail = $"Terminé après {s.DureeMs} ms (plafond dur {timeoutMs * 4} ms = timeout absolu {timeoutMs} ms × 4) — gel synchrone probable, étape « {ctx.DerniereEtape} »";
                }
                else if (lentTotal || gardeDepassee != null)
                {
                    s.Statut = StatutScenario.Lent;
                    if (gardeDepassee is { } garde && lentTotal)
                        detail = $"{s.DureeMs} ms (plafond absolu {s.SeuilLentMs} ms{mentionExclu} ; segment coupable « {garde.Nom} » : {garde.DureeMs} ms > plafond de segment {garde.PlafondMs} ms ; normalisée {normaliseeMs} ms, facteur {facteur:0.00} diagnostic{mentionG1})";
                    else if (gardeDepassee is { } gardeSeule)
                        detail = $"Segment « {gardeSeule.Nom} » : {gardeSeule.DureeMs} ms > plafond de segment {gardeSeule.PlafondMs} ms (total {s.DureeMs} ms{mentionExclu} sous le plafond absolu {s.SeuilLentMs} ms ; normalisée {normaliseeMs} ms, facteur {facteur:0.00} diagnostic{mentionG1})";
                    else
                        detail = $"{s.DureeMs} ms (plafond absolu {s.SeuilLentMs} ms{mentionExclu} ; normalisée {normaliseeMs} ms, facteur {facteur:0.00} diagnostic{mentionG1})";
                    JournaliserEtapes(ctx);
                }
                else
                {
                    s.Statut = StatutScenario.OK;
                    detail = $"{s.DureeMs} ms (normalisée {normaliseeMs} ms, facteur {facteur:0.00}{mentionExclu}{mentionG1})";
                }
            }
            catch (AnomalieException ex)
            {
                s.Statut = StatutScenario.Anomalie;
                detail = ctx.DerniereEtape.Length > 0
                    ? $"{ex.Message} (étape : {ctx.DerniereEtape})"
                    : ex.Message;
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
                _journal.Journaliser($"💥 {s.Id} CRASH à l'étape « {ctx.DerniereEtape} » : {ex.GetType().FullName} — {ex.Message}");
                _journal.Journaliser(ex.StackTrace ?? "(pas de pile)");
                JournaliserEtapes(ctx);
            }
        }

        // Nettoyage pompé AVANT le verdict final : les
        // exceptions Dispatcher du détachement (FUZZ-03 :
        // évaluation de la référence différée au Clear)
        // appartiennent au scénario.
        ctx.Nettoyer();
        zone.Children.Clear();
        // Famine harnais (runs CI 8/9) : la pompe
        // nettoyage Background a bloqué le verdict
        // DEM-02 20 min pendant qu'une tâche abandonnée
        // vivait. Pompe bornée à 10 s : dépassement
        // journalisé avec le compte des abandonnées en
        // vie, verdict rendu sans attendre.
        var chronoNettoyage = System.Diagnostics.Stopwatch.StartNew();
        bool pompeTerminee = await PomperBorneeAsync(10000);
        chronoNettoyage.Stop();
        int abandonneesEnVie = _tachesAbandonnees.Count(x => !x.IsCompleted);
        if (!pompeTerminee || abandonneesEnVie > 0)
            _journal.Journaliser($"    Nettoyage {s.Id} : pompe {(pompeTerminee ? "terminée" : "BORNÉE DÉPASSÉE (10 s)")} en {chronoNettoyage.ElapsedMilliseconds} ms, tâches abandonnées en vie : {abandonneesEnVie}");

        if (_exceptionsScenario > 0)
        {
            string filet = $"{_exceptionsScenario} exception(s) Dispatcher pendant le scénario"
                + $" (première : {_premiereExceptionScenario?.GetType().Name} : {_premiereExceptionScenario?.Message})";
            if (ScenariosHostiles.Contains(s.Id))
            {
                detail = detail.Length > 0
                    ? $"{detail} | FILET HOSTILE : {filet} — 0 exigé"
                    : $"FILET HOSTILE : {filet} — 0 exigé";
                s.Statut = StatutScenario.Crash;
                _journal.Journaliser($"⛔ {s.Id} : filet hostile — {filet}");
            }
            else
            {
                _journal.Journaliser($"⚠ {s.Id} : {filet} (hors ensemble hostile : verdict inchangé)");
            }
        }

        // Comptes UIA-11 séparés (option A) : la parité
        // native du témoin et le filet librairie se
        // lisent côte à côte — le verdict ci-dessus ne
        // dépend que du filet, inchangé.
        if (s.Id == "UIA-11")
            _journal.Journaliser($"    UIA-11 : parité native : {_pariteNativeScenario} · filet librairie : {_exceptionsScenario}");

        long memoireApres = ctx.Memoire();
        _journal.Journaliser($"    Mémoire GC : {memoireAvant / 1024} Kio → {memoireApres / 1024} Kio (Δ {(memoireApres - memoireAvant) / 1024} Kio)");
        s.Detail = detail;
        s.Notifier();
        _journal.Journaliser($"--- {s.Id} : {s.StatutTexte} ({s.DureeMs} ms) {detail} ---");

        _scenarioEnCours = null;
        _journal.ScenarioEnCours = null;
    }

    /// <summary>
    /// Appelé par le filet Dispatcher de App : le scénario en cours est
    /// marqué Crash (le crash est le constat) ; l'exécution continue
    /// pour recueillir les autres problèmes du run. Exception
    /// UIA-11 seulement : une pile attribuée « parité native »
    /// (peer natif témoin, voir AttributionPariteNative) est
    /// comptée à part et journalisée nommément, sans Crash ni
    /// filet — la pile complète reste journalisée par App.
    /// </summary>
    public void MarquerScenarioCourantCrash(Exception ex)
    {
        if (_scenarioEnCours == null) return;
        if (_scenarioEnCours.Id == "UIA-11"
            && AttributionPariteNative.EstPariteNativeUIA11(AttributionPariteNative.FramesDe(ex)))
        {
            _pariteNativeScenario++;
            _derniereAttributionPariteNative = true;
            _journal.Journaliser($"    UIA-11 : parité native (peer natif témoin, 0 frame librairie) — {ex.GetType().FullName} : {ex.Message}");
            return;
        }
        _derniereAttributionPariteNative = false;
        _exceptionsScenario++;
        _premiereExceptionScenario ??= ex;
        _scenarioEnCours.Statut = StatutScenario.Crash;
        _scenarioEnCours.Detail = $"Non gérée : {ex.GetType().Name} : {ex.Message}";
        _scenarioEnCours.Notifier();
    }

    /// <summary>
    /// Répétition d'une exception Dispatcher déjà signalée
    /// (tempête coalescée par App) : compte seul, sans
    /// toucher à l'écran (leçon L5F-04).
    /// </summary>
    public void NotifierExceptionDispatcherRepetee()
    {
        if (_scenarioEnCours == null) return;
        // Même signature que la dernière exception
        // attribuée (coalescence consécutive de App) :
        // la répétition va au compteur de cette
        // attribution, parité native ou filet.
        if (_derniereAttributionPariteNative) _pariteNativeScenario++;
        else _exceptionsScenario++;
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

    // Décomposition par étape (Lent/Gel/Crash) : phases
    // triées décroissantes, coût dominant nommé avec sa
    // mesure — on voit quelle phase mange le temps sans
    // reproduire.
    private void JournaliserEtapes(ContexteScenario ctx)
    {
        if (ctx.Etapes.Count == 0) return;
        // Lot 272 (journal-seul) : attribution sur la
        // durée jugée de chaque étape (brute moins
        // l'exclu journal-seul accumulé pendant
        // l'étape) — le « coût dominant » SEC-39
        // incluait les 35318 ms du discriminant exclu.
        // Les gardes de segment restent sur la brute
        // (verdict inchangé), seule l'étiquette change.
        static long Jugee((string Nom, long DebutMs, long DureeMs, long ExcluMs) e)
            => System.Math.Max(0, e.DureeMs - e.ExcluMs);
        _journal.Journaliser("    Étapes (décroissant, durées jugées hors journal-seul exclu) :");
        foreach (var etape in ctx.Etapes.OrderByDescending(Jugee))
            _journal.Journaliser(etape.ExcluMs > 0
                ? $"      {Jugee(etape)} ms — {etape.Nom} (brute {etape.DureeMs} ms, hors {etape.ExcluMs} ms journal-seul exclu)"
                : $"      {Jugee(etape)} ms — {etape.Nom}");
        var dominante = ctx.Etapes.MaxBy(Jugee);
        _journal.Journaliser($"    Coût dominant : « {dominante.Nom} » ({Jugee(dominante)} ms jugées).");
    }

    private readonly List<Task> _tachesAbandonnees = new();

    private async Task PomperAsync()
    {
        var dispatcher = _zoneTest?.Dispatcher ?? Application.Current.Dispatcher;
        await dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
        await Task.Yield();
    }

    // Pompe Background bornée (famine harnais, runs
    // CI 8/9) : rend false si la pompe n'a pas terminé
    // dans le délai — l'appelant journalise et rend
    // son verdict sans attendre la famine.
    private async Task<bool> PomperBorneeAsync(int delaiMs)
    {
        var dispatcher = _zoneTest?.Dispatcher ?? Application.Current.Dispatcher;
        Task pompe = dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background).Task;
        if (await Task.WhenAny(pompe, Task.Delay(delaiMs)) != pompe)
            return false;
        await Task.Yield();
        return true;
    }
}
