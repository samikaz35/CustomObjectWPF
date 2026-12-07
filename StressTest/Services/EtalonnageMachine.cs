using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using CustomObjectWPF.Model;

namespace StressTest.Services;

/// <summary>
/// Étalonnage machine (demande de Samuel, 2026-12-06) :
/// mesure la vitesse du PC au démarrage de l'application
/// et en déduit un facteur qui échelonne les seuils Lent
/// et les timeouts de coût de toute la session — y
/// compris les relances individuelles, sans re-mesurer.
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
/// totale, borné [0,5 ; 4,0] : en dessous de 0,5 les
/// seuils deviendraient absurdes sur machine très
/// rapide, au-dessus de 4,0 un vrai gel passerait pour
/// de la lenteur. Échec ou mesure dégénérée : facteur
/// 1,0, journalisé. L'étalonnage au démarrage ne capte
/// pas un ralentissement ultérieur de la machine : les
/// Lents d'un run reflètent alors la machine du moment,
/// le facteur 1,0 reste l'ancrage de référence.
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

    /// <summary>Seuil Lent effectif = seuil de base × facteur (fonction pure).</summary>
    internal static long SeuilEffectif(long seuilBaseMs, double facteur)
        => (long)Math.Round(seuilBaseMs * facteur);

    /// <summary>Verdict Lent échelonné (fonction pure).</summary>
    internal static bool EstLent(long dureeMs, long seuilBaseMs, double facteur)
        => dureeMs > SeuilEffectif(seuilBaseMs, facteur);

    /// <summary>
    /// Fenêtre sans progression avant de conclure à un gel
    /// (fonction pure) : 45 s échelonnées par le facteur,
    /// plancher 45 s — un scénario qui progresse lentement
    /// sur machine lente n'est pas un gel.
    /// </summary>
    internal static long FenetreSansProgressionMs(double facteur)
        => Math.Max(45000, (long)Math.Round(45000 * facteur));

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
            journal($"Facteur machine : {Facteur:0.00}× (borné [{FacteurMin:0.0} ; {FacteurMax:0.0}]) — seuils Lent et timeouts de coût échelonnés pour la session.");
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
