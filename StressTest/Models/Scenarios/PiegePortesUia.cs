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
        (int total, string dump, _, _) = AuditeursDetailles();
        return (total, dump);
    }

    // Lecture detaillee (lot 263, equipe B) : meme table
    // EventMap, plus la decomposition par origine
    // probable. Les cles sont les identifiants natifs
    // d'evenement UIA (20002 StructureChanged, 20003
    // MenuOpened, 20004 AutomationPropertyChanged, 20005
    // AutomationFocusChanged, 20007 MenuClosed, 20010-
    // 20013 Selection*, 20036 ActiveTextPositionChanged) :
    // ce sont les 10 types que WPF suit (IsKnownEvent),
    // pas des proprietes. Au journal local 2026-12-13,
    // toutes les cles portent le meme compte (base) sauf
    // 20004 = base + 1 quand le harnais est abonne, base
    // quand il est retire (UIA-13 : 81 -> 80 apres Remove,
    // VALSTATE-03 : 28051 -> 28050) : le surplus 20004 est
    // donc la part connue du harnais (abonnement Element
    // PropertyChanged), la base uniforme est un nombre
    // d'ensembles d'avis (AdviseEventAdded par connexion /
    // scope / HWND) qui ne vient pas des handlers du
    // harnais (bras 4 latence : 12 handlers Descendants
    // retires laissent +1 par cle, pas +12 ni +1 sur la
    // seule 20004). BaseParCle = minimum des cles autres
    // que 20004 ; Surplus20004 = compte 20004 - base.
    private static (int Total, string Dump, int BaseParCle, int Surplus20004)
        AuditeursDetailles()
    {
        try
        {
            Type? typeEventMap = typeof(AutomationPeer).Assembly.GetType("MS.Internal.Automation.EventMap");
            FieldInfo? champTable = typeEventMap?.GetField("_eventsTable",
                BindingFlags.NonPublic | BindingFlags.Static);
            if (champTable?.GetValue(null) is not IDictionary table)
                return (-1, "table-absente", -1, -1);
            int total = 0;
            int baseParCle = -1;
            int compte20004 = -1;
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
                if (entree.Key is int idEvenement && nombre >= 0)
                {
                    if (idEvenement == 20004) compte20004 = nombre;
                    else if (baseParCle < 0 || nombre < baseParCle)
                        baseParCle = nombre;
                }
                string cle = entree.Key == null ? "null"
                    : $"{entree.Key.GetType().Name}:{entree.Key}";
                morceaux.Add($"{cle}={nombre}");
                if (morceaux.Count >= 24) { morceaux.Add("..."); break; }
            }
            int surplus20004 = compte20004 >= 0 && baseParCle >= 0
                ? compte20004 - baseParCle : -1;
            return (total, morceaux.Count == 0 ? "vide" : string.Join(";", morceaux),
                baseParCle, surplus20004);
        }
        catch (Exception ex)
        {
            return (-1, $"exception-{ex.GetType().Name}", -1, -1);
        }
    }

    // ===== PIEGE-AUDITEURS-UIA (lot 263, journal-seul) =====
    // Accumulation des auditeurs EventMap au fil du run :
    // journal local 2026-12-13, base par cle 7 (UIA-12),
    // 8 (UIA-13/14), 14 (UIA-19), 15 (apres bras 4
    // latence), 2805 (VALSTATE-03, 409 scenarios plus
    // tard). Audit lot 263 : aucun abonnement du harnais
    // sans retrait (tous apparies, finally ou nettoyage
    // borne), la librairie ne s'abonne jamais (fournisseur
    // seulement, ListenerExists en lecture). Reste a
    // attribuer la croissance : ce piege lit les compteurs
    // horodates a des points fixes du run (debut, apres
    // chaque scenario UIA/VALSTATE, fin) et apres tout
    // scenario ou le compte a change (attribution par
    // scenario), hors duree jugee (appele par le runner
    // apres le verdict), aucune assertion, jamais de
    // levee vers le runner.
    // Lectures pre-enregistrees : deltaBase > 0 sur des
    // scenarios sans aucun abonnement du harnais (la
    // grande majorite) -> registrations client/avis hors
    // harnais, aucun correctif librairie ; deltaBase > 0
    // seulement sur les scenarios a abonnement harnais et
    // retombe au point fixe suivant apres retrait
    // explicite -> chez nous, corriger le retrait ;
    // deltaBase > 0 sur les scenarios a abonnement mais
    // jamais de retombe -> avis par scope/HWND non
    // decremente (mecanisme coeur/WPF, pas un handler
    // oublie : l'audit les montre tous retires) ;
    // surplus20004 dans {0,1} -> part harnais connue et
    // bornee, > 1 -> autres registrations PropertyChanged
    // seules ; base uniforme sur les 10 cles -> ensembles
    // d'avis par connexion/scope/HWND, base non uniforme
    // -> registrations par type d'evenement ; croissance
    // correlee a sourcesPresentation -> avis par HWND
    // (popups/fenetres), croissance sans correlation ->
    // registrations par element/scope cote client.
    private static int AuditeursDernierTotal = -2;
    private static int AuditeursDerniereBase = -2;
    private static long AuditeursTickDebutRun;

    internal static void JournaliserAuditeursRun(
        System.Action<string> journal, string point, bool toujours)
    {
        try
        {
            if (point == "debut-run")
            {
                AuditeursDernierTotal = -2;
                AuditeursDerniereBase = -2;
                AuditeursTickDebutRun = Environment.TickCount64;
                journal("PIEGE-AUDITEURS-UIA lectures pre-enregistrees : deltaBase>0 sur scenarios sans abonnement harnais -> registrations client/avis hors harnais ; deltaBase>0 seulement sur scenarios a abonnement et retombe apres retrait explicite -> chez nous ; deltaBase>0 sur scenarios a abonnement sans retombe -> avis par scope/HWND non decremente (coeur/WPF, handlers tous retires a l'audit) ; surplus20004 dans {0,1} = part harnais connue bornee, >1 = autres registrations PropertyChanged seules ; base uniforme 10 cles = ensembles d'avis par connexion/scope/HWND, non uniforme = par type d'evenement ; correlation sourcesPresentation = avis par HWND (popups/fenetres) ; points fixes debut/apres-UIA/apres-VALSTATE/fin + tout changement attribue au scenario, hors duree jugee, aucune assertion");
            }
            (int total, string dump, int baseParCle, int surplus20004) =
                AuditeursDetailles();
            bool change = total != AuditeursDernierTotal
                || baseParCle != AuditeursDerniereBase;
            if (!toujours && !change) return;
            int deltaTotal = AuditeursDernierTotal < 0 ? 0
                : total - AuditeursDernierTotal;
            int deltaBase = AuditeursDerniereBase < 0 || baseParCle < 0 ? 0
                : baseParCle - AuditeursDerniereBase;
            AuditeursDernierTotal = total;
            AuditeursDerniereBase = baseParCle;
            bool clients = false;
            try
            {
                clients = System.Windows.Automation.Provider
                    .AutomationInteropProvider.ClientsAreListening;
            }
            catch { /* lecture au mieux */ }
            int sources = -1;
            try
            {
                sources = 0;
                foreach (object _ in PresentationSource.CurrentSources)
                    sources++;
            }
            catch { sources = -1; }
            journal($"PIEGE-AUDITEURS-UIA point={point} heure={DateTime.Now:HH:mm:ss.fff} tickMsDepuisDebutRun={Environment.TickCount64 - AuditeursTickDebutRun} total={total} baseParCle={baseParCle} surplus20004={surplus20004} deltaTotal={deltaTotal} deltaBase={deltaBase} clients={clients} sourcesPresentation={sources} dump=[{dump}]");
            // PIEGE-SAUTS-UIA (lot 264, journal-seul) : les
            // quatre sauts du journal local 2026-12-13
            // 16 h 21 (HORM-01 +637/clé pour 637 cycles à
            // 1 popup/cycle, HORM-09 +1009 pour ~1000
            // ouvertures, HORM-19 +635 pour 600, MAX-03
            // +220 pour 220) collent à un ensemble d'avis
            // par HWND popup ouvert, jamais décrémenté.
            // Ligne d'interprétation pré-enregistrée aux
            // seuls points apres- de ces scénarios (le
            // runner pose aussi les points avant- appariés) :
            // aucune mesure nouvelle, aucun verdict touché.
            if (deltaBase > 0 && point.StartsWith("apres-", StringComparison.Ordinal))
            {
                string scenarioSaut = point.Substring(6);
                int ouverturesAttendues = scenarioSaut switch
                {
                    "HORM-09" => 1000,
                    "HORM-19" => 600,
                    "MAX-03" => 220,
                    _ => 0
                };
                if (scenarioSaut is "HORM-01" or "HORM-09" or "HORM-19" or "MAX-03")
                {
                    string ratio = ouverturesAttendues > 0
                        ? (deltaBase / (double)ouverturesAttendues)
                            .ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                        : "n/d (HORM-01 : comparer aux cycles journalisés, 1 popup par cycle)";
                    journal($"PIEGE-SAUTS-UIA point={point} deltaBase={deltaBase} ouverturesPopupAttendues={ouverturesAttendues} ratioDeltaBaseParOuverture={ratio} surplus20004={surplus20004} lecturePreEnregistree=ratio~1 et surplus20004=0 => un ensemble d'avis par HWND popup ouvert, jamais décrémenté (client externe abonné au bureau, pas un handler du harnais ni de la librairie) ; ratio nettement <1 => client absent ou avis décrémentés à la fermeture ; ratio nettement >1 => autre source d'avis dans le scénario, à attribuer");
                }
            }
        }
        catch { /* journal-seul : jamais de levee vers le runner */ }
    }

    // ===== PIEGE-POSITION-UIA (lot 264, journal-seul) =====
    // Discriminant de position pour VALSTATE-03 : la
    // MEME phase HelpText jugée (TextBoxCustom
    // Normal/A, FindFirst, abonnement Element HelpText,
    // 100 poses Error/A identiques, Pomper + 250 ms +
    // Pomper, 1 événement attendu) est rejouée tôt, avant
    // tout scénario, en piège NON jugé (aucune assertion,
    // dénominateur et verdict de VALSTATE-03 inchangés).
    // Journal local 2026-12-13 16 h 21 : tard (scénario
    // ~430/440, auditeurs EventMap 28170, surplus20004=1
    // pendant l'abonnement puis 0 après retrait), la
    // phase jugée rend 0, et les bras directe peer /
    // témoin natif Slider / abonnement âgé rendent aussi
    // rien (fantômes rien) : retard NON prouvé, donc
    // aucune attente bornée HelpText ajoutée au lot 264
    // (elle ne ferait qu'attendre une livraison que
    // 20 s de fantôme n'ont jamais vue). Lectures
    // pré-enregistrées journalisées en tête de phase.
    // Empreinte du piège mesurée (auditeurs avant /
    // abonnement / après retrait) : l'abonnement Element
    // est net à zéro aux journaux (UIA-13 : 81 -> 80 au
    // retrait, base inchangée) ; si la base monte ici,
    // la ligne le nomme au lieu de le cacher. Sondage
    // fantôme borné 5 s seulement si la fenêtre rend 0,
    // pour séparer retard tôt et perte tôt. Jamais de
    // levée vers le runner, nettoyage en finally.
    internal static async System.Threading.Tasks.Task PhaseHelpTextTotAsync(
        System.Windows.Controls.Grid zone,
        System.Action<string> journal,
        System.Threading.CancellationToken annulation)
    {
        var ctx = new ContexteScenario(zone, journal, annulation);
        TextBoxCustom? champ = null;
        AutomationElement? element = null;
        AutomationPropertyChangedEventHandler? gestionnaire = null;
        int evenements = 0;
        var enr = new EnregistreurContexteUia();
        try
        {
            journal("PIEGE-POSITION-UIA lectures pré-enregistrées (lot 264) : même phase HelpText que VALSTATE-03 jugé (TextBoxCustom Normal/A, FindFirst, abonnement Element HelpText, 100 poses Error/A, Pomper+250ms+Pomper, attendu 1) jouée tôt avant tout scénario, non jugée ; tôt=1 et tard VALSTATE-03=0 (auditeurs ~28170) => la position/l'accumulation d'avis discrimine, mécanisme HelpText librairie sain tôt, aucun correctif librairie, décision harnais/environnement ; tôt=0 fenêtre et sondage 5 s => perte indépendante de la position, chercher mécanisme HelpText/peer ou environnement dès le début ; tôt=0 fenêtre mais arrivée au sondage => retard prouvé tôt, attente bornée HelpText candidate (ajoutée au lot 266 : retard tard prouvé au journal local 2026-12-13 20 h 27, bras D delta=2 à 3 922 ms, tôt 0 ms, jugé perdu à 281 auditeurs ; la phase tôt reste le discriminant de position, l'attente VALSTATE03-HELPTEXT journalise la latence tardive) ; tôt>1 => doublon dès le début ; base après retrait > base avant => l'abonnement du piège laisse lui-même un avis (empreinte nommée) ; aucune assertion, dénominateur et verdict VALSTATE-03 inchangés");
            (int audAvant, _, int baseAvant, int surplusAvant) = AuditeursDetailles();
            zone.Children.Clear();
            champ = new TextBoxCustom
            {
                Width = 320,
                VerticalAlignment = VerticalAlignment.Top,
                ValidationState = ValidationState.Normal,
                ValidationMessage = "A"
            };
            zone.Children.Add(champ);
            await ctx.PomperAsync();
            champ.UpdateLayout();
            AutomationProperties.SetAutomationId(champ, "VALSTATE03-TOT");
            await ctx.PomperAsync();
            element = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, "VALSTATE03-TOT"));
            if (element == null)
            {
                journal("PIEGE-POSITION-UIA VALSTATE03-TOT : élément introuvable, phase abandonnée (journal-seul, verdicts inchangés)");
                return;
            }
            gestionnaire = (_, e) =>
            {
                enr.Noter(e);
                if (e.Property == AutomationElement.HelpTextProperty) evenements++;
            };
            Automation.AddAutomationPropertyChangedEventHandler(element, TreeScope.Element,
                gestionnaire, AutomationElement.HelpTextProperty);
            var portes = Lire(ctx, "VALSTATE03-TOT", "abonnement", champ, element);
            long mutationTick = Environment.TickCount64;
            for (int i = 0; i < 100; i++)
            {
                champ.ValidationState = ValidationState.Error;
                champ.ValidationMessage = "A";
            }
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            int compteFenetre = evenements;
            long debutSondage = Environment.TickCount64;
            while (evenements == 0
                && Environment.TickCount64 - debutSondage < 5000
                && !annulation.IsCancellationRequested)
                await System.Threading.Tasks.Task.Delay(50);
            int compteSondage = evenements;
            string helpPeer = "n/d";
            string helpClient = "n/d";
            string runtimeClient = "n/d";
            string runtimePeer = "n/d";
            try { helpPeer = FrameworkElementAutomationPeer.FromElement(champ)?.GetHelpText() ?? "null"; }
            catch { /* lecture au mieux, journal-seul */ }
            try { helpClient = element.GetCurrentPropertyValue(AutomationElement.HelpTextProperty)?.ToString() ?? "null"; }
            catch { /* lecture au mieux, journal-seul */ }
            try { runtimeClient = string.Join(".", element.GetRuntimeId()); }
            catch { /* lecture au mieux, journal-seul */ }
            try
            {
                if (typeof(AutomationPeer).GetMethod("GetRuntimeId",
                        BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.Invoke(FrameworkElementAutomationPeer.FromElement(champ), null) is int[] ids)
                    runtimePeer = string.Join(".", ids);
            }
            catch { /* lecture au mieux, journal-seul */ }
            try
            {
                Automation.RemoveAutomationPropertyChangedEventHandler(element, gestionnaire);
                gestionnaire = null;
            }
            catch { /* le finally retente, journal-seul */ }
            (int audApres, string dumpApres, int baseApres, int surplusApres) = AuditeursDetailles();
            var arrivees = enr.Copie();
            string latences = arrivees.Count == 0 ? "aucune"
                : string.Join(",", arrivees.ConvertAll(a => (a.Tick - mutationTick).ToString()));
            journal($"PIEGE-POSITION-UIA VALSTATE03-TOT : compteFenetre={compteFenetre} attendu=1 compteApresSondage5s={compteSondage} latencesMs=[{latences}] auditeursAvant={audAvant} baseAvant={baseAvant} surplus20004Avant={surplusAvant} auditeursAbonnement={portes.AuditeursEventMap} auditeursApresRetrait={audApres} baseApresRetrait={baseApres} surplus20004ApresRetrait={surplusApres} helpTextPeer=[{helpPeer}] helpTextClient=[{helpClient}] runtimeIdClient=[{runtimeClient}] runtimeIdPeer=[{runtimePeer}] dumpApres=[{dumpApres}] verdict=non-juge");
        }
        catch (Exception ex)
        {
            try { journal($"PIEGE-POSITION-UIA VALSTATE03-TOT abandonné : {ex.GetType().Name} {ex.Message} (journal-seul, verdicts inchangés)"); }
            catch { /* journal-seul */ }
        }
        finally
        {
            try
            {
                if (element != null && gestionnaire != null)
                    Automation.RemoveAutomationPropertyChangedEventHandler(element, gestionnaire);
            }
            catch { /* journal-seul */ }
            try { if (champ != null) zone.Children.Remove(champ); }
            catch { /* journal-seul */ }
        }
    }

    // Compteur coût sous auditeur (lot 263, journal-seul) :
    // auditeurs EventMap au moment exact de SEC-39/VAL-08,
    // âge du processus (proxy horodatage relatif au run :
    // le runner ne donne pas son début aux scénarios) et
    // coût par item du segment jugé. But : prouver ou
    // réfuter l'hypothèse « auditeur de plus en plus chargé
    // au fil du run » (81 auditeurs à ~2 min du run du
    // 2026-12-13 11 h 11, 28 051 à VALSTATE-03 à ~66 min ;
    // aucun relevé n'existait à SEC-39, scénario 258/440,
    // ni à VAL-08, 368/440). Lectures pré-enregistrées
    // journalisées au premier appel. Aucune assertion,
    // aucun plafond, aucune levée vers le scénario.
    private static bool CoutAuditeurSeuilsJournalises;

    internal static void JournaliserCoutAuditeur(ContexteScenario ctx,
        string etiquette, int items, long segmentMs)
    {
        try
        {
            if (!CoutAuditeurSeuilsJournalises)
            {
                CoutAuditeurSeuilsJournalises = true;
                ctx.Journal("COUT-AUDITEUR seuils pré-enregistrés (lot 263) : auditeurs EventMap à SEC-39/VAL-08 de l'ordre de milliers (contre ~71-151 en début de run) ET coût/item croissant avec les auditeurs entre SEC-39 (258/440) et VAL-08 (368/440) => hypothèse auditeur chargé au fil du run confirmée, le doublement SEC-39 vs 2026-12-12 18 h 11 n'est pas un maillon librairie ; auditeurs stables ~150 mais coût/item ~2x le quantum de 18 h 11 (~107 µs/item) => hypothèse réfutée, chercher le signal/handler restant (dont le compteur PASSES lui-même, abonné Subtree depuis le lot 261) ; auditeurs en milliers mais coût/item revenu ~107 µs/item => accumulation sans coût, signature 18 h 11 restaurée ; aucun verdict ni plafond touché, plafonds SEC-39 2000 ms / VAL-08 5000 ms = plafonds sans auditeur (décision Samuel 2026-12-13, exposition liste fermée gardée, voir LENTS-JUSTIFIES.md).");
            }
            (int auditeurs, string dump) = AuditeursPropertyChanged();
            double ageProcessusMin = -1;
            try
            {
                ageProcessusMin = (DateTime.Now
                    - Process.GetCurrentProcess().StartTime).TotalMinutes;
            }
            catch { /* âge n/d, journal-seul */ }
            string cout = segmentMs >= 0 && items > 0
                ? FormattableString.Invariant(
                    $"{segmentMs * 1000.0 / items:0.0} µs/item")
                : "n/a (avant segment)";
            ctx.Journal(FormattableString.Invariant(
                $"COUT-AUDITEUR [{etiquette}] auditeurs={auditeurs} dump=[{dump}] ageProcessusMin={ageProcessusMin:0.0} items={items} segmentMs={segmentMs} cout={cout}"));
        }
        catch (Exception ex)
        {
            ctx.Journal($"COUT-AUDITEUR [{etiquette}] : EXCEPTION {ex.GetType().Name} (lecture interrompue, verdict du scénario inchangé)");
        }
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
    // ===== Attente bornée sur compteur UIA (lot 263) =====
    // Décision Samuel « tout ça » (2026-12-13) sur le
    // rapport anomalies UIA lot 262 §7 : la fenêtre jugée
    // fixe (Pomper + 250 ms + Pomper) jugeait le compte
    // avant la livraison du cœur natif (fantôme F :
    // UIA-13 Value à 703 ms, UIA-19 ItemStatus à
    // 7 641 ms, compte jugé 0 dans les deux cas ; bras
    // D/N/S rapides = retard de file du cœur, pas une
    // perte librairie). Après la fenêtre inchangée, si
    // le compte attendu n'est pas atteint, on attend le
    // compteur par sondage 50 ms jusqu'à une borne
    // finie de 15 000 ms DEPUIS LA MUTATION (~2x la
    // latence max mesurée 7 641 ms ; le fantôme
    // exploratoire sondait 20 s). Assertions et valeurs
    // attendues inchangées : expiration = compte jugé
    // tel quel, même verdict qu'avant l'attente (une
    // vraie perte reste une anomalie, seulement plus
    // tardive à conclure). Compte exact (== 1) atteint
    // pendant l'extension : stabilisation 250 ms +
    // pompes avant de juger, pour continuer à attraper
    // un doublon qui suivrait de près (la fenêtre
    // d'origine jouait ce rôle quand le compte y était
    // déjà). Budget d'extension partagé par scénario
    // (15 000 ms au total) : la file du cœur se draine
    // pendant la première attente (bras D/N/S et phases
    // suivantes rapides au journal du 2026-12-13), et
    // le budget borne le temps mural du scénario même
    // si plusieurs phases expirent (UIA-19 accumule les
    // fautes). Temps d'extension exclu de la durée
    // jugée (mécanisme ExclureTempsJournalSeul, nom
    // explicite) : c'est la latence de distribution du
    // cœur, pas le coût librairie que le plafond
    // compare ; la latence est journalisée à chaque
    // phase, fenêtre comprise, donc jamais cachée.
    internal sealed class BudgetAttenteUia
    {
        internal const long BorneDepuisMutationMs = 15000;
        internal long RestantMs = BorneDepuisMutationMs;
    }

    internal static async System.Threading.Tasks.Task AttendreCompteurUiaAsync(
        ContexteScenario ctx, string phase, long mutationTick,
        BudgetAttenteUia budget, System.Func<bool> atteint,
        System.Func<string> compteTexte, bool stabilisationExacte)
    {
        long debutExtension = Environment.TickCount64;
        if (atteint())
        {
            ctx.Journal($"ATTENTE-UIA {phase} : compteFenetre=[{compteTexte()}] atteintFenetre=True attenteExtensionMs=0 latenceDepuisMutationMs<={debutExtension - mutationTick} borneMs={BudgetAttenteUia.BorneDepuisMutationMs} budgetRestantMs={budget.RestantMs} verdict=fenetre");
            return;
        }
        string compteFenetre = compteTexte();
        long echeance = Math.Min(mutationTick + BudgetAttenteUia.BorneDepuisMutationMs,
            debutExtension + budget.RestantMs);
        while (!atteint()
            && Environment.TickCount64 < echeance
            && !ctx.Annulation.IsCancellationRequested)
            await System.Threading.Tasks.Task.Delay(50);
        bool atteintExtension = atteint();
        bool stabilise = false;
        if (atteintExtension && stabilisationExacte)
        {
            // Compte exact : laisser un éventuel doublon
            // arriver avant de juger (250 ms, comme la
            // fenêtre d'origine).
            await ctx.PomperAsync();
            await System.Threading.Tasks.Task.Delay(250);
            await ctx.PomperAsync();
            stabilise = true;
        }
        else
        {
            await ctx.PomperAsync();
        }
        long extensionMs = Environment.TickCount64 - debutExtension;
        budget.RestantMs = Math.Max(0, budget.RestantMs - extensionMs);
        ctx.Journal($"ATTENTE-UIA {phase} : compteFenetre=[{compteFenetre}] compteFinal=[{compteTexte()}] atteintFenetre=False attenteExtensionMs={extensionMs} latenceDepuisMutationMs<={Environment.TickCount64 - mutationTick} borneMs={BudgetAttenteUia.BorneDepuisMutationMs} budgetRestantMs={budget.RestantMs} stabilisationExacte={stabilise} verdict={(atteintExtension ? "atteint" : "expire")}");
        ctx.ExclureTempsJournalSeul(extensionMs,
            $"attente compteur UIA bornée {phase} (latence cœur, lot 263)");
    }

    // ===== Piège PIEGE-CONTEXTE-UIA (lot 262, journal-seul) =====
    // Rapport anomalies UIA §5 : le piège latence mesure à
    // froid, après drain ; le discriminant manquant est le
    // contexte exact des phases fautives (UIA-13/14/19,
    // VALSTATE-03). Ce piège vit DANS chaque phase, après
    // la fenêtre jugée inchangée (Pomper + 250 ms +
    // Pomper) et avant la vérification qui peut lever :
    // le handler reste gardé après la fenêtre jugée, y
    // compris quand la vérification lève ensuite (le
    // compteur jugé est restauré avant de rendre la main,
    // l'assertion et son message sont inchangés).
    // Bras J (jugé) : compte lu après la fenêtre fixe
    // ET l'attente bornée sur compteur (lot 263,
    // AttendreCompteurUiaAsync ci-dessus) — le bras F
    // fantôme du lot 262 est absorbé par cette attente
    // jugée (15 s depuis la mutation, latence
    // journalisée par ATTENTE-UIA) : un compte encore
    // déficient ici a déjà attendu le fantôme.
    // Si J est sain, aucun bras supplémentaire ne tourne
    // (une ligne journal : latences horodatées, RuntimeId
    // client/peer, auditeurs) — durée et contexte des
    // runs sains inchangés. Si J est déficient :
    //  D directe : levée synchrone peer.RaiseProperty-
    //    ChangedEvent même élément/propriété, sondage
    //    borné 5 s ;
    //  N natif : Slider WPF natif témoin dans le même
    //    contexte immédiat, fenêtre jugée + fantôme 5 s ;
    //  S abonnement âgé : retrait + ré-abonnement même
    //    élément, attente passive 2 s, même mutation
    //    (aller-retour, état restauré), fenêtre jugée +
    //    fantôme 5 s ;
    //  fantômes après Remove relus immédiatement (lot
    //    263 : l'attente +5 s est absorbée par l'attente
    //    bornée jugée ; D/N portent la preuve de file) ;
    //    sinon le handler reste pour les phases jugées
    //    suivantes et la ligne le dit.
    // Lectures pré-enregistrées (lot 263) : attente
    // bornée expirée (15 s) et D arrive -> perte dans le
    // routage librairie (tick/coalescence/exception) ;
    // D et N retardés pareil -> environnement, aucun
    // correctif librairie ; D/N rapides mais attente
    // expirée -> la levée librairie entre dans une file
    // plus lente (doublon UpdateSubtree, amplification
    // par phase) ou est perdue ; D absent, N arrive ->
    // appariement cœur/peer de cet élément (RuntimeId à
    // comparer) ; D, N absents -> cœur/environnement
    // local, CI fait foi ; S rapide à fenêtre jugée
    // alors que l'attente a expiré -> âge de
    // l'abonnement / enregistrement frais discriminant.
    // Temps des bras déficients exclu de la durée jugée ;
    // aucune assertion, aucun plafond, aucune fenêtre
    // jugée touchée ; jamais de levée vers le scénario.
    internal sealed class EnregistreurContexteUia
    {
        internal readonly object Verrou = new();
        internal readonly List<(long Tick, int ProprieteId, string Ancien, string Nouveau, int Thread)> Arrivees = new();

        internal void Noter(AutomationPropertyChangedEventArgs e)
        {
            try
            {
                static string Tronquer(object? valeur)
                {
                    try
                    {
                        string texte = valeur == null ? "null"
                            : valeur as string ?? valeur.ToString() ?? "null";
                        texte = texte.Replace("\r", " ").Replace("\n", " ");
                        return texte.Length <= 60 ? texte : texte.Substring(0, 60) + "...";
                    }
                    catch { return "n/d"; }
                }
                lock (Verrou)
                {
                    if (Arrivees.Count >= 64) return;
                    Arrivees.Add((Environment.TickCount64,
                        e.Property?.Id ?? -1, Tronquer(e.OldValue), Tronquer(e.NewValue),
                        System.Threading.Thread.CurrentThread.ManagedThreadId));
                }
            }
            catch { /* journal-seul : jamais de levée vers le cœur */ }
        }

        internal List<(long Tick, int ProprieteId, string Ancien, string Nouveau, int Thread)> Copie()
        {
            lock (Verrou) return new List<(long, int, string, string, int)>(Arrivees);
        }
    }

    private static readonly HashSet<string> ContexteLecturesJournalisees = new();

    internal static async System.Threading.Tasks.Task PiegeContexteUiaAsync(
        ContexteScenario ctx, string phase,
        AutomationElement? elementClient, FrameworkElement controle,
        AutomationProperty proprieteDirecte, object? ancienDirect, object? nouveauDirect,
        EnregistreurContexteUia enregistreur, long mutationTick,
        int compteJuge, bool deficient,
        System.Func<int> compteActuel, System.Action restaurerCompteur,
        AutomationPropertyChangedEventHandler gestionnaire,
        AutomationProperty[] proprietesAbonnement,
        System.Func<System.Threading.Tasks.Task<long>>? mutationAgee,
        bool retraitDefinitifSiDeficient)
    {
        var chrono = Stopwatch.StartNew();
        try
        {
            if (ContexteLecturesJournalisees.Add("global"))
                ctx.Journal("PIEGE-CONTEXTE-UIA lectures pré-enregistrées (lot 263) : bras F fantôme absorbé par l'attente bornée jugée (15 s depuis la mutation, ligne ATTENTE-UIA) ; attente expirée et D (levée directe peer) arrive -> perte routage librairie ; D et N (témoin natif Slider) retardés pareil -> environnement, aucun correctif librairie ; D/N rapides mais attente expirée -> levée librairie dans une file plus lente (doublon UpdateSubtree/amplification) ou perdue ; D absent, N arrive -> appariement cœur/peer (RuntimeId) ; D, N absents -> cœur/environnement local, CI fait foi ; S (abonnement âgé 2 s, même mutation) rapide à fenêtre jugée alors que l'attente a expiré -> enregistrement frais discriminant ; bras seulement si le compte jugé (après attente bornée) est déficient, compteur jugé restauré, assertions inchangées, temps exclu, aucune assertion");
            string runtimeClient = "n/d";
            try { if (elementClient != null) runtimeClient = string.Join(".", elementClient.GetRuntimeId()); }
            catch { /* lecture au mieux */ }
            string runtimePeer = "n/d";
            try
            {
                AutomationPeer? peerLecture = FrameworkElementAutomationPeer.FromElement(controle);
                if (typeof(AutomationPeer).GetMethod("GetRuntimeId",
                        BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.Invoke(peerLecture, null) is int[] ids)
                    runtimePeer = string.Join(".", ids);
            }
            catch { /* lecture au mieux */ }
            (int auditeurs, string dump) = AuditeursPropertyChanged();
            var arriveesJugees = enregistreur.Copie();
            string latencesJugees = arriveesJugees.Count == 0 ? "aucune"
                : string.Join(",", arriveesJugees.ConvertAll(a => (a.Tick - mutationTick).ToString()));
            ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras J (jugé) : compteJuge={compteJuge} deficient={deficient} latencesMs=[{latencesJugees}] runtimeIdClient=[{runtimeClient}] runtimeIdPeer=[{runtimePeer}] auditeurs={auditeurs} dump=[{dump}]");
            if (!deficient) return;

            async System.Threading.Tasks.Task<bool> SondageAsync(
                System.Func<bool> arrive, int borneMs)
            {
                long debutSondage = Environment.TickCount64;
                while (!arrive()
                    && Environment.TickCount64 - debutSondage < borneMs
                    && !ctx.Annulation.IsCancellationRequested)
                    await System.Threading.Tasks.Task.Delay(50);
                return arrive();
            }
            void JournaliserArriveesDepuis(string bras, int depuisIndex, long tickReference)
            {
                var copie = enregistreur.Copie();
                if (copie.Count <= depuisIndex)
                {
                    ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras {bras} arrivées : aucune");
                    return;
                }
                for (int i = depuisIndex; i < copie.Count; i++)
                {
                    var a = copie[i];
                    ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras {bras} arrivée #{i + 1} latenceMs={a.Tick - tickReference} proprieteId={a.ProprieteId} ancien=[{a.Ancien}] nouveau=[{a.Nouveau}] threadHandler={a.Thread}");
                }
            }

            // Bras F absorbé (lot 263) : l'attente bornée
            // jugée a déjà gardé l'abonnement jusqu'à
            // 15 s depuis la mutation (ligne ATTENTE-UIA) ;
            // les arrivées tardives sont dans le bras J.
            // Bras D : levée directe synchrone sur le peer.
            int indexAvantD = enregistreur.Copie().Count;
            int compteAvantD = compteActuel();
            long tickD = Environment.TickCount64;
            try
            {
                FrameworkElementAutomationPeer.FromElement(controle)
                    ?.RaisePropertyChangedEvent(proprieteDirecte, ancienDirect, nouveauDirect);
            }
            catch (Exception ex)
            {
                ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras D levée directe en échec : {ex.GetType().Name} (journal-seul)");
            }
            bool arriveD = await SondageAsync(() => compteActuel() > compteAvantD, 5000);
            ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras D (directe peer, sondage borné 5 s) : arrive={arriveD} delta={compteActuel() - compteAvantD}");
            JournaliserArriveesDepuis("D", indexAvantD, tickD);

            // Bras N : témoin natif Slider, même contexte.
            System.Windows.Controls.Slider? sliderNatif = null;
            AutomationPropertyChangedEventHandler? gestionnaireNatif = null;
            AutomationElement? elementNatif = null;
            try
            {
                var enrNatif = new EnregistreurContexteUia();
                sliderNatif = new System.Windows.Controls.Slider
                { Minimum = 0, Maximum = 100, Value = 10, Width = 200 };
                string idNatif = "PIEGE-CONTEXTE-NATIF-" + phase;
                AutomationProperties.SetAutomationId(sliderNatif, idNatif);
                ctx.Zone.Children.Add(sliderNatif);
                await PomperBorneeLatenceAsync(ctx, 5000);
                elementNatif = AutomationElement.RootElement.FindFirst(
                    TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty, idNatif));
                if (elementNatif == null)
                {
                    ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras N (témoin natif) : élément introuvable, bras abandonné (journal-seul)");
                }
                else
                {
                    gestionnaireNatif = (s, e) => enrNatif.Noter(e);
                    Automation.AddAutomationPropertyChangedEventHandler(elementNatif,
                        TreeScope.Element, gestionnaireNatif, RangeValuePattern.ValueProperty);
                    long tickN = Environment.TickCount64;
                    sliderNatif.Value = 33;
                    await ctx.PomperAsync();
                    await System.Threading.Tasks.Task.Delay(250);
                    await ctx.PomperAsync();
                    int compteNatifJuge = enrNatif.Copie().Count;
                    bool arriveN = compteNatifJuge > 0
                        || await SondageAsync(() => enrNatif.Copie().Count > 0, 5000);
                    var arriveesNatives = enrNatif.Copie();
                    string latencesNatives = arriveesNatives.Count == 0 ? "aucune"
                        : string.Join(",", arriveesNatives.ConvertAll(a => (a.Tick - tickN).ToString()));
                    ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras N (témoin natif Slider, fenêtre jugée + fantôme 5 s) : compteFenetreJugee={compteNatifJuge} arrive={arriveN} latencesMs=[{latencesNatives}]");
                }
            }
            catch (Exception ex)
            {
                ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras N abandonné : {ex.GetType().Name} {ex.Message} (journal-seul, verdict inchangé)");
            }
            finally
            {
                try
                {
                    if (elementNatif != null && gestionnaireNatif != null)
                        Automation.RemoveAutomationPropertyChangedEventHandler(elementNatif, gestionnaireNatif);
                }
                catch { /* journal-seul */ }
                try { if (sliderNatif != null) ctx.Zone.Children.Remove(sliderNatif); }
                catch { /* journal-seul */ }
            }

            // Bras S : abonnement âgé, même mutation.
            if (mutationAgee != null && elementClient != null)
            {
                try
                {
                    Automation.RemoveAutomationPropertyChangedEventHandler(elementClient, gestionnaire);
                    Automation.AddAutomationPropertyChangedEventHandler(elementClient,
                        TreeScope.Element, gestionnaire, proprietesAbonnement);
                    await ctx.PomperAsync();
                    await System.Threading.Tasks.Task.Delay(2000);
                    await ctx.PomperAsync();
                    int indexAvantS = enregistreur.Copie().Count;
                    int compteAvantS = compteActuel();
                    long tickS = await mutationAgee();
                    int compteFenetreS = compteActuel() - compteAvantS;
                    bool arriveS = compteFenetreS > 0
                        || await SondageAsync(() => compteActuel() > compteAvantS, 5000);
                    ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras S (abonnement âgé 2 s, même mutation aller-retour, fenêtre jugée + fantôme 5 s) : deltaFenetreJugee={compteFenetreS} arrive={arriveS} deltaTotal={compteActuel() - compteAvantS} (delta inclut la mutation de restauration d'état)");
                    JournaliserArriveesDepuis("S", indexAvantS, tickS);
                }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras S abandonné : {ex.GetType().Name} {ex.Message} (journal-seul, verdict inchangé)");
                }
            }
            else
            {
                ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} bras S : non faisable ici (mutation âgée ou élément absent), bras sauté (journal-seul)");
            }

            // Fantômes après Remove : seulement si le
            // handler part définitivement (la vérification
            // jugée va lever) ; sinon il reste pour les
            // phases jugées suivantes. Lot 263 : relecture
            // immédiate, l'attente +5 s est absorbée par
            // l'attente bornée jugée (D/N portent la
            // preuve de file du cœur).
            if (retraitDefinitifSiDeficient && elementClient != null)
            {
                int indexAvantRemove = enregistreur.Copie().Count;
                int compteAvantRemove = compteActuel();
                try { Automation.RemoveAutomationPropertyChangedEventHandler(elementClient, gestionnaire); }
                catch { /* journal-seul : le finally de la phase retire aussi */ }
                ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} fantômes après Remove (relecture immédiate, lot 263) : delta={compteActuel() - compteAvantRemove}");
                JournaliserArriveesDepuis("fantomes", indexAvantRemove, mutationTick);
            }
            else
            {
                ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} fantômes après Remove : non relus ici (handler gardé pour les phases jugées suivantes)");
            }

            (int auditeursApres, string dumpApres) = AuditeursPropertyChanged();
            ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} fin bras déficients : compteAvantRestauration={compteActuel()} compteJuge={compteJuge} auditeursApres={auditeursApres} dumpApres=[{dumpApres}]");
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-CONTEXTE-UIA {phase} échec du piège (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }
        finally
        {
            // Compteur jugé restauré dans tous les cas : les
            // arrivées des bras journal-seul ne touchent ni
            // l'assertion ni les deltas des phases suivantes.
            try { restaurerCompteur(); } catch { /* journal-seul */ }
            chrono.Stop();
            if (deficient)
                ctx.ExclureTempsJournalSeul(chrono.ElapsedMilliseconds,
                    $"piège PIEGE-CONTEXTE-UIA {phase} (bras D/N/S, F absorbé lot 263)");
        }
    }

    // ===== PIEGE-ENV palier 0 (lot 262, journal-seul) =====
    // Rapport auditeur/Release §5 palier 0, opportuniste
    // minimal : nom du processus parent seul (ni chemin,
    // ni ligne de commande, ni PID journalisé), modules
    // du propre processus filtrés par liste blanche (noms
    // seuls), types des adornments de la fenêtre hôte
    // (FullName + assemblage, marche bornée, aucun texte
    // lu). Une fois par run, dans le piège livraison
    // (temps exclu), jamais pendant un segment jugé.
    // Signature d'environnement seulement : aucune
    // assertion, aucune conséquence sur les verdicts.
    private static bool EnvJournalise;

    [System.Runtime.InteropServices.StructLayout(
        System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private struct ProcessEntry32Env
    {
        internal uint dwSize;
        internal uint cntUsage;
        internal uint th32ProcessID;
        internal IntPtr th32DefaultHeapID;
        internal uint th32ModuleID;
        internal uint cntThreads;
        internal uint th32ParentProcessID;
        internal int pcPriClassBase;
        internal uint dwFlags;
        [System.Runtime.InteropServices.MarshalAs(
            System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 260)]
        internal string szExeFile;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern bool Process32First(IntPtr hSnapshot, ref ProcessEntry32Env lppe);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern bool Process32Next(IntPtr hSnapshot, ref ProcessEntry32Env lppe);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    private static string NomProcessusParentEnv()
    {
        IntPtr snapshot = IntPtr.Zero;
        try
        {
            int pidCourant = Process.GetCurrentProcess().Id;
            uint pidParent = 0;
            var nomsParPid = new Dictionary<uint, string>();
            snapshot = CreateToolhelp32Snapshot(0x00000002, 0); // TH32CS_SNAPPROCESS
            if (snapshot == IntPtr.Zero || snapshot == new IntPtr(-1)) return "n/d";
            var entree = new ProcessEntry32Env
            {
                dwSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<ProcessEntry32Env>(),
                szExeFile = string.Empty,
            };
            if (!Process32First(snapshot, ref entree)) return "n/d";
            do
            {
                nomsParPid[entree.th32ProcessID] = entree.szExeFile ?? string.Empty;
                if (entree.th32ProcessID == (uint)pidCourant)
                    pidParent = entree.th32ParentProcessID;
                entree.dwSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<ProcessEntry32Env>();
            } while (Process32Next(snapshot, ref entree));
            return pidParent != 0 && nomsParPid.TryGetValue(pidParent, out string? nomParent)
                && nomParent.Length > 0 ? nomParent : "n/d";
        }
        catch { return "n/d"; }
        finally
        {
            try { if (snapshot != IntPtr.Zero && snapshot != new IntPtr(-1)) CloseHandle(snapshot); }
            catch { /* journal-seul */ }
        }
    }

    internal static void JournaliserEnvPalier0(ContexteScenario ctx)
    {
        if (EnvJournalise) return;
        EnvJournalise = true;
        try
        {
#if DEBUG
            string configEnv = "Debug";
#else
            string configEnv = "Release";
#endif
            string modules = "n/d";
            try
            {
                var trouves = new List<string>();
                foreach (ProcessModule module in Process.GetCurrentProcess().Modules)
                {
                    string nomModule = module.ModuleName ?? string.Empty;
                    if (nomModule.Contains("VisualStudio", StringComparison.OrdinalIgnoreCase)
                        || nomModule.Contains("XamlDiagnostics", StringComparison.OrdinalIgnoreCase)
                        || nomModule.Contains("Copilot", StringComparison.OrdinalIgnoreCase)
                        || nomModule.Contains("UIAutomationCore", StringComparison.OrdinalIgnoreCase)
                        || nomModule.Contains("oleacc", StringComparison.OrdinalIgnoreCase))
                        trouves.Add(nomModule);
                }
                modules = trouves.Count == 0 ? "aucun (liste blanche)" : string.Join(",", trouves);
            }
            catch { modules = "n/d"; }
            string adornments = "n/d";
            try
            {
                var types = new HashSet<string>();
                Window? fenetre = Window.GetWindow(ctx.Zone);
                if (fenetre != null)
                {
                    var pile = new Stack<(DependencyObject Noeud, int Profondeur)>();
                    pile.Push((fenetre, 0));
                    int visites = 0;
                    while (pile.Count > 0 && visites < 4000)
                    {
                        (DependencyObject noeud, int profondeur) = pile.Pop();
                        visites++;
                        Type typeNoeud = noeud.GetType();
                        string nomType = typeNoeud.FullName ?? typeNoeud.Name;
                        string nomAssemblage = typeNoeud.Assembly.GetName().Name ?? string.Empty;
                        if (nomType.Contains("Adorn", StringComparison.OrdinalIgnoreCase)
                            || nomType.Contains("InApp", StringComparison.OrdinalIgnoreCase)
                            || nomType.Contains("Copilot", StringComparison.OrdinalIgnoreCase)
                            || nomAssemblage.Contains("VisualStudio", StringComparison.OrdinalIgnoreCase)
                            || nomAssemblage.Contains("XamlDiagnostics", StringComparison.OrdinalIgnoreCase))
                            types.Add($"{nomType} ({nomAssemblage})");
                        if (profondeur >= 30) continue;
                        int enfants = System.Windows.Media.VisualTreeHelper.GetChildrenCount(noeud);
                        for (int i = enfants - 1; i >= 0; i--)
                            pile.Push((System.Windows.Media.VisualTreeHelper.GetChild(noeud, i), profondeur + 1));
                    }
                }
                adornments = types.Count == 0 ? "aucun (bornes marche)" : string.Join(" ; ", types);
            }
            catch { adornments = "n/d"; }
            ctx.Journal($"PIEGE-ENV palier 0 (journal-seul, signature environnement, aucune assertion) : config={configEnv} debogueur={System.Diagnostics.Debugger.IsAttached} os=[{Environment.OSVersion}] processusParent=[{NomProcessusParentEnv()}] modulesListeBlanche=[{modules}] adornments=[{adornments}]");
        }
        catch (Exception ex)
        {
            try { ctx.Journal($"PIEGE-ENV palier 0 échec (journal-seul, verdict inchangé) : {ex.GetType().Name}"); }
            catch { /* journal-seul */ }
        }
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
        // Lot 261 : PIEGE-LATENCE-UIA enchaîné après
        // PIEGE-LIVRAISON-UIA (donc après UIA-19, point
        // d'appel existant) — finally pour partir même si
        // la livraison abandonne tôt ; le piège latence ne
        // lève jamais (catch interne, journal-seul).
        try { await PiegeLivraisonInterneUiaAsync(ctx); }
        finally { await PiegeLatenceUiaAsync(ctx); }
    }

    private static async System.Threading.Tasks.Task PiegeLivraisonInterneUiaAsync(
        ContexteScenario ctx)
    {
        var chrono = Stopwatch.StartNew();
        RichTextBoxCustom? rtb = null;
        try
        {
            JournaliserEnvPalier0(ctx);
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
    // ===== Piège PIEGE-LATENCE-UIA (lot 261, journal-seul) =====
    // Rapport UIA lot 261 : levée librairie prouvée au tick,
    // arrivée au handler retardée de 4-8 s en local (12
    // clients externes, burst de 12 à la vidange), < 300 ms
    // au CI (auditeur unique). Quatre bras sur contrôles
    // dédiés (RichTextBox badge point ItemStatus + TagBox
    // Value, mutés ensemble à chaque bras), handler qui
    // enregistre chaque arrivée horodatée avec anciennes/
    // nouvelles valeurs (journalisées par le fil UI : le
    // handler peut tourner hors fil UI, ctx.Journal n'est
    // pas prouvé thread-safe) :
    //  1-calme : 1 mutation, attente 20 s max sondage 50 ms ;
    //  2-burst : ajout/retrait de 200 enfants (churn peers),
    //    mutation témoin immédiate après retrait ;
    //  3-client-lent : abonné supplémentaire même élément
    //    dont le handler bloque 2 s (Thread.Sleep), abonné
    //    avant le témoin ; si le callback tombe sur le fil
    //    UI, le sleep est sauté (jamais bloquer le fil UI)
    //    et le bras est journalisé non discriminant ;
    //  4-abonnes-12 : 12 abonnés Descendants sur la racine
    //    fenêtre, large liste de propriétés, avant le témoin.
    // Auditeurs EventMap avant/après chaque bras, durée
    // Remove, arrivées fantômes relues >= 5 s après chaque
    // Remove (une seule attente finale bornée : le dernier
    // Remove + 5 s, les précédents ont donc >= 5 s).
    // Aucune assertion, aucun plafond touché, temps exclu.
    // Bornes partout : attente mutation->arrivée 20 s/bras,
    // pompe bornée 5 s, abonnements 12 bornés 15 s, Remove
    // du client lent sur thread dédié Join 5 s, abandon
    // propre journalisé par bras (un bras qui jette ne tue
    // pas les suivants ni le scénario).
    private sealed class ArriveeLatence
    {
        internal long Ms;
        internal int ProprieteId;
        internal string Ancien = "";
        internal string Nouveau = "";
        internal int Thread;
    }

    private sealed class EnregistreurLatence
    {
        internal readonly object Verrou = new();
        internal readonly List<ArriveeLatence> Arrivees = new();
        internal bool Retire;
        internal long RetireMs = -1;
        internal int Fantomes;
    }

    private sealed class EtatClientLentLatence
    {
        internal int Invocations;
        internal volatile int Thread = -1;
        internal volatile bool SurFilUi;
        internal volatile bool ADormi;
    }

    private static async System.Threading.Tasks.Task<bool> PomperBorneeLatenceAsync(
        ContexteScenario ctx, int borneMs)
    {
        try
        {
            System.Threading.Tasks.Task pompe = ctx.PomperAsync();
            // Pompe abandonnée à la borne : son exception
            // éventuelle ne doit pas remonter en non observée.
            _ = pompe.ContinueWith(t => { _ = t.Exception; },
                System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            System.Threading.Tasks.Task fini = await System.Threading.Tasks.Task.WhenAny(
                pompe, System.Threading.Tasks.Task.Delay(borneMs));
            return fini == pompe;
        }
        catch { return false; }
    }

    private static AutomationElement RacineFenetreLatence(AutomationElement element)
    {
        try
        {
            AutomationElement courant = element;
            for (int i = 0; i < 12; i++)
            {
                AutomationElement? parent = TreeWalker.RawViewWalker.GetParent(courant);
                if (parent == null) break;
                string classeParent = "";
                try { classeParent = parent.Current.ClassName ?? ""; }
                catch { /* lecture au mieux */ }
                // #32769 = bureau : courant est la fenêtre racine.
                if (classeParent == "#32769") break;
                courant = parent;
            }
            return courant;
        }
        catch { return element; }
    }

    internal static async System.Threading.Tasks.Task PiegeLatenceUiaAsync(
        ContexteScenario ctx)
    {
        var chrono = Stopwatch.StartNew();
        RichTextBoxCustom? rtb = null;
        TagBoxCustom? tags = null;
        System.Windows.Controls.StackPanel? conteneurBurst = null;
        var enregistreurs =
            new List<(string Bras, EnregistreurLatence Enregistreur, long MutationMs)>();
        var latences = new List<(string Bras, long LatenceMs)>();
        try
        {
            ctx.Journal("PIEGE-LATENCE-UIA lectures pré-enregistrées : bras2-burst latence >= bras1-calme + 2000 ms -> backlog du cœur natif sous burst structurel ; latences égales et < 500 ms -> épisode non reproduit, conserver le piège ; bras3-client-lent témoin retardé ~2000 ms -> blocage en tête de file par un client lent (transposable aux clients externes), témoin rapide -> file par client, retard local ailleurs (charge machine/échantillonnage), lentSurFilUi=true -> bras non discriminant (sleep sauté, jamais bloquer le fil UI) ; bras4-abonnes-12 latence >> bras1 -> coût de distribution, sinon nombre d'abonnés seul innocent ; fantomes > 0 après Remove -> retard confirmé, 0 arrivée en 20 s et fantomes=0 -> perte/appariement ; journal-seul, temps exclu, aucune assertion, aucun plafond touché");
            rtb = new RichTextBoxCustom { Width = 420, Height = 140, UiLanguage = "fr", BadgeText = "" };
            AutomationProperties.SetAutomationId(rtb, "PIEGE-LATENCE-RTB");
            tags = new TagBoxCustom { Width = 420 };
            tags.Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "alpha" };
            AutomationProperties.SetAutomationId(tags, "PIEGE-LATENCE-TAGS");
            ctx.Zone.Children.Add(rtb);
            ctx.Zone.Children.Add(tags);
            await PomperBorneeLatenceAsync(ctx, 5000);
            AutomationElement? elementRtb = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty,
                    "PIEGE-LATENCE-RTB"));
            AutomationElement? elementTags = AutomationElement.RootElement.FindFirst(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty,
                    "PIEGE-LATENCE-TAGS"));
            if (elementRtb == null || elementTags == null)
            {
                ctx.Journal($"PIEGE-LATENCE-UIA element client introuvable (rtb={elementRtb != null} tags={elementTags != null}) — piège abandonné (journal-seul)");
                return;
            }
            RichTextBoxCustom rtbTemoin = rtb!;
            TagBoxCustom tagsTemoin = tags!;
            AutomationElement elementRtbTemoin = elementRtb;
            AutomationElement elementTagsTemoin = elementTags;
            int threadUi = System.Threading.Thread.CurrentThread.ManagedThreadId;
            bool langueFr = true;
            bool tagBetaPresent = false;

            string TexteValeurLatence(object? valeur)
            {
                try
                {
                    if (valeur == null) return "null";
                    string texte = valeur as string ?? valeur.ToString() ?? "null";
                    return texte.Length <= 80 ? texte : texte.Substring(0, 80) + "...";
                }
                catch { return "n/d"; }
            }

            AutomationPropertyChangedEventHandler HandlerLatence(EnregistreurLatence enr) =>
                (s, e) =>
                {
                    try
                    {
                        var arrivee = new ArriveeLatence
                        {
                            Ms = chrono.ElapsedMilliseconds,
                            ProprieteId = e.Property.Id,
                            Ancien = TexteValeurLatence(e.OldValue),
                            Nouveau = TexteValeurLatence(e.NewValue),
                            Thread = System.Threading.Thread.CurrentThread.ManagedThreadId,
                        };
                        lock (enr.Verrou)
                        {
                            enr.Arrivees.Add(arrivee);
                            if (enr.Retire) enr.Fantomes++;
                        }
                    }
                    catch { /* journal-seul : jamais de levée vers le cœur */ }
                };

            long PremiereLatenceItemStatus(EnregistreurLatence enr, long mutationMs)
            {
                lock (enr.Verrou)
                {
                    foreach (ArriveeLatence arrivee in enr.Arrivees)
                    {
                        if (arrivee.ProprieteId == AutomationElement.ItemStatusProperty.Id)
                            return arrivee.Ms - mutationMs;
                    }
                }
                return -1;
            }

            void JournaliserArrivees(string bras, EnregistreurLatence enr, long mutationMs)
            {
                List<ArriveeLatence> copie;
                lock (enr.Verrou) copie = new List<ArriveeLatence>(enr.Arrivees);
                if (copie.Count == 0)
                {
                    ctx.Journal($"PIEGE-LATENCE-UIA bras {bras} arrivées : aucune en 20000 ms (retard > borne ou perte, voir fantomes)");
                    return;
                }
                for (int i = 0; i < copie.Count; i++)
                {
                    ArriveeLatence a = copie[i];
                    string propriete = a.ProprieteId == AutomationElement.ItemStatusProperty.Id
                        ? "ItemStatus"
                        : a.ProprieteId == ValuePattern.ValueProperty.Id ? "Value" : "autre";
                    ctx.Journal($"PIEGE-LATENCE-UIA bras {bras} arrivée #{i + 1} latenceMs={a.Ms - mutationMs} propriete={propriete} proprieteId={a.ProprieteId} ancien=[{a.Ancien}] nouveau=[{a.Nouveau}] threadHandler={a.Thread}");
                }
            }

            long MuterTemoin()
            {
                long t0 = chrono.ElapsedMilliseconds;
                rtbTemoin.UiLanguage = langueFr ? "de" : "fr";
                langueFr = !langueFr;
                if (tagsTemoin.Tags != null)
                {
                    if (tagBetaPresent) tagsTemoin.Tags.Remove("beta");
                    else tagsTemoin.Tags.Add("beta");
                    tagBetaPresent = !tagBetaPresent;
                }
                return t0;
            }

            async System.Threading.Tasks.Task<long> MesurerBrasLatenceAsync(
                string nom,
                System.Func<System.Threading.Tasks.Task>? preparer,
                System.Action? nettoyer,
                bool abonnerTemoinAvantPreparation)
            {
                if (ctx.Annulation.IsCancellationRequested)
                {
                    ctx.Journal($"PIEGE-LATENCE-UIA bras {nom} abandonné : annulation du scénario (journal-seul)");
                    return -1;
                }
                var enr = new EnregistreurLatence();
                AutomationPropertyChangedEventHandler handler = HandlerLatence(enr);
                long mutationMs = -1;
                long latence = -1;
                bool abonne = false;
                try
                {
                    (int auditeursAvant, string dumpAvant) = AuditeursPropertyChanged();
                    ctx.Journal($"PIEGE-LATENCE-UIA bras {nom} début : auditeursAvant={auditeursAvant} dump=[{dumpAvant}] threadUi={threadUi}");
                    void AbonnerTemoin()
                    {
                        var chronoAbo = Stopwatch.StartNew();
                        Automation.AddAutomationPropertyChangedEventHandler(elementRtbTemoin,
                            TreeScope.Element, handler, AutomationElement.ItemStatusProperty);
                        Automation.AddAutomationPropertyChangedEventHandler(elementTagsTemoin,
                            TreeScope.Element, handler, ValuePattern.ValueProperty);
                        chronoAbo.Stop();
                        abonne = true;
                        ctx.Journal($"PIEGE-LATENCE-UIA bras {nom} abonnement témoin : dureeMs={chronoAbo.ElapsedMilliseconds}");
                    }
                    if (abonnerTemoinAvantPreparation) AbonnerTemoin();
                    if (preparer != null) await preparer();
                    if (!abonne) AbonnerTemoin();
                    mutationMs = MuterTemoin();
                    enregistreurs.Add((nom, enr, mutationMs));
                    ctx.Journal($"PIEGE-LATENCE-UIA bras {nom} mutation témoin à {mutationMs} ms (RTB UiLanguage + TagBox Tags), attente max 20000 ms sondage 50 ms");
                    var chronoPompe = Stopwatch.StartNew();
                    bool pompeOk = await PomperBorneeLatenceAsync(ctx, 5000);
                    chronoPompe.Stop();
                    ctx.Journal($"PIEGE-LATENCE-UIA bras {nom} pompe après mutation : pompeOk={pompeOk} dureePompeMs={chronoPompe.ElapsedMilliseconds} latenceItemStatusMs={PremiereLatenceItemStatus(enr, mutationMs)}");
                    long echeance = mutationMs + 20000;
                    while (PremiereLatenceItemStatus(enr, mutationMs) < 0
                        && chrono.ElapsedMilliseconds < echeance
                        && !ctx.Annulation.IsCancellationRequested)
                    {
                        await System.Threading.Tasks.Task.Delay(50);
                    }
                    latence = PremiereLatenceItemStatus(enr, mutationMs);
                    if (latence >= 0 && chrono.ElapsedMilliseconds < mutationMs + 19500)
                    {
                        // Stabilisation courte : capter doublons
                        // et arrivée TagBox en rafale.
                        await System.Threading.Tasks.Task.Delay(500);
                    }
                    JournaliserArrivees(nom, enr, mutationMs);
                }
                catch (Exception ex)
                {
                    ctx.Journal($"PIEGE-LATENCE-UIA bras {nom} abandon propre : {ex.GetType().Name} {ex.Message} (journal-seul, verdict inchangé)");
                }
                finally
                {
                    long dureeRemoveMs = -1;
                    if (abonne)
                    {
                        var chronoRemove = Stopwatch.StartNew();
                        try { Automation.RemoveAutomationPropertyChangedEventHandler(elementRtbTemoin, handler); }
                        catch { /* retrait au mieux */ }
                        try { Automation.RemoveAutomationPropertyChangedEventHandler(elementTagsTemoin, handler); }
                        catch { /* retrait au mieux */ }
                        chronoRemove.Stop();
                        dureeRemoveMs = chronoRemove.ElapsedMilliseconds;
                        lock (enr.Verrou)
                        {
                            enr.Retire = true;
                            enr.RetireMs = chrono.ElapsedMilliseconds;
                        }
                    }
                    if (nettoyer != null)
                    {
                        try { nettoyer(); }
                        catch (Exception ex)
                        {
                            ctx.Journal($"PIEGE-LATENCE-UIA bras {nom} nettoyage en échec : {ex.GetType().Name} {ex.Message} (journal-seul)");
                        }
                    }
                    try
                    {
                        (int auditeursApres, string dumpApres) = AuditeursPropertyChanged();
                        ctx.Journal($"PIEGE-LATENCE-UIA bras {nom} fin : latenceItemStatusMs={latence} dureeRemoveMs={dureeRemoveMs} auditeursApres={auditeursApres} dump=[{dumpApres}]");
                    }
                    catch { /* journal-seul : le bras suivant part quand même */ }
                }
                latences.Add((nom, latence));
                return latence;
            }

            // Bras 1 : calme.
            await MesurerBrasLatenceAsync("1-calme", null, null, false);

            // Bras 2 : burst structurel 200 enfants, témoin
            // abonné avant le burst pour muter immédiatement
            // après le retrait (file encore chaude).
            await MesurerBrasLatenceAsync("2-burst",
                async () =>
                {
                    var chronoBurst = Stopwatch.StartNew();
                    conteneurBurst = new System.Windows.Controls.StackPanel();
                    ctx.Zone.Children.Add(conteneurBurst);
                    for (int i = 0; i < 200; i++)
                    {
                        conteneurBurst.Children.Add(new System.Windows.Controls.Button
                        {
                            Content = $"burst{i}",
                            Width = 24,
                            Height = 12,
                        });
                    }
                    bool pompeOk = await PomperBorneeLatenceAsync(ctx, 5000);
                    int enfantsPeer = -1;
                    try
                    {
                        enfantsPeer = FrameworkElementAutomationPeer
                            .FromElement(conteneurBurst)?.GetChildren().Count ?? -1;
                    }
                    catch { /* churn au mieux */ }
                    conteneurBurst.Children.Clear();
                    chronoBurst.Stop();
                    ctx.Journal($"PIEGE-LATENCE-UIA bras 2-burst burst : enfants=200 enfantsPeer={enfantsPeer} pompeOk={pompeOk} dureeBurstMs={chronoBurst.ElapsedMilliseconds} mutation témoin immédiate après retrait");
                },
                () =>
                {
                    if (conteneurBurst != null)
                    {
                        ctx.Zone.Children.Remove(conteneurBurst);
                        conteneurBurst = null;
                    }
                },
                true);

            // Bras 3 : client lent bloquant 2 s, abonné avant
            // le témoin. Sleep seulement hors fil UI.
            var etatLent = new EtatClientLentLatence();
            AutomationPropertyChangedEventHandler handlerLent = (s, e) =>
            {
                try
                {
                    if (e.Property != AutomationElement.ItemStatusProperty) return;
                    if (System.Threading.Interlocked.Increment(ref etatLent.Invocations) != 1)
                        return;
                    etatLent.Thread = System.Threading.Thread.CurrentThread.ManagedThreadId;
                    if (etatLent.Thread == threadUi)
                    {
                        etatLent.SurFilUi = true;
                        return;
                    }
                    etatLent.ADormi = true;
                    System.Threading.Thread.Sleep(2000);
                }
                catch { /* journal-seul */ }
            };
            await MesurerBrasLatenceAsync("3-client-lent",
                () =>
                {
                    Automation.AddAutomationPropertyChangedEventHandler(elementRtbTemoin,
                        TreeScope.Element, handlerLent,
                        AutomationElement.ItemStatusProperty);
                    ctx.Journal("PIEGE-LATENCE-UIA bras 3-client-lent abonné lent posé avant le témoin (sleep 2000 ms hors fil UI seulement)");
                    return System.Threading.Tasks.Task.CompletedTask;
                },
                () =>
                {
                    // Remove sur thread dédié borné : il peut
                    // attendre la fin du sleep, jamais le fil UI.
                    var chronoRemoveLent = Stopwatch.StartNew();
                    string erreurRemoveLent = "";
                    var threadRetrait = new System.Threading.Thread(() =>
                    {
                        try
                        {
                            Automation.RemoveAutomationPropertyChangedEventHandler(
                                elementRtbTemoin, handlerLent);
                        }
                        catch (Exception ex) { erreurRemoveLent = ex.GetType().Name; }
                    });
                    threadRetrait.SetApartmentState(System.Threading.ApartmentState.MTA);
                    threadRetrait.IsBackground = true;
                    threadRetrait.Start();
                    bool retireOk = threadRetrait.Join(5000);
                    chronoRemoveLent.Stop();
                    ctx.Journal($"PIEGE-LATENCE-UIA bras 3-client-lent lent : invocations={etatLent.Invocations} thread={etatLent.Thread} surFilUi={etatLent.SurFilUi} aDormi2s={etatLent.ADormi} dureeRemoveLentMs={chronoRemoveLent.ElapsedMilliseconds} retireOk={retireOk} erreur=[{erreurRemoveLent}]");
                },
                false);

            // Bras 4 : 12 abonnés Descendants racine fenêtre.
            var compteurs12 = new int[12];
            var handlers12 = new List<AutomationPropertyChangedEventHandler>();
            AutomationElement? racine12 = null;
            await MesurerBrasLatenceAsync("4-abonnes-12",
                () =>
                {
                    var chronoAbo12 = Stopwatch.StartNew();
                    racine12 = RacineFenetreLatence(elementRtbTemoin);
                    string classeRacine = "n/d";
                    try { classeRacine = racine12.Current.ClassName ?? "n/d"; }
                    catch { /* lecture au mieux */ }
                    var proprietes12 = new AutomationProperty[]
                    {
                        AutomationElement.NameProperty,
                        AutomationElement.ItemStatusProperty,
                        AutomationElement.HelpTextProperty,
                        AutomationElement.AutomationIdProperty,
                        AutomationElement.ClassNameProperty,
                        AutomationElement.ControlTypeProperty,
                        AutomationElement.LocalizedControlTypeProperty,
                        AutomationElement.IsEnabledProperty,
                        AutomationElement.IsOffscreenProperty,
                        AutomationElement.HasKeyboardFocusProperty,
                        AutomationElement.IsKeyboardFocusableProperty,
                        AutomationElement.IsRequiredForFormProperty,
                        AutomationElement.BoundingRectangleProperty,
                        AutomationElement.FrameworkIdProperty,
                        AutomationElement.ItemTypeProperty,
                        ValuePattern.ValueProperty,
                    };
                    for (int i = 0; i < 12; i++)
                    {
                        if (chronoAbo12.ElapsedMilliseconds > 15000)
                        {
                            ctx.Journal($"PIEGE-LATENCE-UIA bras 4-abonnes-12 abonnements abandonnés à {i}/12 : borne 15000 ms dépassée (journal-seul)");
                            break;
                        }
                        int index = i;
                        AutomationPropertyChangedEventHandler h12 = (s, e) =>
                            System.Threading.Interlocked.Increment(ref compteurs12[index]);
                        Automation.AddAutomationPropertyChangedEventHandler(racine12,
                            TreeScope.Descendants, h12, proprietes12);
                        handlers12.Add(h12);
                    }
                    chronoAbo12.Stop();
                    ctx.Journal($"PIEGE-LATENCE-UIA bras 4-abonnes-12 abonnés posés : nombre={handlers12.Count} racineClasse=[{classeRacine}] proprietes={proprietes12.Length} dureeAbonnementsMs={chronoAbo12.ElapsedMilliseconds}");
                    return System.Threading.Tasks.Task.CompletedTask;
                },
                () =>
                {
                    var chronoRemove12 = Stopwatch.StartNew();
                    if (racine12 != null)
                    {
                        foreach (AutomationPropertyChangedEventHandler h12 in handlers12)
                        {
                            try
                            {
                                Automation.RemoveAutomationPropertyChangedEventHandler(
                                    racine12, h12);
                            }
                            catch { /* retrait au mieux */ }
                        }
                    }
                    chronoRemove12.Stop();
                    int total12 = 0;
                    foreach (int c in compteurs12) total12 += c;
                    ctx.Journal($"PIEGE-LATENCE-UIA bras 4-abonnes-12 retraits : nombre={handlers12.Count} dureeRemove12Ms={chronoRemove12.ElapsedMilliseconds} evenementsRecusTotal={total12} parAbonne=[{string.Join(",", compteurs12)}]");
                },
                false);

            // Arrivées fantômes : relues >= 5 s après chaque
            // Remove (attente finale bornée sur le dernier).
            if (enregistreurs.Count > 0 && !ctx.Annulation.IsCancellationRequested)
            {
                long dernierRetireMs = -1;
                foreach ((string _, EnregistreurLatence enrF, long _) in enregistreurs)
                {
                    long retireMs;
                    lock (enrF.Verrou) retireMs = enrF.RetireMs;
                    if (retireMs > dernierRetireMs) dernierRetireMs = retireMs;
                }
                long attenteFantomeMs = dernierRetireMs + 5000 - chrono.ElapsedMilliseconds;
                if (attenteFantomeMs > 0)
                {
                    await System.Threading.Tasks.Task.Delay(
                        (int)Math.Min(attenteFantomeMs, 5000));
                }
                foreach ((string brasF, EnregistreurLatence enrF, long mutationF) in enregistreurs)
                {
                    int fantomes;
                    int arriveesTotales;
                    long retireMs;
                    lock (enrF.Verrou)
                    {
                        fantomes = enrF.Fantomes;
                        arriveesTotales = enrF.Arrivees.Count;
                        retireMs = enrF.RetireMs;
                    }
                    ctx.Journal($"PIEGE-LATENCE-UIA bras {brasF} fantomes={fantomes} arriveesTotales={arriveesTotales} mutationMs={mutationF} delaiDepuisRemoveMs={(retireMs < 0 ? -1 : chrono.ElapsedMilliseconds - retireMs)}");
                }
            }

            long LatenceDe(string bras)
            {
                foreach ((string b, long l) in latences)
                    if (b == bras) return l;
                return -1;
            }
            var morceauxSynthese = new List<string>();
            foreach ((string b, long l) in latences)
                morceauxSynthese.Add($"{b}={l}ms");
            long calme = LatenceDe("1-calme");
            string ecarts = calme < 0 ? "écarts n/d (bras1 sans arrivée)"
                : $"écart burst-calme={(LatenceDe("2-burst") < 0 ? -1 : LatenceDe("2-burst") - calme)}ms écart lent-calme={(LatenceDe("3-client-lent") < 0 ? -1 : LatenceDe("3-client-lent") - calme)}ms écart abonnes12-calme={(LatenceDe("4-abonnes-12") < 0 ? -1 : LatenceDe("4-abonnes-12") - calme)}ms";
            ctx.Journal($"PIEGE-LATENCE-UIA synthèse latences ItemStatus : [{string.Join(" ", morceauxSynthese)}] {ecarts} (lectures pré-enregistrées en tête du piège, aucune assertion)");
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-LATENCE-UIA échec du piège (journal-seul, verdict inchangé) : {ex.GetType().Name} {ex.Message}");
        }
        finally
        {
            if (conteneurBurst != null) ctx.Zone.Children.Remove(conteneurBurst);
            if (rtb != null) ctx.Zone.Children.Remove(rtb);
            if (tags != null) ctx.Zone.Children.Remove(tags);
            chrono.Stop();
            ctx.ExclureTempsJournalSeul(chrono.ElapsedMilliseconds,
                "piège PIEGE-LATENCE-UIA 4 bras (après UIA-19)");
        }
    }
}
