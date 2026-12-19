using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using Controls = System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using CustomObjectWPF.Model;

using StressTest.Models;

namespace StressTest.Models.Scenarios;

// =====================================================================
// LOT 3 — Scénarios « Cycle de vie » (VIE-01 à VIE-11).
//
// Objectif : marteler les transitions — navigation, retrait pendant
// popup ouvert, bascules pendant édition, fermeture brutale, rafales
// d'événements, molette en tempête, retrait/ré-ajout, fenêtres
// ouvertes/fermées en boucle. Chaque scénario compte ses événements
// (compteurs exacts attendus) et vérifie l'absence de fuites par
// WeakReference + croissance mémoire nette après GC forcé.
// =====================================================================

// ---------------------------------------------------------------------
// Piège journal-seul VIE (2026-12-09) — rondes cadre extra après plateau
//
// Lecture seulement : après un nettoyage cadre terminé en plateau avec
// compte > 0 (règle « plateau 2 rondes » de
// ForcerNettoyageJusquaStableAsync, ScenarioBase.cs), exécute jusqu'à
// 3 rondes supplémentaires via la primitive publique
// ForcerNettoyageCadreAsync et journalise chaque ronde (compte après
// ronde + survivants nommés par le scénario appelant). Arrêt anticipé
// si compte = 0. Le compte verdict (pré-piège) n'est jamais modifié
// par ce helper : le retour est une lecture journal-seul, il
// n'alimente ni bissection ni assertion — chaque appelant conserve
// son compte pré-piège pour toutes ses décisions existantes.
//
// Seuils pré-enregistrés (écrits ici et journalisés au début du
// piège) : libération (compte 0) à une ronde extra 1..3 =
// expiration cadre bornée, règle d'arrêt « plateau 2 rondes »
// prématurée prouvée ; compte > 0 inchangé après 3 rondes extra =
// rétention réelle à investiguer côté librairie ; compte en baisse
// sans 0 = expiration lente, indéterminé (rondes supplémentaires
// requises).
// ---------------------------------------------------------------------
internal static class PiegeVieJournalSeul
{
    public static async Task<int> RondesExtraAsync(
        ContexteScenario ctx, string etiquette, int comptePrePiege,
        Func<int> compter, Action nommerSurvivants)
    {
        ctx.Journal($"{etiquette} seuils pré-enregistrés : libération (compte 0) à une ronde extra 1..3 = expiration cadre bornée, règle d'arrêt « plateau 2 rondes » prématurée prouvée ; compte > 0 inchangé après 3 rondes extra = rétention réelle à investiguer côté librairie ; compte en baisse sans 0 = expiration lente, indéterminé (rondes supplémentaires requises).");
        ctx.Journal($"{etiquette} début : compte pré-piège (verdict, inchangé par le piège) = {comptePrePiege} ; jusqu'à 3 rondes extra via ForcerNettoyageCadreAsync.");
        int compte = comptePrePiege;
        int rondeLiberation = 0;
        for (int ronde = 1; ronde <= 3 && compte > 0; ronde++)
        {
            await ctx.ForcerNettoyageCadreAsync();
            ctx.MemoireApresCollecte();
            compte = compter();
            ctx.Journal($"{etiquette} ronde extra {ronde}/3 : {compte} encore vivant(s) (pré-piège {comptePrePiege})");
            if (compte > 0) nommerSurvivants();
            if (compte == 0) rondeLiberation = ronde;
        }
        if (compte == 0)
            ctx.Journal($"{etiquette} lecture : libération à la ronde extra {rondeLiberation} — expiration cadre bornée, règle d'arrêt « plateau 2 rondes » prématurée prouvée.");
        else if (compte < comptePrePiege)
            ctx.Journal($"{etiquette} lecture : compte en baisse ({comptePrePiege} → {compte}) sans 0 après 3 rondes extra — expiration lente, indéterminé (rondes supplémentaires requises).");
        else
            ctx.Journal($"{etiquette} lecture : compte > 0 inchangé ({compte}) après 3 rondes extra — rétention réelle à investiguer côté librairie.");
        return compte;
    }
}

// ---------------------------------------------------------------------
// VIE-01 — Navigation aller/retour ×50
// ---------------------------------------------------------------------
public sealed class VieNavigation50 : ScenarioBase
{
    public override string Id => "VIE-01";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Navigation aller/retour ×50 (pages de contrôles mixtes)";
    public override string Controle => "Tous (pages de 30 contrôles)";
    public override string Description =>
        "Crée une page de 30 contrôles mixtes, l'affiche, la retire, ×50, avec bascule de thème toutes les 10 " +
        "navigations (les abonnements ThemeChanged vivent entre Loaded et Unloaded). À la fin : 0 instance vivante " +
        "par WeakReference et croissance mémoire post-settle ≤ 16 Mio (T+0 journalisé ; échauffement de 3 navigations avant mesure).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(240);
    // Audit SeuilLentMs 2026-12-06 : 50 navigations mesurées
    // 10 614 ms (round 5 complet) et 22 679 ms (journal
    // 20261206-084834) ; total 59 707 ms au journal 20261206,
    // le solde étant la bissection + les nettoyages cadre
    // (rondes journalisées, attentes de 450 ms par ronde).
    // Dominant : navigations (50 pages de 30 contrôles) puis
    // diagnostic de rétention. Seuil 30 000 conservé comme
    // porte : un Lent signale le chemin « survivants ».
    // Push 136 (2026-12-09) : le temps de bissection
    // (diagnostic journal-seul) est exclu de la durée jugée
    // — le seuil porte sur les navigations + nettoyage
    // principal, pas sur le diagnostic (~35 s au journal
    // local 13:29).
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        string? themeInitial = FabriqueStress.ThemeInitial();
        try
        {
            var references = new List<WeakReference<FrameworkElement>>();
            // Info-bulles désactivées dans la zone (traque VIE-01,
            // 2026-12-05) : PopupControlService (singleton du
            // Dispatcher) retient l'élément survolé dans un
            // emplacement unique — info-bulle en attente
            // (_pendingToolTip, minuteur InitialShowDelay) puis
            // courante (_currentToolTip : Owner + Binding.Source +
            // PlacementTarget vers l'élément). Le retrait de la
            // page déclenche un Synchronize AbsoluteMove ; si le
            // point souris ne touche plus rien, OnMouseMove est
            // sauté et l'attente survit, puis ShowDuration vaut
            // Int32.MaxValue : aucune expiration ne libère la
            // page, et le congédiement exige une entrée souris
            // (déplacement hors zone sûre, clic, Deactivate).
            // Sources WPF (PopupControlService.cs, MouseDevice.cs,
            // ToolTipService.cs) : la rétention ne dépend que de
            // la position de la souris — nondéterminisme que le
            // filet ne doit pas mesurer. ToolTipService.IsEnabled
            // à faux sur chaque élément (FindToolTipOwner refuse
            // l'élément) empêche toute création d'attente/courante :
            // le filet mesure les fuites de navigation de la
            // librairie, pas le service d'info-bulles du framework.
            // Au run du 2026-12-05 la souris était hors fenêtre
            // (DirectlyOver=null, fonds hit-testables) : cette
            // racine était morte ce jour-là ; la désactivation la
            // rend morte dans toutes les positions.
            ToolTipService.SetIsEnabled(ctx.Zone, false);

            // Échauffement : templates et caches statiques.
            // Fonction locale + tâche nullée (voir plus bas) : la
            // chaîne d'état async ne doit pas retenir la dernière
            // page d'échauffement dans la base mémoire.
            async Task Echauffement()
            {
                for (int i = 0; i < 3; i++)
                    await NaviguerAsync(ctx, references, i, null);
            }
            Task? tacheEchauffement = Echauffement();
            await tacheEchauffement;
            tacheEchauffement = null;
            long base0 = ctx.MemoireApresCollecte();
            references.Clear();
            ChronoAudit("Échauffement (3 navigations) + base mémoire");
            ctx.Journal($"Base après échauffement (3 navigations) : {FabriqueStress.Kio(base0)}");

            string[] noms = { "Dark", "Green", "Sunset", "Light" };
            // Rétention par la chaîne d'état async (cause prouvée
            // par l'histogramme round 2, VIE-01 : exactement UNE
            // page vivante, la dernière) : la machine à états du
            // scénario tient la tâche attendue, qui tient celle de
            // ChronometrerAsync, qui tient le lambda, qui tient la
            // dernière NaviguerAsync — dont le champ « page »
            // retient la page entière tant que le scénario roule.
            // Une fuite d'abonnement statique retiendrait les 50
            // pages. On casse la chaîne : fonction locale, tâche
            // nullée après await, avant le GC.
            async Task Navigations50()
            {
                await ctx.ChronometrerAsync("50 navigations aller/retour", async () =>
                {
                    for (int i = 0; i < 50; i++)
                    {
                        ctx.Annulation.ThrowIfCancellationRequested();
                        string? themePendant = i % 10 == 9 ? noms[(i / 10) % noms.Length] : null;
                        await NaviguerAsync(ctx, references, 100 + i, themePendant);
                        if (themePendant != null)
                            ctx.Journal($"Navigation {i + 1}/50 : thème basculé pendant l'affichage ({ThemeManager.CurrentName}), mémoire {FabriqueStress.Kio(ctx.Memoire())}");
                    }
                });
            }
            Task? tacheNavigations = Navigations50();
            await tacheNavigations;
            tacheNavigations = null;
            ChronoAudit("50 navigations aller/retour");

            await ctx.AttendreAsync(600); // laisse les minuteurs one-shot se terminer
            // Correctif 2026-12-04 (VIE-01 : 33 vivantes = exactement
            // une page, 49/50 collectées) : une fuite d'abonnement
            // statique retiendrait les 50 pages ; une seule page
            // retenue pointe une racine transitoire (focus clavier
            // ou souris sur un contrôle de la dernière page, tenue
            // par le périphérique d'entrée). On relâche le focus,
            // on pompe, puis on compte — et on journalise les types
            // vivants pour trancher au prochain run.
            Keyboard.ClearFocus();
            Mouse.Capture(null);
            // Round 5 (VIE-01) : Keyboard.Focus(Zone) échouait
            // en silence (Panel non focusable) — le focus
            // restait où il était. On focalise la fenêtre
            // (focusable, hors pages) pour vider le scope.
            Window.GetWindow(ctx.Zone)?.Focus();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(200);
            // Diagnostic d'index (2026-12-04, round 3) : les
            // références sont ajoutées page par page (33 par
            // page : page + défilement + panneau + 30
            // contrôles) ; l'indice i/33 nomme la page qui
            // survit. Dernière page seule = rétention
            // transitoire ; pages éparses = vraie fuite.
            void JournaliserDiagnostic()
            {
                var parType = new Dictionary<string, int>();
                var pages = new SortedSet<int>();
                for (int i = 0; i < references.Count; i++)
                {
                    if (references[i].TryGetTarget(out FrameworkElement? cible))
                    {
                        string nom = cible.GetType().Name;
                        parType[nom] = parType.TryGetValue(nom, out int n) ? n + 1 : 1;
                        pages.Add(i / 33);
                    }
                }
                ctx.Journal($"Types encore vivants : {string.Join(", ", parType.OrderByDescending(pa => pa.Value).Select(pa => $"{pa.Key}×{pa.Value}"))}");
                // Type dominant nommé (triage round 5) : les ×2
                // s'expliquent par la composition de la page
                // (défilement + doublons de la rotation 28 sur
                // 30 contrôles) — la racine retient le graphe
                // entier, l'histogramme seul ne la nomme pas ;
                // la bissection ci-dessous tranche par famille.
                if (parType.Count > 0)
                {
                    var dominant = parType.OrderByDescending(pa => pa.Value).First();
                    ctx.Journal($"Type dominant : {dominant.Key}×{dominant.Value} (graphe entier retenu, voir bissection)");
                }
                ctx.Journal($"Pages survivantes (indices 0..49) : {string.Join(", ", pages)}");
            }
            // Piège combiné push 136 (2026-12-09) :
            // survivants nommés (type + identité = page
            // d'origine) pour les rondes 3+ du nettoyage
            // cadre — le compte seul ne nommait pas le
            // détenteur (journal local 2026-12-09 13:29).
            string DecrireSurvivants()
            {
                var parType = new Dictionary<string, int>();
                var pages = new SortedSet<int>();
                for (int i = 0; i < references.Count; i++)
                {
                    if (references[i].TryGetTarget(out FrameworkElement? cible))
                    {
                        string nom = cible.GetType().Name;
                        parType[nom] = parType.TryGetValue(nom, out int n) ? n + 1 : 1;
                        pages.Add(i / 33);
                    }
                }
                return parType.Count == 0
                    ? "aucun"
                    : $"{string.Join(", ", parType.OrderByDescending(pa => pa.Value).Select(pa => $"{pa.Key}×{pa.Value}"))} ; pages {string.Join(", ", pages)}";
            }

            long apres = ctx.MemoireApresCollecte();
            int vivantes = FabriqueStress.CompterVivantes(references);
            ctx.Journal($"Instances de pages encore vivantes : {vivantes} / {references.Count}");
            if (vivantes > 0)
            {
                JournaliserDiagnostic();
                // Seconde collecte (2026-12-04, round 3) : une
                // rétention transitoire (pile MouseOver du
                // MouseDevice sur l'élément retiré, minuteur
                // one-shot) survit à la première collecte mais
                // pas à une invalidation du hit-test + pompe +
                // délai. Une vraie fuite d'abonnement survit
                // aux deux : le verdict porte sur la seconde,
                // les deux comptes sont journalisés.
                // Diagnostic souris (round 5) : nomme l'élément
                // survolé au moment du comptage. Les sources WPF
                // (MouseDevice.ReevaluateMouseOver planifié à
                // priorité Input au changement de parent visuel,
                // Synchronize au hit-test) montrent que les
                // pompes réévaluent déjà la pile MouseOver ; ce
                // journal prouvera au round 5 si la souris
                // retenait quelque chose.
                ctx.Journal($"Diagnostic souris : DirectlyOver = {Mouse.PrimaryDevice.DirectlyOver?.GetType().Name ?? "null"}");
                // Libération forcée de la pile souris (round 5) :
                // Collapsed retire la Zone du hit-test et
                // déclenche OnOverIsVisibleChanged →
                // réévaluation MouseOver au layout suivant
                // (sources WPF) ; restauration après pompage.
                ctx.Zone.Visibility = Visibility.Collapsed;
                ctx.Zone.UpdateLayout();
                await ctx.PomperAsync();
                ctx.Zone.Visibility = Visibility.Visible;
                await ctx.PomperAsync();
                ctx.Zone.IsHitTestVisible = false;
                await ctx.PomperAsync();
                ctx.Zone.IsHitTestVisible = true;
                await ctx.PomperAsync();
                await ctx.AttendreAsync(300);
                // Diagnostics de racine (round 5) : nommer
                // l'élément focalisé et l'élément survolé APRÈS
                // libération, et dire s'ils appartiennent à une
                // page survivante — la racine transitoire se
                // nomme elle-même au prochain run.
                IInputElement? focalise = Keyboard.FocusedElement;
                IInputElement? survole = Mouse.PrimaryDevice.DirectlyOver;
                bool DansPageSurvivante(IInputElement? element)
                {
                    if (element is not DependencyObject d) return false;
                    foreach (WeakReference<FrameworkElement> r in references)
                        if (r.TryGetTarget(out FrameworkElement? cible)
                            && (ReferenceEquals(cible, d)
                                || (d is Visual v && cible.IsAncestorOf(v))))
                            return true;
                    return false;
                }
                ctx.Journal($"Diagnostic racine : FocusedElement = {focalise?.GetType().Name ?? "null"}"
                    + $" (dans page survivante : {DansPageSurvivante(focalise)}) ; "
                    + $"DirectlyOver = {survole?.GetType().Name ?? "null"}"
                    + $" (dans page survivante : {DansPageSurvivante(survole)})");
                apres = ctx.MemoireApresCollecte();
                vivantes = FabriqueStress.CompterVivantes(references);
                ctx.Journal($"Seconde collecte : {vivantes} instance(s) encore vivante(s)");
                if (vivantes > 0) JournaliserDiagnostic();
                // Nettoyage cadre jusqu'à stabilité (triage run
                // 507d5b1) : un seul appel expirait ~1 page par
                // variante au journal 507d5b1 — la rétention
                // bornée du chemin ItemsControl expire
                // graduellement, une vraie fuite plafonne. Le
                // verdict porte sur le compte final : 0 =
                // rétention bornée expirée ; plateau > 0 =
                // fuite (voir ForcerNettoyageJusquaStableAsync).
                // Push 136 (2026-12-09) : plateau sur 3 rondes
                // sans progrès, minimum 4 rondes (bissection
                // locale 5, 5, 0 : le plateau sur 2 rondes
                // arrêtait avant l'expiration bornée) ;
                // survivants nommés aux rondes 3+.
                if (vivantes > 0)
                {
                    vivantes = await ctx.ForcerNettoyageJusquaStableAsync(
                        () => FabriqueStress.CompterVivantes(references),
                        decrireSurvivants: DecrireSurvivants);
                    apres = ctx.MemoireApresCollecte();
                    ChronoAudit("Collectes + nettoyage cadre jusqu'à stabilité");
                    ctx.Journal($"Après nettoyage cadre jusqu'à stabilité : {vivantes} instance(s) encore vivante(s)");
                    if (vivantes > 0) JournaliserDiagnostic();
                }
                // Piège journal-seul VIE-01 (2026-12-09) :
                // après le plateau du nettoyage principal
                // (33/1650 en local), rondes cadre extra +
                // état auditeurs UIA. Lecture seulement :
                // « vivantes » (compte verdict pré-piège)
                // n'est pas touchée — la bissection ci-dessous
                // reste conditionnée à ce compte comme
                // aujourd'hui, même si le piège libère les
                // pages avant elle. Temps du piège mesuré au
                // Stopwatch brut et exclu de la durée jugée
                // (patron ExclureTempsJournalSeul, aucun
                // Chronometrer dans le bloc exclu). Lectures
                // auditeurs neutres (patron
                // Performance.cs:428-430) : ListenerExists +
                // peer déjà présent sur la fenêtre hôte,
                // aucun GetChildren (non neutre).
                if (vivantes > 0)
                {
                    var chronoPiegeVie01 = System.Diagnostics.Stopwatch.StartNew();
                    bool auditeurStructurePiege = AutomationPeer.ListenerExists(AutomationEvents.StructureChanged);
                    bool auditeurProprietePiege = AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged);
                    Window? fenetreHotePiege = Window.GetWindow(ctx.Zone);
                    bool peerFenetreHotePiege = fenetreHotePiege != null
                        && FrameworkElementAutomationPeer.FromElement(fenetreHotePiege) != null;
                    ctx.Journal($"PIEGE-VIE01 auditeurs UIA : auditeurStructure={auditeurStructurePiege}, auditeurPropriete={auditeurProprietePiege}, peerFenetreHote={peerFenetreHotePiege} (lectures neutres, aucun GetChildren)");
                    int comptePiegeVie01 = await PiegeVieJournalSeul.RondesExtraAsync(
                        ctx, "PIEGE-VIE01", vivantes,
                        () => FabriqueStress.CompterVivantes(references),
                        JournaliserDiagnostic);
                    // Piège discriminant push 144 (journal-
                    // seul) : nomme le détenteur si les pages
                    // survivent — état des caches de peers
                    // épheméron des ComboBox/ListBox
                    // survivants (comptes de tables, ticks
                    // planifiés, enfants matérialisés) et
                    // racinage des items (chaînes internées =
                    // racinées par le runtime). Lecture par
                    // réflexion du peer existant seulement
                    // (champ UIElement, aucune création,
                    // aucun GetChildren).
                    try
                    {
                        var bf144 = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                        object? PeerExistant144(FrameworkElement el)
                        {
                            try
                            {
                                return typeof(UIElement).GetField("_automationPeer", bf144)?.GetValue(el)
                                    ?? typeof(UIElement).GetField("_peer", bf144)?.GetValue(el);
                            }
                            catch { return null; }
                        }
                        int CompteTable144(object? table)
                        {
                            if (table is not System.Collections.IEnumerable enumerable) return -1;
                            int n = 0;
                            foreach (object? _ in enumerable) n++;
                            return n;
                        }
                        int combos144 = 0, listes144 = 0, combosTable144 = 0, listesTable144 = 0, ticks144 = 0, itemsInternes144 = 0, details144 = 0;
                        foreach (WeakReference<FrameworkElement> r144 in references)
                        {
                            if (!r144.TryGetTarget(out FrameworkElement? cible144)) continue;
                            if (cible144 is ComboBoxCustom combo144)
                            {
                                combos144++;
                                object? peer144 = PeerExistant144(combo144);
                                int entrees144 = peer144 != null
                                    ? CompteTable144(peer144.GetType().GetField("_peersParItem", bf144)?.GetValue(peer144)) : -1;
                                bool tick144 = peer144?.GetType().GetField("_elagagePlanifie", bf144)?.GetValue(peer144) is true;
                                bool mat144 = peer144?.GetType().GetField("_enfantsMaterialises", bf144)?.GetValue(peer144) is true;
                                if (entrees144 > 0) combosTable144++;
                                if (tick144) ticks144++;
                                if (combo144.ItemsSource is System.Collections.IEnumerable src144)
                                    foreach (object? it144 in src144)
                                        if (it144 is string s144 && string.IsInterned(s144) != null) itemsInternes144++;
                                if (details144 < 3)
                                {
                                    details144++;
                                    ctx.Journal($"PIEGE-144 VIE-01 ComboBox survivant : peer={(peer144 != null)}, peersParItem={entrees144}, elagagePlanifie={tick144}, enfantsMaterialises={mat144}, IsLoaded={combo144.IsLoaded}");
                                }
                            }
                            else if (cible144 is ListBoxCustom liste144)
                            {
                                listes144++;
                                object? peer144 = PeerExistant144(liste144);
                                object? cache144 = peer144?.GetType().GetField("_peersParReference", bf144)?.GetValue(peer144);
                                int entrees144 = cache144 != null
                                    ? CompteTable144(cache144.GetType().GetField("_table", bf144)?.GetValue(cache144)) : -1;
                                bool tick144 = cache144?.GetType().GetField("_purgePlanifiee", bf144)?.GetValue(cache144) is true;
                                if (entrees144 > 0) listesTable144++;
                                if (tick144) ticks144++;
                                if (liste144.ItemsSource is System.Collections.IEnumerable src144)
                                    foreach (object? it144 in src144)
                                        if (it144 is string s144 && string.IsInterned(s144) != null) itemsInternes144++;
                                if (details144 < 6)
                                {
                                    details144++;
                                    ctx.Journal($"PIEGE-144 VIE-01 ListBox survivant : peer={(peer144 != null)}, cachePeers={entrees144}, purgePlanifiee={tick144}, IsLoaded={liste144.IsLoaded}");
                                }
                            }
                        }
                        ctx.Journal($"PIEGE-144 VIE-01 bilan : ComboBox survivants={combos144} (table>0 : {combosTable144}), ListBox survivants={listes144} (table>0 : {listesTable144}), ticks planifiés={ticks144}, items internés racinés={itemsInternes144}");
                    }
                    catch (Exception ex144) { ctx.Journal($"PIEGE-144 VIE-01 : lecture levée {ex144.GetType().Name}"); }
                    ctx.Journal($"PIEGE-VIE01 fin rondes extra : compte piège {comptePiegeVie01} ; compte verdict pré-piège conservé = {vivantes} (bissection et assertions inchangées)");
                    chronoPiegeVie01.Stop();
                    ctx.ExclureTempsJournalSeul(chronoPiegeVie01.ElapsedMilliseconds, "VIE-PIEGE VIE-01 rondes extra après plateau + auditeurs UIA");
                }
            }

            // Bissection (triage round 5, VIE-01 ANOMALIE
            // persistante : 33 vivantes = page 49 entière aux
            // deux collectes, FocusedElement=MainWindow et
            // DirectlyOver=null — focus et souris éliminés par
            // le diagnostic racine ; PERF-10 passe avec les
            // mêmes mixtes déconnectés d'un panneau vivant).
            // L'élimination par le code laisse la racine hors
            // des abonnements connus (ThemeChanged équilibré
            // Loaded/Unloaded, suivi popup fermé hors
            // ouverture, aucun timer démarré, champs async de
            // NaviguerAsync nullés) : on nomme donc la famille
            // retentrice par construction — mêmes conteneurs
            // Traque du 2026-12-05 (éliminations prouvées par
            // les sources WPF, pas par raisonnement seul) :
            // LayoutManager draine ses files à chaque passe
            // (ReuseRequest nulle Target ; LayoutEventList est
            // une liste de WeakReference) ; ResourceReference-
            // Expression se désabonne de Freezable.Changed au
            // changement d'arbre logique (InvalidateMentorCache
            // -> StopListeningForFreezableChanges) et les
            // contextes Freezable en liste sont faibles
            // (FreezableContextPair.Owner) ; CommandManager et
            // AccessKeyManager ne retiennent que des
            // WeakReference ; MediaContext rend depuis la
            // racine et le cob d'un nœud retiré est supprimé
            // explicitement ; PopupControlService est mort
            // souris hors fenêtre et désactivé ci-dessus ;
            // chaîne async prouvée morte en IL (champs de
            // NaviguerAsync nullés avant la dernière attente) ;
            // balayages librairie complets (statiques sans
            // élément, += en cycles ou équilibrés, BeginInvoke
            // finis/coalescés, horloges gardées). PERF-10 passe
            // avec les mêmes mixtes : la racine restante est
            // donc liée aux conteneurs détruits, au retrait de
            // la racine de page, à la bascule répétée ou à
            // leur combinaison — les variantes ci-dessous
            // tranchent entre ces familles au prochain run.
            // (Grid + ScrollViewerCustom + StackPanel), 5
            // navigations par variante, GC forcé, comptage.
            // La variante qui retient désigne la racine au
            // prochain run ; le verdict reste porté par le
            // comptage principal ci-dessus.
            // Lecture journal-seul (2026-12-09) : durée
            // totale de la bissection existante, journalisée
            // après le bloc ci-dessous. Aucune exclusion :
            // ce temps reste inclus dans la durée jugée
            // (l'exclusion serait le correctif de mesure,
            // hors de ce patch).
            var chronoBissectionVie01 = System.Diagnostics.Stopwatch.StartNew();
            string resumeBissection = "";
            bool pariteProuvee = false;
            if (vivantes > 0)
            {
                // Push 136 (2026-12-09, décision Samuel) :
                // le temps de bissection est un diagnostic
                // journal-seul, pas le coût du scénario —
                // chronométré ici et exclu de la durée jugée
                // en fin de bloc (journal local 13:29 : ~35 s
                // de bissection comptées dans les 47 791 ms
                // jugés). Les 50 navigations et le nettoyage
                // principal ci-dessus restent jugés.
                var chronoBissection = System.Diagnostics.Stopwatch.StartNew();
                var variantes = new (string Nom, Func<List<FrameworkElement>> Fabrique, string? Theme)[]
                {
                    ("conteneurs seuls", () => new List<FrameworkElement>(), null),
                    ("mixtes sans thème", () =>
                    {
                        var liste = new List<FrameworkElement>();
                        for (int k = 0; k < 30; k++) liste.Add(FabriqueStress.CreerControleMixte(k));
                        return liste;
                    }, null),
                    // Piège combiné push 136 (2026-12-09) :
                    // trou nommé par l'analyse du journal
                    // local 13:29 — aucune variante ne
                    // reproduisait la combinaison complète
                    // (mixtes + bascule de thème répétée,
                    // bascule appliquée à chaque navigation
                    // de la variante). Si une rétention
                    // réelle vivait dans cette combinaison,
                    // cette variante la nomme.
                    ("mixtes avec thème", () =>
                    {
                        var liste = new List<FrameworkElement>();
                        for (int k = 0; k < 30; k++) liste.Add(FabriqueStress.CreerControleMixte(k));
                        return liste;
                    }, "Dark"),
                    ("RichTextBox seul", () => new List<FrameworkElement>
                    {
                        new RichTextBoxCustom { Width = 300, Height = 120, Text = "bissection" }
                    }, null),
                    ("ItemsControl (Combo+List)", () => new List<FrameworkElement>
                    {
                        new ComboBoxCustom { Width = 170, ItemsSource = new List<string> { "Alpha", "Bêta" }, SelectedIndex = 0 },
                        new ListBoxCustom { Width = 190, Height = 84, ItemsSource = new List<string> { "Ligne 1", "Ligne 2" } }
                    }, null),
                    // Piège combiné push 136 (2026-12-09) :
                    // ItemsControl + bascule de thème —
                    // l'autre moitié du trou de la bissection
                    // (analyse journal local 13:29) : la
                    // rétention bornée du chemin ItemsControl
                    // croisée avec les abonnements
                    // ThemeChanged, bascule à chaque
                    // navigation de la variante.
                    ("ItemsControl + thème", () => new List<FrameworkElement>
                    {
                        new ComboBoxCustom { Width = 170, ItemsSource = new List<string> { "Alpha", "Bêta" }, SelectedIndex = 0 },
                        new ListBoxCustom { Width = 190, Height = 84, ItemsSource = new List<string> { "Ligne 1", "Ligne 2" } }
                    }, "Dark"),
                    // Scission (2026-12-05) : nomme le contrôle
                    // retenteur. Run 507d5b1 : Combo, List (List)
                    // ET List (INCC) retentrices après un nettoyage
                    // — la théorie ViewManager (INCC exempté) est
                    // réfutée par les sources (vue→contrôle faible)
                    // comme par le journal. Les variantes natives
                    // ci-dessous (mêmes conteneurs, mêmes sources,
                    // contrôles du cadre) tranchent la parité : si
                    // le natif retient autant de pages après
                    // stabilisation, la rétention est celle du
                    // cadre, documentée comme parité (porte 1.0.0 :
                    // parité native documentée acceptée) ; si le
                    // natif expire à 0 et pas nous, la racine est
                    // dans notre chemin ItemsControl.
                    ("Combo seul", () => new List<FrameworkElement>
                    {
                        new ComboBoxCustom { Width = 170, ItemsSource = new List<string> { "Alpha", "Bêta" }, SelectedIndex = 0 }
                    }, null),
                    ("List seul (List)", () => new List<FrameworkElement>
                    {
                        new ListBoxCustom { Width = 190, Height = 84, ItemsSource = new List<string> { "Ligne 1", "Ligne 2" } }
                    }, null),
                    ("List seul (INCC)", () => new List<FrameworkElement>
                    {
                        new ListBoxCustom { Width = 190, Height = 84, ItemsSource = new System.Collections.ObjectModel.ObservableCollection<string> { "Ligne 1", "Ligne 2" } }
                    }, null),
                    // Sans source : aucun conteneur généré, aucune
                    // vue — si cette variante expire à 0 pendant
                    // que List (List) retient, le maillon est la
                    // génération de conteneurs / la vue, pas le
                    // contrôle seul.
                    ("List seul sans source", () => new List<FrameworkElement>
                    {
                        new ListBoxCustom { Width = 190, Height = 84 }
                    }, null),
                    ("ListBox natif (List)", () => new List<FrameworkElement>
                    {
                        new ListBox { Width = 190, Height = 84, ItemsSource = new List<string> { "Ligne 1", "Ligne 2" } }
                    }, null),
                    ("ListBox natif (INCC)", () => new List<FrameworkElement>
                    {
                        new ListBox { Width = 190, Height = 84, ItemsSource = new System.Collections.ObjectModel.ObservableCollection<string> { "Ligne 1", "Ligne 2" } }
                    }, null),
                    ("ComboBox natif (List)", () => new List<FrameworkElement>
                    {
                        new ComboBox { Width = 170, ItemsSource = new List<string> { "Alpha", "Bêta" }, SelectedIndex = 0 }
                    }, null),
                    ("Button + thème", () => new List<FrameworkElement>
                    {
                        new ButtonCustom { Content = "bissection", Width = 160 }
                    }, "Dark"),
                    // Famille descripteur présentateur (triage
                    // run 97c6278) : Button sans thème et les
                    // autres utilisateurs du sélecteur de
                    // contenu gardé (CheckBox, Card, Expander)
                    // seuls, sans bascule — le rétenteur nommé
                    // (AddValueChanged sans RemoveValueChanged,
                    // clé forte du descripteur) retenait chaque
                    // page portant un de ces contrôles, thème
                    // ou non. Après correctif : 0 page pour
                    // chaque variante.
                    ("Button sans thème", () => new List<FrameworkElement>
                    {
                        new ButtonCustom { Content = "bissection", Width = 160 }
                    }, null),
                    ("CheckBox seul", () => new List<FrameworkElement>
                    {
                        new CheckBoxCustom { Content = "bissection" }
                    }, null),
                    ("Card seul", () => new List<FrameworkElement>
                    {
                        new CardCustom { Content = "bissection", Width = 160, Height = 60 }
                    }, null),
                    ("Expander seul", () => new List<FrameworkElement>
                    {
                        new ExpanderCustom { Header = "bissection", Content = new TextBlock { Text = "contenu" }, Width = 200 }
                    }, null),
                    ("conteneurs + thème", () => new List<FrameworkElement>(), "Dark"),
                };
                // Comptes finaux en PAGES survivantes (les
                // variantes n'ont pas le même nombre de
                // références par page : la comparaison de parité
                // se fait en pages, pas en instances).
                var pagesFinales = new Dictionary<string, int>();
                foreach (var (nomVariante, fabrique, themeVariante) in variantes)
                {
                    var refsVariante = new List<WeakReference<FrameworkElement>>();
                    for (int nav = 0; nav < 5; nav++)
                        await NaviguerVarianteAsync(ctx, refsVariante, fabrique, themeVariante);
                    await ctx.AttendreAsync(300);
                    ctx.MemoireApresCollecte();
                    int vivantesVariante = FabriqueStress.CompterVivantes(refsVariante);
                    ctx.Journal($"Bissection [{nomVariante}] : {vivantesVariante} / {refsVariante.Count} vivante(s) après 5 navigations + GC");
                    // Nettoyage jusqu'à stabilité (triage run
                    // 507d5b1) : un seul appel expirait ~1 page ;
                    // la rétention bornée expire à 0 en quelques
                    // rondes, une vraie fuite plafonne.
                    // Push 137 (2026-12-09) : même plateau
                    // corrigé que le comptage principal
                    // (3 rondes sans progrès, minimum 4 ;
                    // bissection locale 5, 5, 0), maxRondes 5
                    // pour journaliser les rondes 3 à 5 du
                    // piège, survivants nommés par type.
                    if (vivantesVariante > 0)
                    {
                        string DecrireVariante()
                        {
                            var noms = new List<string>();
                            foreach (var r in refsVariante)
                                if (r.TryGetTarget(out FrameworkElement? e)) noms.Add(e.GetType().Name);
                            return noms.Count > 0
                                ? string.Join(", ", noms.GroupBy(n => n).Select(g => $"{g.Key}×{g.Count()}"))
                                : "aucun";
                        }
                        vivantesVariante = await ctx.ForcerNettoyageJusquaStableAsync(
                            () => FabriqueStress.CompterVivantes(refsVariante), maxRondes: 5,
                            decrireSurvivants: DecrireVariante);
                        ctx.Journal($"Bissection [{nomVariante}] après stabilisation : {vivantesVariante} / {refsVariante.Count} vivante(s)");
                    }
                    int refsParPage = Math.Max(1, refsVariante.Count / 5);
                    pagesFinales[nomVariante] = vivantesVariante / refsParPage;
                }
                // Parité native : une variante de la librairie
                // n'est « retentrice » que si elle garde PLUS de
                // pages que son équivalent natif après
                // stabilisation. Égalité > 0 = rétention du
                // cadre, documentée comme parité (pas une fuite
                // de la librairie).
                int PagesNatives(string nom) => pagesFinales.TryGetValue(nom, out int v) ? v : 0;
                int maxNatives = Math.Max(PagesNatives("ListBox natif (List)"),
                    Math.Max(PagesNatives("ListBox natif (INCC)"), PagesNatives("ComboBox natif (List)")));
                var contreparties = new Dictionary<string, string>
                {
                    ["List seul (List)"] = "ListBox natif (List)",
                    ["List seul (INCC)"] = "ListBox natif (INCC)",
                    ["Combo seul"] = "ComboBox natif (List)",
                };
                var retentrices = new List<string>();
                var parites = new List<string>();
                foreach (var (nomVariante, _, _) in variantes)
                {
                    if (nomVariante.Contains("natif")) continue;
                    int pages = PagesNatives(nomVariante);
                    if (pages == 0) continue;
                    int reference = contreparties.TryGetValue(nomVariante, out string? natif)
                        ? PagesNatives(natif) : maxNatives;
                    if (pages > reference) retentrices.Add($"{nomVariante} ({pages} page(s) > natif {reference})");
                    else parites.Add($"{nomVariante} ({pages} page(s) = natif)");
                }
                if (parites.Count > 0)
                    ctx.Journal($"Bissection parité native (rétention du cadre, pas de la librairie) : {string.Join(", ", parites)}");
                resumeBissection = retentrices.Count > 0
                    ? $" Bissection : variante(s) retentrice(s) au-delà du natif = {string.Join(", ", retentrices)}."
                    : parites.Count > 0
                        ? " Bissection : aucune variante au-delà du natif (rétention du cadre en parité native, voir journal)."
                        : " Bissection : aucune variante ne retient après stabilisation (racine liée à la combinaison complète ou à la bascule répétée).";
                ctx.Journal(resumeBissection.Trim());
                // Parité prouvée pour le verdict principal : la
                // variante mixtes (même composition que les
                // pages principales, sans bascule de thème) ne
                // garde pas plus de pages que le pire natif, et
                // aucune variante n'est retentrice au-delà du
                // natif. Le plateau principal est alors la
                // rétention du cadre, documentée — pas une
                // fuite de la librairie (porte 1.0.0 : parité
                // native documentée acceptée).
                pariteProuvee = retentrices.Count == 0
                    && PagesNatives("mixtes sans thème") <= maxNatives;
                // Push 136 (2026-12-09) : temps de
                // bissection journalisé à part et exclu de
                // la durée jugée (diagnostic journal-seul ;
                // le verdict Lent porte sur les navigations
                // et le nettoyage principal, jamais sur le
                // diagnostic).
                chronoBissection.Stop();
                ctx.ExclureTempsJournalSeul(chronoBissection.ElapsedMilliseconds, "bissection VIE-01 (diagnostic journal-seul, push 136)");
                ChronoAudit("Bissection VIE-01 (temps exclu de la jugée)");
            }
            if (vivantes > 0)
            {
                chronoBissectionVie01.Stop();
                ctx.Journal($"PIEGE-VIE01 durée bissection existante : {chronoBissectionVie01.ElapsedMilliseconds} ms, incluse dans la durée jugée (lecture journal-seul)");
            }
            // Variantes journal-seul VIE-01 (2026-12-09) :
            // les deux combinaisons absentes de la bissection
            // existante — « mixtes AVEC thème » (même
            // construction que « mixtes sans thème ») et
            // « ItemsControl + thème » (même construction
            // que « ItemsControl (Combo+List) »), chacune
            // avec bascule de thème répétée à chaque
            // navigation selon le patron de la variante
            // « Button + thème » (thème Dark appliqué
            // pendant l'affichage par NaviguerVarianteAsync).
            // Résultats journalisés au même format que les
            // variantes existantes ; ils ne nourrissent ni
            // pariteProuvee ni aucune assertion. Temps du
            // bloc mesuré au Stopwatch brut et exclu de la
            // durée jugée (aucun Chronometrer dans le bloc
            // exclu). Conditionnée au compte pré-piège
            // « vivantes », comme la bissection existante.
            if (vivantes > 0)
            {
                var chronoVariantesPiegeVie01 = System.Diagnostics.Stopwatch.StartNew();
                ctx.Journal("PIEGE-VIE01 variantes thème journal-seul : résultats journalisés seulement, ne nourrissent ni pariteProuvee ni aucune assertion ; bascule de thème répétée à chaque navigation (patron « Button + thème », thème Dark pendant l'affichage).");
                var variantesPiegeVie01 = new (string Nom, Func<List<FrameworkElement>> Fabrique, string? Theme)[]
                {
                    ("mixtes AVEC thème", () =>
                    {
                        var liste = new List<FrameworkElement>();
                        for (int k = 0; k < 30; k++) liste.Add(FabriqueStress.CreerControleMixte(k));
                        return liste;
                    }, "Dark"),
                    ("ItemsControl + thème", () => new List<FrameworkElement>
                    {
                        new ComboBoxCustom { Width = 170, ItemsSource = new List<string> { "Alpha", "Bêta" }, SelectedIndex = 0 },
                        new ListBoxCustom { Width = 190, Height = 84, ItemsSource = new List<string> { "Ligne 1", "Ligne 2" } }
                    }, "Dark"),
                };
                foreach (var (nomVariantePiege, fabriquePiege, themeVariantePiege) in variantesPiegeVie01)
                {
                    var refsVariantePiege = new List<WeakReference<FrameworkElement>>();
                    for (int nav = 0; nav < 5; nav++)
                        await NaviguerVarianteAsync(ctx, refsVariantePiege, fabriquePiege, themeVariantePiege);
                    await ctx.AttendreAsync(300);
                    ctx.MemoireApresCollecte();
                    int vivantesVariantePiege = FabriqueStress.CompterVivantes(refsVariantePiege);
                    ctx.Journal($"PIEGE-VIE01 Bissection [{nomVariantePiege}] : {vivantesVariantePiege} / {refsVariantePiege.Count} vivante(s) après 5 navigations + GC");
                    if (vivantesVariantePiege > 0)
                    {
                        vivantesVariantePiege = await ctx.ForcerNettoyageJusquaStableAsync(
                            () => FabriqueStress.CompterVivantes(refsVariantePiege), maxRondes: 4);
                        ctx.Journal($"PIEGE-VIE01 Bissection [{nomVariantePiege}] après stabilisation : {vivantesVariantePiege} / {refsVariantePiege.Count} vivante(s)");
                    }
                    int refsParPagePiege = Math.Max(1, refsVariantePiege.Count / 5);
                    ctx.Journal($"PIEGE-VIE01 Bissection [{nomVariantePiege}] lecture journal-seul : {vivantesVariantePiege / refsParPagePiege} page(s) survivante(s) après stabilisation (aucun effet sur pariteProuvee)");
                }
                chronoVariantesPiegeVie01.Stop();
                ctx.ExclureTempsJournalSeul(chronoVariantesPiegeVie01.ElapsedMilliseconds, "VIE-PIEGE VIE-01 variantes thème journal-seul (mixtes AVEC thème, ItemsControl + thème)");
            }
            // Piège mémoire (préparation fuites 2026-12-08,
            // journal-seulement, aucun verdict touché) :
            // croissance nette sans instance vivante
            // (journal 75 : +57 261 Kio, 0/1650). Deux
            // causes possibles, discriminées ici : (1)
            // fragmentation du tas GC (FragmentedBytes
            // ≈ croissance : les objets sont morts, le
            // tas garde l'espace — parité de mesure, pas
            // une rétention librairie) ; (2) objets
            // vivants retenus hors du graphe de page
            // (HeapSizeBytes croît, FragmentedBytes
            // faible — caches). Les variantes nomment
            // ensuite la famille : sans thème, sans
            // RichTextBox, conteneurs seuls.
            // Basculement (b) du verdict mémoire (lot 125,
            // 2026-12-09 ; option (b) approuvée par Samuel
            // 08:20, preuve it.6 au journal 124 : T+0
            // 61 299 Kio, post-settle -4 679 Kio, vivantes
            // 0/1650, inactivité en 1 055 ms/3 passes). Le
            // verdict porte désormais sur la croissance
            // POST-SETTLE bornée : OK si post-settle
            // ≤ 16 384 Kio ET 0 vivante re-vérifiée (ou
            // parité native prouvée par bissection) ET
            // inactivité atteinte dans la borne de
            // 5 000 ms ; sinon Anomalie avec la raison
            // nommée. Le T+0 reste journalisé tel quel à
            // chaque run (rien caché : la rétention T+0
            // est la libération PTS différée du cadre,
            // mécanisme nommé it.5 — finalizer
            // StructuralCache → PtsCache.ReleaseContext,
            // destruction planifiée sur le Dispatcher,
            // comptée en transit par une mesure sans
            // pompe). Le seuil 16 384 Kio et l'assertion
            // 0 vivante sont inchangés. Un vrai leak
            // linéaire échoue encore : sa croissance
            // post-settle reste au-delà du seuil ou le
            // settle ne se stabilise pas (écart de passe
            // > 512 Kio jusqu'à la borne).
            bool settleFait = false;
            long croissancePostSettle = 0;
            int vivantesPostSettle = -1;
            bool inactifPostSettle = false;
            long dureeSettleMs = 0;
            if (apres - base0 > FabriqueStress.SeuilFuiteOctets)
            {
                var infosGc = GC.GetGCMemoryInfo();
                ctx.Journal($"Piège mémoire VIE-01 : croissance {FabriqueStress.Kio(apres - base0)} ; tas GC {FabriqueStress.Kio(infosGc.HeapSizeBytes)}, fragmenté {FabriqueStress.Kio(infosGc.FragmentedBytes)}, engagé {FabriqueStress.Kio(infosGc.TotalCommittedBytes)}");
                // Piège it.2 (2026-12-08, décision verdict 81
                // option 1, journal-seulement) : les collectes
                // du protocole (GC.Collect sans compactage
                // LOH) laissent la fragmentation du grand tas
                // en place — journal 81 : fragmenté 15 331
                // Kio sur une croissance mesurée de 43 391
                // Kio, et les variantes ont ensuite fait
                // BAISSER la mesure (-10 740 / -39 563 Kio) :
                // le tas rendait sa mémoire tout seul.
                // Discriminant : forcer un compactage complet
                // (génération 2 + LOH CompactOnce) et
                // re-mesurer. Si la croissance s'effondre →
                // fragmentation / engagé non rendu, pas une
                // rétention : la décision « seuil comptant
                // l'engagé » se repose à Samuel avec ces
                // chiffres. Si elle tient après compactage →
                // octets vivants retenus hors graphe de page
                // (0/1650) : nommer la rétention (tailles par
                // génération) avant tout correctif. Le verdict
                // (apres/base0) n'est pas touché : les valeurs
                // ci-dessous sont journalisées seulement.
                {
                    long priveAvant = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    long totalAvant = GC.GetTotalMemory(false);
                    System.Runtime.GCSettings.LargeObjectHeapCompactionMode =
                        System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
                    GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
                    GC.WaitForPendingFinalizers();
                    System.Runtime.GCSettings.LargeObjectHeapCompactionMode =
                        System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
                    GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
                    long totalApresCompactage = GC.GetTotalMemory(true);
                    var infosCompactage = GC.GetGCMemoryInfo();
                    long priveApres = System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64;
                    ctx.Journal($"Piège it.2 compactage : total GC {FabriqueStress.Kio(totalAvant)} → {FabriqueStress.Kio(totalApresCompactage)} (croissance post-compactage {FabriqueStress.Kio(totalApresCompactage - base0)}, seuil {FabriqueStress.Kio(FabriqueStress.SeuilFuiteOctets)}) ; fragmenté {FabriqueStress.Kio(infosGc.FragmentedBytes)} → {FabriqueStress.Kio(infosCompactage.FragmentedBytes)} ; engagé {FabriqueStress.Kio(infosGc.TotalCommittedBytes)} → {FabriqueStress.Kio(infosCompactage.TotalCommittedBytes)} ; octets privés {FabriqueStress.Kio(priveAvant)} → {FabriqueStress.Kio(priveApres)}");
                    ctx.Journal($"Piège it.2 générations (après compactage) : {ResumeGenerationsGc(infosCompactage)}");
                }
                // Piège it.6 settle (2026-12-09, option (b)
                // approuvée par Samuel 08:20 — piège d'abord,
                // verdict inchangé). Attribution it.5 /
                // journaux 120-123 conservée : la croissance
                // T+0 est la libération PTS différée du
                // cadre — le finalizer StructuralCache (un
                // par FlowDocument formaté) appelle
                // PtsCache.ReleaseContext, dont la
                // destruction effective (PtsContext.Dispose :
                // pages PTS détruites, table
                // _unmanagedHandles nullée) est planifiée
                // sur le Dispatcher ; les protocoles de
                // mesure collectent et attendent les
                // finalizers SANS pomper entre cette
                // planification et la mesure, donc T+0
                // compte le réservoir en transit, pas une
                // rétention. It.5 (retiré ici, attribution
                // faite au journal 122) : custom plain
                // Δ T+0 111 069 → Δ T+1 s 2 566 Kio, natif
                // ×2 43 248 → 49, sondes internes 0/120,
                // absolu final sous base0 ; principal au
                // journal 123 : 61 179 Kio à T+0, 0/1650
                // vivante. It.6 mesure la phase PRINCIPALE
                // (50 navigations, pages mixtes) après un
                // settle post-GC borné : par passe,
                // GC.Collect + WaitForPendingFinalizers
                // (les finalizers planifient leurs
                // libérations PTS), pompe Dispatcher
                // priorité Background (PomperAsync) +
                // marqueur ContextIdle (draine les
                // libérations planifiées et le nettoyage
                // DataBind), attente pompée de 250 ms, puis
                // mesure post-compactage. Inactivité = deux
                // mesures consécutives stables (écart
                // ≤ 512 Kio) après au moins 1 000 ms de
                // settle (l'écart T+0 → T+1 s d'it.5) ;
                // borne dure de 5 000 ms, journalisée.
                // Lot 125 (basculement (b)) : ce settle
                // porte maintenant le verdict mémoire (voir
                // le bloc « Basculement (b) » ci-dessus) —
                // apres et vivantes restent des instantanés
                // T+0 journalisés tels quels ; les valeurs
                // du settle sont recopiées dans les
                // variables de verdict hoistées.
                // Signe attendu : croissance post-settle
                // ≤ 16 384 Kio (it.5 à T+1 s : 2 566 Kio) et
                // vivantes re-comptées 0/1650 — sinon la
                // rétention principale n'est pas le
                // transitoire PTS et l'attribution tombe.
                {
                    const int borneSettleIt6Ms = 5000;
                    const long stabiliteSettleIt6Octets = 512L * 1024;
                    var chronoSettleIt6 = System.Diagnostics.Stopwatch.StartNew();
                    long mesurePrecedenteIt6 = long.MinValue;
                    long apresSettleIt6 = apres;
                    int passesSettleIt6 = 0;
                    bool inactifSettleIt6 = false;
                    while (!inactifSettleIt6
                        && chronoSettleIt6.ElapsedMilliseconds < borneSettleIt6Ms)
                    {
                        passesSettleIt6++;
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                        await ctx.PomperAsync();
                        await ctx.Zone.Dispatcher.InvokeAsync(
                            () => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
                        await ctx.AttendreAsync(250);
                        apresSettleIt6 = MemoirePostCompactageIt3();
                        long ecartPasseIt6 = mesurePrecedenteIt6 == long.MinValue
                            ? long.MaxValue
                            : Math.Abs(apresSettleIt6 - mesurePrecedenteIt6);
                        ctx.Journal($"Piège it.6 settle passe {passesSettleIt6} : croissance {FabriqueStress.Kio(apresSettleIt6 - base0)} (écart vs passe précédente {(mesurePrecedenteIt6 == long.MinValue ? "—" : FabriqueStress.Kio(ecartPasseIt6))}), {chronoSettleIt6.ElapsedMilliseconds} ms écoulées (borne {borneSettleIt6Ms} ms)");
                        mesurePrecedenteIt6 = apresSettleIt6;
                        inactifSettleIt6 = passesSettleIt6 >= 2
                            && chronoSettleIt6.ElapsedMilliseconds >= 1000
                            && ecartPasseIt6 <= stabiliteSettleIt6Octets;
                    }
                    chronoSettleIt6.Stop();
                    int vivantesSettleIt6 = FabriqueStress.CompterVivantes(references);
                    var infosSettleIt6 = GC.GetGCMemoryInfo();
                    ctx.Journal($"Piège it.6 settle principal (50 navigations) : croissance post-settle {FabriqueStress.Kio(apresSettleIt6 - base0)} (T+0 {FabriqueStress.Kio(apres - base0)}, seuil {FabriqueStress.Kio(FabriqueStress.SeuilFuiteOctets)}) ; vivantes re-vérifiées {vivantesSettleIt6}/{references.Count} ; fragmenté {FabriqueStress.Kio(infosSettleIt6.FragmentedBytes)} ; settle {passesSettleIt6} passe(s), {chronoSettleIt6.ElapsedMilliseconds} ms (borne {borneSettleIt6Ms} ms, inactivité {(inactifSettleIt6 ? "atteinte" : "NON atteinte — borne touchée")})");
                    settleFait = true;
                    croissancePostSettle = apresSettleIt6 - base0;
                    vivantesPostSettle = vivantesSettleIt6;
                    inactifPostSettle = inactifSettleIt6;
                    dureeSettleMs = chronoSettleIt6.ElapsedMilliseconds;
                }
            }
            ctx.Verifier(vivantes == 0 || pariteProuvee,
                $"{vivantes} instance(s) de pages détruites encore vivante(s) après 50 navigations + GC forcé (fuite d'abonnement probable).{resumeBissection}");
            if (apres - base0 <= FabriqueStress.SeuilFuiteOctets)
            {
                // T+0 déjà sous le seuil : verdict historique
                // inchangé (le settle n'a pas eu lieu).
                FabriqueStress.VerifierCroissance(ctx, base0, apres, FabriqueStress.SeuilFuiteOctets, "50 navigations");
            }
            else
            {
                // Basculement (b) : le T+0 est journalisé tel
                // quel (libération PTS différée du cadre,
                // mécanisme it.5), le verdict porte sur le
                // post-settle borné.
                ctx.Journal($"Mémoire (50 navigations) : {FabriqueStress.Kio(base0)} → {FabriqueStress.Kio(apres)} (Δ T+0 {FabriqueStress.Kio(apres - base0)}, seuil {FabriqueStress.Kio(FabriqueStress.SeuilFuiteOctets)} ; verdict porté sur le post-settle, basculement (b) lot 125)");
                var raisonsEchecSettle = new List<string>();
                if (!settleFait) raisonsEchecSettle.Add("settle non exécuté");
                if (croissancePostSettle > FabriqueStress.SeuilFuiteOctets)
                    raisonsEchecSettle.Add($"croissance post-settle {FabriqueStress.Kio(croissancePostSettle)} > seuil {FabriqueStress.Kio(FabriqueStress.SeuilFuiteOctets)}");
                if (vivantesPostSettle > 0 && !pariteProuvee)
                    raisonsEchecSettle.Add($"{vivantesPostSettle} instance(s) vivante(s) après settle");
                if (!inactifPostSettle)
                    raisonsEchecSettle.Add($"settle non stabilisé (borne 5 000 ms touchée, {dureeSettleMs} ms)");
                ctx.Journal($"VIE-01 basculement (b) : post-settle {FabriqueStress.Kio(croissancePostSettle)} (seuil {FabriqueStress.Kio(FabriqueStress.SeuilFuiteOctets)}), vivantes post-settle {vivantesPostSettle}/{references.Count}{(pariteProuvee ? " (parité native prouvée)" : "")}, inactivité {(inactifPostSettle ? "atteinte" : "NON atteinte")} en {dureeSettleMs} ms — {(raisonsEchecSettle.Count == 0 ? "verdict OK porté par le post-settle" : "échec : " + string.Join(" ; ", raisonsEchecSettle))}");
                ctx.Verifier(raisonsEchecSettle.Count == 0,
                    $"50 navigations : verdict post-settle en échec ({string.Join(" ; ", raisonsEchecSettle)}) ; T+0 {FabriqueStress.Kio(apres - base0)} journalisé (libération PTS différée du cadre, mécanisme it.5).");
            }
        }
        finally
        {
            FabriqueStress.RestaurerTheme(themeInitial);
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }

    // Désactive les info-bulles sur tout l'arbre visuel de la
    // page (voir le commentaire dans ExecuterAsync) : posé
    // élément par élément après UpdateLayout (les parties de
    // template existent), donc indépendant de l'héritage de
    // ToolTipService.IsEnabled. Remontée protégée contre les
    // non-Visual (leçon v54).
    // Piège VIE-01 it.2 : résumé des tailles par génération
    // après compactage (journal-seulement). Méthode séparée :
    // GenerationInfo est un span (ref struct), interdit en
    // local dans une méthode async sur les cibles net6/8.
    private static string ResumeGenerationsGc(GCMemoryInfo infos)
    {
        var generations = infos.GenerationInfo;
        if (generations.Length < 4) return "indisponible";
        string resume = $"gen2 {FabriqueStress.Kio(generations[2].SizeAfterBytes)}, LOH {FabriqueStress.Kio(generations[3].SizeAfterBytes)} (fragmenté LOH {FabriqueStress.Kio(generations[3].FragmentationAfterBytes)})";
        if (generations.Length >= 5)
            resume += $", POH {FabriqueStress.Kio(generations[4].SizeAfterBytes)}";
        return resume;
    }

    // Piège VIE-01 it.3 : mesure post-compactage (même
    // protocole que le bloc it.2 : compactage gen2 + LOH
    // CompactOnce, deux passes) pour que le Δ de chaque
    // famille soit une rétention vivante, pas de la
    // fragmentation. Journal-seulement.
    private static long MemoirePostCompactageIt3()
    {
        System.Runtime.GCSettings.LargeObjectHeapCompactionMode =
            System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        System.Runtime.GCSettings.LargeObjectHeapCompactionMode =
            System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        return GC.GetTotalMemory(true);
    }

    private static void DesactiverInfoBulles(DependencyObject racine)
    {
        ToolTipService.SetIsEnabled(racine, false);
        if (racine is not Visual && racine is not System.Windows.Media.Media3D.Visual3D) return;
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
            DesactiverInfoBulles(VisualTreeHelper.GetChild(racine, i));
    }

    /// <summary>Une navigation : page affichée, pompée, retirée. Ne garde que des WeakReference.</summary>
    private static async Task NaviguerAsync(ContexteScenario ctx, List<WeakReference<FrameworkElement>> references, int graine, string? themePendantAffichage)
    {
        var page = new Grid();
        var panneau = new StackPanel();
        var defilement = new ScrollViewerCustom { Height = 430, Content = panneau };
        page.Children.Add(defilement);
        references.Add(new WeakReference<FrameworkElement>(page));
        references.Add(new WeakReference<FrameworkElement>(defilement));
        references.Add(new WeakReference<FrameworkElement>(panneau));

        var crees = new List<FrameworkElement>();
        // « controle » déclaré hors boucle (round 5) : une
        // variable de boucle d'une méthode async devient un
        // champ de la machine à états ; le round 4 nullait
        // page/panneau/defilement/crees mais pas « controle »,
        // qui retenait le dernier contrôle créé — et par sa
        // chaîne de parents visuels, la page entière (journal
        // round 4 : page 49 vivante aux deux collectes,
        // histogramme = 1 page). C'était la racine restante.
        FrameworkElement? controle = null;
        for (int i = 0; i < 30; i++)
        {
            controle = FabriqueStress.CreerControleMixte(graine * 31 + i);
            crees.Add(controle);
            references.Add(new WeakReference<FrameworkElement>(controle));
            panneau.Children.Add(controle);
        }

        ctx.Zone.Children.Add(page);
        await ctx.PomperAsync();
        page.UpdateLayout();
        DesactiverInfoBulles(page);
        if (themePendantAffichage != null)
        {
            ThemeManager.ApplyTheme(themePendantAffichage);
            await ctx.PomperAsync();
            page.UpdateLayout();
        }
        ctx.Zone.Children.Remove(page);
        crees.Clear();
        // Références locales nullées AVANT la dernière pompe
        // (2026-12-04, round 3) : la machine à états de cette
        // méthode survit dans la tâche retenue par les await
        // du scénario (les champs d'awaiter des machines à
        // états ne sont pas effacés après complétion) ; sans
        // ce nullage, ses champs page/panneau/defilement/
        // crees retenaient la dernière page entière (33
        // instances au round 3, histogramme = une page).
        // Nullés, la chaîne de tâches ne retient plus rien.
        controle = null;
        page = null!;
        panneau = null!;
        defilement = null!;
        crees = null!;
        await ctx.PomperAsync();
    }

    /// <summary>
    /// Navigation de bissection (triage round 5, VIE-01) :
    /// mêmes conteneurs que <see cref="NaviguerAsync"/>
    /// (Grid + ScrollViewerCustom + StackPanel), contrôles
    /// fournis par la fabrique synchrone de la variante.
    /// Même discipline de nullage avant la dernière pompe :
    /// aucun champ de machine à états ne retient la page.
    /// </summary>
    private static async Task NaviguerVarianteAsync(
        ContexteScenario ctx,
        List<WeakReference<FrameworkElement>> references,
        Func<List<FrameworkElement>> fabrique,
        string? themePendantAffichage)
    {
        var page = new Grid();
        var panneau = new StackPanel();
        var defilement = new ScrollViewerCustom { Height = 430, Content = panneau };
        page.Children.Add(defilement);
        references.Add(new WeakReference<FrameworkElement>(page));
        references.Add(new WeakReference<FrameworkElement>(defilement));
        references.Add(new WeakReference<FrameworkElement>(panneau));

        var crees = fabrique();
        FrameworkElement? controle = null;
        for (int i = 0; i < crees.Count; i++)
        {
            controle = crees[i];
            references.Add(new WeakReference<FrameworkElement>(controle));
            panneau.Children.Add(controle);
        }

        ctx.Zone.Children.Add(page);
        await ctx.PomperAsync();
        page.UpdateLayout();
        DesactiverInfoBulles(page);
        if (themePendantAffichage != null)
        {
            ThemeManager.ApplyTheme(themePendantAffichage);
            await ctx.PomperAsync();
            page.UpdateLayout();
        }
        ctx.Zone.Children.Remove(page);
        crees.Clear();
        controle = null;
        page = null!;
        panneau = null!;
        defilement = null!;
        crees = null!;
        await ctx.PomperAsync();
    }
}

// ---------------------------------------------------------------------
// VIE-02 — Retrait pendant popup ouvert
// ---------------------------------------------------------------------
public sealed class VieRetraitPopup : ScenarioBase
{
    public override string Id => "VIE-02";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Retrait du parent pendant que le popup est ouvert (6 contrôles)";
    public override string Controle => "ComboBoxCustom, DatePickerCustom, ColorPickerCustom, TimePickerCustom, AutoCompleteBoxCustom, SearchBoxCustom";
    public override string Description =>
        "Pour chaque contrôle à popup : ouvrir le dropdown, retirer le contrôle de son parent, pomper, vérifier " +
        "qu'aucun popup orphelin ne survit (IsDropDownOpen retombé, événement de fermeture levé, contrôle déchargé), " +
        "puis ré-ajouter le même contrôle et rouvrir/fermer proprement.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 3 202-5 975 ms (journaux 2026-12-05/06). Dominant par
    // construction : 6 contrôles à popup × (ouverture,
    // retrait, ré-ajout, réouverture) avec 280 ms d'attentes
    // délibérées par contrôle (80 + 120 + 80), soit 1 680 ms ;
    // le solde (créations HWND de popups + pompes) est nommé
    // par les chronos par contrôle ci-dessous. Seuil 15 000
    // sans mesure à l'appui (×2,5 le max) : signalé, conservé.
    public override long SeuilLentMs => 15000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        int ouverturesConfirmees = 0;

        var combo = new ComboBoxCustom
        {
            Width = 320,
            ItemsSource = new List<string> { "Un", "Deux", "Trois", "Quatre" }
        };
        int fermeturesCombo = 0;
        combo.DropDownClosed += (_, _) => fermeturesCombo++;
        ouverturesConfirmees += await TesterRetraitAsync(ctx, "ComboBoxCustom", combo,
            ouvrir: () => combo.IsDropDownOpen = true,
            fermer: () => combo.IsDropDownOpen = false,
            estOuvert: () => combo.IsDropDownOpen,
            fermetures: () => fermeturesCombo);
            ChronoAudit("Retrait popup ComboBoxCustom");

        var date = new DatePickerCustom { Width = 320 };
        int fermeturesDate = 0;
        date.CalendarClosed += (_, _) => fermeturesDate++;
        ouverturesConfirmees += await TesterRetraitAsync(ctx, "DatePickerCustom", date,
            ouvrir: () => date.IsDropDownOpen = true,
            fermer: () => date.IsDropDownOpen = false,
            estOuvert: () => date.IsDropDownOpen,
            fermetures: () => fermeturesDate);
            ChronoAudit("Retrait popup DatePickerCustom");

        var couleur = new ColorPickerCustom { Width = 320 };
        int fermeturesCouleur = 0;
        couleur.DropDownClosed += (_, _) => fermeturesCouleur++;
        ouverturesConfirmees += await TesterRetraitAsync(ctx, "ColorPickerCustom", couleur,
            ouvrir: () => couleur.IsDropDownOpen = true,
            fermer: () => couleur.IsDropDownOpen = false,
            estOuvert: () => couleur.IsDropDownOpen,
            fermetures: () => fermeturesCouleur);
            ChronoAudit("Retrait popup ColorPickerCustom");

        var heure = new TimePickerCustom { Width = 320 };
        int fermeturesHeure = 0;
        heure.DropDownClosed += (_, _) => fermeturesHeure++;
        ouverturesConfirmees += await TesterRetraitAsync(ctx, "TimePickerCustom", heure,
            ouvrir: () => heure.IsDropDownOpen = true,
            fermer: () => heure.IsDropDownOpen = false,
            estOuvert: () => heure.IsDropDownOpen,
            fermetures: () => fermeturesHeure);
            ChronoAudit("Retrait popup TimePickerCustom");

        var auto = new AutoCompleteBoxCustom
        {
            Width = 320,
            ItemsSource = new List<string> { "Élément 1", "Élément 2", "Élément 3", "Autre" }
        };
        // v58 (W16) : DropDownOpened/DropDownClosed publics — on
        // vérifie la vraie fermeture au retrait, plus le repli -1.
        int fermeturesAuto = 0, ouverturesAuto = 0;
        auto.DropDownClosed += (_, _) => fermeturesAuto++;
        auto.DropDownOpened += (_, _) => ouverturesAuto++;
        ouverturesConfirmees += await TesterRetraitAsync(ctx, "AutoCompleteBoxCustom", auto,
            ouvrir: () => { auto.Text = "Élément"; auto.IsDropDownOpen = true; },
            fermer: () => auto.IsDropDownOpen = false,
            estOuvert: () => auto.IsDropDownOpen,
            fermetures: () => fermeturesAuto);
            ChronoAudit("Retrait popup AutoCompleteBoxCustom");
        ctx.Verifier(ouverturesAuto >= 1,
            $"AutoCompleteBoxCustom : DropDownOpened levé {ouverturesAuto} fois, attendu ≥ 1 (ouverture + réouverture)");

        var recherche = new SearchBoxCustom
        {
            Width = 320,
            ItemsSource = new List<string> { "Élément 1", "Élément 2", "Élément 3", "Autre" }
        };
        // SearchBox n'a pas d'événement DropDownClosed public :
        // on compte les retombées IsDropDownOpen via le descripteur
        // de la DP (fermeture réelle, pas un repli).
        int fermeturesRecherche = 0;
        bool rechercheEtaitOuverte = false;
        System.ComponentModel.DependencyPropertyDescriptor
            .FromProperty(SearchBoxCustom.IsDropDownOpenProperty, typeof(SearchBoxCustom))
            .AddValueChanged(recherche, (_, _) =>
            {
                if (rechercheEtaitOuverte && !recherche.IsDropDownOpen) fermeturesRecherche++;
                rechercheEtaitOuverte = recherche.IsDropDownOpen;
            });
        ouverturesConfirmees += await TesterRetraitAsync(ctx, "SearchBoxCustom", recherche,
            ouvrir: () => { recherche.Text = "Élément"; recherche.IsDropDownOpen = true; },
            fermer: () => recherche.IsDropDownOpen = false,
            estOuvert: () => recherche.IsDropDownOpen,
            fermetures: () => fermeturesRecherche);
            ChronoAudit("Retrait popup SearchBoxCustom");

        ctx.Journal($"Ouvertures de popup confirmées : {ouverturesConfirmees} / 6");
        if (ouverturesConfirmees < 6)
            ctx.Journal("⚠ Un ou plusieurs popups ne se sont pas ouverts par pose de propriété (constat potentiel : vérifier visuellement si un clic réel les ouvre).");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }

    /// <summary>Retourne 1 si l'ouverture a été confirmée, 0 sinon. Lève Anomalie si un popup orphelin survit.</summary>
    private static async Task<int> TesterRetraitAsync(
        ContexteScenario ctx, string nom, FrameworkElement controle,
        Action ouvrir, Action fermer, Func<bool> estOuvert, Func<int> fermetures)
    {
        var hote = new Grid();
        ctx.Zone.Children.Add(hote);
        hote.Children.Add(controle);
        await ctx.PomperAsync();
        controle.Focus();
        await ctx.PomperAsync();

        int fermeturesAvant = fermetures();
        ouvrir();
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        bool ouvert = estOuvert();
        ctx.Journal($"{nom} : popup ouvert avant retrait = {ouvert}");
        int confirme = ouvert ? 1 : 0;

        hote.Children.Remove(controle);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(120);
        await ctx.PomperAsync();

        ctx.Journal($"{nom} : après retrait IsDropDownOpen={estOuvert()}, IsLoaded={controle.IsLoaded}, fermetures={fermetures()} (avant {fermeturesAvant})");
        ctx.Verifier(!estOuvert(), $"{nom} : IsDropDownOpen encore vrai après retrait du parent (popup orphelin probable)");
        ctx.Verifier(!controle.IsLoaded, $"{nom} : contrôle encore chargé après retrait du parent");
        if (ouvert && fermeturesAvant >= 0)
            ctx.Verifier(fermetures() > fermeturesAvant,
                $"{nom} : popup ouvert puis contrôle retiré, mais aucun événement de fermeture levé");

        // Ré-ajout du même contrôle : il doit rouvrir et refermer proprement.
        hote.Children.Add(controle);
        await ctx.PomperAsync();
        controle.Focus();
        ouvrir();
        await ctx.PomperAsync();
        await ctx.AttendreAsync(80);
        ctx.Journal($"{nom} : réouverture après ré-ajout = {estOuvert()}");
        if (ouvert)
            ctx.Verifier(estOuvert(), $"{nom} : impossible de rouvrir le popup après retrait/ré-ajout");
        fermer();
        await ctx.PomperAsync();
        ctx.Verifier(!estOuvert(), $"{nom} : fermeture impossible après ré-ajout");

        ctx.Zone.Children.Remove(hote);
        await ctx.PomperAsync();
        return confirme;
    }
}

// ---------------------------------------------------------------------
// VIE-03 — Bascules thème/langue pendant popup et édition Markdown
// ---------------------------------------------------------------------
public sealed class VieBasculesPendantEdition : ScenarioBase
{
    public override string Id => "VIE-03";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Bascules thème/langue popup ouvert et aperçu Markdown actif";
    public override string Controle => "ComboBoxCustom, ColorPickerCustom, RichTextBoxCustom";
    public override string Description =>
        "Bascule de thème pendant que le dropdown du ComboBox puis celui du ColorPicker sont ouverts ; bascules de " +
        "langue pendant que l'aperçu Markdown est actif avec un texte modifié. Le texte et l'état d'aperçu doivent " +
        "survivre, les popups doivent rester cohérents (ouvert ou fermé proprement, jamais orphelin). " +
        "Note : l'édition de bloc par clic n'est pas simulable sans souris réelle ; on couvre l'aperçu actif + pose de texte.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 374-1 548 ms. Dominant à nommer au prochain run :
    // bascules de thème popup ouvert (ComboBox, ColorPicker)
    // puis 4 bascules UiLanguage en aperçu Markdown —
    // chronos de section ajoutés ci-dessous. Seuil 15 000
    // sans mesure à l'appui (×9,7 le max) : signalé à
    // l'audit, conservé comme garde anti-gel, non modifié.
    public override long SeuilLentMs => 15000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        string? themeInitial = FabriqueStress.ThemeInitial();
        try
        {
            var panneau = new StackPanel();
            var combo = new ComboBoxCustom
            {
                Width = 340,
                ItemsSource = new List<string> { "Rouge", "Vert", "Bleu", "Jaune" },
                SelectedIndex = 1
            };
            var couleur = new ColorPickerCustom { Width = 340, SelectedColor = Colors.Crimson };
            var riche = new RichTextBoxCustom
            {
                Width = 520,
                Height = 260,
                ShowToolbar = true,
                Text = "# Titre de stress\n\nPremier paragraphe avec du **gras**.\n\nDeuxième paragraphe."
            };
            panneau.Children.Add(combo);
            panneau.Children.Add(couleur);
            panneau.Children.Add(riche);
            ctx.Zone.Children.Add(panneau);
            await ctx.PomperAsync();

            int fermeturesCombo = 0;
            combo.DropDownClosed += (_, _) => fermeturesCombo++;

            // Thème pendant dropdown ComboBox ouvert.
            combo.Focus();
            combo.IsDropDownOpen = true;
            await ctx.PomperAsync();
            ctx.Journal($"ComboBox ouvert : {combo.IsDropDownOpen}");
            ThemeManager.ApplyTheme("Dark");
            await ctx.PomperAsync();
            ctx.Journal($"Après bascule Dark : IsDropDownOpen={combo.IsDropDownOpen}, fermetures={fermeturesCombo}, SelectedIndex={combo.SelectedIndex}");
            ctx.VerifierEgal(1, combo.SelectedIndex, "Sélection du ComboBox après bascule de thème popup ouvert");
            ctx.Verifier(combo.IsDropDownOpen || fermeturesCombo >= 1,
                "ComboBox : ni ouvert ni fermé proprement après bascule de thème (état incohérent)");
            if (combo.IsDropDownOpen)
            {
                combo.IsDropDownOpen = false;
                await ctx.PomperAsync();
                ctx.Verifier(!combo.IsDropDownOpen, "ComboBox : fermeture impossible après bascule de thème");
            }

            ChronoAudit("Thème pendant dropdown ComboBox ouvert");
            // Thème pendant dropdown ColorPicker ouvert.
            int fermeturesCouleur = 0;
            couleur.DropDownClosed += (_, _) => fermeturesCouleur++;
            couleur.Focus();
            couleur.IsDropDownOpen = true;
            await ctx.PomperAsync();
            ctx.Journal($"ColorPicker ouvert : {couleur.IsDropDownOpen}");
            ThemeManager.ApplyTheme("Green");
            await ctx.PomperAsync();
            ctx.Journal($"Après bascule Green : IsDropDownOpen={couleur.IsDropDownOpen}, fermetures={fermeturesCouleur}, couleur={couleur.SelectedColor}");
            ctx.VerifierEgal(Colors.Crimson, couleur.SelectedColor, "Couleur après bascule de thème popup ouvert");
            ctx.Verifier(couleur.IsDropDownOpen || fermeturesCouleur >= 1,
                "ColorPicker : ni ouvert ni fermé proprement après bascule de thème");
            if (couleur.IsDropDownOpen)
            {
                couleur.IsDropDownOpen = false;
                await ctx.PomperAsync();
                ctx.Verifier(!couleur.IsDropDownOpen, "ColorPicker : fermeture impossible après bascule de thème");
            }

            ChronoAudit("Thème pendant dropdown ColorPicker ouvert");
            // Langue pendant aperçu Markdown actif + texte modifié.
            riche.MarkdownPreview = true;
            await ctx.PomperAsync();
            ctx.Verifier(riche.MarkdownPreview, "Aperçu Markdown non actif avant les bascules de langue");
            riche.Text = "# Titre modifié\n\nParagraphe modifié pendant l'aperçu avec du **gras**.";
            await ctx.PomperAsync();
            int motsAvant = riche.WordCount;
            ctx.Journal($"Aperçu actif, texte modifié : WordCount={motsAvant}");

            foreach (string langue in new[] { "de", "es", "en", "fr" })
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                riche.UiLanguage = langue;
                await ctx.PomperAsync();
                ctx.Journal($"UiLanguage={langue} : MarkdownPreview={riche.MarkdownPreview}, WordCount={riche.WordCount}");
                ctx.Verifier(riche.MarkdownPreview, $"Aperçu Markdown éteint par la bascule de langue {langue}");
                ctx.Verifier(riche.Text.Contains("Titre modifié"), $"Texte perdu après bascule de langue {langue}");
                ctx.VerifierEgal(motsAvant, riche.WordCount, $"WordCount après bascule {langue}");
            }

            ChronoAudit("Langues pendant aperçu Markdown actif");
            riche.MarkdownPreview = false;
            await ctx.PomperAsync();
            riche.MarkdownPreview = true;
            await ctx.PomperAsync();
            ctx.Verifier(riche.Text.Contains("Titre modifié"), "Texte perdu après bascule Source/Aperçu post-langues");
        }
        finally
        {
            FabriqueStress.RestaurerTheme(themeInitial);
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// VIE-04 — Fermeture de fenêtre pendant Toast et animation
// ---------------------------------------------------------------------
public sealed class VieFermetureFenetre : ScenarioBase
{
    public override string Id => "VIE-04";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Fermeture brutale de fenêtre pendant Toast et animations";
    public override string Controle => "ToastCustom, ProgressBarCustom, RichTextBoxCustom";
    public override string Description =>
        "Fenêtre secondaire avec un Toast persistant affiché et 10 barres indéterminées animées, fermée brutalement " +
        "en pleine animation. Retour propre exigé : aucune exception, bascules de thème post-fermeture sans crash, " +
        "0 instance vivante après GC (les minuteurs et horloges doivent mourir avec la fenêtre).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 1 693-3 421 ms. Dominant par construction : 3 tours
    // de fermeture de fenêtre (Toast persistant + 10 barres
    // animées) avec 250 ms d'attente par tour + 300 ms
    // avant collecte, soit 1 050 ms ; le solde (créations/
    // fermetures de fenêtres + GC) est nommé par les chronos
    // par tour ci-dessous. Seuil 15 000 sans mesure à
    // l'appui (×4,4 le max) : signalé, conservé.
    public override long SeuilLentMs => 15000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        string? themeInitial = FabriqueStress.ThemeInitial();
        var references = new List<WeakReference<FrameworkElement>>();
        // Piège VIE-04 (journal-seul, 2026-12-10) : nommer le
        // chaînon manquant de la rétention locale du tour 1
        // (journal 20261210-171037). Drapeaux Unloaded par
        // élément, compte PilesShow par réflexion, diagnostic
        // DirectlyOver identifié (patron MAX-07), tours x6,
        // séquences variantes curseur parqué / sans Toast.
        // Aucune assertion, aucun seuil, aucun plafond touché :
        // le verdict reste vivantes == 0 sur les références
        // jugées des tours principaux.
        var drapeauxTours = new List<DrapeauxTourVie04>();
        ctx.Journal("PIEGE-VIE04 seuils pré-enregistrés : Unloaded toast manqué + PilesShow tient le Grid du tour = broadcast Unloaded manqué (correctif PilesShow panneau hôte applicable) ; Unloaded toast tiré + PilesShow tient le Grid = retrait court-circuité (relire RetirerDeLaPile avec trace) ; PilesShow vide + tour vivant = racine cadre (nommer via diagnostic identifié) ; tours principaux : exactement 1 tour vivant = emplacement unique, compte croissant = fuite par instance ; séquence B (curseur parqué) tout mort pendant que le tour 1 principal survit = curseur contributeur ; séquence C (sans Toast) tour vivant = PilesShow réfuté");
        JournaliserDiagnosticRacineVie04(ctx, "avant tour 1");
        JournaliserPilesShow(ctx, "avant tour 1", drapeauxTours);
        try
        {
            for (int tour = 1; tour <= 6; tour++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                DrapeauxTourVie04 drapeaux = await TourFermetureAsync(ctx, references, tour);
                drapeauxTours.Add(drapeaux);
                ChronoAudit("Tour de fermeture de fenêtre (par tour)");
                // Après fermeture : les abonnés morts ne doivent pas casser les bascules.
                ThemeManager.ApplyTheme(tour % 2 == 0 ? "Dark" : "Light");
                await ctx.PomperAsync();
                JournaliserPilesShow(ctx, $"après tour {tour}", drapeauxTours);
            }

            await ctx.AttendreAsync(300);
            long memoire = ctx.MemoireApresCollecte();
            int vivantes = FabriqueStress.CompterVivantes(references);
            ctx.Journal($"Instances des fenêtres fermées encore vivantes : {vivantes} / {references.Count}, mémoire {FabriqueStress.Kio(memoire)}");
            // Tours nommés (triage run 97c6278 : 13/39 = un
            // tour entier — rétention à emplacement unique du
            // cadre, MouseDevice._mouseOver ou info-bulle
            // PopupControlService, pas un minuteur par
            // fenêtre : le minuteur Toast Duration=0 ne
            // démarre jamais, les horloges indéterminées
            // s'arrêtent au Unloaded, les piles Toast sont
            // retirées au Unloaded). Protocole VIE-01 :
            // info-bulles désactivées sur l'arbre de chaque
            // fenêtre de tour (TourFermetureAsync), libération
            // souris/focus journalisée, nettoyage jusqu'à
            // stabilité. Le diagnostic DirectlyOver de la
            // libération nomme le détenteur si un plateau
            // persiste.
            const int refsParTour = 13;
            for (int tour = 0; tour < 6; tour++)
            {
                int vivantesTour = 0;
                var typesTour = new List<string>();
                for (int i = tour * refsParTour; i < (tour + 1) * refsParTour && i < references.Count; i++)
                    if (references[i].TryGetTarget(out FrameworkElement? elTour))
                    {
                        vivantesTour++;
                        typesTour.Add(elTour.GetType().Name);
                    }
                ctx.Journal($"VIE-04 tour {tour + 1} : {vivantesTour} / {refsParTour} vivante(s){(typesTour.Count > 0 ? " (" + string.Join(", ", typesTour.GroupBy(t => t).Select(g => $"{g.Key}×{g.Count()}")) + ")" : "")}");
            }
            JournaliserDiagnosticRacineVie04(ctx, "avant libération");
            await ctx.LibererSourisFocusAsync();
            JournaliserDiagnosticRacineVie04(ctx, "après libération");
            if (vivantes > 0)
            {
                vivantes = await ctx.ForcerNettoyageJusquaStableAsync(
                    () => FabriqueStress.CompterVivantes(references));
                ctx.Journal($"VIE-04 après libération + stabilisation : {vivantes} / {references.Count} vivante(s)");
            }
            JournaliserPilesShow(ctx, "après nettoyage principal", drapeauxTours);
            JournaliserDrapeaux(ctx, drapeauxTours);
            // Séquences variantes (journal seulement, garde
            // budget 45 s pour ne jamais fabriquer un Gel :
            // Timeout scénario 60 s inchangé).
            await SequenceVarianteAsync(ctx, "B curseur parqué", avecToast: true, curseurParque: true, baseTour: 100, chronoAudit);
            ChronoAudit("Séquence variante B (curseur parqué)");
            await SequenceVarianteAsync(ctx, "C sans Toast", avecToast: false, curseurParque: false, baseTour: 200, chronoAudit);
            ChronoAudit("Séquence variante C (sans Toast)");
            JournaliserLecturePiege(ctx, drapeauxTours, vivantes);
            // Témoin natif (hors verdict) : même fenêtre en
            // contrôles du cadre, info-bulles actives — si le
            // témoin retient un tour et pas nous, la rétention
            // d'origine était celle du cadre (parité).
            int vivantesTemoin = await TourTemoinNatifAsync(ctx);
            ctx.Journal($"VIE-04 témoin natif : {vivantesTemoin} / 14 vivante(s) après fermeture + stabilisation (journal seulement)");
            ChronoAudit("Bascules de thème post-fermeture + collecte");
            ctx.Verifier(vivantes == 0,
                $"{vivantes} instance(s) de fenêtres fermées encore vivante(s) après libération souris/focus + stabilisation : un minuteur de Toast ou une horloge d'animation survit à la fermeture (voir tours nommés et diagnostic DirectlyOver ci-dessus)");
        }
        finally
        {
            FabriqueStress.RestaurerTheme(themeInitial);
        }
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }

    // Piège VIE-04 : drapeaux d'un tour. Ne tient que des
    // booléens et des références faibles — les handlers
    // Unloaded capturent cet objet, jamais les éléments :
    // le piège ne peut pas raciner ce qu'il mesure.
    private sealed class DrapeauxTourVie04
    {
        public int Tour;
        public bool AvecToast;
        public bool GridUnloaded;
        public bool BarreUnloaded;
        public bool RicheUnloaded;
        public bool ToastUnloaded;
        public bool ToastIntrouvable;
        public WeakReference<FrameworkElement>? GridRef;
        public WeakReference<FrameworkElement>? ToastRef;
        public WeakReference<Window>? FenetreRef;
    }

    private static async Task<DrapeauxTourVie04> TourFermetureAsync(ContexteScenario ctx, List<WeakReference<FrameworkElement>> references, int tour, bool avecToast = true)
    {
        var hote = new Grid();
        var panneau = new StackPanel();
        hote.Children.Add(panneau);
        var crees = new List<FrameworkElement> { hote, panneau };
        var drapeaux = new DrapeauxTourVie04
        {
            Tour = tour,
            AvecToast = avecToast,
            GridRef = new WeakReference<FrameworkElement>(hote)
        };
        hote.Unloaded += (_, _) => drapeaux.GridUnloaded = true;
        // Variables de boucle hors boucle (audit round 5, famille
        // VIE-01/PERF-10) : champs de machine à états, nullées
        // avant la dernière pompe.
        ProgressBarCustom? b = null;
        ProgressBarCustom? barrePiege = null;
        for (int i = 0; i < 10; i++)
        {
            b = new ProgressBarCustom { Width = 320, IsIndeterminate = true };
            if (i == 0) barrePiege = b;
            crees.Add(b);
            panneau.Children.Add(b);
        }
        b = null;
        if (barrePiege != null) barrePiege.Unloaded += (_, _) => drapeaux.BarreUnloaded = true;
        var riche = new RichTextBoxCustom { Width = 420, Height = 140, Text = $"Fenêtre de stress {tour}" };
        riche.Unloaded += (_, _) => drapeaux.RicheUnloaded = true;
        crees.Add(riche);
        panneau.Children.Add(riche);

        var fenetre = new Window
        {
            Title = $"Stress — fermeture {tour}",
            Width = 520,
            Height = 420,
            Left = 60,
            Top = 60,
            ShowActivated = false,
            Content = hote
        };
        drapeaux.FenetreRef = new WeakReference<Window>(fenetre);
        foreach (var c in crees) references.Add(new WeakReference<FrameworkElement>(c));

        fenetre.Show();
        await ctx.PomperAsync();
        ToastCustom? toast = null;
        if (avecToast)
        {
            ToastCustom.Show(hote, $"Tour {tour}", "Toast persistant pendant la fermeture", ToastType.Warning, 0);
            await ctx.PomperAsync();
            // Piège : retrouver le toast posé par Show pour
            // son drapeau Unloaded et sa référence faible
            // (absent des références jugées d'origine).
            toast = hote.Children.OfType<ToastCustom>().FirstOrDefault();
            if (toast != null)
            {
                drapeaux.ToastRef = new WeakReference<FrameworkElement>(toast);
                toast.Unloaded += (_, _) => drapeaux.ToastUnloaded = true;
            }
            else
            {
                drapeaux.ToastIntrouvable = true;
            }
        }
        // Info-bulles désactivées sur l'arbre (triage run
        // 97c6278, protocole VIE-01) : PopupControlService
        // retient la cible d'une info-bulle en attente ou
        // affichée (ShowDuration quasi infini) — sans
        // désactivation, un tour entier survivait à la
        // fermeture et se confondait avec un minuteur fautif.
        DesactiverInfoBullesArbre(fenetre);
        await ctx.AttendreAsync(250); // animations + minuteur en cours
        ctx.Journal($"Tour {tour} : fenêtre visible={fenetre.IsVisible}, enfants de l'hôte={hote.Children.Count} (panneau + toast attendu)");
        if (avecToast) ctx.Verifier(hote.Children.Count >= 2, $"Tour {tour} : le Toast persistant n'est pas présent avant la fermeture");

        fenetre.Close();
        await ctx.PomperAsync();
        ctx.Verifier(!fenetre.IsVisible, $"Tour {tour} : fenêtre encore visible après Close()");
        crees.Clear();
        // Locaux forts nullés avant la dernière pompe (audit
        // round 5) : sans cela, la machine à états retient la
        // fenêtre fermée du dernier tour jusqu'au prochain await
        // de l'appelant.
        fenetre = null!;
        hote = null!;
        panneau = null!;
        riche = null!;
        toast = null;
        barrePiege = null;
        await ctx.PomperAsync();
        ctx.Journal($"PIEGE-VIE04 tour {tour} Unloaded : Grid={drapeaux.GridUnloaded} barre={drapeaux.BarreUnloaded} RichTextBox={drapeaux.RicheUnloaded} toast={(avecToast ? drapeaux.ToastUnloaded.ToString() : "sans-toast")}{(drapeaux.ToastIntrouvable ? " (toast introuvable après Show)" : "")}");
        ctx.Journal($"Tour {tour} : fermeture propre, retour au harnais OK.");
        return drapeaux;
    }

    // Séquence variante du piège (journal seulement) : 2 tours
    // avec références propres, comptage + nettoyage cadre,
    // aucun Verifier — le verdict reste porté par les tours
    // principaux. Garde budget : sautée si le scénario a
    // déjà consommé 45 s (Timeout 60 s inchangé).
    private static async Task SequenceVarianteAsync(ContexteScenario ctx, string nom, bool avecToast, bool curseurParque, int baseTour, System.Diagnostics.Stopwatch chrono)
    {
        if (chrono.ElapsedMilliseconds > 45000)
        {
            ctx.Journal($"PIEGE-VIE04 séquence {nom} : sautée (budget 45 s consommé, garde anti-Gel)");
            return;
        }
        var referencesVariante = new List<WeakReference<FrameworkElement>>();
        var drapeauxVariante = new List<DrapeauxTourVie04>();
        (int X, int Y)? curseurInitial = null;
        try
        {
            if (curseurParque) curseurInitial = await ParquerCurseurAsync(ctx);
            for (int i = 1; i <= 2; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                DrapeauxTourVie04 drapeaux = await TourFermetureAsync(ctx, referencesVariante, baseTour + i, avecToast);
                drapeauxVariante.Add(drapeaux);
                await ctx.PomperAsync();
                JournaliserPilesShow(ctx, $"séquence {nom} après tour {baseTour + i}", drapeauxVariante);
            }
            await ctx.AttendreAsync(300);
            ctx.MemoireApresCollecte();
            int vivantes = FabriqueStress.CompterVivantes(referencesVariante);
            ctx.Journal($"PIEGE-VIE04 séquence {nom} : {vivantes} / {referencesVariante.Count} vivante(s) au premier comptage (journal seulement)");
            if (vivantes > 0)
            {
                vivantes = await ctx.ForcerNettoyageJusquaStableAsync(
                    () => FabriqueStress.CompterVivantes(referencesVariante));
                ctx.Journal($"PIEGE-VIE04 séquence {nom} : {vivantes} / {referencesVariante.Count} vivante(s) après nettoyage cadre (journal seulement)");
            }
            JournaliserPilesShow(ctx, $"séquence {nom} fin", drapeauxVariante);
            JournaliserDrapeaux(ctx, drapeauxVariante);
        }
        finally
        {
            if (curseurInitial.HasValue) RestaurerCurseurVie04(curseurInitial.Value);
        }
    }

    // Lecture PilesShow par réflexion (journal seulement,
    // précédent PiegeMax04) : nombre d'entrées du dictionnaire
    // statique et tours dont le Grid est une clé tenue.
    // Ne lève jamais : un échec de réflexion est journalisé.
    private static List<int> ToursTenusParPilesShow(List<DrapeauxTourVie04> drapeauxTours)
    {
        var tenus = new List<int>();
        try
        {
            System.Reflection.FieldInfo? champ = typeof(ToastCustom).GetField(
                "PilesShow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            object? valeur = champ?.GetValue(null);
            if (valeur is System.Collections.IDictionary dico)
            {
                foreach (System.Collections.DictionaryEntry entree in dico)
                {
                    object? cle = entree.Key;
                    object? panneauCle = cle?.GetType().GetField("Item1")?.GetValue(cle);
                    if (panneauCle == null) continue;
                    foreach (DrapeauxTourVie04 d in drapeauxTours)
                    {
                        if (d.GridRef != null
                            && d.GridRef.TryGetTarget(out FrameworkElement? grille)
                            && ReferenceEquals(grille, panneauCle))
                            tenus.Add(d.Tour);
                    }
                }
            }
        }
        catch
        {
            // Journal seulement : la lecture de JournaliserPilesShow
            // nomme l'échec ; ici, liste vide = non concluant.
        }
        return tenus;
    }

    private static void JournaliserPilesShow(ContexteScenario ctx, string etape, List<DrapeauxTourVie04> drapeauxTours)
    {
        try
        {
            System.Reflection.FieldInfo? champ = typeof(ToastCustom).GetField(
                "PilesShow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            object? valeur = champ?.GetValue(null);
            if (valeur is not System.Collections.IDictionary dico)
            {
                ctx.Journal($"PIEGE-VIE04 PilesShow [{etape}] : champ introuvable ou illisible (journal seulement)");
                return;
            }
            var details = new List<string>();
            foreach (System.Collections.DictionaryEntry entree in dico)
            {
                object? cle = entree.Key;
                object? coin = cle?.GetType().GetField("Item2")?.GetValue(cle);
                int nbToasts = (entree.Value as System.Collections.ICollection)?.Count ?? -1;
                details.Add($"{coin}:{nbToasts}");
            }
            List<int> tenus = ToursTenusParPilesShow(drapeauxTours);
            ctx.Journal($"PIEGE-VIE04 PilesShow [{etape}] : {dico.Count} entrée(s) [{string.Join(", ", details)}] ; Grid(s) de tour tenu(s) : {(tenus.Count > 0 ? string.Join(", ", tenus) : "aucun")}");
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-VIE04 PilesShow [{etape}] : lecture par réflexion échouée ({ex.GetType().Name}) — journal seulement");
        }
    }

    private static void JournaliserDrapeaux(ContexteScenario ctx, List<DrapeauxTourVie04> drapeauxTours)
    {
        foreach (DrapeauxTourVie04 d in drapeauxTours)
        {
            bool toastVivant = d.ToastRef != null && d.ToastRef.TryGetTarget(out _);
            bool fenetreVivante = d.FenetreRef != null && d.FenetreRef.TryGetTarget(out _);
            bool gridVivant = d.GridRef != null && d.GridRef.TryGetTarget(out _);
            ctx.Journal($"PIEGE-VIE04 drapeaux tour {d.Tour} : Grid vivant={gridVivant} toast vivant={toastVivant} fenêtre vivante={fenetreVivante} ; Unloaded Grid={d.GridUnloaded} barre={d.BarreUnloaded} RichTextBox={d.RicheUnloaded} toast={(d.AvecToast ? d.ToastUnloaded.ToString() : "sans-toast")}");
        }
    }

    // Lecture des seuils pré-enregistrés (journal seulement) :
    // nomme le mécanisme selon les drapeaux et PilesShow.
    private static void JournaliserLecturePiege(ContexteScenario ctx, List<DrapeauxTourVie04> drapeauxTours, int vivantes)
    {
        List<int> tenus = ToursTenusParPilesShow(drapeauxTours);
        var toursVivants = new List<int>();
        foreach (DrapeauxTourVie04 d in drapeauxTours)
        {
            if (d.GridRef != null && d.GridRef.TryGetTarget(out _)) toursVivants.Add(d.Tour);
        }
        if (vivantes == 0)
        {
            ctx.Journal("PIEGE-VIE04 lecture : aucun survivant — rétention non reproduite ce journal ; drapeaux et comptes PilesShow ci-dessus restent la référence pour le prochain écart");
            return;
        }
        ctx.Journal($"PIEGE-VIE04 lecture : tour(s) vivant(s) = {string.Join(", ", toursVivants)} ; {(toursVivants.Count == 1 ? "emplacement unique" : "compte croissant ou multiple — fuite par instance à exclure")}");
        foreach (DrapeauxTourVie04 d in drapeauxTours)
        {
            if (!toursVivants.Contains(d.Tour)) continue;
            bool tenu = tenus.Contains(d.Tour);
            if (tenu && !d.ToastUnloaded)
                ctx.Journal($"PIEGE-VIE04 lecture tour {d.Tour} : broadcast Unloaded manqué nommé (PilesShow tient le Grid, Unloaded toast absent) — correctif PilesShow panneau hôte applicable");
            else if (tenu && d.ToastUnloaded)
                ctx.Journal($"PIEGE-VIE04 lecture tour {d.Tour} : retrait court-circuité nommé (PilesShow tient le Grid malgré Unloaded toast tiré) — relire RetirerDeLaPile avec trace");
            else
                ctx.Journal($"PIEGE-VIE04 lecture tour {d.Tour} : PilesShow hors de cause — racine cadre à nommer via le diagnostic identifié ci-dessus");
        }
    }

    // Diagnostic DirectlyOver identifié (patron MAX-07,
    // JournaliserDiagnosticRacine) + position du curseur :
    // ferme le trou de lisibilité de LibererSourisFocusAsync
    // sans toucher ScenarioBase.cs (partagé avec le lot
    // famille 50 000).
    private static void JournaliserDiagnosticRacineVie04(ContexteScenario ctx, string etape)
    {
        IInputElement? survole = Mouse.PrimaryDevice.DirectlyOver;
        string fenetreSurvolee = "aucune";
        string sourceDisposee = "?";
        if (survole is Visual visuel)
        {
            fenetreSurvolee = Window.GetWindow(visuel)?.Title ?? "aucune (détaché)";
            PresentationSource? source = PresentationSource.FromVisual(visuel);
            sourceDisposee = source == null ? "sans source (détaché)" : "connectée";
        }
        ctx.Journal($"PIEGE-VIE04 diagnostic [{etape}] : DirectlyOver = {survole?.GetType().Name ?? "null"} (fenêtre : {fenetreSurvolee}, source : {sourceDisposee}) ; curseur = {PositionCurseurTexte()} ; FocusedElement = {Keyboard.FocusedElement?.GetType().Name ?? "null"} ; Captured = {Mouse.Captured?.GetType().Name ?? "null"}");
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct PointEcranVie04 { public int X; public int Y; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointEcranVie04 point);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    private static string PositionCurseurTexte()
    {
        try
        {
            return GetCursorPos(out PointEcranVie04 point) ? $"({point.X},{point.Y})" : "inconnue";
        }
        catch
        {
            return "inconnue";
        }
    }

    // Curseur parqué au centre du harnais (patron MAX-07
    // LibererCurseurAsync) : filet de mesure de la séquence
    // B, pas une preuve de santé librairie. Retourne la
    // position initiale à restaurer, ou null si échec.
    private static async Task<(int X, int Y)?> ParquerCurseurAsync(ContexteScenario ctx)
    {
        try
        {
            (int X, int Y)? initiale = GetCursorPos(out PointEcranVie04 point)
                ? (point.X, point.Y)
                : null;
            Window? fenetre = Window.GetWindow(ctx.Zone);
            if (fenetre == null)
            {
                ctx.Journal("PIEGE-VIE04 curseur parqué : fenêtre du harnais introuvable, déplacement ignoré");
                return initiale;
            }
            Point centre = fenetre.PointToScreen(
                new Point(fenetre.ActualWidth / 2, fenetre.ActualHeight / 2));
            if (!SetCursorPos((int)centre.X, (int)centre.Y))
            {
                ctx.Journal("PIEGE-VIE04 curseur parqué : SetCursorPos a échoué, déplacement ignoré");
                return initiale;
            }
            Mouse.PrimaryDevice.Synchronize();
            await ctx.PomperAsync();
            await ctx.AttendreAsync(200);
            Mouse.PrimaryDevice.Synchronize();
            await ctx.PomperAsync();
            ctx.Journal($"PIEGE-VIE04 curseur parqué au centre du harnais ({(int)centre.X},{(int)centre.Y})");
            return initiale;
        }
        catch (Exception ex)
        {
            ctx.Journal($"PIEGE-VIE04 curseur parqué : échec ({ex.GetType().Name}), séquence sans déplacement physique");
            return null;
        }
    }

    private static void RestaurerCurseurVie04((int X, int Y) position)
    {
        try { SetCursorPos(position.X, position.Y); }
        catch { /* restauration au mieux : lecture déjà portée */ }
    }

    private static void DesactiverInfoBullesArbre(DependencyObject racine)
    {
        if (racine is FrameworkElement fe) ToolTipService.SetIsEnabled(fe, false);
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++) DesactiverInfoBullesArbre(VisualTreeHelper.GetChild(racine, i));
    }

    // Témoin natif VIE-04 (triage run 97c6278) : fenêtre du
    // cadre (10 ProgressBar indéterminées natives, RichTextBox
    // natif, Button natif avec ToolTip), info-bulles actives.
    // Journal seulement : nomme la rétention du cadre
    // (souris/info-bulle) si elle se reproduit sans nos
    // contrôles.
    private static async Task<int> TourTemoinNatifAsync(ContexteScenario ctx)
    {
        var references = new List<WeakReference<FrameworkElement>>();
        var hote = new Grid();
        var panneau = new StackPanel();
        hote.Children.Add(panneau);
        var crees = new List<FrameworkElement> { hote, panneau };
        ProgressBar? b = null;
        for (int i = 0; i < 10; i++)
        {
            b = new ProgressBar { Width = 320, IsIndeterminate = true };
            crees.Add(b);
            panneau.Children.Add(b);
        }
        b = null;
        var riche = new RichTextBox { Width = 420, Height = 140 };
        riche.AppendText("Fenêtre témoin natif");
        crees.Add(riche);
        panneau.Children.Add(riche);
        var bouton = new Button { Content = "Témoin", ToolTip = "Info-bulle témoin" };
        crees.Add(bouton);
        panneau.Children.Add(bouton);
        foreach (var c in crees) references.Add(new WeakReference<FrameworkElement>(c));

        var fenetre = new Window
        {
            Title = "Stress — témoin natif VIE-04",
            Width = 520,
            Height = 420,
            Left = 60,
            Top = 60,
            ShowActivated = false,
            Content = hote
        };
        fenetre.Show();
        await ctx.PomperAsync();
        await ctx.AttendreAsync(250);
        fenetre.Close();
        await ctx.PomperAsync();
        crees.Clear();
        fenetre = null!;
        hote = null!;
        panneau = null!;
        riche = null!;
        bouton = null!;
        await ctx.PomperAsync();
        ctx.MemoireApresCollecte();
        int vivantes = FabriqueStress.CompterVivantes(references);
        if (vivantes > 0)
            vivantes = await ctx.ForcerNettoyageJusquaStableAsync(
                () => FabriqueStress.CompterVivantes(references));
        return vivantes;
    }
}

// ---------------------------------------------------------------------
// VIE-05 — Clics et bascules en rafale ×1000
// ---------------------------------------------------------------------
public sealed class VieRafaleClics : ScenarioBase
{
    public override string Id => "VIE-05";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Rafales ×1000 : clics Button, bascules CheckBox/ToggleSwitch";
    public override string Controle => "ButtonCustom, CheckBoxCustom, ToggleSwitchCustom";
    public override string Description =>
        "1000 invocations du ButtonCustom via son AutomationPeer (chemin OnClick complet : Click + Command), " +
        "1000 bascules CheckBox et ToggleSwitch via IToggleProvider. Compteurs exacts exigés : 1000 Click, " +
        "1000 exécutions de commande, 500 Checked + 500 Unchecked par basculeur, état final = état initial.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : chronos mesurés
    // (journal 20261206-084834) : 1 000 invocations Button
    // 320 ms, 1 000 bascules CheckBox 1 225 ms, 1 000
    // bascules ToggleSwitch 1 718 ms ; total max 3 773 ms.
    // Dominant : les bascules ToggleSwitch (animation de
    // glissement par bascule). Seuil 15 000 sans mesure à
    // l'appui (×4 le max) : signalé à l'audit, conservé.
    public override long SeuilLentMs => 15000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var bouton = new ButtonCustom { Content = "Cible", Width = 200 };
        var caseCoche = new CheckBoxCustom { Content = "Case", IsChecked = false };
        var interrupteur = new ToggleSwitchCustom { IsChecked = false };
        panneau.Children.Add(bouton);
        panneau.Children.Add(caseCoche);
        panneau.Children.Add(interrupteur);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        int clics = 0, commandes = 0;
        bouton.Click += (_, _) => clics++;
        bouton.Command = new CommandeCompteur(() => commandes++);

        var pairBouton = UIElementAutomationPeer.CreatePeerForElement(bouton);
        var invocation = pairBouton.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
        ctx.Verifier(invocation != null, "IInvokeProvider introuvable sur ButtonCustom (AutomationPeer incomplet ?)");
        await ctx.ChronometrerAsync("1000 invocations ButtonCustom", async () =>
        {
            for (int i = 0; i < 1000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                invocation!.Invoke();
                if (i % 200 == 199) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"Click ×{clics}, Command ×{commandes}");
        ctx.VerifierEgal(1000, clics, "Événements Click après 1000 invocations");
        ctx.VerifierEgal(1000, commandes, "Exécutions de Command après 1000 invocations");

        await TesterBasculeAsync(ctx, "CheckBoxCustom", caseCoche);
        await TesterBasculeAsync(ctx, "ToggleSwitchCustom", interrupteur);
    }

    private static async Task TesterBasculeAsync(ContexteScenario ctx, string nom, CheckBox basculeur)
    {
        int coches = 0, decoches = 0;
        basculeur.Checked += (_, _) => coches++;
        basculeur.Unchecked += (_, _) => decoches++;

        var pair = UIElementAutomationPeer.CreatePeerForElement(basculeur);
        var bascule = pair.GetPattern(PatternInterface.Toggle) as IToggleProvider;
        ctx.Verifier(bascule != null, $"{nom} : IToggleProvider introuvable");

        await ctx.ChronometrerAsync($"1000 bascules {nom}", async () =>
        {
            for (int i = 0; i < 1000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                bascule!.Toggle();
                if (i % 200 == 199) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"{nom} : Checked ×{coches}, Unchecked ×{decoches}, IsChecked final={basculeur.IsChecked}");
        ctx.VerifierEgal(500, coches, $"{nom} : événements Checked");
        ctx.VerifierEgal(500, decoches, $"{nom} : événements Unchecked");
        ctx.VerifierEgal<bool?>(false, basculeur.IsChecked, $"{nom} : état final après 1000 bascules (pair)");
    }

    /// <summary>Commande minimale qui compte ses exécutions.</summary>
    private sealed class CommandeCompteur(Action executer) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => executer();
    }
}

// ---------------------------------------------------------------------
// VIE-06 — Molette en tempête sur scrollers imbriqués
// ---------------------------------------------------------------------
public sealed class VieMoletteTempete : ScenarioBase
{
    public override string Id => "VIE-06";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Molette en tempête ×500 : scrollers imbriqués, bouts, Delta extrêmes";
    public override string Controle => "ScrollViewerCustom, ListBoxCustom, WheelScrollHelper";
    public override string Description =>
        "500 événements molette synthétiques (PreviewMouseWheel + MouseWheel) sur un ScrollViewerCustom dans un " +
        "ScrollViewerCustom avec un ListBoxCustom dedans : offsets finaux bornés et sans NaN, relais au parent quand " +
        "la liste est au bout, Delta=0 sans effet, Delta énorme (−12 000 000, 100 000 crans) chronométré, et " +
        "Delta=int.MinValue (Math.Abs non gardé dans WheelScrollHelper.ScrollInnerList — RichTextBoxCustom garde ce cas). " +
        "Dangereux : le Delta énorme boucle 300 000 LineDown. int.MaxValue n'est pas exécuté (≈53 M de lignes, extrapolation journalisée).";
    public override bool Dangereux => true;
    public override TimeSpan Timeout => TimeSpan.FromSeconds(90);
    // Audit SeuilLentMs 2026-12-06 : tempête molette ×500
    // mesurée 2 611 ms (journal 20261206-084834) ; le Delta
    // de -12 000 000 (100 000 crans) est borné à 0 ms.
    // Dominant : les 500 événements molette synthétiques
    // (routage + relais entre scrollers imbriqués). Seuil
    // 20 000 sans mesure à l'appui (×5,4 le max 3 708 ms) :
    // signalé à l'audit, conservé comme garde.
    public override long SeuilLentMs => 20000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Structure : externe > panneau > interne > panneau > ListBox + remplissages.
        var liste = new ListBoxCustom
        {
            Width = 380,
            Height = 180,
            ItemsSource = Enumerable.Range(0, 200).Select(i => $"Ligne {i:000}").ToList()
        };
        var panneauInterne = new StackPanel();
        panneauInterne.Children.Add(liste);
        for (int i = 0; i < 20; i++)
            panneauInterne.Children.Add(new TextBlock { Text = $"Interne — remplissage {i}", Height = 24 });
        var interne = new ScrollViewerCustom { Width = 420, Height = 240, Content = panneauInterne };

        var panneauExterne = new StackPanel();
        panneauExterne.Children.Add(new TextBlock { Text = "Externe — début", FontWeight = FontWeights.Bold });
        panneauExterne.Children.Add(interne);
        for (int i = 0; i < 20; i++)
            panneauExterne.Children.Add(new TextBlock { Text = $"Externe — remplissage {i}", Height = 24 });
        var externe = new ScrollViewerCustom { Width = 460, Height = 360, Content = panneauExterne };

        ctx.Zone.Children.Add(externe);
        await ctx.PomperAsync();
        externe.UpdateLayout();

        var scrollListe = WheelScrollHelper.FindInnerScrollViewer(liste);
        ctx.Verifier(scrollListe != null, "ScrollViewer interne du ListBox introuvable");
        ctx.Journal($"ScrollableHeight : liste={scrollListe!.ScrollableHeight:0.0}, interne={interne.ScrollableHeight:0.0}, externe={externe.ScrollableHeight:0.0}");
        ctx.Verifier(scrollListe.ScrollableHeight > 0 && interne.ScrollableHeight > 0 && externe.ScrollableHeight > 0,
            "Un niveau n'est pas défilable : la tempête serait vide");

        var appareil = Mouse.PrimaryDevice;
        if (appareil == null)
        {
            ctx.Journal("⚠ Aucun MouseDevice primaire : molette synthétique impossible sur cette machine, scénario sauté sans anomalie.");
            return;
        }

        int exceptions = 0;
        string? derniereException = null;
        void Molette(UIElement cible, int delta)
        {
            try
            {
                var apercu = new MouseWheelEventArgs(appareil, Environment.TickCount, delta)
                {
                    RoutedEvent = UIElement.PreviewMouseWheelEvent,
                    Source = cible
                };
                cible.RaiseEvent(apercu);
                if (!apercu.Handled)
                {
                    var bulle = new MouseWheelEventArgs(appareil, Environment.TickCount, delta)
                    {
                        RoutedEvent = UIElement.MouseWheelEvent,
                        Source = cible
                    };
                    cible.RaiseEvent(bulle);
                }
            }
            catch (Exception ex)
            {
                exceptions++;
                derniereException = $"{ex.GetType().Name} : {ex.Message}";
                ctx.Journal($"💥 Exception molette (Delta={delta}) : {derniereException}");
            }
        }

        void VerifierOffsets(string phase)
        {
            foreach ((string nom, ScrollViewer sv) in new (string, ScrollViewer)[]
                     { ("liste", scrollListe), ("interne", interne), ("externe", externe) })
            {
                ctx.Verifier(!double.IsNaN(sv.VerticalOffset), $"{phase} : VerticalOffset NaN ({nom})");
                ctx.Verifier(sv.VerticalOffset >= 0 && sv.VerticalOffset <= sv.ScrollableHeight + 1,
                    $"{phase} : offset {nom}={sv.VerticalOffset:0.0} hors [0, {sv.ScrollableHeight:0.0}]");
            }
            ctx.Journal($"{phase} : offsets liste={scrollListe.VerticalOffset:0.0}, interne={interne.VerticalOffset:0.0}, externe={externe.VerticalOffset:0.0}");
        }

        // Phase A : tempête de 500 événements, deltas variés (hi-res ±1, 0, crans multiples).
        int[] deltas = { -120, -120, -240, 120, -1, 1, 0, -360, 120, -120 };
        await ctx.ChronometrerAsync("Tempête molette ×500 sur le ListBox", async () =>
        {
            for (int i = 0; i < 500; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                Molette(liste, deltas[i % deltas.Length]);
                if (i % 50 == 49) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
        });
        VerifierOffsets("Après tempête ×500");

        // Phase B : bouts — molette au-delà des extrémités ne doit rien casser ni dépasser.
        scrollListe.ScrollToEnd();
        interne.ScrollToEnd();
        externe.ScrollToEnd();
        await ctx.PomperAsync();
        for (int i = 0; i < 5; i++) Molette(liste, -120);
        await ctx.PomperAsync();
        VerifierOffsets("Au bout bas + molette descendante");
        ctx.Verifier(Math.Abs(scrollListe.VerticalOffset - scrollListe.ScrollableHeight) <= 1,
            "La liste a dépassé son bout bas");

        scrollListe.ScrollToHome();
        interne.ScrollToHome();
        externe.ScrollToHome();
        await ctx.PomperAsync();
        for (int i = 0; i < 5; i++) Molette(liste, 120);
        await ctx.PomperAsync();
        VerifierOffsets("Au bout haut + molette montante");
        ctx.Verifier(Math.Abs(scrollListe.VerticalOffset) <= 1, "La liste a dépassé son bout haut");

        // Phase C : relais — liste au bout bas, la molette doit faire défiler un ancêtre.
        scrollListe.ScrollToEnd();
        interne.ScrollToHome();
        externe.ScrollToHome();
        await ctx.PomperAsync();
        for (int i = 0; i < 3; i++) Molette(liste, -120);
        await ctx.PomperAsync();
        VerifierOffsets("Relais (liste au bout bas)");
        ctx.Verifier(interne.VerticalOffset > 0 || externe.VerticalOffset > 0,
            "Aucun relais : liste au bout bas, molette descendante, mais ni l'interne ni l'externe n'ont défilé");

        // Phase D : Delta = 0 — aucun effet.
        double avantListe = scrollListe.VerticalOffset, avantInterne = interne.VerticalOffset, avantExterne = externe.VerticalOffset;
        for (int i = 0; i < 10; i++) Molette(liste, 0);
        await ctx.PomperAsync();
        ctx.Verifier(scrollListe.VerticalOffset == avantListe && interne.VerticalOffset == avantInterne && externe.VerticalOffset == avantExterne,
            "Delta=0 a modifié un offset");

        // Phase E : Delta énorme (100 000 crans = 300 000 lignes dans WheelScrollHelper).
        ctx.Journal("Phase E : Delta énorme −12 000 000 (peut prendre quelques secondes)…");
        scrollListe.ScrollToHome();
        await ctx.PomperAsync();
        long msEnorme = ctx.Chronometrer("Molette Delta = −12 000 000 (100 000 crans)", () => Molette(liste, -12000000));
        await ctx.PomperAsync();
        ctx.Journal($"Extrapolation Delta=int.MaxValue : ≈53 000 000 de LineDown, soit ≈{msEnorme * 179:0} ms au rythme mesuré (non exécuté pour ne pas geler le harnais).");
        VerifierOffsets("Après Delta énorme");
        ctx.Verifier(Math.Abs(scrollListe.VerticalOffset - scrollListe.ScrollableHeight) <= 1,
            "Après Delta énorme, la liste n'est pas au bout bas");

        // Phase F : Delta = int.MinValue — Math.Abs(int.MinValue) lève OverflowException
        // si le code ne garde pas ce cas (RichTextBoxCustom le garde, WheelScrollHelper non).
        scrollListe.ScrollToHome();
        await ctx.PomperAsync();
        int exceptionsAvant = exceptions;
        Molette(liste, int.MinValue);
        await ctx.PomperAsync();
        if (exceptions > exceptionsAvant)
            ctx.Journal($"⚠ Constat : Delta=int.MinValue a levé {derniereException} (Math.Abs non gardé dans WheelScrollHelper.ScrollInnerList).");
        VerifierOffsets("Après Delta=int.MinValue");

        ctx.Verifier(exceptions == 0,
            $"{exceptions} exception(s) pendant la tempête molette, dernière : {derniereException}");
    }
}

// ---------------------------------------------------------------------
// VIE-07 — Glissement Slider pendant réécritures de binding
// ---------------------------------------------------------------------
public sealed class VieSliderBinding : ScenarioBase
{
    public override string Id => "VIE-07";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Glissement Slider pendant réécriture de binding (arrondi)";
    public override string Controle => "SliderCustom";
    public override string Description =>
        "Simule un glissement (2000 poses sinusoïdales fractionnaires) pendant que la source du Binding TwoWay " +
        "réécrit chaque valeur arrondie à l'entier (validation applicative pendant le drag). Aucune boucle : " +
        "événements bornés (≤ 3 par pose), valeur finale source = Slider = entier. " +
        "Note : DragCompleted n'est pas levé par des poses programmatiques (journalisé, pas vérifié).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : 2 000 poses de
    // glissement mesurées 63 ms (journal 20261206-084834) ;
    // total max 259 ms. Le coût est négligeable (poses DP
    // bornées, ≤ 3 événements par pose). Seuil 15 000 sans
    // aucune mesure à l'appui (×58 le max) : signalé à
    // l'audit, conservé comme garde anti-gel, non modifié
    // faute de coût dominant mesuré à justifier.
    public override long SeuilLentMs => 15000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var source = new SourceLieeStress();
        int reecritures = 0;
        source.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(SourceLieeStress.Valeur)) return;
            double arrondie = Math.Round(source.Valeur);
            if (arrondie != source.Valeur)
            {
                reecritures++;
                source.Valeur = arrondie; // réécriture pendant le « drag »
            }
        };

        var slider = new SliderCustom { Minimum = 0, Maximum = 100, Width = 360 };
        ctx.Zone.Children.Add(slider);
        await ctx.PomperAsync();
        BindingOperations.SetBinding(slider, SliderCustom.ValueProperty,
            new Binding(nameof(SourceLieeStress.Valeur)) { Source = source, Mode = BindingMode.TwoWay });
        await ctx.PomperAsync();

        int changements = 0, dragsTermines = 0;
        slider.ValueChanged += (_, _) => changements++;
        slider.DragCompleted += (_, _) => dragsTermines++;

        await ctx.ChronometrerAsync("2000 poses de glissement (sinusoïde)", async () =>
        {
            for (int i = 0; i < 2000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                slider.Value = 50 + 49 * Math.Sin(i * 0.05);
                if (i % 200 == 199) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
        });

        ctx.Journal($"ValueChanged ×{changements}, réécritures source ×{reecritures}, notifications source ×{source.NotificationsValeur}, DragCompleted ×{dragsTermines} (0 attendu en programmatique)");
        ctx.Journal($"Final : Slider={slider.Value}, source={source.Valeur}");
        ctx.Verifier(changements <= 2000 * 3,
            $"Boucle de coercition suspectée : {changements} ValueChanged pour 2000 poses (borne 6000)");
        ctx.Verifier(changements >= 1000, $"Propagation trop faible : {changements} ValueChanged pour 2000 poses");
        ctx.Verifier(Math.Abs(slider.Value - source.Valeur) <= 0.001,
            $"Slider ({slider.Value}) et source ({source.Valeur}) désynchronisés après le glissement");
        ctx.Verifier(Math.Abs(source.Valeur - Math.Round(source.Valeur)) <= 0.001,
            $"La réécriture d'arrondi n'a pas tenu : source={source.Valeur}");
        ctx.Verifier(reecritures > 0, "Aucune réécriture d'arrondi : le scénario n'a pas exercé le chemin visé");
    }
}

// ---------------------------------------------------------------------
// VIE-08 — TabControl : retrait de l'onglet sélectionné avec focus
// ---------------------------------------------------------------------
public sealed class VieTabControlRetrait : ScenarioBase
{
    public override string Id => "VIE-08";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "TabControl : retrait de l'onglet sélectionné pendant que son contenu a le focus";
    public override string Controle => "TabControlCustom";
    public override string Description =>
        "5 onglets, focus clavier dans le TextBox de l'onglet sélectionné, puis retrait de cet onglet : la sélection " +
        "doit rester valide, le focus ne doit pas rester sur un élément détaché, aucun crash. Puis retrait de tous " +
        "les onglets un par un et ré-ajout.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 207-863 ms. Dominant à nommer au prochain run :
    // retrait de l'onglet focalisé, vidage complet (5
    // retraits pompés) et ré-ajout — chronos de section
    // ajoutés ci-dessous. Seuil 15 000 sans mesure à
    // l'appui (×17 le max) : signalé, conservé comme garde.
    public override long SeuilLentMs => 15000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        var onglets = new TabControlCustom { Width = 520, Height = 300 };
        var champs = new List<TextBoxCustom>();
        var items = new List<TabItem>();
        for (int i = 0; i < 5; i++)
        {
            var champ = new TextBoxCustom { Text = $"Contenu {i}", Width = 300 };
            champs.Add(champ);
            var item = new TabItem { Header = $"Onglet {i}", Content = champ };
            items.Add(item);
            onglets.Items.Add(item);
        }
        ctx.Zone.Children.Add(onglets);
        await ctx.PomperAsync();

        onglets.SelectedIndex = 2;
        await ctx.PomperAsync();
        ctx.VerifierEgal(2, onglets.SelectedIndex, "Sélection initiale de l'onglet 2");

        champs[2].Focus();
        Keyboard.Focus(champs[2]);
        await ctx.PomperAsync();
        bool focusObtenu = champs[2].IsKeyboardFocused;
        ctx.Journal($"Focus clavier dans le champ de l'onglet 2 : {focusObtenu} (élément focalisé : {Keyboard.FocusedElement?.GetType().Name ?? "aucun"})");

        onglets.Items.Remove(items[2]);
        await ctx.PomperAsync();
        ctx.Journal($"Après retrait : SelectedIndex={onglets.SelectedIndex}, Items={onglets.Items.Count}, focalisé={Keyboard.FocusedElement?.GetType().Name ?? "aucun"}");
        ctx.VerifierEgal(4, onglets.Items.Count, "Nombre d'onglets après retrait");
        ctx.Verifier(onglets.SelectedIndex >= -1 && onglets.SelectedIndex < onglets.Items.Count,
            $"SelectedIndex invalide après retrait : {onglets.SelectedIndex}");
        if (focusObtenu)
        {
            ctx.Verifier(!ReferenceEquals(Keyboard.FocusedElement, champs[2]),
                "Le focus clavier est resté sur le champ de l'onglet retiré (élément détaché)");
            ctx.Verifier(!champs[2].IsKeyboardFocused, "Le champ retiré se croit encore focalisé");
        }
        else
        {
            ctx.Journal("⚠ Focus non obtenu avant retrait (fenêtre inactive ?) : vérification du focus détaché sautée.");
        }

        ChronoAudit("Retrait de l'onglet focalisé");
        // Retrait de tous les onglets, en sélectionnant chacun avant de le retirer.
        while (onglets.Items.Count > 0)
        {
            ctx.Annulation.ThrowIfCancellationRequested();
            onglets.SelectedIndex = 0;
            await ctx.PomperAsync();
            onglets.Items.RemoveAt(0);
            await ctx.PomperAsync();
            ctx.Verifier(onglets.SelectedIndex >= -1 && onglets.SelectedIndex < Math.Max(1, onglets.Items.Count),
                $"SelectedIndex invalide pendant le vidage : {onglets.SelectedIndex} (Items={onglets.Items.Count})");
        }
        ctx.Journal($"Après vidage : SelectedIndex={onglets.SelectedIndex}, SelectedItem={onglets.SelectedItem ?? "null"}");
        ctx.VerifierEgal(-1, onglets.SelectedIndex, "SelectedIndex sans aucun onglet");

        ChronoAudit("Vidage complet des onglets");
        foreach (var item in items) onglets.Items.Add(item);
        await ctx.PomperAsync();
        ctx.VerifierEgal(5, onglets.Items.Count, "Onglets ré-ajoutés");
        onglets.SelectedIndex = 4;
        await ctx.PomperAsync();
        ctx.VerifierEgal(4, onglets.SelectedIndex, "Sélection après ré-ajout complet");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// VIE-09 — Expander ×500 et SegmentedControl ×1000
// ---------------------------------------------------------------------
public sealed class VieExpanderSegmented : ScenarioBase
{
    public override string Id => "VIE-09";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Expander ×500 bascules et SegmentedControl ×1000 sélections";
    public override string Controle => "ExpanderCustom, SegmentedControlCustom";
    public override string Description =>
        "500 bascules IsExpanded sur un ExpanderCustom chargé de 20 contrôles (250 Expanded + 250 Collapsed exacts), " +
        "puis 1000 changements de sélection SegmentedControl sur 8 segments (1000 SelectionChanged exacts, chaque pose change la valeur).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : chronos mesurés
    // (journal 20261206-084834) : 500 bascules Expander
    // 562 ms, 1 000 sélections Segmented 292 ms ; total max
    // 1 280 ms. Dominant : les bascules Expander (layout du
    // contenu chargé à chaque bascule). Seuil 15 000 sans
    // mesure à l'appui (×12 le max) : signalé, conservé.
    public override long SeuilLentMs => 15000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var contenu = new StackPanel();
        for (int i = 0; i < 20; i++)
            contenu.Children.Add(FabriqueStress.CreerControleMixte(i));
        var expandeur = new ExpanderCustom
        {
            Width = 440,
            Header = "Section de stress",
            Content = contenu,
            IsExpanded = false
        };
        var segmente = new SegmentedControlCustom
        {
            Width = 440,
            ItemsSource = Enumerable.Range(0, 8).Select(i => $"Segment {i}").ToList()
        };
        panneau.Children.Add(expandeur);
        panneau.Children.Add(segmente);
        var defilement = new ScrollViewerCustom { Height = 430, Content = panneau };
        ctx.Zone.Children.Add(defilement);
        await ctx.PomperAsync();
        defilement.UpdateLayout();

        int expansions = 0, reductions = 0;
        expandeur.Expanded += (_, _) => expansions++;
        expandeur.Collapsed += (_, _) => reductions++;
        await ctx.ChronometrerAsync("500 bascules Expander", async () =>
        {
            for (int i = 0; i < 500; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                expandeur.IsExpanded = i % 2 == 0;
                if (i % 50 == 49) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"Expanded ×{expansions}, Collapsed ×{reductions}, IsExpanded final={expandeur.IsExpanded}");
        ctx.VerifierEgal(250, expansions, "Événements Expanded après 500 bascules");
        ctx.VerifierEgal(250, reductions, "Événements Collapsed après 500 bascules");
        ctx.VerifierEgal(false, expandeur.IsExpanded, "État final de l'Expander (500 bascules depuis fermé)");

        await ctx.PomperAsync(); // laisser passer l'éventuelle sélection initiale (v56)
        int selections = 0;
        segmente.SelectionChanged += (_, _) => selections++;
        ctx.Journal($"SegmentedControl : SelectedIndex initial={segmente.SelectedIndex}");
        await ctx.ChronometrerAsync("1000 sélections SegmentedControl", async () =>
        {
            for (int i = 0; i < 1000; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                segmente.SelectedIndex = (i + 1) % 8;
                if (i % 100 == 99) await ctx.PomperAsync();
            }
            await ctx.PomperAsync();
        });
        ctx.Journal($"SelectionChanged ×{selections}, SelectedIndex final={segmente.SelectedIndex}, SelectedItem={segmente.SelectedItem}");
        ctx.VerifierEgal(1000, selections, "Événements SelectionChanged (chaque pose change le segment)");
        ctx.VerifierEgal(1000 % 8, segmente.SelectedIndex, "SelectedIndex final du SegmentedControl");
    }
}

// ---------------------------------------------------------------------
// VIE-10 — Retrait / ré-ajout ×100 (même instance)
// ---------------------------------------------------------------------
public sealed class VieRetraitReajout : ScenarioBase
{
    public override string Id => "VIE-10";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Retrait/ré-ajout ×100 des mêmes instances : état et événements";
    public override string Controle => "ButtonCustom, CheckBoxCustom, ComboBoxCustom, TextBoxCustom, RichTextBoxCustom";
    public override string Description =>
        "Les mêmes instances sont retirées et ré-ajoutées 100 fois : Loaded ×101 / Unloaded ×100 exacts sur le bouton, " +
        "état préservé (texte, sélection, texte riche), et après les 100 cycles un clic = exactement un événement " +
        "Click (aucun abonnement doublé par les ré-ajouts).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : 100 cycles retrait/
    // ré-ajout mesurés 827-2 964 ms (journaux 2026-12-05/06) ;
    // total max 3 442 ms. Dominant : les cycles eux-mêmes
    // (déchargement/rechargement complet des templates à
    // chaque ré-ajout). Seuil 15 000 sans mesure à l'appui
    // (×4,4 le max) : signalé à l'audit, conservé.
    public override long SeuilLentMs => 15000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var panneau = new StackPanel();
        var bouton = new ButtonCustom { Content = "Témoin", Width = 200 };
        var caseCoche = new CheckBoxCustom { Content = "Témoin", IsChecked = true };
        var combo = new ComboBoxCustom
        {
            Width = 300,
            ItemsSource = new List<string> { "A", "B", "C", "D" },
            SelectedIndex = 2
        };
        var champ = new TextBoxCustom { Width = 300, Text = "Texte témoin à préserver" };
        var riche = new RichTextBoxCustom { Width = 420, Height = 120, Text = "Texte **riche** témoin" };
        var temoins = new FrameworkElement[] { bouton, caseCoche, combo, champ, riche };
        foreach (var t in temoins) panneau.Children.Add(t);
        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();

        int charges = 0, decharges = 0, clics = 0, coches = 0;
        bouton.Loaded += (_, _) => charges++;
        bouton.Unloaded += (_, _) => decharges++;
        bouton.Click += (_, _) => clics++;
        caseCoche.Checked += (_, _) => coches++;
        // Le premier Loaded a déjà eu lieu avant l'abonnement : on compte à partir de maintenant.
        int chargesBase = charges, dechargesBase = decharges;

        await ctx.ChronometrerAsync("100 cycles retrait/ré-ajout", async () =>
        {
            for (int i = 0; i < 100; i++)
            {
                ctx.Annulation.ThrowIfCancellationRequested();
                foreach (var t in temoins) panneau.Children.Remove(t);
                await ctx.PomperAsync();
                foreach (var t in temoins) panneau.Children.Add(t);
                await ctx.PomperAsync();
            }
        });
        ctx.Journal($"Loaded +{charges - chargesBase}, Unloaded +{decharges - dechargesBase} (100 cycles attendus chacun)");
        ctx.VerifierEgal(100, charges - chargesBase, "Événements Loaded pendant 100 ré-ajouts");
        ctx.VerifierEgal(100, decharges - dechargesBase, "Événements Unloaded pendant 100 retraits");

        ctx.VerifierEgal("Texte témoin à préserver", champ.Text, "Texte du TextBox après 100 cycles");
        ctx.VerifierEgal(2, combo.SelectedIndex, "Sélection du ComboBox après 100 cycles");
        ctx.VerifierEgal<bool?>(true, caseCoche.IsChecked, "État du CheckBox après 100 cycles");
        ctx.Verifier(riche.Text.Contains("riche"), "Texte du RichTextBox après 100 cycles");

        var pair = UIElementAutomationPeer.CreatePeerForElement(bouton);
        var invocation = pair.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
        ctx.Verifier(invocation != null, "IInvokeProvider introuvable sur le bouton témoin");
        invocation!.Invoke();
        await ctx.PomperAsync();
        ctx.Journal($"Click après 100 cycles : {clics} (1 attendu)");
        ctx.VerifierEgal(1, clics, "Un clic après 100 ré-ajouts doit lever exactement un Click");

        caseCoche.IsChecked = false;
        await ctx.PomperAsync();
        caseCoche.IsChecked = true;
        await ctx.PomperAsync();
        ctx.VerifierEgal(1, coches, "Un Checked après 100 ré-ajouts doit lever exactement un événement");
    }
}

// ---------------------------------------------------------------------
// VIE-11 — Fenêtres secondaires ouvertes/fermées ×20 (fuites)
// ---------------------------------------------------------------------
public sealed class VieFenetres20 : ScenarioBase
{
    public override string Id => "VIE-11";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Fenêtres secondaires ouvertes/fermées ×20 (fuites d'abonnements)";
    public override string Controle => "Fenêtre + contrôles mixtes (ThemeChanged)";
    public override string Description =>
        "20 fenêtres secondaires de 15 contrôles mixtes ouvertes puis fermées, bascule de thème à chaque fenêtre " +
        "(les contrôles s'abonnent à ThemeManager.ThemeChanged entre Loaded et Unloaded). À la fin : 0 instance " +
        "vivante par WeakReference — une fenêtre fermée qui reste référencée par l'événement statique serait une fuite.";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);
    // Audit SeuilLentMs 2026-12-06 : 20 fenêtres ouvertes/
    // fermées mesurées 6 190-16 117 ms (journaux
    // 2026-12-05/06) ; total max 18 012 ms. Dominant : la
    // création + premier layout de 20 fenêtres de 15
    // contrôles (HWND + templates). Seuil 30 000 = max
    // mesuré + marge ~66 %, conservé.
    public override long SeuilLentMs => 30000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        string? themeInitial = FabriqueStress.ThemeInitial();
        var references = new List<WeakReference<FrameworkElement>>();
        try
        {
            // Échauffement d'une fenêtre (templates de fenêtre, caches).
            await FenetreUnTourAsync(ctx, references, 0);
            long base0 = ctx.MemoireApresCollecte();
            references.Clear();
            ctx.Journal($"Base après échauffement : {FabriqueStress.Kio(base0)}");

            string[] noms = { "Dark", "Green", "Sunset", "Light" };
            await ctx.ChronometrerAsync("20 fenêtres ouvertes/fermées", async () =>
            {
                for (int i = 1; i <= 20; i++)
                {
                    ctx.Annulation.ThrowIfCancellationRequested();
                    await FenetreUnTourAsync(ctx, references, i);
                    ThemeManager.ApplyTheme(noms[i % noms.Length]);
                    await ctx.PomperAsync();
                    if (i % 5 == 0)
                        ctx.Journal($"Fenêtre {i}/20 fermée : mémoire {FabriqueStress.Kio(ctx.Memoire())}");
                }
            });

            await ctx.AttendreAsync(600); // laisse les minuteurs one-shot se terminer
            // Correctif 2026-12-04 (VIE-01 : 33 vivantes = exactement
            // une page, 49/50 collectées) : une fuite d'abonnement
            // statique retiendrait les 50 pages ; une seule page
            // retenue pointe une racine transitoire (focus clavier
            // ou souris sur un contrôle de la dernière page, tenue
            // par le périphérique d'entrée). On relâche le focus,
            // on pompe, puis on compte — et on journalise les types
            // vivants pour trancher au prochain run.
            // Libération souris/focus complète (triage run
            // 97c6278 : le seul ClearFocus laissait
            // MouseDevice._mouseOver retenir la dernière
            // fenêtre, et le plateau du run — 340/340 —
            // venait d'un abonnement descripteur de
            // présentateur jamais retiré, corrigé côté
            // librairie ; ce protocole sépare les deux :
            // expire à 0 après libération + stabilisation =
            // rétention bornée du cadre, plateau = fuite
            // nommée par les types ci-dessous).
            await ctx.LibererSourisFocusAsync();
            await ctx.AttendreAsync(200);
            long apres = ctx.MemoireApresCollecte();
            int vivantes = FabriqueStress.CompterVivantes(references);
            void JournaliserTypes(string etape)
            {
                var typesVivants = references
                    .Select(r => r.TryGetTarget(out FrameworkElement? el) ? el.GetType().Name : null)
                    .Where(n => n != null)
                    .GroupBy(n => n!)
                    .Select(g => $"{g.Key}×{g.Count()}");
                ctx.Journal($"Types encore vivants [{etape}] : {string.Join(", ", typesVivants)}");
            }
            if (vivantes > 0)
            {
                JournaliserTypes("avant stabilisation");
                vivantes = await ctx.ForcerNettoyageJusquaStableAsync(
                    () => FabriqueStress.CompterVivantes(references));
                apres = ctx.MemoireApresCollecte();
                if (vivantes > 0) JournaliserTypes("après stabilisation");
            }
            ctx.Journal($"Instances de fenêtres fermées encore vivantes : {vivantes} / {references.Count}");
            ctx.Verifier(vivantes == 0,
                $"{vivantes} instance(s) encore vivante(s) après 20 fermetures + GC forcé (abonnement statique non libéré probable)");
            FabriqueStress.VerifierCroissance(ctx, base0, apres, FabriqueStress.SeuilFuiteOctets, "20 fenêtres fermées");
        }
        finally
        {
            FabriqueStress.RestaurerTheme(themeInitial);
        }
    }

    private static async Task FenetreUnTourAsync(ContexteScenario ctx, List<WeakReference<FrameworkElement>> references, int tour)
    {
        var panneau = new StackPanel();
        var defilement = new ScrollViewerCustom { Content = panneau };
        var crees = new List<FrameworkElement> { defilement, panneau };
        FrameworkElement? controle = null; // hors boucle (audit round 5, famille VIE-01)
        for (int i = 0; i < 15; i++)
        {
            controle = FabriqueStress.CreerControleMixte(tour * 17 + i);
            crees.Add(controle);
            panneau.Children.Add(controle);
        }
        controle = null;
        foreach (var c in crees) references.Add(new WeakReference<FrameworkElement>(c));

        var fenetre = new Window
        {
            Title = $"Stress — fenêtre {tour}",
            Width = 480,
            Height = 400,
            Left = 70,
            Top = 70,
            ShowActivated = false,
            Content = defilement
        };
        fenetre.Show();
        await ctx.PomperAsync();
        fenetre.UpdateLayout();
        ctx.Verifier(fenetre.IsVisible, $"Fenêtre {tour} non visible après Show()");
        fenetre.Close();
        await ctx.PomperAsync();
        ctx.Verifier(!fenetre.IsVisible, $"Fenêtre {tour} encore visible après Close()");
        crees.Clear();
        fenetre = null!;
        defilement = null!;
        panneau = null!;
        await ctx.PomperAsync();
    }
}

// =====================================================================
// VIE-13 — Bouton IsLoading retiré : spinner arrêté, collectable (round 5)
// =====================================================================
public sealed class VieSpinnerRetrait : ScenarioBase
{
    public override string Id => "VIE-13";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Bouton IsLoading retiré de l'arbre : collectable";
    public override string Controle => "ButtonCustom";
    public override string Description =>
        "Un bouton en chargement (spinner RepeatBehavior.Forever) est retiré de l'arbre : " +
        "l'horloge d'animation doit s'arrêter au Unloaded (avant le round 5 elle tournait " +
        "pour toujours, retenant le bouton). Après collecte, l'instance doit être morte " +
        "par WeakReference ; ré-ajouté avec IsLoading toujours vrai, le spinner repart.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var reference = new WeakReference<ButtonCustom>(null!);
        ButtonCustom? bouton = new ButtonCustom { Content = "Chargement", IsLoading = true, Width = 160 };
        reference.SetTarget(bouton);
        ctx.Zone.Children.Add(bouton);
        await ctx.PomperAsync();
        ctx.Verifier(bouton.IsLoading, "IsLoading relu faux après pose");

        ctx.Zone.Children.Remove(bouton);
        bouton = null;
        await ctx.PomperAsync();
        ctx.MemoireApresCollecte();
        await ctx.PomperAsync();
        ctx.MemoireApresCollecte();
        bool vivant = reference.TryGetTarget(out _);
        ctx.Journal($"Bouton IsLoading retiré : vivant après collectes = {vivant}");
        ctx.Verifier(!vivant,
            "Bouton IsLoading retiré encore vivant après deux collectes : l'horloge du spinner ou un abonnement de présentateur retient l'instance (la variante B tranche)");

        // Variante B (triage run 97c6278) : même retrait
        // sans IsLoading — si B survit aussi, le rétenteur
        // n'est pas l'horloge du spinner (nommé au triage :
        // AddValueChanged du descripteur de présentateur,
        // clé forte jamais retirée ; l'horloge, elle,
        // s'arrête au Unloaded).
        var referenceB = new WeakReference<ButtonCustom>(null!);
        ButtonCustom? boutonB = new ButtonCustom { Content = "Sans chargement", Width = 160 };
        referenceB.SetTarget(boutonB);
        ctx.Zone.Children.Add(boutonB);
        await ctx.PomperAsync();
        ctx.Zone.Children.Remove(boutonB);
        boutonB = null;
        await ctx.PomperAsync();
        ctx.MemoireApresCollecte();
        await ctx.PomperAsync();
        ctx.MemoireApresCollecte();
        bool vivantB = referenceB.TryGetTarget(out _);
        ctx.Journal($"Bouton sans IsLoading retiré : vivant après collectes = {vivantB}");
        ctx.Verifier(!vivantB,
            "Bouton sans IsLoading retiré encore vivant : le rétenteur n'est pas l'horloge du spinner (abonnement descripteur de présentateur non retiré)");

        // Variante C : ré-ajouté avec IsLoading, le spinner
        // repart (angle qui avance entre deux échantillons).
        var boutonC = new ButtonCustom { Content = "Rechargement", IsLoading = true, Width = 160 };
        ctx.Zone.Children.Add(boutonC);
        await ctx.PomperAsync();
        boutonC.UpdateLayout();
        var spinner = ValAide.Partie<System.Windows.Shapes.Ellipse>(boutonC, "PART_LoadingSpinner");
        ctx.Verifier(spinner != null, "PART_LoadingSpinner introuvable après ré-ajout");
        double AngleSpinner() => (spinner!.RenderTransform as RotateTransform)?.Angle ?? double.NaN;
        double angle1 = AngleSpinner();
        await ctx.AttendreAsync(200);
        await ctx.PomperAsync();
        double angle2 = AngleSpinner();
        ctx.Journal($"Spinner ré-ajouté : angle {angle1:0.0} -> {angle2:0.0}");
        ctx.Verifier(!double.IsNaN(angle1) && !double.IsNaN(angle2) && Math.Abs(angle2 - angle1) > 0.5,
            $"Spinner immobile après ré-ajout (angle {angle1:0.0} -> {angle2:0.0}) : l'horloge ne repart pas au Loaded");
        ctx.Zone.Children.Remove(boutonC);
        await ctx.PomperAsync();
    }
}

// =====================================================================
// VIE-14 — Toast : fermé sans espace, retrait SilentUpdate, timer pause (audit 2026-12-05)
// =====================================================================
public sealed class VieToastCycle : ScenarioBase
{
    public override string Id => "VIE-14";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "Toast : espace fermé nul, retrait sous SilentUpdate, minuteur en pause";
    public override string Controle => "ToastCustom";
    public override string Description =>
        "Audit profond 2026-12-05 : un toast fermé dans un StackPanel ne réserve plus 240x64 ; un toast Show fermé " +
        "sous SilentUpdate est retiré de l'arbre (avant : retenu pour la vie du panneau) ; un toast retiré de l'arbre " +
        "puis ré-ajouté reprend son compte à rebours sans le redémarrer et finit par se fermer ; la Margin posée par " +
        "le consommateur survit à l'application du template.";
    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 3 526 ms). Dominant par construction : 3 100 ms
    // d'attentes délibérées (400 + 1 500 + 1 200) — la
    // preuve de pause/reprise du minuteur exige du temps
    // réel. Le solde (~400 ms) = pompes et poses Margin.
    public override long SeuilLentMs => 5000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var pile = new StackPanel { Width = 400 };
        var toast = new ToastCustom { Title = "Titre", Message = "Message", Duration = 0 };
        pile.Children.Add(toast);
        ctx.Zone.Children.Add(pile);
        await ctx.PomperAsync();
        ctx.Journal($"Toast fermé dans StackPanel : taille désirée {toast.DesiredSize.Width}x{toast.DesiredSize.Height}");
        Exiger(toast.DesiredSize.Width <= 1 && toast.DesiredSize.Height <= 1,
            $"Toast fermé réserve {toast.DesiredSize.Width}x{toast.DesiredSize.Height}, attendu ~0");
        // Filet marge fermée (triage round 5, VIE-14 : le
        // 32x32 venait de la marge de coin 16 posée par
        // ApplyPosition — MeasureCore ajoute la Margin après
        // le (0,0) de MeasureOverride). Fermé, la marge
        // effective vaut 0 ; la marge consommateur posée
        // ci-dessous (40) doit être adoptée et reposée à
        // l'ouverture (vérifié plus bas après réapplication).
        ctx.Journal($"Toast fermé : Margin effective {toast.Margin} (0 attendu)");
        Exiger(toast.Margin == new Thickness(0),
            $"Toast fermé : Margin effective {toast.Margin}, attendu 0 (marge de coin réservée à tort)");

        // Margin consommateur préservée après réapplication.
        toast.Margin = new Thickness(40, 40, 40, 40);
        toast.IsOpen = true;
        await ctx.PomperAsync();
        toast.Style = new Style(typeof(ToastCustom));
        await ctx.PomperAsync();
        toast.Style = null;
        await ctx.PomperAsync();
        ctx.Journal($"Margin après réapplication : {toast.Margin}");
        Exiger(toast.Margin.Left >= 40 && toast.Margin.Top >= 40,
            $"Margin consommateur écrasée : {toast.Margin}, attendu >= 40");

        // Margin 0 explicite posée fermé (re-vérification
        // 2026-12-05, VIE-14) : adoptée comme marge de coin,
        // l'ouverture ne restaure pas 16.
        toast.IsOpen = false;
        await ctx.PomperAsync();
        Exiger(toast.Margin == new Thickness(0),
            $"Toast fermé (avant Margin 0) : Margin effective {toast.Margin}, attendu 0");
        toast.Margin = new Thickness(0);
        toast.IsOpen = true;
        await ctx.PomperAsync();
        Exiger(toast.Margin == new Thickness(0),
            $"Margin 0 posée fermé non adoptée : {toast.Margin}, attendu 0 à l'ouverture");

        // Binding sur Margin (re-vérification 2026-12-05) :
        // les poses du contrôle passent par SetCurrentValue,
        // le Binding survit aux fermetures ; une poussée de
        // la source pendant la fermeture est adoptée sans
        // réserver d'espace, et reposée à l'ouverture.
        toast.Tag = new Thickness(33, 33, 33, 33);
        toast.SetBinding(FrameworkElement.MarginProperty,
            new Binding("Tag") { Source = toast });
        await ctx.PomperAsync();
        Exiger(toast.Margin.Left == 33,
            $"Binding Margin : {toast.Margin}, attendu 33");
        toast.IsOpen = false;
        await ctx.PomperAsync();
        Exiger(toast.Margin == new Thickness(0),
            $"Toast fermé avec Binding Margin : marge effective {toast.Margin}, attendu 0");
        toast.Tag = new Thickness(55, 55, 55, 55);
        await ctx.PomperAsync();
        Exiger(toast.Margin == new Thickness(0),
            $"Binding poussé fermé : marge effective {toast.Margin}, attendu 0");
        toast.IsOpen = true;
        await ctx.PomperAsync();
        Exiger(toast.Margin.Left == 55,
            $"Binding Margin après réouverture : {toast.Margin}, attendu 55 (Binding détruit ou adoption ratée)");

        // Pause/reprise du minuteur.
        toast.Duration = 1.2;
        toast.IsOpen = false;
        await ctx.PomperAsync();
        toast.IsOpen = true;
        await ctx.AttendreAsync(400);
        pile.Children.Remove(toast);
        await ctx.AttendreAsync(1500);
        pile.Children.Add(toast);
        await ctx.PomperAsync();
        bool encoreOuvert = toast.IsOpen;
        ctx.Journal($"Après retrait 1,5 s + ré-ajout : IsOpen = {encoreOuvert} (pause attendue)");
        Exiger(encoreOuvert, "Le minuteur a expiré pendant le retrait (pause au Unloaded absente)");
        await ctx.AttendreAsync(1200);
        Exiger(!toast.IsOpen, "Le toast ne s'est pas fermé après reprise du minuteur");

        // Retrait sous SilentUpdate.
        int enfantsAvant = pile.Children.Count;
        ToastCustom.Show(pile, "Silencieux", "fermé sans Closed", ToastType.Info, 0);
        await ctx.PomperAsync();
        var toastShow = pile.Children.OfType<ToastCustom>().FirstOrDefault(x => !ReferenceEquals(x, toast));
        Exiger(toastShow != null, "Toast Show introuvable dans le panneau");
        if (toastShow != null)
        {
            using (SilentUpdate.Begin())
            {
                toastShow.IsOpen = false;
            }
            await ctx.PomperAsync();
            bool retire = !pile.Children.Contains(toastShow);
            ctx.Journal($"Fermeture SilentUpdate : retiré de l'arbre = {retire}");
            Exiger(retire, "Toast Show fermé sous SilentUpdate encore dans l'arbre");
        }

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VIE-15 — ScrollViewerCustom : taille rendue, source hors arbre, popup (audit v59 équipe 3, C4/C7)
// =====================================================================
public sealed class VieScrollViewerTailleEtPopup : ScenarioBase
{
    public override string Id => "VIE-15";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "ScrollViewerCustom : Height=80 rend 80 ; molette hors arbre et popup ne défilent pas la page";
    public override string Controle => "ScrollViewerCustom, ListBoxCustom, ComboBoxCustom";
    public override string Description =>
        "Audit v59 équipe 3 C4/C7 : les Setter MinWidth/MinHeight du style par défaut étaient actifs " +
        "au runtime (Height=80 rendait 120, viewers internes des listes héritiers) — retirés, la " +
        "taille au dépôt vient de l'assembly Design. Le walk molette ne défile ce viewer que si la " +
        "remontée le rencontre : une source hors de son arbre (détachée, autre popup) ne fait plus " +
        "défiler la page derrière. Une molette sur la liste déroulée d'un ComboBoxCustom au bout " +
        "laisse l'offset de la page inchangé.";

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        // Compteur d'exceptions Dispatcher (triage run
        // 97c6278, VIE-15) : le run classait ce scénario OK
        // pendant qu'une ArgumentOutOfRangeException de
        // VirtualizingStackPanel.InsertContainer partait du
        // UpdateLayout différé d'InitializeViewport. Toute
        // exception Dispatcher du scénario est comptée et
        // marquée gérée ; le verdict exige 0.
        int exceptionsDispatcher = 0;
        void CompterException(object? s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            exceptionsDispatcher++;
            e.Handled = true;
        }
        ctx.Zone.Dispatcher.UnhandledException += CompterException;

        var appareil = Mouse.PrimaryDevice;
        if (appareil == null)
        {
            ctx.Journal("⚠ Aucun MouseDevice primaire : molette synthétique impossible, scénario sauté sans anomalie.");
            return;
        }

        void Molette(UIElement cible, int delta, DependencyObject? sourceForcee = null)
        {
            var apercu = new MouseWheelEventArgs(appareil, Environment.TickCount, delta)
            {
                RoutedEvent = UIElement.PreviewMouseWheelEvent,
                Source = sourceForcee ?? cible
            };
            cible.RaiseEvent(apercu);
            if (!apercu.Handled)
            {
                var bulle = new MouseWheelEventArgs(appareil, Environment.TickCount, delta)
                {
                    RoutedEvent = UIElement.MouseWheelEvent,
                    Source = sourceForcee ?? cible
                };
                cible.RaiseEvent(bulle);
            }
        }

        // --- C4 : Height=80 rend 80 (viewer direct et liste héritière).
        var contenu = new StackPanel();
        for (int i = 0; i < 40; i++)
            contenu.Children.Add(new TextBlock { Text = $"Ligne {i}", Height = 24 });
        var viewer = new ScrollViewerCustom { Width = 240, Height = 80, Content = contenu };
        ctx.Zone.Children.Add(viewer);
        await ctx.PomperAsync();
        viewer.UpdateLayout();
        ctx.Journal($"Viewer Height=80 -> ActualHeight {viewer.ActualHeight:0.0}");
        Exiger(Math.Abs(viewer.ActualHeight - 80) < 0.5,
            $"Viewer : ActualHeight {viewer.ActualHeight:0.0}, attendu 80 (ancien MinHeight du style : 120)");

        var items = new List<string>();
        for (int i = 0; i < 100; i++) items.Add($"Item {i}");
        var liste = new ListBoxCustom { ItemsSource = items, Width = 240, Height = 80 };
        ctx.Zone.Children.Add(liste);
        await ctx.PomperAsync();
        liste.UpdateLayout();
        ctx.Journal($"ListBox Height=80 -> ActualHeight {liste.ActualHeight:0.0}");
        Exiger(Math.Abs(liste.ActualHeight - 80) < 0.5,
            $"ListBox : ActualHeight {liste.ActualHeight:0.0}, attendu 80 (viewer interne héritier de l'ancien minimum)");

        // --- C7 : source hors arbre -> ce viewer ne défile pas.
        Exiger(viewer.ScrollableHeight > 0, $"Préparation C7 : ScrollableHeight {viewer.ScrollableHeight}, attendu > 0");
        var detache = new Border { Width = 10, Height = 10 };
        var argsDetache = new MouseWheelEventArgs(appareil, Environment.TickCount, -120)
        {
            RoutedEvent = UIElement.PreviewMouseWheelEvent,
            Source = detache
        };
        viewer.RaiseEvent(argsDetache);
        await ctx.PomperAsync();
        ctx.Journal($"Source détachée : offset {viewer.VerticalOffset:0.0}, Handled {argsDetache.Handled}");
        Exiger(viewer.VerticalOffset == 0,
            $"C7 : offset {viewer.VerticalOffset:0.0}, attendu 0 (source hors arbre, page défilée à tort)");
        Exiger(!argsDetache.Handled, "C7 : événement consommé pour une source hors arbre");

        Molette(viewer, -120);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"Molette normale : offset {viewer.VerticalOffset:0.0}");
        Exiger(viewer.VerticalOffset > 0, $"Contrôle : offset {viewer.VerticalOffset:0.0}, attendu > 0 (molette normale toujours active)");

        ctx.Etape("VIE-15 : popup ComboBox au bout");
        // --- Popup ComboBoxCustom au bout : la page ne défile pas.
        var combo = new ComboBoxCustom { Width = 240, ItemsSource = items };
        var panneauPage = new StackPanel();
        panneauPage.Children.Add(combo);
        for (int i = 0; i < 40; i++)
            panneauPage.Children.Add(new TextBlock { Text = $"Page {i}", Height = 24 });
        var page = new ScrollViewerCustom { Width = 420, Height = 300, Content = panneauPage };
        ctx.Zone.Children.Add(page);
        await ctx.PomperAsync();
        page.UpdateLayout();
        Exiger(page.ScrollableHeight > 0, $"Préparation popup : page ScrollableHeight {page.ScrollableHeight}, attendu > 0");

        combo.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        var popup = ValAide.Partie<System.Windows.Controls.Primitives.Popup>(combo, "PART_Popup");
        ctx.Verifier(popup?.Child != null, "Popup PART_Popup du ComboBoxCustom introuvable ou sans enfant");
        ScrollViewer? svListe = ValAide.Trouver<ScrollViewer>(popup!.Child!);
        ctx.Verifier(svListe != null, "ScrollViewer de la liste déroulée introuvable");
        ctx.Journal($"Liste déroulée : ScrollableHeight {svListe!.ScrollableHeight:0.0}");
        Exiger(svListe.ScrollableHeight > 0, $"Liste déroulée : ScrollableHeight {svListe.ScrollableHeight}, attendu > 0 (100 items)");

        svListe.ScrollToEnd();
        await ctx.PomperAsync();
        double pageAvant = page.VerticalOffset;
        double listeAuBout = svListe.VerticalOffset;
        var cibleListe = ValAide.Trouver<System.Windows.Controls.ListBox>(popup.Child!) as UIElement ?? svListe;
        Molette(cibleListe, -120);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"Molette popup au bout : page {page.VerticalOffset:0.0} (avant {pageAvant:0.0}), liste {svListe.VerticalOffset:0.0} (bout {listeAuBout:0.0})");
        Exiger(Math.Abs(page.VerticalOffset - pageAvant) < 0.5,
            $"Popup : page {page.VerticalOffset:0.0}, attendu inchangée {pageAvant:0.0} (la page derrière a défilé)");
        Exiger(Math.Abs(svListe.VerticalOffset - listeAuBout) < 0.5,
            $"Popup : liste {svListe.VerticalOffset:0.0}, attendu au bout {listeAuBout:0.0}");

        // Molettes répétées au bout puis retour (triage run
        // 97c6278) : l'offset ne doit jamais dépasser
        // l'étendue (le OnMouseWheel natif en bulle posait
        // un offset au-delà, chemin fragile du VSP après
        // Reset) et la molette haut doit re-défiler.
        for (int i = 0; i < 5; i++)
        {
            Molette(cibleListe, -120);
            await ctx.PomperAsync();
        }
        ctx.Journal($"Molettes ×5 au bout : liste {svListe.VerticalOffset:0.0}, max {svListe.ScrollableHeight:0.0}");
        Exiger(svListe.VerticalOffset <= svListe.ScrollableHeight + 0.5,
            $"Popup : offset {svListe.VerticalOffset:0.0} au-delà du max {svListe.ScrollableHeight:0.0} après molettes au bout");
        Molette(cibleListe, 120);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"Molette haut depuis le bout : liste {svListe.VerticalOffset:0.0}");
        Exiger(svListe.VerticalOffset < listeAuBout - 0.5,
            $"Popup : molette haut sans effet (offset {svListe.VerticalOffset:0.0}, bout {listeAuBout:0.0})");
        svListe.ScrollToEnd();
        await ctx.PomperAsync();

        combo.IsDropDownOpen = false;
        await ctx.PomperAsync();

        ctx.Etape("VIE-15 : mutation pendant ouverture");
        // Mutation pendant l'ouverture (triage run 97c6278) :
        // la séquence qui levait InsertContainer —
        // ouverture (Refresh Reset), ScrollToEnd, retrait
        // en fin pendant qu'on est au bout (l'étendue
        // rétrécit sous l'offset), ajouts, molettes,
        // réouverture. Aucune exception Dispatcher tolérée.
        var mutables = new System.Collections.ObjectModel.ObservableCollection<string>();
        for (int i = 0; i < 100; i++) mutables.Add($"M {i}");
        var comboMut = new ComboBoxCustom { Width = 240, ItemsSource = mutables };
        ctx.Zone.Children.Add(comboMut);
        await ctx.PomperAsync();
        comboMut.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        var popupMut = ValAide.Partie<System.Windows.Controls.Primitives.Popup>(comboMut, "PART_Popup");
        ctx.Verifier(popupMut?.Child != null, "Popup du ComboBox mutant introuvable");
        ScrollViewer? svMut = ValAide.Trouver<ScrollViewer>(popupMut!.Child!);
        ctx.Verifier(svMut != null, "ScrollViewer de la liste mutante introuvable");
        svMut!.ScrollToEnd();
        await ctx.PomperAsync();
        for (int i = 0; i < 30; i++) mutables.RemoveAt(mutables.Count - 1);
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"Mutation ouverte (retrait 30 au bout) : offset {svMut.VerticalOffset:0.0}, max {svMut.ScrollableHeight:0.0}");
        Exiger(svMut.VerticalOffset <= svMut.ScrollableHeight + 0.5,
            $"Mutation ouverte : offset {svMut.VerticalOffset:0.0} au-delà du max {svMut.ScrollableHeight:0.0} après retrait au bout");
        svMut.ScrollToEnd();
        await ctx.PomperAsync();
        for (int i = 0; i < 50; i++) mutables.Add($"M+ {i}");
        await ctx.PomperAsync();
        var cibleMut = ValAide.Trouver<System.Windows.Controls.ListBox>(popupMut.Child!) as UIElement ?? svMut;
        for (int i = 0; i < 5; i++)
        {
            Molette(cibleMut, -120);
            await ctx.PomperAsync();
        }
        svMut.ScrollToEnd();
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        comboMut.IsDropDownOpen = false;
        await ctx.PomperAsync();
        comboMut.IsDropDownOpen = true;
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        svMut.ScrollToEnd();
        await ctx.PomperAsync();
        await ctx.PomperAsync();
        ctx.Journal($"Réouverture + ScrollToEnd : offset {svMut.VerticalOffset:0.0}, max {svMut.ScrollableHeight:0.0}");
        Exiger(svMut.VerticalOffset <= svMut.ScrollableHeight + 0.5,
            $"Réouverture : offset {svMut.VerticalOffset:0.0} au-delà du max {svMut.ScrollableHeight:0.0}");
        comboMut.IsDropDownOpen = false;
        await ctx.PomperAsync();

        ctx.Etape("VIE-15 : verdict exceptions Dispatcher");
        Exiger(exceptionsDispatcher == 0,
            $"Exceptions Dispatcher pendant VIE-15 : {exceptionsDispatcher}, attendu 0 (VirtualizingStackPanel.InsertContainer, triage run 97c6278)");
        ctx.Zone.Dispatcher.UnhandledException -= CompterException;

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// VIE-16 — Collection partagée longue-vie : aucun contrôle retenu
// après retrait (fuite INCC directe, 2026-12-05)
// =====================================================================
// Doublons égaux par Id, noms distincts (filet P10).
internal sealed class ItemEgalVie16
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
    public override bool Equals(object? obj) => obj is ItemEgalVie16 autre && autre.Id == Id;
    public override int GetHashCode() => Id;
    public override string ToString() => Nom;
}

// Equals qui lève (filet P6 : défilement d'ouverture).
internal sealed class ItemEqualsHostileVie16
{
    public override bool Equals(object? obj) => throw new InvalidOperationException("Equals hostile (filet P6)");
    public override int GetHashCode() => 7;
    public override string ToString() => "hostile";
}

// INCC qui lève un Replace à indices New/Old différents
// (filet P9 ; indices décalés posés par réflexion, aucun
// constructeur public ne les permet).
internal sealed class CollectionReplaceDecaleVie16 : System.Collections.IList,
    System.Collections.Specialized.INotifyCollectionChanged
{
    private readonly List<object?> _items = new();
    public event System.Collections.Specialized.NotifyCollectionChangedEventHandler? CollectionChanged;

    public void Ajouter(object? valeur) => _items.Add(valeur);

    public void RemplacerDecale(object? nouveau)
    {
        object? ancien = _items[0];
        _items[0] = nouveau;
        // Aucun constructeur public ne permet des indices New/Old
        // différents : construction à l'indice New, puis champ
        // _oldStartingIndex posé par réflexion (filet P9 : une
        // source INCC hostile peut livrer de tels arguments).
        var args = new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
            System.Collections.Specialized.NotifyCollectionChangedAction.Replace,
            new List<object?> { nouveau }, new List<object?> { ancien }, 1);
        typeof(System.Collections.Specialized.NotifyCollectionChangedEventArgs)
            .GetField("_oldStartingIndex",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(args, 0);
        CollectionChanged?.Invoke(this, args);
    }

    public int Count => _items.Count;
    public bool IsReadOnly => false;
    public bool IsFixedSize => false;
    public bool IsSynchronized => false;
    public object SyncRoot => this;
    public object? this[int index] { get => _items[index]; set => _items[index] = value; }
    public int Add(object? value) { _items.Add(value); return _items.Count - 1; }
    public void Clear() => _items.Clear();
    public bool Contains(object? value) => _items.Contains(value);
    public int IndexOf(object? value) => _items.IndexOf(value);
    public void Insert(int index, object? value) => _items.Insert(index, value);
    public void Remove(object? value) => _items.Remove(value);
    public void RemoveAt(int index) => _items.RemoveAt(index);
    public void CopyTo(Array array, int index) => ((System.Collections.ICollection)_items).CopyTo(array, index);
    public System.Collections.IEnumerator GetEnumerator() => _items.GetEnumerator();
}

public sealed class VieCollectionPartagee : ScenarioBase
{
    public override string Id => "VIE-16";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "ObservableCollection partagée : contrôles retirés collectables, resynchronisation au retour";
    public override string Controle => "ComboBoxCustom, SegmentedControlCustom, SearchBoxCustom, AutoCompleteBoxCustom, TagBoxCustom, ListBoxCustom (témoin)";
    public override string Description =>
        "Fuite prouvée 2026-12-05 : ComboBoxCustom (et la famille Segmented/Search/AutoComplete/TagBox) s'abonnait " +
        "directement à la collection INCC du consommateur sans désabonnement au Unloaded — une ObservableCollection " +
        "partagée/longue-vie (VM) retenait le contrôle retiré indéfiniment. Filet : contrôles liés à une collection " +
        "partagée gardée vivante par le scénario, affichés, retirés, GC forcé → 0 vivant (nettoyage cadre répété " +
        "jusqu'à stabilité : la rétention bornée du cadre expire, un abonnement fautif plafonne et le survivant est " +
        "nommé au journal). Resynchronisation vérifiée avant le comptage : mutation de la collection pendant le " +
        "détachement, ré-ajout, la sélection/le miroir reflètent le nouvel état (ComboBox, Segmented, TagBox). " +
        "ListBoxCustom en témoin (chemin natif faible) et ListBox du cadre en témoin de parité (journalisé à part). " +
        "Re-vérification INCC faible : suggestions SearchBox/AutoComplete resynchronisées à l'ouverture " +
        "programmatique après détachement, sélection Segmented posée détachée sur un item ajouté hors arbre, " +
        "Text ComboBox non éditable posé détaché, miroir TagBox sur mutation à compte net nul (Replace hors " +
        "arbre), et collections hostiles — accesseur remove qui lève (le contrôle retiré reste collectable : " +
        "le manager faible ne retient pas, la double livraison est dédupliquée côté TagBox) et accesseur add " +
        "qui lève une fois (l'entrée du manager nettoyée laisse la source vivante au retour).";
    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);
    // Audit SeuilLentMs 2026-12-06 : totaux mesurés
    // 2 338-2 411 ms (2 runs). Dominant par construction :
    // les nettoyages cadre jusqu'à stabilité (chaque ronde
    // = 3 × 450 ms d'attentes + GC forcés) et les
    // resynchronisations après détachement — chronos de
    // section ajoutés ci-dessous pour nommer la part des
    // nettoyages. Seuil 15 000 sans mesure à l'appui
    // (×6,2 le max) : signalé à l'audit, conservé.
    public override long SeuilLentMs => 15000;

    // Collection INCC hostile : l'accesseur remove lève
    // toujours (le délégué du manager faible reste sur la
    // source à chaque désabonnement). IList pour les
    // filets de compte et la matérialisation.
    private sealed class CollectionRemoveHostile : System.Collections.IList,
        System.Collections.Specialized.INotifyCollectionChanged
    {
        private readonly List<object?> _items = new();
        private System.Collections.Specialized.NotifyCollectionChangedEventHandler? _handlers;

        public event System.Collections.Specialized.NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add => _handlers += value;
            remove => throw new InvalidOperationException("remove hostile (filet VIE-16)");
        }

        private void Lever(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
            => _handlers?.Invoke(this, e);

        public int Add(object? value)
        {
            _items.Add(value);
            Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
                System.Collections.Specialized.NotifyCollectionChangedAction.Add, value, _items.Count - 1));
            return _items.Count - 1;
        }

        public void Insert(int index, object? value)
        {
            _items.Insert(index, value);
            Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
                System.Collections.Specialized.NotifyCollectionChangedAction.Add, value, index));
        }

        public object? this[int index]
        {
            get => _items[index];
            set
            {
                object? ancien = _items[index];
                _items[index] = value;
                Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
                    System.Collections.Specialized.NotifyCollectionChangedAction.Replace, value, ancien, index));
            }
        }

        public int Count => _items.Count;
        public bool IsReadOnly => false;
        public bool IsFixedSize => false;
        public bool IsSynchronized => false;
        public object SyncRoot => this;
        public void Clear() { _items.Clear(); Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Reset)); }
        public bool Contains(object? value) => _items.Contains(value);
        public int IndexOf(object? value) => _items.IndexOf(value);
        public void Remove(object? value) { int i = _items.IndexOf(value); if (i >= 0) RemoveAt(i); }
        public void RemoveAt(int index) { object? ancien = _items[index]; _items.RemoveAt(index); Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Remove, ancien, index)); }
        public void CopyTo(Array array, int index) => ((System.Collections.ICollection)_items).CopyTo(array, index);
        public System.Collections.IEnumerator GetEnumerator() => _items.GetEnumerator();
    }

    // Collection qui livre deux fois la même instance
    // d'arguments par mutation (délégués du manager
    // accumulés après des désabonnements hostiles).
    private sealed class CollectionDoubleLivraison
        : System.Collections.ObjectModel.ObservableCollection<string>
    {
        protected override void OnCollectionChanged(
            System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            base.OnCollectionChanged(e);
            base.OnCollectionChanged(e);
        }
    }

    // Collection INCC hostile : l'accesseur add lève la
    // première fois seulement (entrée du manager
    // empoisonnée si le catch ne nettoie pas).
    private sealed class CollectionAddHostileUneFois : System.Collections.IList,
        System.Collections.Specialized.INotifyCollectionChanged
    {
        private readonly List<object?> _items = new();
        private System.Collections.Specialized.NotifyCollectionChangedEventHandler? _handlers;
        private bool _addLeve;

        public event System.Collections.Specialized.NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add
            {
                if (!_addLeve)
                {
                    _addLeve = true;
                    throw new InvalidOperationException("add hostile une fois (filet VIE-16)");
                }
                _handlers += value;
            }
            remove => _handlers -= value;
        }

        private void Lever(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
            => _handlers?.Invoke(this, e);

        public int Add(object? value)
        {
            _items.Add(value);
            Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
                System.Collections.Specialized.NotifyCollectionChangedAction.Add, value, _items.Count - 1));
            return _items.Count - 1;
        }

        public void Insert(int index, object? value)
        {
            _items.Insert(index, value);
            Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
                System.Collections.Specialized.NotifyCollectionChangedAction.Add, value, index));
        }

        public object? this[int index]
        {
            get => _items[index];
            set
            {
                object? ancien = _items[index];
                _items[index] = value;
                Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
                    System.Collections.Specialized.NotifyCollectionChangedAction.Replace, value, ancien, index));
            }
        }

        public int Count => _items.Count;
        public bool IsReadOnly => false;
        public bool IsFixedSize => false;
        public bool IsSynchronized => false;
        public object SyncRoot => this;
        public void Clear() { _items.Clear(); Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Reset)); }
        public bool Contains(object? value) => _items.Contains(value);
        public int IndexOf(object? value) => _items.IndexOf(value);
        public void Remove(object? value) { int i = _items.IndexOf(value); if (i >= 0) RemoveAt(i); }
        public void RemoveAt(int index) { object? ancien = _items[index]; _items.RemoveAt(index); Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Remove, ancien, index)); }
        public void CopyTo(Array array, int index) => ((System.Collections.ICollection)_items).CopyTo(array, index);
        public System.Collections.IEnumerator GetEnumerator() => _items.GetEnumerator();
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        // Audit SeuilLentMs 2026-12-06 : chronos de section
        // journalisés pour nommer le coût dominant au prochain run.
        var chronoAudit = System.Diagnostics.Stopwatch.StartNew();
        long dernierChronoAudit = 0;
        void ChronoAudit(string nom)
        {
            long t = chronoAudit.ElapsedMilliseconds;
            ctx.Journal($"⏱ {nom} : {t - dernierChronoAudit} ms");
            dernierChronoAudit = t;
        }
        // Collections partagées : gardées vivantes par le
        // scénario pendant tout le comptage — c'est le
        // détenteur allégué de la fuite.
        var partagee = new System.Collections.ObjectModel.ObservableCollection<string> { "Alpha", "Bêta" };
        var partageeTags = new System.Collections.ObjectModel.ObservableCollection<string> { "un" };

        var panneau = new StackPanel();
        var combo = new ComboBoxCustom { Width = 200, ItemsSource = partagee, SelectedIndex = 0 };
        var segmented = new SegmentedControlCustom { Width = 240, ItemsSource = partagee, SelectedIndex = 0 };
        var recherche = new SearchBoxCustom { Width = 200, ItemsSource = partagee };
        var autoComplete = new AutoCompleteBoxCustom { Width = 200, ItemsSource = partagee };
        var tagBox = new TagBoxCustom { Width = 240, Tags = partageeTags };
        var listeTemoin = new ListBoxCustom { Width = 200, Height = 80, ItemsSource = partagee };
        panneau.Children.Add(combo);
        panneau.Children.Add(segmented);
        panneau.Children.Add(recherche);
        panneau.Children.Add(autoComplete);
        panneau.Children.Add(tagBox);
        panneau.Children.Add(listeTemoin);
        // Témoin natif (triage run 507d5b1) : ListBox du cadre
        // sur la même collection partagée. Journalisé à part
        // (hors verdict) : s'il survit comme nos contrôles, la
        // rétention est celle du cadre (parité native) ; s'il
        // meurt pendant qu'un des nôtres plafonne, le survivant
        // nommé désigne notre abonnement fautif.
        var listeNative = new ListBox { Width = 200, Height = 80, ItemsSource = partagee };
        panneau.Children.Add(listeNative);

        var references = new List<WeakReference<FrameworkElement>>
        {
            new(combo), new(segmented), new(recherche),
            new(autoComplete), new(tagBox), new(listeTemoin), new(panneau)
        };

        ctx.Zone.Children.Add(panneau);
        await ctx.PomperAsync();
        panneau.UpdateLayout();

        // --- Resynchronisation après détachement ---
        // ComboBox : ajout hors arbre, retour, sélection du nouvel item.
        panneau.Children.Remove(combo);
        await ctx.PomperAsync();
        partagee.Add("Gamma");
        panneau.Children.Add(combo);
        await ctx.PomperAsync();
        combo.SelectedIndex = 2;
        await ctx.PomperAsync();
        ctx.VerifierEgal<object?>("Gamma", combo.SelectedItem,
            "ComboBox : cache resynchronisé au Loaded (item ajouté hors arbre sélectionnable)");

        // Segmented : même preuve sur les segments reconstruits.
        panneau.Children.Remove(segmented);
        await ctx.PomperAsync();
        partagee.Add("Delta");
        panneau.Children.Add(segmented);
        await ctx.PomperAsync();
        segmented.SelectedIndex = 3;
        await ctx.PomperAsync();
        ctx.VerifierEgal<object?>("Delta", segmented.SelectedItem,
            "Segmented : segments resynchronisés au Loaded (item ajouté hors arbre sélectionnable)");

        // TagBox : retrait hors arbre, retour, ré-ajout du même
        // tag accepté (miroir resynchronisé, sinon doublon refusé).
        panneau.Children.Remove(tagBox);
        await ctx.PomperAsync();
        partageeTags.Remove("un");
        panneau.Children.Add(tagBox);
        await ctx.PomperAsync();
        ctx.Verifier(tagBox.TryAddTag("un"),
            "TagBox : miroir resynchronisé au Loaded (tag retiré hors arbre ré-ajoutable)");

        // --- Resynchronisations re-vérification INCC faible ---

        // SearchBox : ajout hors arbre, retour, ouverture
        // programmatique — les suggestions affichées
        // reflètent le nouvel état (avant : l'activation
        // invalidait les caches sans lever SourceChangee,
        // l'ouverture programmatique montrait la liste
        // périmée).
        panneau.Children.Remove(recherche);
        await ctx.PomperAsync();
        partagee.Add("Epsilon");
        panneau.Children.Add(recherche);
        await ctx.PomperAsync();
        recherche.IsDropDownOpen = true;
        await ctx.PomperAsync();
        var suggestionsRecherche = recherche.Template?.FindName("PART_SuggestionListBox", recherche) as ListBox;
        ctx.Verifier(suggestionsRecherche != null && suggestionsRecherche.Items.Count == partagee.Count,
            $"SearchBox : {suggestionsRecherche?.Items.Count} suggestions à l'ouverture programmatique, attendu {partagee.Count} (resynchronisées au Loaded)");
        recherche.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // AutoComplete : même preuve.
        panneau.Children.Remove(autoComplete);
        await ctx.PomperAsync();
        partagee.Add("Zêta");
        panneau.Children.Add(autoComplete);
        await ctx.PomperAsync();
        autoComplete.IsDropDownOpen = true;
        await ctx.PomperAsync();
        var suggestionsAuto = autoComplete.Template?.FindName("PART_SuggestionListBox", autoComplete) as ListBox;
        ctx.Verifier(suggestionsAuto != null && suggestionsAuto.Items.Count == partagee.Count,
            $"AutoComplete : {suggestionsAuto?.Items.Count} suggestions à l'ouverture programmatique, attendu {partagee.Count} (resynchronisées au Loaded)");
        autoComplete.IsDropDownOpen = false;
        await ctx.PomperAsync();

        // Segmented : sélection posée détachée sur un item
        // ajouté hors arbre (item puis index) — la pose
        // survit au retour (avant : rejetée contre les
        // segments périmés, repli sur l'ancien segment).
        panneau.Children.Remove(segmented);
        await ctx.PomperAsync();
        partagee.Add("Êta");
        segmented.SelectedItem = "Êta";
        panneau.Children.Add(segmented);
        await ctx.PomperAsync();
        ctx.VerifierEgal<object?>("Êta", segmented.SelectedItem,
            "Segmented : SelectedItem posé détaché sur item ajouté hors arbre survit au retour");
        panneau.Children.Remove(segmented);
        await ctx.PomperAsync();
        partagee.Add("Thêta");
        segmented.SelectedIndex = partagee.Count - 1;
        panneau.Children.Add(segmented);
        await ctx.PomperAsync();
        ctx.Verifier(segmented.SelectedIndex == 7 && (string?)segmented.SelectedItem == "Thêta",
            $"Segmented : SelectedIndex posé détaché survit au retour (index {segmented.SelectedIndex}/item {segmented.SelectedItem}, attendu 7/Thêta)");

        // Dernière pose gagne (triage run 97c6278, VIE-16) :
        // index avalé par la coercition contre le compte
        // périmé, puis item posé — l'item gagne ; item puis
        // index posés — l'index gagne ; mutation seule
        // détachée — l'index suit l'item gardé.
        panneau.Children.Remove(segmented);
        await ctx.PomperAsync();
        partagee.Add("Kappa");
        segmented.SelectedIndex = 8; // avalée : bornée à 7 contre le compte périmé, aucun callback
        segmented.SelectedItem = "Bêta"; // dernière pose : l'item gagne
        panneau.Children.Add(segmented);
        await ctx.PomperAsync();
        ctx.Verifier(segmented.SelectedIndex == 1 && (string?)segmented.SelectedItem == "Bêta",
            $"Segmented : index avalé puis item posé détaché (index {segmented.SelectedIndex}/item {segmented.SelectedItem}, attendu 1/Bêta — dernière pose gagne)");
        panneau.Children.Remove(segmented);
        await ctx.PomperAsync();
        segmented.SelectedItem = "Gamma";
        segmented.SelectedIndex = 0; // dernière pose : l'index gagne
        panneau.Children.Add(segmented);
        await ctx.PomperAsync();
        ctx.Verifier(segmented.SelectedIndex == 0 && (string?)segmented.SelectedItem == "Alpha",
            $"Segmented : item puis index posés détachés (index {segmented.SelectedIndex}/item {segmented.SelectedItem}, attendu 0/Alpha — dernière pose gagne)");
        segmented.SelectedItem = "Thêta";
        await ctx.PomperAsync();
        panneau.Children.Remove(segmented);
        await ctx.PomperAsync();
        partagee.Insert(0, "Zéro");
        panneau.Children.Add(segmented);
        await ctx.PomperAsync();
        ctx.Verifier(segmented.SelectedIndex == 8 && (string?)segmented.SelectedItem == "Thêta",
            $"Segmented : insertion détachée en tête, l'index suit l'item (index {segmented.SelectedIndex}/item {segmented.SelectedItem}, attendu 8/Thêta)");
        partagee.Remove("Zéro");
        partagee.Remove("Kappa");
        await ctx.PomperAsync();
        ctx.Verifier(segmented.SelectedIndex == 7 && (string?)segmented.SelectedItem == "Thêta",
            $"Segmented : retour à 8 items, Thêta suit (index {segmented.SelectedIndex}/item {segmented.SelectedItem}, attendu 7/Thêta)");

        // ComboBox non éditable : Text posé détaché sur un
        // item ajouté hors arbre — la demande survit au
        // retour (avant : recherche dans le cache périmé,
        // Text écrasé par RefreshDisplayText).
        panneau.Children.Remove(combo);
        await ctx.PomperAsync();
        partagee.Add("Iota");
        combo.Text = "Iota";
        panneau.Children.Add(combo);
        await ctx.PomperAsync();
        ctx.Verifier(combo.SelectedIndex == 8 && (string?)combo.SelectedItem == "Iota",
            $"Combo : Text posé détaché survit au retour (index {combo.SelectedIndex}/item {combo.SelectedItem}, attendu 8/Iota)");

        // SelectedItem posé détaché sur item ajouté hors
        // arbre (triage run 97c6278, symétrie RequestItem) :
        // la résolution détachée aboutit avant le retour
        // (index 9), pas seulement au Loaded.
        panneau.Children.Remove(combo);
        await ctx.PomperAsync();
        partagee.Add("Lambda");
        combo.SelectedItem = "Lambda";
        ctx.Verifier(combo.SelectedIndex == 9,
            $"Combo : SelectedItem posé détaché résolu hors arbre (index {combo.SelectedIndex}, attendu 9 avant le retour)");
        panneau.Children.Add(combo);
        await ctx.PomperAsync();
        ctx.Verifier(combo.SelectedIndex == 9 && (string?)combo.SelectedItem == "Lambda",
            $"Combo : SelectedItem posé détaché survit au retour (index {combo.SelectedIndex}/item {combo.SelectedItem}, attendu 9/Lambda)");
        // Témoin ListBoxCustom (Selector natif) : même pose
        // d'index détachée.
        panneau.Children.Remove(listeTemoin);
        await ctx.PomperAsync();
        partagee.Add("Mu");
        listeTemoin.SelectedIndex = 10;
        panneau.Children.Add(listeTemoin);
        await ctx.PomperAsync();
        ctx.Verifier(listeTemoin.SelectedIndex == 10 && (string?)listeTemoin.SelectedItem == "Mu",
            $"ListBox témoin : SelectedIndex posé détaché survit au retour (index {listeTemoin.SelectedIndex}/item {listeTemoin.SelectedItem}, attendu 10/Mu)");
        listeTemoin.SelectedItem = "Gamma"; // restaure la sélection attendue par le filet suivant
        await ctx.PomperAsync();

        // TagBox : mutation hors arbre à compte net nul
        // (Replace) — le miroir resynchronisé refuse le
        // doublon présent et accepte le tag disparu (avant :
        // le filet de compte laissait passer les deux).
        panneau.Children.Remove(tagBox);
        await ctx.PomperAsync();
        partageeTags[0] = "deux";
        panneau.Children.Add(tagBox);
        await ctx.PomperAsync();
        ctx.Verifier(!tagBox.TryAddTag("deux"),
            "TagBox : tag présent par Replace hors arbre refusé en doublon (miroir resynchronisé)");
        ctx.Verifier(tagBox.TryAddTag("un"),
            "TagBox : tag disparu par Replace hors arbre ré-ajoutable (miroir resynchronisé)");

        // Collection hostile remove : l'accesseur remove
        // lève — le manager faible purge son entrée avant
        // StopListening, le délégué du manager reste sur la
        // source (double livraison dédupliquée côté
        // TagBox) et le contrôle retiré reste collectable
        // (un abonnement direct le retiendrait).
        var hostileRemove = new CollectionRemoveHostile { "h1", "h2" };
        var comboHostile = new ComboBoxCustom { Width = 200, ItemsSource = hostileRemove, SelectedIndex = 1 };
        panneau.Children.Add(comboHostile);
        await ctx.PomperAsync();
        panneau.Children.Remove(comboHostile);
        await ctx.PomperAsync();
        hostileRemove.Insert(0, "h0");
        panneau.Children.Add(comboHostile);
        await ctx.PomperAsync();
        ctx.Verifier(comboHostile.SelectedIndex == 2 && (string?)comboHostile.SelectedItem == "h2",
            $"Hostile remove : resync au retour (index {comboHostile.SelectedIndex}/item {comboHostile.SelectedItem}, attendu 2/h2)");
        var refHostile = new WeakReference<FrameworkElement>(comboHostile);
        panneau.Children.Remove(comboHostile);
        comboHostile = null!;
        await ctx.PomperAsync();
        await ctx.LibererSourisFocusAsync();
        // Push 137 (2026-12-09) : même plateau corrigé que
        // VIE-01 (3 rondes sans progrès, minimum 4 rondes ;
        // bissection locale 5, 5, 0) — au journal local
        // 13:29 ce survivant n'avait pas expiré avant
        // l'arrêt à 2 rondes, alors qu'il expirait à la
        // ronde 2 le matin même. Survivant nommé (type +
        // identité) aux rondes 3+ du piège et avant le
        // verdict : le compte seul ne nommait pas le
        // détenteur.
        int vivantesHostile = await ctx.ForcerNettoyageJusquaStableAsync(
            () => refHostile.TryGetTarget(out _) ? 1 : 0,
            decrireSurvivants: () => refHostile.TryGetTarget(out FrameworkElement? survivantHostile)
                ? $"{survivantHostile.GetType().Name} (phase hostile remove, source hostile toujours vivante)"
                : "aucun");
        // Piège journal-seul VIE-16 (2026-12-09) : après
        // le nettoyage cadre hostile, avant l'assertion
        // ci-dessous — rondes cadre extra nommant le
        // survivant (type de la cible de refHostile +
        // phase) à chaque ronde. Lecture seulement :
        // « vivantesHostile » (compte verdict pré-piège)
        // n'est pas touchée, l'assertion et le flux
        // restent inchangés. Temps du piège mesuré au
        // Stopwatch brut et exclu de la durée jugée
        // (aucun Chronometrer dans le bloc exclu).
        if (vivantesHostile > 0)
        {
            var chronoPiegeVie16 = System.Diagnostics.Stopwatch.StartNew();
            int comptePiegeVie16 = await PiegeVieJournalSeul.RondesExtraAsync(
                ctx, "PIEGE-VIE16", vivantesHostile,
                () => refHostile.TryGetTarget(out _) ? 1 : 0,
                () => ctx.Journal($"PIEGE-VIE16 survivant (phase hostile remove, après nettoyage cadre hostile, avant assertion) : {(refHostile.TryGetTarget(out FrameworkElement? cibleHostile) ? cibleHostile.GetType().Name : "aucun")}"));
            ctx.Journal($"PIEGE-VIE16 fin rondes extra : compte piège {comptePiegeVie16} ; compte verdict pré-piège conservé = {vivantesHostile} (assertion suivante inchangée)");
            chronoPiegeVie16.Stop();
            ctx.ExclureTempsJournalSeul(chronoPiegeVie16.ElapsedMilliseconds, "VIE-PIEGE VIE-16 hostile remove rondes extra avant assertion");
        }
        ctx.Verifier(vivantesHostile == 0,
            "Hostile remove : ComboBox retiré collectable malgré l'accesseur remove qui lève (manager faible, aucun délégué fort source -> contrôle)");
        ChronoAudit("Resynchronisations + collections hostiles (avant nettoyage)");
        ctx.Journal($"VIE-16 : hostile remove collectable (source hostile toujours vivante, {hostileRemove.Count} items).");

        // Double livraison (TagBox) : la collection livre
        // deux fois la même instance d'arguments par
        // mutation — exactement ce que produisent les
        // délégués du manager accumulés quand un accesseur
        // remove hostile laisse le délégué sur la source à
        // chaque désabonnement. Un Add ne lève
        // TagsChanged qu'une fois (déduplication par
        // instance d'arguments ; Tags est typé
        // ObservableCollection<string>, l'hostilité passe
        // donc par une sous-classe qui double la livraison).
        var hostileTags = new CollectionDoubleLivraison { "t1" };
        var tagHostile = new TagBoxCustom { Width = 240, Tags = hostileTags };
        panneau.Children.Add(tagHostile);
        await ctx.PomperAsync();
        for (int cycle = 0; cycle < 2; cycle++)
        {
            panneau.Children.Remove(tagHostile);
            await ctx.PomperAsync();
            panneau.Children.Add(tagHostile);
            await ctx.PomperAsync();
        }
        int tagsChanges = 0;
        tagHostile.TagsChanged += (_, _) => tagsChanges++;
        hostileTags.Add("t9");
        await ctx.PomperAsync();
        ctx.Verifier(tagsChanges == 1,
            $"Double livraison TagBox : {tagsChanges} TagsChanged pour un Add livré deux fois, attendu 1 (déduplication par instance d'arguments)");
        panneau.Children.Remove(tagHostile);
        await ctx.PomperAsync();

        // Collection hostile add (lève une fois) : l'entrée
        // du manager nettoyée dans le catch laisse la
        // source vivante — au retour, l'abonnement réussit
        // et les mutations en direct suivent (avant :
        // entrée vide empoisonnée, source muette pour
        // toujours malgré la resync par scrutation).
        var hostileAdd = new CollectionAddHostileUneFois { "p1", "p2" };
        var comboPoison = new ComboBoxCustom { Width = 200, ItemsSource = hostileAdd, SelectedIndex = 1 };
        panneau.Children.Add(comboPoison);
        await ctx.PomperAsync();
        panneau.Children.Remove(comboPoison);
        await ctx.PomperAsync();
        hostileAdd.Add("p9");
        panneau.Children.Add(comboPoison);
        await ctx.PomperAsync();
        comboPoison.SelectedIndex = 2;
        await ctx.PomperAsync();
        ctx.VerifierEgal<object?>("p9", comboPoison.SelectedItem,
            "Hostile add : resync au retour (item ajouté hors arbre sélectionnable)");
        hostileAdd.Insert(0, "p0");
        await ctx.PomperAsync();
        ctx.Verifier(comboPoison.SelectedIndex == 3 && (string?)comboPoison.SelectedItem == "p9",
            $"Hostile add : mutation en direct suivie après retour (index {comboPoison.SelectedIndex}/item {comboPoison.SelectedItem}, attendu 3/p9 — source vivante, entrée non empoisonnée)");
        panneau.Children.Remove(comboPoison);
        await ctx.PomperAsync();

        // R-12 (re-vérification adverse 2026-12-07) :
        // remove hostile sur l'ancienne source, puis
        // remplacement par une source saine — la nouvelle
        // source doit être abonnée (avant : drapeau
        // _collectionAbonnee coincé à vrai, mutations de
        // la nouvelle source invisibles).
        var hostileRemoveR12 = new CollectionRemoveHostile { "h1", "h2" };
        var comboR12 = new ComboBoxCustom { Width = 200, ItemsSource = hostileRemoveR12, SelectedIndex = 1 };
        panneau.Children.Add(comboR12);
        await ctx.PomperAsync();
        var sourceSaine = new System.Collections.ObjectModel.ObservableCollection<string> { "s1", "s2" };
        comboR12.ItemsSource = sourceSaine;
        await ctx.PomperAsync();
        comboR12.SelectedIndex = 1;
        await ctx.PomperAsync();
        sourceSaine.Insert(0, "s0");
        await ctx.PomperAsync();
        ctx.Verifier(comboR12.SelectedIndex == 2 && (string?)comboR12.SelectedItem == "s2",
            $"R-12 : mutation de la nouvelle source suivie (index {comboR12.SelectedIndex}/item {comboR12.SelectedItem}, attendu 2/s2 — abonnement repris après remove hostile)");
        hostileRemoveR12.Add("h9");
        await ctx.PomperAsync();
        ctx.Verifier(comboR12.SelectedIndex == 2 && (string?)comboR12.SelectedItem == "s2",
            "R-12 : mutation de l'ancienne source hostile a touché la sélection (délégué coincé non ignoré)");
        panneau.Children.Remove(comboR12);
        await ctx.PomperAsync();

        ctx.Journal("VIE-16 (re-vérification) : suggestions resynchronisées, poses détachées survivent, miroir net-nul, hostiles remove/add tenus.");

        // --- Fuite : retrait définitif, collections toujours vivantes ---
        var refNative = new WeakReference<FrameworkElement>(listeNative);
        ctx.Zone.Children.Remove(panneau);
        panneau.Children.Clear();
        combo = null!;
        segmented = null!;
        recherche = null!;
        autoComplete = null!;
        tagBox = null!;
        listeTemoin = null!;
        listeNative = null!;
        panneau = null!;
        await ctx.PomperAsync();
        // Libération souris/focus (triage run 0f2d321) :
        // MouseDevice._mouseOver (référence forte, sources
        // WPF) peut retenir le contrôle sous le curseur —
        // sans libération, un survivant souris se confond
        // avec une fuite d'abonnement. Le comptage ci-dessous
        // porte sur l'état libéré ; les diagnostics de
        // racine nomment le détenteur si un plateau persiste.
        await ctx.LibererSourisFocusAsync();
        // Survivants nommés (triage run 507d5b1 : le journal
        // disait « 2 / 7 » sans nommer les 2 — impossible de
        // trancher l'abonnement fautif). L'ordre des
        // références est celui de la liste ci-dessus.
        string[] nomsRefs = { "ComboBoxCustom", "SegmentedControlCustom", "SearchBoxCustom", "AutoCompleteBoxCustom", "TagBoxCustom", "ListBoxCustom (témoin)", "panneau" };
        void JournaliserSurvivants(string etape)
        {
            var survivants = new List<string>();
            for (int i = 0; i < references.Count; i++)
                if (references[i].TryGetTarget(out _)) survivants.Add(nomsRefs[i]);
            ctx.Journal($"VIE-16 [{etape}] : survivant(s) = {(survivants.Count > 0 ? string.Join(", ", survivants) : "aucun")} ; ListBox natif témoin : {(refNative.TryGetTarget(out _) ? "vivant" : "mort")}");
        }
        ctx.MemoireApresCollecte();
        int vivantes = FabriqueStress.CompterVivantes(references);
        ctx.Journal($"VIE-16 : {vivantes} / {references.Count} vivante(s) avant nettoyage, collections partagées toujours vivantes ({partagee.Count} items, {partageeTags.Count} tags)");
        JournaliserSurvivants("avant nettoyage");
        // Nettoyage jusqu'à stabilité : rétention bornée du
        // cadre (expire à 0) vs abonnement INCC fautif
        // (plafonne, et le survivant nommé le désigne).
        // Push 136 (2026-12-09) : plateau sur 3 rondes sans
        // progrès, minimum 4 rondes (bissection locale
        // VIE-01 5, 5, 0) ; survivants nommés aux rondes 3+
        // du piège combiné.
        if (vivantes > 0)
        {
            vivantes = await ctx.ForcerNettoyageJusquaStableAsync(
                () => FabriqueStress.CompterVivantes(references),
                decrireSurvivants: () =>
                {
                    var survivants = new List<string>();
                    for (int i = 0; i < references.Count; i++)
                        if (references[i].TryGetTarget(out _)) survivants.Add(nomsRefs[i]);
                    return survivants.Count > 0 ? string.Join(", ", survivants) : "aucun";
                });
            JournaliserSurvivants("après stabilisation");
        }
        // Parité native : si le témoin natif survit encore et
        // qu'aucun de nos contrôles à abonnement direct
        // (Combo/Segmented/Search/AutoComplete/TagBox) ne
        // survit, le plateau est la rétention du cadre sur le
        // chemin ItemsControl (ListBox témoin + panneau),
        // documentée comme parité — pas une fuite INCC.
        bool natifVivant = refNative.TryGetTarget(out _);
        bool abonnementDirectSurvivant = false;
        for (int i = 0; i < 5; i++)
            if (references[i].TryGetTarget(out _)) abonnementDirectSurvivant = true;
        // Le témoin ListBoxCustom doit être le survivant du
        // chemin ItemsControl : un panneau survivant seul
        // (témoin mort) ne serait pas expliqué par la parité.
        bool temoinVivant = references[5].TryGetTarget(out _);
        bool pariteNative = vivantes > 0 && natifVivant && temoinVivant && !abonnementDirectSurvivant;
        if (pariteNative)
            ChronoAudit("Nettoyage cadre jusqu'à stabilité (comptage principal)");
            ctx.Journal("VIE-16 : parité native (témoin natif vivant, aucun abonnement direct survivant) — rétention du cadre documentée, pas une fuite INCC");
        // Bissection sur plateau (triage run 0f2d321 : Combo
        // + ListCustom plafonnaient, natif mort — la chaîne
        // fautive est chez nous mais son maillon exact doit
        // être nommé par construction). Chaque variante
        // réplique la condition racine (collection partagée
        // VIVANTE pendant le comptage) et retire un maillon
        // candidat : source détachée avant retrait (maillon
        // vue/attache), ItemTemplate consommateur (maillon
        // sélecteur gardé), ItemContainerStyle neutre
        // (maillon bindings ancêtre du style de lignes).
        // Journal seulement : le verdict reste le comptage
        // principal ci-dessus.
        if (vivantes > 0 && !pariteNative)
        {
            // Push 136 (2026-12-09, décision Samuel) :
            // temps de bissection chronométré et exclu de
            // la durée jugée en fin de bloc (diagnostic
            // journal-seul, même mécanisme que VIE-01) ;
            // le comptage principal ci-dessus reste jugé.
            var chronoBissectionVie16 = System.Diagnostics.Stopwatch.StartNew();
            string? themeInitialBissection = FabriqueStress.ThemeInitial();
            var variantes = new (string Nom, Func<FrameworkElement> Fabrique)[]
            {
                ("Combo seul (INCC partagée)", () => new ComboBoxCustom { Width = 200, ItemsSource = partagee, SelectedIndex = 0 }),
                ("List seul (INCC partagée)", () => new ListBoxCustom { Width = 200, Height = 80, ItemsSource = partagee }),
                ("List source détachée avant retrait", () => new ListBoxCustom { Width = 200, Height = 80, ItemsSource = partagee }),
                ("List ItemTemplate consommateur", () => new ListBoxCustom
                {
                    Width = 200, Height = 80, ItemsSource = partagee,
                    ItemTemplate = new DataTemplate { VisualTree = new FrameworkElementFactory(typeof(TextBlock)) }
                }),
                ("List ItemContainerStyle neutre", () => new ListBoxCustom
                {
                    Width = 200, Height = 80, ItemsSource = partagee,
                    ItemContainerStyle = new Style(typeof(ListBoxItem))
                }),
                ("ListBox natif (INCC partagée)", () => new ListBox { Width = 200, Height = 80, ItemsSource = partagee }),
                // Piège combiné push 136 (2026-12-09) :
                // ItemsControl + bascule de thème —
                // variante absente de cette bissection
                // (analyse journal local 13:29) : croise la
                // rétention du chemin ItemsControl avec
                // les abonnements ThemeChanged pendant
                // l'affichage (bascule appliquée ci-dessous
                // avant le retrait).
                ("List + bascule de thème (INCC partagée)", () => new ListBoxCustom { Width = 200, Height = 80, ItemsSource = partagee }),
            };
            foreach (var (nomVariante, fabrique) in variantes)
            {
                var refsVariante = new List<WeakReference<FrameworkElement>>();
                var controleVariante = fabrique();
                refsVariante.Add(new WeakReference<FrameworkElement>(controleVariante));
                ctx.Zone.Children.Add(controleVariante);
                await ctx.PomperAsync();
                controleVariante.UpdateLayout();
                // Piège push 136 : bascule de thème pendant
                // l'affichage pour la variante thème
                // (abonnements ThemeChanged actifs au
                // retrait, comme dans les pages VIE-01).
                if (nomVariante.Contains("thème"))
                {
                    ThemeManager.ApplyTheme("Dark");
                    await ctx.PomperAsync();
                    controleVariante.UpdateLayout();
                }
                if (nomVariante.Contains("détachée") && controleVariante is ListBoxCustom listeDetachee)
                    listeDetachee.ItemsSource = null;
                ctx.Zone.Children.Remove(controleVariante);
                controleVariante = null!;
                await ctx.PomperAsync();
                await ctx.LibererSourisFocusAsync();
                ctx.MemoireApresCollecte();
                int vivantesVariante = FabriqueStress.CompterVivantes(refsVariante);
                // Push 136 (2026-12-09) : plateau corrigé
                // (3 rondes sans progrès, minimum 4 ;
                // bissection locale VIE-01 5, 5, 0),
                // maxRondes 5 pour les rondes 3 à 5 du
                // piège, survivant nommé par type.
                if (vivantesVariante > 0)
                    vivantesVariante = await ctx.ForcerNettoyageJusquaStableAsync(
                        () => FabriqueStress.CompterVivantes(refsVariante), maxRondes: 5,
                        decrireSurvivants: () => refsVariante[0].TryGetTarget(out FrameworkElement? survivantVariante)
                            ? $"{survivantVariante.GetType().Name} (variante {nomVariante})"
                            : "aucun");
                ctx.Journal($"Bissection VIE-16 [{nomVariante}] : {vivantesVariante} / 1 vivante(s) après stabilisation (collection partagée toujours vivante : {partagee.Count} items)");
            }
            ctx.Journal("Bissection VIE-16 : la variante qui survit désigne le maillon (source détachée morte = maillon vue/attache ; ItemTemplate mort = maillon sélecteur gardé ; style neutre mort = maillon bindings du style de lignes ; toutes vivantes = maillon hors ces trois familles).");
            // Push 136 : thème restauré (la variante thème
            // a basculé pendant l'affichage) et temps de
            // bissection exclu de la durée jugée.
            FabriqueStress.RestaurerTheme(themeInitialBissection);
            chronoBissectionVie16.Stop();
            ctx.ExclureTempsJournalSeul(chronoBissectionVie16.ElapsedMilliseconds, "bissection VIE-16 (diagnostic journal-seul, push 136)");
            ChronoAudit("Bissection VIE-16 (temps exclu de la jugée)");
        }
        // Blocs re-vérification 2026-12-06 (VAL-08/L4B +
        // INCC faible) : déduplication Reset réutilisé,
        // poses détachées, source non-INCC mutée hors
        // arbre, instance fraîche sur doublon, Equals
        // hostile à l'ouverture, Replace à indices
        // décalés.
        {
            var sourceA = new ObservableCollection<string> { "x", "y" };
            var comboP1 = new ComboBoxCustom { Width = 220, ItemsSource = sourceA };
            ctx.Zone.Children.Add(comboP1);
            await ctx.PomperAsync();
            sourceA.Clear();
            var sourceB = new ObservableCollection<string> { "x", "y" };
            comboP1.ItemsSource = sourceB;
            await ctx.PomperAsync();
            sourceB.Clear();
            await ctx.PomperAsync();
            comboP1.IsDropDownOpen = true;
            await ctx.PomperAsync();
            // Partie de template, pas marche visuelle (run
            // 87032df : TrouverTous ne descend pas dans le
            // PopupRoot — listeP1 null, compte vide au
            // journal, fausse anomalie « déduplication »).
            var listeP1 = comboP1.Template?.FindName("PART_ListBox", comboP1) as Controls.ListBox;
            ctx.Journal($"P1 après second Clear + ouverture : liste interne {(listeP1 == null ? "introuvable" : listeP1.Items.Count + " item(s)")}, sourceB {sourceB.Count} item(s)");
            ctx.Verifier(listeP1 != null && listeP1.Items.Count == 0,
                $"P1 Reset réutilisé : liste interne {listeP1?.Items.Count} item(s), attendu 0 (second Clear avalé par la déduplication ?)");
            comboP1.IsDropDownOpen = false;
            ctx.Zone.Children.Remove(comboP1);
            await ctx.PomperAsync();
        }
        {
            var sourceP2 = new ObservableCollection<string> { "a", "b" };
            var comboP2 = new ComboBoxCustom { Width = 220, ItemsSource = sourceP2 };
            ctx.Zone.Children.Add(comboP2);
            await ctx.PomperAsync();
            ctx.Zone.Children.Remove(comboP2);
            await ctx.PomperAsync();
            sourceP2.Add("nouveau");
            comboP2.SelectedIndex = 2;
            ctx.Zone.Children.Add(comboP2);
            await ctx.PomperAsync();
            ctx.Verifier(Equals(comboP2.SelectedItem, "nouveau") && comboP2.SelectedIndex == 2,
                $"P2 pose détachée : SelectedItem [{comboP2.SelectedItem}] index {comboP2.SelectedIndex}, attendu nouveau/2");
            ctx.Zone.Children.Remove(comboP2);
            await ctx.PomperAsync();
        }
        {
            var sourceP3 = new List<string> { "a" };
            var comboP3 = new ComboBoxCustom { Width = 220, ItemsSource = sourceP3 };
            ctx.Zone.Children.Add(comboP3);
            await ctx.PomperAsync();
            ctx.Zone.Children.Remove(comboP3);
            await ctx.PomperAsync();
            sourceP3.Add("b");
            ctx.Zone.Children.Add(comboP3);
            await ctx.PomperAsync();
            comboP3.IsDropDownOpen = true;
            await ctx.PomperAsync();
            // Partie de template comme P1 (VIE-16 P3,
            // 2026-12-06) : TrouverTous ne descend pas dans le
            // PopupRoot — listeP3 null donnait un compte vide
            // au journal, fausse anomalie ; la resync Loaded
            // (SequenceCacheCoherente) re-matérialise bien la
            // List non-INCC mutée hors arbre.
            var listeP3 = comboP3.Template?.FindName("PART_ListBox", comboP3) as Controls.ListBox;
            ctx.Verifier(listeP3 != null && listeP3.Items.Count == 2,
                $"P3 List mutée hors arbre : liste interne {listeP3?.Items.Count} item(s), attendu 2");
            comboP3.IsDropDownOpen = false;
            ctx.Zone.Children.Remove(comboP3);
            await ctx.PomperAsync();
        }
        // P3 famille (2026-12-06) : List non-INCC mutée hors
        // arbre — resync au retour prouvée pour Segmented,
        // SearchBox et AutoComplete (même patron que P3).
        {
            var sourceSeg = new List<string> { "a" };
            var segP3 = new SegmentedControlCustom { Width = 220, ItemsSource = sourceSeg };
            ctx.Zone.Children.Add(segP3);
            await ctx.PomperAsync();
            ctx.Zone.Children.Remove(segP3);
            await ctx.PomperAsync();
            sourceSeg.Add("b");
            ctx.Zone.Children.Add(segP3);
            await ctx.PomperAsync();
            segP3.SelectedIndex = 1;
            await ctx.PomperAsync();
            ctx.Verifier(Equals(segP3.SelectedItem, "b"),
                $"P3 Segmented List mutée hors arbre : SelectedItem [{segP3.SelectedItem}], attendu b");
            ctx.Zone.Children.Remove(segP3);
            await ctx.PomperAsync();
        }
        {
            var sourceRech = new List<string> { "a" };
            var rechP3 = new SearchBoxCustom { Width = 220, ItemsSource = sourceRech };
            ctx.Zone.Children.Add(rechP3);
            await ctx.PomperAsync();
            ctx.Zone.Children.Remove(rechP3);
            await ctx.PomperAsync();
            sourceRech.Add("b");
            ctx.Zone.Children.Add(rechP3);
            await ctx.PomperAsync();
            rechP3.IsDropDownOpen = true;
            await ctx.PomperAsync();
            var suggRech = rechP3.Template?.FindName("PART_SuggestionListBox", rechP3) as ListBox;
            ctx.Verifier(suggRech != null && suggRech.Items.Count == 2,
                $"P3 SearchBox List mutée hors arbre : {suggRech?.Items.Count} suggestions, attendu 2");
            rechP3.IsDropDownOpen = false;
            ctx.Zone.Children.Remove(rechP3);
            await ctx.PomperAsync();
        }
        {
            var sourceAuto = new List<string> { "a" };
            var autoP3 = new AutoCompleteBoxCustom { Width = 220, ItemsSource = sourceAuto };
            ctx.Zone.Children.Add(autoP3);
            await ctx.PomperAsync();
            ctx.Zone.Children.Remove(autoP3);
            await ctx.PomperAsync();
            sourceAuto.Add("b");
            ctx.Zone.Children.Add(autoP3);
            await ctx.PomperAsync();
            autoP3.IsDropDownOpen = true;
            await ctx.PomperAsync();
            var suggAuto = autoP3.Template?.FindName("PART_SuggestionListBox", autoP3) as ListBox;
            ctx.Verifier(suggAuto != null && suggAuto.Items.Count == 2,
                $"P3 AutoComplete List mutée hors arbre : {suggAuto?.Items.Count} suggestions, attendu 2");
            autoP3.IsDropDownOpen = false;
            ctx.Zone.Children.Remove(autoP3);
            await ctx.PomperAsync();
        }
        // P3 jamais chargé (famille TPL-10, 2026-12-06) :
        // l'abonnement dès la pose suit les mutations d'un
        // contrôle qui n'a jamais vu l'arbre.
        {
            var sourceJamais = new System.Collections.ObjectModel.ObservableCollection<string> { "a" };
            var comboJamais = new ComboBoxCustom { Width = 220, ItemsSource = sourceJamais };
            sourceJamais.Add("b");
            comboJamais.SelectedIndex = 1;
            ctx.Verifier(Equals(comboJamais.SelectedItem, "b"),
                $"P3 ComboBox jamais chargé : SelectedItem [{comboJamais.SelectedItem}], attendu b (mutation détachée suivie)");
            var segJamais = new SegmentedControlCustom { Width = 220, ItemsSource = sourceJamais };
            sourceJamais.Add("c");
            segJamais.SelectedIndex = 2;
            ctx.Verifier(Equals(segJamais.SelectedItem, "c"),
                $"P3 Segmented jamais chargé : SelectedItem [{segJamais.SelectedItem}], attendu c (mutation détachée suivie)");
        }
        {
            var itemA = new ItemEgalVie16 { Id = 1, Nom = "A" };
            var itemB = new ItemEgalVie16 { Id = 1, Nom = "B" };
            var sourceP10 = new ObservableCollection<ItemEgalVie16> { itemA, itemB };
            var comboP10 = new ComboBoxCustom
            {
                Width = 220,
                DisplayMemberPath = "Nom",
                ItemsSource = sourceP10,
                SelectedIndex = 1,
            };
            ctx.Zone.Children.Add(comboP10);
            await ctx.PomperAsync();
            sourceP10.RemoveAt(1);
            await ctx.PomperAsync();
            ctx.Verifier(ReferenceEquals(comboP10.SelectedItem, itemA) && comboP10.Text == "A",
                $"P10 instance fraîche : SelectedItem [{comboP10.SelectedItem}] Text [{comboP10.Text}], attendu instance A / « A »");
            ctx.Zone.Children.Remove(comboP10);
            await ctx.PomperAsync();
        }
        {
            var sourceP6 = new ObservableCollection<object> { "normal", new ItemEqualsHostileVie16() };
            var comboP6 = new ComboBoxCustom { Width = 220, ItemsSource = sourceP6, SelectedIndex = 1 };
            ctx.Zone.Children.Add(comboP6);
            await ctx.PomperAsync();
            comboP6.IsDropDownOpen = true;
            await ctx.PomperAsync();
            await ctx.AttendreAsync(60);
            await ctx.PomperAsync();
            ctx.Verifier(comboP6.IsDropDownOpen,
                "P6 Equals hostile : ouverture fermée ou crash du défilement différé");
            comboP6.IsDropDownOpen = false;
            ctx.Zone.Children.Remove(comboP6);
            await ctx.PomperAsync();
        }
        {
            var sourceP9 = new CollectionReplaceDecaleVie16();
            sourceP9.Ajouter("ancien");
            var comboP9 = new ComboBoxCustom { Width = 220, ItemsSource = sourceP9, SelectedIndex = 0 };
            ctx.Zone.Children.Add(comboP9);
            await ctx.PomperAsync();
            sourceP9.RemplacerDecale("nouveau");
            await ctx.PomperAsync();
            comboP9.SelectedIndex = 0;
            await ctx.PomperAsync();
            ctx.Verifier(Equals(comboP9.SelectedItem, "nouveau"),
                $"P9 Replace décalé : SelectedItem [{comboP9.SelectedItem}], attendu nouveau (rematérialisation)");
            ctx.Zone.Children.Remove(comboP9);
            await ctx.PomperAsync();
        }
        ctx.Journal("Blocs re-vérification VIE-16 (P1/P2/P3/P6/P9/P10) terminés.");

        ctx.Verifier(vivantes == 0 || pariteNative,
            $"{vivantes} contrôle(s) retenu(s) par une collection partagée après retrait + GC (abonnement INCC direct sans désabonnement Unloaded)");
        ChronoAudit("Fin du scénario (reste après le dernier chrono de section)");
    }
}

// ---------------------------------------------------------------------
// VIE-17 — Minuteur ColorPicker arrêté au Unloaded (re-vérification
// cycle de vie/hostiles 2026-12-06)
// ---------------------------------------------------------------------
public sealed class Vie17MinuteurColorPicker : ScenarioBase
{
    public override string Id => "VIE-17";
    public override string Groupe => "Cycle de vie";
    public override string Titre => "ColorPicker : minuteur « Copié ! » arrêté au retrait de l'arbre";
    public override string Controle => "ColorPickerCustom";
    public override string Description =>
        "Re-vérification 2026-12-06 : le DispatcherTimer du retour « Copié ! » (1,2 s) n'était arrêté " +
        "qu'à son Tick, à la réapplication du template et au changement de langue. Retiré de l'arbre " +
        "pendant ce délai, le contrôle restait retenu par le Dispatcher et le Tick reposait le texte " +
        "du bouton détaché. Le minuteur est maintenant arrêté au Unloaded : après retrait + 1,5 s, le " +
        "bouton affiche toujours « Copié ! » (aucun Tick hors arbre) ; au retour dans l'arbre, le " +
        "Loaded restaure « Copier » (RefreshLangueUi). Témoin : sans retrait, le Tick restaure " +
        "« Copier » après 1,2 s (fonctionnalité préservée).";

    // Plafond absolu (audit plafonds 2026-12-07) : coût
    // dominant délibéré — 2 attentes de 1 600 ms (Tick
    // « Copié ! » de 1,2 s : témoin puis retrait) =
    // 3 200 ms imposés par le scénario ; durées mesurées
    // 3 345-3 718 ms (journaux 18-28). Le pic de 4 718 ms
    // du run 23 reste Lent : le plafond attrape le pic.
    public override long SeuilLentMs => 4200;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var picker = new ColorPickerCustom { Width = 260, SelectedColor = Colors.Teal };
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();

        Controls.Button? copie = picker.Template?.FindName("PART_CopyHexButton", picker) as Controls.Button;
        ctx.Verifier(copie != null, "ColorPicker : PART_CopyHexButton introuvable");
        string texteCopier = copie!.Content as string ?? string.Empty;

        // Témoin : copie -> « Copié ! », Tick (1,2 s) -> « Copier ».
        picker.IsDropDownOpen = true;
        await ctx.PomperAsync();
        copie.RaiseEvent(new RoutedEventArgs(Controls.Primitives.ButtonBase.ClickEvent));
        await ctx.PomperAsync();
        string apresCopie = copie.Content as string ?? string.Empty;
        ctx.Verifier(apresCopie != texteCopier && apresCopie.Length > 0,
            $"Témoin : après copie, bouton « {apresCopie} » (attendu le retour « Copié ! »)");
        await ctx.AttendreAsync(1600);
        await ctx.PomperAsync();
        ctx.VerifierEgal(texteCopier, copie.Content as string ?? string.Empty,
            "Témoin : le Tick restaure « Copier » après 1,2 s dans l'arbre");

        // Retrait pendant le délai : aucun Tick hors arbre.
        copie.RaiseEvent(new RoutedEventArgs(Controls.Primitives.ButtonBase.ClickEvent));
        await ctx.PomperAsync();
        string avantRetrait = copie.Content as string ?? string.Empty;
        ctx.Verifier(avantRetrait != texteCopier, "Retrait : retour « Copié ! » actif avant le retrait");
        ctx.Zone.Children.Remove(picker);
        await ctx.PomperAsync();
        await ctx.AttendreAsync(1600);
        await ctx.PomperAsync();
        ctx.VerifierEgal(avantRetrait, copie.Content as string ?? string.Empty,
            "Retrait : minuteur arrêté au Unloaded (aucun Tick hors arbre, texte inchangé)");

        // Retour dans l'arbre : le Loaded restaure « Copier ».
        ctx.Zone.Children.Add(picker);
        await ctx.PomperAsync();
        ctx.VerifierEgal(texteCopier, copie.Content as string ?? string.Empty,
            "Retour : Loaded restaure « Copier » (fonctionnalité préservée)");
        ctx.Journal("Minuteur ColorPicker : arrêté au Unloaded, témoin Tick intact dans l'arbre.");
    }
}
