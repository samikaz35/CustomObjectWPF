using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace StressTest.Models;

/// <summary>Statut d'exécution d'un scénario de stress.</summary>
public enum StatutScenario
{
    NonExecute,
    EnCours,
    OK,
    /// <summary>Exception non prévue levée pendant le scénario.</summary>
    Crash,
    /// <summary>Le scénario n'a pas terminé dans son Timeout (gel probable).</summary>
    Gel,
    /// <summary>Terminé, mais plus lent que SeuilLentMs.</summary>
    Lent,
    /// <summary>Une vérification du scénario a échoué (résultat faux).</summary>
    Anomalie,
    Ignore
}

/// <summary>Levée par ContexteScenario.Verifier quand une attente échoue.</summary>
public sealed class AnomalieException(string message) : Exception(message);

/// <summary>
/// Contexte passé à chaque scénario : zone de test, journal,
/// vérifications, mesures, pompage du Dispatcher, fichiers temporaires.
/// </summary>
public sealed class ContexteScenario
{
    private readonly Action<string> _journal;
    private readonly Action<string>? _progression;
    private readonly List<string> _fichiersTemp = new();

    internal ContexteScenario(Grid zone, Action<string> journal, CancellationToken annulation,
        Action<string>? progression = null)
    {
        Zone = zone;
        _journal = journal;
        Annulation = annulation;
        _progression = progression;
    }

    /// <summary>Zone visuelle du scénario : y ajouter les contrôles à tester.</summary>
    public Grid Zone { get; }

    /// <summary>Annulation (bouton Arrêter ou timeout du runner).</summary>
    public CancellationToken Annulation { get; }

    /// <summary>Écrit une ligne dans le journal horodaté du harnais.</summary>
    public void Journal(string message)
    {
        System.Threading.Interlocked.Exchange(
            ref _dernierProgressionMs, _chrono.ElapsedMilliseconds);
        _journal(Abandonne ? $"🧟 {message}" : message);
    }

    // Famine harnais (runs CI 8/9) : le runner marque le
    // contexte abandonné au GEL — les lignes que la
    // tâche abandonnée écrit ensuite dans le scénario
    // suivant portent l'étiquette zombie, pour ne plus
    // les confondre avec le scénario en cours.
    internal bool Abandonne { get; private set; }
    internal void MarquerAbandonne() => Abandonne = true;

    // Étapes nommées (demande de Samuel, 2026-12-06) :
    // chaque phase significative d'un scénario appelle
    // Etape("nom") — le journal écrit l'étape et le temps
    // écoulé depuis la précédente, le runner nomme la
    // dernière étape atteinte dans les verdicts Crash/Gel
    // et décompose les Lent par étape (coût dominant
    // mesuré). Mécanisme léger : un horodatage et une
    // ligne de journal, aucun coût de mesure significatif.
    // Etape, Journal et Progression alimentent le
    // heartbeat : un gel se conclut sur l'absence de
    // progression, pas sur le seul temps mural.
    private readonly Stopwatch _chrono = Stopwatch.StartNew();
    private long _dernierProgressionMs;
    private long _derniereEtapeMs;
    // Lot 272 (journal-seul) : temps journal-seul exclu
    // cumulé au début de l'étape en cours, pour que
    // l'attribution par étape (▸, Étapes, Coût
    // dominant) nomme la durée JUGÉE de l'étape, hors
    // piège exclu — SEC-39 « coût dominant » incluait
    // les 35318 ms du discriminant, STY-15 « ▸
    // dégradation D2 (+49382 ms) » portait le piège v3.
    // DureeMs brute inchangée (gardes de segment du
    // runner sur la brute, verdict inchangé) ;
    // ExcluMs est l'exclu accumulé pendant l'étape.
    private long _excluDebutEtapeMs;
    private readonly List<(string Nom, long DebutMs, long DureeMs, long ExcluMs)> _etapes = new();

    /// <summary>Nom de la dernière étape atteinte ("" si aucune).</summary>
    public string DerniereEtape { get; private set; } = "";

    /// <summary>Étapes terminées : (nom, début, durée brute, exclu journal-seul pendant l'étape) — la dernière est en cours.</summary>
    public IReadOnlyList<(string Nom, long DebutMs, long DureeMs, long ExcluMs)> Etapes => _etapes;

    /// <summary>Millisecondes depuis la dernière progression (étape, journal ou progression).</summary>
    public long MsDepuisDerniereProgression =>
        _chrono.ElapsedMilliseconds
        - System.Threading.Interlocked.Read(ref _dernierProgressionMs);

    /// <summary>
    /// Heartbeat depuis un thread d'arrière-plan (push 259,
    /// GEL local STY-15 2026-12-12) : un segment synchrone
    /// long sur le thread UI (piège v3 : pompe native de
    /// 156 s sans progression journalisée) ne peut ni
    /// journaliser ni appeler Progression — le runner
    /// concluait GEL à la fenêtre de 45 s alors que le
    /// travail avançait. Un Timer d'arrière-plan appelle
    /// cette méthode : écriture atomique seule, aucun
    /// accès UI, aucun journal. Elle ne masque pas un vrai
    /// gel : elle n'est branchée que pendant un segment
    /// borné connu (piège journal-seul), jamais pendant
    /// le travail jugé.
    /// </summary>
    public void SignalerProgressionThread() =>
        System.Threading.Interlocked.Exchange(
            ref _dernierProgressionMs, _chrono.ElapsedMilliseconds);

    /// <summary>
    /// Marque le début d'une phase nommée : journalise
    /// « ▸ nom (+X ms) » où X est le temps de l'étape
    /// précédente, et alimente le heartbeat.
    /// </summary>
    public void Etape(string nom)
    {
        long maintenant = _chrono.ElapsedMilliseconds;
        long excluEtape = _tempsExcluMs - _excluDebutEtapeMs;
        if (DerniereEtape.Length > 0)
            _etapes.Add((DerniereEtape, _derniereEtapeMs, maintenant - _derniereEtapeMs, excluEtape));
        long jugeeEtape = System.Math.Max(0, maintenant - _derniereEtapeMs - excluEtape);
        string mentionExcluEtape = excluEtape > 0 && DerniereEtape.Length > 0
            ? $" (étape « {DerniereEtape} » jugée, hors {excluEtape} ms journal-seul exclu)"
            : "";
        _journal(Abandonne ? $"🧟 ▸ {nom} (+{jugeeEtape} ms{mentionExcluEtape})" : $"▸ {nom} (+{jugeeEtape} ms{mentionExcluEtape})");
        DerniereEtape = nom;
        _derniereEtapeMs = maintenant;
        _excluDebutEtapeMs = _tempsExcluMs;
        System.Threading.Interlocked.Exchange(
            ref _dernierProgressionMs, maintenant);
    }

    /// <summary>
    /// Pompe surveillée : si la pompe ne revient pas en
    /// seuilMs, journalise l'étape toujours en cours et
    /// continue d'attendre (le gel se nomme au lieu de
    /// rester muet jusqu'au timeout du runner).
    /// </summary>
    public async Task PomperSurveilleAsync(string etape, int seuilMs = 15000)
    {
        Task pompe = PomperAsync();
        while (await Task.WhenAny(pompe, Task.Delay(seuilMs, Annulation)) != pompe)
        {
            if (Annulation.IsCancellationRequested) return;
            // Journal direct, sans heartbeat : la répétition
            // du watchdog ne doit pas masquer l'absence de
            // progression du scénario (le GEL du runner se
            // conclut sur le heartbeat).
            _journal($"⏳ {etape} : pompe toujours en cours après {seuilMs} ms (étape courante : {DerniereEtape})");
        }
        await pompe;
    }

    // ===== Compteurs famille 50000 (2026-12-09, journal-seul) =====
    // Plan discriminant : porte auditeurs UIA (parité/artefact
    // local) vs coût propre librairie par item peer. Aucune
    // assertion, aucun seuil : lignes « F50000 » seulement. Le
    // combo jugé n'est jamais sondé par peer avant ses pompes
    // jugées (un GetChildren précoce matérialiserait les
    // enfants et masquerait la descente UpdateSubtree) : les
    // sondes par index tournent sur un témoin librairie séparé
    // et un témoin natif apparié, après les vérifications du
    // scénario. Seuils pré-enregistrés : voir
    // 03-FAMILLE-50000-PLAN.md.

    /// <summary>
    /// Pompe Background avec compteurs journal-seul : opérations
    /// Dispatcher par priorité (Hooks, incréments O(1) sans
    /// journal ni layout dans le handler), opération la plus
    /// longue, LayoutUpdated fenêtre, deltas GC/mémoire.
    /// Sémantique de pompe inchangée (PomperSurveilleAsync ou
    /// PomperAsync selon <paramref name="surveille"/>).
    /// </summary>
    public async Task PomperAvecCompteursF50000Async(string etape, bool surveille = true)
    {
        DispatcherHooks hooks = Zone.Dispatcher.Hooks;
        long[] opsParPriorite = new long[12];
        long opsTotal = 0;
        long opPlusLongue = 0;
        string prioriteOpLongue = "aucune";
        var debuts = new Dictionary<DispatcherOperation, long>();
        var chrono = Stopwatch.StartNew();
        DispatcherHookEventHandler surDebut = (_, e) =>
        {
            opsTotal++;
            int p = (int)e.Operation.Priority;
            if (p >= 0 && p < opsParPriorite.Length) opsParPriorite[p]++;
            debuts[e.Operation] = chrono.ElapsedMilliseconds;
        };
        DispatcherHookEventHandler surFin = (_, e) =>
        {
            if (debuts.TryGetValue(e.Operation, out long d))
            {
                debuts.Remove(e.Operation);
                long duree = chrono.ElapsedMilliseconds - d;
                if (duree > opPlusLongue) { opPlusLongue = duree; prioriteOpLongue = e.Operation.Priority.ToString(); }
            }
        };
        int gc0 = GC.CollectionCount(0), gc1 = GC.CollectionCount(1), gc2 = GC.CollectionCount(2);
        long memAvant = GC.GetTotalMemory(false);
        long layouts = 0;
        EventHandler surLayout = (_, _) => layouts++;
        Window? fenetre = Window.GetWindow(Zone);
        if (fenetre != null) fenetre.LayoutUpdated += surLayout;
        hooks.OperationStarted += surDebut;
        hooks.OperationCompleted += surFin;
        try
        {
            if (surveille) await PomperSurveilleAsync(etape);
            else await PomperAsync();
        }
        finally
        {
            hooks.OperationStarted -= surDebut;
            hooks.OperationCompleted -= surFin;
            if (fenetre != null) fenetre.LayoutUpdated -= surLayout;
        }
        Journal($"F50000 pompe « {etape} » : {chrono.ElapsedMilliseconds} ms, opérations Dispatcher={opsTotal} (Background={opsParPriorite[(int)DispatcherPriority.Background]}, Render={opsParPriorite[(int)DispatcherPriority.Render]}, Normal={opsParPriorite[(int)DispatcherPriority.Normal]}, DataBind={opsParPriorite[(int)DispatcherPriority.DataBind]}, Input={opsParPriorite[(int)DispatcherPriority.Input]}), op. la plus longue={opPlusLongue} ms ({prioriteOpLongue}), LayoutUpdated fenêtre={layouts}, GC Δ gen0={GC.CollectionCount(0) - gc0} gen1={GC.CollectionCount(1) - gc1} gen2={GC.CollectionCount(2) - gc2}, mémoire Δ={(GC.GetTotalMemory(false) - memAvant) / 1024} Kio");
    }

    /// <summary>
    /// Conteneurs réalisés du combo jugé, échantillonnés par
    /// ContainerFromIndex (ne génère rien) : journal-seul, à
    /// appeler après la pompe jugée.
    /// </summary>
    public void CompterConteneursF50000(CustomObjectWPF.Model.ComboBoxCustom combo, string etiquette)
    {
        ListBox? liste = combo.Template?.FindName("PART_ListBox", combo) as ListBox;
        if (liste == null)
        {
            Journal($"F50000 conteneurs jugé ({etiquette}) : liste interne absente");
            return;
        }
        int n = liste.Items.Count;
        int pas = Math.Max(1, n / 50);
        int realises = 0, sondes = 0;
        for (int i = 0; i < n; i += pas)
        {
            sondes++;
            if (liste.ItemContainerGenerator.ContainerFromIndex(i) != null) realises++;
        }
        Journal($"F50000 conteneurs jugé ({etiquette}) : {realises}/{sondes} sondes réalisées (pas {pas}, n={n}), générateur={liste.ItemContainerGenerator.Status}");
    }

    private static long MesurerMicrosecondes(Func<object?> action, int repetitions)
    {
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < repetitions; i++) action();
        sw.Stop();
        return sw.ElapsedTicks * 1000000 / Stopwatch.Frequency / repetitions;
    }

    /// <summary>
    /// Témoins appariés famille 50000 (journal-seul) : ComboBox
    /// natif même source (pose + pompe Background bornée 15 s +
    /// GetChildren), puis ComboBoxCustom témoin séparé (pose,
    /// template, pompe Render seulement — aucune pompe
    /// Background après création du peer, donc aucune descente
    /// UpdateSubtree sur le témoin) : GetChildren chronométré,
    /// cores par index échantillonné (GetName/IsOffscreen/
    /// IsEnabled, moyenne ×5, gradient d'index = signature
    /// O(n) par item), réalisation de conteneur avant/après
    /// IsEnabled, extrapolation du coût d'une descente.
    /// </summary>
    public async Task CompteursFamille50000Async(IReadOnlyList<string> source, string etiquette)
    {
        // Filet instrument (journal 132) : les compteurs
        // sont journal-seul et ne doivent jamais pouvoir
        // transformer un verdict de scénario en Crash.
        // Au 132, GetChildren() du peer natif a retourné
        // null (ComboBox natif fermé, aucun enfant
        // exposé) et .Count a levé une NRE aux 4
        // scénarios du piège. Toute exception de
        // l'instrument est journalisée ici, le temps
        // reste exclu, le verdict du scénario est
        // inchangé. L'annulation du runner, elle,
        // remonte toujours.
        var chronoTotal = Stopwatch.StartNew();
        try
        {
            await CompteursFamille50000InterneAsync(source, etiquette, chronoTotal);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            Journal($"F50000 compteurs ({etiquette}) interrompus par l'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
            ExclureTempsJournalSeul(chronoTotal.ElapsedMilliseconds, $"compteurs famille 50000 ({etiquette}, interrompus)");
        }
    }

    private async Task CompteursFamille50000InterneAsync(IReadOnlyList<string> source, string etiquette, Stopwatch chronoTotal)
    {
        int n = source.Count;
        bool auditeurStructure = AutomationPeer.ListenerExists(AutomationEvents.StructureChanged);
        bool auditeurPropriete = AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged);
        Journal($"F50000 compteurs ({etiquette}) : n={n}, auditeurStructure={auditeurStructure}, auditeurPropriete={auditeurPropriete}");
        Journal("F50000 seuils pré-enregistrés : S1 gradient IsOffscreen >= 5 = balayage O(n)/item (M1c), < 2 réfuté ; S2 conteneur avant=False après=True = réalisation par IsEnabled (M1a) ; S3 descente simulée >= 50 % de la pompe jugée = coût cores, < 10 % + témoin natif rapide = tempête interop (M1b) ; S4 témoin natif < 5 % de la pompe librairie = coût propre librairie (M2 réfuté) ; S5 op. la plus longue >= 80 % = descente longue, ops Background > 1000 + op. longue < 5 % = chaîne repostée (M6) ; S6 Δ gen2 >= 10 + mémoire > 100 Mio = GC contributif (M5) ; S7 LayoutUpdated >= 50 = famine layout rouverte (M4) ; S9 conteneurs jugé ~0 = génération panneau réfutée (M3).");

        var natif = new ComboBox { Width = 280 };
        Zone.Children.Add(natif);
        try
        {
            long poseNatif = Chronometrer("F50000 témoin natif pose", () => natif.ItemsSource = source);
            Task pompeNatif = Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background).Task;
            Task finiNatif = await Task.WhenAny(pompeNatif, Task.Delay(15000));
            Journal($"F50000 témoin natif : pose={poseNatif} ms, pompe Background={(finiNatif == pompeNatif ? "terminée" : ">15000 ms (plafond compteur)")}");
            AutomationPeer? peerNatif = UIElementAutomationPeer.CreatePeerForElement(natif);
            if (peerNatif != null)
            {
                var swNatif = Stopwatch.StartNew();
                var enfantsNatif = peerNatif.GetChildren();
                swNatif.Stop();
                // GetChildren() retourne null quand le peer
                // n'expose aucun enfant (ComboBox natif
                // fermé) : null = 0 enfant exposé, c'est le
                // discriminant S4 attendu, pas une erreur
                // (NRE du journal 132 sur .Count).
                Journal($"F50000 témoin natif : GetChildren={(enfantsNatif == null ? "null (0 enfant exposé)" : enfantsNatif.Count + " enfants")} en {swNatif.ElapsedMilliseconds} ms");
            }
            else Journal("F50000 témoin natif : peer absent, GetChildren non mesurable");
        }
        finally { Zone.Children.Remove(natif); }

        var temoin = new CustomObjectWPF.Model.ComboBoxCustom { Width = 280 };
        Zone.Children.Add(temoin);
        try
        {
            long pose = Chronometrer("F50000 témoin librairie pose", () => temoin.ItemsSource = source);
            temoin.ApplyTemplate();
            await Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
            ListBox? liste = temoin.Template?.FindName("PART_ListBox", temoin) as ListBox;
            Journal($"F50000 témoin librairie : pose={pose} ms, liste interne={(liste == null ? -1 : liste.Items.Count)} items");
            AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(temoin);
            if (peer == null || liste == null)
            {
                Journal("F50000 témoin librairie : peer ou liste absent, sondes par index impossibles (validité de sonde à re-prouver)");
                ExclureTempsJournalSeul(chronoTotal.ElapsedMilliseconds, $"compteurs famille 50000 ({etiquette}, sonde interrompue)");
                return;
            }
            var sw = Stopwatch.StartNew();
            var enfants = peer.GetChildren();
            sw.Stop();
            if (enfants == null)
            {
                Journal("F50000 témoin librairie : GetChildren=null (0 enfant exposé), sondes par index impossibles (validité de sonde à re-prouver)");
                ExclureTempsJournalSeul(chronoTotal.ElapsedMilliseconds, $"compteurs famille 50000 ({etiquette}, sonde interrompue)");
                return;
            }
            var peersItems = enfants.OfType<CustomObjectWPF.Model.ComboBoxItemCustomAutomationPeer>().ToList();
            Journal($"F50000 témoin librairie : GetChildren={enfants.Count} enfants (peers items={peersItems.Count}) en {sw.ElapsedMilliseconds} ms");
            int[] indices = { 0, n / 4, n / 2, 3 * n / 4, n - 1 };
            double sommeCoresMs = 0;
            int sondesCores = 0;
            long offscreenPremier = -1, offscreenDernier = -1;
            foreach (int idx in indices)
            {
                if (idx < 0 || idx >= peersItems.Count) continue;
                CustomObjectWPF.Model.ComboBoxItemCustomAutomationPeer p = peersItems[idx];
                bool conteneurAvant = liste.ItemContainerGenerator.ContainerFromIndex(idx) != null;
                long tNom = MesurerMicrosecondes(() => p.GetName(), 5);
                long tOff = MesurerMicrosecondes(() => p.IsOffscreen(), 5);
                long tEna = MesurerMicrosecondes(() => p.IsEnabled(), 5);
                bool conteneurApres = liste.ItemContainerGenerator.ContainerFromIndex(idx) != null;
                sommeCoresMs += (tNom + tOff + tEna) / 1000.0;
                sondesCores++;
                if (offscreenPremier < 0) offscreenPremier = tOff;
                offscreenDernier = tOff;
                Journal($"F50000 index {idx} : GetName={tNom} µs, IsOffscreen={tOff} µs, IsEnabled={tEna} µs (moy. ×5), conteneur avant={conteneurAvant} après={conteneurApres}");
            }
            if (sondesCores > 0)
            {
                double moyenneParItem = sommeCoresMs / sondesCores;
                double gradient = offscreenPremier > 0 ? (double)offscreenDernier / offscreenPremier : -1;
                Journal($"F50000 extrapolation descente : moyenne cores={moyenneParItem:F3} ms/item × {n} ≈ {moyenneParItem * n:F0} ms par passe UpdateSubtree (hors événements interop), gradient IsOffscreen dernier/premier={(gradient < 0 ? "n/a" : gradient.ToString("F1"))}");
            }
            int pas = Math.Max(1, n / 50);
            int realises = 0, sondes = 0;
            for (int i = 0; i < n; i += pas)
            {
                sondes++;
                if (liste.ItemContainerGenerator.ContainerFromIndex(i) != null) realises++;
            }
            Journal($"F50000 conteneurs témoin : {realises}/{sondes} sondes réalisées (pas {pas})");
            // Descente simulée bornée (20 s) : les trois cores
            // qu'UpdateSubtree lit par item peer (Name,
            // IsOffscreen, IsEnabled), sans interop ni
            // événements. Sépare le coût cores (réalisation de
            // conteneurs incluse) du coût événements/provider
            // de la vraie descente : descente simulée rapide +
            // pompe jugée lente = tempête d'événements interop.
            var swDescente = Stopwatch.StartNew();
            int traites = 0;
            foreach (CustomObjectWPF.Model.ComboBoxItemCustomAutomationPeer p in peersItems)
            {
                p.GetName();
                p.IsOffscreen();
                p.IsEnabled();
                traites++;
                if (traites % 500 == 0 && swDescente.ElapsedMilliseconds > 20000) break;
            }
            swDescente.Stop();
            double extrapole = traites > 0 ? (double)swDescente.ElapsedMilliseconds * peersItems.Count / traites : -1;
            Journal($"F50000 descente simulée (cores seuls, plafond 20 s) : {traites}/{peersItems.Count} items en {swDescente.ElapsedMilliseconds} ms, extrapolée {extrapole:F0} ms");
        }
        finally { Zone.Children.Remove(temoin); }
        Journal($"F50000 compteurs ({etiquette}) terminés en {chronoTotal.ElapsedMilliseconds} ms (journal-seul, aucune assertion)");
        ExclureTempsJournalSeul(chronoTotal.ElapsedMilliseconds, $"compteurs famille 50000 ({etiquette})");
    }

    // =====================================================================
    // Pièges journal-seul famille 50000 (réserve 2026-12-09, analyse
    // journal local 142637 §1.4 points 3-4) : L4B-04 segmenté et
    // VAL-08 ouverture segmentée. Temps exclu de la jugée, aucune
    // assertion/plafond/verdict touché, échecs de l'instrument
    // journalisés sans effet, progression journalisée par bloc
    // (heartbeat), pompes bornées avec plafond propre et étiquette
    // d'étape PIEGE distincte (leçon piège R : un piège ne doit
    // jamais porter un verdict GEL sur l'étape jugée hôte).
    // =====================================================================

    /// <summary>
    /// Pompe bornée pour pièges journal-seul : attend la pompe
    /// jusqu'au plafond, journalise la progression toutes les
    /// 5 s (heartbeat), rend (durée, terminée). Au-delà du
    /// plafond, la pompe peut finir plus tard en arrière-plan
    /// (même régime que le témoin natif F50000) : le piège
    /// continue et le journalise, il ne bloque jamais le
    /// scénario. L'annulation du runner remonte.
    /// </summary>
    private async Task<(long Ms, bool Terminee)> PompeBorneePiegeAsync(DispatcherPriority priorite, long plafondMs, string etiquette)
    {
        var chrono = Stopwatch.StartNew();
        Task pompe = Zone.Dispatcher.InvokeAsync(() => { }, priorite).Task;
        while (!pompe.IsCompleted)
        {
            long restant = plafondMs - chrono.ElapsedMilliseconds;
            if (restant <= 0) break;
            Task fini = await Task.WhenAny(pompe, Task.Delay((int)Math.Min(5000, restant), Annulation));
            if (fini == pompe) break;
            Journal($"PIEGE pompe « {etiquette} » toujours en cours ({chrono.ElapsedMilliseconds} ms, plafond piège {plafondMs} ms)");
        }
        chrono.Stop();
        return (chrono.ElapsedMilliseconds, pompe.IsCompleted);
    }

    /// <summary>
    /// Compteurs d'événements UIA pour pièges journal-seul :
    /// invalidations de sélection (SelectionPattern Invalidated),
    /// sélections d'item (SelectionItem ElementSelected) et
    /// changements de structure reçus par un client UIA
    /// in-process sur l'élément du peer. Proxy harnais du
    /// nombre d'invalidations peer / passes client : le
    /// harnais ne peut pas compter GetChildrenCore sans
    /// toucher la librairie (interdit ici), les événements
    /// reçus sont la trace observable des invalidations.
    /// Tout branchement est gardé : indisponible = journalisé,
    /// jamais d'exception vers le scénario.
    /// </summary>
    private sealed class CompteursUiaPiege
    {
        public int Invalidees;
        public int SelectionsUia;
        public int Structures;
        public string Etat = "non branché";
        private System.Windows.Automation.AutomationElement? _element;
        private System.Windows.Automation.AutomationEventHandler? _surInvalidee;
        private System.Windows.Automation.AutomationEventHandler? _surSelection;
        private System.Windows.Automation.StructureChangedEventHandler? _surStructure;

        // Branchement par AutomationId + marche enfants
        // bornée (TreeWalker RawView, profondeur <= 8, cap
        // 5000 noeuds) : ProviderFromPeer est interne et un
        // FindFirst global marcherait les 50 000 peers (le
        // piège R a montré le prix). L'AutomationId est posé
        // sur le combo du piège seulement.
        public void Brancher(FrameworkElement elementVisuel, string automationId)
        {
            try
            {
                System.Windows.Automation.AutomationProperties.SetAutomationId(elementVisuel, automationId);
                PresentationSource? source = PresentationSource.FromVisual(elementVisuel);
                if (source is not System.Windows.Interop.HwndSource hwndSource || hwndSource.Handle == IntPtr.Zero)
                {
                    Etat = "fenêtre/hwnd absent";
                    return;
                }
                System.Windows.Automation.AutomationElement racine =
                    System.Windows.Automation.AutomationElement.FromHandle(hwndSource.Handle);
                System.Windows.Automation.TreeWalker marcheur = System.Windows.Automation.TreeWalker.RawViewWalker;
                var file = new Queue<(System.Windows.Automation.AutomationElement Noeud, int Profondeur)>();
                file.Enqueue((racine, 0));
                int visites = 0;
                while (file.Count > 0 && visites < 5000)
                {
                    (System.Windows.Automation.AutomationElement noeud, int profondeur) = file.Dequeue();
                    visites++;
                    try
                    {
                        if (noeud.Current.AutomationId == automationId) { _element = noeud; break; }
                    }
                    catch { /* noeud périmé : on continue la marche bornée */ }
                    if (profondeur >= 8) continue;
                    try
                    {
                        System.Windows.Automation.AutomationElement? enfant = marcheur.GetFirstChild(noeud);
                        while (enfant != null)
                        {
                            file.Enqueue((enfant, profondeur + 1));
                            enfant = marcheur.GetNextSibling(enfant);
                        }
                    }
                    catch { /* sous-arbre illisible : marche bornée continue ailleurs */ }
                }
                if (_element == null) { Etat = $"élément UIA introuvable (marche bornée, {visites} noeuds)"; return; }
                _surInvalidee = (_, _) => Invalidees++;
                _surSelection = (_, _) => SelectionsUia++;
                _surStructure = (_, _) => Structures++;
                System.Windows.Automation.Automation.AddAutomationEventHandler(
                    System.Windows.Automation.SelectionPatternIdentifiers.InvalidatedEvent,
                    _element, System.Windows.Automation.TreeScope.Subtree, _surInvalidee);
                System.Windows.Automation.Automation.AddAutomationEventHandler(
                    System.Windows.Automation.SelectionItemPatternIdentifiers.ElementSelectedEvent,
                    _element, System.Windows.Automation.TreeScope.Subtree, _surSelection);
                System.Windows.Automation.Automation.AddStructureChangedEventHandler(
                    _element, System.Windows.Automation.TreeScope.Subtree, _surStructure);
                Etat = "branché (client UIA in-process du piège)";
            }
            catch (Exception ex)
            {
                Etat = $"indisponible ({ex.GetType().Name} : {ex.Message})";
            }
        }

        public void Debrancher()
        {
            try
            {
                if (_element != null && _surInvalidee != null)
                    System.Windows.Automation.Automation.RemoveAutomationEventHandler(
                        System.Windows.Automation.SelectionPatternIdentifiers.InvalidatedEvent, _element, _surInvalidee);
                if (_element != null && _surSelection != null)
                    System.Windows.Automation.Automation.RemoveAutomationEventHandler(
                        System.Windows.Automation.SelectionItemPatternIdentifiers.ElementSelectedEvent, _element, _surSelection);
                if (_element != null && _surStructure != null)
                    System.Windows.Automation.Automation.RemoveStructureChangedEventHandler(_element, _surStructure);
            }
            catch { /* débranchement journal-seul : sans effet si déjà retiré */ }
        }
    }

    /// <summary>
    /// Piège L4B-04 segmenté (journal-seul) : la phase jugée
    /// « 10 000 Add avec sélection suivante » coûte 28 123 ms
    /// en local (attendu &lt; 5 000) alors que les Add seuls
    /// coûtent 19 ms et la descente simulée 107 ms. Le piège
    /// rejoue la phase sur des combos frais en séparant, par
    /// itération échantillonnée (blocs de 1 000), le coût
    /// synchrone de l'Add, celui de la pose SelectedIndex et
    /// les compteurs d'invalidations (SelectionChanged +
    /// événements UIA), puis une variante « sélection toutes
    /// les 100 itérations » et un contrôle « Add seuls ».
    /// Seuils pré-enregistrés journalisés en tête du piège :
    /// variante /100 effondrée ⇒ tempête d'invalidations par
    /// itération (levier coalescence) ; variante /100 ≈ 28 s
    /// ⇒ coût librairie non lié au nombre de sélections.
    /// </summary>
    public async Task PiegeL4B04SegmenteAsync()
    {
        var chronoTotal = Stopwatch.StartNew();
        try
        {
            await PiegeL4B04SegmenteInterneAsync();
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            Journal($"L4B04-PIEGE interrompu par l'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
        }
        finally
        {
            ExclureTempsJournalSeul(chronoTotal.ElapsedMilliseconds, "piège L4B-04 segmenté");
        }
    }

    private async Task PiegeL4B04SegmenteInterneAsync()
    {
        Etape("L4B04-PIEGE segmenté (journal-seul)");
        Journal("L4B04-PIEGE seuils pré-enregistrés : S1 variante sélection/100 total sync <= 3000 ms ET <= 15 % de la variante sélection/1 ⇒ mécanisme « tempête d'invalidations par itération » prouvé, levier = coalescence des invalidations de sélection pendant les rafales d'Add ; S2 variante /100 >= 15000 ms ⇒ coût non lié au nombre de sélections, chercher un coût librairie par Add/sélection (surlignage/résolution) ; entre les deux = zone grise, lire les blocs ; S3 pose sync moyenne du bloc 9000-9999 >= 3x celle du bloc 0-999 ⇒ coût super-linéaire par pose (balayage/résolution O(n) par pose), pose plate + pompe finale dominante ⇒ tempête différée côté client ; S4 invalidations UIA reçues >= 2 par pose en moyenne ⇒ cible de coalescence nommée (proxy harnais, GetChildrenCore non comptable sans toucher la librairie).");
        Journal($"L4B04-PIEGE auditeurs : StructureChanged={AutomationPeer.ListenerExists(AutomationEvents.StructureChanged)}, PropertyChanged={AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)} (avant branchement du compteur du piège)");

        // Compteurs librairie du piège passes (L4B-04,
        // 2026-12-10) : marches GetChildrenCore, enfants
        // matérialisés, reconstructions/extensions des
        // cartes occurrences/indices, élagages
        // complets/sautés. Lus par réflexion (même patron
        // que les compteurs 194) ; -1 si illisibles.
        (long Marches, long Enfants, long ReconstrOcc, long ExtOcc, long ReconstrIdx, long ExtIdx, long ElagComplets, long ElagSautes) LireCompteursLibrairie()
        {
            try
            {
                var t = typeof(CustomObjectWPF.Model.ComboBoxCustom);
                long Lire(string nom) => t.GetField(nom,
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                    ?.GetValue(null) is long v ? v : -1;
                return (Lire("DiagMarchesGetChildrenUIA"), Lire("DiagEnfantsMaterialisesUIA"),
                    Lire("DiagReconstructionsOccurrencesUIA"), Lire("DiagExtensionsOccurrencesUIA"),
                    Lire("DiagReconstructionsIndicesUIA"), Lire("DiagExtensionsIndicesUIA"),
                    Lire("DiagElagagesCompletsUIA"), Lire("DiagElagagesSautesUIA"));
            }
            catch { return (-1, -1, -1, -1, -1, -1, -1, -1); }
        }

        string DeltaCompteurs(
            (long Marches, long Enfants, long ReconstrOcc, long ExtOcc, long ReconstrIdx, long ExtIdx, long ElagComplets, long ElagSautes) avant,
            (long Marches, long Enfants, long ReconstrOcc, long ExtOcc, long ReconstrIdx, long ExtIdx, long ElagComplets, long ElagSautes) apres)
            => $"marches GetChildren +{apres.Marches - avant.Marches} (enfants +{apres.Enfants - avant.Enfants}), reconstr. occ +{apres.ReconstrOcc - avant.ReconstrOcc}/ext +{apres.ExtOcc - avant.ExtOcc}, reconstr. idx +{apres.ReconstrIdx - avant.ReconstrIdx}/ext +{apres.ExtIdx - avant.ExtIdx}, élagages complets +{apres.ElagComplets - avant.ElagComplets}/sautés +{apres.ElagSautes - avant.ElagSautes}";

        // Une variante = source + combo frais, boucle synchrone
        // comme la phase jugée (aucune pompe pendant la boucle),
        // chronos Add/pose accumulés par timestamps, échantillon
        // journalisé par bloc de 1 000 itérations (heartbeat),
        // pompe Background bornée après la boucle.
        async Task<(long SyncMs, long AddMs, long PoseMs, long PompeMs, double RatioPoseBlocs)> VarianteAsync(string nom, int pasSelection)
        {
            var source = new System.Collections.ObjectModel.ObservableCollection<string>();
            var combo = new CustomObjectWPF.Model.ComboBoxCustom { Width = 280, ItemsSource = source };
            Zone.Children.Add(combo);
            var compteurs = new CompteursUiaPiege();
            int selectionsChangees = 0;
            long layouts = 0;
            SelectionChangedEventHandler surSelection = (_, _) => selectionsChangees++;
            EventHandler surLayout = (_, _) => layouts++;
            try
            {
                await PomperAsync();
                combo.ApplyTemplate();
                UIElementAutomationPeer.CreatePeerForElement(combo);
                compteurs.Brancher(combo, "L4B04-PIEGE");
                combo.SelectionChanged += surSelection;
                combo.LayoutUpdated += surLayout;
                Journal($"L4B04-PIEGE variante {nom} : compteur UIA {compteurs.Etat}");
                long ticksAdd = 0, ticksPose = 0;
                long blocAddTicks = 0, blocPoseTicks = 0;
                var compteursLibBloc = LireCompteursLibrairie();
                int blocSel = 0, blocInval = 0, blocStruct = 0;
                long blocLayouts = 0;
                double poseBlocPremierUs = -1, poseBlocDernierUs = -1;
                var chronoSync = Stopwatch.StartNew();
                for (int i = 0; i < 10000; i++)
                {
                    long t0 = Stopwatch.GetTimestamp();
                    source.Add("Item " + i);
                    long t1 = Stopwatch.GetTimestamp();
                    if (pasSelection > 0 && (i % pasSelection == pasSelection - 1 || i == 9999))
                        combo.SelectedIndex = source.Count - 1;
                    long t2 = Stopwatch.GetTimestamp();
                    ticksAdd += t1 - t0;
                    ticksPose += t2 - t1;
                    blocAddTicks += t1 - t0;
                    blocPoseTicks += t2 - t1;
                    if (i % 1000 == 999)
                    {
                        double addUs = blocAddTicks * 1000000.0 / Stopwatch.Frequency / 1000.0;
                        double poseUs = blocPoseTicks * 1000000.0 / Stopwatch.Frequency / 1000.0;
                        if (poseBlocPremierUs < 0) poseBlocPremierUs = poseUs;
                        poseBlocDernierUs = poseUs;
                        var compteursLibApres = LireCompteursLibrairie();
                        Journal($"L4B04-PIEGE {nom} bloc {i - 999}-{i} : Add moy {addUs:F1} µs/it, pose moy {poseUs:F1} µs/it, SelectionChanged +{selectionsChangees - blocSel}, inval. UIA +{compteurs.Invalidees - blocInval}, struct. UIA +{compteurs.Structures - blocStruct}, LayoutUpdated +{layouts - blocLayouts}, écoulé sync {chronoSync.ElapsedMilliseconds} ms ; compteurs librairie : {DeltaCompteurs(compteursLibBloc, compteursLibApres)}");
                        compteursLibBloc = compteursLibApres;
                        blocSel = selectionsChangees;
                        blocInval = compteurs.Invalidees;
                        blocStruct = compteurs.Structures;
                        blocLayouts = layouts;
                        blocAddTicks = 0;
                        blocPoseTicks = 0;
                    }
                }
                chronoSync.Stop();
                long addMs = ticksAdd * 1000 / Stopwatch.Frequency;
                long poseMs = ticksPose * 1000 / Stopwatch.Frequency;
                double ratio = poseBlocPremierUs > 0 ? poseBlocDernierUs / poseBlocPremierUs : -1;
                Journal($"L4B04-PIEGE {nom} boucle sync : total {chronoSync.ElapsedMilliseconds} ms (Add {addMs} ms + poses {poseMs} ms), SelectionChanged={selectionsChangees}, inval. UIA={compteurs.Invalidees}, sélections UIA={compteurs.SelectionsUia}, struct. UIA={compteurs.Structures}, LayoutUpdated={layouts}, ratio pose bloc dernier/premier={(ratio < 0 ? "n/a" : ratio.ToString("F2"))}");
                (long pompeMs, bool terminee) = await PompeBorneePiegeAsync(DispatcherPriority.Background, 20000, $"L4B04-PIEGE {nom} pompe finale");
                Journal($"L4B04-PIEGE {nom} pompe finale Background : {pompeMs} ms (terminée={terminee}), inval. UIA après pompe={compteurs.Invalidees}, struct. UIA après pompe={compteurs.Structures}");
                return (chronoSync.ElapsedMilliseconds, addMs, poseMs, pompeMs, ratio);
            }
            finally
            {
                compteurs.Debrancher();
                try { combo.SelectionChanged -= surSelection; } catch { }
                try { combo.LayoutUpdated -= surLayout; } catch { }
                Zone.Children.Remove(combo);
            }
        }

        (long syncA, long addA, long poseA, long pompeA, double ratioA) = await VarianteAsync("A sélection/1 (rejeu jugé)", 1);
        (long syncB, long addB, long poseB, long pompeB, double ratioB) = await VarianteAsync("B sélection/100", 100);
        (long syncC, long addC, long poseC, long pompeC, double ratioC) = await VarianteAsync("C Add seuls (contrôle)", 0);

        // Variantes D/F/G (rapport L4B-04, 2026-12-10) :
        // source préchargée de 10 000 items, auditeurs
        // réels. D = poses réelles entre deux peers
        // connectés (alternance 9998/9999 : la pose du
        // même index est un no-op DP qui ne mesurerait
        // rien), versions stables. F = poses 0..9999 sans
        // Add (peer neuf par pose, versions stables :
        // isole la marche de connexion). G = Add + pose
        // alternée 0/1 (peers connectés, versions bumpées
        // par les Add : isole les reconstructions).
        // Budget 20 s par variante, journalisé si atteint.
        Journal("L4B04-PIEGE seuils D/F/G pré-enregistrés : T1 F ou G >= 3x D (pose moyenne par pose, blocs comparables) ⇒ famille dominante nommée (F = marche de connexion, G = reconstructions occurrences/indices/élagage) ; T2 après correctif complet (connexion à la création + passes restantes) : variante A pose moyenne bloc 9000-9999 <= 100 µs/it ⇒ mécanisme fermé ; sinon la passe restante est nommée par les compteurs (marches GetChildren par pose > 0, reconstructions par pose > 0, élagages complets par pose > 0) ; T3 compteurs attendus après correctif : A reconstructions occurrences/indices O(1) sur la rafale (extensions), élagages complets = 0 pendant la rafale, marches GetChildren = 0 pendant les poses ; D/F/G plats.");

        async Task<(double PoseUsDernierBloc, long SyncMs, int Poses, bool BudgetDepasse)> VariantePosesAsync(string nom, int mode)
        {
            var source = new System.Collections.ObjectModel.ObservableCollection<string>();
            for (int i = 0; i < 10000; i++) source.Add("Item " + i);
            var combo = new CustomObjectWPF.Model.ComboBoxCustom { Width = 280, ItemsSource = source };
            Zone.Children.Add(combo);
            var compteurs = new CompteursUiaPiege();
            try
            {
                await PomperAsync();
                combo.ApplyTemplate();
                AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(combo);
                compteurs.Brancher(combo, "L4B04-PIEGE");
                // Réchauffement : matérialiser les enfants une
                // fois (cartes construites, peers connectés
                // pour D/G) avant les poses mesurées.
                var compteursChaudAvant = LireCompteursLibrairie();
                try { peer?.GetChildren(); } catch { }
                combo.SelectedIndex = mode == 2 ? 0 : 9999;
                await PomperAsync();
                var compteursChaudApres = LireCompteursLibrairie();
                Journal($"L4B04-PIEGE {nom} réchauffement : {DeltaCompteurs(compteursChaudAvant, compteursChaudApres)}");
                long blocPoseTicks = 0, blocAddTicks = 0;
                int posesBloc = 0, posesTotal = 0;
                double poseDernierBlocUs = -1;
                bool budgetDepasse = false;
                var compteursLibBloc = LireCompteursLibrairie();
                var chrono = Stopwatch.StartNew();
                void Pose(int index)
                {
                    long t0 = Stopwatch.GetTimestamp();
                    combo.SelectedIndex = index;
                    long t1 = Stopwatch.GetTimestamp();
                    blocPoseTicks += t1 - t0;
                    posesBloc++;
                    posesTotal++;
                }
                void CloreBloc()
                {
                    double poseUs = posesBloc > 0 ? blocPoseTicks * 1000000.0 / Stopwatch.Frequency / posesBloc : -1;
                    double addUs = posesBloc > 0 ? blocAddTicks * 1000000.0 / Stopwatch.Frequency / posesBloc : 0;
                    poseDernierBlocUs = poseUs;
                    var apres = LireCompteursLibrairie();
                    Journal($"L4B04-PIEGE {nom} bloc poses {posesTotal - posesBloc}-{posesTotal - 1} : pose moy {poseUs:F1} µs/pose{(mode == 2 ? $", Add moy {addUs:F1} µs/it" : "")}, écoulé {chrono.ElapsedMilliseconds} ms ; compteurs librairie : {DeltaCompteurs(compteursLibBloc, apres)}");
                    compteursLibBloc = apres;
                    blocPoseTicks = 0;
                    blocAddTicks = 0;
                    posesBloc = 0;
                }
                if (mode == 0)
                {
                    for (int k = 0; k < 5000 && !budgetDepasse; k++)
                    {
                        Pose(9998);
                        Pose(9999);
                        if (posesBloc >= 1000) CloreBloc();
                        if (chrono.ElapsedMilliseconds > 20000) budgetDepasse = true;
                    }
                }
                else if (mode == 1)
                {
                    for (int i = 0; i < 10000 && !budgetDepasse; i++)
                    {
                        Pose(i);
                        if (posesBloc >= 1000) CloreBloc();
                        if (chrono.ElapsedMilliseconds > 20000) budgetDepasse = true;
                    }
                }
                else
                {
                    for (int i = 0; i < 10000 && !budgetDepasse; i++)
                    {
                        long t0 = Stopwatch.GetTimestamp();
                        source.Add("Item " + (10000 + i));
                        long t1 = Stopwatch.GetTimestamp();
                        blocAddTicks += t1 - t0;
                        Pose(i % 2 == 0 ? 1 : 0);
                        if (posesBloc >= 1000) CloreBloc();
                        if (chrono.ElapsedMilliseconds > 20000) budgetDepasse = true;
                    }
                }
                if (posesBloc > 0) CloreBloc();
                chrono.Stop();
                Journal($"L4B04-PIEGE {nom} synthèse : {posesTotal} poses en {chrono.ElapsedMilliseconds} ms sync, pose dernier bloc {poseDernierBlocUs:F1} µs/pose, budget dépassé={budgetDepasse}");
                return (poseDernierBlocUs, chrono.ElapsedMilliseconds, posesTotal, budgetDepasse);
            }
            finally
            {
                compteurs.Debrancher();
                Zone.Children.Remove(combo);
            }
        }

        (double poseD, long syncD, int posesD, bool budgetD) = await VariantePosesAsync("D poses peers connectés (9998/9999)", 0);
        (double poseF, long syncF, int posesF, bool budgetF) = await VariantePosesAsync("F poses 0..9999 sans Add", 1);
        (double poseG, long syncG, int posesG, bool budgetG) = await VariantePosesAsync("G Add + poses 0/1", 2);
        string lectureDFG = poseD > 0 && poseF >= 3 * poseD && poseG >= 3 * poseD
            ? "T1 : F et G >= 3x D ⇒ marche de connexion ET reconstructions contribuent (lire les compteurs par bloc pour la part de chaque passe)"
            : poseD > 0 && poseF >= 3 * poseD
                ? "T1 : F >= 3x D, G plat ⇒ marche de connexion dominante (pièces connexion à la création / connecter avant de garder)"
                : poseD > 0 && poseG >= 3 * poseD
                    ? "T1 : G >= 3x D, F plat ⇒ reconstructions dominantes (occurrences/indices/élagage par version)"
                    : "T1 : ni F ni G >= 3x D ⇒ poses plates à versions stables et peers connectés ; le coût de A vient de la combinaison Add+pose (lire les compteurs de A par bloc)";
        Journal($"L4B04-PIEGE lecture D/F/G pré-enregistrée : {lectureDFG} ; D={poseD:F1} µs/pose ({posesD} poses, {syncD} ms), F={poseF:F1} µs/pose ({posesF} poses, {syncF} ms), G={poseG:F1} µs/pose ({posesG} poses, {syncG} ms) ; budgets dépassés D={budgetD} F={budgetF} G={budgetG}.");

        // Variantes H/H2/N (piège L4B-04 v2 segmenté,
        // 2026-12-10) : au journal 219, les 4 passes comptées
        // sont fermées (marches +0, reconstructions +0/ext,
        // élagages sautés) et la pose reste O(n) après Add
        // (4 022 µs/it bloc 9000-9999, G 4 506 µs/pose à
        // n=10 000, D/F plats). H/H2 décomposent le temps de
        // pose par segment librairie (ticks Diag journal-seul,
        // surlignage inclus dans affichage) ; H2 sans peer ni
        // client (forme jugée) ; N = témoin natif ComboBox
        // WPF (parité native). Aucune assertion touchée.
        Journal("L4B04-PIEGE seuils H/H2/N pré-enregistrés : P1 segment >= 50 % des ticks pose du dernier bloc H ou H2 ⇒ passe nommée = ce segment ; P2 résidu (pose harnais - requête librairie) >= 50 % ⇒ passe hors requête (moteur DP natif/pose CLR, croiser N) ; P3 témoin natif N : pose dernier bloc >= 1000 µs/it ET ratio dernier/premier >= 3 ⇒ pente native comparable (parité native candidate), pose dernier bloc <= 100 µs/it ⇒ natif plat, parité native réfutée pour cette forme ; P4 VueSure : balayages IndexOf/pose >= n/2 ou énumérations/pose >= 1 ⇒ passe VueSure/ItemCollection nommée ; P5 EstImplique itérations/pose >= n/2 ⇒ passe coercitions liste interne nommée (croiser poses liste native/pose) ; P6 carte vue reconstructions/pose >= 0,5 ⇒ passe IndexVueFiltre nommée ; P7 H plat et H2 coûteux (ou inverse) ⇒ passe liée à la présence du peer/client UIA ; H ≈ H2 coûteux ⇒ passe dans le chemin commun hors UIA.");

        (long Requete, long Dp, long Affichage, long Surlignage, long ListeNative, long Evenement, long UiaSel, long NomBouton, long CarteVue, long CarteReconstr, long SurlAppels, long SurlFerme, long SurlPoses, long CoercIndex, long CoercItem, long CoercValeur, long EstImplIter, long VueIndexOfBal, long VueEnum, long VueGetItemAt, long VueCount, long IdxRefBal) LireSegments()
        {
            try
            {
                var tc = typeof(CustomObjectWPF.Model.ComboBoxCustom);
                long Lc(string nom) => tc.GetField(nom,
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                    ?.GetValue(null) is long v ? v : -1;
                var tg = tc.Assembly.GetType("CustomObjectWPF.Model.SelectionSelectorGarde");
                long Lg(string nom) => tg?.GetField(nom,
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                    ?.GetValue(null) is long v ? v : -1;
                return (Lc("DiagTicksRequeteIndex"), Lc("DiagTicksPoseDp"), Lc("DiagTicksPoseAffichage"),
                    Lc("DiagTicksPoseSurlignage"), Lc("DiagTicksPoseListeNative"), Lc("DiagTicksPoseEvenement"),
                    Lc("DiagTicksPoseUiaSelection"), Lc("DiagTicksPoseNomBouton"), Lc("DiagTicksCarteVue"),
                    Lc("DiagCarteVueReconstructions"), Lc("DiagSurlignageAppels"), Lc("DiagSurlignageRetoursFerme"),
                    Lc("DiagSurlignagePosesListe"), Lg("DiagCoercionIndexAppels"), Lg("DiagCoercionItemAppels"),
                    Lg("DiagCoercionValeurAppels"), Lg("DiagEstImpliqueIterations"), Lg("DiagVueIndexOfBalayages"),
                    Lg("DiagVueEnumerations"), Lg("DiagVueGetItemAtAppels"), Lg("DiagVueCountAppels"),
                    Lg("DiagIndexReferenceBalayages"));
            }
            catch { return (-1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1); }
        }

        double UsParPose(long deltaTicks, int poses) => poses > 0 ? deltaTicks * 1000000.0 / Stopwatch.Frequency / poses : -1;

        async Task<(double PoseDernierBlocUs, double PartMaxSegment, string SegmentMax)> VarianteSegmenteeAsync(string nom, bool avecPeerClient)
        {
            var source = new System.Collections.ObjectModel.ObservableCollection<string>();
            var combo = new CustomObjectWPF.Model.ComboBoxCustom { Width = 280, ItemsSource = source };
            Zone.Children.Add(combo);
            var compteurs = new CompteursUiaPiege();
            try
            {
                await PomperAsync();
                combo.ApplyTemplate();
                if (avecPeerClient)
                {
                    UIElementAutomationPeer.CreatePeerForElement(combo);
                    compteurs.Brancher(combo, "L4B04-PIEGE");
                }
                Journal($"L4B04-PIEGE variante {nom} : peer/client={(avecPeerClient ? compteurs.Etat : "absents (forme jugée)")}");
                long blocPoseTicks = 0;
                double posePremierUs = -1, poseDernierUs = -1, partMax = -1;
                string segmentMax = "aucun";
                var segBloc = LireSegments();
                var chrono = Stopwatch.StartNew();
                for (int i = 0; i < 10000; i++)
                {
                    source.Add("Item " + i);
                    long t0 = Stopwatch.GetTimestamp();
                    combo.SelectedIndex = source.Count - 1;
                    long t1 = Stopwatch.GetTimestamp();
                    blocPoseTicks += t1 - t0;
                    if (i % 1000 == 999)
                    {
                        double poseUs = UsParPose(blocPoseTicks, 1000);
                        if (posePremierUs < 0) posePremierUs = poseUs;
                        poseDernierUs = poseUs;
                        var seg = LireSegments();
                        double requeteUs = UsParPose(seg.Requete - segBloc.Requete, 1000);
                        double dpUs = UsParPose(seg.Dp - segBloc.Dp, 1000);
                        double affUs = UsParPose(seg.Affichage - segBloc.Affichage, 1000);
                        double surlUs = UsParPose(seg.Surlignage - segBloc.Surlignage, 1000);
                        double listeUs = UsParPose(seg.ListeNative - segBloc.ListeNative, 1000);
                        double evtUs = UsParPose(seg.Evenement - segBloc.Evenement, 1000);
                        double uiaUs = UsParPose(seg.UiaSel - segBloc.UiaSel, 1000);
                        double nomUs = UsParPose(seg.NomBouton - segBloc.NomBouton, 1000);
                        double carteUs = UsParPose(seg.CarteVue - segBloc.CarteVue, 1000);
                        double residuUs = poseUs - requeteUs;
                        var segments = new (string Nom, double Us)[]
                        {
                            ("requête", requeteUs), ("poses DP", dpUs), ("affichage", affUs),
                            ("surlignage", surlUs), ("liste native", listeUs), ("événement", evtUs),
                            ("UIA sélection", uiaUs), ("nom bouton", nomUs), ("carte vue", carteUs),
                            ("résidu hors requête", residuUs),
                        };
                        (string segNom, double segUs) = segments.OrderByDescending(s => s.Us).First();
                        partMax = poseUs > 0 ? segUs / poseUs : -1;
                        segmentMax = segNom;
                        Journal($"L4B04-PIEGE {nom} bloc {i - 999}-{i} : pose harnais {poseUs:F1} µs/it ; segments µs/pose : requête {requeteUs:F1}, DP {dpUs:F1}, affichage {affUs:F1} (surlignage {surlUs:F1} inclus), liste native {listeUs:F1}, événement {evtUs:F1}, UIA sélection {uiaUs:F1}, nom bouton {nomUs:F1}, carte vue {carteUs:F1}, résidu hors requête {residuUs:F1} ; segment max {segNom} ({partMax * 100:F0} %) ; compteurs/pose : surlignage appels {(seg.SurlAppels - segBloc.SurlAppels) / 1000.0:F2}, retours fermé {(seg.SurlFerme - segBloc.SurlFerme) / 1000.0:F2}, poses liste {(seg.SurlPoses - segBloc.SurlPoses) / 1000.0:F2}, coercitions index/item/valeur {(seg.CoercIndex - segBloc.CoercIndex) / 1000.0:F2}/{(seg.CoercItem - segBloc.CoercItem) / 1000.0:F2}/{(seg.CoercValeur - segBloc.CoercValeur) / 1000.0:F2}, EstImplique itér. {(seg.EstImplIter - segBloc.EstImplIter) / 1000.0:F1}, carte reconstr. {(seg.CarteReconstr - segBloc.CarteReconstr) / 1000.0:F2}, VueSure IndexOf balayages {(seg.VueIndexOfBal - segBloc.VueIndexOfBal) / 1000.0:F1}, énumérations {(seg.VueEnum - segBloc.VueEnum) / 1000.0:F2}, GetItemAt {(seg.VueGetItemAt - segBloc.VueGetItemAt) / 1000.0:F1}, Count {(seg.VueCount - segBloc.VueCount) / 1000.0:F1}, IndexReference balayages {(seg.IdxRefBal - segBloc.IdxRefBal) / 1000.0:F1} ; écoulé {chrono.ElapsedMilliseconds} ms");
                        segBloc = seg;
                        blocPoseTicks = 0;
                    }
                }
                chrono.Stop();
                Journal($"L4B04-PIEGE {nom} synthèse : pose premier bloc {posePremierUs:F1} µs/it, dernier bloc {poseDernierUs:F1} µs/it, segment max dernier bloc {segmentMax} ({partMax * 100:F0} %), sync {chrono.ElapsedMilliseconds} ms");
                return (poseDernierUs, partMax, segmentMax);
            }
            finally
            {
                compteurs.Debrancher();
                Zone.Children.Remove(combo);
            }
        }

        (double poseH, double partH, string segH) = await VarianteSegmenteeAsync("H segmentée peer+client", avecPeerClient: true);
        (double poseH2, double partH2, string segH2) = await VarianteSegmenteeAsync("H2 segmentée sans peer ni client", avecPeerClient: false);

        // Témoin natif N : ComboBox WPF plain, mêmes formes
        // (Add + pose dernier, puis Add + poses 0/1 à
        // n=10 000), aucun compteur librairie.
        async Task<(double PoseDernierUs, double Ratio)> VarianteNativeAsync()
        {
            var source = new System.Collections.ObjectModel.ObservableCollection<string>();
            var natif = new ComboBox { Width = 280, ItemsSource = source };
            Zone.Children.Add(natif);
            try
            {
                await PomperAsync();
                natif.ApplyTemplate();
                long blocPoseTicks = 0;
                double premierUs = -1, dernierUs = -1;
                var chrono = Stopwatch.StartNew();
                for (int i = 0; i < 10000; i++)
                {
                    source.Add("Item " + i);
                    long t0 = Stopwatch.GetTimestamp();
                    natif.SelectedIndex = source.Count - 1;
                    long t1 = Stopwatch.GetTimestamp();
                    blocPoseTicks += t1 - t0;
                    if (i % 1000 == 999)
                    {
                        double poseUs = UsParPose(blocPoseTicks, 1000);
                        if (premierUs < 0) premierUs = poseUs;
                        dernierUs = poseUs;
                        Journal($"L4B04-PIEGE N témoin natif bloc {i - 999}-{i} : pose {poseUs:F1} µs/it, écoulé {chrono.ElapsedMilliseconds} ms");
                        blocPoseTicks = 0;
                    }
                }
                double ratioSuivante = premierUs > 0 ? dernierUs / premierUs : -1;
                Journal($"L4B04-PIEGE N témoin natif sélection suivante : premier bloc {premierUs:F1} µs/it, dernier bloc {dernierUs:F1} µs/it, ratio {ratioSuivante:F2}");
                long bloc01Ticks = 0;
                int poses01 = 0;
                double dernier01Us = -1;
                bool budget01 = false;
                for (int i = 0; i < 10000 && !budget01; i++)
                {
                    source.Add("Item " + (10000 + i));
                    long t0 = Stopwatch.GetTimestamp();
                    natif.SelectedIndex = i % 2 == 0 ? 1 : 0;
                    long t1 = Stopwatch.GetTimestamp();
                    bloc01Ticks += t1 - t0;
                    poses01++;
                    if (poses01 >= 1000)
                    {
                        dernier01Us = UsParPose(bloc01Ticks, poses01);
                        Journal($"L4B04-PIEGE N témoin natif Add+poses 0/1 bloc {i - 999}-{i} : pose {dernier01Us:F1} µs/pose, écoulé {chrono.ElapsedMilliseconds} ms");
                        bloc01Ticks = 0;
                        poses01 = 0;
                    }
                    if (chrono.ElapsedMilliseconds > 40000) budget01 = true;
                }
                chrono.Stop();
                Journal($"L4B04-PIEGE N témoin natif synthèse : sélection suivante dernier bloc {dernierUs:F1} µs/it (ratio {ratioSuivante:F2}), Add+poses 0/1 dernier bloc {dernier01Us:F1} µs/pose, budget dépassé={budget01}, sync {chrono.ElapsedMilliseconds} ms");
                return (dernierUs, ratioSuivante);
            }
            finally
            {
                Zone.Children.Remove(natif);
            }
        }

        (double poseN, double ratioN) = await VarianteNativeAsync();
        string lectureHN = partH >= 0.5 || partH2 >= 0.5
            ? $"P1 : segment dominant nommé (H {segH} {partH * 100:F0} %, H2 {segH2} {partH2 * 100:F0} %)"
            : "P1 : aucun segment >= 50 % au dernier bloc (lire les blocs H/H2 segment par segment)";
        string lectureN = poseN >= 1000 && ratioN >= 3
            ? "P3 : pente native comparable (parité native candidate, à documenter par les blocs N)"
            : poseN <= 100
                ? "P3 : témoin natif plat (parité native réfutée pour cette forme)"
                : "P3 : témoin natif intermédiaire (lire les blocs N)";
        Journal($"L4B04-PIEGE lecture H/H2/N pré-enregistrée : {lectureHN} ; {lectureN} ; H dernier bloc {poseH:F1} µs/it, H2 {poseH2:F1} µs/it, N {poseN:F1} µs/it (ratio {ratioN:F2}) ; aucune assertion, aucun plafond touché.");

        Journal($"L4B04-PIEGE synthèse : A sync={syncA} ms (Add {addA} + poses {poseA}, pompe {pompeA}, ratio pose {ratioA:F2}) ; B sync={syncB} ms (Add {addB} + poses {poseB}, pompe {pompeB}, ratio pose {ratioB:F2}) ; C sync={syncC} ms (Add {addC}, pompe {pompeC})");
        string lecture = syncB <= 3000 && syncB * 100 <= syncA * 15
            ? "S1 : variante /100 effondrée ⇒ tempête d'invalidations par itération prouvée, levier coalescence des invalidations de sélection pendant les rafales d'Add"
            : syncB >= 15000
                ? "S2 : variante /100 ≈ coût jugé ⇒ coût librairie non lié au nombre de sélections, chercher surlignage/résolution par Add"
                : "zone grise S1/S2 : lire les blocs (pose par bloc, invalidations par bloc, pompe finale) avant tout levier";
        Journal($"L4B04-PIEGE lecture pré-enregistrée : {lecture} ; S3 ratio pose A={ratioA:F2} (seuil 3,0) ; aucune assertion, aucun plafond touché.");
    }

    /// <summary>
    /// Piège VAL-08 ouverture segmentée (journal-seul) :
    /// l'ouverture jugée coûte 17 796 ms et le ScrollIntoView
    /// 16 774 ms en local, mesures directes 0 ms. Le piège
    /// rejoue ouverture et ScrollIntoView sur un combo frais
    /// de 50 000 items en séparant pose synchrone, pompe
    /// Render et rondes Background bornées, avec compteurs
    /// par segment (LayoutUpdated, événements UIA reçus,
    /// sonde GetChildren du peer aux frontières de segment).
    /// Attendu M1b pré-enregistré : chaque segment paie
    /// plusieurs rondes Background non triviales (passes
    /// client répétées), poses sync ≈ 0.
    /// </summary>
    public async Task PiegeVal08OuvertureSegmenteeAsync(IReadOnlyList<string> gros)
    {
        var chronoTotal = Stopwatch.StartNew();
        try
        {
            await PiegeVal08OuvertureSegmenteeInterneAsync(gros, chronoTotal);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            Journal($"VAL08-PIEGE interrompu par l'instrument ({ex.GetType().Name} : {ex.Message}) — verdict du scénario inchangé");
        }
        finally
        {
            ExclureTempsJournalSeul(chronoTotal.ElapsedMilliseconds, "piège VAL-08 ouverture segmentée");
        }
    }

    private async Task PiegeVal08OuvertureSegmenteeInterneAsync(IReadOnlyList<string> gros, Stopwatch chronoTotal)
    {
        Etape("VAL08-PIEGE ouverture segmentée (journal-seul)");
        Journal("VAL08-PIEGE seuils pré-enregistrés : S1 segment ouverture ET segment ScrollIntoView avec >= 3 rondes Background non triviales (>= 200 ms) et total Background >= 5000 ms chacun ⇒ M1b passes client multiples prouvé sur les deux segments, levier = réduire les passes (coalescence d'invalidations, stabilité d'identité des peers) ; S2 une seule ronde dominante >= 90 % du Background du segment ⇒ descente unique, levier différent (coût d'une passe, pas nombre de passes) ; S3 pose sync d'ouverture >= 1000 ms ⇒ coût librairie synchrone (génération/layout) à chercher, contredit les mesures directes 0 ms du jugé ; S4 sonde GetChildren du peer >= 1000 ms ⇒ coût cores du peer mesurable sans client (part librairie), < 50 ms ⇒ coût hors cores (interop client). Budget piège : segments arrêtés après 90 s de piège, journalisé.");
        Journal($"VAL08-PIEGE auditeurs : StructureChanged={AutomationPeer.ListenerExists(AutomationEvents.StructureChanged)}, PropertyChanged={AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)} (avant branchement du compteur du piège)");

        var combo = new CustomObjectWPF.Model.ComboBoxCustom { Width = 250, ItemsSource = gros };
        Zone.Children.Add(combo);
        var compteurs = new CompteursUiaPiege();
        long layoutsCombo = 0, layoutsFenetre = 0;
        EventHandler surLayoutCombo = (_, _) => layoutsCombo++;
        EventHandler surLayoutFenetre = (_, _) => layoutsFenetre++;
        Window? fenetre = null;
        try
        {
            combo.ApplyTemplate();
            combo.LayoutUpdated += surLayoutCombo;
            fenetre = Window.GetWindow(combo);
            if (fenetre != null) fenetre.LayoutUpdated += surLayoutFenetre;
            (long render0, bool ok0) = await PompeBorneePiegeAsync(DispatcherPriority.Render, 20000, "VAL08-PIEGE chargement Render");
            (long bg0, bool okBg0) = await PompeBorneePiegeAsync(DispatcherPriority.Background, 30000, "VAL08-PIEGE chargement Background");
            Journal($"VAL08-PIEGE chargement 50000 (hors segments) : Render {render0} ms (terminée={ok0}), Background {bg0} ms (terminée={okBg0})");
            UIElementAutomationPeer.CreatePeerForElement(combo);
            compteurs.Brancher(combo, "VAL08-PIEGE");
            Journal($"VAL08-PIEGE compteur UIA {compteurs.Etat}");
            combo.SelectedIndex = gros.Count - 1;
            await PompeBorneePiegeAsync(DispatcherPriority.Background, 20000, "VAL08-PIEGE sélection 49999");

            string SondeGetChildren(string quand)
            {
                try
                {
                    AutomationPeer? p = FrameworkElementAutomationPeer.FromElement(combo);
                    if (p == null) return "peer absent";
                    var sw = Stopwatch.StartNew();
                    var enfants = p.GetChildren();
                    sw.Stop();
                    return $"{(enfants == null ? "null" : enfants.Count.ToString())} enfants en {sw.ElapsedMilliseconds} ms ({quand})";
                }
                catch (Exception ex)
                {
                    return $"sonde interrompue ({ex.GetType().Name} : {ex.Message})";
                }
            }

            async Task<(long SyncMs, long BgMs, int Rondes)> SegmentAsync(string nom, Action actionSync)
            {
                long layoutsAvant = layoutsCombo, invalAvant = compteurs.Invalidees, structAvant = compteurs.Structures, selAvant = compteurs.SelectionsUia;
                Journal($"VAL08-PIEGE segment {nom} début : GetChildren {SondeGetChildren("avant")}");
                var swSync = Stopwatch.StartNew();
                actionSync();
                swSync.Stop();
                (long renderMs, bool renderOk) = await PompeBorneePiegeAsync(DispatcherPriority.Render, 20000, $"VAL08-PIEGE {nom} Render");
                long bgTotal = 0, rondeMax = 0;
                int rondes = 0, rondesNonTriviales = 0;
                for (int r = 1; r <= 4; r++)
                {
                    (long rondeMs, bool rondeOk) = await PompeBorneePiegeAsync(DispatcherPriority.Background, 20000, $"VAL08-PIEGE {nom} ronde {r}");
                    rondes++;
                    bgTotal += rondeMs;
                    if (rondeMs > rondeMax) rondeMax = rondeMs;
                    if (rondeMs >= 200) rondesNonTriviales++;
                    Journal($"VAL08-PIEGE segment {nom} ronde Background {r} : {rondeMs} ms (terminée={rondeOk}), inval. UIA cumulées +{compteurs.Invalidees - invalAvant}, struct. +{compteurs.Structures - structAvant}");
                    if (rondeMs < 200 || !rondeOk) break;
                    if (bgTotal >= 30000) { Journal($"VAL08-PIEGE segment {nom} : plafond Background de segment 30000 ms atteint, rondes arrêtées"); break; }
                }
                double partRondeMax = bgTotal > 0 ? rondeMax * 100.0 / bgTotal : -1;
                Journal($"VAL08-PIEGE segment {nom} synthèse : pose sync {swSync.ElapsedMilliseconds} ms, Render {renderMs} ms (terminée={renderOk}), Background total {bgTotal} ms en {rondes} ronde(s) dont {rondesNonTriviales} non triviale(s), ronde max {partRondeMax:F0} % du Background, LayoutUpdated combo +{layoutsCombo - layoutsAvant} fenêtre +{layoutsFenetre}, inval. UIA +{compteurs.Invalidees - invalAvant}, sélections UIA +{compteurs.SelectionsUia - selAvant}, struct. UIA +{compteurs.Structures - structAvant}, GetChildren {SondeGetChildren("après")}");
                layoutsFenetre = 0;
                return (swSync.ElapsedMilliseconds, bgTotal, rondesNonTriviales);
            }

            (long syncOuv, long bgOuv, int rondesOuv) = await SegmentAsync("1-ouverture", () => combo.IsDropDownOpen = true);
            if (chronoTotal.ElapsedMilliseconds < 90000)
            {
                ListBox? liste = combo.Template?.FindName("PART_ListBox", combo) as ListBox;
                (long syncScroll, long bgScroll, int rondesScroll) = await SegmentAsync("2-ScrollIntoView-49999", () => liste?.ScrollIntoView(gros[gros.Count - 1]));
                string lecture = rondesOuv >= 3 && bgOuv >= 5000 && rondesScroll >= 3 && bgScroll >= 5000
                    ? "S1 : passes client multiples sur ouverture ET ScrollIntoView ⇒ M1b prouvé sur les deux segments, levier nombre de passes"
                    : syncOuv >= 1000
                        ? "S3 : pose sync d'ouverture coûteuse ⇒ coût librairie synchrone à chercher avant tout levier passes"
                        : "S1 non atteint : lire les rondes par segment (S2 ronde unique dominante ?) avant tout levier";
                Journal($"VAL08-PIEGE lecture pré-enregistrée : {lecture} ; ouverture sync={syncOuv} ms Background={bgOuv} ms rondes non triviales={rondesOuv} ; ScrollIntoView sync={syncScroll} ms Background={bgScroll} ms rondes non triviales={rondesScroll} ; aucune assertion, aucun plafond touché.");
            }
            else
            {
                Journal("VAL08-PIEGE budget 90 s atteint après le segment ouverture : segments suivants non joués (journal-seul, verdict inchangé)");
            }
            if (chronoTotal.ElapsedMilliseconds < 90000)
                await SegmentAsync("3-fermeture", () => combo.IsDropDownOpen = false);
            if (chronoTotal.ElapsedMilliseconds < 90000)
                await SegmentAsync("4-réouverture (contrôle)", () => combo.IsDropDownOpen = true);
        }
        finally
        {
            compteurs.Debrancher();
            try { combo.IsDropDownOpen = false; } catch { }
            try { combo.LayoutUpdated -= surLayoutCombo; } catch { }
            try { if (fenetre != null) fenetre.LayoutUpdated -= surLayoutFenetre; } catch { }
            Zone.Children.Remove(combo);
        }
    }

    /// <summary>
    /// Clôt l'étape en cours (appelé par le runner à la
    /// fin du scénario). DerniereEtape reste lisible pour
    /// les verdicts Crash/Gel/Anomalie.
    /// </summary>
    internal void CloreEtapes()
    {
        if (DerniereEtape.Length == 0 || _etapesCloses) return;
        _etapesCloses = true;
        long maintenant = _chrono.ElapsedMilliseconds;
        _etapes.Add((DerniereEtape, _derniereEtapeMs, maintenant - _derniereEtapeMs, _tempsExcluMs - _excluDebutEtapeMs));
    }

    private bool _etapesCloses;

    /// <summary>
    /// Signale une progression visible (titre de la fenêtre et ligne
    /// de statut du harnais) sans écrire au journal. Les scénarios
    /// longs l'appellent à chaque bloc pour que la fenêtre montre
    /// qu'elle travaille (demande de Samuel, 2026-12-04 : un
    /// scénario de plusieurs minutes ne doit pas avoir l'air gelé).
    /// Sans effet si le harnais n'a pas branché de récepteur.
    /// </summary>
    public void Progression(string message)
    {
        System.Threading.Interlocked.Exchange(
            ref _dernierProgressionMs, _chrono.ElapsedMilliseconds);
        _progression?.Invoke(message);
    }

    /// <summary>Vérifie une attente ; échec = statut Anomalie avec le message.</summary>
    public void Verifier(bool condition, string message)
    {
        if (!condition) throw new AnomalieException(message);
    }

    /// <summary>Vérifie une égalité ; échec = Anomalie « attendu [x], obtenu [y] ».</summary>
    public void VerifierEgal<T>(T attendu, T obtenu, string quoi)
    {
        if (!EqualityComparer<T>.Default.Equals(attendu, obtenu))
            throw new AnomalieException($"{quoi} : attendu [{attendu}], obtenu [{obtenu}]");
    }

    /// <summary>
    /// Pompe le Dispatcher (layout, rendu, événements en
    /// attente). Famine harnais (runs CI 8/9) : la pompe
    /// Background affamée par du travail Normal/Render
    /// perpétuel ne revenait jamais — GEL déclaré à
    /// 45 s, tâche abandonnée vivante dans les
    /// scénarios suivants, stall nettoyage de 20 min
    /// (DEM-02). La pompe est maintenant sensible au
    /// token d'annulation (l'annulation du runner la
    /// libère : la tâche abandonnée se termine au lieu
    /// de vivre en zombie) et journalise des sondes de
    /// priorité toutes les 5 s sans heartbeat (le GEL
    /// du runner se conclut toujours sur l'absence de
    /// progression) : Render/Normal terminées +
    /// Background en attente = famine Background nommée.
    /// </summary>
    // Échantillonneur v7 (it.5, Gel FUZZ-01 journal 34) :
    // le moteur de famine vivait dans le sous-arbre
    // détaché du contrôle retiré (AutoCompleteBoxCustom
    // ci=0) — invisible pour v6 : armement seulement à
    // la famine (arbre fenêtre sans le contrôle retiré)
    // et filtre IsVisible (faux hors arbre). v7 arme
    // dès le début de chaque pompe, retient les
    // éléments armés d'une pompe à l'autre (ensemble
    // persistant du scénario), et échantillonne sans
    // filtre IsVisible (les détachés sont marqués).
    // v8 (it.6, rétention journal 35) : les persistants
    // sont des références FAIBLES — l'ensemble fort v7
    // retenait chaque élément armé entre pompes et
    // fabriquait les fuites VIE-01/04/11/13/16,
    // PERF-10/12 et FUZZ-03 (un sous-arbre détaché qui
    // entretient une famine est nécessairement raciné
    // ailleurs : file LayoutManager, horloges, bindings
    // — la référence faible le voit encore ; un élément
    // raciné par le seul échantillonneur ne peut pas
    // piloter le layout).
    private readonly List<WeakReference<FrameworkElement>> _elementsArmesPersistants = new();

    public async Task PomperAsync()
    {
        Dispatcher dispatcher = Zone.Dispatcher;
        Task pompe = dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background).Task;
        // Discriminant famine (run CI 16 shardé) : les GELs
        // shardés montrent Render/Normal terminées et
        // Background affamée. Compteurs par fenêtre de 5 s :
        // LayoutUpdated (fenêtre + zone) et Rendering
        // distinguent un cycle layout/rendu (compteurs
        // élevés, sonde Input en attente) d'une chaîne
        // d'opérations à priorité Input/DataBind (compteurs
        // bas). Journal direct, sans heartbeat.
        long layouts = 0, rendus = 0;
        bool compteursArmes = false;
        long framesEchantillonnees = 0;
        var compteursElements = new Dictionary<FrameworkElement, long>();
        // v8 : élagage des références mortes, matérialisation
        // forte pour cette pompe seulement.
        _elementsArmesPersistants.RemoveAll(r => !r.TryGetTarget(out _));
        var elementsArmes = new List<FrameworkElement>();
        var armesVus = new HashSet<FrameworkElement>();
        foreach (WeakReference<FrameworkElement> r in _elementsArmesPersistants)
            if (r.TryGetTarget(out FrameworkElement? fe) && armesVus.Add(fe)) elementsArmes.Add(fe);
        foreach (FrameworkElement fe in elementsArmes) compteursElements[fe] = 0;
        // Premier invalideur (lot FUZZ-03 it.2, Gel
        // FUZZ-01 run 31) : à chaque passe échantillonnée,
        // les invalides visibles dont aucun descendant
        // visuel n'est invalide sont les sources
        // d'invalidation (l'invalidation remonte aux
        // ancêtres, la source est la plus profonde).
        // Comptées par élément, journalisées par fenêtre :
        // le moteur du cycle est nommé, pas seulement
        // ses ancêtres.
        var compteursSources = new Dictionary<FrameworkElement, long>();
        var compteursSourcesRendu = new Dictionary<FrameworkElement, long>();
        // v9.4 (journal 43 : files vides à LayoutUpdated
        // par construction — fireLayoutUpdateEvent ne
        // part que sur itération propre, sources
        // ContextLayoutManager.UpdateLayout ; la saleté
        // naît entre passes et se draine dans la passe
        // suivante). Échantillon aux frontières
        // d'opérations Dispatcher : au début de chaque
        // opération, les invalides présents sont ceux
        // créés depuis le dernier drainage (tick
        // d'animation, rendu, automation, bindings,
        // minuteurs).
        var compteursOpStart = new Dictionary<FrameworkElement, long>();
        var compteursFilesOpStart = new Dictionary<FrameworkElement, long>();
        long echantillonsOpStart = 0;
        // v9.5 (journal 44 : résident nommé PART_GlowBorder
        // ×20705 aux frontières pendant VAL-12 ; même
        // résident sur FilePickerCustom/ButtonCustom).
        // Instantané DP des résidents aux frontières :
        // quelle propriété change entre deux frontières
        // (le moteur écrit cette propriété chaque passe).
        var instantanesResidents = new Dictionary<FrameworkElement, string>();
        var changementsResidents = new Dictionary<string, long>();
        string InstantaneResident(FrameworkElement fe)
        {
            try
            {
                string bordure = fe is System.Windows.Controls.Border b
                    ? $"BT={b.BorderThickness} CR={b.CornerRadius} Pad={b.Padding} BG={(b.Background == null ? "null" : b.Background.GetHashCode().ToString())} BB={(b.BorderBrush == null ? "null" : b.BorderBrush.GetHashCode().ToString())} Eff={(fe.Effect == null ? "null" : fe.Effect.GetHashCode().ToString())}"
                    : $"Eff={(fe.Effect == null ? "null" : fe.Effect.GetHashCode().ToString())}";
                string parentInfo = "";
                try
                {
                    if (fe.TemplatedParent is FrameworkElement parent)
                    {
                        object? bgParent = parent is System.Windows.Controls.Control ctrl ? ctrl.Background : null;
                        object? bbParent = parent is System.Windows.Controls.Control ctrl2 ? ctrl2.BorderBrush : null;
                        parentInfo = $" PBG={(bgParent == null ? "null" : bgParent.GetHashCode().ToString())} PBB={(bbParent == null ? "null" : bbParent.GetHashCode().ToString())} PMO={parent.IsMouseOver} PKF={parent.IsKeyboardFocusWithin}";
                    }
                    if (fe is System.Windows.Controls.Border)
                    {
                        var source = DependencyPropertyHelper.GetValueSource(fe, System.Windows.Controls.Border.BackgroundProperty);
                        parentInfo += $" SrcBG={source.BaseValueSource}/{source.IsExpression}";
                    }
                }
                catch { /* parent illisible */ }
                return $"{bordure} W={fe.Width:0.##} H={fe.Height:0.##} M={fe.Margin} Des={fe.DesiredSize.Width:0.##}x{fe.DesiredSize.Height:0.##} Ren={fe.RenderSize.Width:0.##}x{fe.RenderSize.Height:0.##} MV={fe.IsMeasureValid} AV={fe.IsArrangeValid} Vis={fe.Visibility} Op={fe.Opacity:0.##}{parentInfo}";
            }
            catch { return "illisible"; }
        }
        void SuivreResident(FrameworkElement fe)
        {
            string actuel = InstantaneResident(fe);
            if (instantanesResidents.TryGetValue(fe, out string? avant) && avant != actuel)
            {
                // Nommer les propriétés changées (comparaison
                // champ par champ sur la forme sérialisée).
                string[] champsAvant = avant.Split(' ');
                string[] champsActuel = actuel.Split(' ');
                for (int i = 0; i < Math.Min(champsAvant.Length, champsActuel.Length); i++)
                {
                    if (champsAvant[i] != champsActuel[i])
                    {
                        string cle = $"{fe.GetType().Name}{(string.IsNullOrEmpty(fe.Name) ? "" : $"({fe.Name})")} {champsActuel[i].Split('=')[0]}";
                        changementsResidents.TryGetValue(cle, out long n);
                        changementsResidents[cle] = n + 1;
                    }
                }
            }
            instantanesResidents[fe] = actuel;
        }
        long framesRenduEchantillonnees = 0;
        // Échantillonneur v6 (it.4, Gel FUZZ-01 runs
        // 31-33) : v5 échantillonnait seulement en fin
        // de passe (LayoutUpdated) et au rendu — deux
        // moments où le layout vient de se terminer,
        // donc où tout est valide si l'invalidateur agit
        // ENTRE les passes (horloge, binding, BeginInvoke
        // Normal/DataBind) : « aucune source
        // échantillonnée » sur toutes les fenêtres.
        // v6 échantillonne aussi entre les passes, à
        // priorité Normal et DataBind (postées depuis le
        // rendu, coalescées), suit les oscillations de
        // DesiredSize et les SizeChanged par élément, et
        // re-balaie l'arbre à chaque fenêtre (éléments
        // créés après l'armement, racines Popup via
        // PresentationSource.CurrentSources).
        var compteursNormal = new Dictionary<FrameworkElement, long>();
        var compteursDataBind = new Dictionary<FrameworkElement, long>();
        // Échantillonneur v9 (gels famine, journal 37) : les
        // sources v8 sont noyées sous les feuilles Collapsed
        // (badges masqués, mesure jamais valide, aucun rôle
        // moteur). Le moteur invalide entre les frames et
        // est re-mesuré dans la frame : invisible aux
        // échantillons fin-de-passe/rendu/Normal/DataBind.
        // v9 sonde les files LayoutManager à priorité
        // Render (postée depuis le rendu, elle roule avant
        // l'opération de layout de la frame suivante) :
        // les résidents des files mesure/arrange à cet
        // instant sont les éléments invalidés par le tick
        // (horloge, timer, binding) — le moteur est nommé,
        // pas ses ancêtres. Journal seulement.
        var compteursFilesMesure = new Dictionary<FrameworkElement, long>();
        var compteursFilesArrange = new Dictionary<FrameworkElement, long>();
        long sondesFiles = 0;
        bool sondeFilesEnAttente = false;
        static IEnumerable<FrameworkElement> ResidentsFile(object? file)
        {
            var resultats = new List<FrameworkElement>();
            if (file == null) return resultats;
            var typeFile = file.GetType();
            var flags = System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance;
            object? ElementDe(object? entree)
            {
                if (entree == null) return null;
                if (entree is FrameworkElement direct) return direct;
                var t = entree.GetType();
                object? parNom = t.GetProperty("Element", flags)?.GetValue(entree)
                    ?? t.GetField("Element", flags)?.GetValue(entree)
                    ?? t.GetField("_element", flags)?.GetValue(entree);
                if (parNom != null) return parNom;
                // Repli v9.1 : tout champ/propriété de type
                // UIElement de l'entrée (structure interne
                // LayoutQueue.Entry non supposée).
                foreach (var champ in t.GetFields(flags))
                {
                    try
                    {
                        if (champ.GetValue(entree) is FrameworkElement fe) return fe;
                    }
                    catch { /* champ illisible : suivant */ }
                }
                foreach (var prop in t.GetProperties(flags))
                {
                    try
                    {
                        if (prop.GetIndexParameters().Length == 0
                            && prop.GetValue(entree) is FrameworkElement fe) return fe;
                    }
                    catch { /* propriété illisible : suivante */ }
                }
                return null;
            }
            // Champ par remontée de hiérarchie (journal
            // 42 : GetField sur le type dérivé
            // InternalMeasureQueue ne rend pas les champs
            // privés de la base LayoutQueue — même piège
            // que RetirerHandler R-01).
            object? ChampHierarchie(string nom)
            {
                var flagsDeclares = System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.DeclaredOnly;
                for (Type? niveau = typeFile; niveau != null; niveau = niveau.BaseType)
                {
                    var champ = niveau.GetField(nom, flagsDeclares);
                    if (champ != null)
                    {
                        try { return champ.GetValue(file); }
                        catch { return null; }
                    }
                }
                return null;
            }
            try
            {
                if (ChampHierarchie("_items") is System.Collections.IEnumerable items)
                {
                    foreach (object? entree in items)
                        if (ElementDe(entree) is FrameworkElement fe) resultats.Add(fe);
                    return resultats;
                }
                object? noeud = ChampHierarchie("_head");
                int garde = 0;
                while (noeud != null && garde++ < 10000)
                {
                    if (ElementDe(noeud) is FrameworkElement fe) resultats.Add(fe);
                    noeud = noeud.GetType().GetField("Next", flags)?.GetValue(noeud)
                        ?? noeud.GetType().GetProperty("Next", flags)?.GetValue(noeud);
                }
                if (resultats.Count > 0) return resultats;
                if (file is System.Collections.IEnumerable enumerable)
                {
                    foreach (object? entree in enumerable)
                        if (ElementDe(entree) is FrameworkElement fe) resultats.Add(fe);
                }
                if (resultats.Count > 0) return resultats;
                // Repli v9.1 : balayer tous les champs de la
                // file — tout champ énumérable d'entrées ou
                // champ UIElement direct compte.
                var flagsDeclares2 = System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.DeclaredOnly;
                var champsTous = new List<System.Reflection.FieldInfo>();
                for (Type? niveau = typeFile; niveau != null; niveau = niveau.BaseType)
                    champsTous.AddRange(niveau.GetFields(flagsDeclares2));
                foreach (var champ in champsTous)
                {
                    object? valeur;
                    try { valeur = champ.GetValue(file); }
                    catch { continue; }
                    if (valeur is FrameworkElement direct) { resultats.Add(direct); continue; }
                    if (valeur is System.Collections.IEnumerable entrees)
                    {
                        foreach (object? entree in entrees)
                            if (ElementDe(entree) is FrameworkElement fe) resultats.Add(fe);
                    }
                }
            }
            catch { /* Sonde au mieux : journal seulement. */ }
            return resultats;
        }
        string? echecSondeFiles = null;
        object? lmCache = null;
        System.Reflection.FieldInfo? champMesureCache = null;
        System.Reflection.FieldInfo? champArrangeCache = null;
        long sondesIntraPasse = 0;
        long entreesBrutesMesureMax = 0;
        long entreesBrutesArrangeMax = 0;
        static long CompterEntreesBrutes(object? file)
        {
            if (file == null) return -1;
            try
            {
                var flagsDeclares = System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.DeclaredOnly;
                for (Type? niveau = file.GetType(); niveau != null; niveau = niveau.BaseType)
                {
                    var champCount = niveau.GetField("_count", flagsDeclares);
                    if (champCount?.GetValue(file) is int n) return n;
                    var champItems = niveau.GetField("_items", flagsDeclares);
                    if (champItems?.GetValue(file) is System.Array tableau) return tableau.Length;
                }
            }
            catch { /* au mieux */ }
            return -2;
        }
        void SonderFilesLayout(bool intraPasse = false)
        {
            sondesFiles++;
            if (intraPasse) sondesIntraPasse++;
            try
            {
                // Type réel (sources WPF, journal 40 : la
                // sonde v9 visait « System.Windows.Media.
                // LayoutManager », inexistant — 0 sonde sur
                // 373 fenêtres) : System.Windows.
                // ContextLayoutManager, From(Dispatcher)
                // interne statique, champs _measureQueue /
                // _arrangeQueue.
                if (lmCache == null)
                {
                    var typeLM = typeof(System.Windows.Media.Visual).Assembly
                        .GetType("System.Windows.ContextLayoutManager");
                    var methodeFrom = typeLM?.GetMethod("From",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                    lmCache = methodeFrom?.Invoke(null, new object[] { dispatcher });
                    if (lmCache == null || typeLM == null)
                    {
                        echecSondeFiles ??= $"type={typeLM?.FullName ?? "null"} from={(methodeFrom == null ? "null" : "ok")} lm={(lmCache == null ? "null" : "ok")}";
                        return;
                    }
                    var flagsInit = System.Reflection.BindingFlags.NonPublic
                        | System.Reflection.BindingFlags.Instance;
                    champMesureCache = typeLM.GetField("_measureQueue", flagsInit);
                    champArrangeCache = typeLM.GetField("_arrangeQueue", flagsInit);
                }
                object? lm = lmCache;
                var flags = System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Instance;
                object? fileMesure = champMesureCache?.GetValue(lm);
                entreesBrutesMesureMax = Math.Max(entreesBrutesMesureMax, CompterEntreesBrutes(fileMesure));
                foreach (FrameworkElement fe in ResidentsFile(fileMesure))
                {
                    compteursFilesMesure.TryGetValue(fe, out long n);
                    compteursFilesMesure[fe] = n + 1;
                }
                object? fileArrange = champArrangeCache?.GetValue(lm);
                entreesBrutesArrangeMax = Math.Max(entreesBrutesArrangeMax, CompterEntreesBrutes(fileArrange));
                foreach (FrameworkElement fe in ResidentsFile(fileArrange))
                {
                    compteursFilesArrange.TryGetValue(fe, out long n);
                    compteursFilesArrange[fe] = n + 1;
                }
            }
            catch { /* Sonde au mieux. */ }
        }
        long echantillonsNormal = 0, echantillonsDataBind = 0;
        var oscillations = new Dictionary<FrameworkElement, (double W, double H, long Changements, long Bascules, int SensW, int SensH)>();
        var compteursSizeChanged = new Dictionary<FrameworkElement, long>();
        var abonnesSizeChanged = new HashSet<FrameworkElement>();
        bool echantillonNormalEnAttente = false, echantillonDataBindEnAttente = false;
        bool pompeTerminee = false;
        long framesDepuisEchantillon = 0;
        void SurSizeChanged(object? sender, SizeChangedEventArgs e)
        {
            if (sender is FrameworkElement fe)
            {
                compteursSizeChanged.TryGetValue(fe, out long n);
                compteursSizeChanged[fe] = n + 1;
            }
        }
        void MemoriserArmesFaibles(List<FrameworkElement> armes, HashSet<FrameworkElement> vus)
        {
            foreach (FrameworkElement fe in armes)
                if (vus.Add(fe)) _elementsArmesPersistants.Add(new WeakReference<FrameworkElement>(fe));
        }
        void SuivreOscillations()
        {
            foreach (FrameworkElement fe in elementsArmes)
            {
                double w, h;
                try { w = fe.DesiredSize.Width; h = fe.DesiredSize.Height; }
                catch { continue; }
                if (!oscillations.TryGetValue(fe, out var etat))
                {
                    oscillations[fe] = (w, h, 0, 0, 0, 0);
                    continue;
                }
                int sensW = Math.Sign(w - etat.W), sensH = Math.Sign(h - etat.H);
                long bascules = etat.Bascules
                    + (sensW != 0 && etat.SensW != 0 && sensW != etat.SensW ? 1 : 0)
                    + (sensH != 0 && etat.SensH != 0 && sensH != etat.SensH ? 1 : 0);
                long changements = etat.Changements + (sensW != 0 || sensH != 0 ? 1 : 0);
                oscillations[fe] = (w, h, changements, bascules,
                    sensW != 0 ? sensW : etat.SensW, sensH != 0 ? sensH : etat.SensH);
            }
        }
        string InstantaneDP(FrameworkElement fe)
        {
            try
            {
                return $"{fe.GetType().Name}{(string.IsNullOrEmpty(fe.Name) ? "" : $"({fe.Name})")} Desired={fe.DesiredSize.Width:0.##}x{fe.DesiredSize.Height:0.##} Render={fe.RenderSize.Width:0.##}x{fe.RenderSize.Height:0.##} W={fe.Width:0.##} H={fe.Height:0.##} MinW={fe.MinWidth:0.##} MaxW={fe.MaxWidth:0.##} mesureValide={fe.IsMeasureValid} arrangeValide={fe.IsArrangeValid} ← {ChaineParents(fe)}";
            }
            catch { return $"{fe.GetType().Name} (instantané illisible)"; }
        }
        void CompterSources(List<FrameworkElement> invalides, Dictionary<FrameworkElement, long> compteurs)
        {
            if (invalides.Count == 0) return;
            var avecDescendantInvalide = new HashSet<FrameworkElement>();
            foreach (FrameworkElement fe in invalides)
            {
                DependencyObject? parent = System.Windows.Media.VisualTreeHelper.GetParent(fe);
                while (parent is FrameworkElement pf)
                {
                    if (!avecDescendantInvalide.Add(pf)) break;
                    parent = System.Windows.Media.VisualTreeHelper.GetParent(pf);
                }
            }
            foreach (FrameworkElement fe in invalides)
            {
                if (!avecDescendantInvalide.Contains(fe))
                {
                    compteurs.TryGetValue(fe, out long n);
                    compteurs[fe] = n + 1;
                }
            }
        }
        List<FrameworkElement> InvalidesVisibles()
        {
            var invalides = new List<FrameworkElement>();
            foreach (FrameworkElement fe in elementsArmes)
            {
                // v7 : aucun filtre IsVisible/Visibility —
                // un sous-arbre détaché peut boucler le
                // layout du Dispatcher (file LayoutManager
                // par Dispatcher) tout en étant invisible.
                try
                {
                    if (!fe.IsMeasureValid || !fe.IsArrangeValid)
                        invalides.Add(fe);
                }
                catch { /* élément illisible : ignoré */ }
            }
            return invalides;
        }
        bool reabonneFinChaine = false;
        EventHandler surLayout = null!;
        surLayout = (_, _) =>
        {
            layouts++;
            // v9.2 (journal 41 : sondes Render > 0 mais
            // files vides — la sonde Render roule après
            // la passe qui a drainé les files ; le moteur
            // salit pendant la passe même). Sonde
            // synchrone intra-passe : LayoutUpdated part
            // dans la boucle UpdateLayout, après les
            // boucles mesure/arrange de l'itération et
            // avant la réévaluation de saleté. Réabonnement
            // unique en fin de chaîne _layoutEvents pour
            // passer après les handlers librairie abonnés
            // pendant l'application du template : les
            // files contiennent alors la saleté qu'ils
            // viennent de créer.
            if (!reabonneFinChaine)
            {
                reabonneFinChaine = true;
                try
                {
                    Zone.LayoutUpdated -= surLayout;
                    Zone.LayoutUpdated += surLayout;
                    Window? fenetreReab = Window.GetWindow(Zone);
                    if (fenetreReab != null)
                    {
                        fenetreReab.LayoutUpdated -= surLayout;
                        fenetreReab.LayoutUpdated += surLayout;
                    }
                }
                catch { /* réabonnement au mieux */ }
            }
            SonderFilesLayout(intraPasse: true);
            // Échantillon d'invalides en fin de passe
            // (v4) : LayoutUpdated de la fenêtre part
            // après la passe de layout, avant le rendu.
            // Un élément invalidé pendant la passe ou
            // par un handler LayoutUpdated y est encore
            // invalide ; un élément invalidé entre les
            // passes (horloge d'animation, minuteur,
            // binding) y est valide — l'échantillon
            // discrimine les deux familles. 1 passe
            // sur 25, éléments visibles seulement.
            if (compteursArmes)
            {
                // Chaque passe (v5) : les invalides
                // transitoires intra-frame (invalidés puis
                // re-mesurés dans la même frame) échappaient
                // à l'échantillon 1/25 (0 source au run 32).
                framesEchantillonnees++;
                List<FrameworkElement> invalides = InvalidesVisibles();
                foreach (FrameworkElement fe in invalides)
                {
                    compteursElements.TryGetValue(fe, out long n);
                    compteursElements[fe] = n + 1;
                }
                CompterSources(invalides, compteursSources);
                SuivreOscillations();
            }
        };
        EventHandler surRendu = (_, _) =>
        {
            rendus++;
            // Échantillon au rendu : invalides présents
            // après la passe de layout, avant le rendu —
            // invalidés entre les passes (horloge
            // d'animation, minuteur, binding).
            if (compteursArmes)
            {
                framesRenduEchantillonnees++;
                CompterSources(InvalidesVisibles(), compteursSourcesRendu);
                // v6 : échantillons entre passes à Normal
                // et DataBind (1 frame sur 4, coalescés) —
                // un invalideur qui agit entre les passes
                // y est visible, contrairement aux
                // échantillons fin-de-passe/rendu.
                if (++framesDepuisEchantillon >= 4)
                {
                    framesDepuisEchantillon = 0;
                    if (!echantillonNormalEnAttente)
                    {
                        echantillonNormalEnAttente = true;
                        dispatcher.BeginInvoke(new Action(() =>
                        {
                            echantillonNormalEnAttente = false;
                            if (pompeTerminee) return;
                            echantillonsNormal++;
                            CompterSources(InvalidesVisibles(), compteursNormal);
                            SuivreOscillations();
                        }), DispatcherPriority.Normal);
                    }
                    if (!echantillonDataBindEnAttente)
                    {
                        echantillonDataBindEnAttente = true;
                        dispatcher.BeginInvoke(new Action(() =>
                        {
                            echantillonDataBindEnAttente = false;
                            if (pompeTerminee) return;
                            echantillonsDataBind++;
                            CompterSources(InvalidesVisibles(), compteursDataBind);
                        }), DispatcherPriority.DataBind);
                    }
                    // v9 : sonde des files LayoutManager à
                    // Render — roule avant l'opération de
                    // layout de la frame suivante, donc voit
                    // les éléments invalidés par le tick.
                    if (!sondeFilesEnAttente)
                    {
                        sondeFilesEnAttente = true;
                        dispatcher.BeginInvoke(new Action(() =>
                        {
                            sondeFilesEnAttente = false;
                            if (pompeTerminee) return;
                            SonderFilesLayout();
                        }), DispatcherPriority.Render);
                    }
                }
            }
        };
        Window? fenetre = Window.GetWindow(Zone);
        Zone.LayoutUpdated += surLayout;
        if (fenetre != null) fenetre.LayoutUpdated += surLayout;
        System.Windows.Media.CompositionTarget.Rendering += surRendu;
        System.Windows.Threading.DispatcherHookEventHandler surOperation = (_, _) =>
        {
            if (!compteursArmes || pompeTerminee) return;
            echantillonsOpStart++;
            CompterSources(InvalidesVisibles(), compteursOpStart);
            try
            {
                if (lmCache != null)
                {
                    foreach (FrameworkElement fe in ResidentsFile(champMesureCache?.GetValue(lmCache)))
                    {
                        compteursFilesOpStart.TryGetValue(fe, out long n);
                        compteursFilesOpStart[fe] = n + 1;
                        SuivreResident(fe);
                    }
                    foreach (FrameworkElement fe in ResidentsFile(champArrangeCache?.GetValue(lmCache)))
                    {
                        compteursFilesOpStart.TryGetValue(fe, out long n);
                        compteursFilesOpStart[fe] = n + 1;
                        SuivreResident(fe);
                    }
                }
            }
            catch { /* sonde au mieux */ }
        };
        dispatcher.Hooks.OperationStarted += surOperation;
        // v7 : armement immédiat (le contrôle de la pompe
        // est encore dans l'arbre ou vient d'en sortir ;
        // l'ensemble persistant retient son sous-arbre).
        compteursArmes = true;
        ArmerCompteursElements(fenetre ?? (DependencyObject)Zone, compteursElements, elementsArmes);
        MemoriserArmesFaibles(elementsArmes, armesVus);
        foreach (FrameworkElement fe in elementsArmes)
            if (abonnesSizeChanged.Add(fe)) fe.SizeChanged += SurSizeChanged;
        try
        {
            while (true)
            {
                long layoutsDebut = layouts, rendusDebut = rendus;
                Task delai = Task.Delay(5000, Annulation);
                Task fini = await Task.WhenAny(pompe, delai);
                if (fini == pompe) break;
                if (Annulation.IsCancellationRequested)
                {
                    _journal("🧟 pompe Background libérée par annulation (tâche abandonnée terminée proprement)");
                    return;
                }
                bool renderOk = await SondePrioriteAsync(dispatcher, DispatcherPriority.Render);
                bool normalOk = await SondePrioriteAsync(dispatcher, DispatcherPriority.Normal);
                bool dataBindOk = await SondePrioriteAsync(dispatcher, DispatcherPriority.DataBind);
                bool inputOk = await SondePrioriteAsync(dispatcher, DispatcherPriority.Input);
                _journal($"⏳ pompe Background en attente >5 s (étape « {DerniereEtape} ») : sonde Render={(renderOk ? "terminée" : "en attente")}, Normal={(normalOk ? "terminée" : "en attente")}, DataBind={(dataBindOk ? "terminée" : "en attente")}, Input={(inputOk ? "terminée" : "en attente")} ; LayoutUpdated +{layouts - layoutsDebut}, Rendering +{rendus - rendusDebut} sur la fenêtre ; {SnapshotFocusCapture()}");
                // Discriminant v2 (run 18) : compteurs élevés
                // partout (LayoutUpdated +4k..+105k/5 s,
                // Rendering ~moitié) = cycle layout/rendu
                // prouvé, mais l'élément qui invalide reste
                // inconnu. À la première fenêtre de famine,
                // compteurs LayoutUpdated par élément sur
                // tout l'arbre visuel de la fenêtre (popups
                // inclus) ; chaque fenêtre suivante nomme
                // les 5 éléments les plus actifs avec leur
                // taille — l'élément en cycle domine.
                if (!compteursArmes)
                {
                    compteursArmes = true;
                    ArmerCompteursElements(fenetre ?? (DependencyObject)Zone, compteursElements, elementsArmes);
                    MemoriserArmesFaibles(elementsArmes, armesVus);
                    foreach (FrameworkElement fe in elementsArmes)
                        if (abonnesSizeChanged.Add(fe)) fe.SizeChanged += SurSizeChanged;
                    _journal($"    🔎 échantillon d'invalides par frame armé sur {elementsArmes.Count} élément(s) ; fenêtre {fenetre?.ActualWidth:0}x{fenetre?.ActualHeight:0}, zone {Zone.ActualWidth:0}x{Zone.ActualHeight:0}, enfants zone : {string.Join(", ", Zone.Children.OfType<FrameworkElement>().Select(e => e.GetType().Name))}");
                }
                else
                {
                    // v6 : re-balayage par fenêtre — les
                    // éléments créés après l'armement
                    // (conteneurs réalisés pendant le cycle,
                    // racines Popup) entrent dans l'échantillon.
                    ArmerCompteursElements(fenetre ?? (DependencyObject)Zone, compteursElements, elementsArmes);
                    MemoriserArmesFaibles(elementsArmes, armesVus);
                    foreach (FrameworkElement fe in elementsArmes)
                        if (abonnesSizeChanged.Add(fe)) fe.SizeChanged += SurSizeChanged;
                    // Discriminant v4 (run 20) : aucune
                    // oscillation DesiredSize/SizeChanged
                    // (top +1 = scrollbar du journal qui
                    // grandit), et l'échantillon d'invalides
                    // instantané est noyé sous les éléments
                    // Collapsed (badges masqués). Échantillon
                    // par frame (handler Rendering, 1 frame
                    // sur 25) : éléments visibles
                    // measure/arrange-invalides comptés par
                    // élément sur toute la fenêtre — la cible
                    // d'invalidation du cycle est invalide à
                    // presque chaque frame.
                    var top = compteursElements.OrderByDescending(kv => kv.Value).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} invalide fin-de-passe {kv.Value}/{framesEchantillonnees} [{kv.Key.ActualWidth:0}x{kv.Key.ActualHeight:0}] ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 invalides fin-de-passe (top 8, {framesEchantillonnees} passes échantillonnées) : {string.Join(" ; ", top)} ; fenêtre {fenetre?.ActualWidth:0}x{fenetre?.ActualHeight:0}, zone {Zone.ActualWidth:0}x{Zone.ActualHeight:0}");
                    var sources = compteursSources.OrderByDescending(kv => kv.Value).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} source ×{kv.Value} [{kv.Key.ActualWidth:0}x{kv.Key.ActualHeight:0}] ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 premier invalideur (sources les plus profondes, top 8) : {(compteursSources.Count == 0 ? "aucune source échantillonnée" : string.Join(" ; ", sources))}");
                    var sourcesRendu = compteursSourcesRendu.OrderByDescending(kv => kv.Value).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} source ×{kv.Value} [{kv.Key.ActualWidth:0}x{kv.Key.ActualHeight:0}] ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 invalideurs au rendu ({framesRenduEchantillonnees} frames, top 8) : {(compteursSourcesRendu.Count == 0 ? "aucune source au rendu" : string.Join(" ; ", sourcesRendu))}");
                    var sourcesNormal = compteursNormal.OrderByDescending(kv => kv.Value).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} source ×{kv.Value} [{kv.Key.ActualWidth:0}x{kv.Key.ActualHeight:0}] ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 invalideurs entre passes Normal ({echantillonsNormal} échantillons, top 8) : {(compteursNormal.Count == 0 ? "aucune source entre passes Normal" : string.Join(" ; ", sourcesNormal))}");
                    _journal($"    🔎 éléments armés : {elementsArmes.Count} (dont {elementsArmes.Count(fe => PresentationSource.FromVisual(fe) == null)} détaché(s))");
                    if (compteursNormal.Count > 0)
                        _journal($"    🔎 instantané DP première source Normal : {InstantaneDP(compteursNormal.OrderByDescending(kv => kv.Value).First().Key)}");
                    var sourcesDataBind = compteursDataBind.OrderByDescending(kv => kv.Value).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} source ×{kv.Value} [{kv.Key.ActualWidth:0}x{kv.Key.ActualHeight:0}] ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 invalideurs entre passes DataBind ({echantillonsDataBind} échantillons, top 8) : {(compteursDataBind.Count == 0 ? "aucune source entre passes DataBind" : string.Join(" ; ", sourcesDataBind))}");
                    var filesM = compteursFilesMesure.OrderByDescending(kv => kv.Value).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} file-mesure ×{kv.Value} [{kv.Key.ActualWidth:0}x{kv.Key.ActualHeight:0}] ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 résidents file mesure au rendu ({sondesFiles} sondes dont {sondesIntraPasse} intra-passe, entrées brutes max mesure={entreesBrutesMesureMax} arrange={entreesBrutesArrangeMax}{(echecSondeFiles == null ? "" : $", échec sonde : {echecSondeFiles}")}, top 8) : {(compteursFilesMesure.Count == 0 ? "file mesure vide au rendu" : string.Join(" ; ", filesM))}");
                    var filesA = compteursFilesArrange.OrderByDescending(kv => kv.Value).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} file-arrange ×{kv.Value} [{kv.Key.ActualWidth:0}x{kv.Key.ActualHeight:0}] ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 résidents file arrange au rendu ({sondesFiles} sondes, top 8) : {(compteursFilesArrange.Count == 0 ? "file arrange vide au rendu" : string.Join(" ; ", filesA))}");
                    var sourcesOp = compteursOpStart.OrderByDescending(kv => kv.Value).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} source ×{kv.Value} [{kv.Key.ActualWidth:0}x{kv.Key.ActualHeight:0}] ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 invalideurs aux frontières d'opérations ({echantillonsOpStart} opérations, top 8) : {(compteursOpStart.Count == 0 ? "aucune source aux frontières" : string.Join(" ; ", sourcesOp))}");
                    var filesOp = compteursFilesOpStart.OrderByDescending(kv => kv.Value).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} file ×{kv.Value} [{kv.Key.ActualWidth:0}x{kv.Key.ActualHeight:0}] ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 résidents files aux frontières d'opérations (top 8) : {(compteursFilesOpStart.Count == 0 ? "files vides aux frontières" : string.Join(" ; ", filesOp))}");
                    var changementsTop = changementsResidents.OrderByDescending(kv => kv.Value).Take(10)
                        .Select(kv => $"{kv.Key} ×{kv.Value}");
                    _journal($"    🔎 propriétés changées des résidents aux frontières (top 10) : {(changementsResidents.Count == 0 ? "aucun changement DP échantillonné" : string.Join(" ; ", changementsTop))}");
                    var residentTop = compteursFilesOpStart.OrderByDescending(kv => kv.Value).FirstOrDefault().Key;
                    if (residentTop != null)
                        _journal($"    🔎 instantané premier résident : {InstantaneResident(residentTop)} ← {ChaineParents(residentTop)}");
                    var oscTop = oscillations.Where(kv => kv.Value.Changements > 0).OrderByDescending(kv => kv.Value.Bascules).ThenByDescending(kv => kv.Value.Changements).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} Desired {kv.Value.W:0.##}x{kv.Value.H:0.##} changements ×{kv.Value.Changements} bascules ×{kv.Value.Bascules} ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 oscillations DesiredSize (top 8) : {(oscillations.Any(kv => kv.Value.Changements > 0) ? string.Join(" ; ", oscTop) : "aucune oscillation DesiredSize")}");
                    var scTop = compteursSizeChanged.OrderByDescending(kv => kv.Value).Take(8)
                        .Select(kv => $"{kv.Key.GetType().Name}{(string.IsNullOrEmpty(kv.Key.Name) ? "" : $"({kv.Key.Name})")} SizeChanged ×{kv.Value} [{kv.Key.ActualWidth:0}x{kv.Key.ActualHeight:0}] ← {ChaineParents(kv.Key)}");
                    _journal($"    🔎 SizeChanged par élément (top 8) : {(compteursSizeChanged.Count == 0 ? "aucun SizeChanged" : string.Join(" ; ", scTop))}");
                    foreach (var cle in compteursElements.Keys.ToList()) compteursElements[cle] = 0;
                    compteursSources.Clear();
                    compteursSourcesRendu.Clear();
                    compteursNormal.Clear();
                    compteursDataBind.Clear();
                    compteursFilesMesure.Clear();
                    compteursFilesArrange.Clear();
                    compteursOpStart.Clear();
                    compteursFilesOpStart.Clear();
                    changementsResidents.Clear();
                    instantanesResidents.Clear();
                    echantillonsOpStart = 0;
                    sondesFiles = 0;
                    compteursSizeChanged.Clear();
                    foreach (var cle in oscillations.Keys.ToList())
                    {
                        var etat = oscillations[cle];
                        oscillations[cle] = (etat.W, etat.H, 0, 0, etat.SensW, etat.SensH);
                    }
                    echantillonsNormal = 0;
                    echantillonsDataBind = 0;
                    framesEchantillonnees = 0;
                    framesRenduEchantillonnees = 0;
                }
            }
        }
        finally
        {
            pompeTerminee = true;
            dispatcher.Hooks.OperationStarted -= surOperation;
            Zone.LayoutUpdated -= surLayout;
            if (fenetre != null) fenetre.LayoutUpdated -= surLayout;
            System.Windows.Media.CompositionTarget.Rendering -= surRendu;
            foreach (FrameworkElement fe in abonnesSizeChanged) fe.SizeChanged -= SurSizeChanged;
            // Aucun abonnement par élément en v4 : le
            // handler Rendering global est retiré ci-dessus.
            // v8 : aucune rétention forte ne survit à la
            // pompe (dictionnaires vidés explicitement,
            // sans dépendre de la collecte de la machine
            // à états async).
            compteursElements.Clear();
            compteursSources.Clear();
            compteursSourcesRendu.Clear();
            compteursNormal.Clear();
            compteursDataBind.Clear();
            compteursFilesMesure.Clear();
            compteursFilesArrange.Clear();
            compteursOpStart.Clear();
            compteursFilesOpStart.Clear();
            changementsResidents.Clear();
            instantanesResidents.Clear();
            oscillations.Clear();
            compteursSizeChanged.Clear();
            abonnesSizeChanged.Clear();
            elementsArmes.Clear();
            armesVus.Clear();
        }
        await Task.Yield();
    }

    // Collecte les éléments de l'arbre visuel (plafond
    // 1200, enfants de Popup inclus) pour l'échantillon
    // d'invalides par frame du discriminant v4.
    private static void ArmerCompteursElements(DependencyObject racine,
        Dictionary<FrameworkElement, long> compteurs,
        List<FrameworkElement> elements)
    {
        try
        {
            var pile = new Stack<DependencyObject>();
            pile.Push(racine);
            // v6 : racines des fenêtres Popup (HwndSource
            // séparées, hors arbre de la fenêtre) — un
            // moteur de cycle dans un popup orphelin
            // échappait à l'échantillon v5.
            try
            {
                foreach (PresentationSource source in PresentationSource.CurrentSources)
                {
                    if (source.RootVisual is DependencyObject racinePopup
                        && !ReferenceEquals(racinePopup, racine))
                        pile.Push(racinePopup);
                }
            }
            catch { /* Racines popup au mieux. */ }
            while (pile.Count > 0 && elements.Count < 2500)
            {
                DependencyObject courant = pile.Pop();
                if (courant is FrameworkElement fe && !compteurs.ContainsKey(fe))
                {
                    compteurs[fe] = 0;
                    elements.Add(fe);
                }
                if (courant is System.Windows.Controls.Primitives.Popup popup && popup.Child != null)
                    pile.Push(popup.Child);
                int enfants = System.Windows.Media.VisualTreeHelper.GetChildrenCount(courant);
                for (int i = 0; i < enfants; i++)
                    pile.Push(System.Windows.Media.VisualTreeHelper.GetChild(courant, i));
            }
        }
        catch { /* Piège au mieux : les compteurs globaux restent. */ }
    }

    // Chaîne de parents visuels (4 niveaux) pour situer
    // l'élément invalide dans l'arbre.
    private static string ChaineParents(FrameworkElement element)
    {
        try
        {
            var noms = new List<string>();
            DependencyObject? courant = System.Windows.Media.VisualTreeHelper.GetParent(element);
            while (courant != null && noms.Count < 4)
            {
                noms.Add(courant.GetType().Name);
                courant = System.Windows.Media.VisualTreeHelper.GetParent(courant);
            }
            return string.Join(" ← ", noms);
        }
        catch { return "?"; }
    }

    private static async Task<bool> SondePrioriteAsync(Dispatcher dispatcher, DispatcherPriority priorite)
    {
        Task sonde = dispatcher.InvokeAsync(() => { }, priorite).Task;
        return await Task.WhenAny(sonde, Task.Delay(2000)) == sonde;
    }

    /// <summary>
    /// Instantané focus/capture à la famine (run CI 16) :
    /// plusieurs GELs shardés partent juste après l'ouverture
    /// d'un popup avec capture souris (UIA-07 : Popup ouvert,
    /// Mouse.Captured=ComboBoxCustom). Nommer l'élément
    /// focalisé et l'élément capturé à chaque fenêtre de
    /// famine discrimine « popup/capture laissé ouvert »
    /// contre « cycle layout/rendu » (compteurs) et
    /// « chaîne d'opérations » (sondes DataBind/Input).
    /// Journal seulement, jamais d'exception : un piège ne
    /// doit pas devenir le bug qu'il observe.
    /// </summary>
    private static string SnapshotFocusCapture()
    {
        try
        {
            string focus = Keyboard.FocusedElement?.GetType().Name ?? "null";
            string capture = Mouse.Captured?.GetType().Name ?? "null";
            return $"FocusedElement={focus}, Mouse.Captured={capture}";
        }
        catch (Exception ex)
        {
            return $"snapshot focus/capture indisponible ({ex.GetType().Name})";
        }
    }

    /// <summary>
    /// Réactive la fenêtre du harnais puis pompe (HORM-19/
    /// MAX-03/HORM-09, run 87032df) : un vol de focus
    /// (VS, clic ailleurs, machine en difficulté) désactive
    /// la fenêtre pendant les pompes — capture relâchée et
    /// Focus() sans effet clavier, les popups se ferment
    /// légitimement (parité native). Les scénarios popups
    /// réessaient une fois après réactivation avant de
    /// conclure à un défaut de librairie ; l'échec après
    /// réessai reste une anomalie pleine.
    /// </summary>
    public async Task ReactiverFenetreAsync()
    {
        Window.GetWindow(Zone)?.Activate();
        await PomperAsync();
    }

    /// <summary>Attend puis pompe le Dispatcher.</summary>
    public async Task AttendreAsync(int millisecondes)
    {
        await Task.Delay(millisecondes, Annulation);
        await PomperAsync();
    }

    // Mesures de segment (plafonds absolus 2026-12-07) :
    // chaque Chronometrer/ChronometrerAsync enregistre
    // (nom, durée) — le runner évalue les GardesSegments
    // du scénario sur ces mesures (et les étapes) : un
    // segment au-delà de son plafond rend le scénario
    // Lent nommé par segment, même sous le plafond total.
    private readonly List<(string Nom, long DureeMs)> _mesures = new();

    /// <summary>Mesures de segment enregistrées (nom, durée), pour les gardes de segment du runner.</summary>
    public IReadOnlyList<(string Nom, long DureeMs)> Mesures => _mesures;

    // Temps journal-seul exclu de la durée jugée (lot 125,
    // 2026-12-09) : un témoin natif ou un piège discriminant
    // embarqué dans un scénario coûte du temps réel qui
    // n'est pas le coût du scénario — le runner soustrait
    // ce temps mesuré de la durée comparée au plafond
    // absolu, et journalise les deux (brute et jugée).
    // Aucun scénario ne peut exclure son propre coût : les
    // appels nomment un bloc journal-seul (témoin/piège)
    // et la ligne de journal rend l'exclusion visible.
    private long _tempsExcluMs;

    /// <summary>Temps journal-seul cumulé exclu de la durée jugée par le runner.</summary>
    public long TempsExcluMs => _tempsExcluMs;

    /// <summary>Exclut le temps mesuré d'un bloc journal-seul (témoin/piège) de la durée jugée.</summary>
    public void ExclureTempsJournalSeul(long dureeMs, string nom)
    {
        if (dureeMs <= 0) return;
        _tempsExcluMs += dureeMs;
        Journal($"⏱ temps journal-seul exclu de la durée jugée : {dureeMs} ms ({nom}) ; total exclu {_tempsExcluMs} ms");
    }

    /// <summary>Chronomètre une action synchrone et journalise la durée.</summary>
    public long Chronometrer(string nom, Action action)
    {
        var sw = Stopwatch.StartNew();
        action();
        sw.Stop();
        _mesures.Add((nom, sw.ElapsedMilliseconds));
        Journal($"⏱ {nom} : {sw.ElapsedMilliseconds} ms");
        return sw.ElapsedMilliseconds;
    }

    /// <summary>Chronomètre une action asynchrone et journalise la durée.</summary>
    public async Task<long> ChronometrerAsync(string nom, Func<Task> action)
    {
        var sw = Stopwatch.StartNew();
        await action();
        sw.Stop();
        _mesures.Add((nom, sw.ElapsedMilliseconds));
        Journal($"⏱ {nom} : {sw.ElapsedMilliseconds} ms");
        return sw.ElapsedMilliseconds;
    }

    /// <summary>Mémoire GC actuelle (octets), sans forcer de collecte.</summary>
    public long Memoire() => GC.GetTotalMemory(false);

    /// <summary>Mémoire GC après collecte forcée (mesure de fuite).</summary>
    public long MemoireApresCollecte()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        return GC.GetTotalMemory(true);
    }

    /// <summary>
    /// Force les cycles de nettoyage du cadre de liaison WPF
    /// avant un comptage de fuite (VIE-01/MAX-07, 2026-12-05).
    ///
    /// Ce que les sources WPF prouvent (ViewManager.cs,
    /// CleanupHelper.cs, DataBindEngine.cs, ItemCollection.cs,
    /// WeakEventManager.cs) : ViewManager garde la ViewTable
    /// des collections non-INCC en référence forte
    /// (_inactiveViewTables, expiration InactivityThreshold =
    /// 2 purges), mais la vue ne retient PAS le contrôle :
    /// ItemCollection écoute la vue par les managers faibles
    /// (CurrentChanged/PropertyChangedEventManager, cible en
    /// WeakReference) et la vue écoute la collection par
    /// CollectionChangedEventManager (faible aussi). ViewManager
    /// retient donc collections et vues, jamais les pages —
    /// la théorie « ViewManager retient la page » est réfutée
    /// par les sources ET par le run 507d5b1 (variante INCC,
    /// exemptée des tables inactives, retentrice elle aussi ;
    /// nettoyage forcé expirant ~1 page par appel, pas
    /// l'expiration 2→0 d'un coup).
    ///
    /// Reste une rétention bornée du chemin ItemsControl
    /// (dernières pages/fenêtre, expiration graduelle sur les
    /// cycles GC + tick ContextIdle + pompes) dont le
    /// détenteur exact n'est pas nommé par le code : audits
    /// complets des += de ComboBox/ListBox/Segmented/Search/
    /// AutoComplete/TagBox et helpers (abonnements INCC liés
    /// à l'arbre, désabonnement Unloaded symétrique vérifié
    /// ligne par ligne, ThemeChanged équilibré, suivi popup
    /// fermé hors ouverture, caches statiques sans élément,
    /// timers gardés) — aucun abonnement fort vers un objet
    /// enraciné. La discrimination rétention bornée vs vraie
    /// fuite se fait donc par le comportement : répéter les
    /// cycles jusqu'à stabilité (ForcerNettoyageJusquaStableAsync)
    /// — la rétention bornée expire à 0, une vraie fuite
    /// plafonne > 0 ; les variantes natives de la bissection
    /// VIE-01 (ListBox/ComboBox du cadre, mêmes sources)
    /// tranchent la parité native.
    ///
    /// Chaque ronde : (1) enregistre une collection factice
    /// neuve (ListBox + List neuve affichée puis retirée) pour
    /// réarmer ScheduleCleanup, (2) force un GC (déclenche le
    /// GCDetector), (3) pompe à ContextIdle + attend 450 ms
    /// pour laisser le tick de nettoyage partir.
    /// </summary>
    public async Task ForcerNettoyageCadreAsync()
    {
        for (int ronde = 0; ronde < 3; ronde++)
        {
            var factice = new ListBox { ItemsSource = new List<string> { "nettoyage" } };
            Zone.Children.Add(factice);
            await PomperAsync();
            Zone.Children.Remove(factice);
            factice = null!;
            await PomperAsync();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Zone.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
            await AttendreAsync(450);
        }
    }

    /// <summary>
    /// Répète ForcerNettoyageCadreAsync + collecte jusqu'à
    /// stabilité du comptage (triage run 507d5b1, VIE-01/
    /// VIE-16/MAX-07) : la rétention bornée du cadre expire
    /// graduellement (~1 page par appel mesurée au journal
    /// 507d5b1 ; bissection run 0f2d321 : progrès à chaque
    /// ronde, ex. 12 -> 8 -> 0), une vraie fuite plafonne.
    /// Arrêt à 0, ou après TROIS rondes consécutives sans
    /// progrès avec un minimum de QUATRE rondes avant de
    /// conclure (plateau = signature de fuite), ou à
    /// maxRondes. Correctif de mesure push 137
    /// (2026-12-09, décision Samuel) : l'ancien plateau sur
    /// 2 rondes est réfuté par la bissection locale VIE-01
    /// (rondes 5, 5, 0 — deux rondes sans progrès puis
    /// libération à la 3e) et par VIE-16 (survivant expiré
    /// à la ronde 2 le matin, pas avant l'arrêt
    /// l'après-midi) : la mesure arrêtait trop tôt, avant
    /// l'expiration bornée du cadre. Une vraie fuite
    /// plafonne > 0 à toutes les rondes, rondes 3-5
    /// incluses : elle échoue toujours, l'assertion
    /// 0 vivant après stabilisation est inchangée.
    /// Piège combiné (push 136, journal-seul) : à partir
    /// de la ronde 3, chaque ronde est journalisée une à
    /// une avec les survivants nommés (type + identité)
    /// quand l'appelant fournit decrireSurvivants.
    /// Chaque ronde est journalisée ; retourne le compte
    /// final, sur lequel porte le verdict.
    /// </summary>
    public async Task<int> ForcerNettoyageJusquaStableAsync(
        Func<int> compter, int maxRondes = 8,
        Func<string>? decrireSurvivants = null)
    {
        int compte = compter();
        int rondesSansProgres = 0;
        for (int ronde = 1; ronde <= maxRondes && compte > 0; ronde++)
        {
            await ForcerNettoyageCadreAsync();
            MemoireApresCollecte();
            int precedent = compte;
            compte = compter();
            Journal($"Nettoyage cadre ronde {ronde} : {compte} encore vivant(s)");
            // Piège combiné push 136 (2026-12-09) : rondes
            // 3 à 5 (et suivantes si elles ont lieu)
            // journalisées une à une, survivants nommés —
            // le compte seul ne nommait pas le détenteur
            // (VIE-16 hostile remove, journal local
            // 2026-12-09 13:29).
            if (ronde >= 3 && compte > 0 && decrireSurvivants != null)
                Journal($"Piège VIE ronde {ronde} : survivant(s) = {decrireSurvivants()}");
            // Sans progrès = compte inchangé ou en hausse
            // (une hausse ne réarme pas le compteur : aucun
            // survivant nouveau ne peut apparaître pendant
            // le nettoyage, une hausse ne peut pas être un
            // progrès).
            if (compte >= precedent)
                rondesSansProgres++;
            else
                rondesSansProgres = 0;
            if (rondesSansProgres >= 3 && ronde >= 4)
            {
                Journal("Nettoyage cadre : plateau (3 rondes sans progrès, minimum 4 rondes) — signature de fuite, arrêt");
                break;
            }
            if (ronde == maxRondes && compte > 0)
                Journal($"Nettoyage cadre : borne {maxRondes} rondes atteinte sans plateau conclu — compte {compte} conservé pour le verdict");
        }
        return compte;
    }

    /// <summary>
    /// Libération souris/focus avant comptage de fuite
    /// (triage run 0f2d321, VIE-16/MAX-07 ; même protocole
    /// que VIE-01 round 5) : MouseDevice retient l'élément
    /// survolé en référence FORTE (champ _mouseOver,
    /// sources WPF) et KeyboardDevice l'élément focalisé —
    /// un contrôle retiré sous le curseur survit au GC
    /// jusqu'à réévaluation du hit-test. Collapsed retire
    /// la Zone du hit-test (OnOverIsVisibleChanged ->
    /// réévaluation), IsHitTestVisible=false couvre le
    /// cas où le curseur est hors fenêtre (la réévaluation
    /// passe par les changements d'état de l'élément
    /// survolé, sources WPF ChangeMouseOver). Journalise
    /// les diagnostics de racine avant/après pour nommer
    /// le détenteur au prochain run.
    /// </summary>
    public async Task LibererSourisFocusAsync()
    {
        Journal($"Diagnostic racine avant libération : DirectlyOver = {Mouse.PrimaryDevice.DirectlyOver?.GetType().Name ?? "null"} ; FocusedElement = {Keyboard.FocusedElement?.GetType().Name ?? "null"} ; Captured = {Mouse.Captured?.GetType().Name ?? "null"}");
        Keyboard.ClearFocus();
        Mouse.Capture(null);
        Window.GetWindow(Zone)?.Focus();
        await PomperAsync();
        Zone.Visibility = Visibility.Collapsed;
        Zone.UpdateLayout();
        await PomperAsync();
        Zone.Visibility = Visibility.Visible;
        await PomperAsync();
        Zone.IsHitTestVisible = false;
        await PomperAsync();
        Zone.IsHitTestVisible = true;
        await PomperAsync();
        Mouse.PrimaryDevice.Synchronize();
        await PomperAsync();
        await AttendreAsync(200);
        Journal($"Diagnostic racine après libération : DirectlyOver = {Mouse.PrimaryDevice.DirectlyOver?.GetType().Name ?? "null"} ; FocusedElement = {Keyboard.FocusedElement?.GetType().Name ?? "null"} ; Captured = {Mouse.Captured?.GetType().Name ?? "null"}");
    }

    /// <summary>
    /// Crée un fichier dans le dossier temporaire du système (jamais
    /// ailleurs) ; le runner le supprime après le scénario.
    /// </summary>
    public string FichierTemp(string contenu, string extension = ".txt")
    {
        string chemin = Path.Combine(Path.GetTempPath(), $"stress-{Guid.NewGuid():N}{extension}");
        File.WriteAllText(chemin, contenu);
        _fichiersTemp.Add(chemin);
        return chemin;
    }

    internal void Nettoyer()
    {
        foreach (string f in _fichiersTemp)
        {
            try { File.Delete(f); } catch { /* temp : best effort */ }
        }
        _fichiersTemp.Clear();
    }
}

/// <summary>
/// Base de tous les scénarios de stress. Un scénario = une classe
/// dérivée avec un Id unique (VAL-01, SEC-03...). Le registre les
/// découvre par réflexion : ajouter une classe suffit.
/// </summary>
public abstract class ScenarioBase
{
    /// <summary>Identifiant unique, préfixé par groupe (VAL-, TXT-, PERF-, VIE-, SEC-, PERSO-).</summary>
    public abstract string Id { get; }

    /// <summary>Groupe d'affichage (« Valeurs extrêmes », « Sécurité »...).</summary>
    public abstract string Groupe { get; }

    /// <summary>Titre court du scénario.</summary>
    public abstract string Titre { get; }

    /// <summary>Contrôle(s) visé(s) (ex. « SliderCustom »).</summary>
    public abstract string Controle { get; }

    /// <summary>Ce que le scénario cherche à casser (une ou deux phrases).</summary>
    public virtual string Description => "";

    /// <summary>
    /// Scénario qui peut geler l'interface quelques secondes
    /// (ex. regex catastrophique) : avertissement avant exécution.
    /// </summary>
    public virtual bool Dangereux => false;

    /// <summary>Durée maximale avant statut Gel (timeout absolu, sans échelonnage par le facteur machine).</summary>
    public virtual TimeSpan Timeout => TimeSpan.FromSeconds(30);

    /// <summary>
    /// Plafond Lent absolu (ms) : au-delà de cette durée
    /// (mais terminé) : statut Lent. Plafond audité par
    /// scénario, sans échelonnage par le facteur machine
    /// (modèle plafonds absolus, audit corrigé
    /// 2026-12-07) — aucun verdict ne flippe à durée
    /// égale d'un run à l'autre. Au-delà de 3 000 ms
    /// (1,5× la base par défaut), la justification par
    /// coût dominant mesuré est obligatoire en
    /// commentaire à côté du plafond (règle Samuel
    /// 2026-12-05) ; le runner journalise le coût
    /// dominant mesuré à chaque Lent.
    /// </summary>
    public virtual long SeuilLentMs => 2000;

    /// <summary>
    /// Garde G1 (décision Samuel 2026-12-09 15:37 EST,
    /// dossier UIA-13 §4.3 option 1) : seuil de durée
    /// normalisée (jugée ÷ facteur machine) exigé EN PLUS
    /// du plafond absolu pour déclarer Lent. Null (défaut)
    /// = plafond absolu seul, verdict inchangé. Opt-in
    /// réservé aux scénarios dont le coût dominant mesuré
    /// est un coût natif/machine que le plafond absolu
    /// flippe sur épisode machine (UIA-13 : trio COM de
    /// traversée des 5 000 peers virtuels, part librairie
    /// inférieure à 0,1 %) ; la justification par coût
    /// dominant mesuré est obligatoire en commentaire à
    /// côté de l'override, comme pour SeuilLentMs. Quand
    /// la jugée dépasse le plafond mais pas le seuil
    /// normalisé, le runner journalise « épisode
    /// machine » avec plafond, jugée, normalisée et
    /// facteur — nommé, jamais caché.
    /// </summary>
    public virtual long? SeuilNormaliseG1Ms => null;

    /// <summary>
    /// Gardes de segment (plafonds absolus 2026-12-07) :
    /// (nom de mesure Chronometrer/ChronometrerAsync ou
    /// d'étape, plafond ms). Un segment mesuré au-delà de
    /// son plafond rend le scénario Lent nommé par
    /// segment, même sous le plafond total — le coût
    /// librairie d'un segment ne se noie pas dans un
    /// total sain. Chaque garde porte sa justification
    /// par coût dominant mesuré en commentaire.
    /// </summary>
    public virtual IReadOnlyList<(string Etape, long PlafondMs)> GardesSegments
        => Array.Empty<(string, long)>();

    /// <summary>Corps du scénario. Lever AnomalieException via ctx.Verifier pour un résultat faux.</summary>
    public abstract Task ExecuterAsync(ContexteScenario ctx);

    // ----- État d'exécution (rempli par le runner) -----

    public StatutScenario Statut { get; internal set; } = StatutScenario.NonExecute;
    public long DureeMs { get; internal set; }
    public string Detail { get; internal set; } = "";

    /// <summary>Levé quand Statut/DureeMs/Detail changent (rafraîchit la liste).</summary>
    public event Action? EtatChange;

    internal void Notifier() => EtatChange?.Invoke();

    public string StatutTexte => Statut switch
    {
        StatutScenario.NonExecute => "—",
        StatutScenario.EnCours => "▶ en cours",
        StatutScenario.OK => "✓ OK",
        StatutScenario.Crash => "✗ CRASH",
        StatutScenario.Gel => "✗ GEL",
        StatutScenario.Lent => "⚠ LENT",
        StatutScenario.Anomalie => "✗ ANOMALIE",
        StatutScenario.Ignore => "ignoré",
        _ => "?"
    };

    public string LigneListe => $"{Id}  {Titre}  [{Controle}]";

    public override string ToString() => LigneListe;
}
