namespace StressTest.Models;

/// <summary>Découverte des scénarios par réflexion, triés par groupe puis Id.</summary>
public static class RegistreScenarios
{
    public static IReadOnlyList<ScenarioBase> Tous { get; } = Charger();

    private static IReadOnlyList<ScenarioBase> Charger()
    {
        return typeof(ScenarioBase).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(ScenarioBase).IsAssignableFrom(t))
            .Select(t => (ScenarioBase)Activator.CreateInstance(t)!)
            .OrderBy(s => s.Groupe, StringComparer.Ordinal)
            .ThenBy(s => s.Id, StringComparer.Ordinal)
            .ToList();
    }
}
