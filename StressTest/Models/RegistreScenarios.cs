using System.Reflection;

namespace StressTest.Models;

/// <summary>
/// Découverte des scénarios par réflexion, triés par groupe puis Id.
///
/// Durcissement (crash de démarrage du 2026-12-06, journal 18:24) :
/// Assembly.GetTypes() a levé ReflectionTypeLoadException sur un
/// type de scénario refusé par le chargeur CLR (PinceauHostile :
/// Brush sans implémentation des membres abstraits internes
/// DUCE) et l'initialiseur statique a tué le harnais avant son
/// premier journal utile. Le registre ne meurt donc plus jamais
/// sur un type cassé : les types valides chargent, chaque rejet
/// est consigné dans RejetsChargement (journalisé au démarrage
/// par le ViewModel) et matérialisé en scénario « type cassé »
/// classé Anomalie au run — le trou est rapporté, pas fatal.
/// Même garde sur Activator.CreateInstance et sur la lecture des
/// clés de tri (Groupe/Id) : un constructeur ou un getter qui
/// lève devient une anomalie, jamais un crash de démarrage.
/// </summary>
public static class RegistreScenarios
{
    private static readonly List<string> _rejets = new();

    /// <summary>Scénarios découverts (types cassés inclus comme anomalies REG-xx).</summary>
    public static IReadOnlyList<ScenarioBase> Tous { get; } = Charger();

    /// <summary>
    /// Rejets de chargement consignés pendant la découverte
    /// (type refusé par le chargeur, constructeur ou clé de tri
    /// qui lève) : le ViewModel les journalise au démarrage.
    /// </summary>
    public static IReadOnlyList<string> RejetsChargement => _rejets;

    private static IReadOnlyList<ScenarioBase> Charger()
    {
        Type?[] types;
        var erreursChargeur = new List<string>();
        try
        {
            types = typeof(ScenarioBase).Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            (types, erreursChargeur) = ExtraireTypes(ex);
        }
        catch (Exception ex)
        {
            // GetTypes lui-même cassé autrement : registre vide
            // + une anomalie visible, jamais un harnais mort.
            _rejets.Add($"Assembly.GetTypes() a levé {ex.GetType().FullName} : {ex.Message}");
            return new List<ScenarioBase> { new ScenarioTypeCasse("REG-01", "Assembly.GetTypes()", _rejets[0]) };
        }
        // Types imbriqués écartés (triage run 97c6278, REG-01/02) :
        // sur .NET moderne, Assembly.GetTypes() rend AUSSI les
        // types imbriqués, privés inclus (prouvé en console) —
        // contrairement à l'hypothèse d'origine de DEM-03. Les
        // fixtures cassées de DEM-03 (imbriquées privées dans
        // DemarrageRegistreResilient) polluaient donc le registre
        // réel (2 rejets, 304 scénarios au lieu de 302). Contrat
        // du registre : un scénario est un type de premier
        // niveau ; un type imbriqué est une fixture de scénario,
        // jamais un scénario. Le filtre vit ici (découverte
        // réelle) et pas dans ChargerDepuisTypes : DEM-03 passe
        // ses fixtures explicitement à ChargerDepuisTypes pour
        // prouver l'absorption des rejets. Les entrées nulles
        // (types refusés par le chargeur) sont conservées : ce
        // sont de vrais rejets à rapporter.
        types = types.Where(t => t == null || !t.IsNested).ToArray();
        return ChargerDepuisTypes(types, erreursChargeur, _rejets);
    }

    /// <summary>
    /// Extrait d'une ReflectionTypeLoadException les types
    /// chargeables (entrées non nulles) et les messages des
    /// LoaderExceptions. Ne lève jamais.
    /// </summary>
    internal static (Type?[] Types, List<string> Erreurs) ExtraireTypes(ReflectionTypeLoadException ex)
    {
        var erreurs = new List<string>();
        foreach (Exception? chargeur in ex.LoaderExceptions)
        {
            if (chargeur != null)
                erreurs.Add($"{chargeur.GetType().FullName} : {chargeur.Message}");
        }
        return (ex.Types, erreurs);
    }

    /// <summary>
    /// Charge les scénarios depuis une liste de types possiblement
    /// trouée (null = type refusé par le chargeur). Chaque rejet
    /// ajoute une ligne à rejets et un scénario d'anomalie REG-xx.
    /// Ne lève jamais : c'est le filet du crash du 2026-12-06,
    /// exercé par DEM-03 avec des types cassés simulés.
    /// </summary>
    internal static IReadOnlyList<ScenarioBase> ChargerDepuisTypes(
        IEnumerable<Type?> types, IReadOnlyList<string> erreursChargeur, List<string> rejets)
    {
        var scenarios = new List<ScenarioBase>();
        int numeroRejet = 0;

        void Rejeter(string nomType, string detail)
        {
            numeroRejet++;
            string ligne = $"Type rejeté au chargement : {nomType} — {detail}";
            rejets.Add(ligne);
            scenarios.Add(new ScenarioTypeCasse($"REG-{numeroRejet:00}", nomType, ligne));
        }

        foreach (Type? type in types)
        {
            if (type == null)
            {
                string detail = erreursChargeur.Count > 0
                    ? string.Join(" | ", erreursChargeur)
                    : "type refusé par le chargeur CLR (LoaderException absente)";
                Rejeter("(type illisible)", detail);
                continue;
            }
            if (type == typeof(ScenarioTypeCasse)) continue;

            bool estScenario;
            try
            {
                estScenario = !type.IsAbstract && typeof(ScenarioBase).IsAssignableFrom(type);
            }
            catch (Exception ex)
            {
                Rejeter(type.FullName ?? type.Name, $"{ex.GetType().FullName} : {ex.Message}");
                continue;
            }
            if (!estScenario) continue;

            ScenarioBase scenario;
            try
            {
                scenario = (ScenarioBase)Activator.CreateInstance(type)!;
            }
            catch (Exception ex)
            {
                Exception cause = ex.InnerException ?? ex;
                Rejeter(type.FullName ?? type.Name,
                    $"constructeur : {cause.GetType().FullName} : {cause.Message}");
                continue;
            }

            try
            {
                // Clés de tri lues sous garde : un getter Groupe/Id
                // hostile ne doit pas tuer le tri du registre.
                _ = scenario.Groupe;
                _ = scenario.Id;
            }
            catch (Exception ex)
            {
                Rejeter(type.FullName ?? type.Name,
                    $"clé de tri (Groupe/Id) : {ex.GetType().FullName} : {ex.Message}");
                continue;
            }
            scenarios.Add(scenario);
        }

        return scenarios
            .OrderBy(s => s.Groupe, StringComparer.Ordinal)
            .ThenBy(s => s.Id, StringComparer.Ordinal)
            .ToList();
    }
}

/// <summary>
/// Scénario d'anomalie matérialisant un type rejeté au
/// chargement du registre : visible dans la liste, classé
/// Anomalie au run avec le détail du rejet. Interne et sans
/// constructeur sans paramètre : la découverte le saute
/// (exclusion explicite dans ChargerDepuisTypes).
/// </summary>
internal sealed class ScenarioTypeCasse : ScenarioBase
{
    private readonly string _id;
    private readonly string _nomType;
    private readonly string _detail;

    internal ScenarioTypeCasse(string id, string nomType, string detail)
    {
        _id = id;
        _nomType = nomType;
        _detail = detail;
    }

    public override string Id => _id;
    public override string Groupe => "Démarrage";
    public override string Titre => $"Type rejeté au chargement : {_nomType}";
    public override string Controle => "RegistreScenarios (harnais)";
    public override string Description =>
        "Un type de scénario a été refusé par le chargeur CLR ou son constructeur a levé " +
        "pendant la découverte du registre. Le harnais démarre quand même ; ce scénario " +
        "rapporte le trou en Anomalie au lieu de tuer le démarrage (crash du 2026-12-06).";

    public override Task ExecuterAsync(ContexteScenario ctx)
    {
        ctx.Journal($"REG : {_detail}");
        ctx.Verifier(false, _detail);
        return Task.CompletedTask;
    }
}
