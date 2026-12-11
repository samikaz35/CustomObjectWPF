using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;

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

    private static int AuditeursPropertyChanged()
    {
        try
        {
            Type? typeEventMap = typeof(AutomationPeer).Assembly.GetType("MS.Internal.Automation.EventMap");
            FieldInfo? champTable = typeEventMap?.GetField("_eventsTable",
                BindingFlags.NonPublic | BindingFlags.Static);
            if (champTable?.GetValue(null) is not IDictionary table) return -1;
            object? entree = table[(int)AutomationEvents.PropertyChanged];
            if (entree == null) return 0;
            FieldInfo? champNombre = entree.GetType().GetField("NumberOfListeners",
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            return champNombre?.GetValue(entree) is int nombre ? nombre : -1;
        }
        catch { return -1; }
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
            lecture.AuditeursEventMap = AuditeursPropertyChanged();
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
            ctx.Journal($"PIEGE-PORTES {phase} {instant} : listener={lecture.Listener} clients={lecture.Clients} auditeurs={lecture.AuditeursEventMap} peer={lecture.PeerPresent} parent={lecture.ParentPresent} hwnd={lecture.HwndPresent} fournisseur={lecture.FournisseurPresent} eventsSourceNull={lecture.EventsSourceNull} sync={lecture.SyncCounter} itemStatusPeer=[{lecture.ItemStatusPeer}] chainePeer={lecture.ChainePeer} chaineClient={lecture.ChaineClient}");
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
}
