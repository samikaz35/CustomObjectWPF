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
/// collections. Trois répétitions par charge, médiane.
///
/// Référence : les constantes ci-dessous sont les temps
/// de la machine de Samuel en forme (ère round 4 :
/// HORM-09 mesuré ~86 ms/cycle machine en forme contre
/// ~271 ms/cycle machine lente, facteur ~3,2). Elles
/// sont des estimations initiales à recalibrer au
/// premier run machine en forme : le journal affiche les
/// temps bruts par charge, la recalibration consiste à
/// recopier ces bruts dans les constantes.
///
/// Facteur = mesure totale / référence totale, borné
/// [0,5 ; 4,0] : en dessous de 0,5 les seuils
/// deviendraient absurdes sur machine très rapide,
/// au-dessus de 4,0 un vrai gel passerait pour de la
/// lenteur. Échec ou interruption de la mesure :
/// facteur 1,0, journalisé.
/// </summary>
public static class EtalonnageMachine
{
    // Références (ms, machine de Samuel en forme, ère
    // round 4 — à recalibrer au premier run en forme).
    internal const long ReferenceLayoutMs = 900;
    internal const long ReferenceAllocationsMs = 250;
    internal const long ReferenceCollectionsMs = 350;
    internal const long ReferenceTotaleMs =
        ReferenceLayoutMs + ReferenceAllocationsMs + ReferenceCollectionsMs;

    internal const double FacteurMin = 0.5;
    internal const double FacteurMax = 4.0;

    /// <summary>Facteur de session (1,0 avant étalonnage).</summary>
    public static double Facteur { get; private set; } = 1.0;

    /// <summary>Vrai quand la mesure de démarrage a abouti.</summary>
    public static bool MesureFaite { get; private set; }

    /// <summary>Temps bruts mesurés par charge (ms), pour le journal et CAL-01.</summary>
    public static (long Layout, long Allocations, long Collections) MesuresBrutes { get; private set; }

    /// <summary>
    /// Facteur borné depuis une mesure totale (fonction
    /// pure, prouvée par CAL-01).
    /// </summary>
    internal static double FacteurDepuisMesure(long mesureTotaleMs, long referenceTotaleMs)
    {
        if (referenceTotaleMs <= 0 || mesureTotaleMs <= 0) return 1.0;
        double brut = (double)mesureTotaleMs / referenceTotaleMs;
        return Math.Clamp(brut, FacteurMin, FacteurMax);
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
    /// dans la zone de test, roule les charges, journalise
    /// les bruts et le facteur, retire le panneau. Quelques
    /// secondes au plus ; toute exception rend le facteur
    /// 1,0 journalisé (jamais un démarrage bloqué).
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

            long layout = Mediane(() =>
            {
                var sw = Stopwatch.StartNew();
                for (int r = 0; r < 30; r++)
                {
                    panneau.Measure(new Size(800, 600));
                    panneau.Arrange(new Rect(0, 0, 800, 600));
                    panneau.InvalidateMeasure();
                }
                sw.Stop();
                return sw.ElapsedMilliseconds;
            });

            long allocations = Mediane(() =>
            {
                var sw = Stopwatch.StartNew();
                var sb = new StringBuilder();
                long total = 0;
                for (int i = 0; i < 300000; i++)
                {
                    string s = "item-" + i;
                    total += s.Length;
                    if (i % 1000 == 0) sb.Append(s);
                }
                sw.Stop();
                GC.KeepAlive(total);
                GC.KeepAlive(sb);
                return sw.ElapsedMilliseconds;
            });

            long collections = Mediane(() =>
            {
                var sw = Stopwatch.StartNew();
                var dico = new Dictionary<int, string>(100000);
                for (int i = 0; i < 100000; i++) dico[i] = "valeur-" + i;
                long total = 0;
                for (int i = 0; i < 100000; i++) total += dico[i].Length;
                var liste = new List<int>(50000);
                for (int i = 50000; i > 0; i--) liste.Add(i);
                liste.Sort();
                sw.Stop();
                GC.KeepAlive(total);
                GC.KeepAlive(liste);
                return sw.ElapsedMilliseconds;
            });

            MesuresBrutes = (layout, allocations, collections);
            long totale = layout + allocations + collections;
            Facteur = FacteurDepuisMesure(totale, ReferenceTotaleMs);
            MesureFaite = true;
            journal($"Étalonnage machine : layout {layout} ms (réf {ReferenceLayoutMs}), allocations {allocations} ms (réf {ReferenceAllocationsMs}), collections {collections} ms (réf {ReferenceCollectionsMs}) — total {totale} ms / réf {ReferenceTotaleMs} ms.");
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

    private static long Mediane(Func<long> mesure)
    {
        var valeurs = new long[3];
        for (int i = 0; i < 3; i++) valeurs[i] = mesure();
        Array.Sort(valeurs);
        return valeurs[1];
    }
}
