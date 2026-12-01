using System.Windows;
using StressTest.Models;

namespace StressTest.Services;

/// <summary>
/// Dialogues du harnais, isolés des ViewModels : confirmation avant
/// les scénarios dangereux (ils peuvent geler l'interface quelques
/// secondes, c'est le constat cherché).
/// </summary>
public sealed class DialogueService
{
    /// <summary>Demande confirmation avant de lancer des scénarios dangereux.</summary>
    public bool ConfirmerDangereux(IReadOnlyCollection<ScenarioBase> dangereux)
    {
        var reponse = MessageBox.Show(
            $"{dangereux.Count} scénario(s) dangereux vont être lancés. " +
            "Ils peuvent geler l'interface quelques secondes (regex catastrophiques calibrées, " +
            "tempêtes d'événements). Continuer ?",
            "Scénarios dangereux", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        return reponse == MessageBoxResult.Yes;
    }
}
