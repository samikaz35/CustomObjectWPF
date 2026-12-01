using System.Windows;
using MesFilms.Services;

namespace MesFilms;

/// <summary>
/// Point d'entrée de l'application : charge les données, applique la
/// langue et le thème enregistrés, puis ouvre la fenêtre de connexion
/// (StartupUri dans App.xaml).
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DonneesService.Charger();
        Langues.Appliquer(DonneesService.Parametres.Langue);
        DonneesService.AppliquerTheme();
    }
}
