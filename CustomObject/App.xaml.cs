using System.Windows;

using CustomObjectWPF.Model;

namespace Vitrine;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// Langues (v52) : on enregistre les deux tables et on applique
    /// l'anglais (défaut) AVANT que MainWindow soit créée, pour que les
    /// {DynamicResource clé} du XAML trouvent leurs textes au chargement.
    /// </summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        LanguageManager.RegisterLanguage("English", LanguageStrings.English);
        LanguageManager.RegisterLanguage("Français", LanguageStrings.Francais);
        LanguageManager.ApplyLanguage("English");
        base.OnStartup(e);
    }
}
