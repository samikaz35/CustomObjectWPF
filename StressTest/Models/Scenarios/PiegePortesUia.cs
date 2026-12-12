using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;

using CustomObjectWPF.Model;
using StressTest.Models;

namespace StressTest.Models.Scenarios;

/// <summary>
/// Piège PIEGE-PORTES (divergence UIA événements
/// 2026-12-10, journal-seul) : à chaque levée fautive
/// (UIA-13 TagBox, UIA-14 NumericUpDown/TagBox, UIA-19
/// langue) et au témoin positif UIA-12 (Badge), journalise
/// l'état des trois portes de livraison à l'instant de la
/// levée — ListenerExists/EventMap (porte 1),
/// ProviderFromPeer/ValidateConnected (porte 2 : _parent
/// et _hwnd du peer), appariement du cœur natif (porte 3 :
/// ClientsAreListening + chaînes parent client contre
/// peer). Lectures passives d'abord (_parent/_hwnd par
/// réflexion), ProviderFromPeer en dernier : son repli
/// ValidateConnected peut connecter, la lecture nomme
/// donc l'état d'avant (parent/hwnd) et d'après
/// (fournisseur). Aucune assertion, aucun plafond touché ;
/// le temps du piège est exclu de la durée jugée par
/// l'appelant (ExclureTempsJournalSeul). Jamais de levée
/// vers le scénario : toute lecture ratée rend « n/d ».
/// </summary>
internal static class PiegePortesUia
{
    internal sealed class Lecture
    {
        internal bool Listener;
        internal bool Clients;
        internal int AuditeursEventMap = -1;
        internal string AuditeursDump = "n/d";
        internal bool PeerPresent;
        internal bool ParentPresent;
        internal bool HwndPresent;
        internal bool FournisseurPresent;
        internal bool EventsSourceNull;
        internal int SyncCounter = -1;
        internal string ItemStatusPeer = "n/d";
        internal string ChaineClient = "n/d";
        internal string ChainePeer = "n/d";
        internal long DureeMs;
    }

    private static readonly HashSet<string> SeuilsJournalises = new();

    internal static void JournaliserSeuils(ContexteScenario ctx, string scenario)
    {
        if (!SeuilsJournalises.Add(scenario)) return;
        ctx.Journal("PIEGE-PORTES seuils pré-enregistrés : porte1 (enregistrement tardif) = listener=false à la levée, listener=true à la 2e mutation et événements 2e >= 1 ; porte2 (connexion) = listener=true mais fournisseur=false ou parent/hwnd absent à la levée ; porte3 (cœur natif) = listener=true, fournisseur=true, parent/hwnd posés, clients=true et 0 événement sur les 2 mutations (comparer chaines client/peer) ; sondage = InvalidatePeer harnais fait arriver Name/ItemStatus (>= 1) mais pas Value (non sondée) ; témoin Badge UIA-12 = contrôle positif (porte ouverte + fournisseur présent à la pose, événements >= 1) ; événements 1re >= 1 = portes ouvertes (lecture informative, aucun propriétaire) ; aucun seuil ni assertion du scénario touché");
    }

    private static readonly FieldInfo? ChampParent =
        typeof(AutomationPeer).GetField("_parent", BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly FieldInfo? ChampHwnd =
        typeof(AutomationPeer).GetField("_hwnd", BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly MethodInfo? MethodeProviderFromPeer =
        typeof(AutomationPeer).GetMethod("ProviderFromPeer", BindingFlags.NonPublic | BindingFlags.Instance);

    private static AutomationPeer? ParentDe(AutomationPeer peer)
    {
        try { return ChampParent?.GetValue(peer) as AutomationPeer; }
        catch { return null; }
    }

    private static bool HwndPresentDe(AutomationPeer peer)
    {
        try
        {
            object? valeur = ChampHwnd?.GetValue(peer);
            return valeur is IntPtr pointeur ? pointeur != IntPtr.Zero
                : valeur is long nombre && nombre != 0;
        }
        catch { return false; }
    }

    // Lecture auditeurs corrigée (push 259) : l'ancienne
    // lecture cherchait table[(int)AutomationEvents
    // .PropertyChanged] — la clé enum ne correspond pas
    // aux clés natives d'_eventsTable, elle rendait
    // toujours 0/-1 alors que des auditeurs réels
    // existaient (journal local 2026-12-12). On dumpe
    // toutes les entrées : clé native (type + valeur) et
    // NumberOfListeners de chacune ; le total est la
    // somme. Aucune clé supposée.
    private static (int Total, string Dump) AuditeursPropertyChanged()
    {
        try
        {
            Type? typeEventMap = typeof(AutomationPeer).Assembly.GetType("MS.Internal.Automation.EventMap");
            FieldInfo? champTable = typeEventMap?.GetField("_eventsTable",
                BindingFlags.NonPublic | BindingFlags.Static);
            if (champTable?.GetValue(null) is not IDictionary table)
                return (-1, "table-absente");
            int total = 0;
            var morceaux = new List<string>();
            foreach (DictionaryEntry entree in table)
            {
                int nombre = -1;
                if (entree.Value != null)
                {
                    Type typeValeur = entree.Value.GetType();
                    FieldInfo? champNombre = typeValeur.GetField("NumberOfListeners",
                        BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                    if (champNombre?.GetValue(entree.Value) is int n) nombre = n;
                    else
                    {
                        PropertyInfo? proprieteNombre = typeValeur.GetProperty("NumberOfListeners",
                            BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                        if (proprieteNombre?.GetValue(entree.Value) is int np) nombre = np;
                    }
                }
                if (nombre > 0) total += nombre;
                string cle = entree.Key == null ? "null"
                    : $"{entree.Key.GetType().Name}:{entree.Key}";
                morceaux.Add($"{cle}={nombre}");
                if (morceaux.Count >= 24) { morceaux.Add("..."); break; }
            }
            return (total, morceaux.Count == 0 ? "vide" : string.Join(";", morceaux));
        }
        catch (Exception ex) { return (-1, $"exception-{ex.GetType().Name}"); }
    }

    private static int CompteurSync(System.Windows.Threading.Dispatcher dispatcher)
    {
        try
        {
            Type? typeGestionnaire = typeof(AutomationPeer).Assembly.GetType(
                "System.Windows.Threading.ContextLayoutManager");
            MethodInfo? methodeFrom = typeGestionnaire?.GetMethod("From",
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            object? gestionnaire = methodeFrom?.Invoke(null, new object[] { dispatcher });
            PropertyInfo? propriete = typeGestionnaire?.GetProperty("AutomationSyncUpdateCounter",
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            return propriete?.GetValue(gestionnaire) is int compteur ? compteur : -1;
        }
        catch { return -1; }
    }

    private static string ChainePeerDe(AutomationPeer peer)
    {
        try
        {
            var noms = new List<string>();
            AutomationPeer? courant = peer;
            while (courant != null && noms.Count < 12)
            {
                noms.Add(courant.GetClassName() ?? "?");
                courant = ParentDe(courant);
            }
            return $"{noms.Count}:[{string.Join(">", noms)}] racineHwnd={(noms.Count > 0 && courant == null ? "oui" : "non")}";
        }
        catch { return "n/d"; }
    }

    private static string ChaineClientDe(AutomationElement? element)
    {
        try
        {
            if (element == null) return "n/d";
            var noms = new List<string>();
            AutomationElement? courant = element;
            TreeWalker marcheur = TreeWalker.RawViewWalker;
            while (courant != null && noms.Count < 12)
            {
                noms.Add(courant.Current.ClassName ?? "?");
                courant = marcheur.GetParent(courant);
            }
            return $"{noms.Count}:[{string.Join(">", noms)}]";
        }
        catch { return "n/d"; }
    }

    /// <summary>
    /// Lit les portes et journalise une ligne. Instant
    /// « apresPompes » ajoute les chaînes parent (coût
    /// client réel, hors instants de levée).
    /// </summary>
    internal static Lecture Lire(ContexteScenario ctx, string phase, string instant,
        FrameworkElement element, AutomationElement? elementClient)
    {
        var chrono = Stopwatch.StartNew();
        var lecture = new Lecture();
        try
        {
            lecture.Listener = AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged);
            lecture.Clients = System.Windows.Automation.Provider.AutomationInteropProvider.ClientsAreListening;
            (lecture.AuditeursEventMap, lecture.AuditeursDump) = AuditeursPropertyChanged();
            AutomationPeer? peer = FrameworkElementAutomationPeer.FromElement(element);
            lecture.PeerPresent = peer != null;
            if (peer != null)
            {
                lecture.ParentPresent = ParentDe(peer) != null;
                lecture.HwndPresent = HwndPresentDe(peer);
                try { lecture.EventsSourceNull = peer.EventsSource == null; }
                catch { lecture.EventsSourceNull = false; }
                try { lecture.ItemStatusPeer = peer.GetItemStatus() ?? string.Empty; }
                catch { lecture.ItemStatusPeer = "n/d"; }
                try
                {
                    lecture.FournisseurPresent =
                        MethodeProviderFromPeer?.Invoke(peer, new object[] { peer }) != null;
                }
                catch { lecture.FournisseurPresent = false; }
                lecture.SyncCounter = CompteurSync(peer.Dispatcher);
                if (instant == "apresPompes")
                {
                    lecture.ChainePeer = ChainePeerDe(peer);
                    lecture.ChaineClient = ChaineClientDe(elementClient);
                }
            }
            ctx.Journal($"PIEGE-PORTES {phase} {instant} : listener={lecture.Listener} clients={lecture.Clients} auditeurs={lecture.AuditeursEventMap} auditeursDump=[{lecture.AuditeursDump}] peer={lecture.PeerPresent} parent={lecture.ParentPresent} hwnd={lecture.HwndPresent} fournisseur={lecture.FournisseurPresent} eventsSourceNull={lecture.EventsSourceNull} sync={lecture.SyncCounter} itemStatusPeer=[{lecture.ItemStatusPeer}] chainePeer={lecture.ChainePeer} chaineClient={lecture.ChaineClient}");
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-PORTES {phase} {instant} : EXCEPTION {ex.GetType().Name} (lecture interrompue, verdict du scénario inchangé)");
        }
        chrono.Stop();
        lecture.DureeMs = chrono.ElapsedMilliseconds;
        return lecture;
    }

    /// <summary>
    /// Verdict pré-enregistré par phase. listenerAvantLevee :
    /// état EventMap juste avant la mutation (la levée du
    /// TagBox part au tick de la pompe 1) ; aLaLevee :
    /// lecture passive juste après la levée. evenements1 :
    /// compte jugé ; evenementsInval : delta après
    /// InvalidatePeer harnais ; evenements2 : delta de la
    /// 2e mutation. proprietesSondees : noms des propriétés
    /// couvertes par le sondage dans cette phase
    /// (« Name/ItemStatus » ou « aucune (Value) »).
    /// </summary>
    internal static void JournaliserVerdict(ContexteScenario ctx, string phase,
        bool listenerAvantLevee, Lecture aLaLevee,
        int evenements1, int evenementsInval, int evenements2, string proprietesSondees)
    {
        bool porte1 = !listenerAvantLevee && evenements1 == 0 && evenements2 >= 1;
        bool porte2 = listenerAvantLevee && evenements1 == 0
            && (!aLaLevee.FournisseurPresent || !aLaLevee.ParentPresent || !aLaLevee.HwndPresent);
        bool porte3 = listenerAvantLevee && aLaLevee.FournisseurPresent
            && aLaLevee.ParentPresent && aLaLevee.HwndPresent && aLaLevee.Clients
            && evenements1 == 0 && evenements2 == 0;
        bool sondage = evenementsInval >= 1;
        bool ouvertes = evenements1 >= 1;
        string porte = ouvertes ? "ouvertes (lecture informative)"
            : porte1 ? "porte1-enregistrement-tardif"
            : porte2 ? "porte2-connexion"
            : porte3 ? "porte3-coeur-natif"
            : "indecise";
        ctx.Journal($"PIEGE-PORTES lecture {phase} : porte={porte} sondage={sondage} (proprietesSondees={proprietesSondees}) listenerAvant={listenerAvantLevee} fournisseur={aLaLevee.FournisseurPresent} parent={aLaLevee.ParentPresent} hwnd={aLaLevee.HwndPresent} evenements1={evenements1} evenementsInval={evenementsInval} evenements2={evenements2}");
    }
    // ===== Piège PIEGE-LIVRAISON-UIA (push 259, journal-seul) =====
    // Journal local Samuel 2026-12-12 : levée synchrone en
    // cascade perdue dans le cœur natif avec auditeurs
    // réels (UIA-13/14/19, VALSTATE-03), témoins différés
    // livrent. Quatre bras sur un RichTextBoxCustom dédié
    // (badge point, ItemStatus), aucun compteur jugé
    // touché, temps exclu :
    //  A chemin librairie UI thread (mutation UiLanguage,
    //    levée différée Background coalescée) ;
    //  B abonnement depuis un thread MTA dédié, mutation
    //    UI thread (le client réel est hors thread UI) ;
    //  C levée directe synchrone peer.RaisePropertyChangedEvent ;
    //  D levée directe différée 300 ms (DispatcherTimer).
    // Lectures pré-enregistrées : A>=1 et C=0 -> la cascade
    // synchrone est le mécanisme, le différé librairie
    // suffit ; A>=1 et B=0 -> l'abonnement MTA est le
    // discriminant, pas la levée ; C>=1 et D>=1 et A=0 ->
    // le routage librairie perd, pas le cœur natif ;
    // tous >=1 -> livraison saine sur ce contrôle, la
    // perte locale tient au contexte (burst/stalls) ;
    // tous 0 -> appariement cœur natif, aucun bras
    // fournisseur ne livre. Compteurs, horodatages,
    // thread handler, RuntimeId client/peer et durée
    // Remove journalisés par bras. Aucune assertion.
    private sealed class BrasLivraison
    {
        internal int Compteur;
        internal long PremierMs = -1;
        internal int ThreadHandler = -1;
    }

    internal static async System.Threading.Tasks.Task PiegeLivraisonUiaAsync(
        ContexteScenario ctx)
    {
        var chrono = Stopwatch.StartNew();
        RichTextBoxCustom? rtb = null;
        try
        {
            ctx.Journal("PIEGE-LIVRAISON-UIA lectures pré-enregistrées : A>=1+C=0 -> cascade synchrone perdue, différé librairie suffit ; A>=1+B=0 -> abonnement MTA discriminant ; C>=1+D>=1+A=0 -> routage librairie perd ; tous>=1 -> livraison saine ici, perte locale = contexte burst/stalls ; tous=0 -> appariement cœur natif ; journal-seul, temps exclu, aucune assertion");
            rtb = new RichTextBoxCustom { Width = 420, Height = 140, UiLanguage = "fr", BadgeText = "" };
            AutomationProperties.SetAutomationId(rtb, "PIEGE-LIVRAISON-RTB");
            ctx.Zone.Children.Add(rtb);
            await ctx.PomperAsync();
            AutomationElement? element = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty,
                    "PIEGE-LIVRAISON-RTB"));
            if (element == null)
            {
                ctx.Journal("PIEGE-LIVRAISON-UIA element client introuvable — piège abandonné (journal-seul)");
                return;
            }
            AutomationPeer? peer = FrameworkElementAutomationPeer.FromElement(rtb);
            string runtimeClient = "n/d";
            try { runtimeClient = string.Join(".", element.GetRuntimeId()); }
            catch { /* lecture au mieux */ }
            string runtimePeer = "n/d";
            try
            {
                if (typeof(AutomationPeer).GetMethod("GetRuntimeId",
                        BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.Invoke(peer, null) is int[] ids)
                    runtimePeer = string.Join(".", ids);
            }
            catch { /* lecture au mieux */ }
            ctx.Journal($"PIEGE-LIVRAISON-UIA runtimeIdClient=[{runtimeClient}] runtimeIdPeer=[{runtimePeer}] peerPresent={peer != null} threadUi={System.Threading.Thread.CurrentThread.ManagedThreadId}");

            AutomationPropertyChangedEventHandler Handler(BrasLivraison bras) =>
                (s, e) =>
                {
                    if (e.Property != AutomationElement.ItemStatusProperty) return;
                    if (System.Threading.Interlocked.Increment(ref bras.Compteur) == 1)
                    {
                        bras.PremierMs = chrono.ElapsedMilliseconds;
                        bras.ThreadHandler =
                            System.Threading.Thread.CurrentThread.ManagedThreadId;
                    }
                };

            async System.Threading.Tasks.Task AttendreLivraisonAsync()
            {
                await ctx.PomperAsync();
                await System.Threading.Tasks.Task.Delay(400);
                await ctx.PomperAsync();
            }

            void JournaliserBras(string nom, BrasLivraison bras, long debutMs,
                long dureeRemoveMs, string note = "")
            {
                ctx.Journal($"PIEGE-LIVRAISON-UIA bras {nom} : compteur={bras.Compteur} premierApresMs={(bras.PremierMs < 0 ? -1 : bras.PremierMs - debutMs)} threadHandler={bras.ThreadHandler} dureeRemoveMs={dureeRemoveMs}{note}");
            }

            // Bras A : chemin librairie, abonnement UI thread.
            {
                var bras = new BrasLivraison();
                AutomationPropertyChangedEventHandler handler = Handler(bras);
                Automation.AddAutomationPropertyChangedEventHandler(element,
                    TreeScope.Element, handler, AutomationElement.ItemStatusProperty);
                long debut = chrono.ElapsedMilliseconds;
                rtb.UiLanguage = "de";
                await AttendreLivraisonAsync();
                var chronoRemove = Stopwatch.StartNew();
                Automation.RemoveAutomationPropertyChangedEventHandler(element, handler);
                chronoRemove.Stop();
                JournaliserBras("A-librairie-ui", bras, debut, chronoRemove.ElapsedMilliseconds);
            }

            // Bras B : abonnement + retrait depuis un thread
            // MTA dédié, mutation sur le thread UI.
            {
                var bras = new BrasLivraison();
                AutomationPropertyChangedEventHandler handler = Handler(bras);
                string erreurB = "";
                long dureeRemoveB = -1;
                using var abonne = new System.Threading.ManualResetEventSlim(false);
                using var retirer = new System.Threading.ManualResetEventSlim(false);
                var threadMta = new System.Threading.Thread(() =>
                {
                    try
                    {
                        Automation.AddAutomationPropertyChangedEventHandler(element,
                            TreeScope.Element, handler,
                            AutomationElement.ItemStatusProperty);
                    }
                    catch (Exception ex) { erreurB = $"abonnement {ex.GetType().Name} {ex.Message}"; }
                    abonne.Set();
                    retirer.Wait(15000);
                    try
                    {
                        var chronoRemove = Stopwatch.StartNew();
                        Automation.RemoveAutomationPropertyChangedEventHandler(element, handler);
                        chronoRemove.Stop();
                        dureeRemoveB = chronoRemove.ElapsedMilliseconds;
                    }
                    catch (Exception ex) { erreurB += $" retrait {ex.GetType().Name} {ex.Message}"; }
                });
                threadMta.SetApartmentState(System.Threading.ApartmentState.MTA);
                threadMta.IsBackground = true;
                threadMta.Start();
                abonne.Wait(15000);
                long debut = chrono.ElapsedMilliseconds;
                rtb.UiLanguage = "fr";
                await AttendreLivraisonAsync();
                retirer.Set();
                threadMta.Join(15000);
                JournaliserBras("B-abonnement-mta", bras, debut, dureeRemoveB,
                    erreurB.Length == 0 ? "" : $" erreur=[{erreurB}]");
            }

            // Bras C : levée directe synchrone sur le peer.
            {
                var bras = new BrasLivraison();
                AutomationPropertyChangedEventHandler handler = Handler(bras);
                Automation.AddAutomationPropertyChangedEventHandler(element,
                    TreeScope.Element, handler, AutomationElement.ItemStatusProperty);
                long debut = chrono.ElapsedMilliseconds;
                peer?.RaisePropertyChangedEvent(
                    AutomationElementIdentifiers.ItemStatusProperty,
                    "notification", "Benachrichtigung");
                await AttendreLivraisonAsync();
                var chronoRemove = Stopwatch.StartNew();
                Automation.RemoveAutomationPropertyChangedEventHandler(element, handler);
                chronoRemove.Stop();
                JournaliserBras("C-directe-synchrone", bras, debut,
                    chronoRemove.ElapsedMilliseconds);
            }

            // Bras D : levée directe différée 300 ms.
            {
                var bras = new BrasLivraison();
                AutomationPropertyChangedEventHandler handler = Handler(bras);
                Automation.AddAutomationPropertyChangedEventHandler(element,
                    TreeScope.Element, handler, AutomationElement.ItemStatusProperty);
                long debut = chrono.ElapsedMilliseconds;
                var minuteur = new System.Windows.Threading.DispatcherTimer(
                    System.Windows.Threading.DispatcherPriority.Background,
                    ctx.Zone.Dispatcher)
                {
                    Interval = TimeSpan.FromMilliseconds(300),
                };
                minuteur.Tick += (s, e) =>
                {
                    minuteur.Stop();
                    try
                    {
                        peer?.RaisePropertyChangedEvent(
                            AutomationElementIdentifiers.ItemStatusProperty,
                            "notification", "Benachrichtigung");
                    }
                    catch { /* journal-seul */ }
                };
                minuteur.Start();
                await ctx.PomperAsync();
                await System.Threading.Tasks.Task.Delay(900);
                await ctx.PomperAsync();
                minuteur.Stop();
                var chronoRemove = Stopwatch.StartNew();
                Automation.RemoveAutomationPropertyChangedEventHandler(element, handler);
                chronoRemove.Stop();
                JournaliserBras("D-directe-differee300", bras, debut,
                    chronoRemove.ElapsedMilliseconds);
            }
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-LIVRAISON-UIA échec du piège (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }
        finally
        {
            if (rtb != null) ctx.Zone.Children.Remove(rtb);
            chrono.Stop();
            ctx.ExclureTempsJournalSeul(chrono.ElapsedMilliseconds,
                "piège PIEGE-LIVRAISON-UIA 4 bras (UIA-19)");
        }
    }
}
