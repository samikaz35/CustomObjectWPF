using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using CustomObjectWPF.Model;

namespace StressTest.Services;

/// <summary>
/// Étalonnage machine (demande de Samuel, 2026-12-06 ;
/// modèle plafonds absolus, audit corrigé 2026-12-07) :
/// mesure la vitesse du PC au démarrage de l'application
/// et en déduit un facteur de session. Depuis le modèle
/// plafonds absolus, le facteur n'échelonne plus aucun
/// verdict : le verdict Lent compare la durée au plafond
/// absolu audité du scénario (SeuilLentMs), le Timeout de
/// gel est absolu, et seule la fenêtre sans progression
/// garde un échelonnage borné [1,0 ; 1,5] (lent ≠ gel).
/// Le facteur reste mesuré et journalisé comme diagnostic
/// (durée normalisée au journal, alerte de régression du
/// comparatif) — y compris pour les relances
/// individuelles, sans re-mesurer.
///
/// Charges fixes et représentatives du travail des
/// scénarios : passes de layout WPF sur un arbre de
/// contrôles de la librairie, allocations/chaînes,
/// collections. Chaque charge est une unité de travail
/// fixe, répétée jusqu'à au moins 200 ms écoulés par
/// run ; le coût retenu est la médiane de 3 runs en
/// ms/unité (recalibration T3, 2026-12-06 soir : les
/// mesures brutes d'origine — 3/7/15-18 ms en une passe —
/// étaient trop petites pour être stables : résolution
/// du chronomètre, JIT, caches ; répéter jusqu'à 200 ms
/// et normaliser par unité rend la mesure robuste).
///
/// Références : constantes ci-dessous en ms/unité,
/// ancrées sur les bruts du 2026-12-06 (journaux
/// 221422 : layout 3, allocations 7, collections 15 ;
/// 224905 : 3/7/18 ; ancrage retenu 3/7/18, total 28) :
/// la machine de Samuel en forme donne facteur 1,0 par
/// construction. Les anciennes références 900/250/350
/// étaient des estimations jamais mesurées : le rapport
/// réel 28/1500 ≈ 0,019 s'écrasait au plancher 0,5 et
/// divisait tous les seuils Lent par 2 (journal 221422 :
/// 46 des 64 Lents étaient des artefacts du facteur 0,5,
/// rejoués à 1,0). Le journal affiche les ms/unité et
/// les unités par run : un futur recalibrage recopie ces
/// valeurs dans les constantes.
///
/// Facteur = (somme des ms/unité mesurés) / référence
/// totale, borné [0,5 ; 4,0] (bornes conservées : le
/// diagnostic normalisé et la fenêtre gel bornée en
/// dépendent ; hors bornes, la mesure serait du bruit).
/// Échec ou mesure dégénérée : facteur 1,0, journalisé.
/// L'étalonnage au démarrage ne capte pas un
/// ralentissement ultérieur de la machine : les Lents
/// d'un run reflètent alors la machine du moment, la
/// durée normalisée au journal dit laquelle des deux
/// (machine ou librairie) a bougé, et le facteur 1,0
/// reste l'ancrage de référence.
/// </summary>
public static class EtalonnageMachine
{
    // Références par unité de charge (ms/unité, machine de
    // Samuel en forme) : bruts du 2026-12-06 (journaux
    // 221422 et 224905 ; collections 15 puis 18, ancrage
    // sur 18). Unité layout = 30 passes Measure/Arrange
    // (3 ms / 30 passes = 0,1 ms/passe) ; unité allocations
    // = boucle de 300 000 concaténations ; unité
    // collections = dictionnaire 100 000 + tri de 50 000.
    internal const double ReferenceLayoutParUniteMs = 3.0;
    internal const double ReferenceAllocationsParUniteMs = 7.0;
    internal const double ReferenceCollectionsParUniteMs = 18.0;
    internal const double ReferenceTotaleParUniteMs =
        ReferenceLayoutParUniteMs + ReferenceAllocationsParUniteMs + ReferenceCollectionsParUniteMs;
    internal const double FacteurMin = 0.5;
    internal const double FacteurMax = 4.0;

    /// <summary>Durée minimale d'un run de charge (ms) : en dessous, la mesure est du bruit.</summary>
    internal const double CibleRunMs = 200.0;

    /// <summary>Facteur de session (1,0 avant étalonnage).</summary>
    public static double Facteur { get; private set; } = 1.0;

    /// <summary>Vrai quand la mesure de démarrage a abouti.</summary>
    public static bool MesureFaite { get; private set; }

    /// <summary>Coûts mesurés par unité de charge (ms/unité, médianes), pour le journal et CAL-01.</summary>
    public static (double Layout, double Allocations, double Collections) MesuresParUnite { get; private set; }

    /// <summary>Unités exécutées dans le run médian de chaque charge (preuve des runs ≥ 200 ms).</summary>
    public static (long Layout, long Allocations, long Collections) UnitesParRun { get; private set; }

    /// <summary>
    /// Normalise un run : ms/unité = écoulé / unités
    /// (fonction pure, prouvée par CAL-01 et la console).
    /// Entrée dégénérée (unités ≤ 0, écoulé ≤ 0 ou non
    /// fini) : 0, que FacteurDepuisParUnite rejette en 1,0.
    /// </summary>
    internal static double NormaliserParUnite(double ecouleMs, long unites)
        => unites > 0 && ecouleMs > 0 && double.IsFinite(ecouleMs) ? ecouleMs / unites : 0;

    /// <summary>Médiane de trois valeurs (fonction pure).</summary>
    internal static double Mediane3(double a, double b, double c)
    {
        double bas = Math.Min(a, Math.Min(b, c));
        double haut = Math.Max(a, Math.Max(b, c));
        return a + b + c - bas - haut;
    }

    /// <summary>
    /// Facteur borné depuis un total par unité (fonction
    /// pure, prouvée par CAL-01). Mesure ou référence
    /// dégénérée (≤ 0, NaN, infinie) : 1,0.
    /// </summary>
    internal static double FacteurDepuisMesure(double mesureTotaleParUniteMs, double referenceTotaleParUniteMs)
    {
        if (!double.IsFinite(mesureTotaleParUniteMs) || !double.IsFinite(referenceTotaleParUniteMs)
            || referenceTotaleParUniteMs <= 0 || mesureTotaleParUniteMs <= 0) return 1.0;
        return Math.Clamp(mesureTotaleParUniteMs / referenceTotaleParUniteMs, FacteurMin, FacteurMax);
    }

    /// <summary>
    /// Facteur borné depuis les trois coûts par unité
    /// (fonction pure) : toute charge dégénérée rend 1,0
    /// (une charge cassée ne doit pas fausser le total).
    /// </summary>
    internal static double FacteurDepuisParUnite(double layoutMsParUnite, double allocationsMsParUnite, double collectionsMsParUnite)
    {
        if (!double.IsFinite(layoutMsParUnite) || !double.IsFinite(allocationsMsParUnite)
            || !double.IsFinite(collectionsMsParUnite)
            || layoutMsParUnite <= 0 || allocationsMsParUnite <= 0 || collectionsMsParUnite <= 0) return 1.0;
        return FacteurDepuisMesure(
            layoutMsParUnite + allocationsMsParUnite + collectionsMsParUnite, ReferenceTotaleParUniteMs);
    }

    /// <summary>
    /// Base par défaut des plafonds Lent (ms) : au-delà de
    /// 1,5× cette base, une justification par coût
    /// dominant mesuré est obligatoire à côté du
    /// SeuilLentMs (règle Samuel 2026-12-05 ; modèle
    /// plafonds absolus 2026-12-07).
    /// </summary>
    internal const long PlafondBaseDefautMs = 2000;

    /// <summary>
    /// Verdict Lent sous plafonds absolus (fonction pure,
    /// modèle corrigé 2026-12-07) : la durée dépasse le
    /// plafond audité du scénario (SeuilLentMs), sans
    /// échelonnage par le facteur machine. L'échelonnage
    /// retournait des verdicts à durée égale d'un run à
    /// l'autre ; simulé seul, son retrait ne retourne que
    /// 10 verdicts sur 3 322 (journaux 18-28) — les bases
    /// auditées du 2026-12-06 étaient déjà des plafonds
    /// réalistes, seul le facteur créait les flips. Le
    /// facteur reste un diagnostic (DureeNormaliseeMs).
    /// </summary>
    internal static bool EstLent(long dureeMs, long plafondMs)
        => dureeMs > plafondMs;

    /// <summary>
    /// Garde G1 (fonction pure, décision Samuel
    /// 2026-12-09 15:37 EST, dossier UIA-13 §4.3
    /// option 1) : Lent seulement si la durée jugée
    /// dépasse le plafond absolu ET la durée normalisée
    /// (jugée ÷ facteur) dépasse le seuil normalisé du
    /// scénario. Opt-in par scénario
    /// (ScenarioBase.SeuilNormaliseG1Ms, null = EstLent
    /// seul) : le facteur n'entre dans le seuil que pour
    /// les scénarios dont le coût dominant mesuré est un
    /// coût natif/machine (UIA-13). Dépassements stricts,
    /// comme EstLent. Rejeu journaux 125-138 : seul le
    /// 138 change (jugée 4 495 à facteur 1,49,
    /// normalisée 3 017) ; une régression réelle de
    /// +800 ms reste Lent à facteur 1,0 comme à 1,49
    /// (prouvé par CAL-01 et la console).
    /// </summary>
    internal static bool EstLentG1(long dureeJugeeMs, long plafondMs, long dureeNormaliseeMs, long seuilNormaliseMs)
        => dureeJugeeMs > plafondMs && dureeNormaliseeMs > seuilNormaliseMs;

    /// <summary>
    /// Épisode machine sous garde G1 (fonction pure) :
    /// la jugée dépasse le plafond absolu mais la
    /// normalisée reste sous le seuil normalisé — le
    /// dépassement est porté par le facteur machine, pas
    /// par le coût du scénario. Le runner le journalise
    /// nommément (plafond, jugée, normalisée, facteur) :
    /// un épisode machine se nomme, il ne se cache pas.
    /// </summary>
    internal static bool EstEpisodeMachineG1(long dureeJugeeMs, long plafondMs, long dureeNormaliseeMs, long seuilNormaliseMs)
        => dureeJugeeMs > plafondMs && dureeNormaliseeMs <= seuilNormaliseMs;

    /// <summary>
    /// Vrai quand un plafond exige sa justification par
    /// coût dominant mesuré écrite à côté du SeuilLentMs
    /// (fonction pure) : plafond > 1,5 × base par défaut
    /// (3 000 ms). Sans coût dominant prouvé, un Lent se
    /// corrige au lieu de se bénir (règle Samuel
    /// 2026-12-05) ; le runner journalise le coût
    /// dominant mesuré à chaque Lent.
    /// </summary>
    internal static bool JustificationCoutDominantRequise(long plafondMs)
        => plafondMs > PlafondBaseDefautMs * 3 / 2;

    /// <summary>
    /// Durée normalisée diagnostic (fonction pure) :
    /// durée ÷ facteur machine, affichée à côté de la
    /// durée brute au journal pour le comparatif de runs.
    /// N'entre dans aucun verdict. Facteur dégénéré
    /// (non fini ou ≤ 0) : la durée brute.
    /// </summary>
    internal static long DureeNormaliseeMs(long dureeMs, double facteur)
        => double.IsFinite(facteur) && facteur > 0
            ? (long)Math.Round(dureeMs / facteur)
            : dureeMs;

    /// <summary>
    /// Alerte de régression du comparatif (fonction pure,
    /// pas un verdict) : durée normalisée > médiane saine
    /// normalisée × 1,3. Le comparatif de journaux nomme
    /// la régression quand elle tient sur 2 runs
    /// consécutifs, même sous le plafond absolu — le
    /// masquage d'une dérive lente se ferme sans
    /// re-créer de flips de verdict. Médiane dégénérée
    /// (≤ 0 ou non finie) : pas d'alerte.
    /// </summary>
    internal static bool RegressionNormalisee(double dureeNormaliseeMs, double medianeSaineNormaliseeMs)
        => double.IsFinite(dureeNormaliseeMs) && double.IsFinite(medianeSaineNormaliseeMs)
            && medianeSaineNormaliseeMs > 0
            && dureeNormaliseeMs > medianeSaineNormaliseeMs * 1.3;

    /// <summary>
    /// Garde de segment (fonction pure) : retourne le
    /// premier segment mesuré qui dépasse son plafond de
    /// segment (nom, durée, plafond), ou null. Un segment
    /// au-delà de son plafond rend le scénario Lent nommé
    /// par segment même sous le plafond total — le coût
    /// librairie réel d'un segment ne se noie pas dans un
    /// total sain (VAL-57 TagBox, PERF-09 poses/texte,
    /// audit 2026-12-07). Correspondance par nom exact
    /// avec les mesures Chronometrer/ChronometrerAsync et
    /// les étapes du contexte ; segment absent : ignoré
    /// (la garde ne juge que ce qui a été mesuré).
    /// </summary>
    internal static (string Nom, long DureeMs, long PlafondMs)? EvaluerGardesSegments(
        IReadOnlyList<(string Nom, long DureeMs)> mesures,
        IReadOnlyList<(string Etape, long PlafondMs)> gardes)
    {
        foreach (var garde in gardes)
        {
            long max = -1;
            foreach (var mesure in mesures)
                if (mesure.Nom == garde.Etape && mesure.DureeMs > max) max = mesure.DureeMs;
            if (max > garde.PlafondMs) return (garde.Etape, max, garde.PlafondMs);
        }
        return null;
    }

    /// <summary>
    /// Fenêtre sans progression avant de conclure à un gel
    /// (fonction pure, modèle corrigé 2026-12-07) : 45 s
    /// × facteur borné à [1,0 ; 1,5] — à facteur 1,44
    /// observé en CI, 64,8 s couvre la phase synchrone
    /// légitime de HORM-08 (39 s à facteur ~1) sans
    /// rouvrir la porte aux gels d'artefact ; le bornage
    /// empêche l'ancien × 4 d'attendre 180 s. Le Timeout
    /// du scénario, lui, est absolu (ScenarioRunner).
    /// Facteur dégénéré : 45 s.
    /// </summary>
    internal static long FenetreSansProgressionMs(double facteur)
    {
        double borne = double.IsFinite(facteur) ? Math.Clamp(facteur, 1.0, 1.5) : 1.0;
        return (long)Math.Round(45000 * borne);
    }

    /// <summary>
    /// Mesure au démarrage : pose un panneau temporaire
    /// dans la zone de test, roule les charges (unité
    /// répétée jusqu'à ≥ 200 ms par run, médiane de 3
    /// runs en ms/unité, une unité de chauffe jetée par
    /// charge), journalise les coûts par unité, les unités
    /// par run et le facteur, retire le panneau. Environ
    /// deux secondes ; toute exception ou mesure
    /// dégénérée rend le facteur 1,0 journalisé (jamais un
    /// démarrage bloqué).
    /// </summary>
    public static async Task MesurerAsync(Grid zone, Action<string> journal)
    {
        var panneau = new StackPanel();
        try
        {
            journal("Étalonnage machine : mesure en cours (layout, allocations, collections)…");
            for (int i = 0; i < 40; i++)
            {
                panneau.Children.Add(new ButtonCustom { Content = "Bouton " + i, Width = 220 });
                panneau.Children.Add(new TextBoxCustom { Width = 220, Text = "Texte " + i });
                panneau.Children.Add(new CheckBoxCustom { Content = "Case " + i });
            }
            zone.Children.Add(panneau);
            await zone.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Background);

            // Unité layout : 30 passes Measure/Arrange sur le
            // panneau de 120 contrôles (charge d'origine,
            // inchangée : l'ancrage 3 ms/unité est le brut du
            // 2026-12-06 pour exactement ce travail).
            var layout = MesurerCharge(() =>
            {
                for (int r = 0; r < 30; r++)
                {
                    panneau.Measure(new Size(800, 600));
                    panneau.Arrange(new Rect(0, 0, 800, 600));
                    panneau.InvalidateMeasure();
                }
            });

            // Unité allocations : 300 000 concaténations.
            var allocations = MesurerCharge(() =>
            {
                var sb = new StringBuilder();
                long total = 0;
                for (int i = 0; i < 300000; i++)
                {
                    string s = "item-" + i;
                    total += s.Length;
                    if (i % 1000 == 0) sb.Append(s);
                }
                GC.KeepAlive(total);
                GC.KeepAlive(sb);
            });

            // Unité collections : dictionnaire 100 000 +
            // lecture + tri de 50 000.
            var collections = MesurerCharge(() =>
            {
                var dico = new Dictionary<int, string>(100000);
                for (int i = 0; i < 100000; i++) dico[i] = "valeur-" + i;
                long total = 0;
                for (int i = 0; i < 100000; i++) total += dico[i].Length;
                var liste = new List<int>(50000);
                for (int i = 50000; i > 0; i--) liste.Add(i);
                liste.Sort();
                GC.KeepAlive(total);
                GC.KeepAlive(liste);
            });

            if (layout.MsParUnite <= 0 || allocations.MsParUnite <= 0 || collections.MsParUnite <= 0)
            {
                Facteur = 1.0;
                MesureFaite = false;
                journal($"Étalonnage machine dégénéré (layout {layout.MsParUnite:0.00} ms/unité, allocations {allocations.MsParUnite:0.00} ms/unité, collections {collections.MsParUnite:0.00} ms/unité) — facteur 1,00× par défaut.");
                return;
            }

            MesuresParUnite = (layout.MsParUnite, allocations.MsParUnite, collections.MsParUnite);
            UnitesParRun = (layout.Unites, allocations.Unites, collections.Unites);
            double totale = layout.MsParUnite + allocations.MsParUnite + collections.MsParUnite;
            Facteur = FacteurDepuisParUnite(layout.MsParUnite, allocations.MsParUnite, collections.MsParUnite);
            MesureFaite = true;
            journal($"Étalonnage machine : layout {layout.MsParUnite:0.00} ms/unité (réf {ReferenceLayoutParUniteMs:0.00} ; {layout.Unites} unités/run), allocations {allocations.MsParUnite:0.00} ms/unité (réf {ReferenceAllocationsParUniteMs:0.00} ; {allocations.Unites} unités/run), collections {collections.MsParUnite:0.00} ms/unité (réf {ReferenceCollectionsParUniteMs:0.00} ; {collections.Unites} unités/run) — total {totale:0.00} ms/unité / réf {ReferenceTotaleParUniteMs:0.00} ms/unité (médiane de 3 runs ≥ {CibleRunMs:0} ms).");
            journal($"Facteur machine : {Facteur:0.00}× (borné [{FacteurMin:0.0} ; {FacteurMax:0.0}]) — diagnostic seulement : plafonds Lent et timeouts absolus, fenêtre gel bornée [45 s ; 67,5 s] (modèle plafonds absolus 2026-12-07).");
        }
        catch (Exception ex)
        {
            Facteur = 1.0;
            MesureFaite = false;
            journal($"Étalonnage machine échoué ({ex.GetType().Name} : {ex.Message}) — facteur 1,00× par défaut.");
        }
        finally
        {
            zone.Children.Remove(panneau);
        }
    }

    /// <summary>
    /// Roule une charge : une unité de chauffe jetée (JIT,
    /// caches), puis 3 runs répétant l'unité jusqu'à au
    /// moins CibleRunMs écoulés (plafond 100 000 unités par
    /// run contre une unité dégénérée quasi gratuite).
    /// Retourne le run médian en ms/unité, avec ses unités
    /// et son écoulé pour le journal.
    /// </summary>
    private static (double MsParUnite, long Unites, double EcouleMs) MesurerCharge(Action unite)
    {
        unite();
        var runs = new (double MsParUnite, long Unites, double EcouleMs)[3];
        for (int r = 0; r < 3; r++)
        {
            var sw = Stopwatch.StartNew();
            long unites = 0;
            do
            {
                unite();
                unites++;
            }
            while (sw.Elapsed.TotalMilliseconds < CibleRunMs && unites < 100000);
            sw.Stop();
            double ecoule = sw.Elapsed.TotalMilliseconds;
            runs[r] = (NormaliserParUnite(ecoule, unites), unites, ecoule);
        }
        Array.Sort(runs, (x, y) => x.MsParUnite.CompareTo(y.MsParUnite));
        return runs[1];
    }
}
